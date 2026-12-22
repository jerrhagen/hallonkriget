"""
Mäter husen åt spelet: var framväggens fot står, var skorstenarna mynnar och var hagens staket går.
Skriver game/art/buildings/husmatt.json, som game/View/HouseArt.cs läser.

    python art/husmatt.py        # alla hus; render.py gör det av sig själv när ett hus har ritats om

Måtten tas ur ritkoden, inte ur bilderna: kitets House och fence_line lyssnas av medan modulen ritar.
Allt är i 1×-pixlar från bildens nedre vänstra hörn, med y uppåt.
"""
from __future__ import annotations

import importlib
import json
import sys
from pathlib import Path

ART = Path(__file__).resolve().parent
OUT = ART.parent / "game" / "art" / "buildings" / "husmatt.json"
sys.path.insert(0, str(ART))

SKIP = {"__init__", "byggplats", "honshus"}


def measure() -> dict[str, dict]:
    from kit import house, props

    houses: list = []
    fences: list = []
    draw_house, draw_fence = house.House.draw, props.fence_line

    def listen_house(self, c):
        houses.append(self)
        return draw_house(self, c)

    def listen_fence(c, a, b, *args, **kw):
        fences.extend([a, b])
        return draw_fence(c, a, b, *args, **kw)

    out: dict[str, dict] = {}

    def one(name: str, draw, factions=("torpet", "storgarden")) -> dict[str, str]:
        for f in factions:
            houses.clear()
            fences.clear()
            c = draw(f, False)
            up = lambda p: [round(p[0]), round(c.height - p[1])]  # noqa: E731
            m: dict = {}
            if houses:
                m["fot"] = round(c.height - max(h.y for h in houses))
                m["rok"] = [up(h.smoke) for h in houses if getattr(h, "smoke", None)]
                m["hus"] = [[*up((h.x, h.y)), *up((h.x + h.w + house.KX * h.d, h.y + house.KY * h.d))] for h in houses]
            if len(fences) > 2:
                xs, ys = zip(*fences)
                m["hage"] = [*up((min(xs), max(ys))), *up((max(xs), min(ys)))]
            out[f"{name}_{f}"] = m
        return {}

    house.House.draw, props.fence_line = listen_house, listen_fence
    try:
        for p in sorted((ART / "buildings").glob("*.py")):
            if p.stem in SKIP:
                continue
            module = importlib.import_module(f"buildings.{p.stem}")
            if not hasattr(module, "variants"):
                continue
            real, module.variants = module.variants, one
            try:
                module.build()
            finally:
                module.variants = real
    finally:
        house.House.draw, props.fence_line = draw_house, draw_fence
    return out


def write() -> None:
    rows = [f"  {json.dumps(k)}: {json.dumps(v)}" for k, v in sorted(measure().items())]
    OUT.write_text("{\n" + ",\n".join(rows) + "\n}\n", encoding="utf-8", newline="\n")
    print(f"  buildings/{OUT.name}")


if __name__ == "__main__":
    write()
