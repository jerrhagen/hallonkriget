#!/usr/bin/env python3
"""Mäter om folket syns lika bra i varje ljus: en strid vid snåret vid flera tider på dygnet, med och utan folk.

    python3 tools/lasbarhet.py                                  # striden, sju ljus
    python3 tools/lasbarhet.py --ljus=12,23,23r --zoom=0.5      # andra ljus (r är regn) och ett annat avstånd
    python3 tools/lasbarhet.py --mapp=bilder                    # sparar bilderna
    python3 tools/lasbarhet.py --sikt                           # med regeln Bara det man ser
    python3 tools/lasbarhet.py --bilder=20                      # striden går, och mäts i tjugo ögonblick klockan tolv

Talet är hur långt det är mellan figurens färg och marken bakom den, i CIELAB (delta E), räknat på samma bildpunkter i
varje ljus. Första ljuset är måttstocken. "Svagast" är den tiondel av personerna som syns sämst: varje person räknas för
sig, från hatten till stövlarna, där provscenen säger att den står.

Utan --bilder står striden stilla, så en ny rörelse syns inte i talen. Med --bilder går den, och då är "yta" hur stor del av sin
plats figuren täcker och "utanför" hur mycket den sticker ut åt sidorna. --mot=mapp kör samma ögonblick i en annan version.
Kräver $GODOT och xvfb-run, och: pip install numpy pillow
"""
import argparse
import os
import re
import subprocess
import tempfile
from pathlib import Path

import numpy as np
from PIL import Image

ROT = Path(__file__).resolve().parent.parent


def lab(fil: Path) -> np.ndarray:
    c = np.asarray(Image.open(fil).convert("RGB"), dtype=float) / 255
    c = np.where(c > 0.04045, ((c + 0.055) / 1.055) ** 2.4, c / 12.92)
    xyz = c @ np.array([[0.4124, 0.2126, 0.0193], [0.3576, 0.7152, 0.1192], [0.1805, 0.0722, 0.9505]]) / [0.9505, 1, 1.089]
    f = np.where(xyz > 0.008856, np.cbrt(xyz), 7.787 * xyz + 16 / 116)
    return np.stack([116 * f[..., 1] - 16, 500 * (f[..., 0] - f[..., 1]), 200 * (f[..., 1] - f[..., 2])], -1)


def ta(mapp: Path, namn: str, a, *extra: str, spel: Path = ROT / "game", vyer: int = 1) -> subprocess.Popen:
    return subprocess.Popen(["xvfb-run", "-a", "-s", "-screen 0 1280x720x24", os.environ.get("GODOT", "godot"), "--path", str(spel), "--rendering-driver", "opengl3",
        "--audio-driver", "Dummy", "--fixed-fps", "30", "--resolution", "1280x720", "res://Scenes/Vyprov.tscn", "--", f"--karta={a.karta}", f"--spola={a.spola}", "--vyer=" + ";".join([f"0,0,{a.zoom}"] * vyer), f"--strid={a.strid}",
        f"--hastighet={0 if vyer == 1 else 2}", "--vanta=20", f"--dygn={a.ljus}", f"--skarmbild={mapp / namn}.png", *(["--sikt=ser"] if a.sikt else []), *extra], stdout=open(mapp / f"{namn}.txt", "w"), stderr=subprocess.DEVNULL)


