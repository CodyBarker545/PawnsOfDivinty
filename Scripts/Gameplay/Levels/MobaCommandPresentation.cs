using PawnsOfDivinity.Core.Abilities;
using PawnsOfDivinity.Core.Characters.Definitions;
using PawnsOfDivinity.Core.Turns.Restrictions;
using System.Linq;

namespace PawnsOfDivinity.Gameplay.Levels;

public enum MobaCommandMode { None, Move, Attack, Abilities, Transfer }
public readonly record struct MobaCommandVisual(bool Enabled,bool Active);

/// <summary>Read-only projection of existing command modes and session eligibility, never a command store.</summary>
public static class MobaCommandPresentation
{
    public static MobaCommandMode Mode(bool selected,bool attack,bool abilities,bool transfer,bool movementAvailable)=>
        !selected?MobaCommandMode.None:abilities?MobaCommandMode.Abilities:transfer?MobaCommandMode.Transfer:attack?MobaCommandMode.Attack:movementAvailable?MobaCommandMode.Move:MobaCommandMode.None;
    public static MobaCommandVisual State(bool enabled,MobaCommandMode mode,MobaCommandMode command)=>new(enabled,enabled&&mode==command);
    public static bool CanEndActivation(MobaHotseatSession session)
    {
        if(session.FreeTesting)return false;
        if(session.SelectedCharacter is not { } c||!session.CanSelect(c.Id))return false;
        var restriction=session.Activations.ActionRestrictions.GetActive(c.Id);
        return restriction is null||session.Activations.ActionRestrictions.SourceDefinitelyInvalid(restriction)||!session.HasAttackTarget;
    }

    public static bool CanUseAnyAbility(MobaHotseatSession session)=>
        session.MatchAbility is { } id && CanPreviewAbility(session,id);

    /// <summary>Why the selected unit's ability cannot be opened, in plain words; null when it can.</summary>
    public static string? AbilityBlockedReason(MobaHotseatSession session)
    {
        if(CanUseAnyAbility(session))return null;
        if(session.SelectedCharacter is not { } c)return "Select a unit first.";
        if(session.MatchAbility is not { } id)return "This unit has no ability in this match.";
        if(!session.CanAttack)return "This unit has no action left.";
        if(!c.Cooldowns.IsReady(id,session.Round))return $"On cooldown. Ready in round {c.Cooldowns.Cooldowns[id].ReadyRound}.";
        if(session.Activations.ActionRestrictions.GetActive(c.Id) is { } taunt)
            return $"Taunted. This unit can only attack {session.Characters[taunt.SourceCharacterId].Name}.";
        return c.Statuses.HasStatus(PawnsOfDivinity.Core.Statuses.StatusType.Silence)?"Silenced. Abilities are blocked.":"Not available right now.";
    }

    /// <summary>Teleport needs a friendly castle underfoot, a free tile in another one, and no taunt.</summary>
    public static bool CanTeleport(MobaHotseatSession session)
    {
        if(!session.HasTeleportDestination||session.SelectedCharacter is not { } c)return false;
        var restriction=session.Activations.ActionRestrictions.GetActive(c.Id);
        if(restriction is null)return true;
        session.Characters.TryGetValue(restriction.SourceCharacterId,out var source);
        return TauntActionPolicy.Evaluate(c,restriction,source,session.Round,false,null).IsAllowed;
    }

    // The panel remains inspectable on cooldown. Only its Preview/execute entry is gated.
    public static bool CanPreviewAssassinAbility(MobaHotseatSession session,string abilityId)=>
        abilityId is HoodedAssassin.SmokeBombId or HoodedAssassin.ShadowStrikeId &&
        session.SelectedCharacter?.Definition?.Id==HoodedAssassin.Definition.Id && CanInspect(session,abilityId);

    public static bool CanPreviewAbility(MobaHotseatSession session,string abilityId)=>
        abilityId==session.MatchAbility && CanInspect(session,abilityId);

    private static bool CanInspect(MobaHotseatSession session,string abilityId)
    {
        var c=session.SelectedCharacter;
        if(!session.CanAttack||c?.Definition is null)return false;
        if(session.Activations.ActiveCharacter is not null)return AbilityEligibility.Evaluate(c,abilityId,session.Activations).IsAllowed;
        var restriction=session.Activations.ActionRestrictions.GetActive(c.Id);
        if(restriction is not null)
        {
            session.Characters.TryGetValue(restriction.SourceCharacterId,out var source);
            if(!TauntActionPolicy.Evaluate(c,restriction,source,session.Round,false,null).IsAllowed)return false;
        }
        var ability=c.Definition.Abilities.Single(a=>a.Id==abilityId);
        return c.Cooldowns.IsReady(abilityId,session.Round)&&SilenceEligibility.CanUseAbility(c,ability.IsSpellTagged??true);
    }
}
