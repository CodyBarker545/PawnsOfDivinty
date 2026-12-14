# AI-assisted production workflow — Design Pipeline 1.0

Date: 2026-11-17. Project: `D:/SoftwareEng/Game`; Godot 4.7.2 .NET / C#.

This is the production policy for new work. It adds explicit artist approval and source ownership to the existing environment roadmap and [art style guide](../Environment_Art_Style_Guide.md). It does not replace completed assets, change gameplay, authorize paid generation, or retroactively approve earlier art. The current delivery is documentation and architecture only; the forest editor is **proposed, not implemented**.

Start here, then use the [environment authoring guide](EnvironmentAuthoringGuide.md) and [forest editor plan](StrategicForestEditorPlan.md).

## Current pipeline audit

Inspected the live scene/resource/script files, builders, repository ignore policy and stage reports. No builder, asset synchronization, Godot import, model generation or gameplay test was run for this documentation ticket. Earlier test and screenshot results below are historical evidence, not a new validation of the current working tree.

| Area | Current construction and integration | Revision/approval gap | Direction |
|---|---|---|---|
| Ground and terrain | Connected Blender-exported meshes in separate environment scenes, with Godot materials/maps. Central/lower/upper ground and cliff/stair visuals are integrated into `CliffsideArena.tscn`; authored terrain cells retain gameplay. | Unique baked maps and combined meshes require source-level edits. Builders can replace later refinements. Source/GLB/material versions need a matched record. | Blender owns geometry/UVs; an identified texture recipe or paint master owns each map; Godot owns composition and gameplay. Preserve joins and standing heights. |
| Terrain3D | Installed addon and an isolated upper-forest prototype. Production upper ground still uses Blender meshes. Prior isolated comparison reported55 draws versus1 for the mesh, without controlled frame-time benchmarking. | Interactive editing is promising, but replacing production would create a second terrain authority. Addon contributes existing C# warnings. | Keep the experiment separate. Adoption requires its own approved comparison ticket; no renderer or terrain migration implied. |
| Strategic forest | `ForestFootprint.json` contains86 original tree/bush records, ten named visual zones and96 `visual_cells`. Actual movement/LOS authority is the battlefield terrain extracted by `BetaSceneReader`; JSON's original `cells` are a derived audit copy. | A file named footprint can be mistaken for gameplay authority. Visual/readability coverage and authoritative terrain must not be edited together accidentally. | Explicitly separate gameplay, visual coverage and placement. Validate correspondence; never infer gameplay from tree meshes. |
| Trees and decoration | `ForestVegetation.gd` is an `@tool` script. It reads596 placement records, loads eight shared Blender-exported meshes, then builds eight MultiMeshes:192 living trees and404 low props. | No individual tree nodes; generated nodes have no saved owner. JSON is the current placement authority. Generator writes source and runtime copies; rerunning it replaces manual JSON edits. | Convert living trees once to persistent Godot nodes. Keep small decoration batched. Regeneration becomes an explicit draft-only operation. |
| Forest Blender assembly | `StrategicUpperForest.blend` stores linked mesh placements; `SyncDenseForestBlender.py` reconstructs them from source JSON. Runtime reads the separate Assets JSON. | Editing the assembly does not update Godot positions. Source and runtime JSON can diverge. No stable tree IDs, tombstones or merge-safe regeneration exist. | Blender remains the mesh source. After conversion, Godot owns placement; Blender assembly is a reference/export snapshot, not a competing composition master. |
| Castles and portals | AetherSpire, PortalReconstruction and RedMirrored wrappers are referenced by the live battlefield. Blender assemblies, modular meshes, Godot wrappers/materials and a portal readability controller are used. | Large assemblies make individual revisions harder. Measured layout plans and review captures exist, but no uniform human approval ledger. Some historical candidate reports remain in-progress. | Preserve current wrappers and gameplay parents. Approve blockout/apertures first; build reusable modules and review occupied courts before finalization. Candidate reports do not establish current integration. |
| Meshy and third-party sources | Existing generation requests, original outputs, prompts, task/credit ledgers and local licenses are recorded in source folders. Existing Quaternius CC0 vegetation is reused. | Availability of a generator can encourage a larger asset than needed. Raw output is not dimensionally/gameplay approved. | Reuse first; model modular geometry in Blender where useful. Each new paid operation requires explicit scope/credit approval. Preserve raw output and license evidence. |
| Materials/textures | Blender source maps plus graded/derived runtime maps and Godot `.tres` materials. Forest runtime script additionally applies material tints. | Visual appearance spans several layers. Repeated grading can compound; GLB re-export can replace embedded maps. | Declare the material/texture owner and all runtime adjustments. Derive from immutable originals; share material resources where practical. |
| Scenes | Saved Godot scenes compose imported assets with authoritative tactical parents. The main battlefield has substantial pre-existing changes. | Generated previews and packed imports are often mistaken for editable saved nodes. Saving/importing can also rewrite unrelated settings. | Godot is final composition authority. Save owned nodes, use dedicated wrappers, inspect diffs and preserve unrelated changes. |
| Tests and visual QA | xUnit, native authored-layout export, smoke/picking/grid checks and actual Godot captures already exist. Last dense-forest report records404 level tests passing. | Technical success and report headings such as complete can be mistaken for human art acceptance. Prior instance-count render counters did not measure added GPU work reliably. | Track technical verification and artist approval independently; require current, controlled measurements before performance claims. |
| Versioning and backup | `.gitignore` excludes `SourceAssets/`, `Tools/`, artifacts, model binaries and most Assets files; small `.tscn`, `.tres` and shaders are exceptions. | New GDScript under Assets and placement JSON are also ignored. A Git commit alone cannot reproduce the environment. Older README links to `tools/assets/asset-manifest.json` and `Sync-GodotAssets.ps1` are absent in this checkout. | Verify paths rather than running historical commands. Store portable tooling in a tracked location in its future ticket; back up ignored dependencies with a checksum manifest. Do not silently change ignore policy. |

