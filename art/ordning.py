"""
Ligger allt på husen i rätt ordning? Ritar varje hus utan spelet och letar efter det som ögat annars måste hitta.

    python3 art/ordning.py                      # alla hus: vad som är fel, eller att allt är som det ska
    python3 art/ordning.py stugan lanthandeln   # bara de här
    python3 art/ordning.py --ark ut.png         # en bild av varje rörlig del som något ligger framför: utan, med, och det som skymmer

Det som kontrolleras:

    biten       Husets bild sätts ihop av bitar (kit/bitar.py). Det som målades efter något annat ska ligga framför det också där.
    fönstret    Ett fönster får inte ligga på ett öppet portblad, och husmatt.json får inte säga att det gör det (då lyser det
                genom bladet på natten).
    luften      Det som ställs ut vid väggen i en variant ska stå på marken och inte framför ett loft.
    djupet      Det som ställs ut vid väggen i en variant ska skymmas av det som står närmare.
    lappen      Måtten i husmatt.json är de som ritkoden ger: annars är huset ändrat men inte ritat om.

Det som rör sig, som en dörr under ett farstutak, behöver ingen kontroll: vad som ligger framför räknas ut (kit/framfor.py).
"""
from __future__ import annotations

import argparse
import importlib
import json
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

ART = Path(__file__).resolve().parent
sys.path.insert(0, str(ART))

from husmatt import OUT, SKIP  # noqa: E402
from kit import bitar, building, framfor, liv  # noqa: E402

Z = 2
SYNS = 60          # så många bildpunkter (2×) i fel ordning märks


def _utseenden(stem: str):
    """(namn, arket) för varje läger och utseende av ett hus."""
    module, ut = importlib.import_module(f"buildings.{stem}"), []

    def ta(name, draw, factions=("torpet", "storgarden")):
        for f in factions:
            for i, look in enumerate(building.looks(name)):
                ut.append((f"{name}_{f}{look}", building.finished(building.dressed(draw, f, i))))
        return {}

    if hasattr(module, "variants"):
        module.variants = ta
        module.build()
    return ut


def _ram(mask: np.ndarray) -> str:
    rader, kolumner = np.nonzero(mask.any(1))[0], np.nonzero(mask.any(0))[0]
    return f"{kolumner[0] // Z},{rader[0] // Z} till {kolumner[-1] // Z},{rader[-1] // Z}"


def biten(c) -> list[str]:
    """Jämför bitarnas ordning med den ordning det målades i."""
    klipp = lambda d: d.startswith("</g") or d.startswith("<g") and "</g>" not in d  # noqa: E731
    ut = []
    for b in c.bitar:
        if b.slag == bitar.MARK or not b.body:
            continue
        drag = [d for d in b.body if klipp(d) or framfor.tacker(d)]
        malat = sorted(drag, key=lambda d: d.nr)
        if malat == drag:
            continue
        x, y = bitar._rit(bitar.svg_av(c, drag), Z), bitar._rit(bitar.svg_av(c, malat), Z)
        fel = np.abs(np.asarray(x).astype(int) - np.asarray(y)).max(-1) > 40
        if fel.sum() >= SYNS:
            ut.append(f"{b.namn or b.slag}: {fel.sum()} bildpunkter är målade i en annan ordning, {_ram(fel)}")
    return ut


def fonstret(c) -> list[str]:
    """Rutorna som lyser på natten (husmatt.json) får inte gå in under ett öppet portblad."""
    ut = []
    for m in liv.bygghus(c.houses, c.height, c.blad):
        for (x0, y0), (x1, y1) in m.get("fonster", []):
            for blad in c.blad:
                n = sum(bitar.inne((x0 + (x1 - x0) * (i + 0.5) / 8, c.height - y0 - (y1 - y0) * (j + 0.5) / 8), blad) for i in range(8) for j in range(8))
                if n > 6:
                    ut.append(f"fönstret vid {x0},{c.height - y1} ligger till {n * 100 // 64} procent under ett öppet portblad")
    return ut


def luften(c) -> list[str]:
    """Det som en variant ställer vid väggen (props.krafs) ska stå på marken, också när huset står på stolpar eller har ett loft."""
    ut = []
    for vad, x, y in c.krafs:
        for b in c.bitar:
            fot = [p for f in b.sten for p in f[:2]]
            if fot and min(p[0] for p in fot) - 12 < x < max(p[0] for p in fot) + 12 and y < max(p[1] for f in b.sten if f[2] == "fram" for p in f[:2]) - 12:
                ut.append(f"{vad} vid {x:.0f},{y:.0f} hänger i luften framför huset")
                break
    return ut


