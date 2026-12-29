"""
Det som inte är gran: björkar, aspar, rönnar och tallar bland granarna, enbuskarna i backen, brynets buskar och den gamla
eken på kullen. Läggs i samma ark som granarna (terrang.py), så att en björk mitt i granskogen inte kostar ett eget ritanrop.

Stegen heter som granens: bjork_planta_N, bjork_ung_N, bjork_full_N och bjork_stubbe_N. Aspen, rönnen och tallen har en ung
och några fullvuxna, och lånar plantan av björken eller granen. Vilket träd som står var bestäms i game/View/Woods.cs.
"""
from __future__ import annotations

import math
import random

from svglib import smooth_path
from terrain.rit import BARK, BARK_LJUS, BARK_MORK, LAV, MOSSA, MOSSA_MORK, Canvas, Sheet, blade, ellipse_points, flat, group_wash, leaf, stroke, tuft, wash_group, wash_paths

GRAS = ["#7d9149", "#5f7639", "#8a9c50"]

# Mörkt, mellan och ljust löv. Björken är ljus och gul mot granen, aspen grågrön, eken tung och brun i skuggan.
BJORK = ("#5f7434", "#86993f", "#b3be5f")
ASP = ("#54703f", "#7c9455", "#a9b87b")
RONN = ("#4c6530", "#71863c", "#9dab58")
EK = ("#435527", "#657a35", "#93a04f")
BUSKE = ("#4c632f", "#70873d", "#9cad59")
SALG = ("#5c6f45", "#83945f", "#aeb98a")


def _punkt(line: list, t: float) -> tuple[float, float]:
    """Punkten vid t (0..1) längs en bruten linje."""
    t = max(0.0, min(1.0, t)) * (len(line) - 1)
    i = min(int(t), len(line) - 2)
    f = t - i
    return line[i][0] + (line[i + 1][0] - line[i][0]) * f, line[i][1] + (line[i + 1][1] - line[i][1]) * f


def _stam(c: Canvas, line: list, w0: float, w1: float, color: str, dark: str, light: str, ink: float = 1.1, flare: float = 1.7, rot: float = 0.0) -> list:
    """
    En stam längs line, w0 bred vid marken och w1 i toppen, ljus till vänster och mörk till höger.
    rot är hur stor del av höjden som foten vidgar sig på: 0 är en jämn kon, ett litet tal är en rak stam med rothalsen vid marken.
    """
    left, right = [], []
    for t in [i / 8 for i in range(9)] if not rot else [0, rot * 0.35, rot, 0.125] + [i / 8 for i in range(2, 9)]:
        x, y = _punkt(line, t)
        w = (w0 + (w1 - w0) * t ** 0.8) / 2 * (1 + (flare - 1) * (max(0.0, 1 - t * 9) if not rot else max(0.0, 1 - t / rot) ** 1.6))
        left.append((x - w, y))
        right.append((x + w, y))
    shape = left + right[::-1]
    flat(c, shape, color)
    group_wash(c, [(shape, color, 0.9), ([((a[0] + b[0]) / 2 + (b[0] - a[0]) * 0.12, a[1]) for a, b in zip(left, right)] + right[::-1], dark, 0.75),
                   (left + [(a[0] + (b[0] - a[0]) * 0.3, a[1]) for a, b in zip(left, right)][::-1], light, 0.7)], wet=0.35, amp=0.3)
    c.ink(left, width=ink * 0.8, opacity=0.8, amp=0.3)
    c.ink(right, width=ink * 1.25, opacity=0.86, amp=0.3)
    return shape


def _krona(c: Canvas, blobs: list, colors: tuple[str, str, str], size: float, hang: float = 0.0, tight: float = 1.0, ink: float = 0.3, djup: float = 0.78) -> None:
    """
    Lövverket: ruskor i omlott, bakifrån och fram, var och en mörk nere till höger och ljus uppe till vänster. hang drar bladen
    neråt som på en björk, djup är hur mycket av varje ruska som är tät. Kanten är blad, aldrig en kontur.
    """
    r = c.rng
    dark, mid, light = colors
    for x, y, rx, ry in blobs:
        edge = [(x + 1.5 + math.cos(k / 14 * 2 * math.pi) * rx * djup * r.uniform(0.75, 1.1), y + ry * 0.15 + math.sin(k / 14 * 2 * math.pi) * ry * djup * r.uniform(0.75, 1.1)) for k in range(14)]
        flat(c, edge, dark, 0.92)
    xs, ys = [b[0] for b in blobs], [b[1] for b in blobs]
    cx, cy, spanx, spany = sum(xs) / len(xs), sum(ys) / len(ys), max(xs) - min(xs) + 1, max(ys) - min(ys) + 1
    for x, y, rx, ry in sorted(blobs, key=lambda b: b[1] + r.uniform(-6, 6)):
        # Hela kronan har en solsida, och varje ruska har sin egen
        whole = -(x - cx) / spanx * 0.7 - (y - cy) / spany * 0.7
        leaves = []
        for _ in range(int(rx * ry / 9 * tight)):
            a, d = r.uniform(0, 2 * math.pi), r.random() ** 0.55
            px, py = x + math.cos(a) * rx * d, y + math.sin(a) * ry * d
            sun = -(px - x) / rx * 0.55 - (py - y) / ry * 0.85 + whole + r.uniform(-0.42, 0.42)
            color = light if sun > 0.60 else mid if sun > -0.18 else dark
            out = math.atan2(py - y + ry * 0.2, px - x) + r.uniform(-0.8, 0.8)
            ln = size * r.uniform(0.7, 1.25)
            tip = (px + math.cos(out) * ln * (1 - hang * 0.6), py + (math.sin(out) * (1 - hang) + hang) * ln * 0.9)
            leaves.append((leaf((px, py), tip, ln * 0.56, 0.45), color, sun))
        leaves.sort(key=lambda q: q[2] > 0.60)
        for p, color, _ in leaves:
            flat(c, p, color, 0.92)
        group_wash(c, [(p, color, 0.88) for p, color, _ in leaves], wet=0.45, grain=1.3, amp=0.4)
        for p, _, sun in leaves:
            if r.random() < ink:
                c.ink(p[1:5] if sun > 0 else p[5:9], width=0.7, color="#2f3320", opacity=0.55, amp=0.2)