Existing references: [central ground](../Stage30D3CentralBattlefieldGround.md), [portal reconstruction](../BluePortalModularReconstruction.md), [dense forest](../Stage30D5BDenseForestRevision.md), [Terrain3D evaluation](../Stage30D5ATerrain3DEvaluation.md), [repository layout](../REPOSITORY_LAYOUT.md). Historical coordinates, counts and status must be checked against the task-start scene before mutation.

## Stages and required gates

| Stage | Concrete output | Exit condition |
|---|---|---|
| A — Design specification | Scope, gameplay purpose, art references, editable outputs, source owners, constraints, criteria, proposed performance budget and rollback. | User accepts the brief or already supplied these requirements. Record assumptions and unresolved choices. |
| B — Layout / blockout | One lightweight layout, diagram, existing-asset composition or isolated tooling prototype; representative camera views and an exact change list. | **Required human layout approval before C.** Present a reviewable result and stop dependent production. |
| C — Production | Approved meshes/materials, reusable modules, deterministic distributions and editable source. | Technical checks meet the accepted specification. Scope changes return to A/B for the affected work. |
| D — Integration | Reversible Godot wrapper/scene changes, preserved gameplay parents, source/export manifest and in-engine captures. | Assets import correctly and relevant gameplay/readability checks pass. Integration here is authorized by the accepted ticket; it does not imply visual approval. |
| E — Visual review | Consistent actual gameplay-camera views, occupied examples and a short list of known limitations. | **Required human visual approval before F and final production promotion.** Tests passing is not approval. Request a focused revision when rejected. |
| F — Optimization / finalization | Performance report, final regressions, recovery check, documentation and versioned source/dependency package. | Accepted budgets and criteria met; record delivered version. Material visual changes during optimization return to E. |

Run diagnostic profiling and safety/regression checks whenever needed, including before E; F is the final optimization/promotion gate. Prototype integration needed to review B belongs in an isolated scene or reversible preview, not an unapproved detailed production pass. Do not add extra permission prompts for routine actions within an already approved stage. Explicit approval persists for its named scope; it does not approve unrelated artwork, spending or later stages.

The approval record must identify ticket/version, stage, reviewed artifact or screenshot set, user decision, date and constraints. A chat instruction such as “approve this blockout; proceed with production” is sufficient; copy a concise record with a chat reference when available. Never invent an approver, backdate approval, or infer approval from silence, tool success, prior generated content or elapsed time. If the user explicitly changes a gate/scope, record that instruction. At an unmet required gate, state exactly which artifact is ready and which work is waiting, then stop that dependent work.

## Ticket template

