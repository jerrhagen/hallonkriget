"""
Djuren som klippdockor i sidovy: höna, hönan med syfingerborg, gås, gris, sugga, ko, får, hundarna och
Sixten. Sittande och liggande står de två i sixten_major.py. Framifrån och bakifrån är de ritade i katt_hund.py, faglar.py och
boskap.py. Allt ritas i djurets eget rum med fötterna på y = 0 och nosen åt höger; varje del har en
vridpunkt i samma rum. Maskinerna ligger i maskiner.py och delar atlas med djuren.
"""
from __future__ import annotations

import math

from people.docka import Figur, Pose, Rigg, Rorelse, Skelett
from people.dockstil import Duk, ljusare, morkare, oval, prickigt
from people.rorelser import nyckla
from animals.vyer import Rakt, ledat, rorelserna_rakt

TAU = math.tau
RIGG = Rigg("djur", "djur@2x.png")


def docka(namn: str, delar: dict, ordning: list[str], rorelser: dict[str, Rorelse], hojd: float, figurer: dict | None = None, barn=None, hall="", arbete="ata",
          slag="sla", skugga: float = 60, skugga_x: float = 0, rigg: Rigg | None = None, rakt: Rakt | None = None) -> None:
    """
    delar: del -> (förälder, vridpunkt, ritfunktion eller None). figurer: fler figurer på samma skelett,
    namn -> {del: ritfunktion} med det som skiljer. rigg: en annan atlas än djurens (art/gomt/figurer.py).
    rakt: djuret framifrån och bakifrån (vyer.py). Det som skiljer en figur åt där heter "fram:huvud", "bak:kropp".
    """
    rigg = rigg or RIGG
    sk = Skelett(namn, {}, {}, matt={})
    rigg.skelett[namn] = sk
    rigg.rorelser[namn] = rorelser
    vyerna = {"sida": (delar, ordning)} | (rakt.vyer if rakt else {})
    for vy, (dd, ordn) in vyerna.items():
        sk.ben[vy], sk.ordning[vy], prev = ledat(dd), ordn, {k: pivot for k, (_, pivot, _r) in dd.items()}
        if vy == "sida":
            sk.matt |= prev
        else:
            sk.matt[vy] = prev
    if rakt:
        rorelserna_rakt(rorelser)
    for fn, byt in (figurer or {namn: {}}).items():
        alla = {}
        for vy, (dd, _) in vyerna.items():
            d = alla[vy] = {}
            for k, (_f, pivot, rita) in dd.items():
                nyckel = k if vy == "sida" else f"{vy}:{k}"
                f = byt.get(nyckel, rita)
                if f is None:
                    continue
                eget = nyckel in byt or namn == fn
                dn = rigg.del_(f"{fn if eget else namn}_{nyckel.replace(':', '_')}", f, 60)
                d[k] = (dn, 1, -pivot[0], -pivot[1])
        rigg.figurer[fn] = Figur(fn, namn, alla, hall, arbete, slag, hojd, barn or [], skugga=skugga, skugga_x=skugga_x, skugga_rakt=rakt.skugga if rakt else ())


def _piv(p: Pose, k):
    return p.sk.matt[k] if p.vy == "sida" else p.sk.matt[p.vy][k]


def _mark(p: Pose, fotter: list[tuple[str, float, float]], hopp=0.0) -> None:
    """fotter: (del, x, y) i djurets rum i vila."""
    lag = max(p.punkt(k, x - _piv(p, k)[0], y - _piv(p, k)[1])[1] for k, x, y in fotter)
    p.v["kropp"][2] -= lag + hopp


# ---------------------------------------------------------------------------
# Höna


def _hona_kropp(farg):
    def rita(c: Duk):
        c.form([(-19, -20), (-27, -31), (-31, -40), (-24, -41), (-20, -36), (-17, -42), (-12, -38), (-9, -29), (0, -27), (9, -28), (15, -22), (14, -13), (5, -7), (-8, -7), (-16, -12)],
               farg, 1.6)
        c.strek([(-25, -37), (-20, -29)], 0.8, opacity=0.6)
        c.strek([(-17, -37), (-15, -29)], 0.8, opacity=0.6)
    return rita


def _hona_vinge(farg):
    def rita(c: Duk):
        c.form([(5, -23), (-4, -25), (-13, -22), (-18, -16), (-11, -14), (-12, -11), (-3, -12), (4, -15)], ljusare(farg, 0.2) if farg != "hona_vit" else "#e4dcc8", 1.2, skugga=0.2)
        c.strek([(-11, -16), (-5, -18)], 0.8, opacity=0.6)
    return rita


def _hona_huvud(farg):
    def rita(c: Duk):
        c.form([(13, -45), (13, -52), (17, -49), (19, -54), (22, -49), (26, -51), (25, -44)], "kam", 1.2, skugga=0.1)
        c.form([(3, -26), (8, -35), (12, -44), (19, -47), (26, -43), (26, -37), (21, -32), (18, -24), (12, -18), (5, -19)], farg, 1.6)
        c.form([(24, -34), (28, -31), (26, -25), (22, -28)], "kam", 1.1, skugga=0)
        c.form([(25.5, -42, 1), (34, -37.5, 1), (25.5, -35, 1)], "nabb", 1.2, skugga=0.1)
        c.dot(21.5, -40.5, 1.7)
        c.dot(22, -41.2, 0.5, "#ffffff")
    return rita


def fingerborg(c: Duk):
    c.form([(8.5, -45, 1), (11, -60), (18, -63), (25, -60), (28, -47, 1), (18, -44)], "#b9bdc0", 1.6, monster=prickigt("#6f7378", 4.2, 0.9))
    c.form([(6.5, -47), (18, -45.5), (29.5, -49), (29.5, -45.5), (18, -41.5), (7, -43)], "#d3d6d8", 1.3, skugga=0.1)
    c.strek([(13, -57), (12, -50)], 1.6, "#ffffff", 0.9)


def _fagelben(x, farg="nabb", y0=-10, s=1.0):
    def rita(c: Duk):
        c.band([(x, y0), (x + 0.5, -1.5)], 2.0 * s, farg, 0.8)
        c.band([(x - 2 * s, -0.8), (x + 6 * s, -0.8)], 1.8 * s, farg, 0.8)
    return rita


def _fagel_ga(hopp=1.5, A=34, nick=6):
    def rita(p: Pose, t: float):
        f = TAU * t
        for k, fas in (("ben1", f), ("ben2", f + math.pi)):
            p.vrid(k, -A * math.cos(fas))
            p.skala(k, 1, 1 - 0.3 * max(0, -math.sin(fas)))
        p.v["kropp"][0] = 3 * math.sin(f)
        p.v["kropp"][2] = -hopp * abs(math.sin(f))
        # Huvudet stannar kvar och rycker fram, som på riktiga höns
        p.lagg("huvud", 4 * math.cos(f * 2), nick * 0.5 * math.sin(f * 2), 0)
        p.vrid("vinge", 5 * math.sin(f * 2))
    return rita


def _hona_vila(p: Pose, t: float):
    p.lagg("huvud", nyckla(t, (0, 0), (0.2, 0), (0.25, -8), (0.45, -8), (0.5, 6), (0.7, 6), (0.75, 0)))
    p.vrid("vinge", 3 * max(0, math.sin(TAU * t * 2)))


