"""Vad spelet kostar medan det visas: tiden till första bilden, tiden per bildruta och minnet.

    python tools/matspelet.py                          alla vyer, en tabell (några minuter)
    python tools/matspelet.py meny ny                  bara de här vyerna
    python tools/matspelet.py --mot ../main/game       samma vyer i ett annat bygge också, varannan gång, och förhållandet
    python tools/matspelet.py ny timme --sikt          det här bygget två gånger: med Allt syns, och med Bara det man ser
    python tools/matspelet.py utzoomat                 hur många ting ritas med hela den största kartan i bild? Elva sena matcher, dag och natt.
                                                       Faller vid en tredjedel av det motorn tål (tio minuter, --samtidigt 3; med --mot också det andra bygget)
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
from concurrent.futures import ThreadPoolExecutor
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
    "hela": (LONG + ["--spola=60"], [0.2, 0.15, 0.1, 0.044]),  # så långt ut kameran går: hela kartan för fyra (View/Overview.cs)
    "sent": (LONG + ["--spola=120"], [1.7, 0.2]),
}
# Den största kartan så sent och så fullt den blir, och så långt ut kameran går. Det ritas mest på natten i regn: då brinner lyktorna.
NIGHT, DAY = ["--timme=23", "--regn=1"], ["--timme=12", "--regn=0"]
FAR = {
    "frö 71, 60 min, dag": LONG + ["--spola=60"] + DAY,
    "frö 71, 70 min, dag": LONG + ["--spola=70"] + DAY,
    "frö 71, 120 min, dag": LONG + ["--spola=120"] + DAY,
    "frö 71, 120 min, natt": LONG + ["--spola=120"] + NIGHT,
    "frö 71, 170 min, natt": LONG + ["--spola=170"] + NIGHT,
    "snabbstart och platser, 60 min, dag": LONG + ["--snabbstart", "--platser", "--spola=60"] + DAY,
    "svår, frö 1, 80 min, natt": [*LONG[:2], "--fro=1", "--bara-bodarna", "--svarighet=svar", "--spola=80"] + NIGHT,
    "svår, frö 2, snabbstart, 60 min, natt": [*LONG[:2], "--fro=2", "--bara-bodarna", "--svarighet=svar", "--snabbstart", "--spola=60"] + NIGHT,
    "lag, 60 min, natt": LONG + ["--lag=1,2,1,2", "--spola=60"] + NIGHT,
    "sikt, svår, frö 2, 70 min, natt": [*LONG[:2], "--fro=2", "--bara-bodarna", "--svarighet=svar", "--sikt=ser", "--spola=70"] + NIGHT,
    "stora slaget, 1 min, natt": ["--karta=stora_slaget", "--dator", "--fro=71", "--spola=1"] + NIGHT,
}
FAR_ZOOMS = [0.2, 0.15, 0.1, 0.076, 0.053, 0.044]  # längst ut, och strax före varje steg i gallringen (View/Overview.cs)
PARTS = {
    "första bilden": r"första bilden (\d+) ms",
    "kod": r" kod ([\d.]+)/", "omritning": r"omritning ([\d.]+)/",
    "ihop": r"ihop ([\d.]+)/", "ihop 99 %": r"ihop [\d.]+/([\d.]+)/", "ihop värst": r"ihop [\d.]+/[\d.]+/([\d.]+)",
    "ritning": r"; ritning ([\d.]+)/", "ritanrop": r"ritanrop (\d+)", "ritade ting": r"föremål (\d+)", "noder": r"noder (\d+)",
    "skräp kB": r"skräp ([\d.]+) kB",
    "bilder MB": r"bilder (\d+) MB", "C# MB": r"C# (\d+) MB", "motorn MB": r"motorn (\d+) MB", "programmet MB": r"programmet (\d+) MB",
}


def far(builds, opts):
    """Hur många ting ritas i en bildruta, från den gamla gränsen och ut? Motorn kraschar vid item_buffer_size."""
    size = int(re.search(r"item_buffer_size=(\d+)", (builds[-1] / "project.godot").read_text(encoding="utf-8"))[1])
    most, bad = size // 3, False
    jobs = [(name, build) for name in FAR for build in builds]
    opts.sekunder, opts.uppvarmning, opts.natt = 0.1, 45, False
    with ThreadPoolExecutor(opts.samtidigt) as pool:
        found = list(pool.map(lambda job: run(job[1], [], (FAR[job[0]], FAR_ZOOMS), opts, quiet=True), jobs))
    print(f"{'ritade ting vid inzoomningen':40}" + "".join(f"{z:>8}" for z in FAR_ZOOMS) + f"   gränsen är {most}, en tredjedel av {size}")
    for (name, build), rows in zip(jobs, found):
        things = [int(row["ritade ting"]) for row in rows]
        over = build == builds[-1] and max(things) >= most
        bad |= over
        print(f"{name + (' (före)' if build != builds[-1] else ''):40}" + "".join(f"{t:8}" for t in things) + ("   FEL: för många" if over else ""), flush=True)
    return 1 if bad else 0


def run(project, more, view, opts, quiet=False):
    args, zooms = VIEWS[view] if isinstance(view, str) else view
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
    if (many := re.search("FÖR MÅNGA TING.*", said.stdout)) and not quiet:
        print(f"{project}: {many[0]}", flush=True)
    if over := re.search("MATCHEN ÄR AVGJORD.*", said.stdout):
        print(f"{project}: {over[0]}", flush=True)
    found = re.findall("MATARE.*", said.stdout)
    if len(found) != max(1, len(zooms)):
        sys.exit(f"Ingen mätning av {' '.join(args)}:\n" + (said.stdout + said.stderr)[-2000:])
    return [{name: float(re.search(pattern, row)[1]) for name, pattern in PARTS.items()} for row in found]


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("vyer", nargs="*", help=", ".join(VIEWS) + ", utzoomat")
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
    parser.add_argument("--samtidigt", type=int, default=3, help="så många spel åt gången i utzoomat, som räknar ting och inte tid")
    opts = parser.parse_args()
    sys.stdout.reconfigure(encoding="utf-8")
    here = Path(__file__).resolve().parent.parent / "game"
    if "utzoomat" in opts.vyer:
        return far(([opts.mot.resolve()] if opts.mot else []) + [here], opts)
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
    sys.exit(main())
