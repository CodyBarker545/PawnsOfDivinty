using PawnsOfDivinity.Core.Abilities;
using PawnsOfDivinity.Gameplay;
using PawnsOfDivinity.Gameplay.Levels;
using Xunit;

namespace PawnsOfDivinity.Tests.Levels;

/// <summary>Standing anywhere between a fort's pillars captures it and offers Teleport to another owned castle.</summary>
public class HollowCourtTeleportTests
{
    private static readonly MobaBetaLayout Map = AuthoredBetaScene.HollowCourt.Value;
    private static MobaHotseatSession Match() => new(Map);

    private static void Walk(MobaHotseatSession s, string id, GridPosition from, GridPosition to)
    {
        s.Characters[id].SetTacticalPosition(from);
        s.Select(id);
        var move = s.MoveTo(to);
        Assert.Equal(MovementOutcome.Completed,move.Outcome);
        s.AcknowledgeVisualMovement(move.RequestId,to);
    }

    [Theory]
    [InlineData("blue_forward",6,11,8,14)] [InlineData("red_forward",18,23,8,14)]
    [InlineData("blue_home",0,3,8,13)] [InlineData("red_home",26,29,8,13)]
    public void ZoneIsEveryPavedTileInsideThePillars(string id,int x0,int x1,int y0,int y1) =>
        Assert.True(Map.Castles.Single(c => c.Id==id).CaptureCells.SetEquals(MobaBetaLayout.Rectangle(x0,x1,y0,y1).Where(Map.Walkable)));

    [Fact]
    public void FortArrivalTilesAreTheInnerSquare()
    {
        Assert.True(Map.Castles.Single(c => c.Id=="blue_forward").DeploymentCells.SetEquals(MobaBetaLayout.Rectangle(8,9,10,11)));
        Assert.True(Map.Castles.Single(c => c.Id=="red_forward").DeploymentCells.SetEquals(MobaBetaLayout.Rectangle(20,21,10,11)));
    }

    [Fact]
    public void WalkingIntoAFortCapturesItButTeleportWaitsForTheNextTurn()
    {
        var s = Match();
        Walk(s,"hooded_assassin",new(8,7),new(8,8));
        Assert.Equal(1,s.Control.Castle("blue_forward").OwnerTeamId);
        Assert.True(s.InTeleportZone);
        Assert.False(MobaCommandPresentation.CanTeleport(s));
        Assert.Equal(BattlefieldOutcome.Rejected,s.BeginTransferTargeting().Outcome);

        s.EndSelectedActivation();
        FinishRound(s);
        s.Select("hooded_assassin");
        Assert.True(MobaCommandPresentation.CanTeleport(s));
        Assert.Equal(BattlefieldOutcome.Completed,s.BeginTransferTargeting().Outcome);
        var plan = s.PreviewTransfer("blue_home",new(3,10)).Plan!;
        Assert.Equal(BattlefieldOutcome.Completed,s.ExecuteTransfer("warp",plan).Outcome);
        Assert.Equal(new GridPosition(3,10),s.Characters["hooded_assassin"].TacticalPosition);
        Assert.True(s.Characters["hooded_assassin"].HasActedThisRound);
        Assert.Equal(MovementOutcome.Rejected,s.MoveTo(new(4,10)).Outcome);
        Assert.Equal(2,s.CurrentPlayer);
    }

    [Fact]
    public void BackingOutOfTeleportAndMovingInsteadSpendsTheTeleport()
    {
        var s = Match();
        Walk(s,"hooded_assassin",new(8,7),new(8,8));
        s.EndSelectedActivation();
        FinishRound(s);
        s.Select("hooded_assassin");
        s.BeginTransferTargeting();
        var plan = s.PreviewTransfer("blue_home",new(3,10)).Plan!;
        var move = s.MoveTo(new(8,9));
        s.AcknowledgeVisualMovement(move.RequestId,new(8,9));
        Assert.False(s.HasTeleportDestination);
        Assert.Equal(BattlefieldOutcome.Rejected,s.ExecuteTransfer("late",plan with {OriginCell=new(8,9)}).Outcome);
        Assert.False(s.Activations.MainActionUsed);
    }

