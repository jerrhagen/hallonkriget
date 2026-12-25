"""
Musikens instrument, spelade på inspelade toner i inspelningar/instrument/: durspel (ett Hohner i G och D),
fiol, gitarr, blockflöjt, klarinett, kontrabas och trummor. Nyckelharpan är fiolen utan vibrato, i en mörkare låda och med
resonanssträngar, eftersom det inte finns någon fri inspelad nyckelharpa.
"""
from functools import lru_cache

import numpy as np
from scipy import ndimage, signal

from dsp import TAU, bandpass, fade, highpass, hz, lowpass
from recordings import clip, envelope, load, resampled, unit

# Ton i inspelningen: (miditon, cent att stämma om, slingans början och slut i sampel vid 44100 Hz).
# Slingorna är ur ljudbankens egen SFZ-fil. Stämningen är mätt, eftersom de två tungorna i varje ton
# svävar mot varandra och mitten av dem ska ligga på tonen. Filnamnen ligger en oktav över det som låter.
REEDS = {
    "B3": (47, -30, 36018, 62654), "D4": (50, -30, 49751, 69153), "Fs4": (54, -20, 46413, 79367),
    "G4": (55, -22, 66543, 93290), "A4": (57, -20, 60366, 74543), "B4": (59, -15, 76136, 91082),
    "C5": (60, -18, 72926, 86200), "D5": (62, -25, 73008, 86264), "E5": (64, -20, 65908, 83784),
    "Fs5": (66, -16, 85013, 94643), "G5": (67, -18, 78733, 97217), "A5": (69, -21, 85262, 93453),
    "B5": (71, -13, 75333, 82273), "C6": (72, -21, 101921, 108876), "D6": (74, -13, 50588, 59478),
    "E6": (76, -19, 86641, 93093), "G6": (79, -7, 58658, 63555),
}
FIDDLE = {"G3": 55, "A3": 57, "C4": 60, "E4": 64, "G4": 67, "A4": 69, "C5": 72, "E5": 76, "G5": 79, "A5": 81, "C6": 84}
# Kontrabasens namn ligger en oktav under det som låter. Decimalerna är mätta: strängarna var inte helt stämda.
PIZZ = {"E0": 28, "G0": 31, "As0": 34, "C1": 36, "D1": 37.94, "E1": 40.12, "Fs1": 42.09, "Gs1": 44.08, "A1": 44.74, "Cs2": 49, "E2": 52}

# Gitarren är stämd på några cent när; talen är de mätta.
GUITAR = {"D2": 37.98, "E2": 40.01, "G2": 43.09, "A2": 45.01, "B2": 47.08, "D3": 50.04, "Fs3": 54.03, "A3": 57.09, "Cs4": 61.17,
          "E4": 64, "G4": 67.03, "A4": 69.03, "B4": 71.13, "D5": 74.1, "E5": 76.05, "G5": 78.99}
FLUTE = {"C5": 72, "D5": 74, "E5": 76, "Fs5": 78, "G5": 79, "A5": 81, "B5": 83, "D6": 86}
CLARINET = {"D3": 50, "F3": 53.14, "Bb3": 57.98, "D4": 62.09, "F4": 65.02, "Bb4": 70.09, "D5": 74.05}


def nearest(table, midi, key=lambda v: v):
    return min(table, key=lambda k: abs(key(table[k]) - midi))


def loudest(x, sr):
    return envelope(x, sr, .1).max() + 1e-9


def smooth(x, f, sr):
    return signal.sosfiltfilt(signal.butter(2, f, "lowpass", fs=sr, output="sos"), x)


