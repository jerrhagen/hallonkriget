"""
Det som skiljer lägrens arméer åt: hjälmar, vapen, sköldar och bördor som bara soldaterna har.

Torpet slåss med det som blev över. Inga två har likadan hjälm, räfsan är lagad med gafflar ur kökslådan, skölden är
en dörr och slangbellan har blivit en uppfinning. Storgården är ett uppbåd: folk från granngårdarna i sina egna
kläder, men med samma mössa, samma armbindel och samma räfsa.

Som i hattar.py är hattarnas origo huvudets mitt med radien 17, och som i attribut.py är verktygens origo greppet.
"""
from __future__ import annotations

import math

from people.hattar import hakband, ner
from people.halvkropp import Bal
from people.vinklar import SNETT, bild
from people.dockstil import Duk, flera, lapp, ljusare, lurv, morkare, oval, prickigt, randigt, rutigt, spegla, tvarrandigt

JARN, JARN_MORK = "#8d9096", "#5c5f66"
SILVER = "#b9bdc0"
TRA = "#b08a5c"
SNORE = "#cdb27a"
EMALJ = "#5d7ea6"
BINDEL = "#f4efe2"          # uppbådets armbindel, vit med en blå rand
MASSING = "#d2a546"


def _ner(vy):
    return ner(vy, 4)


def _snodd(c, vy, farg=SNORE):
    if vy == "sida":
        c.strek([(-4, -7), (-1, 7), (5, 17)], 1.1, farg)
    elif vy == "fram":
        for s in (-1, 1):
            c.strek([(s * 13, -6), (s * 11.4, 8), (0, 18)], 1.1, farg)
    hakband(c, vy, farg, ner=18)


# --- Torpets hjälmar ----------------------------------------------------------

def sockerlock(c: Duk, vy: str):
    """Krattkompaniet: locket till sockerskålen, med knoppen kvar."""
    y = _ner(vy)
    _snodd(c, vy, "#a83f34")
    c.form([(-4.6, -26), (-5.8, -32), (0, -36.4), (5.8, -32), (4.6, -26)], "#6f8fb4", 1.3, skugga=0.24)
    c.form([(-19, -7 + y * .5), (-17, -15), (-9, -23.6), (0, -26.4), (9, -24), (17, -16), (19, -9 + y * .5), (0, -9 + y)], "#f4efe2", 1.5, skugga=0.28)
    for x, yy in ((-10, -15), (0.5, -18.4), (11, -16)):
        for a in range(5):
            v = math.tau * a / 5
            c.form(oval(x + 2.5 * math.cos(v), yy + 2.3 * math.sin(v), 1.5, 1.4), "#6f8fb4", 0.4, skugga=0)
        c.dot(x, yy, 1.1, "#d8a53e")
    c.form([(-21.6, -8 + y * .5), (0, -12 + y * .9), (21.6, -10 + y * .5), (21, -5.4 + y * .6), (0, -7.6 + y), (-21, -3.6 + y * .6)], "#f4efe2", 1.3, skugga=0.12)
    c.strek([(-20, -5.6 + y * .5), (0, -9.4 + y * .9), (20.4, -7.4 + y * .5)], 1.7, "#6f8fb4", spets=False)


def tesil(c: Duk, vy: str):
    """Krattkompaniet: tesilen, med skaftet bakåt."""
    y = _ner(vy)

    def nat(k, p):
        rutigt("#5c5f66", 3.6, 0.7, 0.75)(k, p)
    if vy == "sida":
        c.band([(-14, -13), (-24, -17), (-37, -17)], 2.8, JARN, 1.0)
        c.ink(oval(-39.6, -17, 3, 2.6), closed=True, width=1.4)
    elif vy == "fram":
        c.band([(14, -14), (22, -20), (30, -27)], 2.8, JARN, 1.0)
    elif vy == "f45":
        c.band([(-11, -16), (-20, -21.4), (-29, -24)], 2.8, JARN, 1.0)
        c.ink(oval(-31.2, -24.6, 2.4, 2.4), closed=True, width=1.3)
    c.form([(-17, -6 + y * .5, 1), (-16, -16), (-9, -25), (0, -28), (9, -25.4), (16, -17), (17, -8 + y * .5, 1), (0, -9 + y)], "#cfd3d4", 1.4, monster=nat, skugga=0.24)
    c.form([(-19, -8 + y * .5), (0, -12 + y * .9), (19, -10 + y * .5), (19, -5.6 + y * .6), (0, -8 + y), (-19, -3.8 + y * .6)], SILVER, 1.3, skugga=0.12)
    if vy == "bak":
        c.band([(-1, -13), (-3, -4), (-3, 7)], 2.8, JARN, 1.0)
    elif vy == "b45":
        c.band([(-10, -13), (-18, -9.6), (-27, -4)], 2.8, JARN, 1.0)
        c.ink(oval(-29, -2.8, 2.6, 2.2), closed=True, width=1.4)


