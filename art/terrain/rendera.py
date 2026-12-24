"""
Renderar terrängens bilder till game/art/terrain/.

    python art/terrain/rendera.py        # allt som har ändrats
    python art/render.py terrang         # samma sak, tillsammans med resten av grafiken
    python art/terrain/rendera.py --packa   # lägger om bilderna i arken utan att rita om dem

Varje liten bild renderas för sig, i flera processer, och klistras sedan in i sitt ark. Ett helt ark
som en enda SVG tar många minuter, eftersom varje akvarellfilter då räknas över hela arkets yta.
SVG-källorna skrivs till art/out/svg/terrain/. Bilder vars SVG är oförändrad hämtas ur art/out/cache/.
"""
from __future__ import annotations

import hashlib
import io
import json
import os
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

ART = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(ART))

import resvg_py  # noqa: E402
from PIL import Image  # noqa: E402

CACHE = ART / "out" / "cache"
SVG = ART / "out" / "svg" / "terrain"
OUT = ART.parent / "game" / "art" / "terrain"


def _png(job: tuple[str, str, int]) -> tuple[str, bytes]:
    name, svg, zoom = job
    f = CACHE / (hashlib.sha1(f"{zoom}{svg}".encode()).hexdigest() + ".png")
    if not f.exists():
        data = bytes(resvg_py.svg_to_bytes(svg_string=svg, zoom=zoom))
        tmp = f.with_suffix(f".{os.getpid()}")
        tmp.write_bytes(data)
        os.replace(tmp, f)
    return name, f.read_bytes()


def render(jobs: list[tuple[str, str, int]]) -> dict[str, Image.Image]:
    """(namn, svg, zoom) -> bilder. Högst två tredjedelar av kärnorna, så att datorn går att använda."""
    CACHE.mkdir(parents=True, exist_ok=True)
    workers = max(1, min(len(jobs), (os.cpu_count() or 4) * 2 // 3))
    with ProcessPoolExecutor(workers) as ex:
        return {n: Image.open(io.BytesIO(b)).convert("RGBA") for n, b in ex.map(_png, jobs)}


def main() -> None:
    from terrain import mark, stigar, terrang, terrass

    SVG.mkdir(parents=True, exist_ok=True)
    textures = {**mark.build(), "mark_jord": stigar.jord()}
    strips = terrass.build()
    # Texturerna behövs bara i den storlek shadern läser: bruset i 1×, pigmentet i 2×.
    jobs = [(n, svg, 1 if n == "mark_brus" else 2) for n, svg in textures.items()]
    jobs += [(n, svg, 2) for n, svg in strips.items()]
    for sheet in terrang.sheets().values():
        jobs += [(s.name, s.canvas.to_svg(), 2) for s in sheet.sprites]
    for name, svg, _ in jobs:
        (SVG / f"{name}.svg").write_text(svg, encoding="utf-8")
    images = render(sorted(jobs, key=lambda j: -len(j[1]) if not j[0].startswith("mark_") else -10**9))

    for name in textures:
        suffix = "" if name == "mark_brus" else "@2x"
        images[name].convert("RGB").save(OUT / f"{name}{suffix}.png", optimize=True)
    # Avsatsens remsor: muren och slänten täcker, gräskanten är genomskinlig.
    for name in strips:
        (images[name] if name == "terrass_kant" else images[name].convert("RGB")).save(OUT / f"{name}@2x.png", optimize=True)
    pack(images)


def pack(images: dict[str, Image.Image]) -> None:
    """Arken och terrang.json."""
    from terrain import terrang

    where = {}
    for name, sheet in terrang.sheets().items():
        ark, where[name] = sheet.assemble(images)
        ark.save(OUT / f"{name}@2x.png", optimize=True)
        print(f"  terrain/{name}: {len(sheet.sprites)} bilder, {ark.width}×{ark.height}, {ark.width * ark.height * 16 / 3 / 1e6:.1f} MB i spelet")
    (OUT / "terrang.json").write_text(json.dumps(where, indent=1, ensure_ascii=False) + "\n", encoding="utf-8", newline="\n")


def packed() -> dict[str, Image.Image]:
    """Bilderna ur arken som de ligger nu, var och en på sin egen yta igen."""
    from terrain import terrang

    where = json.loads((OUT / "terrang.json").read_text(encoding="utf-8"))
    images = {}
    for name, sheet in terrang.sheets().items():
        ark = Image.open(OUT / f"{name}@2x.png").convert("RGBA")
        for s in sheet.sprites:
            (x, y, w, h), foot = where[name]["sprites"][s.name]["rect"], where[name]["sprites"][s.name]["foot"]
            images[s.name] = Image.new("RGBA", (s.canvas.width * 2, s.canvas.height * 2))
            images[s.name].paste(ark.crop((x * 2, y * 2, (x + w) * 2, (y + h) * 2)), (round(s.foot[0] - foot[0]) * 2, round(s.foot[1] - foot[1]) * 2))
    return images


if __name__ == "__main__":
    pack(packed()) if "--packa" in sys.argv else main()
