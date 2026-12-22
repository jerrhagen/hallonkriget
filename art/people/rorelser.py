"""
Folkets skelett och rörelser. Samma rörelser för pyssling, dräng och gubbar: allt räknas efter
figurens mått, fötterna hålls mot marken och händerna når fram till det de håller i.

Vinklar i grader, medurs på skärmen. I sidovy tittar figuren åt höger; F är sidan mot oss, B den bortre.
Framifrån är F figurens högra hand (till vänster i bild), bakifrån tvärtom.
"""
from __future__ import annotations

import math

from people.docka import Pose, Rorelse, Skelett
from people.kroppsdelar import Matt

TAU = math.tau
HALL = ("fri", "axel", "hang", "hand", "stav", "fram", "bar", "ok", "vapen")


def skelett(m: Matt) -> Skelett:
    over, under = m.arm
    manniska = m.namn != "pyssling"
    h = m.fall - m.topp

    def vy_ben(vy):
        side = vy == "sida"
        s = 1 if vy == "fram" else -1
        fx, bx = (-m.ben_dx * 0.45, m.ben_dx * 0.75) if side else (-s * m.ben_dx_fram, s * m.ben_dx_fram)
        ax = m.axel
        fa, ba = (ax, (ax[0] + 3.5, ax[1])) if side else ((-s * m.axel_dx, ax[1]), (s * m.axel_dx, ax[1]))
        k0 = m.hoft_y
        b = {
            "rot": (None, 0, 0),
            "benB_o": ("rot", bx, m.hoft_y), "benB_u": ("benB_o", 0, m.ben[0]),
            "benF_o": ("rot", fx, m.hoft_y), "benF_u": ("benF_o", 0, m.ben[0]),
            "kjol": ("rot", 0, m.hoft_y),
            "kropp": ("rot", 0, k0),
            "armB_o": ("kropp", ba[0], ba[1] - k0), "armB_u": ("armB_o", 0, over), "andra": ("armB_u", 0.4, under + m.hand * 0.55),
            "armF_o": ("kropp", fa[0], fa[1] - k0), "armF_u": ("armF_o", 0, over), "verktyg": ("armF_u", 0.4, under + m.hand * 0.55),
            "rygg": ("kropp", -m.bak * 0.92 if side else 0, m.topp + h * 0.42 - k0),
            "over": ("kropp", 0, m.topp - k0 + 1),
            "huvud": ("kropp", m.hals[0] if side else 0, m.hals[1] - k0),
        }
        hx = m.huvud[0] if side else 0
        b["hatt"] = ("huvud", hx - b["huvud"][1], m.huvud[1] - m.hals[1])
        if manniska:
            # Drängen bär på axeln, bakom huvudet
            b["vara"] = ("kropp", (-20 if side else -s * (m.axelbredd + 2)), m.topp - k0 + (7 if side else 3))
        else:
            b["vara"] = ("rygg", -15 if side else 0, 17 if side else 8)
        b["medalj"] = ("kropp", m.fram * 0.55 if side else m.axelbredd * 0.35, m.topp + h * 0.36 - k0)
        b["vimpel"] = ("kropp", -m.bak * 0.6 if side else s * m.axelbredd * 0.8, m.topp - k0 + 8)
        return b

    ben = {v: vy_ben(v) for v in ("sida", "fram", "bak")}
    lab = ["benB_o", "benB_u", "benF_o", "benF_u"]
    ordning = {
        "sida": ["vimpelstang", "vimpel", "armB_o", "armB_u", *(["mes", "rygg", "vara"] if not manniska else ["mes", "rygg"]), *lab, "kjol", "kropp", "hals", "rem", "medalj",
                 "huvud", "hatt", *(["vara"] if manniska else []), "andra", "over", "verktyg", "armF_o", "armF_u"],
        "fram": ["vimpelstang", "vimpel", "mes", "rygg", "vara", *lab, "kjol", "kropp", "hals", "rem", "medalj", "over", "armB_o", "armB_u", "andra", "armF_o",
                 "verktyg", "armF_u", "huvud", "hatt"],
        "bak": ["andra", "verktyg", "armB_o", "armB_u", "armF_o", "armF_u", *lab, "kjol", "kropp", "hals", "huvud", "hatt", *(["vara"] if manniska else []), "over", "mes", "rygg",
                *(["vara"] if not manniska else []), "vimpelstang", "vimpel"],
    }
    return Skelett(m.namn, ben, ordning, {"mes": "rygg", "rem": "kropp", "hals": "kropp", "vimpelstang": "vimpel"}, matt=m)


# ---------------------------------------------------------------------------
# Verktyg för poser


def mjukt(t):
    t = min(1.0, max(0.0, t))
    return t * t * (3 - 2 * t)


def nyckla(t, *nycklar):
    """Värdet vid t mellan nycklar (tid, värde...), med mjuk in- och utgång. Värdena är tal eller tupler."""
    if t <= nycklar[0][0]:
        return nycklar[0][1]
    for (t0, a), (t1, b) in zip(nycklar, nycklar[1:]):
        if t <= t1:
            u = mjukt((t - t0) / (t1 - t0))
            if isinstance(a, tuple):
                return tuple(x + (y - x) * u for x, y in zip(a, b))
            return a + (b - a) * u
    return nycklar[-1][1]


