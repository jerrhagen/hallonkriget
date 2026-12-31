"""
Det som rör sig runt husen: byggarnas stege, ställning och taklagskrans, fönsterluckorna och lakanet på ett taget
hus, virket och stenen som ligger kvar när något har rivits, och det lilla livet (fjärilar, fåglar, bin och flugor).

    python art/render.py liv        # game/art/liv/liv@2x.png och liv.json
    python art/liv/bilder.py        # art/out/liv.jpg, alla bilder på gräs

Samma duk, packning och mått som art/effekter/effekter.py, med ett världspixel per enhet när skalan är 1.
"""
from __future__ import annotations

import json
import math
import sys
from pathlib import Path

if __name__ == "__main__":
    sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from people.docka import packa, rendera_delar
from people.dockstil import Duk, oval

TAU = math.tau
NAMN = "liv"
BILDER: dict[str, tuple] = {}      # namn -> (ritfunktion, skala i världen)
NYTT, NYTT2, MORKT = "#dcb67a", "#c99f63", "#a77f4c"


def bild(namn: str, skala: float = 1.0, antal: int = 0):
    def lagg_till(f):
        if antal == 0:
            BILDER[namn] = (f, skala)
        for i in range(antal):
            BILDER[f"{namn}_{i}"] = (lambda c, i=i: f(c, i), skala)
        return f
    return lagg_till


# ---------------------------------------------------------------------------
# Bygget


@bild("stege")
def stege(c: Duk):
    """Byggstegen, 100 hög. Spelet drar ut den efter takfotens höjd."""
    for i in range(9):
        y = -7 - i * 10.6
        c.band([(-6.4, y), (6.6, y + 0.6 * (i % 2))], 2.1, NYTT2, 0.55)
    for x in (-6.5, 6.5):
        c.band([(x, 0), (x * 0.92, -100)], 3.0, NYTT, 0.8)


@bild("stallning")
def stallning(c: Duk):
    """Ett ställningsben: två störar med snedsträva, 100 högt. Plankorna ligger ovanpå."""
    c.band([(-7, 0), (6, -52), (-5, -98)], 2.0, MORKT, 0.6)
    for x in (-7, 7):
        c.band([(x, 0), (x * 0.9, -106)], 3.2, NYTT, 0.85)
    for y in (-30, -99):
        c.band([(-10, y), (10, y - 1)], 2.6, NYTT2, 0.7)
    for x, y in ((-6.6, -30), (6.6, -31), (-6.2, -99), (6.2, -100)):
        c.strek([(x - 2, y - 2), (x + 2, y + 2)], 1.1, "#e9dcb8")


@bild("planka")
def planka(c: Duk):
    """Gångbrädan på ställningen, 100 lång: två plank bredvid varandra."""
    c.form([(-50, -3, 1), (50, -3.6, 1), (52, 0, 1), (-48, 0.6, 1)], NYTT, 0.8, skugga=0)
    c.form([(-48, 0.6, 1), (52, 0, 1), (52, 3.4, 1), (-48, 4, 1)], NYTT2, 0.8, skugga=0.1)
    c.strek([(-30, -1.4), (4, -1.8)], 0.5, opacity=0.5)
    c.strek([(12, 2.2), (38, 1.6)], 0.5, opacity=0.5)


@bild("krans")
def krans(c: Duk):
    """Taklagskransen: granris, två band och en stake på nocken."""
    c.band([(0, 0), (0.6, -26)], 2.2, NYTT2, 0.7)
    r = c.rng
    for lager in range(2):
        for i in range(26):
            a = TAU * i / 26
            x, y = 9.5 * math.cos(a), -34 + 9 * math.sin(a)
            for k in (-0.9, 0.0, 0.8):
                b = a + 1.2 + k
                c.strek([(x, y), (x + 4.4 * math.cos(b), y + 4.0 * math.sin(b))], 1.25, r.choice(["#4f6b3a", "#5f7d43", "#3f5a33", "#7c9450"]), 1.0, amp=0.1)
    for x, f in ((-3, "#c8452f"), (2, "#e8c04a")):
        c.form([(x, -26, 1), (x + 3, -26, 1), (x + 4.5, -15, 1), (x + 2.4, -12, 1), (x + 0.6, -14, 1)], f, 0.6, skugga=0)


