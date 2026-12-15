"""Read-only asset pipeline validator for Pawns of Divinity.

Usage (from the repository root):
    python Pipeline/validate_assets.py [--json OUT.json] [--fail-on error|warning|never] [--no-hash]

Severity:
    error    the game is, or will be, broken or depends on something it must not depend on
    warning  pipeline hygiene problem; fix it, but the game still works
    info     traceability gap (for example a runtime asset whose original source is unknown)

Exit code: 1 when any finding reaches --fail-on (default: error), else 0.
Designed for later use as a deterministic guardrail (no network, no writes except --json).
"""
from __future__ import annotations

import argparse
import json
import os
import re
import sys
import time
from collections import defaultdict

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from assetgraph import AssetGraph, ART_EXT, IMPORTABLE_EXT, EXT_RES, EXT_UID  # noqa: E402

SEVERITY_ORDER = {"info": 0, "warning": 1, "error": 2}


class Report:
    def __init__(self):
        self.findings = []

    def add(self, severity, check, path, detail, **extra):
        self.findings.append({"severity": severity, "check": check, "path": path, "detail": detail, **extra})

    def summary(self):
        s = defaultdict(int)
        for f in self.findings:
            s[f["severity"]] += 1
        return {k: s.get(k, 0) for k in ("error", "warning", "info")}


def load_sources(g: AssetGraph) -> dict:
    path = g.root / "Pipeline" / "asset_sources.json"
    if not path.exists():
        return {}
    data = json.loads(path.read_text(encoding="utf8"))
    return {e["runtime_path"]: e for e in data.get("assets", []) if e.get("runtime_path")}