def _langder(m):
    return m.arm[0], m.arm[1] + m.hand * 0.55


def armlangd(m):
    return sum(_langder(m))


def na(p: Pose, sida: str, x: float, y: float, boj: int = 1) -> None:
    """Handen till (x, y) i figurens rum. boj 1: armbågen pekar bakåt/nedåt, -1 åt andra hållet."""
    m = p.sk.matt
    a, b = _langder(m)
    o, u = f"arm{sida}_o", f"arm{sida}_u"
    p.vrid(o, 0)
    p.vrid(u, 0)
    sx, sy = p.punkt(o)
    bas = p.global_vridning("kropp")
    tx, ty = x - sx, y - sy
    d = max(abs(a - b) + 0.5, min(a + b - 0.05, math.hypot(tx, ty)))
    phi = math.degrees(math.atan2(-tx, ty))
    al = math.degrees(math.acos(max(-1, min(1, (a * a + d * d - b * b) / (2 * a * d)))))
    be = math.degrees(math.acos(max(-1, min(1, (b * b + d * d - a * a) / (2 * b * d)))))
    p.vrid(o, phi + boj * al - bas)
    p.vrid(u, -boj * (al + be))


def axel(p: Pose, sida: str):
    return p.punkt(f"arm{sida}_o")


def na_rel(p, sida, fx, fy, boj=1):
    """Handen fx, fy armlängder från sin egen axel."""
    L = armlangd(p.sk.matt)
    x, y = axel(p, sida)
    na(p, sida, x + fx * L, y + fy * L, boj)


def rikta(p: Pose, vinkel: float, ben: str = "verktyg") -> None:
    """Verktygets vridning i världen, vad handen än gör. 0 är rakt upp."""
    p.vrid(ben, 0)
    p.vrid(ben, vinkel - p.global_vridning(ben))


def langs(p: Pose, d: float):
    """Punkten d pixlar ner längs verktygets skaft från greppet (negativt: mot huvudet)."""
    return p.punkt("verktyg", 0, d)


def _fotpunkter(p, sida):
    m = p.sk.matt
    y = m.ben[1]
    if p.vy == "sida":
        return [p.punkt(f"ben{sida}_u", x, y) for x in (-m.bentjock * 0.55, m.sko * 0.7)]
    return [p.punkt(f"ben{sida}_u", 0, y)]


def marken(p: Pose, hopp: float = 0.0) -> None:
    """Flyttar hela figuren så att den lägsta foten står på marken (eller hopp px ovanför)."""
    lag = max(q[1] for s in "FB" for q in _fotpunkter(p, s))
    p.v["rot"][2] -= lag + hopp


def sta(p: Pose, brett: float = 0.0, knabojning: float = 0.0) -> None:
    """Stående: benen isär och böjda, fötterna i marken."""
    if p.vy != "sida":
        k = 1 - knabojning / 120
        for s in "FB":
            p.skala(f"ben{s}_o", 1, k)
        marken(p)
        return
    for s, r in (("F", 1), ("B", -1)):
        p.vrid(f"ben{s}_o", r * brett - knabojning)
        p.vrid(f"ben{s}_u", knabojning * 2 - r * brett * 0.0)
    # Skorna ska stå plant: räkna underbenet så att det blir nästan lodrätt
    for s, r in (("F", 1), ("B", -1)):
        g = r * brett - knabojning
        p.vrid(f"ben{s}_u", -g * 0.75 + knabojning * 0.35)
    marken(p)


# ---------------------------------------------------------------------------
# Gång


def _ben(p: Pose, fas: float, utslag: float, lyft: float, golv: float = 6) -> None:
    """Ett varv: foten stöder från 0 till pi och svingas fram från pi till 2 pi."""
    for s, f in (("F", fas), ("B", fas + math.pi)):
        f %= TAU
        sving = max(0.0, math.sin(f - math.pi))
        if p.vy == "sida":
            p.vrid(f"ben{s}_o", -utslag * math.cos(f) - lyft * 0.28 * sving)
            p.vrid(f"ben{s}_u", golv + lyft * sving ** 0.8)
        else:
            # Mot eller från oss: benet kortas när det lyfts
            fram = math.cos(f) * (1 if p.vy == "fram" else -1)
            p.skala(f"ben{s}_o", 1, 1 - 0.34 * sving * min(1.25, lyft / 60) + 0.05 * fram)


def _armar_fria(p: Pose, fas: float, sving: float, boj: float = 22, sidor: str = "FB") -> None:
    for s in sidor:
        c = math.cos(fas) * (1 if s == "F" else -1)
        if p.vy == "sida":
            p.vrid(f"arm{s}_o", sving * c + 4)
            p.vrid(f"arm{s}_u", -boj - 14 * max(0, -c))
        else:
            ut = (1 if s == "F" else -1) * (1 if p.vy == "fram" else -1)
            fram = -c * (1 if p.vy == "fram" else -1)
            k = sving / 40
            p.vrid(f"arm{s}_o", ut * 15)
            p.vrid(f"arm{s}_u", -ut * (17 + 30 * max(0, fram) * k))
            p.skala(f"arm{s}_u", 1, 1 - 0.2 * max(0, fram) * k)


