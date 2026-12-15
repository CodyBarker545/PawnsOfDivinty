using System;
using System.Collections.Generic;
using System.Linq;

namespace PawnsOfDivinity.Gameplay.Levels;

/// <summary>Read-only HUD data. No action eligibility, combat, equipment or timer rules live here.</summary>
public sealed record MobaHudPresentation(string Name,string Team,string Health,float HealthFraction,
    string Readiness,string Stats,string Effects,string Inventory)
{
    public static MobaHudPresentation Capture(MobaHotseatSession session)
    {
        if(session.SelectedCharacter is not { } c)return new("No unit selected","Select a friendly unit","—",0,
            "Awaiting selection","STR —    DEF —    INT —    RES —\nWIS —    SPD —    MOV —","No active unit","Equipment / items\nSelect a unit to inspect.\nInventory management unavailable.");
        return Capture(session,c.Id);
    }
    /// <summary>The same read-only summary for any unit, used by the hover inspection card.</summary>
    public static MobaHudPresentation Capture(MobaHotseatSession session,string characterId)
    {
        var c=session.Characters[characterId];
        var s=session.Capture(c.Id);var b=c.BaseStats;
        var cooldowns=c.Cooldowns.Cooldowns.OrderBy(e=>e.Key,StringComparer.Ordinal).Select(e=>$"{c.Definition!.Abilities.FirstOrDefault(a=>a.Id==e.Key)?.DisplayName??e.Key}: {(e.Value.ReadyRound>session.Round?$"R{e.Value.ReadyRound}":"ready")}");
        var effects=s.Statuses.Concat(cooldowns).ToArray();
        if(session.IsNeutral(c))return new(c.Name,"NEUTRAL",$"{s.HP} / {s.MaxHP} HP · SHD {s.ShieldHP}",(float)s.HP/s.MaxHP,
            s.Defeated?"DEFEATED":"Counters when attacked",
            $"STR {b.Strength}    DEF {c.EffectiveDefense}    INT {b.Intelligence}    RES {c.EffectiveResistance}\nSPD {b.Speed}    Kill: +{session.Economy.Settings.KillGold}g, no VP",
            s.Statuses.Count==0?"No active statuses":string.Join(" · ",s.Statuses),"Claws");
        return new(c.Name,MobaForecastLine.Team(c.TeamId)+" TEAM",$"{s.HP} / {s.MaxHP} HP · SHD {s.ShieldHP}",
            (float)s.HP/s.MaxHP,s.Defeated?"DEFEATED":s.HasActed?"ACTIVATED":session.Activations.ActiveCharacter==c?"ACTIVE":"READY",
            $"STR {b.Strength}    DEF {c.EffectiveDefense}    INT {b.Intelligence}    RES {c.EffectiveResistance}\nWIS {b.Wisdom}    SPD {b.Speed}    MOV {s.Movement}"+(session.SelectedCharacter==c?$"  ({session.RemainingMovement} available)":""),
            effects.Length==0?"No active statuses or cooldowns":string.Join(" · ",effects),
            $"Scroll: {c.EquippedScroll?.DisplayName??"none equipped"}\nDEV combat loadout in use.\nItem management unavailable.");
    }
}

/// <summary>One line of the battle forecast: who hits whom, in words. Numbers come straight from the preview.</summary>
public sealed record MobaForecastLine(string Text,string Damage,string HitChance,bool FromAttacker,bool Strikes=true)
{
    public static string Team(int teamId)=>teamId switch {1=>"BLUE",2=>"RED",_=>"NEUTRAL"};
    public static IReadOnlyList<MobaForecastLine> Build(MobaAttackPreview preview,int attackerTeam,int defenderTeam)
    {
        var lines=new List<MobaForecastLine>();
        foreach(var strike in preview.Strikes)
        {
            bool attacking=strike.ActorId==preview.ActorId;
            string dealer=Team(attacking?attackerTeam:defenderTeam),receiver=Team(attacking?defenderTeam:attackerTeam);
            string text=strike.Kind switch
            {
                "Attack"=>$"{dealer} attacks {receiver}",
                "Counter"=>$"{dealer} counters {receiver}",
                "Follow-up"=>$"{dealer} hits {receiver} again",
                _=>$"{dealer} → {receiver}: {strike.Kind}"
            };
            lines.Add(new(text,strike.Damage.ToString(),strike.HitChance+"%",attacking));
        }
        if(lines.Count>0&&preview.Strikes.All(strike=>strike.Kind!="Counter"))
            lines.Insert(1,new($"{Team(defenderTeam)} cannot counter","—","—",false,false));
        return lines;
    }
}

/// <summary>Bounded HUD reservation in viewport coordinates, independent of tactical coordinates.</summary>
public readonly record struct MobaHudMetrics(double Width,double Height,double Top,double Bottom)
{
    public double BattlefieldHeight=>Height-Top-Bottom;
    public static MobaHudMetrics For(double width,double height)
    {
        if(!double.IsFinite(width)||!double.IsFinite(height)||width<1280||height<720)throw new ArgumentOutOfRangeException(nameof(width),"Tactical HUD requires at least 1280×720 logical pixels.");
        return new(width,height,54,Math.Clamp(height*.30,228,280));
    }
    public bool ContainsBattlefield(double x,double y)=>x>=0&&x<Width&&y>=Top&&y<Height-Bottom;
}
