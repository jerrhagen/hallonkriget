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

# Varje rörelse på minst en figur, och de som alla gör på flera kroppar
RORELSER = [(f, r, v[0] if v else None) for f, r, *v in (
    ("t_barare", "ga_fri"), ("t_barare_3", "lunka_fri"), ("t_barare_4", "spring_fri"), ("t_barare_2", "ga_bar", "sack"), ("s_barare_4", "ga_fri"), ("s_barare_3", "spring_fri"), ("s_barare", "ga_bar", "sack"),
    ("s_slatterkarl", "ga_axel"), ("s_ladugardspiga", "ga_hang"), ("s_handlare", "ga_hand"), ("t_gasvaktare", "ga_stav"), ("t_vattenbarare", "ga_ok"), ("s_hogaffelgardet", "ga_vapen"),
    ("t_smed", "hugga"), ("s_hantlangare", "hamra"), ("t_slaktare", "hacka"), ("s_hantlangare", "grava"), ("s_bonde", "kratta"), ("t_sagare", "saga"), ("s_slatterkarl", "meja"), ("s_kokerska", "rora"),
    ("s_stickerska", "sticka"), ("t_barplockare", "plocka"), ("s_ladugardspiga", "plocka"), ("t_fiskare", "fiska"), ("s_fiskare", "napp"), ("s_bonde", "sa"), ("t_bonde", "satta"), ("s_skogshuggare", "falla"),
    ("t_stenrojare", "bryta"), ("t_bonde", "hacka_jord"), ("s_bonde", "skorda"), ("t_barplockare", "skaka"), ("t_honsvakterska", "mata"), ("s_handlare", "bjud"), ("t_hantlangare", "stampa"),
    ("t_rafsbrigaden", "rafsslag"), ("s_rafsbrigaden", "rafsslag"), ("t_hogaffelgardet", "stota"), ("s_hogaffelgardet", "stota"), ("t_slangbellepojkarna", "skjut_slang"), ("s_slangbellepojkarna", "skjut_slang"),
    ("t_gubben", "skjut_bossa"), ("s_gubben", "skjut_bossa"), ("t_vedkastare", "kasta"), ("s_vedkastare", "kasta"), ("t_rafsbrigaden", "fika"), ("s_hogaffelgardet", "fika"), ("s_kokerska", "sitta"), ("t_kokerska", "fika"),
    ("s_rekryt", "sur"), ("t_mjolnare", "sur"), ("t_rekryt", "ge_upp"), ("s_barare_3", "ge_upp"), ("s_rafsbrigaden", "hoppa"), ("t_barare_4", "hoppa"), ("t_skytt", "veva"), ("t_skytt_2", "heja"), ("t_skytt", "knuffa"),
    ("flaskkavalleriet", "ga"), ("flaskkavalleriet", "sla"), ("vedkatapulten", "sla"), ("traktorn", "ga"), ("ko", "ga"), ("major", "ga"), ("sixten", "ga"), ("gas", "sla"))]


def _rigg(figur: str):
    from animals import djur
    from people import folk
    return (egen if figur in (egen := folk.riggen(figur)).figurer else djur.RIGG), [folk.RIGG, folk.GANGET, djur.RIGG]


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
    if ga not in ror:
        ga = next(iter(ror))        # Sixten och Major när de sitter eller ligger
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
    im = Image.new("RGBA", (150 * 8 + 90, 205), GRAS)
    for i in range(8):
        satt_ihop(rigg, figur, "sida", rorelse, i * r.bilder // 8, zoom=1.0, fot=(160 + i * 150, 175), bakgrund=im, vara=vara, riggar=riggar)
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
    alla = [*folk.RIGG.figurer, *folk.GANGET.figurer]
    namn = [*(n for n in alla if n.startswith("t_")), *(n for n in alla if n.startswith("s_")), *djur.RIGG.figurer]
    with ProcessPoolExecutor(6) as pool:
        a = pool.map(ruta, namn, chunksize=6)
        b = pool.map(rad, RORELSER, chunksize=2)
        lagg(list(a), 6).save(UT / "figurer-ritark.jpg", quality=86)
        lagg(list(b), 2).save(UT / "figurer-rorelser.jpg", quality=86)


if __name__ == "__main__":
    main()
