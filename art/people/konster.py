"""
Stridens egna rörelser: det som någon gör ibland i stället för det vanliga slaget (F39).

Tre sorter, och vyn väljer (game/View/PersonView.Konster.cs):

    slag      ett annat slag, lika långt som det vanliga: bakhand, skaftänden, en knuff med locket
    konst     en längre ansats: en fint, en snurr över huvudet, en piruett
    rolig     det man ska se någon gång per strid: volten, mössan som ryker, hötjugan som fastnar i backen

Simuleringen bestämmer när slaget tar. Träffens bildruta (slag) står därför fast: allt som är längre än det vanliga slaget
börjar tidigare eller fortsätter efteråt. Alla börjar och slutar i gardställningen, som i stridsrorelser.py.

En snurr ritas inte i varje bildruta. Rörelsen ritas från ett håll och `varv` säger hur många åttondels varv hen är vriden,
så att kroppen går genom sina åtta håll. Det som lossnar (mössan i backen, räfsan som står för sig själv) ligger i rummet och
läggs ut av `efter`, likadant i alla fem vyerna.
"""
from __future__ import annotations

import math

from people import vinklar
from people.docka import Pose, Rorelse
from people.halvprofil import _lem, _satt
from people.rorelser import TAU, _langder, armlangd, axel, bosskott, djup, klyka, langs, m_liten, marken, na, na_rel, nyckla, rikta, sikta, sta, ut_f
from people.stridsrorelser import GARD, GARD_D, LOCK, STOT_BAK, STOT_FRAM, SVEP_BAK, SVEP_FRAM, stall, stall_djup

STOTGARD = (0.28, 0.42, 72, 4, 10, 0)
RAFSA, TJUGA = ("rafsslag",), ("stota",)
SKAFT, HUVUD = 42, 52       # skaftets längd under greppet och över det, i pysslingens storlek


def stor(p: Pose) -> float:
    return 1.0 if m_liten(p) else 1.28


# ---------------------------------------------------------------------------
# I rummet: (framåt, åt höger, höjd), på marken y = 0. Gäller i alla fem vyerna, efter att posen är klar.


def _na(p: Pose, s: str, x: float, y: float, ut: float = 0.0) -> None:
    """Handen till en punkt i bilden. ut: åt vilket håll armbågen pekar (1 höger i bild, -1 vänster, 0 som det brukar)."""
    if p.vy not in vinklar.SNETT:
        na(p, s, x, y, int(ut) or (1 if p.vy == "sida" else ut_f(p) if s == "F" else -ut_f(p)))
        return
    a, b = _langder(p.sk.matt)
    ax, ay = p.punkt(f"arm{s}_o")
    dx, dy = x - ax, y - ay
    d = math.hypot(dx, dy) or 1e-6
    n = max(abs(a - b) + 0.5, min(a + b - 0.05, d))
    hx, hy = ax + dx / d * n, ay + dy / d * n
    l = (a * a - b * b + n * n) / (2 * n)
    h = math.sqrt(max(0.0, a * a - l * l))
    ux, uy = dx / d, dy / d
    kand = [(ax + ux * l - uy * h * t, ay + uy * l + ux * h * t) for t in (1, -1)]
    # Armbågen neråt och bakåt, om ingen säger annat
    e = max(kand, key=lambda k: k[0] * ut) if ut else max(kand, key=lambda k: k[1] - 0.4 * k[0])
    _lem(p, f"arm{s}_o", (ax, ay), e, a)
    _lem(p, f"arm{s}_u", e, (hx, hy), b)
    _satt(p, "verktyg" if s == "F" else "andra", hx, hy, 0)


def i_bild(p: Pose, fram, hoger, y, lut=vinklar.MARK):
    return vinklar.bild(p.vy, fram, hoger, y, lut)


def skaft(p: Pose, ande, fram: float, hoger: float = 0.0, bredd: float = 1.0, langd: float = SKAFT) -> tuple[float, float]:
    """
    Räfsan för sig själv: skaftets ände i punkten `ande`, lutad så många grader framåt och åt höger. Svarar var greppet hamnar.
    """
    k = stor(p)
    a, b = math.radians(fram), math.radians(hoger)
    d = (math.sin(a) * math.cos(b), math.sin(b), -math.cos(a) * math.cos(b))
    x0, y0 = i_bild(p, *ande)
    x1, y1 = i_bild(p, *(q + w * langd * k for q, w in zip(ande, d)))
    _satt(p, "verktyg", x1, y1, math.degrees(math.atan2(x1 - x0, y0 - y1)), bredd, max(0.2, min(1.05, math.hypot(x1 - x0, y1 - y0) / (langd * k))))
    return x1, y1


def snurra_skaftet(p: Pose, varv: float, tjock: float = 0.55) -> None:
    """Skaftet vågrätt i handen, så många varv runt. 0 är framåt."""
    v = TAU * varv
    x, y = p.punkt("verktyg")
    dx, dy = vinklar.bild(p.vy, math.cos(v), math.sin(v), 0, 0.3)
    n = math.hypot(dx, dy)
    _satt(p, "verktyg", x, y, math.degrees(math.atan2(dx, -dy)), tjock + (1 - tjock) * abs(dy), max(0.2, min(1, n)))


def _mellan(f: float, tabell):
    """Var i tabellen (bildruta, plats, ...) vi är: (förra, nästa, hur långt)."""
    if f <= tabell[0][0]:
        return tabell[0], tabell[0], 0.0
    for a, b in zip(tabell, tabell[1:]):
        if f <= b[0]:
            return a, b, (f - a[0]) / (b[0] - a[0])
    return tabell[-1], tabell[-1], 0.0


def hatten(p: Pose, f: float, *tabell) -> None:
    """
    Mössan på väg. Tabellen är (bildruta, plats, vridning, båge): platsen är "huvud", "F" eller "B" (i handen) eller en punkt i
    rummet, och bågen är hur högt över den raka vägen dit den flyger.
    """
    r = p.sk.matt.r

    def plats(q):
        if q == "huvud":
            return (*p.punkt("hatt"), p.global_vridning("hatt"))
        if q in ("F", "B"):
            x, y = p.punkt("verktyg" if q == "F" else "andra")
            return x, y - 0.1 * r, 0.0
        return (*i_bild(p, *q), 0.0)
    a, b, u = _mellan(f, tabell)
    (x0, y0, r0), (x1, y1, r1) = plats(a[1]), plats(b[1])
    v0, v1 = r0 + a[2], r1 + b[2]
    _satt(p, "hatt", x0 + (x1 - x0) * u, y0 + (y1 - y0) * u - 4 * u * (1 - u) * (b[3] if len(b) > 3 else 0) * r, v0 + (v1 - v0) * u)


def runt_hoften(p: Pose, grader: float, upp: float = 0.0, fram: float = 0.0, hojd: float = 0.8) -> None:
    """Hela figuren ett varv runt sin mitt. hojd är hur högt över marken mitten är, i höfthöjder."""
    r, dx, dy, *_ = p.v["rot"]
    k = p.sk.matt.hoft_y * hojd
    a = math.radians(grader)
    # Punkten (0, k) i figuren ska ligga stilla när den vrids
    p.v["rot"][:3] = [r + grader, dx + k * math.sin(a) + vinklar.bild(p.vy, fram, 0, 0)[0], dy + k - k * math.cos(a) - upp + vinklar.bild(p.vy, fram, 0, 0, vinklar.MARK)[1]]


# ---------------------------------------------------------------------------
# Tabellerna, som i stridsrorelser.slag, med greppet och locket på köpet


def drag(n: int, sida, fram, bak, grepp=0.6, lock=None, brett=18, sen=None):
    """
    sida: (bildruta, (hx, hy, vinkel, rygg, knän, huvud[, förkortning[, grepp]])), rakt: (bildruta, (hx, hy, v, vridning, knän[, grepp])).
    lock: skölden, en plats eller en tabell över den. sen(p, f) lägger till något i sidovyn, framifrån och bakifrån.
    """
    fyll = lambda v, *mer: (*v, *mer[len(mer) - (NS - len(v)):]) if len(v) < NS else v  # noqa: E731
    NS = 8
    sida = [(f, fyll(v, 1.0, grepp or 0)) for f, v in sida]
    rakt = {vy: [(f, v if len(v) == 6 else (*v, grepp or 0)) for f, v in tab] for vy, tab in (("fram", fram), ("bak", bak))}
    lockat = lock if lock is None or isinstance(lock[0], tuple) else ((0, lock),)

    def rita(p: Pose, t: float):
        f = t * (n - 1)
        lk = nyckla(f, *lockat) if lockat else None
        if p.vy == "sida":
            hx, hy, vi, lut, kna, huv, sv, g = nyckla(f, *sida)
            stall(p, hx, hy, vi, lut, kna, huv, None if grepp is None else g, lk, brett, sv)
        else:
            hx, hy, v, vr, kna, g = nyckla(f, *rakt[p.vy])
            stall_djup(p, hx, hy, v, vr, kna, grepp=None if grepp is None else g, lock=lk)
        if sen:
            sen(p, f)
    return rita


def spegla(tabell):
    """Samma svep från andra hållet."""
    return [(f, (-v[0] + 0.1, v[1], v[2], -v[3], *v[4:])) if f not in (0, tabell[-1][0]) else (f, v) for f, v in tabell]


def _senare(tabell, *flytt):
    """Tabellens rutor flyttade: (från, till) för var och en."""
    d = dict(flytt)
    return [(d.get(f, f), v) for f, v in tabell]


# --- räfsan: andra slag -------------------------------------------------------

BAKHAND = drag(13, [(0, GARD), (3, (-0.10, -0.02, 78, -12, 8, 6, -0.7)), (4.6, (-0.20, -0.05, 80, -16, 9, 8, -1.0)), (6, (0.85, -0.02, 88, 16, 12, -4, 1.0)),
                    (8, (0.80, -0.20, 70, 6, 8, -4, 0.9)), (12, GARD)], spegla(SVEP_FRAM), spegla(SVEP_BAK))

# Vänder på räfsan och stöter med skaftänden
SKAFTET = drag(13, [(0, GARD), (3, (0.0, 0.12, -70, -10, 8, 2, 1.0, -0.4)), (4.4, (-0.15, 0.12, -80, -12, 9, 2, 1.0, -0.4)), (6, (0.72, 0.16, -88, 22, 16, -6, 1.0, -0.5)),
                    (7.5, (0.68, 0.18, -88, 20, 16, -6, 1.0, -0.5)), (12, GARD)],
               [(0, GARD_D), (3, (0.30, 0.0, 0.8, 26, 8)), (4.4, (0.34, -0.06, 0.85, 30, 9)), (6, (0.1, 0.40, 0.55, 6, 17)), (7.5, (0.1, 0.40, 0.55, 6, 17)), (12, GARD_D)],
               [(0, GARD_D), (3, (0.40, 0.42, -0.5, 20, 9)), (4.4, (0.42, 0.46, -0.5, 24, 10)), (6, (0.34, -0.02, -0.7, 10, 15)), (7.5, (0.34, 0.0, -0.7, 10, 15)), (12, GARD_D)])


# --- räfsan: konster ----------------------------------------------------------

