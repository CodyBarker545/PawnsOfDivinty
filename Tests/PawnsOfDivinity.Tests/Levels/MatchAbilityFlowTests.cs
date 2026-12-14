using PawnsOfDivinity.Core.Abilities;
using PawnsOfDivinity.Core.Combat;
using PawnsOfDivinity.Core.Turns;
using PawnsOfDivinity.Gameplay;
using PawnsOfDivinity.Gameplay.Levels;
using Xunit;

namespace PawnsOfDivinity.Tests.Levels;

/// <summary>Targeting, backing out, knock-on effects and passives through the same session the match uses.</summary>
public class MatchAbilityFlowTests
{
    private sealed class Rolls(int value) : PawnsOfDivinity.Core.Combat.IRandomRollProvider { public int NextRoll() => value; }
    private sealed class Clock : IActivationTimeSource { public double NowSeconds { get; set; } }
    private const string Assassin = "hooded_assassin", Guardian = "gentle_guardian", BlueNigel = "blue_nigel",
        BlueColossus = "blue_gravebound_colossus", Archer = "beothuk_spirit_guardian", RedNigel = "nigel",
        RedArcher = "red_beothuk_spirit_guardian", RedAssassin = "red_hooded_assassin";

    private static MobaHotseatSession Match(int player = 1, Clock? clock = null, int roll = 0) => new(AuthoredBetaScene.HollowCourt.Value,
        player, new Rolls(roll), timerConfiguration: new(clock is not null, 30), timeSource: clock);

    private static void Place(MobaHotseatSession s, string id, int x, int y) => s.Characters[id].SetTacticalPosition(new(x, y));

    private static MobaHotseatSession Open(string actor, Clock? clock = null)
    {
        var s = Match(clock: clock);
        Place(s, actor, 14, 10);
        Open(s, actor);
        return s;
    }
    private static void Open(MobaHotseatSession s, string actor)
    {
        Assert.Equal(BattlefieldOutcome.Completed, s.Select(actor).Outcome);
        Assert.Equal(BattlefieldOutcome.Completed, s.BeginAbility(s.MatchAbility!).Outcome);
    }
    private static void EndOne(MobaHotseatSession s)
    {
        s.Select(s.Characters.Values.First(c => s.CanSelect(c.Id)).Id);
        Assert.Equal(BattlefieldOutcome.Completed, s.EndSelectedActivation().Outcome);
    }
    private static void EndRound(MobaHotseatSession s)
    {
        for (int round = s.Round; s.Round == round;) EndOne(s);
    }

    [Theory, InlineData(Assassin), InlineData(BlueColossus), InlineData(Archer)]
    public void HighlightedTilesAreExactlyTheTilesThatExecute(string actor)
    {
        var s = Open(actor);
        Place(s, RedNigel, 15, 9); // Something in the way.
        var legal = s.LegalAbilityDestinations().ToHashSet();
        Assert.NotEmpty(legal);
        foreach (var cell in AuthoredBetaScene.HollowCourt.Value.Board.Cells.Where(c => c.ManhattanDistanceTo(new(14, 10)) <= 6))
        {
            var t = Open(actor);
            Place(t, RedNigel, 15, 9);
            bool cast = t.ExecuteAbility("try", cell).Outcome == BattlefieldOutcome.Completed;
            // Frost takes a direction, so a farther tile aims the same field; every highlighted tile must still work.
            if (actor == Archer && cell.ManhattanDistanceTo(new(14, 10)) > 3) continue;
            Assert.True(cast == legal.Contains(cell), $"{actor} at {cell}: cast {cast}");
        }
    }

    [Fact] public void HealHighlightsOnlyLivingAlliesInRangeIncludingSelf()
    {
        var s = Open(Guardian);
        Place(s, Assassin, 17, 10);
        Place(s, BlueNigel, 18, 10);
        Place(s, RedNigel, 14, 11);
        Place(s, BlueColossus, 14, 9);
        s.Characters[BlueColossus].TakeDamage(999);
        Assert.Equal(new[] { Guardian, Assassin }.Order(), s.LegalAbilityTargets().Order());
        Assert.Empty(s.LegalAbilityDestinations());
    }

