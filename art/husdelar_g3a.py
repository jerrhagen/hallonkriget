"""
Småsaker till husen i gruppen hem, trä och sten (G3a): löv, kaffeservis, klockan på taket, markisen,
stockar som ligger inåt bilden och annat som kitet saknar. Allt som står på marken eller ett bord är
props med foten i (x, y), som i kit/props.py.
"""
from __future__ import annotations

import math

from svglib import Point, densify, ellipse_points, wobble
from terrain.rit import group_wash, leaf

from kit.house import KX, KY, House, ribbon
from kit.props import Pen, prop
from kit.sheet import Sheet, Surface


def ground_plane(x: float, y: float):
    """P(u, d, h) för saker som inte är hus: u åt höger, d bakåt, h uppåt, samma projektion som husen."""
    return lambda u, d=0.0, h=0.0: (x + u + KX * d, y + KY * d - h)


# --- växter ------------------------------------------------------------------------

APEL = ("#4f632f", "#74883f", "#a3af60")
LIND = ("#4a6236", "#6c8a48", "#9db865")


def crown(c: Sheet, blobs: list[tuple[float, float, float, float]], colors=APEL, size: float = 8.0, dense: float = 7.0) -> None:
    """Lövverk i ruskor (x, y, rx, ry): blad som pekar utåt, ljusa uppe till vänster."""
    r = c.rng
    for x, y, rx, ry in blobs:
        c.path(wobble(ellipse_points(x + 1, y + ry * 0.12, rx * 0.86, ry * 0.84, n=14), r, True, amp=3, step=7), colors[0], 0.96)
    for x, y, rx, ry in sorted(blobs, key=lambda q: -q[1]):
        leaves = []
        for _ in range(int(rx * ry / dense)):
            a, d = r.uniform(0, math.tau), r.random() ** 0.6
            px, py = x + math.cos(a) * rx * d, y + math.sin(a) * ry * d
            sun = -(px - x) / rx * 0.6 - (py - y) / ry * 0.9 + r.uniform(-0.45, 0.45)
            out = math.atan2(py - y + ry * 0.25, px - x) + r.uniform(-0.7, 0.7)
            ln = size * r.uniform(0.75, 1.25)
            leaves.append((leaf((px, py), (px + math.cos(out) * ln, py + math.sin(out) * ln * 0.85), ln * 0.6, 0.45),
                           colors[2] if sun > 0.62 else colors[1] if sun > -0.12 else colors[0], sun))
        leaves.sort(key=lambda q: q[2] > 0.62)
        for p, color, _ in leaves:
            c.path(p, color, 0.9)
        group_wash(c, [(p, color, 0.9) for p, color, _ in leaves], wet=0.4, grain=1.3, amp=0.4)
        for p, _, sun in leaves:
            if r.random() < 0.34:
                c.ink(p[1:5] if sun > 0 else p[5:9], width=0.75, color="#2f3320", opacity=0.6, amp=0.2)


@prop
def spruce_plant(p: Pen, h=26, potted=False):
    """En liten gran som just har satts, eller en planta i lådan."""
    p.shadow(h * 0.25)
    p.stick((0, 0), (0.6, -h * 0.4), 2.0, "bark", ink=0.6)
    n = 5
    for i in range(n):
        t = i / n
        b, w = -h * (0.16 + 0.70 * t), h * 0.36 * (1 - t * 0.82)
        d = h * 0.30
        pts = [(0, b - d), (w * 0.45, b - d * 0.3), (w, b + 1.5), (w * 0.62, b - 0.6), (w * 0.3, b + 2.4), (0, b + 0.4),
               (-w * 0.35, b + 2.6), (-w * 0.6, b - 0.4), (-w, b + 1.6), (-w * 0.42, b - d * 0.3)]
        p.flat(pts, "papper", 1.0)
        p.flat(pts, p.r.choice(["gran", "#4f6e48", "#54704a"]), 0.95)
        p.flat([(-w * 0.8, b + 0.6), (-w * 0.4, b - d * 0.35), (0, b - d * 0.8), (-w * 0.2, b)], "#7f955f", 0.55)
        p.ink(pts, width=0.7, closed=True, opacity=0.75, amp=0.3)


# --- kaffe --------------------------------------------------------------------------


