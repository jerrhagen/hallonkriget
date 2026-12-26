"""
Det djuren och ekipagen hittar på i striden, utöver det vanliga slaget. Folkets egna rörelser står i people/konster.py och det som
de på ryggen och på vagnen gör under tiden i people/pa_ekipage_egna.py.

Varje rörelse börjar som djurets vanliga slag och träffar i samma bildruta. Det egna kommer efteråt, i pausen till nästa slag, så
simuleringen märker ingenting. Vyn väljer när (game/View/Flourishes.cs).

Djuren ritas från sidan, framifrån och bakifrån, och snett räknas ut ur sidovyn (djurmodell.py). Maskinerna är modeller som redan har
alla sina vyer, så där förlängs det vanliga slaget och får något ovanpå.
"""
from __future__ import annotations

import math

from animals.vyer import fot, hall, haller
from people.docka import Pose, Rorelse
from people.rorelser import nyckla

TAU = math.tau


def _bas(rorelse: Rorelse):
    """Det vanliga slaget, ruta för ruta, och sedan stilla i dess sista."""
    def rita(p: Pose, f: float):
        rorelse.rita(p, min(1.0, f / (rorelse.bilder - 1)))
    return rita


def _ny(rigg, skelett: str, namn: str, n: int, sida, rakt, bas: str = "sla", **mer) -> None:
    r = rigg.rorelser[skelett][bas]
    vanligt = _bas(r)

    def med(eget):
        def rita(p: Pose, t: float):
            f = t * (n - 1)
            vanligt(p, f)
            eget(p, f)
        return rita
    mer = {"verktyg": r.verktyg, "verktyg_till": r.verktyg_till} | mer
    rigg.rorelser[skelett][namn] = Rorelse(haller(med(sida), med(rakt)), n, om=False, slag=r.slag, **mer)


def _nere(p: Pose, fotter) -> None:
    """Den lägsta foten på marken. fotter: (ben, x, y) i djurets rum från sidan, när det står."""
    p.v["kropp"][2] -= max(p.punkt(b, x - p.sk.matt[b][0], y - p.sk.matt[b][1])[1] for b, x, y in fotter)


# ---- Rosa

def _rosa(rigg) -> None:
    def svans(f):
        """Svansen tar sats neråt, far upp och runt, och tar kodrivaren i nacken i ruta 12."""
        return nyckla(f, (6, 0.0), (8.5, -34), (12, 212), (13.5, 186), (18, 6), (19.5, -14), (21, 0.0))

    def svans_sida(p, f):
        v = svans(f)
        p.lagg("svans", v, 0, -3 * nyckla(f, (8.5, 0), (12, 1), (17, 0)))
        p.skala("svans", 1, 1 + 0.28 * nyckla(f, (9, 0), (12, 1), (17, 0)))
        p.lagg("huvud", -12 * nyckla(f, (9, 0), (12, 1), (18, 1), (21, 0)))

    def svans_rakt(p, f):
        w = nyckla(f, (9, 0), (12, 1), (18, 1), (21, 0))
        p.lagg("huvud", 3 * w, 2 * w, -5 * w)
        if p.vy == "bak":
            p.lagg("svans", svans(f) * 0.86)
            p.skala("svans", 1, 1 + 0.12 * nyckla(f, (9, 0), (12, 1), (17, 0)))

    _ny(rigg, "ko", "stanga_svans", 22, svans_sida, svans_rakt, "stanga")

    def tugg(f):
        """Hon kom på att det hänger en hötapp framför henne. Striden får vänta."""
        return nyckla(f, (7, 0.0), (9.5, 1.0), (17, 1.0), (19, 0.0)), math.sin(f * 1.9)

    def slick_sida(p, f):
        w, t = tugg(f)
        p.lagg("huvud", (-41 + 4.5 * t) * w, 5 * w, -3 * w + 1.4 * t * w)
        p.lagg("svans", 22 * w * math.sin(f * 0.9))

    def slick_rakt(p, f):
        w, t = tugg(f)
        p.lagg("huvud", 2.5 * t * w, 2.2 * t * w, (-14 if p.vy == "fram" else -6) * w + 1.2 * t * w)
        p.lagg("svans", 18 * w * math.sin(f * 0.9))

    _ny(rigg, "ko", "stanga_slick", 20, slick_sida, slick_rakt, "stanga")
    rigg.figurer["rosa"].barn[0]["rorelser"] |= {"stanga_svans": "rida_svans", "stanga_slick": "rida_klapp"}


