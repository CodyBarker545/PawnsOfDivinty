# Roadmap to a finished game

This replaces the earlier development roadmaps. Tick boxes only after the work is verified in game and the test suite is green.

## What "finished" means (v1.0)

A player can launch the game, pick a local hotseat match, draft five of six characters per side, play a full match on the Hollow Court using every ability, shop between rounds, buy back fallen units, win at 15 VP, see a results screen, and start again — with readable effects, sound and no placeholder labels. Online play and AI are **not** required for v1.0 (see "After 1.0").

## Milestones

```
M0 Housekeeping ──► M1 Abilities in game ──► M3 Feedback (VFX/SFX) ──► M6 Playtest & balance ──► M8 Release
        │                    ▲                        ▲                       ▲
        └─► M2 Designer decisions ──► M4 Economy ─────┴──► M5 Front end ──────┘
                                         M7 Art & animation polish (parallel from M1)
```

### M0 — Housekeeping (do first, ~1 session)

- [ ] Commit the Hollow Court work (64 modified, 56 deleted, 97 untracked paths since 16 Nov) on a branch, then merge to `main`.
- [ ] Make a full external backup of `D:\SoftwareEng\Game` (assets, Tools and SourceAssets are not in Git).
- [ ] Fix the **PawnsOfDivinity Checks** launch profile: `--smoke-test` → `--beta-smoke-test`.
- [ ] Rewrite `README.md` for the current game (30 × 20 Hollow Court, 5v5) and point it at `AGENTS.md` and `Docs/`.
- [ ] Delete the stray `Scenes/Scenes/…/CliffsideArenaHollowCourt.tscn` and the nested `Scenes/Battlefields/prototype/` project.
- [ ] Remove the legacy 16 × 16 code (`Battlefield.cs`, `TacticalMap.cs`, `TacticalUnit.cs`) after moving the DEV loadout table out of `BattlefieldSession.cs`.
- [ ] Decide whether `MobaBeta` and `CliffsideArena` scenes stay as test fixtures or are archived.
- [ ] Prune old branches (`backup-*`, `checkpoint/*`, `codex/*`) once merged.

### M1 — Every ability playable in a match

The current Hollow Court roster has one active ability per character. Other active abilities remain outside match selection.

- [x] Hooded Assassin — Smoke Bomb with teleport and Smoke Veil
- [x] Gentle Guardian — Healing Light with a passive 6 HP shield
- [x] Gravebound Colossus — Spectral Wall (Wailing Rampart)
- [x] Beothuk Spirit Guardian — Spirit Frost
- [x] Nigel — Provoking Roar and taunt restrictions
- [x] One targeting flow for all five: highlights, footprint under the mouse, Enter or Confirm, Backspace by stage
- [x] Translucent invisible Assassin; tree tiles raise dodge (DEV amount)
- [ ] Time Weaver — deferred by designer
- [ ] Time Weaver Hollow Court model (N64 style), masks, grips, Ember scroll on the new rig; add to Hollow Court roster so the 6-character pool is real.
- [ ] Roster draft/selection: each side picks 5 of 6 (currently fixed fixtures).
- [ ] Status icons on units and in the unit panel (all statuses, cooldown readiness).

### M2 — Designer decisions (parallel with M1)

Work through `GAME_DESIGN.md` §11 in this order; record each answer in `GAME_DESIGN.md` as CONFIRMED and update the tests.

- [ ] #3 Weapon Power for Axe, Lance, Bow (currently DEV 4/3/4) and the scroll catalogue
- [x] #5 Spirit Frost reduces the movement budget once per move
- [ ] #4 Spell tags (Silence)
- [x] #13 Empty Roar spends the action and cooldown
- [ ] #12 Knockback edges (deferred)
- [ ] #8 Initiative each round
- [ ] #7 Final VP values, tiebreak (centre rule decided 14 December 2026: no retention)
- [ ] #10 Economy numbers (DEV economy balance v1.0 in place 14 December 2026 with deterministic projections; final numbers after playtesting)
- [ ] #1, #2 Accuracy and damage order/rounding
- [ ] #9 Line of sight / fog / elevation — decide whether v1.0 has them at all (recommended: open targeting for v1.0, fog later)
- [ ] #11 Defeat credit for non-attack deaths
- [ ] #14 Neutral camps — in or out for v1.0 (recommended: out; remove reserved cells from UI)
- [ ] #6 Paralysis amount (only matters if a Paralysis source is added)

### M3 — Feedback: effects and sound

