"""
Folkets skelett och rörelser. Samma rörelser för pyssling, dräng och gubbar: allt räknas efter
figurens mått, fötterna hålls mot marken och händerna når fram till det de håller i.

Vinklar i grader, medurs på skärmen. I sidovy tittar figuren åt höger; F är sidan mot oss, B den bortre.
Framifrån är F figurens högra hand (till vänster i bild), bakifrån tvärtom.
"""
from __future__ import annotations

import math
from dataclasses import dataclass

from people.docka import Pose, Rorelse, Skelett
from people.attribut import FISKEVINKEL, NAPPVINKEL
from people.kroppsdelar import Matt

TAU = math.tau
HALL = ("fri", "axel", "hang", "hand", "stav", "fram", "bar", "ok", "vapen", "vapen_lock", "bricka", "gevar")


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


def ut_f(p: Pose) -> int:
    """Åt vilket håll i bilden F-handen är, framifrån och bakifrån."""
    return -1 if p.vy == "fram" else 1


def djup(v: float) -> float:
    """Skalan för ett skaft som pekar mot oss eller från oss: aldrig så kort att det försvinner."""
    return math.copysign(max(0.16, abs(v)), v if v else 1)


def hall_djupt(p: Pose, hx: float, hy: float, v: float, vrid: float, kna: float) -> None:
    """
    Verktyget framför kroppen, framifrån eller bakifrån. Handen räknas i armlängder från kroppens mitt och axelns höjd, och v är hur
    långt skaftet står upp i bilden (stridsrorelser.py).
    """
    u = ut_f(p)
    sta(p, 0, kna)
    p.vrid("rot", max(-9, min(9, vrid * 0.3)))
    p.vrid("huvud", -vrid * 0.2)
    p.lagg("huvud", 0, 0, (1.5 if p.vy == "fram" else -1.0) * (1 - max(0, v)))
    L = armlangd(p.sk.matt)
    y = axel(p, "F")[1]
    na(p, "F", (-u * 0.10 + hx * u) * L, y + hy * L, boj=u)
    rikta(p, vrid * u)
    p.skala("verktyg", 1, djup(v))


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


def ratt_upp(p: Pose) -> None:
    """Skölden hänger rätt upp vad armen än gör. På ett runt lock syns det inte, men på en dörr."""
    p.vrid("andra", -p.global_vridning("armB_u"))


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
            # Den som står still håller skaftet brantare och närmare kroppen, så att änden inte pekar på den som står framför.
            still = 1 - min(1, sving / 14)
            na_rel(p, "F", 0.44 - 0.12 * still, 0.24 + 0.10 * still + 0.02 * gung)
            rikta(p, -58 + 18 * still + 2.5 * gung)
            # Bladet hänger bakåt, bort från nacken. Åt andra hållet låg hackan och lien som en bindel över kinden.
            p.skala("verktyg", -1, 1)
        else:
            _armar_fria(p, fas, sving, sidor="B")
            x, y = axel(p, "F")
            na(p, "F", x - ut * 1.5, y + (0.28 + 0.02 * gung) * L, boj=ut)
            rikta(p, -ut * (15 - 2 * gung))
            # Skaftet ligger bakåt över axeln som från sidan, alltså från oss eller mot oss: huvudet på det sitter vid örat, inte över hatten
            p.skala("verktyg", 1, 0.72)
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
            na(p, "F", x - ut * 0.34 * L, y + (0.8 + 0.03 * gung) * L, boj=ut)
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
    elif hall == "bricka":
        # Brickan vågrät framför sig, med en hand i var kant
        _bar_bricka(p, 0.62, 0.52 + 0.015 * gung, 1.2 * gung)
    elif hall == "gevar":
        # Snett över bröstet, med båda händerna om stocken
        if side:
            na_rel(p, "F", 0.34, 0.56 + 0.02 * gung)
            rikta(p, 34 + 2 * gung)
            na(p, "B", *langs(p, -0.46 * L))
        else:
            x, y = axel(p, "F")
            na(p, "F", x + ut * 0.16 * L, y + (0.62 + 0.02 * gung) * L, boj=ut)
            rikta(p, ut * 34)
            na(p, "B", *langs(p, -0.5 * L), boj=-ut)
    elif hall in ("vapen", "vapen_lock"):
        # Räfsa, högaffel och lans snett framför sig, beredd
        if side:
            na_rel(p, "F", 0.32, 0.62 + 0.02 * gung)
            rikta(p, 28 + 2 * gung)
            na(p, "B", *langs(p, -0.5 * L))
        else:
            x, y = axel(p, "F")
            na(p, "F", x + ut * 0.15 * L, y + (0.55 + 0.02 * gung) * L, boj=ut)
            rikta(p, -ut * 16)
            p.skala("verktyg", 1, 0.9)
            if hall == "vapen":
                na(p, "B", *langs(p, -0.42 * L), boj=-ut)
            else:
                na(p, "B", ut * 0.02 * L, y + 0.42 * L, boj=-ut)      # skölden mitt för bröstet


def _bar_bricka(p: Pose, fx: float, fy: float, lut: float = 0.0) -> None:
    L = armlangd(p.sk.matt)
    k = 1 if p.sk.matt.namn == "pyssling" else 1.28
    ut = 1 if p.vy == "fram" else -1
    if p.vy == "sida":
        na_rel(p, "F", fx, fy)
        rikta(p, lut)
        x, y = p.punkt("verktyg", 17 * k, 2)
        na(p, "B", x, y)
        return
    y = axel(p, "F")[1] + fy * L
    halva = 19 * k
    na(p, "F", -ut * halva, y, boj=ut)
    rikta(p, lut)
    na(p, "B", ut * halva, y, boj=-ut)


