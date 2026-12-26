"""
Landskapet i helsidesbilderna: himmel, skog, fält, gärdsgård, stenmur, snår, gräs och blommor. Allt ritas på en
Ikon-duk (goods/pensel.py) med samma bläck och akvarell som resten av spelet. Koordinater i scenens enheter.
"""
from __future__ import annotations

import math

from goods.pensel import blanda, ljus, mork, oval, stav
from svglib import col, densify, ellipse_points, smooth_path, wobble
from terrain import trad
from terrain.rit import flat, group_wash, leaf, stroke, tuft

W, H = 1280, 720
GRON = ("#7d9149", "#5f7639", "#93a356", "#4e6330")


def yta(c, pts, farg, wet=.8, grain=.9, botten=.18, opacity=1.0) -> None:
    """Akvarell på en botten i samma färg, så att papperet inte lyser fram i kanterna."""
    c.raw(f'<path d="{smooth_path(densify(pts, True, 9), True)}" fill="{ljus(farg, botten)}" opacity="{opacity:.2f}"/>')
    c.wash(pts, farg, wet=wet, grain=grain, solid=False, offset=.4, opacity=opacity)


def lavering(c, pts, farg, opacity=.4, wet=1.4, rund=False) -> None:
    """rund: hörnen slipas av, för en fläck på marken som inte ska synas som en form."""
    for _ in range(3 if rund else 0):
        pts = [(a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t) for a, b in zip(pts, [*pts[1:], pts[0]]) for t in (.25, .75)]
    c.wash(pts, farg, opacity=opacity, wet=wet, solid=False, offset=1)


# --- himlen ---------------------------------------------------------------


def himmel(c, farger, y1=430, fas=0.0) -> None:
    """farger uppifrån och ner. Banden läggs vått i vått ovanpå en grundton, så att himlen är målad och inte tonad."""
    n = len(farger)
    stopp = "".join(f'<stop offset="{i / (n - 1):.2f}" stop-color="{f}"/>' for i, f in enumerate(farger))
    c.raw(f'<defs><linearGradient id="himmel" x1="0" y1="0" x2="0" y2="1">{stopp}</linearGradient></defs>'
          f'<rect width="{W}" height="{y1}" fill="url(#himmel)"/>')
    r = c.rng
    for i in range(10):
        y = y1 * (i + .5) / 10 + r.uniform(-14, 14)
        k = min(n - 2, int(y / y1 * (n - 1)))
        f = blanda(farger[k], farger[k + 1], (y / y1 * (n - 1)) % 1)
        f = ljus(f, .35) if i % 2 else blanda(f, "#8a97a0", .16)
        x0, x1 = r.uniform(-260, 500), r.uniform(700, W + 260)
        tj = r.uniform(12, 34)
        ovan = [(x0 + (x1 - x0) * t / 9, y - tj * math.sin(math.pi * t / 9) ** .5 + 7 * math.sin(t * 1.7 + i + fas)) for t in range(10)]
        under = [(x0 + (x1 - x0) * t / 9, y + tj * .7 * math.sin(math.pi * t / 9) ** .5 + 6 * math.sin(t * 1.3 + i * 2)) for t in range(9, -1, -1)]
        c.glaze(ovan + under, f, .34, 13)


def moln(c, x, y, s=1.0, farg="#fbf5e6", skugga="#b9bcb8") -> None:
    """Ett stackmoln: puffar med platt botten, målade i ett enda drag."""
    r = c.rng
    puffar = [(-46, -4, 26, 14), (-18, -14, 32, 21), (16, -18, 34, 24), (48, -7, 28, 16), (74, 0, 18, 8), (-70, 1, 16, 7), (0, 0, 66, 9)]
    former = [ellipse_points(x + dx * s, y + dy * s, rx * s * r.uniform(.9, 1.1), ry * s) for dx, dy, rx, ry in puffar]
    for p in former:
        flat(c, p, farg, .9)
    for p in former:
        c.wash(p, farg, opacity=.55, wet=1.4, grain=.4, solid=False)
    c.glaze([(x - 74 * s, y + 1 * s), (x - 20 * s, y - 2 * s), (x + 30 * s, y - 3 * s), (x + 84 * s, y + 1 * s), (x + 60 * s, y + 8 * s), (x - 50 * s, y + 8 * s)], skugga, .55, 4 * s)
    for dx, dy, rx, ry in (puffar[1], puffar[2]):
        c.ink([(x + (dx + rx * .82 * math.cos(3.5 + a * .22)) * s, y + (dy + ry * .82 * math.sin(3.5 + a * .22)) * s) for a in range(6)], width=1.1, color="#8c8a84", opacity=.35)


