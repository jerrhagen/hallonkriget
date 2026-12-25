"""
Höns och gäss framifrån och bakifrån. Från sidan står de i djur.py, och färgerna och det de har på sig kommer därifrån.

Framifrån är en höna ett runt bröst med en kam på högkant, bakifrån en stjärt som står rakt upp. Gåsen har huvudet och halsen
var för sig, så att hon kan nå gräset: hals() flyttar huvudet och låter halsen följa med.
"""
from __future__ import annotations

import math

from animals.vyer import TAU, Rakt, fot, hall, haller, par, vanster
from people.docka import Pose
from people.dockstil import Duk, ljusare, morkare, oval, prickigt
from people.rorelser import nyckla

NABB = "#e08a3a"


def _ben(x: float, y0: float, y1: float, farg: str, s=1.0, bak=False):
    def rita(c: Duk):
        c.band([(x, y0), (x, y1 - 1.5)], 2.0 * s, farg, 0.8)
        taar = ((-3.6, 1.0), (0, 1.9), (3.6, 1.0)) if not bak else ((-3.2, -1.6), (0, 1.0), (3.2, -1.6))
        for dx, dy in taar:
            c.band([(x, y1 - 1.8), (x + dx * s, y1 + dy * 0.8)], 1.7 * s, farg, 0.75)
    return rita


def _vagga(U=0.22, lyft=0.34, vagg=5.0, sid=1.4, nick=2.2, hopp=1.2):
    """Tvåbent gång: kroppen vaggar över foten som står, och huvudet stannar kvar och rycker fram."""
    def rita(p: Pose, t: float):
        for k, f0 in (("ben1", 0.0), ("ben2", 0.5)):
            f = TAU * (t + f0)
            fot(p, k, U * math.cos(f), lyft * max(0.0, -math.sin(f)))
        over = math.sin(TAU * t) * vanster(p, "ben1")
        p.lagg("kropp", vagg * over, sid * over, -hopp * abs(math.sin(TAU * t)))
        for k in ("ben1", "ben2"):      # benen står kvar när kroppen vaggar
            p.lagg(k, -vagg * over)
        nicka(p, -vagg * 0.8 * over, 0, hall(p) * nick * math.sin(TAU * t * 2))
        for k, s in (("vinge", -1), ("vinge2", 1)):
            p.lagg(k, s * 3 * math.sin(TAU * t * 2))
    return rita


def nicka(p: Pose, rot: float, dx: float, dy: float):
    """Huvudet dit, och halsen efter om den är för sig."""
    p.lagg("huvud", rot, dx, dy)
    if "hals" not in p.b:
        return
    v = p.v["huvud"]
    lang = p.b["hals"][2] - p.b["huvud"][2]
    ny = lang - v[2]
    p.skala("hals", 1, ny / lang)
    p.vrid("hals", math.degrees(math.atan2(v[1], ny)) if ny > lang * 0.3 else 0)


# ---------------------------------------------------------------------------
# Höna


def _hona_vinge(farg, s, bak=False):
    f = ljusare(farg, 0.2) if farg != "hona_vit" else "#e4dcc8"

    def rita(c: Duk):
        if bak:
            c.form([(s * 5, -27), (s * 12, -25), (s * 15, -18), (s * 11.6, -10.6), (s * 7.6, -13), (s * 5.4, -19)], f, 1.2, skugga=0.2)
            c.strek([(s * 11.6, -20), (s * 10.6, -14)], 0.8, opacity=0.6)
        else:
            c.form([(s * 9.4, -26), (s * 13.6, -22), (s * 14.4, -15), (s * 10.8, -9.6), (s * 9.6, -15)], f, 1.2, skugga=0.2)
    return rita


def _kam(c: Duk):
    c.form([(-2.2, -43.6), (-2.8, -49), (-1.6, -53.6), (0.4, -55), (2.4, -52.4), (2.6, -48), (2.2, -43.6)], "kam", 1.2, skugga=0.1)


