"""
Närstriden: gardställningen, slagen, pareringen och att kasta räfsan i backen och ge upp.

Varje slag har ansats, träff och återgång, börjar och slutar i gardställningen (`beredd`) och finns från sidan, framifrån
och bakifrån, så att den som slåss uppåt eller neråt på kartan slår åt rätt håll. Varianterna heter som slaget med _2 och _3;
vyn växlar mellan dem.

Från sidan är verktygets vinkel i bilden (0 rakt upp, 90 framåt). Framifrån och bakifrån svänger verktyget i djupled:
`v` är hur långt det står upp (1), pekar rakt mot eller från oss (0) eller ner (-1), och blir skaftets skala.
"""
from __future__ import annotations

import math

from people.docka import Pose, Rorelse
from people.rorelser import TAU, Takt, _armar_fria, _ben_i_takt, _pa_marken, armlangd, axel, djup, hall_djupt, langs, m_liten, marken, na, na_rel, nyckla, ratt_upp, rikta, sta, ut_f

GARD = (0.40, 0.46, 58, 5, 10, 0)       # F-handen i armlängder från axeln, verktygets vinkel, ryggen, knäna, huvudet
GARD_D = (0.46, 0.38, 0.74, 17, 9)      # handen i sidled och höjdled, v, vridning, knäna


def _andra_handen(p: Pose, grepp, lock):
    L = armlangd(p.sk.matt)
    if lock is not None:
        x, y = axel(p, "B")
        if p.vy == "sida":
            na_rel(p, "B", *lock)
        else:
            na(p, "B", x + ut_f(p) * 0.16 * L, y + (lock[1] + 0.12) * L, boj=ut_f(p))
        p.vrid("andra", -p.global_vridning("armB_u"))
    elif grepp is None:
        _armar_fria(p, TAU * 0.25, 0, sidor="B")
    else:
        na(p, "B", *langs(p, grepp * L), boj=1 if p.vy == "sida" else ut_f(p))


def stall(p: Pose, hx, hy, vinkel, lut, kna, huv, grepp=0.6, lock=None, brett=17, sv=1.0):
    """En ställning från sidan. sv är skaftets förkortning: ett svep runt kroppen går genom noll."""
    sta(p, brett, kna)
    p.vrid("kropp", lut)
    p.vrid("huvud", huv - lut * 0.5)
    p.vrid("hatt", (huv - lut) * 0.25)
    p.vrid("kjol", lut * 0.3)
    na_rel(p, "F", hx, hy)
    rikta(p, vinkel)
    p.skala("verktyg", 1, djup(sv))
    _andra_handen(p, grepp, lock)


def stall_djup(p: Pose, hx, hy, v, vrid, kna, grepp=0.6, lock=None):
    """Samma sak framifrån eller bakifrån. Positivt v är alltid uppåt i bilden."""
    hall_djupt(p, hx, hy, v, vrid, kna)
    _andra_handen(p, grepp * (1 if v >= 0 else -1) if grepp is not None else None, lock)


def _rutor(n, tabell):
    return [(f / (n - 1), v) for f, v in tabell]


def slag(n, sida, fram, bak, grepp=0.6, lock=None, brett=18):
    """Tabellerna anger bildrutor. sida: (hx, hy, vinkel, rygg, knän, huvud, förkortning)."""
    sida = _rutor(n, [(f, v if len(v) == 7 else (*v, 1.0)) for f, v in sida])
    rakt = {"fram": _rutor(n, fram), "bak": _rutor(n, bak)}

    def rita(p: Pose, t: float):
        if p.vy == "sida":
            hx, hy, vi, lut, kna, huv, sv = nyckla(t, *sida)
            stall(p, hx, hy, vi, lut, kna, huv, grepp, lock, brett, sv)
        else:
            stall_djup(p, *nyckla(t, *rakt[p.vy]), grepp=grepp, lock=lock)
    return rita


