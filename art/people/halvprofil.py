"""
Folket snett framifrån och snett bakifrån (f45 och b45): ett prov på åtta riktningar i stället för fyra.

Figuren är vriden 45 grader. Fram är ett steg åt höger i bild och ett mot oss (f45) eller ifrån oss (b45); speglad blir det
vänster. Kroppens kontur räknas ur de två profiler som finns, från sidan och framifrån, och rörelserna ur sidovyns pose:
varje led har ett läge framåt och i höjdled där, får sitt läge i sidled här och projiceras. Därför behöver ingen rörelse
animeras om. Huvudena, hattarna, skorna och det som sitter på kroppen är ritade för sig: en halvprofil är inte en hoptryckt
sidovy.

F är figurens högra hand och B den vänstra. Snett framifrån är F till vänster och närmast, snett bakifrån till höger och närmast.
"""
from __future__ import annotations

import math

from people import kroppsdelar as K
from people.dockstil import Duk, blanda, lapp, ljusare, lurv, mjuk, morkare, oval, randigt, stickat
from people.docka import Pose, Rorelse, Skelett
from people.kroppsdelar import HUD, HUDROD, Ansikte, Drakt, Matt

SNETT = ("f45", "b45")
C = math.sqrt(0.5)
# Så mycket lägre i bild är det som är närmare: marken ses snett uppifrån, axlarna nästan rakt framifrån.
MARK, KNA, HOFT, AXEL, SAK = 0.42, 0.3, 0.16, 0.14, 0.24


def bild(vy: str, fram: float, hoger: float, y: float, lut: float = 0.0) -> tuple[float, float]:
    """En punkt i figurens rum (framåt, åt dess högra sida, i höjdled) till bilden."""
    s = 1 if vy == "f45" else -1
    return C * (fram - s * hoger), y + C * (s * fram + hoger) * lut


# ---------------------------------------------------------------------------
# Skelettet och rörelserna


def ben(m: Matt, vy: str) -> dict:
    """Viloläget. Lederna i armar och ben sitter inte i varandra: rörelsen säger var var och en är."""
    h, k0 = m.fall - m.topp, m.hoft_y
    f45 = vy == "f45"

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
    b["vara"] = ("rygg", C * -15, 14 if f45 else 19) if m.namn == "pyssling" else pa(-14, m.axelbredd * 0.8, m.topp + 5)
    b["medalj"] = pa(m.fram * 0.7, 0, m.topp + h * 0.36)
    b["vimpel"] = pa(-m.bak * 0.7, 0, m.topp + 8)
    return b


BENEN = ["benB_o", "benB_u", "benF_o", "benF_u"]
KROPPEN = ["kjol", "kropp", "hals", "rem", "medalj"]
BAKTILL = ["mes", "rygg", "vara"]
STANG = ["vimpelstang", "vimpel"]

# Vad som ligger framför vad beror på vad händerna gör. "" gäller när rörelsen inte säger något annat.
ORDNING = {
    "f45": {
        "": [*STANG, "armB_o", "armB_u", *BAKTILL, *BENEN, *KROPPEN, "huvud", "hatt", "andra", "over", "verktyg", "armF_o", "armF_u"],
        "bar": [*STANG, "armB_o", *BAKTILL, *BENEN, *KROPPEN, "armB_u", "huvud", "hatt", "andra", "over", "verktyg", "armF_o", "armF_u"],
        "vapen": [*STANG, *BAKTILL, *BENEN, *KROPPEN, "armB_o", "huvud", "hatt", "over", "verktyg", "armB_u", "andra", "armF_o", "armF_u"],
    },
    "b45": {
        "": ["andra", "verktyg", "armB_o", "armB_u", *BENEN, *KROPPEN, "huvud", "hatt", "armF_o", "armF_u", "over", *BAKTILL, *STANG],
        "bar": ["andra", "verktyg", "armB_o", "armB_u", "armF_u", *BENEN, *KROPPEN, "huvud", "hatt", "armF_o", "over", *BAKTILL, *STANG],
        "vapen": ["andra", "verktyg", "armB_o", "armB_u", "armF_u", *BENEN, *KROPPEN, "huvud", "hatt", "armF_o", "over", *BAKTILL, *STANG],
        "axel": ["andra", "armB_o", "armB_u", "armF_u", *BENEN, *KROPPEN, "armF_o", "huvud", "hatt", "verktyg", "over", *BAKTILL, *STANG],
    },
}


def _handens_plats(m: Matt, hall: str, s: str) -> float:
    """Hur långt ut från kroppens mitt handen är, åt sin egen sida."""
    if hall == "bar" and m.namn == "pyssling":
        return m.axelbredd * 0.5            # i remmarna
    if hall == "vapen":
        return 7 if s == "F" else -3        # båda om samma skaft
    if hall == "axel" and s == "F":
        return m.axel_dx * 0.75
    return m.axel_dx + 1.5


def _satt(p: Pose, ben: str, x: float, y: float, rot: float, sx: float = 1, sy: float = 1) -> None:
    """Ställer benet i figurens rum. Föräldern får vara vriden men inte skalad."""
    forr, x0, y0 = p.b[ben]
    a, b, c, d, tx, ty = p.matris(forr)
    dx, dy = x - tx, y - ty
    p.v[ben] = [rot - p.global_vridning(forr), a * dx + b * dy - x0, c * dx + d * dy - y0, sx, sy]


def _lem(p: Pose, ben: str, a, b, langd: float) -> None:
    """En arm- eller bendel från a till b. Den som pekar mot oss blir kortare."""
    dx, dy = b[0] - a[0], b[1] - a[1]
    _satt(p, ben, *a, math.degrees(math.atan2(-dx, dy)), 1, min(1.1, max(0.55, math.hypot(dx, dy) / langd)))


