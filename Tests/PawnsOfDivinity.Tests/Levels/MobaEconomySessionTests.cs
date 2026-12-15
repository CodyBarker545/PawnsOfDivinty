using PawnsOfDivinity.Core.Abilities;
using PawnsOfDivinity.Core.Combat;
using PawnsOfDivinity.Core.Economy;
using PawnsOfDivinity.Core.Equipment;
using PawnsOfDivinity.Core.Turns;
using PawnsOfDivinity.Gameplay;
using PawnsOfDivinity.Gameplay.Levels;
using Xunit;

namespace PawnsOfDivinity.Tests.Levels;

/// <summary>Gold income, loot piles, the between-round shop and buyback in a real hotseat match.</summary>
public class MobaEconomySessionTests
{
    private sealed class Rolls(int value) : IRandomRollProvider { public int NextRoll() => value; }
    private sealed class FirstIndex : IRandomIndexProvider { public int NextIndex(int exclusiveMaximum) => 0; }
    private static MobaBetaLayout Map => AuthoredBetaScene.HollowCourt.Value;

    /// <summary>DEV balance v1.0 with an empty starting treasury, so each test counts every coin it earns.</summary>
    private static readonly EconomySettings V1NoStart = EconomySettings.Default with { StartingGold = 0 };

    private static MobaHotseatSession Match(bool shop = true, int roll = 0, EconomySettings? economy = null)
        => new(Map, 1, new Rolls(roll), timerConfiguration: new(false, 30), economySettings: economy ?? V1NoStart, pauseForShop: shop, placementRandom: new FirstIndex());

    private static bool Open(MobaHotseatSession s, GridPosition c) => s.MovementMap.IsValidPosition(c) == true && !s.MovementMap.IsOccupied(c)
        && !Map.Objective.Contains(c) && !Map.Castles.Any(k => k.Footprint.Contains(c));

    /// <summary>A free tile whose four neighbours are free too, away from every castle and the centre.</summary>
    private static GridPosition Clearing(MobaHotseatSession s, int skip = 0) => Map.Board.Cells
        .Where(c => Open(s, c) && new[] { new GridPosition(c.X - 1, c.Y), new GridPosition(c.X + 1, c.Y), new GridPosition(c.X, c.Y - 1), new GridPosition(c.X, c.Y + 1) }.All(n => Open(s, n)))
        .OrderBy(c => Math.Abs(c.X - 14) + Math.Abs(c.Y - 10)).Skip(skip).First();

    private static void Walk(MobaHotseatSession s, string id, GridPosition from, GridPosition to)
    {
        s.Characters[id].SetTacticalPosition(from);
        Assert.Equal(BattlefieldOutcome.Completed, s.Select(id).Outcome);
        var move = s.MoveTo(to);
        Assert.Equal(MovementOutcome.Completed, move.Outcome);
        s.AcknowledgeVisualMovement(move.RequestId, to);
        s.EndSelectedActivation();
    }

    private static void Pass(MobaHotseatSession s)
    {
        s.Select(s.Characters.Values.First(c => s.CanSelect(c.Id)).Id);
        s.EndSelectedActivation();
    }

    private static void FinishRound(MobaHotseatSession s)
    {
        for (int round = s.Round; s.Round == round && !s.ShopOpen && !s.Victory.IsFinished;) Pass(s);
    }

    /// <summary>Blue's Assassin attacks Red's Nigel on the tile north of it.</summary>
    private static BattlefieldAttackResult Strike(MobaHotseatSession s, GridPosition nigelCell)
    {
        s.Characters["hooded_assassin"].SetTacticalPosition(new(nigelCell.X, nigelCell.Y - 1));
        s.Characters["nigel"].SetTacticalPosition(nigelCell);
        s.Select("hooded_assassin");
        s.BeginAttackTargeting();
        var result = s.ExecuteBasicAttack("strike-" + Guid.NewGuid().ToString("N"), "nigel");
        Assert.Equal(BattlefieldOutcome.Completed, result.Outcome);
        return result;
    }

    private static void ArmNigel(MobaHotseatSession s, int tiers)
    {
        s.Economy.Earn(2, 1000, 1, "test");
        for (int i = 0; i < tiers; i++) Assert.True(s.Economy.BuyWeaponUpgrade(s.Characters["nigel"], 1).Succeeded);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(99)]
    public void StartingAFightPaysTheAttackerHitOrMiss(int roll)
    {
        var s = Match(roll: roll);
        Strike(s, Clearing(s));
        Assert.Equal(10, s.Economy.Gold(1));
        Assert.Equal(0, s.Economy.Gold(2)); // A counter is not starting a fight.
    }