def _bjork(c: Canvas, foot: float, h: float, stammar: list, w: float, tat: float = 1.0, kala: int = 0) -> None:
    """
    En björk: vit stam med svarta sprickor, smala uppåtriktade grenar som hänger i spetsarna, och löv i slöjor.
    stammar är (x vid marken, x i toppen, hur mycket den svänger, andel av höjden).
    """
    r = c.rng
    lines, blobs, sloja = [], [], []
    for x0, x1, sway, part in stammar:
        tall = h * part
        lines.append([(x0, foot), (x0 + (x1 - x0) * 0.22 + sway, foot - tall * 0.3), (x0 + (x1 - x0) * 0.6 - sway * 0.5, foot - tall * 0.65), (x1, foot - tall)])
    # Grenarna först: de syns i luckorna mellan slöjorna
    for line, (x0, x1, _, part) in zip(lines, stammar):
        tall = h * part
        n = 9
        for i in range(n):
            t = 0.36 + 0.60 * i / (n - 1) + r.uniform(-0.02, 0.02)
            side = -1 if i % 2 else 1
            x, y = _punkt(line, t)
            # Bredast en bit upp, spetsig i toppen
            reach = w * 0.5 * part * (0.55 + 0.55 * math.sin(math.pi * min(1, (t - 0.30) * 1.25))) * (1.15 - 0.55 * t) * r.uniform(0.85, 1.12)
            up = tall * 0.10 * r.uniform(0.7, 1.2)
            tip = (x + side * reach, y - up + tall * 0.05)
            knee = (x + side * reach * 0.55, y - up * 1.05)
            stroke(c, [(x, y), knee, tip], 1.9 * (1.25 - t * 0.7), "#6a5a4c", 1.0)
            if i < kala:
                continue
            blobs.append((knee[0], knee[1] + tall * 0.01, reach * 0.34 + 4, tall * 0.045 + 3))
            # Slöjan som hänger från spetsen
            blobs.append((tip[0] - side * reach * 0.06, tip[1] + tall * 0.025, reach * 0.30 + 4, tall * 0.055 + 3))
            for _ in range(3):
                q = r.uniform(0.45, 1.05)
                sloja.append((x + side * reach * q, y - up * (1.05 - 0.4 * abs(q - 0.55)) + tall * 0.03, tall * r.uniform(0.07, 0.17)))
        blobs.append((x1, foot - tall * 0.985, w * 0.075 * part + 4, tall * 0.055 + 2))
        blobs.append((x1 + r.uniform(-3, 3), foot - tall * 0.90, w * 0.13 * part + 4, tall * 0.06 + 2))
    for line, (_, _, _, part) in zip(lines, stammar):
        tw = h * 0.034 * (0.6 + 0.4 * part) + 1.4
        _stam(c, line, tw, tw * 0.22, "#ece6d8", "#b9b1a3", "#fbf6ea", ink=1.0, flare=1.45, rot=0.05)
        # Den gamla barken vid foten är mörk och sprucken, och nävern tar vid i flikar ovanför
        fot = random.Random(int(line[0][0] * 7 + h))
        topp = [(q, foot - h * part * fot.uniform(0.035, 0.062) * (1.25 if j % 2 else 0.7)) for j, q in enumerate((-1.0, -0.55, -0.15, 0.25, 0.65, 1.0))]
        def kant(q: float, y: float) -> tuple[float, float]:
            t = (foot - y) / (h * part)
            x, _ = _punkt(line, t)
            return x + q * (tw * (1 - 0.78 * t ** 0.8)) / 2 * (1 + 0.45 * max(0.0, 1 - t / 0.05) ** 1.6), y
        sockel = [kant(q, y) for q, y in topp] + [kant(1.0, foot - h * part * 0.017), kant(1.0, foot), kant(-1.0, foot), kant(-1.0, foot - h * part * 0.017)]
        flat(c, sockel, "#6d6157", 0.92)
        group_wash(c, [(sockel, "#544840", 0.55)], wet=0.35, amp=0.3)
        # Näver: svarta tvärstreck
        for _ in range(int(h * part / 9)):
            t = r.uniform(0.03, 0.88)
            x, y = _punkt(line, t)
            ww = tw * (1 - 0.72 * t) * 0.5
            a, b = r.uniform(-0.9, 0.1), r.uniform(0.2, 1.0)
            stroke(c, [(x + ww * a, y), (x + ww * b, y + r.uniform(-0.5, 0.7))], r.uniform(0.8, 1.9) * (1.1 - 0.5 * t), "#3b3129", 0.85, amp=0.2)
        for _ in range(5):
            x = line[0][0] + r.uniform(-0.45, 0.45) * tw
            stroke(c, [(x, foot + 0.5), (x + r.uniform(-0.6, 0.6), foot - h * r.uniform(0.02, 0.05))], 1.0, "#352a23", 0.8)
    _krona(c, blobs, BJORK, 5.8, hang=0.6, tight=1.05 * tat, djup=0.66)
    # Riset som hänger: tunna trådar med små löv, det som gör en björk till en björk
    for x, y, ln in sloja:
        sway = r.uniform(-2.5, 2.5)
        stroke(c, [(x, y), (x + sway * 0.4, y + ln * 0.5), (x + sway, y + ln)], 0.6, "#5b5140", 0.7)
        small = []
        for k in range(int(ln / 2.1)):
            t = (k + 0.6) / (ln / 2.1)
            px, py, s = x + sway * t * t, y + ln * t, 1 if k % 2 else -1
            small.append((leaf((px, py), (px + s * r.uniform(1.8, 3.4), py + r.uniform(2.2, 4.4)), 2.7), BJORK[2] if s < 0 and r.random() < 0.62 else BJORK[1] if r.random() < 0.7 else BJORK[0]))
        for p, color in small:
            flat(c, p, color, 0.94)
        group_wash(c, [(p, q, 0.8) for p, q in small], wet=0.3, amp=0.3)
    for x0, *_ in stammar:
        for s in (-1.4, 1.5):
            tuft(c, x0 + s * h * 0.03, foot + 4, 9, GRAS, n=5)


