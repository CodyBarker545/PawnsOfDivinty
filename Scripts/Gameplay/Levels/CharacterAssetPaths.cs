using System.Collections.Generic;

namespace PawnsOfDivinity.Gameplay.Levels;

/// <summary>
/// Runtime locations of character presentation assets (models, clips, shading masks, weapons).
/// Layout: Assets/Characters/&lt;Owner&gt;/{Models,Models/Legacy,Animations/{Cinematic,Court,Mixamo,Mixamo/Legacy},Textures};
/// weapons in Assets/Weapons. Ownership mirrors "owners" in Pipeline/asset_policy.json.
/// Presentation only: nothing here affects gameplay.
/// </summary>
public static class CharacterAssetPaths
{
    public const string CharactersRoot = "res://Assets/Characters";
    public const string WeaponsRoot = "res://Assets/Weapons";

    // Legacy MobaBeta model names (development test scene) and their owning character.
    private static readonly Dictionary<string, string> LegacyOwners = new()
    {
        ["AssassinTextured"] = "HoodedAssassin", ["Assassin"] = "HoodedAssassin",
        ["GentleGuardian"] = "GentleGuardian", ["Nigel"] = "Nigel", ["Colossus"] = "GraveboundColossus",
        ["SpiritGuardian"] = "BeothukSpiritGuardian", ["TimeWeaver"] = "TimeWeaver",
    };

    /// <summary>True for MobaBeta-era models kept under Models/Legacy.</summary>
    public static bool IsLegacy(string modelName) => LegacyOwners.ContainsKey(modelName);

    /// <summary>Owning character folder for a model file name without extension (N64Nigel → Nigel).</summary>
    public static string Owner(string modelName) =>
        LegacyOwners.TryGetValue(modelName, out var owner) ? owner :
        modelName.StartsWith("N64", System.StringComparison.Ordinal) ? modelName[3..] : modelName;

    public static string Folder(string modelName) => $"{CharactersRoot}/{Owner(modelName)}";

    public static string Model(string modelName) =>
        $"{Folder(modelName)}/Models/{(IsLegacy(modelName) ? "Legacy/" : "")}{modelName}.glb";

    public static string Cinematic(string modelName) => $"{Folder(modelName)}/Animations/Cinematic/{modelName}.scn";

    public static string MixamoLibrary(string modelName) =>
        $"{Folder(modelName)}/Animations/Mixamo/{(IsLegacy(modelName) ? "Legacy/" : "")}{modelName}.tres";

    public static string CourtLibrary(string modelName) => $"{Folder(modelName)}/Animations/Court/{modelName}.tres";

    public static string CourtGraph(string modelName) => $"{Folder(modelName)}/Animations/Court/{modelName}Tree.tres";

    public static string Weapon(string asset) => $"{WeaponsRoot}/{asset}.glb";
}
