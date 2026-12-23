"""
Tar om handbokens bilder ur spelet. Behövs bara när spelet har fått ett nytt utseende eller en ny regel som syns i bild:
bilderna ligger incheckade i art/handbok/bilder/, så att häftet går att bygga utan Godot.

    python tools/handbok.py --bilder              # alla
    python tools/handbok.py --bilder strid kaffe  # bara de som heter så

Kräver $GODOT, och på en dator utan skärm xvfb-run. En bild är en scen, dess argument och en ruta att klippa ut, räknad i
gränssnittets enheter (fönstret är 1280 × 720). Bilderna tas i dubbel storlek.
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

# namn: (scen, argument, (x0, y0, x1, y1))
BILDER = {
    "skarmen": ("Gard", "--karta=grannarna --dator --spola=11 --zoom=0.5 --flik=bygg", (0, 0, 1280, 720)),
    "skogshuggarkojan": ("Gard", "--karta=grannarna --spola=0 --zoom=0.75 --kamera=8,24 --bygga=skogshuggarkojan --mus=7,24", (330, 160, 900, 477)),
    "sagboden": ("Vyprov", "--spola=1.7 --vyer=12,28.5,0.9", (340, 160, 940, 560)),
    "stigen": ("Vyprov", "--spola=2.2 --vyer=12.5,28.5,0.8", (340, 160, 940, 560)),
    "veden": ("Vyprov", "--spola=13 --vyer=9,26.5,0.8", (340, 160, 940, 560)),
    "maten": ("Vyprov", "--spola=11 --vyer=15,29,1", (340, 160, 940, 560)),
    "lillstugan": ("Gard", GARD + "--spola=17 --zoom=0.8 --valj=lillstugan", PANELEN),
    "lanthandeln": ("Gard", GARD + "--spola=24 --zoom=0.8 --valj=lanthandeln", PANELEN),
    "garden": ("Vyprov", "--spola=33 --vyer=12,28,0.5", (0, 0, 1280, 720)),
    "torpet": ("Vyprov", "--spola=42 --vyer=13,27,0.6", (140, 60, 1140, 660)),
    "storgarden": ("Vyprov", "--spola=42 --vyer=83,27,0.6", (140, 60, 1140, 660)),
    "snaret": ("Vyprov", "--spola=0 --vyer=47.5,19.5,0.8", (140, 60, 1140, 660)),
    "strid": ("Stridsprov", "--visa=blandad --tick=70 --zoom=1.1 --flytta=0,-3", (140, 60, 1140, 660)),
    "rafsor": ("Stridsprov", "--visa=rafsor --tick=60 --zoom=1.3 --flytta=0,-3", (140, 60, 1140, 660)),
    "kaffe": ("Stridsprov", "--visa=kaffe --tick=60 --zoom=2.2", (140, 60, 1140, 660)),
    "hustagning": ("Stridsprov", "--visa=hus --tick=60 --zoom=1.1 --flytta=0,-3", (140, 60, 1140, 660)),
}


def ta(namn: str) -> str:
    scen, argument, ruta = BILDER[namn]
    with tempfile.TemporaryDirectory() as mapp:
        fil = Path(mapp) / "bild.png"
        bredd, hojd = 1280 * SKALA, 720 * SKALA
        kommando = [os.environ["GODOT"], "--path", str(GAME), "--rendering-driver", "opengl3", "--audio-driver", "Dummy", "--resolution", f"{bredd}x{hojd}"]
        if scen != "Gard":
            kommando.append(f"res://Scenes/{scen}.tscn")
        kommando += ["--", f"--skarmbild={fil}", *argument.split()]
        if not os.environ.get("DISPLAY") and shutil.which("xvfb-run"):
            kommando = ["xvfb-run", "-a", "-s", f"-screen 0 {bredd}x{hojd}x24", *kommando]
        svar = subprocess.run(kommando, capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=300,
                              env=os.environ | {"XDG_DATA_HOME": mapp, "XDG_CONFIG_HOME": mapp})
        if not fil.exists():
            return f"{namn}: ingen bild. {svar.stdout[-400:]}{svar.stderr[-400:]}"
        im = Image.open(fil).convert("RGB").crop([v * SKALA for v in ruta])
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