@dataclass(frozen=True)
class Takt:
    """
    En gångart. steg är hur långt foten flyttas bakåt under kroppen medan den är i marken (i benlängder)
    och nere hur stor del av varvet den är det. Marken går under figuren lika fort som foten, så varvet
    är steg / nere långt. Är nere under en halv är båda fötterna i luften mellan stegen.
    """
    steg: float
    nere: float
    hopp: float         # hur högt kroppen lyfter i luften mellan stegen
    lut: float
    armar: float
    knak: float         # hur mycket benet viks när det svingas fram

    def varv(self, m: Matt) -> float:
        return self.steg * sum(m.ben) / self.nere


# Från lunk i skogen till språng på stigen. Spelet väljer den första som inte blir för snabb i takten
# (Klippdocka.Walk), så att en pyssling på en stig tar långa skutt i stället för att trippa.
TAKTER = {
    "pyssling": {"ga": Takt(1.38, 0.50, 1.5, 7, 34, 62), "lunka": Takt(1.55, 0.35, 3.5, 11, 46, 84), "spring": Takt(1.72, 0.26, 6.5, 16, 58, 100)},
    "manniska": {"ga": Takt(1.04, 0.50, 0, 4, 25, 44), "lunka": Takt(1.16, 0.37, 4, 8, 34, 72), "spring": Takt(1.30, 0.27, 7, 13, 46, 96)},
}


# Den som har gett upp släpar fötterna efter sig.
HEMVAG = {"pyssling": Takt(1.35, 0.46, 0, 0, 0, 30), "manniska": Takt(1.0, 0.46, 0, 0, 0, 24)}


def takter(m: Matt) -> dict[str, Takt]:
    return TAKTER["pyssling" if m.namn == "pyssling" else "manniska"]


def _sulan(p: Pose, sida: str) -> float:
    """Var sulans mitt är i sidled."""
    m = p.sk.matt
    return p.punkt(f"ben{sida}_u", (m.sko * 0.7 - m.bentjock * 0.55) / 2, m.ben[1])[0]


def _satt_fot(p: Pose, sida: str, x: float, kna: float) -> None:
    """Vrider låret så att sulan hamnar x från höften när knäet är böjt kna grader."""
    p.vrid(f"ben{sida}_u", kna)
    hoft = p.punkt(f"ben{sida}_o")[0]
    fram, bak = -100.0, 90.0
    for _ in range(24):
        v = (fram + bak) / 2
        p.vrid(f"ben{sida}_o", v)
        if _sulan(p, sida) - hoft > x:
            fram = v
        else:
            bak = v


def _ben_i_takt(p: Pose, t: float, k: Takt) -> list[str]:
    """
    Benen i ett varv. Foten F sätts ner när t är 0 och går sedan rakt bakåt i markens fart tills den
    lyfts. Svarar vilka fötter som är i marken.
    """
    m = p.sk.matt
    langd = sum(m.ben)
    i_marken = []
    # Den bärande foten först: den säger hur högt marken ligger under den som svingas fram
    for s, u in sorted((("F", t % 1), ("B", (t + 0.5) % 1)), key=lambda q: q[1] >= k.nere):
        nere = u < k.nere
        w = u / k.nere if nere else (u - k.nere) / (1 - k.nere)     # 0..1 genom stödet eller svingen
        lyft = 0 if nere else math.sin(math.pi * w)
        if nere:
            i_marken.append(s)
        if p.vy == "sida":
            halva = k.steg * langd / 2
            if nere:
                # Knäet ger efter när foten tar emot och sträcks i frånskjutet
                _satt_fot(p, s, halva - 2 * halva * w, 6 + 13 * math.sin(math.pi * min(1, w * 1.2)))
            else:
                # Hälen upp först, sedan knäet fram och benet ut mot nästa steg
                kna = 6 + k.knak * math.sin(math.pi * w ** 0.72)
                _satt_fot(p, s, -halva + 2 * halva * mjukt(w), kna)
                if i_marken:
                    mark = max(y for _, y in _fotpunkter(p, i_marken[0]))
                    while kna < 130 and max(y for _, y in _fotpunkter(p, s)) > mark - 0.6 - 3.0 * lyft:
                        kna += 3
                        _satt_fot(p, s, -halva + 2 * halva * mjukt(w), kna)
        else:
            # Mot eller från oss: marken rör sig uppåt eller neråt i bilden, och benet kortas och sträcks
            # med den. Så långt som i sidled räcker det inte, så foten är nere kortare.
            r = 1 if p.vy == "fram" else -1
            halva = min(k.steg * 0.5, 0.27 if m.namn == "pyssling" else 0.15)
            nara = min(1.0, halva * 2 / k.steg)
            if nere:
                q = (w - 0.5) / nara
                d = -r * halva * 2 * max(-0.5, min(0.5, q))
                upp = 0.20 * mjukt((abs(q) - 0.5) / max(0.01, 0.5 / nara - 0.5)) if abs(q) > 0.5 else 0
            else:
                d, upp = r * halva * (2 * mjukt(w) - 1), 0.20 + 0.16 * lyft
            p.skala(f"ben{s}_o", 1, 1 + d - upp)
    return i_marken


def _pa_marken(p: Pose, t: float, k: Takt) -> None:
    """Den fot som bär står på marken. I luften mellan två steg följer kroppen en båge."""
    if p.vy != "sida":
        # Kroppens höjd över marken är densamma; det är benen som når olika långt.
        p.v["rot"][2] -= k.hopp * max(0.0, math.cos(TAU * 2 * (t - (0.5 + k.nere) / 2))) * 1.0
        return

    def hojd(tid: float) -> float:
        q = Pose(p.sk, p.vy)
        nere = _ben_i_takt(q, tid, k)
        return -max(y for s in nere for _, y in _fotpunkter(q, s)) if nere else 0

    halvt = t % 0.5
    if k.nere >= 0.5 or halvt < k.nere:
        p.v["rot"][2] += hojd(halvt)
        return
    f = (halvt - k.nere) / (0.5 - k.nere)
    fran, till = hojd(k.nere - 1e-6), hojd(0.0)
    p.v["rot"][2] += fran + (till - fran) * f - k.hopp * 4 * f * (1 - f)


