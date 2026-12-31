"""
Folkets skelett och rörelser snett framifrån och snett bakifrån (f45 och b45).

Ingen rörelse animeras om. Varje rörelse finns redan från sidan, där man ser hur långt fram och hur högt varje led är, och
framifrån, där man ser hur långt ut åt sidan. Tillsammans är det var leden är i rummet, och den punkten ritas snett. Armarna
får sin armbåge räknad i rummet, så att de är lika långa åt alla håll, och den andra handen håller om skaftet där den håller
från sidan.

Kroppen, ansiktena och skorna i de här vyerna ritas av halvkropp.py. Hattarna och det folk bär står med sina andra vyer.
"""
from __future__ import annotations

import math

from people.docka import Pose, Rorelse
from people.kroppsdelar import Matt
from people.vinklar import AXEL, C, HOFT, KNA, MARK, SAK, SNETT, bild


def ben(m: Matt, vy: str) -> dict:
    """Viloläget. Lederna i armar och ben sitter inte i varandra: rörelsen säger var var och en är."""
    h, k0 = m.fall - m.topp, m.hoft_y

    def pa(fram, hoger, y, lut=0.0):
        x, y = bild(vy, fram, hoger, y, lut)
        return "kropp", x, y - k0
    b = {"rot": (None, 0, 0), "kjol": ("rot", 0, k0), "kropp": ("rot", 0, k0)}
    for s, d in (("B", -1), ("F", 1)):
        x, y = bild(vy, 0, d * m.ben_dx_fram, k0, HOFT)
        b[f"ben{s}_o"], b[f"ben{s}_u"] = ("rot", x, y), ("rot", x, y + m.ben[0])
        _, x, y = pa(m.axel[0], d * m.axel_dx, m.axel[1], AXEL)
        b[f"arm{s}_o"], b[f"arm{s}_u"] = ("kropp", x, y), ("kropp", x, y + m.arm[0])
        b["verktyg" if s == "F" else "andra"] = ("kropp", x, y + sum(m.arm))
    b["rygg"] = pa(-m.bak * 0.92, 0, m.topp + h * 0.42, SAK)
    b["over"] = pa(0, 0, m.topp + 1)
    b["huvud"] = pa(m.hals[0], 0, m.hals[1])
    b["hatt"] = ("huvud", C * (m.huvud[0] - m.hals[0]), m.huvud[1] - m.hals[1])
    b["vara"] = ("rygg", C * -15, 14 if vy == "f45" else 19) if m.namn == "pyssling" else pa(-14, m.axelbredd * 0.8, m.topp + 5)
    b["medalj"] = pa(m.fram * 0.7, 0, m.topp + h * 0.36)
    b["vimpel"] = pa(-m.bak * 0.7, 0, m.topp + 8)
    return b


# ---------------------------------------------------------------------------
# Vad som ligger framför vad. Det beror på vad händerna gör.

BENEN = ["benB_o", "benB_u", "benF_o", "benF_u"]
KROPPEN = ["kjol", "kropp", "hals", "rem", "medalj"]
BAKTILL = ["mes", "rygg", "vara"]
STANG = ["vimpelstang", "vimpel"]
HUVUD = ["huvud", "hatt"]

ORDNING = {
    "f45": {
        # B-handen vid sidan, bakom kroppen
        "": [*STANG, "armB_o", "armB_u", *BAKTILL, *BENEN, *KROPPEN, *HUVUD, "andra", "over", "verktyg", "armF_o", "armF_u"],
        # B-handen framför bröstet: om skaftet, i remmen eller bakom locket
        "framme": [*STANG, "armB_o", *BAKTILL, *BENEN, *KROPPEN, "armB_u", *HUVUD, "andra", "over", "verktyg", "armF_o", "armF_u"],
        "hang": [*STANG, "armB_o", "armB_u", "andra", *BAKTILL, *BENEN, *KROPPEN, *HUVUD, "over", "verktyg", "armF_o", "armF_u"],
    },
    "b45": {
        "": ["andra", "verktyg", "armB_o", "armB_u", *BENEN, *KROPPEN, *HUVUD, "armF_o", "armF_u", "over", *BAKTILL, *STANG],
        # Båda händerna framför bröstet, alltså bakom kroppen
        "framme": ["andra", "verktyg", "armB_o", "armB_u", "armF_u", *BENEN, *KROPPEN, *HUVUD, "armF_o", "over", *BAKTILL, *STANG],
        "hang": ["andra", "armB_o", "armB_u", *BENEN, *KROPPEN, *HUVUD, "verktyg", "armF_o", "armF_u", "over", *BAKTILL, *STANG],
        # Skaftet vilar på axeln och pekar mot oss
        "axel": ["andra", "armB_o", "armB_u", "armF_u", *BENEN, *KROPPEN, "armF_o", *HUVUD, "verktyg", "over", *BAKTILL, *STANG],
    },
}

