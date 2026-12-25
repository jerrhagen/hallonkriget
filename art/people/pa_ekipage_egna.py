"""
Det de som rider, kör och skjuter på gör när djuret eller maskinen hittar på något eget i striden (art/animals/egna.py). En rörelse
här är lika lång som ekipagets, så att svansen träffar i samma bildruta som huvudet far fram.

Varje rörelse är ett par: från sidan, och framifrån och bakifrån. Snett räknas ut ur dem (halvprofil.py).
"""
from __future__ import annotations

import math

from people import pa_ekipage as rakt
from people import rorelser as sidan
from people.docka import Pose, Rorelse
from people.rorelser import nyckla

TAU = math.tau


def _hand(p: Pose, w: float, x: float, y: float) -> None:
    """B-handen dit, från där den är."""
    from people.konster import _hand_dit
    _hand_dit(p, [(x, y, 1)], w, 1 if p.vy == "sida" else -sidan.ut_f(p))


def _huv(p: Pose, x: float, y: float):
    """En punkt på huvudet, i radier: x framåt från sidan, annars ut åt B-handens sida."""
    from people.gester import pa_huvudet
    return pa_huvudet(p, x if p.vy == "sida" else -sidan.ut_f(p) * x, y)


# ---- Kodrivaren på Rosa

N_SVANS, N_TUGG = 22, 20


def _duns(f):
    """Svansen tar i nacken i ruta 12."""
    return nyckla(f, (11, 0.0), (12.5, 1.0), (15, 0.5), (18, 0.0))


def svans_sida(p: Pose, t: float):
    f = t * (N_SVANS - 1)
    sidan.rida_locka(p, (f / 12) % 1)
    d, h = _duns(f), nyckla(f, (14, 0.0), (16, 1.0), (19, 1.0), (21, 0.0))
    p.lagg("kropp", 9 * d)
    p.lagg("huvud", 20 * d - 14 * h)
    p.lagg("hatt", 26 * d, 5 * d, -5 * d)
    if h:
        _hand(p, h, *_huv(p, -0.75, -0.1))


def svans_rakt(p: Pose, t: float):
    f = t * (N_SVANS - 1)
    rakt.rida_locka(p, (f / 12) % 1)
    d, h = _duns(f), nyckla(f, (14, 0.0), (16, 1.0), (19, 1.0), (21, 0.0))
    p.lagg("huvud", 4 * d + 7 * h, 0, 4 * d)
    p.lagg("hatt", 7 * d, 0, -6 * d if p.vy == "bak" else 5 * d)
    if h:
        _hand(p, h, *_huv(p, 0.75, -0.1))


def klapp_sida(p: Pose, t: float):
    """Klappar Rosa på halsen: tre gånger, och nickar."""
    f = t * (N_TUGG - 1)
    sidan.rida_locka(p, (f / 12) % 1)
    w = nyckla(f, (6, 0.0), (8.5, 1.0), (16, 1.0), (18.5, 0.0))
    if w:
        p.lagg("kropp", 10 * w)
        p.lagg("huvud", 4 * w + 3 * w * math.sin(f * 1.9))
        ax, ay = p.punkt("armB_o")
        L = sum(p.sk.matt.arm[:2])
        _hand(p, w, ax + 0.74 * L, ay + (0.5 + 0.14 * math.sin(f * 1.9)) * L)


def klapp_rakt(p: Pose, t: float):
    f = t * (N_TUGG - 1)
    rakt.rida_locka(p, (f / 12) % 1)
    w = nyckla(f, (6, 0.0), (8.5, 1.0), (16, 1.0), (18.5, 0.0))
    p.lagg("kropp", 3 * w)
    p.lagg("huvud", 3 * w * math.sin(f * 1.9), 0, 2.5 * w)


# ---- Ryttaren på suggan

N_SITTER, N_TRYNE = 22, 20


def _satt(f):
    """Hur mycket hon har satt sig."""
    return nyckla(f, (8, 0.0), (11, 1.1), (12, 1.0), (17, 1.0), (20, 0.0))