    [Fact]
    public void AKillPaysKillGoldAndTheWeaponFallsAsAPileWorthItsPrice()
    {
        var s = Match();
        int startingPower = s.Loadout("nigel").Power;
        ArmNigel(s, 1);
        Assert.Equal(startingPower + 2, s.Loadout("nigel").Power);
        var nigel = s.Characters["nigel"];
        nigel.TakeDamage(nigel.CurrentHealth - 1);
        var cell = Clearing(s);
        Assert.True(Strike(s, cell).Combat!.DefenderDefeated);
        Assert.Equal(10 + 20, s.Economy.Gold(1));
        var pile = Assert.Single(s.Economy.Piles);
        Assert.Equal((cell, 2, 60), (pile.Cell, pile.OwnerTeamId, pile.Value));
        Assert.Equal(0, s.Economy.WeaponTierOf("nigel"));
        Assert.Equal(startingPower, s.Loadout("nigel").Power);
    }

    [Fact]
    public void EnemyEndingAMoveOnThePileGetsHalf()
    {
        var s = Match();
        ArmNigel(s, 2);
        var nigel = s.Characters["nigel"];
        nigel.TakeDamage(nigel.CurrentHealth - 1);
        var cell = Clearing(s);
        Strike(s, cell);
        Pass(s); // Red's turn.
        int before = s.Economy.Gold(1);
        Walk(s, "gentle_guardian", new(cell.X + 1, cell.Y), cell);
        Assert.Equal(before + 75, s.Economy.Gold(1));
        Assert.Empty(s.Economy.Piles);
    }

    [Fact]
    public void TheFallenUnitsTeamRecoversFullValue()
    {
        var s = Match();
        ArmNigel(s, 2);
        var nigel = s.Characters["nigel"];
        nigel.TakeDamage(nigel.CurrentHealth - 1);
        var cell = Clearing(s);
        Strike(s, cell);
        int before = s.Economy.Gold(2);
        Walk(s, "red_hooded_assassin", new(cell.X + 1, cell.Y), cell);
        Assert.Equal(before + 150, s.Economy.Gold(2));
    }

    [Fact]
    public void WalkingThroughAPileDoesNotCollectIt()
    {
        var s = Match();
        ArmNigel(s, 1);
        var nigel = s.Characters["nigel"];
        nigel.TakeDamage(nigel.CurrentHealth - 1);
        var cell = Clearing(s);
        Strike(s, cell);
        int before = s.Economy.Gold(2);
        Walk(s, "red_hooded_assassin", new(cell.X - 1, cell.Y), new(cell.X + 1, cell.Y));
        Assert.Equal(before, s.Economy.Gold(2));
        Assert.Single(s.Economy.Piles);
    }

    [Fact]
    public void UncollectedLootIsLostAtTheEndOfTheFollowingRound()
    {
        var s = Match(shop: false);
        ArmNigel(s, 1);
        var nigel = s.Characters["nigel"];
        nigel.TakeDamage(nigel.CurrentHealth - 1);
        Strike(s, Clearing(s));
        FinishRound(s);
        Assert.Single(s.Economy.Piles);
        FinishRound(s);
        Assert.Empty(s.Economy.Piles);
    }

    [Fact]
    public void EachTeamEarnsBaseIncomeFromItsHomeCastle()
    {
        var s = Match(shop: false);
        FinishRound(s); // Forward forts start neutral, so only the home castles pay.
        Assert.Equal(35, s.Economy.Gold(1));
        Assert.Equal(35, s.Economy.Gold(2));
        FinishRound(s);
        Assert.Equal(70, s.Economy.Gold(1));
    }

    [Fact]
    public void AnEnemyInTheHomeCastleStopsItsBaseIncome()
    {
        var s = Match(shop: false);
        var redHome = Map.Castles.Single(c => c.IsHome && c.InitialTeamId == 2);
        var (inside, door) = EntryInto(s, redHome.CaptureCells);
        Walk(s, "hooded_assassin", door, inside);
        var zone = s.Control.Castle(redHome.Id);
        Assert.True(zone.Contested || zone.OccupyingTeamId == 1); // Red's own units may still be inside.
        Assert.Equal(2, zone.OwnerTeamId); // Home castles cannot be captured.
        FinishRound(s);
        Assert.Equal(0, s.Economy.Gold(2));
        Assert.Equal(35, s.Economy.Gold(1));
    }

