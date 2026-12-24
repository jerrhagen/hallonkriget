#!/usr/bin/env python3
"""Mäter om folket syns lika bra i varje ljus: en strid vid snåret vid flera tider på dygnet, med och utan folk.

    python3 tools/lasbarhet.py                                  # striden, sju ljus
    python3 tools/lasbarhet.py --ljus=12,23,23r --zoom=0.5      # andra ljus (r är regn) och ett annat avstånd
    python3 tools/lasbarhet.py --mapp=bilder                    # sparar bilderna

Talet är hur långt det är mellan figurens färg och marken bakom den, i CIELAB (delta E), räknat på samma bildpunkter i
varje ljus. Första ljuset är måttstocken. "Svagast" är den tiondel av personerna som syns sämst: varje person räknas för
sig, från hatten till stövlarna, där provscenen säger att den står.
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


def ta(mapp: Path, namn: str, a, *extra: str) -> subprocess.Popen:
    return subprocess.Popen(["xvfb-run", "-a", "-s", "-screen 0 1280x720x24", os.environ.get("GODOT", "godot"), "--path", str(ROT / "game"), "--rendering-driver", "opengl3",
        "--audio-driver", "Dummy", "--fixed-fps", "30", "--resolution", "1280x720", "res://Scenes/Vyprov.tscn", "--", f"--karta={a.karta}", f"--spola={a.spola}", f"--vyer=0,0,{a.zoom}", f"--strid={a.strid}",
        "--hastighet=0", "--vanta=20", f"--dygn={a.ljus}", f"--skarmbild={mapp / namn}.png", *extra], stdout=open(mapp / f"{namn}.txt", "w"), stderr=subprocess.DEVNULL)


def main() -> None:
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--ljus", default="12,06,19.5,21,23,15r,23r")
    p.add_argument("--zoom", default="1")
    p.add_argument("--karta", default="grannarna")
    p.add_argument("--spola", default="30")
    p.add_argument("--strid", default="16")
    p.add_argument("--mapp")
    a = p.parse_args()
    with tempfile.TemporaryDirectory() as tmp:
        mapp = Path(a.mapp or tmp).resolve()
        mapp.mkdir(parents=True, exist_ok=True)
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
