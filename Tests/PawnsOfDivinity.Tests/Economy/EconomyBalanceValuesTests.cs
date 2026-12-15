using System.Reflection;
using System.Text.RegularExpressions;
using PawnsOfDivinity.Core.Economy;
using Xunit;

namespace PawnsOfDivinity.Tests.Economy;

/// <summary>
/// The inspector path: BetaEconomySettings (Godot, not loadable in xUnit) → EconomyBalanceValues → EconomySettings.
/// The pure half is checked by value; the Godot half by reading its source, so a value cannot be added in one place only.
/// </summary>
public class EconomyBalanceValuesTests
{
    private static readonly PropertyInfo[] Fields = typeof(EconomyBalanceValues)
        .GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.CanWrite).ToArray();

    private static string Source(string relative)
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "PawnsOfDivinity.sln"))) root = root.Parent;
        Assert.NotNull(root);
        return File.ReadAllText(Path.Combine(root!.FullName, relative));
    }

    [Fact]
    public void DefaultsRoundTripToTheV1Settings()
    {
        var settings = EconomyBalanceValues.Default.ToSettings();
        Assert.Equal(EconomySettings.Default.StatOffers, settings.StatOffers);
        Assert.Equal(EconomySettings.Default.WeaponTiers, settings.WeaponTiers);
        Assert.Equal(EconomyBalanceValues.Default, EconomyBalanceValues.From(settings));
        Assert.Equal((50, 35, 15, 2, 40, 10), (settings.StartingGold, settings.HomeCastleIncome, settings.ForwardCastleIncome,
            settings.CentreIncomeMultiplier, settings.BuybackBase, settings.BuybackPerRound));
    }

    public static IEnumerable<object[]> FieldNames() => Fields.Select(p => new object[] { p.Name });

    /// <summary>Changing any one inspector value changes the match settings, and nothing else.</summary>
    [Theory]
    [MemberData(nameof(FieldNames))]
    public void EveryInspectorValueReachesTheMatchSettings(string name)
    {
        var field = Fields.Single(p => p.Name == name);
        var changed = EconomyBalanceValues.Default with { };
        object value = field.PropertyType == typeof(bool)
            ? !(bool)field.GetValue(changed)!
            : (int)field.GetValue(changed)! + ((int)field.GetValue(changed)! >= 100 && name.Contains("Percent") ? -1 : 1);
        field.SetValue(changed, value);

        var settings = changed.ToSettings();
        var back = EconomyBalanceValues.From(settings);
        Assert.Equal(value, field.GetValue(back));
        Assert.Equal(changed, back);
        Assert.NotEqual(EconomyBalanceValues.Default, back);
    }

    [Fact]
    public void InvalidInspectorValuesAreRejectedWhenTheMatchStarts()
    {
        Assert.Throws<ArgumentException>(() => (EconomyBalanceValues.Default with { WeaponTier2Price = 50 }).ToSettings());
        Assert.Throws<ArgumentException>(() => (EconomyBalanceValues.Default with { WeaponTier3Power = 4 }).ToSettings());
        Assert.Throws<ArgumentOutOfRangeException>(() => (EconomyBalanceValues.Default with { EnemyRecoveryPercent = 150 }).ToSettings());
        Assert.Throws<ArgumentException>(() => (EconomyBalanceValues.Default with { MightBandPrice = 60 }).ToSettings());
    }

    /// <summary>Each value is exported, defaults from EconomyBalanceValues (never a second literal) and is copied in Values().</summary>
    [Theory]
    [MemberData(nameof(FieldNames))]
    public void TheGodotResourceExportsAndCopiesEveryValue(string name)
    {
        string source = Source("Scripts/Gameplay/Levels/BetaEconomySettings.cs");
        string type = Fields.Single(p => p.Name == name).PropertyType == typeof(bool) ? "bool" : "int";
        Assert.Matches(new Regex($@"\[Export[^\]]*\]\s*public {type} {name} \{{get;set;\}}=D\.{name};"), source);
        Assert.Matches(new Regex($@"\b{name}={name}\b"), source[source.IndexOf("Values()=>", StringComparison.Ordinal)..]);
    }

    [Fact]
    public void TheResourceGroupsMatchTheDesign()
    {
        string source = Source("Scripts/Gameplay/Levels/BetaEconomySettings.cs");
        var groups = Regex.Matches(source, "\\[ExportGroup\\(\"([^\"]+)\"\\)\\]").Select(m => m.Groups[1].Value);
        Assert.Equal(new[] { "Starting Treasury", "Combat Income", "Objective Income", "Weapon Prices", "Weapon Power",
            "Permanent Stat Items", "Buyback", "Loot", "Diagnostics" }, groups);
        Assert.DoesNotMatch(new Regex(@"\{get;set;\}=\d"), source.Replace("ShopEnabled {get;set;}=true", "")); // No literal defaults.
    }

    [Fact]
    public void TheBattleShopTestSceneOverridesOnlyItsStartingGold()
    {
        string scene = Source("Scenes/Tests/BattleShopTest.tscn");
        int start = scene.IndexOf("[sub_resource type=\"Resource\" id=\"Resource_economy\"]", StringComparison.Ordinal);
        Assert.True(start >= 0);
        int end = scene.IndexOf("\n[", start + 1, StringComparison.Ordinal);
        var assigned = scene[start..end].Split('\n').Skip(1).Where(l => l.Contains(" = ")).Select(l => l.Split(" = ")[0].Trim()).ToArray();
        Assert.Equal(new[] { "script", "StartingGold" }, assigned.Where(a => a != "metadata/_custom_type_script"));
        Assert.Contains("StartingGold = 300", scene[start..end]);
    }
}