    [Theory, InlineData(Assassin), InlineData(Guardian), InlineData(BlueNigel), InlineData(BlueColossus), InlineData(Archer)]
    public void BackingOutSpendsNothingAndFreesThePlayerToPickAnotherUnit(string actor)
    {
        var s = Open(actor);
        s.PreviewAbility(new(14, 11), actor);
        s.CancelTargeting();
        Assert.Null(s.TargetedAbilityId);
        Assert.Null(s.Activations.ActiveCharacter);
        Assert.Equal(1, s.CurrentPlayer);
        Assert.Empty(s.Characters[actor].Cooldowns.Cooldowns);
        Assert.False(s.Characters[actor].HasActedThisRound);
        Assert.Empty(s.ActiveFields);
        Assert.Equal(BattlefieldOutcome.Completed, s.Select(actor == Guardian ? Archer : Guardian).Outcome);
        Assert.Equal(BattlefieldOutcome.Completed, s.Select(actor).Outcome);
        Assert.Equal(BattlefieldOutcome.Completed, s.BeginAbility(s.MatchAbility!).Outcome);
    }

    [Fact] public void BackingOutAfterACommittedMoveKeepsTheUnitActive()
    {
        var s = Match();
        s.Select(Archer);
        var step = s.ReachableDestinations().Keys.First();
        Assert.Equal(MovementOutcome.Completed, s.MoveTo(step).Outcome);
        s.AcknowledgeVisualMovement(s.PendingVisualMovement!.RequestId, step);
        s.BeginAbility(s.MatchAbility!);
        s.CancelTargeting();
        Assert.Equal(Archer, s.Activations.ActiveCharacter!.Id);
        Assert.Equal(0, s.RemainingMovement);
        Assert.False(s.CanSelect(Guardian));
    }

    [Theory, InlineData(Assassin), InlineData(Guardian), InlineData(BlueNigel), InlineData(BlueColossus), InlineData(Archer)]
    public void AbilityAfterAStagedMoveUsesTheNewTile(string actor)
    {
        var s = Open(actor);
        var plan = s.PreviewMovement(new(14, 12))!;
        bool tile = s.PreviewFromPlan(plan, s.LegalAbilityDestinations).Count > 0;
        GridPosition? aim = tile ? s.PreviewFromPlan(plan, s.LegalAbilityDestinations).First() : null;
        Assert.True(s.PreviewFromPlan(plan, () => s.PreviewAbility(aim, actor)).CanExecute);
        Assert.Equal(new(14, 10), s.Characters[actor].TacticalPosition);
        Assert.Equal(MovementOutcome.Completed, s.CommitMovement(plan).Outcome);
        s.AcknowledgeVisualMovement(s.PendingVisualMovement!.RequestId, plan.Destination);
        Assert.Equal(BattlefieldOutcome.Completed, s.ExecuteAbility("cast", aim, actor).Outcome);
        Assert.True(s.Characters[actor].HasActedThisRound);
        Assert.Equal(2, s.CurrentPlayer);
    }

    [Theory, InlineData(BlueColossus, "Spectral Wall"), InlineData(Archer, "Spirit Frost"), InlineData(Assassin, "Smoke")]
    public void PlacedFieldsNameTheirOwnerAndEndAtTheNextRoundsCleanup(string actor, string name)
    {
        var s = Open(actor);
        s.ExecuteAbility("cast", s.LegalAbilityDestinations()[0]);
        var field = Assert.Single(s.ActiveFields);
        Assert.Equal((name, 1, 2), (field.Name, field.TeamId, field.LastRound));
        s.Characters[actor].TakeDamage(999); // The field outlives its caster.
        EndRound(s);
        Assert.Single(s.ActiveFields);
        EndRound(s);
        Assert.Equal(3, s.Round);
        Assert.Empty(s.ActiveFields);
        Assert.Empty(s.CreateResetSession().ActiveFields);
    }

    [Fact] public void CooldownBlocksTheAbilityAndSaysWhenItReturns()
    {
        var s = Open(BlueNigel);
        s.ExecuteAbility("roar");
        EndRound(s);
        s.Select(BlueNigel);
        Assert.Equal("On cooldown. Ready in round 4.", MobaCommandPresentation.AbilityBlockedReason(s));
        Assert.Equal(BattlefieldOutcome.Rejected, s.BeginAbility(s.MatchAbility!).Outcome);
        EndRound(s);
        EndRound(s);
        s.Select(BlueNigel);
        Assert.Equal(4, s.Round);
        Assert.Null(MobaCommandPresentation.AbilityBlockedReason(s));
    }