def ga(hall: str, takt: str = "ga"):
    def rita(p: Pose, t: float):
        m = p.sk.matt
        liten = m.namn == "pyssling"
        fas = TAU * t
        k = takter(m)[takt]
        _ben_i_takt(p, t, k)
        lut = {"bar": k.lut + (6 if liten else 1), "ok": 2}.get(hall, k.lut)
        if p.vy == "sida":
            p.vrid("kropp", lut + 1.8 * math.sin(fas * 2))
            p.vrid("huvud", -lut * 0.65 + 2.6 * math.sin(fas * 2 + 1.0))
            p.vrid("hatt", 3.0 * math.sin(fas * 2 + 2.2) - 1.5 - (lut - 6) * 0.4)
        else:
            p.vrid("rot", 2.4 * math.sin(fas) * (1 if liten else 0.6))
            p.vrid("huvud", -2.2 * math.sin(fas))
            p.vrid("hatt", 2.4 * math.sin(fas + 1.0))
        p.vrid("kjol", 3.5 * math.sin(fas + 0.5))
        _pa_marken(p, t, k)
        _hall(p, hall, fas, k.armar)
        if hall in ("vapen", "vapen_lock", "axel"):
            ratt_upp(p)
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


# Lyfts framför näsan och är sedan över axeln i nästa bildruta, både här, i klyva och i bryta: tiderna är valda så att ingen
# bildruta hamnar däremellan, där bladet låg över ansiktet.
HUGG = tvahands([
    (0.0, (0.55, 0.42, 58, 14, 10, 6)), (0.12, (0.62, 0.34, 42, 8, 8, 4)), (0.222, (0.80, -0.10, 18, 1, 5, -2)), (0.262, (0.16, -0.04, -52, -9, 3, -8)),
    (0.42, (0.10, -0.14, -66, -13, 1, -10)), (0.52, (0.08, -0.18, -74, -15, 1, -10)), (0.612, (0.14, -0.10, -60, -12, 2, -8)),
    (0.64, (0.70, 0.42, 104, 27, 19, 12)), (0.80, (0.68, 0.46, 108, 28, 20, 12)), (1.0, (0.55, 0.42, 58, 14, 10, 6))], grepp=0.45)
# Hammaren lyfts rakt upp framför näsan. Gick den bakåt låg skaftet och huvudet över ansiktet i varje slag.
HAMMARE = tvahands([
    (0.0, (0.68, 0.16, 46, 12, 9, 8)), (0.35, (0.74, -0.38, 4, 4, 6, 2)), (0.5, (0.74, -0.42, -4, 3, 6, 2)), (0.66, (0.74, 0.34, 78, 16, 11, 10)),
    (0.8, (0.74, 0.34, 74, 16, 11, 10)), (1.0, (0.68, 0.16, 46, 12, 9, 8))], grepp=None, brett=12)
GRAV = tvahands([
    (0.0, (0.52, 0.45, 160, 18, 12, 10)), (0.3, (0.56, 0.66, 164, 26, 22, 14)), (0.5, (0.62, 0.42, 128, 14, 12, 6)), (0.7, (0.60, 0.05, 78, -4, 4, -4)),
    (0.82, (0.60, 0.05, 74, -4, 4, -4)), (1.0, (0.52, 0.45, 160, 18, 12, 10))], grepp=-0.6)
KRATTA = tvahands([
    (0.0, (0.52, 0.22, 122, 16, 8, 8)), (0.45, (0.84, 0.30, 116, 27, 12, 10)), (0.55, (0.84, 0.36, 118, 27, 12, 10)), (1.0, (0.52, 0.22, 122, 16, 8, 8))], grepp=-0.55)
# Långa drag uppifrån och ner på väggen framför
MALA = tvahands([
    (0.0, (0.72, -0.50, 48, 2, 3, -10)), (0.10, (0.84, -0.46, 58, 5, 4, -8)), (0.52, (0.86, 0.34, 92, 15, 12, 8)), (0.64, (0.74, 0.36, 84, 13, 11, 8)),
    (1.0, (0.72, -0.50, 48, 2, 3, -10))], grepp=None, brett=14)
_SAGDRAG = tvahands([
    (0.0, (0.52, 0.40, 98, 18, 12, 10)), (0.5, (0.92, 0.42, 98, 27, 15, 12)), (1.0, (0.52, 0.40, 98, 18, 12, 10))], grepp=None, brett=18)


def saga(p: Pose, t: float):
    """Långa drag med bågsågen, med tänderna ner mot virket och bågen ovanför."""
    _SAGDRAG(p, t)
    p.skala("verktyg", -1, 1)


SAGBOCK = 47        # så högt över marken är plankan på tomtens sågbock, i figurens mått (sawhorse i art/kit/props.py)


def kapa(p: Pose, t: float):
    """Hantlangaren kapar virke på sågbocken: bladet tar i plankan, och den andra handen håller den. Den långe får böja sig ner."""
    a = 0.5 - 0.5 * math.cos(TAU * t)
    liten = m_liten(p)
    p.vrid("kropp", 3 + 5 * a if liten else 33 + 7 * a)
    sta(p, 17 if liten else 24, 3 if liten else 17 + 3 * a)
    p.vrid("huvud", (2 if liten else -12) - 2 * a)
    L = armlangd(p.sk.matt)
    x, _ = axel(p, "F")
    na(p, "F", x + ((0.42 if liten else 0.22) + 0.40 * a) * L, -SAGBOCK + 2 * a + (3 if liten else -1))
    rikta(p, 94)
    p.skala("verktyg", -0.62 if liten else -1, 1)          # annars går bågen upp i ansiktet på den korta
    x, _ = axel(p, "B")
    na(p, "B", x + (0.72 - 0.10 * a) * L, -SAGBOCK - 2)
    p.vrid("kjol", 5)


