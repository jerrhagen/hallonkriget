"""
Personerna som bara finns i berättelsen: prosten, Elsa i Norrköping, mejeribilens chaufför och tidningens fotograf,
och sakerna de håller i. De byggs som folket i people/folk.py men hamnar aldrig i spelets atlas: scen.py lägger
till dem när en bild ritas och tar bort dem igen.
"""
from __future__ import annotations

import math

from people.dockstil import Duk, prickigt, randigt, rutigt
from people.kroppsdelar import GUMMA, LANG, POJKE, RUND, SMAL, STADIG, Ansikte, Drakt

SVART = "#45434a"


def prosthatt():
    from people.hattar import bratte
    return bratte("#3d3b41", 15, 27, "#26242a", hang=1)


def samla() -> None:
    """Lägger till personerna i folkets rigg."""
    from animals import sittande
    from people import folk
    from people import hattar as H
    from people.folk import Sida, _folk

    sittande.samla()

    folk.HATTAR["prosthatt"] = prosthatt()
    folk.HATTAR["mejerikeps"] = H.keps("#f1ebdc", "#2f2b2a", knapp=False, blank=True)
    folk.HATTAR["presshatt"] = H.bratte("#8a7a5c", 15, 22, "#3b3f4a", hang=2)

    folk.ANSIKTEN["x_prosten"] = Ansikte("potatis", 1.0, har="#d9d3c6", skagg="#d9d3c6", skaggform="polis", kind=1.5, rod=.8, glasogon=True, rynkor=2, bryn=1.1)
    folk.ANSIKTEN["x_elsa"] = Ansikte("potatis", .9, har="#f3efe6", kvinna=True, harform="knut", glasogon=True, rynkor=2, kind=1.0, rod=.6, bryn=1.0)
    folk.ANSIKTEN["x_evert"] = Ansikte("lang", 1.1, har="#7a5638", skaggform="stubb", haka=.5, lang=2, kind=-.3, bryn=1.3)
    folk.ANSIKTEN["x_fotografen"] = Ansikte("spets", 1.0, har="#4a3c32", harform="kort", glasogon=True, haka=-.5, rynkor=0, lang=1, bryn=.9)

    _folk("x_prosten", Sida(Drakt(SVART, byxor="#3a383f", byxliv=True, vast="#3a383f", knappar="#1f1e22", krage="#fdfaf0", sko="#2a2829"), "prosthatt", RUND), "fri", "bjud")
    _folk("x_prosten_servett", Sida(Drakt(SVART, byxor="#3a383f", byxliv=True, vast="#3a383f", knappar="#1f1e22", krage="#fdfaf0", sko="#2a2829", extra=(servetten,)), "prosthatt", RUND), "fri", "bjud", ansikte="x_prosten")
    _folk("x_elsa", Sida(Drakt("#7f6a86", prickigt("#e9dfe4", 8, 1.2), byxor="#4a4450", kjol="#7f6a86", kjolmonster=prickigt("#e9dfe4", 8, 1.2), forklade="#f3ead6", krage="#fbf7ec", skor="trasko", strumpa="#cfc6b8"), "prosthatt", GUMMA),
          "hand", "sticka")
    _folk("x_evert", Sida(Drakt("#f1ebdc", byxor="#5a6472", byxliv=False, knappar="#8a8478", krage="#e4dcc8", sko="#3a302a", ficka="nasduk"), "mejerikeps", LANG), "fri", "bjud")
    _folk("x_fotografen", Sida(Drakt("#a08a5e", rutigt("#6d5a3a", 8, 1.6), byxor="#5b5148", byxliv=False, krage="#fbf7ec", knappar="#4a3a28", sko="#4a3424"), "presshatt", LANG), "hand", "bjud")


