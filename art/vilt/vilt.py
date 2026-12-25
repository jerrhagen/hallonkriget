"""
De vilda djuren som klippdockor i en egen atlas: haren, rådjuren, kråkan, ladusvalan och grodan. Vardagens djur, och inget
av dem gör någonting ovanligt; de ovanliga finns i art/gomt/figurer.py.

    python art/render.py vilt          # game/art/vilt/vilt@2x.png, vilt_kant.png och vilt_rig.json
    python art/vilt/vilt.py            # art/out/vilt.jpg, alla figurer och rörelser på gräs

Samma mått och samma rigg som gårdens djur (art/animals/djur.py): fötterna på y = 0, nosen åt höger. Haren och kråkan har två
figurer var, en för marken och en för språnget och flykten, eftersom hela kroppen har en annan form då. Vad de gör på kartan
står i game/View/Vilt/.
"""
from __future__ import annotations

import math
import sys
from pathlib import Path

if __name__ == "__main__":
    sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from animals import djur, djursnett
from animals.vyer import SKRITT, Rakt, fot as fotrakt, gang, hall, haller, par, sprang
from people.docka import Rigg, Rorelse
from people.dockstil import ljusare, morkare, oval
from people.rorelser import nyckla

TAU = math.tau
RIGG = Rigg("vilt", "vilt@2x.png")


def _docka(namn, delar, ordning, rorelser, hojd, figurer=None, **mer):
    djur.docka(namn, delar, ordning, rorelser, hojd, figurer, rigg=RIGG, **mer)


# ---------------------------------------------------------------------------
# Haren. Sitter som en tuva i ängen tills någon kommer för nära.

HARE, HARE_MORK, HARE_LJUS = "#a98b62", "#7c6244", "#ede2ca"


def _harora(c, x, lut, farg):
    """Ett långt öra med svart spets."""
    q = c.form([(x - 3.4, -46), (x - 5.6 - lut * 0.5, -58), (x - 3.6 - lut, -71), (x - lut, -75), (x + 3 - lut, -70), (x + 4.6 - lut * 0.4, -57), (x + 3.4, -45)], farg, 1.3, skugga=0.12)
    with c.klipp(q):
        c.yta([(x - 9 - lut, -69), (x + 7 - lut, -69), (x + 6 - lut, -80), (x - 9 - lut, -80)], "#33291f")
    c.strek([(x - 0.4, -50), (x - 0.6 - lut * 0.5, -60), (x - lut, -67)], 1.4, "#d3a28d", 0.75)


def _harhuvud(c):
    c.form([(12, -34), (13, -44), (20, -50), (29, -49), (37, -43), (40, -37), (36, -31), (27, -28), (17, -26)], HARE, 1.6, utom=lambda x, y: y > -31 and x < 24)
    c.form([(33, -38), (39.5, -37), (36, -31), (28, -29), (27, -33)], HARE_LJUS, 0, skugga=0)
    c.glaze([(14, -47), (26, -50), (30, -44), (16, -40)], HARE_MORK, 0.35, 2)
    c.form([(37.6, -40), (41, -38.4), (38.6, -36)], "#6b4a3c", 0.7, skugga=0)
    c.dot(28, -41.5, 2.4, "#4a2f1c")
    c.dot(28.2, -41.5, 1.5)
    c.dot(28.9, -42.4, 0.7, "#ffffff")
    c.strek([(24.4, -44.4), (28, -45.4), (31.4, -43.6)], 0.9, opacity=0.7)
    for y in (-37, -35):
        c.strek([(38, y + 1), (47, y - 1)], 0.5, opacity=0.5)


