# Stage 3.0D.5 — Upper forest ground reconstruction

Completed 2026-11-16; implementation and validation complete, ready for user visual review. Stopped at this stage. The upper lane now displays continuous muted grass, forest soil, sparse moss coloration, bare earth and softly blended worn routes. All upper-lane vegetation rendering is temporarily disabled and recoverable. No vegetation was replaced or generated.

## Authored scope and preservation

Measured scope: **30 columns × rows 0–7**, world **X −2.75…34.75, Z 3.5…13.5**, gameplay elevation **0**, visual standing surface **Y 0.008**. The east–west trail follows row 3 (Z 7.875). Seven existing forest connections remain open: west/east lane junctions, west/east fort groves, west/east ruins brush and central clearing. The two southern castle-to-farm connections remain untouched.

All **2,007 task-start node blocks** survive. Changes to existing blocks are exactly **372 visibility properties**: **236 ground `Surface` meshes**, **36 `Tree` scene instances**, and **100 `Bush0`/`Bush1` meshes**. Four forest surfaces were already hidden and retain that state. There were no additional upper-lane log, fern, grass-cluster or shrub visual families in the authored scene. Original source scenes and downloaded assets remain unchanged. The 36 tree cells and 50 bush cells retain terrain tags, placement coordinates, traversal and per-cell sight flags. Six rock and four wall cells still block movement; their visuals remain visible. Gameplay metadata parents are never hidden or deleted.

The native task-start and final authored-layout exports are byte-identical, SHA256:

`b77cb74dcce5b9df8a1f888c11593fbdaeae3af214d28d461ad01d963fae8758`

The 30×20 board, 86 blocked / 514 walkable cells, ten fixtures, forest routes, elevations, castles, capture/transfer spaces, objective and stairs retain their data. The audit verifies **418 protected existing files unchanged**, including gameplay/test code, other battlefield scenes and existing environment runtime assets. Existing uncommitted Aether Spire, blue portal and central-ground work was preserved. No lower terrace, cliff, central ground, castle or objective asset was rebuilt.

## Geometry, materials and integration

Live Blender MCP initially failed to connect, then reconnected successfully after the user's update. Blender **5.2.2 LTS** executed `Tools/BuildStage30D5.py`, inspected the result and saved packed editable source and the game export. The prior Blender session is backed up in `SessionBefore.blend`; its scene also remains in the editable file. No background Blender fallback was needed.

One connected floor uses a welded shared vertex lattice, **1,920 floor triangles**, plus **184 outer skirt triangles**, for **2,104 triangles total**. The floor is flat at Y0.008 to keep standing surfaces, targeting outlines and grid readable. Skirts extend to Y−1.85 along north/west/east outer edges, replacing the sides of the hidden legacy blocks. The southern edge meets existing central terrain at Z13.5. This is one mesh and one material, with no collision or navigation nodes; subdivisions are mesh support, not independent tile objects.

`PrepareStage30D5.py` bakes one unique **2048×1024 color map** and one same-size normal map. Warped source sampling, deterministic multiscale masks, curved paths with varying widths, irregular bare earth and moss blend across cells. No per-tile UV resets or runtime 4K maps. The final 0.85 world units sample/blend toward the existing central map's first edge row; that completed map is not modified. Runtime roughness **0.96**, metallic **0**, normal scale **0.22**, mipmapped filtering. Restrained relief is shader shading only.

The first Godot review showed overly yellow/bright grass and overly regular branches. One focused correction muted the palette, increased path curvature and varied branch widths; final screenshots below supersede that first preview. Geometry and gameplay were unchanged by the correction. The packed Blender maps were refreshed to match the final runtime maps.

| Deliverable | Path |
|---|---|
| Editable Blender source | `SourceAssets/Environment/UpperForestGround/UpperForestGround.blend` |
| Prior Blender session | `SourceAssets/Environment/UpperForestGround/SessionBefore.blend` |
| Runtime export | `Assets/Levels/Environment/UpperForestGround/UpperForestGround.glb` |
| Dedicated visual scene | `Assets/Levels/Environment/UpperForestGround/UpperForestGround.tscn` |
| Material and maps | Same runtime folder: `ForestGround.tres`, `ForestColor.png`, `ForestNormal.png` |
| Arena placement | Identity root `UpperForestGround` in `Scenes/Battlefields/CliffsideArena/CliffsideArena.tscn` |
| Placement/rollback records | Source folder: `HiddenLegacyNodes.json`, `Baseline/CliffsideArena.tscn`, `Baseline/ProtectedHashes.json` |
| Construction/provenance/audit | Source folder: `Bounds.json`, `Construction.json`, `Provenance.json`, `Validation.json` |
| Reproducible tools | `Tools/PrepareStage30D5.py`, `BuildStage30D5.py`, `IntegrateStage30D5.py`, `VerifyStage30D5.gd`, `AuditStage30D5.py` |

### Existing material licensing

Three existing Poly Haven diffuse maps supply restrained variation: Forest Ground01 (`forrest_ground_01`), Stony Dirt Path (`stony_dirt_path`) and Mossy Rock (`mossy_rock`). Their exact SHA256 hashes match the already verified Stage3.0D.3 provenance and scoped clearance. See `SourceAssets/Environment/CentralBattlefield/Provenance.json` and `Manifests/AssetLicenses.json`, `stage30d3_material_clearance`. The new `UpperForestGround/Provenance.json` records this reuse and the exact source paths, hashes, publisher URLs and **CC0-1.0** evidence. The original maps, license manifest and unrelated asset holds are unchanged. Brown Mud was not needed. No downloads, Meshy requests or paid credits.

