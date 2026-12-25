"""
De gömda figurerna, som klippdockor i en egen atlas: älgen, skvadern, krabban, kycklingen, hönsen som går Lucia,
mannen som springer efter sin hatt, och de gamla tomtarna (tomtar.py). Vad de är till för står i docs/gomt.md.

    python art/render.py gomt          # game/art/gomt/figurer@2x.png, figurer_kant.png och figurer_rig.json
    python art/gomt/figurer.py         # art/out/gomt-figurer.jpg, alla figurer och rörelser på gräs

Samma mått och samma rigg som djuren (art/animals/djur.py) och folket (art/people/folk.py).
"""
from __future__ import annotations

import math
import sys
from pathlib import Path

if __name__ == "__main__":
    sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from animals import djur
from people.docka import Pose, Rigg, Rorelse
from people.dockstil import Duk, ljusare, morkare, oval
from people.rorelser import nyckla

TAU = math.tau
RIGG = Rigg("figurer", "figurer@2x.png")


def _docka(namn, delar, ordning, rorelser, hojd, figurer=None, **mer):
    djur.docka(namn, delar, ordning, rorelser, hojd, figurer, rigg=RIGG, **mer)


# ---------------------------------------------------------------------------
# Älgen. Tio centimeter högre än traktorn och helt utan ärende.

ALG, ALG_MORK, STRUMPA, HORN, MULE = "#6b543f", "#4c3b2d", "#b9ab95", "#cdb084", "#8a7058"


