# Architecture

How the code is organised and who owns which decisions.

## Principle: three layers, one authority

```
┌──────────────────────────────────────────────────────────────┐
│ Presentation (Godot nodes, GDScript, shaders)                │
│ MobaBetaBattlefield.*  HUD  StaticTacticalCharacter          │
│ CharacterAnimationController  WorldEffects  WorldLighting    │
│        reads results, sends commands, never decides          │
└───────────────▲──────────────────────────┬───────────────────┘
                │ results / snapshots      │ commands (with request IDs)
┌───────────────┴──────────────────────────▼───────────────────┐
│ Match session (plain C#, match-scoped, no static state)      │
│ MobaHotseatSession.*  CastleControlService  BetaScoring      │
│ TacticalActivationTimer  MobaMovementMap  BetaSceneReader    │
└───────────────▲──────────────────────────┬───────────────────┘
                │                          │
┌───────────────┴──────────────────────────▼───────────────────┐
│ Core rules (pure C#, namespace PawnsOfDivinity.Core.*)        │
│ Characters  Combat  Statuses  Turns  Abilities  Terrain       │
│ Gameplay (movement, forced movement)  Equipment               │
└──────────────────────────────────────────────────────────────┘
```

- **Core** decides everything about gameplay and has no dependency on scene nodes. It is tested directly by xUnit.
- **Session** owns one match: the roster of live `Character` objects, lifecycle, activation manager, executors, RNG, scoring and timer. It turns UI intents into validated core commands and returns immutable results. Most session code is also testable without Godot.
- **Presentation** renders session state, plays animations and effects after a result exists, and blocks input while a result is being shown. It never changes HP, position, ownership or score.

Rules that follow from this:

- Every command carries a unique request ID. A repeated ID returns `AlreadyProcessed`, so double-clicks and replayed callbacks cannot apply damage twice.
- Previews never roll RNG or spend resources.
- Capture happens when `MovementActionExecutor` completes the discrete move, before the walking animation finishes.
- If a combat resolution fails part-way, applied state is kept and the session freezes for a reset rather than replaying.

## Folder map

```
Scripts/
  Core/                         Pure rules
    Characters/                 Character, CharacterStats, CharacterDefinition, Registry, Factory,
                                TemporaryStatModifier(s); Definitions/ (six characters)
    Abilities/
      Shared/                   AbilityDefinition, cooldown tracker, eligibility, targeting,
                                AttackIntent, AbilityUseFinalizer, SilenceEligibility
      <Character>/<Ability>/    One folder per ability: executor, context, result, service
    Combat/                     CombatExchangeResolver (opening/counter/follow-up),
                                SingleStrikeResolver, Damage/Accuracy calculators, HitRoller,
                                WeaponTriangle, healing, shields, delayed attacks
    Statuses/                   StatusTracker, Poison batch, timed-status batch, cleanse
    Terrain/                    Smoke placement and areas
    Turns/                      RoundLifecycleManager, ActivationManager, AttackActionExecutor,
                                RoundPreparation/Cleanup coordinators, Restrictions/ (taunt)
    Gameplay/                   MovementActionExecutor, ForcedMovementService, collisions
    Equipment/                  ScrollDefinition, scroll replacement
  Gameplay/
    Levels/                     THE ACTIVE GAME. Session, battlefield node, HUD, layout, scoring,
                                timer, animation controller, characters on the board
    Battlefield/                BattlefieldSession (reused combat config) + legacy 16×16 prototype
    Movement/                   GridPathfinder (shortest paths)
    Units/                      TacticalUnit (legacy prototype)
  World/                        GDScript art tools: OuterKingdom (procedural valley), BakeLandscape,
                                BakeForestBank, WorldEffects, WorldLighting, ReviewBattlefield,
                                ReviewEquipment, terrain tile authoring
Scenes/
  CliffsideArenaHollowCourt.tscn   Entry scene (main_scene)
  Battlefields/
    HollowCourtLandscape.scn       Baked surrounding world (generated)
    CliffsideArena/                Earlier art pass of the same 30×20 board
    MobaBeta/                      Greybox beta board (+ Elements/), still has Time Weaver
    prototype/                     Nested scratch project (causes an import warning)
  Assets/Levels/                   GoldMine and HollowCourt level scenes
  Tests/CharacterAnimationVerification.tscn
Assets/                           Runtime assets (mostly git-ignored)
  Characters/  Animations/  CourtEquipment/  Levels/  Shaders/{Court,Retro}/  UI/  Meshy/
addons/
  terrain_3d/                     Terrain3D 1.1.0 (painted lanes)
  hollow_court_retro_preview/     Editor preview of the retro material adapter
  psx_shader/                     Retro shader source
Tests/PawnsOfDivinity.Tests/      xUnit: Abilities, Characters, Combat, Equipment, Levels,
                                  Scenarios (+ Matchups), Statuses, Turns
Tools/                            Blender/Python/GDScript pipeline scripts (git-ignored)
SourceAssets/                     Editable Blender, Meshy, Mixamo sources (git-ignored)
artifacts/                        Logs and captures from verification runs (git-ignored)
```

## The active game: `Scripts/Gameplay/Levels`

