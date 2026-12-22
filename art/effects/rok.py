"""
Röken ur skorstenarna: fyra lösa puffar i akvarell med ett brutet bläckstreck på skuggsidan.
Spelet (game/View/Smoke.cs) låter dem stiga, växa och blekna. 64×64 px, mitten är puffens mitt.
"""
from __future__ import annotations

import math

from svglib import Canvas, ellipse_points

ONLY_2X = True


def _puff(seed: int) -> str:
    c = Canvas(64, 64, seed)
    r = c.rng
    lobes = [(32, 34, 17)]
    turn = r.uniform(0, math.tau)
    for i in range(5):
        a = turn + i * math.tau / 5 + r.uniform(-0.3, 0.3)
        d = r.uniform(9, 13)
        lobes.append((32 + d * math.cos(a), 33 + d * 0.8 * math.sin(a), r.uniform(8, 12)))
    # Puffens ytterkant: längst ut av bollarna åt varje håll
    edge = []
    for i in range(40):
        a = i * math.tau / 40
        dx, dy = math.cos(a), math.sin(a)
        far = 0.0
        for x, y, q in lobes:
            px, py = x - 32, y - 33
            along = px * dx + py * dy
            off = q * q - (px * px + py * py - along * along)
            if off > 0:
                far = max(far, along + math.sqrt(off))
        edge.append((32 + dx * far, 33 + dy * far))
    c.wash(edge, "#e9e2d2", opacity=0.95, wet=0.6, grain=0.8, offset=0.6)
    c.glaze([(x * 0.62 + 32 * 0.38 + 5, y * 0.5 + 33 * 0.5 + 6) for x, y in edge], "#a79f97", opacity=0.45, blur=3)
    c.glaze(ellipse_points(27, 26, 9, 6, n=12), "#fbf6ea", opacity=0.7, blur=2.5)
    # Bläcket syns bara i två bågar, så att puffen inte blir en ballong
    for start, n in ((1, 11), (17, 7), (30, 6)):
        k = start + r.randrange(3)
        c.ink([edge[(k + j) % 40] for j in range(n)], width=1.3, opacity=0.55, amp=0.5)
    return c.to_svg()


def build() -> dict[str, str]:
    return {f"rok_{i}": _puff(700 + i) for i in range(4)}
