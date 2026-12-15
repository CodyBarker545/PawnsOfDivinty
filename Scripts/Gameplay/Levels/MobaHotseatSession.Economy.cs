using System;
using System.Collections.Generic;
using System.Linq;
using PawnsOfDivinity.Core.Abilities;
using PawnsOfDivinity.Core.Characters;
using PawnsOfDivinity.Core.Combat;
using PawnsOfDivinity.Core.Economy;
using PawnsOfDivinity.Core.Equipment;
using PawnsOfDivinity.Core.Turns;

namespace PawnsOfDivinity.Gameplay.Levels;

/// <summary>One unit's row in the shop, read from the real economy and character.</summary>
public sealed record MobaShopUnit(string Id,string Name,bool Defeated,bool ReturningThisRound,string Weapon,int WeaponValue,
    string? NextWeapon,int? NextWeaponPrice,int? BuybackPrice,IReadOnlyList<MobaShopStat> Stats,bool StatBoughtThisRound=false);
public sealed record MobaShopStat(StatUpgradeKind Kind,string Name,string Effect,int Owned,int MaxCopies,int? Price);

/// <summary>
/// Gold, the between-round shop, loot piles and buyback. The economy core owns every number; this adapter decides
/// when events happen: who started a fight, who scored a kill, where a unit ended its move, and when the shop opens.
/// </summary>
public sealed partial class MobaHotseatSession
{
    public MatchEconomy Economy {get;private set;}=null!;
    /// <summary>When on, each round after the first stops at the Shop phase until both teams press Done.</summary>
    public bool PauseForShop {get;private set;}
    /// <summary>The team currently shopping, or null when the shop is closed.</summary>
    public int? ShoppingTeam {get;private set;}
    public bool ShopOpen=>ShoppingTeam is not null;
    private readonly HashSet<int> _shopDone=new();
    private bool _requestedShopPause;
    private int _shopClosedRound;
    private IRandomIndexProvider _placementRandom=null!;
    private readonly Dictionary<string,int> _lives=new(StringComparer.Ordinal);
    private readonly Dictionary<string,GridPosition> _startCells=new(StringComparer.Ordinal);
    private readonly List<string> _economyLog=new();
    private readonly List<EconomyRoundRecord> _economyRounds=new();
    /// <summary>Diagnostics only: board state at the end of each round, after round-end income.</summary>
    public IReadOnlyList<EconomyRoundRecord> EconomyRounds=>_economyRounds.AsReadOnly();
    public IReadOnlyList<EconomyTeamRound> EconomyReportRows()=>EconomyReport.Rows(Economy.Ledger,_economyRounds);
    public EconomyMatchSummary EconomySummary()=>EconomyReport.Summary(Economy.Ledger,_economyRounds,Victory.IsFinished,Victory.WinnerTeamId,Economy.HighestWeaponTier);
    private void RecordEconomyRound()=>_economyRounds.Add(new(Round,
        Characters.Values.Count(c=>c.TeamId==1&&!c.IsDefeated),Characters.Values.Count(c=>c.TeamId==2&&!c.IsDefeated),Victory.BlueVP,Victory.RedVP));
    /// <summary>Plain-language gold events for the HUD, newest last.</summary>
    public IReadOnlyList<string> EconomyLog=>_economyLog.AsReadOnly();
    /// <summary>Units placed back on the board by the most recent round start, so the view can move their models.</summary>
    public IReadOnlyList<string> LastRespawned {get;private set;}=Array.Empty<string>();

    private void InitializeEconomy(EconomySettings? settings,bool pauseForShop,IRandomIndexProvider? placementRandom)
    {
        Economy=new(settings);_requestedShopPause=pauseForShop;PauseForShop=pauseForShop&&!FreeTesting;
        _placementRandom=placementRandom??new SystemRandomIndexProvider(new Random());
        foreach(var fixture in _layout.Fixtures){_startCells[fixture.CharacterId]=fixture.Cell;_lives[fixture.CharacterId]=0;}
    }

    /// <summary>The unit's weapon with its bought tier applied. Disarm still decides whether it can be used.</summary>
    public AttackConfiguration Loadout(string fixtureId)
    {
        var start=_loadouts[fixtureId];int bonus=Economy.WeaponPowerBonus(fixtureId);
        return bonus==0?start:new(start.Type,start.Category,checked(start.Power+bonus),start.BaseAccuracy,start.MinimumRange,start.MaximumRange);
    }
    public string WeaponName(string fixtureId)=>MatchEconomy.WeaponName(_loadouts[fixtureId].Category,Economy.WeaponTierOf(fixtureId));

    private void LogGold(string text)=>_economyLog.Add($"R{Round}: {text}");

