"""Kvarndammen: en liten damm med stenvall, en grå skvaltkvarn med hjul där vattnet rinner ut, och en brygga med ett metspö."""
from platser.gemensamt import *

OVER = 40
CX, CY, RX, RY = 212, 232, 158, 98


def _vatten(c, h):
    """Dammen: strandkant, vatten i två toner, näckrosor och speglingar. Allt ligger på marken."""
    r = c.rng
    bas = ellipse_points(CX, h - CY, RX, RY, n=34)
    kant = [(x + 5 * math.sin(i * 1.7) + r.uniform(-2, 2), y + 4 * math.cos(i * 2.3) + r.uniform(-2, 2)) for i, (x, y) in enumerate(bas)]
    ut = lambda k: [(CX + (x - CX) * k, h - CY + (y - h + CY) * k) for x, y in kant]  # noqa: E731
    with c.bit("mark"), c.own_rng("damm"):
        c.wash(ut(1.13), "ang_mork", opacity=0.65, wet=1.2, solid=False)
        c.wash(ut(1.07), "jord_mork", opacity=0.7, wet=1.0, solid=False)
        c.wash(ut(1.0), "vatten", wet=0.9)
        c.ink(ut(1.0), closed=True, width=1.5, amp=0.7, opacity=0.8)
        with c.clip(ut(1.0)):
            c.shade([(x, y) for x, y in ellipse_points(CX, h - CY - RY * 0.95, RX * 1.05, RY * 0.5, n=20)], opacity=0.42, blur=9, color="#4d6473")
            c.glaze(ellipse_points(CX + 20, h - CY + RY * 0.42, RX * 0.62, RY * 0.3, n=20), "vatten_ljus", opacity=0.75, blur=9)
            for _ in range(34):
                a, b, w = r.uniform(CX - RX, CX + RX), r.uniform(h - CY - RY, h - CY + RY), r.uniform(10, 30)
                c.ink([(a, b), (a + w / 2, b + r.uniform(-1, 1)), (a + w, b)], width=0.8, color=r.choice(["vatten_mork", "#eef3f2", "vatten_mork"]), opacity=0.6, amp=0.3)
        # Stenarna i strandkanten
        for i, (x, y) in enumerate(ut(1.04)):
            if r.random() < 0.6:
                s = r.uniform(4, 8.5)
                c.fill([(x + a, y + b) for a, b in ellipse_points(0, 0, s, s * 0.66, n=10)], r.choice(["granit", "#aca69a", "#97918a", "#b1ab9e"]), width=0.9)
        # Näckrosblad, och två som blommar
        for a, b, blom in ((292, 206, 1), (312, 222, 0), (276, 222, 0), (330, 200, 0), (300, 188, 1), (150, 176, 0), (136, 190, 0)):
            x, y = a, h - b
            s = r.uniform(6.5, 9)
            t0 = r.uniform(0, 6)
            q = [(x, y)] + [(x + s * math.cos(t0 + k * 0.56), y + s * 0.56 * math.sin(t0 + k * 0.56)) for k in range(11)]
            c.fill(q, r.choice(["#7f9a4a", "#6c8740", "#8aa552"]), width=0.8)
            if blom:
                for k in range(7):
                    t = k * math.tau / 7
                    c.fill(ellipse_points(x + 3 * math.cos(t), y - 3 + 1.8 * math.sin(t), 2.6, 1.7, n=7, rot=t), "#fbf6ea", width=0.45)
                c.dot(x, y - 3.4, 1.5, color="smorblomma")


