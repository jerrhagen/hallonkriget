"""Verktygen som ljuden klipps och blandas med: filter, toningar, rum, nivå och filer.

Allt är vanliga numpy-vektorer med värden kring noll. Nivån bestäms först när ljudet skrivs
(se catalog.py), så här inne spelar bara förhållandena mellan delarna roll.
"""
import struct
import wave
import zlib
from pathlib import Path

import numpy as np
import soundfile
from scipy import signal

TAU = 2 * np.pi


def seeded_rng(name):
    """En egen slumpgenerator per ljud, så att ett ändrat ljud inte ändrar de andra."""
    return np.random.default_rng(zlib.crc32(name.encode()))


def hz(midi):
    return 440 * 2 ** ((midi - 69) / 12)


def bandpass(x, lo, hi, sr, order=2):
    hi = min(hi, sr * 0.49)
    return signal.sosfilt(signal.butter(order, [lo, hi], "bandpass", fs=sr, output="sos"), x)


def lowpass(x, f, sr, order=2):
    return signal.sosfilt(signal.butter(order, min(f, sr * 0.49), "lowpass", fs=sr, output="sos"), x)


def highpass(x, f, sr, order=2):
    return signal.sosfilt(signal.butter(order, f, "highpass", fs=sr, output="sos"), x)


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
    with wave.open(str(file), "wb") as w:
        w.setnchannels(1 if x.ndim == 1 else x.shape[1])
        w.setsampwidth(2)
        w.setframerate(sr)
        w.writeframes(data.tobytes())
    if loop:
        smpl = struct.pack("<9I", 0, 0, int(1e9 / sr), 60, 0, 0, 0, 1, 0)
        smpl += struct.pack("<6I", 0, 0, 0, len(x) - 1, 0, 0)
        with open(file, "r+b") as f:
            f.seek(0, 2)
            f.write(b"smpl" + struct.pack("<I", len(smpl)) + smpl)
            size = f.tell()
            f.seek(4)
            f.write(struct.pack("<I", size - 8))


def write_ogg(file, x, sr, quality=.65):
    """OGG Vorbis, till det som är långt. Skrivs i bitar: biblioteket klarar inte minuter i ett svep."""
    with soundfile.SoundFile(str(file), "w", sr, 1 if x.ndim == 1 else x.shape[1], "VORBIS", format="OGG", compression_level=1 - quality) as f:
        for i in range(0, len(x), sr):
            f.write(x[i:i + sr])
    same_serial(Path(file))


def same_serial(file):
    """
    Strömmen i en OGG får ett slumpat nummer, så samma ljud skulle bli en ny fil i git varje gång. Här får
    alla nummer 1, och sidornas kontrollsummor räknas om (CRC-32 med polynomet 04c11db7, utan spegling).
    """
    table = []
    for i in range(256):
        c = i << 24
        for _ in range(8):
            c = (c << 1) ^ 0x04c11db7 if c & 0x80000000 else c << 1
        table.append(c & 0xffffffff)
    data, at = bytearray(file.read_bytes()), 0
    while at < len(data):
        assert data[at:at + 4] == b"OggS"
        count = data[at + 26]
        end = at + 27 + count + sum(data[at + 27:at + 27 + count])
        data[at + 14:at + 18] = struct.pack("<I", 1)
        data[at + 22:at + 26] = bytes(4)
        crc = 0
        for b in data[at:end]:
            crc = (crc << 8 & 0xffffffff) ^ table[crc >> 24 ^ b]
        data[at + 22:at + 26] = struct.pack("<I", crc)
        at = end
    file.write_bytes(data)


def read_audio(file):
    """(ljudet, samplingsfrekvensen, märkt som slinga?). En OGG blir en slinga först i spelet."""
    x, sr = soundfile.read(str(file))
    return x, sr, Path(file).suffix == ".wav" and b"smpl" in Path(file).read_bytes()[-100:]
