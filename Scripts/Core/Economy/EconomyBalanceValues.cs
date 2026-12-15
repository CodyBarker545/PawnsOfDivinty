using System;
using System.Linq;

namespace PawnsOfDivinity.Core.Economy;

/// <summary>
/// Every DEV economy balance number as one flat, editable value. The Godot inspector resource (BetaEconomySettings)
/// exports exactly these properties and converts them with <see cref="ToSettings"/>, so the defaults live only in
/// <see cref="EconomySettings"/> and nothing is hardcoded twice. Pure C#, so xUnit can check the mapping.
/// </summary>
public sealed record EconomyBalanceValues
{
    // Starting Treasury
    public int StartingGold { get; init; }
    public bool OpenShopBeforeFirstRound { get; init; }
    // Combat Income
    public int EngageGold { get; init; }
    public int KillGold { get; init; }
    // Objective Income
    public int HomeCastleIncome { get; init; }
    public int ForwardCastleIncome { get; init; }
    public int CentreIncomeMultiplier { get; init; }
    // Weapon Prices (total value of each tier; upgrading pays the difference)
    public int WeaponTier1Price { get; init; }
    public int WeaponTier2Price { get; init; }
    public int WeaponTier3Price { get; init; }
    // Weapon Power (total bonus of each tier, not added together)
    public int WeaponTier1Power { get; init; }
    public int WeaponTier2Power { get; init; }
    public int WeaponTier3Power { get; init; }
    // Permanent Stat Items
    public int VigorCharmPrice { get; init; }
    public int VigorCharmHealth { get; init; }
    public int SagesBeadPrice { get; init; }
    public int SagesBeadWisdom { get; init; }
    public int WardingVeilPrice { get; init; }
    public int WardingVeilResistance { get; init; }
    public int IronPlatePrice { get; init; }
    public int IronPlateDefense { get; init; }
    public int MightBandPrice { get; init; }
    public int MightBandStrength { get; init; }
    public int ArcaneSigilPrice { get; init; }
    public int ArcaneSigilIntelligence { get; init; }
    public int SwiftBootsPrice { get; init; }
    public int SwiftBootsSpeed { get; init; }
    public int StatItemMaxCopies { get; init; }
    public int RepeatPricePercent { get; init; }
    // Buyback
    public int BuybackBase { get; init; }
    public int BuybackPerRound { get; init; }
    // Loot
    public int AllyRecoveryPercent { get; init; }
    public int EnemyRecoveryPercent { get; init; }
    public int LootExtraRounds { get; init; }

    public static EconomyBalanceValues Default { get; } = From(EconomySettings.Default);

