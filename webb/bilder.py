"""
Gör om webbsidans bilder ur spelet. Behövs bara när spelet har fått ett nytt utseende: bilderna ligger incheckade i
webb/bilder/, så att sidan går att bygga utan Godot.

    python3 webb/bilder.py                 # alla
    python3 webb/bilder.py kvallen topp    # bara de som heter så
    python3 webb/bilder.py filmen          # bilden som ligger över filmen, efter att filmen har gjorts om

Kräver pillow, för filmens bild också imageio_ffmpeg, och för skärmbilderna $GODOT och på en dator utan skärm xvfb-run. En
skärmbild är en scen, dess argument och en ruta att klippa ut, räknad i gränssnittets enheter (fönstret är 1280 × 720).
Striden är en match utan platserna, för där möts de vid snåret. Alla tas med --utan-gomt: det gömda ska besökaren hitta
själv (docs/gomt.md).
"""
from __future__ import annotations

import io
import os
import shutil
import subprocess
import sys
import tempfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

from PIL import Image, ImageChops, ImageFilter

from bygg import FILM

HAR = Path(__file__).resolve().parent
UT = HAR / "bilder"
SPELET = HAR.parent / "game"
MATERIAL = SPELET / "art" / "ui"
SKALA = 2
BREDD = 1280
PAPPER = "#fbf5e6"          # Style.PaperLight
# Rutan ur filmen som ligger över den tills någon startar: sekunden, och vad av den som är med. Algot och Holger vid snåret,
# utan skylt. Till vänster om dem står en tårta som hör till det gömda, så den är bortskuren.
FILMRUTAN = (38.23, (58, 30, 1274, 714))

# namn: (scen, argument, (x0, y0, x1, y1))
SKARMBILDER = {
    "bygga": ("Gard", "--karta=grannarna --platser --dator --spola=28 --zoom=0.62 --flik=bygg --timme=dag", (0, 0, 1280, 720)),
    "kvallen": ("Vyprov", "--platser --spola=42 --vyer=13,27,0.9 --timme=21.5 --regn=0", (158, 50, 1230, 653)),
    "storgarden": ("Vyprov", "--platser --spola=42 --vyer=83,27,0.6 --timme=dag", (64, 0, 1280, 684)),
    "dansbanan": ("Stridsprov", "--visa=platser_hissar --glest --tick=260 --zoom=1.7 --flytta=0.2,0 --timme=20.5 --regn=0", (0, 0, 1280, 720)),
    "striden": ("Vyprov", "--spola=40 --strid=16 --vyer=0,0,1.2 --timme=dag", (40, 60, 840, 510)),
    "mangeln": ("Stridsprov", "--visa=platser_regler --egenskap=vedslungan --fran=5,5 --glest --tick=156 --zoom=1.8 --flytta=0.5,5.5 --timme=dag", (0, 0, 1280, 720)),
}


def skarmbild(namn: str) -> str:
    scen, argument, ruta = SKARMBILDER[namn]
    with tempfile.TemporaryDirectory() as mapp:
        fil = Path(mapp) / "bild.png"
        bredd, hojd = 1280 * SKALA, 720 * SKALA
        kommando = [os.environ["GODOT"], "--path", str(SPELET), "--rendering-driver", "opengl3", "--audio-driver", "Dummy", "--resolution", f"{bredd}x{hojd}"]
        if scen != "Gard":
            kommando.append(f"res://Scenes/{scen}.tscn")
        if scen == "Stridsprov":
            kommando += ["--fixed-fps", "30"]    # --tick räknar då lika varje gång
        kommando += ["--", f"--skarmbild={fil}", "--utan-gomt", *argument.split()]
        if not os.environ.get("DISPLAY") and shutil.which("xvfb-run"):
            kommando = ["xvfb-run", "-a", "-s", f"-screen 0 {bredd}x{hojd}x24", *kommando]
        svar = subprocess.run(kommando, capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=300,
                              env=os.environ | {"XDG_DATA_HOME": mapp, "XDG_CONFIG_HOME": mapp})
        if not fil.exists():
            return f"{namn}: ingen bild. {svar.stdout[-400:]}{svar.stderr[-400:]}"
        im = Image.open(fil).convert("RGB").crop([v * SKALA for v in ruta])
    im = im.resize((BREDD, round(BREDD * im.height / im.width)), Image.Resampling.LANCZOS)
    im.save(UT / f"{namn}.jpg", quality=84, optimize=True, progressive=True)
    return f"{namn}: {im.width} × {im.height}"


