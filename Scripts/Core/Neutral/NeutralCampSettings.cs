using System;
using PawnsOfDivinity.Core.Characters;
using PawnsOfDivinity.Core.Combat;

namespace PawnsOfDivinity.Core.Neutral;

/// <summary>
/// Neutral lane goblins (GAME_DESIGN §8, CONFIRMED 14 December 2026): they block their tile, never act, counter
/// when attacked, pay kill and engage gold but no VP, and return after a few rounds. Every number here is DEV:
/// stats are tuned so most champions defeat one with two basic attacks.
/// </summary>
public sealed record NeutralCampSettings
{
    /// <summary>The fixture DefinitionId that marks a scene unit as a neutral goblin.</summary>
    public const string GoblinDefinitionId = "court_goblin";
    /// <summary>Neutral units belong to no player.</summary>
    public const int NeutralTeamId = 0;

    public string Name { get; init; } = "Court Scavenger";
    public CharacterStats Stats { get; init; } = new(
        MaxHealth: 28, Strength: 10, Defense: 4, Intelligence: 2, Resistance: 4, Wisdom: 2, Speed: 10, Movement: 0);
    /// <summary>Claws: no weapon-triangle effect, melee only, so bows and range-2 casters strike without a counter.</summary>
    public AttackConfiguration Attack { get; init; } = new(AttackType.Physical, WeaponCategory.Unarmed, 3, 90, 1, 1);
    /// <summary>A goblin defeated in round R stands again at the start of round R + RespawnRounds, if its tile is free.</summary>
    public int RespawnRounds { get; init; } = 3;

    public static NeutralCampSettings Default { get; } = new();

    public void Validate()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(Name);
        ArgumentNullException.ThrowIfNull(Stats);
        ArgumentNullException.ThrowIfNull(Attack);
        if (Stats.MaxHealth < 1) throw new ArgumentOutOfRangeException(nameof(Stats), "Goblins need at least 1 HP.");
        if (RespawnRounds < 1) throw new ArgumentOutOfRangeException(nameof(RespawnRounds), "Goblins return no sooner than the next round.");
    }

    public CharacterDefinition CreateDefinition() =>
        new(GoblinDefinitionId, Name, "A neutral goblin scavenger. Counters when attacked; never acts on its own.", Stats);
}
