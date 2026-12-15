using Godot;
using System;
using System.Linq;

namespace PawnsOfDivinity.Gameplay.Levels;

/// <summary>Plays validated, per-rig skeletal clips. Owns no positions, stats, or combat rules.</summary>
public partial class CharacterAnimationController : Node
{
    private AnimationNodeStateMachinePlayback? _graph;
    private double _lastTime;
    private double _restTime;
    private bool _cinematic;
    public static string PlaybackPath(string original)
    {
        var path = $"res://Assets/Animations/Cinematic/{System.IO.Path.GetFileNameWithoutExtension(original)}.scn";
        return ResourceLoader.Exists(path) ? path : original;
    }
    public event Action<string>? PresentationCue;
    private AnimationPlayer? _player;
    private CharacterAnimationStateMachine? _states;
    public CharacterAnimationState? State => _states?.Current;
    /// <summary>An attack, hit, cast or other one-shot clip is still playing or queued.</summary>
    public bool PlayingAction => _states?.PlayingAction == true;
    public bool Initialize(Node3D model)
    {
        var skeleton = FindSkeleton(model);
        if (model.HasMeta("cinematic") && skeleton is not null)
        {
            _player = model.FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().Single();
            _player.ProcessMode = ProcessModeEnum.Always;
            _player.Active = true;
            skeleton.ProcessMode = ProcessModeEnum.Always;
            _states = new(Enum.GetValues<CharacterAnimationState>().Where(s => _player.HasAnimation(s.ToString())));
            _cinematic = true;
            _player.AnimationFinished += Finished;
            Reset();
            _player.Advance(0);
            return true;
        }
        var modelName = System.IO.Path.GetFileNameWithoutExtension(model.SceneFilePath);
        var path = $"res://Assets/Animations/Mixamo/{modelName}.tres";
        if (skeleton is null || !ResourceLoader.Exists(path))
        { GD.PushWarning($"Animation unavailable for {model.SceneFilePath}: skeleton/library missing."); return false; }
        var library = GD.Load<AnimationLibrary>(path);
        if (library is null) { GD.PushWarning($"Animation library could not load: {path}"); return false; }
        var basic = $"res://Assets/Animations/Court/{modelName}.tres";
        if (ResourceLoader.Exists(basic))
        {
            library = (AnimationLibrary)library.Duplicate();
            var attack = (Animation)GD.Load<Animation>(basic).Duplicate();
            foreach (var cue in new[] { "Impact", "Sound", "VFX", "ProjectileRelease", "SpellCast" })
                if (attack.HasMeta(cue) && !attack.HasMarker(cue))
                    attack.AddMarker(cue, attack.GetMeta(cue).AsDouble());
            library.AddAnimation("Attack_Basic", attack);
        }
        // Validate every binding before enabling any animation on this skeleton.
        foreach (var name in library.GetAnimationList())
        {
            var clip = library.GetAnimation(name);
            for (int i = 0; i < clip.GetTrackCount(); i++)
            {
                var track = clip.TrackGetPath(i);
                if (clip.TrackGetKeyCount(i)==0 || track.GetConcatenatedNames() != "." || track.GetSubNameCount() != 1 || skeleton.FindBone(track.GetSubName(0)) < 0)
                { GD.PushWarning($"{modelName}: incompatible animation track {track}"); return false; }
            }
        }
        // Imported animation systems were stopped by the fixture. Reuse a player when present;
        // static exports need one runtime player rooted directly at their own skeleton.
        _player = model.FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().FirstOrDefault();
        if (_player is null) { _player = new AnimationPlayer { Name = "CharacterAnimationPlayer" }; skeleton.AddChild(_player); }
        _player.RootNode = _player.GetPathTo(skeleton);
        foreach (var old in _player.GetAnimationLibraryList()) _player.RemoveAnimationLibrary(old);
        // Keep the imported library immutable when adding legacy timing cues.
        library = (AnimationLibrary)library.Duplicate();
        if (library.HasAnimation("Attack"))
        {
            var legacy = (Animation)library.GetAnimation("Attack").Duplicate();
            if (!legacy.HasMarker("Impact")) legacy.AddMarker("Impact", legacy.Length * (19.0 / 54));
            library.RemoveAnimation("Attack");
            library.AddAnimation("Attack", legacy);
        }
        _player.AddAnimationLibrary("", library);
        _player.ProcessMode = ProcessModeEnum.Always; _player.Active = true;
        skeleton.ProcessMode = ProcessModeEnum.Always;
        _states = new(Enum.GetValues<CharacterAnimationState>().Where(s => _player.HasAnimation(s.ToString())));
        // An authored graph can opt in with one state per clip and explicit cross-fades.
        var graphPath = $"res://Assets/Animations/Court/{modelName}Tree.tres";
        if (ResourceLoader.Exists(graphPath) && GD.Load<AnimationNodeStateMachine>(graphPath) is { } graph &&
            library.GetAnimationList().All(name => graph.HasNode(name)))
        {
            var tree = new AnimationTree { TreeRoot = graph, ProcessMode = ProcessModeEnum.Always };
            skeleton.AddChild(tree);
            tree.AnimPlayer = tree.GetPathTo(_player);
            tree.RootNode = tree.GetPathTo(skeleton);
            tree.AnimationFinished += Finished;
            tree.Active = true;
            _graph = tree.Get("parameters/playback").As<AnimationNodeStateMachinePlayback>();
        }
        else _player.AnimationFinished += Finished;
        Reset();
        return true;
    }
    public void SetMoving(bool moving)
    {
        var previous = State;
        if (_states?.SetMoving(moving) != true) return;
        // The fixture remains responsible for travel. Transitions are interruptible on short paths.
        if (_cinematic && (moving || previous == CharacterAnimationState.Walk))
        {
            var clip = moving ? "Walk_Start" : "Walk_Stop";
            _player!.Play(clip, .09, (float)_player.GetAnimation(clip).Length / (moving ? .29f : .36f));
            _restTime = 0;
        }
        else Play();
    }
    public void Request(CharacterAnimationState state) { if (_states?.Request(state) == true) Play(); }
    public double ClipLength(CharacterAnimationState state)
    {
        var name=(_states?.Resolve(state) ?? state).ToString();
        return _player?.HasAnimation(name)==true?_player.GetAnimation(name).Length:0;
    }
    public double AbilityCueTime(CharacterAnimationState action)
    {
        var marker = action switch
        {
            CharacterAnimationState.Ability_Healing => "Healing_Resolve",
            CharacterAnimationState.Ability_Taunt => "Taunt_Effect",
            CharacterAnimationState.Ability_IceField => "Arrow_Release",
            CharacterAnimationState.Ability_SpectralWall => "Wall_Form",
            _ => "Smoke_VFX_Start"
        };
        var name = action.ToString();
        if (_player?.HasAnimation(name) != true) return ImpactTime(action);
        var clip = _player.GetAnimation(name);
        return clip.HasMarker(marker) ? clip.GetMarkerTime(marker) : ImpactTime(action);
    }

