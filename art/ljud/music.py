"""
Gånglåt från Hallonkriget: en egen melodi i D-dur, två repriser om åtta takter. I första reprisen
höjs kvarten på väg upp och sänks på väg ner, som i äldre spelmanslåtar.

Tre lägen med samma melodi: gården (spelas en gång då och då), mobilisering (marsch) och strid
(långsam och mörkare). De två sista är slingor.
"""
import numpy as np

import instruments as ins
from synth import mix_in, mix_wrapped, lowpass, room, seeded_rng

SR = 22050

# (ton, längd i taktslag). En rad är en takt.
A = """F#5 1  E5 .5 D5 .5  A4 1  D5 .5 E5 .5
F#5 .5 G#5 .5 A5 1  F#5 1  D5 1
G5 .75 F#5 .25 E5 .5 D5 .5  B4 1  D5 1
C#5 .5 E5 .5 C#5 .5 B4 .5  A4 2
F#5 1  E5 .5 D5 .5  A4 1  D5 .5 E5 .5
F#5 .5 D5 .5 B4 1  D5 1  F#5 1
G5 .5 E5 .5 C#5 .5 E5 .5  D5 .5 B4 .5 C#5 1
D5 1.5 A4 .5 D5 2"""
B = """A5 1  G5 .5 F#5 .5  E5 1  C#5 1
E5 .5 F#5 .5 G5 .5 E5 .5  A5 2
F#5 1  E5 .5 D5 .5  B4 1  F#5 1
G5 .5 F#5 .5 E5 .5 D5 .5  G4 .5 B4 .5 D5 1
E5 1  G5 .5 F#5 .5  E5 .5 D5 .5 B4 1
C#5 .5 D5 .5 E5 .5 G5 .5  F#5 1  E5 1
F#5 .5 A5 .5 F#5 .5 D5 .5  E5 .5 C#5 .5 A4 1
D5 .5 F#5 .5 E5 .5 C#5 .5  D5 2"""
# Ett ackord per halvtakt.
CHORDS_A = "D D  D D  G G  A A  D D  Bm Bm  A A  D D".split()
CHORDS_B = "A A  A A  Bm Bm  G G  Em Em  A A  D A  D D".split()
DARK_A = "Bm Bm  D D  Em Em  A A  Bm Bm  Bm Bm  A A  D D".split()
DARK_B = "A A  A A  Bm Bm  G G  Em Em  A A  Bm A  D D".split()

_PITCH = {"C": 0, "C#": 1, "D": 2, "E": 4, "F#": 6, "G": 7, "G#": 8, "A": 9, "B": 11}
_CHORDS = {"D": (2, 6, 9), "G": (7, 11, 2), "A": (9, 1, 4), "Bm": (11, 2, 6), "Em": (4, 7, 11)}
_BASS = {"D": 38, "G": 43, "A": 45, "Bm": 47, "Em": 40}
_FIFTH = {"D": 45, "G": 38, "A": 40, "Bm": 42, "Em": 47}


def hz(midi):
    return 440 * 2 ** ((midi - 69) / 12)


def midi(tone):
    return _PITCH[tone[:-1]] + 12 * (int(tone[-1]) + 1)


def melody(text):
    """Lista av (taktslag, längd, miditon)."""
    out, pos = [], 0.0
    for row in text.splitlines():
        d = row.split()
        assert abs(sum(float(x) for x in d[1::2]) - 4) < 1e-9, row
        for tone, length in zip(d[::2], d[1::2]):
            out.append((pos, float(length), midi(tone)))
            pos += float(length)
    return out


def swing_pos(beat, s):
    """Åttondelarna gungar: den andra kommer lite senare än mitt i slaget."""
    whole, frac = np.floor(beat), beat % 1
    if abs(frac - .5) < 1e-6:
        return whole + s
    if abs(frac - .75) < 1e-6:
        return whole + max(.75, (1 + s) / 2)
    return beat


