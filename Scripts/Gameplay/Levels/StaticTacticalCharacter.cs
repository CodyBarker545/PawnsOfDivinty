using Godot;
using PawnsOfDivinity.Core.Combat;
using System;
using System.Collections.Generic;
using System.Linq;
using PawnsOfDivinity;
using PawnsOfDivinity.Core.Characters;
using PawnsOfDivinity.Gameplay.Levels;
using Cell = PawnsOfDivinity.Core.Abilities.GridPosition;

/// <summary>Serialized fixture; authored transforms and original model resources are never rebuilt.</summary>
[Tool]
public partial class StaticTacticalCharacter : Node3D
{
    [Export] public string CharacterId { get; set; } = "";
    [Export] public string DefinitionId { get; set; } = "";
    [Export] public string DisplayName { get; set; } = "";
    [Export] public int TeamId { get; set; }
    [Export] public NodePath ModelNodePath { get; set; } = new("Facing/Model");
    public BetaCharacterFixture Fixture { get; private set; } = null!;
    private string? _sourcePath;
    public string? AuthoredModelPath => _sourcePath ?? GetNodeOrNull<Node3D>(ModelNodePath)?.SceneFilePath;
    private readonly List<Vector3> _pickPoints = new();
    public bool UsedFallback => false;
    public Character? RuntimeCharacter { get; private set; }
    public Cell Cell=>RuntimeCharacter?.TacticalPosition??Fixture.Cell;
    public bool Moving=>_travel.Count>0;
    public bool VisibleToObserver {get;private set;}=true;
    public bool Ghost {get;private set;}
    private const float GhostOpacity=.4f;
    private bool _ghostShown;
    private readonly List<(MeshInstance3D Mesh,int Surface,Material? Previous)> _ghostSurfaces=new();
    public Vector3 PickingAnchor
    {
        get
        {
            var anchor=GetNode<CollisionShape3D>("RuntimeSelectionBody/ModelPickShape").GlobalPosition;
            // Keep overlapping hits ranked by torso position even when headgear raises the box center.
            anchor.Y=Mathf.Min(anchor.Y,GlobalPosition.Y+.9f);
            return anchor;
        }
    }
    private readonly Queue<Cell> _travel=new();
    private RectangularBoard? _travelBoard;
    private MeshInstance3D _selection = null!;
    private MeshInstance3D _teamIndicator = null!;
    private StandardMaterial3D _teamMaterial = null!;
    private Color _teamColor;
    private readonly List<(GeometryInstance3D Geometry,Material? Material)> _modelGeometry=new();
    private StandardMaterial3D _defeatMaterial=null!;
    public CharacterAnimationController AnimationController {get;private set;}=null!;
    private int? _lastHealth;
    private bool _wasDefeated;
    public bool CombatReactionScheduled { get; set; }
    /// <summary>Display only: nothing is walking, reacting or mid-clip, and a fallen unit has finished leaving the board.</summary>
    public bool PresentationSettled => !Moving && !CombatReactionScheduled
        && (RuntimeCharacter?.IsDefeated == true ? !RemoveWhenDefeated || Removed : !AnimationController.PlayingAction);
    /// <summary>Match units leave the board once their death clip ends. The gallery keeps its grey body.</summary>
    public bool RemoveWhenDefeated { get; set; }
    public bool Removed { get; private set; }
    private const double DeathHoldSeconds=.4;
    private double _deathSeconds;
    /// <summary>Display only: the rules already ignore a defeated unit from the moment it dies.</summary>
    public void AdvanceDefeat(double delta)
    {
        if(RuntimeCharacter?.IsDefeated!=true){_deathSeconds=0;Removed=false;return;}
        if(!RemoveWhenDefeated||Removed)return;
        if(AnimationController.State!=CharacterAnimationState.Death)
        {
            // Wait for the blow to land. Nothing pending means its cue was cleared, so fall now.
            if(CombatReactionScheduled)return;
            AnimationController.Request(CharacterAnimationState.Death);
        }
        _deathSeconds+=Math.Max(0,delta);
        Removed=_deathSeconds>=AnimationController.ClipLength(CharacterAnimationState.Death)+DeathHoldSeconds;
    }
    private Transform3D _authoredFacing;
    public MobaUnitPresentation? Presentation=>RuntimeCharacter is { } c?MobaUnitPresentation.Capture(c):null;
    public override void _Ready()
    {
        if(Engine.IsEditorHint())return;
        _authoredFacing=GetNode<Node3D>("Facing").Transform;
        _selection=GetNode<MeshInstance3D>("Selection");
        _teamIndicator=GetNode<MeshInstance3D>("TeamIndicator");
        _teamMaterial=(StandardMaterial3D)_teamIndicator.MaterialOverride.Duplicate();
        _teamColor=_teamMaterial.AlbedoColor;
        _teamIndicator.MaterialOverride=_teamMaterial;
        // Refine the existing selector in-place; no second selected-unit indicator.
        _selection.Mesh=new TorusMesh {InnerRadius=.52f,OuterRadius=.60f,Rings=24,RingSegments=8};
        _selection.MaterialOverride=new StandardMaterial3D {AlbedoColor=TeamId==1?new(.15f,.92f,1):new(.68f,.55f,1),ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded};
        _selection.Position=new(0,.065f,0);
        var model=GetNodeOrNull<Node3D>(ModelNodePath);
        if (model is not null)
        {
            _sourcePath = model.SceneFilePath;
            // Preserve the authored selection volume independently of animated equipment.
            foreach (var mesh in model.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>())
            {
                if (mesh.Mesh is null) continue;
                var relative = GlobalTransform.AffineInverse() * mesh.GlobalTransform;
                for (int i=0;i<8;i++) _pickPoints.Add(relative * mesh.GetAabb().GetEndpoint(i));
            }
            var playback = CharacterAnimationController.PlaybackPath(_sourcePath);
            if (playback != _sourcePath)
            {
                var animated = GD.Load<PackedScene>(playback).Instantiate<Node3D>();
                animated.Transform = model.Transform;
                animated.Name = model.Name;
                var parent = model.GetParent();
                parent.RemoveChild(model);
                model.QueueFree();
                parent.AddChild(animated);
                model = animated;
            }
        }
        if(model is not null)Freeze(model);
        AnimationController=new CharacterAnimationController {Name="CharacterAnimationController"};
        AddChild(AnimationController);
        if(model is not null)AnimationController.Initialize(model);
        if(model is not null)RememberGeometry(model);
        if(model is not null&&TeamId==0)ApplyNeutralRim(model);
        _defeatMaterial=new StandardMaterial3D {AlbedoColor=Colors.DimGray,ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded};
    }
    /// <summary>Display only: an amber edge glow so brown neutral goblins read against dirt and grass.</summary>
    private static void ApplyNeutralRim(Node3D model)
    {
        var rim=new ShaderMaterial {Shader=new Shader {Code=@"shader_type spatial;
render_mode blend_add, unshaded, depth_draw_never, cull_back;
uniform vec4 rim_color : source_color = vec4(1.0, 0.72, 0.22, 1.0);
uniform float strength = 1.6;
void fragment() {
	float rim = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 2.2);
	ALBEDO = rim_color.rgb * rim * strength;
}"}};
        foreach(var mesh in model.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>())mesh.MaterialOverlay=rim;
    }
    public void Bind(BetaCharacterFixture fixture)
    {
        if(string.IsNullOrWhiteSpace(AuthoredModelPath))
            throw new InvalidOperationException($"{GetPath()}: restore the original model at {ModelNodePath}; placeholders are not supported.");
        Fixture=fixture;
    }
    public void Select(bool selected) => _selection.Visible=selected;
    private readonly List<BoneAttachment3D> _sockets = new();
    private WeaponCategory? _equipment;

    public void SyncEquipment(WeaponCategory category)
    {
        if (_equipment == category) return;
        var model = GetNode<Node3D>(ModelNodePath);
        if (model.HasMeta("cinematic"))
        {
            _equipment = category;
            foreach (var (geometry,_) in _modelGeometry)
                if (geometry is MeshInstance3D mesh && mesh.Skin is null)
                    mesh.Visible = category != WeaponCategory.Unarmed;
            return;
        }
        var skeleton = model.FindChildren("*","Skeleton3D",true,false).OfType<Skeleton3D>().FirstOrDefault();
        if (skeleton is null) return;
        foreach (var socket in _sockets)
        {
            skeleton.RemoveChild(socket);
            socket.QueueFree();
        }
        _sockets.Clear();
        _equipment = category;
        foreach (var grip in Grip.Loadout(System.IO.Path.GetFileNameWithoutExtension(model.SceneFilePath), category))
        {
            var bone = grip.Bone(skeleton.FindBone("mixamorig_RightHand") >= 0 ? "mixamorig_" : "");
            if (skeleton.FindBone(bone) < 0) { GD.PushWarning($"Missing {bone} on {CharacterId}"); continue; }
            var scene = GD.Load<PackedScene>($"res://Assets/CourtEquipment/{grip.Asset}.glb");
            if (scene is null) continue;
            var socket = new BoneAttachment3D { Name = $"Gear{grip.Slot}", BoneName = bone };
            skeleton.AddChild(socket);
            var prop = scene.Instantiate<Node3D>();
            prop.Transform = new(new Basis(grip.Rotation.Normalized()).Scaled(Vector3.One * grip.Scale), grip.Position);
            socket.AddChild(prop);
            _sockets.Add(socket);
        }
        if(_ghostShown)ShowGhost(true); // New equipment fades with its owner.
    }

    public void BindRuntime(Character character)
    {
        if(character.Id!=CharacterId || character.TeamId!=TeamId || character.TacticalPosition!=Fixture.Cell)
            throw new InvalidOperationException($"{CharacterId}: scene/runtime identity, team or position mismatch.");
        RuntimeCharacter=character;
        GetNode<Node3D>("Facing").Transform=_authoredFacing;
        _lastHealth=character.CurrentHealth;_wasDefeated=character.IsDefeated;
        CombatReactionScheduled=false;Removed=false;_deathSeconds=0;
        AnimationController.Reset();
        // A picking-only body, following TacticalUnit's existing layer-2 convention. It blocks no movement.
        if(GetNodeOrNull<StaticBody3D>("RuntimeSelectionBody") is not null)return;
        var body=new StaticBody3D {Name="RuntimeSelectionBody",CollisionLayer=2,CollisionMask=0};
        body.SetMeta("fixture_id",CharacterId);
        // Imported characters vary in height/width. Cover the actual transformed model, including
        // its head, rather than relying on a fixed 1.7-unit proxy that can stop below the mesh.
        var min=new Vector3(-.425f,0,-.425f);var max=new Vector3(.425f,1.7f,.425f);
        foreach (var point in _pickPoints) { min=min.Min(point);max=max.Max(point); }
        var margin=Vector3.One*.06f;
        body.AddChild(new CollisionShape3D {Name="ModelPickShape",Position=(min+max)/2,Shape=new BoxShape3D {Size=max-min+margin*2}});
        AddChild(body);
    }
    public void RefreshRuntime(bool selected,bool eligible,bool visibleToObserver=true,string smokeStatus="")
    {
        if(RuntimeCharacter is not { } c)return;
        var state=MobaUnitPresentation.Capture(c);
        if(!state.Defeated&&_wasDefeated)
        {
            AnimationController.Reset();
            AnimationController.Request(CharacterAnimationState.Respawn);
        }
        else if(!CombatReactionScheduled)
        {
            if(state.Defeated&&!_wasDefeated)AnimationController.Request(CharacterAnimationState.Death);
            else if(!state.Defeated&&_lastHealth is { } hp&&state.HP<hp)AnimationController.Request(CharacterAnimationState.HitReaction);
        }
        _lastHealth=state.HP;_wasDefeated=state.Defeated;
        foreach (var socket in _sockets) socket.Visible = !state.Defeated;
        // Hotseat choice: an invisible unit stays on screen as a ghost for both players. VisibleToObserver still
        // controls targeting, picking, health and rings, so the smoke rules are unchanged.
        VisibleToObserver=visibleToObserver;
        Ghost=!state.Defeated&&(!visibleToObserver||smokeStatus=="INVISIBLE");
        GetNode<Node3D>(ModelNodePath).Visible=!Removed;
        _teamIndicator.Visible=!state.Defeated;
        GetNode<Label3D>("Nameplate").Visible=visibleToObserver;
        Select(selected&&!state.Defeated&&visibleToObserver);
        GetNode<StaticBody3D>("RuntimeSelectionBody").CollisionLayer=state.Pickable&&visibleToObserver?2u:0u;
        foreach(var entry in _modelGeometry)entry.Geometry.MaterialOverride=state.Defeated&&!RemoveWhenDefeated?_defeatMaterial:entry.Material;
        if(Ghost!=_ghostShown)ShowGhost(Ghost);
        _teamMaterial.AlbedoColor=c.HasActedThisRound?_teamColor.Darkened(.4f):eligible?_teamColor.Lightened(.15f):_teamColor;
        GetNode<Label3D>("Nameplate").Text=Removed?"":c.IsDefeated?"† DEFEATED":selected?c.Name+(smokeStatus!=""?$" · {smokeStatus}":""):"";
    }
    /// <summary>GL Compatibility ignores GeometryInstance3D.Transparency, so this swaps in translucent material copies.</summary>
    private void ShowGhost(bool on)
    {
        _ghostShown=on;
        foreach(var (mesh,surface,previous) in _ghostSurfaces)
            if(GodotObject.IsInstanceValid(mesh))mesh.SetSurfaceOverrideMaterial(surface,previous);
        _ghostSurfaces.Clear();
        if(!on)return;
        var copies=new Dictionary<Material,Material>();
        foreach(var mesh in GetNode<Node3D>(ModelNodePath).FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>())
            for(int i=0;i<(mesh.Mesh?.GetSurfaceCount()??0);i++)
            {
                if(mesh.GetActiveMaterial(i) is not BaseMaterial3D solid)continue;
                if(!copies.TryGetValue(solid,out var ghost))
                {
                    var copy=(BaseMaterial3D)solid.Duplicate();
                    copy.Transparency=BaseMaterial3D.TransparencyEnum.Alpha;
                    copy.DepthDrawMode=BaseMaterial3D.DepthDrawModeEnum.Always; // Hides the far side of the body.
                    copy.AlbedoColor=copy.AlbedoColor with {A=GhostOpacity};
                    copies[solid]=ghost=copy;
                }
                _ghostSurfaces.Add((mesh,i,mesh.GetSurfaceOverrideMaterial(i)));
                mesh.SetSurfaceOverrideMaterial(i,ghost);
            }
    }
    /// <summary>Checks the materials really drawn, not just the flag.</summary>
    public bool DrawnTranslucent=>GetNode<Node3D>(ModelNodePath).FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>()
        .Where(m=>m.Mesh is not null&&m.IsVisibleInTree()).All(m=>Enumerable.Range(0,m.Mesh.GetSurfaceCount())
            .All(i=>m.GetActiveMaterial(i) is BaseMaterial3D {Transparency:BaseMaterial3D.TransparencyEnum.Alpha}));
    private void RememberGeometry(Node node)
    {
        if(node is GeometryInstance3D geometry)_modelGeometry.Add((geometry,geometry.MaterialOverride));
        foreach(Node child in node.GetChildren())RememberGeometry(child);
    }
    /// <summary>Visual playback only: domain position was committed by MovementActionExecutor already.</summary>
    public void PresentMovement(MovementActionResult result,RectangularBoard board)
    {
        if(Moving||RuntimeCharacter is null||result.ActorId!=RuntimeCharacter.Id||result.FinalPosition!=RuntimeCharacter.TacticalPosition)
            throw new InvalidOperationException("Movement view/result binding mismatch.");
        _travelBoard=board;
        if(result.TraversedPath.Count<2){ReconcileToRuntime(board);return;}
        GlobalPosition=Center(result.TraversedPath[0],board);
        foreach(var cell in result.TraversedPath.Skip(1))_travel.Enqueue(cell);
        AnimationController.SetMoving(Moving);
    }
    private Vector3? _stagedFacing;
    /// <summary>Walks an uncommitted move. Runtime position stays at the origin until the session commits it.</summary>
    public void PresentStagedMovement(IReadOnlyList<Cell> path,RectangularBoard board)
    {
        if(Moving||RuntimeCharacter is null||path.Count<2||path[0]!=RuntimeCharacter.TacticalPosition)
            throw new InvalidOperationException("Staged movement view/path mismatch.");
        _travelBoard=board;_stagedFacing=GetNode<Node3D>("Facing").Rotation;
        foreach(var cell in path.Skip(1))_travel.Enqueue(cell);
        AnimationController.SetMoving(Moving);
    }
    /// <summary>Puts an undone move back exactly as it was, including facing.</summary>
    public void CancelStagedMovement(RectangularBoard board)
    {
        ReconcileToRuntime(board);
        if(_stagedFacing is { } facing)GetNode<Node3D>("Facing").Rotation=facing;
        _stagedFacing=null;
    }
    public void AdvanceMovement(double delta)
    {
        if(_travelBoard is null)return;
        float budget=(float)Math.Max(0,delta)*4f;
        while(_travel.TryPeek(out var cell)&&budget>0)
        {
            var target=Center(cell,_travelBoard);float distance=GlobalPosition.DistanceTo(target);
            FaceTowards(target);
            if(distance<=budget){GlobalPosition=target;budget-=distance;_travel.Dequeue();}
            else {GlobalPosition=GlobalPosition.MoveToward(target,budget);break;}
        }
        AnimationController.SetMoving(Moving);
    }
    public void ReconcileToRuntime(RectangularBoard board)
    {_travel.Clear();GlobalPosition=Center(Cell,board);AnimationController.SetMoving(false);}
    public void PresentAttack(Vector3 target, CharacterAnimationState action = CharacterAnimationState.Attack)
    {FaceTowards(target);AnimationController.Request(action);}
    private void FaceTowards(Vector3 target)
    {
        var direction=target-GlobalPosition;
        if(direction.LengthSquared()<.00001f)return;
        var facing=GetNode<Node3D>("Facing");
        facing.Rotation=new(0,Mathf.Atan2(direction.X,direction.Z),0);
    }
    public Func<Cell,float>? SurfaceHeight { get; set; }
    private Vector3 Center(Cell cell,RectangularBoard board)
    {var p=board.CellCenter(cell);return new((float)p.X,SurfaceHeight?.Invoke(cell) ?? 0,(float)p.Z);}
    private static void Freeze(Node node)
    {
        if(node is AnimationPlayer player){player.Stop();player.Active=false;}
        if(node is AnimationTree tree)tree.Active=false;
        if(node is CollisionObject3D body){body.CollisionLayer=0;body.CollisionMask=0;}
        node.ProcessMode=ProcessModeEnum.Disabled;
        foreach(Node child in node.GetChildren())Freeze(child);
    }
}
