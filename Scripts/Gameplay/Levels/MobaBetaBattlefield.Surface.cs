using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using Cell = PawnsOfDivinity.Core.Abilities.GridPosition;

public partial class MobaBetaBattlefield
{
    [Export] public NodePath UpperTerrainSurface { get; set; } = new();
    [Export] public NodePath LowerTerrainSurface { get; set; } = new();
    [Export] public NodePath CentralTerrainSurface { get; set; } = new();

    private readonly Dictionary<Cell,float> _visibleHeights = new();
    private float[] _pickingHeights = Array.Empty<float>();
    private GodotObject? _upperTerrainData, _lowerTerrainData;
    private Aabb _centerFloorBounds;
    private bool UsesVisibleSurface => _upperTerrainData is not null;
    private const int SurfaceSubdivisions = 5; // matches the 0.25 m Terrain3D spacing on 1.25 m cells

    private void InitializeVisibleSurface()
    {
        if (!UpperTerrainSurface.IsEmpty)
        {
            _upperTerrainData = GetNode<Node3D>(UpperTerrainSurface).Call("get_data").AsGodotObject();
            _lowerTerrainData = GetNode<Node3D>(LowerTerrainSurface).Call("get_data").AsGodotObject();
            var floor = GetNode<MeshInstance3D>(CentralTerrainSurface);
            _centerFloorBounds = floor.GlobalTransform * floor.GetAabb();
            foreach (var cell in Layout.Board.Cells)
            {
                var point = Layout.Board.CellCenter(cell);
                _visibleHeights.Add(cell, SampleVisibleSurface((float)point.X, (float)point.Z, Layout.SurfaceHeight(cell)));
            }
        }
        _pickingHeights = UsesVisibleSurface
            ? _visibleHeights.Values.Distinct().ToArray()
            : Layout.PickingLevels.Select(level => level * PawnsOfDivinity.Gameplay.Levels.MobaBetaLayout.ElevationStep).ToArray();
    }

    private float VisibleCellHeight(Cell cell) =>
        UsesVisibleSurface ? _visibleHeights[cell] : Layout.SurfaceHeight(cell);

    private float SampleVisibleSurface(float x, float z, float fallback)
    {
        if (z >= _centerFloorBounds.Position.Z && z <= _centerFloorBounds.End.Z)
            return _centerFloorBounds.End.Y;
        var terrainData = z < _centerFloorBounds.Position.Z ? _upperTerrainData : _lowerTerrainData;
        float height = terrainData!.Call("get_height", new Vector3(x, 0, z)).AsSingle();
        return float.IsFinite(height) ? height : fallback;
    }

    private void AddSurfaceGridEdge(SurfaceTool surface, Vector3 start, Vector3 end, float fallback)
    {
        for (int step = 0; step < SurfaceSubdivisions; step++)
        {
            Vector3 a = start.Lerp(end, (float)step / SurfaceSubdivisions);
            Vector3 b = start.Lerp(end, (float)(step + 1) / SurfaceSubdivisions);
            surface.AddVertex(a with { Y = SampleVisibleSurface(a.X, a.Z, fallback) + TacticalGridLift });
            surface.AddVertex(b with { Y = SampleVisibleSurface(b.X, b.Z, fallback) + TacticalGridLift });
        }
    }

    private Mesh CreateSurfaceOverlay(Cell cell, bool filled)
    {
        var surface = new SurfaceTool();
        surface.Begin(filled ? Mesh.PrimitiveType.Triangles : Mesh.PrimitiveType.Lines);
        var center = CellPosition(cell);
        float half = (float)Layout.Board.CellSize * (filled ? .5f : .43f);
        var corners = new Vector3[SurfaceSubdivisions + 1, SurfaceSubdivisions + 1];
        for (int z = 0; z <= SurfaceSubdivisions; z++)
        for (int x = 0; x <= SurfaceSubdivisions; x++)
        {
            float dx = Mathf.Lerp(-half, half, (float)x / SurfaceSubdivisions);
            float dz = Mathf.Lerp(-half, half, (float)z / SurfaceSubdivisions);
            corners[x,z] = new(dx, SampleVisibleSurface(center.X + dx, center.Z + dz, center.Y) - center.Y, dz);
        }
        for (int z = 0; z < SurfaceSubdivisions; z++)
        for (int x = 0; x < SurfaceSubdivisions; x++)
        {
            var a = corners[x,z]; var b = corners[x+1,z];
            var c = corners[x+1,z+1]; var d = corners[x,z+1];
            if (filled)
            {
                surface.AddVertex(a); surface.AddVertex(b); surface.AddVertex(c);
                surface.AddVertex(a); surface.AddVertex(c); surface.AddVertex(d);
            }
            else
            {
                if (z == 0) { surface.AddVertex(a); surface.AddVertex(b); }
                if (x == 0) { surface.AddVertex(a); surface.AddVertex(d); }
                if (z == SurfaceSubdivisions - 1) { surface.AddVertex(d); surface.AddVertex(c); }
                if (x == SurfaceSubdivisions - 1) { surface.AddVertex(b); surface.AddVertex(c); }
            }
        }
        return surface.Commit();
    }
}