def meja(p: Pose, t: float):
    """
    Lien går i en båge längs marken, från höger om hen, fram och ut åt vänster, med spetsen först och eggen in mot fötterna. Från sidan är
    vänster bort från oss, alltså uppåt i bild. Låg bladet åt andra hållet gick ryggen först och spetsen in i de egna benen.
    """
    liten = m_liten(p)
    fram = nyckla(t, (0, -34), (0.12, -40), (0.50, 52), (0.60, 55), (1.0, -34))         # grader runt fötterna: 0 är rakt fram
    lyft = nyckla(t, (0, 0.0), (0.60, 0.0), (0.78, 5.0), (0.94, 0.0), (1.0, 0.0))        # tillbaka går den över stubben
    s, c = math.sin(math.radians(fram)), math.cos(math.radians(fram))
    p.vrid("kropp", 13 + 5 * c + 2 * s)
    sta(p, 17, 9 - 2 * s)
    p.vrid("huvud", 2 - 3 * s)
    p.vrid("hatt", -1.5 * s)
    ut = 55 if liten else 78
    hal = (6 + ut * c, -0.26 * ut * s - 2 - lyft)
    na_rel(p, "F", (0.38 if liten else 0.22) + 0.24 * c, 0.70 - 0.10 * s)
    hx, hy = p.punkt("verktyg")
    langt = math.hypot(hal[0] - hx, hal[1] - hy)
    rikta(p, math.degrees(math.atan2(hal[0] - hx, hy - hal[1])))
    # Hen håller längre bak på skaftet ju längre det är ner till marken: bladets häl är 46 pixlar från skaftets mitt
    skaft = max(0.84, min(langt / 46, 0.92)) if liten else 1.12
    m = p.matris("hand" if "hand" in p.b else p.b["verktyg"][0])
    dx, dy = ((hal[i] - (hx, hy)[i]) / langt * (langt - 46 * skaft) for i in (0, 1))
    p.lagg("verktyg", 0, m[0] * dx + m[1] * dy, m[2] * dx + m[3] * dy)
    p.skala("verktyg", -(0.90 - 0.20 * s), skaft)
    na(p, "B", *langs(p, min(33, (langt + (12 if liten else 16)) / skaft - 46)))
    p.vrid("kjol", 4)


# Yxan tar snett uppifrån i stammen, så att eggen och inte hammaren träffar, och sitter fast ett ögonblick.
# Den lyfts framför näsan och är sedan över axeln i nästa bildruta: däremellan låg bladet över ansiktet.
FALLA = tvahands([
    (0.0, (0.64, 0.62, 56, 18, 12, 8)), (0.14, (0.60, 0.40, 40, 10, 8, 4)), (0.265, (0.78, -0.06, 20, 2, 6, -2)), (0.33, (0.14, -0.04, -52, -8, 4, -6)),
    (0.40, (0.10, -0.12, -62, -11, 3, -8)), (0.50, (0.06, -0.16, -72, -13, 2, -8)),
    (0.64, (0.70, 0.62, 58, 23, 15, 12)), (0.86, (0.68, 0.62, 56, 21, 14, 10)), (1.0, (0.64, 0.62, 56, 18, 12, 8))], grepp=0.42, brett=20)
# Hackan lyfts framför hatten och inte över den: skaftet låg över ansiktet.
HACKA_JORD = tvahands([
    (0.0, (0.60, 0.50, 128, 20, 12, 10)), (0.22, (0.62, 0.20, 70, 9, 7, 3)), (0.45, (0.80, -0.16, 22, 0, 4, -4)), (0.62, (0.70, 0.52, 134, 28, 18, 14)),
    (0.80, (0.52, 0.56, 142, 24, 18, 12)), (1.0, (0.60, 0.50, 128, 20, 12, 10))], grepp=0.6, brett=18)


def bryta(p: Pose, t: float):
    """Sticker in spettet under stenen och hänger på två gånger, och byter sedan till hackan för ett slag."""
    if t >= BRYT_TILL:
        HUGG(p, (t - BRYT_TILL) / (1 - BRYT_TILL))
        return
    u = t / BRYT_TILL
    a = nyckla(u, (0, 0.0), (0.12, 0.0), (0.32, 1.0), (0.42, 0.9), (0.52, 0.15), (0.72, 1.15), (0.86, 1.1), (1.0, 0.0))
    # Den långe håller spettet lägre, annars går det genom ansiktet innan han har hängt på
    ner, brant = (0, 0) if m_liten(p) else (0.24 * (1 - 0.6 * a), 5 + 12 * a)
    tvahands([(0, (0.62 - 0.16 * a + 0.4 * ner, 0.24 + 0.34 * a + ner, 126 + brant - 17 * a, 14 + 12 * a, 8 + 16 * a, -6 + 10 * a))], grepp=0.42, brett=20)(p, 0)


BRYT_TILL = 0.58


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
    """Metar: flötet guppar, och en gång per varv nyper det till."""
    nyp = nyckla(t, (0, 0.0), (0.62, 0.0), (0.68, 1.0), (0.74, 0.2), (0.80, 0.8), (0.90, 0.0))
    andas = math.sin(TAU * t)
    sta(p, 8, 4 + nyp)
    p.vrid("kropp", 5 + 3 * nyp)
    p.vrid("huvud", 6 + 4 * nyp + andas)
    na_rel(p, "F", 0.55, 0.45 + 0.03 * andas)
    rikta(p, FISKEVINKEL + 1.2 * andas + 3 * nyp)
    na(p, "B", *langs(p, 0.42 * armlangd(p.sk.matt)))


NAPP_BILDER = 28


def napp(p: Pose, t: float):
    """Drar upp fisken och håller upp den så att den sprattlar."""
    # Längre än simuleringen väntar: fisken ska hänga kvar tills hen går, inte försvinna strax innan
    t = min(1.0, t * NAPP_BILDER / 18)
    upp = nyckla(t, (0, 0.0), (0.22, 1.1), (0.34, 1.0), (1.0, 1.0))
    sprattel = math.sin(TAU * t * 5) * max(0.0, 1 - t)
    sta(p, 14, 6)
    p.vrid("kropp", 6 - 16 * upp)
    p.vrid("huvud", 2 - 8 * upp)
    na_rel(p, "F", 0.55, 0.45 - 0.42 * upp)
    rikta(p, FISKEVINKEL + (NAPPVINKEL - FISKEVINKEL) * upp + 4 * sprattel)
    na(p, "B", *langs(p, 0.42 * armlangd(p.sk.matt)))