def _alg() -> None:
    def kropp(c):
        q = c.form([(-66, -118), (-65, -136), (-52, -146), (-30, -148), (-4, -150), (18, -160), (34, -164), (50, -154), (60, -134), (58, -112), (44, -94), (22, -88), (-6, -86), (-34, -90), (-56, -100)], ALG, 1.9)
        with c.klipp(q):
            c.glaze([(-70, -106), (-30, -96), (10, -94), (40, -98), (62, -110), (60, -80), (-70, -80)], ALG_MORK, 0.7, 4)
        c.skugga(q, 0.16)
        c.kontur(q, 1.7)
        # Manken är ruggig och bogen syns
        for x, y in ((12, -156), (20, -160), (28, -163), (36, -162), (43, -157)):
            c.strek([(x, y), (x - 5, y + 9)], 1.0, opacity=0.55)
        c.strek([(40, -142), (32, -126), (34, -108)], 1.1, opacity=0.5)
        c.strek([(-46, -138), (-54, -122), (-50, -106)], 1.1, opacity=0.5)
        for x, y in ((-30, -128), (-12, -120), (4, -130), (-20, -108), (14, -112)):
            c.strek([(x, y), (x - 5, y + 4)], 0.9, opacity=0.4)

    def skovel(c, farg):
        """Ett skovelhorn från sidan: en bred skål med taggar uppåt och framåt."""
        c.form([(80, -181, 1), (74, -190), (60, -197), (46, -208), (38, -224, 1), (50, -217), (53, -232, 1), (62, -219), (68, -236, 1), (75, -220), (84, -235, 1), (88, -218), (100, -228, 1), (101, -212),
                (113, -214, 1), (106, -200), (96, -191), (88, -181, 1)], farg, 1.8)
        for a, b in (((60, -203), (55, -217)), ((74, -204), (70, -219)), ((88, -203), (87, -217)), ((97, -199), (101, -209))):
            c.strek([a, b], 0.9, opacity=0.45)

    def oron(c):
        c.form([(72, -178), (60, -186), (50, -184), (55, -175), (68, -170)], ALG, 1.5)
        c.strek([(67, -177), (56, -181)], 1.0, opacity=0.6)

    def huvud(c):
        c.form([(76, -140), (82, -132), (80, -112), (75, -104, 1), (72, -116), (68, -132)], ALG_MORK, 1.4)
        q = c.form([(34, -160), (54, -172), (72, -183), (86, -184), (100, -174), (116, -158), (130, -150), (136, -140), (134, -128), (124, -122), (112, -124), (100, -132), (88, -138), (74, -134), (60, -118), (44, -106), (28, -112), (24, -140)], ALG, 0, skugga=0)
        with c.klipp(q):
            c.glaze([(110, -160), (138, -152), (140, -118), (108, -120), (102, -138)], "#a58a6e", 0.8, 3)
        c.skugga(q, 0.14)
        c.kontur(q, 1.75, utom=lambda x, y: x < 47)
        c.form([(126, -145), (131, -143), (130, -138), (126, -139)], ALG_MORK, 0.8, skugga=0)
        c.strek([(133, -129), (122, -127.5), (113, -130)], 1.3)
        # Ögat är lugnt och halvslutet
        c.dot(91, -167, 2.5)
        c.dot(91.8, -168, 0.8, "#ffffff")
        c.strek([(86.5, -170), (91.5, -171), (96, -167.6)], 1.9)
        for x, y in ((44, -146), (52, -136), (48, -124), (60, -148)):
            c.strek([(x, y), (x - 3, y + 7)], 0.9, opacity=0.45)

    def framat(c):
        """Huvudet vänt mot den som spelar. Ingen brådska i blicken."""
        c.form([(30, -160), (52, -170), (66, -168), (76, -150), (72, -122), (58, -108), (42, -104), (26, -114), (24, -140)], ALG, 1.8, skugga=0.12, utom=lambda x, y: x < 47)
        for s in (-1, 1):
            c.form([(74 + s * 12, -178), (74 + s * 26, -186), (74 + s * 36, -181), (74 + s * 27, -172), (74 + s * 13, -170)], ALG, 1.5)
            c.strek([(74 + s * 17, -176), (74 + s * 29, -180)], 1.0, opacity=0.6)
        c.form([(70, -122), (78, -122), (77, -106), (74, -98, 1), (71, -106)], ALG_MORK, 1.4)
        q = c.form([(74, -190), (86, -186), (90, -172), (87, -154), (91, -138), (88, -124), (74, -118), (60, -124), (57, -138), (61, -154), (58, -172), (62, -186)], ALG, 1.9)
        with c.klipp(q):
            c.glaze([(54, -146), (94, -146), (96, -112), (52, -112)], "#a58a6e", 0.8, 3)
        c.skugga(q, 0.12)
        c.kontur(q, 1.7)
        for s in (-1, 1):
            c.form(oval(74 + s * 6, -136, 2.5, 3.2, s * 0.35), ALG_MORK, 0.8, skugga=0)
            c.dot(74 + s * 11.5, -168, 2.5)
            c.dot(74 + s * 11.5 + 0.8, -169, 0.8, "#ffffff")
            c.strek([(74 + s * 7, -171.6), (74 + s * 11.5, -172.4), (74 + s * 16, -169.4)], 1.9)
        c.strek([(65, -126), (74, -124), (83, -126)], 1.3)

    def skovlar_fram(c):
        for s in (-1, 1):
            c.form([(74 + s * 8, -186, 1), (74 + s * 20, -192), (74 + s * 34, -194), (74 + s * 50, -200), (74 + s * 60, -212, 1), (74 + s * 50, -211), (74 + s * 53, -226, 1), (74 + s * 41, -214), (74 + s * 39, -232, 1), (74 + s * 30, -215),
                    (74 + s * 24, -229, 1), (74 + s * 19, -211), (74 + s * 12, -214, 1), (74 + s * 10, -200), (74 + s * 4, -190, 1)], HORN, 1.8)
            for a, b in (((22, -200), (24, -217)), ((34, -201), (37, -219)), ((45, -204), (50, -216))):
                c.strek([(74 + s * a[0], a[1]), (74 + s * b[0], b[1])], 0.9, opacity=0.45)

    def svans(c):
        c.form([(-60, -138), (-67, -139), (-73, -130), (-69, -122), (-63, -128)], ALG, 1.4)

    def ben(x, farg, ljus, bak):
        def ovre(c):
            # Öppen upptill, så att bogen och låret växer ihop med kroppen
            c.form([(x - 13, -124), (x + 12, -124), (x + 11, -100), (x + 8, -78), (x + 6, -54), (x - 5, -54), (x - 7, -78), (x - 11, -100)] if not bak else
                   [(x - 12, -130), (x + 16, -128), (x + 15, -104), (x + 9, -82), (x + 5, -62), (x + 4, -54), (x - 7, -54), (x - 9, -72), (x - 11, -90), (x - 14, -112)], farg, 1.7, skugga=0.12,
                   utom=lambda px, py: py < -90)

        def undre(c):
            c.lem(x, -56, -9, 10.4, 7.6, ljus, topp=False, skugga=0.15)
            c.form([(x - 5, -10, 1), (x + 4.6, -10, 1), (x + 9.5, 0, 1), (x - 5, 0, 1)], "#3b2f27", 1.4, skugga=0.1)
            c.strek([(x + 1.6, -9), (x + 3.6, -0.6)], 0.8, "#b9ab95", 0.7)
        return ovre, undre

    delar = {"kropp": (None, (0, -120), kropp), "huvud": ("kropp", (44, -142), huvud), "horn": ("huvud", (84, -182), lambda c: skovel(c, HORN)),
             "horn2": ("huvud", (84, -182), lambda c: skovel(c, morkare(HORN, 0.22))), "oron": ("huvud", (70, -177), oron), "svans": ("kropp", (-62, -137), svans)}
    for k, x, bak in (("ben1", 40, 0), ("ben2", 28, 0), ("ben3", -44, 1), ("ben4", -56, 1)):
        nara = k in ("ben1", "ben3")
        o, u = ben(x, ALG if nara else morkare(ALG, 0.28), STRUMPA if nara else morkare(STRUMPA, 0.22), bak)
        delar[k] = ("kropp", (x, -106), o)
        delar[k + "u"] = (k, (x, -56), u)
    delar = djur._forstora(delar, 0.82)
    fot = [(k + "u", x * 0.82, 0) for k, x in (("ben1", 40), ("ben2", 28), ("ben3", -44), ("ben4", -56))]
    steg = djur._gangart(fot, 21, lyft=0.05, gung=0.7, nick=2.4, trav=False)

    def med_horn(rita, vifta=0.0):
        def ny(p, t):
            rita(p, t)
            p.lagg("horn2", 0, 7, 2.4)
            p.vrid("oron", vifta * nyckla(t, (0, 0), (0.5, 0), (0.55, 1), (0.6, -0.4), (0.66, 1), (0.72, 0)))
        return ny

    def tugga(p, t):
        """Mulen i hallonbladen, och käkarna går."""
        p.vrid("huvud", 44 + 3 * math.sin(TAU * t * 4))
        p.v["huvud"][2] = 9
        p.vrid("svans", 10 * math.sin(TAU * t * 2))

    ordn = ["svans", "ben2", "ben2u", "ben4", "ben4u", "kropp", "ben1", "ben1u", "ben3", "ben3u", "horn2", "oron", "huvud", "horn"]
    _docka("alg", delar, ordn,
           {"ga": Rorelse(med_horn(steg), 14, 96), "vila": Rorelse(med_horn(djur._sta(3, 12), 24), 30, fart=8), "ata": Rorelse(med_horn(tugga, 14), 24, fart=8)}, 190,
           {"alg": {}, "alg_tittar": {k: djur._forstora({"d": (None, (0, 0), f)}, 0.82)["d"][2] for k, f in (("huvud", framat), ("horn", skovlar_fram))} | {"horn2": None, "oron": None}}, skugga=170)


