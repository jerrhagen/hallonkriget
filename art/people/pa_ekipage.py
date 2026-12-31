"""
De som rider, kör, cyklar och knuffar, framifrån och bakifrån. Från sidan står de i rorelser.py.

Höften är i (0, 0) för den som sitter: sadeln, bocken eller kuskens plats är barnets fäste i ekipaget. Den som rider har
ekipagets vy, och ordningen i ekipagets skelett bestämmer om djurets huvud eller bakdel är framför.
"""
from __future__ import annotations

import math

from people.docka import Pose
from people.pa_cykeln import HOG, stot
from people.rorelser import _ben, armlangd, axel, marken, na, nyckla, rikta, sta

TAU = math.tau


def ut(p: Pose) -> int:
    """F-handens sida: 1 till vänster (framifrån), -1 till höger (bakifrån)."""
    return 1 if p.vy == "fram" else -1


def sidor(p: Pose):
    return ("F", ut(p)), ("B", -ut(p))


def _hand(p: Pose, sida: str, inat: float, ner: float, boj: int | None = None) -> None:
    """Handen inat (mot kroppens mitt, minus är utåt) och ner från axeln, i armlängder. Armbågen pekar utåt."""
    u = dict(sidor(p))[sida]
    x, y = axel(p, sida)
    L = armlangd(p.sk.matt)
    na(p, sida, x + u * inat * L, y + ner * L, boj=u if boj is None else u * boj)


def _strack(p: Pose, sida: str, x: float, y: float, vinkel: float = 14) -> None:
    """Handen till (x, y) framför kroppen: överarmen nästan rakt ner, och underarmen mot oss (eller från oss), så den ser kort ut."""
    m, u = p.sk.matt, dict(sidor(p))[sida]
    o, w = f"arm{sida}_o", f"arm{sida}_u"
    p.skala(w, 1, 1)
    p.vrid(w, 0)
    p.vrid(o, u * vinkel - p.global_vridning("kropp"))
    ax, ay = p.punkt(w)
    dx, dy = x - ax, y - ay
    p.vrid(w, math.degrees(math.atan2(-dx, dy)) - p.global_vridning(o))
    p.skala(w, 1, max(0.35, min(1.15, math.hypot(dx, dy) / (m.arm[1] + m.hand * 0.55))))


def _sitt(p: Pose) -> None:
    p.v["rot"][2] = -p.sk.matt.hoft_y


def _grensle(p: Pose, lar: float = 60, vad: float = 56) -> None:
    """Benen på var sin sida om ryggen: låret utåt, vaden rakt ner."""
    for s, u in sidor(p):
        p.vrid(f"ben{s}_o", u * lar)
        p.vrid(f"ben{s}_u", -u * vad)


def _benen_mot_oss(p: Pose, langd: float) -> None:
    """Sittande på en bock: låren pekar mot oss eller från oss, så benen blir korta."""
    for s, u in sidor(p):
        p.skala(f"ben{s}_o", 1, langd)
        p.vrid(f"ben{s}_o", u * 5)


def _framat(p: Pose, a: float) -> None:
    """Lutar sig framåt: kroppen blir kortare och huvudet kommer ner framför bröstet."""
    p.skala("kropp", 1, 1 - 0.16 * a)
    p.lagg("huvud", 0, 0, (6 if p.vy == "fram" else 9) * a)


def rida(p: Pose, t: float) -> None:
    fas = TAU * t
    _sitt(p)
    _grensle(p, 58 + 2 * math.sin(fas))
    p.lagg("kropp", 2.2 * math.sin(fas), 0, -1.2 * abs(math.sin(fas)))
    p.lagg("huvud", -2 * math.sin(fas), 0, 0)
    p.vrid("hatt", 2.5 * math.sin(fas + 1.4))
    _hand(p, "F", -0.34, 0.5)
    rikta(p, -ut(p) * (9 + 2 * math.sin(fas)))
    _hand(p, "B", 0.42, 0.62)


def rida_still(p: Pose, t: float) -> None:
    rida(p, 0.0)
    a = nyckla(t, (0, 0), (0.3, 0), (0.4, 1), (0.6, 1), (0.7, 0))
    p.lagg("huvud", 3 * a, 1.8 * a, 0)


def _falld(p: Pose, langd: float, ut_: float) -> None:
    """Lansen pekar mot oss (eller från oss): den blir kort, och spetsen hamnar nedåt (eller uppåt) i bilden."""
    p.skala("verktyg", 1, langd)
    rikta(p, -ut(p) * ((180 - ut_) if p.vy == "fram" else ut_))


def rida_storma(p: Pose, t: float) -> None:
    fas = TAU * t
    _sitt(p)
    p.v["rot"][2] -= 3 * abs(math.sin(fas))
    _grensle(p, 66 + 3 * math.sin(fas), 74)
    _framat(p, 1 + 0.15 * math.sin(fas))
    p.lagg("kropp", 1.5 * math.sin(fas))
    p.vrid("hatt", -3 * math.sin(fas + 1.4))
    _hand(p, "F", -0.3, 0.42)
    _falld(p, 0.5, 14 + 2 * math.sin(fas))
    _hand(p, "B", 0.42, 0.6)


