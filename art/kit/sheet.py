"""
Arket: en Canvas som vet vilken byggnad den ritar, för vilket läger, och hur sned den ska vara.

Utöver svglibs akvarell (`wash`) och bläck (`ink`) finns här:

- `clip`      allt i blocket stannar innanför en yta, så att bräder och pannor kan ritas slarvigt
- `tint`      en tunn, billig färgfläck utan filter, för enskilda bräder, pannor och stenar
- `shade`     skugga som mörknar det som ligger under (multiply), som en andra lavering
- `fill`      det vanliga för små saker: papper, färg och en mörkare kant, utan filter
- `own_rng`   egen slump för ett block, så att en ny hink inte ritar om resten av bilden
"""
from __future__ import annotations

import math
import random

from svglib import Canvas, Point, col, densify, ellipse_points, smooth_path, translate, wobble

from kit.factions import FACTIONS, Faction

TILE = 128


class Warp:
    """Mjukt tvådimensionellt brus som flyttar punkter någon pixel. Hela huset får samma skevhet."""

    def __init__(self, seed: int, amp: float, scale: float = 62.0):
        rng = random.Random(f"warp{seed}")
        self.amp, self.scale, self.n = amp, scale, 16
        self.gx = [[rng.uniform(-1, 1) for _ in range(self.n)] for _ in range(self.n)]
        self.gy = [[rng.uniform(-1, 1) for _ in range(self.n)] for _ in range(self.n)]

    def _at(self, g, x: float, y: float) -> float:
        x, y = x / self.scale, y / self.scale
        i, j = math.floor(x), math.floor(y)
        tx, ty = x - i, y - j
        tx, ty = tx * tx * (3 - 2 * tx), ty * ty * (3 - 2 * ty)
        n = self.n
        a = g[j % n][i % n] * (1 - tx) + g[j % n][(i + 1) % n] * tx
        b = g[(j + 1) % n][i % n] * (1 - tx) + g[(j + 1) % n][(i + 1) % n] * tx
        return a * (1 - ty) + b * ty

    def __call__(self, x: float, y: float) -> Point:
        return (x + self.amp * self._at(self.gx, x, y), y + self.amp * self._at(self.gy, x, y))


class Surface:
    """En plan yta i bilden (vägg eller takfall) med egna mått: u längs, v uppåt, i pixlar."""

    def __init__(self, fn, w: float, h: float):
        self.fn, self.w, self.h = fn, w, h

    def at(self, u: float, v: float) -> Point:
        return self.fn(u, v)

    def path(self, pts: list[Point], closed: bool = True, step: float = 9.0) -> list[Point]:
        return [self.fn(u, v) for u, v in densify(pts, closed, step)]

    def rect(self, u: float, v: float, w: float, h: float, step: float = 9.0) -> list[Point]:
        """Rektangel med nedre vänstra hörnet i (u, v)."""
        return self.path([(u, v), (u + w, v), (u + w, v + h), (u, v + h)], True, step)

    def full(self) -> list[Point]:
        return self.rect(0, 0, self.w, self.h)

    def line(self, a: Point, b: Point, step: float = 9.0) -> list[Point]:
        return self.path([a, b], False, step)


