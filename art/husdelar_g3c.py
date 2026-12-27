"""
Saker och husdelar som bara husen i gruppen mat, hantverk och lägrens egna hus använder (G3c):
köket, slakteriet, skrotboden, smedjan, stickstugan, garveriet, uppfinnarverkstan, rosteriet,
maskinhallen och mjölkpallen. Samma sätt att rita som i kit/props.py: (x, y) är foten, s storleken.
"""
from __future__ import annotations

import math
from contextlib import nullcontext

from svglib import Point, ellipse_points

from kit import props
from kit.house import House, _beam, ribbon
from kit.props import Pen, prop
from kit.sheet import Sheet, Surface
from kit.walls import WALLS, stones

JARN = "#6a7173"
JARN_MORK = "#4a5154"
KOPPAR = "#c0713f"
KOPPAR_LJUS = "#dc9a68"
LADER = ("#c98f62", "#b97c50", "#d8a67c")
KORV = ("#a94f38", "#b85c41", "#97432f")


def arc(cx: float, cy: float, rx: float, ry: float, a0: float, a1: float, n: int = 12) -> list[Point]:
    """En båge i grader, 0 åt höger och 90 uppåt."""
    return [(cx + rx * math.cos(math.radians(a0 + (a1 - a0) * i / n)), cy - ry * math.sin(math.radians(a0 + (a1 - a0) * i / n)))
            for i in range(n + 1)]


def tube(p: Pen, pts: list[Point], w: float, color: str, ink: float = 1.0) -> None:
    """Rör, slang eller korvskinn: ett tjockt streck med kontur."""
    k = p.s
    p.ink(pts, width=(w + 2 * ink) * k, amp=0.2, opacity=1)
    p.ink(pts, width=w * k, color=color, amp=0.2, opacity=1)


# --- mat ---------------------------------------------------------------------------------


@prop
def pancakes(p: Pen, n=5, r=15, h=4.0):
    """Pannkakor i en hög på ett fat, med en klick sylt på den översta. Var och en är en vara i utlagret, och fatet står kvar tomt."""
    p.shadow(r * 1.1, 3)
    p.ell(0, -1.5, r * 1.25, r * 0.34, "#e6ecec", width=1.1)
    b = -3.0
    for i in range(n):
        a = p.r.uniform(-1.8, 1.8)
        rr = r * p.r.uniform(0.9, 1.04)
        with p.c.vara("pannkakor", "ut", i + 1):
            p.fill([(a - rr, b - h + 2), (a - rr * 0.94, b), (a - rr * 0.5, b + r * 0.2), (a, b + r * 0.26), (a + rr * 0.5, b + r * 0.2), (a + rr * 0.94, b), (a + rr, b - h + 2)], "#a8692f", width=1.0)
            p.ell(a, b - h + 1.4, rr, r * 0.28, p.r.choice(["#e0ac55", "#dba04a", "#e8bb68"]), width=0.9)
            p.flat(ellipse_points(a - 3, b - h + 1.4, rr * 0.5, r * 0.13, n=10), "#c98a3a", 0.7)
            p.ell(a + 1, b - h + 0.8, r * 0.42, r * 0.17, "hallon", width=0.8)
        b -= h


@prop
def jam_jar(p: Pen, color="hallon", cloth="mossa_rod"):
    p.shadow(5, 1.6)
    p.fill([(-5, 0), (-5.6, -9), (-4, -11.5), (4, -11.5), (5.6, -9), (5, 0)], color, width=0.9)
    p.flat([(-3.8, -2), (-4.2, -8.5), (-2.4, -8.5), (-2.4, -2)], "#e79aa6", 0.75)
    p.fill([(-6, -10), (-4.6, -14.4), (4.6, -14.4), (6, -10), (3, -11), (0, -10), (-3, -11)], cloth, width=0.8)


@prop
def jam_pot(p: Pen, r=17):
    """Syltkoket: kopparkitteln på trefot, slev i, och glöd och kol under."""
    p.shadow(r * 1.25, 5)
    for a in (-r * 0.8, -r * 0.1, r * 0.75):
        p.stick((a - 5, 0), (a + 5, -4.5), 4.0, "#4d3f36")
    with p.part("kol", (0, 0), "glod", "eld"):
        for _ in range(7):
            p.dot(p.r.uniform(-r * 0.6, r * 0.6), p.r.uniform(-3.5, 0), 1.5, color=p.r.choice(["#e0803a", "#d9572f", "#f0b04a"]), opacity=1)
    p.c.kalla("anga", p.m([(0, -r * 1.6)])[0])
    for a, k in ((-r * 0.72, -4), (r * 0.72, 4), (0, 0)):
        p.stick((a + k, 0), (a, -r * 0.62), 2.2, JARN_MORK)
    b = -r * 0.55
    p.fill([(-r * 0.72, b), (-r, b - r * 0.42), (-r * 1.04, b - r * 0.92), (r * 1.04, b - r * 0.92), (r, b - r * 0.42), (r * 0.72, b)], KOPPAR, width=1.3)
    p.flat([(-r * 0.80, b - r * 0.3), (-r * 0.86, b - r * 0.78), (-r * 0.55, b - r * 0.78), (-r * 0.52, b - r * 0.2)], KOPPAR_LJUS, 0.9)
    t = b - r * 0.92
    p.ell(0, t, r * 1.12, r * 0.30, KOPPAR_LJUS, width=1.2)
    p.ell(0, t + 0.4, r * 0.95, r * 0.22, "#a52a40", width=0.8)
    p.flat(ellipse_points(-r * 0.3, t, r * 0.32, r * 0.08, n=10), "#dc8494", 0.9)
    with p.part("slev", (r * 0.1, t), "pendel", "arbete", grader=16, takt=1.3):
        # Skaftet tar slut strax ovanför handen: ett längre gick över ansiktet i varje varv
        p.stick((r * 0.1, t), (r * 0.66, t - r * 0.76), 2.6, "#c79a5c")
    p.ink(arc(-r * 1.1, t + 4, 3.2, 3.6, 60, 300, 8), width=1.5)
    p.ink(arc(r * 1.1, t + 4, 3.2, 3.6, 120, -120, 8), width=1.5)


@prop
def cooker(p: Pen, w=58, h=24):
    """Järnspisen: luckor med mässingsknoppar, kokplattor, stekpanna och kaffepanna."""
    p.fill([(-w / 2, -h), (-w / 2 + 5, -h - 8), (w / 2 + 5, -h - 8), (w / 2, -h)], "#565d5f", width=1.1)
    p.fill([(-w / 2, 0), (-w / 2, -h), (w / 2, -h), (w / 2, 0)], "#6c7476", width=1.2)
    for a, ww in ((-w * 0.30, w * 0.28), (w * 0.05, w * 0.30), (w * 0.35, w * 0.2)):
        p.fill([(a - ww / 2, -4), (a - ww / 2, -h + 5), (a + ww / 2, -h + 5), (a + ww / 2, -4)], "#838c8d", width=0.8)
        p.dot(a + ww * 0.3, -h * 0.5, 1.4, color="halmgult", opacity=1)
    # Stekpannan med en pannkaka i
    a, b = -w * 0.20, -h - 5
    p.stick((a + 8, b), (a + 23, b - 5), 2.2, JARN_MORK)
    p.ell(a, b, 12.5, 4.4, "#3f4547", width=1.1)
    p.ell(a, b - 0.7, 9.8, 3.1, "#e8bb68", width=0.7)


# --- slakteriet ----------------------------------------------------------------------------


def sausage(p: Pen, a: float, b: float, ln: float, rot: float, r: float = 3.4) -> None:
    """En korv med mitten i (a, b), lite krökt, med knutar i ändarna."""
    c_, s_ = math.cos(rot), math.sin(rot)
    at = lambda x, y: (a + x * c_ - (y + 1.6 * (1 - (2 * x / ln) ** 2)) * s_, b + x * s_ + (y + 1.6 * (1 - (2 * x / ln) ** 2)) * c_)  # noqa: E731
    k = ln / 2
    row = [(-k, 0), (-k * 0.92, r * 0.7), (-k * 0.6, r), (0, r), (k * 0.6, r), (k * 0.92, r * 0.7), (k, 0)]
    p.fill([at(*q) for q in row] + [at(x, -y) for x, y in row[-2:0:-1]], p.r.choice(KORV), width=0.95)
    p.ink([at(-k * 0.6, r * 0.4), at(0, r * 0.45), at(k * 0.55, r * 0.4)], width=r * 0.5 * p.s, color="#dd9478", amp=0.1, opacity=0.85)
    for e in (-1, 1):
        p.ink([at(e * k, 0), at(e * (k + 2.4), 0)], width=1.3, opacity=1)