# ---- Fläskkavalleriet

def _suggan(rigg) -> None:
    fotter = [(k, x * 1.32, 0) for k, x in (("ben1", 22), ("ben2", 15), ("ben3", -24), ("ben4", -31))]

    def slangar_sida(p, f):
        """Trynet i backen och sedan upp i ett kast, så att det som är i vägen flyger."""
        w = nyckla(f, (4, 0.0), (5, 0.5), (8, -1.0), (10, -0.7), (13, 0.0))
        p.lagg("huvud", 34 * w, 0, 3 * w)
        p.lagg("kropp", -5 * nyckla(f, (5, 0), (8, 1), (12, 0)))

    def slangar_rakt(p, f):
        w = nyckla(f, (4, 0.0), (5, 0.5), (8, -1.0), (10, -0.7), (13, 0.0))
        p.lagg("huvud", 9 * nyckla(f, (5, 0), (8, 1), (10, -0.6), (13, 0)), 0, 8 * w * (1 if p.vy == "fram" else 0.5))

    _ny(rigg, "sugga", "sla_slangar", 14, slangar_sida, slangar_rakt)

    def tryne(f):
        """Hittade något gott i gräset: en rot, eller kanske en potatis."""
        return nyckla(f, (6, 0.0), (8.5, 1.0), (13, 1.0), (15, 0.25), (18, 0.25), (19, 0.0)), math.sin(f * 2.3)

    def tryne_sida(p, f):
        w, t = tryne(f)
        p.lagg("huvud", (27 + 5 * t) * w, 2 * w + 1.5 * t * w, 5 * w)
        p.lagg("svans", 26 * w * math.sin(f * 1.7))

    def tryne_rakt(p, f):
        w, t = tryne(f)
        p.lagg("huvud", 3 * t * w, 2 * t * w, (11 if p.vy == "fram" else 5) * w)
        p.lagg("svans", 26 * w * math.sin(f * 1.7))

    _ny(rigg, "sugga", "sla_tryne", 20, tryne_sida, tryne_rakt)

    def satt(f):
        return nyckla(f, (8, 0.0), (11, 1.08), (12, 1.0), (17, 1.0), (20.5, 0.0))

    def sitter_sida(p, f):
        """Sätter sig på ändan, mitt i alltihop. Framkroppen är kvar uppe."""
        s = satt(f)
        if not s:
            return
        p.lagg("kropp", -23 * s, -3 * s)
        for b, v in (("ben1", 21), ("ben2", 25)):
            p.lagg(b, v * s)
        for b, v in (("ben3", -40), ("ben4", -46)):
            p.lagg(b, v * s)
            p.skala(b, 1, 1 - 0.42 * s)
        _nere(p, fotter[2:])
        p.lagg("huvud", 13 * s)

    def sitter_rakt(p, f):
        s, h = satt(f), hall(p)
        p.lagg("kropp", 0, 0, (2 if h > 0 else 8) * s)
        for b in ("ben3", "ben4") if h < 0 else ():
            fot(p, b, 0, 0.55 * s, 26 * s)
        p.lagg("huvud", 0, 0, (-5 if h > 0 else -13) * s)
        if h > 0:
            for b in ("ben1", "ben2"):
                p.lagg(b, 0, 0, -2 * s)
        p.lagg("svans", 34 * s * math.sin(f * 1.2))
        p.lagg("sits", 0, 0, (9 if h > 0 else 4) * s)       # ryttaren sjunker med

    _ny(rigg, "sugga", "sla_sitter", 22, sitter_sida, sitter_rakt, tecken=((11, "duns"),))
    rigg.figurer["flaskkavalleriet"].barn[0]["rorelser"] |= {"sla_slangar": "rida_sla", "sla_tryne": "rida_manar", "sla_sitter": "rida_halkar"}


