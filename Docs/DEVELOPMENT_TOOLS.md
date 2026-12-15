# Development tools

Setup, build, test, verification flags and pipeline scripts. Commands run in PowerShell from `D:\SoftwareEng\Game`.

## Requirements

| Tool | Version / path | Used for |
|---|---|---|
| Godot .NET (Mono) | 4.7.2 — `D:\Downloads\Godot_v4.7.2-stable_mono_win64\…` | Editor, game, scene checks |
| .NET SDK | 8 (pinned by `global.json`) | Build, xUnit |
| Godot.NET.Sdk | 4.7.2 (local packages in `.nuget-local/`, see `NuGet.Config`) | C# project |
| Blender | 5.2 LTS (`D:/Blender/blender.exe`) | Models, rigs, animation bake, masks |
| Python 3 | with NumPy, SciPy, Pillow | Mask and texture tools |
| Terrain3D | 1.1.0 addon in `addons/terrain_3d` | Painted lanes |
| Optional | Blender MCP, Meshy API | AI-assisted asset work (paid generation needs approval) |

Set once per shell:

```powershell
$godot   = 'D:\Downloads\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe'
$blender = 'D:\Blender\blender.exe'
$env:GODOT_BIN = $godot
```

## Editors

- **Godot**: import `project.godot`. Godot is the level editor. Remove stale `godot/` or `oath-breaker/` entries from the Project Manager if present.
- **Visual Studio**: open `PawnsOfDivinity.sln`, choose the **PawnsOfDivinity Game** profile (`Properties/launchSettings.json`), F5. Ctrl+Shift+B builds.
- **VS Code**: open the folder, install the Microsoft C# extension. `.vscode/` launch and task files are allowed by `.gitignore` but **are not present** — recreate them if you want F5 there.

> The **PawnsOfDivinity Checks** launch profile passes `--smoke-test`, which no longer exists. Change it to `--beta-smoke-test`.

## Build and test

```powershell
dotnet build PawnsOfDivinity.sln
dotnet test Tests/PawnsOfDivinity.Tests/PawnsOfDivinity.Tests.csproj -m:1
dotnet test Tests/PawnsOfDivinity.Tests/PawnsOfDivinity.Tests.csproj --filter "FullyQualifiedName~Abilities"
```

Expected: 0 errors (≈87 warnings, mostly Terrain3D), **3,423 tests passing**. Results can be saved with `--logger "trx;LogFileName=<name>.trx"` (lands in `Tests/.../TestResults/`).

## Playing

```powershell
& $godot --path .                                  # main scene
& $godot --path . -- --world-quality=low           # low | medium | high (default high)
```

| Input | Action |
|---|---|
| Left click | Select unit / walk to a blue tile / choose target / click a teal tile to teleport |
| Ability button | Straight to targeting. Point to preview, click to choose |
| R | Turn the Spectral Wall while targeting |
| Enter | Confirm the chosen ability |
| Backspace or right click | Back one stage: clear the chosen ability target, leave targeting, undo the move, then deselect |
| WASD | Pan |
| Q / E, middle drag | Rotate |
| Wheel | Zoom |
| Home | Recentre camera |
| G | Toggle tactical grid |

Scene root inspector (`MobaBetaBattlefield`): **Free Testing**, **Development Scoring** (`BetaScoringSettings`), **Development Timer** (`BetaActivationTimerSettings`), **Development Assassin** (`BetaAssassinSettings`), **DevelopmentOpenTargeting**, **Development Tree Evasion** (default 20). Tree tiles are the `Routes/tree_cover` node: move or add a tree, then update its cell list. Save the scene and rerun after changes.

## Character gallery (animations and effects)

`Scenes/Tests/CharacterGallery.tscn` shows the five Hollow Court characters in their rest pose with their match weapons. Under each one is a button for every clip in its animation library and every effect the match can show for it. In the Godot editor, open the scene and press **F6** (Run Current Scene), or run:

```powershell
& $godot --path . res://Scenes/Tests/CharacterGallery.tscn
```

