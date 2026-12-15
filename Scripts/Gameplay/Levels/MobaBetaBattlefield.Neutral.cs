using Godot;

public partial class MobaBetaBattlefield
{
    /// <summary>DEV goblin stats, claws and respawn delay (GAME_DESIGN §2).</summary>
    [Export] public BetaNeutralCampSettings DevelopmentGoblins {get;set;}=new();
}
