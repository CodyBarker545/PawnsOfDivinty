# Animation pipeline

How character motion gets from source files into the game, and the contract the game expects.

## Rule

Animation presents results; it never produces them. Damage, HP, position, facing for gameplay, death and turn order are decided by the core before any clip plays. Grid movement moves the fixture; clips are in place and never animate the fixture's position, rotation or scale.

## State contract

Every character must support these states. Names are what `CharacterAnimationState` requests.

| State | Required | Loop | Fallback if missing |
|---|---|---|---|
| Idle | ✅ | Yes | — |
| Walk | ✅ | Yes, in place | — |
| Attack | ✅ | No | — |
| HitReaction | ✅ | No | — |
| Death | ✅ | No, hold final pose; terminal | — |
| Attack_Basic | Optional | No | Attack |
| Hit_Reaction | Optional | No | HitReaction |
| Attack_Counter, Attack_FollowUp, Attack_Critical | Optional | No | Attack |
| Combat_Idle, Portrait_Idle | Optional | Yes | Idle |
| Run | Optional | Yes | Walk |
| Dodge, Block, Ability_Cast, Victory | Needed for polish | No | **None — clip must be authored** |

Hollow Court uses the five packed scenes `Assets/Characters/<Character>/Animations/Cinematic/N64<Character>.scn`. Each scene contains 16 clips, including Attack_Basic and Hit_Reaction in place of the older names. Time Weaver and rigs without a cinematic scene retain the legacy path.

## Cinematic pipeline

Run from the project root with Blender 5.2 and the Godot 4.7.2 Mono console executable.

```powershell
& $blender -b --factory-startup --python-exit-code 1 -P Tools/BakeCourtActions.py
& $godot --headless --path . --quit-after 2 --script Tools/PackCourtActions.gd
& $godot --path . res://Scenes/Tests/CharacterAnimationVerification.tscn
```

The bake reads the Assassin portrait master, Gentle Guardian master, revised Nigel and Spirit Guardian masters and the Colossus ChainAttack master under `SourceAssets/Animations/Court`. It evaluates poses, equipment and morphs at 30 fps. Review geometry and the extra test Idle.035 are omitted. Intermediate GLBs and marker data live in `artifacts/CourtBake`. The packed scenes include materials and animations, so ship the scenes with the build. These local assets and tools are ignored by Git.

The battlefield keeps the original fixture paths and selection bounds. Its visual child uses the matching packed scene at runtime. Each portrait uses a separate animation player. Walk transitions are compressed to match the existing movement presentation and can be interrupted. Attack_Impact, Magic_Release or Arrow_Release supplies the Impact cue. Markers sharing a timestamp are separated by 0.1 ms. Hollow Court requests the five signature clips after successful casts. AbilityCueTime reads Smoke_VFX_Start, Healing_Resolve, Wall_Form, Arrow_Release and Taunt_Effect for visual timing. Missing markers fall back to Impact timing.

## Sources

| Source | Location | Notes |
|---|---|---|
| Mixamo base set (5 FBX, 99-bone rig) | `SourceAssets/characters/_base/animations/` | Breathing Idle (9.93 s), Walking (1.03 s), Standing Melee Attack Downward (2.27 s), Standing React Small From Headshot (0.97 s), Standing Death Backward 01 (2.57 s). No run clip. |
| Court clips (Blender-keyed) | `SourceAssets/CourtEquipment/` → `Assets/Characters/<Character>/Animations/Court/` | Override Attack/Hit on three rigs: Gentle Guardian (raised-scroll cast), Gravebound Colossus (thrust behind shield), Spirit Guardian (bow) |
| Character models | `Assets/Characters/<Character>/Models/N64*.glb` (Hollow Court), `Assets/Characters/<Character>/Models/Legacy/*.glb` (older six) | Static rigs, no embedded clips |

## Bake: Mixamo → each rig

`Tools/BakeMixamoAnimations.py` (Blender, background or MCP):

1. Loads the Mixamo FBX and the target rig in an isolated working scene; never saves source `.blend` files.
2. Transfers global rest-relative rotations to ~22 matched body bones, deriving local rotations from the target's own hierarchy. Bones are never renamed, added or reparented. Unmatched helper/finger bones stay at rest.
3. Scales hip height by the target/source proportion ratio. Walk has all horizontal hip motion removed (in place).
4. Applies per-rig **arm bind-direction calibration** (fixes inward-folded idle arms).
5. Corrects Death hip height from the exact skinned vertex heights, with 0.01 clearance, so bodies don't sink into the floor.
6. Writes a Godot `AnimationLibrary` per rig to `Assets/Characters/<Character>/Animations/Mixamo/Legacy/<Rig>.tres` (paths from `Pipeline/asset_paths.py`; existing libraries are only replaced with `--allow-overwrite`), review GLBs to `artifacts/animations/`, and `Assets/Characters/Shared/Animations/MixamoBakeManifest.json` with source hashes, frame counts and state mapping.

