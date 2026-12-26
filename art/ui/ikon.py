"""
Programmets ikon: hallonet som allting handlar om.

    python art/render.py ui.ikon

    ikon.png       fönstret, aktivitetsfältet och Linux: hallonet ensamt, 512 × 512
    ikon.ico       Hallonkriget.exe (tools/exe.py lägger in den): samma bild i de storlekar Windows använder
    ikon_mac.png   Hallonkriget.app: hallonet på en brada med rundade hörn och luft runt om, 1024 × 1024. Senare macOS ramar in
                   ikoner som har en annan form
    ikon_android_fram.png, _bak.png, _en.png   appen på en surfplatta. Android lägger hallonet på bradan och klipper själv till
                   en rund eller rundad form, så bara mitten syns säkert. Den tredje är hallonet i en enda färg, som
                   plattan själv väljer
"""
from __future__ import annotations

import io
import struct
from pathlib import Path

from goods.pensel import Ikon
from goods.varor import hallon
from svglib import Point

ICO_SIZES = (16, 20, 24, 32, 40, 48, 64, 128, 256)


def _rundad(x0: float, y0: float, x1: float, y1: float, r: float) -> list[Point]:
    """En ruta med rundade hörn, som i macOS: hörnen börjar mjukt."""
    import math
    pts: list[Point] = []
    for cx, cy, start in ((x1 - r, y0 + r, -90), (x1 - r, y1 - r, 0), (x0 + r, y1 - r, 90), (x0 + r, y0 + r, 180)):
        for i in range(9):
            a = math.radians(start + i * 90 / 8)
            pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return pts


def ikon() -> str:
    c = Ikon(1958)
    # Fyller rutan: en ikon i aktivitetsfältet är bara 24 punkter hög.
    c.raw('<g transform="translate(-10 -4.5) scale(1.07)">')
    hallon(c)
    c.raw("</g>")
    return c.to_svg()


def ikon_mac() -> str:
    c = Ikon(1959)
    brada = _rundad(12.5, 12.5, 115.5, 115.5, 23)
    # Akvarellen får inte flyta ut utanför kanten: då är ikonen inte längre en rundad ruta.
    kant = c.klipp(_rundad(10.5, 10.5, 117.5, 117.5, 25))
    c.raw(f'<g clip-path="url(#{kant})">')
    c.form(brada, "#e9dcb8", 2.6, skugga=(-3, -4), djup=.22)
    klipp = c.klipp(brada)
    c.raw(f'<g clip-path="url(#{klipp})">')
    # Brädorna, som i skylten i menyn.
    for y in (38, 64, 90):
        c.ink([(12, y), (45, y + c.rng.uniform(-1, 1)), (84, y + c.rng.uniform(-1, 1)), (116, y)], width=1.1, color="#8d7450", opacity=.55)
    c.raw("</g></g>")
    c.raw('<g transform="translate(19 17.5) scale(.72)">')
    hallon(c)
    c.raw("</g>")
    return c.to_svg()


def ikon_android_fram() -> str:
    c = Ikon(1958)
    # Android lovar bara att en cirkel med 61 procent av rutans bredd syns.
    c.raw('<g transform="translate(33 32.5) scale(.5)">')
    hallon(c)
    c.raw("</g>")
    return c.to_svg()


def ikon_android_bak() -> str:
    c = Ikon(1959)
    c.form([(-20, -20), (148, -20), (148, 148), (-20, 148)], "#e9dcb8", 0, djup=.22)
    for y in (24, 50.5, 77, 103.5):
        c.ink([(-4, y), (45, y + c.rng.uniform(-1, 1)), (84, y + c.rng.uniform(-1, 1)), (132, y)], width=1, color="#8d7450", opacity=.55)
    return c.to_svg()


def en_farg(bild):
    """Bilden i en färg: det som är ljust täcker, och tuschen blir hål. Android läser bara hur mycket som täcks."""
    from PIL import Image, ImageChops
    ljust = bild.convert("L").point(lambda v: max(0, min(255, round((v - 38) * 9))))
    ut = Image.new("RGBA", bild.size, (255, 255, 255, 0))
    ut.putalpha(ImageChops.multiply(ljust, bild.getchannel("A").point(lambda v: 255 if v > 200 else 0)))
    return ut


def ico(png: Path, out: Path) -> None:
    """Små storlekar som okomprimerade bilder, som alla program i Windows kan läsa, och den stora som PNG."""
    from PIL import Image
    big = Image.open(png).convert("RGBA")
    pictures = []
    for size in ICO_SIZES:
        img = big.resize((size, size), Image.LANCZOS)
        if size >= 128:
            data = io.BytesIO()
            img.save(data, "PNG", optimize=True)
            pictures.append(data.getvalue())
            continue
        rows = [img.crop((0, y, size, y + 1)).tobytes("raw", "BGRA") for y in reversed(range(size))]
        mask = bytes((size + 31) // 32 * 4 * size)     # genomskinligheten står redan i bilden
        pictures.append(struct.pack("<IiiHHIIiiII", 40, size, size * 2, 1, 32, 0, 0, 0, 0, 0, 0) + b"".join(rows) + mask)
    at = 6 + 16 * len(pictures)
    head = struct.pack("<HHH", 0, 1, len(pictures))
    for size, data in zip(ICO_SIZES, pictures):
        head += struct.pack("<BBBBHHII", size % 256, size % 256, 0, 0, 1, 32, len(data), at)
        at += len(data)
    out.write_bytes(head + b"".join(pictures))


def bygg(folder: Path) -> None:
    from render import render
    for name, svg, zoom in (("ikon", ikon(), 4), ("ikon_mac", ikon_mac(), 8)):
        render(svg, zoom).save(folder / f"{name}.png", optimize=True)
        print(f"  ui/{name}")
    ico(folder / "ikon.png", folder / "ikon.ico")
    android(folder)


def android(folder: Path) -> None:
    from PIL import Image
    from render import render
    fram, bak = (render(svg, 4).convert("RGBA").resize((432, 432), Image.LANCZOS) for svg in (ikon_android_fram(), ikon_android_bak()))
    for name, bild in (("fram", fram), ("bak", bak), ("en", en_farg(fram))):
        bild.save(folder / f"ikon_android_{name}.png", optimize=True)
        print(f"  ui/ikon_android_{name}")
