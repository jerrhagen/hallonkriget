"""Arket över arbetet vid husen: en rad bilder av vart och ett medan någon arbetar där, i den riktiga simuleringen (game/Scenes/Arbetsprov.cs).

    python3 tools/arbetsark.py                                   alla hus i båda lägren -> bygge/arbetsark/
    python3 tools/arbetsark.py smedjan vedboden --lager torpet   bara de husen
    python3 tools/arbetsark.py --lage vantar                     utan råvaror (också tomt: ingen som arbetar, och taget)
    python3 tools/arbetsark.py --recept 2 --mark sidled          ett annat recept, i en backe (sidled, framat, bakat)
    python3 tools/arbetsark.py smedjan --mot ../main/game        samma sak i ett annat bygge av spelet, före ovanför efter

Bygg spelet och importera bilderna först (se CLAUDE.md). Kräver $GODOT och: pip install pillow
"""
import argparse
import json
import os
import re
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent.parent
TEXT = ImageFont.truetype(ROOT / "game/Ui/typsnitt/AlegreyaSans-Medium.ttf", 18)


def fota(projekt, till, lager, hus, o):
    till.mkdir(parents=True, exist_ok=True)
    skarm = [] if os.name == "nt" or os.environ.get("DISPLAY") else ["xvfb-run", "-a", "-s", "-screen 0 1280x1280x24"]
    rad = [*skarm, os.environ.get("GODOT", "godot"), "--audio-driver", "Dummy", "--path", str(projekt), "--rendering-driver", "opengl3", "--resolution", "900x900", "--fixed-fps", "24",
           "res://Scenes/Arbetsprov.tscn", "--", f"--till={till.resolve()}", f"--lager={lager}", f"--hus={','.join(hus)}", f"--lage={o.lage}", f"--bilder={o.bilder}", f"--var={o.var}",
           f"--recept={o.recept}", f"--mark={o.mark}", f"--zoom={o.zoom}", *([f"--timme={o.timme}"] if o.timme else []), *(["--utseenden"] if o.utseenden else []), *([f"--plats={o.plats}"] if o.plats is not None else [])]
    sa = subprocess.run(rad, capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=900, env=os.environ | {"LP_NUM_THREADS": "1"})
    if "bilder av" not in sa.stdout or "ERROR" in sa.stderr:
        print(f"{lager} {','.join(hus)}:\n" + "\n".join(r for r in (sa.stdout + sa.stderr).splitlines() if "ERROR" in r or "Exception" in r or r.startswith("   at"))[:3000])


def rad(mapp, namn, o):
    bilder = [Image.open(p).convert("RGB") for p in sorted(p for p in mapp.glob("*.jpg") if re.fullmatch(rf"{namn}(_[bc])?_{o.lage}_\d+", p.stem))][:o.bilder]
    if not bilder:
        return None
    b, h = (round(v * o.skala) for v in bilder[0].size)
    kol = min(o.kolumner or len(bilder), len(bilder))
    ut = Image.new("RGB", (kol * (b + 3), -(-len(bilder) // kol) * (h + 3)), "#efe6d0")
    for i, im in enumerate(bilder):
        ut.paste(im.resize((b, h), Image.LANCZOS), (i % kol * (b + 3), i // kol * (h + 3)))
    return ut


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("hus", nargs="*")
    p.add_argument("--till", type=Path, default=ROOT / "bygge" / "arbetsark")
    p.add_argument("--lager", default="torpet,storgarden")
    p.add_argument("--lage", default="arbete", choices=["arbete", "vantar", "tomt", "taget"])
    p.add_argument("--mark", default="plan")
    p.add_argument("--recept", type=int, default=0)
    p.add_argument("--plats", type=int, help="vilket av husets arbetsställen, från 0")
    p.add_argument("--bilder", type=int, default=8)
    p.add_argument("--var", type=int, default=5, help="bildrutor mellan bilderna, 24 på en sekund")
    p.add_argument("--zoom", type=float, default=2.2)
    p.add_argument("--timme")
    p.add_argument("--utseenden", action="store_true")
    p.add_argument("--kolumner", type=int, default=0)
    p.add_argument("--skala", type=float, default=0.6)
    p.add_argument("--rader", type=int, default=5, help="hus per ark")
    p.add_argument("--mot", type=Path, help="spelets mapp i ett annat bygge")
    p.add_argument("--samtidigt", type=int, default=os.cpu_count() or 2)
    o = p.parse_args()
    alla = json.loads((ROOT / "data/buildings.json").read_text(encoding="utf-8"))["buildings"]
    jobb, projekt = [], [("", ROOT / "game")] if not o.mot else [("före", o.mot), ("efter", ROOT / "game")]
    lagren = o.lager.split(",")
    husen = {l: [b["id"] for b in alla if b["faction"] in ("both", l) and not b.get("wall") and (b["id"] in o.hus or not o.hus and (b.get("worker") or b.get("school") or b.get("table")))] for l in lagren}
    for i, (_, mapp) in enumerate(projekt):
        for l in lagren:
            n = max(1, min(len(husen[l]), o.samtidigt // len(lagren) // len(projekt)))
            jobb += [(mapp, o.till / f"bilder{i}", l, husen[l][k::n]) for k in range(n) if husen[l][k::n]]
    for i in range(len(projekt)):
        for gammal in (o.till / f"bilder{i}").glob("*.jpg"):
            if re.match(rf"({'|'.join(sum(husen.values(), []) or ['-'])})_", gammal.name):
                gammal.unlink()
    with ThreadPoolExecutor(o.samtidigt) as pool:
        list(pool.map(lambda j: fota(*j, o), jobb))
    ark = o.till / "ark"
    ark.mkdir(parents=True, exist_ok=True)
    for l in lagren:
        namnen = [n + v for n in (f"{h}_{l}" for h in husen[l]) for v in ("", "_b", "_c") if not v or o.utseenden]
        for s in range(0, len(namnen), o.rader):
            rader = [(f"{n.replace('_', ' ')}{', ' + vad if vad else ''}", r) for n in namnen[s:s + o.rader] for i, (vad, _) in enumerate(projekt) if (r := rad(o.till / f"bilder{i}", n, o))]
            if not rader:
                continue
            blad = Image.new("RGB", (max(r.width for _, r in rader), sum(r.height + 24 for _, r in rader)), "#efe6d0")
            rita, y = ImageDraw.Draw(blad), 0
            for text, r in rader:
                rita.text((4, y + 1), text, fill="#3a2d22", font=TEXT)
                blad.paste(r, (0, y + 24))
                y += r.height + 24
            fil = ark / f"{l}_{o.lage}{'' if o.mark == 'plan' else '_' + o.mark}{f'_r{o.recept}' if o.recept else ''}_{s // o.rader + 1}.jpg"
            blad.save(fil, quality=88)
            print(fil)


if __name__ == "__main__":
    sys.exit(main())
