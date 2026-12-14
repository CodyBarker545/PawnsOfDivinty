# Blue forward portal — modular reconstruction

2026-11-16. Ready for visual review. This supersedes the earlier full-court reconstruction composition: the user requested **only the southern stair arch and its opposite northern arch**, then requested that each arch's pillars reach the platform edges. Side arches, freestanding pillars, crystals, banners, pedestals and ruins were removed from the final export. Red and the central objective remain unchanged.

## Final placement and construction

- Existing courtyard: world X4.75–12.25, Z13.5–22.25. Original tactical footprint X6–11/Y8–14 retained.
- Southern arch center (8.5,0,21.625), directly above the existing southern stair approach; northern arch center (8.5,0,14.125). Both span 7.5 units. Their outer jamb faces align exactly with the platform's left/right edges, X4.75 and X12.25.
- Both arches share one editable solid mesh, 0.9 deep and 3.3 high. Adapted open intrados, curved outer crown and thick jambs provide real structural depth. Gate standing centers have at least 2.9505 units of overhead clearance; the original stair axis and elevations remain unchanged.
- Continuous compass surface is level at world Y0.008; 28 valid standing centers were sampled. The structural slab lies below it (top .006, bottom −.16), with 22 linked perimeter foundation modules extending to −.584. The shallow ritual inlay tops at .011 without changing gameplay elevations.
- 27 mesh instances, 5 unique linked meshes, 1,552 unique triangles / 9,730 instance-expanded triangles, 3 shared materials. GLB: 91,544 bytes. No decorative collision or navigation nodes.

The original compass image is preserved byte-for-byte. Teal identity remains in the floor rather than extra freestanding decoration. Floor mipmaps and trilinear filtering reduce distant shimmer without changing its artwork. The stone uses the existing approved calibrated wall color map. The broad arch contour is intentionally simple; stone banding and flat perimeter marks baked into the approved floor remain visible in close views and can receive a later dedicated material pass.

## Existing asset selection

Original third-party files were inspected in Blender and remain unchanged. License records were checked against `AssetInventory.json`, `AssetLicenses.json` and bundled license files. Source IDs, paths, hashes and modifications are in `SourceAssets/Environment/PortalReconstruction/Construction.json`.

| Model / source pack | Catalog ID | Source triangles | License | Final use / modifications |
|---|---|---:|---|---|
| wall-narrow-gate / Kenney Castle Kit | E30-7efe65240 | 192 | CC0, bundled verified | Two linked open arches; remove battlements, curve crown, resize to 7.5 × .9 × 3.3, shared masonry UVs |
| floor_tile_large / KayKit Dungeon Pack | E30-95f4f4bb6 | 188 | CC0, bundled verified | Thick courtyard slab, resized to 7.5 × 8.75 × .166 |
| floor_foundation_allsides / KayKit Dungeon Pack | E30-5517c15b9 | 360 | CC0, bundled verified | 22 linked 1.25 × 1.25 × .42 foundation blocks |

Also inspected/assembled, then excluded by the user's simplified composition: KayKit pillar E30-1e4eabc74 (136 triangles), column E30-dc83f2287 (44), banner_blue E30-7162238d7 (97), and Kenney wall-half-modular E30-b7fcd4a9a (80). Other rejected candidates included door-filled/filled-wall arches, a small tower pavilion and shield-decorated pillars. Quaternius ruins retain their existing provenance hold and were not promoted. Inspection source: `SourceAssets/Environment/PortalReconstruction/AssetInspection.blend` and `InspectedAssets.json`.

License evidence:

- `SourceAssets/Environment/ThirdParty/Kenney/CastleKit/License.txt`
- `SourceAssets/Environment/ThirdParty/KayKit/DungeonPack/KayKit_Dungeon_Pack_1.1_FREE/License.txt`