def rida_sla(p: Pose, t: float) -> None:
    a = nyckla(t, (0, 0.0), (0.3, -0.35), (0.42, -0.35), (0.58, 1.0), (0.76, 0.9), (1.0, 0.0))
    _sitt(p)
    _grensle(p, 62, 66)
    _framat(p, 0.4 + 0.7 * max(0, a))
    _hand(p, "F", -0.3 + 0.08 * a, 0.42 + 0.14 * a * ut(p))
    _falld(p, 0.5 + 0.14 * a, 14 - 5 * a)
    _hand(p, "B", 0.42, 0.6)


def rida_falld(p: Pose, t: float) -> None:
    rida_sla(p, 0.0)
    p.lagg("kropp", 1.2 * math.sin(TAU * t * 2))


def rida_vaken(p: Pose, t: float) -> None:
    """Lansen halvvägs ner mot oss, eller bort från oss."""
    g = math.sin(TAU * t * 2)
    rida(p, 0.0)
    _framat(p, 0.35)
    p.lagg("kropp", 1.2 * math.sin(TAU * t))
    _hand(p, "F", -0.32, 0.46)
    p.skala("verktyg", 1, 0.72)
    rikta(p, -ut(p) * (30 + 1.5 * g))
    _hand(p, "B", 0.42, 0.56)


def rida_locka(p: Pose, t: float) -> None:
    """På Rosas rygg. Metspöet och hötappen ritas av Rosa (boskap.py), för de hänger framför hennes mule."""
    fas = TAU * t
    _sitt(p)
    _grensle(p, 68, 64)
    p.lagg("kropp", 1.6 * math.sin(fas), 0, 0)
    p.lagg("huvud", -1.6 * math.sin(fas), 0, 0)
    p.vrid("hatt", 2 * math.sin(fas + 1.4))
    p.skala("verktyg", 0.01, 0.01)
    for s, _u in sidor(p):
        _hand(p, s, 0.3, 0.34)


def cykla(lut: float, trampar: bool, falld: bool = False, stoter: bool = False, hog: bool = False):
    """Höften på sadeln, händerna på styret 11 upp och 15 ut, fötterna på tramporna 50 ner. falld: räfsan under armen, som en lans. hog: ena foten på en trampa som står högt, färdig att trampa till."""
    def rita(p: Pose, t: float) -> None:
        m = p.sk.matt
        _sitt(p)
        fas = TAU * t if trampar else HOG if hog else math.pi / 2
        a = stot(t) if stoter else 0
        for (s, u), f in zip(sidor(p), (fas, fas + math.pi)):
            ner = 50 - 9.6 * math.cos(f) + (3 if p.vy == "fram" else -3) * math.sin(f)
            p.skala(f"ben{s}_o", 1, (ner + 2) / sum(m.ben))
            p.vrid(f"ben{s}_o", u * 3)
        _framat(p, min(1.1, lut / 24) + 0.3 * a)
        p.lagg("kropp", 1.6 * math.sin(fas) * trampar)
        p.lagg("huvud", -1.2 * math.sin(fas) * trampar, 0, 0)
        if not trampar and not stoter and not falld:
            tit = nyckla(t, (0, 0), (0.3, 0), (0.4, 1), (0.6, 1), (0.7, 0))
            p.lagg("huvud", 3 * tit, 1.8 * tit, 0)
        p.vrid("hatt", 1.6 * math.sin(fas + 1))
        for s, u in sidor(p):
            if s == "F" and falld:
                _hand(p, s, -0.3 + 0.06 * a, 0.42 + 0.16 * a * ut(p))
                _falld(p, 0.62 + 0.16 * a, 10 - 4 * a)
            else:
                _strack(p, s, -u * 16, -5, 17)
    return rita


def kora(p: Pose, t: float) -> None:
    """Vid ratten, eller med tömmarna i händerna."""
    fas = TAU * t
    _sitt(p)
    _benen_mot_oss(p, 0.52 if p.vy == "fram" else 0.3)
    p.lagg("kropp", 0.8 * math.sin(fas), 0, 1.2 * math.sin(fas * 2))
    p.lagg("huvud", 1.4 * math.sin(fas + 1), 0, 0)
    p.vrid("hatt", 2 * math.sin(fas * 2 + 2))
    for (s, u), d in zip(sidor(p), (1.4, -1.4)):
        x, y = axel(p, s)
        _strack(p, s, -u * 9, y + 0.62 * armlangd(p.sk.matt) + d * math.sin(fas), 15)


def _mot_vagnen(p: Pose) -> None:
    """Händerna mot handtaget framför bröstet. Bakifrån syns bara överarmarna."""
    for s, u in sidor(p):
        x, y = axel(p, s)
        _strack(p, s, x + u * 1.5, y + (0.62 if p.vy == "fram" else 0.4) * armlangd(p.sk.matt), 24)