def halkar_sida(p: Pose, t: float):
    """Suggan sätter sig, och han glider bakåt med benen i vädret och håller i sig där det går."""
    f = t * (N_SITTER - 1)
    sidan.rida_sla(p, min(1.0, f / 9))
    s, sprattel = _satt(f), math.sin(f * 2.2)
    p.v["rot"][1] -= 10 * s
    p.v["rot"][2] += 2 * s
    p.lagg("kropp", 26 * s + 3 * s * sprattel)
    p.lagg("huvud", -8 * s)
    for b in "FB":
        p.lagg(f"ben{b}_o", -16 * s + (6 if b == "F" else -6) * s * sprattel)
    sidan.rikta(p, 78 + 2 * s)        # suggan lutar redan bakåt


def halkar_rakt(p: Pose, t: float):
    f = t * (N_SITTER - 1)
    rakt.rida_sla(p, min(1.0, f / 9))
    s, sprattel = _satt(f), math.sin(f * 2.2)
    p.lagg("kropp", 7 * s * sprattel, 0, 2 * s)
    p.lagg("huvud", -5 * s * sprattel)
    for b, u in rakt.sidor(p):
        p.lagg(f"ben{b}_o", u * 12 * s)


def manar_sida(p: Pose, t: float):
    """Suggan hittade något gott. Han lutar sig fram, tittar, och sparkar med hälarna."""
    f = t * (N_TRYNE - 1)
    sidan.rida_sla(p, min(1.0, f / 9))
    w = nyckla(f, (8, 0.0), (10.5, 1.0), (16, 1.0), (19, 0.0))
    spark = max(0.0, math.sin(f * 1.7)) * w
    p.lagg("kropp", 14 * w)
    p.lagg("huvud", 12 * w)
    for b in "FB":
        p.lagg(f"ben{b}_u", 34 * spark)
    sidan.rikta(p, 78 - 15 * w)


def manar_rakt(p: Pose, t: float):
    f = t * (N_TRYNE - 1)
    rakt.rida_sla(p, min(1.0, f / 9))
    w = nyckla(f, (8, 0.0), (10.5, 1.0), (16, 1.0), (19, 0.0))
    p.lagg("huvud", 0, 0, 4 * w)
    for b, u in rakt.sidor(p):
        p.lagg(f"ben{b}_u", -u * 22 * max(0.0, math.sin(f * 1.7)) * w)


# ---- Föraren på traktorn

N_KNYTER, N_SMALLER = 20, 18


def _hytter(f):
    return nyckla(f, (3, 0.0), (6, 1.0), (15, 1.0), (18, 0.0)), math.sin(f * 1.6)


def knyter_sida(p: Pose, t: float):
    """Hytter med näven åt dem som står i vägen."""
    f = t * (N_KNYTER - 1)
    sidan.kora(p, (f / 8) % 1)
    w, n = _hytter(f)
    p.lagg("kropp", 9 * w)
    p.lagg("huvud", -7 * w + 3 * w * n)
    x, y = _huv(p, 1.95, -0.35)
    _hand(p, w, x + 3 * n, y + 7 * n)


def knyter_rakt(p: Pose, t: float):
    f = t * (N_KNYTER - 1)
    rakt.kora(p, (f / 8) % 1)
    w, n = _hytter(f)
    x, y = _huv(p, 1.6, -0.7)
    _hand(p, w, x, y + 7 * n)
    p.lagg("huvud", 0, 0, 2 * w * n)


SMALL = 7           # rutan där traktorn baktänder


def smaller_sida(p: Pose, t: float):
    """Hoppar till på sätet. Kepsen hoppar högre, och landar snett."""
    f = t * (N_SMALLER - 1)
    sidan.kora(p, (f / 8) % 1)
    hopp, snett = nyckla(f, (SMALL - 1, 0.0), (SMALL + 1, 1.0), (SMALL + 3.5, 0.0)), nyckla(f, (SMALL + 1, 0.0), (SMALL + 4, 1.0), (15, 1.0), (17, 0.0))
    p.v["rot"][2] -= 9 * hopp
    p.lagg("kropp", -9 * hopp)
    p.lagg("huvud", -16 * snett)
    p.lagg("hatt", 24 * hopp - 14 * snett, -2 * hopp, -15 * hopp)