@bild("lucka", antal=2)
def lucka(c: Duk, i: int):
    """En fönsterlucka, 12 bred och 30 hög, upphängd i vänsterkanten. 0 är Torpets, 1 Storgårdens."""
    f = ("#5f7f4e", "#7c8a94")[i]
    c.form([(0, 0, 1), (12, 0, 1), (12, -30, 1), (0, -30, 1)], f, 0.9, skugga=0.1)
    for x in (4, 8):
        c.strek([(x, -1), (x, -29)], 0.5, opacity=0.6)
    c.band([(1.5, -25), (10.5, -25)], 2.0, f, 0.5)
    c.band([(1.5, -5), (10.5, -5)], 2.0, f, 0.5)


@bild("lakan")
def lakan(c: Duk):
    """Lakanet som hängs ut genom fönstret när huset är taget. Hänger i överkanten."""
    c.form([(-12, 0, 1), (12, -0.5, 1), (12.6, 13), (11.4, 27), (7, 25), (3, 28.4), (-2, 25.5), (-7, 28), (-12.2, 26), (-12.6, 12)], "#f4f0e4", 0.9, skugga=0.22)
    for x in (-6, 0, 6):
        c.strek([(x, 3), (x + 0.8, 14), (x - 0.4, 22)], 0.55, opacity=0.4)


# ---------------------------------------------------------------------------
# Det som ligger kvar


@bild("rasvirke", antal=3)
def rasvirke(c: Duk, i: int):
    """Brädor och bjälkar i en hög efter ett rivet hus."""
    c.glaze(oval(2, 1, 44, 10), "skugga", opacity=0.42, blur=3)
    r = c.rng
    farger = [NYTT, NYTT2, "#a34a36", "#8f8574", "#b9684a", "#dcd3bf"]
    for k in range(15):
        y = 5 - k * 1.55
        ln = r.uniform(15, 36) * (1 - k / 30)
        a = r.uniform(-0.38, 0.38) + (0.5 if k % 6 == i else 0)
        x = r.uniform(-16, 16) * (1 - k / 20)
        dx, dy = ln * math.cos(a), ln * math.sin(a) * 0.6
        c.band([(x - dx, y - dy), (x + dx, y + dy)], r.uniform(3.2, 5.4), r.choice(farger), 0.85)
    for _ in range(7):
        x, y = r.uniform(-42, 42), r.uniform(1, 9)
        c.band([(x - 3, y), (x + 3, y + r.uniform(-2, 2))], 1.6, "kluven_ved", 0.5)


@bild("rassten", antal=3)
def rassten(c: Duk, i: int):
    """Stenar i en hög: grunden, skorstenen eller gärdsgården."""
    c.glaze(oval(1, 1, 27, 8), "skugga", opacity=0.42, blur=2.5)
    r = c.rng
    for rad, (n, y) in enumerate(((5, 1), (4, -4.5), (2, -9.5))):
        for k in range(n):
            x = (k - (n - 1) / 2) * 10.4 + r.uniform(-2, 2)
            s = r.uniform(4.6, 6.8)
            c.form([(x + s * math.cos(t) * r.uniform(0.85, 1.12), y - s * 0.35 + s * 0.68 * math.sin(t) * r.uniform(0.85, 1.12)) for t in [q * TAU / 8 for q in range(8)]],
                   r.choice(["#9a938c", "#b5aca0", "#857d77", "#a8a7a2"]), 0.9, skugga=0.2)


@bild("sten", antal=4)
def sten(c: Duk, i: int):
    """En lös sten som rasar ur muren."""
    r = c.rng
    s = (5.4, 6.4, 4.4, 5.8)[i]
    c.form([(s * math.cos(t) * r.uniform(0.85, 1.1), s * 0.8 * math.sin(t) * r.uniform(0.85, 1.1)) for t in [q * TAU / 8 for q in range(8)]],
           ("#9a938c", "#b5aca0", "#857d77", "#a8a7a2")[i], 0.9, skugga=0.2)


@bild("brada", antal=4)
def brada(c: Duk, i: int):
    """En bräda som faller. Två är målade, två är råa."""
    ln = (17, 13, 20, 10)[i]
    c.band([(-ln, 0), (ln, 0.4)], (4.4, 5.0, 3.8, 5.2)[i], ("#a34a36", NYTT, NYTT2, "#dcd3bf")[i], 0.85)
    c.strek([(-ln * 0.6, -0.6), (ln * 0.4, -0.4)], 0.45, opacity=0.5)


