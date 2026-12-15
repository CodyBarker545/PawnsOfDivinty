using PawnsOfDivinity.Core.Abilities;
using PawnsOfDivinity.Core.Characters;
using PawnsOfDivinity.Core.Combat;
using PawnsOfDivinity.Core.Economy;
using Xunit;

namespace PawnsOfDivinity.Tests.Economy;

/// <summary>DEV economy balance v1.0 (GAME_DESIGN §9): rules and default values of the pure economy core.</summary>
public class MatchEconomyTests
{
    private static Character Unit(string definition = "nigel", int team = 1, string? id = null)
    {
        var unit = CharacterFactory.Create(CharacterRegistry.GetCharacter(definition)!, id ?? $"{definition}_{team}", team);
        unit.SetTacticalPosition(new(5, 5));
        return unit;
    }

    /// <summary>v1.0 prices and income with an empty starting treasury, so each test controls every coin.</summary>
    private static MatchEconomy Bare() => new(EconomySettings.Default with { StartingGold = 0 });

    private static MatchEconomy Rich(int gold = 1000)
    {
        var economy = Bare();
        economy.Earn(1, gold, 1, "test");
        economy.Earn(2, gold, 1, "test");
        return economy;
    }

    // ---- Defaults ---------------------------------------------------------------------------------------------

    [Fact]
    public void BalanceV1DefaultsMatchTheDesign()
    {
        var s = EconomySettings.Default;
        Assert.Equal((50, 35, 10, 20, 15, 30), (s.StartingGold, s.HomeCastleIncome, s.EngageGold, s.KillGold, s.ForwardCastleIncome, s.CentreIncome));
        Assert.Equal((100, 50, 1), (s.AllyRecoveryPercent, s.EnemyRecoveryPercent, s.LootExtraRounds));
        Assert.Equal(new[] { new WeaponTier(0, 0, 0), new WeaponTier(1, 2, 60), new WeaponTier(2, 4, 150), new WeaponTier(3, 6, 280) }, s.WeaponTiers);
        Assert.Equal((40, 10, 50), (s.BuybackBase, s.BuybackPerRound, s.RepeatPricePercent));
        Assert.False(s.OpenShopBeforeFirstRound);
        Assert.Equal(new[]
        {
            new StatUpgradeOffer(StatUpgradeKind.MaxHealth, "Vigor Charm", 6, 60, 3),
            new StatUpgradeOffer(StatUpgradeKind.Strength, "Might Band", 2, 90, 3),
            new StatUpgradeOffer(StatUpgradeKind.Intelligence, "Arcane Sigil", 2, 90, 3),
            new StatUpgradeOffer(StatUpgradeKind.Defense, "Iron Plate", 2, 80, 3),
            new StatUpgradeOffer(StatUpgradeKind.Resistance, "Warding Veil", 2, 70, 3),
            new StatUpgradeOffer(StatUpgradeKind.Wisdom, "Sage's Bead", 2, 60, 3),
            new StatUpgradeOffer(StatUpgradeKind.Speed, "Swift Boots", 3, 100, 3),
        }, s.StatOffers);
    }

    // ---- Starting treasury and ledger ---------------------------------------------------------------------------

    [Fact]
    public void EachTeamStartsWithFiftyGoldAwardedOnceAsARoundZeroLedgerEvent()
    {
        var economy = new MatchEconomy();
        Assert.Equal(50, economy.Gold(1));
        Assert.Equal(50, economy.Gold(2));
        Assert.Equal(new[]
        {
            new GoldEvent(0, 1, 50, "Starting treasury", GoldSource.Starting),
            new GoldEvent(0, 2, 50, "Starting treasury", GoldSource.Starting),
        }, economy.Ledger);
        Assert.Throws<ArgumentOutOfRangeException>(() => economy.Gold(3));
    }

    [Fact]
    public void EveryChangeIsLedgeredWithItsSource()
    {
        var economy = new MatchEconomy(new EconomySettings { StartingGold = 30 });
        economy.RecordEngagement(Unit(), 1);
        Assert.Equal(40, economy.Gold(1));
        Assert.Equal(new GoldEvent(1, 1, 10, "Nigel started a fight", GoldSource.Engagement), economy.Ledger.Last());
        Assert.Throws<ArgumentOutOfRangeException>(() => economy.Earn(1, -5, 1, "bad"));
    }