def _hare() -> None:
    def kropp(c):
        q = c.form([(-21, -7), (-25, -18), (-20, -31), (-8, -38), (6, -38), (17, -34), (21, -24), (18, -11), (9, -4), (-8, -2)], HARE, 1.7, skugga=0.2)
        with c.klipp(q):
            c.glaze([(-26, -30), (-10, -42), (10, -42), (4, -31), (-14, -25)], HARE_MORK, 0.45, 3)
            c.yta([(12, -22), (22, -26), (22, -4), (6, -2), (8, -12)], HARE_LJUS, 0.8)
        c.kontur(q, 1.6)
        for x, y in ((-12, -31), (-4, -34), (4, -31), (-2, -25), (8, -27)):
            c.strek([(x, y), (x - 4, y + 3)], 0.8, opacity=0.45)

    def lar(c):
        """Baklåret och den långa foten."""
        c.form([(-20, -7), (-21, -17), (-13, -24), (-3, -22), (2, -13), (-2, -6), (-10, -4)], HARE, 1.4, skugga=0.14)
        c.form([(-14, -6), (-2, -6.4), (8, -4.4), (12, -1.6), (10, 0), (-12, 0), (-16, -3)], ljusare(HARE, 0.12), 1.3, skugga=0.1)

    def fram(x, f):
        return lambda c: c.form([(x - 3.6, -17), (x + 3.4, -17), (x + 2.6, -5), (x + 6.4, -2), (x + 5.6, 0, 1), (x - 2.6, 0, 1)], f, 1.3, skugga=0.1, utom=lambda px, py: py < -14)

    def svans(c):
        c.form([(-20, -14), (-27, -18), (-31, -12), (-27, -7), (-21, -8)], HARE_LJUS, 1.3, skugga=0.1)
        c.strek([(-21, -14.6), (-26.4, -17), (-30, -12.6)], 2.4, "#3a2e25")

    d = {"kropp": (None, (0, -14), kropp), "huvud": ("kropp", (16, -33), _harhuvud), "ora1": ("huvud", (20, -47), lambda c: _harora(c, 20, 3, HARE)),
         "ora2": ("huvud", (24, -47), lambda c: _harora(c, 25, 0, morkare(HARE, 0.16))), "svans": ("kropp", (-19, -11), svans),
         "ben1": ("kropp", (14, -15), fram(14, HARE)), "ben2": ("kropp", (10, -15), fram(10, morkare(HARE, 0.22))),
         "ben3": ("kropp", (-9, -14), lar)}

    def nos(p, t, n=8):
        p.v["huvud"][2] += 0.6 * math.sin(TAU * t * n)

    def vila(p, t):
        """Vakar: ett öra i taget vrids dit det hörs något."""
        p.vrid("huvud", nyckla(t, (0, 0), (0.3, 0), (0.36, -7), (0.6, -7), (0.66, 0)))
        p.vrid("ora1", nyckla(t, (0, -6), (0.15, -6), (0.2, -28), (0.4, -28), (0.45, -6), (1, -6)))
        p.vrid("ora2", nyckla(t, (0, 4), (0.5, 4), (0.55, 20), (0.8, 20), (0.85, 4), (1, 4)))
        nos(p, t)

    def ata(p, t):
        """Betar: ner med huvudet, upp och tugga, ner igen."""
        n = nyckla(t, (0, 1), (0.42, 1), (0.52, 0.25), (0.82, 0.25), (0.92, 1), (1, 1))
        p.vrid("kropp", 9 * n)
        for k in ("ben1", "ben2", "ben3"):
            p.vrid(k, -9 * n)
        p.lagg("huvud", 50 * n, 1, 9 * n)
        p.vrid("ora1", -34 * n)
        p.vrid("ora2", -24 * n)
        nos(p, t, 10)

    def lyssna(p, t):
        """Reser sig: hela haren blir ett par öron."""
        p.vrid("kropp", -24)
        for k in ("ben1", "ben2"):
            p.lagg(k, 40, 0, 0)
        p.lagg("ben3", 24, 3, 3)
        p.vrid("huvud", 20 + nyckla(t, (0, 0), (0.45, 0), (0.5, -8), (0.9, -8), (0.95, 0)))
        p.vrid("ora1", -2 + 5 * nyckla(t, (0, 0), (0.2, 0), (0.24, 1), (0.3, 0)))
        p.vrid("ora2", 6)

    def tryck(p, t):
        """Ligger och trycker: platt mot marken med öronen längs ryggen."""
        p.v["kropp"][2] = 7
        p.skala("kropp", 1.10, 0.74)
        p.lagg("huvud", 12, 2, 6)
        p.vrid("ora1", -92)
        p.vrid("ora2", -86)
        p.skala("ben1", 1, 0.5)
        p.skala("ben2", 1, 0.5)
        nos(p, t, 12)

    def skutt(p, t):
        """Ett lugnt skutt i taget, med rumpan i vädret."""
        a = max(0, math.sin(TAU * t))
        b = max(0, math.sin(TAU * (t - 0.42)))
        p.v["kropp"][2] = -5 * a - 3 * b
        p.vrid("kropp", -13 * a + 17 * b)
        for k, s in (("ben1", 1), ("ben2", 0.8)):
            p.vrid(k, -34 * a * s + 30 * b * s)
        p.lagg("ben3", 26 * a - 40 * b, 5 * b, 0)
        p.vrid("huvud", 10 * a - 12 * b)
        p.vrid("ora1", -16 - 14 * a)
        p.vrid("ora2", -4 - 14 * a)

    _docka("hare", d, ["svans", "ben2", "ora2", "kropp", "ben1", "ben3", "ora1", "huvud"],
           {"vila": Rorelse(vila, 48, fart=8), "ata": Rorelse(ata, 36, fart=8), "lyssna": Rorelse(lyssna, 30, fart=8), "tryck": Rorelse(tryck, 12, fart=8), "ga": Rorelse(skutt, 10, 46)}, 66, skugga=50)


