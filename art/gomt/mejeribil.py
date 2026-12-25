"""
Mejeribilen, sedd från så många håll som landsvägen svänger åt. Den är en liten modell: varje del har en profil från sidan och en
bredd, och ritas i samma tusch som allt annat fast vriden. Så vänder den sig genom en kurva i stället för att glida snett.

    python art/render.py mejeribil        # game/art/gomt/mejeribil@2x.png och mejeribil.json
    python art/gomt/mejeribil.py          # art/out/mejeribil.jpg, alla håll på gräs

Måtten är modellens egna: x framåt, z åt den sida vi ser (åt höger när bilen kör åt höger i bild) och y uppåt, allt i världspixlar.
Origo är på vägen mitt under bilen. En bild heter bil_<vinkel>, och vinkeln är den i bild: 0 rakt åt höger, minus uppåt och plus nedåt.
Hjulens fälgar är en egen bild, för de snurrar i spelet (DairyTruck.cs). LUTNING och måtten HJUL måste vara desamma där.
"""
from __future__ import annotations

import json
import math
import sys
from pathlib import Path

if __name__ == "__main__":
    sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from people.docka import packa, rendera_delar
from people.dockstil import Duk, ljusare, mjuk, morkare, oval

TAU = math.tau
NAMN = "mejeribil"
LUTNING = 0.5                     # så mycket av djupet på marken som syns: 1 är rakt uppifrån, 0 rakt från sidan
VINKLAR = range(-36, 37, 4)       # i bild, i grader. Samma steg som i DairyTruck.cs
HJUL = {"bak": -64, "fram": 66, "sida": 25, "radie": 11}

GRON, CREME, SVART, PLAT = "#5f7f5a", "#efe6cf", "#4a4541", "#c3c9cb"
TRA, TRA2, KANNA = "#c49a62", "#a87c48", "#b5babb"
GUMMI = "#38332f"


class Vy:
    """Modellen vriden ett visst håll, och duken den ritas på."""

    def __init__(self, c: Duk, vinkel: float):
        self.c = c
        v = math.atan(math.tan(math.radians(vinkel)) / LUTNING)
        self.cos, self.sin = math.cos(v), math.sin(v)
        self.mot = self.sin > 0.02          # kommer emot oss: nosen syns
        self.ifran = self.sin < -0.02       # kör ifrån oss: bakluckan syns

    def p(self, x: float, z: float, y: float, *horn) -> tuple:
        return (x * self.cos - z * self.sin, LUTNING * (x * self.sin + z * self.cos) - y, *horn)

    def sida(self, z: float):
        """Ritar på en yta längs bilen: (x, y) i modellen."""
        return lambda pts: [self.p(q[0], z, q[1], *q[2:]) for q in pts]

    def tvars(self, x: float):
        """Ritar på en yta tvärs över bilen: (z, y) i modellen."""
        return lambda pts: [self.p(x, q[0], q[1], *q[2:]) for q in pts]

    def fro(self, n: int) -> None:
        """Varje del har sitt eget darr, detsamma i alla vinklar: då lever inte strecken när bilen svänger."""
        self.c.rng.seed(5800 + n)

    def syns(self, a, b) -> bool:
        """Syns ytan mellan två punkter i en profil som går medsols (uppåt, framåt, nedåt)?"""
        return -(b[1] - a[1]) * self.sin + (b[0] - a[0]) * LUTNING > 1e-6

    def kropp(self, n: int, profil, z0: float, z1: float, farg: str, ink: float = 1.6, tak: float = 0.16, fram: float = 0.05, bak: float = 0.10) -> list:
        """
        En profil (medsols från nedre bakre hörnet) dragen från z0 till z1: ovansidan ljusare, den syns alltid lite, sedan sidan mot oss.
        """
        c = self.c
        prof = mjuk(profil, step=3)
        k = len(prof)
        delar, nu = [], []
        for i in range(k):
            a, b = prof[i], prof[(i + 1) % k]
            if not self.syns(a, b):
                if nu:
                    delar.append(nu)
                nu = []
                continue
            nu = nu + [b] if nu else [a, b]
        if nu:
            delar.append(nu)
        for d, kedja in enumerate(delar):
            self.fro(n * 10 + d)
            dx, dy = kedja[-1][0] - kedja[0][0], kedja[-1][1] - kedja[0][1]
            ton = ljusare(farg, tak) if dx > abs(dy) else ljusare(farg, fram) if dy < 0 else morkare(farg, bak)
            pts = [self.p(x, z1, y) for x, y in kedja] + [self.p(x, z0, y) for x, y in reversed(kedja)]
            c.yta(pts, ton)
            c.kontur(pts, ink * 0.8)
        self.fro(n * 10 + 7)
        sida = [self.p(x, z1, y) for x, y in prof]
        c.yta(sida, farg)
        c.skugga(sida, 0.2)
        c.kontur(sida, ink * 0.92)
        return sida

    def skiva(self, x: float, z: float, r: float, y: float | None = None) -> list:
        y = r if y is None else y
        return [self.p(x + r * math.cos(TAU * i / 26), z, y + r * math.sin(TAU * i / 26)) for i in range(26)]

    def dack(self, n: int, x: float, z0: float, z1: float) -> None:
        """Däcket som en svart trumma mellan två skivor. Fälgen läggs på i spelet."""
        r = HJUL["radie"]
        for z in (z0, (z0 + z1) / 2):
            self.fro(n)
            self.c.yta(self.skiva(x, z, r), GUMMI)
            self.c.kontur(self.skiva(x, z, r), 1.2)
        self.fro(n)
        self.c.form(self.skiva(x, z1, r), GUMMI, 1.5, skugga=0)