def servetten(c: Duk, m, vy: str) -> None:
    """En stor vit servett, knuten om halsen."""
    t = m.topp
    x = m.hals[0]
    c.form([(x - 9, t + 1), (x + 4, t - 2), (x + 12, t + 6), (x + 17, t + 24), (x + 9, t + 40), (x + 1, t + 26), (x - 6, t + 12)], "#fdfaf0", 1.4, skugga=.14)
    c.form([(x - 9, t + 1), (x - 19, t - 5), (x - 17, t + 5)], "#fdfaf0", 1.2, skugga=.1)
    c.form([(x - 9, t + 1), (x - 17, t + 9), (x - 9, t + 13)], "#fdfaf0", 1.2, skugga=.1)
    c.strek([(x + 6, t + 8), (x + 8, t + 26)], .8, opacity=.4)


# --- händer om något ------------------------------------------------------


def nave(hud: str = "hud"):
    """En knuten hand om något vågrätt, sedd utifrån: fingrarna går över det och knogarna är mot oss."""
    def rita(c: Duk) -> None:
        c.form([(-6.2, -3), (-5.6, -6.6), (-2, -7.6), (3, -7.4), (6.2, -5.6), (6.4, 0), (5, 4.6), (0, 6), (-4.8, 4.8)], hud, 1.4, skugga=.16)
        for x in (-2.8, .4, 3.4):
            c.strek([(x, -6.6), (x + .3, -3.4), (x + .1, -.6)], .9, opacity=.75)
        c.form([(-6.4, 1.4), (-3.4, -.4), (.6, 1), (.4, 3.8), (-4, 4.6)], hud, 1.1, skugga=.1)
    return rita


def fingrar(hud: str = "hud"):
    """Fyra fingrar som kommer över kanten bakifrån."""
    from people.dockstil import morkare

    def rita(c: Duk) -> None:
        for i in range(4):
            x = -5.4 + i * 3.6
            c.form([(x - 1.9, -5), (x, -6.4), (x + 1.9, -5), (x + 1.8, -.4), (x, .8), (x - 1.8, -.4)], morkare(hud, .16), 1.1, skugga=.1)
    return rita


def pekhand(hud="hud"):
    """En knuten hand med pekfingret rakt fram."""
    def rita(c: Duk) -> None:
        c.form([(1, -3.6), (9, -4.2), (15.4, -3.6), (16.8, -1.9), (15.2, -.3), (8, .2), (1, .6)], hud, 1.2, skugga=.12)
        c.form([(-5.4, -4.6), (-1, -6), (4.4, -4.6), (5.6, -.6), (4.6, 4.2), (0, 5.6), (-4.8, 4.2), (-6.2, 0)], hud, 1.3, skugga=.14)
        for y in (-.8, 1.9):
            c.strek([(1.6, y), (5.2, y + .2)], .8, opacity=.7)
        c.strek([(-3, -3), (1.4, -2.6), (2.2, .2)], .9, opacity=.8)
    return rita


# --- på knä -----------------------------------------------------------------


class _Vriden:
    """En duk där allt ritas vridet v grader runt (x, y)."""

    def __init__(self, c, x, y, v):
        self.c, self.x, self.y, self.cos, self.sin = c, x, y, math.cos(math.radians(v)), math.sin(math.radians(v))

    def _dit(self, pts):
        return [(self.x + (p[0] - self.x) * self.cos - (p[1] - self.y) * self.sin, self.y + (p[0] - self.x) * self.sin + (p[1] - self.y) * self.cos, *p[2:]) for p in pts]

    def form(self, pts, *arg, **kw):
        return self.c.form(self._dit(pts), *arg, **kw)

    def strek(self, pts, *arg, **kw):
        self.c.strek(self._dit(pts), *arg, **kw)


