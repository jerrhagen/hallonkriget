"""
Bygdens tidning: pappret och pressfotona.

    python art/render.py berattelse.tidning

    tidning_ark.webp            förstasidan, vikt på mitten och lagd på bordet, 2×. Måtten står i tidning.json
    tidning_<uppdrag>.webp      fotot: en bit av bilden efter uppdraget, i svartvitt raster. Kräver att den är ritad,
                                utom för dem i EGNA, som ritas här

All text på sidan skrivs av game/Ui/NewspaperSheet.cs. Här finns bara papper, vecket och skuggan under.
"""
from __future__ import annotations

import json
import math
import re
import tempfile
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

from goods.pensel import Ikon
from svglib import smooth_path

ARK = (1010, 684)           # hela bilden, med skuggan
PAPPER = (14, 10, 980, 656) # x, y, bredd och höjd för pappret i den
FOTO = (440, 266)

# Vad fotografen fick med: vänster kant, överkant och bredd i bilden efter uppdraget (1280 × 720).
UTSNITT = {
    "midsommar": (822, 117, 445), "prasten": (552, 344, 462), "stenbacken": (616, 196, 640), "skrothogen": (380, 285, 600), "gassen": (640, 163, 640),
    "kalla_natter": (394, 400, 500), "hallonsnaret": (858, 245, 405), "flaskkavalleriet": (318, 250, 642), "kaffebrist": (688, 352, 590), "mobilisering": (118, 74, 440),
}


# Foton där bilden efter uppdraget ritas om utan det som blir fel när resten är bortskuret. I bilderboken står vakten
# vid Torpets hönshus. I utsnittet finns bara Storgården kvar, och då stod Torpets folk hos grannen.
EGNA = {"gassen": {"vakten": False}}


def _ark() -> str:
    """Tidningspapper: gråvitt, lite gulnat i kanterna, med ett veck tvärs över och trycket på baksidan som skymtar."""
    w, h = ARK
    x0, y0, b, hh = PAPPER
    c = Ikon(1889, w, h, fx=1.0)
    r = c.rng
    x1, y1 = x0 + b, y0 + hh
    kant = [(x0, y0 + 2), (x0 + b * .3, y0), (x0 + b * .7, y0 + 1.5), (x1, y0), (x1 + 1.5, y0 + hh * .5), (x1 - 1, y1), (x0 + b * .6, y1 - 1.5), (x0 + b * .3, y1 + 1), (x0 + 1, y1 - 1), (x0 - 1, y0 + hh * .5)]
    d = "M" + "L".join(f"{x:.1f},{y:.1f}" for x, y in kant) + "Z"
    c.raw(f'<defs><filter id="sk" x="-5%" y="-5%" width="112%" height="112%"><feGaussianBlur stdDeviation="6"/></filter></defs>'
          f'<path d="{d}" transform="translate(5 9)" fill="#2a1a0e" opacity=".5" filter="url(#sk)"/>')
    # De undre sidorna sticker ut en aning nedtill, där tidningen är vikt
    for i, f in ((2, "#cfc8b4"), (1, "#dcd5c2")):
        c.raw(f'<path d="{d}" transform="translate({i * 1.4} {i * 2.4})" fill="{f}" stroke="#6b6152" stroke-width=".8"/>')
    c.raw(f'<clipPath id="ark"><path d="{d}"/></clipPath><g clip-path="url(#ark)"><rect width="{w}" height="{h}" fill="#ebe6d8"/>')
    for _ in range(26):
        x, y = r.uniform(x0, x1), r.uniform(y0, y1)
        a, q = r.uniform(60, 190), r.uniform(30, 90)
        pts = [(x + a * math.cos(t * math.tau / 9) * r.uniform(.7, 1.1), y + q * math.sin(t * math.tau / 9) * r.uniform(.7, 1.1)) for t in range(9)]
        c.raw(f'<path d="{smooth_path(pts, True)}" fill="{r.choice(("#ded6c0", "#f3efe4", "#e2dac6"))}" opacity=".35" filter="url(#sk)"/>')
    # Baksidans spalter lyser igenom, precis så att man anar dem
    for sp in range(5):
        xx = x0 + 34 + sp * 190
        y = y0 + 130.0
        while y < y1 - 30:
            c.line((xx, y), (xx + r.uniform(120, 160), y), width=3.2, color="#c9c1ae", opacity=.16)
            y += 9 if r.random() > .1 else 20
    c.raw("</g>")
    c.ink(kant, closed=True, width=1.1, color="#5a5042", opacity=.8, taper=False, amp=.3)
    return c.to_svg()


def _raster(bild: Image.Image) -> Image.Image:
    """Ett pressfoto: gråskala med mer kontrast, och tryckets punkter i 45 grader."""
    g = np.asarray(bild.convert("L").filter(ImageFilter.UnsharpMask(2, 90, 2)), dtype=np.float32) / 255
    lo, hi = np.percentile(g, (2, 98))
    g = np.clip((g - lo) / (hi - lo), 0, 1) ** .92
    h, w = g.shape
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    k = math.tau / 5.2 / math.sqrt(2)
    troskel = (np.cos((x + y) * k) + np.cos((x - y) * k)) / 4 + .5
    punkt = np.clip((g * 1.06 - .03 - troskel) * 5 + .5, 0, 1)
    ton = .52 * punkt + .48 * g
    ton = np.clip(ton + np.random.default_rng(1958).normal(0, .018, ton.shape), 0, 1)[..., None]
    svart, papper = np.array([44, 39, 35]), np.array([232, 226, 212])
    return Image.fromarray((svart + (papper - svart) * ton).astype(np.uint8))


def _egen(namn: str) -> Image.Image:
    """Bilden efter uppdraget, ritad en gång till för fotografen. Den sparas inte i spelet."""
    from berattelse.bilder import rita
    with tempfile.TemporaryDirectory() as mapp:
        rita(f"{namn}_efter", mapp, **EGNA[namn])
        return Image.open(Path(mapp) / f"{namn}_efter.webp").convert("RGB")


def bygg(mapp: Path) -> None:
    import resvg_py
    import io
    mapp.mkdir(parents=True, exist_ok=True)
    png = resvg_py.svg_to_bytes(svg_string=re.sub(r"\s+$", "", _ark()), zoom=2)
    Image.open(io.BytesIO(bytes(png))).save(mapp / "tidning_ark.webp", quality=88, method=6)
    fb, fh = FOTO
    for namn, (x, y, b) in UTSNITT.items():
        hel = _egen(namn) if namn in EGNA else Image.open(mapp / f"{namn}_efter.webp").convert("RGB")
        k = hel.width / 1280
        bit = hel.crop((round(x * k), round(y * k), round((x + b) * k), round((y + b * fh / fb) * k))).resize((fb * 2, fh * 2), Image.LANCZOS)
        _raster(bit).save(mapp / f"tidning_{namn}.webp", quality=72, method=6)
    (mapp / "tidning.json").write_text(json.dumps({"ark": list(ARK), "papper": list(PAPPER), "foto": list(FOTO)}) + "\n", encoding="utf-8", newline="\n")
    print("  berattelse/tidning")
