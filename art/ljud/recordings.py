"""
Inspelningarna i inspelningar/: läsa, hitta anslag, klippa och tvätta. Vem som har spelat in vad och
med vilken licens står i KALLOR.md. Läsningen går genom paketet soundfile.
"""
from functools import lru_cache
from pathlib import Path

import numpy as np
from scipy import ndimage, signal

from dsp import fade, highpass, lowpass, read_audio

FOLDER = Path(__file__).resolve().parent / "inspelningar"


@lru_cache(maxsize=None)
def load(name, sr):
    """En inspelning i mono. Vektorn delas: ändra den inte på plats."""
    file = next(f for f in (FOLDER / f"{name}.flac", FOLDER / f"{name}.ogg") if f.exists())
    x, own, _ = read_audio(file)
    x = x if x.ndim == 1 else x.mean(axis=1)
    if own != sr:
        x = signal.resample_poly(x, sr, own)
    x.flags.writeable = False
    return x


def envelope(x, sr, secs):
    w = max(3, int(secs * sr))
    return np.sqrt(np.maximum(ndimage.uniform_filter1d(x ** 2, w), 0))


@lru_cache(maxsize=None)
def cleaned(name, sr, db):
    """
    Inspelningen utan sitt stadiga brus. Bruset mäts där det är tystast, per frekvens, och det som
    inte höjer sig över det sänks med högst så många dB. Mjukt i tid och frekvens, så att det inte porlar.
    """
    x = load(name, sr)
    _, _, s = signal.stft(x, sr, nperseg=1024, noverlap=768)
    level = np.abs(s)
    # Digital tystnad är inget brus att mäta på.
    heard = level[:, level.sum(axis=0) > level.sum(axis=0).max() * 1e-4]
    noise = np.percentile(heard, 12, axis=1)[:, None] * 2.2 + 1e-9
    gain = np.clip((ndimage.uniform_filter(level, (3, 5)) / noise - 1) / 2, 0, 1)
    gain = ndimage.uniform_filter(gain, (3, 3))
    floor = 10 ** (-db / 20)
    _, y = signal.istft(s * (floor + (1 - floor) * gain), sr, nperseg=1024, noverlap=768)
    y = np.pad(y, (0, max(0, len(x) - len(y))))[:len(x)]
    y.flags.writeable = False
    return y


def hit(name, near, sr, within=.12):
    """Sekunden där anslaget närmast near börjar."""
    a = max(0, int((near - within) * sr))
    e = envelope(load(name, sr)[a:int((near + within) * sr)], sr, .002)
    return max(0, (a + int(np.argmax(e > .12 * e.max()))) / sr - .003)


def gap(name, near, sr, within=.25):
    """Sekunden där det är som tystast omkring near."""
    a = max(0, int((near - within) * sr))
    return (a + int(np.argmin(envelope(load(name, sr)[a:int((near + within) * sr)], sr, .05)))) / sr


def clip(name, start, end, sr, hp=60, lp=None, clean=0, fade_in=.004, fade_out=.06, speed=1.0):
    """Ett stycke ur en inspelning. speed under 1 gör det långsammare och mörkare, som ett varvtal."""
    x = cleaned(name, sr, clean) if clean else load(name, sr)
    x = x[int(start * sr):int(end * sr)]
    if speed != 1:
        x = resampled(x, speed)
    x = highpass(x - x.mean(), hp, sr)
    if lp:
        x = lowpass(x, lp, sr)
    return fade(x, sr, min(fade_in, len(x) / sr / 3), min(fade_out, len(x) / sr / 2))


def resampled(x, speed):
    """Uppspelning i en annan fart, med kubisk interpolation."""
    if speed > 1:
        x = signal.sosfiltfilt(signal.butter(6, .92 / speed, output="sos"), x)
    return ndimage.map_coordinates(x, [np.arange(0, len(x) - 1, speed)], order=3, mode="nearest")


def unit(x):
    """Toppen till 1, så att delarna i ett sammansatt ljud kan vägas mot varandra."""
    return x / (np.abs(x).max() + 1e-9)