def klypor(c: Duk, vy: str):
    """Gummibandet: håret uppsatt med klädnypor. Det är också reservdelarna."""
    y = ner(vy, 8)
    har = "#b8743e"
    c.form(lurv([(-15.6, -4 + y), (-18, -14), (-10, -22), (2, -23.6), (12, -20), (17, -12), (15, -6 + y), (6, -12 + y), (-6, -9 + y)], 2.4, c.rng), har, 1.35, skugga=0.2)
    for x, yy, v in ((-15, -14, -62), (-7, -22, -24), (4, -24, 12), (13, -18, 48)) if vy not in ("bak", "b45") else ((-13, -18, -48), (-4, -24, -12), (7, -22, 24), (15, -14, 62)):
        with c.group(f"translate({x},{yy}) rotate({v})"):
            _klypa(c, 0, 0)


def _klypa(c, x, y, s=1.0):
    """En klädnypa, med öppningen nedåt."""
    for k in (-1, 1):
        c.form([(x + k * 0.5 * s, y + 6 * s, 1), (x + k * 3.2 * s, y + 6.6 * s, 1), (x + k * 3 * s, y - 3 * s), (x + k * 4.4 * s, y - 9.6 * s, 1), (x + k * 1.6 * s, y - 9.6 * s, 1), (x + k * 0.5 * s, y - 2 * s)],
               "#e2c08a", 1.0, skugga=0.12)
    c.strek([(x - 3.6 * s, y - 1.4 * s), (x + 3.6 * s, y - 1.8 * s)], 1.7, JARN_MORK, spets=False)


def snoddhatt(c: Duk, vy: str):
    """Gummibandet: ekollonhatten, med en gummisnodd om för säkerhets skull och svetsglasögon av flaskbottnar."""
    from people.pysslinghattar import ekollon
    ekollon(c, vy)
    y = _ner(vy)
    c.strek([(-17.6, -10.4 + y * .6), (0, -13 + y * .8), (17.6, -11.4 + y * .6)], 2.6, "#8a3326", spets=False)
    if vy not in ("bak", "b45"):
        for x, k in {"sida": ((4, 1), (13, 1)), "fram": ((-6.6, 1), (6.6, 1)), "f45": ((14.6, 0.72), (5.8, 1))}[vy]:
            c.form(oval(x, -12.6, 5.0 * k, 4.6), "#6f8a5a", 1.3, skugga=0)
            c.form(oval(x, -12.6, 3.1 * k, 2.8), "#bcd3a4", 0.7, skugga=0)
            c.dot(x + 1, -13.8, 0.9, "#ffffff")


# --- Storgårdens mössor -------------------------------------------------------