def garland(p: Pen, a: Point, b: Point, sag: float, ln: float = 15, r: float = 3.4) -> None:
    """Korvar i en lång rad som hänger mellan två punkter."""
    L = math.dist(a, b) + sag * 0.8
    n = max(2, round(L / (ln + 2)))
    at = lambda t: (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t + sag * 4 * t * (1 - t))  # noqa: E731
    p.ink([at(i / 14) for i in range(15)], width=0.9)
    for i in range(n):
        q0, q1 = at(i / n), at((i + 1) / n)
        sausage(p, (q0[0] + q1[0]) / 2, (q0[1] + q1[1]) / 2, math.dist(q0, q1) * 0.84, math.atan2(q1[1] - q0[1], q1[0] - q0[0]), r)


def ring_sausage(p: Pen, a: float, b: float, r: float = 7, t: float = 4.6) -> None:
    """Ringkorv på en krok: (a, b) är kroken."""
    pts = [(a + r * math.sin(q) * 0.82, b + r - r * math.cos(q)) for q in [0.35 + (math.tau - 0.7) * i / 14 for i in range(15)]]
    tube(p, pts, t, p.r.choice(KORV), ink=0.8)
    p.ink(pts[8:13], width=1.0 * p.s, color="#dd9478", opacity=0.9, amp=0.1)
    p.ink([(a, b - 2), (a - 1.8, b + 1.2)], width=0.9)
    p.ink([(a, b - 2), (a + 1.8, b + 1.2)], width=0.9)


@prop
def sausage_rack(p: Pen, w=74, h=58):
    """Ställningen där korven hänger på tork: två bockar och en slana. Varje krok är en vara i utlagret."""
    for u in (-w / 2, w / 2):
        p.shadow(8, 2.5, cx=u)
        p.stick((u - 6, 0), (u + 1.5, -h - 5), 3.4)
        p.stick((u + 7, -1), (u - 1.5, -h - 5), 3.4)
    p.stick((-w / 2 - 6, -h), (w / 2 + 6, -h - 1), 3.4)
    n = max(3, round(w / 17)) | 1
    for i in range(n):
        a = -w / 2 + 11 + (w - 22) * i / (n - 1)
        with p.c.vara("korv", "ut", i + 1), p.part(f"korv_{i}", (a, -h), "hang", styrka=0.6):
            if i % 2 == 0:
                ring_sausage(p, a, -h + 2, 10.5 if i % 4 else 9.5, 5.4)
            else:
                p.ink([(a, -h), (a, -h + 5)], width=0.9)
                for k in range(2):
                    sausage(p, a, -h + 14 + k * 20, 16, math.pi / 2 + (0.12 if k else -0.12), 3.4)


@prop
def smoke_barrel(p: Pen):
    """Röktunnan: en järnfat med korv på en pinne tvärs över och lock på glänt."""
    p.shadow(14)
    p.fill([(-11, 0), (-11.5, -14), (-11, -30), (11, -30), (11.5, -14), (11, 0)], "rost" if p.torpet else "#7f8a8c", width=1.3)
    for b in (-9, -20):
        p.ink([(-11.3, b), (0, b + 1.6), (11.3, b)], width=1.5)
    p.fill([(-5, -1), (-5, -6), (5, -6), (5, -1)], "morker", width=0.9)
    p.ell(0, -30, 11, 3.6, "morker", width=1.1)
    with p.part("lock", (-8, -32), "pendel", "eld", grader=4, takt=0.9):
        p.ell(3, -36, 12.5, 4.2, "#8b9294", width=1.2, rot=-0.32)
        p.ink([(1, -40), (3, -43), (6, -41.6)], width=1.6)
    p.c.kalla("rok", p.m([(-4, -36)])[0], "eld")


@prop
def cleaver_block(p: Pen):
    """Huggkubben på tre ben, med köttyxan i."""
    p.shadow(14)
    for a in (-9, 0, 9):
        p.stick((a * 1.2, 1), (a, -12), 3.4, "#a57c48")
    p.fill([(-13, -10), (-13, -22), (13, -22), (13, -10)], "#c69a62", width=1.2)
    p.ell(0, -22, 13, 4.4, "kluven_ved", width=1.1)
    # En egen del: bilan sitter i kubben bara när slaktaren inte har kniven i handen
    with p.part("bila", (2, -22), "ligger", "vila", clip=True):
        p.fill([(-5, -22), (-6, -33), (7, -35), (8, -24)], "#b9c2c1", width=1.0)
        p.stick((7, -32), (18, -38), 2.8, "#8d5b36")


@prop
def apron(p: Pen):
    """Slaktarens förkläde på en spik: (x, y) är spiken."""
    p.ink([(-4, 5), (0, 0), (4, 5)], width=1.0)
    with p.part("forklade", (0, 0), "hang", styrka=0.7):
        p.fill([(-4, 4), (4, 4), (5, 11), (9, 13), (10, 32), (-9, 33), (-8, 13), (-5, 11)], "#e8e6dc", width=1.0)
        for a in (-6, -2.5, 1, 4.5, 7.6):
            p.ink([(a * 0.7, 12), (a, 31)], width=1.1, color="bla_farg", opacity=0.85)


# --- smedjan -------------------------------------------------------------------------------


@prop
def anvil(p: Pen, hammer=True):
    """Städet på sin kubbe, med hornet åt vänster och hammaren på."""
    p.shadow(17)
    p.fill([(-13, 0), (-12, -9), (-12.5, -17), (12.5, -17), (12, -9), (14, 0), (5, 2), (-6, 2)], "bark", width=1.4)
    p.ink([(-12.6, -11), (0, -9.6), (12.4, -11)], width=2.2, color=JARN_MORK, opacity=1)
    for u in (-7, 1, 7):
        p.ink([(u, -8), (u + 0.7, 0)], width=0.7, opacity=0.6)
    p.ell(0, -17, 12.4, 4.2, "kluven_ved", width=1.1)
    p.fill([(-9, -16), (-8, -19.5), (-4.5, -21.5), (-4.5, -26), (-13, -28), (-26, -34.5), (-14, -36), (16, -36), (16, -30), (7, -27.5),
            (5.5, -22), (9, -19.5), (10.5, -16)], JARN, width=1.4)
    p.fill([(-26, -34.8), (-14, -36.4), (16, -36.4), (18, -39.5), (-10, -39.5)], "#a3adad", width=1.0)
    if hammer:
        with p.part("hammare", (0, -39), "ligger", "vila"):
            p.stick((2, -40.5), (22, -47), 2.6, "#c79a5c")
            p.fill([(-5, -39), (-3.4, -46), (4.5, -45), (3, -38.4)], JARN_MORK, width=1.0)


def forge(c: Sheet, x: float, y: float, w: float = 44, h: float = 21, top: float = 60) -> None:
    """Ässjan: murad härd med glöd, huv ovanför och bälgen till vänster. Ritas i en öppen port."""
    s = Surface(lambda u, v: (x - w / 2 + u, y - v), w, h)
    q = [(x - w / 2, y), (x - w / 2, y - h), (x + w / 2, y - h), (x + w / 2, y)]
    c.path(q, "#8f8a82")
    with c.clip(q):
        stones(c, s, 0, w, 0, h, 10, ink=0.8)
    c.ink(q, closed=True, width=1.1)
    c.fill([(x - w * 0.42, y - h - 26), (x + w * 0.42, y - h - 26), (x + w * 0.22, y - top - 6), (x - w * 0.22, y - top - 6)], "#7a6d64", width=1.2)
    c.fill([(x - w * 0.46, y - h - 21), (x + w * 0.46, y - h - 21), (x + w * 0.46, y - h - 27), (x - w * 0.46, y - h - 27)], "#a0664a", width=1.0)
    c.fill(ellipse_points(x, y - h - 1, w * 0.44, 5, n=16), "#4a3a34", width=1.1)
    with c.part("glod", (x, y - h - 2), "glod", "eld"):
        c.glaze(ellipse_points(x, y - h - 8, w * 0.36, 10, n=14), "#d9672f", opacity=0.55, blur=4)
        for i in range(16):
            a = c.rng.uniform(-0.34, 0.34) * w
            c.path(ellipse_points(x + a, y - h - 2 - c.rng.uniform(0, 5) * (1 - abs(a) / w * 2.2), 3.0, 2.2, n=7),
                   c.rng.choice(["#e8853c", "#d9502a", "#f3bd55", "#7d3a28"]), 1.0)
    c.kalla("gnistor", (x, y - h - 4))


