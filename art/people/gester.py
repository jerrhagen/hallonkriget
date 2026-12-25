"""
Småsakerna folk gör när de står och väntar: kliar sig, drar upp byxorna, tittar upp mot himlen, pratar.

En gest rör bara några ben (Rorelse.ben) och läggs ovanpå viloläget, så att samma gest passar den som står med
händerna fria och den som har en yxa på axeln. Handen heter F eller B: `kli_f` är för den som har båda händerna
fria, `kli_b` för den som håller något i den ena. Gester utan bokstav behöver inga händer, utom de som tar båda.
Vyn väljer (game/View/Fidgets.cs).

Varje gest börjar och slutar med hängande arm och rak rygg.

I spelet är en dräng femtio bildpunkter hög och handen fyra. På det avståndet syns inte vad handen gör, bara vart den
är på väg och hur fort, och en hand som far ut mot den som står bredvid är ett slag, vad den än var ritad som (F29).
Därför gäller för alla gester, och `vantark.py` mäter det:

- Handen går upp längs kroppen och ner samma väg, i lugn takt (UPP bildrutor). Ett slag går tre gånger så fort.
- Den stannar i ett läge som går att känna igen på stillbild. Där är det huvudet som rör sig, inte handen.
- Ingen hand når längre ut än halvvägs till den som står bredvid, och ingen går fram och tillbaka mer än två gånger.
- Den som har något i handen håller det stilla.

Sist i filen står det folk gör när något händer (game/View/Notices.cs): regnet kommer, huset är färdigt, någon slåss i närheten,
hen går hem slagen. De som bara rör huvudet, och regn_hatt, går också att lägga ovanpå gången.
"""
from __future__ import annotations

import math

from people.docka import Pose, Rorelse
from people.rorelser import TAU, armlangd, axel, m_liten, na, nyckla, rikta, sta

KROPP = ("kropp", "huvud", "hatt")
BEN = ("rot", "benF_o", "benF_u", "benB_o", "benB_u", "kjol")

UPP = 9         # bildrutor från höften till huvudet: tre fjärdedels sekund


def arm(sidor: str) -> tuple:
    return tuple(f"arm{s}_{d}" for s in sidor for d in "ou")


def _ut(p: Pose, s: str) -> int:
    """Åt vilket håll i bilden handen s sitter, framifrån och bakifrån."""
    f = -1 if p.vy == "fram" else 1
    return f if s == "F" else -f


def pa_huvudet(p: Pose, x: float, y: float):
    """En punkt på huvudet, i radier från dess mitt. I sidovy är x framåt."""
    m = p.sk.matt
    side = p.vy == "sida"
    return p.punkt("huvud", (m.huvud[0] - m.hals[0] if side else 0) + x * m.r, m.huvud[1] - m.hals[1] + y * m.r)


def hand(p: Pose, s: str, mal, a: float, bage: float = 0.06, boj: float | None = None) -> None:
    """Handen på väg från höften (a 0) till målet (a 1), tätt längs kroppen. bage är hur långt ut den tar vägen."""
    L = armlangd(p.sk.matt)
    x, y = axel(p, s)
    side = p.vy == "sida"
    u = 1 if side else _ut(p, s)
    x0, y0 = x + u * 0.14 * L, y + 0.94 * L
    if not side and mal[1] < y and boj is None:
        _over_axeln(p, s, (x0, y0), mal, a)
        return
    b = math.sin(math.pi * a) * bage * L * u
    if boj is None:
        boj = 1 if side else -u
    na(p, s, x0 + (mal[0] - x0) * a + b, y0 + (mal[1] - y0) * a, boj)


def _over_axeln(p: Pose, s: str, fran, mal, a: float) -> None:
    """
    Framifrån och bakifrån, upp till huvudet: armbågen går ut åt sidan och handen viks in över bröstet på vägen upp. Då syns
    ansiktet bredvid armen, och handen är aldrig utanför armbågen.
    """
    u = _ut(p, s)
    lage = []
    for (x, y), boj in ((fran, -u), (mal, u)):
        na(p, s, x, y, boj)
        lage.append((p.v[f"arm{s}_o"][0], p.v[f"arm{s}_u"][0]))
    (o0, u0), (o1, u1) = lage
    o1 = -u * (-u * o1 % 360)       # utåt och upp
    u1 = u * (u * u1 % 360)         # inåt, förbi axeln
    p.vrid(f"arm{s}_o", o0 + (o1 - o0) * a)
    p.vrid(f"arm{s}_u", u0 + (u1 - u0) * a)


def _strack(t, n, upp=UPP, ner=UPP):
    """0 till 1 på upp bildrutor, stilla, och tillbaka på ner. n är gestens längd."""
    return nyckla(t, (0, 0.0), (upp / (n - 1), 1.0), (1 - ner / (n - 1), 1.0), (1.0, 0.0))


