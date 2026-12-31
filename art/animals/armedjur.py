"""
Det som lägren saknar (F13 del 2): Torpets ko Rosa och den ångdrivna mattpiskaren, Storgårdens höskrinda med hästen Brunte
och prästens lånade cykelkår.

Samma mått som i djur.py: fötterna på y = 0 och nosen åt höger. Hästen och skrindan är bredare än en duk och ritas
därför var för sig, med mitten i x = 0; `flytt` säger var de står i figuren.
"""
from __future__ import annotations

import math

from animals import snett
from animals.vyer import haller
from people.docka import Figur, Pose, Rorelse, Skelett
from people.dockstil import Duk, ljusare, lurv, morkare, oval, prickigt, randigt, tvarrandigt
from people.pa_cykeln import HOG, stot
from people.rorelser import nyckla

TAU = math.tau
TRA, TRA_MORK = "#b08a5c", "#8a6844"
JARN = "#5c5f66"
KOPPAR = "#c27a4a"
HO = "#d8bb62"
LOS = None


def _satt(rigg, namn: str, delar: dict, ordning: list[str], rorelser: dict, hojd: float, skugga: float, skugga_x: float = 0, barn=None, slag="sla", gang="", ner: int = 60,
          varianter: dict | None = None) -> None:
    """
    delar: ben -> (förälder, vridpunkt, ritfunktion eller None, flytt, delens namn). flytt är var delens mitt står i sidled, eller
    LOS för det som är ritat kring sin egen vridpunkt (hjul, piskor).
    """
    ben, piv = {}, {}
    for k, (far, p, *_r) in delar.items():
        fx, fy = delar[far][1] if far else (0, 0)
        ben[k] = (far, p[0] - fx, p[1] - fy)
        piv[k] = p
    rigg.skelett[namn] = Skelett(namn, {"sida": ben}, {"sida": ordning}, matt=piv)
    rigg.rorelser[namn] = rorelser
    for fn, (byt, folket) in (varianter or {namn: ({}, barn)}).items():
        d = {}
        for k, (_, p, rita, *mer) in delar.items():
            rita = byt.get(k, rita)
            if rita is None:
                continue
            flytt, eget = ([*mer, 0, ""][:2] if len(mer) != 1 else [mer[0], ""])
            dn = rigg.del_(f"{fn if k in byt else namn}_{eget or k}", rita, ner)
            d[k] = (dn, 1, 0, 0) if flytt is LOS else (dn, 1, flytt - p[0], -p[1])
        rigg.figurer[fn] = Figur(fn, namn, {"sida": d}, "", "vila", slag, hojd, folket or [], gang=gang, skugga=skugga, skugga_x=skugga_x)


def _blomma(c: Duk, x, y, farg, r=2.6, mitt="#e6bf45"):
    for a in range(5):
        v = TAU * a / 5 + 0.3
        c.form(oval(x + r * math.cos(v), y + r * math.sin(v), r * .72, r * .62, v), farg, 0.5, skugga=0)
    c.dot(x, y, r * .5, mitt)


# ---------------------------------------------------------------------------
# Rosa