def forge_chimney(c: Sheet, x: float, y: float, w: float = 50, h: float = 84, lean: float = 4) -> None:
    """Smedjans skorsten: bred nertill, med skuldror, och smal upptill. (x, y) är foten mitt på takfallet."""
    with c.own_rng("smedskorsten", x, y):
        def half(v: float) -> float:
            t = max(0.0, min(1.0, (v - h * 0.34) / (h * 0.22)))
            return (w * 0.5) * (1 - 0.46 * t * t * (3 - 2 * t)) - v * 0.02
        dx = lambda v: lean * max(0.0, v / h) ** 1.5  # noqa: E731
        c.shade([(x - w * 0.5, y + 3), (x + w * 0.8, y - 6), (x + w * 0.95, y + 8), (x - w * 0.4, y + 12)], opacity=0.4, blur=3)
        vs = [h * i / 12 for i in range(13)]
        front = [(x - half(v) + dx(v), y - v) for v in vs] + [(x + half(v) + dx(v), y - v) for v in reversed(vs)]
        sx, sy = 9, -20
        side = [(x + half(v) + dx(v), y - v) for v in vs] + [(x + half(v) + dx(v) + sx, y - v + sy) for v in reversed(vs)]
        s = Surface(lambda u, v: (x - w / 2 + u + dx(v), y - v), w, h)
        s2 = Surface(lambda u, v: (x + half(v) + dx(v) + u * 0.45, y - v - u), 20, h)
        for pts, srf, ww, dark in ((side, s2, 22, True), (front, s, w, False)):
            c.patch_color(pts, "granit", wet=0.5, offset=0.4)
            with c.clip(pts):
                stones(c, srf, 0, ww, 0, h, 11, ink=0.85)
                if dark:
                    c.shade(pts, opacity=0.5, blur=1)
                else:
                    c.shade([(x - w, y - h), (x + w, y - h), (x + w, y - h + 26), (x - w, y - h + 18)], opacity=0.4, blur=6)
            c.ink(pts, closed=True, width=1.5, amp=0.7)
        k, tx, ty = half(h) + 3.5, x + dx(h), y - h
        c.fill([(tx + k, ty + 1), (tx + k + sx + 1, ty + sy + 1), (tx + k + sx + 1, ty + sy - 5), (tx + k, ty - 5)], "granit_mork", width=1.2)
        c.fill([(tx - k, ty + 1), (tx + k, ty + 1), (tx + k, ty - 5), (tx - k, ty - 5)], "granit", width=1.2)
        c.fill([(tx - k, ty - 5), (tx + k, ty - 5), (tx + k + sx + 1, ty + sy - 5), (tx - k + sx + 1, ty + sy - 5)], "#8b7f76", width=1.2)
        c.path(ellipse_points(tx + sx / 2, ty - 5 + sy / 2, k * 0.55, 5.4, n=12), "morker", 0.95)


@prop
def bellows(p: Pen):
    """Smedens bälg på sin ställning, med pipen åt höger."""
    p.shadow(18, 3)
    p.stick((-10, 0), (-9, -14), 2.6)
    p.stick((9, 0), (8, -14), 2.6)
    with p.part("balg", (10, -15), "blas", "arbete", takt=1.5):
        p.fill([(-17, -14), (-17, -25), (3, -22), (16, -16), (3, -13)], "#8d5b36", width=1.1)
        for a in (-12, -7, -2):
            p.ink([(a, -14), (a + 0.6, -24)], width=0.8)
        p.fill([(-19, -24), (4, -21), (4, -24), (-18, -28.5)], "#c79a5c", width=1.0)
        p.stick((-18, -27), (-27, -30), 2.2, "#c79a5c")


@prop
def trough(p: Pen, w=40):
    """Vattentråget, urgröpt ur en stock."""
    p.shadow(w * 0.55, 4)
    a = w / 2
    p.fill([(-a, -4), (-a + 2, -14), (a - 1, -14), (a, -4), (a - 5, 0), (-a + 5, 0)], "bark", width=1.3)
    p.fill([(-a + 2, -14), (-a + 6, -19), (a + 3, -19), (a - 1, -14)], "vatten", width=1.1)
    p.ink([(-a + 9, -16.6), (a * 0.2, -17)], width=0.9, color="vatten_ljus")
    p.ink([(-a + 5, -7), (a - 8, -6)], width=0.6, opacity=0.6)


@prop
def tyre(p: Pen, r=14):
    """Järnring till ett kärrhjul, lutad mot väggen."""
    p.shadow(r * 0.8, 2.5)
    p.ink(ellipse_points(0, -r, r * 0.92, r, n=24), width=4.4, closed=True, opacity=1)
    p.ink(ellipse_points(0, -r, r * 0.92, r, n=24), width=2.2, closed=True, color="#8b9496", opacity=1)


# --- skrot --------------------------------------------------------------------------------


def _rust(p: Pen) -> str:
    return p.r.choice(["rost", "#8f4f30", "#b8764a", "#7d6a5c", "#96633f", "#7f8785"])


@prop
def gear(p: Pen, r=15, teeth=11, color="rost"):
    """Kugghjul, stående."""
    p.shadow(r * 0.9, 3)
    pts = []
    for i in range(teeth):
        for k, rr in ((0.0, r * 0.82), (0.22, r), (0.52, r), (0.74, r * 0.82)):
            t = (i + k) * math.tau / teeth
            pts.append((rr * math.cos(t), -r + rr * math.sin(t)))
    p.c.path(p.m(pts), "papper")
    p.fill(pts, color, width=1.2)
    p.ell(0, -r, r * 0.55, r * 0.55, "#5b3a2a", width=1.0)
    for t in (0.3, 1.35, 2.4):
        p.stick((r * 0.5 * math.cos(t), -r + r * 0.5 * math.sin(t)), (-r * 0.5 * math.cos(t), -r - r * 0.5 * math.sin(t)), 3.0, color, ink=0.7)
    p.ell(0, -r, r * 0.18, r * 0.18, "#4a3a32", width=0.9, n=9)


@prop
def bicycle(p: Pen, r=12, color="gron_farg"):
    """En gammal cykel utan kedja."""
    a, b = -r * 1.25, r * 1.25
    for u in (a, b):
        with p.part("cykelhjul", (u, -r), "vindsnurr", varv=2.6):
            p.ink(ellipse_points(u, -r, r, r, n=22), width=2.5, closed=True, color="#4a4642", opacity=1)
            p.ink(ellipse_points(u, -r, r * 0.86, r * 0.86, n=18), width=0.7, closed=True, color="rost")
            for i in range(5):
                t = i * math.pi / 5 + 0.3
                p.ink([(u + r * 0.85 * math.cos(t), -r + r * 0.85 * math.sin(t)), (u - r * 0.85 * math.cos(t), -r - r * 0.85 * math.sin(t))], width=0.5, opacity=0.7)
    for q in ([(a, -r), (-r * 0.1, -r), (-r * 0.45, -r * 2.3), (a, -r)], [(-r * 0.1, -r), (r * 0.85, -r * 2.2), (-r * 0.42, -r * 2.1)],
              [(b, -r), (r * 0.8, -r * 2.75)]):
        p.ink(q, width=2.8, amp=0.1, opacity=1)
        p.ink(q, width=1.5, amp=0.1, color=color, opacity=1)
    p.fill([(-r * 0.85, -r * 2.35), (-r * 0.8, -r * 2.6), (-r * 0.1, -r * 2.5), (-r * 0.2, -r * 2.3)], "#5e3d22", width=0.9)
    p.ink([(r * 0.8, -r * 2.75), (r * 0.35, -r * 2.95), (r * 0.2, -r * 2.7)], width=1.8)


@prop
def stovepipe(p: Pen, h=40, r=5, lean=0.0, color=None):
    """Ett löst stycke plåtrör."""
    cc = color or _rust(p)
    p.fill([(-r, 0), (-r + lean, -h), (r + lean, -h), (r, 0)], cc, width=1.1)
    p.ell(lean, -h, r, r * 0.38, "morker", width=0.9, n=12)
    for t in (0.3, 0.65):
        p.ink([(-r + lean * t, -h * t), (lean * t, -h * t + 1.4), (r + lean * t, -h * t)], width=0.8)


@prop
def bedstead(p: Pen, w=40, h=36, color="#7f8785"):
    """Gaveln till en järnsäng."""
    top = arc(0, -h * 0.62, w / 2, h * 0.38, 180, 0, 12)
    q = [(-w / 2, 0)] + top + [(w / 2, 0)]
    for i in range(1, 6):
        u = -w / 2 + w * i / 6
        v = h * 0.62 + h * 0.38 * math.sqrt(max(0, 1 - (u / (w / 2)) ** 2))
        p.ink([(u, -h * 0.2), (u, -v)], width=2.0, opacity=1)
        p.ink([(u, -h * 0.2), (u, -v)], width=0.9, color=color, opacity=1)
    for line in (q, [(-w / 2, -h * 0.2), (w / 2, -h * 0.2)]):
        p.ink(line, width=3.6, amp=0.2, opacity=1)
        p.ink(line, width=2.0, amp=0.2, color=color, opacity=1)
    for u in (-w / 2, w / 2):
        p.ell(u, -h * 0.66, 2.8, 2.8, "halmgult", width=0.8, n=9)


@prop
def coil(p: Pen, h=20, r=5):
    """Spiralfjäder."""
    pts = [(r * math.cos(i * 0.8), -h * i / 40 + 1.6 * math.sin(i * 0.8)) for i in range(41)]
    p.ink(pts, width=2.0, amp=0.1, opacity=1)
    p.ink(pts, width=0.9, amp=0.1, color="#a9b0ac", opacity=1)