def _luta(p: Pose, kropp: float, huvud: float, hatt: float = 0.0, ner: float = 0.0) -> None:
    """Framåt i sidovy. Framifrån sjunker huvudet i stället (ner i pixlar)."""
    if p.vy == "sida":
        p.vrid("kropp", 1.5 + kropp)
        p.vrid("huvud", huvud)
    else:
        p.lagg("huvud", 0, 0, ner if ner else (kropp + huvud) * 0.09 * (1 if p.vy == "fram" else -0.5))
    p.vrid("hatt", hatt)


# --- med en hand ---------------------------------------------------------------

def kli(s, n):
    """Kliar sig i nacken och tittar i backen."""
    def rita(p: Pose, t: float):
        a = _strack(t, n)
        k = math.sin(TAU * t * 3) * (a > 0.97)
        _luta(p, 4 * a, 15 * a + 1.5 * k, 5 * a)
        u = 1 if p.vy == "sida" else _ut(p, s)
        if p.vy != "sida":
            p.vrid("huvud", -u * 9 * a)
        hand(p, s, pa_huvudet(p, -0.82 if p.vy == "sida" else u * 0.78, 0.36 + 0.09 * k), a, bage=0.0 if p.vy == "sida" else 0.25)
    return rita


def panna(s, n):
    """Torkar svetten ur pannan med armen: ett långt drag, och sedan ner."""
    def rita(p: Pose, t: float):
        a = _strack(t, n, 11, 11)
        drag = nyckla(t, (0, 0.0), (0.32, 0.0), (0.66, 1.0), (1.0, 1.0))
        _luta(p, -3 * a, -7 * a, -8 * a)
        u = 1 if p.vy == "sida" else _ut(p, s)
        mal = pa_huvudet(p, (0.9 - 0.8 * drag) if p.vy == "sida" else u * (-0.5 + 1.1 * drag), -0.40)
        hand(p, s, mal, a)
    return rita


def mossa(s, n):
    """Lyfter på mössan, låter det svalka och sätter den till rätta."""
    def rita(p: Pose, t: float):
        a = _strack(t, n)
        lyft = nyckla(t, (0, 0.0), (0.30, 0.0), (0.42, 1.0), (0.56, 1.0), (0.70, 0.0), (1.0, 0.0))
        _luta(p, 1 * a, 5 * a - 7 * lyft)
        r = p.sk.matt.r
        u = 1 if p.vy == "sida" else _ut(p, s)
        p.vrid("hatt", (-13 if p.vy == "sida" else u * 7) * lyft)
        p.lagg("hatt", 0, 0, -0.34 * r * lyft)
        hand(p, s, pa_huvudet(p, 0.80 if p.vy == "sida" else u * 0.84, -0.50 - 0.42 * lyft), a, bage=0.06 if p.vy == "sida" else 0.2)
    return rita


def gaspa(s, n):
    """Huvudet bakåt, handen för munnen."""
    def rita(p: Pose, t: float):
        a = _strack(t, n)
        gap = nyckla(t, (0, 0.0), (0.18, 0.0), (0.42, 1.0), (0.64, 1.0), (0.82, 0.0), (1.0, 0.0))
        _luta(p, -7 * gap, -17 * gap, -6 * gap)
        p.skala("huvud", 1 - 0.03 * gap, 1 + 0.06 * gap)
        p.lagg("kropp", 0, 0, -1.8 * gap)
        hand(p, s, pa_huvudet(p, 0.98 if p.vy == "sida" else 0, 0.5), a)
    return rita


def skugga(s, n):
    """Handen över ögonen: någon kommer längs stigen, eller drar det ihop sig till regn?"""
    def rita(p: Pose, t: float):
        a = _strack(t, n)
        sok = nyckla(t, (0, 0.0), (0.25, 0.0), (0.45, 1.0), (0.6, 1.0), (0.78, -0.6), (1.0, 0.0))
        _luta(p, 8 * a, -5 * a + 5 * sok)
        u = 1 if p.vy == "sida" else _ut(p, s)
        if p.vy != "sida":
            p.lagg("huvud", 4 * sok, 2 * sok, 0)
        hand(p, s, pa_huvudet(p, 0.92 if p.vy == "sida" else u * 0.35, -0.42), a, bage=0.06 if p.vy == "sida" else 0.2)
    return rita


def vinka(s, n):
    """Hälsar på den som går förbi: armen rakt upp över mössan, och ett par långa svep."""
    def rita(p: Pose, t: float):
        a = _strack(t, n, 13, 13)
        v = math.sin(TAU * 1.5 * (t - 0.30) / 0.40) * (0.30 < t < 0.70)
        _luta(p, -3 * a, -7 * a)
        L = armlangd(p.sk.matt)
        x, y = axel(p, s)
        u = 1 if p.vy == "sida" else _ut(p, s)
        if p.vy != "sida":
            p.vrid("huvud", -u * 5 * a)
        hand(p, s, (x + u * ((0.42 if m_liten(p) else 0.30) + 0.15 * v if p.vy == "sida" else 0.34 + 0.15 * v) * L, y - (0.88 - 0.04 * abs(v)) * L), a, bage=0.16 if p.vy == "sida" else 0.5)
    return rita


