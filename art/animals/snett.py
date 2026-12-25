"""
Ekipagen snett framifrån och snett bakifrån, i de vinklar som modell.VINKLAR säger, så att de vrids genom en sväng i stället för att
byta bild mitt i den. Från sidan står de i armedjur.py och maskiner.py, och måtten och färgerna är desamma. Här är varje ekipage en
modell: samma kod ritar alla vinklarna, också rakt framifrån och bakifrån.
"""
from __future__ import annotations

import math

from animals.modell import VINKLAR, Rit, Vinkel, flytta, hall_ihop, hjulben, ritare, rulla, rundad
from animals.vyer import lagg_till_modell
from people.docka import Pose
from people.dockstil import Duk, ljusare, lurv, morkare, oval, randigt, tvarrandigt
from people.rorelser import nyckla

TAU = math.tau
TRA, TRA_MORK = "#b08a5c", "#8a6844"
JARN, KOPPAR, HO = "#5c5f66", "#c27a4a", "#d8bb62"
GUMMI, KLACK = "#3d3a39", "#6d6863"


def _folkvy(sida: float = 30, rakt: float = 60) -> dict:
    """Vilken vy den som sitter eller går där visas i: från sidan upp till så många grader, sedan snett, och rakt framifrån eller bakifrån därefter."""
    return {vy: "sida" if abs(v) < sida else ("f45" if v > 0 else "b45") if abs(v) < rakt else "fram" if v > 0 else "bak" for vy, v in VINKLAR.items()}


# ---------------------------------------------------------------------------
# Traktorn


def traktor(rigg) -> None:
    GRA, MORK, HALV = "#9ba19f", "#6b6f70", 33

    def delar(vy):
        m, rita = Vinkel(vy, HALV), ritare(vy, HALV)

        def huv(r: Rit, c: Duk):
            """Ramen, framaxeln och motorhuven, med grillen och den enda lyktan."""
            r.stang((54, -22, 19), (54, 22, 19), 5, MORK, 1.4)
            r.lada(-22, 50, -9, 9, 22, 36, MORK, 1.5)
            snitt = [(4, rundad(15, 34, 66, 9)), (28, rundad(16.5, 33, 71, 10)), (54, rundad(17, 33, 69, 11)), (67, rundad(16, 34, 62, 12)), (70, rundad(13, 38, 56, 9))]
            r.kropp(snitt, GRA, kant=False)
            # Sidan mot oss: listen och luckan med springorna
            c.strek(r.sida(16.6, [(8, 53), (30, 53), (60, 52)]), 1.0, opacity=0.6)
            c.form(r.sida(16.6, [(15, 38, 1), (15, 48, 1), (37, 49, 1), (37, 39, 1)]), "#7f8584", 1.1, skugga=0.1)
            for x in (20.5, 26, 31.5):
                c.strek(r.sida(16.6, [(x, 41), (x, 46)]), 1.2)
            if r.mot:
                c.form(r.tvars(70, [(-11, 37), (-11.4, 46), (-9, 49.6), (0, 50.4), (9, 49.6), (11.4, 46), (11, 37), (0, 36)]), MORK, 1.2, skugga=0)
                for z in (-7.4, -3.7, 0, 3.7, 7.4):
                    c.strek(r.tvars(70, [(z, 38), (z, 48)]), 1.3 * max(0.6, abs(r.sin)), "#33302e", spets=False)
                c.form(r.rund_tvars(69, 0, 60.5, 7.4), "#7f8584", 1.4, skugga=0)
                c.form(r.rund_tvars(71, 0, 60.5, 5.6), "halmgult_ljus", 1.1, skugga=0)

        def bakstam(r: Rit, c: Duk):
            """Bakaxeln och växellådan, med dragkroken."""
            r.stang((-34, -30, 34), (-34, 30, 34), 8, MORK, 1.5)
            if r.mot:
                return
            r.kropp([(-44, rundad(12, 22, 54, 7, 6)), (-22, rundad(13, 22, 56, 8, 6))], GRA, 1.6)
            c.form(r.rund_tvars(-44.5, 0, 38, 7), "#7f8584", 1.2, skugga=0.1)
            for i in range(6):
                c.dot(*r.p(-44.8, 4.8 * math.cos(TAU * i / 6), 38 + 4.8 * math.sin(TAU * i / 6)), 0.8)
            x, y = r.p(-46, 0, 18)[:2]
            c.band([(x, y - 6), (x, y + 2), (x + 4, y + 6), (x, y + 9), (x - 3.4, y + 6)], 2.4, "#4f4a46", 1.0)

        def ror(r: Rit, c: Duk):
            c.band([r.p(40, -10, 60), r.p(40, -15, 66), r.p(40, -16, 92), r.p(40, -16, 98)], 5, "#4f4a46", 1.2)

        def ratt(r: Rit, c: Duk):
            r.stang((6, 0, 58), (-5, 0, 80), 2.6, "#4f4a46", 1.0)
            ring = [r.p(-6 + 8.6 * math.cos(a) * 0.94, 10 * math.sin(a), 80.5 + 8.6 * math.cos(a) * 0.34) for a in (TAU * i / 22 for i in range(22))]
            c.ink(ring, closed=True, width=4.4, color="blck", opacity=1, amp=0.3)
            c.ink(ring, closed=True, width=2.3, color="#33302e", opacity=1, amp=0.2)

        def skarm(s):
            BAGE = [(-66, 44), (-60, 64), (-47, 73.5), (-34, 76), (-18, 70), (-8, 56), (-5, 38)]

            def f(r: Rit, c: Duk):
                """Stänkskärmen: en båge över hjulet, z från insidan till utsidan."""
                z0, z1 = (20, 43) if s > 0 else (-43, -20)
                LJUS = ljusare(GRA, 0.12)
                r.bage(BAGE, z0, z1, ljusare(LJUS, 0.06), morkare(GRA, 0.35))
                kant = [(x, y) for x, y in BAGE] + [(x * 0.86 - 5, y - 5) for x, y in reversed(BAGE[1:-1])]
                c.form(r.sida(z1, kant), LJUS, 1.4, skugga=0.12)
            return f

        def sate(r: Rit, c: Duk):
            c.form(r.ovan(68, [(-50, -15, 1), (-20, -14), (-20, 14), (-50, 15, 1)]), "#6b513d", 1.4, skugga=0)
            rygg = hall_ihop(r.tvars(-49, rundad(14, 66, 92, 6)) + r.tvars(-53, rundad(14, 68, 94, 6)))
            c.form(rygg, "#5e4634", 1.6)
            if not r.mot:
                c.strek(r.tvars(-53.5, [(-10, 87), (0, 89), (10, 87)]), 1.0, "#8a6a4c", 0.8)

        def rok(r: Rit, c: Duk):
            x, y = r.p(40, -16, 99)[:2]
            c.form(oval(x + 1, y - 7, 6, 5), "#d8d2c6", 1.1, skugga=0.12)
            c.form(oval(x - 1, y - 17, 8, 6.5), "#e0dace", 1.1, skugga=0.12)
            c.form(oval(x - 5, y - 29, 10, 7.5), "#e8e3d8", 1.0, skugga=0.12)

        def dack(x, z, rr, w, n):
            return lambda r, c: r.dack(x, z, rr, w, GUMMI, KLACK, n)
        k = m.p(0, 0, 30)[:2]
        d = {"kropp": (None, k, rita(huv)), "bakstam": ("kropp", k, rita(bakstam)), "ror": ("kropp", k, rita(ror)), "rok": ("kropp", m.p(40, -16, 99)[:2], rita(rok)), "ratt": ("kropp", k, rita(ratt)),
             "sate": ("kropp", k, rita(sate)), "sits": ("kropp", m.p(-32, 0, 72 - 11 * abs(m.sin))[:2], None), "skarm2": ("kropp", k, rita(skarm(1))), "skarm4": ("kropp", k, rita(skarm(-1)))}
        for h, x, z, rr, w, n, bild in (("hjul1", 56, 21, 18, 9, 18, "traktor_framhjul"), ("hjul3", 56, -21, 18, 9, 18, "traktor_framhjul"), ("hjul2", -34, 33, 34, 16, 18, "traktor_bakhjul"), ("hjul4", -34, -33, 34, 16, 18, "traktor_bakhjul")):
            hjulben(d, m, h, x, z + w / 2, rr, bild)
            d["dack" + h[-1]] = (None, m.p(x, z, 0)[:2], rita(dack(x, z, rr, w, n)))
        hj = {q: [f"dack{q}", f"hjul{q}s"] for q in "1234"}
        if m.mot:
            ordning = [*hj["4"], "bakstam", "skarm4", "sate", *hj["3"], "barn1", "ratt", "rok", "ror", "kropp", *hj["2"], "skarm2", *hj["1"]]
        else:
            ordning = [*hj["3"], "rok", "ror", "kropp", *hj["1"], *hj["4"], "skarm4", "ratt", "bakstam", "barn1", "sate", *hj["2"], "skarm2"]
        return d, ordning

    def snurra(p, m, fram, bak):
        for k in ("hjul1", "hjul3"):
            rulla(p, m, k, fram)
        for k in ("hjul2", "hjul4"):
            rulla(p, m, k, bak)

    def bolmar(p: Pose, t: float) -> None:
        q = (t * 3) % 1
        p.skala("rok", 0.55 + 0.55 * q, 0.55 + 0.55 * q)
        p.v["rok"][1], p.v["rok"][2] = -2 * q, -7.5 * q

    def ga(p, t, m):
        snurra(p, m, 240 * t, 120 * t)
        p.v["kropp"][0] = 1.0 * math.sin(TAU * t * 3)
        p.v["kropp"][2] = 1.1 * math.sin(TAU * t * 6)
        bolmar(p, t)

    def vila(p, t, m):
        p.v["kropp"][2] = 0.8 * math.sin(TAU * t * 8)
        bolmar(p, t)

    def sla(p, t, m):
        a = nyckla(t, (0, 0.0), (0.3, -0.5), (0.52, 1.0), (0.66, 0.7), (1, 0.0))
        for k in ("kropp", *(f"{d}{i}" for d in ("hjul", "dack") for i in range(1, 5))):
            flytta(p, m, k, 18 * a)
        snurra(p, m, 60 * a, 30 * a)
        p.v["kropp"][0] = -3 * max(0, a) * m.cos
        p.v["kropp"][2] -= 3 * max(0, a) * abs(m.sin)
        bolmar(p, t)
    lagg_till_modell(rigg, "traktor", HALV, 104, {vy: delar(vy) for vy in VINKLAR}, lambda p, m: snurra(p, m, 0, 0), {"ga": ga, "vila": vila, "sla": sla},
                    {"barn1": _folkvy()}, ("kropp", (-52, -16, 50)), {"traktorn": {}})