@prop
def old_kettle(p: Pen, color="emalj_bla"):
    """Emaljerad kaffepanna, stött i kanten."""
    p.fill([(-8, 0), (-6, -13), (6, -13), (8, 0)], color, width=1.1)
    p.fill([(-6.5, -4), (-14, -12), (-12, -14), (-6, -9)], color, width=1.0)
    p.ink(arc(8, -7, 5, 5, 100, -80, 8), width=2.0)
    p.ell(0, -13, 6, 2, color, width=0.9)
    p.ell(0, -16, 1.8, 1.8, "blck_ljus", width=0.7, n=8)


@prop
def scrap_pile(p: Pen, w=50, h=30, n=20):
    """En skrothög: plåtbitar, rör, burkar och hjul om vartannat."""
    p.shadow(w * 0.55, 6)
    r = p.r
    base = [(-w / 2, 1), (-w * 0.42, -h * 0.35), (-w * 0.2, -h * 0.75), (w * 0.05, -h * 0.9), (w * 0.28, -h * 0.6), (w * 0.44, -h * 0.3), (w / 2, 1)]
    p.fill(base, "#6b4a38", width=1.2)
    spots = sorted(((r.uniform(-0.44, 0.44), r.uniform(0, 1)) for _ in range(n)), key=lambda q: -q[1])
    for u, t in spots:
        a, b = u * w, -h * 0.95 * (1 - abs(u) * 1.7) * t - 1
        k = r.random()
        cc = _rust(p)
        rot = r.uniform(-0.7, 0.7)
        if k < 0.4:
            ww, hh = r.uniform(6, 11), r.uniform(4, 8)
            c_, s_ = math.cos(rot), math.sin(rot)
            q = [(-ww, -hh), (ww, -hh * 0.8), (ww * 0.9, hh * 0.6), (-ww * 0.8, hh * 0.8)]
            p.fill([(a + x * c_ - y * s_, b + (x * s_ + y * c_) * 0.8) for x, y in q], cc, width=0.95)
            p.dot(a - ww * 0.5, b - 1, 0.8)
        elif k < 0.62:
            ln = r.uniform(9, 16)
            p.stick((a - ln * math.cos(rot), b - ln * math.sin(rot) * 0.8), (a + ln * math.cos(rot), b + ln * math.sin(rot) * 0.8), 3.6, cc)
        elif k < 0.82:
            rr = r.uniform(4.5, 7)
            p.ell(a, b, rr, rr * 0.85, cc, width=1.0)
            p.ell(a, b, rr * 0.45, rr * 0.4, "#4a3a32", width=0.8, n=10)
        else:
            p.fill([(a - 4.5, b + 3), (a - 5, b - 6), (a + 5, b - 6), (a + 4.5, b + 3)], cc, width=0.95)
            p.ell(a, b - 6, 5, 1.8, "#4a3a32", width=0.8, n=10)


# --- ull och stickning -----------------------------------------------------------------------


MOSSOR = (("mossa_rod", "#f1e9d6", "bla_farg"), ("bla_farg", "mossa_rod", "#f1e9d6"), ("halmgult", "bla_farg", "mossa_rod"),
          ("#f1e9d6", "mossa_rod", "mossa_rod"), ("gron_farg", "#f1e9d6", "halmgult_ljus"), ("#c98a93", "#f1e9d6", "mossa_rod"),
          ("#8c6f9a", "halmgult_ljus", "#f1e9d6"))


def knit_cap(p: Pen, a: float, b: float, r: float, colors, tilt: float = 0.0) -> None:
    """Stickad mössa: (a, b) är mitten av uppviket."""
    main, band, pom = colors
    c_, s_ = math.cos(tilt), math.sin(tilt)
    m = lambda pts: [(a + x * c_ - y * s_, b + x * s_ + y * c_) for x, y in pts]  # noqa: E731
    dome = [(-r, 0), (-r * 0.94, -r * 0.7), (-r * 0.55, -r * 1.25), (0, -r * 1.42), (r * 0.55, -r * 1.25), (r * 0.94, -r * 0.7), (r, 0)]
    p.fill(m(dome), main, width=1.1)
    zig = [(-r * 0.92 + r * 1.84 * i / 8, -r * (0.72 if i % 2 else 0.5)) for i in range(9)]
    p.ink(m(zig), width=max(1.2, r * 0.17) * p.s, color=band, opacity=1, amp=0.1)
    p.fill(m([(-r * 1.1, r * 0.22), (-r * 1.12, -r * 0.24), (r * 1.12, -r * 0.24), (r * 1.1, r * 0.22)]), band, width=1.0)
    for i in range(1, 6):
        u = -r * 1.1 + r * 2.2 * i / 6
        p.ink(m([(u, -r * 0.2), (u, r * 0.18)]), width=0.55, opacity=0.65)
    p.ell(a + r * 1.5 * s_, b - r * 1.5 * c_, r * 0.38, r * 0.36, pom, width=0.9, n=10)


@prop
def cap_tree(p: Pen, h=100, r=9.5):
    """Mösstorken: en kvistad gran (Torpet) eller en svarvad stolpe med pinnar, med en mössa på varje kvist: de fem som finns i utlagret."""
    p.shadow(12, 3.5)
    if p.torpet:
        p.fill([(-3.6, 1), (-2, -h * 0.5), (-1, -h), (1, -h), (2.4, -h * 0.5), (3.8, 1)], "gratt_tra", width=1.2)
    else:
        p.fill([(-9, 1), (-9, -4), (9, -4), (9, 1)], "vitt_tra", width=1.1)
        p.fill([(-2.6, -4), (-2, -h), (2, -h), (2.6, -4)], "vitt_tra", width=1.2)
    spots = ((-1, 0.27, 15), (1, 0.35, 15), (-1, 0.51, 13.5), (1, 0.59, 13), (-1, 0.755, 12))
    cc = list(MOSSOR)
    if not p.torpet:
        cc = [MOSSOR[1], MOSSOR[0], MOSSOR[3], MOSSOR[1], MOSSOR[0], MOSSOR[3]]
    for i, (sgn, t, ln) in enumerate(spots):
        dy = p.r.uniform(-2.5, 2.5) if p.torpet else 0
        a, b = sgn * ln, -h * t - 7 + dy
        p.stick((0, -h * t + 3), (a, b), 2.6)
        with p.c.vara("stickad_mossa", "ut", i + 1), p.part(f"mossa_{i}", (a, b - r), "pendel", grader=7):
            knit_cap(p, a, b - 1, r * p.r.uniform(0.92, 1.05), cc[i], sgn * (0.13 if p.torpet else 0.05))
    p.ell(0, -h - 1, 2.6, 2.6, "gratt_tra" if p.torpet else "vitt_tra", width=0.9, n=10)


def yarn(p: Pen, a: float, b: float, r: float, color: str) -> None:
    p.ell(a, b, r, r * 0.94, color, width=1.1, n=14)
    for k, rot in ((0.35, 0.6), (0.62, 0.6), (0.4, -0.7)):
        p.ink(ellipse_points(a, b, r * 0.9, r * k, n=14, rot=rot)[:9], width=0.6, opacity=0.6)


@prop
def yarn_basket(p: Pen):
    """Korgen med nystan och två stickor."""
    p.shadow(14)
    p.stick((-3, -14), (-12, -31), 1.7, "#e8d3a4", ink=0.7)
    p.stick((3, -14), (11, -32), 1.7, "#e8d3a4", ink=0.7)
    for i, (a, b, r, cc) in enumerate(((-6.5, -14, 6.4, "mossa_rod"), (6.5, -14.5, 6.6, "bla_farg"), (0, -18.5, 6.4, "halmgult"))):
        with p.part(f"nystan_{i}", (a, b), "snurr", "arbete", varv=3.4 - i * 0.5) if i == 2 else nullcontext():
            yarn(p, a, b, r, cc)
    p.fill([(-10, 0), (-13.5, -11), (13.5, -11), (10, 0)], "#c39a58", width=1.2)
    for v in (-3.4, -7.2):
        p.ink([(-12, v), (0, v + 0.8), (12, v)], width=0.7)
    for u in (-7, -3.5, 0, 3.5, 7):
        p.ink([(u, -0.5), (u * 1.3, -10.5)], width=0.6)


@prop
def wool(p: Pen, r=10):
    """En tuss oklippt ull."""
    p.shadow(r * 1.1, 3)
    pts = [(r * (1 + 0.16 * (i % 2)) * math.cos(i * math.tau / 14), -r * 0.62 + r * 0.66 * (1 + 0.16 * (i % 2)) * math.sin(i * math.tau / 14)) for i in range(14)]
    p.fill(pts, "#e6dfcf", width=1.1)
    for _ in range(6):
        a, b = p.r.uniform(-r * 0.6, r * 0.6), -r * 0.62 + p.r.uniform(-r * 0.3, r * 0.3)
        p.ink(arc(a, b, 2.4, 2.2, 0, 280, 8), width=0.7, opacity=0.7)


# --- garveriet -------------------------------------------------------------------------------


