"""Spelar spelet genom gränssnittet, ett steg i taget, för den som provspelar utan händer på musen.

    python tools/spela.py start [argument till spelet]     starta spelet (--meny om inget annat sägs)
    python tools/spela.py "640,300;t30" bild.png           spela en följd, vänta tills den är klar och ta en bild
    python tools/spela.py slut                             avsluta

Med --stilla i starten står matchen still mellan följderna, så att den som tänker länge inte förlorar på det. Bara bilden som
tas ritas (--rita ritar allt), så en följd går flera gånger fortare än spelet.

Stegen står i game/Scenes/Regi.cs. Spelet får en egen användarmapp (sparfiler, inställningar och kampanjens
framsteg), så att den som spelar på riktigt på samma dator inte störs. $GODOT är Godot-programmet och
$SPELA mappen för allt detta (annars en i datorns tempmapp). Spelet lever tills det får slut, och i en mapp går ett spel i taget:
två samtidigt behöver var sin $SPELA.
"""
import os
import subprocess
import sys
import tempfile
import time
from pathlib import Path

import processer

GAME = Path(__file__).resolve().parent.parent / "game"
ROOM = Path(os.environ.get("SPELA") or Path(tempfile.gettempdir()) / "hallonkriget-spela")
ORDER, ANSWER, ALIVE, NUMBER = (ROOM / name for name in ("in.txt", "ut.txt", "lever.txt", "process.txt"))


def running():
    """Processen som spelar i mappen, eller None. Den som har fått numret efter ett spel som är slut räknas inte."""
    try:
        pid = int(NUMBER.read_text())
    except (OSError, ValueError):
        return None
    return pid if f"--spela={ROOM}" in processer.command_of(pid) else None


def start(args):
    if pid := running():
        sys.exit(f"Ett spel är redan igång i {ROOM} (process {pid}). Avsluta det med slut, eller välj en egen mapp med $SPELA.")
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
    game = processer.start(command, stays=True, env=env, stdout=log, stderr=log, stdin=subprocess.DEVNULL)
    NUMBER.write_text(str(game.pid))


def play(steps, picture=None):
    # Ett spel som någon har startat för hand med --spela har inget nummer, men det har gett ett livstecken.
    if not (running() if NUMBER.exists() else ALIVE.exists()):
        sys.exit("Spelet är inte igång. Börja med start.")
    ANSWER.unlink(missing_ok=True)
    if picture:
        steps += f";v12;bild:{Path(picture).resolve()}"
    draft = ROOM / "utkast.txt"
    draft.write_text(steps, encoding="utf-8")
    draft.replace(ORDER)
    for i in range(3000):
        if not ORDER.exists() and (said := processer.answer(ANSWER)):
            print(said)
            return
        time.sleep(0.1)
        if i % 50 == 49 and NUMBER.exists() and not running():
            ORDER.unlink(missing_ok=True)
            sys.exit("Spelet är slut. Se " + str(ROOM / "logg.txt"))
        if ALIVE.exists() and time.time() - ALIVE.stat().st_mtime > 60:
            break
    ORDER.unlink(missing_ok=True)
    sys.exit("Spelet svarar inte. Se " + str(ROOM / "logg.txt"))


def end(seconds=15):
    """Ber spelet sluta. Ett som inte hör på, för att det har hängt sig eller är mitt i en lång följd, stängs."""
    pid = running()
    if pid or ALIVE.exists() and not NUMBER.exists():
        ORDER.write_text("slut", encoding="utf-8")
    until = time.monotonic() + seconds
    while pid and running():
        if time.monotonic() > until:
            processer.end(pid)
            break
        time.sleep(0.1)
    if pid:
        ORDER.unlink(missing_ok=True)
    NUMBER.unlink(missing_ok=True)
    ALIVE.unlink(missing_ok=True)


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    if sys.argv[1] == "start":
        start(sys.argv[2:])
    elif sys.argv[1] == "slut":
        end()
    else:
        play(*sys.argv[1:3])