def filmen() -> str:
    import imageio_ffmpeg
    sekund, ruta = FILMRUTAN
    png = subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(), "-v", "error", "-ss", str(sekund), "-i", str(FILM), "-frames:v", "1", "-f", "image2pipe", "-c:v", "png", "-"],
                         capture_output=True, check=True).stdout
    im = Image.open(io.BytesIO(png)).convert("RGB").crop(ruta).resize((BREDD, BREDD * 9 // 16), Image.Resampling.LANCZOS)
    im.save(UT / "filmen.jpg", quality=84, optimize=True, progressive=True)
    return f"filmen: {im.width} × {im.height}"


def topp() -> str:
    """Skylten över snåret med Sixten och Major: spelets startbild utan luften omkring."""
    im = Image.open(MATERIAL / "startbild.png").convert("RGBA")
    im = im.crop(im.getchannel("A").point(lambda a: 255 if a > 8 else 0).getbbox())
    im.save(UT / "topp.webp", quality=88, method=6)
    return f"topp: {im.width} × {im.height}"


def dela() -> str:
    """Bilden som syns när någon skickar länken i en chatt. 1200 × 630 är måttet de flesta räknar med."""
    startbild = Image.open(MATERIAL / "startbild.png").convert("RGBA")
    startbild = startbild.crop(startbild.getchannel("A").point(lambda a: 255 if a > 8 else 0).getbbox())
    startbild.thumbnail((1080, 560), Image.Resampling.LANCZOS)
    im = Image.new("RGBA", (1200, 630), PAPPER)
    im.alpha_composite(startbild, ((1200 - startbild.width) // 2, (630 - startbild.height) // 2))
    im.convert("RGB").save(UT / "dela.jpg", quality=86, optimize=True)
    return "dela: 1200 × 630"


def ikon() -> str:
    im = Image.open(MATERIAL / "ikon.png").convert("RGBA")
    for sida in (64, 180):
        im.resize((sida, sida), Image.Resampling.LANCZOS).save(UT / f"ikon-{sida}.png", optimize=True)
    return "ikon: 64 och 180"


def papper() -> Image.Image:
    """Spelets papper utan fläckarna: de slutar tvärt i bildens kant, och det syns när den upprepas över en hel sida."""
    korn = Image.open(MATERIAL / "papper.png").convert("RGB")
    flackar, ljust = korn.filter(ImageFilter.GaussianBlur(6)), Image.new("RGB", korn.size, PAPPER)
    return ImageChops.subtract(ImageChops.add(ljust, ImageChops.subtract(korn, flackar)), ImageChops.subtract(flackar, korn))


def material() -> str:
    """Pappret, knapparna och ramen, ur gränssnittets niodelade bilder. De är ritade i fyra punkter per enhet; tre räcker här,
    och måtten i stil.css räknar med det."""
    papper().save(UT / "papper.jpg", quality=80, optimize=True)
    for namn in ("knapp_stor_vanlig", "knapp_stor_pekad", "knapp_stor_nedtryckt", "ram_karta"):
        im = Image.open(MATERIAL / f"{namn}@4x.png").convert("RGBA")
        im.resize((im.width * 3 // 4, im.height * 3 // 4), Image.Resampling.LANCZOS).save(UT / f"{namn}.webp", quality=90, method=6)
    return "material: papper, knappar och ram"


OVRIGA = {"filmen": filmen, "topp": topp, "dela": dela, "ikon": ikon, "material": material}


def main() -> int:
    namn = sys.argv[1:] or [*OVRIGA, *SKARMBILDER]
    okanda = [n for n in namn if n not in OVRIGA and n not in SKARMBILDER]
    if okanda:
        sys.exit(f"Ingen bild heter {', '.join(okanda)}. De heter: {', '.join([*OVRIGA, *SKARMBILDER])}")
    spel = [n for n in namn if n in SKARMBILDER]
    if spel and "GODOT" not in os.environ:
        sys.exit("Sätt GODOT till Godot-programmet, eller be bara om: " + ", ".join(OVRIGA))
    UT.mkdir(exist_ok=True)
    svar = [OVRIGA[n]() for n in namn if n in OVRIGA]
    # Varje spel ritar utan grafikkort här, så högst två åt gången.
    with ThreadPoolExecutor(2) as pool:
        svar += pool.map(skarmbild, spel)
    print("\n".join(svar))
    return 1 if any("ingen bild" in s for s in svar) else 0


if __name__ == "__main__":
    sys.exit(main())
