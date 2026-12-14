# Blue forward portal base prototype

Completed 2026-11-16, ready for visual review. **Blue side only**; Red has not been converted and the central objective has not been redesigned. Existing Aether Spire, central ground, cliffs, lower terrace and relocated stairs remain intact.

## Paired-arch visual refinement

Added a complementary southern arch to balance the northern frame across the court. It repeats the same carved curve, cool masonry, teal inlays and pier-mounted crystal. The south crown is centered Z22.10, with piers over the existing blocked cells X7/Y14 and X10/Y14. Its crest is Y2.42,0.64 lower than the northern crest to keep the foreground transfer positions visible. Both entrance columns retain a tested2m head-clearance path into the unchanged stairs. All new geometry stays inside X4.75…12.25/Z13.5…22.25; no collision, new material, map, scene node or gameplay edit was added by this refinement.

The original **10,776 triangles are retained** by a triangle-position multiset comparison at0.00001-unit precision against the saved single-arch GLB. The added southern assembly is **572 triangles**; total **11,348**, still seven surfaces/materials. The previous source/export/statistics are preserved under `SourceAssets/Environment/BlueForwardPortal/SingleArch/`. Restore those source/export files for a single-arch visual rollback.

Final paired-arch validation: Godot imported geometry,28standing-floor checks,80capture/transfer sightlines across eight camera rotations, four2m gate head-clearance sweeps, zero collision/navigation, complete Cliffside smoke including4,800picking checks, and unchanged native gameplay hash all pass. The original build/90-test result below remains the prototype baseline; this mesh-only refinement reran visual/geometry/scope checks and smoke, with no C# or authored gameplay change. `paired_review.log`, `after_review.json`, `final_smoke.log` and `Validation.json` contain the final evidence.

[Previous single arch](../artifacts/blue_portal_single_arch/after_close.png) · [Paired arches close-up](../artifacts/blue_portal/after_close.png) · [Actual tactical camera](../artifacts/blue_portal/after_tactical.png) · [Occupied court](../artifacts/blue_portal/after_occupied.png). Existing final-image links below now show the paired refinement. Red and the central objective remain untouched.

## Result and measured placement

The former forward-castle courtyard is now an ancient portal sanctum: cool weathered stone paving, a circular rune court, paired carved portal frames, crystal-powered piers and fourteen restrained shrine supports. Crenellated walls/towers are hidden; no castle roofs or battlements are introduced. The occupied court remains open and its south threshold leads directly to the accepted lower-lane stairs.

The [preconstruction plan](BlueForwardPortalLayoutPlan.md) records gameplay constraints. Footprint remains **X6–11/Y8–14**, world **X4.75…12.25/Z13.5…22.25**, on the same anchor X5.375,Z14.125. The capture court is centered X8.5,Z17.25 on the existing four cells X8–9/Y10–11. Six transfer arrivals remain X7–9/Y12–13. All four double entrances, fourteen movement/LOS blockers, ownership/capture rules and route costs are unchanged.

The physical portal piers stand on existing blocked cells X7/Y8 and X10/Y8, world X6.625/10.375,Z14.125. Its final shallow0.26-unit crown is centered **Z13.65**, entirely inside the original footprint, with a peak around **Y3.06**. The faceted power crystal sits on the western supporting pier; smaller teal accents and an inner arc suggest a mechanism without an opaque curtain. Ground stays at **Y0.008…0.012**; the thin glyphs remain below existing capture borders, arrival marks, team/selection rings and optional grid. No unit standing height changes.

Fourteen shrine footings/stelae occupy the fourteen original blocked cells. Their solid bases communicate that these are obstacles; inscriptions, crystal caps and varied-height monoliths provide the sanctum vocabulary. Clear central access and all north/east/west/south gateways remain. Southern cells X8–9/Y14 and the2.5-unit stair opening X7.25…9.75/Z22.25 remain free of new high geometry. Stair meshes, movement and geological junction were not edited.

