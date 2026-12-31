"""
Småsakerna hos den som väntar, mätta och på ark. En hand som rör sig bredvid någon annan läses lätt som ett slag på spelets
avstånd (F29), så varje gest ska hålla sig under gränserna här. Mått i världens bildpunkter, som på skärmen i zoom 1.

    python3 art/people/vantark.py                  # mäter alla gester på alla kroppar, och säger vilka som går över
    python3 art/people/vantark.py --visa           # skriver ut måtten för en dräng och en pyssling, och för ett riktigt slag
    python3 art/people/vantark.py --ark ut.png     # varje gest i åtta bilder, i spelets storlek gånger två
"""
from __future__ import annotations

import copy
import math
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

ART = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(ART))

from people import folk  # noqa: E402
from people.docka import satt_ihop  # noqa: E402

SKALA = 0.42            # PersonView.FigureScale
FART = 95               # px/s. Handen i ett slag går i 180 till 300
FRAMFOR = 24            # så långt fram från kroppens mitt når handen eller det den håller. Grannen börjar på 30
VANDNINGAR = 4          # så många gånger byter handen håll: upp, ner och ett litet drag däremellan
VINKNING = 7            # den får svepa ett par gånger, för då är handen ovanför mössan
VYER = ("sida", "f45", "fram", "b45", "bak")


def rutor(figur: str, rorelse: str, vy: str):
    """Poserna för "vila_fri+kli_f": gesten ovanpå viloläget, som i Klippdocka."""
    rigg = folk.riggen(figur)
    sk = rigg.figurer[figur].skelett
    under, _, over = rorelse.partition("+")
    if not over:
        return rigg.poser(sk, under, vy)
    bas, r = rigg.poser(sk, under, vy)[0], rigg.rorelser[sk][over]
    ut = []
    for g in rigg.poser(sk, over, vy):
        p = copy.deepcopy(bas)
        for b in r.ben:
            p.v[b] = g.v[b]
        ut.append(p)
    return ut


def mat(figur: str, rorelse: str, vy: str) -> tuple[float, float, int]:
    """(högsta farten, längst fram, vändningar) för den hand som rör sig mest."""
    poser = rutor(figur, rorelse, vy)
    fart, fram, vand = 0.0, 0.0, 0
    for ben in ("verktyg", "andra"):
        q = [tuple(SKALA * v for v in p.punkt(ben)) for p in poser]
        fart = max(fart, max(math.dist(a, b) for a, b in zip(q, q[1:])) * 12)
        fram = max(fram, max(x if vy == "sida" else abs(x) for x, _ in q))
        if vy == "sida" and ben == "verktyg" and folk.riggen(figur).figurer[figur].hall == "axel":
            # Skaftet sticker ut framför den som har det på axeln
            fram = max(fram, max(SKALA * p.punkt(ben, 0, 42 if p.sk.matt.namn == "pyssling" else 54)[0] for p in poser))
        for axel in (0, 1):
            steg = [b[axel] - a[axel] for a, b in zip(q, q[1:]) if abs(b[axel] - a[axel]) > 0.45]
            vand = max(vand, sum(a * b < 0 for a, b in zip(steg, steg[1:])))
    return fart, fram, vand


def gester(figur: str) -> list[str]:
    """Gesterna Fidgets kan välja åt figuren, ovanpå figurens viloläge."""
    f = folk.riggen(figur).figurer[figur]
    ror = folk.riggen(figur).rorelser[f.skelett]
    vila = f"vila_{f.hall}" if f"vila_{f.hall}" in ror else "vila"
    las = "andra" in f.delar["sida"]
    ut = []
    for namn, r in ror.items():
        if not r.ben or namn.startswith("rycka"):
            continue
        if namn[-2:] in ("_f", "_b") and (namn[-1] == "f") != (f.hall == "fri" and "verktyg" not in f.delar["sida"]) or namn[-2:] == "_b" and las:
            continue
        if namn in ("byxor", "rygg", "kors") and (f.hall != "fri" or las) or namn.startswith("luta") and (f.hall != "vapen" or (namn == "luta_lock") != las):
            continue
        ut.append(f"{vila}+{namn}")
    return ut


def hallningar(figur: str) -> list[str]:
    """Hållningarna hos den som har en fiende nära men inte slåss än (PersonView.Falld.cs). De ska inte heller läsas som ett slag."""
    f = folk.riggen(figur).figurer[figur]
    if f.hall != "vapen":
        return []
    return [n for n in (["beredd_falld_lock"] if "andra" in f.delar["sida"] else ["vaken"]) if n in folk.riggen(figur).rorelser[f.skelett]]