def djupet(c) -> list[str]:
    """Det som en variant ställer vid väggen får inte ligga framför en sak som står närmare. Resten ställs ut för hand: en planta i en låda."""
    ut, saker = [], [(b, max(p[1] for p in b.fot), b.ram()) for b in c.bitar if b.slag == bitar.SAK and b.fot and b.ram()]
    for i, (a, ya, ra) in enumerate(saker):
        for b, yb, rb in saker[i + 1:]:
            if not b.krafs or ya < yb + 5 or ra[2] < rb[0] or ra[0] > rb[2] or ra[3] < rb[1] or ra[1] > rb[3]:
                continue
            ram = (int(rb[0]) - 2, int(rb[1]) - 2, int(rb[2] - rb[0]) + 5, int(rb[3] - rb[1]) + 5)
            tacks = [np.array(bitar._rit(bitar.svg_av(c, q.body, ram), Z))[..., 3] > 128 for q in (a, b)]
            n = int((tacks[0] & tacks[1]).sum())
            if n >= SYNS:
                ut.append(f"{b.namn or 'en sak'} (fot {yb:.0f}) är målad framför {a.namn or 'en sak'} (fot {ya:.0f}) som står närmare, {n} bildpunkter")
    return ut


def lappen(c, matt: dict) -> list[str]:
    """Stämmer spelets mått på delarna med ritkoden?"""
    finns = [{k: v for k, v in d.items() if k != "bit"} for d in matt.get("delar", [])]
    return [] if finns == json.loads(json.dumps(liv.delmatt(c))) else ["delarna är inte omritade sedan ritkoden ändrades: python3 art/render.py"]


def en(stem: str) -> list[str]:
    ut, matt = [], json.loads(OUT.read_text(encoding="utf-8"))
    for namn, c in _utseenden(stem):
        bitar.ordna(c)
        ut += [f"{namn}: {fel}" for fel in (*biten(c), *fonstret(c), *luften(c), *djupet(c), *lappen(c, matt.get(namn, {})))]
    return ut


def ark(stem: str) -> list[Image.Image]:
    """Delarna som något ligger framför: utan och med det, och det som skymmer."""
    ut = []
    for namn, c in _utseenden(stem):
        framfor.rakna(c)
        for d in c.parts:
            if not d.lapp and not d.bitar:
                continue
            x, y, w, h = framfor.svep(c, d)[1]
            ram = (x - 10, y - 10, w + 20, h + 20)
            rita = lambda drag: bitar._rit(bitar.svg_av(c, drag, ram), Z)  # noqa: E731
            utan = Image.new("RGBA", (ram[2] * Z, ram[3] * Z), "#9aa060")
            utan.alpha_composite(rita([q for b in c.bitar for q in b.body]))
            utan.alpha_composite(rita(d.body))
            med, bara = utan.copy(), Image.new("RGBA", utan.size, "#ff00ff")
            for bild in (med, bara):
                if d.lapp:
                    bild.alpha_composite(d.lapp.bild, ((d.lapp.at[0] - ram[0]) * Z, (d.lapp.at[1] - ram[1]) * Z))
                for i in d.bitar:
                    bild.alpha_composite(rita(c.bitar[i].body))
            rad = Image.new("RGB", (utan.width * 3 + 4, utan.height + 13))
            for i, bild in enumerate((utan, med, bara)):
                rad.paste(bild.convert("RGB"), (i * (utan.width + 2), 13))
            ImageDraw.Draw(rad).text((1, 0), f"{namn} {d.name}", fill="white")
            ut.append(rad)
    return ut


def main() -> None:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("hus", nargs="*")
    ap.add_argument("--ark")
    a = ap.parse_args()
    stems = [p.stem for p in sorted((ART / "buildings").glob("*.py")) if p.stem not in SKIP and (not a.hus or p.stem in a.hus)]
    with ProcessPoolExecutor() as pool:
        if a.ark:
            rutor, x, y, hojd, platser = sorted((r for rad in pool.map(ark, stems) for r in rad), key=lambda r: r.height), 0, 0, 0, []
            for r in rutor:
                if x and x + r.width > 1900:
                    x, y, hojd = 0, y + hojd + 6, 0
                platser.append((x, y))
                x, hojd = x + r.width + 8, max(hojd, r.height)
            bild = Image.new("RGB", (1900, y + hojd), "#333333")
            for r, p in zip(rutor, platser):
                bild.paste(r, p)
            bild.save(a.ark)
            print(f"{a.ark}: {len(rutor)} delar")
            return
        fel = [f for rad in pool.map(en, stems) for f in rad]
    print("\n".join(fel) or f"Allt ligger i rätt ordning på {len(stems)} hus.")
    sys.exit(1 if fel else 0)


if __name__ == "__main__":
    main()
