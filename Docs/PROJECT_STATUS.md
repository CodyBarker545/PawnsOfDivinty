# Project status

**As of:** 2026-12-14. Update this file whenever the state of the game changes.

## One-line summary

Hollow Court supports a complete 5v5 hotseat match with one active ability per pawn, signature clips, first-pass cast effects and a between-round gold shop with buyback. Audio, menus, AI and online play remain open.

## Goblin NPC art

The neutral Court Scavenger faces +Z, stands 1.20 units tall and spans 0.92 units across a 1.25-unit tile. Use `CharacterAnimationController.PlaybackPath("res://Assets/Characters/NPC/Goblin.glb")` to resolve the static model to `res://Assets/Animations/Cinematic/Goblin.scn`. The animated mesh uses 12,500 triangles, 16 bones and one 1024 × 1024 colour texture. The original Meshy source and editable rig are `Goblin.blend` and `GoblinRig.blend` under `SourceAssets/characters/goblin/`. These assets are local and Git-ignored.

Idle and Walk loop. Walk_Start and Walk_Stop handle transitions. Attack has a presentation-only Impact marker at frame 14 of 30 fps. Attack, HitReaction and Dodge return to locomotion. Death holds until reset. Verified playback with the C# controller and rendered `artifacts/goblin/Goblin.gif`.

Hollow Court now has five goblin units under `CharacterFixtures` (`goblin_*`, TeamId 0, DefinitionId `court_goblin`). The north trail uses cells (8, 3), (14, 4) and (21, 3), and the south pair uses (13, 17) and (16, 17). Earlier camera captures of the decorative pass are in `artifacts/goblin/`.

**Goblins are now neutral combat units** (GAME_DESIGN §2, CONFIRMED 14 December 2026). `ActivationManager` takes an optional `neutrals` roster. `Participants` (both teams plus neutrals) is what attacks, movement, cleanup and abilities use, while neutrals never activate. Provoking Roar ignores them. `MobaHotseatSession.Neutral.cs` owns goblin rules: they cannot be selected, they block their tile, counter only, and pay engage and kill gold with no VP. A goblin counter-kill credits nobody. A fallen goblin returns to its tile after `RespawnRounds` once the tile is free. The DEV numbers live in `Core/Neutral/NeutralCampSettings.cs`. The view gives neutral units an amber rim light and an amber ring. The hover card shows "NEUTRAL · Counters when attacked". Tests are in `MobaNeutralGoblinTests` and `ActivationManagerNeutralTests`. The old decorative `LaneGoblins` node and script are removed.

DEV goblin values can be edited in the inspector as `DevelopmentGoblins` (`BetaNeutralCampSettings`) on the battlefield. The Godot smoke test passes with 15 fixtures (10 champions and 5 goblins). Full suite on 14 December 2026 after the economy v1.0 rebalance: 3,635 passed, 0 failed (goblin gold tests compare against `Settings.StartingGold`). Limitation: goblin hit, death and respawn presentation has not been checked by eye in the running game.

Hovering any visible living unit now shows its health bar and a hover card beside the cursor (name, team, readiness, HP/shield, stats, statuses and cooldowns). The card reuses `MobaHudPresentation.Capture(session, id)`, is read-only and never blocks picking. The selected unit stays in the bottom deck.

## Git state — action needed

- Branch `main`. **Last commit 2026-11-16** (`7b48ce8`, "Remove local development tools from repository").
- Everything since — the Hollow Court world pass, N64-style character models, Court animation clips, character shading, equipment props, most environment folders and 16 docs — is **uncommitted** (about 64 modified, 56 deleted, 97 untracked paths).
- Other local branches: `codex/character-shading-20261212`, `checkpoint/character-shading-20261212`, `codex/hollow-before-equipment`, `backup-before-sync`, `backup-before-code-only`.
- `.gitignore` excludes `/Assets/**` (except small `.tres/.tscn/.gdshader`), `/SourceAssets/`, `/Tools/`, `/artifacts/` and all GLB/FBX/blend files. **The game cannot be rebuilt from GitHub alone.** Back up `D:\SoftwareEng\Game` separately.

## What works

