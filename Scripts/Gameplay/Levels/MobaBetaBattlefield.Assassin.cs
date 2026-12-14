using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using PawnsOfDivinity.Core.Abilities;
using PawnsOfDivinity.Core.Characters.Definitions;
using PawnsOfDivinity.Gameplay;
using PawnsOfDivinity.Gameplay.Levels;
using Cell=PawnsOfDivinity.Core.Abilities.GridPosition;

public partial class MobaBetaBattlefield
{
    [Export] public BetaAssassinSettings DevelopmentAssassin {get;set;}=new();
    private Button _abilitiesButton=null!,_confirmAbility=null!;
    private PanelContainer _abilityPanel=null!;
    private Button _rotateWall=null!;
    private Label _abilityInfo=null!,_abilityPreview=null!;
    private bool _abilitiesOpen,_abilityMode;
    private Button _cancelAbility=null!;
    private string? _abilityTarget;
    private Cell? _abilityDestination;
    private long _abilityRequest;
    private readonly Dictionary<Cell,MeshInstance3D> _smokeTiles=new(),_smokePreviewTiles=new(),_teleportTiles=new();
    private StandardMaterial3D _smokeMaterial=null!,_previewSmokeMaterial=null!,_teleportMaterial=null!,_chosenTeleportMaterial=null!;
    private bool _captureAssassin;
    private void BuildAssassinHud()
    {
        _abilitiesButton=new Button {Text="Ability",FocusMode=Control.FocusModeEnum.None};_hud.Commands.AddChild(_abilitiesButton);
        MobaTacticalHud.BindCommand(_abilitiesButton,()=>
        {
            if(_abilitiesOpen)CancelAbilityUi();else{_abilitiesOpen=true;_attackMode=false;_transferMode=false;_attackTargetId=null;if(_combatHud.HistoryExpanded)_combatHud.ToggleHistory();BeginAbilityUi();return;}
            RefreshMatchHud();UpdateMovementOverlay(null);
        });
        _abilityPanel=new PanelContainer {Visible=false};_hud.ContextHost.AddChild(_abilityPanel);_abilityPanel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var scroll=new ScrollContainer {HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};_abilityPanel.AddChild(scroll);
        var column=new VBoxContainer {SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};scroll.AddChild(column);
        _abilityInfo=new Label {AutowrapMode=TextServer.AutowrapMode.WordSmart};_abilityInfo.AddThemeFontSizeOverride("font_size",MobaHudStyle.Body);column.AddChild(_abilityInfo);
        _rotateWall=new Button {Text="Turn wall (R)",FocusMode=Control.FocusModeEnum.None};column.AddChild(_rotateWall);
        MobaTacticalHud.BindCommand(_rotateWall,RotateWall);
        var buttons=_hud.Commands;
        _confirmAbility=new Button {Text="Confirm Ability",FocusMode=Control.FocusModeEnum.None};buttons.AddChild(_confirmAbility);MobaTacticalHud.BindCommand(_confirmAbility,()=>CommitPlanThen(ConfirmAbilityUi));
        var cancel=new Button {Text="Cancel",FocusMode=Control.FocusModeEnum.None};buttons.AddChild(cancel);_cancelAbility=cancel;cancel.Pressed+=()=>{CancelAbilityUi();RefreshMatchHud();UpdateMovementOverlay(null);};
        _abilityPreview=new Label {AutowrapMode=TextServer.AutowrapMode.WordSmart};_abilityPreview.AddThemeFontSizeOverride("font_size",MobaHudStyle.Body);column.AddChild(_abilityPreview);
        _smokeMaterial=Overlay(new(.45f,.55f,.72f,.2f));_previewSmokeMaterial=Overlay(new(.65f,.4f,.95f,.16f));_teleportMaterial=Overlay(new(.1f,.85f,1,.55f));_chosenTeleportMaterial=Overlay(new(1,.78f,.2f,.86f));
    }
    private void CancelAbilityUi()
    {_abilitiesOpen=false;_abilityMode=false;_abilityTarget=null;_abilityDestination=null;Session.CancelTargeting();}

    // One aiming flow for every ability: tiles for things put on the board, a unit for single-target casts,
    // or nothing for a cast around the caster. A hovered option is only shown; a click locks it in.
    private bool AimsAtTile => Session.TargetedAbilityId is HoodedAssassin.SmokeBombId or GraveboundColossus.WailingRampartId
        or BeothukSpiritGuardian.SpiritFrostId;
    private bool AimsAtUnit => Session.TargetedAbilityId==GentleGuardian.HealingLightId;
    private bool AimLocked => AimsAtTile?_abilityDestination is not null:!AimsAtUnit||_abilityTarget is not null;
    private MobaAbilityPreview PreviewAim(Cell? tile,string? unit) =>
        FromPlannedCell(()=>Session.PreviewAbility(AimsAtTile?tile:null,AimsAtUnit?unit:null));