# Siktar längs skaftet som med en biljardkö, mäter två gånger och stöter
def _biljard():
    s = lambda x, lut, g: (x, 0.22, 90, lut, 15, -lut * 0.7 + 4, 1.0, g)  # noqa: E731
    return drag(17, [(0, GARD), (2.5, s(0.10, 15, -0.75)), (4, s(-0.12, 13, -0.95)), (5.4, s(0.16, 16, -0.7)), (6.8, s(-0.14, 13, -0.97)), (8.2, s(-0.18, 12, -1.0)),
                     (10, s(0.86, 27, -0.1)), (12, s(0.82, 25, -0.1)), (16, GARD)],
                [(0, GARD_D), (2.5, (0.05, 0.12, -0.40, 5, 14)), (4, (0.05, 0.02, -0.34, 5, 14)), (5.4, (0.05, 0.16, -0.46, 5, 15)), (6.8, (0.05, 0.02, -0.34, 5, 14)), (8.2, (0.05, 0.0, -0.32, 5, 14)),
                 (10, (0.0, 0.52, -0.98, 2, 18)), (12, (0.0, 0.5, -0.94, 2, 18)), (16, GARD_D)],
                [(0, GARD_D), (2.5, (0.5, 0.3, 0.62, 8, 13)), (4, (0.5, 0.42, 0.54, 8, 13)), (5.4, (0.5, 0.26, 0.66, 8, 14)), (6.8, (0.5, 0.42, 0.54, 8, 13)), (8.2, (0.5, 0.44, 0.52, 8, 13)),
                 (10, (0.5, -0.12, 1.1, 5, 15)), (12, (0.5, -0.08, 1.05, 5, 15)), (16, GARD_D)], brett=21)


def snurr(p: Pose, t: float, n: int = 21):
    """Räfsan två och ett halvt varv runt över huvudet, och sedan ner."""
    f = t * (n - 1)
    upp = nyckla(f, (0, 0.0), (3, 1.0), (12, 1.0), (14, 0.0))
    ner = nyckla(f, (0, 0.0), (12, 0.0), (14, 1.0), (16, 1.0), (20, 0.0))
    g = math.sin(TAU * f / 4) * upp
    if p.vy == "sida":
        stall(p, nyckla(f, (0, 0.40), (3, 0.06), (12, 0.0), (14, 0.84), (16, 0.82), (20, 0.40)), nyckla(f, (0, 0.46), (3, -0.86), (12, -0.86), (14, 0.08), (16, 0.14), (20, 0.46)),
              nyckla(f, (0, 58), (3, 80), (12, -40), (14, 97), (16, 101), (20, 58)), 5 - 9 * upp + 20 * ner, 10 - 4 * upp + 3 * g + 8 * ner, -6 * upp - 3 * ner, 0.6, None, 18)
        if 0.05 < upp:
            na_rel(p, "B", 0.6 + 0.3 * upp, 0.3 - 0.14 * upp + 0.05 * g)      # pekar på den som ska få
    else:
        hx, hy, v, vr, kna = GARD_D
        stall_djup(p, *nyckla(f, (0, GARD_D), (3, (0.12, -0.86, 0.9, 0, 6)), (12, (0.12, -0.86, 0.9, 0, 6)), (14, (0.0, 0.42, -0.95, 4, 18) if p.vy == "fram" else (0.42, -0.10, 1.12, 5, 14)),
                              (16, (0.0, 0.46, -0.9, 4, 19) if p.vy == "fram" else (0.42, -0.06, 1.08, 5, 15)), (20, GARD_D)))
        if 0.05 < upp:
            x, y = axel(p, "B")
            na(p, "B", x + ut_f(p) * (0.16 - 0.55 * upp) * armlangd(p.sk.matt), y + (0.5 - 0.2 * upp + 0.05 * g) * armlangd(p.sk.matt), boj=ut_f(p))
    p.lagg("hatt", 0, 0, -1.5 * abs(g))


def _snurr_efter(p: Pose, t: float, n: int = 21):
    f = t * (n - 1)
    if 2.5 < f < 12.5:
        snurra_skaftet(p, nyckla(f, (2, 0.0), (5, 0.55), (8, 1.35), (12.5, 2.62)) if f < 5 else 0.55 + (f - 5) * 0.28)


# Tar i för ett hugg, hejdar sig mitt i, och sveper lågt i stället
FINTA = drag(17, [(0, GARD), (3, (0.10, -0.38, -40, -11, 4, -6)), (4.6, (0.42, -0.24, 26, 8, 12, -6)), (6, (0.36, -0.28, 14, 3, 9, -8)), (7.6, (0.02, 0.34, 78, -10, 15, -2, -0.55)),
                  (8.8, (-0.06, 0.36, 80, -13, 17, -4, -0.95)), (10, (0.80, 0.26, 92, 20, 16, -4, 1.0)), (11.6, (0.86, 0.22, 86, 23, 17, -4, 0.86)), (16, GARD)],
             [(0, GARD_D), (3, (0.05, -0.62, 0.95, -14, 2)), (4.6, (0.05, -0.2, 0.3, -6, 12)), (6, (0.05, -0.26, 0.4, -8, 10)), *((f + 4, v) for f, v in SVEP_FRAM[2:5]), (16, GARD_D)],
             [(0, GARD_D), (3, (0.05, -0.62, 0.7, -14, 2)), (4.6, (0.3, -0.3, 1.0, -4, 12)), (6, (0.25, -0.34, 0.92, -6, 10)), *((f + 4, v) for f, v in SVEP_BAK[2:5]), (16, GARD_D)])


# Ett helt varv på fläcken med räfsan rakt ut, som en släggkastare
_UTE, _UTE_D = (0.80, 0.30, 90, -7, 8, -4), {"fram": (0.05, 0.42, -0.62, 0, 8), "bak": (0.44, 0.0, 0.92, 4, 8)}


def _piruett(p, f):
    lyft = nyckla(f, (0, 0.0), (3, 0.0), (5, 1.0), (9, 1.0), (11, 0.0), (17, 0.0))
    p.lagg("rot", 0, 0, -2.5 * lyft * stor(p))
    if p.vy == "sida":
        p.lagg("benB_u", 34 * lyft)


PIRUETT = drag(18, [(0, GARD), (2.4, (0.10, 0.34, 84, -8, 12, 2)), (4, _UTE), (9, _UTE), (11, (0.86, 0.20, 90, 22, 16, -4)), (13, (0.84, 0.2, 86, 20, 16, -4)), (17, GARD)],
               *([(0, GARD_D), (2.4, (0.2, 0.36, v, 10, 13)), (4, _UTE_D[vy]), (9, _UTE_D[vy]), (11, t1), (13, t1), (17, GARD_D)]
                 for vy, v, t1 in (("fram", -0.3, (0.0, 0.5, -0.95, 4, 17)), ("bak", 0.8, (0.42, -0.1, 1.1, 5, 15)))), sen=_piruett)
PIRUETT_VARV = (0, 0, 0, 1, 2, 3, 4, 5, 6, 7, 8, 8, 9, 8, 8, 8, 8, 8)


# --- spottar i nävarna --------------------------------------------------------

def _hugg(f, tar):
    """Hugget uppifrån med träffen i rutan `tar`: (sida, fram, bak)."""
    s = nyckla(f, (tar - 4, (0.30, 0.10, 20, 0, 8, -2)), (tar - 2.6, (0.10, -0.40, -40, -12, 4, -6)), (tar - 1.4, (0.04, -0.48, -56, -16, 2, -8)), (tar, (0.84, 0.08, 97, 26, 18, -4)),
               (tar + 2, (0.82, 0.14, 101, 27, 19, -2)), (tar + 6, GARD))
    d = {"fram": (0.0, 0.42, -0.95, 4, 18), "bak": (0.42, -0.10, 1.12, 5, 14)}
    return s, {vy: nyckla(f, (tar - 4, GARD_D), (tar - 2.6, (0.05, -0.62, 0.9, -14, 2)), (tar - 1.4, (0.05, -0.68, 0.7, -16, 0)), (tar, e), (tar + 2, e), (tar + 6, GARD_D)) for vy, e in d.items()}


def spott(p: Pose, t: float, n: int = 22):
    """Ställer ifrån sig räfsan, spottar i nävarna, gnuggar dem och tar i så det känns."""
    f = t * (n - 1)
    if f >= 11:
        s, d = _hugg(f, 15)
        stall(p, *s, 0.6, None, 19) if p.vy == "sida" else stall_djup(p, *d[p.vy])
        return
    L = armlangd(p.sk.matt)
    fram = nyckla(f, (0, 0.0), (3, 1.0), (9, 1.0), (11, 0.0))
    spotta = nyckla(f, (0, 0.0), (3.4, 0.0), (5, 1.0), (6, 0.0))
    gnugg = math.sin(TAU * f / 2.6) * nyckla(f, (0, 0.0), (6, 0.0), (6.6, 1.0), (9, 1.0), (10, 0.0))
    sta(p, 15, 8)
    rikta(p, 58 if p.vy == "sida" else 17 * ut_f(p))
    if p.vy == "sida":
        p.vrid("kropp", 4 + 5 * fram + 4 * spotta)
        p.vrid("huvud", 6 * fram + 12 * spotta)
        for s, k in (("F", 1), ("B", -1)):
            x, y = axel(p, s)
            na(p, s, x + (0.62 + 0.0 * k) * L, y + (0.42 - 0.38 * fram * (1 - 0.4 * abs(gnugg)) + 0.10 * k * gnugg) * L)
    else:
        u = ut_f(p)
        p.lagg("huvud", 0, 0, (2 if p.vy == "fram" else -1) * fram + 3 * spotta)
        for s, k in (("F", 1), ("B", -1)):
            x, y = axel(p, s)
            na(p, s, k * u * 0.10 * L, y + (0.44 - 0.36 * fram + 0.10 * k * gnugg) * L, boj=u * k)
    p.vrid("hatt", 3 * spotta)


def _spott_efter(p: Pose, t: float, n: int = 22):
    f = t * (n - 1)
    if f < 0.5 or f >= 11:
        return
    L = armlangd(p.sk.matt)
    # Skaftet står i backen, lutat mot axeln
    skaft(p, (0.85 * L, 0.45 * L, 0), nyckla(f, (0, 20), (2, -19), (9, -19), (11, 10)), nyckla(f, (0, 0), (2, 5), (9, 5), (11, 0)))


# --- volten -------------------------------------------------------------------

VOLT_N, VOLT_TAR = 21, 14


