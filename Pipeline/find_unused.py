"""Find quarantine candidates: art the game does not use. Read-only; writes a JSON report.

python Pipeline/find_unused.py --json artifacts/asset-migration/B9/candidates.json

Tiers
  A  duplicate: byte-identical to a file kept in SourceAssets/ (the original stays)
  B  unused: in no game/test closure, not legacy, referenced by nothing that is kept
  C  legacy-only: used only by legacy scenes (old battlefields, prototypes, root test scenes)
Never candidates: the development closure (game, test scenes, all scripts), future-development owners, code,
addons/, Tests/, Docs/, Pipeline/, SourceAssets/, and anything a kept file still references (iterated to a
fixed point, so removing a candidate can never break a kept file).
"""
from __future__ import annotations

import argparse
import collections
import fnmatch
import hashlib
import json
import os
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from assetgraph import AssetGraph, ROOT  # noqa: E402

SCOPE = ("Assets/", "Textures/", "OBJ/", "Resources/", "Scenes/Assets/", "Scenes/Scenes/", "Scenes/Battlefields/",
         "pawns_battle_field_terrain.tscn", "pawns_of_divinity_battle_field.tscn", "elevation_generator.gd")
CODE_EXT = (".cs", ".import", ".uid")
LEGACY_ROOT_SCENES = ["pawns_battle_field_terrain.tscn", "pawns_of_divinity_battle_field.tscn"]


def sha(p: Path) -> str:
    h = hashlib.sha256()
    with open(p, "rb") as f:
        for b in iter(lambda: f.read(1 << 20), b""):
            h.update(b)
    return h.hexdigest()


def main(argv=None) -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--json", required=True)
    a = ap.parse_args(argv)
    g = AssetGraph()
    pol = g.policy
    dev, _ = g.closure(g.dev_roots())
    future = [o["owner"] for o in pol.get("future_development", [])]

    # every edge in the repository (non-ignored files), reversed
    referrers = collections.defaultdict(set)
    for p, fi in g.files.items():
        if fi.ignored or p.endswith(".import"):
            continue
        for t in g.edges(p):
            if t != p:
                referrers[t].add(p)

    def in_scope(p):
        fi = g.files[p]
        return (not fi.ignored and p.startswith(SCOPE) and not p.endswith(CODE_EXT)
                and not any(o in p.split("/")[:-1] for o in future))

    keep = set(pol.get("keep", {}).get("files", []))
    cand = {p for p in g.files if in_scope(p) and p not in dev and p not in keep}
    # a candidate is kept if anything that is kept references it (fixed point)
    changed = True
    while changed:
        changed = False
        for p in sorted(cand):
            keepers = [r for r in referrers.get(p, ()) if r not in cand and not g.files[r].ignored
                       and r not in pol.get("legacy_tools", {}).get("files", [])]
            if keepers:
                cand.discard(p)
                changed = True

    # legacy closure (legacy scenes and what they use)
    legacy_roots = [p for p in g.files if (g.is_legacy(p) or p in LEGACY_ROOT_SCENES)
                    and g.files[p].ext in (".tscn", ".scn", ".tres", ".gd")]
    legacy_use, _ = g.closure(legacy_roots)

    # SourceAssets originals by (size, name) then hash
    src = collections.defaultdict(list)
    for dp, _, names in os.walk(ROOT / "SourceAssets"):
        for n in names:
            fp = Path(dp) / n
            src[fp.stat().st_size].append(fp)

    out = []
    for p in sorted(cand):
        fp = ROOT / p
        size = fp.stat().st_size
        dup = None
        if size >= 1024 and src.get(size):
            h = sha(fp)
            for s in src[size]:
                if sha(s) == h:
                    dup = s.relative_to(ROOT).as_posix()
                    break
        legacy = g.is_legacy(p) or p in LEGACY_ROOT_SCENES or p in legacy_use
        tier = "A" if dup else ("C" if legacy else "B")
        partners = [x for x in (p + ".import", p + ".uid") if x in g.files]
        out.append({"path": p, "tier": tier, "size": size, "duplicate_of": dup,
                    "referenced_by": sorted(referrers.get(p, ())),
                    "legacy_tool_users": sorted(r for r in referrers.get(p, ())
                                                if r in pol.get("legacy_tools", {}).get("files", [])),
                    "partners": partners})
    Path(a.json).parent.mkdir(parents=True, exist_ok=True)
    Path(a.json).write_text(json.dumps({"candidates": out}, indent=1), encoding="utf8")
    by = collections.Counter(c["tier"] for c in out)
    mb = collections.Counter()
    for c in out:
        mb[c["tier"]] += c["size"]
    print(f"{len(out)} candidates: " + ", ".join(f"tier {t} {by[t]} files {mb[t] / 2**20:.0f} MB" for t in sorted(by)))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
