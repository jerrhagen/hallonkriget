"""Gårdens, gränssnittets och stridens ljud. En funktion per ljud; v är varianten (0, 1, 2)."""
import numpy as np

from synth import (TAU, bandpass, formant_response, highpass, curve, lowpass, mix_in, drift, modes, room, seeded_rng, burst,
                  times, tone, fade)

SR = 32000


def silence(secs):
    return np.zeros(int(secs * SR))


def dry(x, rng, amount=0.18, secs=0.25):
    """Lite gårdsplan runt ljudet: en kort, mörk studs."""
    return room(x, SR, secs, amount, rng, bright=2600, stereo=False)


# ---- Trä, sten och järn ----

def wood_hit(rng, base, secs=0.25, tau=0.03, hard=1.0):
    """Ett slag på trä: ett anslag och några snabbt dämpade, oharmoniska moder."""
    notes = [(base * k * rng.uniform(0.97, 1.03), a, tau * d) for k, a, d in
             ((1, 1, 1), (1.58, .7, .8), (2.41, .5, .6), (3.3, .32, .45), (4.7, .2, .3), (6.6, .12, .22))]
    x = modes(secs, notes, SR, rng)
    return x + hard * 0.8 * burst(secs, 0.005, 900, 6500, SR, rng)


def yxa(rng, v):
    out = silence(0.42)
    mix_in(out, wood_hit(rng, (205, 188, 226)[v], 0.35, 0.034, 1.5), 0.004, SR)
    mix_in(out, burst(0.3, 0.022, 250, 1500, SR, rng), 0.004, SR, 0.9)
    mix_in(out, modes(0.2, [(78, 1, 0.045)], SR), 0.004, SR, 0.7)
    for _ in range(5):  # flisor
        mix_in(out, burst(0.03, 0.003, 1800, 8000, SR, rng), rng.uniform(0.05, 0.2), SR, rng.uniform(.05, .18))
    return dry(out, rng)


def sag(rng, v):
    """Två drag med en bågsåg: fram hårt, tillbaka lätt."""
    beat_len = (0.34, 0.38, 0.31)[v]
    out = silence(beat_len * 4 + 0.15)
    for d in range(4):
        forward = d % 2 == 0
        n = int(beat_len * 0.92 * SR)
        place = np.linspace(0, 1, n)
        speed = np.sin(np.pi * place) ** 0.7
        teeth = np.cumsum(20 + 95 * speed) / SR
        bite = (0.35 + 0.65 * (teeth % 1.0) ** 2)
        noise = rng.standard_normal(n)
        squeeze = bandpass(noise, 700, 2400, SR) + 0.6 * bandpass(noise, 2400, 6000, SR) + 0.8 * bandpass(noise, 260, 480, SR)
        mix_in(out, squeeze * bite * speed * (1 + 0.15 * drift(rng, n, SR, 25)), d * beat_len, SR, 1.0 if forward else 0.5)
    return dry(out, rng, 0.12)


def hammare(rng, v):
    """Spik i bräda, två till fyra slag. Tonen stiger när spiken går in."""
    beat = ((0, .27, .53), (0, .3), (0, .24, .47, .72))[v]
    out = silence(beat[-1] + 0.35)
    for i, s in enumerate(beat):
        s += rng.uniform(0, 0.012)
        mix_in(out, wood_hit(rng, 330 + 22 * i, 0.25, 0.022, 0.9), s, SR, rng.uniform(.85, 1))
        nail = [(f * (1 + 0.03 * i) * rng.uniform(.99, 1.01), a, d) for f, a, d in
                ((2350, .3, .018), (3720, .2, .012), (5900, .1, .008))]
        mix_in(out, modes(0.12, nail, SR, rng), s, SR)
    return dry(out, rng)