def ur_sidan(rita, m: Matt, hall: str):
    """Rörelsen snett, räknad ur sidovyns pose i samma ögonblick."""
    def snett(p: Pose, t: float) -> None:
        q = Pose(p.sk, "sida")
        rita(q, t)
        vy = p.vy
        _satt(p, "kropp", *bild(vy, *_led(q, "kropp", 0)), q.global_vridning("kropp") * C)
        _satt(p, "kjol", *bild(vy, *_led(q, "kjol", 0)), 0)
        p.v["huvud"][0] = q.v["huvud"][0] * C
        for s, d in (("F", 1), ("B", -1)):
            # I sidovyn sitter det bortre benet och den bortre axeln lite framför, så att båda syns
            bort = q.b[f"ben{s}_o"][1]
            (hx, hy), (kx, ky), (fx, fy) = q.punkt(f"ben{s}_o"), q.punkt(f"ben{s}_u"), q.punkt(f"ben{s}_u", 0, m.ben[1])
            u = d * m.ben_dx_fram
            hoft, kna, fot = bild(vy, hx - bort, u, hy, HOFT), bild(vy, kx - bort, u, ky, KNA), bild(vy, fx - bort, u, fy, MARK)
            _lem(p, f"ben{s}_o", hoft, kna, m.ben[0])
            _lem(p, f"ben{s}_u", kna, fot, m.ben[1])
            bort = q.b[f"arm{s}_o"][1] - m.axel[0]
            verktyg = "verktyg" if s == "F" else "andra"
            (ax, ay), (bx, by), (gx, gy) = q.punkt(f"arm{s}_o"), q.punkt(f"arm{s}_u"), q.punkt(verktyg)
            ut = _handens_plats(m, hall, s)
            fast = hall == "vapen"
            axel = bild(vy, ax - bort, d * m.axel_dx, ay, AXEL)
            arm = bild(vy, bx - (bort / 2 if fast else bort), d * ((m.axel_dx + ut) / 2 + 2), by, AXEL)
            hand = bild(vy, gx - (0 if fast else bort), d * ut, gy, AXEL)
            _lem(p, f"arm{s}_o", axel, arm, m.arm[0])
            _lem(p, f"arm{s}_u", arm, hand, m.arm[1] + m.hand * 0.55)
            # Skaftet pekar dit det pekar från sidan, och lite åt den sida handen är
            v = math.radians(q.global_vridning(verktyg))
            sida = {"vapen": 0.17, "axel": 0.10}.get(hall, 0) if s == "F" else 0
            x, y = bild(vy, math.sin(v), sida, -math.cos(v), AXEL)
            _satt(p, verktyg, *hand, math.degrees(math.atan2(x, -y)), 0.92, min(1, math.hypot(x, y) + 0.04))
    return snett


def _led(q: Pose, ben: str, hoger: float):
    x, y = q.punkt(ben)
    return x, hoger, y


def lagg_till(sk: Skelett, rorelser: dict[str, Rorelse], m: Matt, hallen: tuple) -> None:
    """Ger skelettet de två vyerna, och gången och vilan i de hållen sina poser."""
    for vy in SNETT:
        sk.ben[vy] = ben(m, vy)
        sk.ordning[vy] = ORDNING[vy][""]
    for namn, r in rorelser.items():
        takt, _, hall = namn.partition("_")
        if takt not in ("ga", "lunka", "spring", "vila") or hall not in hallen:
            continue
        rita, snett = r.rita, ur_sidan(r.rita, m, hall)
        r.rita = lambda p, t, rita=rita, snett=snett: (snett if p.vy in SNETT else rita)(p, t)
        r.vyer = (*r.vyer, *SNETT)
        r.ordning = {vy: ORDNING[vy][hall] for vy in SNETT if hall in ORDNING[vy]}


# ---------------------------------------------------------------------------
# Kroppen


class Bal:
    """Bålen som en rundad kropp: för varje höjd är den så djup som från sidan och så bred som framifrån."""

    def __init__(self, m: Matt, oppen: bool):
        self.sida, self.rakt = mjuk(K._sidkontur(m, oppen)), mjuk(K._framkontur(m, oppen))

    @staticmethod
    def _kanter(pts, y):
        xs = [a[0] + (b[0] - a[0]) * (y - a[1]) / (b[1] - a[1]) for a, b in zip(pts, pts[1:] + pts[:1]) if (a[1] <= y) != (b[1] <= y)]
        return (min(xs), max(xs)) if xs else (0, 0)

    def snitt(self, y):
        b, f = self._kanter(self.sida, y)
        v, h = self._kanter(self.rakt, y)
        return (b + f) / 2, (f - b) / 2, (h - v) / 2

    def kant(self, y):
        """Bålens vänstra och högra kant i bilden. Samma framifrån och bakifrån: det är samma kontur."""
        mitt, djup, bredd = self.snitt(y)
        r = C * math.hypot(djup, bredd)
        return C * mitt - r, C * mitt + r

    def punkt(self, vy, grader, y, lut=0.0):
        """En punkt på bålens yta. 0 är mitt fram, 90 figurens högra sida, 180 ryggraden."""
        mitt, djup, bredd = self.snitt(y)
        v = math.radians(grader)
        return bild(vy, mitt + djup * math.cos(v), bredd * math.sin(v), y, lut)


