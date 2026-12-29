"""Kafferepet, 2×2: långbordet dukat under trädet, med koppar åt alla och stolar från hela gården. På faten ligger den mat som finns."""
from husdelar_g3a import APEL, LIND, chair, coffee_pot, crown, cup, dish, ground_plane, jug, plane, plate, stool, stump
from kit import *
from svglib import limb, wobble

ONLY_2X = True

W, D, H = 158, 46, 27            # bordets bredd, djup och höjd


@props.prop
def lantern(p, rope=16):
    """Fotogenlykta som hänger i en gren."""
    with p.part("lykta", (0, -rope - 17), "pendel", grader=5):
        _lykta(p, rope)


def _lykta(p, rope):
    p.ink([(0, -rope - 17), (0.4, -17)], width=0.9)
    p.ink([(-4, -12), (0, -17.5), (4, -12)], width=1.0)
    p.fill([(-4.6, -12), (4.6, -12), (3, -14.5), (-3, -14.5)], "#5a5f5f", width=0.9)
    p.fill([(-4, -2.5), (-4.6, -7), (-3.6, -12), (3.6, -12), (4.6, -7), (4, -2.5)], "#f3dd9a", width=0.95)
    p.ink([(0, -3.5), (0.3, -7.5)], width=1.8, color="#c9772e", opacity=0.9)
    p.fill([(-5, 0), (-4.4, -3), (4.4, -3), (5, 0)], "#5a5f5f", width=0.95)


@props.prop
def keg(p):
    """Ankare med svagdricka på en bock, med tapp."""
    p.shadow(19, 5)
    for a in (-11, 11):
        p.stick((a - 5, 0), (a + 3, -14), 2.8, "#a08f74")
        p.stick((a + 5, 1), (a - 3, -14), 2.8, "#a08f74")
    p.fill([(-15, -12), (-17, -21), (-15, -30), (13, -30), (16, -21), (13, -12)], "#a5835a", width=1.3)
    for a in (-10, 8):
        p.ink([(a, -30), (a - 1.4, -21), (a, -12)], width=2.1, color="blck_ljus")
    for v in (-26, -21, -16.5):
        p.ink([(-15, v), (14, v + 0.3)], width=0.6, opacity=0.6)
    p.ell(-15.4, -21, 4.2, 9, "#c79f6c", width=1.2)
    p.stick((-17, -15.5), (-23, -15), 2.6, "#7d5c30")
    p.ink([(-21, -18), (-21, -14)], width=1.8)
    p.fill([(-25, -3), (-25.5, -9), (-19, -9), (-19.5, -3)], "#e9e2d0", width=0.9)


