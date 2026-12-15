using PawnsOfDivinity.Core.Characters;
using PawnsOfDivinity.Core.Economy;
using Xunit;

namespace PawnsOfDivinity.Tests.Economy;

/// <summary>The optional economy diagnostics must agree with the ledger to the coin.</summary>
public class EconomyReportTests
{
    private static Character Unit(int team, string id)
    {
        var unit = CharacterFactory.Create(CharacterRegistry.GetCharacter("nigel")!, id, team);
        unit.SetTacticalPosition(new(4, 4));
        return unit;
    }

    /// <summary>Two rounds: Blue fights, kills and holds territory; Red loses an Axe 1, holds a fort and buys the unit back.</summary>
    private static (MatchEconomy Economy, EconomyRoundRecord[] Rounds) TwoRounds()
    {
        var e = new MatchEconomy();
        var blue = Unit(1, "blue");
        var red = Unit(2, "red");
        // Round 1.
        e.RecordEngagement(blue, 1);
        e.RecordRoundIncome(1, 1, true, 1, holdsHome: true);   // 35 + 15 + 30
        e.RecordRoundIncome(2, 0, false, 1, holdsHome: true);  // 35
        // Shop before round 2, then round 2.
        Assert.True(e.BuyStat(blue, StatUpgradeKind.MaxHealth, 2).Succeeded);   // −60
        Assert.True(e.BuyWeaponUpgrade(red, 2).Succeeded);                       // −60
        e.RecordEngagement(blue, 2);
        red.TakeDamage(999);
        e.RecordKill(1, red, 2);                                                 // +20
        e.HandleDefeat(red, 2);                                                  // 60 pile
        var looter = Unit(1, "looter");
        looter.SetTacticalPosition(new(4, 4));
        e.CollectAt(looter, 2);                                                  // +30 enemy loot
        e.RecordRoundIncome(1, 1, false, 2, holdsHome: true);  // 35 + 15
        e.RecordRoundIncome(2, 1, false, 2, holdsHome: true);  // 35 + 15
        Assert.True(e.BuyBack(red, 3).Succeeded);                               // −70 in the round-3 shop
        return (e, new[] { new EconomyRoundRecord(1, 3, 3, 3, 0), new EconomyRoundRecord(2, 3, 2, 6, 0) });
    }

    [Fact]
    public void RowsSplitIncomeBySourceAndReconcile()
    {
        var (e, rounds) = TwoRounds();
        var rows = EconomyReport.Rows(e.Ledger, rounds);
        Assert.Equal(6, rows.Count); // Rounds 1–3 × two teams; round 3 holds only the buyback.
        var blue1 = rows.Single(r => r.Round == 1 && r.TeamId == 1);
        Assert.Equal((50, 35, 15, 30, 10, 0, 90, 140), (blue1.StartingTreasury, blue1.HomeIncome, blue1.ForwardCastleIncome, blue1.CentreIncome,
            blue1.EngagementIncome, blue1.KillIncome, blue1.TotalEarned, blue1.EndingTreasury));
        Assert.Equal((3, 3), (blue1.ChampionsAlive, blue1.VictoryPoints));
        var blue2 = rows.Single(r => r.Round == 2 && r.TeamId == 1);
        Assert.Equal((140, 60, 1, 20, 30, 10 + 20 + 30 + 35 + 15), (blue2.StartingTreasury, blue2.SpentOnStats, blue2.Purchases, blue2.KillIncome,
            blue2.EnemyLootCollected, blue2.TotalEarned));
        var red2 = rows.Single(r => r.Round == 2 && r.TeamId == 2);
        Assert.Equal((85, 60, 35, 15, 75), (red2.StartingTreasury, red2.SpentOnWeapons, red2.HomeIncome, red2.ForwardCastleIncome, red2.EndingTreasury));
        Assert.Equal(2, red2.ChampionsAlive);
        var red3 = rows.Single(r => r.Round == 3 && r.TeamId == 2);
        Assert.Equal((70, 1, 5), (red3.SpentOnBuybacks, red3.Buybacks, red3.EndingTreasury));
        Assert.Null(red3.ChampionsAlive);
        foreach (var r in rows)
            Assert.Equal(r.EndingTreasury, r.StartingTreasury + r.TotalEarned - r.TotalSpent);
        Assert.Equal(e.Gold(1), rows.Last(r => r.TeamId == 1).EndingTreasury);
        Assert.Equal(e.Gold(2), rows.Last(r => r.TeamId == 2).EndingTreasury);
    }

    [Fact]
    public void TheSummaryReportsTotalsSharesAndTheFirstKill()
    {
        var (e, rounds) = TwoRounds();
        var s = EconomyReport.Summary(e.Ledger, rounds, finished: true, winnerTeamId: 1, e.HighestWeaponTier);
        Assert.Equal((2, true, 1), (s.RoundsPlayed, s.Finished, s.WinnerTeamId));
        Assert.Equal((50, 90 + 110, 60, 100.0, 140 + 110 - 60), (s.Blue.StartingGold, s.Blue.TotalEarned, s.Blue.TotalSpent, s.Blue.StatShare, s.Blue.FinalTreasury));
        Assert.Equal(100.0, s.Blue.AverageIncomePerRound);
        Assert.Equal((85, 130, 1, 5), (s.Red.TotalEarned, s.Red.TotalSpent, s.Red.HighestWeaponTier, s.Red.FinalTreasury));
        Assert.Equal(60 * 100.0 / 130, s.Red.WeaponShare, 6);
        Assert.Equal(70 * 100.0 / 130, s.Red.BuybackShare, 6);
        Assert.Equal((1, true), (s.FirstKillTeamId, s.FirstKillTeamWon));
        Assert.Equal((190 - 5, 3), (s.LargestTreasuryDifference, s.LargestDifferenceRound)); // Measured at round ends.
    }

    [Fact]
    public void AnUnfinishedMatchHasNoVerdictAndNoFirstKillOutcome()
    {
        var e = new MatchEconomy();
        var s = EconomyReport.Summary(e.Ledger, Array.Empty<EconomyRoundRecord>(), false, null, e.HighestWeaponTier);
        Assert.Equal((0, false, null, null, 0), (s.RoundsPlayed, s.Finished, s.FirstKillTeamId, s.FirstKillTeamWon, s.LargestTreasuryDifference));
        Assert.Contains("match not finished", EconomyReport.ToText(s));
    }

    [Fact]
    public void CsvHasOneLinePerTeamRoundWithMatchingColumns()
    {
        var (e, rounds) = TwoRounds();
        var lines = EconomyReport.ToCsv(EconomyReport.Rows(e.Ledger, rounds)).TrimEnd().Split('\n');
        Assert.Equal(1 + 6, lines.Length);
        int columns = lines[0].Split(',').Length;
        Assert.Equal(20, columns);
        Assert.All(lines, l => Assert.Equal(columns, l.TrimEnd('\r').Split(',').Length));
        Assert.StartsWith("1,Blue,50,35,15,30,10,0,0,0,0,90,0,0,0,140,0,0,3,3", lines[1]);
    }
}