# Framifrån kommer slaget ner mot oss, bakifrån lägger sig räfsan framåt, uppåt i bilden.
HUGG_FRAM = [(0, GARD_D), (3, (0.05, -0.62, 0.95, -14, 2)), (4.6, (0.05, -0.68, 0.8, -16, 0)), (6, (0.0, 0.42, -0.95, 4, 18)), (8, (0.0, 0.46, -0.9, 4, 19)), (12, GARD_D)]
HUGG_BAK = [(0, GARD_D), (3, (0.05, -0.62, 0.7, -14, 2)), (4.6, (0.05, -0.68, 0.45, -16, 0)), (6, (0.42, -0.10, 1.12, 5, 14)), (8, (0.42, -0.06, 1.08, 5, 15)), (12, GARD_D)]
SVEP_FRAM = [(0, GARD_D), (3, (0.5, 0.36, 0.5, 74, 9)), (4.6, (0.56, 0.36, 0.5, 88, 10)), (6, (-0.1, 0.5, -0.9, 8, 14)), (7.5, (-0.45, 0.46, -0.8, -34, 14)), (12, GARD_D)]
SVEP_BAK = [(0, GARD_D), (3, (0.5, 0.36, 0.5, 74, 9)), (4.6, (0.56, 0.36, 0.5, 88, 10)), (6, (0.3, 0.0, 1.05, 16, 12)), (7.5, (-0.3, 0.02, 1.0, -34, 12)), (12, GARD_D)]
STOT_FRAM = [(0, GARD_D), (3, (0.05, 0.12, -0.42, 6, 12)), (4.4, (0.05, 0.08, -0.38, 6, 13)), (5.4, (0.0, 0.52, -0.98, 2, 17)), (7.5, (0.0, 0.5, -0.94, 2, 17)), (12, GARD_D)]
STOT_BAK = [(0, GARD_D), (3, (0.6, 0.5, 0.5, 8, 12)), (4.4, (0.62, 0.54, 0.46, 8, 13)), (5.4, (0.5, -0.12, 1.1, 5, 14)), (7.5, (0.5, -0.08, 1.05, 5, 14)), (12, GARD_D)]

LOCK = (0.52, 0.28)

SLAG = {
    # Räfsan: uppifrån, ett svep runt kroppen, och ett skohorn nerifrån
    "rafsslag": (slag(13, [(0, GARD), (3, (0.10, -0.38, -40, -11, 4, -6)), (4.6, (0.04, -0.46, -54, -15, 2, -8)), (6, (0.84, 0.08, 97, 25, 18, -4)),
                           (8, (0.82, 0.14, 101, 26, 19, -2)), (12, GARD)], HUGG_FRAM, HUGG_BAK), 13, 6),
    "rafsslag_2": (slag(13, [(0, GARD), (3, (0.02, 0.34, 78, -10, 10, -2, -0.55)), (4.6, (-0.06, 0.36, 80, -13, 11, -4, -0.95)), (6, (0.80, 0.26, 92, 20, 16, -4, 1.0)),
                             (7.5, (0.86, 0.22, 86, 23, 17, -4, 0.86)), (12, GARD)], SVEP_FRAM, SVEP_BAK), 13, 6),
    "rafsslag_3": (slag(13, [(0, GARD), (2.5, (0.30, 0.62, 128, 14, 18, -4)), (4.4, (0.04, 0.72, 162, 19, 24, -6)), (6, (0.82, 0.16, 74, 6, 9, -8)),
                             (7.5, (0.80, -0.02, 60, 0, 6, -8)), (12, GARD)], SVEP_FRAM, SVEP_BAK, brett=22), 13, 6),
    # Högaffeln stöts, med locket framför bröstet: rakt fram, uppifrån, och ett lyft som med hö
    "stota": (slag(13, [(0, (0.28, 0.42, 72, 4, 10, 0)), (3, (0.0, 0.40, 80, -9, 13, -2)), (4.4, (-0.06, 0.40, 82, -11, 14, -2)), (5.4, (0.80, 0.24, 88, 24, 18, -8)),
                         (7.5, (0.76, 0.26, 88, 22, 17, -8)), (12, (0.28, 0.42, 72, 4, 10, 0))], STOT_FRAM, STOT_BAK, grepp=None, lock=LOCK, brett=21), 13, 5),
    "stota_2": (slag(13, [(0, (0.28, 0.42, 72, 4, 10, 0)), (3, (0.02, -0.34, 104, -7, 8, 2)), (4.4, (-0.06, -0.40, 108, -10, 8, 2)), (5.4, (0.76, 0.0, 112, 25, 17, 0)),
                           (7.5, (0.72, 0.04, 112, 23, 17, 0)), (12, (0.28, 0.42, 72, 4, 10, 0))], STOT_FRAM, STOT_BAK, grepp=None, lock=LOCK, brett=21), 13, 5),
    "stota_3": (slag(13, [(0, (0.28, 0.42, 72, 4, 10, 0)), (3, (0.12, 0.72, 104, 17, 24, -6)), (4.4, (0.08, 0.76, 106, 19, 26, -8)), (5.6, (0.80, 0.42, 82, 16, 14, -8)),
                           (7.6, (0.74, 0.0, 48, -4, 5, -10)), (12, (0.28, 0.42, 72, 4, 10, 0))], STOT_FRAM, STOT_BAK, grepp=None, lock=LOCK, brett=22), 13, 6),
}


