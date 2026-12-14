using Godot;
using System;
using System.Linq;
using PawnsOfDivinity.Gameplay;
using PawnsOfDivinity.Gameplay.Levels;

public partial class MobaBetaBattlefield
{
    [Export] public BetaActivationTimerSettings DevelopmentTimer {get;set;}=new();
    private Label _timerLabel=null!;
    private CheckBox _timerEnabled=null!;
    private Button _timerPause=null!;
    private long _seenTimeout;
    private CombatClockPresentation? _combatClockToken;
    private sealed class SmokeTime : IActivationTimeSource {public double NowSeconds {get;set;}}
    private SmokeTime? _captureTime;
    private bool _captureTimer;
    private void BuildTimerHud()
    {
        _timerLabel=_hud.Timer;
        _timerEnabled=new CheckBox {Text="Activation timer (DEV)",FocusMode=Control.FocusModeEnum.None};_hud.Developer.AddChild(_timerEnabled);
        _timerEnabled.Toggled+=enabled=>{_message.Text=Session.SetDevelopmentTimerEnabled(enabled).Reason;RefreshMatchHud();UpdateMovementOverlay(null);};
        _timerPause=MobaTacticalHud.Command(_hud.Developer,"Pause (DEV)");
        _timerPause.Pressed+=()=>{_message.Text=Session.SetDevelopmentTimerPaused(!Session.ActivationTimer.DevelopmentPaused).Reason;RefreshMatchHud();UpdateMovementOverlay(null);};
    }
    private void RefreshTimerHud()
    {
        _timerLabel.Visible=!Session.FreeTesting;_timerEnabled.Visible=!Session.FreeTesting;_timerPause.Visible=!Session.FreeTesting;
        if(Session.FreeTesting){_timerEnabled.Disabled=true;_timerPause.Disabled=true;return;}
        if(_seenTimeout!=Session.TimeoutCount)
        {
            _seenTimeout=Session.TimeoutCount;PresentTimeoutOutcome();_pendingSelection=null;_attackMode=false;_attackTargetId=null;_transferMode=false;_hoverPlan=null;
            CancelAbilityUi();
            _message.Text=Session.LastTimeoutMessage;
        }
        var timer=Session.ActivationTimer;
        string state=timer.Stopped?"STOPPED":!timer.Enabled?"UNTIMED":$"{(int)System.Math.Ceiling(timer.RemainingSeconds)/60}:{(int)System.Math.Ceiling(timer.RemainingSeconds)%60:00}"+(timer.Pause!=ActivationTimerPause.None?" · PAUSED":"");
        _timerLabel.Text=state;
        _timerLabel.TooltipText=$"DEV activation clock: {timer.RemainingSeconds:F2}/{timer.Configuration.DurationSeconds:0.##} seconds. Selection and targeting consume the same allowance. {Session.LastTimeoutMessage}";
        _timerLabel.Modulate=timer.IsUrgent?Colors.OrangeRed:timer.Pause!=ActivationTimerPause.None?Colors.LightGray:Colors.White;
        _timerEnabled.SetPressedNoSignal(timer.Enabled);_timerEnabled.Disabled=timer.Stopped;
        _timerPause.Text=timer.DevelopmentPaused?"Resume (DEV)":"Pause (DEV)";_timerPause.Disabled=!timer.Enabled||timer.Stopped;
    }
    private void AdvanceActivationClock()
    {
        if(_combatClockToken is { } token&&!_combatHud.CombatPlaying&&_combatHud.FloatingCount==0)
        {Session.AcknowledgeCombatClockPresentation(token);_combatClockToken=null;}
        Session.TimeoutIntent=CurrentIntent();
        Session.UpdateActivationTimer();
    }
    /// <summary>What the player is looking at right now: a chosen option first, otherwise the one under the cursor.</summary>
    private MobaTimeoutIntent? CurrentIntent()
    {
        if(Session.SelectedFixtureId is not { } actor)return null;
        var intent=new MobaTimeoutIntent(actor,_plannedMove??_hoverPlan,_plannedMove is not null);
        if(_transferMode)return intent with {Move=null,Teleport=_transferPlans.FirstOrDefault(p=>p.DeploymentCell==_hoverCell)};
        if(_attackMode)return intent with {AttackTargetId=_attackTargetId??_hoverUnit};
        if(!_abilityMode)return intent;
        return Session.TargetedAbilityId!=PawnsOfDivinity.Core.Characters.Definitions.GentleGuardian.HealingLightId
            ?intent with {AbilityDestination=_abilityDestination??_hoverCell}:intent with {AbilityTargetId=_abilityTarget??_hoverUnit};
    }
    /// <summary>Shows what the session did at zero. Positions and damage are already final here.</summary>
    private void PresentTimeoutOutcome()
    {
        _plannedMove=null;Session.StagedMovementPresenting=false;
        if(FindPawn(Session.LastTimeoutActorId) is not { } view)return;
        if(Session.PendingVisualMovement is { } move&&move.ActorId==view.CharacterId)view.PresentMovement(move,Layout.Board);
        else view.ReconcileToRuntime(Layout.Board);
        if(Session.LastTimeoutCombatId is { } id&&Session.CombatHistory.Records.LastOrDefault(r=>r.RequestId==id) is { } record)
        {_combatClockToken=Session.HoldClockForCombatPresentation(id);_combatHud.Present(record);}
    }
    private SmokeTime UseTimerSmokeClock()
    {
        var clock=new SmokeTime();Session=Session.CreateResetSession(timeSource:clock);ResetMatch();Session.SetDevelopmentTimerEnabled(true);RefreshMatchHud();return clock;
    }
    private void VerifyTimerSmoke()
    {
        void Check(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        var clock=UseTimerSmokeClock();double duration=Session.ActivationTimer.Configuration.DurationSeconds;
        void Step(double seconds){clock.NowSeconds+=seconds;AdvanceActivationClock();RefreshMatchHud();UpdateMovementOverlay(null);}
        Check(Session.ActivationTimer.PlayerId==1&&Math.Abs(Session.ActivationTimer.RemainingSeconds-duration)<.001,"Clock starts before selection");
        Step(duration*.2);RunCommand(()=>Session.Select("hooded_assassin"));Step(duration*.1);RunCommand(()=>Session.Select("gentle_guardian"));
        Check(Math.Abs(Session.ActivationTimer.RemainingSeconds-duration*.7)<.001,"Selection changes preserve remaining allowance");
        _pendingSelection=new Vector2(5,5);Step(duration*.7+.01);
        Check(Session.CurrentPlayer==2&&Session.Characters["gentle_guardian"].HasActedThisRound&&_pendingSelection is null,"Timeout forfeits selection and clears queued click");
        _timerPause.EmitSignal(Button.SignalName.Pressed);Step(100);Check(Session.ActivationTimer.DevelopmentPaused&&_timerLabel.Text.Contains("PAUSED"),"DEV pause control");
        _timerPause.EmitSignal(Button.SignalName.Pressed);_timerEnabled.ButtonPressed=false;Step(100);
        Check(!Session.ActivationTimer.Enabled&&_timerLabel.Text.Contains("UNTIMED")&&Session.TimeoutCount==1,"DEV untimed hotseat checkbox");
        _timerEnabled.ButtonPressed=true;
        RunCommand(()=>Session.Select("nigel"));MoveAt(Session.ReachableDestinations().First().Key);double before=Session.ActivationTimer.RemainingSeconds;
        Step(100);Check(Session.ActivationTimer.RemainingSeconds==before&&Session.IsPresentationBusy,"Movement playback does not waste countdown");
        AdvanceMovementViews(20);RefreshMatchHud();_endActivation.EmitSignal(Button.SignalName.Pressed);
        Session.Characters["hooded_assassin"].SetTacticalPosition(new(14,10));Session.Characters["nigel"].SetTacticalPosition(new(15,10));
        foreach(var id in new[]{"hooded_assassin","nigel"})_fixtures.Single(f=>f.CharacterId==id).ReconcileToRuntime(Layout.Board);
        RunCommand(()=>Session.Select("hooded_assassin"));ToggleAttackMode();_attackTargetId="nigel";RefreshMatchHud();int hp=Session.Characters["nigel"].CurrentHealth;
        int fights=Session.CombatHistory.Records.Count;
        Step(duration);Check(!_attackMode&&_attackTargetId is null&&Session.CombatHistory.Records.Count==fights+1&&Session.Characters["hooded_assassin"].HasActedThisRound
            &&_combatClockToken is not null,"Timeout carries out the attack being previewed and plays it back");
        Check(Session.Characters["nigel"].CurrentHealth<=hp,"Timeout attack uses the normal combat result");
        _combatHud._Process(100);AdvanceActivationClock();RefreshMatchHud();
        // A walked but unconfirmed move is kept, and a hovered blue tile is walked to.
        foreach(bool hovering in new[]{false,true})
        {
            var mover=Session.Characters.Values.First(c=>c.Id!="nigel"&&Session.CanSelect(c.Id));RunCommand(()=>Session.Select(mover.Id));
            var tile=_reachable.Keys.OrderBy(c=>c.X).ThenBy(c=>c.Y).First();
            if(hovering)UpdateMovementOverlay(tile);else{PlanMove(tile);AdvanceMovementViews(20);}
            Step(duration+.01);AdvanceMovementViews(20);RefreshMatchHud();
            Check(mover.TacticalPosition==tile&&mover.HasActedThisRound&&_plannedMove is null&&!Session.IsPresentationBusy
                &&FindPawn(mover.Id)!.GlobalPosition.DistanceTo(CellPosition(tile))<.01f,$"Timeout keeps the {(hovering?"hovered":"walked")} move");
        }
        var transferActor=Session.Characters.Values.First(c=>c.Id!="nigel"&&Session.CanSelect(c.Id));
        transferActor.SetTacticalPosition(new(7,10));_fixtures.Single(f=>f.CharacterId==transferActor.Id).ReconcileToRuntime(Layout.Board);
        RunCommand(()=>Session.Select(transferActor.Id));MoveAt(new(8,10));AdvanceMovementViews(20);RefreshMatchHud();SelectNextRound(transferActor.Id);ToggleTransfer();Check(_transferMode&&_transferPlans.Count>0,"Transfer preview setup");
        Step(duration);Check(!_transferMode&&_transferPlans.Count==0&&transferActor.TacticalPosition==new PawnsOfDivinity.Core.Abilities.GridPosition(8,10),"Timeout cancels transfer preview and keeps committed position");
        ResetMatch();Session.SetDevelopmentTimerEnabled(true);StageAttackDemonstration();ConfirmBasicAttack();before=Session.ActivationTimer.RemainingSeconds;Step(100);
        Check(Session.ActivationTimer.Pause==ActivationTimerPause.CombatPresentation&&Session.ActivationTimer.RemainingSeconds==before,"Floating combat playback pauses next player's clock");
        _combatHud._Process(100);AdvanceActivationClock();RefreshMatchHud();Check(Session.PendingCombatClockPresentation is null,"Playback acknowledgment releases pause");
        StageObjectiveVictoryDemonstration();Check(Session.ActivationTimer.Stopped&&_timerEnabled.Disabled&&_timerPause.Disabled,"Victory stops clock and DEV controls");Step(1000);
        Check(Session.ActivationTimer.Stopped,"No stale timeout after victory");ResetMatch();Check(!Session.ActivationTimer.Stopped&&Session.TimeoutCount==0&&Session.ActivationTimer.RemainingSeconds==duration,"Reset restores fresh timer/configuration");
        Session=Session.CreateResetSession(timeSource:new MonotonicActivationTimeSource());ResetMatch();
    }
}
