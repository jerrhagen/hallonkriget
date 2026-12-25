"""
Pysslingarnas huvudbonader: det som har ramlat ner mellan golvtiljorna, och som hör till yrket. Äggkoppen
sitter på hönsvakterskan, konservburken på skrotsamlaren och muttern på smeden. Ingen har toppluva.

Som i hattar.py: origo är huvudets mitt med radien 17, sedd från sidan, framifrån, bakifrån och snett. Mössan ska gå
att känna igen på siluetten i zoom 1, så varje sak har en egen form och inte bara en egen färg.
"""
from __future__ import annotations

import math

from people.hattar import hakband, ner
from people.dockstil import (Duk, blanda, flera, lapp, ljusare, lurv, morkare, oval, prickigt, randigt, rutigt, spegla, stickat, tvarrandigt)


def _ner(vy: str) -> float:
    """Bakifrån går kanten längre ner över håret."""
    return ner(vy, 4)


def _v(p, vy):
    """Speglar formen bakifrån, så att det som sticker ut åt ena hållet sitter på samma sida."""
    return [(-q[0], *q[1:]) for q in p] if vy == "bak" else p


def _snodd(c, vy, farg="#cdb27a"):
    """Ett snöre under hakan håller det som annars skulle ramla av."""
    if vy == "sida":
        c.strek([(-4, -7), (-1, 7), (5, 17)], 1.1, farg)
    elif vy == "fram":
        for s in (-1, 1):
            c.strek([(s * 13, -6), (s * 11.4, 8), (0, 18)], 1.1, farg)
    hakband(c, vy, farg, ner=18)


def ask(c: Duk, vy: str):
    """Hantlangaren: en tändsticksask, ställd på kant."""
    y = _ner(vy)
    _snodd(c, vy)
    c.form([(-17, -5 + y, 1), (-17.6, -23, 1), (16, -25, 1), (17, -7 + y, 1)], "#e0b348", 1.5, skugga=0.25)
    c.form([(-17.4, -9 + y * .6, 1), (17, -11 + y * .6, 1), (17, -6 + y, 1), (-17, -4.6 + y, 1)], "#6d4a38", 1.1, skugga=0)
    # Etiketten: en gran mellan två band
    for yy in (-21.4, -13.4):
        c.strek([(-17, yy), (16.4, yy - 1.6)], 1.5, "#a8382c", spets=False)
    c.form([(-5, -13.6, 1), (0, -21.6, 1), (5, -14.2, 1)], "gran", 0.8, skugga=0)
    c.form([(16, -25, 1), (21, -21, 1), (21, -6 + y, 1), (17, -7 + y, 1)], "#b98a34", 1.2, skugga=0.2)


def kotte(c: Duk, vy: str):
    """Skogshuggaren: en halv kotte."""
    y = _ner(vy)
    kant = [(16.6, -6 + y * .5), (15.6, -15), (10, -26), (2, -34)]
    c.form(lurv([(-1, -36), *[(-q[0], q[1]) for q in kant[::-1]], (0, -8 + y), *kant], 2.2, c.rng, tat=4), "#8a5c3a", 1.3, skugga=0.25)
    for r, (yy, w) in enumerate(((-12, 14), (-18, 12), (-24, 9), (-30, 5))):
        n = 4 - r // 2
        for i in range(n):
            x = -w + (2 * w) * (i + (0.5 if r % 2 else 0.25)) / n
            c.form([(x - 3.6, yy - 3), (x, yy + 2.6 + y * .3, 1), (x + 3.6, yy - 3), (x, yy - 4.4)], ("#a87447", "#b98553")[(i + r) % 2], 0.85, skugga=0.1)


