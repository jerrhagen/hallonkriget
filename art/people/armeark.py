"""
Ark över lägrens arméer, stående och med stora figurer så att de går att titta på i en telefon. Namnen och texterna
kommer ur data/units.json (camps), så arket visar det spelet säger.

    python art/people/armeark.py       # docs/stilprov/armeer-torpet.jpg, armeer-storgarden.jpg och armeer-rorelser.jpg
"""
from __future__ import annotations

import json
import sys
from pathlib import Path

ART = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(ART))

from PIL import Image, ImageDraw, ImageFont  # noqa: E402

UT = ART.parent / "docs" / "stilprov"
PAPPER, GRAS, BLACK, BLEKT = "#efe6d0", "#b3bf7c", "#3b342b", "#6d6352"
BREDD = 1080

ORDNING = {
    "torpet": ["rafsbrigaden", "hogaffelgardet", "slangbellepojkarna", "gasskvadronen", "kaffedrangen", "honschocktruppen", "vedkatapulten", "gubben", "rosa", "angpiskan"],
    "storgarden": ["rafsbrigaden", "hogaffelgardet", "slangbellepojkarna", "gasskvadronen", "kaffedrangen", "flaskkavalleriet", "traktorn", "gubben", "hoskrindan", "cykelkaren"],
}
RUBRIK = {"torpet": ("Torpets armé", "En enstöring, hans pysslingar och det som blev över"),
          "storgarden": ("Storgårdens armé", "Uppbådet från granngårdarna, i ordning och mot kvitto")}

# Det var och en gör: rad i arket, rörelsen och bildrutan. Vyn är sidan om inget annat står.
VAPEN = [("går", "ga_vapen", 3), ("på marsch", "ga_axel", 0), ("stormar", "storma{lock}", 3), ("väntar", "vila_vapen", 0), ("beredd", "beredd{lock}", 0), ("parerar", "parera{lock}", 3),
         ("slår", "{slag}", 6), ("slår neråt", "{slag}", 6, "fram"), ("slår uppåt", "{slag}", 6, "bak"), ("andfådd", "andfadd", 0), ("ger upp", "slanga", 4), ("rast", "fika", 12)]
SKYTT = [("går", "ga_{hall}", 3), ("springer", "spring_{hall}", 2), ("väntar", "vila_{hall}", 0), ("siktar", "{slag}", 6), ("skjuter", "{slag}", 9), ("rast", "fika", 12)]
KAFFE = [("går", "ga_{hall}", 3), ("springer", "spring_{hall}", 2), ("väntar", "vila_{hall}", 0), ("bjuder", "{slag}", 8), ("neråt", "ga_{hall}", 3, "fram"), ("uppåt", "ga_{hall}", 3, "bak")]
DJUR = [("går", "ga", 2), ("väntar", "vila", 0), ("tar sats", "{slag}", 3), ("slår", "{slag}", 6)]
FAGEL = [("går", "ga", 1), ("väntar", "vila", 0), ("betar", "ata", 8), ("tar sats", "sla", 2), ("väser", "sla", 5), ("igen", "ga", 4)]
RORELSER = [
    ("t_rafsbrigaden", "Krattkompaniet", VAPEN), ("t_hogaffelgardet", "Dörrvakten", VAPEN), ("t_slangbellepojkarna", "Gummibandet", SKYTT), ("t_slangbellepojkarna_2", "", SKYTT),
    ("gas_marten", "Mårtensgässen", FAGEL), ("t_kaffedrangen", "Kaffepysslingen", KAFFE),
    ("s_rafsbrigaden", "Räfsbrigaden", VAPEN), ("s_hogaffelgardet", "Högaffelgardet", VAPEN), ("s_slangbellepojkarna", "Slangbellepojkarna", SKYTT),
    ("gas_parad", "Gåsskvadronen", FAGEL), ("s_kaffedrangen", "Kaffepigan", KAFFE),
    ("rosa", "Rosa (avstängd)", [("går", "ga", 2), ("vägrar", "vagra", 4), ("sänker", "stanga", 3), ("stångas", "stanga", 6)]),
    ("angpiskan", "Ångpiskan (avstängd)", DJUR), ("hoskrindan", "Höskrindan (avstängd)", [("går", "ga", 3), ("väntar", "vila", 13), ("spänner", "sla", 6), ("skjuter", "sla", 9)]),
    ("cykelkaren", "Cykelkåren (avstängd)", [("cyklar", "ga", 3), ("stormar", "storma", 10), ("väntar", "vila", 10), ("kör på", "sla", 6)]),
]


def _font(storlek: int, fet: bool = False):
    for namn in ("georgiab.ttf", "arialbd.ttf", "DejaVuSerif-Bold.ttf", "DejaVuSans-Bold.ttf") if fet else ("georgia.ttf", "arial.ttf", "DejaVuSerif.ttf", "DejaVuSans.ttf"):
        try:
            return ImageFont.truetype(namn, storlek)
        except OSError:
            pass
    return ImageFont.load_default(storlek)


def _rader(d, text: str, font, bredd: float) -> list[str]:
    ut, nu = [], ""
    for ordet in text.split():
        prov = f"{nu} {ordet}".strip()
        if nu and d.textlength(prov, font) > bredd:
            ut.append(nu)
            nu = ordet
        else:
            nu = prov
    return [*ut, nu]


def _riggar():
    from animals import djur
    from people import folk
    return [folk.RIGG, djur.RIGG]


def _figur(riggar, figur):
    rigg = next(r for r in riggar if figur in r.figurer)
    return rigg, rigg.figurer[figur]


