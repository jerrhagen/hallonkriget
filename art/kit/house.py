"""
Huset. En `House` är en kort beskrivning (mått, form, väggar, tak, öppningar) som ritas antingen
färdig (`draw`) eller som stomme (`draw_frame`) i lägrets utförande.

Mått i pixlar vid 1× (128 px per ruta). Husets egna koordinater är (x, d, h): x åt höger längs
framväggen, d bakåt från framväggen, h upp från marken. Projektionen är den som hönshuset satte:
en enhet bakåt blir 0,34 åt höger och 0,94 uppåt i bilden, och höjder ritas rakt upp.

Former (`form`):
    gavel       gaveln framåt, nocken bakåt, båda takfallen syns
    langsida    långsidan framåt, nocken i sidled, högra gaveln syns snett
    pulpet      ett fall mot betraktaren: `wall` är höjden fram, `wall + rise` baktill
    halvtak_v   ett fall åt vänster: `wall` är höjden till vänster, `wall + rise` till höger
    halvtak_h   ett fall åt höger: `wall` är höjden till höger, `wall + rise` till vänster
"""
from __future__ import annotations

import math
from contextlib import nullcontext
from dataclasses import dataclass, field
from typing import Callable

from svglib import Point, densify, ellipse_points, smooth_path, translate

from kit import bitar, liv
from kit.roofs import RIDGE, ROOFS
from kit.sheet import Sheet, Surface
from kit.walls import WALLS, stones

KX, KY = 0.342, -0.94


def pick(c: Sheet, value):
    """Ett värde som skiljer mellan lägren skrivs {"torpet": …, "storgarden": …}."""
    if isinstance(value, dict) and "torpet" in value:
        return value[c.f.id]
    return value


# ---------------------------------------------------------------------------
# Öppningar. u är mitten, i pixlar från väggens vänsterkant. wall är "front" eller "side".


@dataclass
class Window:
    u: float
    v: float                      # underkant över marken
    w: float = 22
    h: float = 24
    panes: tuple[int, int] = (2, 3)
    curtain: str | None = None    # färg
    pot: bool = False             # pelargon i fönstret
    shutters: str | None = None   # färg på luckor
    broken: bool = False          # en ruta lagad med en bräda (bara på Torpet)
    wall: str = "front"


@dataclass
class Door:
    u: float
    w: float = 27
    h: float = 54
    v: float = 0                  # tröskelns höjd
    color: object = None          # None = lägrets dörrfärg
    style: str = "brad"           # brad, spegel, delad (övre halvan öppen)
    step: bool = True
    window: bool = False
    wall: str = "front"


@dataclass
class Gate:
    """Port eller öppning. leaves: 0 = ingen dörr, 1 = stängd, 2 = öppen på vid gavel, 3 = vänster öppen."""
    u: float
    w: float = 60
    h: float = 60
    v: float = 0
    leaves: int = 1
    color: object = None
    inside: Callable | None = None   # inside(c, surface, u0, u1, v0, v1): det som syns i öppningen
    wall: str = "front"
    infart: bool = False             # man kör rakt in, så porten ligger i marknivå som i ett öppet skjul


@dataclass
class Hatch:
    """Lucka på loftet. open visar mörker, och hö som tittar ut om hay är True. Är höet en vara står den där: ("ho", "in", 3)."""
    u: float
    v: float
    w: float = 24
    h: float = 22
    open: bool = True
    hay: bool | tuple = False
    wall: str = "front"


@dataclass
class Chimney:
    t: float                      # var längs nocken, 0–1
    w: float = 17
    h: float = 34                 # höjd över nocken
    d: float = 16
    kind: object = "tegel"        # tegel, sten, puts
    lean: object = 0.0            # lutning, pixlar i sidled vid toppen
    drop: float = 0.0             # hur långt ner på takfallet, 0–1