    [Fact]
    public void TeamTreasuriesAreIndependent()
    {
        var economy = new MatchEconomy();
        economy.RecordEngagement(Unit(team: 2), 1);
        economy.RecordKill(2, Unit(team: 1), 1);
        Assert.Equal(50, economy.Gold(1));
        Assert.Equal(50 + 10 + 20, economy.Gold(2));
    }

    // ---- Income sources -----------------------------------------------------------------------------------------

    [Fact]
    public void EngagementPaysTenAndKillPaysTwentyToTheCreditedTeam()
    {
        var economy = Bare();
        economy.RecordEngagement(Unit(team: 1), 1);
        economy.RecordKill(2, Unit(team: 1), 4);
        Assert.Equal(10, economy.Gold(1));
        Assert.Equal(20, economy.Gold(2));
        Assert.Equal(new[] { GoldSource.Engagement, GoldSource.Kill }, economy.Ledger.Select(e => e.Source));
    }

    [Fact]
    public void AHeldHomeCastlePaysThirtyFive()
    {
        var economy = Bare();
        Assert.Equal(35, economy.RecordRoundIncome(1, 0, false, 2, holdsHome: true));
        Assert.Equal(0, economy.RecordRoundIncome(2, 0, false, 2, holdsHome: false)); // Denied: an enemy stands inside.
        Assert.Equal(GoldSource.HomeCastle, economy.Ledger.Last().Source);
    }

    [Theory]
    [InlineData(0, false, 0)]
    [InlineData(1, false, 15)]
    [InlineData(2, false, 30)]
    [InlineData(0, true, 30)]
    [InlineData(2, true, 60)]
    public void TerritoryPaysFifteenPerFortAndDoubleForTheCentre(int castles, bool centre, int expected)
    {
        var economy = Bare();
        Assert.Equal(expected, economy.RecordRoundIncome(2, castles, centre, 3));
        Assert.Equal(expected, economy.Gold(2));
        Assert.Equal(0, economy.Gold(1));
    }

    [Fact]
    public void SimultaneousSourcesAddUpAndEachIsLedgeredSeparately()
    {
        var economy = Bare();
        Assert.Equal(35 + 30 + 30, economy.RecordRoundIncome(1, 2, true, 3, holdsHome: true));
        Assert.Equal(new[] { (GoldSource.HomeCastle, 35), (GoldSource.ForwardCastle, 30), (GoldSource.Centre, 30) },
            economy.Ledger.Select(e => (e.Source, e.Amount)));
    }

    [Fact]
    public void CentreIncomeStaysDoubleAFortWhenTheFortValueChanges()
    {
        var economy = new MatchEconomy(EconomySettings.Default with { StartingGold = 0, ForwardCastleIncome = 25 });
        Assert.Equal(50, economy.RecordRoundIncome(1, 0, true, 1));
    }

    // ---- Weapons ------------------------------------------------------------------------------------------------

    [Fact]
    public void WeaponUpgradesChargeOnlyTheDifferenceAndPowerIsTheTierTotal()
    {
        var economy = Rich(280);
        var unit = Unit();
        Assert.Equal(0, economy.WeaponPowerBonus(unit.Id));
        Assert.Equal(60, economy.WeaponUpgradePrice(unit.Id));
        Assert.True(economy.BuyWeaponUpgrade(unit, 2).Succeeded);
        Assert.Equal((2, 60), (economy.WeaponPowerBonus(unit.Id), economy.WeaponValue(unit.Id)));
        Assert.Equal(90, economy.WeaponUpgradePrice(unit.Id));
        Assert.True(economy.BuyWeaponUpgrade(unit, 2).Succeeded);
        Assert.Equal((4, 150), (economy.WeaponPowerBonus(unit.Id), economy.WeaponValue(unit.Id)));
        Assert.Equal(130, economy.WeaponUpgradePrice(unit.Id));
        Assert.True(economy.BuyWeaponUpgrade(unit, 2).Succeeded);
        Assert.Equal(6, economy.WeaponPowerBonus(unit.Id)); // +6 total, not 2+4+6.
        Assert.Equal(280, economy.WeaponValue(unit.Id));
        Assert.Equal(0, economy.Gold(1));
        Assert.Null(economy.WeaponUpgradePrice(unit.Id));
        Assert.False(economy.BuyWeaponUpgrade(unit, 2).Succeeded);
        Assert.Equal(3, economy.HighestWeaponTier(1));
        Assert.Equal(0, economy.HighestWeaponTier(2));
    }

