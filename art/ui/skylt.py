"""
Skylten i huvudmenyn: spelets namn målat på en grå bräda, och sidan i dagboken efter matchen.

    python art/render.py ui.skylt

    skylt.png     240 × 74 enheter, 2×
    dagbok.png    1000 × 540 enheter, 2×: ett uppslag med linjer, det skrivna till vänster och siffrorna till höger.
                  Linjerna och var texten börjar och slutar står i dagbok.json.
"""
from __future__ import annotations

import json
from pathlib import Path

from goods.pensel import Ikon, ljus
from svglib import densify, ellipse_points, smooth_path

ZOOM = 2
SMAL = .71     # bokstävernas bredd mot måtten i tabellen

# Bokstäverna som penseldrag, i en ruta som är 1 bred och 1 hög. Bredden står först.
BOKSTAVER: dict[str, tuple[float, list[list[tuple[float, float]]]]] = {
    "H": (.66, [[(.04, 0), (0, 1)], [(.96, 0), (1, 1)], [(.02, .5), (.98, .46)]]),
    "A": (.70, [[(.5, 0), (0, 1)], [(.5, 0), (1, 1)], [(.2, .66), (.8, .64)]]),
    "L": (.50, [[(.04, 0), (0, 1)], [(0, .98), (1, .95)]]),
    "O": (.76, [[(.5, 0), (.14, .16), (0, .52), (.16, .87), (.5, 1), (.86, .86), (1, .5), (.86, .14), (.5, 0)]]),
    "N": (.68, [[(.02, 1), (0, 0)], [(0, .02), (1, .98)], [(1, 1), (.98, 0)]]),
    "K": (.62, [[(.02, 0), (0, 1)], [(.96, 0), (.04, .56)], [(.3, .42), (1, 1)]]),
    "R": (.60, [[(.02, 0), (0, 1)], [(.02, .03), (.6, 0), (.96, .22), (.7, .48), (.04, .55)], [(.42, .53), (1, 1)]]),
    "I": (.10, [[(.5, 0), (.5, 1)]]),
    "G": (.74, [[(.98, .18), (.6, 0), (.18, .12), (0, .52), (.18, .9), (.6, 1), (.97, .84), (.98, .56)], [(.6, .56), (1, .55)]]),
    "E": (.52, [[(.04, 0), (0, 1)], [(.03, .03), (1, 0)], [(.02, .5), (.82, .48)], [(0, .98), (1, .97)]]),
    "T": (.62, [[(0, .03), (1, 0)], [(.5, .02), (.48, 1)]]),
}


def _text(c: Ikon, text: str, x: float, y: float, h: float, bredd: float, mellan: float, farg: str) -> float:
    for i, t in enumerate(text):
        w, drag = BOKSTAVER[t]
        w *= h * SMAL
        skev = c.rng.uniform(-1.2, 1.2)
        for d in drag:
            pts = [(x + a * w + (1 - b) * h * .06, y + skev + b * h) for a, b in d]
            c.ink(pts, width=bredd, color=farg, amp=.5, taper=False, jitter=.22, opacity=1)
            # Penseln sätts ner och lyfts: runda ändar.
            for p in (pts[0], pts[-1]):
                c.dot(p[0], p[1], bredd * .5, farg, 1)
        x += w + mellan
    return x - mellan


def bredd_av(text: str, h: float, mellan: float) -> float:
    return sum(BOKSTAVER[t][0] * h * SMAL for t in text) + mellan * (len(text) - 1)


def skylt() -> str:
    c = Ikon(1958, 240, 74, fx=.8)
    # En bräda av grånat trä med avsågade hörn, upphängd i två spikar.
    form = [(4, 12), (120, 7), (236, 11), (238, 38), (235, 64), (118, 68), (5, 65), (2, 38)]
    c.form(form, "#d9c6a0", 2.0, skugga=(-3, -4), djup=.3)
    klipp = c.klipp(form)
    c.raw(f'<g clip-path="url(#{klipp})">')
    for y in (17, 25, 34, 45, 53, 61):
        c.ink([(3, y), (70, y + c.rng.uniform(-2, 2)), (150, y + c.rng.uniform(-3, 3)), (238, y + c.rng.uniform(-1, 1))], width=.8,
              color="#8d7450", opacity=.4)
    c.raw("</g>")
    for x, y in ((11, 17), (229, 16), (10, 59), (230, 58)):
        c.dot(x, y, 2.2, "#4a4038", 1)
    h, mellan = 29, 6.2
    x = (240 - bredd_av("HALLONKRIGET", h, mellan)) / 2 - 1
    _text(c, "HALLONKRIGET", x, 23, h, 4.2, mellan, "falurott_mork")
    return c.to_svg()


