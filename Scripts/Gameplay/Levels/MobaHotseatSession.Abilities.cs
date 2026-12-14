using System;
using System.Collections.Generic;
using System.Linq;
using PawnsOfDivinity.Core.Abilities;
using PawnsOfDivinity.Core.Characters.Definitions;
using PawnsOfDivinity.Core.Combat;

namespace PawnsOfDivinity.Gameplay.Levels;

public sealed record AbilityPresentation(string Caster, string Id, GridPosition Focus, string? Recipient = null, int Restored = 0);

public sealed partial class MobaHotseatSession
{
    private readonly HealingLightAbilityExecutor _healing = new(shieldBlessing: true);
    private readonly SanctuaryShieldManager _shields = new();
    private static readonly AbilityTargetingConstraints SupportRules =
        new(AbilityTargetType.Character, true, AbilityTargetTeam.Ally, true, true, false, false);

    public AbilityPresentation? LastCast { get; private set; }

    public BattlefieldCommandResult BeginAbility(string abilityId)
    {
        if (abilityId != MatchAbility) return new(BattlefieldOutcome.Rejected, "Ability unavailable for this pawn.");
        if (abilityId == HoodedAssassin.SmokeBombId) return BeginAssassinAbility(abilityId);
        using var timing = BeginTimedCommand();
        if (!timing.Accepted || !CanAttack || MatchAbility != abilityId)
            return new(BattlefieldOutcome.Rejected, "Ability unavailable.");
        if (Activations.ActiveCharacter is null) Activations.StartActivation(SelectedCharacter!);
        var eligibility = AbilityEligibility.Evaluate(SelectedCharacter!, abilityId, Activations);
        if (!eligibility.IsAllowed) return new(BattlefieldOutcome.Rejected, eligibility.RejectionReason.ToString());
        _abilityActor = SelectedFixtureId;
        _abilityId = abilityId;
        _abilityTurn = _activationSerial;
        _fieldId = $"field-{++_abilitySequence}";
        return new(BattlefieldOutcome.Completed, "Previewing ability.");
    }

    /// <summary>Leaves targeting. An activation opened only to look at targets is handed back unspent.</summary>
    public void CancelTargeting()
    {
        CancelAssassinTargeting();
        if (!_resolvingAttack) Activations.ReleaseUnusedActivation();
    }

    /// <summary>Every tile the current ability accepts, decided by the same preview that execution revalidates.</summary>
    public IReadOnlyList<GridPosition> LegalAbilityDestinations()
    {
        int reach = TargetedAbilityId switch
        {
            HoodedAssassin.SmokeBombId => 4, // Corner of the 5 x 5 cloud.
            GraveboundColossus.WailingRampartId => 5, // The wall's middle can sit one tile past its nearest end.
            BeothukSpiritGuardian.SpiritFrostId => 3,
            _ => 0
        };
        if (reach == 0 || SelectedCharacter?.TacticalPosition is not { } origin) return Array.Empty<GridPosition>();
        return _layout.Board.Cells.Where(cell => origin.ManhattanDistanceTo(cell) <= reach && PreviewAbility(cell).CanExecute).ToArray();
    }

    /// <summary>Every unit the current single-target ability accepts.</summary>
    public IReadOnlyList<string> LegalAbilityTargets() => TargetedAbilityId != GentleGuardian.HealingLightId
        ? Array.Empty<string>() : Characters.Keys.Where(id => PreviewAbility(targetId: id).CanExecute).ToArray();

