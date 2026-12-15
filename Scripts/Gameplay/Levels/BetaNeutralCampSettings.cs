using Godot;
using PawnsOfDivinity.Core.Characters;
using PawnsOfDivinity.Core.Combat;
using PawnsOfDivinity.Core.Neutral;

/// <summary>Inspector-editable DEV goblin values (GAME_DESIGN §2). Copied into an immutable NeutralCampSettings at launch.</summary>
[Tool,GlobalClass]
public partial class BetaNeutralCampSettings : Resource
{
    private static readonly NeutralCampSettings D=NeutralCampSettings.Default;
    [Export(PropertyHint.Range,"1,200,1")] public int MaxHealth {get;set;}=D.Stats.MaxHealth;
    [Export(PropertyHint.Range,"0,50,1")] public int Strength {get;set;}=D.Stats.Strength;
    [Export(PropertyHint.Range,"0,50,1")] public int Defense {get;set;}=D.Stats.Defense;
    [Export(PropertyHint.Range,"0,50,1")] public int Resistance {get;set;}=D.Stats.Resistance;
    [Export(PropertyHint.Range,"0,50,1")] public int Speed {get;set;}=D.Stats.Speed;
    [Export(PropertyHint.Range,"0,30,1")] public int ClawPower {get;set;}=D.Attack.Power;
    [Export(PropertyHint.Range,"0,100,1")] public int ClawAccuracy {get;set;}=D.Attack.BaseAccuracy;
    [Export(PropertyHint.Range,"1,10,1")] public int RespawnRounds {get;set;}=D.RespawnRounds;

    public NeutralCampSettings Snapshot()
    {
        var settings=D with
        {
            Stats=new CharacterStats(MaxHealth,Strength,Defense,D.Stats.Intelligence,Resistance,D.Stats.Wisdom,Speed,D.Stats.Movement),
            Attack=AttackConfiguration.CreateUnarmed(ClawPower,ClawAccuracy),
            RespawnRounds=RespawnRounds
        };
        settings.Validate();
        return settings;
    }
}
