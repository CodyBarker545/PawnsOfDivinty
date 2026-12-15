using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using PawnsOfDivinity.Core.Characters;
using PawnsOfDivinity.Core.Characters.Definitions;
using PawnsOfDivinity.Gameplay;
using Cell = PawnsOfDivinity.Core.Abilities.GridPosition;

namespace PawnsOfDivinity.Gameplay.Levels;

/// <summary>
/// Standalone viewer: the Hollow Court characters in their rest pose, with one button per real clip and per effect the match
/// can show for it. Uses the match's own fixtures, weapons and animation controller. No session, no rules.
/// </summary>
public partial class CharacterGallery : Node3D
{
    private const float CellSize = 1.25f, PanelTop = 600, SideMargin = 60, DeathHold = 1.5f, PopupHeight = 2.2f;
    private const int SampleDamage = 7;

    private sealed class Stand
    {
        public required StaticTacticalCharacter View;
        public required AnimationPlayer Player;
        public required Skeleton3D Skeleton;
        public required CharacterDefinition Definition;
        public required VBoxContainer Column;
        public required Label Status;
        public required Node3D Dummy;
        public required MeshInstance3D TargetRing;
        public required GeometryInstance3D[] Body;
        public readonly List<Button> Toggles = new();
        public bool Selected, Hidden;
        /// <summary>Bumped by every new action so delayed callbacks from an older one are ignored.</summary>
        public int Action;
        public Node3D? Cast;
        public Button? CastButton;
        public Vector3 Home;
        public bool CueShown;
    }

    private readonly List<Stand> _stands = new();
    private readonly List<(Label Label, Vector3 Anchor, double Born)> _popups = new();
    private Camera3D _camera = null!;
    private CanvasLayer _hud = null!;
    private readonly ButtonGroup _soloGroup = new() { AllowUnpress = true };
    private Stand? _solo;
    private Vector3 _focus, _homeFocus;
    private float _yaw, _pitch, _size, _homeSize;
    private double _time;

    public override void _Ready()
    {
        _camera = GetNode<Camera3D>("Camera3D");
        GetViewport().Msaa3D = Viewport.Msaa.Msaa2X; // Same as the match's high-quality profile.
        _hud = new CanvasLayer { Name = "Hud" };
        AddChild(_hud);
        var columns = BuildPanel();
        var views = GetNode("CharacterFixtures").GetChildren().OfType<StaticTacticalCharacter>().ToArray();
        foreach (var view in views) BuildStand(view, columns);
        float spacing = views.Length > 1 ? views[1].Position.X - views[0].Position.X : 2.2f;
        _homeFocus = new((views[0].Position.X + views[^1].Position.X) / 2, 1, 0);
        // Put each character above its own button column (1920 x 1080 canvas, scaled by the project's stretch mode).
        _homeSize = 1080 * spacing * views.Length / (1920 - 2 * SideMargin);
        ResetCamera();
        if (OS.GetCmdlineUserArgs().Contains("--verify-gallery-abilities")) VerifyAbilities();
    }

    // ---------------------------------------------------------------- characters

    private void BuildStand(StaticTacticalCharacter view, Container columns)
    {
        var definition = CharacterRegistry.GetCharacter(view.DefinitionId)
            ?? throw new InvalidOperationException($"{view.Name}: unknown character '{view.DefinitionId}'.");
        var model = view.GetNode<Node3D>(view.ModelNodePath);
        var body = model.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>().ToArray();
        view.Bind(new(view.CharacterId, view.DisplayName, view.TeamId, default, view.AuthoredModelPath, view.DefinitionId));
        var attack = BattlefieldSession.FixtureAttack(new Character(view.CharacterId, definition, view.TeamId));
        view.SyncEquipment(attack.Category);

        var (column, status) = BuildColumn(columns, view);
        var stand = new Stand
        {
            Home = view.Position, View = view, Definition = definition, Column = column, Status = status, Body = body,
            Skeleton = model.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().First(),
            Player = model.FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().First(),
            Dummy = BuildDummy(view, attack.MinimumRange * CellSize),
            TargetRing = Ring(view, "RuntimeAttackTarget", .075f)
        };
        _stands.Add(stand);
        stand.Player.AnimationFinished += clip => ClipFinished(stand, clip);

        var controls = Row(column, 2);
        Press(controls, "T-pose", "Stop everything and return to the rig's rest pose.", () => TPose(stand));
        var solo = Press(controls, "Show only", "Hide the other characters. Click again to show everyone.", () => { });
        (solo.ToggleMode, solo.ButtonGroup) = (true, _soloGroup);
        solo.AddThemeColorOverride("font_pressed_color", new(1, .85f, .5f));
        solo.Toggled += on => { if (on) ShowOnly(stand); else if (_solo == stand) ShowOnly(null); };
        if (MobaHotseatSession.MatchAbilityFor(view.DefinitionId) is { } id)
        {
            var ability = AbilityVisuals.Describe(id);
            stand.CastButton = Press(column, "Play " + ability.Name, "Play the match animation and effects.",
                () => PlayAbility(stand, id));
            stand.CastButton.AddThemeColorOverride("font_color", new(1, .85f, .5f));
        }
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        column.AddChild(scroll);
        column = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        scroll.AddChild(column);
        BuildClipButtons(stand, column);
        BuildEffectButtons(stand, column);
        TPose(stand);
    }

