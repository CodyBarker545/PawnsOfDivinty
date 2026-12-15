"""Build seamless hand-palette terrain tiles with Pillow and NumPy."""

from pathlib import Path
import sys

import numpy as np
from PIL import Image


SIZE = 128
ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "Pipeline"))
import asset_paths  # noqa: E402  output guard (no SourceAssets writes; --allow-overwrite to replace)
OUTPUT = ROOT / "Assets/Levels/CliffsideArenaHollowCourt/Zones/RetroTerrain"
Y, X = np.indices((SIZE, SIZE))


def noise(rng, cells):
    samples = rng.random((cells, cells))
    x, y = X * cells / SIZE, Y * cells / SIZE
    ix, iy = x.astype(int), y.astype(int)
    tx, ty = x - ix, y - iy
    tx, ty = tx * tx * (3 - 2 * tx), ty * ty * (3 - 2 * ty)
    right, down = (ix + 1) % cells, (iy + 1) % cells
    top = samples[iy, ix] * (1 - tx) + samples[iy, right] * tx
    bottom = samples[down, ix] * (1 - tx) + samples[down, right] * tx
    return top * (1 - ty) + bottom * ty


def strokes(rng, count, max_length):
    marks = np.zeros((SIZE, SIZE))
    shadow = np.zeros_like(marks)
    for _ in range(count):
        x, y = rng.integers(0, SIZE, size=2)
        length = rng.integers(2, max_length + 1)
        direction = rng.choice([-1, 1])
        strength = rng.uniform(0.4, 1.0)
        for i in range(length):
            px = (x + direction * round(1.7 * (i / length) ** 1.5)) % SIZE
            py = (y - i) % SIZE
            marks[py, px] = max(marks[py, px], strength * (0.75 + 0.25 * i / length))
            shadow[(py + 1) % SIZE, (px + 1) % SIZE] = strength * 0.5
    return marks, shadow


def chips(rng, grid_size):
    # Jittered, periodic cells give the stone asymmetric edges without a brick pattern.
    nearest = np.full(X.shape, np.inf)
    second = nearest.copy()
    shade = np.zeros(X.shape)
    step = SIZE / grid_size
    for x in range(grid_size):
        for y in range(grid_size):
            cx = (x + rng.uniform(0.13, 0.87)) * step
            cy = (y + rng.uniform(0.13, 0.87)) * step
            dx = (X - cx + SIZE / 2) % SIZE - SIZE / 2
            dy = (Y - cy + SIZE / 2) % SIZE - SIZE / 2
            distance = np.abs(dx + 0.38 * dy) + 1.14 * np.abs(dy)
            first = distance < nearest
            second = np.where(first, nearest, np.minimum(second, distance))
            nearest = np.where(first, distance, nearest)
            shade = np.where(first, rng.uniform(-0.28, 0.28), shade)
    border = np.clip((second - nearest) / (step * 0.28), 0, 1)
    stones = np.clip(1.8 - nearest / (step * 0.43), 0, 1) * border
    return stones, shade


def save(name, tone, height, roughness, dark, light, relief):
    tone = np.round(np.clip(tone, 0, 1) * 12) / 12
    albedo = np.asarray(dark) + tone[:, :, None] * (np.asarray(light) - dark)
    surface = np.dstack((albedo, np.clip(height, 0, 1) * 255))
    dx = (np.roll(height, -1, axis=1) - np.roll(height, 1, axis=1)) * relief
    dy = (np.roll(height, -1, axis=0) - np.roll(height, 1, axis=0)) * relief
    normal = np.dstack((-dx, dy, np.ones(X.shape)))
    normal /= np.linalg.norm(normal, axis=2, keepdims=True)
    packed = np.dstack(((normal * 0.5 + 0.5) * 255, np.clip(roughness, 0, 1) * 255))
    for data, suffix in [(surface, "AlbedoHeight"), (packed, "NormalRoughness")]:
        Image.fromarray(np.rint(data).astype(np.uint8)).save(asset_paths.guard_output(OUTPUT / f"{name}{suffix}.png"))


def main():
    OUTPUT.mkdir(parents=True, exist_ok=True)
    rng = np.random.default_rng(18475)
    for name, dark, light in [
        ("Meadow", (54, 58, 32), (139, 145, 86)),
        ("Moss", (30, 40, 30), (108, 122, 69)),
    ]:
        broad, tufts, grain = noise(rng, 5), noise(rng, 17), noise(rng, 53)
        blades, shade = strokes(rng, 540 if name == "Meadow" else 385, 6)
        tone = 0.14 + broad * 0.39 + tufts * 0.27 + grain * 0.14 + blades * 0.21 - shade * 0.16
        height = 0.22 + tufts * 0.31 + grain * 0.08 + blades * 0.15
        save(name, tone, height, 0.89 + tufts * 0.09, dark, light, 1.1)

    for name, dark, light, cells in [
        ("Trail", (53, 45, 35), (149, 133, 107), 19),
        ("Slate", (43, 45, 42), (142, 147, 143), 8),
    ]:
        broad, grain = noise(rng, 7), noise(rng, 59)
        stones, shade = chips(rng, cells)
        tone = 0.15 + broad * 0.37 + grain * 0.18 + stones * (0.17 + shade)
        height = 0.22 + broad * 0.15 + stones * 0.30 + grain * 0.05
        save(name, tone, height, 0.86 + grain * 0.12, dark, light, 1.12)


if __name__ == "__main__":
    main()