    private void RecordEngagementGold(Character attacker)
    {
        Economy.RecordEngagement(attacker,Round);
        if(Economy.Settings.EngageGold>0)LogGold($"{Team(attacker.TeamId)} +{Economy.Settings.EngageGold}g · {attacker.Name} started a fight");
    }
    private void RecordKillGold(int team,Character victim)
    {
        Economy.RecordKill(team,victim,Round);
        if(Economy.Settings.KillGold>0)LogGold($"{Team(team)} +{Economy.Settings.KillGold}g · defeated {victim.Name}");
    }
    private string DefeatKey(string id)=>$"{id}:{_lives[id]}";

    /// <summary>Drops loot for every unit that has fallen since the last check. Safe to call repeatedly.</summary>
    private void DropLootForNewDefeats()
    {
        NoteNeutralDefeats();
        foreach(var unit in Characters.Values.Where(c=>c.IsDefeated).OrderBy(c=>c.Id,StringComparer.Ordinal))
            if(Economy.HandleDefeat(unit,Round) is { } pile)
                LogGold($"{unit.Name} fell and dropped {pile.Value}g at ({pile.Cell.X}, {pile.Cell.Y})");
    }

    /// <summary>Ending a move or teleport on a pile's tile collects it. Passing through does not.</summary>
    private void CollectLoot(Character unit)
    {
        DropLootForNewDefeats();
        foreach(var taken in Economy.CollectAt(unit,Round))
            LogGold(taken.RecoveredOwnGold
                ?$"{Team(unit.TeamId)} +{taken.GoldPaid}g · {unit.Name} recovered its team's fallen gold"
                :$"{Team(unit.TeamId)} +{taken.GoldPaid}g · {unit.Name} looted {taken.Pile.Value}g of enemy gold");
    }

    private void RecordRoundIncome()
    {
        foreach(int team in new[]{1,2})
        {
            int castles=_layout.Castles.Count(c=>!c.IsHome&&Control.Castle(c.Id) is {Contested:false} zone&&zone.OwnerTeamId==team);
            bool centre=Control.Objective is {Contested:false} objective&&objective.OwnerTeamId==team;
            // Home castles cannot be captured, but any enemy standing inside one stops its base income.
            bool home=_layout.Castles.Any(c=>c.IsHome&&Control.Castle(c.Id) is {Contested:false} zone&&zone.OwnerTeamId==team
                &&(zone.OccupyingTeamId is null||zone.OccupyingTeamId==team));
            int paid=Economy.RecordRoundIncome(team,castles,centre,Round,home);
            if(paid>0)LogGold($"{Team(team)} +{paid}g · {(home?"home":"home contested")}, {castles} fort{(castles==1?"":"s")}{(centre?", centre":"")}");
        }
    }

    private void ExpireLoot()
    {
        foreach(var pile in Economy.ExpireLoot(Round))
            LogGold($"{pile.Value}g at ({pile.Cell.X}, {pile.Cell.Y}) was lost");
    }

    private bool ShopDueThisRound=>PauseForShop&&!Victory.IsFinished&&_shopClosedRound!=Round
        &&(Round>1||Economy.Settings.OpenShopBeforeFirstRound);

    private void OpenShop()
    {
        _shopDone.Clear();
        ShoppingTeam=StartingPlayer;
    }

    // ---- Shop commands --------------------------------------------------------------------------------------------

    private BattlefieldCommandResult? ShopRejection(string unitId,out Character unit)
    {
        unit=null!;
        if(!ShopOpen)return new(BattlefieldOutcome.Rejected,"The shop is closed.");
        if(!Characters.TryGetValue(unitId,out var found))return new(BattlefieldOutcome.Rejected,"Unknown unit.");
        if(found.TeamId!=ShoppingTeam)return new(BattlefieldOutcome.Rejected,"That unit belongs to the other team.");
        unit=found;return null;
    }
    private static BattlefieldCommandResult Report(ShopResult result)=>new(result.Succeeded?BattlefieldOutcome.Completed:BattlefieldOutcome.Rejected,result.Reason);

    public BattlefieldCommandResult ShopBuyWeapon(string unitId)
    {
        if(ShopRejection(unitId,out var unit) is { } no)return no;
        var result=Economy.BuyWeaponUpgrade(unit,Round);
        if(result.Succeeded)LogGold($"{Team(unit.TeamId)} −{result.Spent}g · {unit.Name} bought {WeaponName(unit.Id)}");
        return Report(result);
    }
    public BattlefieldCommandResult ShopBuyStat(string unitId,StatUpgradeKind kind)
    {
        if(ShopRejection(unitId,out var unit) is { } no)return no;
        var result=Economy.BuyStat(unit,kind,Round);
        if(result.Succeeded)LogGold($"{Team(unit.TeamId)} −{result.Spent}g · {unit.Name} bought {Economy.Offer(kind).Name}");
        return Report(result);
    }
    public BattlefieldCommandResult ShopBuyBack(string unitId)
    {
        if(ShopRejection(unitId,out var unit) is { } no)return no;
        var result=Economy.BuyBack(unit,Round);
        if(result.Succeeded)LogGold($"{Team(unit.TeamId)} −{result.Spent}g · bought back {unit.Name}");
        return Report(result);
    }