def _hare_spring() -> None:
    """Haren i språng: lång som en tax, med öronen bakåt. Ryggen är två delar som böjs."""
    def bak(c):
        c.form([(4, -34), (-10, -37), (-24, -33), (-32, -24), (-31, -14), (-20, -10), (-6, -13), (6, -15)], HARE, 1.6, skugga=0.2, utom=lambda x, y: x > 0)
        c.glaze([(4, -35), (-12, -38), (-26, -33), (-14, -28), (4, -28)], HARE_MORK, 0.45, 3)
        c.strek([(-14, -28), (-20, -22), (-18, -15)], 1.0, opacity=0.55)

    def fram(c):
        c.form([(-6, -34), (8, -34), (22, -35), (31, -31), (32, -22), (24, -15), (10, -13), (-6, -14)], HARE, 1.6, skugga=0.2, utom=lambda x, y: x < -1)
        c.glaze([(-6, -35), (10, -36), (26, -35), (16, -29), (-6, -29)], HARE_MORK, 0.4, 3)
        c.form([(26, -22), (31, -24), (28, -16), (12, -12.6), (-4, -14), (8, -17)], HARE_LJUS, 0, skugga=0)

    def huvud(c):
        c.form([(24, -34), (28, -42), (37, -46), (47, -43), (55, -37), (57, -32), (52, -27), (42, -25), (30, -24)], HARE, 1.6, utom=lambda x, y: x < 32)
        c.form([(49, -33), (56.6, -32), (52, -27), (43, -26), (42, -30)], HARE_LJUS, 0, skugga=0)
        c.form([(54.8, -35.6), (58.4, -33.6), (55.8, -31)], "#6b4a3c", 0.7, skugga=0)
        c.dot(44.4, -37.4, 2.5, "#4a2f1c")
        c.dot(44.6, -37.4, 1.6)
        c.dot(45.3, -38.3, 0.7, "#ffffff")

    def ora(dy, f):
        def rita(c):
            q = c.form([(36, -46 + dy), (28, -51 + dy), (15, -53 + dy), (6, -50 + dy), (4, -47.4 + dy), (10, -45 + dy), (22, -43 + dy), (33, -41 + dy)], f, 1.3, skugga=0.12)
            with c.klipp(q):
                c.yta([(0, -58 + dy), (11, -58 + dy), (11, -40 + dy), (0, -40 + dy)], "#33291f")
        return rita

    def svans(c):
        c.form([(-29, -26), (-35, -34), (-41, -33), (-41, -26), (-35, -21)], HARE_LJUS, 1.3, skugga=0.1)
        c.strek([(-30, -27.6), (-35, -34), (-40, -33)], 2.2, "#3a2e25")

    def framben(x, f):
        def rita(c):
            c.lem(x, -21, -2.4, 6.4, 3.6, f, topp=False, skugga=0.1)
            c.form([(x - 2, -3), (x + 3, -3), (x + 6, -0.6), (x + 4, 0), (x - 2, 0)], f, 1.1, skugga=0)
        return rita

    def bakben(x, f):
        def rita(c):
            c.form([(x - 8, -24), (x + 5, -25), (x + 7, -15), (x + 1, -8), (x + 13, -3.4), (x + 14, 0), (x + 4, -0.6), (x - 6, -5), (x - 8, -14)], f, 1.4, skugga=0.12, utom=lambda px, py: py < -20)
        return rita

    d = {"kropp": (None, (0, -24), bak), "fram": ("kropp", (0, -26), fram), "huvud": ("fram", (28, -31), huvud), "ora1": ("huvud", (35, -44), ora(0, HARE)), "ora2": ("huvud", (36, -45), ora(-3, morkare(HARE, 0.2))),
         "svans": ("kropp", (-30, -26), svans),
         "ben1": ("fram", (22, -20), framben(22, HARE)), "ben2": ("fram", (17, -20), framben(17, morkare(HARE, 0.22))),
         "ben3": ("kropp", (-20, -21), bakben(-20, HARE)), "ben4": ("kropp", (-24, -21), bakben(-24, morkare(HARE, 0.22)))}

    def spring(p, t):
        """Harens galopp: utsträckt i luften, sedan bakbenen förbi frambenen, och skjuter ifrån."""
        f = TAU * t
        s = math.cos(f)          # 1 är utsträckt, -1 hopdragen
        p.v["kropp"][0] = 9 * math.sin(f)
        p.v["kropp"][2] = -7 - 7 * max(0, s) + 2 * max(0, -s)
        p.vrid("fram", 5 - 17 * -min(0, s) * -1 - 8 * max(0, s))
        p.vrid("ben1", -66 * s - 6)
        p.vrid("ben2", -58 * s + 6)
        p.vrid("ben3", 68 * s + 8)
        p.vrid("ben4", 60 * s - 4)
        p.vrid("huvud", -8 * math.sin(f) - 4)
        p.vrid("ora1", 8 * math.sin(f + 0.8))
        p.vrid("ora2", 9 * math.sin(f + 0.5) - 3)

    _docka("hare_spring", d, ["svans", "ben4", "ben2", "ora2", "kropp", "fram", "ben3", "ben1", "ora1", "huvud"],
           {"vila": Rorelse(spring, 8, 104), "ga": Rorelse(spring, 8, 104)}, 50, skugga=66)


# ---------------------------------------------------------------------------
# Rådjuret: getter, bock och kid. Sommarpälsen är röd.

RA, RA_MORK, RA_LJUS = "#b2723f", "#7f4e2c", "#ecdcbd"


def _radjurshorn(c):
    for s in (-1, 1):
        c.band([(s * 3.4, -103), (s * 5.4, -112), (s * 4, -121), (s * 6, -128)], 2.2, "#8a6d4e", 0.9)
        c.band([(s * 4.6, -117), (s * 9, -121)], 1.8, "#8a6d4e", 0.8)