    /// <summary>Reads a three-tier weapon line and the seven stat items. Other catalogues cannot be shown flat.</summary>
    public static EconomyBalanceValues From(EconomySettings s)
    {
        ArgumentNullException.ThrowIfNull(s);
        if (s.WeaponTiers.Count != 4) throw new ArgumentException("The inspector shows exactly three bought weapon tiers.");
        StatUpgradeOffer Offer(StatUpgradeKind kind) => s.StatOffers.Single(o => o.Kind == kind);
        int copies = s.StatOffers.Select(o => o.MaxCopies).Distinct().Single();
        return new()
        {
            StartingGold = s.StartingGold, OpenShopBeforeFirstRound = s.OpenShopBeforeFirstRound,
            EngageGold = s.EngageGold, KillGold = s.KillGold,
            HomeCastleIncome = s.HomeCastleIncome, ForwardCastleIncome = s.ForwardCastleIncome, CentreIncomeMultiplier = s.CentreIncomeMultiplier,
            WeaponTier1Price = s.WeaponTiers[1].TotalPrice, WeaponTier2Price = s.WeaponTiers[2].TotalPrice, WeaponTier3Price = s.WeaponTiers[3].TotalPrice,
            WeaponTier1Power = s.WeaponTiers[1].PowerBonus, WeaponTier2Power = s.WeaponTiers[2].PowerBonus, WeaponTier3Power = s.WeaponTiers[3].PowerBonus,
            VigorCharmPrice = Offer(StatUpgradeKind.MaxHealth).BasePrice, VigorCharmHealth = Offer(StatUpgradeKind.MaxHealth).Amount,
            SagesBeadPrice = Offer(StatUpgradeKind.Wisdom).BasePrice, SagesBeadWisdom = Offer(StatUpgradeKind.Wisdom).Amount,
            WardingVeilPrice = Offer(StatUpgradeKind.Resistance).BasePrice, WardingVeilResistance = Offer(StatUpgradeKind.Resistance).Amount,
            IronPlatePrice = Offer(StatUpgradeKind.Defense).BasePrice, IronPlateDefense = Offer(StatUpgradeKind.Defense).Amount,
            MightBandPrice = Offer(StatUpgradeKind.Strength).BasePrice, MightBandStrength = Offer(StatUpgradeKind.Strength).Amount,
            ArcaneSigilPrice = Offer(StatUpgradeKind.Intelligence).BasePrice, ArcaneSigilIntelligence = Offer(StatUpgradeKind.Intelligence).Amount,
            SwiftBootsPrice = Offer(StatUpgradeKind.Speed).BasePrice, SwiftBootsSpeed = Offer(StatUpgradeKind.Speed).Amount,
            StatItemMaxCopies = copies, RepeatPricePercent = s.RepeatPricePercent,
            BuybackBase = s.BuybackBase, BuybackPerRound = s.BuybackPerRound,
            AllyRecoveryPercent = s.AllyRecoveryPercent, EnemyRecoveryPercent = s.EnemyRecoveryPercent, LootExtraRounds = s.LootExtraRounds,
        };
    }

    /// <summary>The validated settings the match uses. Item names come from the default catalogue.</summary>
    public EconomySettings ToSettings()
    {
        string Name(StatUpgradeKind kind) => EconomySettings.Default.StatOffers.Single(o => o.Kind == kind).Name;
        StatUpgradeOffer Item(StatUpgradeKind kind, int amount, int price) => new(kind, Name(kind), amount, price, StatItemMaxCopies);
        var settings = new EconomySettings
        {
            StartingGold = StartingGold, OpenShopBeforeFirstRound = OpenShopBeforeFirstRound,
            EngageGold = EngageGold, KillGold = KillGold,
            HomeCastleIncome = HomeCastleIncome, ForwardCastleIncome = ForwardCastleIncome, CentreIncomeMultiplier = CentreIncomeMultiplier,
            WeaponTiers = new[]
            {
                new WeaponTier(0, 0, 0), new WeaponTier(1, WeaponTier1Power, WeaponTier1Price),
                new WeaponTier(2, WeaponTier2Power, WeaponTier2Price), new WeaponTier(3, WeaponTier3Power, WeaponTier3Price),
            },
            StatOffers = new[]
            {
                Item(StatUpgradeKind.MaxHealth, VigorCharmHealth, VigorCharmPrice),
                Item(StatUpgradeKind.Strength, MightBandStrength, MightBandPrice),
                Item(StatUpgradeKind.Intelligence, ArcaneSigilIntelligence, ArcaneSigilPrice),
                Item(StatUpgradeKind.Defense, IronPlateDefense, IronPlatePrice),
                Item(StatUpgradeKind.Resistance, WardingVeilResistance, WardingVeilPrice),
                Item(StatUpgradeKind.Wisdom, SagesBeadWisdom, SagesBeadPrice),
                Item(StatUpgradeKind.Speed, SwiftBootsSpeed, SwiftBootsPrice),
            },
            RepeatPricePercent = RepeatPricePercent,
            BuybackBase = BuybackBase, BuybackPerRound = BuybackPerRound,
            AllyRecoveryPercent = AllyRecoveryPercent, EnemyRecoveryPercent = EnemyRecoveryPercent, LootExtraRounds = LootExtraRounds,
        };
        settings.Validate();
        return settings;
    }
}