def batmossa(farg="#66788a"):
    """Uppbådets mössa: likadan på alla, och ingen har fått sin egen storlek."""
    def rita(c: Duk, vy: str):
        if vy == "sida":
            c.form([(-17.4, -3.4, 1), (-20, -12), (-15, -21, 1), (0, -25), (14, -25.4, 1), (20.6, -15), (18.6, -8.4, 1), (0, -8)], farg, 1.5, skugga=0.28)
            c.form([(-18.4, -2.4, 1), (-19.6, -10), (-6, -14.6), (8, -18.6), (18.6, -19.4, 1), (20.4, -14), (18.8, -7.4, 1), (0, -6.6)], ljusare(farg, 0.14), 1.3, skugga=0.16)
            c.dot(13.6, -13.4, 2.8, "#3f66a0")
            c.dot(13.6, -13.4, 1.4, "#e6bf45")
        elif vy == "f45":
            c.form([(-16.8, -4, 1), (-17.8, -12), (-12, -22, 1), (0, -26.2), (12.2, -26.2, 1), (16.6, -16), (16.6, -7, 1), (2, -8)], farg, 1.5, skugga=0.28)
            c.form([(12.4, -20.4, 1), (17.4, -13.6), (17.4, -6, 1), (11.8, -5.8, 1)], ljusare(farg, 0.06), 1.2, skugga=0.2)
            c.form([(-17.8, -2.8, 1), (-18.8, -10.6), (-7, -14.4), (4, -18), (12.4, -20.4, 1), (12.8, -13), (11.8, -5.8, 1), (-2, -5.8)], ljusare(farg, 0.14), 1.3, skugga=0.16)
            c.form(oval(12.2, -13.6, 2.1, 2.8), "#3f66a0", 0.5, skugga=0)
            c.form(oval(12.2, -13.6, 1.0, 1.4), "#e6bf45", 0, skugga=0)
        elif vy == "b45":
            c.form([(-16.6, -4.6, 1), (-16.4, -14), (-11.6, -25.6, 1), (0, -26), (12.2, -23, 1), (17.6, -12), (17, -5, 1), (0, -5)], farg, 1.5, skugga=0.28)
            c.form([(-11.8, -18.6, 1), (-17.2, -11), (-17.6, -2.8, 1), (-11.6, -0.8, 1)], ljusare(farg, 0.06), 1.2, skugga=0.2)
            c.form([(-11.8, -18.6, 1), (-2, -15.6), (8, -16.6), (17, -18.4, 1), (18.6, -11), (17.4, -3.6, 1), (3, -1.4), (-11.6, -0.8, 1), (-11.4, -9)], ljusare(farg, 0.14), 1.3, skugga=0.16)
        else:
            y = 5 if vy == "bak" else 0
            c.form([(-15.4, -6 + y * .5, 1), (-13, -19), (-3, -27.6, 1), (3, -27.6, 1), (13, -19), (15.4, -7 + y * .5, 1), (0, -9 + y)], farg, 1.5, skugga=0.26)
            for s in (-1, 1):
                c.form([(s * 17, -3.6 + y * .4, 1), (s * 16.4, -12), (s * 1.0, -21, 1), (0, -8 + y, 1)], ljusare(farg, 0.14), 1.25, skugga=0.14)
            c.strek([(0, -27), (0, -20)], 0.9, opacity=0.6)
            if vy == "fram":
                c.dot(0, -15.6, 2.8, "#3f66a0")
                c.dot(0, -15.6, 1.4, "#e6bf45")
    return rita