def beredd(lock: bool):
    """Mellan slagen: gungar i knäna, siktar med verktyget och tar ett halvt steg."""
    def rita(p: Pose, t: float):
        g, h = math.sin(TAU * t * 2), math.sin(TAU * t)
        if p.vy == "sida":
            bas = (0.28, 0.42, 72, 4, 10, 0) if lock else GARD
            hx, hy, vi, lut, kna, huv = bas
            stall(p, hx + 0.05 * h, hy + 0.03 * g, vi + 5 * h, lut + 1.5 * h, kna + 3.5 * g, huv - 2 * g, None if lock else 0.6, LOCK if lock else None, 17 + 3 * h)
        else:
            hx, hy, v, vr, kna = GARD_D
            stall_djup(p, hx + 0.04 * h, hy + 0.03 * g, v + 0.05 * h, vr + 5 * h, kna + 4 * g, None if lock else 0.6, LOCK if lock else None)
    return rita


# Den fällda gaffeln: handen vid höften, skaftet vågrätt. Från sidan som `stall`, annars som `stall_djup`.
FALLD = (0.44, 0.62, 89, 14, 20, -5)
# Handen i sidled och höjdled, v, vridning, knäna och bredden: det som pekar mot oss är närmare och ritas lite större.
FALLD_D = {"fram": (0.42, 0.50, -0.52, 5, 20, 1.14), "bak": (0.92, 0.34, 0.56, 7, 18, 0.88)}


def falld(p: Pose, t: float):
    """Tar emot: brett isär med fötterna, gaffeln fälld rakt fram som en pik och locket framför bröstet. Står stadigt och bara andas."""
    g, h = math.sin(TAU * t * 2), math.sin(TAU * t)
    if p.vy == "sida":
        hx, hy, vi, lut, kna, huv = FALLD
        stall(p, hx + 0.015 * h, hy + 0.012 * g, vi + 1.2 * h, lut + 0.8 * g, kna + 1.2 * g, huv, None, LOCK, 27)
    else:
        hx, hy, v, vr, kna, bredd = FALLD_D[p.vy]
        stall_djup(p, hx, hy + 0.012 * g, v + 0.02 * h, vr + 1.2 * h, kna + 1.4 * g, None, LOCK)
        p.skala("verktyg", bredd, djup(v + 0.02 * h))
        for s, d in (("F", ut_f(p)), ("B", -ut_f(p))):
            p.vrid(f"ben{s}_o", -d * 13)
            p.vrid(f"ben{s}_u", d * 9)
        marken(p)


# På sin vakt: räfsan lyft ur backen, på snedden framför kroppen. Mellan att stå uppställd (skaftet rakt upp) och att slåss (`beredd`).
VAKEN = (0.36, 0.40, 24, 8, 17, -2)
VAKEN_D = {"fram": (0.28, 0.42, 0.97, 33, 15), "bak": (0.40, 0.36, 0.97, 27, 15)}