def _radjur_rakt():
    """Rådjuret framifrån och bakifrån: smalt, med stora öron åt sidorna, och bakifrån den vita spegeln."""
    def kropp(bak):
        def med(prickar):
            def rita(c):
                q = c.form(par([(0, -75), (7, -74), (12, -67), (12.6, -57), (9, -46), (0, -41)]), RA, 1.7, skugga=0.18)
                with c.klipp(q):
                    if not bak:
                        c.glaze([(-7, -56), (7, -56), (6, -40), (-6, -40)], RA_LJUS, 0.75, 2.5)
                    c.glaze([(-14, -70), (0, -80), (14, -70), (6, -66), (-6, -66)], RA_MORK, 0.4, 3)
                c.kontur(q, 1.6)
                for x, y in ((-7, -67), (-9, -60), (7, -67), (9, -60), (-4, -71), (4, -71)) if prickar else ():
                    c.dot(x, y, 1.6, "#f3ead4", 0.95)
            return rita
        return med

    def bakdel(c):
        c.form(par([(0, -77), (8, -76), (13.6, -68), (14, -56), (10, -47), (0, -44)]), morkare(RA, 0.2), 1.6, skugga=0.16)

    def ben(x, y1, f):
        def rita(c):
            c.lem(x, -54, y1 - 26, 9.4, 5.6, f, topp=False, skugga=0.12)
            c.lem(x, y1 - 27, y1 - 5, 5.4, 3.8, f, topp=False, skugga=0.12)
            c.form([(x - 2.8, y1 - 5.4, 1), (x + 2.8, y1 - 5.4, 1), (x + 3.4, y1, 1), (x, y1 - 1), (x - 3.4, y1, 1)], "#2f2620", 1.0, skugga=0)
        return rita

    def ora(s, dy, inre):
        def rita(c):
            c.form([(s * 4, -100 + dy), (s * 8, -109 + dy), (s * 16, -115 + dy), (s * 19.6, -113 + dy), (s * 17, -104 + dy), (s * 8, -96 + dy)], RA, 1.4, skugga=0.08)
            if inre:
                c.form([(s * 7, -101 + dy), (s * 10.6, -107 + dy), (s * 16.6, -112 + dy), (s * 14.6, -104.6 + dy), (s * 9, -99 + dy)], RA_LJUS, 0, skugga=0)
        return rita

    def hals(c):
        c.form(par([(0, -92), (6, -90), (7.4, -72), (9, -60), (0, -54)]), RA, 1.6, skugga=0.16)

    def huvud(c):
        c.form(par([(0, -105), (6, -103), (8.6, -96), (6.4, -87), (4.6, -80), (0, -77.6)]), RA, 1.6, skugga=0.14)
        c.form(par([(0, -85), (3.6, -84), (4.4, -80.4), (0, -78.4)]), RA_LJUS, 0, skugga=0)
        c.form([(-2.8, -85), (2.8, -85), (1.8, -81.8), (0, -80.8), (-1.8, -81.8)], "#2f2620", 0.7, skugga=0)
        for s in (-1, 1):
            c.dot(s * 5.6, -94, 2.6)
            c.dot(s * 5.6 + 0.7, -95, 0.8, "#ffffff")
            c.strek([(s * 2.8, -97.4), (s * 5.8, -98.4), (s * 8, -96.4)], 0.9, opacity=0.8)

    def nacke(c):
        c.form(par([(0, -107), (6, -105), (8, -98), (6, -88), (8.6, -66), (0, -60)]), RA, 1.6, skugga=0.14)

    def spegel(c):
        c.form(par([(0, -70), (6, -69), (8.4, -61), (5.6, -51), (0, -48)]), "#f3ead4", 1.3, skugga=0.05)
        c.strek([(0, -64), (0.4, -56)], 1.0, opacity=0.5)

    def delar(h):
        b = h < 0
        d = {"kropp": (None, (0, -58), kropp(b)), "bakdel": ("kropp", (0, -60), None if b else bakdel), "huvud": ("kropp", (0, -66), nacke if b else huvud), "hals": ("kropp", (0, -62), None if b else hals)}
        for k, s in (("ora1", -h), ("ora2", h)):
            d[k] = ("huvud", (s * 5, -100 if not b else -102), ora(s, 0 if not b else -2, not b))
        d |= {"horn": ("huvud", (0, -102), None), "spegel": ("kropp", (0, -60), spegel if b else None)}
        for k, x in (("ben1", -6), ("ben2", 6), ("ben3", -8), ("ben4", 8)):
            nara = (k in ("ben1", "ben2")) != b
            d[k] = ("kropp", (h * x, -52), ben(h * x, 0 if nara else -7, RA if nara else morkare(RA, 0.26)))
        return d

    def oron(p, t, a=0.3, b=0.6):
        for k, s, q in (("ora1", -hall(p), a), ("ora2", hall(p), b)):
            p.vrid(k, s * 18 * nyckla(t, (0, 0), (q, 0), (q + 0.05, 1), (q + 0.16, 1), (q + 0.2, 0)))

    def vila(p, t):
        a = nyckla(t, (0, 0), (0.2, 0), (0.28, 1), (0.6, 1), (0.68, 0))
        p.lagg("huvud", 4 * a, 1.6 * a, 0)
        oron(p, t)

    def ata(p, t):
        n = nyckla(t, (0, 1), (0.55, 1), (0.65, 0.12), (0.88, 0.12), (0.98, 1), (1, 1))
        p.lagg("huvud", 1.6 * math.sin(TAU * t * 8) * n, 0, (52 if p.vy == "fram" else 34) * n)
        p.skala("huvud", 1, 1 - 0.2 * n)
        p.skala("hals", 1, 1 - 1.55 * n)        # halsen pekar nedåt framför bringan, med huvudet längst ner
        for k, u in (("ben1", 5), ("ben2", 3)):
            fotrakt(p, k, 0.03 * n, 0, u * n)
        oron(p, t, 0.7, 0.75)

    def lyssna(p, t):
        p.lagg("huvud", 0, 0, -3)
        p.vrid("ora1", hall(p) * 10)
        p.vrid("ora2", -hall(p) * 4)
        p.v["kropp"][2] = 0.4 * math.sin(TAU * t * 3)

    def flyr(p, t):
        p.vrid("ora1", -hall(p) * 24)
        p.vrid("ora2", hall(p) * 24)
        p.skala("spegel", 1.3, 1.15)
    rakt = Rakt({"fram": (delar(1), ["ben3", "ben4", "bakdel", "ben1", "ben2", "kropp", "hals", "ora1", "ora2", "horn", "huvud"]),
                 "bak": (delar(-1), ["ora1", "ora2", "horn", "huvud", "ben1", "ben2", "ben3", "ben4", "kropp", "spegel"])}, (42, 17, -3))
    return rakt, {"ga": gang(0.1, 0.2, 1.4, 1.0, 0, faser=SKRITT, inat=2, nick=1.4, mer=oron), "vila": vila, "ata": ata, "lyssna": lyssna, "spring": sprang(0.3, 17, 0.42, 0.05, mer=flyr)}