def slojor(c, x, y, b, farg="#fbeccc", n=4) -> None:
    """Tunna kvällsmoln."""
    r = c.rng
    for i in range(n):
        yy, bb, xx = y + i * 9 + r.uniform(-3, 3), b * r.uniform(.4, 1), x + r.uniform(-.3, .3) * b
        c.wash([(xx - bb / 2, yy), (xx - bb * .2, yy - r.uniform(3, 7)), (xx + bb * .25, yy - r.uniform(2, 6)), (xx + bb / 2, yy + 1), (xx + bb * .1, yy + 4), (xx - bb * .3, yy + 3)],
               farg, opacity=.75, wet=1.2, solid=False)


def stjarnor(c, n=60, y1=260) -> None:
    r = c.rng
    for _ in range(n):
        x, y = r.uniform(0, W), r.uniform(6, y1)
        c.dot(x, y, r.uniform(.7, 1.7), "#fff6d8", r.uniform(.5, 1))


def manen(c, x, y, rad=30) -> None:
    c.glaze(ellipse_points(x, y, rad * 2.0, rad * 2.0), "#fff3cf", .22, rad * .5)
    yta(c, ellipse_points(x, y, rad, rad), "#fbf0cf", .4, .6)
    for dx, dy, q in ((-.3, -.2, .22), (.25, .1, .3), (-.05, .45, .18), (.4, -.4, .14)):
        c.glaze(ellipse_points(x + dx * rad, y + dy * rad, q * rad, q * rad * .8), "#c9bd96", .5, 1.5)
    c.ink(ellipse_points(x, y, rad, rad), closed=True, width=1.3, opacity=.5)


def fagel(c, x, y, s=1.0, farg="#4a4540") -> None:
    """En svala långt borta."""
    c.ink([(x - 9 * s, y - 3 * s), (x - 4 * s, y - 5 * s), (x, y), (x + 5 * s, y - 6 * s), (x + 10 * s, y - 5 * s)], width=1.5 * s, color=farg, opacity=.8, amp=.3)


# --- skog och fält --------------------------------------------------------


def as_(c, topp, farg, ner=H, kontur=.9, wet=.9, botten=.18) -> None:
    """En ås eller ett fält: topp är linjen från vänster till höger, som punkter eller som funktion av x."""
    pts = [(x, topp(x)) for x in range(-20, W + 21, 20)] if callable(topp) else topp
    yta(c, [*pts, (pts[-1][0], ner), (pts[0][0], ner)], farg, wet, .9, botten)
    if kontur:
        c.ink(pts, width=kontur, opacity=.55)


def bryn(c, topp, hojd=(26, 52), farger=("#8fa08a", "#728a6a"), x0=-20, x1=W + 20, tuschat=True, tat=1.0) -> None:
    """Ett skogsbryn på håll: granar i två led, med en och annan lövkrona."""
    r = c.rng
    for led, farg in enumerate(farger):
        # En sammanhängande fot, så att himlen inte lyser fram mellan stammarna
        fot = [(x, topp(x) - hojd[0] * (.55 if led == 0 else .25)) for x in range(int(x0), int(x1) + 1, 20)]
        flat(c, [*fot, *[(x, topp(x) + 16) for x, _ in fot[::-1]]], farg)
        former = []
        x = x0 - r.uniform(0, 12)
        while x < x1:
            h = r.uniform(*hojd) * (1.12 if led == 0 else .95)
            b = h * r.uniform(.22, .31)
            y = topp(x) - (hojd[0] * .3 if led == 0 else 0)
            ton = blanda(farg, r.choice(("#5b7350", "#93a27c", farg)), r.uniform(0, .25))
            lov = r.random() < .12
            if lov:
                p = [(x + b * 1.5 * math.cos(a) * r.uniform(.85, 1.1), y - h * .40 + h * .34 * math.sin(a) * r.uniform(.85, 1.1)) for a in [k * math.tau / 11 for k in range(11)]]
                ton = blanda(ton, "#a3ad5e", .3)
            else:
                p = [(x - b, y + 9)]
                steg = 4
                for k in range(steg):
                    t = (k + 1) / (steg + .5)
                    p += [(x - b * (1 - t) - 1.2, y - h * t + h * .07), (x - b * (1 - t) * .62, y - h * t)]
                p.append((x, y - h))
                for k in range(steg - 1, -1, -1):
                    t = (k + 1) / (steg + .5)
                    p += [(x + b * (1 - t) * .62, y - h * t), (x + b * (1 - t) + 1.2, y - h * t + h * .07)]
                p.append((x + b, y + 9))
            flat(c, p, ton)
            if tuschat:
                c.ink(p, closed=lov, width=.85 if led else .6, opacity=.55 if led else .3, amp=.3)
                if led and not lov:
                    for k in range(3):
                        yy = y - h * r.uniform(.1, .7)
                        c.ink([(x + b * .1, yy), (x + b * .5, yy + h * .07)], width=.7, opacity=.4, amp=.2)
            former.append((p, ton))
            x += b * r.uniform(1.0, 1.75) / tat
        group_wash(c, [(p, f, .5) for p, f in former], wet=.4, grain=.9, amp=.4)