@prop
def coffee_pot(p: Pen, color="#b9703f"):
    """Kaffepannan: koppar på Torpet, emalj på Storgården."""
    p.shadow(9, 2.4)
    p.ink([(7, -13), (13, -15), (13, -6), (7.5, -4)], width=2.6, color="#4a3a2e", opacity=1)
    p.fill([(-7, -9), (-15, -17), (-13, -19), (-5.5, -13)], color, width=1.0)
    p.fill([(-8.5, 0), (-9, -5), (-6, -16), (6, -16), (9, -5), (8.5, 0)], color, width=1.2)
    p.flat([(-6, -4), (-4.4, -13), (-2.4, -13), (-3.4, -4)], "#fff4dc", 0.55)
    p.fill([(-6.6, -15.5), (-3, -20), (3, -20), (6.6, -15.5)], color, width=1.0)
    p.ell(0, -21, 1.8, 1.7, "#3c3029", width=0.7, n=8)


@prop
def cup(p: Pen, color="#fbf6ea", band=None, coffee=True):
    """Kopp på fat."""
    p.ell(0, 0, 6.4, 2.5, "#f7f1e2", width=0.75, n=12)
    p.fill([(-2.6, 0), (-3.8, -5.2), (3.8, -5.2), (2.6, 0)], color, width=0.8)
    if band:
        p.ink([(-3.3, -3), (3.3, -3)], width=1.2, color=band, opacity=1)
    p.ell(0, -5.2, 3.8, 1.5, "#5b3b26" if coffee else color, width=0.65, n=10)
    p.ink([(3.5, -4.4), (5.8, -4), (5, -1.8), (3, -1.6)], width=0.9)


@prop
def plate(p: Pen, kind="bullar"):
    """Ett fat med bullar, kaka eller tårta, eller tomt."""
    p.ell(0, 0, 11, 4, "#f4eede", width=0.9)
    q = p.r
    if kind == "bullar":
        for a, b in ((-6, -2), (0, -1.4), (6, -2), (-3, -5), (3, -5), (0, -8)):
            p.ell(a, b, 3.9, 2.9, q.choice(["#c98a45", "#b97838", "#d69a55"]), width=0.75, n=10)
            p.ink([(a - 2, b), (a, b - 1.3), (a + 1.6, b + 0.2)], width=0.5, amp=0.1)
    elif kind == "tarta":
        p.fill([(-8, -1), (-8, -8), (8, -8), (8, -1), (3, 0.6), (-3, 0.6)], "#f7e9c8", width=0.95)
        p.ink([(-8, -4.4), (0, -3.2), (8, -4.4)], width=1.3, color="hallon", opacity=0.9)
        p.ell(0, -8, 8, 3, "#fffaf0", width=0.9)
        for i in range(6):
            t = i * math.tau / 6
            p.ell(5 * math.cos(t), -8.6 + 1.7 * math.sin(t), 1.5, 1.4, "pelargon", width=0.45, n=7)
    elif kind == "kaka":
        p.fill([(-8, -1), (-7, -7), (7, -7), (8, -1)], "#c48a48", width=0.9)
        p.ell(0, -7, 7, 2.6, "#dba765", width=0.8)
        p.ell(0, -7, 2, 0.9, "#7d5c30", width=0.6, n=8)
    else:
        p.ink(ellipse_points(0, -0.2, 7, 2.3, n=14), width=0.5, closed=True, opacity=0.6)