| Type | Kind | Responsibility |
|---|---|---|
| `MobaBetaBattlefield` (+ partials) | Godot `Node3D`, root of the entry scene | Input, camera, selection, targeting modes, HUD wiring, overlays, verification entry points. Partials: `.Assassin`, `.Objectives`, `.Timer`, `.TacticalGrid`, `.Planning`, `.Surface`, `.FreeTesting`, `.ForestReview`, `*Verification` |
| `MobaHotseatSession` (+ partials) | Plain C# | Match authority: roster, turn order, movement, attacks (`.Attacks`), Assassin abilities (`.Assassin`), objectives (`.Objectives`), transfers (`.Transfers`), timer (`.Timer`), free testing |
| `BetaSceneReader`, `BetaBoardDefinition`, `BetaLevelElement`, `AuthoredLevelData` | Scene → data | Extract cells, regions, castles, capture/deployment cells and fixtures from the authored scene. **The scene's tagged elements are the map authority.** |
| `MobaBetaLayout`, `MobaMovementMap` | Data | Board constants; walkability and cost queries for the pathfinder |
| `CastleControlService` | Plain C# | Capture, contest, ownership, transfer eligibility |
| `BetaScoringSettings`, `DevelopmentScoringProfile`, `MobaVictoryState` | Resource / C# | DEV VP values, pending vs banked VP, threshold and tie policy |
| `TacticalActivationTimer`, `BetaActivationTimerSettings` | C# / Resource | Monotonic per-activation clock (injectable time source) |
| `BetaAssassinSettings` | Resource | DEV unarmed fallback and smoke-over-obstacle switch |
| `StaticTacticalCharacter` | Godot node | One unit on the board: model, facing, team disc, health bar, picking body, equipment sockets. Bound to a core `Character` by `CharacterId`/`DefinitionId`/`TeamId` inspector fields |
| `CharacterAnimationController`, `CharacterAnimationState` | Godot / C# | Clip resolution, crossfades, queueing, cue dispatch (see `ANIMATION_PIPELINE.md`) |
| `CourtGrips` | Data | Measured weapon grip offsets for 11 rigs |
| `MobaTacticalHud` (+ `.OathSeal`), `MobaCombatHud`, `MobaHudPresentation`, `MobaCombatPresentation`, `MobaCommandPresentation`, `MobaHudStyle` | Godot UI / C# view models | HUD, forecasts, history, notifications |
| `MobaUnitPicking`, `MobaMovementPreview`, `MobaHealthBarVisibility`, `ForestUnitReadability` | C# helpers | Deterministic model picking, route preview, bar visibility, silhouette readability in forests |

`Scripts/Gameplay/Battlefield/BattlefieldSession.cs` predates the beta session. The beta session reuses its `FixtureAttack` DEV loadout table. `Battlefield.cs`, `TacticalMap.cs`, `TacticalUnit.cs` and `GridPosition.cs` belonged to the deleted 16 × 16 scene and are candidates for removal once nothing references them.

## Coordinates

- Grid cell (X, Y), zero-based, X to the east, Y to the south (north = Y 0). 30 columns × 20 rows.
- World: 1.25 units per cell. The visible height sampler reads `UpperForestLane/ForestTerrain`, `LowerMeadow/MeadowTerrain` and the central ground mesh, but **all gameplay cells are flat**; height is visual only.
- Mirror: X → 29 − X for gameplay; the art mirror uses world X → 32 − X for some imported pieces (see archive `RedMirroredEnvironment.md`).

## Map authority

1. Gameplay: tagged `BetaLevelElement` nodes and fixtures in the entry scene, read by `BetaSceneReader`.
2. Visual coverage (forest canopy cells etc.): separate JSON or scene data, validated against gameplay but never used to infer it.
3. Decoration: meshes, MultiMeshes and the baked landscape have no collision or navigation.

## Rendering

- GL Compatibility renderer (Forward+ also works for High quality comparisons).
- Autoload `RetroWorld` (`Assets/Shaders/Retro/RetroWorld.tscn`) converts imported standard materials beneath each unit's `Facing` node into the Court character-lighting shader, cached per source and team.
- `WorldLighting` and `WorldEffects` (GDScript) own lighting profiles and environmental magic. Quality via `-- --world-quality=low|medium|high`.
- Global shader parameters in `project.godot`: `world_wind`, fog and retro toggles (vertex snap and affine mapping are off).

## Testing layers

| Layer | Tool | Location |
|---|---|---|
| Pure rules | xUnit | `Tests/.../{Characters,Combat,Statuses,Turns,Abilities,Equipment}` |
| Multi-round scenarios and matchups | xUnit + scenario runner with scripted RNG | `Tests/.../Scenarios` |
| Session and layout | xUnit against the authored scene data | `Tests/.../Levels` |
| Scene integration | Godot command-line flags on the entry scene | `MobaBetaBattlefield.*Verification.cs` |
| Visual review | GDScript capture scripts | `Scripts/World/Review*.gd`, `Tools/Verify*.gd` |

See `DEVELOPMENT_TOOLS.md` for commands.

## Extending: adding an ability to the battlefield

Follow the Assassin pattern (`MobaHotseatSession.Assassin.cs` + `MobaBetaBattlefield.Assassin.cs`):

1. Session partial: `CanUse…`, `Preview…` (no RNG, no spending), `Execute…` with a unique request ID that calls the existing core executor and returns its immutable result.
2. Battlefield partial: Abilities panel entry, targeting highlights from the preview, confirm/cancel, refresh HUD from the result.
3. Map anything unresolved to an explicit DEV setting or an `Unresolved` rejection.
4. xUnit tests in `Tests/.../Levels/Moba<Character>Tests.cs`; extend the native smoke test.
5. Animation and VFX subscribe to cues only after the result exists.