def hyvelspan(c: Duk, vy: str):
    """Sågaren: håret fullt av hyvelspån, i stora lockar."""
    y = _ner(vy)
    c.form(lurv([(-15, -5 + y), (-17, -14), (-8, -21), (6, -21), (16, -14), (15, -6 + y), (0, -9 + y)], 1.6, c.rng), "#e6c48c", 1.2)
    for x, yy, r in ((-13, -15, 6.4), (-4, -22, 7.4), (7, -21, 6.6), (15, -13, 5.6), (1, -13 + y, 5)):
        c.form(oval(x, yy, r, r * 0.92), "#edd09c", 1.2, skugga=0.15)
        c.strek([(x + r * .5, yy), (x, yy + r * .5), (x - r * .45, yy), (x, yy - r * .42), (x + r * .2, yy - r * .1)], 0.85, "#8a6438")


def naver(c: Duk, vy: str):
    """Vedhuggaren: en näverrulle, vit med svarta streck och en flik som står ut."""
    y = _ner(vy)

    def mon(k, p):
        for x, yy, w in ((-9, -13, 5), (4, -18, 7), (-6, -24, 5), (9, -27, 4), (10, -12, 4), (-2, -30, 6)):
            k.strek([(x - w / 2, yy), (x + w / 2, yy + .5)], 1.5, "#4a3c32")
    if vy != "b45":         # då är fliken på andra sidan
        c.form(_v([(15, -30, 1), (24, -28), (23, -16), (16, -14, 1)], vy), "#d9b58a", 1.2)
    c.form(_v([(-15.6, -5 + y, 1), (-14, -33, 1), (-2, -35), (15.6, -31, 1), (16, -7 + y, 1), (0, -8 + y)], vy), "#efe8da", 1.5, monster=mon, skugga=0.25)
    c.form(_v([(-14, -33, 1), (0, -36.4), (15.6, -31, 1), (2, -29.6)], vy), "#c99a6a", 1.0, skugga=0)


def notskal(c: Duk, vy: str):
    """Stenröjaren: ett halvt valnötsskal, den bästa hjälmen under golvet."""
    y = _ner(vy)
    _snodd(c, vy)
    c.form([(-17.6, -4.6 + y * .6, 1), (-18, -14), (-11, -24.6), (0, -27.4), (11, -24.6), (18, -14), (17.6, -6 + y * .6, 1), (0, -8 + y)], "#b98a56", 1.6, skugga=0.3)
    for s in (-1, 1):
        c.strek([(s * 2, -26), (s * 7, -20), (s * 5, -14), (s * 9, -9 + y * .5)], 0.95, "#6b4a2c")
        c.strek([(s * 9, -23), (s * 13, -16), (s * 11.6, -10)], 0.85, "#6b4a2c")
    c.band([(0, -28), (0.6, -18), (0, -8 + y)], 2.2, "#d3a670", 0.8)
    c.strek([(-17.4, -6.6 + y * .6), (0, -10 + y), (17.4, -8 + y * .6)], 0.9, opacity=0.8)


def nackrosblad(c: Duk, vy: str):
    """Vattenbäraren: ett näckrosblad mot stänket, med en droppe som rullar."""
    y = _ner(vy) * .6
    c.form([(-27, -7 + y), (-18, -14), (-6, -18), (3, -17, 1), (5, -13, 1), (8, -17.4, 1), (20, -13), (28, -6 + y), (18, -5.4 + y), (0, -8 + y), (-18, -4 + y)], "#7c9a52", 1.5, skugga=0.22)
    for a, b in (((4, -13.5), (-20, -8)), ((4, -13.5), (-7, -7.4 + y)), ((5, -13.5), (12, -6.8 + y)), ((5, -13.5), (23, -8))):
        c.strek([a, ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2 - .8), b], 0.75, "#46582c")
    c.form(oval(-12, -13.4, 3.4, 2.6), "vatten_ljus", 0.85, skugga=0)
    c.dot(-11.2, -14.2, 0.7, "#ffffff")