def mage(s, n):
    """Hungrig: håller sig för magen och tittar ner på den."""
    def rita(p: Pose, t: float):
        m = p.sk.matt
        a = _strack(t, n, 7, 7)
        r = TAU * t * 2
        _luta(p, 11 * a, 13 * a, 2 * a, ner=2.4 * a)
        h = m.fall - m.topp
        x = m.fram + m.mage * 0.8 - 1 + 1.2 * math.cos(r) if p.vy == "sida" else 2.5 * math.cos(r)
        hand(p, s, p.punkt("kropp", x, m.topp + h * 0.62 - m.hoft_y + 2.2 * math.sin(r)), a, bage=0.1)
    return rita


def _samtal(p: Pose, t: float, a: float) -> None:
    """Den som berättar: hakan upp, en nick, huvudet på sned, en nick till. Det är det som syns på håll."""
    h = nyckla(t, (0, 0.0), (0.18, -9.0), (0.32, 8.0), (0.44, -8.0), (0.60, -11.0), (0.74, 9.0), (0.86, -3.0), (1.0, 0.0))
    gung = nyckla(t, (0, 0.0), (0.22, 1.0), (0.46, 0.2), (0.66, 1.0), (1.0, 0.0))
    if p.vy == "sida":
        p.vrid("kropp", 1.5 + 5 * gung * a)
        p.vrid("huvud", h)
    else:
        p.vrid("huvud", 0.7 * h)
        p.lagg("huvud", 0, 0, 0.12 * h * (1 if p.vy == "fram" else -0.5))
    p.vrid("hatt", 0.35 * h)


def prata(s, n):
    """Berättar något. Handen ligger öppen framför magen, med armbågen intill kroppen, och öppnas en gång mitt i."""
    def rita(p: Pose, t: float):
        a = _strack(t, n, 8, 8)
        _samtal(p, t, 1)
        oppen = nyckla(t, (0, 0.0), (0.34, 0.0), (0.5, 1.0), (0.66, 1.0), (0.8, 0.0), (1.0, 0.0))
        L = armlangd(p.sk.matt)
        x, y = axel(p, s)
        u = 1 if p.vy == "sida" else _ut(p, s)
        hand(p, s, (x + u * (0.40 + 0.08 * oppen) * L, y + (0.52 - 0.06 * oppen) * L), a)
    return rita


def hoft(s, n):
    """Handen i sidan och en suck."""
    def rita(p: Pose, t: float):
        m = p.sk.matt
        a = _strack(t, n, 7, 7)
        suck = nyckla(t, (0, 0.0), (0.4, 0.0), (0.52, 1.0), (0.7, 0.0), (1.0, 0.0))
        _luta(p, -2 * a + 3 * suck, 2 * a + 5 * suck)
        p.lagg("kropp", 0, 0, -1.2 * suck)
        u = 1 if p.vy == "sida" else _ut(p, s)
        x = -m.bak * 0.15 if p.vy == "sida" else u * (m.hoftbredd * 0.86)
        # Armbågen pekar bakåt, eller rakt ut
        hand(p, s, p.punkt("kropp", x, -m.hoft_y + m.topp + (m.fall - m.topp) * 0.66), a, bage=0.1)
    return rita


# --- med båda händerna ----------------------------------------------------------

def byxor(p: Pose, t: float, n: int):
    """Drar upp byxorna: ett rejält tag, och så en gång till för säkerhets skull."""
    m = p.sk.matt
    a = _strack(t, n, 6, 6)
    drag = nyckla(t, (0, 0.0), (0.22, 0.0), (0.38, 1.0), (0.50, 0.15), (0.66, 0.9), (0.80, 0.0), (1.0, 0.0))
    sta(p, 7, 10 * a * (1 - drag))
    if p.vy == "sida":
        p.vrid("kropp", 1.5 + 5 * a - 8 * drag)
        p.vrid("huvud", 9 * a - 6 * drag)
    else:
        p.lagg("huvud", 0, 0, 1.6 * a - 2 * drag)
    p.vrid("hatt", -4 * drag)
    y = m.topp + (m.fall - m.topp) * (0.78 - 0.17 * drag) - m.hoft_y
    for s in "FB":
        if p.vy == "sida":
            mal = p.punkt("kropp", m.fram * (0.55 if s == "F" else 0.85), y)
        else:
            mal = p.punkt("kropp", _ut(p, s) * m.hoftbredd * 0.72, y)
        hand(p, s, mal, a, bage=0.1)


def rygg(p: Pose, t: float, n: int):
    """Händerna i korsryggen och sträcker på sig."""
    m = p.sk.matt
    a = _strack(t, n, 8, 8)
    b = nyckla(t, (0, 0.0), (0.2, 0.0), (0.42, 1.0), (0.68, 1.0), (0.84, 0.0), (1.0, 0.0))
    sta(p, 8, 5 * b)
    if p.vy == "sida":
        p.vrid("kropp", 1.5 + 5 * a - 19 * b)
        p.vrid("huvud", -11 * b)
        p.lagg("rot", 0, 2.5 * b, 0)
    else:
        p.lagg("huvud", 0, 0, -2.4 * b)
        p.lagg("kropp", 0, 0, -1.4 * b)
    y = m.topp + (m.fall - m.topp) * 0.64 - m.hoft_y
    for s in "FB":
        mal = p.punkt("kropp", -m.bak * 0.8, y) if p.vy == "sida" else p.punkt("kropp", _ut(p, s) * m.hoftbredd * 0.55, y)
        hand(p, s, mal, a, bage=0.0 if p.vy == "sida" else 0.2)