def rosa(rigg) -> None:
    """Kon Rosa: trasmatta till sadel, midsommarkrans om hornen, och en pyssling med en hötapp på ett metspö."""
    from animals import boskap
    from animals.djur import pa_sig
    ko = rigg.figurer["ko"]
    fot = [("ben1u", 39, 0), ("ben2u", 29, 0), ("ben3u", -45, 0), ("ben4u", -54, 0)]

    def matta(c: Duk):
        q = [(-34, -97, 1), (-14, -95.6), (14, -97, 1), (17, -78), (16, -57, 1), (-8, -54.6), (-33, -56, 1), (-36, -76)]
        rander = [("#b8402f", -31, 5), ("#4f6f98", -24, 4), ("#efe3c8", -18, 3), ("#6d7b4a", -12, 5), ("#d8a53e", -5, 4), ("#efe3c8", 1, 3), ("#b8402f", 7, 5), ("#4f6f98", 13, 3)]

        def tyg(k, p):
            for farg, x, b in rander:
                k.ink([(x, -100), (x + 1, -76), (x, -52)], width=b, color=farg, opacity=0.95, taper=False, amp=0.8)
            tvarrandigt("blck", 3.4, 0.5, 0.35)(k, p)
        c.form(q, "#e6d9bb", 1.6, monster=tyg, skugga=0.24)
        for i in range(12):
            x = -32 + i * 4.3
            c.strek([(x, -56), (x + c.rng.uniform(-1, 1), -50.6)], 1.2, "#efe3c8", spets=False)

    def krans(c: Duk):
        for x, y, v in ((45, -108, -.7), (50, -114, -.3), (57, -117.6, .1), (64, -118, .3), (71, -115, .7), (76, -110, 1.0)):
            for d in (-.8, .5):
                c.form(oval(x + 3 * math.cos(v + d), y - 3 * math.sin(d), 5.4, 2.4, v + d), "#6d8a46", 0.8, skugga=0.1)
        for x, y, f in ((46, -111, "#f7f1e2"), (54, -117, "#5b7fb8"), (62, -119.6, "#f7f1e2"), (69, -117, "#c8405a"), (75, -112, "#5b7fb8")):
            _blomma(c, x, y, f)

    def stanga(p: Pose, t: float):
        """Sänker hornen, tar ett kliv och lyfter. Hon ser inte arg ut."""
        a = nyckla(t, (0, 0.0), (0.26, -0.3), (0.48, 1.0), (0.66, 0.9), (1, 0.0))
        lyft = nyckla(t, (0, 0.6), (0.26, 1.0), (0.42, 1.0), (0.56, -0.9), (0.74, -0.7), (1, 0.6))
        p.v["kropp"][1], p.v["kropp"][0] = 15 * a, 3.5 * lyft
        p.lagg("huvud", 40 * lyft, 4 * max(0, lyft), 6 * max(0, lyft))
        for k in ("ben1", "ben2"):
            p.vrid(k, -14 * a)
        for k in ("ben3", "ben4"):
            p.vrid(k, 13 * a)
        p.vrid("svans", 26 * a)
        _mark(p, fot)

    def krafsar(p: Pose, t: float):
        """Mellan stötarna: hornen lågt och framklöven i backen, så att jorden yr. De andra tre står."""
        skrap = nyckla((t * 3) % 1, (0, 0.0), (0.3, 1.0), (0.75, -1.0), (1, 0.0))
        p.lagg("huvud", 24 + 3 * math.sin(TAU * t), 2, 5)
        p.v["kropp"][0] = 1.6
        p.vrid("ben1", -20 * skrap)
        p.vrid("ben1u", 26 + 10 * skrap)
        p.vrid("svans", 26 * math.sin(TAU * t * 2))
        _mark(p, fot[1:])

    def vagra(p: Pose, t: float):
        """Tvärvägrar: spjärnar emot med alla fyra och tuggar vidare."""
        tugg = math.sin(TAU * t * 5)
        p.v["kropp"][1], p.v["kropp"][0] = -5 + 0.6 * math.sin(TAU * t), -4.5
        for k, v in (("ben1", -19), ("ben2", -15), ("ben3", -13), ("ben4", -9)):
            p.vrid(k, v)
        p.lagg("huvud", -9 + 1.6 * tugg, -2, 0)
        p.vrid("svans", 14 * math.sin(TAU * t * 2))
        _mark(p, fot)

    rigg.rorelser["ko"] |= {"stanga": Rorelse(haller(stanga, boskap.stangar), 12, om=False, slag=6), "vagra": Rorelse(haller(vagra, boskap.vagrar), 28, fart=8),
                             "hotar": Rorelse(haller(krafsar, boskap.krafsar), 24)}
    d = pa_sig(ko, {"sida": {"tacke": matta, "krans": krans}, "fram": boskap.rosas("fram", _blomma), "bak": boskap.rosas("bak", _blomma)}, "rosa")
    rigg.figurer["rosa"] = Figur("rosa", "ko", d, "", "vila", "stanga", 165, [
        {"plats": "barn1", "ben": "sits", "figur": "t_kodrivare", "x": 0, "y": 0, "rorelser": {"*": "rida_locka"}}], skugga=150, skugga_rakt=ko.skugga_rakt)


def _mark(p: Pose, fotter):
    lag = max(p.punkt(k, x - p.sk.matt[k][0], y - p.sk.matt[k][1])[1] for k, x, y in fotter)
    p.v["kropp"][2] -= lag


# ---------------------------------------------------------------------------
# Ångpiskan


def _mattpiska(c: Duk, langd: float):
    """En mattpiska av rotting, rakt upp från navet: skaftet och de tre öglorna."""
    c.band([(0, 0), (0.6, -langd * .55)], 2.6, "#c99c58", 1.0)
    for x, y, rx, ry, v in ((0, -langd * .84, 5.6, 8.6, 0), (-6.8, -langd * .68, 5.0, 7.4, -.6), (6.8, -langd * .68, 5.0, 7.4, .6)):
        pts = oval(x, y, rx, ry, v)
        c.ink(pts, closed=True, width=4.2, color="blck", opacity=1.0, amp=0.3)
        c.ink(pts, closed=True, width=2.2, color="#d8ae68", opacity=1.0, amp=0.3)
    c.strek([(-3, -langd * .54), (3, -langd * .56)], 2.2, "#8a5a34", spets=False)