    [Fact] public void TauntedUnitCannotUseAbilitiesUntilCleanup()
    {
        var s = Open(BlueNigel);
        Place(s, RedArcher, 16, 10);
        Assert.Equal(new[] { RedArcher }, s.PreviewAbility().AffectedIds);
        s.ExecuteAbility("roar");
        s.Select(RedArcher);
        Assert.StartsWith("Taunted.", MobaCommandPresentation.AbilityBlockedReason(s));
        s.BeginAttackTargeting();
        Assert.Equal(BattlefieldOutcome.Completed, s.ExecuteBasicAttack("forced", BlueNigel).Outcome);
        EndRound(s);
        Assert.Null(s.Activations.ActionRestrictions.GetActive(RedArcher));
    }

    [Fact] public void DefeatingTheRoaringNigelFreesTauntedUnits()
    {
        var s = Open(BlueNigel);
        Place(s, RedArcher, 15, 10);
        s.ExecuteAbility("roar");
        s.Characters[BlueNigel].TakeDamage(999);
        s.Select(RedArcher);
        Assert.True(MobaCommandPresentation.CanEndActivation(s));
        Assert.Equal(BattlefieldOutcome.Completed, s.EndSelectedActivation().Outcome);
    }

    [Fact] public void TimeoutCastsTheAimedTileButSkipsAnIllegalOne()
    {
        foreach (bool legal in new[] { true, false })
        {
            var clock = new Clock();
            var s = Open(BlueColossus, clock);
            s.TimeoutIntent = new(BlueColossus, AbilityDestination: legal ? new(14, 12) : new(14, 10));
            clock.NowSeconds += 31;
            Assert.True(s.UpdateActivationTimer());
            Assert.Equal(legal ? 1 : 0, s.ActiveFields.Count());
            Assert.Equal(legal, s.Characters[BlueColossus].Cooldowns.Cooldowns.Count == 1);
            Assert.True(s.Characters[BlueColossus].HasActedThisRound);
            Assert.Equal(2, s.CurrentPlayer);
        }
    }

    [Fact] public void EnemiesWalkAroundAWallAndAlliesWalkThrough()
    {
        var s = Open(BlueColossus);
        Place(s, RedArcher, 16, 12);
        s.VerticalWall = true;
        Assert.Equal(BattlefieldOutcome.Completed, s.ExecuteAbility("wall", new(15, 12)).Outcome);
        s.Select(RedArcher);
        Assert.Null(s.PreviewMovement(new(14, 12))); // Two steps through, six around, MOV 5.
        Assert.DoesNotContain(new GridPosition(15, 12), s.ReachableDestinations().Keys);
        s.EndSelectedActivation();
        Place(s, Archer, 14, 12);
        s.Select(Archer);
        Assert.True(s.PreviewMovement(new(15, 13))!.Cost == 2);
        Assert.Contains(new GridPosition(15, 12), s.ReachableDestinations().Keys);
    }

    [Fact] public void FrostPreviewNamesTheEnemiesItSlowsButNotAllies()
    {
        var s = Open(Archer);
        Place(s, RedNigel, 15, 10);
        Place(s, Guardian, 15, 11);
        Assert.Equal(new[] { RedNigel }, s.PreviewAbility(new(15, 10)).AffectedIds);
    }

    private static int Forecast(MobaHotseatSession s, string attacker, string target)
    {
        s.Select(attacker);
        s.BeginAttackTargeting();
        var preview = s.PreviewAttack(target);
        Assert.True(preview.CanExecute, preview.Reason);
        return preview.EstimatedOpeningDamage!.Value;
    }

    [Fact] public void BerserkersFuryAddsDamageForMissingHealth()
    {
        var s = Match();
        Place(s, BlueNigel, 14, 10);
        Place(s, RedNigel, 15, 10);
        int healthy = Forecast(s, BlueNigel, RedNigel);
        s.Characters[BlueNigel].TakeDamage(26); // Half of 52.
        Assert.Equal(healthy + 5, Forecast(s, BlueNigel, RedNigel));
        int before = s.Characters[RedNigel].CurrentHealth;
        s.ExecuteBasicAttack("hit", RedNigel);
        Assert.Equal(before - healthy - 5, s.Characters[RedNigel].CurrentHealth);
    }

