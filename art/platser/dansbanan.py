"""Dansbanan: en låg åttkantig bana av slitna bräder, med räcke, en liten estrad längst bak och kulörta lyktor på snören."""
from platser.gemensamt import *

OVER = 64
CX, CY, RX, RY = 192, 176, 160, 96     # golvets mitt räknat från underkanten, och halvaxlarna
UPP = 11                               # så högt över marken ligger golvet
RACKE = 27
STOLPE = 112
LYKTOR = ("#d0452f", "#e8b93c", "#6b8f5a", "#d98a3a", "#6d8ea0", "#c9708e")


def hornen(c, k=1.0):
    """Banans hörn, från det högra av de främre och motsols sett uppifrån: 0 och 1 är vid ingången."""
    h = c.height
    ut = []
    for i in range(8):
        t = math.pi / 8 + i * math.pi / 4
        ut.append((CX + RX * k * math.cos(t) / math.cos(math.pi / 8) * 0.95, h - CY + RY * k * math.sin(t) / math.cos(math.pi / 8) * 0.95))
    # 0: höger fram-sidan, 1: höger fram, 2: vänster fram, 3: vänster fram-sidan, 4: vänster bak-sidan, 5, 6: bak, 7: höger bak-sidan
    return ut


def _golv(c, q):
    r = c.rng
    top = [(x, y - UPP) for x, y in q]
    # Framkanten: stenplintar och en bräda runt om
    kant = [q[7], q[0], q[1], q[2], q[3], q[4]]
    under = [(x, y - UPP) for x, y in kant] + [(x, y - 1) for x, y in kant[::-1]]
    c.fill(under, "#3f362c", width=1.0)
    for (a, b) in zip(kant, kant[1:]):
        n = max(1, round(math.dist(a, b) / 40))
        for i in range(n + 1):
            t = i / n
            x, y = a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t
            c.fill(ellipse_points(x, y - 1.5, 6.5, 4.4, n=11), r.choice(["granit", "#aca69a", "#97918a"]), width=0.9)
    for (a, b) in zip(kant, kant[1:]):
        ribbon(c, [(a[0], a[1] - UPP + 2.5), (b[0], b[1] - UPP + 2.5)], 6.0, "#8d7a5e" if b[1] > a[1] or b[0] < a[0] else "#9b896c", ink=0.9)
    c.fill(densify(top, True, 6), "#c3a981", width=1.4)
    x0, x1 = min(p[0] for p in top), max(p[0] for p in top)
    y0, y1 = min(p[1] for p in top), max(p[1] for p in top)
    with c.clip(densify(top, True, 6)):
        y = y0
        rad = 0
        while y < y1:
            h = 7.2 + (y - y0) / (y1 - y0) * 1.6
            x = x0 - r.uniform(0, 90)
            while x < x1:
                w = r.uniform(70, 130)
                ton = r.choice(["#cdb48b", "#bfa67d", "#c8ae84", "#b69d76", "#d4bd95", "#c2ab86"])
                c.path([(x, y), (x + w, y), (x + w, y + h), (x, y + h)], ton, 0.85)
                c.ink([(x + w, y + 0.5), (x + w, y + h - 0.5)], width=0.7, opacity=0.6, amp=0.1)
                for a in (3, w - 3):
                    c.dot(x + a, y + h * 0.5, 0.55, opacity=0.55)
                if r.random() < 0.5:
                    a = r.uniform(8, w - 28)
                    c.ink([(x + a, y + h * 0.4), (x + a + r.uniform(10, 26), y + h * 0.45)], width=0.4, opacity=0.35, amp=0.3)
                x += w
            c.ink([(x0, y), (CX, y + r.uniform(-0.5, 0.5)), (x1, y)], width=0.75, opacity=0.62, amp=0.35)
            y += h
            rad += 1
        # Blanknött av alla skor i mitten, och skuggan av räcket och estraden bakom
        c.glaze(ellipse_points(CX, (y0 + y1) / 2 + 10, RX * 0.62, RY * 0.52, n=20), "#ead7ae", opacity=0.5, blur=12)
        c.shade([(x0, y0 - 6), (x1, y0 - 6), (x1 - 40, y0 + 22), (x0 + 40, y0 + 22)], opacity=0.34, blur=6)
        # Några björklöv som har blåst in
        for _ in range(11):
            a, b = r.uniform(x0 + 30, x1 - 30), r.uniform(y0 + 24, y1 - 10)
            c.path(ellipse_points(a, b, 2.4, 1.3, n=7, rot=r.uniform(0, 3)), r.choice(["#a5bb69", "#c9b24d", "#8aa04c"]), 0.95)
    c.ink(densify(top, True, 6), closed=True, width=1.4, amp=0.4)


