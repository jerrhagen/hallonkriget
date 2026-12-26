"""
Packar upp ett färdigt paket och startar spelet i det, som den gör som just har hämtat det.

    python tools/provstart.py bygge/Hallonkriget-0.9.0-linux.tar.gz --namn=linux --ut=prov/

Samma prov på alla system, i GitHub Actions och för hand. Programmet ligger i en mapp med mellanslag och å i namnet, har en tom
användarmapp, är på svenska, och får inte veta var någon .NET är installerad. Det startar två gånger utan fönster: en match mot datorn
spolas fem minuter, och ljudet spelas in, vilket avslutar spelet. Den andra gången finns användarmappen redan.
Resultatet skrivs i prov-<namn>.json med paketets kontrollsumma, så att tools/utgava.py kan se att det är samma paket som
läggs upp. I GitHub Actions sätts utdatan "provat" till ja så fort en maskin har kört provet, hur det än gick.
"""
import argparse
import json
import os
import platform
import re
import shutil
import subprocess
import sys
import tarfile
import tempfile
import threading
import time
import zipfile
from pathlib import Path

from utgava import checksum, version

BAD = re.compile(r"SCRIPT ERROR|SHADER ERROR|Unhandled|Hittar inte speldatan|Exception", re.I)
SECONDS = 600


def unpack(package: Path, to: Path) -> Path:
    """Packar upp och svarar med programmet."""
    to.mkdir(parents=True)
    if package.name.endswith(".tar.gz"):
        with tarfile.open(package) as t:
            t.extractall(to, filter="data")
        return to / "Hallonkriget" / "Hallonkriget.x86_64"
    if "-mac" in package.name:
        # Macs eget, som ett dubbelklick: rättigheter och signatur följer med.
        subprocess.run(["ditto", "-x", "-k", str(package), str(to)], check=True)
        return to / "Hallonkriget.app" / "Contents" / "MacOS" / "Hallonkriget"
    with zipfile.ZipFile(package) as z:
        z.extractall(to)
    return to / "Hallonkriget" / "Hallonkriget.exe"


def clean_environment(user: Path) -> dict[str, str]:
    """Som på en dator utan .NET, med en ny användare."""
    env = {k: v for k, v in os.environ.items() if not k.upper().startswith(("DOTNET", "GODOT", "NUGET"))}
    path = next(k for k in env if k.upper() == "PATH")
    env[path] = os.pathsep.join(p for p in env[path].split(os.pathsep) if "dotnet" not in p.lower())
    if sys.platform == "win32":
        folders = {"APPDATA": user / "Roaming", "LOCALAPPDATA": user / "Local"}
    elif sys.platform == "darwin":
        folders = {"HOME": user}
    else:
        # På svenska, som hos en kompis. Windows och macOS läser språket någon annanstans (.github/actions/prova).
        env["LC_ALL"] = "sv_SE.UTF-8"
        folders = {"XDG_DATA_HOME": user / "data", "XDG_CONFIG_HOME": user / "config", "XDG_CACHE_HOME": user / "cache"}
    for folder in folders.values():
        folder.mkdir(parents=True, exist_ok=True)
    if sys.platform == "darwin" and (own := Path.home() / "Library/Preferences/.GlobalPreferences.plist").exists():
        # Språket som Macen står på följer med till den nya användaren.
        (user / "Library/Preferences").mkdir(parents=True)
        shutil.copy(own, user / "Library/Preferences")
    return env | {k: str(v) for k, v in folders.items()}