    public double ImpactTime(CharacterAnimationState action)
    {
        var name = (_states?.Resolve(action) ?? action).ToString();
        if (_player?.HasAnimation(name) != true) return 0;
        var clip = _player.GetAnimation(name);
        return clip.HasMarker("Impact") ? clip.GetMarkerTime("Impact") : clip.Length * (19.0 / 54);
    }

    public override void _Process(double delta)
    {
        if (_cinematic && State is CharacterAnimationState.Idle or CharacterAnimationState.Portrait_Idle &&
            _player!.CurrentAnimation == State.Value.ToString())
        {
            _restTime += delta;
            // Stagger embellishments across the formation without consuming gameplay RNG.
            var delay = GetParent() is StaticTacticalCharacter fixture ? fixture.GetIndex() * 1.17 : 0;
            if (_restTime >= (State == CharacterAnimationState.Idle ? 14 + delay : 7))
                Request(State == CharacterAnimationState.Idle ? CharacterAnimationState.Idle_Flourish : CharacterAnimationState.Portrait_Flourish);
        }
        if (PresentationCue is null || _player is null || State is not { } state) return;
        if (_cinematic && _player.CurrentAnimation != state.ToString()) return;
        var clip = _player.GetAnimation(state.ToString());
        var time = _graph?.GetCurrentPlayPosition() ?? _player.CurrentAnimationPosition;
        foreach (var marker in clip.GetMarkerNames())
        {
            var at = clip.GetMarkerTime(marker);
            if (time >= _lastTime ? at > _lastTime && at <= time : at > _lastTime || at <= time)
                PresentationCue?.Invoke(marker.ToString());
        }
        _lastTime = time;
    }

    public void Reset()
    {
        _graph?.Stop();
        _player?.Stop();
        if (_states?.Reset() == true) Play();
    }
    private void Finished(StringName name)
    {
        if ((name == "Walk_Start" && State == CharacterAnimationState.Walk) ||
            (name == "Walk_Stop" && State == CharacterAnimationState.Idle)) { Play(); return; }
        if (Enum.TryParse<CharacterAnimationState>(name.ToString(), out var state) && _states?.Complete(state) == true) Play();
    }
    private void Play()
    {
        if (_states?.Current is not { } state) return;
        _lastTime = -1;
        _restTime = 0;
        var name = state.ToString();
        if (_graph is null) _player!.Play(name, customBlend: .12);
        else if (!_graph.IsPlaying() || _graph.GetCurrentNode() == name) _graph.Start(name);
        else _graph.Travel(name);
    }
    private static Skeleton3D? FindSkeleton(Node node)
    {
        if (node is Skeleton3D skeleton) return skeleton;
        foreach (var child in node.GetChildren()) if (FindSkeleton(child) is { } found) return found;
        return null;
    }
}
