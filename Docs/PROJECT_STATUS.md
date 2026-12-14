# Project status

**As of:** 2026-12-14. Update this file whenever the state of the game changes.

## One-line summary

Hollow Court supports a complete 5v5 hotseat match with one active ability per pawn, signature clips and first-pass cast effects. Economy, audio, menus, AI and online play remain open.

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
| Tests | **3,423 passed, 0 failed** (14 December 2026). Build and `--beta-smoke-test` passed. The smoke test casts all five abilities with and without a staged move. | `artifacts/ability-flow/tests.log`, `artifacts/ability-flow/smoke.log` |
| Performance | ~5 ms/frame on High (GTX 1660 Ti, 1080p, stationary overview) | Hollow Court world pass |

## What is missing or partial

| Gap | Notes |
|---|---|
| Ability scope | Additional actives and Time Weaver are deferred. Overlapping walls and ice remain unsupported. |
| Time Weaver on the board | No N64 model, so Hollow Court fields 5 designs mirrored. The older `MobaBeta` scene still has Time Weaver. |
| Economy | No shop, gold, shared inventory UI, loot drops, salvage or buyback. Domain pieces partly exist (scroll replacement); no UI. |
| Redeployment | Defeated units leave the board after their death animation and stay out until Reset. Buyback is not built. |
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