def honan_i(farg, bak: bool) -> dict:
    def kropp(c):
        c.form(par([(0, -30), (7.6, -28.4), (12.8, -21.6), (12.6, -13), (6.6, -7.4), (0, -6.4)]), farg, 1.6)
        for x, y in ((-5, -14), (0, -11.6), (5, -14)):
            c.strek([(x - 1.8, y - 1.4), (x, y), (x + 1.8, y - 1.4)], 0.8, opacity=0.55)

    def huvud(c):
        _kam(c)
        c.form(par([(0, -46.4), (4.8, -45), (6.6, -40.6), (5.8, -35), (7.8, -27), (5.4, -20.4), (0, -18.6)]), farg, 1.6)
        for s in (-1, 1):
            c.form([(s * 0.6, -35.4), (s * 3.8, -34.4), (s * 3.4, -28.4), (s * 1.2, -28.6)], "kam", 1.0, skugga=0)
        c.form([(-3.4, -39.4), (0, -42), (3.4, -39.4), (0, -34.4, 1)], "nabb", 1.2, skugga=0.1)
        for s in (-1, 1):
            c.dot(s * 4.4, -41.4, 1.6)
            c.dot(s * 4.4 + 0.5, -42, 0.5, "#ffffff")

    def nacke(c):
        _kam(c)
        c.form(par([(0, -46.4), (4.8, -45), (6.4, -40.6), (5.8, -35), (7.6, -28), (5, -23), (0, -22)]), farg, 1.6)
        c.strek([(-2.6, -34), (-3.4, -28)], 0.8, opacity=0.6)
        c.strek([(2.6, -34), (3.4, -28)], 0.8, opacity=0.6)

    def stjart(c, bakifran=False):
        dy = 0 if bakifran else 4.5
        c.form([(-5, -20 + dy), (-10, -30 + dy), (-13, -38 + dy), (-7.6, -37 + dy), (-5, -42.6 + dy), (-0.6, -38.6 + dy), (4, -43 + dy), (7, -37.4 + dy), (12.6, -38.6 + dy), (10, -30 + dy), (5, -20 + dy)],
               farg if bakifran else morkare("#f1ede2" if farg == "hona_vit" else "#a5673f", 0.2), 1.4)
        for x in (-6.4, 0, 6.4):
            c.strek([(x, -35 + dy), (x * 0.5, -25 + dy)], 0.8, opacity=0.6)

    d = {"kropp": (None, (0, -10), kropp)}
    for k, sida in (("ben1", -1), ("ben2", 1)):
        x = sida * (1 if not bak else -1) * 4.4
        d[k] = ("kropp", (x, -10), _ben(x, -10, 0, "nabb", bak=bak))
    d |= {"stjart": ("kropp", (0, -20), lambda c: stjart(c, bak)), "huvud": ("kropp", (0, -26), nacke if bak else huvud), "hatt": ("huvud", (0, -45), None),
          "vinge": ("kropp", (-9 if not bak else -7, -25), _hona_vinge(farg, -1, bak)), "vinge2": ("kropp", (9 if not bak else 7, -25), _hona_vinge(farg, 1, bak)),
          "verktyg": ("vinge2" if bak else "vinge", (13 if bak else -12, -11), None)}
    return d


def fingerborg(c: Duk):
    c.form([(-9.6, -44, 1), (-7, -58.6), (0, -62), (7, -58.6), (9.6, -44, 1), (0, -42.4)], "#b9bdc0", 1.6, monster=prickigt("#6f7378", 4.2, 0.9))
    c.form([(-11.6, -45), (0, -43.4), (11.6, -45), (11.4, -41.4), (0, -39.4), (-11.4, -41.4)], "#d3d6d8", 1.3, skugga=0.1)
    c.strek([(-4.6, -56), (-5.6, -48)], 1.6, "#ffffff", 0.9)


