using System;
using System.Collections.Generic;
using System.Linq;
using PawnsOfDivinity.Core.Characters;
using PawnsOfDivinity.Core.Neutral;

namespace PawnsOfDivinity.Gameplay.Levels;

/// <summary>
/// Lane goblins (team 0). They block their tile and can be attacked by either team, counter when attacked,
/// never activate, pay kill gold but no VP, and stand again on their own tile a few rounds after falling.
/// </summary>
public sealed partial class MobaHotseatSession
{
    public NeutralCampSettings NeutralCamps {get;}
    private readonly Dictionary<string,int> _neutralFellRound=new(StringComparer.Ordinal);

    public bool IsNeutral(Character unit)=>unit.TeamId==NeutralCampSettings.NeutralTeamId;
    public bool IsNeutral(string unitId)=>Characters.TryGetValue(unitId,out var unit)&&IsNeutral(unit);

    /// <summary>The round a fallen goblin is due back, or null while it stands.</summary>
    public int? NeutralReturnRound(string unitId)=>_neutralFellRound.TryGetValue(unitId,out int fell)?fell+NeutralCamps.RespawnRounds:null;

    private void NoteNeutralDefeats()
    {
        foreach(var goblin in Characters.Values.Where(c=>IsNeutral(c)&&c.IsDefeated))
            _neutralFellRound.TryAdd(goblin.Id,Round);
    }

    /// <summary>Preparation: a goblin returns to its authored tile at full health once due and the tile is free.</summary>
    private void PlaceNeutralRespawns()
    {
        NoteNeutralDefeats();
        var returned=new List<string>();
        foreach(var (id,fell) in _neutralFellRound.OrderBy(e=>e.Key,StringComparer.Ordinal).ToArray())
        {
            var goblin=Characters[id];var home=_startCells[id];
            if(Round<fell+NeutralCamps.RespawnRounds||MovementMap.IsOccupied(home))continue; // Waits while someone stands there.
            goblin.SetTacticalPosition(home);goblin.Revive();_lives[id]++;
            _neutralFellRound.Remove(id);returned.Add(id);
        }
        if(returned.Count>0)LastRespawned=LastRespawned.Concat(returned).ToArray();
    }
}
