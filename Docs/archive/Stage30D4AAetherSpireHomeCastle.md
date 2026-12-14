# Stage 3.0D.4A — Aether Spire home castle and market district

Completed 2026-11-16; stopped for user visual review. Blue now deploys in the stone forecourt of a substantial off-grid castle district: arched frontage, two flanking towers, three taller skyline towers, layered great hall, two elevated galleries, four merchant houses, a covered arcade and four market stalls. No next stage or paid generation started.

## Layout and reference

Reviewed `References/CliffsideArenaConcept.png`, including the lower-left alternate Aether Spire view. Broad frontage, slender towers, teal roofs, arches, elevated galleries and layered masonry follow that composition, adapted to the project's muted stone/teal palette. Existing scene lighting is unchanged.

The [measured plan](Stage30D4ALayoutPlan.md) precedes construction. World X runs Blue→Red and Z runs forest→lower lane. The30×20 board remains at1.25 spacing: bounds X−2.75…34.75,Z3.5…28.5. Blue's original home footprint is X0–3/Y7–13, world X−2.75…2.25,Z12.25…21.0. The five original fixtures remain on X0.375,Z14.125/15.375/16.625/17.875/19.125; standing elevation remains0.

| Component | Final placement |
|---|---|
| Playable forecourt | X−2.75…2.25,Z12.25…21.0; stone surface Y0.008…0.012 |
| Transfer emblem | Center X−0.875,Z16.625, top Y0.016; aligned with the existing three-cell origin strip |
| Gameplay transfer origins | X−0.875,Z15.375/16.625/17.875, unchanged |
| Gameplay arrivals | X1.625, same three Z values, unchanged |
| Gateway | Center X−3.65,Z17; opening width3.25,height3.9, depth1.3; east/west visual street |
| Flanking towers | X−4.85,Z11.0/22.25; stone heights5.7/6.2 plus2.0 roof |
| Market | Four stalls near(−6.7,14.25),(−9.8,14.4),(−7.4,19.5),(−11.1,19.5); clear central street |
| Merchant houses | Around X−9…−14.3,Z10.7…22.2; covered north arcade and west delivery pockets |
| Great hall | Center X−15.8,Z16.5, stone height6.0; roof and balcony layers |
| Skyline towers | (−16.8,10.2),(−17,22.5),(−17.2,16.5); tallest tipY13.45 |
| Complete new art bounds | X−18.725…2.25,Y−1.5…13.45,Z8.775…24.425 |

The majority of the district extends west of the tactical grid. Its plinth visually supports the market and castle; off-grid streets imply greater depth. The arch does **not** create a new tactical route or playable cell. New high geometry in the playable forecourt is limited to low visual replacements at the four existing blocked home-wall positions. No Blue unit, hub, destination, tactical parent or elevation was moved.

## Sources, licenses and materials

Seven unique bundled-CC0 models are selectively reused as26 restyled instances, combined into material/group batches. Original third-party files remain unchanged; neither pack was imported wholesale into runtime.

| Source | Selected models | Use |
|---|---|---|
| Kenney Castle Kit2.0, `SourceAssets/Environment/ThirdParty/Kenney/CastleKit/Models/GLB format/` | `wall-half-modular.glb`, `tower-square-arch.glb`, `tower-square-roof.glb` | Eight curtain-wall modules and two raised roofed galleries |
| KayKit Dungeon1.1, `SourceAssets/Environment/ThirdParty/KayKit/DungeonPack/KayKit_Dungeon_Pack_1.1_FREE/Assets/gltf/` | `table_long.gltf`, `barrel_large.gltf`, `crates_stacked.gltf`, `banner_blue.gltf` | Four counters, four barrel/crate delivery groups, two frontage banners |
| Existing calibrated project masonry | `Assets/Levels/Props/ModularStoneWall/ModularStoneWall_RuntimeColor.png` | Shared weathered stone map; existing material-production provenance applies |
| New project-authored Blender geometry | Forecourt, emblem, arch, five towers, buttresses, great hall, houses, canopies, signs, lantern shells, balcony/roof details | Deterministic construction fitted to measured world coordinates |