def _radjur() -> None:
    def kropp(c):
        q = c.form([(-38, -52), (-39, -64), (-31, -73), (-14, -75), (4, -73), (20, -75), (32, -70), (35, -58), (28, -47), (12, -42), (-6, -42), (-22, -45), (-32, -46)], RA, 1.7, skugga=0.18)
        with c.klipp(q):
            c.glaze([(-40, -70), (-10, -80), (30, -78), (20, -68), (-20, -67)], RA_MORK, 0.4, 3)
            c.glaze([(-30, -44), (0, -47), (24, -46), (20, -36), (-30, -36)], RA_LJUS, 0.75, 2.5)
        c.kontur(q, 1.6)
        c.strek([(18, -68), (13, -58), (15, -48)], 1.0, opacity=0.5)
        c.strek([(-22, -69), (-27, -58), (-24, -49)], 1.0, opacity=0.5)

    def spegel(c):
        """Den vita spegeln där bak. Den syns när de ger sig iväg."""
        c.form([(-35, -68), (-41, -66), (-42.5, -56), (-37, -50), (-33.5, -56)], "#f3ead4", 1.3, skugga=0.05)

    def huvud(c):
        c.form([(18, -70), (30, -84), (36, -96), (43, -102), (52, -102), (60, -95), (67, -90), (68, -85), (62, -82), (52, -84), (46, -84), (40, -72), (34, -58), (22, -54)], RA, 1.6, skugga=0.16, utom=lambda x, y: x < 31 and y > -78)
        c.form([(59, -91), (66.5, -89.4), (67, -85), (60, -83.4), (55, -85.6)], RA_LJUS, 0, skugga=0)
        c.form([(64.4, -92), (68.6, -89.6), (67, -86.6), (64.4, -88)], "#2f2620", 0.7, skugga=0)
        c.dot(52.6, -95, 2.7)
        c.dot(53.4, -96, 0.9, "#ffffff")
        c.strek([(48.6, -97), (52.6, -98.4), (56.6, -96)], 1.0, opacity=0.8)
        c.strek([(62, -84.6), (57, -85)], 0.9, opacity=0.7)

    def ora(dx, f):
        def rita(c):
            c.form([(43 + dx, -101), (35 + dx, -108), (30 + dx, -117), (36 + dx, -118), (44 + dx, -112), (49 + dx, -103)], f, 1.4, skugga=0.08)
            c.form([(43 + dx, -104), (37 + dx, -109), (34 + dx, -115), (40 + dx, -111), (46 + dx, -105)], RA_LJUS, 0, skugga=0)
        return rita

    def horn(c):
        for dx, f in ((3.4, "#5f4a36"), (0, "#8a6d4e")):
            c.band([(47 + dx, -102), (46 + dx, -111), (49 + dx, -120), (47 + dx, -127)], 2.2, f, 0.9)
            c.band([(48 + dx, -115), (54 + dx, -120)], 1.8, f, 0.8)

    def ben(x, f, bak):
        def ovre(c):
            c.form([(x - 9, -60), (x + 9, -60), (x + 7, -44), (x + 3.4, -28), (x - 3.4, -28), (x - 5, -42)] if bak else [(x - 7, -58), (x + 7, -58), (x + 5, -42), (x + 3.2, -28), (x - 3.2, -28), (x - 5, -44)], f, 1.4, skugga=0.1, utom=lambda px, py: py < -47)

        def undre(c):
            c.lem(x, -29, -5, 5.6, 3.6, f, topp=False, skugga=0.12)
            c.form([(x - 2.3, -5.4, 1), (x + 2.3, -5.4, 1), (x + 4, 0, 1), (x - 2, 0, 1)], "#2f2620", 1.0, skugga=0)
        return ovre, undre

    delar = {"kropp": (None, (0, -58), kropp), "spegel": ("kropp", (-37, -60), spegel), "huvud": ("kropp", (24, -65), huvud), "ora1": ("huvud", (44, -101), ora(0, RA)), "ora2": ("huvud", (48, -102), ora(6, morkare(RA, 0.2))), "horn": ("huvud", (47, -101), None)}
    for k, x, bak in (("ben1", 24, 0), ("ben2", 17, 0), ("ben3", -27, 1), ("ben4", -34, 1)):
        o, u = ben(x, RA if k in ("ben1", "ben3") else morkare(RA, 0.26), bak)
        delar[k] = ("kropp", (x, -54), o)
        delar[k + "u"] = (k, (x, -29), u)
    fot = [(k + "u", x, 0) for k, x in (("ben1", 24), ("ben2", 17), ("ben3", -27), ("ben4", -34))]
    steg = djur._gangart(fot, 21, lyft=0.05, gung=0.8, nick=3.0, trav=False)

    def oron(p, t, a=0.3, b=0.6):
        p.vrid("ora1", -16 * nyckla(t, (0, 0), (a, 0), (a + 0.05, 1), (a + 0.16, 1), (a + 0.2, 0)))
        p.vrid("ora2", 14 * nyckla(t, (0, 0), (b, 0), (b + 0.05, 1), (b + 0.16, 1), (b + 0.2, 0)))

    def ga(p, t):
        steg(p, t)
        oron(p, t)

    def vila(p, t):
        p.vrid("huvud", 5 * nyckla(t, (0, 0), (0.2, 0), (0.28, 1), (0.6, 1), (0.68, 0)))
        oron(p, t)

    def ata(p, t):
        """Betar med mulen i gräset. Upp med huvudet ibland, tugga och se sig om."""
        n = nyckla(t, (0, 1), (0.55, 1), (0.65, 0.12), (0.88, 0.12), (0.98, 1), (1, 1))
        p.vrid("kropp", 7 * n)
        p.v["kropp"][2] = 3 * n
        for k in ("ben1", "ben2"):
            p.vrid(k, -7 * n + (15 if k == "ben1" else -10) * n)
        for k in ("ben3", "ben4"):
            p.vrid(k, -7 * n)
        p.lagg("huvud", 98 * n + 3 * math.sin(TAU * t * 8) * n, 3 * n, 5 * n)
        oron(p, t, 0.7, 0.75)

    def lyssna(p, t):
        """Huvudet högt, blicken åt det håll det kom ifrån."""
        p.lagg("huvud", -9, 0, -2)
        p.vrid("ora1", 12)
        p.vrid("ora2", 2)
        p.v["kropp"][2] = 0.4 * math.sin(TAU * t * 3)

    def spring(p, t):
        """Långa språng: iväg med bakbenen, sväva med frambenen vikta, och ner."""
        f = TAU * t
        s = math.cos(f)
        luft = max(0, math.sin(f + 0.9))
        for k, a, b in (("ben1", -46, 0.0), ("ben2", -40, 0.10), ("ben3", 50, 0.0), ("ben4", 44, 0.10)):
            v = a * math.cos(f + b * TAU)
            p.vrid(k, v)
            p.vrid(k + "u", (48 if k in ("ben1", "ben2") else -30) * max(0, -math.cos(f + b * TAU)) + (0 if k in ("ben1", "ben2") else 24 * max(0, s)))
        p.v["kropp"][0] = -8 * math.cos(f + 0.9)
        djur._mark(p, fot, 0)
        p.v["kropp"][2] -= 15 * luft
        p.vrid("huvud", 9 * math.cos(f + 0.9) - 4)
        p.vrid("ora1", -30)
        p.vrid("ora2", -20)
        p.skala("spegel", 1.35, 1.2)

    def prickar(c):
        kropp(c)
        for x, y in ((-28, -66), (-20, -69), (-11, -69), (-2, -68), (8, -69), (-24, -60), (-15, -62), (-5, -61), (4, -62), (12, -62)):
            c.dot(x, y, 1.7, "#f3ead4", 0.95)

    rakt, rorelserna = _radjur_rakt()
    prickar_rakt = {f"{vy}:kropp": rakt.vyer[vy][0]["kropp"][2](True) for vy in rakt.vyer}
    for vy in rakt.vyer:
        d = rakt.vyer[vy][0]
        d["kropp"] = (*d["kropp"][:2], d["kropp"][2](False))
    ga, vila, ata, lyssna, spring = (haller(f, rorelserna[k]) for k, f in (("ga", ga), ("vila", vila), ("ata", ata), ("lyssna", lyssna), ("spring", spring)))

    _docka("radjur", delar, ["ora2", "ben2", "ben2u", "ben4", "ben4u", "spegel", "kropp", "ben1", "ben1u", "ben3", "ben3u", "horn", "ora1", "huvud"],
           {"ga": Rorelse(ga, 14, 70), "vila": Rorelse(vila, 36, fart=8), "ata": Rorelse(ata, 48, fart=8), "lyssna": Rorelse(lyssna, 12, fart=8), "spring": Rorelse(spring, 10, 150)}, 116,
           {"radjur": {}, "radjur_bock": {"horn": horn, "fram:horn": _radjurshorn, "bak:horn": _radjurshorn}, "radjur_kid": {"kropp": prickar} | prickar_rakt}, skugga=84, rakt=rakt)


