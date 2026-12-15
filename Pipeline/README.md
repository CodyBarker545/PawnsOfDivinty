# Asset pipeline tools

Godot ignores this folder (`.gdignore`). Python 3 standard library unless noted; run from the repository root.

| Tool | Purpose |
|---|---|
| `validate_assets.py` | Read-only checks. `--json out.json`, `--fail-on error\|warning\|never`, `--no-hash`. Errors: runtime references to `SourceAssets`, runtime art outside `Assets/` (not pending), broken references, duplicate live UIDs, UID/path mismatches, references into `.gdignore` folders, retired locations in use. Warnings: hygiene (orphan `.import`/`.uid`, naming, duplicates, ownership). Info: traceability (missing source mapping or source file). A missing source never fails the build. |
| `build_registry.py` | Writes `asset_registry.json` (status, usage, provenance, owner, UID, import settings, dependencies). IDs survive moves through the manifests. `--hash` adds sha256. |
| `move_assets.py` | `PLAN.json [--dry-run]` moves files with their `.import`/`.uid`, refuses to overwrite, rewrites exact `res://` paths (and plain paths in listed files), saves originals as `*.orig` under `artifacts/asset-migration/<batch>/originals/`, writes `manifests/<batch>.json`. `--revert manifests/<batch>.json` undoes a batch. Close Godot first; run `godot --headless --path . --import` afterwards. |
| `capture_regression.ps1` | Smoke test and windowed captures into `artifacts/asset-migration/captures/<Label>/`. |
| `compare_captures.py` | Mean pixel difference per image (needs Pillow, numpy). Noise floor is about 0.2; the default threshold is 0.5. |
| `godot_deps.gd` | `godot --headless --path . --script res://Pipeline/godot_deps.gd -- res://x.scn` prints Godot's dependency list (reads compressed `.scn`). |
| `resave_resource.gd` | `godot --headless --path . --script res://Pipeline/resave_resource.gd -- res://in res://out` re-saves a resource in another format (binary ⇄ text) without changing content. |
| `asset_paths.py` | For local Python/Blender tools: per-character runtime paths (`model`, `cinematic`, `mixamo_library`, `textures`, `roster_models`, `legacy_models`; same mapping as `CharacterAssetPaths.cs`) and `guard_output(path)`, which refuses writes into `SourceAssets/`, outside `Assets/` and `artifacts/`, and over an existing `Assets/` file unless the tool was run with `--allow-overwrite`. |
| `output_guard.gd` | The same guard for Godot `--script` tools: `preload("res://Pipeline/output_guard.gd").check(res_path)` returns `""` when the write is refused; pass `-- --allow-overwrite` to replace runtime files. |
| `find_unused.py` | Read-only. `--json out.json` lists quarantine candidates: art in no game or test closure, not protected (`future_development`, `keep`), and referenced by nothing that stays (checked to a fixed point). Tier A = byte-identical to a file in `SourceAssets/`, B = unused, C = used only by legacy scenes. |
| `quarantine.py` | `CANDIDATES.json --dest D:\Quarantine\... --groups 1,2 [--dry-run]` moves candidates (with `.import`/`.uid`) out of the project, re-checks live references first, refuses to overwrite or to run while Godot is open, verifies hashes, writes `RESTORE.json` and `manifests/<batch>.json`. `--restore RESTORE.json [--only PREFIX]` puts files back. `--root` runs against another checkout. Never deletes. |

Data: `asset_policy.json` (rules: roots, dynamic loaders, owners, retired locations, legacy prefixes), `asset_sources.json` (hand-maintained source-to-runtime links; `verified` only when proven), `asset_registry.json` (generated), `manifests/` (one per batch).

Status values: `active_runtime`, `shared_runtime`, `editable_source`, `future_development`, `legacy`, `unused_candidate`, `quarantined`. Provenance is separate: `verified`, `recorded`, `native_godot`, `source`, `unknown`.

## Binary resources with path-only dependencies

Godot stores some binary `.scn`/`.res` dependencies by path without a UID (listed in `asset_policy.json` under `binary_path_dependencies`). Moving one of their dependencies outside the editor breaks them silently. Re-save them as text with `resave_resource.gd` before the move, let `move_assets.py` rewrite the text, then re-save to binary and compare a fresh text export with the pre-move one (B5 did this for 11 files). `move_assets.py` also accepts `extra_rewrites` for path prefixes that code builds names from.

## Local tools after the migration

`asset_policy.json` lists `active_tools` (updated in B7 to the per-owner folders and guarded) and `legacy_tools` (historical one-off scripts that still name retired folders; the validator reports them as info). Before reusing a legacy tool, point it at `asset_paths.py` and wrap its writes in `guard_output`.