def _bjorkplanta(c: Canvas, cx: float, foot: float, h: float) -> None:
    r = c.rng
    line = [(cx, foot), (cx + r.uniform(-2, 2), foot - h * 0.5), (cx + r.uniform(-3, 3), foot - h)]
    stroke(c, line, 1.6, "#8a7460", 1.0)
    c.ink([(x + 0.8, y) for x, y in line], width=0.6, opacity=0.6)
    leaves = []
    for i in range(int(h * 0.55)):
        t = r.uniform(0.25, 1.0)
        x, y = _punkt(line, t)
        s = r.choice((-1, 1))
        ln = r.uniform(3, 9) * (1.25 - t)
        px, py = x + s * ln, y - ln * 0.3
        stroke(c, [(x, y), (px, py)], 0.6, "#7a6450", 0.8)
        leaves.append((leaf((px, py), (px + s * r.uniform(2, 4), py + r.uniform(1, 5)), 3.2), r.choice([BJORK[1], BJORK[2], BJORK[2], BJORK[0]])))
    for p, color in leaves:
        flat(c, p, color, 0.95)
    group_wash(c, [(p, q, 0.85) for p, q in leaves], wet=0.3, amp=0.3)
    for p, _ in leaves:
        if r.random() < 0.45:
            c.ink(p[1:5], width=0.6, color="#2f3320", opacity=0.55, amp=0.2)


def _bjorkstubbe(c: Canvas, cx: float, foot: float, r0: float, tall: float) -> None:
    r = c.rng
    side = [(cx - r0, foot - tall), (cx - r0 * 1.02, foot - tall * 0.4), (cx - r0 * 1.35, foot + 1), (cx - r0 * 0.3, foot + 3), (cx + r0 * 0.6, foot + 2),
            (cx + r0 * 1.35, foot + 1), (cx + r0 * 1.02, foot - tall * 0.4), (cx + r0, foot - tall)]
    flat(c, side, "#e6dfd0")
    group_wash(c, [(side, "#e9e2d3", 0.9), ([(cx + r0 * 0.1, foot - tall), (cx + r0, foot - tall), (cx + r0 * 1.3, foot + 1), (cx + r0 * 0.2, foot + 2)], "#a89f90", 0.7)], wet=0.35, amp=0.4)
    for _ in range(7):
        x, y = cx + r.uniform(-0.9, 0.7) * r0, foot - tall * r.uniform(0.05, 0.85)
        stroke(c, [(x, y), (x + r.uniform(2, 6), y + r.uniform(-0.4, 0.6))], r.uniform(0.9, 1.8), "#3b3129", 0.85, amp=0.2)
    top = ellipse_points(cx, foot - tall, r0, r0 * 0.5, n=16)
    flat(c, top, "#e3cfa6")
    group_wash(c, [(top, "#ddc597", 0.9)], wet=0.3, amp=0.3)
    for k in (0.66, 0.34):
        c.ink(ellipse_points(cx, foot - tall, r0 * k, r0 * 0.5 * k, n=14), closed=True, width=0.6, color=BARK, opacity=0.6, amp=0.4)
    c.ink(top, closed=True, width=1.1, opacity=0.85, amp=0.4)
    c.ink(side[:4], width=1.1, opacity=0.8, amp=0.4)
    c.ink(side[4:], width=1.4, opacity=0.85, amp=0.4)
    for s in (-1.5, 1.4, 0.3):
        tuft(c, cx + s * r0, foot + 4, 8, GRAS, n=5)