# ---------------------------------------------------------------------------
# Kråkan, grå och svart

SVART, GRA = "#37322f", "#a9a598"


def _krakhuvud(c, dx=0.0, dy=0.0):
    p = lambda *q: [(x + dx, y + dy) for x, y in q]
    c.form(p((6, -27), (8, -36), (15, -41), (23, -39), (27, -33), (24, -27), (17, -21), (10, -20)), SVART, 1.5, skugga=0.1)
    c.form(p((25, -36.4), (33, -34.4), (38, -31), (33, -30), (25.4, -30)), "#4a443f", 1.2, skugga=0.1)
    c.strek(p((26, -33), (35, -31.6)), 0.8, opacity=0.8)
    c.dot(21 + dx, -34.6 + dy, 1.9, "#e9e0cc")
    c.dot(21.2 + dx, -34.6 + dy, 1.2)
    c.strek(p((12, -38.4), (18, -39.6)), 1.0, "#7b7f8a", 0.7)


def _kraka() -> None:
    def kropp(c):
        c.form([(-20, -15), (-18, -24), (-6, -29), (8, -29), (15, -23), (13, -13), (4, -8), (-10, -9)], GRA, 1.6)
        c.form([(8, -29), (16, -24), (15, -16), (10, -14), (6, -21)], SVART, 0, skugga=0)

    def vinge(c):
        c.form([(7, -25), (-4, -27), (-18, -21), (-31, -12), (-22, -12), (-8, -12), (4, -16)], SVART, 1.5, skugga=0.1)
        for a in ([(-20, -17), (-6, -22)], [(-20, -13.6), (-4, -17)]):
            c.strek(a, 0.9, "#7b7f8a", 0.7)

    def stjart(c):
        c.form([(-15, -19), (-32, -12), (-38, -7), (-34, -5), (-14, -11)], morkare(SVART, 0.1), 1.4, skugga=0.05)

    d = {"kropp": (None, (0, -11), kropp), "ben1": ("kropp", (2, -10), djur._fagelben(2, "#4a443f")), "ben2": ("kropp", (-3, -10), djur._fagelben(-3, "#38332f")),
         "huvud": ("kropp", (9, -25), _krakhuvud), "vinge": ("kropp", (5, -22), vinge), "stjart": ("kropp", (-14, -15), stjart)}

    def vila(p, t):
        """Ser sig om, och kraxar en gång med hela kroppen."""
        k = nyckla(t, (0, 0), (0.6, 0), (0.64, 1), (0.68, 0.2), (0.72, 1), (0.78, 0))
        p.vrid("huvud", nyckla(t, (0, 0), (0.15, 0), (0.18, -12), (0.35, -12), (0.38, 10), (0.52, 10), (0.56, 0)) - 14 * k)
        p.vrid("kropp", 9 * k)
        for b in ("ben1", "ben2"):
            p.vrid(b, -9 * k)
        p.vrid("stjart", -10 * k)

    _docka("kraka", d, ["stjart", "ben2", "kropp", "ben1", "huvud", "vinge"],
           {"ga": Rorelse(djur._fagel_ga(1.8, 34, 5), 8, 24), "vila": Rorelse(vila, 40, fart=8), "ata": Rorelse(djur._hona_pick, 18)}, 42, skugga=40)


