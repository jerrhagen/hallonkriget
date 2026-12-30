"""
En röst i en annan ton och en annan kropp, var för sig (PSOLA). När bandet går fortare blir både tonen och munnen mindre, och det
håller bara för små steg. Här klipps rösten i stället vid varje svängning i stämbanden, och bitarna läggs tätare eller glesare: då
ändras tonen men inte vem det är, och tonen kan få vilken väg som helst, upp som en fråga eller ned som en suck.
"""
import numpy as np
from scipy import ndimage
from scipy.signal import butter, sosfiltfilt

from recordings import resampled

STEP = .005


def pitch(x, sr, low=65, high=560):
    """Tonen i Hz var femte millisekund, och noll där det inte finns någon."""
    y = sosfiltfilt(butter(3, 900, "lowpass", fs=sr, output="sos"), x)
    n, near, far = int(.03 * sr), int(sr / high), int(sr / low)
    y = np.pad(y, (n, n + 2 * far))
    loud = np.sqrt(np.maximum(ndimage.uniform_filter1d(y ** 2, n), 0))

    def track(near, far):
        found = []
        for at in range(n, len(y) - n - 2 * far + 1, int(STEP * sr)):
            a = y[at - n // 2:at + n // 2 + far]
            head = a[:n]
            energy = np.convolve(a ** 2, np.ones(n), "valid")[near:far + 1]
            fits = np.correlate(a, head, "valid")[near:far + 1] / np.sqrt(energy * (head @ head) + 1e-12)
            # Den kortaste som är nästan lika bra som den bästa: annars väljs dubbla svängningen.
            peaks = np.flatnonzero((fits[1:-1] >= fits[:-2]) & (fits[1:-1] >= fits[2:])) + 1
            good = peaks[fits[peaks] > .93 * fits.max()] if len(peaks) else peaks
            sounds = len(good) and fits[good[0]] > .6 and loud[at] > .05 * loud.max()
            found.append(sr / (near + good[0]) if sounds else 0)
        return np.array(found)

    first = track(near, far)
    if not (first > 0).any():
        return first
    usual = np.median(first[first > 0])
    return track(max(near, int(sr / (usual * 1.8))), min(far, int(sr / (usual * .6))))


def _marks(x, sr, tone):
    """Var varje svängning har sin topp."""
    y = sosfiltfilt(butter(3, 900, "lowpass", fs=sr, output="sos"), x)
    y = y if abs(y.max()) > abs(y.min()) else -y

    def period(at):
        return sr / tone[min(len(tone) - 1, int(at / sr / STEP))]

    start = int(np.argmax(y))
    marks = [start]
    for way in (1, -1):
        at = start
        while True:
            p = period(at)
            a, b = sorted((int(at + way * p * .8), int(at + way * p * 1.2)))
            if a < 0 or b >= len(y):
                break
            at = a + int(np.argmax(y[a:b + 1]))
            marks.append(at)
    return np.array(sorted(marks))


def reshaped(x, sr, body=0, hz=None, curve=(0,), own=.5, pace=1.0):
    """
    body är halvtoner på själva kroppen: uppåt är en mindre mun. hz är tonen i mitten, curve dess väg i halvtoner från början till
    slut, och own hur mycket av den inspelades egen melodi som är kvar. pace under 1 är långsammare.
    """
    length = len(x) / pace
    if body:
        x = resampled(x, 2 ** (body / 12))
    tone = pitch(x, sr)
    heard = np.flatnonzero(tone)
    if len(heard) < 6:
        return x
    tone = np.interp(np.arange(len(tone)), heard, ndimage.median_filter(tone[heard], 7, mode="nearest"))
    tone = ndimage.gaussian_filter1d(tone, 2)
    marks = _marks(x, sr, tone)
    middle = np.median(tone[heard])
    first, last = heard[0] / len(tone), heard[-1] / len(tone)

    def wanted(part):
        along = np.clip((part - first) / max(last - first, .01), 0, 1) * (len(curve) - 1)
        i = min(int(along), max(len(curve) - 2, 0))
        s = along - i
        way = curve[i] + (curve[min(i + 1, len(curve) - 1)] - curve[i]) * s * s * (3 - 2 * s)
        kept = own * 12 * np.log2(tone[min(len(tone) - 1, int(part * len(tone)))] / middle)
        return (hz or middle) * 2 ** ((way + np.clip(kept, -5, 5)) / 12)

    out = np.zeros(int(length) + sr // 10)
    at = 0.0
    while at < length:
        part = at / length
        near = int(np.argmin(np.abs(marks - part * len(x))))
        source = sr / tone[min(len(tone) - 1, int(part * len(tone)))]
        half = int(source)
        gap = sr / wanted(part)
        # Utanför det marken täcker (andningen före och efter) tas biten där den ligger, utan att vänta på en svängning.
        centre = marks[near] if abs(marks[near] - part * len(x)) < source else int(part * len(x))
        a, b = centre - half, centre + half + 1
        grain = np.pad(x[max(a, 0):min(b, len(x))], (max(-a, 0), max(b - len(x), 0))) * np.hanning(b - a)
        o = int(round(at)) - half
        s0, s1 = max(-o, 0), min(len(grain), len(out) - o)
        if s1 > s0:
            out[o + s0:o + s1] += grain[s0:s1] * min(1.5, gap / source)
        at += gap
    # Läpparna smackar före och efter. Bara det som ligger intill själva tonen är med.
    out = out[:int(length)]
    sounds = np.interp(np.arange(len(out)) / sr, [first * length / sr - .035, first * length / sr, last * length / sr + .015, last * length / sr + .07], [0, 1, 1, 0])
    return out * sounds