@dataclass
class House:
    x: float                      # främre vänstra hörnet i bilden
    y: float                      # markens höjd i bilden vid framväggen
    w: float
    d: float
    wall: float
    rise: float
    form: str = "gavel"
    walls: object = "panel"
    roof: object = "span"
    wall_color: object = None
    wall_dark: object = None
    roof_color: object = None
    openings: list = field(default_factory=list)
    chimneys: list = field(default_factory=list)
    base: float = 6               # grundens höjd, 0 = ingen
    overhang: float = 8
    corners: bool | None = None   # knutbrädor; None = ja för målad panel
    gable_boards: bool = True     # vindskivor
    open_front: bool = False      # bara stolpar fram (farstukvist, vagnslider)
    shadow: bool = True
    upp: float = 0                # så högt över marken väggens fot är: ett loft, en kvarn på sin bock, en huv på ett tak. Slagskuggan räknas därifrån
    seed: str = "hus"
    lean: float | None = None     # egen lutning; None = lägrets

    # --- geometri --------------------------------------------------------------

    def _bind(self, c: Sheet) -> None:
        self.c = c
        self.sag = c.f.sag
        self._lean = c.f.lean if self.lean is None or c.f.wear < 0.5 else self.lean

    def P(self, x: float, d: float, h: float) -> Point:
        return self.c.warp(self.x + x + KX * d + self._lean * h, self.y + KY * d - h)

    def top(self, x: float, d: float) -> float:
        """Väggens överkant (takets undersida) i en punkt."""
        e, r = self.wall, self.rise
        if self.form == "gavel":
            return e + r * (1 - abs(x - self.w / 2) / (self.w / 2))
        if self.form == "langsida":
            return e + r * (1 - abs(d - self.d / 2) / (self.d / 2))
        if self.form == "pulpet":
            return e + r * d / self.d
        if self.form == "halvtak_v":
            return e + r * x / self.w
        return e + r * (1 - x / self.w)

    def front(self) -> Surface:
        return Surface(lambda u, v: self.P(u, 0, v), self.w, self.wall)

    def side(self) -> Surface:
        return Surface(lambda u, v: self.P(self.w, u, v), self.d, self.wall)

    def surface(self, name: str) -> Surface:
        return self.front() if name == "front" else self.side()

    def front_poly(self) -> list[Point]:
        w = self.w
        pts = [(0, 0), (w, 0), (w, self.top(w, 0))]
        if self.form == "gavel":
            pts.append((w / 2, self.top(w / 2, 0)))
        return pts + [(0, self.top(0, 0))]

    def side_poly(self) -> list[Point]:
        d = self.d
        pts = [(0, 0), (d, 0), (d, self.top(self.w, d))]
        if self.form == "langsida":
            pts.append((d / 2, self.top(self.w, d / 2)))
        return pts + [(0, self.top(self.w, 0))]

    def _roof_plane(self, corner: Callable[[float, float], tuple[float, float, float]], sag_v: bool = True) -> Surface:
        """corner(a, b) ger (x, d, h) för a längs nocken och b från takfot till nock, båda 0–1."""
        def raw(a, b):
            x, d, h = corner(a, b)
            hang = self.sag * (self.w if self.form in ("langsida", "pulpet") else self.d) * math.sin(math.pi * min(1, max(0, a)))
            return self.P(x, d, h + 3 - hang * (0.35 + 0.65 * b))
        w = math.dist(raw(0, 0), raw(1, 0))
        h = math.dist(raw(0, 0), raw(0, 1))
        return Surface(lambda u, v: raw(u / w, v / h), w, h)

    def slopes(self) -> list[tuple[str, Surface]]:
        """Takfallen i den ordning de ritas: namn och yta."""
        o, w, d, e, r = self.overhang, self.w, self.d, self.wall, self.rise
        ln = lambda a, b, t: a + (b - a) * t  # noqa: E731
        if self.form == "gavel":
            k = r / (w / 2)
            return [
                ("left", self._roof_plane(lambda a, b: (ln(-o, w / 2, b), ln(-o, d + o, a), ln(e - o * k, e + r, b)))),
                ("right", self._roof_plane(lambda a, b: (ln(w + o, w / 2, b), ln(-o, d + o, a), ln(e - o * k, e + r, b)))),
            ]
        if self.form == "langsida":
            k = r / (d / 2)
            return [
                ("back", self._roof_plane(lambda a, b: (ln(-o, w + o, a), ln(d + 2, d / 2, b), ln(e - 2 * k, e + r, b)))),
                ("front", self._roof_plane(lambda a, b: (ln(-o, w + o, a), ln(-o, d / 2, b), ln(e - o * k, e + r, b)))),
            ]
        if self.form == "pulpet":
            k = r / d
            return [("front", self._roof_plane(lambda a, b: (ln(-o, w + o, a), ln(-o, d + o, b), ln(e - o * k, e + r + o * k, b))))]
        k = r / w
        if self.form == "halvtak_v":
            return [("left", self._roof_plane(lambda a, b: (ln(-o, w + 1, b), ln(-o, d + o, a), ln(e - o * k, e + r, b))))]
        return [("right", self._roof_plane(lambda a, b: (ln(w + o, -1, b), ln(-o, d + o, a), ln(e - o * k, e + r, b))))]

    def ridge(self, t: float) -> Point:
        """En punkt på nocken, t = 0–1 (framifrån och bakåt, eller från vänster till höger)."""
        s = self.slopes()[-1][1]
        return s.at(s.w * t, s.h)

    def render(self, c: Sheet, **frame_options) -> "House":
        """Färdigt hus eller stomme, efter vad arket säger."""
        return self.draw_frame(c, **frame_options) if c.frame else self.draw(c)

    # --- det färdiga huset -------------------------------------------------------

    def foten(self) -> list:
        """Där grunden möter marken: framväggen och högra sidan."""
        b = -self.base
        return [(self.P(0, 0, b), self.P(self.w, 0, b), "fram"), (self.P(self.w, 0, b), self.P(self.w, self.d, b), "sida")]

    def omfattar(self, p: Point, over: float = 0, vid: float = 0) -> bool:
        """Sitter punkten på huset i bilden? over är hur långt ovanför väggens fot den måste vara, vid en marginal åt alla håll."""
        P, w, d = self.P, self.w, self.d
        prov = [p] if not vid else [(p[0] + a, p[1] + b) for a, b in ((0, 0), (vid, 0), (-vid, 0), (0, vid), (0, -vid))]
        poly = [[P(0, 0, over), P(w, 0, over), P(w, 0, self.top(w, 0)), P(w / 2, 0, self.top(w / 2, 0)), P(0, 0, self.top(0, 0))],
                [P(w, 0, over), P(w, d, over), P(w, d, self.top(w, d)), P(w, d / 2, self.top(w, d / 2)), P(w, 0, self.top(w, 0))]]
        poly += [[s.at(0, 0), s.at(s.w, 0), s.at(s.w, s.h), s.at(0, s.h)] for _, s in self.slopes()]
        return any(bitar.inne(q, k) for q in prov for k in poly)

    def uppe(self, husen: list["House"]) -> bool:
        """Sitter huset på ett av dem som ritades före det, som ett loft eller en kupa? Då finns det ingen mark vid dess fot."""
        return any(h.omfattar(self.P(self.w / 2, 0, 0), 10) for h in husen[:husen.index(self)])

    def draw(self, c: Sheet) -> "House":
        self._bind(c)
        c.houses.append(self)
        with c.husbit(self), c.own_rng(self.seed, self.x, self.y, *([c.variant] if c.variant else [])):
            if self.shadow:
                self._shadow(c)
            walls, roof = pick(c, self.walls), pick(c, self.roof)
            color, dark = pick(c, self.wall_color), pick(c, self.wall_dark)
            slopes = self.slopes()
            if slopes[0][0] == "back":
                with c.skede(liv.TAK, 0.0):
                    ROOFS[roof](c, slopes[0][1], side=True, color=pick(c, self.roof_color))
                    c.nyans(slopes[0][1].full())
                self._tid_tak(c, roof, slopes[0][1], 0.0, 0.35)
            if self.open_front:
                with c.skede(liv.VAGG, 0.9):
                    self._posts(c)
            else:
                with c.skede(liv.VAGG, 0.0):
                    self._foundation(c)
                with c.skede(liv.VAGG, 0.5):
                    WALLS[walls](c, self.side(), self.side_poly(), side=True, color=color, dark=dark or color)
                self._tid_vagg(c, walls, "side")
                self._openings(c, "side")
                with c.skede(liv.VAGG, 0.5):
                    WALLS[walls](c, self.front(), self.front_poly(), side=False, color=color, dark=dark)
                self._tid_vagg(c, walls, "front")
                self._eave_shade(c)
                if self.corners if self.corners is not None else (walls == "panel"):
                    with c.skede(liv.FARG, 0.66, raw=liv.TRA, r=0.6):
                        self._corner_boards(c)
                self._openings(c, "front")
            for name, s in slopes:
                if name != "back":
                    with c.skede(liv.TAK, 0.5):
                        ROOFS[roof](c, s, side=name == "right", color=pick(c, self.roof_color))
                        c.nyans(s.full())
                    fore = 0.0 if name == "left" or len(slopes) == 1 else 0.35 if slopes[0][0] == "back" else 0.45
                    self._tid_tak(c, roof, s, fore, 0.92 if name != "left" or len(slopes) == 1 else 0.45)
            with c.skede(liv.TAK, 0.96):
                self._trim(c, roof, slopes)
            for ch in self.chimneys:
                self._chimney(c, ch)
        return self

    # --- tidkartan: i vilken ordning huset byggs ------------------------------------

    def _tid_vagg(self, c: Sheet, kind: str, wall: str) -> None:
        """Bräderna spikas en i taget och växer nerifrån; stockar och stenar läggs varv för varv. Färgen stryks från hörnet."""
        poly = self.front_poly() if wall == "front" else self.side_poly()
        # Sidan görs först, sedan framsidan
        t0, t1 = (0.0, 0.34) if wall == "side" else (0.34, 1.0)
        f0, f1 = (0.0, 0.22) if wall == "side" else (0.22, 0.62)
        varv = kind in ("timmer", "sten", "puts") or kind.startswith("g3b_")
        w = self.w if wall == "front" else self.d
        n = max(2, round(w / 9))
        h = max(v for _, v in poly)
        nv = max(2, round(h / 10))

        def fn(u, v):
            t = (math.floor(v * nv) + u) / nv if varv else (math.floor(u * n) + v) / n
            t = t0 + (t1 - t0) * min(1, t)
            if kind == "sten":
                return liv.VAGG, t, None, 0
            # Penseln går i breda tag uppifrån och ner
            tag = max(2, round(w / 17))
            stryk = (math.floor(u * tag) + 1 - v) / tag
            return liv.FARG, f0 + (f1 - f0) * stryk, liv.TRA, t

        c.tidrutor(self.surface(wall), poly, 4.5 if wall == "front" else 9, 5, fn)

    def _tid_tak(self, c: Sheet, kind: str, s: Surface, t0: float, t1: float) -> None:
        """Pannor och spån läggs i rader från takfoten, bräder och plåt våd för våd, halm och torv i breda varv."""
        rader = {"tegel": 8.5, "span": 9.0, "halm": 17.0, "torv": 19.0, "papp": 22.0}.get(kind)
        n = max(3, round(s.h / rader)) if rader else max(3, round(s.w / (11 if kind == "brader" else 19)))

        def fn(u, v):
            t = (math.floor(v * n) + u) / n if rader else (math.floor(u * n) + v) / n
            return liv.TAK, t0 + (t1 - t0) * t, None, 0

        c.tidrutor(s, [(0, 0), (s.w, 0), (s.w, s.h), (0, s.h)], 7, 5, fn)

    def _shadow(self, c: Sheet) -> None:
        with c.bit("mark"):
            self._slagskugga(c)

    def _slagskugga(self, c: Sheet) -> None:
        reach = 12 + 0.13 * (self.wall + self.rise)
        w, d = self.w, self.d
        a, b = self.P(w - 6, 0, 0), self.P(w, d * 0.92, 0)
        edge = c.width - 13           # skuggan ska tona ut före bildkanten
        c.glaze([a, b, (max(b[0], min(edge, b[0] + reach)), b[1] + 12), (min(edge, a[0] + reach + 8), a[1] + 5)],
                "skugga", opacity=0.30, blur=4)
        l_ = self.P(0, 0, 0)
        c.glaze([(l_[0] - 6, l_[1] - 3), (a[0] + 14, a[1] - 3), (a[0] + 18, a[1] + 7), (l_[0] - 2, l_[1] + 7)],
                "skugga", opacity=0.42, blur=2.6)

    def _foundation(self, c: Sheet) -> None:
        if not self.base:
            return
        b = self.base
        for s, w, dark in ((self.side(), self.d, True), (self.front(), self.w, False)):
            strip = s.path([(-2, -b), (w + 2, -b), (w + 2, 3), (-2, 3)])
            c.wash(strip, "granit_mork" if dark else "granit", wet=0.5, offset=0.4)
            with c.clip(strip):
                if c.torpet:
                    stones(c, s, -2, w + 2, -b, 3, 11, ink=0.8)
                else:
                    u = 0.0
                    while u < w:
                        c.ink(s.line((u, -b), (u, 3)), width=0.7, opacity=0.6)
                        u += c.rng.uniform(17, 22)
                if dark:
                    c.shade(strip, opacity=0.4, blur=1)
            c.ink(strip, closed=True, width=1.0, amp=0.6)

    def _eave_shade(self, c: Sheet) -> None:
        s, w = self.front(), self.w
        t = 13
        top = [(0, self.top(0, 0))] + ([(w / 2, self.top(w / 2, 0))] if self.form == "gavel" else []) + [(w, self.top(w, 0))]
        poly = [(u, v + 4) for u, v in top] + [(u, v - t) for u, v in reversed(top)]
        with c.clip(s.path(self.front_poly())):
            c.shade(s.path(poly), opacity=0.55, blur=3)

    def _corner_boards(self, c: Sheet) -> None:
        s = self.front()
        kw = 5.5
        for u in (0, self.w - kw):
            h = self.top(0 if u == 0 else self.w, 0)
            c.fill(s.path([(u, 0), (u + kw, 0), (u + kw, h + 1), (u, h + 1)], step=12), c.f.trim, width=1.0)
        # Knutbrädan runt hörnet, på skuggsidan
        q = self.side().path([(0, 0), (9, 0), (9, self.top(self.w, 9)), (0, self.top(self.w, 0))], step=12)
        c.fill(q, c.f.trim, width=0.8)
        c.shade(q, opacity=0.4, blur=0.8)

    def _posts(self, c: Sheet) -> None:
        """Öppen front: fyra stolpar, de bakre först."""
        for x, d in ((self.w - 3, self.d), (3, self.d), (3, 0), (self.w - 3, 0)):
            a, b = self.P(x, d, -1), self.P(x, d, self.top(x, d))
            c.fill([(a[0] - 2.6, a[1]), (a[0] + 2.6, a[1]), (b[0] + 2.4, b[1]), (b[0] - 2.4, b[1])],
                   c.f.trim if d == 0 or c.f.wear < 0.5 else c.f.raw, width=1.0)

    # --- öppningar ---------------------------------------------------------------

    def _openings(self, c: Sheet, wall: str) -> None:
        s = self.surface(wall)
        c.oppna_blad = []
        for o in self.openings:
            if o.wall != wall:
                continue
            # Hålet lämnas när väggen kläs; dörren och fönstret sätts i sedan
            t = o.u / (self.w if wall == "front" else self.d)
            r = 0.34 * t if wall == "side" else 0.34 + 0.66 * t
            with c.skede(liv.DORR, 0.1 if wall == "side" else 0.2 + 0.8 * t, raw=liv.HAL, r=r):
                {Window: draw_window, Door: draw_door, Gate: draw_gate, Hatch: draw_hatch}[type(o)](c, s, o)
            if type(o) is Window and c.body:
                c.fonster[id(o)] = getattr(c.body[-1], "nr", -1)
        # Ett öppet portblad står ut från väggen, framför fönstren bredvid
        c.body += c.oppna_blad

    # --- takets kanter --------------------------------------------------------------

    def _trim(self, c: Sheet, roof: str, slopes) -> None:
        by = dict(slopes)
        trim = c.f.trim
        thick = roof in ("halm", "torv")
        ridge_color = RIDGE[roof][0 if c.torpet else 1]

        def along(s: Surface, v: float, dy: float = 0.0) -> list[Point]:
            return [(x, y + dy) for x, y in s.line((0, v), (s.w, v))]

        def up(s: Surface, u: float, dy: float = 0.0) -> list[Point]:
            return [(x, y + dy) for x, y in s.line((u, 0), (u, s.h))]

        if self.form == "langsida":
            f, b = by["front"], by["back"]
            if not thick:
                ribbon(c, along(f, 0, 2), 4.0, trim)
            if self.gable_boards:
                ribbon(c, up(b, b.w, 1.5), 4.6, trim, shade=0.35)
                ribbon(c, up(f, f.w, 1.5), 5.2, trim)
            if roof != "torv":
                ribbon(c, along(f, f.h), 5.0 if not thick else 7.0, ridge_color)
            if roof == "halm":
                self._ridge_sticks(c, f)
        elif self.form == "gavel":
            l_, r_ = by["left"], by["right"]
            if not thick:
                ribbon(c, along(r_, 0, 1.5), 3.2, trim, shade=0.4)
            if self.gable_boards:
                ribbon(c, up(l_, 0, 1.5), 5.6, trim)
                ribbon(c, up(r_, 0, 1.5), 5.6, trim)
            if roof != "torv":
                ribbon(c, along(r_, r_.h), 4.4 if not thick else 6.5, ridge_color)
        else:
            s = slopes[0][1]
            if not thick:
                if self.form == "pulpet":
                    ribbon(c, along(s, 0, 2), 4.0, trim)
                    ribbon(c, up(s, s.w, 1.5), 4.2, trim)
                else:
                    ribbon(c, up(s, 0, 1.5), 4.8, trim)

    def _ridge_sticks(self, c: Sheet, s: Surface) -> None:
        """Ryggträn: korslagda käppar som håller halmen på plats."""
        u = 9.0
        while u < s.w - 6:
            x, y = s.at(u, s.h)
            for k in (-1, 1):
                ribbon(c, [(x - 6 * k, y + 9), (x + 3.5 * k, y - 8)], 2.6, "gratt_tra")
            u += c.rng.uniform(19, 25)

    def _chimney(self, c: Sheet, ch: Chimney) -> None:
        with c.skede(liv.SKORSTEN, 1.0):
            self._murad_skorsten(c, ch)

    def _murad_skorsten(self, c: Sheet, ch: Chimney) -> None:
        lean = pick(c, ch.lean)
        if c.torpet and (r := c.annan("skorsten", self.x)):
            lean = -lean * 0.6 + r.uniform(-2, 2)
        kind = pick(c, ch.kind)
        s = self.slopes()[-1][1]
        u, v = s.w * ch.t, s.h * (1 - ch.drop)
        x, y = s.at(u, v)
        fw, sw, sy = ch.w, ch.d * KX, ch.d * KY
        # Foten står en bit ner på takfallet, så att den ser ut att gå igenom det
        x0, y0 = x - fw / 2, y + 9
        ln = ch.h + 9

        def pt(a: float, b: float) -> Point:          # framsidan
            return (x0 + a + lean * max(0.0, b / ln) ** 1.4, y0 - b)

        def ps(a: float, b: float) -> Point:          # högra sidan
            p = pt(fw, b)
            return (p[0] + sw * a / ch.d, p[1] + sy * a / ch.d)

        front = Surface(pt, fw, ln)
        side = Surface(ps, ch.d, ln)
        c.shade([(x0 - 2, y0 + 2), (x0 + fw + 16, y0 - 4), (x0 + fw + 20, y0 + 8), (x0 + 4, y0 + 12)], opacity=0.4, blur=3)
        for srf, dark in ((side, True), (front, False)):
            pts = srf.path([(0, 0), (srf.w, 0), (srf.w, ln), (0, ln)], step=7)
            base = {"tegel": "#b0573a", "sten": "granit", "puts": "puts"}[kind]
            c.patch_color(pts, base, wet=0.5, offset=0.4, blots=("#cf8a66", "#8d4830") if kind == "tegel" else (), n=3)
            with c.clip(pts):
                if kind == "sten":
                    stones(c, srf, 0, srf.w, 0, ln, 9, ink=0.8)
                elif kind == "tegel":
                    _bricks(c, srf, 5.0, 8.5 if not dark else 9)
                else:
                    _bricks(c, srf, 5.0, 9, faint=True)
                if dark:
                    c.shade(pts, opacity=0.45, blur=1)
            c.ink(pts, closed=True, width=1.4, amp=0.6)
            varv = max(3, round(ln / 5))
            c.tidrutor(srf, [(-1, 0), (srf.w + 1, 0), (srf.w + 1, ln), (-1, ln)], 5, 3,
                       lambda u, v: (liv.SKORSTEN, 0.92 * (math.floor(v * varv) + u) / varv, None, 0))
        # Krönet: en list som skjuter ut, och hålet
        k0, k1 = ln - 1, ln + 5
        o = 2.4
        cap_f = [pt(-o, k0), pt(fw + o, k0), pt(fw + o, k1), pt(-o, k1)]
        a, b = pt(fw + o, k0), pt(fw + o, k1)
        cap_s = [a, (a[0] + sw + 1, a[1] + sy), (b[0] + sw + 1, b[1] + sy), b]
        t0, t1 = pt(-o, k1), pt(fw + o, k1)
        cap_t = [t0, t1, (t1[0] + sw + 1, t1[1] + sy), (t0[0] + sw + 1, t0[1] + sy)]
        cc = {"tegel": "#b9684a", "sten": "granit", "puts": "puts"}[kind]
        c.fill(cap_s, cc, dark="#7d4634" if kind == "tegel" else None)
        c.fill(cap_f, cc)
        c.fill(cap_t, "#8b7f76")
        cx = sum(p[0] for p in cap_t) / 4
        cy = sum(p[1] for p in cap_t) / 4
        c.path(ellipse_points(cx, cy, fw * 0.30, abs(sy) * 0.27, n=10), "morker", 0.95)
        self.smoke = (cx, cy)

    # --- stommen -------------------------------------------------------------------

    def draw_frame(self, c: Sheet, battens: bool = True) -> "House":
        """
        Bygget innan det kläs: grund, syll, stolpar, hammarband, takstolar och läkt i husets egen form.
        Bräder, stenar och pannor ritas inte här. De kommer ur bilden av det färdiga huset, i tidkartans ordning.
        """
        self._bind(c)
        w, d, P = self.w, self.d, self.P

        def beam(a, b, t=5.0, dark=False, tid=None):
            """tid = (skede, från, till): när bjälken reses, från a till b."""
            with c.skede(*tid) if tid else nullcontext():
                _beam(c, P(*a), P(*b), t, dark)

        with c.husbit(self), c.own_rng(self.seed, "stomme", self.x, self.y):
            if self.shadow:
                self._shadow(c)
            # Golvet: jord och några bjälkar
            floor = [P(0, 0, 0), P(w, 0, 0), P(w, d, 0), P(0, d, 0)]
            if c.karta:
                c.body.golv.append(f'<path d="{smooth_path(densify(floor, True, 6), True)}" fill="#fff"/>')
            else:
                c.wash(floor, "jord", wet=0.8, opacity=0.85)
            c.shade(floor, opacity=0.25, blur=4)
            if not self.open_front:
                n = max(2, int(w / 26))
                for i in range(1, n):
                    beam((w * i / n, 2, 1), (w * i / n, d, 1), 3.2, True, (liv.STOMME, 0.10 + 0.10 * i / n, 0.14 + 0.10 * i / n))
            nx, nd = max(2, round(w / 34)), max(2, round(d / 42))
            xs = [w * i / nx for i in range(nx + 1)]
            ds = [d * i / nd for i in range(nd + 1)]
            tp = self.top
            syll = lambda k: (liv.STOMME, 0.025 * k, 0.025 * k + 0.025)  # noqa: E731
            # Stolparna reses bakifrån och fram, var och en nerifrån och upp
            def rest(k: float, dt: float = 0.05):
                return (liv.STOMME, 0.24 + 0.50 * k, 0.24 + 0.50 * k + dt)
            band = lambda k: (liv.STOMME, 0.80 + 0.045 * k, 0.845 + 0.045 * k)  # noqa: E731
            # Bakväggen och vänsterväggen
            beam((0, d, 0), (w, d, 0), 4.5, True, syll(0))
            for x in xs:
                beam((x, d, 0), (x, d, tp(x, d)), 4.2, True, rest(0.25 * x / w))
            if self.form != "gavel":
                beam((0, d, tp(0, d)), (w, d, tp(w, d)), 4.5, True, band(0))
            for q in ds[1:-1]:
                beam((0, q, 0), (0, q, tp(0, q)), 4.2, True, rest(0.30))
            beam((0, 0, 0), (0, d, 0), 4.5, True, syll(1))
            if self.base and not self.open_front:
                with c.skede(liv.GRUND, 0.9):
                    self._foundation(c)
                b = self.base
                for s, ln, t0 in ((self.side(), d, 0.25), (self.front(), w, 0.55)):
                    c.tidrutor(s, [(-2, -b), (ln + 2, -b), (ln + 2, 3), (-2, 3)], 11, 20, lambda u, v, t0=t0: (liv.GRUND, t0 + 0.42 * u))
            # Högerväggen
            for q in ds[1:]:
                beam((w, q, 0), (w, q, tp(w, q)), 4.4, True, rest(0.45 - 0.1 * q / d))
            beam((w, 0, 0), (w, d, 0), 4.8, True, syll(2))
            # Takstolarna, bakifrån och fram
            with c.skede(liv.TAKSTOL, 0.0, 0.6):
                self._trusses(c, beam, xs, ds)
            # Framväggen
            gaps = [(o.u - o.w / 2, o.u + o.w / 2, o) for o in self.openings if o.wall == "front"]
            for x in xs:
                if any(a - 2 < x < b + 2 for a, b, _ in gaps) and x not in (0, w):
                    continue
                beam((x, 0, 0), (x, 0, tp(x, 0)), 5.4, tid=rest(0.55 + 0.35 * x / w))
            for a, b, o in gaps:
                v = getattr(o, "v", 0)
                k = 0.80 + 0.12 * o.u / w
                for x in (a, b):
                    beam((x, 0, v if isinstance(o, (Window, Hatch)) else 0), (x, 0, min(v + o.h, tp(x, 0))), 4.0, tid=rest(k, 0.03))
                beam((a - 2, 0, v + o.h), (b + 2, 0, v + o.h), 4.4, tid=rest(k + 0.06, 0.03))
                if v > 2 and isinstance(o, (Window, Hatch)):
                    beam((a - 2, 0, v), (b + 2, 0, v), 4.0, tid=rest(k + 0.03, 0.03))
            if not self.open_front:
                # Snedsträvor i hörnen
                hh = min(tp(0, 0), tp(w, 0)) * 0.55
                if not any(a < 24 for a, _, _ in gaps):
                    beam((0, 0, tp(0, 0) * 0.35), (min(24, w * 0.3), 0, tp(0, 0) * 0.35 + hh), 3.6, tid=rest(1.02, 0.03))
                if not any(b > w - 24 for _, b, _ in gaps):
                    beam((w, 0, tp(w, 0) * 0.35), (w - min(24, w * 0.3), 0, tp(w, 0) * 0.35 + hh), 3.6, tid=rest(1.06, 0.03))
                beam((-3, 0, 0), (w + 3, 0, 0), 5.6, tid=syll(3))
            if self.form == "gavel":
                beam((-3, 0, self.wall), (w + 3, 0, self.wall), 5.4, tid=band(3))
            else:
                beam((-3, 0, tp(0, 0)), (w + 3, 0, tp(w, 0)), 5.6, tid=band(3))
            with c.skede(liv.TAKSTOL, 0.3, 0.6):
                self._front_rafters(c, beam, xs)
            if battens and not self.open_front:
                self._battens(c)
        return self

    def _trusses(self, c: Sheet, beam, xs, ds) -> None:
        w, d, e, r_, o = self.w, self.d, self.wall, self.rise, self.overhang
        tid = lambda t, dt=0.05: (liv.TAKSTOL, t, t + dt)  # noqa: E731
        if self.form == "gavel":
            k = r_ / (w / 2)
            beam((w, 0, e), (w, d, e), 4.8, True, tid(0))
            beam((0, 0, e), (0, d, e), 4.8, True, tid(0))
            n = max(2, round(d / 24))
            for i in range(n, 0, -1):
                q = d * i / n
                t = 0.08 + 0.38 * (n - i) / n
                beam((0, q, e), (w, q, e), 3.4, True, tid(t, 0.03))
                beam((-o, q, e - o * k), (w / 2, q, e + r_), 4.2, True, tid(t + 0.03))
                beam((w + o, q, e - o * k), (w / 2, q, e + r_), 4.2, True, tid(t + 0.03))
            beam((w / 2, -o, e + r_), (w / 2, d + o, e + r_), 5.0, tid=tid(0.58, 0.08))
        elif self.form == "langsida":
            k = r_ / (d / 2)
            n = max(3, round(w / 27))
            beam((0, 0, e), (0, d, e), 4.0, True, tid(0))
            for i in range(n + 1):
                x = w * i / n
                beam((x, d + 2, e - 2 * k), (x, d / 2, e + r_), 4.0, True, tid(0.12 + 0.45 * i / (n + 1)))
            beam((w, 0, e), (w, d, e), 4.6, True, tid(0))
            beam((w, d / 2, e), (w, d / 2, e + r_), 4.2, True, tid(0.05))
            beam((-o, d / 2, e + r_), (w + o, d / 2, e + r_), 5.2, tid=tid(0.08, 0.08))
        else:
            beam((w, 0, self.top(w, 0)), (w, d, self.top(w, d)), 4.6, True, tid(0))

    def _front_rafters(self, c: Sheet, beam, xs) -> None:
        w, d, e, r_, o = self.w, self.d, self.wall, self.rise, self.overhang
        tid = lambda t, dt=0.05: (liv.TAKSTOL, t, t + dt)  # noqa: E731
        if self.form == "gavel":
            k = r_ / (w / 2)
            beam((-o, 0, e - o * k), (w / 2, 0, e + r_), 5.4, tid=tid(0.50))
            beam((w + o, 0, e - o * k), (w / 2, 0, e + r_), 5.4, tid=tid(0.50))
            if not any(isinstance(q, (Window, Hatch)) and q.wall == "front" and abs(q.u - w / 2) < q.w / 2 for q in self.openings):
                beam((w / 2, 0, e), (w / 2, 0, e + r_ - 4), 4.0, tid=tid(0.46, 0.03))
        elif self.form == "langsida":
            k = r_ / (d / 2)
            n = max(3, round(w / 27))
            for i in range(n + 1):
                x = w * i / n
                beam((x, -o, e - o * k + 3), (x, d / 2, e + r_ + 2), 4.8, tid=tid(0.15 + 0.45 * i / (n + 1)))
        elif self.form == "pulpet":
            k = r_ / d
            n = max(3, round(w / 22))
            for i in range(n + 1):
                x = w * i / n
                beam((x, -o, e - o * k + 3), (x, d + o, e + r_ + 3), 4.6, tid=tid(0.05 + 0.5 * i / (n + 1)))
        else:
            n = max(2, round(d / 24))
            for i in range(n, -1, -1):
                q = d * i / n
                beam((-o if self.form == "halvtak_v" else 0, q, self.top(0, q)), (w if self.form == "halvtak_v" else w + o, q, self.top(w, q)), 4.4,
                     tid=tid(0.05 + 0.5 * (n - i) / (n + 1)))

    def _battens(self, c: Sheet) -> None:
        """Läkten över takstolarna, rad för rad från takfoten."""
        slopes = [q for q in self.slopes() if q[0] != "back"]
        for name, s in slopes:
            n = max(3, round(s.h / 13))
            for i in range(n):
                v = s.h * (i + 0.45) / n
                a = s.line((s.w * 0.0, v), (s.w * c.rng.uniform(0.985, 1.0), v))
                with c.skede(liv.TAKSTOL, 0.66 + 0.30 * i / n, 0.70 + 0.30 * i / n):
                    ribbon(c, a, 2.4, "nytt_tra_mork" if name == "left" and len(slopes) > 1 else "nytt_tra", ink=0.6, shade=0.25 if name == "right" else 0)


