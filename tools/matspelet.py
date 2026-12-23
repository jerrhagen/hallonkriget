"""Vad spelet kostar medan det visas: tiden till första bilden, tiden per bildruta och minnet.

    python tools/matspelet.py                          alla vyer, en tabell (två till tre minuter)
    python tools/matspelet.py meny ny                  bara de här vyerna
    python tools/matspelet.py --mot ../main/game       samma vyer i ett annat bygge också, varannan gång, och förhållandet

Bygg och importera först (se CLAUDE.md), och kör ingenting annat samtidigt. Kräver $GODOT. Varje vy körs --varv gånger och den
bästa gången räknas, för allt annat på datorn kan bara göra den sämre. Talen kommer ur game/Scenes/Matare.cs.
Utan grafikkort (xvfb, llvmpipe) säger "ritning" bara något om förhållandet mellan två mätningar.
"""
import argparse
import os
import re
import subprocess
import sys
from pathlib import Path

VIEWS = {
    "meny": ["--meny"],
    "ny": ["--karta=hallonbacken", "--dator", "--zoom=0.7"],
    "gard": ["--karta=hallonbacken", "--dator", "--spola=60", "--zoom=1.0"],
    "nara": ["--karta=hallonbacken", "--dator", "--spola=60", "--zoom=1.7"],
    "langt": ["--karta=hallonbacken", "--dator", "--spola=60", "--zoom=0.4"],
    "sent": ["--karta=hallonbacken", "--dator", "--spola=120", "--zoom=0.4"],
}
PARTS = {
    "första bilden": r"första bilden (\d+) ms",
    "kod": r"kod ([\d.]+)/", "kod 99 %": r"kod [\d.]+/([\d.]+)/",
    "omritning": r"omritning ([\d.]+)/", "omritning 99 %": r"omritning [\d.]+/([\d.]+)/",
    "ritning": r"ritning ([\d.]+)/", "ritning 99 %": r"ritning [\d.]+/([\d.]+)/",
    "skräp kB": r"skräp ([\d.]+) kB", "ritanrop": r"ritanrop (\d+)",
    "bilder MB": r"bilder (\d+) MB", "C# MB": r"C# (\d+) MB", "programmet MB": r"programmet (\d+) MB",
}


def run(project, args, seconds, warm_up):
    screen = [] if os.name == "nt" or os.environ.get("DISPLAY") else ["xvfb-run", "-a", "-s", "-screen 0 1280x720x24"]
    line = [*screen, os.environ.get("GODOT", "godot"), "--path", str(project), "--audio-driver", "Dummy", "--rendering-driver", "opengl3",
            "--resolution", "1280x720", "--", *args, f"--matare={seconds}", f"--uppvarmning={warm_up}"]
    said = subprocess.run(line, capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=900)
    found = re.search("MATARE.*", said.stdout)
    if not found:
        sys.exit(f"Ingen mätning av {' '.join(args)}:\n" + (said.stdout + said.stderr)[-2000:])
    return {name: float(re.search(pattern, found[0])[1]) for name, pattern in PARTS.items()}


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("vyer", nargs="*", help=", ".join(VIEWS))
    parser.add_argument("--mot", type=Path, help="mappen game i ett annat bygge, som blir Före")
    parser.add_argument("--varv", type=int, default=2)
    parser.add_argument("--sekunder", type=float, default=4)
    parser.add_argument("--uppvarmning", type=int, default=150)
    parser.add_argument("--kamera", help="rutan i mitten, 24,12")
    opts = parser.parse_args()
    sys.stdout.reconfigure(encoding="utf-8")
    here = Path(__file__).resolve().parent.parent / "game"
    builds = ([opts.mot.resolve()] if opts.mot else []) + [here]
    for name in opts.vyer or VIEWS:
        args = VIEWS[name] + ([f"--kamera={opts.kamera}"] if opts.kamera else [])
        best = [{} for _ in builds]
        for _ in range(opts.varv):
            for i, build in enumerate(builds):
                got = run(build, args, opts.sekunder, opts.uppvarmning)
                best[i] = {k: min(v, best[i].get(k, v)) for k, v in got.items()}
        print(f"\n{name}: {' '.join(args)}")
        for k in PARTS:
            row = f"  {k:16}" + "".join(f"{b[k]:10.1f}" for b in best)
            if opts.mot and best[0][k] > 0:
                row += f"   {best[1][k] / best[0][k]:5.2f}"
            print(row, flush=True)


if __name__ == "__main__":
    main()
