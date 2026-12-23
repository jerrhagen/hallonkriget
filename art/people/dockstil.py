"""
Ritandet för klippdockorna: samma tusch och akvarell som husen, i figurens storlek. Konturen dras i
några penndrag som darrar, är tjockare på skuggsidan och inte riktigt möts. Skuggan är streckad och
färgen når inte ända ut mot ljuset. Bygger på svglib men i figurens egna mått: origo är fötterna (eller
greppet, för verktyg), y uppåt är negativt, 1 enhet = 1 px i 1×.

En punkt (x, y) ligger på en mjuk kurva. En punkt (x, y, 1) är ett hörn.
"""
from __future__ import annotations

import math
import random

from svglib import Canvas, Noise1D, col, ellipse_points, smooth_path, wobble

BLACK = "blck"
RAM = 130  # hälften av dukens sida, i 1×
TUNN = 0.92  # konturernas tjocklek mot det som står i ritfunktionerna


def blanda(a: str, b: str, t: float) -> str:
    """Färgen mellan a och b."""
    ca, cb = col(a).lstrip("#"), col(b).lstrip("#")
    return "#" + "".join(
        f"{round(int(ca[i:i + 2], 16) * (1 - t) + int(cb[i:i + 2], 16) * t):02x}" for i in (0, 2, 4))


def morkare(f: str, t: float = 0.25) -> str:
    return blanda(f, "#2f2620", t)


def ljusare(f: str, t: float = 0.25) -> str:
    return blanda(f, "#fdf7e6", t)


def _catmull(p0, p1, p2, p3, t):
    t2, t3 = t * t, t * t * t
    return tuple(0.5 * (2 * p1[k] + (p2[k] - p0[k]) * t + (2 * p0[k] - 5 * p1[k] + 4 * p2[k] - p3[k]) * t2
                        + (3 * p1[k] - p0[k] - 3 * p2[k] + p3[k]) * t3) for k in (0, 1))


def mjuk(points, closed: bool = True, step: float = 2.2) -> list[tuple[float, float]]:
    """Tätt samplad kurva genom punkterna, med hörn där punkten har en trea."""
    n = len(points)
    if n < 3:
        return [(p[0], p[1]) for p in points]
    out = []
    corner = [len(p) > 2 and bool(p[2]) for p in points]
    for i in range(n if closed else n - 1):
        p1, p2 = points[i], points[(i + 1) % n]
        p0 = p1 if corner[i] or (not closed and i == 0) else points[(i - 1) % n]
        p3 = p2 if corner[(i + 1) % n] or (not closed and i + 2 >= n) else points[(i + 2) % n]
        k = max(1, int(math.dist(p1[:2], p2[:2]) / step))
        for j in range(k):
            out.append(_catmull(p0, p1, p2, p3, j / k))
    if not closed:
        out.append(tuple(points[-1][:2]))
    return out


def oval(cx, cy, rx, ry, rot=0.0, n=20):
    return ellipse_points(cx, cy, rx, ry, n=n, rot=rot)


def spegla(points):
    return [(-p[0], *p[1:]) for p in points]