def check(g: AssetGraph, do_hash: bool) -> tuple[Report, dict]:
    r = Report()
    pol = g.policy
    runtime, rparent = g.closure(g.runtime_roots())
    dev, dparent = g.closure(g.dev_roots())
    loc = pol["runtime_location"]
    src_root = pol["source_root"]

    # 1. Runtime references to SourceAssets
    for p in sorted(dev):
        if p.startswith(src_root):
            r.add("error", "runtime_source_reference", p, "Game resource graph reaches SourceAssets",
                  chain=g.chain(p, rparent if p in runtime else dparent))
    for p, fi in g.files.items():
        if fi.ignored or fi.ext not in (".tscn", ".tres", ".gd", ".cs", ".gdshader", ".gdshaderinc"):
            continue
        hits = [x for x in fi.res if x.startswith("res://" + src_root)]
        if hits and p not in dev:
            r.add("warning", "source_reference_outside_game", p, f"Imported file references SourceAssets: {hits[:3]}")

    # 2. Runtime artistic assets outside Assets/
    for p in sorted(runtime):
        fi = g.files[p]
        if fi.ext not in ART_EXT or p.startswith(loc["assets_prefix"]):
            continue
        if p.startswith(tuple(loc["allowed_non_asset_prefixes"])):
            continue
        if p.startswith(tuple(loc["allowed_scene_prefixes"])) and fi.ext in loc["allowed_scene_ext"]:
            continue
        pending = p.startswith(tuple(loc["pending_migration"]))
        r.add("warning" if pending else "error", "runtime_art_outside_assets", p,
              "Runtime artistic asset is outside Assets/" + (" (listed as pending migration)" if pending else ""),
              chain=g.chain(p, rparent))

    # 3. Broken references in imported text resources and code
    for p, fi in g.files.items():
        if fi.ignored or fi.ext not in (".tscn", ".tres", ".gd", ".cs", ".gdshader", ".gdshaderinc") and p != "project.godot":
            continue
        for x in fi.res:
            t = x[6:].split("::")[0]
            if any(c in t for c in "{}%+") or t.startswith((".godot/", "artifacts/")) or not t:
                continue
            if t.endswith("/"):
                if not (g.root / t).is_dir():
                    r.add("error" if p in dev else "warning", "broken_reference", p, f"Missing folder {x}")
                continue
            if "." not in t.rsplit("/", 1)[-1]:
                continue
            if g.resolve(x) is None:
                legacy = g.is_legacy(p)
                r.add("error" if (p in dev and not legacy) else "warning", "broken_reference", p,
                      f"Missing file {x}" + (" (legacy file)" if legacy else ""))
            elif g.files[g.resolve(x)].ignored and p in dev:
                r.add("error", "reference_into_ignored_folder", p, f"{x} is inside a .gdignore folder; Godot cannot load it")
        if fi.ext in (".tscn", ".tres"):
            body = g.text(p)
            for line in re.findall(r'\[ext_resource[^\]]*\]', body):
                um = re.search(r'uid="(uid://[a-z0-9]+)"', line)
                pm = re.search(r'path="res://([^"]+)"', line)
                if um and um.group(1) not in g.uid_defs:
                    sev = "warning" if pm and g.resolve(pm.group(1)) else ("error" if p in dev else "warning")
                    r.add(sev, "unknown_uid", p, f"{um.group(1)} is not defined (path {pm.group(1) if pm else '?'})")
                elif um and pm:
                    tgt = g.resolve(pm.group(1))
                    owners = g.uid_defs.get(um.group(1), set())
                    if tgt and tgt not in owners:
                        r.add("error" if p in dev else "warning", "uid_path_mismatch", p,
                              f"{um.group(1)} belongs to {sorted(owners)} but path is {pm.group(1)}")

    # 4. Duplicate UIDs
    for u, owners in g.uid_defs.items():
        if len(owners) < 2:
            continue
        live = sorted(o for o in owners if not _ignored(g, o))
        if len(live) > 1:
            r.add("error", "duplicate_uid", live[0], f"{u} is defined by {len(live)} imported files: {live}")
        else:
            r.add("info", "duplicate_uid_ignored_copy", sorted(owners)[0], f"{u} also defined in ignored copies: {sorted(owners)}")

    # 5. Import / uid partners
    for p, fi in g.files.items():
        if fi.ignored:
            continue
        if fi.ext in IMPORTABLE_EXT and fi.ext != ".blend" and (p + ".import") not in g.files:
            r.add("warning", "missing_import_file", p, "Importable file has no .import (never imported or import file lost)")
        if fi.ext == ".import" and p[:-7] not in g.files:
            r.add("warning", "orphan_import_file", p, "Source file for this .import is missing")
        if fi.ext == ".uid" and p[:-4] not in g.files:
            r.add("warning", "orphan_uid_file", p, "Resource for this .uid is missing (stale after rename or delete)")

    # 5b. Binary resources with path-only dependencies (Godot cannot follow these after a move)
    for p, deps in pol.get("binary_path_dependencies", {}).get("files", {}).items():
        if p not in g.files:
            r.add("warning", "binary_path_dependency_stale", p, "Listed in binary_path_dependencies but not found")
            continue
        for d in deps:
            if not g.resolve(d):
                r.add("error" if p in dev else "warning", "binary_path_dependency_missing", p,
                      f"Binary resource names {d} by path and it no longer exists; re-save it through text "
                      "(Pipeline/resave_resource.gd) with the new path")

    # 6. Retired locations
    for retired in pol["retired_locations"]:
        if any(k.startswith(retired.lower()) for k in g.lower):
            r.add("error", "retired_location_populated", retired, "Retired location contains files again")
        for p, fi in g.files.items():
            if p.startswith("Pipeline/"):
                continue  # policy, manifests and source map name retired paths on purpose
            if any(x[6:].startswith(retired) for x in fi.res) and fi.ext not in (".import", ".md"):
                sev = "error" if (not fi.ignored and p in dev) else \
                    ("info" if fi.ignored or p in pol.get("legacy_tools", {}).get("files", []) else "warning")
                r.add(sev, "retired_location_reference", p, f"References retired location {retired}")

    # 7. Ownership
    owners = pol["owners"]
    for p in g.files:
        for root in pol["owner_roots"]:
            if not p.startswith(root):
                continue
            seg = p[len(root):].split("/", 1)[0]
            if seg not in owners and seg != "Shared":
                continue
            name = p.rsplit("/", 1)[-1]
            for other, tokens in owners.items():
                if other == seg:
                    continue
                own_tokens = owners.get(seg, [])
                if any(t in name for t in tokens) and not any(t in name for t in own_tokens):
                    r.add("warning", "ownership", p, f"File name suggests owner {other}, stored under {seg}")
                    break

    # 8. Naming
    seg_re = re.compile(pol["naming"]["segment_pattern"])
    bad_dirs = set()
    for p, fi in g.files.items():
        if not p.startswith(tuple(pol["naming"]["applies_to"])) or fi.ext in (".import", ".uid"):
            continue
        for seg in p.split("/"):
            if not seg_re.match(seg):
                key = p[: p.index(seg) + len(seg)]
                if key not in bad_dirs:
                    bad_dirs.add(key)
                    r.add("warning", "naming", key, "Path segment has spaces or unsupported characters")
                break

    # 9. Duplicate content inside Assets/
    dup_groups = []
    if do_hash:
        by_size = defaultdict(list)
        for p, fi in g.files.items():
            if p.startswith("Assets/") and not fi.ignored and fi.size >= pol["duplicate_min_bytes"] and fi.ext in ART_EXT:
                by_size[fi.size].append(p)
        for size, ps in by_size.items():
            if len(ps) < 2:
                continue
            by_hash = defaultdict(list)
            for p in ps:
                by_hash[g.sha256(p)].append(p)
            for h, same in by_hash.items():
                if len(same) > 1:
                    dup_groups.append(same)
                    used = [s for s in same if s in dev]
                    r.add("warning", "duplicate_content", same[0],
                          f"{len(same)} identical files ({size} bytes); used: {used or 'none'}", files=same)

    # 10. Missing source mapping (traceability, never blocks)
    sources = load_sources(g)
    for p in sorted(runtime | dev):
        fi = g.files[p]
        if fi.ext in pol["source_mapping_required_ext"] and p.startswith(tuple(pol["source_mapping_required_prefixes"])):
            e = sources.get(p)
            if not e:
                r.add("info", "missing_source_mapping", p, "No entry in Pipeline/asset_sources.json")
            elif e.get("source_path") and e["source_path"] not in g.files and not (g.root / e["source_path"]).exists():
                r.add("info", "missing_source_file", p, f"Recorded source {e['source_path']} does not exist")

    stats = {"files_scanned": len(g.files), "runtime_closure": len(runtime), "dev_closure": len(dev),
             "runtime_bytes": sum(g.files[p].size for p in runtime), "duplicate_groups": len(dup_groups)}
    return r, stats


