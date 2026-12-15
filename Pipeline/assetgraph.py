"""Shared, read-only model of the Pawns of Divinity asset tree and its Godot dependencies.

Standard library only. Used by validate_assets.py and build_registry.py.
All paths are repository-relative with forward slashes.
"""
from __future__ import annotations

import hashlib
import json
import os
import re
from dataclasses import dataclass, field
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
POLICY_PATH = Path(__file__).with_name("asset_policy.json")

RES = re.compile(r'res://[^"\'\s\)\]\},;<>|]+')
UID = re.compile(r'uid://[a-z0-9]+')
EXT_RES = re.compile(r'\[ext_resource[^\]]*?path="res://([^"]+)"[^\]]*\]')
EXT_UID = re.compile(r'\[ext_resource[^\]]*?uid="(uid://[a-z0-9]+)"[^\]]*\]')
HEADER_UID = re.compile(r'^\[gd_(?:scene|resource)[^\]]*uid="(uid://[a-z0-9]+)"', re.M)
IMPORT_UID = re.compile(r'^uid="(uid://[a-z0-9]+)"', re.M)

TEXT_EXT = {".tscn", ".tres", ".gd", ".cs", ".gdshader", ".gdshaderinc", ".godot", ".cfg", ".import", ".uid", ".json"}
BINARY_RES_EXT = {".scn", ".res"}
SOURCE_GRAPH_EXT = {".tscn", ".tres", ".scn", ".res", ".gd", ".cs", ".gdshader", ".gdshaderinc", ".godot"}
IMPORTABLE_EXT = {".glb", ".gltf", ".fbx", ".obj", ".blend", ".png", ".jpg", ".jpeg", ".tga", ".exr", ".hdr", ".webp",
                  ".svg", ".wav", ".ogg", ".mp3", ".ttf", ".otf"}
ART_EXT = IMPORTABLE_EXT | {".bin", ".tres", ".res", ".tscn", ".scn", ".gdshader", ".gdshaderinc", ".material", ".mesh", ".anim"}


def load_policy() -> dict:
    return json.loads(POLICY_PATH.read_text(encoding="utf8"))


@dataclass
class FileInfo:
    path: str
    ext: str
    size: int
    mtime: int
    ignored: bool          # inside a folder Godot skips (.gdignore) or an excluded folder
    res: list = field(default_factory=list)
    uids: list = field(default_factory=list)