def honan() -> Rakt:
    return Rakt({"fram": (honan_i("hona_vit", False), ["stjart", "ben2", "ben1", "kropp", "vinge2", "huvud", "hatt", "verktyg", "vinge"]),
                 "bak": (honan_i("hona_vit", True), ["huvud", "hatt", "verktyg", "ben2", "ben1", "kropp", "vinge", "vinge2", "stjart"])}, (32, 13, -1))


def byten(rita, *farger) -> dict:
    """Delarna i en annan färg, som docka() vill ha dem."""
    return {f"{vy}:{k}": v[2] for vy, bak in (("fram", False), ("bak", True)) for k, v in rita(*farger, bak).items() if v[2]}


def honans(ror: dict) -> None:
    def vila(p, t):
        """Tittar åt ena hållet, sedan åt det andra, ryckigt."""
        a = nyckla(t, (0, 0), (0.2, 0), (0.25, -1), (0.45, -1), (0.5, 1), (0.7, 1), (0.75, 0))
        p.lagg("huvud", 6 * a, 0.8 * a, 0)
        for k, s in (("vinge", -1), ("vinge2", 1)):
            p.lagg(k, s * -3 * max(0, math.sin(TAU * t * 2)))

    def pickar(p, t):
        n = nyckla(t, (0, 0), (0.15, 1), (0.25, 0.75), (0.35, 1), (0.45, 0.75), (0.55, 1), (0.75, 0), (1, 0))
        p.lagg("huvud", 0, 0, 17 * n)
        p.skala("huvud", 1, 1 - 0.14 * n)
        p.lagg("stjart", 0, 0, -3 * n)
        p.lagg("kropp", 0, 0, 1.5 * n)

    def sover(p, t):
        vaj = math.sin(TAU * t) + 1.6 * nyckla(t, (0, 0), (0.7, 0), (0.78, 1), (0.84, -0.3), (0.9, 0))
        p.vrid("kropp", 5 * vaj)
        for k in ("ben1", "ben2"):
            p.vrid(k, -5 * vaj)
        p.lagg("huvud", 6 * vaj, 0, 10)

    def kastar(p, t):
        """Vingen upp med ägget, och slungar det."""
        a = nyckla(t, (0, 0.0), (0.3, -1.0), (0.42, -1.0), (0.58, 1.2), (0.8, 0.6), (1, 0))
        p.lagg("kropp", 0, 0, -6 * max(0, a))
        p.lagg("huvud", 0, 0, hall(p) * 2.5 * a)
        k, s = ("vinge", 1) if p.vy == "fram" else ("vinge2", -1)
        p.vrid(k, s * (60 - 95 * a))

    def hotar(p, t):
        """I närstrid: uppburrad, med vingarna ut, och hon trampar."""
        p.lagg("huvud", 2 * math.sin(TAU * t * 2), 0, hall(p) * 3 * nyckla((t * 2) % 1, (0, 0), (0.2, 1), (0.5, 0), (1, 0)))
        for k, d in (("ben1", 0.0), ("ben2", 0.5)):
            p.skala(k, 1, 1 - 0.22 * max(0, math.sin(TAU * (t * 3 + d))))
        for k, s in (("vinge", 1), ("vinge2", -1)):
            p.lagg(k, s * (30 + 13 * math.sin(TAU * t * 4)))

    def nyps(p, t):
        """Slut på ägg: ett skutt på stället med vingarna i vädret, och näbben fram."""
        a, h = nyckla(t, (0, 0.0), (0.3, -0.5), (0.5, 1.0), (0.66, 0.8), (1, 0.0)), hall(p)
        upp = nyckla(t, (0, 0.0), (0.3, 0.0), (0.5, 1.0), (0.75, 0.0), (1, 0.0))
        p.lagg("kropp", 0, 0, -6 * upp + h * 2 * a)
        p.lagg("huvud", 0, 0, (8 if h > 0 else 2) * a)
        for k, s in (("vinge", 1), ("vinge2", -1)):
            p.lagg(k, s * (30 + 55 * upp))

    for k, r in {"ga": _vagga(), "vila": vila, "ata": pickar, "sova": sover, "sla": kastar, "hotar": hotar, "nyps": nyps}.items():
        ror[k].rita = haller(ror[k].rita, r)