def gran(c, x, y, h, lutning=0.0, gles=0.0) -> None:
    trad.gran(c, x, y, h, h * c.rng.uniform(.5, .58), max(7, round(h / 17)), lean=lutning, thin=gles, dead=4)


def lovtrad(c, x, y, h, v=0) -> None:
    """Ett gammalt plommonträd, i valfri storlek. Laven på stammen är en prick på kartan men ett spöke i storformat."""
    s = h / 180
    lav, trad.LAV = trad.LAV, "none"
    try:
        with c.group(f"translate({x},{y}) scale({s:.3f})"):
            trad._plommon(c, 0, 0, 180, v % 3)
    finally:
        trad.LAV = lav


def bjork(c, x, y, h, lut=8.0) -> None:
    """En björk: vit stam med svarta streck och en ljus krona med hängande slöjor."""
    r = c.rng
    b = h * .036
    topp = (x + lut, y - h * .96)
    mitt = (x - lut * .4, y - h * .45)
    stam = [(x - b * 1.5, y + 2), (x - b * .8, y - h * .06), (mitt[0] - b * .6, mitt[1]), (topp[0] - 1.2, topp[1]), (topp[0] + 1.2, topp[1]), (mitt[0] + b * .6, mitt[1]), (x + b * .8, y - h * .06), (x + b * 1.6, y + 3)]
    # Kronan är klungor av blad som hänger ur grenarna
    klungor = []
    for t, u, k in ((.40, -.62, .8), (.44, .70, .8), (.52, -.30, .9), (.56, .38, 1.0), (.60, -.85, .85), (.64, .88, .8), (.70, -.42, 1.0), (.74, .30, 1.0), (.80, -.75, .7),
                    (.84, .62, .75), (.90, -.18, .9), (.99, .12, .7)):
        klungor.append((x + lut * t + u * h * .25, y - h * t, h * .125 * k, h * .105 * k))

    def krona(delar, n, farger):
        for kx, ky, rx, ry in delar:
            c.glaze(ellipse_points(kx, ky + ry * .2, rx * .8, ry * .8), farger[0], .35, 5)
            blad = []
            for _ in range(n):
                a, d = r.uniform(0, math.tau), r.random() ** .6
                px, py = kx + math.cos(a) * rx * d, ky + math.sin(a) * ry * d + (r.random() ** 2) * ry * .7
                ln = r.uniform(5, 8.5) * (h / 280) ** .5
                sol = -(px - kx) / rx * .6 - (py - ky) / ry * .8 + r.uniform(-.4, .4)
                v = math.pi / 2 + r.uniform(-.8, .8)
                blad.append((leaf((px, py), (px + math.cos(v) * ln, py + math.sin(v) * ln), ln * .66, .45), farger[2] if sol > .4 else farger[1] if sol > -.35 else farger[0]))
            for p, f in blad:
                flat(c, p, f, .92)
            group_wash(c, [(p, f, .9) for p, f in blad], wet=.3, grain=1.1, amp=.3)
            for p, _ in blad:
                if r.random() < .22:
                    c.ink(p[1:5], width=.7, color="#2f3320", opacity=.5, amp=.2)
    krona(klungor[::2], 70, ("#5b7038", "#71863f", "#86994c"))
    yta(c, stam, "#efeadd", .3, .6)
    c.glaze([(x + b * .2, y), (mitt[0] + b * .1, mitt[1]), (mitt[0] + b * .7, mitt[1]), (x + b * 1.4, y)], "skugga", .4, 1.5)
    for k in range(11):
        t = r.uniform(.02, .85)
        yy = y - h * t
        xx = x + (mitt[0] - x) * min(1, t / .45) + r.uniform(-.8, .3) * b
        c.ink([(xx, yy), (xx + b * r.uniform(.5, 1.0), yy + r.uniform(-1, 1))], width=r.uniform(1.2, 2.6), opacity=.85, amp=.2)
    c.ink(stam, width=1.5, opacity=.85)
    for kx, ky, rx, _ in klungor:
        t = (y - ky) / h
        p0 = (x + lut * t * .7, y - h * (t - .07))
        c.ink([p0, ((p0[0] + kx) / 2, min(p0[1], ky) - 2), (kx, ky)], width=1.4, opacity=.75)
    krona(klungor[1::2], 64, ("#647a3b", "#8a9d4d", "#b1bd68"))


def buske(c, x, y, b, h, farger=("#4f632f", "#74883f", "#a3af60"), n=None) -> None:
    c.glaze(ellipse_points(x, y - h * .35, b * .42, h * .36), "#3f4f28", .8, 5)
    trad._lov(c, x, y - h * .45, b * .5, h * .5, n or round(b * h / 26), 9, farger)
    for k in range(5):
        tuft(c, x + (k / 4 - .5) * b * .8, y + 3, 11, GRON, n=5)