@bild("panna", antal=2)
def panna(c: Duk, i: int):
    """En takpanna som glider ner."""
    c.form([(-5, -3, 1), (5, -3.4, 1), (5.4, 3, 1), (-4.6, 3.6, 1)], ("#c0633f", "#7b868b")[i], 0.8, skugga=0.15)
    c.strek([(-1, -3), (-0.8, 3.2)], 0.6, opacity=0.6)


@bild("grushog", antal=2)
def grushog(c: Duk, i: int):
    """Gruset som har tippats på stigen och ska krattas ut."""
    c.glaze(oval(2, 2, 30, 8), "skugga", opacity=0.38, blur=2.5)
    c.form([(-29, 4), (-21, -5), (-8, -14), (3, -16 - i), (14, -11), (25, -2), (30, 4), (10, 8), (-12, 8)], "#cfc8b8", 0.9, skugga=0.22)
    r = c.rng
    for _ in range(70):
        x = r.uniform(-25, 26)
        y = 6 - r.random() * 18 * max(0.05, 1 - abs(x) / 29)
        c.dot(x, y, r.uniform(0.6, 1.5), r.choice(["#a69f92", "#eae4d6", "#8d867b", "#b9b2a4"]), 0.9)


# ---------------------------------------------------------------------------
# Det lilla livet