def volt(p: Pose, t: float):
    """En kullerbytta i luften med räfsan i famnen. Pysslingen gör den högt och prydligt, drängen lågt, och mössan hamnar på sned."""
    f = t * (VOLT_N - 1)
    ihop = nyckla(f, (0, 0.0), (2.5, 0.0), (4.2, 1.0), (8.4, 1.0), (10, 0.0))
    ner = nyckla(f, (0, 0.0), (2, 1.0), (3.4, 0.0), (9.6, 0.0), (10.6, 1.0), (12.4, 0.2))
    if f > 10.6:
        s, d = _hugg(f, VOLT_TAR)
        w = nyckla(f, (10.6, 1.0), (12, 0.0))
        if p.vy == "sida":
            hx, hy, vi, lut, kna, huv = s
            stall(p, hx, hy, vi, lut + 14 * w, kna + 20 * w, huv, 0.6, None, 19)
        else:
            hx, hy, v, vr, kna = d[p.vy]
            stall_djup(p, hx, hy, v, vr, kna + 22 * w)
        return
    if p.vy == "sida":
        stall(p, *nyckla(f, (0, GARD), (2.4, (0.44, 0.60, 30, 20, 26, -4)), (4.2, (0.44, 0.52, 12, 34, 0, 26)), (8.4, (0.44, 0.52, 12, 34, 0, 26)), (10, (0.42, 0.46, 30, 20, 16, 0))), 0.5, None, 16)
        for s, d in (("F", 1), ("B", -1)):
            p.lagg(f"ben{s}_o", (-96 + 8 * d) * ihop)
            p.lagg(f"ben{s}_u", 104 * ihop)
    else:
        hx, hy, v, vr, kna = GARD_D
        stall_djup(p, hx - 0.26 * ihop, hy, v, vr * (1 - ihop), kna + 24 * ner)
        p.vrid("rot", 0)
        for s in "FB":
            p.skala(f"ben{s}_o", 1, 1 - 0.2 * ihop - 0.16 * ner)
            p.skala(f"ben{s}_u", 1, 1 - 0.15 * ihop)
            p.vrid(f"ben{s}_o", (-1 if s == "F" else 1) * ut_f(p) * 27 * ihop)
        if ihop < 0.02:
            marken(p)


def _volt_efter(p: Pose, t: float):
    f = t * (VOLT_N - 1)
    liten = m_liten(p)
    v = 360 * nyckla(f, (0, 0.0), (2.6, 0.0), (6.3, 0.5), (10, 1.0), (20, 1.0)) if f < 10 else 0
    u = min(1.0, max(0.0, (f - 2.4) / 7.6))
    hopp = 4 * u * (1 - u) * (36 if liten else 40) * stor(p) + 10 * stor(p) * nyckla(f, (0, 0.0), (2.4, 0.0), (3.4, 1.0), (9, 1.0), (10, 0.0)) * (0 if liten else -0.4)
    fram = stor(p) * nyckla(f, (0, 0.0), (2.4, -7.0), (10, 9.0), (15, 9.0), (20, 0.0))
    runt_hoften(p, v, hopp, fram, 1.0)
    if not liten and f > 9.5:
        p.v["hatt"][0] += nyckla(f, (9.5, 0.0), (10.4, 24.0), (17, 22.0), (19.4, 0.0))
        p.v["hatt"][2] += nyckla(f, (9.5, 0.0), (10.4, 2.0), (17, 2.0), (19.4, 0.0))


# --- majstången ---------------------------------------------------------------

STANG_N, STANG_TAR = 21, 13


def majstang(p: Pose, t: float):
    """Sätter räfsan i backen, tar sats runt den med fötterna i luften och sparkar till."""
    f = t * (STANG_N - 1)
    if f >= 16:
        # Rycker upp räfsan och är tillbaka i gardställningen
        if p.vy == "sida":
            stall(p, *nyckla(f, (16, (0.55, 0.30, 24, 2, 8, 0)), (20, GARD)), 0.6, None, 18)
        else:
            stall_djup(p, *nyckla(f, (16, (0.2, 0.3, 0.9, 6, 8)), (20, GARD_D)))
        return
    ute = nyckla(f, (0, 0.0), (2, 0.0), (4, 1.0), (10, 1.0), (12, 0.6), (15, 0.0))
    spark = nyckla(f, (0, 0.0), (11, 0.0), (13, 1.0), (14.6, 0.8), (17, 0.0))
    kliv = math.sin(TAU * f / 5)
    sta(p, 14, 9 * (1 - ute))
    if p.vy == "sida":
        p.vrid("kropp", 4 - 26 * ute - 16 * spark)
        p.vrid("huvud", 14 * ute + 8 * spark)
        p.lagg("benF_o", (-22 + 16 * kliv) * ute - 78 * spark)
        p.lagg("benF_u", (30 - 8 * kliv) * ute + 4 * spark)
        p.lagg("benB_o", (-14 - 16 * kliv) * ute + 10 * spark)
        p.lagg("benB_u", (34 + 8 * kliv) * ute)
    else:
        p.lagg("huvud", 0, 0, -2 * ute)
        p.vrid("rot", 5 * ute * kliv)
        k = -1 if p.vy == "fram" else 1
        p.skala("benF_o", 1, 1 - 0.30 * ute * max(0, kliv) - (0.55 if k < 0 else 0.4) * spark)
        p.skala("benB_o", 1, 1 - 0.30 * ute * max(0, -kliv))
    marken(p, 11 * stor(p) * nyckla(f, (0, 0.0), (3, 0.0), (5, 1.0), (10.5, 1.0), (12.5, 0.4), (14, 0.0)))
    p.vrid("hatt", -6 * ute)
    for s in "FB":
        na_rel(p, s, 0.6, 0.1) if p.vy == "sida" else na(p, s, 0, axel(p, s)[1] + 0.2 * armlangd(p.sk.matt), boj=ut_f(p) if s == "F" else -ut_f(p))


def _majstang_efter(p: Pose, t: float):
    f = t * (STANG_N - 1)
    if f >= 16:
        return
    k = stor(p)
    r = STANG_R * k
    v = math.radians(nyckla(f, (0, 26), (2, 2), (14, 2), (16, 16)))
    # Händerna tar om skaftet där det räcker upp till bröstet, den ena över den andra
    y = axel(p, "F")[1]
    for s, d in (("F", 0.06), ("B", 0.42)):
        h = min(SKAFT * 1.7 * k, max(20 * k, -(y + d * armlangd(p.sk.matt))))
        x1, y1 = i_bild(p, r + h * math.sin(v), 0, -h * math.cos(v))
        _na(p, s, x1, y1)
    # På tvären mot oss från sidan, annars täcker räfsan ansiktet
    skaft(p, (r, 0, 0), math.degrees(v), 0, 0.42 if p.vy == "sida" else 0.7 if p.vy in vinklar.SNETT else 1)


STANG_R = 15
STANG_VARV = (0, 0, 0, 0, 1, 2, 3, 4, 5, 6, 7, 8, *[8] * 9)


# --- det som går fel ----------------------------------------------------------

EFTER = 22          # ett vanligt slag, och resten är vad som hände sedan


def _svep_tabell(tar=6):
    return [(0, GARD), (3, (0.02, 0.34, 78, -10, 10, -2, -0.55)), (4.6, (-0.06, 0.36, 80, -13, 11, -4, -0.95)), (6, (0.80, 0.26, 92, 20, 16, -4, 1.0))]


def _hugg_tabell():
    return [(0, GARD), (3, (0.10, -0.38, -40, -11, 4, -6)), (4.6, (0.04, -0.46, -54, -15, 2, -8)), (6, (0.84, 0.08, 97, 25, 18, -4)), (8, (0.82, 0.14, 101, 26, 19, -2))]


def _hugg_rakt(vy):
    from people.stridsrorelser import HUGG_BAK, HUGG_FRAM
    return (HUGG_FRAM if vy == "fram" else HUGG_BAK)[:5]


_YR_SNURR = {"fram": (0.05, 0.42, -0.62, 0, 8), "bak": (0.44, 0.0, 0.92, 4, 8)}
_HANG = {"fram": (0.42, 0.62, 0.3, 14, 14), "bak": (0.42, 0.62, 0.5, 14, 14)}


def _yr(p: Pose, f: float):
    """Benen bär inte riktigt, och huvudet går fortfarande runt."""
    y = nyckla(f, (0, 0.0), (13, 0.0), (14.4, 1.0), (18, 0.8), (21, 0.0))
    v = TAU * (f - 13) / 4.4
    snurr = nyckla(f, (0, 0.0), (6, 0.0), (7.5, 1.0), (12.5, 1.0), (14, 0.0))
    if p.vy == "sida":
        p.lagg("kropp", 11 * y * math.sin(v))
        p.lagg("huvud", 12 * y * math.sin(v - 1.2))
        p.lagg("benF_o", -12 * y * math.cos(v))
        p.lagg("benB_o", 12 * y * math.cos(v))
        p.lagg("benB_u", 30 * snurr)
    else:
        p.lagg("rot", 8 * y * math.sin(v))
        p.lagg("huvud", 13 * y * math.sin(v - 1.2), 0, 1.5 * y)
    p.lagg("hatt", 9 * y * math.sin(v - 1.9), 0, -1.5 * y)
    marken(p, 2.5 * snurr * stor(p))


YR = drag(EFTER, [*_svep_tabell(), (7.6, _UTE), (12, _UTE), (14, (0.42, 0.72, 118, 8, 16, 8)), (18, (0.40, 0.70, 112, 6, 14, 6)), (21, GARD)],
          *([*(SVEP_FRAM if vy == "fram" else SVEP_BAK)[:4], (7.6, _YR_SNURR[vy]), (12, _YR_SNURR[vy]), (14, _HANG[vy]), (18, _HANG[vy]), (21, GARD_D)] for vy in ("fram", "bak")), sen=_yr)
YR_VARV = (*[0] * 7, 1, 2, 3, 4, 5, 6, 7, 8, *[8] * 7)


def mossan(p: Pose, t: float):
    """Tar i så att mössan far av. Känner efter på hjässan, tar upp den, slår av dammet mot låret och sätter på den igen."""
    f = t * (EFTER - 1)
    L = armlangd(p.sk.matt)
    bock = nyckla(f, (0, 0.0), (11, 0.0), (12.8, 1.0), (13.6, 1.0), (15.2, 0.0))
    kann = nyckla(f, (0, 0.0), (8.2, 0.0), (9.6, 1.0), (10.8, 1.0), (12, 0.0))
    torka = nyckla(f, (0, 0.0), (14.8, 0.0), (15.6, 1.0), (16.2, 0.4), (16.8, 1.0), (17.6, 0.0))
    pa = nyckla(f, (0, 0.0), (17.2, 0.0), (18.6, 1.0), (19.6, 1.0), (21, 0.0))
    stilla = nyckla(f, (0, 0.0), (8, 0.0), (9.4, 1.0), (19, 1.0), (21, 0.0))
    m = p.sk.matt
    if p.vy == "sida":
        hx, hy, vi, lut, kna, huv = nyckla(f, *_hugg_tabell(), (9.6, (0.34, 0.62, 40, 4, 8, 0)), (18.6, (0.34, 0.60, 40, 4, 8, 0)), (21, GARD))
        stall(p, hx, hy, vi - 10 * bock, lut + 62 * bock - 4 * kann, kna + 20 * bock, huv - 16 * kann - 22 * bock, 0.6 * (1 - stilla) + 0.6 * stilla, None, 18)
        if stilla > 0:
            x, y = axel(p, "B")
            mal = [(x + 0.1 * L, y + 0.9 * L, 1 - max(kann, bock, torka, pa)), (*_hjassa(p, 0.35, -0.95), kann), (HATT_X * stor(p), HATT_H * stor(p) * vinklar.MARK - 6, bock), (x + 0.36 * L, y + 0.80 * L, torka), (*_hjassa(p, 0.75, -0.55), pa)]
            _hand_dit(p, mal, stilla)
    else:
        u = ut_f(p)
        hx, hy, v, vr, kna = nyckla(f, *_hugg_rakt(p.vy), (9.6, (0.62, 0.5, 0.8, 10, 6)), (18.6, (0.62, 0.5, 0.8, 10, 6)), (21, GARD_D))
        stall_djup(p, hx, hy, v, vr, kna + 40 * bock)
        p.lagg("huvud", 0, 0, (13 if p.vy == "fram" else 5) * bock * stor(p) - 2 * kann)
        p.lagg("kropp", 0, 0, 8 * bock * stor(p))
        if stilla > 0:
            x, y = axel(p, "B")
            gx, gy = vinklar.bild(p.vy, HATT_X * stor(p), HATT_H * stor(p), -4, vinklar.MARK)
            mal = [(x - u * 0.12 * L, y + 0.92 * L, 1 - max(kann, bock, torka, pa)), (*_hjassa(p, -u * 0.35, -0.9), kann), (gx, min(gy, y + 0.98 * L), bock), (x - u * 0.02 * L, y + 0.76 * L, torka),
                   (*_hjassa(p, -u * 0.8, -0.5), pa)]
            _hand_dit(p, mal, stilla, boj=u)