class Accordion:
    """Ett durspel: riktiga tungor, bälgens ansats och ljudet när knappen släpps."""

    def __init__(self, sr):
        self.sr = sr

    @lru_cache(maxsize=None)
    def _sample(self, name):
        x = load(f"instrument/dragspel_{name}", self.sr)
        k = self.sr / 44100
        a, b = int(REEDS[name][2] * k), min(len(x) - 1, int(REEDS[name][3] * k))
        # Slingan görs längre än någon ton i musiken, med en kort överkorsning i varje skarv.
        m = int(.02 * self.sr)
        ramp = np.linspace(0, 1, m)
        body = x[a:b].copy()
        body[-m:] = body[-m:] * (1 - ramp) + x[a - m:a] * ramp
        out = np.concatenate([x[:a]] + [body] * int(np.ceil(8 * self.sr / len(body))))
        release = load(f"instrument/dragspel_{name}_rel", self.sr)
        level = np.sqrt(np.mean(x[a:b] ** 2))
        # Några tungor kommer igång långsamt. Tonen börjar där bälgen har fått fatt i dem.
        start = max(0, int(np.argmax(envelope(x, self.sr, .01) > .4 * level)) - int(.008 * self.sr))
        return out[start:] / level, release / level

    def note(self, f0, secs, rng, attack=.03, release=.07):
        midi = 69 + 12 * np.log2(f0 / 440)
        name = nearest(REEDS, midi, lambda v: v[0])
        body, end = self._sample(name)
        speed = 2 ** ((midi - REEDS[name][0] + (REEDS[name][1] + rng.uniform(-2, 2)) / 100) / 12)
        n = int((secs + release) * self.sr)
        skip = int(rng.uniform(.002, .012) * self.sr)
        x = resampled(body[skip:skip + int(n * speed) + 4], speed)[:n]
        t = np.arange(len(x)) / self.sr
        x = x * np.minimum(1, t / attack) * np.clip((secs + release - t) / release, 0, 1) ** 1.5
        rel = resampled(end, speed)
        out = np.zeros(max(len(x), int(secs * self.sr) + len(rel)))
        out[:len(x)] += x
        out[int(secs * self.sr):int(secs * self.sr) + len(rel)] += .22 * fade(rel, self.sr, .03, .05)
        return out


@lru_cache(maxsize=None)
def _string(name, sr, vibrato):
    """
    En fiolton med jämn tonhöjd och jämn styrka. Tonhöjden mäts på grundtonen och räknas bort ur
    farten; så mycket av vibratot som vibrato säger får vara kvar. Då går tonerna att sätta ihop till en
    låt utan att det svajar olika i varje.
    """
    x = highpass(load(f"instrument/fiol_{name}", sr), 120, sr)
    e = envelope(x, sr, .03)
    x = x[int(np.argmax(e > .08 * np.percentile(e, 90))):][:int(7 * sr)]
    f = hz(FIDDLE[name])
    ground = signal.sosfiltfilt(signal.butter(2, [f * .85, f * 1.18], "bandpass", fs=sr, output="sos"), x)
    phase = np.unwrap(np.angle(signal.hilbert(ground)))
    now = smooth(np.gradient(phase) * sr / TAU, 25, sr)
    now = np.clip(now, f * .96, f * 1.04)
    now[:int(.12 * sr)] = np.median(now[int(.12 * sr):int(.5 * sr)])
    slow = smooth(now, 1.2, sr)
    # Läget i originalet för varje sampel i den rättade tonen.
    place = np.concatenate([[0], np.cumsum(slow / f * (now / slow) ** (1 - vibrato))])[:len(x)]
    y = np.interp(np.arange(int(place[-1])), place, np.arange(len(x)))
    y = ndimage.map_coordinates(x, [y], order=3, mode="nearest")
    return y / (envelope(y, sr, .09) + .08 * loudest(y, sr))


