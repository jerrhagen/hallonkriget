"""
Hjulspåren (game/View/Traces.cs): två band som går runt i sidled utan skarv, ett efter ett grovt däck med klackar och ett smalt
efter en cykel eller ett järnskott kärrhjul. Spelet drar ut bandet efter hjulet, bildruta för bildruta, så det finns inga bitar.

    python3 art/terrain/hjulspar.py        # game/art/terrain/hjulspar@2x.png

Bandet är LANGD världspixlar innan det börjar om. Det breda ligger i bildens övre halva och det smala i den nedre, med mitten
mitt i halvan (RAD hög). Måtten står också i Traces.cs.
"""
from __future__ import annotations

import io
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

import numpy as np  # noqa: E402
import resvg_py  # noqa: E402
from PIL import Image  # noqa: E402

from terrain.rit import Canvas, group_wash, stroke  # noqa: E402

LANGD, RAD = 256, 16
OVER = 64          # så långt tonas slutet över i början
KLACK = 6.4        # avståndet mellan klackarna, jämnt delbart i LANGD
OUT = Path(__file__).resolve().parent.parent.parent / "game" / "art" / "terrain"


def _band(w: float, klackar: bool, seed: int) -> Canvas:
    """Nedtryckt jord med märken efter däcket, och några strån som har vikt sig i kanten. Bandet går långt utanför bilden åt båda hållen."""
    langd = LANGD + OVER
    c = Canvas(langd, RAD, seed=seed)
    r, y = c.rng, RAD / 2
    group_wash(c, [([(-20, y - w), (langd + 20, y - w), (langd + 20, y + w), (-20, y + w)], "#7b6440", 0.62)], wet=1.1, grain=1.2, amp=0.5)
    if klackar:
        for k in range(-1, int(langd / KLACK) + 2):
            x = k * KLACK
            c.ink([(x, y - w + 0.6), (x + 2.6, y), (x, y + w - 0.6)], width=1.3, opacity=0.42, amp=0.25)
    else:
        for s in (-1, 1):
            c.ink([(-20, y + s * w * 0.8), (langd + 20, y + s * w * 0.8)], width=0.7, opacity=0.34, amp=0.4)
    x = -4.0
    while x < langd:
        s = r.choice([-1, 1])
        stroke(c, [(x, y + s * (w + 0.8)), (x + r.uniform(3, 6), y + s * (w + 1.6))], 0.8, r.choice(["#a7a65a", "#6f7b3f"]), 0.6, amp=0.2)
        x += r.uniform(4, 13)
    return c


def _runt(svg: str) -> np.ndarray:
    """Tonar över slutet i början, i förmultiplicerade färger, så att bandet går runt."""
    bild = Image.open(io.BytesIO(bytes(resvg_py.svg_to_bytes(svg_string=svg, zoom=2, skip_system_fonts=True)))).convert("RGBA")
    a = np.asarray(bild).astype(float) / 255
    a[..., :3] *= a[..., 3:]
    n, o = LANGD * 2, OVER * 2
    t = np.linspace(0, 1, o)[None, :, None]
    ut = a[:, :n].copy()
    ut[:, :o] = a[:, n:n + o] * (1 - t) + a[:, :o] * t
    ut[..., :3] /= np.maximum(ut[..., 3:], 1e-4)
    return ut


def build() -> dict[str, str]:
    band = [_runt(_band(3.6, True, 9430).to_svg()), _runt(_band(2.2, False, 9435).to_svg())]
    Image.fromarray((np.clip(np.concatenate(band), 0, 1) * 255).round().astype(np.uint8)).save(OUT / "hjulspar@2x.png", optimize=True)
    print("  terrain/hjulspar: två band, 256 världspixlar långa")
    return {}


if __name__ == "__main__":
    build()
