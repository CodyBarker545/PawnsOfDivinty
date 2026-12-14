using System;
using System.Linq;
using PawnsOfDivinity.Core.Abilities;
using PawnsOfDivinity.Core.Characters;
using PawnsOfDivinity.Core.Turns;

namespace PawnsOfDivinity.Gameplay.Levels;

/// <summary>
/// What the player has lined up but not confirmed. Submitted by the view; the session revalidates every part
/// through the ordinary commands when the clock runs out. A move already walked on screen needs no replay.
/// </summary>
public sealed record MobaTimeoutIntent(string ActorId,MobaMovementPlan? Move=null,bool MoveAlreadyShown=false,string? AttackTargetId=null,
    GridPosition? AbilityDestination=null,string? AbilityTargetId=null,CastleTransferPlan? Teleport=null);

public sealed partial class MobaHotseatSession
{
    public TacticalActivationTimer ActivationTimer {get;private set;}=null!;
    private IActivationTimeSource _timeSource=null!;
    private long _activationSerial=1,_combatClockSequence;
    private int _commandDepth;
    private bool _processingTimeout;
    public long TimeoutCount {get;private set;}
    public string LastTimeoutMessage {get;private set;}="";
    public string? LastTimeoutActorId {get;private set;}
    /// <summary>Combat record produced by the last timeout, for playback; null when nothing was attacked.</summary>
    public string? LastTimeoutCombatId {get;private set;}
    /// <summary>The pending choice to carry out if time runs out. Null simply ends the activation.</summary>
    public MobaTimeoutIntent? TimeoutIntent {get;set;}
    public CombatClockPresentation? PendingCombatClockPresentation {get;private set;}
    private void InitializeTimer(ActivationTimerConfiguration config,IActivationTimeSource? source)
    {_timeSource=source??new MonotonicActivationTimeSource();ActivationTimer=new(config,_timeSource);PulseClock();}
    private bool _stagedMovementPresenting;
    /// <summary>Holds the clock while the view walks an uncommitted move, matching committed movement playback.</summary>
    public bool StagedMovementPresenting
    {
        get=>_stagedMovementPresenting;
        set{if(_stagedMovementPresenting==value)return;PulseClock();_stagedMovementPresenting=value;PulseClock();}
    }
    private ActivationTimerPause ClockPause=>_commandDepth>0||_processingTimeout?ActivationTimerPause.Command:RequiresManualRecovery?ActivationTimerPause.Recovery:
        PendingVisualMovement is not null||_stagedMovementPresenting?ActivationTimerPause.MovementPresentation:PendingCombatClockPresentation is not null?ActivationTimerPause.CombatPresentation:ActivationTimerPause.None;
    private void PulseClock()=>ActivationTimer?.Pulse(_activationSerial,Round,
        Lifecycle.CurrentPhase==RoundPhase.AlternatingActivations?CurrentPlayer:null,ClockPause,Victory.IsFinished);
    /// <summary>Synchronous polling: at most one timeout per pulse; no frame/callback can spend a later turn.</summary>
    public bool UpdateActivationTimer()
    {
        if(FreeTesting)return false;
        PulseClock();
        if(_processingTimeout||_commandDepth>0||!ActivationTimer.Expired)return false;
        _processingTimeout=true;
        try
        {
            var actor=Activations.ActiveCharacter??(SelectedCharacter is { } selected&&CanSelect(selected.Id)?selected:null)
                ??Characters.Values.Where(c=>CanSelect(c.Id)).OrderBy(c=>c.Id,StringComparer.Ordinal).FirstOrDefault();
            if(actor is null)return false;
            long serial=_activationSerial;int records=CombatHistory.Records.Count;
            LastTimeoutActorId=actor.Id;
            string? done=CarryOutTimeoutIntent(actor);
            LastTimeoutCombatId=CombatHistory.Records.Count>records?CombatHistory.Records[^1].RequestId:null;
            if(_activationSerial!=serial||RequiresManualRecovery)
            {SelectedFixtureId=null;TimeoutCount++;LastTimeoutMessage=$"TIME UP: {done}";return true;}
            if(Activations.ActiveCharacter is null)Activations.StartActivation(actor);
            Activations.ForfeitActivationForTimeout();SelectedFixtureId=null;TimeoutCount++;
            var next=AdvanceCompletedRound();
            LastTimeoutMessage=$"TIME UP: {actor.Name} [{actor.Id}] ended its activation where it stands."+next.Reason;
            return true;
        }
        catch(InvalidOperationException error)
        {RequiresManualRecovery=true;LastTimeoutMessage=$"Timer could not complete the production activation: {error.Message} Reset/recovery required.";return false;}
        finally{_processingTimeout=false;PulseClock();}
    }
    /// <summary>Runs the pending move and action as normal validated commands. Anything no longer legal is skipped.</summary>
    private string? CarryOutTimeoutIntent(Character actor)
    {
        var intent=TimeoutIntent;TimeoutIntent=null;
        if(intent is null||intent.ActorId!=actor.Id||SelectedFixtureId!=actor.Id)return null;
        if(intent.Move is { } plan)
        {
            if(CommitMovement(plan).Outcome!=MovementOutcome.Completed)return null;
            if(!intent.MoveAlreadyShown)return null; // The view still has to walk it; a hovered tile carries no action.
            PendingVisualMovement=null;
        }
        string request=$"timeout-{_activationSerial}";
        if(intent.Teleport is { } teleport)return ExecuteTransfer(request,teleport).Reason;
        if(intent.AttackTargetId is { } target)return ExecuteBasicAttack(request,target).Reason;
        if(TargetedAbilityId is not null&&(intent.AbilityDestination is not null||intent.AbilityTargetId is not null||TargetedAbilityId=="provoking_roar"))
            return ExecuteAbility(request,intent.AbilityDestination,intent.AbilityTargetId).Reason;
        return null;
    }
    private sealed class TimedCommand : IDisposable
    {
        private readonly MobaHotseatSession _session;
        public bool Accepted {get;}
        public TimedCommand(MobaHotseatSession session)
        {
            _session=session;
            if(session._commandDepth==0&&!session._processingTimeout&&session.UpdateActivationTimer())return;
            Accepted=true;session._commandDepth++;session.PulseClock();
        }
        public void Dispose(){if(!Accepted)return;_session.PulseClock();_session._commandDepth--;_session.PulseClock();}
    }
    private TimedCommand BeginTimedCommand()=>new(this);
    public BattlefieldCommandResult SetDevelopmentTimerPaused(bool paused)
    {
        if(FreeTesting)return new(BattlefieldOutcome.Rejected,"Timer is disconnected in free testing.");
        if(Victory.IsFinished||_commandDepth>0||_processingTimeout)return new(BattlefieldOutcome.Rejected,"Timer controls are unavailable during a command or after victory.");
        UpdateActivationTimer();ActivationTimer.DevelopmentPaused=paused;PulseClock();
        return new(BattlefieldOutcome.Completed,paused?"DEV activation clock paused.":"DEV activation clock resumed.");
    }
    public BattlefieldCommandResult SetDevelopmentTimerEnabled(bool enabled)
    {
        if(FreeTesting)return new(BattlefieldOutcome.Rejected,"Timer is disconnected in free testing.");
        if(Victory.IsFinished||_commandDepth>0||_processingTimeout)return new(BattlefieldOutcome.Rejected,"Timer controls are unavailable during a command or after victory.");
        UpdateActivationTimer();ActivationTimer.Enabled=enabled;PulseClock();
        return new(BattlefieldOutcome.Completed,enabled?"DEV timer enabled; same activation allowance resumes.":"DEV untimed hotseat mode enabled.");
    }
    public CombatClockPresentation? HoldClockForCombatPresentation(string requestId)
    {
        if(Victory.IsFinished||!CombatHistory.Records.Any(r=>r.RequestId==requestId))return null;
        UpdateActivationTimer();PendingCombatClockPresentation=new(ActivationTimer.MatchId,++_combatClockSequence);PulseClock();return PendingCombatClockPresentation;
    }
    public bool AcknowledgeCombatClockPresentation(CombatClockPresentation token)
    {
        if(token!=PendingCombatClockPresentation||token.MatchId!=ActivationTimer.MatchId)return false;
        PulseClock();PendingCombatClockPresentation=null;PulseClock();return true;
    }
}
