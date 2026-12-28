"""
Algots vedmangel: en stor tvättmangel på ben, där veden glider ner i en ränna och skjuts ut mellan valsarna. Den drivs av en sten i
ett rep. Stenen sjunker medan den går, och när den är nere stannar mangeln (game/View/Mangle.cs flyttar och vrider delarna).

Ritad snett uppifrån, med sidan mot oss: x är åt höger, dit veden far, y är uppåt och z är inåt. Origo är mitt på marken under den.
Platserna som spelet behöver står i FASTEN och skrivs i mangeln.json.
"""
from __future__ import annotations

import math

from people.dockstil import Duk, blanda, morkare, oval, randigt, tvarrandigt

TAU = math.tau
JARN, ROTT, VALS, TRA, REP, STEN = "#5b544d", "#b9432f", "#efe0ba", "#a07a4c", "#d9c49a", "#a9a294"
CX = 30                 # mitt under valsarna
DJUP, R = 58, 11.5      # hur långt det är mellan gavlarna, och valsarnas tjocklek
NEDRE, OVRE = 65, 90    # valsarnas höjd
STOLPE, VEV = -37, 47   # galgens stolpe, och vevens höjd på den
BLOCK = (-13, 138)      # trissan som repet går över
FASER = 3
STORLEK = 0.64           # så stor är den i spelet mot måtten här


def P(x: float, y: float, z: float = 0, *h) -> tuple:
    return (x + z * 0.66, -y - z * 0.42, *h)


# Var delarna sitter, i bilden: hjulets nav, veven, repets trissa, stenens lägsta läge, veden i rännan och där den far ut
FASTEN = {"hjul": P(CX, 33, -4), "vev": P(STOLPE, VEV, -4), "rep": (BLOCK[0], -BLOCK[1] + 6), "sten_ner": -1, "sten_upp": -98,
          "ranna": P(CX - 40, 110, 29), "mun": P(CX - 8, 80, 29), "ut": P(CX + 10, 78, 29)}


def fasten() -> dict:
    """FASTEN i spelets mått, och valsarnas ändar."""
    alla = FASTEN | {"nedre": P(CX, NEDRE), "ovre": P(CX, OVRE)}
    return {n: [round(x * STORLEK, 1) for x in v[:2]] if isinstance(v, tuple) else round(v * STORLEK, 1) for n, v in alla.items()}


def _bjalke(c: Duk, pts, bredd: float, farg: str, ink: float = 1.2) -> None:
    c.band(pts, bredd, farg, ink)


def _gavel(c: Duk, z: float, farg: str) -> None:
    """En gavel av gjutjärn: två ben som går ihop, en lagergång för valsarna och en båge överst."""
    p = lambda x, y, *h: P(CX + x, y, z, *h)
    _bjalke(c, [p(-25, 0), p(-17, 40), p(-15, 104)], 5.2, farg, 1.4)
    _bjalke(c, [p(25, 0), p(17, 40), p(15, 104)], 5.2, farg, 1.4)
    _bjalke(c, [p(-19, 20), p(19, 20)], 4.2, farg, 1.1)
    c.form([p(-18, 103, 1), p(-13, 109), p(0, 112), p(13, 109), p(18, 103, 1)], farg, 1.4, skugga=0.2)
    for x in (-25, 25):
        c.form([p(x - 7, -2, 1), p(x - 5, 4), p(x + 5, 4), p(x + 7, -2, 1)], farg, 1.3, skugga=0.1)


def _skruv(c: Duk, z: float) -> None:
    """Skruven som trycker ihop valsarna, med ett tvärhandtag. En på var gavel."""
    x, y = P(CX, 110, z)[:2]
    c.strek([(x, y), (x, y - 10)], 3.8, "#3a3530", spets=False)
    c.band([(x - 9, y - 10), (x + 9, y - 10)], 4.4, ROTT, 1.1, rund=True)