def _lovtrad(c: Canvas, cx: float, foot: float, h: float, w: float, lean: float, colors, bark: tuple[str, str, str], bas: float, size: float,
             bar: tuple[str, int] | None = None) -> None:
    """En asp eller rönn: rak stam och en rund krona av ruskor. bas är var kronan börjar, bar är bärens färg och antal klasar."""
    r = c.rng
    line = [(cx, foot), (cx + lean * 0.3, foot - h * 0.3), (cx + lean * 0.8, foot - h * 0.65), (cx + lean, foot - h * 0.9)]
    top, low = foot - h, foot - h * bas
    blobs = []
    rows = 5
    for i in range(rows):
        t = i / (rows - 1)
        y = low + (top - low) * (0.10 + 0.82 * t)
        half = w / 2 * math.sin(math.pi * (0.22 + 0.68 * t)) ** 0.7
        n = 3 if 0 < i < rows - 1 else 2
        for k in range(n):
            u = (k - (n - 1) / 2) / max(1, (n - 1) / 2) if n > 1 else 0
            x = cx + lean * (0.4 + 0.6 * t) + u * half * 0.62 + r.uniform(-0.08, 0.08) * w
            blobs.append((x, y + r.uniform(-0.03, 0.03) * h, w * r.uniform(0.17, 0.23), h * r.uniform(0.075, 0.10)))
    for x, y, rx, ry in blobs:
        a = _punkt(line, max(0.25, min(1, (foot - y) / (h * 0.9) - 0.16)))
        stroke(c, [a, ((a[0] + x) / 2, (a[1] + y) / 2 - 2), (x, y)], 1.8, BARK, 0.95)
    _stam(c, line, h * 0.040 + 1.5, h * 0.012, *bark)
    for _ in range(9):
        t = r.uniform(0.04, 0.5)
        x, y = _punkt(line, t)
        stroke(c, [(x + r.uniform(-1.5, 1), y), (x + r.uniform(-0.5, 2), y + r.uniform(1, 5))], 0.8, BARK_MORK, 0.55)
    _krona(c, blobs, colors, size)
    if bar:
        for _ in range(bar[1]):
            x, y, rx, ry = r.choice(blobs)
            px, py = x + r.uniform(-0.7, 0.7) * rx, y + r.uniform(-0.2, 0.8) * ry
            for _ in range(r.randint(6, 9)):
                qx, qy = px + r.uniform(-3.4, 3.4), py + r.uniform(-1.8, 2.6)
                flat(c, ellipse_points(qx, qy, 1.25, 1.25, n=7), r.choice([bar[0], bar[0], "#d9874a"]), 0.98)
            c.ink([(px - 3, py + 2.4), (px, py + 3.6), (px + 3, py + 2.2)], width=0.5, color="#5a2417", opacity=0.6, amp=0.2)
    for s in (-1.5, 1.6):
        tuft(c, cx + s * h * 0.03, foot + 4, 9, GRAS, n=5)


def _tall(c: Canvas, cx: float, foot: float, h: float, w: float, lean: float, form: list) -> None:
    """En tall: hög, kal stam, grå nertill och röd som koppar upptill, och en platt krona i moln."""
    r = c.rng
    line = [(cx, foot), (cx - lean * 0.15, foot - h * 0.35), (cx + lean * 0.5, foot - h * 0.68), (cx + lean, foot - h * 0.95)]
    from terrain.rit import GRAN_DJUP, GRAN_LJUS, GRAN_MELLAN
    clouds = []
    # Platta moln i omlott: tätt och välvt upptill, ett par lösa längre ner, aldrig lika på båda sidor
    for t, u, k in form:
        x0, y0 = _punkt(line, min(1, t / 0.95 - 0.05))
        x, y = cx + lean * t + u * w * 0.5 * r.uniform(0.9, 1.1), foot - h * t + r.uniform(-3, 3)
        clouds.append((x, y, w * 0.25 * k + 6, h * 0.050 * k + 4))
        stroke(c, [(x0, y0), ((x0 + x) / 2, (y0 + y) / 2 + 3), (x, y + 2)], 2.6 * (1.4 - t * 0.7), "#9c6239", 1.0)
        c.ink([(x0, y0 + 1.2), ((x0 + x) / 2, (y0 + y) / 2 + 4.2), (x, y + 3)], width=0.7, opacity=0.6)
    # Torra kvistar under kronan
    for _ in range(4):
        x, y = _punkt(line, r.uniform(0.36, 0.60))
        s = r.choice((-1, 1))
        stroke(c, [(x, y), (x + s * r.uniform(6, 13), y - r.uniform(-1, 5))], 1.1, "#7f796b", 0.95)
    tw = h * 0.040 + 1.5
    shape = _stam(c, line, tw, tw * 0.38, "#7b6150", "#57443a", "#9b7f69", flare=1.7)
    # Kopparn i stammens övre halva
    cid = c._id("tall")
    c.defs.append(f'<clipPath id="{cid}"><path d="{smooth_path(shape, True)}"/></clipPath>')
    c.raw(f'<g clip-path="url(#{cid})">')
    # I tre lager, så att kopparn kommer smygande
    for k, (start, tone) in enumerate(((0.36, 0.35), (0.45, 0.45), (0.56, 0.75))):
        group_wash(c, [([(cx - 30, foot - h * (start - 0.02 * k)), (cx + 30, foot - h * (start + 0.03)), (cx + 40, foot - h), (cx - 40, foot - h)], "#c57c43", tone)], wet=1.6, amp=3)
    c.raw("</g>")
    for _ in range(14):
        t = r.uniform(0.03, 0.55)
        x, y = _punkt(line, t)
        stroke(c, [(x + r.uniform(-0.4, 0.4) * tw, y), (x + r.uniform(-0.4, 0.4) * tw, y - r.uniform(3, 7))], 0.8, BARK_MORK, 0.6)
    for x, y, rx, ry in clouds:
        flat(c, [(x + math.cos(k / 14 * 2 * math.pi) * rx * 0.88 * r.uniform(0.78, 1.08), y + 1 + math.sin(k / 14 * 2 * math.pi) * ry * 0.8 * (r.uniform(0.8, 1.2) if k > 7 else 0.75)) for k in range(14)], GRAN_DJUP, 0.92)
    for x, y, rx, ry in clouds:
        needles = []
        for _ in range(int(rx * 2.1)):
            a, d = r.uniform(0, 2 * math.pi), r.random() ** 0.5
            px, py = x + math.cos(a) * rx * d, y + math.sin(a) * ry * d
            up = -math.pi / 2 + (px - x) / rx * 0.9 + r.uniform(-0.5, 0.5)
            ln = r.uniform(5, 8.5)
            sun = -(px - x) / rx * 0.5 - (py - y) / ry * 0.8 + r.uniform(-0.4, 0.4)
            color = "#93a263" if sun > 0.62 else "#6d8450" if sun > 0.05 else GRAN_MELLAN if sun > -0.5 else "#41593a"
            needles.append((leaf((px, py + 2), (px + math.cos(up) * ln, py + 2 + math.sin(up) * ln * 0.8), 2.6, 0.4), color))
        for p, color in needles:
            flat(c, p, color, 0.95)
        group_wash(c, [(p, q, 0.8) for p, q in needles], wet=0.35, grain=1.3, amp=0.3)
        for p, _ in needles:
            if r.random() < 0.22:
                c.ink(p[1:4], width=0.7, color="#232a1c", opacity=0.6, amp=0.2)
    for s in (-1.6, 1.7, 0.3):
        tuft(c, cx + s * tw, foot + 4, 9, GRAS, n=5)


