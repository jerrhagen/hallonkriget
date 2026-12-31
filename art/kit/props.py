"""
Bråten runt husen. Varje funktion ritar en sak som står på marken i (x, y) och tar

    s      storlek, 1 = rätt mot dörrar och folk
    flip   -1 speglar i sidled

Varje sak slumpas för sig, så att en ny sak på gården inte ritar om de andra. Lägret styr färg och
slitage: hinken är rostig på Torpet och ny på Storgården.
"""
from __future__ import annotations

import functools
import math

from svglib import Point, densify, ellipse_points, rotate

from kit.house import ribbon
from kit.sheet import Sheet, Surface


class Pen:
    """Lokalt koordinatsystem: (0, 0) är marken under saken, y uppåt är negativt."""

    def __init__(self, c: Sheet, x: float, y: float, s: float = 1.0, flip: int = 1, rot: float = 0.0):
        self.c, self.x, self.y, self.s, self.flip, self.rot = c, x, y, s, flip, rot
        self.r = c.rng
        self.torpet = c.torpet

    def m(self, pts: list[Point]) -> list[Point]:
        if self.rot:
            pts = rotate(pts, 0, 0, self.rot)
        return [(self.x + a * self.s * self.flip, self.y + b * self.s) for a, b in pts]

    def fill(self, pts, color, width=1.0, **kw):
        self.c.fill(self.m(pts), color, width=width, **kw)

    def ell(self, cx, cy, rx, ry, color, width=1.0, rot=0.0, n=16, **kw):
        self.c.fill(self.m(ellipse_points(cx, cy, rx, ry, n=n, rot=rot)), color, width=width, **kw)

    def ink(self, pts, width=0.8, color="blck", opacity=0.85, amp=0.4, closed=False):
        self.c.ink(self.m(pts), width=width, color=color, opacity=opacity, amp=amp, closed=closed)

    def stick(self, a, b, width=2.6, color=None, ink=0.8):
        ribbon(self.c, self.m([a, b]), width * self.s, color or ("gratt_tra" if self.torpet else "#c9a878"), ink=ink)

    def flat(self, pts, color, opacity=0.9):
        """Bara en färgfläck, utan bläck. Raka sträckor förblir raka."""
        self.c.path(densify(self.m(pts), True, 4) if len(pts) < 6 else self.m(pts), color, opacity)

    def dot(self, a, b, r, color="blck", opacity=0.85):
        x, y = self.m([(a, b)])[0]
        self.c.dot(x, y, r * self.s, color=color, opacity=opacity)

    def part(self, name, at, motion, when="alltid", **extra):
        """En del av saken som rör sig. at är fästet i sakens egna mått."""
        return self.c.part(name, self.m([at])[0], motion, when, **extra)

    def shadow(self, rx, ry=None, cx=0.0, cy=0.0, opacity=0.40):
        x, y = self.m([(cx, cy)])[0]
        self.c.glaze(ellipse_points(x + 2.5, y + 0.5, rx * self.s, (ry or rx * 0.3) * self.s, n=14), "skugga", opacity=opacity, blur=1.8)


# Kryddorna på gården: det som får flytta på sig och bytas mot något annat i en variant av huset. De andra sakerna
# säger vad huset är till för och står kvar.
# Ingen av dem får se ut som en vara: säckar, mjölkkannor, ved och fulla lådor ritas med Sheet.vara, så att de bara syns när de finns.
KRYDDOR = ("bucket", "barrel", "basket", "crate", "flower_pot", "weeds", "stone", "boots")
BYTEN = {"bucket": "boots", "barrel": "crate", "crate": "barrel", "flower_pot": "weeds", "weeds": "stone", "stone": "weeds"}


def prop(fn):
    name = fn.__name__

    @functools.wraps(fn)
    def wrapped(c: Sheet, x: float, y: float, s: float = 1.0, flip: int = 1, rot: float = 0.0, **kw):
        c.en_sak()
        do = fn
        # Det som hör till en annan sak (tunnan som kvastarna står i) flyttas och byts inte för sig
        pa_marken = not c.i_en_sak and not c.frame and c._skede is None and y > max((h.y + 2 for h in c.houses), default=c.height - 34)
        if pa_marken:
            if name in KRYDDOR and not c._vara and (r := c.annan(name, round(x), round(y))):
                if r.random() < 0.16:
                    return None
                if r.random() < 0.40 and name in BYTEN and not kw.get("contents"):
                    do, kw = globals()[BYTEN[name]].__wrapped__, {}
                x, y = min(c.width - 14, max(14, x + r.uniform(-9, 9))), min(c.height - 5, y + r.uniform(-3, 4))
                flip = flip if r.random() < 0.5 else -flip
            c.ground_props.append((x, y))
        ute, c.i_en_sak = c.i_en_sak, True
        try:
            with c.sakbit(name, x, y), c.own_rng(name, round(x, 1), round(y, 1)), c.sak():
                return do(Pen(c, x, y, s, flip, rot), **kw)
        finally:
            c.i_en_sak = ute
    return wrapped


def krafs(c: Sheet) -> None:
    """En eller två saker till vid väggens fot i en variant, där inget annat står och inte framför en dörr."""
    r = c.annan("krafs")
    if not r or not c.houses:
        return
    # Ett loft som skjuter ut är bredare än huset under, men vid dess fot kan ingenting stå
    h = max((q for q in c.houses if not q.uppe(c.houses)), key=lambda q: q.w)
    # Står huset på pelare eller fötter är marken där de slutar
    golv = max([p[1] for b in c.bitar if h in b.hus and b.fast for f in b.sten for p in f[:2]], default=h.y)
    golv = golv if golv > h.y + 10 else h.y
    dorrar = [h.front().at(o.u, 0)[0] for o in h.openings if o.wall == "front" and type(o).__name__ in ("Door", "Gate")]
    bredd = [o.w for o in h.openings if o.wall == "front" and type(o).__name__ in ("Door", "Gate")]
    platser = [h.x + 4 + i * 11 for i in range(int(h.w / 11))]
    r.shuffle(platser)
    val = ["flower_pot", "stone", "weeds", "basket", "boots", "bucket", "barrel"] if c.torpet else ["flower_pot", "bucket", "barrel", "crate"]
    r.shuffle(val)
    kvar = 2 if c.tiles[0] > 1 else 1
    for x in platser:
        y = golv + r.uniform(5, 9)
        if any(abs(x - d) < b * 0.75 + 12 for d, b in zip(dorrar, bredd)) or abs(x - c.door_x) < 24:
            continue
        if any(abs(x - a) < 19 and abs(y - b) < 26 for a, b in c.ground_props):
            continue
        vad, fore = val.pop(), len(c.bitar)
        globals()[vad](c, x, y, s=0.85)
        for b in c.bitar[fore:]:
            # Den står på marken, också när bilden av en högre sak räcker upp bakom den. Annars får den den sakens fot, och
            # skuggan och marken i en backe räknas därifrån
            b.krafs, b.fot, b.fast = True, [(x, y)], False
        c.krafs.append((vad, x, y))
        kvar -= 1
        if not kvar:
            return


# --- kärl ------------------------------------------------------------------------


