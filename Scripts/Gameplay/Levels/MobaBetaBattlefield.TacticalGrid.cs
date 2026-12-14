using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class MobaBetaBattlefield
{
    private const string TacticalGridAction="toggle_tactical_grid";
    private const float TacticalGridLift=.025f;
    private MeshInstance3D? _batchedTacticalGrid;
    private MeshInstance3D? _surfaceFittedGrid;
    private int _legacyGridMeshCount;
    private int _batchedGridVertexCount;
    private bool _tacticalGridVerificationStarted;
    private Button _gridToggle=null!;

    private void BuildGridToggle()
    {
        _gridToggle=MobaTacticalHud.Command(_hud.TopRight,"");
        _gridToggle.TooltipText="Toggle tactical grid (G).";
        MobaTacticalHud.BindCommand(_gridToggle,ToggleGrid);
        UpdateGridToggleText();
    }

    private void ToggleGrid()
    {
        _grid.Visible=!_grid.Visible;
        UpdateGridToggleText();
    }

    private void UpdateGridToggleText()
    {
        _gridToggle.Text=_grid.Visible?"Hide Grid":"Show Grid";
    }

    private bool TacticalTextInputFocused()
    {
        // HUD controls can belong to the root viewport while the world has its own SubViewport.
        return GetViewport().GuiGetFocusOwner() is LineEdit or TextEdit
            || _hud?.WorldView.GuiGetFocusOwner() is LineEdit or TextEdit;
    }

    private void InitializeTacticalGrid()
    {
        _grid.Visible=TacticalGridInitiallyVisible;
        var authored=_grid.GetChildren().OfType<MeshInstance3D>().ToArray();
        _legacyGridMeshCount=authored.Length;
        if(UsesVisibleSurface)
        {
            BuildSurfaceGrid();
            foreach(var part in authored)part.Visible=false;
            return;
        }
        // The original beta already has one shared line mesh. Retain its established rendering.
        if(authored.Length<=1)return;
        var vertices=new List<Vector3>();var normals=new List<Vector3>();
        Material? material=null;
        foreach(var part in authored)
        {
            var relative=_grid.GlobalTransform.AffineInverse()*part.GlobalTransform;
            var normalBasis=relative.Basis.Inverse().Transposed();
            for(int surface=0;surface<part.Mesh.GetSurfaceCount();surface++)
            {
                if(part.Mesh is ArrayMesh array)
                {if(array.SurfaceGetPrimitiveType(surface)!=Mesh.PrimitiveType.Triangles)return;}
                else if(part.Mesh is not BoxMesh)return;
                var current=part.GetActiveMaterial(surface);
                if(material is null)material=current;
                else if(current!=material)return; // Never silently merge differing authored styles.
                var arrays=part.Mesh.SurfaceGetArrays(surface);
                var points=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                var sourceNormals=arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();
                var indices=arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
                var order=indices.Length>0?indices:Enumerable.Range(0,points.Length).ToArray();
                foreach(int index in order)
                {
                    vertices.Add(relative*points[index]+Vector3.Up*TacticalGridLift);
                    normals.Add(sourceNormals.Length>index?(normalBasis*sourceNormals[index]).Normalized():Vector3.Up);
                }
            }
        }
        var packed=new Godot.Collections.Array();packed.Resize((int)Mesh.ArrayType.Max);
        packed[(int)Mesh.ArrayType.Vertex]=vertices.ToArray();packed[(int)Mesh.ArrayType.Normal]=normals.ToArray();
        var mesh=new ArrayMesh();mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,packed);
        _batchedTacticalGrid=new MeshInstance3D {Name="TacticalGridLines",Mesh=mesh,MaterialOverride=material,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        _grid.AddChild(_batchedTacticalGrid);_batchedGridVertexCount=vertices.Count;
        foreach(var part in authored)part.Visible=false;
    }

    private void BuildSurfaceGrid()
    {
        var surface=new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Lines);
        float half=(float)Layout.Board.CellSize/2;
        foreach(var cell in Layout.Board.Cells.Where(Layout.Walkable))
        {
            var center=CellPosition(cell);
            var a=center+new Vector3(-half,0,-half);
            var b=center+new Vector3(half,0,-half);
            var c=center+new Vector3(half,0,half);
            var d=center+new Vector3(-half,0,half);
            AddSurfaceGridEdge(surface,a,b,center.Y);
            AddSurfaceGridEdge(surface,a,d,center.Y);
            if(!Layout.Walkable(new(cell.X+1,cell.Y)))AddSurfaceGridEdge(surface,b,c,center.Y);
            if(!Layout.Walkable(new(cell.X,cell.Y+1)))AddSurfaceGridEdge(surface,d,c,center.Y);
        }
        var material=new StandardMaterial3D { AlbedoColor=new(.13f,.15f,.18f,.75f),
            ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,Transparency=BaseMaterial3D.TransparencyEnum.Alpha };
        _surfaceFittedGrid=new MeshInstance3D {Name="TacticalGridLines",Mesh=surface.Commit(),MaterialOverride=material,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        _grid.AddChild(_surfaceFittedGrid);
    }
}