# ---- Hönsen

def _honsen(rigg) -> None:
    from animals.djurmodell import stall

    def hopp(f):
        return max(0.0, nyckla(f, (0, 0.0), (2.5, 0.0), (5, 1.0), (7, 0.9), (9.5, 0.0)))

    def hopp_sida(p, f):
        """Kastar i språnget."""
        u, flax = hopp(f), math.sin(f * 2.4)
        p.lagg("kropp", -10 * u, 3 * u, -17 * u)
        for b, v in (("ben1", 34), ("ben2", 48)):
            p.lagg(b, v * u)
        if f > 6:
            p.vrid("vinge", (62 + 34 * flax) * nyckla(f, (6, 0.6), (7, 1), (10, 0.7), (12, 0)))

    def hopp_rakt(p, f):
        u, flax = hopp(f), math.sin(f * 2.4)
        p.lagg("kropp", 0, 0, -17 * u)
        for b, s in (("ben1", 1), ("ben2", -1)):
            p.lagg(b, s * hall(p) * 14 * u)
        w = nyckla(f, (0, 0), (3, 0), (5, 1), (10, 0.7), (12, 0))
        for b, s in (("vinge", 1), ("vinge2", -1)):
            if f > 6 or b == ("vinge2" if p.vy == "fram" else "vinge"):
                p.vrid(b, s * (62 + 30 * flax) * w)

    _ny(rigg, "hona", "sla_hopp", 13, hopp_sida, hopp_rakt)

    def snurr_sida(p, f):
        """Kastade så hårt att hon for runt själv."""
        w = nyckla(f, (5, 0.0), (6.5, 1.0), (14, 1.0), (17, 0.0))
        vaj = math.sin(f * 1.7) * nyckla(f, (13, 0.0), (14.5, 1.0), (17, 0.0))
        p.lagg("kropp", 9 * vaj)
        p.vrid("vinge", (58 + 14 * math.sin(f * 2)) * w + p.v["vinge"][0] * (1 - w))
        p.lagg("huvud", 12 * w - 10 * vaj)

    def snurr_rakt(p, f):
        w = nyckla(f, (5, 0.0), (6.5, 1.0), (14, 1.0), (17, 0.0))
        vaj = math.sin(f * 1.7) * nyckla(f, (13, 0.0), (14.5, 1.0), (17, 0.0))
        p.lagg("kropp", 8 * vaj)
        for b, s in (("vinge", 1), ("vinge2", -1)):
            p.vrid(b, s * (58 + 14 * math.sin(f * 2)) * w + p.v[b][0] * (1 - w))
        p.lagg("huvud", -8 * vaj, 0, 2 * w)

    _ny(rigg, "hona", "sla_snurr", 18, snurr_sida, snurr_rakt, varv=(0,) * 7 + (1, 2, 3, 4, 5, 6, 7) + (0,) * 4)

    def varp(f):
        """Hur djupt hon sitter: ner i ruta 10, och upp i ett skutt när ägget har kommit."""
        return nyckla(f, (6.5, 0.0), (9.5, 1.0), (15, 1.0), (16.5, -0.5), (18, 0.0))

    def _agget(p, f, x, y):
        """Det nya ägget ligger bakom henne tills hon tar det. Det gamla försvann när hon kastade."""
        if f < 5:
            return
        syns = f >= 15.2
        stall(p, "verktyg", x, y, 0, *((1, 1) if syns else (0.01, 0.01)))

    def varper_sida(p, f):
        s, kryst = varp(f), math.sin(f * 2.6) * nyckla(f, (10, 0), (11, 1), (15, 1), (15.5, 0))
        p.lagg("kropp", -9 * s + 1.5 * kryst, 0, 7 * max(0, s) - 9 * max(0, -s))
        for b in ("ben1", "ben2"):
            p.lagg(b, 9 * s)
            p.skala(b, 1, 1 - 0.68 * max(0, s))
        p.lagg("huvud", -8 * s + 3 * kryst - 0 * s, 0, 2 * max(0, s))
        if f > 7:
            p.vrid("vinge", 30 * max(0, s) + 8 * kryst + 40 * max(0, -s))
        # Vänder på huvudet och ser efter
        p.lagg("huvud", 34 * nyckla(f, (17, 0), (18.5, 1), (21, 1)))
        _agget(p, f, -21, -5)

    def varper_rakt(p, f):
        s, kryst = varp(f), math.sin(f * 2.6) * nyckla(f, (10, 0), (11, 1), (15, 1), (15.5, 0))
        p.lagg("kropp", 1.5 * kryst, 0, 7 * max(0, s) - 9 * max(0, -s))
        for b in ("ben1", "ben2"):
            p.skala(b, 1, 1 - 0.68 * max(0, s))
        if f > 7:
            for b, k in (("vinge", 1), ("vinge2", -1)):
                p.vrid(b, k * (24 * max(0, s) + 7 * kryst + 40 * max(0, -s)))
        p.lagg("huvud", 0, 0, 2 * max(0, s) + kryst)
        _agget(p, f, 15 * (1 if p.vy == "fram" else -1), -5 if p.vy == "fram" else -2)

    _ny(rigg, "hona", "sla_varper", 22, varper_sida, varper_rakt, verktyg="agg", verktyg_till=-1, tecken=((15, "agget"),))

    def tre_sida(p, f):
        """Ett nyp till, och ett till."""
        a = nyckla(f, (7, 0.0), (8.5, 1.0), (10, 0.1), (11.5, 1.0), (14, 0.0))
        p.lagg("kropp", 10 * a)
        for b in ("ben1", "ben2"):
            p.lagg(b, -10 * a)
        p.lagg("huvud", 26 * a, 5 * a, 3 * a)

    def tre_rakt(p, f):
        a = nyckla(f, (7, 0.0), (8.5, 1.0), (10, 0.1), (11.5, 1.0), (14, 0.0))
        p.lagg("kropp", 0, 0, hall(p) * 2 * a)
        p.lagg("huvud", 0, 0, (8 if p.vy == "fram" else 3) * a)

    _ny(rigg, "hona", "nyps_tre", 15, tre_sida, tre_rakt, "nyps")


