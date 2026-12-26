"""
Det figurerna håller i och bär: verktyg, vapen, korgar, ok och bördor.

Verktygens origo är greppet, med skaftet lodrätt och huvudet uppåt; det som hänger (hinkar, korgar)
har greppet i handtaget. Det som bärs på ryggen har origo där det vilar mot ryggen.
"""
from __future__ import annotations

import math

from people.dockstil import (Duk, flera, ljusare, morkare, oval, prickigt, randigt, tvarrandigt)
from people.halvkropp import Bal
from people.vinklar import SAK, SNETT, bild

JARN = "#8d9096"
JARN_MORK = "#5c5f66"
TRA = "#b08a5c"
KORG = "#cfa857"
EMALJ = "#5d7ea6"


# --- skaftade verktyg ---------------------------------------------------------

def yxa(c: Duk):
    c.skaft((0, 20), (0, -36), 3.4)
    c.form([(-4, -38, 1), (5, -39, 1), (17, -45), (19, -33), (15, -23), (5, -29, 1), (-4, -29, 1)], JARN, 1.5)
    c.strek([(15.5, -42), (16.6, -33), (13.5, -26)], 1.2, "#e9e9e6")


def klyvyxa(c: Duk):
    c.skaft((0, 22), (0, -36), 4.2)
    c.form([(-11, -42, 1), (4, -43, 1), (16, -38, 1), (16, -33, 1), (4, -28, 1), (-11, -29, 1)], "falurott", 1.6)
    c.form([(6, -42, 1), (16, -38, 1), (16, -33, 1), (6, -29, 1)], JARN, 1.2, skugga=0.1)


def slagga(c: Duk):
    c.skaft((0, 20), (0, -34), 3.6)
    c.form([(-12, -44, 1), (12, -44, 1), (13, -30, 1), (-13, -30, 1)], JARN_MORK, 1.6)
    c.strek([(-8, -41), (8, -41)], 1.2, "#b9bcc0")


def hammare(c: Duk):
    c.skaft((0, 9), (0, -20), 3.4)
    c.form([(-6, -27, 1), (8, -28, 1), (9, -17, 1), (-5, -18, 1)], JARN_MORK, 1.4)
    c.form([(-5, -26), (-12, -21), (-11, -18), (-5, -20)], JARN_MORK, 1.2)


def pensel(c: Duk):
    """Väggpenseln på sitt skaft, bred och full av färg."""
    c.skaft((0, 14), (0, -19), 3.0)
    c.form([(-6.5, -18, 1), (6.5, -18, 1), (7, -25, 1), (-7, -25, 1)], JARN, 1.2)
    c.form([(-7, -25, 1), (7, -25, 1), (8.4, -34), (5, -38.5), (0.5, -36.5), (-4, -39), (-8, -34)], "falurott", 1.3)
    c.strek([(-3, -27), (-3.4, -34)], 0.8, opacity=0.6)
    c.strek([(2.6, -27), (3.2, -34)], 0.8, opacity=0.6)


def hacka(c: Duk):
    c.skaft((0, 24), (0, -38), 3.6)
    c.form([(-23, -28, 1), (-14, -38), (0, -42.5), (14, -38), (23, -28, 1), (12, -33.5), (0, -36), (-12, -33.5)], JARN, 1.5)


def jordhacka(c: Duk):
    c.skaft((0, 32), (0, -44), 3.2)
    c.form([(-3.5, -39, 1), (-3.5, -49, 1), (5, -50), (22, -38, 1), (17, -30, 1), (5, -40)], JARN, 1.5)
    c.strek([(20, -36.5), (16.6, -32)], 1.1, "#e9e9e6")


def spade(c: Duk):
    c.skaft((0, 26), (0, -26), 3.4)
    c.form([(-5, 25), (5, 25), (5, 30), (-5, 30)], TRA, 1.3)
    c.form([(-9, -26, 1), (9, -26, 1), (9, -40), (0, -50), (-9, -40)], JARN, 1.5)
    c.strek([(0, -28), (0, -42)], 0.9, opacity=0.5)


def rafsa(c: Duk):
    c.skaft((0, 42), (0, -48), 3.4)
    c.strek([(-10, -50), (0, -38), (10, -50)], 1.8)
    for x in (-16, -8, 0, 8, 16):
        c.skaft((x, -51), (x + 0.5, -63), 2.6, "#c9a878")
    c.skaft((-20, -51), (20, -51), 4.8, "#a4502f")


def hogaffel(c: Duk):
    c.skaft((0, 42), (0, -36), 3.6)
    for x in (-9, 0, 9):
        c.band([(0, -36), (x * 0.95, -42), (x, -50), (x * 0.96, -66)], 2.2, JARN, 1.0)
    c.form([(-3, -30, 1), (3, -30, 1), (3, -38, 1), (-3, -38, 1)], JARN_MORK, 1.2)


def lie(c: Duk):
    c.skaft((0, 36), (0, -46), 3.4)
    c.skaft((0, 8), (9, 6), 3.0)
    c.form([(-3, -48, 1), (6, -50), (22, -48), (36, -40), (45, -27, 1), (30, -38), (14, -42), (-2, -42, 1)], JARN, 1.5)
    c.strek([(4, -43), (20, -41.5), (34, -36)], 1.0, "#eef0ee")


def bagsag(c: Duk):
    """Bågsågen hålls i ena sidan; bladet ligger längs skaftet."""
    c.band([(0, 8), (12, 6), (17, -14), (12, -36), (0, -40)], 3.4, "#a4502f", 1.1)
    c.form([(-2.5, 8, 1), (1.5, 8, 1), (1.5, -40, 1), (-2.5, -40, 1)], "#c6c9cc", 1.2, skugga=0.1)
    for y in range(-37, 8, 4):
        c.strek([(-2.5, y), (-5, y + 2), (-2.5, y + 4)], 0.9)