def kors(p: Pose, t: float, n: int):
    """Sur: armarna i kors, tittar ner, trummar lite med foten och skakar på huvudet."""
    m = p.sk.matt
    a = _strack(t, n, 8, 8)
    skak = nyckla(t, (0, 0.0), (0.55, 0.0), (0.61, 1.0), (0.69, -1.0), (0.77, 0.0), (1.0, 0.0))
    trum = max(0.0, math.sin(TAU * t * 6)) * (0.18 < t < 0.5)
    sta(p, 6)
    if p.vy == "sida":
        p.lagg("benF_u", -9 * trum)
        p.lagg("benF_o", -4 * trum)
        p.vrid("kropp", 1.5 - 3 * a)
        p.vrid("huvud", 9 * a)
        p.skala("huvud", 1 - 0.12 * abs(skak), 1)
    else:
        p.skala("benF_o", 1, 1 - 0.07 * trum)
        p.lagg("huvud", 3 * skak, 2 * skak, 1.8 * a)
    p.vrid("hatt", 5 * a)
    L = armlangd(m)
    for s in "FB":
        if p.vy == "sida":
            x, y = axel(p, s)
            mal = (m.fram * (0.5 if s == "B" else 0.3) + m.mage * 0.5, y + (0.30 if s == "B" else 0.42) * L)
        else:
            mal = p.punkt("kropp", -_ut(p, s) * m.axelbredd * 0.45, m.topp + (m.fall - m.topp) * (0.38 if s == "B" else 0.46) - m.hoft_y)
        hand(p, s, mal, a)


def luta(bada: bool):
    """
    Soldaten lutar sig mot räfsan eller högaffeln. Skaftet står kvar där det stod (vila_vapen): det är hen som hänger på
    det, med vikten på ena benet, och efter en stund rätar hen på sig. bada är falskt för den som har locket i andra handen.
    """
    def rita(p: Pose, t: float, n: int):
        m = p.sk.matt
        a = _strack(t, n, 12, 12)
        suck = nyckla(t, (0, 0.0), (0.42, 0.0), (0.54, 1.0), (0.68, 0.0), (1.0, 0.0))
        L = armlangd(m)
        side = p.vy == "sida"
        u = 1 if side else _ut(p, "F")
        # Var handen har hållit hela tiden (stridsrorelser.vila_vapen), innan kroppen rör sig.
        sta(p, 5)
        grepp = -(42 if m_liten(p) else 42 * 1.28)
        x = axel(p, "F")[0] + (0.76 if side else u * 0.42) * L
        if side:
            p.lagg("benF_o", -12 * a)
            p.lagg("benF_u", 20 * a)
            p.lagg("rot", 0, -3 * a, 0)
            p.vrid("kropp", 1 + 6 * a - 3 * suck)
            p.vrid("huvud", -3 * a + 6 * suck)
        else:
            p.vrid("rot", 3.5 * u * a)
            p.vrid("huvud", 3 * u * a)
            p.lagg("huvud", 0, 0, (1.5 * a + 1.5 * suck) * (1 if p.vy == "fram" else -0.6))
        p.lagg("kropp", 0, 0, 1.2 * a - 1.2 * suck)
        p.vrid("hatt", 3 * suck)
        na(p, "F", x, grepp, boj=1 if side else -u)
        rikta(p, 3 if side else 2 * u)
        if side:
            p.skala("verktyg", 0.42, 1)
        if bada:
            hand(p, "B", (x + (1 if side else -1.5 * u), grepp - 9), a)
    return rita


# --- utan händer -----------------------------------------------------------------

def grus(p: Pose, t: float, n: int):
    """Ritar i gruset med tån: fram, tillbaka, fram. Foten lämnar aldrig marken, för då är det en spark."""
    k = nyckla(t, (0, 0.0), (0.2, 1.0), (0.42, -0.6), (0.64, 1.0), (0.84, 0.0), (1.0, 0.0))
    a = _strack(t, n, 6, 6)
    sta(p, 5)
    if p.vy == "sida":
        p.vrid("benF_o", 5 - 13 * k)
        p.vrid("benF_u", 4 + 5 * max(0, -k))
        p.vrid("kropp", 1.5 + 5 * a)
        p.vrid("huvud", 16 * a)
    else:
        p.skala("benF_o", 1, 1 + 0.05 * k * (1 if p.vy == "fram" else -1))
        p.lagg("huvud", 0, 0, 2.4 * a)
    p.vrid("hatt", 3 * a)


