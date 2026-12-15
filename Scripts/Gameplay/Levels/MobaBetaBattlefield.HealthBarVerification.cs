using Godot;
using System;
using System.Linq;

public partial class MobaBetaBattlefield
{
    private void VerifyHealthBarSmoke()
    {
        void Only(params string[] ids)
        {
            foreach(var fixture in _fixtures)
                if(_combatHud.HealthVisible(fixture.CharacterId)!=ids.Contains(fixture.CharacterId))
                    throw new InvalidOperationException("Health-bar visibility mismatch: "+fixture.CharacterId+"; expected only "+string.Join(",",ids));
        }
        _inspectUnit=null;ResetMatch();Only();
        RunCommand(()=>Session.Select("hooded_assassin"));Only("hooded_assassin");
        RunCommand(()=>Session.Select("gentle_guardian"));Only("gentle_guardian");
        RunCommand(()=>Session.Select(null));Only();
        _inspectUnit="nigel";RefreshMatchHud();Only("nigel"); // Hovering inspects a unit with nothing selected.
        RunCommand(()=>Session.Select("hooded_assassin"));Only("hooded_assassin","nigel");
        RunCommand(()=>Session.Select(null));_inspectUnit=null;RefreshMatchHud();Only();
        StageAttackDemonstration();Only("hooded_assassin","nigel");
        Session.Characters["red_gentle_guardian"].SetTacticalPosition(new(14,11));
        _fixtures.Single(f=>f.CharacterId=="red_gentle_guardian").ReconcileToRuntime(Layout.Board);
        _attackTargetId="red_gentle_guardian";RefreshMatchHud();Only("hooded_assassin","red_gentle_guardian");
        _attackTargetId="gentle_guardian";RefreshMatchHud();Only("hooded_assassin"); // Friendly basic attacks remain illegal.
        ToggleAttackMode();Only("hooded_assassin");
        UpdateMovementOverlay(new(15,10));Session.Characters["gravebound_colossus"].TakeDamage(1);RefreshMatchHud();Only("hooded_assassin");
        ToggleAttackMode();
        _attackTargetId="nigel";RefreshMatchHud();Only("hooded_assassin","nigel");
        var targetView=_fixtures.Single(f=>f.CharacterId=="nigel");var parent=targetView.GetParent();
        parent.RemoveChild(targetView);RefreshMatchHud();Only("hooded_assassin");parent.AddChild(targetView);RefreshMatchHud();Only("hooded_assassin","nigel");
        var selectedView=_fixtures.Single(f=>f.CharacterId=="hooded_assassin");parent.RemoveChild(selectedView);RefreshMatchHud();Only();parent.AddChild(selectedView);RefreshMatchHud();Only("hooded_assassin","nigel");
        ToggleAttackMode();RefreshMatchHud();Only("hooded_assassin");
        ToggleAttackMode();_attackTargetId="nigel";RefreshMatchHud();Only("hooded_assassin","nigel");
        _confirmAttack.EmitSignal(Button.SignalName.Pressed);Only(); // Completion clears selection/target; floating damage must not reopen bars.
        ResetMatch();StageAttackDemonstration();
        var teamIndicator=targetView.GetNode<MeshInstance3D>("TeamIndicator");
        if(!teamIndicator.Visible)throw new InvalidOperationException("Living target is missing its team indicator.");
        var target=Session.Characters["nigel"];target.TakeDamage(target.CurrentHealth);RefreshMatchHud();Only("hooded_assassin");
        if(teamIndicator.Visible)throw new InvalidOperationException("Defeated target still shows its team indicator.");
        var selected=Session.Characters["hooded_assassin"];selected.TakeDamage(selected.CurrentHealth);RefreshMatchHud();Only();
        ResetMatch();Only();
        if(!teamIndicator.Visible)throw new InvalidOperationException("Reset did not restore the target's team indicator.");
        GD.Print("HEALTH BAR VISIBILITY VERIFIED: selected/validated target only, switching, cancellation/completion, death, removed views, hover inspection, damage exclusions and reset.");
    }
}
