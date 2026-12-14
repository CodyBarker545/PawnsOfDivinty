# Stage 3.0D.5B — Dense strategic forest revision

2026-11-17. Supersedes the scattered 44-tree placement from the first Stage 3.0D.5B delivery. The upper forest now uses **ten woodland zones in five mirrored pairs**, with **192 trees and 404 low props across 96 visual canopy cells**. The continuous ground and all existing architecture remain intact.

## Strategic layout

| West zone (east reflects X→29−X) | Footprint | Purpose |
|---|---|---|
| Top-lane copse | X1–4/Y1–2, excluding X4/Y1; seven cells | Side cover and retreat/staging pocket |
| Northern staging wood | X7–14/Y1–2; sixteen cells | Broad woodland behind the top lane; paired halves meet toward the middle |
| Outer rotation wood | X1–3/Y4–6, irregular eight-cell footprint | Flank staging with exits toward the middle |
| Fort grove | X8–9/Y4–7, plus X7/Y5; nine cells | Covered fort approach, with adjacent connectors retained |
| Ruins rotation wood | X11–12/Y4–7; eight cells | Covered route toward the central ruins |

Each zone has two peripheral stems per covered cell, alternating tall trees and shorter infill. Broad overlapping crowns form woodland masses. Species, offsets, rotation, height, width and understory vary with independent deterministic side seeds. Corresponding zones retain identical footprints and tree/prop counts. Every zone's footprint and approximate crown-envelope graph are connected. Trunks stay away from standing centers. The row3 trail remains free of canopy-cell placements, and existing routes between the southern groves remain open. Crown overhang and shadows can extend into those gaps; they create no physical obstruction.

## Gameplay and readability

No tactical scene property changed in this revision. The original 86 tree/bush cells, 14 sight-blocking tree cells, movement costs, blockers, elevations, stairs, transfers, capture and combat rules remain unchanged. The native exported gameplay JSON is byte-identical to the previous delivery: SHA256 `b77cb74dcce5b9df8a1f888c11593fbdaeae3af214d28d461ad01d963fae8758`.

`ForestFootprint.json` now separates the preserved authoritative `cells` from `visual_cells`. The latter is a presentation mask, including ordinary passable ground under expanded woodland edges. It grants no new gameplay bonus or LOS behavior. All 96 visual cells are natively verified passable, exactly mirrored, and outside row3. Former isolated trees outside these masses are removed; their authored terrain data remains. Unit silhouettes cover the visual mask and the original forest cells. Observer visibility remains authoritative; hidden enemies receive no overlay or picking proxy.

Real friendly clicks, enemy targeting, selected/target HP display, observer-hidden suppression, restoration, all eight camera orientations, highlight activation on a newly covered ordinary-ground cell and clearing on the open lane pass in Godot. No foliage collision/navigation was introduced. All 240 standing centers remain within 1.36×10⁻⁷ units of Y0.008.

## Assets and reproduction

- Editable linked Blender assembly: `SourceAssets/Environment/StrategicForest/StrategicUpperForest.blend`, saved through live Blender MCP.
- Previous assembly/placements/maps: `SourceAssets/Environment/StrategicForest/BeforeDenseZones/`.
- Runtime: existing `ForestLibrary.glb` and `ForestFloor.glb`, updated `Placements.json`, `ForestFootprint.json` and unique floor color map under `Assets/Levels/Environment/StrategicForest/`.
- Existing Quaternius CC0 meshes and graded materials reused; no regeneration or paid credits. Eight shared meshes / eight MultiMeshes / eleven material surfaces retained.
- Builder: `Tools/ReworkDenseForest.py`; map refinement: `BuildStage30D5BMaps.py`; live assembly synchronization: `SyncDenseForestBlender.py`.
- Final native reviewer: `Tools/VerifyDenseForest.gd`; audit: `Tools/AuditDenseForest.py`; machine report: `SourceAssets/Environment/StrategicForest/DenseValidation.json`.

## Actual Godot captures

| Review | Capture |
|---|---|
| Dense zones, grid off | [Overview](../artifacts/stage30d5b/dense/after_forest_off.png) |
| Same view, grid on | [Grid](../artifacts/stage30d5b/dense/after_forest_on.png) |
| Rotation/fort connection | [Connector](../artifacts/stage30d5b/dense/after_connector.png) |
| Opposing woodland halves | [West](../artifacts/stage30d5b/dense/after_west_forest.png) · [East](../artifacts/stage30d5b/dense/after_east_forest.png) |
| Selected / targeted occupants | [Selected](../artifacts/stage30d5b/dense/after_selected_inside_trees.png) · [Target](../artifacts/stage30d5b/dense/after_enemy_target_inside_trees.png) |
| Target and HP with HUD | [HUD](../artifacts/stage30d5b/dense/after_target_hud.png) |

## Verification and limits

Build passes, zero errors and 85 existing Terrain3D binding warnings. **404 level tests pass**, zero failed/skipped. The complete native battlefield smoke passes movement/combat/castles/VP/victory/timer, abilities, observer privacy, model picking, camera/grid and competitive/free testing. Audit confirms the main scene is byte-identical to this revision's start, all 435 previously protected files retain their hashes, and the gameplay export is identical. Logs are in `artifacts/stage30d5b/dense/`.

Rendering retains eight instanced batches and eleven material surfaces, but greater density increases source instance-expanded triangles from 171,564 to **645,820**, with more alpha-card overlap and shadow work. Godot's sampled overview counters were unchanged when instance counts changed (518 visible draws / 218,752 reported primitives), so they do **not** establish equal GPU cost. The existing two-unit highlight comparison reports 103 versus101 draws; controlled GPU frame-time profiling remains outstanding. No FPS claim is made.

Existing leaf-card aliasing and crisp shadows remain under unchanged lighting. The depth-aware unit silhouette works through any depth occluder while in its forest mask, including architecture, and always respects observer privacy. The source, binary assets and screenshots follow the repository's existing ignore rules and need asset backup alongside Git. No later stage or commit was started.
