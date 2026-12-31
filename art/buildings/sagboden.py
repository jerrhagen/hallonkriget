"""Sågboden, 2×2: ett öppet sågskjul med den stora klingan, sågspån i drivor och en stock halvvägs igenom när någon sågar."""
import math

from kit import *

ONLY_2X = True


@props.prop
def blade(p, r=24):
    """Cirkelklingan, stående, med tänder runt om."""
    n = 26
    pts = []
    for i in range(n):
        t = math.tau * i / n
        pts += [(r * math.cos(t), r * math.sin(t)), ((r - 3.6) * math.cos(t + 0.13), (r - 3.6) * math.sin(t + 0.13))]
    p.c.path(p.m(pts), "papper")
    p.c.path(p.m(pts), "#aeb8b7", 0.95)
    p.flat([(-r * 0.2, -r * 0.86), (r * 0.35, -r * 0.8), (r * 0.1, -r * 0.1), (-r * 0.05, -r * 0.1)], "#eef2f0", 0.75)
    p.flat([(-r * 0.85, r * 0.1), (-r * 0.6, r * 0.55), (-r * 0.05, r * 0.1)], "#7f8a8a", 0.4)
    p.ink(pts, width=1.15, closed=True, amp=0.15)
    p.ink(ellipse_points(0, 0, r * 0.62, r * 0.62, n=18), width=0.5, closed=True, opacity=0.5)
    p.ell(0, 0, 4.6, 4.6, "#5a5f5f", width=1.0, n=10)


@props.prop
def sawdust(p, w=54, h=17):
    """En driva sågspån."""
    p.shadow(w * 0.55, 5)
    q = p.r
    pts = [(-w / 2, 1), (-w * 0.36, -h * 0.42), (-w * 0.12, -h * 0.95), (w * 0.1, -h), (w * 0.3, -h * 0.5), (w / 2, 1), (w * 0.2, 4), (-w * 0.2, 4)]
    p.flat(pts, "#ecd3a0", 1.0)
    p.c.wash(p.m(pts), "#e3c184", wet=0.9, grain=1.7, solid=False)
    p.ink(pts[:6], width=1.0, amp=1.0, opacity=0.75)
    for _ in range(int(w * 1.5)):
        a = q.uniform(-w * 0.58, w * 0.58)
        b = -h * q.uniform(-0.25, 0.85) * max(0, 1 - abs(a) / (w * 0.5))
        p.dot(a, b + q.uniform(0, 3), q.uniform(0.5, 1.2), color=q.choice(["#b98d55", "#f8e8c4", "#a87a45"]), opacity=0.8)


@props.prop
def stickered(p, w=60, rows=5):
    """Nysågade bräder på tork: varv för varv med ströläkt emellan, ändarna utåt. Varje varv är en vara i utlagret."""
    p.shadow(w * 0.56, 6)
    q = p.r
    d = 13
    for u in (-w * 0.32, w * 0.34):
        p.fill([(u - 5, 2), (u - 5, -4), (u + 6, -4), (u + 6, 2)], "bark", width=0.9)
    v = -4.0
    for i in range(rows):
        a, b = -w / 2 + q.uniform(-2, 2), w / 2 + q.uniform(-2, 2)
        with p.c.vara("brador", "ut", i + 1):
            if i:
                p.flat([(a + 2, v), (b - 1, v), (b - 1, v - 2.6), (a + 2, v - 2.6)], "morker", 0.85)
                for u in (-w * 0.36, 0, w * 0.36):
                    p.fill([(u - 2, v), (u + 2.4, v), (u + 2.4, v - 2.8), (u - 2, v - 2.8)], "#c79a63", width=0.7)
                v -= 2.8
            p.fill([(b, v), (b + d * 0.8, v - d), (b + d * 0.8, v - d - 4.4), (b, v - 4.4)], "nytt_tra_mork", width=0.8)
            p.fill([(a, v), (b, v), (b, v - 4.4), (a, v - 4.4)], q.choice(["nytt_tra", "#e8c994", "#d3a968"]), width=1.0)
            p.ink([(a + 6, v - 2), (a + q.uniform(18, 40), v - 2.4)], width=0.45, opacity=0.5)
            v -= 4.4
            n = 4
            for k in range(n):
                e, f = k / n, (k + 1) / n - 0.03
                p.fill([(a + d * 0.8 * e, v - d * e), (b + d * 0.8 * e, v - d * e), (b + d * 0.8 * f, v - d * f), (a + d * 0.8 * f, v - d * f)], q.choice(["nytt_tra", "#eed3a2", "#dcb67a"]), width=0.9)


