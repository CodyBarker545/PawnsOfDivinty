# AGENTS.md — Pawns of Divinity

Instructions for any AI agent (Claude, Codex, etc.) or new contributor working in this repository. Read this file first, then `Docs/PROJECT_HANDOFF.md`.

## What this is

A competitive dark-fantasy tactical game: two players act as gods commanding mortal champions on a square grid. Godot 4.7.2 .NET, C# (.NET 8), xUnit. Author: Cody Barker. Repository root `D:\SoftwareEng\Game` **is** the Godot project.

- Entry scene: `Scenes/CliffsideArenaHollowCourt.tscn` (set in `project.godot`).
- Renderer: GL Compatibility. Autoload: `RetroWorld`.
- Solution: `PawnsOfDivinity.sln` → `PawnsOfDivinity.csproj` (game) + `Tests/PawnsOfDivinity.Tests` (xUnit).

## Documentation map

| Need | Read |
|---|---|
| Where things stand and what to do next | `Docs/PROJECT_HANDOFF.md`, `Docs/PROJECT_STATUS.md` |
| Rules of the game | `Docs/GAME_DESIGN.md` |
| Code structure and authority boundaries | `Docs/ARCHITECTURE.md` |
| The six characters | `Docs/CHARACTER_ROSTER.md` |
| Look and feel | `Docs/ART_DIRECTION.md` |
| Rigs, clips, animation controller | `Docs/ANIMATION_PIPELINE.md` |
| Effects | `Docs/VFX_PIPELINE.md` |
| Build, test, verify, tool scripts | `Docs/DEVELOPMENT_TOOLS.md` |
| Asset layout, registry, validator, mover, quarantine | `Pipeline/README.md` and **Asset rules** below |
| Plan to finish | `Docs/ROADMAP.md` |
| History (stage reports, old roadmaps, full v0.2 spec) | `Docs/archive/` — read-only, historical |

## Non-negotiable rules

1. **C# core is authoritative.** Damage, hit rolls, HP, shields, statuses, movement legality, activation budgets, cooldowns, scoring and victory live in `Scripts/Core` and the session classes. Animations, VFX, shaders and HUD only *present* results. Never let a tween, animation event or frame callback decide a gameplay outcome.
2. **Never invent unresolved rules.** `Docs/GAME_DESIGN.md` marks rules CONFIRMED, DEV (development stand-in) or UNRESOLVED. If a task needs an unresolved rule, stop and ask the designer. Implement DEV values only as explicit, inspector-configurable, clearly labelled settings.
3. **Grid data is gameplay; meshes are decoration.** Never infer walkability, line of sight or cover from art. Art passes must not change cell flags, collision, capture zones or deployment cells.
4. **Determinism.** All randomness goes through injectable providers (`IRandomRollProvider`, `IRandomIndexProvider`). Tests use scripted RNG.
5. **Every rules change ships with xUnit tests.** Keep the full suite green (last recorded: 3,635 passed, 0 failed).
6. **Preserve assets.** Do not overwrite hand-authored Blender files, source GLBs or `.uid` files. Large assets are git-ignored and exist only on this machine. Follow the **Asset rules** below.
7. **Small, bounded changes.** One stage per task. Report changed files, test results and limitations. Do not commit or push unless the user asks.

## Asset rules

Mandatory for every agent and contributor.