def vaken(p: Pose, t: float):
    """Har en fiende så nära att det går att storma: brett isär, böjda knän och båda händerna om skaftet. Väger sakta från fot till fot."""
    g, h = math.sin(TAU * t * 2), math.sin(TAU * t)
    if p.vy == "sida":
        hx, hy, vi, lut, kna, huv = VAKEN
        stall(p, hx + 0.02 * h, hy + 0.015 * g, vi + 2 * h, lut + 2 * h, kna + 2 * g, huv, 0.62, None, 23)
    else:
        hx, hy, v, vr, kna = VAKEN_D[p.vy]
        stall_djup(p, hx, hy + 0.015 * g, v, vr + 2 * h, kna + 2 * g, 0.62)
        for s, d in (("F", ut_f(p)), ("B", -ut_f(p))):
            p.vrid(f"ben{s}_o", -d * 12)
            p.vrid(f"ben{s}_u", d * 8)
        p.lagg("kropp", 1.4 * h)
        marken(p)


# Språnget: långa kliv, mycket luft och framåtlutad.
SPRANG = {"pyssling": Takt(1.85, 0.25, 9, 24, 0, 108), "manniska": Takt(1.42, 0.25, 10, 22, 0, 104)}


def storma(lock: bool):
    """Stormar: springer allt vad hen kan med vapnet rakt fram och munnen öppen."""
    def rita(p: Pose, t: float):
        k = SPRANG["pyssling" if m_liten(p) else "manniska"]
        fas = TAU * t
        _ben_i_takt(p, t, k)
        g = math.sin(fas * 2)
        if p.vy == "sida":
            p.vrid("kropp", k.lut + 2.5 * g)
            p.vrid("huvud", -k.lut * 0.8 + 3 * math.sin(fas * 2 + 1))
            p.vrid("hatt", -11 + 5 * math.sin(fas * 2 + 2))
            p.vrid("kjol", 6 * math.sin(fas))
            _pa_marken(p, t, k)
            na_rel(p, "F", 0.56 + 0.05 * g, 0.36 + 0.04 * g)
            rikta(p, 84 + 5 * g)
            _andra_handen(p, None if lock else 0.6, LOCK if lock else None)
        else:
            u = ut_f(p)
            p.vrid("rot", 3.5 * math.sin(fas))
            p.vrid("hatt", 5 * math.sin(fas + 1))
            p.lagg("huvud", 0, 0, 2.5 if p.vy == "fram" else -1.5)
            _pa_marken(p, t, k)
            L = armlangd(p.sk.matt)
            x, y = axel(p, "F")
            na(p, "F", x - u * 0.12 * L, y + (0.46 + 0.04 * g) * L, boj=u)
            rikta(p, 6 * u)
            p.skala("verktyg", 1, -0.55 if p.vy == "fram" else 0.8)
            _andra_handen(p, None if lock else (-0.5 if p.vy == "fram" else 0.5), LOCK if lock else None)
    return rita


def andfadd(p: Pose, t: float):
    """Har stormat och hämtar andan: hänger på skaftet med ena handen på knät, och ryggen går upp och ner."""
    a = 0.5 - 0.5 * math.cos(TAU * t * 2)
    m = p.sk.matt
    L = armlangd(m)
    sta(p, 13, 9 + 3 * a)
    grepp = -(42 if m_liten(p) else 42 * 1.28)
    if p.vy == "sida":
        p.vrid("kropp", 31 - 7 * a)
        p.vrid("huvud", 6 - 11 * a)
        x = axel(p, "F")[0] + 0.9 * L
        na(p, "F", x, grepp)
        rikta(p, 9)
        p.skala("verktyg", 0.42, 1)
        knax, knay = p.punkt("benB_u")
        na(p, "B", knax + 3, knay - 4)
    else:
        u = ut_f(p)
        p.lagg("huvud", 0, 0, (7 if p.vy == "fram" else 5) - 3.5 * a)
        p.lagg("kropp", 0, 0, 2 - 1.5 * a)
        x = axel(p, "F")[0] + u * 0.45 * L
        na(p, "F", x, grepp, boj=-u)
        rikta(p, 3 * u)
        _armar_fria(p, TAU * 0.25, 0, sidor="B")
    ratt_upp(p)
    p.vrid("hatt", 7 - 4 * a)