    [Fact]
    public void TeleportIsOfferedOnOwnedCastleSquaresAndNowhereElse()
    {
        var s = Match();
        Walk(s,"gentle_guardian",new(8,7),new(8,8));
        s.EndSelectedActivation();
        FinishRound(s);
        s.Characters["gentle_guardian"].SetTacticalPosition(new(12,17)); // Leave both blue castles free to stand in.
        s.Select("hooded_assassin");
        var owned = Map.Castles.Where(c => s.Control.Castle(c.Id).OwnerTeamId==1).SelectMany(c => c.CaptureCells).ToHashSet();
        foreach (var cell in Map.Board.Cells.Where(Map.Walkable).Where(c => s.Characters.Values.All(u => u.TacticalPosition!=c)))
        {
            s.Characters["hooded_assassin"].SetTacticalPosition(cell);
            Assert.Equal(owned.Contains(cell),MobaCommandPresentation.CanTeleport(s));
        }
    }

    [Fact]
    public void TeleportNeedsAnotherOwnedCastleWithAFreeTile()
    {
        var s = Match();
        s.Select("hooded_assassin");
        Assert.True(s.InTeleportZone);
        Assert.False(s.HasTeleportDestination); // Home is the only blue castle at the start.

        Walk(s,"gentle_guardian",new(8,7),new(8,8));
        s.EndSelectedActivation();
        s.Select(s.Characters.Values.First(c => s.CanSelect(c.Id)).Id);
        s.EndSelectedActivation();
        s.Select("hooded_assassin");
        Assert.True(s.HasTeleportDestination);
        var blockers = s.Characters.Values.Where(c => c.TeamId==1&&c.Id!="hooded_assassin").Take(4).ToArray();
        foreach (var (unit,cell) in blockers.Zip(Map.Castles.Single(c => c.Id=="blue_forward").DeploymentCells)) unit.SetTacticalPosition(cell);
        Assert.False(s.HasTeleportDestination);
    }

    [Fact]
    public void AnEnemyInsideEitherCastleBlocksTeleport()
    {
        var s = Match();
        Walk(s,"hooded_assassin",new(8,7),new(8,8));
        s.EndSelectedActivation();
        FinishRound(s);
        s.Select("hooded_assassin");
        Assert.True(s.HasTeleportDestination);
        var enemy = s.Characters.Values.First(c => c.TeamId==2);
        enemy.SetTacticalPosition(new(1,8));
        Assert.False(s.HasTeleportDestination);
        enemy.SetTacticalPosition(new(10,13));
        Assert.False(s.InTeleportZone);
    }

    [Theory]
    [InlineData(14,10)] [InlineData(15,10)] [InlineData(14,11)] [InlineData(15,11)]
    public void EachOfTheFourCrystalTilesEarnsTheBonus(int x,int y)
    {
        Assert.Equal(4,Map.Objective.Count);
        var s = Match();
        s.Characters["hooded_assassin"].SetTacticalPosition(new(x,y));
        FinishRound(s);
        Assert.Equal((s.Victory.Profile.CentralHoldPoints,0),(s.Victory.BlueVP,s.Victory.RedVP));
    }

    [Fact]
    public void AnEnemyOnTheCrystalCancelsTheBonusForBothTeamsAndLeavingLosesIt()
    {
        var s = Match();
        var enemy = s.Characters.Values.First(c => c.TeamId==2);
        s.Characters["hooded_assassin"].SetTacticalPosition(new(14,10));
        enemy.SetTacticalPosition(new(15,11));
        FinishRound(s);
        Assert.Equal((0,0),(s.Victory.BlueVP,s.Victory.RedVP));

        s.Characters["hooded_assassin"].SetTacticalPosition(new(13,10)); // Beside the four tiles, so it no longer counts.
        enemy.SetTacticalPosition(new(16,11));
        FinishRound(s);
        Assert.Equal((0,0),(s.Victory.BlueVP,s.Victory.RedVP));
    }

    private static void FinishRound(MobaHotseatSession s)
    {
        for (int round = s.Round; s.Round==round;)
        {
            s.Select(s.Characters.Values.First(c => s.CanSelect(c.Id)).Id);
            s.EndSelectedActivation();
        }
    }
}