def bowed(notes, secs, sr, rng, vibrato=.35):
    """
    En stämma spelad med stråke. notes: (start, längd, frekvens, styrka, bunden). Där tonen inte är
    bunden vänder stråken och ansatsen ur inspelningen hörs; en bunden ton tar vid mitt i strängens klang.
    """
    n = int(secs * sr)
    out = np.zeros(n + sr)
    join = .022
    for i, (s, l, f, a, slurred) in enumerate(notes):
        midi = 69 + 12 * np.log2(f / 440) + rng.normal(0, .025)
        name = nearest(FIDDLE, midi + .4)
        x = _string(name, sr, vibrato)
        speed = 2 ** ((midi - FIDDLE[name]) / 12)
        following = notes[i + 1] if i + 1 < len(notes) else None
        last = following is None or following[0] > s + l + .03
        tied = not last and following[4]
        length = l + (join if tied else .05 if last else 0)
        first = rng.uniform(.35, 2.2) if slurred else .012
        a0 = int(first * sr)
        y = resampled(x[a0:a0 + int(length * sr * speed) + 4], speed)[:int(length * sr)]
        t = np.arange(len(y)) / sr
        shape = np.minimum(1, t / (join if slurred else .03))
        shape *= .84 + .16 * np.sin(np.pi * np.minimum(1, t / max(l, .1)))
        # Före ett nytt stråk lättar trycket, men strängen tystnar inte helt.
        left = length - t
        shape *= np.clip(left / join, 0, 1) if tied else np.clip(left / (.09 if last else .035), 0, 1)
        if not slurred:
            shape *= 1 + .25 * np.exp(-t / .05)
        i0 = int(s * sr)
        k = min(len(y), len(out) - i0)
        if k > 0:
            out[i0:i0 + k] += (a * shape * y)[:k]
    return out[:n]


def fiddle(notes, secs, sr, rng):
    return bowed(notes, secs, sr, rng)


def keyed_fiddle(notes, secs, sr, rng):
    """Nyckelharpan: rak ton, mörkare låda, knäpp från nycklarna och resonanssträngar som ligger kvar."""
    x = bowed(notes, secs, sr, rng, vibrato=0)
    x = x + .9 * bandpass(x, 330, 620, sr, 1) + .5 * bandpass(x, 1000, 1500, sr, 1)
    x = lowpass(x, 4200, sr, 1)
    t = np.arange(int(1.9 * sr)) / sr
    tail = np.zeros(len(t))
    for f in (146.83, 220, 293.66, 329.63, 369.99, 392, 440, 493.88, 554.37, 587.33, 659.26, 739.99, 783.99, 880):
        for detune in (1, 1.0017):
            tail += np.sin(TAU * f * detune * t + rng.uniform(0, TAU)) * np.exp(-t / .5) * (293.66 / f) ** .3
    tail /= np.sqrt(np.sum(tail ** 2))
    out = x + .16 * signal.fftconvolve(x, tail)[:len(x)]
    key = decayed_key(sr)
    for s, l, f, a, slurred in notes:
        i = int(s * sr)
        k = min(len(key), len(out) - i)
        if k > 0:
            out[i:i + k] += .12 * a * key[:k]
    return out


@lru_cache(maxsize=None)
def decayed_key(sr):
    x = clip("trabit_1", .002, .08, sr, hp=300, lp=2500, fade_in=.0005)
    return unit(x * np.exp(-np.arange(len(x)) / sr / .01))


def double_bass(f0, secs, sr, rng):
    """En knäppt ton på kontrabasen."""
    midi = 69 + 12 * np.log2(f0 / 440)
    name = nearest(PIZZ, midi)
    x = load(f"instrument/kontrabas_{name}", sr)
    x = resampled(x[:int(3 * sr)], 2 ** ((midi - PIZZ[name]) / 12))
    x = x[:int((secs + .18) * sr)] / loudest(x, sr)
    return fade(highpass(x, 35, sr), sr, .001, min(.16, len(x) / sr / 2))


def bass_drum(sr, rng, strong=False):
    x = load("instrument/bastrumma_f" if strong else "instrument/bastrumma_mf1", sr)
    x = x[:int(2.2 * sr)]
    return fade(x * np.exp(-np.arange(len(x)) / sr / .5) / loudest(x, sr), sr, .002, .4)


def snare(sr, rng, a=1.0):
    """En marschtrumma med repspända skinn."""
    layer = "vl3" if a > .45 else "vl2"
    take = {"vl3": ("rr1", "rr3"), "vl2": ("rr1", "rr2")}[layer][rng.integers(2)]
    x = load(f"instrument/virvel_{layer}_{take}", sr)[:int(.6 * sr)]
    return a * fade(x / np.abs(x).max(), sr, .0005, .25)


# ---- Gitarren, flöjten och klarinetten ----

@lru_cache(maxsize=None)
def _plucked(name, sr):
    x = load(f"instrument/gitarr_{name}", sr)
    start = max(0, int(np.argmax(envelope(x, sr, .004) > .12 * np.abs(x).max())) - int(.004 * sr))
    x = highpass(x[start:], 70, sr)
    return x / loudest(x, sr)


