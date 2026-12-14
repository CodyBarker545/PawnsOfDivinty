using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using Cell = PawnsOfDivinity.Core.Abilities.GridPosition;

/// <summary>Solid blue movement and red attack zones. Presentation only: both sets come from session queries.</summary>
public partial class MobaBetaBattlefield
{
    private static readonly Color MoveFill = new(.1f,.36f,1,.42f), MoveBorder = new(.3f,.68f,1,.95f);
    private static readonly Color AttackFill = new(.95f,.08f,.1f,.42f), AttackBorder = new(1,.25f,.2f,.95f);
    private static readonly Color WarpFill = new(.15f,.85f,.8f,.45f), WarpBorder = new(.55f,1,.95f,.95f);
    // Ability targeting: teal tiles can be clicked, gold is what the cast covers, orange is a spot that will not work.
    private static readonly Color CastFill = new(1,.74f,.15f,.5f), CastBorder = new(1,.9f,.5f,.98f);
    private static readonly Color BlockedFill = new(1,.3f,.05f,.4f), BlockedBorder = new(1,.45f,.2f,.95f);
    // Outlines mark who placed a wall, ice or smoke for as long as the game data keeps it.
    private static readonly Color BlueOwner = new(.25f,.6f,1,1), RedOwner = new(1,.25f,.25f,1);
    private const float ZoneLift = .03f, ZoneBorderWidth = .09f, ZoneTileGap = .02f, TerrainPull = .3f;

    /// <summary>Axis-aligned piece of a tile's visible floor, with world-space corner heights.</summary>
    private readonly record struct FloorPatch(float X0, float X1, float Z0, float Z1, float Y00, float Y10, float Y01, float Y11)
    {
        public Vector3 At(float x, float z)
        {
            float u = (x-X0)/(X1-X0), v = (z-Z0)/(Z1-Z0);
            return new(x, Mathf.Lerp(Mathf.Lerp(Y00,Y10,u), Mathf.Lerp(Y01,Y11,u), v) + ZoneLift, z);
        }
    }

    private readonly Dictionary<Cell,FloorPatch[]> _floorPatches = new();
    private MeshInstance3D? _rangeZones;
    private HashSet<Cell> _moveZone = new(), _attackZone = new(), _warpZone = new(), _shownSpots = new(), _shownCastZone = new();
    private bool _shownCastLegal;
    private string _shownFields = "";

    private void UpdateRangeZones()
    {
        var spots = _abilityMode ? _abilitySpots : new();
        var cast = _abilityMode ? _castZone : new();
        string fields = string.Join('|', Session.ActiveFields.Select(f => f.Id));
        var move = new HashSet<Cell>();
        var attack = new HashSet<Cell>();
        var warp = _transferPlans.Select(p => p.DeploymentCell).ToHashSet();
        if (!_transferMode && !_abilitiesOpen && Session.SelectedCharacter?.TacticalPosition is { } origin)
        {
            if (_attackMode) attack.UnionWith(Session.AttackableCells(_plannedMove?.Destination ?? origin));
            else
            {
                // After a move only the new tile matters; Backspace brings the full range back.
                if (_plannedMove is null)
                {
                    move.UnionWith(_reachable.Keys);
                    if (move.Count > 0) move.Add(origin);
                }
                attack.UnionWith(Session.AttackableCells(_plannedMove?.Destination));
                attack.ExceptWith(move);
            }
        }
        if (move.SetEquals(_moveZone) && attack.SetEquals(_attackZone) && warp.SetEquals(_warpZone)
            && spots.SetEquals(_shownSpots) && cast.SetEquals(_shownCastZone) && _castLegal == _shownCastLegal && fields == _shownFields) return;
        _shownSpots = spots.ToHashSet();
        _shownCastZone = cast.ToHashSet();
        _shownCastLegal = _castLegal;
        _shownFields = fields;
        _moveZone = move;
        _attackZone = attack;
        _warpZone = warp;
        DrawRangeZones();
    }

    private void DrawRangeZones()
    {
        _rangeZones ??= CreateRangeZoneView();
        _rangeZones.Visible = _moveZone.Count + _attackZone.Count + _warpZone.Count + _shownSpots.Count + _shownCastZone.Count > 0
            || _shownFields.Length > 0;
        if (!_rangeZones.Visible) return;
        var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        AddZone(surface, _attackZone, AttackFill, AttackBorder);
        AddZone(surface, _moveZone, MoveFill, MoveBorder);
        AddZone(surface, _warpZone, WarpFill, WarpBorder);
        foreach (var field in Session.ActiveFields)
            AddZone(surface, field.Tiles.ToHashSet(), Colors.Transparent, field.TeamId == 1 ? BlueOwner : RedOwner);
        AddZone(surface, _shownSpots.Except(_shownCastZone).ToHashSet(), WarpFill, WarpBorder);
        AddZone(surface, _shownCastZone, _shownCastLegal ? CastFill : BlockedFill, _shownCastLegal ? CastBorder : BlockedBorder);
        _rangeZones.Mesh = surface.Commit();
    }

