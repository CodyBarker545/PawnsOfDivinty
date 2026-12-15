using System;
using System.Collections.Generic;
using System.Linq;
using PawnsOfDivinity.Core.Abilities;
using PawnsOfDivinity.Core.Characters;
using PawnsOfDivinity.Core.Combat;

namespace PawnsOfDivinity.Core.Economy;

/// <summary>Where a gold change came from. Reports group the ledger by this; it never affects a rule.</summary>
public enum GoldSource
{
    Starting, HomeCastle, ForwardCastle, Centre, Engagement, Kill, AlliedLoot, EnemyLoot, Adjustment,
    Weapon, StatItem, Buyback
}

/// <summary>One change to a team's gold, kept so the HUD and match log can explain every coin. Round 0 is the starting treasury.</summary>
public sealed record GoldEvent(int Round, int TeamId, int Amount, string Reason, GoldSource Source = GoldSource.Adjustment)
{
    public bool IsSpending => Source is GoldSource.Weapon or GoldSource.StatItem or GoldSource.Buyback;
}

/// <summary>Coins left where a unit fell, worth everything its team spent on the weapon it carried.</summary>
public sealed record LootPile(string Id, GridPosition Cell, int OwnerTeamId, int Value, int DroppedRound, string SourceUnitId)
{
    /// <summary>The last round in which the pile can still be picked up.</summary>
    public int LastRound(EconomySettings settings) => checked(DroppedRound + settings.LootExtraRounds);
}

/// <summary>A pile picked up by a unit that ended its movement on the pile's tile.</summary>
public sealed record LootCollection(LootPile Pile, string CollectorId, int CollectorTeamId, int GoldPaid, bool RecoveredOwnGold);

public sealed record ShopResult(bool Succeeded, string Reason, int Spent = 0)
{
    public static ShopResult Fail(string reason) => new(false, reason);
}

/// <summary>
/// Team gold, per-unit purchases and loot piles for one match. Pure rules: it never moves units, never decides combat and
/// keeps every number in <see cref="EconomySettings"/>. The session decides when each event happens.
/// </summary>
public sealed class MatchEconomy
{
    private readonly Dictionary<int, int> _gold;
    private readonly List<GoldEvent> _ledger = new();
    private readonly Dictionary<string, int> _weaponTier = new(StringComparer.Ordinal);
    private readonly Dictionary<(string Unit, StatUpgradeKind Kind), int> _statCopies = new();
    private readonly List<LootPile> _piles = new();
    private readonly Dictionary<string, int> _statBoughtRound = new(StringComparer.Ordinal);
    private readonly Dictionary<int, int> _highestWeaponTier = new() { [1] = 0, [2] = 0 };
    private readonly HashSet<string> _deathProcessed = new(StringComparer.Ordinal);
    private readonly HashSet<string> _pendingBuybacks = new(StringComparer.Ordinal);
    private long _pileSequence;

    public EconomySettings Settings { get; }
    public IReadOnlyList<GoldEvent> Ledger => _ledger.AsReadOnly();
    public IReadOnlyList<LootPile> Piles => _piles.AsReadOnly();
    public IReadOnlyCollection<string> PendingBuybacks => _pendingBuybacks;

    public MatchEconomy(EconomySettings? settings = null)
    {
        Settings = settings ?? EconomySettings.Default;
        Settings.Validate();
        _gold = new() { [1] = 0, [2] = 0 };
        // Awarded once, here, so a match can never pay its starting treasury twice.
        foreach (int team in new[] { 1, 2 }) Earn(team, Settings.StartingGold, 0, "Starting treasury", GoldSource.Starting);
    }

    public int Gold(int teamId) => _gold.TryGetValue(teamId, out int gold) ? gold
        : throw new ArgumentOutOfRangeException(nameof(teamId), "Team must be 1 or 2.");