    [Fact] public void WinterHunterAddsDamageAgainstAnEnemyStandingOnIce()
    {
        var s = Match();
        Place(s, Archer, 14, 10);
        Place(s, RedNigel, 16, 10);
        int dry = Forecast(s, Archer, RedNigel);
        s.CancelTargeting();
        Open(s, Archer);
        s.ExecuteAbility("ice", new(15, 10));
        while (s.Round == 1) EndOne(s);
        if (s.CurrentPlayer == 2) EndOne(s);
        Assert.Equal(dry + 3, Forecast(s, Archer, RedNigel));
        Place(s, RedNigel, 14, 12);
        Assert.Equal(dry, s.PreviewAttack(RedNigel).EstimatedOpeningDamage);
    }

    [Fact] public void WinterHunterAppliesOnTreesForAttacksAndCounters()
    {
        var s = Match();
        Place(s, Archer, 13, 3);
        Place(s, RedArcher, 13, 1);
        var open = Strikes(Archer, RedArcher);
        Place(s, RedArcher, 12, 2); // Tree.
        Assert.True(s.IsModifyingTerrain(new(12, 2)) && !s.IsModifyingTerrain(new(13, 3)));
        var tree = Strikes(Archer, RedArcher);
        Assert.Equal((open[0].Damage + 3, open[1].Damage), (tree[0].Damage, tree[1].Damage));
        Place(s, RedArcher, 14, 2);
        Place(s, Archer, 12, 2);
        var counter = Strikes(Archer, RedArcher);
        Assert.Equal((open[0].Damage, open[1].Damage + 3), (counter[0].Damage, counter[1].Damage));
        s.ExecuteBasicAttack("hit", RedArcher);
        Assert.Equal(open[1].Damage + 3, s.CombatHistory.Records[0].Events.First(e => e.Kind == MobaFeedbackKind.Counter).HealthLost);

        IReadOnlyList<CombatExchangeResolver.ForecastStrike> Strikes(string from, string to)
        {
            Forecast(s, from, to);
            return s.PreviewAttack(to).Strikes;
        }
    }

    [Theory, InlineData(Assassin), InlineData(BlueColossus), InlineData(RedAssassin), InlineData(RedArcher)]
    public void WinterHunterAppliesOnAnyPlacedFieldWhoeverOwnsIt(string placer)
    {
        int Damage(bool placed)
        {
            var s = Match(placer.StartsWith("red") ? 2 : 1);
            GridPosition field = new(16, 10);
            Place(s, placer, 16, 12);
            Open(s, placer);
            if (placed) Assert.Equal(BattlefieldOutcome.Completed, s.ExecuteAbility("field", placer == RedArcher ? new(16, 11) : field).Outcome);
            else s.CancelTargeting();
            Place(s, placer, 20, 12);
            Place(s, RedNigel, 16, 10);
            Place(s, Archer, 14, 10);
            Assert.Equal(placed, s.IsModifyingTerrain(field));
            while (s.CurrentPlayer == 2 || !s.CanSelect(Archer)) EndOne(s);
            return Forecast(s, Archer, RedNigel);
        }
        Assert.Equal(Damage(false) + 3, Damage(true));
    }

    [Fact] public void SanctuaryProtectsAlliesOnlyFromEnemiesNextToTheColossus()
    {
        var s = Match(2);
        Place(s, RedNigel, 14, 10);
        Place(s, BlueNigel, 15, 10);
        int open = Forecast(s, RedNigel, BlueNigel);
        Place(s, BlueColossus, 14, 11);
        Assert.Equal(open - 3, s.PreviewAttack(BlueNigel).EstimatedOpeningDamage);
        Place(s, BlueColossus, 16, 11);
        Assert.Equal(open, s.PreviewAttack(BlueNigel).EstimatedOpeningDamage);
    }

    [Theory, InlineData(false), InlineData(true)]
    public void AFallenColossusNoLongerProtectsOrBlocksAttacks(bool taunted)
    {
        var s = Match();
        Place(s, RedNigel, 14, 10);
        Place(s, BlueNigel, 15, 10);
        Place(s, BlueColossus, 14, 11);
        if (taunted)
        {
            Open(s, BlueNigel);
            Assert.Equal(BattlefieldOutcome.Completed, s.ExecuteAbility("roar").Outcome);
        }
        else EndOne(s);
        int shielded = Forecast(s, RedNigel, BlueNigel);
        s.Characters[BlueColossus].TakeDamage(999);
        Assert.Equal(shielded + 3, s.PreviewAttack(BlueNigel).EstimatedOpeningDamage);
        Assert.Equal(BattlefieldOutcome.Completed, s.ExecuteBasicAttack("hit", BlueNigel).Outcome);
    }