def parera(lock: bool):
    """Tar emot slaget med skaftet, eller med locket."""
    def rita(p: Pose, t: float):
        k = nyckla(t, (0, 0.3), (0.2, 1.0), (0.5, 0.9), (1.0, 0.0))
        stot = nyckla(t, (0, 0.0), (0.25, 0.0), (0.38, 1.0), (0.7, 0.0), (1.0, 0.0))
        hx, hy, vi, lut, kna, huv = (0.28, 0.42, 72, 4, 10, 0) if lock else GARD
        if p.vy == "sida":
            if lock:
                stall(p, hx - 0.1 * k, hy + 0.1 * k, vi - 14 * k, lut - 8 * k - 5 * stot, kna + 11 * k, huv + 9 * k, None, (0.52 + 0.24 * k - 0.1 * stot, 0.28 - 0.42 * k), 20)
            else:
                stall(p, hx + 0.16 * k - 0.1 * stot, hy - 0.42 * k, vi - 74 * k, lut - 10 * k - 6 * stot, kna + 11 * k, huv + 7 * k, 0.75, None, 20)
        else:
            x, y, v, vr, kn = GARD_D
            stall_djup(p, x, y - 0.5 * k, v, vr + 72 * k, kn + 10 * k, None if lock else 0.6, (0.5, 0.16 - 0.35 * k) if lock else None)
    return rita


def slanga(lock: bool):
    """Ger upp: svingar upp räfsan, slänger den i backen, stampar och slår ut med armarna."""
    N = 20

    def rita(p: Pose, t: float):
        f = t * (N - 1)
        upp = nyckla(f, (0, 0.0), (3, 1.0), (5, 1.0), (7, 0.0))
        ner = nyckla(f, (0, 0.0), (5, 0.0), (7, 1.0), (9, 0.5), (12, 0.2), (19, 0.0))
        ut = nyckla(f, (0, 0.0), (9, 0.0), (11.5, 1.0), (14.5, 1.0), (18, 0.0), (19, 0.0))
        hang = nyckla(f, (0, 0.0), (14, 0.0), (19, 1.0))
        stamp = nyckla(f, (0, 0.0), (8, 0.0), (9.4, 1.0), (10.4, 0.0), (19, 0.0))
        m = p.sk.matt
        L = armlangd(m)
        sta(p, 14 - 9 * hang, 8 + 15 * ner)
        if p.vy == "sida":
            p.vrid("kropp", 2 - 10 * upp + 34 * ner - 5 * ut + 15 * hang)
            p.vrid("huvud", -4 * upp - 10 * ner - 7 * ut + 25 * hang)
            p.lagg("benF_o", -46 * stamp)
            p.lagg("benF_u", 52 * stamp)
            na_rel(p, "F", *nyckla(f, (0, (0.4, 0.46)), (3, (0.1, -0.62)), (5, (0.05, -0.66)), (7, (0.6, 0.72)), (9, (0.3, 0.86)), (11.5, (0.82, -0.1)), (14.5, (0.82, -0.04)), (18.5, (0.16, 0.95))))
            na_rel(p, "B", *nyckla(f, (0, (0.6, 0.2)), (3, (0.2, -0.62)), (5, (0.15, -0.66)), (7, (0.7, 0.66)), (9, (0.4, 0.8)), (11.5, (-0.72, 0.2)), (14.5, (-0.72, 0.26)), (18.5, (0.1, 0.95))))
            rikta(p, nyckla(f, (0, 58), (3, -30), (5, -40), (7, 120)))
        else:
            u = ut_f(p)
            p.skala("benF_o", 1, 1 - 0.3 * stamp)
            p.lagg("huvud", 0, 0, -2 * upp + 5 * ner + (5 if p.vy == "fram" else 2) * hang)
            for s, d in (("F", u), ("B", -u)):
                hx, hy = nyckla(f, (0, (-0.1, 0.34)), (3, (-0.15, -0.66)), (5, (-0.15, -0.7)), (7, (-0.1, 0.8)), (9, (0.0, 0.85)), (11.5, (0.72, 0.2)), (14.5, (0.72, 0.2)), (18.5, (0.1, 0.94)))
                x, y = axel(p, s)
                na(p, s, x + d * hx * L, y + hy * L, boj=-d)
            rikta(p, -12 * u * upp)
            p.skala("verktyg", 1, djup(nyckla(f, (0, 0.72), (3, 0.95), (5, 0.8), (7, -0.9))))
        p.vrid("hatt", -10 * upp + 14 * ner - 6 * ut)
        marken(p)
    return rita, N