HIDE = [(-0.10, -1.0), (0.10, -1.0), (0.18, -0.84), (0.46, -0.98), (0.52, -0.84), (0.34, -0.62), (0.32, -0.36), (0.50, -0.14), (0.44, 0.0),
        (0.20, -0.13), (0.06, -0.10), (0.0, 0.02), (-0.06, -0.10), (-0.20, -0.13), (-0.44, 0.0), (-0.50, -0.14), (-0.32, -0.36), (-0.34, -0.62),
        (-0.52, -0.84), (-0.46, -0.98), (-0.18, -0.84)]


def hide(p: Pen, a: float, b: float, w: float, h: float, color: str) -> list[Point]:
    """En hud: (a, b) är mitten av underkanten. Ger konturen, så att den kan snöras fast."""
    q = [(a + u * w * p.r.uniform(0.95, 1.05), b + v * h) for u, v in HIDE]
    p.fill(q, color, width=1.2)
    p.flat([(a + u * w * 0.55, b + (v * 0.6 - 0.22) * h) for u, v in HIDE], "#edc9a2", 0.5)
    p.ink([(a + 0.5, b - h * 0.86), (a - 0.5, b - h * 0.5), (a + 0.4, b - h * 0.16)], width=0.7, opacity=0.6)
    return q


@prop
def hide_frame(p: Pen, w=48, h=60, color=None, antal=0):
    """Spännramen: fyra störar med en hud uppsnörd i mitten. antal: huden är det skinnet i inlagret, och ramen står kvar tom."""
    p.shadow(w * 0.6, 4)
    p.stick((w / 2 - 2, 0), (w / 2 + 11, -5), 2.6)
    a = w / 2
    corners = [(-a, -5), (a, -5), (a, -h), (-a, -h)]
    with p.c.vara(antal and "skinn", "in", antal):
        q = hide(p, 0, -h * 0.14, w * 0.86, h * 0.76, color or p.r.choice(LADER))
        for i in (1, 3, 4, 6, 7, 8, 11, 13, 14, 15, 17, 18, 19):
            x, y = q[i]
            tx = -a if x < 0 else a
            ty = -5 if y > -h * 0.3 else -h
            near_side = abs(tx - x) < abs(ty - y)
            p.ink([(x, y), (tx, y + (y + h / 2) * 0.12) if near_side else (x * 1.12, ty)], width=0.8)
    k = 5 if p.torpet else 3
    p.stick((-a, 2), (-a + p.r.uniform(-1, 1), -h - k), 3.6)
    p.stick((a, 2), (a + p.r.uniform(-1, 1), -h - k), 3.6)
    p.stick((-a - k, corners[0][1]), (a + k, corners[1][1] - 1), 3.4)
    p.stick((-a - k, -h), (a + k, -h + 1), 3.4)


@prop
def vat(p: Pen, r=20, h=20, liquid="#7a4a2a", draped=False, paddle=False):
    """Garvkaret: en låg, bred bytta med brun lut."""
    p.shadow(r * 1.15, 5)
    wood = "#94795a" if p.torpet else "#bb9c72"
    k = r * 0.30
    side = [(-r * 0.94, 0)] + [(x, y) for x, y in arc(0, -1, r * 0.94, k, 180, 360, 10)] + [(r, -h)] + [(x, y) for x, y in arc(0, -h, r, k, 360, 180, 10)] + [(-r, -h)]
    p.fill(side, wood, width=1.3)
    for i in range(1, 8):
        t = -1 + 2 * i / 8
        y0 = k * math.sqrt(1 - t * t)
        p.ink([(t * r * 0.94, y0 - 1), (t * r, -h + y0)], width=0.7, opacity=0.65)
    for v in (0.28, 0.72):
        p.ink([(x, y) for x, y in arc(0, -h * v, r * 0.98, k, 180, 360, 10)], width=2.0, color=JARN_MORK, opacity=1)
    p.ell(0, -h, r, k, wood, width=1.2, n=22)
    p.ell(0, -h + 0.6, r * 0.87, k * 0.78, liquid, width=0.9, n=20)
    p.flat(ellipse_points(-r * 0.3, -h, r * 0.3, k * 0.2, n=10), "#b98a5e", 0.8)
    if paddle:
        with p.part("paddel", (r * 0.2, -h), "pendel", "arbete", grader=14, takt=1.6):
            p.stick((r * 0.2, -h), (r * 0.85, -h - 30), 2.8, "#c79a5c")
        p.c.kalla("bubblor", p.m([(0, -h)])[0])
    if draped:
        p.fill([(-r * 0.7, -h + k * 0.2), (-r * 0.1, -h + k * 0.7), (-r * 0.05, -h * 0.35), (-r * 0.3, -h * 0.1), (-r * 0.42, -h * 0.42), (-r * 0.75, -h * 0.25), (-r * 0.86, -h * 0.7)],
               LADER[2], width=1.1)


@prop
def bark_heap(p: Pen, r=16):
    """Barken som garvas med."""
    p.shadow(r * 1.1, 4)
    p.flat([(-r, 1), (-r * 0.6, -r * 0.55), (0, -r * 0.8), (r * 0.6, -r * 0.5), (r, 1), (0, 4)], "#6f4a34", 1.0)
    for _ in range(int(r * 1.7)):
        a = p.r.uniform(-r, r)
        b = -p.r.uniform(-0.12, 0.8) * r * max(0.1, 1 - abs(a) / r)
        t = p.r.uniform(-0.6, 0.6)
        p.stick((a - 4 * math.cos(t), b - 3 * math.sin(t)), (a + 4 * math.cos(t), b + 3 * math.sin(t)), 2.8, p.r.choice(["bark", "#8a5a3c", "#a0704a"]), ink=0.6)


# --- uppfinnarverkstan ------------------------------------------------------------------------


def glass_roof(c: Sheet, s: Surface, cols: int, rows: int, hole: tuple[int, int] | None = None) -> tuple[float, float, float] | None:
    """Ett tak av gamla fönster, vart och ett från sitt hus. hole är rutan som står öppen; svarar dess vänstra, högra och nedre kant."""
    r, kant = c.rng, None
    m = 7.0
    w, h = (s.w - 2 * m) / cols, (s.h - 2 * m) / rows
    frames = ["#f1e9d6", "gron_farg", "#f1e9d6", "bla_farg", "falurott", "#e3d3a8", "gratt_tra", "#f1e9d6"]
    for j in range(rows):
        u = m
        ws = [w * r.uniform(0.82, 1.18) for _ in range(cols)]
        k = (s.w - 2 * m) / sum(ws)
        for i, ww in enumerate(ws):
            ww *= k
            v = m + j * h
            a, b, e, f = u + 1, u + ww - 1, v + 1, v + h - 1
            u += ww
            if hole == (i, j):
                kant = a, b, e
                q = s.path([(a, e), (b, e), (b, f), (a, f)])
                c.path(q, "morker")
                c.ink(q, closed=True, width=1.2)
                continue
            if r.random() < 0.09:
                props.patch(c, s, (a + b) / 2, (e + f) / 2, b - a, f - e, r.choice(["rost", "gratt_tra"]), 0.03)
                continue
            q = s.path([(a + r.uniform(-1, 1), e), (b, e + r.uniform(-1, 1)), (b + r.uniform(-1, 1), f), (a, f + r.uniform(-1, 1))])
            c.shade([(x + 1.2, y + 1.8) for x, y in q], opacity=0.4, blur=1)
            c.fill(q, r.choice(frames), width=1.0)
            t = 3.0
            nx, ny = r.choice([(2, 1), (2, 2), (1, 2), (2, 2)])
            pw, ph = (b - a - t) / nx, (f - e - t) / ny
            for x in range(nx):
                for y in range(ny):
                    g = [(a + t + x * pw, e + t + y * ph), (a + (x + 1) * pw, e + t + y * ph), (a + (x + 1) * pw, e + (y + 1) * ph), (a + t + x * pw, e + (y + 1) * ph)]
                    pane = s.path(g, step=6)
                    c.path(pane, r.choice(["#7f9fae", "#8fb0bd", "#6d8c9c", "#a5c0c8"]), 1.0)
                    with c.clip(pane):
                        x0, y0 = g[0]
                        c.path(s.path([(x0, y0 + ph * 0.2), (x0 + pw * 0.5, y0 + ph), (x0 + pw * 0.9, y0 + ph), (x0 + pw * 0.2, y0)], step=6), "#dbe8ea", r.uniform(0.35, 0.75))
                    c.ink(pane, closed=True, width=0.6, amp=0.2, opacity=0.8)
    return kant