    /// <summary>Fresh runtime character, cleared effects, rest pose.</summary>
    private void TPose(Stand stand)
    {
        foreach (var toggle in stand.Toggles) toggle.ButtonPressed = false;
        RestPose(stand);
    }

    private void RestPose(Stand stand)
    {
        stand.Action++;
        if (stand.Cast is { } cast)
        {
            cast.Visible = false;
            cast.QueueFree();
            stand.Cast = null;
            stand.View.Position = stand.Home;
        }
        stand.CueShown = false;
        stand.Dummy.Visible = false;
        var character = new Character(stand.View.CharacterId, stand.Definition, stand.View.TeamId);
        character.SetTacticalPosition(default);
        stand.View.BindRuntime(character); // Also restores facing and clears queued one-shots.
        Refresh(stand);
        stand.Player.Stop();
        stand.Skeleton.ResetBonePoses();
        stand.Status.Text = "Showing: T-pose";
    }

    private static void Refresh(Stand stand) =>
        stand.View.RefreshRuntime(stand.Selected, true, !stand.Hidden, stand.Hidden ? "INVISIBLE" : "");

    private void BuildClipButtons(Stand stand, VBoxContainer column)
    {
        Heading(column, "ANIMATIONS");
        var grid = Row(column, 2);
        bool overridden = stand.Player.HasAnimation("Attack_Basic");
        foreach (var name in stand.Player.GetAnimationList().Where(n => n != "RESET"))
        {
            if (MobaHotseatSession.MatchAbilityFor(stand.Definition.Id) is { } id &&
                name == AbilityVisuals.Describe(id).Clip.ToString()) continue;
            var clip = stand.Player.GetAnimation(name);
            bool loops = clip.LoopMode != Animation.LoopModeEnum.None;
            bool unused = name == "Attack" && overridden;
            Press(grid, name.Capitalize() + (unused ? " (unused)" : loops ? " (loop)" : ""),
                $"Clip \"{name}\", {clip.Length:0.00} s" + (unused ? ". The match plays Attack_Basic for this character instead." : "."),
                () =>
                {
                    RestPose(stand);
                    stand.Player.Play(name);
                    stand.Status.Text = $"Playing: {name}";
                });
        }
    }

    private void ClipFinished(Stand stand, StringName clip)
    {
        if (stand.Cast is not null)
        {
            After(stand, 1.25, () => RestPose(stand));
            return;
        }
        if (clip != "Death") { RestPose(stand); return; }
        // The match holds the final death pose; keep it readable before returning.
        After(stand, DeathHold, () => RestPose(stand));
    }