| Area | State | Evidence |
|---|---|---|
| Character data | 6 characters, confirmed 8-stat blocks, 18 abilities defined | `Scripts/Core/Characters/Definitions/` |
| Combat core | Physical/magic damage, weapon triangle, accuracy/hit rolls, counters, follow-ups, shields, healing with diminishing returns, delayed attacks | `Scripts/Core/Combat/`, tests |
| Statuses | Poison batch, Burn, Frostbite, Paralysis, Silence, Disarm; coexisting statuses; cleanse | `Scripts/Core/Statuses/` |
| Round lifecycle | Poison → delayed damage → timed statuses → preparation → alternating activations → cleanup → scoring | `Scripts/Core/Turns/` |
| All 18 abilities (rules) | Implemented and unit-tested in the core | `Scripts/Core/Abilities/`, `Tests/.../Abilities/` |
| Battlefield | 30 × 20 three-route map: home and forward castles per side, central objective, north jungle, south flank | `MobaBetaLayout.cs`, scene |
| Hotseat match loop | Alternating activations, movement with real MOV/path cost, basic attacks with forecast, defeat, castle capture/contest, castle transfer, central control, DEV VP scoring to 15, victory/draw, reset | `Scripts/Gameplay/Levels/MobaHotseatSession*.cs` |
| Activation timer | Configurable (default 30 s, DEV), pause/resume. At zero the unit carries out what is lined up: keeps a walked move, makes the previewed attack, ability or teleport, or walks to the hovered tile | `TacticalActivationTimer.cs` |
| Free-testing mode | Untimed sandbox for either team (scene root toggle) | `MobaBetaBattlefield.FreeTesting.cs` |
| In-game abilities | Smoke Bomb with teleport, Healing Light with a transferable shield, Spectral Wall, Spirit Frost and Provoking Roar. Ability goes straight to targeting: legal tiles or allies light up, the footprint follows the mouse, a click locks it and Confirm or Enter casts. Backspace steps back one stage and nothing is spent before confirming. Walls, ice and smoke carry an outline in their owner's colour until they expire | `MobaHotseatSession.Abilities.cs`, `MobaHotseatSession.Fields.cs`, `MobaBetaBattlefield.Assassin.cs`, `MatchAbilityFlowTests.cs`, `artifacts/ability-flow/` |
| Invisible Assassin | Drawn translucent for both players. Enemies still cannot target it, and its health stays hidden | `StaticTacticalCharacter.cs` |
| Tree dodge | Any unit on one of 20 tree tiles (10 per side) is 20 points harder to hit (DEV amount). Shown on hover, in the unit's status and in the forecast | `MobaHotseatSession.Attacks.cs`, scene node `Routes/tree_cover` |
| HUD | Tactical HUD, unit panel, history, health bars, tactical grid (G) | `MobaTacticalHud*.cs`, `MobaCombatHud.cs` |
| Battle forecast | Attacker is always on the left. Each side shows role, team and name in the team colour, and each strike says who hits whom ("RED counters BLUE") with an arrow toward the unit being hit. Shows "cannot counter" when there is no counter | `MobaTacticalHud.OathSeal.cs`, `MobaForecastLine`, `artifacts/battle-forecast/` |
| Range zones | Selecting a unit fills reachable tiles blue and basic-attack range red; Attack mode shows red from the current or staged tile | `MobaBetaBattlefield.RangeZones.cs`, `MobaHotseatSession.AttackableCells`, `artifacts/range-zones/` |
| Move and undo | Clicking a blue tile walks the unit there. Blue tiles take the click even where another unit's model covers them. The move is committed by Attack, Ability, End or Castle Transfer; until then Backspace undoes it, and a timeout keeps it. Attack and Ability are greyed out when unusable | `MobaBetaBattlefield.Planning.cs` |
| Forts and Teleport | Any tile between a fort's pillars captures it; Teleport joins the unit menu there (not in a turn the unit moved) and warps to a free inner tile of another owned castle | `MobaHotseatSession.Transfers.cs`, `MobaBetaBattlefield.Objectives.cs`, `HollowCourtTeleportTests.cs`, `artifacts/teleport/` |
| Open board | Only the 16 visible pillars block movement; the board is flat. Trees are passable and turn translucent around units | `Scenes/Battlefields/HollowCourt/`, `MobaBetaBattlefield.Trees.cs`, `HollowCourtOpenBoardTests.cs` |
| Characters on the board | 5 designs × 2 teams, textured, rigged, 5 base clips each, weapon props attached | `Assets/Characters/Generated/N64*.glb` |
| Character gallery | Each pawn has a Play button for its match ability. The gallery shares clip playback, bursts, shields and terrain visuals with Hollow Court. | `Scenes/Tests/CharacterGallery.tscn`, `Scripts/Gameplay/Levels/AbilityVisuals.cs`, `artifacts/ability_gallery.log`, `artifacts/ability_gallery.png` |
| Environment | Hollow Court art pass: lighting profiles, procedural surrounding valley, Terrain3D lanes, crystal, wards | `Docs/ART_DIRECTION.md` |
| Tests | **3,635 passed, 0 failed** (14 December 2026). Build and `--beta-smoke-test` passed with 15 fixtures. The smoke test casts all five abilities and runs a shop round (coin pile, weapon purchase, handoff, buyback). | `artifacts/economy/tests.log`, `artifacts/economy/smoke.log` |
| Economy and shop | Gold for starting fights, kills, a home-castle base income (lost while an enemy stands inside) and held forts (centre pays double). After each round both teams shop in turn: weapon tiers (+Power, drop as a coin pile on death), permanent stat items (max 3 copies, +50% per copy, one per unit per round; no Movement item), buyback at full HP on the start tile. The shop screen waits until attacks, deaths, movement and combat playback finish (8 s safety cap). Allies recover 100% of a pile, enemies 50%; piles expire after the next round. **DEV economy balance v1.0** (GAME_DESIGN §9): start 50, home 35, engage 10, kill 20, fort 15, centre 30; weapons 60/150/280 for +2/+4/+6; stats 60–100; buyback 40 + 10 × round. Edit in the grouped `DevelopmentEconomy` inspector (`BetaEconomySettings` → `EconomyBalanceValues` → `EconomySettings`; no number is written twice). Every gold change is ledgered with its source. Optional diagnostics (off by default, or `-- --economy-diagnostics`) write a per-round CSV and match summary to `artifacts/economy/`. Deterministic projections for 5/8/10/12 rounds and scenarios A–D plus nine strategy cases: `artifacts/economy/simulation-report.md` (regenerate with `POD_WRITE_ECONOMY_REPORT=1`) | `Scripts/Core/Economy/`, `MobaHotseatSession.Economy.cs`, `MobaBetaBattlefield.Economy.cs`, `MatchEconomyTests.cs`, `EconomyBalanceValuesTests.cs`, `EconomyReportTests.cs`, `EconomySimulationTests.cs`, `MobaEconomySessionTests.cs`, `artifacts/economy/` |
| Battle and shop test scene | `Scenes/Tests/BattleShopTest.tscn`: Hollow Court with only Blue's Hooded Assassin at (13, 13) and Red's Nigel at (16, 13). Untimed, 300 starting gold (its only economy override; everything else is v1.0), shop on. After both attack, the shop opens. Built on the main scene with the battlefield's `TestRoster` setting, so map changes carry over | `BattleShopTestSceneTests.cs`, `artifacts/economy/battle-shop-scene.log` |
| Performance | ~5 ms/frame on High (GTX 1660 Ti, 1080p, stationary overview) | Hollow Court world pass |