@prop
def bucket(p: Pen, color=None, water=False):
    """Hink av plåt eller emalj, med bygel. Tom: en hink med vatten i är en vara."""
    col_ = color or ("#98a09d" if p.torpet else "#c6cfce")
    p.shadow(9)
    p.fill([(-6, 0), (-8, -14), (8, -14), (6, 0)], col_)
    p.ell(0, -14, 8, 2.7, "vatten" if water else "#4d5355", width=0.9)
    p.ink([(-8, -14), (-7, -21), (0, -24.5), (7, -21), (8, -14)], width=0.8)
    p.ink([(-7, -5), (0, -4), (6.8, -5)], width=0.6, opacity=0.6)
    if p.torpet:
        p.flat(ellipse_points(-3, -5, 2.6, 1.8, n=8), "rost", 0.6)


@prop
def barrel(p: Pen, water=True, lid=False):
    """Trätunna med järnband; regntunna när water är True."""
    p.shadow(13)
    p.fill([(-9, 0), (-11.5, -8), (-11.8, -17), (-10, -26), (10, -26), (11.8, -17), (11.5, -8), (9, 0)],
           "#8e7a5e" if p.torpet else "#b59a72", width=1.3)
    for u in (-6.5, -2.5, 2, 6.5):
        p.ink([(u * 0.9, -1), (u * 1.15, -13), (u * 0.98, -25)], width=0.6, opacity=0.6)
    for v in (-5.5, -20):
        p.ink([(-11, v), (0, v + 1.8), (11, v)], width=2.0, color="blck_ljus")
    if lid:
        p.ell(0, -26, 10.5, 3.4, "#a58f6d", width=1.1)
        p.ink([(-9, -26.6), (9, -25.6)], width=0.6)
    else:
        p.ell(0, -26, 10.2, 3.4, "#33424a" if water else "morker", width=1.1)
        if water:
            p.ink([(-5, -26.5), (1, -27)], width=0.9, color="vatten_ljus", opacity=0.8)


@prop
def milk_can(p: Pen):
    """Mjölkkanna."""
    p.shadow(9)
    p.fill([(-7, 0), (-7.5, -15), (-4.5, -20), (-4.5, -24), (4.5, -24), (4.5, -20), (7.5, -15), (7, 0)], "#aab3b1", width=1.1)
    p.ell(0, -25, 5.6, 2.2, "#c3cac8", width=0.9)
    p.ink([(-7, -5), (7, -5)], width=0.6)
    p.ink([(6.8, -16), (10, -14), (9, -9), (7.2, -9)], width=1.1)


@prop
def basket(p: Pen, fill_color=None, vara=None, lager="ut"):
    """Flätad korg, tom eller med något runt i. vara: fem stycken, som syns en och en."""
    p.shadow(11)
    if fill_color:
        for i, (a, b) in enumerate(((-5, -11), (5, -11), (0, -13), (-2, -10), (3, -10))):
            with p.c.vara(vara, lager, i + 1):
                p.ell(a, b, 3.6, 3.2, fill_color, width=0.7, n=9)
    p.fill([(-8, 0), (-10.5, -10), (10.5, -10), (8, 0)], "#c39a58", width=1.1)
    for v in (-3, -6.5):
        p.ink([(-9.4, v), (0, v + 0.8), (9.4, v)], width=0.6)
    for u in (-6, -3, 0, 3, 6):
        p.ink([(u, -0.5), (u * 1.25, -9.5)], width=0.6)
    p.ink([(-10, -10), (-7, -20), (0, -23), (7, -20), (10, -10)], width=1.4, color="#7d5c30")


@prop
def crate(p: Pen, w=24, h=14, contents=None, blommor=None):
    """Låda av spjälor. contents: färg på det som ligger i. blommor: plantor till salu, i den färgen."""
    p.shadow(w * 0.6)
    a = w / 2
    p.fill([(-a, -h), (-a + 5, -h - 6), (a + 5, -h - 6), (a, -h)], contents or "#6e5a44")
    if contents:
        for i in range(7):
            p.ell(-a + 5 + i * (w - 6) / 6, -h - 3 + p.r.uniform(-1, 1), 3, 2.6, contents, width=0.6, n=8)
    if blommor:
        for i in range(34):
            u, v = p.r.uniform(-a + 2, a + 3), -h - p.r.uniform(0, 11)
            p.flat(ellipse_points(u, v, 3.0, 2.2, n=7, rot=p.r.uniform(0, 3)), p.r.choice(["mossgront", "gron_farg", "mossgront_mork"]), 0.95)
        for i in range(11):
            u, v = -a + 3 + i * (w - 2) / 10, -h - p.r.uniform(6, 13)
            p.ell(u, v, 2.3, 2.1, blommor, width=0.5, n=8)
    p.fill([(a, 0), (a + 5, -5), (a + 5, -h - 6), (a, -h)], "#8d6f49")
    for i in range(3):
        v0 = -h * i / 3
        p.fill([(-a, v0 - 0.6), (a, v0 - 0.2), (a, v0 - h / 3 + 0.8), (-a, v0 - h / 3 + 0.6)], p.r.choice(["#c4a06c", "#b8945f", "#d0b07d"]), width=0.8)
    for u in (-a + 2, a - 2):
        p.stick((u, 0), (u, -h), 2.6, "#b08d5a", ink=0.6)


@prop
def sack(p: Pen, color="#c9b78f", tied=True, rand=None):
    """Säck. rand: två ränder i den färgen, som på mjölsäcken i förrådets lista."""
    p.shadow(11)
    p.fill([(-9, 0), (-11, -8), (-8, -18), (-3, -22), (4, -22), (8, -17), (10.5, -8), (9, 0)], color, width=1.2)
    if tied:
        p.fill([(-3, -21), (-6, -27), (0, -25), (6, -27.5), (3.5, -21)], color, width=0.9)
        p.ink([(-3.5, -21.5), (4, -21.5)], width=1.5, color="#7d5c30")
    if rand:
        for u in (-1.6, 2.4):
            p.flat([(u - 1.0, -1), (u - 0.8, -12), (u * 0.8 - 0.8, -20), (u * 0.8 + 0.8, -20), (u + 0.9, -12), (u + 0.9, -1)], rand, 0.9)
    p.ink([(-5, -4), (-3, -11), (-4, -17)], width=0.6, opacity=0.6)
    p.ink([(4, -3), (5, -9)], width=0.6, opacity=0.6)


@prop
def flower_pot(p: Pen, bloom="pelargon"):
    p.shadow(7)
    p.fill([(-5, 0), (-6.5, -10), (6.5, -10), (5, 0)], "tegel")
    p.fill([(-7.2, -9), (-7.2, -12), (7.2, -12), (7.2, -9)], "tegel_ljus", width=0.8)
    for _ in range(14):
        a, b = p.r.uniform(-8.5, 8.5), p.r.uniform(-24, -12)
        p.flat(ellipse_points(a, b, 3.4, 2.4, n=7, rot=p.r.uniform(0, 3)), p.r.choice(["mossgront", "gron_farg", "mossgront_mork", "#7f9a55"]), 0.95)
    for _ in range(7):
        a, b = p.r.uniform(-7.5, 7.5), p.r.uniform(-27, -16)
        p.flat(ellipse_points(a, b, 2.5, 2.2, n=7), bloom, 0.95)
        p.ink(ellipse_points(a, b, 2.5, 2.2, n=7), width=0.4, closed=True, opacity=0.5)


