# VFX pipeline

What effects exist, the rules every effect must follow, and the plan for gameplay effects. **Most of this pipeline is not built yet**; sections are labelled *Exists* or *Planned*.

## Rules

1. **Effects show results, never cause them.** An effect starts only after the session returns a result (hit, miss, heal, status applied, terrain created). No effect may change HP, position, statuses or turn order, and no gameplay waits on a particle system finishing.
2. **Persistent world effects mirror gameplay state.** Smoke, ice, ghost walls and shields are drawn from the authoritative terrain/status data each refresh, and disappear when that data says they expire — not on a timer of their own.
3. **Readability first.** Units, team colour, selection, movement and targeting marks must stay legible through any effect at the default tactical camera. Keep the grid visible.
4. **Colour language** (from `ART_DIRECTION.md`): Blue team arcane `#537CD2`/`#4CBAFF`, Red team crimson `#843940`/`#FF5547`, neutral amethyst `#A38AF1`, contested amber `#FFC367`, sacred gold `#BFA06A`. Don't use team colours for neutral effects. Pair colour with shape or text for colour-blind players.
5. **Renderer budget.** GL Compatibility: no volumetric fog, no screen-space effects, no heavy full-screen passes. Prefer `CPUParticles3D` with low counts, unshaded additive quads, small bounded `OmniLight3D`s without shadows, and shader-driven tile overlays. Scale particle density by quality profile.

## Exists

| Effect | Where | Driven by |
|---|---|---|
| Central crystal emission, pulse, charge light, motes, dust | `Scripts/World/WorldEffects.gd`, `Assets/Levels/CliffsideArenaHollowCourt/Zones/OuterKingdom/ImpactCrystal.gdshader` | Central control state (neutral / Blue / Red / disputed) |
| Forward-court sigils and ward lights | `WorldEffects.gd`, `CourtSigil.gdshader` | Castle ownership; amber pulse when contested |
| Wind on foliage | Global shader param `world_wind` | `WorldEffects.wind_strength` |
| Cast rings and motes | `MobaBetaBattlefield.AbilityEffects.cs` | Committed cast and signature clip marker time. Smoke effects use the cloud centre. |
| Shield bubble, ice glyphs and spectral wall spikes | `MobaBetaBattlefield.AbilityEffects.cs` | Visible pawn shield HP and session terrain areas |
| Smoke Bomb cloud | Translucent blue-grey tile tint on the tactical grid | Session smoke areas |
| Selection, movement, attack and transfer highlights | Tactical grid overlay (G toggles the grid only); blue/red range zones via `Assets/Shaders/RangeZone.gdshader` | Session previews |
| Floating combat feedback (HIT/MISS, damage) and history | `MobaCombatHud`, `MobaCombatPresentation` | Combat exchange result |
| Defeated unit grey-out | `StaticTacticalCharacter` | HP = 0 |

Inspector controls on `WorldEffects`: `crystal_emission`, `crystal_pulse_speed`, `particle_density`, `wind_strength`, team colours, `float_height`. Low quality reduces crystal particles.

## Hook points (exist, unused)

`CharacterAnimationController` dispatches cues during clips: **Impact** (used for HUD timing), **sound**, **VFX**, **projectile** and **cast marker**. Subscribe to these for timing. Attach effects to the bone sockets already used for equipment (primary hand, off hand, back, hip) or to the fixture's `Facing` node.

## Planned architecture

```
Session result ──► EffectDirector ──► EffectLibrary (id → PackedScene + params)
                         │                    │
                         │                    └─ pooled instances, quality scaling
                         └─ waits for animation cue (Impact / Cast / Projectile)
```

- **`EffectDirector`** (one per battlefield, presentation layer). Receives immutable result events (`AttackResolved`, `HealApplied`, `ShieldApplied`, `StatusApplied`, `TerrainCreated`, `TerrainExpired`, `UnitDefeated`, `CaptureChanged`) and schedules effects at the right animation cue. Never holds gameplay state.
- **`EffectLibrary`** resource mapping stable effect IDs (e.g. `hit.physical`, `hit.magic`, `status.poison.apply`, `terrain.spirit_frost`) to scenes and default parameters, so art can change without code.
- **Effect scene contract:** root `Node3D` with an `EffectInstance` script exposing `Play(context)`, `Stop()`, and a `Finished` signal; self-cleans or returns to a pool; reads `quality` and `team_color`.
- **Persistent effects** (smoke, ice, walls, shields, status auras) are keyed by gameplay IDs and reconciled each refresh: create if new, keep if present, remove if gone.
- **Tests:** xUnit for event-to-effect mapping and reconciliation; native smoke asserts no orphaned effect nodes after Reset and stable node counts.

## Effect list to build

Priority A is required for the abilities being wired in `ROADMAP.md`.

| Priority | Effect | Trigger | Notes |
|---|---|---|---|
| A | Physical hit spark, magic hit burst, miss whiff | Attack result at Impact cue | Small, team-neutral |
| A | Damage number polish, shield-absorb chip | Attack result | Shield absorption shown separately |
| A | Heal glow (Healing Light) | Heal result | Gold-white, upward motes |
| A | Shield bubble (Sanctuary Shield) | Shield present on unit | Persistent while shield HP > 0 |
| A | Status icons/auras: Poison, Burn, Frostbite, Paralysis, Silence, Disarm, Blessing | Status tracker | Icon above health bar + subtle body tint |
| A | Spirit Frost ice field | Terrain present | Tile decal + frost rim; replaces plain tint |
| A | Wailing Rampart ghost walls | Terrain present | Translucent spectral wall, readable as blocking |
| A | Smoke Bomb cloud upgrade | Terrain present | Volume-looking billboards; keep grid lines visible |
| A | Temporal Ignition mark + delayed burst | Pending delayed attack; resolution at round start | Mark on target until resolution |
| A | Provoking Roar shockwave + taunt mark | Taunt applied | Mark until cleanup |
| A | Brutal Knockback impact + collision | Forced movement result | Dust on collision |
| A | Impaling Sentinel ready stance + reaction strike | Sentinel prepared / reaction | |
| B | Projectiles: arrow, fire bolt, light bolt | Projectile cue | Travel time is cosmetic only |
| B | Smoke teleport vanish/appear | Teleport result | |
| B | Arcane Transmutation scroll swap | Equipment change result | |
| B | Castle capture burst, transfer beam | Capture / transfer result | |
| B | Death dissolve | Unit defeated | Keep body readable until removed |
| C | Victory and round-start banners | Match state | UI, not world |

## Authoring workflow

1. Prototype in a test scene with the tactical camera at default zoom; check both teams and the forest areas.
2. Keep textures small (≤ 256² for particles), one shared atlas where possible, unshaded/additive materials.
3. Register in `EffectLibrary`; never hard-code paths in gameplay code.
4. Verify Low/Medium/High (`-- --world-quality=...`) and record frame time in `PROJECT_STATUS.md` if it moves more than 0.5 ms.
5. Effects that use generated textures (Meshy, image tools) need source and licence recorded under `SourceAssets/`.