@prop
def dish(p: Pen, kind="knackebrod"):
    """Maten på kafferepets bord, på sitt fat: samma sak som varans ikon, så att man ser vad det är."""
    q = p.r
    if kind == "pannkakor":
        for i in range(4):
            b = -1 - i * 2.4
            p.fill([(-8.6, b - 1.6), (-8, b), (0, b + 1.6), (8, b), (8.6, b - 1.6)], "#a8692f", width=0.7)
            p.ell(q.uniform(-0.6, 0.6), b - 1.8, 8.6, 2.6, ("#e0ac55", "#dba04a")[i % 2], width=0.7)
        p.ell(0.6, -11, 3.4, 1.5, "hallon", width=0.6, n=9)
    elif kind == "knackebrod":
        for i in range(4):
            a, b = q.uniform(-0.8, 0.8), -1.4 - i * 2.1
            p.ell(a, b, 9, 3.0, ("#c98f4c", "#b97c3c", "#d39c5a")[i % 3], width=0.75)
        p.ell(a, b, 2.2, 0.9, "#6b4a2a", width=0.6, n=9)
        for u, v in ((-5, -0.3), (5, 0.2), (-2.6, 1.6), (3, -1.6), (-3.4, -1.5)):
            p.dot(a + u, b + v, 0.5, opacity=0.7)
    elif kind == "korv":
        for i, (a, b) in enumerate(((0, -1.6), (-1, -4.4), (1.4, -7))):
            pts = [(a - 8, b + 0.4), (a - 4, b - 2.0), (a + 4, b - 2.0), (a + 8.6, b + 0.2), (a + 7, b + 2.2), (a, b + 1.6), (a - 7, b + 2.4)]
            p.fill(pts, ("#a44a33", "#b4563c", "#9c4530")[i], width=0.8)
            p.ink([(a - 4, b - 0.6), (a + 3, b - 0.8)], width=0.8, color="#dd9478", opacity=0.9)
    elif kind == "abborre":
        p.fill([(-9, -2), (-3, -6), (5, -3), (10, -6.4), (9.4, 0.4), (4, -0.8), (-3, 1.2)], "#8a9a55", width=0.85)
        p.fill([(-3, 0.8), (0, 3.0), (2.4, 0.2)], "#d0553a", width=0.55)
        p.dot(-6, -2.4, 0.8)
        for u in (-2.4, 0.6, 3.4):
            p.ink([(u, -4.6), (u, -0.6)], width=0.7, opacity=0.75)
    elif kind == "sylt":
        p.fill([(-4.4, 0), (-5, -8), (-3.6, -10), (3.6, -10), (5, -8), (4.4, 0)], "hallon", width=0.9)
        p.fill([(-5, -8.6), (-4, -12.4), (4, -12.4), (5, -8.6), (0, -9.4)], "#f1e9d6", width=0.75)
    else:                                      # saften i sin tillbringare av glas
        p.ink([(4.3, -11), (8, -10), (7, -4), (4.6, -4)], width=1.4, color="#8fa9ad", opacity=1)
        p.fill([(-4.4, 0), (-5.6, -6), (-4, -14), (4.6, -14), (5.4, -6), (4.4, 0)], "#dfe9e6", width=0.9)
        p.fill([(-4.2, -0.6), (-5.2, -6), (-4.6, -9.6), (4.8, -9.6), (5.0, -6), (4.2, -0.6)], "#c5324c", width=0.6)


@prop
def jug(p: Pen, color="#e9e2d0", flowers=True):
    """Tillbringare med ängsblommor."""
    if flowers:
        for _ in range(11):
            a, b = p.r.uniform(-9, 9), p.r.uniform(-25, -13)
            p.ink([(a * 0.2, -8), (a, b)], width=0.8, color="mossgront_mork", amp=0.2)
            p.dot(a, b, p.r.uniform(1.8, 2.7), color=p.r.choice(["prastkrage", "smorblomma", "blaklocka", "klover", "prastkrage"]), opacity=1)
    p.fill([(-3.6, 0), (-5, -5), (-3.4, -11), (4, -11), (4.8, -5), (3.6, 0)], color, width=0.9)
    p.ink([(4.3, -9), (7, -8), (6, -3.6), (4.4, -3.6)], width=1.0)


@prop
def chair(p: Pen, color=None, back=True):
    """Pinnstol. back: ryggen vänd mot betraktaren (stolen står framför bordet)."""
    col_ = color or ("#8c6d4a" if p.torpet else "vitt_tra")
    p.shadow(9, 3)
    seat = [(-9, -13), (-7, -19), (9, -19), (8, -13)]
    if not back:
        _rails(p, col_, -19)
    for a, b in ((-7.5, 0), (7, 0), (-5.5, -4), (8, -4)):
        p.stick((a, b), (a * 0.9, b - 13), 2.0, col_, ink=0.65)
    p.fill(seat, col_, width=1.0)
    p.fill([(-9, -13), (8, -13), (8, -11), (-9, -11)], col_, width=0.8)
    if back:
        _rails(p, col_, -13)