HATT_X, HATT_H = 27, -24        # där mössan landar: framför hen och åt vänster, så att den syns från alla håll


def _hjassa(p: Pose, x: float, y: float):
    from people.gester import pa_huvudet
    return pa_huvudet(p, x, y)


def _hand_dit(p: Pose, mal, vikt: float, boj: int = 1):
    """B-handen till det mål som väger mest, mjukt från greppet om skaftet."""
    n = sum(k for *_, k in mal) or 1
    x, y = sum(a * k for a, _, k in mal) / n, sum(b * k for _, b, k in mal) / n
    x0, y0 = p.punkt("andra")
    na(p, "B", x0 + (x - x0) * vikt, y0 + (y - y0) * vikt, boj)


def _mossan_efter(p: Pose, t: float):
    f = t * (EFTER - 1)
    if f < 5.6 or f > 19.6:
        return
    k = stor(p)
    r = p.sk.matt.r
    hatten(p, f, (5.6, "huvud", 0), (9.4, (HATT_X * k, HATT_H * k, -0.25 * r), 200, 1.2), (13.2, (HATT_X * k, HATT_H * k, -0.25 * r), 200), (13.8, "B", 170), (15.2, "B", 110), (15.6, "B", 80), (16.2, "B", 100), (16.8, "B", 80),
           (18.4, "huvud", -14), (19.2, "huvud", -8), (19.6, "huvud", 0))


def trampa(p: Pose, t: float):
    """Kliver på räfsan, och skaftet slår upp. Näsan."""
    f = t * (EFTER - 1)
    L = armlangd(p.sk.matt)
    aj = nyckla(f, (0, 0.0), (10.6, 0.0), (11.4, 1.0), (13, 0.6), (17, 0.3), (19, 0.0))
    nasa = nyckla(f, (0, 0.0), (11.4, 0.0), (13, 1.0), (17, 1.0), (19, 0.0))
    kliv = nyckla(f, (0, 0.0), (8, 0.0), (9.4, 1.0), (10.6, 0.3), (13, 0.0))
    slappt = nyckla(f, (0, 0.0), (7.4, 0.0), (9, 1.0), (18, 1.0), (20, 0.0))
    if p.vy == "sida":
        stall(p, *nyckla(f, *_hugg_tabell()[:4], (7.6, (0.80, 0.52, 118, 27, 20, -2)), (9.2, (0.30, 0.80, 118, 8, 10, 4)), (18, (0.40, 0.66, 80, 4, 10, 2)), (21, GARD)), 0.6, None, 17)
        p.lagg("kropp", -20 * aj)
        p.lagg("huvud", -24 * aj + 10 * nasa)
        p.lagg("benF_o", -40 * kliv)
        p.lagg("benF_u", 26 * kliv)
        if slappt:
            x, y = axel(p, "B")
            _hand_dit(p, [(x + 0.18 * L, y + 0.9 * L, 1 - nasa), (*_hjassa(p, 0.95, 0.28), nasa)], slappt)
    else:
        u = ut_f(p)
        stall_djup(p, *nyckla(f, *_hugg_rakt(p.vy)[:4], (7.6, (0.1, 0.62, -0.8, 6, 20) if p.vy == "fram" else (0.42, 0.3, 0.6, 5, 16)), (9.2, (0.5, 0.86, 0.3, 4, 8)), (18, (0.46, 0.7, 0.4, 8, 9)), (21, GARD_D)))
        p.skala("benF_o", 1, 1 - 0.32 * kliv)
        p.lagg("huvud", 10 * aj * u, 0, (-5 if p.vy == "fram" else 5) * aj)
        p.lagg("rot", 5 * aj * u)
        if slappt:
            x, y = axel(p, "B")
            _hand_dit(p, [(x - u * 0.14 * L, y + 0.92 * L, 1 - nasa), (*_hjassa(p, 0, 0.35), nasa)], slappt, boj=u)
    p.lagg("hatt", -16 * aj, 0, -8 * aj * stor(p))
    marken(p)


def _trampa_efter(p: Pose, t: float):
    f = t * (EFTER - 1)
    if not 7.8 < f < 18.6:
        return
    k = stor(p)
    # Tänderna i backen framför foten: skaftet ligger bort från hen, far upp i ansiktet och faller tillbaka
    v = nyckla(f, (7.8, 0.12), (9.6, 0.0), (11.0, 1.0), (12.0, 0.90), (14.6, 0.02), (15.4, 0.10), (16.2, 0.0), (17, 0.0), (18.6, 0.6))
    fot = 20 * k
    grader = 90 - 98 * v        # skaftänden från rakt fram till lodrätt över foten
    a = math.radians(grader)
    lang = HUVUD * k
    # Greppet ligger så långt från tänderna, och skaftet pekar mot dem
    gx, gy = fot + math.sin(a) * lang, -math.cos(a) * lang - 2
    x0, y0 = i_bild(p, fot, 0, -2)
    x1, y1 = i_bild(p, gx, 0, gy)
    _satt(p, "verktyg", x1, y1, math.degrees(math.atan2(x0 - x1, y1 - y0)), 1, max(0.3, min(1.05, math.hypot(x1 - x0, y1 - y0) / lang)))


def klamma(p: Pose, t: float):
    """Cyklisten till fots: byxklämman har åkt upp. Den ska sitta."""
    f = t * (EFTER - 1)
    bock = nyckla(f, (0, 0.0), (8.4, 0.0), (11, 1.0), (16.6, 1.0), (19, 0.0))
    nyp = math.sin(TAU * f / 2.2) * nyckla(f, (0, 0.0), (11, 0.0), (11.6, 1.0), (15.4, 1.0), (16, 0.0))
    k = stor(p)
    if p.vy == "sida":
        hx, hy, vi, lut, kna, huv = nyckla(f, *_hugg_tabell(), (10.6, (0.50, 0.50, 20, 4, 9, 0)), (17, (0.50, 0.50, 20, 4, 9, 0)), (21, GARD))
        stall(p, hx, hy + 0.12 * bock, vi, lut + 58 * bock, kna + 20 * bock, huv - 8 * bock + 4 * nyp, 0.6, None, 18)
        if bock:
            x, y = p.punkt("benF_u", -3 * k, p.sk.matt.ben[1] * 0.55)
            _hand_dit(p, [(x + 1.6 * nyp, y, 1)], bock)
    else:
        u = ut_f(p)
        stall_djup(p, *nyckla(f, *_hugg_rakt(p.vy), (10.6, (0.62, 0.5, 0.85, 8, 8)), (17, (0.62, 0.5, 0.85, 8, 8)), (21, GARD_D)))
        sta(p, 0, 8 + 34 * bock)
        p.lagg("kropp", 0, 0, 15 * bock * k)
        p.lagg("huvud", 5 * bock * u, 0, (9 if p.vy == "fram" else 3) * bock * k)
        if bock:
            x, y = p.punkt("benB_u", 0, p.sk.matt.ben[1] * 0.4)
            _hand_dit(p, [(x + 1.6 * nyp, min(y, axel(p, "B")[1] + 0.98 * armlangd(p.sk.matt)), 1)], bock, boj=u)


# ---------------------------------------------------------------------------
# Högaffeln och locket

def _knuff_sen(p, f):
    k = nyckla(f, (0, 0.0), (3, -0.4), (4, -0.4), (5, 1.0), (7.5, 0.9), (12, 0.0))
    if p.vy != "sida" and k:
        L, u = armlangd(p.sk.matt), ut_f(p)
        x, y = axel(p, "B")
        if p.vy == "fram":
            na(p, "B", x + u * (0.16 + 0.24 * max(0, k)) * L, y + (0.40 + 0.14 * k) * L, boj=u)
            p.skala("andra", 1 + 0.16 * k, 1 + 0.16 * k)
        else:
            na(p, "B", x + u * (0.16 - 0.5 * max(0, k)) * L, y + (0.40 - 0.36 * k) * L, boj=u)
            p.skala("andra", 1 - 0.08 * k, 1 - 0.08 * k)
        p.vrid("andra", -p.global_vridning("armB_u"))


_BAKOM = {"fram": (0.62, 0.62, 0.72, 14, 12), "bak": (0.62, 0.62, 0.72, 14, 12)}
KNUFFEN = drag(13, [(0, STOTGARD), (3, (-0.02, 0.62, 52, -9, 14, 2)), (4, (-0.06, 0.62, 50, -10, 15, 2)), (5, (-0.10, 0.66, 40, 25, 17, -8)), (7.5, (-0.06, 0.64, 44, 23, 16, -8)), (12, STOTGARD)],
               *([(0, GARD_D), (3, _BAKOM[vy]), (7.5, _BAKOM[vy]), (12, GARD_D)] for vy in ("fram", "bak")), grepp=None,
               lock=((0, LOCK), (3, (0.24, 0.30)), (4, (0.20, 0.30)), (5, (0.99, 0.02)), (7.5, (0.96, 0.06)), (12, LOCK)), brett=22, sen=_knuff_sen)


def _trumma():
    """Dunkar tjugan två gånger i locket: kom då!"""
    fram, bak = (_flytta(STOT_FRAM, 6), _flytta(STOT_BAK, 6))
    upp, dunk = (0.10, 0.10, 4, -3, 8, -4), (0.20, 0.20, 50, 3, 13, 4)
    uppr, dunkr = (0.44, 0.22, 0.85, 20, 6), (0.26, 0.22, 0.85, -44, 12)
    rakt = [(1.8, uppr), (3, dunkr), (4.6, uppr), (6, dunkr), (7.6, uppr)]
    return drag(18, [(0, STOTGARD), (1.8, upp), (3, dunk), (4.6, upp), (6, dunk), (7.6, upp), (9, (0.0, 0.40, 80, -9, 13, -2)), (10, (-0.06, 0.40, 82, -11, 14, -2)), (11, (0.80, 0.24, 88, 24, 18, -8)),
                     (13, (0.76, 0.26, 88, 22, 17, -8)), (17, STOTGARD)], [(0, GARD_D), *rakt, *fram], [(0, GARD_D), *rakt, *bak], grepp=None,
                lock=((0, LOCK), (1.8, (0.66, 0.16)), (3, (0.60, 0.20)), (4.6, (0.66, 0.16)), (6, (0.60, 0.20)), (7.6, (0.62, 0.18)), (10, LOCK)), brett=21)


def _flytta(tabell, d):
    return [(f + d, v) for f, v in tabell[1:]]


