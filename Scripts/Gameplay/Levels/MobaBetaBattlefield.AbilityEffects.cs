using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using PawnsOfDivinity.Core.Characters.Definitions;
using PawnsOfDivinity.Gameplay.Levels;
using Cell = PawnsOfDivinity.Core.Abilities.GridPosition;

public partial class MobaBetaBattlefield
{
    /// <summary>Plays every match ability through the real button, tile clicks, R, Backspace and Enter, with and without a staged move.</summary>
    private void VerifyMatchAbilities()
    {
        void Press(Key code)=>_UnhandledInput(new InputEventKey {PhysicalKeycode=code,Pressed=true});
        foreach(var (definition,state) in new[]
        {
            ("hooded_assassin",CharacterAnimationState.Ability_SmokeBomb),
            ("gentle_guardian",CharacterAnimationState.Ability_Healing),
            ("gravebound_colossus",CharacterAnimationState.Ability_SpectralWall),
            ("beothuk_spirit_guardian",CharacterAnimationState.Ability_IceField),
            ("nigel",CharacterAnimationState.Ability_Taunt)
        })
        foreach(bool staged in new[]{false,true})
        {
            ResetMatch();
            var actor=Session.Characters.Values.FirstOrDefault(c=>c.TeamId==1&&c.Definition?.Id==definition);
            if(actor is null)continue; // The older arena fields a different roster.
            void Check(bool ok,string why){if(!ok)throw new InvalidOperationException($"{definition} (moved first: {staged}) {why}: {_abilityPreview.Text} / {_message.Text}");}
            actor.SetTacticalPosition(new(14,11));
            var view=FindPawn(actor.Id)!;
            view.ReconcileToRuntime(Layout.Board);
            _focus=CellPosition(new(14,11));_camera.Size=20;UpdateCamera();
            RunCommand(()=>Session.Select(actor.Id));
            Cell stand=new(14,11);
            if(staged)
            {
                stand=new(14,12);
                PlanMove(stand);AdvanceMovementViews(20);RefreshMatchHud();
                Check(_plannedMove?.Destination==stand,"stages a move");
            }
            void ClickAim()
            {
                if(AimsAtTile)
                {
                    var tile=Session.PreviewFromPlan(_plannedMove,Session.LegalAbilityDestinations)
                        .First(c=>IsBattlefieldPoint(WorldToScreen(CellPosition(c))));
                    SelectAt(WorldToScreen(CellPosition(tile)));
                    Check(_abilityDestination==tile,$"click locks {tile}");
                }
                else if(AimsAtUnit)
                {
                    SelectAt(WorldToScreen(CellPosition(stand)));
                    Check(_abilityTarget==actor.Id,"click locks the ally");
                }
                UpdateMovementOverlay(null);
                Check(!_confirmAbility.Disabled&&Session.ActiveFields.Any()==false,"click previews without casting");
                Check(definition=="hooded_assassin"||_shownCastZone.Count>0&&_shownCastLegal,"shows the affected tiles");
            }
            _abilitiesButton.EmitSignal(Button.SignalName.Pressed);
            Check(_abilityMode&&_abilityPanel.Visible,"opens targeting in one click");
            Check(definition=="nigel"?_shownCastZone.Count>0&&!_confirmAbility.Disabled
                :_confirmAbility.Disabled&&(definition=="hooded_assassin"?_teleportTiles.Values.Any(t=>t.Visible):_shownSpots.Count>0),"highlights legal choices at once");
            if(definition=="gentle_guardian")Check(_attackRings[actor.Id].Visible,"rings legal allies");
            if(definition!="nigel")
            {
                Press(Key.Enter);
                Check(Session.LastCast is null,"Enter does nothing before a choice");
                ClickAim();
                if(definition=="gravebound_colossus")
                {
                    var before=_shownCastZone.ToHashSet();
                    Press(Key.R);UpdateMovementOverlay(null);
                    Check(Session.VerticalWall&&!_shownCastZone.SetEquals(before),"R turns the wall");
                    Press(Key.R);UpdateMovementOverlay(null);
                    Check(!Session.VerticalWall&&_shownCastZone.SetEquals(before),"R turns it back");
                }
                Press(Key.Backspace);
                Check(_abilityMode&&!AimLocked&&_confirmAbility.Disabled,"first Backspace clears the choice only");
            }
            Press(Key.Backspace);
            Check(!_abilitiesOpen&&!_abilityMode&&_shownSpots.Count+_shownCastZone.Count==0&&Session.SelectedFixtureId==actor.Id,"next Backspace leaves targeting");
            Check((_plannedMove is not null)==staged&&Session.Activations.ActiveCharacter is null&&actor.Cooldowns.Cooldowns.Count==0
                &&!actor.HasActedThisRound,"backing out spends nothing");
            if(staged)
            {
                Press(Key.Backspace);
                Check(_plannedMove is null&&actor.TacticalPosition==new Cell(14,11),"third Backspace undoes the move");
                PlanMove(stand);AdvanceMovementViews(20);RefreshMatchHud();
            }
            _abilitiesButton.EmitSignal(Button.SignalName.Pressed);
            ClickAim();
            if(staged)Press(Key.Enter);else _confirmAbility.EmitSignal(Button.SignalName.Pressed);
            Check(Session.LastCast?.Caster==actor.Id&&GodotObject.IsInstanceValid(_burst)&&actor.HasActedThisRound&&Session.CurrentPlayer==2
                &&!_abilitiesOpen,$"casts with {(staged?"Enter":"the button")}");
            if(definition!="hooded_assassin")Check(actor.TacticalPosition==stand,"casts from the staged tile");
            if(definition=="gentle_guardian")Check(_wards[actor.Id].Visible,"shows the shield");
            if(definition is "gravebound_colossus" or "beothuk_spirit_guardian")
                Check(_fieldVisuals.Count==1&&_shownFields.Length>0,"leaves an owner-marked field");
            if(SceneFilePath.EndsWith("CliffsideArenaHollowCourt.tscn"))Check(view.AnimationController.State==state,$"plays {state}");
            GD.Print($"ABILITY VERIFIED {definition}{(staged?" after a move":"")} · {view.AnimationController.State} · {_message.Text}");
        }
        ResetMatch();
        Check2(Session.ActiveFields.Any()==false&&_fieldVisuals.Count==0&&_shownFields.Length==0);
        ResetCamera();
        static void Check2(bool ok){if(!ok)throw new InvalidOperationException("Reset must remove every placed field and its outline.");}
    }