# ---------------------------------------------------------------------------
# Skvadern: hare fram och tjäder bak. Finns inte.


def _skvader() -> None:
    PALS, MAGE, FJADER = "#b08d66", "#efe5d0", "#5d5147"

    def kropp(c):
        c.form([(-15, -9), (-19, -17), (-13, -25), (0, -28), (12, -28), (19, -21), (17, -10), (8, -4), (-6, -3)], PALS, 1.6)
        c.form([(10, -20), (18, -19), (16, -9), (8, -5), (6, -11)], MAGE, 0, skugga=0)

    def huvud(c):
        c.form([(17, -39), (9, -52), (7, -66), (12, -69), (18, -58), (22, -42)], PALS, 1.4)
        c.strek([(15, -46), (12, -60)], 1.6, "#d9a48f", 0.8)
        c.form([(21, -40), (18, -56), (20, -69), (25, -69), (27, -56), (26, -41)], PALS, 1.4)
        c.strek([(23, -46), (23, -62)], 1.6, "#d9a48f", 0.8)
        c.form([(12, -28), (13, -38), (20, -44), (30, -41), (35, -34), (32, -27), (23, -23), (14, -22)], PALS, 1.6)
        c.form([(28, -33), (35, -33), (33, -27), (26, -26)], MAGE, 0, skugga=0)
        c.form([(33.4, -35.6), (36.8, -34.6), (34.6, -32.4)], "#8d5a4a", 0.7, skugga=0)
        c.dot(25.5, -35.5, 2.1)
        c.dot(26.2, -36.3, 0.7, "#ffffff")
        c.strek([(33, -31), (42, -33)], 0.6, opacity=0.6)
        c.strek([(33, -30), (41, -28.5)], 0.6, opacity=0.6)

    def vinge(c):
        c.form([(6, -24), (-4, -28), (-18, -26), (-33, -18), (-24, -17), (-29, -11), (-18, -12), (-18, -7), (-6, -10), (4, -15)], FJADER, 1.5)
        for a in ([(-24, -20), (-8, -21)], [(-21, -14), (-8, -16)]):
            c.strek(a, 1.0, "#e9dfca", 0.75)
        c.dot(-1, -21, 1.6, "#e9dfca", 0.9)

    def stjart(c):
        c.form([(-14, -16), (-30, -28), (-41, -30), (-36, -22), (-43, -18), (-34, -13), (-34, -7), (-15, -9)], morkare(FJADER, 0.15), 1.5)
        for a in ([(-37, -26), (-20, -16)], [(-37, -17), (-20, -13)]):
            c.strek(a, 1.0, "#e9dfca", 0.7)

    def framben(x, f):
        return lambda c: c.form([(x - 3.4, -12), (x + 3.4, -12), (x + 3, -3), (x + 7, -1.4), (x + 6, 0, 1), (x - 3, 0, 1)], f, 1.3, skugga=0.1)

    def bakben(x, f):
        return lambda c: c.form([(x - 7, -15), (x + 5, -17), (x + 8, -9), (x + 4, -4), (x + 14, -2.6), (x + 14, 0, 1), (x - 5, 0, 1), (x - 8, -7)], f, 1.4, skugga=0.12)

    d = {"kropp": (None, (0, -14), kropp), "huvud": ("kropp", (16, -28), huvud), "vinge": ("kropp", (4, -21), vinge), "stjart": ("kropp", (-13, -13), stjart),
         "ben1": ("kropp", (12, -11), framben(12, PALS)), "ben2": ("kropp", (8, -11), framben(8, morkare(PALS, 0.2))),
         "ben3": ("kropp", (-6, -12), bakben(-6, PALS)), "ben4": ("kropp", (-9, -12), bakben(-9, morkare(PALS, 0.2)))}

    def vila(p, t):
        p.vrid("huvud", nyckla(t, (0, 0), (0.2, 0), (0.25, -10), (0.5, -10), (0.55, 4), (0.8, 4), (0.85, 0)))
        p.v["huvud"][2] = 0.5 * math.sin(TAU * t * 6)
        p.vrid("vinge", 5 * max(0, math.sin(TAU * t)) ** 6)

    def hoppa(p, t):
        a = math.sin(math.pi * t)
        p.v["kropp"][2] = -15 * a
        p.vrid("kropp", -14 * math.cos(math.pi * t))
        for k, v in (("ben1", -52), ("ben2", -44), ("ben3", 50), ("ben4", 58)):
            p.vrid(k, v * a)
        p.vrid("vinge", 26 * a)
        p.vrid("huvud", 8 * math.cos(math.pi * t))

    def flyga(p, t):
        slag = math.sin(TAU * t)
        p.v["kropp"][2] = -5 - 3 * math.cos(TAU * t)
        p.vrid("kropp", -16)
        p.vrid("vinge", 74 + 62 * slag)
        p.skala("vinge", 1.25, 1.1)
        for k, v in (("ben1", -58), ("ben2", -50), ("ben3", 72), ("ben4", 80)):
            p.vrid(k, v)
        p.vrid("stjart", 14)
        p.vrid("huvud", 8)

    _docka("skvader", d, ["stjart", "ben2", "ben4", "kropp", "ben1", "ben3", "huvud", "vinge"],
           {"vila": Rorelse(vila, 40, fart=8), "ga": Rorelse(hoppa, 8, 62), "flyga": Rorelse(flyga, 6)}, 66, skugga=58)


