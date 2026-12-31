"""
Mäter husen åt spelet: var bitarna ligger i husets bild, var väggarna och sakerna står på marken, var det ryker och var
djuren går. Skriver game/art/buildings/husmatt.json, som game/View/HouseArt.cs läser.

    python art/husmatt.py        # alla hus; render.py gör det av sig själv när ett hus har ritats om

Måtten tas ur ritkoden: arket vet vilka bitar det består av (kit/bitar.py). Det som ett hus ritar själv (en bakugn, en
hage) står för hand i EGNA. Allt är i 1×-pixlar från fotavtryckets nedre vänstra hörn, med y uppåt. Det som sitter på
något (en skorsten, en dörr, en källa till ånga) har sist numret på biten det sitter på, eller -1 för marken.
"""
from __future__ import annotations

import importlib
import json
import os
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

from PIL import Image

ART = Path(__file__).resolve().parent
HUS = ART.parent / "game" / "art" / "buildings"
OUT = HUS / "husmatt.json"
sys.path.insert(0, str(ART))

# rok: skorstenens mynning. hage: rutan (vänster, ner, höger, upp) där djurens fötter håller sig, ovanför det främre
# staketet så att det inte täcks av dem. Sidornas stängsel, sakerna och huset räknar spelet själv bort (Yard.cs). arbete: var den som arbetar står, om det inte är vid
# dörren. rutor: fönstren i det som inte är ett vanligt hus (vänster, ner, höger, upp och biten de sitter på). krok: där lyktan hänger.
EGNA: dict[str, dict] = {
    "bagarstugan": {"rok": [[44, 280]]},
    "smedjan": {"rok": [[147, 283]]},
    "slakteriet": {"rok": [[72, 268]]},
    "uppfinnarverkstan": {"rok": [[42, 238]]},
    "gashagen": {"hage": [12, 68, 250, 160]},
    "grisstian": {"hage": [12, 66, 240, 134]},
    "farhagen": {"hage": [12, 76, 240, 150]},
    "ladugarden": {"hage": [20, 36, 364, 100]},
    "vedtraven": {"arbete": [64, 111]},
    "mangardsbyggnaden": {"krok": [213, 141]},         # lyktan hänger under balkongen
    "hundkojan": {"hage": [78, 34, 86, 38]},
    "kvarnen": {"krok": [166, 112, 2]},                # på mjölboden: på kvarnhuset hängde lyktan mitt i vingarna
    # Hallen har välvt tak och inga husmått (bygge), så rutorna som lyser om natten och lyktan bredvid porten står här
    "maskinhallen": {"rutor": [[61, 122, 83, 148, 1], [158, 192, 192, 207, 1]], "krok": [98, 170, 1]},
}

SKIP = {"__init__", "byggplats", "honshus"}


def _modul(stem: str) -> dict[str, dict]:
    """Måtten på alla utseenden av ett hus."""
    module = importlib.import_module(f"buildings.{stem}")
    ut: dict[str, dict] = {}
    if hasattr(module, "variants"):
        module.variants = lambda name, draw, factions=("torpet", "storgarden"): ut.update(_hus(name, draw, factions)) or {}
        module.build()
    return ut


def _hus(name: str, draw, factions) -> dict[str, dict]:
    from kit import bitar, building, house, kast, liv

    ut: dict[str, dict] = {}
    for f in factions:
        marken = None
        for i, look in enumerate(building.looks(name)):
            c = building.finished(building.dressed(draw, f, i))         # dörrarna som inte används är fasta
            marken = marken or bitar.marken(c)[1]
            _, bilden, varor = bitar.atlas(c)
            up = lambda p: [round(p[0]), round(c.height - p[1])]  # noqa: E731
            nr = lambda h: next((k for k, b in enumerate(c.bitar) if any(q is h for q in b.hus)), -1)  # noqa: E731
            for k, tid in building.timemap(c, draw, f, i)[1].items():
                bilden[k] |= tid
            m: dict = {"ark": [c.width, c.height], "mark": marken, "bitar": bilden}
            if varor:
                m["varor"] = varor
            if c.houses:
                m["fot"] = round(c.height - max(h.y for h in c.houses))
                m["rok"] = [[*up(h.smoke), nr(h)] for h in c.houses if getattr(h, "smoke", None)]
            if hasattr(c, "nav"):           # axeln som kvarnens vingar snurrar kring
                m["nav"] = [*up(c.nav), bitar.vems(c, c.nav, False)]
            if c.parts:
                m["delar"] = [d | {"bit": c.bitar.index(p.bit)} for p, d in zip(c.parts, liv.delmatt(c))]
            if c.kallor:
                m["kallor"] = [[kind, *up(at), when, c.bitar.index(b) if b in c.bitar else bitar.vems(c, at), *([list(vara)] if vara else [])] for kind, at, when, b, vara in c.kallor]
            if c.houses:
                m["bygge"] = [d | {"bit": nr(h)} for h, d in zip(c.houses, liv.bygghus(c))]
                walls = house.pick(c, max(c.houses, key=lambda h: h.w * h.wall).walls)
                m["vagg"] = "sten" if walls in ("sten", "g3b_sten_och_panel") else "tra"
            fil = HUS / f"{name}_{f}{look}.png"
            if fil.exists():                # skuggans kroppar mäts ur bilden, som render.py har ritat strax innan
                dark = HUS / f"{name}_{f}{look}_delar.png"
                m["kast"] = kast.kropparna(c, bilden, Image.open(fil).convert("RGBA"), m.get("delar", []), Image.open(dark).convert("RGBA") if dark.exists() else None)
            m |= EGNA.get(name, {})
            m["rok"] = [p if len(p) > 2 else [*p, bitar.vems(c, (p[0], c.height - p[1]), False)] for p in m.get("rok", [])]
            ut[f"{name}_{f}{look}"] = m
        c = draw(f, True)
        ut[f"{name}_{f}_stomme"] = {"ark": [c.width, c.height], "mark": marken, "bitar": bitar.atlas(c)[1]}
    return ut