@prop
def catapult_arm(p: Pen, ln=96, tilt=0.55):
    """Katapultens kastarm: bjälken, rep runt och en skopa med ett vedträ i. (x, y) är där den går ner genom taket."""
    with p.part("kastarm", (0, 0), "kast", "arbete", grader=22, takt=5.0):
        sx, sy = -math.sin(tilt), -math.cos(tilt)
        at = lambda t, o=0.0: (sx * ln * t - sy * o, sy * ln * t + sx * o)  # noqa: E731
        ribbon(p.c, p.m([at(-0.02), at(0.9)]), 7.5 * p.s, "#c49a62", ink=1.3)
        p.ink([at(0.05, 1.2), at(0.8, 1.0)], width=0.6, opacity=0.5)
        for t in (0.30, 0.34, 0.38, 0.66, 0.70):
            p.ink([at(t, -4.4), at(t + 0.015, 4.4)], width=2.4, color="#e3cf97", opacity=1)
            p.ink([at(t + 0.018, -4.4), at(t + 0.033, 4.4)], width=0.7)
        # Skopan: en gammal gryta med ett vedträ i
        x, y = at(0.98)
        p.stick((x - 9, y - 6), (x + 11, y - 15), 9, "bark", ink=1.1)
        p.ell(x + 11.4, y - 15.2, 3.4, 4.6, "kluven_ved", width=1.0, rot=-0.4)
        p.fill([(x - 14, y - 6), (x - 11, y + 5), (x - 2, y + 9), (x + 8, y + 5), (x + 13, y - 6), (x, y - 3)], JARN, width=1.3)


@prop
def catapult_body(p: Pen):
    """Katapultens underrede, halvfärdigt: hjul, bock och stockar."""
    tra = "#c49a62"
    p.stick((-30, -16), (30, -17), 7, tra, ink=1.1)
    p.stick((-12, -16), (3, -46), 5, tra, ink=1.0)
    p.stick((18, -16), (3, -46), 5, tra, ink=1.0)
    p.stick((-5, -29), (12, -29), 3.6, "#a57c48")
    p.ell(3, -46, 4.4, 4.4, JARN, width=1.1, n=10)
    for a in (-19, 20):
        p.ell(a, -9, 9.4, 9.4, "#8a6844", width=1.3)
        for t in (0.2, 1.25, 2.3):
            p.ink([(a + 8 * math.cos(t), -9 + 8 * math.sin(t)), (a - 8 * math.cos(t), -9 - 8 * math.sin(t))], width=2.0, color="#c49a62", opacity=1)
        p.ell(a, -9, 2.6, 2.6, JARN_MORK, width=0.8, n=8)


def _wheel(p: Pen, a: float, r: float) -> None:
    """Ett ekerhjul av trä, med foten på marken i a."""
    p.ell(a, -r, r, r, "#8a6844", width=1.3, n=20)
    p.ell(a, -r, r * 0.80, r * 0.80, "#5b4a3a", width=0.8, n=18)
    for k in range(4):
        t = 0.2 + k * math.pi / 4
        p.ink([(a + r * 0.86 * math.cos(t), -r + r * 0.86 * math.sin(t)), (a - r * 0.86 * math.cos(t), -r - r * 0.86 * math.sin(t))], width=2.2, color="#c49a62", opacity=1)
    p.ell(a, -r, r * 0.24, r * 0.24, JARN_MORK, width=0.8, n=9)


@prop
def steam_body(p: Pen):
    """Ångpiskan halvfärdig: pannan ligger på sin vagn, och skorstenen lutar mot den i väntan på nitarna."""
    p.stick((-30, -16), (30, -17), 7, "#c49a62", ink=1.1)
    p.fill([(-20, -20), (-24, -32), (-20, -44), (14, -44), (18, -32), (14, -20)], KOPPAR, width=1.3)
    p.flat([(-17, -39), (10, -39), (10, -36), (-17, -36)], KOPPAR_LJUS, 0.9)
    p.ell(15, -32, 5, 12, KOPPAR_LJUS, width=1.1, n=16)
    for a in (-13, 0):
        p.ink([(a, -44), (a - 2, -32), (a, -20)], width=1.6, color="#6b4430", opacity=1)
    p.fill([(-12, -20), (-12, -27), (-3, -27), (-3, -20)], "morker", width=0.9)
    tube(p, [(27, -1), (33, -44)], 6.0, JARN, ink=1.0)
    for a in (-19, 20):
        _wheel(p, a, 9.4)


@prop
def wagon_body(p: Pen):
    """Hökärran halvfärdig: flaket på sina hjul, och häckarna uppsatta på halva långsidan."""
    tra, mork = "#d3a968", "#a57c48"
    for a in (-52, -34, -16, 2):
        p.stick((a, -30), (a - 3, -62), 3.4, tra)
    p.stick((-60, -46), (6, -45), 3.0, tra)
    p.stick((-61, -60), (4, -59), 3.0, tra)
    p.fill([(-60, -25), (58, -25), (64, -34), (-54, -34)], "#e8c994", width=1.1)
    p.fill([(-60, -19), (58, -19), (58, -26), (-60, -26)], tra, width=1.2)
    p.ink([(-56, -22.5), (54, -22.5)], width=0.6, opacity=0.6)
    for a in (-38, 36):
        p.stick((a, -15), (a, -20), 6, mork)
        _wheel(p, a, 17)
    p.stick((58, -20), (78, -4), 3.6, mork)


@prop
def bent_pipe(p: Pen, r=4.6):
    """Spisröret som inte kunde bestämma sig. (x, y) är där det kommer ut ur taket."""
    pts = [(0, 5), (0, -24), (-2, -30), (-9, -34), (-13, -40), (-13, -54), (-11, -60), (-4, -64), (-1, -70), (-1, -88)]
    tube(p, pts, r * 2, "#8b9391", ink=1.1)
    p.ink([(x - 2, y) for x, y in pts], width=1.4, color="#cdd5d3", opacity=0.8)
    for x, y in ((0, -8), (0, -23), (-13, -41), (-13, -53), (-1, -72)):
        p.fill([(x - r - 1.6, y + 1.8), (x - r - 1.6, y - 1.8), (x + r + 1.6, y - 1.8), (x + r + 1.6, y + 1.8)], "rost", width=0.9)
    for k in (-3, 3):
        p.ink([(-1 + k, -87), (-1 + k * 1.3, -94)], width=1.2)
    p.fill([(-11, -92), (-1, -101), (9, -92)], "rost", width=1.1)


@prop
def bench_grinder(p: Pen):
    """Trampcykeln som driver slipstenen: en av sakerna som nästan fungerar."""
    p.shadow(24, 4)
    # Sadeln, trampan och styret sitter så att en pyssling når: höften på (-7, -34) och händerna i (2.2, -36.5).
    # Uppfinnaren ritas framför alltihop (rörelsen "trampa" i art/people/arbete.py och "uppfinnarverkstan" i WorkPlaces.cs).
    p.stick((-17, 0), (-8, -24), 2.8)
    p.stick((23, 0), (16, -18), 2.8)
    p.stick((-13, -9), (18, -9), 2.8, "#b9935a")
    p.stick((-4, -9), (-7, -32), 2.6, "#7f8785")
    p.stick((1, -9), (4, -36), 2.4, "#7f8785")
    p.stick((4, -36), (0.5, -37), 2.6, "#5e3d22")
    p.ink([(-6, -32.4), (16, -26.7)], width=1.2, color="#5e3d22", opacity=1)
    p.ink([(-6, -21.6), (16, -13.3)], width=1.2, color="#5e3d22", opacity=1)
    with p.part("slipsten", (16, -20), "snurr", "arbete", varv=1.4):
        p.ell(16, -20, 7, 7, "#a9a49b", width=1.2)
        for i in range(3):
            t = i * math.tau / 3 + 0.5
            p.ink([(16 + 3 * math.cos(t), -20 + 3 * math.sin(t)), (16 + 5.4 * math.cos(t + 0.35), -20 + 5.4 * math.sin(t + 0.35))], width=0.7, opacity=0.7)
        p.ell(16, -20, 1.8, 1.8, JARN_MORK, width=0.8, n=8)
    with p.part("tramphjul", (-6, -27), "snurr", "arbete", varv=1.4):
        p.ell(-6, -27, 5.4, 5.4, "#8d9594", width=1.4, n=18)
        for i in range(5):
            t = i * math.tau / 5
            p.dot(-6 + 3.6 * math.cos(t), -27 + 3.6 * math.sin(t), 1.0, color="#4a4f50", opacity=1)
        p.stick((-6, -29), (-6, -25), 1.8, JARN_MORK, ink=0.6)
    p.fill([(-13, -33), (-12.5, -36), (-4, -35.4), (-1, -34), (-2, -32.6)], "mossa_rod", width=1.0)


@prop
def small_door(p: Pen, w=15, h=25, color="bla_farg"):
    """Pysslingarnas egen dörr, med en liten sten till trappa."""
    a = w / 2
    p.fill([(-a - 2.6, 1), (-a - 2.6, -h - 1), (-a * 0.5, -h - 5), (a * 0.5, -h - 5), (a + 2.6, -h - 1), (a + 2.6, 1)], "knutvirke", width=1.0)
    p.fill([(-a, 0), (-a, -h + 1), (-a * 0.45, -h - 2), (a * 0.45, -h - 2), (a, -h + 1), (a, 0)], color, width=1.0)
    p.ink([(-a * 0.33, 0), (-a * 0.33, -h)], width=0.6, opacity=0.7)
    p.ink([(a * 0.33, 0), (a * 0.33, -h)], width=0.6, opacity=0.7)
    p.dot(a * 0.62, -h * 0.45, 1.2, opacity=1)
    p.fill([(-a - 3, 4), (-a - 1, 0), (a + 2, 0), (a + 4, 4)], "#b9b2a7", width=0.9)