def strack(c, y0, y1, n, farg="ang_mork", hojd=(5, 11), x0=0, x1=W, opacity=.65) -> None:
    """Korta grässtreck över en yta. Längre ner är de större."""
    r = c.rng
    for _ in range(n):
        x = r.uniform(x0, x1)
        t = r.random() ** .8
        y = y0 + (y1 - y0) * t
        h = r.uniform(*hojd) * (.55 + .8 * t)
        c.line((x, y), (x + r.uniform(-3, 4), y - h), width=1 + .5 * t, color=farg, opacity=opacity * r.uniform(.6, 1))


def angsmark(c, topp, farg="ang", y1=H, strak=240, fas=0.0) -> None:
    """En hel äng: grundton, vandrande ljusa och mörka fläckar, strån och små tuvor."""
    as_(c, topp, farg, wet=1.2)
    r = c.rng
    y0 = topp(W / 2) if callable(topp) else sum(p[1] for p in topp) / len(topp)
    for i in range(13):
        t = (i + .5) / 13
        y = y0 + 14 + (y1 - y0) * t ** 1.2
        x, b, h = r.uniform(-60, W + 60), r.uniform(170, 420), r.uniform(6, 15) * (1 + 1.6 * t)
        f = (ljus(farg, .30), mork(farg, .16), blanda(farg, "#c9b45e", .35), blanda(farg, "#4e6b3a", .35))[i % 4]
        lavering(c, [(x - b / 2, y), (x - b * .2, y - h), (x + b * .25, y - h * .8), (x + b / 2, y), (x + b * .15, y + h), (x - b * .3, y + h * .8)], f, .42, 1.8)
    strack(c, y0 + 8, y1, strak, blanda(farg, "#3f5a2c", .45))
    tuvor(c, y0 + 20, y1 - 10, round(strak / 9), (6, 13), (mork(farg, .2), "#7d9149", "#5f7639"))


def tuvor(c, y0, y1, n, storlek=(10, 22), farger=GRON, x0=0, x1=W) -> None:
    r = c.rng
    for y, x in sorted((r.uniform(y0, y1), r.uniform(x0, x1)) for _ in range(n)):
        tuft(c, x, y, r.uniform(*storlek), farger, n=r.randint(5, 9), width=2.0)


def blommor(c, y0, y1, n, slag=("prastkrage", "smorblomma", "blaklocka", "klover"), x0=0, x1=W, s=1.0) -> None:
    r = c.rng
    for y, x in sorted((r.uniform(y0, y1), r.uniform(x0, x1)) for _ in range(n)):
        k = r.choice(slag)
        z = s * (.7 + .6 * (y - y0) / max(1, y1 - y0)) * r.uniform(.85, 1.15)
        ner = r.uniform(9, 16) * z
        c.ink([(x + r.uniform(-2, 2), y + ner), (x, y)], width=1.2 * z, color="#5f7639", opacity=.9, amp=.4)
        if k == "blaklocka":
            for dx, dy in ((0, 0), (5, 4), (-4, 6)):
                flat(c, [(x + (dx - 2.6) * z, y + (dy - 2) * z), (x + (dx + 2.6) * z, y + (dy - 2) * z), (x + (dx + 3.4) * z, y + (dy + 4) * z), (x + dx * z, y + (dy + 2.6) * z), (x + (dx - 3.4) * z, y + (dy + 4) * z)],
                     r.choice(("#7d8cc8", "#6a78b8")))
        elif k == "klover":
            c.dot(x, y, 4.2 * z, "#b8607e", 1)
            for _ in range(5):
                c.dot(x + r.uniform(-2.6, 2.6) * z, y + r.uniform(-2.6, 2) * z, 1.2 * z, "#e0a4b8", 1)
        else:
            blad, mitt, n_ = ("prastkrage", "smorblomma", 8) if k == "prastkrage" else ("smorblomma", "#c98f1e", 5)
            rr = 4.2 if k == "prastkrage" else 2.4
            for i in range(n_):
                a = i * math.tau / n_ + r.random() * .3
                c.dot(x + rr * z * math.cos(a), y + rr * .8 * z * math.sin(a), 1.9 * z, blad, 1)
            c.dot(x, y, 1.9 * z, mitt, 1)


def vassa(c, x, y, n=14, h=40, b=60) -> None:
    r = c.rng
    for _ in range(n):
        xx = x + r.uniform(-b / 2, b / 2)
        hh = h * r.uniform(.6, 1)
        c.ink([(xx, y), (xx + r.uniform(-3, 3), y - hh * .6), (xx + r.uniform(-8, 8), y - hh)], width=2, color=r.choice(("#8a9a4e", "#6f8340", "#b0a45a")), opacity=.95)