def vikt(p: Pose, t: float, n: int):
    """Flyttar tyngden från det ena benet till det andra och tillbaka."""
    v = nyckla(t, (0, 0.0), (0.16, 1.0), (0.46, 1.0), (0.62, -1.0), (0.88, -1.0), (1.0, 0.0))
    sta(p, 5)
    if p.vy == "sida":
        b, c = ("F", "B") if v > 0 else ("B", "F")
        k = abs(v)
        p.lagg(f"ben{b}_o", -13 * k)
        p.lagg(f"ben{b}_u", 17 * k)
        p.lagg("rot", 0, -2.0 * v, 0)
        p.vrid("kropp", 1.5 + 3 * v)
        p.vrid("huvud", -3 * v)
    else:
        for s in "FB":
            p.skala(f"ben{s}_o", 1, 1 - 0.05 * max(0, v * (1 if s == "F" else -1)))
        p.vrid("rot", 2.4 * v)
        p.vrid("kropp", -1.0 * v)
        p.vrid("huvud", -3 * v)
    p.vrid("hatt", 1.5 * v)


def om_axeln(p: Pose, t: float, n: int):
    """Tittar bakom sig."""
    v = nyckla(t, (0, 0.0), (0.16, 0.0), (0.24, 1.0), (0.7, 1.0), (0.78, 0.0), (1.0, 0.0))
    if p.vy == "sida":
        p.vrid("kropp", 1.5 - 3 * v)
        # Huvudet vänder sig: genom det smala läget till den spegelvända profilen
        b = 1 - 2 * v
        p.skala("huvud", b if abs(b) > 0.35 else math.copysign(0.35, b), 1)
        p.vrid("huvud", 3 * v)
    else:
        w = nyckla(t, (0, 0.0), (0.14, 1.0), (0.42, 1.0), (0.58, -1.0), (0.84, -1.0), (1.0, 0.0))
        p.lagg("huvud", 5 * w, 3.2 * w, 0)
        p.vrid("hatt", -3 * w)


def molnen(p: Pose, t: float, n: int):
    """Tittar upp mot himlen: ryggen bakåt, näsan i vädret, och följer ett moln en bit."""
    a = _strack(t, n, 8, 8)
    folj = nyckla(t, (0, 0.0), (0.3, 0.0), (0.7, 1.0), (1.0, 0.0))
    _luta(p, -8 * a, (-23 + 7 * folj) * a, -5 * a, ner=-3.0 * a)


def samtal(p: Pose, t: float, n: int):
    """Berättar något utan händer: den som har spaden på axeln låter den vara där."""
    _samtal(p, t, 1)


def lyssna(p: Pose, t: float, n: int):
    """Hör på: lutar sig fram, med huvudet lite på sned, och nickar två gånger."""
    a = _strack(t, n, 6, 6)
    nick = nyckla(t, (0, 0.0), (0.34, 0.0), (0.44, 1.0), (0.54, 0.0), (0.66, 0.0), (0.75, 0.8), (0.84, 0.0), (1.0, 0.0))
    _luta(p, 4 * a, 13 * nick - 4 * a, 3 * nick, ner=2.4 * nick + 0.4 * a)


def rycka(p: Pose, t: float):
    """Får ett slag: huvudet bakåt, mössan lättar, knäna viker sig."""
    k = nyckla(t, (0, 0.6), (0.14, 1.0), (0.4, 0.55), (0.7, 0.2), (1.0, 0.0))
    sta(p, 8 + 9 * k, 9 * k)
    if p.vy == "sida":
        p.vrid("kropp", 1.5 - 19 * k)
        p.vrid("huvud", -21 * k)
        p.lagg("rot", 0, -4 * k, 0)
    else:
        p.vrid("rot", 7 * k)
        p.vrid("huvud", 13 * k)
        p.lagg("huvud", 0, 0, -3 * k if p.vy == "fram" else 3 * k)
    p.vrid("hatt", -17 * k)
    p.lagg("hatt", 0, 0, -6 * k)


def rycka_2(p: Pose, t: float):
    """Får ett slag i magen: viker sig framåt."""
    k = nyckla(t, (0, 0.5), (0.16, 1.0), (0.45, 0.7), (1.0, 0.0))
    sta(p, 14 * k + 5, 16 * k)
    if p.vy == "sida":
        p.vrid("kropp", 1.5 + 24 * k)
        p.vrid("huvud", 9 * k)
        p.lagg("rot", 0, -5 * k, 0)
    else:
        p.vrid("rot", -6 * k)
        p.lagg("huvud", -10 * k, 0, 5 * k if p.vy == "fram" else -1)
    p.vrid("hatt", 12 * k)
    p.lagg("hatt", 0, 0, -3 * k)


# --- när något händer -------------------------------------------------------------

