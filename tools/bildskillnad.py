#!/usr/bin/env python3
"""Jämför två bilder av spelet punkt för punkt, eller två mappar med bilder som heter likadant.

    python3 tools/bildskillnad.py fore.png efter.png
    python3 tools/bildskillnad.py fore/ efter/                 # en rad per bild
    python3 tools/bildskillnad.py fore/ efter/ --karta ut/     # sparar var det skiljer, tjugo gånger starkare
    python3 tools/bildskillnad.py fore/ efter/ --hogst=8       # fel om någon punkt skiljer mer än så

Talen är steg av 255 i den färg som skiljer mest: störst, i snitt, hur stor del av punkterna som skiljer mer än två steg, och var
den största skillnaden är. Kräver: pip install numpy pillow
"""
import argparse
import sys
from pathlib import Path

import numpy as np
from PIL import Image


def skillnad(a: Path, b: Path) -> np.ndarray:
    x, y = (np.asarray(Image.open(f).convert("RGB"), dtype=np.int16) for f in (a, b))
    if x.shape != y.shape:
        sys.exit(f"{a} och {b} är olika stora: {x.shape[1]}x{x.shape[0]} och {y.shape[1]}x{y.shape[0]}")
    return np.abs(x - y).max(axis=2)


def main() -> None:
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("fore", type=Path)
    p.add_argument("efter", type=Path)
    p.add_argument("--karta", type=Path, help="mapp för bilder av var det skiljer")
    p.add_argument("--hogst", type=int, help="svara med fel om någon punkt skiljer mer än så många steg")
    a = p.parse_args()
    if a.fore.is_dir():
        par = [(f, a.efter / f.name) for f in sorted(a.fore.glob("*.png"))]
        saknas = [e.name for _, e in par if not e.exists()]
        if saknas or not par:
            sys.exit("Det finns inget att jämföra: " + (", ".join(saknas) or f"inga bilder i {a.fore}"))
    else:
        par = [(a.fore, a.efter)]
    bredd = max(len(f.stem) for f, _ in par)
    print(f"{'':{bredd}} {'störst':>7} {'i snitt':>8} {'över 2':>8}  var")
    varst = 0
    for fore, efter in par:
        d = skillnad(fore, efter)
        y, x = np.unravel_index(d.argmax(), d.shape)
        varst = max(varst, int(d.max()))
        print(f"{fore.stem:{bredd}} {d.max():7d} {d.mean():8.3f} {100 * (d > 2).mean():7.3f}%  {f'{x},{y}' if d.max() else ''}")
        if a.karta:
            a.karta.mkdir(parents=True, exist_ok=True)
            Image.fromarray(np.minimum(d * 20, 255).astype(np.uint8)).save(a.karta / fore.name)
    if a.hogst is not None and varst > a.hogst:
        sys.exit(f"För stor skillnad: {varst} steg")


if __name__ == "__main__":
    main()
