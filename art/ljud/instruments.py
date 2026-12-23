"""
Musikens instrument, spelade på inspelade toner i inspelningar/instrument/: durspel (ett Hohner i G och D),
fiol, kontrabas och trummor. Nyckelharpan är fiolen utan vibrato, i en mörkare låda och med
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
