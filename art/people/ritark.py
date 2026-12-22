"""
Ritark över alla klippdockor: folket i sidovy, framifrån och bakifrån, rörelserna och djuren.
Byggs av samma rigg som spelet läser, med satt_ihop som gör det Klippdocka gör i Godot.

    python art/people/ritark.py        # skriver docs/stilprov/figurer-ritark.jpg och figurer-rorelser.jpg
"""
from __future__ import annotations

import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

ART = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(ART))

from PIL import Image, ImageDraw, ImageFont  # noqa: E402

UT = ART.parent / "docs" / "stilprov"
GRAS = "#b3bf7c"
BLACK = "#3b342b"

RORELSER = [("t_barare", "ga_fri", None), ("t_barare_2", "ga_bar", "sack"), ("s_barare", "ga_bar", "sack"), ("t_skogshuggare", "hugga", None),
            ("s_bonde", "kratta", None), ("s_smed", "hacka", None), ("t_hantlangare", "hamra", None), ("t_rafsbrigaden", "rafsslag", None), ("s_hogaffelgardet", "stota", None),
            ("t_slangbellepojkarna", "skjut_slang", None), ("t_gubben", "skjut_bossa", None), ("t_rafsbrigaden", "fika", None), ("s_rekryt", "sur", None),
            ("t_rekryt", "ge_upp", None), ("s_barare_3", "ge_upp", None), ("ko", "ga", None), ("major", "sitta", None), ("gas", "sla", None),
            ("vedkatapulten", "sla", None), ("traktorn", "ga", None)]


def _rigg(figur: str):
    from animals import djur
    from people import folk
    return (folk.RIGG if figur in folk.RIGG.figurer else djur.RIGG), [folk.RIGG, djur.RIGG]


def _text(im, x, y, text, storlek=15, mitt=True):
    d = ImageDraw.Draw(im)
    f = ImageFont.load_default(storlek)
    d.text((x - (d.textlength(text, f) / 2 if mitt else 0), y), text, font=f, fill=BLACK)


def ruta(jobb):
    """En figur: sidan, och framifrån och bakifrån om vyerna finns."""
    from people.docka import satt_ihop
    figur = jobb
    rigg, riggar = _rigg(figur)
    f = rigg.figurer[figur]
    ror = rigg.rorelser[f.skelett]
    ga = f.gang or (f"ga_{f.hall}" if f"ga_{f.hall}" in ror else "ga")
    vyer = [v for v in ("sida", "fram", "bak") if v in f.delar and v in ror[ga].vyer]
    hojd = 225 if f.hojd > 100 else 160
    im = Image.new("RGBA", (110 * 3 + 20, hojd), GRAS)
    for i, vy in enumerate(vyer):
        x = 80 + i * 105 if len(vyer) > 1 else 175
        satt_ihop(rigg, figur, vy, ga, 1, zoom=1.0, fot=(x, hojd - 28), bakgrund=im, riggar=riggar)
    _text(im, 175, hojd - 20, figur)
    return im


def rad(jobb):
    from people.docka import satt_ihop
    figur, rorelse, vara = jobb
    rigg, riggar = _rigg(figur)
    r = rigg.rorelser[rigg.figurer[figur].skelett][rorelse]
    im = Image.new("RGBA", (190 * 8 + 130, 210), GRAS)
    for i in range(8):
        satt_ihop(rigg, figur, "sida", rorelse, i * r.bilder // 8, zoom=1.0, fot=(230 + i * 185, 185), bakgrund=im, vara=vara, riggar=riggar)
    _text(im, 12, 90, figur, mitt=False)
    _text(im, 12, 110, rorelse, mitt=False)
    return im


def lagg(rutor, kol):
    rader = [rutor[i:i + kol] for i in range(0, len(rutor), kol)]
    im = Image.new("RGB", (max(sum(r.width for r in rr) for rr in rader), sum(max(r.height for r in rr) for rr in rader)), GRAS)
    y = 0
    for rr in rader:
        x, h = 0, max(r.height for r in rr)
        for r in rr:
            im.paste(r.convert("RGB"), (x, y + h - r.height))
            x += r.width
        y += h
    return im


def main():
    from animals import djur
    from people import folk
    namn = [*(n for n in folk.RIGG.figurer if n.startswith("t_")), *(n for n in folk.RIGG.figurer if n.startswith("s_")), *djur.RIGG.figurer]
    with ProcessPoolExecutor(6) as pool:
        a = pool.map(ruta, namn, chunksize=6)
        b = pool.map(rad, RORELSER, chunksize=2)
        lagg(list(a), 6).save(UT / "figurer-ritark.jpg", quality=86)
        lagg(list(b), 1).save(UT / "figurer-rorelser.jpg", quality=86)


if __name__ == "__main__":
    main()