# ---------------------------------------------------------------------------
# Trähjul, för vagnarna


def _trahjul(delar: dict, m: Vinkel, rita, k: str, x: float, z: float, r: float, bild: str, w: float = 7) -> list:
    """Ett trähjul med järnskoning. Svaret är platserna i ritordning."""
    d = "dack" + k[-1]

    def dack(q: Rit, c: Duk):
        if z < 0:
            q.stang((x, z + w / 2, r), (x, z + w / 2 + 6, r), 5, JARN, 1.1)
        q.dack(x, z, r, w, TRA_MORK)
        if z > 0:
            q.stang((x, z - w / 2, r), (x, z + w / 2 + 3, r), 5.4, JARN, 1.0)
    delar[d] = (None, m.p(x, z, 0)[:2], rita(dack))
    hjulben(delar, m, k, x, z + w / 2, r, bild)
    return [d, k + "s"]


def _hoppar(p: Pose, t: float) -> None:
    """Hjulen studsar lite på ojämn mark, ett i taget."""
    for k, f in (("1", 0), ("3", .5), ("2", .25), ("4", .75)):
        for d in ("hjul", "dack"):
            p.v[d + k][2] = -0.7 * max(0, math.sin(TAU * (t + f)))


# ---------------------------------------------------------------------------
# Vedkatapulten