# ---- Gässen

def _gassen(rigg) -> None:
    from animals.faglar import nicka

    def dubbel_sida(p, f):
        """Ett hugg till, innan den andre har hunnit undan."""
        a = nyckla(f, (6.5, 0.0), (8, -0.7), (9.5, 0.6), (11, 0.5), (13, 0.0))
        p.lagg("huvud", 40 * a, 7 * a)
        p.lagg("kropp", -5 * a)
        for b in ("ben1", "ben2"):
            p.lagg(b, 5 * a)

    def dubbel_rakt(p, f):
        a = nyckla(f, (6.5, 0.0), (8, -0.7), (9.5, 0.6), (11, 0.5), (13, 0.0))
        nicka(p, 0, 0, (11 if p.vy == "fram" else 6) * a)

    _ny(rigg, "gas", "sla_dubbel", 14, dubbel_sida, dubbel_rakt)

    def flax(f):
        return nyckla(f, (6, 0.0), (8.5, 1.0), (15, 1.0), (18, 0.0)), math.sin((f - 8) * TAU / 4.2)

    def vingar_sida(p, f):
        """Reser sig så hög hon är och slår med vingarna, tre gånger. Det blåser om det."""
        w, s = flax(f)
        p.lagg("kropp", -30 * w, 0, -3 * w - 3 * max(0, s) * w)
        for b in ("ben1", "ben2"):
            p.lagg(b, 30 * w)
        p.lagg("huvud", -26 * w, -6 * w)
        p.vrid("vinge", p.v["vinge"][0] * (1 - w) + (92 + 52 * s) * w)
        p.skala("vinge", 1, 1 + 0.35 * w)

    def vingar_rakt(p, f):
        w, s = flax(f)
        p.lagg("kropp", 0, 0, -5 * w - 3 * max(0, s) * w)
        nicka(p, 0, 0, -9 * w)
        for b, k in (("vinge", 1), ("vinge2", -1)):
            p.vrid(b, p.v[b][0] * (1 - w) + k * (92 + 46 * s) * w)
            p.skala(b, 1, 1 + 0.5 * w)

    _ny(rigg, "gas", "sla_vingar", 19, vingar_sida, vingar_rakt, tecken=((8, "flax"),))

    def drag(f):
        """Fick tag i byxbenet: håller i, rycker tre gånger, och ramlar bakåt när det släpper."""
        haller_i, ryck = nyckla(f, (5, 0.0), (6, 1.0), (15, 1.0), (16, 0.0)), max(0.0, math.sin((f - 6.5) * TAU / 3.0)) * nyckla(f, (6, 0), (7, 1), (15, 1), (15.5, 0))
        ramlar = nyckla(f, (15, 0.0), (16.5, 1.0), (19, 0.9), (21, 0.0))
        return haller_i, ryck, ramlar

    def drar_sida(p, f):
        h, r, ner = drag(f)
        w = 1 - max(h, ner) if f > 5 else 1
        for b in ("huvud", "vinge", "kropp"):
            p.v[b][0] *= w
        p.v["huvud"][1], p.v["huvud"][2] = p.v["huvud"][1] * w, p.v["huvud"][2] * w
        for b in ("ben1", "ben2"):
            p.v[b][0] *= w
        # Foten tar spjärn framför, och hela gåsen hänger bakåt
        p.lagg("kropp", -12 * h - 9 * r - 34 * ner, -3 * h - 6 * r - 9 * ner, 3 * h + 6 * ner)
        for b, v in (("ben1", 26), ("ben2", 14)):
            p.lagg(b, -v * h + 12 * h + 9 * r + (34 - 58) * ner)
        p.lagg("huvud", (82 + 6 * r) * h + 20 * ner, 8 * h, 4 * h)
        p.lagg("vinge", (30 + 44 * r) * h + 84 * ner)

    def drar_rakt(p, f):
        h, r, ner = drag(f)
        w, mot = (1 - max(h, ner) if f > 5 else 1), hall(p)
        if w < 1:
            for b in p.v:
                p.v[b] = [p.v[b][0] * w, p.v[b][1] * w, p.v[b][2] * w, 1 + (p.v[b][3] - 1) * w, 1 + (p.v[b][4] - 1) * w]
        nicka(p, 4 * math.sin(f * 2.1) * h, 0, (24 if mot > 0 else 13) * h)
        p.lagg("kropp", 0, 0, -mot * (2 * h + 3 * r) + (5 - 4 * mot) * ner)
        for b in ("ben1", "ben2"):
            p.lagg(b, 0, 0, mot * (2 * h + 3 * r) + 4 * mot * ner - 5 * ner)
            p.skala(b, 1, 1 - 0.3 * ner)
        for b, k in (("vinge", 1), ("vinge2", -1)):
            p.lagg(b, k * ((26 + 40 * r) * h + 88 * ner))

    _ny(rigg, "gas", "sla_drar", 22, drar_sida, drar_rakt, tecken=((15, "river"), (16, "duns")))