def mjolpase(c: Duk, vy: str):
    """Mjölnaren: en liten mjölpåse av papper, uppochner, så att hörnen står upp."""
    y = _ner(vy)
    c.form([(-15.6, -4.6 + y, 1), (-16.4, -20), (-19, -33, 1), (-9, -29), (0, -28), (9, -29.4), (18.6, -34, 1), (16.6, -20), (16, -6 + y, 1), (0, -8 + y)], "#f0e8d6", 1.5, skugga=0.24)
    c.form([(-16, -14, 1), (16.4, -15, 1), (16.2, -10.6 + y * .4, 1), (-15.8, -9 + y * .4, 1)], "#6f8fb4" if vy != "bak" else "#6f8fb4", 0.9, skugga=0)
    c.strek([(-8, -27), (-6, -18)], 0.75, opacity=0.6)
    c.strek([(9, -28), (6, -19)], 0.75, opacity=0.6)
    c.glaze(oval(4, -23, 5, 4), "#ffffff", 0.8, 1)


def kakform(c: Duk, vy: str):
    """Bagaren: en veckad kakform."""
    y = _ner(vy)
    topp = [(-22 + 44 * i / 12, -31 + (2.4 if i % 2 else -1.4) - 1.5 * math.sin(math.pi * i / 12), 1) for i in range(13)]
    c.form([(-14.6, -5 + y, 1), *topp, (15, -7 + y, 1), (0, -8 + y)], "#fbf4e4", 1.5, skugga=0.22)
    for i in range(1, 12):
        x = -22 + 44 * i / 12
        c.strek([(x, topp[i][1] + 2), (x * 0.68, -9 + y)], 0.8, opacity=0.62)
    c.strek([(-21, -28), (0, -31), (21, -28)], 0.9, "#c04a3c", 0.9, spets=False)


def kapsyl(c: Duk, vy: str):
    """Bryggaren: en kapsyl, räfflad runt om."""
    y = _ner(vy) * .7
    n = 13
    kant = [(-20 + 40 * i / n, -6 + y + (2.2 if i % 2 else -1.6), 1) for i in range(n + 1)]
    c.form([(-15, -20), (0, -22.6), (15, -20.6), (19, -13), *kant[::-1], (-19, -12)], "#5d7d56", 1.5, skugga=0.24)
    for i in range(1, n):
        x = -20 + 40 * i / n
        c.strek([(x * 0.86, -15), (x, -6 + y)], 0.75, opacity=0.6)
    c.form(oval(0, -19.4, 11, 2.7), "#d9b24a", 0.9, skugga=0)
    c.strek([(-13, -17), (-9, -19.4)], 1.4, "#ffffff", 0.7)


def tehuva(c: Duk, vy: str):
    """Kokerskan: en stickad tehuva med garnboll på toppen och hål för öronen."""
    y = _ner(vy)

    def mon(k, p):
        randigt("#a5553f", 6.4, 2.4, 0.75)(k, p)
        stickat(opacity=0.2)(k, p)
    c.form([(-17, -3 + y * .6, 1), (-18.4, -14), (-13, -25), (0, -30), (13, -25), (18.4, -14), (17, -5 + y * .6, 1), (0, -8 + y)], "#efe3c8", 1.5, monster=mon, skugga=0.24)
    c.form(lurv(oval(0, -32, 5.6, 5.2), 1.2, c.rng), "#a5553f", 1.1)
    c.form([(-18, -8 + y * .5), (0, -12.4 + y * .8), (18, -9.6 + y * .5), (18, -3.4 + y * .6), (0, -7 + y), (-18, -1.6 + y * .6)], "#a5553f", 1.2, monster=randigt("blck", 3, .6, .4), skugga=0.12)


def aggkopp(c: Duk, vy: str):
    """Hönsvakterskan: äggkoppen upp och ner, med foten i vädret."""
    y = _ner(vy)
    _snodd(c, vy)
    c.form([(-9, -34, 1), (9, -34.6, 1), (10, -31), (3, -29), (3, -25), (-3, -25), (-3, -29), (-10, -30.6)], "#f4efe2", 1.3, skugga=0.2)
    c.form([(-17, -4.6 + y * .7, 1), (-15.6, -16), (-9, -24.6), (0, -26), (9, -24.8), (15.8, -16), (17, -6 + y * .7, 1), (0, -8 + y)], "#f4efe2", 1.5, skugga=0.26)
    c.strek([(-16, -11 + y * .3), (0, -14 + y * .6), (16.2, -12 + y * .3)], 2.6, "#d8a53e", spets=False)
    c.dot(-7, -19, 1.2, "#b4473a")
    c.dot(0, -20.4, 1.2, "#b4473a")
    c.dot(7, -19.4, 1.2, "#b4473a")


