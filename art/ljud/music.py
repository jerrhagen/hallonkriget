"""
Musiken: låtarna i tunes.py spelade på instrumenten i instruments.py. Gården har fem stycken, ett varv
var. Marschen och stridslåten är gånglåten igen och är slingor.
"""
from dataclasses import replace
from functools import lru_cache

import numpy as np

import instruments as ins
from dsp import hz, lowpass, mix_in, mix_wrapped, room, seeded_rng
from recordings import clip
from tunes import BASS, CHORDS, FIFTH, GANGLAT, GANGLAT_DARK, POLSKA, SCHOTTIS, VALS, VISA

SR = 44100

# Tyngden på slagen i takten.
WEIGHTS = {"gang": (1, .82, .94, .82), "marsch": (1, .82, .94, .82), "vals": (1, .76, .8), "polska": (1, .74, .95),
           "schottis": (1, .84, .95, .88), "visa": (1, .88, .95, .88)}


@lru_cache(maxsize=None)
def squeeze():
    return ins.Accordion(SR)


# ---- Hur en melodi spelas ----

def swing_pos(beat, s):
    """Åttondelarna gungar: den andra kommer lite senare än mitt i slaget."""
    whole, frac = np.floor(beat + 1e-6), (beat + 1e-6) % 1
    if abs(frac - .5) < 1e-4:
        return whole + s
    if abs(frac - .75) < 1e-4:
        return whole + max(.75, (1 + s) / 2)
    return beat


def second_voice(line, chords):
    """Andra stämman: närmaste ackordton minst en liten ters under melodin."""
    out = []
    for pos, l, m in line:
        notes = CHORDS[chords[int(pos + 1e-6)]]
        k = m - 3
        while k % 12 not in notes:
            k -= 1
        if out and out[-1][2] == k and (pos + 1e-6) % 1 > 1e-3:
            p, ll, _ = out[-1]
            out[-1] = (p, ll + l, k)
        else:
            out.append((pos, l, k))
    return out


def perform(line, start, tune, style, rng, loudness=1.0, shift=0, bind=True):
    """Melodin i sekunder: (start, längd, frekvens, styrka, bunden), med en levande hands ojämnheter."""
    out = []
    weights = WEIGHTS[style]
    # Frasen växer mot mitten av varje fyra takter.
    phrase = 4 * tune.beats
    for pos, l, m in line:
        a, b = swing_pos(pos, tune.swing), swing_pos(pos + l, tune.swing)
        on_beat = (pos + 1e-6) % 1 < 1e-3
        weight = weights[int(pos + 1e-6) % tune.beats] * (1 if on_beat else .8)
        weight *= .93 + .1 * np.sin(np.pi * (pos % phrase) / phrase) + rng.normal(0, .025)
        s = start + a * tune.beat + rng.normal(0, .006)
        # Toner i samma slag tas på samma stråk.
        out.append([max(0, s), (b - a) * tune.beat, hz(m + shift), loudness * weight, bind and not on_beat])
    for i in range(len(out) - 1):
        out[i][1] = out[i + 1][0] - out[i][0]
    return [tuple(x) for x in out]


def accordion_line(out, notes, rng, mix, level=1.0, legato=.94, octave=0):
    """Melodin på durspelet. octave lägger till samma ton en oktav ned, så svagt som talet säger."""
    for s, l, f, a, _ in notes:
        mix(out, squeeze().note(f, max(.07, l * legato), rng), s, SR, level * a)
        if octave:
            mix(out, squeeze().note(f / 2, max(.07, l * legato), rng), s, SR, level * a * octave)


# (taktslag med bas, taktslag med ackord och hur starka)
COMP = {"gang": ((0, 2), ((1, .9), (3, 1))), "marsch": ((0, 2), ((1, 1), (3, 1))), "schottis": ((0, 2), ((1, 1), (3, 1))),
        "vals": ((0,), ((1, 1), (2, .85))), "polska": ((0,), ((1, .45), (2, 1)))}