def _enbredd(t: float) -> float:
    """Hur bred en enpelare är vid höjden t: smal vid foten, bredast en tredjedel upp och spetsig som en låga."""
    return 0.55 + 0.45 * math.sin(math.pi * min(1, t / 0.7)) if t < 0.35 else 1.0 * (1 - ((t - 0.35) / 0.65) ** 1.7) + 0.05


def _en(c: Canvas, cx: float, foot: float, h: float, w: float, toppar: int) -> None:
    """En enbuske: en tät, spretig pelare av stickande kvistar, blågrön med gråa bär. toppar är hur många den är."""
    r = c.rng
    spires = []
    for i in range(toppar):
        u = 0 if toppar == 1 else (i / (toppar - 1) - 0.5) * 2
        spires.append((cx + u * w * 0.30, h * (1 - 0.34 * abs(u + 0.25)) * r.uniform(0.94, 1.04), w * (0.52 if toppar == 1 else 0.36)))
    spires.sort(key=lambda s: -s[1])
    for x, tall, half in spires:
        core = []
        for s in (-1, 1):
            edge = [(x + s * half * _enbredd(t) * (1.08 if k % 2 else 0.86), foot - tall * t * 0.97) for k, t in enumerate([i / 10 for i in range(11)])]
            core += edge if s < 0 else edge[::-1]
        flat(c, core, "#2f4638", 0.96)
    for x, tall, half in spires[::-1]:
        twigs = []
        n = int(tall * half / 13)
        for i in range(n):
            t = i / n
            wide = half * (0.06 + _enbredd(t))
            u = r.uniform(-1, 1)
            px, py = x + u * wide * 0.92, foot - tall * t
            a = -math.pi / 2 + u * 0.75 + r.uniform(-0.35, 0.35)
            ln = r.uniform(6, 12) * (1.05 - 0.25 * t)
            sun = -u * 0.8 + (t - 0.45) * 0.7 + r.uniform(-0.45, 0.45)
            color = "#9aad8a" if sun > 0.78 else "#6e8a6c" if sun > 0.22 else "#4c6a54" if sun > -0.4 else "#38533f"
            twigs.append((leaf((px, py), (px + math.cos(a) * ln, py + math.sin(a) * ln), 3.3, 0.38), color, sun))
        for p, color, _ in twigs:
            flat(c, p, color, 0.95)
        group_wash(c, [(p, q, 0.85) for p, q, _ in twigs], wet=0.35, grain=1.4, amp=0.35)
        for p, _, sun in twigs:
            if r.random() < 0.30:
                c.ink(p[1:4] if sun > 0 else p[6:9], width=0.7, color="#22291f", opacity=0.6, amp=0.2)
        for _ in range(int(half / 5)):
            t = r.uniform(0.15, 0.7)
            c.dot(x + r.uniform(-0.6, 0.6) * half, foot - tall * t, 1.4, color=r.choice(["#5b6a86", "#7d8aa3", "#8fa07a"]), opacity=0.95)
    for k in range(5):
        tuft(c, cx + (k / 4 - 0.5) * w * 0.95, foot + 3 + r.uniform(-1, 2), r.uniform(8, 12), GRAS + ["#b0a95a"], n=6)