# Låtsas sticka mot tårna och stöter uppifrån
STOTFINTA = drag(17, [(0, STOTGARD), (3, (0.06, 0.62, 110, 6, 20, -4)), (4.6, (0.46, 0.60, 116, 16, 20, -6)), (5.8, (0.42, 0.60, 116, 14, 20, -8)), (8, (0.02, -0.34, 104, -7, 9, 2)), (9, (-0.06, -0.40, 108, -10, 8, 2)),
                      (10, (0.76, 0.0, 112, 25, 17, 0)), (12, (0.72, 0.04, 112, 23, 17, 0)), (16, STOTGARD)],
                 [(0, GARD_D), (3, (0.2, 0.5, -0.5, 6, 18)), (4.6, (0.1, 0.62, -0.8, 4, 20)), (5.8, (0.1, 0.6, -0.76, 4, 19)), *_flytta(STOT_FRAM, 5)][:5] + _flytta(STOT_FRAM, 5)[1:],
                 [(0, GARD_D), (3, (0.5, 0.5, 0.5, 6, 18)), (4.6, (0.5, 0.34, 0.8, 4, 20)), (5.8, (0.5, 0.36, 0.76, 4, 19))] + _flytta(STOT_BAK, 5)[1:], grepp=None, lock=LOCK, brett=22)


def _kura_sen(p, f):
    if p.vy == "sida":
        return
    k = nyckla(f, (0, 0.0), (2.4, 1.0), (8.4, 1.0), (10.6, 0.0))
    kika = nyckla(f, (0, 0.0), (4, 0.0), (5, 1.0), (6.6, 1.0), (7.6, 0.0))
    L, u = armlangd(p.sk.matt), ut_f(p)
    x, y = axel(p, "B")
    p.lagg("huvud", 0, 0, (7 * k - 7 * kika) * stor(p))
    if p.vy == "fram":
        na(p, "B", x + u * (0.16 + 0.24 * k) * L, y + (0.40 - 0.56 * k + 0.16 * kika) * L, boj=u)
    p.vrid("andra", -p.global_vridning("armB_u"))


# Kurar ihop bakom dörren, kikar över kanten och sticker till
KURA = drag(18, [(0, STOTGARD), (2.4, (0.05, 0.50, 60, 20, 36, 10)), (4, (0.05, 0.50, 60, 20, 36, 10)), (5, (0.05, 0.50, 60, 2, 22, -6)), (6.6, (0.05, 0.50, 60, 2, 22, -6)), (7.6, (0.02, 0.48, 66, 19, 35, 8)),
                 (9.6, (-0.06, 0.42, 80, -6, 22, 0)), (11, (0.80, 0.24, 88, 25, 18, -8)), (13, (0.76, 0.26, 88, 23, 17, -8)), (17, STOTGARD)],
            [(0, GARD_D), (2.4, (0.6, 0.55, 0.7, 12, 36)), (4, (0.6, 0.55, 0.7, 12, 36)), (5, (0.6, 0.5, 0.75, 12, 24)), (6.6, (0.6, 0.5, 0.75, 12, 24)), (7.6, (0.6, 0.55, 0.6, 12, 34)), *_flytta(STOT_FRAM, 6)[1:]],
            [(0, GARD_D), (2.4, (0.6, 0.55, 0.7, 12, 36)), (4, (0.6, 0.55, 0.7, 12, 36)), (5, (0.6, 0.5, 0.75, 12, 24)), (6.6, (0.6, 0.5, 0.75, 12, 24)), (7.6, (0.6, 0.55, 0.6, 12, 34)), *_flytta(STOT_BAK, 6)[1:]], grepp=None,
            lock=((0, LOCK), (2.4, (0.52, -0.56)), (4, (0.52, -0.56)), (5, (0.62, 0.02)), (6.6, (0.62, 0.02)), (7.6, (0.52, -0.54)), (9.6, (0.52, 0.10)), (11, LOCK)), brett=22, sen=_kura_sen)


# --- tjugan fastnar -----------------------------------------------------------

FAST_N, RYCK, LOSS = 21, (9.4, 11.8, 14.0), 14.4


def fast(p: Pose, t: float):
    """Stöter så att tjugan går i backen. Den sitter. Rycker, rycker igen, och så släpper den på en gång."""
    f = t * (FAST_N - 1)
    ryck = nyckla(f, (0, 0.0), (8.6, 0.0), (9.4, 1.0), (10.4, 0.2), (11.8, 1.2), (12.6, 0.3), (LOSS, 1.5), (15.2, 0.0))
    ram = nyckla(f, (0, 0.0), (LOSS, 0.0), (15.6, 1.0), (17, 0.7), (20, 0.0))
    vev = math.sin(TAU * f / 2.6)
    if p.vy == "sida":
        s = nyckla(f, (0, STOTGARD), (3, (0.0, 0.40, 80, -9, 13, -2)), (4.4, (-0.06, 0.40, 82, -11, 14, -2)), (5, (0.80, 0.30, 94, 24, 18, -8)), (7, (0.70, 0.56, 118, 25, 20, -4)), (8.6, (0.70, 0.62, 122, 20, 18, -2)),
                   (LOSS, (0.62, 0.60, 118, 14, 18, 0)), (15.6, (0.20, -0.30, 0, -14, 8, -4)), (17.4, (0.16, 0.0, 30, -6, 8, 0)), (20, STOTGARD))
        lock = nyckla(f, (0, LOCK), (LOSS, LOCK), (15.6, (-0.5, -0.4)), (17.4, (0.2, 0.0)), (20, LOCK))
        stall(p, *s, None, lock, 22)
        p.lagg("kropp", -17 * ryck - 14 * ram)
        p.lagg("huvud", 7 * ryck - 6 * ram)
        p.lagg("benF_o", -34 * ram)
        p.lagg("benF_u", 18 * ram)
        p.lagg("rot", 0, (-3 * ryck - 9 * ram) * stor(p))
        marken(p)
    else:
        u = ut_f(p)
        d = {"fram": [(5, (0.0, 0.52, -0.98, 2, 17)), (8.6, (0.05, 0.62, -0.9, 4, 18))], "bak": [(5, (0.5, 0.0, 1.0, 5, 14)), (8.6, (0.5, 0.36, 0.5, 5, 16))]}[p.vy]
        stall_djup(p, *nyckla(f, (0, GARD_D), *(STOT_FRAM if p.vy == "fram" else STOT_BAK)[1:3], *d, (LOSS, d[1][1]), (15.6, (0.5, -0.5, 1.0, -8, 6)), (17.4, (0.5, 0.0, 0.9, 8, 8)), (20, GARD_D)), grepp=None, lock=LOCK)
        p.lagg("huvud", 0, 0, (-3 if p.vy == "fram" else 1.5) * (ryck + ram))
        p.lagg("rot", 5 * vev * ryck + 9 * u * ram)
        p.skala("benF_o", 1, 1 - 0.3 * ram)
        if ram:
            x, y = axel(p, "B")
            L = armlangd(p.sk.matt)
            na(p, "B", x - u * (0.16 - 0.8 * ram) * L, y + (0.40 - 0.5 * ram) * L, boj=u)
        marken(p)
    p.lagg("hatt", -8 * ram, 0, -5 * ram * stor(p))


def _fast_efter(p: Pose, t: float):
    f = t * (FAST_N - 1)
    if not 6.8 < f <= LOSS:
        return
    # Tänderna i backen, och skaftet lutar mot hen och rycks bakåt
    k = stor(p)
    ryck = nyckla(f, (0, 0.0), (8.6, 0.0), (9.4, 1.0), (10.4, 0.2), (11.8, 1.2), (12.6, 0.3), (LOSS, 1.5))
    v = math.radians(-52 + 9 * ryck)
    fot, langd = 46 * k, 58 * k
    x0, y0 = i_bild(p, fot, 0, 2)
    x1, y1 = i_bild(p, fot + math.sin(v) * langd, 0, -math.cos(v) * langd)
    _na(p, "F", x1, y1)
    _satt(p, "verktyg", x1, y1, math.degrees(math.atan2(x0 - x1, y1 - y0)), 1, max(0.3, min(1.05, math.hypot(x1 - x0, y1 - y0) / langd)))


HJALM_N = 20


def hjalmen(p: Pose, t: float):
    """Tar i så att mössan åker ner över ögonen. Letar, sticker ut i tomma luften och får upp den igen."""
    f = t * (HJALM_N - 1)
    blind = nyckla(f, (0, 0.0), (6.4, 0.0), (7.2, 1.0), (15.4, 1.0), (16.4, 0.0))
    let = math.sin(TAU * (f - 7) / 6) * blind
    upp = nyckla(f, (0, 0.0), (13.4, 0.0), (15, 1.0), (16.6, 1.0), (18.4, 0.0))
    if p.vy == "sida":
        s = nyckla(f, (0, STOTGARD), (3, (0.0, 0.40, 80, -9, 13, -2)), (4.4, (-0.06, 0.40, 82, -11, 14, -2)), (5, (0.80, 0.24, 88, 24, 18, -8)), (7, (0.70, 0.28, 90, 20, 16, -4)), (9, (0.30, 0.30, 70, 2, 9, -8)),
                   (10.4, (0.72, 0.20, 84, 8, 10, -8)), (12, (0.34, 0.34, 66, 2, 9, -8)), (19, STOTGARD))
        x, y = axel(p, "B")
        stall(p, *s, None, nyckla(f, (0, LOCK), (13.4, LOCK), (15, (0.46, -0.36)), (16.6, (0.40, -0.46)), (18.4, LOCK)), 20)
        p.lagg("huvud", 13 * let - 8 * upp)
    else:
        tab = STOT_FRAM if p.vy == "fram" else STOT_BAK
        stall_djup(p, *nyckla(f, *tab[:3], (5, tab[3][1]), (7, tab[4][1]), (9, GARD_D), (10.4, (0.7, 0.3, 0.5, 40, 9)), (12, GARD_D), (19, GARD_D)), grepp=None,
                   lock=nyckla(f, (0, LOCK), (13.4, LOCK), (15, (0.46, -0.44)), (16.6, (0.46, -0.52)), (18.4, LOCK)))
        p.lagg("huvud", 13 * let, 3 * let)
    r = p.sk.matt.r
    p.lagg("hatt", 0, 0, 0.52 * r * blind)
    p.lagg("hatt", -7 * upp * (1 - blind))


# ---------------------------------------------------------------------------
# Paraderna. Slaget kom just: k är hur mycket det fortfarande känns.