def sten(rng, v):
    """En sten som bryts loss, skrapar och faller på högen."""
    length = (0.75, 0.6, 0.85)[v]
    out = silence(length + 0.45)
    n = int(length * SR)
    gravel = bandpass(rng.standard_normal(n), 300, 2600, SR) * (.25 + np.clip(drift(rng, n, SR, 28), 0, 2) ** 1.5)
    out[:n] += 0.75 * gravel * np.sin(np.linspace(0, np.pi, n)) ** 0.6
    for k in range(3):
        s = length + (0, 0.09, 0.15)[k] + rng.uniform(0, .015)
        f = rng.uniform(480, 640)
        clack = modes(0.2, [(f, 1, .012), (f * 1.83, .8, .009), (f * 2.9, .6, .006), (f * 4.3, .4, .004)], SR, rng)
        mix_in(out, clack + burst(0.2, .008, 400, 4000, SR, rng) + modes(.2, [(105, 1, .03)], SR), s, SR, (1, .45, .22)[k])
    return dry(out, rng, 0.15)


def lie(rng, v):
    """Ett tag med lien: ett svep som ljusnar och gräs som faller."""
    out = silence(0.75)
    n = int(0.55 * SR)
    x = np.linspace(0, 1, n)
    noise = rng.standard_normal(n)
    dark, bright = bandpass(noise, 900, 2600, SR), bandpass(noise, 2600, 7000, SR)
    shape = np.sin(np.pi * x ** (0.8, 0.95, 0.7)[v]) ** 2.2
    out[:n] += shape * (dark * (1 - .6 * x) + bright * (.25 + .75 * x))
    for _ in range(26):
        mix_in(out, burst(.02, .003, 2500, 9000, SR, rng), float(np.clip(rng.normal(.36, .09), .1, .52)), SR, rng.uniform(.1, .45))
    return out


def bubble(rng, f, secs=None):
    """En luftbubbla: en ton som stiger lite medan den dör."""
    tau = 9.0 / f + 0.008
    t = times(secs or tau * 6, SR)
    f0 = f * (1 + rng.uniform(0.1, 0.5) * t / (tau * 6))
    return np.sin(TAU * np.cumsum(f0) / SR) * np.exp(-t / tau) * np.minimum(1, t / 0.002)


def plask(rng, v):
    out = silence(0.95)
    mix_in(out, burst(.5, .07, 350, 3200, SR, rng) * np.minimum(1, times(.5, SR) / .012), 0, SR, .5)
    mix_in(out, modes(.3, [(130, 1, .05)], SR), .005, SR, .5)
    for _ in range(38):
        s = min(.75, abs(rng.normal(0.02, .24)))
        mix_in(out, bubble(rng, rng.uniform(380, 1700)), s + .02, SR, rng.uniform(.1, .5) * np.exp(-s * 3))
    return fade(out, SR, out=.1)


def kvarn(rng, v):
    """Stenen som går runt och drevets kuggar av trä, tre sekunder in och ut."""
    secs = 3.2
    n = int(secs * SR)
    t = np.arange(n) / SR
    turn = 0.5 + 0.5 * np.sin(TAU * 1.25 * t + v)
    target = bandpass(rng.standard_normal(n), 90, 420, SR) * (.6 + .4 * turn) + .22 * bandpass(rng.standard_normal(n), 700, 2600, SR) * turn
    out = 0.6 * target
    s = .05
    while s < secs - .2:
        mix_in(out, wood_hit(rng, rng.uniform(235, 265), .15, .018, .4), s, SR, rng.uniform(.3, .5))
        s += .2 + rng.uniform(-.006, .006)
    return out * curve([(0, 0), (.5, 1), (secs - .8, 1), (secs, 0)], n, SR)


def stad(rng, v):
    """Hammaren på städet: ett klart slag och ett litet studs."""
    out = silence(.8)
    f = (1180, 1235, 1140)[v]
    for s, a in ((0, 1), (.17, .28)):
        ring = [(f, .5, .11), (f * 2.08, .45, .08), (f * 3.17, .3, .05), (f * 4.6, .16, .03), (290, .6, .02)]
        mix_in(out, modes(.6, ring, SR, rng) + .5 * burst(.6, .004, 1200, 7000, SR, rng), s, SR, a)
    return dry(out, rng, .2)