@dataclass
class Porch:
    """
    Farstukvist framför en dörr: golv av plank på stenar, trappsteg, räcke, stolpar och eget tak.
    Sätts på ett House med en Door mitt i. Ritas efter huset: Porch(house, u).render(c).
    """
    house: House
    u: float                      # mitten på husets framvägg
    w: float = 62
    d: float = 32
    h: float = 60                 # stolparnas höjd
    rise: float = 30
    floor: float = 8              # golvets höjd över marken
    roof: object = "tegel"
    rail: bool = True

    def render(self, c: Sheet) -> "Porch":
        with c.pa(self.house.front()):
            return self._rita(c)

    def _rita(self, c: Sheet) -> "Porch":
        hs = self.house
        x, y = hs.x + self.u - self.w / 2 - KX * self.d, hs.y - KY * self.d
        p = House(x=x, y=y, w=self.w, d=self.d, wall=self.h + self.floor, rise=self.rise, form="gavel", roof=self.roof,
                  open_front=True, overhang=6, base=0, shadow=False, seed=hs.seed + "kvist", lean=hs.lean)
        if c.frame:
            p.draw_frame(c, battens=False)
            return self
        p._bind(c)
        w, d, f = self.w, self.d, self.floor
        if b := c.i_hus():
            b.hus.append(p)
            b.sten += p.foten()
            b.steg.append((p.P(w / 2, -20, 0), 18, 0))
        with c.own_rng("kvist", self.u), c.skede(liv.DORR, 0.02, raw=liv.TRA, r=0.96):
            a, b = p.P(0, 0, 0), p.P(w, 0, 0)
            c.glaze([(a[0] - 4, a[1] - 3), (b[0] + 16, b[1] - 6), (b[0] + 18, b[1] + 5), (a[0], a[1] + 6)], "skugga", opacity=0.42, blur=3)
            wood, dark = (c.f.raw, c.f.raw_dark)
            c.fill([p.P(w, 0, 0), p.P(w, d, 0), p.P(w, d, f), p.P(w, 0, f)], dark, width=1.1)
            deck = [p.P(-2, -2, f), p.P(w + 2, -2, f), p.P(w + 2, d, f), p.P(-2, d, f)]
            c.fill(deck, wood, width=1.2)
            for i in range(1, 8):
                t = w * i / 8
                c.ink([p.P(t, -2, f), p.P(t, d, f)], width=0.7, opacity=0.6, amp=0.4)
            c.shade([p.P(-2, d * 0.45, f), p.P(w, d * 0.45, f), p.P(w, d, f), p.P(-2, d, f)], opacity=0.45, blur=2)
            front = Surface(lambda u, v: p.P(u, -2, v), w, f)
            q = front.path([(-2, 0), (w + 2, 0), (w + 2, f), (-2, f)])
            c.fill(q, "granit", width=1.1)
            with c.clip(q):
                stones(c, front, -2, w + 2, 0, f - 2.5, 10, ink=0.8)
            c.fill(front.path([(-3, f - 3), (w + 3, f - 3), (w + 3, f + 0.5), (-3, f + 0.5)]), wood, width=1.0)
            trim = c.f.trim if c.torpet else "#fbf8f0"
            post = lambda u, q_: ribbon(c, [p.P(u, q_, f), p.P(u, q_, p.top(u, q_) + 1)], 5.0, trim, ink=1.1)  # noqa: E731
            rh = f + 21
            if self.rail:
                # Räcket på högra sidan, sedan de korta bitarna fram
                ribbon(c, [p.P(w - 3, d, rh), p.P(w - 3, 0, rh)], 3.0, trim)
                for t in (0.3, 0.65):
                    ribbon(c, [p.P(w - 3, d * t, f), p.P(w - 3, d * t, rh)], 2.0, trim, ink=0.7)
            gap = 15
            if self.rail:
                for a0, a1 in ((3, w / 2 - gap), (w / 2 + gap, w - 3)):
                    for i in range(1, 4):
                        t = a0 + (a1 - a0) * i / 4
                        ribbon(c, [p.P(t, 0, f), p.P(t, 0, rh)], 2.0, trim, ink=0.65)
                    ribbon(c, [p.P(a0, 0, rh), p.P(a1, 0, rh)], 3.6, trim, ink=0.95)
            post(3, 0)
            post(w - 3, 0)
            # Snickarglädje: snedsträvor under taket
            for u0, k in ((3, 1), (w - 3, -1)):
                ribbon(c, [p.P(u0, 0, p.wall - 13), p.P(u0 + 11 * k, 0, p.wall - 1)], 2.6, trim, ink=0.7)
            ribbon(c, [p.P(0, 0, p.wall), p.P(w, 0, p.wall)], 4.0, trim)
            # Gavelspetsen på kvisten
            tri = Surface(lambda u, v: p.P(u, 0, v), w, p.wall)
            g = tri.path([(0, p.wall), (w, p.wall), (w / 2, p.wall + self.rise)])
            WALLS["panel"](c, tri, [(0, p.wall), (w, p.wall), (w / 2, p.wall + self.rise)])
            c.shade(g, opacity=0.25, blur=2)
            slopes = p.slopes()
            with c.skede(liv.TAK, 0.98):
                for name, s in slopes:
                    ROOFS[pick(c, self.roof)](c, s, side=name == "right")
                p._trim(c, pick(c, self.roof), slopes)
            # Trappstegen
            m = w / 2
            for i, v in enumerate((f * 0.5, 0)):
                e0, e1 = -4 - i * 8, -12 - i * 8
                top = [p.P(m - 17, e0, v), p.P(m + 17, e0, v), p.P(m + 18, e1, v), p.P(m - 18, e1, v)]
                c.fill([top[3], top[2], (top[2][0], top[2][1] + 4), (top[3][0], top[3][1] + 4)], "granit_mork", width=1.0)
                c.fill(top, "#b9b2a7", width=1.0)
        self.body = p
        return self