def brodspade(c: Duk):
    c.skaft((0, 36), (0, -34), 3.2)
    """Tom. När hen gräddar har hen en som är ritad från sidan, med brödet liggande på bladet (grissla i art/liv/bilder.py)."""
    c.form([(-4, -32), (-12, -40), (-12, -58), (0, -64), (12, -58), (12, -40), (4, -32)], "#d3ab73", 1.5)
    c.strek([(-4, -56), (-4.6, -42)], 1.0, opacity=0.4)
    c.strek([(4.4, -54), (4, -44)], 1.0, opacity=0.4)


def slev(c: Duk):
    """Grytsleven, med lite hallonsylt kvar."""
    c.skaft((0, 11), (1, -24), 2.4, "#c79c66")
    c.form([(-2, -23), (-4.6, -28), (-4, -34), (1, -37), (5.6, -33.6), (5.8, -27.6), (3, -23)], "#c79c66", 1.4)
    c.form([(-2.4, -28), (0.6, -33.6), (4, -31), (3.6, -26.6), (0, -26)], "hallon", 0.7, skugga=0)


def _flote(c: Duk, x, y, rot=0.0):
    c.form(oval(x, y, 3.2, 4.8, rot), "#f4efe2", 1.1, skugga=0.1)
    c.form(oval(x + 1.6 * math.sin(rot), y - 1.6 * math.cos(rot), 2.9, 2.8, rot), "#b8402f", 0.8, skugga=0)


def metspo(c: Duk):
    """Över axeln: linan är virad om spöet och flötet hänger."""
    c.skaft((0, 16), (3, -88), 2.4, "#c9a65c")
    c.strek([(3, -88), (6, -66), (1, -48)], 0.8)
    for y in (-48, -45, -42):
        c.strek([(-1.5, y), (3.5, y - 1.5)], 1.0)
    _flote(c, 7.5, -60)


def _ute(langd: float, fisk: bool = False):
    """Spöet hålls snett ut och linan hänger rakt ner, langd pixlar från toppen. vinkel är spöets lutning i rörelsen."""
    vinkel = math.radians(NAPPVINKEL if fisk else FISKEVINKEL)

    def rita(c: Duk):
        c.band([(0, 16), (0, -30), (1, -62), (5, -90)] if fisk else [(0, 16), (0, -40), (2, -90)], 2.4, "#c9a65c", 1.0)
        x0, y0 = (5, -90) if fisk else (2, -90)
        ner = (math.sin(vinkel), math.cos(vinkel))      # rakt ner i världen, i spöets egna mått
        ut = (math.cos(vinkel), -math.sin(vinkel))

        def p(n, u, *q):
            return (x0 + ner[0] * n + ut[0] * u, y0 + ner[1] * n + ut[1] * u, *q)
        if not fisk:
            c.strek([p(0, 0), p(langd * 0.5, 2), p(langd, 9)], 0.8)
            _flote(c, *p(langd, 9), rot=-vinkel)
            return
        c.strek([p(0, 0), p(langd, 0)], 0.8)
        n = langd
        c.form([p(n, 0), p(n + 8, 6), p(n + 20, 5), p(n + 27, 1), p(n + 19, -5), p(n + 7, -5)], "#8fa36a", 1.3)
        c.form([p(n + 25, 0), p(n + 36, 7), p(n + 36, -7)], "#b8532f", 1.1, skugga=0)
        for k in (10, 14, 18):
            c.strek([p(n + k, 5), p(n + k + 1, -1)], 1.0, "#46542a")
        c.dot(*p(n + 5, 1), 1.0)
    return rita


FISKEVINKEL, NAPPVINKEL = 62, 24


def spett(c: Duk):
    """Järnspettet som stenröjaren bryter med."""
    c.skaft((0, 34), (0, -54), 3.8, JARN)
    c.form([(-2.6, -50, 1), (2.6, -50, 1), (1.4, -62, 1), (-1.4, -62, 1)], JARN_MORK, 1.2)


def herdestav(c: Duk):
    c.band([(0, 44), (0, -20), (-0.5, -48), (4, -60), (14, -61), (17, -52), (12, -47)], 3.6, TRA, 1.1)


def vidja(c: Duk):
    """Gåsvaktarens långa björkris."""
    c.band([(0, 34), (1, -10), (-1, -50), (3, -68)], 2.6, "#d9d2c2", 1.0)
    for y in (-30, -14, 4, 20):
        c.strek([(-1.2, y), (1.2, y)], 1.2, spets=False)
    for x, y, r in ((7, -66, .7), (-5, -58, -.8), (8, -52, .5), (0, -76, 0)):
        c.form(oval(x, y, 3.4, 5.4, r), "mossgront", 1.0, skugga=0.1)


def rostpanna(c: Duk):
    """Rostarens långskaftade panna med bönor, och röken."""
    c.skaft((0, 14), (0, -28), 3.4, "#4a433d")
    c.form([(-13, -31), (0, -27), (13, -31), (12, -40), (0, -44), (-12, -40)], "#3d3a3a", 1.6)
    c.form(oval(0, -38, 10, 4.4), "#5a3823", 1.0, monster=prickigt("#2c1a10", 3.2, 0.9), skugga=0)
    c.strek([(-3, -46), (-7, -53), (-2, -59), (-5, -66)], 1.6, "#cfc7ba", 0.9)
    c.strek([(5, -46), (2, -52), (6, -58)], 1.4, "#cfc7ba", 0.9)