def knavad_algot(c: Duk) -> None:
    """Algots underben när han kryper: vristen är sträckt, tån pekar bakåt och träskons sula uppåt."""
    from people.kroppsdelar import ALGOT as m
    from people.kroppsdelar import _sko, lapp
    d = Drakt("#f0e6cc", byxor="#41618c", skor="trasko")
    ln, t = m.ben[1], m.bentjock
    _sko(_Vriden(c, 0, ln - m.sko * .2, 66), m, d, "sida", "hud")
    c.lank([(-t * .5, 0), (-t * .5, ln * .3), (-t * .56, ln * .6), (-t * .5, ln * .86)], [(t * .5, 0), (t * .52, ln * .3), (t * .46, ln * .6), (t * .5, ln * .86)], "#41618c", 1.4, rak=True)
    c.strek([(-t * .54, ln * .86), (0, ln * .9), (t * .52, ln * .86)], 1.1, spets=False)
    c.strek([(-t * .4, ln * .5), (t * .1, ln * .55), (t * .4, ln * .5)], .75, opacity=.65)
    lapp(c, t * .1, 3.4, t * .66, 7, "#b98a4a", .1)


def knavad_holger(c: Duk) -> None:
    """Holgers underben när han kryper: stöveln ligger längs marken med tån bakåt."""
    from people.dockstil import ljusare
    from people.kroppsdelar import HOLGER as m
    ln, t, s, sko = m.ben[1], m.bentjock, m.sko, "#33291f"
    y = ln * .2
    c.lank([(-t * .5, 0), (-t * .52, ln * .3)], [(t * .5, 0), (t * .5, ln * .3)], "#6d6252", 1.4)
    q = c.form([(-t * .62, y, 1), (0, y + 1.6), (t * .62, y, 1), (t * .5, ln * .5), (t * .52, ln * .8), (t * .5, ln + s * .1), (t * .3, ln + s * .42), (-t * .1, ln + s * .52), (-t * .42, ln + s * .4),
                (-t * .5, ln + s * .1), (-t * .84, ln - s * .02, 1), (-t * .86, ln - s * .3, 1), (-t * .5, ln - s * .34), (-t * .5, ln * .5)], sko, 1.4, skugga=.25)
    with c.klipp(q):
        c.strek([(-t * .5, ln * .62), (0, ln * .68), (t * .5, ln * .6)], .8, ljusare(sko, .3), .8)
        c.strek([(-t * .2, ln * .3), (-t * .16, ln * .55)], 1.4, ljusare(sko, .4), .6)
        c.strek([(-t * .64, ln - s * .3), (-t * .3, ln), (-t * .3, ln + s * .4)], .8, ljusare(sko, .25), .8)


def prosten_matt(c: Duk) -> None:
    """Prostens kropp efter tjugo pannkakor, från sidan: magen är det största på honom, och servetten ligger över den."""
    rock = "#3a383f"
    q = c.form([(-5, -105), (7, -104), (20, -97), (33, -84), (38, -70), (34, -56), (22, -47), (4, -43), (-10, -45), (-15.5, -56), (-15, -76), (-13, -94)], rock, 1.4, skugga=.22)
    with c.klipp(q):
        c.strek([(-14, -60), (-4, -57), (4, -50)], .8, opacity=.6)
        c.strek([(35, -56), (22, -58), (12, -54)], .8, opacity=.6)
        c.strek([(-8, -96), (2, -88)], .8, opacity=.5)
    c.form([(-6, -106), (9, -105), (12, -100), (-4, -100)], "#fdfaf0", 1.2, skugga=.1)
    # Servetten: från hakan ut över magen
    n = c.form([(2, -104), (12, -104), (25, -96), (37, -81), (39.5, -69), (30, -66), (21, -73), (10, -84), (3, -94)], "#fdfaf0", 1.4, skugga=.12)
    with c.klipp(n):
        c.strek([(9, -99), (20, -86), (28, -72)], .8, opacity=.4)
        c.strek([(15, -100), (28, -88), (35, -74)], .8, opacity=.35)
    c.form([(2, -103), (-8, -109), (-9, -99)], "#fdfaf0", 1.2, skugga=.1)


# --- sakerna --------------------------------------------------------------


