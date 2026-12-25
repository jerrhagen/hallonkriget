"""
Skriver ljuden till game/Audio/ ur originalen i inspelningar/. Kör: python art/ljud/render.py [namn ...]
Utan namn skrivs allt, på några minuter. Början av ett namn räcker: "yxa" skriver alla tre yxhuggen.
"""
import sys

import catalog
from dsp import highpass, loudness, mean_loudness, soft_peak, trim, write_ogg, write_wav


def level(x, sr, target, mean):
    """
    Drar ljudet till målet och rundar topparna som sticker upp. Ett inspelat slag är så kort att det kan ha en
    topp 20 dB över det man hör, och det blir en knäpp mot en tyst gård.
    """
    ceiling = min(catalog.CEILING, 10 ** ((target + (18 if mean else 14)) / 20))
    measure = (lambda y: mean_loudness(y, sr)) if mean else (lambda y: loudness(y, sr, catalog.WINDOW))
    for _ in range(6):
        x = soft_peak(x * 10 ** ((target - measure(x)) / 20), ceiling)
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
            write_ogg(file, x, sr, **({"quality": catalog.VARIATION_QUALITY} if file.stem in catalog.VARIATIONS else {}))
        else:
            write_wav(file, x, sr, loop)
        print(file.relative_to(catalog.FOLDER).as_posix(), f"{len(x) / sr:.2f} s")


if __name__ == "__main__":
    main(sys.argv[1:])
