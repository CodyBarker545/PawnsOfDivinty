using System;
using System.Collections.Generic;
using System.Linq;

namespace PawnsOfDivinity.Core.Economy;

/// <summary>A permanent stat item sold in the shop. It stays on the unit through death and buyback.</summary>
public enum StatUpgradeKind
{
    MaxHealth = 0,
    Strength = 1,
    Defense = 2,
    Intelligence = 3,
    Resistance = 4,
    Wisdom = 5,
    Speed = 6
}

/// <summary>One stat item: what it grants, its first price and how many one unit may own.</summary>
public sealed record StatUpgradeOffer(StatUpgradeKind Kind, string Name, int Amount, int BasePrice, int MaxCopies);

/// <summary>A weapon tier. TotalPrice is everything paid to reach it and is what the unit drops on death.</summary>
public sealed record WeaponTier(int Tier, int PowerBonus, int TotalPrice);

/// <summary>
/// DEV economy balance v1.0 (GAME_DESIGN §9, 14 December 2026). Every number here is a development stand-in for
/// playtesting, not a confirmed balance decision. The inspector edits these through EconomyBalanceValues.
/// </summary>
public sealed record EconomySettings
{
    /// <summary>Gold each team starts the match with.</summary>
    public int StartingGold { get; init; } = 50;
    /// <summary>Paid to the attacker's team each time one of its units starts a combat (hit or miss).</summary>
    public int EngageGold { get; init; } = 10;
    /// <summary>Paid to the team whose unit defeats an enemy in combat, counters included.</summary>
    public int KillGold { get; init; } = 20;
    /// <summary>Paid at round end for each forward castle (teleport zone) the team owns uncontested.</summary>
    public int ForwardCastleIncome { get; init; } = 15;
    /// <summary>Base income paid at round end while the team's home castle is not contested by an enemy.</summary>
    public int HomeCastleIncome { get; init; } = 35;
    /// <summary>The centre crystal pays this many times one castle's income.</summary>
    public int CentreIncomeMultiplier { get; init; } = 2;
    /// <summary>Share of a pile's value paid when the fallen unit's own team picks it up.</summary>
    public int AllyRecoveryPercent { get; init; } = 100;
    /// <summary>Share of a pile's value paid when the enemy picks it up.</summary>
    public int EnemyRecoveryPercent { get; init; } = 50;
    /// <summary>Rounds a pile survives after the round it fell in. 1: dropped in R, gone at the end of R+1.</summary>
    public int LootExtraRounds { get; init; } = 1;
    /// <summary>Buyback price is BuybackBase + BuybackPerRound × the session's round number when the shop is open.</summary>
    public int BuybackBase { get; init; } = 40;
    public int BuybackPerRound { get; init; } = 10;
    /// <summary>Each further copy of the same stat item on one unit costs this much more, as a percentage of the base.</summary>
    public int RepeatPricePercent { get; init; } = 50;
    /// <summary>Whether the shop opens before round 1 as well. Off: it first opens after round 1 ends.</summary>
    public bool OpenShopBeforeFirstRound { get; init; }

    /// <summary>Tier 0 is the free starting weapon. Each tier adds Power; upgrading pays the difference in TotalPrice.</summary>
    public IReadOnlyList<WeaponTier> WeaponTiers { get; init; } = new[]
    {
        new WeaponTier(0, 0, 0),
        new WeaponTier(1, 2, 60),
        new WeaponTier(2, 4, 150),
        new WeaponTier(3, 6, 280),
    };

    public IReadOnlyList<StatUpgradeOffer> StatOffers { get; init; } = new[]
    {
        // STR and INT items match a weapon's Power, so they cost more than the weapon tier giving the same bonus (Validate).
        new StatUpgradeOffer(StatUpgradeKind.MaxHealth, "Vigor Charm", 6, 60, 3),
        new StatUpgradeOffer(StatUpgradeKind.Strength, "Might Band", 2, 90, 3),
        new StatUpgradeOffer(StatUpgradeKind.Intelligence, "Arcane Sigil", 2, 90, 3),
        new StatUpgradeOffer(StatUpgradeKind.Defense, "Iron Plate", 2, 80, 3),
        new StatUpgradeOffer(StatUpgradeKind.Resistance, "Warding Veil", 2, 70, 3),
        new StatUpgradeOffer(StatUpgradeKind.Wisdom, "Sage's Bead", 2, 60, 3),
        new StatUpgradeOffer(StatUpgradeKind.Speed, "Swift Boots", 3, 100, 3),
    };

    public static EconomySettings Default { get; } = new();

    public int CentreIncome => checked(ForwardCastleIncome * CentreIncomeMultiplier);

    public void Validate()
    {
        foreach (var (name, value) in new[]
        {
            (nameof(StartingGold), StartingGold), (nameof(EngageGold), EngageGold), (nameof(KillGold), KillGold),
            (nameof(ForwardCastleIncome), ForwardCastleIncome), (nameof(HomeCastleIncome), HomeCastleIncome), (nameof(CentreIncomeMultiplier), CentreIncomeMultiplier),
            (nameof(LootExtraRounds), LootExtraRounds), (nameof(BuybackBase), BuybackBase),
            (nameof(BuybackPerRound), BuybackPerRound), (nameof(RepeatPricePercent), RepeatPricePercent),
        })
            if (value < 0) throw new ArgumentOutOfRangeException(name, "Economy values cannot be negative.");
        if (AllyRecoveryPercent is < 0 or > 100) throw new ArgumentOutOfRangeException(nameof(AllyRecoveryPercent));
        if (EnemyRecoveryPercent is < 0 or > 100) throw new ArgumentOutOfRangeException(nameof(EnemyRecoveryPercent));
        if (WeaponTiers is null || WeaponTiers.Count == 0 || WeaponTiers[0] != new WeaponTier(0, 0, 0))
            throw new ArgumentException("Weapon tier 0 must be the free starting weapon (no bonus, no price).");
        for (int i = 1; i < WeaponTiers.Count; i++)
        {
            var (previous, tier) = (WeaponTiers[i - 1], WeaponTiers[i]);
            if (tier.Tier != i || tier.PowerBonus <= previous.PowerBonus || tier.TotalPrice <= previous.TotalPrice)
                throw new ArgumentException("Weapon tiers must be numbered in order with rising bonus and price.");
        }
        if (StatOffers is null || StatOffers.Select(o => o.Kind).Distinct().Count() != StatOffers.Count)
            throw new ArgumentException("Each stat may be offered once.");
        if (StatOffers.Any(o => !Enum.IsDefined(o.Kind) || o.Amount <= 0 || o.BasePrice <= 0 || o.MaxCopies <= 0 || string.IsNullOrWhiteSpace(o.Name)))
            throw new ArgumentException("Stat offers need a name, a positive amount, price and copy limit.");
        // Permanent STR/INT cost more than the weapon tier that grants the same Power bonus, since weapons can be lost.
        // (Balance v1.0 prices other stat items independently; see GAME_DESIGN §9.)
        foreach (var offer in StatOffers.Where(o => o.Kind is StatUpgradeKind.Strength or StatUpgradeKind.Intelligence))
            if (WeaponTiers.FirstOrDefault(t => t.Tier > 0 && t.PowerBonus == offer.Amount) is { } same && offer.BasePrice <= same.TotalPrice)
                throw new ArgumentException($"{offer.Name} must cost more than the weapon tier that grants the same Power.");
    }
}