    /// <summary>Highest weapon tier any unit of the team has bought this match (diagnostics).</summary>
    public int HighestWeaponTier(int teamId) => _highestWeaponTier.TryGetValue(teamId, out int tier) ? tier
        : throw new ArgumentOutOfRangeException(nameof(teamId), "Team must be 1 or 2.");

    public void Earn(int teamId, int amount, int round, string reason) => Earn(teamId, amount, round, reason, GoldSource.Adjustment);

    private void Earn(int teamId, int amount, int round, string reason, GoldSource source)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        _ = Gold(teamId);
        if (amount == 0) return;
        _gold[teamId] = checked(_gold[teamId] + amount);
        _ledger.Add(new(round, teamId, amount, reason, source));
    }

    private void Spend(int teamId, int amount, int round, string reason, GoldSource source)
    {
        if (amount < 0 || amount > _gold[teamId]) throw new InvalidOperationException("A purchase can never leave a treasury negative.");
        _gold[teamId] = checked(_gold[teamId] - amount);
        _ledger.Add(new(round, teamId, -amount, reason, source));
    }

    // ---- Income -------------------------------------------------------------------------------------------------

    public void RecordEngagement(Character attacker, int round)
        => Earn(attacker.TeamId, Settings.EngageGold, round, $"{attacker.Name} started a fight", GoldSource.Engagement);

    public void RecordKill(int creditedTeamId, Character victim, int round)
        => Earn(creditedTeamId, Settings.KillGold, round, $"Defeated {victim.Name}", GoldSource.Kill);

    /// <summary>End-of-round income: base pay for an uncontested home castle, owned forward castles and sole control of the centre.</summary>
    public int RecordRoundIncome(int teamId, int forwardCastlesOwned, bool holdsCentre, int round, bool holdsHome = false)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(forwardCastlesOwned);
        int home = holdsHome ? Settings.HomeCastleIncome : 0;
        int castles = checked(forwardCastlesOwned * Settings.ForwardCastleIncome);
        int centre = holdsCentre ? Settings.CentreIncome : 0;
        Earn(teamId, home, round, "Held the home castle", GoldSource.HomeCastle);
        Earn(teamId, castles, round, forwardCastlesOwned == 1 ? "Held a forward castle" : $"Held {forwardCastlesOwned} forward castles", GoldSource.ForwardCastle);
        Earn(teamId, centre, round, "Held the centre crystal", GoldSource.Centre);
        return checked(home + castles + centre);
    }

    // ---- Weapons ------------------------------------------------------------------------------------------------

    public int WeaponTierOf(string unitId) => _weaponTier.TryGetValue(unitId, out int tier) ? tier : 0;
    public WeaponTier CurrentWeapon(string unitId) => Settings.WeaponTiers[WeaponTierOf(unitId)];
    public WeaponTier? NextWeapon(string unitId)
    {
        int next = WeaponTierOf(unitId) + 1;
        return next < Settings.WeaponTiers.Count ? Settings.WeaponTiers[next] : null;
    }
    /// <summary>The gold a unit would drop if it fell now.</summary>
    public int WeaponValue(string unitId) => CurrentWeapon(unitId).TotalPrice;
    public int? WeaponUpgradePrice(string unitId)
        => NextWeapon(unitId) is { } next ? checked(next.TotalPrice - CurrentWeapon(unitId).TotalPrice) : null;
    public int WeaponPowerBonus(string unitId) => CurrentWeapon(unitId).PowerBonus;

    /// <summary>Shop label for a weapon line: "Sword 2", "Lance 1". Tier 0 is the unit's starting weapon.</summary>
    public static string WeaponName(WeaponCategory category, int tier) => tier == 0 ? "Starting " + LineName(category).ToLowerInvariant()
        : $"{LineName(category)} {tier}";
    public static string LineName(WeaponCategory category) => category switch
    {
        WeaponCategory.MagicScroll => "Scroll",
        WeaponCategory.Unarmed => "Fists",
        _ => category.ToString()
    };

    public ShopResult BuyWeaponUpgrade(Character unit, int round)
    {
        ArgumentNullException.ThrowIfNull(unit);
        if (unit.IsDefeated && !_pendingBuybacks.Contains(unit.Id)) return ShopResult.Fail("Buy this unit back first.");
        if (NextWeapon(unit.Id) is not { } next) return ShopResult.Fail("Already carrying the best weapon.");
        int price = WeaponUpgradePrice(unit.Id)!.Value;
        if (Gold(unit.TeamId) < price) return ShopResult.Fail($"Needs {price} gold.");
        Spend(unit.TeamId, price, round, $"{unit.Name}: weapon tier {next.Tier}", GoldSource.Weapon);
        _weaponTier[unit.Id] = next.Tier;
        _highestWeaponTier[unit.TeamId] = Math.Max(_highestWeaponTier[unit.TeamId], next.Tier);
        return new(true, $"{unit.Name} now carries a tier {next.Tier} weapon (+{next.PowerBonus} Power).", price);
    }

    // ---- Permanent stats ----------------------------------------------------------------------------------------

    public StatUpgradeOffer Offer(StatUpgradeKind kind) => Settings.StatOffers.FirstOrDefault(o => o.Kind == kind)
        ?? throw new ArgumentException($"{kind} is not sold.", nameof(kind));
    /// <summary>CONFIRMED 14 December 2026: each unit may buy at most one stat item per round.</summary>
    public bool BoughtStatThisRound(string unitId, int round) => _statBoughtRound.TryGetValue(unitId, out int r) && r == round;
    public int StatCopies(string unitId, StatUpgradeKind kind) => _statCopies.TryGetValue((unitId, kind), out int n) ? n : 0;

    /// <summary>The next copy's price, or null when the unit already owns the most allowed.</summary>
    public int? StatPrice(string unitId, StatUpgradeKind kind)
    {
        var offer = Offer(kind);
        int owned = StatCopies(unitId, kind);
        if (owned >= offer.MaxCopies) return null;
        int raw = checked(offer.BasePrice + offer.BasePrice * Settings.RepeatPricePercent * owned / 100);
        return (raw + 4) / 5 * 5; // Round up to a multiple of 5 so prices read cleanly.
    }

    public ShopResult BuyStat(Character unit, StatUpgradeKind kind, int round)
    {
        ArgumentNullException.ThrowIfNull(unit);
        if (unit.IsDefeated && !_pendingBuybacks.Contains(unit.Id)) return ShopResult.Fail("Buy this unit back first.");
        var offer = Offer(kind);
        if (BoughtStatThisRound(unit.Id, round)) return ShopResult.Fail($"{unit.Name} already bought a stat item this round.");
        if (StatPrice(unit.Id, kind) is not { } price) return ShopResult.Fail($"{unit.Name} already has the most {offer.Name}s allowed.");
        if (Gold(unit.TeamId) < price) return ShopResult.Fail($"Needs {price} gold.");
        Spend(unit.TeamId, price, round, $"{unit.Name}: {offer.Name}", GoldSource.StatItem);
        _statCopies[(unit.Id, kind)] = StatCopies(unit.Id, kind) + 1;
        _statBoughtRound[unit.Id] = round;
        unit.GrantPermanentStat(kind, offer.Amount);
        return new(true, $"{unit.Name} gains {Describe(offer)} permanently.", price);
    }

    public static string Describe(StatUpgradeOffer offer) => $"+{offer.Amount} {Abbreviation(offer.Kind)}";
    public static string Abbreviation(StatUpgradeKind kind) => kind switch
    {
        StatUpgradeKind.MaxHealth => "HP",
        StatUpgradeKind.Strength => "STR",
        StatUpgradeKind.Defense => "DEF",
        StatUpgradeKind.Intelligence => "INT",
        StatUpgradeKind.Resistance => "RES",
        StatUpgradeKind.Wisdom => "WIS",
        StatUpgradeKind.Speed => "SPD",
        _ => kind.ToString()
    };

    // ---- Death, buyback and loot --------------------------------------------------------------------------------

    public int BuybackPrice(int round) => checked(Settings.BuybackBase + Settings.BuybackPerRound * Math.Max(1, round));
    public bool IsBuybackPending(string unitId) => _pendingBuybacks.Contains(unitId);

    public ShopResult BuyBack(Character unit, int round)
    {
        ArgumentNullException.ThrowIfNull(unit);
        if (!unit.IsDefeated) return ShopResult.Fail($"{unit.Name} is alive.");
        if (_pendingBuybacks.Contains(unit.Id)) return ShopResult.Fail($"{unit.Name} is already returning.");
        int price = BuybackPrice(round);
        if (Gold(unit.TeamId) < price) return ShopResult.Fail($"Needs {price} gold.");
        Spend(unit.TeamId, price, round, $"Bought back {unit.Name}", GoldSource.Buyback);
        _pendingBuybacks.Add(unit.Id);
        return new(true, $"{unit.Name} will return at full health this round.", price);
    }

    /// <summary>Call once the session has placed and revived a bought-back unit.</summary>
    public void CompleteBuyback(Character unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        if (unit.IsDefeated) throw new InvalidOperationException("Revive the unit before completing its buyback.");
        _pendingBuybacks.Remove(unit.Id);
        _deathProcessed.Remove(unit.Id);
    }

    /// <summary>
    /// Handles a death once: the unit loses its bought weapon and the weapon's full purchase value falls as coins on its tile.
    /// Permanent stat items stay on the unit. Returns null when nothing dropped (starting weapon, or already handled).
    /// </summary>
    public LootPile? HandleDefeat(Character unit, int round)
    {
        ArgumentNullException.ThrowIfNull(unit);
        if (!unit.IsDefeated || !_deathProcessed.Add(unit.Id)) return null;
        int value = WeaponValue(unit.Id);
        _weaponTier.Remove(unit.Id);
        if (value <= 0 || unit.TacticalPosition is not { } cell) return null;
        var pile = new LootPile($"loot-{++_pileSequence}", cell, unit.TeamId, value, round, unit.Id);
        _piles.Add(pile);
        return pile;
    }

    public int PayoutFor(LootPile pile, int collectorTeamId) => checked(pile.Value *
        (collectorTeamId == pile.OwnerTeamId ? Settings.AllyRecoveryPercent : Settings.EnemyRecoveryPercent) / 100);

    /// <summary>A living unit that ends its movement on a pile's tile collects every pile there.</summary>
    public IReadOnlyList<LootCollection> CollectAt(Character collector, int round)
    {
        ArgumentNullException.ThrowIfNull(collector);
        if (collector.IsDefeated || collector.TacticalPosition is not { } cell) return Array.Empty<LootCollection>();
        var here = _piles.Where(p => p.Cell == cell && p.LastRound(Settings) >= round).ToArray();
        var collected = new List<LootCollection>();
        foreach (var pile in here)
        {
            _piles.Remove(pile);
            bool own = pile.OwnerTeamId == collector.TeamId;
            int paid = PayoutFor(pile, collector.TeamId);
            Earn(collector.TeamId, paid, round, own ? $"{collector.Name} recovered fallen gold" : $"{collector.Name} looted enemy gold",
                own ? GoldSource.AlliedLoot : GoldSource.EnemyLoot);
            collected.Add(new(pile, collector.Id, collector.TeamId, paid, own));
        }
        return collected;
    }

    /// <summary>Removes piles whose last round has ended. Uncollected loot pays nothing.</summary>
    public IReadOnlyList<LootPile> ExpireLoot(int endedRound)
    {
        var expired = _piles.Where(p => p.LastRound(Settings) <= endedRound).ToArray();
        foreach (var pile in expired) _piles.Remove(pile);
        return expired;
    }
}
