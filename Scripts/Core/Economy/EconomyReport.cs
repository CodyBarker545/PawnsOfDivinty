using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace PawnsOfDivinity.Core.Economy;

/// <summary>Board state captured when a round ends, after round-end income. Diagnostics only.</summary>
public sealed record EconomyRoundRecord(int Round, int BlueAlive, int RedAlive, int BlueVictoryPoints, int RedVictoryPoints)
{
    public int Alive(int team) => team == 1 ? BlueAlive : RedAlive;
    public int VictoryPoints(int team) => team == 1 ? BlueVictoryPoints : RedVictoryPoints;
}

/// <summary>
/// One team's economy for one round. Round R covers the shop that opened before round R, round R's play and its
/// round-end income, so StartingTreasury + TotalEarned − spending = EndingTreasury.
/// </summary>
public sealed record EconomyTeamRound(int Round, int TeamId, int StartingTreasury,
    int HomeIncome, int ForwardCastleIncome, int CentreIncome, int EngagementIncome, int KillIncome,
    int AlliedLootRecovered, int EnemyLootCollected, int OtherIncome, int TotalEarned,
    int SpentOnWeapons, int SpentOnStats, int SpentOnBuybacks, int EndingTreasury,
    int Purchases, int Buybacks, int? ChampionsAlive, int? VictoryPoints)
{
    public int TotalSpent => SpentOnWeapons + SpentOnStats + SpentOnBuybacks;
}

public sealed record EconomyTeamSummary(int TeamId, int StartingGold, int TotalEarned, int TotalSpent, double AverageIncomePerRound,
    double WeaponShare, double StatShare, double BuybackShare, int HighestWeaponTier, int FinalTreasury);

public sealed record EconomyMatchSummary(int RoundsPlayed, bool Finished, int? WinnerTeamId, EconomyTeamSummary Blue, EconomyTeamSummary Red,
    int LargestTreasuryDifference, int LargestDifferenceRound, int? FirstKillTeamId, bool? FirstKillTeamWon)
{
    public EconomyTeamSummary Team(int team) => team == 1 ? Blue : Red;
}

/// <summary>Builds per-round rows, a match summary, CSV and readable text from the gold ledger. Never changes state.</summary>
public static class EconomyReport
{
    private static readonly int[] Teams = { 1, 2 };

    public static IReadOnlyList<EconomyTeamRound> Rows(IReadOnlyList<GoldEvent> ledger, IReadOnlyList<EconomyRoundRecord> rounds)
    {
        ArgumentNullException.ThrowIfNull(ledger);
        ArgumentNullException.ThrowIfNull(rounds);
        int last = Math.Max(rounds.Count == 0 ? 0 : rounds.Max(r => r.Round), ledger.Count == 0 ? 0 : ledger.Max(e => e.Round));
        var rows = new List<EconomyTeamRound>();
        for (int round = 1; round <= last; round++)
            foreach (int team in Teams)
            {
                var mine = ledger.Where(e => e.TeamId == team).ToArray();
                var now = mine.Where(e => e.Round == round).ToArray();
                int Sum(GoldSource source) => Math.Abs(now.Where(e => e.Source == source).Sum(e => e.Amount));
                int earned = now.Where(e => !e.IsSpending && e.Source != GoldSource.Starting).Sum(e => e.Amount);
                var record = rounds.LastOrDefault(r => r.Round == round);
                rows.Add(new(round, team, mine.Where(e => e.Round < round).Sum(e => e.Amount),
                    Sum(GoldSource.HomeCastle), Sum(GoldSource.ForwardCastle), Sum(GoldSource.Centre), Sum(GoldSource.Engagement),
                    Sum(GoldSource.Kill), Sum(GoldSource.AlliedLoot), Sum(GoldSource.EnemyLoot), Sum(GoldSource.Adjustment), earned,
                    Sum(GoldSource.Weapon), Sum(GoldSource.StatItem), Sum(GoldSource.Buyback), mine.Where(e => e.Round <= round).Sum(e => e.Amount),
                    now.Count(e => e.IsSpending), now.Count(e => e.Source == GoldSource.Buyback), record?.Alive(team), record?.VictoryPoints(team)));
            }
        return rows;
    }