## Source, exports and integration

| Artifact | Path |
|---|---|
| Editable Blender master | `SourceAssets/Environment/BlueForwardPortal/BlueForwardPortal.blend` |
| Previous live Blender session backup | `SourceAssets/Environment/BlueForwardPortal/SessionBefore.blend` |
| Optimized GLB | `Assets/Levels/Environment/BlueForwardPortal/BlueForwardPortal.glb` |
| Visual wrapper | `Assets/Levels/Environment/BlueForwardPortal/BlueForwardPortal.tscn` |
| Reversible Blue gameplay-scene variant | `Assets/Levels/Environment/BlueForwardPortal/BlueForwardPortalGameplay.tscn` |
| Main integration | `Scenes/Battlefields/CliffsideArena/CliffsideArena.tscn`, Blue forward external-scene reference only plus floor visibilities |
| Baselines | `SourceAssets/Environment/BlueForwardPortal/Baseline/CliffsideArena.tscn`, `blue_forward.tscn`, `ProtectedHashes.json` |
| Records | `Construction.json`, `HiddenLegacyNodes.json`, `Provenance.json`, `Validation.json` in the same source directory |
| Repeatable tools | `Tools/PrepareBluePortal.py`, `BuildBluePortal.py`, `IntegrateBluePortal.py`, `VerifyBluePortal.gd`, `AuditBluePortal.py` |

Blender MCP constructed and exported exact project-authored geometry; no third-party mesh was needed for this fitted frame. The approved calibrated `Assets/Levels/Props/ModularStoneWall/ModularStoneWall_RuntimeColor.png` is reused with its existing production provenance. `Provenance.json` records its exact SHA256. Other materials use shared vertex tint. No new source pack was promoted, no original download was changed, and no paid generation/download/API credential was used.

Runtime after paired-arch refinement: **11,348 triangles, seven meshes/surfaces, seven shared materials**, **878,488-byte GLB**, no embedded images and **zero new texture maps**. Matte cool stone, restrained teal and static crystal/rune emission fit the established palette. No new lights, particles, animation, collision, navigation or gameplay scripts. This is an architectural prototype; the portal is represented physically with static energy accents, rather than a finished animated transfer effect.

The original `blue_forward.tscn` stays byte-identical. Its new variant preserves every original metadata node/property and hides only fourteen `Wall`/`Tower` visual children; one decorative `PortalArt` child is added. Its negative anchor offset converts the world-authored Blender export back into the unchanged fort instance's coordinates. Main-scene changes are one Blue external-scene path and34 additional Blue floor `Surface` visibility properties; all2,007 existing main-scene node blocks remain. Eight other footprint floors were already hidden. Original capture borders, arrival marks, labels and runtime ownership indicators remain.

Rollback: restore the main scene's Blue external-scene path to the original `blue_forward.tscn` and only the34 recorded floor visibility values. Preserve later unrelated edits. No accepted asset needs rebuilding. The dedicated prototype files can then be left unused. SourceAssets, GLBs, images/tools and captures follow the existing local ignore policy and need project-asset backup alongside Git; no commit was made.

## Godot review and focused correction

The first physical prototype was reviewed from the normal tactical camera and close views. The thick north crown crossed a capture-cell torso sightline in the reverse view. A focused readability refinement moved the crown to the north edge, reduced its depth and placed the main power crystal on its supporting pier. Intermediate versions were rejected by strict footprint/reverse-view checks; the final version passes both. The normal gameplay camera, authored geometry data and all earlier environments stayed unchanged during this correction.

Windows computer control inspected the final running Godot battlefield, including two in-memory opposing-unit visual placements in the court. Normal tactical screenshots retain the real camera/HUD at1280×720. Close, reverse and south-stair images use a1280×900 inspection viewport sharing the actual Godot world, lighting and meshes. The occupied screenshot is a **visual staging fixture**, not evidence of a contested capture action; gameplay capture/transfer behavior is independently checked by tests and the full smoke. No staged unit position is saved in the battlefield scene.