def _hall(p: Pose, hall: str, fas: float, sving: float) -> None:
    """Hur armarna bär medan benen går. sving är 0 när figuren står still."""
    m = p.sk.matt
    L = armlangd(m)
    gung = math.sin(fas * 2 + 0.6) * min(1, sving / 30)
    side = p.vy == "sida"
    ut = 1 if p.vy == "fram" else -1        # F-handens sida i bilden: vänster framifrån
    if hall == "fri":
        _armar_fria(p, fas, sving)
        return
    if hall == "axel":
        if side:
            _armar_fria(p, fas, sving, sidor="B")
            na_rel(p, "F", 0.44, 0.24 + 0.02 * gung)
            rikta(p, -58 + 2.5 * gung)
        else:
            _armar_fria(p, fas, sving, sidor="B")
            x, y = axel(p, "F")
            na(p, "F", x - ut * 1.5, y + (0.28 + 0.02 * gung) * L, boj=ut)
            rikta(p, -ut * (15 - 2 * gung))
    elif hall == "hang":
        # Lite böjda armar, så att hinken går fri från marken
        dra = 0.05 * math.cos(fas) * min(1, sving / 30)
        if side:
            na_rel(p, "F", 0.12 - dra, 0.74)
            na_rel(p, "B", 0.2 + dra, 0.74)
        else:
            for s, u in (("F", ut), ("B", -ut)):
                x, y = axel(p, s)
                na(p, s, x - u * 0.3 * L, y + 0.74 * L, boj=-u)
        p.vrid("andra", -p.global_vridning("armB_u") + 4 * math.sin(fas + 2) * min(1, sving / 30))
        rikta(p, 6 * math.sin(fas + 0.8) * min(1, sving / 30))
    elif hall == "hand":
        _armar_fria(p, fas, sving, sidor="B")
        if side:
            na_rel(p, "F", 0.6, 0.36 + 0.03 * gung)
            rikta(p, 6 + 3 * gung)
        else:
            x, y = axel(p, "F")
            na(p, "F", x - ut * 0.2 * L, y + (0.42 + 0.03 * gung) * L, boj=ut)
            rikta(p, -ut * 8)
    elif hall == "stav":
        c = math.cos(fas)
        k = min(1, sving / 30)
        _armar_fria(p, fas, sving, sidor="B")
        if side:
            na_rel(p, "F", 0.66 + 0.12 * c * k, 0.26 + 0.05 * gung)
            rikta(p, 5 - 9 * c * k)
        else:
            x, y = axel(p, "F")
            na(p, "F", x - ut * 0.42 * L, y + (0.34 + 0.05 * gung) * L, boj=ut)
            rikta(p, -ut * 3)
    elif hall == "fram":
        if side:
            na_rel(p, "F", 0.6, 0.55 + 0.03 * gung)
            na_rel(p, "B", 0.62, 0.52 + 0.03 * gung)
        else:
            for s, u in (("F", ut), ("B", -ut)):
                x, y = axel(p, s)
                na(p, s, x + u * 0.28 * L, y + (0.6 + 0.03 * gung) * L, boj=u)
        rikta(p, 0)
    elif hall == "bar":
        if m.namn == "pyssling":
            # Båda händerna i remmarna
            if side:
                na_rel(p, "F", 0.34, 0.2)
                na_rel(p, "B", 0.4, 0.2)
            else:
                for s, u in (("F", ut), ("B", -ut)):
                    x, y = axel(p, s)
                    na(p, s, x + u * 0.12 * L, y + 0.36 * L, boj=u)
        else:
            # Ena handen håller om säckens hals, framför bröstet så att ansiktet syns
            _armar_fria(p, fas, sving, sidor="B")
            x, y = axel(p, "F")
            if side:
                na_rel(p, "F", 0.36, 0.10)
            else:
                na(p, "F", x - ut * 0.3 * L, y - 0.36 * L, boj=ut)
    elif hall == "ok":
        if side:
            na_rel(p, "F", 0.5, 0.02)
            na_rel(p, "B", 0.42, 0.06)
        else:
            for s, u in (("F", ut), ("B", -ut)):
                x, y = axel(p, s)
                na(p, s, x - u * 0.44 * L, y + 0.1 * L, boj=u)
        p.vrid("over", -p.global_vridning("kropp") + 1.8 * gung)
    elif hall == "vapen":
        # Räfsa, högaffel och lans snett framför sig, beredd
        if side:
            na_rel(p, "F", 0.32, 0.62 + 0.02 * gung)
            rikta(p, 28 + 2 * gung)
            na(p, "B", *langs(p, -0.5 * L))
        else:
            x, y = axel(p, "F")
            na(p, "F", x + ut * 0.15 * L, y + (0.55 + 0.02 * gung) * L, boj=ut)
            rikta(p, -ut * 14)
            _armar_fria(p, fas, sving, sidor="B")


