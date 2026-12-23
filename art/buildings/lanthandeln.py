"""Lanthandeln, 2×2: skyltfönstret fullt av varor under randig markis. Utanför står det man ska ha med sig hem."""
import math

from husdelar_g3a import awning, tiny_door
from kit import *

ONLY_2X = True


@props.prop
def petrol_pump(p):
    """Bensinpumpen med glaskupa, slang och mätartavla."""
    p.shadow(14, 4)
    p.fill([(-12, 1), (-12, -4), (13, -4), (13, 1)], "granit", width=1.1)
    p.fill([(9, -4), (13, -8), (13, -52), (9, -50)], "falurott_mork", width=1.0)
    p.fill([(-9, -4), (-9, -50), (-6, -55), (6, -55), (9, -50), (9, -4)], "mossa_rod", width=1.35)
    p.fill([(-9, -4), (-9, -20), (9, -20), (9, -4)], "#efe6d2", width=0.9)
    p.ell(0, -40, 6.6, 6.6, "#fbf8f0", width=1.1)
    p.ink([(0, -40), (3.6, -43.6)], width=1.2)
    for i in range(8):
        t = i * math.tau / 8
        p.dot(5 * math.cos(t), -40 + 5 * math.sin(t), 0.6)
    p.fill([(-6, -25), (6, -25), (6, -30), (-6, -30)], "#3f4a4e", width=0.8)
    p.stick((0, -54), (0, -58), 4.5, "#8e9796")
    p.ell(0, -65, 7.6, 7.8, "#f7f1dc", width=1.25)
    p.flat(ellipse_points(-2.6, -68, 2.2, 2.6, n=8), "#ffffff", 0.9)
    p.ink([(9, -44), (18, -40), (20, -22), (15, -8), (11.5, -16), (11, -30)], width=2.4, color="#33302c", opacity=1)
    p.stick((11, -28), (11.5, -36), 2.8, "#8e9796")


@props.prop
def bicycle(p):
    """Någons cykel, med en korg på pakethållaren."""
    p.shadow(28, 3.5)
    for a in (-18, 18):
        p.ink(ellipse_points(a, -11, 10.6, 10.6, n=22), width=2.3, closed=True, color="#3a332c", opacity=1)
        p.ink(ellipse_points(a, -11, 8.6, 8.6, n=20), width=0.6, closed=True, opacity=0.7)
        for i in range(7):
            t = i * math.tau / 7
            p.ink([(a, -11), (a + 8.6 * math.cos(t), -11 + 8.6 * math.sin(t))], width=0.45, opacity=0.6)
    blue = "#4f6f66"
    for a, b in (((-18, -11), (-1, -9)), ((-1, -9), (12, -26)), ((-8, -25), (12, -25)), ((-8, -28), (-1, -9)), ((-18, -11), (-8, -25)), ((18, -11), (12, -32))):
        p.stick(a, b, 2.3, blue, ink=0.75)
    p.ell(-1, -9, 3.2, 3.2, "#8e9796", width=0.9, n=10)
    p.fill([(-14, -29), (-13, -32), (-4, -31.5), (-3, -29.5)], "#6b4a30", width=1.0)
    p.ink([(12, -32), (15, -35), (9, -36), (6, -33)], width=1.8, color="#5a5f5f", opacity=1)
    p.fill([(-28, -24), (-30, -35), (-14, -35), (-16, -24)], "#c39a58", width=1.0)
    for v in (-27.5, -31.5):
        p.ink([(-29, v), (-15, v)], width=0.6)
    for a, k in ((-26, "agg"), (-21.5, "#b9684a"), (-18, "agg")):
        p.ell(a, -36, 3, 2.6, k, width=0.7, n=9)


@props.prop
def broom_barrel(p):
    """Tunna med kvastar och skaft till salu."""
    for a, ln, k in ((-6, 50, 0), (0, 58, 1), (6, 48, 0), (3, 53, 1)):
        lean = a * 0.9
        p.stick((a * 0.6, -22), (a + lean, -ln), 2.2, "#c79a5c", ink=0.75)
        if k:
            p.fill([(a + lean - 2, -ln), (a + lean + 2.4, -ln), (a + lean + 6, -ln - 14), (a + lean - 5, -ln - 14)], "#a87d45", width=0.9)
            for u in (-2, 0.6, 3):
                p.ink([(a + lean + u * 0.4, -ln - 1), (a + lean + u, -ln - 13)], width=0.55)
        else:
            p.ell(a + lean, -ln, 2.2, 2.2, "#c79a5c", width=0.7, n=8)
    props.barrel(p.c, p.x, p.y, s=p.s, water=False)


def _tin(c, x, y, w, h, color, band):
    c.fill([(x - w / 2, y), (x - w / 2, y - h), (x + w / 2, y - h), (x + w / 2, y)], color, width=0.75)
    c.path([(x - w / 2 + 0.6, y - h * 0.35), (x + w / 2 - 0.6, y - h * 0.35), (x + w / 2 - 0.6, y - h * 0.65), (x - w / 2 + 0.6, y - h * 0.65)], band, 0.95)
    c.ink([(x - w / 2, y - h), (x + w / 2, y - h)], width=0.9, amp=0.1)