def bak(c: Duk) -> None:
    """Den bortre gaveln, rännan med ved och brädan den far ut över."""
    _skruv(c, DJUP)
    _gavel(c, DJUP, morkare(JARN, 0.12))
    # Rännan ner till valsarna, på ett stag
    _bjalke(c, [P(CX - 38, 100, 30), P(CX - 18, 40, 54)], 3.6, TRA, 1.0)
    c.form([P(CX - 47, 110, 17, 1), P(CX - 47, 110, 42, 1), P(CX - 4, 78, 42, 1), P(CX - 4, 78, 17, 1)], TRA, 1.4, monster=randigt("#7a5632", 7, 0.9, 0.5), skugga=0.15)
    c.band([P(CX - 47, 112, 42), P(CX - 4, 80, 42)], 4.4, morkare(TRA, 0.1), 1.0)
    # Brädan på andra sidan
    c.form([P(CX + 10, 69, 14, 1), P(CX + 10, 69, 46, 1), P(CX + 32, 65, 46, 1), P(CX + 32, 65, 14, 1)], TRA, 1.4, monster=randigt("#7a5632", 6, 0.9, 0.5), skugga=0.15)


def kant(c: Duk) -> None:
    """Rännans närmaste kant, framför veden som ligger i den."""
    c.band([P(CX - 48, 113, 17), P(CX - 8, 83, 17)], 5.0, TRA, 1.1)


def vals(c: Duk, fas: int) -> None:
    """En vals av ljust trä med järnbeslag i änden. Origo mitt i den närmaste änden. Fogarna flyttar sig, så att den syns rulla."""
    ax, ay = P(0, 0, DJUP)[:2]
    langd = math.hypot(ax, ay)
    nx, ny = -ay / langd, ax / langd          # tvärs över valsen, neråt höger
    pt = lambda u, d: (ax * u + nx * d, ay * u + ny * d)
    c.form([(*pt(0, -R), 1), (*pt(1, -R), 1), *[(ax + R * (nx * math.cos(a) + ax / langd * math.sin(a)), ay + R * (ny * math.cos(a) + ay / langd * math.sin(a))) for a in (2.4, 1.57, 0.75)],
            (*pt(1, R), 1), (*pt(0, R), 1)], VALS, 1.5, skugga=0)
    c.form([(*pt(0.02, R * 0.45), 1), (*pt(1, R * 0.45), 1), (*pt(1, R * 0.96), 1), (*pt(0.02, R * 0.96), 1)], blanda(VALS, "#8a6a44", 0.4), 0, skugga=0)
    for k in range(8):
        a = TAU * (k + fas / FASER) / 8
        if math.sin(a) > 0.12:
            d = -R * math.cos(a)
            c.strek([pt(0.02, d), pt(1.0, d)], 1.5, "#8a6a44", 0.8, spets=False)
    c.form(oval(0, 0, R, R), "#dcc490", 1.6, skugga=0.12)
    for k in range(4):
        a = TAU * (k + fas / FASER) / 8
        c.strek([(-7.4 * math.cos(a), -7.4 * math.sin(a)), (7.4 * math.cos(a), 7.4 * math.sin(a))], 1.3, "#7a5632", 0.85, spets=False)
    c.form(oval(0, 0, 3.4, 3.4), JARN, 1.0, skugga=0)


def fram(c: Duk) -> None:
    """Den närmaste gaveln, skruven som trycker ihop valsarna, och remmen från hjulet."""
    # Lagren sitter i en springa, så valsarnas ändar syns mellan benen
    _gavel(c, 0, JARN)
    _skruv(c, 0)
    for x in (-5.6, 5.6):
        c.strek([P(CX + x * 0.7, NEDRE, -2), P(CX + x, 33, -2)], 2.2, "#7a4a2c", spets=False)