def katapult(rigg) -> None:
    HALV, R, NAV, SKED = 27, 20, (14, 74), 76

    def delar(vy, s=1):
        # s är -1 för den spegelvända bilden: folket har bytt sida
        m, rita = Vinkel(vy, HALV), ritare(vy, HALV)

        def stolpe(r: Rit, z):
            r.skaft((-8, z, 28), (NAV[0], z, NAV[1]), 6, TRA)
            r.skaft((36, z, 28), (NAV[0], z, NAV[1]), 6, TRA)
            r.skaft((2, z, 46), (27, z, 46), 4.6, TRA_MORK)

        def ram(r: Rit, c: Duk):
            for x in (32, -38):
                r.stang((x, -26, R), (x, 26, R), 4.4, TRA_MORK, 1.2)
            handtag = lambda: ([r.skaft((-58, z, 27), (-80, z, 46), 4.8, TRA) for z in (-17, 17)], r.skaft((-80, -25, 46), (-80, 25, 46), 5, TRA))  # noqa: E731
            if r.mot:
                handtag()
            r.lada(-60, 52, -20, 20, 21, 32, TRA, 1.6, monster=tvarrandigt("#7a5a38", 5, 0.8, 0.5))
            if not r.mot:
                handtag()
            stolpe(r, -14)

        def narmast(r: Rit, c: Duk):
            """Bocken mot oss, axeln som armen vilar på, repen och skyltarna med tre streck."""
            c.band([r.p(NAV[0], -17, NAV[1]), r.p(NAV[0], 17, NAV[1])], 5.4, JARN, 1.3)
            for y in (40, 43.5):
                c.strek([r.p(4, -13, y), r.p(4, 13, y - 1)], 1.5, "#d9c38a", spets=False)
            stolpe(r, 14)
            c.form(oval(*r.p(NAV[0], 17, NAV[1])[:2], 5.6, 6.2), JARN, 1.4, skugga=0)
            for yta, q in ((r.sida(20.5, [(26, 33, 1), (26, 45, 1), (48, 44, 1), (48, 33, 1)]), [r.sida(20.6, [(x, 35), (x, 42)]) for x in (31, 37, 43)]),
                           (r.tvars(52.5, [(-12, 33, 1), (-12, 46, 1), (12, 47, 1), (12, 33, 1)]) if r.mot else None, [r.tvars(52.6, [(z, 36), (z, 43.4)]) for z in (-6, 0, 6)])):
                if yta:
                    c.form(yta, "#e8dcc0", 1.2, skugga=0.1)
                    for s in q:
                        c.strek(s, 1.2)

        def arm(r: Rit, c: Duk):
            """Ritad rakt upp från axeln. Posen vrider den bakåt och framåt."""
            x, y = r.p(NAV[0], 0, NAV[1])[:2]
            c.skaft((x, y + 12), (x, y - SKED + 14), 6.5, "#c49a62")
            c.form([(x - 10, y - SKED + 16), (x - 13, y - SKED + 5), (x - 9, y - SKED - 2), (x + 9, y - SKED - 2), (x + 13, y - SKED + 5), (x + 10, y - SKED + 16), (x, y - SKED + 20)], TRA_MORK, 1.6)

        def sten(r: Rit, c: Duk):
            x, y = r.p(NAV[0], 0, NAV[1])[:2]
            c.form([(x - 10, y + 14), (x - 11, y + 24), (x - 5, y + 31), (x + 6, y + 31), (x + 11, y + 23), (x + 9, y + 14), (x, y + 11)], "#a29c93", 1.7)
            c.band([(x, y + 8), (x, y + 31)], 2.2, "#d9c38a", 0.9)

        def ved(r: Rit, c: Duk):
            """Vedträet ligger tvärs över skeden, här vid axeln: posen lyfter det dit skeden är."""
            x, y = r.p(NAV[0], 0, NAV[1])[:2]
            dx, dy = -13 * r.sin, 13 * (r.cos * 0.42)
            ned = 6.5
            skal = hall_ihop([(x + s * dx + ned * math.cos(TAU * i / 12) * (0.35 + 0.65 * r.cos), y + s * dy + ned * math.sin(TAU * i / 12)) for s in (-1, 1) for i in range(12)])
            c.form(skal, TRA_MORK, 1.5, monster=randigt("#5a4028", 4, 0.8, 0.5))
            c.form(oval(x + dx, y + dy, ned * (0.35 + 0.65 * r.cos), ned), "#e0bd86", 1.1, skugga=0)
        k, nav = m.p(0, 0, 26)[:2], m.p(NAV[0], 0, NAV[1])[:2]
        d = {"kropp": (None, k, rita(ram)), "narmast": ("kropp", k, rita(narmast)), "arm": ("kropp", nav, rita(arm)), "sten": ("kropp", nav, rita(sten)), "verktyg": ("kropp", nav, rita(ved)),
             "sits1": (None, m.p(-96, 21 * s, 0)[:2], None), "sits2": (None, m.p(-80, -21 * s, 0)[:2], None)}
        plats = {"kropp,sten,arm,verktyg,narmast": (0, 0), "barn1": (-96, 21 * s), "barn2": (-80, -21 * s)}
        for h, x, z in (("hjul1", 32, HALV), ("hjul3", 32, -HALV), ("hjul2", -38, HALV), ("hjul4", -38, -HALV)):
            plats[",".join(_trahjul(d, m, rita, h, x, z, R, "katapult_hjul"))] = (x * 0.3, z)
        return d, m.ordna(plats)

    def armen(p: Pose, m: Vinkel, a: float) -> None:
        """a: 0 vilar bakåt, 1 har slagit till framåt."""
        v, langd = m.riktning(-60 + 104 * a)
        for k in ("arm", "sten"):
            p.vrid(k, v)
            p.skala(k, 1, max(0.16, langd))
        p.v["verktyg"][1] = SKED * langd * math.sin(math.radians(v))
        p.v["verktyg"][2] = -SKED * langd * math.cos(math.radians(v)) - 3

    def grund(p, m, grader=0.0):
        for k in range(1, 5):
            rulla(p, m, f"hjul{k}", grader)
        armen(p, m, 0)

    def ga(p, t, m):
        grund(p, m, 120 * t)
        _hoppar(p, t)
        p.v["kropp"][0] = 0.9 * math.sin(TAU * t)
        armen(p, m, 0.015 * math.sin(TAU * t + 1))

    def vila(p, t, m):
        armen(p, m, 0.006 * math.sin(TAU * t))

    def sla(p, t, m):
        armen(p, m, nyckla(t, (0, 0.0), (0.42, -0.12), (0.56, -0.12), (0.8, 1.0), (0.9, 0.86), (1, 0.96)))
        flytta(p, m, "kropp", -5 * nyckla(t, (0, 0), (0.72, 0), (0.84, 1), (1, 0.15)))

    def ladda(p, t, m):
        armen(p, m, nyckla(t, (0, 0.96), (0.1, 0.96), (0.34, 0.5), (0.42, 0.55), (0.72, 0.0), (0.8, 0.04), (0.88, 0.0)))
        p.v["verktyg"][2] -= 24 * nyckla(t, (0.74, 1.0), (0.94, 0.0))
    lagg_till_modell(rigg, "katapult", HALV, 92, {vy: delar(vy) for vy in VINKLAR}, grund, {"ga": ga, "vila": vila, "sla": sla, "ladda": ladda}, {"barn1": _folkvy(), "barn2": _folkvy()}, ("kropp", (-57, 0, 32)), {"vedkatapulten": {}},
                    {vy: delar(vy, -1) for vy in VINKLAR}, ({"sits1": -12, "sits2": 12}, ["barn1", "kropp", "verktyg", "arm", "hjul2", "hjul1", "barn2"]))


# ---------------------------------------------------------------------------
# Ångpiskan