def kropp(c: Duk, m: Matt, d: Drakt, vy: str, hud: str = HUD) -> None:
    """Bålen med de kläder som provet behöver: tröja eller skjorta och byxliv, snöre eller bälte, mudd, lapp, knappar och krage."""
    t, f = m.topp, m.fall
    h = f - t
    mid = t + h * m.midja
    oppen = d.byxliv
    bal = Bal(m, oppen)
    framme = vy == "f45"
    if m.namn != "pyssling":
        b, hx, x0 = m.r * 0.36, C * m.huvud[0], C * m.hals[0]
        c.lank([(hx - b - 1, m.huvud[1] + 4), (x0 - b - 0.6, t + 2)], [(hx + b - 1, m.huvud[1] + 4), (x0 + b + 0.6, t + 3)], hud, 1.2, skugga=0.3)
    ner = f + 1 if oppen else f - 1.5
    ys = [t + 1 + (ner - t - 1) * i / 11 for i in range(12)]
    kanter = [bal.kant(y) for y in ys]
    v0, h0 = kanter[-1]
    n = C * m.hals[0]
    fall = [((v0 + h0) / 2, f + 4)] if oppen else [(h0, f - 1.2, 1), (h0 * 0.45 + v0 * 0.05, f + 1.4), (v0 * 0.5, f + 1.2), (v0, f - 1.2, 1)]
    pts = mjuk([(n, t), *[(b, y) for (_, b), y in zip(kanter, ys)], *fall, *[(a, y) for (a, _), y in list(zip(kanter, ys))[::-1]]])
    x0, x1 = min(p[0] for p in pts) - 3, max(p[0] for p in pts) + 3
    hel = [(x - 0.5, y + (9 if y > f - 5 else 0.5)) for x, y in pts] if oppen else None
    if oppen:
        c.yta(pts, d.byxor, fyll=hel)
        with c.klipp(pts):
            c.yta([(x0 - 4, t - 8), (x1 + 4, t - 8), (x1 + 4, mid + 6), (x0 - 4, mid + 6)], d.farg)
    else:
        c.yta(pts, d.farg)
    if d.monster:
        with c.klipp(pts):
            d.monster(c, pts)

    def runt(y, vinklar):
        """Ett varv runt kroppen på en höjd: det närmaste ligger lite lägre."""
        return [bal.punkt(vy, g, y, 0.13) for g in vinklar]
    # Det halva varvet som syns, från vänster till höger i bild
    varv = (135, 90, 45, 0, -45) if framme else (-135, 180, 135, 90, 45)

    def veck(*streck):
        with c.klipp(pts):
            for s in streck:
                c.strek(s, 0.75, opacity=0.6)
    if oppen:
        q = mjuk([(x0 - 4, mid + 1, 1), (x0 * 0.4, mid + 2.6), (x1 * 0.4, mid + 2), (x1 + 4, mid + 0.4, 1), (x1 + 4, f + 12, 1), (x0 - 4, f + 12, 1)])
        with c.klipp(pts):
            c.yta(q, d.byxor, 0.35, fyll=[(x - 0.4, y + (9 if y > f - 5 else 0)) for x, y in q])
            if d.byxmonster:
                with c.klipp(q):
                    d.byxmonster(c, q)
            c.kontur(q, 1.0)
        g = bal.punkt(vy, 0 if framme else 180, f - 4)[0]
        veck([(g, mid + 3), (g * 0.8, f - 4), (g * 0.35, f + 1)], [(-g * 0.7, f - 2), (-g * 0.1, f - 6)], [(g * 0.2, mid + 3), (g * 0.05, mid + 8)])
    b = bal.kant(t + h * 0.3)[1]
    veck([(-b * 0.15, t + h * 0.22), (b * 0.3, t + h * 0.36)], [(b * 0.95, t + h * 0.26), (b * 0.62, t + h * 0.36)], [(-b * 0.9, mid - 1), (-b * 0.45, mid - 4.5)], [(b * 0.95, mid - 1.5), (b * 0.5, mid - 5)])
    if d.balte:
        with c.klipp(pts):
            y = mid + (3.0 if oppen else 0.6)
            K._rem(c, runt(y, varv), 2.4, d.balte)
            if framme:
                x, y = bal.punkt(vy, 4, y, 0.13)
                c.form([(x - 2, y - 2, 1), (x + 1.6, y - 2.2, 1), (x + 1.6, y + 1.9, 1), (x - 2, y + 2, 1)], "#c9a24a", 0.8, skugga=0)
    if d.snore:
        with c.klipp(pts):
            c.band(runt(mid - 0.6, varv), 1.5, "#cdb27a", 0.7)
        if framme:
            x, y = bal.punkt(vy, 8, mid - 0.6, 0.13)
            x -= 2.5
            for dx, dy in ((-3.4, 6.5), (1.5, 8)):
                c.band([(x, y + 0.6), (x + dx * 0.6, y + dy * 0.5), (x + dx, y + dy)], 1.2, "#cdb27a", 0.6)
            for s in (-1, 1):
                c.strek([(x, y), (x + s * 3.4, y - 3), (x + s * 3.8, y + 0.6), (x, y + 0.6)], 1.2, "#8a6f42")
    if d.knappar and framme:
        for q in (0.18, 0.33, 0.48):
            c.dot(bal.punkt(vy, 4, t + h * q)[0] - 0.6, t + h * q + 0.8, 1.15, color=d.knappar)
    if d.lapp:
        x, y = (bal.punkt(vy, 52, t + h * 0.82)[0], t + h * 0.82) if framme else (bal.punkt(vy, 150, t + h * 0.78)[0], t + h * 0.78)
        s = 0.8 if m.namn == "pyssling" and m.r <= 14.8 else 1.0
        lapp(c, x, y, 7.2 * s, 7 * s, d.lapp, 0.14 if framme else -0.12)
    if d.rand and not oppen:
        with c.klipp(pts):
            for q in mjuk([(x0, f - 3.6), (0, f - 2), (x1, f - 3.8)], closed=False, step=2.6):
                c.strek([(q[0], q[1] - 0.8), (q[0] - 0.2, q[1] + 5)], 0.65, opacity=0.65, spets=False)
            c.strek([(x0, f - 5.2), (0, f - 3.4), (x1, f - 5.4)], 0.8)
    if oppen:
        with c.klipp(pts):
            c.skugga([(x, y + (14 if y > f - 5 else 0)) for x, y in pts], 0.32, dy=0.0)
    else:
        c.skugga(pts, 0.32)
    c.kontur(pts, 1.45 * 0.86, utom=(lambda x, y: y > f + 0.5) if oppen else None)
    if d.krage:
        y = t + 1
        if framme:
            mitt = n + 3.6
            c.form([(n + 8.4, y - 3), (mitt + 0.4, y + 2), (mitt + 2.2, y + 6, 1), (n + 9.6, y + 1.6)], d.krage, 1.1, skugga=0.1)
            c.form([(n - 7, y - 3), (n - 1.6, y + 0.6), (mitt, y + 2), (mitt - 1.4, y + 6.8, 1), (n - 4.6, y + 3.8), (n - 8.2, y + 1)], d.krage, 1.1, skugga=0.1)
        else:
            c.form([(n - 7.4, y - 2.6), (n - 1, y - 3), (n + 6.4, y - 3.4), (n + 9, y + 1.4), (n + 6.4, y + 4, 1), (n + 1, y + 2.6), (n - 7.8, y + 1.4)], d.krage, 1.1, skugga=0.1)