# --- dagboken -----------------------------------------------------------------------------------

BW, BH = 1000, 540
FORSTA, RAD = 100, 30
RYGG = BW / 2
VANSTER, HOGER = (72, 478), (532, 966)   # där texten börjar och slutar på vänster och höger sida


def dagbok() -> str:
    c = Ikon(1889, BW, BH, fx=1.2)
    # Pärmen, bladen under och de två sidorna.
    def yta(pts, farg, kontur, wet=.5):
        c.raw(f'<path d="{smooth_path(densify(pts, True, 12), True)}" fill="{ljus(farg, .15)}"/>')
        c.wash(pts, farg, wet=wet, grain=.5, solid=False, offset=.3)
        c.ink(pts, closed=True, width=kontur)
    yta([(4, 6), (BW - 5, 4), (BW - 3, BH - 5), (5, BH - 4)], "#5b4636", 2.0)
    for kant in (6, 0):
        yta([(12 + kant, 13), (BW - 12 - kant, 12), (BW - 11 - kant, BH - 12 - kant), (11 + kant, BH - 11 - kant)], "#e6d9b8", 1.0)
    for sida in ([(23, 10), (RYGG - 40, 9), (RYGG, 15), (RYGG, BH - 17), (RYGG - 40, BH - 23), (22, BH - 22)],
                 [(RYGG, 15), (RYGG + 40, 9), (BW - 23, 10), (BW - 22, BH - 22), (RYGG + 40, BH - 23), (RYGG, BH - 17)]):
        c.raw(f'<path d="{smooth_path(densify(sida, True, 12), True)}" fill="#fbf5e6"/>')
        c.wash(sida, "#f1e6c9", opacity=.45, wet=.4, grain=.4, solid=False, offset=.2)
        c.ink(sida, closed=True, width=1.3)
    # Skuggan in mot ryggen, som streck.
    for x0, x1 in ((RYGG - 15, RYGG - 2), (RYGG + 2, RYGG + 13)):
        c.hatch([(x0, 18), (x1, 18), (x1, BH - 26), (x0, BH - 26)], spacing=5, angle=-.9, width=.7, opacity=.35)
    y = FORSTA
    while y < BH - 36:
        for x0, x1 in ((34, RYGG - 20), (RYGG + 20, BW - 34)):
            c.ink([(x0, y), ((x0 + x1) / 2, y + c.rng.uniform(-.5, .5)), (x1, y)], width=.9, color="#8fa3ad", amp=.3, taper=False, opacity=.6)
        y += RAD
    for x in (VANSTER[0] - 12, HOGER[0] - 10):
        c.ink([(x, 16), (x + 1, BH - 28)], width=1.1, color="#b8604f", amp=.4, taper=False, opacity=.6)
    # Ringen efter kaffekoppen.
    for r, o in ((33, .30), (31.5, .16)):
        c.ink(ellipse_points(908, 462, r, r * .96, n=40), closed=True, width=2.6 if o > .2 else 1.2, color="#8a5a34", opacity=o, jitter=1.0)
    c.dot(952, 438, 1.8, "#8a5a34", .35)
    return c.to_svg()


def bygg(mapp: Path) -> None:
    from render import render
    mapp.mkdir(parents=True, exist_ok=True)
    render(skylt(), ZOOM).save(mapp / "skylt.png", optimize=True)
    render(dagbok(), ZOOM).save(mapp / "dagbok.png", optimize=True)
    data = {"storlek": [BW, BH], "forsta_raden": FORSTA, "radavstand": RAD, "sista_raden": BH - 36, "vanster": list(VANSTER), "hoger": list(HOGER)}
    (mapp / "dagbok.json").write_text(json.dumps(data) + "\n", encoding="utf-8", newline="\n")
    print("  ui/skylt, ui/dagbok")
