"""
Hur bilderna packas i spelet. De stora målade bilderna får WebP med hög kvalitet, och allt annat är förlustfritt.

    python tools/bildformat.py                 # ställer in .import-filerna; importera sedan (se CLAUDE.md)
    python tools/bildformat.py --kontrollera   # säger vilka som är fel, och slutar med 1 om någon är det

Husen, marken och de stora bilderna i menyerna var 85 av spelets 143 MB bilder. Kvalitet 95 gör dem mindre än hälften så stora,
och skillnaden är i snitt under en nivå av 255 där de är som störst på skärmen. Det här ska vara förlustfritt:

- figurerna, djuren, varorna och ikonerna: små bilder med tunna streck, som man tittar på nära
- husens rörliga delar: de ligger ovanpå husets egen bild
- _tid: när varje bildpunkt blir klar under ett bygge. Det är siffror och inte en bild
- mark_brus: samma siffror räknas i C# av MarkField

exportera.py kör kontrollen, så att en ny bild inte råkar göra spelet större.
"""
import re
import sys
from pathlib import Path

ART = Path(__file__).resolve().parent.parent / "game" / "art"
QUALITY = 0.95
PAINTED = [
    r"buildings/(?!.*_(tid|delar|vingar)\.png$).*\.png$",
    r"platser/(?!.*_delar\.png$)(?!vimpel).*\.png$",
    r"terrain/mark_(?!brus).*@2x\.png$",
    r"ui/(slutscen_(kvall|dag|mur|holger|algot|holger_haller|algot_haller|folk_s|folk_t|djur)|kartbord_karta|dagbok)\.png$",
]


def is_painted(picture: str) -> bool:
    return any(re.match(p, picture) for p in PAINTED)


def wanted(text: str, picture: str) -> str:
    if is_painted(picture):
        text = re.sub(r"^compress/lossy_quality=.*$", f"compress/lossy_quality={QUALITY}", text, flags=re.M)
    return re.sub(r"^compress/mode=.*$", f"compress/mode={1 if is_painted(picture) else 0}", text, flags=re.M)


def wrong() -> list[tuple[Path, str, str]]:
    """Filerna som inte är som de ska: filen, bildens namn och hur den ska se ut."""
    found = []
    for file in sorted(ART.rglob("*.png.import")):
        picture = file.relative_to(ART).as_posix().removesuffix(".import")
        text = file.read_text(encoding="utf-8")
        if (right := wanted(text, picture)) != text:
            found.append((file, picture, right))
    return found


def main():
    found = wrong()
    if "--kontrollera" in sys.argv:
        for _, picture, _ in found:
            print(f"Fel format: {picture}")
        sys.exit(1 if found else 0)
    for file, _, right in found:
        file.write_text(right, encoding="utf-8", newline="\n")
    print(f"{len(found)} bilder ställda om")


if __name__ == "__main__":
    main()
