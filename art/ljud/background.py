"""
Sommar på landet, i två slingor med olika längd: luften (vind i granarna och gräshoppor) och fåglarna.
De går i otakt med varandra, så att blandningen inte upprepar sig förrän efter en dryg halvtimme.
Allt läggs runt slutet, så att skarven inte hörs.
"""
import numpy as np

from synth import TAU, bandpass, curve, mix_wrapped, drift, room, seeded_rng

SR = 32000


def wrapped_noise(rng, n, shape):
    """Brus med spektrumet form(frekvens), periodiskt på n sampel."""
    f = np.fft.rfftfreq(n, 1 / SR)
    x = np.fft.irfft(shape(f) * np.exp(1j * rng.uniform(0, TAU, len(f))), n)
    return x / np.std(x)


def wrapped_wave(rng, n, periods):
    """Långsam rörelse 0–1 som går jämnt ut på n sampel."""
    t = np.arange(n) / n
    x = sum(rng.uniform(.5, 1) * np.sin(TAU * (k * t + rng.uniform())) for k in periods)
    return (x - x.min()) / (x.max() - x.min())


def luft():
    rng = seeded_rng("luft")
    n = int(37 * SR)
    gust = wrapped_wave(rng, n, (1, 2, 3, 5, 7))
    rush = wrapped_noise(rng, n, lambda f: np.exp(-((np.log2(np.maximum(f, 1) / 520)) / 1.1) ** 2) / np.sqrt(np.maximum(f, 30)))
    needles = wrapped_noise(rng, n, lambda f: np.exp(-((np.log2(np.maximum(f, 1) / 2300)) / .8) ** 2) / np.sqrt(np.maximum(f, 30)))
    out = rush * (.35 + .65 * gust) + .32 * needles * gust ** 1.8
    # Gräshoppor i ängen: korta raspande strofer, var och en från sitt håll.
    for singer in range(3):
        s = rng.uniform(0, 5)
        while s < 36:
            length = rng.uniform(1.1, 2.2)
            m = int(length * SR)
            t = np.arange(m) / SR
            beat_len = (15.5, 18, 13.5)[singer]
            rasp = np.maximum(0, np.sin(TAU * beat_len * t)) ** 1.5 * (.7 + .3 * np.sin(TAU * beat_len * 7 * t))
            call = bandpass(rng.standard_normal(m), (5200, 6200, 4700)[singer], (8200, 9500, 7300)[singer], SR)
            mix_wrapped(out, call * rasp * np.minimum(1, t / .5) * np.minimum(1, (length - t) / .12), s, SR, (.2, .13, .16)[singer])
            s += length + rng.uniform(3, 8)
    return out


def whistle(rng, points, sr=SR, over=.06):
    """En fågelton: nästan ren sinus längs en kurva av (sekund, Hz, styrka)."""
    n = int(points[-1][0] * sr)
    f = np.exp(curve([(p[0], np.log(p[1])) for p in points], n, sr))
    a = curve([(p[0], p[2]) for p in points], n, sr)
    phase = TAU * np.cumsum(f) / sr
    return a * (np.sin(phase) + over * np.sin(2 * phase))


def lovsangare(rng):
    """Mjuk fallande strof."""
    out, s = np.zeros(int(3.2 * SR)), 0.0
    k = 17
    for i in range(k):
        x = i / (k - 1)
        f = 4700 - 2100 * x ** .9 + rng.uniform(-120, 120)
        l = .07 + .06 * x
        tone = whistle(rng, [(0, f * 1.12, 0), (.015, f * 1.05, 1), (l * .6, f, .8), (l, f * .88, 0)])
        i0 = int(s * SR)
        out[i0:i0 + len(tone)] += tone * (.35 + .65 * np.sin(np.pi * (.12 + .8 * x)))
        s += l + .035 + .02 * x
    return out


def bofink(rng):
    """Drill som faller i steg och slutar med en snärt."""
    out, s = np.zeros(int(2.6 * SR)), 0.0
    for count, f, l in ((5, 4300, .09), (5, 3700, .085), (6, 3000, .07)):
        for _ in range(count):
            tone = whistle(rng, [(0, f * 1.25, 0), (.012, f * 1.18, 1), (l * .7, f * .85, .7), (l, f * .8, 0)])
            i0 = int(s * SR)
            out[i0:i0 + len(tone)] += tone
            s += l + .022
    for p in ([(0, 2600, 0), (.02, 2900, 1), (.09, 4300, .9), (.11, 4400, 0)], [(0, 4200, 0), (.02, 4000, 1), (.13, 2300, .6), (.16, 2200, 0)]):
        tone = whistle(rng, p)
        i0 = int(s * SR)
        out[i0:i0 + len(tone)] += tone
        s += .12
    return out


def koltrast(rng):
    """Några lugna flöjttoner och ett pladder."""
    out, s = np.zeros(int(3.2 * SR)), 0.0
    f = rng.uniform(1650, 1950)
    for _ in range(rng.integers(3, 6)):
        g = f * rng.choice([1, 1.122, 1.26, 1.335, 1.5, .89])
        l = rng.uniform(.16, .36)
        tone = whistle(rng, [(0, f, 0), (.03, (f + g) / 2, .9), (l * .5, g, 1), (l, g * rng.uniform(.93, 1.05), 0)], over=.1)
        i0 = int(s * SR)
        out[i0:i0 + len(tone)] += tone
        s += l * rng.uniform(.95, 1.25)
        f = g
    for _ in range(rng.integers(3, 7)):
        g = rng.uniform(2800, 4800)
        tone = whistle(rng, [(0, g, 0), (.01, g * 1.1, .3), (.045, g * rng.uniform(.75, 1.2), 0)])
        i0 = int(s * SR)
        out[i0:i0 + len(tone)] += tone
        s += .055
    return out


def talgoxe(rng):
    out, s = np.zeros(int(2.2 * SR)), 0.0
    for _ in range(rng.integers(3, 6)):
        for f, l in ((4600, .11), (3650, .16)):
            tone = whistle(rng, [(0, f, 0), (.015, f, 1), (l * .8, f * .99, .8), (l, f * .97, 0)], over=.12)
            i0 = int(s * SR)
            out[i0:i0 + len(tone)] += tone
            s += l + .03
    return out


def faglar():
    rng = seeded_rng("faglar")
    secs = 53
    n = int(secs * SR)
    out = np.zeros(n)
    plan = [(lovsangare, .55, (1.5, 14.2, 27.4, 41.0)), (koltrast, .6, (6.3, 11.0, 32.5, 37.2)),
            (bofink, .32, (19.5, 45.8)), (talgoxe, .2, (23.6, 49.6))]
    for bird, level, starts in plan:
        for s in starts:
            # Långt bort: mer skog än fågel.
            call = room(bird(rng), SR, 1.6, .75, rng, bright=5200, stereo=False)
            mix_wrapped(out, call, s + rng.uniform(-.4, .4), SR, level * rng.uniform(.75, 1.1))
    return out