    [Fact]
    public void PurchasesNeedEnoughGoldAndChangeNothingWhenRefused()
    {
        var economy = Bare();
        economy.Earn(1, 59, 1, "test");
        var unit = Unit();
        var result = economy.BuyWeaponUpgrade(unit, 2);
        Assert.False(result.Succeeded);
        Assert.Equal("Needs 60 gold.", result.Reason);
        Assert.False(economy.BuyStat(unit, StatUpgradeKind.MaxHealth, 2).Succeeded);
        unit.TakeDamage(999);
        Assert.False(economy.BuyBack(unit, 2).Succeeded);
        Assert.Equal(59, economy.Gold(1));
        Assert.Equal(0, economy.WeaponTierOf(unit.Id));
        Assert.Single(economy.Ledger); // Only the test grant: a zero starting treasury records nothing.
    }

    [Theory]
    [InlineData(WeaponCategory.Sword, 2, "Sword 2")]
    [InlineData(WeaponCategory.Lance, 1, "Lance 1")]
    [InlineData(WeaponCategory.Axe, 3, "Axe 3")]
    [InlineData(WeaponCategory.Bow, 1, "Bow 1")]
    [InlineData(WeaponCategory.MagicScroll, 2, "Scroll 2")]
    [InlineData(WeaponCategory.Sword, 0, "Starting sword")]
    public void WeaponLinesAreNamedByCategoryAndTier(WeaponCategory category, int tier, string name)
        => Assert.Equal(name, MatchEconomy.WeaponName(category, tier));

    [Theory]
    [InlineData(1, 60, 30)]
    [InlineData(2, 150, 75)]
    [InlineData(3, 280, 140)]
    public void ADeathDropsTheFullWeaponValueAndAlliesRecoverAllEnemiesHalf(int tiers, int value, int enemyShare)
    {
        LootPile Drop(MatchEconomy e, string id)
        {
            var unit = Unit(team: 1, id: id);
            for (int i = 0; i < tiers; i++) Assert.True(e.BuyWeaponUpgrade(unit, 2).Succeeded);
            unit.TakeDamage(999);
            return e.HandleDefeat(unit, 3)!;
        }
        var allied = Rich();
        Assert.Equal(value, Drop(allied, "a").Value);
        int blue = allied.Gold(1);
        var recovered = allied.CollectAt(Unit("hooded_assassin", 1), 3).Single();
        Assert.Equal((value, true, GoldSource.AlliedLoot), (recovered.GoldPaid, recovered.RecoveredOwnGold, allied.Ledger.Last().Source));
        Assert.Equal(blue + value, allied.Gold(1));

        var enemy = Rich();
        Drop(enemy, "b");
        int red = enemy.Gold(2);
        var looted = enemy.CollectAt(Unit("hooded_assassin", 2), 4).Single();
        Assert.Equal((enemyShare, false, GoldSource.EnemyLoot), (looted.GoldPaid, looted.RecoveredOwnGold, enemy.Ledger.Last().Source));
        Assert.Equal(red + enemyShare, enemy.Gold(2));
        Assert.Empty(enemy.Piles);
    }

    [Fact]
    public void DeathDropsTheWholeWeaponValueOnceAndKeepsStats()
    {
        var economy = Rich();
        var unit = Unit();
        economy.BuyWeaponUpgrade(unit, 2);
        economy.BuyWeaponUpgrade(unit, 2);
        economy.BuyStat(unit, StatUpgradeKind.Strength, 2);
        int strength = unit.BaseStats.Strength;
        Assert.Null(economy.HandleDefeat(unit, 3)); // Alive: nothing happens.
        unit.TakeDamage(999);
        var pile = economy.HandleDefeat(unit, 3)!;
        Assert.Equal(new LootPile("loot-1", new GridPosition(5, 5), 1, 150, 3, unit.Id), pile);
        Assert.Null(economy.HandleDefeat(unit, 3));
        Assert.Single(economy.Piles);
        Assert.Equal(0, economy.WeaponTierOf(unit.Id));
        Assert.Equal(strength, unit.BaseStats.Strength);
    }

