using PawnsOfDivinity.Core.Abilities;
using PawnsOfDivinity.Core.Characters;
using PawnsOfDivinity.Core.Combat;
using PawnsOfDivinity.Core.Neutral;
using PawnsOfDivinity.Core.Turns;
using PawnsOfDivinity.Gameplay;
using PawnsOfDivinity.Gameplay.Levels;
using Xunit;

namespace PawnsOfDivinity.Tests.Levels;

/// <summary>Lane goblins (designer, 14 December 2026): block, counter only, gold but no VP, respawn.</summary>
public class MobaNeutralGoblinTests
{
    private sealed class Rolls(int value) : IRandomRollProvider { public int NextRoll() => value; }
    private static MobaBetaLayout Map => AuthoredBetaScene.HollowCourt.Value;
    private const string Goblin = "goblin_north_centre";
    private static readonly GridPosition Home = new(14, 4);

    private static MobaHotseatSession Match(int roll = 0, bool freeTesting = false)
        => new(Map, 1, new Rolls(roll), timerConfiguration: new(false, 30), freeTesting: freeTesting);

    private static BattlefieldAttackResult Strike(MobaHotseatSession s, string attacker, int distance = 1)
    {
        s.Characters[attacker].SetTacticalPosition(new(Home.X, Home.Y + distance));
        Assert.Equal(BattlefieldOutcome.Completed, s.Select(attacker).Outcome);
        Assert.Equal(BattlefieldOutcome.Completed, s.BeginAttackTargeting().Outcome);
        var result = s.ExecuteBasicAttack("goblin-" + Guid.NewGuid().ToString("N"), Goblin);
        Assert.Equal(BattlefieldOutcome.Completed, result.Outcome);
        return result;
    }

    private static void FinishRound(MobaHotseatSession s)
    {
        for (int round = s.Round; s.Round == round;)
        {
            s.Select(s.Characters.Values.First(c => s.CanSelect(c.Id)).Id);
            s.EndSelectedActivation();
        }
    }

    [Fact]
    public void HollowCourtAuthorsFiveNeutralGoblinsOnTheLanes()
    {
        var goblins = Map.Fixtures.Where(f => f.TeamId == NeutralCampSettings.NeutralTeamId).ToArray();
        Assert.All(goblins, g => Assert.Equal(NeutralCampSettings.GoblinDefinitionId, g.DefinitionId));
        Assert.Equal(new GridPosition[] { new(8, 3), new(14, 4), new(21, 3), new(13, 17), new(16, 17) }.ToHashSet(),
            goblins.Select(g => g.Cell).ToHashSet());
        var s = Match();
        Assert.Equal(5, s.Activations.Neutrals.Count);
        Assert.Equal(28, s.Characters[Goblin].BaseStats.MaxHealth);
    }

    [Fact]
    public void GoblinsAreNeverSelectableAndNeverHoldUpTheRound()
    {
        var s = Match();
        Assert.False(s.CanSelect(Goblin));
        Assert.Equal(BattlefieldOutcome.Rejected, s.Select(Goblin).Outcome);
        FinishRound(s); // Only the ten champions activate.
        Assert.Equal(2, s.Round);
        Assert.False(Match(freeTesting: true).CanSelect(Goblin));
    }

    [Fact]
    public void GoblinsBlockTheirTile()
    {
        var s = Match();
        Assert.True(s.MovementMap.IsOccupied(Home));
        s.Characters["hooded_assassin"].SetTacticalPosition(new(Home.X, Home.Y + 1));
        s.Select("hooded_assassin");
        Assert.DoesNotContain(Home, s.ReachableDestinations().Keys);
    }

    [Theory]
    [InlineData("hooded_assassin", 1)]
    [InlineData("blue_nigel", 1)]
    [InlineData("beothuk_spirit_guardian", 2)]
    [InlineData("blue_gravebound_colossus", 1)]
    public void FightersNeedTwoBasicAttacks(string attacker, int distance)
    {
        var s = Match();
        s.Characters[attacker].SetTacticalPosition(new(Home.X, Home.Y + distance));
        s.Select(attacker);
        s.BeginAttackTargeting();
        var preview = s.PreviewAttack(Goblin);
        Assert.True(preview.CanExecute, preview.Reason);
        int hit = preview.EstimatedOpeningDamage!.Value;
        Assert.InRange(hit, 14, 27); // Never one opening strike; two always do it.
    }

    [Fact]
    public void TheHealerNeedsThreeHits()
    {
        var s = Match();
        s.Characters["gentle_guardian"].SetTacticalPosition(new(Home.X, Home.Y + 1));
        s.Select("gentle_guardian");
        s.BeginAttackTargeting();
        Assert.True(s.PreviewAttack(Goblin).EstimatedOpeningDamage < 14);
    }

