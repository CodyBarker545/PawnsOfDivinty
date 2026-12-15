using System.Globalization;
using System.Text;
using PawnsOfDivinity.Core.Characters;
using PawnsOfDivinity.Core.Economy;
using PawnsOfDivinity.Gameplay.Levels;

namespace PawnsOfDivinity.Tests.Economy;

/// <summary>
/// Deterministic DEV balance projection (no randomness, no board). It drives the real <see cref="MatchEconomy"/> with real
/// champions: every coin comes from an actual engagement, kill, territory, loot or purchase call. A projection is a
/// fixed-length economic what-if, not a prediction of win rates or of how long real matches last.
/// </summary>
internal static class EconomySimulation
{
    /// <summary>What one team does every round. Income = home + 10×engagements + 20×kills + 15×forts + centre.</summary>
    internal sealed record Income(string Name, bool Home, int Engagements, int Kills, int Forts, bool Centre)
    {
        public int Gold(EconomySettings s) => (Home ? s.HomeCastleIncome : 0) + Engagements * s.EngageGold + Kills * s.KillGold
            + Forts * s.ForwardCastleIncome + (Centre ? s.CentreIncome : 0);
        /// <summary>DEV VP the same round would score: defeats, held forward forts, held centre.</summary>
        public int VictoryPoints(DevelopmentScoringProfile p) => Kills * p.DefeatPoints + Forts * p.ForwardCastleHoldPoints + (Centre ? p.CentralHoldPoints : 0);
    }

    internal static readonly Income A = new("A — Struggling", true, 1, 0, 0, false);
    internal static readonly Income B = new("B — Average", true, 3, 0, 1, false);
    internal static readonly Income C = new("C — Winning", true, 3, 1, 1, true);
    internal static readonly Income D = new("D — Dominating", true, 4, 2, 2, true);
    internal static readonly Income[] Recurring = { A, B, C, D };
    internal static readonly int[] Lengths = { 5, 8, 10, 12 };

    internal enum Policy { Balanced, SaveForTier3, SpreadTier1, StatsFirst, BuybacksFirst }

    /// <summary>A scenario: income per round (may vary by round), a spending policy and scripted deaths/loot.</summary>
    internal sealed record Scenario(string Name, Func<int, Income> RoundIncome, Policy Policy = Policy.Balanced,
        Func<int, bool>? OwnDeath = null, bool AllyRecovers = false, Func<int, int>? EnemyDropTier = null);

    internal sealed record RoundRow(int Round, int Income, int SpentWeapons, int SpentStats, int SpentBuybacks, int Treasury,
        int BuybackPrice, int Deaths, int Recovered, int Collected, string Bought);

    internal sealed record Result(Scenario Scenario, int Rounds, IReadOnlyList<RoundRow> Rows, int StartingGold, int Earned, int Spendable,
        int SpentWeapons, int SpentStats, int SpentBuybacks, int FinalTreasury, int StatItems, int[] WeaponTiers,
        IReadOnlyDictionary<int, int> FirstRoundAtTier, int Deaths, int Buybacks, int MissedBuybacks, int? VictoryRound)
    {
        public int Spent => SpentWeapons + SpentStats + SpentBuybacks;
        public double BuybackShare => Spent == 0 ? 0 : 100.0 * SpentBuybacks / Spent;
    }

    private static readonly string[] Roster = { "nigel", "hooded_assassin", "gentle_guardian" };