def hjul(c: Duk) -> None:
    """Det stora svänghjulet, med handtaget. Origo i navet."""
    r = 25
    ring = lambda q: [(q * math.cos(TAU * k / 40), q * math.sin(TAU * k / 40)) for k in range(41)]
    for k in range(6):
        a = TAU * k / 6 + 0.2
        c.band([(3 * math.cos(a), 3 * math.sin(a)), (r * 0.9 * math.cos(a), r * 0.9 * math.sin(a))], 3.6, ROTT, 1.0)
    c.strek(ring(r - 2.6), 8.0, spets=False)
    c.strek(ring(r - 2.6), 5.2, ROTT, 1, spets=False)
    c.strek([(q * 1.0, y) for q, y in ring(r - 1.6)[21:30]], 1.4, "#e58b6e", 0.8)
    c.form(oval(0, 0, 5.4, 5.4), JARN, 1.3, skugga=0.1)
    c.dot(0, 0, 1.8, "#c3c9cb", 1)
    x, y = (r - 3) * math.cos(-0.4), (r - 3) * math.sin(-0.4)
    c.form(oval(x, y, 4.2, 4.2), VALS, 1.3, skugga=0)


def galge(c: Duk) -> None:
    """Stolpen med armen och trissan, spelet som repet går upp på, och kedjan till hjulet."""
    s = STOLPE
    c.band([P(s - 15, 0, 0), P(s, 30, 0)], 4.6, TRA, 1.0)
    c.band([P(s + 13, 0, 0), P(s, 30, 0)], 4.6, TRA, 1.0)
    # Kedjan till hjulet
    hx, hy = FASTEN["hjul"][:2]
    vx, vy = P(s, VEV, -3)[:2]
    for d in (-4, 4):
        mx, my = (hx + vx) / 2, (hy + vy) / 2 + 4
        c.strek([(vx, vy + d), (mx, my + d * 0.8), (hx - 2, hy + d)], 1.9, "#3a3530", 0.9, spets=False)
    c.band([P(s, -1), P(s + 0.5, 60), P(s - 0.5, 142)], 7.6, TRA, 1.4)
    c.band([P(s, 112), P(s + 15, 137)], 4.0, TRA, 1.0)
    c.band([P(s - 6, 141), P(BLOCK[0] + 9, 144)], 6.6, TRA, 1.4)
    # Repet från spelet upp längs stolpen och ut över trissan
    c.strek([(vx + 5, vy), (s + 5, -132), (BLOCK[0] - 5, -BLOCK[1] + 3)], 1.9, REP, 1, spets=False)
    c.form(oval(BLOCK[0], -BLOCK[1] + 1, 5.6, 5.6), JARN, 1.3, skugga=0.1)
    c.dot(BLOCK[0], -BLOCK[1] + 1, 1.6, "#c3c9cb", 1)
    c.form([(vx - 8, vy - 7, 1), (vx + 8, vy - 7, 1), (vx + 8, vy + 7, 1), (vx - 8, vy + 7, 1)], REP, 1.3, skugga=0.12)
    for x in (-4, 0, 4):
        c.strek([(vx + x, vy - 6.4), (vx + x - 1, vy + 6.4)], 1.0, "#8a6a44", 0.8, spets=False)


def vev(c: Duk) -> None:
    """Veven på spelet. Origo i axeln, handtaget uppåt."""
    c.band([(0, 2), (0, -11)], 4.0, JARN, 1.1)
    c.form(oval(0, 0, 3.6, 3.6), JARN, 1.1, skugga=0)
    c.form([(-9, -17, 1), (5, -17, 1), (5, -10, 1), (-9, -10, 1)], ROTT, 1.2, skugga=0.1)


def sten(c: Duk) -> None:
    """Gråstenen med rep om sig. Origo längst ner, och repet fäster i öglan 27 upp."""
    c.form([(-11, 0), (-14, -8), (-11, -18), (-3, -23), (7, -21), (13, -12), (11, -1), (0, 1)], STEN, 1.6, skugga=0.3)
    c.band([(-13, -9), (0, -7), (13, -10)], 2.4, REP, 0.8)
    c.band([(-1, -23), (1, -10), (0, 0)], 2.4, REP, 0.8)
    c.form(oval(0, -25, 3.0, 3.0), REP, 1.0, skugga=0)


