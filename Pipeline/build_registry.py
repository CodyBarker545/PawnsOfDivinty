"""Generate Pipeline/asset_registry.json from the filesystem, the Godot dependency graph and
Pipeline/asset_sources.json (hand-maintained source-to-runtime links).

Usage (from the repository root):
    python Pipeline/build_registry.py [--out Pipeline/asset_registry.json] [--hash]

Read-only except for the output file. Standard library only.
"""
from __future__ import annotations

import argparse
import fnmatch
import hashlib
import json
import os
import sys
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from assetgraph import AssetGraph, ART_EXT  # noqa: E402

REGISTRY_EXT = ART_EXT | {".blend", ".blend1", ".fbx", ".psd", ".kra", ".zip", ".mp4", ".json", ".task"}
CATEGORY_BY_EXT = {
    ".glb": "model", ".gltf": "model", ".fbx": "model", ".obj": "model", ".blend": "source_blend", ".blend1": "source_backup",
    ".png": "texture", ".jpg": "texture", ".jpeg": "texture", ".tga": "texture", ".exr": "texture", ".hdr": "texture",
    ".webp": "texture", ".svg": "texture", ".gdshader": "shader", ".gdshaderinc": "shader", ".tscn": "scene", ".scn": "scene",
    ".tres": "resource", ".res": "resource", ".wav": "audio", ".ogg": "audio", ".mp3": "audio", ".ttf": "font", ".otf": "font",
    ".mp4": "reference_video", ".json": "data", ".task": "generation_record", ".zip": "archive",
}


def category(path: str, ext: str) -> str:
    low = path.lower()
    if "/animations/" in low or low.startswith("assets/animations/"):
        if ext in (".scn", ".tres", ".res", ".glb", ".fbx"):
            return "animation"
    if "/terraindata/" in low or "terrain3d" in low:
        return "terrain"
    if low.startswith(("assets/ui/", "resources/ui/")):
        return "ui"
    if low.startswith("assets/vfx/"):
        return "vfx"
    if ext in (".tres", ".res") and ("material" in low or low.endswith(("surface.tres", "ground.tres"))):
        return "material"
    return CATEGORY_BY_EXT.get(ext, "other")


def owner_of(path: str, policy: dict) -> str:
    name = path.replace(" ", "")
    for root in policy["owner_roots"]:
        if path.startswith(root):
            seg = path[len(root):].split("/", 1)[0]
            if seg in policy["owners"] or seg == "Shared":
                return seg
    for owner, tokens in policy["owners"].items():
        base = name.rsplit("/", 1)[-1]
        if any(t in base for t in tokens):
            return owner
    for owner, tokens in policy["owners"].items():
        if any(f"/{t}/" in name or f"/{t.lower()}/" in name.lower() for t in tokens):
            return owner
    for lvl in policy.get("levels", {}):
        if any(path.startswith(p) for p in policy["levels"][lvl]):
            return f"level:{lvl}"
    return "shared"


def load_json(path, default):
    try:
        with open(path, encoding="utf8") as f:
            return json.load(f)
    except FileNotFoundError:
        return default