def _buske(c: Canvas, cx: float, foot: float, w: float, h: float, colors, bar: str | None = None) -> None:
    """Brynets buskar: hassel, sälg och slån, breda och låga, med löv ända ner i gräset."""
    r = c.rng
    for k in range(6):
        u = (k / 5 - 0.5) * 2
        stroke(c, [(cx + u * w * 0.12, foot), (cx + u * w * 0.26, foot - h * 0.45), (cx + u * w * 0.38, foot - h * 0.8)], 1.6, BARK, 0.95)
    blobs = []
    for i, (u, v, k) in enumerate([(-0.66, 0.26, .8), (0.64, 0.24, .8), (0.0, 0.24, .9), (-0.40, 0.52, 1), (0.36, 0.50, 1), (-0.05, 0.72, .95), (0.55, 0.66, .6)]):
        blobs.append((cx + u * w * 0.5 + r.uniform(-3, 3), foot - h * v + r.uniform(-2, 2), w * 0.20 * k + 3, h * 0.20 * k + 3))
    _krona(c, blobs, colors, 7.2)
    if bar:
        for x, y, rx, ry in blobs:
            for _ in range(2):
                qx, qy = x + r.uniform(-0.7, 0.7) * rx, y + r.uniform(-0.3, 0.8) * ry
                for k in range(r.randint(2, 4)):
                    p = ellipse_points(qx + k * 2.4, qy + r.uniform(-1.5, 1.5), 1.4, 1.5, n=7)
                    flat(c, p, bar, 0.98)
    for k in range(6):
        tuft(c, cx + (k / 5 - 0.5) * w * 0.9, foot + 3 + r.uniform(-1, 2), r.uniform(9, 14), GRAS, n=6)