def brandhjalm(farg=MASSING, mossa="#48688f"):
    """Högaffelgardet: kommunens brandhjälmar, på lån. Den stickade mössan sitter under, annars skramlar den."""
    def rita(c: Duk, vy: str):
        y = ner(vy, 5)
        # Mössans uppvik sticker fram under hjälmen
        c.form([(-17.6, -7 + y * .4), (0, -10 + y), (17.6, -8.6 + y * .4), (17.4, -2.6 + y * .5), (0, -4.6 + y), (-17.6, -0.6 + y * .5)], ljusare(mossa, 0.1), 1.2, monster=randigt("blck", 3, 0.6, 0.4), skugga=0.12)
        if vy == "sida":
            c.form([(-17, -9, 1), (-17.6, -19), (-10, -27.6), (1, -29.6), (11, -27), (17.6, -18), (17.4, -10, 1), (0, -11)], farg, 1.5, skugga=0.34)
            # Kammen, från pannan till nacken
            c.form([(-21, -12), (-22, -22), (-13, -33.4), (1, -37), (13, -33.4), (17.4, -25), (10, -28), (0, -30.4), (-10, -28), (-17, -19)], ljusare(farg, 0.12), 1.3, skugga=0.2)
            c.form([(9, -10), (17, -13.4), (27, -10.4), (30.6, -5.6, 1), (19, -7), (9, -7.4)], ljusare(farg, 0.16), 1.3, skugga=0.12)
            c.form([(-14, -9), (-20, -10.4), (-28, -4), (-29, 3, 1), (-20, -1), (-13, -4)], ljusare(farg, 0.08), 1.3, skugga=0.22)
            c.form([(8, -13, 1), (15.6, -13.6, 1), (15.4, -22), (11.4, -25.4, 1), (7.4, -21.4)], "#e9e2cf", 1.0, skugga=0.1)
            c.strek([(-9, -23), (-3, -26.4)], 2.0, "#fff6d6", 0.9)
            c.strek([(-3, -3), (1, 8), (7, 19)], 1.5, "#4a3424")
        elif vy in ("f45", "b45"):
            # Kammen går från pannan till nacken och syns lite på snedden, brättet är längst i nacken
            hakband(c, vy, "#4a3424", 1.5, -3)
            framme = vy == "f45"
            if framme:
                c.form([(-10, -10), (-17, -11.4), (-25, -6), (-25.6, 0), (-17, -2.4), (-10, -5)], morkare(farg, 0.06), 1.3, skugga=0.22)
            else:
                c.form([(8, -12), (16, -14.6), (24.6, -11.8), (25.4, -8), (16, -7), (8, -8)], morkare(farg, 0.06), 1.3, skugga=0.12)
            c.form([(-17, -9 + y * .5, 1), (-17, -19), (-9.6, -27.8), (0, -30), (10, -27.6), (17, -18.6), (17.2, -10 + y * .4, 1), (0, -11 + y)], farg, 1.5, skugga=0.34)
            k = 1 if framme else -1
            c.form([(k * 14.6, -13), (k * 16.6, -22), (k * 10.6, -32.6), (0, -37.4), (k * -10.6, -34), (k * -15.6, -24), (k * -11.4, -27.4), (k * -3, -30), (k * 5, -28), (k * 10, -21.6), (k * 10.4, -13)], ljusare(farg, 0.13), 1.3, skugga=0.2)
            if framme:
                c.form([(-16, -9.6), (-4, -11.6), (8, -13), (18.6, -12), (24.4, -7), (24, -3.4, 1), (13, -5.4), (2, -7), (-10, -6), (-17.6, -5)], ljusare(farg, 0.16), 1.3, skugga=0.14)
                c.form([(7, -13.4, 1), (15, -13.2, 1), (16.4, -20.4), (12.6, -26, 1), (7.6, -21.4)], "#e9e2cf", 1.0, skugga=0.1)
                c.form([(12, -23), (13.8, -19.6), (13, -16.6), (10.4, -16.6), (10, -19.4)], "#b8402f", 0.5, skugga=0)
            else:
                c.form([(17.4, -9), (4, -9), (-8, -10.6), (-19, -8.4), (-26, 0), (-24.6, 4.4, 1), (-13, 0.6), (0, -2.6), (12, -4), (18.6, -5.4)], ljusare(farg, 0.12), 1.3, skugga=0.2)
            c.strek([(-11, -21), (-7, -25)], 2.0, "#fff6d6", 0.9)
        else:
            c.form([(-17, -9 + y * .5, 1), (-16.4, -19), (-9, -28), (0, -30.4), (9, -28), (16.4, -19), (17, -10 + y * .5, 1), (0, -12 + y)], farg, 1.5, skugga=0.34)
            c.form([(-3.4, -14 + y, 1), (-3.8, -28), (0, -37.6), (3.8, -28), (3.4, -14 + y, 1)], ljusare(farg, 0.14), 1.2, skugga=0.2)
            c.form([(-22, -5 + y * .8), (-15, -11.6 + y * .5), (0, -14.4 + y), (15, -12 + y * .5), (22, -6 + y * .8), (12, -6.4 + y), (0, -8.4 + y), (-12, -5.4 + y)], ljusare(farg, 0.16), 1.3, skugga=0.14)
            if vy == "fram":
                c.form([(-5.4, -14, 1), (5.4, -14.4, 1), (6, -22), (0, -27.4, 1), (-6, -22)], "#e9e2cf", 1.1, skugga=0.1)
                c.form([(0, -24), (2.4, -20.4), (1.6, -17), (-1.6, -17), (-2.4, -20)], "#b8402f", 0.6, skugga=0)       # en låga
                for s in (-1, 1):
                    c.strek([(s * 14.4, -3), (s * 12, 9), (0, 19)], 1.5, "#4a3424")
            c.strek([(-11, -20), (-7, -25)], 2.0, "#fff6d6", 0.9)
    return rita


# --- vapnen -------------------------------------------------------------------

def _gaffel(c, x, y, s=1.0, lut=0.0):
    """En matgaffel, med spetsarna uppåt och skaftet bakom tvärslån."""
    with c.group(f"translate({x},{y}) rotate({lut}) scale({s})"):
        for k in (-4.2, -1.4, 1.4, 4.2):
            c.band([(k * 0.9, -6), (k, -10), (k, -20)], 1.25, "#c3c8ca", 0.75)
        c.form([(-5.6, -8.6), (5.6, -8.6), (4.4, -3), (1.5, 0), (1.4, 5, 1), (-1.4, 5, 1), (-1.5, 0), (-4.4, -3)], "#c3c8ca", 1.0, skugga=0.16)


