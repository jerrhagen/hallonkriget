"""Större saker i helsidesbilderna: majstång, bord, stolar, cykel, soffa, skyltar och annat som folket använder."""
from __future__ import annotations

import math

from berattelse import natur as N
from goods.pensel import blanda, ljus, mork, oval, stav
from svglib import ellipse_points
from terrain.rit import flat, group_wash

TRA = "#a98a5e"


def lovgirland(c, pts, tj=7.0, tat=5.0, blom=True) -> None:
    """Löv och blommor längs en linje."""
    from svglib import densify
    r = c.rng
    p = densify(pts, False, tat)
    c.ink(pts, width=tj, color="#5f7639", taper=False)
    lov = []
    for i, (x, y) in enumerate(p):
        for _ in range(2):
            a = r.uniform(0, math.tau)
            ln = tj * r.uniform(1.0, 1.6)
            q = [(x, y), (x + ln * .5 * math.cos(a) - ln * .22 * math.sin(a), y + ln * .5 * math.sin(a) + ln * .22 * math.cos(a)), (x + ln * math.cos(a), y + ln * math.sin(a)),
                 (x + ln * .5 * math.cos(a) + ln * .22 * math.sin(a), y + ln * .5 * math.sin(a) - ln * .22 * math.cos(a))]
            lov.append((q, r.choice(("#7d9149", "#93a356", "#6b8340"))))
    for q, f in lov:
        flat(c, q, f)
    group_wash(c, [(q, f, .8) for q, f in lov], wet=.3, grain=1, amp=.3)
    for q, _ in lov:
        c.ink(q, closed=True, width=.8, opacity=.6, amp=.2)
    if blom:
        for i, (x, y) in enumerate(p):
            if i % 5 == 2:
                f = ("prastkrage", "blaklocka", "#d98aa0", "smorblomma")[(i // 5) % 4]
                s = tj * .30
                for k in range(5):
                    c.dot(x + s * 1.5 * math.cos(k * 1.257), y + s * 1.5 * math.sin(k * 1.257), s, f, 1)
                c.dot(x, y, s * .8, "smorblomma" if f != "smorblomma" else "#c98f1e", 1)


def krans(c, x, y, rad, tj=6.0) -> None:
    lovgirland(c, ellipse_points(x, y, rad, rad, n=26) + [(x + rad, y)], tj)


def majstang(c, fot, topp, s=1.0) -> None:
    """Stången från foten till toppen, i vilken lutning som helst, med tvärslå och två kransar som hänger."""
    dx, dy = topp[0] - fot[0], topp[1] - fot[1]
    ln = math.hypot(dx, dy)
    ux, uy = dx / ln, dy / ln
    nx, ny = -uy, ux
    c.form(stav(fot, topp, 9 * s, 6 * s), "#b99a6a", 1.5, skugga=None)
    kors = (fot[0] + dx * .80, fot[1] + dy * .80)
    arm = 82 * s
    a, b = (kors[0] - nx * arm, kors[1] - ny * arm), (kors[0] + nx * arm, kors[1] + ny * arm)
    c.form(stav(a, b, 7 * s), "#b99a6a", 1.4, skugga=None)
    lovgirland(c, [(fot[0] + dx * .04, fot[1] + dy * .04), topp], 7 * s)
    lovgirland(c, [a, b], 6.5 * s)
    for p in (a, b):
        q = (p[0] + (kors[0] - p[0]) * .22, p[1] + (kors[1] - p[1]) * .22)
        # Kransarna hänger rakt ner när stången står, annars längs den
        ner = (0, 1) if abs(uy) > .7 else (-ux, -uy)
        krans(c, q[0] + ner[0] * 34 * s, q[1] + ner[1] * 34 * s, 25 * s, 6 * s)
    lovgirland(c, [topp, (topp[0] + ux * 8 * s, topp[1] + uy * 8 * s)], 9 * s)


def majstang_buren(c, fot, topp, s=1.0) -> None:
    """
    Stången liggande, som den bärs: en enda hel stock från ände till ände med en lövranka lindad runt sig. Slån sitter
    tvärs över och syns snett, med ena änden mot oss, och kransarna hänger rakt ner från den i var sitt band.
    """
    dx, dy = topp[0] - fot[0], topp[1] - fot[1]

    def pa(t, u=0.0):
        ln = math.hypot(dx, dy)
        return fot[0] + dx * t - dy / ln * u, fot[1] + dy * t + dx / ln * u
    kors = pa(.86)
    bort, hit = (kors[0] - 26 * s, kors[1] - 84 * s), (kors[0] + 24 * s, kors[1] + 44 * s)

    def hanger(p, band, rad, tj):
        for sida in (-1, 1):
            c.ink([(p[0], p[1] + 2 * s), (p[0] + sida * 5 * s, p[1] + band)], width=1.8 * s, color="#b8402f", taper=False)
        krans(c, p[0], p[1] + band + rad * .92, rad, tj)
    # Slåns bortre arm och dess krans, bakom stången
    c.form(stav(kors, bort, 7.4 * s, 6.4 * s), "#b99a6a", 1.4, skugga=None)
    lovgirland(c, [bort, (kors[0] - 6 * s, kors[1] - 14 * s)], 4.6 * s, 5)
    hanger((bort[0] - 1 * s, bort[1] + 5 * s), 10 * s, 20 * s, 5.4 * s)
    # Stocken
    c.form(stav(fot, topp, 13 * s, 8.5 * s), "#c9a873", 1.8, skugga=(-3, -4))
    c.ink([pa(.02, -2.4 * s), pa(.35, -2.2 * s), pa(.8, -1.6 * s)], width=1.1, color="#efe0ba", opacity=.8)
    c.form(oval(*fot, 3.4 * s, 6.6 * s), "#e3cb98", 1.4, skugga=None)
    # Rankan ligger i varv, så att träet syns emellan
    varv = 11
    for i in range(varv):
        t = .05 + .74 * i / varv
        b = .74 / varv * .52
        lovgirland(c, [pa(t, 6 * s), pa(t + b * .5, 0), pa(t + b, -6 * s)], 4.4 * s, 4.6, blom=i % 2 == 0)
    lovgirland(c, [pa(.80), pa(1.0)], 8 * s)
    lovgirland(c, [pa(1.0), pa(1.012, -3)], 10 * s)
    # Den hitre armen, framför
    c.form(stav(kors, hit, 8 * s, 8.8 * s), "#c9a873", 1.6, skugga=(-3, 0))
    c.form(oval(*hit, 4.6 * s, 4.4 * s), "#e3cb98", 1.3, skugga=None)
    lovgirland(c, [(kors[0] - 2 * s, kors[1] - 4 * s), (hit[0] - 5 * s, hit[1] - 8 * s)], 5.4 * s, 5)
    hanger((hit[0] - 2 * s, hit[1] - 1 * s), 11 * s, 23 * s, 6 * s)


def markskugga(c, x0, x1, y, styrka=.42, hoger=True) -> None:
    """Den mörka fläcken under något som står på marken eller golvet mellan x0 och x1. y är där det står."""
    d = 1 if hoger else -1
    h = min(9, 3 + (x1 - x0) * .02)
    c.glaze([(x0 - 2, y - h * .5), (x1 + 2, y - h * .7), (x1 + 10 * d + 4, y + h * .4), (x0 + 6 * d - 2, y + h * .7)], "#2f3020", styrka, max(1.4, h * .45))


def bord(c, x0, x1, y, djup=26, hojd=78, duk="#f7f1e2", rand="#48688f", ben=TRA, ner=.55, fall=True, skugga=.42) -> None:
    """Ett bord sett lite uppifrån. y är framkanten på skivan. Utan duk syns plankorna."""
    r = c.rng
    if skugga:
        markskugga(c, x0 + 12, x1 - 12, y + hojd, skugga)
    for x in (x0 + 22, x1 - 22):
        c.form(stav((x, y + 6), (x + (-4 if x < (x0 + x1) / 2 else 4), y + hojd), 11, 9), ben, 1.5, skugga=(-3, 0))
    skiva = [(x0 + djup * .6, y - djup), (x1 - djup * .6, y - djup), (x1, y), (x0, y)]
    if duk:
        b = x1 - x0
        ned = hojd * ner
        n = max(6, round(b / 46))
        falls = [(x0, y), (x1, y)] + [(x1 - i * b / n, y + ned + (4 if i % 2 else -2)) for i in range(n + 1)]
        c.form(falls, ljus(duk, .0) if duk != "#f7f1e2" else "#ebe2cd", 1.6, skugga=None, wet=.5)
        c.form(skiva, duk, 1.6, skugga=None, wet=.4)
        if rand:
            c.ink([(x0 + i * b / 40, y + ned - 11 + (1.4 if i % 2 else -1)) for i in range(41)], width=3.2, color=rand, opacity=.85, taper=False)
        for i in range(1, n):
            x = x0 + i * b / n
            c.ink([(x, y + 3), (x + r.uniform(-4, 4), y + ned - 16)], width=1.0, opacity=.32)
    else:
        c.form(skiva, "#b98b54", 1.6, skugga=None)
        for k in (.33, .66):
            yy = y - djup * k
            c.line((x0 + djup * .6 * k, yy), (x1 - djup * .6 * k, yy), width=.9, opacity=.5)
        c.form([(x0, y), (x1, y), (x1, y + 9), (x0, y + 9)], "#a37a48", 1.5, skugga=None)


def stol(c, x, y, h=104, spegel=False, farg="#8a9a6a") -> None:
    """En pinnstol från sidan. y är golvet, h hela höjden. Ryggen är åt vänster om den inte är spegelvänd."""
    k = -1 if spegel else 1
    b = h * .36
    sits = y - h * .44
    markskugga(c, x - b * .95, x + b * .95, y)
    for bx, lut in ((-b * .9, -4), (b * .9, 4)):
        c.form(stav((x + k * bx * .85, sits), (x + k * (bx + lut), y), h * .05, h * .036), farg, 1.4, skugga=None)
    c.form(stav((x - k * b * .85, sits), (x - k * (b * 1.15), y - h), h * .055, h * .042), farg, 1.4, skugga=None)
    c.form(stav((x - k * b * .55, sits), (x - k * (b * .85), y - h * .96), h * .035), mork(farg, .15), 1.2, skugga=None)
    c.form([(x - k * b * 1.42, y - h * 1.0), (x - k * b * .72, y - h * 1.02), (x - k * b * .68, y - h * .92), (x - k * b * 1.36, y - h * .90)], farg, 1.4, skugga=None)
    c.form([(x - k * b * 1.05, sits - h * .035), (x + k * b * 1.1, sits - h * .035), (x + k * b * 1.12, sits + h * .025), (x - k * b * 1.0, sits + h * .025)], farg, 1.5, skugga=None)
    c.form(stav((x - k * b * .85, y - h * .2), (x + k * b * .9, y - h * .2), h * .028), farg, 1.1, skugga=None)


def cykel(c, x, y, s=1.0, farg="#3f4a44", korg=False, spegel=False) -> None:
    """En svart herrcykel från sidan, på väg åt höger. x är mitt emellan hjulen och y marken."""
    k = -1 if spegel else 1
    R = 33 * s
    B = 53 * s                 # halva hjulbasen

    def P(dx, dy):
        return x + k * dx * s, y - dy * s
    for hx in (-B, B):
        cx, cy = x + k * hx, y - R
        c.ink(ellipse_points(cx, cy, R, R, n=30), closed=True, width=5.4 * s, color="#2b2623", amp=.3)
        c.ink(ellipse_points(cx, cy, R - 3.6 * s, R - 3.6 * s, n=30), closed=True, width=1.4 * s, color="#c9ccd0", amp=.2)
        for i in range(12):
            a = i * math.pi / 6 + .2
            c.line((cx, cy), (cx + (R - 5 * s) * math.cos(a), cy + (R - 5 * s) * math.sin(a)), width=.7, opacity=.5, amp=.1)
        c.dot(cx, cy, 3.4 * s, "#8d9096", 1)
        c.ink([(cx + (R + 5 * s) * math.cos(a), cy + (R + 5 * s) * math.sin(a)) for a in [math.pi + .1 + i * .3 for i in range(9)]], width=3 * s, color=farg, taper=False)
    ram = [((-53, 33), (-17, 88)), ((-53, 33), (-6, 30)), ((-6, 30), (-19, 92)), ((-17, 84), (33, 88)), ((-6, 30), (35, 80)), ((53, 33), (31, 98))]
    for a, b in ram:
        c.ink([P(*a), P(*b)], width=6.6 * s, color="blck", taper=False, amp=.2)
    for a, b in ram:
        c.ink([P(*a), P(*b)], width=4.2 * s, color=farg, taper=False, amp=.2)
    c.form([P(-33, 100), P(-8, 101), P(-4, 96), P(-14, 93), P(-32, 92)], "#7a4a2a", 1.4, skugga=None)
    c.ink([P(31, 98), P(34, 106), P(22, 108), P(14, 104)], width=4 * s, color="#8d9096", taper=False)
    c.form(stav(P(19, 107), P(10, 103), 5.4 * s), "#4a3424", 1.1, skugga=None)
    c.ink(ellipse_points(*P(-6, 30), 9 * s, 9 * s), closed=True, width=2.6 * s, color="#8d9096")
    c.ink([P(-1, 44), P(-11, 16)], width=3 * s, color="#5c5f66", taper=False)
    c.ink([P(31, 92), P(45, 95)], width=3.4 * s, color="#5c5f66", taper=False)
    c.form([P(43, 100), P(54, 100), P(56, 90), P(44, 90)], "#c9ccd0", 1.2, skugga=None)
    c.form([P(-78, 74), P(-34, 74), P(-34, 70), P(-78, 70)], "#5c5f66", 1.1, skugga=None)


def pedal(c, x, y, s=1.0) -> None:
    """Pedalen under en sula: (x, y) är mitt under foten."""
    c.form([(x - 7 * s, y), (x + 7 * s, y), (x + 7 * s, y + 3.6 * s), (x - 7 * s, y + 3.6 * s)], "#3b3733", 1.1, skugga=None)


def soffa(c, x0, x1, y, h=120, farg="#7f9a92", dyna="#b8544a", sitt=None) -> None:
    """En pinnsoffa framifrån. y är golvet. sitt: hur högt dynans ovansida ligger, annars en tredjedel av ryggen."""
    r = c.rng
    sits = y - h * .40 if sitt is None else y - sitt + 16
    markskugga(c, x0, x1, y)
    c.form([(x0, y - h), (x1, y - h), (x1, y - h * .86), (x0, y - h * .86)], farg, 1.6, skugga=(-2, -3))
    n = round((x1 - x0) / 17)
    for i in range(n + 1):
        x = x0 + 5 + (x1 - x0 - 10) * i / n
        c.form(stav((x, y - h * .86), (x, sits), 5), farg if i % n else mork(farg, .1), 1.1, skugga=None)
    c.form([(x0 - 6, sits - 16), (x1 + 6, sits - 16), (x1 + 8, sits + 6), (x0 - 8, sits + 6)], dyna, 1.6, skugga=(-3, -5))
    for i in range(1, 6):
        x = x0 + (x1 - x0) * i / 6 + r.uniform(-5, 5)
        c.ink([(x, sits - 14), (x + 2, sits + 4)], width=2.0, color="#efe0c0", opacity=.6)
    c.form([(x0 - 8, sits + 6), (x1 + 8, sits + 6), (x1 + 6, sits + 24), (x0 - 6, sits + 24)], farg, 1.6, skugga=None)
    for x in (x0 + 4, x1 - 4):
        c.form(stav((x, sits + 22), (x, y), 10, 8), farg, 1.5, skugga=(-2, 0))
    for sida, x in ((-1, x0), (1, x1)):
        c.form([(x - 8, sits - 38), (x + 8, sits - 38), (x + 8, sits - 30), (x - 8, sits - 30)], farg, 1.4, skugga=None)
        c.form(stav((x, sits - 30), (x, sits + 8), 8), farg, 1.4, skugga=None)


def fat(c, x, y, r0, farg="#e9eef0", kant="#5d7ea6") -> None:
    c.form(oval(x, y, r0, r0 * .27), farg, 1.3, skugga=None)
    c.ink(ellipse_points(x, y - .5, r0 * .82, r0 * .2), closed=True, width=1.4, color=kant, opacity=.8)


def tallrikstrave(c, x, y, r0, n, lut=.0) -> tuple[float, float]:
    """En trave tallrikar. Ger tillbaka toppen."""
    r = c.rng
    xx = x
    for i in range(n):
        xx = x + lut * i ** 1.5 + r.uniform(-2.2, 2.2)
        yy = y - i * r0 * .17
        c.form(oval(xx, yy, r0 * r.uniform(.94, 1.02), r0 * .27), "#eef0ec" if i % 3 else "#dfe6e8", 1.25, skugga=None)
        c.ink([(xx - r0 * .9, yy + 1.5), (xx, yy + r0 * .23), (xx + r0 * .9, yy + 1.5)], width=1.2, color="#5d7ea6", opacity=.7)
    return xx, y - (n - 1) * r0 * .17


def pannkakor(c, x, y, r0, n) -> None:
    r = c.rng
    for i in range(n):
        c.form(oval(x + r.uniform(-3, 3), y - i * r0 * .13, r0 * r.uniform(.92, 1.03), r0 * .25), "#dfa04a" if i % 2 else "#e8b562", 1.2, skugga=None)
        c.ink([(x - r0 * .85, y - i * r0 * .13 + 1), (x, y - i * r0 * .13 + r0 * .2), (x + r0 * .85, y - i * r0 * .13 + 1)], width=1.3, color="#a8702c", opacity=.7)


def aggfat(c, x, y, s=1.0) -> None:
    fat(c, x, y, 40 * s)
    for i, (dx, dy) in enumerate(((-20, -5), (-7, -6), (7, -6), (20, -5), (-12, -16), (12, -16))):
        c.form(oval(x + dx * s, y + dy * s, 8.4 * s, 10.2 * s), "agg" if i % 3 else "#efe3cf", 1.3, skugga=(-2, -3))


def knackebrod(c, x, y, n=6, s=1.0) -> None:
    c.form([(x - 4 * s, y + 4 * s), (x + (n * 11 + 22) * s, y + 4 * s), (x + (n * 11 + 22) * s, y - 1), (x - 4 * s, y - 1)], "#b98b54", 1.3, skugga=None)
    for i in range(n):
        xx, yy = x + (12 + i * 11) * s, y - 18 * s
        c.form(oval(xx, yy, 13 * s, 18 * s, 9), "#c9a066" if i % 2 else "#bd9158", 1.3, skugga=None)
        c.form(oval(xx + 1, yy - .5, 3 * s, 4.2 * s, 9), "#6d4a2c", .9, skugga=None)
        for k in range(9):
            c.dot(xx + 8.4 * s * math.cos(k * .7 + i), yy + 12 * s * math.sin(k * .7 + i), 1.0 * s, "#80592f", 1)


def kopp(c, x, y, s=1.0, anga=True, farg="#f7f1e2") -> None:
    """En kaffekopp på bordet, med blå rand."""
    c.ink([(x + 8 * s, y - 13 * s), (x + 15 * s, y - 12 * s), (x + 14 * s, y - 4 * s), (x + 7 * s, y - 3 * s)], width=3.6 * s, color="blck", taper=False)
    c.ink([(x + 8 * s, y - 13 * s), (x + 15 * s, y - 12 * s), (x + 14 * s, y - 4 * s), (x + 7 * s, y - 3 * s)], width=1.8 * s, color=farg, taper=False)
    c.form([(x - 9 * s, y - 17 * s), (x + 9 * s, y - 17 * s), (x + 7 * s, y), (x - 7 * s, y)], farg, 1.4, skugga=(-3, 0))
    c.form(oval(x, y - 17 * s, 9 * s, 2.8 * s), "#5a3a28", 1.1, skugga=None)
    c.ink([(x - 8 * s, y - 10 * s), (x + 8 * s, y - 10 * s)], width=2.2 * s, color="emalj_bla", taper=False)
    if anga:
        for dx in (-3, 3):
            c.ink([(x + dx * s, y - 22 * s), (x + (dx + 4) * s, y - 31 * s), (x + (dx - 2) * s, y - 40 * s), (x + (dx + 3) * s, y - 50 * s)], width=2.2 * s, color="#fbf6ea", opacity=.75)


def flagga(c, x, y, h, vind=1.0) -> None:
    """En flaggstång med svensk flagga."""
    c.form(stav((x, y), (x, y - h), h * .022, h * .014), "#f1ebdc", 1.3, skugga=(-1, 0))
    c.dot(x, y - h - 3, 4, "smorblomma", 1)
    b, hh = h * .30, h * .17
    y0 = y - h + 6

    def vag(u, v):
        return x + 3 + u * b * vind, y0 + v * hh + math.sin(u * 5) * hh * .10 + u * hh * .12
    c.form([vag(i / 8, 0) for i in range(9)] + [vag(i / 8, 1) for i in range(8, -1, -1)], "#48688f", 1.4, skugga=None)
    flat(c, [vag(i / 8, .40) for i in range(9)] + [vag(i / 8, .60) for i in range(8, -1, -1)], "#e3b62f")
    flat(c, [vag(.28, 0), vag(.42, 0), vag(.42, .5), vag(.42, 1), vag(.28, 1), vag(.28, .5)], "#e3b62f")


def kyrka(c, x, y, h) -> None:
    """En vit sockenkyrka på håll."""
    s = h / 100
    vit, tak = "#efe9da", "#6f6a68"
    c.form([(x + 8 * s, y), (x + 8 * s, y - 30 * s), (x + 66 * s, y - 30 * s), (x + 66 * s, y)], vit, 1.2, skugga=None)
    c.form([(x + 4 * s, y - 29 * s), (x + 14 * s, y - 50 * s), (x + 62 * s, y - 50 * s), (x + 71 * s, y - 29 * s)], tak, 1.2, skugga=None)
    for i in range(3):
        c.form([(x + (22 + i * 16) * s, y - 8 * s), (x + (22 + i * 16) * s, y - 20 * s), (x + (25 + i * 16) * s, y - 24 * s), (x + (28 + i * 16) * s, y - 20 * s), (x + (28 + i * 16) * s, y - 8 * s)], "#7f97a0", .8, skugga=None)
    c.form([(x - 12 * s, y), (x - 12 * s, y - 58 * s), (x + 12 * s, y - 58 * s), (x + 12 * s, y)], vit, 1.3, skugga=(-4 * s, 0))
    c.form([(x - 15 * s, y - 57 * s), (x, y - 96 * s), (x + 15 * s, y - 57 * s)], tak, 1.3, skugga=None)
    c.line((x, y - 96 * s), (x, y - 106 * s), width=1.4)
    c.line((x - 3 * s, y - 102 * s), (x + 3 * s, y - 102 * s), width=1.2)
    c.form(oval(x, y - 46 * s, 6 * s, 6 * s), "#fbf6e6", .9, skugga=None)
    c.form([(x - 4 * s, y), (x - 4 * s, y - 13 * s), (x, y - 17 * s), (x + 4 * s, y - 13 * s), (x + 4 * s, y)], "#7a5a3a", 1, skugga=None)


def brevlada(c, x, y, h=70, farg="#d9b13e") -> None:
    c.form(stav((x, y), (x, y - h * .7), 6), "#8a7354", 1.3, skugga=None)
    c.form([(x - 13, y - h * .64), (x + 13, y - h * .64), (x + 13, y - h * .94), (x + 9, y - h * 1.02), (x - 9, y - h * 1.02), (x - 13, y - h * .94)], farg, 1.5, skugga=(-3, -2))
    c.line((x - 8, y - h * .86), (x + 8, y - h * .86), width=2.2)


def grind(c, x, y, b, h, oppen=0.0, farg="#efe8d6") -> None:
    """En vit grind med kryss. oppen fäller in den så att den syns från kanten."""
    bb = b * (1 - oppen)
    dy = -h * .18 * oppen
    for k in (.18, .9):
        c.form(stav((x, y - h * k), (x + bb, y - h * k + dy), h * .10), farg, 1.3, skugga=None)
    c.form(stav((x + 2, y - h * .2), (x + bb - 2, y - h * .86 + dy), h * .08), farg, 1.2, skugga=None)
    for t in (.0, .25, .5, .75, 1.0):
        c.form(stav((x + bb * t, y + dy * t), (x + bb * t, y - h + dy * t), h * .10), farg, 1.3, skugga=(-1, 0))


def tall(c, x, y, h, s=1.0) -> None:
    """En liten krokig tall."""
    r = c.rng
    k = h / 100
    c.form([(x - 5 * k, y), (x - 1 * k, y - 32 * k), (x - 11 * k, y - 62 * k), (x + 1 * k, y - 94 * k), (x + 6 * k, y - 93 * k), (x - 3 * k, y - 60 * k), (x + 8 * k, y - 32 * k), (x + 8 * k, y)], "#9a6b48", 1.5, skugga=(-2, 0))
    for dx, dy, rx, ry in ((-28, -80, 26, 10), (32, -78, 30, 11), (0, -98, 40, 14), (8, -116, 25, 10)):
        N.yta(c, oval(x + dx * k, y + dy * k, rx * k, ry * k), "#54704a", .9, 1)
        for _ in range(26):
            a = r.uniform(math.pi, math.tau)
            px, py = x + (dx + rx * r.uniform(-.95, .95)) * k, y + (dy + ry * r.uniform(-.5, .7)) * k
            c.line((px, py), (px + 9 * k * math.cos(a), py + 9 * k * math.sin(a)), 1.1, "#2c4030" if r.random() < .6 else "#7f9a5e", opacity=.75)


def skottkarra(c, x, y, s=1.0, last=True, spegel=False) -> None:
    """En skottkärra på väg åt höger. x, y är där hjulet står."""
    k = -1 if spegel else 1

    def P(dx, dy):
        return x + k * dx * s, y - dy * s
    c.ink([P(4, 16), P(-128, 46)], width=6.5 * s, color="blck", taper=False)
    c.ink([P(4, 16), P(-128, 46)], width=4 * s, color=TRA, taper=False)
    c.form(stav(P(-72, 34), P(-78, 0), 6 * s), TRA, 1.3, skugga=None)
    if last:
        for dx, dy, r0 in ((-66, 62, 18), (-34, 64, 20), (-50, 76, 17), (-14, 60, 13)):
            N.sten(c, *P(dx, dy), r0 * s, r0 * .7 * s, c.rng.choice(N.STENFARG), 1.4)
    c.form([P(-92, 60), P(2, 60), P(-10, 26), P(-76, 32)], "#a37a48", 1.6, skugga=(-4 * k, -2))
    c.line(P(-88, 48), P(-3, 46), 1, opacity=.5)
    c.ink(ellipse_points(*P(4, 16), 15 * s, 15 * s), closed=True, width=6 * s, color="#3b3027")
    for a in (0.3, 1.35, 2.4):
        c.line((P(4, 16)[0] - 13 * s * math.cos(a), P(4, 16)[1] - 13 * s * math.sin(a)), (P(4, 16)[0] + 13 * s * math.cos(a), P(4, 16)[1] + 13 * s * math.sin(a)), 2.2 * s, "#8a6f4c")
    c.dot(*P(4, 16), 3 * s, "#8d9096", 1)


# --- inomhus --------------------------------------------------------------


def rum(c, y, vagg="#d8cba6", golv="#b08a5c", brostning=None, list_y=None, bredd=46, w=1280, h=720) -> None:
    """Ett rum rakt framifrån: panel upp till taket, bröstning, och golvplankor som löper mot en."""
    r = c.rng
    N.yta(c, [(-10, -10), (w + 10, -10), (w + 10, y), (-10, y)], vagg, .8, 1)
    for i in range(round(w / bredd) + 1):
        x = i * bredd + r.uniform(-1, 1)
        c.line((x, -6), (x + r.uniform(-1, 1), y), 1.1, opacity=.28)
        if r.random() < .5:
            N.lavering(c, [(x, 0), (x + bredd, 0), (x + bredd, y), (x, y)], mork(vagg, .25), r.uniform(.06, .16))
    if brostning:
        yy = list_y or y - 130
        N.yta(c, [(-10, yy), (w + 10, yy), (w + 10, y), (-10, y)], brostning, .7, 1)
        for i in range(round(w / 22) + 1):
            c.line((i * 22, yy + 8), (i * 22 + r.uniform(-1, 1), y - 14), 1, opacity=.3)
        c.form([(-10, yy - 5), (w + 10, yy - 5), (w + 10, yy + 7), (-10, yy + 7)], mork(brostning, .15), 1.3, skugga=None)
    N.yta(c, [(-10, y), (w + 10, y), (w + 10, h + 10), (-10, h + 10)], golv, .8, 1.1)
    for i in range(-9, 27):
        x0 = w / 2 + (i - 9) * 74
        x1 = w / 2 + (i - 9) * 128
        c.line((x0, y), (x1, h + 8), 1.2, opacity=.42)
        t = r.uniform(.2, .8)
        xa, xb, ya = x0 + (x1 - x0) * t, x0 + 74 + (x1 + 128 - x0 - 74) * t, y + (h - y) * t
        c.line((xa, ya), (xb, ya), 1, opacity=.35)
    c.form([(-10, y - 12), (w + 10, y - 12), (w + 10, y + 3), (-10, y + 3)], ljus(brostning or vagg, .3), 1.4, skugga=None)


def fonster(c, x, y, b, h, ute, farg="#f3ecda", gardin="#f7f1e2", kruka=True) -> None:
    """Ett fönster inifrån. ute(c) ritar det som syns, i scenens enheter; det klipps till glaset."""
    kid = c.klipp([(x, y), (x + b, y), (x + b, y + h), (x, y + h)])
    c.raw(f'<g clip-path="url(#{kid})">')
    ute(c)
    c.raw("</g>")
    tj = max(6, b * .055)
    for x0, y0, x1, y1 in ((x - tj, y - tj, x + b + tj, y), (x - tj, y + h, x + b + tj, y + h + tj * 1.5), (x - tj, y - tj, x, y + h + tj), (x + b, y - tj, x + b + tj, y + h + tj),
                           (x + b / 2 - tj * .4, y, x + b / 2 + tj * .4, y + h), (x, y + h * .36, x + b, y + h * .36 + tj * .7)):
        c.form([(x0, y0), (x1, y0), (x1, y1), (x0, y1)], farg, 1.3, skugga=None)
    if gardin:
        for k, x0 in ((1, x - tj), (-1, x + b + tj)):
            pts = [(x0, y - tj * 1.4), (x0 + k * b * .34, y - tj * 1.4), (x0 + k * b * .27, y + h * .35), (x0 + k * b * .09, y + h * .66), (x0 + k * b * .16, y + h * 1.0), (x0 - k * 2, y + h * 1.0)]
            c.form(pts, gardin, 1.3, skugga=None, wet=.4)
            for t in (.3, .6, .85):
                c.ink([(x0 + k * b * .34 * t, y - tj), (x0 + k * b * .24 * t, y + h * .35), (x0 + k * b * .09 * t, y + h * .64)], width=1, opacity=.35)
        c.form(stav((x - tj * 2.4, y - tj * 1.5), (x + b + tj * 2.4, y - tj * 1.5), 5), "#a37a48", 1.2, skugga=None)
    if kruka:
        kx, ky = x + b * .74, y + h
        for i in range(9):
            a = -math.pi / 2 + (i - 4) * .3
            c.ink([(kx, ky - 16), (kx + 20 * math.cos(a), ky - 18 + 26 * math.sin(a))], width=1.6, color="#5f7639")
            c.dot(kx + 21 * math.cos(a), ky - 18 + 27 * math.sin(a), 5, "#c8452f" if i % 2 else "#7d9149", 1)
        c.form([(kx - 11, ky - 18), (kx + 11, ky - 18), (kx + 8, ky), (kx - 8, ky)], "#b5653f", 1.3, skugga=(-3, 0))


def hylla(c, x0, x1, y, djup=10, farg="#a37a48") -> None:
    c.form([(x0, y), (x1, y), (x1, y + djup), (x0, y + djup)], farg, 1.4, skugga=None)
    c.glaze([(x0 + 4, y + djup), (x1 + 4, y + djup), (x1 + 4, y + djup + 9), (x0 + 4, y + djup + 9)], "skugga", .35, 3)


def burk(c, x, y, b, h, farg, rand="#f1e2bd") -> None:
    """En plåtburk med etikett utan text."""
    c.form([(x - b / 2, y - h), (x + b / 2, y - h), (x + b / 2, y), (x - b / 2, y)], farg, 1.3, skugga=(-3, 0))
    c.form([(x - b / 2 + 1, y - h * .72), (x + b / 2 - 1, y - h * .72), (x + b / 2 - 1, y - h * .30), (x - b / 2 + 1, y - h * .30)], rand, .9, skugga=None)
    c.form(oval(x, y - h, b / 2, b * .13), ljus(farg, .3), 1.1, skugga=None)


def glasburk(c, x, y, b, h, innehall) -> None:
    """En glasburk med karameller."""
    r = c.rng
    c.form([(x - b / 2, y - h * .82), (x + b / 2, y - h * .82), (x + b / 2, y), (x - b / 2, y)], "#dfe8e4", 1.3, skugga=None)
    for _ in range(round(b * h / 34)):
        c.dot(x + r.uniform(-.40, .40) * b, y - r.uniform(.07, .60) * h, r.uniform(2.4, 3.4), r.choice(innehall), 1)
    c.line((x - b * .34, y - h * .72), (x - b * .34, y - h * .16), 2.2, "#ffffff", opacity=.8)
    c.form([(x - b * .42, y - h * .82), (x + b * .42, y - h * .82), (x + b * .38, y - h), (x - b * .38, y - h)], "#8d9096", 1.2, skugga=None)


def fotogenlampa(c, x, y, s=1.0, tand=True, sladd=0) -> None:
    """En hängande lampa. (x, y) är krokens fäste i taket, och sladd hur mycket längre ner den hänger än vanligt."""
    c.line((x, y), (x, y + sladd + 60 * s), 1.6)
    y += sladd
    c.form([(x - 34 * s, y + 84 * s), (x - 12 * s, y + 58 * s), (x + 12 * s, y + 58 * s), (x + 34 * s, y + 84 * s)], "#4f6b50", 1.6, skugga=(-5, 0))
    c.form([(x - 9 * s, y + 84 * s), (x + 9 * s, y + 84 * s), (x + 7 * s, y + 104 * s), (x - 7 * s, y + 104 * s)], "#ffe9a8" if tand else "#dfe8e4", 1.2, skugga=None)
    c.form([(x - 13 * s, y + 104 * s), (x + 13 * s, y + 104 * s), (x + 10 * s, y + 116 * s), (x - 10 * s, y + 116 * s)], "#c9a24a", 1.3, skugga=None)


def lykta(c, x, y, s=1.0) -> None:
    """En stallykta. (x, y) är underkanten."""
    c.ink([(x - 9 * s, y - 30 * s), (x - 7 * s, y - 46 * s), (x + 7 * s, y - 46 * s), (x + 9 * s, y - 30 * s)], width=1.8)
    c.form([(x - 9 * s, y - 27 * s), (x + 9 * s, y - 27 * s), (x + 10 * s, y - 6 * s), (x - 10 * s, y - 6 * s)], "#ffe39a", 1.4, skugga=None)
    c.dot(x, y - 14 * s, 4 * s, "#fff6d8", 1)
    c.form([(x - 11 * s, y - 27 * s), (x + 11 * s, y - 27 * s), (x + 6 * s, y - 35 * s), (x - 6 * s, y - 35 * s)], "#7a4a3a", 1.3, skugga=None)
    c.form([(x - 11 * s, y - 6 * s), (x + 11 * s, y - 6 * s), (x + 12 * s, y), (x - 12 * s, y)], "#7a4a3a", 1.3, skugga=None)


def kvitto(c, pts, b=26) -> None:
    """En lång pappersremsa som hänger och rullar ihop sig."""
    v = [(x - b / 2, y) for x, y in pts]
    h = [(x + b / 2, y) for x, y in pts]
    c.form(v + h[::-1], "#fbf6e6", 1.3, skugga=None, wet=.4)
    from svglib import densify
    for i, (x, y) in enumerate(densify(pts, False, 9)):
        c.line((x - b * .34, y + 3), (x + b * c.rng.uniform(0, .1), y + 3), .9, "#3f4f70", opacity=.6)
        c.line((x + b * .2, y + 3), (x + b * .36, y + 3), .9, "#3f4f70", opacity=.6)


def stad(c, x, y, s=1.0, glod=True) -> None:
    """Ett städ på en kubbe."""
    c.form([(x - 24 * s, y - 34 * s), (x + 24 * s, y - 34 * s), (x + 27 * s, y), (x - 27 * s, y)], "#94765a", 1.6, skugga=(-6, 0))
    c.form(oval(x, y - 34 * s, 24 * s, 6 * s), "#d8b983", 1.2, skugga=None)
    c.form([(x - 14 * s, y - 36 * s), (x - 8 * s, y - 50 * s), (x - 26 * s, y - 56 * s), (x - 46 * s, y - 64 * s), (x - 20 * s, y - 68 * s), (x + 30 * s, y - 68 * s), (x + 30 * s, y - 58 * s), (x + 10 * s, y - 50 * s), (x + 16 * s, y - 36 * s)],
           "#5c5f66", 1.7, skugga=(-3, -4))
    if glod:
        c.form(stav((x - 22 * s, y - 71 * s), (x + 34 * s, y - 72 * s), 6 * s), "#f0903c", 1.2, skugga=None)
        c.line((x - 16 * s, y - 72 * s), (x + 22 * s, y - 73 * s), 2.4 * s, "#ffe39a")


def lagor(c, x, y, b, h) -> None:
    """Eld: mjuka tungor i tre färger, utan kontur."""
    r = c.rng
    for farg, bb, hh, n in (("#c9542c", 1.0, 1.0, 7), ("#f0903c", .84, .80, 6), ("#ffd978", .60, .52, 5), ("#fff3cf", .34, .28, 3)):
        for i in range(n):
            u = (i + .5) / n * 2 - 1
            px = x + u * b * .5 * bb
            ph = h * hh * (1 - .55 * abs(u)) * r.uniform(.7, 1.1)
            w = b * bb / n * .95
            lut = r.uniform(-.25, .25) * w * 2
            N.flat(c, [(px - w, y), (px - w * .9, y - ph * .32), (px - w * .25 + lut * .3, y - ph * .62), (px + lut, y - ph), (px + w * .3 + lut * .4, y - ph * .55), (px + w * .95, y - ph * .28), (px + w, y)], farg, .9)
    for _ in range(9):
        c.dot(x + r.uniform(-.5, .5) * b, y - h * r.uniform(.9, 1.7), r.uniform(1, 2), "#ffc56a", .9)


def tunna(c, x, y, b, h, del_="hel", farg="#94765a") -> None:
    """
    En öppen tunna, mitten i x och botten i y. del_: "bak" är insidan och den bortre kanten, "fram" det som står framför
    den som är i tunnan.
    """
    t = b * .44
    if del_ in ("hel", "bak"):
        markskugga(c, x - b * .5, x + b * .5, y)
        c.form(oval(x, y - h, t, b * .13), "#4a3a2c", 1.6, skugga=None)
    if del_ in ("hel", "fram"):
        kant = [(x - t, y - h), (x - t * .7, y - h + b * .09), (x, y - h + b * .13), (x + t * .7, y - h + b * .09), (x + t, y - h)]
        c.form([*kant, (x + b * .5, y - h * .52), (x + t, y - 3), (x + t * .5, y + 2), (x - t * .5, y + 2), (x - t, y - 3), (x - b * .5, y - h * .52)], farg, 1.8, skugga=(-6, 0))
        for u, bb in ((.80, .475), (.22, .475)):
            c.ink([(x - b * bb, y - h * u), (x, y - h * u + b * .11), (x + b * bb, y - h * u)], width=5, color="#5c5f66", taper=False)
        for u in (-.26, .02, .28):
            c.line((x + b * u, y - h + b * .12), (x + b * u, y - 1), 1, opacity=.45)


def balg(c, spets, bak, s=1.0) -> None:
    """En blåsbälg med spetsen i spets och brädorna öppna vid bak = (x, övre y, nedre y). Skaftet pekar bakåt."""
    (sx, sy), (x, y0, y1) = spets, bak
    k = 1 if sx > x else -1
    hals = sx - k * 24 * s
    c.form([(x, y0 + 3), (hals, sy - 6 * s), (hals, sy + 6 * s), (x, y1 - 3), (x - k * 8 * s, (y0 + y1) / 2 + (y1 - y0) * .22), (x + k * 3 * s, (y0 + y1) / 2), (x - k * 8 * s, (y0 + y1) / 2 - (y1 - y0) * .22)], "#7a4e30", 1.6, skugga=(-3 * k, -3))
    for u in (.25, .5, .75):
        c.ink([(x + k * 2 * s, y0 + (y1 - y0) * u), (hals, sy + (u - .5) * 8 * s)], width=1.1, opacity=.6)
    c.form(stav((x - k * 34 * s, y0 - 3 * s), (hals, sy - 6 * s), 7 * s), "#b08a5c", 1.5, skugga=None)
    c.form(stav((x - k * 6 * s, y1 + 2 * s), (hals, sy + 6 * s), 7 * s), "#b08a5c", 1.5, skugga=None)
    c.form([(hals - k * 3 * s, sy - 9 * s), (hals + k * 5 * s, sy - 7 * s), (sx, sy - 3 * s), (sx, sy + 3 * s), (hals + k * 5 * s, sy + 7 * s), (hals - k * 3 * s, sy + 9 * s)], "#5c5f66", 1.4, skugga=None)


def assja(c, x0, x1, y, h) -> None:
    """En murad ässja med glöd och eld i, utan springor mellan stenarna."""
    r = c.rng
    markskugga(c, x0, x1, y)
    c.form([(x0, y - h), (x1, y - h), (x1 + 4, y), (x0 - 4, y)], "#5a5651", 1.7, skugga=None)
    varv = 3
    for i in range(varv):
        hh = h / varv
        n = round((x1 - x0) / 40)
        b = (x1 - x0 + 4) / n
        for k in range(n + (i % 2)):
            px = x0 + (k + (.5 if i % 2 == 0 else 0)) * b
            bb = b if 0 < k < n or i % 2 == 0 else b * .62
            N.sten(c, min(x1 - bb * .38, max(x0 + bb * .38, px)), y - h + (i + .5) * hh, bb * .53, hh * .52, r.choice(N.STENFARG), 1.4, mossa=0)
    c.form([(x0 - 8, y - h - 8), (x1 + 8, y - h - 8), (x1 + 8, y - h + 6), (x0 - 8, y - h + 6)], "#8d8a88", 1.6, skugga=None)
    N.yta(c, [(x0 + 10, y - h - 7), (x1 - 10, y - h - 7), (x1 - 20, y - h - 17), ((x0 + x1) / 2, y - h - 22), (x0 + 20, y - h - 17)], "#3b322c", .5)
    for _ in range(34):
        x = r.uniform(x0 + 18, x1 - 18)
        c.dot(x, y - h - r.uniform(6, 17), r.uniform(3, 7), r.choice(("#f0903c", "#f7c35a", "#d9552c", "#5a3a2c")), 1)
    lagor(c, (x0 + x1) / 2, y - h - 12, (x1 - x0) * .56, 62)