def accompany(bass, chop, chords, start, tune, style, rng, mix, length=.42, level=1.0):
    """Basen på kontrabas och durspelets vänsterhand, ackorden i högerhandens mellanläge."""
    if style == "visa":
        hold(bass, chop, chords, start, tune, rng, mix, level)
        return
    low, high = COMP[style]
    beat = tune.beat
    for bar in range(len(chords) // tune.beats):
        for i in low:
            k = bar * tune.beats + i
            c = chords[k]
            alternate = i > 0 or (len(low) == 1 and bar % 2 == 1 and bar and chords[k - 1] == c)
            root = FIFTH[c] if alternate and chords[max(0, k - 1)] == c else BASS[c]
            s = start + k * beat + rng.normal(0, .005)
            mix(bass, ins.double_bass(hz(root), beat * (1.5 if len(low) == 1 else 1.1), SR, rng), s, SR, level * rng.uniform(.9, 1.05))
            mix(bass, lowpass(squeeze().note(hz(root), beat * .6, rng), 900, SR), s, SR, level * .1)
        for i, v in high:
            k = bar * tune.beats + i
            for pc in CHORDS[chords[k]]:
                mix(chop, squeeze().note(hz(57 + (pc - 57) % 12), beat * length, rng, release=.04), start + k * beat + rng.normal(0, .005), SR,
                    level * v * rng.uniform(.9, 1.05))


def hold(bass, chop, chords, start, tune, rng, mix, level):
    """Långa ackord, till visan och striden."""
    k = 0
    while k < len(chords):
        same = 1
        while k + same < len(chords) and chords[k + same] == chords[k] and (k + same) % tune.beats:
            same += 1
        s, l = start + k * tune.beat, same * tune.beat
        mix(bass, ins.double_bass(hz(BASS[chords[k]]), min(l, 2.4), SR, rng), s, SR, level)
        for pc in CHORDS[chords[k]]:
            mix(chop, squeeze().note(hz(57 + (pc - 57) % 12), l * .97, rng, attack=.14, release=.16), s + rng.uniform(0, .02), SR, level)
        k += same


# ---- Ljudbilden ----

def finish(dry_mix, wetness, rng, secs, wrap):
    """Lägger rummet på och viker svansen runt om det är en slinga."""
    x = room(dry_mix, SR, 1.2, wetness, rng, bright=4200)
    if not wrap:
        return x
    n = int(round(secs * SR))
    out = x[:n].copy()
    tail = x[n:]
    out[: len(tail)] += tail
    return out


def pan(x, place):
    """Placerar ett instrument i stereobilden, -1 till 1."""
    v = (place + 1) * np.pi / 4
    return np.stack([x * np.cos(v), x * np.sin(v)], axis=1) * np.sqrt(2)


def norm(x):
    heard = np.abs(x) > 1e-4
    return x / (np.sqrt(np.mean(x[heard] ** 2)) + 1e-9) if heard.any() else x


PLACES = {"squeeze": -.25, "fiddle": .35, "harp": -.5, "bass": 0, "chop": -.1}
LEVELS = {"squeeze": .85, "fiddle": .8, "harp": .55, "bass": .42, "chop": .2}


def farm(name, tune, style, plan):
    """
    Ett stycke på gården. plan är repriserna i ordning: (repris, dragspel, fiol, harpa, komp), styrka för
    varje. Harpan spelar andra stämman, eller melodin om styrkan är negativ.
    """
    rng = seeded_rng(name)
    lengths = [tune.bars(p) * tune.beats * tune.beat for p, *_ in plan]
    secs = sum(lengths)
    n = int((secs + 1.5) * SR)
    lines = {k: np.zeros(n) for k in LEVELS}
    fiddle, harp = [], []
    s = 0
    for (part, on_squeeze, on_fiddle, on_harp, comp), length in zip(plan, lengths):
        melody, chords = tune.melody(part), tune.chords(part)
        if on_squeeze:
            accordion_line(lines["squeeze"], perform(melody, s, tune, style, rng, on_squeeze), rng, mix_in)
        if on_fiddle:
            fiddle += perform(melody, s, tune, style, rng, on_fiddle)
        if on_harp:
            harp += perform(second_voice(melody, chords) if on_harp > 0 else melody, s, tune, style, rng, abs(on_harp), 0 if on_harp > 0 else -12)
        if comp:
            accompany(lines["bass"], lines["chop"], chords, s, tune, style, rng, mix_in, level=comp)
        s += length
    lines["fiddle"] = ins.fiddle(fiddle, secs + 1.5, SR, rng)
    lines["harp"] = ins.keyed_fiddle(harp, secs + 1.5, SR, rng)
    return finish(sum(pan(norm(x) * LEVELS[k], PLACES[k]) for k, x in lines.items()), .3, rng, secs, False)


def garden():
    """Gånglåten. Dragspelet börjar ensamt, fiolen och harpan kommer till."""
    return farm("garden", GANGLAT, "gang", [("A", 1, 0, 0, .6), ("A", 0, 1, 0, 1), ("B", 0, 1, 1, 1), ("B", .75, 1, 1, 1)])


def polska():
    """Fiolen börjar med harpan under sig."""
    return farm("polska", POLSKA, "polska", [("A", 0, 1, .7, 0), ("A", .7, 1, .7, 1), ("B", 0, 1, 1, .9), ("B", .8, 1, 1, 1),
                                              ("A", 1, 0, 1, .9), ("B", .8, 1, 1, 1)])


def vals():
    """Dragspelets låt."""
    return farm("vals", VALS, "vals", [("A", 1, 0, 0, 1), ("B", .8, .9, 0, 1), ("A", .8, .9, .9, 1), ("B", 1, .9, 1, 1)])


def schottis():
    return farm("schottis", SCHOTTIS, "schottis", [("A", 1, 0, 0, 1), ("A", .8, 1, 0, 1), ("B", 0, 1, 1, .9), ("B", .9, 1, 1, 1),
                                                    ("A", 1, 0, 1, 1), ("B", .9, 1, 1, 1)])


def dansbanan():
    """
    Schottisen på ett ensamt dragspel, som någon spelar den ute: bas och ackord i vänsterhanden, och foten i brädorna. Den går i 144,
    så att fyra slag är ett varv av figurens rörelse (spelar_dragspel i art/people/gubbarna.py).
    """
    rng = seeded_rng("dansbanan")
    tune = replace(SCHOTTIS, bpm=144)
    part_len = tune.bars("A") * tune.beats * tune.beat
    secs = 2 * part_len
    n = int(round(secs * SR))
    lead, bass, chop, foot = (np.zeros(n) for _ in range(4))
    knock = lowpass(clip("trabit_4", 0, .2, SR, hp=70, fade_in=.0005, fade_out=.1, speed=.5), 1200, SR)
    for i, part in enumerate("AB"):
        accordion_line(lead, perform(tune.melody(part), i * part_len, tune, "schottis", rng, 1), rng, mix_wrapped, octave=.35)
        for k, c in enumerate(tune.chords(part)):
            s = i * part_len + k * tune.beat + rng.normal(0, .005)
            if k % 2 == 0:
                mix_wrapped(bass, lowpass(squeeze().note(hz(BASS[c] + 12), tune.beat * .7, rng), 1500, SR), s, SR, rng.uniform(.9, 1.05))
                mix_wrapped(foot, knock, s, SR, rng.uniform(.8, 1.1))
            else:
                for pc in CHORDS[c]:
                    mix_wrapped(chop, squeeze().note(hz(57 + (pc - 57) % 12), tune.beat * .4, rng, release=.04), s, SR, rng.uniform(.9, 1.05))
    return finish(norm(lead) * .85 + norm(bass) * .3 + norm(chop) * .22 + norm(foot) * .16, .16, rng, secs, True)


def visa():
    """Långsamt. Harpan ensam, sedan fiolen, sist båda med dragspelets långa ackord."""
    return farm("visa", VISA, "visa", [("A", 0, 0, -1, .5), ("B", 0, 1, 0, .9), ("A", 0, 1, .9, 1)])


def mobilisering():
    """AABB som marsch: rakare åttondelar, trumma, melodin i oktav på dragspelet."""
    rng = seeded_rng("mobilisering")
    tune = replace(GANGLAT, bpm=106, swing=.53)
    beat, part_len = tune.beat, 32 * tune.beat
    secs = 4 * part_len
    n = int(round(secs * SR))
    lead, bass, chop, drums, fiddle, harp = (np.zeros(n) for _ in range(6))
    f, h = [], []
    for i, part in enumerate("AABB"):
        m, c = tune.melody(part), tune.chords(part)
        accordion_line(lead, perform(m, i * part_len, tune, "marsch", rng, .85 if i % 2 == 0 else 1), rng, mix_wrapped, legato=.86, octave=.6)
        accompany(bass, chop, c, i * part_len, tune, "marsch", rng, mix_wrapped, .3)
        if i % 2:
            f += perform(m, i * part_len, tune, "marsch", rng, 1, bind=False)
            h += perform(second_voice(m, c), i * part_len, tune, "marsch", rng, 1, bind=False)
    mix_wrapped(fiddle, ins.fiddle(f, secs + .4, SR, rng), 0, SR)
    mix_wrapped(harp, ins.keyed_fiddle(h, secs + 1.5, SR, rng), 0, SR)
    for t in range(32):
        s = t * 4 * beat
        for k, v in ((0, 1), (2, .75)):
            mix_wrapped(drums, ins.bass_drum(SR, rng), s + k * beat, SR, .9 * v)
        pattern = ((0, .5), (1, .8), (1.5, .4), (2, .5), (3, .8), (3.5, .35), (3.75, .4))
        if t % 4 == 3:
            pattern = ((0, .6), (1, .8), (1.5, .5)) + tuple((2 + k / 6, .22 + .05 * k) for k in range(12))
        for k, v in pattern:
            mix_wrapped(drums, ins.snare(SR, rng, v * rng.uniform(.88, 1.08)), s + k * beat + rng.normal(0, .003), SR, .5)
    mix = (pan(norm(lead) * .85, -.2) + pan(norm(fiddle) * .55, .35) + pan(norm(harp) * .42, -.5)
           + pan(norm(bass) * .48, 0) + pan(norm(chop) * .22, -.1) + pan(norm(drums) * .5, .1))
    return finish(mix, .22, rng, secs, True)


def strid():
    """AB långsamt: dragspelet i låga stämmor, fiolen ovanpå, stor trumma."""
    rng = seeded_rng("strid")
    tune = GANGLAT_DARK
    beat, part_len = tune.beat, 32 * tune.beat
    secs = 2 * part_len
    n = int(round(secs * SR))
    low, held, bass, drums, fiddle = (np.zeros(n) for _ in range(5))
    f = []
    for i, part in enumerate("AB"):
        m, c = tune.melody(part), tune.chords(part)
        accordion_line(low, perform(m, i * part_len, tune, "gang", rng, 1, -12), rng, mix_wrapped, legato=.98, octave=.5)
        accordion_line(low, perform(second_voice(m, c), i * part_len, tune, "gang", rng, .6, -12), rng, mix_wrapped, legato=.98)
        f += perform([x for x in m if x[1] >= 1 or x[0] % 1 == 0], i * part_len, tune, "gang", rng)
        hold(bass, held, c, i * part_len, tune, rng, mix_wrapped, 1)
    mix_wrapped(fiddle, ins.fiddle(f, secs + .4, SR, rng), 0, SR)
    for t in range(16):
        s = t * 4 * beat
        for k, v in ((0, 1), (1.5, .4), (2, .8)) + (((3, .5), (3.5, .6)) if t % 4 == 3 else ()):
            mix_wrapped(drums, ins.bass_drum(SR, rng, True), s + k * beat, SR, v)
        if t % 4 == 3:
            for k in range(16):
                mix_wrapped(drums, ins.snare(SR, rng, .12 + .025 * k), s + (2 + k / 8) * beat + rng.normal(0, .004), SR, .5)
    mix = (pan(norm(low) * .85, -.1) + pan(norm(fiddle) * .42, .4) + pan(norm(held) * .3, .15)
           + pan(norm(bass) * .4, 0) + pan(norm(drums) * .6, 0))
    return finish(mix, .35, rng, secs, True)
