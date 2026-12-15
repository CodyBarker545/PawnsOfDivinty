using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using PawnsOfDivinity.Core.Economy;
using PawnsOfDivinity.Gameplay;
using PawnsOfDivinity.Gameplay.Levels;

/// <summary>Gold readout, coin piles on the board and the between-round shop. Every number comes from Session.Economy.</summary>
public partial class MobaBetaBattlefield
{
    [Export] public BetaEconomySettings DevelopmentEconomy {get;set;}=new();
    /// <summary>
    /// DEV test scenes: when not empty, only these CharacterIds stay on the board; every other fixture is removed at launch.
    /// The full scene is unchanged in the editor. Leave empty for real matches.
    /// </summary>
    [Export] public string[] TestRoster {get;set;}=Array.Empty<string>();

    private void ApplyTestRoster()
    {
        if(TestRoster.Length==0)return;
        var keep=TestRoster.ToHashSet(StringComparer.Ordinal);
        var fixtures=GetNode("CharacterFixtures");
        foreach(var view in fixtures.GetChildren().OfType<StaticTacticalCharacter>().Where(v=>!keep.Contains(v.CharacterId)).ToArray())
        {fixtures.RemoveChild(view);view.QueueFree();}
    }
    private Label _goldLabel=null!;
    private PanelContainer _shopPanel=null!;
    private Label _shopHeading=null!,_shopGold=null!,_shopLog=null!;
    private VBoxContainer _shopRows=null!;
    private Button _shopDone=null!;
    private string _shopSignature="";
    private readonly Dictionary<string,Node3D> _lootViews=new(StringComparer.Ordinal);
    private StandardMaterial3D? _coinMaterial;
    /// <summary>Pause after the last animation settles before the shop appears, so the round's end can be seen.</summary>
    private const double ShopRevealDelay=.5;
    /// <summary>Safety cap: a clip that never reports finishing must not hide the shop forever.</summary>
    private const double ShopRevealMaxWait=8;
    private double _shopSettledSeconds,_shopWaitSeconds;
    /// <summary>
    /// Presentation only. The rules open the shop the moment the round ends; the panel waits until attacks, hit reactions,
    /// deaths, movement, combat playback and damage numbers have all finished.
    /// </summary>
    private bool PresentationSettled=>!Session.IsPresentationBusy&&!_combatHud.CombatPlaying&&_combatHud.FloatingCount==0
        &&_fixtures.All(f=>f.PresentationSettled);
    private bool ShopVisible=>Session.ShopOpen&&(_shopSettledSeconds>=ShopRevealDelay||_shopWaitSeconds>=ShopRevealMaxWait);
    private void AdvanceShopReveal(double delta)
    {
        if(!Session.ShopOpen){_shopSettledSeconds=0;_shopWaitSeconds=0;return;}
        _shopWaitSeconds+=Math.Max(0,delta);
        if(!PresentationSettled){_shopSettledSeconds=0;return;}
        _shopSettledSeconds+=Math.Max(0,delta);
    }

    private static readonly Color BlueTeam=new(.4f,.8f,1),RedTeam=new(1,.5f,.55f),Gold=new(1f,.83f,.35f);