def magnet_tom(c: Duk):
    """Skrotsamlarens hästskomagnet på käpp."""
    c.skaft((0, 32), (0, -32), 3.4)
    c.band([(-10, -56), (-11, -42), (0, -33), (11, -42), (10, -56)], 6.4, "#b8402f", 1.2)
    for x in (-10, 10):
        c.form([(x - 4, -52, 1), (x + 4, -52, 1), (x + 4, -60, 1), (x - 4, -60, 1)], "#d5d5d2", 1.2, skugga=0.1)


def magnet(c: Duk):
    """Magneten med en mutter som fastnat."""
    magnet_tom(c)
    c.form(oval(12, -65, 5, 4.6, n=6), JARN_MORK, 1.2, skugga=0)
    c.dot(12, -65, 1.6, "#d9cdb4")


def bylte(c: Duk):
    """Rekrytens knyte på en pinne."""
    c.skaft((0, 14), (0, -40), 3.0)
    c.form([(-2, -38), (-12, -33), (-15, -20), (-7, -10), (6, -10), (14, -20), (11, -33), (2, -38)], "#b8402f", 1.5, monster=prickigt("#fbf3e2", 6, 1.4))
    c.form([(0, -38), (-7, -45), (-9, -39)], "#b8402f", 1.2, skugga=0)
    c.form([(0, -38), (7, -45), (9, -39)], "#b8402f", 1.2, skugga=0)


def vedtra(c: Duk):
    c.form([(-6, 12, 1), (6, 12, 1), (6.5, -28, 1), (-6, -28, 1)], "#8c6844", 1.6, monster=randigt("#5a4028", 4, 0.9, 0.6))
    c.form(oval(0.2, -28, 6.4, 3.2), "#e0bd86", 1.3, skugga=0)
    c.ink(oval(0.2, -28, 3, 1.4), closed=True, width=0.6, opacity=0.6)


def skiftnyckel(c: Duk):
    c.form([(-3, 12), (3, 12), (3, -16), (10, -22), (10, -32, 1), (4, -30, 1), (3.4, -24), (-3, -24), (-4, -33, 1), (-10, -30, 1), (-9, -20), (-3, -15)], JARN, 1.5)


def tralans(c: Duk):
    """Fläskkavalleriets lans av trä, med rödmålad spets och en vimpel."""
    c.skaft((0, 40), (0, -92), 4.6, "#c49a62")
    c.form([(-5, -90, 1), (0, -108, 1), (5, -90, 1)], "#b8402f", 1.5)
    c.form([(2, -84, 1), (27, -77, 1), (18, -72, 1), (27, -65, 1), (2, -62, 1)], "#f1ead8", 1.4, monster=tvarrandigt("#4f77a5", 12, 5))


# --- små saker i handen -------------------------------------------------------

def tumstock(c: Duk):
    for a, b in (((0, 6), (-3, -14)), ((-3, -14), (9, -28)), ((9, -28), (0, -42))):
        c.band([a, b], 4.2, "#e6bf45", 1.1)
        for t in (0.25, 0.5, 0.75):
            c.dot(a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, 0.7)


def kniv(c: Duk):
    """Slaktarens breda kniv."""
    c.skaft((0, 7), (0, -7), 4.4, "#6b4630")
    c.form([(-3, -7, 1), (11, -8, 1), (12, -27, 1), (-3, -28, 1)], "#c6c9cc", 1.5)
    c.dot(8, -24, 1.3)


def bagge(c: Duk):
    """Bryggarens träsejdel med skum."""
    c.band([(7, -9), (14, -8), (14, 3), (7, 5)], 2.8, TRA, 1.0)
    c.form([(-9, 9, 1), (9, 9, 1), (8, -12, 1), (-8, -12, 1)], TRA, 1.5, monster=randigt("#7a5a38", 5, 0.9, 0.7))
    c.strek([(-9, 4), (9, 4)], 1.8, JARN_MORK, spets=False)
    c.strek([(-8.4, -6), (8.4, -6)], 1.8, JARN_MORK, spets=False)
    c.form([(-10, -11), (-9, -18), (-3, -20), (3, -18), (9, -19), (10, -11), (5, -8), (-4, -9)], "#fbf5e6", 1.3, skugga=0.1)


def kaffepanna(c: Duk):
    """Den stora blå emaljpannan. Greppet är i handtaget ovanpå."""
    c.band([(-12, 9), (-8, 0), (8, 0), (12, 9)], 2.8, "#3c352f", 1.0)
    c.form([(12, 24), (22, 15), (27, 9), (29, 13), (22, 25), (13, 34)], EMALJ, 1.4)
    c.form([(-11, 10), (11, 10), (16, 36), (0, 39), (-16, 36)], EMALJ, 1.7)
    c.form([(-11, 11), (-7, 5), (7, 5), (11, 11), (0, 13)], ljusare(EMALJ, 0.2), 1.3, skugga=0.1)
    c.dot(0, 4, 2, "#3c352f")
    c.strek([(-8, 16), (-11, 30)], 2.2, "#d9e4ea", 0.8)
    c.strek([(29, 5), (33, -1), (29, -6), (33, -12)], 1.5, "#d6cec0", 0.9)


def stickning(c: Duk):
    """Stickor med en halv randig strumpa, och garnet."""
    c.band([(-9, 4), (12, -15)], 1.8, "#d9c08a", 0.8)
    c.band([(9, 5), (-10, -15)], 1.8, "#d9c08a", 0.8)
    c.form([(-7, -5, 1), (7, -5, 1), (6, 10), (13, 16), (10, 22), (-2, 20), (-7, 10)], "#b8402f", 1.4, monster=tvarrandigt("#f3ead6", 7, 2.8))


