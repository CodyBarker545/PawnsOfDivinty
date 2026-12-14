# Stage 3.0D.5B — Upper forest terrain and strategic vegetation

**Current revision:** [Dense strategic forest zones](Stage30D5BDenseForestRevision.md) supersedes the 44-tree scatter described below: ten mirrored woodland zones,192 trees,404 low props and extended silhouette coverage. The following records the initial delivery and its baseline checks.

Production implementation dated2026-11-17. Blender remains the terrain tool; the separate Terrain3D experiment is unchanged. The upper lane now has continuous refined grass/earth/moss ground and deterministic, passable tree pockets with contextual unit silhouettes. No surrounding world or subsequent stage was started.

## Inspected behavior and strategic design

Before modification, the authored upper forest contained **36 tree cells,50 bush cells and136 grass cells**, plus8 jungle/home-transition cells. All tree/bush cells were traversable at **one MOV**. **14 tree cells block sight;22 tree cells and all50 bush cells do not.** Six rock cells and four wall cells block movement; their existing sight flags are false. These are per-cell authored flags, not a universal tree/rock policy. All remain exactly unchanged.

The existing row3 east–west trail and seven forest-to-middle connections were verified in the scene and tests. The existing footprints already form competitively mirrored pockets. This stage deliberately retains them rather than moving gameplay terrain merely to fit decorative trees:

| Strategic pocket | Existing placement |
|---|---|
| Northern trail pockets | Rows0–2, above the row3 trail |
| Forward-fort groves | X7–9 /X20–22, rows4–7 |
| Ruins-brush rotations | X11–12 /X17–18, rows4–7 |
| Outer rotation pockets | X1–6 /X23–28, rows4–6 |

`ForestFootprint.json` records all86 cells, their tags, individual LOS flags and named zones. Native layout and tests verify X→29−X symmetry. Tree/bush gameplay cells remain authoritative; the visual placement JSON is a separate derived artifact. There are no cover, evasion, accuracy or ability bonuses. No movement, LOS, transfer, capture, scoring, castle or stair rule was changed.

## Ground construction

The new visual root replaces only the rendering of the previous connected ground. The original `UpperForestGround` instance is hidden for rollback; its source and runtime assets remain unchanged. Legacy per-tile surfaces and old greybox vegetation remain hidden, with their previous restoration records intact.

Blender MCP built one connected refined floor with **2,104 triangles**, retaining the previous world bounds/UV layout and southern join. Sparse sub-centimeter height variation is restricted to supporting vertices; every authored standing center remains **Y0.008**. The north/west/east outer outline varies outward by approximately0.1 units; the forest-to-middle boundary remains fixed at Z13.5. Small variations stay below movement outlines/grid geometry. Outer skirts replace the sides of hidden legacy floor blocks.

The unique2048×1024 color map reuses the accepted grass/earth palette and adds restrained soil at trunks, moss and irregular surface wear. The shared normal map remains subtle, with roughness0.96 and normal scale0.18. No per-tile mesh objects, new cliff geometry, Terrain3D production surface or4K runtime maps were added.

## Procedural vegetation and sources

Seed **30502** creates **44 trees and144 low props** within the86-cell forest mask:36 trees on the36 tree cells, eight smaller trees on mirrored bush connector cells,136 low plants, four tiny stones and four flattened dead-wood accents. Species, height, rotation and offset vary; no trunk is placed at a standing center. Tree axes are offset approximately0.63 units from those centers and remain inside their permitted cells. Canopies naturally overhang cell edges without defining gameplay occupancy.

The procedural rules preserve a clear row3 route, rotation corridors and castle access. Tactical footprints are mirrored; decorative species and orientation may differ. Regenerating placement changes appearance only. The underlying mask and movement/sight data are not inferred from meshes or collision.

Selected **Quaternius Stylized Nature MegaKit Standard** assets:

- `CommonTree_2`, `CommonTree_4`, `Pine_2` — three tree variants.
- `Bush_Common`, `Fern_1`, `Grass_Common_Short` — low understory.
- `DeadTree_1` — small flattened branch/dead-wood details.
- `Rock_Medium_1` — small decorative stones; original blocker rocks are untouched.

The bundled `SourceAssets/Environment/ThirdParty/Quaternius/StylizedNatureMegaKit/License_Standard.txt` explicitly supplies **CC0-1.0** permission. Existing license-manifest clearance was reviewed first. `Provenance.json` and `Construction.json` record selected model/bin/license/texture hashes. Original downloaded files remain unchanged. Existing Poly Haven ground clearance is inherited from the preserved upper-forest/central-ground provenance. No downloads or Meshy credits.

One focused Godot material correction replaced bright leaf greens, orange bark and red seasonal bushes with muted olive/forest-green leaves and subdued brown bark. Derived512px maps preserve the original alpha masks. The original source images are not overwritten. Editable Blender materials use the same graded maps. Initial bright screenshots are superseded by the final captures.