def angpiska(rigg) -> None:
    """Uppfinnarens andra uppfinning: brygghuspannan på hjul, som driver fyra mattpiskor. Den går framåt av sig själv, om någon knuffar."""
    def ram(c: Duk):
        c.form([(-84, -30, 1), (46, -32, 1), (47, -23, 1), (-84, -21, 1)], TRA, 1.7, monster=tvarrandigt("#7a5a38", 5, 0.8, 0.5))
        c.skaft((40, -28), (64, -54), 6, TRA_MORK)
        c.skaft((24, -30), (64, -54), 4.4, TRA)
        c.skaft((-82, -26), (-100, -46), 5, TRA)
        # Eldstaden av plåt, med luckan på glänt
        c.form([(-34, -62, 1), (18, -62, 1), (20, -31, 1), (-36, -31, 1)], "#5f6064", 1.7, skugga=0.3)
        c.form([(-22, -55, 1), (2, -55, 1), (2, -36, 1), (-22, -36, 1)], "#2f2620", 1.3, skugga=0)
        c.form([(-19, -37), (-17, -46), (-12, -41), (-9, -51), (-4, -42), (-1, -46), (0, -37)], "#e2843a", 0.8, skugga=0)
        c.form([(-15, -37), (-12, -42), (-8, -39), (-5, -43), (-3, -37)], "#f2c75a", 0.5, skugga=0)
        c.form([(2, -56, 1), (12, -53, 1), (12, -34, 1), (2, -35, 1)], "#74767a", 1.2, skugga=0.2)
        # Kopparpannan ur brygghuset, med nitar och en ventil som är en visselpipa
        c.form([(-40, -62, 1), (-41, -74), (-32, -92), (-8, -99), (16, -92), (25, -74), (24, -62, 1)], KOPPAR, 1.8, skugga=0.34)
        for x in range(-34, 22, 7):
            c.dot(x, -66.4, 1.1, "#7a4426")
        c.strek([(-31, -73), (-24, -88)], 3.0, "#f0c79a", 0.85)
        c.band([(-41, -70), (-8, -71.6), (25, -70)], 2.4, "#a4623a", 0.8)
        c.form([(4, -97, 1), (10, -97, 1), (9, -108, 1), (5, -108, 1)], "#d2a546", 1.1)
        c.form(oval(7, -110, 4, 2.6), "#d2a546", 1.0, skugga=0)
        # Skorstenen är ett stuprör, lagat med ståltråd
        c.form([(-32, -88, 1), (-22, -91, 1), (-23, -128, 1), (-33, -127, 1)], "#7f8488", 1.5, skugga=0.3)
        c.form([(-38, -129, 1), (-18, -131, 1), (-28, -139, 1)], "#6b6f73", 1.3)
        for y in (-106, -109):
            c.strek([(-34, y), (-22, y - 1)], 1.2, "#d0a64a", spets=False)
        # Veden, och en vedbit som är på väg in
        for x, y in ((-74, -36), (-64, -36), (-69, -44)):
            c.form(oval(x, y, 5.6, 5.2), "#e0bd86", 1.3, skugga=0.12)
            c.ink(oval(x, y, 2.6, 2.4), closed=True, width=0.7, opacity=0.6)
        c.band([(30, -64), (48, -78), (64, -54)], 2.0, "#4a3424", 0.8)

    def svang(c: Duk):
        c.ink(oval(0, 0, 14, 14, n=28), closed=True, width=6.4, color="blck", opacity=1)
        c.ink(oval(0, 0, 14, 14, n=28), closed=True, width=3.8, color="#8a3b2c", opacity=1)
        for i in range(2):
            a = math.pi * i / 2
            c.band([(-13 * math.cos(a), -13 * math.sin(a)), (13 * math.cos(a), 13 * math.sin(a))], 2.6, "#8a3b2c", 0.9)
        c.form(oval(0, 0, 3.4, 3.4), "#c9a24a", 1.0, skugga=0)

    def piskor(c: Duk):
        for i in range(4):
            with c.group(f"rotate({90 * i + 12})"):
                _mattpiska(c, 48)
        c.form(oval(0, 0, 7, 7), JARN, 1.4, skugga=0.1)
        c.form(oval(0, 0, 2.6, 2.6), "#c9a24a", 0.9, skugga=0)

    from animals.maskiner import _hjul
    r = 17
    delar = {
        "kropp": (None, (0, -26), ram),
        "hjul1": (None, (26, -r), _hjul(r), LOS, "hjul"), "hjul2": (None, (-62, -r), _hjul(r), LOS, "hjul"),
        "svang": ("kropp", (30, -64), svang, LOS), "piskor": ("kropp", (64, -54), piskor, LOS), "rok": ("kropp", (-28, -140), None),        # skorstenens mynning, som på traktorn
        "sits1": (None, (-112, 0), None), "sits2": ("kropp", (-52, -26), None),
    }

    def gang(fart, svaj, rok):
        def rita(p: Pose, t: float):
            p.vrid("piskor", 90 * fart * t)
            p.vrid("svang", 90 * max(1, fart) * t)
            p.v["kropp"][0] = svaj * math.sin(TAU * t * 2)
            p.v["kropp"][2] = -0.8 * abs(math.sin(TAU * t * 3))
            p.skala("rok", rok, rok)
        return rita

    def ga(p: Pose, t: float):
        gang(1, 0.7, 1)(p, t)
        for k in ("hjul1", "hjul2"):
            p.vrid(k, 60 * 2 * t)

    def sla(p: Pose, t: float):
        """Ventilen öppnas: piskorna går två varv och hela vagnen skakar. Hjulen står."""
        gang(8, 1.8, 1.7)(p, t)

    def tar_emot(p: Pose, t: float):
        """Full ånga och nosen ner, medan han bakom tar spjärn: den som stormar hit får piskorna emot sig (braces i data/units.json)."""
        gang(4, 0.7, 1.9)(p, t)
        p.v["kropp"][0] += 1.6

    folket = [{"plats": "barn1", "ben": "sits1", "figur": "t_skytt", "x": 4, "y": 2, "rorelser": {"*": "knuffa_still", "ga": "knuffa", "tar_emot": "knuffa_spjarn"}},
              {"plats": "barn2", "ben": "sits2", "figur": "t_eldare", "x": 0, "y": 0, "rorelser": {"*": "mata", "sla": "heja"}}]
    _satt(rigg, "angpiskan", delar,
          ["barn2", "kropp", "svang", "hjul2", "hjul1", "piskor", "barn1"],
          {"ga": Rorelse(ga, 12, TAU * r / 3), "vila": Rorelse(gang(1, 0.4, 0.8), 16), "hotar": Rorelse(gang(4, 0.9, 1.2), 16), "tar_emot": Rorelse(tar_emot, 16), "sla": Rorelse(sla, 12, om=False, slag=5)}, 150, 230, -6, folket)
    snett.angpiska(rigg, _mattpiska)