FRAMME = ("bar", "vapen", "bricka", "gevar", "fram", "hand", "stav", "beredd", "parera", "storma", "rafsslag", "stota", "skjut", "rida", "kora", "cykla", "knuffa", "slanga")


def ordning(namn: str, hall: str, vy: str) -> list:
    takt = namn.partition("_")[0]
    slag = "axel" if hall == "axel" else "hang" if hall == "hang" else "framme" if hall in FRAMME or takt in FRAMME else ""
    return ORDNING[vy].get(slag) or ORDNING[vy][""]


# ---------------------------------------------------------------------------
# Punkter i rummet: (framåt, åt höger, höjd)


def _plus(a, b, k=1.0):
    return tuple(x + y * k for x, y in zip(a, b))


def _minus(a, b):
    return tuple(x - y for x, y in zip(a, b))


def _langd(a):
    return math.sqrt(sum(x * x for x in a))


def _armbage(axel, hand, tips, over, under):
    """Armbågen: så långt från axeln och handen som armen är lång, och så nära tipset det går. Svarar också var handen hamnar."""
    d = _minus(hand, axel)
    n = _langd(d) or 1e-6
    langst = (over + under) * 1.04
    if n > langst:
        hand, n = _plus(axel, d, langst / n), langst
        d = _minus(hand, axel)
    e = tuple(x / n for x in d)
    langs = max(-over, min(over, (over * over - under * under + n * n) / (2 * n)))
    r = math.sqrt(max(0.0, over * over - langs * langs))
    mitt = _plus(axel, e, langs)
    ut = _minus(tips, mitt)
    ut = _plus(ut, e, -sum(x * y for x, y in zip(ut, e)))
    u = _langd(ut)
    if u < 1e-3:
        ut, u = (0.0, 0.0, 1.0), 1.0
    return _plus(mitt, ut, r / u), hand


# ---------------------------------------------------------------------------
# Rörelserna


def _satt(p: Pose, ben: str, x: float, y: float, rot: float, sx: float = 1, sy: float = 1) -> None:
    """Ställer benet i figurens rum. Föräldern får vara vriden men inte skalad."""
    forr, x0, y0 = p.b[ben]
    a, b, c, d, tx, ty = p.matris(forr)
    dx, dy = x - tx, y - ty
    p.v[ben] = [rot - p.global_vridning(forr), a * dx + b * dy - x0, c * dx + d * dy - y0, sx, sy]


def _lem(p: Pose, ben: str, a, b, langd: float) -> None:
    """En arm- eller bendel från a till b i bilden. Den som pekar mot oss blir kortare."""
    dx, dy = b[0] - a[0], b[1] - a[1]
    _satt(p, ben, *a, math.degrees(math.atan2(-dx, dy)), 1, min(1.12, max(0.4, math.hypot(dx, dy) / langd)))


def _riktning(q: Pose, ben: str):
    """Åt vilket håll skaftet pekar i bilden, och hur långt det syns."""
    a, b, c, d, *_ = q.matris(ben)
    return -c, -d


# Skaftet lutar lite åt sidan i de här greppen, så att huvudet på det inte hamnar mitt för ansiktet. (f45, b45), åt figurens högra sida.
LUTAR = {"vapen": (-0.34, 0.12), "axel": (0.10, 0.10)}


BREDVID = ("hand", "stav")


def _handens_plats(m: Matt, hall: str, s: str, vy: str) -> float | None:
    """Hur långt ut från kroppens mitt handen är, åt sin egen sida. None: som framifrån."""
    if hall == "bar" and m.namn == "pyssling":
        return m.axelbredd * 0.5            # i remmarna
    if hall == "vapen":
        return 7 if s == "F" else -3 if vy == "f45" else -9        # båda om samma skaft
    if hall == "axel" and s == "F":
        return m.axel_dx * 0.75
    if hall in ("fri", "axel"):
        return m.axel_dx + 1.5
    return None


# Det man sitter på och drar är ritat som det ligger på marken, som syns snett uppifrån (modell.py), och är därför mer vridet i bild än
# kroppen. Händerna och fötterna följer styret, ratten och pedalerna: så mycket kortare framåt, bredare åt sidan och
# längre ner i bild, det som ligger framför.
PA_EKIPAGE = ("cykla", "kora", "knuffa")
EKIPAGET = (0.55, 1.3, 0.25)


