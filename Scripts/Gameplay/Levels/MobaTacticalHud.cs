using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using PawnsOfDivinity.Gameplay.Levels;

/// <summary>Containers, portrait and responsive reservations only. The battlefield binds existing commands.</summary>
public partial class MobaTacticalHud : CanvasLayer
{
    public Control Root {get;private set;}=null!;
    public PanelContainer Bottom {get;private set;}=null!;
    public SubViewportContainer Battlefield {get;private set;}=null!;
    public SubViewport WorldView {get;private set;}=null!;
    public VBoxContainer TopLeft {get;private set;}=null!;
    public HBoxContainer TopRight {get;private set;}=null!;
    public VBoxContainer Developer {get;private set;}=null!;
    public Control ContextHost {get;private set;}=null!;
    public VBoxContainer Details {get;private set;}=null!;
    public GridContainer Commands {get;private set;}=null!;
    public Label Message {get;private set;}=null!;
    public Label Context {get;private set;}=null!;
    public Label NameText {get;private set;}=null!;
    public Label StatsText {get;private set;}=null!;
    public Label EffectsText {get;private set;}=null!;
    public Label InventoryText {get;private set;}=null!;
    public Label HealthText {get;private set;}=null!;
    public Button HelpButton {get;private set;}=null!;
    public Button DeveloperButton {get;private set;}=null!;
    public Button HistoryButton {get;private set;}=null!;
    public Label Timer {get;private set;}=null!;
    public Rect2 BattlefieldRect=>Battlefield.GetGlobalRect();
    public PanelContainer DeveloperPanel {get;private set;}=null!;
    private PanelContainer _help=null!;
    private Label _identity=null!,_emptyPortrait=null!;
    private ProgressBar _health=null!;
    private PortraitView _selectedPortrait=null!;
    private readonly Dictionary<string,PackedScene> _portraitScenes=new(StringComparer.Ordinal);
    public int RetainedPortraitCount=>_portraitScenes.Count;
    private string? _portraitId;
    public string? PortraitId=>_portraitId;
    public bool HelpVisible=>_help.Visible;
    public bool CoversBattlefieldPoint(Vector2 point)=>(DeveloperPanel.Visible&&DeveloperPanel.GetGlobalRect().HasPoint(point))||(_help.Visible&&_help.GetGlobalRect().HasPoint(point))||(_floating is {Visible:true}&&_floatingBody is {Visible:true}&&_floating.GetGlobalRect().HasPoint(point))||(_forecast is {Visible:true}&&_forecast.GetGlobalRect().HasPoint(point));
    public Theme HudTheme {get;private set;}=null!;
    private Vector2 _lastSize;
    public event Action? LayoutChanged;