def vag(c, vanster, hoger, farg="#d3bd8c", hjulspar=True) -> None:
    """En grusväg mellan två linjer, uppifrån och ner."""
    yta(c, [*vanster, *hoger[::-1]], farg, .9, 1.2)
    c.ink(vanster, width=1.1, opacity=.5)
    c.ink(hoger, width=1.3, opacity=.6)
    if hjulspar:
        for t in (.28, .7):
            mitt = [(a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t) for a, b in zip(vanster, hoger)]
            c.ink(mitt, width=5, color="#b59d6c", opacity=.45, amp=2)
        mitt = [(a[0] + (b[0] - a[0]) * .5, a[1] + (b[1] - a[1]) * .5) for a, b in zip(vanster, hoger)]
        for x, y in densify(mitt, False, 14):
            if c.rng.random() < .7:
                tuft(c, x + c.rng.uniform(-4, 4), y, c.rng.uniform(4, 9), GRON, n=4, width=1.4)
    r = c.rng
    for _ in range(40):
        i = r.randrange(len(vanster) - 1)
        t, u = r.random(), r.random()
        a = [vanster[i][k] + (vanster[i + 1][k] - vanster[i][k]) * t for k in (0, 1)]
        b = [hoger[i][k] + (hoger[i + 1][k] - hoger[i][k]) * t for k in (0, 1)]
        c.dot(a[0] + (b[0] - a[0]) * u, a[1] + (b[1] - a[1]) * u, r.uniform(.8, 2), r.choice(("#a08a5e", "#efe0b8", "#8d7a56")), .7)


# --- stängsel -------------------------------------------------------------


def _lerp(a, b, t):
    return a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t


def gardsgard(c, a, b, h, h2=None, tat=1.0, farg="#a99d8b", brott=()) -> None:
    """
    En riktig gärdsgård: störar i par, och sneda slanor mellan dem, bundna med vidjor. a och b är foten i ändarna,
    h och h2 höjden där. brott: avsnitt (0-1) där slanorna ligger ner.
    """
    r = c.rng
    h2 = h2 or h
    ln = math.dist(a, b)
    n = max(2, round(ln / (h * .82) * tat))
    fot = [_lerp(a, b, i / n) for i in range(n + 1)]
    hojd = [h + (h2 - h) * i / n for i in range(n + 1)]

    def ar_bruten(t):
        return any(p <= t <= q for p, q in brott)

    # Bakre störarna
    for (x, y), hh in zip(fot, hojd):
        c.form(stav((x + hh * .055, y - hh * .05), (x + hh * .03, y - hh * r.uniform(1.02, 1.14)), hh * .05, hh * .034), mork(farg, .12), 1.2, skugga=None)
    # Slanorna: varje slana ligger på snedden över två och ett halvt fack.
    slanor = []
    m = max(4, round(ln / (h * .30) * tat))
    for i in range(-3, m + 1):
        t0 = i / m
        t1 = t0 + 2.5 / n * r.uniform(.92, 1.1)
        if t1 < .02 or t0 > .985:
            continue
        t0c, t1c = max(0.0, t0), min(1.0, t1)
        if ar_bruten((t0c + t1c) / 2):
            continue
        q0, q1 = (t0c - t0) / (t1 - t0), (t1c - t0) / (t1 - t0)
        ha, hb = h + (h2 - h) * t0c, h + (h2 - h) * t1c
        p0, p1 = _lerp(a, b, t0c), _lerp(a, b, t1c)
        lo, hi = .06, .90
        slanor.append(((p0[0], p0[1] - ha * (lo + (hi - lo) * q0)), (p1[0], p1[1] - hb * (lo + (hi - lo) * q1)), (ha + hb) / 2))
    for p0, p1, hh in slanor:
        tj = hh * r.uniform(.058, .08)
        f = blanda(farg, r.choice(("#c9bfac", "#8f8474", "#b9a78a")), r.uniform(.1, .5))
        c.form(stav(p0, p1, tj, tj * .8), f, 1.25, skugga=None, wet=.4)
        d = r.uniform(.2, .5)
        c.line(_lerp(p0, p1, d), _lerp(p0, p1, d + r.uniform(.15, .35)), width=.7, opacity=.45)
    for p, q in brott:
        for k in range(5):
            t = p + (q - p) * r.random()
            x, y = _lerp(a, b, t)
            rot = r.uniform(-.35, .35)
            c.form(stav((x - h * .5 * math.cos(rot), y + r.uniform(0, h * .2) - h * .5 * math.sin(rot)), (x + h * .55 * math.cos(rot), y + r.uniform(0, h * .2) + h * .5 * math.sin(rot)), h * .07), farg, 1.2, skugga=None)
    # Främre störarna och vidjorna
    for i, ((x, y), hh) in enumerate(zip(fot, hojd)):
        lut = r.uniform(-.02, .02) * hh
        c.form(stav((x, y + hh * .02), (x + lut, y - hh * r.uniform(1.04, 1.18)), hh * .058, hh * .04), farg, 1.35, skugga=(-1.5, 0))
        for k in (.36, .72):
            yy = y - hh * k
            for d in (0, hh * .025):
                c.ink([(x - hh * .05, yy + d + hh * .02), (x + hh * .03, yy + d - hh * .015), (x + hh * .10, yy + d - hh * .03)], width=hh * .022, color="#6d5436", opacity=.95, taper=False, amp=.3)


