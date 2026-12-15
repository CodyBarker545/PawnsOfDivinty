using System.Collections.Generic;

namespace PawnsOfDivinity.Gameplay.Levels;

public enum CharacterAnimationState {
    Idle, Walk, Attack, HitReaction, Death,
    Combat_Idle, Run, Attack_Basic, Attack_Counter, Attack_FollowUp, Attack_Critical,
    Hit_Reaction, Dodge, Block, Ability_Cast, Victory, Portrait_Idle,
    Idle_Flourish, Walk_Start, Walk_Stop, Respawn, Victory_Idle, Victory_End, Portrait_Flourish,
    Ability_SmokeBomb, Ability_Healing, Ability_Taunt, Ability_SpectralWall, Ability_IceField
}

/// <summary>Pure presentation policy. Death is terminal until reset; actions queue without overlap.</summary>
public sealed class CharacterAnimationStateMachine
{
    private readonly HashSet<CharacterAnimationState> _available;
    private readonly Queue<CharacterAnimationState> _pending = new();
    private bool _moving, _dead;
    public CharacterAnimationState? Current { get; private set; }
    public CharacterAnimationStateMachine(IEnumerable<CharacterAnimationState> available) => _available = new(available);
    public CharacterAnimationState Resolve(CharacterAnimationState state)
    {
        if (_available.Contains(state)) return state;
        return state switch
        {
            CharacterAnimationState.Attack or CharacterAnimationState.Attack_Basic or
            CharacterAnimationState.Attack_Counter or CharacterAnimationState.Attack_FollowUp or
            CharacterAnimationState.Attack_Critical => _available.Contains(CharacterAnimationState.Attack_Basic)
                ? CharacterAnimationState.Attack_Basic : CharacterAnimationState.Attack,
            CharacterAnimationState.Hit_Reaction => CharacterAnimationState.HitReaction,
            CharacterAnimationState.HitReaction => CharacterAnimationState.Hit_Reaction,
            CharacterAnimationState.Ability_Healing => _available.Contains(CharacterAnimationState.Ability_Cast)
                ? CharacterAnimationState.Ability_Cast : Resolve(CharacterAnimationState.Attack),
            CharacterAnimationState.Run => CharacterAnimationState.Walk,
            CharacterAnimationState.Combat_Idle or CharacterAnimationState.Portrait_Idle => CharacterAnimationState.Idle,
            _ => state
        };
    }

    /// <summary>True while a clip that must finish is playing (attack, hit, cast, respawn…). Idle flourishes do not count.</summary>
    public bool PlayingAction => OneShot(Current) && Current is not (CharacterAnimationState.Idle_Flourish or CharacterAnimationState.Portrait_Flourish)
        || _pending.Count > 0;
    private static bool OneShot(CharacterAnimationState? state) => state is not
        (null or CharacterAnimationState.Idle or CharacterAnimationState.Combat_Idle or
        CharacterAnimationState.Portrait_Idle or CharacterAnimationState.Walk or
        CharacterAnimationState.Run or CharacterAnimationState.Death or CharacterAnimationState.Victory_Idle);

    public bool SetMoving(bool moving)
    {
        _moving = moving;
        if (_dead || OneShot(Current) && Current != CharacterAnimationState.Idle_Flourish) return false;
        if (!moving && Current is CharacterAnimationState.Idle_Flourish or CharacterAnimationState.Victory_Idle) return false;
        return SelectLocomotion();
    }
    public bool Request(CharacterAnimationState state)
    {
        if (_dead) return false;
        if (state == CharacterAnimationState.Death)
        {
            _dead = true; _pending.Clear();
            return Select(_available.Contains(state) ? state : CharacterAnimationState.Idle);
        }
        state = Resolve(state);
        if (!_available.Contains(state)) return false;
        if (!OneShot(state))
        {
            _moving = state is CharacterAnimationState.Walk or CharacterAnimationState.Run;
            return !OneShot(Current) && Select(state);
        }
        if (OneShot(Current) && Current is not (CharacterAnimationState.Idle_Flourish or CharacterAnimationState.Portrait_Flourish))
        { _pending.Enqueue(state); return false; }
        return Select(state);
    }
    public bool Complete(CharacterAnimationState finished)
    {
        if (_dead || Current != finished || !OneShot(finished)) return false;
        if (_pending.TryDequeue(out var next)) { Current = null; return Select(next); }
        if (finished == CharacterAnimationState.Portrait_Flourish && _available.Contains(CharacterAnimationState.Portrait_Idle))
            return Select(CharacterAnimationState.Portrait_Idle);
        if (finished == CharacterAnimationState.Victory && _available.Contains(CharacterAnimationState.Victory_Idle))
            return Select(CharacterAnimationState.Victory_Idle);
        return SelectLocomotion();
    }
    public bool Reset()
    { _pending.Clear(); _dead = false; _moving = false; Current = null; return SelectLocomotion(); }
    private bool SelectLocomotion() => Select(_moving && _available.Contains(CharacterAnimationState.Walk)
        ? CharacterAnimationState.Walk : CharacterAnimationState.Idle);
    private bool Select(CharacterAnimationState state)
    {
        if (!_available.Contains(state) || Current == state) return false;
        Current = state; return true;
    }
}