def stickor(rng, v):
    out = silence(1.3)
    s = .02
    while s < 1.15:
        f = rng.uniform(2300, 2900)
        mix_in(out, modes(.05, [(f, 1, .005), (f * 1.7, .5, .003)], SR, rng), s, SR, rng.uniform(.5, 1))
        s += rng.choice([.11, .13, .24]) + rng.uniform(0, .02)
    return out


# ---- Djuren ----

def voice(rng, f0, formants, tilt, noise=0.1, rough=0.0, wobble=0.01):
    """Ett läte: strupton genom formanter, med ojämn tonhöjd, skrovlighet och luft."""
    n = len(f0)
    f0 = f0 * (1 + wobble * drift(rng, n, SR, 40))
    x = tone(f0, lambda f: formant_response(f, formants), SR, tilt, max_partial=70)
    phase = np.cumsum(f0) / SR
    if rough:
        x *= 1 - rough * (0.5 + 0.5 * np.sin(np.pi * phase * 2 / 2 + drift(rng, n, SR, 30)))
    luft = np.zeros(n)
    white = rng.standard_normal(n)
    for center, pan, g in formants:
        m = float(np.mean(center))
        b = max(120.0, float(np.mean(pan)))
        luft += float(np.mean(g)) * bandpass(white, max(60, m - b), m + b, SR, 1)
    luft *= 0.4 + 0.6 * (0.5 + 0.5 * np.sin(TAU * phase))
    return x / (np.std(x) + 1e-9) + noise * luft / (np.std(luft) + 1e-9)


def hona(rng, v):
    """Kackel: några korta toner och i en av varianterna ett långt på slutet."""
    plan = (((0, .09, 1), (.2, .08, .8), (.42, .1, .9)),
            ((0, .08, .7), (.17, .08, .8), (.34, .08, .9), (.52, .34, 1.1)),
            ((0, .12, 1), (.31, .09, .7)))[v]
    out = silence(plan[-1][0] + plan[-1][1] + .12)
    for s, length, a in plan:
        n = int(length * SR)
        x = np.linspace(0, 1, n)
        is_long = length > .2
        f0 = (430 + 330 * np.sin(np.pi * x ** .6) if is_long else 520 - 190 * x) * rng.uniform(.95, 1.05)
        call = voice(rng, f0, [(950, 350, 1), (1900, 500, .8), (3300, 800, .35)], .5, .22, .35, .015)
        mix_in(out, call * np.sin(np.pi * x ** .55) ** 1.2, s, SR, a)
    return dry(out, rng, .1)


def gas(rng, v):
    plan = (((0, .2), (.3, .24)), ((0, .26),), ((0, .16), (.23, .16), (.47, .26)))[v]
    out = silence(plan[-1][0] + plan[-1][1] + .15)
    for s, length in plan:
        n = int(length * SR)
        x = np.linspace(0, 1, n)
        # Rösten slår över: ljus början, ett hopp ner i bröstet.
        f0 = np.where(x < .28, 610, 455) * (1 + .06 * np.sin(np.pi * x)) * rng.uniform(.96, 1.04)
        f0 = lowpass(f0 - f0[0], 60, SR, 1) + f0[0]
        call = voice(rng, f0, [(1000, 420, 1), (1900, 500, .9), (3100, 800, .45), (480, 200, .15)], .15, .16, .3, .012)
        mix_in(out, call * np.minimum(1, x / .06) * np.minimum(1, (1 - x) / .22), s, SR)
    return dry(out, rng, .12)


def gris(rng, v):
    plan = (((0, .17), (.26, .13), (.45, .22)), ((0, .28),), ((0, .12), (.18, .14)))[v]
    out = silence(plan[-1][0] + plan[-1][1] + .1)
    for s, length in plan:
        n = int(length * SR)
        x = np.linspace(0, 1, n)
        f0 = (74 + 26 * np.sin(np.pi * x)) * (1 + .1 * drift(rng, n, SR, 45))
        call = voice(rng, f0, [(330, 160, 1), (780, 260, .7), (1500, 500, .3), (2600, 900, .12)], .25, .7, .4, .05)
        mix_in(out, call * np.sin(np.pi * x ** .7) ** .8, s, SR, rng.uniform(.8, 1))
    return dry(out, rng, .1)