def vila_vapen(p: Pose, t: float):
    """Uppställd: räfsan står i backen bredvid, som en vaktposts gevär."""
    m = p.sk.matt
    andas = 0.5 - 0.5 * math.cos(TAU * t * 2)
    titt = nyckla(t, (0.0, 0.0), (0.3, 0.0), (0.4, 1.0), (0.62, 1.0), (0.72, 0.0))
    sta(p, 5)
    p.lagg("kropp", 0, 0, 1.1 * andas)
    L = armlangd(m)
    # Skaftet är 42 långt under greppet, och större hos människorna
    grepp = -(42 if m_liten(p) else 42 * 1.28)
    if p.vy == "sida":
        p.vrid("kropp", 1)
        p.vrid("huvud", -6 * titt)
        x = axel(p, "F")[0] + 0.76 * L
        na(p, "F", x, grepp)
        rikta(p, 3)
        # Räfsan står på tvären mot oss, annars täcker den ansiktet
        p.skala("verktyg", 0.42, 1)
        p.vrid("armB_o", 5)
        p.vrid("armB_u", -14 - 4 * andas)
    else:
        u = ut_f(p)
        p.lagg("huvud", 3 * titt, 1.8 * titt, 0)
        x = axel(p, "F")[0] + u * 0.42 * L
        na(p, "F", x, grepp, boj=-u)
        rikta(p, 2 * u)
        _armar_fria(p, TAU * 0.25, 0, sidor="B")
    p.vrid("hatt", -2 * titt)
    if p.sk.matt and p.vy == "sida":
        p.vrid("andra", -p.global_vridning("armB_u"))


VAPEN = ("vapen",)


def strid(m) -> dict[str, Rorelse]:
    ut = {n: Rorelse(r, bilder, om=False, humor="arg", slag=traff, hallen=VAPEN) for n, (r, bilder, traff) in SLAG.items()}
    for namn, lock in (("", False), ("_lock", True)):
        ut[f"beredd{namn}"] = Rorelse(beredd(lock), 24, humor="arg", hallen=VAPEN)
        ut[f"parera{namn}"] = Rorelse(parera(lock), 9, om=False, humor="arg", hallen=VAPEN)
        ut[f"storma{namn}"] = Rorelse(storma(lock), 12, SPRANG["pyssling" if m.namn == "pyssling" else "manniska"].varv(m), humor="arg", hallen=VAPEN)
    # Bara den som bär lock har högaffel, och bara den tar emot en stormning (braces i data/units.json)
    ut["beredd_falld_lock"] = Rorelse(falld, 24, humor="arg", hallen=("vapen_lock",))
    # Den som har en fiende inom stormningens räckvidd (storm i data/units.json). Högafflarna fäller i stället gaffeln
    ut["vaken"] = Rorelse(vaken, 36, hallen=("vapen",))
    ut["andfadd"] = Rorelse(andfadd, 18, humor="ledsen", hallen=VAPEN, fart=12)
    rita, n = slanga(False)
    ut["slanga"] = Rorelse(rita, n, om=False, humor="arg", slag=7, tappar=7, hallen=("vapen", "hand", "hang", "bar", "bricka", "gevar"))
    ut["vila_vapen"] = Rorelse(vila_vapen, 24, fart=8)
    return ut
