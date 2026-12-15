using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

/// <summary>Forest presentation only. The match's observer visibility remains authoritative.</summary>
public partial class ForestUnitReadability : Node3D
{
    private MobaBetaBattlefield? _arena;
    private readonly Dictionary<StaticTacticalCharacter, List<(GeometryInstance3D Geometry, Material? Previous)>> _geometry = new();
    private readonly Dictionary<StaticTacticalCharacter, ShaderMaterial> _materials = new();
    private readonly HashSet<StaticTacticalCharacter> _active = new();
    private readonly HashSet<Vector2I> _visualForestCells = new();
    public int HighlightedUnits => _active.Count;
    public override void _Ready()
    {
        if (Engine.IsEditorHint()) { SetProcess(false); return; }
        ProcessPriority = 100;
        ProcessMode = ProcessModeEnum.Always;
        for (Node? n = GetParent(); n is not null; n = n.GetParent())
            if (n is MobaBetaBattlefield arena) { _arena = arena; break; }
        if (_arena is null) { SetProcess(false); return; }
        using (var footprint = JsonDocument.Parse(FileAccess.GetFileAsString("res://Assets/Levels/CliffsideArenaHollowCourt/Zones/StrategicForest/ForestFootprint.json")))
            foreach (var cell in footprint.RootElement.GetProperty("visual_cells").EnumerateArray())
                _visualForestCells.Add(new Vector2I(cell.GetProperty("x").GetInt32(), cell.GetProperty("y").GetInt32()));
        var shader = GD.Load<Shader>("res://Assets/Levels/CliffsideArenaHollowCourt/Zones/StrategicForest/ForestSilhouette.gdshader");
        foreach (var actor in _arena.GetNode("CharacterFixtures").GetChildren().OfType<StaticTacticalCharacter>())
        {
            var parts = new List<(GeometryInstance3D, Material?)>();
            Collect(actor.GetNode<Node3D>(actor.ModelNodePath), parts);
            _geometry.Add(actor, parts);
            var material = new ShaderMaterial { Shader = shader, RenderPriority = 12 };
            material.SetShaderParameter("team_tint", actor.TeamId == 1 ? new Color(.12f,.76f,1) : new Color(1,.22f,.29f));
            _materials.Add(actor, material);
        }
    }
    private static void Collect(Node node, List<(GeometryInstance3D, Material?)> parts)
    {
        if (node is GeometryInstance3D geometry) parts.Add((geometry, geometry.MaterialOverlay));
        foreach (var child in node.GetChildren()) Collect(child, parts);
    }
    public override void _Process(double delta) => RefreshForestReadability();
    public void RefreshForestReadability()
    {
        if (_arena?.Session is null || _arena.Layout is null) return;
        foreach (var (actor, parts) in _geometry)
        {
            bool visible = GodotObject.IsInstanceValid(actor) && actor.IsInsideTree() && !actor.IsQueuedForDeletion()
                && actor.RuntimeCharacter is { IsDefeated: false } && actor.VisibleToObserver
                && actor.GetNodeOrNull<Node3D>(actor.ModelNodePath)?.Visible == true;
            bool forest = false;
            if (visible)
            {
                // Follow the rendered position during movement, not the already committed destination.
                var cell = _arena.Layout.Board.WorldToCell(actor.GlobalPosition.X, actor.GlobalPosition.Z);
                forest = _visualForestCells.Contains(new Vector2I(cell.X, cell.Y))
                    || (cell.Y <= 7 && _arena.Layout.Terrain.TryGetValue(cell, out var tag) && tag is "tree" or "bush");
            }
            bool selected = visible && actor.GetNode<MeshInstance3D>("Selection").Visible;
            bool targeted = visible && actor.GetNodeOrNull<MeshInstance3D>("RuntimeAttackTarget") is { Visible: true };
            if (forest)
            {
                _materials[actor].SetShaderParameter("emphasis", selected ? 1.0f : targeted ? .85f : 0.0f);
                if (_active.Add(actor)) foreach (var (geometry, _) in parts)
                    if (GodotObject.IsInstanceValid(geometry)) geometry.MaterialOverlay = _materials[actor];
            }
            else if (_active.Remove(actor)) foreach (var (geometry, previous) in parts)
                if (GodotObject.IsInstanceValid(geometry)) geometry.MaterialOverlay = previous;
        }
    }
    public bool IsHighlighted(string id) => _active.Any(a => a.CharacterId == id);
    public override void _ExitTree()
    {
        foreach (var actor in _active)
            foreach (var (geometry, previous) in _geometry[actor])
                if (GodotObject.IsInstanceValid(geometry)) geometry.MaterialOverlay = previous;
        _active.Clear();
    }
}
