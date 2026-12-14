// Generated from Blender hand measurements by SourceAssets/CourtEquipment/catalog.py
using Godot;
using PawnsOfDivinity.Core.Combat;

namespace PawnsOfDivinity.Gameplay.Levels;

internal enum Socket { Right, Left, Back, Hip }
internal readonly record struct Grip(string Asset, Socket Slot, Vector3 Position, Quaternion Rotation, float Scale)
{
    public string Bone(string prefix) => prefix + (Slot switch
    {
        Socket.Right => "RightHand", Socket.Left => "LeftHand",
        Socket.Back => "Spine2", _ => "Hips"
    });

    public static Grip[] Loadout(string rig, WeaponCategory category) => (rig, category) switch
    {
        ("N64HoodedAssassin", WeaponCategory.Sword) => new Grip[]
        {
            new("Vesper", Socket.Right, new(-0.006073897f, 0.09681832f, 0.02239767f), new(0.7733421f, 0.633989f, 0f, 0f), 1f),
            new("Vesper", Socket.Left, new(0.003158256f, 0.09179272f, 0.01749104f), new(0f, 0f, 0.7733421f, 0.633989f), 1.000001f),
        },
        ("N64GentleGuardian", WeaponCategory.MagicScroll) => new Grip[]
        {
            new("Sunleaf", Socket.Right, new(0.002839142f, 0.115618f, 0.02536661f), new(0.5814263f, 0.4024221f, -0.5814263f, 0.4024221f), 1f),
        },
        ("N64Nigel", WeaponCategory.Axe) => new Grip[]
        {
            new("Sunder", Socket.Right, new(-2.316408f, 10.50276f, 3.512536f), new(0.1915184f, -0.4837133f, -0.7837781f, 0.3391666f), 100f),
        },
        ("N64BeothukSpiritGuardian", WeaponCategory.Bow) => new Grip[]
        {
            new("Rime", Socket.Left, new(-2.521227f, 7.984351f, 4.099707f), new(0.3959615f, 0.07110999f, -0.824459f, 0.3980266f), 100f),
        },
        ("N64GraveboundColossus", WeaponCategory.Lance) => new Grip[]
        {
            new("Spire", Socket.Right, new(-0.02271435f, 0.1794316f, 0.03957585f), new(0.6009849f, 0.3725818f, -0.5955606f, 0.3811924f), 1f),
            new("Chancel", Socket.Left, new(0.01462317f, 0.1339866f, 0.03870662f), new(-0.7005291f, 0.09622367f, 0.7005291f, 0.09622367f), 1f),
        },
        ("TimeWeaver", WeaponCategory.MagicScroll) => new Grip[]
        {
            new("Ember", Socket.Right, new(-0.008683671f, 0.1312053f, 0.03339267f), new(-0.05073583f, -0.640602f, -0.7374278f, 0.2079791f), 1f),
        },
        ("AssassinTextured", WeaponCategory.Sword) => new Grip[]
        {
            new("Vesper", Socket.Right, new(0.0112917f, 0.1334442f, 0.003728667f), new(0.03048978f, -0.1046275f, -0.7210597f, 0.6842487f), 1f),
            new("Vesper", Socket.Left, new(-0.02779661f, 0.1005296f, 0.02140357f), new(-0.7980064f, 0.6019194f, -0.00966327f, 0.02802814f), 1f),
        },
        ("SpiritGuardian", WeaponCategory.Bow) => new Grip[]
        {
            new("Rime", Socket.Left, new(-0.02185308f, 0.09879798f, 0.001046914f), new(-0.8362403f, 0.2463237f, 0.469956f, 0.1384492f), 1f),
        },
        ("GentleGuardian", WeaponCategory.MagicScroll) => new Grip[]
        {
            new("Sunleaf", Socket.Right, new(0.01956759f, 0.1254593f, 0.01014681f), new(-0.4191496f, -0.4262719f, -0.6382509f, 0.4850173f), 1f),
        },
        ("Nigel", WeaponCategory.Axe) => new Grip[]
        {
            new("Sunder", Socket.Right, new(0.001193327f, 0.1385702f, 0.04523411f), new(0.421786f, -0.3267747f, -0.6283889f, 0.5660761f), 1f),
        },
        ("Colossus", WeaponCategory.Lance) => new Grip[]
        {
            new("Spire", Socket.Right, new(0.01738727f, 0.1855528f, 0.02436615f), new(-0.2789125f, -0.3529626f, -0.824965f, 0.3421374f), 1.4f),
            new("Chancel", Socket.Left, new(-0.02792593f, 0.1758258f, 0.02164476f), new(-0.469321f, 0.08472467f, 0.8754278f, 0.07864943f), 1.4f),
        },
        _ => System.Array.Empty<Grip>()
    };
}