The compass artwork predates this reconstruction and was retained from the earlier approved floor work. **No Meshy requests or credits were used for this reconstruction/refinement.** Earlier whole-model generation files are preserved as historical source, not imported as this architecture.

## Editable sources and reversible integration

- Blender: `SourceAssets/Environment/PortalReconstruction/PortalReconstruction.blend`
- Builder: `Tools/BuildPortalReconstruction.py` (final filter keeps only two opposite arches and supported compass floor).
- Export: `Assets/Levels/Environment/PortalReconstruction/PortalReconstruction.glb`
- Shared materials and preserved map: `Assets/Levels/Environment/PortalReconstruction/{Stone,Floor,Bronze}.tres`, `RitualFloorColor.png`.
- Visual wrapper: `Assets/Levels/Environment/PortalReconstruction/PortalReconstruction.tscn`.
- Gameplay-preserving variant: `Assets/Levels/Environment/PortalReconstruction/PortalReconstructionGameplay.tscn`.
- Integration helper: `Tools/IntegratePortalReconstruction.py`.

The main battlefield change is only the Blue forward external scene resource path. All 2,007 main scene nodes are retained. The variant retains every existing gameplay node/property and original hidden rollback visuals; only its `PortalArt` resource differs from the preceding variant. The existing negative anchor offset is preserved. Reverting the main external resource to `BlueForwardPortalGameplay.tscn` restores the preceding prototype.

`ArchReadability.gd` is an isolated visual cutaway: every 0.1 seconds it checks actual arch triangles against nearby unit torso sightlines from the gameplay camera, hiding only an obstructing arch and restoring it when clear. This addresses the occlusion found during inspection without altering gameplay LOS, collision, selection or occupancy. Empty-court views retain both complete arches. This uses whole-arch visibility changes, so transitions are discrete rather than faded.

## Validation and visual evidence

- C# solution build: passed, zero warnings/errors.
- 90 focused authored-level, movement, transfer/home, stair-relocation and grid tests: passed.
- Complete Cliffside gameplay smoke with the final readability controller: passed, including movement/combat/capture/transfer/scoring, original 10 fixtures, 4,800 picking samples across 8 camera orientations, targeting/HUD and grid/camera regressions.
- 28 valid courtyard floor centers level; four gate standing centers clear above 2.95 units; four 2m head sweeps passed.
- 80 capture/arrival torso sightlines across 8 tactical rotations clear with the visual cutaway. This measures torso visibility rather than guaranteeing every animated extremity from every possible camera position.
- Scope audit: 2,855 protected files unchanged; all inspected original source hashes unchanged; main scene and gameplay variant changes restricted to visual resource paths. Native gameplay JSON is byte-identical to baseline, SHA256 `b77cb74dcce5b9df8a1f888c11593fbdaeae3af214d28d461ad01d963fae8758`.
- Godot rendered review completed without runtime/script errors. Headless editor import reports existing shutdown resource-leak diagnostics; rendered review and gameplay smoke pass.

Evidence under `artifacts/portal_reconstruction/`: `build.log`, `tests/portal_reconstruction.trx`, `review_final.log`, `smoke_final.log` and `after_layout.json`. Scope audit: `SourceAssets/Environment/PortalReconstruction/Validation.json`.

Screenshots in `artifacts/portal_reconstruction/`:

- `blender_perspective.png`: final editable Blender assembly.
- `after_tactical.png`: normal gameplay camera with both edge-aligned arches.
- `after_close.png`, `after_south_stairs.png`, `after_reverse.png`: actual Godot close views.
- `after_occupied.png`: occupied capture court with visible unit fixtures.
- `after_grid.png`: independent tactical overlay.
- `before_tactical.png`, `before_close.png`: matching previous accepted prototype views for comparison.

The simpler two-arch composition now frames the compass court without a ring of competing supports. It reads as a substantial open sanctum rather than the earlier thin illustrated architecture. It is ready for Blue-side visual review; no Red mirroring or further objective redesign was started.