    public void Initialize(World3D world,Camera3D camera)
    {
        GetWindow().MinSize=new(1280,720);
        Layer=3;HudTheme=GD.Load<Theme>("res://Assets/UI/HUD/MobaTacticalTheme.tres");
        Root=new Control {Name="TacticalHud",MouseFilter=Control.MouseFilterEnum.Ignore,Theme=HudTheme};AddChild(Root);Root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        Battlefield=new SubViewportContainer {Name="BattlefieldViewport",Stretch=true,MouseFilter=Control.MouseFilterEnum.Ignore};Root.AddChild(Battlefield);
        WorldView=new SubViewport {Name="TacticalWorld",World3D=world,HandleInputLocally=false,RenderTargetUpdateMode=SubViewport.UpdateMode.Always};Battlefield.AddChild(WorldView);
        camera.Reparent(WorldView,true);camera.Current=true;
        var top=Panel("MatchBar",Root);top.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);top.OffsetBottom=54;
        var topStyle=(StyleBoxFlat)HudTheme.GetStylebox("panel","PanelContainer").Duplicate();topStyle.ContentMarginTop=7;topStyle.ContentMarginBottom=7;top.AddThemeStyleboxOverride("panel",topStyle);
        var topRow=new HBoxContainer();top.AddChild(topRow);
        TopLeft=new VBoxContainer {SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};topRow.AddChild(TopLeft);TopLeft.AddThemeConstantOverride("separation",0);
        Timer=new Label {HorizontalAlignment=HorizontalAlignment.Center,CustomMinimumSize=new(142,0)};Timer.AddThemeFontSizeOverride("font_size",MobaHudStyle.Timer);topRow.AddChild(Timer);
        TopRight=new HBoxContainer {SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,Alignment=BoxContainer.AlignmentMode.End};topRow.AddChild(TopRight);
        Bottom=Panel("UnitDeck",Root);Bottom.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
        var deck=new VBoxContainer();Bottom.AddChild(deck);
        var regions=new HBoxContainer {SizeFlagsVertical=Control.SizeFlags.ExpandFill};regions.AddThemeConstantOverride("separation",8);deck.AddChild(regions);
        BuildUnitDeck(regions);
        Message=Text(deck,"Select a friendly unit. F1 for controls.",MobaHudStyle.Caption);Message.MaxLinesVisible=2;Message.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
        DeveloperPanel=Panel("Development",Root);DeveloperPanel.Visible=false;DeveloperPanel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);DeveloperPanel.OffsetLeft=-440;DeveloperPanel.OffsetRight=-8;DeveloperPanel.OffsetTop=62;DeveloperPanel.OffsetBottom=350;
        var devScroll=new ScrollContainer {CustomMinimumSize=new(400,260),HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};DeveloperPanel.AddChild(devScroll);Developer=new VBoxContainer {SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};devScroll.AddChild(Developer);Text(Developer,"DEVELOPMENT CONTROLS",15);
        _help=Panel("ControlsHelp",Root);_help.Visible=false;_help.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopLeft);_help.Position=new(8,62);_help.CustomMinimumSize=new(460,0);
        Text(_help,"TACTICAL CONTROLS · F1 to close\n\nLeft click: select / choose destination or target\nLeft click a blue tile: move there\nBackspace / right click: back, undo move, or deselect\nWASD: pan · Q/E or middle drag: rotate\nMouse wheel: zoom · Home: fit battlefield\nG — Toggle Grid\n\nSelection: show legal routes · Attack: preview then confirm\nAbility: point at a highlighted target, click it, then Confirm or Enter\nR: turn the Colossus wall before placing it\nTransfer: choose a legal destination, then confirm\nEnd: keep the move and hand over control\n\nJournal: combat history · DEV: timer, pause, reset\nThinking and targeting use the activation clock.",14);
        HistoryButton=Command(TopRight,"Journal");DeveloperButton=Command(TopRight,"DEV");HelpButton=Command(TopRight,"? F1");
        HelpButton.Pressed+=ToggleHelp;DeveloperButton.Pressed+=()=>DeveloperPanel.Visible=!DeveloperPanel.Visible;
        Root.Resized+=ResizeHud;ResizeHud();
    }
    public static Label Text(Node parent,string text,int size=MobaHudStyle.Body)
    {var label=new Label {Text=text,MouseFilter=Control.MouseFilterEnum.Ignore};label.AddThemeFontSizeOverride("font_size",size);parent.AddChild(label);return label;}
    private static PanelContainer Panel(string name,Node parent)
    {var panel=new PanelContainer {Name=name};parent.AddChild(panel);return panel;}
    private static PanelContainer Region(string title,Node parent,float minimum,out VBoxContainer body)
    {var panel=Panel(title.Replace(" / ","_"),parent);panel.CustomMinimumSize=new(minimum,0);body=new VBoxContainer();panel.AddChild(body);var heading=Text(body,title,MobaHudStyle.Caption);heading.Modulate=new(.79f,.68f,.45f);return panel;}
    public static Button Command(Node parent,string text)
    {var b=new Button {Text=text,FocusMode=Control.FocusModeEnum.None,SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};parent.AddChild(b);return b;}
    public static void BindCommand(Button button,Action action)=>button.Pressed+=()=>{if(!button.Disabled)action();};
    public static void ApplyCommandState(Button button,MobaCommandVisual state)
    {button.Disabled=!state.Enabled;button.ToggleMode=true;button.SetPressedNoSignal(state.Active);}
    public void ToggleHelp()=>_help.Visible=!_help.Visible;
    public void RetainPortraitResources(System.Collections.Generic.IEnumerable<StaticTacticalCharacter> fixtures)
    {
        // Keep imported resource wrappers alive across repeated selection and native/managed GC.
        // Only the selected visual is instantiated; the source mesh/material resources stay shared.
        foreach(var path in fixtures.Select(f=>f.AuthoredModelPath!).Distinct(StringComparer.Ordinal))
            _portraitScenes.TryAdd(path,GD.Load<PackedScene>(CharacterAnimationController.PlaybackPath(path)));
    }
    private void ResizeHud()
    {
        var size=Root.Size;if(size.X<1||size.Y<1)return;
        var metrics=MobaHudMetrics.For(Math.Max(1280,size.X),Math.Max(720,size.Y));
        Bottom.OffsetTop=-(float)metrics.Bottom;Bottom.OffsetBottom=0;
        Battlefield.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);Battlefield.OffsetTop=(float)metrics.Top;Battlefield.OffsetBottom=-(float)metrics.Bottom;
        if(size!=_lastSize){_lastSize=size;LayoutChanged?.Invoke();}
    }
    public void Refresh(MobaHotseatSession session,StaticTacticalCharacter? selected)
    {
        var p=MobaHudPresentation.Capture(session);NameText.Text=p.Name;_identity.Text=p.Team+"\n"+p.Readiness;HealthText.Text=p.Health;_health.Value=p.HealthFraction;StatsText.Text=p.Stats;EffectsText.Text=p.Effects;EffectsText.TooltipText=p.Effects;Message.TooltipText=Message.Text;
        RefreshInventory(session);
        _identity.Modulate=TeamColor(session.SelectedCharacter?.TeamId);
        RefreshPortrait(selected);
    }
    private static Color TeamColor(int? team)=>team==1?new(.4f,.78f,1):team==2?new(1,.45f,.48f):team==0?new(1,.72f,.3f):Colors.LightGray;
    private void RefreshPortrait(StaticTacticalCharacter? selected)
    {
        _portraitId=selected?.CharacterId;
        _emptyPortrait.Visible=selected is null;
        _selectedPortrait.Show(selected);
    }
}