def smaller_rakt(p: Pose, t: float):
    f = t * (N_SMALLER - 1)
    rakt.kora(p, (f / 8) % 1)
    hopp, snett = nyckla(f, (SMALL - 1, 0.0), (SMALL + 1, 1.0), (SMALL + 3.5, 0.0)), nyckla(f, (SMALL + 1, 0.0), (SMALL + 4, 1.0), (15, 1.0), (17, 0.0))
    p.v["rot"][2] -= 9 * hopp
    p.lagg("huvud", 9 * snett)
    p.lagg("hatt", 16 * hopp + 11 * snett, 0, -15 * hopp)


# ---- Pojkarna på höskrindan

N_LASS = 22


def lass_titt(sida: bool):
    """Skuggar med handen: tog den?"""
    from people.konster import tittar
    return tittar(sidan.sikta if sida else rakt.skjut_lass, 14, N_LASS)


def lass_jubel(sida: bool):
    """Skottet gick, och så slangbellan i vädret."""
    def rita(p: Pose, t: float):
        f = t * (N_LASS - 1)
        (sidan.sikta if sida else rakt.skjut_lass)(p, min(1.0, f / 13))
        w = nyckla(f, (10, 0.0), (12.5, 1.0), (18, 1.0), (21, 0.0))
        if not w:
            return
        gung = abs(math.sin(f * 0.9))
        p.v["rot"][2] -= 7 * w * gung
        x, y = _huv(p, 1.55 if sida else -1.5, -1.5)
        x0, y0 = p.punkt("verktyg")
        sidan.na(p, "F", x0 + (x - x0) * w, y0 + (y - 6 * gung - y0) * w, 1 if sida else sidan.ut_f(p))
        sidan.rikta(p, p.global_vridning("verktyg") * (1 - w) + (12 if sida else 14 * sidan.ut_f(p)) * w)
        p.lagg("huvud", (-9 if sida else 0) * w)
    return rita


# ---- Eldaren och skyttarna

# Skottet och laddningen är lika långa som katapultens
N_ANGA, N_SKOTT, N_LADDNING = 22, 11, 14
GREPP = ((1.6, 0.0), (3, 1.0), (10, 1.0), (11.6, 0.0))      # när hen håller i katapultens arm
HANG = 78                                                      # från händerna ner till fötterna


def panna(sida: bool):
    """Eldaren jublar till och torkar sig sedan om pannan."""
    bas = (sidan.heja, sidan.mata) if sida else (rakt.heja, rakt.mata)

    def rita(p: Pose, t: float):
        f = t * (N_ANGA - 1)
        if f < 9:
            bas[0](p, (f / 9) % 1)
            return
        bas[1](p, 0.0)
        w = nyckla(f, (9, 0.0), (11.5, 1.0), (18, 1.0), (21, 0.0))
        drag = nyckla(f, (12, 0.0), (17, 1.0))
        _hand(p, w, *_huv(p, (0.8 if sida else 0.7) - 1.2 * drag, -0.4))
        p.lagg("huvud", (-7 if sida else 5) * w)
    return rita


def hostar(sida: bool):
    """Han som skjuter på får ångan i ansiktet: vänder bort huvudet och viftar."""
    bas = sidan.knuffa_still if sida else rakt.knuffa_still

    def rita(p: Pose, t: float):
        f = t * (N_ANGA - 1)
        bas(p, (f / 12) % 1)
        w = nyckla(f, (7, 0.0), (9.5, 1.0), (18, 1.0), (21, 0.0))
        vift = math.sin(f * 1.5)
        p.lagg("kropp", (-8 if sida else 4) * w)
        p.lagg("huvud", (12 if sida else 8) * w)
        x, y = _huv(p, 1.5 if sida else 1.2, -0.3)
        _hand(p, w, x + 5 * vift, y + (2 if sida else 0) * vift)
    return rita


