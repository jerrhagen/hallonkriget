"""
Det som platserna delar: rutan de ritas i, löv, flaggstångens fot och de små sakerna som ingen gård har.

En plats är tre gånger tre rutor (data/platser.json, room), och gubben hissar vimpeln vid rutan i mitten. Bilden är ett ark ur
byggkitet, så att en plats står i en backe som ett hus gör: husdelarna styvt på sin egen fot, sakerna var för sig på marken.
"""
from __future__ import annotations

import math

from kit import *  # noqa: F403
from kit.sheet import Sheet
from svglib import Point, densify  # noqa: F401

BREDD = 384
MITT = 192                      # rutan i mitten, från vänster och från underkanten


def ark(over: int, seed: int) -> Sheet:
    """Arket för en plats. Ingen av gårdarna äger den, men den är byggd som Torpet: av bygden, för hand och för länge sedan."""
    return Sheet(3, 3, over=over, seed=seed, faction="torpet")


def plan(c, cx, cy, rx, ry, color="jord", opacity=0.42) -> None:
    c.ground(cx, cy, rx, ry, color=color, opacity=opacity, path=False)


def lov(c, x: float, y: float, r: float, toner=("#7f9a4a", "#93ad58", "#6c8740", "#a5bb69"), n: int = 26, blad: float = 3.4) -> None:
    """En lövruska: björkblad i klunga, mörkast i mitten."""
    q = c.rng
    for i in range(n):
        a, k = q.uniform(0, math.tau), math.sqrt(q.random())
        px, py = x + r * k * math.cos(a), y + r * 0.86 * k * math.sin(a)
        s = blad * q.uniform(0.8, 1.25)
        rot = q.uniform(0, math.tau)
        c.path([(px + s * math.cos(rot) , py + s * math.sin(rot)), (px + s * 0.6 * math.cos(rot + 1.6), py + s * 0.6 * math.sin(rot + 1.6)),
                (px - s * math.cos(rot), py - s * math.sin(rot)), (px + s * 0.6 * math.cos(rot - 1.6), py + s * 0.6 * math.sin(rot - 1.6))],
               toner[0 if i < n * 0.3 else q.randrange(len(toner))], 0.95)
        if q.random() < 0.55:
            c.ink([(px - s * math.cos(rot), py - s * math.sin(rot)), (px + s * math.cos(rot), py + s * math.sin(rot))], width=0.6, opacity=0.55, amp=0.1, color="#3f4f27")


def linje(a: Point, b: Point, hang: float, n: int = 12) -> list[Point]:
    """Ett snöre mellan två punkter som hänger ner hang i mitten."""
    return [(a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t + hang * 4 * t * (1 - t)) for t in (i / n for i in range(n + 1))]


@props.prop
def kulort_lykta(p, color="#d0452f", s2=1.0):
    """En rund papperslykta som hänger i ett snöre: (0, 0) är fästet."""
    with p.part("lykta", (0, 0), "pendel", grader=7):
        p.ink([(0, 0), (0, 4)], width=0.8)
        p.ell(0, 11 * s2, 6.6 * s2, 7.4 * s2, color, width=1.0)
        for v in (-3.4, 0, 3.4):
            w = 6.4 * s2 * math.sqrt(max(0.0, 1 - (v / 7.4) ** 2))
            p.ink([(-w, 11 * s2 + v * s2), (0, 11 * s2 + v * s2 + 1.1), (w, 11 * s2 + v * s2)], width=0.55, opacity=0.55, amp=0.1)
        p.flat(ellipse_points(-2.1 * s2, 8.8 * s2, 1.7 * s2, 2.5 * s2, n=8), "#fff3d0", 0.55)
        p.fill([(-2.4, 3.6), (2.4, 3.6), (2.1, 5.2), (-2.1, 5.2)], "#5a4a3b", width=0.6)
        p.fill([(-2.4, 18 * s2 - 0.4), (2.4, 18 * s2 - 0.4), (2, 18 * s2 + 1.4), (-2, 18 * s2 + 1.4)], "#5a4a3b", width=0.6)