def slangbella(c: Duk):
    c.band([(0, 10), (0, -6), (-8, -13), (-9, -23)], 3.6, TRA, 1.1)
    c.band([(0, -6), (8, -13), (9, -23)], 3.6, TRA, 1.1)
    c.strek([(-9, -22), (-3, -12), (0, -11), (3, -12), (9, -22)], 1.6, "#8a3326", spets=False)


def slangbella_spand(c: Duk):
    """Spänd: gummit dras bakåt till andra handen, 30 px bort."""
    c.band([(0, 10), (0, -6), (-3, -13), (-3, -23)], 3.6, TRA, 1.1)
    c.band([(0, -6), (4, -13), (5, -23)], 3.6, TRA, 1.1)
    c.strek([(-3, -22), (-30, -13)], 1.4, "#8a3326", spets=False)
    c.strek([(5, -22), (-30, -12)], 1.4, "#8a3326", spets=False)
    c.form(oval(-30, -12.5, 4, 3.6), "kart", 1.1, skugga=0.1)


def bossa(c: Duk):
    """Salthagelbössan: kort, vid mynning, lagad med ståltråd. Pipan pekar uppåt längs skaftet."""
    c.form([(-4, -6, 1), (4, -6, 1), (4, 8), (9, 22), (8, 31, 1), (-5, 31, 1), (-3, 16)], "#7a4a2c", 1.6)
    c.form([(-3.4, -4, 1), (3.4, -4, 1), (3.6, -48), (7, -58, 1), (-7, -58, 1), (-3.6, -48)], JARN_MORK, 1.6)
    c.strek([(-1.5, -8), (-1.7, -46)], 1.1, "#b9bcc0", 0.9)
    for y in (-14, -17, -20):
        c.strek([(-4, y), (4, y - 1)], 1.3, "#d0a64a", spets=False)
    c.band([(4, 3), (9, 5), (7, 11), (3, 10)], 1.4, "#c9a24a", 0.7)
    c.form([(3, -4), (8, -9), (9, -5), (4, 0)], JARN, 1.0, skugga=0)


def kopp(c: Duk):
    c.band([(5, -4), (10, -3), (9, 3), (5, 4)], 1.8, "#f7f1e2", 0.9)
    c.form([(-6, -7, 1), (6, -7, 1), (5, 5), (-5, 5)], "#f7f1e2", 1.4, monster=tvarrandigt(EMALJ, 20, 1.8))
    c.strek([(-1, -9), (2, -14), (-1, -18)], 1.3, "#d6cec0", 0.9)


def pipa(c: Duk):
    """Drängens krökta pipa. Skaftet pekar upp mot munnen."""
    c.band([(-15, -16), (-7, -8), (4, 0), (12, 3)], 3.4, "#2f2620", 0.9)
    c.form([(9, -8, 1), (20, -8, 1), (19, 4), (14.5, 7), (9.5, 4)], "#7a4a2a", 1.6)
    c.form(oval(14.5, -8, 5.6, 2.2), "#d9743c", 1.1, skugga=0)


def agg(c: Duk):
    c.form(oval(0, 0, 4.6, 5.8), "agg", 1.2, skugga=0.15)



# --- det som hänger i handen --------------------------------------------------

def _hink(c, farg, innehall=None, w=11, h=22):
    c.strek([(-w, h * 0.5), (-w * 0.6, 2), (0, 0), (w * 0.6, 2), (w, h * 0.5)], 1.6, spets=False)
    y = h * 0.5
    c.form([(-w, y, 1), (w, y, 1), (w * 0.76, y + h, 1), (0, y + h + 1.5), (-w * 0.76, y + h, 1)], farg, 1.6)
    c.form(oval(0, y, w, 3.4), innehall or morkare(farg, 0.45), 1.3, skugga=0)
    c.strek([(-w * 0.9, y + h * 0.42), (0, y + h * 0.5), (w * 0.9, y + h * 0.42)], 1.1, opacity=0.7)


def hink_skulor(c: Duk):
    _hink(c, "#8f8a80", "#b58a4a")
    c.form(oval(-3, 9.5, 3.4, 2.6), "kart", 0.9, skugga=0)
    c.form(oval(4, 9, 3, 2.4), "#c9743c", 0.9, skugga=0)


def mjolkkanna(c: Duk):
    """Ladugårdspigans blänkande kanna."""
    c.strek([(-7, 9), (-5, 1), (5, 1), (7, 9)], 1.7, spets=False)
    c.form([(-7, 8, 1), (7, 8, 1), (6, 14), (11, 19), (11.5, 36, 1), (-11.5, 36, 1), (-11, 19), (-6, 14)], "#c3c7ca", 1.7)
    c.form([(-8, 5), (8, 5), (8, 9.5), (-8, 9.5)], "#aab0b4", 1.3, skugga=0)
    c.strek([(-6, 20), (-6.5, 33)], 2.2, "#ffffff", 0.8)


def korg(c: Duk, vad=None):
    c.band([(-14, 15), (-10, 1), (0, -1), (10, 1), (14, 15)], 2.8, "#a57f3c", 1.0)
    if vad:
        vad(c)
    c.form([(-17, 15, 1), (17, 15, 1), (13, 32), (0, 34), (-13, 32)], KORG, 1.6, monster=flera(tvarrandigt("#8d6a2c", 4.5, 0.9, 0.7), randigt("#8d6a2c", 5, 0.8, 0.5)))
    c.band([(-17.5, 15.5), (0, 17), (17.5, 15.5)], 2.8, "#b38c42", 1.0)


def korg_hona(c: Duk):
    def hona(k):
        k.form([(-10, 18), (-15, 6), (-11, 5), (-5, 10), (2, 9), (5, 1), (9, -3), (13, 1), (12, 8), (10, 18)], "hona_vit", 1.5)
        k.form([(7, -3), (7.5, -8), (10, -5.5), (12.5, -8), (12.5, -2)], "kam", 1.0, skugga=0)
        k.form([(13, 1, 1), (18, 3.5, 1), (12.5, 5, 1)], "nabb", 1.0, skugga=0)
        k.dot(10.6, 0.6, 1.1)
    korg(c, hona)


