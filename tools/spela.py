"""Spelar spelet genom gränssnittet, ett steg i taget, för den som provspelar utan händer på musen.

    python tools/spela.py start [argument till spelet]     starta spelet (--meny om inget annat sägs)
    python tools/spela.py "640,300;t30" bild.png           spela en följd, vänta tills den är klar och ta en bild
    python tools/spela.py slut                             avsluta

Med --stilla i starten står matchen still mellan följderna, så att den som tänker länge inte förlorar på det. Bara bilden som
tas ritas (--rita ritar allt), så en följd går flera gånger fortare än spelet.

Stegen står i game/Scenes/Regi.cs. Spelet får en egen användarmapp (sparfiler, inställningar och kampanjens
framsteg), så att den som spelar på riktigt på samma dator inte störs. $GODOT är Godot-programmet och
$SPELA mappen för allt detta (annars en i datorns tempmapp).
"""
import os
import subprocess
import sys
import tempfile
import time
from pathlib import Path

GAME = Path(__file__).resolve().parent.parent / "game"
ROOM = Path(os.environ.get("SPELA") or Path(tempfile.gettempdir()) / "hallonkriget-spela")
ORDER, ANSWER, ALIVE = ROOM / "in.txt", ROOM / "ut.txt", ROOM / "lever.txt"


def start(args):
    ROOM.mkdir(parents=True, exist_ok=True)
    ORDER.unlink(missing_ok=True)
    ALIVE.unlink(missing_ok=True)
    home = ROOM / "anvandare"
    home.mkdir(exist_ok=True)
    env = os.environ | {"APPDATA": str(home), "XDG_DATA_HOME": str(home), "XDG_CONFIG_HOME": str(home)}
    own = [a for a in args if a.startswith("--godot=")]
    args = [a for a in args if a not in own] or ["--meny"]
    command = [os.environ["GODOT"], "--path", str(GAME), "--resolution", "1280x720", "--audio-driver", "Dummy"]
    command += [a.removeprefix("--godot=") for a in own] + ["--", f"--spela={ROOM}"] + args
    log = open(ROOM / "logg.txt", "w", encoding="utf-8")
    subprocess.Popen(command, env=env, stdout=log, stderr=log, stdin=subprocess.DEVNULL)


def play(steps, picture=None):
    ANSWER.unlink(missing_ok=True)
    if picture:
        steps += f";v12;bild:{Path(picture).resolve()}"
    draft = ROOM / "utkast.txt"
    draft.write_text(steps, encoding="utf-8")
    draft.replace(ORDER)
    for _ in range(3000):
        if not ORDER.exists():
            print(ANSWER.read_text(encoding="utf-8") if ANSWER.exists() else "")
            return
        time.sleep(0.1)
        if ALIVE.exists() and time.time() - ALIVE.stat().st_mtime > 60:
            break
    ORDER.unlink(missing_ok=True)
    sys.exit("Spelet svarar inte. Se " + str(ROOM / "logg.txt"))


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    if sys.argv[1] == "start":
        start(sys.argv[2:])
    elif sys.argv[1] == "slut":
        ORDER.write_text("slut", encoding="utf-8")
    else:
        play(*sys.argv[1:3])
