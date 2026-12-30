"""
Tar om handbokens bilder ur spelet. Behövs bara när spelet har fått ett nytt utseende eller en ny regel som syns i bild:
bilderna ligger incheckade i art/handbok/bilder/, så att häftet går att bygga utan Godot.

    python tools/handbok.py --bilder              # alla
    python tools/handbok.py --bilder strid kaffe  # bara de som heter så

Kräver $GODOT, och på en dator utan skärm xvfb-run. En bild är en scen, dess argument och en ruta att klippa ut, räknad i
gränssnittets enheter (fönstret är 1280 × 720). Bilderna tas i dubbel storlek. Plattans och telefonens bilder tas i ett eget
fönster (FONSTER), och där är rutan räknad i fönstrets punkter.
"""
from __future__ import annotations

import os
import shutil
import subprocess
import sys
import tempfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

from PIL import Image

HAR = Path(__file__).resolve().parent
UT = HAR / "bilder"
GAME = HAR.parent.parent / "game"
SKALA = 2

GARD = "--karta=grannarna --dator --utan-papper "
PANELEN = (0, 176, 288, 720)
PLATTA = "--karta=grannarna --dator --utan-gomt --surfplatta "
TELEFON = "--karta=grannarna --dator --utan-gomt --telefon --kanter=173,0 "

# namn: (scen, argument, (x0, y0, x1, y1))
BILDER = {
    "skarmen": ("Gard", "--karta=grannarna --dator --spola=11 --zoom=0.5 --flik=bygg", (0, 0, 1280, 720)),
    "skogshuggarkojan": ("Gard", "--karta=grannarna --spola=0 --zoom=0.75 --kamera=8,24 --bygga=skogshuggarkojan --mus=7,24", (330, 160, 900, 477)),
    "sagboden": ("Vyprov", "--spola=1.7 --vyer=9,28,0.9", (340, 160, 940, 560)),
    "stigen": ("Vyprov", "--spola=2.4 --vyer=10.4,26.6,0.65", (340, 160, 940, 560)),
    "veden": ("Vyprov", "--spola=13 --vyer=16,23.8,0.8", (340, 160, 940, 560)),
    "maten": ("Vyprov", "--spola=34 --vyer=15,30,1", (340, 160, 940, 560)),
    "lillstugan": ("Gard", GARD + "--spola=17 --zoom=0.8 --valj=lillstugan", PANELEN),
    "lanthandeln": ("Gard", GARD + "--spola=24 --zoom=0.8 --valj=lanthandeln", PANELEN),
    "garden": ("Vyprov", "--spola=33 --vyer=12,28,0.5", (0, 0, 1280, 720)),
    "torpet": ("Vyprov", "--spola=42 --vyer=13,27,0.6", (140, 60, 1140, 660)),
    "storgarden": ("Vyprov", "--spola=42 --vyer=83,27,0.6", (140, 60, 1140, 660)),
    "snaret": ("Vyprov", "--spola=0 --vyer=47.5,19.5,0.8", (140, 60, 1140, 660)),
    "strid": ("Stridsprov", "--visa=storma --tick=32 --zoom=1.6 --flytta=-0.5,-1.6", (140, 60, 1140, 660)),
    "platsen_dansbanan": ("Stridsprov", "--visa=platser_hissar --plats=dansbanan --timme=20 --zoom=2 --tick=60 --utan-gomt", (140, 0, 1280, 720)),
    "platsen_kvarndammen": ("Stridsprov", "--visa=platser_hissar --plats=kvarndammen --timme=8 --zoom=1.6 --tick=60 --utan-gomt", (300, 90, 1012, 540)),
    "platsen_hallplatsen": ("Stridsprov", "--visa=platser_hissar --plats=hallplatsen --timme=10 --zoom=1.6 --tick=60 --utan-gomt", (350, 90, 1110, 570)),
    "platsen_jakttornet": ("Stridsprov", "--visa=platser_tornet --timme=15 --zoom=1.6 --tick=20 --flytta=0,-1.2 --utan-gomt", (290, 130, 990, 680)),
    "slagfaltet_strid": ("Vyprov", "--karta=slagfaltet --spola=3 --strid=70 --vyer=0,0,1 --vanta=20 --utan-gomt", (0, 60, 1280, 600)),
    "sikten": ("Vyprov", "--sikt=ser --spola=30 --vyer=30,27,0.45 --vanta=20 --utan-gomt", (0, 0, 1280, 720)),
    "kampanjen": ("Spel", "--meny=kampanj --klarade=4", (0, 0, 1280, 720)),
    "plattan": ("Gard", PLATTA + "--spola=17 --zoom=0.8 --bygga=vedboden --mus=24,24 --klicka=v10;f500,190 --vanta=60", (0, 0, 2000, 1200)),
    "plattan_armen": ("Gard", PLATTA + "--spola=45 --zoom=0.8 --flik=arme --grupp=2 --klicka=v10;f900,420-640,250 --vanta=60", (450, 340, 2000, 1200)),
    "telefonen": ("Gard", TELEFON + "--spola=17 --zoom=0.55 --kamera=14,27 --vanta=60", (0, 0, 2424, 1080)),
    "telefonen_ladan": ("Gard", TELEFON + "--spola=17 --zoom=0.55 --kamera=14,27 --flik=bygg --vanta=60", (0, 0, 2424, 1080)),
}