def _fagelflykt(namn, kropp, huvud, stjart, vinge, vinge_bort, fot, hojd, skugga, glid=-14):
    """En fågel i flykten, från sidan. Vingen är ritad uppåt och skalas ner genom vingslaget: uppåt, rakt ut och nedåt."""
    d = {"kropp": (None, (0, -20), kropp), "huvud": ("kropp", (12, -22), huvud), "stjart": ("kropp", (-14, -20), stjart), "vinge": ("kropp", fot, vinge), "vinge2": ("kropp", (fot[0] + 3, fot[1] - 1), vinge_bort)}

    def slag(p, t):
        f = TAU * t
        u = math.cos(f)
        # Ner går fort och utsträckt, upp går vingen ihop
        p.skala("vinge", 1.0 - 0.10 * max(0, math.sin(f + math.pi)), 0.16 + 0.84 * u if u > 0 else 0.16 + 0.80 * u)
        p.skala("vinge2", 1.0, 0.10 + 0.78 * u if u > 0 else 0.10 + 0.70 * u)
        p.vrid("vinge", 8 * math.sin(f))
        p.v["kropp"][2] = 3.2 * u
        p.vrid("stjart", 4 * u)

    def segla(p, t):
        p.skala("vinge", 1.06, 0.34 + 0.05 * math.sin(TAU * t))
        p.skala("vinge2", 1.06, 0.40 + 0.05 * math.sin(TAU * t))
        p.vrid("vinge", glid)
        p.vrid("vinge2", glid)

    _docka(namn, d, ["vinge2", "stjart", "kropp", "huvud", "vinge"], {"vila": Rorelse(slag, 8), "flyga": Rorelse(slag, 8), "segla": Rorelse(segla, 8, fart=8)}, hojd, skugga=skugga)


def _kraka_flyger() -> None:
    def kropp(c):
        c.form([(-18, -20), (-10, -27), (4, -28), (15, -25), (17, -19), (8, -13), (-8, -13)], GRA, 1.6)
        c.form([(7, -28), (16, -26), (17, -18), (10, -15), (6, -21)], SVART, 0, skugga=0)
        c.strek([(-8, -14), (-17, -13), (-22, -14)], 1.6, "#4a443f")

    def stjart(c):
        c.form([(-13, -24), (-28, -25), (-37, -22), (-36, -17), (-27, -15), (-13, -17)], morkare(SVART, 0.1), 1.4, skugga=0.05)
        for y in (-21.6, -18.6):
            c.strek([(-34, y), (-18, -20.4)], 0.8, "#7b7f8a", 0.6)

    def vinge(f):
        def rita(c):
            # Fingrade handpennor i spetsen, som en gammal vante
            c.form([(9, -22), (10, -36), (6, -50), (1, -64, 1), (-4, -57, 1), (-9, -65, 1), (-13, -56, 1), (-19, -61, 1), (-20, -50, 1), (-26, -52, 1), (-23, -38), (-17, -27), (-10, -21)], f, 1.5, skugga=0.08)
            for a in ([(-3, -54), (0, -28)], [(-12, -52), (-5, -27)], [(-19, -46), (-9, -26)]):
                c.strek(a, 0.9, "#7b7f8a", 0.6)
        return rita

    _fagelflykt("kraka_flyger", kropp, lambda c: _krakhuvud(c, 5, 6), stjart, vinge(SVART), vinge(morkare(SVART, 0.12)), (0, -23), 40, 40)


# ---------------------------------------------------------------------------
# Ladusvalan


def _svala() -> None:
    BLA, KRAM, RODA = "#33435c", "#f1e6cf", "#a8492f"

    def kropp(c):
        c.form([(-17, -20), (-8, -26), (6, -27), (16, -24), (15, -18), (4, -14), (-9, -16)], KRAM, 1.4, skugga=0.12)
        c.form([(-17, -20.4), (-8, -26), (6, -27), (16, -24), (8, -21), (-6, -20)], BLA, 0, skugga=0)

    def huvud(c):
        c.form([(10, -26), (16, -30), (23, -28), (25, -23), (20, -18), (12, -18)], BLA, 1.3, skugga=0.08)
        c.form([(18, -22.4), (24.4, -22.6), (21, -18), (14, -17.6)], RODA, 0, skugga=0)
        c.form([(24, -25.4), (29.4, -23.4), (24.4, -22)], "#2f2620", 0.9, skugga=0)
        c.dot(20.4, -25.2, 1.3)
        c.dot(20.9, -25.8, 0.5, "#ffffff")

    def stjart(c):
        c.form([(-13, -22), (-26, -24), (-46, -28, 1), (-30, -20.4), (-47, -15, 1), (-27, -16.4), (-13, -17)], BLA, 1.2, skugga=0.05)

    def vinge(f):
        def rita(c):
            c.form([(8, -21), (9, -32), (3, -46), (-9, -60), (-20, -69, 1), (-17, -54), (-13, -42), (-10, -30), (-9, -21)], f, 1.3, skugga=0.08)
            c.strek([(-12, -56), (-3, -38), (1, -25)], 0.9, "#8191ab", 0.7)
        return rita

    _fagelflykt("svala", kropp, huvud, stjart, vinge(BLA), vinge(morkare(BLA, 0.15)), (0, -22), 40, 34, glid=-8)