def angpiska(rigg, mattpiska) -> None:
    HALV, R, NAV, PLAT = 34, 17, (64, 54), "#5f6064"
    piska = rigg.del_("angpiskan_mattpiska", lambda c: mattpiska(c, 46), 60)

    def delar(vy, s=1):
        m, rita = Vinkel(vy, HALV), ritare(vy, HALV)

        def arm(r: Rit, z):
            r.skaft((38, z, 28), (NAV[0], z, NAV[1]), 5.6, TRA_MORK)
            r.skaft((22, z, 30), (NAV[0], z, NAV[1]), 4.4, TRA)

        def ved(r: Rit, c: Duk):
            for x, y in ((-76, 38), (-65, 38), (-70.5, 47)):
                c.form(hall_ihop([r.p(x + 5.4 * math.cos(a), z, y + 5.2 * math.sin(a)) for z in (-19, 19) for a in (TAU * i / 14 for i in range(14))]), "#8a6844", 1.3, skugga=0.15)
                q = r.rund(x, 19, y, 5.3, 14)
                c.form(q, "#e0bd86", 1.1, skugga=0)
                c.ink(r.rund(x, 19, y, 2.5, 12), closed=True, width=0.7, opacity=0.6)

        def ram(r: Rit, c: Duk):
            for x in (26, -62):
                r.stang((x, -33, R), (x, 33, R), 4.4, TRA_MORK, 1.2)

            def handtag():
                for z in (-25, 25):
                    r.skaft((-82, z, 26), (-100, z, 46), 4.8, TRA)
                r.skaft((-100, -31, 46), (-100, 31, 46), 4.8, TRA)
            if r.mot:
                handtag()
            r.lada(-84, 47, -28, 28, 21, 32, TRA, 1.6, monster=tvarrandigt("#7a5a38", 5, 0.8, 0.5))
            if r.mot:
                ved(r, c)
            arm(r, -26)

        def panna(r: Rit, c: Duk):
            """Eldstaden med luckan på glänt, kopparpannan, ventilen och skorstenen."""
            r.lada(-35, 19, -24, 24, 32, 62, PLAT, 1.6)
            if r.mot:
                # Plåten är lagad framtill
                c.form(r.tvars(19.5, [(-9, 38, 1), (-9, 56, 1), (9, 57, 1), (9, 37, 1)]), "#74767a", 1.1, skugga=0.2)
                for z, y in ((-6.4, 53), (6.4, 54), (6.4, 41), (-6.4, 40)):
                    c.dot(*r.p(19.6, z, y)[:2], 1)
            c.form(r.sida(24.4, [(-22, 36, 1), (-22, 55, 1), (2, 55, 1), (2, 36, 1)]), "#2f2620", 1.2, skugga=0)
            c.form(r.sida(24.5, [(-19, 37), (-17, 46), (-12, 41), (-9, 51), (-4, 42), (-1, 46), (0, 37)]), "#e2843a", 0.8, skugga=0)
            c.form(r.sida(24.6, [(-15, 37), (-12, 42), (-8, 39), (-5, 43), (-3, 37)]), "#f2c75a", 0.5, skugga=0)
            c.form([r.p(2, 24.5, 56, 1), r.p(9, 32, 54, 1), r.p(9, 32, 35, 1), r.p(2, 24.5, 35, 1)], "#74767a", 1.1, skugga=0.2)

            def skorsten():
                (x, y), (_x, y1) = r.p(-28, 0, 88)[:2], r.p(-28, 0, 128)[:2]
                c.form([(x - 5, y, 1), (x + 5, y - 2, 1), (x + 5, y1, 1), (x - 5, y1 + 1, 1)], "#7f8488", 1.5, skugga=0.3)
                c.form([(x - 10, y1 - 1, 1), (x + 10, y1 - 2, 1), (x, y1 - 11, 1)], "#6b6f73", 1.3)
                for h in (18, 21):
                    c.strek([(x - 6, y - h), (x + 6, y - h - 1)], 1.2, "#d0a64a", spets=False)
            if r.mot:
                skorsten()
            # Pannan: en kupol på en rund kant
            kant = [r.p(-8 + 33 * math.cos(a), 29 * math.sin(a), 62) for a in (TAU * i / 40 for i in range(40))]
            kupol = r.klot((-8, 0, 68, 33, 29, 31))
            lagst = max(q[1] for q in kant)
            skal = hall_ihop([*kant, *(q for q in kupol if q[1] < lagst - 12)])
            c.form(skal, KOPPAR, 1.8, skugga=0.34)
            framme = [i for i in range(40) if r.djup(33 * math.cos(TAU * i / 40), 29 * math.sin(TAU * i / 40)) > 5]
            for i in framme[::2]:
                a = TAU * i / 40
                c.dot(*r.p(-8 + 33 * math.cos(a), 29 * math.sin(a), 66)[:2], 1.1, "#7a4426")
            rem = sorted((r.p(-8 + 33 * math.cos(TAU * i / 40), 29 * math.sin(TAU * i / 40), 71) for i in framme), key=lambda q: q[0])
            c.band(rem[::3] + [rem[-1]], 2.4, "#a4623a", 0.8)
            x0, y0 = min(q[0] for q in skal), min(q[1] for q in skal)
            c.strek([(x0 + 9, y0 + 27), (x0 + 15, y0 + 11)], 3.0, "#f0c79a", 0.85)
            x, y = r.p(7, 0, 95)[:2]
            c.form([(x - 3, y, 1), (x + 3, y, 1), (x + 2, y - 11, 1), (x - 2, y - 11, 1)], "#d2a546", 1.1)
            c.form(oval(x, y - 13, 4, 2.6), "#d2a546", 1.0, skugga=0)
            if not r.mot:
                skorsten()

        def baktill(r: Rit, c: Duk):
            """Veden och handtaget, som är närmast när den kör ifrån oss."""
            if r.mot:
                return
            ved(r, c)
            for z in (-25, 25):
                r.skaft((-82, z, 26), (-100, z, 46), 4.8, TRA)
            r.skaft((-100, -31, 46), (-100, 31, 46), 4.8, TRA)

        def axel(r: Rit, c: Duk):
            c.band([r.p(NAV[0], -31, NAV[1]), r.p(NAV[0], 31, NAV[1])], 4.6, JARN, 1.3)

        def narmast(r: Rit, c: Duk):
            """Armen mot oss och remmen från svänghjulet."""
            arm(r, 26)
            c.form(r.rund(NAV[0], 31, NAV[1], 4, 12), "#c9a24a", 1.0, skugga=0)
            c.band([r.p(30, 30, 78), r.p(48, 30, 74), r.p(NAV[0], 30, NAV[1] + 4)], 2.0, "#4a3424", 0.8)

        def rok(r: Rit, c: Duk):
            x, y = r.p(-28, 0, 141)[:2]
            c.form(oval(x, y, 9, 7.4), "#f1ece0", 1.1, skugga=0.14)
            c.form(oval(x - 6, y - 12, 11, 8.6), "#f6f2e8", 1.1, skugga=0.14)
        k = m.p(0, 0, 26)[:2]
        d = {"kropp": (None, k, rita(ram)), "panna": ("kropp", k, rita(panna)), "rok": ("kropp", m.p(-28, 0, 141)[:2], rita(rok)), "axel": ("kropp", k, rita(axel)), "narmast": ("kropp", k, rita(narmast)),
             "baktill": ("kropp", k, rita(baktill)), "sits1": (None, m.p(-110, 16 * s, 0)[:2], None), "sits2": ("kropp", m.p(-54, -8 * s, 32)[:2], None)}
        hjulben(d, m, "svang", 30, 29, 64, "angpiskan_svang")
        d["svang"] = ("kropp", *d["svang"][1:])
        for i, z in ((1, -13), (2, -13), (3, 13), (4, 13)):
            x, y = m.p(NAV[0], z, NAV[1])[:2]
            d[f"piska{i}"] = ("kropp", (x, y), piska)
        plats = {"kropp": (-200 if not m.mot else -99, -20), "panna": (-8, 0), "barn1": (-110, 16 * s), "barn2": (-54, -8 * s), "piska1,piska2": (64, -13), "axel": (64, 0), "piska3,piska4": (64, 13), "narmast": (50, 26), "svangs": (30, 29),
                 "baktill": (-75, 0)}
        for h, x, z in (("hjul1", 26, HALV), ("hjul3", 26, -HALV), ("hjul2", -62, HALV), ("hjul4", -62, -HALV)):
            plats[",".join(_trahjul(d, m, rita, h, x, z, R, "angpiskan_hjul"))] = (x, z)
        ordning = ["kropp", *(q for q in m.ordna(plats) if q != "kropp")]
        # Hjulen på andra sidan är bakom ramen
        bortom = [q for h in ("3", "4") for q in (f"dack{h}", f"hjul{h}s")]
        return d, [*(["rok"] if m.mot else []), *bortom, *(q for q in ordning if q not in bortom), *([] if m.mot else ["rok"])]

    def piskar(p, m, t, varv, stort):
        for i, f in ((1, 0), (2, .5), (3, .25), (4, .75)):
            v, langd = m.riktning(360 * (varv * t + f))
            p.vrid(f"piska{i}", v)
            p.skala(f"piska{i}", 1, max(0.1, langd))
        rulla(p, m, "svang", 360 * stort * t)

    def angar(p, t, svaj):
        p.v["kropp"][0] = svaj * math.sin(TAU * t * 2)
        p.v["kropp"][2] = -0.8 * abs(math.sin(TAU * t * 3))
        q = (t * 2) % 1
        p.skala("rok", 0.5 + 0.6 * q, 0.5 + 0.6 * q)
        p.v["rok"][1], p.v["rok"][2] = -5 * q, -10 * q

    def grund(p, m, grader=0.0):
        for k in range(1, 5):
            rulla(p, m, f"hjul{k}", grader)
        piskar(p, m, 0, 0, 0)

    def ga(p, t, m):
        grund(p, m, 120 * t)
        _hoppar(p, t)
        piskar(p, m, t, 0.5, 0.5)
        angar(p, t, 0.7)

    def vila(p, t, m):
        piskar(p, m, t, 0.5, 0.5)
        angar(p, t, 0.4)

    def sla(p, t, m):
        piskar(p, m, t, 2, 2)
        angar(p, t, 1.8)
        a = nyckla(t, (0, 0.0), (0.2, -0.4), (0.45, 1.0), (0.7, 0.8), (1, 0.0))
        for k in ("kropp", *(f"{d}{i}" for d in ("hjul", "dack") for i in range(1, 5))):
            flytta(p, m, k, 13 * a)
    lagg_till_modell(rigg, "angpiskan", HALV, 98, {vy: delar(vy) for vy in VINKLAR}, grund, {"ga": ga, "vila": vila, "sla": sla}, {"barn1": _folkvy(), "barn2": _folkvy()}, ("kropp", (-81, -23, 32)),
                    speglade={vy: delar(vy, -1) for vy in VINKLAR}, speglad_sida=({"sits1": -13}, ["rok", "barn1", "barn2", "kropp", "svang", "hjul2", "hjul1", "piskor"]))


# ---------------------------------------------------------------------------
# Höskrindan