# ---------------------------------------------------------------------------
# Fötterna


def vad(c: Duk, m: Matt, d: Drakt, vy: str, hud: str = HUD) -> None:
    """Underbenet med bar fot eller stövel. Tårna pekar snett mot oss eller snett ifrån oss."""
    ln, t, s = m.ben[1], m.bentjock, m.sko
    h = s * 0.34
    if d.skor == "stovel":
        c.lank([(-t * 0.5, 0), (-t * 0.52, ln * 0.3)], [(t * 0.5, 0), (t * 0.5, ln * 0.3)], d.byxor, 1.4, monster=d.byxmonster)
        _stovel(c, m, d, vy)
        return
    if d.skor != "bar":
        raise NotImplementedError(f"skorna {d.skor} är inte ritade snett än")
    tunn = t * 0.56 if m.namn != "pyssling" else t * 0.72
    c.lank([(-tunn * 0.55, 0), (-tunn * 0.62, ln * 0.4), (-tunn * 0.44, ln - h * 0.6)], [(tunn * 0.5, 0), (tunn * 0.5, ln * 0.4), (tunn * 0.42, ln - h * 0.6)], hud, 1.2, skugga=0.2)
    if not d.kjol:
        c.lank([(-t * 0.5, 0), (-t * 0.56, ln * 0.3)], [(t * 0.5, 0), (t * 0.56, ln * 0.3)], d.byxor, 1.3, monster=d.byxmonster, botten=1.0)
    b = (t * 0.5 if m.namn != "pyssling" else t * 0.6) * 0.9
    if vy == "f45":
        c.form([(-b * 0.8, ln - h * 1.1), (b * 0.75, ln - h * 1.1), (s * 0.28, ln - h * 0.55), (s * 0.48, ln - h * 0.36), (s * 0.56, ln + h * 0.06), (s * 0.44, ln + h * 0.42),
                (s * 0.2, ln + h * 0.42), (-b * 0.4, ln + h * 0.12), (-b * 1.15, ln - h * 0.35)], hud, 1.2, skugga=0.18)
        for x, y in ((0.27, 0.12), (0.37, 0.08), (0.46, -0.06)):
            c.strek([(s * x, ln + h * (y - 0.12)), (s * (x + 0.03), ln + h * (y + 0.24))], 0.75)
    else:
        c.form([(-b * 0.8, ln - h * 1.1), (b * 0.75, ln - h * 1.1), (s * 0.28, ln - h * 0.85), (s * 0.46, ln - h * 0.8), (s * 0.5, ln - h * 0.5), (s * 0.3, ln - h * 0.12),
                (b * 0.5, ln + h * 0.12), (-b * 0.9, ln + h * 0.1), (-b * 1.25, ln - h * 0.35)], hud, 1.2, skugga=0.18)


