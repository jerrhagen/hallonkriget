"""
Folkets röster: hummanden, grymtningar, harklingar och visslingar, aldrig ord. Det är riktiga människor, inspelade var för sig
(MoTT, se KALLOR.md), och varje person på gården har samma röst hela matchen.

Torpets folk är tre män med låga röster, och de får allt lite långsammare än de sa det. Var och en kan också fnysa. På Storgården
är det två män och två kvinnor, i sin egen fart, och tonen går hellre uppåt. Den som är störst är samma man som den andre, men med
allt en ton lägre, som ur en större kropp.

Varje röst har tre sorters svar: "val" när någon klickar på hen, "svar" när hen får en order, och "mutter" när det är något som fattas.
Dessutom ett "oj", när hen får räfsans skaft på näsan. Det är inspelat av andra (The Montreal Affective Voices): vart och ett är en
enda vokal, från någon som skulle låta förvånad eller som om det gjorde ont, och de har var sin person här också.
"""
import numpy as np
from scipy import ndimage
from scipy.signal import butter, sosfiltfilt

from dsp import fade, highpass, loudness, mix_in, room
from recordings import cleaned, envelope, load, resampled, unit

SR = 44100
TAIL = .09


def stretched(x, factor):
    """Samma ton på längre eller kortare tid: korta bitar läggs om lott, och var och en flyttas dit där vågorna passar ihop (WSOLA)."""
    if abs(factor - 1) < .01:
        return x
    n, hop, reach = int(.036 * SR), int(.018 * SR), int(.009 * SR)
    window = np.hanning(n + 1)[:n]
    x = np.pad(x, (reach, n + 2 * reach))
    steps = int((len(x) - n - 3 * reach) * factor / hop) + 1
    out, weight = np.zeros(steps * hop + n), np.zeros(steps * hop + n)
    want = None
    for k in range(steps):
        at = reach + int(k * hop / factor)
        if want is not None:
            around = x[at - reach:at + reach + n]
            if len(around) < n + 2 * reach:
                break
            fits = np.correlate(around, want, "valid")
            # Lika stark som den ska likna, annars vinner alltid den starkaste biten.
            energy = np.sqrt(np.maximum(ndimage.uniform_filter1d(around ** 2, n, origin=0)[n // 2:n // 2 + len(fits)], 1e-12))
            at += int(np.argmax(fits / energy)) - reach
        out[k * hop:k * hop + n] += window * x[at:at + n]
        weight[k * hop:k * hop + n] += window
        want = x[at + hop:at + hop + n]
        if len(want) < n:
            break
    return out / np.maximum(weight, .1)


def bent(x, start, end):
    """Tonen från start till end, i halvtoner. Hela rösten följer med, som när bandet går fortare, så det är bara för små steg."""
    if start == end:
        return resampled(x, 2 ** (start / 12)) if start else x
    speed = 2 ** (np.linspace(start, end, len(x)) / 12)
    at = np.cumsum(speed) - speed[0]
    return ndimage.map_coordinates(x, [at[at < len(x) - 1]], order=3, mode="nearest")


def say(name, a, b, tone=0, end=None, pace=1.0):
    """
    Ett läte ur en inspelning, från a till b sekunder. tone är halvtoner upp eller ned, och end tonen på slutet om den är en annan.
    pace är farten: under 1 är långsammare.
    """
    x = cleaned(f"rost/{name}", SR, 10)
    x = highpass(x - x.mean(), 70, SR)[max(0, int((a - .02) * SR)):int((b + TAIL) * SR)]
    # Tonas före sträckningen också: ett läte som är klippt mitt i får annars ett tvärt slut.
    y = fade(bent(x, tone, tone if end is None else end), SR, .02, TAIL)
    return unit(fade(stretched(y, len(x) / len(y) / pace), SR, .012, .03))


def phrase(*parts):
    """Flera läten efter varandra: (läte, styrka, paus före)."""
    out = np.zeros(int(sum(len(x) / SR + pause for x, _, pause in parts) * SR) + SR // 10)
    at = 0
    for x, level, pause in parts:
        mix_in(out, x, at + pause, SR, level)
        at += pause + len(x) / SR
    return out


def snort(v, tone):
    """Hmf. En man har fnyst tretton gånger, och ingen gång är den andra lik."""
    a, b = ((.58, .86), (1.98, 2.23), (3.25, 3.51), (4.39, 4.59), (5.65, 5.88), (6.83, 7.17), (8.14, 8.39), (9.21, 9.53), (10.36, 10.72),
            (11.69, 11.93), (12.94, 13.21), (14.21, 14.51), (15.31, 15.56))[v]
    x = highpass(load("rost/hmf", SR), 90, SR)[int((a - .02) * SR):int((b + .05) * SR)]
    return unit(fade(resampled(x, 2 ** (tone / 12)), SR, .01, .05))


def throat(v, tone=0):
    name, a, b = (("harkel_1", .97, 1.55), ("harkel_2", .79, 1.6), ("harkel_3", .75, 1.45))[v]
    x = highpass(cleaned(f"rost/{name}", SR, 10), 90, SR)[int((a - .01) * SR):int((b + .1) * SR)]
    return unit(fade(resampled(x, 2 ** (tone / 12)), SR, .006, .15))


def cry(who, v, tone=0):
    """Oj. Den ena gången förvånad och den andra som om det gjorde ont, men bara början: hela lätet är en plåga."""
    x = load(f"rost/oj_{who}_{v}", SR)
    level = envelope(x, SR, .01)
    a = max(0, int(np.argmax(level > .08 * level.max())) - int(.01 * SR))
    x = highpass(x - x.mean(), 80, SR)[a:a + int((.4 if v == 1 else .24) * SR)]
    return unit(fade(resampled(x, 2 ** (tone / 12)), SR, .006, min(.16, len(x) / SR / 2.5)))


def whistle(v, a, b, pace, tone=0):
    """En vissling, i dubbla farten eller mer: de som spelades in skulle härma en melodi och tog god tid på sig."""
    x = highpass(load(f"rost/vissling_{v}", SR), 500, SR)[int(a * SR):int(b * SR)]
    x = fade(bent(x, tone, tone), SR, .03, .08 * pace)
    return .5 * unit(fade(stretched(x, 1 / pace), SR, .02, .03))


VOICES = {
    # ---- Torpet ----
    # Den lägsta och långsammaste av dem.
    "torp_1": {
        "val": [lambda: say("03m_b10", .36, .56, -1, pace=.8), lambda: say("03m_b06", .22, .74, -.5, pace=.92), lambda: say("03m_b07", .18, .5, 0, pace=.8),
                lambda: say("03m_b08", .3, .82, 0, pace=.95), lambda: phrase((snort(0, -2), .7, 0), (say("03m_b10", .36, .56, -2, pace=.75), .9, .05))],
        "svar": [lambda: say("03m_b04", .48, .68, 0, pace=.72), lambda: say("03m_b04", .16, .68, -.5, pace=.95), lambda: say("03m_b09", .32, .88, .5, pace=1.05),
                 lambda: phrase((say("03m_b10", .36, .56, -2, pace=.85), .8, 0), (say("03m_b09", .32, .75, 0), .9, .05)), lambda: say("03m_b06", .5, .74, -1, pace=.7)],
        "mutter": [lambda: phrase((say("03m_b02", .14, .6, -1), .9, 0), (say("03m_b09", .32, .88, -.5), .9, .08)), lambda: phrase((snort(8, -2.5), .8, 0), (say("03m_b09", .32, .88, 0), .8, .12)),
                   lambda: phrase((say("03m_b09", .32, .7, .5), .9, 0), (say("03m_b04", .16, .32, -1, pace=.8), .8, .1), (say("03m_b08", .3, .82, -2), .8, .06)), lambda: snort(7, -2.5)],
    },
    # Lite mer på hugget, men bara lite.
    "torp_2": {
        "val": [lambda: say("07m_b01", .4, .78, 0, pace=.88), lambda: say("07m_b00", .32, .6, 0, 1.5, pace=.8), lambda: say("07m_b04", .66, 1.04, -.5, pace=.88),
                lambda: phrase((snort(4, -1), .75, 0), (say("07m_b00", .32, .6, -1, pace=.85), .9, .04)), lambda: say("07m_b01", .4, .78, -1.5, pace=.78)],
        "svar": [lambda: say("07m_b00", .32, .6, -1, -2, pace=.8), lambda: say("07m_b06", .22, .7, 0, pace=1), lambda: say("07m_b04", .66, 1.04, -2, -3, pace=.85),
                 lambda: phrase((say("07m_b00", .32, .6, 0), .9, 0), (say("07m_b00", .32, .6, -1.5, pace=.85), .8, .07)), lambda: phrase((say("07m_b06", .22, .6, -.5), .9, 0), (snort(1, -1), .5, .03))],
        "mutter": [lambda: say("07m_b06", .22, .88, -1, -2, pace=.8), lambda: phrase((say("07m_b04", .66, 1.04, -2), .85, 0), (say("07m_b06", .22, .88, -1.5, pace=.95), .9, .1)),
                   lambda: snort(10, -1.2), lambda: phrase((snort(12, -1), .75, 0), (say("07m_b06", .22, .7, -2, pace=.9), .8, .15))],
    },
    # Den tvära, som har mest åsikter.
    "torp_3": {
        "val": [lambda: say("00m_b04", .1, .38, -1, pace=.8), lambda: say("00m_b02", .08, .42, -1.5, pace=.85), lambda: say("00m_b08", .18, .66, 0, pace=.95),
                lambda: snort(2, 0), lambda: phrase((snort(9, 0), .7, 0), (say("00m_b07", .16, .42, 1, pace=.85), .9, .05))],
        "svar": [lambda: say("00m_b06", .14, .4, 0, pace=.75), lambda: say("00m_b07", .16, .42, 0, pace=.72), lambda: phrase((say("00m_b06", .14, .4, 0), .9, 0), (say("00m_b07", .16, .42, -1, pace=.8), .85, .06)),
                 lambda: phrase((snort(3, .5), .7, 0), (say("00m_b06", .14, .4, -1, pace=.8), .9, .06)), lambda: say("00m_b02", .08, .42, -2, -4, pace=.8)],
        "mutter": [lambda: snort(11, .5), lambda: phrase((snort(6, 0), .8, 0), (snort(12, .5), .6, .16)),
                   lambda: phrase((say("00m_b07", .16, .42, 0), .85, 0), (say("00m_b06", .14, .4, 1), .85, .05), (say("00m_b07", .16, .42, -1.5, pace=.7), .9, .05)),
                   lambda: phrase((snort(5, -1), .8, 0), (say("00m_b06", .14, .4, -1, pace=.75), .8, .12))],
    },
    # ---- Storgården ----
    # Drängen: rask och villig.
    "stor_1": {
        "val": [lambda: say("02m_b03", .04, .4, 1), lambda: say("02m_b00", .08, .48, 1), lambda: say("02m_b06", .1, .46, 1), lambda: say("02m_b05", .1, 1.04, 0, pace=1.35),
                lambda: whistle(3, .17, 1.5, 2.4)],
        "svar": [lambda: say("02m_b00", .08, .48, 0, pace=1.08), lambda: say("02m_b01", .06, .36, 1.5), lambda: say("02m_b04", .06, .48, 1.5, pace=1.1), lambda: say("02m_b02", .12, .8, 1, pace=1.3),
                 lambda: phrase((say("02m_b01", .06, .36, 1), .9, 0), (say("02m_b00", .08, .48, .5, pace=1.1), 1, .04))],
        "mutter": [lambda: whistle(4, .15, 3.1, 2.1, -2), lambda: say("02m_b07", .14, .74, .5), lambda: phrase((say("02m_b06", .1, .46, 0), .9, 0), (say("02m_b01", .06, .36, 0), .8, .12))],
    },
    # Storbonden själv, och de som liknar honom.
    "stor_2": {
        "val": [lambda: say("hmm", .02, 1.0, -.5, pace=1.35), lambda: phrase((throat(1), .8, 0), (say("02m_b03", .04, .4, -2.5), .9, .05)), lambda: say("02m_b02", .12, .8, -2.5, pace=1.1),
                lambda: say("02m_b05", .1, 1.04, -2.5, pace=1.15), lambda: throat(2)],
        "svar": [lambda: say("02m_b05", .55, 1.04, -2, pace=.95), lambda: say("hmm", .02, .8, -1, -2, pace=1.4), lambda: say("02m_b04", .06, .48, -1, -2.5, pace=1), lambda: say("02m_b07", .14, .74, -1.5, -3, pace=1.15),
                 lambda: phrase((say("02m_b01", .06, .36, -1.5), .9, 0), (say("02m_b00", .08, .48, -2, pace=.95), .9, .05))],
        "mutter": [lambda: say("hmm", .02, 1.08, -2, -3), lambda: phrase((throat(0), .8, 0), (say("02m_b07", .14, .74, -3, -4), .8, .1)), lambda: say("02m_b07", .14, .74, -3, pace=.85)],
    },
    "stor_3": {
        "val": [lambda: say("01f_b02", .18, .6), lambda: say("01f_b05", .06, .42, 0, 1.5), lambda: say("01f_b03", .2, .5), lambda: say("01f_b02", .18, .6, -1.5, pace=1.1)],
        "svar": [lambda: say("01f_b01", .16, .4, pace=.85), lambda: say("01f_b05", .06, .42, -.5, pace=1.05), lambda: phrase((say("01f_b01", .16, .4, 0), .9, 0), (say("01f_b02", .18, .6, -.5), .95, .05)),
                 lambda: phrase((say("01f_b05", .06, .42, 0, pace=1.2), .9, 0), (say("01f_b01", .16, .4, -1), .85, .04))],
        "mutter": [lambda: say("01f_b07", .26, .88, pace=1.05), lambda: phrase((say("01f_b05", .06, .42, -1), .85, 0), (say("01f_b07", .26, .7, -1), .8, .1)), lambda: say("01f_b00", .5, .88, -1)],
    },
    "stor_4": {
        "val": [lambda: say("06f_b08", .22, .5, -2, pace=.9), lambda: say("04f_b03", .48, .76, 0, pace=.9), lambda: say("06f_b00", .08, .54, 0), lambda: say("06f_b06", .04, .5, -.5, 2.5, pace=1.25)],
        "svar": [lambda: say("06f_b03", .25, .75, .5, pace=1.15), lambda: say("04f_b02", .48, .68, 0, pace=.75), lambda: say("06f_b06", .04, .6, 2, -.5, pace=1.35),
                 lambda: phrase((say("04f_b02", .48, .68, -.5, pace=.85), .85, 0), (say("04f_b03", .48, .76, -1), .95, .05))],
        "mutter": [lambda: say("06f_b03", .25, 1.44, 0, -1, pace=1.15), lambda: say("06f_b01", .32, 1.14, -1, -2), lambda: phrase((say("04f_b02", .48, .68, -1), .85, 0), (say("06f_b06", .04, .8, 0, -1), .85, .1))],
    },
}


# Vem som ropar till för vem, och hur många halvtoner lägre. Torpet har de lägsta rösterna här också.
CRIES = {"torp_1": (61, -1), "torp_2": (42, -1), "torp_3": (55, -.5), "stor_1": (6, 0), "stor_2": (59, -3), "stor_3": (53, 0), "stor_4": (58, 0)}
for _voice, (_who, _tone) in CRIES.items():
    VOICES[_voice]["oj"] = [lambda w=_who, t=_tone, v=v: cry(w, v, t) for v in (1, 2)]


def variants():
    """(namnet, varianterna) för varje röst och svar, som i catalog.py och SoundBank: "rost_torp_1_val"."""
    return {f"rost_{voice}_{mood}": lines for voice, moods in VOICES.items() for mood, lines in moods.items()}


# Så mycket svagare än hela lätet får det ligga som en telefon eller en bärbar dator klarar att spela, och så mycket lyfts det som mest.
SMALL_SPEAKER, MOST_LIFT = 6, 14


def clear(x):
    """Ett hummande med stängd mun ligger nästan helt under 400 Hz, och där är en liten högtalare tyst. Övertonerna lyfts."""
    band = butter(2, (420, 4500), "bandpass", fs=SR, output="sos")
    x = x / np.max(np.abs(x))
    # En aning överstyrning ger övertoner också där det knappt fanns några.
    warm = np.tanh(2.2 * x) / np.tanh(2.2)
    high = sosfiltfilt(band, .6 * x + .4 * warm)
    lift = np.clip(loudness(x, SR, .1) - SMALL_SPEAKER - loudness(high, SR, .1), 0, MOST_LIFT)
    return unit(highpass(x, 90, SR) + (10 ** (lift / 20) - 1) * high)


def make(name, rng, v):
    """Lite gårdsplan runt, som för allt annat som är inspelat inomhus och tätt inpå."""
    return room(clear(variants()[name][v]()), SR, .28, .13, rng, bright=2600, stereo=False)