| View | Before | Final |
|---|---|---|
| Actual tactical camera/HUD | [before](../artifacts/blue_portal/before_tactical.png) | [final](../artifacts/blue_portal/after_tactical.png) |
| Actual camera, optional grid ON | [before](../artifacts/blue_portal/before_grid.png) | [final](../artifacts/blue_portal/after_grid.png) |
| Sanctum close-up | [before](../artifacts/blue_portal/before_close.png) | [final](../artifacts/blue_portal/after_close.png) |
| South entrance and stairs | [before](../artifacts/blue_portal/before_south_stairs.png) | [final](../artifacts/blue_portal/after_south_stairs.png) |
| Opposite angled view | [before](../artifacts/blue_portal/before_reverse.png) | [final](../artifacts/blue_portal/after_reverse.png) |
| Occupied court / selection rings | [before](../artifacts/blue_portal/before_occupied.png) | [final](../artifacts/blue_portal/after_occupied.png) |

## Validation

- **C# build passed:** zero warnings/errors (`artifacts/blue_portal/build.log`).
- **90 relevant tests passed**, zero failed/skipped,14seconds: authored scene, forward entrances, castle/home transfers, movement, grid independence and relocated-stair regressions (`tests.log`, `tests/blue_portal.trx`). No existing test or C# source was modified.
- **Complete final Cliffside smoke passed:**10 original fixtures, normal/free-testing modes, movement/combat/abilities, capture/transfer/ownership, scoring/VP/victory/timer, HUD/model targeting, camera/grid and authored round-trip (`final_smoke.log`). Its tile-picking suite includes **4,800 tile-center checks across eight mirrored camera orientations**.
- **Native gameplay export byte-identical** to the accepted foundation: **`B77CB74DCCE5B9DF8A1F888C11593FBDAEAE3AF214D28D461AD01D963FAE8758`**. The30×20 grid,86 blockers/514 walkable tiles, positions, elevations, footprint, capture/deployment/transfer regions, LOS and connections remain unchanged (`after_layout.json`).
- **28 walkable sanctum cells** retain floor support and no new obstruction below2.5units at standing centers. Original four gates and south stair threshold stay clear. All new vertices remain within the measured original footprint (`after_review.json`).
- **80 torso sightlines** covering all four capture cells and six transfer-arrival cells at eight tactical orbit angles clear the final new geometry. These are samples at the established camera height/radius, not proof for every arbitrary close debug camera.
- **2,832 protected original files unchanged**: Red forward, central objective/ground, Aether Spire, forest, lower ground, cliff/stair assets, characters, original sources, C# and tests. The only changed protected original file is the main scene, through the narrow changes described above. Variant metadata is independently compared against the original fort (`Validation.json`).
- GLB length/index counts and seven-surface import verified; **zero decorative collision/navigation**. Final runtime review has no errors. Headless editor import retains the previously documented dummy-texture/CanvasItem/ObjectDB shutdown diagnostics.

## Visual self-assessment and next decision

The open crystal-powered frame and circular rune court establish a transfer/capture sanctum, visibly distinct from Aether Spire's castle frontage. Removing crenellated walls exposes the playable floor and improves unit/selection readability. The southern route reads clearly as court→stair→lower lane. The remaining obstacle shrines keep the unchanged blocker footprint readable without restoring a continuous castle wall.

This is ready to review as the **Blue visual-language prototype**. A Red adaptation is technically straightforward after acceptance: use the same geometry/clearances and blocker identities with Red's muted copper/ember energy vocabulary. **Do not mirror it yet.** Review the shrine density and whether the physical gate needs a later, restrained activation effect first. Static emissive accents, repeated masonry and legacy runtime “FORT” naming remain prototype limitations; no controlled frame-time benchmark is claimed. No central-objective redesign or next stage has begun.