def _kanna(v: Vy, n: int, x: float, z: float) -> None:
    """En mjölkkanna på flaket. Den är rund och ser likadan ut från alla håll."""
    c = v.c
    v.fro(300 + n)
    cx, cy = v.p(x, z, 21)[:2]
    c.form([(cx - 6.4, cy - 1, 1), (cx - 6.4, cy - 27), (cx - 3.6, cy - 32), (cx - 3.4, cy - 36, 1), (cx + 3.4, cy - 36, 1), (cx + 3.6, cy - 32), (cx + 6.4, cy - 27), (cx + 6.4, cy - 1, 1), (cx, cy + 1.6)], KANNA, 1.2, skugga=0.25)
    c.form(oval(cx, cy - 37.4, 4.8, 2.7), "#d3d7d7", 1.0, skugga=0)
    c.strek([(cx - 3.6, cy - 26), (cx - 3.8, cy - 12)], 1.2, "#ffffff", 0.7)


def _flak(v: Vy) -> None:
    c, W = v.c, 27
    # Bottnen och insidan av den bortre lämmen
    v.fro(20)
    c.form([v.p(-90, -W, 21, 1), v.p(0, -W, 21, 1), v.p(0, W, 21, 1), v.p(-90, W, 21, 1)], TRA2, 1.2, skugga=0)
    v.fro(21)
    c.form(v.sida(-W)([(-90, 21, 1), (-90, 43, 1), (0, 43, 1), (0, 21, 1)]), morkare(TRA, 0.14), 1.4, skugga=0.1)
    for y in (28, 35):
        c.strek([v.p(-89, -W, y), v.p(-1, -W, y)], 0.8, opacity=0.5, spets=False)
    bakluckan = v.tvars(-90)
    if not v.ifran:
        v.fro(22)
        c.form(bakluckan([(-W, 21, 1), (-W, 43, 1), (W, 43, 1), (W, 21, 1)]), morkare(TRA, 0.1), 1.4, skugga=0)
    # Kannorna, den bortersta först
    kannor = [(x, z) for z in (-14, 13) for x in (-77, -61, -45, -29, -13)]
    for n, (x, z) in enumerate(sorted(kannor, key=lambda q: q[0] * v.sin + q[1] * v.cos)):
        _kanna(v, n, x, z)
    lam = v.sida(W)
    v.fro(23)
    c.form(lam([(-90, 20, 1), (-90, 42, 1), (0, 42, 1), (0, 20, 1)]), TRA, 1.7, skugga=0.2)
    for y in (28, 35):
        c.strek(lam([(-89, y), (-1, y)]), 0.9, opacity=0.6, spets=False)
    for x in (-88, -60, -31, -3):
        c.band(lam([(x, 43), (x, 19)]), 2.6 * max(0.6, v.cos), TRA2, 0.9)
    if v.ifran:
        v.fro(24)
        c.form(bakluckan([(-W, 20, 1), (-W, 42, 1), (W, 42, 1), (W, 20, 1)]), ljusare(TRA, 0.06), 1.7, skugga=0.14)
        for y in (28, 35):
            c.strek(bakluckan([(-W + 1, y), (W - 1, y)]), 0.9, opacity=0.6, spets=False)
        for z in (-W + 3, W - 3):
            c.band(bakluckan([(z, 43), (z, 19)]), 2.6 * max(0.35, -v.sin), TRA2, 0.9)


def _ram(v: Vy) -> None:
    c = v.c
    v.kropp(3, [(-92, 13, 1), (-92, 20, 1), (32, 20, 1), (32, 13, 1)], -20, 26, SVART, 1.3, tak=0.05)
    if v.ifran and v.sin < -0.25:
        bak = v.tvars(-92)
        v.fro(36)
        c.form(bak([(-7, 12, 1), (-7, 19, 1), (7, 19, 1), (7, 12, 1)]), "#f1ebda", 0.9, skugga=0)
        c.strek(bak([(-4.6, 15.4), (4.6, 15.4)]), 1.4, spets=False)
        for z in (-20, 21):
            c.form(oval(*v.p(-92.5, z, 16.5)[:2], 2.2, 2.6), "#b4402e", 0.9, skugga=0)