def korg_kaffe(c: Duk):
    """Kaffedrängens korg: koppar och bullar under en rutig duk."""
    def fika(k):
        k.form(oval(-7, 12, 6, 5), "#c08544", 1.2)
        k.form(oval(8, 12, 6, 5), "#c08544", 1.2)
        k.form([(-4, 5, 1), (5, 5, 1), (4, 15), (-3, 15)], "#f7f1e2", 1.2, skugga=0.1)
    korg(c, fika)
    c.form([(-15, 15), (-3, 16), (-5, 25), (-13, 24)], "#f3ead6", 1.1, monster=flera(randigt("#b8402f", 4, 1.2), tvarrandigt("#b8402f", 4, 1.2)), skugga=0.1)


def skoppa(c: Duk):
    """Bondens såskäppa: en rund ask med säd."""
    c.form([(-15, 2, 1), (15, 2, 1), (14, 17, 1), (0, 19), (-14, 17, 1)], "#c49a62", 1.6, monster=tvarrandigt("#8a6438", 8, 1.2, 0.7))
    c.form(oval(0, 2, 15, 4.4), "halmgult", 1.4, monster=prickigt("#a27a2c", 3, 0.8), skugga=0)


def vag(c: Duk):
    """Handlarens våg i mässing."""
    c.strek([(0, -2), (0, 8)], 1.8)
    c.band([(-17, 9), (0, 7), (17, 9)], 2.4, "#d0a64a", 0.9)
    for s in (-1, 1):
        x = 17 * s
        for dx in (-7, 7):
            c.strek([(x, 9), (x + dx, 23)], 0.9)
        c.form([(x - 9, 23, 1), (x + 9, 23, 1), (x + 5, 29), (x - 5, 29)], "#d0a64a", 1.4)
    c.form([(12, 23), (13, 15), (17, 13), (21, 15), (22, 23)], "#6b4630", 1.1, skugga=0.1)


def skinn(c: Duk):
    """Garvarens hud, hängande över armen."""
    c.form([(-9, -5), (0, -8), (9, -5), (14, 8), (10, 13), (13, 28), (6, 24), (1, 35), (-4, 25), (-12, 29), (-10, 13), (-14, 9)], "#a56c3c", 1.6)
    c.form([(-3, 2), (4, 3), (4, 12), (-2, 13)], "#f1e6cf", 0.8, skugga=0)
    c.form([(3, 17), (8, 16), (7, 22)], "#f1e6cf", 0.8, skugga=0)


def oljekanna(c: Duk):
    c.band([(-9, 12), (-14, 6), (-8, 0), (0, 1)], 2.4, JARN_MORK, 0.9)
    c.form([(3, 12), (13, 3), (24, -8), (25, -5), (15, 8), (8, 17)], JARN, 1.3)
    c.form([(-11, 26, 1), (11, 26, 1), (9, 14), (3, 6), (-3, 6), (-9, 14)], "#5b7a4c", 1.6)
    c.strek([(-5, 14), (-6.5, 23)], 1.8, "#cfdcc4", 0.8)


def baerhink(c: Duk):
    _hink(c, EMALJ, "hallon", w=10, h=17)
    for x, y in ((-5, 7), (0, 6), (5, 7), (-2, 9.5), (3, 9.5)):
        c.form(oval(x, y, 2.6, 2.4), "hallon", 0.8, skugga=0)


# --- sköld och annat i andra handen -------------------------------------------

def kastrullock(c: Duk):
    c.form(oval(0, 0, 15, 16.5), "#b9bdc0", 1.8)
    c.ink(oval(0, 0, 11, 12.4), closed=True, width=1.0, opacity=0.6)
    c.form(oval(0, 0, 3.8, 3.8), "#3c352f", 1.2, skugga=0)
    c.strek([(-7, -8), (-3, -11)], 2.4, "#ffffff", 0.8)


# --- på ryggen och över axlarna -----------------------------------------------

def mes(vy):
    """Pysslingens mes: två tändstickor till stolpar och en tändsticksask till hylla. Bördan ritas ovanpå asken."""
    def sticka(c, a, b):
        c.skaft(a, b, 2.6, "#dcc08c")
        c.form(oval(b[0], b[1] - 1, 2.7, 3.8), "#a8382c", 1.0, skugga=0.15)

    def rita(c: Duk):
        if vy in SNETT:
            _mes_snett(c, vy, sticka)
        elif vy == "sida":
            sticka(c, (-3, 19), (-1.5, -23))
            c.form([(-1, 13, 1), (-27, 14.6, 1), (-27, 21, 1), (-1, 20, 1)], "#d9b55a", 1.2, skugga=0.12)
            c.form([(-2, 16, 1), (-26, 17.4, 1), (-26, 19.8, 1), (-2, 18.8, 1)], "#6d4a38", 0.7, skugga=0)
            c.strek([(-3, 2), (-24, 14)], 1.1, "#8a6f42")
        else:
            for s in (-1, 1):
                sticka(c, (s * 9, 18), (s * 9.6, -22))
            c.strek([(-9, -12), (9, -10.5)], 1.6, "#cdb27a", spets=False)
            c.strek([(-9, -1), (9, 0)], 1.6, "#cdb27a", spets=False)
            if vy == "bak":
                c.form([(-16, 9.6, 1), (16, 9, 1), (16.4, 19.6, 1), (-16, 20, 1)], "#d9b55a", 1.3, skugga=0.12)
                c.form([(-16, 16.6, 1), (16.2, 16, 1), (16.4, 19.6, 1), (-16, 20, 1)], "#6d4a38", 0.8, skugga=0)
                c.form(oval(-1, 12.8, 3, 2.6), "hallon", 0.7, skugga=0)
    return rita


