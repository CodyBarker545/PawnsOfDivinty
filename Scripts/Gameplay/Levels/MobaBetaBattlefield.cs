using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using PawnsOfDivinity;
using PawnsOfDivinity.Gameplay.Levels;
using PawnsOfDivinity.Core.Characters.Definitions;
using Cell = PawnsOfDivinity.Core.Abilities.GridPosition;

/// <summary>Scene extraction, validation and presentation input. Never regenerates authored level geometry.</summary>
[Tool]
public partial class MobaBetaBattlefield : Node3D
{
    [Export] public BetaBoardDefinition BoardDefinition { get; set; } = null!;
    [Export(PropertyHint.Range,"1,2,1")] public int StartingPlayer { get; set; } = 1;
    [Export] public bool DevelopmentOpenTargeting { get; set; } = true;
    [Export] public bool FreeTesting {get;set;}=false;
    /// <summary>DEV balance value: hit-chance points removed against a unit standing on a tree tile.</summary>
    [Export(PropertyHint.Range,"0,100,5")] public int DevelopmentTreeEvasion {get;set;}=MobaHotseatSession.DefaultTreeEvasion;
    [Export] public bool TacticalGridInitiallyVisible {get;set;}=true;
    [ExportToolButton("Validate authored level")]
    public Callable ValidateLevel => Callable.From(ValidateAuthoring);
    public MobaBetaLayout Layout { get; private set; } = null!;
    public MobaHotseatSession Session { get; private set; } = null!;
    private readonly List<StaticTacticalCharacter> _fixtures = new();
    private Node3D _grid = null!;
    private Camera3D _camera = null!;
    private MeshInstance3D _hover = null!;
    private Label _status = null!;
    private Label _turn = null!, _details = null!, _message = null!, _readiness=null!;
    private Button _endActivation = null!;
    private Button _attack=null!,_confirmAttack=null!;
    private Button _resetMatch=null!;
    private MobaCombatHud _combatHud=null!;
    private MobaTacticalHud _hud=null!;
    private Button _moveButton=null!;
    private Label _attackPreview=null!;
    private bool _attackMode;
    private string? _attackTargetId;
    private long _attackSequence;
    private readonly Dictionary<string,MeshInstance3D> _attackRings=new();
    private readonly StandardMaterial3D _hostileTargetMaterial=new() {AlbedoColor=new(1,.35f,.12f),ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded};
    private readonly StandardMaterial3D _friendlyTargetMaterial=new() {AlbedoColor=new(.4f,1,.65f),ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded};
    private Vector2? _pendingSelection;
    private readonly Dictionary<Cell,MeshInstance3D> _movementTiles=new();
    private IReadOnlyDictionary<Cell,TacticalRoute> _reachable=new Dictionary<Cell,TacticalRoute>();
    private StandardMaterial3D _reachableMaterial=null!,_pathMaterial=null!,_invalidMaterial=null!;
    private MobaMovementPreview? _movementPreview;
    private StandardMaterial3D _neutralHoverMaterial=null!;
    private MobaMovementPlan? _hoverPlan;
    private Cell? _hoverCell;
    private string? _hoverUnit;
    /// <summary>The visible unit under the cursor in any mode, for the inspection card and health bar only.</summary>
    private string? _inspectUnit;
    private object? _respawnsShown;
    private Mesh _flatHoverMesh = null!;
    private readonly Dictionary<Cell,Mesh> _stairHoverMeshes = new();
    private Vector3 _focus;
    private float _yaw;
    private bool _capture, _smoke, _captureHotseat, _captureMovement, _captureAttack, _captureFeedback, _captureFive;
    private double _elapsed;
    private int _captureStep;
    private string? _snapshotPath, _authoredSnapshotPath;

