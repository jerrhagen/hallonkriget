"""
Versionen, ändringarna och det som läggs upp när spelet ges ut.

    python tools/utgava.py version                      # versionen, config/version i game/project.godot
    python tools/utgava.py kontrollera [v0.9.0]         # går det att göra en utgåva? Stämmer taggen med versionen?
    python tools/utgava.py prov prov/                   # vilka system har programmen startat på?
    python tools/utgava.py samla paket/ prov/ ut/       # filerna, kontrollsummorna och texten till utgåvan
    python tools/utgava.py samla paket/ prov/ ut/ utan-android   # bara till datorerna

"samla" vägrar om något paket saknas, om det inte är startat på sitt system eller om det är ett annat än det som startades
(prov-*.json skrivs av tools/provstart.py). Mac med Apple-processor får saknas, för GitHub har inte alltid en ledig, men då
står det i texten. Apk:n till Android ska vara med om ingen säger nej. Är den inte provad i emulatorn och signerad med den
fasta nyckeln följer den inte med, och då säger texten överst att utkastet inte ska ges ut. Hela gången står i
docs/utgavor.md, och flödet i .github/workflows/utgava.yml.
"""
from __future__ import annotations

import hashlib
import json
import re
import shutil
import sys
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
REPO = "https://github.com/jerrhagen/hallonkriget"

# (det som står i filnamnet, för vem det är)
PACKAGES = (("windows.zip", "Windows"), ("mac.zip", "Mac"), ("linux.tar.gz", "Linux och Steam Deck"))
# (provets namn, paketet, vad det säger, måste det finnas?)
PROOFS = (("windows", "windows.zip", "Windows", True), ("mac-intel", "mac.zip", "Mac med Intel-processor", True),
          ("mac-apple", "mac.zip", "Mac med Apple-processor", False), ("linux", "linux.tar.gz", "Linux", True))
# Android för sig. Certifikatet är den fasta nyckelns (docs/utgavor.md): med en annan går nästa version inte att lägga in ovanpå.
APK = "android.apk"
APK_KEY = "EC:0B:82:BC:FA:B1:DF:72:5F:93:C8:1C:40:88:16:65:21:45:D4:E5:FE:55:AA:1A:62:EA:BE:A5:EA:C9:A5:22"


class Refused(Exception):
    """Utgåvan går inte att göra, och varför."""


def version(root: Path = ROOT) -> str:
    found = re.search(r'^config/version="(\d+\.\d+\.\d+)"\s*$', (root / "game/project.godot").read_text(encoding="utf-8"), re.M)
    if not found:
        raise Refused("config/version i game/project.godot ska vara tre tal, som 0.9.0")
    return found[1]


def changes(of: str, root: Path = ROOT) -> str:
    """Avsnittet om versionen i CHANGELOG.md, utan rubriken."""
    found = re.search(rf"^## {re.escape(of)}\s*?\n(.*?)(?=^## |\Z)", (root / "CHANGELOG.md").read_text(encoding="utf-8"), re.M | re.S)
    if not found or not found[1].strip():
        raise Refused(f"CHANGELOG.md säger ingenting om {of}. Skriv vad som är nytt under rubriken ## {of}")
    return found[1].strip()


def verify(tag: str = "", root: Path = ROOT) -> str:
    now = version(root)
    if tag and tag != f"v{now}":
        raise Refused(f"Taggen är {tag} men versionen i game/project.godot är {now}. De ska vara lika")
    changes(now, root)
    return now


def checksum(path: Path) -> str:
    total = hashlib.sha256()
    with open(path, "rb") as f:
        while part := f.read(1 << 20):
            total.update(part)
    return total.hexdigest()


def judge(proofs: Path, now: str, sums: dict[str, str] | None = None) -> tuple[list[str], list[str]]:
    """Systemen som programmen har startat på, och de som ingen har kunnat prova. Med kontrollsummor ska det vara samma filer."""
    started, untried = [], []
    for name, ending, system, required in PROOFS:
        file, package = proofs / f"prov-{name}.json", f"Hallonkriget-{now}-{ending}"
        if not file.is_file():
            if required:
                raise Refused(f"{package} är inte startat på {system}")
            untried.append(system)
            continue
        proof = json.loads(file.read_text(encoding="utf-8"))
        if not proof["godkant"]:
            raise Refused(f"{package} duger inte på {system}: {proof['problem']}")
        if sums and proof["sha256"] != sums[ending]:
            raise Refused(f"{package} är inte samma fil som den som startades på {system}")
        started.append(system)
    return started, untried


def tablet(packages: Path, proofs: Path, now: str) -> str:
    """Varför apk:n inte får följa med i utgåvan, eller en tom text. Beviset skrivs av tools/surfplatta_prov.py."""
    package, file = packages / f"Hallonkriget-{now}-{APK}", proofs / "prov-android.json"
    if not package.is_file():
        return "det finns ingen apk"
    if not file.is_file():
        return "den är inte provad i emulatorn"
    proof = json.loads(file.read_text(encoding="utf-8"))
    if not proof["godkant"]:
        return f"provet i emulatorn föll: {proof['problem']}"
    if proof["sha256"] != checksum(package):
        return "den är inte samma fil som den som provades"
    if proof["nyckel"] != APK_KEY:
        return "den är inte signerad med den fasta nyckeln"
    return ""