    private void PlayAbility(Stand stand, string id)
    {
        TPose(stand);
        var (name, clip) = AbilityVisuals.Describe(id);
        var view = stand.View;
        var group = new Node3D { Name = "AbilityPreview" };
        view.AddChild(group);
        group.TopLevel = true;
        group.GlobalPosition = view.GlobalPosition;
        stand.Cast = group;
        stand.Status.Text = $"Playing: {name} + VFX";
        bool wall = id == GraveboundColossus.WailingRampartId;
        bool frost = id == BeothukSpiritGuardian.SpiritFrostId;
        var focus = view.GlobalPosition + Vector3.Back * (wall || frost ? CellSize : 0);
        AbilityVisuals.Play(group, view, id, focus, !wall && !frost);
        After(stand, view.AnimationController.AbilityCueTime(clip), () =>
        {
            stand.CueShown = true;
            if (wall || frost)
            {
                for (int z = 1; z <= (wall ? 1 : 2); z++)
                for (int x = -1; x <= 1; x++)
                    AbilityVisuals.AddTile(group, new(x * CellSize, .06f, z * CellSize), wall);
            }
            else if (id == GentleGuardian.HealingLightId) AbilityVisuals.AddShield(group);
            else if (id == HoodedAssassin.SmokeBombId)
            {
                var cells = from x in Enumerable.Range(-2, 5) from z in Enumerable.Range(-2, 5) select new Vector2(x, z);
                Tiles(group, "SmokeCloud", cells, new(.45f, .55f, .72f, .2f), .055f, .96f).Visible = true;
                view.Position = stand.Home + Vector3.Back * CellSize;
            }
            stand.Status.Text = $"Showing: {name}";
        });
    }

