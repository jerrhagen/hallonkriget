"""
Algots vedmangel: en stor tvättmangel på ben, där veden glider ner i en ränna och skjuts ut mellan valsarna. Den drivs av en sten i
ett rep. Stenen sjunker medan den går, och när den är nere stannar mangeln (game/View/Mangle.cs flyttar och vrider delarna).

Den är en modell med ett enda mått: x är framåt, dit veden far, y är uppåt och z är längs valsarna. Origo är mitt på marken under den.
Fem vyer (VYER) ritar samma modell från var sitt håll, och speglade blir de åtta. Det som spelet behöver veta om var och en, var delarna
sitter och i vilken ordning de ligger, räknas ur modellen och skrivs i mangeln.json.
"""
from __future__ import annotations

import math

from people.dockstil import Duk, blanda, morkare, oval, randigt

TAU = math.tau
JARN, ROTT, VALS, TRA, REP, STEN = "#5b544d", "#b9432f", "#efe0ba", "#a07a4c", "#d9c49a", "#a9a294"
CX = 30                 # mitt under valsarna
DJUP, R = 58, 11.5      # hur långt det är mellan gavlarna, och valsarnas tjocklek
NEDRE, OVRE = 65, 90    # valsarnas höjd
STOLPE, VEV = -37, 47   # galgens stolpe, och vevens höjd på den
BLOCK = (-13, 138)      # trissan som repet går över
FASER = 3
STORLEK = 0.64           # så stor är den i spelet mot måtten här


# Vyerna, som folkets: var framåt (x) och längs valsarna (z) hamnar i bild. Från sidan är den ritad lite snett, så att valsarna syns.
VYER = {"sida": ((1.0, 0.0), (0.66, -0.42)), "snett_fram": ((0.72, 0.50), (0.68, -0.36)), "fram": ((0.30, 0.62), (0.93, -0.18)),
        "snett_bak": ((0.72, -0.44), (-0.62, -0.42)), "bak": ((0.30, -0.60), (-0.93, -0.18))}
# Åt vilket håll Algot är vänd när han vevar (1 höger, -1 vänster), och var veven är från hans fötter (VEV_X och VEV_Y i gubbarna.py)
HAN, HANDEN = {"bak": -1}, (19.6, -32)
_BAS = VYER["sida"]

# I vilken ordning delarna ligger, den bortersta först. Snett bakifrån är rännan närmast, och framifrån utkastet.
_MITT = ["vals_n", "vals_o"]
_FRAM = ["gavel_b", "ranna", "ved", "kant", "galge", "rep", "sten", "vev", *_MITT, "ut", "gavel_a", "hjul"]
_BAK = ["gavel_b", "ut", *_MITT, "ranna", "ved", "kant", "gavel_a", "hjul", "galge", "rep", "sten", "vev"]
ORDNING = {"sida": ["gavel_b", "ut", "ranna", "ved", "kant", *_MITT, "gavel_a", "galge", "hjul", "rep", "sten", "vev"], "snett_fram": _FRAM, "fram": _FRAM, "snett_bak": _BAK, "bak": _BAK}


def P(x: float, y: float, z: float = 0, *h) -> tuple:
    (ax, ay), (bx, by) = _BAS
    return (x * ax + z * bx, x * ay + z * by - y, *h)


def _mot_oss() -> tuple:
    """Riktningen från modellen till den som tittar: den som blir en punkt i bild."""
    (ax, ay), (bx, by) = _BAS
    return bx, bx * ay - ax * by, -ax


# Var delarna sitter i modellen: hjulets nav, veven, repets trissa och stenen under den, veden i rännan, där den dras in och där den far ut
RANNA, MUN = (CX - 36, 94, 29), (CX - 8, 80, 29)
FASTEN = {"hjul": (CX, 33, -4), "vev": (STOLPE, VEV, -4), "rep": (BLOCK[0], BLOCK[1] - 6, 0), "mark": (BLOCK[0], 0, 0), "ranna": RANNA, "mun": MUN, "ut": (CX + 14, 0, 29), "mitt": (15, 0, 25),
          "nedre": (CX, NEDRE, 0), "ovre": (CX, OVRE, 0)}