def kratta(c: Duk):
    """Krattkompaniets kratta: en krokig gren, en bit av en linjal och tre matgafflar ur kökslådan, bundna med snöre."""
    c.band([(1, 42), (-2.4, 22), (1.8, 0), (-1.4, -22), (0, -50)], 3.6, "#9a7448", 1.05)
    c.form([(-1, -20), (-7, -25), (-9.6, -22.4), (-6, -18.4)], "mossgront", 0.9, skugga=0.1)
    for x, y, v in ((-13, -52, -9), (0, -54, 2), (13, -52, 8)):
        _gaffel(c, x, y, 1.0, v)
    c.form([(-20, -52.6, 1), (20.4, -54, 1), (20.6, -47, 1), (-20, -45.6, 1)], "#e2c25a", 1.4, skugga=0.2)
    for i in range(8):
        c.strek([(-17 + i * 5, -52.2 - i * .16), (-17 + i * 5, -49.6 - i * .16)], 0.7, spets=False)
    for x in (-13, 0, 13):
        for d in (-1.2, 1.4):
            c.strek([(x + d - 1.6, -54), (x + d + 1.6, -45.4)], 1.3, "#efe3c0", spets=False)


def armborst(spand: bool):
    """Gummibandets uppfinning: en klyka på en stekspade, med en klädnypa till avtryckare. Hålls som ett gevär."""
    def rita(c: Duk):
        c.form([(-2.6, 6, 1), (-6.6, 14), (-6.2, 26, 1), (6.2, 26, 1), (6.6, 14), (2.6, 6, 1)], "#c79c66", 1.4, skugga=0.2)
        c.skaft((0, 10), (0, -34), 4.8, "#c79c66")
        if spand:
            for s in (-1, 1):
                c.strek([(s * 15, -51), (s * 2, -15)], 2.0, "#a8382c", spets=False)
        # Klykan är en gren ur syrenen, och barken är kvar
        for s in (-1, 1):
            c.band([(s * 0.4, -28), (s * 4, -36), (s * 12, -42), (s * 15.4, -53)], 4.4, "#8f7a5c", 1.15, rund=True)
        if spand:
            c.form(oval(0, -15.6, 4.4, 4.2), "kart", 1.1, skugga=0.12)
        else:
            c.strek([(-15, -51), (-9, -39), (0, -35.6), (9, -39), (15, -51)], 2.0, "#a8382c", spets=False)
        for y in (-27, -30.4):
            c.strek([(-4.4, y), (4.4, y - 1)], 1.6, "#efe3c0", spets=False)
        with c.group("translate(0,-9.6)"):
            _klypa(c, 0, 0, 0.95)
    return rita


# --- dörrarna -----------------------------------------------------------------

def _gangjarn(c, x, y, s):
    c.form([(x, y - 1.8, 1), (x + s * 9, y - 1.2), (x + s * 9, y + 1.2), (x, y + 1.8, 1)], "#4a4541", 0.8, skugga=0)


def _lock(c, x, y, rx, ry):
    """Kastrullocket, fastskruvat mitt på dörren."""
    c.form(oval(x, y, rx, ry), SILVER, 1.5)
    c.ink(oval(x, y, rx * .7, ry * .72), closed=True, width=0.9, opacity=0.6)
    c.form(oval(x, y, rx * .28, ry * .26), "#3c352f", 1.0, skugga=0)
    c.strek([(x - rx * .5, y - ry * .5), (x - rx * .15, y - ry * .68)], 1.8, "#ffffff", 0.8)


