#!/usr/bin/env python3
"""Mäter om det går att se var sikten slutar (regeln Bara det man ser), och att det osedda inte går att ta för skuggan av ett moln.

    python3 tools/siktkant.py                              # dag, kväll, natt och regn
    python3 tools/siktkant.py --telefon                    # på telefonens skärm
    python3 tools/siktkant.py --mapp=bilder                # sparar bilderna
    python3 tools/siktkant.py --mot=../main/game           # samma tal i en annan version också

Samma plats tas fyra gånger i varje ljus: utan moln och i ett molns skugga (--molnskugga), med regeln av och på. Talen är avstånd
mellan färger i CIELAB (delta E), där 2 nätt och jämnt syns och 10 syns direkt:

    moln          hur mycket skuggan av ett moln ändrar marken
    osett         hur mycket det osedda ändrar marken
    osett/moln    hur olika det osedda och en molnskugga är på samma mark, och hur mycket av det som är färg och inte ljus
    under moln    hur mycket gränsen syns när ett moln ligger över båda sidorna
    kant          hur mycket som ändras på sex punkter tvärs över gränsen, och samma mått där ett riktigt moln slutar

Kräver $GODOT och xvfb-run, och: pip install numpy pillow
"""
import argparse
import os
import subprocess
import tempfile
from pathlib import Path

import numpy as np

from lasbarhet import ROT, lab

FYRA = {"klart": ("--molnskugga=0",), "moln": ("--molnskugga=1",), "osett": ("--molnskugga=0", "--sikt=ser"), "bada": ("--molnskugga=1", "--sikt=ser"), "himmel": ()}


def ta(spel: Path, mapp: Path, a) -> None:
    bredd, hojd = (2424, 1080) if a.telefon else (1280, 720)
    korningar = []
    for namn, val in FYRA.items():
        korningar.append(subprocess.Popen(["xvfb-run", "-a", "-s", f"-screen 0 {bredd}x{hojd}x24", os.environ.get("GODOT", "godot"), "--path", str(spel), "--rendering-driver", "opengl3",
            "--audio-driver", "Dummy", "--fixed-fps", "30", "--resolution", f"{bredd}x{hojd}", "res://Scenes/Vyprov.tscn", "--", f"--karta={a.karta}", f"--spola={a.spola}", f"--vyer={a.vy}",
            "--hastighet=0", "--vanta=20", "--utan-folk", f"--vindtid={a.vindtid}", f"--dygn={a.ljus}", f"--skarmbild={mapp / namn}.png", *(["--telefon"] if a.telefon else []), *val], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL))
    if any([k.wait() for k in korningar]):
        raise SystemExit("Spelet gick inte att köra.")


def tvars(falt: np.ndarray, punkter: int) -> float:
    """Hur mycket som ändras på så många bildpunkter tvärs över gränsen, i snitt längs hela gränsen: där skuggan är hälften så stark."""
    summa = np.pad(falt, ((5, 4), (5, 4)), mode="edge").cumsum(0).cumsum(1)
    summa = np.pad(summa, ((1, 0), (1, 0)))
    lent = (summa[9:, 9:] - summa[:-9, 9:] - summa[9:, :-9] + summa[:-9, :-9])[:falt.shape[0], :falt.shape[1]] / 81  # medel av 9 x 9: ett grässtrå är ingen gräns
    over = lent > np.percentile(lent, 98) / 2
    h = punkter // 2
    andring = []
    for f, o in ((falt, over), (falt.T, over.T)):
        y, x = np.nonzero(o[:, 1:] != o[:, :-1])
        kvar = (x > 12) & (x < f.shape[1] - 13)
        # Kanten kan ligga ett par punkter vid sidan om, så den brantaste biten inom åtta punkter räknas.
        andring.append(np.max([np.abs(f[y[kvar], x[kvar] + d + h] - f[y[kvar], x[kvar] + d - h]) for d in range(-8, 9)], axis=0))
    return float(np.concatenate(andring).mean())


def main() -> None:
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--ljus", default="12,19.5,23,15r")
    p.add_argument("--vy", default="34,20,0.7", help="rutan i mitten och inzoomningen: gränsen ska gå genom bilden")
    p.add_argument("--karta", default="grannarna")
    p.add_argument("--spola", default="20")
    p.add_argument("--vindtid", default="66", help="var de riktiga molnen är")
    p.add_argument("--mapp")
    p.add_argument("--mot", help="game-mappen i en annan version")
    p.add_argument("--telefon", action="store_true")
    p.add_argument("--rakna", action="store_true", help="räkna om bilderna som ligger i --mapp")
    a = p.parse_args()
    with tempfile.TemporaryDirectory() as tmp:
        print(f"{'':>4} {'ljus':>5} {'moln':>6} {'osett':>6} {'osett/moln':>11} {'varav färg':>11} {'under moln':>11} {'kant':>6} {'molnets kant':>13}")
        for version, spel in {"nu": ROT / "game", **({"mot": Path(a.mot).resolve()} if a.mot else {})}.items():
            mapp = Path(a.mapp or tmp).resolve() / version
            mapp.mkdir(parents=True, exist_ok=True)
            if not a.rakna:
                ta(spel, mapp, a)
            for t in a.ljus.split(","):
                klart, moln, osett, bada, himmel = (lab(mapp / f"{n}_kl{t}.png") for n in FYRA)
                skugga = np.linalg.norm(osett - klart, axis=-1)
                inne = skugga > np.median(skugga[skugga > 3])  # den jämna delen, inte kanten
                skillnad = osett - moln
                punkter = 9 if a.telefon else 6
                print(f"{version:>4} {t:>5} {np.linalg.norm(moln - klart, axis=-1)[inne].mean():6.1f} {skugga[inne].mean():6.1f} {np.linalg.norm(skillnad, axis=-1)[inne].mean():11.1f} "
                    f"{np.linalg.norm(skillnad[..., 1:], axis=-1)[inne].mean():11.1f} {np.linalg.norm(bada - moln, axis=-1)[inne].mean():11.1f} {tvars(skugga, punkter):6.1f} {tvars(np.linalg.norm(himmel - klart, axis=-1), punkter):13.1f}")


if __name__ == "__main__":
    main()