def second_voice(line, chords):
    """Andra stämman: närmaste ackordton minst en liten ters under melodin."""
    out = []
    for pos, l, m in line:
        notes = _CHORDS[chords[int(pos // 2) % len(chords)]]
        k = m - 3
        while k % 12 not in notes:
            k -= 1
        if out and out[-1][2] == k and pos % 1 != 0:
            p, ll, _ = out[-1]
            out[-1] = (p, ll + l, k)
        else:
            out.append((pos, l, k))
    return out


def perform(line, start, beat_len, swing, rng, loudness=1.0, shift=0, bind=True):
    """Melodin i sekunder, för stråkarna: (start, längd, frekvens, styrka, bunden)."""
    out = []
    for pos, l, m in line:
        a, b = swing_pos(pos, swing), swing_pos(pos + l, swing)
        weight = (1.0, .82, .94, .82)[int(pos) % 4] * (1 if pos % 1 == 0 else .82)
        s = start + a * beat_len + rng.normal(0, .005)
        # Två åttondelar i samma slag tas på samma stråk.
        out.append([max(0, s), (b - a) * beat_len, hz(m + shift), loudness * weight, bind and pos % 1 != 0])
    for i in range(len(out) - 1):
        out[i][1] = out[i + 1][0] - out[i][0]
    return [tuple(x) for x in out]


def accordion_line(out, notes, rng, level, mix, **kw):
    for s, l, f, a, slurred in notes:
        mix(out, ins.accordion(f, max(.08, l * .93), SR, rng, **kw), s, SR, level * a)


def accompany(out, chords, start, beat_len, rng, bass, chop, mix, length=.45):
    """Bas på ett och tre, ackord på två och fyra."""
    for i, c in enumerate(chords):
        s = start + i * 2 * beat_len
        root = _BASS[c] if i % 2 == 0 or chords[i - 1] != c else _FIFTH[c]
        mix(out, ins.accordion(hz(root), beat_len * length * 1.25, SR, rng, (0, 1202), .03, .09, .5), s + rng.normal(0, .004), SR, bass)
        for pc in _CHORDS[c]:
            m = 57 + (pc - 57) % 12
            mix(out, ins.accordion(hz(m), beat_len * length, SR, rng, (0,), .03, .07, .7), s + beat_len + rng.normal(0, .005), SR, chop)


def finish(dry_mix, wetness, rng, secs, wrap):
    """Lägger rummet på och viker svansen runt om det är en slinga."""
    x = room(dry_mix, SR, 1.1, wetness, rng, bright=3800)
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
    return x / (np.sqrt(np.mean(x[np.abs(x) > 1e-4] ** 2)) + 1e-9)


def garden():
    """AABB i lugn gångtakt. Dragspelet börjar ensamt, fiolen och harpan kommer till."""
    rng = seeded_rng("garden")
    beat_len, sv = 60 / 86, .57
    a, b = melody(A), melody(B)
    part_len = 32 * beat_len
    secs = 4 * part_len
    n = int((secs + 1) * SR)
    squeeze, bass, chop = np.zeros(n), np.zeros(n), np.zeros(n)
    accordion_line(squeeze, perform(a, 0, beat_len, sv, rng), rng, 1, mix_in)
    accordion_line(squeeze, perform(b, 3 * part_len, beat_len, sv, rng, .75), rng, 1, mix_in)
    for i, c in enumerate((CHORDS_A, CHORDS_A, CHORDS_B, CHORDS_B)):
        accompany(bass, c, i * part_len, beat_len, rng, .8, 0, mix_in)
        if i:
            accompany(chop, c, i * part_len, beat_len, rng, 0, .3, mix_in, .38)
    f = perform(a, part_len, beat_len, sv, rng) + perform(b, 2 * part_len, beat_len, sv, rng) + perform(b, 3 * part_len, beat_len, sv, rng)
    h = perform(second_voice(b, CHORDS_B), 2 * part_len, beat_len, sv, rng) + perform(second_voice(b, CHORDS_B), 3 * part_len, beat_len, sv, rng)
    fiddle = ins.fiddle(f, secs + 1, SR, rng)
    harp = ins.keyed_fiddle(h, secs + 1, SR, rng)
    mix = (pan(norm(squeeze) * .9, -.25) + pan(norm(fiddle) * .95, .35) + pan(norm(harp) * .6, -.5)
           + pan(norm(bass) * .42, 0) + pan(norm(chop) * .3, -.1))
    # Sista tonen får klinga ut.
    return finish(mix, .3, rng, secs, False)


def mobilisering():
    """AABB som marsch: rakare åttondelar, trumma, melodin i oktav på dragspelet."""
    rng = seeded_rng("mobilisering")
    beat_len, sv = 60 / 106, .53
    a, b = melody(A), melody(B)
    part_len = 32 * beat_len
    secs = 4 * part_len
    n = int(round(secs * SR))
    squeeze, bass, chop, drums = (np.zeros(n) for _ in range(4))
    f, h = [], []
    for i, (m, c) in enumerate(((a, CHORDS_A), (a, CHORDS_A), (b, CHORDS_B), (b, CHORDS_B))):
        strong = .85 if i % 2 == 0 else 1
        accordion_line(squeeze, perform(m, i * part_len, beat_len, sv, rng, strong), rng, 1, mix_wrapped, reeds=(-4, 5, -1200), attack=.02)
        accompany(bass, c, i * part_len, beat_len, rng, .9, 0, mix_wrapped, .38)
        accompany(chop, c, i * part_len, beat_len, rng, 0, .35, mix_wrapped, .28)
        if i % 2:
            f += perform(m, i * part_len, beat_len, sv, rng, 1, bind=False)
            h += perform(second_voice(m, c), i * part_len, beat_len, sv, rng, 1, bind=False)
    fiddle, harp = np.zeros(n), np.zeros(n)
    mix_wrapped(fiddle, ins.fiddle(f, secs + .4, SR, rng), 0, SR)
    mix_wrapped(harp, ins.keyed_fiddle(h, secs + 1.5, SR, rng), 0, SR)
    for t in range(32):
        s = t * 4 * beat_len
        for beat, v in ((0, 1), (2, .75)):
            mix_wrapped(drums, ins.bass_drum(SR, rng), s + beat * beat_len, SR, .9 * v)
        pattern = ((0, .5), (1, .8), (1.5, .4), (2, .5), (3, .8), (3.5, .35), (3.75, .4))
        if t % 4 == 3:
            pattern = ((0, .6), (1, .8), (1.5, .5)) + tuple((2 + k / 6, .22 + .05 * k) for k in range(12))
        for beat, v in pattern:
            mix_wrapped(drums, ins.snare(SR, rng, v * rng.uniform(.88, 1.08)), s + beat * beat_len + rng.normal(0, .003), SR, .42)
    mix = (pan(norm(squeeze) * .85, -.2) + pan(norm(fiddle) * .6, .35) + pan(norm(harp) * .42, -.5)
           + pan(norm(bass) * .5, 0) + pan(norm(chop) * .3, -.1) + pan(norm(drums) * .5, .1))
    return finish(mix, .22, rng, secs, True)


def strid():
    """AB långsamt: dragspelet spelar blecksektion i låga stämmor, fiolen ligger ovanpå, stor trumma."""
    rng = seeded_rng("strid")
    beat_len, sv = 60 / 69, .5
    a, b = melody(A), melody(B)
    part_len = 32 * beat_len
    secs = 2 * part_len
    n = int(round(secs * SR))
    brass, pad_chords, bass, drums = (np.zeros(n) for _ in range(4))
    f = []
    for i, (m, c) in enumerate(((a, DARK_A), (b, DARK_B))):
        low_reeds = dict(reeds=(-3, 3, -1200), attack=.07, release=.12, bright=.75)
        accordion_line(brass, perform(m, i * part_len, beat_len, sv, rng, 1, -12), rng, 1, mix_wrapped, **low_reeds)
        accordion_line(brass, perform(second_voice(m, c), i * part_len, beat_len, sv, rng, .6, -12), rng, 1, mix_wrapped,
                   **{**low_reeds, "reeds": (-3, 3)})
        f += perform([x for x in m if x[1] >= 1 or x[0] % 1 == 0], i * part_len, beat_len, sv, rng)
        k = 0
        while k < len(c):
            same = 2 if k + 1 < len(c) and c[k + 1] == c[k] else 1
            s, l = i * part_len + k * 2 * beat_len, same * 2 * beat_len
            mix_wrapped(bass, ins.accordion(hz(_BASS[c[k]]), l * .96, SR, rng, (0, 1202, -2), .12, .2, .45), s, SR)
            for pc in _CHORDS[c[k]]:
                mix_wrapped(pad_chords, ins.accordion(hz(50 + (pc - 50) % 12), l * .97, SR, rng, (-2, 3), .2, .25, .6), s, SR)
            k += same
    fiddle = np.zeros(n)
    mix_wrapped(fiddle, ins.fiddle(f, secs + .4, SR, rng), 0, SR)
    for t in range(16):
        s = t * 4 * beat_len
        for beat, v in ((0, 1), (1.5, .4), (2, .8)) + (((3, .5), (3.5, .6)) if t % 4 == 3 else ()):
            mix_wrapped(drums, lowpass(ins.bass_drum(SR, rng, .3), 900, SR), s + beat * beat_len, SR, v)
        if t % 4 == 3:
            for k in range(16):
                mix_wrapped(drums, ins.snare(SR, rng, .1 + .02 * k), s + (2 + k / 8) * beat_len + rng.normal(0, .004), SR, .4)
    mix = (pan(norm(brass) * .9, -.1) + pan(norm(fiddle) * .38, .4) + pan(norm(pad_chords) * .4, .15)
           + pan(norm(bass) * .5, 0) + pan(norm(drums) * .55, 0))
    return finish(mix, .35, rng, secs, True)
