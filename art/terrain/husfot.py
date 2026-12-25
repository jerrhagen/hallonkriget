"""
Husgrunden: det som syns mellan ett hus och marken när huset står i en backe (game/View/HouseStand.cs).

På en småländsk gård planas inte tomten. Huset står på en stenfot som är låg där backen är hög och hög där den faller
undan, och allt annat på tomten står på marken som den är. Husets egen bild har redan en låg fot under väggen; den här
bilden är det som kommer under den.

En bild med rader, och måtten i MATT (skrivs till husfot.json, som spelet läser). De tre första raderna går kant i kant i
sidled:

  torpet       gråsten i ojämna skift, med översta skiftet uppåt mot huset
  storgarden   huggna block
  gras         gräset längs marken framför stenen, på genomskinlig botten
  trappa_*     en trappsten vid dörren, sedd framifrån och lite uppifrån. En lägre sten är samma utan mitten av framsidan
  blick        ren tusch, för strecken i hörnen
  jord         den avbanade marken där ett hus ska stå, innan grunden ligger
"""
from __future__ import annotations

from svglib import Canvas, ellipse_points

from terrain.rit import blade, flat, group_wash, stroke, tuft
from terrain.smasaker import GRAS, GRAS_GUL

W, H = 256, 304
DJUP = 72                       # så hög blir foten som mest
TUSCH = "#3b3029"
# namn: vänster, överkant, bredd, höjd. gras har linjen den står på som femte tal.
MATT = {
    "torpet": [0, 0, W, DJUP],
    "storgarden": [0, 76, W, DJUP],
    "gras": [0, 152, W, 26, 19],
    "trappa_torpet": [168, 208, 72, 42],
    "trappa_storgarden": [168, 256, 72, 42],
    "blick": [244, 188, 8, 8],
    "jord": [0, 208, 160, 96],
}
GRA = ["#a29c93", "#aca69a", "#97918a", "#a49e92", "#b1ab9e", "#9c958b"]
HUGGEN = ["#b3ada2", "#aaa499", "#bab4a8", "#a7a197"]


def _sten(c: Canvas, x: float, y: float, w: float, h: float, tone: str, rund: float) -> None:
    """En sten i foten: fylld, lite ljusare upptill, med tuschkant. rund är hur kullrig den är, i pixlar."""
    r = c.rng
    j = lambda a=0.7: r.uniform(-a, a)  # noqa: E731
    q = [(x + rund + j(), y + 0.7 + j(0.4)), (x + w * 0.5, y + 0.3 + j(0.4)), (x + w - rund + j(), y + 0.7 + j(0.4)),
         (x + w - 0.6, y + h * 0.45 + j()), (x + w - rund * 0.8 + j(), y + h - 0.7 + j(0.4)),
         (x + w * 0.45, y + h - 0.4 + j(0.4)), (x + rund * 0.8 + j(), y + h - 0.7 + j(0.4)), (x + 0.6, y + h * 0.55 + j())]
    flat(c, q, tone)
    flat(c, [(x + w * 0.16, y + h * 0.42), (x + w * 0.22, y + h * 0.17), (x + w * 0.62, y + h * 0.14), (x + w * 0.70, y + h * 0.30)], "#e6dfd2", 0.34)
    flat(c, [(x + w * 0.30, y + h * 0.92), (x + w * 0.72, y + h * 0.66), (x + w * 0.93, y + h * 0.48), (x + w * 0.88, y + h * 0.90)], "#6d5d6b", 0.16)
    c.ink(q, closed=True, width=0.85, opacity=0.66, amp=0.3)


def _skift(c: Canvas, top: float, hojder: list[float], bredd: tuple[float, float], toner: list[str], rund: float) -> None:
    r = c.rng
    y = top
    for k, h in enumerate(hojder):
        bredder = [r.uniform(*bredd) * h for _ in range(round(W / (h * sum(bredd) / 2)))]
        skala = W / sum(bredder)
        x = r.uniform(0, 20) + (k % 2) * bredder[0] * skala * 0.5
        for b in bredder:
            _sten(c, x, y, b * skala, h, r.choice(toner), rund)
            x += b * skala
        y += h