def artskida(c: Duk, vy: str):
    """Gåsvaktaren: en öppen ärtskida, och en gåsfjäder som är längre än han själv är bred."""
    y = _ner(vy) * .7
    s = -1 if vy == "bak" else 1
    # Fjädern lutar bakåt och åt vänster hand: snett framifrån står den rakt upp
    x, k = {"sida": (-6, -1), "fram": (8, 1), "bak": (-8, -1), "f45": (2, 0.5), "b45": (-9, -1)}[vy]
    c.form([(x, -14), (x + k * 3, -28), (x + k * 11, -42), (x + k * 19, -47), (x + k * 18, -35), (x + k * 11, -23), (x + k * 3, -13)], "#f6f1e4", 1.2, skugga=0.15)
    c.strek([(x, -13), (x + k * 8, -30), (x + k * 18, -46)], 0.8)
    for t in (0.35, 0.55, 0.75):
        c.strek([(x + k * 18 * t, -13 - 33 * t), (x + k * (18 * t + 5), -16 - 33 * t)], 0.65, opacity=0.6)
    c.form([(-26, -9 + y), (-17, -15), (0, -18.6), (17, -15.6), (27, -13), (20, -7 + y), (0, -5.6 + y), (-18, -4 + y)], "#7e9a4a", 1.5, skugga=0.22)
    for xx, r in ((-11, 3.6), (-3, 4.2), (5.6, 4), (13, 3.2)):
        c.form(oval(xx, -12.6 + y * .6, r, r), "#a9c063", 0.95, skugga=0.12)


def potatis(c: Duk, vy: str):
    """Grisskötaren: en halv urgröpt potatis som har börjat gro."""
    y = _ner(vy)
    c.form([(-17, -4 + y * .6, 1), (-19, -13), (-14, -22), (-4, -26), (8, -24), (17, -17), (17.6, -6 + y * .6, 1), (0, -8 + y)], "#b98f5a", 1.5, skugga=0.28)
    for x, yy in ((-10, -14), (4, -19), (11, -12), (-3, -12)):
        c.strek([(x - 1.8, yy), (x, yy + .9), (x + 1.8, yy - .2)], 0.95, "#5f4326")
    s = {"bak": -1, "b45": -0.5}.get(vy, 1)
    c.band([(s * 5, -23), (s * 7, -28), (s * 5.6, -33)], 2.1, "#c9d08a", 0.8)
    for x, yy, r in ((0.6, -35, .5), (10.6, -35.6, -.4), (6, -38.6, 1.5)):
        c.form(oval(s * x, yy, 5, 2.7, s * r), "#7e9a4a", 0.9, skugga=0.1)


def ulltuss(c: Duk, vy: str):
    """Fåraherden: en tuss ull, som ett moln."""
    y = _ner(vy)
    lockar = ((-14, -10, 8), (-10, -20, 8.4), (0, -25, 9), (11, -20, 8.2), (15, -10, 7.6), (0, -14, 11), (-6, -8 + y, 6), (7, -8 + y, 6))
    c.form(lurv([(-19, -6 + y), (-22, -14), (-15, -26), (0, -32), (15, -26), (22, -14), (19, -7 + y), (0, -5 + y)], 1.8, c.rng, tat=5, ner=0.1), "#f3ecdc", 1.4, skugga=0.2)
    for x, yy, r in lockar:
        a = c.rng.uniform(0, 6)
        c.strek([(x + r * .5 * math.cos(a + t), yy + r * .46 * math.sin(a + t)) for t in (0, 1.2, 2.4, 3.6, 4.4)], 0.8, opacity=0.55)


