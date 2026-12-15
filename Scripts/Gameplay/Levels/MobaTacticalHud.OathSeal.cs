using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using PawnsOfDivinity.Gameplay.Levels;

public partial class MobaTacticalHud
{
    private Control? _floating, _floatingBody, _forecast;
    private Button[] _floatingCommands=Array.Empty<Button>();
    private TextureRect _floatingArt=null!;
    private Texture2D _threeSlots=null!, _fourSlots=null!; // Same frame with three or four button slots.
    private Label? _commandHint;
    private Label[] _inventorySlots=null!;
    private const float ForecastPlateHeight=50;
    private ForecastRow[] _forecastRows=null!;
    private ForecastSide _attackerSide=null!, _defenderSide=null!;
    private PortraitView _attackerPortrait=null!, _defenderPortrait=null!;

    private void BuildUnitDeck(HBoxContainer regions)
    {
        var unit=new Control { Name="SelectedPawn", CustomMinimumSize=new(510,188), SizeFlagsHorizontal=Control.SizeFlags.ShrinkBegin };
        regions.AddChild(unit);
        _selectedPortrait=new PortraitView(unit,new(.036f,.11f,.25f,.71f),_portraitScenes);
        Artwork(unit,"unit-panel");
        _emptyPortrait=Caption(unit,"?",new(.038f,.12f,.25f,.68f),32);
        NameText=Caption(unit,"No unit selected",new(.315f,.14f,.64f,.17f),21,HorizontalAlignment.Left);
        _identity=Caption(unit,"",new(.315f,.30f,.25f,.20f),12,HorizontalAlignment.Left);
        HealthText=Caption(unit,"-",new(.57f,.32f,.38f,.12f),14,HorizontalAlignment.Left);
        _health=new ProgressBar {MinValue=0,MaxValue=1,ShowPercentage=false,MouseFilter=Control.MouseFilterEnum.Ignore};
        _health.AddThemeStyleboxOverride("fill",new StyleBoxFlat {BgColor=new(.24f,.73f,.67f)});
        Place(unit,_health,new(.57f,.45f,.38f,.045f));
        StatsText=Caption(unit,"",new(.315f,.52f,.65f,.36f),15,HorizontalAlignment.Left);
        EffectsText=Caption(unit,"",new(.05f,.83f,.22f,.11f),11);
        EffectsText.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
        EffectsText.MouseFilter=Control.MouseFilterEnum.Pass;

        var inventory=new Control {Name="InventoryTray",CustomMinimumSize=new(296,94),
            SizeFlagsVertical=Control.SizeFlags.ShrinkCenter};
        regions.AddChild(inventory);
        Artwork(inventory,"inventory");
        InventoryText=Caption(inventory,"Inventory",new(.21f,.025f,.58f,.16f),13);
        _inventorySlots=new Label[4];
        for(int i=0;i<_inventorySlots.Length;i++)
        {
            var slot=Caption(inventory,"",new(.069f+i*.229f,.30f,.173f,.55f),11);
            slot.AutowrapMode=TextServer.AutowrapMode.WordSmart;
            slot.MouseFilter=Control.MouseFilterEnum.Pass;
            _inventorySlots[i]=slot;
        }

        var detail=Region("ACTION DETAILS",regions,270,out var contents);
        detail.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        ContextHost=new Control {SizeFlagsVertical=Control.SizeFlags.ExpandFill,CustomMinimumSize=new(0,98)};
        contents.AddChild(ContextHost);
        Details=new VBoxContainer();
        ContextHost.AddChild(Details);
        Details.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        Context=Text(Details,"Select a pawn to see where it can move.",MobaHudStyle.Caption);
        Context.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        Commands=new GridContainer {Columns=3,SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
        contents.AddChild(Commands);
    }

    private void RefreshInventory(MobaHotseatSession session)
    {
        var actor=session.SelectedCharacter;
        var weapon=actor is not null?session.EquippedAttackName(actor.Id):null;
        var scroll=actor?.EquippedScroll?.DisplayName;
        string?[] items={weapon,scroll,null,null};
        for(int i=0;i<items.Length;i++)
        {
            _inventorySlots[i].Text=items[i]??"—";
            _inventorySlots[i].TooltipText=items[i]??"Empty";
        }
    }

    public void CreateFloatingCommands(params Button[] commands)
    {
        _floating=new Control {Name="PawnCommands",Visible=false,Size=new(348,67),MouseFilter=Control.MouseFilterEnum.Ignore};
        Root.AddChild(_floating);
        _floatingBody=new Control {MouseFilter=Control.MouseFilterEnum.Ignore};
        Place(_floating,_floatingBody,new(0,0,1,1));
        _floatingArt=Artwork(_floatingBody,"command-bar");
        _threeSlots=_floatingArt.Texture;
        _fourSlots=GD.Load<Texture2D>("res://Assets/UI/HUD/OathSeal/command-bar-wide.png");
        _floatingCommands=commands;
        foreach(var command in commands)
        {
            command.Reparent(_floatingBody,false);
            PlaceButton(_floatingBody,command,new(0,.13f,.294f,.55f));
            command.AddThemeColorOverride("font_disabled_color",new(.5f,.5f,.5f,.45f));
        }
        _commandHint=Caption(_floating,"",new(.25f,-.32f,.5f,.34f),13);
        _commandHint.AddThemeStyleboxOverride("normal",new StyleBoxFlat {BgColor=new(.05f,.06f,.08f,.88f),
            CornerRadiusTopLeft=5,CornerRadiusTopRight=5,CornerRadiusBottomLeft=5,CornerRadiusBottomRight=5});
    }

    public void SetCommandHint(string text){if(_commandHint is not null)_commandHint.Text=text;}

    /// <summary>hintOnly leaves just the hint by the unit, so the menu cannot cover tiles the player must click.</summary>
    public void PlaceFloatingCommands(Vector2? head,bool busy,bool hintOnly=false)
    {
        if(_floating is null)return;
        var board=BattlefieldRect;
        _floating.Visible=!busy&&_forecast?.Visible!=true&&head is { } h&&board.HasPoint(h);
        if(!_floating.Visible)return;
        var point=head!.Value;
        _floatingBody!.Visible=!hintOnly;
        var shown=_floatingCommands.Where(c=>c.Visible).ToArray();
        bool wide=shown.Length>3;
        float width=wide?457:348;
        _floatingArt.Texture=wide?_fourSlots:_threeSlots;
        _floating.Size=new(width,67);
        for(int i=0;i<shown.Length;i++)
        {shown[i].AnchorLeft=(12.5f+i*109.4f)/width;shown[i].AnchorRight=(115+i*109.4f)/width;}
        bool flip=point.X+12+_floating.Size.X>board.End.X-4;
        _floatingArt.FlipH=flip;
        _floating.Position=new(
            Mathf.Clamp(flip?point.X-12-_floating.Size.X:point.X+12,board.Position.X+4,board.End.X-_floating.Size.X-4),
            Mathf.Clamp(point.Y-_floating.Size.Y,board.Position.Y+26,board.End.Y-_floating.Size.Y-4));
    }

    public Button CreateForecast(Action back)
    {
        _forecast=new Control {Name="BattleForecast",Visible=false,Size=new(600,ForecastPlateHeight+268)};
        Root.AddChild(_forecast);
        _attackerSide=new ForecastSide(_forecast,"ATTACKER",new(8,0,288,ForecastPlateHeight+10));
        _defenderSide=new ForecastSide(_forecast,"DEFENDER",new(304,0,288,ForecastPlateHeight+10));
        var frame=new Control {Position=new(0,ForecastPlateHeight),Size=new(600,268),MouseFilter=Control.MouseFilterEnum.Ignore};
        _forecast.AddChild(frame);
        _attackerPortrait=new PortraitView(frame,new(.038f,.17f,.18f,.44f),_portraitScenes);
        _defenderPortrait=new PortraitView(frame,new(.786f,.17f,.178f,.44f),_portraitScenes);
        Artwork(frame,"battle-forecast");
        _attackerSide.Outline(frame,27);
        _defenderSide.Outline(frame,473);
        foreach(var (heading,rect) in new[]{("Potential strikes",new Rect2(.285f,.095f,.26f,.085f)),
            ("Damage",new Rect2(.545f,.095f,.1f,.085f)),("Hit",new Rect2(.645f,.095f,.08f,.085f))})
            Caption(frame,heading,rect,11,heading=="Potential strikes"?HorizontalAlignment.Left:HorizontalAlignment.Center)
                .Modulate=new(.79f,.68f,.45f);
        _forecastRows=new ForecastRow[3];
        for(int i=0;i<_forecastRows.Length;i++)
            _forecastRows[i]=new ForecastRow(frame,new[]{.185f,.325f,.5f}[i]);
        var backButton=Command(frame,"Back");
        var fight=Command(frame,"Fight");
        PlaceButton(frame,backButton,new(.08f,.765f,.38f,.17f));
        PlaceButton(frame,fight,new(.54f,.765f,.38f,.17f));
        fight.TooltipText="Commit the plan, resolve combat, and end the activation.";
        BindCommand(backButton,back);
        return fight;
    }

    public void RefreshForecast(MobaHotseatSession session,MobaAttackPreview? preview,
        StaticTacticalCharacter? attacker,StaticTacticalCharacter? defender)
    {
        if(_forecast is null)return;
        _forecast.Visible=preview is not null;
        _attackerPortrait.Show(preview is null?null:attacker);
        _defenderPortrait.Show(preview is null?null:defender);
        if(preview is null)return;
        _forecast.Position=new(BattlefieldRect.End.X-_forecast.Size.X-12,BattlefieldRect.End.Y-_forecast.Size.Y-12);
        var attacking=session.Characters[preview.ActorId!];
        var defending=session.Characters[preview.TargetId];
        _attackerSide.Show(attacking.Name,attacking.TeamId);
        _defenderSide.Show(defending.Name,defending.TeamId);
        var lines=MobaForecastLine.Build(preview,attacking.TeamId,defending.TeamId);
        for(int i=0;i<_forecastRows.Length;i++)
            _forecastRows[i].Show(i<lines.Count?lines[i]:null,attacking.TeamId,defending.TeamId);
    }

    /// <summary>Stone nameplate above one portrait: role, owner and character, all in the owner's colour.</summary>
    private sealed class ForecastSide
    {
        private readonly string _role;
        private readonly Polygon2D _plate;
        private readonly Label _owner, _name;
        private Line2D _outline=null!;

        public ForecastSide(Control parent,string role,Rect2 rect)
        {
            _role=role;
            // The plate reuses the plain button frame painted into the forecast artwork.
            var corners=new Vector2[]{new(111,405),new(537,405),new(560,428),new(560,477),new(537,500),new(111,500),new(88,477),new(88,428)};
            _plate=new Polygon2D {Texture=GD.Load<Texture2D>("res://Assets/UI/HUD/OathSeal/battle-forecast.png"),UV=corners,
                Polygon=corners.Select(p=>(p-new Vector2(88,405))/new Vector2(472,95)*rect.Size).ToArray()};
            var plate=new Control {Position=rect.Position,Size=rect.Size,MouseFilter=Control.MouseFilterEnum.Ignore};
            plate.AddChild(_plate);
            parent.AddChild(plate);
            _owner=Caption(plate,"",new(.04f,.12f,.92f,.32f),13);
            _name=Caption(plate,"",new(.04f,.42f,.92f,.38f),15);
        }

        /// <summary>Traces the octagonal portrait opening; left is its left edge in panel pixels.</summary>
        public void Outline(Control frame,float left)
        {
            _outline=new Line2D {Width=3,Closed=true,Antialiased=true,Points=new Vector2[]
                {new(left+25,50),new(left+76,50),new(left+100,75),new(left+100,133),new(left+76,158),new(left+25,158),new(left,133),new(left,75)}};
            frame.AddChild(_outline);
        }

        public void Show(string name,int team)
        {
            var color=TeamColor(team);
            _owner.Text=$"{_role} · {MobaForecastLine.Team(team)} TEAM";
            _name.Text=name;
            _owner.Modulate=_outline.DefaultColor=color;
            _plate.Color=Colors.White.Lerp(color,.65f);
        }
    }

    /// <summary>One strike. The arrow sits at the end nearest the portrait being hit.</summary>
    private sealed class ForecastRow
    {
        private readonly Label _towardAttacker, _towardDefender, _text, _damage, _hit;

        public ForecastRow(Control parent,float top)
        {
            Label Cell(float x,float width,int size,HorizontalAlignment alignment=HorizontalAlignment.Center)
                =>Caption(parent,"",new(x,top,width,.11f),size,alignment);
            _towardAttacker=Cell(.245f,.035f,14);
            _text=Cell(.285f,.26f,14,HorizontalAlignment.Left);
            _damage=Cell(.545f,.1f,15);
            _hit=Cell(.645f,.08f,14);
            _towardDefender=Cell(.727f,.035f,14);
        }

        public void Show(MobaForecastLine? line,int attackerTeam,int defenderTeam)
        {
            _text.Text=line?.Text??"";
            _damage.Text=line?.Damage??"";
            _hit.Text=line?.HitChance??"";
            _towardAttacker.Text=line is {Strikes:true,FromAttacker:false}?"◀":"";
            _towardDefender.Text=line is {Strikes:true,FromAttacker:true}?"▶":"";
            var color=line is null||!line.Strikes?new Color(.62f,.64f,.66f):TeamColor(line.FromAttacker?attackerTeam:defenderTeam);
            foreach(var label in new[]{_towardAttacker,_towardDefender,_text,_damage,_hit})label.Modulate=color;
        }
    }

    private static TextureRect Artwork(Control parent,string file)
    {
        var texture=new TextureRect
        {
            Texture=GD.Load<Texture2D>($"res://Assets/UI/HUD/OathSeal/{file}.png"),
            ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter=Control.MouseFilterEnum.Ignore
        };
        Place(parent,texture,new(0,0,1,1));
        return texture;
    }

    private static Label Caption(Control parent,string text,Rect2 rect,int size,
        HorizontalAlignment alignment=HorizontalAlignment.Center)
    {
        var label=Text(parent,text,size);
        label.HorizontalAlignment=alignment;
        label.VerticalAlignment=VerticalAlignment.Center;
        Place(parent,label,rect);
        return label;
    }

    private static void PlaceButton(Control parent,Button button,Rect2 rect)
    {
        foreach(var state in new[]{"normal","disabled","focus"})button.AddThemeStyleboxOverride(state,new StyleBoxEmpty());
        var hover=new StyleBoxFlat {BgColor=new(.22f,.55f,.59f,.22f),CornerRadiusTopLeft=7,
            CornerRadiusTopRight=7,CornerRadiusBottomLeft=7,CornerRadiusBottomRight=7};
        button.AddThemeStyleboxOverride("hover",hover);
        button.AddThemeStyleboxOverride("pressed",hover);
        button.AddThemeFontSizeOverride("font_size",14);
        Place(parent,button,rect);
    }

    private static void Place(Control parent,Control element,Rect2 rect)
    {
        if(element.GetParent() is null)parent.AddChild(element);
        element.AnchorLeft=rect.Position.X;
        element.AnchorTop=rect.Position.Y;
        element.AnchorRight=rect.End.X;
        element.AnchorBottom=rect.End.Y;
        element.OffsetLeft=element.OffsetRight=element.OffsetTop=element.OffsetBottom=0;
    }

    private sealed class PortraitView
    {
        private readonly SubViewport _viewport;
        private readonly Node3D _stage=new();
        private readonly Camera3D _camera=new() {Projection=Camera3D.ProjectionType.Orthogonal,Current=true};
        private readonly Dictionary<string,PackedScene> _scenes;
        private string? _fixtureId;
        private Node3D? _model;

        public PortraitView(Control parent,Rect2 rect,Dictionary<string,PackedScene> scenes)
        {
            _scenes=scenes;
            var screen=new SubViewportContainer {Stretch=true,MouseFilter=Control.MouseFilterEnum.Ignore};
            Place(parent,screen,rect);
            _viewport=new SubViewport {OwnWorld3D=true,RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled};
            screen.AddChild(_viewport);
            _viewport.AddChild(_stage);
            _stage.AddChild(_camera);
            _stage.AddChild(new DirectionalLight3D {RotationDegrees=new(-25,-35,0),LightEnergy=1.15f});
            _stage.AddChild(new DirectionalLight3D {RotationDegrees=new(-15,145,0),LightEnergy=.45f});
            _viewport.AddChild(new WorldEnvironment {Environment=new Godot.Environment
            {
                BackgroundMode=Godot.Environment.BGMode.Color, BackgroundColor=new(.028f,.04f,.05f),
                AmbientLightSource=Godot.Environment.AmbientSource.Color, AmbientLightColor=Colors.White, AmbientLightEnergy=.5f
            }});
        }

        public void Show(StaticTacticalCharacter? pawn)
        {
            if(_fixtureId==pawn?.CharacterId)return;
            _fixtureId=pawn?.CharacterId;
            if(_model is not null){_stage.RemoveChild(_model);_model.QueueFree();_model=null;}
            _viewport.RenderTargetUpdateMode=SubViewport.UpdateMode.Once;
            if(pawn?.AuthoredModelPath is not { } path||!_scenes.TryGetValue(path,out var scene))return;
            _model=scene.Instantiate<Node3D>();
            _model.Transform=pawn.GetNode<Node3D>(pawn.ModelNodePath).Transform;
            _stage.AddChild(_model);
            var points=new List<Vector3>();
            void Inspect(Node node)
            {
                if(node is AnimationPlayer player){player.Stop();player.Active=false;}
                if(node is CollisionObject3D body){body.CollisionLayer=0;body.CollisionMask=0;}
                if(node is MeshInstance3D mesh&&mesh.Mesh is not null&&(!_model.HasMeta("cinematic")||mesh.Skin is not null))
                    for(int i=0;i<8;i++)points.Add(mesh.GlobalTransform*mesh.GetAabb().GetEndpoint(i));
                foreach(var child in node.GetChildren())Inspect(child);
            }
            Inspect(_model);
            if(points.Count==0)return;
            float bottom=points.Min(p=>p.Y),height=points.Max(p=>p.Y)-bottom;
            if(height<=0)return;
            var focus=new Vector3((points.Min(p=>p.X)+points.Max(p=>p.X))/2,bottom+height*.86f,
                (points.Min(p=>p.Z)+points.Max(p=>p.Z))/2);
            _camera.Size=height*(_model.HasMeta("cinematic")?.66f:.36f);
            _camera.Position=focus+new Vector3(0,.015f,4);
            _camera.LookAt(focus);
            var animation=new CharacterAnimationController();
            _model.AddChild(animation);
            if(animation.Initialize(_model))
            {
                animation.Request(CharacterAnimationState.Portrait_Idle);
                _viewport.RenderTargetUpdateMode=SubViewport.UpdateMode.Always;
            }
        }
    }
}