def regn_hatt(s, n):
    """Regnet kommer: handen på mössan, och huvudet ner mellan axlarna. Går lika bra i steget."""
    def rita(p: Pose, t: float):
        a = _strack(t, n, 11, 11)
        r = p.sk.matt.r
        ryck = nyckla(t, (0, 0.0), (0.42, 0.0), (0.5, 1.0), (0.6, 0.0), (1.0, 0.0))
        u = 1 if p.vy == "sida" else _ut(p, s)
        if p.vy == "sida":
            p.vrid("huvud", 11 * a + 3 * ryck)
        p.lagg("huvud", 0, 0, (2.2 if p.vy != "bak" else 1.4) * a)
        p.vrid("hatt", (5 if p.vy == "sida" else -u * 4) * a)
        p.lagg("hatt", 0, 0, 0.10 * r * a)
        hand(p, s, pa_huvudet(p, 0.02 if p.vy == "sida" else u * 0.26, -1.02), a, bage=0.10 if p.vy == "sida" else 0.2)
    return rita


def regn_kolla(s, n):
    """Kände jag en droppe? Handflatan ut framför magen, en blick på den och en mot himlen."""
    def rita(p: Pose, t: float):
        a = _strack(t, n, 8, 8)
        upp = nyckla(t, (0, 0.0), (0.16, 0.5), (0.40, 0.5), (0.52, -1.0), (0.84, -1.0), (1.0, 0.0))
        if p.vy == "sida":
            p.vrid("kropp", 1.5 - 3 * max(0.0, -upp))
            p.vrid("huvud", 14 * upp + 3 * min(0.0, upp))
        else:
            p.lagg("huvud", 0, 0, 2.6 * upp * (1 if p.vy == "fram" else -0.5))
        L = armlangd(p.sk.matt)
        x, y = axel(p, s)
        u = 1 if p.vy == "sida" else _ut(p, s)
        # Framifrån hänger överarmen och underarmen pekar ut: annars står armbågen rakt ut från axeln
        hand(p, s, (x + u * 0.48 * L, y + 0.50 * L) if p.vy == "sida" else (x + u * 0.40 * L, y + 0.56 * L), a, boj=None if p.vy == "sida" else u)
    return rita


def regn_krage(s, n):
    """Drar upp kragen: handen i halsen, axlarna upp till öronen, och en rysning."""
    def rita(p: Pose, t: float):
        m = p.sk.matt
        a = _strack(t, n, 9, 9)
        drag = nyckla(t, (0, 0.0), (0.24, 0.0), (0.36, 1.0), (0.80, 1.0), (1.0, 0.0))
        rys = math.sin(TAU * t * 7) * (0.42 < t < 0.62)
        if p.vy == "sida":
            p.vrid("kropp", 1.5 + 6 * a)
            p.vrid("huvud", 9 * drag + 2.2 * rys)
        else:
            p.vrid("huvud", 1.8 * rys)
        # Axlarna kommer inte upp till huvudet, så huvudet sjunker ner i kragen
        p.lagg("huvud", 0, 0, (4.2 if p.vy != "bak" else 3.0) * drag)
        p.vrid("hatt", 3 * drag)
        u = 1 if p.vy == "sida" else _ut(p, s)
        if p.vy == "sida":
            mal = p.punkt("kropp", m.fram * 0.75, m.topp - m.hoft_y + 5 - 5 * drag)
        else:
            mal = (p.punkt("kropp", u * m.axelbredd * 0.20, 0)[0], axel(p, s)[1] + 11 - 9 * drag)
        hand(p, s, mal, a, bage=0.05 if p.vy == "sida" else 0.2)
    return rita


def regn_duck(p: Pose, t: float, n: int):
    """Den som har händerna fulla drar ner huvudet mellan axlarna och kisar upp mot skuren en gång."""
    a = _strack(t, n, 5, 7)
    kis = nyckla(t, (0, 0.0), (0.45, 0.0), (0.58, 1.0), (0.70, 1.0), (0.82, 0.0), (1.0, 0.0))
    if p.vy == "sida":
        p.vrid("huvud", 15 * a - 21 * kis)
    p.lagg("huvud", 0, 0, (4.0 * a - 3.2 * kis) * (1 if p.vy != "bak" else 0.6))
    p.vrid("hatt", 4 * a)


def regn_skaka(p: Pose, t: float, n: int):
    """Skuren är över: fram med huvudet och skaka vattnet ur mössan, som hunden gör."""
    a = _strack(t, n, 6, 8)
    sk = math.sin(TAU * t * 3.4) * (0.24 < t < 0.70)
    _luta(p, 12 * a, 13 * a, ner=3.0 * a)
    if p.vy == "sida":
        b = 1 - 0.16 * abs(sk)
        p.skala("huvud", b, 1)
    else:
        p.vrid("huvud", 9 * sk)
        p.lagg("huvud", 0, 1.6 * sk, 0)
    p.vrid("hatt", 9 * sk * (0.6 if p.vy == "sida" else 1))