def _hona_sova(p: Pose, t: float):
    """Sover på stående fot: huvudet på bröstet, och hela hönan vajar. Ibland är hon nära att trilla."""
    vaj = math.sin(TAU * t) + 1.6 * nyckla(t, (0, 0), (0.7, 0), (0.78, 1), (0.84, -0.3), (0.9, 0))
    p.vrid("kropp", 5 * vaj)
    for k in ("ben1", "ben2"):
        p.vrid(k, -5 * vaj)
    p.lagg("huvud", 44 + 6 * vaj, 1, 8)
    p.skala("vinge", 1, 1 + 0.05 * math.sin(TAU * t * 2))


def _hona_pick(p: Pose, t: float):
    n = nyckla(t, (0, 0), (0.15, 1), (0.25, 0.75), (0.35, 1), (0.45, 0.75), (0.55, 1), (0.75, 0), (1, 0))
    p.vrid("kropp", 26 * n)
    for k in ("ben1", "ben2"):
        p.vrid(k, -26 * n)
    p.vrid("huvud", 48 * n)


def _hona_hotar(p: Pose, t: float):
    """I närstrid: uppburrad, med vingarna ut och näbben före, och hon trampar."""
    f = math.sin(TAU * t * 2)
    p.vrid("kropp", 7 + 2 * f)
    for k, d in (("ben1", 0.0), ("ben2", 0.5)):
        p.vrid(k, -7 - 2 * f)
        p.skala(k, 1, 1 - 0.22 * max(0, math.sin(TAU * (t * 3 + d))))
    p.lagg("huvud", 10 + 9 * nyckla((t * 2) % 1, (0, 0), (0.2, 1), (0.5, 0), (1, 0)), 2, 1)
    p.vrid("vinge", 34 + 14 * math.sin(TAU * t * 4))


def _hona_nyps(p: Pose, t: float):
    """Slut på ägg: ett skutt på stället med vingarna i vädret, och näbben fram."""
    a = nyckla(t, (0, 0.0), (0.3, -0.5), (0.5, 1.0), (0.66, 0.8), (1, 0.0))
    upp = max(0, nyckla(t, (0, 0.0), (0.3, 0.0), (0.5, 1.0), (0.75, 0.0), (1, 0.0)))
    p.vrid("kropp", 7 + 15 * a)
    p.lagg("kropp", 0, 0, -7 * upp)
    for k in ("ben1", "ben2"):
        p.vrid(k, -7 - 22 * a)
    p.lagg("huvud", 10 + 26 * max(0, a), 6 * max(0, a), 3 * max(0, a))
    p.vrid("vinge", 34 + 50 * upp + 12 * math.sin(TAU * t * 3))


def _hona_kast(p: Pose, t: float):
    a = nyckla(t, (0, 0.0), (0.3, -1.0), (0.42, -1.0), (0.58, 1.2), (0.8, 0.6), (1, 0))
    p.vrid("kropp", 9 * a)
    p.v["kropp"][2] = -6 * max(0, a)
    for k in ("ben1", "ben2"):
        p.vrid(k, -9 * a)
    p.vrid("huvud", -12 * a)
    p.vrid("vinge", 60 + 95 * (-a))



def _hona():
    from animals import faglar
    v = "hona_vit"
    delar = {
        "kropp": (None, (0, -10), _hona_kropp(v)),
        "ben1": ("kropp", (2, -10), _fagelben(2)),
        "ben2": ("kropp", (-3, -10), _fagelben(-3)),
        "huvud": ("kropp", (8, -24), _hona_huvud(v)),
        "hatt": ("huvud", (18, -45), None),
        "vinge": ("kropp", (4, -20), _hona_vinge(v)),
        "verktyg": ("vinge", (-16, -15), None),
    }
    ror = {"ga": Rorelse(_fagel_ga(), 6, 26), "vila": Rorelse(_hona_vila, 24, fart=8), "ata": Rorelse(_hona_pick, 14), "sova": Rorelse(_hona_sova, 40, fart=8), "hotar": Rorelse(_hona_hotar, 24), "nyps": Rorelse(_hona_nyps, 10, om=False, slag=5),
           "sla": Rorelse(_hona_kast, 10, om=False, verktyg="agg", verktyg_till=5, slag=5)}
    brun = "hona_brun"
    byt = {"kropp": _hona_kropp(brun), "huvud": _hona_huvud(brun), "vinge": _hona_vinge(brun)}
    faglar.honans(ror)
    byt |= faglar.byten(faglar.honan_i, brun)
    borg = {"hatt": fingerborg} | faglar.plagg("hatt", lambda _: faglar.fingerborg)
    docka("hona", delar, ["ben2", "kropp", "ben1", "huvud", "hatt", "verktyg", "vinge"], ror, 55,
          {"hona": {}, "hona_brun": byt, "honschocktruppen": borg, "honschocktruppen_2": byt | borg}, skugga=52, rakt=faglar.honan())
    from people.attribut import agg
    RIGG.del_("agg", agg, 60)


# ---------------------------------------------------------------------------
# Gås

GAS = "#f1ede2"


# Torpets gäss är lantras: vita med brun sadel och brunt huvud, eller grå rakt igenom.
BRUNGAS, GRAGAS = "#8d7a62", "#a8a092"


def _gaskropp(farg, sadel=None):
    def rita(c):
        q = c.form([(-25, -30), (-38, -36), (-36, -29), (-30, -20), (-18, -12), (0, -10), (15, -14), (22, -24), (18, -35), (4, -37), (-12, -36)], farg, 1.7)
        if sadel:
            with c.klipp(q):
                c.yta([(-34, -40), (8, -42), (14, -33), (2, -25), (-20, -22), (-32, -26)], sadel)
            c.kontur(q, 1.5)
    return rita


def _gasvinge(farg):
    def rita(c):
        c.form([(12, -30), (0, -34), (-16, -32), (-31, -27), (-22, -24), (-24, -20), (-13, -20), (-13, -16), (2, -18), (11, -23)], farg, 1.4)
        for a in ([(-20, -26), (-6, -28)], [(-12, -21), (0, -24)]):
            c.strek(a, 0.8, opacity=0.6)
    return rita


def _gashuvud(farg, topp=None):
    def rita(c):
        q = c.form([(8, -28), (14, -42), (13, -56), (15, -67), (24, -71), (31, -66), (30, -59), (24, -56), (24, -44), (23, -28), (16, -21)], farg, 1.7)
        if topp:
            with c.klipp(q):
                c.yta([(10, -74), (34, -74), (34, -56), (25, -54), (24, -46), (12, -44)], topp)
            c.kontur(q, 1.5)
        c.form([(30, -67), (37, -63), (44, -60), (43, -57.5), (30, -58)], "#e08a3a", 1.4, skugga=0.12)
        c.strek([(31, -61), (42, -59.6)], 0.8)
        c.dot(24.5, -64.5, 1.8)
        c.strek([(21, -69), (27, -68)], 1.3)
    return rita