The runtime library has **eight shared meshes and11 material surfaces**. Eight MultiMesh batches instantiate the188 placements. Tree source meshes are reduced to roughly2,400 triangles per variant; the whole library contains10,126 unique source triangles. Instance-expanded vegetation is171,564 triangles before renderer LOD/culling; ground is2,104. Godot's imported mesh LOD and shadow meshes are enabled. MultiMeshes have80-unit visibility range; small understory/stone/dead-wood batches do not cast shadows, while trees do. Materials and textures are shared; foliage uses alpha masking, not a whole-forest transparency effect. There are no decorative collision or navigation nodes.

| Deliverable | Path |
|---|---|
| Editable linked Blender assembly | `SourceAssets/Environment/StrategicForest/StrategicUpperForest.blend` |
| Previous Blender session | Same folder: `SessionBefore.blend` |
| Forest footprint / placement rules | Same folder: `ForestFootprint.json`, `Placements.json`; runtime copies in the asset folder |
| Reusable combined scene | `Assets/Levels/Environment/StrategicForest/StrategicForest.tscn` |
| Ground scene/material/export | Same folder: `ForestGround.tscn`, `ForestGround.tres`, `ForestFloor.glb` |
| Shared vegetation export | Same folder: `ForestLibrary.glb` |
| MultiMesh distribution script | Same folder: `ForestVegetation.gd` |
| Ground maps / derived foliage maps | Same folder: `ForestColor.png`, `ForestNormal.png`, `Textures/` |
| Unit readability controller | `Scripts/Gameplay/Levels/ForestUnitReadability.cs` |
| Depth-aware silhouette shader | `Assets/Levels/Environment/StrategicForest/ForestSilhouette.gdshader` |
| Native developer review fixture | `Scripts/Gameplay/Levels/MobaBetaBattlefield.ForestReview.cs` |
| Domain regression tests | `Tests/PawnsOfDivinity.Tests/Levels/StrategicForestTests.cs` |

## Unit readability, picking and privacy

The controller applies an additional material pass to the **existing animated/skinned model geometry**, preserving pose and original materials. It follows the unit's rendered position during movement instead of prematurely highlighting its committed destination. It activates only on authored tree/bush cells in the upper forest.