    [Fact]
    public void TakingTheEnemyFortAndTheCentreChangesWhoIsPaid()
    {
        var s = Match(shop: false);
        var redFort = Map.Castles.Single(c => c.Id == "red_forward");
        var (fortCell, fortDoor) = EntryInto(s, redFort.CaptureCells);
        Walk(s, "hooded_assassin", fortDoor, fortCell);
        Assert.Equal(1, s.Control.Castle("red_forward").OwnerTeamId);
        var (centreCell, centreDoor) = EntryInto(s, Map.Objective);
        Walk(s, "nigel", centreDoor, centreCell);
        Assert.Equal(2, s.Control.Objective.OwnerTeamId);
        FinishRound(s);
        Assert.Equal(35 + 15, s.Economy.Gold(1)); // Home plus one fort.
        Assert.Equal(35 + 30, s.Economy.Gold(2)); // Home plus the centre, worth double a fort.
        FinishRound(s);
        Assert.Equal(100, s.Economy.Gold(1)); // Held territory pays again every round.
        Assert.Equal(130, s.Economy.Gold(2));
    }

    private static (GridPosition Inside, GridPosition Door) EntryInto(MobaHotseatSession s, IReadOnlySet<GridPosition> zone)
    {
        foreach (var inside in zone.OrderBy(c => c.Y).ThenBy(c => c.X))
            foreach (var door in new[] { new GridPosition(inside.X - 1, inside.Y), new GridPosition(inside.X + 1, inside.Y), new GridPosition(inside.X, inside.Y - 1), new GridPosition(inside.X, inside.Y + 1) })
                if (!zone.Contains(door) && s.MovementMap.IsValidPosition(door) == true && !s.MovementMap.IsOccupied(door)
                    && s.MovementMap.IsValidPosition(inside) == true && !s.MovementMap.IsOccupied(inside)
                    && !Map.Castles.Any(c => c.CaptureCells.Contains(door)) && !Map.Objective.Contains(door))
                    return (inside, door);
        throw new InvalidOperationException("No open entry into the zone.");
    }

    [Fact]
    public void WithoutTheShopPauseRoundsFlowAsBefore()
    {
        var s = Match(shop: false);
        FinishRound(s);
        Assert.False(s.ShopOpen);
        Assert.Equal(2, s.Round);
        Assert.Equal(RoundPhase.AlternatingActivations, s.Lifecycle.CurrentPhase);
    }

    [Fact]
    public void TheShopOpensAfterEachRoundAndBothTeamsTakeATurn()
    {
        var s = Match();
        Assert.False(s.ShopOpen); // Not before round 1.
        FinishRound(s);
        Assert.True(s.ShopOpen);
        Assert.Equal(2, s.Round);
        Assert.Equal(RoundPhase.Shop, s.Lifecycle.CurrentPhase);
        Assert.Equal(1, s.ShoppingTeam);
        Assert.False(s.CanSelect("hooded_assassin"));
        Assert.Equal(BattlefieldOutcome.Rejected, s.ShopBuyWeapon("nigel").Outcome); // Red waits its turn.
        Assert.Equal(BattlefieldOutcome.Completed, s.FinishShopping().Outcome);
        Assert.Equal(2, s.ShoppingTeam);
        Assert.Equal(BattlefieldOutcome.Completed, s.FinishShopping().Outcome);
        Assert.False(s.ShopOpen);
        Assert.Equal(RoundPhase.AlternatingActivations, s.Lifecycle.CurrentPhase);
        Assert.True(s.CanSelect("hooded_assassin"));
        Assert.Equal(BattlefieldOutcome.Rejected, s.FinishShopping().Outcome);
    }

    [Fact]
    public void ABoughtWeaponRaisesTheAttackPowerUsedInCombat()
    {
        int? Forecast(bool buy)
        {
            var s = Match();
            s.Economy.Earn(1, 200, 1, "test");
            FinishRound(s);
            if (buy) Assert.Equal(BattlefieldOutcome.Completed, s.ShopBuyWeapon("hooded_assassin").Outcome);
            s.FinishShopping(); s.FinishShopping();
            var cell = Clearing(s);
            s.Characters["hooded_assassin"].SetTacticalPosition(new(cell.X, cell.Y - 1));
            s.Characters["nigel"].SetTacticalPosition(cell);
            s.Select("hooded_assassin");
            s.BeginAttackTargeting();
            return s.PreviewAttack("nigel").EstimatedOpeningDamage;
        }
        Assert.Equal(Forecast(false) + 2, Forecast(true));

        var shop = Match();
        shop.Economy.Earn(1, 200, 1, "test");
        FinishRound(shop);
        int power = shop.Loadout("hooded_assassin").Power;
        shop.ShopBuyWeapon("hooded_assassin");
        Assert.Equal(power + 2, shop.Loadout("hooded_assassin").Power);
        Assert.Equal("Sword 1", shop.WeaponName("hooded_assassin"));
        Assert.Equal(200 + 35 - 60, shop.Economy.Gold(1)); // Grant, home income, Sword 1.
    }