def sassnipa(c: Duk):
    """Hjälmen på en av Torpets gäss: såssnipan som var dukad åt den."""
    c.band([(8, -72), (0, -76), (-3, -84), (5, -88), (10, -82)], 2.5, "#f4efe2", 1.0)
    c.form([(15, -68.4), (13, -71, 1), (28, -71, 1), (27, -68), (21, -66.6)], "#f4efe2", 1.2, skugga=0.2)
    c.form([(5.4, -82, 1), (20, -79.6), (34, -81), (43, -86.6, 1), (41, -78), (33, -71), (24, -69), (12, -70.4), (6.4, -75)], "#f4efe2", 1.5, skugga=0.24)
    c.form([(8, -81.8), (20, -79.4), (34, -80.6), (26, -84.4), (14, -84.6)], "#8a5a34", 1.0, skugga=0.1)       # sås kvar
    c.strek([(6.6, -77.6), (20, -75.2), (38, -79)], 1.8, "#6f8fb4", spets=False)
    c.form([(38, -80.6), (41.4, -76), (40.4, -72.6), (38, -73.4)], "#8a5a34", 0.7, skugga=0)       # och en droppe i pipen


def rosett(c: Duk):
    """Första pris på lantbruksutställningen, i blått och gult."""
    for x, y in ((14, -12), (22, -13)):
        c.form([(18, -23), (x - 2, y + 2, 1), (x + 1, y - 1, 1), (x + 4, y + 2, 1), (21, -23)], "#3f66a0", 1.0, skugga=0.1)
    kant = []
    for i in range(16):
        a, r = TAU * i / 16, 7.6 if i % 2 else 6.2
        kant.append((18.4 + r * math.cos(a), -25.4 + r * math.sin(a)))
    c.form(kant, "#3f66a0", 1.2, skugga=0.12)
    c.form(oval(18.4, -25.4, 3.8, 3.8), "#e6bf45", 1.0, skugga=0.1)


def _utan(delar, *namn):
    return {k: v for k, v in delar.items() if k not in namn}


def _gas():
    from animals import faglar

    def band(c):
        """Halsduken som stridsgässen har: vit här, färgas i spelet så att man ser vems de är."""
        c.form([(10, -44, 1), (18, -41), (26, -45, 1), (26, -38, 1), (18, -34), (11, -37, 1)], "#ffffff", 1.5, skugga=0.12)
        c.form([(12, -39, 1), (4, -34), (-2, -25, 1), (6, -24, 1), (12, -31), (17, -36, 1)], "#ffffff", 1.4, skugga=0.12)

    def halsband(c):
        """Paradgåsens sidenband, knutet i nacken. Vitt här och färgat i spelet."""
        c.form([(11, -40), (2, -48), (-3, -42), (2, -36), (10, -36)], "#ffffff", 1.3, skugga=0.14)
        c.form([(12, -37), (5, -30), (7, -23, 1), (13, -27), (15, -35)], "#ffffff", 1.2, skugga=0.12)
        c.form([(11, -42, 1), (18, -40), (25, -42, 1), (25, -36, 1), (18, -34), (11, -36, 1)], "#ffffff", 1.4, skugga=0.12)

    def ga(p, t):
        _fagel_ga(1.0, 28, 4)(p, t)
        p.v["kropp"][0] = 6 * math.sin(TAU * t)

    def vila(p, t):
        p.vrid("huvud", nyckla(t, (0, 0), (0.3, 0), (0.4, 14), (0.6, 14), (0.7, 0)))

    def beta(p, t):
        n = nyckla(t, (0, 0), (0.2, 1), (0.8, 1), (1, 0))
        p.vrid("kropp", 12 * n)
        for k in ("ben1", "ben2"):
            p.vrid(k, -12 * n)
        p.vrid("huvud", (92 + 6 * math.sin(TAU * t * 4)) * n)

    def vas(p, t):
        """Väser och hugger: halsen rakt fram, vingarna ut."""
        a = nyckla(t, (0, 0.3), (0.25, 0.0), (0.5, 1.0), (0.7, 0.9), (1, 0.3))
        p.vrid("kropp", 4 - 8 * a)
        for k in ("ben1", "ben2"):
            p.vrid(k, -4 + 8 * a)
        p.lagg("huvud", 22 + 48 * a, 7 * a, 2 * a)
        p.vrid("vinge", 25 + 55 * a + 10 * math.sin(TAU * t * 3))

    def hotar(p, t):
        """Mellan huggen: halsen lågt och framåt som en orm, vingarna ut, och hon trampar."""
        orm = math.sin(TAU * t * 2)
        p.vrid("kropp", -2 + 1.5 * orm)
        for k, f in (("ben1", 0.0), ("ben2", 0.5)):
            p.vrid(k, 2 - 1.5 * orm)
            p.skala(k, 1, 1 - 0.2 * max(0, math.sin(TAU * (t * 3 + f))))
        p.lagg("huvud", 46 + 7 * orm, 5 + 2 * orm, 1)
        p.vrid("vinge", 54 + 12 * math.sin(TAU * t * 4))

    delar = {
        "kropp": (None, (0, -14), _gaskropp(GAS)),
        "ben1": ("kropp", (3, -14), _fagelben(3, "#e08a3a", -14, 1.4)),
        "ben2": ("kropp", (-4, -14), _fagelben(-4, "#e08a3a", -14, 1.4)),
        "huvud": ("kropp", (15, -28), _gashuvud(GAS)),
        "hatt": ("huvud", (22, -70), None),
        "vinge": ("kropp", (10, -30), _gasvinge("#cfc8b8")),
        "band": ("huvud", (18, -40), None),
        "rosett": ("kropp", (18, -26), None),
    }
    marten = {"kropp": _gaskropp(GAS, BRUNGAS), "vinge": _gasvinge("#7d6b55"), "huvud": _gashuvud(GAS, BRUNGAS), "band": band} | faglar.gasbyten(GAS, BRUNGAS, BRUNGAS, "#7d6b55") | faglar.HALSDUK
    gra = {"kropp": _gaskropp(GRAGAS), "vinge": _gasvinge("#857c6e"), "huvud": _gashuvud(GRAGAS), "band": band} | faglar.gasbyten(GRAGAS, None, None, "#857c6e") | faglar.HALSDUK
    utan = ("band", *faglar.HALSDUK)
    ror = {"ga": Rorelse(ga, 6, 34), "vila": Rorelse(vila, 24, fart=8), "ata": Rorelse(beta, 20), "hotar": Rorelse(hotar, 24), "sla": Rorelse(vas, 10, om=False, slag=5)}
    faglar.gasens(ror)
    docka("gas", delar, ["ben2", "kropp", "ben1", "huvud", "hatt", "band", "rosett", "vinge"], ror, 72,
          {"gas": {}, "gas_marten": marten | {"hatt": sassnipa} | faglar.SASSNIPA, "gas_marten_2": gra, "gas_marten_3": marten, "gas_gra": _utan(gra, *utan), "gas_brun": _utan(marten, *utan),
           "gas_parad": {"band": halsband, "rosett": rosett} | faglar.SIDENBAND | faglar.ROSETT}, skugga=66, rakt=faglar.gasen(GAS))
    RIGG.figurer["gas_marten"].hojd = 88        # med såssnipan


# ---------------------------------------------------------------------------
# Fyrbenta