def staket(c, a, b, h, h2=None, farg="#efe8d6", oppning=()) -> None:
    """Ett vitt spjälstaket."""
    r = c.rng
    h2 = h2 or h
    ln = math.dist(a, b)

    def oppen(t):
        return any(p < t < q for p, q in oppning)
    for k in (.3, .74):
        t = 0.0
        while t < 1:
            t1 = min(1.0, t + .1)
            if not oppen((t + t1) / 2):
                p, q = _lerp(a, b, t), _lerp(a, b, t1)
                hh = h + (h2 - h) * t
                c.form(stav((p[0], p[1] - hh * k), (q[0] + 2, q[1] - hh * k), hh * .09), farg, 1.1, skugga=None)
            t = t1
    n = round(ln / ((h + h2) / 2 * .27))
    for i in range(n + 1):
        t = i / n
        if oppen(t):
            continue
        x, y = _lerp(a, b, t)
        hh = (h + (h2 - h) * t) * r.uniform(.97, 1.04)
        b_ = hh * .075
        c.form([(x - b_, y), (x - b_, y - hh * .9), (x, y - hh), (x + b_, y - hh * .9), (x + b_, y)], farg, 1.15, skugga=(-1.5, 0))


def sten(c, cx, cy, rx, ry, farg="granit", ink=1.5, kant=.16, mossa=.3) -> None:
    """En fältsten: kantig rundning, ljus ovansida, skugga nertill och ibland mossa."""
    r = c.rng
    n = r.randint(8, 10)
    pts = []
    for i in range(n):
        a = 2 * math.pi * (i + r.uniform(-.25, .25)) / n
        k = 1 + r.uniform(-kant, kant * .5)
        ca, sa = math.cos(a), math.sin(a)
        p = (abs(ca) ** 3 + abs(sa) ** 3) ** (-1 / 3)
        pts.append((cx + rx * ca * p * k * .94, cy + ry * sa * p * k * .94))
    flat(c, pts, ljus(farg, .15))
    delar = [(pts, farg, .95), ([(cx - rx * .7, cy + ry * .3), (cx + rx * .3, cy + ry * .05), (cx + rx * .85, cy - ry * .25), (cx + rx * .85, cy + ry * .75), (cx - rx * .5, cy + ry * .85)], "#6b655f", .55),
             ([(cx - rx * .75, cy - ry * .25), (cx - rx * .3, cy - ry * .8), (cx + rx * .4, cy - ry * .78), (cx + rx * .1, cy - ry * .35)], "#d5cfc0", .8)]
    if r.random() < mossa:
        delar.append((ellipse_points(cx - rx * .25, cy - ry * .62, rx * .5, ry * .26), "mossgront", .85))
    group_wash(c, delar, wet=.5, grain=1.2, amp=.5)
    c.ink(pts, closed=True, width=ink)
    for _ in range(r.randint(1, 3)):
        x, y = cx + r.uniform(-.5, .4) * rx, cy + r.uniform(-.3, .5) * ry
        c.line((x, y), (x + rx * r.uniform(.15, .35), y + r.uniform(-2, 3)), width=.8, opacity=.5)


STENFARG = ("granit", "#b0a89c", "#98938c", "#aaa08f", "#8f9290", "#a59a8c")


def mur(c, a, b, h, h2=None, lucka=()) -> None:
    """En stenmur i två eller tre skift, från a till b längs foten."""
    r = c.rng
    h2 = h2 or h
    ln = math.dist(a, b)
    skift = 3 if max(h, h2) > 46 else 2
    c.glaze([(a[0], a[1] - 4), (b[0], b[1] - 4), (b[0] + 16, b[1] + h2 * .16), (a[0] + 16, a[1] + h * .16)], "#33351f", .4, 4)
    for s in range(skift - 1, -1, -1):
        d = -r.uniform(0, .5) * h
        while d < ln:
            t = max(0, d / ln)
            hh = h + (h2 - h) * t
            ry = hh / skift * .60
            rx = ry * r.uniform(1.1, 1.9)
            t2 = (d + rx) / ln
            if t2 < 1.01 and not any(p < t2 < q and (s > 0 or r.random() < .7) for p, q in lucka):
                x, y = _lerp(a, b, t2)
                sten(c, x, y - hh / skift * (s + .5) + r.uniform(-1.5, 1.5), rx * 1.04, ry, r.choice(STENFARG), 1.4 if hh > 30 else 1.1)
            d += rx * 1.95


