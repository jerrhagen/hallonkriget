"""
Varorna i husens bilder: varje hus tomt och fullt, ur ritkoden, och en lista över vad som följer vilket lager (Sheet.vara i kit/sheet.py).

    python3 art/varuprov.py                       # listan över alla hus, och fel: en vara huset inte har, eller en lucka i räkningen
    python3 art/varuprov.py ut.png bagarstugan kvarnen     # husen tomma till vänster och fulla till höger, båda lägren
    python3 art/varuprov.py ut.png bagarstugan --utseenden --skala 1

Inget skrivs till spelets bilder. Det spelet har läses ur husmatt.json av testerna (sim.tests/Buildings/PaintedGoodsTests.cs).
"""
from __future__ import annotations

import argparse
import importlib
import json
import os
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

from PIL import Image, ImageDraw

ART = Path(__file__).resolve().parent
sys.path.insert(0, str(ART))

from husmatt import SKIP  # noqa: E402
from kit import bitar, building, liv  # noqa: E402

DATA = ART.parent / "data"
FULLT = 5          # Building.StockLimit


def _arken(stem: str, utseenden: bool):
    module, ut = importlib.import_module(f"buildings.{stem}"), []

    def ta(name, draw, factions=("torpet", "storgarden")):
        for f in factions:
            for i, look in enumerate(building.looks(name) if utseenden else [""]):
                ut.append((f"{name}_{f}{look}", building.finished(building.dressed(draw, f, i))))
        return {}

    if hasattr(module, "variants"):
        module.variants = ta
        module.build()
    return ut


def _satt_ihop(c, varor: bool, z: int = 2) -> Image.Image:
    """Huset på plan mark, som husmatt.hel men direkt ur ritkoden."""
    atlas, matt, lappar = bitar.atlas(c)
    ark, svg = atlas.rita(z), liv.ark(c)
    delar = liv.delmatt(c)
    dark = svg.rita(z) if svg else None
    ut = Image.new("RGBA", (c.width * z, c.height * z), "#a9b06a")
    ut.alpha_composite(bitar._rit(bitar.svg_av(c, [d for b in c.bitar if b.slag == bitar.MARK for d in b.body]), z))

    # Det som görs just nu är en sak i taget: den halva traktorn eller den halva kärran
    gors = next((m["vara"][0] for m in (*matt, *lappar, *delar) if "vara" in m and m["vara"][1] == "arbete"), None)
    varor = [m["vara"] for m in (*matt, *lappar, *delar) if varor and "vara" in m and (m["vara"][1] != "arbete" or m["vara"][0] == gors)]

    def lagg(bild, ruta, vid):
        x, y, w, h = (v * z for v in ruta)
        px, py = vid[0] * z, (c.height - vid[1]) * z
        ut.alpha_composite(bild.crop((x - min(0, px), y - min(0, py), x + w, y + h)), (max(0, px), max(0, py)))

    for i, m in enumerate(matt):
        if "vara" in m and m["vara"] not in varor:
            continue
        if "ark" in m:
            lagg(ark, m["ark"], m["vid"])
        for v in lappar:
            if v["bit"] == i and v["vara"] in varor:
                lagg(ark, v["ark"], v["vid"])
        for p, d in zip(c.parts, delar):
            if c.bitar.index(p.bit) == i and ("vara" not in d or list(d["vara"]) in varor):
                lagg(dark, d["ark"], d["vid"])
                if "lapp" in d:
                    lagg(dark, d["lapp"][:4], d["lapp"][4:])
    return ut


def lista(c) -> dict[tuple[str, str], list[int]]:
    """{(vara, lager): [antalen]} på ett ark."""
    bitar.ordna(c)
    ut: dict[tuple[str, str], list[int]] = {}
    for vara, lager, antal in [(v.vara, v.lager, v.antal) for v in c.varor] + [b.vara for b in c.bitar if b.vara] + [tuple(p.extra["vara"]) for p in c.parts if "vara" in p.extra]:
        ut.setdefault((vara, lager), []).append(antal)
    return {k: sorted(set(v)) for k, v in ut.items()}


def _bilder(arg) -> list[tuple[str, Image.Image, Image.Image]]:
    stem, utseenden = arg
    return [(namn, _satt_ihop(c, False), _satt_ihop(c, True)) for namn, c in _arken(stem, utseenden)]


