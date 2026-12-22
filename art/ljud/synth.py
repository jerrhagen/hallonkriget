"""Verktygen som ljuden byggs av: brus, filter, klingande moder, stråkar, tungor och röster.

Allt är vanliga numpy-vektorer med värden kring noll. Nivån bestäms först när ljudet skrivs
(se catalog.py), så här inne spelar bara förhållandena mellan delarna roll.
"""
import wave
import zlib

import numpy as np
from scipy import signal

TAU = 2 * np.pi


def seeded_rng(name):
    """En egen slumpgenerator per ljud, så att ett ändrat ljud inte ändrar de andra."""
    return np.random.default_rng(zlib.crc32(name.encode()))


def times(secs, sr):
    return np.arange(int(secs * sr)) / sr


def bandpass(x, lo, hi, sr, order=2):
    hi = min(hi, sr * 0.49)
    return signal.sosfilt(signal.butter(order, [lo, hi], "bandpass", fs=sr, output="sos"), x)


def lowpass(x, f, sr, order=2):
    return signal.sosfilt(signal.butter(order, min(f, sr * 0.49), "lowpass", fs=sr, output="sos"), x)


def highpass(x, f, sr, order=2):
    return signal.sosfilt(signal.butter(order, f, "highpass", fs=sr, output="sos"), x)


def curve(points, n, sr):
    """Rät linje mellan punkterna (sekund, värde)."""
    t, v = zip(*points)
    return np.interp(np.arange(n) / sr, t, v)


def drift(rng, n, sr, hz):
    """Långsam slump med medel 0 och spridning 1, som en hand som inte är helt stadig."""
    m = max(4, int(n / sr * hz) + 4)
    x = np.interp(np.linspace(0, m - 3, n), np.arange(m), rng.standard_normal(m))
    return x


def mix_in(out, x, at, sr, level=1.0):
    """Lägger x i out med början vid sekunden at. Det som inte får plats klipps bort."""
    i = max(0, int(at * sr))
    if i >= len(out):
        return
    k = min(len(x), len(out) - i)
    out[i:i + k] += level * x[:k]


def mix_wrapped(out, x, at, sr, level=1.0):
    """Som mix_in, men det som går över slutet fortsätter från början. Så blir en slinga hel."""
    i = int(round(at * sr))
    idx = (i + np.arange(len(x))) % len(out)
    np.add.at(out, idx, level * x)


def fade(x, sr, fade_in=0.002, out=0.01):
    """Kort in- och uttoning så att inget knäpper."""
    x = x.copy()
    a, b = max(1, int(fade_in * sr)), max(1, int(out * sr))
    x[:a] *= np.linspace(0, 1, a) if x.ndim == 1 else np.linspace(0, 1, a)[:, None]
    finish = 0.5 + 0.5 * np.cos(np.linspace(0, np.pi, b))
    x[-b:] *= finish if x.ndim == 1 else finish[:, None]
    return x


def trim(x, sr, floor_db=-55):
    """Tar bort tystnaden på slutet och tonar ut det sista."""
    level = np.abs(x) if x.ndim == 1 else np.abs(x).max(axis=1)
    heard = np.nonzero(level > level.max() * 10 ** (floor_db / 20))[0]
    return fade(x[: min(len(x), heard[-1] + int(.02 * sr))], sr, 0.0005, .02)


def modes(secs, partials, sr, rng=None):
    """Ett slaget föremål: dämpade sinustoner (frekvens, styrka, avklingning i sekunder till 1/e)."""
    t = times(secs, sr)
    out = np.zeros(len(t))
    for f, a, tau in partials:
        if f > sr * 0.47:
            continue
        phase = rng.uniform(-0.5, 0.5) if rng is not None else 0.0
        out += a * np.exp(-t / tau) * np.sin(TAU * f * t + phase)
    n = min(len(out), int(0.0006 * sr) + 1)
    out[:n] *= np.linspace(0, 1, n)
    return out


def burst(secs, tau, lo, hi, sr, rng):
    """En brusstöt som dör ut."""
    n = int(secs * sr)
    return bandpass(rng.standard_normal(n), lo, hi, sr) * np.exp(-np.arange(n) / sr / tau)


def formant_response(f, formants):
    """Styrkan vid frekvensen f (vektor) genom några formanter (mitt, bredd, styrka)."""
    h = 0.0
    for center, pan, g in formants:
        h = h + g / (1 + ((f - center) / (pan / 2)) ** 2)
    return h


def tone(f0, response, sr, tilt=1.0, phase0=0.0, max_partial=60, top=None):
    """
    En ton som följer frekvenskurvan f0. Varje överton får styrkan svar(frekvens) i varje ögonblick,
    så att vibrato och glidningar färgar klangen som i en riktig låda eller strupe.
    """
    top = top or sr * 0.45
    phase = TAU * np.cumsum(f0) / sr + phase0
    out = np.zeros(len(f0))
    for n in range(1, max_partial + 1):
        f = n * f0
        if f.min() > top:
            break
        a = np.where(f < top, response(f), 0.0) * n ** -tilt
        out += a * np.sin(n * phase + 0.7 * n * n)
    return out


