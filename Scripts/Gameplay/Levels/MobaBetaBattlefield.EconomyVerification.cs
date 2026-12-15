using Godot;
using System;
using System.Linq;
using PawnsOfDivinity.Gameplay.Levels;

/// <summary>Smoke check for the gold readout, coin piles and the between-round shop. Rules are covered by xUnit.</summary>
public partial class MobaBetaBattlefield
{
    private void VerifyEconomySmoke()
    {
        void Check(bool ok,string why){if(!ok)throw new InvalidOperationException("Economy: "+why);}
        Session=new(Layout,StartingPlayer,scoringProfile:DevelopmentScoring.Snapshot(),timerConfiguration:DevelopmentTimer.Snapshot() with {Enabled=false},
            assassinProfile:DevelopmentAssassin.Snapshot(),economySettings:DevelopmentEconomy.Snapshot(),pauseForShop:true);
        ResetMatch();
        Check(Session.PauseForShop&&!_shopPanel.Visible&&_goldLabel.Text.Contains($"Blue {Session.Economy.Settings.StartingGold}"),"shop closed and gold shown before round 1");

        // A Red unit with a bought weapon falls: its weapon gold drops as a coin pile on its tile.
        int red=StartingPlayer==1?2:1,blue=StartingPlayer;
        var victim=Session.Characters.Values.First(c=>c.TeamId==red);
        Session.Economy.Earn(red,200,1,"smoke");Check(Session.Economy.BuyWeaponUpgrade(victim,1).Succeeded,"weapon bought for the victim");
        victim.TakeDamage(victim.CurrentHealth);
        for(int guard=0;guard<40&&!Session.ShopOpen;guard++)
        {
            var next=Session.Characters.Values.First(c=>Session.CanSelect(c.Id));
            Session.Select(next.Id);Session.EndSelectedActivation();
        }
        RefreshMatchHud();
        Check(Session.ShopOpen&&Session.ShoppingTeam==StartingPlayer,"shop opens after round 1 for the starting team");
        // The panel waits for the fallen unit's death to finish playing, then a short pause.
        AdvanceShopReveal(2);RefreshMatchHud();
        Check(!_shopPanel.Visible,"shop panel waits while the death animation plays");
        foreach(var view in _fixtures)view.AdvanceDefeat(20);
        RefreshMatchHud();AdvanceShopReveal(.2);RefreshMatchHud();
        Check(!_shopPanel.Visible,"shop panel waits a moment after everything settles");
        AdvanceShopReveal(1);RefreshMatchHud();
        Check(_lootViews.Count==1&&_lootViews.Values.Single().GetChildren().OfType<MeshInstance3D>().Count()>=4,"fallen weapon shows as a coin pile");
        Check(_shopPanel.Visible&&GetViewport().GetVisibleRect().Encloses(_shopPanel.GetGlobalRect()),"shop panel visible inside the viewport");
        Check(_shopRows.GetChildCount()==Session.Characters.Values.Count(c=>c.TeamId==blue),"one shop row per unit");

        Session.Economy.Earn(blue,300,Session.Round,"smoke");RefreshMatchHud();
        var weaponButton=_shopRows.FindChildren("*","Button",true,false).OfType<Button>().First(b=>b.Text.StartsWith("→")&&!b.Disabled);
        int before=Session.Economy.Gold(blue);
        weaponButton.EmitSignal(Button.SignalName.Pressed);
        Check(Session.Economy.Gold(blue)<before&&Session.Characters.Values.Count(c=>c.TeamId==blue&&Session.Economy.WeaponTierOf(c.Id)==1)==1,"weapon button spends gold and upgrades the weapon");

        _shopDone.EmitSignal(Button.SignalName.Pressed);
        Check(Session.ShoppingTeam==red,"done passes the shop to the other team");
        var buyback=_shopRows.FindChildren("*","Button",true,false).OfType<Button>().FirstOrDefault(b=>b.Text.StartsWith("Buy back"));
        Check(buyback is not null&&!buyback.Disabled,"the fallen unit can be bought back");
        buyback!.EmitSignal(Button.SignalName.Pressed);
        _shopDone.EmitSignal(Button.SignalName.Pressed);
        Check(!Session.ShopOpen&&!_shopPanel.Visible&&!victim.IsDefeated&&Session.LastRespawned.Contains(victim.Id),"bought-back unit returns when round 2 starts");
        GD.Print($"ECONOMY SMOKE PASSED: gold HUD, coin pile, shop rows, weapon purchase, team handoff and buyback. Blue {Session.Economy.Gold(1)}g, Red {Session.Economy.Gold(2)}g.");
    }
}