    [Fact]
    public void StatItemsStayThroughDeathAndBuybackButTheWeaponDoesNot()
    {
        var s = Match();
        s.Economy.Earn(2, 1000, 1, "test");
        FinishRound(s);
        s.FinishShopping();
        var nigel = s.Characters["nigel"];
        int strength = nigel.BaseStats.Strength;
        Assert.Equal(BattlefieldOutcome.Completed, s.ShopBuyStat("nigel", StatUpgradeKind.Strength).Outcome);
        Assert.Equal(BattlefieldOutcome.Completed, s.ShopBuyWeapon("nigel").Outcome);
        s.FinishShopping();
        nigel.TakeDamage(nigel.CurrentHealth - 1);
        var cell = Clearing(s);
        Strike(s, cell);
        Assert.True(nigel.IsDefeated);
        FinishRound(s);
        s.FinishShopping();
        var offer = s.ShopOffers(2).Single(u => u.Id == "nigel");
        Assert.True(offer.Defeated);
        Assert.Equal(40 + 10 * 3, offer.BuybackPrice); // Round 3.
        Assert.Equal(BattlefieldOutcome.Completed, s.ShopBuyBack("nigel").Outcome);
        Assert.True(s.ShopOffers(2).Single(u => u.Id == "nigel").ReturningThisRound);
        s.FinishShopping();
        Assert.False(nigel.IsDefeated);
        Assert.Equal(nigel.BaseStats.MaxHealth, nigel.CurrentHealth);
        Assert.Equal(strength + 2, nigel.BaseStats.Strength);
        Assert.Equal(0, s.Economy.WeaponTierOf("nigel"));
        Assert.Equal(Map.Fixtures.Single(f => f.CharacterId == "nigel").Cell, nigel.TacticalPosition);
        Assert.Contains("nigel", s.LastRespawned);
        Assert.True(nigel.CanAct);
    }

    [Fact]
    public void ABoughtBackUnitTakesTheNearestFreeDeploymentTileWhenItsStartIsTaken()
    {
        var s = Match();
        s.Economy.Earn(2, 500, 1, "test");
        var nigel = s.Characters["nigel"];
        var start = Map.Fixtures.Single(f => f.CharacterId == "nigel").Cell;
        nigel.TakeDamage(999);
        FinishRound(s);
        s.FinishShopping();
        s.ShopBuyBack("nigel");
        s.Characters["red_gentle_guardian"].SetTacticalPosition(start);
        s.FinishShopping();
        var zone = s.DeploymentZone(nigel)!;
        Assert.NotEqual(start, nigel.TacticalPosition);
        Assert.Contains(nigel.TacticalPosition!.Value, zone);
        long nearest = zone.Where(c => s.MovementMap.IsValidPosition(c) == true && (c == nigel.TacticalPosition || !s.MovementMap.IsOccupied(c)))
            .Min(c => c.ManhattanDistanceTo(start));
        Assert.Equal(nearest, nigel.TacticalPosition!.Value.ManhattanDistanceTo(start));
    }

    [Fact]
    public void AUnitBoughtBackIsWorthVictoryPointsAndGoldAgain()
    {
        var s = Match();
        s.Economy.Earn(2, 500, 1, "test");
        var nigel = s.Characters["nigel"];
        nigel.TakeDamage(nigel.CurrentHealth - 1);
        Strike(s, Clearing(s));
        FinishRound(s);
        int vp = s.Victory.BlueVP;
        s.FinishShopping(); s.ShopBuyBack("nigel"); s.FinishShopping();
        nigel.TakeDamage(nigel.CurrentHealth - 1);
        int gold = s.Economy.Gold(1);
        Strike(s, Clearing(s, 1));
        Assert.Equal(gold + 10 + 20, s.Economy.Gold(1));
        FinishRound(s);
        Assert.True(s.Victory.BlueVP >= vp + 1);
    }