def dorr(farg: str, hal: str, vy: str):
    """
    Dörrvaktens sköld: en dörr som ingen saknat än. hal är hjärtat från hemlighuset eller spegeln och porslinsknoppen
    från skafferiet. Greppet sitter lågt, så att den når från vristen till näsan. Från sidan ser man den på snedden.
    """
    def rita(c: Duk):
        if vy in SNETT:
            # Dörren rakt framifrån, tryckt på snedden: kanten på figurens högra sida är närmast oss och visar hur tjock den är
            k = -1 if vy == "f45" else 1
            with c.group(f"matrix(0.76,{0.12 * k},0,1,0,0)"):
                c.form([(k * 13, -28.4, 1), (k * 18, -27, 1), (k * 18, 17, 1), (k * 13, 18, 1)], morkare(farg, 0.3), 1.2, skugga=0)
                dorr(farg, hal, "fram")(c)
            return
        x0, x1 = (-6.6, 9) if vy == "sida" else (-14, 14)
        m, k = (x0 + x1) / 2, (x1 - x0) / 28
        if vy == "sida":
            c.form([(x1 - 0.6, -27.6, 1), (x1 + 3.6, -26, 1), (x1 + 3.4, 19, 1), (x1 - 0.6, 18, 1)], morkare(farg, 0.3), 1.2, skugga=0)
        c.form([(x0, -28.4, 1), (m, -29), (x1, -28, 1), (x1 + .3, -5), (x1, 18, 1), (m, 18.6), (x0 + .4, 18, 1), (x0 - .2, -5)], farg, 1.6, skugga=0.22)
        if hal == "hjarta":
            for t in (0.34, 0.67):
                c.strek([(x0 + (x1 - x0) * t, -28), (x0 + (x1 - x0) * t + .3, 17.6)], 0.95, opacity=0.75)
            for y in (-26, 10):
                c.form([(x0 + .6, y, 1), (x1 - .6, y + .3, 1), (x1 - .6, y + 5.4, 1), (x0 + .6, y + 5, 1)], ljusare(farg, 0.12), 1.0, skugga=0.12)
            hj = [(0, 4.6, 1), (-5, -1), (-4.4, -5), (-1.6, -5), (0, -2.4, 1), (1.6, -5), (4.4, -5), (5, -1)]
            c.form([(m + p[0] * max(k, .7), -15 + p[1], *p[2:]) for p in hj], "#3a2c22", 1.0, skugga=0)
        else:
            c.form([(x0 + 4 * k, -24, 1), (x1 - 4 * k, -23.8, 1), (x1 - 4 * k, -11, 1), (x0 + 4 * k, -11, 1)], ljusare(farg, 0.2), 1.0, skugga=0.12)
            c.form([(x0 + 4 * k, 10, 1), (x1 - 4 * k, 10, 1), (x1 - 4 * k, 14.6, 1), (x0 + 4 * k, 14.6, 1)], ljusare(farg, 0.2), 1.0, skugga=0.12)
            c.form(oval(x1 - 4.4 * k, -7, 2.6 * max(k, .75), 2.6), "#f7f1e2", 1.0, skugga=0.15)
        for y in (-20, 8) if hal != "hjarta" else (-17, 6):
            _gangjarn(c, x0, y, k)
        _lock(c, m, 0.4, 8.2 * max(k, 0.66), 8.4)
        # Flagnad färg nertill
        c.strek([(x0 + 3 * k, 16), (x0 + 7 * k, 14.6), (x0 + 10 * k, 16.4)], 1.5, ljusare(farg, 0.5), 0.8)
    return rita


DORRAR = {"dass": ("#6f9a86", "hjarta"), "skafferi": ("#d3a24c", "spegel")}


# --- bröstplåten --------------------------------------------------------------

def troskplat(c: Duk, m, vy: str):
    """Högaffelgardets bröstplåt på Storgården: sållet ur tröskverket, i två remmar."""
    y = m.topp + (m.fall - m.topp) * 0.47
    if vy == "bak":
        for s in (-1, 1):
            c.band([(s * m.axelbredd * .55, m.topp + 3), (-s * m.axelbredd * .5, y + 14)], 2.8, "#6b4a30", 0.8)
        return
    if vy == "b45":
        bal = Bal(m)
        for s in (-1, 1):
            c.band([bild(vy, 0, s * m.axelbredd * .55, m.topp + 2), bal.punkt(vy, 180, y - 8), bal.punkt(vy, 180 + s * 40, y + 13)], 2.8, "#6b4a30", 0.8)
        return
    x, b = (m.fram * 0.6 + m.mage * 0.5, 8) if vy == "sida" else (0, 16)
    if vy == "f45":
        x, b = Bal(m).punkt(vy, 0, y)[0] - 5, 11.6
    for s in (-1, 1):
        c.band([(x + s * b * .6, m.topp + 1), (x + s * b * .6, y - 14)], 2.8, "#6b4a30", 0.8)
    c.form([(x - b, y - 16, 1), (x + b, y - 16.6, 1), (x + b + 1, y + 9), (x + b * .5, y + 17.6), (x, y + 19), (x - b * .5, y + 17.6), (x - b + .3, y + 9)], "#9aa1a6", 1.5, skugga=0.32)
    for rad in range(4):
        for i in range(-3, 4):
            px = x + i * b * 0.24 + (b * .12 if rad % 2 else 0)
            if abs(px - x) < b * .8:
                c.dot(px, y - 7 + rad * 5.2, 1.15, "#4a4d52", 0.95)
    for s in (-1, 1):
        c.dot(x + s * b * .84, y - 13.2, 1.1, "#e9e2cf")
    c.strek([(x - b * .7, y - 11), (x - b * .74, y + 3)], 1.7, "#ffffff", 0.75)


