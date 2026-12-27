"""Arket över alla hus: varje hus i varje utseende, stängt, med dörren på glänt och öppen, medan någon går in, om natten, taget, med
varor, och under bygget och rivningen. Spelet ritar själv (game/Scenes/Husprov.cs), så det som syns på arket är det som syns på gården.

    python tools/husark.py                             alla hus på plan mark och i backe -> bygge/husark/ (ett par minuter)
    python tools/husark.py stugan ladugarden           bara de husen
    python tools/husark.py --mark plan --lagen oppen   bara det läget (plan, sidled, framat, bakat)
    python tools/husark.py --lagen stangd,fullt         varorna: tomt och fullt
    python tools/husark.py --skugga                    husens skuggor klockan 9, 12, 16 och 20, med marken runt om
    python tools/husark.py --mot ../main/game          samma sak i ett annat bygge av spelet också, före bredvid efter
    python tools/husark.py --ark-av mapp               lägger ihop bilder som redan är tagna

Bygg spelet och importera bilderna först (se CLAUDE.md). Kräver $GODOT och: pip install pillow numpy
Om en del ligger i fel ordning säger python3 art/ordning.py det, utan att något behöver ritas.
"""
import argparse
import json
import os
import re
import subprocess
import sys
import time
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent.parent
LAGEN = {"stangd": "stängd", "halv": "på glänt", "oppen": "öppen", "in": "någon går in", "trosk": "på tröskeln", "natt": "natt", "tagen": "taget", "tva": "två av varje", "fullt": "fulla lager", "bygge55": "bygge 55 %",
         "bygge80": "bygge 80 %", "bygge97": "bygge 97 %", "rivning60": "rivning"}
# Var för sig: då syns marken runt huset också, så att hela skuggan får plats
SKUGGA = {"kl09": "klockan 9", "kl12": "klockan 12", "kl16": "klockan 16", "kl20": "klockan 20"}
ALLA = LAGEN | SKUGGA
MARK = {"plan": "plan mark", "sidled": "backe i sidled", "framat": "backe framåt", "bakat": "backe bakåt"}
I_BACKE = ["stangd", "oppen", "in", "trosk"]


def husen(only):
    """Husen per läger, med så många utseenden som vart och ett har."""
    ut = {"torpet": {}, "storgarden": {}}
    for namn in json.loads((ROOT / "game/art/buildings/husmatt.json").read_text(encoding="utf-8")):
        m = re.fullmatch(r"(\w+?)_(torpet|storgarden)(?:_[bc])?", namn)
        if m and (not only or m[1] in only):
            ut[m[2]][m[1]] = ut[m[2]].get(m[1], 0) + 1
    return ut


def fota(projekt, till, only, marken, lagen, samtidigt):
    """Startar spelet flera gånger bredvid varandra med var sin del av husen."""
    till.mkdir(parents=True, exist_ok=True)
    jobb = []
    for mark in marken:
        for lager, hus in husen(only).items():
            if not hus:
                continue
            valda = [q for q in lagen if mark == "plan" or q in I_BACKE or q in SKUGGA]
            antal = min(len(hus), max(1, round(sum(hus.values()) * len(valda) / (40 if valda and valda[0] in SKUGGA else 180))))
            hogar = [[] for _ in range(antal)]
            for namn in sorted(hus, key=lambda h: -hus[h]):
                min(hogar, key=lambda q: sum(hus[h] for h in q)).append(namn)
            jobb += [(mark, lager, q, valda) for q in hogar if valda]

    def kor(j):
        mark, lager, hus, valda = j
        mapp = till / mark
        mapp.mkdir(exist_ok=True)
        skarm = [] if os.name == "nt" or os.environ.get("DISPLAY") else ["xvfb-run", "-a", "-s", "-screen 0 1600x1200x24"]
        rad = [*skarm, os.environ.get("GODOT", "godot"), "--audio-driver", "Dummy", "--path", str(projekt), "--rendering-driver", "opengl3", "--resolution",
               "960x960", "res://Scenes/Husprov.tscn", "--", f"--till={mapp.resolve()}", f"--lager={lager}", f"--hus={','.join(hus)}", f"--mark={mark}", f"--lagen={','.join(valda)}"]
        sa = subprocess.run(rad, capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=600, env=os.environ | {"LP_NUM_THREADS": "1"})
        klart = re.search(r"(\d+) bilder av", sa.stdout)
        if not klart or "ERROR" in sa.stderr:
            print(f"{mark} {lager} {','.join(hus)}:\n" + "\n".join(r for r in (sa.stdout + sa.stderr).splitlines() if "ERROR" in r or "Exception" in r or r.startswith("   at"))[:3000])
        return int(klart[1]) if klart else 0

    start = time.time()
    with ThreadPoolExecutor(samtidigt) as pool:
        antal = sum(pool.map(kor, jobb))
    print(f"{antal} bilder i {till}, {time.time() - start:.0f} s")


def beskuren(im, namn, matt):
    """Bilden utan luften runt huset."""
    m = matt[namn]
    b, h = m["ark"]
    rutor = b
    x0 = round((40 - 24) * 1.5)
    topp = max(0, round((im.height - (40 + h + 14) * 1.5))) if im.height < (h + 600) * 1.5 else 0
    return im.crop((x0, topp, x0 + round((rutor + 48) * 1.5), im.height))