Create a short Markdown ticket under `Docs/DesignPipeline/Tickets/<TicketId>.md` when actual work is authorized; no ticket folder is required merely to read this policy.

```text
Ticket / revision / date / owner:
Status: Specification | Blockout review | Production | Integrated |
        Visual review | Approved for finalization | Finalized
Gameplay purpose and unchanged rules:
Visual references, requirements and intended camera/zoom:
Scope / excluded areas / exact target scenes:
Authoritative source for geometry, maps, composition and gameplay:
Editable deliverables and derived outputs:
Acceptance criteria / performance target and hardware:
Test plan / review views / backup and rollback:
B approval: Pending | artifact/version, user decision, date, constraints
E approval: Pending | artifact/version, user decision, date, constraints
Technical checks: Not run | command, date, result and evidence
Changes / unresolved issues / next bounded task:
```

For this pipeline ticket, the documents are a Stage A/B design proposal. Forest editor implementation and visual approval are **pending**; this request authorizes neither new art nor conversion of the current forest.

## Source-of-truth and change propagation

Every new ticket names one writer for each property. A manifest identifies asset ID/revision, source file/hash, export settings/tool version, output file/hash, license, generator version/seed when used, material overrides, source-to-runtime mapping, approval evidence and dependency paths. A manifest records a dependency; it does not become a second editable placement database.

| Property | Current authority / future rule |
|---|---|
| Tactical cells, movement, LOS, elevation, objective/capture/transfer definitions | Existing Godot gameplay scene/data read by `BetaSceneReader`; visual tools must not write it. |
| Mesh topology, UVs, pivots, geometry-node recipes | Named Blender source or immutable third-party/raw model. Exported GLB is derived. |
| Texture content | Named paint master or deterministic derivation from original maps. Record inputs and color-space/channel settings. |
| Engine material settings | Named Godot material/wrapper, or explicitly recorded import/runtime adjustments; no hidden competing tint. |
| Existing forest transforms | Runtime `Assets/.../StrategicForest/Placements.json` until an approved migration. Source JSON/Blender copies are not alternate live masters. |
| Proposed manual forest transforms | Saved authoring tree nodes in `StrategicForest.tscn` after the one-time migration; exported JSON, Blender placement snapshots and MultiMeshes become derived. |
| Proposed visual coverage / zones | Separate approved Godot-editable resource; neither a tree count nor a generated canopy mesh defines it. |
| Candidate procedural layout | Recipe + seed + generator version + approved footprint version. Only explicitly accepted nodes become composition authority. |
| Optional batched runtime representation | Derived cache from an approved saved arrangement, with IDs and source hashes sufficient to rebuild/compare. Never overwrite the authoring scene. |

Propagation: edit source → preview affected exports/diff → explicit export → import in Godot → inspect actual scene → run relevant checks → request visual review when required. Editing a GLB in place or manually editing derived JSON is not a lasting fix after the migration. Preserve older source paths whose Blender links depend on them; no bulk rename/move is authorized by this policy.

## Naming and folders

Retain established names. For new assets use PascalCase files/nodes such as `CommonTree04.tscn`, `ForestGround.tres`; stable snake_case IDs such as `tree_000123` and `top_lane_copse_west`. Names are labels, not identity. Use source/export IDs and revisions in the manifest; use a schema version for structured resources.

- `SourceAssets/Environment/<Asset>/`: editable masters, immutable raw/license material, exports and task-local recovery records. Preserve existing layouts; introduce `source/`, `exports/`, `references/`, `inspection/`, `archive/` for new self-contained bundles where useful.
- `Assets/Levels/Environment/<Asset>/`: runtime exports, Godot wrappers, shared materials and explicitly identified authoring resources.
- `addons/pawns_environment_authoring/`: proposed tracked editor plugin, distinct from the third-party Terrain3D addon.
- `Docs/DesignPipeline/`: policy, authoring instructions, future tickets and approval records.
- `artifacts/<TicketId>/<Revision>/`: screenshots, logs, measurement data; ignored, so include required evidence in the asset backup.

Future forest editing tools belong in the tracked addon or Scripts, not solely in ignored Tools. Existing scripts remain in place. `.gdignore` source folders stay outside runtime import. Imported GLBs are referenced through wrappers; imported nodes are not the composition master.

## Review and performance requirements