def djuren(rigg) -> None:
    """Före djursnett.py, som räknar ut dem snett ifrån."""
    _rosa(rigg)
    _suggan(rigg)
    _honsen(rigg)
    _gassen(rigg)


# ---- Maskinerna

def _langre(rigg, skelett: str, namn: str, n: int, mer=None, bas: str = "sla", tid=None, **kw) -> None:
    """Det vanliga slaget i alla sina vyer, och mer(p, f) ovanpå. tid(f): var i slaget den är, om det inte bara stannar i sista bilden."""
    r = rigg.rorelser[skelett][bas]

    def rita(p: Pose, t: float):
        f = t * (n - 1)
        r.rita(p, tid(f) if tid else min(1.0, f / (r.bilder - 1)))
        if mer:
            mer(p, f)
    kw = {"verktyg": r.verktyg, "verktyg_till": r.verktyg_till, "tappar": r.tappar} | kw
    rigg.rorelser[skelett][namn] = Rorelse(rita, n, om=False, slag=r.slag, vyer=r.vyer, **kw)


def _folket(rigg, figur: str, namn: str, *rorelser: str) -> None:
    """Vad de på ekipaget gör under tiden, i ordning. Tom text är det som de gör i det vanliga."""
    for barn, r in zip(rigg.figurer[figur].barn, rorelser):
        if r:
            barn["rorelser"] = barn["rorelser"] | {namn: r}


