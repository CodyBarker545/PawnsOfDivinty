using Godot;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Trees are passable, like brush: they turn see-through around a unit. Presentation only; no concealment rule.
/// </summary>
public partial class MobaBetaBattlefield
{
    private readonly List<(MeshInstance3D View, ShaderMaterial?[] Faded, Aabb Bounds, float Opacity)> _trees = new();
    private const float FadedTreeOpacity = .25f;

    private void InitializeTrees()
    {
        if (GetNodeOrNull("UpperForestLane/EvasionGroves") is not { } groves) return;
        var fade = GD.Load<Shader>("res://Assets/Levels/CliffsideArenaHollowCourt/Zones/UpperForestLane/WoodlandFoliageFade.gdshader");
        foreach (var tree in groves.FindChildren("*Tree_*","MeshInstance3D",true,false).OfType<MeshInstance3D>().Where(t => t.IsVisibleInTree()))
        {
            var bounds = tree.GlobalTransform * tree.GetAabb();
            // Own translucent copies: the woodland materials are shared by thousands of plants.
            var faded = Enumerable.Range(0, tree.Mesh.GetSurfaceCount()).Select(i =>
            {
                if (tree.GetActiveMaterial(i) is not ShaderMaterial shared) return null;
                var copy = (ShaderMaterial)shared.Duplicate();
                copy.Shader = fade;
                return copy;
            }).ToArray();
            _trees.Add((tree, faded, bounds, 1));
        }
    }

    /// <summary>Fades a tree while a visible living unit stands in it or behind it from the camera.</summary>
    private void UpdateTrees(double delta)
    {
        if (_trees.Count == 0) return;
        var towardCamera = _camera.GlobalBasis.Z;
        var units = _fixtures.Where(f => GodotObject.IsInstanceValid(f) && f.IsInsideTree() && f.VisibleToObserver
            && f.RuntimeCharacter is { IsDefeated: false }).Select(f => f.GlobalPosition).ToArray();
        for (int i = 0; i < _trees.Count; i++)
        {
            var (view, faded, bounds, opacity) = _trees[i];
            bool covering = units.Any(unit => new[] { .3f, 1.3f }.Any(height =>
            {
                var from = unit+Vector3.Up*height;
                return bounds.HasPoint(from) || bounds.IntersectsSegment(from, from+towardCamera*12);
            }));
            float next = Mathf.MoveToward(opacity, covering ? FadedTreeOpacity : 1, (float)delta*4);
            if (next == opacity) continue;
            for (int surface = 0; surface < faded.Length; surface++)
            {
                faded[surface]?.SetShaderParameter("opacity", next);
                view.SetSurfaceOverrideMaterial(surface, next < 1 ? faded[surface] : null);
            }
            _trees[i] = (view, faded, bounds, next);
        }
    }
}