1. **Original editable assets belong in `SourceAssets/`** (Blender, Substance, layered paint files, raw downloads, Meshy candidates, concept art). It has a `.gdignore`: Godot never imports it.
2. **Game-ready artistic assets belong in `Assets/`** (`.glb`, `.tscn`, `.tres`, `.res`, textures, shaders, audio the game loads).
3. **The running game must not depend on `SourceAssets/`.** No `res://SourceAssets/` path in scenes, resources, scripts or code. The validator treats one as an error. A missing source file never blocks the build if its runtime asset is valid; record it in `Pipeline/asset_sources.json` instead of fabricating a source.
4. **Character-specific assets belong in their character directory:** `Assets/Characters/<Character>/` with `Models/` (`Models/Legacy/` for the old Mixamo rigs), `Animations/` and `Textures/`. Resolve paths through `Scripts/Gameplay/Levels/CharacterAssetPaths.cs` (C#) or `Pipeline/asset_paths.py` (tools), not hand-built strings.
5. **Level-specific assets belong in their level directory:** `Assets/Levels/<Level>/` (for example `Assets/Levels/CliffsideArenaHollowCourt/{Court,Zones,Pieces,Terrain3D,Landscape}`).
6. **Shared assets must not be unnecessarily duplicated.** Art used by more than one character or level goes in `Assets/Characters/Shared/`, `Assets/Weapons/`, `Assets/Environment/{Architecture,Props,Rocks,Surfaces,Vegetation}/`, `Assets/Shaders/` or `Assets/UI/`. Reference it; do not copy it.
7. **Source assets must be preserved when exporting runtime versions.** Exporters write only into `Assets/` or `artifacts/` and never over an existing runtime file without `--allow-overwrite`. Use `guard_output()` (`Pipeline/asset_paths.py`) or `Pipeline/output_guard.gd` in new tools.
8. **Existing asset UIDs and dependencies must be protected.** Move a file together with its `.import` and `.uid`; never delete or regenerate a `.uid`. Some compressed `.scn`/`.res` files name dependencies by path only (listed under `binary_path_dependencies` in `Pipeline/asset_policy.json`): after moving their dependencies, re-save them as described in `Pipeline/README.md`.
9. **Asset relocations require dependency validation.** Move assets only with `python Pipeline/move_assets.py PLAN.json` (it rewrites references, keeps originals and writes a revertible manifest), with the Godot editor closed. Afterwards run `godot --headless --path . --import`, `python Pipeline/validate_assets.py` (0 errors), the build, the tests, the smoke test and `Pipeline/capture_regression.ps1` + `compare_captures.py`.
10. **Unused asset removal requires evidence and approval.** List candidates with `python Pipeline/find_unused.py`, show the evidence, and move only what the user approved with `python Pipeline/quarantine.py` to `D:\Quarantine\PawnsOfDivinity\<date>\` (restorable via its `RESTORE.json`). Never delete permanently without explicit approval after playtesting. Protected (`future_development`, `keep` in `asset_policy.json`) assets are never candidates.
11. **Every asset modification must preserve existing game functionality.** Art changes must not change gameplay rules, statistics, abilities, scoring, grid data or battlefield geometry (rule 3). Stop and repair any regression before continuing.

After adding, moving or retiring assets, rebuild the registry: `python Pipeline/build_registry.py`.

## Before you finish any task

```powershell
dotnet build PawnsOfDivinity.sln
dotnet test Tests/PawnsOfDivinity.Tests/PawnsOfDivinity.Tests.csproj -m:1
& $godot --path . -- --beta-smoke-test
python Pipeline/validate_assets.py   # when assets, scenes or resources changed: 0 errors
```

Then update `Docs/PROJECT_STATUS.md` (and `Docs/ROADMAP.md` checkboxes) if the state of the game changed. Do not create new stage-report files in `Docs/`; put evidence logs and captures under `artifacts/` and summarise in `PROJECT_STATUS.md`.

## Conventions

- Namespace root: `PawnsOfDivinity`. Pure rules under `PawnsOfDivinity.Core.*`.
- Character IDs: `hooded_assassin`, `gentle_guardian`, `time_weaver`, `nigel`, `gravebound_colossus`, `beothuk_spirit_guardian`.
- Grid: zero-based, X columns, Y rows, north at Y=0, 1.25 world units per cell, Manhattan distance, orthogonal steps.
- Large partial classes are split by feature: `MobaBetaBattlefield.<Feature>.cs`, `MobaHotseatSession.<Feature>.cs`.
- Windows paths in docs; PowerShell for commands. `$godot` = path to the Godot 4.7.2 Mono console executable.

## Cultural note

The Beothuk were a real Indigenous people of Newfoundland. The Beothuk Spirit Guardian's ice magic and abilities are invented fiction and must not be presented as claims about Beothuk beliefs or practices. Treat the character's design with respect.