def _stovel(c, m, d, vy):
    ln, t, s = m.ben[1], m.bentjock, m.sko
    h, y = s * 0.34, ln * 0.2
    skaft = [(-t * 0.61, y, 1), (0, y + 1.6), (t * 0.61, y - 0.3, 1), (t * 0.5, ln * 0.5)]
    if vy == "f45":
        q = c.form([*skaft, (t * 0.58, ln - h * 1.15), (s * 0.4, ln - h * 0.7), (s * 0.6, ln - h * 0.3), (s * 0.63, ln + h * 0.16), (s * 0.5, ln + h * 0.42, 1), (s * 0.22, ln + h * 0.42),
                    (-t * 0.52, ln + h * 0.1, 1), (-t * 0.64, ln - h * 0.5), (-t * 0.46, ln * 0.6), (-t * 0.56, ln * 0.42)], d.sko, 1.4, skugga=0.25)
        with c.klipp(q):
            c.strek([(-t * 0.5, ln * 0.64), (t * 0.1, ln * 0.71), (t * 0.5, ln * 0.65)], 0.8, ljusare(d.sko, 0.3), 0.8)
            c.strek([(-t * 0.6, ln - h * 0.12), (s * 0.24, ln + h * 0.2), (s * 0.6, ln - h * 0.02)], 0.8, ljusare(d.sko, 0.25), 0.8)
    else:
        q = c.form([*skaft, (t * 0.58, ln - h * 1.2), (s * 0.38, ln - h * 0.98), (s * 0.56, ln - h * 0.86), (s * 0.58, ln - h * 0.46), (s * 0.36, ln - h * 0.1),
                    (t * 0.4, ln + h * 0.14, 1), (-t * 0.56, ln + h * 0.12, 1), (-t * 0.7, ln - h * 0.4), (-t * 0.46, ln * 0.6), (-t * 0.56, ln * 0.42)], d.sko, 1.4, skugga=0.25)
        with c.klipp(q):
            c.strek([(-t * 0.6, ln - h * 0.22), (t * 0.4, ln - h * 0.2), (s * 0.5, ln - h * 0.6)], 0.8, ljusare(d.sko, 0.25), 0.8)
    c.strek([(-t * 0.2, ln * 0.3), (-t * 0.17, ln * 0.56)], 1.35, ljusare(d.sko, 0.4), 0.6)


# ---------------------------------------------------------------------------
# Huvudena


def huvud(c: Duk, a: Ansikte, vy: str, humor: str = "glad") -> None:
    if a.pyssling:
        (_pyssling_fram if vy == "f45" else _pyssling_bak)(c, a, humor)
    else:
        (_huvud_fram if vy == "f45" else _huvud_bak)(c, a, humor)


def _pyssling_fram(c, a, humor):
    har = a.har or "#c4ab74"
    K._tuss(c, a, [(-7, -13), (-14.8, -8), (-15.4, 2), (-11.6, 9), (-5, 8), (-5, -7)], 3.0)
    # Det bortre örat tittar fram bakom kinden
    c.form([(10.6, 1), (11.6, -5), (14.6, -8.4), (17.4, -7.2), (17.6, -3), (15.2, 1), (12, 2.6)], morkare(a.hud, 0.1), 1.1, skugga=0.2)
    f = mjuk([(0, -16.5), (8.8, -14), (12.7, -7.6), (12.7, -1.4), (13.5, 4), (11.8, 9.8), (6.6, 14.6), (1, 15.4), (-5.8, 13.6), (-11.2, 8.6), (-13.7, 1.4), (-13.4, -7), (-9, -14)])
    c.yta(f, a.hud)
    c.skugga(f, 0.17, streck=False)
    c.kontur(f, 1.25)
    with c.klipp(f):
        c.glaze(oval(-2.6, 6.2, 4.4, 3.6), HUDROD, 0.8, 1.2)
        c.glaze(oval(11.4, 6, 2.4, 3.2), HUDROD, 0.7, 1.1)
    K._oron(c, [(-8, 1.6), (-8.6, -5), (-12.6, -9.4), (-18.6, -9), (-21.4, -4.2), (-19, 2), (-12.8, 4.6)], (-15, -3.0, 4, 3.4), a.hud)
    c.strek([(-10.2, -1), (-14, -4), (-17.2, -3.4)], 0.7, opacity=0.6)
    K._tuss(c, a, [(-10, -14), (-9.8, -7), (-7, 0.6), (-4.8, -5), (-3.6, -13)], 1.9, 0.95)
    y = 9.9
    if humor == "ledsen":
        c.strek([(-0.6, y + 1.8), (3.6, y), (8, y + 1.2)], 1.0)
    elif humor == "arg":
        c.strek([(-1, y + 0.7), (8.6, y)], 1.2)
    elif humor == "lycklig":
        c.form([(-3, y - 2.4), (9.8, y - 1.8), (7.4, y + 3), (0.8, y + 2.8)], "#7a3226", 1.0, skugga=0)
    else:
        c.strek([(-2.4, y - 2.1), (2.6, y + 1.1), (9.4, y - 0.8)], 1.05)
        c.strek([(-3.2, y - 2.8), (-2.2, y - 1.4)], 0.8)
    k = a.naslangd
    c.form([(3.8, -2.4), (8.2, -2.4), (12.2 * k, -0.9), (15.4 * k, 1.8), (14.8 * k, 5), (10.6 * k, 6.8), (5.4, 6), (3.2, 2.8)], blanda(a.hud, HUDROD, 0.3), 1.2, skugga=0.12,
           utom=lambda x, y: x < 7 and y < 3.4)
    c.strek([(8.8, 0.2), (10.6, 1.4)], 0.65, opacity=0.55)
    K._runt_oga(c, 0.4, -3.3, humor, 1)
    _bortre_oga(c, 10.0, -3.5, humor)
    K._latta_bryn(c, 0, -9, 1, humor, morkare(har, 0.35), a.bryn)
    _bortre_bryn(c, 10.2, -9, humor, morkare(har, 0.35), a.bryn)
    if a.frakn:
        for x, y in ((-5, 3.6), (-2.6, 5.4), (-0.6, 3.2), (-4, 7), (11.4, 6.2)):
            c.dot(x, y, 0.65, "#a8623c", 0.8)