def ga(hall: str):
    def rita(p: Pose, t: float):
        m = p.sk.matt
        liten = m.namn == "pyssling"
        fas = TAU * t
        tung = hall in ("bar", "ok")
        A = (40 if liten else 27) - (5 if tung else 0)
        _ben(p, fas, A, 78 if liten else 52)
        lut = {"bar": 13 if liten else 5, "ok": 2}.get(hall, 7 if liten else 4)
        if p.vy == "sida":
            p.vrid("kropp", lut + 1.8 * math.sin(fas * 2))
            p.vrid("huvud", -lut * 0.65 + 2.6 * math.sin(fas * 2 + 1.0))
            p.vrid("hatt", 3.0 * math.sin(fas * 2 + 2.2) - 1.5)
        else:
            p.vrid("rot", 2.4 * math.sin(fas) * (1 if liten else 0.6))
            p.vrid("huvud", -2.2 * math.sin(fas))
            p.vrid("hatt", 2.4 * math.sin(fas + 1.0))
        p.vrid("kjol", 3.5 * math.sin(fas + 0.5))
        marken(p, hopp=(2.6 * max(0, math.cos(fas * 2 + 0.5)) if liten else 0))
        _hall(p, hall, fas, 38 if liten else 26)
        p.vrid("rygg", 2.6 * math.sin(fas * 2 + 1.7))
        if not liten:
            p.vrid("vara", 1.6 * math.sin(fas * 2 + 1.7))
    return rita


def vila(hall: str):
    def rita(p: Pose, t: float):
        andas = 0.5 - 0.5 * math.cos(TAU * t * 2)
        sta(p, 5)
        p.lagg("kropp", 0, 0, 1.1 * andas)
        # Tittar sig omkring en gång per varv
        titt = nyckla(t, (0.0, 0.0), (0.3, 0.0), (0.4, 1.0), (0.62, 1.0), (0.72, 0.0))
        if p.vy == "sida":
            p.vrid("kropp", 1.5 if hall != "bar" else 8)
            p.vrid("huvud", -7 * titt + (0 if hall != "bar" else -5))
        else:
            p.lagg("huvud", 3 * titt, 1.8 * titt, 0)
        p.vrid("hatt", -2 * titt)
        _hall(p, hall, TAU * 0.25, 0)
        if hall == "fri" and p.vy == "sida":
            p.vrid("armF_u", -14 - 4 * andas)
            p.vrid("armB_u", -16 - 4 * andas)
    return rita


# ---------------------------------------------------------------------------
# Arbete och strid, i sidovy. Tabellerna anger F-handen i armlängder från axeln, verktygets
# vinkel, ryggens lutning, knäböjningen och huvudets vridning; B-handen följer skaftet.


def tvahands(tabell, grepp=0.55, brett=16, hoppa=0.0):
    """tabell: (tid, (hx, hy, verktygsvinkel, lutning, knän, huvud)). grepp i armlängder längs skaftet, + är nedåt."""
    def rita(p: Pose, t: float):
        hx, hy, vinkel, lut, kna, huv = nyckla(t, *tabell)
        p.vrid("kropp", lut)
        sta(p, brett, kna)
        p.vrid("huvud", huv - lut * 0.5)
        p.vrid("hatt", (huv - lut) * 0.12)
        L = armlangd(p.sk.matt)
        na_rel(p, "F", hx, hy)
        rikta(p, vinkel)
        if grepp is not None:
            na(p, "B", *langs(p, grepp * L))
        else:
            _armar_fria(p, TAU * 0.25, 0, sidor="B")
        p.vrid("kjol", lut * 0.3)
    return rita


HUGG = tvahands([
    (0.0, (0.55, 0.42, 58, 14, 10, 6)), (0.18, (0.42, 0.1, 10, 4, 4, 0)), (0.42, (0.30, -0.62, -72, -13, 0, -10)), (0.52, (0.34, -0.66, -78, -15, 0, -10)),
    (0.66, (0.70, 0.42, 104, 27, 19, 12)), (0.80, (0.68, 0.46, 108, 28, 20, 12)), (1.0, (0.55, 0.42, 58, 14, 10, 6))], grepp=0.5)
HAMMARE = tvahands([
    (0.0, (0.62, 0.18, 40, 12, 9, 8)), (0.35, (0.36, -0.42, -34, 4, 6, 4)), (0.5, (0.36, -0.44, -38, 4, 6, 4)), (0.66, (0.74, 0.34, 78, 16, 11, 10)),
    (0.8, (0.74, 0.34, 74, 16, 11, 10)), (1.0, (0.62, 0.18, 40, 12, 9, 8))], grepp=None, brett=12)
GRAV = tvahands([
    (0.0, (0.52, 0.45, 160, 18, 12, 10)), (0.3, (0.56, 0.66, 164, 26, 22, 14)), (0.5, (0.62, 0.42, 128, 14, 12, 6)), (0.7, (0.60, 0.05, 78, -4, 4, -4)),
    (0.82, (0.60, 0.05, 74, -4, 4, -4)), (1.0, (0.52, 0.45, 160, 18, 12, 10))], grepp=-0.6)
KRATTA = tvahands([
    (0.0, (0.52, 0.22, 122, 16, 8, 8)), (0.45, (0.84, 0.30, 116, 27, 12, 10)), (0.55, (0.84, 0.36, 118, 27, 12, 10)), (1.0, (0.52, 0.22, 122, 16, 8, 8))], grepp=-0.55)
SAGA = tvahands([
    (0.0, (0.52, 0.40, 98, 18, 12, 10)), (0.5, (0.92, 0.42, 98, 27, 15, 12)), (1.0, (0.52, 0.40, 98, 18, 12, 10))], grepp=None, brett=18)