# ---------------------------------------------------------------------------
# Kycklingen och krabban


def _smadjur() -> None:
    GUL = "#f0cf5e"

    def kropp(c):
        c.form([(-9, -8), (-13, -14), (-8, -17), (0, -18), (7, -15), (8, -8), (2, -4), (-5, -4)], GUL, 1.4)

    def huvud(c):
        c.form(oval(7, -22, 7.4, 7), GUL, 1.4, skugga=0.12)
        c.form([(13, -24, 1), (18.5, -21.4, 1), (13, -19.4, 1)], "nabb", 1.0, skugga=0)
        c.dot(9.4, -23.4, 1.5)
        c.strek([(5, -29), (4, -32)], 0.9, opacity=0.7)
        c.strek([(7, -29.4), (8, -32)], 0.9, opacity=0.7)

    def vinge(c):
        c.form([(2, -14), (-5, -15), (-10, -11), (-4, -9), (1, -10)], morkare(GUL, 0.1), 1.1, skugga=0.1)

    def ben(x):
        def rita(c):
            c.strek([(x, -5), (x + 0.4, -0.6), (x + 4, -0.4)], 1.7, "#cf8f2c", spets=False)
        return rita

    d = {"kropp": (None, (0, -6), kropp), "ben1": ("kropp", (2, -5), ben(2)), "ben2": ("kropp", (-3, -5), ben(-3)), "huvud": ("kropp", (5, -16), huvud), "vinge": ("kropp", (1, -13), vinge)}

    def pip(p, t):
        n = max(0, math.sin(TAU * t * 2)) ** 3
        p.vrid("huvud", -14 * n)
        p.vrid("vinge", 24 * n)

    _docka("kyckling", d, ["ben2", "kropp", "ben1", "huvud", "vinge"], {"ga": Rorelse(djur._fagel_ga(1.6, 38, 6), 6, 15), "vila": Rorelse(pip, 24, fart=8), "ata": Rorelse(djur._hona_pick, 14)}, 32, skugga=26)

    ROD = "#c4593a"

    def skal(c):
        for s in (-1, 1):
            c.strek([(s * 4, -15), (s * 4.6, -19.4)], 1.4)
            c.dot(s * 4.7, -20.2, 1.9)
        c.form([(-15, -8), (-13, -14), (-5, -16.4), (5, -16.4), (13, -14), (15, -8), (9, -3.4), (0, -2.6), (-9, -3.4)], ROD, 1.5)
        c.strek([(-5, -7), (0, -5.8), (5, -7)], 1.1)
        for x, y in ((-7, -12), (0, -13.4), (7, -12)):
            c.dot(x, y, 1.0, "#f0c8a8", 0.8)

    def benpar(s, m):
        def rita(c):
            for i in range(3):
                x = s * (9 + i * 1.6)
                c.strek([(x, -7 + i * 1.6), (x + s * (8 - i), -10 + i * 3), (x + s * (10.5 - i * 1.4), -0.5)], 2.1, morkare(ROD, 0.18 if m else 0.08), spets=False)
        return rita

    def klo(s):
        def rita(c):
            c.strek([(s * 12, -12), (s * 19, -16)], 3.2, ROD, spets=False)
            c.form([(s * 17, -15), (s * 19, -22), (s * 25, -26), (s * 23.6, -21, 1), (s * 28.6, -22), (s * 27, -16), (s * 21, -13)], ROD, 1.3, skugga=0.12)
        return rita

    k = {"kropp": (None, (0, -8), skal), "ben1": ("kropp", (10, -8), benpar(1, False)), "ben2": ("kropp", (-10, -8), benpar(-1, True)), "klo1": ("kropp", (12, -12), klo(1)), "klo2": ("kropp", (-12, -12), klo(-1))}

    def kila(p, t):
        f = TAU * t
        p.v["kropp"][2] = -1.4 * abs(math.sin(f))
        p.v["ben1"][0], p.v["ben2"][0] = 15 * math.sin(f), 15 * math.sin(f + 1.4)
        p.v["klo1"][0], p.v["klo2"][0] = -6, 6

    def vinka(p, t):
        a = nyckla(t, (0, 0), (0.55, 0), (0.6, 1), (0.66, 0.2), (0.72, 1), (0.8, 0))
        p.vrid("klo1", -34 * a)
        p.v["kropp"][2] = 0.6 * math.sin(TAU * t * 2)

    _docka("krabba", k, ["ben2", "ben1", "klo2", "kropp", "klo1"], {"ga": Rorelse(kila, 4, 16), "vila": Rorelse(vinka, 40, fart=8)}, 28, skugga=44)