    private async void VerifyAbilities()
    {
        try
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            foreach (var stand in _stands)
            {
                var button = stand.CastButton ?? throw new InvalidOperationException(stand.Definition.Id);
                if (!button.IsVisibleInTree() || !GetViewport().GetVisibleRect().Encloses(button.GetGlobalRect()))
                    throw new InvalidOperationException($"Button outside gallery: {button.Text}");
                button.EmitSignal(Button.SignalName.Pressed);
                var id = MobaHotseatSession.MatchAbilityFor(stand.Definition.Id)!;
                if (stand.View.AnimationController.State != AbilityVisuals.Describe(id).Clip)
                    throw new InvalidOperationException($"Clip failed: {id}");
            }
            await ToSignal(GetTree().CreateTimer(3.1), SceneTreeTimer.SignalName.Timeout);
            if (DisplayServer.GetName() != "headless")
            {
                var frame = GetViewport().GetTexture().GetImage();
                frame.Resize(1152, 648);
                frame.SavePng("res://artifacts/ability_gallery.png");
            }
            foreach (var stand in _stands)
            {
                if (!stand.CueShown || stand.Cast is null) throw new InvalidOperationException($"Missing cue: {stand.Definition.Id}");
                GD.Print($"GALLERY VERIFIED {stand.Definition.Id} · {stand.Status.Text}");
                stand.CastButton!.EmitSignal(Button.SignalName.Pressed);
                TPose(stand);
            }
            await ToSignal(GetTree().CreateTimer(3.1), SceneTreeTimer.SignalName.Timeout);
            if (_stands.Any(s => s.Cast != null || s.CueShown || s.View.Position != s.Home))
                throw new InvalidOperationException("Cancelled preview leaked an effect.");
            GD.Print("GALLERY ABILITIES PASSED");
            GetTree().Quit();
        }
        catch (Exception error) { GD.PushError(error.ToString()); GetTree().Quit(1); }
    }

    // ---------------------------------------------------------------- effects

    private void BuildEffectButtons(Stand stand, VBoxContainer column)
    {
        Heading(column, "EFFECTS");
        var grid = Row(column, 2);
        if (stand.View.DefinitionId == "hooded_assassin") BuildSmokeButtons(stand, grid);

        void Strike(string label, string tip, MobaFeedbackKind kind, bool hit, CharacterAnimationState action, int shield = 0) =>
            Press(grid, label, tip + " Plays this character's match attack on a dummy; the number is a sample.",
                () => AttackDummy(stand, label, new(kind, stand.View.CharacterId, "dummy", "", hit ? SampleDamage : 0, shield, hit), action));
        Strike("Hit text", "Floating damage text.", MobaFeedbackKind.Opening, true, CharacterAnimationState.Attack_Basic);
        Strike("Miss text", "Floating miss text.", MobaFeedbackKind.Opening, false, CharacterAnimationState.Attack_Basic);
        Strike("Counter text", "Floating counter-attack text.", MobaFeedbackKind.Counter, true, CharacterAnimationState.Attack_Counter);
        Strike("Follow-up text", "Floating follow-up text.", MobaFeedbackKind.FollowUp, true, CharacterAnimationState.Attack_FollowUp);
        Strike("Shield text", "Floating shield-absorb text.", MobaFeedbackKind.Shield, true, CharacterAnimationState.Attack_Basic, SampleDamage);

        Press(grid, "Defeated", "Death clip, grey-out, weapons and team ring hidden, DEFEATED text.", () =>
        {
            RestPose(stand);
            stand.View.RuntimeCharacter!.TakeDamage(stand.Definition.BaseStats.MaxHealth);
            Refresh(stand);
            Popup(new(MobaFeedbackKind.Defeat, "", stand.View.CharacterId, ""), stand.View.GlobalPosition);
            stand.Status.Text = "Effect: Defeated";
        });

        Toggle(stand, grid, "Selected ring", "Ring and name shown while the unit is selected.", on =>
        {
            stand.Selected = on;
            Refresh(stand);
        });
        Toggle(stand, grid, "Targeted ring", "Ring shown while an enemy is targeting the unit.", on => stand.TargetRing.Visible = on);
        var outline = new ShaderMaterial
        {
            Shader = GD.Load<Shader>("res://Assets/Levels/CliffsideArenaHollowCourt/Zones/StrategicForest/ForestSilhouette.gdshader"), RenderPriority = 12
        };
        outline.SetShaderParameter("team_tint", stand.View.TeamId == 1 ? new Color(.12f, .76f, 1) : new Color(1, .22f, .29f));
        Toggle(stand, grid, "Forest outline", "Team-coloured outline shown while the unit stands in forest.", on =>
        {
            foreach (var geometry in stand.Body) geometry.MaterialOverlay = on ? outline : null;
        });
    }

    // Colours, heights and tile sizes below mirror MobaBetaBattlefield.Assassin.cs.
    private void BuildSmokeButtons(Stand stand, Container grid)
    {
        var cells = (from x in Enumerable.Range(-2, 5) from z in Enumerable.Range(-2, 5) select new Vector2(x, z)).ToArray();
        var cloud = Tiles(stand.View, "SmokeCloud", cells, new(.45f, .55f, .72f, .2f), .055f, .96f);
        var preview = Tiles(stand.View, "SmokePreview", cells, new(.65f, .4f, .95f, .16f), .06f, .96f);
        var teleport = Tiles(stand.View, "SmokeTeleport", cells.Where(c => c != Vector2.Zero), new(.1f, .85f, 1, .4f), .065f, .65f);
        Toggle(stand, grid, "Smoke tiles", "The 5 x 5 smoke cloud as drawn in the match.", on => cloud.Visible = on);
        Toggle(stand, grid, "Smoke preview", "Targeting view: cloud footprint and teleport tiles.", on => preview.Visible = teleport.Visible = on);
        Toggle(stand, grid, "Smoke vanish", "How the enemy sees the Assassin inside smoke: hidden.", on =>
        {
            stand.Hidden = on;
            Refresh(stand);
        });
    }

    private void AttackDummy(Stand stand, string label, MobaCombatEvent feedback, CharacterAnimationState action)
    {
        RestPose(stand);
        stand.Dummy.Visible = true;
        var target = stand.Dummy.GlobalPosition;
        stand.View.PresentAttack(target, action);
        stand.Status.Text = $"Effect: {label}";
        After(stand, stand.View.AnimationController.ImpactTime(action), () =>
            // The dummy stands nearer the camera, so lift its text by the same amount to clear the attacker's head.
            Popup(feedback, target, PopupHeight + .25f * target.DistanceTo(stand.View.GlobalPosition)));
    }

    private void Popup(MobaCombatEvent feedback, Vector3 anchor, float height = PopupHeight)
    {
        if (_solo is not null && !Mathf.IsEqualApprox(_solo.View.GlobalPosition.X, anchor.X)) return; // From a hidden character.
        // Same wording, colours, size and 1.5 s rise as MobaCombatHud.
        var label = new Label { Text = feedback.FloatingText, HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", 18);
        label.AddThemeColorOverride("font_color", feedback.Kind == MobaFeedbackKind.Defeat ? new Color(1, .25f, .25f)
            : feedback.Kind == MobaFeedbackKind.Shield ? new Color(.3f, .85f, 1) : feedback.Hit == false ? Colors.LightGray : Colors.Gold);
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        label.AddThemeConstantOverride("outline_size", 5);
        _hud.AddChild(label);
        _popups.Add((label, anchor + Vector3.Up * height, _time));
    }

    private void After(Stand stand, double seconds, Action then)
    {
        int action = stand.Action;
        GetTree().CreateTimer(seconds).Timeout += () => { if (IsInstanceValid(this) && stand.Action == action) then(); };
    }

    private static MeshInstance3D Ring(Node3D parent, string name, float height)
    {
        var ring = new MeshInstance3D
        {
            Name = name, Position = new(0, height, 0), Visible = false,
            Mesh = new TorusMesh { InnerRadius = .64f, OuterRadius = .72f, Rings = 24, RingSegments = 8 },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new(1, .35f, .12f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded }
        };
        parent.AddChild(ring);
        return ring;
    }

    /// <summary>A low target marker, so it never hides the character being reviewed.</summary>
    private static Node3D BuildDummy(Node3D view, float distance)
    {
        var dummy = new Node3D { Name = "TargetDummy", Position = new(0, 0, distance), Visible = false };
        view.AddChild(dummy);
        dummy.AddChild(new MeshInstance3D
        {
            Position = new(0, .09f, 0), Mesh = new CylinderMesh { TopRadius = .2f, BottomRadius = .3f, Height = .18f },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new(.62f, .5f, .34f) }
        });
        var ring = Ring(dummy, "Ring", .03f);
        ring.Scale = Vector3.One * .7f;
        ring.Visible = true;
        return dummy;
    }

    private static Node3D Tiles(Node3D view, string name, IEnumerable<Vector2> cells, Color color, float height, float scale)
    {
        var root = new Node3D { Name = name, Visible = false };
        view.AddChild(root);
        var mesh = new BoxMesh { Size = new(CellSize * scale, .008f, CellSize * scale) };
        var material = new StandardMaterial3D
        {
            AlbedoColor = color, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, CullMode = BaseMaterial3D.CullModeEnum.Disabled
        };
        foreach (var cell in cells)
            root.AddChild(new MeshInstance3D { Position = new(cell.X * CellSize, height, cell.Y * CellSize), Mesh = mesh, MaterialOverride = material });
        return root;
    }

    // ---------------------------------------------------------------- interface

    private HBoxContainer BuildPanel()
    {
        var panel = new PanelContainer { Name = "Panel", AnchorRight = 1, AnchorBottom = 1, OffsetTop = PanelTop };
        var box = new StyleBoxFlat { BgColor = new(.06f, .07f, .1f, .93f) };
        panel.AddThemeStyleboxOverride("panel", box);
        _hud.AddChild(panel);
        box.ContentMarginLeft = box.ContentMarginRight = SideMargin;
        panel.Theme = ButtonTheme();
        var columns = new HBoxContainer { Name = "Columns" };
        columns.AddThemeConstantOverride("separation", 0);
        panel.AddChild(columns);
        var help = new Label
        {
            Text = "Drag: orbit    Wheel: zoom    Home: reset view    Esc: quit",
            Position = new(16, 10), MouseFilter = Control.MouseFilterEnum.Ignore
        };
        help.AddThemeFontSizeOverride("font_size", 15);
        help.AddThemeColorOverride("font_outline_color", Colors.Black);
        help.AddThemeConstantOverride("outline_size", 4);
        _hud.AddChild(help);
        return columns;
    }

    private static Theme ButtonTheme()
    {
        var theme = new Theme();
        foreach (var (state, fill, border) in new (string, Color, Color)[]
        {
            ("normal", new(.17f, .2f, .28f), new(.3f, .36f, .48f)), ("hover", new(.24f, .29f, .41f), new(.55f, .65f, .85f)),
            ("disabled", new(.1f, .12f, .16f), new(.16f, .19f, .25f)),
            ("pressed", new(.38f, .29f, .12f), new(.95f, .75f, .35f)), ("hover_pressed", new(.45f, .34f, .15f), new(1, .85f, .5f))
        })
        {
            var style = new StyleBoxFlat { BgColor = fill, BorderColor = border };
            style.SetBorderWidthAll(1);
            style.SetCornerRadiusAll(4);
            theme.SetStylebox(state, "Button", style);
        }
        return theme;
    }

    private (VBoxContainer Column, Label Status) BuildColumn(Container columns, StaticTacticalCharacter view)
    {
        var margin = new MarginContainer { Name = view.Name, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new(1, 0) };
        foreach (var side in new[] { "left", "right", "top", "bottom" }) margin.AddThemeConstantOverride($"margin_{side}", 8);
        columns.AddChild(margin);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 4);
        margin.AddChild(column);
        var name = new Label { Text = view.DisplayName, HorizontalAlignment = HorizontalAlignment.Center };
        name.AddThemeFontSizeOverride("font_size", 18);
        column.AddChild(name);
        var status = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        status.AddThemeFontSizeOverride("font_size", 13);
        status.AddThemeColorOverride("font_color", new(1, .85f, .5f));
        column.AddChild(status);
        return (column, status);
    }

    private static GridContainer Row(Container column, int columns)
    {
        var grid = new GridContainer { Columns = columns };
        grid.AddThemeConstantOverride("h_separation", 4);
        grid.AddThemeConstantOverride("v_separation", 4);
        column.AddChild(grid);
        return grid;
    }

    private static void Heading(Container column, string text)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", 12);
        label.AddThemeColorOverride("font_color", new(.65f, .75f, .95f));
        column.AddChild(label);
    }

    private static Button Press(Container parent, string text, string tip, Action action)
    {
        var button = new Button
        {
            Text = text, TooltipText = tip, FocusMode = Control.FocusModeEnum.None, ClipText = true,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new(0, 30)
        };
        button.AddThemeFontSizeOverride("font_size", 14);
        button.Pressed += action;
        parent.AddChild(button);
        return button;
    }

    private static void Toggle(Stand stand, Container parent, string text, string tip, Action<bool> changed)
    {
        var button = Press(parent, text, tip + " Click again to turn off.", () => { });
        button.ToggleMode = true;
        button.AddThemeColorOverride("font_pressed_color", new(1, .85f, .5f));
        button.Toggled += on => changed(on);
        stand.Toggles.Add(button);
    }

    // ---------------------------------------------------------------- camera

    /// <summary>Shows one character, or everyone when null. Hidden characters' buttons are disabled except "Show only".</summary>
    private void ShowOnly(Stand? solo)
    {
        _solo = solo;
        foreach (var stand in _stands)
        {
            bool shown = solo is null || stand == solo;
            stand.View.Visible = shown;
            foreach (var button in stand.Column.FindChildren("*", "Button", true, false).OfType<Button>())
                button.Disabled = !shown && button.ButtonGroup != _soloGroup;
        }
        foreach (var (label, _, _) in _popups) label.QueueFree();
        _popups.Clear();
        ResetCamera();
    }

    private void ResetCamera()
    {
        (_focus, _yaw, _pitch, _size) = (_homeFocus, 0, Mathf.DegToRad(14), _homeSize);
        if (_solo is not null)
        {
            _focus = _solo.View.GlobalPosition + Vector3.Up * .92f;
            _size = _homeSize * .85f; // Closer, but loose enough to keep the dummy and text in frame.
        }
        UpdateCamera();
    }

    private void UpdateCamera()
    {
        var offset = new Vector3(0, Mathf.Sin(_pitch), Mathf.Cos(_pitch)).Rotated(Vector3.Up, _yaw);
        _camera.Size = _size;
        _camera.Position = _focus + offset * 20;
        _camera.LookAt(_focus);
        // Centre the focus in the strip above the button panel, not in the whole window.
        _camera.VOffset = -_size * (.5f - PanelTop * .5f / 1080);
    }

    public override void _UnhandledInput(InputEvent input)
    {
        switch (input)
        {
            case InputEventMouseMotion motion when motion.ButtonMask != 0:
                _yaw -= motion.Relative.X * .008f;
                _pitch = Mathf.Clamp(_pitch + motion.Relative.Y * .006f, .02f, 1.5f);
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp }: _size = Mathf.Max(1.5f, _size * .9f); break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelDown }: _size = Mathf.Min(16, _size * 1.1f); break;
            case InputEventKey { Pressed: true, Keycode: Key.Home }: ResetCamera(); return;
            case InputEventKey { Pressed: true, Keycode: Key.Escape }: GetTree().Quit(); return;
            default: return;
        }
        UpdateCamera();
    }

    public override void _Process(double delta)
    {
        _time += delta;
        for (int i = _popups.Count - 1; i >= 0; i--)
        {
            var (label, anchor, born) = _popups[i];
            double age = _time - born;
            if (age > 1.5) { label.QueueFree(); _popups.RemoveAt(i); continue; }
            label.Position = _camera.UnprojectPosition(anchor) - new Vector2(label.Size.X / 2, (float)age * 28);
            label.Modulate = new(1, 1, 1, (float)Math.Min(1, (1.5 - age) * 2));
        }
    }
}