MEJA = tvahands([
    (0.0, (0.30, 0.42, 150, 8, 8, 8)), (0.45, (0.84, 0.40, 112, 20, 14, 10)), (0.6, (0.84, 0.36, 104, 18, 12, 10)), (1.0, (0.30, 0.42, 150, 8, 8, 8))], grepp=-0.6)
STOTA = tvahands([
    (0.0, (0.28, 0.34, 76, 4, 8, 2)), (0.28, (0.02, 0.36, 78, -8, 10, 0)), (0.42, (-0.02, 0.36, 78, -9, 11, 0)), (0.58, (0.74, 0.28, 86, 23, 17, -8)),
    (0.74, (0.70, 0.30, 86, 21, 16, -8)), (1.0, (0.28, 0.34, 76, 4, 8, 2))], grepp=None, brett=20)
RAFSSLAG = tvahands([
    (0.0, (0.42, 0.30, 40, 6, 8, 0)), (0.32, (0.24, -0.45, -28, -12, 3, -6)), (0.45, (0.22, -0.50, -36, -14, 2, -6)), (0.62, (0.80, 0.18, 96, 24, 16, 2)),
    (0.76, (0.78, 0.22, 98, 24, 16, 2)), (1.0, (0.42, 0.30, 40, 6, 8, 0))], grepp=0.62, brett=18)


def stota(p: Pose, t: float):
    """Högaffeln stöts fram medan locket hålls kvar framför bröstet."""
    STOTA(p, t)
    na_rel(p, "B", 0.5, 0.3)


def rora(p: Pose, t: float):
    """Rör i grytan, mäter, skruvar: handen går runt framför magen."""
    a = TAU * t
    sta(p, 7, 4)
    p.vrid("kropp", 9 + 2 * math.sin(a))
    p.vrid("huvud", 6 + 2 * math.sin(a + 1))
    na_rel(p, "F", 0.62 + 0.14 * math.cos(a), 0.42 + 0.07 * math.sin(a))
    rikta(p, 152 + 12 * math.cos(a))
    na_rel(p, "B", 0.5, 0.62)


def sticka(p: Pose, t: float):
    a = TAU * t * 2
    sta(p, 4)
    p.vrid("kropp", 3)
    p.vrid("huvud", 13 + 2 * math.sin(a / 2))
    na_rel(p, "F", 0.56 + 0.05 * math.sin(a), 0.34 + 0.05 * math.cos(a))
    rikta(p, 9 * math.sin(a))
    na_rel(p, "B", 0.66 - 0.05 * math.sin(a), 0.34 - 0.04 * math.cos(a))


def plocka(p: Pose, t: float):
    """Böjer sig ner, plockar och lägger i korgen på ryggen (eller i hinken)."""
    ner = nyckla(t, (0, 0.55), (0.25, 1.0), (0.4, 1.0), (0.62, 0.0), (0.76, 0.0), (1.0, 0.55))
    sta(p, 12, 14 + 14 * ner)
    p.vrid("kropp", 10 + 42 * ner)
    p.vrid("huvud", -4 - 10 * ner)
    m = p.sk.matt
    x, y = axel(p, "B")
    L = armlangd(m)
    na(p, "B", x + 0.45 * L + 0.2 * L * ner, y + (0.1 + 0.85 * ner) * L)
    na_rel(p, "F", 0.12, 0.85)
    rikta(p, 0)


def fiska(p: Pose, t: float):
    ryck = nyckla(t, (0, 0.0), (0.55, 0.0), (0.68, 1.0), (0.78, 0.7), (1.0, 0.0))
    sta(p, 8, 4 + 3 * ryck)
    p.vrid("kropp", 5 - 12 * ryck)
    p.vrid("huvud", 5 - 4 * ryck)
    na_rel(p, "F", 0.55, 0.45 - 0.28 * ryck)
    rikta(p, 62 - 32 * ryck + 1.5 * math.sin(TAU * t * 2))
    na(p, "B", *langs(p, 0.42 * armlangd(p.sk.matt)))


def sa(p: Pose, t: float):
    """Sår: handen i skäppan och ut i en båge."""
    a = nyckla(t, (0, 0.0), (0.2, 0.0), (0.5, 1.0), (0.68, 1.0), (1.0, 0.0))
    sta(p, 10, 3)
    p.vrid("kropp", 3 + 6 * a)
    p.vrid("huvud", 5 - 5 * a)
    na_rel(p, "F", 0.36 + 0.58 * a, 0.5 - 0.42 * a)
    na_rel(p, "B", 0.4, 0.6)
    p.vrid("verktyg", 0)


def mata(p: Pose, t: float):
    """Tömmer hinken eller lockar på djuren: armen lyfts och vickas."""
    a = nyckla(t, (0, 0.0), (0.35, 1.0), (0.7, 1.0), (1.0, 0.0))
    sta(p, 9, 5 * a)
    p.vrid("kropp", 4 + 14 * a)
    p.vrid("huvud", 3 + 3 * a)
    na_rel(p, "F", 0.25 + 0.5 * a, 0.85 - 0.35 * a)
    rikta(p, 72 * a + (6 * math.sin(TAU * t * 4) if a > 0.9 else 0))
    na_rel(p, "B", 0.3 + 0.35 * a, 0.8 - 0.1 * a)