class Duk(Canvas):
    """En duk med origo i mitten av nederkanten. Allt ritas i figurens mått."""

    def __init__(self, seed: int, fx: float = 0.42, ner: int = 40):
        """ner är hur långt under origo duken når; verktyg behöver mer än kroppar."""
        super().__init__(RAM * 2, RAM * 2, seed, fx=fx)
        self.ner = ner
        self.ljus = (0.55, -0.83)     # åt vilket håll ljuset finns; klippdockan speglas, så hon har det alltid framför sig
        self._klippt = 0
        self._ruta = [1e9, 1e9, -1e9, -1e9]

    def _matt(self, pts, marg: float = 1.0) -> None:
        """Håller reda på hur stor bilden blir. Det som är klippt räknas inte."""
        if self._klippt:
            return
        r = self._ruta
        for p in pts:
            r[0], r[1], r[2], r[3] = min(r[0], p[0] - marg), min(r[1], p[1] - marg), max(r[2], p[0] + marg), max(r[3], p[1] + marg)

    def to_svg(self) -> str:
        """Bara så stor som det som är ritat: en liten bild går mycket fortare att rita. Flyttade grupper mäts inte."""
        x0, y0, x1, y1 = -RAM, -RAM * 2 + self.ner, RAM, self.ner
        if self._ruta[0] < 1e9 and not any("transform=" in b for b in self.body):
            x0, y0 = max(x0, math.floor(self._ruta[0]) - 5), max(y0, math.floor(self._ruta[1]) - 5)
            x1, y1 = min(x1, math.ceil(self._ruta[2]) + 5), min(y1, math.ceil(self._ruta[3]) + 5)
        return (
            f'<svg xmlns="http://www.w3.org/2000/svg" width="{x1 - x0}" height="{y1 - y0}" '
            f'viewBox="{x0} {y0} {x1 - x0} {y1 - y0}">\n<defs>{"".join(self.defs)}\n</defs>\n'
            + "\n".join(self.body) + "\n</svg>\n")

    def ink(self, points, *arg, **kw) -> None:
        self._matt(points, 3)
        super().ink(points, *arg, **kw)

    def dot(self, x, y, r, *arg, **kw) -> None:
        self._matt([(x, y)], r + 1)
        super().dot(x, y, r, *arg, **kw)

    def glaze(self, points, color, opacity=0.35, blur=3.0) -> None:
        self._matt(points, 2 * blur)
        super().glaze(points, color, opacity, blur)

    # --- pennan ---------------------------------------------------------------

    def _penna(self, pts, bredd, farg=BLACK, opacity=0.95, spets=3.5, ut=0) -> None:
        """
        Ett penndrag. bredd är en siffra, darret och trycket läggs på här: linjen smalnar av de sista spets
        enheterna. ut är 1 eller -1 när linjen är en kontur (vilken sida som är utsidan) och 0 annars; en
        kontur är tjockare där den vetter mot skuggan.
        """
        n = len(pts)
        if n < 2:
            return
        self._matt(pts, bredd + 1)
        brus, off = Noise1D(self.rng), self.rng.uniform(0, 40)
        langd = sum(math.dist(pts[i], pts[i + 1]) for i in range(n - 1)) or 1.0
        spets = min(spets, langd * 0.45)
        v, h, d = [], [], 0.0
        for i, p in enumerate(pts):
            if i:
                d += math.dist(pts[i - 1], p)
            a, b = pts[max(0, i - 1)], pts[min(n - 1, i + 1)]
            tx, ty = b[0] - a[0], b[1] - a[1]
            ln = math.hypot(tx, ty) or 1.0
            nx, ny = -ty / ln, tx / ln
            w = bredd * (1 + 0.38 * brus(off + d * 0.17))
            if ut:
                w *= 1 + 0.32 * ut * (nx * self.ljus[0] + ny * self.ljus[1])
            if spets > 0:
                w *= min(1.0, 0.3 + 0.7 * d / spets, 0.3 + 0.7 * (langd - d) / spets)
            w = max(w, 0.22)
            v.append((p[0] + nx * w / 2, p[1] + ny * w / 2))
            h.append((p[0] - nx * w / 2, p[1] - ny * w / 2))
        self.body.append(f'<path d="{smooth_path(v + h[::-1], True)}" fill="{col(farg)}" opacity="{opacity:.2f}"/>')

    def kontur(self, pts, bredd: float = 1.3, farg: str = BLACK, utom=None, amp: float = 0.55) -> None:
        """Konturen runt en sluten form, i ett till fyra drag. utom(x, y) sant: där lyfts pennan."""
        n = len(pts)
        yta = sum(pts[i][0] * pts[(i + 1) % n][1] - pts[(i + 1) % n][0] * pts[i][1] for i in range(n))
        ut = 1 if yta > 0 else -1
        k = self.rng.randrange(n)
        if utom:
            k = next((i for i in range(n) if utom(*pts[i]) and not utom(*pts[(i + 1) % n])), k)
        slinga = [pts[(k + i) % n] for i in range(n + 1)]
        omkrets = sum(math.dist(slinga[i], slinga[i + 1]) for i in range(n))
        skakig = wobble(slinga, self.rng, amp=min(amp, omkrets * 0.02), step=2.4, freq=0.15)
        drag, nu = [], []
        for p in skakig:
            if utom and utom(*p):
                drag, nu = drag + [nu], []
            else:
                nu.append(p)
        drag.append(nu)
        for d in drag:
            if len(d) < 2:
                continue
            ln = sum(math.dist(d[i], d[i + 1]) for i in range(len(d) - 1))
            delar = 1 if ln < 26 else 2 if ln < 90 else 3
            gr = [0, *(round(len(d) * (i + self.rng.uniform(-.12, .12)) / delar) for i in range(1, delar)), len(d)]
            for a, b in zip(gr, gr[1:]):
                self._penna(d[max(0, a - 1):b + 1], bredd * self.rng.uniform(0.92, 1.08), farg, ut=ut, spets=2.2 if ln < 26 else 4)

    # --- former ---------------------------------------------------------------

    def yta(self, pts, farg: str, wet: float = 0.45, fyll=None) -> None:
        """
        Akvarell utan kontur. pts är redan samplade. Färgen glider mot skuggan, så att en ljus kant blir kvar mot
        ljuset. fyll är en större yta att måla när kanten ska vara täckt, som i lederna.
        """
        # Botten är halvvägs mot färgen i stället för rent papper: små figurer behöver mättnad mot gräset
        self._matt(pts, 1)
        botten = blanda("papper", farg, 0.5)
        if not fyll:
            self.raw(f'<path d="{smooth_path(pts, True)}" fill="{botten}"/>')
        with self.klipp(pts):
            if fyll:
                self.raw(f'<path d="{smooth_path(fyll, True)}" fill="{botten}"/>')
            dx, dy = self.ljus[0] * -0.75, self.ljus[1] * -0.75
            self.wash(fyll or [(x + dx, y + dy) for x, y in pts], farg, wet=wet, grain=0.9, offset=0.5, wobble_amp=1.2, solid=False)

    def form(self, points, farg: str, ink: float = 1.5, monster=None, skugga: float = 0.28, wet: float = 0.45, utom=None):
        """En fylld form: akvarell, mönster, streckad skugga, kontur. utom: där konturen inte ritas."""
        pts = mjuk(points)
        self.yta(pts, farg, wet)
        if monster:
            with self.klipp(pts):
                monster(self, pts)
        if skugga:
            self.skugga(pts, skugga)
        if ink:
            self.kontur(pts, ink * TUNN, utom=utom)
        return pts

    def skugga(self, pts, styrka: float = 0.28, dx: float | None = None, dy: float | None = None, streck: bool = True) -> None:
        """Skuggan är formen minus samma form förskjuten mot ljuset: en tunn lavering och streck ovanpå."""
        xs, ys = [p[0] for p in pts], [p[1] for p in pts]
        w, h = max(xs) - min(xs), max(ys) - min(ys)
        dx = self.ljus[0] * -0.24 if dx is None else dx
        dy = self.ljus[1] * -0.14 if dy is None else dy
        big = smooth_path([(x - w * dx, y - h * dy) for x, y in pts], True)
        pad = f"M{min(xs) - 9:.1f},{min(ys) - 9:.1f}h{w + 18:.1f}v{h + 18:.1f}h{-w - 18:.1f}Z"
        cid = self._id("sk")
        self.defs.append(f'<clipPath id="{cid}"><path clip-rule="evenodd" d="{pad} {big}"/></clipPath>')
        with self.klipp(pts):
            self.raw(f'<path d="{pad} {big}" fill="{col("skugga")}" fill-rule="evenodd" opacity="{styrka * 0.55:.2f}"/>')
            if streck and min(w, h) > 5:
                self.body.append(f'<g clip-path="url(#{cid})">')
                self.streckning(min(xs), min(ys), max(xs), max(ys), opacity=min(0.75, styrka * 1.9))
                self.body.append("</g>")

    def streckning(self, x0, y0, x1, y1, tat: float = 2.5, bredd: float = 0.6, opacity: float = 0.5) -> None:
        """Snedstreck över en ruta. Klipp till ytan som ska skuggas."""
        h, lut = y1 - y0, 0.62
        x = x0 - 2
        while x < x1 + h * lut + 2:
            a, b = (x + self.rng.uniform(-.5, .5), y0 - 1), (x - h * lut, y1 + 1)
            m = ((a[0] + b[0]) / 2 + self.rng.uniform(-.7, .7), (a[1] + b[1]) / 2)
            self._penna(mjuk([a, m, b], closed=False, step=5), bredd, opacity=opacity * self.rng.uniform(0.7, 1.0))
            x += tat * self.rng.uniform(0.75, 1.3)

    def klipp(self, pts):
        cid = self._id("cl")
        self.defs.append(f'<clipPath id="{cid}"><path d="{smooth_path(pts, True)}"/></clipPath>')
        return _Klipp(self, cid)

    def strek(self, points, bredd: float = 1.2, farg: str = BLACK, opacity: float = 0.92, spets: bool = True,
              amp: float = 0.45) -> None:
        pts = wobble(mjuk(points, closed=False), self.rng, amp=amp, step=2.6, freq=0.15)
        self._penna(pts, bredd * (0.95 if bredd < 2 else 1), farg, opacity, spets=4 if spets else 0)

    def band(self, points, bredd: float, farg: str, ink: float = 1.0, rund: bool = False) -> None:
        """Ett band (rem, skaft, snöre) med kontur på båda sidor. rund: ändarna är runda och har kontur, som en svans."""
        pts = mjuk(points, closed=False)
        ut = bredd + ink * 1.7
        self.ink(pts, width=ut, color=BLACK, taper=False, opacity=1.0, amp=0.3, jitter=0.12)
        if rund:
            for x, y in (pts[0], pts[-1]):
                self.dot(x, y, ut / 2, BLACK, 1)
        self.ink(pts, width=bredd, color=farg, taper=False, opacity=1.0, amp=0.3, jitter=0.1)
        if rund:
            for x, y in (pts[0], pts[-1]):
                self.dot(x, y, bredd / 2, farg, 1)

    def skaft(self, a, b, bredd: float = 3.0, farg: str = "#b08a5c") -> None:
        """Ett träskaft med ljus sida och en kvist."""
        self.band([a, b], bredd, farg, ink=1.05)
        dx, dy = b[0] - a[0], b[1] - a[1]
        ln = math.hypot(dx, dy) or 1
        nx, ny = -dy / ln * bredd * 0.22, dx / ln * bredd * 0.22
        self.ink([(a[0] + nx + dx * .06, a[1] + ny + dy * .06), (b[0] + nx - dx * .06, b[1] + ny - dy * .06)],
                 width=0.7, color="#7a5a38", opacity=0.6, amp=0.4)

    def lank(self, vanster, hoger, farg, ink=1.5, monster=None, skugga=0.25, topp=None, botten=None, wet=0.35, rak=False) -> list:
        """
        En arm- eller bendel. vanster och hoger är sidorna uppifrån och ner; ändarna rundas så att de täcker leden.
        Konturen ritas bara längs sidorna, så att armbågar och knän går ihop. topp och botten: bredden på strecket
        över änden, när det ska synas (axeln på en skjorta, armbågen när armen är böjd). rak: nederänden är avskuren.
        """
        def bage(a, b, upp):
            mx, my, r = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2, math.dist(a[:2], b[:2]) / 2
            v0 = math.atan2(a[1] - my, a[0] - mx)
            return [(mx + r * math.cos(v0 + math.pi * i / 7), my + r * math.sin(v0 + math.pi * i / 7)) for i in range(1, 7)]
        v, h = mjuk(vanster, closed=False), mjuk(hoger, closed=False)
        ovan, under = bage(v[0], h[0], True), [] if rak else bage(h[-1], v[-1], False)
        pts = v[::-1] + ovan + h + under
        # Ingen ljus kant i lederna, bara längs den ljusa sidan
        y0, y1 = min(q[1] for q in pts) - 4, max(q[1] for q in pts) + 4
        kant = [(x - 0.7, y) for x, y in h]
        self.yta(pts, farg, wet, fyll=[(v[-1][0] - 3, y1), *[(x - 2, y) for x, y in v[::-1]], (v[0][0] - 3, y0), (kant[0][0], y0), *kant, (kant[-1][0], y1)])
        if monster:
            with self.klipp(pts):
                monster(self, pts)
        if skugga:
            self.skugga(pts, skugga, dy=0.02)
        for sida, ut in ((v, -1), (h, 1)):
            self._penna(wobble(sida, self.rng, amp=0.5, step=2.4, freq=0.15), ink * TUNN, ut=ut, spets=1.2)
        if topp:
            self.strek([v[0], *ovan, h[0]], topp, spets=False)
        if botten:
            self.strek([h[-1], *under, v[-1]], botten)
        return pts

    def lem(self, x, y0, y1, w0, w1, farg, ink=1.5, monster=None, topp=True, botten=False, skugga=0.25) -> None:
        """En rak lem från y0 till y1, w0 bred upptill och w1 nertill."""
        self.lank([(x - w0 / 2, y0), (x - (w0 + w1) / 4, (y0 + y1) / 2), (x - w1 / 2, y1)], [(x + w0 / 2, y0), (x + (w0 + w1) / 4, (y0 + y1) / 2), (x + w1 / 2, y1)],
                  farg, ink, monster, skugga, ink if topp else None, ink if botten else None)