def visa(figur: str, rorelser: list[str]) -> None:
    print(f"\n{figur:22}{'sida: px/s':>11}{'fram':>6}{'vänder':>8}{'fram: px/s':>13}{'ut':>5}{'vänder':>8}")
    for r in rorelser:
        s, f = mat(figur, r, "sida"), mat(figur, r, "fram")
        print(f"{r.partition('+')[2] or r:22}{s[0]:11.0f}{s[1]:6.0f}{s[2]:8d}{f[0]:13.0f}{f[1]:5.0f}{f[2]:8d}")


def ark(ut: str) -> None:
    from PIL import Image, ImageDraw
    rader = []
    for figur in ("s_barare", "t_barare_2", "s_hantlangare", "s_rafsbrigaden", "t_hogaffelgardet"):
        for r in gester(figur):
            if figur not in ("s_barare", "t_barare_2") and r.partition("+")[2] not in ("samtal", "lyssna", "luta", "luta_lock", "vikt"):
                continue
            n = folk.riggen(figur).rorelser[folk.riggen(figur).figurer[figur].skelett][r.partition("+")[2]].bilder
            im = Image.new("RGBA", (8 * 74 + 96, 136 if figur[0] == "s" else 104), "#96a45f")
            for i in range(8):
                satt_ihop(folk.riggen(figur), figur, "sida", r, round(i * (n - 1) / 7), zoom=SKALA * 2, fot=((132 + i * 74) / SKALA / 2, (im.height - 9) / SKALA / 2), bakgrund=im)
            ImageDraw.Draw(im).text((4, 4), f"{figur}\n{r.partition('+')[2]}\n{n / 12:.1f} s", fill="#3b342b")
            rader.append(im.convert("RGB"))
    kol, plats = [[], [], []], sum(r.height for r in rader) / 3
    for r in rader:
        kol[next(i for i, k in enumerate(kol) if i == 2 or sum(q.height for q in k) < plats)].append(r)
    bild = Image.new("RGB", (rader[0].width * 3, max(sum(r.height for r in k) for k in kol)), "#96a45f")
    for i, k in enumerate(kol):
        y = 0
        for r in k:
            bild.paste(r, (i * rader[0].width, y))
            y += r.height
    bild.save(ut, quality=86)


def _mat_figur(figur: str) -> tuple[int, list[str]]:
    """Alla gester på en kropp, från alla håll: hur många som mättes, och vilka som går över gränsen."""
    f, matta, over = folk.riggen(figur).figurer[figur], 0, []
    for r in gester(figur) + hallningar(figur):
        for vy in VYER:
            if vy not in folk.riggen(figur).rorelser[f.skelett][r.partition("+")[2] or r].vyer or vy not in f.delar:
                continue
            m = mat(figur, r, vy)
            matta += 1
            if m[0] > FART or m[1] > FRAMFOR or m[2] > (VINKNING if "vinka" in r else VANDNINGAR):
                over.append(f"{figur} {r} {vy}: {m[0]:.0f} px/s, {m[1]:.0f} px ut, {m[2]} vändningar")
    return matta, over


def main() -> int:
    if "--ark" in sys.argv:
        ark(sys.argv[sys.argv.index("--ark") + 1])
        return 0
    if "--visa" in sys.argv:
        for figur in ("s_barare", "t_barare", "s_rafsbrigaden"):
            visa(figur, gester(figur))
        visa("s_rafsbrigaden", ["rafsslag"])
        visa("t_rafsbrigaden", ["rafsslag"])
        return 0
    kroppar = {}
    for figur, f in (folk.RIGG.figurer | folk.GANGET.figurer).items():
        kroppar.setdefault((f.skelett, f.hall, "andra" in f.delar["sida"]), figur)
    over, matta = [], 0
    with ProcessPoolExecutor() as alla:
        for n, o in alla.map(_mat_figur, kroppar.values()):
            matta += n
            over += o
    print("\n".join(over))
    print(f"{matta} mätta, {len(over)} över gränsen ({FART} px/s, {FRAMFOR} px ut, {VANDNINGAR} vändningar)")
    return 1 if over else 0


if __name__ == "__main__":
    sys.exit(main())