class Sheet(Canvas):
    def __init__(self, tiles_w: int, tiles_h: int, over: int, seed: int,
                 faction: str = "torpet", frame: bool = False):
        """
        tiles_w, tiles_h  fotavtrycket i rutor
        over              hur många pixlar (1×) taket får sticka upp ovanför fotavtrycket
        faction           "torpet" eller "storgarden"
        frame             rita stommen i stället för det färdiga huset
        """
        super().__init__(tiles_w * TILE, tiles_h * TILE + over, seed)
        self.seed = seed
        self.tiles = (tiles_w, tiles_h)
        self.over = over
        self.f: Faction = FACTIONS[faction]
        self.frame = frame
        self.warp = Warp(seed, self.f.warp)
        # Dörrutan är rutan under byggnaden, kolumn bredd/2 avrundat nedåt (se Building.EntranceFor).
        self.door_x = (tiles_w // 2 + 0.5) * TILE

    @property
    def torpet(self) -> bool:
        return self.f.id == "torpet"

    # --- slump ---------------------------------------------------------------

    def own_rng(self, *key) -> "_OwnRng":
        return _OwnRng(self, "|".join(str(k) for k in (self.seed, *key)))

    def chance(self, p: float) -> bool:
        return self.rng.random() < p

    # --- penslar -------------------------------------------------------------

    def clip(self, points: list[Point]) -> "_Clip":
        return _Clip(self, points)

    def path(self, points: list[Point], fill: str, opacity: float = 1.0, multiply: bool = False) -> None:
        style = ' style="mix-blend-mode:multiply"' if multiply else ""
        self.body.append(f'<path d="{smooth_path(points, True)}" fill="{col(fill)}" opacity="{opacity:.2f}"{style}/>')

    def tint(self, points: list[Point], color: str, opacity: float = 0.3, amp: float = 0.7,
             multiply: bool = False) -> None:
        self.path(wobble(points, self.rng, closed=True, amp=amp, step=7), color, opacity, multiply)

    def shade(self, points: list[Point], opacity: float = 0.35, blur: float = 2.5, color: str = "#6d5d6b") -> None:
        """Skugga som en andra lavering: mörknar färgen under i stället för att täcka den."""
        fid = self._id("sh")
        self.defs.append(f'<filter id="{fid}" x="-30%" y="-30%" width="160%" height="160%">'
                         f'<feGaussianBlur stdDeviation="{blur}"/></filter>')
        pts = wobble(points, self.rng, closed=True, amp=1.4, step=9)
        self.body.append(f'<g style="mix-blend-mode:multiply" opacity="{opacity:.2f}">'
                         f'<path d="{smooth_path(pts, True)}" fill="{col(color)}" filter="url(#{fid})"/></g>')

    def fill(self, points: list[Point], color: str, width: float = 1.1, dark: str | None = None,
             ink: bool = True, opacity: float = 0.86) -> None:
        """
        En liten sak: papper, färg som inte riktigt fyller konturen, skugga till höger, bläck.
        `dark` är skuggsidans färg; annars mörknar grundfärgen av sig själv.
        """
        pts = densify(points, True, 5)
        self.path(pts, "papper")
        dx, dy = self.rng.uniform(-0.5, 0.7), self.rng.uniform(-0.4, 0.6)
        self.path(wobble(translate(pts, dx, dy), self.rng, True, amp=0.5, step=5), color, opacity)
        xs, ys = [p[0] for p in points], [p[1] for p in points]
        w, h = max(xs) - min(xs), max(ys) - min(ys)
        if min(w, h) > 5:
            with self.clip(points):
                a = min(xs) + w * self.rng.uniform(0.58, 0.68)
                self.path(wobble([(a, min(ys) - 2), (max(xs) + 2, min(ys) - 2), (max(xs) + 2, max(ys) + 2),
                                  (a - w * 0.08, max(ys) + 2)], self.rng, True, amp=1.0, step=6),
                          dark or "#7a6a72", 0.55 if dark else 0.30, multiply=dark is None)
        if ink:
            self.ink(points, closed=True, width=width, amp=0.6)

    def patch_color(self, points: list[Point], color: str, wet: float = 0.7, offset: float = 0.8,
                    blots: tuple[str, ...] = (), n: int = 4, strength: float = 0.28) -> None:
        """Stor yta: akvarell i botten och några flammor av andra pigment, som våt färg som runnit ihop."""
        self.wash(points, color, wet=wet, offset=offset)
        if not blots:
            return
        xs, ys = [p[0] for p in points], [p[1] for p in points]
        w, h = max(xs) - min(xs), max(ys) - min(ys)
        with self.clip(points):
            for i in range(n):
                cx, cy = self.rng.uniform(min(xs), max(xs)), self.rng.uniform(min(ys), max(ys))
                r = self.rng.uniform(0.12, 0.28)
                self.glaze(ellipse_points(cx, cy, max(8, w * r), max(6, h * r), n=12, rot=self.rng.uniform(-0.6, 0.6)),
                           blots[i % len(blots)], opacity=strength * self.rng.uniform(0.6, 1.2), blur=5)

    def wash(self, points, color, opacity=1.0, wet=1.0, grain=1.0, offset=1.3, wobble_amp=1.5, solid=True) -> None:
        """
        Som svglibs wash. Filtret knuffar färgen nedåt höger när den är våt; det räknas bort här så att
        färgen ligger rätt och bara glider någon pixel utanför linjen.
        """
        if solid:
            self.body.append(f'<path d="{smooth_path(densify(points, True, 6), True)}" fill="{col("papper")}"/>')
        k = -max(0.0, 4.4 * (wet - 0.40)) * self.fx + 0.5
        super().wash(translate(points, k, k), color, opacity=opacity, wet=wet, grain=grain, offset=offset,
                     wobble_amp=wobble_amp, solid=False)

    def ground(self, cx: float, cy: float, rx: float, ry: float, color: str = "jord", opacity: float = 0.42,
               path: bool = True) -> None:
        """
        Gårdsplanen: upptrampad jord som huset står i, med grus, strån och grästuvor i kanten.
        (cx, cy) ska ligga vid framväggens fot. path trampar upp en gång från planen till dörrutan.
        """
        r = self.rng
        with self.own_rng("ground", cx, cy):
            r = self.rng
            edge = wobble(ellipse_points(cx, cy, rx, ry, n=34), r, True, amp=min(9, ry * 0.16), step=9, freq=0.05)
            edge = [(min(self.width - 9, max(6, x)), min(self.height - 2, y)) for x, y in edge]
            if path:
                # Kanten dras ner till bildens underkant där dörren är, så att gården möter stigen
                w = 13 if self.tiles[0] == 1 else 20
                dx, h = self.door_x, self.height
                low = [p for p in edge if p[1] > cy and abs(p[0] - dx) > w * 1.5]
                right = sorted((p for p in low if p[0] > dx), key=lambda p: -p[0])
                left = sorted((p for p in low if p[0] < dx), key=lambda p: -p[0])
                upper = [p for p in edge if p[1] <= cy]
                upper.sort(key=lambda p: p[0])
                edge = upper + right + [(dx + w, h - 1), (dx - w, h - 1)] + left
            self.wash(edge, color, opacity=opacity, wet=1.3, grain=1.4, solid=False)
            for _ in range(6):
                a, q = r.uniform(0, math.tau), r.uniform(0.1, 0.7)
                x, y = cx + rx * q * math.cos(a), cy + ry * q * math.sin(a)
                w = min(34, rx * r.uniform(0.14, 0.28))
                blob = wobble(ellipse_points(x, y, w, w * r.uniform(0.28, 0.42), n=14), r, True, amp=3, step=6, freq=0.1)
                self.wash(blob, r.choice(["jord_mork", "#c4a578", "#c4a578"]), opacity=opacity * 0.6, wet=1.2, grain=1.4, solid=False)
            for _ in range(int(rx / 3.2)):
                a, q = r.uniform(0, math.tau), r.uniform(0.2, 1.0) ** 0.6
                x, y = cx + rx * q * math.cos(a), min(self.height - 3, cy + ry * q * math.sin(a))
                k = r.random()
                if k < 0.55:
                    self.dot(x, y, r.uniform(0.6, 1.4), color=r.choice(["jord_mork", "granit", "#d8c7a2"]), opacity=0.7)
                else:
                    self.line((x, y), (x + r.uniform(-6, 6), y + r.uniform(-1, 1)), width=0.7, color="jord_mork", opacity=0.6)
            for x, y in edge[::3]:
                if r.random() < 0.55 and 9 < x < self.width - 9:
                    for k in (-3, -0.5, 2.5):
                        self.ink([(x + k * 0.4, y), (x + k + r.uniform(-1, 1), y - r.uniform(4, 8))], width=1.0, amp=0.1,
                                 color=r.choice(["mossgront", "mossgront_mork", "ang_mork"]), opacity=0.85)


class _OwnRng:
    def __init__(self, sheet: Sheet, key: str):
        self.sheet, self.key = sheet, key

    def __enter__(self):
        self.saved = self.sheet.rng
        self.sheet.rng = random.Random(self.key)
        return self.sheet

    def __exit__(self, *exc):
        self.sheet.rng = self.saved


class _Clip:
    def __init__(self, sheet: Sheet, points: list[Point]):
        self.sheet = sheet
        self.cid = sheet._id("clip")
        sheet.defs.append(f'<clipPath id="{self.cid}"><path d="{smooth_path(points, True)}"/></clipPath>')

    def __enter__(self):
        self.sheet.body.append(f'<g clip-path="url(#{self.cid})">')
        return self.sheet

    def __exit__(self, *exc):
        self.sheet.body.append("</g>")