def hallon(c: Duk, vy: str):
    """Bärplockaren: ett hallon på huvudet, med fodret kvar som krage på toppen."""
    y = _ner(vy)
    c.form([(-16.6, -5 + y * .7), (-18, -14), (-12, -25), (0, -29), (12, -25), (18, -14), (16.6, -6 + y * .7), (0, -7 + y)], "#a82c42", 1.4, skugga=0.24)
    for yy, w, n in ((-10 + y * .4, 14, 4), (-17, 13, 4), (-23.4, 8, 3)):
        for i in range(n):
            x = -w + 2 * w * i / (n - 1)
            c.form(oval(x, yy, 4.7, 4.3), "#c8405a", 0.95, skugga=0.14)
            c.dot(x + 1.2, yy - 1.4, 0.8, "#f3b9c0", 0.9)
    for a in (-1.25, -0.6, 0, 0.6, 1.25):
        c.form([(math.sin(a - .25) * 2, -27), (math.sin(a) * 11, -27 - math.cos(a) * 8, 1), (math.sin(a + .25) * 2 + 1, -27)], "#7e9a4a", 0.9, skugga=0)


def korvskiva(c: Duk, vy: str):
    """Slaktaren: en skiva korv, på sned som en basker."""
    y = _ner(vy)
    c.form(_v([(-22, -10), (-17, -18), (-2, -23), (14, -21), (22, -14), (18, -7 + y * .5), (0, -8 + y), (-16, -4 + y * .5)], vy), "#c9705c", 1.6, skugga=0.24)
    c.form(_v([(-17, -12), (-12, -17), (0, -20.6), (12, -18.6), (17.6, -13.6), (12, -10.6), (0, -11), (-12, -9)], vy), "#d98a78", 0.8, skugga=0)
    for x, yy in ((-10, -13), (-3, -17), (4, -13.4), (10, -16), (-4, -11.6), (13, -12.4)):
        c.form(oval(-x if vy == "bak" else x, yy, 1.7, 1.2), "#f4e3d2", 0.4, skugga=0)


def konservburk(c: Duk, vy: str):
    """Skrotsamlaren: en konservburk, med locket uppfläkt."""
    y = _ner(vy)
    if vy != "b45":
        c.form(_v([(-12, -31, 1), (-19, -36), (-22, -45), (-14, -49), (-3, -44), (4, -33, 1)], vy), "#c3c8ca", 1.3, skugga=0.2)
    c.form([(-15.8, -5 + y, 1), (-15, -30, 1), (0, -32.4), (15.4, -31, 1), (16, -7 + y, 1), (0, -8 + y)], "#aeb4b6", 1.5, skugga=0.32)
    c.form([(-15.6, -11 + y * .6, 1), (-15.2, -24, 1), (0, -25.6), (15.4, -25, 1), (15.8, -12.6 + y * .6, 1), (0, -13 + y * .8)], "#c9563f", 1.0, skugga=0.12)
    c.form(oval(0, -19 + y * .3, 5.4, 4), "#efe2c4", 0.8, skugga=0)
    for yy in (-28, -8 + y):
        c.strek([(-15, yy), (0, yy - 1.4), (15.4, yy - .6)], 0.8, opacity=0.6)
    if vy == "b45":         # locket är uppfläkt rakt mot oss
        c.form([(-8, -31, 1), (-11.6, -37), (-9.6, -45), (0, -48.6), (10, -45), (11.8, -37), (8.4, -31.4, 1)], "#c3c8ca", 1.3, skugga=0.2)