def ark(mappar, ut, skala, rader):
    """Ett ark per lager och slag av mark, en rad per hus och utseende och en kolumn per läge. mappar: [(vad, mapp)], en eller två (före och efter)."""
    matt = json.loads((ROOT / "game/art/buildings/husmatt.json").read_text(encoding="utf-8"))
    ut.mkdir(parents=True, exist_ok=True)
    text = ImageFont.truetype(ROOT / "game/Ui/typsnitt/AlegreyaSans-Medium.ttf", 17)
    skrivna = []
    for mark in MARK:
        for lager in ("torpet", "storgarden"):
            bilder = {}
            for i, (_, mapp) in enumerate(mappar):
                for p in sorted((mapp / mark).glob(f"*_{lager}*.jpg")) if (mapp / mark).is_dir() else []:
                    namn, _, lage = p.stem.rpartition("_")
                    bilder[namn, lage, i] = p
            if not bilder:
                continue
            kolumner = [(q, i) for q in ALLA for i in range(len(mappar)) if any(k[1:] == (q, i) for k in bilder)]
            husen_ = sorted({k[0] for k in bilder}, key=lambda n: (matt[n]["ark"][0], n))
            for sida in range(0, len(husen_), rader):
                del_ = husen_[sida:sida + rader]
                rutor = {}
                for n in del_:
                    for kol in kolumner:
                        if (n, *kol) in bilder:
                            im = Image.open(bilder[(n, *kol)]).convert("RGB")
                            im = im if kol[0] in SKUGGA else beskuren(im, n, matt)
                            rutor[n, kol] = im.resize((round(im.width * skala), round(im.height * skala)), Image.LANCZOS)
                bredd = {kol: max((r.width for (n, k), r in rutor.items() if k == kol), default=60) for kol in kolumner}
                hojd = {n: max(r.height for (m, _), r in rutor.items() if m == n) for n in del_}
                blad = Image.new("RGB", (sum(bredd.values()) + 4 * len(kolumner), sum(hojd.values()) + (4 + 22) * len(del_) + 26), "#efe6d0")
                rita = ImageDraw.Draw(blad)
                x = 0
                for kol in kolumner:
                    rita.text((x + 4, 3), ALLA[kol[0]] + (f", {mappar[kol[1]][0]}" if len(mappar) > 1 else ""), fill="#3a2d22", font=text)
                    x += bredd[kol] + 4
                y = 26
                for n in del_:
                    rita.text((4, y), f"{n}, {MARK[mark]}", fill="#3a2d22", font=text)
                    y += 22
                    x = 0
                    for kol in kolumner:
                        if (n, kol) in rutor:
                            blad.paste(rutor[n, kol], (x, y))
                        x += bredd[kol] + 4
                    y += hojd[n] + 4
                fil = ut / f"{lager}_{mark}{'' if len(husen_) <= rader else f'_{sida // rader + 1}'}.jpg"
                blad.save(fil, quality=86)
                skrivna.append(fil)
    for f in skrivna:
        print(f"  {f}")


def olika(fore, efter):
    """Vilka bilder som skiljer sig mellan två mappar, och hur mycket."""
    for p in sorted(efter.rglob("*.jpg")):
        q = fore / p.relative_to(efter)
        if q.exists():
            a, b = Image.open(p).convert("RGB"), Image.open(q).convert("RGB")
            d = ImageChops.difference(a, b).convert("L").point(lambda v: 255 if v > 24 else 0) if a.size == b.size else None
            if d is None or d.getbbox():
                yield p.relative_to(efter), 0 if d is None else d.histogram()[255], None if d is None else d.getbbox()


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("hus", nargs="*")
    p.add_argument("--till", type=Path, default=ROOT / "bygge" / "husark")
    p.add_argument("--mark", default="plan,sidled,framat")
    p.add_argument("--lagen", default=",".join(LAGEN))
    p.add_argument("--skugga", action="store_true", help="i stället för lägena: skuggan klockan 9, 12, 16 och 20")
    p.add_argument("--mot", type=Path, help="spelets mapp i ett annat bygge, eller en mapp med bilder som redan är tagna där")
    p.add_argument("--ark-av", type=Path)
    p.add_argument("--skala", type=float, default=0.42)
    p.add_argument("--rader", type=int, default=14)
    p.add_argument("--samtidigt", type=int, default=max(1, (os.cpu_count() or 2)))
    o = p.parse_args()
    if o.ark_av:
        return ark([("", o.ark_av)], o.till, o.skala, o.rader)
    (marken, lagen) = (o.mark.split(","), list(SKUGGA) if o.skugga else o.lagen.split(","))
    if fel := [q for q in marken if q not in MARK] + [q for q in lagen if q not in ALLA]:
        sys.exit(f"Finns inte: {', '.join(fel)}")
    fota(ROOT / "game", o.till / "bilder", o.hus, marken, lagen, o.samtidigt)
    mappar = [("", o.till / "bilder")]
    if o.mot:
        fore = o.mot
        if (o.mot / "project.godot").exists():
            fore = o.till / "fore"
            fota(o.mot, fore, o.hus, marken, lagen, o.samtidigt)
        mappar = [("före", fore), ("efter", o.till / "bilder")]
        for namn, antal, var in olika(fore, o.till / "bilder"):
            print(f"  olika: {namn} {antal} punkter {var}")
    ark(mappar, o.till / "ark", o.skala, o.rader)


if __name__ == "__main__":
    main()
