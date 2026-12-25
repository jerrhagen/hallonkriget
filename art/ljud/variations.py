"""
Gårdens låtar i andra kläder: samma fem melodier och samma tonarter som i music.py, för andra instrument och med
repriserna i annan ordning, så att en lång match inte hör samma inspelning om och om igen. Varje låt finns i två
varianter till för dagen, och fyra av dem i en lugn för natten: långsammare, färre instrument och inget komp på durspelet.
"""
from dataclasses import replace

import numpy as np

import instruments as ins
from dsp import hz, mix_in, seeded_rng
from music import SR, accompany, accordion_line, finish, hold, norm, pan, perform, second_voice
from tunes import BASS, CHORDS, FIFTH, GANGLAT, POLSKA, SCHOTTIS, VALS, VISA

# Var de sitter, och hur starka de är i blandningen.
SEATS = {"dragspel": (-.25, .8), "fiol": (.35, .75), "harpa": (-.5, .55), "flojt": (.25, .6), "klarinett": (-.35, .7),
         "gitarr": (.12, .62), "bas": (0, .4), "komp": (-.1, .18), "ackord": (-.1, .3)}

# Gitarrens fingrar per takt: (åttondel, vilken av strängarna i greppet), i den ordning tummen och fingrarna tar dem.
PICKING = {"gang": ((0, "bas"), (1, 1), (2, 2), (3, 1), (4, "kvint"), (5, 1), (6, 2), (7, 1)),
           "schottis": ((0, "bas"), (2, 1), (2, 2), (4, "kvint"), (6, 1), (6, 2)),
           "vals": ((0, "bas"), (2, 1), (2, 2), (4, 1), (4, 2)),
           "polska": ((0, "bas"), (2, 1), (3, 2), (4, 1), (4, 2)),
           "visa": ((0, "bas"), (1, 0), (2, 1), (3, 2), (4, "kvint"), (5, 1), (6, 2), (7, 1)),
           "vila": ((0, "bas"), (2, 1), (3, 2), (4, 0), (6, 1))}


def grip(chord):
    """Tre strängar i mellanläget, från och med g på tredje strängen."""
    return sorted(55 + (pc - 55) % 12 for pc in CHORDS[chord])