def room(x, sr, secs, amount, rng, bright=4500, stereo=True):
    """Ett litet rum: brus som dör ut. Ger stereo om x är mono och stereo är sant."""
    n = int(secs * 1.6 * sr)
    t = np.arange(n) / sr
    channels = []
    for _ in range(2 if stereo else 1):
        tail = lowpass(rng.standard_normal(n), bright, sr) * np.exp(-t / (secs / 6.9 * 2))
        tail = highpass(tail, 180, sr)
        tail[: int(0.008 * sr)] = 0
        tail /= np.sqrt(np.sum(tail ** 2))
        channels.append(tail)
    out = []
    for k, tail in enumerate(channels):
        dry = x if x.ndim == 1 else x[:, min(k, x.shape[1] - 1)]
        wet = signal.fftconvolve(dry, tail)
        row = np.zeros(len(wet))
        row[: len(dry)] = dry
        out.append(row + amount * wet)
    return np.stack(out, axis=1) if stereo else out[0]


# ---- Nivå ----

def k_weight(x, sr):
    """Örats vägning som i ITU-R BS.1770, räknad ur de analoga filtren för valfri samplingsfrekvens."""
    f0, g, q = 1681.974450955533, 3.999843853973347, 0.7071752369554196
    k = np.tan(np.pi * f0 / sr)
    vh, vb = 10 ** (g / 20), (10 ** (g / 20)) ** 0.4996667741545416
    a0 = 1 + k / q + k * k
    b = [(vh + vb * k / q + k * k) / a0, 2 * (k * k - vh) / a0, (vh - vb * k / q + k * k) / a0]
    a = [1, 2 * (k * k - 1) / a0, (1 - k / q + k * k) / a0]
    y = signal.lfilter(b, a, x, axis=0)
    f0, q = 38.13547087602444, 0.5003270373238773
    k = np.tan(np.pi * f0 / sr)
    a0 = 1 + k / q + k * k
    return signal.lfilter([1, -2, 1], [1, 2 * (k * k - 1) / a0, (1 - k / q + k * k) / a0], y, axis=0)


def loudness(x, sr, window):
    """Högsta hörbara nivån i dB, mätt i fönster så många sekunder långa. Kanalerna summeras."""
    y = k_weight(np.concatenate([x, np.zeros((int(window * sr),) + x.shape[1:])]), sr) ** 2
    if y.ndim == 2:
        y = y.mean(axis=1)
    w = max(1, int(window * sr))
    c = np.concatenate([[0], np.cumsum(y)])
    mean = (c[w:] - c[:-w]) / w
    return 10 * np.log10(max(mean.max(), 1e-12))


def mean_loudness(x, sr):
    y = k_weight(x, sr) ** 2
    return 10 * np.log10(max(float(y.mean()), 1e-12))


def soft_peak(x, ceiling):
    """Rundar av topparna över 70 procent av taket i stället för att klippa dem."""
    knee = 0.7 * ceiling
    over = np.abs(x) > knee
    y = x.copy()
    y[over] = np.sign(x[over]) * (knee + (ceiling - knee) * np.tanh((np.abs(x[over]) - knee) / (ceiling - knee)))
    return y


# ---- Filer ----

def write_wav(file, x, sr, loop=False):
    """16 bitars WAV. En slinga får ett smpl-block, som Godot läser vid importen."""
    data = np.round(np.clip(x, -1, 1) * 32767).astype("<i2")
    channels = 1 if x.ndim == 1 else x.shape[1]
    with wave.open(str(file), "wb") as w:
        w.setnchannels(channels)
        w.setsampwidth(2)
        w.setframerate(sr)
        w.writeframes(data.tobytes())
    if loop:
        import struct
        smpl = struct.pack("<9I", 0, 0, int(1e9 / sr), 60, 0, 0, 0, 1, 0)
        smpl += struct.pack("<6I", 0, 0, 0, len(x) - 1, 0, 0)
        with open(file, "r+b") as f:
            f.seek(0, 2)
            f.write(b"smpl" + struct.pack("<I", len(smpl)) + smpl)
            size = f.tell()
            f.seek(4)
            f.write(struct.pack("<I", size - 8))


def read_wav(file):
    with wave.open(str(file), "rb") as w:
        sr, k = w.getframerate(), w.getnchannels()
        x = np.frombuffer(w.readframes(w.getnframes()), "<i2").astype(float) / 32767
    loop = b"smpl" in open(file, "rb").read()[-100:]
    return (x if k == 1 else x.reshape(-1, k)), sr, loop
