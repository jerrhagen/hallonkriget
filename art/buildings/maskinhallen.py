"""Maskinhallen, 3×3, bara Storgårdens: välvd plåthall med en stor port, där traktorn står halvfärdig medan den byggs."""
import husdelar_g3c as g
from kit import *

ONLY_2X = True


def _bay(c, s, u0, u1, v0, v1):
    x, y = s.at((u0 + u1) / 2, v0 + 8)
    c.path(s.path([(u0, v0 + 20), (u1, v0 + 20), (u1, v1), (u0, v1)]), "#5b534d", 1.0)
    # Fönster och verktygstavla på bakväggen
    a = s.at(u0 + 14, v0 + 66)
    for i, h in enumerate((16, 13, 18, 11, 15)):
        c.line((a[0] + i * 7, a[1]), (a[0] + i * 7, a[1] + h), width=2.0, color="#a9b2b1")
        c.dot(a[0] + i * 7, a[1] + h, 2.4, color="#8b9496")
    c.line((a[0] - 5, a[1] - 1), (a[0] + 33, a[1] - 1), width=2.2, color="#a57c48")
    # Taljan i sin kedja. Den hänger still: ingen drar i den
    t = s.at(u0 + 62, v1)
    c.ink([(t[0], t[1]), (t[0], t[1] + 26)], width=2.0, color="#a3adad", opacity=1)
    c.fill([(t[0] - 5, t[1] + 14), (t[0] + 5, t[1] + 14), (t[0] + 4, t[1] + 24), (t[0] - 4, t[1] + 24)], "halmgult", width=1.0)
    # Bocken och det som byggs, så länge någon bygger det
    with c.vara("traktor", "arbete"):
        g.tractor(c, x + 6, y, s=0.98)
    with c.vara("skrinda", "arbete"):
        g.wagon_body(c, x + 2, y, s=0.98)
    c.kalla("svets", (x - 48, y - 34))


def draw(faction: str = "storgarden", frame: bool = False):
    c = Sheet(3, 3, over=20, seed=745, faction=faction, frame=frame)
    b = c.height
    y = b - 88
    c.ground(192, y + 20, 186, 56)
    hall = g.ArchHall(x=44, y=y, w=262, d=132, wall=46, rise=88, form="gavel", base=7, overhang=6, seed="hall",
                      openings=[Gate(134, 154, 92, leaves=0, inside=_bay), Window(131, 104, 34, 15, panes=(4, 1)),
                                Window(28, 34, 22, 26, panes=(2, 2)), Window(66, 16, 46, 20, panes=(3, 1), wall="side")])
    hall.render(c)
    if frame:
        site_clutter(c)
        return c
    front = hall.front()
    # Skjutporten, dragen åt höger på sin skena
    a, e = front.at(48, 99), front.at(256, 99)
    leaf = front.path([(212, 3), (254, 3), (254, 96), (212, 96)])
    c.shade([(px + 3, py + 3) for px, py in leaf], opacity=0.4, blur=2)
    with c.own_rng("port"):
        c.wash(leaf, "gra_farg", wet=0.5, offset=0.4)
        with c.clip(leaf):
            for i in range(1, 6):
                c.ink(front.line((212 + i * 7, 3), (212 + i * 7, 96)), width=0.8, opacity=0.6)
        c.ink(leaf, closed=True, width=1.4)
        for p0, p1 in (((214, 10), (252, 10)), ((214, 89), (252, 89)), ((214, 12), (252, 87))):
            ribbon(c, front.line(p0, p1), 3.6, "#fbf8f0", ink=0.8)
    ribbon(c, [a, e], 3.6, g.JARN)
    # Ventilationshuv på taket
    px, py = hall.P(131, 60, hall.wall + hall.rise)
    with c.skede(liv.SKORSTEN, 0.6):
        g.stovepipe(c, px, py + 5, h=22, r=9, color="#a9b0ac")
        c.fill([(px - 15, py - 17), (px, py - 29), (px + 15, py - 17), (px + 9, py - 14.5), (px - 9, py - 14.5)], "#8d9795", width=1.3)
    # Traktorns avgaser går upp genom huven och inte genom gaveln
    with c.pa(front):
        c.kalla("avgas", (px, py - 27))
    # Gården: ett hjul och bensinfaten. Järnet och bräderna lägger spelet dit när de kommer
    g.tractor_wheel(c, 98, b - 26, s=1.3)
    g.drum(c, 330, y + 14)
    g.drum(c, 350, y + 24, color="mossa_rod")
    props.crate(c, 34, y + 14, s=1.05)
    props.bucket(c, 272, b - 34, s=0.95, water=False)
    return c


def build() -> dict[str, str]:
    return variants("maskinhallen", draw, factions=("storgarden",))