def strings(out, chords, start, tune, pattern, rng, level):
    """Gitarrens komp. Greppet ligger kvar till nästa ackord, så strängarna klingar i varandra."""
    half = tune.beat / 2
    for bar in range(len(chords) // tune.beats):
        for eighth, what in PICKING[pattern]:
            if eighth >= 2 * tune.beats:
                continue
            c = chords[bar * tune.beats + eighth // 2]
            low = isinstance(what, str)
            # Basen tas en oktav över kontrabasens, där en gitarr har den.
            midi = (FIFTH[c] if what == "kvint" else BASS[c]) if low else grip(c)[what]
            left = tune.beats * tune.beat - eighth * half
            swing = (tune.swing - .5) * tune.beat if eighth % 2 else 0
            mix_in(out, ins.guitar(hz(midi), min(left, 2.2), SR, rng), start + bar * tune.beats * tune.beat + eighth * half + swing + rng.normal(0, .006), SR,
                   level * (1 if low else .62) * rng.uniform(.88, 1.06))


def plucked_melody(out, notes, rng, level):
    for s, l, f, a, _ in notes:
        mix_in(out, ins.guitar(f, max(.25, l * 1.15), SR, rng), s, SR, level * a)


def arrange(name, tune, style, plan, wetness=.3, bpm=None, swing=None, tail=1.5):
    """
    plan är repriserna i ordning: (repris, {roll: styrka}). En roll är ett instrument och vad det gör:
    "fiol" melodin, "fiol 2" andra stämman, "fiol ned" melodin en oktav ned, "gitarr" kompet på gitarr, "gitarr 1" melodin
    på gitarr, "komp" bas och durspel som i music.py, "bas" bara basen, "ackord" långa ackord på durspelet.
    """
    rng = seeded_rng(name)
    tune = replace(tune, bpm=bpm or tune.bpm, swing=swing or tune.swing)
    lengths = [tune.bars(p) * tune.beats * tune.beat for p, _ in plan]
    secs = sum(lengths)
    n = int((secs + tail) * SR)
    lines = {k: np.zeros(n) for k in SEATS}
    sung = {"fiol": [], "harpa": [], "flojt": [], "klarinett": []}
    # Andra stämman spelas för sig: två fioler behöver två par händer.
    second = {k: [] for k in sung}
    s = 0
    for (part, roles), length in zip(plan, lengths):
        melody, chords = tune.melody(part), tune.chords(part)
        for role, level in roles.items():
            who, _, how = role.partition(" ")
            if role == "gitarr":
                strings(lines["gitarr"], chords, s, tune, style, rng, level)
            elif role == "gitarr vila":
                strings(lines["gitarr"], chords, s, tune, "vila", rng, level)
            elif role == "komp":
                accompany(lines["bas"], lines["komp"], chords, s, tune, style, rng, mix_in, level=level)
            elif role == "bas":
                accompany(lines["bas"], np.zeros(n), chords, s, tune, style, rng, mix_in, level=level)
            elif role == "ackord":
                hold(np.zeros(n), lines["ackord"], chords, s, tune, rng, mix_in, level)
            else:
                line = second_voice(melody, chords) if how == "2" else melody
                shift = {"ned": -12, "upp": 12}.get(how, 0)
                notes = perform(line, s, tune, style, rng, level, shift)
                if who == "dragspel":
                    accordion_line(lines[who], notes, rng, mix_in)
                elif who == "gitarr":
                    plucked_melody(lines[who], notes, rng, 1)
                else:
                    (second if how == "2" else sung)[who].extend(notes)
        s += length
    play = {"fiol": ins.fiddle, "harpa": ins.keyed_fiddle, "flojt": ins.flute, "klarinett": ins.clarinet}
    for who, player in play.items():
        for notes in (sung[who], second[who]):
            if notes:
                lines[who] += player(notes, secs + tail, SR, rng)[:n]
    return finish(sum(pan(norm(x) * SEATS[k][1], SEATS[k][0]) for k, x in lines.items()), wetness, rng, secs, False)


# ---- Gånglåten ----

def garden_2():
    """Flöjten och gitarren på trappan, klarinetten kommer till, och fiolen tar över andra reprisen."""
    return arrange("garden_2", GANGLAT, "gang", [
        ("A", {"flojt": 1, "gitarr": 1}),
        ("A", {"flojt": 1, "klarinett 2": .8, "gitarr": 1, "bas": .8}),
        ("B", {"fiol": 1, "klarinett 2": .9, "gitarr": .9, "bas": 1}),
        ("B", {"fiol": .9, "flojt": .9, "klarinett 2": .9, "gitarr": 1, "komp": .8})])


def garden_3():
    """Andra reprisen först, på klarinett, och två fioler på slutet."""
    return arrange("garden_3", GANGLAT, "gang", [
        ("B", {"klarinett ned": 1, "gitarr": 1}),
        ("A", {"dragspel": 1, "klarinett ned": .7, "bas": .9, "gitarr": .7}),
        ("B", {"dragspel": .9, "fiol 2": .9, "komp": .9}),
        ("A", {"fiol": 1, "fiol 2": .9, "gitarr": .8, "komp": .9})])


def garden_natt():
    """Gitarren ensam, långsamt. Klarinetten svarar i låga läget."""
    return arrange("garden_natt", GANGLAT, "gang", [
        ("A", {"gitarr 1": 1, "gitarr vila": .55}),
        ("B", {"klarinett ned": 1, "gitarr vila": .8})], wetness=.45, bpm=70, swing=.54, tail=2.5)


# ---- Polskan ----

def polska_2():
    """Klarinettens polska."""
    return arrange("polska_2", POLSKA, "polska", [
        ("A", {"klarinett": 1, "gitarr": 1}), ("A", {"klarinett": 1, "fiol 2": .8, "gitarr": 1, "bas": 1}),
        ("B", {"klarinett": 1, "gitarr": 1, "bas": 1}), ("B", {"klarinett": .9, "fiol": .9, "komp": 1}),
        ("A", {"klarinett ned": 1, "fiol": .9, "gitarr": 1, "bas": 1}), ("B", {"klarinett": 1, "fiol 2": .9, "komp": 1})])


def polska_3():
    """Durspelet och gitarren, och flöjten i andra reprisen."""
    return arrange("polska_3", POLSKA, "polska", [
        ("B", {"dragspel": 1, "gitarr": 1}), ("A", {"dragspel": .8, "flojt": 1, "gitarr": 1, "bas": .9}),
        ("B", {"flojt": 1, "harpa 2": .9, "gitarr": 1, "bas": 1}), ("A", {"harpa ned": 1, "gitarr": .9}),
        ("B", {"dragspel": 1, "flojt": .8, "harpa 2": .9, "komp": 1})])


def polska_natt():
    """Nyckelharpan för sig själv, i halva farten mot dansen."""
    return arrange("polska_natt", POLSKA, "polska", [
        ("A", {"harpa ned": 1}), ("B", {"harpa ned": 1, "gitarr vila": .7}), ("A", {"klarinett ned": 1, "gitarr vila": .8})], wetness=.5, bpm=78, swing=.55, tail=2.5)


# ---- Valsen ----

def vals_2():
    """Fiolen till gitarr, som en brudvals i köket."""
    return arrange("vals_2", VALS, "vals", [
        ("A", {"fiol": 1, "gitarr": 1}), ("A", {"fiol": 1, "fiol 2": .8, "gitarr": 1, "bas": .9}),
        ("B", {"klarinett": 1, "gitarr": 1, "bas": 1}), ("B", {"fiol": 1, "klarinett 2": .9, "komp": .9})])


def vals_3():
    """Andra reprisen först, och flöjten där valsen är som ljusast."""
    return arrange("vals_3", VALS, "vals", [
        ("B", {"harpa": 1, "gitarr": .9}), ("A", {"flojt": 1, "gitarr": 1, "bas": .9}),
        ("B", {"dragspel": 1, "harpa 2": .9, "bas": 1, "gitarr": .8}), ("A", {"flojt": .9, "dragspel": .8, "harpa 2": .9, "komp": 1})])


def vals_natt():
    """Klarinetten lågt och gitarren under, som när de flesta har gått hem från dansbanan."""
    return arrange("vals_natt", VALS, "vals", [
        ("A", {"klarinett ned": 1, "gitarr": .6}), ("B", {"gitarr 1": 1.7, "gitarr": .7}),
        ("B", {"klarinett ned": .9, "gitarr": .6})], wetness=.45, bpm=106, tail=2.5)


# ---- Schottisen ----

def schottis_2():
    """Klarinetten och durspelet turas om."""
    return arrange("schottis_2", SCHOTTIS, "schottis", [
        ("A", {"klarinett": 1, "gitarr": 1, "bas": .8}), ("A", {"dragspel": 1, "klarinett 2": .9, "komp": .9}),
        ("B", {"klarinett": 1, "gitarr": 1, "bas": 1}), ("B", {"dragspel": .9, "klarinett ned": .9, "komp": 1}),
        ("A", {"klarinett": 1, "dragspel": .7, "komp": 1})])


def schottis_3():
    """Flöjt, gitarr och bas: den lättaste av dem."""
    return arrange("schottis_3", SCHOTTIS, "schottis", [
        ("B", {"flojt": 1, "gitarr": 1}), ("A", {"flojt": 1, "harpa 2": .8, "gitarr": 1, "bas": .9}),
        ("A", {"harpa ned": 1, "gitarr": 1, "bas": 1}), ("B", {"flojt": 1, "fiol 2": .9, "gitarr": 1, "bas": 1}),
        ("A", {"flojt": .9, "fiol": .8, "harpa 2": .9, "gitarr": .8, "komp": .8})])


# ---- Visan ----

def visa_2():
    """Som den sjungs till gitarr, men det är klarinetten som sjunger."""
    return arrange("visa_2", VISA, "visa", [
        ("A", {"klarinett ned": 1, "gitarr": 1}), ("B", {"klarinett": 1, "fiol 2": .8, "gitarr": 1, "bas": .8}),
        ("A", {"klarinett ned": 1, "fiol": .9, "gitarr": 1, "bas": .9})])


def visa_3():
    """Durspelet drar fram melodin, och flöjten lägger sig ovanpå."""
    return arrange("visa_3", VISA, "visa", [
        ("B", {"dragspel": 1, "gitarr": .9}), ("A", {"flojt": 1, "gitarr": 1, "ackord": .35, "bas": .9}),
        ("B", {"fiol": 1, "dragspel": .7, "gitarr": .9, "bas": .9}), ("A", {"flojt": 1, "harpa 2": .8, "gitarr": .9})])


def visa_natt():
    """Bara gitarren, först melodin och sedan nyckelharpan ovanpå den."""
    return arrange("visa_natt", VISA, "visa", [
        ("A", {"gitarr 1": 1, "gitarr vila": .5}), ("B", {"harpa ned": 1, "gitarr vila": .8})], wetness=.5, bpm=64, tail=2.5)