def _tar(hus: dict, lager: str) -> set[str]:
    """Varorna som huset gör ("ut"), eller tar emot ("in"): till arbetet, bordet, skolan eller soldaterna."""
    las = lambda f: json.loads((DATA / f).read_text(encoding="utf-8"))  # noqa: E731
    if lager != "in":
        return {g for r in hus.get("recipes", []) for g in r["out"]}
    har = {g for r in hus.get("recipes", []) for g in r["in"]}
    if hus.get("table"):
        har |= {m["good"] for m in las("food.json")["food"]}
    if hus.get("school"):
        har |= {g for pay in hus["school"]["pay"] for g in pay}
    if hus.get("barracks"):
        har |= {g for u in las("units.json")["units"] for g in u.get("gear", {})}
    return har


def _rader(stem: str) -> tuple[list[str], list[str]]:
    hus = next((b for b in json.loads((DATA / "buildings.json").read_text(encoding="utf-8"))["buildings"] if b["id"] == stem), {})
    rader, fel = [], []
    for namn, c in _arken(stem, True):
        varor = lista(c)
        if varor:
            rader.append(f"{namn}: " + ", ".join(f"{v} {lager} {'-'.join(map(str, n)) if hus and hus.get('storage') else f'1-{n[-1]}'}" for (v, lager), n in varor.items()))
        for (v, lager), n in varor.items():
            har = _tar(hus, lager)
            if lager == "forrad":
                if not hus.get("storage"):
                    fel.append(f"{namn}: {v} ligger i ett förråd som huset inte har")
                continue
            if v not in har:
                fel.append(f"{namn}: huset har ingen {v} {lager}")
            if n != list(range(1, len(n) + 1)) or n[-1] > FULLT:
                fel.append(f"{namn}: {v} {lager} räknas {n}")
        # Det som ligger framför en rörlig del göms av spelet också när varan är borta
        from kit import framfor
        framfor.rakna(c)
        for p in c.parts:
            for i in p.bitar:
                if c.bitar[i].vara:
                    fel.append(f"{namn}: {c.bitar[i].vara[0]} ligger framför delen {p.name}")
    return rader, fel


def main() -> None:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("ut", nargs="?")
    ap.add_argument("hus", nargs="*")
    ap.add_argument("--utseenden", action="store_true")
    ap.add_argument("--skala", type=float, default=1.0)
    ap.add_argument("--kolumner", type=int, default=2)
    a = ap.parse_args()
    alla = [p.stem for p in sorted((ART / "buildings").glob("*.py")) if p.stem not in SKIP]
    with ProcessPoolExecutor(os.cpu_count()) as pool:
        if not a.ut:
            svar = list(pool.map(_rader, alla))
            print("\n".join(r for rader, _ in svar for r in rader))
            fel = [f for _, f in svar for f in f]
            print("\n" + ("\n".join(fel) or "Varje vara i bilderna hör till ett lager i huset."))
            sys.exit(1 if fel else 0)
        par = [q for rad in pool.map(_bilder, [(h, a.utseenden) for h in a.hus or alla]) for q in rad]
    rutor = []
    for namn, tomt, fullt in par:
        w, h = tomt.size
        ruta = Image.new("RGB", (2 * w + 4, h + 26), "#2b2b2b")
        ruta.paste(tomt.convert("RGB"), (0, 26))
        ruta.paste(fullt.convert("RGB"), (w + 4, 26))
        ImageDraw.Draw(ruta).text((6, 4), f"{namn}: tomt och fullt", fill="white", font_size=18)
        rutor.append(ruta.resize((round(ruta.width * a.skala / 2), round(ruta.height * a.skala / 2)), Image.LANCZOS))
    rader = [rutor[i:i + a.kolumner] for i in range(0, len(rutor), a.kolumner)]
    bred = max(sum(r.width + 6 for r in rad) for rad in rader)
    ut = Image.new("RGB", (bred, sum(max(r.height for r in rad) + 6 for rad in rader)), "#111111")
    y = 0
    for rad in rader:
        x = 0
        for r in rad:
            ut.paste(r, (x, y))
            x += r.width + 6
        y += max(r.height for r in rad) + 6
    ut.save(a.ut)


if __name__ == "__main__":
    main()