def kuvert(c: Duk) -> None:
    """Holgers brev: ett vitt kuvert med ett blått frimärke i hörnet."""
    c.form([(-11, -7, 1), (11, -7, 1), (11, 7, 1), (-11, 7, 1)], "#fbf6e6", 1.3, skugga=.08)
    c.strek([(-10, -6), (0, 1.5), (10, -6)], .9)
    c.form([(5.4, -5.4, 1), (9.4, -5.4, 1), (9.4, -.6, 1), (5.4, -.6, 1)], "#5d7ea6", .7, skugga=0)


def brev(c: Duk) -> None:
    """Ett uppvikt brev, med rader ingen kan läsa."""
    c.form([(-11, -17, 1), (10, -18, 1), (12, 10, 1), (-9, 11, 1)], "#fbf6e6", 1.3, skugga=.1)
    c.strek([(-10, -4), (11, -4.6)], .7, opacity=.5)
    for y, a, b in ((-13, -7, 1), (-9, -7, 7), (0, -6, 8), (4, -6, 3)):
        c.strek([(a, y), ((a + b) / 2, y - .8), (b, y)], .9, "#3f4f70", .8)


def kikare(c: Duk) -> None:
    """En tub i tre delar, av mässing."""
    c.form([(-5, -30, 1), (5, -30, 1), (4.4, -8, 1), (-4.4, -8, 1)], "#c9a24a", 1.3)
    c.form([(-4, -8, 1), (4, -8, 1), (3.4, 8, 1), (-3.4, 8, 1)], "#a87b3a", 1.3)
    c.form([(-3, 8, 1), (3, 8, 1), (3, 18, 1), (-3, 18, 1)], "#7a4a2a", 1.2)
    c.strek([(-5, -27), (5, -27)], 1.2, "#7a5a28", spets=False)


def mattband(c: Duk) -> None:
    """Måttbandet i sin runda läderdosa."""
    from people.dockstil import oval
    c.form(oval(0, 0, 9, 9), "#8a5a34", 1.4)
    c.form(oval(0, 0, 3, 3), "#d9b45a", 1.0, skugga=0)


def gaffel(c: Duk) -> None:
    """En matgaffel med en pannkaka på."""
    from people.dockstil import oval
    c.band([(0, 12), (0, -10)], 1.8, "#c9ccd0", .8)
    c.form(oval(1, -17, 11, 6.5, -.2), "#e0a94e", 1.3)
    c.strek([(-6, -18), (1, -20), (8, -17)], .9, "#a8702c")


def termos(c: Duk) -> None:
    """Algots rutiga termos."""
    c.form([(-7, -14), (-4.4, -20), (4.4, -20), (7, -14), (7, 14, 1), (-7, 14, 1)], "#b8402f", 1.5, monster=rutigt("#f1e2bd", 8, 1.6))
    c.form([(-5, -19, 1), (-4.6, -27, 1), (4.6, -27, 1), (5, -19, 1)], "plat", 1.2, skugga=.1)


def kamera(c: Duk) -> None:
    """Tidningens kamera: en bälg, en lins och en blixt stor som ett fat."""
    from people.dockstil import oval
    c.band([(-7, -4), (-9, -26)], 2.4, "#8d9096", .9)
    c.form(oval(-9, -33, 11, 10), "#d3d6d8", 1.4)
    c.form(oval(-9, -33, 4, 4), "#fbf6e6", 1.0, skugga=0)
    c.form([(-11, -9, 1), (9, -9, 1), (9, 9, 1), (-11, 9, 1)], "#3b3733", 1.4)
    c.form([(9, -6, 1), (17, -8, 1), (17, 8, 1), (9, 6, 1)], "#5a4a3c", 1.2)
    c.form(oval(18.5, 0, 2.6, 6.4), "#9fb4bd", 1.1, skugga=0)


