"""
Alla ljud som finns: vad de heter, hur många varianter, hur starka de ska vara och var de ligger.

Styrkan är den högsta hörbara nivån i dB (K-vägd som i BS.1770, i ett fönster på 0,1 sekund för
effekterna). Ett ljud som hörs ofta har lägre mål än ett som hörs sällan. För musiken och bakgrunden är
målet medelnivån. Volymerna i game/Audio/GameAudio.cs utgår från de här nivåerna.
"""
from pathlib import Path

import background
import effects
import music

FOLDER = Path(__file__).resolve().parents[2] / "game" / "Audio"
CEILING = 10 ** (-2 / 20)      # ingen topp över -2 dB
WINDOW = 0.1

# namn: (varianter, mål i dB)
EFFECTS = {
    # Arbetet
    "yxa": (3, -23), "sag": (3, -26), "hammare": (3, -24), "sten": (3, -24), "lie": (3, -27),
    "plask": (3, -25), "kvarn": (1, -28), "stad": (3, -26), "stickor": (1, -32),
    # Djuren
    "hona": (3, -26), "gas": (3, -26), "gris": (3, -26), "ko": (2, -25), "far": (2, -26), "hund": (3, -24),
    # Gränssnittet
    "klick": (1, -34), "placera": (1, -23), "klart": (1, -22), "varning": (1, -23),
    # Striden
    "traff": (3, -22), "vedtra": (3, -21), "slangbella": (3, -24), "salthagel": (1, -17), "vas": (3, -26),
    "traktor": (1, -26), "suck": (3, -25),
    # Stunderna
    "kyrkklocka": (1, -25), "kaffepanna": (1, -26),
}
LOOPS = {"traktor"}

# namn: (funktion, samplingsfrekvens, mål i medelnivå, slinga)
BACKGROUND = {"luft": (background.luft, background.SR, -41, True), "faglar": (background.faglar, background.SR, -43, True)}
MUSIC = {
    "garden": (music.garden, music.SR, -26, False),
    "mobilisering": (music.mobilisering, music.SR, -25, True),
    "strid": (music.strid, music.SR, -24, True),
}


def files():
    """(sökväg, funktion som ger ljudet, samplingsfrekvens, mål, medelnivå?, slinga?) för allt."""
    from synth import seeded_rng
    for name, (count, target) in EFFECTS.items():
        for v in range(count):
            file = FOLDER / "effects" / f"{name}_{v + 1}.wav"
            yield file, (lambda f=getattr(effects, name), n=f"{name}{v}", v=v: f(seeded_rng(n), v)), effects.SR, target, False, name in LOOPS
    for folder, entries in (("background", BACKGROUND), ("music", MUSIC)):
        for name, (f, sr, target, loop) in entries.items():
            yield FOLDER / folder / f"{name}.wav", f, sr, target, True, loop