def sa(p: Pose, t: float):
    """Sår: handen i skäppan och ut i en båge."""
    a = nyckla(t, (0, 0.0), (0.2, 0.0), (0.5, 1.0), (0.68, 1.0), (1.0, 0.0))
    sta(p, 10, 3)
    p.vrid("kropp", 3 + 6 * a)
    p.vrid("huvud", 5 - 5 * a)
    na_rel(p, "F", 0.42 + 0.52 * a, 0.36 - 0.28 * a)
    na_rel(p, "B", 0.42, 0.42)
    rikta(p, 0, "andra")


def satta(p: Pose, t: float):
    """Sätter potatis: en i taget ur skäppan, ner i fåran."""
    ner = nyckla(t, (0, 0.0), (0.15, 0.0), (0.42, 1.0), (0.6, 1.0), (0.85, 0.0), (1.0, 0.0))
    sta(p, 14, 6 + 22 * ner)
    p.vrid("kropp", 8 + 40 * ner)
    p.vrid("huvud", 2 - 12 * ner)
    x, y = axel(p, "F")
    L = armlangd(p.sk.matt)
    na(p, "F", x + (0.44 + 0.2 * ner) * L, y + (0.38 + 0.58 * ner) * L)
    na_rel(p, "B", 0.34, 0.5)
    rikta(p, 0, "andra")


def skaka(p: Pose, t: float):
    """Tar tag om stammen och ruskar, så att det ramlar ner."""
    a = math.sin(TAU * t)
    sta(p, 20, 9 + 3 * a)
    p.vrid("kropp", 14 + 9 * a)
    p.vrid("huvud", -12 - 4 * a)
    p.vrid("hatt", 5 * math.sin(TAU * t + 2))
    na_rel(p, "F", 0.86, -0.02)
    na_rel(p, "B", 0.9, -0.16)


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


def bjud_bricka(p: Pose, t: float):
    """Kaffepigan niger och håller fram brickan. Inget spills."""
    a = nyckla(t, (0, 0.0), (0.3, 1.0), (0.7, 1.0), (1.0, 0.0))
    sta(p, 3 + 9 * a, 3 + 17 * a)
    p.vrid("kropp", 3 + 7 * a)
    p.vrid("huvud", 9 * a + 2 * math.sin(TAU * t * 2))
    p.vrid("kjol", -3 * a)
    _bar_bricka(p, 0.62 + 0.16 * a, 0.52 - 0.12 * a)


def bjud_panna(p: Pose, t: float):
    """Kaffepysslingen bugar, och kaffet rinner ur pipan över hans eget huvud ner i koppen."""
    a = nyckla(t, (0, 0.0), (0.32, 1.0), (0.74, 1.0), (1.0, 0.0))
    sta(p, 10, 4 + 12 * a)
    p.vrid("kropp", 9 + 33 * a)
    p.vrid("huvud", -5 - 14 * a)
    p.vrid("hatt", 4 * a)
    na_rel(p, "F", 0.55 + 0.42 * a, 0.42 - 0.2 * a)
    rikta(p, 0)
    na_rel(p, "B", 0.4, 0.2)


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


def stodja(p: Pose, t: float):
    """
    Väntar på virke: bladet i backen, händerna på varandra på skaftet och vikten på ena benet. Spaden står still, och
    det är hen som andas, suckar och tittar efter bäraren en gång per varv.
    """
    m = p.sk.matt
    liten = m_liten(p)
    andas = 0.5 - 0.5 * math.cos(TAU * t * 2)
    titt = nyckla(t, (0.0, 0.0), (0.28, 0.0), (0.38, 1.0), (0.6, 1.0), (0.72, 0.0), (1.0, 0.0))
    # Händernas plats, och hur långt ner på spaden de håller: drängen i handtaget, pysslingen mitt på skaftet för han är kortare än så.
    x, topp, ner = (31, 50, -1) if liten else (32, 81, 27)
    sta(p, 6)
    p.lagg("benF_o", -10)
    p.lagg("benF_u", 18)
    marken(p)
    p.vrid("kropp", (7 if liten else 11) - 1.5 * andas)
    p.vrid("huvud", -5 - 9 * titt)
    p.vrid("hatt", -2 * titt)
    p.lagg("kropp", 0, 0, 1.0 * andas)
    na(p, "F", x, -topp)
    na(p, "B", x + 1, -topp - 3)
    # Verktyget flyttas så långt längs skaftet, räknat i handens rum.
    rikta(p, 176)
    g = math.radians(p.global_vridning("armF_u"))
    p.lagg("verktyg", 0, ner * math.sin(g), ner * math.cos(g))


def m_liten(p):
    return p.sk.matt.namn == "pyssling"


# --- skytte -------------------------------------------------------------------

def sikta(p: Pose, t: float):
    """Slangbellan: spänner, siktar, släpper vid 0,6."""
    spann = nyckla(t, (0, 0.2), (0.35, 1.0), (0.58, 1.0), (0.62, 0.0), (0.8, 0.0), (1.0, 0.2))
    if p.vy != "sida":
        # Rakt mot oss eller från oss: klykan mitt för bröstet, och handen med stenen upp till kinden
        u, k = ut_f(p), 1 if m_liten(p) else 1.28
        hall_djupt(p, *((0.16, 0.30) if p.vy == "fram" else (0.50, 0.04)), 1, 6, 5)
        p.skala("verktyg", u * 0.55, 1)         # gummibandet går från klykan till kinden på andra sidan
        hx, hy = p.punkt("verktyg", 0, -13 if m_liten(p) else -16)
        na(p, "B", hx - u * 0.55 * (30 * spann + 6 * (1 - spann)) * k, hy + 1, boj=u)
        return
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