# ---------------------------------------------------------------------------
# Gås


def _gas(farg, sadel, topp, vinge, bak: bool) -> dict:
    def kropp(c):
        q = c.form(par([(0, -39), (9, -37), (15.4, -29), (15.6, -19), (9.4, -11), (0, -9)]), farg, 1.7)
        if sadel:
            with c.klipp(q):
                if bak:
                    c.yta([(-18, -42), (18, -42), (17, -26), (0, -22), (-17, -26)], sadel)
                else:
                    c.yta([(-18, -42), (-9, -40), (-11, -26), (-18, -24)], sadel)
                    c.yta([(18, -42), (9, -40), (11, -26), (18, -24)], sadel)
            c.kontur(q, 1.5)
        if not bak:
            for x, y in ((-5, -18), (0, -15), (5, -18)):
                c.strek([(x - 2, y - 1.4), (x, y), (x + 2, y - 1.4)], 0.8, opacity=0.5)

    def hals(c):
        q = c.form(par([(0, -60), (4.6, -58), (4.8, -48), (5.6, -38), (8.4, -29), (5, -23), (0, -21.6)]), farg, 1.6)
        if topp:
            with c.klipp(q):
                c.yta([(-9, -62), (9, -62), (7, -47), (0, -44.6), (-7, -47)], topp)
            c.kontur(q, 1.5)

    def huvud(c):
        c.form(par([(0, -72), (5, -70.6), (7.4, -65), (6.4, -58.6), (3, -55.6), (0, -55)]), topp or farg, 1.6)
        c.form(par([(0, -64.6), (3.4, -63.6), (5.6, -58.6), (4.4, -54.6), (0, -53.4)]), NABB, 1.35, skugga=0.12)
        for s in (-1, 1):
            c.dot(s * 1.5, -60.8, 0.7)
            c.dot(s * 5.2, -65.6, 1.7)
            c.dot(s * 5.2 + 0.6, -66.2, 0.5, "#ffffff")
            c.strek([(s * 3, -69.2), (s * 6.6, -68.6)], 1.2)

    def nacke(c):
        c.form(par([(0, -72), (5, -70.6), (7.2, -65), (6.2, -58.6), (3, -55.6), (0, -55)]), topp or farg, 1.6)

    def stjart(c):
        dy = 0 if bak else -4
        c.form([(-8, -28 + dy), (-7, -37 + dy), (-3, -41 + dy, 1), (0, -39 + dy), (3, -41 + dy, 1), (7, -37 + dy), (8, -28 + dy), (0, -23 + dy)], "#ffffff" if farg != "#a8a092" else ljusare(farg, 0.3), 1.4)
        for x in (-2.6, 2.6):
            c.strek([(x, -37 + dy), (x * 0.8, -30 + dy)], 0.8, opacity=0.5)

    def vingen(s):
        def rita(c):
            if bak:
                c.form([(s * 4, -37), (s * 13, -35), (s * 18, -27), (s * 14.6, -17), (s * 7, -22), (s * 4.6, -29)], vinge, 1.4)
                for a in ([(s * 14, -28), (s * 11.6, -21.6)], [(s * 10, -30), (s * 8, -24.6)]):
                    c.strek(a, 0.8, opacity=0.6)
            else:
                c.form([(s * 11, -36), (s * 16.8, -31), (s * 18.4, -22), (s * 14, -13.4), (s * 11.8, -21)], vinge, 1.4)
                c.strek([(s * 15.4, -28), (s * 14.4, -19)], 0.8, opacity=0.6)
        return rita

    x = 5.2 if not bak else -5.2
    d = {"kropp": (None, (0, -14), kropp), "ben1": ("kropp", (-x, -14), _ben(-x, -14, 0, NABB, 1.4, bak)), "ben2": ("kropp", (x, -14), _ben(x, -14, 0, NABB, 1.4, bak)),
         "stjart": ("kropp", (0, -30), stjart), "hals": ("kropp", (0, -30), hals), "huvud": ("kropp", (0, -58), nacke if bak else huvud), "hatt": ("huvud", (0, -70), None),
         "band": ("hals", (0, -40), None), "rosett": ("kropp", (0, -26), None),
         "vinge": ("kropp", (-12 if not bak else -8, -34), vingen(-1)), "vinge2": ("kropp", (12 if not bak else 8, -34), vingen(1))}
    return d