    internal static Result Run(Scenario scenario, int rounds, EconomySettings? settings = null, DevelopmentScoringProfile? scoring = null)
    {
        settings ??= EconomySettings.Default;
        scoring ??= DevelopmentScoringProfile.Default;
        var economy = new MatchEconomy(settings);
        var units = Roster.Select((id, i) => Place(CharacterFactory.Create(CharacterRegistry.GetCharacter(id)!, $"blue_{id}", 1), i)).ToArray();
        var enemy = Place(CharacterFactory.Create(CharacterRegistry.GetCharacter("nigel")!, "red_nigel", 2), 9);
        var rows = new List<RoundRow>();
        var firstAtTier = new Dictionary<int, int>();
        int deaths = 0, buybacks = 0, missed = 0, vp = 0;
        int? victory = null;
        economy.Earn(2, 100_000, 0, "simulation: enemy purse"); // The enemy only exists to drop weapons.

        for (int round = 1; round <= rounds; round++)
        {
            // ---- Shop before this round (none before round 1, none after the last round). ----
            int before = economy.Gold(1);
            var ledgerStart = economy.Ledger.Count;
            var bought = new List<string>();
            if (round > 1 || settings.OpenShopBeforeFirstRound)
            {
                int dead = units.Count(u => u.IsDefeated);
                Shop(economy, units, round, scenario.Policy, bought);
                missed += units.Count(u => u.IsDefeated && !economy.IsBuybackPending(u.Id));
                buybacks += dead - units.Count(u => u.IsDefeated && !economy.IsBuybackPending(u.Id));
                foreach (var u in units.Where(u => u.IsDefeated && economy.IsBuybackPending(u.Id))) { u.Revive(); economy.CompleteBuyback(u); }
            }
            foreach (var u in units) for (int t = 1; t <= economy.WeaponTierOf(u.Id); t++) firstAtTier.TryAdd(t, round);

            // ---- The round itself. ----
            var income = scenario.RoundIncome(round);
            var alive = units.Where(u => !u.IsDefeated).ToArray();
            for (int i = 0; i < income.Engagements && alive.Length > 0; i++) economy.RecordEngagement(alive[i % alive.Length], round);
            for (int i = 0; i < income.Kills; i++) economy.RecordKill(1, enemy, round);
            int roundDeaths = 0, recovered = 0, collected = 0;
            if (scenario.OwnDeath?.Invoke(round) == true && alive.Length > 1)
            {
                var victim = alive.OrderByDescending(u => economy.WeaponValue(u.Id)).ThenBy(u => u.Id, StringComparer.Ordinal).First();
                victim.TakeDamage(999);
                var pile = economy.HandleDefeat(victim, round);
                roundDeaths++; deaths++;
                if (pile is not null && scenario.AllyRecovers)
                {
                    var helper = units.First(u => !u.IsDefeated);
                    helper.SetTacticalPosition(pile.Cell);
                    recovered += economy.CollectAt(helper, round).Sum(t => t.GoldPaid);
                    Place(helper, Array.IndexOf(units, helper));
                }
            }
            if (scenario.EnemyDropTier?.Invoke(round) is int tier and > 0)
            {
                if (enemy.IsDefeated && economy.BuyBack(enemy, round).Succeeded) { enemy.Revive(); economy.CompleteBuyback(enemy); }
                while (economy.WeaponTierOf(enemy.Id) < tier) economy.BuyWeaponUpgrade(enemy, round);
                enemy.TakeDamage(999);
                var pile = economy.HandleDefeat(enemy, round)!;
                var looter = units.First(u => !u.IsDefeated);
                looter.SetTacticalPosition(pile.Cell);
                collected += economy.CollectAt(looter, round).Sum(t => t.GoldPaid);
                Place(looter, Array.IndexOf(units, looter));
            }
            economy.RecordRoundIncome(1, income.Forts, income.Centre, round, income.Home);
            economy.ExpireLoot(round);
            vp += income.VictoryPoints(scoring);
            if (victory is null && vp >= DevelopmentScoringProfile.VictoryThreshold) victory = round;

            var now = economy.Ledger.Skip(ledgerStart).Where(e => e.TeamId == 1).ToArray();
            int Spent(GoldSource s) => -now.Where(e => e.Source == s).Sum(e => e.Amount);
            rows.Add(new(round, now.Where(e => !e.IsSpending && e.Source is not (GoldSource.AlliedLoot or GoldSource.EnemyLoot)).Sum(e => e.Amount),
                Spent(GoldSource.Weapon), Spent(GoldSource.StatItem), Spent(GoldSource.Buyback), economy.Gold(1),
                economy.BuybackPrice(round + 1), roundDeaths, recovered, collected, string.Join(", ", bought)));
        }

        var blue = economy.Ledger.Where(e => e.TeamId == 1).ToArray();
        int Total(GoldSource s) => -blue.Where(e => e.Source == s).Sum(e => e.Amount);
        int earned = blue.Where(e => !e.IsSpending && e.Source != GoldSource.Starting).Sum(e => e.Amount);
        int lastRoundEarnings = blue.Where(e => e.Round == rounds && !e.IsSpending).Sum(e => e.Amount);
        return new(scenario, rounds, rows, settings.StartingGold, earned, settings.StartingGold + earned - lastRoundEarnings,
            Total(GoldSource.Weapon), Total(GoldSource.StatItem), Total(GoldSource.Buyback), economy.Gold(1),
            economy.Ledger.Count(e => e.TeamId == 1 && e.Source == GoldSource.StatItem), units.Select(u => economy.WeaponTierOf(u.Id)).ToArray(),
            firstAtTier, deaths, buybacks, missed, victory);
    }