@props.prop
def kaveldun(p, n=7, h=34):
    r = p.r
    for i in range(n):
        u = (i - (n - 1) / 2) * 4.4 + r.uniform(-1.5, 1.5)
        k = h * r.uniform(0.7, 1.1)
        s = r.uniform(-5, 5)
        p.ink([(u, 0), (u + s * 0.4, -k * 0.6), (u + s, -k)], width=1.7, color=r.choice(["#6c8740", "#7f9a4a", "#5d7538"]), opacity=0.95)
        if i % 2 == 0:
            p.fill(ellipse_points(u + s * 0.9, -k - 3, 2.2, 6.4, n=10), "#6b4a2c", width=0.8)
            p.ink([(u + s, -k - 9), (u + s, -k - 13)], width=0.8)
        else:
            p.ink([(u + 2, 0), (u + 6 + s, -k * 0.7)], width=1.3, color="#8aa552", opacity=0.9)


def _hjul(c, x, y, r):
    """Vattenhjulet, sett rakt från sidan: två ringar, ekrar och skovlar."""
    tra, mork = "#a08b6c", "#6b5a45"
    with c.part("hjul", (x, y), "snurr", varv=9):
        for i in range(12):
            t = i * math.tau / 12
            a, b = (x + (r - 5) * math.cos(t), y + (r - 5) * math.sin(t)), (x + (r + 3.5) * math.cos(t), y + (r + 3.5) * math.sin(t))
            ribbon(c, [a, b], 7.5, mork, ink=0.8)
        for k, w in ((r, 4.6), (r * 0.62, 3.0)):
            c.ink(ellipse_points(x, y, k, k, n=30), width=w + 1.6, closed=True, opacity=1, amp=0.2)
            c.ink(ellipse_points(x, y, k, k, n=30), width=w, closed=True, color=tra, opacity=1, amp=0.2)
        for i in range(4):
            t = i * math.pi / 4 + 0.2
            ribbon(c, [(x - r * math.cos(t), y - r * math.sin(t)), (x + r * math.cos(t), y + r * math.sin(t))], 3.6, tra, ink=0.8)
        c.fill(ellipse_points(x, y, 5, 5, n=12), "#5d4a36", width=1.0)