def bindel(c: Duk, ln: float, t: float, stor: bool = False):
    """Armbindeln på överarmen. En pojkes är sydd åt en vuxen och har hasat ner till armbågen."""
    y0, y1, u = (0.56, 1.02, 0.86) if stor else (0.34, 0.72, 0.66)
    q = [(-t * u, ln * y0 + .6, 1), (t * u * .94, ln * y0 - .4, 1), (t * u * .92, ln * y1 - .4, 1), (-t * u * .96, ln * y1 + .6, 1)]
    c.form(q, BINDEL, 1.25, skugga=0.2)
    m = ln * (y0 + y1) / 2
    c.strek([(-t * u * .9, m + .3), (t * u * .84, m - .3)], 2.7, "#3f66a0", spets=False)


# --- kaffet -------------------------------------------------------------------

def storpanna(vy: str):
    """Kaffepysslingens panna, som är större än han själv. Origo är där den vilar mot ryggen."""
    def rita(c: Duk):
        dx = -22 if vy == "sida" else -15 if vy in SNETT else 0
        b = 21 if vy == "sida" else 23 if vy in SNETT else 25
        # Pipen går över huvudet, så att han kan hälla genom att buga
        pip = {"sida": [(dx + b * .7, -26), (dx + b * .98, -48), (dx + b * 1.22, -64), (dx + b * 1.95, -71)], "fram": [(b * .6, -30), (b * 1.0, -40), (b * 1.14, -52)], "bak": [(-b * .6, -30), (-b * 1.0, -40), (-b * 1.14, -52)],
               "f45": [(dx + b * .7, -28), (dx + b * 1.0, -46), (dx + b * 1.24, -60), (dx + b * 1.7, -67)], "b45": [(dx + b * .2, -40), (dx + b * .5, -56), (dx + b * .86, -67)]}[vy]
        c.band(pip, 7.4, EMALJ, 1.3)
        c.form(oval(pip[-1][0], pip[-1][1], 4.4, 3.0, 0.4 if vy == "sida" else 0), "#2f2620", 1.1, skugga=0)
        # Bygeln bakåt
        if vy == "sida":
            c.band([(dx - b * .72, -36), (dx - b * 1.36, -30), (dx - b * 1.36, -8), (dx - b * .9, 2)], 4.2, "#3c352f", 1.1)
        elif vy == "f45":
            c.band([(dx - b * .6, -37), (dx - b * 1.16, -33), (dx - b * 1.2, -13), (dx - b * .88, -2)], 4.2, "#3c352f", 1.1)
        c.form([(dx - b * .62, -44, 1), (dx + b * .62, -44, 1), (dx + b * .82, -24), (dx + b, 18), (dx + b * .94, 25, 1), (dx, 27.6), (dx - b * .94, 25, 1), (dx - b, 18), (dx - b * .82, -24)], EMALJ, 1.8, skugga=0.3)
        c.form([(dx - b * .66, -43), (dx - b * .44, -53), (dx, -56), (dx + b * .44, -53), (dx + b * .66, -43), (dx, -40)], ljusare(EMALJ, 0.16), 1.5, skugga=0.18)
        c.form(oval(dx, -58.6, 4, 3.6), "#3c352f", 1.2, skugga=0)
        c.strek([(dx - b * .95, 19), (dx, 22), (dx + b * .95, 19)], 2.2, "#f4efe2", spets=False)
        c.strek([(dx - b * .52, -36), (dx - b * .72, -8), (dx - b * .74, 10)], 3.0, "#d9e4ea", 0.8)
        if vy == "bak":
            c.band([(-7, -36), (-11, -22), (-11, -4), (-6, 8)], 4.2, "#3c352f", 1.1)
        elif vy == "b45":
            c.band([(dx - b * .42, -35), (dx - b * .92, -25), (dx - b * .98, -5), (dx - b * .56, 7)], 4.2, "#3c352f", 1.1)
        c.strek([(pip[-1][0] + 4, pip[-1][1] - 5), (pip[-1][0] + 9, pip[-1][1] - 12), (pip[-1][0] + 5, pip[-1][1] - 18), (pip[-1][0] + 10, pip[-1][1] - 26)], 1.7, "#d6cec0", 0.9)
    return rita