def syltburk(c: Duk) -> None:
    c.form([(-7, -8, 1), (7, -8, 1), (8, 8), (-8, 8)], "#a8283c", 1.4)
    c.form([(-8, -13, 1), (8, -13, 1), (8, -8, 1), (-8, -8, 1)], "#efe6d2", 1.2, skugga=0)
    c.form([(-5, -4, 1), (5, -4, 1), (5, 3, 1), (-5, 3, 1)], "#fbf6e6", .8, skugga=0)
    c.strek([(-3.4, -.6), (3.4, -.8)], .8, "#3f4f70")


def panna(c: Duk) -> None:
    """Den blå kaffepannan i mindre format, med handtaget i handen."""
    c.band([(4, -8), (12, -11), (13, 6), (5, 8)], 2.6, "#4f6f98", 1.0)
    c.form([(-15, -12, 1), (5, -12, 1), (8, 12), (-18, 12)], "#5d7ea6", 1.5)
    c.form([(-16, 2), (-24, -9), (-20, -11), (-13, -4)], "#5d7ea6", 1.3)
    c.form([(-14, -12, 1), (4, -12, 1), (1, -18), (-11, -18)], "#4f6f98", 1.3, skugga=.1)
    c.strek([(-13, -7), (4, -7)], 1.6, "#f1ebdc", spets=False)


def hatten(c: Duk) -> None:
    """Prostens hatt, i handen."""
    from people.dockstil import oval
    c.form([(-12, -2, 1), (-11, -15), (0, -18), (11, -15), (12, -2, 1)], "#3d3b41", 1.5)
    c.strek([(-12, -5), (12, -5)], 3, "#26242a", spets=False)
    c.form(oval(0, 0, 25, 5), "#45434a", 1.5)


def holgers_hatt(c: Duk) -> None:
    """Holgers bruna hatt, i handen."""
    from people.dockstil import oval
    c.form([(-12, -2, 1), (-11.4, -13), (-5, -17), (0, -14.6), (5, -17), (11.4, -13), (12, -2, 1)], "#5e5145", 1.5)
    c.strek([(-12, -5), (12, -5)], 3, "#3f352c", spets=False)
    c.form(oval(0, 0, 25, 5), "#6a5c4e", 1.5)


def stensack(c: Duk) -> None:
    from people.dockstil import oval
    c.form([(-12, -8), (-6, -12), (6, -13), (13, -7), (12, 4), (4, 9), (-8, 8), (-14, 1)], "#a8a196", 1.5)
    c.strek([(-4, -8), (3, -5), (2, 2)], .8, opacity=.6)


def sixten_skrik(c: Duk) -> None:
    """Sixtens huvud i det ögonblick som alla sedan talar om: öronen bakåt, ögat runt och munnen öppen."""
    from people.dockstil import oval
    G = "katt_gra"
    c.form([(16, -48), (6, -58, 1), (20, -57)], G, 1.4)
    c.form([(25, -56), (19, -67, 1), (33, -56)], G, 1.4)
    c.form([(14, -42), (18, -52), (28, -57), (37, -52), (40, -44), (33, -35), (22, -35)], G, 1.6)
    c.form([(31, -43), (39, -46), (43, -43), (40, -31), (33, -30), (30, -36)], "katt_vit", 1.1, skugga=0)
    c.form([(33, -41), (41, -43), (39.4, -33), (34, -33)], "#7a2a30", 1.1, skugga=0)
    c.form([(34, -35.6), (38.6, -36), (38, -33.4), (34.4, -33.4)], "#d98a90", .7, skugga=0)
    c.form([(39.5, -47), (43, -46.4), (41.2, -44)], "hud_rod", 0.9, skugga=0)
    c.form(oval(31.5, -48.4, 4.4, 4.8), "#fbf3d2", 1.2, skugga=0)
    c.dot(33, -48.2, 1.2)
    c.strek([(26, -56), (30, -58), (35, -56)], 1.3)
    for a in ([(40, -41), (51, -46)], [(41, -39), (52, -39)], [(40, -37), (50, -33)]):
        c.strek(a, 0.7, opacity=0.8)
    c.form([(13, -38), (22, -34), (31, -34), (31, -30), (21, -28), (12, -32)], "mossgront", 1.3)
    c.form([(12, -34), (6, -30), (-2, -33), (4, -38)], "mossgront", 1.2)


