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
| Plan to finish | `Docs/ROADMAP.md` |
| History (stage reports, old roadmaps, full v0.2 spec) | `Docs/archive/` — read-only, historical |

## Non-negotiable rules

1. **C# core is authoritative.** Damage, hit rolls, HP, shields, statuses, movement legality, activation budgets, cooldowns, scoring and victory live in `Scripts/Core` and the session classes. Animations, VFX, shaders and HUD only *present* results. Never let a tween, animation event or frame callback decide a gameplay outcome.
2. **Never invent unresolved rules.** `Docs/GAME_DESIGN.md` marks rules CONFIRMED, DEV (development stand-in) or UNRESOLVED. If a task needs an unresolved rule, stop and ask the designer. Implement DEV values only as explicit, inspector-configurable, clearly labelled settings.
3. **Grid data is gameplay; meshes are decoration.** Never infer walkability, line of sight or cover from art. Art passes must not change cell flags, collision, capture zones or deployment cells.
4. **Determinism.** All randomness goes through injectable providers (`IRandomRollProvider`, `IRandomIndexProvider`). Tests use scripted RNG.
5. **Every rules change ships with xUnit tests.** Keep the full suite green (last recorded: 3,368 passed, 0 failed).
6. **Preserve assets.** Do not overwrite hand-authored Blender files, source GLBs or `.uid` files. Large assets are git-ignored and exist only on this machine.
7. **Small, bounded changes.** One stage per task. Report changed files, test results and limitations. Do not commit or push unless the user asks.

## Before you finish any task

```powershell
dotnet build PawnsOfDivinity.sln
dotnet test Tests/PawnsOfDivinity.Tests/PawnsOfDivinity.Tests.csproj -m:1
& $godot --path . -- --beta-smoke-test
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