    public MobaAbilityPreview PreviewAbility(GridPosition? destination = null, string? targetId = null)
    {
        if (TargetedAbilityId is null or HoodedAssassin.SmokeBombId) return PreviewAssassinAbility(destination, targetId);
        if (TargetedAbilityId != GentleGuardian.HealingLightId) return FieldAbility(destination, false);
        MobaAbilityPreview Result(string message, BattlefieldOutcome outcome = BattlefieldOutcome.Rejected)
            => new(outcome, message, GentleGuardian.HealingLightId, Array.Empty<GridPosition>(), TargetId: targetId);
        if (!CanAttack || SelectedCharacter is not { } actor || Activations.ActiveCharacter != actor ||
            targetId is null || !Characters.TryGetValue(targetId, out var target) || target.TacticalPosition is not { } cell ||
            target.TeamId != actor.TeamId || target.IsDefeated)
            return Result("Choose a living ally or yourself.");
        if (!_developmentOpenTargeting) return Result("Map targeting unresolved.", BattlefieldOutcome.Unresolved);
        var heal = _healing.Preview(new(actor, GentleGuardian.HealingLightId, Activations), target, SupportRules,
            MovementMap.IsValidPosition(cell));
        if (!heal.CanExecute) return Result(!heal.Eligibility.IsAllowed ? heal.Eligibility.RejectionReason.ToString()
            : heal.Targeting?.RejectionReason.ToString() ?? heal.RejectionReason.ToString());
        var shield = _shields.Preview(actor, target);
        if (!shield.IsAllowed) return Result("Conflicting shield source.", BattlefieldOutcome.Unresolved);
        var transfer = shield.Operation == SanctuaryShieldOperation.Transfer
            ? $" from {Characters[shield.PreviousRecipientId!].Name}" : "";
        return Result($"{target.Name} +{heal.ExpectedHPRestored} HP ({heal.EffectivenessPercentage}%). " +
            $"{shield.Operation} {shield.ExpectedShieldHP} shield HP{transfer}.", BattlefieldOutcome.Ready);
    }

    public MobaAbilityResult ExecuteAbility(string requestId, GridPosition? destination = null, string? targetId = null)
    {
        if (TargetedAbilityId is null or HoodedAssassin.SmokeBombId)
        {
            // Keep public smoke effects at the cloud centre, never on the concealed exit.
            var origin = SelectedCharacter?.TacticalPosition;
            var result = ExecuteAssassinAbility(requestId, destination, targetId);
            if (result.Outcome == BattlefieldOutcome.Completed && result.ActorId is { } id && origin is { } cell)
                LastCast = new(id, HoodedAssassin.SmokeBombId, cell);
            return result;
        }
        using var timing = BeginTimedCommand();
        if (!timing.Accepted) return new(BattlefieldOutcome.Rejected, "Activation expired.", null);
        ArgumentException.ThrowIfNullOrWhiteSpace(requestId);
        if (_abilityAttempts.Contains(requestId)) return new(BattlefieldOutcome.AlreadyProcessed, "Already attempted.", null);
        var preview = PreviewAbility(destination, targetId);
        if (!preview.CanExecute) return new(preview.Outcome, preview.Reason, SelectedFixtureId);
        var actor = SelectedCharacter!;
        var ability = TargetedAbilityId;
        _abilityAttempts.Add(requestId);
        _resolvingAttack = true;
        try
        {
            if (ability != GentleGuardian.HealingLightId)
            {
                var field = FieldAbility(destination, true);
                if (!field.CanExecute) return new(field.Outcome, field.Reason, actor.Id);
                var focus = ability switch
                {
                    Nigel.ProvokingRoarId => actor.TacticalPosition!.Value,
                    BeothukSpiritGuardian.SpiritFrostId => field.Cells[1],
                    _ => destination!.Value
                };
                LastCast = new(actor.Id, ability!, focus);
                SelectedFixtureId = null;
                CancelAssassinTargeting();
                var advance = AdvanceCompletedRound();
                return new(advance.Outcome, field.Reason + advance.Reason, actor.Id, actor.TacticalPosition);
            }
            var target = Characters[targetId!];
            var heal = _healing.Execute(new(actor, GentleGuardian.HealingLightId, Activations), target,
                SupportRules, MovementMap.IsValidPosition(target.TacticalPosition!.Value));
            if (!heal.Succeeded) return new(BattlefieldOutcome.Rejected, "Healing Light failed.", actor.Id);
            _shields.Apply(actor, target);
            LastCast = new(actor.Id, ability, target.TacticalPosition!.Value, target.Id, heal.ActualHPRestored);
            SelectedFixtureId = null;
            CancelAssassinTargeting();
            var next = AdvanceCompletedRound();
            return new(next.Outcome, $"Healing Light · {target.Name} +{heal.ActualHPRestored} HP · " +
                $"Gentle Blessing {target.ShieldHP} shield HP." + next.Reason, actor.Id, actor.TacticalPosition);
        }
        catch (Exception error)
        {
            RequiresManualRecovery = true;
            return new(BattlefieldOutcome.PartiallyApplied, $"Ability interrupted. Reset required. {error.Message}", actor.Id);
        }
        finally { _resolvingAttack = false; }
    }
}
