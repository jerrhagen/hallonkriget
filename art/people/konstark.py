"""
Arket över stridens egna rörelser (konster.py) och reaktionerna: var och en bild för bild, från vilka håll man vill, i spelets
storlek gånger två. Träffen har en röd punkt, och det som hörs en blå.

    python3 art/people/konstark.py ut.png                                         # alla nya rörelser, från sidan
    python3 art/people/konstark.py ut.png --ror=rafsslag_volt --vyer=alla          # en rörelse från alla fem hållen
    python3 art/people/konstark.py ut.png --figur=t_rafsbrigaden --ror=rafsslag    # en annan figur
"""
from __future__ import annotations

import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

ART = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(ART))

from PIL import Image, ImageDraw  # noqa: E402

from people import folk  # noqa: E402
from people.docka import satt_ihop  # noqa: E402
from people.vinklar import vrid_varv  # noqa: E402

SKALA = 0.84
VYER = ("sida", "f45", "fram", "b45", "bak")
GRON = "#96a45f"


def _rigg(figur: str):
    if figur in folk.RIGG.figurer:
        return folk.RIGG, [folk.RIGG]
    from animals import djur
    return djur.RIGG, [djur.RIGG, folk.RIGG]


def rad(figur: str, ror: str, vy: str, skala: float = SKALA, bredd: int = 0, hojd: int = 0, namn: bool = True, bilder=None):
    """Rörelsen bild för bild i en remsa."""
    rigg, riggar = _rigg(figur)
    f = rigg.figurer[figur]
    r = rigg.rorelser[f.skelett][ror.partition("+")[2] or ror]
    bredd = bredd or round(max(f.hojd * 1.15, f.skugga * 1.5) * skala)
    hojd = hojd or round(f.hojd * 1.75 * skala)
    val = list(bilder or range(r.bilder))
    im = Image.new("RGBA", (bredd * len(val), hojd), GRON)
    d = ImageDraw.Draw(im)
    for i, b in enumerate(val):
        v, spegel = vrid_varv(vy, r.varv[min(b, len(r.varv) - 1)] if r.varv else 0)
        satt_ihop(rigg, figur, v, ror, b, zoom=skala, fot=((i + 0.45) * bredd / skala, (hojd - 14) / skala), bakgrund=im, spegel=spegel, riggar=riggar)
        d.text((i * bredd + 3, hojd - 12), str(b), fill="#5b6434")
        if b == r.slag:
            d.ellipse((i * bredd + 16, hojd - 10, i * bredd + 23, hojd - 3), fill="#c8452f")
        if any(b == t for t, _ in r.tecken):
            d.ellipse((i * bredd + 26, hojd - 10, i * bredd + 33, hojd - 3), fill="#4f77a5")
    if namn:
        d.text((4, 2), f"{figur} {ror} {vy}", fill="#2b2119")
    return im.convert("RGB")


def _jobb(a):
    return rad(*a)


def main() -> None:
    val = dict(a[2:].split("=", 1) for a in sys.argv[2:] if a.startswith("--") and "=" in a)
    if "ror" in val:
        vyer = VYER if val.get("vyer") == "alla" else tuple(val.get("vyer", "sida").split(","))
        jobb = [(f, r, vy, float(val.get("skala", SKALA))) for r in val["ror"].split(",") for f in val.get("figur", "s_rafsbrigaden").split(",") for vy in vyer]
    else:
        from people.konster import ark
        jobb = [(f, r, "sida") for f, r in ark(folk.RIGG)]
    with ProcessPoolExecutor(4) as pool:
        rader = list(pool.map(_jobb, jobb))
    bild = Image.new("RGB", (max(r.width for r in rader), sum(r.height for r in rader)), GRON)
    y = 0
    for r in rader:
        bild.paste(r, (0, y))
        y += r.height
    bild.save(sys.argv[1], quality=88)
    print(sys.argv[1], bild.size)


if __name__ == "__main__":
    main()
