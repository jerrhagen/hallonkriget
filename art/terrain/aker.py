"""
Åkerns steg: plöjd, sådd, växande, mogen säd, mogen potatis och stubb.

plojd, sadd och stubb ligger platt och är en ruta breda. vaxande, sad, potatis_liten och potatis är
rader som vyn ställer i djupled, tre per ruta (ROWS), så att den som går i åkern går mellan raderna.
Jorden under ritas av markens shader.
"""
from __future__ import annotations

import math

from terrain.rit import Canvas, Sheet, blade, ellipse_points, flat, group_wash, leaf, stroke

TILE = 128
ROWS = 3
OVER = 14  # hur långt en rad sticker ut över rutans sidor, så att raderna växer ihop


def _fara(c: Canvas, x0: float, x1: float, y: float) -> None:
    """En plogfåra: skugga i botten och ljus kam, med lösa kokor."""
    pts = [(x0 + (x1 - x0) * k / 6, y + (0 if k in (0, 6) else c.rng.uniform(-1.6, 1.6))) for k in range(7)]
    kam = [(x, yy - 7) for x, yy in pts]
    flat(c, pts + [(x, yy + 5) for x, yy in pts[::-1]], "#5d4129", 0.55)
    group_wash(c, [(kam + [(x, yy - 1) for x, yy in pts[::-1]], "#c09a69", 0.55)], wet=0.8, grain=1.5, amp=0.8)
    for _ in range(9):
        x, r0 = c.rng.uniform(x0 + 3, x1 - 3), c.rng.uniform(1.6, 3.8)
        p = ellipse_points(x, y - c.rng.uniform(-3, 8), r0, r0 * 0.7, n=8)
        flat(c, p, c.rng.choice(["#8d6844", "#b08a5b", "#73532f"]), 0.95)
        if r0 > 2.4:
            c.ink(p[1:6], width=0.6, opacity=0.6, amp=0.2)
    for _ in range(3):
        a = c.rng.uniform(x0 + 4, x1 - 30)
        c.ink([(a, y + 1), (a + 12, y + 2), (a + c.rng.uniform(18, 28), y + 1)], width=0.9, color="#4a3422", opacity=0.55, amp=0.5)


def _sad(c: Canvas, w: float, foot: float, h: float, ripe: bool) -> None:
    """En rad säd. Mogen säd har tunga ax som böjer sig åt samma håll, som om det blåste lite."""
    r = c.rng
    cols = ["#d3b45a", "#c4a04a", "#e2c876", "#b8923f"] if ripe else ["#8ea04c", "#7b9040", "#a5b260", "#6b8038"]
    n = int(w / 1.9)
    botten = [(12, foot + 1), (w - 12, foot + 1), (w - 16, foot - h * .36), (w * .7, foot - h * .44), (w * .3, foot - h * .38), (16, foot - h * .42)]
    c.glaze(botten, "#8f6f34" if ripe else "#5d7033", opacity=0.6, blur=2.5)
    for i in range(n):
        x = 3 + (w - 8) * (i + r.random()) / n
        # Raden glesnar mot ändarna, där den möter nästa ruta eller åkerkanten.
        ut = min(x, w - 5 - x) / (OVER * 1.6)
        if ut < 1 and r.random() > ut * 0.8 + 0.12:
            continue
        ln = h * r.uniform(0.74, 1.0) * (1 if ut >= 1 else 0.72 + 0.28 * ut)
        lean = r.uniform(1, 7) if ripe else r.uniform(-4, 5)
        color = r.choice(cols)
        y = foot + r.uniform(-3, 3)
        blade(c, x, y, ln, lean, 1.7, color, 0.95)
        if ripe:
            tip = (x + lean, y - ln)
            end = (tip[0] + r.uniform(3, 6), tip[1] + r.uniform(1, 5))
            flat(c, leaf((tip[0] - 1, tip[1] + 6), end, 3.8, 0.5), r.choice(["#e4c878", "#d2ad52", "#c39a42"]), 1.0)
            if r.random() < 0.4:
                c.ink([(tip[0] - 1, tip[1] + 6), (tip[0] + 1.5, tip[1] + 1), end], width=0.6, color="#6e4f22", opacity=0.7, amp=0.1)
            if r.random() < 0.3:
                stroke(c, [end, (end[0] + 5, end[1] - 1)], 0.4, "#c9a85a", 0.8, amp=0.1)
    for _ in range(int(w / 12)):
        x = r.uniform(6, w - 6)
        c.ink([(x, foot + 2), (x + r.uniform(-1, 2), foot - h * r.uniform(0.3, 0.55))], width=0.9, color="#5a4120" if ripe else "#3f4f24", opacity=0.55, amp=0.4)