def rata(s, n):
    """Huset är färdigt: handen i korsryggen, magen fram och ansiktet uppåt. Den andra håller i verktyget."""
    def rita(p: Pose, t: float):
        m = p.sk.matt
        a = _strack(t, n, 8, 8)
        b = nyckla(t, (0, 0.0), (0.2, 0.0), (0.42, 1.0), (0.68, 1.0), (0.84, 0.0), (1.0, 0.0))
        sta(p, 8, 5 * b)
        if p.vy == "sida":
            p.vrid("kropp", 1.5 + 7 * a - 19 * b)
            p.vrid("huvud", 6 * a - 17 * b)
            p.lagg("rot", 0, 2.5 * b, 0)
        else:
            f = 1 if p.vy == "fram" else -1
            p.lagg("huvud", 0, 0, 2.0 * a * f - 3.4 * b)
            p.lagg("kropp", 0, 0, 1.0 * a - 2.6 * b)
            p.vrid("kropp", 2.5 * b * _ut(p, s))
        y = m.topp + (m.fall - m.topp) * 0.64 - m.hoft_y
        mal = p.punkt("kropp", -m.bak * 0.8, y) if p.vy == "sida" else p.punkt("kropp", _ut(p, s) * m.hoftbredd * 0.45, y)
        hand(p, s, mal, a, bage=0.0 if p.vy == "sida" else 0.2)
    return rita


def nicka(p: Pose, t: float, n: int):
    """Det där blev bra: två långsamma nickar."""
    nick = nyckla(t, (0, 0.0), (0.18, -0.5), (0.34, 1.0), (0.48, -0.3), (0.66, 1.0), (0.84, 0.0), (1.0, 0.0))
    _luta(p, 2 * nick, 13 * nick, 3 * nick, ner=2.8 * nick)


def oj(s, n):
    """Någon fick ett rapp: ett steg tillbaka med överkroppen, handen mot kinden och huvudet på sned."""
    def rita(p: Pose, t: float):
        a = _strack(t, n, 8, 9)
        rygg_ = nyckla(t, (0, 0.0), (0.10, 1.0), (0.30, 0.6), (0.80, 0.5), (1.0, 0.0))
        vagg = nyckla(t, (0, 0.0), (0.38, 0.0), (0.50, 1.0), (0.64, -0.7), (0.78, 0.0), (1.0, 0.0))
        _luta(p, -8 * rygg_, -5 * rygg_ + 3 * vagg)
        u = 1 if p.vy == "sida" else _ut(p, s)
        if p.vy != "sida":
            p.vrid("huvud", u * 5 * a + 3 * vagg)
        hand(p, s, pa_huvudet(p, 0.62 if p.vy == "sida" else u * 0.66, 0.66), a, bage=0.05 if p.vy == "sida" else 0.2)
    return rita


def haja(p: Pose, t: float, n: int):
    """Hajar till, och sträcker sedan på halsen för att se bättre."""
    h = nyckla(t, (0, 0.0), (0.10, 1.0), (0.28, 0.8), (0.42, 0.0), (1.0, 0.0))
    se = nyckla(t, (0, 0.0), (0.36, 0.0), (0.54, 1.0), (0.82, 1.0), (1.0, 0.0))
    _luta(p, -8 * h + 7 * se, -5 * h - 6 * se, -5 * h, ner=2.0 * h - 2.8 * se)
    if p.vy == "sida":
        p.lagg("huvud", 0, 0, 2.5 * h - 2.0 * se)


def _skakning(t, fran, till):
    """Tre lugna vändningar med huvudet, mellan fran och till."""
    return math.sin(TAU * 1.5 * (t - fran) / (till - fran)) * (fran < t < till)


def skaka_pa_huvudet(p: Pose, t: float, n: int):
    """Nej, nej, nej."""
    a = _strack(t, n, 5, 6)
    sk = _skakning(t, 0.2, 0.82)
    if p.vy == "sida":
        p.vrid("huvud", 9 * a)
        p.skala("huvud", 1 - 0.14 * abs(sk), 1)
    else:
        p.lagg("huvud", 3.5 * sk, 2.4 * sk, 1.8 * a * (1 if p.vy == "fram" else 0.4))
    p.vrid("hatt", 3 * a)


def _hanger(p: Pose):
    """Huvudet som det hänger i ge_upp (rorelser.py)."""
    if p.vy == "sida":
        p.vrid("huvud", 27)
        p.vrid("hatt", 7)
    else:
        p.lagg("huvud", 5 * (1 if p.vy == "fram" else -1), 0, 5 if p.vy == "fram" else 7)


def slagen_skaka(p: Pose, t: float, n: int):
    """På väg hem: skakar på huvudet utan att lyfta det."""
    _hanger(p)
    sk = _skakning(t, 0.12, 0.9)
    if p.vy == "sida":
        p.vrid("huvud", 27 + 5 * abs(sk))
        p.skala("huvud", 1 - 0.16 * abs(sk), 1)
    else:
        p.lagg("huvud", 4 * sk, 3.0 * sk, 0)