def _rails(p: Pen, color: str, b: float) -> None:
    for i in range(5):
        a = -7.4 + i * 3.6
        p.stick((a, b), (a * 1.12, b - 19), 1.5 if 0 < i < 4 else 2.2, color, ink=0.55)
    p.stick((-9.4, b - 19), (9, b - 20), 3.4, color, ink=0.8)


@prop
def stool(p: Pen, color="#a88960"):
    """Trebent pall."""
    p.shadow(8, 3)
    for a in (-5.5, 5.5, 0.5):
        p.stick((a * 1.2, 0 if a != 0.5 else 2), (a * 0.7, -11), 2.2, color, ink=0.65)
    p.ell(0, -12, 8.6, 3.4, color, width=1.0)


@prop
def stump(p: Pen, r=9, h=11):
    """Avsågad kubbe att sitta på."""
    p.shadow(r * 1.2, 3.4)
    p.fill([(-r - 1, 0), (-r, -h), (r, -h), (r + 1, 0), (r * 0.3, 2), (-r * 0.4, 2)], "bark", width=1.1)
    for u in (-0.5, 0.1, 0.6):
        p.ink([(u * r, -h + 2), (u * r + 0.6, 0)], width=0.6, opacity=0.6)
    p.ell(0, -h, r, r * 0.42, "kluven_ved", width=1.0)
    p.ink(ellipse_points(0, -h, r * 0.55, r * 0.22, n=10), width=0.5, closed=True, opacity=0.6)


# --- trä och sten -------------------------------------------------------------------------


def deep_logs(c: Sheet, x: float, y: float, rows: tuple[int, ...], r: float, length: float, seed: str = "stockar", lager: str | None = None) -> None:
    """
    Grova stockar som ligger inåt bilden med sågsnittet mot betraktaren. rows är antalet per varv,
    nerifrån; (x, y) är marken under den vänstra stocken. lager: varje stock är en vara i det lagret, underst först.
    """
    with c.own_rng(seed, x, y):
        q = c.rng
        w = rows[0] * r * 2
        if not lager:
            c.glaze([(x - r, y - 2), (x + w - r + 8, y - 2), (x + w + 12 + KX * length, y - 0.6 * length), (x + w + 14, y + 4), (x - r, y + 4)],
                    "skugga", opacity=0.42, blur=3)
        for row, n, i in [(row, n, i) for row, n in enumerate(rows) for i in range(n)]:
            with c.vara(lager and "timmer", lager, sum(rows[:row]) + i + 1):
                if lager and row == 0:
                    u = x + i * r * 2.02
                    c.glaze([(u - r, y - 2), (u + r + 6, y - 2), (u + r + 10 + KX * length, y - 0.6 * length), (u + r + 10, y + 3), (u - r, y + 3)], "skugga", opacity=0.42, blur=3)
                cx = x + i * r * 2.02 + (rows[0] - n) * r + q.uniform(-1, 1)
                cy = y - r - row * r * 1.72
                rr, ln = r * q.uniform(0.9, 1.06), length * q.uniform(0.86, 1.08)
                dx, dy = KX * ln, KY * ln
                body = [(cx - rr, cy + rr * 0.1), (cx - rr * 0.8, cy - rr * 0.6), (cx - rr * 0.8 + dx, cy - rr * 0.6 + dy), (cx + dx, cy - rr + dy),
                        (cx + rr + dx, cy + dy), (cx + rr, cy + rr * 0.25), (cx, cy + rr * 0.9)]
                c.fill(densify(body, True, 8), q.choice(["bark", "#7d6249", "#80705d"]), width=1.2)
                for _ in range(5):
                    a, t = q.uniform(-0.6, 0.8) * rr, q.uniform(0.1, 0.7)
                    c.ink([(cx + a + dx * t, cy - rr * 0.45 + dy * t), (cx + a + dx * (t + 0.18), cy - rr * 0.45 + dy * (t + 0.18))],
                          width=0.6, amp=0.4, opacity=0.6)
                c.fill(ellipse_points(cx, cy, rr, rr * 0.96, n=16), q.choice(["kluven_ved", "#dcb67a", "#eed3a2"]), width=1.35)
                for k in (0.68, 0.4, 0.16):
                    c.ink(ellipse_points(cx + 0.4, cy + 0.3, rr * k, rr * k * 0.95, n=12), width=0.5, closed=True, opacity=0.55, amp=0.4)
                a = q.uniform(0, 6)
                c.ink([(cx, cy), (cx + rr * 0.8 * math.cos(a), cy + rr * 0.8 * math.sin(a))], width=0.7, opacity=0.6, amp=0.3)


