# Project handoff

Start here if you are picking up Pawns of Divinity — a new session, a new agent, or the author after a break. Ten minutes with this page should be enough to make a safe first change.

## Start here for visual work

Read [Hand-painted Haunted Storybook](ART_DIRECTION.md) and open its linked paintings and character sheets before making visual decisions. Hollow Court below describes the playable prototype. The new island and visual test scene are concepts.

## The game in one paragraph

Two players are gods moving five mortal champions each around a 30 × 20 grid battlefield, the Hollow Court: an old observatory courtyard with a home castle and a capturable forward castle per side, a jungle route to the north, a flank to the south and a fallen violet crystal in the centre. Units alternate activations — move, then optionally attack or use an ability. Holding forward castles and the centre, and defeating enemies, earns victory points at the end of each round; first to 15 wins. Six characters exist: Hooded Assassin, Gentle Guardian, Time Weaver, Nigel, Gravebound Colossus and Beothuk Spirit Guardian.

## Where it stands (December 2026)

- **Playable:** Hotseat 5v5 with one active ability per Hollow Court character, signature clips and first-pass VFX, neutral lane goblins, and a between-round gold shop (weapon tiers, permanent stat items, buyback, coin-pile loot) on DEV economy balance v1.0 (GAME_DESIGN §9).
- **Deferred:** Secondary actives remain in the core. Time Weaver is excluded from this pass.
- **Not built:** shared team inventory and consumables, VFX for combat, audio, menus, Time Weaver model for Hollow Court, AI, online.
- **Tests:** 3,635 passing (14 December 2026). **Git:** a large uncommitted working tree (economy, goblins, HUD) sits on `main`; commit when the user asks.

Details: `PROJECT_STATUS.md`.

## First hour

1. Read `AGENTS.md` (rules for working here).
2. Back up the folder and commit the current work (`ROADMAP.md` → M0).
3. Build and test:
   ```powershell
   dotnet build PawnsOfDivinity.sln
   dotnet test Tests/PawnsOfDivinity.Tests/PawnsOfDivinity.Tests.csproj -m:1
   ```
4. Run the game (`& $godot --path .`) and play two rounds: select a Blue unit, click a highlighted tile, Attack → pick a target → Confirm. Try each unit's Ability button: pick a highlighted target, press Enter, or step back with Backspace. Toggle the grid with G.
5. Run `& $godot --path . -- --beta-smoke-test` and confirm it passes.

## Mental model of the code

- `Scripts/Core/` — pure rules. If it's about numbers or legality, it lives here.
- `Scripts/Gameplay/Levels/MobaHotseatSession*.cs` — the match. Turns clicks into validated commands.
- `Scripts/Gameplay/Levels/MobaBetaBattlefield*.cs` — the Godot root node: input, camera, HUD, highlights.
- `Scripts/World/*.gd` — art tools (lighting, procedural valley, effects, review captures).
- The scene's tagged elements are the map. Meshes are decoration.

More in `ARCHITECTURE.md`.

## The next task

Playtest all five match abilities on both teams. See `GAME_DESIGN.md` §10 and `ROADMAP.md`.

Open decisions include weapon Power for Axe, Lance and Bow.

## Gotchas

- **Large assets are not in Git.** `Assets/` (binaries), `SourceAssets/`, `Tools/` and `artifacts/` exist only on this PC.
- `README.md` describes the old 16 × 16 prototype. Trust `Docs/` instead until it is rewritten.
- The Visual Studio **Checks** profile uses an obsolete flag (`--smoke-test`); use `--beta-smoke-test`.
- Hollow Court has no Time Weaver (no matching model); the older `Scenes/Battlefields/MobaBeta/MobaBetaBattlefield.tscn` does.
- DEV values (weapon Power for Axe/Lance/Bow, accuracy 90, VP values, 30 s timer, unarmed fallback, open targeting) are stand-ins. Don't treat them as balance.
- Invisibility is shown/hidden on one shared screen, so in hotseat it is not truly secret.
- Some environment builder scripts in `Tools/` regenerate assets and will overwrite later hand edits. Read the archived stage report before rerunning one.
- The procedural valley bake (`HollowCourtLandscape.scn`) is large and generated; back it up before regenerating.
- Docs in `Docs/archive/` are history. Their relative links may be broken after the move; their facts may be outdated.

## Who decides what

| Decision | Owner |
|---|---|
| Game rules, numbers, roster, scope | Designer (Cody Barker) |
| Code structure, tests, tooling | Implementer, within `AGENTS.md` |
| Art direction | Designer; follow `ART_DIRECTION.md` |
| Paid generation (Meshy etc.), new third-party assets | Ask first |

## Document index

`AGENTS.md` · `PROJECT_STATUS.md` · `ARCHITECTURE.md` · `GAME_DESIGN.md` · `CHARACTER_ROSTER.md` · `ART_DIRECTION.md` · `ANIMATION_PIPELINE.md` · `VFX_PIPELINE.md` · `DEVELOPMENT_TOOLS.md` · `ROADMAP.md` · `archive/README.md`
