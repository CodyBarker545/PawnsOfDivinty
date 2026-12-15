using PawnsOfDivinity.Core.Economy;
using PawnsOfDivinity.Gameplay.Levels;
using Xunit;
using static PawnsOfDivinity.Tests.Economy.EconomySimulation;

namespace PawnsOfDivinity.Tests.Economy;

/// <summary>
/// Deterministic v1.0 balance projections. They pin the arithmetic the balance report relies on; they are not
/// evidence of real win rates or match length. Set POD_WRITE_ECONOMY_REPORT=1 to write artifacts/economy/simulation-report.md.
/// </summary>
public class EconomySimulationTests
{
    [Theory]
    [InlineData("A", 45, 0)]
    [InlineData("B", 80, 1)]
    [InlineData("C", 130, 4)]
    [InlineData("D", 175, 6)]
    public void ScenarioIncomeMatchesTheDesignAndIsPaidByTheRealEconomy(string name, int gold, int vp)
    {
        var income = Recurring.Single(i => i.Name.StartsWith(name));
        Assert.Equal(gold, income.Gold(EconomySettings.Default));
        Assert.Equal(vp, income.VictoryPoints(DevelopmentScoringProfile.Default));
        var result = Run(Steady(income), 8);
        Assert.All(result.Rows, r => Assert.Equal(gold, r.Income));
        Assert.Equal(8 * gold, result.Earned);
    }

    [Theory]
    [InlineData("A", 5, 230)] [InlineData("A", 8, 365)] [InlineData("A", 10, 455)] [InlineData("A", 12, 545)]
    [InlineData("B", 5, 370)] [InlineData("B", 8, 610)] [InlineData("B", 10, 770)] [InlineData("B", 12, 930)]
    [InlineData("C", 5, 570)] [InlineData("C", 8, 960)] [InlineData("C", 10, 1220)] [InlineData("C", 12, 1480)]
    [InlineData("D", 5, 750)] [InlineData("D", 8, 1275)] [InlineData("D", 10, 1625)] [InlineData("D", 12, 1975)]
    public void SpendableGoldIsStartPlusEveryRoundButTheLast(string name, int rounds, int spendable)
    {
        var result = Run(Steady(Recurring.Single(i => i.Name.StartsWith(name))), rounds);
        Assert.Equal(spendable, result.Spendable);
        Assert.Equal(result.StartingGold + result.Earned - result.Spent, result.FinalTreasury);
        Assert.All(result.Rows, r => Assert.True(r.Treasury >= 0));
    }

    [Fact]
    public void WinningAndDominatingTeamsWouldReachFifteenVictoryPointsLongBeforeTheProjectionEnds()
    {
        Assert.Null(Run(Steady(A), 12).VictoryRound);
        Assert.Null(Run(Steady(B), 12).VictoryRound);
        Assert.Equal(4, Run(Steady(C), 12).VictoryRound);
        Assert.Equal(3, Run(Steady(D), 12).VictoryRound);
    }

    [Fact]
    public void NothingIsAffordableBeforeRoundTwoAndTheFirstShopBuysATierOneWeapon()
    {
        var b = Run(Steady(B), 8);
        Assert.Equal("", b.Rows[0].Bought);
        Assert.Equal(2, b.FirstRoundAtTier[1]);
        Assert.True(EconomySettings.Default.StartingGold < EconomySettings.Default.WeaponTiers[1].TotalPrice);
        Assert.True(EconomySettings.Default.StartingGold < EconomySettings.Default.StatOffers.Min(o => o.BasePrice));
    }

    [Fact]
    public void EveryExtraScenarioRunsDeterministicallyAndReconciles()
    {
        foreach (var scenario in Extra())
        {
            var first = Run(scenario, 12);
            var second = Run(scenario, 12);
            Assert.Equal(first.Rows, second.Rows);
            Assert.Equal(first.StartingGold + first.Earned - first.Spent, first.FinalTreasury);
            Assert.All(first.Rows, r => Assert.True(r.Treasury >= 0, scenario.Name));
        }
    }

    [Fact]
    public void LootScenariosPayTheirRecoveryPercentages()
    {
        var allied = Run(Extra().Single(s => s.AllyRecovers), 8);
        Assert.All(allied.Rows.Where(r => r.Deaths > 0 && r.Recovered > 0), r => Assert.Contains(r.Recovered, new[] { 60, 150, 280 }));
        var enemy = Run(Extra().Single(s => s.EnemyDropTier is not null), 8);
        Assert.Equal(new[] { 75, 75 }, enemy.Rows.Where(r => r.Collected > 0).Select(r => r.Collected));
    }

    [Fact]
    public void SavingForTierThreeReachesItEarlierThanBalancedSpending()
    {
        var save = Run(Extra().Single(s => s.Policy == Policy.SaveForTier3), 12);
        var balanced = Run(Steady(B), 12);
        Assert.True(save.FirstRoundAtTier.ContainsKey(3));
        Assert.True(!balanced.FirstRoundAtTier.ContainsKey(3) || save.FirstRoundAtTier[3] <= balanced.FirstRoundAtTier[3]);
    }

    [Fact]
    public void WritesTheBalanceReportWhenAsked()
    {
        string report = Report();
        Assert.Contains("fixed-length economic projections", report);
        if (Environment.GetEnvironmentVariable("POD_WRITE_ECONOMY_REPORT") != "1") return;
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "PawnsOfDivinity.sln"))) root = root.Parent;
        string dir = Path.Combine(root!.FullName, "artifacts", "economy");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "simulation-report.md"), report);
    }
}
