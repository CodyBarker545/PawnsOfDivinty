using System;
using System.Collections.Generic;
using System.Linq;
using PawnsOfDivinity.Core.Abilities;
using PawnsOfDivinity.Core.Characters.Definitions;

namespace PawnsOfDivinity.Gameplay.Levels;

/// <summary>Something a player put on the board: where it is, whose it is and the last round it stays.</summary>
public sealed record MobaFieldInfo(string Id, string Name, int TeamId, int LastRound, IReadOnlyList<GridPosition> Tiles);

public sealed partial class MobaHotseatSession
{
    public WailingRampartService Walls { get; } = new();
    public SpiritFrostService Ice { get; } = new(terrainPenalty: true);
    public bool VerticalWall { get; set; }
    private string _fieldId = "";
    public string? MatchAbility => MatchAbilityFor(SelectedCharacter?.Definition?.Id);
    public static string? MatchAbilityFor(string? definitionId) => definitionId switch
    {
        "hooded_assassin" => HoodedAssassin.SmokeBombId,
        "gentle_guardian" => GentleGuardian.HealingLightId,
        "gravebound_colossus" => GraveboundColossus.WailingRampartId,
        "beothuk_spirit_guardian" => BeothukSpiritGuardian.SpiritFrostId,
        "nigel" => Nigel.ProvokingRoarId,
        _ => null
    };

    public IEnumerable<MobaFieldInfo> ActiveFields =>
        Walls.ActiveAreas.Select(a => new MobaFieldInfo(a.Id, "Spectral Wall", a.OwnerTeamId, a.ExpirationRound, a.Tiles))
            .Concat(Ice.ActiveAreas.Select(a => new MobaFieldInfo(a.Id, "Spirit Frost", a.OwnerTeamId, a.ExpirationRound, a.Tiles)))
            .Concat(Smoke.ActiveAreas.Select(a => new MobaFieldInfo(a.Id, "Smoke", Characters[a.OwnerCharacterId].TeamId, a.ExpirationRound, a.Tiles)));

    private static string Explain(WailingRampartRejectionReason? reason) => reason switch
    {
        WailingRampartRejectionReason.OccupiedTile => "A unit is standing in the way.",
        WailingRampartRejectionReason.OutsideRange => "The nearest wall tile must be 1 to 4 tiles from the Colossus.",
        WailingRampartRejectionReason.InvalidPosition or WailingRampartRejectionReason.IllegalTerrain => "The wall needs three open tiles.",
        WailingRampartRejectionReason.OverlapUnresolved => "Walls cannot overlap.",
        WailingRampartRejectionReason.PlacementRulesUnresolved => "Walls cannot be placed on ice.",
        null => "The ability is not available.",
        _ => $"Not possible here ({reason})."
    };

    private static string Explain(SpiritFrostReason? reason) => reason switch
    {
        SpiritFrostReason.InvalidPosition or SpiritFrostReason.IllegalTerrain => "The ice needs six open tiles in that direction.",
        SpiritFrostReason.OverlapUnresolved => "Ice fields cannot overlap.",
        SpiritFrostReason.PlacementRulesUnresolved => "Ice cannot be placed on a wall.",
        null => "The ability is not available.",
        _ => $"Not possible here ({reason})."
    };

    private MobaAbilityPreview FieldAbility(GridPosition? destination, bool execute)
    {
        var id = TargetedAbilityId!;
        MobaAbilityPreview Report(bool ok, string text, params GridPosition[] cells) =>
            new(ok ? BattlefieldOutcome.Ready : BattlefieldOutcome.Rejected, text, id, cells, destination);
        if ((!execute && !CanAttack) || SelectedCharacter is not { TacticalPosition: { } origin } actor ||
            Activations.ActiveCharacter != actor || id != MatchAbility || !_developmentOpenTargeting)
            return Report(false, "Targeting unavailable.");
        var use = new AbilityUse(actor, id, Activations);
        if (id == Nigel.ProvokingRoarId)
        {
            var roar = new ProvokingRoarAbilityExecutor(allowEmpty: true);
            var rules = new AbilityTargetingConstraints(AbilityTargetType.Character, false, AbilityTargetTeam.Enemy, true, false, false, false);
            var result = execute ? roar.Execute(use, rules, effectId: _fieldId) : roar.Preview(use, rules, effectId: _fieldId);
            var area = (from x in Enumerable.Range(origin.X-2,5)
                        from y in Enumerable.Range(origin.Y-2,5)
                        let cell = new GridPosition(x,y)
                        where origin.ManhattanDistanceTo(cell)<=2 && _layout.Board.Contains(cell)
                        select cell).ToArray();
            int taunts = result.ProspectiveRecipientIds.Count;
            return Report(execute ? result.Succeeded : result.CanExecute, "Provoking Roar · " + (taunts == 0
                ? "taunts nobody new. Still uses the action and cooldown."
                : $"taunts {taunts} {(taunts == 1 ? "enemy" : "enemies")}."), area) with { AffectedIds = result.ProspectiveRecipientIds };
        }
        if (destination is not { } center || !_layout.Board.Contains(center)) return Report(false, "Choose a tile.");
        if (id == GraveboundColossus.WailingRampartId)
        {
            var tiles = Enumerable.Range(-1,3).Select(i => VerticalWall
                ? new GridPosition(center.X,center.Y+i) : new GridPosition(center.X+i,center.Y)).ToArray();
            var wall = new WailingRampartAbilityExecutor(Walls);
            var result = execute ? wall.Execute(use,_fieldId,tiles,MovementMap) : wall.Preview(use,_fieldId,tiles,MovementMap);
            bool ok = execute ? result.Succeeded : result.CanExecute;
            return Report(ok, ok ? "Spectral Wall · blocks enemy movement through next round." :
                Explain(result.Placement?.RejectionReason), tiles);
        }
        int dx = center.X-origin.X, dy = center.Y-origin.Y;
        if (Math.Abs(dx)==Math.Abs(dy)) return Report(false,"Choose north, south, east or west.");
        var direction = Math.Abs(dx)>Math.Abs(dy) ? new GridPosition(Math.Sign(dx),0) : new GridPosition(0,Math.Sign(dy));
        var frost = new SpiritFrostAbilityExecutor(Ice);
        var cast = execute ? frost.Execute(use,_fieldId,direction,MovementMap) : frost.Preview(use,_fieldId,direction,MovementMap);
        bool legal = execute ? cast.Succeeded : cast.CanExecute;
        var slowed = (cast.Placement?.AffectedCharacterIds ?? Array.Empty<string>()).Where(unit => Characters[unit].TeamId != actor.TeamId).ToArray();
        return Report(legal, legal ? "Spirit Frost · enemies lose 2 MOV once per move." : Explain(cast.Placement?.RejectionReason),
            cast.Placement?.ProposedArea?.Tiles.ToArray() ?? Array.Empty<GridPosition>()) with { AffectedIds = slowed };
    }
}