@bild("fjaril", 1.0, antal=6)
def fjaril(c: Duk, i: int):
    """Tre fjärilar (citronfjäril, blåvinge, nässelfjäril) med vingarna uppe och nere."""
    f, prick = (("#e9d75a", "#d9a13a"), ("#8aa9d2", "#f3efe2"), ("#d9743a", "#3d2f28"))[i // 2]
    if i % 2 == 0:
        for k in (-1, 1):
            c.form([(0, 0), (4.6 * k, -4.4), (6.6 * k, -2.4), (5.2 * k, 0.6), (4.4 * k, 3.6), (1.6 * k, 2.6)], f, 0.6, skugga=0)
            c.dot(4.4 * k, -1.8, 0.8, prick, 1.0)
    else:
        for k in (-1, 1):
            c.form([(0, 0), (1.6 * k, -6.4), (3.2 * k, -6.0), (2.6 * k, -1), (1.8 * k, 2.6)], f, 0.6, skugga=0)
    c.strek([(0, -2.6), (0, 2.8)], 1.1)


@bild("fagel", 1.0, antal=4)
def fagel(c: Duk, i: int):
    """En sädesärla: sittande, och tre bilder av vingslaget. Tittar åt höger."""
    gra, vit, svart = "#8f9aa0", "#f2efe6", "#3a3330"
    c.band([(-5, -5), (-14, -6.5 + (i == 0) * 2)], 1.8, svart, 0.4)
    c.form([(-6, -6), (-2, -9), (4, -9.6), (7, -7), (4, -3.6), (-2, -3)], gra, 0.8, skugga=0)
    c.form([(-2, -4.6), (4, -6), (5, -4.4), (1, -3)], vit, 0, skugga=0)
    c.form(oval(6.4, -9.6, 3.0, 2.7), vit, 0.7, skugga=0)
    c.form([(3.6, -10.4), (6.4, -12.6), (8.6, -11.2), (6.4, -10.6)], svart, 0, skugga=0)
    c.strek([(9.2, -9.4), (11.6, -9)], 1.0)
    c.dot(7.4, -9.8, 0.6)
    if i == 0:
        for x in (-0.6, 2):
            c.strek([(x, -3.4), (x + 0.4, 0)], 0.8)
        c.form([(-7, -6.4), (0, -8.6), (3, -7), (-2, -5)], "#6d787e", 0.6, skugga=0)
        return
    y = (-20, -8, 2)[i - 1]
    c.form([(-3, -7.4), (3, -8), (1, (y - 7) / 2 - 1), (-4, y), (-7, y + 1.5), (-5, (y - 7) / 2)], "#6d787e", 0.7, skugga=0)


@bild("surr", 1.0, antal=2)
def surr(c: Duk, i: int):
    """En fluga och ett bi."""
    c.form(oval(0, 0, (1.3, 1.7)[i], (1.1, 1.3)[i]), ("#2f2a28", "#d9a030")[i], 0.5, skugga=0)
    c.form(oval(-0.5, -1.4, 1.3, 0.8, -0.5), "#e8e6df", 0.3, skugga=0)


@bild("gnista", 1.0, antal=2)
def gnista(c: Duk, i: int):
    c.strek([(-2.2, 0), (2.2, 0)], (1.8, 1.3)[i], ("#f6c65a", "#ef8a3a")[i], 1.0)


@bild("spindel", 1.0)
def spindel(c: Duk):
    """Fönsterspindeln i sin tråd. Hänger i överkanten."""
    c.strek([(0, 0), (0, 12)], 0.4, "#e9e4d6", 0.8)
    for k in (-1, 1):
        for a in (-1.6, 0.2, 1.8):
            c.strek([(0, 13.6), (2.4 * k, 12.6 + a), (3.4 * k, 14.6 + a)], 0.45)
    c.form(oval(0, 13.8, 1.5, 1.8), "#3a2f2a", 0.3, skugga=0)


@bild("glimt", 1.0, antal=2)
def glimt(c: Duk, i: int):
    """Solen i vattnet: ett par korta vita streck."""
    for x, y, ln in (((-6, 0, 7), (4, 3, 5)), ((-3, 1, 5), (6, -2, 6), (2, 4, 3)))[i]:
        c.strek([(x - ln / 2, y), (x + ln / 2, y + 0.4)], 1.3, "#f4f6ee", 0.95)


@bild("stallykta")
def stallykta(c: Duk):
    """Stallyktan som hängs ut vid dörren när det skymmer, tänd. Hänger i öglan."""
    c.strek([(-4.6, 7.5), (-4.0, 1.6), (0, -0.4), (4.0, 1.6), (4.6, 7.5)], 0.9)
    c.form([(-2.0, 2.4, 1), (2.0, 2.4, 1), (3.4, 6.2, 1), (-3.4, 6.2, 1)], "#5d6a70", 0.8, skugga=0.1)
    c.form([(-3.2, 6.2), (3.2, 6.2), (4.3, 11.0), (3.2, 15.6), (-3.2, 15.6), (-4.3, 11.0)], "#ffd97a", 0.8, skugga=0)
    c.form([(0, 7.4), (1.5, 11.2), (0.9, 14.0), (-0.9, 14.0), (-1.5, 11.2)], "#fff6cf", 0, skugga=0)
    c.strek([(-1.9, 6.4), (-2.5, 11), (-1.9, 15.4)], 0.5)
    c.strek([(1.9, 6.4), (2.5, 11), (1.9, 15.4)], 0.5)
    c.form([(-4.2, 15.6, 1), (4.2, 15.6, 1), (4.6, 20.2, 1), (-4.6, 20.2, 1)], "#5d6a70", 0.9, skugga=0.15)


# ---------------------------------------------------------------------------
# Arbetet vid husen (game/View/WorkPlaces.cs)


@bild("lada", antal=2)
def lada(c: Duk, i: int):
    """Lådan pysslingen står på där redskapet är gjort för en större: 8 och 16 hög. Origo är mitt under den, på marken."""
    h, b = (8, 16)[i], (12.5, 11.5)[i]
    c.glaze(oval(1.5, 0.5, b + 3, 3.6), "skugga", opacity=0.42, blur=1.6)
    c.form([(-b, -h, 1), (b - 1, -h - 0.4, 1), (b + 2.4, -h - 4, 1), (-b + 3, -h - 3.8, 1)], "#e6c791", 0.9, skugga=0)
    c.form([(b - 1, -h - 0.4, 1), (b + 2.4, -h - 4, 1), (b + 2.4, -3.6, 1), (b - 1, 0, 1)], MORKT, 0.8, skugga=0.1)
    c.form([(-b, -h, 1), (b - 1, -h - 0.4, 1), (b - 1, 0, 1), (-b, 0.4, 1)], NYTT2, 0.95, skugga=0.12)
    for k in range(1, 2 + i):
        y = -h * k / (2 + i)
        c.strek([(-b + 0.6, y), (b - 1.6, y - 0.2)], 0.7, opacity=0.75)
    for x in (-b + 2.4, b - 3.4):
        c.strek([(x, -h + 0.8), (x, -0.4)], 0.6, opacity=0.5)


@bild("mjolkpall")
def mjolkpall(c: Duk):
    """Trebent pall, 10 hög. Den som mjölkar sitter på den."""
    c.glaze(oval(1, 0.6, 9, 2.8), "skugga", opacity=0.4, blur=1.4)
    for x, z in ((-1, -1.6), (-6, 0), (5.4, 0)):
        c.band([(x * 0.6, -8), (x, z)], 2.0, MORKT, 0.6)
    c.form(oval(0, -9, 8, 2.8), NYTT, 0.9, skugga=0.12)


@bild("mjolkhink")
def mjolkhink(c: Duk):
    """Spannen under kon, 11 hög, med mjölk i."""
    c.glaze(oval(1, 0.4, 8, 2.4), "skugga", opacity=0.4, blur=1.4)
    c.form([(-6.4, -10.5), (6.4, -10.5), (4.8, 0, 1), (-4.8, 0, 1)], "#b7bdbf", 0.9, skugga=0.2)
    c.form(oval(0, -10.6, 6.4, 2.2), "#f6f2e6", 0.8, skugga=0)
    c.strek([(-6, -10.6), (-7.6, -6.4), (-4, -4.8)], 0.7)


@bild("klabb", antal=3)
def klabb(c: Duk, i: int):
    """Vedklabben på huggkubben, 12 hög, och de två halvorna. Origo är mitt under den."""
    if i == 0:
        c.form([(-5, -11.5), (5, -11.5), (5.2, 0), (0, 1.4), (-5.2, 0)], "#8a6f58", 0.95, skugga=0.2)
        c.form(oval(0, -11.6, 5, 2.4), "#ecd09b", 0.85, skugga=0)
        c.strek([(-1.8, -11.6), (0.4, -12.4), (2, -11.4), (0, -10.8)], 0.45, opacity=0.6)
        c.strek([(-2.4, -8.5), (-2.1, -2)], 0.5, opacity=0.5)
        return
    k = -1 if i == 1 else 1
    c.form([(0, -11.8, 1), (4.8 * k, -11.4), (5 * k, 0), (0, 1, 1)], "#8a6f58", 0.9, skugga=0.1)
    c.form([(0, -11.8, 1), (2.6 * k, -11.7), (2.4 * k, 0.6), (0, 1, 1)], "#ecd09b", 0.7, skugga=0)


@bild("glodjarn")
def glodjarn(c: Duk):
    """Järnet i tången, från städet och åt höger mot smeden. Origo är där släggan tar."""
    c.glaze(oval(0, -1, 12, 5), "#ff8a3a", opacity=0.55, blur=3)
    c.band([(6, -1.6), (19, -3.4)], 1.7, "#4a4a4c", 0.6)
    c.band([(6, 0.2), (19, -0.6)], 1.7, "#5a5a5c", 0.6)
    c.form([(-8, -2.6), (8, -2.8), (8.6, 0.4), (-8, 0.6)], "#ff7a2c", 0.8, skugga=0)
    c.form([(-7, -2.2), (4, -2.4), (4, -0.8), (-7, -0.8)], "#ffd05c", 0, skugga=0)


@bild("slipyxa")
def slipyxa(c: Duk):
    """Yxan som slipas, med eggen mot stenens vänstra kant och skaftet åt höger mot smeden. Origo är där eggen ligger."""
    c.band([(-4.6, -5.4), (16, -5.0)], 2.0, "#c79a5c", 0.7)
    c.form([(-3.0, 2.0, 1), (4.1, -1.2, 1), (0.5, -4.8), (-0.7, -8.0, 1), (-4.9, -5.7, 1), (-3.4, -3.1)], "#8b9196", 0.85, skugga=0.1)
    c.strek([(-2.7, 1.3), (3.3, -1.4)], 0.9, "#f1f1ec")


@bild("kottbit")
def kottbit(c: Duk):
    """Skinkan på slaktarens kubbe. Origo är mitt under den."""
    c.band([(8, -3.4), (13.4, -5)], 2.2, "#f1e6cf", 0.7)
    c.form(oval(13.8, -5.2, 1.9, 1.7), "#f1e6cf", 0.7, skugga=0)
    c.form([(-9, -0.4), (-9.6, -4.4), (-4, -8), (3, -7.4), (9, -4.6), (9, -2.2), (3, 0.4)], "#c9695a", 0.95, skugga=0.14)
    c.form([(-9, -0.8), (-9.4, -4.2), (-7.4, -6), (-5.4, -3.4), (-6.4, -0.4)], "#eab09c", 0.75, skugga=0)
    c.strek([(-1, -6.6), (5, -5.4)], 0.6, opacity=0.5)


@bild("sadhink")
def sadhink(c: Duk):
    """Mjölnarens hink med säd, i dockans mått: greppet i origo och hinken under."""
    c.strek([(-11, 11), (-6.6, 2), (0, 0), (6.6, 2), (11, 11)], 1.6)
    c.form([(-11, 11, 1), (11, 11, 1), (8.4, 33, 1), (0, 34.5), (-8.4, 33, 1)], "#a98a5c", 1.6, skugga=0.2)
    c.form(oval(0, 11, 11, 3.6), "#e0b450", 1.3, skugga=0)
    for x, y in ((-5, 10.4), (-1, 12), (4, 10.6), (7, 11.6), (1.6, 9.6)):
        c.strek([(x - 1.2, y + 0.4), (x + 1.2, y - 0.4)], 0.9, "#a8752c")
    c.strek([(-10, 17), (0, 18.6), (10, 17)], 1.5, "#5f5a52")
    c.strek([(-9, 27), (0, 28.6), (9, 27)], 1.5, "#5f5a52")


@bild("sadkar")
def sadkar(c: Duk):
    """Träkaret som mjölnaren häller säden i, 13 högt. Origo är mitt under det."""
    c.glaze(oval(1, 0.4, 12, 3), "skugga", opacity=0.4, blur=1.6)
    c.form([(-11.4, -12.4, 1), (11.4, -12.4, 1), (8.6, 0, 1), (-8.6, 0, 1)], NYTT, 1.0, skugga=0.2)
    for x in (-4, 3.6):
        c.strek([(x * 1.2, -11.6), (x, -0.6)], 0.6, opacity=0.55)
    c.form(oval(0, -12.4, 11.4, 3.2), "#e0b450", 0.9, skugga=0)
    c.form([(-7, -12.8), (-2, -15.6), (3, -15.2), (7, -12.6), (0, -11.4)], "#edc868", 0.6, skugga=0)


@bild("mjolsack")
def mjolsack(c: Duk):
    """Säcken som mjölnaren knyter till, 20 hög till halsen, med samma ränder som säckarna i porten. Origo är mitt under den."""
    c.glaze(oval(1, 0.2, 11, 2.8), "skugga", opacity=0.4, blur=1.6)
    c.form([(-2.6, -19), (-5, -24.6), (-1.6, -23.6), (1, -25.4), (4.6, -23.8), (2.6, -19)], "#f3ece0", 0.9, skugga=0)
    c.form([(-2.8, -19.4), (-7.6, -15.6), (-9.2, -7), (-8.4, -0.4), (0, 1), (8.4, -0.4), (9.2, -7), (7.6, -15.6), (2.8, -19.4)], "#f3ece0", 1.0, skugga=0.16)
    for x in (-2.4, 2.4):
        c.strek([(x * 0.6, -18), (x * 1.15, -9), (x, 0.2)], 1.3, "#5f86b3", opacity=0.85)
    c.strek([(-5.4, -14.6), (-6.4, -8)], 0.5, opacity=0.4)
    c.strek([(-3, -19.4), (0, -18.7), (3, -19.4)], 1.2, "#a8752c")


@bild("farsax")
def farsax(c: Duk):
    """Ullsaxen i handen, i dockans mått: greppet i origo och bladen uppåt."""
    c.band([(-3, 7), (-4.6, -2), (-3.6, -10)], 2.4, "#6b7072", 0.7)
    c.band([(3, 7), (4.6, -2), (3.6, -10)], 2.4, "#8b9194", 0.7)
    c.strek([(-3, 7), (0, 10.6), (3, 7)], 2.0, "#6b7072")
    c.form([(-4.6, -9, 1), (-1.4, -9.6, 1), (1.4, -31, 1)], "#c3cbce", 0.8, skugga=0.1)
    c.form([(4.6, -9, 1), (1.4, -9.6, 1), (-1.4, -31, 1)], "#dde3e4", 0.8, skugga=0)


@bild("eldraka")
def eldraka(c: Duk):
    """Rakan till röktunnan, i dockans mått: greppet i origo och kroken uppåt."""
    c.band([(0, 9), (0, -30)], 1.9, "#4f5355", 0.7)
    c.strek([(0, 9), (2.4, 12), (0, 14), (-2.2, 11.6), (0, 9)], 1.3, "#4f5355")
    c.strek([(0, -30), (0.6, -34), (4.6, -35)], 2.4, "#3f4345")


def _limpa(c: Duk, x: float, y: float, r: float, graddad: bool, ut=(0.0, -1.0)):
    """Ett bröd som ligger på något: platt undertill. ut är vad som är uppåt."""
    ux, uy = ut
    at = lambda a, b: (x + a * -uy + b * ux, y + a * ux + b * uy)  # noqa: E731
    if graddad:
        c.form([at(-r, 0), at(-r * 1.02, r * 0.45), at(-r * 0.6, r * 0.92), at(0, r * 1.05), at(r * 0.6, r * 0.92), at(r * 1.02, r * 0.45), at(r, 0)], "#b9793c", 0.9 * r / 6, skugga=0.12)
        for a in (-0.45, 0, 0.45):
            c.strek([at(r * (a - 0.1), r * 0.55), at(r * (a + 0.12), r * 0.9)], 0.75 * r / 6, "#7a4a22")
    else:
        c.form([at(-r * 0.95, 0), at(-r * 0.98, r * 0.4), at(-r * 0.5, r * 0.74), at(0, r * 0.8), at(r * 0.5, r * 0.74), at(r * 0.98, r * 0.4), at(r * 0.95, 0)], "#f0e3c4", 0.9 * r / 6, skugga=0.1)


@bild("grissla", antal=3)
def grissla(c: Duk, i: int):
    """
    Bagarens spade från sidan, i dockans mått: greppet i origo, bladet uppåt och brödet på bladets vänstra sida, som är ovansidan när
    hen skjuter in den i ugnen. Tom, med deg och med ett gräddat bröd.
    """
    c.band([(0, 36), (0, -34)], 3.0, "#c79c66", 1.0)
    if i:
        _limpa(c, -1.8, -51, 11.5, i == 2, ut=(-1.0, 0.0))
    c.form([(1.8, -30), (2.6, -37), (2.6, -64), (0.4, -67), (-2.2, -64), (-2.2, -37), (-1.8, -30)], "#dcb67a", 1.1, skugga=0.1)


@bild("limpa", antal=2)
def limpa(c: Duk, i: int):
    """Degen på väg till spaden och brödet på väg till korgen. Origo är mitt under."""
    _limpa(c, 0, 0, 4.8, i == 1)


@bild("ulltuss", antal=2)
def ulltuss(c: Duk, i: int):
    """En tuss ull som har ramlat i gräset."""
    r = c.rng
    s = (4.6, 3.4)[i]
    c.form([(s * 1.3 * math.cos(t) * r.uniform(0.85, 1.12), s * 0.75 * math.sin(t) * r.uniform(0.85, 1.12) - s * 0.5) for t in [q * TAU / 9 for q in range(9)]],
           "#f3eee1", 0.7, skugga=0.12)
    c.strek([(-s * 0.5, -s * 0.6), (0, -s * 0.9), (s * 0.5, -s * 0.5)], 0.45, opacity=0.5)


# ---------------------------------------------------------------------------


def _rendera():
    return rendera_delar({f"liv_{n}": (f, 110) for n, (f, _) in BILDER.items()})


def bygg(mapp: Path) -> None:
    """Anropas av art/render.py."""
    atlas, plats = packa(_rendera(), 1024)
    mapp.mkdir(parents=True, exist_ok=True)
    atlas.save(mapp / f"{NAMN}@2x.png", optimize=True)
    rader = [f' "{n}": {json.dumps([round(x) for x in plats[f"liv_{n}"]] + [s])}' for n, (_, s) in BILDER.items()]
    (mapp / f"{NAMN}.json").write_text("{\n" + ",\n".join(rader) + "\n}\n", encoding="utf-8", newline="\n")
    print(f"  {mapp.name}/{NAMN}@2x.png: {len(BILDER)} bilder, {atlas.width}×{atlas.height}")


def ark(ut: Path) -> None:
    from PIL import Image
    alla = _rendera()
    im = Image.new("RGBA", (8 * 220, (len(alla) + 7) // 8 * 220), "#a9b56f")
    for k, (img, _, _) in enumerate(alla.values()):
        s = min(3.0, 200 / max(img.size))
        img = img.resize((max(1, round(img.width * s)), max(1, round(img.height * s))))
        im.alpha_composite(img, (k % 8 * 220 + 110 - img.width // 2, k // 8 * 220 + 110 - img.height // 2))
    im.convert("RGB").save(ut)


if __name__ == "__main__":
    ark(Path(__file__).resolve().parent.parent / "out" / "liv.jpg")