    [Fact]
    public void AStartingWeaponDropsNothing()
    {
        var economy = new MatchEconomy();
        var unit = Unit();
        unit.TakeDamage(999);
        Assert.Null(economy.HandleDefeat(unit, 2));
        Assert.Empty(economy.Piles);
    }

    private static (MatchEconomy Economy, LootPile Pile) FallenBlueUnitWithTierTwo()
    {
        var economy = Rich();
        var unit = Unit(team: 1, id: "fallen");
        economy.BuyWeaponUpgrade(unit, 2);
        economy.BuyWeaponUpgrade(unit, 2);
        unit.TakeDamage(999);
        return (economy, economy.HandleDefeat(unit, 3)!);
    }

    [Fact]
    public void EnemyShareRoundsDown()
    {
        var economy = new MatchEconomy(EconomySettings.Default with { StartingGold = 0, WeaponTiers = new[] { new WeaponTier(0, 0, 0), new WeaponTier(1, 2, 75) } });
        economy.Earn(1, 75, 1, "test");
        var unit = Unit(team: 1, id: "odd");
        economy.BuyWeaponUpgrade(unit, 2);
        unit.TakeDamage(999);
        economy.HandleDefeat(unit, 2);
        Assert.Equal(37, economy.CollectAt(Unit("hooded_assassin", 2), 2).Single().GoldPaid);
    }

    [Fact]
    public void OnlyALivingUnitOnTheTileCollects()
    {
        var (economy, _) = FallenBlueUnitWithTierTwo();
        var elsewhere = Unit("hooded_assassin", 2);
        elsewhere.SetTacticalPosition(new(5, 6));
        Assert.Empty(economy.CollectAt(elsewhere, 3));
        var dead = Unit("hooded_assassin", 2, "dead");
        dead.TakeDamage(999);
        Assert.Empty(economy.CollectAt(dead, 3));
        Assert.Single(economy.Piles);
    }

    [Fact]
    public void LootDroppedInARoundLastsThroughTheNextAndThenIsLost()
    {
        var (economy, pile) = FallenBlueUnitWithTierTwo();
        Assert.Equal(4, pile.LastRound(economy.Settings));
        Assert.Empty(economy.ExpireLoot(3));
        Assert.Single(economy.Piles);
        Assert.Equal(pile, economy.ExpireLoot(4).Single());
        Assert.Empty(economy.Piles);
        Assert.Empty(economy.CollectAt(Unit("hooded_assassin", 1), 5));
    }

    // ---- Permanent stat items -----------------------------------------------------------------------------------

    [Theory]
    [InlineData(StatUpgradeKind.MaxHealth, 60, 90, 120)]
    [InlineData(StatUpgradeKind.Wisdom, 60, 90, 120)]
    [InlineData(StatUpgradeKind.Resistance, 70, 105, 140)]
    [InlineData(StatUpgradeKind.Defense, 80, 120, 160)]
    [InlineData(StatUpgradeKind.Strength, 90, 135, 180)]
    [InlineData(StatUpgradeKind.Intelligence, 90, 135, 180)]
    [InlineData(StatUpgradeKind.Speed, 100, 150, 200)]
    public void EachCopyCostsFiftyPercentOfTheBaseMoreUpToThree(StatUpgradeKind kind, int first, int second, int third)
    {
        var economy = Rich();
        var unit = Unit();
        var paid = new List<int>();
        for (int round = 2; round <= 4; round++)
        {
            paid.Add(economy.StatPrice(unit.Id, kind)!.Value);
            Assert.True(economy.BuyStat(unit, kind, round).Succeeded);
        }
        Assert.Equal(new[] { first, second, third }, paid);
        Assert.Null(economy.StatPrice(unit.Id, kind));
        Assert.False(economy.BuyStat(unit, kind, 5).Succeeded);
        Assert.Equal(1000 - first - second - third, economy.Gold(1));
    }

    [Fact]
    public void ExtraMaxHealthArrivesAsHealth()
    {
        var economy = Rich();
        var unit = Unit();
        int hp = unit.BaseStats.MaxHealth;
        unit.TakeDamage(10);
        Assert.True(economy.BuyStat(unit, StatUpgradeKind.MaxHealth, 2).Succeeded);
        Assert.Equal(hp + 6, unit.BaseStats.MaxHealth);
        Assert.Equal(hp - 4, unit.CurrentHealth);
    }