# ---------------------------------------------------------------------------
# Delar


def _reses(c: Sheet, pts: list[Point], width: float) -> bool:
    """Tidkartan för en bjälke i stommen: den växer från sin första ände till den andra under sitt skede. Svarar om det var tidkartan som ritades."""
    if not (c.karta and c.frame):
        return False
    stage, t0, t1 = c._skede[:3] if c._skede else (None, 0, 0)
    n = len(pts) - 1
    for i in range(n):
        (ax, ay), (bx, by) = pts[i], pts[i + 1]
        ln = math.hypot(bx - ax, by - ay) or 1
        ex, ey = (bx - ax) / ln, (by - ay) / ln
        k = width / 2 + 0.8
        q = [(ax - ex - ey * k, ay - ey + ex * k), (bx + ex - ey * k, by + ey + ex * k), (bx + ex + ey * k, by + ey - ex * k), (ax - ex + ey * k, ay - ey - ex * k)]
        d = "M" + " L".join(f"{x:.1f},{y:.1f}" for x, y in q) + "Z"
        c.body.balk(liv.stomtal(stage, t0 + (t1 - t0) * i / n) if stage is not None else c.stomtid(d), d)
    return True


def ribbon(c: Sheet, line: list[Point], width: float, color: str, ink: float = 0.95, shade: float = 0.0) -> None:
    """En bräda som följer en linje: vindskivor, nock, läkt, käppar."""
    pts = densify(line, False, 8)
    if _reses(c, pts, width):
        return
    n = len(pts)
    left, right = [], []
    for i, p in enumerate(pts):
        a, b = pts[max(0, i - 1)], pts[min(n - 1, i + 1)]
        tx, ty = b[0] - a[0], b[1] - a[1]
        ln = math.hypot(tx, ty) or 1
        nx, ny = -ty / ln * width / 2, tx / ln * width / 2
        left.append((p[0] + nx, p[1] + ny))
        right.append((p[0] - nx, p[1] - ny))
    q = left + right[::-1]
    c.path(q, "papper")
    c.path(q, color, 0.92)
    if shade:
        c.path(q, "#7a6a72", shade, multiply=True)
    c.ink(q, closed=True, width=ink, amp=0.4, opacity=0.88)


