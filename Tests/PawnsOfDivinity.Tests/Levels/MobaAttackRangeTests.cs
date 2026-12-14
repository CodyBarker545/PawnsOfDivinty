using PawnsOfDivinity.Core.Abilities;
using PawnsOfDivinity.Core.Statuses;
using PawnsOfDivinity.Core.Turns;
using PawnsOfDivinity.Gameplay;
using PawnsOfDivinity.Gameplay.Levels;
using Xunit;

namespace PawnsOfDivinity.Tests.Levels;

public class MobaAttackRangeTests
{
    private static readonly GridPosition Start=new(14,10);
    private static MobaHotseatSession Setup(string actor,bool open=true)
    {
        var s=new MobaHotseatSession(AuthoredBetaScene.Layout,1,developmentOpenTargeting:open);
        s.Characters[actor].SetTacticalPosition(Start);
        Assert.Equal(BattlefieldOutcome.Completed,s.Select(actor).Outcome);return s;
    }

    [Theory] [InlineData("hooded_assassin")] [InlineData("gentle_guardian")] [InlineData("beothuk_spirit_guardian")]
    public void StandingRangeAgreesWithAttackPreviewOnEveryFreeTile(string actor)
    {
        var s=Setup(actor);var shown=s.AttackableCells(Start);Assert.NotEmpty(shown);
        s.BeginAttackTargeting();var enemy=s.Characters["nigel"];
        foreach(var cell in AuthoredBetaScene.Layout.Board.Cells.Where(AuthoredBetaScene.Layout.Walkable))
        {
            if(s.Characters.Values.Any(c=>c!=enemy&&c.TacticalPosition==cell))continue;
            enemy.SetTacticalPosition(cell);
            Assert.Equal(s.PreviewAttack("nigel").CanExecute,shown.Contains(cell));
        }
    }

    [Theory] [InlineData("hooded_assassin")] [InlineData("beothuk_spirit_guardian")]
    public void FullRangeIsTheUnionOfCurrentTileAndEveryReachableTile(string actor)
    {
        var s=Setup(actor);
        var expected=s.ReachableDestinations().Keys.Append(Start).SelectMany(c=>s.AttackableCells(c)).ToHashSet();
        Assert.True(expected.SetEquals(s.AttackableCells()));
        Assert.True(s.AttackableCells().Count>s.AttackableCells(Start).Count);
    }

    [Fact] public void AlliedTilesAreExcludedAndEnemyTilesAreIncluded()
    {
        var s=Setup("hooded_assassin");
        s.Characters["gentle_guardian"].SetTacticalPosition(new(13,10));s.Characters["nigel"].SetTacticalPosition(new(15,10));
        var shown=s.AttackableCells(Start);
        Assert.DoesNotContain(new GridPosition(13,10),shown);Assert.Contains(new GridPosition(15,10),shown);
    }

    [Fact] public void AfterMovingOnlyTheFinalTileContributes()
    {
        var s=Setup("hooded_assassin");var move=s.MoveTo(new(15,10));Assert.Equal(MovementOutcome.Completed,move.Outcome);
        Assert.Empty(s.AttackableCells()); // Presentation lock.
        s.AcknowledgeVisualMovement(move.RequestId,move.FinalPosition!.Value);
        Assert.NotEmpty(s.AttackableCells());
        Assert.True(s.AttackableCells().SetEquals(s.AttackableCells(new(15,10))));
    }

    [Fact] public void QueryIsReadOnlyAndEmptyWithoutAnEligibleAttack()
    {
        var s=Setup("hooded_assassin");s.AttackableCells();
        Assert.Null(s.Activations.ActiveCharacter);Assert.Equal(Start,s.Characters["hooded_assassin"].TacticalPosition);
        s.Characters["hooded_assassin"].Statuses.ApplyTimedStatus(StatusType.Disarm,1);
        Assert.Empty(s.AttackableCells()); // No unarmed fallback configured.
        s.Select(null);Assert.Empty(s.AttackableCells());
        Assert.Empty(Setup("hooded_assassin",open:false).AttackableCells());
    }

    [Fact] public void AttackTargetRequiresAVisibleLivingEnemyInRange()
    {
        var s=Setup("hooded_assassin");Assert.False(s.HasAttackTarget);
        var enemy=s.Characters["nigel"];enemy.SetTacticalPosition(new(16,10));Assert.False(s.HasAttackTarget);
        Assert.Null(s.Activations.ActiveCharacter);
        enemy.SetTacticalPosition(new(15,10));Assert.True(s.HasAttackTarget);
        enemy.TakeDamage(enemy.CurrentHealth);Assert.False(s.HasAttackTarget);
    }

    [Fact] public void SmokeCooldownDisablesAssassinEvenNearAnEnemyAndGuardianCanHeal()
    {
        var s=Setup("hooded_assassin");Assert.True(MobaCommandPresentation.CanUseAnyAbility(s));
        s.BeginAssassinAbility("smoke_bomb");s.ExecuteAssassinAbility("cooldown",new(13,10));
        while(s.Round==1){s.Select(s.Characters.Values.First(c=>s.CanSelect(c.Id)).Id);s.EndSelectedActivation();}
        s.Select("hooded_assassin");Assert.False(MobaCommandPresentation.CanUseAnyAbility(s));
        s.Characters["nigel"].SetTacticalPosition(new(14,10));Assert.False(MobaCommandPresentation.CanUseAnyAbility(s));
        s.Select("gentle_guardian");Assert.True(MobaCommandPresentation.CanUseAnyAbility(s));
    }

    private sealed class Clock:IActivationTimeSource { public double NowSeconds {get;set;} }
    [Fact] public void WalkingAnUncommittedMoveHoldsTheActivationClock()
    {
        var clock=new Clock();
        var s=new MobaHotseatSession(AuthoredBetaScene.Layout,1,timerConfiguration:new(true,30),timeSource:clock);
        s.StagedMovementPresenting=true;clock.NowSeconds+=100;Assert.False(s.UpdateActivationTimer());
        s.StagedMovementPresenting=false;clock.NowSeconds+=10;s.UpdateActivationTimer();
        Assert.Equal(20,s.ActivationTimer.RemainingSeconds,3);Assert.Equal(0,s.TimeoutCount);
    }
}