class _Klipp:
    def __init__(self, duk, cid):
        self.duk, self.cid = duk, cid

    def __enter__(self):
        self.duk.body.append(f'<g clip-path="url(#{self.cid})">')
        self.duk._klippt += 1
        return self.duk

    def __exit__(self, *exc):
        self.duk.body.append("</g>")
        self.duk._klippt -= 1


# ---------------------------------------------------------------------------
# Tyger: funktioner som ritar inom en klippt yta

def _box(pts):
    xs, ys = [p[0] for p in pts], [p[1] for p in pts]
    return min(xs), min(ys), max(xs), max(ys)


def randigt(farg, avstand=5.0, bredd=1.8, opacity=0.8, lutning=0.0):
    """Lodräta ränder."""
    def rita(c, pts):
        x0, y0, x1, y1 = _box(pts)
        x = x0 + avstand * 0.5
        while x < x1 + 4:
            c.ink([(x, y0 - 2), (x + lutning + c.rng.uniform(-.6, .6), (y0 + y1) / 2), (x, y1 + 2)], width=bredd, color=farg, opacity=opacity * c.rng.uniform(.8, 1),
                  taper=False, amp=1.6)
            x += avstand
    return rita


def tvarrandigt(farg, avstand=6.0, bredd=3.0, opacity=0.9):
    def rita(c, pts):
        x0, y0, x1, y1 = _box(pts)
        y = y0 + avstand * 0.6
        while y < y1 + 3:
            c.ink([(x0 - 2, y), ((x0 + x1) / 2, y + 1.6 + c.rng.uniform(-.6, .6)), (x1 + 2, y)], width=bredd, color=farg, opacity=opacity * c.rng.uniform(.8, 1),
                  taper=False, amp=1.6)
            y += avstand
    return rita