Kenney's original `CastleKit/License.txt` and KayKit's original `KayKit_Dungeon_Pack_1.1_FREE/License.txt` both explicitly state CC0 and allow commercial use. `Provenance.json` records the selected original-model SHA256 values and license-document hashes. Existing ruins-pack/other-source holds were not changed. No new downloads, Meshy jobs, credits or credentials were used.

Ten shared materials: Stone, Trim, Roof, Wood, Iron, Cloth, Dark, Brass, Glow and Paving. Broad stone uses the existing calibrated color map; other materials use restrained per-face vertex tint. Roughness0.90; iron/brass have limited metallic0.25. Teal stays muted, timber dark and trim aged grey. Lantern/emblem accents are subtle; no new lights. There are **zero new texture maps**, zero images embedded in the GLB and no imported4K texture dependencies.

One focused visual correction followed the first Godot review: bright trim and paving were muted, broad moss/staining variation and slightly irregular paver edges were added, and QA framing was widened. The runtime gameplay camera and lighting were preserved. Earlier cloth duplicate-backface export warnings were cleaned; the final export is valid.

## Editable source, runtime export and reversible integration

| Artifact | Path |
|---|---|
| Editable Blender master | `SourceAssets/Environment/AetherSpire/AetherSpire.blend` |
| Previous live Blender session backup | `SourceAssets/Environment/AetherSpire/SessionBefore.blend` |
| Measurements/source instances/statistics | `SourceAssets/Environment/AetherSpire/Construction.json` |
| Source licenses/hashes and scope audit | `SourceAssets/Environment/AetherSpire/Provenance.json`, `Validation.json` |
| Preserved current-stage baseline | `SourceAssets/Environment/AetherSpire/Baseline/CliffsideArena.tscn`, `ProtectedHashes.json` |
| Optimized runtime GLB | `Assets/Levels/Environment/AetherSpire/AetherSpire.glb` |
| Dedicated removable environment scene | `Assets/Levels/Environment/AetherSpire/AetherSpire.tscn` |
| Shared material resources | `Assets/Levels/Environment/AetherSpire/*.tres` |

The GLB is **2,900,216bytes**, **28,728triangles**, **57mesh/surface batches**, **10shared materials**. Source geometry is grouped for editing; repeated pack parts are combined per material/group rather than retained as26 separate imported scenes. No collision, navigation, new gameplay script, character change or grid expansion is present. This is a first complete district composition; no FPS guarantee or controlled frame-time benchmark is claimed.

Integration adds one `AetherSpire` root/ext-resource in `CliffsideArena.tscn`. All1,998 original node blocks remain. Only36 original visual visibility properties change:26 Blue home floor surfaces, four Blue crown decorations and six old gateway/foundation parts. Two additional home floor surfaces were already hidden and remain so. Eight inherited home-wall mesh overrides hide the old block/battlement visuals; their gameplay parents and blocker flags remain intact. Original visuals and the current-stage baseline are preserved for rollback.

Rollback: remove the new root/ext-resource and eight added inherited-mesh visibility overrides, then restore only the36 recorded visibility properties from `HiddenLegacyNodes.json`/baseline. Preserve later unrelated edits. No original environment export needs rebuilding. Local tools: `PrepareStage30D4A.py`, `BuildStage30D4A.py`, `RefineStage30D4A.py`, `IntegrateStage30D4A.py`, `VerifyStage30D4A.gd`, `AuditStage30D4A.py`. The refinement applies once after a fresh build; do not repeatedly grade an already refined master.

## Visual results and screenshots

Blender MCP created/inspected/saved/exported the master. Windows computer control inspected the actual running Godot battlefield. The normal gameplay captures preserve the real tactical camera and HUD at1280×720. The five full-height detail captures use an inspection camera in a1280×900 viewport sharing that same live Godot world, lighting, units and environment; no Blender render is presented as gameplay evidence.