def _racke(c, a, b, stolpar=2, ny=0.0):
    """Räcket mellan två hörn: en överliggare att luta sig mot, och ett kryss i varje fack. Vitt och grönt som folkparken."""
    x = lambda t: a[0] + (b[0] - a[0]) * t  # noqa: E731
    y = lambda t: a[1] + (b[1] - a[1]) * t - UPP  # noqa: E731
    n = stolpar
    for i in range(n):
        t0, t1 = i / n, (i + 1) / n
        for v0, v1 in ((4, RACKE - 6), (RACKE - 6, 4)):
            ribbon(c, [(x(t0), y(t0) - v0), (x(t1), y(t1) - v1)], 2.3, "vitt_tra", ink=0.75)
    for v, w, ton in ((4, 2.8, "vitt_tra"), (RACKE - 5, 2.4, "vitt_tra")):
        ribbon(c, [(x(0), y(0) - v), (x(1), y(1) - v)], w, ton, ink=0.8)
    for i in range(n + 1):
        t = i / n
        ribbon(c, [(x(t), y(t) + 1), (x(t), y(t) - RACKE + 1)], 3.8, "vitt_tra", ink=0.95)
    ribbon(c, [(x(-0.02), y(-0.02) - RACKE), (x(1.02), y(1.02) - RACKE)], 4.6, "gron_farg", ink=1.05)


def _stolpe(c, p, h=STOLPE, lov_=True):
    """En lyktstolpe i ett hörn, lindad med björklöv. Den kastar sin egen skugga: stolpen, och ruskorna på den."""
    x, y = p[0], p[1] - UPP
    c.kast(x - 3.5, x + 3.5, p[1] + 3, UPP + h, djup=7)
    if lov_:
        for v, bred in ((h - 9, 26), (h * 0.62, 17)):
            c.kast_lina(p, p, UPP + v, UPP + v, bred)
    ribbon(c, [(x, y + 1), (x + c.rng.uniform(-1.5, 1.5), y - h)], 5.2, "#b9ac93", ink=1.1)
    c.fill(ellipse_points(x, y - h - 2.4, 3.6, 3.6, n=12), "halmgult", width=0.9)
    if lov_:
        for v in (0.42, 0.60, 0.80):
            c.ink([(x - 3.4, y - h * v), (x + 3.4, y - h * v - 5)], width=3.0, color="#7f9a4a", opacity=0.9)
        lov(c, x, y - h + 9, 15, n=44, blad=3.8)
        lov(c, x - 2, y - h * 0.62, 9, n=20)


def _snore(c, p0, d0, p1, d1, hang, n, fran=0):
    """
    Snöret med lyktorna, från stolpen i hörnet p0 till den i p1, d0 och d1 högre än fästet i en vanlig stolpe. Var och en hänger och
    svajar för sig, och snöret och lyktorna kastar skugga från där de hänger.
    """
    h0, h1 = UPP + STOLPE - 4 + d0, UPP + STOLPE - 4 + d1
    a, b = (p0[0], p0[1] - h0), (p1[0], p1[1] - h1)
    q = linje(a, b, hang)
    under = lambda t: (p0[0] + (p1[0] - p0[0]) * t, p0[1] + (p1[1] - p0[1]) * t)  # noqa: E731
    upp = lambda t: h0 + (h1 - h0) * t - hang * 4 * t * (1 - t)  # noqa: E731
    for i in range(4):
        c.kast_lina(under(i / 4), under((i + 1) / 4), upp(i / 4), upp((i + 1) / 4))
    c.ink(q, width=1.0, amp=0.2, opacity=0.9)
    r = c.rng
    for i in range(n):
        t = (i + 0.7) / (n + 0.4)
        x, y = a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t + hang * 4 * t * (1 - t)
        kulort_lykta(c, x, y, color=LYKTOR[(fran + i) % len(LYKTOR)], s2=r.uniform(0.95, 1.08))
        c.kalla("lykta", (x, y + 11), "natt")
        (mx, my), v = under(t), upp(t)
        c.kast_lina((mx, my), (mx, my), v - 11, v - 11, 15)