    public override void _Ready()
    {
        if(Engine.IsEditorHint()){SetProcess(false);SetProcessUnhandledInput(false);return;}
        try
        {
            ApplyTestRoster();
            Layout=BetaSceneReader.Extract(this);
            var launchArgs=OS.GetCmdlineUserArgs();
            // Existing regression/capture scenarios explicitly exercise the retained normal match.
            bool normalVerification=launchArgs.Any(a=>a=="--beta-smoke-test"||a.StartsWith("--export-beta-layout=")||(a.StartsWith("--capture-")&&a!="--capture-free-testing"));
            Session=new MobaHotseatSession(Layout,StartingPlayer,developmentOpenTargeting:DevelopmentOpenTargeting,scoringProfile:DevelopmentScoring.Snapshot(),timerConfiguration:DevelopmentTimer.Snapshot(),assassinProfile:DevelopmentAssassin.Snapshot(),freeTesting:FreeTesting&&!normalVerification,treeEvasion:DevelopmentTreeEvasion,
                economySettings:DevelopmentEconomy.Snapshot(),pauseForShop:DevelopmentEconomy.ShopEnabled&&!normalVerification,neutralCamps:DevelopmentGoblins.Snapshot());
            _camera=GetNode<Camera3D>("Camera3D");_grid=GetNode<Node3D>("GridOverlay");
            InitializeVisibleSurface();
            InitializeTacticalGrid();
            foreach(var view in GetNode("CharacterFixtures").GetChildren().OfType<StaticTacticalCharacter>())
            {
                view.SurfaceHeight=VisibleCellHeight;
                view.Bind(Layout.Fixtures.Single(f=>f.CharacterId==view.CharacterId));
                view.RemoveWhenDefeated=true;view.BindRuntime(Session.Characters[view.CharacterId]);_fixtures.Add(view);
                if(UsesVisibleSurface)view.ReconcileToRuntime(Layout.Board);
                var ring=new MeshInstance3D {Name="RuntimeAttackTarget",Position=new(0,.075f,0),Visible=false,
                    Mesh=new TorusMesh {InnerRadius=.64f,OuterRadius=.72f,Rings=24,RingSegments=8},
                    MaterialOverride=_hostileTargetMaterial};
                view.AddChild(ring);_attackRings.Add(view.CharacterId,ring);
            }
            _hover=new MeshInstance3D {Name="RuntimeHover",Visible=false,
                Mesh=new BoxMesh {Size=new((float)Layout.Board.CellSize,.012f,(float)Layout.Board.CellSize)},
                MaterialOverride=new StandardMaterial3D {AlbedoColor=new(.4f,.95f,1,.18f),Transparency=BaseMaterial3D.TransparencyEnum.Alpha,
                    ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded}};
            InitializeTrees();
            AddChild(_hover);ResetCamera();BuildHud();RefreshMatchHud();
            _flatHoverMesh = _hover.Mesh;
            _neutralHoverMaterial=(StandardMaterial3D)_hover.MaterialOverride;
            _reachableMaterial=Overlay(new(.62f,.82f,1,.45f));
            _pathMaterial=Overlay(new(.65f,1,.96f,.85f));
            _invalidMaterial=Overlay(new(.1f,.1f,.12f,.35f)); // Neutral: red is reserved for attack range.
            var args=OS.GetCmdlineUserArgs();
            _captureHotseat=args.Contains("--capture-hotseat");
            _captureMovement=args.Contains("--capture-movement");
            _captureAttack=args.Contains("--capture-attack");
            _captureFeedback=args.Contains("--capture-feedback");
            _captureFive=args.Contains("--capture-five");
            _captureObjectives=args.Contains("--capture-objectives");
            _captureTimer=args.Contains("--capture-timer");
            _captureAssassin=args.Contains("--capture-assassin");
            _captureHud=args.Contains("--capture-hud");
            _capturePolish=args.Contains("--capture-polish");
            _captureFreeTesting=args.Contains("--capture-free-testing");
            _capture=args.Contains("--capture-beta")||_captureHotseat||_captureMovement||_captureAttack||_captureFeedback||_captureFive||_captureObjectives||_captureTimer||_captureAssassin||_captureHud||_capturePolish||_captureFreeTesting;
            if(_captureHotseat)
            {
                Session.Select(Session.Characters.Values.First(c=>Session.CanSelect(c.Id)).Id);
                RefreshMatchHud();
            }
            if(_captureMovement)
            {
                if(Session.CurrentPlayer!=Session.Characters["nigel"].TeamId)
                {Session.Select(Session.Characters.Values.First(c=>Session.CanSelect(c.Id)).Id);Session.EndSelectedActivation();}
                Session.Select("nigel");RefreshMatchHud();
                Session.Characters["nigel"].SetTacticalPosition(new(26,10));_fixtures.Single(f=>f.CharacterId=="nigel").ReconcileToRuntime(Layout.Board);
            }
            if(_captureAttack){StageAttackDemonstration();_focus=CellPosition(new(14,10));_camera.Size=17;UpdateCamera();}
            if(_captureFeedback)
            {
                StageAttackDemonstration();Session.Characters["nigel"].SetShieldHP(5);Session.Characters["hooded_assassin"].SetShieldHP(4);
                _focus=CellPosition(new(14,10));_camera.Size=19;UpdateCamera();ConfirmBasicAttack();_combatHud.ToggleHistory();
            }
            if(_captureObjectives)StageContestedCaptureDemonstration();
            if(_captureTimer)_captureTime=UseTimerSmokeClock();
            if(_captureAssassin)StageSmokePreview();
            if(_capturePolish){RunCommand(()=>Session.Select("hooded_assassin"));_focus=CellPosition(new(12,10));_camera.Size=27;UpdateCamera();}
            if(_captureFreeTesting)
            {
                RunCommand(()=>Session.Select("nigel"));
                MoveAt(Session.ReachableDestinations().MaxBy(route=>route.Value.Cost).Key);
            }
            _authoredSnapshotPath = args.FirstOrDefault(a => a.StartsWith("--export-authored-layout="))?.Split('=',2)[1];
            _snapshotPath=args.FirstOrDefault(a=>a.StartsWith("--export-beta-layout="))?.Split('=',2)[1];
            _smoke=args.Contains("--beta-smoke-test")||_snapshotPath is not null;
            GD.Print($"MOBA AUTHORED BETA READY: {Layout.Board.Width}x{Layout.Board.Height}; {Layout.Obstacles.Count} blocked; {Layout.Terrain.Count-Layout.Obstacles.Count} walkable; {_fixtures.Count} original fixtures.");
            if(Session.FreeTesting)FrameFreeTestLaunch();
        }
        catch(Exception error)
        {GD.PushError(error.ToString());SetProcess(false);SetProcessUnhandledInput(false);GetTree().Quit(1);}
    }
    public override string[] _GetConfigurationWarnings()
    {
        try{_ = new MobaHotseatSession(BetaSceneReader.Extract(this),StartingPlayer,developmentOpenTargeting:DevelopmentOpenTargeting,scoringProfile:DevelopmentScoring.Snapshot(),timerConfiguration:DevelopmentTimer.Snapshot(),assassinProfile:DevelopmentAssassin.Snapshot(),treeEvasion:DevelopmentTreeEvasion);return Array.Empty<string>();}
        catch(Exception e){return new[]{e.Message};}
    }
    private void ValidateAuthoring()
    {
        var errors=_GetConfigurationWarnings();UpdateConfigurationWarnings();
        if(errors.Length>0)GD.PushError(string.Join("\n",errors));
        else GD.Print($"AUTHORING VALID: {Name}; {BetaSceneReader.Extract(this).Obstacles.Count} blocked cells. No nodes changed.");
    }
    public Vector3 CellPosition(Cell cell,float height=0)
    {var p=Layout.Board.CellCenter(cell);return new((float)p.X,height+VisibleCellHeight(cell),(float)p.Z);}
    private void BuildHud()
    {
        _hud=new MobaTacticalHud();AddChild(_hud);_hud.Initialize(GetWorld3D(),_camera);_hud.RetainPortraitResources(_fixtures);
        // Terrain3D needs the tactical camera explicitly once it moves to the HUD's shared-world viewport.
        foreach(var terrain in FindChildren("*","Terrain3D",true,false))
            terrain.Call("set_camera",_camera);
        _turn=MobaTacticalHud.Text(_hud.TopLeft,"",MobaHudStyle.Heading);_readiness=MobaTacticalHud.Text(_hud.TopLeft,"",MobaHudStyle.Caption);
        BuildEconomyHud();
        BuildGridToggle();
        _status=MobaTacticalHud.Text(_hud.Developer,"",12);_status.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        _details=MobaTacticalHud.Text(_hud.Developer,"",12);_details.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        _message=_hud.Message;_attackPreview=_hud.Context;
        _moveButton=MobaTacticalHud.Command(_hud.Commands,"Move");MobaTacticalHud.BindCommand(_moveButton,()=>{CancelAbilityUi();_attackMode=false;_transferMode=false;_attackTargetId=null;RefreshMatchHud();UpdateMovementOverlay(null);_message.Text="Choose a blue tile; hover to inspect actual MOV cost.";});
        _attack=MobaTacticalHud.Command(_hud.Commands,"Attack");MobaTacticalHud.BindCommand(_attack,ToggleAttackMode);
        _confirmAttack=_hud.CreateForecast(BackToPlanning);MobaTacticalHud.BindCommand(_confirmAttack,()=>CommitPlanThen(ConfirmBasicAttack));
        _endActivation=MobaTacticalHud.Command(_hud.Commands,"End");MobaTacticalHud.BindCommand(_endActivation,()=>CommitPlanThen(()=>RunCommand(()=>Session.EndSelectedActivation())));
        _resetMatch=MobaTacticalHud.Command(_hud.Developer,"Reset Match (DEV)");MobaTacticalHud.BindCommand(_resetMatch,ResetMatch);
        BuildTimerHud();
        _combatHud=new MobaCombatHud();AddChild(_combatHud);_combatHud.Initialize(_fixtures,_camera,_hud);
        BuildTerritoryHud();
        BuildAssassinHud();
        _moveButton.Hide();
        _hud.CreateFloatingCommands(_attack,_abilitiesButton,_transfer,_endActivation);
        _hud.LayoutChanged+=()=>{_pendingSelection=null;FitCameraToBoard();};
        FitCameraToBoard();
    }
    private Vector2 WorldToScreen(Vector3 position)=>_camera.UnprojectPosition(position)+(_hud?.BattlefieldRect.Position??Vector2.Zero);
    private Vector2 GameplayPoint(Vector2 screen)=>screen-(_hud?.BattlefieldRect.Position??Vector2.Zero);
    private bool IsBattlefieldPoint(Vector2 screen)=>_hud is null||(_hud.BattlefieldRect.HasPoint(screen)&&!_hud.CoversBattlefieldPoint(screen)&&(_combatHud is null||!_combatHud.CoversBattlefieldPoint(screen)));
    private void FitCameraToBoard()
    {
        if(_hud is null)return;
        var size=_hud.WorldView.Size;if(size.X<2||size.Y<2)return;
        var points=new[]{new Cell(0,0),new Cell(Layout.Board.Width-1,0),new Cell(0,Layout.Board.Height-1),new Cell(Layout.Board.Width-1,Layout.Board.Height-1)}
            .SelectMany(c=>new[]{WorldToScreen(CellPosition(c)),WorldToScreen(CellPosition(c,2))}).ToArray();
        float width=points.Max(p=>p.X)-points.Min(p=>p.X),height=points.Max(p=>p.Y)-points.Min(p=>p.Y);
        _camera.Size=Mathf.Max(12,_camera.Size*Mathf.Max(width/(size.X*.91f),height/(size.Y*.88f)));
    }
    private void RunCommand(Func<PawnsOfDivinity.Gameplay.BattlefieldCommandResult> command)
    {
        try{_message.Text=command().Reason;}
        catch(InvalidOperationException error){_message.Text=error.Message;GD.PushError(error.ToString());}
        RefreshMatchHud();
        UpdateMovementOverlay(null);
    }
    private void RefreshMatchHud()
    {
        RefreshTimerHud();
        RefreshPlannedMovement();
        var player=Session.CurrentPlayer;
        _turn.Text=$"ROUND {Session.Round} · "+(player==1?"BLUE TEAM":player==2?"RED TEAM":"NO ACTIVE TEAM");
        if(Session.FreeTesting)_turn.Text="FREE TESTING · SELECT EITHER TEAM";
        _readiness.Visible=!Session.FreeTesting;_endActivation.Visible=!Session.FreeTesting;
        _turn.TooltipText=Session.FreeTesting?"Timer and team order disconnected; normal MOV, path costs and one movement action remain. Deselect/reselect for a fresh test activation. Rounds/cooldowns paused. Disable Free Testing and restart to restore the full match loop.":"";
        _readiness.Text=Session.Readiness(1).Text+"     "+Session.Readiness(2).Text;
        _turn.Modulate=player==1?new(.4f,.8f,1):player==2?new(1,.5f,.55f):Colors.Gray;
        if(Session.Victory.IsFinished)_turn.Text=$"Round {Session.Round} · MATCH FINISHED · "+(Session.Victory.WinnerTeamId is { } winner?$"PLAYER {winner} WINS":"DRAW (DEV tie policy)");
        RefreshEconomyHud();
        if(Session.SelectedCharacter is { } c)
        {
            var state=Session.Capture(c.Id);var stats=c.BaseStats;
            string position=state.Position is { } pos?$"({pos.X}, {pos.Y})":"unplaced";
            _details.Text=$"SELECTED: {state.Name} · Player {state.TeamId} · HP {state.HP}/{state.MaxHP} · Shield {state.ShieldHP} · "+
                $"{(state.Defeated?"Defeated":state.HasActed?"Used this round":"Ready")}\n"+
                $"STR {stats.Strength} · DEF {c.EffectiveDefense} · INT {stats.Intelligence} · RES {c.EffectiveResistance} · WIS {stats.Wisdom} · SPD {stats.Speed} · MOV {state.Movement} · "+
                $"Position {position} · Movement available {Session.RemainingMovement}{(Session.IsPresentationBusy?" · TRAVELLING":"")}";
            if(state.Statuses.Count>0)_details.Text+=$" · {string.Join(", ",state.Statuses)}";
        }
        else _details.Text="No unit selected. Left click a friendly model or its tile; right click to deselect.\nBlue: can move · Red: can attack · White outline: path · Cyan/gold/purple floors are authored zones.";
        _endActivation.Disabled=!FromPlannedCell(()=>MobaCommandPresentation.CanEndActivation(Session));
        // Units placed back at round start (buybacks, returning goblins) jump to their tile.
        if(!ReferenceEquals(_respawnsShown,Session.LastRespawned))
        {
            _respawnsShown=Session.LastRespawned;
            foreach(var id in Session.LastRespawned)if(FindPawn(id) is { } back)back.ReconcileToRuntime(Layout.Board);
        }
        foreach(var view in _fixtures)
        {
            if(!GodotObject.IsInstanceValid(view)||!view.IsInsideTree()||view.IsQueuedForDeletion()||!Session.Characters.ContainsKey(view.CharacterId))continue;
            view.SyncEquipment(Session.VisibleEquipment(view.CharacterId));
            var visibility=Session.Visibility(view.CharacterId);
            view.RefreshRuntime(view.CharacterId==Session.SelectedFixtureId,Session.CanSelect(view.CharacterId),Session.IsVisibleToPlayer(view.CharacterId),visibility.IsInvisible?"INVISIBLE":visibility.IsInSmoke?"IN SMOKE":"");
        }
        RefreshAttackHud();
        _resetMatch.Disabled=!Session.CanResetMatch;
        RefreshTerritoryHud();
        RefreshAssassinHud();
        // Refresh after targeting modes have reconciled completion/cancellation/timeout.
        string? healthTarget=_abilityMode&&_abilityTarget is { } abilityTarget&&FromPlannedCell(()=>Session.PreviewAbility(_abilityDestination,abilityTarget)).CanExecute?abilityTarget:
            _attackMode&&_attackTargetId is { } attackTarget&&PreviewPlannedAttack(attackTarget).CanExecute?attackTarget:null;
        _combatHud.Refresh(Session,healthTarget,_inspectUnit);
        RefreshHoverCard();
        foreach(var view in _fixtures)
        {
            if(!GodotObject.IsInstanceValid(view))continue;
            var ring=_attackRings[view.CharacterId];
            ring.Visible=view.IsInsideTree()&&!view.IsQueuedForDeletion()&&(view.CharacterId==healthTarget || (_abilityMode&&_abilityRings.Contains(view.CharacterId)))
                &&view.VisibleToObserver&&view.Presentation?.Defeated==false;
            if(ring.Visible)ring.MaterialOverride=view.TeamId==Session.SelectedCharacter?.TeamId?_friendlyTargetMaterial:_hostileTargetMaterial;
        }
        var selected=FindPawn(Session.SelectedFixtureId);
        _hud.Refresh(Session,selected);
        Vector3? commandAnchor=selected is not null?selected.PickingAnchor+Vector3.Up*.55f:null;
        _hud.SetCommandHint(_abilityMode?AbilityHint():_transferMode?"Click a tile · Backspace: back":_attackMode||_abilitiesOpen?"Backspace: back":_plannedMove is not null?"Backspace: undo move":"Backspace: cancel");
        _hud.PlaceFloatingCommands(commandAnchor is { } point&&!_camera.IsPositionBehind(point)?WorldToScreen(point):null,
            _combatHud.CombatPlaying||Session.IsPresentationBusy||StagedWalking,hintOnly:_transferMode||_abilityMode);
        _hud.Details.Visible=!_abilitiesOpen;
        _moveButton.Disabled=Session.RemainingMovement<=0;_moveButton.Text=Session.PendingVisualMovement is not null?"Moving…":"Move";
        _moveButton.TooltipText=_moveButton.Disabled?"Select a ready friendly unit with movement available; wait for committed playback.":"Show legal destinations. Hover previews shortest path and actual MOV cost.";
        _endActivation.TooltipText=Session.FreeTesting?"End is available in match mode.":_endActivation.Disabled?"Requires the current player's eligible living unit. Taunt may require its validated attack/fallback.":"End this activation and skip any remaining actions.";
        _attack.TooltipText=_attack.Disabled?"No enemy is in range from this tile.":_attackMode?"Attack mode active. Click again to cancel targeting.":"Choose an enemy pawn to open the battle forecast.";
        _confirmAttack.TooltipText=_confirmAttack.Disabled?"Choose a legal enemy target first.":"Commit the production combat exchange and end activation.";
        _transfer.TooltipText=_transfer.Disabled&&(_plannedMove is not null||Session.RemainingMovement<=0)?"A unit cannot move and teleport in the same turn.":_transfer.Disabled?"You need another castle of yours with a free inner tile.":"Warp to an inner tile of another castle you own. Ends this unit's activation.";
        var mode=MobaCommandPresentation.Mode(Session.SelectedCharacter is not null,_attackMode,_abilitiesOpen,_transferMode,Session.RemainingMovement>0);
        MobaTacticalHud.ApplyCommandState(_moveButton,MobaCommandPresentation.State(!_moveButton.Disabled,mode,MobaCommandMode.Move));
        MobaTacticalHud.ApplyCommandState(_attack,MobaCommandPresentation.State(!_attack.Disabled,mode,MobaCommandMode.Attack));
        MobaTacticalHud.ApplyCommandState(_abilitiesButton,MobaCommandPresentation.State(!_abilitiesButton.Disabled,mode,MobaCommandMode.Abilities));
        MobaTacticalHud.ApplyCommandState(_transfer,MobaCommandPresentation.State(!_transfer.Disabled,mode,MobaCommandMode.Transfer));
    }
    private void ToggleAttackMode()
    {
        CancelAbilityUi();
        _transferMode=false;
        if(_attackMode){_attackMode=false;_attackTargetId=null;_message.Text="Targeting cancelled; the chosen activation remains available.";}
        else
        {
            var result=Session.BeginAttackTargeting();_attackMode=result.Outcome==PawnsOfDivinity.Gameplay.BattlefieldOutcome.Completed;
            _attackTargetId=null;_message.Text=result.Reason;
        }
        RefreshMatchHud();UpdateMovementOverlay(null);
    }
    private void RefreshAttackHud()
    {
        if(_attackMode&&!Session.CanAttack){_attackMode=false;_attackTargetId=null;}
        _attack.Disabled=!_attackMode&&!FromPlannedCell(()=>Session.HasAttackTarget);_attack.Text="Attack";
        var preview=_attackTargetId is { } id&&_attackMode?PreviewPlannedAttack(id):null;
        _hud.RefreshForecast(Session,preview?.CanExecute==true&&!Session.IsPresentationBusy&&!_combatHud.CombatPlaying?preview:null,
            FindPawn(preview?.ActorId),FindPawn(preview?.TargetId));
        _confirmAttack.Disabled=preview?.CanExecute!=true||_combatHud.CombatPlaying;
        _attackPreview.Text=preview?.CanExecute==true
            ?$"{Session.Characters[preview!.TargetId].Name}: distance {preview.Distance} / range {preview.MinimumRange}–{preview.MaximumRange} · {preview.HitChance}% hit · ESTIMATE {preview.EstimatedOpeningDamage} opening damage on hit; shields/counters/follow-ups apply."
            :_attackMode?"Choose an enemy to preview; only the chosen target has a warm ring. No roll until confirmation.":_plannedMove is not null?"Moved. Choose an action, or press Backspace to undo the move.":"Click a blue tile to move there, or choose an action.";
    }
    private void ConfirmBasicAttack()
    {
        if(!_attackMode||_attackTargetId is not { } target||Session.IsPresentationBusy||_combatHud.CombatPlaying)return;
        var result=Session.ExecuteBasicAttack($"ui-basic-{++_attackSequence}",target);_message.Text=result.Reason;
        if(result.Combat is not null&&Session.CombatHistory.Records.LastOrDefault() is { } playback)
        {_combatClockToken=Session.HoldClockForCombatPresentation(playback.RequestId);_combatHud.Present(playback);}
        RefreshMatchHud();UpdateMovementOverlay(null);
    }
    private void ResetMatch()
    {
        if(!Session.CanResetMatch)return;
        var fresh=Session.CreateResetSession();
        Session=fresh;_plannedMove=null;_pendingSelection=null;_attackMode=false;_attackTargetId=null;_attackSequence=0;_transferMode=false;_transferSequence=0;
        _combatHud.Clear();_combatClockToken=null;_seenTimeout=0;
        _hud.DeveloperPanel.Visible=false;if(_hud.HelpVisible)_hud.ToggleHelp();
        CancelAbilityUi();_abilityRequest=0;
        foreach(var view in _fixtures){view.BindRuntime(fresh.Characters[view.CharacterId]);view.ReconcileToRuntime(Layout.Board);}
        _hover.Visible=false;_status.Text="Match reset to the loaded authored layout.";
        _message.Text="DEV reset: fresh HP, shields, statuses, positions, round and activation state. Combat history cleared.";
        RefreshMatchHud();UpdateMovementOverlay(null);
    }
    private void SelectAt(Vector2 screen)
    {
        if(Session.IsPresentationBusy||_combatHud.CombatPlaying||Session.Victory.IsFinished||!IsBattlefieldPoint(screen))return;
        string? id=UnitAt(screen,out var floor,out var floorOccupant);
        if(_abilityMode)
        {
            AimAbilityAt(floor,id);return;
        }
        if(_transferMode)
        {
            TeleportTo(floor);return;
        }
        if(_attackMode)
        {
            var preview=id is null?null:PreviewPlannedAttack(id);
            _attackTargetId=preview?.CanExecute==true?id:null;
            _message.Text=preview?.Reason??"Select a legal enemy target; movement is not submitted in attack mode.";
            RefreshMatchHud();return;
        }
        if(_plannedMove is not null)
        {_message.Text="This unit has moved. Choose an action, or press Backspace to undo the move.";return;}
        // A blue tile is a move order even where a neighbour's tall model covers it; that unit's own tile still selects it.
        if(floor is { } open&&floorOccupant is null&&Session.SelectedCharacter is not null&&_reachable.ContainsKey(open))
        {PlanMove(open);return;}
        if(id is not null&&id==Session.SelectedFixtureId&&Session.SelectedCharacter?.TacticalPosition is { } current)
        {PlanMove(current);return;}
        if(id is null&&floor is { } destination&&Session.SelectedCharacter is not null)
        {PlanMove(destination);return;}
        RunCommand(()=>Session.Select(id));
    }
    private void RefreshHoverCard()
    {
        var inspected=_inspectUnit is { } id&&id!=Session.SelectedFixtureId&&!_combatHud.CombatPlaying&&
            Session.Characters.TryGetValue(id,out var unit)&&!unit.IsDefeated?unit:null;
        _hud.ShowHoverCard(inspected is null?null:MobaHudPresentation.Capture(Session,inspected.Id),inspected?.TeamId,GetViewport().GetMousePosition());
    }
    /// <summary>The unit and floor tile under a screen point, using the same rules for clicks and for hovering.</summary>
    private string? UnitAt(Vector2 screen,out Cell? floor,out string? floorOccupant)
    {
        var local=GameplayPoint(screen);var from=_camera.ProjectRayOrigin(local);var direction=_camera.ProjectRayNormal(local);
        floor=null;
        var candidates=new List<MobaModelHit>();
        floorOccupant=null;
        var query=PhysicsRayQueryParameters3D.Create(from,from+direction*200,2);
        var excluded=new Godot.Collections.Array<Rid>();
        // Resolve overlapping model proxies by projected model center. A model hit always wins
        // over the unrelated floor tile behind its head/torso in the isometric projection.
        for(int i=0;i<_fixtures.Count;i++)
        {
            query.Exclude=excluded;var hit=GetWorld3D().DirectSpaceState.IntersectRay(query);if(hit.Count==0)break;
            if(hit["collider"].AsGodotObject() is not CollisionObject3D body)break;
            excluded.Add(body.GetRid());
            if(!body.HasMeta("fixture_id"))continue;
            string fixtureId=body.GetMeta("fixture_id").AsString();var view=_fixtures.Single(f=>f.CharacterId==fixtureId);
            if(!view.VisibleToObserver||view.RuntimeCharacter?.IsDefeated!=false)continue;
            candidates.Add(new(fixtureId,screen.DistanceSquaredTo(WorldToScreen(view.PickingAnchor))));
        }
        if(Pick(screen,out var cell))
        {
            floor=cell;
            // A walked but uncommitted unit is clicked where it stands, not on the tile it left.
            var occupant=Session.Characters.Values.FirstOrDefault(c=>!c.IsDefeated&&c.TacticalPosition is not null&&AimCell(c.Id)==cell);
            if(occupant is not null&&Session.IsVisibleToPlayer(occupant.Id))floorOccupant=occupant.Id;
        }
        // Preserve ordinary crowded-unit tile selection. In a unit-targeting command, a model
        // hit is authoritative for picking; a different floor occupant must not steal it.
        if(!_attackMode&&!_abilityMode&&floorOccupant is not null&&floor is { } occupiedCell)
            candidates.Add(new(floorOccupant,screen.DistanceSquaredTo(WorldToScreen(CellPosition(occupiedCell)))));
        return MobaUnitPicking.Choose(candidates,floorOccupant);
    }
    private void MoveAt(Cell destination)
    {
        UpdateMovementOverlay(destination); // Re-read the same session query before using a displayed plan.
        var result=_hoverPlan is { } plan&&plan.Destination==destination?Session.CommitMovement(plan):Session.MoveTo(destination);
        PresentMovement(result);
    }
    private void PresentMovement(MovementActionResult result)
    {
        _message.Text=$"{result.Outcome}: {result.Reason} · cost {result.TraversedCost}/{result.ApprovedCost?.ToString()??"—"}.";
        if(Session.PendingVisualMovement is { } move)
        {
            var view=_fixtures.Single(f=>f.CharacterId==move.ActorId);
            try
            {
                view.PresentMovement(move,Layout.Board);
            }
            catch(Exception error)
            {view.ReconcileToRuntime(Layout.Board);Session.AcknowledgeVisualMovement(move.RequestId,view.Cell);GD.PushWarning($"View reconciled after playback failure: {error.Message}");}
        }
        RefreshMatchHud();
        UpdateMovementOverlay(null);
    }
    private static StandardMaterial3D Overlay(Color color)=>new(){AlbedoColor=color,Transparency=BaseMaterial3D.TransparencyEnum.Alpha,
        ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,CullMode=BaseMaterial3D.CullModeEnum.Disabled};
    private void VerifyCentralRuinFootprints()
    {
        foreach (var ruin in GetNode("Obstacles").GetChildren().OfType<BetaLevelElement>()
            .Where(e => e.Role is "ruined_gate" or "broken_wall" or "collapsed_column" or "rock_outcrop"))
        {
            var cell = Layout.Board.WorldToCell(ruin.GlobalPosition.X,ruin.GlobalPosition.Z);
            var center = CellPosition(cell);
            float half = (float)Layout.Board.CellSize / 2;
            var meshes = ruin.GetChildren().OfType<MeshInstance3D>().Where(m => m.IsVisibleInTree()).ToArray();
            if (meshes.Length == 0 || Layout.Walkable(cell) || !Layout.SightBlockers.Contains(cell))
                throw new InvalidOperationException($"Ruin {ruin.Name} has inconsistent geometry or gameplay flags.");
            foreach (var mesh in meshes)
            {
                var bounds = mesh.GlobalTransform * mesh.GetAabb();
                if (bounds.Position.X < center.X-half || bounds.End.X > center.X+half ||
                    bounds.Position.Z < center.Z-half || bounds.End.Z > center.Z+half || bounds.End.Y <= center.Y)
                    throw new InvalidOperationException($"Ruin mesh {mesh.GetPath()} extends outside its tile or below the floor.");
            }
        }
    }