def _mes_snett(c, vy, sticka):
    """Asken är en låda: man ser gaveln mot oss och den ena långsidan."""
    def p(fram, hoger, y):
        return bild(vy, fram, hoger, y, SAK)
    for s in (-1, 1) if vy == "f45" else (1, -1):
        sticka(c, p(-3, s * 9, 18), p(-1.5, s * 9.4, -22))
    for y in (-11, -1):
        c.strek([p(-2, 9, y), p(-2, -9, y)], 1.6, "#cdb27a", spets=False)
    gul, brun, fram, bak, w, y0, y1 = "#d9b55a", "#6d4a38", -2, -24, 13, 11, 18.4

    def sida(q, t0=0.0, t1=1.0):
        a, b = q
        return [(*p(*a, y0 + (y1 - y0) * t0), 1), (*p(*b, y0 + (y1 - y0) * t0), 1), (*p(*b, y0 + (y1 - y0) * t1), 1), (*p(*a, y0 + (y1 - y0) * t1), 1)]
    c.form([(*p(fram, -w, y0), 1), (*p(fram, w, y0), 1), (*p(bak, w, y0), 1), (*p(bak, -w, y0), 1)], ljusare(gul, 0.2), 1.0, skugga=0)
    hoger = ((bak, w), (fram, w))
    rakt = ((fram, w), (fram, -w)) if vy == "f45" else ((bak, -w), (bak, w))
    for q in (hoger, rakt):
        c.form(sida(q), gul, 1.25, skugga=0.1)
    c.form(sida(hoger, 0.42, 0.88), brun, 0.7, skugga=0)
    if vy == "b45":
        c.form(sida(rakt, 0.66, 1.0), brun, 0.8, skugga=0)
        x, y = p(bak, 0, y0 + 2.6)
        c.form(oval(x, y, 2.3, 2.3), "hallon", 0.7, skugga=0)
    c.strek([p(-3, 9, 2), p(bak + 2, w - 1, y0)], 1.1, "#8a6f42")


def rem(vy, m):
    """Bärremmarna över bröstet."""
    def rita(c: Duk):
        if vy == "f45":
            bal, h = Bal(m), m.fall - m.topp
            for s in (-1, 1):
                topp = bild(vy, 0, s * m.axelbredd * 0.62, m.topp + 1.4)
                c.band([topp, bal.punkt(vy, s * 38, m.topp + h * 0.3), bal.punkt(vy, s * 62, m.topp + h * 0.48), bal.punkt(vy, s * (92 if s > 0 else 125), m.topp + h * 0.62)], 1.9, "#cdb27a", 0.8)
            return
        y0, y1 = m.topp, m.topp + (m.fall - m.topp) * 0.6
        if vy == "sida":
            c.band([(-m.bak * 0.8, y0 + 4), (m.fram * 0.1, y0 + 0.6), (m.fram * 0.6, y0 + 9), (m.fram * 0.2, y1), (-m.bak * 0.85, y1 + 2)], 1.9, "#cdb27a", 0.8)
        elif vy == "fram":
            for s in (-1, 1):
                c.band([(s * m.axelbredd * 0.62, y0 + 1), (s * m.axelbredd * 0.55, y0 + 10), (s * m.axelbredd * 1.0, y1 + 2)], 1.9, "#cdb27a", 0.8)
        else:
            c.dot(0, y0, 0.2, opacity=0.01)
    return rita


def hallonkorg(vy):
    """Bärplockarens näverkont, full av hallon."""
    def rita(c: Duk):
        dx = -15 if vy == "sida" else -11 if vy in SNETT else 0
        for x, y in ((-9, -15), (-3, -18), (4, -18), (10, -15), (-6, -12), (1, -13), (7, -12)):
            c.form(oval(dx + x, y, 4.6, 4.3), "hallon", 1.0, skugga=0.15)
        c.form([(dx - 15, -11, 1), (dx + 15, -11, 1), (dx + 12, 17), (dx, 19), (dx - 12, 17)], "#d8b77e", 1.6,
               monster=flera(tvarrandigt("#8d6a3a", 7, 1.0, 0.7), randigt("#8d6a3a", 7.5, 1.0, 0.6)))
        c.band([(dx - 15.5, -11), (dx, -9.5), (dx + 15.5, -11)], 2.8, "#a9824a", 1.0)
    return rita