def _trunk(c, x, y, h):
    """
    Stammen, krokig på Torpet och kalkad på Storgården, och grenarna som växer ur den. Först läggs bläcket runt varje del och
    sedan all färg ovanpå, så att konturen bara syns runt hela trädet och aldrig går tvärs över där en gren börjar.
    """
    r = c.rng
    lean = -11 if c.torpet else 2
    bark = "#8f7b68"
    c.glaze(ellipse_points(x + 8, y + 1, 24, 7, n=14), "skugga", opacity=0.45, blur=3)
    fork = (x + lean, y - h)
    trunk = [(x - 16, y + 3), (x - 9, y - 6), (x - 8 + lean * 0.3 - (3 if c.torpet else 0), y - h * 0.5), (fork[0] - 7.5, fork[1] + 5), (fork[0] - 5, fork[1] - 3),
             (fork[0] + 5, fork[1] - 3), (fork[0] + 7.5, fork[1] + 5), (x + 7 + lean * 0.3 - (2 if c.torpet else 0), y - h * 0.5), (x + 10, y - 6), (x + 18, y + 3), (x + 4, y + 1), (x - 5, y + 2)]
    # Grenarna börjar en bit ner i stammen och är grövst där
    grenar = []
    for a, q in ((-52, -34), (-18, -52), (24, -56), (58, -32)):
        side = 1 if a > 0 else -1
        far = abs(a) > 40
        line = [(fork[0] - lean * 0.12 + side * 0.5, fork[1] + 17), (fork[0] + a * (0.13 if far else 0.16), fork[1] + (1 if far else -5)), (fork[0] + a * 0.5, fork[1] + q * 0.5 + (5 if far else 2)), (fork[0] + a, fork[1] + q)]
        grenar.append(limb(line, [5, 9.5, 6.6, 5.2] if far else [5, 8, 6, 4.8]))
        if not (c.karta and c.frame):
            c.ink(grenar[-1], closed=True, width=2.3, amp=0.4, opacity=0.9)
    c.ink(trunk, closed=True, width=2.8, amp=0.6)
    form = [*grenar, trunk]
    for q in form:
        c.path(q, bark)             # täckande, utan papper under: annars lyser det i kanten mot bläcket
    with c.clip(*form):
        # Ljuset till vänster och skuggan till höger, från rötterna och ut under grenarna
        dx, dy = r.uniform(-0.5, 0.7), r.uniform(-0.4, 0.6)
        c.path(wobble([(x - 17 + dx, y + 4), (x - 8, y + 4), (x - 5 + lean * 0.3, y - h * 0.5), (fork[0] - 3 + dy, fork[1] + 8), (fork[0] - 9, fork[1] + 8), (x - 12 + lean * 0.3, y - h * 0.5)], r, True, amp=0.8, step=6), "#a58d75", 0.3)
        a = r.uniform(1.5, 3.5)
        c.path(wobble([(x + a, y + 5), (x + a - 1 + lean * 0.3, y - h * 0.5), (fork[0] + a - 1, fork[1] + 7), (fork[0] + 7, fork[1] + 1), (fork[0] + 34, fork[1] - 13), (fork[0] + 60, fork[1] - 28), (fork[0] + 66, fork[1] - 18), (fork[0] + 30, fork[1] + 6),
                       (x + 14 + lean * 0.3, y - h * 0.5), (x + 22, y + 5)], r, True, amp=0.8, step=6), "#7a6a72", 0.30, multiply=True)
        for q, bred in ((grenar[0], 0.5), (grenar[1], 0.45), (grenar[2], 0.45)):
            n = len(q) // 2
            under = q[:n] if q[n // 2][1] > q[-1 - n // 2][1] else q[n:][::-1]
            over = q[n:][::-1] if under[0] == q[0] else q[:n]
            under, over = under[4:], over[4:]
            c.path(under + [(u[0] + (o[0] - u[0]) * bred, u[1] + (o[1] - u[1]) * bred) for u, o in zip(under, over)][::-1], "#7a6a72", 0.28, multiply=True)
    with c.clip(trunk):
        if not c.torpet:
            c.wash([(x - 22, y + 6), (x + 24, y + 6), (x + 22, y - h * 0.62), (x - 20, y - h * 0.58)], "vitt_tra", wet=0.7, opacity=0.95)
        for _ in range(13):
            a, q = x + r.uniform(-10, 10), y - r.uniform(0, h)
            c.ink([(a, q), (a + r.uniform(-2, 2), q - r.uniform(6, 14))], width=0.7, opacity=0.55, amp=0.8)
        c.shade([(x + 2, y + 4), (x + 20, y + 4), (x + 14, y - h - 4), (x + 3 + lean, y - h - 4)], opacity=0.4, blur=3)
    if c.torpet:
        c.fill(ellipse_points(x - 3, y - h * 0.42, 4, 5.4, n=12), "morker", width=1.2)      # hålet efter en gren
    return fork


def _table(c, P, frame=False):
    """Långbordet: bockar, skivor och duken som hänger ner fram."""
    a, b, e, g = P(0, 0, H), P(W, 0, H), P(W, D, H), P(0, D, H)
    with c.bit("mark"):
        c.shade([P(-4, -6), P(W + 14, -6), P(W + 16, D * 0.8), P(4, D)], opacity=0.5, blur=4)
    wood = "nytt_tra" if frame else "gratt_tra" if c.torpet else "#c9a878"
    for u in (14, W / 2, W - 14):
        for d in ((D - 6, 4) if frame else (4,)):
            q = P(u, d)
            ribbon(c, [(q[0] - 7, q[1]), (q[0] + 1, q[1] - H)], 4, wood, ink=1.0)
            ribbon(c, [(q[0] + 7, q[1] + 1), (q[0] - 1, q[1] - H)], 4, wood, ink=1.0)
    if frame:
        for i, d in enumerate((36, 24, 12, 0)):
            u1 = W - (0, 6, 44, 0)[i]
            plane(c, [P(-2, d, H), P(u1, d, H), P(u1, d + 9.5, H), P(-2, d + 9.5, H)], ("#e8c994", "nytt_tra", "#d3a968", "nytt_tra")[i])
        q0, q1 = P(-2, 0, H), P(W, 0, H)
        ribbon(c, [(q0[0], q0[1] + 2), (q1[0], q1[1] + 2)], 4, "nytt_tra_mork", ink=0.9)
        return
    cloth = "#f7f0e0" if c.torpet else "#fbf8f0"
    band = "mossa_rod" if c.torpet else "emalj_bla"
    # Högra kortsidan i skugga, sedan framsidans fall med veck
    side = [b, e, (e[0], e[1] + 15), (b[0] + 1, b[1] + 17)]
    c.fill(side, cloth, width=1.1)
    c.shade(side, opacity=0.4, blur=1)
    n = 9
    hem = [(a[0] + (b[0] - a[0]) * i / n, a[1] + 15 + 2.6 * (i % 2) + c.rng.uniform(-0.8, 0.8)) for i in range(n + 1)]
    fall = [a, b] + hem[::-1]
    plane(c, fall, cloth, width=1.25)
    with c.clip(fall):
        for i in range(1, n):
            x, y = hem[i]
            c.shade([(x - 3, y + 3), (x + 2, y + 3), (x + 1, a[1] + 1), (x - 1, a[1] + 1)], opacity=0.28, blur=1.2)
        c.ink([(x, y - 4) for x, y in hem], width=2.0, color=band, opacity=0.9)
        if c.torpet:
            c.ink([(x, y - 7.6) for x, y in hem], width=0.9, color=band, opacity=0.8)
    top = [a, b, e, g]
    plane(c, top, cloth, width=1.35)
    with c.clip(top):
        c.wash([P(8, 6, H), P(W * 0.6, 4, H), P(W * 0.5, D - 6, H), P(20, D - 4, H)], "#efe3c8", opacity=0.5, wet=1.0, solid=False)
        if c.torpet:
            # Rutig duk: tunna band i två riktningar
            for i in range(1, 16):
                u = W * i / 16
                c.ink([P(u, 0, H), P(u, D, H)], width=1.5 if i % 2 else 0.7, color=band, opacity=0.30, amp=0.4)
            for i in range(1, 5):
                d = D * i / 5
                c.ink([P(0, d, H), P(W, d, H)], width=1.5 if i % 2 else 0.7, color=band, opacity=0.30, amp=0.4)
        else:
            c.ink([P(5, 4, H), P(W - 5, 4, H), P(W - 5, D - 4, H), P(5, D - 4, H)], width=1.1, color=band, opacity=0.6, closed=True)


def _spread(c, P):
    """Det som är framdukat, bakifrån och fram: tomma koppar och fat, och maten på faten när den har kommit."""
    band = "mossa_rod" if c.torpet else "emalj_bla"
    pot = "#b9703f" if c.torpet else "emalj_bla"
    at = lambda u, d: P(u, d, H)  # noqa: E731
    mixed = ("#fbf6ea", "#e8c98c", "#cfdccf", "#fbf6ea", "#e3b7a0") if c.torpet else ("#fbf6ea",) * 5
    for i, u in enumerate((14, 46, 78, 112, 142)):
        cup(c, *at(u, 38), s=0.95, color=mixed[i], band=band, coffee=False)
    jug(c, *at(62, 28), s=1.0, color="emalj_bla" if c.torpet else "#fbf6ea")
    for u, d, vara in ((22, 22, "pannkakor"), (88, 24, "knackebrod"), (110, 21, "sylt"), (46, 14, "korv"), (73, 13, "abborre"), (98, 12, "saft")):
        if vara not in ("sylt", "saft"):
            plate(c, *at(u, d), s=1.25, kind="tomt")
        with c.vara(vara, "in"):
            dish(c, *at(u, d), s=1.25, kind=vara)
    with c.vara("kaffe", "in"):
        coffee_pot(c, *at(128, 18), s=1.55, color=pot)
        c.kalla("anga", (at(128, 18)[0] - 21, at(128, 18)[1] - 28), "bord")       # ur pipen
    for i, u in enumerate((14, 42, 78, 104, 146)):
        cup(c, *at(u, 5), s=1.0, color=mixed[(i + 2) % 5], band=band, coffee=False)


def draw(faction: str, frame: bool):
    c = Sheet(2, 2, over=66, seed=427, faction=faction, frame=frame)
    b = c.height
    c.ground(130, b - 74, 121, 62)
    P = ground_plane(38, b - 62)
    ben = [((P(u + k, 4)[0] - 6, P(u, 4)[1] + 1), (P(u + k, 4)[0] + 6, P(u, 4)[1] + 1)) for u in (14, W / 2, W - 14) for k in (-7, 7)]
    # Trädet står bakom bordet
    tx, ty = 92, b - 122
    if c.torpet:
        blobs = [(37, 98, 24, 20), (152, 84, 30, 24), (52, 66, 34, 27), (120, 56, 38, 29), (86, 84, 32, 20), (78, 36, 34, 22), (178, 100, 20, 15)]
    else:
        blobs = [(40, 92, 28, 22), (146, 90, 30, 23), (92, 96, 36, 20), (54, 60, 34, 28), (130, 58, 36, 29), (92, 66, 38, 28), (92, 32, 36, 22)]
        if not frame:
            props.fence_line(c, (22, b - 116), (236, b - 116), h=19)
    with c.bit("sak", (tx, ty), namn="trad"), c.own_rng("trad"):
        _trunk(c, tx, ty, 74)
        with c.part("krona", (tx, ty), "topp", styrka=0.8):
            crown(c, blobs, colors=APEL if c.torpet else LIND, size=8.5, dense=8.0)
            if c.torpet:
                for _ in range(17):
                    x, y, rx, ry = c.rng.choice(blobs)
                    q = ellipse_points(x + c.rng.uniform(-0.8, 0.8) * rx, y + c.rng.uniform(-0.5, 0.9) * ry, 3.1, 3.1, n=9)
                    c.fill(q, c.rng.choice(["#c9543a", "#d0803e", "#c9b34a"]), width=0.7)
    if frame:
        with c.hus("bord", fot=ben, lutar=True), c.own_rng("bord"):
            _table(c, P, True)
        site_clutter(c)
        return c
    with c.bit("sak", (tx, ty), namn="lyktor"):       # de hänger i trädet
        lantern(c, 164, 146, rope=20)
        lantern(c, 30, 140, rope=18)
        if c.torpet:
            lantern(c, 130, 118, rope=16, s=0.9)
    # Stolarna på andra sidan bordet
    seat = "gratt_tra" if c.torpet else "vitt_tra"
    for u in (40, 124):
        chair(c, *P(u, D + 10), back=False, color="gron_farg" if c.torpet and u == 40 else None)
    stool(c, *P(80, D + 13)) if c.torpet else chair(c, *P(82, D + 10), back=False)
    with c.vara("svagdricka", "in"):
        keg(c, 230, b - 92, s=0.98)
    with c.hus("bord", fot=ben, lutar=True):
        with c.own_rng("bord"):
            _table(c, P)
        _spread(c, P)
    # Framsidan: bänk, stol och på Torpet en kubbe
    props.bench(c, 78, b - 34, s=1.12, w=62, color=seat)
    chair(c, 142, b - 32, color="#8c6d4a" if c.torpet else None)
    if c.torpet:
        stump(c, 28, b - 26)
        stool(c, 220, b - 46, color="mossa_rod")
        props.weeds(c, 243, b - 118, n=4, h=10)
        props.basket(c, 232, b - 20, fill_color="#c9543a", s=0.95)
    else:
        chair(c, 28, b - 36)
        chair(c, 228, b - 44)
    return c


def build() -> dict[str, str]:
    return variants("kafferepet", draw)