def _gangart(fotter, A=26, lyft=0.24, gung=2.0, nick=4.0, trav=True, hopp=0.0, svans=8):
    """Fyra ben: ben1 och ben2 fram (nära, bort), ben3 och ben4 bak."""
    faser = {"ben1": 0, "ben4": 0, "ben2": 0.5, "ben3": 0.5} if trav else {"ben3": 0, "ben1": 0.25, "ben4": 0.5, "ben2": 0.75}

    def rita(p: Pose, t: float):
        for k, f0 in faser.items():
            f = TAU * (t + f0)
            sving = max(0, -math.sin(f))
            p.vrid(k, -A * math.cos(f))
            p.skala(k, 1, 1 - lyft * sving)
            if k + "u" in p.b:
                p.vrid(k + "u", (34 if k in ("ben1", "ben2") else 26) * sving)
        p.v["kropp"][0] = gung * math.sin(TAU * t * 2)
        _mark(p, fotter, hopp * abs(math.sin(TAU * t * 2)))
        p.vrid("huvud", nick * math.sin(TAU * t * 2 + 1))
        if "svans" in p.b:
            p.vrid("svans", svans * math.sin(TAU * t * 2))
    return rita


def _sprang(fotter, A=46, hopp=8):
    """Språng: frambenen och bakbenen parvis, ryggen gungar."""
    def rita(p: Pose, t: float):
        f = TAU * t
        for k, d in (("ben1", 0.0), ("ben2", 0.09), ("ben3", 0.46), ("ben4", 0.55)):
            g = TAU * (t + d)
            p.vrid(k, -A * math.cos(g))
            if k + "u" in p.b:      # suggan har hela ben
                p.vrid(k + "u", (40 if k in ("ben1", "ben2") else 30) * max(0, -math.sin(g)))
        p.v["kropp"][0] = 9 * math.sin(f + 0.6)
        _mark(p, fotter, hopp * max(0, math.sin(f + 1.2)))
        p.vrid("huvud", -7 * math.sin(f + 0.6))
        if "svans" in p.b:
            p.vrid("svans", -20 + 12 * math.sin(f))
    return rita


def _sta(titt=6, svans=10):
    def rita(p: Pose, t: float):
        p.vrid("huvud", titt * nyckla(t, (0, 0), (0.3, 0), (0.4, 1), (0.6, 1), (0.7, 0)))
        if "svans" in p.b:
            p.vrid("svans", svans * math.sin(TAU * t * 2))
        p.v["huvud"][2] = 0.6 * math.sin(TAU * t)
    return rita


def _beta(vinkel, ned=0, tugg=5):
    def rita(p: Pose, t: float):
        n = nyckla(t, (0, 0), (0.15, 1), (0.85, 1), (1, 0))
        p.vrid("huvud", (vinkel + tugg * math.sin(TAU * t * 5)) * n)
        p.v["huvud"][2] = ned * n
        if "svans" in p.b:
            p.vrid("svans", 10 * math.sin(TAU * t * 2))
    return rita


def _buffa(langd=12, vinkel=10, sats=0.6):
    """Springer på med huvudet först. sats: hur långt bakåt det tar sats, mot utfallet."""
    def rita(p: Pose, t: float):
        a = nyckla(t, (0, 0.0), (0.28, -sats), (0.5, 1.0), (0.7, 0.8), (1, 0))
        p.v["kropp"][1] = langd * a
        p.v["kropp"][0] = 5 * a
        p.vrid("huvud", vinkel * a)
        for k in ("ben1", "ben2", "ben3", "ben4"):
            p.vrid(k, 18 * a - 5 * a)
    return rita


def _klovben(x, y0, w, farg, klov="#4a3b30", hov=5.0):
    def rita(c: Duk):
        # Öppen upptill, så att benet växer ihop med kroppen
        c.lem(x, y0 - w * 0.1, -hov, w * 1.2, w * 0.84, farg, topp=False, skugga=0.15)
        c.form([(x - w * 0.46, -hov, 1), (x + w * 0.46, -hov, 1), (x + w * 0.62, 0, 1), (x - w * 0.5, 0, 1)], klov, 1.3, skugga=0.1)
    return rita


SKAR = "#e8b0a0"


def _grisdelar(farg, flackar=None, sugga=False):
    def kropp(c):
        pts = [(-41, -40), (-36, -52), (-20, -58), (4, -58), (24, -54), (34, -42), (33, -26), (22, -14), (0, -10), (-24, -12), (-38, -22)]
        q = c.form(pts, farg, 1.7)
        if flackar:
            with c.klipp(q):
                for x, y, rx, ry in ((-22, -52, 12, 9), (6, -20, 9, 7), (20, -50, 8, 8)):
                    c.yta(oval(x, y, rx, ry), flackar)
            c.ink(q, closed=True, width=1.4, amp=0.4)
        if sugga:
            for x in (-16, -8, 0, 8):
                c.form([(x - 2.4, -11), (x + 2.4, -11), (x, -5.5)], ljusare(farg, 0.1), 1.0, skugga=0)
        c.strek([(-27, -44), (-33, -36), (-31, -26)], 0.9, opacity=0.5)

    def huvud(c):
        c.form([(20, -51), (29, -55), (42, -51), (50, -43), (51, -31), (43, -24), (30, -22), (20, -30)], farg, 1.7)
        c.form([(48, -45), (56, -44), (58, -36), (55, -29), (48, -29)], blandskar(farg), 1.4, skugga=0.12)
        c.dot(54, -39.5, 1.2)
        c.dot(54.4, -34.5, 1.2)
        c.dot(41.5, -43, 1.9)
        c.dot(42.2, -43.8, 0.6, "#ffffff")
        c.strek([(38, -47.5), (44, -47)], 1.2)
        c.strek([(50, -27.5), (45, -26), (42, -28)], 1.1)
        c.glaze(oval(42, -34, 4, 3), "hud_rod", 0.5, 1.0)
        if sugga:
            c.form([(24, -53), (33, -54), (41, -46), (41, -36), (34, -39), (27, -45)], morkare(farg, 0.1), 1.4)
        else:
            c.form([(25, -51), (24, -62, 1), (35, -55), (35, -49)], morkare(farg, 0.08), 1.4)

    def svans(c):
        c.strek([(-39, -42), (-46, -46), (-50, -41), (-46, -37), (-43, -42), (-48, -49), (-54, -48)], 2.4, morkare(farg, 0.25))
        c.strek([(-39, -42), (-46, -46), (-50, -41), (-46, -37), (-43, -42), (-48, -49), (-54, -48)], 1.0, ljusare(farg, 0.1))

    return {
        "kropp": (None, (0, -20), kropp),
        "ben1": ("kropp", (22, -20), _klovben(22, -21, 14, farg)),
        "ben2": ("kropp", (15, -20), _klovben(15, -21, 13, morkare(farg, 0.18))),
        "ben3": ("kropp", (-24, -20), _klovben(-24, -23, 15, farg)),
        "ben4": ("kropp", (-31, -20), _klovben(-31, -21, 13, morkare(farg, 0.18))),
        "huvud": ("kropp", (26, -38), huvud),
        "svans": ("kropp", (-39, -42), svans),
    }


def blandskar(f):
    return morkare("#eaa598", 0.04) if f else f


GRISFOT = [("ben1", 22, 0), ("ben2", 15, 0), ("ben3", -24, 0), ("ben4", -31, 0)]
GRISORDNING = ["svans", "ben2", "ben4", "kropp", "ben1", "ben3", "huvud"]


