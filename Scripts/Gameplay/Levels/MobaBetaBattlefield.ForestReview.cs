using Godot;
using System;
using System.Linq;
using Cell = PawnsOfDivinity.Core.Abilities.GridPosition;

public partial class MobaBetaBattlefield
{
    // Explicit review-only staging, like the retained combat/capture demonstrations.
    // Never called during ordinary play and never writes a scene or authored fixture.
    public void StageForestReadabilityReview()
    {
        ResetMatch(); // Shader/import stalls before review must not consume the actor's activation clock.
        foreach (var (id, cell) in new[] { ("hooded_assassin",new Cell(8,2)), ("nigel",new Cell(9,2)) })
        {
            Session.Characters[id].SetTacticalPosition(cell);
            _fixtures.Single(f=>f.CharacterId==id).ReconcileToRuntime(Layout.Board);
        }
        Session.Select(null);_attackMode=false;_attackTargetId=null;
        _focus=CellPosition(new(8,2))+Vector3.Up*.5f;_camera.Size=16;_yaw=0;UpdateCamera();RefreshMatchHud();
    }
    public Godot.Collections.Dictionary VerifyForestReadabilityReview()
    {
        void Require(bool ok,string message) { if(!ok)throw new InvalidOperationException(message); }
        var controller=GetNode<ForestUnitReadability>("StrategicForest/UnitReadability");
        var blue=_fixtures.Single(f=>f.CharacterId=="hooded_assassin");var red=_fixtures.Single(f=>f.CharacterId=="nigel");
        controller.RefreshForestReadability();
        Require(controller.IsHighlighted(blue.CharacterId)&&controller.IsHighlighted(red.CharacterId),"Forest occupants lack silhouettes");
        Require(Session.CanSelect(blue.CharacterId),"Review fixture lost activation eligibility before input test");
        _UnhandledInput(new InputEventMouseButton {ButtonIndex=MouseButton.Left,Pressed=true,Position=WorldToScreen(blue.GlobalPosition+Vector3.Up*.85f)});
        _PhysicsProcess(0);controller.RefreshForestReadability();
        Require(Session.SelectedFixtureId==blue.CharacterId,"Foliage blocked real friendly model click");
        ToggleAttackMode();
        SelectAt(WorldToScreen(red.GlobalPosition+Vector3.Up*.85f));controller.RefreshForestReadability();
        Require(_attackTargetId==red.CharacterId&&red.GetNode<MeshInstance3D>("RuntimeAttackTarget").Visible,"Foliage blocked real enemy model targeting");
        Require(_combatHud.HealthVisible(blue.CharacterId)&&_combatHud.HealthVisible(red.CharacterId),"Forest hides selected/target HP presentation");
        red.RefreshRuntime(false,false,false,"INVISIBLE");controller.RefreshForestReadability();
        Require(!controller.IsHighlighted(red.CharacterId),"Highlight revealed observer-hidden enemy");
        Require(red.GetNode<StaticBody3D>("RuntimeSelectionBody").CollisionLayer==0,"Hidden enemy remained pickable");
        Require(red.DrawnTranslucent,"Hidden enemy must be drawn translucent");
        RefreshMatchHud();controller.RefreshForestReadability();
        Require(controller.IsHighlighted(red.CharacterId),"Highlight failed to return after observer visibility restored");
        blue.RuntimeCharacter!.SetTacticalPosition(new Cell(1,4));blue.ReconcileToRuntime(Layout.Board);controller.RefreshForestReadability();
        Require(controller.IsHighlighted(blue.CharacterId),"Visual woodland edge lacks highlight support");
        blue.RuntimeCharacter.SetTacticalPosition(new Cell(1,3));blue.ReconcileToRuntime(Layout.Board);controller.RefreshForestReadability();
        Require(!controller.IsHighlighted(blue.CharacterId),"Open lane retained woodland highlight");
        blue.RuntimeCharacter.SetTacticalPosition(new Cell(8,2));blue.ReconcileToRuntime(Layout.Board);RefreshMatchHud();controller.RefreshForestReadability();
        return new Godot.Collections.Dictionary { ["friendly_model_click"]=true,["enemy_model_targeting"]=true,["selected_target_hp_visible"]=true,["observer_hidden_suppressed"]=true,["hidden_enemy_unpickable"]=true,["restored_visibility"]=true,["visual_edge_highlight"]=true,["open_lane_highlight_cleared"]=true,["highlighted_units"]=controller.HighlightedUnits };
    }
    public void SetForestReviewEmphasis(int mode)
    {
        Session.Select(null);_attackMode=false;_attackTargetId=null;
        if(mode>0)Session.Select("hooded_assassin");
        if(mode==2){_attackMode=true;_attackTargetId="nigel";}
        RefreshMatchHud();GetNode<ForestUnitReadability>("StrategicForest/UnitReadability").RefreshForestReadability();
    }
}
