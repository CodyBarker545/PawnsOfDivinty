using Godot;
using System;
using System.Linq;
using PawnsOfDivinity.Core.Statuses;

public partial class MobaBetaBattlefield
{
    private bool _capturePolish;
    private void VerifyPolishSmoke()
    {
        void Check(bool ok,string why){if(!ok)throw new InvalidOperationException("HUD polish: "+why);}
        ResetMatch();
        foreach(var b in new[]{_moveButton,_attack,_abilitiesButton,_transfer,_endActivation,_confirmAttack,_confirmAbility})
        {Check(b.Disabled,"empty selection disables "+b.Text);b.EmitSignal(Button.SignalName.Pressed);}
        Check(Session.SelectedFixtureId is null&&Session.Activations.ActiveCharacter is null&&!_attackMode&&!_abilitiesOpen&&!_transferMode,"disabled inputs cannot enter modes or spend actions");
        RunCommand(()=>Session.Select("hooded_assassin"));Check(_moveButton.ButtonPressed&&!_attack.ButtonPressed,"default movement mode accent");
        var view=_fixtures.Single(f=>f.CharacterId=="hooded_assassin");var selector=view.GetNode<MeshInstance3D>("Selection");
        Check(selector.Visible,"existing selected ring visible");var start=view.Position;view.Position+=new Vector3(0,1.25f,0);
        Check(Mathf.IsEqualApprox(selector.GlobalPosition.Y,view.GlobalPosition.Y+.065f),"selected ring inherits fixture elevation");view.Position=start;
        var routes=Session.ReachableDestinations();var hover=routes.First().Key;UpdateMovementOverlay(hover);
        Check(_movementTiles.Where(e=>e.Value.Visible).Select(e=>e.Key).ToHashSet().SetEquals(routes.Keys),"subdued visuals retain exact authoritative reachable set");
        Check(_rangeZones?.Visible==true&&_moveZone.SetEquals(routes.Keys.Append(Session.SelectedCharacter!.TacticalPosition!.Value))&&_attackZone.SetEquals(Session.AttackableCells().Except(_moveZone)),"blue and red zones match authoritative movement and attack range");
        Check(_reachableMaterial.AlbedoColor.A<_pathMaterial.AlbedoColor.A&&_hoverPlan?.Cost==routes[hover].Cost,"hover/path stronger than reachable and actual cost unchanged");
        _attack.EmitSignal(Button.SignalName.Pressed);Check(_attack.Disabled&&!_attackMode&&_attackRings.Values.All(r=>!r.Visible),"attack stays greyed out with no enemy in range");
        StageAttackDemonstration();Check(_attack.ButtonPressed&&!_moveButton.ButtonPressed,"attack mode accent");
        Check(_attackRings.Count(e=>e.Value.Visible)==1&&_attackRings["nigel"].Visible,"one actual target ring");
        Check(_attackRings["nigel"].MaterialOverride!=selector.MaterialOverride,"selected and hostile target ring styles differ");
        var targetView=_fixtures.Single(f=>f.CharacterId=="nigel");var targetStart=targetView.Position;targetView.Position+=new Vector3(.2f,1.5f,.1f);
        Check(_attackRings["nigel"].GlobalPosition.IsEqualApprox(targetView.GlobalPosition+new Vector3(0,.075f,0)),"target ring follows movement and fixture elevation");targetView.Position=targetStart;
        Session.Characters["nigel"].SetTacticalPosition(new(29,19));RefreshMatchHud();Check(_attackRings.Values.All(r=>!r.Visible),"newly invalid target loses its ring");
        Session.Characters["nigel"].SetTacticalPosition(new(15,10));RefreshMatchHud();ToggleAttackMode();
        Check(!_attack.ButtonPressed&&_moveButton.ButtonPressed&&_attackRings.Values.All(r=>!r.Visible),"cancellation clears old command/target highlights");
        _abilitiesButton.EmitSignal(Button.SignalName.Pressed);Check(_abilitiesButton.ButtonPressed&&!_moveButton.ButtonPressed,"ability inspection accent");
        Session.SelectedCharacter!.Statuses.ApplyTimedStatus(StatusType.Silence,2);RefreshMatchHud();
        Check(_abilityMode&&_confirmAbility.Disabled,"silence disables ability confirmation");
        _confirmAbility.EmitSignal(Button.SignalName.Pressed);Check(!Session.Activations.MainActionUsed&&Session.Smoke.ActiveAreas.Count==0,"disabled confirmation cannot execute");
        Session.SelectedCharacter.Statuses.RemoveStatus(StatusType.Silence);RefreshMatchHud();Check(_teleportTiles.Values.Any(t=>t.Visible),"production status removal restores targets");
        _moveButton.EmitSignal(Button.SignalName.Pressed);Check(!_abilitiesButton.ButtonPressed&&_moveButton.ButtonPressed,"switching back to movement clears ability accent");
        var moved=Session.MoveTo(Session.ReachableDestinations().First().Key);Session.AcknowledgeVisualMovement(moved.RequestId,moved.FinalPosition!.Value);view.ReconcileToRuntime(Layout.Board);RefreshMatchHud();
        Check(_moveButton.Disabled&&!_moveButton.ButtonPressed&&Session.CanAttack,"movement exhaustion clears accent without consuming Main Action");
        _endActivation.EmitSignal(Button.SignalName.Pressed);RunCommand(()=>Session.Select("nigel"));Check(_moveButton.ButtonPressed,"Red unit movement accent");
        Check(_fixtures.Single(f=>f.CharacterId=="nigel").GetNode<MeshInstance3D>("Selection").Visible,"Red selected ring");
        ResetMatch();StageCastleTransferDemonstration();_transfer.EmitSignal(Button.SignalName.Pressed);
        Check(_transferMode&&_transfer.ButtonPressed&&!_moveButton.ButtonPressed&&!_attack.ButtonPressed,"legal teleport has its own accent");Check(_transfer.Visible,"Teleport joins the unit menu inside a friendly castle");
        _transfer.EmitSignal(Button.SignalName.Pressed);Check(!_transfer.ButtonPressed,"transfer cancellation clears accent");
        ResetMatch();RunCommand(()=>Session.Select("hooded_assassin"));
        // Hidden targets must not leak either HP or a warm indicator, even through stale preview IDs.
        var enemy=Session.Characters["red_hooded_assassin"];enemy.SetTacticalPosition(new(20,10));
        Session.Smoke.Place("polish-hidden",enemy.Id,new(20,10),Session.Round,_=>true);
        ToggleAttackMode();_attackTargetId=enemy.Id;RefreshMatchHud();
        Check(!Session.IsVisibleToPlayer(enemy.Id)&&!_combatHud.HealthVisible(enemy.Id)&&!_attackRings[enemy.Id].Visible,"hidden enemy cannot leak health or target ring");
        ResetMatch();
        if(UsesVisibleSurface)
        {
            var pillars=GetNode("HollowCourt").FindChildren("Pillar*","MeshInstance3D",true,false).OfType<MeshInstance3D>().Select(p=>Layout.Board.WorldToCell(p.GlobalPosition.X,p.GlobalPosition.Z)).ToHashSet();
            Check(Layout.Obstacles.SetEquals(pillars),"only the visible pillars block movement");
            Check(_trees.Count>0&&_trees.All(t=>Layout.Walkable(Layout.Board.WorldToCell(t.Bounds.GetCenter().X,t.Bounds.GetCenter().Z))),"visible trees stand only on tiles units can enter");
            // The dodge tiles are authored grid data. This only catches the map and its art drifting apart.
            Check(Layout.TreeCover.Count==20&&Layout.TreeCover.All(Layout.Walkable)&&_trees.All(t=>Layout.TreeCover.Any(c=>
                new Vector2(CellPosition(c).X-t.Bounds.GetCenter().X,CellPosition(c).Z-t.Bounds.GetCenter().Z).Length()<2)),"every visible tree has a dodge tile at its trunk");
            var home=view.Position;var tree=_trees[0];view.GlobalPosition=CellPosition(Layout.Board.WorldToCell(tree.Bounds.GetCenter().X,tree.Bounds.GetCenter().Z));
            UpdateTrees(10);Check(_trees[0].Opacity==FadedTreeOpacity,"tree fades around a unit");
            view.Position=home;UpdateTrees(10);Check(_trees[0].Opacity==1,"tree returns when the unit leaves");
        }
        GD.Print("HUD POLISH VERIFIED: contextual indicators, chosen-target-only rings, inherited elevation, unchanged routes, active/disabled commands, status gates and hidden enemy privacy.");
    }
    private void CapturePolish()
    {
        string[] names={"move_720","attack_720","abilities_720","move_1080","attack_1080","abilities_1080"};
        string file=$"res://artifacts/moba_polish_{names[_captureStep]}.png";GetViewport().GetTexture().GetImage().SavePng(file);GD.Print("POLISH CAPTURE: "+file);
        switch(++_captureStep)
        {
            case 1:StageAttackDemonstration();break;
            case 2:ToggleAttackMode();_abilitiesButton.EmitSignal(Button.SignalName.Pressed);break;
            case 3:CancelAbilityUi();RefreshMatchHud();GetWindow().ContentScaleSize=Vector2I.Zero;GetWindow().Size=new(1920,1080);break;
            case 4:ToggleAttackMode();_attackTargetId="nigel";RefreshMatchHud();break;
            case 5:ToggleAttackMode();_abilitiesButton.EmitSignal(Button.SignalName.Pressed);break;
            default:GetTree().Quit();break;
        }
    }
}