def bjud(p: Pose, t: float):
    """Häller upp eller visar varan: handen fram, ett litet nick."""
    a = nyckla(t, (0, 0.0), (0.3, 1.0), (0.7, 1.0), (1.0, 0.0))
    sta(p, 6)
    p.vrid("kropp", 2 + 6 * a)
    p.vrid("huvud", 6 * a + 2 * math.sin(TAU * t * 2))
    na_rel(p, "F", 0.55 + 0.25 * a, 0.42 - 0.12 * a)
    rikta(p, 6 + 26 * a)
    na_rel(p, "B", 0.45, 0.5)


def stampa(p: Pose, t: float):
    """Trampar upp en stig: höga knän, spaden på axeln."""
    fas = TAU * t
    if p.vy == "sida":
        for s, f in (("F", fas), ("B", fas + math.pi)):
            lyft = max(0, math.sin(f)) ** 0.7
            p.vrid(f"ben{s}_o", -58 * lyft)
            p.vrid(f"ben{s}_u", 66 * lyft)
    marken(p)
    p.vrid("kropp", 5)
    p.vrid("huvud", 6 + 3 * math.sin(fas * 2))
    p.vrid("hatt", 3 * math.sin(fas * 2 + 1.5))
    _hall(p, "axel", fas * 2, 14)


def m_liten(p):
    return p.sk.matt.namn == "pyssling"


# --- skytte -------------------------------------------------------------------

def sikta(p: Pose, t: float):
    """Slangbellan: spänner, siktar, släpper vid 0,6."""
    spann = nyckla(t, (0, 0.2), (0.35, 1.0), (0.58, 1.0), (0.62, 0.0), (0.8, 0.0), (1.0, 0.2))
    sta(p, 15, 5)
    p.vrid("kropp", -4 - 4 * spann)
    p.vrid("huvud", 2)
    na_rel(p, "F", 0.95, 0.32)
    rikta(p, 10)
    x, y = axel(p, "B")
    L = armlangd(p.sk.matt)
    hx, hy = p.punkt("verktyg", 0, -13 if m_liten(p) else -16)
    k = 1 if m_liten(p) else 1.28
    na(p, "B", hx - (30 * spann + 6 * (1 - spann)) * k, hy + 1)


def bosskott(p: Pose, t: float):
    """Salthagelbössan: upp till axeln, smäll vid 0,5, rekyl."""
    upp = nyckla(t, (0, 0.35), (0.25, 1.0), (0.8, 1.0), (1.0, 0.35))
    rekyl = nyckla(t, (0, 0.0), (0.49, 0.0), (0.56, 1.0), (0.8, 0.0), (1.0, 0.0))
    sta(p, 17, 6 + 3 * rekyl)
    p.vrid("kropp", 3 * upp - 13 * rekyl)
    p.vrid("huvud", 5 * upp + 6 * rekyl)
    p.vrid("hatt", -9 * rekyl)
    na_rel(p, "F", 0.36 - 0.1 * rekyl, 0.42 - 0.34 * upp)
    rikta(p, 52 + 36 * upp - 20 * rekyl)
    na(p, "B", *langs(p, -0.55 * armlangd(p.sk.matt)))


def kasta(p: Pose, t: float):
    """Kastar det hen har i handen vid 0,6."""
    hx, hy, v, lut = nyckla(t, (0, (0.3, 0.3, 10, 4)), (0.3, (-0.45, -0.5, -60, -16)), (0.45, (-0.5, -0.55, -66, -18)), (0.6, (0.82, -0.3, 60, 18)),
                            (0.75, (0.7, 0.4, 110, 20)), (1.0, (0.3, 0.3, 10, 4)))
    sta(p, 17, 6)
    p.vrid("kropp", lut)
    p.vrid("huvud", -lut * 0.4)
    na_rel(p, "F", hx, hy)
    rikta(p, v)
    na_rel(p, "B", 0.6 - lut * 0.01, 0.2)


# --- ge upp och sura ----------------------------------------------------------

def ge_upp(p: Pose, t: float):
    """Går hem: hängande huvud, släpande steg, armarna dinglar."""
    fas = TAU * t
    m = p.sk.matt
    _ben(p, fas, 17, 26, golv=10)
    if p.vy == "sida":
        p.vrid("kropp", 17 + 1.5 * math.sin(fas * 2))
        p.vrid("huvud", 27 + 3 * math.sin(fas * 2 + 0.8))
        p.vrid("hatt", 7)
        for s in "FB":
            c = math.cos(fas) * (1 if s == "F" else -1)
            p.vrid(f"arm{s}_o", -17 + 5 * c)
            p.vrid(f"arm{s}_u", -4)
    else:
        p.vrid("rot", 2.6 * math.sin(fas))
        p.lagg("huvud", 5 * (1 if p.vy == "fram" else -1), 0, 5 if p.vy == "fram" else 7)
        _armar_fria(p, fas, 8, boj=3)
    marken(p)
    del m


def _sitt(p: Pose):
    m = p.sk.matt
    if p.vy == "sida":
        for s, r in (("F", 0), ("B", -7)):
            p.vrid(f"ben{s}_o", -78 + r)
            p.vrid(f"ben{s}_u", 22 - r)
    p.v["rot"][2] = -m.hoft_y - m.bentjock * 0.55
    p.v["kjol"][0] = -40
    p.skala("kjol", 1.0, 0.62)