def _ruta(riggar, figur, rorelse, bild, vy="sida") -> Image.Image:
    """Figuren beskuren till det som syns, i 2×, med fötterna på nederkanten 20 pixlar upp."""
    from people.docka import satt_ihop
    rigg, _ = _figur(riggar, figur)
    im = satt_ihop(rigg, figur, vy, rorelse, bild, zoom=2, ram=(520, 330), fot=(260, 300), riggar=riggar)
    x0, y0, x1, _ = im.getbbox()
    return im.crop((x0 - 6, y0 - 4, x1 + 6, 620))


def _vila(f, ror):
    for namn in ("vila_vapen" if f.hall == "vapen" else f"vila_{f.hall}", "vila"):
        if namn in ror:
            return namn
    return next(iter(ror))


def _enhet(riggar, u, look, kommer) -> Image.Image:
    """En rad i arket: namnet, vilka de är, och varje utseende från sidan och framifrån."""
    figurer = []
    for i in range(look.get("looks", 1)):
        namn = look["figure"] + (f"_{i + 1}" if i else "")
        rigg, f = _figur(riggar, namn)
        for vy in [v for v in ("sida", "fram") if v in f.delar]:
            figurer.append(_ruta(riggar, namn, _vila(f, rigg.rorelser[f.skelett]), 0, vy))
    glugg = 26
    skala = min(1.0, (BREDD - 80 - glugg * (len(figurer) - 1)) / sum(r.width for r in figurer))
    figurer = [r.resize((round(r.width * skala), round(r.height * skala)), Image.Resampling.LANCZOS) for r in figurer]
    h = max(r.height for r in figurer)
    prov = ImageDraw.Draw(Image.new("RGB", (4, 4)))
    rader = _rader(prov, look.get("story", ""), _font(27), BREDD - 90)
    im = Image.new("RGB", (BREDD, 74 + 34 * len(rader) + 20 + h + 34), PAPPER)
    d = ImageDraw.Draw(im)
    d.text((45, 14), look["name"], font=_font(42, True), fill=BLACK)
    if kommer:
        d.text((55 + d.textlength(look["name"], _font(42, True)), 28), "ritad men avstängd", font=_font(25), fill="#a5553f")
    for i, rad in enumerate(rader):
        d.text((45, 70 + 34 * i), rad, font=_font(27), fill=BLEKT)
    y0 = 74 + 34 * len(rader) + 14
    d.rounded_rectangle((26, y0, BREDD - 26, im.height - 10), 18, fill=GRAS)
    bred = sum(r.width for r in figurer) + glugg * (len(figurer) - 1)
    x = (BREDD - bred) // 2
    for r in figurer:
        im.paste(r, (x, y0 + 8 + h - r.height), r)
        x += r.width + glugg
    return im


def _under(rader: list[Image.Image], rubrik: str, under: str) -> Image.Image:
    im = Image.new("RGB", (BREDD, 150 + sum(r.height for r in rader) + 20), PAPPER)
    d = ImageDraw.Draw(im)
    d.text((45, 26), rubrik, font=_font(60, True), fill=BLACK)
    d.text((45, 100), under, font=_font(28), fill=BLEKT)
    y = 150
    for r in rader:
        im.paste(r, (0, y))
        y += r.height
    return im


def arme(lager: str) -> Image.Image:
    riggar = _riggar()
    data = json.loads((ART.parent / "data" / "units.json").read_text(encoding="utf-8"))
    enheter = {u["id"]: u for u in data["units"]}
    rader = []
    for e in ORDNING[lager]:
        look = {"figure": f"{lager[0]}_{e}"} | data["camps"][lager][e]
        rader.append(_enhet(riggar, enheter[e], look, enheter[e].get("off", False)))
    return _under(rader, *RUBRIK[lager])


def rorelser() -> Image.Image:
    riggar, rader = _riggar(), []
    for figur, namn, lista in RORELSER:
        _, f = _figur(riggar, figur)
        fyll = {"lock": "_lock" if "andra" in f.delar["sida"] else "", "slag": f.slag, "hall": f.hall}
        kol = 6 if len(lista) > 4 else 4 if f.skugga < 200 else 2
        bredd = BREDD // kol
        rutor = [(text, _ruta(riggar, figur, r.format(**fyll), bild, *vy)) for text, r, bild, *vy in lista]
        skala = min(0.86, (bredd - 8) / max(b.width for _, b in rutor))
        rutor = [(t, b.resize((round(b.width * skala), round(b.height * skala)), Image.Resampling.LANCZOS)) for t, b in rutor]
        h = max(b.height for _, b in rutor) + 34
        topp = 56 if namn else 8
        im = Image.new("RGB", (BREDD, topp + h * ((len(rutor) + kol - 1) // kol) + 8), GRAS)
        d = ImageDraw.Draw(im)
        if namn:
            d.rectangle((0, 0, BREDD, 48), fill=PAPPER)
            d.text((24, 4), namn, font=_font(34, True), fill=BLACK)
        for i, (text, b) in enumerate(rutor):
            x, y = bredd * (i % kol) + bredd // 2, topp + h * (i // kol)
            im.paste(b, (x - b.width // 2, y + h - 34 - b.height), b)
            d.text((x - d.textlength(text, _font(22)) / 2, y + h - 34), text, font=_font(22), fill=BLACK)
        rader.append(im)
    return _under(rader, "Rörelserna", "Varje enhet i allt den gör. Namnen är de i spelet.")


def main():
    for lager in ORDNING:
        arme(lager).save(UT / f"armeer-{lager}.jpg", quality=88)
    rorelser().save(UT / "armeer-rorelser.jpg", quality=86)


if __name__ == "__main__":
    main()