def play(program: Path, env: dict[str, str], runner: list[str], room: Path) -> str:
    """Startar spelet en gång. Svarar med vad som var fel, eller en tom text."""
    sound = room / "prov.wav"
    sound.unlink(missing_ok=True)
    # Wine vill ha en Windowssökväg; i övrigt är det programmets egen.
    where = f"Z:{sound}" if runner else str(sound)
    command = [*runner, str(program), "--headless", "--", "--karta=grannarna", "--spola=5", f"--ljudprov={where}", "--ljudsekunder=5"]
    # Raderna får en tid, så att det syns om ett fel kom under matchen eller när spelet stängdes. Fel skrivs genast, resten
    # kommer ofta först på slutet.
    lines: list[tuple[float, str]] = []
    began, clock = time.monotonic(), time.time()
    game = subprocess.Popen(command, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, stdin=subprocess.DEVNULL, env=env, cwd=room)

    def listen() -> None:
        for line in game.stdout:
            lines.append((time.monotonic() - began, line.decode("utf-8", errors="replace").rstrip()))

    reader = threading.Thread(target=listen, daemon=True)
    reader.start()
    try:
        code = game.wait(SECONDS)
    except subprocess.TimeoutExpired:
        game.kill()
        code = None
    ended = time.monotonic() - began
    reader.join(10)
    text = "\n".join(line for _, line in lines)
    print("\n".join(f"    {when:5.1f} {line}" for when, line in lines[-25:]))
    # Språket som spelet såg: utan svenska säger provet inget om det som bara går sönder där.
    print("    " + next((line for _, line in lines if line.startswith("Hallonkriget ")), "spelet säger inte vad det är"))
    saved = f", ljudet sparat efter {sound.stat().st_mtime - clock:.1f}" if sound.exists() else ""
    print(f"    {ended:.1f} s, kod {code}{saved}", flush=True)
    if code is None:
        return f"spelet blev inte klart på {SECONDS} sekunder"
    if code == -9 and sys.platform == "darwin":
        return "macOS stoppade programmet vid starten: signaturen duger inte"
    if bad := BAD.search(text):
        return f"spelet skrev {bad[0]}"
    if f"Hallonkriget {version()}" not in text:
        return f"spelet säger inte att det är version {version()}"
    if "Ljudprov sparat" not in text or not sound.exists():
        return "matchen kom aldrig igång"
    return "" if code == 0 else f"spelet slutade med kod {code}"


def crash_report() -> None:
    """Macs egen rapport om varför ett program dog."""
    time.sleep(5)
    reports = sorted((Path.home() / "Library/Logs/DiagnosticReports").glob("*.ips"), key=lambda p: p.stat().st_mtime)
    if reports:
        print("== Systemets felrapport\n" + reports[-1].read_text(errors="replace")[:6000])


def tell_actions(key: str, line: str) -> None:
    if key in os.environ:
        with open(os.environ[key], "a", encoding="utf-8") as f:
            f.write(line + "\n")


def main() -> int:
    sys.stdout.reconfigure(encoding="utf-8")
    parser = argparse.ArgumentParser()
    parser.add_argument("paket", type=Path)
    parser.add_argument("--namn", required=True, help="windows, linux, mac-intel eller mac-apple")
    parser.add_argument("--ut", type=Path, default=Path("prov"))
    parser.add_argument("--med", default="", help="ett program som startar spelet, till exempel wine")
    opts = parser.parse_args()
    package = opts.paket.resolve()
    tell_actions("GITHUB_OUTPUT", "provat=ja")

    system = f"{platform.platform()} {platform.machine()}"
    print(f"{package.name} på {system}")
    print(f"dotnet på datorn: {shutil.which('dotnet') or 'finns inte'}")
    room = Path(tempfile.mkdtemp(prefix="hallon "))
    problem = ""
    try:
        program = unpack(package, room / "Åsas spel")
        env = clean_environment(room / "användare")
        for time_ in ("Första starten", "Andra starten"):
            print(time_)
            problem = play(program, env, opts.med.split(), room)
            if problem:
                break
    finally:
        shutil.rmtree(room, ignore_errors=True)
    if problem and sys.platform == "darwin":
        crash_report()

    opts.ut.mkdir(parents=True, exist_ok=True)
    (opts.ut / f"prov-{opts.namn}.json").write_text(json.dumps(
        {"godkant": not problem, "problem": problem, "sha256": checksum(package), "system": system}, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    verdict = f"startar inte: {problem}" if problem else "startar"
    print(f"{package.name} {verdict}")
    tell_actions("GITHUB_STEP_SUMMARY", f"- {'❌' if problem else '✅'} `{package.name}` {verdict} ({system})")
    return 1 if problem else 0


if __name__ == "__main__":
    sys.exit(main())