# ---------------------------------------------------------------------------
# Hönsen den 13 december


def _lucia() -> None:
    def krona(c):
        """En krans av lingonris och fyra ljus. Den sitter bra."""
        for i, x in enumerate((9.5, 14.5, 20, 25.5)):
            y = -52 - (1.6 if i in (1, 2) else 0)
            c.form([(x - 1.9, y, 1), (x + 1.9, y, 1), (x + 1.9, y - 15, 1), (x - 1.9, y - 15, 1)], "#fbf6e6", 1.0, skugga=0.08)
            c.form([(x - 2.7, y - 17.6), (x, y - 27, 1), (x + 2.7, y - 17.6), (x, y - 15)], "#f9b934", 0.7, skugga=0)
            c.dot(x, y - 18.4, 1.4, "#fff3c4", 1)
        c.band([(7, -49.5), (17, -52.5), (28, -49)], 5.0, "#4f6b3a", 1.0)
        for i in range(7):
            c.dot(8.5 + i * 3.2, -50.6 - 1.4 * math.sin(i * 1.1), 1.2, "#c8392b", 1)

    def glitter(c):
        c.band([(8, -49), (17, -53), (27, -49)], 3.4, "#dfe3e4", 0.9)
        for i in range(8):
            x, y = 8 + i * 2.7, -50.6 - 1.8 * math.sin(i * 0.45)
            c.strek([(x - 2, y - 2.6), (x + 2, y + 2.6)], 0.9, "#ffffff", 1, spets=False)
            c.strek([(x + 2, y - 2.4), (x - 2, y + 2.4)], 0.9, "#aab3b6", 0.9, spets=False)

    def strut(c):
        c.form([(8, -46, 1), (17, -78, 1), (29, -47, 1), (18, -43.6)], "#f4efe0", 1.5)
        for x, y in ((17, -66), (15, -55), (22, -53)):
            for a in range(3):
                b = a * math.pi / 3
                c.strek([(x - 2.8 * math.cos(b), y - 2.8 * math.sin(b)), (x + 2.8 * math.cos(b), y + 2.8 * math.sin(b))], 1.0, "#d9a93a", 1, spets=False)

    def skarp(c):
        """Det röda bandet om midjan, knutet bak."""
        c.band([(3, -28), (-1, -17), (1, -7)], 3.6, "#c2402f", 1.0)

    v = "hona_vit"
    delar = {
        "kropp": (None, (0, -10), djur._hona_kropp(v)), "ben1": ("kropp", (2, -10), djur._fagelben(2)), "ben2": ("kropp", (-3, -10), djur._fagelben(-3)),
        "huvud": ("kropp", (8, -24), djur._hona_huvud(v)), "hatt": ("huvud", (18, -45), None), "vinge": ("kropp", (4, -20), djur._hona_vinge(v)), "skarp": ("kropp", (0, -18), None),
    }

    def skrida(p, t):
        """Skrider. Huvudet får inte nicka, för där står ljusen."""
        djur._fagel_ga(0.8, 24, 0)(p, t)
        p.v["huvud"][0] = -p.v["kropp"][0]
        p.v["huvud"][1] = 0

    def sta(p, t):
        p.v["kropp"][2] = 0.5 * math.sin(TAU * t)

    _docka("hona_lucia", delar, ["ben2", "kropp", "skarp", "ben1", "huvud", "hatt", "vinge"], {"ga": Rorelse(skrida, 8, 20), "vila": Rorelse(sta, 16, fart=8)}, 74,
           {"hona_lucia": {"hatt": krona, "skarp": skarp}, "hona_tarna": {"hatt": glitter}, "hona_stjarngosse": {"hatt": strut}}, skugga=52)