@prop
def boulder(p: Pen, r=16, moss=False):
    """Stenblock, stort nog att en karl inte rår på det ensam."""
    q = p.r
    p.shadow(r * 1.05, r * 0.32)
    pts = [(-r, -r * 0.3), (-r * 0.92, -r * 0.95), (-r * 0.45, -r * 1.42), (r * 0.2, -r * 1.5), (r * 0.78, -r * 1.12), (r, -r * 0.5), (r * 0.72, 0), (-r * 0.1, r * 0.08), (-r * 0.75, 0)]
    pts = [(a + q.uniform(-1, 1) * r * 0.07, b + q.uniform(-1, 1) * r * 0.07) for a, b in pts]
    p.fill(pts, q.choice(["granit", "#a8a198", "#b0a99f"]), width=1.35, dark="granit_mork")
    p.flat([(-r * 0.8, -r * 0.85), (-r * 0.4, -r * 1.3), (r * 0.15, -r * 1.38), (-r * 0.1, -r * 1.0)], "#e0dacd", 0.6)
    p.ink([(-r * 0.5, -r * 1.3), (-r * 0.12, -r * 0.95), (-r * 0.2, -r * 0.4)], width=0.7, opacity=0.6)
    p.ink([(-r * 0.12, -r * 0.95), (r * 0.55, -r * 1.05)], width=0.7, opacity=0.6)
    for _ in range(int(r * 0.7)):
        p.dot(q.uniform(-r * 0.7, r * 0.7), -q.uniform(0.15, 1.2) * r, q.uniform(0.5, 1.1), color=q.choice(["granit_mork", "#d8d2c6"]), opacity=0.7)
    if moss:
        p.flat(ellipse_points(-r * 0.3, -r * 1.25, r * 0.4, r * 0.2, n=9, rot=-0.3), "mossgront", 0.75)


def bell_turret(c: Sheet, x: float, y: float, w: float = 24, h: float = 30, roof: str | None = None) -> None:
    """Klockstapeln på taket: en liten huv på nocken med vällingklockan synlig. (x, y) är nocken under mitten."""
    with c.own_rng("klocka", round(x), round(y)):
        trim = c.f.trim if c.torpet else "#fbf8f0"
        sx, sy = KX * w * 0.8, KY * w * 0.52
        x0, y0 = x - w / 2, y + 8
        c.shade([(x0 + w, y0 - 2), (x0 + w + 16, y0 - 6), (x0 + w + 20, y0 + 7), (x0 + 6, y0 + 9)], opacity=0.45, blur=2.5)
        side = [(x0 + w, y0), (x0 + w + sx, y0 + sy), (x0 + w + sx, y0 + sy - h - 6), (x0 + w, y0 - h - 6)]
        front = [(x0, y0), (x0 + w, y0), (x0 + w, y0 - h - 6), (x0, y0 - h - 6)]
        c.fill(densify(side, True, 8), c.f.paint_dark, width=1.1)
        c.fill(densify(front, True, 8), c.f.paint, width=1.3)
        hole = [(x0 + 4, y0 - 9), (x0 + w - 4, y0 - 9), (x0 + w - 4, y0 - h * 0.82), (x0 + w * 0.5, y0 - h - 2), (x0 + 4, y0 - h * 0.82)]
        c.path(hole, "morker", 1.0)
        c.ink(hole, closed=True, width=1.0)
        # Själva klockan ringer när någon lärs upp
        bx, by = x0 + w / 2, y0 - h * 0.86
        with c.part("klocka", (bx, by), "pendel", "arbete", grader=16, takt=1.1):
            c.fill([(bx - 2, by), (bx - 3.6, by + 5), (bx - 4.6, by + 9.5), (bx - 7, by + 13), (bx + 7, by + 13), (bx + 4.6, by + 9.5), (bx + 3.6, by + 5), (bx + 2, by)],
                   "#d9a53c", width=1.0, dark="#9a6c22")
            c.dot(bx + 0.6, by + 15, 1.8, color="#7a5520", opacity=1)
        ribbon(c, [(x0 - 1, y0 - 7), (x0 + w + 1, y0 - 7)], 3.2, trim, ink=0.8)
        for u in (x0 + 1.5, x0 + w - 1.5):
            ribbon(c, [(u, y0), (u, y0 - h - 5)], 3.4, trim, ink=0.8)
        # Huven: fyra fall och en spira
        o, t = 5, y0 - h - 6
        top = (x0 + w / 2 + sx / 2, t - 19 + sy / 2)
        rc = roof or ("tegel" if c.torpet else "skiffer")
        c.fill([(x0 + w + o, t + 2), (x0 + w + sx + o, t + sy + 1), top], rc, width=1.1, dark="#5a4a45")
        c.shade([(x0 + w + o, t + 2), (x0 + w + sx + o, t + sy + 1), top], opacity=0.35, blur=1)
        c.fill([(x0 - o, t + 2), (x0 + w + o, t + 2), top], rc, width=1.3)
        for k in (0.35, 0.68):
            c.ink([(x0 - o + (top[0] - x0 + o) * k, t + 2 + (top[1] - t - 2) * k), (x0 + w + o + (top[0] - x0 - w - o) * k, t + 2 + (top[1] - t - 2) * k)],
                  width=0.8, opacity=0.6)
        c.line(top, (top[0] + 0.5, top[1] - 11), width=1.6)
        c.fill(ellipse_points(top[0] + 0.5, top[1] - 12, 2.7, 2.7, n=10), "#b98a3a", width=1.0)