def _moln(p: Pose, f: float, takt: float, stor: float = 1.0, bort: float = -1.0) -> None:
    """Röken ur röret, i små moln som stiger."""
    q = (f * takt) % 1
    p.v["rok"] = [0, 6 * q * bort, -8 * q * stor, (0.55 + 0.55 * q) * stor, (0.55 + 0.55 * q) * stor]


def _traktorn(rigg) -> None:
    from people.pa_ekipage_egna import N_KNYTER, N_SMALLER, SMALL

    def bolmar(p, f):
        _moln(p, f, 0.3)
        p.v["kropp"][2] += 0.7 * math.sin(f * 4)

    _langre(rigg, "traktor", "sla_knyter", N_KNYTER, bolmar)
    _folket(rigg, "traktorn", "sla_knyter", "kora_knyter")

    def smaller(p, f):
        """Motorn hostar, är tyst ett ögonblick och baktänder. Molnet blir stort."""
        ut = nyckla(f, (SMALL, 0.0), (SMALL + 1, 1.0), (SMALL + 6, 1.0), (N_SMALLER - 1, 0.0))
        skutt = nyckla(f, (SMALL - 0.5, 0.0), (SMALL + 0.6, 1.0), (SMALL + 2.4, 0.0))
        if f < SMALL - 3:
            bolmar(p, f)
        elif f < SMALL:
            p.v["rok"][3:] = [0.02, 0.02]
        else:
            v = f - SMALL
            p.v["rok"] = [6 * v, -2.4 * v, -3.2 * v, max(0.05, (0.9 + 0.17 * v) * min(1, ut * 1.6)), max(0.05, (0.9 + 0.17 * v) * min(1, ut * 1.6))]
        p.v["kropp"][2] -= 5 * skutt
        p.v["kropp"][0] -= 2.5 * skutt

    _langre(rigg, "traktor", "sla_smaller", N_SMALLER, smaller, tecken=((SMALL, "smaller"),))
    _folket(rigg, "traktorn", "sla_smaller", "kora_smaller")


def _skrindan(rigg) -> None:
    from people.pa_ekipage_egna import N_LASS

    _langre(rigg, "hoskrindan", "sla_titt", N_LASS)
    _folket(rigg, "hoskrindan", "sla_titt", "skjut_lass_titt", "skjut_lass_titt")
    _langre(rigg, "hoskrindan", "sla_jubel", N_LASS)
    _folket(rigg, "hoskrindan", "sla_jubel", "skjut_lass_jubel", "skjut_lass_titt")

    def ruskar(p, f):
        """Brunte har fått nog av smällarna och ruskar på huvudet, så att hatten hoppar."""
        w = nyckla(f, (9, 0.0), (11, 1.0), (17, 1.0), (20, 0.0))
        s, efter = math.sin(f * 2.2), math.sin(f * 2.2 - 1.1)
        if p.vy == "sida":
            p.lagg("huvud", (-6 + 10 * s) * w, 0, 1.5 * s * w)
            p.lagg("hatt", 15 * efter * w, 0, -5 * abs(efter) * w)
        else:
            p.lagg("huvud", 6 * s * w, 2.5 * s * w, (1 + 1.5 * abs(s)) * w)
            p.lagg("hatt", 11 * efter * w, 1.5 * efter * w, -5 * abs(efter) * w)
        p.lagg("svans", 22 * w * math.sin(f * 1.4))

    _langre(rigg, "hoskrindan", "sla_ruskar", N_LASS, ruskar, tecken=((11, "frustar"),))
    _folket(rigg, "hoskrindan", "sla_ruskar", "skjut_lass", "skjut_lass_titt")