    private AbilityPresentation? _shownCast;
    private Node3D? _burst;
    private readonly Dictionary<string,Node3D> _fieldVisuals = new();
    private readonly Dictionary<string,Node3D> _wards = new();

    private void RefreshAbilityEffects()
    {
        var current = new HashSet<string>();
        foreach(var wall in Session.Walls.ActiveAreas)
            ShowField(wall.Id,wall.Tiles,true,wall.Tiles[0].X==wall.Tiles[1].X);
        foreach(var ice in Session.Ice.ActiveAreas)ShowField(ice.Id,ice.Tiles,false,false);
        foreach(var key in _fieldVisuals.Keys.Where(k=>!current.Contains(k)).ToArray())
        {
            _fieldVisuals[key].QueueFree();
            _fieldVisuals.Remove(key);
        }
        foreach(var view in _fixtures)
        {
            if(!GodotObject.IsInstanceValid(view))continue;
            var unit=Session.Characters[view.CharacterId];
            if(!_wards.TryGetValue(unit.Id,out var ward))
            {
                if(unit.ShieldHP<=0)continue;
                ward=new Node3D();
                view.AddChild(ward);
                _wards.Add(unit.Id,ward);
                AbilityVisuals.AddShield(ward);
            }
            ward.Visible=view.VisibleToObserver&&unit.ShieldHP>0&&!unit.IsDefeated;
        }
        if(ReferenceEquals(_shownCast,Session.LastCast))return;
        _shownCast=Session.LastCast;
        if(_shownCast is null)
        {
            foreach(var child in GetChildren().OfType<Node3D>().Where(n=>n.IsInGroup("AbilityBurst")))child.QueueFree();
        }
        if(_shownCast is not { } cast || FindPawn(cast.Caster) is not { } caster)return;
        _burst=AbilityVisuals.Play(this,caster,cast.Id,CellPosition(cast.Focus),cast.Recipient==cast.Caster);
        _burst.AddToGroup("AbilityBurst");

        void ShowField(string id,IReadOnlyList<Cell> tiles,bool wall,bool vertical)
        {
            current.Add(id);
            if(_fieldVisuals.ContainsKey(id))return;
            var group=new Node3D();
            AddChild(group);
            _fieldVisuals.Add(id,group);
            foreach(var cell in tiles)
            {
                AbilityVisuals.AddTile(group,CellPosition(cell,.06f),wall,vertical);
            }
        }
    }
}