    private MeshInstance3D CreateRangeZoneView()
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://Assets/Shaders/RangeZone.gdshader"),
            RenderPriority = -1 }; // Beneath path outlines, hover and target rings.
        var view = new MeshInstance3D { Name = "RangeZones", MaterialOverride = material,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(view);
        return view;
    }

    private void AddZone(SurfaceTool surface, HashSet<Cell> zone, Color fill, Color border)
    {
        float half = (float)Layout.Board.CellSize / 2;
        foreach (var cell in zone)
        {
            var center = CellPosition(cell);
            float x0 = center.X-half, x1 = center.X+half, z0 = center.Z-half, z1 = center.Z+half;
            var patches = PatchesFor(cell);
            surface.SetUV(new(OnTerrain(center) ? TerrainPull : 0, 0)); // Applies to every vertex of this tile.
            if (fill.A > 0) AddFloorRect(surface, patches, x0+ZoneTileGap, x1-ZoneTileGap, z0+ZoneTileGap, z1-ZoneTileGap, fill);
            // Outline only where the zone ends, so the whole area reads as one shape.
            if (!zone.Contains(new(cell.X,cell.Y-1))) AddFloorRect(surface, patches, x0, x1, z0, z0+ZoneBorderWidth, border);
            if (!zone.Contains(new(cell.X,cell.Y+1))) AddFloorRect(surface, patches, x0, x1, z1-ZoneBorderWidth, z1, border);
            if (!zone.Contains(new(cell.X-1,cell.Y))) AddFloorRect(surface, patches, x0, x0+ZoneBorderWidth, z0, z1, border);
            if (!zone.Contains(new(cell.X+1,cell.Y))) AddFloorRect(surface, patches, x1-ZoneBorderWidth, x1, z0, z1, border);
        }
    }

    private bool OnTerrain(Vector3 point) => UsesVisibleSurface
        && (point.Z < _centerFloorBounds.Position.Z || point.Z > _centerFloorBounds.End.Z);

    private static void AddFloorRect(SurfaceTool surface, FloorPatch[] patches, float x0, float x1, float z0, float z1, Color color)
    {
        foreach (var patch in patches)
        {
            float left = Math.Max(x0,patch.X0), right = Math.Min(x1,patch.X1);
            float near = Math.Max(z0,patch.Z0), far = Math.Min(z1,patch.Z1);
            if (right-left < .0001f || far-near < .0001f) continue;
            Vector3 a = patch.At(left,near), b = patch.At(right,near), c = patch.At(right,far), d = patch.At(left,far);
            foreach (var vertex in new[] {a,b,c,a,c,d}) { surface.SetColor(color); surface.AddVertex(vertex); }
        }
    }

    private FloorPatch[] PatchesFor(Cell cell)
    {
        if (_floorPatches.TryGetValue(cell, out var cached)) return cached;
        var center = CellPosition(cell);
        float half = (float)Layout.Board.CellSize / 2;
        FloorPatch[] patches;
        if (UsesVisibleSurface)
        {
            const int n = SurfaceSubdivisions;
            float X(int i) => center.X + Mathf.Lerp(-half,half,(float)i/n);
            float Z(int i) => center.Z + Mathf.Lerp(-half,half,(float)i/n);
            var heights = new float[n+1,n+1];
            for (int z = 0; z <= n; z++)
            for (int x = 0; x <= n; x++)
                heights[x,z] = SampleVisibleSurface(X(x),Z(z),center.Y);
            patches = (from z in Enumerable.Range(0,n) from x in Enumerable.Range(0,n)
                select new FloorPatch(X(x),X(x+1),Z(z),Z(z+1),heights[x,z],heights[x+1,z],heights[x,z+1],heights[x+1,z+1])).ToArray();
        }
        else if (Layout.Terrain[cell] == "stairs")
            patches = GetNode<Node3D>($"Terrain/tile_{cell.X}_{cell.Y}").GetChildren().OfType<MeshInstance3D>().Select(tread =>
            {
                var bounds = tread.GlobalTransform * tread.GetAabb();
                float y = bounds.End.Y;
                return new FloorPatch(center.X-half,center.X+half,bounds.Position.Z,bounds.End.Z,y,y,y,y);
            }).ToArray();
        else
            patches = new[] { new FloorPatch(center.X-half,center.X+half,center.Z-half,center.Z+half,center.Y,center.Y,center.Y,center.Y) };
        return _floorPatches[cell] = patches;
    }
}
