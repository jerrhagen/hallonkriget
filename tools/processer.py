"""
Det som verktygen som kör spelet delar (slumpklick, langkorning, matspelet, spela): spelet stängs alltid när verktyget slutar, också
när det avbryts, och varje körning har sin egen mapp, så att flera kan gå samtidigt. Provas av processer_prov.py.
"""
import atexit
import contextlib
import ctypes
import os
import shutil
import signal
import subprocess
import sys
import tempfile
import threading
import time
from pathlib import Path

_running = []
_kept = set()
_listening = _starting = False
_interrupted = 0


def _leave(number, _=None):
    """Ett avbrott blir ett vanligt slut på programmet, så att allt som städar får göra det. Nästa avbrott stör inte städningen."""
    global _interrupted
    _interrupted = number
    if _starting:
        return
    for name in ("SIGINT", "SIGTERM", "SIGHUP"):
        if hasattr(signal, name):
            signal.signal(getattr(signal, name), signal.SIG_IGN)
    sys.exit(128 + number)


def _listen():
    global _listening
    if _listening or threading.current_thread() is not threading.main_thread():
        return
    _listening = True
    atexit.register(stop_all)
    for name in ("SIGINT", "SIGTERM", "SIGHUP"):
        # Den som kör med nohup vill att det ska gå vidare när fönstret stängs.
        if hasattr(signal, name) and not (name == "SIGHUP" and signal.getsignal(signal.SIGHUP) == signal.SIG_IGN):
            signal.signal(getattr(signal, name), _leave)


def start(command, stays=False, **more):
    """
    Startar ett program i en egen grupp, så att det går att stänga med allt det i sin tur har startat (xvfb-run startar två). Med
    stays lever det vidare när verktyget är klart. Annars stängs det, och på Linux också när någon dödar verktyget på fläcken.
    """
    global _starting
    command = [str(c) for c in command]
    if os.name != "nt":
        more["start_new_session"] = True
    if stays:
        return subprocess.Popen(command, **more)
    _listen()
    if sys.platform == "linux":
        system = ctypes.CDLL(None)
        more["preexec_fn"] = lambda: system.prctl(1, signal.SIGKILL)    # PR_SET_PDEATHSIG
    # Ett avbrott mitt i starten får vänta tills vi vet vad som ska stängas.
    _starting = True
    try:
        process = subprocess.Popen(command, **more)
        _running.append(process)
    finally:
        _starting = False
        if _interrupted:
            _leave(_interrupted)
    return process


def _send(pid, number):
    """Till hela gruppen. Säger om det fanns någon där."""
    try:
        os.killpg(pid, number)
        return True
    except (ProcessLookupError, PermissionError):
        return False


def end(pid, seconds=0, gone=lambda: None):
    """Stänger ett program och det som det har startat. Med seconds får de först så lång tid på sig att städa efter sig."""
    if os.name == "nt":
        subprocess.run(["taskkill", "/F", "/T", "/PID", str(pid)], capture_output=True)
        return
    if seconds:
        _send(pid, signal.SIGTERM)
        until = time.monotonic() + seconds
        while time.monotonic() < until:
            gone()
            if not _send(pid, 0):
                return
            time.sleep(0.02)
    _send(pid, signal.SIGKILL)


def stop(process, seconds=0):
    if process.poll() is None:
        end(process.pid, seconds, process.poll)
        process.wait()
    if process in _running:
        _running.remove(process)


def stop_all():
    for process in list(_running):
        stop(process)


def run(command, seconds, **more):
    """Som subprocess.run med texten som kom, men ingenting lever kvar om tiden tar slut eller någon avbryter."""
    with start(command, stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True, encoding="utf-8", errors="replace", **more) as process:
        try:
            out, err = process.communicate(timeout=seconds)
        finally:
            # En skärm utan bildskärm lämnar sin låsfil efter sig om den inte får stänga själv.
            stop(process, seconds=3)
    return subprocess.CompletedProcess(command, process.returncode, out, err)


@contextlib.contextmanager
def room(name, asked=None):
    """
    En mapp för den här körningen, och ingen annans. Den tas bort efteråt, utom när något gick fel (keep) eller när någon har valt den
    själv (asked).
    """
    folder = Path(asked or tempfile.mkdtemp(prefix=f"hallonkriget-{name}-")).resolve()
    try:
        yield folder
    except Exception:
        keep(folder)
        raise
    finally:
        stop_all()
        if not asked and folder not in _kept:
            shutil.rmtree(folder, ignore_errors=True)


def keep(folder):
    """Mappen ska ligga kvar: där finns loggen som säger vad som gick fel."""
    _kept.add(folder)


def answer(file):
    """Det spelet svarade, eller None medan det inte är färdigskrivet. Ett helt svar börjar med var man är och slutar med en ny rad."""
    try:
        text = Path(file).read_text(encoding="utf-8")
    except (OSError, UnicodeDecodeError):
        return None
    return text if text.endswith("\n") and text.splitlines()[0].strip() else None


def command_of(pid):
    """Vad processen kör, eller tomt om den inte finns. Numret kan ha gått vidare till någon annan, så titta innan du stänger den."""
    if Path("/proc/self").exists():
        try:
            return Path(f"/proc/{pid}/cmdline").read_bytes().replace(b"\0", b" ").decode("utf-8", errors="replace")
        except OSError:
            return ""
    ask = ["powershell", "-NoProfile", "-Command", f"(Get-CimInstance Win32_Process -Filter 'ProcessId={int(pid)}').CommandLine"] if os.name == "nt" else ["ps", "-ww", "-o", "args=", "-p", str(int(pid))]
    return subprocess.run(ask, capture_output=True, text=True, errors="replace").stdout