# ---------------------------------------------------------------------------
# Mannen som äger hatten


def _hattlos() -> None:
    from dataclasses import replace
    from people import folk, halvprofil
    from people import kroppsdelar as K
    from people.rorelser import rorelser, skelett
    m = replace(K.STADIG, typ="hattman", barm=0, bak=12.5, fram=12, mage=8, axelbredd=15, hoftbredd=16, hoft_y=-60, ben=(28, 32), fall=-54, topp=-109, hals=(3, -109), huvud=(7, -126), axel=(-2, -100))
    sk = skelett(m)
    sk.namn = m.typ
    RIGG.skelett[m.typ] = sk
    RIGG.rorelser[m.typ] = {k: v for k, v in rorelser(m).items() if k in ("ga_fri", "lunka_fri", "spring_fri", "vila_fri", "hoft_f", "skugga_f", "heja", "sitta")}
    halvprofil.koppla(sk, RIGG.rorelser[m.typ], m)
    drakt = K.Drakt("#efe8d8", byxor="#4c5058", byxliv=True, vast="#4c5058", knappar="#c9b98a", krage="#f6f1e4", skor="kanga", sko="#2f2722", ficka="klocka", scarf=None)
    folk.HATTAR["ingen"] = lambda c, vy: c.strek([(-0.4, -17), (0.4, -17)], 0.4, "#6e6258", 0.4)
    gammal, folk.RIGG = folk.RIGG, RIGG
    try:
        folk._figur("hattlos", m, folk._bygg("hattlos", m, drakt, "s_handlare", "ingen"), "fri", "vila_fri")
    finally:
        folk.RIGG = gammal


