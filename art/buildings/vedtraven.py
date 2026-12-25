"""Vedtraven, 1×1: ett runt torn av ved med brädgolv och bröstvärn, där vedkastaren står. Stegen är bärarens väg."""
import math

from kit import *

ONLY_2X = True

CX, RX, RY = 64, 45, 19         # tornets mitt och golvets halvaxlar
TOP = 0.86                      # hur mycket smalare det är upptill


def _drum(c, x, y, h, ragged):
    """Tornets rundade sida: vedändar i varv, mindre och mörkare mot kanterna."""
    r = c.rng
    p = props.Pen(c, 0, 0)

    def at(a, v):               # a = -1..1 runt framsidan, v = 0..1 uppåt
        k = 1 - (1 - TOP) * v
        t = a * math.pi / 2
        return x + RX * k * math.sin(t), y + RY * k * math.cos(t) - RY * 0.5 - h * v

    face = [at(-1 + 2 * i / 20, 0) for i in range(21)] + [at(1 - 2 * i / 20, 1) for i in range(21)]
    c.path(face, "morker", 1.0)
    rows = round(h / 7.4)
    for j in range(rows):
        v = (j + 0.5) / rows
        n = 15
        for i in range(n):
            a = -0.95 + 1.9 * (i + (0.5 if j % 2 else 0)) / (n - 0.5)
            if abs(a) > 0.97:
                continue
            px, py = at(a, v)
            sq = max(0.34, math.cos(a * math.pi / 2))
            rr = 4.55 * r.uniform(0.9, 1.12)
            if ragged and r.random() < 0.05:
                continue
            _end(c, p, px, py, rr * sq, rr)
    c.shade([at(0.32, 0), at(1, 0), at(1, 1), at(0.52, 1)], opacity=0.42, blur=5)
    c.shade([at(-1, 0), at(-0.8, 0), at(-0.8, 1), at(-1, 1)], opacity=0.25, blur=3)
    c.shade([at(-1, 0.93), at(0, 0.93), at(1, 0.93), at(1, 1.06), at(0, 1.06), at(-1, 1.06)], opacity=0.55, blur=2.5)
    c.ink([at(-1, 1), at(-1, 0.5), at(-1, 0)], width=1.4, amp=1.2)
    c.ink([at(1, 1), at(1, 0.5), at(1, 0)], width=1.6, amp=1.2)
    return at


def _end(c, p, x, y, rx, ry):
    q = c.rng
    k = q.random()
    if k < 0.5:
        pts = ellipse_points(x, y, rx, ry, n=10)
    else:
        rot = q.uniform(0, math.tau)
        pts = [(x + rx * math.cos(rot + t), y + ry * math.sin(rot + t)) for t in (0, 0.5, 1.0, 1.5, 2.1, 2.7)] + [
            (x - rx * 0.75 * math.cos(rot + 1.35), y - ry * 0.75 * math.sin(rot + 1.35))]
    c.path(pts, "bark", 1.0)
    c.path([(x + (a - x) * 0.8, y + (d - y) * 0.8) for a, d in pts], q.choice(["kluven_ved", "#dcb67a", "#eed3a2", "#d2a56a", "#c79a63"]), 1.0)
    c.ink(pts, width=0.85, closed=True, amp=0.3)
    if rx > 3:
        c.ink([(x - rx * 0.35, y), (x, y - ry * 0.35), (x + rx * 0.35, y + ry * 0.1), (x, y + ry * 0.35)], width=0.45, opacity=0.55, amp=0.2)


def _deck(c, x, y, frame=False):
    """Golvet av plank ovanpå veden."""
    wood = "nytt_tra" if frame else c.f.raw if c.torpet else "#c9b48c"
    rx, ry = RX * TOP + 5, RY * TOP + 4
    rim = ellipse_points(x, y, rx, ry, n=26)
    c.fill([(a, b + 4) for a, b in rim], "nytt_tra_mork" if frame else c.f.raw_dark, width=1.2)
    c.fill(rim, wood, width=1.3)
    with c.clip(rim):
        for i in range(-4, 5):
            u = i * 9.5 + c.rng.uniform(-1, 1)
            c.ink([(x + u - 5, y + ry), (x + u + 5, y - ry)], width=0.8, amp=0.4, opacity=0.65)
        c.shade(ellipse_points(x + rx * 0.4, y + 3, rx * 0.8, ry * 0.8, n=14), opacity=0.14, blur=4)


