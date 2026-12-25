"""
Kontaktarket: alla ritade byggnader på äng, som de syns i spelet. För den som granskar.

    python art/kontaktark.py                    # alla byggnader -> art/kontaktark.jpg
    python art/kontaktark.py smedjan kvarnen    # bara de här    -> art/out/kontaktark.jpg
    python art/kontaktark.py --kit              # väggar, tak och småsaker -> art/kit/provkarta.jpg

Bilderna läses ur game/art/buildings/, så kör art/render.py först. Varje byggnad står i normal zoom
(64 px per ruta) och under den i dubbel skala (128 px per ruta), med en stolpe så hög som en pyssling bredvid som mått.
Rutnätet under husen visar fotavtrycket; den ljusa rutan är dörrutan.
"""
from __future__ import annotations

import io
import json
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ART = Path(__file__).resolve().parent
ROOT = ART.parent
sys.path.insert(0, str(ART))
IMAGES = ROOT / "game" / "art"

from husmatt import hel  # noqa: E402


def meadow(w: int, h: int, tile: int) -> Image.Image:
    atlas = Image.open(IMAGES / "terrain" / "ang_atlas@2x.png").convert("RGB")
    t = atlas.height
    tiles = [atlas.crop((i * t, 0, (i + 1) * t, t)).resize((tile, tile), Image.LANCZOS) for i in range(atlas.width // t)]
    out = Image.new("RGB", (w, h))
    for y in range(0, h, tile):
        for x in range(0, w, tile):
            out.paste(tiles[(x // tile * 7 + y // tile * 3) % len(tiles)], (x, y))
    return out


def font(size: int) -> ImageFont.ImageFont:
    return ImageFont.load_default(size)


def sizes() -> dict[str, tuple[int, int]]:
    data = json.loads((ROOT / "data" / "buildings.json").read_text(encoding="utf-8"))
    return {b["id"]: tuple(b["size"]) for b in (data["buildings"] if isinstance(data, dict) else data)}


def entries(only: list[str]) -> list[tuple[str, Path, int, int]]:
    """(namn, fil, bredd i rutor, höjd i rutor), byggnad för byggnad."""
    known = sizes()
    out = []
    for p in sorted((IMAGES / "buildings").glob("*.png")):
        name = p.stem
        if name.startswith("honshus") and not name.startswith("honshuset"):
            continue                       # stilprovets hönshus, ersatt av honshuset_<lager>
        base = name.split("_")[0]
        if only and base not in only and name not in only:
            continue
        if name.endswith(("_mark", "_tid", "_delar", "_vingar")):
            continue                       # spelets egna delar av ett hus
        n = hel(name).width // 256
        w, h = known.get(base, (n, n))
        out.append((name, p, w, h))
    # Stommen direkt efter sitt färdiga hus, Torpet före Storgården
    out.sort(key=lambda e: (e[0].split("_")[0], "storgarden" in e[0], "stomme" in e[0]))
    return out


def place(sheet: Image.Image, items, tile: int, x0: int, y0: int, width: int) -> int:
    """Ställer ut husen rad för rad i given skala. Ger y för nästa rad."""
    draw = ImageDraw.Draw(sheet, "RGBA")
    # En pyssling är 102 px hög i 2× (256 px per ruta), se game/art/people/folk_rig.json.
    pyssling = 102 / 256
    rows, row, x = [], [], x0
    for name, path, w, h in items:
        im = hel(path.stem)
        k = tile / (im.width / w)
        im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
        if x + im.width + tile * 0.6 > width and row:
            rows.append(row)
            row, x = [], x0
        row.append((name, im, w, h, x))
        x += im.width + round(tile * 0.75)
    if row:
        rows.append(row)
    y = y0
    for row in rows:
        base = y + max(im.height for _, im, *_ in row)
        for name, im, w, h, x in row:
            for i in range(w):
                for j in range(h):
                    a, b = x + i * tile, base - (j + 1) * tile
                    draw.rectangle((a, b, a + tile, b + tile), outline=(60, 50, 30, 40))
            d = x + (w // 2) * tile
            draw.rectangle((d, base, d + tile, base + tile // 2), fill=(240, 225, 180, 70), outline=(60, 50, 30, 60))
            sheet.paste(im, (x, base - im.height), im)
            # En stolpe så hög som en pyssling, som mått.
            fx, fh = x + im.width + round(tile * 0.05), round(pyssling * tile)
            draw.rectangle((fx, base - fh, fx + max(2, tile // 24), base), fill=(120, 60, 50, 230))
            draw.ellipse((fx - tile // 20, base - fh - tile // 10, fx + tile // 20 + max(2, tile // 24), base - fh + tile // 20), fill=(190, 70, 60, 240))
            draw.text((x + 2, base + tile // 2 + 2), name.replace("_stomme", "\nstomme").replace("_", " "), fill=(40, 30, 20, 255), font=font(11 if tile < 100 else 15))
        y = base + tile // 2 + 38
    return y


def contact_sheet(only: list[str]) -> Path:
    items = entries(only)
    if not items:
        sys.exit("Inga bilder. Kör python art/render.py först.")
    width = 1920
    big = meadow(width, 128 * 200, 128)
    y = place(big, items, 64, 40, 24, width)
    y = place(big, items, 128, 40, y + 30, width)
    out = ART / ("out/kontaktark.jpg" if only else "kontaktark.jpg")
    out.parent.mkdir(exist_ok=True)
    big.crop((0, 0, width, y + 10)).save(out, quality=88)
    return out


# ---------------------------------------------------------------------------
# Provkartan över kitet


def kit_sheet() -> Path:
    from kit import ROOFS, WALLS, House, Sheet, Window, props

    cells = []
    walls, roofs = list(WALLS), list(ROOFS)
    for f in ("torpet", "storgarden"):
        for i, roof in enumerate(roofs):
            wall = walls[i % len(walls)]
            c = Sheet(1, 1, 20, 60 + i, f)
            form = ("gavel", "langsida", "pulpet", "halvtak_v", "halvtak_h")[i % 5]
            tall = {"gavel": (34, 34), "langsida": (36, 30), "pulpet": (36, 12), "halvtak_v": (34, 26), "halvtak_h": (34, 26)}[form]
            House(x=16, y=128, w=72, d=46, wall=tall[0], rise=tall[1], form=form, walls=wall, roof=roof, base=4, overhang=6,
                  openings=[Window(36, 9, 17, 17, panes=(2, 2))]).draw(c)
            cells.append((f"{form}: {wall} + {roof}", c))
    things = [
        ("bucket", {}), ("barrel", {}), ("milk_can", {}), ("basket", {"fill_color": "agg"}), ("crate", {"contents": "pelargon"}), ("sack", {}),
        ("flower_pot", {}), ("pan", {}), ("woodpile", {}), ("split_wood", {}), ("chopping_block", {}), ("lumber", {}), ("leaning_boards", {}),
        ("logs", {}), ("shavings", {}), ("sawhorse", {}), ("ladder", {}), ("tool", {"kind": "rafsa"}), ("tool", {"kind": "hogaffel"}),
        ("tool", {"kind": "spade"}), ("tool", {"kind": "kvast"}), ("tool", {"kind": "lie"}), ("tool", {"kind": "slaga"}), ("wheelbarrow", {}),
        ("grindstone", {}), ("wheel", {}), ("bench", {}), ("workbench", {}), ("birdhouse", {"pole": 40}), ("clothesline", {}), ("stone", {}),
        ("weeds", {}), ("bush", {"berries": "hallon"}), ("grass_edge", {}), ("horseshoe", {}), ("pot_lid", {}), ("straw_dummy", {}),
        ("hay_heap", {}), ("boots", {}), ("fence", {}),
    ]
    for f in ("torpet", "storgarden"):
        for name, kw in things:
            if f == "storgarden" and name not in ("bucket", "barrel", "ladder", "wheelbarrow", "birdhouse", "fence", "bench"):
                continue
            c = Sheet(1, 1, 0, 5, f)
            x = 22 if name in ("clothesline", "fence", "grass_edge", "leaning_boards") else 64
            getattr(props, name)(c, x, 100, **kw)
            cells.append((name + (" " + kw["kind"] if "kind" in kw else "") + (" (S)" if f == "storgarden" else ""), c))
    from concurrent.futures import ProcessPoolExecutor

    from render import render
    with ProcessPoolExecutor(8) as pool:
        ims = list(pool.map(render, [c.to_svg() for _, c in cells], [1.4] * len(cells)))
    cols, cw, ch = 9, 200, 236
    out = Image.new("RGB", (cols * cw, ((len(cells) + cols - 1) // cols) * ch), "#b3bf7c")
    draw = ImageDraw.Draw(out)
    for i, ((label, _), im) in enumerate(zip(cells, ims)):
        x, y = i % cols * cw, i // cols * ch
        out.paste(im, (x + 10, y + ch - 24 - im.height), im)
        draw.text((x + 8, y + ch - 20), label, fill="#2b2119", font=font(12))
    path = ART / "kit" / "provkarta.jpg"
    out.save(path, quality=88)
    return path


if __name__ == "__main__":
    args = sys.argv[1:]
    print(kit_sheet() if args == ["--kit"] else contact_sheet(args))