def _skjut_djupt(p: Pose, upp: float, rekyl: float, grepp: float) -> None:
    """Bössan eller klykan läggs an mot oss eller från oss. Framifrån ser man in i pipan, bakifrån pekar den upp i bilden förbi axeln."""
    fram = p.vy == "fram"
    if fram:
        hall_djupt(p, 0.24 - 0.04 * upp, 0.46 - 0.24 * upp - 0.10 * rekyl, 0.86 - 1.34 * upp, 24 - 18 * upp, 6 + 4 * rekyl)
    else:
        hall_djupt(p, 0.34 + 0.12 * upp, 0.46 - 0.50 * upp + 0.10 * rekyl, 0.86 - 0.06 * upp + 0.1 * rekyl, 24 - 10 * upp, 6 + 4 * rekyl)
    p.lagg("huvud", 0, 0, (-2.5 if fram else 2.0) * rekyl)
    p.vrid("hatt", -5 * rekyl)
    na(p, "B", *langs(p, -grepp * armlangd(p.sk.matt)), boj=ut_f(p))


def klyka(p: Pose, t: float):
    """Gummibandets uppfinning: laddar, lägger an, klämmer på klädnypan vid 0,6 och får stocken i axeln."""
    upp = nyckla(t, (0, 0.0), (0.12, 0.0), (0.38, 1.0), (0.82, 1.0), (1.0, 0.0))
    rekyl = nyckla(t, (0, 0.0), (0.58, 0.0), (0.66, 1.0), (0.86, 0.0), (1.0, 0.0))
    if p.vy != "sida":
        _skjut_djupt(p, upp, rekyl, 0.46)
        return
    sta(p, 17, 6 + 4 * rekyl)
    p.vrid("kropp", 2 + 5 * upp - 15 * rekyl)
    p.vrid("huvud", 7 * upp + 5 * rekyl)
    p.vrid("hatt", -10 * rekyl)
    L = armlangd(p.sk.matt)
    na_rel(p, "F", 0.34 + 0.34 * upp - 0.2 * rekyl, 0.56 - 0.50 * upp)
    rikta(p, 34 + 54 * upp - 18 * rekyl)
    na(p, "B", *langs(p, -0.46 * L))


def bosskott(p: Pose, t: float):
    """Salthagelbössan: upp till axeln, smäll vid 0,5, rekyl."""
    upp = nyckla(t, (0, 0.35), (0.25, 1.0), (0.8, 1.0), (1.0, 0.35))
    rekyl = nyckla(t, (0, 0.0), (0.49, 0.0), (0.56, 1.0), (0.8, 0.0), (1.0, 0.0))
    if p.vy != "sida":
        _skjut_djupt(p, upp, rekyl, 0.55)
        return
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
    _ben_i_takt(p, t, HEMVAG["pyssling" if m.namn == "pyssling" else "manniska"])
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
    if p.vy == "sida":
        marken(p)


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


def roka(p: Pose, t: float):
    """Drängen har stannat mitt på stigen. Ena handen i sidan, pipan i den andra, blicken mot horisonten."""
    sta(p, 6)
    bloss = nyckla(t, (0, 1.0), (0.22, 1.0), (0.34, 0.0), (0.72, 0.0), (0.86, 1.0), (1, 1.0))
    p.vrid("kropp", -4 - 2 * bloss)
    p.vrid("huvud", -5 + 7 * bloss)
    # Skaftets ände ska nå mungipan, och handen håller om pipans huvud.
    m = p.sk.matt
    x, y = p.punkt("huvud", m.huvud[0] - m.hals[0] + 13 * m.r / 17, m.huvud[1] - m.hals[1] + 11 * m.r / 17)
    x, y = x + 17, y + 17
    ax, ay = axel(p, "F")
    L = armlangd(p.sk.matt)
    na(p, "F", ax + 0.5 * L + (x - ax - 0.5 * L) * bloss, ay + 0.22 * L + (y - ay - 0.22 * L) * bloss)
    rikta(p, 8 * (1 - bloss))
    na_rel(p, "B", 0.12, 0.62)


def pa_led(p: Pose, t: float):
    """Skolklockan har ringt: hälarna ihop, hakan upp, ena armen längs byxsömmen och redskapet rakt upp. Bara ögonen får röra sig."""
    sta(p, 1.5)
    darr = math.sin(TAU * t * 6) * 0.5
    snegla = nyckla(t, (0, 0.0), (0.45, 0.0), (0.55, 1.0), (0.75, 1.0), (0.85, 0.0))
    p.vrid("kropp", -4 + 0.4 * darr)
    p.vrid("huvud", -7 + 0.6 * darr + 9 * snegla)
    na_rel(p, "B", 0.03, 0.97)
    na_rel(p, "F", 0.74, 0.40)      # så långt fram att räfsan inte skymmer ansiktet
    rikta(p, 0)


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


def rida_storma(p: Pose, t: float):
    """I full galopp: lansen fälld, kroppen framåt över suggans nacke."""
    fas = TAU * t
    _grensle(p, -60 + 5 * math.sin(fas), 74)
    p.v["rot"][2] = -p.sk.matt.hoft_y - 3 * abs(math.sin(fas))
    p.vrid("kropp", 27 + 4 * math.sin(fas))
    p.vrid("huvud", -20 - 4 * math.sin(fas + 0.6))
    p.vrid("hatt", -9 + 5 * math.sin(fas + 1.4))
    na_rel(p, "F", 0.4, 0.44)
    rikta(p, 85 + 3 * math.sin(fas))
    na_rel(p, "B", 0.7, 0.44)


def rida_sla(p: Pose, t: float):
    fram = nyckla(t, (0, 0.0), (0.3, -0.35), (0.42, -0.35), (0.58, 1.0), (0.76, 0.9), (1.0, 0.0))
    _grensle(p)
    p.v["rot"][2] = -p.sk.matt.hoft_y
    p.vrid("kropp", 8 + 16 * fram)
    p.vrid("huvud", -6 - 8 * fram)
    na_rel(p, "F", 0.32 + 0.4 * max(-0.4, fram), 0.42)
    rikta(p, 78 + 6 * fram)
    na_rel(p, "B", 0.68, 0.52)