def ko(rng, v):
    secs = (1.7, 1.35)[v % 2]
    n = int(secs * SR)
    x = np.linspace(0, 1, n)
    base = (112, 128)[v % 2]
    f0 = base * np.interp(x, [0, .15, .5, .8, 1], [.86, 1.05, 1.25, 1.18, .9])
    # Mun stängd, öppen, stängd: "mmmuuuh".
    opening = np.interp(x, [0, .22, .5, .85, 1], [0, .15, 1, .8, .3])
    formants = [(260 + 260 * opening, 110, 1), (640 + 330 * opening, 170, .15 + .5 * opening), (2300, 500, .02 + .07 * opening)]
    call = voice(rng, f0, formants, .55, .1, .22, .012)
    return dry(fade(call * np.interp(x, [0, .08, .4, .8, 1], [0, .5, 1, .8, 0]), SR, .03, .1), rng, .2, .4)


def far(rng, v):
    secs = (.95, .75)[v % 2]
    n = int(secs * SR)
    x = np.linspace(0, 1, n)
    t = np.arange(n) / SR
    wobble = np.sin(TAU * (7.6 + v * .5) * t + .4 * drift(rng, n, SR, 8))
    f0 = (318, 372)[v % 2] * np.interp(x, [0, .12, .7, 1], [.88, 1.04, 1, .87]) * (1 + .035 * wobble)
    call = voice(rng, f0, [(720, 200, 1), (1650, 300, .7), (2700, 500, .3)], .45, .16, .25, .012)
    return dry(fade(call * (1 + .45 * wobble) * np.interp(x, [0, .07, .7, 1], [0, 1, .8, 0]), SR, .01, .06), rng, .12)


def hund(rng, v):
    plan = ((0, .33), (0,), (0, .24, .62))[v]
    out = silence(plan[-1] + .3)
    for s in plan:
        n = int(.17 * SR)
        x = np.linspace(0, 1, n)
        f0 = np.interp(x, [0, .2, .55, 1], [310, 470, 400, 220]) * rng.uniform(.95, 1.05)
        call = voice(rng, f0, [(620, 220, 1), (1250, 320, .75), (2500, 700, .2)], .45, .4, .45, .03)
        mix_in(out, call * np.minimum(1, x / .05) * (1 - x) ** .9, s, SR, rng.uniform(.85, 1))
    return dry(out, rng, .25, .4)


# ---- Gränssnittet ----

def klick(rng, v):
    """En träknapp under en tumme."""
    out = silence(.09)
    mix_in(out, modes(.08, [(410, 1, .008), (905, .4, .005)], SR), .001, SR)
    mix_in(out, burst(.05, .0015, 700, 3000, SR, rng), .001, SR, .4)
    return lowpass(out, 2800, SR)


def placera(rng, v):
    """En trämodell som ställs på bordet och rättas till."""
    out = silence(.4)
    mix_in(out, wood_hit(rng, 165, .3, .035, .5), .002, SR)
    mix_in(out, modes(.2, [(82, 1, .04)], SR), .002, SR, .8)
    mix_in(out, wood_hit(rng, 215, .2, .02, .3), .11, SR, .35)
    return dry(lowpass(out, 3500, SR), rng, .1)


def squeeze(f0, secs, rng, sr=SR):
    """Ett dragspelsackord för gränssnittet, samma tunga som i musiken."""
    from instruments import accordion
    return sum(accordion(f, secs, sr, rng) for f in f0)


def klart(rng, v):
    """Två sista hammarslag och ett kort ackord på dragspel."""
    out = silence(1.5)
    for s in (0, .19):
        mix_in(out, wood_hit(rng, 350, .25, .022, .8), s, SR, .8)
    a = squeeze((293.66, 440.0), .22, rng)
    b = squeeze((369.99, 587.33), .55, rng)
    mix_in(out, a / np.abs(a).max(), .42, SR, .5)
    mix_in(out, b / np.abs(b).max(), .62, SR, .6)
    return dry(out, rng, .2, .4)


