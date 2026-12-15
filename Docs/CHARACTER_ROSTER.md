# Character roster

Six characters. Rules text matches `Scripts/Core/Characters/Definitions/*.cs` and `GAME_DESIGN.md`. Each has two active abilities (Main Actions) and one passive.

## Overview

| ID | Name | Role | Weapon | Range | Model in main scene |
|---|---|---|---|---|---|
| `hooded_assassin` | Hooded Assassin | Flanker, disruption | Daggers (Sword) | 1 | `N64HoodedAssassin.glb` |
| `gentle_guardian` | Gentle Guardian | Healer, support | Light magic (Scroll) | 1–2 | `N64GentleGuardian.glb` |
| `time_weaver` | Time Weaver (Ash Scholar) | Elemental mage | L1 fire scroll | 1–2 | **None** — only `MobaBeta/TimeWeaver.glb` in the older scene |
| `nigel` | Nigel | Berserker, frontline | Axe | 1 | `N64Nigel.glb` |
| `gravebound_colossus` | Gravebound Colossus | Tank, anti-flank | Lance + shield | 1 | `N64GraveboundColossus.glb` |
| `beothuk_spirit_guardian` | Beothuk Spirit Guardian | Archer, terrain control | Bow | 2–3 | `N64BeothukSpiritGuardian.glb` |

## Production tracker

✅ done and verified · 🟡 partial · ❌ not started. "Core" = rules implemented and unit-tested. "In game" = usable from the battlefield UI.

| Character | Model | Texture | Rig | Base 5 clips | Weapon prop | Ability anims | Abilities: core | Abilities: in game | VFX | SFX |
|---|---|---|---|---|---|---|---|---|---|---|
| Hooded Assassin | ✅ | ✅ | ✅ | ✅ | ✅ Vesper ×2 | ✅ | ✅ 3/3 | ✅ one active | 🟡 first pass | ❌ |
| Gentle Guardian | ✅ | ✅ | ✅ | ✅ (Court cast) | ✅ Sunleaf | ✅ | ✅ 3/3 | ✅ one active | 🟡 first pass | ❌ |
| Time Weaver | 🟡 old model | ✅ | ✅ | ✅ (old rig) | 🟡 Ember, old rig | ❌ | ✅ 3/3 | ❌ | ❌ | ❌ |
| Nigel | ✅ | ✅ | ✅ (no fingers) | ✅ | ✅ Sunder | ✅ | ✅ 3/3 | ✅ one active | 🟡 first pass | ❌ |
| Gravebound Colossus | ✅ | ✅ | ✅ | ✅ (Court thrust) | ✅ Spire + Chancel | ✅ | ✅ 3/3 | ✅ one active | 🟡 first pass | ❌ |
| Beothuk Spirit Guardian | ✅ | ✅ | ✅ (no fingers) | ✅ (Court bow) | ✅ Rime | ✅ | ✅ 3/3 | ✅ one active | 🟡 first pass | ❌ |

The match exposes one active ability per Hollow Court pawn. Shadow Strike, Brutal Knockback, Impaling Sentinel, Frostbite Arrow and Time Weaver remain outside this selection.

---

## Hooded Assassin — flanker

38 HP · STR 17 · DEF 8 · INT 5 · RES 9 · WIS 4 · SPD 24 · MOV 6. Fastest unit; follows up on almost everyone.

- **Smoke Bomb** (active, reuse 3). 5 × 5 cloud centred on the Assassin, then teleport to a legal unoccupied cell in that cloud. Inside smoke the Assassin is invisible unless an enemy is orthogonally adjacent, it attacks, or it leaves. AoE still hits it. Cloud lasts the casting round and the next. Clouds that would extend off the board are rejected.
- **Shadow Strike** (active, no cooldown). Range-1 physical attack. +3 opening damage if visible; +5 and 1-round Disarm on a hit if invisible. Reveals the Assassin. Normal counters/follow-ups; the bonus never repeats on the follow-up.
- **Smoke Veil** (passive). +20 evasion points while in smoke, even when revealed.
- Open: fog of war, smoke overlap, line of sight, re-entering invisibility after being revealed.
- Visuals: two Vesper daggers. The strike reads as a thrust; needs an alternating off-hand sequence and tighter fingers.

## Gentle Guardian — healer

44 HP · STR 7 · DEF 11 · INT 12 · RES 15 · WIS 18 · SPD 14 · MOV 4.

- **Healing Light** (active, no cooldown). Heal an ally within 3 for `floor(WIS / 2) + 2` (11 at base WIS). Diminishing returns apply.
- Full-health and self casts are legal and count toward diminishing returns.
- **Gentle Blessing** (passive). Healing Light grants a 6 HP shield. Refresh it on the same recipient or transfer it by healing someone else. No DEF/RES bonus.
- Open: other shield sources and rounding.
- Visuals: Sunleaf scroll with a raised-scroll cast. Keep her hair distinct from skin in shading.

## Time Weaver (Ash Scholar) — elemental mage

38 HP · STR 6 · DEF 8 · INT 17 · RES 13 · WIS 14 · SPD 17 · MOV 5.

