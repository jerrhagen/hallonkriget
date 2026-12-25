"""Maskinerna: Torpets vedkatapult med två man och Storgårdens lilla grå traktor."""
from __future__ import annotations

import math

from animals import ekipage
from animals.vyer import Rakt, lagg_till
from people.docka import Figur, Pose, Rorelse, Skelett
from people.dockstil import Duk, ljusare, oval, randigt, tvarrandigt
from people.rorelser import nyckla

TAU = math.tau
TRA = "#b08a5c"
TRA_MORK = "#8a6844"


def _hjul(r, tra=True, ekrar=6):
    """Ett hjul med origo i navet. Ser likadant ut var 60:e grad, så att rullningen går ihop."""
    def rita(c: Duk):
        if tra:
            c.form(oval(0, 0, r, r, n=28), TRA_MORK, 1.7, skugga=0)
            c.form(oval(0, 0, r * 0.76, r * 0.76, n=24), "#5c4a38", 1.2, skugga=0)
            for i in range(ekrar // 2):
                a = math.pi * i / (ekrar // 2)
                x, y = r * 0.8 * math.cos(a), r * 0.8 * math.sin(a)
                c.band([(-x, -y), (x, y)], r * 0.15, TRA, 1.0)
            c.form(oval(0, 0, r * 0.22, r * 0.22), "#5c5f66", 1.2, skugga=0)
        else:
            kub = []
            n = 18
            for i in range(n * 2):
                a = TAU * i / (n * 2)
                rr = r if i % 2 else r * 0.93
                kub.append((rr * math.cos(a), rr * math.sin(a)))
            c.form(kub, "#3d3a39", 1.7, skugga=0.1)
            c.form(oval(0, 0, r * 0.6, r * 0.6, n=24), "#b8402f", 1.4, skugga=0.1)
            for i in range(6):
                a = TAU * i / 6
                c.dot(r * 0.4 * math.cos(a), r * 0.4 * math.sin(a), r * 0.07)
            c.form(oval(0, 0, r * 0.2, r * 0.2), "#d9d2c4", 1.1, skugga=0)
    return rita


def _katapult(rigg) -> None:
    def ram(c: Duk):
        # Underredet: två grova stockar, bockar och ett korslagt snöre
        c.form([(-60, -30, 1), (52, -32, 1), (53, -22, 1), (-60, -20, 1)], TRA, 1.7, monster=tvarrandigt("#7a5a38", 5, 0.8, 0.5))
        c.skaft((-8, -26), (14, -74), 6.5, TRA)
        c.skaft((36, -26), (14, -74), 6.5, TRA)
        c.skaft((2, -46), (27, -46), 5, TRA_MORK)
        c.form(oval(14, -74, 6.5, 6.5), "#5c5f66", 1.5, skugga=0)
        c.skaft((-60, -26), (-80, -46), 5, TRA)      # handtaget de knuffar på
        for y in (-40, -43.5):
            c.strek([(4, y), (24, y - 1)], 1.6, "#d9c38a", spets=False)
        # En lagad planka och en skylt med tre streck
        c.form([(30, -43, 1), (50, -44, 1), (50, -33, 1), (30, -32, 1)], "#e8dcc0", 1.2, skugga=0.1)
        for x in (35, 40, 45):
            c.strek([(x, -41), (x, -35)], 1.2)

    def arm(c: Duk):
        c.skaft((26, -52), (-46, -108), 6.5, "#c49a62")
        c.form([(-37, -108), (-44, -98), (-58, -103), (-62, -114), (-54, -110), (-46, -112)], TRA_MORK, 1.6)
        c.form([(18, -60, 1), (36, -62, 1), (37, -44, 1), (20, -42, 1)], "#a29c93", 1.7)   # motvikten, en sten i rep
        c.band([(19, -52), (36, -53)], 2.2, "#d9c38a", 0.9)

    def ved(c: Duk):
        c.form([(-66, -114, 1), (-42, -124, 1), (-39, -116, 1), (-63, -105, 1)], TRA_MORK, 1.5, monster=randigt("#5a4028", 5, 0.8, 0.5))
        c.form(oval(-41, -120, 3, 4.6, 0.35), "#e0bd86", 1.1, skugga=0)

    piv = {"kropp": (0, -26), "hjul1": (32, -20), "hjul2": (-38, -20), "arm": (14, -74), "verktyg": (-54, -112), "sits1": (-88, 0), "sits2": (-68, 0)}
    far = {"kropp": None, "hjul1": "kropp", "hjul2": "kropp", "arm": "kropp", "verktyg": "arm", "sits1": None, "sits2": None}
    ben = {k: (far[k], piv[k][0] - (piv[far[k]][0] if far[k] else 0), piv[k][1] - (piv[far[k]][1] if far[k] else 0)) for k in piv}
    rigg.skelett["katapult"] = Skelett("katapult", {"sida": ben}, {"sida": ["barn2", "kropp", "verktyg", "arm", "hjul2", "hjul1", "barn1"]}, matt=piv)
    r = 20
    steg = TAU * r / 6        # ett sjättedels varv ser ut som inget varv

    def ga(p: Pose, t: float):
        for k in ("hjul1", "hjul2"):
            p.vrid(k, 60 * t * 2)
        p.vrid("kropp", 0.9 * math.sin(TAU * t))
        p.vrid("arm", 1.6 * math.sin(TAU * t + 1))

    def vila(p: Pose, t: float):
        p.vrid("arm", 0.6 * math.sin(TAU * t))

    def skjut(p: Pose, t: float):
        a = nyckla(t, (0, 0.0), (0.42, -0.12), (0.56, -0.12), (0.8, 1.0), (0.9, 0.86), (1, 0.96))
        p.vrid("arm", 104 * a)
        studs = nyckla(t, (0, 0), (0.72, 0), (0.84, 1), (1, 0.15))
        p.v["kropp"][1] = -5 * studs
        p.v["kropp"][0] = -4 * studs

    def ladda(p: Pose, t: float):
        """Armen dras ner i två tag, och sedan läggs ett nytt vedträ i skeden."""
        a = nyckla(t, (0, 0.96), (0.1, 0.96), (0.34, 0.5), (0.42, 0.55), (0.72, 0.0), (0.8, 0.04), (0.88, 0.0))
        p.vrid("arm", 104 * a)
        # Vedträet kommer uppifrån, ur den enes händer
        p.v["verktyg"][2] = -20 * nyckla(t, (0.74, 1.0), (0.94, 0.0))

    rigg.rorelser["katapult"] = {"ga": Rorelse(ga, 10, steg * 2), "vila": Rorelse(vila, 24, fart=8),
                                 # Vedträet ligger i skeden tills armen slår, och armen stannar uppe tills någon laddar
                                 "sla": Rorelse(skjut, 11, om=False, slag=9, tappar=9),
                                 "ladda": Rorelse(ladda, 14, om=False, verktyg="", verktyg_till=10)}

    def d(namn, rita, pv):
        return (rigg.del_(f"katapult_{namn}", rita, 60), 1, -pv[0], -pv[1])
    hjul = rigg.del_("katapult_hjul", _hjul(r), 60)
    delar = {"kropp": d("ram", ram, piv["kropp"]), "arm": d("arm", arm, piv["arm"]), "verktyg": d("ved", ved, piv["verktyg"]), "hjul1": (hjul, 1, 0, 0), "hjul2": (hjul, 1, 0, 0)}
    ror = {"*": "knuffa_still", "ga": "knuffa", "sla": "heja", "ladda": "veva"}
    rigg.figurer["vedkatapulten"] = Figur("vedkatapulten", "katapult", {"sida": delar}, "", "vila", "sla", 130, [
        {"plats": "barn1", "ben": "sits1", "figur": "t_skytt", "x": -8, "y": 4, "rorelser": ror},
        {"plats": "barn2", "ben": "sits2", "figur": "t_skytt_2", "x": -8, "y": -8, "rorelser": ror}], skugga=205, skugga_x=-34)
    lagg_till(rigg, "katapult", Rakt(ekipage.katapult(), ekipage.SKUGGA["vedkatapulten"]),
              {"ga": ekipage.katapult_ga, "vila": ekipage.katapult_vilar, "sla": ekipage.katapult_skjuter, "ladda": ekipage.katapult_laddas}, {"vedkatapulten": {}})


def _traktor(rigg) -> None:
    GRA = "#9ba19f"

    def kaross(c: Duk):
        # Bakaxel och stänkskärm, sätet, ratten och en rund liten motorhuv med ett öga till lykta
        c.form([(-20, -36, 1), (52, -36, 1), (52, -24, 1), (-20, -22, 1)], "#6b6f70", 1.7)
        c.form([(4, -66), (30, -71), (56, -69), (68, -59), (70, -42), (64, -33, 1), (6, -33, 1)], GRA, 1.8)
        c.strek([(8, -52), (62, -52)], 1.0, opacity=0.6)
        for x in (52, 56.5, 61):
            c.strek([(x, -64 + (x - 52) * 0.5), (x + 1, -40)], 1.3, opacity=0.75)
        c.form(oval(68, -58, 5.5, 6.2), "halmgult_ljus", 1.5, skugga=0)
        c.form([(16, -48, 1), (38, -49, 1), (38, -39, 1), (16, -38, 1)], "#7f8584", 1.2, skugga=0.1)
        for x in (21, 26, 31):
            c.strek([(x, -46), (x, -41)], 1.2)
        c.band([(40, -69), (40, -92), (44, -97)], 5, "#4f4a46", 1.2)
        c.band([(4, -52), (-6, -78)], 2.6, "#4f4a46", 1.0)

    def ratt(c: Duk):
        c.band([(-14, -77), (3, -83)], 3.4, "#33302e", 1.0)

    def skarm(c: Duk):
        c.form([(-66, -44), (-60, -66), (-40, -76), (-18, -70), (-8, -54), (-6, -38, 1), (-12, -40), (-20, -58), (-38, -66), (-54, -58), (-60, -42)], ljusare(GRA, 0.12), 1.7)

    def sate(c: Duk):
        c.form([(-52, -92), (-46, -95), (-42, -74), (-20, -73), (-18, -68), (-46, -66)], "#5e4634", 1.6)

    def rok(c: Duk):
        c.form(oval(46, -106, 6, 5), "#d8d2c6", 1.1, skugga=0.12)
        c.form(oval(40, -116, 8, 6.5), "#e0dace", 1.1, skugga=0.12)
        c.form(oval(31, -128, 10, 7.5), "#e8e3d8", 1.0, skugga=0.12)

    piv = {"kropp": (0, -30), "rok": (44, -98), "sits": (-32, -72), "hjul1": (56, -18), "hjul2": (-34, -34), "hjul3": (50, -20), "hjul4": (-28, -37)}
    ben = {k: (None if k in ("kropp", "hjul1", "hjul2", "hjul3", "hjul4") else "kropp", piv[k][0] - (0 if k in ("kropp",) or k.startswith("hjul") else piv["kropp"][0]),
               piv[k][1] - (0 if k in ("kropp",) or k.startswith("hjul") else piv["kropp"][1])) for k in piv}
    rigg.skelett["traktor"] = Skelett("traktor", {"sida": ben}, {"sida": ["hjul4", "hjul3", "rok", "sate", "barn1", "kropp", "ratt", "skarm", "hjul2", "hjul1"]},
                                      {"sate": "kropp", "ratt": "kropp", "skarm": "kropp"}, matt=piv)
    r = 34

    def kor(p: Pose, t: float):
        for k in ("hjul2", "hjul4"):
            p.vrid(k, 60 * t * 2)
        for k in ("hjul1", "hjul3"):
            p.vrid(k, 60 * t * 4)
        p.vrid("kropp", 0.9 * math.sin(TAU * t * 3))
        p.v["kropp"][2] = 1.1 * math.sin(TAU * t * 6)
        rok_(p, t)

    def rok_(p, t):
        q = (t * 3) % 1
        p.skala("rok", 0.55 + 0.55 * q, 0.55 + 0.55 * q)
        p.v["rok"][1], p.v["rok"][2] = -6 * q, -7 * q

    def vila(p: Pose, t: float):
        p.v["kropp"][2] = 0.8 * math.sin(TAU * t * 8)
        rok_(p, t)

    def ramma(p: Pose, t: float):
        a = nyckla(t, (0, 0.0), (0.3, -0.5), (0.52, 1.0), (0.66, 0.7), (1, 0.0))
        for k in ("kropp", "hjul1", "hjul2", "hjul3", "hjul4"):
            p.v[k][1] = 18 * a
        for k in ("hjul2", "hjul4"):
            p.vrid(k, 30 * a)
        for k in ("hjul1", "hjul3"):
            p.vrid(k, 60 * a)
        p.vrid("kropp", -5 * max(0, a))
        rok_(p, t)

    rigg.rorelser["traktor"] = {"ga": Rorelse(kor, 12, TAU * r / 3), "vila": Rorelse(vila, 12), "sla": Rorelse(ramma, 12, om=False, slag=6)}

    def d(namn, rita, pv):
        return (rigg.del_(f"traktor_{namn}", rita, 60), 1, -pv[0], -pv[1])
    k = piv["kropp"]
    stor, liten = rigg.del_("traktor_bakhjul", _hjul(r, False), 60), rigg.del_("traktor_framhjul", _hjul(18, False), 60)
    delar = {"kropp": d("kaross", kaross, k), "ratt": d("ratt", ratt, k), "skarm": d("skarm", skarm, k), "sate": d("sate", sate, k), "rok": d("rok", rok, piv["rok"]),
             "hjul1": (liten, 1, 0, 0), "hjul3": (liten, 1, 0, 0), "hjul2": (stor, 1, 0, 0), "hjul4": (stor, 1, 0, 0)}
    rigg.figurer["traktorn"] = Figur("traktorn", "traktor", {"sida": delar}, "", "vila", "sla", 175, [
        {"plats": "barn1", "ben": "sits", "figur": "s_forare", "x": 0, "y": 0, "rorelser": {"*": "kora"}}], skugga=170)
    lagg_till(rigg, "traktor", Rakt(ekipage.traktor(), ekipage.SKUGGA["traktorn"]), {"ga": ekipage.traktor_kor, "vila": ekipage.traktor_vilar, "sla": ekipage.traktor_rammar}, {"traktorn": {}})


def samla(rigg) -> None:
    _katapult(rigg)
    _traktor(rigg)