def varning(rng, v):
    """En liten koskälla, två dova klämtningar."""
    out = silence(1.1)
    for s, a in ((0, 1), (.26, .7)):
        ring = [(587, 1, .11), (884, .7, .09), (1391, .45, .06), (2105, .22, .035), (3010, .1, .02)]
        mix_in(out, modes(.8, ring, SR, rng) + .3 * burst(.8, .004, 500, 3000, SR, rng), s, SR, a)
    return dry(out, rng, .2, .4)


# ---- Striden ----

def traff(rng, v):
    """En räfsa mot en rock: dovt, med lite trä."""
    out = silence(.32)
    n = int(.25 * SR)
    f0 = curve([(0, (150, 135, 165)[v]), (.05, 85), (.25, 62)], n, SR)
    mix_in(out, np.sin(TAU * np.cumsum(f0) / SR) * np.exp(-np.arange(n) / SR / .045), 0, SR, 1.1)
    mix_in(out, burst(.2, .016, 200, 1300, SR, rng), 0, SR, 1.1)
    mix_in(out, wood_hit(rng, (300, 340, 275)[v], .2, .016, .25), .004, SR, .35)
    return dry(fade(out, SR), rng, .1)


def vedtra(rng, v):
    """Ett vedträ som slår i marken och studsar två gånger."""
    out = silence(.85)
    f = (290, 262, 315)[v]
    for s, a in ((0, 1), (.21 + .03 * v, .42), (.35 + .04 * v, .2)):
        mix_in(out, wood_hit(rng, f * rng.uniform(.95, 1.08), .3, .038, .6), s, SR, a)
        mix_in(out, modes(.25, [(72, 1, .05)], SR), s, SR, a)
    mix_in(out, burst(.3, .05, 250, 1800, SR, rng), .0, SR, .35)
    return dry(out, rng, .15)


def slangbella(rng, v):
    """Gummit som slår och karten som visslar iväg."""
    out = silence(.42)
    n = int(.12 * SR)
    f0 = curve([(0, 330 + 30 * v), (.12, 150)], n, SR)
    snap = np.sin(TAU * np.cumsum(f0) / SR) + .5 * np.sin(2 * TAU * np.cumsum(f0) / SR)
    mix_in(out, snap * np.exp(-np.arange(n) / SR / .028), 0, SR, .8)
    mix_in(out, burst(.05, .004, 900, 5000, SR, rng), 0, SR, .8)
    m = int(.3 * SR)
    x = np.linspace(0, 1, m)
    whizz = bandpass(rng.standard_normal(m), 1300, 3600, SR) * np.sin(np.pi * x ** .5) ** 2
    mix_in(out, whizz, .03, SR, .3)
    return fade(out, SR, out=.05)


def salthagel(rng, v):
    """En smäll i en plåthink."""
    out = silence(1.4)
    mix_in(out, burst(.6, .045, 120, 5500, SR, rng), 0, SR, 2.0)
    mix_in(out, modes(.4, [(68, 1, .07), (112, .7, .05)], SR), 0, SR, 1.6)
    pail = [(f * rng.uniform(.99, 1.01), a, d) for f, a, d in
            ((412, .7, .16), (655, .6, .2), (938, .55, .17), (1290, .4, .14), (1735, .35, .1), (2380, .25, .08), (3190, .15, .05))]
    mix_in(out, modes(1.1, pail, SR, rng), .006, SR, 1.7)
    for _ in range(26):  # saltet som regnar i plåten
        s = .06 + rng.exponential(.13)
        mix_in(out, burst(.03, .003, 2000, 7000, SR, rng), s, SR, .45 * np.exp(-s * 3))
    return dry(out, rng, .35, .8)


def vas(rng, v):
    """Gåsen väser: luft genom en smal hals."""
    secs = (.8, .6, .95)[v]
    n = int(secs * SR)
    x = np.linspace(0, 1, n)
    noise = rng.standard_normal(n)
    luft = bandpass(noise, 1700, 3400, SR) + .7 * bandpass(noise, 3400, 6500, SR) + .25 * bandpass(noise, 700, 1300, SR)
    return luft * np.interp(x, [0, .12, .6, 1], [0, 1, .75, 0]) * (1 + .15 * drift(rng, n, SR, 35))