    private void AimAbilityAt(Cell? tile,string? unit)
    {
        if(!AimsAtTile&&!AimsAtUnit)return;
        var preview=PreviewAim(tile,unit);
        _abilityDestination=preview.CanExecute?tile:null;
        _abilityTarget=preview.CanExecute?unit:null;
        if(!AimsAtTile)_abilityDestination=null;else _abilityTarget=null;
        _message.Text=preview.CanExecute?"Confirm, press Enter, or pick another highlighted option. Backspace clears it."
            :AimsAtTile&&tile is null?"Choose a highlighted tile.":SmokeReason(preview)??preview.Reason;
        RefreshMatchHud();
    }
    private string? SmokeReason(MobaAbilityPreview preview) => preview.AbilityId!=HoodedAssassin.SmokeBombId?null
        :preview.Cells.Count!=25?"The full cloud must fit on the board. Go back and move away from the edge.":"Choose an empty cyan tile.";

    private void RotateWall()
    {
        if(!_abilityMode||Session.TargetedAbilityId!=GraveboundColossus.WailingRampartId)return;
        Session.VerticalWall=!Session.VerticalWall;
        RefreshMatchHud();
    }
    private string AbilityHint() => !_confirmAbility.Disabled ? "Enter to confirm" : Session.TargetedAbilityId switch
    {
        HoodedAssassin.SmokeBombId => "Pick a cyan tile",
        GentleGuardian.HealingLightId => "Pick an ally or self",
        BeothukSpiritGuardian.SpiritFrostId => "Pick a direction",
        GraveboundColossus.WailingRampartId => "Pick a tile · R: turn",
        _ => "Backspace: back"
    };