```powershell
& $blender --background --factory-startup --python Tools/BakeMixamoAnimations.py -- --character Assassin
# omit --character to bake every rig
python Tools/VerifyMixamoExports.py   # hashes, clip names, bone-only tracks, in-place Walk
```

Rigs with unusual hierarchies get an explicit bone map in the bake script (e.g. the 24-bone `AssassinTextured` rig with a reverse-numbered spine).

## Runtime

| Piece | Role |
|---|---|
| `CharacterAnimationState` (pure C#) | Locomotion (Idle/Walk) without restarting the same state; queued one-shot actions; Death is terminal and takes priority; `Reset` returns to Idle; missing optional clips fall back silently |
| `CharacterAnimationController` (Godot) | Finds the model's skeleton, validates every track binding and key count, creates `CharacterAnimationPlayer` under the skeleton, crossfades on state changes, advances on `AnimationFinished`, and dispatches **cues** |
| `StaticTacticalCharacter` | Starts/stops Walk around the visual tile queue, turns `Facing` toward travel/targets, triggers HitReaction/Death from real HP changes, attaches equipment, hides gear on defeat |
| `MobaCombatHud` | Forwards the resolved opening/counter/follow-up journal to `PresentAttack`, including misses |
| `CourtGrips` | Measured grip offsets for 11 rigs (two centimetre-scale hands need ×100 correction). Primary, off-hand, back and hip bones supported |

**Cues.** The controller exposes Impact plus sound, VFX, projectile and cast-marker cues. Impact currently drives HUD timing only; the other cues have no subscribers yet — that is the hook for `VFX_PIPELINE.md` and audio.

An optional per-rig `AnimationTree` with a matching state graph is supported, but playback today uses `AnimationPlayer`.

## Shading masks (affects how clips look)

Each playable model has Body and Detail 1024² UV0 masks in `Assets/Characters/<Character>/Textures/` (see `ART_DIRECTION.md`). Regenerate after any geometry or UV change:

```powershell
& $blender -b --factory-startup --python-exit-code 1 -P Tools/CharacterUV.py
python Tools/CharacterMasks.py
& $godot --headless --editor --path . --import
```

## Adding or replacing a character model

1. Put the editable source in `SourceAssets/`; export a GLB with one skin, Y-up, metres, feet on the origin, facing −Z.
2. Bake the five base clips to the new rig and verify (above).
3. Measure grips and add an entry to `CourtGrips`; run `Scripts/World/ReviewEquipment.gd` (headless checks counts, skeleton transforms, grip proximity, no collision bodies).
4. Generate shading masks; add a profile in `CourtStyle.tres` → Characters.
5. Point the fixture's model at the new GLB, keeping it under the fixture's `Facing` node and setting `TeamId`.
6. Run `Scenes/Tests/CharacterAnimationVerification.tscn` (graphical run writes `artifacts/animation_<State>.png`) and the battlefield smoke test.

## Verification

```powershell
& $godot --path . res://Scenes/Tests/CharacterAnimationVerification.tscn
& $godot --path . --script res://Scripts/World/ReviewEquipment.gd   # add --legacy or --weaver
dotnet test Tests/PawnsOfDivinity.Tests/PawnsOfDivinity.Tests.csproj --filter CharacterAnimationState
```

## Known problems

- Walk feet slide: a single gait is not speed-matched to each body.
- Inherited death poses can float or intersect the ground; long props can clip the body during reactions.
- Nigel and Spirit Guardian rigs have no articulated fingers. Nigel uses fitted glove meshes and the Spirit Guardian has animated bowstring segments.
- Time Weaver has no Hollow Court model; its fire release clip is provisional.
- Continuous foot planting, cloth/armour contacts and finger closure are not certified.

## Next animation work (priority order)

1. Review the five cast timings and VFX from both player views.
2. Add a Block/shield reaction.
3. Fix Death grounding and prop clipping on the five Hollow Court rigs.
4. Adapt projectile travel to individual target distances.