def _hytt(v: Vy) -> None:
    c, W = v.c, 25
    v.kropp(5, [(3, 14, 1), (2, 52), (6, 68), (16, 74), (34, 73), (43, 66), (49, 47), (52, 14, 1)], -W, W, GRON, 1.9, tak=0.18)
    # Vindrutan och bakrutan
    if v.sin > 0.12:
        ruta = lambda pts: [v.p(49.4 - (y - 47) * 0.31, z, y, *h) for z, y, *h in pts]
        v.fro(56)
        c.form(ruta([(-W + 4, 49, 1), (-W + 5, 63), (W - 5, 63), (W - 4, 49, 1)]), "#bcd0d4", 1.3, skugga=0)
        c.band(ruta([(0, 48.6), (0, 63.4)]), 1.5, morkare(GRON, 0.1), 0.7)
    elif v.sin < -0.12:
        bak = lambda pts: [v.p(2.2 + max(0, y - 52) * 0.2, z, y, *h) for z, y, *h in pts]
        v.fro(57)
        c.form(bak([(-11, 53, 1), (-10, 64), (10, 64), (11, 53, 1)]), "#a9bdc1", 1.2, skugga=0)
    # Sidorutan, dörren och chauffören: keps, cigarett och ingen åsikt
    s = v.sida(W)
    v.fro(58)
    c.form(s([(9, 48, 1), (10, 61), (16, 66), (31, 66), (38, 60), (42, 48, 1)]), "#bcd0d4", 1.4, skugga=0)
    c.form(s([(17, 48, 1), (18, 53), (25, 54), (31, 52), (32, 48, 1)]), "#6b7f94", 1.1, skugga=0.1)
    hx, hy = s([(25.4, 57.4)])[0][:2]
    c.form(oval(hx, hy, 4.6 * max(0.72, v.cos), 5), "hud", 1.2, skugga=0.1)
    c.form(s([(29.4, 58, 1), (33.4, 56.6), (29.4, 55.2, 1)]), "hud", 0.9, skugga=0)
    c.form(s([(20, 59.6, 1), (21, 64), (28, 64.4), (31, 61), (35, 59.8), (30, 59, 1)]), "#4a4541", 1.1, skugga=0)
    c.dot(*s([(27.6, 58)])[0][:2], 0.9)
    c.strek(s([(9, 48), (42, 48)]), 1.3, spets=False)
    c.form(s([(6, 44, 1), (46, 44, 1), (47, 30), (6, 30, 1)]), CREME, 1.1, skugga=0.1)
    c.strek(s([(34, 39.6), (40, 39.6)]), 1.8, "#6f7476", spets=False)
    c.strek(s([(5, 46), (4.4, 15)]), 1.0, opacity=0.7, spets=False)


def _skarm(v: Vy, n: int, z0: float, z1: float) -> None:
    """Framskärmen: en båge över hjulet."""
    v.kropp(n, [(46, 13, 1), (49, 24), (60, 30), (72, 28), (80, 18), (82, 12, 1), (76, 12, 1), (71, 20), (61, 22), (54, 18), (52, 12, 1)], z0, z1, morkare(GRON, 0.18), 1.5, tak=0.12)


def _lykta(v: Vy, n: int, z: float) -> None:
    v.fro(400 + n)
    x, y = v.p(82, z, 33.6)[:2]
    if v.sin < -0.35:
        v.c.form(oval(x, y, 3.8, 4.6), PLAT, 1.2, skugga=0.2)
        return
    v.c.form(oval(x, y, 4.8, 5.2), "#f4e3a4", 1.4, skugga=0)


