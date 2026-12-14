# Stage 3.0D.3 — Connected central battlefield ground

Completed 2026-11-16; stopped for visual review. The exterior central plateau now uses connected weathered paving, worn earth, broken curved stonework around the objective, restrained moss and sparse crack grass. This is a dedicated terrain construction with shared maps and geometry, rather than per-cell recoloring.

## Measured scope and preservation

The authored central region is **rows8–14**, world **X−2.75…34.75 /Z13.5…22.25**, logical elevation0. It contains the exterior approaches between home bases, both forward forts, the ruined objective court and cliff-top approach. Forest rows0–7, lower terrace, cliff faces, castle structures and relocated stair gameplay are outside the replacement.

Home-floor exclusions are X−2.75…2.25 /29.75…34.75, Z13.5…21.0. Forward-courtyard exclusions are X4.99…12.01 /19.99…27.01, Z13.74…22.01, measured at the existing0.77-unit wall footings. The new ground tucks under their outside edges; **all courtyard, gate, capture and transfer standing centers retain their existing floor**. Home floors remain intact. These holes are recorded in `Bounds.json`.

The ground is flat at Y0.008, with22 thin paving fragments reaching Y0.016. This stays within the established0.026-unit support tolerance and below movement outlines at Y0.035 and the grid at Y0.044. The objective's original border tops remain visible at Y0.0275. No gameplay elevation or model position changes.

Only **58 newly replaced exterior `Surface` visuals** are hidden. Previously hidden floors remain hidden; all1,997 original battlefield node blocks survive. Castle floors, ruins, objective meshes/indicators, architecture and all metadata remain unchanged. Existing mixed cliff-top ground stays underneath the new surface with0.006 clearance; no cliff asset was edited or re-exported. The lower ground, repaired old stair openings and new **X8–9 /X20–21,Y15–16** castle descents retain their files and gameplay data.

## Construction, materials and source files

`BuildStage30D3Materials.py` bakes one unique2048×512 color map and one normal map. World-space masks blend worn approaches, scattered missing stones, irregular cobble/flagstone shapes and subdued curved remnants around the objective. Jittered stone cells and warped source sampling avoid aligning paving with the1.25-unit tactical grid. Forest/cliff-edge masks bring in muted greens without changing adjacent regions. Normal relief is derived from the paving masks and restrained diffuse variation; source4K normal/displacement maps are not runtime dependencies. Roughness0.94, metallic0, normal strength0.16.

Live Blender MCP created one terrain mesh containing the floor and22 small fragment islands, plus one merged mesh containing six reused Quaternius short-grass clumps. Both are visual-only. Grass remains away from unit-standing centers. The first Godot pass was too bright and uniformly paved; one focused correction darkened the palette, reduced stone coverage/size and radial contrast, softened normals and corrected fragment side UVs. Final images supersede the first preview.

| Deliverable | Path |
|---|---|
| Editable packed Blender source | `SourceAssets/Environment/CentralBattlefield/CentralBattlefieldGround.blend` |
| Runtime GLB | `Assets/Levels/Environment/CentralBattlefield/CentralBattlefieldGround.glb` |
| Dedicated scene | `Assets/Levels/Environment/CentralBattlefield/CentralBattlefieldGround.tscn` |
| Terrain material/maps | Same folder: `CentralGround.tres`, `CentralGroundColor.png`, `CentralGroundNormal.png` |
| Placement | Identity root `CentralBattlefieldGround` in `CliffsideArena.tscn` |
| Bounds/source/audit records | `Bounds.json`, `Construction.json`, `Provenance.json`, `HiddenLegacyNodes.json`, `Validation.json` in the source directory |
| Rollback snapshots | `SourceAssets/Environment/CentralBattlefield/Baseline/` |

Blender initially disconnected; after the user restored port9876, live MCP completed modeling, export and source inspection. Reconnection later opened the already completed source without regenerating it. `SessionBefore.blend` /`ReconnectedSessionBeforeReview.blend` preserve the prior Blender sessions; `.blend1` is a normal source backup. No installation or downloaded script execution was needed.

### Provenance

