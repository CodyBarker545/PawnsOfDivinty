"""Runtime asset locations and output guards for local pipeline tools (Python 3 standard library only).

Mirrors Scripts/Gameplay/Levels/CharacterAssetPaths.cs so tools and the game agree on where assets live.
Tools import it with:  sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "Pipeline"))
"""
from __future__ import annotations

import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CHARACTERS = ROOT / "Assets" / "Characters"
WEAPONS = ROOT / "Assets" / "Weapons"

# Legacy MobaBeta model names -> owner folder (same table as CharacterAssetPaths.LegacyOwners)
LEGACY_OWNERS = {
    "AssassinTextured": "HoodedAssassin", "Assassin": "HoodedAssassin", "GentleGuardian": "GentleGuardian",
    "Nigel": "Nigel", "Colossus": "GraveboundColossus", "SpiritGuardian": "BeothukSpiritGuardian",
    "TimeWeaver": "TimeWeaver",
}
ROSTER = ["HoodedAssassin", "GentleGuardian", "Nigel", "GraveboundColossus", "BeothukSpiritGuardian"]


def is_legacy(name: str) -> bool:
    return name in LEGACY_OWNERS


def owner(name: str) -> str:
    """Owner folder for a model or clip name: N64Nigel -> Nigel, Colossus -> GraveboundColossus."""
    return LEGACY_OWNERS.get(name) or (name[3:] if name.startswith("N64") else name)


def folder(name: str) -> Path:
    return CHARACTERS / owner(name)


def model(name: str) -> Path:
    return folder(name) / "Models" / ("Legacy" if is_legacy(name) else "") / f"{name}.glb"


def cinematic(name: str) -> Path:
    return folder(name) / "Animations" / "Cinematic" / f"{name}.scn"


def mixamo_library(name: str) -> Path:
    return folder(name) / "Animations" / "Mixamo" / ("Legacy" if is_legacy(name) else "") / f"{name}.tres"


def textures(name: str) -> Path:
    return folder(name) / "Textures"


def roster_models() -> list[Path]:
    """The current N64 champion models (was Assets/Characters/Generated/N64*.glb)."""
    return sorted(p for p in CHARACTERS.glob("*/Models/N64*.glb"))


def legacy_models() -> list[Path]:
    """Legacy MobaBeta models (was Assets/Characters/MobaBeta/*.glb)."""
    return sorted(CHARACTERS.glob("*/Models/Legacy/*.glb"))


MIXAMO_MANIFEST = CHARACTERS / "Shared" / "Animations" / "MixamoBakeManifest.json"


# ---- output guard ---------------------------------------------------------------------------------------

def allow_overwrite(argv: list[str] | None = None) -> bool:
    return "--allow-overwrite" in (sys.argv if argv is None else argv)


def guard_output(path: Path | str, overwrite: bool | None = None) -> Path:
    """Refuse writes that the asset policy forbids; return the resolved path.

    - never into SourceAssets/ (original and editable source is read-only for tools);
    - only into Assets/ or artifacts/ inside the repository;
    - an existing file under Assets/ is replaced only with --allow-overwrite (artifacts/ is scratch space).
    """
    p = Path(path)
    p = (ROOT / p).resolve() if not p.is_absolute() else p.resolve()
    try:
        rel = p.relative_to(ROOT).as_posix()
    except ValueError:
        raise SystemExit(f"refusing to write outside the repository: {p}")
    if rel.startswith("SourceAssets/"):
        raise SystemExit(f"refusing to write into SourceAssets: {rel}")
    if not rel.startswith(("Assets/", "artifacts/")):
        raise SystemExit(f"refusing to write outside Assets/ and artifacts/: {rel}")
    if rel.startswith("Assets/") and p.exists() and not (allow_overwrite() if overwrite is None else overwrite):
        raise SystemExit(f"{rel} exists; pass --allow-overwrite to replace it (keep a copy first)")
    p.parent.mkdir(parents=True, exist_ok=True)
    return p
