"""Kartorna i handboken, ritade ur kartfilerna som ett tryck i några få färger: mjuka former, granar, vågor och en röd knappnål per gård."""
from __future__ import annotations

import math
import random

from PIL import Image, ImageChops, ImageDraw, ImageFilter

KRAM, ROTT, BLACK = "#f2ead3", "#a3341f", "#2a2420"
GRAS = "#e3dcae"
R = 16      # punkter per ruta medan kartan ritas

# tecknet i raderna från sim.cli -- handbok: (färg, hur mjuk kanten är i rutor)
YTOR = {"s": ("#cfc6b4", .9), "ä": ("#cdcf84", .9), "m": ("#c4bd8c", 1.1), "g": ("#7f9152", .9), "v": ("#8fb2b5", 1.1), "=": ("#f2ead3", .35),
        "h": ("#8f9c55", .7), "p": ("#aab566", .7), "#": ("#a9917a", .6), "o": ("#b58a5a", .4)}


def rita(rader: list[str], hem: list[dict], bredd: int, snaret: dict | None = None) -> Image.Image:
    w, h = len(rader[0]), len(rader)
    im = Image.new("RGB", (w * R, h * R), GRAS)
    fro = random.Random(1958)
    for tecken, (farg, mjuk) in YTOR.items():
        mask = Image.new("L", (w + 4, h + 4), 0)
        for y in range(-2, h + 2):
            for x in range(-2, w + 2):
                if rader[min(max(y, 0), h - 1)][min(max(x, 0), w - 1)] == tecken:
                    mask.putpixel((x + 2, y + 2), 255)
        if mask.getbbox() is None:
            continue
        stor = mask.resize((mask.width * R, mask.height * R), Image.NEAREST).filter(ImageFilter.GaussianBlur(mjuk * R))
        yta = stor.point(lambda a: 255 if a > 116 else 0).filter(ImageFilter.GaussianBlur(1.2)).crop((2 * R, 2 * R, (w + 2) * R, (h + 2) * R))
        im.paste(Image.new("RGB", im.size, farg), (0, 0), yta)
        if tecken in "gvhms#p":
            d_lager = Image.new("RGBA", im.size, (0, 0, 0, 0))
            _monster(ImageDraw.Draw(d_lager), tecken, rader, fro)
            alfa = ImageChops.multiply(d_lager.getchannel("A"), yta)
            im.paste(d_lager.convert("RGB"), (0, 0), alfa)
    d = ImageDraw.Draw(im)
    # Tomtgränsen, när gårdarna ligger mitt emot varandra.
    if len(hem) == 2 and hem[0]["y"] == hem[1]["y"]:
        for y in range(0, h * R, 3 * R):
            d.line([(w * R // 2, y), (w * R // 2, y + 1.7 * R)], fill=ROTT, width=R // 3)
    # Platsen som ska hållas för att vinna, som ringen på spelets minikarta.
    if snaret:
        d.ellipse([snaret["x0"] * R, snaret["y0"] * R, (snaret["x1"] + 1) * R, (snaret["y1"] + 1) * R], outline=ROTT, width=round(R * .55 * max(1, w / 96)))
    for i, s in enumerate(hem):
        _hus(d, (s["x"] + 1.5) * R, (s["y"] + 1.5) * R, 2.6 * R * max(1, w / 96), ROTT if i % 2 == 0 else BLACK)
    im = im.resize((bredd, round(bredd * h / w)), Image.LANCZOS)
    ImageDraw.Draw(im).rectangle((0, 0, im.width - 1, im.height - 1), outline=BLACK, width=max(1, bredd // 320))
    return im


def _monster(d: ImageDraw.ImageDraw, tecken: str, rader: list[str], fro: random.Random) -> None:
    for y, rad in enumerate(rader):
        for x, t in enumerate(rad):
            if t != tecken:
                continue
            px, py = (x + .5) * R, (y + .5) * R
            if tecken == "g" and (x + y * 2) % 3 == 0:
                px += fro.uniform(-3, 3)
                d.polygon([(px, py - 15), (px - 9, py + 13), (px + 9, py + 13)], fill="#4c5a2c")
            elif tecken == "v" and y % 2 == 0 and (x + y) % 4 == 0:
                d.arc((px - 14, py - 5, px + 2, py + 7), 200, 340, fill=KRAM, width=3)
                d.arc((px + 2, py - 5, px + 18, py + 7), 200, 340, fill=KRAM, width=3)
            elif tecken == "h":
                for _ in range(2):
                    a, b = px + fro.uniform(-7, 7), py + fro.uniform(-7, 7)
                    d.ellipse((a - 4, b - 4, a + 4, b + 4), fill=ROTT)
            elif tecken == "m" and (x * 2 + y) % 5 == 0:
                d.line([(px - 9, py + 3), (px + 9, py + 3)], fill="#8f8a55", width=3)
                d.line([(px - 4, py + 2), (px - 5, py - 7)], fill="#8f8a55", width=3)
                d.line([(px + 3, py + 2), (px + 5, py - 6)], fill="#8f8a55", width=3)
            elif tecken in "s#" and fro.random() < .4:
                d.ellipse((px - 6, py - 4, px + 5, py + 4), fill="#8f877a" if tecken == "s" else "#6f5a48")
            elif tecken == "p" and (x + y) % 2 == 0:
                d.ellipse((px - 9, py - 9, px + 9, py + 9), fill="#5f7038")


def _hus(d: ImageDraw.ImageDraw, x: float, y: float, s: float, farg: str) -> None:
    """Ett litet hus med vit kant, så att det syns mot skogen."""
    def form(m: float) -> list[tuple[float, float]]:
        return [(x - s * .5 - m, y + s * .5 + m), (x - s * .5 - m, y - s * .05 - m * .4), (x, y - s * .6 - m * 1.3), (x + s * .5 + m, y - s * .05 - m * .4), (x + s * .5 + m, y + s * .5 + m)]
    d.polygon(form(s * .16), fill=KRAM)
    d.polygon(form(0), fill=farg)
    d.rectangle((x - s * .13, y + s * .08, x + s * .13, y + s * .5), fill=KRAM)
