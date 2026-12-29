"""Hållplatsen: en liten faluröd kur med bänk vid landsvägen, skylten med bussen på, och cykeln som någon har ställt där."""
from platser.gemensamt import *

OVER = 40


def _i_kuren(c, h):
    """Det som syns i kuren: ryggen av bräder, bänken och en tidtabell."""
    w, d = h.w, 27                   # ryggen syns närmare än den är, annars täcker taket den
    P = h.P
    rygg = [P(3, d - 4, 4), P(w - 3, d - 4, 4), P(w - 3, d - 4, 62), P(3, d - 4, 62)]
    c.fill([P(2, 2, 4), P(w - 2, 2, 4), P(w - 3, d - 4, 4), P(3, d - 4, 4)], "#b39c78", width=0.9)
    for i in range(1, 4):
        c.ink([P(2, 2 + d * i / 4, 4), P(w - 2, 2 + d * i / 4, 4)], width=0.6, opacity=0.55, amp=0.3)
    c.fill([P(2, 2, 4), P(3, d - 4, 4), P(3, d - 4, 62), P(2, 2, h.wall)], "#6d4a3a", width=0.9)
    c.fill(rygg, "#8d6a50", width=0.9)
    with c.clip(rygg):
        for i in range(1, 11):
            u = 3 + (w - 6) * i / 11
            c.ink([P(u, d - 4, 4), P(u, d - 4, 62)], width=0.65, opacity=0.6, amp=0.3)
        c.shade([P(0, d - 4, 46), P(w, d - 4, 46), P(w, d - 4, 64), P(0, d - 4, 64)], opacity=0.55, blur=5)
    # Bänken längs ryggen
    for u in (16, w / 2, w - 16):
        ribbon(c, [P(u, d - 16, 4), P(u, d - 16, 17)], 3.4, "#a08b6c", ink=0.8)
    c.fill([P(7, d - 19, 17), P(w - 7, d - 19, 17), P(w - 7, d - 5, 19), P(7, d - 5, 19)], "#c8b08a", width=1.0)
    c.fill([P(7, d - 19, 14.5), P(w - 7, d - 19, 14.5), P(w - 7, d - 19, 17.5), P(7, d - 19, 17.5)], "#a9916c", width=0.8)
    # Tidtabellen, en lapp med rader som ingen kan läsa på håll, och en glömd väska
    a, b = P(w * 0.24, d - 4, 17)
    c.fill([(a, b), (a + 15, b + 0.6), (a + 14.6, b - 18), (a + 0.4, b - 18.4)], "#f4ecd9", width=0.8)
    for i in range(4):
        c.ink([(a + 3, b - 14.6 + i * 3.5), (a + 11.6, b - 14.4 + i * 3.5)], width=0.8, opacity=0.6, amp=0.2)
    a, b = P(w * 0.68, d - 22, 5)
    c.fill([(a - 10, b), (a + 10, b), (a + 9, b - 12), (a - 9, b - 12)], "#9a6a3e", width=1.0)
    c.ink([(a - 4, b - 12), (a - 3, b - 16), (a + 3, b - 16), (a + 4, b - 12)], width=1.4, amp=0.2)
    for u in (-5, 5):
        c.ink([(a + u, b), (a + u * 0.9, b - 12)], width=1.2, color="#5e3d22", amp=0.1)


@props.prop
def skylten(p, h=104):
    """En rund skylt på en stång med en buss på, som vem som helst förstår på håll."""
    p.shadow(7, 2.4)
    p.stick((0, 1), (0.8, -h), 4.0, "#8a9294", ink=1.0)
    p.fill(ellipse_points(0, 0, 8, 4.5, n=11), "granit", width=0.9)
    cy = -h - 14
    p.ell(0.8, cy, 21, 21, "#e6b93a", width=1.5, n=26)
    p.ink(ellipse_points(0.8, cy, 17.6, 17.6, n=24), width=1.6, closed=True, color="#2f4a5e", opacity=0.95, amp=0.2)
    # Bussen: rund nos, tak och tre fönster
    p.fill([(-11.6, cy + 7), (-12.2, cy - 1), (-10.6, cy - 7.4), (8.6, cy - 7.6), (12.4, cy - 4), (13.6, cy + 2), (13.6, cy + 7)], "#2f4a5e", width=0.6)
    for a in (-9.4, -3.4, 2.6):
        p.fill([(a, cy - 0.4), (a, cy - 5), (a + 4.4, cy - 5), (a + 4.4, cy - 0.4)], "#f4ecd9", width=0.4, ink=False)
    p.fill([(8.4, cy - 0.4), (8.4, cy - 5), (10.2, cy - 4.6), (11.8, cy - 0.4)], "#f4ecd9", width=0.4, ink=False)
    for a in (-6.4, 8.4):
        p.ell(a, cy + 7.4, 3.2, 3.2, "#2b2119", width=0.5, n=12)
        p.ell(a, cy + 7.4, 1.2, 1.2, "#e6b93a", width=0.3, n=8)


