"""Move assets in a reversible batch and rewrite exact references.

Usage (from the repository root, with Godot closed):
    python Pipeline/move_assets.py PLAN.json [--dry-run]
    python Pipeline/move_assets.py --revert Pipeline/manifests/<batch>.json

PLAN.json:
    {"batch": "B2-source-out-of-assets",
     "moves": [{"from": "Assets/gptanimation/Nigel/", "to": "SourceAssets/Characters/Nigel/Animations/"},
               {"from": "Assets/Meshy/x.glb", "to": "SourceAssets/Environment/Architecture/x.glb"}],
     "rewrite_plain_paths_in": ["Tools/BakeCourtActions.py"]}

Rules enforced:
  * a file moves together with its .import and .uid partner, keeping the UID;
  * never overwrites an existing destination (the whole batch aborts first);
  * references are rewritten only as exact path strings: "res://<old>" everywhere Godot reads text
    (scenes, resources, scripts, shaders, project.godot, .import), and plain "<old>" only in the files listed
    in rewrite_plain_paths_in;
  * the original content of every rewritten file is saved under artifacts/asset-migration/<batch>/originals/
    so --revert restores it byte for byte;
  * the manifest is written to Pipeline/manifests/<batch>.json.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import os
import re
import shutil
import subprocess
import sys
import time
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
TEXT_REWRITE_EXT = {".tscn", ".tres", ".gd", ".cs", ".gdshader", ".gdshaderinc", ".godot", ".cfg", ".import"}
SKIP_DIRS = {".git", ".godot", "artifacts", "github-publish-work", "VoidFoundry", "node_modules", "bin", "obj", "OBJ",
             ".nuget-local", ".dotnet-home", ".vs", "TestResults", "Kimodo", "SourceAssets", "References", "demo"}


def sha256(p: Path) -> str:
    h = hashlib.sha256()
    with open(p, "rb") as f:
        for b in iter(lambda: f.read(1 << 20), b""):
            h.update(b)
    return h.hexdigest()


def godot_running() -> bool:
    try:
        out = subprocess.run(["tasklist"], capture_output=True, text=True, timeout=20).stdout.lower()
    except (OSError, subprocess.SubprocessError):
        return False
    return "godot" in out


def expand(moves: list[dict]) -> list[tuple[str, str]]:
    pairs = []
    for m in moves:
        src, dst = m["from"], m["to"]
        sp = ROOT / src
        if src.endswith("/"):
            if not sp.is_dir():
                raise SystemExit(f"missing folder {src}")
            for dirpath, _, names in os.walk(sp):
                for n in names:
                    full = Path(dirpath) / n
                    rel = full.relative_to(ROOT).as_posix()
                    pairs.append((rel, dst + rel[len(src):]))
        else:
            if not sp.is_file():
                raise SystemExit(f"missing file {src}")
            pairs.append((src, dst))
            for suffix in (".import", ".uid"):
                if (ROOT / (src + suffix)).is_file():
                    pairs.append((src + suffix, dst + suffix))
    seen = set()
    out = []
    for a, b in pairs:
        if a not in seen:
            seen.add(a)
            out.append((a, b))
    return out


def text_files(extra_plain: list[str]):
    for dirpath, dirs, names in os.walk(ROOT):
        dirs[:] = [d for d in dirs if d not in SKIP_DIRS and not (Path(dirpath) / d / ".gdignore").exists()]
        for n in names:
            p = Path(dirpath) / n
            if p.suffix.lower() in TEXT_REWRITE_EXT or n == "project.godot":
                yield p.relative_to(ROOT).as_posix(), False
    for f in extra_plain:
        if (ROOT / f).is_file():
            yield f, True


def run(plan_path: str, dry: bool) -> int:
    plan = json.loads(Path(plan_path).read_text(encoding="utf8"))
    batch = plan["batch"]
    manifest_path = ROOT / "Pipeline" / "manifests" / f"{batch}.json"
    if manifest_path.exists():
        raise SystemExit(f"manifest already exists: {manifest_path}")
    if not dry and godot_running():
        raise SystemExit("Godot is running; close it before moving assets")
    pairs = expand(plan["moves"])
    clashes = [b for _, b in pairs if (ROOT / b).exists()]
    if clashes:
        raise SystemExit(f"destination exists, aborting batch (no files moved): {clashes[:5]}")
    # prefix replacements (folders) and exact file replacements, longest first
    repl = []
    for m in plan["moves"]:
        repl.append((m["from"], m["to"]))
        if m["from"].endswith("/"):
            # code often names a folder without the trailing slash ('Assets/x' / 'file')
            repl.append((m["from"].rstrip("/"), m["to"].rstrip("/")))
    # path prefixes that code builds names from but that no single move covers (e.g. a folder constant
    # when only some of the folder's files move); exact file paths still win because they are longer
    for m in plan.get("extra_rewrites", []):
        repl.append((m["from"], m["to"]))
    repl.sort(key=lambda x: -len(x[0]))
    rewrites = []
    plain_files = plan.get("rewrite_plain_paths_in", []) + ["Pipeline/asset_sources.json"]
    for rel, plain in text_files(plain_files):
        p = ROOT / rel
        try:
            raw = p.read_bytes()
        except OSError:
            continue
        try:
            text = raw.decode("utf8")
        except UnicodeDecodeError:
            continue
        new = text
        changes = []
        for old, to in repl:
            forms = [("res://" + old, "res://" + to, r"res://")] + ([(old, to, None)] if plain else [])
            for a, b, _ in forms:
                # whole-path matches only: not preceded by a path character (so SourceAssets/x is not
                # matched by Assets/x) and, for folder names without a slash, not followed by one either
                pre = "" if a.startswith("res://") else r"(?<![A-Za-z0-9_./\-])"
                post = r"(?![A-Za-z0-9_\-])" if not a.endswith("/") else ""
                pat = re.compile(pre + re.escape(a) + post)
                new, c = pat.subn(lambda _m, b=b: b, new)
                if c:
                    changes.append([a, b, c])
        if changes:
            rewrites.append({"file": rel, "changes": changes, "sha256_before": hashlib.sha256(raw).hexdigest(),
                             "_new": new, "_raw": raw})
    # files being moved that also need rewriting are rewritten at their new location
    moved_from = {a: b for a, b in pairs}
    print(f"[{batch}] {len(pairs)} files to move, {len(rewrites)} files to rewrite"
          + (" (dry run)" if dry else ""))
    for r in rewrites:
        print(f"  rewrite {r['file']}: " + "; ".join(f"{c[0]} x{c[2]}" for c in r["changes"])[:300])
    if dry:
        return 0
    originals = ROOT / "artifacts" / "asset-migration" / batch / "originals"
    originals.mkdir(parents=True, exist_ok=True)
    for r in rewrites:
        dest = originals / (r["file"] + ".orig")  # suffix: never compiled (*.cs glob) or imported
        dest.parent.mkdir(parents=True, exist_ok=True)
        dest.write_bytes(r["_raw"])
    records = []
    for a, b in pairs:
        src, dst = ROOT / a, ROOT / b
        rec = {"from": a, "to": b, "size": src.stat().st_size}
        if src.stat().st_size < 512 * 1024 * 1024:
            rec["sha256"] = sha256(src)
        dst.parent.mkdir(parents=True, exist_ok=True)
        os.rename(src, dst)
        records.append(rec)
    for r in rewrites:
        target = ROOT / moved_from.get(r["file"], r["file"])
        target.write_bytes(r["_new"].encode("utf8"))
        r["written_to"] = moved_from.get(r["file"], r["file"])
        r["sha256_after"] = hashlib.sha256(r["_new"].encode("utf8")).hexdigest()
    # remove emptied source folders (only empty ones)
    removed_dirs = []
    for m in plan["moves"]:
        if m["from"].endswith("/"):
            for dirpath, dirs, names in sorted(os.walk(ROOT / m["from"]), key=lambda x: -len(x[0])):
                if not os.listdir(dirpath):
                    os.rmdir(dirpath)
                    removed_dirs.append(Path(dirpath).relative_to(ROOT).as_posix())
    manifest = {"batch": batch, "created": time.strftime("%Y-%m-%dT%H:%M:%S"), "plan": plan,
                "moves": records, "removed_empty_dirs": removed_dirs,
                "rewrites": [{k: v for k, v in r.items() if not k.startswith("_")} for r in rewrites],
                "originals_dir": originals.relative_to(ROOT).as_posix()}
    manifest_path.parent.mkdir(parents=True, exist_ok=True)
    manifest_path.write_text(json.dumps(manifest, indent=1), encoding="utf8")
    print(f"[{batch}] done; manifest {manifest_path.relative_to(ROOT).as_posix()}")
    return 0


def revert(manifest_file: str) -> int:
    m = json.loads(Path(manifest_file).read_text(encoding="utf8"))
    if godot_running():
        raise SystemExit("Godot is running; close it before reverting")
    for rec in reversed(m["moves"]):
        src, dst = ROOT / rec["to"], ROOT / rec["from"]
        if dst.exists():
            raise SystemExit(f"cannot revert, original location occupied: {rec['from']}")
        dst.parent.mkdir(parents=True, exist_ok=True)
        os.rename(src, dst)
    originals = ROOT / m["originals_dir"]
    for r in m["rewrites"]:
        shutil.copyfile(originals / (r["file"] + ".orig"), ROOT / r["file"])
        written = r.get("written_to")
        if written and written != r["file"] and (ROOT / written).exists():
            pass  # the moved copy was moved back above; its original content restored at r["file"]
    print(f"reverted {m['batch']}: {len(m['moves'])} files moved back, {len(m['rewrites'])} files restored")
    Path(manifest_file).rename(Path(manifest_file).with_suffix(".reverted.json"))
    return 0


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("plan", nargs="?")
    ap.add_argument("--dry-run", action="store_true")
    ap.add_argument("--revert")
    a = ap.parse_args()
    if a.revert:
        sys.exit(revert(a.revert))
    if not a.plan:
        ap.error("plan required")
    sys.exit(run(a.plan, a.dry_run))
