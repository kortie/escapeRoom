#!/usr/bin/env python3
"""Poly Haven의 CC0 소재를 받는다. 받은 원본은 저장소에 넣지 않는다.

  python -I tools/art/fetch_polyhaven.py <받을 폴더> models:이름,이름 textures:이름 hdris:이름
"""
import json, sys, urllib.request
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path, PurePosixPath

OUT = Path(sys.argv[1])
HEAD = {"User-Agent": "asset-fetch/1.0"}


def get(url):
    if not url.startswith(("https://dl.polyhaven.org/", "https://api.polyhaven.com/")): raise ValueError("뜻밖의 주소: " + url)
    with urllib.request.urlopen(urllib.request.Request(url, headers=HEAD), timeout=120) as r: return r.read()


def put(folder, rel, url):
    parts = PurePosixPath(rel).parts
    if ".." in parts or rel.startswith("/"): raise ValueError("위험한 경로: " + rel)
    path = folder.joinpath(*parts)
    if path.exists(): return
    path.parent.mkdir(parents=True, exist_ok=True); path.write_bytes(get(url))


def fetch(job):
    kind, name = job; folder = OUT / kind / name
    try:
        files = json.loads(get(f"https://api.polyhaven.com/files/{name}"))
        if kind == "models":
            g = files["gltf"]["1k"]["gltf"]; put(folder, f"{name}.gltf", g["url"])
            for rel, f in g["include"].items(): put(folder, rel, f["url"])
        elif kind == "textures":
            for key, short in (("Diffuse", "diff"), ("nor_gl", "nor"), ("arm", "arm")): put(folder, f"{name}_{short}.jpg", files[key]["2k"]["jpg"]["url"])
        else: put(folder, f"{name}.hdr", files["hdri"]["2k"]["hdr"]["url"])
        return f"{kind}/{name} {sum(f.stat().st_size for f in folder.rglob('*') if f.is_file()) // 2 ** 20}MB"
    except Exception as e: return f"실패 {kind}/{name}: {e!r}"


if __name__ == "__main__":
    jobs = [(a.split(":")[0], n) for a in sys.argv[2:] for n in a.split(":")[1].split(",")]
    with ThreadPoolExecutor(12) as pool: print("\n".join(pool.map(fetch, jobs)))