def _shop_window(c, s, u0, u1, v0, v1):
    """Skyltfönstret: hyllor med burkar och kaffepaket, bröd i korg, korv på krok och en våg på disken."""
    trim = c.f.trim if c.torpet else "#fbf8f0"
    c.fill(s.path([(u0 - 5, v0 - 5), (u1 + 5, v0 - 5), (u1 + 5, v1 + 5), (u0 - 5, v1 + 5)]), trim, width=1.3)
    pane = s.path([(u0, v0), (u1, v0), (u1, v1), (u0, v1)])
    c.path(pane, "#5b4838", 1.0)
    r = c.rng
    with c.clip(pane):
        c.wash(s.path([(u0 + 4, v0 + 8), (u1 - 6, v0 + 8), (u1 - 12, v1 - 6), (u0 + 10, v1 - 6)]), "#c99a52", opacity=0.7, wet=1.2, solid=False)
        h = v1 - v0
        for k, v in enumerate((0.72, 0.40)):
            vv = v0 + h * v
            ribbon(c, s.line((u0, vv), (u1, vv)), 2.6, "#a07c50", ink=0.8)
            u = u0 + 5.5
            i = 0
            while u < u1 - 3:
                x, y = s.at(u, vv + 1.2)
                w = r.uniform(6.5, 9)
                pal = [("mossa_rod", "#f6eeda"), ("emalj_bla", "#f0dfa8"), ("halmgult", "mossa_rod"), ("gron_farg", "#f6eeda"), ("#efe6d2", "#8d4830")]
                a, q = pal[(i * 2 + k) % 5]
                _tin(c, x, y, w, r.uniform(9, 14), a, q)
                u += w + 1.6
                i += 1
        # Golvet i fönstret
        x, y = s.at(u0 + 12, v0)
        props.basket(c, x, y + 1, s=0.78, fill_color="#c98a45")
        x, y = s.at(u0 + 34, v0)
        c.fill([(x - 9, y), (x - 7, y - 5), (x + 7, y - 5), (x + 9, y)], "gron_farg", width=0.9)
        c.line((x, y - 5), (x, y - 13), width=1.6)
        c.line((x - 9, y - 12), (x + 9, y - 14), width=1.4)
        for a, q in ((-9, -12), (9, -14)):
            c.fill([(x + a - 5, y + q), (x + a + 5, y + q), (x + a + 3, y + q + 3.4), (x + a - 3, y + q + 3.4)], "#d9a53c", width=0.8)
        x, y = s.at(u1 - 11, v0)
        props.pan(c, x - 3, y, s=1.15, color="emalj_bla")
        # Korvar från överkanten
        for i in range(3):
            x, y = s.at(u1 - 22 + i * 7, v1 + 1)
            c.ink([(x, y), (x + 0.5, y + 5)], width=0.8)
            c.fill(ellipse_points(x + 0.5, y + 11, 2.7, 6.6, n=10), "#9c4a34", width=0.8)
        c.path(s.path([(u0 + 3, v0), (u0 + 14, v0), (u0 + 40, v1), (u0 + 29, v1)]), "#dbe8ea", 0.20)
        c.path(s.path([(u0 + 19, v0), (u0 + 23, v0), (u0 + 49, v1), (u0 + 45, v1)]), "#dbe8ea", 0.20)
    m = u0 + (u1 - u0) * 0.5
    c.ink(s.line((m, v0), (m, v1)), width=2.4, color=trim, amp=0.3, taper=False, opacity=1, jitter=0.1)
    c.ink(pane, closed=True, width=1.1)
    c.fill(s.path([(u0 - 8, v0 - 8), (u1 + 8, v0 - 8), (u1 + 8, v0 - 4), (u0 - 8, v0 - 4)]), trim, width=1.0)


def draw(faction: str, frame: bool):
    c = Sheet(2, 2, over=82, seed=618, faction=faction, frame=frame)
    b = c.height
    y = b - 64
    c.ground(130, y + 16, 122, 42)
    house = House(x=40, y=y, w=164, d=84, wall=86, rise=52, form="gavel", walls="panel",
                  roof={"torpet": "tegel", "storgarden": "plat"}, base=8, overhang=9, lean=0.02,
                  openings=[Window(82, 96, 24, 21, panes=(2, 2), curtain="#efe6d2")]
                  + ([Gate(56, 82, 56, v=14, leaves=0), Door(142, w=29, h=58)] if frame else [Door(142, w=29, h=57, window=True, style="brad")])
                  + [Window(44, 34, 40, 28, panes=(2, 2), wall="side")],
                  chimneys=[Chimney(0.7, w=15, h=24, d=12, lean={"torpet": -4, "storgarden": 0}, drop=0.2)])
    house.render(c)
    if frame:
        site_clutter(c)
        awning(c, house.front(), 6, 160, 82, out=19, drop=11, color="mossa_rod" if c.torpet else "emalj_bla")
        props.crate(c, 91, y + 20, contents="halmgult", s=0.98)
        return c
    s = house.front()
    with c.own_rng("skyltfonster"):
        _shop_window(c, s, 16, 98, 17, 62)
    awning(c, s, 6, 160, 82, out=19, drop=11, color="mossa_rod" if c.torpet else "emalj_bla")
    if c.torpet:
        tiny_door(c, s, 137, w=11, h=17, color="falurott")
        props.patch(c, house.slopes()[0][1], 44, 40, 24, 18, "rost", 0.12)
    # Lådorna på trappan under fönstret
    props.crate(c, 58, y + 18, contents="pelargon", s=0.98)
    props.crate(c, 91, y + 20, contents="halmgult", s=0.98)
    props.crate(c, 124, y + 18, contents="#9aab4a", s=0.98)
    c.kalla("fjaril", (60, y - 4), "alltid")
    broom_barrel(c, 24, y + 14, s=0.98)
    props.sack(c, 32, y + 40, s=1.0)
    props.sack(c, 52, y + 44, s=0.86, flip=-1)
    if c.torpet:
        bicycle(c, 228, b - 20, s=0.86)
        props.milk_can(c, 226, y + 6, s=0.95)
        props.milk_can(c, 240, y + 11, s=0.9)
    else:
        petrol_pump(c, 232, b - 24, s=1.06)
    return c


def build() -> dict[str, str]:
    return variants("lanthandeln", draw)