def _samla() -> None:
    _alg()
    _skvader()
    _smadjur()
    _lucia()
    _hattlos()
    from gomt import tomtar
    tomtar.samla(RIGG)


def bygg(mapp) -> None:
    """Anropas av art/render.py."""
    RIGG.skriv(mapp)


_samla()


def ark(ut: Path) -> None:
    """Varje figur i sina rörelser, i zoom 2 och som den ser ut i spelets normalläge."""
    from PIL import Image
    from people.docka import satt_ihop
    rader = [("alg", "ga", 6), ("alg", "vila", 3), ("alg", "ata", 3), ("alg_tittar", "vila", 1), ("skvader", "vila", 3), ("skvader", "ga", 5), ("skvader", "flyga", 6), ("kyckling", "ga", 6), ("krabba", "ga", 4), ("krabba", "vila", 4),
             ("hona_lucia", "ga", 4), ("hona_tarna", "ga", 4), ("hona_stjarngosse", "ga", 4), ("hattlos", "spring_fri", 6), ("hattlos", "vila_fri", 2)]
    rader += [(f, r, 6) for f in RIGG.figurer if f.startswith("tomte") for r in RIGG.rorelser[RIGG.figurer[f].skelett] if r.startswith("ga") and r.endswith(RIGG.figurer[f].hall)]
    bilder = []
    RIGG.rendera()
    for figur, ror, n in rader:
        r = RIGG.rorelser[RIGG.figurer[figur].skelett][ror]
        for i in range(n):
            bilder.append(satt_ihop(RIGG, figur, "sida", ror, i * r.bilder // n, zoom=1.0, ram=(230, 215), fot=(105, 200)))
        if figur.startswith("tomte") or figur == "hattlos":
            for vy in ("f45", "fram", "b45", "bak"):
                bilder.append(satt_ihop(RIGG, figur, vy, ror, 2, zoom=1.0, ram=(230, 215), fot=(105, 200)))
    im = Image.new("RGBA", (8 * 230, (len(bilder) + 7) // 8 * 215), "#b3bf7c")
    for k, b in enumerate(bilder):
        im.alpha_composite(b, (k % 8 * 230, k // 8 * 215))
    im.convert("RGB").save(ut, quality=90)


if __name__ == "__main__":
    from gomt import figurer as _denna        # samma modul som tomtar.py ser
    _denna.ark(Path(__file__).resolve().parent.parent / "out" / "gomt-figurer.jpg")