def _grisar():
    from animals import boskap
    ror = {"ga": Rorelse(_gangart(GRISFOT, 27, nick=5, hopp=1), 8, 44), "vila": Rorelse(_sta(), 24, fart=8), "ata": Rorelse(_beta(30, 6), 20),
           "sla": Rorelse(_buffa(), 10, om=False, slag=5)}
    boskap.grisens(ror)
    docka("gris", _grisdelar(SKAR), GRISORDNING, ror, 60, {"gris": {}, "gris_flackig": {"kropp": _grisdelar(SKAR, "#8d6a5c")["kropp"][2]} | boskap.grisbyten(SKAR, "#8d6a5c")}, skugga=104, rakt=boskap.grisen())


def _forstora(delar: dict, s: float) -> dict:
    """Samma djur, större, utan att linjerna blir tjockare än de andras."""
    ut = {}
    for k, (far, piv, rita) in delar.items():
        def stor(c, rita=rita):
            with c.group(f"scale({s})"):
                rita(c)
        ut[k] = (far, (piv[0] * s, piv[1] * s), stor if rita else None)
    return ut


def pa_sig(figur: Figur, plagg: dict, namn: str) -> dict:
    """Samma djur med något på sig: vy -> {del: ritfunktion}. Svaret är den nya figurens delar."""
    sk, delar = RIGG.skelett[figur.skelett], {}
    for vy, d in figur.delar.items():
        delar[vy] = dict(d)
        for k, r in plagg.get(vy, {}).items():
            x, y = sk.matt[k] if vy == "sida" else sk.matt[vy][k]
            delar[vy][k] = (RIGG.del_(f"{namn}_{k}" if vy == "sida" else f"{namn}_{vy}_{k}", r, 60), 1, -x, -y)
    return delar


def _suggor():
    from animals import boskap
    from animals.boskap import VAKEN
    s = 1.32
    d = _grisdelar("#dfa593", "#7d5a4c", sugga=True)
    d = _forstora(d, s)

    def sadel(c):
        c.form([(-29, -77), (-12, -79), (7, -77), (9, -58), (6, -46), (-10, -43), (-27, -46), (-31, -60)], "#8a5a34", 1.7)
        c.strek([(-26, -50), (-10, -47), (4, -50)], 1.0, "#e0c48c", 0.9)
        c.band([(-11, -44), (-10, -30), (-10, -17)], 3.0, "#5e3d26", 1.0)

    def grimma(c):
        c.band([(56, -60), (59, -48), (55, -34)], 2.4, "#5e3d26", 0.9)
        c.band([(59, -48), (44, -52), (28, -66)], 2.0, "#5e3d26", 0.9)

    d["sadel"] = ("kropp", (0, -60), None)
    d["grimma"] = ("huvud", (34, -50), None)
    d["sits"] = ("kropp", (-15, -76), None)
    fot = [(k, x * s, 0) for k, x, _ in GRISFOT]
    galopp = _gangart(fot, 34, gung=4.5, nick=7, hopp=4)

    def bokar(p: Pose, t: float):
        """Mellan stötarna: trynet i backen, och framklöven krafsar. Ryttaren har lansen fälld."""
        skrap = nyckla((t * 3) % 1, (0, 0.0), (0.3, 1.0), (0.75, -1.0), (1, 0.0))
        p.vrid("huvud", 17 + 3 * math.sin(TAU * t * 4))
        p.v["huvud"][2] = 4
        p.vrid("ben1", -22 * skrap)
        p.skala("ben1", 1, 0.9 - 0.08 * skrap)
        p.vrid("svans", 14 * math.sin(TAU * t * 3))

    def vaken(p: Pose, t: float):
        """En fiende är nära nog att storma: huvudet sänkt, två krafsningar med framklöven och så en stund stilla."""
        skrap = nyckla(t, *VAKEN)
        p.vrid("huvud", 9 + 1.5 * math.sin(TAU * t * 2))
        p.v["huvud"][2] = 2
        p.vrid("ben1", -18 * skrap)
        p.skala("ben1", 1, 0.95 - 0.05 * abs(skrap) if skrap else 1)
        p.vrid("svans", 10 * math.sin(TAU * t * 4))

    ror = {"ga": Rorelse(_gangart(fot, 27, nick=5), 8, 58), "vila": Rorelse(_sta(), 24, fart=8), "ata": Rorelse(_beta(30, 8), 20),
           "sla": Rorelse(_buffa(13, 14, 0.2), 10, om=False, slag=5), "hotar": Rorelse(bokar, 24), "vaken": Rorelse(vaken, 48), "galopp": Rorelse(galopp, 8, 78),
           "storma": Rorelse(_sprang(fot, 46, 10), 8, 124)}
    ordn = ["svans", "ben2", "ben4", "kropp", "ben1", "ben3", "sadel", "huvud", "grimma", "barn1"]
    boskap.grisens(ror, stor=True)
    docka("sugga", d, ordn, ror, 80, skugga=138, rakt=boskap.suggan("#dfa593", "#7d5a4c", lambda delar: _forstora(delar, s)))
    f = RIGG.figurer["sugga"]
    delar = pa_sig(f, {"sida": {"sadel": sadel, "grimma": grimma}, "fram": boskap.suggans_sele("fram"), "bak": boskap.suggans_sele("bak")}, "sugga")
    RIGG.figurer["flaskkavalleriet"] = Figur("flaskkavalleriet", "sugga", delar, "", "vila", "sla", 170, [
        {"plats": "barn1", "ben": "sits", "figur": "s_ryttare", "x": 0, "y": 0, "rorelser": {"*": "rida", "sla": "rida_sla", "hotar": "rida_falld", "vila": "rida_still", "storma": "rida_storma", "vaken": "rida_vaken"}}], gang="galopp", skugga=138, skugga_rakt=f.skugga_rakt)