def striden_gar(mapp: Path, a) -> None:
    """Samma ögonblick i striden, i den här versionen och i --mot: hur väl figurerna syns medan de rör sig."""
    spel = {"nu": ROT / "game"} | ({"mot": Path(a.mot).resolve()} if a.mot else {})
    a.ljus = a.ljus.split(",")[0]
    if any([x.wait() for x in [ta(mapp, f"{v}_{namn}", a, *extra, spel=s, vyer=a.bilder) for v, s in spel.items() for namn, extra in (("med", []), ("utan", ["--utan-folk"]))]]):
        raise SystemExit("Spelet gick inte att köra.")
    print(f"{'':>4} {'personer':>9} {'folk mot mark':>14} {'svagast':>8} {'yta':>6} {'minst yta':>10} {'utanför':>8}")
    for v in spel:
        kontrast, ytor, utanfor, hela = [], [], [], []
        for nr, text in re.findall(r"BILD (\d+)\n((?:PERSON.*\n?)*)", (mapp / f"{v}_med.txt").read_text()):
            d = np.linalg.norm(lab(mapp / f"{v}_med_{nr}_kl{a.ljus}.png") - lab(mapp / f"{v}_utan_{nr}_kl{a.ljus}.png"), axis=-1)
            figur = d > 6
            hela.append(d[figur].mean())
            for x, y, b, h in (map(int, m) for m in re.findall(r"PERSON (-?\d+) (-?\d+) (\d+) (\d+)", text)):
                if x < b or y < 0 or x + 2 * b > 1280 or y + h > 720 or figur[y:y + h, x:x + b].mean() <= 0.2:
                    continue
                r = (slice(y, y + h), slice(x, x + b))
                kontrast.append(d[r][figur[r]].mean())
                ytor.append(figur[r].mean())
                utanfor.append((figur[y:y + h, x - b:x].mean() + figur[y:y + h, x + b:x + 2 * b].mean()) / 2)
        print(f"{v:>4} {len(ytor):9d} {np.mean(hela):14.1f} {np.percentile(kontrast, 10):8.1f} {100 * np.mean(ytor):4.0f} % {100 * np.percentile(ytor, 10):8.0f} % {100 * np.mean(utanfor):6.0f} %")


def main() -> None:
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--ljus", default="12,06,19.5,21,23,15r,23r")
    p.add_argument("--zoom", default="1")
    p.add_argument("--karta", default="grannarna")
    p.add_argument("--spola", default="30")
    p.add_argument("--strid", default="16")
    p.add_argument("--mapp")
    p.add_argument("--sikt", action="store_true", help="regeln Bara det man ser")
    p.add_argument("--bilder", type=int, default=0, help="låt striden gå och mät i så många ögonblick")
    p.add_argument("--mot", help="game-mappen i en annan version, mätt i samma ögonblick (med --bilder)")
    a = p.parse_args()
    with tempfile.TemporaryDirectory() as tmp:
        mapp = Path(a.mapp or tmp).resolve()
        mapp.mkdir(parents=True, exist_ok=True)
        if a.bilder:
            return striden_gar(mapp, a)
        if any([x.wait() for x in (ta(mapp, "med", a), ta(mapp, "utan", a, "--utan-folk"))]):
            raise SystemExit("Spelet gick inte att köra.")
        timmar = a.ljus.split(",")
        par = [(lab(mapp / f"med_kl{t}.png"), lab(mapp / f"utan_kl{t}.png")) for t in timmar]
        figur = np.linalg.norm(par[0][0] - par[0][1], axis=-1) > 6
        # Bara de som syns helt i bilden, och inte någon som står bakom ett hus eller en buske.
        rutor = []
        for x, y, b, h in (map(int, m) for m in re.findall(r"PERSON (-?\d+) (-?\d+) (\d+) (\d+)", (mapp / "med.txt").read_text())):
            if x >= 0 and y >= 0 and x + b <= 1280 and y + h <= 720 and figur[y:y + h, x:x + b].mean() > 0.4:
                rutor.append((slice(y, y + h), slice(x, x + b)))
        print(f"{len(rutor)} personer")
        print(f"{'ljus':>6} {'folk mot mark':>14} {'av dagens':>10} {'svagast':>8} {'av dagens':>10} {'marken L':>9}")
        forst = None
        for t, (med, utan) in zip(timmar, par):
            d = np.linalg.norm(med - utan, axis=-1)
            alla, svagast = d[figur].mean(), np.percentile([d[r][figur[r]].mean() for r in rutor], 10)
            forst = forst or (alla, svagast)
            print(f"{t:>6} {alla:14.1f} {100 * alla / forst[0]:8.0f} % {svagast:8.1f} {100 * svagast / forst[1]:8.0f} % {utan[figur][:, 0].mean():9.0f}")


if __name__ == "__main__":
    main()