- [ ] `EffectDirector` + `EffectLibrary` (see `VFX_PIPELINE.md`), subscribed to animation cues
- [ ] Priority A effects for every ability wired in M1
- [ ] Audio bus layout; SFX for select, move, hit, miss, heal, shield, status, capture, defeat, UI clicks
- [ ] Music: menu theme, match loop, victory sting (`SourceAssets/Music/` is empty)
- [x] Five Hollow Court signature ability clips and Dodge for misses
- [x] All five signature ability clips play in Hollow Court and the animation gallery with shared cast effects
- [ ] Block reaction

### M4 — Economy, death and redeployment

Rules are confirmed in `GAME_DESIGN.md` §9; numbers need M2 #10.

- [x] Team treasury (core + tests)
- [ ] Shared inventory, assign/unassign gear
- [x] Shop phase at round end: weapon tiers, permanent stat items, buy back; UI
- [ ] Consumables: Basic/Greater Cleanse as Utility Actions
- [x] Loot piles on death, collection by ending movement, 100%/50% recovery, expiry
- [x] Buyback placement in Preparation (original tile → zone → anywhere, injectable RNG)
- [x] Income: starting fights, kills, home base income, held forts, centre ×2
- [x] DEV economy balance v1.0: grouped inspector values, sourced gold ledger, optional per-round diagnostics, deterministic balance projections

### M5 — Front end and match flow

- [ ] Main menu (Play, Settings, Credits, Quit)
- [ ] Match setup: team names/colours, timer on/off and length, draft
- [ ] Prototype the [Hall of the Draw character selection scene](ART_DIRECTION.md#character-selection--hall-of-the-draw) with waiting souls, focus previews and divine threads that lift confirmed picks to the team ledges.
- [ ] Pass-the-device screen between hotseat turns (hides the board so invisibility means something)
- [ ] Pause menu (resume, settings, concede, quit)
- [ ] Settings: quality profile, resolution/fullscreen, volume, key rebinding (grid key already rebindable)
- [ ] Results screen with match summary; rematch
- [ ] Replace every DEV label and the DEV reset button with production UI
- [ ] Tutorial or rules reference screen (abilities, statuses, scoring)

### M6 — Playtest and balance

- [ ] Run the matchup runner (`Tests/.../Scenarios/Matchups`) after M1/M4; refresh `RepresentativeSuite.md`
- [ ] Match log export (seed, commands, results) for every played game
- [ ] At least 10 full human playtests; record first-player win rate, average rounds, VP sources, character pick rates
- [ ] Tune DEV values into confirmed values; remove DEV flags
- [ ] Performance pass on effects-heavy turns; test on a second GPU

### M7 — Art and animation polish (parallel)

- [x] Prepare the static goblin NPC model and check its scale and neutral shading in Hollow Court.
- [x] Rig the goblin and verify Idle, Attack, HitReaction, Dodge, Death and walk transitions with the animation controller.
- [x] Place three animated goblins on the northern trail and a closer pair on the southern flank in Hollow Court.
- [x] Make the lane goblins neutral combat units: block, counter only, gold without VP, respawn (DEV stats).
- [ ] Playtest goblin balance and check goblin hit, death and respawn presentation in the running game.

- [ ] Fix death grounding and prop clipping on all rigs
- [ ] Bow string constraint; finger closure where rigs allow
- [ ] Alternating off-hand Assassin strike; heavier Nigel recovery; Colossus thrust return
- [ ] Build the separate [Godot visual test scene](ART_DIRECTION.md#planned-godot-visual-test-scene) so Cody can compare effects, adjust sliders and save presets before choosing the battlefield look.
- [x] Animated unit panel portraits for five Hollow Court characters
- [ ] Draft portraits outside the world lighting pass
- [x] Victory poses for the five Hollow Court characters

### M8 — Release

- [ ] Windows export preset; test the exported build on a clean machine
- [ ] Bundle Terrain3D native binaries; confirm texture path casing
- [ ] Licences and credits for Quaternius, Mixamo, Meshy outputs, Terrain3D, fonts, audio
- [ ] Version number, icon, splash
- [ ] Crash/log location documented
- [ ] Cultural review of the Beothuk Spirit Guardian presentation
- [ ] Decide distribution (itch.io / Steam / private)

## After 1.0

- AI opponent (start with a legal-move policy from the scenario runner; see archived Development Studio roadmap for the simulation plan)
- Online multiplayer (requires hidden-information handling and a command/replay format — the request-ID command design already helps)
- Fog of war and line of sight, elevation combat
- Neutral camps, additional maps (Gold Mine assets exist in `Scenes/Assets/Levels/GoldMine`)
- Browser-based Development Studio (map editor, batch simulation) from the archived studio roadmap
- Sleep status, flying units, more characters

## How to work through this

One bounded task per session. Start by reading `AGENTS.md` and `PROJECT_HANDOFF.md`, state the task's acceptance check, build and test before and after, update `PROJECT_STATUS.md`, and tick the box here.