# --- rosteriet ---------------------------------------------------------------------------------


@prop
def coffee_pot(p: Pen, color=KOPPAR, light=KOPPAR_LJUS):
    """Kaffepanna i koppar med pip åt vänster."""
    p.fill([(-10, -13), (-21, -27), (-17.5, -29.5), (-7.5, -22)], color, width=1.2)
    tube(p, arc(11, -14, 9, 9.5, 95, -75, 10), 3.0, "#3f3630", ink=0.7)
    p.fill([(-13, 0), (-12, -8), (-7.5, -25), (7.5, -25), (12, -8), (13, 0)], color, width=1.4)
    p.flat([(-9.4, -3), (-8.6, -9), (-5.6, -22), (-3, -22), (-4.6, -9), (-5, -3)], light, 0.95)
    p.ink([(-12.6, -4), (0, -2.6), (12.6, -4)], width=0.8, opacity=0.7)
    p.fill([(-8.5, -24), (-6, -29), (6, -29), (8.5, -24)], light, width=1.1)
    p.ell(0, -31.4, 2.8, 2.8, "#3f3630", width=0.9, n=9)


@prop
def roaster(p: Pen, w=38, r=11):
    """Kulrosten: en plåttrumma med vev över en murad eldstad."""
    p.shadow(w * 0.7, 5)
    s = Surface(lambda u, v: p.m([(-w / 2 + u, -v)])[0], w, 15)
    q = p.m([(-w / 2, 0), (-w / 2, -15), (w / 2, -15), (w / 2, 0)])
    p.c.path(q, "#a9684a")
    with p.c.clip(q):
        stones(p.c, s, 0, w, 0, 15, 8, ink=0.7)
    p.c.ink(q, closed=True, width=1.2)
    p.fill([(-9, 0), (-9, -8), (0, -11), (9, -8), (9, 0)], "morker", width=1.0)
    with p.part("glod", (0, 0), "glod", "eld"):
        for a in (-5, 0, 4):
            p.flat(ellipse_points(a, -2, 3, 2, n=7), p.r.choice(["#e0803a", "#d9572f", "#f0b04a"]), 1.0)
    b = -17 - r
    for a in (-w / 2 - 2, w / 2 + 2):
        p.stick((a, -8), (a, b - 3), 3.0, JARN_MORK)
    p.fill([(-w / 2, b + r), (-w / 2, b - r), (w / 2 - 3, b - r), (w / 2 - 3, b + r)], "#7b6a60", width=1.3)
    p.ell(-w / 2 + 1, b, 4.4, r, "#93837a", width=1.2)
    p.flat([(-w / 2 + 6, b - r + 1.6), (w / 2 - 4, b - r + 1.6), (w / 2 - 4, b - r + 4.6), (-w / 2 + 6, b - r + 4.6)], "#c3b3a4", 0.7)
    for i in range(5):
        for j in range(3):
            p.dot(-w / 2 + 10 + i * (w - 18) / 4, b - r * 0.3 + j * r * 0.45, 0.9, opacity=0.9)
    p.ink([(w / 2 - 3, b), (w / 2 + 8, b)], width=2.6, opacity=1, amp=0.1)
    with p.part("vev", (w / 2 + 8, b), "vev", "arbete", varv=1.5):
        # Veven går runt i bildens plan, så handtaget pekar mot oss: en knopp i änden på armen
        p.ink([(w / 2 + 8, b), (w / 2 + 8, b + 5.8)], width=2.6, opacity=1, amp=0.1)
        p.ell(w / 2 + 8, b, 1.9, 1.9, JARN_MORK, width=0.8, n=9)
        p.ell(w / 2 + 8, b + 6.2, 2.7, 2.7, "#c79a5c", width=0.9, n=12)


@prop
def beans(p: Pen, r=9):
    """Rostad säd i ett tråg."""
    p.shadow(r * 1.3, 3)
    p.fill([(-r * 1.2, 0), (-r * 1.5, -7), (r * 1.5, -7), (r * 1.2, 0)], "#b9935a", width=1.1)
    p.fill([(-r * 1.4, -7), (-r * 0.7, -11), (0, -12.4), (r * 0.8, -11), (r * 1.4, -7)], "#5e3b26", width=1.0)
    for _ in range(14):
        a = p.r.uniform(-r, r)
        p.dot(a, -7.6 - p.r.uniform(0, 3.4) * (1 - abs(a) / r), 1.0, color=p.r.choice(["#8a5a3c", "#3c2519"]), opacity=1)


# --- maskinhallen --------------------------------------------------------------------------------


class ArchHall(House):
    """Hallen med välvt plåttak. Samma mått som House; `rise` är valvets höjd över väggen."""

    def top(self, x, d):
        t = max(-1.0, min(1.0, (x - self.w / 2) / (self.w / 2)))
        return self.wall + self.rise * math.sqrt(max(0.0, 1 - t * t))

    def curve(self, t: float, o: float = 0.0) -> Point:
        """(x, h) på valvet, t = 0–1 från vänster till höger, o utanför väggen."""
        a = math.pi * (1 - t)
        return self.w / 2 + (self.w / 2 + o) * math.cos(a), self.wall + (self.rise + o) * math.sin(a)

    def front_poly(self):
        return [(0, 0), (self.w, 0)] + [self.curve(1 - i / 28) for i in range(29)]

    def roof_strip(self, t0: float, t1: float, d0: float, d1: float, o: float = 4.0, n: int = 6) -> list[Point]:
        a, b = self.curve(t0, o), self.curve(t1, o)
        ds = [d0 + (d1 - d0) * i / n for i in range(n + 1)]
        return [self.P(a[0], d, a[1]) for d in ds] + [self.P(b[0], d, b[1]) for d in reversed(ds)]

    def visible(self, t: float) -> bool:
        """Den vänstra foten av valvet lutar brantare än blicken och syns inte."""
        a, b = self.curve(t - 0.01), self.curve(t + 0.01)
        return (b[0] - a[0]) * 0.94 - (b[1] - a[1]) * 0.342 > 0

    def draw(self, c: Sheet) -> "ArchHall":
        self._bind(c)
        d, o = self.d, self.overhang
        with c.husbit(self), c.own_rng(self.seed, self.x, self.y):
            r = c.rng
            self._shadow(c)
            self._foundation(c)
            s = self.side()
            WALLS["panel"](c, s, [(0, 0), (d, 0), (d, self.wall), (0, self.wall)], side=True)
            self._openings(c, "side")
            n = 30
            ts = [i / n for i in range(n + 1)]
            seen = [t for t in ts if self.visible(max(0.011, min(0.989, t)))]
            t0 = seen[0]
            arc_ = lambda q, k=4.0: [self.P(self.curve(t, k)[0], q, self.curve(t, k)[1]) for t in seen]  # noqa: E731
            hull = arc_(-o) + arc_(d + o)[::-1]
            c.patch_color(hull, "plat", blots=("#c9d0cc", "#8a9390", "#b4bcb9"), n=8, strength=0.45)
            with c.clip(hull):
                for a, b in zip(seen, seen[1:]):
                    q = self.roof_strip(a, b, -o - 2, d + o + 2)
                    if a > 0.52:
                        c.path(q, "#6d6a78", 0.10 + 0.55 * (a - 0.52) / 0.48, multiply=True)
                    elif a < 0.30:
                        c.path(q, "#7a7884", 0.16 * (0.30 - a) / 0.30, multiply=True)
                    else:
                        c.path(q, "#f4f6f3", 0.20)
                    if r.random() < 0.5:
                        c.path(q, r.choice(["#dfe5e2", "#87918f"]), r.uniform(0.10, 0.28))
                # Skarvarna mellan plåtarna, och korrugeringen
                for a in seen[1:-1]:
                    e = self.roof_strip(a, a, -o, d + o)[:7]
                    c.ink(e, width=r.uniform(0.6, 0.9), amp=0.3, opacity=0.5, taper=False)
                for q in (d * 0.30, d * 0.64):
                    e = arc_(q)
                    c.ink(e, width=1.3, amp=0.4, opacity=0.8, taper=False)
                    for x, y in e[1::2]:
                        c.dot(x, y - 3, 0.8, opacity=0.6)
                # Två fält med takfönster
                for a, b, e, f in ((0.36, 0.47, d * 0.08, d * 0.26), (0.36, 0.47, d * 0.38, d * 0.58)):
                    q = self.roof_strip(a, b, e, f, o=4.6)
                    c.fill(q, "#8fb0bd", width=1.3)
                    c.path(self.roof_strip(a + 0.015, a + 0.05, e + 2, f - 2, o=4.8), "#dbe8ea", 0.7)
                    m = self.roof_strip((a + b) / 2, (a + b) / 2, e, f, o=4.8)[:7]
                    c.ink(m, width=1.6, color="#fbf8f0", opacity=1)
                c.shade(self.roof_strip(t0, 1, d * 0.82, d + o + 2), opacity=0.12, blur=6)
            c.ink(hull, closed=True, width=1.7, amp=0.7)
            # Gaveln
            WALLS["panel"](c, self.front(), self.front_poly())
            f = self.front()
            with c.clip(f.path(self.front_poly())):
                rim = [f.at(*self.curve(i / 24, 3)) for i in range(25)] + [f.at(*self.curve(1 - i / 24, -13)) for i in range(25)]
                c.shade(rim, opacity=0.5, blur=3)
            self._openings(c, "front")
            band = [self.P(self.curve(i / 30, 2.5)[0], -o, self.curve(i / 30, 2.5)[1]) for i in range(31)]
            ribbon(c, band, 6.5, c.f.trim)
            a, b = self.P(self.w + 4, -o, self.wall), self.P(self.w + 4, d + o, self.wall)
            ribbon(c, [a, b], 3.6, c.f.trim, shade=0.35)
        return self

    # Stommen: bågar i stället för takstolar

    def _rib(self, c: Sheet, d: float, t: float, dark: bool) -> None:
        pts = [self.curve(i / 14, 0) for i in range(15)]
        for a, b in zip(pts, pts[1:]):
            _beam(c, self.P(a[0], d, a[1]), self.P(b[0], d, b[1]), t, dark)

    def _trusses(self, c, beam, xs, ds):
        n = 5
        for i in range(n, 0, -1):
            self._rib(c, self.d * i / n, 4.2, True)
        for t in (0.12, 0.3, 0.5, 0.7, 0.88):
            x, h = self.curve(t)
            beam((x, -6, h), (x, self.d + 4, h), 4.4 if t == 0.5 else 3.4, t != 0.5)

    def _front_rafters(self, c, beam, xs):
        self._rib(c, 0, 5.6, False)

    def _battens(self, c):
        """De första plåtarna ligger på plats, längst ner till höger."""
        for i, (a, b) in enumerate(((0.86, 0.97), (0.74, 0.85), (0.86, 0.97))):
            d0 = 2 if i < 2 else self.d * 0.45
            q = self.roof_strip(a, b, d0, d0 + self.d * 0.42)
            c.fill(q, "plat", width=1.2)
            for k in (0.25, 0.5, 0.75):
                c.ink(self.roof_strip(a + (b - a) * k, a, d0, d0 + self.d * 0.42)[:7], width=0.7, opacity=0.6)


