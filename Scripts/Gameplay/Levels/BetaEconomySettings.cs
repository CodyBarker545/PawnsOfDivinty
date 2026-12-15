using Godot;
using PawnsOfDivinity.Core.Economy;

/// <summary>
/// Inspector-editable DEV economy balance v1.0 (GAME_DESIGN §9). Each value is copied into an immutable
/// EconomySettings at launch through EconomyBalanceValues; defaults come from EconomySettings, so no number lives here.
/// </summary>
[Tool,GlobalClass]
public partial class BetaEconomySettings : Resource
{
    private static EconomyBalanceValues D=>EconomyBalanceValues.Default;

    [ExportGroup("Starting Treasury")]
    [Export(PropertyHint.Range,"0,5000,5")] public int StartingGold {get;set;}=D.StartingGold;
    [Export] public bool OpenShopBeforeFirstRound {get;set;}=D.OpenShopBeforeFirstRound;
    /// <summary>Off skips the between-round shop entirely (gold is still tracked).</summary>
    [Export] public bool ShopEnabled {get;set;}=true;

    [ExportGroup("Combat Income")]
    [Export(PropertyHint.Range,"0,1000,5")] public int EngageGold {get;set;}=D.EngageGold;
    [Export(PropertyHint.Range,"0,1000,5")] public int KillGold {get;set;}=D.KillGold;

    [ExportGroup("Objective Income")]
    [Export(PropertyHint.Range,"0,1000,5")] public int HomeCastleIncome {get;set;}=D.HomeCastleIncome;
    [Export(PropertyHint.Range,"0,1000,5")] public int ForwardCastleIncome {get;set;}=D.ForwardCastleIncome;
    /// <summary>The centre pays this many times one forward castle (2 = double).</summary>
    [Export(PropertyHint.Range,"0,10,1")] public int CentreIncomeMultiplier {get;set;}=D.CentreIncomeMultiplier;

    [ExportGroup("Weapon Prices")]
    [Export(PropertyHint.Range,"1,5000,5")] public int WeaponTier1Price {get;set;}=D.WeaponTier1Price;
    [Export(PropertyHint.Range,"1,5000,5")] public int WeaponTier2Price {get;set;}=D.WeaponTier2Price;
    [Export(PropertyHint.Range,"1,5000,5")] public int WeaponTier3Price {get;set;}=D.WeaponTier3Price;

    [ExportGroup("Weapon Power")]
    [Export(PropertyHint.Range,"1,50,1")] public int WeaponTier1Power {get;set;}=D.WeaponTier1Power;
    [Export(PropertyHint.Range,"1,50,1")] public int WeaponTier2Power {get;set;}=D.WeaponTier2Power;
    [Export(PropertyHint.Range,"1,50,1")] public int WeaponTier3Power {get;set;}=D.WeaponTier3Power;

    [ExportGroup("Permanent Stat Items")]
    [Export(PropertyHint.Range,"1,2000,5")] public int VigorCharmPrice {get;set;}=D.VigorCharmPrice;
    [Export(PropertyHint.Range,"1,100,1")] public int VigorCharmHealth {get;set;}=D.VigorCharmHealth;
    [Export(PropertyHint.Range,"1,2000,5")] public int SagesBeadPrice {get;set;}=D.SagesBeadPrice;
    [Export(PropertyHint.Range,"1,50,1")] public int SagesBeadWisdom {get;set;}=D.SagesBeadWisdom;
    [Export(PropertyHint.Range,"1,2000,5")] public int WardingVeilPrice {get;set;}=D.WardingVeilPrice;
    [Export(PropertyHint.Range,"1,50,1")] public int WardingVeilResistance {get;set;}=D.WardingVeilResistance;
    [Export(PropertyHint.Range,"1,2000,5")] public int IronPlatePrice {get;set;}=D.IronPlatePrice;
    [Export(PropertyHint.Range,"1,50,1")] public int IronPlateDefense {get;set;}=D.IronPlateDefense;
    [Export(PropertyHint.Range,"1,2000,5")] public int MightBandPrice {get;set;}=D.MightBandPrice;
    [Export(PropertyHint.Range,"1,50,1")] public int MightBandStrength {get;set;}=D.MightBandStrength;
    [Export(PropertyHint.Range,"1,2000,5")] public int ArcaneSigilPrice {get;set;}=D.ArcaneSigilPrice;
    [Export(PropertyHint.Range,"1,50,1")] public int ArcaneSigilIntelligence {get;set;}=D.ArcaneSigilIntelligence;
    [Export(PropertyHint.Range,"1,2000,5")] public int SwiftBootsPrice {get;set;}=D.SwiftBootsPrice;
    [Export(PropertyHint.Range,"1,50,1")] public int SwiftBootsSpeed {get;set;}=D.SwiftBootsSpeed;
    [Export(PropertyHint.Range,"1,10,1")] public int StatItemMaxCopies {get;set;}=D.StatItemMaxCopies;
    /// <summary>Each further copy of the same item on one unit costs this percentage of the base price more.</summary>
    [Export(PropertyHint.Range,"0,200,5")] public int RepeatPricePercent {get;set;}=D.RepeatPricePercent;