Existing local diffuse maps were matched to publisher pages for [Cobblestone Floor001](https://polyhaven.com/a/cobblestone_floor_001), [Castle Wall Variation](https://polyhaven.com/a/castle_wall_varriation), [Stony Dirt Path](https://polyhaven.com/a/stony_dirt_path), [Forest Ground01](https://polyhaven.com/a/forrest_ground_01), and [Mossy Rock](https://polyhaven.com/a/mossy_rock). Poly Haven permits commercial use and redistribution under its [CC0 asset license](https://polyhaven.com/license). The first two provide stone variation, Stony Dirt supplies earth, and Forest Ground/Mossy Rock provide restrained edge variation.

The existing license manifest was reviewed first. Its new `stage30d3_material_clearance` entry permits only these named diffuse files and their derived maps; unrelated pack holds remain. `Provenance.json` records exact paths, SHA256 hashes and publisher/license URLs. Identity evidence is the named extracted maps and matching publisher assets; original download receipts and publisher digest comparison remain unavailable. All five original hashes pass verification; originals and archives are preserved. Grass reuses the previously verified Quaternius Standard CC0 short-grass asset and existing western understory material. No paid generation or new asset download occurred.

## Visual inspection and captures

Blender MCP and Windows computer control inspected the editable source and running Godot result. Final images show stone/earth spanning cells continuously, open objective approaches, grounded ruins and intact castle/stair entrances. Permanent objective/capture markers remain recognizable. Additional live floor-click testing moved Blue and Red onto the objective, reached contested state and captured readable character/selection rings. Exposed points within destination tiles avoid tall models' existing picking proxies; input/gameplay code was not changed.

Same-camera comparison images in `artifacts/stage30d3/`:

| View | Before | Final |
|---|---|---|
| Normal tactical camera, grid OFF | [before](../artifacts/stage30d3/before_tactical_off.png) | [after](../artifacts/stage30d3/after_tactical_off.png) |
| Same camera, grid ON | [before](../artifacts/stage30d3/before_tactical_on.png) | [after](../artifacts/stage30d3/after_tactical_on.png) |
| Central overview | [before](../artifacts/stage30d3/before_central_overview.png) | [after](../artifacts/stage30d3/after_central_overview.png) |
| Objective court | [before](../artifacts/stage30d3/before_objective.png) | [after](../artifacts/stage30d3/after_objective.png) |
| Fort approach | [before](../artifacts/stage30d3/before_fort_approach.png) | [after](../artifacts/stage30d3/after_fort_approach.png) |
| Cliff-top transition | [before](../artifacts/stage30d3/before_cliff_transition.png) | [after](../artifacts/stage30d3/after_cliff_transition.png) |
| Forest boundary | [before](../artifacts/stage30d3/before_forest_boundary.png) | [after](../artifacts/stage30d3/after_forest_boundary.png) |

[Live contested-objective/selection view](../artifacts/stage30d3/objective_contested.png). Staged verification positions exist only in memory; no fixture was moved in the saved scene. `--stay` review windows freeze gameplay for inspection.

## Validation and performance

- **Build:** passed, zero warnings/errors (`build.log`).
- **118 focused tests:** all passed (`tests.log`, `tests/stage30d3.trx`), including terrain, objective approaches, capture/transfers, forest rotations, relocated stairs and native grid-input/indicator independence.
- **Full Cliffside smoke:** passed combat, movement, abilities, captures/transfers, objectives/VP, victory/timer, HUD, camera/grid and authored round-trip (`smoke.log`).
- **Native picking/stair previews:**4,800 centers at eight orientations pass (`layout.log`).
- **Live objective playtest:** both animated approaches and contested state pass (`objective_playtest.log`); selection/units remain readable. Earlier click-fixture attempts were superseded after avoiding model-proxy hits in the test.
- **Imported geometry:**78 exterior terrain centers pass support checks, including all70 walkable centers and eight underlying ruin floors. Castle centers are explicitly excluded from the new mesh. Fourteen exposed grid top-face samples clear the new floor/fragments. Two meshes/surfaces; zero collision or navigation nodes (`after_geometry.json`, `desktop_review.log`).
- **Preservation:**379 protected original files retain hashes. All original source maps, cliff/stair/lower assets, castle scenes, C# and test files are unchanged. Existing-node changes are restricted to the58 recorded visibility properties, plus one new root. The license manifest adds the scoped provenance record.

The native gameplay export remains byte-identical to Stage3.0D.2C: **`B77CB74DCCE5B9DF8A1F888C11593FBDAEAE3AF214D28D461AD01D963FAE8758`**. Board30×20,86 blocked /514 walkable, all fort/objective/camp regions, elevations and relocated stairs remain intact (`Validation.json`, `before_layout.json`, `after_layout.json`).

Geometry: **960 base +484 fragment +930 grass =2,374 triangles**; **two meshes, two surfaces, two materials**. The GLB is177,460bytes, with zero embedded images. One material is new; the second reuses the existing understory material/maps. Only two2048×512 runtime maps are new. Conservative RGBA8+mipmap budget is about10.67MiB combined; measured engine texture allocation increases **8,388,618bytes**, approximately8MiB. Source4K maps are not imported into runtime.

Same normal tactical view, Compatibility/OpenGL, GTX1660Ti,1280×720,120 sampled frames after90 settling frames: median draw calls **2,347→2,234** (113 fewer); renderer primitives591,975→593,887. These are whole-view render counters; frame-time benchmarking was not isolated. Final runtime checks are clean. Headless editor import retains the previously documented dummy-texture/CanvasItem/ObjectDB shutdown diagnostics.

## Rollback, remaining scope and next recommendation

Remove the new visual root/ext-resource and restore only the58 recorded `Surface` visibility values from the baseline, preserving later edits. Original geometry is retained. Restore the baseline license manifest only if rolling back its scoped provenance addition as well. Builders/integration/review/audit tools are `BuildStage30D3Materials.py`, `BuildStage30D3Ground.py`, `IntegrateStage30D3.py`, `VerifyStage30D3.gd`, `VerifyStage30D3Objective.gd`, and `AuditStage30D3.py`; no earlier environment builder needs rerunning.

Remaining visual limitations: preserved fort/home floor colors and upper forest tiles still have greybox boundaries; castle/ruin/camp architecture remains unchanged. Fine fragment edges can alias at close zoom, and the procedural paving style remains recognizable. User art acceptance and a controlled target-hardware frame-time budget remain pending.

**Recommended next single ticket:** forward-castle courtyard paving only, preserving architecture, capture/transfer spaces and rules. Recommendation only; no next stage started. No commit or paid Meshy request was made. SourceAssets, binaries, maps, tools and captures follow existing local ignore policy and need project-asset backup alongside Git.