def bricka(vy: str):
    """Kaffepigans bricka: pannan, tre koppar och ett fat bullar. Origo är greppet i kanten."""
    def rita(c: Duk):
        x0, x1 = {"sida": (-7, 31), "f45": (-5, 36), "fram": (-3, 41), "bak": (-41, 3), "b45": (-23, 15)}[vy]
        m = (x0 + x1) / 2
        if vy != "sida":
            m += 0
        px = m + (5 if vy == "sida" else 0)
        c.band([(px - 9, -20), (px - 6.4, -30), (px + 6.4, -30), (px + 9, -20)], 2.2, "#3c352f", 0.9)
        c.form([(px + 7, -9), (px + 14, -15), (px + 17, -21), (px + 19.4, -18.6), (px + 15, -9), (px + 8, -3)], EMALJ, 1.2)
        c.form([(px - 7, -21, 1), (px + 7, -21, 1), (px + 10.4, -2, 1), (px, -.6), (px - 10.4, -2, 1)], EMALJ, 1.5)
        c.form([(px - 7.6, -20.4), (px - 4.4, -25), (px + 4.4, -25), (px + 7.6, -20.4), (px, -19)], ljusare(EMALJ, 0.2), 1.1, skugga=0.1)
        c.strek([(px - 5, -17), (px - 6.6, -7)], 1.8, "#d9e4ea", 0.85)
        c.strek([(px + 18.6, -23), (px + 22, -29), (px + 18.4, -34), (px + 22, -40)], 1.4, "#d6cec0", 0.9)
        for x in (x0 + 5.4, x1 - 4) if vy not in ("sida", "b45") else (x0 + 5,):
            c.band([(x + 3.6, -7), (x + 7, -6.4), (x + 6.4, -3), (x + 3.4, -2.4)], 1.4, "#f7f1e2", 0.7)
            c.form([(x - 4.2, -9.4, 1), (x + 4.2, -9.4, 1), (x + 3.2, -1), (x - 3.2, -1)], "#f7f1e2", 1.1, skugga=0.14)
            c.strek([(x - 3.8, -6.8), (x + 3.8, -6.8)], 1.1, "#b8402f", spets=False)
        c.form([(x0 - 1, -2.6), (m, -3.6), (x1 + 1, -2.6), (x1 + 2.4, 0), (x1 - 2, 3.2), (m, 4), (x0 + 2, 3.2), (x0 - 2.4, 0)], "#c49a62", 1.5, skugga=0.2)
        c.strek([(x0 + 1, 0.4), (m, 1.2), (x1 - 1, 0.4)], 0.8, opacity=0.6)
    return rita


LOCKVINKEL = 68


def hospo(c: Duk):
    """Metspöet som gör att Rosa går framåt: en hötapp i en lina, strax framför mulen. Linan hänger rakt ner i världen."""
    v = math.radians(LOCKVINKEL)
    c.band([(0, 14), (0, -36), (2, -92)], 2.6, "#c9a65c", 1.0)
    ner, ut = (math.sin(v), math.cos(v)), (math.cos(v), -math.sin(v))

    def p(n, u, *q):
        return (2 + ner[0] * n + ut[0] * u, -92 + ner[1] * n + ut[1] * u, *q)
    c.strek([p(0, 0), p(30, 0)], 0.9)
    # Knippet: ihopbundet upptill, och stråna spretar åt alla håll
    c.form([p(34, 2.6), p(27, 6, 1), p(28, 0), p(25, -4, 1), p(34, -2.6), p(44, -10), p(57, -15, 1), p(52, -8), p(62, -7, 1), p(55, 0), p(63, 6, 1), p(52, 8), p(58, 15, 1), p(44, 10)], "#d8bb62", 1.3, skugga=0.2)
    for k in (-10, -5, 0, 5, 10):
        c.strek([p(37, k * .24), p(53, k)], 0.8, "#8f7430")
    c.strek([p(34, -4), p(34.6, 4.4)], 2.4, "#a8382c", spets=False)


VERKTYG = {"kratta": kratta, "hospo": hospo, "armborst": armborst(False), "armborst_spand": armborst(True),
           "storpanna": storpanna("bak"), "bricka": bricka("fram")}