def rutigt(farg, avstand=6.5, bredd=2.4, opacity=0.55):
    def rita(c, pts):
        randigt(farg, avstand, bredd, opacity)(c, pts)
        tvarrandigt(farg, avstand, bredd, opacity)(c, pts)
    return rita


def prickigt(farg, avstand=6.5, r=1.25, opacity=0.95):
    def rita(c, pts):
        x0, y0, x1, y1 = _box(pts)
        y, rad = y0 + 2, 0
        while y < y1:
            x = x0 + (avstand / 2 if rad % 2 else 1)
            while x < x1:
                c.dot(x + c.rng.uniform(-.5, .5), y + c.rng.uniform(-.5, .5), r, color=farg, opacity=opacity)
                x += avstand
            y += avstand * 0.8
            rad += 1
    return rita


def stickat(farg=BLACK, opacity=0.28):
    """Små v:n, som maskor."""
    def rita(c, pts):
        x0, y0, x1, y1 = _box(pts)
        y = y0
        while y < y1 + 3:
            x = x0
            while x < x1 + 3:
                c.ink([(x, y), (x + 1.4, y + 2.2), (x + 2.8, y)], width=0.6, color=farg, opacity=opacity, amp=0.1)
                x += 3.6
            y += 3.4
    return rita


def flera(*monster):
    def rita(c, pts):
        for m in monster:
            m(c, pts)
    return rita