def slagen_kolla(p: Pose, t: float, n: int):
    """På väg hem: en blick över axeln, dit där de andra står och jublar, och ner med huvudet igen."""
    _hanger(p)
    v = nyckla(t, (0, 0.0), (0.16, 1.0), (0.66, 1.0), (0.80, 0.0), (1.0, 0.0))
    if p.vy == "sida":
        b = 1 - 2 * v
        p.skala("huvud", b if abs(b) > 0.35 else math.copysign(0.35, b), 1)
        p.vrid("huvud", 27 - 19 * v)
        p.vrid("hatt", 7 - 7 * v)
    else:
        p.lagg("huvud", 6 * v, 4.0 * v, -3.0 * v)


def snegla(sida: int):
    """Tittar åt sidan i steget. Från sidan är det bakåt: där syns ingen annan sida."""
    def rita(p: Pose, t: float, n: int):
        v = nyckla(t, (0, 0.0), (0.16, 1.0), (0.74, 1.0), (0.88, 0.0), (1.0, 0.0))
        if p.vy == "sida":
            b = 1 - 2 * v
            p.skala("huvud", b if abs(b) > 0.35 else math.copysign(0.35, b), 1)
            p.vrid("huvud", 2 * v)
        else:
            p.lagg("huvud", 5 * sida * v, 4.0 * sida * v, 0)
            p.vrid("hatt", -3 * sida * v)
    return rita


def gester() -> dict[str, Rorelse]:
    ut = {}

    def med(rita, n):
        return lambda p, t: rita(p, t, n)

    en = {"kli": (kli, 36), "panna": (panna, 38), "mossa": (mossa, 36), "gaspa": (gaspa, 36), "skugga": (skugga, 46),
          "vinka": (vinka, 46), "mage": (mage, 40), "hoft": (hoft, 46), "prata": (prata, 44)}
    for namn, (rita, n) in en.items():
        # Den som har något i ena handen pratar utan att röra den andra (samtal).
        for s in "F" if namn == "prata" else "FB":
            bak = s if namn in ("kli", "hoft") else ""
            ut[f"{namn}_{s.lower()}"] = Rorelse(rita(s, n), n, om=False, ben=(*KROPP, *arm(s)), framfor={"sida": s, "fram": s, "bak": bak},
                                               humor="ledsen" if namn == "mage" else "")
    for namn, (rita, n) in {"byxor": (byxor, 30), "rygg": (rygg, 38), "kors": (kors, 60)}.items():
        ut[namn] = Rorelse(med(rita, n), n, om=False, ben=(*KROPP, *BEN, *arm("FB")), framfor={"sida": "F", "fram": "FB", "bak": "FB" if namn == "rygg" else ""},
                           humor="ledsen" if namn == "kors" else "")
    for namn, sidor in {"luta": "FB", "luta_lock": "F"}.items():
        ut[namn] = Rorelse(med(luta(sidor == "FB"), 60), 60, om=False, ben=(*KROPP, *BEN, *arm(sidor), "verktyg"), hallen=("vapen",))
    for namn, (rita, n) in {"grus": (grus, 34), "vikt": (vikt, 40)}.items():
        ut[namn] = Rorelse(med(rita, n), n, om=False, ben=(*KROPP, *BEN))
    for namn, (rita, n) in {"om_axeln": (om_axeln, 32), "samtal": (samtal, 44), "lyssna": (lyssna, 36), "molnen": (molnen, 44)}.items():
        ut[namn] = Rorelse(med(rita, n), n, om=False, ben=KROPP)
    for namn, (rita, n, ben) in {"regn_hatt": (regn_hatt, 50, ("huvud", "hatt")), "regn_kolla": (regn_kolla, 46, KROPP), "regn_krage": (regn_krage, 48, KROPP),
                                 "rata": (rata, 40, (*KROPP, *BEN)), "oj": (oj, 36, KROPP)}.items():
        for s in "FB":
            bak = s if namn in ("rata",) else ""
            ut[f"{namn}_{s.lower()}"] = Rorelse(rita(s, n), n, om=False, ben=(*ben, *arm(s)), framfor={"sida": s, "fram": s, "bak": bak},
                                               humor="ledsen" if namn == "oj" else "")
    for namn, (rita, n, ben) in {"regn_duck": (regn_duck, 40, ("huvud", "hatt")), "regn_skaka": (regn_skaka, 24, KROPP), "nicka": (nicka, 34, KROPP),
                                 "haja": (haja, 32, KROPP), "skaka_pa_huvudet": (skaka_pa_huvudet, 30, ("huvud", "hatt")),
                                 "slagen_skaka": (slagen_skaka, 28, ("huvud", "hatt")), "slagen_kolla": (slagen_kolla, 30, ("huvud", "hatt")),
                                 "snegla_h": (snegla(1), 26, ("huvud", "hatt")), "snegla_v": (snegla(-1), 26, ("huvud", "hatt"))}.items():
        ut[namn] = Rorelse(med(rita, n), n, om=False, ben=ben, humor="ledsen" if namn.startswith("slagen") else "")
    ut["rycka"] = Rorelse(rycka, 8, om=False, ben=(*KROPP, *BEN), humor="ledsen")
    ut["rycka_2"] = Rorelse(rycka_2, 9, om=False, ben=(*KROPP, *BEN), humor="ledsen")
    return ut