# ---------------------------------------------------------------------------
# Grodan


def _groda() -> None:
    GRON, MAGE = "#8a8a48", "#e3d9ac"

    def kropp(c):
        q = c.form([(-17, -5), (-15, -12), (-4, -18), (8, -22), (18, -20), (22, -14), (17, -8), (6, -3), (-8, -2)], GRON, 1.5, skugga=0.2)
        with c.klipp(q):
            c.yta([(20, -12), (8, -8), (0, -1), (24, -1)], MAGE, 0.8)
        for x, y in ((-9, -10), (-2, -13), (4, -11), (-4, -7)):
            c.dot(x, y, 1.5, "#565a2c", 0.8)
        c.strek([(-14, -11), (-3, -16), (7, -19)], 1.0, "#cfcf86", 0.7)
        c.strek([(21, -13), (15, -11.6), (11, -13)], 1.0, opacity=0.8)
        c.form(oval(12, -21, 4.2, 4), GRON, 1.2, skugga=0)
        c.dot(12.8, -21.4, 2.2, "#d9b24c")
        c.dot(13.2, -21.4, 1.3)

    def strupe(c):
        c.form([(17, -11), (19, -7), (14, -4), (9, -6), (11, -10)], ljusare(MAGE, 0.2), 1.0, skugga=0)

    def bakben(c):
        c.form([(-15, -4), (-17, -10), (-10, -14), (-1, -10), (1, -5), (-4, -3), (6, -2), (8, 0), (-14, 0)], morkare(GRON, 0.06), 1.4, skugga=0.14)
        c.strek([(-13, -7), (-6, -10)], 1.2, "#565a2c", 0.7)

    def framben(c):
        c.form([(7, -8), (12, -8), (12, -2), (17, 0), (7, 0)], GRON, 1.2, skugga=0.08)

    def langben(c):
        """Bakbenen utsträckta i hoppet."""
        c.form([(-9, -8), (-20, -9), (-31, -5), (-43, -4), (-46, -1), (-33, -1), (-20, -3), (-8, -3)], morkare(GRON, 0.06), 1.4, skugga=0.12)

    d = {"kropp": (None, (0, -8), kropp), "strupe": ("kropp", (13, -9), strupe), "ben1": ("kropp", (9, -6), framben), "ben3": ("kropp", (-7, -6), bakben), "ben4": ("kropp", (-9, -5), langben)}

    def vila(p, t):
        s = max(0, math.sin(TAU * t * 5))
        p.skala("strupe", 1 + 0.35 * s, 1 + 0.4 * s)
        p.skala("ben4", 0.01, 0.01)

    def hopp(p, t):
        a = math.sin(math.pi * t)
        p.v["kropp"][2] = -17 * a
        p.vrid("kropp", -26 * math.cos(math.pi * t))
        stracker = nyckla(t, (0, 0), (0.08, 1), (0.8, 1), (0.95, 0), (1, 0))
        p.skala("ben3", 1 - 0.99 * (stracker > 0.5), 1 - 0.99 * (stracker > 0.5))
        p.skala("ben4", 0.01 + 0.99 * stracker, 0.01 + 0.99 * stracker)
        p.vrid("ben1", -50 * a)
        p.skala("strupe", 0.6, 0.6)

    _docka("groda", d, ["ben4", "kropp", "strupe", "ben1", "ben3"], {"vila": Rorelse(vila, 24, fart=8), "ga": Rorelse(hopp, 7, 60)}, 26, skugga=34)


def bygg(mapp) -> None:
    """Anropas av art/render.py."""
    RIGG.skriv(mapp)


for _rita in (_hare, _hare_spring, _radjur, _kraka, _kraka_flyger, _svala, _groda):
    _rita()
djursnett.radjuren(RIGG)


def ark(ut: Path) -> None:
    """Varje figur i sina rörelser."""
    from PIL import Image
    from people.docka import satt_ihop
    rader = [("hare", "vila", 2), ("hare", "ata", 2), ("hare", "lyssna", 1), ("hare", "tryck", 1), ("hare", "ga", 5), ("hare_spring", "ga", 8), ("radjur", "vila", 1), ("radjur_bock", "lyssna", 1), ("radjur_kid", "vila", 1), ("radjur", "ata", 2),
             ("radjur_bock", "ga", 4), ("radjur", "spring", 8), ("kraka", "vila", 1), ("kraka", "ata", 2), ("kraka", "ga", 3), ("kraka_flyger", "flyga", 8), ("kraka_flyger", "segla", 1), ("svala", "flyga", 6), ("svala", "segla", 1), ("groda", "vila", 1), ("groda", "ga", 5)]
    bilder = []
    RIGG.rendera()
    for figur, ror, n in rader:
        r = RIGG.rorelser[RIGG.figurer[figur].skelett][ror]
        for i in range(n):
            bilder.append(satt_ihop(RIGG, figur, "sida", ror, i * r.bilder // n, zoom=1.5, ram=(230, 215), fot=(105, 190)))
    w, h = bilder[0].size
    im = Image.new("RGBA", (8 * w, (len(bilder) + 7) // 8 * h), "#b3bf7c")
    for k, b in enumerate(bilder):
        im.alpha_composite(b, (k % 8 * w, k // 8 * h))
    im.convert("RGB").save(ut, quality=90)


if __name__ == "__main__":
    ark(Path(__file__).resolve().parent.parent / "out" / "vilt.jpg")