def mutter(c: Duk, vy: str):
    """Smeden: en stor järnmutter, med håret rakt upp genom hålet."""
    y = _ner(vy)
    c.form(lurv([(-8, -20), (-9, -30), (-2, -36), (5, -35), (9, -28), (8, -20)], 3.6, c.rng), "#4a3c32", 1.2)
    c.form([(-19.6, -10 + y * .5, 1), (-19, -20, 1), (-8, -24, 1), (9, -24.4, 1), (19.6, -20.6, 1), (19.6, -10 + y * .5, 1), (9, -5.4 + y, 1), (-8, -5 + y, 1)], "#7d8289", 1.6, skugga=0.3)
    c.strek([(-8.4, -23), (-8, -6 + y)], 1.0)
    c.strek([(9.4, -23.4), (9, -6.4 + y)], 1.0)
    c.strek([(-5, -20), (5, -20.4)], 1.6, "#d5d9db", 0.85)


def garnnystan(c: Duk, vy: str):
    """Stickerskan: ett halvt garnnystan med stickorna genom."""
    y = _ner(vy)
    for a, b in (((-19, -30), (14, -14)), ((20, -33), (-12, -14))):
        c.band([a, b], 2.0, "#d9c08a", 0.8)
        c.form(oval(a[0], a[1], 2.4, 2.4), "#8a5a34", 0.8, skugga=0)
    c.form([(-17, -4.6 + y * .7), (-18.6, -14), (-12, -25), (0, -28.6), (12, -25), (18.6, -14), (17, -6 + y * .7), (0, -7 + y)], "#8f6d8a", 1.5, skugga=0.24)
    for q in ([(-17, -10), (-4, -20), (9, -27)], [(-15, -18), (-4, -25), (4, -28)], [(-12, -7), (2, -17), (15, -21)], [(-2, -7.6), (8, -13), (18, -14)],
              [(-17, -14), (-9, -8)], [(-10, -23), (0, -14), (4, -8)], [(2, -27), (10, -18), (13, -9)]):
        c.strek(q, 0.85, "#5d4259", 0.8)


def laderlapp(c: Duk, vy: str):
    """Garvaren: en skinnlapp med håll runt kanten, dragen samman med en rem."""
    y = _ner(vy)
    kant = [(-17 + 34 * i / 8, -5.4 + y * .7 + (2.6 if i % 2 else -1.8), 1) for i in range(9)]
    c.form([(-14, -19), (-3, -24), (9, -22.4), (17, -14), *kant[::-1], (-18, -12)], "#8a5a38", 1.5, skugga=0.26)
    c.strek([(-16, -11 + y * .4), (0, -14 + y * .7), (16.4, -12 + y * .4)], 1.7, "#d9bc8a", spets=False)
    for x in (-10, -4, 3, 9):
        c.strek([(x, -15.4 + y * .5), (x + .6, -10.6 + y * .5)], 1.0)
    s = {"bak": -1, "b45": 0.14}.get(vy, 1)
    for d in (0, 4):
        c.strek([(-s * 15, -11), (-s * (20 + d * .4), -6 + d), (-s * (19 + d), 1 + d)], 1.5, "#d9bc8a")


def tradrulle(c: Duk, vy: str):
    """Handlaren: en trådrulle, den närmaste han kommer en hög hatt."""
    y = _ner(vy)
    c.form([(-11.6, -11, 1), (-11, -30, 1), (0, -31), (11.4, -30.6, 1), (12, -12, 1)], "#4f6f96", 1.4, monster=tvarrandigt("#2f4a70", 2.9, 0.7, 0.8), skugga=0.3)
    c.form([(-15.6, -30), (-13, -34.6), (0, -36), (13.6, -35), (16, -31), (8, -28.4), (-8, -28)], "#d9b27a", 1.4, skugga=0.2)
    c.form([(-20.6, -8 + y * .6), (-16, -13), (0, -15), (16, -13.6), (21, -9 + y * .6), (13, -5.4 + y * .8), (0, -5.6 + y), (-13, -4.6 + y * .8)], "#d9b27a", 1.5, skugga=0.2)
    if vy == "b45":
        return
    s = -1 if vy == "bak" else 1
    c.strek([(s * 11.6, -17), (s * 18, -20), (s * 21, -14), (s * 25, -17)], 1.2, "#4f6f96")