# ---------------------------------------------------------------------------
# Höskrindan


def skrinda(rigg) -> None:
    """Storgårdens höskrinda: hästen Brunte med halmhatt och armbindel, kusken, och två pojkar uppe på lasset."""
    BRUN, MAN, SKAGG = "#85583c", "#3a2c24", "#d9c8a6"
    HX, VX = 80, -78            # var hästens och skrindans mitt står

    # --- skrindan, med mitten i x = 0
    def flak(c: Duk):
        c.form([(-74, -46, 1), (76, -47, 1), (76, -38, 1), (-74, -37, 1)], TRA_MORK, 1.7, monster=tvarrandigt("#5a4028", 4, 0.8, 0.5))
        # Skaklarna fram till hästen
        c.band([(70, -40), (100, -52), (128, -64)], 4.4, TRA, 1.2)

    def hack(c: Duk):
        """Häcken framför lasset: glesa spjälor som lutar utåt."""
        for x in range(-62, 70, 22):
            c.skaft((x, -44), (x * 1.08, -86), 4.0, "#b9a27e")
        c.skaft((-82, -84), (84, -86), 4.6, "#c4ad88")
        c.skaft((-76, -64), (78, -65), 4.0, "#c4ad88")

    def ho(y0, y1, seed, ton=0.0):
        def rita(c: Duk):
            topp = [(-84, y0 + 16), (-70, y0 + 3), (-44, y0 - 4), (-16, y0 + 1), (14, y0 - 6), (44, y0 + 2), (68, y0 + 5), (84, y0 + 18)]
            c.form(lurv([*topp, (80, y1), (30, y1 + 3), (-30, y1 + 2), (-78, y1)], 4.4, c.rng, tat=5, ner=0.3), ljusare(HO, ton) if ton else HO, 1.6, skugga=0.22)
            for _ in range(46):
                x, y = c.rng.uniform(-74, 74), c.rng.uniform(y0 + 8, y1 - 2)
                v = c.rng.uniform(-.7, .7)
                c.strek([(x, y), (x + 9 * math.cos(v), y + 9 * math.sin(v) - 2)], 0.8, "#8f7430", 0.75)
            for x, y, f in ((-52, y0 + 14, "#5b7fb8"), (22, y0 + 12, "#f7f1e2"), (54, y0 + 22, "#c8405a")):
                _blomma(c, x, y, f, 1.9)
        return rita

    # --- hästen, med mitten i x = 0
    def hkropp(c: Duk):
        c.form([(-54, -96), (-50, -111), (-34, -118), (-14, -111), (12, -110), (30, -118), (44, -112), (52, -96), (47, -78), (30, -66), (4, -62), (-20, -62), (-42, -70), (-52, -82)], BRUN, 1.9, skugga=0.3)
        c.strek([(-40, -104), (-46, -90), (-42, -78)], 1.0, opacity=0.5)
        c.strek([(30, -104), (36, -90), (32, -78)], 1.0, opacity=0.5)
        # Selen: bukgjord, ryggrem och en båge med bjällror
        c.band([(-6, -112), (-3, -88), (-5, -62)], 4.0, "#4a3020", 1.1)
        c.band([(-5, -90), (20, -88), (48, -84)], 3.4, "#4a3020", 1.0)
        c.band([(-50, -98), (-28, -95), (-5, -92)], 3.0, "#4a3020", 1.0)
        c.band([(-17, -108), (-13, -116), (-6, -119), (1, -116), (5, -108)], 2.6, "#4a3020", 0.9)
        for x, y in ((-13, -116), (-6, -119.4), (1, -116)):
            c.form(oval(x, y, 2.9, 2.9), "#d2a546", 0.9, skugga=0)

    def hhuvud(c: Duk):
        c.form([(24, -104), (32, -124), (46, -144), (56, -152), (66, -151), (75, -141), (86, -122), (89, -112), (82, -105), (72, -109), (63, -122), (55, -120), (52, -104), (48, -86), (32, -82)], BRUN, 1.9, skugga=0.26)
        c.form([(66, -150), (72, -146), (84, -124), (80, -121), (70, -137), (64, -146)], "#f1e9da", 0.9, skugga=0)
        c.form([(80, -120), (88, -118), (90, -110), (83, -104), (75, -108), (74, -115)], "#c9a08a", 1.3, skugga=0.1)
        c.dot(85.4, -114, 1.5)
        c.strek([(87, -107.6), (81, -108), (77, -110.6)], 1.1)
        c.form(oval(66, -137, 2.9, 3.2), "#ffffff", 0.9, skugga=0)
        c.dot(66.9, -136.6, 1.9)
        c.strek([(61.6, -139.6), (66, -141.6), (70, -139)], 1.5)
        # Manen
        c.form(lurv([(58, -154), (46, -148), (32, -130), (22, -106), (27, -99), (36, -116), (46, -130), (56, -140)], 4.0, c.rng, tat=5, ner=0.8), MAN, 1.4, skugga=0.1)
        # Träns och bogträ
        c.band([(74, -110), (70, -121), (61, -146)], 2.4, "#4a3020", 0.9)
        c.band([(70, -122), (82, -119)], 2.4, "#4a3020", 0.9)
        c.band([(28, -110), (38, -92), (47, -82)], 6.4, "#8a5a34", 1.4)

    def hatt(c: Duk):
        """Halmhatt med hål för öronen."""
        c.form([(52, -152), (49, -166, 1), (58, -158)], BRUN, 1.3)
        c.form([(43, -148), (56, -157), (72, -158), (83, -148), (74, -149), (60, -148), (50, -143)], "halmgult", 1.5, monster=randigt("#a27a2c", 4.2, 0.7, 0.6), skugga=0.18)
        c.form([(54, -154, 1), (55, -164), (63, -168.6), (71, -164), (73, -154.6, 1), (64, -153)], "halmgult", 1.5, monster=tvarrandigt("#a27a2c", 3.4, 0.7, 0.6), skugga=0.2)
        c.band([(54, -156), (64, -155.4), (73, -157)], 3.4, "#3f66a0", 0.9)
        c.form([(64, -150), (63, -165, 1), (71, -156)], BRUN, 1.3)

    def tom(c: Duk):
        """Tömmarna, från kuskens händer till betslet."""
        for d in (0, 5):
            c.strek([(-60, -116 + d), (-10, -122 + d * .6), (40, -120), (76, -113)], 1.7, "#4a3020", spets=False)

    def hsvans(c: Duk):
        c.form(lurv([(-50, -104), (-60, -100), (-67, -80), (-68, -56), (-62, -44), (-55, -58), (-53, -78), (-48, -92)], 3.2, c.rng, tat=5, ner=0.9), MAN, 1.5, skugga=0.12)

    def hben(x, farg, bak, bindel=False):
        def ovre(c: Duk):
            c.form([(x - 9, -80), (x + 9, -80), (x + 7, -54), (x + 6, -36), (x - 6, -36), (x - 7, -54)] if not bak else
                   [(x - 13, -86), (x + 12, -84), (x + 8, -56), (x + 5.4, -36), (x - 7, -36), (x - 9, -52)], farg, 1.7, skugga=0.26)
            if bindel:
                c.form([(x - 9, -62, 1), (x + 8.6, -63, 1), (x + 7.8, -51, 1), (x - 8, -50, 1)], "#f4efe2", 1.3, skugga=0.18)
                c.strek([(x - 8.4, -56), (x + 8, -57)], 3.2, "#3f66a0", spets=False)

        def undre(c: Duk):
            c.lem(x, -38, -10, 11.6, 10.4, farg, topp=False, skugga=0.18)
            c.form([(x - 6.4, -9, 1), (x + 6.4, -9, 1), (x + 9.4, 0, 1), (x - 7.4, 0, 1)], "#3f342b", 1.5, skugga=0.1)
            c.form(lurv([(x - 6.4, -18), (x + 6.4, -18), (x + 9, -5), (x, -3.4), (x - 8.6, -5)], 2.6, c.rng, tat=3.4, ner=1.0), SKAGG, 1.1, skugga=0.12)
        return ovre, undre

    delar = {
        "vagn": (None, (VX, -42), flak, VX), "ho_bak": ("vagn", (VX, -50), ho(-112, -46, 1, 0.12), VX), "ho_fram": ("vagn", (VX, -50), ho(-94, -44, 2), VX), "hack": ("vagn", (VX, -44), hack, VX),
        "sits1": ("vagn", (VX - 40, -54), None), "sits2": ("vagn", (VX + 14, -52), None), "sits3": ("vagn", (VX + 62, -86), None),
        "hast": (None, (HX, -80), hkropp, HX), "huvud": ("hast", (HX + 34, -98), hhuvud, HX), "hatt": ("huvud", (HX + 62, -152), hatt, HX), "svans": ("hast", (HX - 50, -102), hsvans, HX),
        "tom": ("hast", (HX, -110), tom, HX),
    }
    for k, x, bak in (("ben1", 40, 0), ("ben2", 30, 0), ("ben3", -40, 1), ("ben4", -49, 1)):
        o, u = hben(x, BRUN if k in ("ben1", "ben3") else morkare(BRUN, 0.26), bak, bindel=k == "ben1")
        delar[k] = ("hast", (HX + x, -78), o, HX)
        delar[k + "u"] = (k, (HX + x, -38), u, HX)
    from animals.maskiner import _hjul
    r = 23
    for k, x in (("hjul1", VX + 52), ("hjul2", VX - 50)):
        delar[k] = (None, (x, -r), _hjul(r, ekrar=8), LOS, "hjul")
    fot = [(k, HX + x, 0) for k, x in (("ben1u", 40), ("ben2u", 30), ("ben3u", -40), ("ben4u", -49))]

    def _pa_hovarna(p: Pose):
        lag = max(p.punkt(k, x - p.sk.matt[k][0], y - p.sk.matt[k][1])[1] for k, x, y in fot)
        p.v["hast"][2] -= lag

    def ga(p: Pose, t: float):
        """Skritt: benen ett i taget, huvudet nickar och lasset gungar."""
        for k, f0 in {"ben3": 0, "ben1": 0.25, "ben4": 0.5, "ben2": 0.75}.items():
            f = TAU * (t + f0)
            sving = max(0, -math.sin(f))
            p.vrid(k, -21 * math.cos(f))
            p.skala(k, 1, 1 - 0.05 * sving)
            p.vrid(k + "u", (38 if k in ("ben1", "ben2") else 28) * sving)
        p.v["hast"][0] = 0.8 * math.sin(TAU * t * 2)
        _pa_hovarna(p)
        p.vrid("huvud", 4 * math.sin(TAU * t * 2 + 1))
        p.vrid("hatt", 3 * math.sin(TAU * t * 2 + 2))
        p.vrid("svans", 7 * math.sin(TAU * t * 2))
        p.v["vagn"][0] = 0.9 * math.sin(TAU * t * 2 + 0.6)
        p.v["vagn"][2] = -0.9 * abs(math.sin(TAU * t * 2))
        for k in ("hjul1", "hjul2"):
            p.vrid(k, 45 * 2 * t)

    def vila(p: Pose, t: float):
        titt = nyckla(t, (0, 0), (0.3, 0), (0.4, 1), (0.62, 1), (0.72, 0))
        p.vrid("huvud", 9 * titt)
        p.vrid("hatt", 3 * titt)
        p.vrid("svans", 11 * max(0, math.sin(TAU * t * 3)))
        # Vilar ena bakbenet
        p.vrid("ben4", -9)
        p.vrid("ben4u", 20)

    def sla(p: Pose, t: float):
        """Pojkarna skjuter från lasset, och Brunte lägger öronen bakåt."""
        small = nyckla(t, (0, 0.0), (0.56, 0.0), (0.66, 1.0), (1, 0.0))
        p.v["vagn"][0] = -1.8 * small
        p.vrid("huvud", -8 * small)
        p.vrid("hatt", -10 * small)
        p.vrid("svans", 16 * small)

    pojkar = {"*": "vila_hand", "ga": "vila_hand", "sla": "skjut_lass"}
    folket = [{"plats": "barn1", "ben": "sits1", "figur": "s_slangbellepojkarna", "x": 0, "y": 0, "rorelser": pojkar},
              {"plats": "barn2", "ben": "sits2", "figur": "s_slangbellepojkarna_2", "x": 0, "y": 0, "rorelser": pojkar},
              {"plats": "barn3", "ben": "sits3", "figur": "s_kusk", "x": 0, "y": 0, "rorelser": {"*": "kora"}}]
    _satt(rigg, "hoskrindan", delar,
          ["ben2", "ben2u", "ben4", "ben4u", "svans", "ho_bak", "barn1", "barn2", "ho_fram", "vagn", "hack", "barn3", "hast", "ben1", "ben1u", "ben3", "ben3u", "huvud", "hatt", "tom", "hjul2", "hjul1"],
          {"ga": Rorelse(ga, 16, TAU * r / 4), "vila": Rorelse(vila, 28, fart=8), "sla": Rorelse(sla, 14, om=False, slag=8)}, 190, 330, 0, folket)
    snett.skrinda(rigg, _blomma)