    /// <summary>The shopping team is finished. The other team shops next; after both, the round starts.</summary>
    public BattlefieldCommandResult FinishShopping()
    {
        using var timing=BeginTimedCommand();
        if(!timing.Accepted||ShoppingTeam is not { } team)return new(BattlefieldOutcome.Rejected,"The shop is closed.");
        _shopDone.Add(team);
        int other=team==1?2:1;
        if(!_shopDone.Contains(other)){ShoppingTeam=other;return new(BattlefieldOutcome.Completed,$"{Team(other)} team: your turn to shop.");}
        ShoppingTeam=null;_shopClosedRound=Round;
        PrepareCurrentRound();
        string back=LastRespawned.Count==0?"":" Returned: "+string.Join(", ",LastRespawned.Select(id=>Characters[id].Name))+".";
        return new(BattlefieldOutcome.Completed,$"Shop closed. Round {Round} begins.{back}");
    }

    /// <summary>Everything the shopping team can buy for each of its units, with current prices.</summary>
    public IReadOnlyList<MobaShopUnit> ShopOffers(int teamId)
    {
        int round=Round;
        return Characters.Values.Where(c=>c.TeamId==teamId).OrderBy(c=>c.Id,StringComparer.Ordinal).Select(c=>
        {
            var next=Economy.NextWeapon(c.Id);
            var stats=Economy.Settings.StatOffers.Select(o=>new MobaShopStat(o.Kind,o.Name,MatchEconomy.Describe(o),
                Economy.StatCopies(c.Id,o.Kind),o.MaxCopies,Economy.StatPrice(c.Id,o.Kind))).ToArray();
            bool returning=Economy.IsBuybackPending(c.Id);
            return new MobaShopUnit(c.Id,c.Name,c.IsDefeated,returning,WeaponName(c.Id),Economy.WeaponValue(c.Id),
                next is null?null:MatchEconomy.WeaponName(_loadouts[c.Id].Category,next.Tier)+$" (+{next.PowerBonus} Power)",
                Economy.WeaponUpgradePrice(c.Id),c.IsDefeated&&!returning?Economy.BuybackPrice(round):null,stats,Economy.BoughtStatThisRound(c.Id,round));
        }).ToArray();
    }

    // ---- Buyback placement (Preparation) --------------------------------------------------------------------------

    /// <summary>Original start tile if free; else the nearest free tile of its deployment zone; else the nearest free tile anywhere.</summary>
    private void PlaceBuybacks()
    {
        var placed=new List<string>();
        foreach(var id in Economy.PendingBuybacks.OrderBy(id=>id,StringComparer.Ordinal).ToArray())
        {
            var unit=Characters[id];
            if(RespawnCell(unit) is not { } cell){LogGold($"{unit.Name} could not return: no free tile.");continue;} // UNRESOLVED (§9): board full.
            unit.SetTacticalPosition(cell);unit.Revive();Economy.CompleteBuyback(unit);_lives[id]++;
            placed.Add(id);LogGold($"{unit.Name} returned at ({cell.X}, {cell.Y})");
        }
        LastRespawned=placed.AsReadOnly();
    }
    private GridPosition? RespawnCell(Character unit)
    {
        var start=_startCells[unit.Id];
        bool Free(GridPosition c)=>MovementMap.IsValidPosition(c)==true&&!MovementMap.IsOccupied(c);
        if(Free(start))return start;
        GridPosition? Nearest(IEnumerable<GridPosition> cells)
        {
            var open=cells.Where(Free).ToArray();if(open.Length==0)return null;
            long best=open.Min(c=>c.ManhattanDistanceTo(start));
            var ties=open.Where(c=>c.ManhattanDistanceTo(start)==best).OrderBy(c=>c.Y).ThenBy(c=>c.X).ToArray();
            return ties[ties.Length==1?0:_placementRandom.NextIndex(ties.Length)];
        }
        return (DeploymentZone(unit) is { } zone?Nearest(zone):null)??Nearest(_layout.Board.Cells);
    }
    /// <summary>The team's authored start region; otherwise the castle deployment tiles it started in, or its home castle's.</summary>
    public IReadOnlySet<GridPosition>? DeploymentZone(Character unit)
    {
        if(_layout.SpawnZones.TryGetValue(unit.TeamId,out var spawn))return spawn;
        var start=_startCells[unit.Id];
        return (_layout.Castles.FirstOrDefault(c=>c.DeploymentCells.Contains(start))
            ??_layout.Castles.FirstOrDefault(c=>c.IsHome&&c.InitialTeamId==unit.TeamId))?.DeploymentCells;
    }

    private static string Team(int team)=>team==1?"Blue":"Red";
}