def lapp(c: Duk, x, y, w, h, farg, rot=0.1) -> None:
    """En påsydd lapp med stygn."""
    ca, sa = math.cos(rot), math.sin(rot)
    q = [(x + (dx * ca - dy * sa), y + (dx * sa + dy * ca), 1)
         for dx, dy in [(-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2)]]
    c.form(q, farg, ink=0.8, skugga=0)
    for i in range(4):
        a, b = q[i], q[(i + 1) % 4]
        for t in (0.3, 0.7):
            px, py = a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t
            ox, oy = (px - x) * 0.22, (py - y) * 0.22
            c.strek([(px - ox, py - oy), (px + ox, py + oy)], 0.7, spets=False)


def lurv(points, langd: float = 2.6, rng=None, tat: float = 2.6, ner: float = 0.5, seed: int = 7):
    """
    Gör kanten på en form hårig: tofsar som sticker ut, och drar sig neråt (ner 0..1). Punkterna är som till
    form; svaret också. En punkt med en etta (hörn) lämnas slät fram till nästa hörn.
    """
    rng = rng or random.Random(seed)
    pts = mjuk(points, step=tat)
    n = len(pts)
    yta = sum(pts[i][0] * pts[(i + 1) % n][1] - pts[(i + 1) % n][0] * pts[i][1] for i in range(n))
    ut = 1 if yta > 0 else -1
    svar = []
    for i, p in enumerate(pts):
        a, b = pts[i - 1], pts[(i + 1) % n]
        tx, ty = b[0] - a[0], b[1] - a[1]
        ln = math.hypot(tx, ty) or 1
        nx, ny = ut * ty / ln, -ut * tx / ln
        if i % 2 or ny < -0.75:
            svar.append(p)
        else:
            k = langd * rng.uniform(0.35, 1.1)
            svar.append((p[0] + nx * k, p[1] + ny * k + k * ner, 1))
    return svar