# ---------------------------------------------------------------------------
# Cykelkåren


def cykel(rigg) -> None:
    """Prästens cyklar, utlånade mot kvitto: en svart herrcykel och en damcykel med kjolskydd. Räfsan är surrad längs ramen."""
    R = 25
    NAV, NAV2, VEV, SADEL, STYRE = (-38, -R), (42, -R), (-3, -27), (-17, -77), (27, -86)

    def hjul(c: Duk):
        c.ink(oval(0, 0, R - 1.6, R - 1.6, n=34), closed=True, width=4.6, color="blck", opacity=1, amp=0.3)
        c.ink(oval(0, 0, R - 4.4, R - 4.4, n=34), closed=True, width=1.5, color="#c9ccd0", opacity=1, amp=0.2)
        for i in range(5):
            a = TAU * i / 5
            for d in (-.16, .16):
                c.strek([(2.4 * math.cos(a + d * 5), 2.4 * math.sin(a + d * 5)), ((R - 4) * math.cos(a + d), (R - 4) * math.sin(a + d))], 0.8, "#7d8288", spets=False)
        c.form(oval(0, 0, 3.4, 3.4), "#c9ccd0", 1.0, skugga=0)

    def ram(farg, dam):
        def rita(c: Duk):
            ror = 3.8
            c.band([NAV, (-14, -68)], ror * .7, farg, 1.0)
            c.band([NAV, VEV], ror * .7, farg, 1.0)
            c.band([VEV, (-17, -74)], ror, farg, 1.1)
            c.band([(29, -58), VEV], ror, farg, 1.1)
            if dam:
                c.band([(28, -66), (12, -56), (-8, -46)], ror, farg, 1.1)
            else:
                c.band([(28, -66), (-13, -65)], ror, farg, 1.1)
            c.band([(24, -80), (30, -60), (36, -40), NAV2], ror, farg, 1.1)
            # Stänkskärmarna
            for x, y, a0, a1 in ((*NAV, 3.0, 5.6), (*NAV2, 3.3, 5.9)):
                c.band([(x + (R + 2.4) * math.cos(a0 + (a1 - a0) * i / 7), y + (R + 2.4) * math.sin(a0 + (a1 - a0) * i / 7)) for i in range(8)], 2.6, farg, 1.0)
            if dam:
                # Kjolskyddet, ett nät över bakhjulet
                for i in range(6):
                    a = 3.5 + i * .36
                    c.strek([(NAV[0] + (R + 1) * math.cos(a), NAV[1] + (R + 1) * math.sin(a)), (NAV[0] + 4 * math.cos(a), NAV[1] + 4 * math.sin(a))], 0.7, "#b8402f", 0.9)
            # Kedjeskydd, stöd, pakethållare med psalmboken, lyktan, styret och ringklockan
            c.form([(-34, -30), (-6, -35), (6, -30), (4, -21), (-32, -21.4)], ljusare(farg, 0.16), 1.2, skugga=0.2)
            c.band([(-20, -30), (-26, -1)], 2.0, "#8d9096", 0.9)
            c.band([(-58, -58), (-18, -60)], 2.6, "#8d9096", 1.0)
            c.band([(-52, -58), NAV], 1.8, "#8d9096", 0.8)
            c.form([(-52, -68, 1), (-32, -69, 1), (-31.6, -61, 1), (-52, -60, 1)], "#2f2a2c", 1.2, skugga=0.1)
            c.strek([(-52, -62.4), (-32, -63.4)], 1.4, "#c9a24a", spets=False)
            c.form([(-29, -80), (-19, -82), (-5, -79), (-6, -75), (-18, -73), (-29, -75)], "#6b4630", 1.4, skugga=0.2)
            c.form(oval(36, -72, 5.4, 5.8), "#c9ccd0", 1.3, skugga=0.1)
            c.form(oval(38.6, -72, 3, 4.6), "halmgult_ljus", 1.0, skugga=0)
            c.band([(24, -80), (22, -89), (30, -88), (20, -84)], 2.6, "#c9ccd0", 1.0)
            c.band([(22, -88.6), (13, -86)], 3.4, "#3a302a", 1.0)
            c.form([(27, -91), (30, -95.4), (34.6, -93), (34, -89)], "#d2a546", 1.0, skugga=0.1)
        return rita

    def rafsan(c: Duk):
        from people.attribut import rafsa
        with c.group("rotate(82) scale(1.2)"):
            rafsa(c)
        for x in (-22, 12):
            c.band([(x, -7), (x + 1, 6)], 2.2, "#cdb27a", 0.8)

    def vevpartiet(c: Duk):
        c.band([(0, -9), (0, 9)], 2.6, "#8d9096", 0.9)
        for y in (-9.6, 9.6):
            c.form([(-4.4, y - 1.8, 1), (4.4, y - 1.8, 1), (4.4, y + 1.8, 1), (-4.4, y + 1.8, 1)], "#3a302a", 0.9, skugga=0)
        c.form(oval(0, 0, 3.6, 3.6), "#8d9096", 1.0, skugga=0)

    delar = {
        "kropp": (None, (0, -40), ram("#33333a", False), 0), "hjul1": ("kropp", NAV2, hjul, LOS, "hjul"), "hjul2": ("kropp", NAV, hjul, LOS, "hjul"),
        "vev": ("kropp", VEV, vevpartiet, LOS), "rafsa": ("kropp", (4, -62), rafsan, LOS), "sits": ("kropp", SADEL, None, 0),
    }
    varv = 2 * TAU * R      # två varv på hjulen till ett på tramporna

    def ga(p: Pose, t: float):
        for k in ("hjul1", "hjul2"):
            p.vrid(k, 720 * t)
        p.vrid("vev", 360 * t)
        p.v["kropp"][0] = 1.0 * math.sin(TAU * t * 2)

    def vila(p: Pose, t: float):
        p.vrid("vev", 90)

    def vaken(p: Pose, t: float):
        """Ena trampan högt, och cykeln vaggar en aning: färdig att trampa till."""
        p.vrid("vev", math.degrees(HOG))
        p.v["kropp"][0] = 0.7 * math.sin(TAU * t * 2)

    def storma(p: Pose, t: float):
        """Räfsan har hen under armen, så ramen är tom."""
        ga(p, t)
        p.skala("rafsa", 0.01, 0.01)

    def sla(p: Pose, t: float):
        """Slutet på stormningen: räfsan stöts fram, och cykeln bromsar och niger."""
        p.vrid("vev", 90)
        p.vrid("kropp", 2.5 * stot(t))
        p.skala("rafsa", 0.01, 0.01)

    def barn(figur):
        return [{"plats": "barn1", "ben": "sits", "figur": figur, "x": 0, "y": 0, "rorelser": {"*": "cykla_still", "ga": "cykla", "storma": "cykla_storma", "sla": "cykla_sla", "vaken": "cykla_vaken"}}]
    _satt(rigg, "cykelkaren", delar, ["hjul2", "hjul1", "kropp", "vev", "rafsa", "barn1"],
          {"ga": Rorelse(ga, 24, varv), "storma": Rorelse(storma, 24, varv), "vila": Rorelse(vila, 24, fart=8), "vaken": Rorelse(vaken, 36), "sla": Rorelse(sla, 8, om=False, slag=2)}, 175, 128, 2,
          varianter={"cykelkaren": ({}, barn("s_cyklist")), "cykelkaren_2": ({"kropp": ram("#5f7f6e", True)}, barn("s_cyklist_2"))})
    snett.cykel(rigg)


def samla(rigg) -> None:
    rosa(rigg)
    angpiska(rigg)
    skrinda(rigg)
    cykel(rigg)
