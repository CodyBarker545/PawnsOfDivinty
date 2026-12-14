# Mirrored Red home castle and forward portal

Completed 2026-11-16 at the user's request to match the right side to the left using flipped assets and red accents.

The right home district now mirrors the existing Aether Spire castle, towers, gate, market, forecourt and plinth. The right forward fort mirrors the existing two-arch portal sanctum and compass court. Red roofs, cloth, forecourt crystals and ritual markings distinguish the faction while masonry, timber, bronze, foundations and architecture reuse the accepted left-side assets.

## Asset reuse and integration

No modeling, generation, new GLBs, new texture maps or paid credits. Both visual scenes reference the **original GLBs and textures directly**. Godot verification confirms that all 84 corresponding mesh instances use the exact same mesh resources and that all 86,137 vertex positions satisfy **world X → 32 − X**, with Y/Z unchanged. This adds 38,458 instance-expanded triangles (28,728 home +9,730 portal), sharing the existing mesh storage.

Only imported visual children receive negative-X reflection and translation. Authoritative gameplay parents retain identity bases and original coordinates. This avoids reflecting tactical offsets, gate roles, movement blockers or capture/transfer definitions.

| Artifact | Path |
|---|---|
| Red home visual scene | `Assets/Levels/Environment/RedMirrored/RedCitadel.tscn` |
| Red portal visual scene | `Assets/Levels/Environment/RedMirrored/RedPortal.tscn` |
| Red forward gameplay wrapper | `Assets/Levels/Environment/RedMirrored/RedForwardGameplay.tscn` |
| Red materials | Same folder: `Roof.tres`, `Cloth.tres`, `Glow.tres`, `Floor.tres` |
| Accent shaders | Same folder: `RedVertexTint.gdshader`, `RedCompass.gdshader` |
| Red portal visual cutaway | Same folder: `RedArchReadability.gd` |
| Original editable home source | `SourceAssets/Environment/AetherSpire/AetherSpire.blend` |
| Original editable portal source | `SourceAssets/Environment/PortalReconstruction/PortalReconstruction.blend` |
| Task-start baseline and restoration records | `SourceAssets/Environment/RedMirrored/Baseline/`, `HiddenLegacyNodes.json` |
| Construction/audit evidence | Same source folder: `Construction.json`, `Validation.json` |
| Integration/review/audit tools | `Tools/MirrorRedEnvironment.py`, `UpdateRedMirrorTint.py`, `VerifyRedMirror.gd`, `AuditRedMirror.py` |

The new `.tscn` and material/shader files are the editable Red variant; geometry continues to be edited in the existing Blender masters. No original source or runtime asset was modified. Existing Kenney/KayKit/project-masonry provenance and licensing are inherited unchanged from [the home report](Stage30D4AAetherSpireHomeCastle.md) and [the portal report](BluePortalModularReconstruction.md).

The vertex tint shader preserves the source roof/cloth face variation and remaps it to muted red. It explicitly converts linear glTF colors for the Compatibility renderer, correcting the initially too-dark red roof preview. The compass shader recolors only cyan portions of the existing ritual texture, preserving gold and masonry. No texture copy is needed. Original non-faction materials remain shared. The portal cutaway inherits the existing Blue controller and scopes actor detection to the reflected Red courtyard; it changes rendering only, never gameplay LOS or blockers.

The arena adds one RedCitadel visual root and eight inherited home-mesh visibility overrides. Its existing Red forward resource points to a new wrapper that retains every original authoritative node/property. **70 existing arena visuals** and **18 forward wall/tower/sill children** are reversibly hidden. All **2,008 task-start arena node blocks** and all original Red-forward node blocks remain. Legacy assets are preserved. Upper forest vegetation remains hidden, and its completed ground and all other prior environment files retain hashes.

## Validation

- C# build passed: zero warnings/errors (`artifacts/red_mirrored/build.log`).
- 90 focused forest, competitive-route, objective, stair and tactical-grid tests passed, zero failed/skipped (`tests.log`, `tests/red_mirrored.trx`).
- Complete Cliffside smoke passed: movement/combat, captures, castle transfers, scoring/victory/timer, abilities/occupancy, HUD/model targeting, normal/free mode and camera/grid (`smoke.log`).
- Native authored round-trip, stair previews and 4,800 tile-center picking checks at eight camera orientations passed (`layout.log`).
- Imported mirror checks: 84 shared mesh instances, 86,137 reflected vertices; no decorative collision/navigation. All 52 Red walkable standing centers pass (24 home, 28 forward). Portal overhead at the four north/south gate standing cells is approximately 2.95 units; four two-meter head sweeps pass.
- 80 portal torso sightlines at eight camera orientations pass with the reused cutaway. All five Red home units have unobstructed torso sightlines in each of the eight sampled views.
- Preservation audit passes: 424 protected existing files unchanged; arena changes restricted to recorded visual visibility, the new visual root/overrides and the Red forward resource path. Native task-start/final gameplay exports are byte-identical, SHA256 `b77cb74dcce5b9df8a1f888c11593fbdaeae3af214d28d461ad01d963fae8758`.

Final Godot rendered review passes without runtime/shader errors (`final_review.log`, `after_review.json`). Editor import still emits the previously documented shutdown RID/ObjectDB/resource diagnostics. No target-hardware frame-time benchmark was performed. Reflection changes the direction of any asymmetric decorative motif as requested; gameplay roles remain unchanged. Shared source edits will affect both sides intentionally. No gameplay camera or light was changed, and the outer districts extend beyond the normal tactical frame.

## Actual Godot screenshots

| View | Before | Final |
|---|---|---|
| Normal tactical camera | [Before](../artifacts/red_mirrored/before_tactical.png) | [After](../artifacts/red_mirrored/after_tactical.png) |
| Grid ON | [Before](../artifacts/red_mirrored/before_grid.png) | [After](../artifacts/red_mirrored/after_grid.png) |
| Both complete districts | [Before](../artifacts/red_mirrored/before_both_sides.png) | [After](../artifacts/red_mirrored/after_both_sides.png) |
| Red castle and market | [Before](../artifacts/red_mirrored/before_red_castle.png) | [After](../artifacts/red_mirrored/after_red_castle.png) |
| Red forward portal | [Before](../artifacts/red_mirrored/before_red_portal.png) | [After](../artifacts/red_mirrored/after_red_portal.png) |
| Red portal/stair junction | [Before](../artifacts/red_mirrored/before_red_stairs.png) | [After](../artifacts/red_mirrored/after_red_stairs.png) |

[Occupied Red portal with selection cues](../artifacts/red_mirrored/after_red_occupied.png). Unit staging and inspection cameras exist only in memory and were not saved to the battlefield. Final captures supersede the first dark roof previews.

## Rollback and local asset backup

Restore the arena's Red forward resource path to `Scenes/Battlefields/CliffsideArena/red_forward.tscn`; remove the RedCitadel root/ext-resource and eight new inherited Red home overrides; restore only the 70 visibility values recorded in `HiddenLegacyNodes.json`. Keep later unrelated scene work and the completed forest intact. The original Red-forward scene is unchanged, so restoring its reference recovers its previous visible walls/towers/sills. Do not overwrite the entire battlefield from the baseline after later edits.

The repository tracks the new small scenes/materials/shaders. Its existing ignore policy excludes source audit records, Tools and screenshots; back those up alongside Git. No commit or additional development stage was started.