def draw():
    c = ark(OVER, 1960)
    h = c.height
    plan(c, 192, h - 170, 172, 112, opacity=0.30)
    _vatten(c, h)
    # Vallen: gråsten i vinkel mellan dammen och kvarnen, med luckan som vattnet går genom
    r = c.rng
    with c.bit("mark"), c.own_rng("backen"):
        # Backen under hjulet rinner ner i ett sankt hörn bland kaveldun
        back = [(104, h - 214), (70, h - 198), (55, h - 164), (62, h - 128), (44, h - 98), (30, h - 82), (34, h - 66), (52, h - 60), (68, h - 70), (74, h - 92), (88, h - 116), (84, h - 156), (112, h - 190)]
        c.wash([(x + (x - 72) * 0.22, y + 2) for x, y in back], "ang_mork", opacity=0.6, wet=1.2, solid=False)
        c.wash(back, "vatten", wet=0.9)
        c.ink(back, closed=True, width=1.1, opacity=0.7, amp=0.8)
        for _ in range(16):
            t = r.uniform(0, 1)
            x, y = 71 - 18 * t * t + r.uniform(-7, 7), h - 192 + 112 * t
            c.ink([(x, y), (x + 1 - 5 * t, y + 9)], width=0.9, color="#eef3f2", opacity=0.8)
        # Vallen av gråsten håller kvar dammen
        for x, y in ((146, 176), (135, 168), (122, 163), (150, 162), (138, 155), (124, 150), (110, 157), (108, 145), (152, 149), (142, 141), (128, 137)):
            s = r.uniform(7.5, 10.5)
            c.fill(ellipse_points(x, h - y, s, s * 0.7, n=11, rot=r.uniform(-0.3, 0.3)), r.choice(["granit", "#aca69a", "#97918a", "#b1ab9e"]), width=1.0)
    # Skvaltkvarnen på fyra stenar över utloppet
    hus = House(x=40, y=h - 212, w=66, d=54, wall=54, rise=30, form="gavel", walls="timmer", roof="torv", base=9, overhang=8, seed="skvalt",
                wall_color="gratt_tra", openings=[Door(40, w=21, h=38, color="#7b6146"), Window(15, 18, 13, 13, panes=(2, 2))])
    with c.hus("kvarn"):
        hus.render(c)
        c.fill([(118, h - 176), (128, h - 176), (127, h - 226), (119, h - 226)], "gratt_tra_mork", width=1.0)
        _hjul(c, 126, h - 206, 30)
        ribbon(c, [(104, h - 206), (129, h - 206)], 5, "#5d4a36", ink=1.0)
        # Rännan som leder vattnet dit
        ribbon(c, [(196, h - 252), (128, h - 239)], 8, "#a08b6c", ink=1.1)
        c.ink([(192, h - 253.5), (130, h - 241)], width=2.6, color="vatten_ljus", opacity=0.95, amp=0.2)
    c.kalla("fors", (142, h - 214), "alltid")
    # Bryggan ut i dammen: där står den som hissar
    P = lambda u, d: (164 + u + 0.10 * d, h - 118 - d)  # noqa: E731
    with c.hus("brygga", fot=[(P(0, 0), P(62, 0))]):
        for u in (4, 58):
            for d in (24, 88):
                a = P(u, d)
                ribbon(c, [(a[0], a[1] + 9), (a[0], a[1] - 9)], 5, "#6b5a45", ink=0.9)
        n = 13
        for i in reversed(range(n)):
            d0, d1 = 104 * i / n, 104 * (i + 1) / n
            j = r.uniform(-2.4, 2.4), r.uniform(-2.4, 2.4)
            q = [P(j[0], d0), P(62 + j[1], d0), P(62 + j[1], d1 - 0.8), P(j[0], d1 - 0.8)]
            q = [(x, y - 5) for x, y in q]
            c.fill(densify(q, True, 8), r.choice(["#b9a789", "#ad9a7b", "#c2b192", "#a89678"]), width=0.95)
        a, b = P(0, 0), P(62, 0)
        c.fill([(a[0], a[1] - 5), (b[0], b[1] - 5), (b[0], b[1]), (a[0], a[1])], "#7f6d54", width=0.9)
    # Metspöet står lutat i en klyka, med flötet ute i dammen
    with c.bit("sak", (222, h - 176), namn="flagpole"):
        ribbon(c, [(226, h - 170), (226, h - 188)], 2.6, "#8d7a5e", ink=0.8)
        c.ink([(214, h - 166), (246, h - 208), (284, h - 246)], width=2.4, color="#5e3d22", amp=0.1, opacity=1)
        c.ink([(284, h - 246), (287, h - 216), (286, h - 196)], width=0.5, amp=0.1, opacity=0.8)
        with c.part("flote", (286, h - 194), "vaj", grader=9, sek=2.6):
            c.fill(ellipse_points(286, h - 192, 2.3, 4.2, n=10), "pelargon", width=0.7)
            c.ink([(286, h - 196), (286, h - 200)], width=1.0)
    c.kalla("ringar", (286, h - 188), "alltid")
    c.kalla("ringar", (320, h - 250), "alltid")
    props.bucket(c, 178, h - 142, s=0.85, water=True)
    kaveldun(c, 352, h - 214, n=8, h=38)
    kaveldun(c, 334, h - 296, n=6, h=30)
    kaveldun(c, 250, h - 330, n=6, h=28)
    kaveldun(c, 372, h - 244, n=5, h=32)
    kaveldun(c, 26, h - 62, n=6, h=30)
    kaveldun(c, 66, h - 52, n=5, h=24)
    props.stone(c, 280, h - 128, s=1.3)
    props.weeds(c, 300, h - 122, n=7)
    props.weeds(c, 116, h - 122, n=5)
    c.fram = {"kvarn": h - 212, "brygga": h - 226}
    c.ihop = None
    c.dack = {"brygga": 5}
    c.stang = (244, h - 128)
    return c