def _beam(c: Sheet, a: Point, b: Point, t: float, dark: bool) -> None:
    """En bjälke i nytt virke, ljusare på ena kanten."""
    if _reses(c, densify([a, b], False, 7), t):
        return
    tx, ty = b[0] - a[0], b[1] - a[1]
    ln = math.hypot(tx, ty) or 1
    nx, ny = -ty / ln * t / 2, tx / ln * t / 2
    ex, ey = tx / ln * 1.5, ty / ln * 1.5
    r = c.rng
    j = lambda: r.uniform(-0.5, 0.5)  # noqa: E731
    q = [(a[0] + nx - ex + j(), a[1] + ny - ey), (b[0] + nx + ex + j(), b[1] + ny + ey),
         (b[0] - nx + ex + j(), b[1] - ny + ey), (a[0] - nx - ex + j(), a[1] - ny - ey)]
    q = densify(q, True, 10)
    c.path(q, "papper")
    c.path(q, "nytt_tra_mork" if dark else r.choice(["nytt_tra", "#e6c48e", "#d8ae72"]), 0.95)
    if dark:
        c.path(q, "#8a7568", 0.35, multiply=True)
    side = -1 if nx > 0 else 1
    k = [(a[0] + side * nx * 0.2, a[1] + side * ny * 0.2), (b[0] + side * nx * 0.2, b[1] + side * ny * 0.2),
         (b[0] - side * nx, b[1] - side * ny), (a[0] - side * nx, a[1] - side * ny)]
    if not dark:
        c.path(densify(k, True, 12), "#a87a45", 0.28)
    c.ink(q, closed=True, width=0.8 if dark else 1.05, amp=0.5, opacity=0.8 if dark else 0.92)
    if ln > 30 and not dark:
        s = r.uniform(0.2, 0.6)
        c.ink([(a[0] + tx * s, a[1] + ty * s), (a[0] + tx * (s + 0.2), a[1] + ty * (s + 0.2))], width=0.45, opacity=0.45)


