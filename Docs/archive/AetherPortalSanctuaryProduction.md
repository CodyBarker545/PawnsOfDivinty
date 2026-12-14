# Aether Spire portal sanctuary — whole-environment production pass

In progress. Blue forward area only; no Red conversion or central objective redesign. Gameplay remains authoritative. The paired primitive prototype is preserved for rollback under `SourceAssets/Environment/AetherPortalSanctuary/Baseline/`, including its editable source, runtime GLB/wrapper/materials and main scene. Current native gameplay baseline hash: `B77CB74DCCE5B9DF8A1F888C11593FBDAEAE3AF214D28D461AD01D963FAE8758`.

## Reference and generation

Original user art: `References/OriginalConcept.png` in the source directory. A single-object, neutral-background derivative is saved as `References/GenerationReference.png`. Built-in imagegen prepared this derivative; the exact reference-preparation prompt is recorded in `References/ReferencePreparationPrompt.txt`. The derivative is artistic input, not dimensionally validated geometry. No disconnected poster panels were passed as purported multi-camera images.

One whole-architectural-model candidate submitted: **Meshy task `01a1e696-afbf-7029-a531-7b91b9bfc2b2`**. Meshy confirms **30 credits consumed**. `meshy-7.1`, standard geometry, triangle remesh target60,000faces, original pre-remesh output retained, Meshy7 texture model,2K PBR maps, GLB. No Ultra surcharge or subsequent paid remesh/retexture request. Task status, exact request options, production/texture prompts and original output references are recorded in `Meshy/GenerationProposal.json`, `Task.json`, `GenerationLedger.json` and `ProductionPrompt.txt`.

The configured Blender add-on provider reads its credential from preferences; no credential was printed, copied into project files or modified. An initial scene-field-only check did not see that preference; the actual provider was verified ready before submission. Generation used the official image-to-3D endpoint through that configured provider, with explicit request options rather than undocumented defaults.

API evidence checked on2026-11-16: [Image to3D request/options](https://docs.meshy.ai/en/api/image-to-3d), [Multi-image requirements](https://docs.meshy.ai/en/api/multi-image-to-3d), [current credit pricing](https://docs.meshy.ai/en/api/pricing). One source image was chosen; multi-image requires actual consistent views of one object. Image-to3D geometry is image-conditioned; its separate text field guides texture, not exact architectural dimensions.

## Measured gameplay constraints

World X4.75…12.25/Z13.5…22.25: **7.5×8.75units**, cells X6–11/Y8–14. Instance anchor X5.375,Y0,Z14.125, identity basis. Capture cells X8–9/Y10–11; six transfer arrivals X7–9/Y12–13. Four entrances remain north X8–9/Y8, south X8–9/Y14, west X6/Y10–11 and east X11/Y10–11. South gate descends into unchanged X8–9/Y15–16 stairs.

Each gate retains two adjacent walkable cells and a minimum **2.5-unit** clear passage. The visual target is **3.15units** where support placement permits, accounting for observed visual extents plus a margin. Existing model tops are approximately1.65units; target open height at least2.5units, subject to final animation-envelope verification. The widest initial-pose mesh AABB axis is1.705units, including extended model geometry. Runtime character boxes are **picking-only**, layer2/mask0, not solid movement collision. No decorative physical blockers will be added. These AABBs do not by themselves prove two-character traversal or animation clearance.

`Preflight.json` records all unit bounds, exact entrance bands, zones and source transform. `artifacts/aether_portal_production/baseline_tactical.png` is the actual Godot pre-generation view. The initial C# build passed with zero warnings/errors. New artwork is not yet integrated or validated; final import, floor/arch corrections, all four two-character bidirectional traversal tests and visual captures are still required.