    private static Character Place(Character unit, int index)
    {
        unit.SetTacticalPosition(new(index * 3, 0));
        return unit;
    }

    private static StatUpgradeKind Primary(Character unit) =>
        unit.BaseStats.Intelligence > unit.BaseStats.Strength ? StatUpgradeKind.Intelligence : StatUpgradeKind.Strength;

    /// <summary>Greedy, deterministic shopping. Nothing here is a rule: it only spends what the real economy allows.</summary>
    private static void Shop(MatchEconomy e, Character[] units, int round, Policy policy, List<string> bought)
    {
        bool Weapon(Character u) { var r = e.BuyWeaponUpgrade(u, round); if (r.Succeeded) bought.Add($"{Short(u)} T{e.WeaponTierOf(u.Id)}"); return r.Succeeded; }
        bool Stat(Character u, StatUpgradeKind k) { var r = e.BuyStat(u, k, round); if (r.Succeeded) bought.Add($"{Short(u)} {k}"); return r.Succeeded; }
        bool BuyBacks() { bool any = false; foreach (var u in units.Where(u => u.IsDefeated && !e.IsBuybackPending(u.Id))) if (e.BuyBack(u, round).Succeeded) { bought.Add($"buy back {Short(u)}"); any = true; } return any; }
        int Reserve() => policy == Policy.BuybacksFirst ? e.BuybackPrice(round + 1) : 0;
        bool Affordable(int? price) => price is int p && e.Gold(1) - p >= Reserve();
        var living = units.Where(u => !u.IsDefeated || e.IsBuybackPending(u.Id));

        BuyBacks();
        for (bool progress = true; progress;)
        {
            progress = false;
            switch (policy)
            {
                case Policy.SaveForTier3:
                {
                    var carry = units[0];
                    if (e.WeaponTierOf(carry.Id) < 3)
                    {
                        // Save until the whole remaining path to Tier 3 is affordable, then buy it in one shop.
                        int toTier3 = e.Settings.WeaponTiers[3].TotalPrice - e.WeaponValue(carry.Id);
                        if (!carry.IsDefeated && e.Gold(1) >= toTier3) while (Weapon(carry)) progress = true;
                        break;
                    }
                    goto case Policy.Balanced;
                }
                case Policy.SpreadTier1:
                    foreach (var u in living.Where(u => e.WeaponTierOf(u.Id) == 0)) if (Weapon(u)) progress = true;
                    if (living.Any(u => e.WeaponTierOf(u.Id) == 0)) break;
                    goto case Policy.Balanced;
                case Policy.StatsFirst:
                    foreach (var u in living.Where(u => !e.BoughtStatThisRound(u.Id, round)))
                    {
                        // Cheapest permanent item still open to this champion; its primary stat breaks ties.
                        var kind = e.Settings.StatOffers.Where(o => e.StatPrice(u.Id, o.Kind) is not null)
                            .OrderBy(o => e.StatPrice(u.Id, o.Kind)).ThenBy(o => o.Kind == Primary(u) ? 0 : 1).Select(o => (StatUpgradeKind?)o.Kind).FirstOrDefault();
                        if (kind is { } k && Affordable(e.StatPrice(u.Id, k)) && Stat(u, k)) progress = true;
                    }
                    // Weapons only with what is left once every champion has had its stat item this round (or has none left).
                    if (!progress && living.All(u => e.BoughtStatThisRound(u.Id, round) || e.Settings.StatOffers.All(o => e.StatPrice(u.Id, o.Kind) is null)))
                        foreach (var u in living) if (Affordable(e.WeaponUpgradePrice(u.Id)) && Weapon(u)) { progress = true; break; }
                    break;
                case Policy.Balanced:
                case Policy.BuybacksFirst:
                    // Least-invested champion first: weapon to Tier 1, its primary stat, then Tier 2, Vigor, Tier 3.
                    foreach (var u in living.OrderBy(u => e.WeaponValue(u.Id)).ThenBy(u => u.Id, StringComparer.Ordinal))
                    {
                        int tier = e.WeaponTierOf(u.Id);
                        var stat = e.StatPrice(u.Id, Primary(u)) is not null ? Primary(u) : StatUpgradeKind.MaxHealth;
                        bool statFirst = tier >= 1 && !e.BoughtStatThisRound(u.Id, round) && e.StatPrice(u.Id, stat) is not null;
                        if (statFirst && Affordable(e.StatPrice(u.Id, stat)) && Stat(u, stat)) { progress = true; break; }
                        if (Affordable(e.WeaponUpgradePrice(u.Id)) && Weapon(u)) { progress = true; break; }
                    }
                    break;
            }
        }
    }

