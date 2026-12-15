using System;
using System.Collections.Generic;
using System.Linq;
using PawnsOfDivinity.Core.Abilities;
using PawnsOfDivinity.Core.Characters;
using PawnsOfDivinity.Core.Combat;
using PawnsOfDivinity.Core.Turns;

namespace PawnsOfDivinity.Gameplay.Levels;

public sealed record MobaAttackPreview(BattlefieldOutcome Outcome,string Reason,string? ActorId,string TargetId,
    long? Distance=null,int? MinimumRange=null,int? MaximumRange=null,int? HitChance=null,int? EstimatedOpeningDamage=null)
{
    public bool CanExecute=>Outcome==BattlefieldOutcome.Ready;
    public IReadOnlyList<CombatExchangeResolver.ForecastStrike> Strikes {get;init;}=Array.Empty<CombatExchangeResolver.ForecastStrike>();
}

public sealed partial class MobaHotseatSession
{
    private AttackActionExecutor _attacks=null!;
    private Dictionary<string,AttackConfiguration> _loadouts=null!;
    private readonly HashSet<string> _attackAttempts=new(StringComparer.Ordinal);
    private bool _resolvingAttack,_developmentOpenTargeting;
    public MobaCombatJournal CombatHistory {get;}=new();
    public bool CanResetMatch=>!_resolvingAttack&&_commandDepth==0&&!_processingTimeout;
    /// <summary>Fresh domain/session objects from the original scene snapshot, not a mutation/rollback.</summary>
    public MobaHotseatSession CreateResetSession(IRandomRollProvider? random=null,IActivationTimeSource? timeSource=null)
    {
        if(!CanResetMatch)throw new InvalidOperationException("Wait for combat resolution before resetting.");
        return new(_layout,StartingPlayer,random,_developmentOpenTargeting,Victory.Profile,ActivationTimer.Configuration,timeSource??_timeSource,AssassinProfile,FreeTesting,TreeEvasion,
            Economy.Settings,_requestedShopPause,_placementRandom,NeutralCamps);
    }
    public const int DefaultTreeEvasion=20;
    /// <summary>DEV amount: hit-chance points removed against any unit standing on a tree tile.</summary>
    public int TreeEvasion {get;}
    public bool InTrees(GridPosition cell)=>_layout.TreeCover.Contains(cell);
    /// <summary>Ice, smoke, Spectral Walls, trees and slow ground: any tile that changes something, whoever placed it.</summary>
    public bool IsModifyingTerrain(GridPosition cell)=>ActiveFields.Any(f=>f.Tiles.Contains(cell))
        ||(TreeEvasion>0&&InTrees(cell))||_layout.RoughGround.Contains(cell);
    /// <summary>DEV: smoke and trees do not add up; the better one applies.</summary>
    public int Dodge(Character c)=>c.TacticalPosition is not { } cell?0:
        Math.Max(SmokeVeil.GetEvasionModifier(c,cell,Smoke),InTrees(cell)?TreeEvasion:0);
    private string? DodgeLabel(Character c)=>Dodge(c) is var dodge and >0
        ?$"{(SmokeVeil.GetEvasionModifier(c,c.TacticalPosition!.Value,Smoke)==dodge?"Smoke Veil":"Trees")} +{dodge} dodge":null;
    public bool CanAttack=>SelectedCharacter is { } c&&CanSelect(c.Id)
        &&(Activations.ActiveCharacter is null||Activations.CanUseMainAction);

    public WeaponCategory VisibleEquipment(string fixtureId) =>
        DisarmEligibility.GetEffectiveAttack(Characters[fixtureId], _loadouts[fixtureId], AssassinProfile.Unarmed).Category;

    public string EquippedAttackName(string fixtureId)=>_loadouts[fixtureId].Category.ToString();

    private void InitializeCombat(CombatExchangeResolver combat,bool developmentOpenTargeting)
    {
        _attacks=new(combat);_developmentOpenTargeting=developmentOpenTargeting;
        // Reuse the exact existing development encounter configuration, including its unresolved balance labels.
        _loadouts=Characters.Values.ToDictionary(c=>c.Id,c=>IsNeutral(c)?NeutralCamps.Attack:BattlefieldSession.FixtureAttack(c),StringComparer.Ordinal);
    }
    public BattlefieldCommandResult BeginAttackTargeting()
    {
        using var timing=BeginTimedCommand();if(!timing.Accepted)return new(BattlefieldOutcome.Rejected,"Activation timed out; targeting cancelled.");
        if(!CanAttack)return new(BattlefieldOutcome.Rejected,"Selected unit has no available basic attack.");
        if(Activations.ActiveCharacter is null)Activations.StartActivation(SelectedCharacter!);
        return new(BattlefieldOutcome.Completed,"Choose an enemy pawn to open the battle forecast.");
    }
    private bool MapAllowsAttack(GridPosition from,GridPosition to)=>
        MovementMap.IsValidPosition(from)==true&&MovementMap.IsValidPosition(to)==true&&_layout.HasClearSight(from,to);