def awning(c: Sheet, s: Surface, u0: float, u1: float, v: float, out: float = 20, drop: float = 15, color: str = "mossa_rod") -> None:
    """Randig markis av tyg från (u0..u1, v) på väggen, ut mot betraktaren."""
    with c.own_rng("markis", u0, v):
        fwd = lambda u, vv, d: (s.at(u, vv)[0] - KX * d, s.at(u, vv)[1] - KY * d)  # noqa: E731
        c.shade([s.at(u0, v - 2), s.at(u1, v - 2), s.at(u1 + 3, v - 30), s.at(u0 + 5, v - 30)], opacity=0.5, blur=3)
        n = max(5, round((u1 - u0) / 10))
        for i in range(n):
            a, b = u0 + (u1 - u0) * i / n, u0 + (u1 - u0) * (i + 1) / n
            sag = 1.2 * math.sin(math.pi * (i + 0.5) / n) * (1 + c.f.wear)
            e0, e1 = fwd(a - 1, v - drop - sag, out), fwd(b - 1, v - drop - sag, out)
            col_ = color if i % 2 == 0 else "#f6eeda"
            c.fill([s.at(a, v), s.at(b, v), e1, e0], col_, width=0.7)
            m = ((e0[0] + e1[0]) / 2, (e0[1] + e1[1]) / 2 + 9)
            c.fill([e0, e1, (e1[0], e1[1] + 5), (e1[0] - 1.5, e1[1] + 7.5), m, (e0[0] + 1.5, e0[1] + 7.5), (e0[0], e0[1] + 5)], col_, width=0.75)
        end = [s.at(u1, v), fwd(u1 - 1, v - drop, out), (fwd(u1 - 1, v - drop, out)[0], fwd(u1 - 1, v - drop, out)[1] + 5)]
        c.ink([s.at(u0, v), s.at(u1, v)], width=1.5)
        c.ink(end, width=1.2)
        c.ink([s.at(u0, v), fwd(u0 - 1, v - drop, out)], width=1.2)


# --- hushållet -----------------------------------------------------------------------------


@prop
def yoke(p: Pen, w=46):
    """Vattenok lutat mot något: böjt trä med krokar."""
    pts = [(-w / 2 + w * i / 8, -4.0 * math.sin(math.pi * i / 8)) for i in range(9)]
    ribbon(p.c, p.m(pts), 4.2 * p.s, "#b08a5a", ink=0.95)
    for a in (-w / 2 + 2, w / 2 - 2):
        p.ink([(a, 0), (a, 8), (a + 2.4, 10), (a + 3, 7)], width=1.0)


@prop
def chain(p: Pen, pts=(), size=2.6):
    """Kedja som ligger på marken längs punkterna, i sakens egna mått."""
    line = densify(list(pts), False, size * 1.75)
    for i, (a, b) in enumerate(line):
        p.ink(ellipse_points(a, b, size, size * (0.62 if i % 2 else 0.3), n=9, rot=0.2 * (i % 3 - 1)), width=1.25, closed=True, color="#4a5154", opacity=1, amp=0.1)