def sur(p: Pose, t: float):
    """Sitter på marken med armarna i kors och hattkanten över ögonen. Foten vickar."""
    _sitt(p)
    vick = max(0, math.sin(TAU * t * 3)) if t < 0.5 else 0
    p.lagg("benF_u", -10 * vick)
    suck = nyckla(t, (0, 0.0), (0.6, 0.0), (0.72, 1.0), (0.88, 0.0))
    p.vrid("kropp", 5)
    p.lagg("kropp", 0, 0, -1.5 * suck)
    p.vrid("huvud", 13 - 9 * suck)
    p.vrid("hatt", 9)
    na_rel(p, "B", 0.5, 0.34)
    na_rel(p, "F", 0.52, 0.42)


def fika(p: Pose, t: float):
    """Kafferast: sitter och dricker."""
    _sitt(p)
    drick = nyckla(t, (0, 0.0), (0.35, 0.0), (0.5, 1.0), (0.72, 1.0), (0.88, 0.0))
    p.vrid("kropp", -3 - 5 * drick)
    p.vrid("huvud", 4 - 12 * drick)
    na_rel(p, "F", 0.52 - 0.06 * drick, 0.42 - 0.56 * drick)
    rikta(p, -34 * drick)
    na_rel(p, "B", 0.42, 0.6)


def sitta(p: Pose, t: float):
    """Kafferasten har börjat men koppen har inte kommit: sitter, tittar efter pannan och trummar på knät."""
    _sitt(p)
    titt = nyckla(t, (0, 0.0), (0.2, 0.0), (0.32, 1.0), (0.6, 1.0), (0.72, 0.0))
    p.vrid("kropp", -2 + 2 * titt)
    p.vrid("huvud", 2 - 11 * titt)
    trum = max(0, math.sin(TAU * t * 6)) if t > 0.72 else 0
    na_rel(p, "F", 0.62, 0.5 - 0.09 * trum)
    na_rel(p, "B", 0.46, 0.62)


def hoppa(p: Pose, t: float):
    """Har klivit i råttfällan: tappar verktyget, hoppar på ena benet och håller om foten."""
    a = abs(math.sin(TAU * t))
    p.vrid("benB_o", -6)
    p.vrid("benB_u", 8 * (1 - a))
    p.vrid("benF_o", -82)
    p.vrid("benF_u", 96)
    marken(p, hopp=11 * a)
    p.vrid("kropp", 12 + 5 * math.sin(TAU * t))
    p.vrid("huvud", -12 + 8 * math.sin(TAU * t + 1))
    p.vrid("hatt", 9 * math.sin(TAU * t + 2))
    x, y = _fotpunkter(p, "F")[1]
    na(p, "F", x, y - 3)
    na_rel(p, "B", 0.7, 0.55)


def veva(p: Pose, t: float):
    """Drar ner katapultens arm: hugger tag högt upp och hänger sig bakåt, två tag per varv."""
    a = 0.5 - 0.5 * math.cos(TAU * t * 2)
    sta(p, 17, 4 + 13 * a)
    p.vrid("kropp", 9 - 26 * a)
    p.vrid("huvud", -7 + 9 * a)
    na_rel(p, "F", 0.82 - 0.12 * a, -0.28 + 0.55 * a)
    na_rel(p, "B", 0.88 - 0.12 * a, -0.4 + 0.55 * a)


# --- ovanpå och bakom fordon --------------------------------------------------

def _grensle(p, larvinkel=-58, knavinkel=62):
    for s in "FB":
        p.vrid(f"ben{s}_o", larvinkel)
        p.vrid(f"ben{s}_u", knavinkel)


def rida(p: Pose, t: float):
    fas = TAU * t
    _grensle(p, -52 + 4 * math.sin(fas), 58)
    p.v["rot"][2] = -p.sk.matt.hoft_y
    p.vrid("kropp", 6 + 4 * math.sin(fas))
    p.vrid("huvud", -4 - 4 * math.sin(fas + 0.6))
    p.vrid("hatt", 5 * math.sin(fas + 1.4))
    na_rel(p, "F", 0.32, 0.5)
    rikta(p, 24 + 3 * math.sin(fas))
    na_rel(p, "B", 0.68, 0.52)


def rida_still(p: Pose, t: float):
    rida(p, 0.0)
    p.vrid("huvud", 5 * math.sin(TAU * t))


def rida_sla(p: Pose, t: float):
    fram = nyckla(t, (0, 0.0), (0.3, -0.35), (0.42, -0.35), (0.58, 1.0), (0.76, 0.9), (1.0, 0.0))
    _grensle(p)
    p.v["rot"][2] = -p.sk.matt.hoft_y
    p.vrid("kropp", 8 + 16 * fram)
    p.vrid("huvud", -6 - 8 * fram)
    na_rel(p, "F", 0.32 + 0.4 * max(-0.4, fram), 0.42)
    rikta(p, 78 + 6 * fram)
    na_rel(p, "B", 0.68, 0.52)