def _ek(c: Canvas, cx: float, foot: float, h: float) -> None:
    """Den gamla eken: kort, grov och ihålig stam, armar som knäcker sig ut åt sidorna, en torr topp och en tung, bred krona."""
    r = c.rng
    tw = h * 0.100
    fork = foot - h * 0.30
    # Grenarna: (vinkelbåge, tjocklek)
    armar = [
        [(cx - tw * 0.2, fork), (cx - h * 0.24, foot - h * 0.40), (cx - h * 0.38, foot - h * 0.36), (cx - h * 0.56, foot - h * 0.44)],
        [(cx - tw * 0.1, fork), (cx - h * 0.16, foot - h * 0.54), (cx - h * 0.30, foot - h * 0.62), (cx - h * 0.38, foot - h * 0.74)],
        [(cx, fork), (cx - h * 0.02, foot - h * 0.56), (cx + h * 0.06, foot - h * 0.72), (cx - h * 0.02, foot - h * 0.90)],
        [(cx + tw * 0.2, fork), (cx + h * 0.20, foot - h * 0.50), (cx + h * 0.28, foot - h * 0.64), (cx + h * 0.42, foot - h * 0.70)],
        [(cx + tw * 0.2, fork + 4), (cx + h * 0.22, foot - h * 0.38), (cx + h * 0.38, foot - h * 0.42), (cx + h * 0.58, foot - h * 0.38)],
    ]
    # Bakre kronan
    bak = [(cx + x * h, foot - y * h, rx * h, ry * h) for x, y, rx, ry in [(-.30, .60, .17, .10), (.02, .74, .20, .11), (.30, .60, .18, .10), (-.12, .56, .16, .09), (.14, .55, .16, .09)]]
    _krona(c, bak, ("#36461f", "#4d6029", "#6c7e3b"), 8.0, tight=0.8, ink=0.15)
    trunk_top = foot - h * 0.27
    # Först allt bläck och sedan all färg i en enda lavering: då syns konturen bara runt hela trädet, och aldrig tvärs över där en
    # arm börjar. Slumptalen dras i samma ordning som när armarna målades en och en, så att kronan inte ritas om.
    former, botten, skuggor = [], [], []
    for arm, w0 in zip(armar, (0.075, 0.070, 0.080, 0.070, 0.066)):
        # Avsmalnande och knotiga, från klykan ut till spetsen
        line = [(cx + (arm[0][0] - cx) * 1.2, trunk_top + 6)] + arm
        up, down = [], []
        for i in range(15):
            t = i / 14
            x, y = _punkt(line, t)
            x2, y2 = _punkt(line, min(1, t + 0.04))
            x1, y1 = _punkt(line, max(0, t - 0.04))
            ln = math.hypot(x2 - x1, y2 - y1) or 1
            nx, ny = -(y2 - y1) / ln, (x2 - x1) / ln
            ww = h * w0 * (1.05 - 0.92 * t) * 0.5 * r.uniform(0.86, 1.16)
            up.append((x + nx * ww, y + ny * ww))
            down.append((x - nx * ww, y - ny * ww))
        former.append(up + down[::-1])
        r.randint(1, 9999)
        under = up if up[7][1] > down[7][1] else down
        farg = wash_paths(c, [(former[-1], "#7a6653", 0.95), (under[2:] + [_punkt(line, 1 - i / 14) for i in range(11)], "#4b3c30", 0.6)], amp=0.6)
        botten.append(farg[0])
        skuggor.append(farg[1])
        c.ink(up, width=2.4, opacity=0.88, amp=0.5)
        c.ink(down, width=2.4, opacity=0.88, amp=0.5)
    trunk = [(cx - tw * 1.35, foot + 3), (cx - tw * 0.72, foot - h * 0.06), (cx - tw * 0.55, foot - h * 0.16), (cx - tw * 0.78, foot - h * 0.27), (cx - tw * 0.95, foot - h * 0.325), (cx - tw * 0.45, foot - h * 0.34),
             (cx - tw * 0.25, foot - h * 0.37), (cx + tw * 0.15, foot - h * 0.38), (cx + tw * 0.55, foot - h * 0.345), (cx + tw * 1.0, foot - h * 0.32), (cx + tw * 0.80, foot - h * 0.27), (cx + tw * 0.60, foot - h * 0.16), (cx + tw * 0.76, foot - h * 0.06), (cx + tw * 1.45, foot + 4), (cx + tw * 0.5, foot + 2), (cx, foot + 5), (cx - tw * 0.6, foot + 2)]
    fid = c._wash_filter(0.5, 0.9)
    # Skuggan till höger på stammen löper ut under armen
    farg = wash_paths(c, [(trunk, "#7a6653", 0.95),
                          ([(cx + tw * 0.92, foot - h * 0.325), (cx + tw * 0.8, foot - h * 0.28), (cx + tw * 0.62, foot - h * 0.14), (cx + tw * 1.3, foot + 3), (cx + tw * 0.1, foot + 3), (cx + tw * 0.12, foot - h * 0.15), (cx + tw * 0.35, foot - h * 0.26)], "#54443a", 0.6),
                          ([(cx - tw * 0.72, foot - h * 0.30), (cx - tw * 0.40, foot - h * 0.25), (cx - tw * 0.18, foot - h * 0.16), (cx - tw * 0.25, foot - h * 0.05), (cx - tw * 0.62, foot - h * 0.03), (cx - tw * 0.50, foot - h * 0.16)], "#a08a72", 0.75)], amp=1.0)
    streck = len(c.body)
    for _ in range(30):
        x, y = cx + r.uniform(-0.62, 0.66) * tw, foot - h * r.uniform(0.01, 0.27)
        stroke(c, [(x, y), (x + r.uniform(-1.5, 1.5), y - r.uniform(5, 13))], r.uniform(0.8, 1.4), BARK_MORK, 0.55, amp=0.7)
    # Hålet, och mossan på sockeln
    hole = ellipse_points(cx + tw * 0.08, foot - h * 0.155, tw * 0.17, h * 0.034, n=12)
    flat(c, hole, "#2a2019")
    c.ink(ellipse_points(cx + tw * 0.08, foot - h * 0.155, tw * 0.24, h * 0.044, n=12), closed=True, width=1.4, color=BARK_MORK, opacity=0.85, amp=0.6)
    group_wash(c, [([(cx - tw * 1.2, foot + 2), (cx - tw * 0.72, foot - h * 0.08), (cx - tw * 0.42, foot - h * 0.12), (cx - tw * 0.4, foot)], MOSSA, 0.9),
                   (ellipse_points(cx + tw * 0.9, foot - 2, tw * 0.3, h * 0.016, n=9), MOSSA_MORK, 0.85)], wet=1.0, amp=1.2)
    ovanpa = c.body[streck:]
    del c.body[streck:]
    c.ink(trunk[:5], width=2.6, opacity=0.9, amp=0.7)
    c.ink(trunk[9:14], width=3.4, opacity=0.92, amp=0.7)
    for shape in [*former, trunk]:
        flat(c, shape, "#6d5a49")
    wash_group(c, fid, botten + farg[:1] + skuggor + farg[1:])
    c.body += ovanpa
    # Den torra toppen sticker upp ur lövet
    for a, b in (((cx - h * 0.02, foot - h * 0.86), (cx - h * 0.05, foot - h * 1.0)), ((cx - h * 0.04, foot - h * 0.93), (cx + h * 0.02, foot - h * 0.985)), ((cx - h * 0.34, foot - h * 0.72), (cx - h * 0.45, foot - h * 0.84))):
        stroke(c, [a, b], 2.4, "#8d8375", 1.0)
        c.ink([(a[0] + 1.2, a[1]), (b[0] + 0.9, b[1])], width=0.8, opacity=0.7)
    fram = [(-.54, .46, .12, .07), (-.38, .42, .10, .055), (-.42, .67, .13, .085), (-.27, .75, .13, .08), (-.57, .56, .09, .06), (-.09, .84, .15, .085), (.09, .90, .11, .06),
            (.22, .78, .14, .085), (.43, .72, .12, .075), (.55, .57, .11, .065), (.60, .42, .12, .065), (.42, .45, .11, .055), (.05, .68, .13, .065), (-.17, .62, .11, .055), (.30, .60, .12, .06)]
    _krona(c, [(cx + x * h, foot - y * h, rx * h, ry * h) for x, y, rx, ry in fram], EK, 8.6, tight=0.95, ink=0.32)
    for k in range(11):
        tuft(c, cx + (k / 10 - 0.5) * tw * 3.6, foot + 6 + r.uniform(-2, 3), r.uniform(9, 15), GRAS, n=6)