| Review view | Before | Final |
|---|---|---|
| Full Aether Spire, angled | [before](../artifacts/stage30d4a/before_district_angled.png) | [final](../artifacts/stage30d4a/after_district_angled.png) |
| Normal tactical camera/HUD | [before](../artifacts/stage30d4a/before_normal_tactical.png) | [final](../artifacts/stage30d4a/after_normal_tactical.png) |
| Normal camera, grid ON | [before](../artifacts/stage30d4a/before_normal_grid.png) | [final](../artifacts/stage30d4a/after_normal_grid.png) |
| Blue forecourt tactical detail | [before](../artifacts/stage30d4a/before_blue_tactical.png) | [final](../artifacts/stage30d4a/after_blue_tactical.png) |
| Castle gate | [before](../artifacts/stage30d4a/before_castle_gate.png) | [final](../artifacts/stage30d4a/after_castle_gate.png) |
| Market street composition | [before](../artifacts/stage30d4a/before_market.png) | [final](../artifacts/stage30d4a/after_market.png) |
| Full battlefield | [before](../artifacts/stage30d4a/before_full_battlefield.png) | [final](../artifacts/stage30d4a/after_full_battlefield.png) |

All five units and Blue ownership markers remain visible. The skyline and front towers are readable from gameplay view; the deepest western structures intentionally extend beyond the default frame and are shown in the angled/full-field inspection images. The stalls face a deliberate street, with supplies in unloading pockets; they are static scenery. The central terrain, Red base, forward forts, forest, lower terrace and relocated stairs retain their original assets/nodes.

## Validation

- C# solution build: **passed,0warnings/0errors** (`artifacts/stage30d4a/build_final.log`). The initial restricted-toolchain attempt failed without compiler diagnostics; the authorized normal-runtime build passed.
- Relevant authored-scene/home/castle-transfer/movement/grid/stair tests: **90passed,0failed,0skipped**,13seconds (`tests.log`, `tests/stage30d4a.trx`).
- Complete Cliffside smoke: **passed**, including authored round-trip,10original fixtures, movement/combat, castles/transfers, VP/scoring/victory/timer, abilities, HUD, model targeting, camera/grid toggle and normal/free-testing behavior (`smoke.log`).
- Native tile picking: **4,800tile-center checks at eight mirrored camera orientations passed**, including the new district in the loaded scene (`smoke.log`).
- Native gameplay export: **byte-identical** to Stage3.0D.3; SHA256 **`B77CB74DCCE5B9DF8A1F888C11593FBDAEAE3AF214D28D461AD01D963FAE8758`**. Board remains30×20 with86blocked/514walkable cells. Home remains transfer-capable and non-capturable; all authored coordinate/elevation/route data is unchanged.
- New-geometry inspection: **24walkable home centers** retain support at Y0.008…0.016, below original selection/team/grid cues. The four authored wall-blocker centers are excluded correctly using authored blocker metadata, not terrain-tile flags. No decorative collision/navigation nodes.
- Blue-unit occlusion: **five unit torso sightlines at eight45° tactical rotations**, all clear of new geometry at the existing camera's24-unit height/32-unit orbit radius. This is sampled visibility evidence, not proof for every arbitrary debug camera.
- Scope/provenance audit: **2,811protected files unchanged**, including original third-party sources, gameplay/test code, characters and prior environment assets. The only changed protected original file is the main scene, with the narrow visual changes described above. GLB length/accessors/source hashes verified (`Validation.json`).
- Final runtime review is clean. Headless editor import retains the previously documented dummy-texture/CanvasItem/ObjectDB shutdown diagnostics; these are distinct from gameplay failures.

## Known remaining deficiencies

The composition is intentionally compact: no interiors, NPC merchants, cloth animation, dynamic lantern lights or distant landscape beyond the foundation. Roof planes are simple and a few surfaces show repeated masonry; detail is tuned for tactical viewing. The old greybox forest/forward-fort/Red-base contrast remains outside this stage. Castle shadows cross part of its forecourt, with all five units still readable. Deep western scenery is clipped by the unchanged default whole-board frame; inspection views show its full extent. User art acceptance and controlled frame-time profiling remain pending.

SourceAssets, GLBs, images, tools and captures follow the project's existing local ignore policy; back them up alongside Git. No commit was made. **Stop here: Stage3.0D.4A only.**
