"""Kör ett spel länge och mäter om minnet växer, och om något blir kvar när man byter match.

    python tools/langkorning.py                       dator mot dator i 90 minuter speltid, mätt var tionde minut
    python tools/langkorning.py --fro 71 --minuter 140 --med --svarighet=normal --bara-bodarna   en viss match, längre
    python tools/langkorning.py --byten 20            startar och lämnar en match tjugo gånger från huvudmenyn

Spelet körs utan fönster (--fonster visar det, och mäter då också bilderna i grafikkortet). Kräver $GODOT.
"""
import argparse
import re
import sys

import processer
from slumpklick import Game


def measure(opts, folder):
    def show(game, label):
        answer = game.play(["matt"])
        if answer is None:
            processer.keep(folder)
            sys.exit("Spelet avslutades. Se " + str(game.log))
        print(f"{label}: {re.search('Mätning: (.*)', answer)[1]}", flush=True)
        return int(re.search(r"losa (\d+)", answer)[1])

    if opts.byten:
        game = Game(folder, ["--meny"], opts.fonster)
        before = show(game, "menyn")
        for i in range(opts.byten):
            # Nytt spel, Hallonbacken, Snabbstart, Starta, förbi öppningen vid snåret, tio sekunder, menyn, Till huvudmenyn.
            answer = game.play(["143,199", "v10", "590,265", "658,447", "v5", "995,630", "v30", "Escape", "v30", "t10", "Escape", "v5"])
            if "menyn" not in answer.splitlines()[0]:
                print("  matchen kom inte igång: " + answer.splitlines()[0])
            show(game, f"match {i + 1}")
            answer = game.play(["784,456", "v60"])
            if "I huvudmenyn" not in answer:
                print("  matchen lämnades inte: " + answer.splitlines()[0])
            after = show(game, f"menyn {i + 1}")
        # En nod som skapas men aldrig läggs in i trädet städas inte bort med matchen.
        if after > before:
            print(f"{after - before} NODER BLEV KVAR efter {opts.byten} matcher. Node.PrintOrphanNodes() säger vilka.")
    else:
        game = Game(folder, ["--dator", f"--karta={opts.karta}", f"--fro={opts.fro}", *(opts.med or ["--svarighet=svar"])], opts.fonster)
        for minute in range(0, opts.minuter + 1, 10):
            show(game, f"minut {minute}")
            answer = game.play(["fart:2", "t600"], seconds=1200)
            if answer is not None and ", slutet" in answer.splitlines()[0]:
                show(game, "slutet")
                break
    game.close()
    if wrong := game.errors()[0]:
        processer.keep(folder)
    print(f"{len(wrong)} fel i loggen" + (f", {game.log}" if wrong else ""))


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--karta", default="hallonbacken")
    parser.add_argument("--minuter", type=int, default=90)
    parser.add_argument("--fro", type=int, default=1958_07_14, help="alla matcher räcker inte lika länge")
    parser.add_argument("--byten", type=int, default=0)
    parser.add_argument("--fonster", action="store_true")
    parser.add_argument("--med", nargs=argparse.REMAINDER, default=[], help="resten går till spelet som det är")
    opts = parser.parse_args()
    sys.stdout.reconfigure(encoding="utf-8")
    with processer.room("langkorning") as folder:
        measure(opts, folder)


if __name__ == "__main__":
    main()