def nastan(lock: bool):
    """Böjer sig så långt bakåt att det nästan bär av: ena benet i luften och armen som en väderkvarn."""
    n = 13

    def rita(p: Pose, t: float):
        f = t * (n - 1)
        k = nyckla(f, (0, 0.5), (1.2, 1.0), (7.5, 0.92), (9.4, -0.12), (12, 0.0))
        v = TAU * f / 4.2
        ben = nyckla(f, (0, 0.3), (1.4, 1.0), (7.0, 1.0), (8.6, 0.0))
        L = armlangd(p.sk.matt)
        if p.vy == "sida":
            bas = STOTGARD if lock else GARD
            hx, hy, vi, lut, kna, huv = bas
            stall(p, hx + 0.18 * k, hy - 0.56 * k, vi - 74 * k, lut - 31 * k, kna + 4 * k, huv + 14 * k, None if lock else 0.6, LOCK if lock else None, 14)
            p.lagg("benF_o", -46 * ben)
            p.lagg("benF_u", 30 * ben)
            p.lagg("rot", 0, -5 * k * stor(p))
            if k > 0.05:
                x, y = axel(p, "B")
                x0, y0 = p.punkt("andra")
                w = min(1, k * 1.5)
                na(p, "B", x0 + (x + 0.8 * L * math.cos(v) - x0) * w, y0 + (y - 0.8 * L * math.sin(v) - y0) * w)
        else:
            u = ut_f(p)
            x, y, vv, vr, kn = GARD_D
            stall_djup(p, x + 0.1 * k, y - 0.6 * k, vv, vr + 40 * k, kn + 4 * k, None if lock else 0.6, LOCK if lock else None)
            p.lagg("huvud", 0, 0, (-4 if p.vy == "fram" else 5) * k)
            p.lagg("rot", 7 * u * k + 3 * math.sin(v) * ben)
            p.skala("benF_o", 1, 1 - 0.34 * ben)
            if k > 0.05:
                x, y = axel(p, "B")
                x0, y0 = p.punkt("andra")
                w = min(1, k * 1.5)
                na(p, "B", x0 + (x - u * (0.45 + 0.35 * math.cos(v)) * L - x0) * w, y0 + (y - 0.75 * L * math.sin(v) - y0) * w, boj=u)
        if lock:
            p.vrid("andra", -p.global_vridning("armB_u") + 30 * k * math.sin(v))
        p.vrid("hatt", -10 * k)
        marken(p)
    return rita, n


def duckar(lock: bool):
    """Duckar. Slaget tar i mössan, som lyfter och landar igen, lite på sned."""
    n = 12

    def rita(p: Pose, t: float):
        f = t * (n - 1)
        k = nyckla(f, (0, 0.55), (1.0, 1.0), (5, 0.96), (8, 0.1), (11, 0.0))
        kika = nyckla(f, (0, 0.0), (3.4, 0.0), (4.6, 1.0), (6, 1.0), (8, 0.0))
        if p.vy == "sida":
            hx, hy, vi, lut, kna, huv = STOTGARD if lock else GARD
            stall(p, hx + 0.12 * k, hy + 0.06 * k, vi + 14 * k, lut + 20 * k, kna + 40 * k, huv + 16 * k - 34 * kika, None if lock else 0.6, (LOCK[0], LOCK[1] - 0.40 * k) if lock else None, 22)
        else:
            x, y, v, vr, kn = GARD_D
            stall_djup(p, x + 0.1 * k, y + 0.08 * k, v - 0.2 * k, vr + 16 * k, kn + 44 * k, None if lock else 0.6, (LOCK[0], LOCK[1] - 0.44 * k) if lock else None)
            p.lagg("huvud", 0, 0, (8 if p.vy == "fram" else 6) * k * stor(p) - 5 * kika)
            p.lagg("kropp", 0, 0, 4 * k * stor(p))
        r = p.sk.matt.r
        lyft = nyckla(f, (0, 0.5), (1.4, 1.0), (3.2, 0.0), (11, 0.0))
        sned = nyckla(f, (0, 0.2), (1.4, 1.0), (3.2, 0.7), (7.6, 0.7), (9.4, 0.0), (11, 0.0))
        p.lagg("hatt", 24 * sned * (1 if p.vy == "sida" else ut_f(p)), 0, -1.0 * r * lyft)
    return rita, n


def darrar(p: Pose, t: float):
    """Slaget tar mitt i locket, och hela karlen ringer som en klocka."""
    n = 13
    f = t * (n - 1)
    k = nyckla(f, (0, 0.5), (1, 1.0), (8, 0.8), (12, 0.0))
    d = (1 if round(f) % 2 else -1) * nyckla(f, (0, 0.0), (0.8, 1.0), (8.4, 0.35), (10, 0.0))
    if p.vy == "sida":
        hx, hy, vi, lut, kna, huv = STOTGARD
        stall(p, hx - 0.1 * k, hy + 0.1 * k, vi - 14 * k + 7 * d, lut - 9 * k + 2.4 * d, kna + 9 * k + 5 * d, huv + 8 * k - 9 * d, None, (0.70 + 0.05 * d, -0.10 * k + 0.28 * (1 - k)), 20)
    else:
        x, y, v, vr, kn = GARD_D
        stall_djup(p, x, y - 0.1 * k, v, vr + 20 * k + 8 * d, kn + 9 * k + 5 * d, None, (0.5, 0.16 - 0.35 * k))
        p.lagg("huvud", 9 * d, 1.6 * d)
    p.lagg("andra", 7 * d, 1.4 * d)
    p.lagg("hatt", -7 * d, 0, -2.6 * abs(d) * stor(p))


def snurrar_locket(p: Pose, t: float):
    """Locket far runt på näven som ett snurrande mynt. Hen tittar på det tills det har stannat."""
    n = 14
    f = t * (n - 1)
    k = nyckla(f, (0, 0.5), (1, 1.0), (9.6, 1.0), (13, 0.0))
    v = TAU * (f * 0.36 if f < 5 else 1.8 + (f - 5) * 0.24 if f < 10 else 3.0)
    if p.vy == "sida":
        hx, hy, vi, lut, kna, huv = STOTGARD
        stall(p, hx - 0.1 * k, hy + 0.14 * k, vi - 14 * k, lut - 8 * k, kna + 6 * k, huv + 9 * k, None, (0.52 + 0.20 * k, 0.28 - 0.36 * k), 19)
    else:
        x, y, vv, vr, kn = GARD_D
        stall_djup(p, x, y + 0.06 * k, vv, vr + 10 * k, kn + 6 * k, None, (0.5, 0.28 - 0.42 * k))
        p.lagg("huvud", -7 * k * ut_f(p))
    if f < 10:
        p.skala("andra", max(0.12, abs(math.cos(v))), 1)


# ---------------------------------------------------------------------------
# Skyttarna

def _pa_kna(p: Pose, a: float):
    """Ner på ena knät: det bortre i backen, det närmaste under armbågen."""
    m = p.sk.matt
    if p.vy == "sida":
        for ben, v in (("benF_o", -84), ("benF_u", 82), ("benB_o", 8), ("benB_u", 78)):
            p.v[ben][0] += (v - p.v[ben][0]) * a
        marken(p)
        knat = p.punkt("benB_u")[1] + m.bentjock * 0.4
        p.lagg("rot", 0, 0, -max(0, knat))
    else:
        p.skala("benF_o", 1, 1 - 0.62 * a)
        p.skala("benB_u", 1, 1 - 0.75 * a)
        marken(p)


def pa_kna(rita, n, tar, ner=5, upp=5):
    """Ett skott från ena knät. Skottet är som det brukar, med samma träff."""
    def r(p: Pose, t: float):
        f = t * (n - 1)
        a = nyckla(f, (0, 0.0), (ner - 1, 1.0), (n - upp, 1.0), (n - 1, 0.0))
        rita(p, t)
        _pa_kna(p, a)
    return r


def tittar(rita, n0, n, stanna=1.0):
    """Skottet som det brukar, och sedan handen över ögonen: tog det?"""
    from people.gester import pa_huvudet

    def r(p: Pose, t: float):
        f = t * (n - 1)
        rita(p, min(stanna, f / (n0 - 1)) + (1 - stanna) * nyckla(f, (n - 5, 0.0), (n - 1, 1.0)))
        a = nyckla(f, (0, 0.0), (9.5, 0.0), (12, 1.0), (n - 4, 1.0), (n - 1, 0.0))
        nick = nyckla(f, (0, 0.0), (n - 7.5, 0.0), (n - 6.2, 1.0), (n - 5, 0.0))
        if a <= 0:
            return
        if p.vy == "sida":
            p.lagg("kropp", 10 * a)
            p.lagg("huvud", -9 * a + 13 * nick)
            mal = pa_huvudet(p, 0.78, -0.42)
        else:
            p.lagg("huvud", 0, 0, (-1.5 if p.vy == "fram" else 1.5) * a + 2.5 * nick)
            mal = pa_huvudet(p, -ut_f(p) * 0.45, -0.42)
        _hand_dit(p, [(*mal, 1)], a, 1 if p.vy == "sida" else -ut_f(p))
        p.lagg("rot", 0, 0, -2.5 * a * stor(p) * (1 - nick))
    return r


def smiskad(rita, n0, n):
    """Gummibandet tog på fingrarna. Skakar handen och stoppar tummen i mun."""
    from people.gester import pa_huvudet

    def r(p: Pose, t: float):
        f = t * (n - 1)
        rita(p, min(1.0, f / (n0 - 1)))
        a = nyckla(f, (0, 0.0), (8.2, 0.0), (9.4, 1.0), (n - 4, 1.0), (n - 1, 0.0))
        mun = nyckla(f, (0, 0.0), (13, 0.0), (14.6, 1.0), (n - 4, 1.0), (n - 1, 0.0))
        sk = math.sin(TAU * f / 2.0 + 0.7) * a * (1 - mun)
        aj = nyckla(f, (0, 0.0), (8.2, 0.0), (9.2, 1.0), (13, 0.5), (n - 4, 0.3), (n - 1, 0.0))
        if a <= 0:
            return
        L = armlangd(p.sk.matt)
        x, y = axel(p, "B")
        if p.vy == "sida":
            p.lagg("kropp", 12 * aj)
            p.lagg("huvud", 12 * aj - 4 * mun)
            p.lagg("benB_o", 20 * (1 - mun) * a)
            p.lagg("benB_u", 26 * (1 - mun) * a)
            marken(p)
            x, y = axel(p, "B")
            mal = pa_huvudet(p, 0.80, 0.52)
            _hand_dit(p, [(x + (0.62 + 0.16 * sk) * L, y + (0.34 + 0.18 * sk) * L, 1 - mun), (*mal, mun)], a)
        else:
            u = ut_f(p)
            p.lagg("huvud", 5 * aj * u, 0, (2.5 if p.vy == "fram" else -1) * aj)
            mal = pa_huvudet(p, 0, 0.55)
            _hand_dit(p, [(x - u * (0.5 + 0.2 * sk) * L, y + (0.3 + 0.22 * sk) * L, 1 - mun), (*mal, mun)], a, -u)
    return r


def pa_andan(rita, n0, n):
    """Rekylen sätter hen på baken. Sitter och ser förvånad ut, och kommer upp igen."""
    def r(p: Pose, t: float):
        f = t * (n - 1)
        rita(p, min(1.0, f / (n0 - 1)) if f <= 9 else 9 / (n0 - 1) + (1 - 9 / (n0 - 1)) * nyckla(f, (9, 0.0), (17, 0.0), (n - 1, 1.0)))
        a = nyckla(f, (0, 0.0), (8.2, 0.0), (10.4, 1.0), (16.4, 1.0), (n - 1, 0.0))
        m = p.sk.matt
        if a <= 0:
            return
        studs = nyckla(f, (0, 0.0), (10.4, 0.0), (11.3, 1.0), (12.2, 0.0))
        if p.vy == "sida":
            for ben, v in (("benF_o", -82), ("benF_u", 16), ("benB_o", -94), ("benB_u", 34)):
                p.v[ben][0] += (v - p.v[ben][0]) * a
            p.lagg("kropp", -9 * a)
        else:
            for s in "FB":
                p.skala(f"ben{s}_o", 1, 1 - 0.70 * a)
                p.skala(f"ben{s}_u", 1, 1 - 0.45 * a)
                p.vrid(f"ben{s}_o", (-1 if s == "F" else 1) * ut_f(p) * 24 * a)
        # Baken i backen
        p.v["rot"][2] += (-(m.hoft_y + 7 * stor(p)) - p.v["rot"][2]) * a - 5 * stor(p) * studs
        p.v["rot"][1] += vinklar.bild(p.vy, -7 * stor(p) * a, 0, 0)[0]
        p.lagg("hatt", 14 * a, 0, 3 * a - 4 * studs)
    return r