The shader samples the same viewport's scene depth and reconstructs view-space depth, including Compatibility's OpenGL NDC conversion. Occluded body portions show a team-colored silhouette; visible portions receive only a restrained rim. Selected units receive stronger white-edged emphasis, and validated command targets receive stronger emphasis while retaining team identification. See [Godot's depth-texture reconstruction guidance](https://docs.godotengine.org/en/stable/tutorials/shaders/advanced_postprocessing.html).

The existing selection ring and `RuntimeAttackTarget` state drive emphasis. This does not choose targets or alter action eligibility. **`VisibleToObserver`, original model visibility and defeat state gate the overlay.** Observer-hidden models receive no forest overlay and retain the game's existing zero picking layer. Forest exit, defeat, removed model nodes and scene teardown restore previous overlay materials safely. The system does not independently compute or expand gameplay visibility.

Trees and low props have no picking/movement collision. The existing layer2 model proxies and real mouse/target handlers remain authoritative. Native tests click the friendly torso through foliage, target an adjacent enemy through foliage, verify selected/target HP widgets, suppress an observer-hidden enemy's model/highlight/picking and verify restoration. Silhouettes remain active in16 unit samples over eight tactical camera rotations. Tree geometry is never made permanently transparent.

## Actual Godot screenshots

All captures use the real CliffsideArena scene. Before captures load its exact task-start snapshot; cameras/fixture staging are changed only in memory. The explicit review resets its test match before staging so shader-startup stalls cannot expire its activation clock. No ordinary match invokes this review setup.

| Review | Capture |
|---|---|
| Full forest, grid OFF | [Final](../artifacts/stage30d5b/after_forest_off.png) · [Before](../artifacts/stage30d5b/before_forest_off.png) |
| Same view, grid ON | [Final](../artifacts/stage30d5b/after_forest_on.png) |
| Ground and vegetation detail | [Detail](../artifacts/stage30d5b/after_ground_detail.png) |
| Forest-to-middle / fort connector | [Connector](../artifacts/stage30d5b/after_connector.png) |
| Unit in trees, unselected | [Grove occupants](../artifacts/stage30d5b/after_unit_inside_trees.png) |
| Selected unit inside trees | [Selected](../artifacts/stage30d5b/after_selected_inside_trees.png) · [With HUD](../artifacts/stage30d5b/after_selected_hud.png) |
| Enemy target inside trees | [Target](../artifacts/stage30d5b/after_enemy_target_inside_trees.png) · [HP/target HUD](../artifacts/stage30d5b/after_target_hud.png) |
| Mirrored tactical pockets | [West](../artifacts/stage30d5b/after_west_forest.png) · [East](../artifacts/stage30d5b/after_east_forest.png) |
| Normal battlefield camera | [Final](../artifacts/stage30d5b/after_tactical.png) · [Before](../artifacts/stage30d5b/before_tactical.png) |

Final review shows connected ground, clear worn routes, distinct tree pockets, visible existing rock/wall blockers and preserved fort approaches. Selected/targeted models and HP information remain readable through the canopy. Decorative variation does not create asymmetric gameplay opportunities because the footprint and individual sight flags remain mirrored.

## Validation and performance

- C# build passes with zero errors. The retained Terrain3D generated bindings contribute85 existing warnings; one build also recorded a transient DLL-copy retry while a review process held the assembly, then completed successfully.
- **95 focused tests pass**, zero failed/skipped: the previous90 plus five new forest tests covering mixed sight flags, mirrored footprints and both-team tree/bush entry/occupancy at one MOV (`tests_final.log`, `tests/stage30d5b.trx`).
- Complete Cliffside smoke passes combat, movement, capture/transfers, scoring/VP/victory, timers, abilities, observer privacy, HUD/model picking, camera and normal/free-mode regressions (`smoke_final.log`).
- Native authored round-trip, stair previews and all **4,800 tile centers over eight camera orientations** pass (`layout.log`).
- Native G-key input, text-input suppression/rebinding, grid alignment, movement/selection/targeting indicator independence and camera controls pass (`grid_input.log`).
- Imported floor support passes all **240 forest centers**, with maximum deviation from Y0.008 about1.35×10⁻⁷ world units. All new forest presentation nodes are free of collision/navigation (`final_review.log`, `after_review.json`).
- Actual friendly model click, enemy target click, selected/target HP widgets, observer-hidden suppression, zero hidden picking layer and visibility restoration all pass in the staged grove. Existing full smoke separately exercises gameplay smoke/invisibility and privacy rules.
- Preservation audit verifies byte-identical authored gameplay export, all2,017 task-start nodes retained, only the old ground visual root hidden plus one new visual root, and435 protected original files unchanged. All27 recorded source model/material hashes pass. No existing gameplay/test source file was edited; the new presentation controller, explicit review partial and tests are separate additions (`SourceAssets/Environment/StrategicForest/Validation.json`).

Same normal tactical view, Compatibility/OpenGL on GTX1660Ti,1280×720,90 settling frames plus120 samples: median draw calls **641→664** (+23); rendered primitives **630,881→643,477** (+12,596); whole-view texture allocation **131,205,919→158,862,102 bytes**, approximately26.38MiB additional allocation. The before scene uses the same current mirrored castles and preserved upper ground without this stage's vegetation. Runtime imported LOD counts differ from the full source triangle count. These whole-view counters do not constitute an isolated target-hardware frame-time benchmark.

The native review also samples a same-view two-unit grove: **103 draw calls with silhouettes versus101 without** (+2), with60 frames sampled in each state. Its measured counters are retained in `after_review.json`. Only forest occupants incur these additional model passes. No expensive forest-wide alpha fading is used. The shared library GLB is1,774,264 bytes with eight512×512 embedded images; the ground export is189,316 bytes.

Final rendered/native validation is free of shader/runtime errors. Headless editor import can retain the project's existing shutdown resource diagnostics. Earlier superseded review attempts froze the whole arena's process mode and thereby removed picking bodies; the final review freezes only match processing. Tight review-only camera framing initially clipped HP anchors; the supported16-unit framing corrects that. The explicit match reset removes activation-clock sensitivity from the review. These were review-fixture corrections; ordinary movement, picking and HP rules were not modified.

## Rollback, limits and stopping point

Remove the `StrategicForest` visual root/ext-resource and restore only the original `UpperForestGround` root's visibility. Existing legacy vegetation remains hidden as before. The separate footprint/placement assets and source Blender file can be retained for later editing. Do not restore the entire task-start scene over subsequent work.

Known limits: source leaf-card shapes can alias or appear sparse at close zoom; canopy shadows are relatively crisp under unchanged arena lighting. Some small dead-wood/stone details disappear at normal tactical distance by design. Bulky character poses may warrant further trunk-offset refinement. The silhouette currently responds to any depth occluder while a unit is on a forest cell, including nearby architecture, not solely to foliage pixels. It always respects the game's observer visibility. It is a visibility aid, not a new gameplay LOS model. Broader human art acceptance and controlled GPU frame-time profiling remain future review work.

Reproduction tools: `PrepareStage30D5B.py`, `BuildStage30D5BMaps.py`, `BuildStage30D5BBlender.py`, `GradeStage30D5BFoliage.py`, `IntegrateStage30D5B.py`, `VerifyStage30D5B.gd`, `AuditStage30D5B.py`. Retain the saved graded Blender master when regenerating exports; the grade is derived from originals rather than repeatedly applied. Builders are not needed merely to verify the completed stage.

Binary assets, source/audit JSON, maps, Tools and screenshots follow the existing local ignore policy and require asset backup alongside Git. No commit, paid generation, full Terrain3D conversion, surrounding-world construction or later production stage was started. **Stopped after Stage3.0D.5B.**
