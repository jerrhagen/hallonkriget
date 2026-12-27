"""
Bygger webbsidan (jerrhagen.github.io/hallonkriget) ur webb/ till en mapp som går att lägga ut.

    python3 webb/bygg.py ut/                     # som den är nu, med den senaste utgåvan på GitHub
    python3 webb/bygg.py ut/ --visa              # och öppnar den på http://localhost:8000
    python3 webb/bygg.py ut/ --svar svar.json    # en låtsad utgåva: en fil eller adress som svarar som GitHubs releases/latest
    python3 webb/bygg.py ut/ --film film.mp4     # med en annan film än FILM

All text står i index.html. Här fylls det i som ändras: versionen, länkarna och storlekarna. En bit mellan <!--om x--> och
<!--slut--> är med när x är sant: utgåva, android (utgåvan har en apk) och film, eller motsatsen, som "ingen utgåva".

Handboken, typsnitten och filmen kopieras från sina platser i repot, så att de bara finns på ett ställe. I GitHub Actions
körs det av .github/workflows/webbsidan.yml. Kräver bara Python.
"""
from __future__ import annotations

import argparse
import functools
import html
import http.server
import json
import os
import re
import shutil
import sys
import urllib.error
import urllib.request
from datetime import date
from pathlib import Path

HAR = Path(__file__).resolve().parent
ROOT = HAR.parent
sys.path.insert(0, str(ROOT / "tools"))
from utgava import PACKAGES, REPO  # noqa: E402

SIDAN = "https://jerrhagen.github.io/hallonkriget/"
SENASTE = REPO.replace("https://github.com/", "https://api.github.com/repos/") + "/releases/latest"
HANDBOKEN = ROOT / "docs/handbok/hallonkriget-handbok.pdf"
TYPSNITT = ROOT / "art/handbok/typsnitt"

# Filmen, och hur lång den är. None tills den är färdig: då visar sidan en bild ur spelet i stället. När den är klar:
# FILM = (ROOT / "docs/trailer/utkast.mp4", "2 minuter och 50 sekunder")
FILM: tuple[Path, str] | None = None

# Det som står i sidans text, och hur filens namn slutar.
SYSTEM = {ending.split(".")[0]: "-" + ending for ending, _ in PACKAGES}
APK = "-android.apk"
MANADER = "januari februari mars april maj juni juli augusti september oktober november december".split()


class Stopp(Exception):
    """Sidan går inte att bygga, och varför. Den som redan ligger ute är kvar."""


def senaste(svar: str) -> dict | None:
    """Den senaste publicerade utgåvan, eller None när det inte finns någon. Andra fel stoppar bygget: annars skulle
    sidan säga att spelet inte finns bara för att GitHub inte svarade."""
    if not svar.startswith("http"):
        return json.loads(Path(svar).read_text(encoding="utf-8"))
    fraga = urllib.request.Request(svar, headers={"Accept": "application/vnd.github+json", "User-Agent": "hallonkriget-webbsidan"})
    if (nyckel := os.environ.get("GH_TOKEN")) and svar.startswith("https://api.github.com/"):
        fraga.add_header("Authorization", f"Bearer {nyckel}")
    try:
        with urllib.request.urlopen(fraga, timeout=30) as s:
            return json.load(s)
    except urllib.error.HTTPError as fel:
        if fel.code == 404:
            return None
        raise Stopp(f"GitHub svarade {fel.code} på frågan om den senaste utgåvan") from fel
    except OSError as fel:
        raise Stopp(f"GitHub svarade inte på frågan om den senaste utgåvan: {fel}") from fel


def storlek(antal: int) -> str:
    return f"{max(1, round(antal / 1_000_000))} MB"