def _rail(c, x, y, back, frame=False):
    """Bröstvärnet: stolpar och slanor, bakre halvan före vedkastaren och främre halvan lägre."""
    rx, ry = RX * TOP + 2, RY * TOP + 1.5
    wood = "nytt_tra" if frame else "gratt_tra" if c.torpet else "vitt_tra"
    ts = [math.pi * (1 + i / 4) for i in range(5)] if back else [math.pi * k for k in (0.0, 0.17, 0.33, 0.67, 0.83, 1.0)]
    pts = [(x + rx * math.cos(t), y + ry * math.sin(t)) for t in ts]
    h = 21 if back else 17
    r = c.rng
    tops = []
    for a, b in pts:
        q = (a + r.uniform(-2, 2) * c.f.wear, b - h - r.uniform(0, 4) * c.f.wear)
        ribbon(c, [(a, b + 1), q], 3.8, wood, ink=1.0)
        tops.append(q)
    runs = [list(range(5))] if back else [[0, 1, 2], [3, 4, 5]]
    for run in runs:
        for v in (0.92, 0.45):
            line = [(pts[i][0] + (tops[i][0] - pts[i][0]) * v, pts[i][1] + (tops[i][1] - pts[i][1]) * v) for i in run]
            ribbon(c, line, 3.2, wood, ink=0.9)


def draw(faction: str, frame: bool):
    c = Sheet(1, 1, over=30, seed=386, faction=faction, frame=frame)
    b = c.height
    y = b - 26
    h = 74
    c.ground(64, y - 4, 59, 27)
    with c.bit("mark"):
        c.glaze(ellipse_points(CX + 9, y - 6, RX + 8, RY + 4, n=20), "skugga", opacity=0.45, blur=4)
    bage = [(CX - RX * math.cos(math.pi * i / 6), y - RY * 0.5 + RY * math.sin(math.pi * i / 6)) for i in range(7)]
    fot = [(a, q, "sida" if i > 3 else "fram") for i, (a, q) in enumerate(zip(bage, bage[1:]))]
    ty = y - RY * 0.5 - h
    if frame:
        with c.hus("trave", fot=fot):
            # Mittstolpe, ställning och de första varven
            for a in (-1, 1):
                ribbon(c, [(CX + a * 34, y - 24), (CX + a * 30, ty - 2)], 4.4, "nytt_tra_mork", ink=1.0)
            ribbon(c, [(CX, y - 16), (CX, ty - 12)], 6, "nytt_tra_mork", ink=1.1)
            with c.own_rng("trumma"):
                _drum(c, CX, y, 22, True)
            ribbon(c, [(CX - 42, y + 2), (CX - 36, ty - 4)], 4.8, "nytt_tra", ink=1.1)
            ribbon(c, [(CX + 42, y + 2), (CX + 36, ty - 4)], 4.8, "nytt_tra", ink=1.1)
            for v in (0.45, 0.98):
                ribbon(c, [(CX - 43 + 4 * v, y - 74 * v), (CX + 43 - 4 * v, y - 74 * v + 2)], 4.2, "nytt_tra", ink=1.0)
            ribbon(c, [(CX - 34, ty - 2), (CX + 34, ty + 1)], 4.2, "nytt_tra", ink=1.0)
            ribbon(c, [(CX - 40, y - 30), (CX + 38, ty + 4)], 3.4, "nytt_tra", ink=0.9)
        props.split_wood(c, 34, b - 9, n=7, spread=17)
        props.bucket(c, 112, b - 10, s=0.8)
        return c
    with c.hus("trave", fot=fot), c.own_rng("trumma"):
        _drum(c, CX, y, h, c.torpet)
        _deck(c, CX, ty)
        _rail(c, CX, ty, True)
        # Ammunitionen: en hög vedträn på golvet
        props.split_wood(c, CX + 20, ty - 2, n=6, spread=9, s=0.85)
        _rail(c, CX, ty, False)
    props.ladder(c, CX - 9, b - 13, h=94, w=17, lean=2, fresh=False)
    props.split_wood(c, 103, b - 10, n=7, spread=14, s=0.9)
    if c.torpet:
        props.split_wood(c, 24, b - 12, n=4, spread=10, s=0.9)
        props.weeds(c, 13, y - 2, n=4, h=10)
    return c


def build() -> dict[str, str]:
    return variants("vedtraven", draw)
