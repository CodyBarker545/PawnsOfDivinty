using PawnsOfDivinity.Core.Abilities;
using PawnsOfDivinity.Gameplay;
using PawnsOfDivinity.Gameplay.Levels;
using Xunit;

namespace PawnsOfDivinity.Tests.Levels;

public class MatchAbilityTests
{
    private sealed class Hit : PawnsOfDivinity.Core.Combat.IRandomRollProvider
    {
        public int NextRoll()=>0;
    }

    private static MobaHotseatSession Start(string actor,bool free=false)
    {
        var s=new MobaHotseatSession(AuthoredBetaScene.HollowCourt.Value,random:new Hit(),timerConfiguration:new(false,30),freeTesting:free);
        s.Characters[actor].SetTacticalPosition(new(14,10));
        Begin(s,actor);
        return s;
    }

    private static void Begin(MobaHotseatSession s,string actor)
    {
        s.Select(actor);
        Assert.True(MobaCommandPresentation.CanUseAnyAbility(s));
        Assert.Equal(BattlefieldOutcome.Completed,s.BeginAbility(s.MatchAbility!).Outcome);
    }

    [Fact] public void SmokeCastKeepsTheDestinationPrivateAndShadowStrikeOutOfTheMatchMenu()
    {
        var s=Start("hooded_assassin");
        Assert.False(MobaCommandPresentation.CanPreviewAbility(s,"shadow_strike"));
        Assert.Equal(BattlefieldOutcome.Rejected,s.BeginAbility("shadow_strike").Outcome);
        Assert.Equal(BattlefieldOutcome.Completed,s.ExecuteAbility("smoke",new(13,10)).Outcome);
        Assert.Equal(new GridPosition(14,10),s.LastCast!.Focus);
        Assert.False(s.IsVisibleToPlayer("hooded_assassin",2));
    }

    [Fact] public void HealAtFullHealthCountsAndShieldRefreshesThenMovesWithoutStatBuff()
    {
        var s=Start("gentle_guardian",true);
        var g=s.SelectedCharacter!;
        var friend=s.Characters["hooded_assassin"];
        friend.SetTacticalPosition(new(17,10));
        Assert.False(s.PreviewAbility(targetId:"nigel").CanExecute);
        Assert.True(s.PreviewAbility(targetId:g.Id).CanExecute);
        Assert.Equal(0,g.HealsReceivedThisRound);
        Assert.Equal(BattlefieldOutcome.Completed,s.ExecuteAbility("self",targetId:g.Id).Outcome);
        Assert.Equal(1,g.HealsReceivedThisRound);
        Assert.Equal(6,g.ShieldHP);
        Assert.Equal(g.BaseStats.Defense,g.EffectiveDefense);
        Assert.Equal(g.BaseStats.Resistance,g.EffectiveResistance);
        g.TakeDamage(3);
        Begin(s,g.Id);
        Assert.Equal(BattlefieldOutcome.Completed,s.ExecuteAbility("refresh",targetId:g.Id).Outcome);
        Assert.Equal(6,g.ShieldHP);
        Assert.Equal(2,g.HealsReceivedThisRound);
        friend.TakeDamage(15);
        Begin(s,g.Id);
        Assert.Equal(BattlefieldOutcome.Completed,s.ExecuteAbility("transfer",targetId:friend.Id).Outcome);
        Assert.Equal(0,g.ShieldHP);
        Assert.Equal(6,friend.ShieldHP);
        Assert.Equal(friend.BaseStats.MaxHealth-4,friend.CurrentHealth);
        Assert.False(s.ExecuteAbility("transfer",targetId:friend.Id).Outcome==BattlefieldOutcome.Completed);
        Assert.Equal(1,friend.HealsReceivedThisRound);
    }

    [Fact] public void RoarSpendsActionEvenWithNobodyNearby()
    {
        var s=Start("blue_nigel");
        Assert.Equal(BattlefieldOutcome.Completed,s.ExecuteAbility("empty").Outcome);
        Assert.Equal(4,s.Characters["blue_nigel"].Cooldowns.Cooldowns["provoking_roar"].ReadyRound);
        Assert.Equal(2,s.CurrentPlayer);
    }

    [Theory,InlineData(1),InlineData(2)]
    public void RoarRequiresAnAttackOnlyWhenInRange(int distance)
    {
        var s=Start("blue_nigel");
        s.Characters["nigel"].SetTacticalPosition(new(14+distance,10));
        Assert.Equal(BattlefieldOutcome.Completed,s.ExecuteAbility("roar").Outcome);
        s.Select("nigel");
        Assert.NotNull(s.Activations.ActionRestrictions.GetActive("nigel"));
        Assert.Equal(distance==2,MobaCommandPresentation.CanEndActivation(s));
        if(distance==2)Assert.Equal(BattlefieldOutcome.Completed,s.EndSelectedActivation().Outcome);
        else
        {
            Assert.Equal(BattlefieldOutcome.Rejected,s.EndSelectedActivation().Outcome);
            s.BeginAttackTargeting();
            Assert.True(s.PreviewAttack("blue_nigel").CanExecute);
            Assert.Equal(BattlefieldOutcome.Completed,s.ExecuteBasicAttack("forced","blue_nigel").Outcome);
        }
    }

    [Fact] public void WallSeparatesEnemyRoutesButAllowsAlliesAndShots()
    {
        var s=Start("blue_gravebound_colossus");
        s.VerticalWall=true;
        var center=new GridPosition(15,10);
        s.Characters["red_beothuk_spirit_guardian"].SetTacticalPosition(new(16,10));
        Assert.False(s.PreviewAbility(new(14,10)).CanExecute);
        Assert.Empty(s.Walls.ActiveAreas);
        Assert.Equal(BattlefieldOutcome.Completed,s.ExecuteAbility("wall",center).Outcome);
        Assert.True(s.Walls.CanEnter(s.Characters["blue_nigel"],center));
        s.Select("red_beothuk_spirit_guardian");
        Assert.Null(s.PreviewMovement(center));
        s.BeginAttackTargeting();
        Assert.True(s.PreviewAttack("blue_gravebound_colossus").CanExecute);
    }

    [Fact] public void FrostPenaltyAppliesOnceEvenWhenCrossingTwoTilesAndClearsOnExit()
    {
        var s=Start("beothuk_spirit_guardian");
        var enemy=s.Characters["red_hooded_assassin"];
        enemy.SetTacticalPosition(new(16,8));
        var other=s.Characters["nigel"];
        other.SetTacticalPosition(new(15,9));
        Assert.Equal(BattlefieldOutcome.Completed,s.ExecuteAbility("ice",new(15,10)).Outcome);
        Assert.Equal(other.BaseStats.Movement-2,other.EffectiveMovement);
        Assert.Equal(enemy.BaseStats.Movement,enemy.EffectiveMovement);
        s.Select(enemy.Id);
        var goal=new GridPosition(16,12);
        Assert.Equal(4,s.PreviewMovement(goal)!.Cost);
        Assert.Null(s.PreviewMovement(new(16,13)));
        Assert.Equal(MovementOutcome.Completed,s.MoveTo(goal).Outcome);
        Assert.Equal(goal,enemy.TacticalPosition);
        Assert.False(enemy.IsFrostbitten);
    }
}