def fasten() -> list:
    """Vyerna i spelets mått, i samma ordning som VYER."""
    global _BAS
    ut = []
    for namn, bas in VYER.items():
        _BAS = bas
        f = {n: [round(v * STORLEK, 1) for v in P(*p)] for n, p in FASTEN.items()}
        han = HAN.get(namn, 1)
        ut.append({"namn": namn, "framat": bas[0], "langs": bas[1], **f, "sten_ner": round(f["mark"][1] - 0.6, 1), "sten_upp": round(f["mark"][1] - 97 * STORLEK, 1), "han": han, "ut_hojd": round(78 * STORLEK, 1),
                   "star": [round(han * HANDEN[0] - f["vev"][0], 1), round(HANDEN[1] - f["vev"][1], 1)], "ordning": ORDNING[namn]})
    _BAS = VYER["sida"]
    return ut


def _holje(pts) -> list:
    """Det konvexa höljet runt punkterna."""
    pts = sorted(set(pts))

    def halva(rad):
        h = []
        for p in rad:
            while len(h) > 1 and (h[-1][0] - h[-2][0]) * (p[1] - h[-2][1]) - (h[-1][1] - h[-2][1]) * (p[0] - h[-2][0]) <= 0:
                h.pop()
            h.append(p)
        return h[:-1]
    return halva(pts) + halva(pts[::-1])


def _stock(c: Duk, a: tuple, b: tuple, e1: tuple, e2: tuple, r: float, farg: str, ande: str, fogar: int = 0, fas: float = 0, rand: str = "#8a6a44") -> tuple:
    """En rund stock från a till b, med e1 och e2 tvärs över. Fogarna följer med när den rullar. Svarar vilken ände som syns."""
    v = _mot_oss()
    punkt = lambda o, t, q=r: P(*(o[i] + q * (e1[i] * math.cos(t) + e2[i] * math.sin(t)) for i in range(3)))
    ring = [TAU * k / 28 for k in range(28)]
    c.form([(*p, 1) for p in _holje([punkt(o, t) for o in (a, b) for t in ring])], farg, 1.5, skugga=0)
    n1, n2 = sum(p * q for p, q in zip(e1, v)), sum(p * q for p, q in zip(e2, v))
    mitt = math.atan2(n2, n1)
    # Den undre av de två kanterna ligger i skugga
    under = max((mitt - math.pi / 2, mitt + math.pi / 2), key=lambda t: punkt(a, t)[1])
    inat = 0.75 if under < mitt else -0.75
    c.form([(*punkt(a, under), 1), (*punkt(b, under), 1), (*punkt(b, under + inat), 1), (*punkt(a, under + inat), 1)], blanda(farg, rand, 0.4), 0, skugga=0)
    for k in range(fogar):
        t = TAU * (k + fas) / fogar
        if math.cos(t - mitt) > 0.15:
            c.strek([punkt(a, t), punkt(b, t)], 1.5, rand, 0.8, spets=False)
    narmast = b if sum((q - p) * w for p, q, w in zip(a, b, v)) > 0 else a
    c.form([(*punkt(narmast, t), 1) for t in ring], ande, 1.5, skugga=0.12)
    return narmast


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
        # Foten är en liten platta, så att den syns också när gaveln står på kant mot oss
        hall = [(x + dx * b, y, z + dz) for y, b in ((-2, 7), (4, 5)) for dx in (-1, 1) for dz in ((0,) if _BAS == VYER["sida"] else (-4, 4))]
        c.form([(*q, 1) for q in _holje([P(CX + hx, hy, hz) for hx, hy, hz in hall])], farg, 1.3, skugga=0.1)