def _ko():
    from animals import boskap
    BRUN, VIT = "#a5593a", "#f1e9da"

    def kropp(c):
        # Höftbenet sticker upp, ryggen svankar och magen hänger
        q = c.form([(-62, -84), (-61, -96), (-51, -102), (-41, -96), (-20, -93), (8, -94), (30, -100), (45, -102), (54, -92), (56, -74), (46, -52), (22, -40), (-10, -37), (-38, -43), (-58, -58)], VIT, 1.8)
        with c.klipp(q):
            c.yta([(-64, -104), (-22, -106), (-12, -84), (-24, -62), (-48, -56), (-68, -66)], BRUN)
            c.yta([(8, -106), (60, -108), (62, -66), (40, -58), (20, -70), (14, -88)], BRUN)
            c.yta(oval(-2, -50, 10, 7), BRUN)
        c.skugga(q, 0.25)
        c.kontur(q, 1.65)
        c.form([(-40, -47), (-22, -43), (-20, -33), (-29, -29), (-39, -34)], "#eab5a4", 1.5)
        for x in (-34, -26):
            c.form([(x - 2, -31), (x + 2, -31), (x + 1.4, -24), (x - 1.4, -24)], "#eab5a4", 1.1, skugga=0)
        c.strek([(-46, -92), (-52, -78), (-49, -64)], 1.0, opacity=0.5)

    def huvud(c):
        c.form([(62, -112), (59, -121), (62, -127), (67, -119), (69, -112)], "#e6dcc4", 1.4, skugga=0.1)
        c.form([(38, -99), (52, -112), (66, -114), (78, -106), (88, -90), (90, -79), (82, -74), (70, -78), (62, -86), (52, -70), (40, -66)], BRUN, 1.8)
        c.form([(70, -111), (77, -106), (85, -92), (80, -88), (73, -98)], VIT, 1.0, skugga=0)
        c.form([(82, -91), (91, -87), (94, -79), (88, -72), (78, -74), (77, -83)], "#e9b9a6", 1.5, skugga=0.12)
        c.dot(89.5, -83, 1.6)
        c.strek([(91, -76), (84, -75.5), (80, -78)], 1.1)
        c.form([(58, -108), (48, -114), (42, -109), (48, -102), (57, -101)], BRUN, 1.4)
        c.form(oval(72.5, -99, 3, 3.4), "#ffffff", 1.0, skugga=0)
        c.dot(73.4, -98.6, 1.9)
        c.strek([(68.6, -101), (73, -103), (77, -100.4)], 1.5)
        c.band([(41, -97), (50, -84), (54, -73)], 3.4, "#6b4630", 1.0)
        c.form([(50, -73, 1), (58, -73, 1), (60, -61, 1), (48, -61, 1)], "#d0a64a", 1.4)
        c.dot(54, -59.5, 2)

    def svans(c):
        c.band([(-60, -90), (-69, -78), (-69, -60), (-66, -48)], 3.2, VIT, 1.2)
        c.form([(-69, -50), (-63, -50), (-60, -38), (-66, -30), (-72, -38)], BRUN, 1.4)

    def ben(x, farg, bak):
        def ovre(c):
            c.form([(x - 9, -56), (x + 9, -56), (x + 6.5, -30), (x + 5.5, -25), (x - 5.5, -25), (x - 6, -32)] if not bak else
                   [(x - 12, -62), (x + 11, -60), (x + 7, -34), (x + 5, -25), (x - 6, -25), (x - 8, -34)], farg, 1.6)

        def undre(c):
            c.lem(x, -26, -8, 11.4, 9.6, VIT, topp=False, skugga=0.15)
            c.form([(x - 5.4, -8, 1), (x + 5.4, -8, 1), (x + 7.4, 0, 1), (x - 6, 0, 1)], "#4a3b30", 1.4, skugga=0.1)
        return ovre, undre

    delar = {"kropp": (None, (0, -60), kropp), "huvud": ("kropp", (47, -88), huvud), "svans": ("kropp", (-60, -90), svans)}
    for k, x, bak in (("ben1", 39, 0), ("ben2", 29, 0), ("ben3", -45, 1), ("ben4", -54, 1)):
        o, u = ben(x, BRUN if k in ("ben1", "ben3") else morkare(BRUN, 0.25), bak)
        delar[k] = ("kropp", (x, -54), o)
        delar[k + "u"] = (k, (x, -27), u)
    # Det som bara Rosa har (armedjur.py): mattan, kransen och någon på ryggen
    delar |= {"tacke": ("kropp", (0, -94), None), "sits": ("kropp", (-6, -95), None), "krans": ("huvud", (60, -112), None)}
    fot = [("ben1u", 39, 0), ("ben2u", 29, 0), ("ben3u", -45, 0), ("ben4u", -54, 0)]
    ror = {"ga": Rorelse(_gangart(fot, 19, lyft=0.06, gung=0.8, nick=3, trav=False), 12, 76), "vila": Rorelse(_sta(5, 14), 24, fart=8),
           "ata": Rorelse(_beta(72, 14, 3), 28, fart=8), "sla": Rorelse(_buffa(8, 14), 10, om=False)}
    boskap.kons(ror)
    docka("ko", delar, ["svans", "ben2", "ben2u", "ben4", "ben4u", "kropp", "ben1", "ben1u", "ben3", "ben3u", "tacke", "barn1", "huvud", "krans"], ror, 125, skugga=150, rakt=boskap.kon())


def _far():
    from animals import boskap
    ULL, MORK = "#ddd5c2", "#51473f"

    def lockar(c, pts):
        for _ in range(26):
            x, y = c.rng.uniform(-34, 26), c.rng.uniform(-60, -18)
            c.strek([(x - 3, y), (x - 1, y - 3), (x + 2, y - 1.5), (x + 1, y + 1.4)], 0.9, opacity=0.45)

    def kropp(c):
        bub = []
        for i in range(13):
            a = TAU * i / 13
            for da, r in ((0, 1.0), (0.24, 0.9)):
                bub.append((-4 + 34 * r * math.cos(a + da), -39 + 23 * r * math.sin(a + da)))
        c.form(bub, ULL, 1.7, monster=lockar)

    def huvud(c):
        c.form([(21, -51), (30, -58), (38, -54), (47, -44), (46, -36), (38, -34), (28, -38), (21, -42)], MORK, 1.6)
        c.form([(26, -53), (15, -54), (14, -49), (24, -47)], MORK, 1.3)
        c.form([(18, -56), (22, -64), (30, -65), (36, -59), (32, -53), (24, -52)], ULL, 1.5, monster=None)
        c.dot(36, -48.5, 2.2, "#f4ecd9", 1)
        c.dot(36.7, -48.3, 1.3)
        c.strek([(46, -39), (41, -38)], 1.0, "#e6dcc4")

    def svans(c):
        c.form([(-34, -46), (-43, -44), (-45, -34), (-38, -30), (-33, -36)], ULL, 1.5)

    delar = {"kropp": (None, (0, -24), kropp), "huvud": ("kropp", (22, -46), huvud), "svans": ("kropp", (-34, -44), svans)}
    for k, x in (("ben1", 16), ("ben2", 9), ("ben3", -19), ("ben4", -26)):
        delar[k] = ("kropp", (x, -22), _klovben(x, -24, 8.5, MORK if k in ("ben1", "ben3") else morkare(MORK, 0.3), "#2e2722", 4))
    fot = [("ben1", 16, 0), ("ben2", 9, 0), ("ben3", -19, 0), ("ben4", -26, 0)]
    ror = {"ga": Rorelse(_gangart(fot, 27, hopp=1.2), 8, 42), "vila": Rorelse(_sta(), 24, fart=8), "ata": Rorelse(_beta(48, 9, 4), 24), "sla": Rorelse(_buffa(14, 20), 10, om=False)}
    boskap.farets(ror)
    docka("far", delar, ["svans", "ben2", "ben4", "ben1", "ben3", "kropp", "huvud"], ror, 66, skugga=86, rakt=boskap.faret())


# ---------------------------------------------------------------------------
# Hundarna och Sixten: samma skelett, olika päls