    /// <summary>
    /// Tiles the selected unit's basic attack can reach. With no standing cell this covers its current tile and
    /// every reachable destination. Read-only range information: each target is still validated by PreviewAttack.
    /// </summary>
    public IReadOnlySet<GridPosition> AttackableCells(GridPosition? standing=null)
    {
        var cells=new HashSet<GridPosition>();
        if(!CanAttack||!_developmentOpenTargeting||SelectedCharacter is not {TacticalPosition:{ } origin} actor)return cells;
        // Disarmed without a configured unarmed attack: no legal attack, so no range to show.
        if(!DisarmEligibility.CanUseEquippedWeapon(actor)&&AssassinProfile.Unarmed is null)return cells;
        var attack=DisarmEligibility.GetEffectiveAttack(actor,Loadout(actor.Id),AssassinProfile.Unarmed);
        var allies=Characters.Values.Where(c=>!c.IsDefeated&&c.TeamId==actor.TeamId&&c!=actor&&c.TacticalPosition is not null)
            .Select(c=>c.TacticalPosition!.Value).ToHashSet();
        IEnumerable<GridPosition> stands=standing is { } only?new[]{only}:ReachableDestinations().Keys.Append(origin);
        int reach=attack.MaximumRange;
        foreach(var from in stands)
        for(int dy=-reach;dy<=reach;dy++)
        for(int dx=-(reach-Math.Abs(dy));dx<=reach-Math.Abs(dy);dx++)
        {
            int distance=Math.Abs(dx)+Math.Abs(dy);
            if(distance==0||distance<attack.MinimumRange)continue;
            var to=new GridPosition(from.X+dx,from.Y+dy);
            if(cells.Contains(to)||!_layout.Board.Contains(to)||allies.Contains(to)||!MapAllowsAttack(from,to))continue;
            cells.Add(to);
        }
        return cells;
    }
    /// <summary>Whether a visible enemy is in basic-attack range of the selected unit's current tile. Starts no activation.</summary>
    public bool HasAttackTarget
    {
        get
        {
            if(SelectedCharacter is not {TacticalPosition:{ } cell} actor)return false;
            var range=AttackableCells(cell);
            if(range.Count==0)return false;
            var restrictions=Activations.ActionRestrictions;
            var taunt=restrictions.GetActive(actor.Id);
            if(taunt is not null&&restrictions.SourceDefinitelyInvalid(taunt))taunt=null;
            return Characters.Values.Any(c=>!c.IsDefeated&&c.TeamId!=actor.TeamId&&c.TacticalPosition is { } at&&range.Contains(at)
                &&(taunt is null||taunt.SourceCharacterId==c.Id)&&SmokeVisibility.CanTargetThroughVisibility(actor,Visibility(c.Id),false));
        }
    }
    private (AttackIntent Intent,CombatExchangeRequest Request,AttackConfiguration Attack) AttackContext(Character actor,Character target,string actionId="ordinary_attack")
    {
        var attack=DisarmEligibility.GetEffectiveAttack(actor,Loadout(actor.Id),AssassinProfile.Unarmed);
        var counter=DisarmEligibility.GetEffectiveAttack(target,Loadout(target.Id),AssassinProfile.Unarmed);
        // Capture legality before the synchronous command marks the session busy.
        bool requiredTargetAvailable=Activations.ActionRestrictions.GetActive(actor.Id)!=null&&HasAttackTarget;
        var intent=new AttackIntent(actor,target,actionId,Activations,true,
            new(AbilityTargetType.Character,false,AbilityTargetTeam.Enemy,true,true,false,false),
            requiredAttack:()=>Activations.ActionRestrictions.GetActive(actor.Id) is { } taunt
                ?new(taunt.SourceCharacterId,true,true,requiredTargetAvailable):null,
            mapTargetLegal:()=>_developmentOpenTargeting
                ?MapAllowsAttack(actor.TacticalPosition!.Value,target.TacticalPosition!.Value)&&SmokeVisibility.CanTargetThroughVisibility(actor,Visibility(target.Id),false)
                :null);
        var request=new CombatExchangeRequest(actor,target,attack.Type,attack.Power,attack.Category,counter.Category,attack.BaseAccuracy,
            counter.Type,counter.Power,counter.BaseAccuracy,counter.MinimumRange,counter.MaximumRange,
            checked((int)actor.TacticalPosition!.Value.ManhattanDistanceTo(target.TacticalPosition!.Value)),true,false,
            IncomingAttackPermitsFollowUps:true,AttackerUnarmedAttack:AssassinProfile.Unarmed,DefenderUnarmedAttack:AssassinProfile.Unarmed,
            OpeningEvasionModifier:Dodge(target),CounterattackEvasionModifier:Dodge(actor),Sanctuary:SanctuaryDefenseContext.FromActivations(Activations),
            AttackerOnModifyingTerrain:IsModifyingTerrain(actor.TacticalPosition!.Value),DefenderOnModifyingTerrain:IsModifyingTerrain(target.TacticalPosition!.Value));
        return(intent,request,attack);
    }
    public MobaAttackPreview PreviewAttack(string targetId)
    {
        MobaAttackPreview Reject(BattlefieldOutcome outcome,string why)=>new(outcome,why,SelectedFixtureId,targetId);
        if(!CanAttack||Activations.ActiveCharacter!=SelectedCharacter)return Reject(BattlefieldOutcome.Rejected,"Enter Attack mode with an eligible selected unit first.");
        if(!Characters.TryGetValue(targetId,out var target))return Reject(BattlefieldOutcome.Rejected,"Unknown target.");
        var actor=SelectedCharacter!;
        if(!SmokeVisibility.CanTargetThroughVisibility(actor,Visibility(target.Id),false))return Reject(BattlefieldOutcome.Rejected,"Target is invisible in smoke; direct attacks are not legal.");
        if(actor.TacticalPosition is null||target.TacticalPosition is null)return Reject(BattlefieldOutcome.Unresolved,"Missing tactical positions.");
        try
        {
            var context=AttackContext(actor,target);
            var preview=_attacks.Preview(context.Intent,context.Request,context.Attack);
            if(!preview.CanExecute)
            {
                var reason=preview.Targeting?.RejectionReason;
                bool unresolved=reason is AbilityTargetingRejectionReason.MissingRequiredTargetInformation or AbilityTargetingRejectionReason.UnresolvedLineOfSight
                    or AbilityTargetingRejectionReason.UnresolvedElevation or AbilityTargetingRejectionReason.UnresolvedRange or AbilityTargetingRejectionReason.UnresolvedTargetingRule
                    ||preview.Validation.Outcome==AttackIntentOutcome.TauntContextUnresolved;
                return Reject(unresolved?BattlefieldOutcome.Unresolved:BattlefieldOutcome.Rejected,$"{preview.Validation.Outcome}: {reason}");
            }
            var r=context.Request;var a=context.Attack;
            var strikes=CombatExchangeResolver.Forecast(r);
            var opening=strikes[0];
            return new(BattlefieldOutcome.Ready,"Review the potential strikes, then choose Fight or Back.",actor.Id,target.Id,
                r.Distance,a.MinimumRange,a.MaximumRange,opening.HitChance,opening.Damage) {Strikes=strikes};
        }
        catch(Exception error) when(error is ArgumentException or InvalidOperationException or OverflowException)
        {return Reject(BattlefieldOutcome.Unresolved,error.Message);}
    }
    public BattlefieldAttackResult ExecuteBasicAttack(string requestId,string targetId)
    {
        using var timing=BeginTimedCommand();if(!timing.Accepted)return new(BattlefieldOutcome.Rejected,"Activation timed out; unconfirmed attack rejected.");
        ArgumentException.ThrowIfNullOrWhiteSpace(requestId);
        if(Victory.IsFinished)return new(BattlefieldOutcome.Rejected,"Match finished.");
        if(_attackAttempts.Contains(requestId))return new(BattlefieldOutcome.AlreadyProcessed,"Attack request was already attempted.");
        var preview=PreviewAttack(targetId);
        if(!preview.CanExecute)return new(preview.Outcome,preview.Reason);
        var actor=SelectedCharacter!;var target=Characters[targetId];
        var context=AttackContext(actor,target);
        int attackRound=Round;
        var actorBefore=MobaUnitPresentation.Capture(actor);var targetBefore=MobaUnitPresentation.Capture(target);
        _attackAttempts.Add(requestId);_resolvingAttack=true;
        try
        {
            var result=_attacks.Execute(context.Intent,context.Request,context.Attack);
            if(result.Combat is { } resolved)
            {
                ApplySmokeAttackReveal(actor,target,resolved);
                CombatHistory.Append(MobaCombatFeedback.Interpret(requestId,attackRound,resolved,actorBefore,targetBefore,
                    MobaUnitPresentation.Capture(actor),MobaUnitPresentation.Capture(target)));
                RecordCombatObjectives(requestId,actor.Id,target.Id,resolved);
            }
            if(!result.Completed)
            {
                if(result.Combat is not null)
                {RequiresManualRecovery=true;return new(BattlefieldOutcome.PartiallyApplied,"Combat resolved but action completion failed; actual HP retained. Manual recovery required.",result.Combat);}
                return new(BattlefieldOutcome.Rejected,result.Validation.Outcome.ToString());
            }
            SelectedFixtureId=null;
            var combat=result.Combat!;
            var next=AdvanceCompletedRound();
            string feedback=$"{actor.Name} → {target.Name}: {(combat.OpeningStrike.Hit?"HIT":"MISS")}; HP -{combat.DefenderHealthLost}, shield -{combat.OpeningShieldAbsorbed}; "+
                $"target {target.CurrentHealth}/{target.BaseStats.MaxHealth} HP. Counter: {combat.CounterattackOccurred}; follow-up: {combat.FollowUpOccurred}. Activation ended.";
            return new(next.Outcome==BattlefieldOutcome.Completed?BattlefieldOutcome.Completed:next.Outcome,feedback+next.Reason,combat);
        }
        catch(Exception error)
        {RequiresManualRecovery=true;return new(BattlefieldOutcome.PartiallyApplied,$"Attack failed: {error.Message}. Actual HP retained; restart/manual recovery required. No replay.");}
        finally{_resolvingAttack=false;}
    }
}