    private void BeginAbilityUi()
    {
        if(Session.MatchAbility is not { } id)return;
        var result=Session.BeginAbility(id);_abilityMode=result.Outcome==BattlefieldOutcome.Completed;_message.Text=result.Reason;
        _abilityTarget=null;_abilityDestination=null;RefreshMatchHud();UpdateMovementOverlay(null);
    }
    private void ConfirmAbilityUi()
    {
        if(!_abilityMode||_combatHud.CombatPlaying)return;
        var result=Session.ExecuteAbility($"ui-ability-{++_abilityRequest}",_abilityDestination,_abilityTarget);
        _message.Text=result.Reason;
        if(result.ActorId is { } id)_fixtures.Single(f=>f.CharacterId==id).ReconcileToRuntime(Layout.Board);
        if(result.Combat is not null&&Session.CombatHistory.Records.LastOrDefault() is { } record)
        {_combatClockToken=Session.HoldClockForCombatPresentation(record.RequestId);_combatHud.Present(record);}
        if(result.Outcome==BattlefieldOutcome.Completed)CancelAbilityUi();RefreshMatchHud();UpdateMovementOverlay(null);
    }
    private void RefreshAssassinHud()
    {
        var id=Session.MatchAbility;
        string? blocked=_abilitiesOpen?null:FromPlannedCell(()=>MobaCommandPresentation.AbilityBlockedReason(Session));
        _abilitiesButton.Disabled=blocked is not null;
        if(id is null||!Session.CanAttack){_abilitiesOpen=false;_abilityMode=false;_abilityTarget=null;_abilityDestination=null;}
        if(_abilityMode&&Session.TargetedAbilityId is null)_abilityMode=false;
        _abilityPanel.Visible=_abilitiesOpen;
        _confirmAbility.Visible=_abilitiesOpen;_cancelAbility.Visible=_abilitiesOpen;
        _abilitiesButton.TooltipText=blocked??(id is null?"":$"{AbilityVisuals.Describe(id).Name}. Shows legal targets. Nothing is spent until you confirm.");
        _abilitiesButton.Text=id is not null&&Session.SelectedCharacter is { } unit&&!unit.Cooldowns.IsReady(id,Session.Round)
            ?$"Ability R{unit.Cooldowns.Cooldowns[id].ReadyRound}":"Ability";
        _confirmAbility.TooltipText="Confirm the chosen ability (Enter).";
        if(_abilitiesOpen&&_combatHud.HistoryExpanded)_combatHud.ToggleHistory();
        _rotateWall.Visible=id==GraveboundColossus.WailingRampartId;
        _abilityInfo.Text=id switch
        {
            HoodedAssassin.SmokeBombId=>"Smoke Bomb · 5×5 cloud. Teleport to a free tile inside it. Reuse 3 rounds.",
            GentleGuardian.HealingLightId=>"Healing Light · range 3, including self. Gentle Blessing moves or refreshes a 6 HP shield. Full HP casts count toward diminishing returns.",
            GraveboundColossus.WailingRampartId=>"Spectral Wall · 3 tiles in a row, centred on the tile you pick. Nearest tile within 4. Allies and shots pass. Reuse 3 rounds.",
            BeothukSpiritGuardian.SpiritFrostId=>"Spirit Frost · choose a direction for a 3×2 ice field. Enemies lose 2 MOV once per move. Reuse 3 rounds.",
            Nigel.ProvokingRoarId=>"Provoking Roar · enemies within 2 who have yet to act must attack Nigel if able. Reuse 3 rounds.",
            _=>""
        };
        var tile=_abilityDestination??(AimsAtTile?_hoverCell:null);
        var unitAim=_abilityTarget??(AimsAtUnit?_hoverUnit:null);
        var preview=_abilityMode?PreviewAim(tile,unitAim):null;
        _abilitySpots=_abilityMode?FromPlannedCell(()=>Session.LegalAbilityDestinations()).ToHashSet():new();
        var targets=_abilityMode?FromPlannedCell(()=>Session.LegalAbilityTargets()):Array.Empty<string>();
        foreach(var target in targets)_abilitySpots.Add(AimCell(target));
        _abilityRings=targets.Concat(preview?.AffectedIds??Array.Empty<string>()).ToHashSet(StringComparer.Ordinal);
        _confirmAbility.Disabled=preview?.CanExecute!=true||!AimLocked||_combatHud.CombatPlaying;
        _abilityPreview.Text=preview?.Reason??"Ability unavailable. Cancel and choose another action.";
        bool aiming=AimsAtTile?tile is not null:!AimsAtUnit||unitAim is not null;
        if(_abilityMode&&id!=HoodedAssassin.SmokeBombId)
        {
            if(AimsAtTile||AimsAtUnit)
            {
                if(_abilitySpots.Count==0)_abilityPreview.Text="No legal "+(AimsAtTile?"tile":"target")+" from here. Press Backspace and move first.";
                else if(!aiming)_abilityPreview.Text=AimsAtTile?"Point at a highlighted tile, then click it.":"Click a ringed ally, or this unit.";
                else if(preview?.CanExecute==true&&!AimLocked)_abilityPreview.Text+=" Click to choose.";
            }
        }
        if(_abilityMode && id==HoodedAssassin.SmokeBombId)
        {
            _abilityPreview.Text=preview?.CanExecute==true
                ? AimLocked?$"Teleport to ({tile?.X}, {tile?.Y}). Confirm or press Enter.":"Click to teleport here."
                : preview?.Cells.Count!=25 ? "The full cloud must fit on the board. Press Backspace and move away from the edge."
                : "Click a cyan tile to choose where to teleport.";
        }
        if(!_confirmAbility.Disabled && id!=HoodedAssassin.SmokeBombId)
            _abilityPreview.Text+=" Confirm or press Enter.";
        // Smoke keeps its own cloud and teleport tiles; every other cast shows its affected tiles here.
        _castZone=preview is null||!aiming||id==HoodedAssassin.SmokeBombId?new():AimsAtUnit
            ?preview.CanExecute&&unitAim is not null?new(){AimCell(unitAim)}:new()
            :preview.Cells.Where(Layout.Board.Contains).ToHashSet();
        _castLegal=preview?.CanExecute==true;
        if(id==HoodedAssassin.SmokeBombId)_abilitySpots.Clear();
        RefreshAbilityEffects();
        DrawSmokeTiles(_smokeTiles,Session.Smoke.ActiveAreas.SelectMany(a=>a.Tiles).Distinct(),_smokeMaterial,.055f);
        var footprint=_abilityMode&&Session.TargetedAbilityId==HoodedAssassin.SmokeBombId?preview?.Cells??Array.Empty<Cell>():Array.Empty<Cell>();
        DrawSmokeTiles(_smokePreviewTiles,footprint.Where(Layout.Board.Contains),_previewSmokeMaterial,.06f);
        var destinations=_abilityMode&&Session.TargetedAbilityId==HoodedAssassin.SmokeBombId?
            FromPlannedCell(()=>Session.LegalAbilityDestinations()):Enumerable.Empty<Cell>();
        DrawSmokeTiles(_teleportTiles,destinations,_teleportMaterial,.065f);
        foreach(var (cell,box) in _teleportTiles)
            if(box.Visible)box.MaterialOverride=cell==tile?_chosenTeleportMaterial:_teleportMaterial;
    }
    private HashSet<Cell> _abilitySpots=new(),_castZone=new();
    private HashSet<string> _abilityRings=new(StringComparer.Ordinal);
    private bool _castLegal;
    /// <summary>Where a unit stands on screen, including the caster's walked but uncommitted move.</summary>
    private Cell AimCell(string unit)=>_plannedMove is { } plan&&plan.ActorId==unit?plan.Destination:Session.Characters[unit].TacticalPosition!.Value;
    private void DrawSmokeTiles(Dictionary<Cell,MeshInstance3D> pool,IEnumerable<Cell> cells,Material material,float height)
    {
        foreach(var tile in pool.Values)tile.Visible=false;
        foreach(var cell in cells)
        {
            if(!pool.TryGetValue(cell,out var tile))
            {
                float scale=pool==_teleportTiles?.65f:.96f;
                tile=new MeshInstance3D {Position=CellPosition(cell,height),Mesh=new BoxMesh {Size=new((float)Layout.Board.CellSize*scale,.008f,(float)Layout.Board.CellSize*scale)},MaterialOverride=material};
                AddChild(tile);pool.Add(cell,tile);
            }
            tile.Visible=true;
        }
    }
    // Explicit native development staging only. None of these methods saves authored fixture transforms.
    private void StageSmokePreview()
    {
        ResetMatch();Session.Characters["hooded_assassin"].SetTacticalPosition(new(14,10));_fixtures.Single(f=>f.CharacterId=="hooded_assassin").ReconcileToRuntime(Layout.Board);
        RunCommand(()=>Session.Select("hooded_assassin"));_abilitiesButton.EmitSignal(Button.SignalName.Pressed);
        _abilityDestination=new(13,10);_focus=CellPosition(new(16,10));_camera.Size=18;UpdateCamera();RefreshMatchHud();
    }
    private void VerifyAssassinSmoke()
    {
        void Check(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        StageSmokePreview();Check(_abilityPanel.Visible&&!_confirmAbility.Disabled&&Session.Smoke.ActiveAreas.Count==0,"Ability panel and smoke preview are read-only");
        Check(_smokePreviewTiles.Values.Count(t=>t.Visible)==25&&_teleportTiles.Values.Any(t=>t.Visible),"Complete footprint and valid teleport markers");
        Check(Session.ActivationTimer.Pause is not (ActivationTimerPause.Command or ActivationTimerPause.CombatPresentation),"Ability consideration does not pause timer");
        _confirmAbility.EmitSignal(Button.SignalName.Pressed);var assassin=_fixtures.Single(f=>f.CharacterId=="hooded_assassin");
        Check(Session.Characters["hooded_assassin"].TacticalPosition==new Cell(13,10)&&assassin.GlobalPosition==CellPosition(new(13,10)),"Smoke teleport synchronizes domain and original model");
        Check(Session.LastCast?.Focus==new Cell(14,10)&&assassin.AnimationController.State==CharacterAnimationState.Ability_SmokeBomb
            || !SceneFilePath.EndsWith("CliffsideArenaHollowCourt.tscn"),"Smoke cast animation and public effect centre");
        Check(_smokeTiles.Values.Count(t=>t.Visible)==25&&!assassin.VisibleToObserver&&assassin.DrawnTranslucent&&!_combatHud.HealthVisible(assassin.CharacterId)&&assassin.GetNode<StaticBody3D>("RuntimeSelectionBody").CollisionLayer==0,"Smoke overlay, translucent model and opponent-hidden health/picking");
        Check(Session.Characters["hooded_assassin"].Cooldowns.Cooldowns[HoodedAssassin.SmokeBombId].ReadyRound==4,"Production Smoke Bomb cooldown");
        while(Session.Round<=2){RunCommand(()=>Session.Select(Session.Characters.Values.First(c=>Session.CanSelect(c.Id)).Id));_endActivation.EmitSignal(Button.SignalName.Pressed);}
        Check(Session.Smoke.ActiveAreas.Count==0&&_smokeTiles.Values.All(t=>!t.Visible)&&!assassin.DrawnTranslucent,"Production cleanup expires cloud and visual overlay");
        var pose=(_focus,_yaw,_camera.Size);_resetMatch.EmitSignal(Button.SignalName.Pressed);
        Check(Session.Smoke.ActiveAreas.Count==0&&Session.Characters.Values.All(c=>!c.SmokeReveal.RevealedByAttack&&c.Cooldowns.Cooldowns.Count==0)&&pose==(_focus,_yaw,_camera.Size),"Reset clears ability effects and preserves camera");
        var clock=UseTimerSmokeClock();RunCommand(()=>Session.Select("hooded_assassin"));_abilitiesButton.EmitSignal(Button.SignalName.Pressed);
        _pendingSelection=new Vector2(4,4);clock.NowSeconds+=Session.ActivationTimer.Configuration.DurationSeconds;AdvanceActivationClock();RefreshMatchHud();
        Check(!_abilityPanel.Visible&&!_abilityMode&&_pendingSelection is null&&Session.Smoke.ActiveAreas.Count==0,"Timeout cancels unconfirmed ability UI without smoke/cooldown");
        Session=Session.CreateResetSession(timeSource:new MonotonicActivationTimeSource());ResetMatch();
    }
}
