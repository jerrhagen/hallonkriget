"""
Bygger webbsidan (jerrhagen.github.io/hallonkriget) ur webb/ till en mapp som går att lägga ut.

    python3 webb/bygg.py ut/                     # som den är nu, med den senaste utgåvan på GitHub
    python3 webb/bygg.py ut/ --visa              # och öppnar den på http://localhost:8000
    python3 webb/bygg.py ut/ --svar svar.json    # en låtsad utgåva: en fil eller adress som svarar som GitHubs releases/latest
    python3 webb/bygg.py ut/ --film film.mp4     # med en annan film än FILM
    python3 webb/bygg.py ut/ --andringar a.md    # med en annan lista över ändringar än CHANGELOG.md

All text står i index.html. Här fylls det i som ändras: versionen, länkarna och filernas storlek. En bit mellan <!--om x--> och
<!--slut--> är med när x är sant: utgåva, android (utgåvan har en apk) och nyheter (CHANGELOG.md har den utgivna versionen),
eller motsatsen, som "ingen utgåva".

Det nya i varje version kommer ur CHANGELOG.md: den utgivna versionen och de äldre. Det som bara är skrivet än syns inte.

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
from pathlib import Path

HAR = Path(__file__).resolve().parent
ROOT = HAR.parent
sys.path.insert(0, str(ROOT / "tools"))
from utgava import PACKAGES, REPO  # noqa: E402

SIDAN = "https://jerrhagen.github.io/hallonkriget/"
SENASTE = REPO.replace("https://github.com/", "https://api.github.com/repos/") + "/releases/latest"
HANDBOKEN = ROOT / "docs/handbok/hallonkriget-handbok.pdf"
TYPSNITT = ROOT / "art/handbok/typsnitt"

FILM = ROOT / "docs/trailer/utkast.mp4"
ANDRINGAR = ROOT / "CHANGELOG.md"

# Det som står i sidans text, och hur filens namn slutar.
SYSTEM = {ending.split(".")[0]: "-" + ending for ending, _ in PACKAGES}
APK = "-android.apk"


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
    """Det som sidan säger om en utgåva: version, länkar och storlekar."""
    ut = {"version": svar["tag_name"].removeprefix("v")}
    for system, slut in {**SYSTEM, "android": APK}.items():
        filer = [f for f in svar["assets"] if f["name"].endswith(slut)]
        if not filer and slut == APK:
            continue
        if len(filer) != 1:
            raise Stopp(f"Utgåvan {svar['tag_name']} har {len(filer)} filer som slutar på {slut}, och det ska vara en")
        ut[f"{system}.adress"], ut[f"{system}.storlek"] = filer[0]["browser_download_url"], storlek(filer[0]["size"])
    for namn, adress in ut.items():
        if namn.endswith(".adress") and not adress.startswith(REPO + "/releases/"):
            raise Stopp(f"{adress} hör inte till {REPO}")
    return ut


class Html(str):
    """Färdig html, som fyll skriver in som den är."""


def textrad(text: str) -> str:
    """En rad ur CHANGELOG.md som html: fetstil, kursiv, kod och länkar. En länk till GitHub eller in i repot blir bara sin
    text, för den som läser nyheterna ska inte hamna bland koden."""
    ut = []
    for i, del_ in enumerate(re.split(r"`([^`]+)`", text)):
        del_ = html.escape(del_)
        if i % 2:
            ut.append(f"<code>{del_}</code>")
            continue
        del_ = re.sub(r"\[([^\]]+)\]\((https?://(?!(?:[\w.-]+\.)?github\.com\b)[^\s)]+)\)", r'<a href="\2">\1</a>', del_, flags=re.I)
        del_ = re.sub(r"\[([^\]]+)\]\([^\s)]+\)", r"\1", del_)
        ut.append(del_)
    rad = "".join(ut)     # fetstilen sist: den kan ha kod eller en länk i sig
    rad = re.sub(r"\*\*(?=\S)(.+?)(?<=\S)\*\*", r"<b>\1</b>", rad)
    return re.sub(r"(?<![\w*])\*(?=[^\s*])(.+?)(?<=[^\s*])\*(?![\w*])", r"<i>\1</i>", rad)


def avsnitt(text: str) -> str:
    """En versions text som html: stycken, listor och underrubriker. En rad som inte börjar något nytt hör till den förra."""
    block: list[list[str]] = []
    nytt = True
    for rad in text.splitlines():
        if not rad.strip():
            nytt = True
        elif marke := re.match(r"\s*([-*]|#{3,})\s+(.*)", rad):
            block.append(["li" if marke[1] in "-*" else "h3", marke[2].strip()])
            nytt = marke[1] not in "-*"
        elif nytt:
            block.append(["p", rad.strip()])
            nytt = False
        else:
            block[-1][1] += " " + rad.strip()
    ut = "\n".join(f"<{slag}>{textrad(rad)}</{slag}>" for slag, rad in block)
    return re.sub(r"<li>.*</li>(?:\n<li>.*</li>)*", lambda m: f"<ul>\n{m[0]}\n</ul>", ut)


def nyheter(andringar: str, version: str) -> tuple[Html, list[str]]:
    """Listan för den utgivna versionen, och de äldre under den, var och en hopfälld. Ofta har CHANGELOG.md redan en
    rubrik för nästa version: den är inte med. Står den utgivna inte där blir det ingen lista alls."""
    def tal(v: str) -> tuple[int, ...]:
        return tuple(int(n) for n in v.split("."))

    delar = re.split(r"^## +(.+?)\s*$", andringar, flags=re.M)[1:]
    alla = {v: t for v, t in zip(delar[::2], delar[1::2]) if re.fullmatch(r"\d+(\.\d+)+", v) and t.strip()}
    if version not in alla:
        return Html(), []
    med = sorted((v for v in alla if tal(v) <= tal(version)), key=tal, reverse=True)
    return Html("\n".join([avsnitt(alla[version])] + [
        f"<details>\n<summary>Version {v}</summary>\n{avsnitt(alla[v])}\n</details>" for v in med[1:]])), med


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
    return re.sub(r"\{([a-z.]+)\}", lambda m: ord[m[1]] if isinstance(ord[m[1]], Html) else html.escape(ord[m[1]]), "".join(ut))


def bygg(ut: Path, svar: str, film: Path, andringar: Path) -> str:
    utgava = senaste(svar)
    ord = {"sidan": SIDAN, "repo": REPO}
    med: list[str] = []
    if utgava:
        ord |= utgavan(utgava)
        if not andringar.is_file():     # annars blir listan borta på riktigt bara för att flödet inte hämtade filen
            raise Stopp(f"{andringar} finns inte, och det nya i versionen står där")
        ord["nyheter"], med = nyheter(andringar.read_text(encoding="utf-8"), ord["version"])
    sant = {"utgåva": bool(utgava), "android": "android.adress" in ord, "nyheter": bool(med)}
    sida = fyll((HAR / "index.html").read_text(encoding="utf-8"), sant, ord)

    if ut.exists():
        if any(ut.iterdir()) and not (ut / "sida.js").is_file():
            raise Stopp(f"{ut} är inte tom och inte en byggd sida")
        shutil.rmtree(ut)
    shutil.copytree(HAR / "bilder", ut / "bilder")
    shutil.copytree(TYPSNITT, ut / "typsnitt", ignore=lambda _, filer: [f for f in filer if "alegreya" not in f.lower()])
    for fil in (HAR / "stil.css", HAR / "sida.js", HANDBOKEN):
        shutil.copy(fil, ut)
    shutil.copy(film, ut / "filmen.mp4")
    (ut / "index.html").write_text(sida, encoding="utf-8", newline="\n")
    if not utgava:
        return "Ingen utgåva"
    return (f"Utgåvan {ord['version']}" + (" med" if "android.adress" in ord else " utan") + " Android, "
            + (f"nyheterna i {', '.join(med)}" if med else "inga nyheter: versionen står inte i CHANGELOG.md"))


def main() -> int:
    sys.stdout.reconfigure(encoding="utf-8")
    val = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    val.add_argument("ut", type=Path)
    val.add_argument("--svar", default=SENASTE)
    val.add_argument("--film", type=Path, default=FILM)
    val.add_argument("--andringar", type=Path, default=ANDRINGAR)
    val.add_argument("--visa", action="store_true")
    v = val.parse_args()
    try:
        print(f"{bygg(v.ut, v.svar, v.film, v.andringar)}: {v.ut}")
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
