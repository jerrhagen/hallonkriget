"""
Mäter husen åt spelet: var framväggens fot står, var det ryker och var djuren går.
Skriver game/art/buildings/husmatt.json, som game/View/HouseArt.cs läser.

    python art/husmatt.py        # alla hus; render.py gör det av sig själv när ett hus har ritats om

Foten och kitets skorstenar tas ur ritkoden: House lyssnas av medan modulen ritar. Det som ett hus ritar
själv (en bakugn, en hage) står för hand i EGNA. Allt är i 1×-pixlar från bildens nedre vänstra hörn, med
y uppåt.
"""
from __future__ import annotations

import importlib
import itertools
import json
import sys
from pathlib import Path

ART = Path(__file__).resolve().parent
OUT = ART.parent / "game" / "art" / "buildings" / "husmatt.json"
sys.path.insert(0, str(ART))

# rok: skorstenens mynning. hage: rutan (vänster, ner, höger, upp) där djurens fötter håller sig, innanför
# staketet så att det främre staketet inte täcks av dem. arbete: var den som arbetar står, om det inte är vid
# dörren.
EGNA: dict[str, dict] = {
    "bagarstugan": {"rok": [[44, 280]]},
    "smedjan": {"rok": [[147, 283]]},
    "slakteriet": {"rok": [[72, 268]]},
    "uppfinnarverkstan": {"rok": [[42, 238]]},
    "gashagen": {"hage": [136, 60, 204, 112]},
    "grisstian": {"hage": [56, 72, 190, 118]},
    "farhagen": {"hage": [106, 76, 200, 110]},
    "ladugarden": {"hage": [110, 12, 330, 64]},
    "vedtraven": {"arbete": [64, 111]},
    "hundkojan": {"hage": [78, 34, 86, 38]},
}

SKIP = {"__init__", "byggplats", "honshus"}


def measure() -> dict[str, dict]:
    from kit import building, house, liv
    from kit import house as kit_house

    houses: list = []
    draw_house = house.House.draw

    def listen(self, c):
        houses.append(self)
        return draw_house(self, c)

    out: dict[str, dict] = {}

    def one(name: str, draw, factions=("torpet", "storgarden")) -> dict[str, str]:
        for f, (i, look) in itertools.product(factions, enumerate(building.looks(name))):
            houses.clear()
            c = building.dressed(draw, f, i)
            up = lambda p: [round(p[0]), round(c.height - p[1])]  # noqa: E731
            m: dict = {}
            if houses:
                m["fot"] = round(c.height - max(h.y for h in houses))
                m["rok"] = [up(h.smoke) for h in houses if getattr(h, "smoke", None)]
            if hasattr(c, "nav"):           # axeln som kvarnens vingar snurrar kring
                m["nav"] = up(c.nav)
            building.finished(c)            # dörrarna som inte används är fasta
            if c.parts:
                m["delar"] = liv.delmatt(c)
            if c.kallor:
                m["kallor"] = [[kind, *up(at), when] for kind, at, when in c.kallor]
            if houses:
                m["bygge"] = liv.bygghus(houses, c.height)
                walls = kit_house.pick(c, max(houses, key=lambda h: h.w * h.wall).walls)
                m["vagg"] = "sten" if walls in ("sten", "g3b_sten_och_panel") else "tra"
            out[f"{name}_{f}{look}"] = m | EGNA.get(name, {})
        return {}

    house.House.draw = listen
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
        house.House.draw = draw_house
    return out


def write() -> None:
    rows = [f"  {json.dumps(k)}: {json.dumps(v)}" for k, v in sorted(measure().items())]
    OUT.write_text("{\n" + ",\n".join(rows) + "\n}\n", encoding="utf-8", newline="\n")
    print(f"  buildings/{OUT.name}")


if __name__ == "__main__":
    write()
