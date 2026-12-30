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
import variations
import voices
from dsp import seeded_rng

FOLDER = Path(__file__).resolve().parents[2] / "game" / "Audio"
CEILING = 10 ** (-2 / 20)      # ingen topp över -2 dB
WINDOW = 0.1

# namn: (varianter, mål i dB)
EFFECTS = {
    # Arbetet
    "yxa": (3, -23), "sag": (3, -26), "hammare": (3, -24), "sten": (3, -24), "lie": (3, -27),
    "hammarslag": (5, -24), "sagdrag": (4, -26), "hacka": (3, -25), "kratta": (3, -31),
    "hyvel": (3, -29), "klinga": (3, -27), "slip": (2, -32), "balg": (2, -31), "klipp": (2, -32), "mjolk": (2, -34),
    "slev": (3, -36), "paddel": (3, -32), "grissla": (2, -31), "skinn": (3, -36), "skruva": (3, -34), "trampa": (2, -34), "eldraka": (2, -33),
    "plask": (3, -25), "kvarn": (1, -28), "stad": (3, -26), "stickor": (1, -32),
    "spade": (3, -27), "bryta": (3, -25), "brak": (2, -19), "trad_faller": (1, -23),
    # Folket
    "dorr": (2, -31), "steg": (3, -33), "koppar": (3, -31), "prassel": (3, -34), "port": (1, -23),
    # Djuren
    "hona": (3, -26), "gas": (3, -26), "gris": (3, -26), "ko": (2, -25), "far": (2, -26), "hund": (3, -24),
    "tupp": (1, -30), "gok": (2, -33), "kraka": (3, -30), "groda": (2, -30), "jama": (2, -28), "kattilska": (1, -27), "uggla": (1, -36), "frusta": (2, -28),
    # Gränssnittet
    "klick": (1, -34), "placera": (1, -23), "klart": (1, -22), "varning": (1, -23), "trasko": (2, -28), "skaft": (2, -30),
    # Striden
    "traff": (5, -22), "parad": (3, -24), "lock": (2, -24), "tung": (2, -20), "piska": (3, -22), "fallan": (1, -22), "katapult": (2, -22), "agg": (3, -26),
    "cykelklocka": (2, -28), "cykelstod": (2, -27), "rafsa_ur": (2, -27), "vedtra": (3, -21), "slangbella": (3, -24), "salthagel": (1, -17), "vas": (3, -26),
    "traktor": (1, -26), "angmaskin": (1, -28), "skrinda": (1, -28), "bil": (1, -29), "suck": (3, -25),
    # Stridens egna rörelser: de hörs någon gång per strid, och aldrig över slagen
    "spott": (3, -31), "mossa_ner": (2, -34), "mossa_damm": (3, -34), "mossa_svep": (3, -37), "rafsa_faller": (3, -28), "nasan": (2, -24), "riv": (3, -28), "tjuga_ur": (2, -28),
    "baktandning": (2, -20), "ventil": (2, -24), "hurra": (3, -28), "hurra_ensam": (2, -30),
    # Stunderna
    "kyrkklocka": (1, -25), "kaffepanna": (1, -26), "vallingklocka": (1, -22), "snarklocka": (1, -23), "snarklocka_granne": (1, -23), "tick": (2, -28),
    # Platserna, och det Algot och Holger gör vid dem
    # Visselpipan ska höras genom en hel strid med musik (Aron, 28 december 2026)
    "skolklocka": (3, -22), "visselpipa": (2, -17), "lina": (3, -31), "vimpel": (2, -26), "termos": (2, -29), "tugga": (3, -31), "stubin": (1, -33), "smallare": (4, -22),
    "mangel_vev": (1, -23), "mangel_knarr": (3, -25), "mangel_slag": (3, -20), "mangel_sten": (1, -17),
    "buss": (1, -29), "bussdorr": (1, -27),
    # Vädret, och bladen i menyerna
    "aska": (3, -20), "blad": (3, -33), "papper": (2, -32),
}
# Folkets röster, "rost_torp_1_val" och så vidare. De ska ligga under yxan och hammaren, och i jämnhöjd med musiken
# (MusicBoost i game/Audio/GameAudio.cs) där spelet börjar.
VOICES = {"val": -26, "svar": -26, "mutter": -27, "oj": -29}
LOOPS = {"traktor", "angmaskin", "skrinda", "bil", "buss"}

# namn: (mål i medelnivå, slinga)
BACKGROUND = {
    "luft": (-41, True), "gryning": (-42, True), "faglar": (-44, True), "eftermiddag": (-45, True), "skymning": (-46, True), "kvall": (-44, True),
    "regn": (-37, True), "regn_bort": (-43, True), "takdropp": (-48, True),
}
MUSIC = {
    "garden": (-26, False), "polska": (-26, False), "vals": (-26, False), "schottis": (-26, False), "visa": (-27, False),
    "mobilisering": (-26, True), "strid": (-24, True),
    "dansbanan": (-26, True),
}
# Samma låtar i andra kläder. De är så många att de packas lite hårdare.
VARIATIONS = {
    "garden_2": -26, "garden_3": -26, "polska_2": -26, "polska_3": -26, "vals_2": -26, "vals_3": -26, "schottis_2": -26, "schottis_3": -26,
    "visa_2": -27, "visa_3": -27, "garden_natt": -28, "polska_natt": -28, "vals_natt": -28, "visa_natt": -28,
}
VARIATION_QUALITY = .4


def files():
    """(sökväg, funktion som ger ljudet, samplingsfrekvens, mål, medelnivå?, slinga?) för allt."""
    for name, (count, target) in EFFECTS.items():
        for v in range(count):
            yield (FOLDER / "effects" / f"{name}_{v + 1}.wav", lambda f=getattr(effects, name), n=f"{name}{v}", v=v: f(seeded_rng(n), v),
                   effects.SR, target, False, name in LOOPS)
    for name, lines in voices.variants().items():
        for v in range(len(lines)):
            yield (FOLDER / "effects" / f"{name}_{v + 1}.wav", lambda name=name, v=v: voices.make(name, seeded_rng(f"{name}{v}"), v), voices.OUT,
                   VOICES[name.rsplit("_", 1)[1]], False, False)
    for folder, module, entries in (("background", background, BACKGROUND), ("music", music, MUSIC)):
        for name, (target, loop) in entries.items():
            yield FOLDER / folder / f"{name}.ogg", getattr(module, name), module.SR, target, True, loop
    for name, target in VARIATIONS.items():
        yield FOLDER / "music" / f"{name}.ogg", getattr(variations, name), music.SR, target, True, False
