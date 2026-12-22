"""Musikens instrument: dragspel, fiol, nyckelharpa, bas och trummor. Additiv syntes med lite ojämn hand."""
import numpy as np
from scipy import signal

from synth import TAU, bandpass, formant_response, highpass, lowpass, drift, modes, burst, tone

# ---- Dragspel ----


def _reed(f):
    """En fri tunga av metall: många övertoner, mjukt fall över två kilohertz."""
    return 1 / (1 + (f / 2100) ** 2.2) * (1 + .5 * np.exp(-((f - 1150) / 420) ** 2))


def accordion(f0, secs, sr, rng, reeds=(-3.5, 4.5), attack=.035, release=.06, bright=1.0):
    """En ton med två tungor som svävar mot varandra. reeds är cent från f0; ±1200 är en oktav."""
    n = int((secs + release) * sr)
    t = np.arange(n) / sr
    out = np.zeros(n)
    bellows = 1 + .05 * drift(rng, n, sr, 5)
    for c in reeds:
        f = np.full(n, f0 * 2 ** ((c + rng.uniform(-.7, .7)) / 1200))
        f *= 1 - .006 * np.exp(-t / .02)  # tungan stiger till sin ton när luften kommer
        out += tone(f, lambda x: _reed(x / bright), sr, .75, rng.uniform(0, TAU), max_partial=40, top=min(7500, sr * .45))
    shape = np.minimum(1, t / attack) ** 1.3 * np.clip((secs + release - t) / release, 0, 1)
    shape *= .86 + .14 * np.exp(-t / .12)
    return out * shape * bellows / len(reeds)


# ---- Stråkar ----

def _body(name):
    """Lådans svar som tabell: några stora resonanser och ett myller av små."""
    rng = np.random.default_rng({"fiol": 4, "harpa": 11}[name])
    f = np.arange(0, 16000, 5.0)
    if name == "fiol":
        big = [(278, 60, .9), (465, 70, 1.0), (560, 90, .9), (1050, 380, .55), (2450, 1100, .6)]
        ceiling = 3300
    else:
        big = [(235, 70, 1.0), (390, 90, .9), (720, 160, .8), (1350, 380, .55), (2100, 700, .35)]
        ceiling = 2600
    h = .13 + formant_response(f, big)
    fine = np.zeros(len(f))
    for m in np.cumsum(rng.uniform(55, 150, 110)) + 200:
        fine += rng.uniform(-1, 1) / (1 + ((f - m) / 32) ** 2)
    h *= np.clip(1 + .55 * fine, .25, 2)
    return f, h / (1 + (f / ceiling) ** 3.2)


_BODIES = {k: _body(k) for k in ("fiol", "harpa")}


def bowed(notes, secs, sr, rng, body="fiol", vibrato=11, glide=.014, noise=.05):
    """
    En stämma spelad med stråke. notes: (start, längd, frekvens, styrka, bunden). Tonerna är en enda
    svängande sträng: tonhöjden glider mellan greppen, och stråken vänder där tonen inte är bunden.
    """
    n = int(secs * sr)
    t = np.arange(n) / sr
    if not notes:
        return np.zeros(n)
    logf = np.full(n, np.log2(notes[0][2]))
    shape = np.zeros(n)
    vib = np.zeros(n)
    scratch = np.zeros(n)
    for i, (s, l, f, a, slurred) in enumerate(notes):
        i0, i1 = int(s * sr), min(n, int((s + l) * sr))
        if i1 <= i0:
            continue
        logf[i0:] = np.log2(f) + rng.normal(0, 2.2) / 1200
        k = np.arange(i1 - i0) / sr
        onset_time = .05 if not slurred else .012
        start = .12 if not slurred else .8
        following = notes[i + 1] if i + 1 < len(notes) else None
        last = following is None or following[0] > s + l + .03
        release = .07 if last else .02
        e = (start + (1 - start) * np.minimum(1, k / onset_time)) * (.88 + .12 * np.sin(np.pi * np.minimum(1, k / max(l, .1))))
        left = l - k
        e *= np.clip(left / release, 0, 1) if last else np.clip(.35 + .65 * left / release, .35, 1)
        shape[i0:i1] = a * e
        if l > .4:
            vib[i0:i1] = np.clip((k - .16) / .25, 0, 1)
        if not slurred:
            scratch[i0:i1] += a * np.exp(-k / .03)
    b, aa = signal.butter(1, 1 / (TAU * glide), fs=sr)
    zi = signal.lfilter_zi(b, aa) * logf[0]
    logf = signal.lfilter(b, aa, logf, zi=zi)[0]
    shape = lowpass(shape, 45, sr, 1)
    speed = 5.4 + .4 * drift(rng, n, sr, 1.5)
    logf += vibrato / 1200 * vib * np.sin(TAU * np.cumsum(speed) / sr) + 1.6 / 1200 * drift(rng, n, sr, 9)
    ff, h = _BODIES[body]
    x = tone(2 ** logf, lambda f: np.interp(f, ff, h), sr, .95, max_partial=45, top=min(9000, sr * .45))
    hair = bandpass(rng.standard_normal(n), 1400, 5200, sr, 1)
    return shape * x * (1 + .05 * drift(rng, n, sr, 14)) + noise * hair * (.35 * shape + scratch)


def fiddle(notes, secs, sr, rng):
    return bowed(notes, secs, sr, rng, "fiol")


def keyed_fiddle(notes, secs, sr, rng):
    """Som fiolen, men rakare i tonen, med knarr från nycklarna och resonanssträngar som ligger kvar."""
    dry = bowed(notes, secs, sr, rng, "harpa", vibrato=3, glide=.005, noise=.045)
    n = int(1.6 * sr)
    t = np.arange(n) / sr
    tail = np.zeros(n)
    for f in (146.83, 220, 293.66, 329.63, 369.99, 440, 493.88, 554.37, 587.33, 659.26, 739.99):
        tail += np.sin(TAU * f * t + rng.uniform(0, TAU)) * np.exp(-t / .42)
        tail += .4 * np.sin(TAU * 2 * f * t + rng.uniform(0, TAU)) * np.exp(-t / .28)
    tail /= np.sqrt(np.sum(tail ** 2))
    out = dry + .15 * signal.fftconvolve(dry, tail)[: len(dry)]
    for s, l, f, a, slurred in notes:
        i = int(s * sr)
        key_click = modes(.03, [(1250, 1, .003), (560, .8, .005)], sr, rng) * .035 * a
        k = min(len(key_click), len(out) - i)
        if k > 0:
            out[i:i + k] += key_click[:k]
    return out


# ---- Trummor ----

def bass_drum(sr, rng, tau=.16):
    n = int(tau * 7 * sr)
    t = np.arange(n) / sr
    f = 58 + 44 * np.exp(-t / .03)
    x = np.sin(TAU * np.cumsum(f) / sr) * np.exp(-t / tau) + .35 * np.sin(TAU * 1.59 * np.cumsum(f) / sr) * np.exp(-t / (tau * .5))
    return x * np.minimum(1, t / .002) + .25 * burst(tau * 7, .008, 200, 1800, sr, rng)


def snare(sr, rng, a=1.0):
    """En mjuk marschtrumma av skinn, med lite sejare."""
    skin = modes(.22, [(188, 1, .045), (301, .6, .03), (437, .3, .02)], sr, rng)
    return a * (.8 * skin + .55 * burst(.22, .045, 1300, 6500, sr, rng))