    [Fact]
    public void GoblinsCounterInRangeButNotAgainstABow()
    {
        var melee = Strike(Match(), "hooded_assassin");
        Assert.True(melee.Combat!.CounterattackOccurred);
        var bow = Strike(Match(), "beothuk_spirit_guardian", 2);
        Assert.False(bow.Combat!.CounterattackOccurred);
    }

    [Fact]
    public void KillingAGoblinPaysEngageAndKillGoldButNoVictoryPoints()
    {
        var s = Match();
        var goblin = s.Characters[Goblin];
        goblin.TakeDamage(goblin.CurrentHealth - 1);
        Assert.True(Strike(s, "hooded_assassin").Combat!.DefenderDefeated);
        Assert.Equal(s.Economy.Settings.StartingGold + s.Economy.Settings.EngageGold + s.Economy.Settings.KillGold, s.Economy.Gold(1));
        Assert.DoesNotContain(s.Victory.Awards, a => a.Reason.Contains(Goblin));
        Assert.False(s.MovementMap.IsOccupied(Home)); // A fallen goblin no longer blocks.
    }

    [Fact]
    public void AGoblinCounterKillEarnsNobodyAnything()
    {
        var s = Match();
        var assassin = s.Characters["hooded_assassin"];
        assassin.TakeDamage(assassin.CurrentHealth - 1);
        Assert.True(Strike(s, "hooded_assassin").Combat!.AttackerDefeated);
        Assert.Equal(s.Economy.Settings.StartingGold + s.Economy.Settings.EngageGold, s.Economy.Gold(1));
        Assert.Equal(s.Economy.Settings.StartingGold, s.Economy.Gold(2));
        Assert.DoesNotContain(s.Victory.Awards, a => a.Reason.Contains("hooded_assassin"));
    }

    [Fact]
    public void AFallenGoblinReturnsToItsTileAtFullHealthAfterThreeRounds()
    {
        var s = Match();
        var goblin = s.Characters[Goblin];
        goblin.TakeDamage(goblin.CurrentHealth - 1);
        Strike(s, "hooded_assassin");
        Assert.Equal(4, s.NeutralReturnRound(Goblin));
        FinishRound(s);
        FinishRound(s);
        Assert.Equal(3, s.Round);
        Assert.True(goblin.IsDefeated);
        FinishRound(s);
        Assert.Equal(4, s.Round);
        Assert.False(goblin.IsDefeated);
        Assert.Equal((Home, goblin.BaseStats.MaxHealth), (goblin.TacticalPosition!.Value, goblin.CurrentHealth));
        Assert.Contains(Goblin, s.LastRespawned);
        Assert.Null(s.NeutralReturnRound(Goblin));
    }

    [Fact]
    public void AGoblinWaitsWhileSomeoneStandsOnItsTile()
    {
        var s = Match();
        var goblin = s.Characters[Goblin];
        goblin.TakeDamage(goblin.CurrentHealth);
        s.Characters["blue_nigel"].SetTacticalPosition(Home);
        FinishRound(s); FinishRound(s); FinishRound(s);
        Assert.Equal(4, s.Round);
        Assert.True(goblin.IsDefeated);
        s.Characters["blue_nigel"].SetTacticalPosition(new(Home.X, Home.Y + 2));
        FinishRound(s);
        Assert.False(goblin.IsDefeated);
        Assert.Equal(Home, goblin.TacticalPosition);
    }

    [Fact]
    public void HoverCardDescribesAGoblinAsNeutral()
    {
        var p = MobaHudPresentation.Capture(Match(), Goblin);
        Assert.Equal("NEUTRAL", p.Team);
        Assert.Contains("no VP", p.Stats);
        Assert.Equal("NEUTRAL", MobaForecastLine.Team(NeutralCampSettings.NeutralTeamId));
    }
}

public class ActivationManagerNeutralTests
{
    private static Character Unit(string id, int team) => new(id, id, team, new CharacterStats(10, 1, 1, 1, 1, 1, 1, 1));

    [Fact]
    public void NeutralsAreParticipantsButNeverActivate()
    {
        var blue = Unit("b", 1); var red = Unit("r", 2); var goblin = Unit("g", 0);
        var manager = new ActivationManager(new[] { blue }, new[] { red }, 1, neutrals: new[] { goblin });
        Assert.Equal(new[] { blue, red, goblin }, manager.Participants);
        manager.StartActivation(blue); manager.CompleteActivation();
        manager.StartActivation(red); manager.CompleteActivation();
        Assert.True(manager.IsRoundComplete);
        Assert.Throws<ArgumentException>(() => manager.StartActivation(goblin));
    }

    [Fact]
    public void ANeutralCannotShareAPlayersTeam()
        => Assert.Throws<ArgumentException>(() => new ActivationManager(new[] { Unit("b", 1) }, new[] { Unit("r", 2) }, 1,
            neutrals: new[] { Unit("g", 1) }));
}