## Actual Godot visual review

All captures use the actual current `CliffsideArena.tscn` or its task-start snapshot in Godot 4.7.2 .NET, Compatibility/OpenGL, GTX1660Ti, 1280×720. Before/after cameras match. The verifier changes camera framing and freezes gameplay only in memory; it does not save fixture positions or camera settings. The running Godot window was also inspected using computer control.

| View | Task-start | Final |
|---|---|---|
| Full upper forest, grid OFF | [Before](../artifacts/stage30d5/before_forest_off.png) | [After](../artifacts/stage30d5/after_forest_off.png) |
| Same camera, grid ON | [Before](../artifacts/stage30d5/before_forest_on.png) | [After](../artifacts/stage30d5/after_forest_on.png) |
| Grass/earth transition detail | [Before](../artifacts/stage30d5/before_transitions.png) | [After](../artifacts/stage30d5/after_transitions.png) |
| Forest/central boundary | [Before](../artifacts/stage30d5/before_central_boundary.png) | [After](../artifacts/stage30d5/after_central_boundary.png) |
| Normal tactical camera with HUD | [Before](../artifacts/stage30d5/before_tactical_off.png) | [After](../artifacts/stage30d5/after_tactical_off.png) |

Final review: no vegetation props remain visible in the target region; grass/soil spans cells without square material seams; routes are readable and unobstructed; grid lines clear the new terrain; existing blockers, units and indicators remain visible. The ground meets the unchanged central landscape continuously. Remaining limitations: earth routes still broadly follow authored orthogonal connections, surface detail is intentionally soft at close range, and the outer map silhouette is rectangular. Preserved rock/wall blockers and neighboring architecture retain their existing greybox appearance. Vegetation gameplay remains present but intentionally lacks visible tree/bush cues during this temporary ground-inspection stage. Human art acceptance and target-hardware frame-time benchmarking remain pending.

## Validation and performance

- **C# build:** passed, zero warnings/errors (`artifacts/stage30d5/build.log`).
- **90 focused tests:** passed, zero failed/skipped; Cliffside forest traversal/rotations and blockers, competitive routes, objectives, relocated stairs, prior stair environment checks and tactical grid (`tests_native.log`, `tests/stage30d5.trx`). The first sandbox test-host connection timed out; the successful native retry supersedes it.
- **Complete Cliffside smoke:** passed authored round-trip, movement/combat, capture/VP/victory, castle transfers, timers, abilities, occupancy/observer visibility, HUD/model targeting and free-mode regression (`smoke.log`).
- **Native stair/picking:** authored scene round-trip and stair-preview validation pass; all **4,800 tile-center clicks at eight camera orientations** pass (`layout.log`).
- **Native G-key input:** first press toggles ON, logical data identical; text-input suppression, rebind, authored alignment, movement indicators, selection/targeting and camera input pass (`grid_input.log`).
- **Imported geometry:** **240 standing centers**, including **230 walkable centers**, match Y0.008; 36 tree/50 bush definitions retained; **46 grid top-face samples** clear terrain. Bounds and absence of decorative collision/navigation pass (`after_geometry.json`, `final_review.log`).
- **Preservation audit:** exact recorded visibility-only edits, one new visual root, all original nodes retained, protected-file/source-map hashes pass and native gameplay JSON identical (`Validation.json`).

Runtime GLB **55,776 bytes**, one mesh/surface/material, zero embedded images. Two 2K×1K textures add about **21.33 MiB** conservative RGBA8+mipmap budget combined. Engine whole-view texture allocation is **153,575,314 → 170,396,222 bytes** (about16.04MiB increase). Same normal tactical view, 90 settling frames plus120 samples: median draw calls **2,059 → 878**. These counters include the entire scene and reflect hidden legacy floors/vegetation as well as new ground; they are not an isolated frame-time benchmark.

Final rendered/runtime checks are clean. Headless editor import exits successfully with previously documented shutdown diagnostics: dummy-texture/CanvasItem RID leaks, four ObjectDB instances and one resource still in use. Initial sandbox Godot launches could not write user logs/cache and were superseded by successful native runs.

## Restore or roll back

For later vegetation restoration, remove `visible = false` **only** from the 136 vegetation entries in `HiddenLegacyNodes.json` (`category = vegetation`). Do not show the authoritative `tile_*` parents or restore ground surfaces. Every record includes its original node block, transform and source reference. Trees and bushes regain their original placements; no regeneration is necessary.

For complete Stage3.0D.5 rollback, remove the new `UpperForestGround` root and its ext-resource, then restore just the 372 recorded visibility properties. Keep the four previously hidden forest surfaces hidden. Merge those properties from the baseline rather than replacing the entire arena over subsequent work. The integration tool is a one-time application; preserve the baseline and placement record rather than rerunning it over later edits.

The repository's existing ignore policy excludes `SourceAssets/`, binary assets, textures, `Tools/` and screenshots. Back up these local deliverables alongside Git; the dedicated `.tscn`/`.tres` and this report alone do not contain the terrain. No commit made. No later stage begun.