def ur_sidan(rita, m: Matt, hall: str, gar: bool, lock: bool = False, ekipage: bool = False, utat: bool = False, rider: bool = False, inat: float | None = None):
    """
    Rörelsen snett. Hur långt fram och hur högt tas från sidovyn, hur långt ut åt sidan framifrån. gar: benen går, och då
    räknas de bara från sidan (framifrån vaggar figuren). ekipage: håller i något som vrids mer än hen själv.
    lock: B-handen bär en sköld och håller aldrig om skaftet. utat: armarna är sträckta åt var sitt håll, i sidovyn framåt och bakåt.
    rider: den resta lansen lutar ut från ryttaren, som framifrån. Annars står den mitt i ansiktet.
    """
    def snett(p: Pose, t: float) -> None:
        q, r = Pose(p.sk, "sida"), Pose(p.sk, "fram")
        rita(q, t)
        rita(r, t)
        vy = p.vy
        s = 1 if vy == "f45" else -1

        def vrid(ben):
            return C * (q.global_vridning(ben) + (0 if gar else s * r.global_vridning(ben)))

        def ut(ben, x=0.0, y=0.0):
            return -r.punkt(ben, x, y)[0]
        x, y = q.punkt("kropp")
        hoger = 0 if gar else ut("kropp")
        _satt(p, "kropp", *bild(vy, x, hoger, y), vrid("kropp"))
        _satt(p, "kjol", *bild(vy, q.punkt("kjol")[0], hoger, q.punkt("kjol")[1]), C * q.global_vridning("kjol") * 0.5)
        for ben in ("huvud", "hatt", "rygg", "vara", "over"):
            p.v[ben][0] = C * q.v[ben][0] + (0 if gar else s * C * r.v[ben][0])
        # Mössan som lättar eller åker ner över ögonen gör det från alla håll
        p.v["hatt"][1] += C * q.v["hatt"][1]
        p.v["hatt"][2] += q.v["hatt"][2]
        p.v["huvud"][1] += s * C * r.v["huvud"][1]
        p.v["huvud"][2] += 0.5 * r.v["huvud"][2] * (0 if gar else 1)

        for sida, d in (("F", 1), ("B", -1)):
            # I sidovyn sitter det bortre benet och den bortre axeln lite framför, så att båda syns
            bort = q.b[f"ben{sida}_o"][1]
            o, u = f"ben{sida}_o", f"ben{sida}_u"
            (hx, hy), (kx, ky), (fx, fy) = q.punkt(o), q.punkt(u), q.punkt(u, 0, m.ben[1])
            hh, kh, fh = (d * m.ben_dx_fram,) * 3 if gar else (ut(o), ut(u), ut(u, 0, m.ben[1]))
            if ekipage:
                kx, fx = (hx + (x - hx) * EKIPAGET[0] for x in (kx, fx))
            hoft, kna, fot = bild(vy, hx - bort, hh, hy, HOFT), bild(vy, kx - bort, kh, ky, KNA), bild(vy, fx - bort, fh, fy, MARK)
            _lem(p, o, hoft, kna, m.ben[0])
            _lem(p, u, kna, fot, m.ben[1])

        def led(ben, bort):
            x, y = q.punkt(ben)
            return x - bort, ut(ben), y
        # Skaftet i rummet: sidovyn säger hur det lutar framåt, framvyn hur det lutar åt sidan
        fx, fy = _riktning(q, "verktyg")
        at = LUTAR[hall][0 if s > 0 else 1] if hall in LUTAR else -_riktning(r, "verktyg")[0] / max(0.3, math.hypot(*_riktning(r, "verktyg")))
        if inat is not None and s > 0:
            at = inat
        rest = min(1.0, max(0.0, (-fy / (math.hypot(fx, fy) or 1.0) - 0.55) / 0.3)) if rider and s > 0 else 0.0
        at += 0.9 * rest
        skaft = (fx, at * math.sqrt(max(0.0, 1.0 - min(1.0, fx * fx + fy * fy) * (0 if hall in LUTAR else 0.75))), fy)
        n = (_langd(skaft) or 1.0) ** (1 - rest)
        skaft = tuple(k / n for k in skaft) if hall not in LUTAR else skaft
        grepp = None
        for sida, d in (("F", 1), ("B", -1)):
            verktyg = "verktyg" if sida == "F" else "andra"
            bort = q.b[f"arm{sida}_o"][1] - m.axel[0]
            axel, tips, hand = led(f"arm{sida}_o", bort), led(f"arm{sida}_u", bort), led(verktyg, 0 if hall in ("vapen", "") and sida == "B" else bort)
            if gar:
                axel = (axel[0], d * m.axel_dx, axel[2])
            plats = _handens_plats(m, hall, sida, vy)
            if plats is not None:
                hand = (hand[0], d * plats, hand[2])
                tips = (tips[0], d * ((m.axel_dx + plats) / 2 + 2), tips[2])
            if sida == "F" and hall in BREDVID and s > 0:
                # Ute vid sidan, som framifrån. Mitt framför kroppen skulle staven stå i ansiktet.
                lagre = 0.16 * (m.arm[0] + m.arm[1]) if hall == "hand" else 0
                hand, tips = (hand[0] * 0.5, hand[1] + 0.12 * hand[0], hand[2] + lagre), (tips[0] - 6, tips[1] + 3, tips[2])
            if sida == "B" and not lock:
                # Håller handen om skaftet från sidan gör den det här också
                (gx, gy), (bx, by) = q.punkt("verktyg"), q.punkt("andra")
                langs = (bx - gx) * fx + (by - gy) * fy
                bredvid = abs((bx - gx) * fy - (by - gy) * fx)
                if bredvid < 3.5 * math.hypot(fx, fy) + 0.5 and abs(langs) > 4 and hall != "bricka":
                    hand = _plus(grepp, skaft, langs / max(0.2, fx * fx + fy * fy))
            if utat:
                hand, tips = (axel[0] + 2, hand[1] * 1.2, hand[2]), (axel[0], tips[1] * 1.2, tips[2])
            if ekipage:
                hand = (hand[0] * EKIPAGET[0], hand[1] * EKIPAGET[1], hand[2] + s * EKIPAGET[2] * hand[0])
            if sida == "F" and rest:
                hand, tips = (hand[0] - 3 * rest, hand[1] + 4 * rest, hand[2] - 5 * rest), (tips[0] - 3 * rest, tips[1] + 5 * rest, tips[2] - 2 * rest)
            armbage, hand = _armbage(axel, hand, tips, m.arm[0], m.arm[1] + m.hand * 0.55)
            if sida == "F":
                grepp = hand
            a, b, h = (bild(vy, *k, AXEL) for k in (axel, armbage, hand))
            _lem(p, f"arm{sida}_o", a, b, m.arm[0])
            _lem(p, f"arm{sida}_u", b, h, m.arm[1] + m.hand * 0.55)
            if sida == "F":
                x, y = bild(vy, *skaft, AXEL)
                bredd = math.copysign(min(1.0, max(0.42, abs(q.v["verktyg"][3]))), q.v["verktyg"][3])
                _satt(p, verktyg, *h, math.degrees(math.atan2(x, -y)), 0.92 * bredd, max(0.16, min(1, math.hypot(x, y) + 0.04)))
            else:
                _satt(p, verktyg, *h, C * q.global_vridning(verktyg))
    return snett