    private void BuildEconomyHud()
    {
        // DEV: `-- --economy-diagnostics` turns the report on for one run without editing the scene resource.
        if(OS.GetCmdlineUserArgs().Contains("--economy-diagnostics"))DevelopmentEconomy.EconomyDiagnostics=true;
        _goldLabel=new Label {MouseFilter=Control.MouseFilterEnum.Ignore,VerticalAlignment=VerticalAlignment.Center};
        _goldLabel.AddThemeFontSizeOverride("font_size",MobaHudStyle.Heading);_goldLabel.Modulate=Gold;
        _hud.TopRight.AddChild(_goldLabel);_hud.TopRight.MoveChild(_goldLabel,0);

        _shopPanel=new PanelContainer {Name="Shop",Visible=false,MouseFilter=Control.MouseFilterEnum.Stop};
        _hud.Root.AddChild(_shopPanel);
        _shopPanel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        _shopPanel.CustomMinimumSize=new(820,560);
        _shopPanel.GrowHorizontal=Control.GrowDirection.Both;_shopPanel.GrowVertical=Control.GrowDirection.Both;
        var body=new VBoxContainer();body.AddThemeConstantOverride("separation",8);_shopPanel.AddChild(body);
        var header=new HBoxContainer();body.AddChild(header);
        _shopHeading=MobaTacticalHud.Text(header,"",18);_shopHeading.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        _shopGold=MobaTacticalHud.Text(header,"",18);_shopGold.Modulate=Gold;
        var hint=MobaTacticalHud.Text(body,"Weapons add Power but fall as gold where the unit dies. Your team gets it all back by reaching the pile; "+
            "the enemy gets half. Stat items are permanent, survive death and cost more; each unit may buy one per round. Defeated units can be bought back.",MobaHudStyle.Caption);
        hint.AutowrapMode=TextServer.AutowrapMode.WordSmart;hint.Modulate=new(.85f,.85f,.85f);
        var scroll=new ScrollContainer {SizeFlagsVertical=Control.SizeFlags.ExpandFill,HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};
        body.AddChild(scroll);
        _shopRows=new VBoxContainer {SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};_shopRows.AddThemeConstantOverride("separation",6);scroll.AddChild(_shopRows);
        _shopLog=MobaTacticalHud.Text(body,"",MobaHudStyle.Caption);_shopLog.AutowrapMode=TextServer.AutowrapMode.WordSmart;_shopLog.Modulate=new(.8f,.8f,.75f);
        _shopDone=new Button {Text="Done shopping",FocusMode=Control.FocusModeEnum.None,CustomMinimumSize=new(0,40)};body.AddChild(_shopDone);
        MobaTacticalHud.BindCommand(_shopDone,FinishShopping);
    }

    private MobaHotseatSession? _economyReportWrittenFor;
    /// <summary>The newest diagnostics files written this run, for the smoke test and the developer.</summary>
    public string? LastEconomyReportPath {get;private set;}

    /// <summary>
    /// DEV diagnostics (off by default): per-round CSV plus a readable summary under artifacts/economy/. Reads the ledger
    /// only; writing never changes the match. Runs once per session, at victory, or on quit for an unfinished match.
    /// </summary>
    private void WriteEconomyDiagnostics(bool force=false)
    {
        if(!DevelopmentEconomy.EconomyDiagnostics||Session is null||ReferenceEquals(_economyReportWrittenFor,Session))return;
        if(!force&&!Session.Victory.IsFinished)return;
        _economyReportWrittenFor=Session;
        try
        {
            string folder=OS.HasFeature("editor")?ProjectSettings.GlobalizePath("res://artifacts/economy"):ProjectSettings.GlobalizePath("user://economy");
            System.IO.Directory.CreateDirectory(folder);
            string stem=System.IO.Path.Combine(folder,$"match-{DateTime.Now:yyyyMMdd-HHmmss}-{Name}");
            System.IO.File.WriteAllText(stem+".csv",EconomyReport.ToCsv(Session.EconomyReportRows()));
            System.IO.File.WriteAllText(stem+".txt",EconomyReport.ToText(Session.EconomySummary())+"\nLEDGER\n"+
                string.Join("\n",Session.Economy.Ledger.Select(e=>$"R{e.Round} {EconomyReport.TeamName(e.TeamId)} {e.Amount:+0;-0} {e.Source}: {e.Reason}")));
            LastEconomyReportPath=stem;GD.Print($"ECONOMY DIAGNOSTICS WRITTEN: {stem}.csv / .txt");
        }
        catch(Exception error) when(error is System.IO.IOException or UnauthorizedAccessException)
        {GD.PushWarning("Economy diagnostics could not be written: "+error.Message);}
    }
    public override void _ExitTree(){if(!Engine.IsEditorHint())WriteEconomyDiagnostics(force:true);}

    private void RefreshEconomyHud()
    {
        WriteEconomyDiagnostics();
        var economy=Session.Economy;
        _goldLabel.Text=$"Gold  Blue {economy.Gold(1)} · Red {economy.Gold(2)}";
        _goldLabel.TooltipText=string.Join("\n",Session.EconomyLog.TakeLast(8));
        if(Session.ShopOpen&&Session.ShoppingTeam is { } team&&!Session.Victory.IsFinished)
        {
            _turn.Text=ShopVisible?$"ROUND {Session.Round} · SHOP · {(team==1?"BLUE":"RED")} TEAM":$"ROUND {Session.Round-1} COMPLETE";
            _turn.Modulate=team==1?BlueTeam:RedTeam;
        }
        RefreshShop();
        RefreshLootViews();
    }