def _bortre_oga(c, x, y, humor):
    """Pysslingens andra öga: lite smalare, eftersom ansiktet viker undan där."""
    if humor == "ledsen":
        c.form(oval(x, y + 0.6, 1.8, 2.3), "#2f241c", 0.6, skugga=0)
        c.dot(x + 0.5, y - 0.1, 0.65, "#ffffff", 1)
        c.strek([(x - 2.4, y - 0.6), (x, y - 1.8), (x + 2.2, y - 0.2)], 1.0)
    elif humor == "lycklig":
        c.strek([(x - 2.4, y + 1.6), (x + 0.2, y - 1.8), (x + 2.2, y + 1.6)], 1.7, spets=False)
    else:
        c.form(oval(x, y, 1.9, 2.8), "#2f241c", 0.7, skugga=0)
        c.dot(x + 0.5, y - 1.2, 0.85, "#ffffff", 1)
        if humor == "arg":
            c.strek([(x - 2.2, y - 1.8), (x + 2.4, y - 3.6)], 1.3)


def _bortre_bryn(c, x, y, humor, farg, tjock):
    lut = {"glad": -0.6, "ledsen": -2.0, "arg": 1.8, "lycklig": -0.6}[humor]
    y -= 1.6 if humor == "lycklig" else 0
    c.strek([(x - 2.2, y + lut * 0.7 + 0.4), (x, y - 0.8), (x + 2.1, y - lut * 0.7 + 1)], 1.6 * tjock, farg, 0.95)


def _pyssling_bak(c, a, humor):
    har = a.har or "#c4ab74"
    c.form([(-9.6, 2.6), (-10.4, -4.4), (-14.4, -8.8), (-19.6, -8.2), (-21.8, -3.4), (-19, 2.2), (-13, 4.2)], a.hud, 1.2, skugga=0.22)
    # Näsan och kinden skymtar på andra sidan
    c.form([(11, -2), (14.8, -1.2), (17.2, 1.4), (16.2, 4.4), (11.4, 5)], blanda(a.hud, HUDROD, 0.3), 1.15, skugga=0.12)
    f = mjuk([(0, -16.5), (9, -14), (12.9, -7), (13.6, 1), (13, 6.4), (9.6, 12), (3, 14.2), (-5, 13), (-11, 8.4), (-13.6, 1), (-13, -7), (-9, -14)])
    c.yta(f, a.hud)
    c.skugga(f, 0.2, streck=False)
    c.kontur(f, 1.25)
    with c.klipp(f):
        c.glaze(oval(11.6, 6.4, 2.6, 3.4), HUDROD, 0.8, 1.2)
    c.form(lurv([(0, -16.5), (8.4, -14.4), (9.4, -7), (7, 1), (6.4, 7), (2, 12.4), (-4.6, 13.2), (-10.6, 9.4), (-13.6, 2), (-13, -7), (-9, -14)], 2.8, c.rng), har, 1.2)
    K._harstreck(c, [[(x, -2), (x * 1.1 - 0.4, 8)] for x in (-9, -5.4, -1.6, 2.6)], har)
    c.form([(5.8, 2.8), (5, -4), (6.8, -9.4), (10.6, -9.2), (12, -3.6), (9.6, 2.8)], a.hud, 1.15, skugga=0.2)
    c.strek([(7.4, -6.4), (8, -1.4)], 0.65, opacity=0.55)