def _ignored(g: AssetGraph, owner: str) -> bool:
    for cand in (owner, owner + ".uid", owner + ".import"):
        if cand in g.files:
            return g.files[cand].ignored
    return False


def main(argv=None) -> int:
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("--json", help="write full findings as JSON")
    ap.add_argument("--fail-on", choices=["error", "warning", "never"], default="error")
    ap.add_argument("--no-hash", action="store_true", help="skip duplicate-content hashing (faster)")
    ap.add_argument("--root", default=None)
    a = ap.parse_args(argv)
    t = time.time()
    g = AssetGraph(a.root) if a.root else AssetGraph()
    rep, stats = check(g, not a.no_hash)
    stats["seconds"] = round(time.time() - t, 1)
    summary = rep.summary()
    out = {"generated_at": time.strftime("%Y-%m-%dT%H:%M:%S"), "summary": summary, "stats": stats,
           "findings": sorted(rep.findings, key=lambda f: (-SEVERITY_ORDER[f["severity"]], f["check"], f["path"]))}
    if a.json:
        os.makedirs(os.path.dirname(os.path.abspath(a.json)), exist_ok=True)
        with open(a.json, "w", encoding="utf8") as fh:
            json.dump(out, fh, indent=1)
    by_check = defaultdict(lambda: defaultdict(int))
    for f in rep.findings:
        by_check[f["check"]][f["severity"]] += 1
    print(f"Asset validation: {summary['error']} errors, {summary['warning']} warnings, {summary['info']} info "
          f"({stats['files_scanned']} files, runtime closure {stats['runtime_closure']}, {stats['seconds']} s)")
    for c in sorted(by_check):
        print(f"  {c:32s} " + ", ".join(f"{k}={v}" for k, v in sorted(by_check[c].items())))
    for f in out["findings"]:
        if f["severity"] == "error":
            print(f"  ERROR {f['check']}: {f['path']} — {f['detail']}")
    if a.fail_on == "never":
        return 0
    limit = SEVERITY_ORDER[a.fail_on]
    return 1 if any(SEVERITY_ORDER[f["severity"]] >= limit for f in rep.findings) else 0


if __name__ == "__main__":
    sys.exit(main())