@prop
def pan(p: Pen, r=6, color="#7f8785"):
    """Kastrull på golvet eller upphängd."""
    p.fill([(-r, 0), (-r, -r * 0.9), (r, -r * 0.9), (r, 0)], color)
    p.ell(0, -r * 0.9, r, r * 0.3, "#4d5355", width=0.8)
    p.stick((r, -r * 0.7), (r * 2.3, -r * 0.95), 1.8, "#5a5f5f", ink=0.6)


# --- virke och ved --------------------------------------------------------------------


@prop
def potato_sack(p: Pen):
    """Öppen säck med potatis, som varans ikon."""
    p.shadow(11)
    p.fill([(-9, 0), (-11, -8), (-9, -18), (9, -18), (10.5, -8), (9, 0)], "#b48a5e", width=1.2)
    p.ell(0, -18, 9.4, 3.2, "#8a6540", width=1.0)
    for a, b in ((-5, -19), (5, -19.4), (0, -20.6), (-2, -17.8), (3, -17.6)):
        p.ell(a, b, 3.8, 3.0, p.r.choice(("#cda06a", "#c0925c", "#d8b07c")), width=0.8, n=9)
    p.ink([(-5, -4), (-4, -12)], width=0.6, opacity=0.6)


def log_end(p: Pen, a: float, b: float, r: float) -> None:
    """Ändan av ett vedträ: rund eller kluven, med årsringar."""
    q = p.r
    k = q.random()
    face = q.choice(["kluven_ved", "#dcb67a", "#eed3a2", "#d2a56a"])
    if k < 0.45:
        pts = ellipse_points(a, b, r, r * 0.92, n=11)
    else:
        rot = q.uniform(0, math.tau)
        pts = [(a + r * math.cos(rot + t), b + r * 0.95 * math.sin(rot + t)) for t in (0, 0.5, 1.0, 1.5, 2.1, 2.7)] + [
            (a - r * 0.75 * math.cos(rot + 1.35), b - r * 0.75 * math.sin(rot + 1.35))]
    p.flat(pts, "bark", 1.0)
    inner = [(a + (x - a) * 0.82, b + (y - b) * 0.82) for x, y in pts]
    p.flat(inner, face, 1.0)
    p.ink(pts, width=0.85, closed=True, amp=0.3)
    if r > 3:
        p.ink([(a - r * 0.35, b), (a, b - r * 0.35), (a + r * 0.35, b + r * 0.1), (a, b + r * 0.35)], width=0.45, opacity=0.55, amp=0.2)


def wood_wall(p: Pen, x0: float, x1: float, y0: float, y1: float, r: float = 4.4, ragged: float = 0.0) -> None:
    """En vägg av vedändar som fyller rutan från y0 (golvet) upp till y1. Används i travar och i öppningar."""
    p.flat([(x0, y0), (x1, y0), (x1, y1), (x0, y1)], "morker", 0.95)
    row, b = 0, y0 - r * 0.8
    while b > y1:
        a = x0 + r * (0.9 if row % 2 == 0 else 1.7)
        while a < x1 - r * 0.4:
            if not (ragged and b < y1 + ragged and p.r.random() < 0.45):
                log_end(p, a + p.r.uniform(-0.5, 0.5), b + p.r.uniform(-0.5, 0.5), r * p.r.uniform(0.85, 1.12))
            a += r * 1.86
        b -= r * 1.62
        row += 1


@prop
def woodpile(p: Pen, w=46, h=26, r=4.4, roof=False):
    """Vedstapel: ändarna utåt, störar i kanterna."""
    p.shadow(w * 0.56, 5)
    p.fill([(w / 2, 0), (w / 2 + 6, -7), (w / 2 + 6, -h - 6), (w / 2, -h)], "bark")
    for i in range(1, int(h / 7) + 1):
        p.ink([(w / 2 + 0.5, -i * 7), (w / 2 + 6, -i * 7 - 6)], width=0.7)
    wood_wall(p, -w / 2, w / 2, 0, -h, r, ragged=0 if not p.torpet else r)
    for u in (-w / 2 - 1, w / 2 + 1):
        p.stick((u, 1), (u + p.r.uniform(-2, 2), -h - 7), 3.2)
    if roof:
        p.fill([(-w / 2 - 4, -h), (-w / 2 + 3, -h - 9), (w / 2 + 11, -h - 9), (w / 2 + 5, -h)], "gratt_tra", width=1.1)
        for t in (0.25, 0.5, 0.75):
            p.ink([(-w / 2 - 4 + (w + 9) * t, -h), (-w / 2 + 3 + (w + 8) * t, -h - 9)], width=0.7)


@prop
def split_wood(p: Pen, n=9, spread=20):
    """Kluvna vedträn som ligger slängda på marken."""
    for _ in range(n):
        a, b = p.r.uniform(-spread, spread), p.r.uniform(-spread * 0.28, spread * 0.28)
        t = p.r.uniform(-0.5, 0.5)
        ln = p.r.uniform(6, 9)
        q = rotate([(-ln, -1.6), (ln, -2.2), (ln + 1, 1.5), (-ln, 2.0)], 0, 0, t)
        q = [(a + x, b + y) for x, y in q]
        p.fill(q, p.r.choice(["kluven_ved", "#dcb67a", "bark"]), width=0.9)
        p.ink([(a - ln * 0.6, b), (a + ln * 0.6, b + math.sin(t) * ln * 0.8)], width=0.45, opacity=0.6)


@prop
def chopping_block(p: Pen, axe=True):
    """Huggkubbe med yxa i och spån omkring."""
    p.shadow(15)
    for _ in range(12):
        a, b = p.r.uniform(-21, 21), p.r.uniform(-1, 7)
        p.fill([(a, b), (a + 3.4, b - 1.5), (a + 4.4, b + 0.6), (a + 1, b + 1.5)], "kluven_ved", width=0.45)
    p.fill([(-11, 0), (-10, -8), (-10.5, -16), (10.5, -16), (10, -8), (11.5, 0), (4, 2), (-5, 2)], "bark", width=1.3)
    for u in (-7, -3, 2, 6):
        p.ink([(u, -14), (u + p.r.uniform(-1, 1), 0)], width=0.7, opacity=0.6)
    p.ell(0, -16, 10.6, 4.2, "kluven_ved", width=1.2)
    p.ink(ellipse_points(0, -16, 6, 2.2, n=12), width=0.5, closed=True, opacity=0.6)
    p.ink(ellipse_points(0.6, -16, 2.6, 1, n=8), width=0.45, closed=True, opacity=0.6)
    if axe:
        # En egen del: den sitter där bara när vedhuggaren inte har den i handen
        with p.part("yxa", (2, -16), "ligger", "vila"):
            p.stick((3, -19), (20, -39), 2.8, "#c79a5c", ink=0.9)
            p.fill([(-4, -15.5), (-1, -23), (6.5, -25), (8, -20), (2.5, -16.5)], "#9aa3a3", width=1.1)
            p.ink([(-3.4, -16.2), (1, -17.4)], width=0.9, color="papper")


