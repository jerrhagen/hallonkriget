"""
Det som står på marken och sorteras mot folk och hus: granar i steg från planta till stubbe,
plommonträd, hallonsnår och myrens torrtallar.

Granens steg heter gran_planta_N, gran_ung_N, gran_full_N och gran_stubbe_N, så att vyn kan byta
bild när ett träd växer eller fälls. Skuggorna är egna bilder (skugga_N i smasaker.py) som ligger
på marken, så att de inte faller på det som står bakom.
"""
from __future__ import annotations

import math

from terrain.rit import (BARK, BARK_LJUS, BARK_MORK, GRAN, GRAN_DJUP, GRAN_LJUS, GRAN_MELLAN, GRAN_MORK, LAV, MOSSA,
                         MOSSA_MORK, SNITT, Canvas, Sheet, blade, ellipse_points, flat, group_wash, leaf, limb, stroke, tuft,
                         wash_group, wash_paths)


def _bough(c: Canvas, x0: float, y0: float, x1: float, y1: float, drop: float, color: str, ragged: int) -> list:
    """En grangren: från stammen ut till spetsen, med hängande kvistar som en fransig underkant."""
    top = [(x0, y0), (x0 + (x1 - x0) * 0.5, y0 + (y1 - y0) * 0.35), (x1, y1)]
    under = []
    for i in range(ragged, 0, -1):
        t = i / (ragged + 1)
        x = x0 + (x1 - x0) * t
        y = y0 + (y1 - y0) * t ** 1.5
        d = drop * (0.55 + 0.6 * math.sin(math.pi * min(1, t + 0.15))) * c.rng.uniform(0.75, 1.2)
        step = (x1 - x0) / (ragged + 1) * 0.42
        under += [(x + step, y + d * 0.35), (x + c.rng.uniform(-1, 1), y + d), (x - step * 0.4, y + d * 0.45)]
    return top + under