def draw():
    c = ark(OVER, 1958)
    h = c.height
    q = hornen(c)
    plan(c, CX, h - CY + 14, RX + 26, RY + 26)
    with c.bit("mark"):
        c.glaze([(x + 12, y + 4) for x, y in q], "skugga", opacity=0.55, blur=6)
    fram = lambda *p: max(y for _, y in p)  # noqa: E731
    with c.hus("golv", fot=[(q[3], q[2]), (q[2], q[1]), (q[1], q[0])]):
        _golv(c, q)
        # Steget upp vid ingången, en bred planka på två stenar
        c.fill([(q[2][0] + 26, q[2][1] + 7), (q[1][0] - 26, q[1][1] + 7), (q[1][0] - 26, q[1][1] + 2), (q[2][0] + 26, q[2][1] + 2)], "#8d7a5e", width=0.9)
        c.fill([(q[2][0] + 26, q[2][1] + 2), (q[1][0] - 26, q[1][1] + 2), (q[1][0] - 30, q[1][1] - 6), (q[2][0] + 30, q[2][1] - 6)], "#c8ae84", width=1.0)
    # Estraden längst bak, med tak och en rygg av bräder
    ex, ey, ew, ed = 124, h - CY - RY * 0.66 - UPP + 4, 126, 40
    with c.hus("estrad", fot=[(q[5], q[6])]):
        _racke(c, q[4], q[5], 2)
        _racke(c, q[7], q[6], 2)
        c.fill([(ex - 6, ey), (ex + ew + 6, ey), (ex + ew + 6, ey - 13), (ex - 6, ey - 13)], "gron_farg", width=1.2)
        for i in range(1, 12):
            x = ex - 6 + (ew + 12) * i / 12
            c.ink([(x, ey - 1), (x, ey - 12)], width=0.6, opacity=0.6, amp=0.2)
        dx = 0.342 * ed
        golv = [(ex - 6, ey - 13), (ex + ew + 6, ey - 13), (ex + ew + dx, ey - 13 - ed * 0.62), (ex + dx - 4, ey - 13 - ed * 0.62)]
        c.fill(golv, "#c8ae84", width=1.1)
        with c.clip(golv):
            for i in range(1, 5):
                y = ey - 13 - ed * 0.62 * i / 5
                c.ink([(ex - 8, y), (ex + ew + 20, y)], width=0.6, opacity=0.55, amp=0.2)
        by = ey - 13 - ed * 0.62
        rygg = [(ex + dx - 4, by), (ex + ew + dx, by), (ex + ew + dx, by - 58), (ex + dx - 4, by - 58)]
        c.fill(rygg, "#d8cdb2", width=1.1)
        with c.clip(rygg):
            for i in range(1, 15):
                x = rygg[0][0] + (rygg[1][0] - rygg[0][0]) * i / 15
                c.path([(x, by), (x + 8.5, by), (x + 8.5, by - 60), (x, by - 60)], c.rng.choice(["#cfc3a6", "#e0d6bd", "#d3c8ad"]), 0.7)
                c.ink([(x, by), (x, by - 58)], width=0.6, opacity=0.5, amp=0.3)
            c.shade([(rygg[0][0] - 4, by - 62), (rygg[1][0] + 4, by - 62), (rygg[1][0] + 4, by - 40), (rygg[0][0] - 4, by - 40)], opacity=0.5, blur=4)
        # En stol och ett notställ väntar på spelmannen
        sx = ex + ew * 0.70
        c.fill([(sx - 7, ey - 30), (sx + 6, ey - 30), (sx + 8, ey - 34), (sx - 5, ey - 34)], "falurott", width=0.9)
        for a in (-6, 5):
            ribbon(c, [(sx + a, ey - 30), (sx + a, ey - 18)], 2.0, "falurott_mork", ink=0.6)
        for a in (-4, 7):
            ribbon(c, [(sx + a, ey - 33), (sx + a, ey - 52)], 2.0, "falurott", ink=0.6)
        for v in (44, 50):
            ribbon(c, [(sx - 5, ey - v), (sx + 8, ey - v)], 2.4, "falurott", ink=0.6)
        for px in (ex - 3, ex + ew + 3):
            ribbon(c, [(px, ey - 12), (px, ey - 80)], 5.0, "vitt_tra", ink=1.0)
        # Taket: ett flackt fall framåt av tjärpapp, med en krusad list och en klöver av noter på gaveln
        tak = [(ex - 16, ey - 78), (ex + ew + 16, ey - 78), (ex + ew + dx + 8, by - 74), (ex + dx - 12, by - 74)]
        c.fill(tak, "#6d5b52", width=1.3)
        with c.clip(tak):
            for i in range(1, 8):
                a = i / 8
                c.ink([(tak[0][0] + (tak[1][0] - tak[0][0]) * a, tak[0][1]), (tak[3][0] + (tak[2][0] - tak[3][0]) * a, tak[2][1])], width=0.8, opacity=0.55, amp=0.4)
            c.glaze([tak[3], tak[2], (tak[2][0], tak[2][1] + 9), (tak[3][0], tak[3][1] + 9)], "#a99384", opacity=0.6, blur=3)
        n = 14
        x0, x1 = tak[0][0], tak[1][0]
        list_ = [(x0, ey - 80), (x1, ey - 80)]
        for i in range(n):
            a, b = x1 - (x1 - x0) * i / n, x1 - (x1 - x0) * (i + 1) / n
            list_ += [(a, ey - 70), ((a + b) / 2, ey - 65.5), (b, ey - 70)]
        c.fill(list_, "vitt_tra", width=1.0)
        for i in range(n):
            c.dot(x0 + (x1 - x0) * (i + 0.5) / n, ey - 73.5, 1.5, color="gron_farg", opacity=0.95)
        c.kast(ex - 8, ex + ew + 14, ey, 84, djup=30)
        for i in (5, 6):
            _stolpe(c, q[i], STOLPE + 4)
    for namn, a, b, n in (("racke_v", q[4], q[3], 2), ("racke_h", q[7], q[0], 2)):
        with c.hus(namn, fot=[(a, b)]):
            _racke(c, a, b, n)
            _stolpe(c, b, STOLPE - 8)
    for namn, a, b in (("racke_vf", q[3], q[2]), ("racke_hf", q[0], q[1])):
        with c.hus(namn, fot=[(a, b)]):
            _racke(c, a, b, 2)
            _stolpe(c, b)
    # Lyktorna hänger runt banan, från stolpe till stolpe
    with c.hus("lyktor_bak", fot=[(q[4], q[7])]):
        _snore(c, q[5], 4, q[3], -8, 16, 3, 0)
        _snore(c, q[6], 4, q[0], -8, 16, 3, 3)
    with c.hus("lyktor", fot=[(q[2], q[1])]):
        _snore(c, q[3], -8, q[2], 0, 14, 3, 2)
        _snore(c, q[0], -8, q[1], 0, 14, 3, 5)
        _snore(c, q[2], 0, q[1], 0, 17, 4, 1)
    c.fram = {"golv": fram(q[5], q[6]), "estrad": ey + 3, "racke_v": q[3][1], "racke_h": q[0][1], "racke_vf": q[2][1] - 6, "racke_hf": q[1][1] - 6, "lyktor_bak": q[0][1] + 1, "lyktor": q[1][1] + 1}
    c.ihop = "bana"
    c.dack = {"golv": UPP}
    c.stang = (q[0][0] + 14, q[0][1] - 2)
    props.weeds(c, 40, h - 70, n=6)
    props.weeds(c, 346, h - 74, n=5)
    props.crate(c, 344, h - 48, s=0.95)
    props.stone(c, 26, h - 92, s=1.1)
    return c
