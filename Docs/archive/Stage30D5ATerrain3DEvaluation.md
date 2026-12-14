# Stage 3.0D.5A — Terrain3D installation and upper forest evaluation

**Complete: Terrain3D 1.1.0 installed and tested; isolated prototype ready for review. The live battlefield is unchanged.** Recommendation: retain the connected Blender ground in production for now. Terrain3D offers a better interactive painting/sculpting workflow, but this small lane does not yet justify a full runtime conversion.

## Installation and compatibility

The task-start addon was enabled **Terrain3D 1.0.2**. A native Godot probe loaded it successfully. The user-preferred **1.1.0 stable** release was then selected because its [official release requirements](https://github.com/TokisanGames/Terrain3D/releases/tag/v1.1.0-stable) explicitly cover Godot 4.5–4.8+. The [official platform guide](https://terrain3d.readthedocs.io/en/1.1/docs/platforms.html) confirms Windows and Compatibility/OpenGLES support. Actual tests used the existing **Godot 4.7.2 .NET, Compatibility/OpenGL, GTX1660Ti** setup. No renderer migration was needed.

Downloaded only the official `Terrain3D_v1.1.0-stable.zip` release asset. Its SHA256 matches the digest published by GitHub's release API:

`51b78bc758f5759cbc8eaaab14e5cf4e8661717e265fdd760f5abf945f15b243`

Following the [official upgrade procedure](https://terrain3d.readthedocs.io/en/1.1/docs/installation.html), Godot was closed, the **complete 168-file old addon** moved to a verified backup, and the new **199-file addon directory** extracted into `addons/terrain_3d`. It was not overlaid onto old files. The existing demo folder was not replaced. Existing plugin enablement remains in `project.godot`. Both plugin metadata and the loaded native extension report **1.1.0**. Terrain3D's MIT license is included in the release.

| Evidence / backup | Location |
|---|---|
| Official release metadata/archive | `artifacts/stage30d5a/release.json`, `Terrain3D_v1.1.0-stable.zip` |
| Installation file hashes | `SourceAssets/Environment/Terrain3DEvaluation/Installation.json` |
| Complete previous addon | `SourceAssets/Environment/Terrain3DEvaluation/Baseline/addons/terrain_3d/` |
| Task-start protected hashes | Same baseline folder: `ProtectedHashes.json`, `OldAddonHashes.json` |
| Native API/version probes | `artifacts/stage30d5a/probe_old.json`, `probe_new.json`, associated logs |

### Local editor compatibility guard

The official editor script assumes that the active 3D camera's parent is a `SubViewport`. In Godot 4.7.2's **scene-camera Preview**, that parent is the edited `Node3D`, producing a typed-assignment error at `editor_plugin.gd:199`. This was reproduced during UI testing.

One small guard in `addons/terrain_3d/src/editor_plugin.gd` now passes those scene-camera events back to Godot. **Paint/sculpt in the normal editor viewport; use scene-camera Preview for viewing.** The normal paint/sculpt paths are unchanged. A fresh editor session confirmed the preview no longer produces script errors. The pristine upstream script is retained as `SourceAssets/Environment/Terrain3DEvaluation/UpstreamEditorPlugin1.1.gd`.

The scope audit verifies that this is the **only modified file among the installed official addon files**. All other shipped file hashes, including native binaries, match the verified archive. No unrelated addon or Meshy asset was installed/generated. A future addon update must review this local guard before replacing it.

The incoming official release contains trailing whitespace flagged by a whole-repository `git diff --check`. It was retained to preserve upstream file hashes; project-authored documentation/scene changes pass their scoped whitespace check.

## Isolated editable prototype

Open **`Scenes/Development/Terrain3DUpperForestTest.tscn`**. It contains Terrain3D, light/environment, an inspection camera and a lane framing marker. It does not instance or modify CliffsideArena.

The painted example is **37.5 ×10 world units**, matching the upper forest's footprint. Test bounds are **X8…45.5 / Z8…18**, translated from the authored forest by **(+10.75,0,+4.5)** so the example fits in one nonnegative Terrain3D region. This is an isolated editing convenience, not a change to tactical coordinates. It uses **one 256×256 region at 0.25-unit vertex spacing**: five vertex intervals per 1.25-unit gameplay tile. The allocated region covers64×64 units; holes conceal the unused area. Navigation bits are clear, world background is disabled and **collision mode is explicitly Disabled**.

Three terrain assets provide grass, forest earth and moss. World-space control-map masks create a curving east–west trail, seven branches, irregular edge wear and restrained moss patches. The seed map is generated deterministically through Terrain3D's import API and remains directly paintable in Godot. It is not a Blender-exported ground mesh. Initial overly sharp blending was corrected with `blend_sharpness =0.0`; final images supersede the first preview.

Subtle height variation reaches approximately **Y0.06884**. Small flat support discs around all240 reference cell centers retain **Y0.008**. This demonstrates that visual sculpting can coexist with authored standing heights, but does not automatically constrain future freehand strokes. A production workflow would need protected support masks or a validation step after every sculpt pass.

| Resource | Location |
|---|---|
| Editable test scene | `Scenes/Development/Terrain3DUpperForestTest.tscn` |
| Saved terrain region | `Assets/Development/Terrain3DUpperForest/Data/terrain3d_00_00.res` |
| Shared terrain material / asset list | `Assets/Development/Terrain3DUpperForest/ForestMaterial.tres`, `ForestAssets.tres` |
| Individual texture resources | Same folder: `Grass.tres`, `Earth.tres`, `Moss.tres` |
| Runtime packed maps | Same folder: `Grass/Earth/Moss` + `AlbedoHeight.png` / `NormalRoughness.png` |
| Construction / evaluation measurements | `artifacts/stage30d5a/construction.json`, `review.json` |
| Source and preservation records | `SourceAssets/Environment/Terrain3DEvaluation/MaterialProvenance.json`, `Validation.json` |

### Materials and source preservation

Reused the three already-cleared Poly Haven diffuse maps: **Forest Ground01**, **Stony Dirt Path** and **Mossy Rock**. Exact hashes match the existing central-ground provenance and scoped CC0 clearance. Originals remain unchanged. The source paths, publisher/license evidence and reused hashes are recorded in `MaterialProvenance.json`; no new license scope was inferred for other packs.

Six **1024×1024** runtime maps follow [Terrain3D's documented packing](https://terrain3d.readthedocs.io/en/1.1/docs/texture_prep.html): albedo RGB with height in alpha, restrained derived OpenGL normals RGB with roughness in alpha. AO is disabled; normal depth0.25, texture UV scale0.4, restrained detiling, matte roughness near0.93–0.96. PNG imports use mipmaps, VRAM compression/HQ, normal-map conversion disabled and no alpha-border rewriting. Source4K normals/EXRs are not runtime dependencies. The six PNGs total **5,134,917 bytes**; the saved region is **210,449 bytes**.

## Editor painting and sculpting review

Windows computer control opened the actual test scene, selected Terrain3D and verified the **1.1.0 inspector, texture dock, paint tool and sculpt tool**. An Earth stroke changed the terrain immediately in the normal 3D editor viewport. A Raise stroke also changed the test terrain. Both operations were undone; the editor returned to an unmodified scene state. Trial captures are retained separately from the saved prototype. No responsiveness latency benchmark was performed; observed interaction was usable with these small strokes.

To edit: select `EditableLaneBounds_37m50_by_10m`, focus the 3D viewport and press **F** to frame the lane; select Terrain3D; choose **Paint Texture (B)** or **Raise (R)** and a small brush. The texture dock exposes Grass, Earth and Moss. Scene-camera Preview is view-only with the local guard. The standard free editor camera is required for brushing and correct clipmap targeting.

The editor's camera-following clipmap can initially show the small lane coarsely when the free editor camera remains at the world origin, even while a separate scene camera previews the lane. Framing the lane in the normal editing viewport resolves that mismatch. This is a meaningful workflow constraint at this battlefield scale, not a change to the tactical grid.

## Screenshots and visual assessment

All terrain captures are actual Godot renders, not Blender renders. Runtime images use the isolated scene at1280×720; UI captures show the real editor.

| Required view | Capture |
|---|---|
| Terrain3D grass and dirt overview | [Overview](../artifacts/stage30d5a/terrain_overview.png) |
| Painted forest path | [Path](../artifacts/stage30d5a/painted_path.png) |
| Close material blending | [Detail](../artifacts/stage30d5a/material_blending.png) |
| Angled overview | [Angled](../artifacts/stage30d5a/angled_overview.png) |
| Reference30×8 grid over terrain | [Grid alignment](../artifacts/stage30d5a/grid_alignment.png) |
| Actual editor paint trial | [Earth stroke](../artifacts/stage30d5a/editor_paint_trial.png) |
| Actual editor sculpt trial | [Raise stroke](../artifacts/stage30d5a/editor_sculpt_trial.png) |
| Tools after undo | [Editor tools](../artifacts/stage30d5a/editor_tools.png) |
| Camera Preview input guard | [Verified](../artifacts/stage30d5a/editor_guard_verified.png) |
| Existing Blender ground in the same isolated view | [Reference](../artifacts/stage30d5a/blender_reference.png) |

The final example displays continuous dark green/earth surfaces and blended paths without gameplay-tile color seams. Small-scale texture variation remains visible in close-ups; moss is intentionally understated. Height relief is restrained. This is a material/editing proof, not final forest art: branch layout is still conspicuously organized, the cut-out perimeter is rectangular and camera/LOD changes can affect boundary fidelity. No castle/cliff interfaces or vegetation replacement were attempted.

## Validation and measured render cost

- **Native extension:** 1.1.0 loads successfully; renderer remains `gl_compatibility`.
- **C# build:** passed, zero errors. The new official generated C# bindings produce **85 compiler warnings**, mainly nullable/obsolete-wrapper diagnostics. They remain unmodified vendor code; existing gameplay code and project compile settings are unchanged (`build_initial.log`).
- **90 focused tests:** all passed, zero failed/skipped (`tests.log`, `tests/stage30d5a.trx`).
- **Complete Cliffside smoke:** passed movement/combat, castle capture/transfers, scoring/VP/victory, timers, abilities, HUD/model targeting, normal/free mode and camera/grid regression (`smoke.log`).
- **Native authored round-trip/stairs/picking:** pass, including all4,800 tile centers across eight camera orientations (`layout.log`).
- **G-key native input:** pass after exact project-settings restoration; binding, text-input suppression, rebind, movement/selection/targeting and camera behavior retained (`grid_input.log`).
- **Terrain reference support:** all240 centers match Y0.008; maximum numeric error approximately3.8×10⁻¹⁰. All remain non-hole and non-navigable; collision mode0; no decorative collision/navigation nodes (`final_review.log`).
- **Preservation:** all436 task-start protected files retain hashes, including the live battlefield, gameplay/test code, prior environment exports/maps and `project.godot`. Native layout JSON is byte-identical to the pre-existing Red-mirror export: `b77cb74dcce5b9df8a1f888c11593fbdaeae3af214d28d461ad01d963fae8758` (`Validation.json`). The old addon backup and source material hashes also pass.

In a same-camera isolated scene, after90 settling frames and120 sampled frames, Terrain3D reports **55 median draw calls /74,896 rendered primitives**, versus **1 draw call /278 rendered primitives** for the existing connected Blender terrain. The latter is renderer-selected LOD; its source asset still contains2,104 triangles. Terrain3D reports approximately **25.4MB of engine texture allocation**, including test-scene defaults. These are render counters, not a controlled GPU/frame-time benchmark: the editor and other apps were running, and background throttling/driver state were not isolated. The measured process-time monitor is retained in `review.json` but should not be treated as a target-hardware FPS guarantee.

Final rendered terrain validation is free of runtime/script errors. The corrected editor loads and handles preview input without extension/script errors; closing it still emits two `!is_inside_tree()` transform diagnostics during teardown. Its existing nested-prototype-project warning also remains. Earlier superseded setup logs retain: the renamed texture API attempt, a pre-correction default-collision import, a saved-assets CPU-unloading assertion and headless material-storage warnings. These do not describe the final saved scene. Terrain3D's low-height-import advisory is expected for an intentionally sub-decimeter test surface; its suggestion to multiply heights hundreds of times was deliberately not followed.

The editor automatically expanded the project's G-key input-event serialization. That formatting-only change was restored to **the exact task-start bytes**, then the native G-key check rerun. The live scene and renderer were never edited during this evaluation.

## Adoption recommendation and stopping point

**Keep Terrain3D installed for isolated authoring experiments; keep the existing Blender terrain in the live upper forest.** Painting and undo are clearly more direct in Godot, and0.25-unit sample spacing is sufficient for these small routes. However, the current mesh already gives continuous ground with far lower measured render cost, precise perimeter/castle seams and predictable flat support surfaces. The prototype demonstrates editing convenience, not a sufficient visual or performance improvement to justify conversion now.

Before any separately authorized adoption ticket: compare optimized clipmap size/LOD/target settings, prove perimeter fidelity at every gameplay zoom, constrain unit-support heights, verify grid clearance after sculpting and repeat full-field profiling. Terrain3D collision/navigation must stay disabled and the30×20 authored data must remain authoritative. Do not replace gameplay elevation with a sampled heightmap or rework transfer/capture logic.

Local reproducible tools are `InstallStage30D5ATerrain3D.py`, `ProbeTerrain3D.gd`, `PrepareStage30D5AMaterials.py`, `BuildStage30D5ATest.gd`, `VerifyStage30D5ATerrain.gd`, `RestoreStage30D5AProjectSettings.py` and `AuditStage30D5A.py`. The installer refuses to overwrite an existing backup. Rebuilding the prototype replaces only its isolated generated scene/data, so preserve later hand-painted work before rebuilding.

Rollback the addon by closing Godot, moving the1.1.0 directory aside and restoring the backed-up1.0.2 directory; preserve any later addon work. Removing the test scene and its dedicated asset directory removes the experiment without touching battlefield terrain. Binary/maps/data, Tools, captures and SourceAssets follow the existing local ignore policy and need asset backup alongside Git. No commit, Meshy generation, live terrain conversion or subsequent stage was started.