    [Fact]
    public void ShopOffersListPricesFromTheEconomy()
    {
        var s = Match();
        FinishRound(s);
        var row = s.ShopOffers(1).Single(u => u.Id == "hooded_assassin");
        Assert.Equal("Starting sword", row.Weapon);
        Assert.Equal("Sword 1 (+2 Power)", row.NextWeapon);
        Assert.Equal(60, row.NextWeaponPrice);
        Assert.Null(row.BuybackPrice);
        Assert.Equal(60, row.Stats.Single(x => x.Kind == StatUpgradeKind.MaxHealth).Price);
        Assert.Equal(100, row.Stats.Single(x => x.Kind == StatUpgradeKind.Speed).Price);
        Assert.Equal(s.Economy.Settings.StatOffers.Count, row.Stats.Count);
    }

    [Fact]
    public void ResetStartsAFreshEconomyWithTheSameSettings()
    {
        var s = Match();
        s.Economy.Earn(1, 300, 1, "test");
        var fresh = s.CreateResetSession(new Rolls(0));
        Assert.Equal(fresh.Economy.Settings.StartingGold, fresh.Economy.Gold(1));
        Assert.True(fresh.PauseForShop);
        Assert.Same(s.Economy.Settings, fresh.Economy.Settings);
    }

    [Fact]
    public void ADefaultMatchStartsBothTeamsWithTheV1Treasury()
    {
        var s = new MobaHotseatSession(Map, 1, new Rolls(0), timerConfiguration: new(false, 30));
        Assert.Equal(50, s.Economy.Gold(1));
        Assert.Equal(50, s.Economy.Gold(2));
        Assert.Equal(2, s.Economy.Ledger.Count(e => e.Source == GoldSource.Starting));
        FinishRound(s);
        Assert.Equal(2, s.Economy.Ledger.Count(e => e.Source == GoldSource.Starting)); // Awarded once, not per round.
    }

    [Fact]
    public void PreviewingAnAttackPaysNothing()
    {
        var s = Match();
        var cell = Clearing(s);
        s.Characters["hooded_assassin"].SetTacticalPosition(new(cell.X, cell.Y - 1));
        s.Characters["nigel"].SetTacticalPosition(cell);
        s.Select("hooded_assassin");
        s.BeginAttackTargeting();
        s.PreviewAttack("nigel");
        s.PreviewAttack("nigel");
        Assert.Equal(0, s.Economy.Gold(1));
        Assert.Empty(s.Economy.Ledger);
    }

    [Fact]
    public void NoShopOpensOnceTheMatchIsWon()
    {
        var s = new MobaHotseatSession(Map, 1, new Rolls(0), timerConfiguration: new(false, 30),
            scoringProfile: DevelopmentScoringProfile.Default with { CentralHoldPoints = DevelopmentScoringProfile.VictoryThreshold },
            economySettings: V1NoStart, pauseForShop: true, placementRandom: new FirstIndex());
        var (centreCell, centreDoor) = EntryInto(s, Map.Objective);
        Walk(s, "hooded_assassin", centreDoor, centreCell);
        FinishRound(s);
        Assert.True(s.Victory.IsFinished);
        Assert.Equal(1, s.Victory.WinnerTeamId);
        Assert.False(s.ShopOpen);
        Assert.NotEqual(RoundPhase.Shop, s.Lifecycle.CurrentPhase);
        Assert.Equal(35 + 30, s.Economy.Gold(1)); // The final round still pays (for the report), but there is nothing to spend it on.
        var summary = s.EconomySummary();
        Assert.True(summary.Finished);
        Assert.Equal(1, summary.WinnerTeamId);
        Assert.Equal(1, summary.RoundsPlayed);
    }

    [Fact]
    public void EachSettledRoundIsRecordedForTheEconomyReport()
    {
        var s = Match(shop: false);
        FinishRound(s);
        FinishRound(s);
        Assert.Equal(new[] { 1, 2 }, s.EconomyRounds.Select(r => r.Round));
        var rows = s.EconomyReportRows();
        var blueTwo = rows.Single(r => r.TeamId == 1 && r.Round == 2);
        Assert.Equal((35, 35, 70), (blueTwo.StartingTreasury, blueTwo.HomeIncome, blueTwo.EndingTreasury));
        Assert.Equal(s.Characters.Values.Count(c => c.TeamId == 1 && !c.IsDefeated), blueTwo.ChampionsAlive);
    }
}