Record scene, source revision, renderer, resolution, camera pose/size, lighting, unit setup and grid state. Capture the normal gameplay camera with HUD, matching before/after views with grid OFF/ON, a useful detail/connector view and an occupied view. For forests include both sides and selected/targeted/observer-hidden units. Inspect all eight tactical rotations where foliage or architecture can occlude units. Capture `TacticalWorld` for unobstructed world views and the root viewport for HUD/HP. Blender renders support source review but never replace Godot acceptance.

The current renderer is `gl_compatibility`; preserve it. Godot's documented automatic MeshInstance3D instancing is Forward+ only. Do not assume192 editable trees will have MultiMesh draw cost in Compatibility. Shared resources avoid duplicate mesh data but do not guarantee shared draw calls. [Official renderer/instancing guidance](https://docs.godotengine.org/en/stable/tutorials/performance/optimizing_3d_performance.html).

Before promoting individual-node or batched runtime mode, compare the same saved arrangement, materials, shadows, camera and renderer on the same hardware. Include the forest overview, close dense grove, occupied/highlighted grove and normal tactical view. Warm imports/shaders first; record at least three240-frame steady samples and CPU/GPU frame-time median/p95, draw calls, memory, source triangles, overdraw/shadow observations and editor responsiveness. Use a renderer-supported GPU profiler; if GPU timing is unavailable, report it as unavailable rather than substituting idle CPU time or coarse counters. Compare player runs with the same editor/background state.

Stage A must record the user's target FPS/frame-time and acceptable regression budget, or label them **TBD**. No global target-hardware budget is established by this document. F cannot claim performance acceptance while those criteria or reliable timing remain unresolved. Prior forest counters stayed constant after instance counts changed; they cannot prove equal GPU cost. Spatial/species batching is optional only after measurement shows a useful gain. [MultiMesh culling tradeoff](https://docs.godotengine.org/en/stable/tutorials/performance/using_multimesh.html).

## Testing, recovery and finalization

Documentation-only tickets validate links, factual distinctions and scope; they do not require engine import or game tests. Code/scene tickets run `dotnet build`, relevant xUnit tests and targeted Godot checks. Presentation changes additionally require unchanged native gameplay export, floor/picking support as applicable, selection/targeting/observer privacy and the actual battlefield smoke. Editing tools require meaningful save/reopen, Undo/Redo, duplicate/delete and regeneration-preservation checks; baking requires per-ID transform/material round-trip checks. Commands and the editor checklist are in the authoring guide.

Before writes, inspect Git changes and record hashes of affected working files. Back up changed scene/resource files together with source meshes, maps, JSON, scripts, licenses and manifests. Existing `Baseline/` and `BeforeDenseZones/` are historical snapshots, not guaranteed latest backups. Never rerun a builder as a recovery shortcut.

Before finalization, inventory tracked, untracked and ignored dependencies using `git status` / `git check-ignore`; restore-test the asset package in a separate project copy with the matching Godot/Terrain3D versions. Commit only ticket-owned changes and authorized dependencies; never sweep unrelated changes into a commit. No commit/push or backup service is configured by this document. The current local-only asset policy remains in force, with its recovery limitation explicitly recorded.

Rollback restores only the affected scene subtree/files from the ticket snapshot, preserving later unrelated edits. Keep authoring masters and raw assets. Rebuild a derived runtime cache only from its matching approved source; a stale or missing cache must be reported and must not silently replace edits or render both representations. Verify gameplay hashes and open the restored scene afterward.

## Tool responsibilities

| Tool / role | Responsibility |
|---|---|
| Human artist/designer | Gameplay/art intent, manual composition, layout and visual approval, paid scope and final quality decisions. |
| ChatGPT | Design discussion, art direction, planning and visual critique; suggestions are not approvals. |
| Codex | Bounded implementation, procedural/editor tools, tests, integration, preservation audits and documentation. |
| Blender MCP | Reusable mesh construction, cleanup, UVs, modular geometry, materials and explicit exports. |
| Meshy | Selected missing assets when reuse/modeling is insufficient, only with explicit generation/credit approval. |
| Godot | Final composition, tactical authoring, editor interaction, rendering, gameplay and acceptance inspection. |

Choose tools for control, editability, quality, performance and cost. Availability alone is not a reason to generate content. Preserve completed work and stop at the approved ticket boundary.