- Choose the gold **Play** button under a character for its signature clip and VFX. The preview uses a self-heal, a sample teleport and forward-facing terrain. Use **Show only** to see large effects in isolation. **T-pose** cancels playback. Scroll the column for additional controls.
- Run `& $godot --path . res://Scenes/Tests/CharacterGallery.tscn -- --verify-gallery-abilities` to check all five buttons, clips, cues and cancellation. A graphical run saves `artifacts/ability_gallery.png`.
- Clip buttons are read from the animation player, so clips added to a character's library appear by themselves. One-shots return to the rest pose (Death holds its last frame for 1.5 s); loops run until another button is clicked.
- Highlighted effect buttons (rings, smoke, forest outline) stay on until clicked again or **T-pose** is pressed. Damage numbers are samples.
- **Show only** hides every other character and moves in closer; click it again to bring everyone back, or click it under another character to switch.
- Drag orbits, wheel zooms, Home resets the view, Esc quits.
- Presentation only: no session or rules run. Ability playback is shared through `AbilityVisuals.cs`. Smoke tile, target ring and damage text samples remain local to the gallery. Time Weaver is left out at the designer's request.

## Verification flags (entry scene)

Pass after `--`, e.g. `& $godot --path . -- --beta-smoke-test`. Add `--headless` for checks that don't need rendering.

| Flag | What it does |
|---|---|
| `--beta-smoke-test` | Full native regression: init, reset, selection, movement, combat, objectives, transfer, timer, all five abilities with and without a staged move, visibility, picking, HUD, free testing |
| `--verify-tactical-grid` | Grid toggle, rebinding, terrain alignment, indicators, camera input |
| `--verify-tile-picking` | Tile picking across camera orientations |
| `--verify-model` | Model-click targeting |
| `--verify-central-ruins`, `--verify-stair-preview` | Layout-specific checks |
| `--grid-report` | Writes a grid report |
| `--export-authored-layout`, `--export-beta-layout` | Export the map data from the scene |
| `--capture-<name>` | Screenshots to `artifacts/`: `attack`, `movement`, `objectives`, `assassin`, `timer`, `hud`, `polish`, `feedback`, `five`, `hotseat`, `free-testing`, `grid-review`, `beta` |

Other scenes and scripts:

```powershell
& $godot --path . res://Scenes/Tests/CharacterAnimationVerification.tscn
& $godot --path . --script res://Scripts/World/ReviewEquipment.gd            # -- --legacy | --weaver
& $godot --path . --disable-vsync --script res://Scripts/World/ReviewBattlefield.gd -- `
    --review-output=res://artifacts/review --review-native --review-terrain --review-valley --review-states --audit-materials