def hallar(c, x0, x1, y, langd=96, tjock=16, djup=9, y1=None) -> None:
    """
    Flata hällar ovanpå en mur, så att den som står där har något att stå på. y är mitt på ovansidan till vänster och
    y1 till höger; djup är hur mycket av ovansidan som syns.
    """
    r = c.rng
    y1 = y if y1 is None else y1
    x = x0
    while x < x1 - langd * .4:
        b = min(langd * r.uniform(.8, 1.2), x1 - x)
        if x1 - x - b < langd * .4:
            b = x1 - x
        yy = y + (y1 - y) * (x + b / 2 - x0) / (x1 - x0) + r.uniform(-1, 1)
        farg = r.choice(STENFARG)
        fram = [(x, yy + djup * .5), (x + b * .3, yy + djup * .7), (x + b * .7, yy + djup * .6), (x + b - 1, yy + djup * .5)]
        bak = [(x + b - 6, yy - djup * .5), (x + b * .5, yy - djup * .65), (x + 5, yy - djup * .5)]
        ner = [(x + b - 2, yy + djup * .5 + tjock * .8), (x + b * .75, yy + djup * .5 + tjock), (x + b * .3, yy + djup * .6 + tjock), (x + 1, yy + djup * .5 + tjock * .8)]
        yta(c, [*fram, *ner], farg, .5, 1.0)
        c.glaze([(x + 4, yy + djup * .5 + tjock * .5), (x + b - 4, yy + djup * .5 + tjock * .45), (x + b - 5, yy + djup * .5 + tjock), (x + 5, yy + djup * .5 + tjock)], "#5b554f", .4, 2)
        yta(c, [*fram, *bak], ljus(farg, .4), .4, .9)
        c.ink([*fram, *bak], closed=True, width=1.2)
        c.ink([fram[0], *ner[::-1], fram[-1]], width=1.5)
        for _ in range(2):
            q = r.uniform(x + b * .2, x + b * .7)
            c.line((q, yy + djup * .5 + tjock * r.uniform(.4, .8)), (q + r.uniform(5, 12), yy + djup * .5 + tjock * r.uniform(.4, .8)), .8, opacity=.5)
        x += b


# --- hallonsnåret ---------------------------------------------------------


def snar(c, x0, x1, y, h, bar=60, mogna=1.0, blad=1.0, fas=0.0) -> None:
    """
    Snåret i valfri storlek: bågnande revor, blad i treor med ljus undersida, och bären i klasar.
    mogna: andelen röda bär, resten är ljusa kart.
    """
    r = c.rng
    b = x1 - x0
    mx = (x0 + x1) / 2
    s = (h / 150) ** .75

    def bage(x):
        return max(.12, 1 - abs((x - mx) / (b * .54)) ** 2.4)

    def revor(n, led):
        ut = []
        for i in range(n):
            x = x0 + b * (i + r.uniform(.1, .9)) / n
            hh = h * bage(x) * r.uniform(.72, 1.08) * (1 if led else 1.06)
            lut = (x - mx) / b * h * .5 + r.uniform(-.16, .16) * h
            ut.append([(x, y + r.uniform(-4, 4)), (x + lut * .45, y - hh * 1.04), (x + lut * 1.25, y - hh * .80)])
        return ut

    def pa(q, t):
        (ax, ay), (bx, by), (dx, dy) = q
        return (1 - t) ** 2 * ax + 2 * t * (1 - t) * bx + t * t * dx, (1 - t) ** 2 * ay + 2 * t * (1 - t) * by + t * t * dy

    c.glaze([(x0 + b * t / 12, y - h * .74 * bage(x0 + b * t / 12)) for t in range(13)] + [(x1, y), (x0, y)], "#3a4826", .92, 7 * s)
    klasar = []
    for led in (0, 1, 2):
        rev = revor(max(5, round(b / (30 * s))), led)
        for q in rev:
            c.ink([pa(q, t / 8) for t in range(9)], width=2.6 * s, color="#86603f", opacity=.95)
        trior = []
        for ci, q in enumerate(rev):
            for k in range(round((5 + 2 * led) * blad)):
                t = .10 + .9 * (k + r.uniform(.1, .9)) / (5 + 2 * led)
                x, yy = pa(q, min(1, t))
                sida = -1 if (k + ci) % 2 else 1
                a = -math.pi / 2 + sida * r.uniform(.7, 2.0)
                ln = r.uniform(15, 23) * s * (1.1 - .2 * t)
                sol = (mx - x) / b * .9 + (y - yy) / h * .9 - .25 + r.uniform(-.25, .25) + led * .12
                f = ("#b4bf72" if sol > .72 else "#8fa352" if sol > .36 else "#6d8440" if sol > .05 else "#4e6330")
                bas = (x + math.cos(a) * ln * .5, yy + math.sin(a) * ln * .4)
                for da, kk in ((-.95, .8), (.95, .8), (0.0, 1.05)):
                    sp = (bas[0] + math.cos(a + da) * ln * kk, bas[1] + math.sin(a + da) * ln * kk * .85)
                    trior.append((_hallonblad(bas, sp, ln * .62), "#c9cfae" if r.random() < .05 else f, bas, sp))
                if t > .3 and r.random() < .42:
                    klasar.append((x + math.cos(a) * ln * .3, yy + 5 * s, led))
        for p, f, _, _ in trior:
            flat(c, p, f)
        group_wash(c, [(p, f, .92) for p, f, _, _ in trior], wet=.3, grain=1.1, amp=.35)
        for p, f, m0, m1 in trior:
            c.ink(p, closed=True, width=.95 * s ** .5, color="#2b2f1c", opacity=.62, amp=.25)
            c.ink([m0, _lerp(m0, m1, .8)], width=.6 * s ** .5, color="#2b2f1c", opacity=.28, amp=.2)
    r.shuffle(klasar)
    antal = 0
    for x, yy, led in sorted(klasar, key=lambda k: k[2]):
        for k in range(r.randint(1, 3)):
            if antal >= bar:
                return
            bx, by = x + r.uniform(-11, 11) * s, yy + r.uniform(-2, 16) * s
            c.ink([(x, yy - 5 * s), ((x + bx) / 2, yy), (bx, by - 5 * s)], width=1.1 * s, color="#7d9149", opacity=.9, amp=.3)
            hallon(c, bx, by, 6.4 * s * r.uniform(.8, 1.12), r.random() < mogna)
            antal += 1
    for k in range(round(b / 26)):
        tuft(c, x0 + b * r.random(), y + r.uniform(0, 7), r.uniform(12, 22) * s, GRON, n=6)