    private void VerifyStairPreview()
    {
        foreach (var cell in Layout.Board.Cells)
        {
            bool stair = Layout.Terrain[cell] == "stairs";
            var floor = GetNode<MeshInstance3D>($"Terrain/tile_{cell.X}_{cell.Y}/{(stair ? "Tread2" : "Surface")}");
            var bounds = floor.GlobalTransform * floor.GetAabb();
            if (!Mathf.IsEqualApprox(bounds.End.Y, CellPosition(cell).Y))
                throw new InvalidOperationException($"Tile {cell} does not match its visible center height.");
        }
        var actor = Session.Characters["blue_gravebound_colossus"];
        foreach (int x in Layout.Terrain.Where(p => p.Value == "stairs").Select(p => p.Key.X).Distinct().OrderBy(x => x))
        foreach (int row in new[] {14,17})
        {
            actor.SetTacticalPosition(new(x,row));
            Session.Select(actor.Id);
            Cell goal = new(x,row == 14 ? 17 : 14);
            UpdateMovementOverlay(goal);
            if (_hoverPlan?.Cost != 3 ||
                !_movementTiles.Where(p => p.Value.Visible).Select(p => p.Key).ToHashSet().SetEquals(Session.ReachableDestinations().Keys))
                throw new InvalidOperationException($"Stair preview from ({x},{row}) disagrees with movement.");
            foreach (int y in new[] {15,16})
            {
                Cell cell = new(x,y);
                var tile = _movementTiles[cell];
                if (!tile.Visible || tile.MaterialOverride != _pathMaterial)
                    throw new InvalidOperationException($"Missing stair path highlight at {cell}.");
                UpdateMovementOverlay(cell);
                var treads = GetNode<Node3D>($"Terrain/tile_{x}_{y}").GetChildren().OfType<MeshInstance3D>();
                foreach (var tread in treads)
                {
                    float top = (tread.GlobalTransform * tread.GetAabb()).End.Y;
                    foreach (var mesh in new[] {tile.Mesh, _hover.Mesh})
                    {
                        var vertices = mesh.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                        if (!vertices.Any(v => Mathf.IsEqualApprox(v.Y + CellPosition(cell).Y, top)))
                            throw new InvalidOperationException($"Stair highlight misses {tread.Name} at {cell}.");
                    }
                }
                UpdateMovementOverlay(goal);
            }
        }
    }