def blaser(rita, n0, n):
    """Gubben: smällen, och sedan blåser han röken ur pipan som på bio."""
    from people.gester import pa_huvudet

    def r(p: Pose, t: float):
        f = t * (n - 1)
        rita(p, min(0.8, f / (n0 - 1)) if f < 12 else 0.8 + 0.2 * nyckla(f, (12, 0.0), (n - 5, 0.0), (n - 1, 1.0)))
        a = nyckla(f, (0, 0.0), (10.6, 0.0), (13.4, 1.0), (n - 5, 1.0), (n - 1, 0.0))
        bla = nyckla(f, (0, 0.0), (13.6, 0.0), (14.6, 1.0), (16.6, 1.0), (17.6, 0.0))
        if a <= 0:
            return
        L = armlangd(p.sk.matt)
        # Pipan upp framför munnen: mynningen är 58 från greppet
        if p.vy == "sida":
            p.lagg("huvud", 4 * a + 6 * bla)
            mx, my = pa_huvudet(p, 1.35, 0.5)
            x0, y0 = p.punkt("verktyg")
            v0 = p.global_vridning("verktyg")
            vi = v0 + (6 - v0) * a
            na(p, "F", x0 + (mx + 2 - x0) * a, y0 + (min(my + 60 * stor(p), axel(p, "F")[1] + 0.95 * L) - y0) * a)
            rikta(p, vi)
            _hand_dit(p, [(*langs(p, 0.3 * L), 1)], a)
        else:
            u = ut_f(p)
            x0, y0 = p.punkt("verktyg")
            sy = p.v["verktyg"][4]
            na(p, "F", x0 + (u * 0.02 * L - x0) * a, y0 + (axel(p, "F")[1] + 0.86 * L - y0) * a, boj=u)
            rikta(p, 3 * u * a + 10 * u * (1 - a))
            p.skala("verktyg", 1, djup(sy + (0.92 - sy) * a))
            p.lagg("huvud", 0, 0, (2 if p.vy == "fram" else -1) * bla)
            _hand_dit(p, [(*langs(p, 0.3 * L), 1)], a, u)
    return r


def hatt_i_ogonen(rita, n0, n):
    """Gubben: rekylen skickar ner hatten över ögonen. Skjuter upp den med tummen."""
    from people.gester import pa_huvudet

    def r(p: Pose, t: float):
        f = t * (n - 1)
        rita(p, min(1.0, f / (n0 - 1)))
        blind = nyckla(f, (0, 0.0), (8.2, 0.0), (9.4, 1.0), (15.2, 1.0), (16.6, 0.0))
        a = nyckla(f, (0, 0.0), (12, 0.0), (14.4, 1.0), (16.8, 1.0), (n - 1, 0.0))
        let = math.sin(TAU * (f - 9) / 4.4) * blind * (1 - a)
        p.lagg("huvud", 9 * let + 3 * blind)
        p.lagg("hatt", -6 * a * (1 - blind), 0, 0.46 * p.sk.matt.r * blind)
        if a > 0:
            u = 1 if p.vy == "sida" else -ut_f(p)
            _hand_dit(p, [(*pa_huvudet(p, 0.86 if p.vy == "sida" else u * 0.4, -0.30 - 0.3 * (1 - blind)), 1)], a, u)
    return r


# ---------------------------------------------------------------------------
# När det är vunnet. De börjar och slutar uppställda (vila_vapen), utan bråttom.

def _fran_vila(n, in_=4, ut=5):
    """Hur långt från uppställningen hen är, i bildruta f."""
    return lambda f: nyckla(f, (0, 0.0), (in_, 1.0), (n - 1 - ut, 1.0), (n - 1, 0.0))


def _vila(p: Pose, a: float):
    """Uppställd med verktyget i handen, och var handen är då. a är hur långt därifrån hen är på väg."""
    from people.stridsrorelser import vila_vapen
    vila_vapen(p, 0)
    x, y = p.punkt("verktyg")
    v, (sx, sy) = p.global_vridning("verktyg"), p.v["verktyg"][3:5]
    p.vrid("armB_u", p.v["armB_u"][0])
    return x, y, v, sx, sy, *p.punkt("andra")


def seger_lyft(lock: bool):
    n = 26

    def rita(p: Pose, t: float):
        """Vapnet i vädret, två gånger."""
        f = t * (n - 1)
        a = _fran_vila(n)(f)
        x0, y0, v0, sx, sy, bx, by = _vila(p, a)
        pump = nyckla(f, (0, 0.0), (4, 0.0), (6, 1.0), (9, 0.35), (12, 1.0), (15, 0.35), (17, 1.0), (20, 1.0), (25, 0.0))
        L, u = armlangd(p.sk.matt), 1 if p.vy == "sida" else ut_f(p)
        sta(p, 5 + 8 * a, 6 * a * (1 - pump))
        if p.vy == "sida":
            p.vrid("kropp", 1 - 7 * a)
            p.vrid("huvud", -9 * a)
        x, y = axel(p, "F")
        tx, ty = x + 0.12 * L * u, y - (0.35 + 0.5 * pump) * L
        na(p, "F", x0 + (tx - x0) * a, y0 + (ty - y0) * a, -u if a > 0.5 and p.vy != "sida" else (1 if p.vy == "sida" else -u))
        rikta(p, v0 + ((38 if p.vy == "sida" else 24 * u) - v0) * a)
        p.skala("verktyg", sx + (1 - sx) * a, sy + (0.9 - sy) * a)
        x, y = axel(p, "B")
        ub = 1 if p.vy == "sida" else -u
        na(p, "B", bx + (x + 0.25 * L * ub - bx) * a, by + (y - (0.30 + 0.5 * pump) * L - by) * a, 1 if p.vy == "sida" else u)
        if lock:
            p.vrid("andra", -p.global_vridning("armB_u"))
        p.vrid("hatt", -4 * pump * a)
        marken(p, 4 * stor(p) * max(0, pump - 0.8) * 5 * a * (0 if f > 16 else 1))
    return rita, n


def seger_snurr(p: Pose, t: float, n: int = 30):
    """Tamburmajoren: räfsan två varv runt handen, och ner i backen med en duns."""
    f = t * (n - 1)
    a = _fran_vila(n, 4, 4)(f)
    x0, y0, v0, sx, sy, bx, by = _vila(p, a)
    L, u = armlangd(p.sk.matt), 1 if p.vy == "sida" else ut_f(p)
    varv = nyckla(f, (0, 0.0), (4, 0.06), (13, 1.0), (22, 1.94), (25.5, 2.0), (29, 2.0))
    sta(p, 5 + 6 * a, 4 * a)
    if p.vy == "sida":
        p.vrid("kropp", 1 - 4 * a)
        p.vrid("huvud", -7 * a)
    x, y = axel(p, "F")
    tx, ty = x + (0.86 if p.vy == "sida" else 0.62) * L * u, y - 0.12 * L
    na(p, "F", x0 + (tx - x0) * a, y0 + (ty - y0) * a, 1 if p.vy == "sida" else -u)
    rikta(p, v0 + 360 * varv * u)
    p.skala("verktyg", sx + (1 - sx) * a, sy + (1 - sy) * a)
    x, y = axel(p, "B")
    if p.vy == "sida":
        na(p, "B", bx + (x - 0.24 * L - bx) * a, by + (y + 0.50 * L - by) * a)
    else:
        na(p, "B", bx + (x - u * 0.30 * L - bx) * a, by + (y + 0.46 * L - by) * a, boj=u)
    p.vrid("hatt", -3 * a)


TAPPAR_N = 40


def seger_tappar(p: Pose, t: float):
    """Kastar upp räfsan så att den snurrar, ställer sig att ta den, och får den på tårna."""
    f = t * (TAPPAR_N - 1)
    a = nyckla(f, (0, 0.0), (4, 1.0), (32, 1.0), (39, 0.0))
    x0, y0, v0, sx, sy, bx, by = _vila(p, a)
    L, u = armlangd(p.sk.matt), 1 if p.vy == "sida" else ut_f(p)
    kast = nyckla(f, (0, 0.0), (5, 0.0), (7, 1.0), (15, 1.0), (17, 0.0))        # armen upp, och väntar
    aj = nyckla(f, (0, 0.0), (17.6, 0.0), (18.6, 1.0), (30, 1.0), (33, 0.0))
    hopp = abs(math.sin(TAU * (f - 18.6) / 7)) * aj
    ta = nyckla(f, (0, 0.0), (32, 0.0), (35, 1.0), (39, 1.0))
    sta(p, 7, 5 * a)
    m = p.sk.matt
    if p.vy == "sida":
        p.vrid("kropp", 1 - 7 * kast + 30 * aj + 34 * math.sin(math.pi * ta))
        p.vrid("huvud", -16 * kast + 6 * aj)
        p.lagg("benF_o", -74 * aj)
        p.lagg("benF_u", 96 * aj)
        marken(p, 9 * hopp * stor(p))
        fx, fy = p.punkt("benF_u", 2, m.ben[1] * 0.92)
        x, y = axel(p, "F")
        upp = (x + 0.45 * L, y - 0.55 * L)
        for s, i in (("F", (x0, y0)), ("B", (bx, by))):
            hx, hy = i[0] + (upp[0] - i[0]) * kast, i[1] + (upp[1] - i[1]) * kast
            na(p, s, hx + (fx - hx) * aj, hy + (fy - hy) * aj)
    else:
        p.lagg("huvud", 0, 0, (-3 if p.vy == "fram" else 3) * kast + (4 if p.vy == "fram" else 1) * aj)
        p.skala("benF_o", 1, 1 - 0.5 * aj)
        marken(p, 9 * hopp * stor(p))
        p.lagg("rot", 5 * u * aj * math.sin(TAU * f / 7))
        fx, fy = p.punkt("benF_u", 0, m.ben[1] * 0.7)
        for s, i, d in (("F", (x0, y0), u), ("B", (bx, by), -u)):
            x, y = axel(p, s)
            hx, hy = i[0] + (x + 0.2 * L * d - i[0]) * kast, i[1] + (y - 0.6 * L - i[1]) * kast
            na(p, s, hx + (fx - hx) * aj, hy + (min(fy, y + L) - hy) * aj, boj=d if kast > 0.5 else -d)
    rikta(p, v0)
    p.skala("verktyg", sx, sy)
    p.vrid("hatt", -5 * kast + 8 * aj)