def measure() -> dict[str, dict]:
    out: dict[str, dict] = {}
    with ProcessPoolExecutor(os.cpu_count()) as pool:
        for m in pool.map(_modul, [p.stem for p in sorted((ART / "buildings").glob("*.py")) if p.stem not in SKIP]):
            out |= m
    return out


def hel_tid(namn: str) -> Image.Image:
    """Tidkartan för bygget med alla bitar på plats, i 1×. Kanalerna är tal och inte färger, så inget blandas."""
    m = json.loads(OUT.read_text(encoding="utf-8"))[namn]
    ark = Image.open(HUS / f"{namn}_tid.png").convert("RGBA")
    ut = Image.new("RGBA", tuple(m["ark"]))
    for q in m["bitar"]:
        if "tidark" in q:
            x, y, w, h = q["tidark"]
            bit = ark.crop((x, y, x + w, y + h))
            ut.paste(bit, (q["tidvid"][0], m["ark"][1] - q["tidvid"][1]), Image.merge("RGB", bit.split()[:3]).convert("L").point(lambda v: 255 if v else 0))
    return ut


def framme(*listor: list[dict]) -> list:
    """Varorna i ett hus med fulla lager, ur listorna bitar, varor och delar. Det som är halvfärdigt är en sak i taget: traktorn eller kärran."""
    alla = [m["vara"] for lista in listor for m in lista if "vara" in m]
    gors = next((v[0] for v in alla if v[1] == "arbete"), None)
    return [v for v in alla if v[1] != "arbete" or v[0] == gors]


def hel(namn: str, delar: bool = False, mark: bool = True, slag: tuple = ("hus", "sak"), varor: bool = True) -> Image.Image:
    """
    Husets bild med alla bitar på plats, som på plan mark. Läses ur spelets bilder. delar: också det som rör sig (dörren,
    kronan, hinken, kvarnens vingar), med det som är målat framför. mark: den trampade jorden runt om. slag: vilka bitar som ska med.
    varor: också det som bara syns när varorna finns, som om huset hade fullt.
    """
    m = json.loads(OUT.read_text(encoding="utf-8"))[namn]
    ark = Image.open(HUS / f"{namn}.png").convert("RGBA")
    b, h = (2 * v for v in m["ark"])
    ut = Image.new("RGBA", (b, h))
    if mark:
        x, y, w, hojd = (2 * v for v in m["mark"])
        ut.alpha_composite(Image.open(HUS / f"{'_'.join(namn.split('_')[:2])}_mark.png").convert("RGBA").resize((w, hojd), Image.BICUBIC), (x, h - y))

    def lagg(bild: Image.Image, ruta: list, vid: list) -> None:
        x, y, w, hojd = (2 * v for v in ruta)
        ut.alpha_composite(bild.crop((x, y, x + w, y + hojd)), (2 * vid[0], h - 2 * vid[1]))

    finns = framme(m["bitar"], m.get("varor", []), m.get("delar", [])) if varor else []
    rorligt = [d for d in m.get("delar", []) if "vara" not in d or d["vara"] in finns] if delar else []
    dark = Image.open(HUS / f"{namn}_delar.png").convert("RGBA") if rorligt else None
    for i, q in enumerate(m["bitar"]):
        if q["slag"] not in slag:
            continue
        if "vara" in q and q["vara"] not in finns:
            continue
        if "ark" in q:
            lagg(ark, q["ark"], q["vid"])
        for v in m.get("varor", []):
            if v["bit"] == i and v["vara"] in finns:
                lagg(ark, v["ark"], v["vid"])
        for d in rorligt:
            if d["bit"] == i:
                lagg(dark, d["ark"], d["vid"])
                if "lapp" in d:
                    lagg(dark, d["lapp"][:4], d["lapp"][4:])
    if delar and "nav" in m and "hus" in slag:          # kvarnens vingar snurrar i spelet och har en egen bild, med axeln i mitten
        vingar = Image.open(HUS / f"{'_'.join(namn.split('_')[:2])}_vingar.png").convert("RGBA")
        x0, y0, _, _ = ruta = vingar.getbbox()
        ut.alpha_composite(vingar.crop(ruta), (2 * m["nav"][0] - vingar.width // 2 + x0, h - 2 * m["nav"][1] - vingar.height // 2 + y0))
    return ut


def write() -> None:
    rows = [f"  {json.dumps(k)}: {json.dumps(v)}" for k, v in sorted(measure().items())]
    OUT.write_text("{\n" + ",\n".join(rows) + "\n}\n", encoding="utf-8", newline="\n")
    print(f"  buildings/{OUT.name}")


if __name__ == "__main__":
    write()
