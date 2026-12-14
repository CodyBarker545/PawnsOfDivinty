using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using PawnsOfDivinity.Gameplay;
using PawnsOfDivinity.Gameplay.Levels;

public partial class MobaBetaBattlefield
{
    [Export] public BetaScoringSettings DevelopmentScoring {get;set;}=new();
    private Label _vp=null!,_territoryNotice=null!,_winnerText=null!,_scoreDebug=null!;
    private PanelContainer _victoryPanel=null!;
    private Button _transfer=null!;
    private readonly List<CastleTransferPlan> _transferPlans=new();
    private readonly Dictionary<string,Label3D> _zoneMarkers=new();
    private bool _transferMode;
    private long _transferSequence;
    private bool _captureObjectives;

    private void BuildTerritoryHud()
    {
        _vp=MobaTacticalHud.Text(_hud.TopRight,"",14);_hud.TopRight.MoveChild(_vp,0);
        _scoreDebug=MobaTacticalHud.Text(_hud.Developer,"",12);_scoreDebug.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        _territoryNotice=new Label {AutowrapMode=TextServer.AutowrapMode.WordSmart};_territoryNotice.AddThemeFontSizeOverride("font_size",14);_hud.Developer.AddChild(_territoryNotice);
        _transfer=MobaTacticalHud.Command(_hud.Commands,"Teleport");MobaTacticalHud.BindCommand(_transfer,ToggleTransfer);
        foreach(var zone in Session.Control.AllZones())
        {
            var castle=Layout.Castles.SingleOrDefault(c=>c.Id==zone.Id);var cells=castle?.CaptureCells??Layout.Objective;
            var center=cells.Select(c=>CellPosition(c)).Aggregate(Vector3.Zero,(a,b)=>a+b)/cells.Count;
            // Banners sit toward the south edge, clear of capture occupants' health/nameplates.
            var banner=castle is null?center+new Vector3(0,.6f,(float)Layout.Board.CellSize*2)
                :new Vector3(center.X,1.3f,CellPosition(new(0,castle.Footprint.Max(p=>p.Y))).Z);
            var marker=new Label3D {Name="RuntimeControl_"+zone.Id,Position=banner,Billboard=BaseMaterial3D.BillboardModeEnum.Enabled,
                NoDepthTest=true,FontSize=20,PixelSize=.006f,OutlineSize=4};AddChild(marker);_zoneMarkers.Add(zone.Id,marker);
        }
        foreach(var container in new[]{"Objectives","Castles"})
            foreach(var label in GetNode(container).FindChildren("*","Label3D",true,false).OfType<Label3D>())label.Visible=false;
        var victoryCanvas=new CanvasLayer {Layer=20};AddChild(victoryCanvas);
        _victoryPanel=new PanelContainer {Visible=false,AnchorLeft=.5f,AnchorRight=.5f,AnchorTop=.5f,AnchorBottom=.5f,OffsetLeft=-240,OffsetRight=240,OffsetTop=-100,OffsetBottom=100};victoryCanvas.AddChild(_victoryPanel);
        var column=new VBoxContainer();_victoryPanel.AddChild(column);_winnerText=new Label {HorizontalAlignment=HorizontalAlignment.Center};_winnerText.AddThemeFontSizeOverride("font_size",24);column.AddChild(_winnerText);
        var reset=new Button {Text="Reset Match (DEV)",FocusMode=Control.FocusModeEnum.None};reset.Pressed+=ResetMatch;column.AddChild(reset);
    }
    private void RefreshTerritoryHud()
    {
        var v=Session.Victory;var p=v.Profile;
        _vp.Text=$"BLUE {v.BlueVP}/15 VP · RED {v.RedVP}/15 VP";
        _scoreDebug.Text=$"Pending Blue +{v.Pending(1)}, Red +{v.Pending(2)} · DEV K{p.DefeatPoints}/C{p.CastleCapturePoints}/F{p.ForwardCastleHoldPoints}/O{p.CentralHoldPoints} · round-end awards";
        _vp.TooltipText=p.Label+". Central control requires living uncontested occupation (development policy).";
        foreach(var zone in Session.Control.AllZones())
        {
            if (zone.Id == Session.Control.ObjectiveId && GetNodeOrNull<Node>("WorldEffects") is { } effects
                && effects.HasMethod("set_center_control"))
                effects.Call("set_center_control", zone.OwnerTeamId ?? 0, zone.Contested);
            string owner=zone.OwnerTeamId==1?"BLUE":zone.OwnerTeamId==2?"RED":"NEUTRAL";
            _zoneMarkers[zone.Id].Text=$"{(zone.IsHome?"HOME":zone.Id==Session.Control.ObjectiveId?"CRYSTAL":"FORT")} · {owner}{(zone.Contested?" · CONTESTED":"")}";
            _zoneMarkers[zone.Id].Modulate=zone.Contested?Colors.Orange:zone.OwnerTeamId==1?new(.3f,.8f,1):zone.OwnerTeamId==2?new(1,.4f,.4f):Colors.White;
        }
        _territoryNotice.Text=Session.TerritoryHistory.Count>0?string.Join(" · ",Session.TerritoryHistory.TakeLast(2)):"Capture: finish movement in an uncontested forward zone. DEV objective/occupied fort VP settle at round end.";
        if(v.IsFinished&&!_victoryPanel.Visible&&v.WinnerTeamId is { } winningTeam)
            foreach(var view in _fixtures.Where(f=>f.TeamId==winningTeam&&f.RuntimeCharacter is {IsDefeated:false}))
                view.AnimationController.Request(PawnsOfDivinity.Gameplay.Levels.CharacterAnimationState.Victory);
        _victoryPanel.Visible=v.IsFinished;
        _winnerText.Text=(v.WinnerTeamId is { } winner?$"PLAYER {winner} WINS":"DRAW — DEV TIE POLICY")+$"\nBlue {v.BlueVP} · Red {v.RedVP}\nRound {Session.Round} · match finished";
        if(!Session.CanAttack)_transferMode=false;
        // Teleport joins the unit menu inside a friendly castle. A walked (even uncommitted) unit cannot use it this turn.
        _transfer.Visible=FromPlannedCell(()=>Session.InTeleportZone);
        _transfer.Disabled=!_transferMode&&(_plannedMove is not null||!MobaCommandPresentation.CanTeleport(Session));
        _transferPlans.Clear();
        if(_transferMode)
            _transferPlans.AddRange(Layout.Castles.SelectMany(castle=>castle.DeploymentCells.Select(cell=>Session.PreviewTransfer(castle.Id,cell)))
                .Where(preview=>preview.CanExecute).Select(preview=>preview.Plan!));
    }
    private void ToggleTransfer()
    {
        CancelAbilityUi();
        if(_transferMode){_transferMode=false;_message.Text="Teleport cancelled; choose another action.";}
        else{var result=Session.BeginTransferTargeting();_message.Text=result.Reason;_transferMode=result.Outcome==BattlefieldOutcome.Completed;_attackMode=false;_attackTargetId=null;}
        RefreshMatchHud();UpdateMovementOverlay(null);
    }
    private void TeleportTo(PawnsOfDivinity.Core.Abilities.GridPosition? tile)
    {
        if(_transferPlans.FirstOrDefault(p=>p.DeploymentCell==tile) is not { } plan)
        {_message.Text="Click a highlighted tile, or press Backspace to go back.";return;}
        var result=Session.ExecuteTransfer($"ui-transfer-{++_transferSequence}",plan);_message.Text=result.Reason;
        if(result.Outcome is BattlefieldOutcome.Completed or BattlefieldOutcome.PartiallyApplied)_fixtures.Single(f=>f.CharacterId==plan.ActorId).ReconcileToRuntime(Layout.Board);
        if(result.Outcome==BattlefieldOutcome.Completed)_transferMode=false;
        RefreshMatchHud();UpdateMovementOverlay(null);
    }
    // Development-only native checks/captures stage positions in memory; never save the source scene.
    private void StageCastleTransferDemonstration(bool captureDestination=false)
    {
        ResetMatch();
        if(captureDestination)
        {
            // Cliffside starts with neutral forts. Capture the destination through
            // normal movement, then alternate activations back to the transferring unit.
            Session.Characters["gentle_guardian"].SetTacticalPosition(new(8,9));
            _fixtures.Single(f=>f.CharacterId=="gentle_guardian").ReconcileToRuntime(Layout.Board);
            RunCommand(()=>Session.Select("gentle_guardian"));MoveAt(new(8,10));AdvanceMovementViews(20);RefreshMatchHud();
            if(Session.Control.Castle("blue_forward").OwnerTeamId!=1)
                throw new InvalidOperationException("Transfer smoke destination must be captured by movement.");
            _endActivation.EmitSignal(Button.SignalName.Pressed);
            RunCommand(()=>Session.Select(Session.Characters.Values.First(c=>Session.CanSelect(c.Id)).Id));
            _endActivation.EmitSignal(Button.SignalName.Pressed);
        }
        Session.Characters["hooded_assassin"].SetTacticalPosition(new(19,10));
        _fixtures.Single(f=>f.CharacterId=="hooded_assassin").ReconcileToRuntime(Layout.Board);
        RunCommand(()=>Session.Select("hooded_assassin"));MoveAt(new(20,10));AdvanceMovementViews(20);RefreshMatchHud();
        SelectNextRound("hooded_assassin");
        _focus=CellPosition(new(20,10));_camera.Size=17;UpdateCamera();
    }
    /// <summary>Passes every remaining activation, then selects the unit in the next round with its movement unused.</summary>
    private void SelectNextRound(string id)
    {
        int round=Session.Round;
        _endActivation.EmitSignal(Button.SignalName.Pressed);
        for(int passes=0;passes<20&&!(Session.Round>round&&Session.CanSelect(id));passes++)
        {RunCommand(()=>Session.Select(Session.Characters.Values.First(c=>Session.CanSelect(c.Id)).Id));_endActivation.EmitSignal(Button.SignalName.Pressed);}
        RunCommand(()=>Session.Select(id));
    }
    private void StageObjectiveVictoryDemonstration()
    {
        ResetMatch();Session.Characters["gentle_guardian"].SetTacticalPosition(new(8,12));
        _fixtures.Single(f=>f.CharacterId=="gentle_guardian").ReconcileToRuntime(Layout.Board);
        RunCommand(()=>Session.Select("gentle_guardian"));MoveAt(new(8,11));AdvanceMovementViews(20);RefreshMatchHud();_endActivation.EmitSignal(Button.SignalName.Pressed);
        RunCommand(()=>Session.Select(Session.Characters.Values.First(c=>Session.CanSelect(c.Id)).Id));_endActivation.EmitSignal(Button.SignalName.Pressed);
        Session.Characters["hooded_assassin"].SetTacticalPosition(new(14,9));_fixtures.Single(f=>f.CharacterId=="hooded_assassin").ReconcileToRuntime(Layout.Board);
        RunCommand(()=>Session.Select("hooded_assassin"));MoveAt(new(14,10));AdvanceMovementViews(20);RefreshMatchHud();_endActivation.EmitSignal(Button.SignalName.Pressed);
        for(int commands=0;!Session.Victory.IsFinished&&commands<500;commands++)
        {RunCommand(()=>Session.Select(Session.Characters.Values.First(c=>Session.CanSelect(c.Id)).Id));_endActivation.EmitSignal(Button.SignalName.Pressed);}
        if(!Session.Victory.IsFinished)throw new InvalidOperationException("Victory demo requires a development profile with positive occupied-fort/central round awards.");
        ResetCamera();RefreshMatchHud();
    }
    private void StageContestedCaptureDemonstration()
    {
        ResetMatch();Session.Characters["hooded_assassin"].SetTacticalPosition(new(19,10));Session.Characters["nigel"].SetTacticalPosition(new(21,10));
        foreach(string id in new[]{"hooded_assassin","nigel"})_fixtures.Single(f=>f.CharacterId==id).ReconcileToRuntime(Layout.Board);
        RunCommand(()=>Session.Select("hooded_assassin"));MoveAt(new(20,10));AdvanceMovementViews(20);RefreshMatchHud();
        _focus=CellPosition(new(20,10));_camera.Size=17;UpdateCamera();
    }
    private void CompleteContestedCaptureDemonstration()
    {
        var target=Session.Characters["nigel"];target.TakeDamage(target.CurrentHealth-1);ToggleAttackMode();_attackTargetId=target.Id;RefreshMatchHud();_confirmAttack.EmitSignal(Button.SignalName.Pressed);
    }
    private void VerifyObjectiveSmoke()
    {
        void Check(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        int? InitialOwner(BetaCastle castle)=>castle.InitialTeamId==0?null:castle.InitialTeamId;
        StageCastleTransferDemonstration(captureDestination:true);Check(Session.Control.Castle("red_forward").OwnerTeamId==1&&_zoneMarkers["red_forward"].Text.Contains("BLUE"),"Movement captures castle and updates owner marker");
        Check(_territoryNotice.Text.Contains("captured red_forward"),"Capture notification");
        PlanMove(new(21,10));AdvanceMovementViews(20);RefreshMatchHud();
        Check(_transfer.Visible&&_transfer.Disabled,"Teleport is greyed out after moving");
        GoBack();Check(!_transfer.Disabled,"Undoing the move restores Teleport");
        ToggleTransfer();var arrivals=_transferPlans.Where(p=>p.DestinationCastleId=="blue_forward").Select(p=>p.DeploymentCell).ToArray();
        Check(arrivals.Length>0&&_warpZone.SetEquals(_transferPlans.Select(p=>p.DeploymentCell)),"Teleport highlights every free arrival tile");
        var arrival=arrivals[^1];ResetCamera();SelectAt(WorldToScreen(CellPosition(arrival)));
        Check(Session.Characters["hooded_assassin"].TacticalPosition==arrival&&_fixtures.Single(f=>f.CharacterId=="hooded_assassin").GlobalPosition==CellPosition(arrival),"Transfer synchronizes authoritative position and visual");
        Check(Session.CurrentPlayer==2&&Session.Characters["hooded_assassin"].HasActedThisRound,"Transfer consumes Main Action and ends activation");
        StageContestedCaptureDemonstration();Check(_zoneMarkers["red_forward"].Text.Contains("CONTESTED")&&_transfer.Disabled&&Session.Control.Castle("red_forward").OwnerTeamId==InitialOwner(Layout.Castles.Single(c=>c.Id=="red_forward")),"Contested feedback blocks transfer without changing owner");
        CompleteContestedCaptureDemonstration();Check(Session.Control.Castle("red_forward").OwnerTeamId==1&&!Session.Control.Castle("red_forward").Contested&&_territoryNotice.Text.Contains("captured red_forward"),"Final defender defeat immediately captures and notifies");
        StageObjectiveVictoryDemonstration();Check(Session.Victory.WinnerTeamId==1&&_victoryPanel.Visible&&_winnerText.Text.Contains("WINS"),"End-round objective scoring presents victory overlay");
        Check(_vp.Text.Contains($"BLUE {Session.Victory.BlueVP}/15 VP")&&_endActivation.Disabled&&_attack.Disabled&&_transfer.Disabled,"Final VP HUD and gameplay locks");
        Check(Session.MoveTo(new(14,9)).Outcome==PawnsOfDivinity.MovementOutcome.Rejected,"Movement rejected after victory");
        var pose=(_focus,_yaw,_camera.Size);int markers=_zoneMarkers.Count;_resetMatch.EmitSignal(Button.SignalName.Pressed);
        Check(!Session.Victory.IsFinished&&Session.Victory.BlueVP==0&&Session.Victory.RedVP==0&&!_victoryPanel.Visible,"Reset clears victory and VP");
        Check(Layout.Castles.All(c=>Session.Control.Castle(c.Id).OwnerTeamId==InitialOwner(c))&&Session.Control.Objective.OwnerTeamId is null&&_zoneMarkers.Count==markers&&(_focus,_yaw,_camera.Size)==pose,"Reset restores authored ownership/neutral center, preserves camera and reuses marker nodes");
        GD.Print("CASTLE TRANSFER SMOKE PASSED: captured friendly destination, Main Action/activation completion, contested restrictions and authored ownership reset.");
    }
}