    public static EconomyMatchSummary Summary(IReadOnlyList<GoldEvent> ledger, IReadOnlyList<EconomyRoundRecord> rounds,
        bool finished, int? winnerTeamId, Func<int, int> highestWeaponTier)
    {
        ArgumentNullException.ThrowIfNull(highestWeaponTier);
        int played = rounds.Count == 0 ? 0 : rounds.Max(r => r.Round);
        EconomyTeamSummary Team(int team)
        {
            var mine = ledger.Where(e => e.TeamId == team).ToArray();
            int earned = mine.Where(e => !e.IsSpending && e.Source != GoldSource.Starting).Sum(e => e.Amount);
            int Spent(GoldSource source) => -mine.Where(e => e.Source == source).Sum(e => e.Amount);
            int spent = Spent(GoldSource.Weapon) + Spent(GoldSource.StatItem) + Spent(GoldSource.Buyback);
            double Share(GoldSource source) => spent == 0 ? 0 : 100.0 * Spent(source) / spent;
            return new(team, mine.Where(e => e.Source == GoldSource.Starting).Sum(e => e.Amount), earned, spent,
                played == 0 ? 0 : (double)earned / played, Share(GoldSource.Weapon), Share(GoldSource.StatItem), Share(GoldSource.Buyback),
                highestWeaponTier(team), mine.Sum(e => e.Amount));
        }
        // Treasuries are compared at the end of each round (after round-end income), not mid-ledger.
        int largest = 0, largestRound = 0;
        int lastRound = ledger.Count == 0 ? 0 : ledger.Max(e => e.Round);
        for (int round = 0; round <= lastRound; round++)
        {
            int Treasury(int team) => ledger.Where(e => e.TeamId == team && e.Round <= round).Sum(e => e.Amount);
            int difference = Math.Abs(Treasury(1) - Treasury(2));
            if (difference > largest) (largest, largestRound) = (difference, round);
        }
        int? firstKill = ledger.FirstOrDefault(e => e.Source == GoldSource.Kill)?.TeamId;
        return new(played, finished, winnerTeamId, Team(1), Team(2), largest, largestRound, firstKill,
            firstKill is { } k && finished ? winnerTeamId == k : null);
    }

    public static string ToCsv(IReadOnlyList<EconomyTeamRound> rows)
    {
        var csv = new StringBuilder("Round,Team,StartingTreasury,HomeIncome,ForwardCastleIncome,CentreIncome,EngagementIncome,KillIncome," +
            "AlliedLootRecovered,EnemyLootCollected,OtherIncome,TotalEarned,SpentOnWeapons,SpentOnStats,SpentOnBuybacks,EndingTreasury," +
            "Purchases,Buybacks,ChampionsAlive,VictoryPoints\n");
        foreach (var r in rows)
            csv.AppendLine(string.Join(",", r.Round, TeamName(r.TeamId), r.StartingTreasury, r.HomeIncome, r.ForwardCastleIncome, r.CentreIncome,
                r.EngagementIncome, r.KillIncome, r.AlliedLootRecovered, r.EnemyLootCollected, r.OtherIncome, r.TotalEarned,
                r.SpentOnWeapons, r.SpentOnStats, r.SpentOnBuybacks, r.EndingTreasury, r.Purchases, r.Buybacks,
                r.ChampionsAlive?.ToString(CultureInfo.InvariantCulture) ?? "", r.VictoryPoints?.ToString(CultureInfo.InvariantCulture) ?? ""));
        return csv.ToString();
    }

    public static string ToText(EconomyMatchSummary s)
    {
        string P(double v) => v.ToString("0.0", CultureInfo.InvariantCulture) + "%";
        var text = new StringBuilder();
        text.AppendLine("ECONOMY SUMMARY (DEV balance v1.0)");
        text.AppendLine($"Rounds played: {s.RoundsPlayed}");
        text.AppendLine($"Result: {(!s.Finished ? "match not finished" : s.WinnerTeamId is { } w ? TeamName(w) + " wins" : "draw")}");
        foreach (var t in new[] { s.Blue, s.Red })
            text.AppendLine($"{TeamName(t.TeamId)}: started {t.StartingGold}g, earned {t.TotalEarned}g, spent {t.TotalSpent}g, final treasury {t.FinalTreasury}g, " +
                $"average income {t.AverageIncomePerRound.ToString("0.0", CultureInfo.InvariantCulture)}g/round; spending weapons {P(t.WeaponShare)}, " +
                $"stats {P(t.StatShare)}, buybacks {P(t.BuybackShare)}; highest weapon tier {t.HighestWeaponTier}");
        text.AppendLine($"Largest treasury difference: {s.LargestTreasuryDifference}g (round {s.LargestDifferenceRound})");
        text.AppendLine($"First kill: {(s.FirstKillTeamId is { } k ? TeamName(k) : "none")}" +
            (s.FirstKillTeamWon is { } won ? $"; first-kill team {(won ? "won" : "did not win")}" : ""));
        return text.ToString();
    }

    public static string TeamName(int team) => team == 1 ? "Blue" : "Red";
}