def traktor(rng, v):
    """Tändkulemotor på tomgång. 28 slag på fyra sekunder, en slinga som går runt på ett helt antal slag."""
    beat, secs = 28, 4.0
    n = int(secs * SR)
    out = np.zeros(n)
    from synth import mix_wrapped
    for i in range(beat):
        loudness = (1.0, .74)[i % 2] * rng.uniform(.9, 1.06)
        s = i * secs / beat + rng.uniform(-.004, .004)
        m = int(.2 * SR)
        f0 = curve([(0, 118), (.04, 74), (.2, 55)], m, SR)
        thump = np.sin(TAU * np.cumsum(f0) / SR) * np.exp(-np.arange(m) / SR / .038) * np.minimum(1, np.arange(m) / 60)
        thump += .55 * burst(.2, .02, 150, 900, SR, rng) + .12 * burst(.2, .012, 900, 3000, SR, rng)
        thump += .3 * modes(.2, [(228, 1, .03), (347, .6, .022)], SR, rng)
        mix_wrapped(out, fade(thump, SR, .001, .03), s, SR, loudness)
    return out


def suck(rng, v):
    """Någon som ger upp: ett andetag ut med lite röst i."""
    secs = (.95, .8, 1.05)[v]
    n = int(secs * SR)
    x = np.linspace(0, 1, n)
    f0 = np.interp(x, [0, .15, 1], [1.02, 1.12, .7]) * (165, 210, 138)[v]
    formants = [(690 - 230 * x, 130, 1), (1150 - 250 * x, 180, .5), (2550, 350, .16)]
    call = voice(rng, f0, formants, 1.0, .75, .05, .012)
    return fade(call * np.interp(x, [0, .12, .35, 1], [0, 1, .7, 0]), SR, .02, .1)


# ---- Stunderna ----

def kyrkklocka(rng, v):
    """Fem slag från en klocka långt bort. Delarna är en gammal kyrkklockas: hum, prim, ters, kvint, oktav."""
    base = 311.0
    out = silence(14)
    partials = [(.5, .3, 3.0), (1.0, .8, 1.9), (1.19, .75, 1.7), (1.5, .3, 1.0), (2.0, 1.0, 1.3), (2.52, .28, .7),
             (3.01, .35, .55), (4.17, .2, .35), (5.4, .1, .22)]
    for i in range(5):
        notes = []
        for k, a, d in partials:
            notes += [(base * k, a * .6, d), (base * k * 1.0022, a * .4, d * .9)]
        ring = modes(5.5, notes, SR, rng) + .12 * burst(5.5, .02, 500, 3000, SR, rng)
        mix_in(out, fade(ring, SR, .003, .8), i * 1.95, SR, (.75, 1, .95, 1, .8)[i])
    out = lowpass(out, 2400, SR)
    return fade(room(out, SR, 2.2, .5, rng, bright=1800, stereo=False)[: 14 * SR], SR, .003, 2.5)


def kaffepanna(rng, v):
    """Pannan puttrar och locket skallrar."""
    secs = 2.9
    n = int(secs * SR)
    out = .06 * bandpass(rng.standard_normal(n), 300, 1500, SR)
    s = .03
    while s < secs - .2:
        mix_in(out, bubble(rng, rng.uniform(260, 780)), s, SR, rng.uniform(.25, .9))
        s += rng.exponential(.045) + .012
    for start in (.7, 1.6, 2.2):
        for k in range(rng.integers(3, 6)):
            f = rng.uniform(1750, 1900)
            lid = modes(.12, [(f, 1, .02), (f * 1.62, .6, .014), (f * 2.4, .3, .009)], SR, rng)
            mix_in(out, lid, start + k * .062 + rng.uniform(0, .012), SR, rng.uniform(.12, .3))
    return out * curve([(0, 0), (.25, 1), (secs - .7, 1), (secs, 0)], n, SR)