def rida_falld(p: Pose, t: float):
    """Mellan stötarna: lansen fälld mot den hen slåss med, och kroppen gungar med suggan."""
    g = math.sin(TAU * t * 2)
    rida_sla(p, 0.0)
    p.lagg("kropp", 1.5 * g)
    na_rel(p, "F", 0.3 + 0.03 * g, 0.42)
    rikta(p, 78 + 2.5 * g)
    na_rel(p, "B", 0.68, 0.52)


def rida_vaken(p: Pose, t: float):
    """Fienden är nära nog att storma: lansen halvvägs ner, kortare tyglar och kroppen lite fram. Suggan krafsar under hen."""
    g = math.sin(TAU * t * 2)
    rida(p, 0.0)
    p.vrid("kropp", 11 + g)
    p.vrid("huvud", -8 - g)
    na_rel(p, "F", 0.34, 0.46 + 0.02 * g)
    rikta(p, 50 + 1.5 * g)
    na_rel(p, "B", 0.6, 0.44)


def rida_locka(p: Pose, t: float):
    """På Rosas rygg, med hötappen på metspöet framför mulen."""
    fas = TAU * t
    _grensle(p, -64, 70)
    p.v["rot"][2] = -p.sk.matt.hoft_y
    p.vrid("kropp", 5 + 2 * math.sin(fas))
    p.vrid("huvud", -3 - 3 * math.sin(fas + 0.6))
    p.vrid("hatt", 3 * math.sin(fas + 1.4))
    na_rel(p, "F", 0.62, 0.3)
    rikta(p, 68 + 1.5 * math.sin(fas))
    na(p, "B", *langs(p, -0.36 * armlangd(p.sk.matt)))


def _pedal(p: Pose, sida: str, x: float, y: float) -> None:
    """Foten på trampan: som na, men för benet, med knäet framåt."""
    m = p.sk.matt
    a, b = m.ben[0], m.ben[1] - 3
    o, u = f"ben{sida}_o", f"ben{sida}_u"
    p.vrid(o, 0)
    p.vrid(u, 0)
    sx, sy = p.punkt(o)
    d = max(abs(a - b) + 0.5, min(a + b - 0.05, math.hypot(x - sx, y - sy)))
    phi = math.degrees(math.atan2(-(x - sx), y - sy))
    al = math.degrees(math.acos(max(-1, min(1, (a * a + d * d - b * b) / (2 * a * d)))))
    be = math.degrees(math.acos(max(-1, min(1, (b * b + d * d - a * a) / (2 * b * d)))))
    p.vrid(o, phi - al)
    p.vrid(u, al + be)


def cykla(lut: float, trampar: bool, falld: bool = False, stoter: bool = False, hog: bool = False):
    """
    På prästens cykel. Höften är på sadeln, i (0, 0). Vevpartiet sitter 14 fram och 50 ner, och styret 40 fram och 8
    upp (se cykel i armedjur.py). falld: räfsan under armen, rakt fram, och bara ena handen på styret.
    hog: ena foten på en trampa som står högt, färdig att trampa till.
    """
    from people.pa_cykeln import HOG, stot

    def rita(p: Pose, t: float):
        m = p.sk.matt
        p.v["rot"][2] = -m.hoft_y
        fas = TAU * t if trampar else HOG if hog else math.pi / 2
        for s, f in (("F", fas), ("B", fas + math.pi)):
            _pedal(p, s, 14 + 9.6 * math.sin(f) - 5, 50 - 9.6 * math.cos(f))
        a = stot(t) if stoter else 0
        p.vrid("kropp", lut + 1.6 * math.sin(fas * 2) * trampar + 7 * a)
        p.vrid("huvud", -lut * 0.7 - 5 * a + (6 * nyckla(t, (0, 0), (0.3, 0), (0.4, 1), (0.6, 1), (0.7, 0)) if not trampar and not stoter and not falld else 0))
        p.vrid("hatt", (-5 if lut > 20 else 0) + 2 * math.sin(fas * 2 + 1))
        if falld:
            na_rel(p, "F", 0.34 + 0.42 * a, 0.5 - 0.12 * a)
            rikta(p, 86 + 1.5 * math.sin(fas * 2) * trampar + 3 * a)
        else:
            na(p, "F", 37, -11)
        na(p, "B", 41, -11)
    return rita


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


