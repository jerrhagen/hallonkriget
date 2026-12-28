"""Jakttornet: ett högt pass på fyra ben av granslanor, med stege, bröstvärn och ett litet tak. Gubben står däruppe."""
from platser.gemensamt import *

OVER = 110
W, D, HOJD = 86, 52, 122              # benens bredd och djup vid marken, och golvets höjd
KX, KY = 0.20, -0.86


def draw():
    c = ark(OVER, 1961)
    h = c.height
    x0, y0 = 192 - W / 2 - 5, h - 192 + 24
    smal = 0.80                       # så mycket smalare det är uppe
    mx, md = W / 2, D / 2

    def P(u, d, v):
        k = 1 - (1 - smal) * min(1.0, v / HOJD)
        return (x0 + mx + (u - mx) * k + KX * (md + (d - md) * k), y0 + KY * (md + (d - md) * k) - v)

    tra, mork = "#a4906f", "#7a684f"
    r = c.rng
    plan(c, 194, h - 178, 104, 56, opacity=0.40)
    with c.bit("mark"):
        c.glaze([P(-6, -2, 0), P(W + 34, 2, 0), P(W + 30, D, 0), P(8, D, 0)], "skugga", opacity=0.45, blur=7)

    def ben(u, d, w, ton):
        a = P(u, d, -4)
        props_sten = ellipse_points(a[0], a[1] - 1, 8, 5, n=11)
        c.fill(props_sten, r.choice(["granit", "#aca69a"]), width=0.9)
        ribbon(c, [P(u, d, 0), P(u, d, HOJD)], w, ton, ink=1.15)
        for v in (30, 66, 98):
            q = P(u, d, v + r.uniform(-6, 6))
            c.dot(q[0] + r.uniform(-1, 1), q[1], 1.0, opacity=0.6)

    fot = lambda u, d: [((P(u, d, 0)[0] - 8, P(u, d, 0)[1]), (P(u, d, 0)[0] + 8, P(u, d, 0)[1]))]  # noqa: E731
    golv = HOJD
    with c.hus("bak", fot=fot(0, D) + fot(W, D)):
        ben(0, D, 5.4, mork)
        ben(W, D, 5.4, mork)
        ribbon(c, [P(0, D, 14), P(W, D, 92)], 3.4, mork, ink=0.85)
        ribbon(c, [P(W, D, 14), P(0, D, 92)], 3.4, mork, ink=0.85)
        ribbon(c, [P(0, 0, 60), P(0, D, 60)], 3.4, mork, ink=0.8)
        ribbon(c, [P(W, 0, 60), P(W, D, 60)], 3.4, mork, ink=0.8)
        # Golvet: undersidan mörk, slanor ovanpå
        q = [P(-9, -7, golv), P(W + 9, -7, golv), P(W + 9, D + 6, golv), P(-9, D + 6, golv)]
        c.fill([(x, y + 5) for x, y in q], mork, width=1.1)
        c.fill(densify(q, True, 8), "#b7a37f", width=1.2)
        with c.clip(densify(q, True, 8)):
            for i in range(1, 7):
                d = -7 + (D + 13) * i / 7
                c.ink([P(-12, d, golv), P(W + 12, d, golv)], width=0.7, opacity=0.6, amp=0.4)
        # Bakre bröstvärnet och takets bakre stolpar
        for u in (0, W):
            ribbon(c, [P(u, D, golv), P(u, D, golv + 97)], 4.4, mork, ink=0.95)
        for v in (12, 24):
            ribbon(c, [P(-3, D, golv + v), P(W + 3, D, golv + v)], 5.2, "#8f7d61", ink=0.8)
        for v in (12, 24):
            ribbon(c, [P(0, 0, golv + v), P(0, D, golv + v)], 4.2, "#8f7d61", ink=0.8)
            ribbon(c, [P(W, 0, golv + v), P(W, D, golv + v)], 4.2, "#8f7d61", ink=0.8)
        ribbon(c, [P(-4, D, golv + 36), P(W + 4, D, golv + 36)], 5.4, tra, ink=0.95)
        # En hornkrona av tappade horn hänger på stolpen, och en kikare
        a, b = P(W, D, golv + 56)
        c.ink([(a, b), (a - 1, b + 6)], width=1.0)
        c.fill([(a - 6, b + 6), (a + 4, b + 6), (a + 5, b + 16), (a + 0.6, b + 16), (a, b + 10), (a - 2, b + 10), (a - 2.6, b + 16), (a - 7, b + 16)], "#4a3f33", width=0.9)
    with c.hus("fram", fot=fot(0, 0) + fot(W, 0)):
        ben(0, 0, 7, tra)
        ben(W, 0, 7, tra)
        ribbon(c, [P(0, 0, 26), P(W, 0, 104)], 4.2, "#94815f", ink=0.95)
        ribbon(c, [P(W, 0, 26), P(0, 0, 104)], 4.2, "#94815f", ink=0.95)
        ribbon(c, [P(-3, 0, golv - 8), P(W + 3, 0, golv - 8)], 5.4, tra, ink=1.0)
        # Bröstvärnet fram: kluvna slanor, och granris instucket så att man syns mindre
        for i, v in enumerate((3, 12, 21, 30)):
            ribbon(c, [P(-6 + r.uniform(-4, 2), -4, golv + v), P(W + 6 + r.uniform(-2, 4), -4, golv + v + r.uniform(-1.4, 1.4))], 7.8, ("#a99574", "#9b8766", "#b3a07e", "#a08c6a")[i], ink=0.95)
        ribbon(c, [P(-9, -5, golv + 37), P(W + 9, -5, golv + 37)], 5.6, "#c0ad89", ink=1.1)
        for u in (-1, W + 1):
            ribbon(c, [P(u, -5, golv - 10), P(u, -5, golv + 97)], 5.0, tra, ink=1.05)
        with c.own_rng("granris"):
            for u, s in ((6, -1), (20, 1), (68, -1), (80, 1)):
                a, b = P(u, -6, golv + 3)
                for k in range(5):
                    t = -1.57 + (k - 2) * 0.42 + 0.15 * s
                    e = (a + 23 * math.cos(t), b + 21 * math.sin(t))
                    c.ink([(a, b), e], width=1.3, color="#4c5a29", amp=0.2)
                    for m in range(2, 8):
                        px, py = a + (e[0] - a) * m / 7, b + (e[1] - b) * m / 7
                        for z in (-0.75, 0.75):
                            c.ink([(px, py), (px + 5 * math.cos(t + z), py + 5 * math.sin(t + z))], width=1.2, color=c.rng.choice(["gran", "#5a7a4c", "gran_mork"]), opacity=0.95, amp=0.1)
        # Taket: ett flackt fall av bräder och papp
        t = golv + 100
        q = [P(-20, -16, t), P(W + 20, -16, t), P(W + 18, D + 12, t + 20), P(-18, D + 12, t + 10)]
        c.fill([q[0], q[1], (q[1][0], q[1][1] + 5), (q[0][0], q[0][1] + 5)], "#7a684f", width=1.0)
        c.fill(densify(q, True, 8), "#74695c", width=1.3)
        with c.clip(densify(q, True, 8)):
            for i in range(1, 8):
                k = i / 8
                c.ink([(q[0][0] + (q[1][0] - q[0][0]) * k, q[0][1]), (q[3][0] + (q[2][0] - q[3][0]) * k, q[3][1])], width=0.75, opacity=0.6, amp=0.4)
            for _ in range(6):
                a, b = r.uniform(q[0][0], q[1][0]), r.uniform(q[3][1], q[0][1])
                c.path(ellipse_points(a, b, r.uniform(6, 13), r.uniform(3, 6), n=12), r.choice(["#8b9a55", "#7d8c4c"]), 0.65)
            c.shade([q[1], q[2], (q[2][0] - 34, q[2][1]), (q[1][0] - 30, q[1][1])], opacity=0.3, blur=6)
        # Stegen upp, lutad mot golvet vid vänstra sidan
        a, b = P(-16, -10, 0), P(4, -8, golv + 10)
        for i in range(1, 12):
            k = i / 12
            x, y = a[0] + (b[0] - a[0]) * k, a[1] + (b[1] - a[1]) * k
            ribbon(c, [(x - 9.5, y + r.uniform(-1, 1)), (x + 9.5, y)], 3.0, "#b9a789", ink=0.8)
        for s in (-9, 9):
            ribbon(c, [(a[0] + s, a[1] + 2), (b[0] + s, b[1])], 3.8, "#c0ad89", ink=1.0)
        c.kast(P(0, 0, 0)[0] - 8, P(W, 0, 0)[0] + 10, y0, golv + 100, golv, djup=40)
        for u, d in ((0, 0), (W, 0), (0, D), (W, D)):
            a = P(u, d, 0)
            c.kast(a[0] - 4, a[0] + 4, a[1], golv)
    props.stone(c, 292, h - 150, s=1.3)
    props.weeds(c, 118, h - 146, n=6)
    props.weeds(c, 276, h - 184, n=6)
    props.split_wood(c, 268, h - 140, n=6, spread=13, s=0.9)
    c.fram = {"bak": P(0, D, 0)[1], "fram": y0}
    c.ihop = "torn"
    c.golv = HOJD
    topp = P(W + 18, D + 12, golv + 110)
    c.stang = (topp[0] - 12, topp[1] + 6)       # vimpeln sitter på taket, så att den syns över skogen
    c.stang_upp = P(W + 18, D + 12, 0)[1] - c.stang[1]
    c.stang_mark = (P(W + 26, 6, 0))
    return c