def _bricks(c: Sheet, s: Surface, h: float, w: float, faint: bool = False) -> None:
    r = c.rng
    v, row = 0.0, 0
    while v < s.h:
        c.ink(s.line((-1, v), (s.w + 1, v)), width=0.6, amp=0.3, opacity=0.25 if faint else 0.6)
        u = -w * 0.5 * (row % 2)
        while u < s.w:
            if not faint and r.random() < 0.5:
                c.path(s.rect(u, v, w, h, step=20), r.choice(["#cf8a66", "#8d4830", "#c06a48", "#dba181"]), r.uniform(0.25, 0.55))
            if r.random() < (0.3 if faint else 0.95):
                c.ink([s.at(u, v), s.at(u, v + h)], width=0.5, amp=0.1, opacity=0.25 if faint else 0.55)
            u += w
        v += h
        row += 1


def _jig(c: Sheet, s: Surface, u0: float, v0: float, u1: float, v1: float, j: float) -> list[Point]:
    """En rektangel vars hörn hamnat lite fel."""
    r = c.rng
    j *= 0.35 + 0.65 * c.f.wear
    k = [(u0 + r.uniform(-j, j), v0 + r.uniform(-j, j)), (u1 + r.uniform(-j, j), v0 + r.uniform(-j, j)),
         (u1 + r.uniform(-j, j), v1 + r.uniform(-j, j)), (u0 + r.uniform(-j, j), v1 + r.uniform(-j, j))]
    return s.path(k)