def _huvud_fram(c, a, humor):
    ln, hk, kd = a.lang, a.haka, a.kind
    har = a.har or "#8a6a4c"
    bryn = morkare(har, 0.25) if a.har else "#6b4a30"
    if a.har and a.harform in ("kort", "rufs"):
        c.form(lurv([(-9, -12), (-14.8, -5), (-14.8, 5), (-11, 10.6), (-6, 6), (-6, -9)], 3.0 if a.harform == "rufs" else 1.5, c.rng), har, 1.15)
    face = c.form([(0, -16.5), (8, -14.4), (12.2, -9.4), (11.8, -4.6), (13 + kd, 1), (11.8 + kd, 6.8), (10.6 + hk * 0.4, 12 + ln * 0.6), (8.8 + hk * 1.8, 17 + ln), (4 + hk * 1.4, 19.6 + ln),
                   (-2, 18.4 + ln * 0.8 + kd * 0.6), (-8.4, 13 + ln * 0.5 + kd * 1.4), (-12.2, 5.6), (-13.6, -3), (-12.4, -10.6), (-8, -15.2)], a.hud, 0, skugga=0)
    c.skugga(face, 0.22, streck=a.rynkor > 0)
    c.kontur(face, 1.25)
    with c.klipp(face):
        c.glaze(oval(-2.4, 7, 4.2, 3.0), HUDROD, a.rod, 1.4)
        c.glaze(oval(11, 6.4, 2.2, 2.6), HUDROD, a.rod, 1.2)
        if a.rynkor:
            c.strek([(2.4, 6), (0.6, 9), (1.4, 11.6)], 0.7, opacity=0.6)
    c.form([(-8.4, -4.4), (-12.4, -5.8), (-15.4, -1.8), (-14, 3.6), (-10.4, 5.8), (-8.2, 2.8)], blanda(a.hud, HUDROD, 0.2), 1.15, skugga=0.12)
    c.strek([(-9.8, -2.6), (-12.8, -1.6), (-11, 1.8)], 0.7, opacity=0.7)
    if a.har and a.harform in ("kort", "rufs", "flint"):
        c.form(lurv([(-9.2, -12), (-9.4, -5.4), (-7, 1.4), (-4.6, -3), (-4.2, -12)], 0.8, c.rng), har, 0.9, skugga=0.1)
    # Näsan: sidans linje, sedd snett, och näsvingen mot oss
    k = a.naslangd * 0.72
    sida = [(5.4 + (x - 10) * k, y * 1.02 + 0.4) for x, y in K.NASOR_SIDA[a.nasa]]
    c.form([*sida[:-2], (8.4, 10.2), (4.6, 9), (3.8, 5.4), (4.6, 0)], blanda(a.hud, HUDROD, 0.34), 1.3, skugga=0.12, utom=lambda x, y: x < 6.6 and y < 5.4)
    c.strek([(7.4, 8.2), (8.8, 7.4), (9.6, 8.6)], 0.8, opacity=0.75)
    if a.plaster:
        c.form([(-6.4, 3.4, 1), (0.6, 1.8, 1), (1.4, 5, 1), (-5.6, 6.6, 1)], "#f4e3c8", 0.8, skugga=0)
        c.dot(-2.4, 4.2, 0.5, "#a8623c", 0.7)
    if a.skaggform == "borst":
        c.form(lurv([(13, 9.6), (8, 9), (2.6, 9.8), (-0.6, 13), (5, 14.2), (12.4, 13)], 1.0, c.rng), ljusare(a.skagg, 0.12), 1.1, skugga=0.1)
    elif not a.skaggform:
        y = 12 + ln * 0.5
        if humor == "ledsen":
            c.strek([(0, y + 2), (4, y), (8.4, y + 1)], 1.0)
        elif humor == "arg":
            c.strek([(-0.6, y + 0.8), (8.8, y)], 1.2)
        elif humor == "lycklig":
            c.form([(-1.6, y - 1.8), (9.4, y - 1.2), (6.6, y + 2.8), (1.4, y + 2.8)], "#7a3226", 1.0, skugga=0)
        else:
            c.strek([(-1.2, y - 1.2), (3.6, y + 1), (8.8, y - 0.4)], 1.0)
    else:
        raise NotImplementedError(f"skägget {a.skaggform} är inte ritat snett än")
    K._oga(c, 1.6, -3.4, humor, 1, a.rynkor)
    x, y = 10.2, -3.6
    if humor == "ledsen":
        c.strek([(x - 1.7, y + 0.2), (x, y + 1.3), (x + 1.7, y + 0.1)], 1.2, spets=False)
    elif humor == "lycklig":
        c.strek([(x - 1.9, y + 1.2), (x, y - 1.3), (x + 1.8, y + 1.1)], 1.5, spets=False)
    else:
        c.dot(x, y, 1.35, opacity=1.0)
        lut = 1.0 if humor == "arg" else -0.3
        c.strek([(x - 1.9, y - 1.8 + lut), (x, y - 2.3), (x + 1.8, y - 1.5 - lut)], 0.85)
    K._bryn(c, 1.4, -8, 1, humor, bryn, a.bryn)
    lut = {"glad": -0.4, "ledsen": -2.0, "arg": 2.2, "lycklig": -0.4}[humor]
    for i in range(4):
        u = i / 3 * 2 - 1
        px, py = 10 + u * 2.3, -8.3 - lut * u * 0.7 + 0.7 * u * u
        c.strek([(px + 1.0, py + 0.9), (px - 0.6, py - 1.1 * a.bryn)], 1.1 * a.bryn, bryn, 0.95)


def _huvud_bak(c, a, humor):
    ln, kd = a.lang, a.kind
    har = a.har or "#8a6a4c"
    c.form([(-9.4, -4.4), (-13, -6), (-16.2, -2), (-14.6, 3.4), (-10.4, 5)], blanda(a.hud, HUDROD, 0.2), 1.1, skugga=0.16)
    # Näsans tipp och mustaschen skymtar bakom kinden
    k = a.naslangd
    c.form([(10.6, -3.6), (13.6, 0.4), (16.8 * k, 5.4), (16.2 * k, 8.4), (11, 9)], blanda(a.hud, HUDROD, 0.34), 1.2, skugga=0.12)
    if a.skaggform == "borst":
        c.form(lurv([(9.4, 8.6), (13.4, 9), (14.2, 11.8), (9.6, 12.6)], 0.9, c.rng), ljusare(a.skagg, 0.12), 1.0, skugga=0.1)
    c.form([(0, -16.5), (9.2, -14), (12.6, -7), (12.8 + kd, 1), (11.6 + kd, 8), (8.4, 14.4 + ln * 0.6), (3, 16.6 + ln * 0.5), (-3, 14.6), (-9.6, 9), (-12.8, 1), (-12.6, -7), (-9, -14)], a.hud, 1.35, skugga=0.22)
    if a.har:
        topp = [(0, -17), (7.4, -15), (8.4, -7)] if a.harform != "flint" else [(-2, 1), (6, -2), (7.4, -1)]
        c.form(lurv([*topp, (6, 1), (4.4, 7.6), (-1, 10), (-7.6, 9), (-12.4, 3), (-13.4, -5), (-9.6, -14)], 2.6 if a.harform == "rufs" else 1.2, c.rng), har, 1.2)
        K._harstreck(c, [[(x, 0), (x * 1.06, 6.4)] for x in (-9.6, -5.4, -1, 3)], har)
    c.form([(5, 3.4), (4.2, -2.6), (6.2, -6), (9.4, -5), (9.8, 0), (7.6, 4.6)], blanda(a.hud, HUDROD, 0.2), 1.1, skugga=0.16)
    c.strek([(6.6, -3.6), (7, 1)], 0.65, opacity=0.6)


# ---------------------------------------------------------------------------
# Hattarna, mesen och remmarna


