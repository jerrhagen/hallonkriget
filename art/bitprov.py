"""
Visar hur byggkitet delar ett hus i bitar (kit/bitar.py): marken grön, husen röda och sakerna i var sin färg med sin fot.

    python3 art/bitprov.py kvarnen boden          # -> art/out/bitprov.png
    python3 art/bitprov.py --lista kvarnen        # skriver också ut bitarna
"""
from __future__ import annotations

import importlib
import os
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

ART = Path(__file__).resolve().parent
sys.path.insert(0, str(ART))

from kit import bitar, building  # noqa: E402

SKALA = 1
FARGER = ["#2f6fb0", "#d08a1e", "#7a4fa8", "#1f9a8a", "#c04f86", "#6b7d1f", "#40506b", "#a8502a"]


def visa(c, namn: str, lista: bool) -> Image.Image:
    alla = bitar.ordna(c)
    ut = Image.new("RGBA", (c.width * SKALA, c.height * SKALA + 16), "#e9e2cf")
    rita = ImageDraw.Draw(ut)
    if lista:
        print(f"== {namn} {c.width}x{c.height}")
    n = 0
    for i, b in enumerate(alla):
        r = b.ram()
        if lista:
            print(f"  {i:2} {b.slag:4} {b.namn or '(ritat för hand)':22} ram {[round(v) for v in r] if r else None} fot {[(round(x), round(y)) for x, y in b.fot]}"
                  + (f" sten {[(round(a[0]), round(a[1]), round(q[0]), round(q[1]), v) for a, q, v in b.sten]} steg {b.steg}" if b.slag == "hus" else ""))
        if not b.body:
            continue
        im = bitar._rit(bitar.svg_av(c, b.body), SKALA)
        a = np.array(im).astype(float)
        farg = "#4d8a2f" if b.slag == "mark" else "#b3342a" if b.slag == "hus" else FARGER[n % len(FARGER)]
        n += b.slag == "sak"
        t = np.array([int(farg[k:k + 2], 16) for k in (1, 3, 5)])
        a[..., :3] = a[..., :3] * 0.45 + t * 0.55
        ut.alpha_composite(Image.fromarray(a.astype(np.uint8)))
    for b in alla:
        if b.slag == "sak":
            for x, y in b.fot:
                rita.ellipse([x * SKALA - 4, y * SKALA - 4, x * SKALA + 4, y * SKALA + 4], fill="#000")
        for a, q, _ in b.sten:
            rita.line([a[0] * SKALA, a[1] * SKALA, q[0] * SKALA, q[1] * SKALA], fill="#00f", width=3)
    rita.text((4, c.height * SKALA + 2), namn, fill="#000")
    return ut


def ett(jobb) -> Image.Image:
    n, f, stomme, lista = jobb
    draw = importlib.import_module(f"buildings.{n}").draw
    c = building.dressed(draw, f, 0, stomme)
    if not stomme:
        building.finished(c)
    return visa(c, f"{n}_{f}" + ("_stomme" if stomme else ""), lista and f == "torpet")


def main() -> None:
    lista = "--lista" in sys.argv
    jobb = [(n, f, stomme, lista) for n in sys.argv[1:] if not n.startswith("--") for f in ("torpet", "storgarden") for stomme in (False, True)]
    with ProcessPoolExecutor(os.cpu_count()) as pool:
        bilder = list(pool.map(ett, jobb))
    w, h = max(b.width for b in bilder), max(b.height for b in bilder)
    ark = Image.new("RGBA", (w * 4, h * ((len(bilder) + 3) // 4)), "#e9e2cf")
    for i, b in enumerate(bilder):
        ark.paste(b, (i % 4 * w, i // 4 * h))
    (ART / "out").mkdir(exist_ok=True)
    ark.convert("RGB").save(ART / "out" / "bitprov.png")


if __name__ == "__main__":
    main()