    private Mesh CreateStairOverlay(Cell cell, bool filled)
    {
        var tile = GetNode<Node3D>($"Terrain/tile_{cell.X}_{cell.Y}");
        var surface = new SurfaceTool();
        surface.Begin(filled ? Mesh.PrimitiveType.Triangles : Mesh.PrimitiveType.Lines);
        float half = (float)Layout.Board.CellSize * (filled ? .5f : .43f);
        foreach (var tread in tile.GetChildren().OfType<MeshInstance3D>())
        {
            var bounds = tread.GlobalTransform * tread.GetAabb();
            var center = CellPosition(cell);
            float y = bounds.End.Y - center.Y;
            float front = Mathf.Max(-half,bounds.Position.Z-center.Z);
            float back = Mathf.Min(half,bounds.End.Z-center.Z);
            Vector3 a = new(-half,y,front), b = new(half,y,front);
            Vector3 c = new(half,y,back), d = new(-half,y,back);
            if (filled)
            {
                foreach (var vertex in new[] {a,b,c,a,c,d}) surface.AddVertex(vertex);
            }
            else
            {
                surface.AddVertex(a); surface.AddVertex(d);
                surface.AddVertex(b); surface.AddVertex(c);
                if (front == -half) { surface.AddVertex(a); surface.AddVertex(b); }
                if (back == half) { surface.AddVertex(d); surface.AddVertex(c); }
            }
        }
        return surface.Commit();
    }
    private void UpdateMovementOverlay(Cell? hover)
    {
        _hoverCell=hover;
        _status.Text=hover is { } inspected?DescribeTile(inspected):Session.Victory.IsFinished?"Match finished; Reset Match starts a fresh game.":"Hover a tile to inspect its coordinates and runtime control.";
        _movementPreview=MobaMovementPreview.Capture(Session);
        _reachable=_movementPreview.Routes;
        bool choosingTile=!_attackMode&&!_transferMode&&!_abilitiesOpen&&_plannedMove is null;
        {
            foreach(var tile in _movementTiles.Values)tile.Visible=false;
            foreach(var cell in _reachable.Keys)
            {
                if(!_movementTiles.TryGetValue(cell,out var tile))
                {
                    Mesh mesh;
                    if (UsesVisibleSurface) mesh = CreateSurfaceOverlay(cell,false);
                    else if (Layout.Terrain[cell] == "stairs") mesh = CreateStairOverlay(cell,false);
                    else
                    {
                        var edge=new SurfaceTool();edge.Begin(Mesh.PrimitiveType.Lines);
                        float half=(float)Layout.Board.CellSize*.43f;
                        Vector3[] corners={new(-half,0,-half),new(half,0,-half),new(half,0,half),new(-half,0,half)};
                        for(int i=0;i<4;i++){edge.AddVertex(corners[i]);edge.AddVertex(corners[(i+1)%4]);}
                        mesh = edge.Commit();
                    }
                    tile=new MeshInstance3D {Name=$"Reachable_{cell.X}_{cell.Y}",Position=CellPosition(cell,.035f),Mesh=mesh};
                    AddChild(tile);_movementTiles.Add(cell,tile);
                }
                tile.Visible=choosingTile;
            }
        }
        _hoverPlan=choosingTile&&hover is { } destination?_movementPreview.PlanFor(destination):null;
        var path=_hoverPlan?.Path.ToHashSet();
        foreach(var entry in _movementTiles.Where(e=>e.Value.Visible))
            entry.Value.MaterialOverride=path?.Contains(entry.Key)==true?_pathMaterial:_reachableMaterial;
        UpdateRangeZones();
        if (hover is { } tileCell && (UsesVisibleSurface || Layout.Terrain[tileCell] == "stairs"))
        {
            if (!_stairHoverMeshes.TryGetValue(tileCell,out var hoveredMesh))
                _stairHoverMeshes[tileCell] = hoveredMesh = UsesVisibleSurface ? CreateSurfaceOverlay(tileCell,true) : CreateStairOverlay(tileCell,true);
            _hover.Mesh = hoveredMesh;
        }
        else _hover.Mesh = _flatHoverMesh;
        _hover.MaterialOverride=_neutralHoverMaterial;
        if(_transferMode&&hover is { } warp&&_warpZone.Contains(warp))return;
        if(_attackMode||_transferMode||_abilitiesOpen){_hover.Visible=false;return;}
        string? hoveredField=hover is { } placed&&Session.ActiveFields.FirstOrDefault(f=>f.Tiles.Contains(placed)) is { } field
            ?$"{(field.TeamId==1?"Blue":"Red")} {field.Name} · until the end of round {field.LastRound}.":null;
        if(hover is { } under&&Session.InTrees(under))hoveredField=(hoveredField is null?"":hoveredField+"\n")+$"Trees · +{Session.TreeEvasion} dodge while standing here.";
        if(hoveredField is not null)_attackPreview.Text=hoveredField;
        if(choosingTile&&hover is { } h&&Session.SelectedCharacter is not null)
        {
            _hover.MaterialOverride=_reachable.ContainsKey(h)?_neutralHoverMaterial:_invalidMaterial;
            _status.Text+=$" · {(_hoverPlan is { } p?$"Shortest path: {p.Cost}/{_movementPreview.Allowance} MOV · {p.Path.Count-1} steps":"No available legal movement to this tile")}";
            if(_hoverPlan is { } route)_attackPreview.Text=(hoveredField is null?"":hoveredField+"\n")+$"Move · {route.Cost}/{_movementPreview.Allowance} MOV · {route.Path.Count-1} steps. Click to move.";
        }
    }
    private string DescribeTile(Cell cell)
    {
        var castle=Layout.Castles.FirstOrDefault(c=>c.Footprint.Contains(cell));
        var zone=castle is not null?Session.Control.Castle(castle.Id):Layout.Objective.Contains(cell)?Session.Control.Objective:null;
        string control=zone is null?"neutral field":$"{zone.Id} · {(zone.OwnerTeamId is { } p?$"Player {p} controlled":"neutral")} {(zone.Contested?"· CONTESTED":"")}";
        return $"Tile ({cell.X}, {cell.Y}) · {(Layout.Walkable(cell)?"walkable":"static obstacle")} · {control}";
    }
    private void AdvanceMovementViews(double delta)
    {
        foreach(var view in _fixtures)view.AdvanceMovement(delta);
        Session.StagedMovementPresenting=StagedWalking;
        if(Session.PendingVisualMovement is { } move)
        {
            var view=_fixtures.Single(f=>f.CharacterId==move.ActorId);
            if(!view.Moving)
            {
                view.ReconcileToRuntime(Layout.Board);
                var result=Session.AcknowledgeVisualMovement(move.RequestId,view.Cell);
                _message.Text=result.Reason;
            }
        }
    }
    public override void _PhysicsProcess(double delta)
    {
        if(Engine.IsEditorHint())return;
        // Physics picking is only valid here; the clock reads the result if time runs out while a target is hovered.
        var cursor=GetViewport().GetMousePosition();
        _inspectUnit=IsBattlefieldPoint(cursor)?UnitAt(cursor,out _,out _):null;
        _hoverUnit=_attackMode||_abilityMode?_inspectUnit:null;
        if(_pendingSelection is not { } screen)return;
        _pendingSelection=null;if(!Session.IsPresentationBusy&&!StagedWalking)SelectAt(screen);
    }