def sheet() -> Sheet:
    s = Sheet()
    # Fullvuxna björkar: smal och hög, tvillingstam, lutande, bred, gles
    full = [
        (226, 112, [(0, 5, 3, 1.0)], 1.0, 0), (208, 126, [(-7, -16, -3, 1.0), (8, 20, 4, 0.86)], 1.0, 0), (214, 108, [(0, 20, 6, 1.0)], 1.0, 1),
        (192, 128, [(0, -4, -4, 1.0)], 1.15, 0), (232, 104, [(0, -7, 5, 1.0)], 0.75, 2)]
    for i, (h, w, stammar, tat, kala) in enumerate(full):
        W, H = w + 72, h + 40
        c = s.new(f"bjork_full_{i}", W, H, (W / 2, H - 8), seed=8800 + i)
        _bjork(c, H - 8, h, [(W / 2 + a, W / 2 + b, sway, part) for a, b, sway, part in stammar], w, tat, kala)
    for i, (h, w, lean) in enumerate([(120, 62, 5), (98, 56, -4), (134, 66, 8)]):
        W, H = w + 46, h + 32
        c = s.new(f"bjork_ung_{i}", W, H, (W / 2, H - 7), seed=8820 + i)
        _bjork(c, H - 7, h, [(W / 2, W / 2 + lean, lean * 0.3, 1.0)], w, 0.9)
    for i, h in enumerate([34, 44, 28]):
        c = s.new(f"bjork_planta_{i}", 50, h + 18, (25, h + 10), seed=8830 + i, fx=0.45)
        _bjorkplanta(c, 25, h + 10, h)
        tuft(c, 19, h + 12, 9, GRAS, n=5)
        tuft(c, 32, h + 13, 8, GRAS, n=4)
    for i, (r0, tall) in enumerate([(11, 15), (13, 11)]):
        c = s.new(f"bjork_stubbe_{i}", 56, 46, (28, 35), seed=8840 + i)
        _bjorkstubbe(c, 28, 35, r0, tall)
    for i, (h, w, lean) in enumerate([(214, 104, 5), (196, 98, -6)]):
        W, H = w + 44, h + 28
        c = s.new(f"asp_full_{i}", W, H, (W / 2, H - 8), seed=8850 + i)
        _lovtrad(c, W / 2, H - 8, h, w, lean, ASP, ("#a3a18d", "#74715f", "#c6c4ae"), 0.36, 7.0)
    c = s.new("asp_ung_0", 88, 136, (44, 128), seed=8855)
    _lovtrad(c, 44, 128, 108, 54, 3, ASP, ("#a3a18d", "#74715f", "#c6c4ae"), 0.30, 6.0)
    for i, (h, w, lean) in enumerate([(158, 100, -7), (142, 104, 6)]):
        W, H = w + 44, h + 28
        c = s.new(f"ronn_full_{i}", W, H, (W / 2, H - 8), seed=8860 + i)
        _lovtrad(c, W / 2, H - 8, h, w, lean, RONN, ("#8b7b6a", "#5f5144", "#ab9c89"), 0.40, 6.4, bar=("#c9552f", 12))
    c = s.new("ronn_ung_0", 80, 112, (40, 104), seed=8865)
    _lovtrad(c, 40, 104, 84, 50, -3, RONN, ("#8b7b6a", "#5f5144", "#ab9c89"), 0.32, 5.4)
    former = [
        [(.58, .74, .55), (.70, -.60, .70), (.74, .40, .72), (.80, -.20, .85), (.82, .66, .80), (.87, -.58, .85), (.90, .16, 1.0), (.94, -.22, .9), (.95, .46, .75), (.99, .06, .8)],
        [(.64, -.80, .60), (.72, .52, .75), (.76, -.44, .85), (.81, .12, .8), (.84, .74, .75), (.87, -.70, .8), (.90, .36, .95), (.92, -.24, 1.0), (.98, .08, .85)],
        [(.60, -.56, .5), (.66, .64, .62), (.77, -.66, .75), (.78, .20, .7), (.84, .60, .85), (.87, -.30, 1.0), (.92, .22, .95), (.97, -.12, .85)]]
    for i, (h, w, lean) in enumerate([(238, 112, 9), (220, 120, -12), (204, 104, 5)]):
        W, H = w + 70, h + 34
        c = s.new(f"tall_full_{i}", W, H, (W / 2, H - 8), seed=8870 + i)
        _tall(c, W / 2, H - 8, h, w, lean, former[i])
    c = s.new("tall_ung_0", 100, 138, (50, 130), seed=8875)
    _tall(c, 50, 130, 112, 66, 4, [(.30, -.80, .60), (.34, .75, .62), (.48, .68, .62), (.52, -.66, .66), (.66, .50, .60), (.70, -.46, .60), (.84, .2, .55), (.86, -.2, .5), (.97, 0, .45)])
    for i, (h, w, toppar) in enumerate([(92, 40, 1), (74, 62, 2), (60, 72, 3), (108, 46, 1), (46, 58, 3)]):
        W, H = w + 34, h + 26
        c = s.new(f"en_{i}", W, H, (W / 2, H - 9), seed=8880 + i, fx=0.5)
        _en(c, W / 2, H - 9, h, w, toppar)
    for i, (w, h, colors, bar) in enumerate([(112, 74, BUSKE, None), (92, 62, SALG, None), (124, 84, BUSKE, None), (84, 56, RONN, "#4d5a80")]):
        W, H = w + 40, h + 30
        c = s.new(f"buske_{i}", W, H, (W / 2, H - 9), seed=8890 + i)
        _buske(c, W / 2, H - 9, w, h, colors, bar)
    c = s.new("ek_0", 370, 284, (180, 268), seed=8899, fx=0.7)
    _ek(c, 180, 268, 252)
    return s
