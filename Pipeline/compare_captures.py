"""Compare two capture folders made by capture_regression.ps1.

Usage: python Pipeline/compare_captures.py BEFORE_DIR AFTER_DIR [--threshold 0.5]
Prints, for each PNG present in both folders, the mean absolute pixel difference (0-255) and the share of
pixels that changed by more than 24 levels; writes a diff image next to AFTER_DIR/diff_<name>.png.
Exit 1 when any image exceeds --threshold (mean difference) or is missing. Needs Pillow and numpy.
Animated scenes are not frame-locked, so small non-zero values are normal; review anything above the threshold.
"""
import argparse
import sys
from pathlib import Path

import numpy as np
from PIL import Image


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("before")
    ap.add_argument("after")
    ap.add_argument("--threshold", type=float, default=0.5)
    a = ap.parse_args()
    before, after = Path(a.before), Path(a.after)
    bad = 0
    names = sorted({p.name for p in before.glob("*.png") if not p.name.startswith("diff_")})
    for n in names:
        q = after / n
        if not q.exists():
            print(f"MISSING  {n}")
            bad += 1
            continue
        x = np.asarray(Image.open(before / n).convert("RGB"), dtype=np.int16)
        y = np.asarray(Image.open(q).convert("RGB"), dtype=np.int16)
        if x.shape != y.shape:
            print(f"SIZE     {n} {x.shape} -> {y.shape}")
            bad += 1
            continue
        d = np.abs(x - y)
        mean = float(d.mean())
        changed = float((d.max(axis=2) > 24).mean() * 100)
        flag = "CHANGED " if mean > a.threshold else "same    "
        bad += mean > a.threshold
        print(f"{flag} {n:34s} mean {mean:6.2f}  pixels>24: {changed:5.2f}%")
        if mean > 0:
            Image.fromarray(np.clip(d.max(axis=2) * 4, 0, 255).astype(np.uint8)).save(after / f"diff_{n}")
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main())
