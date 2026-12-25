"""
Visar bygget av ett hus som en serie, ur samma bilder och tidkarta som spelet använder (husbygge.gdshader),
som på plan mark. I spelet och i en backe: Vyprov --scen=bygge:smedjan --lutar=framat --steg=12.

    python art/byggprov.py stugan_torpet smedjan_torpet     # -> art/out/byggprov.jpg
"""
from __future__ import annotations

import sys
from pathlib import Path

import numpy as np
from PIL import Image

ART = Path(__file__).resolve().parent
sys.path.insert(0, str(ART))

from husmatt import hel, hel_tid  # noqa: E402
STEG = [(0, .6), (1, .5), (2, .35), (2, .95), (3, .3), (3, .8), (4, .4), (4, .9), (5, .5), (6, .6), (7, .35), (7, .85)]


def bild(namn: str, skede: int, t: float) -> Image.Image:
    p = [1.0 if i < skede else t if i == skede else 0.0 for i in range(8)]
    klar, stomme = (np.array(hel(namn + s).resize(hel_tid(namn).size)).astype(float) for s in ("", "_stomme"))
    tid = np.array(hel_tid(namn)).astype(float)

    def framme(kanal, forsta, langd, mask):
        k = np.clip(np.floor((kanal - 1) / langd), 0, 7).astype(int)
        lokal = ((kanal - 1) - k * langd) / (langd - 1)
        return mask & (np.array(p + [0] * 8)[np.clip(k + forsta, 0, 15)] >= np.maximum(lokal, 0.004))
    r, g, b, a = (tid[..., i] for i in range(4))
    ut = np.zeros_like(klar)
    if p[0] > 0.1:
        ut[a < 230] = [168, 146, 112, 255]
    syns = framme(r, 0, 80, r > 0) | ((r == 0) & (p[0] > 0.1))
    ut[syns] = stomme[syns]
    ljus = (klar[..., :3] @ [0.3, 0.59, 0.11]) / 255
    ratt = np.stack([np.clip(0.35 + ljus * 1.5, 0, 1) * k for k in (226, 190, 136)] + [klar[..., 3]], -1)
    tra, hal, slat = (framme(g - q, 3, 80, (g > q) & (g <= q + 80)) for q in (0, 84, 168))
    ut[tra] = ratt[tra]
    ut[hal] = [60, 46, 38, 255]
    ut[slat] = [220, 184, 130, 255]
    fardig = framme(b, 3, 50, b > 0) | ((b == 0) & (p[7] > 0.95))
    ut[fardig] = klar[fardig]
    im = Image.new("RGB", (klar.shape[1], klar.shape[0]), "#a9b36a")
    lager = Image.fromarray(ut.astype(np.uint8))
    im.paste(lager, (0, 0), lager)
    return im


def main() -> None:
    rader = [[bild(n, s, t) for s, t in STEG] for n in sys.argv[1:]]
    w, h = max(r[0].width for r in rader), max(r[0].height for r in rader)
    n = 6
    ark = Image.new("RGB", (w * n, h * len(rader) * 2), "#a9b36a")
    for j, r in enumerate(rader):
        for i, im in enumerate(r):
            ark.paste(im, (i % n * w, (j * 2 + i // n) * h + h - im.height))
    (ART / "out").mkdir(exist_ok=True)
    ark.save(ART / "out" / "byggprov.jpg", quality=88)


if __name__ == "__main__":
    main()