def draw_window(c: Sheet, s: Surface, o: Window) -> None:
    r = c.rng
    u0, u1, v0, v1 = o.u - o.w / 2, o.u + o.w / 2, o.v, o.v + o.h
    side = o.wall == "side"
    k = 2.6 if side else 1.0           # sidoväggen är hoptryckt i sidled
    if o.shutters:
        for a, b in ((u0 - 3 * k - 9 * k, u0 - 3 * k), (u1 + 3 * k, u1 + 12 * k)):
            q = _jig(c, s, a, v0 - 2, b, v1 + 2, 1.0)
            c.fill(q, pick(c, o.shutters), width=1.0)
            for t in (0.33, 0.66):
                c.ink([s.at(a + (b - a) * t, v0), s.at(a + (b - a) * t, v1)], width=0.5, opacity=0.5)
    c.fill(_jig(c, s, u0 - 3.4 * k, v0 - 3, u1 + 3.4 * k, v1 + 3.6, 1.0), c.f.trim if c.torpet else "#fbf8f0", width=1.15)
    pane = s.path([(u0, v0), (u1, v0), (u1, v1), (u0, v1)], step=8)
    c.path(pane, "glas")
    with c.clip(pane):
        c.tint(s.rect(u0, v0, o.w, o.h * 0.4), "#26313a", 0.45)
        c.tint(s.path([(u0 + o.w * 0.1, v0 + o.h * 0.35), (u0 + o.w * 0.5, v1 + 1), (u0 + o.w * 0.85, v1 + 1), (u0 + o.w * 0.3, v0 + o.h * 0.2)]),
               "#a9c4cf", 0.55)
        if o.curtain:
            cc = pick(c, o.curtain)
            for sgn, e in ((1, u0), (-1, u1)):
                q = s.path([(e, v1 + 1), (e + sgn * o.w * 0.42, v1 + 1), (e + sgn * o.w * 0.30, v0 + o.h * 0.5),
                            (e + sgn * o.w * 0.10, v0 + o.h * 0.35), (e, v0 + o.h * 0.3)], step=5)
                c.path(q, "papper")
                c.path(q, cc, 0.85)
                c.ink(q, closed=True, width=0.6, amp=0.3, opacity=0.7)
                for t in (0.1, 0.2, 0.3):
                    c.ink([s.at(e + sgn * o.w * t, v1), s.at(e + sgn * o.w * t * 0.8, v0 + o.h * 0.5)], width=0.4, opacity=0.45)
        if o.pot:
            _pelargonium(c, *s.at(o.u + o.w * r.uniform(-0.18, 0.18), v0), 0.8)
        if o.broken and c.torpet:
            q = s.path([(u0 - 1, v0 + o.h * 0.05), (u0 + o.w * 0.5, v0 - 1), (u0 + o.w * 0.52, v0 + o.h * 0.32), (u0 - 1, v0 + o.h * 0.36)], step=6)
            c.fill(q, "gratt_tra", width=0.9)
    bar = c.f.trim if c.torpet else "#fbf8f0"
    cols, rows = o.panes
    for i in range(1, cols):
        u = u0 + o.w * i / cols
        c.ink(s.line((u, v0), (u, v1)), width=2.0, color=bar, amp=0.3, taper=False, opacity=1, jitter=0.1)
    for j in range(1, rows):
        v = v0 + o.h * j / rows
        c.ink(s.line((u0, v), (u1, v)), width=1.6, color=bar, amp=0.3, taper=False, opacity=1, jitter=0.1)
    c.ink(pane, closed=True, width=0.95, amp=0.4)
    # Fönsterbräde och skugga under
    q = _jig(c, s, u0 - 5 * k, v0 - 5, u1 + 5 * k, v0 - 2.2, 0.6)
    c.shade([(x, y + 3) for x, y in q], opacity=0.4, blur=1.4)
    c.fill(q, c.f.trim if c.torpet else "#fbf8f0", width=0.9)


def _pelargonium(c: Sheet, x: float, y: float, s: float) -> None:
    r = c.rng
    c.fill([(x - 3 * s, y), (x - 4 * s, y - 6 * s), (x + 4 * s, y - 6 * s), (x + 3 * s, y)], "tegel", width=0.7)
    for _ in range(7):
        a, b = r.uniform(-5, 5) * s, r.uniform(-13, -7) * s
        c.path(ellipse_points(x + a, y + b, 2.6 * s, 2 * s, n=7), r.choice(["mossgront", "gron_farg", "mossgront_mork"]), 0.95)
    for _ in range(4):
        a, b = r.uniform(-4.5, 4.5) * s, r.uniform(-15, -10) * s
        c.path(ellipse_points(x + a, y + b, 1.9 * s, 1.7 * s, n=7), "pelargon", 0.95)


def _door_boards(c: Sheet, s: Surface, u0: float, u1: float, v0: float, v1: float, color: str, n: int | None = None) -> None:
    r = c.rng
    q = s.path([(u0, v0), (u1, v0), (u1, v1), (u0, v1)])
    c.wash(q, color, wet=0.45, offset=0.4)
    n = n or max(3, round((u1 - u0) / 7))
    with c.clip(q):
        for i in range(n):
            a, b = u0 + (u1 - u0) * i / n, u0 + (u1 - u0) * (i + 1) / n
            c.tint(s.rect(a, v0, b - a, v1 - v0), r.choice(["#ffffff", "#2b2119"]), r.uniform(0.03, 0.14))
            if i:
                c.ink(s.line((a, v0), (a + r.uniform(-0.4, 0.4), v1)), width=0.75, amp=0.4, opacity=0.6)
        c.shade(s.rect(u0, v1 - 5, u1 - u0, 8), opacity=0.5, blur=2)
        if c.f.wear > 0.5:
            for _ in range(3):
                a = r.uniform(u0, u1 - 3)
                c.tint(s.path([(a, v0), (a + 5, v0), (a + 3, v0 + r.uniform(4, 11))], step=4), c.f.raw, 0.6)
    c.ink(q, closed=True, width=1.25, amp=0.4)


def dorrfarg(c: Sheet, color: str) -> str:
    """Dörrarnas färg. I en variant har någon haft en annan burk framme, och alla dörrar på huset blev likadana."""
    r = c.annan("dorr")
    if not r or color not in ("gron_farg", "bla_farg", "gra_farg", "mossa_rod", c.f.door):
        return color
    burkar = ["gron_farg", "bla_farg", "gra_farg", "halmgult", "mossa_rod"] if c.torpet else ["gra_farg", "#5f7a72", "#8a7a62", "bla_farg"]
    return r.choice([b for b in burkar if b != color])


def draw_door(c: Sheet, s: Surface, o: Door) -> None:
    color = dorrfarg(c, pick(c, o.color) or c.f.door)
    if o.wall == "front" and o.v < 4 and (b := c.i_hus()):
        b.steg.append((s.at(o.u, 0), o.w / 2, 1))
    u0, u1, v0, v1 = o.u - o.w / 2, o.u + o.w / 2, o.v, o.v + o.h
    trim = c.f.trim if c.torpet else "#fbf8f0"
    if o.step:
        with c.utanfor():
            door_step(c, s, o.u, o.w, o.v)
    c.fill(_jig(c, s, u0 - 4, v0, u1 + 4, v1 + 5, 1.0), trim, width=1.2)
    _doorway(c, s, u0, u1, v0, v1)
    # Själva dörren är en egen bild, som svänger kring gångjärnen till vänster (HouseParts.cs)
    with c.part("dorr", at=s.at(u0, v0), motion="dorr", when="dorr", mitt=round(s.at(o.u, v0)[0]), bredd=round(o.w, 1)):
        _leaf(c, s, o, color, u0, u1, v0, v1)


def _doorway(c: Sheet, s: Surface, u0: float, u1: float, v0: float, v1: float) -> None:
    """Mörkret innanför en stängd dörr. Syns när den öppnas."""
    c.path(s.path([(u0, v0), (u1, v0), (u1, v1), (u0, v1)]), "morker")
    c.path(s.path([(u0, v0), (u1, v0), (u1 - (u1 - u0) * 0.2, v0 + (v1 - v0) * 0.16), (u0 + (u1 - u0) * 0.2, v0 + (v1 - v0) * 0.16)]), "#8a7050", 0.6)