def kaffematt(c: Duk, vy: str):
    """Rostaren: ett kaffemått i koppar, med skaftet bakåt."""
    y = _ner(vy)
    if vy == "sida":
        c.band([(-14, -15), (-24, -19), (-34, -20)], 3.6, "#b9713f", 1.1)
        c.dot(-32.6, -20, 1.0)
    elif vy == "fram":
        c.band([(14, -16), (22, -21), (29, -27)], 3.4, "#b9713f", 1.1)
    elif vy == "f45":
        c.band([(2, -22), (5, -28), (7, -34)], 3.4, "#b9713f", 1.1)
    else:
        c.band([(-14, -16), (-22, -21), (-29, -27)], 3.4, "#b9713f", 1.1)
    c.form([(-16.6, -5 + y * .8, 1), (-15, -24, 1), (0, -26), (15.4, -24.6, 1), (17, -7 + y * .8, 1), (0, -8 + y)], "#c9814a", 1.5, skugga=0.3)
    c.strek([(-16, -9 + y * .6), (0, -12 + y * .8), (16.4, -10.6 + y * .6)], 1.0, opacity=0.8)
    c.strek([(-9, -21), (-9.6, -13)], 1.9, "#f0c79a", 0.85)


def vedskiva(c: Duk, vy: str):
    """Vedkastaren: en kluven vedbit med barken kvar, fastbunden på huvudet."""
    y = _ner(vy)
    _snodd(c, vy, "#a83f34")
    c.form([(-18, -5 + y * .7, 1), (-19, -21, 1), (-16, -28, 1), (17, -31, 1), (20, -22, 1), (18.4, -7 + y * .7, 1), (0, -8 + y)], "#6f5542", 1.6, monster=randigt("#3f2f24", 4.6, 1.1, 0.7), skugga=0.25)
    c.form([(-18, -21, 1), (-15.6, -28, 1), (16.6, -31, 1), (19.4, -23, 1), (0, -20)], "#e6c48c", 1.2, skugga=0)
    c.ink([(-10, -24.4), (0, -27), (11, -26.4), (8, -23.8), (-4, -22.6)], closed=True, width=0.7, opacity=0.7)


def strumpa(c: Duk, vy: str):
    """Rekryten: en alldeles för stor raggsocka, med hälen i nacken och tån dinglande."""
    y = _ner(vy)
    rand = tvarrandigt("#b4473a", 40, 5)
    if vy == "sida":
        c.form([(-15, -10, 1), (-17, -22), (-24, -27), (-32, -20), (-35, -7), (-34, 4), (-28, 7), (-24, 1), (-25, -9), (-20, -14)], "#9b958a", 1.4, monster=stickat(), skugga=0.24)
        c.form([(-34.6, -2), (-34, 5), (-28, 7.6), (-24.6, 1), (-29, -2)], "#b4473a", 1.1, skugga=0.12)
        c.form([(-15.6, -9, 1), (-19, -21), (-12, -28), (0, -28), (11, -22), (15.6, -11, 1)], "#9b958a", 1.4, monster=stickat(), skugga=0.2)
        c.form([(-19, -18), (-21, -25), (-13, -29), (-8, -27)], "#b4473a", 1.1, skugga=0.12)
    elif vy == "f45":
        # Hälen är rakt bakom huvudet, och tån dinglar fram bredvid örat
        c.form([(12, -20), (20, -19), (24.6, -10), (25, 2), (20.4, 6.4), (16.4, 1), (17, -9), (12, -13)], "#9b958a", 1.4, monster=stickat(), skugga=0.24)
        c.form([(24.8, -3), (24.6, 3), (20.2, 6.8), (16.2, 1), (20, -2)], "#b4473a", 1.1, skugga=0.12)
        c.form([(-15.6, -9, 1), (-16, -20), (-9, -27.4), (0, -28.6), (10, -26.4), (16, -19), (15.6, -10, 1)], "#9b958a", 1.4, monster=stickat(), skugga=0.2)
    elif vy == "b45":
        c.form([(-15.6, -9, 1), (-19, -20.6), (-12, -28), (0, -28.4), (11, -23), (15.6, -11, 1)], "#9b958a", 1.4, monster=stickat(), skugga=0.2)
        c.form([(-8, -21), (-16, -25), (-25, -20), (-28.6, -8), (-28, 4), (-22, 7.4), (-17.6, 1.4), (-18.4, -8), (-13, -13)], "#9b958a", 1.4, monster=stickat(), skugga=0.24)
        c.form([(-28.6, -2), (-28, 5), (-22, 7.8), (-18, 1.4), (-23, -2)], "#b4473a", 1.1, skugga=0.12)
    else:
        s = -1 if vy == "bak" else 1

        def v(p):
            return [(s * q[0], *q[1:]) for q in p]
        c.form(v([(10, -24), (20, -26), (27, -18), (28, -5), (27, 5), (21, 7), (18, 1), (19, -9), (13, -14)]), "#9b958a", 1.4, monster=stickat(), skugga=0.22)
        c.form(v([(28, -2), (27, 5), (21, 7.4), (18, 1), (22, -2)]), "#b4473a", 1.1, skugga=0.12)
        c.form(v([(-15.6, -9, 1), (-16, -20), (-7, -28), (6, -29), (15, -23), (15.6, -10, 1)]), "#9b958a", 1.4, monster=stickat(), skugga=0.22)
    c.form([(-16.4, -3 + y * .7), (0, -7.6 + y), (16.4, -5 + y * .7), (17, -12), (0, -15 + y * .5), (-17, -10)], "#c9c2b2", 1.2, monster=randigt("blck", 2.9, 0.6, 0.5), skugga=0.12)