## What is missing or partial

| Gap | Notes |
|---|---|
| Ability scope | Additional actives and Time Weaver are deferred. Overlapping walls and ice remain unsupported. |
| Time Weaver on the board | No N64 model, so Hollow Court fields 5 designs mirrored. The older `MobaBeta` scene still has Time Weaver. |
| Economy | Built with DEV balance v1.0 and placeholder weapon names; needs playtest balancing. Projections show an average team (80 g/round) has 610 spendable gold over 8 rounds (target 650–700), Vigor Charm and Sage's Bead cost the same as a Tier 1 weapon (designer to confirm), and Winning/Dominating income usually ends the match at 15 VP by round 3–4, before Tier 2–3 matter. No shared inventory, consumables, armour or resale. The shop has not been played by hand yet; only the smoke test drives it. |
| Unresolved rules | Accuracy formula/caps, modifier order, rounding, weapon Power for Axe/Lance/Bow, tiebreaker, first player, line of sight, elevation, fog of war. See `GAME_DESIGN.md` §11. |
| VFX | First pass uses cast pulses, motes, a shield bubble, smoke tiles, spectral spikes and ice glyphs. Combat projectile and hit polish remain open. |
| Audio | None. `SourceAssets/Music/` is empty. |
| Animations | All five signature clips play on committed casts. Block and distance adaptation remain open. |
| Front end | No main menu, match setup, roster draft, pause menu, settings, tutorial or results screen. |
| AI / online | None. |
| Hidden information | Hotseat: both players see one screen, so invisibility is not secret; the Assassin is drawn translucent instead. |
| Packaging | No export preset or release build tested. |

## Known issues and housekeeping

- Intermittent Godot error `Handle is not initialized` while `CharacterAnimationController` loads a portrait. When it hits the test suite's scene export, about 300 scene tests fail together; rerun. Seen once in three full runs.
- `README.md` and `Docs/archive/GAME.md` still describe the old 16 × 16 "Oathstone Crossing" prototype; `Scenes/Battlefield.tscn` and `Scenes/StartingLevel.tscn` are deleted. `Scripts/Gameplay/Battlefield/Battlefield.cs`, `TacticalMap.cs` and `Scripts/Gameplay/Units/TacticalUnit.cs` belong to that legacy slice.
- README references `tools/assets/Sync-GodotAssets.ps1`; the `Tools/` folder has no such script.
- A stray copy exists at `Scenes/Scenes/Battlefields/CliffsideArena/CliffsideArenaHollowCourt.tscn` (older, 519 KB). Confirm and delete.
- `Scenes/Battlefields/prototype/` contains a nested `project.godot`, which produces an import warning.
- The Visual Studio **PawnsOfDivinity Checks** profile passes `--smoke-test`, which no longer exists; use `--beta-smoke-test`.
- `.vscode/` launch/task files referenced by the README are missing.
- Build shows 87 warnings (mostly Terrain3D addon C#). 0 errors.
- Asset folders with spaces or odd names (`Assets/FBX (Unity)`, `Assets/gptanimation`) should be reviewed and either documented or removed.
- `.hud-transfer/` holds HUD mock-ups (battle forecast, command bar, inventory, unit panel) and download scripts; purpose not documented.