def yvig_svans(c: Duk) -> None:
    """Svansen som en flaskborste."""
    taggar = []
    v = [(-24, -31), (-33, -34), (-42, -40), (-52, -48), (-60, -58), (-66, -69)]
    h = [(-62, -72), (-53, -64), (-44, -56), (-36, -50), (-28, -42), (-22, -36)]
    for i, (x, y) in enumerate(v):
        taggar.append((x, y))
        if i < len(v) - 1:
            taggar.append(((x + v[i + 1][0]) / 2 - 5, (y + v[i + 1][1]) / 2 + 7, 1))
    for i, (x, y) in enumerate(h):
        taggar.append((x, y))
        if i < len(h) - 1:
            taggar.append(((x + h[i + 1][0]) / 2 + 5, (y + h[i + 1][1]) / 2 - 7, 1))
    c.form(taggar, "katt_gra", 1.4)
    for x, y in ((-33, -41), (-43, -48), (-53, -57)):
        c.strek([(x - 5, y + 6), (x + 5, y - 5)], 2.6, "katt_rand", spets=False)


def sixten_bandage(c: Duk) -> None:
    """Svansen med förband."""
    c.band([(-24, -33), (-35, -36), (-41, -48), (-38, -60), (-42, -67)], 5.2, "katt_gra", 1.3, rund=True)
    c.band([(-41.5, -47), (-39, -54), (-38, -60)], 9.5, "#fbf6e6", 1.2)
    c.strek([(-46, -50), (-35, -52)], .8, opacity=.6)
    c.strek([(-45, -55), (-33, -57)], .8, opacity=.6)
    c.strek([(-45, -60), (-52, -64)], 1.6, "#fbf6e6")
    c.strek([(-45, -60), (-50, -67)], 1.2)


def pannkakstarta(c: Duk) -> None:
    """Födelsedagspannkakorna på sitt fat, med ett ljus."""
    from people.dockstil import oval
    c.form(oval(0, 2, 25, 5), "#e9eef0", 1.4)
    for i in range(5):
        c.form(oval((i % 2) * 1.6 - .8, -2 - i * 4, 20, 4.4), "#e0a94e" if i % 2 else "#d8984a", 1.2)
    c.band([(0, -20), (0, -33)], 3.2, "#fbf6e6", 1.0)
    c.form([(-2.6, -34), (0, -42), (2.6, -34), (0, -32)], "#f0a83c", 1.0, skugga=0)


def konstigt_verktyg(c: Duk) -> None:
    """Det sjätte verktyget. Ingen vet vad det är till, men det är välgjort."""
    from people.dockstil import oval
    c.skaft((0, 60), (0, -40), 4.4)
    c.form([(-24, -40, 1), (24, -40, 1), (24, -34, 1), (-24, -34, 1)], "#8d9096", 1.4)
    for x in (-20, -10, 0):
        c.band([(x, -40), (x, -62)], 2.6, "#8d9096", .9)
    c.form([(10, -40), (14, -66), (30, -70), (34, -52), (26, -40)], "#5c5f66", 1.4)
    for i in range(5):
        c.band([(4 + (i - 2) * 1.2, 60), (4 + (i - 2) * 6, 76), (4 + (i - 2) * 2, 90)], 1.4, "#8d9096", .7)
    c.form(oval(-14, 8, 11, 11), "#c9a24a", 1.4)
    c.form(oval(-14, 8, 4, 4), "#efe6d2", 1.0, skugga=0)
    c.band([(-14, 8), (-28, 2), (-30, -8)], 2.8, "#8d9096", .9)