def ekollon(c: Duk, vy: str):
    """Slangbellepojken: hatten av ett ekollon, liten och med skaft."""
    y = _ner(vy)
    c.band([(0, -23), (1.6, -28), (5, -31)], 2.6, "#7a5a38", 1.0)
    c.form([(-18.6, -7 + y * .6), (-16.6, -16), (-9, -23), (0, -24.6), (9, -23), (16.6, -16.6), (18.6, -8 + y * .6), (9, -6 + y * .9), (0, -6.6 + y), (-9, -5 + y * .9)], "#a58348", 1.5, monster=flera(rutigt("#6b5028", 5.2, 1.0, 0.8)), skugga=0.26)


def servett(c: Duk, vy: str):
    """Kaffedrängen: en bruten servett, som på fint kalas."""
    y = _ner(vy)
    c.form([(-15, -8, 1), (-24, -23, 1), (-12, -21), (-9, -34, 1), (0, -25), (9, -35, 1), (12, -21.6), (24, -24, 1), (15.6, -9, 1), (0, -12)], "#fbf6ea", 1.4, skugga=0.2)
    for a, b in (((-9, -32), (-4, -13)), ((9, -33), (4, -13.6)), ((-22, -22), (-10, -11)), ((22, -23), (10, -12))):
        c.strek([a, b], 0.75, opacity=0.6)
    c.form([(-16.4, -4 + y * .7), (0, -7.6 + y), (16.4, -5.4 + y * .7), (16.8, -11), (0, -14 + y * .5), (-16.8, -10)], "#fbf6ea", 1.2, skugga=0.12)
    c.strek([(-16, -7 + y * .5), (0, -10.8 + y * .8), (16, -8.4 + y * .5)], 1.5, "#b4473a", spets=False)


def kork(c: Duk, vy: str):
    """Katapultens karlar: en bred kork."""
    y = _ner(vy)
    c.form([(-16, -5 + y * .8, 1), (-18, -24, 1), (0, -26), (18, -24.6, 1), (16.4, -7 + y * .8, 1), (0, -8 + y)], "#cfa06a", 1.5, monster=prickigt("#7a5230", 5, 0.9, 0.8), skugga=0.26)
    c.form([(-18, -24, 1), (0, -27.4), (18, -24.6, 1), (0, -21.6)], "#e0b985", 1.0, skugga=0)