& $godot --path . --script res://Scripts/World/BakeLandscape.gd -- --verify-determinism
```

`ReviewBattlefield.gd` also accepts `--review-overview-only` and `--review-surface-heights`. Captures and baking need a real rendering driver (not `--headless`).

## Editor tools in the main scene

| Node | Buttons / settings |
|---|---|
| `ProceduralWorld` | Seed 18475 (release), cluster 0.78, forest 0.69, rock 0.39, mountain 20.5. **Generate Surrounding World** → writes `Assets/Levels/CliffsideArenaHollowCourt/Landscape/HollowCourtLandscape.scn`; **Regenerate Selected Region**; **Rebuild Decorative Instances**; **Preview Biome Masks**; **Clear Generated Scenery Only**; Verge Cover Density. Back up the bake first; reload the scene after. |
| `WorldLighting` | Key/fill/fog, quality profile; **Reapply Visual Environment Settings**, **Restore Default Visual Settings** |
| `WorldEffects` | Crystal emission/pulse, particle density, wind, colours |

Never rebuild tactical data during an art pass.

## Pipeline scripts (`Tools/`, git-ignored)

Run Blender scripts as `& $blender -b --factory-startup --python-exit-code 1 -P Tools/<script>.py [-- args]`.

| Script | Purpose |
|---|---|
| `BakeMixamoAnimations.py`, `VerifyMixamoExports.py` | Bake/verify base clips per rig (`ANIMATION_PIPELINE.md`) |
| `CharacterUV.py`, `CharacterMasks.py` | Character Body/Detail shading masks |
| `BakeCourtPigments.py`, `BuildCourtMarches.py` | Court masonry pigments; southern-bank structures (takes `artifacts/review/bank.csv`) |
| `ExportMobaBetaOriginalModels.py`, `ExportTexturedAssassin.py` | Export the older six models; reads/writes `Docs/MOBA_BETA_MODEL_SOURCES.json`, `Docs/TEXTURED_ASSASSIN_SOURCE.json` |
| `Scripts/World/AuthorTerrainTiles.py` | Regenerates packed terrain tile PNGs (Pillow, NumPy) |
| `Build*/Integrate*/Verify*/Audit*Stage30*`, `*Portal*`, `*Forest*`, `*Cliff*`, `*StoneWall*` | One-off environment stage builders and checks for the earlier Cliffside art pass. Historical; rerunning can overwrite later hand refinements. |
| `Capture*.gd`, `Probe*.gd` | Historical capture/probe scripts |
| `PackCourtActions.gd`, `BakeCourtActions.py` | Cinematic clips: Blender bake, then pack to `Assets/Characters/<Character>/Animations/Cinematic/` |
| `Kimodo/repo` | Third-party NVIDIA Kimodo motion-generation research code (Apache 2.0). Not integrated. |

Active tools take character paths from `Pipeline/asset_paths.py` and refuse to write into `SourceAssets/`, outside `Assets/`/`artifacts/`, or over an existing runtime file unless run with `--allow-overwrite`. The 20 historical tools listed under `legacy_tools` in `Pipeline/asset_policy.json` still name pre-migration folders; update one before rerunning it.

The README's `tools/assets/Sync-GodotAssets.ps1` and `tools/validation/validate_repository.py` are **not present** in `Tools/`.

## Asset pipeline (`Pipeline/`)

The asset layout and rules are in `AGENTS.md` (**Asset rules**); commands are in `Pipeline/README.md`. In short:

```powershell
python Pipeline/validate_assets.py                 # 0 errors required after any asset change
python Pipeline/build_registry.py                  # refresh Pipeline/asset_registry.json
python Pipeline/move_assets.py PLAN.json --dry-run # relocate with reference rewrites and a revertible manifest
python Pipeline/find_unused.py --json out.json     # quarantine candidates with evidence
powershell -File Pipeline/capture_regression.ps1 -Label <name>; python Pipeline/compare_captures.py <before> <after>
```

`export_presets.cfg` (Windows Desktop) excludes `SourceAssets/`, `Tools/`, `Pipeline/`, `artifacts/`, tests, source file types and developer config. A full `.exe` export needs the Godot 4.7.2 mono export templates (not installed).

Unused assets removed in the 2026-12-15 migration are in `D:\Quarantine\PawnsOfDivinity\20261215\`; restore with `python Pipeline/quarantine.py --restore D:\Quarantine\PawnsOfDivinity\20261215\RESTORE.json`.

## Assets and version control

- `.gitignore` excludes `/Assets/**` (keeps small `.tres/.tscn/.gdshader` and RetroTerrain PNGs), `/SourceAssets/`, `/Tools/`, `/artifacts/`, all `*.glb/*.fbx/*.blend`, and `Assets/Levels/**/TerrainData/`.
- A fresh clone needs the local asset library, Tools and Terrain3D native binaries restored by hand. Keep an external backup of the whole folder.
- `SourceAssets/` (Godot-ignored): `characters/`, `CourtEquipment/`, `Animations/`, `Environment/` (including `ThirdParty/` downloads), `levels/`, `props/`, `Music/`.
- `Assets/`: `Characters/<Character>/{Models,Animations,Textures}`, `Characters/Shared/`, `Weapons/`, `Levels/<Level>/`, `Environment/{Architecture,Props,Rocks,Surfaces,Vegetation}/`, `Shaders/`, `UI/`.
- The procedural valley uses the Quaternius nature kit glTF files in `Assets/Environment/Vegetation/Quaternius/StylizedNatureMegaKit/glTF/`.
- Review legacy texture-path casing before any case-sensitive export.

## Level editing

Gameplay data is the tagged `BetaLevelElement` nodes and fixtures in `Scenes/CliffsideArenaHollowCourt.tscn`. To change the map: move/tag elements in Godot, save, run `--export-authored-layout` and the smoke test, then `dotnet test --filter Levels`. Never infer gameplay from decorative meshes.

## Project conventions for agents

See `AGENTS.md`. In short: core is authoritative, don't invent rules, tests for every rules change, update `PROJECT_STATUS.md`, keep evidence in `artifacts/`.