def _halsduk(bak):
    def rita(c):
        """Stridsgässens halsduk: runt halsen, med snibben på ryggen."""
        if bak:
            c.form([(1, -39, 1), (6, -34), (9.4, -22, 1), (1.6, -20.6, 1), (-1.6, -33), (-3, -39, 1)], "#ffffff", 1.4, skugga=0.12)
        c.form([(-7.4, -45, 1), (0, -42), (7.4, -45, 1), (8, -38, 1), (0, -34), (-8, -38, 1)], "#ffffff", 1.5, skugga=0.12)
    return rita


def _sidenband(bak):
    def rita(c):
        """Paradgåsens sidenband: slät fram och knuten i nacken."""
        c.form([(-7, -43, 1), (0, -40.4), (7, -43, 1), (7.4, -37, 1), (0, -34), (-7.4, -37, 1)], "#ffffff", 1.4, skugga=0.12)
        if bak:
            for s in (-1, 1):
                c.form([(0, -38), (s * 6, -46), (s * 12, -43.6), (s * 11.4, -36.4), (s * 5, -35)], "#ffffff", 1.3, skugga=0.14)
                c.form([(s * 0.6, -37), (s * 6, -28), (s * 5.4, -21, 1), (s * 1, -25)], "#ffffff", 1.2, skugga=0.12)
            c.form(oval(0, -38, 2.8, 3.2), "#ffffff", 1.2, skugga=0.12)
    return rita


def _sassnipa(bak):
    def rita(c):
        VIT, SAS = "#f4efe2", "#8a5a34"
        c.form([(-7, -69), (-6, -72, 1), (6, -72, 1), (7, -69), (0, -67)], VIT, 1.2, skugga=0.2)
        if not bak:
            c.form([(-12, -83.6), (0, -81), (12, -83.6), (10.6, -75), (5, -70.4), (-5, -70.4), (-10.6, -75)], VIT, 1.5, skugga=0.24)
            c.form([(-11, -83.4), (0, -86.6), (11, -83.4), (0, -80.8)], SAS, 1.0, skugga=0.1)
            # Pipen mot oss, med en droppe
            c.form([(-4.6, -84), (0, -82.4), (4.6, -84), (3, -76), (0, -73.6), (-3, -76)], VIT, 1.3, skugga=0.2)
            c.form([(-1.4, -80), (1.4, -80), (1, -75), (-1, -75)], SAS, 0.7, skugga=0)
        else:
            c.form([(-12, -83.6), (0, -81), (12, -83.6), (10.6, -75), (5, -70.4), (-5, -70.4), (-10.6, -75)], VIT, 1.5, skugga=0.24)
            c.form([(-11, -83.4), (0, -86.6), (11, -83.4), (0, -80.8)], SAS, 1.0, skugga=0.1)
            c.band([(0, -84), (0, -78), (0, -73.4)], 2.8, VIT, 1.1)
        c.strek([(-9.6, -77), (0, -74.6), (9.6, -77)], 1.6, "#6f8fb4", spets=False)
    return rita


def _rosett(c: Duk):
    for x in (-3.4, 3.6):
        c.form([(0, -23), (x - 2, -11, 1), (x, -13.6, 1), (x + 2, -11, 1), (2, -23)], "#3f66a0", 1.0, skugga=0.1)
    kant = []
    for i in range(16):
        a, r = TAU * i / 16, 7.6 if i % 2 else 6.2
        kant.append((r * math.cos(a), -25.4 + r * math.sin(a)))
    c.form(kant, "#3f66a0", 1.2, skugga=0.12)
    c.form(oval(0, -25.4, 3.8, 3.8), "#e6bf45", 1.0, skugga=0.1)


