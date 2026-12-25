"""
Djuren och ekipagen framifrån och bakifrån: det som är gemensamt för dem alla.

Sidovyn tittar åt höger. När djuret vänder sig nedåt i bilden är det sidan mot oss, ben1 och ben3, som hamnar till vänster
(x < 0), och när det vänder sig uppåt hamnar de till höger. Då går samma ben fram i samma ögonblick före och efter en sväng.

Kroppen är längre än den är bred. Det som är längre bort från oss ritas några enheter högre upp: DJUP för en katt, mer för en
ko. Foten som sätts fram kommer mot oss och hamnar längre ner i bilden, så benet blir längre och kortare i stället för att
svänga.
"""
from __future__ import annotations

import math
from dataclasses import dataclass, field

from people.docka import Pose, Rorelse
from people.rorelser import nyckla

TAU = math.tau


@dataclass
class Rakt:
    """vyer: "fram" och "bak" -> (delar, ordning), som i djur.docka. skugga: (bredd, höjd, mitt i höjdled)."""
    vyer: dict = field(default_factory=dict)
    skugga: tuple = ()


def ledat(delar: dict) -> dict:
    """del -> (förälder, vridpunkt, ...) blir ben -> (förälder, x, y) räknat från förälderns vridpunkt."""
    ut = {}
    for k, (far, pivot, *_r) in delar.items():
        fx, fy = delar[far][1] if far else (0, 0)
        ut[k] = (far, pivot[0] - fx, pivot[1] - fy)
    return ut


def haller(sida, rakt):
    """En rörelse från alla håll: sida(p, t) i sidovyn och rakt(p, t) framifrån och bakifrån (p.vy säger vilket)."""
    def rita(p: Pose, t: float):
        (sida if p.vy == "sida" else rakt)(p, t)
    rita.rakt = True
    return rita


def rorelserna_rakt(rorelser: dict[str, Rorelse]) -> None:
    """De rörelser som inte är ritade framifrån visas från sidan."""
    for r in rorelser.values():
        if not getattr(r.rita, "rakt", False):
            r.vyer = ("sida",)


def lagg_till(rigg, skelett: str, rakt: Rakt, rorelser: dict, figurer: dict | None = None) -> None:
    """
    Vyerna fram och bak till ett skelett som bara har sidan (ekipagen). rorelser: namn -> hur rörelsen ser ut rakt framifrån
    och bakifrån. figurer: figurerna på skelettet -> {"fram:kropp": ritfunktion} med det som skiljer dem åt.
    """
    sk = rigg.skelett[skelett]
    for k, r in rorelser.items():
        rigg.rorelser[skelett][k].rita = haller(rigg.rorelser[skelett][k].rita, r)
    rorelserna_rakt(rigg.rorelser[skelett])
    for vy, (delar, ordning) in rakt.vyer.items():
        sk.ben[vy], sk.ordning[vy] = ledat(delar), ordning
        for fn, byt in (figurer or {skelett: {}}).items():
            d = rigg.figurer[fn].delar[vy] = {}
            rigg.figurer[fn].skugga_rakt = rakt.skugga
            for k, (_far, (x, y), rita) in delar.items():
                eget = f"{vy}:{k}" in byt
                rita = byt.get(f"{vy}:{k}", rita)
                if rita:
                    d[k] = (rigg.del_(f"{fn if eget else skelett}_{vy}_{k}", rita, 60), 1, -x, -y)