@prop
def lumber(p: Pen, w=70, n=5, fresh=True):
    """Hög med sågade bräder, ändarna mot betraktaren till höger."""
    p.shadow(w * 0.55, 5)
    for u in (-w * 0.3, w * 0.3):
        p.fill([(u - 3, 1), (u - 3, -3), (u + 5, -3), (u + 5, 1)], "bark", width=0.8)
    cols = ["nytt_tra", "#e8c994", "#d3a968", "#caa068"] if fresh else ["gratt_tra", "#a39c8b", "#7c7567"]
    v = -3.0
    for i in range(n):
        a, b = p.r.uniform(-4, 4), p.r.uniform(-5, 5)
        t = 3.7
        p.fill([(-w / 2 + a, v), (w / 2 + b, v + p.r.uniform(-0.6, 0.6)), (w / 2 + b, v - t), (-w / 2 + a, v - t)], p.r.choice(cols), width=0.9)
        p.ink([(p.r.uniform(-w * 0.4, 0), v - t * 0.5), (p.r.uniform(0, w * 0.4), v - t * 0.5)], width=0.4, opacity=0.45)
        v -= t
    # Översta lagret syns ovanifrån
    for i in range(3):
        a = p.r.uniform(-3, 5)
        p.fill([(-w / 2 + a + i * 2, v - i * 3), (w / 2 + a + i * 2, v - i * 3), (w / 2 + a + i * 2 + 2, v - i * 3 - 3), (-w / 2 + a + i * 2 + 2, v - i * 3 - 3)],
               p.r.choice(cols), width=0.8)


@prop
def leaning_boards(p: Pen, n=5, h=62, lean=14, fresh=True, lager=None):
    """Bräder som står lutade mot en vägg. lager: varje bräda är en vara i det lagret."""
    p.shadow(n * 4, 4, cx=n * 3)
    cols = ["nytt_tra", "#e8c994", "#d3a968", "#caa068"] if fresh else ["gratt_tra", "#a39c8b", "#7c7567"]
    for i in range(n):
        a = i * 6.2 + p.r.uniform(-1.5, 1.5)
        hh = h * p.r.uniform(0.72, 1.08)
        ln = lean * p.r.uniform(0.6, 1.2)
        w = p.r.uniform(5, 7.5)
        with p.c.vara(lager and "brador", lager, i + 1):
            p.fill([(a, p.r.uniform(-1, 2)), (a + w, p.r.uniform(-1, 2)), (a + w + ln, -hh), (a + ln, -hh - p.r.uniform(-1, 2))], p.r.choice(cols), width=1.0)
            for _ in range(2):
                t = p.r.uniform(0.1, 0.6)
                p.ink([(a + w * 0.5 + ln * t, -hh * t), (a + w * 0.5 + ln * (t + 0.25), -hh * (t + 0.25))], width=0.45, opacity=0.5)
            if p.r.random() < 0.6:
                t = p.r.uniform(0.2, 0.8)
                p.dot(a + w * 0.4 + ln * t, -hh * t, 0.9, opacity=0.6)


@prop
def logs(p: Pen, w=64, rows=2, r=6.0, lager=None, antal=5):
    """Timmerhög: hela stockar med barken på. lager: varje stock är en vara i det lagret, underst först, så många som antal."""
    with p.c.vara(lager and "timmer", lager, 1):
        p.shadow(w * 0.55, 6)
    n = 0
    for row in range(rows):
        for i in range(rows - row):
            if lager and n == antal:
                break
            n += 1
            b = -r - row * r * 1.6
            a = i * r * 1.4 + row * r * 0.7
            with p.c.vara(lager and "timmer", lager, n):
                p.fill([(-w / 2 + a, b - r), (w / 2 + a, b - r), (w / 2 + a, b + r), (-w / 2 + a, b + r)], p.r.choice(["bark", "#7d6249", "#80705d"]), width=1.1)
                for _ in range(3):
                    u = p.r.uniform(-w * 0.4, w * 0.25)
                    p.ink([(u + a, b + p.r.uniform(-r, r) * 0.6), (u + a + 12, b + p.r.uniform(-r, r) * 0.6)], width=0.6, opacity=0.6)
                p.ell(-w / 2 + a, b, r * 0.72, r, "kluven_ved", width=1.1)
                p.ink(ellipse_points(-w / 2 + a, b, r * 0.35, r * 0.5, n=9), width=0.5, closed=True, opacity=0.6)


@prop
def shavings(p: Pen, n=22, spread=30):
    """Hyvelspån: ljusa lockar i en hög på marken."""
    p.flat(ellipse_points(0, -1, spread * 0.75, spread * 0.18, n=16), "kluven_ved", 0.55)
    for _ in range(n):
        a, b = p.r.gauss(0, spread * 0.42), p.r.gauss(0, spread * 0.10)
        r = p.r.uniform(2.2, 4.4)
        t0 = p.r.uniform(0, 6)
        curl = [(a + r * (1 - i * 0.075) * math.cos(t0 + i * 0.62), b - r * 0.4 + r * 0.75 * (1 - i * 0.075) * math.sin(t0 + i * 0.62)) for i in range(10)]
        p.ink(curl, width=2.7, color="#f3dcaa", opacity=1, amp=0.1)
        p.ink(curl, width=0.65, color="#7d5c30", amp=0.1, opacity=0.9)


@prop
def sawhorse(p: Pen, w=34, board=True, sagar=False):
    """Sågbock. sagar: fogsvansen är en egen del som går när någon håller i den."""
    p.shadow(w * 0.6, 4)
    for u in (w / 2, -w / 2):
        p.stick((u - 6, 0), (u + 3, -25), 2.8, "#b9935a")
        p.stick((u + 6, 1), (u - 3, -25), 2.8, "#c9a46a")
    p.stick((-w / 2, -12), (w / 2, -12), 2.4, "#b9935a")
    if board:
        p.fill([(-w / 2 - 14, -20), (w / 2 + 16, -21), (w / 2 + 17, -25), (-w / 2 - 13, -24)], "nytt_tra", width=1.0)
        # Sågen sitter kvar
        def sag():
            p.fill([(4, -18), (24, -39), (28, -37), (12, -17)], "#b9c0bf", width=0.9)
            p.fill([(23, -36), (27, -45), (34, -42), (30, -34)], "tegel", width=0.9)
        if sagar:
            with p.part("fogsvans", (28, -39), "skjut", "arbete", dx=-6.5, dy=7, takt=0.8):
                sag()
            p.c.kalla("span", p.m([(9, -18)])[0])
        else:
            sag()


# --- redskap ------------------------------------------------------------------------------