def _potatis(c: Canvas, w: float, foot: float, h: float, n: int, ripe: bool) -> None:
    """En kupad rad med potatisblast. Den mogna har vita och lila blommor och knölar som tittar upp."""
    r = c.rng
    kam = [(2, foot + 5), (6, foot - 5), (w * 0.3, foot - 8), (w * 0.7, foot - 7), (w - 6, foot - 5), (w - 2, foot + 5)]
    flat(c, kam, "#7a5836", 0.9)
    group_wash(c, [(kam, "#94703f", 0.8)], wet=0.8, amp=1.2)
    for i in range(n):
        x = 12 + (w - 24) * (i + 0.5) / n + r.uniform(-3, 3)
        top = h * r.uniform(0.8, 1.0)
        c.glaze(ellipse_points(x, foot - top * 0.35, top * 0.45, top * 0.32, n=10), "#3e4f26", opacity=0.7, blur=2.5)
        items = []
        for _ in range(int(top * 1.15)):
            a = -math.pi / 2 + r.uniform(-1.5, 1.5)
            d = r.uniform(0.15, 0.85) * top
            px, py = x + math.cos(a) * d * 0.7, foot - 2 + math.sin(a) * d * 0.8
            b = (px + math.cos(a) * 6 + r.uniform(-1, 1), py + math.sin(a) * 4 + r.uniform(0, 3))
            sun = (x - px) / top + (foot - py) / top
            items.append((leaf((px, py), b, 4.4, 0.45), "#93a454" if sun > 0.75 else "#6f8640" if sun > 0.3 else "#506530", py))
        items.sort(key=lambda q: q[2])
        for p, color, _ in items:
            flat(c, p, color, 0.96)
            if r.random() < 0.35:
                c.ink(p[1:5], width=0.6, color="#2f3320", opacity=0.6, amp=0.15)
        if ripe:
            for _ in range(3):
                fx, fy = x + r.uniform(-0.45, 0.45) * top, foot - top * r.uniform(0.6, 0.95)
                for k in range(5):
                    a = k * 1.257
                    c.dot(fx + math.cos(a) * 1.5, fy + math.sin(a) * 1.2, 1.15, color=r.choice(["#fbf6ea", "#fbf6ea", "#c9b6d8"]), opacity=1)
                c.dot(fx, fy, 0.8, color="#f0c93a")
    if ripe:
        for _ in range(n):
            x, y, r0 = r.uniform(12, w - 12), foot + r.uniform(0, 4), r.uniform(2.8, 4.2)
            p = ellipse_points(x, y, r0 * 1.25, r0 * 0.85, n=9, rot=r.uniform(-0.5, 0.5))
            flat(c, p, "#d8b77d")
            c.ink(p, closed=True, width=0.7, opacity=0.8, amp=0.2)


def sheet() -> Sheet:
    s = Sheet(1400)
    for v in range(2):
        for kind in ("plojd", "sadd", "stubb"):
            c = s.new(f"aker_{kind}_{v}", TILE + 2 * OVER, TILE + 12, (TILE / 2 + OVER, TILE + 6), seed=9400 + v * 10 + len(kind))
            for k in range(6):
                y = 6 + (k + 0.62) * TILE / 6
                _fara(c, c.rng.uniform(3, 15), TILE + 2 * OVER - c.rng.uniform(3, 15), y)
                if kind == "sadd":
                    for i in range(13):
                        x = 12 + i * 10.6 + c.rng.uniform(-2, 2)
                        if c.rng.random() < 0.85:
                            for lean in (-2.4, 2.4):
                                blade(c, x, y - 5, c.rng.uniform(4.5, 7.5), lean, 1.5, c.rng.choice(["#8ea04c", "#a5b260"]), 1.0)
                if kind == "stubb":
                    for i in range(26):
                        x = 8 + i * 5.4 + c.rng.uniform(-1.6, 1.6)
                        blade(c, x, y - 2, c.rng.uniform(5, 9), c.rng.uniform(-1.5, 1.5), 1.6, c.rng.choice(["#d9c07a", "#c4a65c", "#b8954a"]), 1.0)
    w = TILE + 2 * OVER
    for v in range(3):
        c = s.new(f"aker_vaxande_{v}", w, 46, (w / 2, 40), seed=9450 + v)
        _sad(c, w, 38, 27, False)
        c = s.new(f"aker_sad_{v}", w, 74, (w / 2, 68), seed=9460 + v)
        _sad(c, w, 66, 54, True)
        c = s.new(f"aker_potatis_liten_{v}", w, 40, (w / 2, 32), seed=9470 + v)
        _potatis(c, w, 30, 17, 6, False)
        c = s.new(f"aker_potatis_{v}", w, 54, (w / 2, 44), seed=9480 + v)
        _potatis(c, w, 42, 32, 5, True)
    return s