def guitar(f0, secs, sr, rng, release=.16):
    """En knäppt sträng som får klinga så länge som sägs, eller tills den har dött ut."""
    midi = 69 + 12 * np.log2(f0 / 440)
    name = nearest(GUITAR, midi)
    x = resampled(_plucked(name, sr), 2 ** ((midi + rng.normal(0, .02) - GUITAR[name]) / 12))
    x = x[:int((secs + release) * sr)]
    # Ett svagare anslag är också ett mörkare.
    x = lowpass(x, rng.uniform(4200, 6500), sr, 1)
    return fade(x, sr, .0008, min(release, len(x) / sr / 2))


@lru_cache(maxsize=None)
def _blown(kind, name, sr):
    """En blåst ton från ansatsen, i jämn styrka, förlängd med sitt eget slut så att den räcker till en hel takt."""
    x = highpass(load(f"instrument/{kind}_{name}", sr), 150 if kind == "flojt" else 90, sr)
    e = envelope(x, sr, .02)
    x = x[max(0, int(np.argmax(e > .1 * np.percentile(e, 90))) - int(.004 * sr)):]
    level = np.sqrt(np.mean(x[int(.3 * sr):int(1.2 * sr)] ** 2))
    # Skarven läggs där vågen liknar sig själv mest, så att den inte hörs.
    a, m = int(.7 * sr), int(.09 * sr)
    piece = x[a:a + m]
    late = x[int(1.25 * sr):int(1.65 * sr)]
    match = signal.fftconvolve(late, piece[::-1], mode="valid") / np.sqrt(ndimage.uniform_filter1d(late ** 2, m)[m // 2:][:len(late) - m + 1] + 1e-9)
    b = int(1.25 * sr) + int(np.argmax(match))
    ramp = np.linspace(0, 1, m)
    body = x[a + m:b + m].copy()
    body[-m:] = body[-m:] * (1 - ramp) + piece * ramp
    return np.concatenate([x[:a + m]] + [body] * int(np.ceil(6 * sr / len(body)))) / level


def blown(kind, table, notes, secs, sr, rng):
    """
    En stämma på ett blåsinstrument. notes som i bowed: är tonen bunden byter fingrarna mitt i luften, annars hörs tungan. Andetaget
    dör ut på det sista av tonen, och en lång ton växer och lägger sig.
    """
    n = int(secs * sr)
    out = np.zeros(n + sr)
    join = .018
    for i, (s, l, f, a, slurred) in enumerate(notes):
        midi = 69 + 12 * np.log2(f / 440) + rng.normal(0, .02)
        name = nearest(table, midi)
        x = _blown(kind, name, sr)
        speed = 2 ** ((midi - table[name]) / 12)
        following = notes[i + 1] if i + 1 < len(notes) else None
        last = following is None or following[0] > s + l + .03
        tied = not last and following[4]
        length = l + join if tied else l * .97 if not last else l
        first = rng.uniform(.25, .5) if slurred else 0
        y = resampled(x[int(first * sr):int(first * sr) + int(length * sr * speed) + 4], speed)[:int(length * sr)]
        t = np.arange(len(y)) / sr
        left = length - t
        shape = np.minimum(1, t / (join if slurred else .012)) * (.86 + .14 * np.sin(np.pi * np.minimum(1, t / max(l, .12))))
        shape *= np.clip(left / (join if tied else .14 if last else .05), 0, 1)
        i0 = int(s * sr)
        k = min(len(y), len(out) - i0)
        if k > 0:
            out[i0:i0 + k] += (a * shape * y)[:k]
    return out[:n]


def flute(notes, secs, sr, rng):
    """En blockflöjt i trä, som en spilåpipa. Den låter en oktav över fiolen om tonerna gör det."""
    return lowpass(blown("flojt", FLUTE, notes, secs, sr, rng), 6500, sr, 1)


def clarinet(notes, secs, sr, rng):
    return lowpass(blown("klarinett", CLARINET, notes, secs, sr, rng), 5200, sr, 1)