def kora(p: Pose, t: float):
    fas = TAU * t
    _grensle(p, -76, 66)
    p.v["rot"][2] = -p.sk.matt.hoft_y
    p.vrid("kropp", 4)
    p.lagg("kropp", 0, 0, 1.2 * math.sin(fas * 2))
    p.vrid("huvud", 2 * math.sin(fas * 2 + 1))
    p.vrid("hatt", 3 * math.sin(fas * 2 + 2))
    na_rel(p, "F", 0.8, 0.26 + 0.03 * math.sin(fas))
    na_rel(p, "B", 0.76, 0.24)


def knuffa(p: Pose, t: float):
    fas = TAU * t
    _ben(p, fas, 33, 58)
    p.vrid("kropp", 27)
    p.vrid("huvud", -17 + 3 * math.sin(fas * 2))
    marken(p)
    na_rel(p, "F", 0.86, 0.12)
    na_rel(p, "B", 0.9, 0.04)


def knuffa_still(p: Pose, t: float):
    sta(p, 14, 3)
    p.vrid("kropp", 10 + 2 * math.sin(TAU * t))
    p.vrid("huvud", -6)
    na_rel(p, "F", 0.84, 0.3)
    na_rel(p, "B", 0.88, 0.22)


def heja(p: Pose, t: float):
    """Armarna i vädret: seger, eller katapulten som går av."""
    a = abs(math.sin(TAU * t))
    sta(p, 10, 6 * (1 - a))
    p.v["rot"][2] -= 7 * a
    p.vrid("kropp", -3)
    p.vrid("huvud", -8)
    na_rel(p, "F", -0.62, -0.62 - 0.2 * a)
    na_rel(p, "B", 0.78, -0.5 - 0.2 * a)


SIDA = ("sida",)


def rorelser(m: Matt) -> dict[str, Rorelse]:
    liten = m.namn == "pyssling"
    b = sum(m.ben)
    A = math.radians(40 if liten else 27)
    # Ett varv är två steg; pysslingen hoppar till lite mellan stegen
    varv = 4 * b * math.sin(A) * (1.16 if liten else 1.0)
    n = 6 if liten else 10
    ut = {}
    for h in HALL:
        ut[f"ga_{h}"] = Rorelse(ga(h), n, varv)
        ut[f"vila_{h}"] = Rorelse(vila(h), 24, fart=8)
    ut |= {
        "hugga": Rorelse(HUGG, 14, slag=9, vyer=SIDA),
        "hamra": Rorelse(HAMMARE, 9, slag=6, verktyg="hammare", vyer=SIDA),
        "hacka": Rorelse(HAMMARE, 9, slag=6, vyer=SIDA),
        "grava": Rorelse(GRAV, 16, vyer=SIDA),
        "kratta": Rorelse(KRATTA, 12, vyer=SIDA),
        "saga": Rorelse(SAGA, 8, vyer=SIDA),
        "meja": Rorelse(MEJA, 14, vyer=SIDA),
        "rora": Rorelse(rora, 12, vyer=SIDA),
        "sticka": Rorelse(sticka, 12, vyer=SIDA),
        "plocka": Rorelse(plocka, 18, vyer=SIDA),
        "fiska": Rorelse(fiska, 24, vyer=SIDA),
        "sa": Rorelse(sa, 12, vyer=SIDA),
        "mata": Rorelse(mata, 16, vyer=SIDA),
        "bjud": Rorelse(bjud, 16, vyer=SIDA),
        "stampa": Rorelse(stampa, 8, vyer=SIDA),
        "stota": Rorelse(stota, 10, om=False, humor="arg", slag=5, vyer=SIDA),
        "rafsslag": Rorelse(RAFSSLAG, 10, om=False, humor="arg", slag=6, vyer=SIDA),
        "skjut_slang": Rorelse(sikta, 14, om=False, humor="arg", verktyg="slangbella_spand", verktyg_till=8, slag=8, vyer=SIDA),
        "skjut_bossa": Rorelse(bosskott, 16, om=False, humor="arg", slag=8, vyer=SIDA),
        "kasta": Rorelse(kasta, 12, om=False, humor="arg", slag=7, tappar=7, vyer=SIDA),
        "ge_upp": Rorelse(ge_upp, 10, varv * 0.52, humor="ledsen", verktyg=""),
        "sur": Rorelse(sur, 24, humor="ledsen", verktyg="", vyer=SIDA, fart=8),
        "fika": Rorelse(fika, 24, verktyg="kopp", vyer=SIDA, fart=8),
        "sitta": Rorelse(sitta, 24, verktyg="", vyer=SIDA, fart=8),
        "hoppa": Rorelse(hoppa, 10, humor="ledsen", verktyg="", vyer=SIDA),
        "veva": Rorelse(veva, 14, vyer=SIDA),
        "rida": Rorelse(rida, 8, vyer=SIDA),
        "rida_still": Rorelse(rida_still, 12, vyer=SIDA, fart=8),
        "rida_sla": Rorelse(rida_sla, 10, om=False, humor="arg", slag=5, vyer=SIDA),
        "kora": Rorelse(kora, 8, vyer=SIDA),
        "knuffa": Rorelse(knuffa, n, varv * 0.8, vyer=SIDA),
        "knuffa_still": Rorelse(knuffa_still, 12, vyer=SIDA, fart=8),
        "heja": Rorelse(heja, 8, vyer=SIDA),
    }
    return ut