    private void RefreshShop()
    {
        _shopPanel.Visible=ShopVisible;
        if(!ShopVisible||Session.ShoppingTeam is not { } team){_shopSignature="";return;}
        var offers=Session.ShopOffers(team);
        int gold=Session.Economy.Gold(team);
        // Rebuild only when something the player can see changed, so buttons are not recreated under the cursor every frame.
        string signature=$"{Session.Round}|{team}|{gold}|"+string.Join(";",offers.Select(o=>$"{o.Id}:{o.Defeated}:{o.ReturningThisRound}:{o.Weapon}:{o.NextWeaponPrice}:{o.BuybackPrice}:"+
            o.StatBoughtThisRound+":"+string.Join(",",o.Stats.Select(s=>$"{s.Owned}/{s.Price}"))));
        _shopHeading.Text=$"ROUND {Session.Round - (Session.Economy.Settings.OpenShopBeforeFirstRound?0:1)} COMPLETE · {(team==1?"BLUE":"RED")} TEAM SHOP";
        _shopHeading.Modulate=team==1?BlueTeam:RedTeam;
        _shopGold.Text=$"{gold} gold";
        _shopLog.Text=string.Join("\n",Session.EconomyLog.TakeLast(4));
        _shopDone.Text=team==Session.StartingPlayer?$"Done · pass to {(team==1?"Red":"Blue")}":"Done · start the round";
        if(signature==_shopSignature)return;
        _shopSignature=signature;
        foreach(var child in _shopRows.GetChildren())child.QueueFree();
        foreach(var unit in offers)_shopRows.AddChild(ShopRow(unit,gold));
    }

    private Control ShopRow(MobaShopUnit unit,int gold)
    {
        var panel=new PanelContainer();
        var rows=new VBoxContainer();rows.AddThemeConstantOverride("separation",4);panel.AddChild(rows);
        var top=new HBoxContainer();top.AddThemeConstantOverride("separation",10);rows.AddChild(top);
        var c=Session.Characters[unit.Id];
        string state=unit.ReturningThisRound?"RETURNING THIS ROUND":unit.Defeated?"DEFEATED":$"HP {c.CurrentHealth}/{c.BaseStats.MaxHealth}";
        var name=MobaTacticalHud.Text(top,$"{unit.Name}  ·  {state}",MobaHudStyle.Heading);name.CustomMinimumSize=new(270,0);
        if(unit.Defeated&&!unit.ReturningThisRound)name.Modulate=new(.65f,.65f,.65f);
        var s=c.BaseStats;
        var stats=MobaTacticalHud.Text(top,$"STR {s.Strength}  DEF {s.Defense}  INT {s.Intelligence}  RES {s.Resistance}  WIS {s.Wisdom}  SPD {s.Speed}  MOV {s.Movement}",MobaHudStyle.Caption);
        stats.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;stats.Modulate=new(.82f,.82f,.82f);

        var actions=new HFlowContainer();actions.AddThemeConstantOverride("h_separation",6);actions.AddThemeConstantOverride("v_separation",4);rows.AddChild(actions);
        bool canEquip=!unit.Defeated||unit.ReturningThisRound;
        if(unit.BuybackPrice is { } buyback)
            ShopButton(actions,$"Buy back · {buyback}g",gold>=buyback,"Returns at full HP on its start tile this round, keeping stat items.",
                ()=>Session.ShopBuyBack(unit.Id),highlight:true);
        var weapon=MobaTacticalHud.Text(actions,$"{unit.Weapon}{(unit.WeaponValue>0?$" (drops {unit.WeaponValue}g)":"")}",MobaHudStyle.Caption);
        weapon.CustomMinimumSize=new(0,30);weapon.VerticalAlignment=VerticalAlignment.Center;
        if(unit.NextWeapon is { } next&&unit.NextWeaponPrice is { } price)
            ShopButton(actions,$"→ {next} · {price}g",canEquip&&gold>=price,canEquip?"Upgrade the weapon. Its full value drops if this unit falls.":"Buy this unit back first.",
                ()=>Session.ShopBuyWeapon(unit.Id));
        foreach(var stat in unit.Stats)
        {
            string label=stat.Price is { } cost?$"{stat.Effect} · {cost}g":$"{stat.Effect} · max";
            string tip=$"{stat.Name}: {stat.Effect}, permanent. Owned {stat.Owned}/{stat.MaxCopies}.{(canEquip?"":" Buy this unit back first.")}"
                +(unit.StatBoughtThisRound?" This unit already bought its stat item this round.":"");
            ShopButton(actions,label,canEquip&&!unit.StatBoughtThisRound&&stat.Price is { } p&&gold>=p,tip,()=>Session.ShopBuyStat(unit.Id,stat.Kind));
        }
        return panel;
    }