def _hunddelar(farg, mork, vit, halsband, oron="hang", kedja=False, lurvig=False):
    def kropp(c):
        c.form([(-34, -40), (-30, -50), (-10, -51), (12, -53), (26, -52), (31, -40), (25, -26), (8, -24), (-12, -30), (-26, -26), (-35, -32)], farg, 1.7)
        if lurvig:
            for x in range(-26, 24, 7):
                c.strek([(x, -47), (x - 4, -42)], 0.9, opacity=0.6)
                c.strek([(x + 3, -36), (x - 1, -31)], 0.9, opacity=0.5)
        c.form([(20, -40), (29, -42), (27, -27), (19, -27)], vit, 1.0, skugga=0)

    def huvud(c):
        c.form([(15, -46), (20, -60), (28, -70), (40, -72), (48, -65), (46, -57), (37, -50), (31, -38), (20, -38)], farg, 1.7)
        c.form([(43, -66), (53, -62), (61, -58), (60, -52), (50, -49), (41, -52), (39, -59)], vit, 1.5, skugga=0.14)
        c.form([(56, -62), (62, -61.5), (62.5, -57), (57.5, -57)], "nos", 1.2, skugga=0)
        c.strek([(59, -52.5), (52, -52), (47, -54)], 1.1)
        c.dot(43, -63.5, 2.0)
        c.dot(43.8, -64.3, 0.6, "#ffffff")
        c.strek([(39, -67), (43, -69), (47, -67)], 2.0, mork)
        if oron == "hang":
            c.form([(27, -70), (34, -71), (35, -60), (31, -49), (24, -50), (23, -60)], mork, 1.5)
        else:
            c.form([(26, -67), (25, -82, 1), (36, -71)], mork, 1.5)
            c.form([(34, -71), (37, -82, 1), (42, -70)], mork, 1.4)
        c.band([(17, -48), (24, -43), (33, -44)], 4.4, halsband, 1.1)
        if kedja:
            for i in range(4):
                c.ink(oval(19 - i * 3, -40 + i * 6, 2.0, 3.3, 0.4), closed=True, width=1.4)
        else:
            c.form(oval(27, -39, 3.6, 3.8), "#e0b84a", 1.1, skugga=0)

    def kaft(c):
        c.form([(41, -54), (50, -51), (57, -52), (53, -46), (44, -47)], "#8a3a30", 1.3, skugga=0)

    def svans(c):
        if lurvig:
            c.form([(-31, -46), (-42, -52), (-46, -64), (-38, -70), (-33, -62), (-36, -55), (-27, -49)], farg, 1.6)
        else:
            c.form([(-31, -47), (-42, -53), (-50, -65), (-45, -66), (-37, -56), (-28, -50)], farg, 1.5)

    def ben(x, f, bak):
        def ovre(c):
            c.form([(x - (9 if bak else 6), -36), (x + (7 if bak else 6), -36), (x + 4.4, -18), (x - 4.4, -16)], f, 1.5)

        def undre(c):
            tass = f if lurvig else vit
            c.form([(x - 3.6, -5), (x + 3, -6), (x + 8, -3), (x + 8, 0, 1), (x - 3.8, 0, 1)], tass, 1.4, skugga=0.1)
            c.lem(x, -18, -5, 8.4, 6.8, tass, topp=False, skugga=0.12)
        return ovre, undre

    d = {"kropp": (None, (0, -34), kropp), "kaft": ("huvud", (41, -53), None), "huvud": ("kropp", (22, -46), huvud), "svans": ("kropp", (-31, -46), svans)}
    d = {"kropp": d["kropp"], "huvud": d["huvud"], "kaft": ("huvud", (41, -53), kaft), "svans": d["svans"]}
    for k, x, bak in (("ben1", 22, 0), ("ben2", 15, 0), ("ben3", -24, 1), ("ben4", -30, 1)):
        o, u = ben(x, farg if k in ("ben1", "ben3") else morkare(farg, 0.22), bak)
        d[k] = ("kropp", (x, -34), o)
        d[k + "u"] = (k, (x, -18), u)
    return d


HUNDORDNING = ["svans", "ben2", "ben2u", "ben4", "ben4u", "ben3", "ben3u", "kropp", "ben1", "ben1u", "kaft", "huvud", "skall"]
HUNDFOT = [("ben1u", 22, 0), ("ben2u", 15, 0), ("ben3u", -24, 0), ("ben4u", -30, 0)]