    [ExportGroup("Buyback")]
    [Export(PropertyHint.Range,"0,1000,5")] public int BuybackBase {get;set;}=D.BuybackBase;
    [Export(PropertyHint.Range,"0,500,5")] public int BuybackPerRound {get;set;}=D.BuybackPerRound;

    [ExportGroup("Loot")]
    [Export(PropertyHint.Range,"0,100,5")] public int AllyRecoveryPercent {get;set;}=D.AllyRecoveryPercent;
    [Export(PropertyHint.Range,"0,100,5")] public int EnemyRecoveryPercent {get;set;}=D.EnemyRecoveryPercent;
    [Export(PropertyHint.Range,"0,10,1")] public int LootExtraRounds {get;set;}=D.LootExtraRounds;

    [ExportGroup("Diagnostics")]
    /// <summary>DEV only: writes a per-round economy CSV and match summary under artifacts/economy/. Never affects play.</summary>
    [Export] public bool EconomyDiagnostics {get;set;}

    public EconomyBalanceValues Values()=>new()
    {
        StartingGold=StartingGold,OpenShopBeforeFirstRound=OpenShopBeforeFirstRound,
        EngageGold=EngageGold,KillGold=KillGold,
        HomeCastleIncome=HomeCastleIncome,ForwardCastleIncome=ForwardCastleIncome,CentreIncomeMultiplier=CentreIncomeMultiplier,
        WeaponTier1Price=WeaponTier1Price,WeaponTier2Price=WeaponTier2Price,WeaponTier3Price=WeaponTier3Price,
        WeaponTier1Power=WeaponTier1Power,WeaponTier2Power=WeaponTier2Power,WeaponTier3Power=WeaponTier3Power,
        VigorCharmPrice=VigorCharmPrice,VigorCharmHealth=VigorCharmHealth,SagesBeadPrice=SagesBeadPrice,SagesBeadWisdom=SagesBeadWisdom,
        WardingVeilPrice=WardingVeilPrice,WardingVeilResistance=WardingVeilResistance,IronPlatePrice=IronPlatePrice,IronPlateDefense=IronPlateDefense,
        MightBandPrice=MightBandPrice,MightBandStrength=MightBandStrength,ArcaneSigilPrice=ArcaneSigilPrice,ArcaneSigilIntelligence=ArcaneSigilIntelligence,
        SwiftBootsPrice=SwiftBootsPrice,SwiftBootsSpeed=SwiftBootsSpeed,StatItemMaxCopies=StatItemMaxCopies,RepeatPricePercent=RepeatPricePercent,
        BuybackBase=BuybackBase,BuybackPerRound=BuybackPerRound,
        AllyRecoveryPercent=AllyRecoveryPercent,EnemyRecoveryPercent=EnemyRecoveryPercent,LootExtraRounds=LootExtraRounds,
    };

    public EconomySettings Snapshot()=>Values().ToSettings();
}