def _angpiskan(rigg) -> None:
    from people.pa_ekipage_egna import N_ANGA

    def runt(f):
        return (f / 12) % 1

    _langre(rigg, "angpiskan", "sla_panna", N_ANGA, tid=runt)
    _folket(rigg, "angpiskan", "sla_panna", "", "mata_panna")

    def saktar(f):
        """Piskorna tappar farten när ångan pyser ut, och tar den igen."""
        return nyckla(f, (0, 0.0), (7, 7 / 12), (13, 0.74), (17, 0.84), (N_ANGA - 1, 0.999))

    def pyser(p, f):
        w = nyckla(f, (7, 0.0), (9, 1.0), (15, 1.0), (20, 0.0))
        q = ((f - 7) * 0.25) % 1
        if f >= 7:
            s = 1 + 1.6 * w
            p.v["rok"] = [0, -9 * q * w, -12 * q, (0.55 + 0.5 * q) * s, (0.55 + 0.5 * q) * s]
        p.v["kropp"][0] += 1.3 * math.sin(f * 3.1) * w
        p.v["kropp"][2] += 1.2 * math.sin(f * 3.7) * w

    _langre(rigg, "angpiskan", "sla_pyser", N_ANGA, pyser, tid=saktar, tecken=((7, "pyser"),))
    _folket(rigg, "angpiskan", "sla_pyser", "knuffa_hostar", "mata_panna")


def _katapulten(rigg) -> None:
    """Skottet och laddningen fyller hela tiden mellan två skott, så här är allt lika långt som det vanliga."""
    from people.pa_ekipage_egna import GREPP, HANG, N_LADDNING
    _langre(rigg, "katapult", "sla_duckar", 11)
    _folket(rigg, "vedkatapulten", "sla_duckar", "knuffa_duckar", "heja")
    _langre(rigg, "katapult", "sla_duckar_tva", 11)
    _folket(rigg, "vedkatapulten", "sla_duckar_tva", "knuffa_duckar", "knuffa_duckar")

    def studsar(f):
        """Armen dras ner, far upp igen med den ene hängande i, och kommer ner till slut."""
        a = nyckla(f, (0, 0.96), (0.8, 0.86), (2.6, 0.13), (3.4, 0.12), (5.4, 0.9), (6.3, 0.8), (7.2, 0.86), (10.2, 0.0))
        return _laddas_vid(a) if f < 10.2 else 0.74 + 0.26 * (f - 10.2) / 2.8

    def hanger(p, f):
        """Den som drar följer med. Platsen där hen står flyttas så att händerna är på skeden."""
        g = nyckla(f, *GREPP)
        x0, y0 = p.punkt("sits1")
        x, y = p.punkt("arm", -66, -38) if p.vy == "sida" else p.punkt("arm", 0, -76)
        if p.vy == "sida":
            x, y = x + 8, y - 4         # där sitter pysslingen lite bredvid sin plats
        p.lagg("sits1", 0, (x - x0) * g, (y + HANG - y0) * g)

    _langre(rigg, "katapult", "ladda_hanger", N_LADDNING, hanger, bas="ladda", tid=studsar)
    _folket(rigg, "vedkatapulten", "ladda_hanger", "veva_hanger", "veva")


def _laddas_vid(a: float) -> float:
    """Var i den vanliga laddningen armen är så långt uppe."""
    for (t0, a0), (t1, a1) in (((0.1, 0.96), (0.34, 0.5)), ((0.42, 0.55), (0.72, 0.0))):
        if a1 <= a <= a0:
            return t0 + (t1 - t0) * (a0 - a) / (a0 - a1)
    return 0.1


def maskinerna(rigg) -> None:
    """Sist, när vagnarna och traktorn har alla sina vyer."""
    _traktorn(rigg)
    _skrindan(rigg)
    _angpiskan(rigg)
    _katapulten(rigg)