def _nos(v: Vy) -> None:
    c, W = v.c, 17

    def stotfangare() -> None:
        v.fro(60)
        c.band([v.p(91, -24, 10.5), v.p(92, 0, 10.5), v.p(91, 24, 10.5)], 5.2, PLAT, 1.2, rund=True)
        c.strek([v.p(91.5, -20, 11.6), v.p(92, 18, 11.6)], 1.2, "#ffffff", 0.7)

    if v.ifran:
        stotfangare()
    v.dack(700, HJUL["fram"], -HJUL["sida"], -17)
    _skarm(v, 7, -28, -14)
    _lykta(v, 1, -21)
    v.kropp(8, [(47, 14, 1), (47, 46, 1), (62, 45), (78, 40), (87, 31), (88, 14, 1)], -W, W, GRON, 1.8, tak=0.18)
    if v.sin > 0.12:
        g = v.tvars(88)
        v.fro(86)
        c.form(g([(-W + 4, 15, 1), (-W + 4, 29), (-6, 33), (6, 33), (W - 4, 29), (W - 4, 15, 1)]), PLAT, 1.3, skugga=0.1)
        for z in (-9, -4.5, 0, 4.5, 9):
            c.strek(g([(z, 16), (z, 30)]), 0.9, opacity=0.75)
    s = v.sida(W)
    v.fro(87)
    c.strek(s([(53, 37), (68, 36)]), 1.0, opacity=0.6)
    c.strek(s([(53, 32), (69, 31)]), 1.0, opacity=0.6)
    v.dack(720, HJUL["fram"], 17, HJUL["sida"])
    _skarm(v, 9, 14, 28)
    _lykta(v, 2, 23)
    if not v.ifran:
        stotfangare()


def _bil(vinkel: int):
    def rita(c: Duk) -> None:
        v = Vy(c, vinkel)
        c.glaze([v.p(100 * math.cos(TAU * i / 30), 34 * math.sin(TAU * i / 30), 0) for i in range(30)], "skugga", opacity=0.42, blur=2.5)
        v.dack(740, HJUL["bak"], -HJUL["sida"], -17)
        if v.ifran:
            # Det främsta är längst bort
            _nos(v)
            _ram(v)
            _hytt(v)
            _flak(v)
        else:
            _ram(v)
            _flak(v)
            _hytt(v)
            _nos(v)
        v.dack(760, HJUL["bak"], 17, HJUL["sida"])
        # Bakskärmen
        v.fro(77)
        c.form(v.sida(28)([(-80, 13, 1), (-77, 22), (-66, 27), (-54, 23), (-48, 13, 1), (-54, 13, 1), (-60, 19), (-68, 20), (-73, 13, 1)]), SVART, 1.4, skugga=0)
    return rita


def _falg(c: Duk) -> None:
    """Hjulets sida. Origo i navet."""
    c.form(oval(0, 0, 11, 11), GUMMI, 1.6, skugga=0.1)
    c.form(oval(0, 0, 6, 6), CREME, 1.1, skugga=0)
    c.dot(0, 0, 2.2, "#b4402e", 1)
    for a in range(4):
        c.dot(4 * math.cos(a * TAU / 4 + 0.4), 4 * math.sin(a * TAU / 4 + 0.4), 0.8)


def _delar() -> dict:
    return {**{f"bil_{v}": (_bil(v), 60) for v in VINKLAR}, "hjul": (_falg, 60)}


def bygg(mapp: Path) -> None:
    """Anropas av art/render.py."""
    atlas, plats = packa(rendera_delar(_delar()), 2048)
    mapp.mkdir(parents=True, exist_ok=True)
    atlas.save(mapp / f"{NAMN}@2x.png", optimize=True)
    rader = [f' "{n}": {json.dumps([round(x) for x in p] + [1.0])}' for n, p in sorted(plats.items())]
    (mapp / f"{NAMN}.json").write_text("{\n" + ",\n".join(rader) + "\n}\n", encoding="utf-8", newline="\n")
    print(f"  {mapp.name}/{NAMN}@2x.png: {len(plats)} bilder, {atlas.width}×{atlas.height}")


def ark(ut: Path) -> None:
    from PIL import Image
    bilder = rendera_delar(_delar())
    hjul = bilder["hjul"][0]
    im = Image.new("RGBA", (4 * 420, 6 * 270), "#b39a72")
    for k, vinkel in enumerate(VINKLAR):
        img, px, py = bilder[f"bil_{vinkel}"]
        ox, oy = k % 4 * 420 + 210, k // 4 * 270 + 175
        im.alpha_composite(img, (round(ox - px), round(oy - py)))
        v = Vy(None, vinkel)
        for x in (HJUL["bak"], HJUL["fram"]):
            hx, hy = v.p(x, HJUL["sida"], HJUL["radie"])[:2]
            a, b, d = v.cos, LUTNING * v.sin, 60
            # Fälgen på sin plats, tryckt och skjuvad som sidan den sitter på
            n = hjul.transform((d * 2, d * 2), Image.Transform.AFFINE, (1 / a, 0, hjul.width / 2 - d / a, -b / a, 1, hjul.height / 2 - d + b * d / a), Image.Resampling.BICUBIC)
            im.alpha_composite(n, (max(0, round(ox + hx * 2 - d)), max(0, round(oy + hy * 2 - d))))
    ut.parent.mkdir(exist_ok=True)
    im.convert("RGB").save(ut, quality=92)


if __name__ == "__main__":
    from gomt import mejeribil as _denna
    _denna.ark(Path(__file__).resolve().parent.parent / "out" / "mejeribil.jpg")