def vedknippe(vy):
    """Vedhuggarens bunt."""
    def rita(c: Duk):
        if vy == "sida":
            for x, y in ((-7, 6), (-17, 7), (-12, -2), (-22, -2), (-6, -11), (-16, -11)):
                c.form(oval(x, y, 5.8, 5.4), "#e0bd86", 1.4, skugga=0.12)
                c.ink(oval(x, y, 2.6, 2.4), closed=True, width=0.7, opacity=0.6)
            c.strek([(-1, 12), (-26, 10)], 1.6, "#6b4a2c")
        elif vy in SNETT:
            # Vedträna ligger på tvären, med kapändan på figurens högra sida mot oss
            for fram in (-17, -6) if vy == "f45" else (-6, -17):
                for y, w in ((8, 21), (-1.4, 23), (-10.8, 20)):
                    a, b = bild(vy, fram, -w, y, SAK), bild(vy, fram, w, y, SAK)
                    k = 1 if b[0] > a[0] else -1
                    c.form([(a[0], a[1] - 5, 1), (b[0], b[1] - 5.2, 1), (b[0], b[1] + 5, 1), (a[0], a[1] + 4.6, 1)], "#8c6844", 1.4, monster=tvarrandigt("#5a4028", 3.4, 0.8, 0.5))
                    c.form(oval(b[0] + k * 0.4, b[1], 4.0, 5.2), "#e0bd86", 1.2, skugga=0.08)
                    c.ink(oval(b[0] + k * 0.4, b[1], 1.8, 2.4), closed=True, width=0.7, opacity=0.6)
            for hoger in (-9, 9):
                x, y = bild(vy, -6 if vy == "f45" else -17, hoger, 0, SAK)
                c.band([(x, y - 17), (x + 0.6, y), (x, y + 13)], 2, "#cdb27a", 0.8)
        else:
            for y, w in ((8, 22), (-1, 24), (-10, 21)):
                c.form([(-w, y - 5, 1), (w, y - 5.5, 1), (w, y + 4.5, 1), (-w, y + 5, 1)], "#8c6844", 1.5, monster=tvarrandigt("#5a4028", 3.4, 0.8, 0.5))
                c.form(oval(w, y - 0.4, 2.8, 5), "#e0bd86", 1.1, skugga=0)
            for x in (-10, 10):
                c.band([(x, -17), (x + 1, 0), (x, 14)], 2, "#cdb27a", 0.8)
    return rita


def skrotsack(vy):
    """Säck med rör och ett kugghjul som sticker upp."""
    def rita(c: Duk):
        dx = -14 if vy == "sida" else -10 if vy in SNETT else 0
        c.band([(dx + 5, -8), (dx + 9, -31)], 4.4, JARN, 1.1)
        c.form(oval(dx + 9.4, -32, 4, 2.4), "#3a3d42", 1.0, skugga=0)
        kugg = []
        for i in range(16):
            r = 10.5 if i % 4 < 2 else 7.6
            a = math.tau * i / 16
            kugg.append((dx - 6 + r * math.cos(a), -17 + r * math.sin(a), 1))
        c.form(kugg, "#a4633a", 1.4)
        c.dot(dx - 6, -17, 2.4)
        c.form([(dx - 13, -8), (dx, -5), (dx + 12, -8), (dx + 15, 8), (dx + 9, 19), (dx - 8, 19), (dx - 15, 8)], "#a99a7a", 1.6,
               monster=flera(randigt("#7f7257", 3.6, 0.6, 0.5), tvarrandigt("#7f7257", 3.6, 0.6, 0.5)))
    return rita


def ok(vy):
    """Oket med två vattenhinkar. Origo är där det vilar på axlarna."""
    def rita(c: Duk):
        if vy in SNETT:
            # Den vänstra hinken är längre bort från oss än den högra
            nara = -1 if vy == "f45" else 1
            w, d = 27, 5
            for s, y in ((-nara, -d), (nara, d)):
                x = s * w
                if s == nara:
                    c.form([(-nara * (w + 3), -d - 1), (-nara * w * 0.5, -d * .5 - 4.6), (0, -2.6), (nara * w * 0.5, d * .5 - 4.6), (nara * (w + 3), d - 1), (nara * w * 0.5, d * .5 + 1.4), (0, 3), (-nara * w * 0.5, -d * .5 + 0.6)], TRA, 1.5)
                c.strek([(x, y), (x, y + 12)], 1.3, spets=False)
                with c.group(f"translate({x},{y + 11})"):
                    _hink(c, "#a98458", "vatten", w=9.5, h=17)
            return
        w = 30 if vy == "sida" else 33
        for s in (-1, 1):
            x = s * w
            c.strek([(x, 0), (x, 12)], 1.3, spets=False)
            with c.group(f"translate({x},11)"):
                _hink(c, "#a98458", "vatten", w=9.5, h=17)
        c.form([(-w - 3, -1), (-w * 0.5, -5), (-6, -2.5), (6, -2.5), (w * 0.5, -5), (w + 3, -1), (w * 0.5, 0.8), (0, 3), (-w * 0.5, 0.8)], TRA, 1.5)
    return rita


def korvband(vy, m):
    """Slaktarens korvar i en krans om halsen."""
    def rita(c: Duk):
        y = m.topp
        pts = {"sida": [(-9, y + 4), (-2, y + 11), (6, y + 15), (12, y + 10)],
               "fram": [(-12, y + 3), (-9, y + 12), (0, y + 16.5), (9, y + 12), (12, y + 3)],
               "f45": [(-11, y + 2.6), (-6.6, y + 10.6), (2.4, y + 15.6), (10.4, y + 12), (13, y + 4)],
               "b45": [(-6.6, y + 3), (0.6, y + 5.2), (7.6, y + 4.4)],
               "bak": [(-7, y + 3), (0, y + 5), (7, y + 3)]}[vy]
        for i in range(len(pts)):
            a = pts[max(0, i - 1)]
            b = pts[min(len(pts) - 1, i + 1)]
            rot = math.atan2(b[1] - a[1], b[0] - a[0])
            c.form(oval(*pts[i], 5.6, 3.3, rot), "#b5553a", 1.2, skugga=0.12)
    return rita


# --- på bröstet ---------------------------------------------------------------

