using PawnsOfDivinity.Core.Abilities;
using PawnsOfDivinity.Core.Combat;
using PawnsOfDivinity.Core.Economy;
using PawnsOfDivinity.Core.Equipment;
using PawnsOfDivinity.Gameplay;
using PawnsOfDivinity.Gameplay.Levels;
using Xunit;

namespace PawnsOfDivinity.Tests.Levels;

/// <summary>
/// The Scenes/Tests/BattleShopTest.tscn setup: Hollow Court with only the Blue Hooded Assassin at (13, 13) and Red Nigel
/// at (16, 13), 300 starting gold (the scene's override; every other value is DEV balance v1.0) and the shop on. One round of fighting should lead straight into the shop.
/// </summary>
public class BattleShopTestSceneTests
{
    private sealed class Rolls(int value) : IRandomRollProvider { public int NextRoll() => value; }
    private sealed class FirstIndex : IRandomIndexProvider { public int NextIndex(int exclusiveMaximum) => 0; }
    internal static readonly GridPosition AssassinCell = new(13, 13), NigelCell = new(16, 13);

    internal static MobaBetaLayout Layout()
    {
        var data = AuthoredBetaScene.HollowCourt.Value.Source;
        var cells = new Dictionary<string, GridPosition> { ["hooded_assassin"] = AssassinCell, ["nigel"] = NigelCell };
        return new(data with
        {
            RequireDeploymentSpawns = false,
            Elements = data.Elements.Where(e => e.Kind != "Fixture" || cells.ContainsKey(e.Id)).Select(e =>
            {
                if (e.Kind != "Fixture") return e;
                var p = data.Board.CellCenter(cells[e.Id]);
                return e with { X = p.X, Z = p.Z };
            }).ToArray()
        });
    }

    private static MobaHotseatSession Match(int roll = 0) => new(Layout(), 1, new Rolls(roll), timerConfiguration: new(false, 30),
        economySettings: new EconomySettings { StartingGold = 300 }, pauseForShop: true, placementRandom: new FirstIndex());

    [Fact]
    public void TheSceneLayoutIsValidAndHoldsOnlyTheTwoDuellists()
    {
        var layout = Layout();
        Assert.Empty(layout.Validate());
        Assert.Equal(new[] { "hooded_assassin", "nigel" }, layout.Fixtures.Select(f => f.CharacterId).OrderBy(id => id));
        Assert.Equal(3, AssassinCell.ManhattanDistanceTo(NigelCell));
    }

    [Fact]
    public void TheAssassinIsFastEnoughToStrikeNigelTwice()
    {
        var s = Match();
        Assert.Equal(BattlefieldOutcome.Completed, s.Select("hooded_assassin").Outcome);
        var move = s.MoveTo(new GridPosition(15, 13));
        s.AcknowledgeVisualMovement(move.RequestId, new GridPosition(15, 13));
        s.BeginAttackTargeting();
        var forecast = s.PreviewAttack("nigel");
        Assert.True(forecast.CanExecute, forecast.Reason);
        Assert.Equal(2, forecast.Strikes.Count(k => k.ActorId == "hooded_assassin"));
    }

    [Fact]
    public void BothUnitsFightThenTheShopOpensAndPurchasesCarryIntoRoundTwo()
    {
        var s = Match();
        Assert.Equal(300, s.Economy.Gold(1));

        // Blue: the Assassin steps in and attacks.
        s.Select("hooded_assassin");
        var move = s.MoveTo(new GridPosition(15, 13));
        Assert.Equal(MovementOutcome.Completed, move.Outcome);
        s.AcknowledgeVisualMovement(move.RequestId, new GridPosition(15, 13));
        s.BeginAttackTargeting();
        Assert.Equal(BattlefieldOutcome.Completed, s.ExecuteBasicAttack("blue-1", "nigel").Outcome);
        Assert.Equal(310, s.Economy.Gold(1));
        Assert.False(s.ShopOpen);

        // Red: Nigel answers.
        s.Select("nigel");
        s.BeginAttackTargeting();
        Assert.Equal(BattlefieldOutcome.Completed, s.ExecuteBasicAttack("red-1", "hooded_assassin").Outcome);

        // Both have acted: the round ends and the shop opens, Blue first. Home income is paid.
        Assert.True(s.ShopOpen);
        Assert.Equal(1, s.ShoppingTeam);
        Assert.Equal(300 + 10 + 35, s.Economy.Gold(1)); // Engagement plus home income.
        Assert.Equal(300 + 10 + 35, s.Economy.Gold(2));

        int swordPower = s.Loadout("hooded_assassin").Power;
        Assert.Equal(BattlefieldOutcome.Completed, s.ShopBuyWeapon("hooded_assassin").Outcome);
        Assert.Equal("Sword 1", s.WeaponName("hooded_assassin"));
        s.FinishShopping();

        int strength = s.Characters["nigel"].BaseStats.Strength;
        Assert.Equal(BattlefieldOutcome.Completed, s.ShopBuyStat("nigel", StatUpgradeKind.Strength).Outcome);
        Assert.True(s.ShopOffers(2).Single(u => u.Id == "nigel").StatBoughtThisRound);
        Assert.Equal(BattlefieldOutcome.Rejected, s.ShopBuyStat("nigel", StatUpgradeKind.Defense).Outcome); // One per round.
        s.FinishShopping();

        Assert.False(s.ShopOpen);
        Assert.Equal(2, s.Round);
        Assert.Equal(swordPower + 2, s.Loadout("hooded_assassin").Power);
        Assert.Equal(strength + 2, s.Characters["nigel"].BaseStats.Strength);
        Assert.Equal(345 - 60, s.Economy.Gold(1)); // Sword 1.
        Assert.Equal(345 - 90, s.Economy.Gold(2)); // Might Band.
        Assert.True(s.CanSelect("hooded_assassin"));
    }

    [Fact]
    public void IfNigelFallsRedCanBuyHimBackInTheShop()
    {
        var s = Match();
        Assert.True(s.Economy.BuyWeaponUpgrade(s.Characters["nigel"], 1).Succeeded); // Axe 1, so his death drops 60 gold.
        var nigel = s.Characters["nigel"];
        nigel.TakeDamage(nigel.CurrentHealth - 1);
        s.Select("hooded_assassin");
        var move = s.MoveTo(new GridPosition(15, 13));
        s.AcknowledgeVisualMovement(move.RequestId, new GridPosition(15, 13));
        s.BeginAttackTargeting();
        Assert.True(s.ExecuteBasicAttack("kill", "nigel").Combat!.DefenderDefeated);

        // Red has nobody left to act, so the round ends at once and the shop opens.
        Assert.True(s.ShopOpen);
        Assert.Equal(300 + 10 + 20 + 35, s.Economy.Gold(1)); // Engagement, kill, home.
        var pile = Assert.Single(s.Economy.Piles);
        Assert.Equal((NigelCell, 60), (pile.Cell, pile.Value));
        Assert.Equal(40 + 10 * 2, s.ShopOffers(2).Single(u => u.Id == "nigel").BuybackPrice);
        s.FinishShopping();
        Assert.Equal(BattlefieldOutcome.Completed, s.ShopBuyBack("nigel").Outcome);
        s.FinishShopping();
        Assert.False(nigel.IsDefeated);
        Assert.Equal(NigelCell, nigel.TacticalPosition);

        // Nigel's start tile is his own pile: he is placed on it, but only ending a move there collects it.
        Assert.Single(s.Economy.Piles);
    }
}
