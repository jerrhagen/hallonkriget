"""
Provark för terrängen: renderar det du ändrar utan att bygga om allt, i flera processer.

    python art/terrain/prov.py mark ut.png            # texturerna, 2×2 kakel av varje
    python art/terrain/prov.py trad ut.png 2 gran     # ett sprite-ark i 2×, bara bilder med "gran" i namnet
"""
from __future__ import annotations

import importlib
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from PIL import Image, ImageDraw  # noqa: E402

from terrain.rendera import render  # noqa: E402

GRASS = (150, 162, 92, 255)


def _render(jobs):
    return list(render(jobs).items())


def main() -> None:
    module, out = sys.argv[1], sys.argv[2]
    zoom = int(sys.argv[3]) if len(sys.argv) > 3 else 1
    want = sys.argv[4:]
    if module == "mark":
        from terrain import mark, stigar
        jobs = [(n, f(), 1) for n, f in {**mark.TEXTURES, "mark_jord": stigar.jord}.items() if not want or any(w in n for w in want)]
        images = _render(jobs)
        s = 512
        cols = min(4, len(images))
        sheet = Image.new("RGBA", (cols * (s + 8), ((len(images) + cols - 1) // cols) * (s + 8)), (255, 255, 255, 255))
        for i, (_, img) in enumerate(images):
            x, y = (i % cols) * (s + 8), (i // cols) * (s + 8)
            small = img.resize((s // 2, s // 2), Image.LANCZOS)
            for k in range(4):
                sheet.paste(small, (x + (k % 2) * s // 2, y + (k // 2) * s // 2))
        sheet.convert("RGB").save(out)
        return
    sh = importlib.import_module(f"terrain.{module}").sheet()
    sprites = [s for s in sh.sprites if not want or any(w in s.name for w in want)]
    images = _render([(s.name, s.canvas.to_svg(), zoom) for s in sprites])
    x = y = row = 0
    width, placed = 1600, []
    for name, img in images:
        if x + img.width > width:
            x, y, row = 0, y + row, 0
        placed.append((name, img, x, y))
        x += img.width + 8
        row = max(row, img.height + 16)
    sheet = Image.new("RGBA", (width, y + row), GRASS)
    d = ImageDraw.Draw(sheet)
    for name, img, x, y in placed:
        sheet.alpha_composite(img, (x, y))
        d.text((x + 2, y + img.height), name, fill=(40, 30, 20, 255))
    sheet.convert("RGB").save(out)


if __name__ == "__main__":
    main()