def _leaf(c: Sheet, s: Surface, o: Door, color: str, u0: float, u1: float, v0: float, v1: float) -> None:
    r = c.rng
    split = v0 + o.h * 0.55
    if o.style == "delad":
        q = s.path([(u0, split), (u1, split), (u1, v1), (u0, v1)])
        c.path(q, "morker")
        c.ink(q, closed=True, width=1.1)
        _door_boards(c, s, u0, u1, v0, split, color)
        v_top = split
    else:
        _door_boards(c, s, u0, u1, v0, v1, color, n=3 if o.style == "spegel" else None)
        v_top = v1
    if o.style == "spegel":
        for a, b in ((0.10, 0.44), (0.54, 0.92)):
            for q0, q1 in ((0.14, 0.45), (0.55, 0.86)):
                q = s.path([(u0 + o.w * q0, v0 + o.h * a), (u0 + o.w * q1, v0 + o.h * a), (u0 + o.w * q1, v0 + o.h * b), (u0 + o.w * q0, v0 + o.h * b)])
                c.tint(q, "#2b2119", 0.14)
                c.ink(q, closed=True, width=0.7, amp=0.3, opacity=0.7)
    else:
        for t in (0.16, 0.80):
            v = v0 + (v_top - v0) * t
            c.fill(_jig(c, s, u0 + 1.5, v - 2, u1 - 1.5, v + 2, 0.7), color, width=0.8)
        c.ink(s.line((u0 + 3, v0 + (v_top - v0) * 0.2), (u1 - 3, v0 + (v_top - v0) * 0.76)), width=1.0, opacity=0.6)
    if o.window:
        a, b = u0 + o.w * 0.28, u1 - o.w * 0.28
        draw_window(c, s, Window((a + b) / 2, v0 + o.h * 0.62, b - a, o.h * 0.22, panes=(2, 1)))
    x, y = s.at(u1 - 4.5, v0 + o.h * 0.44)
    c.dot(x, y, 1.6, opacity=0.95)
    c.line((x, y + 1), (x + r.uniform(-1, 1), y + 5), width=0.9)


def door_step(c: Sheet, s: Surface, u: float, w: float, v: float = 0) -> None:
    """Trappsteg av sten: en flat häll, eller flera om tröskeln sitter högt."""
    n = max(1, round(v / 7))
    if b := c.i_hus():
        x, y = s.at(u, 0)
        b.steg.append(((x, y + 9), w * 0.62 + 4, 0))
    for i in range(n, -1, -1) if v > 4 else (0,):
        x, y = s.at(u, v - i * 7 if v > 4 else 0)
        ww = w * 0.62 + (i if v > 4 else 1) * 5
        y += 4 + (i * 5 if v > 4 else 2)
        top = [(x - ww, y), (x - ww + 5, y - 6), (x + ww - 2, y - 6), (x + ww + 2, y)]
        frontp = [(x - ww, y), (x + ww + 2, y), (x + ww + 1, y + 5), (x - ww + 1, y + 5.5)]
        c.glaze(translate(frontp, 2, 3), "skugga", opacity=0.4, blur=1.5)
        c.fill(frontp, "granit_mork", width=1.0)
        c.fill(top, "#b9b2a7", width=1.0)
        c.line((x - ww * 0.3, y - 3), (x + ww * 0.1, y - 4), width=0.5, opacity=0.4)


def draw_gate(c: Sheet, s: Surface, o: Gate) -> None:
    color = dorrfarg(c, pick(c, o.color) or c.f.door)
    # En port får en trappa när huset står högt. Ett öppet skjul står med öppningen i marknivå (HouseStand.cs)
    if o.wall == "front" and o.v < 4 and (b := c.i_hus()):
        if o.leaves and not o.infart:
            b.steg.append((s.at(o.u, 0), o.w / 2, 1))
        else:
            b.oppen += [s.at(o.u - o.w / 2, 0), s.at(o.u + o.w / 2, 0)]
    u0, u1, v0, v1 = o.u - o.w / 2, o.u + o.w / 2, o.v, o.v + o.h
    trim = c.f.trim if c.torpet else "#fbf8f0"
    c.fill(_jig(c, s, u0 - 4, v0, u1 + 4, v1 + 5.5, 1.0), trim if o.leaves else c.f.raw, width=1.2)
    hole = s.path([(u0, v0), (u1, v0), (u1, v1), (u0, v1)])
    if o.leaves != 1:
        c.path(hole, "morker")
        with c.clip(hole):
            # Golvet innanför får lite ljus
            c.tint(s.path([(u0, v0), (u1, v0), (u1 - o.w * 0.12, v0 + o.h * 0.20), (u0 + o.w * 0.2, v0 + o.h * 0.20)]), "#8a7050", 0.75)
            if o.inside:
                o.inside(c, s, u0, u1, v0, v1)
            c.shade(s.rect(u0 - 2, v1 - o.h * 0.25, o.w + 4, o.h * 0.3), opacity=0.7, blur=4, color="#4a3d3d")
        c.ink(hole, closed=True, width=1.4)
    mid = o.u
    for i, (a, b) in enumerate(((u0, mid), (mid, u1))):
        if o.leaves == 1 or (o.leaves == 3 and i == 1):
            hang = a if i == 0 else b
            if o.leaves == 1:
                _doorway(c, s, a, b, v0, v1)
            with c.part(f"port_{'vh'[i]}", at=s.at(hang, v0), motion="dorr", when="dorr" if o.leaves == 1 else "fast", mitt=round(s.at(o.u, v0)[0]), bredd=round((b - a) * (1 if i == 0 else -1), 1)):
                _door_boards(c, s, a + 0.4, b - 0.4, v0, v1, color)
                _braces(c, s, a, b, v0, v1, color, i == 0)
        elif o.leaves in (2, 3):
            # Öppen dörr: hänger i gångjärnen och pekar ut mot betraktaren
            with c.utanfor(), c.sist():
                hinge = a if i == 0 else b
                sgn = -1 if i == 0 else 1
                lw = o.w / 2
                leaf = Surface(lambda p, q, hinge=hinge, sgn=sgn: _swing(s, hinge, sgn, p, q), lw, o.h)
                c.blad.append(leaf.path([(0, v0), (lw, v0), (lw, v1), (0, v1)]))
                x, y = leaf.at(lw * 0.5, v0)
                c.glaze(ellipse_points(x + 6, y + 3, lw * 0.5, 4), "skugga", opacity=0.35, blur=2)
                _door_boards(c, leaf, 0, lw, v0, v1, color)
                _braces(c, leaf, 0, lw, v0, v1, color, i == 0)
                if i == 1:
                    c.shade(leaf.path([(0, v0), (lw, v0), (lw, v1), (0, v1)]), opacity=0.25, blur=1)


def _swing(s: Surface, hinge: float, sgn: int, p: float, q: float) -> Point:
    x, y = s.at(hinge, q)
    return (x + sgn * p * 0.62, y + p * 0.42)


def _braces(c: Sheet, s: Surface, a: float, b: float, v0: float, v1: float, color: str, flip: bool) -> None:
    light = c.f.trim if c.torpet else "#fbf8f0"
    h = v1 - v0
    lo, hi = (a + 2, b - 2) if flip else (b - 2, a + 2)
    ribbon(c, s.line((lo, v0 + h * 0.14), (hi, v0 + h * 0.84)), 3.0, light, ink=0.7)
    for t in (0.12, 0.86):
        ribbon(c, s.line((a + 1.5, v0 + h * t), (b - 1.5, v0 + h * t)), 3.6, light, ink=0.75)


def draw_hatch(c: Sheet, s: Surface, o: Hatch) -> None:
    r = c.rng
    u0, u1, v0, v1 = o.u - o.w / 2, o.u + o.w / 2, o.v, o.v + o.h
    c.fill(_jig(c, s, u0 - 3, v0 - 3, u1 + 3, v1 + 3.5, 1.0), c.f.trim if c.torpet else "#fbf8f0", width=1.1)
    if not o.open:
        _door_boards(c, s, u0, u1, v0, v1, c.f.door)
        return
    hole = s.path([(u0, v0), (u1, v0), (u1, v1), (u0, v1)])
    c.path(hole, "morker")
    c.ink(hole, closed=True, width=1.1)
    if not o.hay:
        return
    with c.vara(*o.hay) if isinstance(o.hay, tuple) else c.vara(None):
        x, y = s.at(o.u, v0)
        w = o.w
        heap = [(x - w * 0.52, y + 2), (x - w * 0.42, y - o.h * 0.45), (x - w * 0.1, y - o.h * 0.7), (x + w * 0.3, y - o.h * 0.5),
                (x + w * 0.52, y + 1), (x + w * 0.4, y + 7), (x + w * 0.05, y + 11), (x - w * 0.3, y + 6)]
        c.wash(heap, "halmgult", wet=0.8, offset=0.4)
        for _ in range(26):
            a, b = x + r.uniform(-w * 0.45, w * 0.45), y + r.uniform(-o.h * 0.5, 8)
            c.ink([(a, b), (a + r.uniform(-7, 7), b + r.uniform(-3, 7))], width=0.7, amp=0.4,
                  color=r.choice(["blck_ljus", "#8a6d38", "halmgult_ljus"]), opacity=0.7)