def _hundar():
    from animals import katt_hund

    def skall(p, t):
        """Skäller och hugger: kroppen kastas fram, käften öppnas två gånger."""
        a = nyckla(t, (0, 0.0), (0.2, -0.5), (0.45, 1.0), (0.6, 0.5), (0.75, 1.0), (1, 0.0))
        p.v["kropp"][1] = 9 * a
        p.v["kropp"][0] = -7 * a
        p.vrid("huvud", -5 * a)
        p.vrid("kaft", 26 * max(0, a))
        for k in ("ben1", "ben2"):
            p.vrid(k, -16 * max(0, a))
        for k in ("ben3", "ben4"):
            p.vrid(k, 14 * a + 7 * a)
        p.vrid("svans", 12)
        _mark(p, HUNDFOT)

    def sitt(p, t):
        """Sitter vid kojan och håller vakt."""
        p.lagg("kropp", -28, 0, 10)
        for k in ("ben1", "ben2"):
            p.vrid(k, 28)
        for k in ("ben3", "ben4"):
            p.vrid(k, -47)
            p.vrid(k + "u", 85)
            p.skala(k + "u", 1, 0.55)
        p.vrid("huvud", 26 + 7 * nyckla(t, (0, 0), (0.3, 0), (0.4, 1), (0.6, 1), (0.7, 0)))
        p.vrid("svans", 58 + 12 * math.sin(TAU * t * 4))

    def skalla(p, t):
        """Står och skäller: två skall, en paus och ett till. Huvudet kastas upp och strecken kommer ur munnen."""
        a = max(nyckla(t, (0, 0), (0.04, 1), (0.1, 0)), nyckla(t, (0, 0), (0.14, 0), (0.18, 1), (0.24, 0)), nyckla(t, (0, 0), (0.44, 0), (0.48, 1), (0.55, 0)))
        p.v["kropp"][0] = -3 - 5 * a
        p.v["kropp"][1] = 4 * a
        p.vrid("huvud", 4 - 17 * a)
        p.vrid("kaft", 30 * a)
        for k in ("ben1", "ben2", "ben3", "ben4"):
            p.vrid(k, 3 + 5 * a)
        p.vrid("svans", 26 + 5 * math.sin(TAU * t * 6))
        p.skala("skall", max(0.01, a), max(0.01, a))
        _mark(p, HUNDFOT)

    def skall_streck(c):
        for a in ([(66, -66), (76, -73)], [(68, -58), (81, -59)], [(66, -50), (76, -45)]):
            c.strek(a, 2.6, spets=False)

    def utan(rita):
        """Strecken syns bara när han skäller."""
        def ny(p, t):
            rita(p, t)
            p.skala("skall", 0.01, 0.01)
        return ny

    ror = {"ga": Rorelse(_gangart(HUNDFOT, 30, lyft=0.08, nick=5, hopp=2, svans=14), 8, 62), "lunka": Rorelse(_gangart(HUNDFOT, 40, lyft=0.14, gung=3, nick=6, hopp=5, svans=16), 8, 104),
           "spring": Rorelse(_sprang(HUNDFOT, 46, 9), 8, 150), "skalla": Rorelse(skalla, 40, slag=2), "vila": Rorelse(_sta(8, 18), 24, fart=8), "sitta": Rorelse(sitt, 24, fart=8),
           "ata": Rorelse(_beta(62, 16, 4), 20), "sla": Rorelse(skall, 12, om=False, slag=5)}
    for k, q in ror.items():
        if k != "skalla":
            q.rita = utan(q.rita)
    major = _hunddelar("hund_brun", "hund_mork", "katt_vit", "halsband")
    major["skall"] = ("huvud", (60, -58), skall_streck)
    vakt = _hunddelar("#6f6a64", "#3b3530", "#d8cdb8", "#5e3d26", "sta", kedja=True, lurvig=True) | {"skall": major["skall"]}
    katt_hund.hundens(ror)
    docka("hund", major, HUNDORDNING, ror, 78, {"major": {k: v[2] for k, v in major.items()} | katt_hund.hundbyten(katt_hund.MAJOR), "vakthund": {k: v[2] for k, v in vakt.items()} | katt_hund.hundbyten(katt_hund.VAKT)},
          arbete="sitta", skugga=88, rakt=katt_hund.hunden())

    # Sixten: mindre, lång svans, grön halsduk. Inga byxor.
    GRA, RAND = "katt_gra", "katt_rand"

    def rander(xs, y0, y1):
        def rita(c, pts):
            for x in xs:
                c.strek([(x, y0), (x - 2, (y0 + y1) / 2), (x + 1, y1)], 2.6, RAND, 0.9)
        return rita

    def kropp(c):
        c.form([(-26, -30), (-22, -38), (-4, -38), (14, -39), (22, -33), (20, -23), (6, -19), (-14, -20), (-26, -22)], GRA, 1.6, monster=rander((-19, -11, -3, 5, 13), -41, -26))

    def huvud(c):
        c.form([(17, -49), (16, -62, 1), (25, -55)], GRA, 1.4)
        c.form([(28, -56), (34, -62, 1), (36, -50)], GRA, 1.4)
        c.form([(14, -42), (18, -52), (28, -56), (37, -51), (40, -43), (34, -36), (22, -35)], GRA, 1.6, monster=rander((22, 27), -58, -50))
        c.form([(31, -43), (38, -44), (41, -40), (36, -36), (30, -37)], "katt_vit", 1.1, skugga=0)
        c.form([(38.5, -44.5), (42, -44), (40.4, -41.8)], "hud_rod", 0.9, skugga=0)
        c.form(oval(32.5, -46.5, 2.6, 2.4), "halmgult", 1.0, skugga=0)
        c.dot(33.2, -46.4, 1.2)
        c.strek([(29.6, -48.4), (35.6, -48.6)], 1.2)
        c.strek([(37, -39.5), (46, -41)], 0.6, opacity=0.7)
        c.strek([(37, -38.5), (45.5, -37)], 0.6, opacity=0.7)
        c.form([(13, -38), (22, -34), (31, -36), (31, -31), (21, -28), (12, -32)], "mossgront", 1.3)
        c.form([(15, -32), (20, -30), (17, -18), (11, -20)], "mossgront", 1.2)

    def svans(c):
        c.band([(-24, -33), (-35, -36), (-41, -48), (-38, -60), (-42, -67)], 5.2, GRA, 1.3, rund=True)
        for x, y in ((-34, -36), (-40, -46), (-39, -56)):
            c.strek([(x - 2.4, y + 1.6), (x + 2.4, y - 1.6)], 2.0, RAND, spets=False)

    def tass(x, f):
        def ovre(c):
            c.form([(x - 5, -26), (x + 5, -26), (x + 3.4, -13), (x - 3.4, -12)], f, 1.4)

        def undre(c):
            c.form([(x - 2.8, -4), (x + 2.6, -5), (x + 6, -2.5), (x + 6, 0, 1), (x - 3, 0, 1)], "katt_vit", 1.2, skugga=0.1)
            c.lem(x, -13.5, -4, 6.4, 5.6, "katt_vit", ink=1.3, topp=False, skugga=0.1)
        return ovre, undre

    d = {"kropp": (None, (0, -25), kropp), "huvud": ("kropp", (16, -36), huvud), "svans": ("kropp", (-24, -33), svans)}
    for k, x in (("ben1", 15), ("ben2", 9), ("ben3", -16), ("ben4", -21)):
        o, u = tass(x, GRA if k in ("ben1", "ben3") else morkare("#9a958b", 0.22))
        d[k] = ("kropp", (x, -24), o)
        d[k + "u"] = (k, (x, -14), u)
    fot = [("ben1u", 15, 0), ("ben2u", 9, 0), ("ben3u", -16, 0), ("ben4u", -21, 0)]
    def med_svans(rita, upp):
        """Svansen berättar hur han har det: rakt upp när han går sin runda, rakt bak när han smyger eller springer."""
        def ny(p, t):
            rita(p, t)
            p.lagg("svans", upp)
        return ny

    def hukar(p, t):
        """Magen i gräset och blicken rakt fram. Bakdelen vickar, men det blir inget."""
        p.lagg("kropp", 5)
        for k, a in (("ben1", 52), ("ben2", 44), ("ben3", 58), ("ben4", 50)):
            p.vrid(k, a)
            p.skala(k, 1, 0.8)
            p.vrid(k + "u", -a - 5)
            p.skala(k + "u", 1, 0.55)
        _mark(p, fot)
        p.lagg("huvud", -5, 6, 9)
        vick = nyckla(t, (0, 0), (0.5, 0), (0.54, 1), (0.74, 1), (0.8, 0))
        p.v["kropp"][1] = 1.4 * vick * math.sin(TAU * t * 14)
        p.vrid("svans", -62 + 16 * math.sin(TAU * t * 3))

    def smyger(p, t):
        """Lågt och långsamt, ett ben i taget, med svansen rakt bak."""
        for k, f0 in (("ben3", 0), ("ben1", 0.25), ("ben4", 0.5), ("ben2", 0.75)):
            f = TAU * (t + f0)
            sving = max(0.0, -math.sin(f))
            p.vrid(k, 28 - 24 * math.cos(f))
            p.skala(k, 1, 0.8 - 0.1 * sving)
            p.vrid(k + "u", -34 + 30 * sving)
            p.skala(k + "u", 1, 0.7)
        p.v["kropp"][0] = 3 + 1.2 * math.sin(TAU * t * 2)
        _mark(p, fot)
        p.lagg("huvud", 1, 4, 6)
        p.vrid("svans", -58 + 7 * math.sin(TAU * t))

    # Det han har tagit hänger i munnen.
    d["vara"] = ("huvud", (43, -29), None)
    ror = {"ga": Rorelse(med_svans(_gangart(fot, 30, lyft=0.08, nick=3, hopp=1, svans=5), 27), 8, 44),
           "lunka": Rorelse(med_svans(_gangart(fot, 40, lyft=0.14, gung=2, nick=3, hopp=3, svans=6), 14), 8, 76),
           "spring": Rorelse(med_svans(_sprang(fot, 48, 7), -48), 8, 112), "smyg": Rorelse(smyger, 12, 34),
           "huka": Rorelse(hukar, 40, fart=8), "vila": Rorelse(_sta(9, 12), 24, fart=8)}
    katt_hund.kattens(ror)
    docka("sixten", d, ["svans", "ben2", "ben2u", "ben4", "ben4u", "kropp", "ben1", "ben1u", "ben3", "ben3u", "huvud", "vara"], ror, 62, arbete="vila", slag="vila", skugga=68,
          rakt=katt_hund.katten())
    from animals import sixten_major
    sixten_major.samla(docka, d, major)


def _samla():
    _hona()
    _gas()
    _grisar()
    _suggor()
    _ko()
    _far()
    _hundar()
    from animals import armedjur, djursnett, egna, maskiner
    maskiner.samla(RIGG)
    armedjur.samla(RIGG)
    egna.djuren(RIGG)
    djursnett.samla(RIGG)
    egna.maskinerna(RIGG)


def bygg(mapp) -> None:
    """Anropas av art/render.py."""
    RIGG.skriv(mapp)


_samla()