def rep(c: Duk) -> None:
    """Tio enheter rep, nedåt. Spelet drar ut det."""
    c.strek([(0, 0), (0, 10)], 3.4, spets=False)
    c.strek([(0, 0), (0, 10)], 1.9, REP, 1, spets=False)


def ved(c: Duk) -> None:
    """Ett vedträ i rännan. Origo i mitten."""
    c.form([(-14, -5.5, 1), (13, -5.5, 1), (13, 5.5, 1), (-14, 5.5, 1)], "#8a6844", 1.5, monster=tvarrandigt("#5a4028", 4, 0.9, 0.5))
    c.form(oval(13, 0, 3.4, 5.5), "kluven_ved", 1.2, skugga=0)


def nos(c: Duk) -> None:
    """Vedträet som har kommit halvvägs ut mellan valsarna. Origo där det kläms."""
    c.form([(-2, -4.5, 1), (15, -6, 1), (15, 5.5, 1), (-2, 4.5, 1)], "#8a6844", 1.5, skugga=0.2)
    c.form(oval(15, 0, 3.6, 5.8), "kluven_ved", 1.2, skugga=0)


DELAR = {"mangel_bak": bak, "mangel_kant": kant, "mangel_fram": fram, "mangel_hjul": hjul, "mangel_galge": galge, "mangel_vev": vev, "mangel_sten": sten, "mangel_rep": rep, "mangel_ved": ved, "mangel_nos": nos}
DELAR |= {f"mangel_vals_{i}": (lambda c, i=i: vals(c, i)) for i in range(FASER)}


def hel(c_ut: dict, sjunkit: float = 0.0, varv: float = 0.0, laddad: bool = True):
    """Hela mangeln som en bild (för arket): c_ut är rendera_delar(DELAR). sjunkit 0 till 1, varv hjulets vridning."""
    from PIL import Image
    im = Image.new("RGBA", (440, 340))
    ox, oy = 190, 310

    def lagg(namn, x=0.0, y=0.0, grader=0.0, sy=1.0):
        b, px, py = c_ut[namn]
        if sy != 1:
            b, py = b.resize((b.width, max(1, round(b.height * sy)))), py * sy
        if grader:
            s = Image.new("RGBA", (260, 260))
            s.alpha_composite(b, (round(130 - px), round(130 - py)))
            b, px, py = s.rotate(-grader, Image.BICUBIC), 130, 130
        im.alpha_composite(b, (round(ox + x * 2 - px), round(oy + y * 2 - py)))
    f = FASTEN
    fas = int(varv * 8 * FASER) % FASER
    lagg("mangel_bak")
    lut = math.degrees(math.atan2(f["mun"][1] - f["ranna"][1], f["mun"][0] - f["ranna"][0]))
    lagg("mangel_ved", *f["ranna"][:2], lut)
    if laddad:
        lagg("mangel_ved", *[f["ranna"][i] + (f["mun"][i] - f["ranna"][i]) * 0.72 for i in (0, 1)], lut)
    lagg("mangel_kant")
    lagg(f"mangel_vals_{fas}", *P(CX, NEDRE)[:2])
    lagg(f"mangel_vals_{(FASER - fas) % FASER}", *P(CX, OVRE)[:2])
    if laddad:
        lagg("mangel_nos", *f["ut"][:2])
    lagg("mangel_fram")
    lagg("mangel_galge")
    lagg("mangel_hjul", *f["hjul"][:2], varv * 360 / 2.6)
    lagg("mangel_vev", *f["vev"][:2], -varv * 360)
    y = f["sten_upp"] + (f["sten_ner"] - f["sten_upp"]) * sjunkit
    lagg("mangel_rep", *f["rep"][:2], 0, (y - 26 - f["rep"][1]) / 10)
    lagg("mangel_sten", BLOCK[0], y)
    return im
