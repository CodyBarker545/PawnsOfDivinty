"""Move approved unused assets out of the project into a quarantine folder, and restore them.

  python Pipeline/quarantine.py CANDIDATES.json --dest D:/Quarantine/PawnsOfDivinity/20261215 --groups 1,2 [--dry-run]
  python Pipeline/quarantine.py --restore D:/Quarantine/PawnsOfDivinity/20261215/RESTORE.json [--only PREFIX]

Each file moves with its .import/.uid partners, keeping its repository-relative path under --dest.
RESTORE.json (in --dest) and Pipeline/manifests/<batch>.json record every file with its sha256.
Nothing is deleted. Refuses to run while Godot is running, to overwrite anything, or to move a file
that a kept file references (re-checked at run time). --root runs against another checkout (isolation trials).
"""
from __future__ import annotations

import argparse
import hashlib
import json
import os
import shutil
import subprocess
import sys
import time
from pathlib import Path

HERE = Path(__file__).resolve().parent


def sha256(p: Path) -> str:
    h = hashlib.sha256()
    with open(p, "rb") as f:
        for b in iter(lambda: f.read(1 << 20), b""):
            h.update(b)
    return h.hexdigest()


def godot_running() -> bool:
    try:
        out = subprocess.run(["tasklist"], capture_output=True, text=True).stdout.lower()
    except OSError:
        return False
    return "godot" in out


def quarantine(args) -> int:
    root = Path(args.root).resolve()
    dest = Path(args.dest).resolve()
    if dest.is_relative_to(root):
        raise SystemExit("--dest must be outside the project")
    tiers = set(args.tiers.split(","))
    data = json.loads(Path(args.candidates).read_text(encoding="utf8"))["candidates"]
    if args.groups:
        want = set(args.groups.split(","))
        chosen = [c for c in data if c.get("group", "").split("-")[0] in want]
    else:
        chosen = [c for c in data if c["tier"] in tiers]
    if args.only:
        chosen = [c for c in chosen if c["path"].startswith(tuple(args.only))]
    if not args.dry_run and godot_running():
        raise SystemExit("Godot is running; close it first")
    # re-check: nothing that stays may reference a file that goes
    sys.path.insert(0, str(HERE))
    import assetgraph
    assetgraph.ROOT = root
    g = assetgraph.AssetGraph(root=root)
    going = {c["path"] for c in chosen}
    legacy_tools = set(g.policy.get("legacy_tools", {}).get("files", []))
    blockers = []
    for p, fi in g.files.items():
        if fi.ignored or p in going or p.endswith(".import") or p in legacy_tools:
            continue
        for t in g.edges(p):
            if t in going:
                blockers.append((p, t))
    if blockers:
        for b in blockers[:20]:
            print("BLOCKED: kept", b[0], "references", b[1])
        raise SystemExit(f"{len(blockers)} references from kept files; nothing moved")
    pairs = []
    for c in chosen:
        for rel in [c["path"]] + [x for x in (c["path"] + ".import", c["path"] + ".uid") if (root / x).is_file()]:
            pairs.append(rel)
    pairs = list(dict.fromkeys(pairs))
    missing = [r for r in pairs if not (root / r).is_file()]
    clashes = [r for r in pairs if (dest / r).exists()]
    if missing or clashes:
        raise SystemExit(f"missing {missing[:5]} / already in quarantine {clashes[:5]}; nothing moved")
    total = sum((root / r).stat().st_size for r in pairs)
    print(f"{len(chosen)} assets, {len(pairs)} files with partners, {total / 2**20:.0f} MB -> {dest}"
          + (" (dry run)" if args.dry_run else ""))
    if args.dry_run:
        return 0
    records = []
    for r in pairs:
        src, dst = root / r, dest / r
        h = sha256(src)
        dst.parent.mkdir(parents=True, exist_ok=True)
        shutil.move(str(src), str(dst))
        if sha256(dst) != h:
            raise SystemExit(f"hash changed while moving {r}; stop and inspect {dst}")
        records.append({"path": r, "sha256": h, "size": dst.stat().st_size})
    # remove folders the move emptied
    removed = []
    for d in sorted({str((root / r).parent) for r in pairs}, key=len, reverse=True):
        p = Path(d)
        while p != root and p.is_dir() and not os.listdir(p):
            p.rmdir()
            removed.append(p.relative_to(root).as_posix())
            p = p.parent
    info = {c["path"]: {k: c[k] for k in ("tier", "duplicate_of")} for c in chosen}
    manifest = {"batch": args.batch, "created": time.strftime("%Y-%m-%dT%H:%M:%S"), "root": str(root),
                "dest": str(dest), "tiers": sorted(tiers), "groups": args.groups, "files": records, "assets": info,
                "removed_empty_dirs": removed,
                "restore": f"python Pipeline/quarantine.py --restore \"{dest / 'RESTORE.json'}\""}
    (dest / "RESTORE.json").write_text(json.dumps(manifest, indent=1), encoding="utf8")
    if root == HERE.parent:
        (HERE / "manifests" / f"{args.batch}.json").write_text(json.dumps(manifest, indent=1), encoding="utf8")
    print(f"moved {len(records)} files; restore manifest {dest / 'RESTORE.json'}")
    return 0


def restore(args) -> int:
    m = json.loads(Path(args.restore).read_text(encoding="utf8"))
    root, dest = Path(args.root or m["root"]), Path(m["dest"])
    if godot_running():
        raise SystemExit("Godot is running; close it first")
    files = [f for f in m["files"] if not args.only or f["path"].startswith(tuple(args.only))]
    occupied = [f["path"] for f in files if (root / f["path"]).exists()]
    if occupied:
        raise SystemExit(f"original locations occupied, nothing restored: {occupied[:5]}")
    for f in files:
        src = dest / f["path"]
        if sha256(src) != f["sha256"]:
            raise SystemExit(f"quarantined copy changed: {f['path']}; nothing further restored")
        (root / f["path"]).parent.mkdir(parents=True, exist_ok=True)
        shutil.move(str(src), str(root / f["path"]))
    print(f"restored {len(files)} files to {root}; run godot --headless --path . --import")
    return 0


def main(argv=None) -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("candidates", nargs="?")
    ap.add_argument("--dest")
    ap.add_argument("--tiers", default="A,B")
    ap.add_argument("--groups", help="proposal groups, e.g. 1,2 (overrides --tiers)")
    ap.add_argument("--only", action="append", help="path prefix filter (repeatable)")
    ap.add_argument("--batch", default="B9-quarantine")
    ap.add_argument("--root", help="checkout to work on (default: this repository; for --restore: the recorded root)")
    ap.add_argument("--dry-run", action="store_true")
    ap.add_argument("--restore")
    a = ap.parse_args(argv)
    if a.restore:
        return restore(a)
    a.root = a.root or str(HERE.parent)
    if not (a.candidates and a.dest):
        ap.error("CANDIDATES.json and --dest are required")
    return quarantine(a)


if __name__ == "__main__":
    raise SystemExit(main())