    [Theory]
    [InlineData(StatUpgradeKind.Strength, 2)]
    [InlineData(StatUpgradeKind.Defense, 2)]
    [InlineData(StatUpgradeKind.Intelligence, 2)]
    [InlineData(StatUpgradeKind.Resistance, 2)]
    [InlineData(StatUpgradeKind.Wisdom, 2)]
    [InlineData(StatUpgradeKind.Speed, 3)]
    public void EachStatItemRaisesOnlyItsStat(StatUpgradeKind kind, int amount)
    {
        var economy = Rich();
        var unit = Unit();
        var before = unit.BaseStats;
        Assert.True(economy.BuyStat(unit, kind, 2).Succeeded);
        var after = unit.BaseStats;
        int[] Values(CharacterStats s) => new[] { s.MaxHealth, s.Strength, s.Defense, s.Intelligence, s.Resistance, s.Wisdom, s.Speed, s.Movement };
        var delta = Values(after).Zip(Values(before), (a, b) => a - b).ToArray();
        Assert.Equal(amount, delta[(int)kind]);
        Assert.Equal(amount, delta.Sum());
    }

    [Fact]
    public void EachUnitBuysAtMostOneStatItemPerRound()
    {
        var economy = Rich();
        var unit = Unit();
        var other = Unit(id: "other");
        Assert.True(economy.BuyStat(unit, StatUpgradeKind.Strength, 2).Succeeded);
        Assert.True(economy.BoughtStatThisRound(unit.Id, 2));
        var second = economy.BuyStat(unit, StatUpgradeKind.Defense, 2);
        Assert.False(second.Succeeded);
        Assert.Contains("this round", second.Reason);
        Assert.True(economy.BuyStat(other, StatUpgradeKind.Defense, 2).Succeeded); // The limit is per unit.
        Assert.True(economy.BuyWeaponUpgrade(unit, 2).Succeeded); // Weapons are not limited.
        Assert.False(economy.BoughtStatThisRound(unit.Id, 3));
        Assert.True(economy.BuyStat(unit, StatUpgradeKind.Defense, 3).Succeeded);
    }

    [Fact]
    public void PermanentStrengthAndIntelligenceCostMoreThanTheWeaponGivingTheSamePower()
    {
        var s = EconomySettings.Default;
        foreach (var kind in new[] { StatUpgradeKind.Strength, StatUpgradeKind.Intelligence })
        {
            var item = s.StatOffers.Single(o => o.Kind == kind);
            var weapon = s.WeaponTiers.Single(t => t.PowerBonus == item.Amount);
            Assert.True(item.BasePrice > weapon.TotalPrice);
        }
        Assert.Throws<ArgumentException>(() => new MatchEconomy(s with
        { StatOffers = new[] { new StatUpgradeOffer(StatUpgradeKind.Strength, "Cheap", 2, 60, 3) } }));
    }

    [Fact]
    public void MovementIsNotSoldInTheShop()
    {
        Assert.DoesNotContain(EconomySettings.Default.StatOffers, o => o.Name.Contains("Stride") || (int)o.Kind == 7);
        Assert.False(Enum.IsDefined(typeof(StatUpgradeKind), 7));
        Assert.Equal(7, EconomySettings.Default.StatOffers.Count);
    }

    // ---- Buyback ------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(1, 50)] [InlineData(2, 60)] [InlineData(3, 70)] [InlineData(4, 80)] [InlineData(5, 90)]
    [InlineData(6, 100)] [InlineData(7, 110)] [InlineData(8, 120)] [InlineData(9, 130)] [InlineData(10, 140)]
    public void BuybackCostsFortyPlusTenPerRound(int round, int price) => Assert.Equal(price, new MatchEconomy().BuybackPrice(round));

    [Fact]
    public void BuybackAppliesOnlyToTheDeadOnceAndNeverOverdraws()
    {
        var economy = Rich(200);
        var unit = Unit();
        Assert.False(economy.BuyBack(unit, 2).Succeeded); // Alive.
        unit.TakeDamage(999);
        Assert.False(economy.BuyWeaponUpgrade(unit, 2).Succeeded);
        Assert.True(economy.BuyBack(unit, 2).Succeeded);
        Assert.False(economy.BuyBack(unit, 2).Succeeded); // Duplicate.
        Assert.Equal(140, economy.Gold(1));
        Assert.Equal(GoldSource.Buyback, economy.Ledger.Last().Source);
        Assert.True(economy.IsBuybackPending(unit.Id));
        Assert.True(economy.BuyWeaponUpgrade(unit, 2).Succeeded); // Allowed once it is coming back.
        Assert.Throws<InvalidOperationException>(() => economy.CompleteBuyback(unit));
        unit.Revive();
        economy.CompleteBuyback(unit);
        Assert.False(economy.IsBuybackPending(unit.Id));
    }