def bild() -> Canvas:
    c = Canvas(W, H, seed=1032, fx=0.6)
    r = c.rng
    fog = lambda namn, tone: c.raw('<rect x="{}" y="{}" width="{}" height="{}" fill="{}"/>'.format(*MATT[namn][:4], tone))  # noqa: E731
    fog("torpet", "#7f786f")
    fog("storgarden", "#8b857b")
    with c.tiled(W, H * 8):                                 # bara i sidled
        y = MATT["torpet"][1]
        _skift(c, y, [13, 14, 14, 15, 16], (0.95, 1.9), GRA, 2.2)
        for _ in range(5):                                  # lite mossa i fogarna
            mx, my = r.uniform(0, W), y + r.uniform(10, DJUP - 6)
            flat(c, ellipse_points(mx, my, r.uniform(4, 8), r.uniform(1.6, 2.6), n=9), "#7d8a4a", 0.55)
        y = MATT["storgarden"][1]
        _skift(c, y, [18, 18, 18, 18], (1.9, 2.9), HUGGEN, 0.9)
        _, topp, _, _, linje = MATT["gras"]
        line, x = topp + linje, 0.0
        while x < W:
            tuft(c, x, line + r.uniform(-1, 2.5), r.uniform(7, 14), GRAS if r.random() < 0.8 else GRAS_GUL, n=r.randint(3, 6),
                 spread=r.uniform(0.3, 0.6), width=r.uniform(1.2, 1.7))
            if r.random() < 0.3:
                blade(c, x + 3, line + 1, r.uniform(9, 15), r.uniform(-5, 5), 1.2, r.choice(GRAS), 0.8)
            x += r.uniform(5, 13)
    for lager in ("torpet", "storgarden"):
        vx, vy, vw, vh = MATT[f"trappa_{lager}"]
        ljus, mork, rund = ("#b7b0a4", "#8f887e", 4) if lager == "torpet" else ("#c1bbaf", "#9a9389", 1)
        a, b, topp, mitt, fot = vx + 3, vx + vw - 3, vy + 2, vy + 15, vy + vh - 1.5
        front = [(a, mitt), (b, mitt), (b - 1, fot - rund * 0.4), (b - 5 - rund, fot), (a + 5 + rund, fot), (a + 1, fot - rund * 0.4)]
        ovan = [(a, mitt), (a + 5 + rund, topp), (b - 4 - rund, topp), (b, mitt), (b - 6, mitt + 0.8), (a + 6, mitt + 0.6)]
        flat(c, front, mork)
        c.ink(front, closed=True, width=1.0, opacity=0.8, amp=0.4)
        flat(c, ovan, ljus)
        c.ink(ovan, closed=True, width=1.0, opacity=0.8, amp=0.4)
        stroke(c, [(a + vw * 0.3, topp + 5), (a + vw * 0.5, topp + 4.2)], 0.6, TUSCH, 0.4)
        stroke(c, [(a + vw * 0.62, topp + 9), (a + vw * 0.74, topp + 8.6)], 0.6, TUSCH, 0.3)
        stroke(c, [(a + 4, mitt + 2.2), (b - 5, mitt + 2.0)], 1.4, "#c9c2b6", 0.45)          # ljuset på kanten
        for x, y in ((0.22, 6), (0.58, 9), (0.8, 5)):
            stroke(c, [(a + vw * x, mitt + y), (a + vw * x + 5, mitt + y + 0.6)], 0.6, TUSCH, 0.35)
    fog("blick", TUSCH)
    vx, vy, vw, vh = MATT["jord"]
    kant = [(vx + vw * (0.5 + 0.46 * x + r.uniform(-0.012, 0.012)), vy + vh * (0.5 + 0.44 * y + r.uniform(-0.02, 0.02)))
            for x, y in [(-1, -0.7), (-0.8, -1), (-0.3, -0.94), (0.2, -1), (0.75, -0.95), (1, -0.65), (0.95, 0), (1, 0.6), (0.8, 0.97), (0.25, 0.92),
                         (-0.35, 1), (-0.85, 0.94), (-1, 0.55), (-0.94, -0.05)]]
    flat(c, kant, "#99805c", 0.96)
    group_wash(c, [(kant, "#99805c", 0.7), (kant[7:12], "#7d6545", 0.5), (kant[1:6], "#b0956c", 0.5)], wet=1.2, grain=1.4, amp=1.5)
    for _ in range(34):                                     # spadtag
        x, y, ln = vx + vw * r.uniform(0.1, 0.88), vy + vh * r.uniform(0.12, 0.84), r.uniform(6, 13)
        stroke(c, [(x, y), (x + ln * 0.4, y - ln * 0.12), (x + ln, y + r.uniform(-1, 1))], r.uniform(0.6, 1.1), r.choice(["#6b5338", "#5a4630", "#b89a6c"]), r.uniform(0.35, 0.6))
    for _ in range(7):
        x, y = vx + vw * r.uniform(0.12, 0.88), vy + vh * r.uniform(0.15, 0.85)
        _sten(c, x, y, r.uniform(4, 8), r.uniform(3, 5), r.choice(GRA), 1.2)
    return c


def build() -> dict[str, str]:
    return {"husfot": bild().to_svg()}