def tractor(c: Sheet, x: float, y: float, s: float = 1.0) -> None:
    """Traktorn, nästan klar: framhjulet saknas och nosen vilar på en bock. Nosen åt vänster."""
    with c.own_rng("traktor", x, y):
        p = Pen(c, x, y, s)
        gra = "#a7aeab"
        # Bakre hjulet på andra sidan
        p.ell(38, -28, 25, 26, "#4a4642", width=1.3, n=22)
        # Bocken som bär nosen
        p.stick((-54, 0), (-46, -21), 3.6, "#b9935a")
        p.stick((-36, 0), (-44, -21), 3.6, "#b9935a")
        p.fill([(-56, -21), (-34, -21), (-34, -25), (-56, -25)], "nytt_tra", width=1.0)
        # Ram och motor
        p.fill([(-56, -26), (30, -26), (30, -36), (-56, -34)], "#6b6f70", width=1.2)
        p.fill([(-46, -34), (-46, -50), (-12, -51), (-12, -34)], "#7f8584", width=1.2)
        for a in (-40, -33, -26, -19):
            p.fill([(a - 2.4, -37), (a - 2.4, -48), (a + 2.4, -48), (a + 2.4, -37)], "#5f6667", width=0.8)
        p.stick((-46, -30), (-60, -30), 3.0, JARN)
        # Huven
        p.fill([(-62, -36), (-64, -56), (-56, -66), (-10, -70), (4, -68), (6, -52), (-56, -52), (-56, -36)], gra, width=1.5)
        for b in (-41, -46, -51, -56):
            p.ink([(-62.4, b), (-57, b - 0.4)], width=1.1)
        p.flat([(-54, -63), (-12, -67.4), (-12, -64.4), (-54, -60)], "#d3dad6", 0.9)
        p.ell(-61, -60, 5.2, 6, "halmgult_ljus", width=1.2, n=14)
        # Avgasröret, ratten och sätet
        tube(p, [(-30, -68), (-30, -90), (-26, -95)], 4.2, "#4f4a46", ink=0.9)
        p.ink([(2, -66), (13, -84)], width=2.6, opacity=1)
        p.ink([(5, -82), (21, -87)], width=3.6, opacity=1)
        p.fill([(24, -64), (22, -69), (44, -70), (49, -86), (53, -85), (49, -64)], "#5e4634", width=1.2)
        # Skärmen och det stora hjulet
        p.fill([(2, -34), (6, -58), (22, -72), (42, -72), (58, -60), (62, -48), (54, -50), (40, -62), (22, -62), (12, -50), (10, -34)], gra, width=1.4)
        pts = []
        for i in range(44):
            t = i * math.tau / 44
            rr = 29 if i % 2 else 26.6
            pts.append((31 + rr * math.cos(t), -28 + rr * math.sin(t)))
        p.fill(pts, "#4a4642", width=1.4)
        p.ell(31, -28, 17.5, 17.5, "mossa_rod", width=1.2, n=22)
        for i in range(6):
            t = i * math.tau / 6
            p.dot(31 + 12 * math.cos(t), -28 + 12 * math.sin(t), 1.6)
        p.ell(31, -28, 5.4, 5.4, "#d9d2c4", width=1.0, n=12)


@prop
def tractor_wheel(p: Pen, r=16):
    """Framhjulet, rött nav, lutat mot något."""
    p.shadow(r, 3.5)
    pts = []
    for i in range(32):
        t = i * math.tau / 32
        rr = r if i % 2 else r * 0.92
        pts.append((rr * 0.94 * math.cos(t), -r + rr * math.sin(t)))
    p.fill(pts, "#4a4642", width=1.4)
    p.ell(0, -r, r * 0.56, r * 0.6, "mossa_rod", width=1.1)
    p.ell(0, -r, r * 0.17, r * 0.18, "#d9d2c4", width=0.8, n=9)


@prop
def drum(p: Pen, color="#5f7f8f", lying=False):
    """Bensinfat."""
    p.shadow(13)
    p.fill([(-11, 0), (-11.4, -15), (-11, -31), (11, -31), (11.4, -15), (11, 0)], color, width=1.3)
    for b in (-10, -21):
        p.ink([(-11.4, b), (0, b + 1.8), (11.4, b)], width=1.7)
    p.flat([(-8, -3), (-8, -28), (-5, -28), (-5, -3)], "#b9cdd4", 0.55)
    p.ell(0, -31, 11, 3.6, color, width=1.2)
    p.dot(4, -31, 1.7, opacity=1)


@prop
def ingots(p: Pen, n=3):
    """Järntackor i en trave."""
    p.shadow(n * 8, 4)
    for row in range(n):
        for i in range(n - row):
            a = (i - (n - row - 1) / 2) * 16
            b = -row * 8
            p.fill([(a - 7.6, b), (a - 5.4, b - 7.5), (a + 5.4, b - 7.5), (a + 7.6, b)], p.r.choice([JARN, "#7d8688", "#5b6365"]), width=1.1)
            p.ink([(a - 4.4, b - 6), (a + 4, b - 6)], width=1.0, color="#b9c2c1", opacity=0.8)


# --- mjölkpallen -------------------------------------------------------------------------------------


@prop
def churn(p: Pen, dent=False):
    """Mejerikannan: 50 liter, med lock och två öron."""
    p.shadow(9.5, 3)
    p.fill([(-9, 0), (-9.6, -22), (-8.6, -26), (-5.6, -31), (-5.6, -35), (5.6, -35), (5.6, -31), (8.6, -26), (9.6, -22), (9, 0)], "#b4bdbb", width=1.35)
    p.flat([(-6.8, -3), (-7.2, -22), (-4.2, -24), (-4, -3)], "#e6ecea", 0.9)
    for b in (-3.4, -21.5):
        p.ink([(-9.3, b), (0, b + 1.6), (9.3, b)], width=0.9)
    p.ell(0, -35.5, 7.4, 2.7, "#cbd3d1", width=1.1)
    p.ell(0, -38, 4.4, 1.9, "#b4bdbb", width=1.0, n=12)
    for k in (-1, 1):
        p.ink([(6 * k, -32), (11.4 * k, -31), (11 * k, -25), (8.8 * k, -24.6)], width=1.9, opacity=1)