def _skruv(c: Duk, z: float) -> None:
    """Skruven som trycker ihop valsarna, med ett tvärhandtag. En på var gavel."""
    x, y = P(CX, 110, z)[:2]
    c.strek([(x, y), (x, y - 10)], 3.8, "#3a3530", spets=False)
    c.band([(x - 9, y - 10), (x + 9, y - 10)], 4.4, ROTT, 1.1, rund=True)


def gavel_b(c: Duk) -> None:
    _skruv(c, DJUP)
    _gavel(c, DJUP, morkare(JARN, 0.12))


def ranna(c: Duk) -> None:
    """Rännan ner till valsarna, på ett stag."""
    _bjalke(c, [P(CX - 38, 88, 30), P(CX - 18, 40, 54)], 3.6, TRA, 1.0)
    c.form([P(CX - 47, 93, 17, 1), P(CX - 47, 93, 42, 1), P(CX - 4, 78, 42, 1), P(CX - 4, 78, 17, 1)], TRA, 1.4, monster=randigt("#7a5632", 7, 0.9, 0.5), skugga=0.15)
    c.band([P(CX - 47, 95, 42), P(CX - 4, 80, 42)], 4.4, morkare(TRA, 0.1), 1.0)


def utkast(c: Duk) -> None:
    """Rännan den far ut genom: lång och med kanter, så att det syns på håll åt vilket håll den skjuter."""
    c.band([P(CX + 10, 74, 48), P(CX + 58, 80, 48)], 4.4, morkare(TRA, 0.1), 1.0)
    _bjalke(c, [P(CX + 48, 74, 30), P(CX + 20, 34, 54)], 3.6, TRA, 1.0)
    c.form([P(CX + 10, 67, 12, 1), P(CX + 10, 67, 48, 1), P(CX + 58, 74, 48, 1), P(CX + 58, 74, 12, 1)], TRA, 1.4, monster=randigt("#7a5632", 6, 0.9, 0.5), skugga=0.15)
    c.band([P(CX + 12, 71, 12), P(CX + 59, 78, 12)], 5.0, ROTT, 1.1)


def kant(c: Duk) -> None:
    """Rännans närmaste kant, framför veden som ligger i den."""
    c.band([P(CX - 48, 96, 17), P(CX - 8, 83, 17)], 5.0, TRA, 1.1)


def vals(c: Duk, fas: int) -> None:
    """En vals av ljust trä med järnbeslag i änden. Origo mitt i änden vid hjulet."""
    z = _stock(c, (0, 0, 0), (0, 0, DJUP), (1, 0, 0), (0, 1, 0), R, VALS, "#dcc490", 8, fas / FASER)[2]
    for k in range(4):
        a = TAU * (k + fas / FASER) / 8
        x, y = 7.4 * math.cos(a), 7.4 * math.sin(a)
        c.strek([P(-x, -y, z), P(x, y, z)], 1.3, "#7a5632", 0.85, spets=False)
    c.form([P(3.4 * math.cos(TAU * k / 12), 3.4 * math.sin(TAU * k / 12), z) for k in range(12)], JARN, 1.0, skugga=0)