@props.prop
def cykel(p, color="#4f6b52"):
    """En damcykel på sitt stöd, med korg på styret."""
    p.shadow(27, 4)
    r = 12.4
    for x in (-19, 19):
        p.ink(ellipse_points(x, -r, r, r, n=22), width=2.5, closed=True, color="#3a322b", opacity=1, amp=0.2)
        p.ink(ellipse_points(x, -r, r - 1.7, r - 1.7, n=20), width=0.7, closed=True, color="#a9b0ac", amp=0.1)
        for i in range(6):
            t = i * math.pi / 6 + 0.2
            p.ink([(x + r * 0.84 * math.cos(t), -r + r * 0.84 * math.sin(t)), (x - r * 0.84 * math.cos(t), -r - r * 0.84 * math.sin(t))], width=0.4, opacity=0.6, amp=0.0)
        p.ell(x, -r, 1.8, 1.8, "#8a9294", width=0.6, n=8)
    ram = lambda *q, w=2.7: (p.ink(q, width=w + 1.1, opacity=0.95, amp=0.0), p.ink(q, width=w, color=color, opacity=1, amp=0.0))  # noqa: E731
    ram((-19, -r), (-2, -r + 1), (-9, -29))
    ram((-19, -r), (-9, -29))
    ram((-2, -r + 1), (6, -17), (12, -32))
    ram((19, -r), (15, -20), (12, -35))
    p.ink([(12, -35), (8, -38.5), (4, -38)], width=2.0, amp=0.1)
    p.ink([(-9, -29), (-10, -33)], width=2.0, amp=0.1)
    p.fill([(-16.5, -33), (-15, -36), (-4, -35), (-6, -32.6)], "#6b4a2c", width=0.9)
    p.ell(-2, -r + 1, 3.6, 3.6, "#8a9294", width=0.8, n=10)
    p.ink([(-19, -r - r - 1.8), (-29, -r - 6), (-31, -r + 3)], width=2.0, color=color, amp=0.1)
    p.fill([(14, -27), (13, -36), (26, -37), (24.4, -27.4)], "#c79a5c", width=1.0)
    for v in (-30, -33):
        p.ink([(14, v), (25, v - 0.4)], width=0.6, opacity=0.6)
    p.ink([(-6, -10), (-8, 0)], width=1.8, amp=0.1)
    lov(p.c, p.x + 19 * p.s * p.flip, p.y - 39 * p.s, 6, toner=("#7f9a4a", "#c9708e", "#fbf6ea", "#f0c93a"), n=14, blad=2.4)


def draw():
    c = ark(OVER, 1959)
    h = c.height
    plan(c, 196, h - 158, 164, 92, color="grus", opacity=0.62)
    kur = House(x=112, y=h - 238, w=128, d=58, wall=66, rise=30, form="langsida", walls="panel", roof="tegel", base=4, overhang=11, seed="kur", openings=[])

    def oppen(k):
        """Framsidan är öppen: två skärmar i sidorna, och resten ser man rakt in i."""
        s = kur.front()
        hal = [s.at(17, 3), s.at(kur.w - 17, 3), s.at(kur.w - 17, 50), s.at(kur.w - 26, 57), s.at(26, 57), s.at(17, 50)]
        c.path(densify(hal, True, 6), "morker", 1.0)
        with c.clip(densify(hal, True, 6)):
            _i_kuren(c, kur)
            c.shade([s.at(10, 44), s.at(kur.w - 10, 44), s.at(kur.w - 10, 66), s.at(10, 66)], opacity=0.45, blur=6)
        for a, b in zip(hal, hal[1:]):
            ribbon(c, [a, b], 4.4, "knutvirke", ink=0.95) if a[1] != b[1] or a[1] < s.at(0, 30)[1] else None

    with c.hus("kur"):
        kur.render(c)
        oppen(kur)
        # Pelargonlådan under gavelfönstret, och en brevlåda på väggen
        g = kur.side()
        a, b = g.at(30, 30)
        c.fill([(a - 6, b), (a + 7, b - 4), (a + 7, b - 18), (a - 6, b - 14)], "#4f6b8a", width=1.0)
        c.ink([(a - 5, b - 11), (a + 6, b - 15)], width=0.8)
    # Mjölkpallen bredvid är bygdens: tomma kannor som ska hem med bussen
    with c.bit("sak", (282, h - 212), (346, h - 212)):
        c.glaze([(282, h - 216), (356, h - 220), (358, h - 206), (284, h - 206)], "skugga", opacity=0.4, blur=3)
        for x in (288, 318):
            ribbon(c, [(x, h - 210), (x, h - 232)], 4.6, "gratt_tra", ink=1.0)
        c.fill(densify([(280, h - 230), (348, h - 230), (354, h - 246), (288, h - 246)], True, 6), "#b3aa96", width=1.2)
        for t in (0.35, 0.68):
            c.ink([(280 + 8 * t, h - 230 - 16 * t), (348 + 6 * t, h - 230 - 16 * t)], width=0.7, opacity=0.6)
        c.fill([(280, h - 230), (348, h - 230), (348, h - 226), (280, h - 226)], "#8f897b", width=0.9)
        for x, y, s in ((304, 237, 1.0), (328, 235, 1.0)):
            props.milk_can(c, x, h - y, s=s)
    skylten(c, 72, h - 206)
    cykel(c, 86, h - 128)
    props.weeds(c, 100, h - 230, n=6)
    props.weeds(c, 254, h - 230, n=5)
    props.stone(c, 356, h - 136, s=1.2)
    props.weeds(c, 346, h - 128, n=5)
    c.fram = {"kur": h - 238}
    c.ihop = None
    c.stang = (346, h - 104)
    return c