def knuffa(p: Pose, t: float) -> None:
    fas = TAU * t
    _ben(p, fas, 33, 58)
    marken(p)
    _framat(p, 1.0)
    p.lagg("kropp", 2.5 * math.sin(fas))
    p.lagg("huvud", -1.5 * math.sin(fas), 0, 0)
    _mot_vagnen(p)


def knuffa_still(p: Pose, t: float) -> None:
    sta(p, 14, 3)
    _framat(p, 0.45 + 0.06 * math.sin(TAU * t))
    _mot_vagnen(p)


def knuffa_spjarn(p: Pose, t: float) -> None:
    """Tar spjärn mot handtaget: brett isär med benen, djupt ner och huvudet mellan axlarna."""
    g = math.sin(TAU * t * 2)
    sta(p, 14, 24 + 1.5 * g)
    for s, u in sidor(p):
        p.lagg(f"ben{s}_o", u * 16)
        p.lagg(f"ben{s}_u", -u * 10)
    marken(p)
    _framat(p, 1.05)
    _mot_vagnen(p)


def heja(p: Pose, t: float) -> None:
    a = abs(math.sin(TAU * t))
    sta(p, 10, 6 * (1 - a))
    p.v["rot"][2] -= 7 * a
    for s, _u in sidor(p):
        _hand(p, s, -0.42, -0.62 - 0.2 * a)
    p.lagg("huvud", 0, 0, -1.5 * a)


def veva(p: Pose, t: float) -> None:
    """Drar ner katapultens arm: händerna högt, och hela pysslingen hänger sig i den."""
    a = 0.5 - 0.5 * math.cos(TAU * t * 2)
    sta(p, 17, 4 + 22 * a)
    p.lagg("kropp", 0, 0, 2 * a)
    for s, _u in sidor(p):
        _hand(p, s, 0.12, -0.75 + 0.45 * a)


def mata(p: Pose, t: float) -> None:
    """Böjer sig och lägger in ett vedträ."""
    a = nyckla(t, (0, 0.0), (0.35, 1.0), (0.7, 1.0), (1.0, 0.0))
    sta(p, 9, 5 * a)
    _framat(p, 0.2 + 0.7 * a)
    _hand(p, "F", 0.05 + 0.25 * a, 0.86 - 0.3 * a)
    rikta(p, ut(p) * (72 * a + (6 * math.sin(TAU * t * 4) if a > 0.9 else 0)))
    _hand(p, "B", 0.02 + 0.25 * a, 0.86 - 0.24 * a)


def skjut_lass(p: Pose, t: float) -> None:
    """Siktar rakt mot oss eller rakt bort: slangbellan framför näsan och andra handen vid kinden. Gummit pekar bakåt och syns nästan inte."""
    spand = nyckla(t, (0, 0.0), (0.26, 1.0), (0.56, 1.0), (0.6, 0.0))
    small = nyckla(t, (0.56, 0.0), (0.66, 1.0), (1, 0.0))
    sta(p, 8, 3)
    u, L = ut(p), armlangd(p.sk.matt)
    x, y = axel(p, "F")
    _strack(p, "F", x + u * 0.17 * L, y + (0.16 + 0.5 * (1 - spand) - 0.1 * small) * L, 34)
    p.skala("verktyg", 0.3 if t < 0.57 else 1, 1)
    rikta(p, -u * 5 * small)
    x, y = axel(p, "B")
    _strack(p, "B", x + u * -(0.08 - 0.12 * small) * L, y + (0.1 + 0.5 * (1 - spand) + 0.2 * small) * L, 40)
    p.lagg("huvud", 3 * spand * u, 0, 1.5 * spand)


def koppla(rorelser: dict) -> None:
    """Lägger till vyerna fram och bak i rörelserna som är från sidan i rorelser.py."""
    rakt = {"rida": rida, "rida_still": rida_still, "rida_storma": rida_storma, "rida_sla": rida_sla, "rida_falld": rida_falld, "rida_vaken": rida_vaken, "rida_locka": rida_locka, "kora": kora, "knuffa": knuffa, "knuffa_still": knuffa_still, "knuffa_spjarn": knuffa_spjarn,
            "heja": heja, "veva": veva, "mata": mata, "skjut_lass": skjut_lass, "cykla": cykla(13, True), "cykla_storma": cykla(27, True, falld=True), "cykla_still": cykla(6, False), "cykla_vaken": cykla(25, False, hog=True),
            "cykla_sla": cykla(27, False, falld=True, stoter=True)}

    def halla(sida, r):
        return lambda p, t: (sida if p.vy == "sida" else r)(p, t)
    for namn, r in rakt.items():
        if namn in rorelser:
            q = rorelser[namn]
            q.rita, q.vyer = halla(q.rita, r), ("sida", "fram", "bak")