def utgavan(svar: dict) -> dict[str, str]:
    """Det som sidan säger om en utgåva: version, datum, länkar och storlekar."""
    dag = date.fromisoformat(svar["published_at"][:10])
    ut = {"version": svar["tag_name"].removeprefix("v"), "datum": f"{dag.day} {MANADER[dag.month - 1]} {dag.year}", "nytt": svar["html_url"]}
    for system, slut in {**SYSTEM, "android": APK}.items():
        filer = [f for f in svar["assets"] if f["name"].endswith(slut)]
        if not filer and slut == APK:
            continue
        if len(filer) != 1:
            raise Stopp(f"Utgåvan {svar['tag_name']} har {len(filer)} filer som slutar på {slut}, och det ska vara en")
        ut[f"{system}.adress"], ut[f"{system}.storlek"] = filer[0]["browser_download_url"], storlek(filer[0]["size"])
    for namn, adress in ut.items():
        if (namn.endswith(".adress") or namn == "nytt") and not adress.startswith(REPO + "/releases/"):
            raise Stopp(f"{adress} hör inte till {REPO}")
    return ut


def fyll(mall: str, sant: dict[str, bool], ord: dict[str, str]) -> str:
    """Tar bort bitarna som inte gäller och skriver in orden. En bit får ligga i en annan."""
    ut, lagen = [], [True]
    for del_ in re.split(r"([ \t]*<!--(?:om [^>]+?|slut)-->\n?)", mall):
        if marke := re.fullmatch(r"\s*<!--om (ingen )?(.+?)-->\n?", del_):
            lagen.append(lagen[-1] and sant[marke[2]] != bool(marke[1]))
        elif re.fullmatch(r"\s*<!--slut-->\n?", del_):
            lagen.pop()
        elif lagen[-1]:
            ut.append(del_)
    if len(lagen) != 1:
        raise Stopp("index.html har olika många <!--om--> och <!--slut-->")
    return re.sub(r"\{([a-z.]+)\}", lambda m: html.escape(ord[m[1]]), "".join(ut))


def bygg(ut: Path, svar: str, film: tuple[Path, str] | None) -> str:
    utgava = senaste(svar)
    ord = {"sidan": SIDAN, "repo": REPO, "handboken.storlek": storlek(HANDBOKEN.stat().st_size)}
    if utgava:
        ord |= utgavan(utgava)
    if film:
        ord |= {"film.langd": film[1], "film.storlek": storlek(film[0].stat().st_size)}
    sida = fyll((HAR / "index.html").read_text(encoding="utf-8"), {"utgåva": bool(utgava), "android": "android.adress" in ord, "film": bool(film)}, ord)

    if ut.exists():
        if any(ut.iterdir()) and not (ut / "sida.js").is_file():
            raise Stopp(f"{ut} är inte tom och inte en byggd sida")
        shutil.rmtree(ut)
    shutil.copytree(HAR / "bilder", ut / "bilder")
    shutil.copytree(TYPSNITT, ut / "typsnitt", ignore=lambda _, filer: [f for f in filer if "alegreya" not in f.lower()])
    for fil in (HAR / "stil.css", HAR / "sida.js", HANDBOKEN):
        shutil.copy(fil, ut)
    if film:
        shutil.copy(film[0], ut / "filmen.mp4")
    (ut / "index.html").write_text(sida, encoding="utf-8", newline="\n")
    return (f"Utgåvan {ord['version']}" + (" med" if "android.adress" in ord else " utan") + " Android" if utgava else "Ingen utgåva") + (", med filmen" if film else ", utan film")


def main() -> int:
    sys.stdout.reconfigure(encoding="utf-8")
    val = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    val.add_argument("ut", type=Path)
    val.add_argument("--svar", default=SENASTE)
    val.add_argument("--film", type=Path)
    val.add_argument("--langd", default=FILM[1] if FILM else "några minuter")
    val.add_argument("--visa", action="store_true")
    v = val.parse_args()
    try:
        print(f"{bygg(v.ut, v.svar, (v.film, v.langd) if v.film else FILM)}: {v.ut}")
    except Stopp as varfor:
        # Raden med ::error:: visas överst på körningens sida i GitHub Actions.
        print(f"::error::{varfor}")
        return 1
    if v.visa:
        print("Öppna http://localhost:8000 (Ctrl+C avslutar)")
        http.server.ThreadingHTTPServer(("127.0.0.1", 8000), functools.partial(http.server.SimpleHTTPRequestHandler, directory=v.ut)).serve_forever()
    return 0


if __name__ == "__main__":
    sys.exit(main())