    private void ShopButton(Container parent,string text,bool enabled,string tooltip,Func<BattlefieldCommandResult> buy,bool highlight=false)
    {
        var button=new Button {Text=text,Disabled=!enabled,TooltipText=tooltip,FocusMode=Control.FocusModeEnum.None,CustomMinimumSize=new(0,30)};
        button.AddThemeFontSizeOverride("font_size",MobaHudStyle.Caption);
        if(highlight)button.Modulate=Gold;
        parent.AddChild(button);
        MobaTacticalHud.BindCommand(button,()=>RunCommand(buy));
    }

    private void FinishShopping()
    {
        RunCommand(()=>Session.FinishShopping());
        foreach(var id in Session.LastRespawned)
            if(FindPawn(id) is { } view)view.ReconcileToRuntime(Layout.Board);
        RefreshMatchHud();
    }

    private void RefreshLootViews()
    {
        var piles=Session.Economy.Piles.ToDictionary(p=>p.Id,StringComparer.Ordinal);
        foreach(var gone in _lootViews.Keys.Where(id=>!piles.ContainsKey(id)).ToArray())
        {_lootViews[gone].QueueFree();_lootViews.Remove(gone);}
        foreach(var pile in piles.Values.Where(p=>!_lootViews.ContainsKey(p.Id)))
        {
            var view=CoinPile(pile);AddChild(view);view.Position=CellPosition(pile.Cell);_lootViews[pile.Id]=view;
        }
        foreach(var (id,view) in _lootViews)
        {
            var pile=piles[id];
            view.GetNode<Label3D>("Value").Text=$"{pile.Value}g · until R{pile.LastRound(Session.Economy.Settings)} end";
        }
    }

    /// <summary>A small heap of gold coins. Decoration only: the pile's rules live in MatchEconomy.</summary>
    private Node3D CoinPile(LootPile pile)
    {
        _coinMaterial??=new StandardMaterial3D {AlbedoColor=new(1f,.78f,.22f),Metallic=.85f,Roughness=.3f,
            EmissionEnabled=true,Emission=new(.35f,.24f,.02f)};
        var root=new Node3D {Name="LootPile_"+pile.Id};
        var coin=new CylinderMesh {TopRadius=.13f,BottomRadius=.13f,Height=.035f,RadialSegments=14};
        // Bigger piles get more coins: roughly one per 15 gold, between 4 and 14.
        int count=Math.Clamp(pile.Value/15,4,14);
        var rng=new RandomNumberGenerator {Seed=(ulong)pile.Id.GetHashCode()};
        for(int i=0;i<count;i++)
        {
            float angle=rng.RandfRange(0,Mathf.Tau),radius=i<count/2?rng.RandfRange(0,.22f):rng.RandfRange(0,.12f);
            var mesh=new MeshInstance3D {Mesh=coin,MaterialOverride=_coinMaterial,
                Position=new(Mathf.Cos(angle)*radius,.02f+.032f*(i/3),Mathf.Sin(angle)*radius),
                Rotation=new(rng.RandfRange(-.25f,.25f),rng.RandfRange(0,Mathf.Tau),rng.RandfRange(-.25f,.25f))};
            root.AddChild(mesh);
        }
        root.AddChild(new Label3D {Name="Value",Position=new(0,.55f,0),Billboard=BaseMaterial3D.BillboardModeEnum.Enabled,
            FontSize=34,PixelSize=.006f,Modulate=pile.OwnerTeamId==1?BlueTeam.Lerp(Gold,.5f):RedTeam.Lerp(Gold,.5f),OutlineSize=8,NoDepthTest=true});
        return root;
    }
}