@prop
def ladder(p: Pen, h=70, w=13, lean=12, fresh=False):
    """Stege lutad mot väggen; lean är hur långt toppen ligger åt höger."""
    color = "nytt_tra" if fresh else ("gratt_tra" if p.torpet else "#c9a878")
    p.shadow(w * 0.7, 3)
    n = max(3, int(h / 11))
    for i in range(1, n):
        t = i / n
        d = p.r.uniform(-1.5, 1.5) if p.torpet else 0
        if p.torpet and i == n - 2:
            d += 4                      # en sned pinne
        p.stick((lean * t - 1, -h * t + d), (lean * t + w * (1 - 0.12 * t) + 1, -h * t - d * 0.6), 2.4, color, ink=0.7)
    p.stick((0, 0), (lean, -h), 3.2, color, ink=0.95)
    p.stick((w, 1), (lean + w * 0.88, -h + 1), 3.2, color, ink=0.95)


@prop
def tool(p: Pen, kind="rafsa", h=52, lean=9):
    """Redskap lutat mot väggen: rafsa, hogaffel, spade, kvast, lie, slaga (för tröskning). spade_ner står i jorden."""
    p.shadow(4, 1.6)
    if kind == "spade_ner":
        p.stick((lean * 0.2, -h * 0.2), (lean, -h), 2.5, "#c79a5c", ink=0.85)
        p.stick((lean - 5, -h - 0.5), (lean + 5, -h + 0.5), 2.6, "#c79a5c", ink=0.8)
        p.fill([(-5, 0), (lean * 0.2 - 5.5, -h * 0.27), (lean * 0.2 + 5.5, -h * 0.27), (5, 0)], "#8e9796", width=1.0)
        p.flat(ellipse_points(0, 1, 9, 3, n=10), "jord_mork", 0.95)
        return
    if kind == "kvast":
        p.stick((lean * 0.25, -h * 0.25), (lean, -h), 2.4, "#c79a5c", ink=0.8)
        p.fill([(-4, 0), (lean * 0.25 - 2, -h * 0.28), (lean * 0.25 + 2.5, -h * 0.28), (6, 0)], "#a87d45", width=0.9)
        for u in (-2, 0.5, 3):
            p.ink([(u, 0), (lean * 0.25 + u * 0.3, -h * 0.25)], width=0.6)
        return
    p.stick((0, 0), (lean, -h), 2.5, "#c79a5c", ink=0.85)
    x, y = lean, -h
    if kind == "rafsa":
        p.stick((x - 11, y + 1), (x + 11, y - 3), 3.0, "#b9935a", ink=0.85)
        for i in range(7):
            u = x - 10 + i * 3.3
            p.ink([(u, y + 1 - i * 0.6), (u + 0.6, y - 5.5 - i * 0.6)], width=1.2)
    elif kind == "hogaffel":
        for k in (-5, 0, 5):
            p.ink([(x, y + 2), (x + k, y - 4), (x + k * 1.05 + 1, y - 17)], width=1.8, color="#4a5154", opacity=1)
    elif kind == "spade":
        p.fill([(x - 5, y + 1), (x - 5.5, y - 9), (x, y - 15), (x + 5.5, y - 9), (x + 5, y + 1)], "#8e9796", width=1.0)
    elif kind == "lie":
        p.fill([(x - 1, y + 2), (x - 14, y - 4), (x - 30, y + 6), (x - 15, y - 1), (x + 1, y + 6)], "#a9b2b1", width=1.0)
        p.stick((lean * 0.55, -h * 0.55), (lean * 0.55 - 7, -h * 0.55 + 2), 2.0, "#c79a5c", ink=0.7)
    elif kind == "slaga":
        p.stick((x, y), (x - 9, y + 21), 3.6, "#a87d45", ink=0.9)
        p.ink([(x - 1.5, y - 1), (x + 1.5, y + 2)], width=1.8, color="#5e3d22")


@prop
def wheelbarrow(p: Pen, load=None):
    """Skottkärra. load: färg på lasset."""
    wood = "#b08a5a" if not p.torpet else "#9c8a6c"
    p.shadow(24, 4)
    p.stick((18, 0), (12, -9), 2.6, wood)
    if load:
        p.fill([(-14, -18), (-8, -26), (2, -29), (12, -25), (17, -18)], load, width=1.1)
    p.fill([(-17, -19), (19, -19), (13, -7), (-10, -7)], "rost" if p.torpet else "#8fa39a", width=1.2)
    p.stick((-20, -7), (34, -17), 2.8, wood)
    p.ell(-21, -7, 7.4, 7.4, "#7b6146", width=1.4)
    p.ell(-21, -7, 2.0, 2.0, "#4a5154", width=0.8, n=8)
    for t in (0.3, 1.35, 2.4):
        p.ink([(-21 + 6 * math.cos(t), -7 + 6 * math.sin(t)), (-21 - 6 * math.cos(t), -7 - 6 * math.sin(t))], width=0.9)


@prop
def grindstone(p: Pen):
    """Slipsten på ställning med vev. Axeln sitter i midjehöjd, och veven är kort: den som vevar ska nå runt hela varvet."""
    y = -26
    p.shadow(15)
    p.stick((-13, 0), (-5, y + 1), 3, "#9c8a6c")
    p.stick((13, 0), (5, y + 1), 3, "#9c8a6c")
    p.stick((-9.6, -8), (9.6, -8), 2.2, "#9c8a6c")
    with p.part("slipsten", (0, y), "snurr", "arbete", varv=1.6):
        p.ell(0, y, 10.5, 10.5, "#a9a49b", width=1.3)
        p.ink(ellipse_points(0, y, 7.6, 7.6, n=14), width=0.5, closed=True, opacity=0.5)
        p.ink([(-6, y - 3), (-2, y - 7)], width=1.2, color="#d8d4ca", opacity=0.9)
        p.ell(0, y, 2, 2, "#4a5154", width=0.8, n=8)
        # Handtaget pekar mot oss: en knopp i änden på armen, som på rosten
        p.ink([(0, y), (0, y + 5.4)], width=2.4, opacity=1, amp=0.1)
        p.ell(0, y + 5.8, 2.6, 2.6, "#c79a5c", width=0.9, n=12)
    p.stick((-15, y + 6), (-8, y + 6), 2.8, "#b9935a")


@prop
def wheel(p: Pen, r=13, color="#a4855a"):
    """Kärrhjul lutat mot väggen."""
    p.shadow(r * 0.8, 3)
    p.ink(ellipse_points(0, -r, r - 1.4, r - 1.4, n=22), width=4.2, closed=True, color=color, opacity=1)
    p.ink(ellipse_points(0, -r, r, r, n=22), width=1.2, closed=True)
    p.ink(ellipse_points(0, -r, r - 3.2, r - 3.2, n=22), width=0.8, closed=True)
    for i in range(8):
        t = i * math.pi / 4 + 0.2
        if p.torpet and i == 5:
            continue                    # en eker saknas
        p.stick((2.4 * math.cos(t), -r + 2.4 * math.sin(t)), ((r - 3) * math.cos(t), -r + (r - 3) * math.sin(t)), 1.7, color, ink=0.55)
    p.ell(0, -r, 2.9, 2.9, "#7b6146", width=0.9, n=9)