def gable_front(c: Sheet, host: House, u: float, w: float, rise: float, roof="tegel", openings=(), seed="frontespis", proud: float = 3.0) -> House:
    """
    Frontespis: en gavel mitt på långsidan som växer upp ur fasaden och skär in i takfallet. Ritas efter
    huset och klipps längs vinkelrännorna, där de två taken möts.
    """
    e = host.wall
    depth = rise / (host.rise / (host.d / 2)) + proud
    g = House(x=host.x + u - w / 2 - KX * proud, y=host.y - KY * proud, w=w, d=depth, wall=e, rise=rise, form="gavel", roof=roof, base=0,
              overhang=6, shadow=False, openings=list(openings), seed=seed, lean=host.lean)
    g._bind(c)
    if c.frame:
        for a, b in (((0, 0, e), (w / 2, 0, e + rise)), ((w, 0, e), (w / 2, 0, e + rise)), ((w / 2, 0, e + rise), (w / 2, depth, e + rise)),
                     ((0, 0, e), (w / 2, depth, e + rise)), ((w, 0, e), (w / 2, depth, e + rise)), ((0, 0, 0), (0, 0, e)), ((w, 0, 0), (w, 0, e)), ((-3, 0, e), (w + 3, 0, e))):
            ribbon(c, [g.P(*a), g.P(*b)], 5.0, "nytt_tra", ink=1.05)
        return g
    o = g.overhang
    drop = o * rise / (w / 2)
    poly = [g.P(-2, 0, 0), g.P(w + 2, 0, 0), g.P(w + 2, 0, e - drop - 6), g.P(w + o + 3, -o, e - drop - 5), g.P(w + o + 5, 0, e - drop + 9),
            g.P(w / 2 + 3, depth + 2, e + rise + 5), g.P(w / 2 - 4, depth + 2, e + rise + 5), g.P(-o - 5, 0, e - drop + 9), g.P(-o - 5, -o, e - drop - 9),
            g.P(-2, 0, e - drop - 9)]
    # Nockspetsen sticker ut framför fasaden
    c.shade([g.P(w + o, 0, e - drop + 4), g.P(w + o + 16, 0, e - drop + 6), g.P(w / 2 + 12, depth, e + rise), g.P(w / 2, depth, e + rise)], opacity=0.4, blur=3)
    with c.clip(densify(poly, True, 6)):
        g.draw(c)
    return g


def plane(c: Sheet, pts: list[Point], color: str, width: float = 1.1, wet: float = 0.6, blots: tuple[str, ...] = ()) -> None:
    """En större slät yta i akvarell med bläckkant: bordsskivor, golv och dukar. (fill är för små saker.)"""
    c.patch_color(pts, color, wet=wet, offset=0.4, blots=blots, n=3)
    c.ink(pts, closed=True, width=width, amp=0.6)


def tiny_door(c: Sheet, s: Surface, u: float, v: float = 0, w: float = 13, h: float = 21, color: str = "gron_farg") -> None:
    """Pysslingarnas egen dörr nere vid golvet, med ett trappsteg av en vedklabb."""
    with c.own_rng("pysslingdorr", u, v):
        c.fill(s.path([(u - w / 2 - 2.4, v), (u + w / 2 + 2.4, v), (u + w / 2 + 2.2, v + h + 2.6), (u - w / 2 - 2.6, v + h + 3)], step=6), c.f.trim, width=1.0)
        q = s.path([(u - w / 2, v), (u + w / 2, v), (u + w / 2, v + h), (u - w / 2, v + h)], step=6)
        c.fill(q, color, width=1.05)
        for t in (-0.17, 0.17):
            c.ink(s.line((u + w * t, v), (u + w * t, v + h)), width=0.55, opacity=0.6)
        x, y = s.at(u + w * 0.3, v + h * 0.45)
        c.dot(x, y, 1.1, opacity=0.95)
        x, y = s.at(u, v)
        c.fill([(x - w * 0.55, y - 0.5), (x + w * 0.55, y - 0.5), (x + w * 0.6, y + 3.4), (x - w * 0.6, y + 3.4)], "kluven_ved", width=0.85)