def main(argv=None) -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", default="Pipeline/asset_registry.json")
    ap.add_argument("--hash", action="store_true", help="include sha256 for every registered file (slow)")
    a = ap.parse_args(argv)
    t0 = time.time()
    g = AssetGraph()
    pol = g.policy
    runtime, _ = g.closure(g.runtime_roots())
    dev, _ = g.closure(g.dev_roots())
    sources = load_json(g.root / "Pipeline" / "asset_sources.json", {"assets": []})["assets"]
    by_runtime = {}
    by_source = {}
    for e in sources:
        for rp in ([e["runtime_path"]] if e.get("runtime_path") else []):
            by_runtime[rp] = e
        for sp in [e.get("source_path"), e.get("editable_source_path")] + e.get("source_globs", []):
            if sp:
                by_source.setdefault(sp, []).append(e)
    # stable identifiers survive moves: manifests map old path -> new path
    previous = {x["path"]: x["id"] for x in load_json(g.root / a.out, {"assets": []}).get("assets", [])}
    moves = {}
    mdir = g.root / "Pipeline" / "manifests"
    if mdir.is_dir():
        for m in sorted(mdir.glob("*.json")):
            for mv in load_json(m, {}).get("moves", []):
                moves[mv["to"]] = mv["from"]
    quarantined = set()
    for qm in pol.get("quarantine_manifests", []):
        for item in load_json(g.root / qm, {}).get("items", []):
            quarantined.add(item["original_path"])
    future_owners = {f["owner"] for f in pol.get("future_development", [])}

    entries = []
    for p, fi in sorted(g.files.items()):
        if fi.ext not in REGISTRY_EXT or fi.ext in (".import", ".uid"):
            continue
        in_assets = p.startswith("Assets/")
        in_source = p.startswith(pol["source_root"])
        relevant = in_assets or in_source or p in runtime or p in dev or p.startswith(("Resources/", "Scenes/"))
        if not relevant or fi.ext in (".json", ".task", ".mp4", ".zip") and not (in_source or in_assets):
            continue
        owner = owner_of(p, pol)
        uid = g.uid_of(p)
        old = moves.get(p)
        ident = previous.get(old) if old else previous.get(p)
        if not ident:
            ident = "pod:" + (uid[6:] if uid else "p" + hashlib.sha1((old or p).lower().encode()).hexdigest()[:12])
        src = by_runtime.get(p)
        if p in runtime:
            usage = "runtime"
        elif p in dev:
            usage = "development"
        else:
            usage = "none"
        if p in quarantined:
            status = "quarantined"
        elif in_source or fi.ignored:
            status = "future_development" if owner in future_owners else ("legacy" if g.is_legacy(p) else "editable_source")
        elif g.is_legacy(p) and usage != "none":
            status = "legacy"  # still loaded, but only by development/legacy scenes
        elif p in runtime:
            status = "shared_runtime" if owner == "shared" or "/Shared/" in p else "active_runtime"
        elif p in dev:
            status = "legacy" if g.is_legacy(p) else "active_runtime"
        elif owner in future_owners:
            status = "future_development"
        elif g.is_legacy(p):
            status = "legacy"
        else:
            status = "unused_candidate"
        native = fi.ext in (".tres", ".tscn", ".gdshader", ".gdshaderinc") or (fi.ext in (".res", ".scn") and not src)
        if in_source or fi.ignored:
            provenance = "source"
        elif src:
            provenance = "verified" if src.get("verified") else "recorded"
        elif native:
            provenance = "native_godot"
        else:
            provenance = "unknown"
        derived = []
        if in_source or fi.ignored:
            for key, es in by_source.items():
                if key == p or ("*" in key and fnmatch.fnmatch(p, key)) or (key.endswith("/") and p.startswith(key)):
                    derived += [e["runtime_path"] for e in es if e.get("runtime_path")]
        deps = sorted(d for d in g.edges(p) if d != p)[:60] if not (in_source or fi.ignored) else []
        entry = {
            "id": ident,
            "name": p.rsplit("/", 1)[-1].rsplit(".", 1)[0],
            "category": category(p, fi.ext),
            "owner": owner,
            "path": p,
            "runtime_path": p if not (in_source or fi.ignored) else (sorted(set(derived)) or None),
            "original_source_path": src.get("source_path") if src else None,
            "editable_source_path": src.get("editable_source_path") if src else None,
            "format": fi.ext.lstrip("."),
            "generation": src.get("generation") if src else ("godot_native" if native else None),
            "dependencies": deps,
            "uid": uid,
            "import": g.import_settings(p) if not (in_source or fi.ignored) else {},
            "size_bytes": fi.size,
            "status": status,
            "usage": usage,
            "provenance": provenance,
            "licence": src.get("licence") if src else None,
            "notes": src.get("notes") if src else None,
            "modified": time.strftime("%Y-%m-%dT%H:%M:%S", time.localtime(fi.mtime)),
        }
        if a.hash:
            entry["sha256"] = g.sha256(p)
        entries.append(entry)
    counts = {}
    for e in entries:
        counts.setdefault("status", {}).setdefault(e["status"], 0)
        counts["status"][e["status"]] += 1
        counts.setdefault("provenance", {}).setdefault(e["provenance"], 0)
        counts["provenance"][e["provenance"]] += 1
    out = {
        "schema_version": "1.0",
        "project": pol["project"],
        "generated_at": time.strftime("%Y-%m-%dT%H:%M:%S"),
        "generator": "Pipeline/build_registry.py",
        "status_values": ["active_runtime", "shared_runtime", "editable_source", "future_development", "legacy",
                          "unused_candidate", "quarantined"],
        "provenance_values": {"verified": "source link proven by hash or recorded export",
                              "recorded": "source link recorded in asset_sources.json but not proven",
                              "native_godot": "authored in Godot; no external source needed",
                              "source": "this entry is itself a source asset",
                              "unknown": "unknown provenance: runtime asset with no recorded source"},
        "counts": counts,
        "assets": entries,
    }
    with open(g.root / a.out, "w", encoding="utf8") as f:
        json.dump(out, f, indent=1)
    print(f"Registry: {len(entries)} assets in {round(time.time() - t0, 1)} s -> {a.out}")
    print(json.dumps(counts, indent=1))
    return 0


if __name__ == "__main__":
    sys.exit(main())