def knuffa_spjarn(p: Pose, t: float):
    """Tar spjärn mot handtaget med hela tyngden, så att vagnen står kvar när någon kommer springande: ena benet långt bak."""
    g = math.sin(TAU * t * 2)
    p.vrid("benF_o", -34)
    p.vrid("benF_u", 46)
    p.vrid("benB_o", 40)
    p.vrid("benB_u", 6)
    p.vrid("kropp", 33 + 1.5 * g)
    p.vrid("huvud", -24 - 1.5 * g)
    marken(p)
    na_rel(p, "F", 0.8, 0.02)
    na_rel(p, "B", 0.84, -0.06)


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
    """Allt folket kan: det som står här, närstriden (stridsrorelser.py), dess egna rörelser (konster.py), arbetet vid husens redskap (arbete.py) och småsakerna i väntan (gester.py)."""
    from people import arbete, gubbarna, pa_cykeln
    from people.gester import gester
    from people.konster import konster
    from people.pa_ekipage import koppla
    from people.pa_ekipage_egna import rorelser as pa_ekipage_egna
    from people.stridsrorelser import strid
    liten = m.namn == "pyssling"
    b = sum(m.ben)
    A = math.radians(40 if liten else 27)
    varv = 4 * b * math.sin(A) * (1.16 if liten else 1.0)
    n = 6 if liten else 10
    ut = {}
    for h in HALL:
        for namn, takt in takter(m).items():
            ut[f"{namn}_{h}"] = Rorelse(ga(h, namn), 12, takt.varv(m))
        if h != "vapen_lock":           # står som de andra, med skaftet i backen
            ut[f"vila_{h}"] = Rorelse(vila(h), 24, fart=8)
    ut |= {
        "hugga": Rorelse(HUGG, 14, slag=9, vyer=SIDA),
        "hamra": Rorelse(HAMMARE, 9, slag=6, verktyg="hammare", vyer=SIDA),
        "mala": Rorelse(MALA, 16, verktyg="pensel", vyer=SIDA),
        "hacka": Rorelse(HAMMARE, 9, slag=6, vyer=SIDA),
        "grava": Rorelse(GRAV, 16, vyer=SIDA),
        "kratta": Rorelse(KRATTA, 12, vyer=SIDA),
        "saga": Rorelse(saga, 8, vyer=SIDA),
        "meja": Rorelse(meja, 14, slag=6, vyer=SIDA),
        "rora": Rorelse(rora, 12, vyer=SIDA),
        "sticka": Rorelse(sticka, 12, vyer=SIDA),
        "plocka": Rorelse(plocka, 18, vyer=SIDA),
        "fiska": Rorelse(fiska, 36, vyer=SIDA, verktyg="metspo_ute" if liten else "metspo_ute_lang"),
        "napp": Rorelse(napp, NAPP_BILDER, om=False, vyer=SIDA, verktyg="metspo_fisk"),
        "sa": Rorelse(sa, 12, slag=5, vyer=SIDA, verktyg="", andra="skoppa"),
        "satta": Rorelse(satta, 16, slag=8, vyer=SIDA, verktyg="", andra="skoppa"),
        "falla": Rorelse(FALLA, 15, slag=10, vyer=SIDA),
        "bryta": Rorelse(bryta, 36, slag=31, vyer=SIDA, verktyg="spett", verktyg_till=round(36 * BRYT_TILL)),
        "hacka_jord": Rorelse(HACKA_JORD, 15, slag=10, vyer=SIDA),
        "skorda": Rorelse(meja, 14, slag=6, vyer=SIDA, verktyg="lie"),
        "skaka": Rorelse(skaka, 6, slag=2, vyer=SIDA, verktyg=""),
        "mata": Rorelse(mata, 16, vyer=SIDA),
        "bjud": Rorelse(bjud, 16, vyer=SIDA),
        "bjud_bricka": Rorelse(bjud_bricka, 18, vyer=SIDA, hallen=("bricka",)),
        "stampa": Rorelse(stampa, 8, vyer=SIDA),
        "skjut_slang": Rorelse(sikta, 14, om=False, humor="arg", verktyg="slangbella_spand", verktyg_till=8, slag=8),
        "skjut_bossa": Rorelse(bosskott, 16, om=False, humor="arg", slag=8),
        "kasta": Rorelse(kasta, 12, om=False, humor="arg", slag=7, tappar=7, vyer=SIDA),
        "ge_upp": Rorelse(ge_upp, 12, HEMVAG["pyssling" if liten else "manniska"].varv(m), humor="ledsen", verktyg=""),
        "sur": Rorelse(sur, 24, humor="ledsen", verktyg="", vyer=SIDA, fart=8),
        "fika": Rorelse(fika, 24, verktyg="kopp", andra="", vyer=SIDA, fart=8),
        "roka": Rorelse(roka, 36, verktyg="pipa", vyer=SIDA, fart=8),
        "pa_led": Rorelse(pa_led, 24, vyer=SIDA, fart=8),
        "sitta": Rorelse(sitta, 24, verktyg="", andra="", vyer=SIDA, fart=8),
        "hoppa": Rorelse(hoppa, 10, humor="ledsen", verktyg="", vyer=SIDA),
        "veva": Rorelse(veva, 14, vyer=SIDA),
        "rida": Rorelse(rida, 8, vyer=SIDA),
        "rida_still": Rorelse(rida_still, 12, vyer=SIDA, fart=8),
        "rida_storma": Rorelse(rida_storma, 8, vyer=SIDA),
        "rida_falld": Rorelse(rida_falld, 24, humor="arg", vyer=SIDA),
        "rida_vaken": Rorelse(rida_vaken, 48, vyer=SIDA),
        "rida_sla": Rorelse(rida_sla, 10, om=False, humor="arg", slag=5, vyer=SIDA),
        "kora": Rorelse(kora, 8, vyer=SIDA),
        "knuffa": Rorelse(knuffa, n, varv * 0.8, vyer=SIDA),
        "knuffa_still": Rorelse(knuffa_still, 12, vyer=SIDA, fart=8),
        "knuffa_spjarn": Rorelse(knuffa_spjarn, 16, humor="arg", vyer=SIDA),
        "heja": Rorelse(heja, 8, vyer=SIDA),
    }
    if m.typ in ("manniska", "p_rund"):     # hantlangarnas kroppar
        ut["stodja"] = Rorelse(stodja, 36, vyer=SIDA, fart=8)
        ut["kapa"] = Rorelse(kapa, 8, verktyg="bagsag", vyer=SIDA)      # de bär på en spade annars
    if m.typ == "pojke":        # från höskrindans lass, åt det håll skrindan står
        ut["skjut_lass"] = Rorelse(sikta, 14, om=False, humor="arg", verktyg="slangbella_spand", verktyg_till=8, slag=8)
    if m.typ in ("pojke", "manniska"):
        ut |= pa_cykeln.rorelser()
    if m.typ == "p_liten":
        ut["rida_locka"] = Rorelse(rida_locka, 12, vyer=SIDA)
        ut["bjud_panna"] = Rorelse(bjud_panna, 18, vyer=SIDA, verktyg="kopp")
    if liten:
        ut["skjut_klyka"] = Rorelse(klyka, 14, om=False, humor="arg", verktyg="armborst_spand", verktyg_till=8, slag=8, hallen=("gevar",))
    koppla(ut)
    ut |= arbete.rorelser(m)
    return ut | strid(m) | konster(m) | pa_ekipage_egna(m) | gester() | gubbarna.rorelser(m)