    [Fact] public void SmokeVeilLowersHitChanceEvenWhenTheAssassinIsSeen()
    {
        var s = Match(2);
        Place(s, RedNigel, 14, 10);
        Place(s, Assassin, 15, 10);
        Forecast(s, RedNigel, Assassin);
        int clear = s.PreviewAttack(Assassin).HitChance!.Value;
        s.CancelTargeting();
        s.Select(RedArcher);
        s.EndSelectedActivation();
        Open(s, Assassin);
        Assert.Equal(BattlefieldOutcome.Completed, s.ExecuteAbility("smoke", new(15, 11)).Outcome);
        Place(s, RedNigel, 14, 11);
        Forecast(s, RedNigel, Assassin);
        Assert.Equal(clear - 20, s.PreviewAttack(Assassin).HitChance);
    }

    [Fact] public void StandingOnATreeRaisesDodgeForEitherTeamAndForTheCounter()
    {
        var map = AuthoredBetaScene.HollowCourt.Value;
        Assert.Equal(20, map.TreeCover.Count);
        Assert.Equal(10, map.TreeCover.Count(c => c.X < 15)); // Same number of trees per side.
        Assert.All(map.TreeCover, c => Assert.True(map.Walkable(c)));
        var s = Match(2);
        GridPosition tree = new(12, 1), beside = new(13, 1);
        Assert.True(s.InTrees(tree) && !s.InTrees(beside));
        Place(s, RedNigel, 13, 1);
        Place(s, BlueNigel, 13, 2);
        Forecast(s, RedNigel, BlueNigel);
        int open = s.PreviewAttack(BlueNigel).HitChance!.Value;
        Place(s, BlueNigel, 12, 1);
        Assert.Equal(open - s.TreeEvasion, s.PreviewAttack(BlueNigel).HitChance);
        Assert.Contains("Trees +20 dodge", s.Capture(BlueNigel).Statuses);
        Place(s, RedNigel, 12, 1);
        Place(s, BlueNigel, 13, 1);
        var strikes = s.PreviewAttack(BlueNigel).Strikes;
        Assert.Equal((open, open - 20), (strikes[0].HitChance, strikes[1].HitChance));
    }

    [Theory, InlineData(79, true), InlineData(99, false)]
    public void TreeDodgeDecidesTheRealRollNotJustTheForecast(int roll, bool hitsInTheOpen)
    {
        foreach (int dodge in new[] { 0, 20 })
        {
            var s = new MobaHotseatSession(AuthoredBetaScene.HollowCourt.Value, 2, new Rolls(roll), timerConfiguration: new(false, 30), treeEvasion: dodge);
            Place(s, RedNigel, 13, 1);
            Place(s, BlueNigel, 12, 1);
            Forecast(s, RedNigel, BlueNigel);
            Assert.Equal(dodge == 0 && hitsInTheOpen, s.ExecuteBasicAttack("hit", BlueNigel).Combat!.OpeningStrike.Hit);
            Assert.Equal(dodge, s.CreateResetSession().TreeEvasion);
        }
    }

    [Fact] public void SmokeAndTreesUseTheBetterDodgeInsteadOfAddingUp()
    {
        var s = Match();
        Place(s, Assassin, 12, 2);
        Open(s, Assassin);
        Assert.Equal(20, s.Dodge(s.Characters[Assassin]));
        Assert.Equal(BattlefieldOutcome.Completed, s.ExecuteAbility("smoke", new(12, 1)).Outcome);
        Assert.Equal(20, s.Dodge(s.Characters[Assassin]));
    }

    [Fact] public void GentleBlessingAbsorbsDamageBeforeHealth()
    {
        var s = Open(Guardian);
        Place(s, Assassin, 15, 10);
        s.ExecuteAbility("heal", targetId: Assassin);
        Place(s, RedNigel, 16, 10);
        int damage = Forecast(s, RedNigel, Assassin);
        s.ExecuteBasicAttack("hit", Assassin);
        Assert.Equal(0, s.Characters[Assassin].ShieldHP);
        Assert.Equal(s.Characters[Assassin].BaseStats.MaxHealth - (damage - 6), s.Characters[Assassin].CurrentHealth);
    }
}
