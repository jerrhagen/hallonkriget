"""
Skriver ljuden till game/Audio/ ur originalen i inspelningar/. Kör: python art/ljud/render.py [namn ...]
Utan namn skrivs allt, på ett par minuter. Början av ett namn räcker: "yxa" skriver alla tre yxhuggen.
"""
import sys

import catalog
from dsp import highpass, loudness, mean_loudness, soft_peak, trim, write_ogg, write_wav


def level(x, sr, target, mean):
    """Drar ljudet till målet och rundar topparna som ändå sticker upp."""
    measure = (lambda y: mean_loudness(y, sr)) if mean else (lambda y: loudness(y, sr, catalog.WINDOW))
    for _ in range(6):
        x = soft_peak(x * 10 ** ((target - measure(x)) / 20), catalog.CEILING)
    return x


def main(name):
    for file, make, sr, target, mean, loop in catalog.files():
        if name and not any(file.stem.startswith(n) for n in name):
            continue
        x = make()
        x = x - x.mean(axis=0)
        if not loop:
            x = trim(highpass(x.T, 30, sr).T, sr)
        file.parent.mkdir(parents=True, exist_ok=True)
        x = level(x, sr, target, mean)
        if file.suffix == ".ogg":
            write_ogg(file, x, sr)
        else:
            write_wav(file, x, sr, loop)
        print(file.relative_to(catalog.FOLDER).as_posix(), f"{len(x) / sr:.2f} s")


if __name__ == "__main__":
    main(sys.argv[1:])