def duckar(sida: bool):
    """Hukar sig med händerna över huvudet när armen slår, och kikar upp efteråt."""
    def rita(p: Pose, t: float):
        f = t * (N_SKOTT - 1)
        w = nyckla(f, (0.5, 0.0), (3.5, 1.0), (9, 1.0), (10, 0.7))
        (sidan.knuffa_still if sida else rakt.knuffa_still)(p, 0.0)
        sidan.sta(p, 14, 3 + 34 * w)
        if sida:
            p.lagg("kropp", 20 * w)
            p.lagg("huvud", 14 * w - 16 * nyckla(f, (9, 0.0), (10, 1.0)))
        else:
            p.lagg("huvud", 0, 0, 5 * w - 3 * nyckla(f, (9, 0.0), (10, 1.0)))
        _hand(p, w, *_huv(p, 0.1 if sida else 0.4, -1.05))
        x, y = _huv(p, 0.5 if sida else -0.4, -1.0)
        x0, y0 = p.punkt("verktyg")
        sidan.na(p, "F", x0 + (x - x0) * w, y0 + (y - y0) * w, 1 if sida else sidan.ut_f(p))
    return rita


def hanger(sida: bool):
    """Hoppar upp och hänger sig i katapultens arm, som far upp igen. Benen sprattlar tills hen drar ner den med hela sin tyngd."""
    def rita(p: Pose, t: float):
        f = t * (N_LADDNING - 1)
        g, loss = nyckla(f, *GREPP), nyckla(f, (5, 0.0), (6, 1.0), (8.6, 1.0), (10, 0.0))
        (sidan.veva if sida else rakt.veva)(p, 0.27 * min(1.0, f / 2) if g else 0.0)
        if not g:
            return
        s = math.sin(f * 2.7)
        p.v["kropp"][0] *= 1 - g
        p.v["rot"][2] = p.v["rot"][2] * (1 - g)
        for b, k in (("F", 1), ("B", -1)):
            x, y = p.punkt("verktyg" if b == "F" else "andra")
            ax, _ = p.punkt(f"arm{b}_o")
            sidan.na(p, b, x + ((ax + 5 if sida else ax * 0.55) - x) * g, y + (-HANG - y) * g, 1 if sida else k * sidan.ut_f(p))
            if sida:
                p.v[f"ben{b}_o"][0] = p.v[f"ben{b}_o"][0] * (1 - g) + 38 * s * k * loss
                p.v[f"ben{b}_u"][0] = p.v[f"ben{b}_u"][0] * (1 - g) + (24 + 14 * s * k) * loss
            else:
                p.v[f"ben{b}_o"][0] = p.v[f"ben{b}_o"][0] * (1 - g) + (12 * s + 7 * k * sidan.ut_f(p)) * loss
        p.lagg("huvud", (-10 if sida else 6 * s) * loss)
    return rita


def rorelser(m) -> dict[str, Rorelse]:
    """De som hör till den här kroppen."""
    ut = {}

    def ny(namn, sida, rak, n, **kw):
        def rita(p: Pose, t: float):
            (sida if p.vy == "sida" else rak)(p, t)
        ut[namn] = Rorelse(rita, n, om=False, **kw)
    if m.typ == "p_liten":
        ny("rida_svans", svans_sida, svans_rakt, N_SVANS)
        ny("rida_klapp", klapp_sida, klapp_rakt, N_TUGG)
    if m.typ == "manniska":
        ny("rida_halkar", halkar_sida, halkar_rakt, N_SITTER)
        ny("rida_manar", manar_sida, manar_rakt, N_TRYNE)
        ny("kora_knyter", knyter_sida, knyter_rakt, N_KNYTER, humor="arg")
        ny("kora_smaller", smaller_sida, smaller_rakt, N_SMALLER)
    if m.typ == "pojke":
        for namn, f in (("skjut_lass_titt", lass_titt), ("skjut_lass_jubel", lass_jubel)):
            ny(namn, f(True), f(False), N_LASS, verktyg="slangbella_spand", verktyg_till=8, slag=8)
    if m.namn == "pyssling":
        ny("mata_panna", panna(True), panna(False), N_ANGA)
        ny("knuffa_hostar", hostar(True), hostar(False), N_ANGA)
        ny("knuffa_duckar", duckar(True), duckar(False), N_SKOTT)
        ny("veva_hanger", hanger(True), hanger(False), N_LADDNING)
    return ut
