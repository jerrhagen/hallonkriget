"""Vad spelet kostar medan det visas: tiden till första bilden, tiden per bildruta och minnet.

    python tools/matspelet.py                          alla vyer, en tabell (några minuter)
    python tools/matspelet.py meny ny                  bara de här vyerna
    python tools/matspelet.py --mot ../main/game       samma vyer i ett annat bygge också, varannan gång, och förhållandet
    python tools/matspelet.py ny timme --sikt          det här bygget två gånger: med Allt syns, och med Bara det man ser
    python tools/matspelet.py ny --platta --upplosning tva-tredjedelar halv   också med Kartans upplösning lägre, en spalt för varje
    python tools/matspelet.py ny --telefon             som på telefonen (ny och timme; de andra går också)

Bygg med "dotnet build --no-incremental -p:Optimize=true" i båda, som i det färdiga spelet (utan --no-incremental byggs det som
redan är byggt inte om), importera (se CLAUDE.md), och kör ingenting annat samtidigt. Kräver $GODOT. Varje vy körs --varv gånger och den
bästa gången räknas, för allt annat på datorn kan bara göra den sämre. Talen kommer ur game/Scenes/Matare.cs.
Utan grafikkort (xvfb, llvmpipe) säger "ritning" bara något om förhållandet mellan två mätningar.
"""
import argparse
import os
import re
import sys
from pathlib import Path

import processer

# Matchen är densamma varje gång: frö 71 pågår i över tre timmar med regelversion 36 (av frö 60 till 79 är det bara det som räcker så länge).
# Ändras reglerna kan den ta slut tidigare, och då syns slutscenen i stället. Mätaren säger till:
# leta upp ett nytt frö.
LONG = ["--karta=hallonbacken", "--dator", "--fro=71", "--bara-bodarna"]
VIEWS = {
    "meny": (["--meny"], []),
    "ny": (LONG, [0.7]),
    "timme": (LONG + ["--spola=60"], [1.7, 1.0, 0.2]),
    "sent": (LONG + ["--spola=120"], [1.7, 0.2]),
}
PARTS = {
    "första bilden": r"första bilden (\d+) ms",
    "kod": r" kod ([\d.]+)/", "omritning": r"omritning ([\d.]+)/",
    "ihop": r"ihop ([\d.]+)/", "ihop 99 %": r"ihop [\d.]+/([\d.]+)/", "ihop värst": r"ihop [\d.]+/[\d.]+/([\d.]+)",
    "ritning": r"; ritning ([\d.]+)/", "ritanrop": r"ritanrop (\d+)", "ritade ting": r"föremål (\d+)", "noder": r"noder (\d+)",
    "skräp kB": r"skräp ([\d.]+) kB",
    "bilder MB": r"bilder (\d+) MB", "C# MB": r"C# (\d+) MB", "motorn MB": r"motorn (\d+) MB", "programmet MB": r"programmet (\d+) MB",
}


def run(project, more, view, opts):
    args, zooms = VIEWS[view]
    args = args + more + [f"--matare={opts.sekunder}", f"--uppvarmning={opts.uppvarmning}"]
    if zooms:
        args.append("--zoomar=" + ",".join(map(str, zooms)))
    if opts.natt:
        args += ["--timme=23", "--regn=1"]
    if opts.kamera:
        args.append(f"--kamera={opts.kamera}")
    size = "1280x720"
    if opts.telefon:
        args += ["--telefon", "--kanter=173,0"]
        size = "2424x1080"
    if opts.platta:
        args.append("--surfplatta")
        size = "2000x1200"
    screen = [] if os.name == "nt" or os.environ.get("DISPLAY") else ["xvfb-run", "-a", "-s", f"-screen 0 {size}x24"]
    line = [*screen, os.environ.get("GODOT", "godot"), "--path", str(project), "--audio-driver", "Dummy", "--rendering-driver", "opengl3",
            "--fixed-fps", "60", "--resolution", size, "--", *args]
    said = processer.run(line, seconds=900)
    if slow := re.search("OOPTIMERAT.*", said.stdout):
        sys.exit(f"{project}: {slow[0]}")
    if many := re.search("FÖR MÅNGA TING.*", said.stdout):
        print(f"{project}: {many[0]}", flush=True)
    if over := re.search("MATCHEN ÄR AVGJORD.*", said.stdout):
        print(f"{project}: {over[0]}", flush=True)
    found = re.findall("MATARE.*", said.stdout)
    if len(found) != max(1, len(zooms)):
        sys.exit(f"Ingen mätning av {' '.join(args)}:\n" + (said.stdout + said.stderr)[-2000:])
    return [{name: float(re.search(pattern, row)[1]) for name, pattern in PARTS.items()} for row in found]


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("vyer", nargs="*", help=", ".join(VIEWS))
    parser.add_argument("--mot", type=Path, help="mappen game i ett annat bygge, som blir Före")
    parser.add_argument("--varv", type=int, default=2)
    parser.add_argument("--sekunder", type=float, default=4)
    parser.add_argument("--uppvarmning", type=int, default=120)
    parser.add_argument("--natt", action="store_true", help="klockan elva på kvällen i hällande regn, med alla lyktor tända")
    parser.add_argument("--telefon", action="store_true", help="i måltelefonens storlek och med dess gränssnitt")
    parser.add_argument("--platta", action="store_true", help="i barnens plattas storlek och med dess gränssnitt")
    parser.add_argument("--upplosning", nargs="+", default=[], choices=["tre-fjardedelar", "tva-tredjedelar", "halv"], help="en spalt till för varje steg av Kartans upplösning")
    parser.add_argument("--kamera", help="rutan i mitten, 24,12")
    parser.add_argument("--sikt", action="store_true", help="sista spalten är med regeln Bara det man ser")
    opts = parser.parse_args()
    sys.stdout.reconfigure(encoding="utf-8")
    here = Path(__file__).resolve().parent.parent / "game"
    builds = ([(opts.mot.resolve(), [])] if opts.mot else []) + [(here, [])] + ([(here, ["--sikt=ser"])] if opts.sikt else []) + [(here, [f"--upplosning={step}"]) for step in opts.upplosning]
    for view in opts.vyer or VIEWS:
        zooms = VIEWS[view][1] or [None]
        laps = [[run(*build, view, opts) for build in builds] for _ in range(opts.varv)]
        for i, zoom in enumerate(zooms):
            best = [{k: min(lap[b][i][k] for lap in laps) for k in PARTS} for b in range(len(builds))]
            print(f"\n{view}" + (f", inzoomning {zoom}" if zoom else ""))
            for k in PARTS:
                if k == "första bilden" and i:
                    continue
                row = f"  {k:16}" + "".join(f"{b[k]:10.1f}" for b in best)
                if best[0][k] > 0:
                    row += "   " + "".join(f"{b[k] / best[0][k]:6.2f}" for b in best[1:])
                print(row, flush=True)


if __name__ == "__main__":
    main()
