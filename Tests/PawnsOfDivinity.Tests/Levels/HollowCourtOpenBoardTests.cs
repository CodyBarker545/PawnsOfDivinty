using PawnsOfDivinity.Core.Abilities;
using PawnsOfDivinity.Gameplay.Levels;
using Xunit;

namespace PawnsOfDivinity.Tests.Levels;

/// <summary>On the live map only the sixteen visible pillars block movement.</summary>
public class HollowCourtOpenBoardTests
{
    private static readonly MobaBetaLayout Map = AuthoredBetaScene.HollowCourt.Value;
    private static readonly HashSet<GridPosition> Pillars =
        (from x in new[] {0,3,26,29} from y in new[] {7,13} select new GridPosition(x,y))
        .Concat(from x in new[] {6,11,18,23} from y in new[] {8,14} select new GridPosition(x,y)).ToHashSet();

    [Fact]
    public void OnlyPillarsBlockMovement()
    {
        Assert.True(Map.Obstacles.SetEquals(Pillars));
        Assert.Equal(584,Map.Reachable(Map.Fixtures[0].Cell).Count);
    }

    [Fact]
    public void EveryStepBetweenOpenTilesCostsOne()
    {
        var session = new MobaHotseatSession(Map);
        var actor = session.Characters.Values.First();
        foreach (var cell in Map.Board.Cells.Where(Map.Walkable))
            foreach (var next in new[] {new GridPosition(cell.X+1,cell.Y),new(cell.X,cell.Y+1)}.Where(Map.Walkable))
            {
                Assert.Equal(1,session.MovementMap.GetStepCost(actor,cell,next));
                Assert.Equal(1,session.MovementMap.GetStepCost(actor,next,cell));
            }
    }

    [Fact]
    public void RemovedWallsNoLongerBlockSightAndTreesArePassable()
    {
        foreach (var cell in new GridPosition[] {new(6,9),new(13,8),new(17,14),new(23,12)}) Assert.DoesNotContain(cell,Map.SightBlockers);
        Assert.All(Map.Terrain.Where(t => t.Value is "tree" or "bush"),t => Assert.True(Map.Walkable(t.Key)));
    }
}