def skrinda(rigg, blomma) -> None:
    BRUN, MAN, LADER = "#85583c", "#3a2c24", "#4a3020"
    HALV, R, HX, VX = 41, 23, 80, -78           # hästens och skrindans mitt, som från sidan
    BEN = {"ben1": (40, 11), "ben2": (32, -11), "ben3": (-40, 13), "ben4": (-47, -13)}

    def hasten(vy):
        m, rita = Vinkel(vy, HALV), ritare(vy, HALV, (HX, 0))

        def synlig_ring(r: Rit, x, rz, ry, y, lut=0.0) -> list:
            """Den del av en rem runt kroppen som vi ser, från vänster till höger."""
            ut = []
            for i in range(48):
                a = TAU * i / 48
                if math.cos(a) * r.cos * ry + math.sin(a) * 0.42 * rz > 0:
                    ut.append((a, r.p(x + lut * math.sin(a), rz * math.cos(a), y + ry * math.sin(a))))
            # Börja där ringen kommer fram, så att bandet hänger ihop
            start = max(range(len(ut)), key=lambda k: (ut[k][0] - ut[k - 1][0]) % TAU)
            return [q for _a, q in ut[start:] + ut[:start]]

        def kropp(r: Rit, c: Duk):
            # Bogen, buken och länden
            skal = r.klot((HX + 33, 0, 91, 18, 18.5, 27), (HX, 0, 87, 30, 20, 24), (HX - 33, 0, 92, 21, 21, 26))
            c.form(skal, BRUN, 1.9, skugga=0.3)
            if r.cos > 0.3:
                c.strek(r.sida(20, [(HX - 38, 104), (HX - 44, 90), (HX - 40, 78)]), 1.0, opacity=0.45)
                c.strek(r.sida(19, [(HX + 28, 104), (HX + 34, 90), (HX + 30, 78)]), 1.0, opacity=0.45)
            if not r.mot and r.cos < 0.6:
                c.strek([r.p(HX - 54, 0, 108), r.p(HX - 55, 0, 82)], 1.0, opacity=0.45)
            if r.mot and r.cos < 0.6:
                c.strek([r.p(HX + 51, 0, 82), r.p(HX + 50, 0, 70)], 1.0, opacity=0.45)
            # Selen: gjorden, draglinan längs sidan och bågen med bjällror
            c.band(synlig_ring(r, HX - 4, 20.6, 24.6, 87)[::3], 4.0, LADER, 1.1)
            c.band([r.p(HX - 52, 16, 96), r.p(HX - 30, 21, 93), r.p(HX - 4, 21, 90), r.p(HX + 22, 20.4, 88), r.p(HX + 46, 13, 86)], 3.2, LADER, 1.0)
            if not r.mot:
                c.band([r.p(HX - 45, z, y) for z, y in ((20, 92), (15, 107), (6, 114), (-6, 114), (-15, 107), (-20, 92))], 2.8, LADER, 0.9)
            c.band([r.p(HX - 6, z, y) for z, y in ((11, 108), (7, 116), (0, 119), (-7, 116), (-11, 108))], 2.6, LADER, 0.9)
            for z, y in ((7, 116), (0, 119.4), (-7, 116)):
                c.form(oval(*r.p(HX - 6, z, y)[:2], 2.9, 2.9), "#d2a546", 0.9, skugga=0)

        def bogtra(r: Rit, c: Duk):
            """Bogträet ligger runt halsens fot, lutat bakåt upptill."""
            q = [r.p(HX + 39 - 7 * math.sin(a), 15.6 * math.cos(a), 94 + 21 * math.sin(a)) for a in (TAU * i / 26 for i in range(26))]
            c.ink(q, closed=True, width=8.6, color="blck", opacity=1, amp=0.4)
            c.ink(q, closed=True, width=5.6, color="#8a5a34", opacity=1, amp=0.3)

        def huvud(r: Rit, c: Duk):
            hals = r.klot((HX + 34, 0, 98, 13, 11.5, 17), (HX + 55, 0, 136, 11, 8, 12))

            def man():
                kam = [r.p(HX + x, z, y) for x, z, y in ((62, 0, 155), (47, 0, 150), (33, 0, 134), (22, 0, 110))]
                ner = [r.p(HX + x, s * z, y) for s in ((1,) if r.mot or r.cos > 0.3 else (1, -1)) for x, z, y in ((27, 10, 100), (38, 11, 117), (48, 9.4, 131), (58, 8.6, 142))]
                c.form(lurv(hall_ihop(kam + ner) if not r.mot and r.cos < 0.3 else [*kam, *ner], 3.6, c.rng, tat=5, ner=0.8), MAN, 1.4, skugga=0.1)
            c.form(hals, BRUN, 1.8, skugga=0.26)
            if r.mot or r.cos > 0.5:
                man()
            mule = lambda: c.form(r.klot((HX + 84, 0, 111.5, 7, 7.2, 7.6)), "#c9a08a", 1.3, skugga=0.1)  # noqa: E731
            if not r.mot and r.cos <= 0.5:
                mule()
            skalle = r.klot((HX + 64, 0, 141, 10.5, 8.8, 11), (HX + 82, 0, 114, 7.4, 6.6, 8.4))
            c.form(skalle, BRUN, 1.9, skugga=0.2)
            if not r.mot and r.cos <= 0.5:
                man()
            ser_pannan = r.sin * 0.85 + 0.21 > 0
            if ser_pannan:
                with c.klipp(skalle):
                    c.yta([r.p(HX + x, z, y) for x, z, y in ((72, 3.4, 150), (76, 2.6, 138), (83, 2.2, 126), (89, 3.6, 116), (89, -3.6, 116), (83, -2.2, 126), (76, -2.6, 138), (72, -3.4, 150))], "#f1e9da")
                c.kontur(skalle, 1.6)
            if r.mot or r.cos > 0.5:
                mule()
            for s in (1, -1):
                # Ögat, näsborren och tränset på var sida: den bortre syns bara framifrån
                if s < 0 and r.sin * 0.5 - r.cos * 0.86 < 0.1:
                    continue
                kant = max(0.45, min(1.0, r.sin * 0.5 + s * r.cos * 0.86 + 0.25))
                x, y = r.p(HX + 68, s * 8.2, 137)[:2]
                if s * r.cos * 0.86 + r.sin * 0.5 > -0.1:
                    c.form(oval(x, y, 2.9 * kant, 3.2), "#ffffff", 0.9, skugga=0)
                    c.dot(x + 0.5 * r.cos, y + 0.4, 1.8)
                    c.strek([(x - 4 * kant, y - 3), (x, y - 5), (x + 3.6 * kant, y - 2.6)], 1.4)
                    c.dot(*r.p(HX + 90, s * 3.6, 113.4)[:2], 1.5)
                c.band([r.p(HX + 60, s * 8.8, 147), r.p(HX + 69, s * 8.6, 123), r.p(HX + 74, s * 7.4, 111)], 2.3, LADER, 0.9)
            if r.mot or r.cos > 0.5:
                grimma = [r.p(HX + 69, 8.6, 122), r.p(HX + 78, 7.2, 121), r.p(HX + 86, 0, 121)] + ([r.p(HX + 78, -7.2, 121)] if r.mot and r.cos < 0.6 else [])
                c.band(grimma, 2.3, LADER, 0.9)
                c.strek([r.p(HX + 88, -2, 106.6), r.p(HX + 86, 4, 106.4), r.p(HX + 78, 7, 109)], 1.0)
            # Luggen under hatten
            if r.mot:
                c.form(lurv([r.p(HX + x, z, y) for x, z, y in ((68, 6, 153), (68, -6, 153), (74, -3.4, 144), (77, 0, 139), (74, 3.4, 144))], 2.8, c.rng, tat=4, ner=0.9), MAN, 1.1, skugga=0.1)

        def hatt(r: Rit, c: Duk):
            def ora(s):
                (x, y), (x1, y1) = r.p(HX + 58, s * 8.5, 152)[:2], r.p(HX + 57, s * 13, 167)[:2]
                c.form([(x - 4.6, y), (x1, y1, 1), (x + 4.6, y)], BRUN, 1.3)
            ora(-1)
            bratte = [r.p(HX + 63 + 20 * math.cos(a), 19 * math.sin(a), 150.5 - 3 * math.cos(a) ** 2) for a in (TAU * i / 26 for i in range(26))]
            c.form(hall_ihop(bratte + [(x, y + 2) for x, y in bratte]), "halmgult", 1.5, monster=randigt("#a27a2c", 4.2, 0.7, 0.6), skugga=0.18)
            nere = [r.p(HX + 63 + 9.8 * math.cos(a), 9.6 * math.sin(a), 151) for a in (TAU * i / 20 for i in range(20))]
            c.form(hall_ihop(nere + r.klot((HX + 63, 0, 160, 8.8, 8.8, 8))), "halmgult", 1.5, monster=tvarrandigt("#a27a2c", 3.4, 0.7, 0.6), skugga=0.2)
            band = sorted((r.p(HX + 63 + 9.8 * math.cos(a), 9.6 * math.sin(a), 154) for a in (TAU * i / 20 for i in range(20)) if r.djup(math.cos(a), math.sin(a)) > 0), key=lambda q: q[0])
            c.band([band[0], band[len(band) // 2], band[-1]], 3.2, "#3f66a0", 0.9)
            ora(1)

        def svans(r: Rit, c: Duk):
            x, y = r.p(HX - 53, 0, 104)[:2]
            u = -5 * r.cos
            c.form(lurv([(x - 4, y - 1), (x + 4, y - 1), (x + 7 + u, y + 20), (x + 6 + 1.6 * u, y + 46), (x + 1 + 1.6 * u, y + 60), (x - 4 + 1.6 * u, y + 60), (x - 7 + 1.6 * u, y + 42), (x - 6 + u, y + 18)], 3.2, c.rng, tat=5, ner=0.9), MAN, 1.5, skugga=0.12)

        def skakel(s):
            return lambda r, c: c.band([r.p(-6, s * 30, 40), r.p(HX - 34, s * 26, 52), r.p(HX + 38, s * 24, 66)], 4.4, TRA, 1.2)

        def tom(s):
            """En töm mellan kuskens händer och betslet."""
            return lambda r, c: c.strek([r.p(VX + 88, s * 6, 112), r.p(HX - 20, s * 9, 119), r.p(HX + 30, s * 11, 122), r.p(HX + 73, s * 7.4, 112)], 1.7, LADER, spets=False)
        k, h = m.p(HX, 0, 80)[:2], m.p(HX + 34, 0, 98)[:2]
        d = {"hast": (None, k, rita(kropp)), "bogtra": ("hast", k, rita(bogtra)), "huvud": ("hast", h, rita(huvud)), "hatt": ("huvud", m.p(HX + 62, 0, 152)[:2], rita(hatt)), "svans": ("hast", m.p(HX - 52, 0, 102)[:2], rita(svans)),
             "tom": ("hast", k, rita(tom(1))), "tom2": ("hast", k, rita(tom(-1))), "skakel": ("hast", k, rita(skakel(1))), "skakel2": ("hast", k, rita(skakel(-1)))}
        for b, (x, z) in BEN.items():
            sx = {"ben1": 40, "ben2": 30, "ben3": -40, "ben4": -49}[b]
            d[b] = ("hast", m.p(HX + x, z, 78)[:2], (f"hoskrindan_{b}", -sx, 78))
            d[b + "u"] = (b, m.p(HX + x, z, 38)[:2], (f"hoskrindan_{b}u", -sx, 38))
        ben = lambda *n: [q for b in sorted(n, key=lambda b: m.djup(*BEN[b])) for q in (b, b + "u")]  # noqa: E731
        if m.mot and m.cos > 0.3:
            ordning = ["svans", "skakel2", *ben("ben2", "ben4"), "hast", *ben("ben1", "ben3"), "tom2", "bogtra", "skakel", "huvud", "hatt", "tom"]
        elif m.mot:
            ordning = ["svans", "skakel2", *ben("ben3", "ben4", "ben1", "ben2"), "hast", "skakel", "tom2", "tom", "bogtra", "huvud", "hatt"]
        else:
            ordning = ["bogtra", "huvud", "hatt", "skakel2", *(ben("ben2", "ben4") if m.cos > 0.3 else ben(*BEN)), "hast", *(ben("ben1", "ben3") if m.cos > 0.3 else []), "svans", "skakel", "tom2", "tom"]
        return d, ordning

    def vagnen(vy, s=1):
        m, rita = Vinkel(vy, HALV), ritare(vy, HALV, (VX, 0))
        spjala, reling = "#b9a27e", "#c4ad88"

        def flak(r: Rit, c: Duk):
            for x in (52, -50):
                r.stang((VX + x, -40, R), (VX + x, 40, R), 5, TRA_MORK, 1.3)
            r.lada(VX - 74, VX + 76, -38, 38, 37, 47, TRA_MORK, 1.7, monster=tvarrandigt("#5a4028", 4, 0.8, 0.5))
            if not r.mot:
                # Bakljuset är en röd trasa, som på alla lass
                c.form([r.p(VX - 75, 19, 40, 1), r.p(VX - 75, 30, 40, 1), r.p(VX - 75, 29, 23, 1), r.p(VX - 75, 24.6, 27, 1), r.p(VX - 75, 20, 22, 1)], "#b8402f", 1.2)

        def hack(nara):
            def f(r: Rit, c: Duk):
                """Häcken lutar utåt. Långsidan och gaveln mot oss för sig, och de andra två bakom höet."""
                s, g = (1, 1 if r.mot else -1) if nara else (-1, -1 if r.mot else 1)

                def gavel():
                    for z in (-13, 13):
                        r.skaft((VX + g * 74, z, 44), (VX + g * 81, z * 1.3, 86), 4.0, spjala)
                    r.skaft((VX + g * 82, -50, 85), (VX + g * 82, 50, 85), 4.6, reling)
                    r.skaft((VX + g * 78, -45, 64), (VX + g * 78, 45, 64), 4.0, reling)

                def lang():
                    for x in range(-62, 70, 22):
                        r.skaft((VX + x, s * 39, 44), (VX + x * 1.08, s * 50, 86), 4.0, spjala)
                    r.skaft((VX - 82, s * 50, 84), (VX + 84, s * 50, 86), 4.6, reling)
                    r.skaft((VX - 76, s * 45, 64), (VX + 78, s * 45, 65), 4.0, reling)
                for q in ((gavel, lang) if (r.cos > abs(r.sin)) == nara else (lang, gavel)):
                    q()
            return f

        def ho(r: Rit, c: Duk, topp: float, bort: float, ton: float):
            """Höet, från djupet bort och närmare. Den bortre halvan är högre, och pojkarna sitter emellan."""
            horn = [(x, z) for x in range(-74, 75, 6) for z in range(-38, 39, 4) if r.djup(x, z) >= bort]
            ytter = hall_ihop([(x, z) for x, z in horn])
            h = (topp - 44) / 2
            skal = r.klot(*((VX + x, z, 44 + h + 3 * math.sin(x * 0.13 + z * 0.09), 9, 8, h) for x, z in ytter))
            glest = skal[::2]
            c.form(lurv(glest, 4.4, c.rng, tat=5, ner=0.3), ljusare(HO, ton) if ton else HO, 1.6, skugga=0.2)
            x0, x1, y0, y1 = min(q[0] for q in skal), max(q[0] for q in skal), min(q[1] for q in skal), max(q[1] for q in skal)
            with c.klipp(skal):
                for _ in range(46):
                    x, y, v = c.rng.uniform(x0, x1), c.rng.uniform(y0 + 5, y1), c.rng.uniform(-.7, .7)
                    c.strek([(x, y), (x + 9 * math.cos(v), y + 9 * math.sin(v) - 2)], 0.8, "#8f7430", 0.75)
            for u, w, f in ((0.24, 0.24, "#5b7fb8"), (0.6, 0.2, "#f7f1e2"), (0.8, 0.42, "#c8405a")):
                blomma(c, x0 + u * (x1 - x0), y0 + w * (y1 - y0), f, 1.9)
        k = m.p(VX, 0, 42)[:2]
        d = {"vagn": (None, k, rita(flak)), "ho_bak": ("vagn", k, rita(lambda r, c: ho(r, c, 104, -999, 0.12))), "ho_fram": ("vagn", k, rita(lambda r, c: ho(r, c, 88, 4 if r.cos > 0.6 else 14, 0))),
             "hack_bort": ("vagn", k, rita(hack(False))), "hack": ("vagn", k, rita(hack(True))),
             "sits1": ("vagn", m.p(VX - 38, 12 * s, 56)[:2], None), "sits2": ("vagn", m.p(VX + 14, -12 * s, 56)[:2], None), "sits3": ("vagn", m.p(VX + 62, 0, 86)[:2], None)}
        plats = {}
        for q, x, z in (("hjul1", 52, HALV), ("hjul3", 52, -HALV), ("hjul2", -50, HALV), ("hjul4", -50, -HALV)):
            plats[q] = _trahjul(d, m, rita, q, VX + x, z, R, "hoskrindan_hjul")
        pojkar = ["barn2", "barn1"] if m.djup(-38, 12 * s) > m.djup(14, -12 * s) else ["barn1", "barn2"]
        bort = [q for w in sorted(("hjul3", "hjul4"), key=lambda w: m.djup(52 if w == "hjul3" else -50, 0)) for q in plats[w]]
        nara = [q for w in sorted(("hjul1", "hjul2"), key=lambda w: m.djup(52 if w == "hjul1" else -50, 0)) for q in plats[w]]
        # Framifrån är också de bortre hjulen framför flaket
        hjulen = ([], [*bort, *nara]) if m.cos < 0.3 else (bort, nara)
        return d, [*hjulen[0], "vagn", "hack_bort", "ho_bak", *([] if m.mot else ["barn3"]), *pojkar, "ho_fram", "hack", *hjulen[1], *(["barn3"] if m.mot else [])]

    def delar(vy, s=1):
        (hd, ho_), (vd, vo) = hasten(vy), vagnen(vy, s)
        return {**vd, **hd}, [*vo, *ho_] if Vinkel(vy, HALV).mot else [*ho_, *vo]

    def ben(p, m, k, alfa, beta):
        """Lårets vridning och knäets, som från sidan."""
        v1, l1 = m.riktning(alfa)
        v2, l2 = m.riktning(alfa + beta)
        p.vrid(k, v1)
        p.skala(k, 1, l1)
        p.vrid(k + "u", v2 - v1)
        p.skala(k + "u", 1, l2 / l1)
        return 40 * math.cos(math.radians(alfa)) + 38 * math.cos(math.radians(alfa + beta))

    def grund(p, m, grader=0.0):
        for k in range(1, 5):
            rulla(p, m, f"hjul{k}", grader)

    def ga(p, t, m):
        grund(p, m, 90 * t)
        hojd = []
        for k, f0 in {"ben3": 0, "ben1": 0.25, "ben4": 0.5, "ben2": 0.75}.items():
            f = TAU * (t + f0)
            hojd.append(ben(p, m, k, -21 * math.cos(f), (38 if k in ("ben1", "ben2") else 28) * max(0, -math.sin(f))))
        p.v["hast"][2] = 78 - max(hojd)
        p.v["hast"][0] = 0.8 * math.sin(TAU * t * 2) * m.cos + 0.9 * math.sin(TAU * (t + 0.25)) * abs(m.sin)
        p.vrid("huvud", 4 * math.sin(TAU * t * 2 + 1) * m.cos)
        p.v["huvud"][2] = 1.8 * math.sin(TAU * t * 2 + 1) * abs(m.sin)
        p.vrid("hatt", 3 * math.sin(TAU * t * 2 + 2))
        p.vrid("svans", 7 * math.sin(TAU * t * 2))
        p.v["vagn"][0] = 0.9 * math.sin(TAU * t * 2 + 0.6)
        p.v["vagn"][2] = -0.9 * abs(math.sin(TAU * t * 2))
        _hoppar(p, t)

    def vila(p, t, m):
        titt = nyckla(t, (0, 0), (0.3, 0), (0.4, 1), (0.62, 1), (0.72, 0))
        p.vrid("huvud", (9 * m.cos + 4 * abs(m.sin)) * titt)
        p.v["huvud"][2] = 3 * titt * abs(m.sin)
        p.vrid("hatt", 3 * titt)
        p.vrid("svans", 11 * max(0, math.sin(TAU * t * 3)))
        ben(p, m, "ben4", -9, 20)

    def sla(p, t, m):
        small = nyckla(t, (0, 0.0), (0.56, 0.0), (0.66, 1.0), (1, 0.0))
        p.v["vagn"][0] = -1.8 * small * m.cos
        p.v["vagn"][2] = -2 * small * abs(m.sin)
        p.vrid("huvud", -8 * small * m.cos)
        p.v["huvud"][2] = -4 * small * abs(m.sin)
        p.vrid("hatt", -10 * small)
        p.vrid("svans", 16 * small)
    folk = {"barn1": _folkvy(), "barn2": _folkvy(), "barn3": _folkvy()}
    lagg_till_modell(rigg, "hoskrindan", HALV, 118, {vy: delar(vy) for vy in VINKLAR}, grund, {"ga": ga, "vila": vila, "sla": sla}, folk, ("vagn", (VX - 74, -34, 47)),
                    speglade={vy: delar(vy, -1) for vy in VINKLAR})


# ---------------------------------------------------------------------------
# Cykelkåren


def cykel(rigg) -> None:
    R, KROM, STAL = 25, "#c9ccd0", "#8d9096"
    HALV, NAV, NAV2, VEV, SADEL = 0, (-38, 25), (42, 25), (-3, 27), (-17, 77)

    def delar(vy, farg, dam):
        m, rita = Vinkel(vy, HALV), ritare(vy, HALV)

        def ringen(nav):
            def f(r: Rit, c: Duk):
                """Däcket. Ekrarna läggs på av hjulet som snurrar."""
                for z, bredd, ton in ((-1.6, 4.6, "blck"), (1.6, 4.6, "blck")):
                    c.ink(r.rund(nav[0], z, nav[1], R - 2, 34), closed=True, width=bredd, color=ton, opacity=1, amp=0.3)
            return f

        def skarm(r: Rit, c: Duk, nav, a0, a1):
            rad = [(nav[0] - (R + 2.6) * math.cos(a0 + (a1 - a0) * i / 7), nav[1] + (R + 2.6) * math.sin(a0 + (a1 - a0) * i / 7)) for i in range(8)]
            r.bage(rad, -3.4, 3.4, farg, morkare(farg, 0.3), 1.1)

        def ram(r: Rit, c: Duk):
            rad = 3.8
            for z in (-4.4, 4.4):
                r.stang((*_xz(NAV, z),), (-14, z * 0.5, 66), 2.4, farg, 1.0)
                r.stang((*_xz(NAV, z),), (*_xz(VEV, z * 0.6),), 2.4, farg, 1.0)
            skarm(r, c, NAV, -0.12, 2.4)
            r.stang((VEV[0], 0, VEV[1]), (-17, 0, 74), rad, farg, 1.1)
            r.stang((29, 0, 58), (VEV[0], 0, VEV[1]), rad, farg, 1.1)
            if dam:
                c.band([r.p(28, 0, 66), r.p(12, 0, 56), r.p(-8, 0, 46)], rad, farg, 1.1)
                for z in (-4.6, 4.6):
                    if z < 0 and r.cos > 0.3:
                        continue
                    for i in range(6):
                        a = 0.05 + i * .36
                        c.strek([r.p(NAV[0] - (R + 1) * math.cos(a), z, NAV[1] + (R + 1) * math.sin(a)), r.p(NAV[0] - 4 * math.cos(a), z, NAV[1] + 4 * math.sin(a))], 0.7, "#b8402f", 0.9)
            else:
                r.stang((28, 0, 66), (-13, 0, 65), rad, farg, 1.1)
            c.form(r.sida(4, [(-34, 30), (-6, 35), (6, 30), (4, 21), (-32, 21.4)]), ljusare(farg, 0.16), 1.2, skugga=0.2)
            # Pakethållaren med psalmboken, och reflexen på skärmen
            for z in (-6, 6):
                r.stang((-52, z, 57), (*_xz(NAV, z),), 1.6, STAL, 0.8)
                r.stang((-58, z, 58), (-18, z, 60), 2.2, STAL, 0.9)
            r.stang((-58, -6, 58), (-58, 6, 58), 2.2, STAL, 0.9)
            r.lada(-52, -32, -7.4, 7.4, 60.5, 68, "#2f2a2c", 1.1, tak=0.1)
            c.strek(r.sida(7.6, [(-52, 62), (-32, 63)]), 1.4, "#c9a24a", spets=False)
            if not r.mot:
                c.strek(r.tvars(-52.2, [(-7, 62), (7, 62)]), 1.4, "#c9a24a", spets=False)
                c.form(r.rund_tvars(-64.6, 0, 37, 2.6, n=12), "#c8372c", 1.0, skugga=0)
            c.form(r.klot((-23, 0, 77, 6.5, 8.6, 3.6), (-9, 0, 77, 4, 3, 2.6)), "#6b4630", 1.4, skugga=0.2)

        def styre(r: Rit, c: Duk):
            """Framgaffeln med skärmen, styret, lyktan och ringklockan."""
            skarm(r, c, NAV2, 0.35, 2.75)
            for z in (-4.4, 4.4):
                if z < 0 and r.cos > 0.5:
                    continue
                c.band([r.p(30, z * 0.8, 58), r.p(35, z, 42), r.p(NAV2[0], z, NAV2[1])], 2.8, farg, 1.0)
                c.form(oval(*r.p(NAV2[0], z * 1.4, NAV2[1])[:2], 2.2, 2.4), KROM, 0.9, skugga=0)
            c.band([r.p(24, 0, 82), r.p(28, 0, 66), r.p(31, 0, 56)], 4.4, farg, 1.1)

            def lykta():
                c.form(r.klot((36, 0, 72, 5.2, 5.8, 5.8)), KROM, 1.3, skugga=0.1)
                if r.mot:
                    c.form(r.rund_tvars(40.6, 0, 72, 4.4), "halmgult_ljus", 1.0, skugga=0)

            def stang():
                c.band([r.p(18, -15, 81), r.p(25, -11, 88), r.p(28, -4, 87), r.p(25, 0, 84), r.p(28, 4, 87), r.p(25, 11, 88), r.p(18, 15, 81)], 2.6, KROM, 1.0)
                for s in (-1, 1):
                    c.band([r.p(20, s * 14.4, 83), r.p(12, s * 16.4, 80)] if r.cos > 0.5 else [r.p(20, s * 13.6, 83.4), r.p(14, s * 18.4, 80)], 3.8, "#3a302a", 1.0)
                x, y = r.p(26, -7, 90)[:2]
                c.form([(x - 3, y), (x - 2, y - 4.6), (x + 2, y - 4.6), (x + 3, y)], "#d2a546", 1.0, skugga=0.1)
            for q in ((stang, lykta) if r.mot else (lykta, stang)):
                q()

        def rafsan(r: Rit, c: Duk):
            """Surrad längs ramen med huvudet framåt och pinnarna rakt fram."""
            r.skaft((-46, 9, 56), (62, 9, 71), 3.8, TRA)
            for x, y in ((-18, 60), (16, 64.6)):
                c.band([r.p(x, 6, y - 5), r.p(x + 1, 9, y), r.p(x, 6, y + 5)], 2.0, "#cdb27a", 0.8)
            huvud = [(66 - 0.14 * d, 9, 71.6 + d) for d in (-23, 23)]
            for d in (-19, -9.5, 0, 9.5, 19):
                r.skaft((66 - 0.14 * d, 9, 71.6 + d), (79 - 0.14 * d, 9, 73 + d), 2.8, "#c9a878")
            r.skaft(*huvud, 5.2, "#a4502f")

        def pedal(s):
            def f(r: Rit, c: Duk):
                r.stang((VEV[0], s * 3, VEV[1]), (VEV[0], s * 7, VEV[1]), 2.2, STAL, 0.8)
                r.lada(VEV[0] - 4, VEV[0] + 4, min(s * 6, s * 13), max(s * 6, s * 13), VEV[1] - 1.8, VEV[1] + 1.6, "#3a302a", 0.9)
            return f
        k = m.p(0, 0, 40)[:2]
        d = {"kropp": (None, k, rita(ram)), "styre": ("kropp", k, rita(styre)), "rafsa": ("kropp", m.p(4, 9, 62)[:2], rita(rafsan)), "sits": ("kropp", m.p(*_xz(SADEL, 0))[:2], None)}
        for n, nav in (("1", NAV2), ("2", NAV)):
            hjulben(d, m, f"hjul{n}", nav[0], 0, nav[1], "cykelkaren_hjul")
            d[f"hjul{n}"] = ("kropp", *d[f"hjul{n}"][1:])
            d[f"dack{n}"] = ("kropp", m.p(nav[0], 0, 0)[:2], rita(ringen(nav)))
        hjulben(d, m, "vev", VEV[0], 0, VEV[1], "cykelkaren_vev")
        d["vev"] = ("kropp", *d["vev"][1:])
        d["pedal1"], d["pedal2"] = (("kropp", m.p(VEV[0], s * 7, VEV[1])[:2], rita(pedal(s))) for s in (1, -1))
        fram, bak, vev = ["dack1", "hjul1s"], ["dack2", "hjul2s"], (["vevs"] if m.cos > 0.3 else [])
        if m.cos > 0.6:
            ordning = [*bak, *fram, "pedal2", *(["kropp", "styre"] if m.mot else ["styre", "kropp"]), *vev, "pedal1", "rafsa", "barn1"]
        elif m.mot:
            ordning = [*bak, "pedal2", "kropp", *vev, "barn1", "pedal1", "rafsa", *fram, "styre"]
        else:
            ordning = [*fram, "styre", "pedal2", "rafsa", *vev, "barn1", "pedal1", *bak, "kropp"]
        return d, ordning

    def _xz(punkt, z):
        return punkt[0], z, punkt[1]

    def trampar(p, m, fas):
        x, y = 9.6 * math.sin(fas), 9.6 * math.cos(fas)
        for k, s in (("pedal1", 1), ("pedal2", -1)):
            dx, dy = m.fram(s * x)
            p.v[k][1], p.v[k][2] = dx, dy - s * y
        rulla(p, m, "vev", math.degrees(fas))

    def grund(p, m, grader=0.0):
        rulla(p, m, "hjul1", grader)
        rulla(p, m, "hjul2", grader)
        # Den som sitter från sidan blir lite smalare när cykeln vrids
        p.skala("sits", 0.45 + 0.55 * m.cos if m.cos > 0.6 else 1, 1)
        trampar(p, m, math.pi / 2)

    def ga(p, t, m):
        grund(p, m, 720 * t)
        trampar(p, m, TAU * t)
        p.v["kropp"][0] = 1.0 * math.sin(TAU * t * 2) * m.cos + 2.2 * math.sin(TAU * t) * m.sin * (m.cos < 0.6)

    def vila(p, t, m):
        pass

    def sla(p, t, m):
        a = nyckla(t, (0, 0.0), (0.26, -0.5), (0.5, 1.0), (0.68, 0.6), (1, 0.0))
        grund(p, m, 50 * a)
        trampar(p, m, math.pi / 2 + 0.7 * a)
        flytta(p, m, "kropp", 20 * a)
        p.v["kropp"][0] = -9 * max(0, a) * m.cos
        p.v["kropp"][2] -= 5 * max(0, a)
    herr, dam = ({vy: delar(vy, *f) for vy in VINKLAR} for f in (("#33333a", False), ("#5f7f6e", True)))
    lagg_till_modell(rigg, "cykelkaren", HALV, 50, herr, grund, {"ga": ga, "storma": ga, "vila": vila, "sla": sla}, {"barn1": _folkvy()}, ("kropp", (-56, 0, 58)),
                     {"cykelkaren": {}, "cykelkaren_2": {f"{vy}:{k}": dam[vy][0][k][2] for vy in dam for k in ("kropp", "styre")}})