def _mill(c, s, u0, u1, v0, v1):
    """Sågbänken: rullbordet, klingan och stocken som är sågad till hälften."""
    y = s.at(u0, v0)[1] - 7
    a, b = s.at(u0, 0)[0], s.at(u1, 0)[0]
    # Bakväggen: glesa plankor, remhjul och drivrem
    for i in range(9):
        x = a + (b - a) * (i + 0.5) / 9
        c.path([(x - 6.5, y + 8), (x + 6.5, y + 8), (x + 5.8, y - 80), (x - 7, y - 80)], "#5d5044", 0.55)
    c.shade([(a, y - 30), (b, y - 30), (b, y + 8), (a, y + 8)], opacity=0.25, blur=5)
    wx, wy = b - 22, y - 32
    c.ink([(a + (b - a) * 0.45, y - 16), (wx, wy + 13)], width=2.2, color="#8a6a4c", opacity=1)
    c.ink([(a + (b - a) * 0.45, y - 25), (wx, wy - 13)], width=2.2, color="#8a6a4c", opacity=1)
    with c.part("remhjul", (wx, wy), "snurr", "arbete", varv=1.2):
        props.wheel(c, wx, wy + 14, s=1.08)


def draw(faction: str, frame: bool):
    c = Sheet(2, 2, over=40, seed=871, faction=faction, frame=frame)
    b = c.height
    y = b - 74
    c.ground(130, y + 24, 122, 46)
    x, w = 54, 152
    shed = House(x=x, y=y, w=w, d=70, wall=84, rise=44, form="langsida", walls="panel",
                 roof={"torpet": "papp", "storgarden": "plat"}, base=4, overhang=9, lean=0.02,
                 openings=[Gate(58, 98, 62, leaves=0, inside=_mill), Door(133, w=24, h=50),
                           Window(36, 34, 34, 24, panes=(2, 2), wall="side")])
    shed.render(c)
    if frame:
        site_clutter(c)
        ribbon(c, [(22, y - 19), (168, y - 21)], 6.4, "nytt_tra", ink=1.2)          # klingan kommer sist, när väggarna står
        return c
    # Bänken står i öppningen och sticker ut till vänster, så att stocken kan rullas in utifrån
    ty = y - 20
    wood = "#a08f74" if c.torpet else "#c9a878"
    bx = 106
    with c.pa(shed.front()):
        c.i_hus().sten.append(((14, y + 7), (38, y + 7), "fram"))
        for u in (22, 62, 150):
            ribbon(c, [(u - 3, y + 7), (u, ty)], 4.6, wood, ink=1.0)
            ribbon(c, [(u + 11, y + 4), (u + 8, ty)], 4.0, wood, ink=0.9)
        c.shade([(20, y + 4), (160, y + 4), (164, y + 12), (22, y + 12)], opacity=0.4, blur=3)
        ribbon(c, [(12, ty + 1), (168, ty - 1)], 6.4, wood, ink=1.2)
        with c.part("klinga", (bx, ty - 8), "snurr", "arbete", varv=0.5):
            blade(c, bx, ty - 8, r=27)
        c.kalla("span", (bx + 6, ty - 6))
        # Stocken: rund med bark till vänster om klingan, två skivor till höger
        ly, r = ty - 13, 11.5
        log = [(16, ly - r), (bx - 4, ly - r - 1), (bx - 4, ly + r - 1), (16, ly + r)]
        # Stocken skjuts sakta mot klingan och tas om. Den ligger där medan någon sågar
        with c.vara("brador", "arbete"), c.part("stock", (16, ly), "skjut", "arbete", dx=9, takt=6.0):
            c.fill(log, "bark", width=1.4)
            with c.own_rng("bark"):
                for _ in range(16):
                    u, v = c.rng.uniform(26, bx - 26), c.rng.uniform(-r * 0.75, r * 0.75)
                    c.ink([(u, ly + v), (u + c.rng.uniform(7, 18), ly + v + c.rng.uniform(-1, 1))], width=0.65, opacity=0.6)
            c.fill([(26, ly - r + 0.5), (bx - 5, ly - r - 0.5), (bx - 5, ly - r + 5), (26, ly - r + 5)], "kluven_ved", width=0.9)
            c.fill(ellipse_points(16, ly, r * 0.62, r, n=16), "kluven_ved", width=1.35)
            for k in (0.66, 0.36):
                c.ink(ellipse_points(16, ly, r * 0.62 * k, r * k, n=11), width=0.5, closed=True, opacity=0.6)
        for i, cc in enumerate(("#d3a968", "nytt_tra", "#e8c994")):
            v = ly + 8 - i * 7
            with c.vara("brador", "arbete"):
                c.fill([(bx + 6, v + 3), (164 - i * 5, v + 3), (164 - i * 5, v - 3), (bx + 6, v - 3)], cc, width=1.0)
    # Spånet sprutar ner under klingan
    sawdust(c, 118, y + 17, w=62, h=21)
    props.tool(c, 82, y + 20, kind="spade_ner", h=42, lean=-5, s=0.9)
    # Timret som har kommit och bräderna som är sågade
    props.logs(c, 54, b - 12, w=76, rows=3, r=6.6, lager="in")
    stickered(c, 223, b - 22, w=37, rows=5)
    if c.torpet:
        props.patch(c, shed.slopes()[1][1], 112, 36, 27, 19, "rost", 0.12)
        props.patch(c, shed.slopes()[1][1], 44, 24, 24, 16, "gratt_tra", -0.08)
        props.weeds(c, 66, y + 6, n=4, h=9)
        props.ladder(c, 30, y + 10, h=30, w=9, lean=4)       # pysslingarna når inte upp annars
    return c


def build() -> dict[str, str]:
    return variants("sagboden", draw)