def grytlapp(c: Duk, m, vy: str):
    """Gardets bröstplåt på Torpet: en virkad grytlapp i ett snöre."""
    y = m.topp + (m.fall - m.topp) * 0.44
    if vy in ("bak", "b45"):
        x = 0 if vy == "bak" else Bal(m).punkt(vy, 180, y)[0]
        c.strek([(-m.axelbredd * .6, m.topp + 4), (x, y - 2), (m.axelbredd * .6, m.topp + 4)], 1.4, "#cdb27a", spets=False)
        return
    x = {"sida": m.fram * 0.62 + m.mage * 0.6, "fram": 0, "f45": 0}[vy]
    b, h = (6.5, 11) if vy == "sida" else (11.5, 11.5)
    if vy == "f45":
        x, b = Bal(m).punkt(vy, 0, y)[0] - 4, 8.6
    c.strek([(x - b * .7, m.topp + 1), (x - b * .5, y - h)], 1.4, "#cdb27a", spets=False)
    c.strek([(x + b * .6, m.topp + 1), (x + b * .5, y - h)], 1.4, "#cdb27a", spets=False)
    lut = 1.2 if vy == "f45" else 0         # den närmaste kanten hänger lite lägre
    c.form([(x - b, y - h + lut, 1), (x + b, y - h - .6 - lut, 1), (x + b + .6, y + h - lut, 1), (x - b + .4, y + h + .5 + lut, 1)], "#efe3c8", 1.4, monster=flera(randigt("#b4473a", 5.4, 1.7, 0.8), tvarrandigt("#b4473a", 5.4, 1.7, 0.8)), skugga=0.2)


def brodplat(c: Duk, m, vy: str):
    """Gardets bröstplåt på Storgården: en bakplåt med uppvikt kant."""
    y = m.topp + (m.fall - m.topp) * 0.46
    if vy == "bak":
        for s in (-1, 1):
            c.band([(s * m.axelbredd * .55, m.topp + 3), (-s * m.axelbredd * .5, y + 14)], 2.6, "#6b4a30", 0.8)
        return
    x, b = (m.fram * 0.62 + m.mage * 0.5, 7) if vy == "sida" else (0, 14.5)
    for s in (-1, 1):
        c.band([(x + s * b * .6, m.topp + 1), (x + s * b * .6, y - 13)], 2.4, "#6b4a30", 0.8)
    c.form([(x - b, y - 16, 1), (x + b, y - 16.6, 1), (x + b + 1, y + 16, 1), (x - b + .5, y + 16.6, 1)], "#8f959a", 1.5, skugga=0.3)
    c.form([(x - b + 2.4, y - 13.4, 1), (x + b - 2.4, y - 14, 1), (x + b - 1.6, y + 13.4, 1), (x - b + 2.8, y + 14, 1)], "#a9b0b4", 0.9, skugga=0.12)
    c.strek([(x - b * .4, y - 9), (x - b * .5, y + 4)], 1.8, "#ffffff", 0.7)


# --- bördor -------------------------------------------------------------------

def sack(c: Duk):
    """Den neutrala säcken, tills varan har en egen bild. Origo är mitt på undersidan."""
    c.form([(-4, -33), (-9, -39), (0, -37), (8, -40), (5, -33)], "#cdbb94", 1.3, skugga=0.1)
    c.form([(-5, -33), (5, -33), (15, -24), (18, -9), (14, 0), (0, 1.5), (-14, 0), (-18, -9), (-15, -24)], "#cdbb94", 1.7,
           monster=flera(randigt("#9d8c67", 4, 0.6, 0.45), tvarrandigt("#9d8c67", 4, 0.6, 0.45)))
    c.strek([(-6, -32.5), (0, -31), (6, -32.5)], 2.2, "#8a3326", spets=False)


def stort_agg(c: Duk):
    """Ägget som är större än pysslingen, i en näverkorg. Från det första stilprovet."""
    c.form(oval(0, -24, 13.5, 17), "agg", 1.7, skugga=0.18)
    c.strek([(-6, -33), (-7, -27)], 2.6, "#ffffff", 0.9)
    c.form([(-17, -20, 1), (17, -20, 1), (14, 0), (0, 1.5), (-14, 0)], KORG, 1.6, monster=flera(tvarrandigt("#8d6a2c", 4.5, 0.9, 0.7), randigt("#8d6a2c", 5, 0.8, 0.5)))
    c.band([(-17.5, -20), (0, -18.5), (17.5, -20)], 2.8, "#b38c42", 1.0)


def vimpel(c: Duk):
    """Gruppledarens vimpel. Duken är vit och färgas i spelet; stången ritas för sig."""
    c.form([(0, -98, 1), (18, -95), (42, -88, 1), (19, -78), (0, -72, 1)], "#ffffff", 1.8, skugga=0.12)


def vimpelstang(c: Duk):
    c.skaft((0, 0), (0, -101), 3)
    c.dot(0, -103, 3.4, "#d0a64a", 1)


def medalj(c: Duk):
    """Korken på ett snöre."""
    c.strek([(-5, -10), (0, 0), (5, -10)], 1.1, "#8a3326", spets=False)
    c.form([(-3.4, 0, 1), (3.4, 0, 1), (4, 7.5, 1), (-4, 7.5, 1)], "#d2a56a", 1.2, monster=prickigt("#7a5230", 3, 0.6), skugga=0.1)


VERKTYG = {f.__name__: f for f in (
    yxa, klyvyxa, slagga, hammare, pensel, hacka, jordhacka, spade, rafsa, hogaffel, lie, bagsag, brodspade, slev, metspo, herdestav,
    vidja, rostpanna, magnet, magnet_tom, bylte, vedtra, skiftnyckel, tralans, pipa, tumstock, kniv, bagge, kaffepanna, stickning, slangbella,
    slangbella_spand, bossa, kopp, agg, hink_skulor, mjolkkanna, korg_hona, korg_kaffe, skoppa, vag, skinn, oljekanna, baerhink,
    kastrullock, sack, vimpel, vimpelstang, medalj, spett)}
# Linan ska nå ner till vattnet, och en dräng håller spöet högre upp än en pyssling.
VERKTYG |= {"metspo_ute": _ute(74), "metspo_ute_lang": _ute(101), "metspo_fisk": _ute(26, fisk=True)}