    // Adapted directly from Battlefield's existing free tactical camera controls/equations.
    // Kept local because that script also owns the production 14x14 encounter and is dirty.
    private void ResetCamera()
    { _focus=new((float)Layout.Board.CenterX,0,(float)Layout.Board.CenterZ);_yaw=0;_camera.Size=(float)(Layout.Board.Width*Layout.Board.CellSize*1.16);UpdateCamera();FitCameraToBoard(); }
    private void UpdateCamera()
    { _camera.Position=_focus+new Vector3(0,24,32).Rotated(Vector3.Up,_yaw);_camera.LookAt(_focus,Vector3.Up); }
    public bool Pick(Vector2 screen,out Cell cell)
    {
        var local=GameplayPoint(screen);var origin=_camera.ProjectRayOrigin(local);var direction=_camera.ProjectRayNormal(local);
        cell=default;if(!IsBattlefieldPoint(screen)||Mathf.Abs(direction.Y)<.00001f) return false;
        float closest=float.PositiveInfinity;
        foreach (float level in _pickingHeights)
        {
            float t = (level - origin.Y) / direction.Y;
            if (t < 0) continue;
            var point = origin + direction * t;
            var candidate = Layout.Board.WorldToCell(point.X, point.Z);
            if (Layout.Terrain.ContainsKey(candidate) && VisibleCellHeight(candidate) == level)
            {
                // Elevated tile footprints can overlap on screen. Resolve tactical intent
                // by the nearest projected center instead of always selecting the upper floor.
                float distance=local.DistanceSquaredTo(_camera.UnprojectPosition(CellPosition(candidate)));
                if(distance<closest){closest=distance;cell=candidate;}
            }
        }
        return float.IsFinite(closest);
    }