class AssetGraph:
    """Filesystem scan plus a Godot-style dependency graph."""

    def __init__(self, root: Path = ROOT, policy: dict | None = None):
        self.root = Path(root)
        self.policy = policy or load_policy()
        self.files: dict[str, FileInfo] = {}
        self.lower: dict[str, str] = {}
        self.uid_defs: dict[str, set] = {}
        self.stale_uid_owners: set[str] = set()
        self._scan()
        self._uid_by_path = {o: u for u, os_ in self.uid_defs.items() for o in os_}

    # ---------- scanning ----------
    def _scan(self):
        skip = set(self.policy["scan_skip_dirs"])
        for dirpath, dirs, names in os.walk(self.root):
            rel_dir = os.path.relpath(dirpath, self.root).replace("\\", "/")
            rel_dir = "" if rel_dir == "." else rel_dir
            dirs[:] = [d for d in dirs if (f"{rel_dir}/{d}" if rel_dir else d) not in skip and d not in (".git", ".godot")]
            ignored = self._is_ignored_dir(rel_dir)
            for n in names:
                rel = f"{rel_dir}/{n}" if rel_dir else n
                full = os.path.join(dirpath, n)
                try:
                    st = os.stat(full)
                except OSError:
                    continue
                fi = FileInfo(rel, os.path.splitext(n)[1].lower(), st.st_size, int(st.st_mtime), ignored)
                self.files[rel] = fi
                self.lower[rel.lower()] = rel
        self.by_dir: dict[str, list[str]] = {}
        for rel in self.files:
            self.by_dir.setdefault(rel.rsplit("/", 1)[0] if "/" in rel else "", []).append(rel)
        for fi in self.files.values():
            if fi.ext in TEXT_EXT or fi.ext in BINARY_RES_EXT:
                self._read_refs(fi)
        # a .uid/.import whose resource no longer exists does not define a live UID
        for u in list(self.uid_defs):
            live = {o for o in self.uid_defs[u] if o in self.files}
            stale = self.uid_defs[u] - live
            if stale:
                self.stale_uid_owners.update(stale)
            if live:
                self.uid_defs[u] = live
            else:
                del self.uid_defs[u]

    _ignored_cache: dict = {}

    def _is_ignored_dir(self, rel_dir: str) -> bool:
        if rel_dir in self._ignored_cache:
            return self._ignored_cache[rel_dir]
        parts = rel_dir.split("/") if rel_dir else []
        result = False
        for i in range(len(parts) + 1):
            d = self.root.joinpath(*parts[:i])
            if (d / ".gdignore").exists() and i > 0:
                result = True
                break
        if not result and rel_dir:
            result = any(rel_dir == p or rel_dir.startswith(p + "/") for p in self.policy["not_imported_dirs"])
        self._ignored_cache[rel_dir] = result
        return result

    def _read_refs(self, fi: FileInfo):
        if fi.size > self.policy["max_scan_bytes"]:
            return
        try:
            raw = (self.root / fi.path).read_bytes()
        except OSError:
            return
        text = raw.decode("utf8", "replace") if fi.ext in TEXT_EXT else raw.decode("latin1")
        fi.res = sorted(set(RES.findall(text)))
        fi.uids = sorted(set(UID.findall(text)))
        m = None
        if fi.ext == ".uid":
            for u in fi.uids:
                self.uid_defs.setdefault(u, set()).add(fi.path[:-4])
        elif fi.ext == ".import":
            m = IMPORT_UID.search(text)
            if m:
                self.uid_defs.setdefault(m.group(1), set()).add(fi.path[:-7])
        elif fi.ext in (".tscn", ".tres"):
            m = HEADER_UID.search(text)
            if m:
                self.uid_defs.setdefault(m.group(1), set()).add(fi.path)

    # ---------- helpers ----------
    def text(self, path: str) -> str:
        return (self.root / path).read_text(encoding="utf8", errors="replace")

    def resolve(self, res_path: str) -> str | None:
        p = res_path[len("res://"):] if res_path.startswith("res://") else res_path
        p = p.split("::")[0]
        return self.lower.get(p.lower())

    def import_partners(self, path: str) -> list[str]:
        """Files a model's import produces or needs next to it (extracted textures)."""
        out = []
        if path.lower().endswith((".glb", ".gltf", ".fbx", ".blend")):
            stem = (path.rsplit(".", 1)[0] + "_").lower()
            d = path.rsplit("/", 1)[0] if "/" in path else ""
            for v in self.by_dir.get(d, ()):
                if v.lower().startswith(stem) and v.lower().endswith((".png", ".jpg", ".jpeg")):
                    out.append(v)
        return out

    def edges(self, path: str) -> set[str]:
        fi = self.files.get(path)
        if not fi:
            return set()
        out: set[str] = set()
        write_only = tuple(self.policy["write_only_prefixes"])
        if fi.ext in (".tscn", ".tres"):
            body = self.text(path)
            for p in EXT_RES.findall(body):
                t = self.resolve(p)
                if t:
                    out.add(t)
            for r in fi.res:
                t = self.resolve(r)
                if t:
                    out.add(t)
                else:
                    # a folder named by a property (Terrain3D data_directory): every file directly inside it
                    d = r[len("res://"):].split("::")[0].rstrip("/")
                    for k in self.by_dir:
                        if k.lower() == d.lower():
                            out.update(v for v in self.by_dir[k] if not v.endswith((".import", ".uid")))
        elif fi.ext in SOURCE_GRAPH_EXT or path == "project.godot":
            for r in fi.res:
                t = self.resolve(r)
                if t and not (fi.ext in (".cs", ".gd") and t.startswith(write_only)):
                    out.add(t)
            for u in fi.uids:
                if fi.ext in (".cs", ".gd"):
                    out.update(self.uid_defs.get(u, ()))
        for rule in self.policy["dynamic_loads"]:
            if rule["from"] == path:
                sfx = tuple(x.lower() for x in rule.get("suffixes", [])) or None
                for pre in rule["prefixes"]:
                    pl = pre.lower()
                    for k, v in self.lower.items():
                        if k.startswith(pl) and not k.endswith((".import", ".uid", ".md")) and not self.files[v].ignored \
                                and (sfx is None or k.endswith(sfx)):
                            out.add(v)
        if fi.ext == ".gltf":
            # .gltf names its buffers and images by relative uri
            base = path.rsplit("/", 1)[0] + "/" if "/" in path else ""
            try:
                doc = json.loads(self.text(path))
            except ValueError:
                doc = {}
            for item in doc.get("buffers", []) + doc.get("images", []):
                uri = item.get("uri", "")
                if uri and not uri.startswith("data:"):
                    t = self.resolve(base + uri.replace("%20", " "))
                    if t:
                        out.add(t)
        # binary resources whose dependencies Godot stores by path only (read once with godot_deps.gd)
        for dep in self.policy.get("binary_path_dependencies", {}).get("files", {}).get(path, []):
            t = self.resolve(dep)
            if t:
                out.add(t)
        out.update(self.import_partners(path))
        return out

    def closure(self, roots: list[str]) -> tuple[set[str], dict[str, str]]:
        seen: set[str] = set()
        parent: dict[str, str] = {}
        stack = [r for r in roots if r in self.files]
        while stack:
            p = stack.pop()
            if p in seen:
                continue
            seen.add(p)
            for t in self.edges(p):
                if t not in seen:
                    parent.setdefault(t, p)
                    stack.append(t)
        return seen, parent

    def runtime_roots(self) -> list[str]:
        roots = list(self.policy["runtime_roots"])
        for pre in self.policy["runtime_root_globs"]:
            roots += [p for p in self.files if p.startswith(pre["prefix"]) and self.files[p].ext in pre["ext"]]
        return roots

    def dev_roots(self) -> list[str]:
        roots = self.runtime_roots()
        for pre in self.policy["dev_root_globs"]:
            roots += [p for p in self.files if p.startswith(pre["prefix"]) and self.files[p].ext in pre["ext"]]
        return roots

    def is_legacy(self, path: str) -> bool:
        import fnmatch
        for pat in self.policy["legacy_prefixes"]:
            if ("*" in pat and fnmatch.fnmatch(path, pat + "*")) or path.startswith(pat):
                return True
        return False

    def chain(self, p: str, parent: dict[str, str], limit: int = 6) -> str:
        c = [p]
        while c[-1] in parent and len(c) < limit:
            c.append(parent[c[-1]])
        return " <- ".join(c)

    def sha256(self, path: str) -> str:
        h = hashlib.sha256()
        with open(self.root / path, "rb") as f:
            for block in iter(lambda: f.read(1 << 20), b""):
                h.update(block)
        return h.hexdigest()

    def import_settings(self, path: str) -> dict:
        imp = self.root / (path + ".import")
        if not imp.exists():
            return {}
        out, section = {}, ""
        for line in imp.read_text(encoding="utf8", errors="replace").splitlines():
            line = line.strip()
            if line.startswith("["):
                section = line.strip("[]")
                continue
            if "=" in line and section in ("remap", "params"):
                k, v = line.split("=", 1)
                if section == "remap" and k in ("importer", "type"):
                    out[k] = v.strip('"')
                elif section == "params" and k in self.policy["registry_import_params"]:
                    out[k] = v.strip('"')
        return out

    def uid_of(self, path: str) -> str | None:
        return self._uid_by_path.get(path)