def _tappar_efter(p: Pose, t: float):
    f = t * (TAPPAR_N - 1)
    k = stor(p)
    L = armlangd(p.sk.matt)
    if not 6 < f < 36.5:
        return
    # Upp, runt ett och ett halvt varv, och ner med skaftänden på foten. Sedan ligger den tills någon tar upp den.
    ligger = nyckla(f, (0, 0.0), (18, 0.0), (21, 1.0), (33, 1.0), (36.5, 0.0))
    if f < 18:
        u = (f - 6) / 12
        fram, h = 0.55 * L * (1 - u) + 0.45 * L * u, (100 if m_liten(p) else 150) + 4 * u * (1 - u) * 96 * k - u * (46 if m_liten(p) else 76)
        x, y = i_bild(p, fram, 0.25 * L, -h, 0.2)
        varv = 540 * u + 3
        dx, dy = vinklar.bild(p.vy, math.sin(math.radians(varv)), 0, -math.cos(math.radians(varv)), 0.3)
        _satt(p, "verktyg", x, y, math.degrees(math.atan2(dx, -dy)), 1, max(0.25, min(1, math.hypot(dx, dy))))
        return
    v = 2 + 84 * ligger
    skaft(p, (0.45 * L, 0.35 * L, 0), v, 0, 1)


def seger_mossa(p: Pose, t: float, n: int = 34):
    """Mössan i vädret, tre svep, och på igen."""
    f = t * (n - 1)
    a = nyckla(f, (0, 0.0), (6, 1.0), (28, 1.0), (33, 0.0))
    upp = nyckla(f, (0, 0.0), (6, 0.0), (9, 1.0), (22, 1.0), (26, 0.0))
    v = math.sin(TAU * (f - 9) / 5.2) * upp
    x, y = axel(p, "B")
    bx, by = p.punkt("andra")
    L, u = armlangd(p.sk.matt), 1 if p.vy == "sida" else -ut_f(p)
    if p.vy == "sida":
        p.lagg("kropp", -4 * a)
        p.lagg("huvud", -7 * upp)
        x, y = axel(p, "B")
    else:
        p.lagg("huvud", -u * 5 * upp)
    hx, hy = _hjassa(p, 0.72 if p.vy == "sida" else u * 0.8, -0.58)
    tx, ty = hx + (x + (0.30 * u + 0.30 * v) * L - hx) * upp, hy + (y - (0.90 - 0.10 * abs(v)) * L - hy) * upp
    na(p, "B", bx + (tx - bx) * a, by + (ty - by) * a, u if p.vy == "sida" else u if upp < 0.4 else -u)
    p.lagg("rot", 0, 0, -3 * stor(p) * abs(v))


def _seger_mossa_efter(p: Pose, t: float, n: int = 34):
    f = t * (n - 1)
    if not 6 <= f <= 26:
        return
    v = math.sin(TAU * (f - 9) / 5.2)
    u = 1 if p.vy in ("sida", *vinklar.SNETT) else -ut_f(p)
    hatten(p, f, (6, "huvud", 0), (9, "B", 6 * u + 14 * v), (22, "B", 6 * u + 14 * v), (26, "huvud", 0))


def over_gang(rita, vila):
    """Rörelsen läggs på den ställning skytten har när hen vilar."""
    def r(p: Pose, t: float):
        vila(p, 0)
        rita(p, t)
    return r


def seger_trumma(p: Pose, t: float, n: int = 28):
    """Slår takten på locket med tjugan: dunk, dunk, dunk-dunk."""
    f = t * (n - 1)
    a = _fran_vila(n)(f)
    x0, y0, v0, sx, sy, bx, by = _vila(p, a)
    slag_ = max(max(0.0, 1 - abs(f - s) / 1.3) for s in TRUM)
    L, u = armlangd(p.sk.matt), 1 if p.vy == "sida" else ut_f(p)
    sta(p, 5 + 7 * a, 5 * a + 6 * slag_)
    if p.vy == "sida":
        p.vrid("kropp", 1 - 3 * a + 3 * slag_)
        p.vrid("huvud", -5 * a + 8 * slag_)
    else:
        p.lagg("huvud", 0, 0, 1.5 * slag_)
    x, y = axel(p, "B")
    na(p, "B", bx + (x + (0.60 if p.vy == "sida" else u * 0.12) * L - bx) * a, by + (y + (0.24 + 0.05 * slag_) * L - by) * a, 1 if p.vy == "sida" else u)
    p.vrid("andra", -p.global_vridning("armB_u"))
    x, y = axel(p, "F")
    na(p, "F", x0 + (x + (0.16 if p.vy == "sida" else 0.30 * u) * L - x0) * a, y0 + (y + (0.16 + 0.06 * slag_) * L - y0) * a, 1 if p.vy == "sida" else -u)
    mal = (4 + 48 * slag_) if p.vy == "sida" else -u * (-14 + 56 * slag_)
    rikta(p, v0 + (mal - v0) * a)
    p.skala("verktyg", sx + (1 - sx) * a, sy + (0.94 - sy) * a)
    p.lagg("hatt", 0, 0, -3 * slag_ * stor(p))


TRUM = (6, 11, 16, 18.6)


def konster(m) -> dict[str, Rorelse]:
    ut = {}

    def ny(namn, rita, n, tar, hor, **kw):
        ut[namn] = Rorelse(rita, n, om=False, humor=kw.pop("humor", "arg"), slag=tar, slagen=hor, **kw)

    ny("rafsslag_bak", BAKHAND, 13, 6, RAFSA)
    ny("rafsslag_skaft", SKAFTET, 13, 6, RAFSA)
    ny("rafsslag_stot", _biljard(), 17, 10, RAFSA)
    ny("rafsslag_snurr", snurr, 21, 14, RAFSA, efter=_snurr_efter)
    ny("rafsslag_finta", FINTA, 17, 10, RAFSA)
    ny("rafsslag_piruett", PIRUETT, 18, 11, RAFSA, varv=PIRUETT_VARV)
    ny("rafsslag_spott", spott, 22, 15, RAFSA, efter=_spott_efter, tecken=((5, "spott"),), sist=("huvud", "hatt", "armF_o", "armF_u"))
    ny("rafsslag_volt", volt, VOLT_N, VOLT_TAR, RAFSA, efter=_volt_efter, tecken=((10, "landar"),))
    ny("rafsslag_majstang", majstang, STANG_N, STANG_TAR, RAFSA, efter=_majstang_efter, varv=STANG_VARV, sist=("huvud", "hatt"), stang=STANG_R * (1 if m.namn == "pyssling" else 1.28))
    ny("rafsslag_yr", YR, EFTER, 6, RAFSA, varv=YR_VARV)
    ny("rafsslag_mossa", mossan, EFTER, 6, RAFSA, efter=_mossan_efter, sist=("hatt",), tecken=((9, "mossan_ner"), (16, "mossan_damm"), (17, "mossan_damm")))
    if m.typ in ("pojke", "manniska"):
        ny("rafsslag_klamma", klamma, EFTER, 6, RAFSA)
    ny("rafsslag_trampa", trampa, EFTER, 6, RAFSA, efter=_trampa_efter, tecken=((11, "nasan"), (12, "oj"), (15, "faller")))

    ny("stota_locket", KNUFFEN, 13, 5, TJUGA)
    ny("stota_trumma", _trumma(), 18, 11, TJUGA, tecken=((3, "lock"), (6, "lock")))
    ny("stota_finta", STOTFINTA, 17, 10, TJUGA)
    ny("stota_kura", KURA, 18, 11, TJUGA)
    ny("stota_fast", fast, FAST_N, 5, TJUGA, efter=_fast_efter, tecken=((round(LOSS), "lossnar"),))
    ny("stota_hjalm", hjalmen, HJALM_N, 5, TJUGA)

    for namn, lock, hor in (("", False, RAFSA), ("_lock", True, TJUGA)):
        for sort, gor in (("nastan", nastan), ("duckar", duckar)):
            rita, n = gor(lock)
            ny(f"parera_{sort}{namn}", rita, n, -1, hor)
    ny("parera_darrar_lock", darrar, 13, -1, TJUGA)
    ny("parera_snurrar_lock", snurrar_locket, 14, -1, TJUGA)

    slang, klyk, boss = ("skjut_slang",), ("skjut_klyka",), ("skjut_bossa",)
    SPAND = dict(verktyg="slangbella_spand", verktyg_till=8)
    KLYKAN = dict(verktyg="armborst_spand", verktyg_till=8)
    ARMEN = ("armB_o", "armB_u")        # handen framför ansiktet
    for vapen, hor, rita, kw, stanna in (("slang", slang, sikta, SPAND, 1.0), ("klyka", klyk, klyka, KLYKAN, 0.88)):
        ny(f"skjut_{vapen}_kna", pa_kna(rita, 14, 8), 14, 8, hor, **kw)
        ny(f"skjut_{vapen}_titt", tittar(rita, 14, 22, stanna), 22, 8, hor, sist=ARMEN, **kw)
    ny("skjut_slang_aj", smiskad(sikta, 14, 22), 22, 8, slang, sist=ARMEN, tecken=((9, "oj"),), **SPAND)
    ny("skjut_klyka_andan", pa_andan(klyka, 14, 22), 22, 8, klyk, tecken=((10, "sitter"),), **KLYKAN)
    ny("skjut_bossa_blas", blaser(bosskott, 16, 22), 22, 8, boss, tecken=((15, "blas"),))
    ny("skjut_bossa_hatt", hatt_i_ogonen(bosskott, 16, 21), 21, 8, boss)

    for namn, lock, hor in (("", False, RAFSA), ("_lock", True, TJUGA)):
        rita, n = seger_lyft(lock)
        ny(f"seger_lyft{namn}", rita, n, -1, hor, humor="", tecken=((6, "hurra"),))
    ny("seger_snurr", seger_snurr, 30, -1, RAFSA, humor="", tecken=((13, "hurra"), (25, "duns")))
    ny("seger_tappar", seger_tappar, TAPPAR_N, -1, RAFSA, efter=_tappar_efter, humor="ledsen", tecken=((18, "tan"), (19, "oj"), (21, "faller")))
    ny("seger_trumma_lock", seger_trumma, 28, -1, TJUGA, humor="", tecken=tuple((round(s), "lock") for s in TRUM))
    # Mössan i vädret går också för den som stod bredvid och såg på
    for hall, hor in (("vapen", RAFSA), ("hand", slang), ("gevar", klyk), ("fri", ()), ("axel", ())):
        ny(f"seger_mossa_{hall}", over_gang(seger_mossa, _vilan(hall)), 34, -1, hor, humor="", efter=_seger_mossa_efter, sist=("hatt",),
           tecken=((8, "hurra"), (9, "mossan_svep"), (14, "mossan_svep"), (19, "mossan_svep"), (26, "mossan_pa")))
    return ut


def _vilan(hall):
    from people.rorelser import vila
    from people.stridsrorelser import vila_vapen
    return vila_vapen if hall == "vapen" else vila(hall)


def ark(rigg) -> list[tuple[str, str]]:
    """Vem som visar vad på arket: varannan från Torpet och varannan från Storgården."""
    visar = {"rafsslag": ("s_rafsbrigaden", "t_rafsbrigaden"), "stota": ("t_hogaffelgardet", "s_hogaffelgardet"), "skjut_slang": ("s_slangbellepojkarna",) * 2,
             "skjut_klyka": ("t_slangbellepojkarna", "t_slangbellepojkarna_2"), "skjut_bossa": ("t_gubben", "s_gubben")}
    ut = []
    for namn, r in konster(rigg.skelett["manniska"].matt).items():
        ut.append(("s_cyklist" if namn == "rafsslag_klamma" else visar.get("".join(r.slagen[:1]), ("s_barare", "t_barare_2") if namn.endswith("fri") else ("t_hantlangare", "s_hantlangare"))[len(ut) % 2], namn))
    return ut