# Fönstret i punkter för dem som inte är tagna på en dator
FONSTER = {"plattan": (2000, 1200), "plattan_armen": (2000, 1200), "telefonen": (2424, 1080), "telefonen_ladan": (2424, 1080)}


def ta(namn: str) -> str:
    scen, argument, ruta = BILDER[namn]
    with tempfile.TemporaryDirectory() as mapp:
        fil = Path(mapp) / "bild.png"
        bredd, hojd = FONSTER.get(namn, (1280 * SKALA, 720 * SKALA))
        kommando = [os.environ["GODOT"], "--path", str(GAME), "--rendering-driver", "opengl3", "--audio-driver", "Dummy", "--resolution", f"{bredd}x{hojd}"]
        if namn in FONSTER:
            # Ett tryck räknas annars som kvarhållet på en dator som ritar långsamt.
            kommando += ["--fixed-fps", "60"]
        if scen != "Gard":
            kommando.append(f"res://Scenes/{scen}.tscn")
        # Samma dagsljus i alla bilder, vad klockan än är i matchen
        kommando += ["--", f"--skarmbild={fil}", "--timme=dag", *argument.split()]
        if not os.environ.get("DISPLAY") and shutil.which("xvfb-run"):
            kommando = ["xvfb-run", "-a", "-s", f"-screen 0 {bredd}x{hojd}x24", *kommando]
        svar = subprocess.run(kommando, capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=300,
                              env=os.environ | {"XDG_DATA_HOME": mapp, "XDG_CONFIG_HOME": mapp})
        if not fil.exists():
            return f"{namn}: ingen bild. {svar.stdout[-400:]}{svar.stderr[-400:]}"
        im = Image.open(fil).convert("RGB").crop([v * (1 if namn in FONSTER else SKALA) for v in ruta])
        UT.mkdir(exist_ok=True)
        im.save(UT / f"{namn}.jpg", quality=88, optimize=True)
        return f"{namn}: {im.width} × {im.height}"


def ta_om(namn: list[str]) -> int:
    okanda = [n for n in namn if n not in BILDER]
    if okanda:
        sys.exit(f"Ingen bild heter {', '.join(okanda)}. De heter: {', '.join(BILDER)}")
    if "GODOT" not in os.environ:
        sys.exit("Sätt GODOT till Godot-programmet.")
    # Varje spel ritar utan grafikkort här, så högst två åt gången.
    with ThreadPoolExecutor(2) as pool:
        svar = list(pool.map(ta, namn or BILDER))
    print("\n".join(svar))
    return 1 if any("ingen bild" in s for s in svar) else 0
