"""
Bygger handboken: docs/handbok/hallonkriget-handbok.html och .pdf, av speldatan i data/ och bilderna i art/ och game/art/.

    python tools/handbok.py                      # bygg båda
    python tools/handbok.py --kontrollera        # är häftet byggt av den data som finns nu? Svarar 1 om det inte är det
    python tools/handbok.py --bilder [namn ...]  # ta om bilderna ur spelet först (kräver $GODOT, se art/handbok/skarmbilder.py)
    python tools/handbok.py --sidor mapp         # lägg dessutom varje sida som png i mappen, för granskning

Kräver dotnet, `pip install pillow resvg-py` och Chrome eller Chromium (CHROME pekar ut den om den inte hittas). Sidorna och
deras ordning står i art/handbok/hafte.py, texterna i data/handboken.json och formen i art/handbok/stil.css.
"""
from __future__ import annotations

import argparse
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
UT = ROOT / "docs" / "handbok"
HTML = UT / "hallonkriget-handbok.html"
PDF = UT / "hallonkriget-handbok.pdf"
CHROME = [os.environ.get("CHROME", ""), "/opt/pw-browsers/chromium", "google-chrome", "chromium", "chromium-browser", "chrome", "msedge",
          r"C:\Program Files\Google\Chrome\Application\chrome.exe", r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
          "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"]


def innehallet() -> tuple[str, dict]:
    """Stämpeln och innehållet ur speldatan, från sim.cli."""
    svar = subprocess.run(["dotnet", "run", "--project", str(ROOT / "sim.cli"), "-c", "Release", "--", "handbok"], capture_output=True, text=True, encoding="utf-8", cwd=ROOT)
    if svar.returncode != 0:
        sys.exit(f"sim.cli kunde inte läsa handboken:\n{svar.stdout[-2000:]}{svar.stderr[-2000:]}")
    stampel, innehall = svar.stdout.split("\n", 1)
    return stampel.strip(), json.loads(innehall)


def byggd_med() -> str:
    """Stämpeln i det häfte som ligger i docs/handbok, eller tomt."""
    if not HTML.exists():
        return ""
    with HTML.open(encoding="utf-8") as f:
        m = re.search(r'<meta name="stampel" content="(\w+)">', f.read(2000))
    return m[1] if m else ""


def aktuell() -> bool:
    return byggd_med() == innehallet()[0]


def chrome() -> str:
    for c in CHROME:
        if c and (hittad := shutil.which(c)):
            return hittad
    sys.exit("Hittar varken Chrome eller Chromium. Sätt CHROME till programmet.")


def tryck(html: Path, pdf: Path) -> None:
    with tempfile.TemporaryDirectory() as profil:
        svar = subprocess.run([chrome(), "--headless", "--no-sandbox", "--disable-gpu", "--disable-background-networking", "--disable-component-update", "--no-first-run", f"--user-data-dir={profil}", "--no-pdf-header-footer", "--virtual-time-budget=20000",
                               f"--print-to-pdf={pdf}", html.as_uri()], capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=300)
    if not pdf.exists():
        sys.exit(f"Chrome gjorde ingen PDF:\n{svar.stderr[-2000:]}")


def main() -> int:
    p = argparse.ArgumentParser(description="Bygger handboken.")
    p.add_argument("--kontrollera", action="store_true")
    p.add_argument("--bilder", nargs="*")
    p.add_argument("--sidor", type=Path)
    a = p.parse_args()
    sys.path.insert(0, str(ROOT / "art"))
    if a.bilder is not None:
        from handbok import skarmbilder
        if fel := skarmbilder.ta_om(a.bilder):
            return fel
    stampel, innehall = innehallet()
    if a.kontrollera:
        if byggd_med() == stampel:
            print("Handboken är byggd av den data som finns nu.")
            return 0
        print("Speldatan eller texterna har ändrats sedan handboken byggdes. Kör python tools/handbok.py.")
        return 1

    from handbok.hafte import Hafte
    UT.mkdir(parents=True, exist_ok=True)
    HTML.write_text(Hafte(innehall, stampel).html(), encoding="utf-8", newline="\n")
    PDF.unlink(missing_ok=True)
    tryck(HTML, PDF)
    for f in (HTML, PDF):
        print(f"{f.relative_to(ROOT)}: {f.stat().st_size / 1e6:.1f} MB")
    if a.sidor:
        a.sidor.mkdir(parents=True, exist_ok=True)
        subprocess.run(["pdftoppm", "-r", "110", "-png", str(PDF), str(a.sidor / "s")], check=True)
    return 0


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    sys.exit(main())