def gavel_a(c: Duk) -> None:
    """Gaveln vid hjulet, skruven som trycker ihop valsarna, och remmen från hjulet."""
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
    if _BAS != VYER["sida"]:
        for z in (-14, 14):
            c.band([P(s, 0, z), P(s, 30, 0)], 4.6, TRA, 1.0)
    # Kedjan till hjulet
    hx, hy = P(*FASTEN["hjul"])[:2]
    vx, vy = P(s, VEV, -3)[:2]
    for d in (-4, 4):
        mx, my = (hx + vx) / 2, (hy + vy) / 2 + 4
        c.strek([(vx, vy + d), (mx, my + d * 0.8), (hx - 2, hy + d)], 1.9, "#3a3530", 0.9, spets=False)
    c.band([P(s, -1), P(s + 0.5, 60), P(s - 0.5, 142)], 7.6, TRA, 1.4)
    c.band([P(s, 112), P(s + 15, 137)], 4.0, TRA, 1.0)
    c.band([P(s - 6, 141), P(BLOCK[0] + 9, 144)], 6.6, TRA, 1.4)
    # Repet från spelet upp längs stolpen och ut över trissan
    tx, ty = P(BLOCK[0], BLOCK[1] - 1)[:2]
    px, py = P(s, 132)[:2]
    c.strek([(vx + 5, vy), (px + 5, py), (tx - 5 * _BAS[0][0], ty + 2)], 1.9, REP, 1, spets=False)
    c.form(oval(tx, ty, 5.6 * max(0.5, _BAS[0][0]), 5.6), JARN, 1.3, skugga=0.1)
    c.dot(tx, ty, 1.6, "#c3c9cb", 1)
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
    l = math.hypot(MUN[0] - RANNA[0], MUN[1] - RANNA[1])
    ux, uy = (MUN[0] - RANNA[0]) / l, (MUN[1] - RANNA[1]) / l
    _stock(c, (-14 * ux, -14 * uy, 0), (14 * ux, 14 * uy, 0), (-uy, ux, 0), (0, 0, 1), 5.5, "#8a6844", "kluven_ved", 7, 0.3, "#5a4028")


def _i_vy(namn: str, rita):
    def ut(c: Duk) -> None:
        global _BAS
        _BAS = VYER[namn]
        rita(c)
        _BAS = VYER["sida"]
    return ut


# Hjulet, veven, stenen och repet är en bild var, som spelet lägger dit. Resten är en bild i varje vy: mangel_<del>_<vyns nummer>.
DELAR = {"mangel_hjul": hjul, "mangel_vev": vev, "mangel_sten": sten, "mangel_rep": rep}
for _n, _vy in enumerate(VYER):
    for _namn, _del in {"gavel_a": gavel_a, "gavel_b": gavel_b, "ranna": ranna, "kant": kant, "ut": utkast, "galge": galge, "ved": ved, **{f"vals{i}": (lambda c, i=i: vals(c, i)) for i in range(FASER)}}.items():
        DELAR[f"mangel_{_namn}_{_n}"] = _i_vy(_vy, _del)


def hel(c_ut: dict, vy: int, sjunkit: float = 0.3, varv: float = 0.0):
    """Hela mangeln som en bild i en av vyerna, som spelet lägger ihop den: c_ut är rendera_delar(DELAR)."""
    from PIL import Image
    im = Image.new("RGBA", (460, 460))
    f = fasten()[vy]

    def lagg(namn, at, platt=False):
        b, px, py = c_ut[namn]
        x, y = 230 + at[0] / STORLEK * 2, 330 + at[1] / STORLEK * 2
        if platt:
            # Hjulet ligger i modellens plan genom x och y
            ax, ay = max(0.05, f["framat"][0]), f["framat"][1]
            b = b.transform(im.size, Image.AFFINE, (1 / ax, 0, px - x / ax, -ay / ax, 1, py - y + ay / ax * x), Image.BICUBIC)
            x, y, px, py = 0, 0, 0, 0
        im.alpha_composite(b, (max(0, round(x - px)), max(0, round(y - py))))
    y = f["sten_upp"] + (f["sten_ner"] - f["sten_upp"]) * sjunkit
    for d in f["ordning"]:
        if d in ("vals_n", "vals_o"):
            lagg(f"mangel_vals0_{vy}", f["nedre" if d == "vals_n" else "ovre"])
        elif d == "ved":
            lagg(f"mangel_ved_{vy}", f["ranna"])
        elif d == "sten":
            lagg("mangel_sten", (f["rep"][0], y))
        elif d in ("hjul", "vev"):
            lagg(f"mangel_{d}", f[d], d == "hjul")
        elif d != "rep":
            lagg(f"mangel_{d}_{vy}", (0, 0))
    return im