- **Temporal Ignition** (active, reuse 2). Elemental attack, +5 damage. Hit and damage are rolled and stored when cast; resolves at the start of the next round after Poison, oldest first. Shields at resolution absorb it. Cancelled if the target dies first. No counter or follow-up. Not cleansable.
- **Arcane Transmutation** (active, no cooldown). Permanently swap the equipped scroll for a different random scroll of the same level, then attack immediately with it. The one combat-time equipment change in the game. Requires an available alternative.
- **Temporal Accumulation** (passive). Each distinct element used earns a permanent Time Stack: +1 magic damage per stack, not on the attack that earned it. Survives death.
- Open: elemental pool, stack cap, whether a miss "uses" an element.
- **Blocker:** no N64-style model, so Hollow Court has no Time Weaver. Ember (fire variant of Sunleaf) is fitted to the old rig.

## Nigel — berserker

52 HP · STR 20 · DEF 11 · INT 3 · RES 8 · WIS 4 · SPD 13 · MOV 4. Highest STR.

- **Provoking Roar** (active, reuse 3, finalized). Radius 2 around Nigel. Enemies that haven't activated this round must target Nigel with a legal attack Main Action if one exists, otherwise end activation without a Main Action. They may still move and use a Utility Action. The first active Roar wins; later Roars don't replace it. Ends at the application round's cleanup or if Nigel dies or becomes ineligible. An attack already started against Nigel completes.
- **Brutal Knockback** (active, reuse 2, finalized core). Range-1 Axe attack. Opening damage `max(1, floor((normal Axe damage + Fury) / 2))`. On a surviving hit, push the target 2 tiles straight away. A collision deals exactly 3 damage to the pushed unit and 3 to the unit struck (shields first, no other modifiers). Never allows a counter. A lethal opening stops the push.
- **Berserker's Fury** (passive). +1 physical damage per full 10% of max HP missing.
- Roar spends its action and cooldown even with zero new targets.
- Visuals: Sunder axe; overhead swing needs heavier recovery. Rig has no articulated fingers. Keep beard and pelt distinct.

## Gravebound Colossus — tank

64 HP · STR 15 · DEF 22 · INT 3 · RES 9 · WIS 5 · SPD 7 · MOV 3. Slowest, toughest.

- **Wailing Rampart** (active, reuse 3). Three contiguous ghostly wall tiles in a straight line; nearest tile within 1–4; not on occupied cells. Blocks enemy movement; allies pass. Lasts the casting round and the next. Ranged shots pass through. The match calls this Spectral Wall.
- **Impaling Sentinel** (active, reuse 2). Prepare for the rest of the round. When an enemy moves into Lance range, make a reaction attack: a hit stops its movement (it keeps its action); a miss lets it continue. No follow-up. One reaction per use (provisional).
- **Sanctuary of the Forgotten** (passive). Allies within 2 get +3 DEF against attacks from enemies adjacent to the Colossus. Not the Colossus itself, not RES. Ends when the Colossus dies.
- Open: reactions to teleports, projectile collision.
- Visuals: Spire lance and Chancel shield (shield is cosmetic). New thrust behind a raised shield; refine the return; check the long tip near other units. Mineral finish with a recessed luminous core.

## Beothuk Spirit Guardian — archer

40 HP · STR 16 · DEF 9 · INT 6 · RES 12 · WIS 13 · SPD 18 · MOV 5.

- **Spirit Frost** (active, reuse 3). 3-wide × 2-deep ice field directly adjacent in a cardinal direction. Allies move normally. Enemies on or entering it become Frostbitten (−2 MOV) without double-charging. Lasts the casting round and the next.
- **Frostbite Arrow** (active, no cooldown). Normal bow attack with a 40% chance to inflict Frostbite on a hit. Normal counters/follow-ups.
- **Winter Hunter** (passive). +3 physical damage against targets already Frostbitten (not the hit that applies it) or standing on terrain that modifies anything: ice, smoke, a Spectral Wall, a tree or slow ground, whoever placed it. Never more than +3.
- Apply the movement penalty once per move, including a move starting on ice. Keep it for the move after exit. Clear terrain Frostbite off ice.
- Visuals: Rime bow. The rigid string can't follow the draw hand — separate it and constrain its centre to the hand. No articulated fingers. Protect the facial and body markings in shading.
- **Cultural note:** the Beothuk were a real Indigenous people. The character's ice magic is invented fiction, not a claim about Beothuk beliefs or practices.

---

## Asset locations

| What | Where |
|---|---|
| Rules definitions | `Scripts/Core/Characters/Definitions/<Name>.cs` |
| Ability executors | `Scripts/Core/Abilities/<Character>/<Ability>/` |
| Hollow Court models + textures | `Assets/Characters/<Character>/Models/N64*.glb`, `*_Image_0.png` |
| Older textured models (all six) | `Assets/Characters/<Character>/Models/Legacy/*.glb` |
| Animation libraries | `Assets/Characters/<Character>/Animations/Mixamo/` (`Legacy/` for the older rigs), overrides in `Animations/Court/`, packed scenes in `Animations/Cinematic/` |
| Weapon props | `Assets/Weapons/` (runtime), `SourceAssets/CourtEquipment/` (Blender, Meshy sources) |
| Grip offsets | `Scripts/Gameplay/Levels/CourtGrips.cs` |
| Shading masks | `Assets/Characters/<Character>/Textures/` |
| Per-character shading profile | `Assets/Shaders/Court/CourtStyle.tres` → Characters |