    private void VerifyTilePicking()
    {
        var originalYaw=_yaw;var originalSize=_camera.Size;
        int checks=0;
        try
        {
            foreach(float yaw in new[]{0f,.8f,-.8f,1.3f,-1.3f,Mathf.Pi,-2.3f,2.3f})
            {
                _yaw=yaw;_camera.Size=originalSize;UpdateCamera();FitCameraToBoard();
                foreach(var cell in Layout.Board.Cells)
                {
                    bool hit=Pick(WorldToScreen(CellPosition(cell)),out var picked);
                    if(!hit||picked!=cell)
                        throw new InvalidOperationException($"Picking {cell} at yaw {yaw}: hit {hit}, resolved {picked}");
                    checks++;
                }
            }
        }
        finally{_yaw=originalYaw;_camera.Size=originalSize;UpdateCamera();}
        GD.Print($"TILE PICKING PASSED: {checks} tile-center clicks across 8 mirrored camera orientations.");
    }
    public override void _UnhandledInput(InputEvent input)
    {
        if(Engine.IsEditorHint() || _camera is null)return;
        if(input is InputEventKey key && key.Pressed && !key.Echo)
        {
            var code=key.PhysicalKeycode!=Key.None ? key.PhysicalKeycode : key.Keycode;
            if(code==Key.F1){_hud.ToggleHelp();GetViewport().SetInputAsHandled();return;}
            if(key.IsActionPressed(TacticalGridAction,exactMatch:true) && !TacticalTextInputFocused())
            {ToggleGrid();GetViewport().SetInputAsHandled();return;}
            if(code==Key.Escape&&(_attackMode||_transferMode||_abilitiesOpen)&&!Session.IsPresentationBusy)
            {BackToPlanning();GetViewport().SetInputAsHandled();return;}
            if(code==Key.R&&_abilityMode&&!TacticalTextInputFocused()){RotateWall();GetViewport().SetInputAsHandled();return;}
            if(code==Key.Backspace&&!TacticalTextInputFocused()){GoBack();GetViewport().SetInputAsHandled();return;}
            if(code is Key.Enter or Key.KpEnter && _abilityMode && !_confirmAbility.Disabled &&
                !_hud.HelpVisible && !_hud.DeveloperPanel.Visible && !TacticalTextInputFocused())
            {
                CommitPlanThen(ConfirmAbilityUi);
                GetViewport().SetInputAsHandled();
                return;
            }
            if(code==Key.Home)ResetCamera();
        }
        if(input is InputEventMouseMotion motion && (motion.ButtonMask&MouseButtonMask.Middle)!=0)
        {_yaw-=motion.Relative.X*.008f;UpdateCamera();}
        if(input is not InputEventMouseButton mouse || !mouse.Pressed||!IsBattlefieldPoint(mouse.Position))return;
        if(mouse.ButtonIndex==MouseButton.WheelUp)_camera.Size=Mathf.Max(12,_camera.Size-1.5f);
        if(mouse.ButtonIndex==MouseButton.WheelDown)_camera.Size=Mathf.Min((float)(Layout.Board.Width*Layout.Board.CellSize*1.8),_camera.Size+1.5f);
        if(Session.IsPresentationBusy||_combatHud.CombatPlaying)return;
        if(mouse.ButtonIndex==MouseButton.Right)
        {GoBack();return;}
        if(mouse.ButtonIndex==MouseButton.Left)_pendingSelection=mouse.Position;
    }
    private void AdvanceCamera(double delta,float x,float z,float turn)
    {
        var next=_focus+new Vector3(x,0,z).Rotated(Vector3.Up,_yaw).Normalized()*(float)delta*8;
        var min=CellPosition(new(0,0));var max=CellPosition(new(Layout.Board.Width-1,Layout.Board.Height-1));
        _focus=new(Mathf.Clamp(next.X,min.X,max.X),0,Mathf.Clamp(next.Z,min.Z,max.Z));
        _yaw+=turn*(float)delta;
        UpdateCamera();
    }
    public override void _Process(double delta)
    {
        if(Engine.IsEditorHint() || _camera is null)return;
        float x=(Input.IsPhysicalKeyPressed(Key.D)?1:0)-(Input.IsPhysicalKeyPressed(Key.A)?1:0);
        float z=(Input.IsPhysicalKeyPressed(Key.S)?1:0)-(Input.IsPhysicalKeyPressed(Key.W)?1:0);
        float turn=(Input.IsPhysicalKeyPressed(Key.Q)?1:0)-(Input.IsPhysicalKeyPressed(Key.E)?1:0);
        AdvanceCamera(delta,x,z,turn);
        AdvanceMovementViews(delta);
        foreach(var view in _fixtures)view.AdvanceDefeat(delta);
        AdvanceShopReveal(delta);
        UpdateTrees(delta);
        AdvanceActivationClock();
        RefreshMatchHud();
        Cell? hovered=null;
        if(Pick(GetViewport().GetMousePosition(),out var cell))
        { hovered=cell;_hover.Visible=true;_hover.Position=CellPosition(cell,.025f);_status.Text=$"Tile ({cell.X}, {cell.Y}) · {(Layout.Walkable(cell)?"walkable":"static obstacle")} · "+
            (Layout.Castles.FirstOrDefault(c=>c.Footprint.Contains(cell))?.Id ?? "neutral field"); }
        else _hover.Visible=false;
        if(_captureMovement&&_captureStep==0)
        {hovered=new(23,10);_hover.Visible=true;_hover.Position=CellPosition(hovered.Value,.025f);_status.Text="Preview destination (23,10) · Red castle's open eastern gate";}
        UpdateMovementOverlay(hovered);
        if(_capturePolish&&(_captureStep==0||_captureStep==3)&&_reachable.Count>0)
        {
            var destination=_reachable.OrderByDescending(e=>e.Value.Cost).ThenBy(e=>e.Key.X).ThenBy(e=>e.Key.Y).First().Key;
            UpdateMovementOverlay(destination);_hover.Visible=true;_hover.Position=CellPosition(destination,.025f);
        }
        _elapsed+=delta;
        if(!_tacticalGridVerificationStarted && OS.GetCmdlineUserArgs().Contains("--verify-tactical-grid") && _elapsed>1)
        {_tacticalGridVerificationStarted=true;SetProcess(false);VerifyTacticalGrid();return;}
        if (_authoredSnapshotPath is { } snapshotFile && _elapsed > 1)
        {
            _authoredSnapshotPath = null;
            try
            {
                BetaSceneRoundTrip.Verify(SceneFilePath);
                foreach (var tile in Layout.Board.Cells.Where(Layout.Walkable))
                    if (!Pick(WorldToScreen(CellPosition(tile)),out var picked) || picked != tile)
                        throw new InvalidOperationException($"Gameplay camera could not pick tile {tile}.");
                if (OS.GetCmdlineUserArgs().Contains("--verify-central-ruins")) VerifyCentralRuinFootprints();
                if (OS.GetCmdlineUserArgs().Contains("--verify-stair-preview")) VerifyStairPreview();
                if (OS.GetCmdlineUserArgs().Contains("--verify-tile-picking")) VerifyTilePicking();
                System.IO.File.WriteAllText(snapshotFile,System.Text.Json.JsonSerializer.Serialize(Layout.Source));
                GetTree().Quit();
            }
            catch (Exception error) { GD.PushError(error.ToString()); GetTree().Quit(1); }
            return;
        }
        if(_smoke && _elapsed>1) {_smoke=false;SmokeTest();return;}
        if(_capture && _elapsed>(_captureFeedback?(_captureStep==0?2.1:1.1):_captureMovement&&_captureStep==1?.4:2))
        {
            _elapsed=0;
            if(_captureFreeTesting){GetViewport().GetTexture().GetImage().SavePng("res://artifacts/moba_free_testing.png");GetTree().Quit();return;}
            if(_capturePolish){CapturePolish();return;}
            if(_captureHud){CaptureTacticalHud();return;}
            if(_captureAssassin)
            {
                string[] names={"preview","smoke","reset"};string file=$"res://artifacts/moba_assassin_{names[_captureStep]}.png";
                GetViewport().GetTexture().GetImage().SavePng(file);GD.Print($"ASSASSIN CAPTURE (runtime-only staging): {file}");
                if(_captureStep++==0)_confirmAbility.EmitSignal(Button.SignalName.Pressed);
                else if(_captureStep==2){ResetMatch();ResetCamera();}
                else GetTree().Quit();
                return;
            }
            if(_captureTimer)
            {
                string[] names={"initial","urgent","timeout"};string file=$"res://artifacts/moba_timer_{names[_captureStep]}.png";
                GetViewport().GetTexture().GetImage().SavePng(file);GD.Print($"TIMER CAPTURE (injected DEV clock): {file}");
                if(_captureStep++==0)_captureTime!.NowSeconds+=Session.ActivationTimer.Configuration.DurationSeconds*.9;
                else if(_captureStep==2)_captureTime!.NowSeconds+=Session.ActivationTimer.Configuration.DurationSeconds*.1+.01;
                else GetTree().Quit();
                return;
            }
            if(_captureObjectives)
            {
                string[] names={"contested","capture","victory","reset"};string file=$"res://artifacts/moba_objectives_{names[_captureStep]}.png";
                GetViewport().GetTexture().GetImage().SavePng(file);GD.Print($"OBJECTIVE CAPTURE (temporary runtime setup): {file}");
                if(_captureStep++==0)CompleteContestedCaptureDemonstration();else if(_captureStep==2)StageObjectiveVictoryDemonstration();else if(_captureStep==3)ResetMatch();else GetTree().Quit();
                return;
            }
            if(_captureFive)
            {
                string[] names={"overhead","blue_castle","red_castle"};string file=$"res://artifacts/moba_5v5_{names[_captureStep]}.png";
                GetViewport().GetTexture().GetImage().SavePng(file);GD.Print($"5V5 CAPTURE: {file}");
                if(_captureStep++==0){_focus=CellPosition(new(8,12));_camera.Size=14;UpdateCamera();RunCommand(()=>Session.Select("blue_gravebound_colossus"));}
                else if(_captureStep==2){_endActivation.EmitSignal(Button.SignalName.Pressed);_focus=CellPosition(new(21,12));UpdateCamera();RunCommand(()=>Session.Select("red_gentle_guardian"));}
                else GetTree().Quit();
                return;
            }
            if(_captureFeedback)
            {
                string[] names={"combat","defeat","reset"};string file=$"res://artifacts/moba_feedback_{names[_captureStep]}.png";
                GetViewport().GetTexture().GetImage().SavePng(file);GD.Print($"FEEDBACK CAPTURE (temporary runtime setup): {file}");
                if(_captureStep++==0)
                {
                    int round=Session.Round;
                    while(Session.Round==round){Session.Select(Session.Characters.Values.First(c=>Session.CanSelect(c.Id)).Id);Session.EndSelectedActivation();}
                    _combatHud.Clear();StageAttackDemonstration();var target=Session.Characters["nigel"];target.SetShieldHP(0);target.TakeDamage(target.CurrentHealth-1);
                    ConfirmBasicAttack();_combatHud.ToggleHistory();
                }
                else if(_captureStep==2){ResetMatch();ResetCamera();}
                else GetTree().Quit();
                return;
            }
            if(_captureAttack)
            {
                string file=$"res://artifacts/moba_attack_{(_captureStep==0?"preview":"result")}.png";
                GetViewport().GetTexture().GetImage().SavePng(file);GD.Print($"ATTACK CAPTURE (temporary runtime positions only): {file}");
                if(_captureStep++==0)ConfirmBasicAttack();else GetTree().Quit();
                return;
            }
            if(_captureMovement)
            {
                string[] names={"preview","travelling","complete"};
                string file=$"res://artifacts/moba_movement_{names[_captureStep]}.png";
                GetViewport().GetTexture().GetImage().SavePng(file);GD.Print($"MOVEMENT CAPTURE: {file}");
                if(_captureStep++==0)MoveAt(new(23,10));
                else if(_captureStep==3)GetTree().Quit();
                return;
            }
            var path=_captureHotseat ? (_captureStep==0 ? "res://artifacts/moba_hotseat_selection.png" : "res://artifacts/moba_hotseat_player2.png") :
                (_captureStep==0 ? "res://artifacts/moba_beta_overhead.png" : "res://artifacts/moba_beta_castle.png");
            GetViewport().GetTexture().GetImage().SavePng(path);GD.Print($"BETA CAPTURE: {path}");
            if(_captureStep++==0)
            {
                if(_captureHotseat)
                {
                    _endActivation.EmitSignal(Button.SignalName.Pressed);
                    RunCommand(()=>Session.Select(Session.Characters.Values.First(c=>Session.CanSelect(c.Id)).Id));
                }
                else {_focus=CellPosition(new(9,11));_camera.Size=15;UpdateCamera();}
            }
            else GetTree().Quit();
        }
    }
    // Explicit developer smoke/capture setup; never writes fixtures or scene-authored spawn data.
    private void StageAttackDemonstration()
    {
        while(Session.CurrentPlayer!=1)
        {Session.Select(Session.Characters.Values.First(c=>Session.CanSelect(c.Id)).Id);Session.EndSelectedActivation();}
        Session.Characters["hooded_assassin"].SetTacticalPosition(new(14,10));
        Session.Characters["nigel"].SetTacticalPosition(new(15,10));
        foreach(var id in new[]{"hooded_assassin","nigel"})_fixtures.Single(f=>f.CharacterId==id).ReconcileToRuntime(Layout.Board);
        RunCommand(()=>Session.Select("hooded_assassin"));ToggleAttackMode();_attackTargetId="nigel";RefreshMatchHud();
    }
    private async void SmokeTest()
    {
        try
        {
            _smoke=false;
            void Check(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
            Check(_fixtures.Count==Layout.Fixtures.Count,"Fixture count");Check(Layout.Terrain.Count==Layout.Board.Width*Layout.Board.Height,"Floor count");
            BetaSceneRoundTrip.Verify(SceneFilePath);
            // Temporary PackedScenes retain native resource wrappers until managed GC runs.
            // Release them before shutting down the development smoke-test process.
            GC.Collect();GC.WaitForPendingFinalizers();GC.Collect();
            VerifyTilePicking();
            Check(_fixtures.Count(f=>!f.UsedFallback)==Layout.Fixtures.Count,"Expected all original imported models");
            foreach(var f in _fixtures) {f.Select(true);f.Select(false);}
            ResetCamera();
            Check(_endActivation.Disabled,"End Activation must require selection");
            var friendly=_fixtures.Single(f=>f.CharacterId==Session.Characters.Values.First(c=>c.TeamId==Session.CurrentPlayer).Id);
            var torso=WorldToScreen(friendly.GlobalPosition+new Vector3(0,.8f,0));
            _UnhandledInput(new InputEventMouseButton {ButtonIndex=MouseButton.Left,Pressed=true,Position=torso});
            _PhysicsProcess(0);
            Check(Session.SelectedFixtureId==friendly.CharacterId&&!_endActivation.Disabled,"Model click must select runtime fixture");
            Check(_details.Text.Contains($"HP {friendly.RuntimeCharacter!.CurrentHealth}/{friendly.RuntimeCharacter.BaseStats.MaxHealth}"),"Runtime HP HUD");
            _UnhandledInput(new InputEventMouseButton {ButtonIndex=MouseButton.Right,Pressed=true,Position=_hud.BattlefieldRect.GetCenter()});
            Check(Session.SelectedFixtureId is null&&_endActivation.Disabled,"Right-click deselection");
            // Every blue tile takes a move order, including those hidden behind a neighbour's model.
            foreach(var mover in Session.Characters.Values.Where(c=>Session.CanSelect(c.Id)).ToArray())
            {
                RunCommand(()=>Session.Select(mover.Id));
                foreach(var tile in _reachable.Keys.ToArray())
                {
                    var click=WorldToScreen(CellPosition(tile));
                    if(!IsBattlefieldPoint(click))continue; // Under the unit menu.
                    SelectAt(click);
                    Check(_plannedMove?.ActorId==mover.Id&&_plannedMove.Destination==tile,$"{mover.Id} can click reachable tile {tile} beside other units");
                    GoBack();
                }
            }
            RunCommand(()=>Session.Select(null));
            int initialRound=Session.Round;var completed=new HashSet<string>();
            while(Session.Round==initialRound)
            {
                var actor=Session.Characters.Values.First(c=>Session.CanSelect(c.Id));
                int player=actor.TeamId;
                var actorView=_fixtures.Single(f=>f.CharacterId==actor.Id);
                SelectAt(WorldToScreen(actorView.GlobalPosition+new Vector3(0,.85f,0)));
                Check(Session.SelectedFixtureId==actor.Id,$"Crowded model selection: {actor.Id}");
                RunCommand(()=>Session.Select(null));
                SelectAt(WorldToScreen(CellPosition(actor.TacticalPosition!.Value)));
                Check(Session.SelectedFixtureId==actor.Id,"Tile selection");
                // Emit the real button signal, following the exact UI-to-domain path.
                _endActivation.EmitSignal(Button.SignalName.Pressed);
                Check(completed.Add(actor.Id),"Unit activated twice");
                if(Session.Round==initialRound)Check(actor.HasActedThisRound,"Domain activation flag");
                if(Session.Round==initialRound&&Session.Characters.Values.Any(c=>c.TeamId is 1 or 2&&c.TeamId!=player&&c.CanAct))
                    Check(Session.CurrentPlayer!=player,"Players must alternate when both are eligible");
            }
            Check(completed.Count==Session.Characters.Values.Count(c=>!Session.IsNeutral(c))&&Session.Round==initialRound+1,"Automatic round reset");
            Check(Session.Characters.Values.All(c=>!c.HasActedThisRound),"Readiness reset");
            var nigel=_fixtures.Single(f=>f.CharacterId=="nigel");
            var authoredNigelCell=Layout.Fixtures.Single(f=>f.CharacterId=="nigel").Cell;
            // Historical movement smoke starts outside the fort; the authored 5v5 spawn is retained.
            Session.Characters["nigel"].SetTacticalPosition(new(27,12));nigel.ReconcileToRuntime(Layout.Board);
            if(Session.CurrentPlayer!=Session.Characters["nigel"].TeamId)
            {
                RunCommand(()=>Session.Select(Session.Characters.Values.First(c=>Session.CanSelect(c.Id)).Id));
                _endActivation.EmitSignal(Button.SignalName.Pressed);
            }
            // Staged transforms have not reached a physics tick; use the authoritative occupied tile.
            SelectAt(WorldToScreen(nigel.Position));
            Check(Session.SelectedFixtureId=="nigel"&&Session.RemainingMovement==4,"Nigel MOV 4 selection");
            UpdateMovementOverlay(new(23,14));
            Check(_hoverPlan is null&&_hover.MaterialOverride==_invalidMaterial,"Blocked destination presentation");
            Check(Session.MoveTo(new(23,14)).Outcome==MovementOutcome.Rejected&&Session.Activations.ActiveCharacter is null,"Invalid move consumes nothing");
            UpdateMovementOverlay(new(25,12));
            Check(_hoverPlan?.Cost==2&&_movementTiles[new(25,12)].Visible,"Reachable highlight and shortest-path preview");
            Check(_status.Text.Contains("2/4 MOV"),"Actual path cost / movement budget label");
            RunCommand(()=>Session.Select(null));
            Check(_hoverPlan is null&&_movementTiles.Values.All(v=>!v.Visible)&&_hover.MaterialOverride==_neutralHoverMaterial,"Deselection clears cached path/highlights immediately");
            RunCommand(()=>Session.Select("nigel"));UpdateMovementOverlay(new(25,12));
            Check(_movementTiles.Where(e=>e.Value.Visible).Select(e=>e.Key).ToHashSet().SetEquals(Session.ReachableDestinations().Keys),"Visible movement destinations equal authoritative routes");
            Check(_reachableMaterial.AlbedoColor!=_pathMaterial.AlbedoColor,"Reachable and path colors differ");
            var visualStart=nigel.Position;
            SelectAt(WorldToScreen(CellPosition(new(25,12))));
            // A floor click walks the unit at once, but the session commits only with an action.
            Check(_plannedMove?.Destination==new Cell(25,12)&&Session.Characters["nigel"].TacticalPosition==new Cell(27,12)
                &&Session.Activations.ActiveCharacter is null,"Click walks without committing");
            Check(nigel.Moving&&nigel.AnimationController.State==CharacterAnimationState.Walk&&nigel.Position==visualStart,"Walk starts at the origin");
            _endActivation.EmitSignal(Button.SignalName.Pressed);
            Check(!Session.Characters["nigel"].HasActedThisRound&&_plannedMove is not null,"End blocked while walking");
            AdvanceMovementViews(.1);
            Check(nigel.Position.DistanceTo(visualStart)>0&&nigel.Position.DistanceTo(visualStart)<1,"Smooth intermediate position");
            AdvanceMovementViews(20);RefreshMatchHud();UpdateMovementOverlay(null);
            Check(!nigel.Moving&&nigel.Position==CellPosition(new(25,12))&&nigel.AnimationController.State==CharacterAnimationState.Idle,"Unit arrives and idles");
            Check(_moveZone.Count==0&&_attackZone.SetEquals(Session.AttackableCells(new Cell(25,12))),"Only attack range from the new tile remains");
            SelectAt(WorldToScreen(CellPosition(new(26,12))));
            Check(_plannedMove?.Destination==new Cell(25,12),"A second tile click does not move again");
            _UnhandledInput(new InputEventKey {PhysicalKeycode=Key.Backspace,Pressed=true});
            Check(_plannedMove is null&&nigel.Position==visualStart&&Session.SelectedFixtureId=="nigel"&&Session.RemainingMovement==4
                &&Session.Activations.ActiveCharacter is null&&_moveZone.Count>0,"Backspace undoes the move and restores the range");
            SelectAt(WorldToScreen(CellPosition(new(25,12))));AdvanceMovementViews(20);RefreshMatchHud();
            bool acted=false;CommitPlanThen(()=>acted=true);RefreshMatchHud();
            Check(acted&&Session.Characters["nigel"].TacticalPosition==new Cell(25,12)&&!Session.IsPresentationBusy&&!nigel.Moving
                &&nigel.Position==CellPosition(new(25,12)),"Choosing an action commits the move without replaying it");
            Check(Session.Activations.CanUseMainAction&&!Session.Characters["nigel"].HasActedThisRound,"Move retains activation/Main Action");
            Check(_details.Text.Contains("Position (25, 12)"),"Runtime coordinate HUD");
            Check(Session.RemainingMovement==0&&Session.MoveTo(new(24,12)).Outcome==MovementOutcome.Rejected,"Unsplit movement opportunity");
            Check(Layout.Fixtures.Single(f=>f.CharacterId=="nigel").Cell==authoredNigelCell,"Authored spawn remains unchanged");
            _endActivation.EmitSignal(Button.SignalName.Pressed);
            Check(Session.CurrentPlayer==1,"End after movement passes control");
            int movementRound=Session.Round;
            while(Session.Round==movementRound)
            {
                RunCommand(()=>Session.Select(Session.Characters.Values.First(c=>Session.CanSelect(c.Id)).Id));
                _endActivation.EmitSignal(Button.SignalName.Pressed);
            }
            Check(!Session.Activations.MovementUsed&&Session.Characters["nigel"].TacticalPosition==new Cell(25,12),"Round reset preserves moved positions");
            StageAttackDemonstration();
            Check(_attackMode&&!_confirmAttack.Disabled&&_attackRings["nigel"].Visible,"Attack button enables legal target and confirmation");
            Check(!_attackRings["gentle_guardian"].Visible&&_attackPreview.Text.Contains("100% hit"),"No allied targets; production chance preview");
            int hpBefore=Session.Characters["nigel"].CurrentHealth;
            // Exercise the real target-click handler using the target's occupied floor cell.
            SelectAt(WorldToScreen(CellPosition(new(15,10))));
            Check(_attackTargetId=="nigel"&&Session.Characters["nigel"].CurrentHealth==hpBefore,"Target click previews without damage");
            _confirmAttack.EmitSignal(Button.SignalName.Pressed);
            Check(Session.Characters["nigel"].CurrentHealth<hpBefore&&_message.Text.Contains("HIT"),"Production attack updates actual HP and feedback");
            Check(Session.Characters["hooded_assassin"].HasActedThisRound&&Session.CurrentPlayer==2&&!_attackMode&&_confirmAttack.Disabled,"Production Main Action ends activation and passes control");
            Check(_attackRings.Values.All(r=>!r.Visible)&&_movementTiles.Values.All(t=>!t.Visible),"Attack completion clears targeting and movement overlays");
            hpBefore=Session.Characters["nigel"].CurrentHealth;_confirmAttack.EmitSignal(Button.SignalName.Pressed);
            Check(Session.Characters["nigel"].CurrentHealth==hpBefore,"Repeated confirmation does nothing");
            Check(Layout.Fixtures.Single(f=>f.CharacterId=="nigel").Cell==authoredNigelCell,"Attack test leaves authored source unchanged");
            Check(Session.CombatHistory.Records.Count==1&&_combatHud.FloatingCount>0&&_combatHud.HistoryText.Contains("Counter"),"Resolved combat populates chronological history and floating feedback");
            _combatHud.ToggleHistory();Check(_combatHud.HistoryExpanded,"Combat history expands");_combatHud.ToggleHistory();Check(!_combatHud.HistoryExpanded,"Combat history collapses");
            Check(_combatHud.HealthText("nigel").Contains($"{Session.Characters["nigel"].CurrentHealth}/52 HP"),"World health display reflects authoritative combat HP");
            for(int cycle=0;cycle<2;cycle++)
            {
                _resetMatch.EmitSignal(Button.SignalName.Pressed);
                Check(Session.Round==1&&Session.CurrentPlayer==StartingPlayer&&Session.SelectedCharacter is null,"Reset restores initial round/player/selection");
                Check(Session.CombatHistory.Records.Count==0&&_combatHud.HistoryText==""&&_combatHud.FloatingCount==0&&!_combatHud.HistoryExpanded,"Reset clears history and queued floating feedback");
                Check(_readiness.Text.Contains(Session.Readiness(1).Text)&&_readiness.Text.Contains(Session.Readiness(2).Text),"Reset readiness HUD reads both runtime rosters");
                foreach(var fixture in _fixtures)
                {
                    var c=Session.Characters[fixture.CharacterId];
                    Check(ReferenceEquals(c,fixture.RuntimeCharacter)&&c.TacticalPosition==fixture.Fixture.Cell&&fixture.GlobalPosition==CellPosition(fixture.Fixture.Cell),"Reset rebinds initial domain positions and visual transforms");
                    Check(c.CurrentHealth==c.BaseStats.MaxHealth&&c.ShieldHP==0&&!c.IsDefeated&&!c.HasActedThisRound,"Reset restores HP/shields/life/readiness");
                    Check(fixture.GetChildren().OfType<StaticBody3D>().Count()==1&&!_combatHud.HealthVisible(c.Id),"Repeated reset reuses picking body and leaves unselected health bars hidden");
                }
                StageAttackDemonstration();var target=Session.Characters["nigel"];target.SetShieldHP(0);target.TakeDamage(target.CurrentHealth-1);
                _confirmAttack.EmitSignal(Button.SignalName.Pressed);
                Check(target.IsDefeated&&!Session.CanSelect(target.Id)&&!_combatHud.HealthVisible(target.Id),"Lethal attack hides health and rejects active selection");
                Check(_readiness.Text.Contains(Session.Readiness(2).Text)&&Session.Readiness(2).Ready==Session.Readiness(2).Total-1,"Defeated units are excluded from the readiness HUD");
                Check(nigel.GetNode<StaticBody3D>("RuntimeSelectionBody").CollisionLayer==0&&nigel.GetNode<Label3D>("Nameplate").Text.Contains("DEFEATED"),"Defeated visual has no picking body and is labeled");
                Check(nigel.AnimationController.State!=CharacterAnimationState.Death,"Lethal reaction waits for animated contact");
                _combatHud._Process(100);
                Check(nigel.AnimationController.State==CharacterAnimationState.Death,"Lethal reaction plays at animated contact");
                nigel.AdvanceDefeat(.1);RefreshMatchHud();var body=nigel.GetNode<Node3D>(nigel.ModelNodePath);
                Check(body.Visible&&!nigel.Removed,"Defeated unit stays while its death clip plays");
                nigel.AdvanceDefeat(20);RefreshMatchHud();
                Check(!body.Visible&&nigel.GetNode<Label3D>("Nameplate").Text==""&&!nigel.GetNode<Node3D>("TeamIndicator").Visible,"Defeated unit leaves the board after its death clip");
                _resetMatch.EmitSignal(Button.SignalName.Pressed);
                RunCommand(()=>Session.Select(Session.Characters.Values.First(c=>Session.CanSelect(c.Id)).Id));
                var route=Session.ReachableDestinations().First().Key;MoveAt(route);
                Check(Session.IsPresentationBusy,"Reset test stages pending visual movement");
                var cameraBeforeReset=(_focus,_yaw,_camera.Size);
                _pendingSelection=new Vector2(1,1);_resetMatch.EmitSignal(Button.SignalName.Pressed);
                Check(cameraBeforeReset==(_focus,_yaw,_camera.Size),"Reset preserves camera focus/orientation/zoom");
                Check(!Session.IsPresentationBusy&&_fixtures.All(f=>!f.Moving)&&_pendingSelection is null,"Reset cancels pending movement and old queued clicks");
                Check(_fixtures.All(f=>!f.Removed&&f.GetNode<Node3D>(f.ModelNodePath).Visible),"Reset brings removed units back");
                Check(_fixtures.All(f=>f.GetNode<StaticBody3D>("RuntimeSelectionBody").CollisionLayer==2),"Reset restores living picking bodies after defeat");
            }
            // Every fixture, including reused opposing definitions, must drive its own model's playback.
            var travelled=new HashSet<string>();int travelRound=Session.Round;
            while(Session.Round==travelRound)
            {
                var actor=Session.Characters.Values.First(c=>Session.CanSelect(c.Id));RunCommand(()=>Session.Select(actor.Id));
                var view=_fixtures.Single(f=>f.CharacterId==actor.Id);var destination=Session.ReachableDestinations().OrderBy(r=>r.Value.Cost).First().Key;
                MoveAt(destination);Check(view.Moving&&Session.PendingVisualMovement?.ActorId==actor.Id,$"Independent visual movement binding: {actor.Id}");
                AdvanceMovementViews(20);RefreshMatchHud();Check(view.Cell==destination&&view.GlobalPosition==CellPosition(destination)&&!view.Moving,$"Independent visual reconciliation: {actor.Id}");
                Check(travelled.Add(actor.Id),"No duplicate movement activations");_endActivation.EmitSignal(Button.SignalName.Pressed);
            }
            Check(travelled.Count==Session.Characters.Values.Count(c=>!Session.IsNeutral(c)),"All ten fixtures complete movement/alternating activations");
            _resetMatch.EmitSignal(Button.SignalName.Pressed);
            VerifyObjectiveSmoke();
            VerifyTimerSmoke();
            VerifyAssassinSmoke();
            VerifyMatchAbilities();
            await VerifyHudSmoke();
            VerifyForecastSmoke();
            VerifyHealthBarSmoke();
            VerifyPolishSmoke();
            await VerifyModelPickingSmoke();
            VerifyEconomySmoke();
            VerifyFreeTestingSmoke();
            float size=_camera.Size;
            _UnhandledInput(new InputEventMouseButton {ButtonIndex=MouseButton.WheelUp,Pressed=true,Position=_hud.BattlefieldRect.GetCenter()});
            Check(_camera.Size<size,"Wheel zoom in");
            _UnhandledInput(new InputEventMouseButton {ButtonIndex=MouseButton.WheelDown,Pressed=true,Position=_hud.BattlefieldRect.GetCenter()});
            Check(Mathf.IsEqualApprox(size,_camera.Size),"Wheel zoom out");
            float yawBefore=_yaw;
            _UnhandledInput(new InputEventMouseMotion {ButtonMask=MouseButtonMask.Middle,Relative=new(40,0)});
            Check(!Mathf.IsEqualApprox(yawBefore,_yaw),"Middle-drag rotation");
            bool gridBefore=_grid.Visible;
            _UnhandledInput(new InputEventKey {PhysicalKeycode=Key.G,Pressed=true});
            Check(_grid.Visible!=gridBefore,"Grid toggle");
            _UnhandledInput(new InputEventKey {PhysicalKeycode=Key.G,Pressed=true});
            var focusBefore=_focus;
            AdvanceCamera(.5,1,0,0);
            Check(_focus.DistanceTo(focusBefore)>1,"Camera pan");
            _UnhandledInput(new InputEventKey {PhysicalKeycode=Key.Home,Pressed=true});
            Check(_focus==new Vector3((float)Layout.Board.CenterX,0,(float)Layout.Board.CenterZ) && _yaw==0,"Home recenter");
            if(_snapshotPath is not null)System.IO.File.WriteAllText(_snapshotPath,
                System.Text.Json.JsonSerializer.Serialize(Layout.Source));
            ResetCamera();GD.Print($"GODOT MOBA BETA SMOKE PASSED: authored round-trip, {_fixtures.Count} original fixtures, movement/combat/castles/VP/victory/timer regressions, Assassin ability UI, smoke preview/cast/teleport/cleanup, observer visibility and occupancy, five active kits, ability timeout/reset and preserved camera/grid.");GetTree().Quit();
        }
        catch(Exception error){GD.PushError(error.ToString());GetTree().Quit(1);}
    }
}