@prop
def bench(p: Pen, w=36, color=None):
    p.shadow(w * 0.55, 3.5)
    col_ = color or ("gratt_tra" if p.torpet else "#e6e2d6")
    for u in (-w / 2 + 4, w / 2 - 5):
        p.stick((u, 0), (u, -11), 3, col_)
    p.fill([(-w / 2, -11), (-w / 2 + 5, -16), (w / 2 + 4, -16), (w / 2, -11)], col_, width=1.1)
    p.fill([(-w / 2, -11), (w / 2, -11), (w / 2, -8.5), (-w / 2, -8.5)], col_, width=0.8)


@prop
def workbench(p: Pen, w=52, h=22):
    """Hyvelbänk med skruvstäd och en bräda som hyvlas."""
    p.shadow(w * 0.55, 4)
    for u in (-w / 2 + 5, w / 2 - 6):
        p.stick((u, 0), (u, -h), 4, "#a57c48")
    p.stick((-w / 2 + 5, -7), (w / 2 - 6, -7), 3, "#a57c48")
    p.fill([(-w / 2, -h), (-w / 2 + 7, -h - 7), (w / 2 + 6, -h - 7), (w / 2, -h)], "#dcb67a", width=1.2)
    p.fill([(-w / 2, -h), (w / 2, -h), (w / 2, -h + 5), (-w / 2, -h + 5)], "#b98d55", width=1.1)
    p.fill([(w / 2 - 8, -h + 8), (w / 2 - 8, -h - 3), (w / 2 + 1, -h - 3), (w / 2 + 1, -h + 8)], "#8d6f49", width=0.9)
    p.stick((w / 2 - 9, -h + 4), (w / 2 + 6, -h + 2), 1.6, "#5a5f5f", ink=0.6)
    # Brädan ligger still på bänken. Här låg en hyvel till, och den som arbetade drog sin genom den.
    p.fill([(-w / 2 + 5, -h - 3), (w / 2 + 1, -h - 3), (w / 2 + 1, -h - 6), (-w / 2 + 5, -h - 6)], "#f0dcb0", width=0.9)


# --- på väggen och runt huset ----------------------------------------------------------------


@prop
def birdhouse(p: Pen, pole=0, color=None):
    """Fågelholk. pole > 0 sätter den på en stång med den höjden."""
    if pole:
        p.shadow(4, 1.5)
        p.stick((0, 0), (p.r.uniform(-2, 2) if p.torpet else 0, -pole), 3.2)
    b = -pole
    p.fill([(-6, b), (-6, b - 14), (6, b - 14), (6, b)], color or ("#c9b28a" if p.torpet else "vitt_tra"), width=1.1)
    p.fill([(-9, b - 12.5), (0, b - 21), (9, b - 12.5), (6, b - 12), (0, b - 17.5), (-6, b - 12)], "falurott" if p.torpet else "skiffer", width=1.0)
    p.ell(0, b - 8.5, 2.3, 2.3, "morker", width=0.8, n=9)
    p.ink([(0, b - 4), (0.4, b - 1.5)], width=1.4)


@prop
def clothesline(p: Pen, w=80, h=40, items=("skjorta", "strumpa", "strumpa", "handduk")):
    """Tvättlina mellan två stolpar. (x, y) är vänstra stolpens fot."""
    colors = ["#e9e2d0", "bla_farg", "mossa_rod", "halmgult_ljus", "#c7cfb0", "#d9a08c"]
    for u in (0, w):
        p.shadow(4, 1.5, cx=u)
        p.stick((u, 0), (u + p.r.uniform(-2, 2), -h), 3.0)
        p.stick((u - 6, -h + 2), (u + 6, -h + 1), 2.2)
    sag = 7
    line = [(w * t, -h + 1 + sag * 4 * t * (1 - t)) for t in [i / 12 for i in range(13)]]
    p.ink(line, width=0.8, amp=0.1)
    n = len(items)
    # Tvätten hänger i linan och fladdrar
    with p.part("tvatt", (w / 2, -h + sag), "hang"):
        for i, it in enumerate(items):
            t = (i + 0.7) / (n + 0.4)
            a, b = w * t, -h + 1 + sag * 4 * t * (1 - t)
            cc = colors[p.r.randrange(len(colors))]
            k = p.r.uniform(-2, 2)
            if it == "skjorta":
                p.fill([(a - 6, b), (a + 6, b), (a + 13, b + 7), (a + 10, b + 10), (a + 6, b + 6), (a + 6 + k, b + 20), (a - 6 + k, b + 20), (a - 6, b + 6), (a - 10, b + 10), (a - 13, b + 7)], cc)
                for v in (6, 11, 16):
                    p.dot(a + k * v / 20, b + v, 0.7)
            elif it == "strumpa":
                p.fill([(a - 3, b), (a + 3, b), (a + 3 + k * 0.4, b + 10), (a + 8 + k * 0.4, b + 13), (a + 6, b + 16), (a - 2, b + 15), (a - 3, b + 9)], cc, width=0.9)
                p.ink([(a - 3, b + 3), (a + 3, b + 3)], width=0.9)
            elif it == "byxor":
                p.fill([(a - 7, b), (a + 7, b), (a + 8 + k, b + 22), (a + 2 + k, b + 22), (a, b + 9), (a - 2 + k, b + 22), (a - 8 + k, b + 22)], cc)
            else:
                p.fill([(a - 8, b), (a + 8, b), (a + 8 + k, b + 17), (a - 8 + k, b + 18)], cc)
                for v in (4, 13):
                    p.ink([(a - 8 + k * v / 18, b + v), (a + 8 + k * v / 18, b + v)], width=0.9, color="mossa_rod")
            p.ink([(a - 4, b - 2.5), (a - 4, b + 2)], width=1.2)
            p.ink([(a + 4, b - 2.5), (a + 4, b + 2)], width=1.2)


@prop
def stone(p: Pen, r=7, color=None):
    p.shadow(r * 1.1, r * 0.35)
    q = p.r
    pts = [(math.cos(t) * r * q.uniform(0.88, 1.12), -r * 0.34 + math.sin(t) * r * 0.62 * q.uniform(0.88, 1.12)) for t in [i * math.tau / 9 for i in range(9)]]
    p.fill(pts, color or q.choice(["granit", "granit_mork", "#b5aca0"]), width=1.0)
    p.ink([(-r * 0.4, -r * 0.6), (0, -r * 0.7), (r * 0.3, -r * 0.45)], width=0.5, opacity=0.5)


