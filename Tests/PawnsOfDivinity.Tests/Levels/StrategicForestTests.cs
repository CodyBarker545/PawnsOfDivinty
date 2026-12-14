using System.Linq;
using PawnsOfDivinity.Gameplay;
using PawnsOfDivinity.Gameplay.Levels;
using Xunit;
using Cell = PawnsOfDivinity.Core.Abilities.GridPosition;

namespace PawnsOfDivinity.Tests.Levels;

public class StrategicForestTests
{
    [Fact]
    public void ExistingMirroredForestPreservesItsMixedSightPolicy()
    {
        var map=AuthoredBetaScene.Cliffside.Value;
        var forest=map.Terrain.Where(p=>p.Key.Y<=7&&p.Value is "tree" or "bush").ToArray();
        Assert.Equal(36,forest.Count(p=>p.Value=="tree"));Assert.Equal(50,forest.Count(p=>p.Value=="bush"));
        Assert.Equal(14,forest.Count(p=>map.SightBlockers.Contains(p.Key)));
        foreach(var (cell,tag) in forest)
        {
            var mirror=map.Board.Mirror(cell);
            Assert.Equal(tag,map.Terrain[mirror]);Assert.True(map.Walkable(cell));
            Assert.Equal(map.SightBlockers.Contains(cell),map.SightBlockers.Contains(mirror));
            Assert.Equal(0,map.Elevations[cell]);
        }
    }
    [Theory]
    [InlineData(1,1,1)]
    [InlineData(2,28,1)]
    [InlineData(1,2,1)]
    [InlineData(2,27,1)]
    public void BothTeamsCanEnterAndOccupyTreeAndBushAtOrdinaryCost(int team,int x,int y)
    {
        var map=AuthoredBetaScene.Cliffside.Value;var session=new MobaHotseatSession(map,team);
        var id=team==1?"hooded_assassin":"nigel";var actor=session.Characters[id];var goal=new Cell(x,y);
        actor.SetTacticalPosition(new(x+(team==1?-1:1),y));session.Select(id);
        var result=session.MoveTo(goal);
        Assert.Equal(MovementOutcome.Completed,result.Outcome);Assert.Equal(1,result.TraversedCost);
        Assert.Equal(goal,actor.TacticalPosition);Assert.True(session.MovementMap.IsOccupied(goal));
        Assert.Contains(map.Terrain[goal],new[]{"tree","bush"});
    }
}