    [Fact]
    public void ARevivedUnitDropsAgainOnItsNextDeath()
    {
        var economy = Rich();
        var unit = Unit();
        unit.TakeDamage(999);
        economy.HandleDefeat(unit, 2);
        economy.BuyBack(unit, 3);
        unit.Revive();
        economy.CompleteBuyback(unit);
        economy.BuyWeaponUpgrade(unit, 3);
        unit.TakeDamage(999);
        Assert.Equal(60, economy.HandleDefeat(unit, 3)!.Value);
    }

    [Fact]
    public void ReviveRestoresFullHealthAndClearsShield()
    {
        var unit = Unit();
        unit.SetShieldHP(4);
        Assert.Throws<InvalidOperationException>(unit.Revive);
        unit.TakeDamage(999);
        unit.Revive();
        Assert.False(unit.IsDefeated);
        Assert.Equal(unit.BaseStats.MaxHealth, unit.CurrentHealth);
        Assert.Equal(0, unit.ShieldHP);
    }

    // ---- Safety -------------------------------------------------------------------------------------------------

    /// <summary>A deterministic storm of every purchase type in random order: refused buys change nothing, gold never goes negative.</summary>
    [Theory]
    [InlineData(1)] [InlineData(7)] [InlineData(42)] [InlineData(2026)]
    public void NoLegalPurchaseSequenceLeavesATreasuryNegative(int seed)
    {
        var random = new Random(seed);
        var economy = new MatchEconomy();
        var units = Enumerable.Range(0, 6).Select(i => Unit(team: 1 + i % 2, id: $"u{i}")).ToArray();
        for (int round = 1; round <= 12; round++)
        {
            foreach (int team in new[] { 1, 2 }) economy.RecordRoundIncome(team, random.Next(3), random.Next(2) == 0, round, random.Next(4) > 0);
            for (int i = 0; i < 25; i++)
            {
                var unit = units[random.Next(units.Length)];
                int before = economy.Gold(unit.TeamId);
                var result = random.Next(4) switch
                {
                    0 => economy.BuyWeaponUpgrade(unit, round),
                    1 => economy.BuyStat(unit, (StatUpgradeKind)random.Next(7), round),
                    2 => economy.BuyBack(unit, round),
                    _ => Kill(unit, round),
                };
                Assert.True(economy.Gold(1) >= 0 && economy.Gold(2) >= 0);
                Assert.Equal(before - (result.Succeeded ? result.Spent : 0), economy.Gold(unit.TeamId));
            }
            foreach (var u in units.Where(u => u.IsDefeated && economy.IsBuybackPending(u.Id))) { u.Revive(); economy.CompleteBuyback(u); }
        }
        Assert.Equal(economy.Ledger.Where(e => e.TeamId == 1).Sum(e => e.Amount), economy.Gold(1));
        Assert.Equal(economy.Ledger.Where(e => e.TeamId == 2).Sum(e => e.Amount), economy.Gold(2));

        ShopResult Kill(Character unit, int round)
        {
            if (!unit.IsDefeated) { unit.TakeDamage(999); economy.HandleDefeat(unit, round); }
            return ShopResult.Fail("not a purchase");
        }
    }

    [Fact]
    public void InvalidSettingsAreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new MatchEconomy(new EconomySettings { KillGold = -1 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => new MatchEconomy(new EconomySettings { StartingGold = -1 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => new MatchEconomy(new EconomySettings { EnemyRecoveryPercent = 101 }));
        Assert.Throws<ArgumentException>(() => new MatchEconomy(new EconomySettings { WeaponTiers = new[] { new WeaponTier(0, 0, 10) } }));
        Assert.Throws<ArgumentException>(() => new MatchEconomy(new EconomySettings
            { WeaponTiers = new[] { new WeaponTier(0, 0, 0), new WeaponTier(1, 2, 60), new WeaponTier(2, 2, 150) } }));
    }
}