def plagg(namn: str, rita) -> dict:
    return {f"{vy}:{namn}": rita(vy == "bak") for vy in ("fram", "bak")}


HALSDUK, SIDENBAND, SASSNIPA, ROSETT = plagg("band", _halsduk), plagg("band", _sidenband), plagg("hatt", _sassnipa), {"fram:rosett": _rosett}


def gasen(farg) -> Rakt:
    sort = (farg, None, None, "#cfc8b8")
    return Rakt({"fram": (_gas(*sort, False), ["stjart", "ben2", "ben1", "kropp", "vinge", "vinge2", "hals", "band", "rosett", "huvud", "hatt"]),
                 "bak": (_gas(*sort, True), ["huvud", "hatt", "hals", "ben2", "ben1", "kropp", "vinge", "vinge2", "stjart", "band"])}, (40, 16, -2))


def gasbyten(farg, sadel, topp, vinge) -> dict:
    return byten(_gas, farg, sadel, topp, vinge)


def gasens(ror: dict) -> None:
    def vila(p, t):
        a = nyckla(t, (0, 0), (0.3, 0), (0.4, 1), (0.6, 1), (0.7, 0))
        nicka(p, 5 * a, 3.4 * a, 0.8 * a)

    def betar(p, t):
        """Halsen ner i gräset. Framifrån hänger den framför bröstet, bakifrån är den borta bakom kroppen."""
        n = nyckla(t, (0, 0), (0.2, 1), (0.8, 1), (1, 0))
        tugg = math.sin(TAU * t * 4)
        nicka(p, 4 * tugg * n, 1.5 * tugg * n, (46 if p.vy == "fram" else 34) * n)
        p.lagg("stjart", 0, 0, -3 * n)

    def vaser(p, t):
        """Halsen fram och vingarna ut."""
        a = nyckla(t, (0, 0.3), (0.25, 0.0), (0.5, 1.0), (0.7, 0.9), (1, 0.3))
        h = hall(p)
        nicka(p, 0, 0, (17 if h > 0 else 9) * a)
        p.skala("huvud", 1 + (0.16 if h > 0 else -0.05) * a, 1 + (0.16 if h > 0 else -0.05) * a)
        p.lagg("kropp", 0, 0, h * 2.5 * a)
        for k in ("ben1", "ben2"):
            p.lagg(k, 0, 0, -h * 2.5 * a)
        slag = 9 * math.sin(TAU * t * 3)
        for k, s in (("vinge", 1), ("vinge2", -1)):
            p.lagg(k, s * (24 + 62 * a + slag))
            p.skala(k, 1, 1 + 0.35 * a)

    def hotar(p, t):
        """Mellan huggen: halsen lågt, vingarna ut, och hon trampar."""
        orm, h = math.sin(TAU * t * 2), hall(p)
        nicka(p, 5 * orm, 2.5 * orm, (10 if h > 0 else 6))
        p.skala("huvud", 1 + (0.09 if h > 0 else -0.03), 1 + (0.09 if h > 0 else -0.03))
        for k, f in (("ben1", 0.0), ("ben2", 0.5)):
            p.skala(k, 1, 1 - 0.2 * max(0, math.sin(TAU * (t * 3 + f))))
        for k, s in (("vinge", 1), ("vinge2", -1)):
            p.lagg(k, s * (58 + 11 * math.sin(TAU * t * 4)))
            p.skala(k, 1, 1.2)

    for k, r in {"ga": _vagga(0.2, 0.3, 6.5, 1.6, 1.6, 0.8), "vila": vila, "ata": betar, "sla": vaser, "hotar": hotar}.items():
        ror[k].rita = haller(ror[k].rita, r)