def gran(c: Canvas, cx: float, foot: float, h: float, w: float, tiers: int, lean: float = 0.0, thin: float = 0.0,
         dead: int = 2, trunk: float = 0.075) -> None:
    """
    En gran: skev kon av hängande grenar, mörk inuti och ljus där solen tar från vänster.
    thin gör den gles, dead är antalet torra kvistar längst ner.
    """
    r = c.rng
    trunk_h = h * trunk
    top_y = foot - h

    def axis(t: float) -> float:
        """Stammens x vid höjden t (0 vid marken, 1 i toppen)."""
        return cx + lean * t * t + math.sin(t * 3.1 + h) * w * 0.02

    tw = w * 0.05 + 1.2
    # Stammen
    trunk_pts = [(cx - tw, foot + 1), (cx - tw * 0.7, foot - trunk_h * 1.8), (cx + tw * 0.7, foot - trunk_h * 1.8), (cx + tw, foot + 1),
                 (cx + tw * 0.3, foot + 2.5), (cx - tw * 0.4, foot + 2)]
    flat(c, trunk_pts, BARK_MORK)
    group_wash(c, [(trunk_pts, BARK, 0.9)], wet=0.3, amp=0.4)
    stroke(c, [(cx - tw * 0.5, foot - 1), (cx - tw * 0.4, foot - trunk_h * 1.4)], 1.1, BARK_LJUS, 0.7)
    c.ink([trunk_pts[0], trunk_pts[1]], width=1.2, opacity=0.8)
    c.ink([trunk_pts[3], trunk_pts[2]], width=1.5, opacity=0.85)
    for _ in range(dead):
        s = r.choice((-1, 1))
        y = foot - trunk_h * r.uniform(0.7, 1.3)
        stroke(c, [(cx, y), (cx + s * w * r.uniform(0.12, 0.2), y + r.uniform(1, 4))], 0.9, BARK_MORK, 0.8)

    # Kärnan: en smal mörk kon med trasig kant, så att bakgrunden bara anas mellan grenarna.
    start = trunk_h * 0.8
    top = h - start

    def reach(t: float) -> float:
        """Hur långt grenarna når vid höjden t: bredast en bit upp, trubbig nertill och spetsig upptill."""
        return w / 2 * min(1.0, 0.80 + t * 1.6) * (1 - t) ** 0.80 + 1.5

    core = []
    for s in (-1, 1):
        edge = []
        for i in range(15):
            t = i / 14
            edge.append((axis(t) + s * reach(t) * (0.42 - thin * 0.24) * (1.18 if i % 2 else 0.80), foot - start - top * t * 0.96))
        core += edge if s < 0 else edge[::-1]
    flat(c, core, GRAN_DJUP, 0.94)

    # Grenarna i omlott, nerifrån och upp. Varje rad är ojämn: grenar fattas, hänger olika och når olika långt.
    rows = round(tiers * 1.75)
    for i in range(rows):
        t = (i + r.uniform(-0.28, 0.28)) / rows
        t = max(0.0, t)
        gap = top / rows * 1.9 * (1 - 0.35 * t)
        y = foot - start - top * t + gap * 0.15
        half = reach(t) * r.uniform(0.86, 1.10)
        ax = axis(t)
        n = max(1, round(half / 13))
        boughs, lights = [], []
        slots = [(k + r.uniform(-0.35, 0.35)) / n for k in range(-n, n + 1)]
        slots.sort(key=lambda u: -abs(u))
        for u in slots:
            if r.random() < 0.10 + thin * 0.5:
                continue
            u = max(-1.0, min(1.0, u)) * r.uniform(0.86, 1.08)
            x1 = ax + half * u
            droop = gap * (0.10 + 0.34 * abs(u)) * r.uniform(0.5, 1.25)
            y1 = y + droop - gap * 0.22
            x0, y0 = ax + half * u * 0.12, y - gap * r.uniform(0.85, 1.1)
            shade = u * 0.75 + r.uniform(-0.5, 0.5) + 0.25 * (0.5 - t)
            color = GRAN_MELLAN if shade < -0.25 else GRAN if shade < 0.45 else GRAN_MORK
            drop = gap * r.uniform(0.36, 0.55) + 2.0
            if abs(u) < 0.30:
                ww = max(5.0, half * 0.34)
                pts = [(x0 - ww * 0.12, y0), (x0 + ww * 0.2, y0 + gap * 0.05), (x1 + ww * 0.6, y1 - drop * 0.1), (x1 + ww * 0.42, y1 + drop * 0.55),
                       (x1 + ww * 0.22, y1 + drop * 0.2), (x1, y1 + drop), (x1 - ww * 0.24, y1 + drop * 0.25), (x1 - ww * 0.45, y1 + drop * 0.7), (x1 - ww * 0.62, y1 - drop * 0.05)]
            else:
                pts = _bough(c, x0, y0, x1, y1, drop, color, 4 if half > 24 else 3)
            boughs.append((pts, color))
            if shade < 0.05:
                for _ in range(2):
                    q = r.uniform(0.2, 0.5)
                    a0 = (x0 + (x1 - x0) * q, y0 + (y1 - y0) * q ** 1.3)
                    b0 = (x0 + (x1 - x0) * (q + 0.42), y0 + (y1 - y0) * (q + 0.42) ** 1.2 + drop * r.uniform(0, 0.4))
                    lights.append((leaf(a0, b0, gap * 0.14 + 0.8), GRAN_LJUS if r.random() < 0.7 else "#8a9a62", r.uniform(0.35, 0.8)))
        for pts, color in boughs:
            flat(c, pts, color, 0.88)
        group_wash(c, [(p, q, 0.95) for p, q in boughs], wet=0.45, grain=1.3, amp=0.7)
        if lights:
            group_wash(c, lights, wet=0.3, grain=1.4, amp=0.4)
        # Bläck: fransarna och spetsarna, aldrig en hel kontur.
        for pts, _ in boughs:
            tail = pts[2:]
            if r.random() < 0.7:
                a = r.randrange(0, max(1, len(tail) // 2))
                b = min(len(tail), a + r.randint(3, 7))
                if b - a > 2:
                    c.ink(tail[a:b], width=0.9 if h > 90 else 0.7, color="#2a2a1e", opacity=0.6, amp=0.3)
        for _ in range(int(half / 6)):
            x = ax + r.uniform(-half * 0.75, half * 0.75)
            yy = y + r.uniform(-gap * 0.6, drop * 0.1)
            stroke(c, [(x, yy), (x + (x - ax) * 0.06, yy + gap * r.uniform(0.12, 0.26))], 0.75, r.choice([GRAN_DJUP, GRAN_DJUP, GRAN_LJUS]), 0.5, amp=0.3)
    # Toppskottet
    ax = axis(1)
    stroke(c, [(axis(0.93), top_y + h * 0.10), (ax, top_y - h * 0.015)], 1.7, GRAN_MORK, 0.95)
    if h > 60:
        for s in (-1, 1):
            stroke(c, [(ax, top_y + h * 0.045), (ax + s * w * 0.055, top_y + h * 0.028)], 1.1, GRAN, 0.9)


def kottar(c: Canvas, cx: float, foot: float, h: float, w: float, n: int) -> None:
    for _ in range(n):
        t = c.rng.uniform(0.62, 0.86)
        x = cx + c.rng.uniform(-1, 1) * w * 0.42 * (1 - t)
        y = foot - h * t
        p = ellipse_points(x, y + 3, 1.5, 3.6, n=8)
        flat(c, p, "#7d5c3a", 0.95)
        c.ink(p, closed=True, width=0.5, opacity=0.6, amp=0.2)


def _stubbe(c: Canvas, cx: float, foot: float, r0: float, tall: float, moss: bool) -> None:
    r = c.rng
    side = [(cx - r0, foot - tall), (cx - r0 * 1.06, foot - tall * 0.4), (cx - r0 * 1.5, foot + 1), (cx - r0 * 0.6, foot + 1.5), (cx - r0 * 0.2, foot + 4),
            (cx + r0 * 0.5, foot + 2), (cx + r0 * 1.5, foot + 1.5), (cx + r0 * 1.05, foot - tall * 0.4), (cx + r0, foot - tall)]
    flat(c, side, BARK_MORK)
    group_wash(c, [(side, BARK, 0.95)], wet=0.4, amp=0.5)
    for _ in range(5):
        x = cx + r.uniform(-0.85, 0.85) * r0
        stroke(c, [(x, foot - tall * 0.85), (x * 1.0 + (x - cx) * 0.15, foot - 1)], 0.8, BARK_MORK, 0.7)
    top = ellipse_points(cx, foot - tall, r0, r0 * 0.5, n=16)
    flat(c, top, SNITT)
    group_wash(c, [(top, SNITT, 1.0)], wet=0.3, amp=0.3)
    for k in (0.72, 0.45, 0.2):
        c.ink(ellipse_points(cx + r0 * 0.05, foot - tall, r0 * k, r0 * 0.5 * k, n=14), closed=True, width=0.6, color=BARK, opacity=0.65, amp=0.4)
    stroke(c, [(cx, foot - tall), (cx + r0 * 0.8, foot - tall - r0 * 0.12)], 0.7, BARK_MORK, 0.7)
    # Brottkammen där trädet lossnade
    c.ink(top, closed=True, width=1.2, opacity=0.85, amp=0.4)
    c.ink(side[:4], width=1.3, opacity=0.85, amp=0.4)
    c.ink(side[4:], width=1.5, opacity=0.85, amp=0.4)
    if moss:
        group_wash(c, [(ellipse_points(cx - r0 * 0.8, foot - tall * 0.3, r0 * 0.45, tall * 0.35, n=10), MOSSA, 0.95),
                       (ellipse_points(cx - r0 * 0.4, foot - tall * 0.95, r0 * 0.4, r0 * 0.2, n=10), MOSSA_MORK, 0.8)], wet=0.8)
    for s in (-1.5, 1.4, 0.4):
        tuft(c, cx + s * r0, foot + 4, 8, ["#7d9149", "#5f7639"], n=5)
    # Spånor
    for _ in range(5):
        x, y = cx + r.uniform(-1.9, 1.9) * r0, foot + r.uniform(2, 7)
        stroke(c, [(x, y), (x + r.uniform(2, 4), y + r.uniform(-1, 1))], 1.2, SNITT, 0.85)


def _lov(c: Canvas, x: float, y: float, rx: float, ry: float, n: int, size: float, colors: tuple[str, str, str]) -> None:
    """En lövruska: blad som pekar utåt, mörka nere till höger och ljusa uppe till vänster."""
    r = c.rng
    dark, mid, light = colors
    leaves = []
    for _ in range(n):
        a, d = r.uniform(0, 2 * math.pi), r.random() ** 0.6
        px, py = x + math.cos(a) * rx * d, y + math.sin(a) * ry * d
        sun = -(px - x) / rx * 0.6 - (py - y) / ry * 0.9 + r.uniform(-0.45, 0.45)
        color = light if sun > 0.62 else mid if sun > -0.12 else dark
        out = math.atan2(py - y + ry * 0.25, px - x) + r.uniform(-0.7, 0.7)
        ln = size * r.uniform(0.75, 1.25)
        leaves.append((leaf((px, py), (px + math.cos(out) * ln, py + math.sin(out) * ln * 0.85), ln * 0.55, 0.45), color, sun))
    r.shuffle(leaves)
    leaves.sort(key=lambda q: q[2] > 0.62)
    for p, color, _ in leaves:
        flat(c, p, color, 0.92)
    group_wash(c, [(p, color, 0.9) for p, color, _ in leaves], wet=0.4, grain=1.3, amp=0.4)
    for p, _, sun in leaves:
        if r.random() < 0.34:
            c.ink(p[1:5] if sun > 0 else p[5:9], width=0.75, color="#2f3320", opacity=0.6, amp=0.2)


def _plommon(c: Canvas, cx: float, foot: float, h: float, v: int) -> None:
    """Ett gammalt plommonträd: krokig stam, glesa ruskor med grenarna synliga emellan, kart i klasar."""
    r = c.rng
    lean = [-10, 9, -5][v]
    tw = h * 0.026
    fork = (cx + lean, foot - h * 0.30)
    knee = (cx + lean * 0.1 - 3, foot - h * 0.16)
    trunk = [(cx - tw * 2.2, foot + 2), (cx - tw * 1.1, foot - 5), (knee[0] - tw, knee[1]), (fork[0] - tw * 0.9, fork[1]), (fork[0] + tw * 0.9, fork[1]),
             (knee[0] + tw * 1.1, knee[1]), (cx + tw * 1.3, foot - 5), (cx + tw * 2.4, foot + 2.5), (cx, foot + 1)]
    fid = c._wash_filter(0.5, 0.9)
    farg = wash_paths(c, [(trunk, "#86705c", 0.95)], amp=0.6)
    R = h * 0.36
    top = (fork[0], foot - h * 0.63)
    layouts = [
        [(-0.95, 0.32, .42, .30), (0.92, 0.22, .46, .32), (-0.60, -0.12, .46, .34), (0.50, -0.20, .48, .36), (-0.02, 0.20, .44, .30), (-0.30, -0.56, .44, .32), (0.28, -0.66, .42, .30), (0.02, -0.94, .30, .22)],
        [(-0.86, 0.10, .46, .32), (1.02, 0.36, .40, .28), (-0.30, 0.24, .42, .28), (0.62, -0.06, .48, .34), (-0.52, -0.38, .46, .34), (0.12, -0.32, .46, .34), (0.46, -0.64, .42, .30), (-0.10, -0.80, .40, .28)],
        [(-1.00, 0.18, .44, .30), (0.80, 0.34, .46, .30), (0.10, 0.14, .42, .28), (-0.50, -0.16, .48, .36), (0.72, -0.24, .44, .34), (0.12, -0.46, .50, .36), (-0.40, -0.68, .40, .30), (0.38, -0.86, .34, .24)],
    ]
    blobs = [(top[0] + x * R, top[1] + y * R * 0.92, rx * R, ry * R) for x, y, rx, ry in layouts[v]]
    # Grenarna växer ur stammen, grövst nertill. Först allt bläck och sedan all färg i en enda lavering: då syns konturen bara runt
    # hela trädet. Slumptalen dras i samma ordning som när grenarna målades en och en, så att kronan inte ritas om.
    rot = (fork[0] + (knee[0] - fork[0]) * 0.4, fork[1] + (knee[1] - fork[1]) * 0.4)
    grenar, skuggor = [], []
    for x, y, rx, ry in blobs:
        mid = ((fork[0] * 0.55 + x * 0.45) + r.uniform(-5, 5), (fork[1] * 0.45 + y * 0.55) + r.uniform(0, 8))
        klyka = (fork[0] + max(-tw, min(tw, (x - fork[0]) * 0.12)), fork[1] - tw * 0.6)
        q = limb([rot, klyka, mid, (x, y + ry * 0.2)], [tw * 0.4, tw * 1.5, tw * 1.05, tw * 0.6])
        c.ink(q, closed=True, width=1.9, opacity=0.85, amp=0.4)
        # Undersidan ligger i skugga
        a, b = q[:len(q) // 2], q[len(q) // 2:][::-1]
        under, over = (a, b) if a[7][1] > b[7][1] else (b, a)
        mitt = [((u[0] + o[0]) / 2, (u[1] + o[1]) / 2) for u, o in zip(under[6:], over[6:])]
        ljus, skugga = wash_paths(c, [(q, "#86705c", 0.95), (under[4:] + mitt[::-1], BARK_MORK, 0.4)], amp=0.6)
        grenar.append(q)
        farg.append(ljus)
        skuggor.append(skugga)
    c.ink(trunk[:4], width=2.4, opacity=0.88)
    c.ink(trunk[4:8], width=3.0, opacity=0.9)
    for q in [*grenar, trunk]:
        flat(c, q, BARK_MORK)
    wash_group(c, fid, farg + skuggor)
    for _ in range(6):
        y = foot - h * r.uniform(0.03, 0.26)
        x = cx + r.uniform(-0.6, 0.4) * tw - 1
        stroke(c, [(x, y), (x + tw * 0.9, y + r.uniform(-1, 1.5))], 0.7, BARK_MORK, 0.6)
    group_wash(c, [(ellipse_points(cx - tw * 1.0, foot - h * 0.06, tw * 0.8, h * 0.03, n=9), LAV, 0.75)], wet=0.8)
    for s in (-1.8, 1.9):
        tuft(c, cx + s * tw, foot + 4, 9, ["#7d9149", "#5f7639"], n=5)
    colors = ("#4f632f", "#74883f", "#a3af60")
    # En mörk, gles botten bakom ruskorna, bara som skugga.
    for x, y, rx, ry in blobs:
        c.glaze(ellipse_points(x + 2, y + ry * 0.25, rx * 0.8, ry * 0.75, n=12), "#44562a", opacity=0.75, blur=3)
    for x, y, rx, ry in sorted(blobs, key=lambda q: -q[1]):
        _lov(c, x, y, rx, ry, int(rx * ry / 8), 8.5, colors)
    # Karten: gröna plommon i par och klasar i ruskornas underkant, några med blå kind.
    for x, y, rx, ry in blobs:
        for _ in range(2):
            px, py = x + r.uniform(-0.7, 0.7) * rx, y + r.uniform(0.0, 0.9) * ry
            for k in range(r.randint(1, 3)):
                qx, qy = px + k * 3.6 + r.uniform(-1, 1), py + r.uniform(-1.5, 2.5)
                p = ellipse_points(qx, qy, 1.9, 2.4, n=8)
                flat(c, p, r.choice(["#ccd57c", "#bccb66", "#ccd57c", "#86819f"]))
                c.ink(p, closed=True, width=0.5, color="#3b3a20", opacity=0.7, amp=0.15)


# Hallonsnåren: bredd, höjd och antal bär. terrain/revor.py ritar om dem och delar dem i sina revor.
HALLON = [(92, 62, 26), (80, 70, 22), (104, 56, 30), (66, 48, 14)]


def hallon(i: int, new) -> tuple[Canvas, list[dict]]:
    """Snår nummer i på en duk från new (Sheet.new), och dess revor."""
    w, h, n = HALLON[i]
    c = new(f"hallon_{i}", w + 64, h + 34, ((w + 64) / 2, h + 24), seed=8600 + i)
    return c, _hallon(c, (w + 64) / 2, h + 24, w, h, n)


def _hallon(c: Canvas, cx: float, foot: float, w: float, h: float, berries: int) -> list[dict]:
    """
    Ett hallonsnår: bågnande revor, flikiga blad med ljus undersida och små röda bär i klasar. Ger tillbaka revorna i
    den ordning de ritas: mittlinjen, och vilka delar av c.body som är revan med sina blad och vilka som är dess bär, klase för klase.
    """
    r = c.rng
    canes = []
    n = max(9, round(w / 7))
    for i in range(n):
        u = (i / (n - 1) - 0.5) * 2 + r.uniform(-0.15, 0.15)
        x0 = cx + u * w * 0.26
        tall = h * (1 - 0.42 * abs(u) ** 1.5) * r.uniform(0.72, 1.08)
        bow = u * w * 0.20 + r.uniform(-5, 5)
        canes.append([(x0, foot + r.uniform(-4, 3)), (x0 + bow * 0.55, foot - tall * 1.05), (x0 + bow * 1.6, foot - tall * 0.78)])
    c.glaze(ellipse_points(cx, foot - h * 0.26, w * 0.36, h * 0.26, n=14), "#3c4a24", opacity=0.85, blur=4)
    for x0, _, _ in [(q[0][0], 0, 0) for q in canes]:
        tuft(c, x0, foot + 3, 9, ["#5f7639", "#7d9149", "#4e6330"], n=4)
    r.shuffle(canes)

    def at(cane, t):
        (ax, ay), (bx, by), (dx, dy) = cane
        return (1 - t) ** 2 * ax + 2 * t * (1 - t) * bx + t * t * dx, (1 - t) ** 2 * ay + 2 * t * (1 - t) * by + t * t * dy

    spots = []
    revor = []
    for ci, cane in enumerate(canes):
        front, start = ci / len(canes), len(c.body)
        stroke(c, cane, 1.5, "#8f6c49", 0.95)
        c.ink([(x + 0.7, y) for x, y in cane], width=0.6, opacity=0.5)
        leaves = []
        for k in range(6):
            t = 0.22 + k * 0.155 + r.uniform(-0.04, 0.04)
            x, y = at(cane, min(1, t))
            s = -1 if (k + ci) % 2 else 1
            a = -math.pi / 2 + s * r.uniform(0.9, 1.7)
            ln = r.uniform(9, 13) * (1.1 - 0.3 * t)
            sun = (cx - x) / w + (foot - y) / h * 0.7 + r.uniform(-0.25, 0.25) + front * 0.2
            color = "#a4b268" if sun > 0.75 else "#7f9449" if sun > 0.35 else "#596e35"
            # Tre småblad på varje skaft
            for da, k2 in ((-0.75, 0.75), (0.75, 0.75), (0.0, 1.0)):
                b = (x + math.cos(a + da) * ln * k2, y + math.sin(a + da) * ln * k2 * 0.85)
                leaves.append(((leaf((x, y), b, ln * 0.52, 0.42)), "#c9cfae" if r.random() < 0.06 else color))
            spots.append((x + math.cos(a) * 4, y + 3, ci))
        for p, color in leaves:
            flat(c, p, color, 0.95)
        group_wash(c, [(p, color, 0.9) for p, color in leaves], wet=0.3, grain=1.2, amp=0.35)
        for p, _ in leaves:
            if r.random() < 0.5:
                c.ink(p[1:5] if r.random() < 0.5 else p[5:9], width=0.65, color="#2f3320", opacity=0.6, amp=0.2)
        revor.append({"linje": [at(cane, t / 6) for t in range(7)], "blad": list(range(start, len(c.body))), "bar": []})
    for _ in range(berries // 2):
        x, y, ci = r.choice(spots)
        start = len(c.body)
        for k in range(r.randint(1, 3)):
            qx, qy = x + k * 3.4 + r.uniform(-1, 1), y + r.uniform(-1, 4)
            berry = [(qx - 1.9, qy - 1.4), (qx, qy - 2.1), (qx + 1.9, qy - 1.4), (qx + 1.5, qy + 1.2), (qx, qy + 2.6), (qx - 1.5, qy + 1.2)]
            flat(c, berry, r.choice(["#b8324a", "#c64a58", "#a3283d", "#d98a80"]))
            c.dot(qx - 0.4, qy - 0.4, 0.45, color="#f0b9b2", opacity=0.7)
            c.ink(berry, closed=True, width=0.45, color="#4a1820", opacity=0.65, amp=0.15)
        revor[ci]["bar"].append(list(range(start, len(c.body))))
    return revor


def _torrtall(c: Canvas, cx: float, foot: float, h: float, v: int) -> None:
    """Myrens tallar: en torr, silvergrå med avbruten topp och en förkrympt som ännu lever."""
    r = c.rng
    bend = [8, -12][v]
    tw = [4.2, 3.6][v]

    def ax(t):
        return cx + bend * math.sin(t * 2.4) + (4 if v else -3) * t

    left = [(ax(t) - tw * (1.25 - t), foot - h * t) for t in (0, .12, .3, .5, .7, .88, 1)]
    right = [(ax(t) + tw * (1.25 - t), foot - h * t) for t in (1, .88, .7, .5, .3, .12, 0)]
    trunk = left + [(ax(1) + 0.4, foot - h * 1.05)] + right
    arms = []
    for k in range(8 if v == 0 else 6):
        t = 0.34 + k * (0.08 if v == 0 else 0.10)
        s = -1 if k % 2 else 1
        ln = h * r.uniform(0.16, 0.30) * (1.2 - t * 0.6)
        x, y = ax(t), foot - h * t
        elbow = (x + s * ln * 0.55, y + ln * r.uniform(-0.05, 0.15))
        tip = (x + s * ln, y - ln * r.uniform(0.05, 0.55))
        arms.append((elbow, tip))
        stroke(c, [(x, y), elbow, tip], 2.2, "#7f796b" if v == 0 else "#7a5f49", 1.0)
        c.ink([(x, y + 1), (elbow[0], elbow[1] + 1.1), (tip[0], tip[1] + 0.6)], width=0.8, opacity=0.65)
        for _ in range(2):
            q = r.uniform(0.3, 0.9)
            px, py = elbow[0] + (tip[0] - elbow[0]) * q, elbow[1] + (tip[1] - elbow[1]) * q
            stroke(c, [(px, py), (px + s * r.uniform(3, 7), py - r.uniform(-3, 7))], 0.9, "#7f796b", 0.9)
            if v == 0:
                stroke(c, [(px, py), (px + r.uniform(-1, 1), py + r.uniform(4, 9))], 1.1, LAV, 0.75)
    base = "#8d8778" if v == 0 else "#86694f"
    flat(c, trunk, base)
    group_wash(c, [(trunk, "#aaa392" if v == 0 else "#a37d57", 0.95)], wet=0.4, amp=0.3)
    for _ in range(8):
        t = r.uniform(0.03, 0.85)
        stroke(c, [(ax(t) + r.uniform(-2, 2), foot - h * t), (ax(t + .1) + r.uniform(-1, 1), foot - h * (t + 0.1))], 0.7, BARK_MORK, 0.5)
    c.ink(left, width=1.1, opacity=0.8)
    c.ink(right, width=1.6, opacity=0.85)
    if v == 1:
        for x, y in [(tip[0], tip[1]) for _, tip in arms] + [(ax(1), foot - h), (ax(0.94) + 6, foot - h * 0.97)]:
            for _ in range(5):
                tuft(c, x + r.uniform(-9, 9), y + r.uniform(-4, 6), 11, [GRAN_MELLAN, "#667a4a", GRAN, "#8a9455"], n=8, spread=0.9, width=1.3)
    for s in (-8, -2, 6):
        tuft(c, cx + s, foot + 4, 13, ["#7a7a3e", "#a88d4c", "#5f5d31", "#c0a65f"], n=7)


def sheet() -> Sheet:
    s = Sheet()
    # Fullvuxna granar: hög och smal, bred och tät, sned, gles med torra kvistar, dubbeltoppens granne.
    full = [(236, 104, 11, 0, 0.0, 2), (212, 120, 9, 3, 0.0, 1), (222, 100, 10, -11, 0.12, 3), (196, 96, 9, 5, 0.35, 5), (246, 114, 11, 6, 0.06, 2), (186, 108, 8, -4, 0.0, 1)]
    for i, (h, w, tiers, lean, thin, dead) in enumerate(full):
        W, H = w + 34, h + 18
        c = s.new(f"gran_full_{i}", W, H, (W / 2, H - 8), seed=8100 + i)
        gran(c, W / 2, H - 8, h, w, tiers, lean, thin, dead)
        if i == 4:
            kottar(c, W / 2 + lean, H - 8, h, w, 7)
    for i, (h, w, tiers, lean) in enumerate([(118, 72, 7, 2), (98, 66, 6, -3), (132, 74, 7, 4)]):
        W, H = w + 26, h + 16
        c = s.new(f"gran_ung_{i}", W, H, (W / 2, H - 7), seed=8200 + i)
        gran(c, W / 2, H - 7, h, w, tiers, lean, 0.0, 0, trunk=0.06)
    for i, (h, w, tiers) in enumerate([(38, 30, 4), (46, 32, 4), (30, 26, 3)]):
        W, H = w + 26, h + 16
        c = s.new(f"gran_planta_{i}", W, H, (W / 2, H - 7), seed=8300 + i, fx=0.45)
        gran(c, W / 2, H - 7, h, w, tiers, [1, -2, 1][i], 0.0, 0, trunk=0.08)
        tuft(c, W / 2 - 6, H - 5, 9, ["#7d9149", "#5f7639"], n=5)
        tuft(c, W / 2 + 7, H - 4, 8, ["#7d9149", "#8a9c50"], n=4)
    for i, (r0, tall, moss) in enumerate([(13, 15, False), (15, 11, True), (11, 19, True)]):
        c = s.new(f"gran_stubbe_{i}", 60, 48, (30, 36), seed=8400 + i)
        _stubbe(c, 30, 36, r0, tall, moss)
    for i, h in enumerate([176, 160, 190]):
        W, H = int(h * 1.42), h + 22
        c = s.new(f"plommon_{i}", W, H, (W / 2, H - 8), seed=8500 + i, fx=0.7)
        _plommon(c, W / 2, H - 8, h, i)
    for i in range(len(HALLON)):
        hallon(i, s.new)
    for i, h in enumerate([104, 122]):
        c = s.new(f"torrtall_{i}", 116, h + 34, (58, h + 24), seed=8700 + i)
        _torrtall(c, 58, h + 24, h, i)
    return s