def lagg_till_modell(rigg, skelett: str, halv: float, bredd: float, vyer: dict, grund, rorelser: dict, folk: dict, flagga: tuple, figurer: dict | None = None,
                     speglade: dict | None = None, speglad_sida: tuple | None = None) -> None:
    """
    Alla vyer utom den från sidan, ur en modell (modell.py). bredd: skuggans bredd framifrån. vyer: vy -> (delar, ordning). grund(p, m) ställer in det som är likadant i alla bildrutor (hjulens
    ovaler), och rorelser: namn -> f(p, t, m). folk: plats -> {vy: vilken vy den som sitter där visas i}. flagga: (ben, (x, z, y)), där gruppens
    flagga sitter fast. figurer: som i lagg_till.

    En spegelvänd bild byter också sida på dem som sitter på ekipaget, och på flaggan: den till höger om kusken hamnade till vänster
    när vagnen svängde förbi rakt framifrån. Därför har de sina platser en gång till för den spegelvända bilden. speglade är vyer med folket på
    andra sidan, och speglad_sida samma sak från sidan: ({ben: hur mycket längre ner i bild}, ordningen).
    """
    from animals.modell import LUTNING, Vinkel
    sk = rigg.skelett[skelett]
    vinklar = {vy: Vinkel(vy, halv) for vy in vyer}

    def snett(gammal, ny):
        def rita(p: Pose, t: float):
            if p.vy not in vinklar:
                return gammal(p, t)
            grund(p, vinklar[p.vy])
            ny(p, t, vinklar[p.vy])
        rita.rakt = True
        return rita
    for k, r in rorelser.items():
        q = rigg.rorelser[skelett][k]
        q.rita, q.vyer = snett(q.rita, r), ("sida", *vyer)
    rorelserna_rakt(rigg.rorelser[skelett])
    fast, faste = flagga
    x0, y0, b = 0, 0, fast
    while b:
        b, x, y = sk.ben["sida"][b]
        x0, y0 = x0 + x, y0 + y
    sk.ben["sida"]["flaggstang"] = (fast, faste[0] - x0, -faste[2] - y0)
    if speglad_sida:
        ner, ordning = speglad_sida
        sk.speglat["sida"] = {"ben": {k: (sk.ben["sida"][k][1], sk.ben["sida"][k][2] + dy) for k, dy in ner.items()}, "ordning": ordning}
    for vy, (delar, ordning) in vyer.items():
        m = vinklar[vy]
        delar["flaggstang"] = (fast, m.p(*faste)[:2], None)
        sk.ben[vy], sk.ordning[vy] = ledat(delar), ordning
        d2, o2 = speglade[vy] if speglade else (delar, ordning)
        andra = ledat({**d2, "flaggstang": (fast, m.p(faste[0], -faste[1], faste[2])[:2], None)})
        flyttade = {k: b[1:] for k, b in andra.items() if max(abs(b[1] - sk.ben[vy][k][1]), abs(b[2] - sk.ben[vy][k][2])) > 0.01}
        if flyttade or o2 != ordning:
            sk.speglat[vy] = {"ben": flyttade, "ordning": o2}
        for fn, byt in (figurer or {skelett: {}}).items():
            f = rigg.figurer[fn]
            d = f.delar[vy] = {}
            for k, (_far, (x, y), rita) in delar.items():
                eget = f"{vy}:{k}" in byt
                rita = byt.get(f"{vy}:{k}", rita)
                if isinstance(rita, str):
                    rita = (rita, 0, 0)
                if isinstance(rita, tuple):
                    d[k] = (rita[0], 1, *rita[1:])  # finns redan, ritad kring sin egen vridpunkt eller så långt ifrån den
                elif rita:
                    fx, fy = getattr(rita, "flytt", (0, 0))
                    d[k] = (rigg.del_(f"{fn if eget else skelett}_{vy}_{k}", rita, 60), 1, fx - x, fy - y)
            # Skuggan är en oval på marken, lika lång som från sidan och lika bred som framifrån
            a, b = f.skugga / 2, bredd / 2
            v, s1, s2 = _oval_i_bild(a * m.cos, -b * m.sin, LUTNING * a * m.sin, LUTNING * b * m.cos)
            x, y = m.p(f.skugga_x, 0, 0)[:2]
            f.skugga_snett[vy] = (round(2 * s1), round(2 * s2), round(v, 1), round(x), round(y - 1))
            for b_ in f.barn:
                b_.setdefault("vyer", {})[vy] = folk[b_["plats"]][vy]


def _oval_i_bild(a, b, c, d) -> tuple[float, float, float]:
    """Enhetscirkeln genom [[a, b], [c, d]]: vridningen i grader och de två halvaxlarna."""
    xx, yy, xy = a * a + b * b, c * c + d * d, a * c + b * d
    v = 0.5 * math.atan2(2 * xy, xx - yy)
    m, r = (xx + yy) / 2, math.hypot((xx - yy) / 2, xy)
    return math.degrees(v), math.sqrt(m + r), math.sqrt(max(0.0, m - r))


def hall(p: Pose) -> int:
    """1 framifrån, -1 bakifrån: det som går framåt går neråt i bilden, eller uppåt."""
    return 1 if p.vy == "fram" else -1


def vanster(p: Pose, ben: str) -> int:
    """-1 för benen till vänster i bild, 1 för dem till höger."""
    return -hall(p) if ben in ("ben1", "ben3") else hall(p)


TRAV = {"ben1": 0, "ben4": 0, "ben2": 0.5, "ben3": 0.5}
SKRITT = {"ben3": 0, "ben1": 0.25, "ben4": 0.5, "ben2": 0.75}


