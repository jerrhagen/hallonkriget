"""
Hallonsnåren i sina revor (game/View/Thicket.cs): när någon står bakom ett snår böjs revorna undan var för sig, och
då behövs de som egna bilder. Samma teckning som hallon_0 ... i ark_trad, från samma frön: ligger alla delar i vila
ovanpå varandra är de snåret.

    python art/terrain/revor.py            # game/art/terrain/revor@2x.png och revor.json
    python art/terrain/revor.py --prov     # och jämför delarna med hela snåret

Varje snår i revor.json är en lista med delar i den ordning de ritas: först foten (skuggan och gräset, utan linje), sedan
revorna och sist bären, en klase i taget. rect är platsen i arket och at hörnet från snårets fot, i 1×-pixlar. linje är revans mittlinje.
"""
from __future__ import annotations

import json
import re
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from PIL import Image, ImageChops  # noqa: E402

from terrain import trad  # noqa: E402
from terrain.rit import Canvas  # noqa: E402

WIDTH, PAD = 1024, 3
OUT = Path(__file__).resolve().parent.parent.parent / "game" / "art" / "terrain"


def _bit(c: Canvas, items: list[int], pad: float) -> tuple[str, tuple[int, int, int, int]]:
    """De delarna av teckningen som en egen SVG, beskuren. Koordinaterna är kvar, så att pigmentet faller likadant."""
    body = [c.body[i] for i in items]
    xs, ys = [], []
    for d in re.findall(r' d="([^"]+)"', "\n".join(body)):
        n = [float(v) for v in re.findall(r"-?\d+\.?\d*", d)]
        xs += n[0::2]
        ys += n[1::2]
    x0, y0 = max(0, int(min(xs) - pad)), max(0, int(min(ys) - pad))
    x1, y1 = min(c.width, int(max(xs) + pad) + 1), min(c.height, int(max(ys) + pad) + 1)
    used = set(re.findall(r"url\(#(\w+)\)", "\n".join(body)))
    defs = [d for d in c.defs if re.search(r'id="(\w+)"', d)[1] in used]
    svg = (f'<svg xmlns="http://www.w3.org/2000/svg" width="{x1 - x0}" height="{y1 - y0}" viewBox="{x0} {y0} {x1 - x0} {y1 - y0}">\n'
           f'<defs>{"".join(defs)}\n</defs>\n' + "\n".join(body) + "\n</svg>\n")
    return svg, (x0, y0, x1 - x0, y1 - y0)


def bushes() -> dict[str, list[dict]]:
    out = {}
    for i in range(len(trad.HALLON)):
        made = {}

        def new(name, w, h, foot, seed, fx=0.6):
            made["foot"] = foot
            return Canvas(w, h, seed=seed, fx=fx)

        c, revor = trad.hallon(i, new)
        fx, fy = made["foot"]
        first = min(r["blad"][0] for r in revor)
        parts = [(None, list(range(first)), 12)]
        parts += [(k, r["blad"], 4) for k, r in enumerate(revor)]
        parts += [(k, klase, 3) for k, r in enumerate(revor) for klase in r["bar"]]
        out[f"hallon_{i}"] = [{
            "svg": (bit := _bit(c, items, pad))[0], "box": bit[1], "foot": (fx, fy), "reva": k,
            "linje": None if k is None else [(round(x - fx, 1), round(y - fy, 1)) for x, y in revor[k]["linje"]],
        } for k, items, pad in parts]
    return out


def build() -> dict[str, str]:
    """Anropas av art/render.py. Bilderna skrivs här, för de ligger i ett eget ark."""
    from terrain import rendera

    snar = bushes()
    parts = [(f"{name}_{n}", p) for name, ps in snar.items() for n, p in enumerate(ps)]
    images = rendera.render([(name, p["svg"], 2) for name, p in parts])
    x = y = row = 0
    for name, p in sorted(parts, key=lambda q: (-q[1]["box"][3], q[0])):
        w, h = p["box"][2] + PAD, p["box"][3] + PAD
        if x + w > WIDTH:
            x, y, row = 0, y + row, 0
        p["rect"] = [x, y, w - PAD, h - PAD]
        x, row = x + w, max(row, h)
    ark = Image.new("RGBA", (WIDTH * 2, (y + row) * 2))
    for name, p in parts:
        ark.paste(images[name], (p["rect"][0] * 2, p["rect"][1] * 2))
    ark.save(OUT / "revor@2x.png", optimize=True)
    data = {name: [{"rect": p["rect"], "at": [p["box"][0] - p["foot"][0], p["box"][1] - p["foot"][1]], "reva": -1 if p["reva"] is None else p["reva"],
                    **({"linje": p["linje"]} if p["linje"] else {})} for p in ps] for name, ps in snar.items()}
    rows = ",\n".join(f' "{name}": [\n' + ",\n".join("  " + json.dumps(p, separators=(", ", ": ")) for p in ps) + "\n ]" for name, ps in data.items())
    (OUT / "revor.json").write_text("{\n" + rows + "\n}\n", encoding="utf-8", newline="\n")
    print(f"  terrain/revor: {len(parts)} delar, {ark.width}×{ark.height}")
    return {}


def prov() -> None:
    """Delarna ovanpå varandra mot snåret i ark_trad: så mycket skiljer bildpunkterna."""
    where = json.loads((OUT / "terrang.json").read_text(encoding="utf-8"))["ark_trad"]["sprites"]
    trees, ark = (Image.open(OUT / f"{n}@2x.png").convert("RGBA") for n in ("ark_trad", "revor"))
    for name, parts in json.loads((OUT / "revor.json").read_text(encoding="utf-8")).items():
        x, y, w, h = (v * 2 for v in where[name]["rect"])
        fx, fy = (v * 2 for v in where[name]["foot"])
        both = []
        for ground in ("#ffffff", "#5f7a35"):
            whole = Image.new("RGBA", (w, h), ground)
            put = whole.copy()
            whole.alpha_composite(trees.crop((x, y, x + w, y + h)))
            for p in parts:
                a, b, c, d = (v * 2 for v in p["rect"])
                put.alpha_composite(ark.crop((a, b, a + c, b + d)), (int(p["at"][0] * 2 + fx), int(p["at"][1] * 2 + fy)))
            diff = ImageChops.difference(whole.convert("RGB"), put.convert("RGB")).convert("L")
            hist = diff.histogram()
            both.append(f"{sum(hist[25:]) / (w * h):.2%} av bildpunkterna skiljer mer än en tiondel")
        print(f"  {name}: {len(parts)} delar, {both[1]}")


if __name__ == "__main__":
    build()
    if "--prov" in sys.argv:
        prov()