def _hallonblad(a, b, bredd):
    """Ett blad med sågad kant."""
    dx, dy = b[0] - a[0], b[1] - a[1]
    ln = math.hypot(dx, dy) or 1
    nx, ny = -dy / ln, dx / ln
    v, h = [], []
    for i, t in enumerate((.0, .14, .26, .38, .50, .62, .74, .86, 1.0)):
        w = bredd * .5 * math.sin(math.pi * min(1, t * .92 + .06)) ** .75 * (1.10 if i % 2 else .90)
        x, y = a[0] + dx * t, a[1] + dy * t
        v.append((x + nx * w, y + ny * w))
        h.append((x - nx * w, y - ny * w))
    v[-1] = h[-1] = b
    return v + h[-2::-1]


def hallon(c, x, y, r0, mogen=True) -> None:
    """Ett bär: en rundad kägla av små kulor, med foderblad."""
    morkt, ljust, glans = ("#7d1f30", "hallon", "#f3b9bd") if mogen else ("#a9a46a", "#d9cf92", "#fbf5dc")
    form = [(x + r0 * .92 * math.cos(a), y + r0 * (1.02 if math.sin(a) > 0 else .82) * math.sin(a)) for a in [k * math.tau / 10 for k in range(10)]]
    flat(c, form, morkt)
    for yy, n, b in ((-.52, 3, .50), (-.12, 4, .62), (.30, 3, .46), (.68, 2, .20)):
        for i in range(n):
            xx = (i / (n - 1) * 2 - 1) * b
            c.dot(x + xx * r0, y + yy * r0, r0 * .27, ljust if (i + round(yy * 10)) % 4 else blanda(ljust, morkt, .25), 1)
    c.dot(x - r0 * .35, y - r0 * .42, r0 * .13, glans, .95)
    if r0 > 3.4:
        c.ink(form, closed=True, width=max(.7, r0 * .12), color="#4a1820" if mogen else "#5a5430", opacity=.8, amp=.15)
        for a in (-2.6, -1.57, -.54):
            flat(c, leaf((x, y - r0 * .72), (x + math.cos(a) * r0 * .85, y - r0 * .74 + math.sin(a) * r0 * .4), r0 * .36), "#7d9149")


def marktuft(c, y, h=(16, 34), n=70, farger=GRON, x0=-10, x1=W + 10) -> None:
    """Gräset allra närmast, i bildens nederkant."""
    r = c.rng
    for i in range(n):
        tuft(c, x0 + (x1 - x0) * i / n + r.uniform(-8, 8), y + r.uniform(-3, 8), r.uniform(*h), farger, n=r.randint(5, 8), width=2.6)


def rok(c, x, y, s=1.0, farg="#efeadf", vind=1.0) -> None:
    """Rök ur en skorsten."""
    r = c.rng
    for i in range(7):
        t = i / 6
        c.wash(ellipse_points(x + vind * (6 + 60 * t ** 1.4) * s, y - 70 * t * s, (6 + 15 * t) * s, (5 + 10 * t) * s), farg, opacity=.75 - .5 * t, wet=1.4, solid=False)


def ruta_i_fonster(c, x, y, b, h, farg="#ffd98a") -> None:
    """Ett tänt fönster på håll."""
    flat(c, [(x, y), (x + b, y), (x + b, y + h), (x, y + h)], farg)
    c.line((x + b / 2, y), (x + b / 2, y + h), width=1.2)
    c.line((x, y + h / 2), (x + b, y + h / 2), width=1.2)
