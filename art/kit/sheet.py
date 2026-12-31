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

from contextlib import contextmanager, nullcontext

from svglib import Canvas, Point, col, densify, ellipse_points, smooth_path, translate, wobble

from kit import bitar, liv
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
    # Ritas tidkartan i stället för bilden? Sätts av kit.building.variants.
    KARTA = False

    # Vilken variant av huset som ritas: 0 är huset som modulen beskriver det. Sätts också av variants.
    VARIANT = 0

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
        self.parts: list[liv.Del] = []
        self.kallor: list[tuple] = []     # (sort, var, när, biten den ritades i, varan den hör till)
        self.varor: list[bitar.Vara] = []  # varorna som är målade på en bit av huset (vara)
        self._vara: tuple | None = None   # varan som ritas just nu
        self.kastar: list[tuple] = []     # det på ett hus som kastar egen skugga (kit/kast.py)
        self.houses: list = []            # husen som ritats, i ordning (House.draw)
        self.blad: list = []              # de öppna portbladen, som ytor i bilden (house.draw_gate)
        self.fonster: dict[int, int] = {} # när varje fönster (id) målades: det som kommer efter kan ligga framför det
        self.oppna_blad: list[str] = []   # det som väggen ritar sist (sist)
        self._clips: list[str] = []
        self._skede: tuple | None = None  # (skede, från, till, rått, råfrån)
        self._saker = 0
        self._mur: tuple | None = None
        self.variant = Sheet.VARIANT
        self.ground_props: list[Point] = []       # var det står saker på gården
        self.i_en_sak = False                     # det som ritas hör till en sak som redan har fått sin plats
        self.krafs: list[tuple] = []      # det som en variant ställer vid väggen: (vad, x, y)
        self.karta = Sheet.KARTA
        # Bilden i bitar (kit/bitar.py): marken, husen och sakerna för sig
        self.bitar: list[bitar.Bit] = []
        self.val: list | None = None      # vad bitarna blev (bitar.ordna)
        self.djup = 0                     # hur många öppna grupper det handritade ligger i
        self._bit: bitar.Bit | None = None
        self._lopande: bitar.Bit | None = None
        self.body = bitar.Losa(self)

    @property
    def torpet(self) -> bool:
        return self.f.id == "torpet"

    # --- bitar ------------------------------------------------------------------

    def los(self) -> bitar.Bit:
        """Biten som tar emot det som ritas utanför alla block."""
        if self._lopande is None:
            self._lopande = self._ny(bitar.Bit(None, tid=self._saker * 0.618 % 1))
        return self._lopande

    def _ny(self, b: bitar.Bit) -> bitar.Bit:
        if self.karta:
            b.body = liv.Tidlapp(self)
        b.vara = self._vara
        self.bitar.append(b)
        return b

    @contextmanager
    def _i(self, b: bitar.Bit):
        if self.djup:                     # mitt i en klippyta: det här hör ihop med det som redan ritas
            yield b
            return
        kept, self._bit, self.body, self._lopande = (self._bit, self.body), b, b.body, None
        try:
            if self._vara and b.vara != self._vara:       # en vara som sitter på något som redan finns
                with self._fangad(b):
                    yield b
            else:
                yield b
        finally:
            self._bit, self.body = kept

    @contextmanager
    def bit(self, slag: str, *fot: Point, namn: str = "", mot: bool = False):
        """Det som ritas i blocket är en bit för sig: "mark" eller "sak", med var saken står. mot: den leder upp till huset. Se kit/bitar.py."""
        if slag == bitar.MARK:
            if self._clips and self._bit:
                yield self
                return
            b = next((q for q in self.bitar if q.slag == bitar.MARK), None) or self._ny(bitar.Bit(bitar.MARK))
        elif self._bit is not None:
            yield self
            return
        else:
            b = self._ny(bitar.Bit(slag, sorted(fot), tid=self._saker * 0.618 % 1, namn=namn, fast=len(fot) > 1, mot=mot))
        with self._i(b):
            yield self

    @contextmanager
    def hus(self, namn: str, fot: list | None = None, lutar: bool = False):
        """Allt i blocket är ett hus. fot är väggarnas fot, [(a, b)] eller [(a, b, "sida")]; annars tas den ur husen i blocket. lutar: det byggs som ett hus men följer marken, som ett bord."""
        b = next((q for q in self.bitar if q.namn == namn), None) or self._ny(bitar.Bit(bitar.HUS, namn=namn))
        if fot is not None:
            b.fast, b.lutar = True, lutar
            b.sten += [(f[0], f[1], f[2] if len(f) > 2 else "fram") for f in fot]
        with self._i(b):
            yield self

    @contextmanager
    def husbit(self, h):
        """Ett House ritas: en bit för sig, eller en del av huset som det sitter på (ett loft, en kupa, en huv)."""
        b = self._bit if self._bit is not None and self._bit.slag == bitar.HUS else None
        if b is None:
            a, q = h.P(0, 0, 0), h.P(h.w, 0, 0)
            b = self.pa_hus(((a[0] + q[0]) / 2, (a[1] + q[1]) / 2))
        if b is None:
            b = self._ny(bitar.Bit(bitar.HUS, namn=f"{round(h.x)},{round(h.y)}"))
        if not b.sten and not b.fast:
            b.sten = h.foten()
        b.hus.append(h)
        with self._i(b):
            yield self

    def i_hus(self) -> "bitar.Bit | None":
        """Huset som ritas just nu."""
        return self._bit if self._bit is not None and self._bit.slag == bitar.HUS else None

    def pa_hus(self, p: Point, marg: float = 4) -> "bitar.Bit | None":
        """Huset som punkten sitter på: väggen eller taket, inte marken vid väggens fot."""
        return next((b for b in reversed(self.bitar) if b.slag == bitar.HUS and any(h.omfattar(p, marg) for h in b.hus)), None)

    @contextmanager
    def sakbit(self, namn: str, x: float, y: float):
        """En sak ställs i (x, y): på marken, på ett hus eller på en annan sak."""
        if self._bit is not None or self.djup:
            yield self
            return
        b = self.pa_hus((x, y))
        if b is None:
            b = self._ny(bitar.Bit(bitar.SAK, [(x, y)], tid=self._saker * 0.618 % 1, namn=namn))
            for q in reversed(self.bitar[:-1]) if namn not in bitar.VAXER else ():
                if q.slag == bitar.SAK and (r := q.ram()) and r[0] <= x <= r[2] and r[1] - 4 <= y < q.fot[0][1] - 8:
                    b.fot, b.fast = q.fot, True      # den står på den andra
                    break
        with self._i(b):
            yield self

    @contextmanager
    def pa(self, s: "Surface"):
        """Det som ritas i blocket sitter på ytan s: en vägg eller ett takfall."""
        b = None if self._bit is not None else self.pa_hus(s.at(s.w / 2, s.h / 2))
        if b is None:
            yield self
            return
        with self._i(b):
            yield self

    def to_svg(self) -> str:
        """Hela bilden, med bitarna i den ordning de ritades."""
        return bitar.svg_av(self, [d for b in self.bitar for d in b.body])

    # --- liv och bygge ---------------------------------------------------------

    @contextmanager
    def part(self, name: str, at: Point, motion: str, when: str = "alltid", clip: bool = False, **extra):
        """
        Det som ritas i blocket rör sig i spelet och hamnar i en egen bild. at är fästet, motion och when
        står i STIL.md. clip tar med ytorna man ritar innanför, så att delen inte sticker ut ur en port.
        """
        if self.frame:
            yield self
            return
        if self._bit is None and not self.djup:
            b = self.pa_hus(at)
            if b is None:                 # något som hänger för sig: den del av en sak som det sitter på
                b = self._ny(bitar.Bit(bitar.SAK, tid=self._saker * 0.618 % 1, namn=name))
                for q in reversed(self.bitar[:-1]):
                    if q.slag == bitar.SAK and (r := q.ram()) and r[0] - 3 <= at[0] <= r[2] + 3 and r[1] - 6 <= at[1] <= r[3] + 2:
                        b.fot, b.fast = q.fot, True
                        break
            with self._i(b), self.part(name, at, motion, when, clip, **extra):
                yield self
            return
        hos = self._bit or self.los()
        if self._vara:
            extra["vara"] = list(self._vara)
        kept, self.body = self.body, liv.Tidlapp(self) if self.karta else []
        try:
            yield self
        finally:
            body, self.body = self.body, kept
            if not self.karta and body:
                if clip:
                    body = [f'<g clip-path="url(#{i})">' for i in self._clips] + body + ["</g>"] * len(self._clips)
                hos.body.append("")       # där delen skulle ha legat
                self.parts.append(liv.Del(name, at, motion, when, extra, body, hos.body[-1].nr, hos))

    @contextmanager
    def vara(self, vara: str | None, lager: str = "ut", antal: int = 1):
        """
        Det som ritas i blocket är en vara som huset gör ("ut"), tar emot ("in") eller har i förråd ("forrad"), och syns i spelet bara
        när det finns minst så många. Med lagret "arbete" syns det medan huset gör varan: stocken i sågen, den halva traktorn. Bröden på stången är fyra block, med antal ett till fyra. Det kan vara något på huset, en sak
        på gården eller en rörlig del. Bygget och den som rivs har inga varor. Högen vid dörren får det som inte ryms i bilden.
        """
        if vara is None:
            yield self
            return
        kept, self._vara, self._lopande = (self._vara, self._lopande), (vara, lager, antal), None
        n = len(self.bitar)
        try:
            if self._bit is not None or self.djup:
                with self._fangad(self._bit or kept[1]):
                    yield self
            else:
                yield self
        finally:
            self._vara, self._lopande = kept[0], kept[1] if self.djup else None
            if self.frame:
                self.bitar[n:] = [b for b in self.bitar[n:] if b.vara is None]

    @contextmanager
    def _fangad(self, b: bitar.Bit):
        """Det som ritas i blocket hör till varan och inte till biten."""
        kept, self.body = self.body, liv.Tidlapp(self) if self.karta else []
        try:
            yield self
        finally:
            body, self.body = [d for d in self.body if d], kept
            if not self.karta and not self.frame and any("<path" in d for d in body):
                body = [f'<g clip-path="url(#{i})">' for i in self._clips] + body + ["</g>"] * len(self._clips)
                b.body.append("")
                self.varor.append(bitar.Vara(*self._vara, body, b.body[-1].nr, b))

    def kalla(self, kind: str, at: Point, when: str = "arbete") -> None:
        """Här kommer det spån, gnistor, ånga, flugor ... när huset är i gång, och på en vara bara när den finns. Spelet ritar dem (HouseLife.cs)."""
        if not self.frame and not self.karta:
            self.kallor.append((kind, at, when, self._bit, self._vara))

    def kast(self, x0: float, x1: float, y: float, hog: float, lag: float = 0, topp: tuple[float, float] | None = None, djup: float = 16) -> None:
        """
        Det här kastar en skugga som varken husets väggar och tak eller sakens egen bild säger: från x0 till x1 på marken där y är
        framkanten, från höjden lag till höjden hog, med överkanten från topp[0] till topp[1] och så djupt bakåt. Se kit/kast.py.
        """
        if not self.frame and not self.karta:
            self.kastar.append((self._bit or self.los(), (x0, x1, y, lag, *(topp or (x0, x1)), hog, djup)))

    def kast_lina(self, a: tuple[float, float], b: tuple[float, float], ha: float, hb: float, tjock: float = 3) -> None:
        """En lina i luften kastar skugga: rakt under den går marken från a till b, och där är den ha och hb högt upp.
        Är a och b samma punkt är det något runt som hänger där, så brett som tjock."""
        if not self.frame and not self.karta:
            self.kastar.append((self._bit or self.los(), (*a, ha, *b, hb, tjock)))

    def kast_pa_taket(self, hus, x0: float, x1: float, upp: float, ner: float | None = None, topp: tuple[float, float] | None = None, djup: float = 14) -> None:
        """Som kast, för det som sitter på nocken: upp och ner är var över- och underkanten är i bilden."""
        y = hus.P(0, hus.d / 2, 0)[1]
        self.kast(x0, x1, y + djup / 2, y - upp, 0 if ner is None else y - ner, topp, djup)

    def fast(self, part: "liv.Del") -> None:
        """Delen ska inte röra sig: lägg tillbaka den där den ritades."""
        part.bit.body.byt(part.nr, "\n".join(part.body))
        self.parts.remove(part)

    @contextmanager
    def skede(self, stage: int, t0: float = 0.0, t1: float | None = None, raw: str | None = None, r: float = 0.0):
        """När det som ritas i blocket byggs. raw och r säger vad som syns på platsen innan, och från när (skedet VAGG)."""
        before, self._skede = self._skede, (stage, t0, t0 if t1 is None else t1, raw, r)
        try:
            yield self
        finally:
            self._skede = before

    @contextmanager
    def utanfor(self):
        """Det som ritas i blocket sticker ut från väggen (en öppen port, ett trappsteg) och kommer dit för sig."""
        before, self._skede = self._skede, None
        try:
            yield self
        finally:
            self._skede = before

    @contextmanager
    def sist(self):
        """
        Det som ritas i blocket läggs överst på väggen när alla öppningar är ritade (House._openings). Slumpen går i samma ordning
        som om det ritats här, så resten av huset ser likadant ut.
        """
        n = len(self.body)
        yield self
        if self.karta:                    # tidkartan har portbladen i ett eget lager
            return
        self.oppna_blad += [str(d) for d in self.body[n:]]
        del self.body[n:]

    @contextmanager
    def mura(self, stage: int, low: float, high: float, t0: float = 0.0, t1: float = 1.0):
        """Som skede, men varje penseldrag får tiden efter hur högt det sitter: low är foten och high toppen, i bildens y."""
        with self.skede(stage, t0):
            before, self._mur = self._mur, (low, high, t0, t1)
            try:
                yield self
            finally:
                self._mur = before

    def en_sak(self) -> None:
        """Nästa sak på gården. Sakerna ställs dit en i taget när huset är färdigt."""
        self._saker += 1

    def sak(self):
        """Bråten vid ett bygge (virke, sågbock, hink) ligger där från början."""
        if self.karta and self.frame and self._skede is None:
            return self.skede(liv.GRUND, 0.0)
        return self.skede(*self._skede) if self._skede else nullcontext()

    def tidfarg(self, d: str = "") -> str:
        if self._skede and self._mur:
            low, high, t0, t1 = self._mur
            ys = [float(v) for v in liv._NUM.findall(d)][1::2]
            t = min(1.0, max(0.0, (low - sum(ys) / len(ys)) / (low - high)))
            return f"rgb(0,0,{liv.hustal(self._skede[0], t0 + (t1 - t0) * t)})"
        if self._skede:
            stage, t0, _, raw, r = self._skede
            return f"rgb(0,{liv.ratal(raw, r)},{liv.hustal(stage, t0)})"
        return f"rgb(0,0,{liv.hustal(liv.FARG, 0.70 + 0.30 * (self._saker * 0.618 % 1))})"

    def stomtid(self, d: str) -> int:
        """Tiden för ett penseldrag i stommen: skedet som gäller, annars efter hur högt det sitter."""
        if self._skede:
            return liv.stomtal(self._skede[0], self._skede[1])
        ys = [float(v) for v in liv._NUM.findall(d)][1::2]
        if max(ys) < self.height * 0.36:       # det som sitter uppe på taket (klockstapeln, skylten) reses med det
            return liv.stomtal(liv.TAKSTOL, 0.98)
        return liv.stomtal(liv.STOMME, 1 - (sum(ys) / len(ys)) / self.height)

    def tidrutor(self, s: "Surface", poly: list[Point], du: float, dv: float, fn) -> None:
        """
        Tidkartans rutnät på en vägg eller ett takfall: fn(u, v) ger (skede, tid, rått, råtid) för rutan. u och v är
        0–1 över ytan. Ritar inget i den vanliga bilden.
        """
        if not self.karta:
            return
        us, vs = [p[0] for p in poly], [p[1] for p in poly]
        u0, u1, v0, v1 = min(us), max(us), min(vs), max(vs)
        nu, nv = max(1, round((u1 - u0) / du)), max(1, round((v1 - v0) / dv))
        body = self.body
        if not self.frame:
            with self.clip(s.path(poly)):
                self._rutor(s, u0, u1, v0, v1, nu, nv, fn, lambda t, d: list.append(
                    body, f'<path d="{d}" fill="rgb(0,{liv.ratal(t[2], t[3])},{liv.hustal(t[0], t[1])})"/>'))
        else:
            self._rutor(s, u0, u1, v0, v1, nu, nv, fn, lambda t, d: body.balk(liv.stomtal(t[0], t[1]), d))

    @staticmethod
    def _rutor(s, u0, u1, v0, v1, nu, nv, fn, put) -> None:
        for i in range(nu):
            for j in range(nv):
                a, b = u0 + (u1 - u0) * i / nu, u0 + (u1 - u0) * (i + 1) / nu + 0.6
                e, f = v0 + (v1 - v0) * j / nv, v0 + (v1 - v0) * (j + 1) / nv + 0.6
                pts = [s.at(a, e), s.at(b, e), s.at(b, f), s.at(a, f)]
                put(fn((i + 0.5) / nu, (j + 0.5) / nv), "M" + " L".join(f"{x:.1f},{y:.1f}" for x, y in pts) + "Z")

    def tidlager(self, b: "bitar.Bit | None") -> tuple[str, str]:
        """Tidkartans två lager för en bit: (huset, sakerna) för det färdiga huset, (bjälkarna, golvet) för stommen."""
        k = b.body if b else liv.Tidlapp(self)
        if self.frame:
            # Det som byggs först ligger överst, så att ingen bjälke får hål där nästa ska sitta
            lager, clips = ([b for _, b in sorted(k.balkar, key=lambda q: -q[0])], k.golv), ""
        else:
            lager, clips = (list(k), k.saker), "".join(d for d in self.defs if d.startswith("<clipPath"))
        head = (f'<svg xmlns="http://www.w3.org/2000/svg" width="{self.width}" height="{self.height}" '
                f'viewBox="0 0 {self.width} {self.height}" shape-rendering="crispEdges">\n<defs>{clips}</defs>\n')
        return tuple(head + "\n".join(body) + "\n</svg>\n" for body in lager)

    # --- varianter --------------------------------------------------------------

    def annan(self, *key) -> random.Random | None:
        """Slumpen för en variant av huset, eller None i grundutförandet."""
        return random.Random(f"variant{self.variant}|{self.seed}|" + "|".join(str(k) for k in key)) if self.variant else None

    def nyans(self, pts: list[Point]) -> None:
        """Takets ton i en variant: mörkare och brunare, eller urblekt av solen."""
        if self.variant and not self.karta:
            with self.clip(pts):
                self.path(pts, ("#5b4032", "#f0dcae")[(self.variant - 1) % 2], (0.26, 0.24)[(self.variant - 1) % 2])

    # --- slump ---------------------------------------------------------------

    def own_rng(self, *key) -> "_OwnRng":
        return _OwnRng(self, "|".join(str(k) for k in (self.seed, *key)))

    def chance(self, p: float) -> bool:
        return self.rng.random() < p

    # --- penslar -------------------------------------------------------------

    def clip(self, *shapes: list[Point]) -> "_Clip":
        """Det som ritas syns bara innanför formen, eller innanför någon av dem om de är flera."""
        return _Clip(self, *shapes)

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
        with self.bit("mark"), self.own_rng("ground", cx, cy):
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
    def __init__(self, sheet: Sheet, *shapes: list[Point]):
        self.sheet = sheet
        self.cid = sheet._id("clip")
        sheet.defs.append(f'<clipPath id="{self.cid}">' + "".join(f'<path d="{smooth_path(q, True)}"/>' for q in shapes) + '</clipPath>')

    def __enter__(self):
        self.sheet.body.append(f'<g clip-path="url(#{self.cid})">')
        self.sheet._clips.append(self.cid)
        return self.sheet

    def __exit__(self, *exc):
        self.sheet._clips.pop()
        self.sheet.body.append("</g>")