    private static string Short(Character u) => u.Id.Replace("blue_", "") switch
    {
        "hooded_assassin" => "Assassin", "gentle_guardian" => "Guardian", "nigel" => "Nigel", var x => x,
    };

    // ---- The named scenarios of the v1.0 balance pass ----------------------------------------------------------

    internal static Scenario Steady(Income income, Policy policy = Policy.Balanced, string? name = null) => new(name ?? income.Name, _ => income, policy);

    internal static IEnumerable<Scenario> Extra()
    {
        yield return new("Centre trading (C on odd rounds, B on even)", r => r % 2 == 1 ? C : B with { Name = "B" });
        yield return new("Home income lost every other round (B, home denied on even rounds)", r => r % 2 == 0 ? B with { Home = false } : B);
        yield return new("Multiple deaths (B, our richest champion dies every 2nd round)", _ => B, Policy.Balanced, r => r % 2 == 0);
        yield return Steady(B, Policy.SaveForTier3, "Saving for Tier 3 (B)");
        yield return Steady(B, Policy.SpreadTier1, "Spreading Tier 1 (B)");
        yield return Steady(B, Policy.StatsFirst, "Permanent stats first (B)");
        yield return new("Buybacks first (B, deaths every 2nd round)", _ => B, Policy.BuybacksFirst, r => r % 2 == 0);
        yield return new("Allied drops recovered (B, deaths every 2nd round)", _ => B, Policy.Balanced, r => r % 2 == 0, AllyRecovers: true);
        yield return new("Enemy drops collected (B, an enemy Tier 2 falls every 3rd round)", _ => B, Policy.Balanced, EnemyDropTier: r => r % 3 == 0 ? 2 : 0);
    }

    // ---- Report ---------------------------------------------------------------------------------------------------