TAKTER = ("ga", "lunka", "spring")


# Räfsan och lansen: lutar skaftet både framåt och utåt hamnar det snett framifrån mitt för ansiktet. Här lutar det i stället så här mycket utåt där.
INAT = {"vaken": -0.9, "rida_vaken": -0.6}


def koppla(sk, rorelser: dict[str, Rorelse], m: Matt) -> None:
    """Ger skelettet de två vyerna, och varje rörelse som finns framifrån sina poser i dem."""
    for vy in SNETT:
        sk.ben[vy] = ben(m, vy)
        sk.ordning[vy] = ORDNING[vy][""]
    for namn, r in rorelser.items():
        if "fram" not in r.vyer or "sida" not in r.vyer:
            continue
        takt, _, hall = namn.partition("_")
        lock = namn.endswith("_lock") or takt == "stota"
        hall = hall.removesuffix("_lock") if takt in (*TAKTER, "vila") else ""
        rita, snett = r.rita, ur_sidan(r.rita, m, hall, takt in (*TAKTER, "vila") or namn == "ge_upp", lock and not hall, takt in PA_EKIPAGE, namn == "heja", takt == "rida", INAT.get(namn))
        r.rita = lambda p, t, rita=rita, snett=snett: (snett if p.vy in SNETT else rita)(p, t)
        r.vyer = (*r.vyer, *SNETT)
        if r.ben:
            r.framfor = r.framfor | {"f45": r.framfor.get("fram", ""), "b45": r.framfor.get("bak", "")} if r.framfor else r.framfor
            continue
        for vy in SNETT:
            o = ordning(namn, hall, vy)
            if o != sk.ordning[vy]:
                r.ordning = r.ordning | {vy: o}