def handbook(now: str, out: Path, root: Path) -> list[Path]:
    """Handboken, om den finns: en pdf som den är, annars hela mappen som en zip."""
    folder = root / "docs/handbok"
    files = sorted(p for p in folder.rglob("*") if p.is_file()) if folder.is_dir() else []
    if not files:
        return []
    pdfs = [p for p in files if p.suffix == ".pdf"]
    if len(pdfs) == 1:
        return [Path(shutil.copyfile(pdfs[0], out / f"Hallonkriget-{now}-handbok.pdf"))]
    packed = out / f"Hallonkriget-{now}-handbok.zip"
    with zipfile.ZipFile(packed, "w", zipfile.ZIP_DEFLATED) as z:
        for path in files:
            z.write(path, Path("Handbok") / path.relative_to(folder))
    return [packed]


def gather(packages: Path, proofs: Path, out: Path, root: Path = ROOT, android: bool = True) -> Path:
    """Lägger allt som hör till utgåvan i out/filer, och texten i out/text.md. Utan android nämns apk:n inte alls."""
    now = verify(root=root)
    names = {ending: f"Hallonkriget-{now}-{ending}" for ending, _ in PACKAGES}
    missing = [name for name in names.values() if not (packages / name).is_file()]
    if missing:
        raise Refused("De här paketen saknas: " + ", ".join(missing))
    sums = {ending: checksum(packages / name) for ending, name in names.items()}

    started, untried = judge(proofs, now, sums)
    why = tablet(packages, proofs, now) if android else ""
    if android and not why:
        names[APK] = f"Hallonkriget-{now}-{APK}"

    files = out / "filer"
    if out.exists():
        shutil.rmtree(out)
    files.mkdir(parents=True)
    for name in names.values():
        shutil.copyfile(packages / name, files / name)
    extra = handbook(now, files, root)
    sums_file = files / "kontrollsummor.txt"
    sums_file.write_text("".join(f"{checksum(p)}  {p.name}\n" for p in sorted(files.iterdir())), encoding="utf-8", newline="\n")

    link = lambda name: f"[{name}]({REPO}/releases/download/v{now}/{name})"
    text = ["Gårdsbyggarstrategi i realtid, på en småländsk bondgård 1958. Gratis.", ""]
    if why:
        text = [f"**Ge inte ut det här utkastet: Android fattas.** Skälet: {why}. Vad man gör står i docs/utgavor.md, Surfplattan.", "", *text]
    text += [f"- **{who}:** {link(names[ending])}" for ending, who in PACKAGES]
    if APK in names:
        text += [f"- **Android, surfplatta och telefon:** {link(names[APK])}"]
    text += [f"- **Handboken:** {link(p.name)}" for p in extra]
    text += ["", f"Första gången: läs [hur man installerar och startar]({REPO}/blob/main/docs/installera.md). {'Windows, Mac och Android' if APK in names else 'Windows och Mac'} varnar för "
             "program som de inte känner till, och där står vad man klickar på.",
             "", "Har du en äldre version: packa upp den här och släng den gamla mappen. "
             + ("På Android lägger den nya sig ovanpå den gamla. " if APK in names else "") + "Sparade spel, kampanjen och inställningarna ligger kvar.",
             "", "## Nytt", "", changes(now, root), "", "---", "",
             f"Programmen är startade och provspelade av en dator på {_and(started)}."
             + (f" Inte på {_and(untried)}: ingen sådan maskin var ledig." if untried else "")
             + (" Android är provspelat av en dator på en låtsad platta." if APK in names else ""),
             "", "Kontrollsummorna (SHA-256) står i `kontrollsummor.txt`."]
    (out / "text.md").write_text("\n".join(text) + "\n", encoding="utf-8", newline="\n")
    return out


def _and(words: list[str]) -> str:
    return " och ".join([", ".join(words[:-1]), words[-1]] if len(words) > 1 else words)


def main() -> int:
    sys.stdout.reconfigure(encoding="utf-8")
    command, *rest = sys.argv[1:] or ["version"]
    try:
        if command == "version":
            print(version())
        elif command == "kontrollera":
            print(f"Version {verify(*rest)} går att ge ut")
        elif command == "prov":
            started, untried = judge(Path(*rest), version())
            print(f"Startar på {_and(started)}")
            if untried:
                print(f"::warning::Inte provat på {_and(untried)}: ingen sådan maskin var ledig. Kör om de jobben, eller prova på en egen")
        elif command == "samla":
            out = gather(*map(Path, rest[:3]), android=rest[3:] != ["utan-android"])
            print((out / "text.md").read_text(encoding="utf-8"))
        else:
            print(__doc__)
            return 2
    except Refused as why:
        # Raden med ::error:: visas överst på körningens sida i GitHub Actions.
        print(f"::error::{why}")
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