    internal static string Report()
    {
        var s = EconomySettings.Default;
        var p = DevelopmentScoringProfile.Default;
        var md = new StringBuilder();
        string Tiers(Result r) => string.Join("/", r.WeaponTiers);
        string First(Result r, int t) => r.FirstRoundAtTier.TryGetValue(t, out int x) ? x.ToString(CultureInfo.InvariantCulture) : "—";
        string Pct(double v) => v.ToString("0", CultureInfo.InvariantCulture) + "%";
        md.AppendLine("# DEV economy balance v1.0 — deterministic projections");
        md.AppendLine();
        md.AppendLine("Generated by `Tests/PawnsOfDivinity.Tests/Economy/EconomySimulation.cs` (set `POD_WRITE_ECONOMY_REPORT=1` and run the economy tests).");
        md.AppendLine("Every coin goes through the real `MatchEconomy`. These are **fixed-length economic projections**: they say what a team could");
        md.AppendLine("afford if a match lasted N rounds, not how long matches last or who wins. The shop opens before rounds 2..N, so the final");
        md.AppendLine("round's income is earned but never spendable (\"spendable\" below = starting gold + income of rounds 1..N−1).");
        md.AppendLine();
        md.AppendLine($"VP projection uses {p.Label}; threshold {DevelopmentScoringProfile.VictoryThreshold} VP. It counts only the VP this team's scripted");
        md.AppendLine("round would score; real matches also depend on the opponent.");
        md.AppendLine();
        md.AppendLine("## Recurring income scenarios (Balanced spending, three champions, no deaths)");
        md.AppendLine();
        md.AppendLine("| Scenario | Gold/round | VP/round | Would reach 15 VP | Rounds | Earned | Spendable | Weapons | Stats | Final treasury | Stat items | Weapon tiers N/A/G | First T1/T2/T3 |");
        md.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|");
        foreach (var income in Recurring)
            foreach (int n in Lengths)
            {
                var r = Run(Steady(income), n);
                md.AppendLine($"| {income.Name} | {income.Gold(s)} | {income.VictoryPoints(p)} | {(r.VictoryRound is int v ? $"round {v}" : "not within " + n)} | {n} | {r.Earned} | {r.Spendable} | {r.SpentWeapons} | {r.SpentStats} | {r.FinalTreasury} | {r.StatItems} | {Tiers(r)} | {First(r, 1)}/{First(r, 2)}/{First(r, 3)} |");
            }
        md.AppendLine();
        md.AppendLine("## Additional scenarios (12-round projection; rows for 8 rounds in brackets)");
        md.AppendLine();
        md.AppendLine("| Scenario | Spendable 8 [12] | Spent W/S/B (12) | Buyback share | Deaths | Bought back | Missed buybacks | Final treasury | Weapon tiers | Stat items |");
        md.AppendLine("|---|---|---|---|---|---|---|---|---|---|");
        foreach (var sc in Extra())
        {
            var r8 = Run(sc, 8);
            var r = Run(sc, 12);
            md.AppendLine($"| {sc.Name} | {r8.Spendable} [{r.Spendable}] | {r.SpentWeapons}/{r.SpentStats}/{r.SpentBuybacks} | {Pct(r.BuybackShare)} | {r.Deaths} | {r.Buybacks} | {r.MissedBuybacks} | {r.FinalTreasury} | {Tiers(r)} | {r.StatItems} |");
        }
        md.AppendLine();
        md.AppendLine("## Example 8-round progression — Scenario B (Average), Balanced spending");
        md.AppendLine();
        md.AppendLine("| Round | Shop before the round | Spent | Income | Treasury after round | Buyback next round |");
        md.AppendLine("|---|---|---|---|---|---|");
        foreach (var row in Run(Steady(B), 8).Rows)
            md.AppendLine($"| {row.Round} | {(row.Bought.Length == 0 ? (row.Round == 1 ? "(no shop before round 1)" : "nothing affordable") : row.Bought)} | {row.SpentWeapons + row.SpentStats + row.SpentBuybacks} | {row.Income} | {row.Treasury} | {row.BuybackPrice} |");
        md.AppendLine();
        md.AppendLine("## Example 8-round progression — contested (B, deaths every 2nd round), Buybacks first");
        md.AppendLine();
        md.AppendLine("| Round | Shop before the round | Weapons | Stats | Buybacks | Deaths | Income | Treasury |");
        md.AppendLine("|---|---|---|---|---|---|---|---|");
        foreach (var row in Run(Extra().Single(x => x.Policy == Policy.BuybacksFirst), 8).Rows)
            md.AppendLine($"| {row.Round} | {(row.Bought.Length == 0 ? "—" : row.Bought)} | {row.SpentWeapons} | {row.SpentStats} | {row.SpentBuybacks} | {row.Deaths} | {row.Income} | {row.Treasury} |");
        md.AppendLine();
        md.AppendLine("## Buyback price by round (40 + 10 × round)");
        md.AppendLine();
        md.AppendLine("| Round | " + string.Join(" | ", Enumerable.Range(1, 12)) + " |");
        md.AppendLine("|---|" + string.Concat(Enumerable.Repeat("---|", 12)));
        var economy = new MatchEconomy(s);
        md.AppendLine("| Gold | " + string.Join(" | ", Enumerable.Range(1, 12).Select(economy.BuybackPrice)) + " |");
        foreach (var income in Recurring)
            md.AppendLine($"| % of {income.Name[..1]} income | " + string.Join(" | ", Enumerable.Range(1, 12).Select(r => Pct(100.0 * economy.BuybackPrice(r) / income.Gold(s)))) + " |");
        return md.ToString();
    }
}