def vante(farg, monster=None):
    def mon(c, p):
        if monster:
            monster(c, p)
        stickat()(c, p)

    def rita(c: Duk, vy: str):
        # Tummen står framåt åt vänster: rakt åt sidan härifrån, och bakom vanten när hen går bort
        if vy == "f45":
            c.form([(5, -17.4), (12, -26), (19.6, -31.8), (25.6, -29.8), (25.4, -23), (18.6, -16), (13, -11.4)], farg, 1.25, monster=mon)
        c.form([(-15.2, -11, 1), (-16.6, -23), (-19, -34), (-16, -43), (-6.4, -45.6), (2.4, -41.6), (6.8, -31.6), (11, -21), (14.6, -12, 1)], farg, 1.4, monster=mon)
        y = 0 if vy == "f45" else 3.4
        c.form([(-15.8, -3.2 + y * 0.5), (0, -7.5 + y), (15.8, -5 + y * 0.7), (16.6, -12.6), (0, -15.8 + y * 0.4), (-16.8, -11.4)], ljusare(farg, 0.2), 1.2, monster=randigt("blck", 2.9, 0.6, 0.5), skugga=0.15)
    return rita


def batmossa(farg="#66788a"):
    def rita(c: Duk, vy: str):
        if vy == "f45":
            c.form([(-16.8, -4, 1), (-17.8, -12), (-12, -22, 1), (0, -26.2), (12.2, -26.2, 1), (16.6, -16), (16.6, -7, 1), (2, -8)], farg, 1.5, skugga=0.28)
            c.form([(12.4, -20.4, 1), (17.4, -13.6), (17.4, -6, 1), (11.8, -5.8, 1)], ljusare(farg, 0.06), 1.2, skugga=0.2)
            c.form([(-17.8, -2.8, 1), (-18.8, -10.6), (-7, -14.4), (4, -18), (12.4, -20.4, 1), (12.8, -13), (11.8, -5.8, 1), (-2, -5.8)], ljusare(farg, 0.14), 1.3, skugga=0.16)
            c.form(oval(12.2, -13.6, 2.1, 2.8), "#3f66a0", 0.5, skugga=0)
            c.form(oval(12.2, -13.6, 1.0, 1.4), "#e6bf45", 0, skugga=0)
        else:
            c.form([(-16.6, -4.6, 1), (-16.4, -14), (-11.6, -25.6, 1), (0, -26), (12.2, -23, 1), (17.6, -12), (17, -5, 1), (0, -5)], farg, 1.5, skugga=0.28)
            c.form([(-11.8, -18.6, 1), (-17.2, -11), (-17.6, -2.8, 1), (-11.6, -0.8, 1)], ljusare(farg, 0.06), 1.2, skugga=0.2)
            c.form([(-11.8, -18.6, 1), (-2, -15.6), (8, -16.6), (17, -18.4, 1), (18.6, -11), (17.4, -3.6, 1), (3, -1.4), (-11.6, -0.8, 1), (-11.4, -9)], ljusare(farg, 0.14), 1.3, skugga=0.16)
    return rita


def mes(vy: str):
    """Tändsticksasken som en låda i tre led, och stickorna i den."""
    def rita(c: Duk):
        def p(fram, hoger, y):
            return bild(vy, fram, hoger, y, SAK)
        for s in (-1, 1) if vy == "f45" else (1, -1):
            a, b = p(-3, s * 9, 18), p(-1.5, s * 9.4, -22)
            c.skaft(a, b, 2.6, "#dcc08c")
            c.form(oval(b[0], b[1] - 1, 2.7, 3.8), "#a8382c", 1.0, skugga=0.15)
        for y in (-11, -1):
            c.strek([p(-2, 9, y), p(-2, -9, y)], 1.6, "#cdb27a", spets=False)
        gul, brun, fram, bak, w, y0, y1 = "#d9b55a", "#6d4a38", -2, -24, 13, 11, 18.4

        def sida(q, t0=0.0, t1=1.0):
            a, b = q
            return [(*p(*a, y0 + (y1 - y0) * t0), 1), (*p(*b, y0 + (y1 - y0) * t0), 1), (*p(*b, y0 + (y1 - y0) * t1), 1), (*p(*a, y0 + (y1 - y0) * t1), 1)]
        c.form([(*p(fram, -w, y0), 1), (*p(fram, w, y0), 1), (*p(bak, w, y0), 1), (*p(bak, -w, y0), 1)], ljusare(gul, 0.2), 1.0, skugga=0)
        hoger = ((bak, w), (fram, w))
        rakt = ((fram, w), (fram, -w)) if vy == "f45" else ((bak, -w), (bak, w))
        for q in (hoger, rakt):
            c.form(sida(q), gul, 1.25, skugga=0.1)
        c.form(sida(hoger, 0.42, 0.88), brun, 0.7, skugga=0)
        if vy == "b45":
            c.form(sida(rakt, 0.66, 1.0), brun, 0.8, skugga=0)
            x, y = p(bak, 0, y0 + 2.6)
            c.form(oval(x, y, 2.3, 2.3), "hallon", 0.7, skugga=0)
        c.strek([p(-3, 9, 2), p(bak + 2, w - 1, y0)], 1.1, "#8a6f42")
    return rita


def rem(vy: str, m: Matt):
    def rita(c: Duk):
        if vy == "b45":
            c.dot(0, m.topp, 0.2, opacity=0.01)
            return
        bal = Bal(m, False)
        h = m.fall - m.topp
        for s in (-1, 1):
            topp = bild(vy, 0, s * m.axelbredd * 0.62, m.topp + 1.4)
            c.band([topp, bal.punkt(vy, s * 38, m.topp + h * 0.3), bal.punkt(vy, s * 62, m.topp + h * 0.48), bal.punkt(vy, s * (92 if s > 0 else 125), m.topp + h * 0.62)], 1.9, "#cdb27a", 0.8)
    return rita
