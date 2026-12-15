using PawnsOfDivinity.Gameplay.Levels;
using Xunit;

namespace PawnsOfDivinity.Tests.Levels;

public class CharacterAnimationStateTests
{
    [Fact]
    public void PlayingActionStaysTrueUntilEveryQueuedClipHasFinished()
    {
        var state = Full();
        state.Reset();
        Assert.False(state.PlayingAction);
        state.Request(CharacterAnimationState.Attack_Basic);
        state.Request(CharacterAnimationState.Attack_FollowUp);
        Assert.True(state.PlayingAction);
        state.Complete(CharacterAnimationState.Attack_Basic);
        Assert.True(state.PlayingAction); // The follow-up still has to play.
        state.Complete(CharacterAnimationState.Attack_FollowUp);
        Assert.False(state.PlayingAction);
        state.Request(CharacterAnimationState.Idle_Flourish);
        Assert.False(state.PlayingAction); // Idle flourishes never hold up the shop.
    }

    [Fact]
    public void CounterAndFollowUpQueueBehindBasicThenResumeWalking()
    {
        var state = Full();
        state.Reset();
        Assert.True(state.Request(CharacterAnimationState.Attack_Basic));
        Assert.False(state.Request(CharacterAnimationState.Attack_Counter));
        Assert.False(state.Request(CharacterAnimationState.Attack_FollowUp));
        Assert.False(state.SetMoving(true));
        Assert.True(state.Complete(CharacterAnimationState.Attack_Basic));
        Assert.Equal(CharacterAnimationState.Attack_Counter, state.Current);
        Assert.True(state.Complete(CharacterAnimationState.Attack_Counter));
        Assert.Equal(CharacterAnimationState.Attack_FollowUp, state.Current);
        Assert.True(state.Complete(CharacterAnimationState.Attack_FollowUp));
        Assert.Equal(CharacterAnimationState.Walk, state.Current);
    }

    [Fact]
    public void AuthoredBasicTakesPriorityOverLegacyAttackForMissingVariants()
    {
        var state = new CharacterAnimationStateMachine(new[] { CharacterAnimationState.Idle,
            CharacterAnimationState.Attack, CharacterAnimationState.Attack_Basic });
        Assert.Equal(CharacterAnimationState.Attack_Basic, state.Resolve(CharacterAnimationState.Attack_Counter));
        Assert.Equal(CharacterAnimationState.Attack_Basic, state.Resolve(CharacterAnimationState.Attack_Critical));
        Assert.False(state.Request(CharacterAnimationState.Ability_Cast));
    }

    private static CharacterAnimationStateMachine Full() => new(Enum.GetValues<CharacterAnimationState>());
    [Fact]
    public void CinematicFlourishNeverDelaysMovementOrAttack()
    {
        var state=Full(); state.Reset();
        state.Request(CharacterAnimationState.Idle_Flourish);
        Assert.True(state.SetMoving(true));
        Assert.Equal(CharacterAnimationState.Walk,state.Current);
        state.SetMoving(false);
        state.Request(CharacterAnimationState.Idle_Flourish);
        Assert.True(state.Request(CharacterAnimationState.Attack_Basic));
        Assert.Equal(CharacterAnimationState.Attack_Basic,state.Current);
    }

    [Theory]
    [InlineData(CharacterAnimationState.Portrait_Flourish, CharacterAnimationState.Portrait_Idle)]
    [InlineData(CharacterAnimationState.Victory, CharacterAnimationState.Victory_Idle)]
    [InlineData(CharacterAnimationState.Ability_SmokeBomb, CharacterAnimationState.Idle)]
    public void CinematicActionsReturnToTheirOwnLoop(CharacterAnimationState action, CharacterAnimationState loop)
    {
        var state=Full(); state.Reset();
        Assert.True(state.Request(action));
        Assert.True(state.Complete(action));
        Assert.Equal(loop,state.Current);
    }
    [Fact]
    public void LocomotionChangesOnlyWhenNeeded()
    {
        var state=Full(); Assert.True(state.Reset()); Assert.Equal(CharacterAnimationState.Idle,state.Current);
        Assert.False(state.SetMoving(false)); Assert.True(state.SetMoving(true));
        Assert.Equal(CharacterAnimationState.Walk,state.Current); Assert.False(state.SetMoving(true));
        Assert.True(state.SetMoving(false)); Assert.Equal(CharacterAnimationState.Idle,state.Current);
    }
    [Fact]
    public void OneShotsQueueAndReturnToLatestLocomotion()
    {
        var state=Full(); state.Reset(); state.Request(CharacterAnimationState.Attack);
        Assert.False(state.Request(CharacterAnimationState.HitReaction));
        Assert.False(state.SetMoving(true)); Assert.False(state.Complete(CharacterAnimationState.HitReaction));
        Assert.True(state.Complete(CharacterAnimationState.Attack)); Assert.Equal(CharacterAnimationState.HitReaction,state.Current);
        Assert.True(state.Complete(CharacterAnimationState.HitReaction)); Assert.Equal(CharacterAnimationState.Walk,state.Current);
    }
    [Fact]
    public void RepeatedAttacksPlayAsSeparateActions()
    {
        var state=Full(); state.Reset(); state.Request(CharacterAnimationState.Attack); state.Request(CharacterAnimationState.Attack);
        Assert.True(state.Complete(CharacterAnimationState.Attack)); Assert.Equal(CharacterAnimationState.Attack,state.Current);
        state.Complete(CharacterAnimationState.Attack); Assert.Equal(CharacterAnimationState.Idle,state.Current);
    }
    [Fact]
    public void MissingOptionalClipsFallBackWithoutGettingStuck()
    {
        var state=new CharacterAnimationStateMachine(new[]{CharacterAnimationState.Idle}); state.Reset();
        Assert.False(state.SetMoving(true)); Assert.False(state.Request(CharacterAnimationState.Attack));
        Assert.Equal(CharacterAnimationState.Idle,state.Current);
        Assert.False(state.Request(CharacterAnimationState.Death)); Assert.False(state.SetMoving(false));
        Assert.True(state.Reset());
        var empty=new CharacterAnimationStateMachine(Array.Empty<CharacterAnimationState>());
        Assert.False(empty.Reset()); Assert.Null(empty.Current);
    }
    [Fact]
    public void DeathInterruptsActionsClearsQueueAndHoldsUntilReset()
    {
        var state=Full(); state.Reset(); state.Request(CharacterAnimationState.Attack); state.Request(CharacterAnimationState.HitReaction);
        Assert.True(state.Request(CharacterAnimationState.Death)); Assert.False(state.Request(CharacterAnimationState.Attack));
        Assert.False(state.Complete(CharacterAnimationState.Death)); Assert.False(state.Complete(CharacterAnimationState.Attack));
        Assert.False(state.SetMoving(true)); Assert.Equal(CharacterAnimationState.Death,state.Current);
        state.Reset(); Assert.Equal(CharacterAnimationState.Idle,state.Current);
    }
}