@prop
def weeds(p: Pen, n=7, h=11, flowers=True):
    """Ogräs och gräs som får stå kvar intill väggen."""
    q = p.r
    for _ in range(n):
        a = q.uniform(-n * 1.1, n * 1.1)
        k = q.uniform(-4, 4)
        hh = h * q.uniform(0.6, 1.3)
        p.ink([(a, 0), (a + k * 0.3, -hh * 0.6), (a + k, -hh)], width=1.5, color=q.choice(["mossgront", "mossgront_mork", "ang_mork"]), opacity=0.95, amp=0.2)
        if q.random() < 0.5:
            p.flat(ellipse_points(a + k * 0.4 + 1.6, -hh * 0.55, 2.6, 1.2, n=7, rot=-0.6), "ang_mork", 0.95)
    if flowers:
        for _ in range(max(1, n // 3)):
            a, b = q.uniform(-n, n), -h * q.uniform(0.9, 1.4)
            p.ink([(a, 0), (a, b)], width=0.8, color="mossgront_mork", amp=0.2)
            p.dot(a, b, 1.9, color=q.choice(["prastkrage", "smorblomma", "blaklocka", "klover"]), opacity=1)


@prop
def bush(p: Pen, r=14, color="gron_farg", berries=None):
    """Buske. berries: färg på bär eller blommor."""
    p.shadow(r * 1.1)
    q = p.r
    with p.part("buske", (0, 0), "topp"):
        lumps = [(q.uniform(-r * 0.72, r * 0.72), -r * q.uniform(0.35, 1.2), r * q.uniform(0.38, 0.52)) for _ in range(9)]
        lumps.sort(key=lambda t: t[1])
        shades = [color, "mossgront", "#7f9a55", "mossgront_mork"]
        for i, (a, b, rr) in enumerate(lumps):
            pts = [(a + rr * math.cos(t) * q.uniform(0.85, 1.12), b + rr * 0.9 * math.sin(t) * q.uniform(0.85, 1.12)) for t in [k * math.tau / 11 for k in range(11)]]
            p.flat(pts, "papper", 1.0)
            p.flat(pts, shades[i % 4], 0.88)
            p.flat([(a + (x - a) * 0.55 - rr * 0.2, b + (y - b) * 0.5 - rr * 0.28) for x, y in pts], "ang_ljus", 0.35)
            p.ink(pts, width=0.9, closed=True, amp=0.8, opacity=0.7)
        for _ in range(int(r * 1.6)):
            a, b = q.uniform(-r * 0.85, r * 0.85), -r * q.uniform(0.15, 1.3)
            p.ink([(a, b), (a + 1.6, b - 2), (a + 3, b)], width=0.6, amp=0.1, opacity=0.6)
            if berries and q.random() < 0.6:
                p.dot(a, b, 1.7, color=berries, opacity=1)


@prop
def grass_edge(p: Pen, w=60, n=None):
    """Grässtrån längs en väggfot. (x, y) är vänstra änden."""
    q = p.r
    for _ in range(n or int(w / 3.2)):
        a = q.uniform(0, w)
        k = q.uniform(-2.5, 2.5)
        p.ink([(a, 1), (a + k, -q.uniform(4, 9))], width=1.1, color=q.choice(["mossgront", "mossgront_mork", "ang_mork"]), amp=0.1, opacity=0.9)


@prop
def horseshoe(p: Pen):
    p.ink([(-3.5, 0), (-5, -5), (-3, -9.5), (0, -10.5), (3, -9.5), (5, -5), (3.5, 0)], width=2.3, color="#5a5f5f", opacity=1)


@prop
def pot_lid(p: Pen, r=9):
    """Kastrullock på en spik: soldaternas sköld."""
    p.ell(0, 0, r, r, "#b7bfbd", width=1.2)
    p.ink(ellipse_points(0, 0, r * 0.72, r * 0.72, n=14), width=0.5, closed=True, opacity=0.6)
    p.ell(0, 0, r * 0.22, r * 0.22, "#4a5154", width=0.7, n=8)
    p.flat(ellipse_points(-r * 0.35, -r * 0.4, r * 0.25, r * 0.14, n=8, rot=-0.7), "#f4f6f4", 0.8)


@prop
def straw_dummy(p: Pen):
    """Halmdocka på påle med kastrull på huvudet, att öva på."""
    p.shadow(9)
    with p.part("halmdocka", (0, 0), "pendel", grader=2.5):
        p.stick((0, 0), (1, -30), 3.4)
        p.stick((-17, -30), (18, -33), 2.8)
        p.fill([(-8, -12), (-9.5, -31), (-3, -36), (5, -36), (10, -31), (8, -12), (3, -8), (-4, -9)], "halmgult", width=1.2)
        for _ in range(14):
            a, b = p.r.uniform(-7, 7), p.r.uniform(-32, -10)
            p.ink([(a, b), (a + p.r.uniform(-3, 3), b + 6)], width=0.6, opacity=0.6)
        p.ink([(-9, -21), (0, -19), (9, -22)], width=2.0, color="#7d5c30")
        for sgn in (-1, 1):
            for k in (-3, 0, 3):
                p.ink([(16.5 * sgn, -31.5), (22 * sgn, -31 + k)], width=0.9, color="#a8803c")
        p.ell(0.5, -42, 6.5, 6.8, "#dcc69a", width=1.1)
        p.ink([(-2.6, -43), (-1, -41.4)], width=0.8)
        p.ink([(-1, -43), (-2.6, -41.4)], width=0.8)
        p.ink([(2.4, -43), (4, -41.4)], width=0.8)
        p.ink([(4, -43), (2.4, -41.4)], width=0.8)
        p.ink([(-2.5, -38.6), (0.5, -38), (3.6, -39)], width=0.7)
        p.fill([(-7.4, -45), (-6.6, -53), (7.4, -54), (8.2, -45.6)], "#8e9796", width=1.1)
        p.stick((8, -50), (17, -52), 2.0, "#5a5f5f", ink=0.6)


@prop
def hay_heap(p: Pen, r=16):
    p.shadow(r * 1.1, 4)
    pts = [(-r, 1), (-r * 0.8, -r * 0.45), (-r * 0.3, -r * 0.85), (r * 0.2, -r * 0.8), (r * 0.75, -r * 0.4), (r, 1), (r * 0.3, 3), (-r * 0.4, 3)]
    p.flat(pts, "halmgult", 1.0)
    p.c.wash(p.m(pts), "halmgult", wet=0.8, solid=False)
    p.ink([pts[0], pts[1], pts[2], pts[3], pts[4], pts[5]], width=1.1, amp=1.6, opacity=0.8)
    for _ in range(int(r * 2.2)):
        a = p.r.uniform(-r * 1.05, r * 1.05)
        b = -p.r.uniform(-0.1, 0.8) * r * max(0.1, 1 - abs(a) / r)
        p.ink([(a, b), (a + p.r.uniform(-6, 6), b + p.r.uniform(-3, 4))], width=0.75, amp=0.3,
              color=p.r.choice(["#8a6d38", "blck_ljus", "halmgult_ljus"]), opacity=0.8)


@prop
def boots(p: Pen, color="#5a4a3b"):
    p.shadow(7, 2)
    for u in (-4.5, 3):
        p.fill([(u - 2.6, 0), (u - 2.6, -11), (u + 2.6, -11), (u + 2.6, -4), (u + 6, -2.5), (u + 6, 0)], color, width=1.0)


@prop
def fence(p: Pen, w=50, h=17, kind=None):
    """En bit staket: gärdsgårdsslanor på Torpet, vitt spjälstaket på Storgården. (x, y) är vänstra änden."""
    if kind == "slanor" or (kind is None and p.torpet):
        n = max(2, int(w / 17))
        for i in range(n + 1):
            u = w * i / n
            p.stick((u, 2), (u + p.r.uniform(-3, 3), -h - 4), 2.4)
        for v in (0.25, 0.55, 0.85):
            p.stick((-3, -h * v + p.r.uniform(-1, 2)), (w + 3, -h * v - p.r.uniform(0, 4)), 2.4, p.r.choice(["gratt_tra", "#a39c8b"]))
    else:
        for v in (0.3, 0.75):
            p.stick((0, -h * v), (w, -h * v), 2.2, "vitt_tra")
        n = int(w / 6)
        for i in range(n + 1):
            u = w * i / n
            p.fill([(u - 1.9, 1), (u - 1.9, -h), (u, -h - 3), (u + 1.9, -h), (u + 1.9, 1)], "vitt_tra", width=0.75)


def fence_line(c: Sheet, a: Point, b: Point, h: float = 17, kind: str | None = None, step: float = 17) -> None:
    """
    Staket från punkt a till punkt b på marken, åt vilket håll som helst: för hagar. Rita de bakre
    sidorna före det som står i hagen och de främre efter. kind som i fence.
    """
    slats = kind == "spjalor" or (kind is None and not c.torpet)
    with c.bit("sak", a, b), c.own_rng("staket", *a, *b):
        r = c.rng
        ln = math.dist(a, b)
        n = max(1, round(ln / (step if not slats else 6.5)))
        at = lambda t, v: (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t - v)  # noqa: E731
        c.glaze([at(0, 0), at(1, 0), (b[0] + 6, b[1] + 3), (a[0] + 6, a[1] + 3)], "skugga", opacity=0.3, blur=1.6)
        if slats:
            for v in (0.3, 0.75):
                ribbon(c, [at(0, h * v), at(1, h * v)], 2.2, "vitt_tra", ink=0.7)
            for i in range(n + 1):
                x, y = at(i / n, 0)
                w = 1.9 if abs(b[0] - a[0]) > abs(b[1] - a[1]) else 1.3
                c.fill([(x - w, y + 1), (x - w, y - h), (x, y - h - 3), (x + w, y - h), (x + w, y + 1)], "vitt_tra", width=0.75)
            return
        for i in range(n + 1):
            x, y = at(i / n, 0)
            ribbon(c, [(x, y + 2), (x + r.uniform(-3, 3), y - h - r.uniform(2, 6))], 2.6, c.f.raw, ink=0.85)
        for v in (0.25, 0.55, 0.85):
            t = 0.0
            while t < 1:
                u = min(1.0, t + r.uniform(55, 80) / ln)
                ribbon(c, [at(t, h * v + r.uniform(-2, 1)), at(u, h * v + r.uniform(0, 4))], 2.4, r.choice(["gratt_tra", "#a39c8b", "#9a8a6c"]), ink=0.8)
                t = u


# --- på ytor: lappar och växter -------------------------------------------------------------------


def patch(c: Sheet, s: Surface, u: float, v: float, w: float = 22, h: float = 16, color: str = "takpapp", rot: float = 0.1) -> None:
    """En lapp av papp, plåt eller bräda, spikad på en vägg eller ett takfall. (u, v) är mitten. I en variant sitter den någon annanstans."""
    if annan := c.annan("lapp", round(u), round(v)):
        if annan.random() < 0.2:
            return
        u = min(s.w - w * 0.7, max(w * 0.7, u + annan.choice((-1, 1)) * s.w * annan.uniform(0.18, 0.42)))
        v = min(s.h - h * 0.8, max(h * 0.8, v + s.h * annan.uniform(-0.25, 0.25)))
        color, rot = annan.choice(("rost", "takpapp", "gratt_tra", color)), -rot * annan.uniform(0.6, 1.5)
    with c.pa(s), c.own_rng("patch", u, v):
        r = c.rng
        q = rotate([(-w / 2, -h / 2), (w / 2, -h / 2 + r.uniform(-1.5, 1.5)), (w / 2 + r.uniform(-1.5, 1.5), h / 2), (-w / 2, h / 2)], 0, 0, rot)
        pts = s.path([(u + a, v + b) for a, b in q], step=6)
        c.shade([(x + 1.5, y + 2) for x, y in pts], opacity=0.45, blur=1.2)
        c.fill(pts, color, width=1.1)
        for a, b in q:
            for t in (0.82, 0.45):
                x, y = s.at(u + a * 0.82, v + b * t)
                c.dot(x, y, 0.75)


def boards_nailed(c: Sheet, s: Surface, u: float, v: float, w: float = 26, n: int = 2, rot: float = 0.12) -> None:
    """Ett par bräder spikade över ett hål i väggen."""
    with c.own_rng("boards", u, v):
        for i in range(n):
            patch(c, s, u + c.rng.uniform(-2, 2), v + i * 7.5, w * c.rng.uniform(0.85, 1.1), 5.4,
                  c.rng.choice(["gratt_tra", "#a39c8b", "nytt_tra_mork"]), rot * c.rng.choice([-1, 1, 0.5]))


def roof_ladder(c: Sheet, s: Surface, u: float, v0: float = 0, v1: float | None = None, w: float = 13) -> None:
    """Takstege för sotaren, från takfoten (v0) upp till v1 vid skorstenen."""
    v1 = s.h * 0.94 if v1 is None else v1
    color = "gratt_tra" if c.torpet else "#c9a878"
    with c.pa(s), c.own_rng("takstege", u):
        c.shade([s.at(u + 3, v0), s.at(u + w + 5, v0), s.at(u + w + 5, v1), s.at(u + 3, v1)], opacity=0.28, blur=1.5)
        v = v0 + 5
        while v < v1 - 3:
            d = c.rng.uniform(-1.4, 1.4) * c.f.wear
            ribbon(c, [s.at(u - 1, v + d), s.at(u + w + 1, v - d)], 2.2, color, ink=0.65)
            v += 9.5
        for a in (u, u + w):
            ribbon(c, s.line((a, v0 - 4), (a, v1)), 2.8, color, ink=0.85)


def climber(c: Sheet, s: Surface, u: float, h: float, w: float = 24, color: str = "mossgront", bloom: str | None = None) -> None:
    """Humle, kaprifol eller vinbär som klättrar på väggen från (u, 0) upp till höjden h."""
    with c.pa(s), c.own_rng("climber", u, h), c.part("klattervaxt", s.at(u, 0), "topp", styrka=0.35):
        r = c.rng
        for k in range(3):
            pts, a = [], u + r.uniform(-3, 3)
            for i in range(7):
                pts.append((a, h * i / 6 * r.uniform(0.85, 1.0)))
                a += r.uniform(-w * 0.22, w * 0.22)
            c.ink([s.at(*q) for q in pts], width=1.3, color="#5e4a34", amp=0.8)
        for _ in range(int(h * w / 15)):
            v = h * r.random() ** 0.8
            a = u + r.gauss(0, w * 0.3) * (0.55 + 0.5 * v / h)
            x, y = s.at(a, v)
            rr = r.uniform(2.4, 4.2)
            leaf = ellipse_points(x, y, rr, rr * 0.7, n=7, rot=r.uniform(0, 3))
            c.path(leaf, r.choice([color, "mossgront_mork", "#86984a", "gron_farg", color]), 0.95)
            if r.random() < 0.6:
                c.ink(leaf, width=0.5, closed=True, amp=0.2, opacity=0.6)
            if bloom and r.random() < 0.16:
                c.dot(x + 1, y - 1, 1.8, color=bloom, opacity=1)