def fot(p: Pose, ben: str, fram: float, upp: float = 0.0, ut: float = 0.0) -> None:
    """fram: hur långt fram foten är, -1 till 1 gånger benets del. upp: hur mycket benet viks. ut: grader utåt."""
    p.skala(ben, 1, max(0.05, 1 + hall(p) * fram - upp))
    p.vrid(ben, -vanster(p, ben) * ut)


def gang(U=0.16, lyft=0.24, vagg=2.0, sid=1.2, hopp=0.0, faser=None, inat=3.0, rump=0.0, nick=0.0, mer=None):
    """
    Gång och trav. U är hur mycket benet sträcks och kortas av steget, lyft hur mycket det viks, vagg hur kroppen vaggar
    (grader), sid hur långt den går i sidled, inat hur mycket fötterna korsar in under kroppen, rump hur bakdelen vickar
    mot resten och nick hur huvudet går upp och ner. mer(p, t) lägger till det som är djurets eget.
    """
    faser = faser or TRAV

    def rita(p: Pose, t: float):
        for k, f0 in faser.items():
            f = TAU * (t + f0)
            sving = max(0.0, -math.sin(f))
            fot(p, k, U * math.cos(f), lyft * sving, -inat * (0.4 + 0.6 * sving))
        # Tyngden ligger över det framben som är i marken
        over = math.sin(TAU * (t + faser["ben1"])) * vanster(p, "ben1")
        rot = next(iter(p.b))
        p.lagg(rot, vagg * over * 0.5, sid * over, -hopp * abs(math.sin(TAU * t * 2)))
        if "hoft" in p.b:
            p.lagg("hoft", -rump * over, 0, 0)
        p.lagg("huvud", -vagg * over * 0.6, -0.4 * sid * over, nick * math.sin(TAU * t * 2 + 1))
        if mer:
            mer(p, t)
    return rita


def sprang(U=0.3, hopp=8.0, lyft=0.42, gung=0.06, mer=None):
    """Språng: frambenen parvis, bakbenen parvis, och kroppen i en båge emellan."""
    def rita(p: Pose, t: float):
        for k, d in (("ben1", 0.0), ("ben2", 0.09), ("ben3", 0.46), ("ben4", 0.55)):
            g = TAU * (t + d)
            fot(p, k, U * math.cos(g), lyft * max(0.0, -math.sin(g)), 5 if k in ("ben3", "ben4") else -2)
        rot = next(iter(p.b))
        luft = max(0.0, math.sin(TAU * t + 1.2))
        p.lagg(rot, 0, 0, -hopp * luft)
        # Ryggen gungar: bakdelen går upp när frambenen tar emot
        a = math.sin(TAU * t + 0.6)
        if "hoft" in p.b:
            p.lagg("hoft", 0, 0, -3.5 * a)
        p.skala(rot, 1 - gung * a * 0.5, 1 + gung * a)
        p.lagg("huvud", 0, 0, 2.5 * a)
        if mer:
            mer(p, t)
    return rita


def sta(titt=1.0, andas=0.6, mer=None):
    """Står och tittar åt ena hållet en gång per varv."""
    def rita(p: Pose, t: float):
        a = nyckla(t, (0, 0), (0.3, 0), (0.4, 1), (0.6, 1), (0.7, 0))
        p.lagg("huvud", 3 * titt * a, 2.2 * titt * a, andas * math.sin(TAU * t))
        if mer:
            mer(p, t)
    return rita


def beta(ned: float, tugg=1.2, mer=None):
    """Huvudet nere i gräset: rakt ner i bild, framför benen."""
    def rita(p: Pose, t: float):
        n = nyckla(t, (0, 0), (0.15, 1), (0.85, 1), (1, 0))
        p.lagg("huvud", tugg * math.sin(TAU * t * 5) * n, 0, (ned + tugg * math.sin(TAU * t * 5 + 1)) * n)
        if mer:
            mer(p, t)
    return rita


def storre(points, k: float):
    """Samma punkter, k gånger så stora, så att linjerna behåller sin tjocklek."""
    return [(p[0] * k, p[1] * k, *p[2:]) for p in points]


def flytta(points, dx: float, dy: float):
    return [(p[0] + dx, p[1] + dy, *p[2:]) for p in points]


def par(points):
    """En halv form, uppifrån och ner på högra sidan: svaret är hela, med den vänstra sidan speglad."""
    return [*points, *((-p[0], *p[1:]) for p in reversed(points) if abs(p[0]) > 0.01)]
