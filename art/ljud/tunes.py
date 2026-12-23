"""
Låtarna, i skrift. Alla är skrivna för Hallonkriget. Gånglåten är spelets huvudtema och finns i alla
tre lägena; de andra fyra spelas bara på gården.

En rad är en takt: ton och längd i taktslag. Under varje repris står ackorden, en takt mellan strecken,
antingen ett för hela takten eller ett per taktslag, där en punkt betyder samma som förut.
"""
from dataclasses import dataclass

PITCH = {"C": 0, "C#": 1, "D": 2, "D#": 3, "E": 4, "F": 5, "F#": 6, "G": 7, "G#": 8, "A": 9, "B": 11}
CHORDS = {"D": (2, 6, 9), "G": (7, 11, 2), "A": (9, 1, 4), "Bm": (11, 2, 6), "Em": (4, 7, 11), "C": (0, 4, 7), "Am": (9, 0, 4),
          "B": (11, 3, 6), "E": (4, 8, 11), "Dm": (2, 5, 9), "F": (5, 9, 0)}
BASS = {"D": 38, "G": 43, "A": 45, "Bm": 47, "Em": 40, "C": 36, "Am": 45, "B": 47, "E": 40, "Dm": 38, "F": 41}
FIFTH = {"D": 45, "G": 38, "A": 40, "Bm": 42, "Em": 47, "C": 43, "Am": 40, "B": 42, "E": 47, "Dm": 45, "F": 36}


@dataclass(frozen=True)
class Tune:
    beats: int
    bpm: float
    swing: float
    a: str
    b: str
    chords_a: str
    chords_b: str

    def melody(self, part):
        """Lista av (taktslag, längd, miditon)."""
        out, pos = [], 0.0
        for row in (self.a if part == "A" else self.b).splitlines():
            d = row.split()
            assert abs(sum(float(x) for x in d[1::2]) - self.beats) < 1e-2, row
            start = pos
            for tone, length in zip(d[::2], d[1::2]):
                out.append((pos, float(length), PITCH[tone[:-1]] + 12 * (int(tone[-1]) + 1)))
                pos += float(length)
            pos = start + self.beats
        return out

    def chords(self, part):
        """Ett ackord per taktslag."""
        out = []
        for bar in (self.chords_a if part == "A" else self.chords_b).split("|"):
            names = bar.split()
            assert len(names) in (1, self.beats), bar
            for name in names if len(names) > 1 else names + ["."] * (self.beats - 1):
                out.append(out[-1] if name == "." else name)
        return out

    def bars(self, part):
        return len(self.chords(part)) // self.beats

    @property
    def beat(self):
        return 60 / self.bpm


# Kvarten höjs på väg upp och sänks på väg ner, som i äldre spelmanslåtar.
GANGLAT = Tune(4, 86, .57, a="""F#5 1  E5 .5 D5 .5  A4 1  D5 .5 E5 .5
F#5 .5 G#5 .5 A5 1  F#5 1  D5 1
G5 .75 F#5 .25 E5 .5 D5 .5  B4 1  D5 1
C#5 .5 E5 .5 C#5 .5 B4 .5  A4 2
F#5 1  E5 .5 D5 .5  A4 1  D5 .5 E5 .5
F#5 .5 D5 .5 B4 1  D5 1  F#5 1
G5 .5 E5 .5 C#5 .5 E5 .5  D5 .5 B4 .5 C#5 1
D5 1.5 A4 .5 D5 2""", b="""A5 1  G5 .5 F#5 .5  E5 1  C#5 1
E5 .5 F#5 .5 G5 .5 E5 .5  A5 2
F#5 1  E5 .5 D5 .5  B4 1  F#5 1
G5 .5 F#5 .5 E5 .5 D5 .5  G4 .5 B4 .5 D5 1
E5 1  G5 .5 F#5 .5  E5 .5 D5 .5 B4 1
C#5 .5 D5 .5 E5 .5 G5 .5  F#5 1  E5 1
F#5 .5 A5 .5 F#5 .5 D5 .5  E5 .5 C#5 .5 A4 1
D5 .5 F#5 .5 E5 .5 C#5 .5  D5 2""",
               chords_a="D | D | G | A | D | Bm | A | D",
               chords_b="A | A | Bm | G | Em | A | D . A . | D")

# Samma melodi mot mörkare ackord, i strid.
GANGLAT_DARK = Tune(4, 69, .5, GANGLAT.a, GANGLAT.b,
                    chords_a="Bm | D | Em | A | Bm | Bm | A | D",
                    chords_b="A | A | Bm | G | Em | A | Bm . A . | D")

POLSKA = Tune(3, 112, .55, a="""E5 .5 F#5 .5  G5 .5 F#5 .5  E5 .5 B4 .5
E5 .5 D5 .5  C#5 .5 D5 .5  B4 1
A4 .5 B4 .5  D5 .5 E5 .5  F#5 .5 D5 .5
G5 .5 F#5 .5  E5 .5 D5 .5  B4 1
E5 .5 F#5 .5  G5 .5 A5 .5  B5 .5 G5 .5
A5 .5 G5 .5  F#5 .3333 E5 .3333 D5 .3333  A4 1
B4 .5 D5 .5  G5 .5 F#5 .5  E5 .5 D#5 .5
E5 1  E5 .5 B4 .5  E5 1""", b="""B5 1  A5 .5 G5 .5  F#5 .5 G5 .5
A5 .5 F#5 .5  D5 1  D5 .5 F#5 .5
G5 .5 B5 .5  A5 .5 G5 .5  F#5 .5 E5 .5
F#5 .5 D#5 .5  B4 1  B4 1
E5 .5 G5 .5  B5 .3333 A5 .3333 G5 .3333  E5 .5 G5 .5
F#5 .5 A5 .5  D5 .5 F#5 .5  A4 1
G5 .5 F#5 .5  E5 .5 F#5 .5  D#5 .5 B4 .5
E5 1  B4 .5 G4 .5  E4 1""",
              chords_a="Em | Em . Bm | D | G . Em | Em | D | G . B | Em",
              chords_b="G | D | Em | B | Em | D | Em . B | Em")

VALS = Tune(3, 142, .5, a="""D5 2  B4 1
G5 2  D5 1
F#5 1  E5 1  D5 1
E5 2  C5 1
C5 1  E5 1  G5 1
F#5 2  A5 1
G5 1  F#5 1  E5 1
D5 3
D5 2  B4 1
G5 2  D5 1
F#5 1  G5 1  A5 1
B5 3
C6 1  B5 1  A5 1
G5 1  F#5 1  E5 1
D5 1  E5 1  F#5 1
G5 3""", b="""B5 2  A5 .5 G5 .5
F#5 1  G5 1  E5 1
A5 2  G5 .5 F#5 .5
D5 3
G5 1  E5 1  C5 1
D5 1  B4 1  G4 1
A4 1  B4 1  C#5 1
D5 3
B5 2  A5 .5 G5 .5
F#5 1  G5 1  E5 1
A5 1  B5 1  C6 1
B5 3
E5 1  G5 1  C6 1
B5 1  G5 1  D5 1
C5 1  A4 1  F#4 1
G4 3""",
            chords_a="G | G | D | C | C | D | Em | D | G | G | D | G | Am | C | D | G",
            chords_b="G | Em | D | D | C | G | A | D | G | Em | Am | G | C | G | D | G")

SCHOTTIS = Tune(4, 138, .5, a="""E5 .75 C#5 .25 A4 .75 C#5 .25  E5 1  A5 1
G#5 .75 F#5 .25 E5 .75 D5 .25  C#5 1  E5 1
D5 .75 F#5 .25 A5 .75 F#5 .25  D5 1  F#5 1
E5 .75 C#5 .25 A4 .75 C#5 .25  B4 2
E5 .75 C#5 .25 A4 .75 C#5 .25  E5 1  A5 1
B5 .75 A5 .25 G#5 .75 F#5 .25  E5 1  G#5 1
A5 .75 F#5 .25 D5 .75 F#5 .25  E5 .75 D5 .25 B4 .75 G#4 .25
A4 1  C#5 1  A4 2""", b="""A5 1  A5 .75 B5 .25  C#6 1  A5 1
B5 .75 G#5 .25 E5 .75 G#5 .25  B5 2
F#5 1  F#5 .75 G#5 .25  A5 1  F#5 1
E5 .75 C#5 .25 A4 .75 C#5 .25  E5 2
A5 1  A5 .75 B5 .25  C#6 1  A5 1
B5 .75 A5 .25 G#5 .75 F#5 .25  E5 1  D5 1
C#5 .75 E5 .25 D5 .75 F#5 .25  B4 .75 D5 .25 G#4 1
A4 1  E5 1  A4 2""",
                chords_a="A | E . A . | D | A . E . | A | E | D . E . | A",
                chords_b="A | E | D | A | A | E | A D E . | A")

VISA = Tune(4, 74, .5, a="""A4 1  C5 .5 D5 .5  E5 2
D5 .5 C5 .5 B4 1  G4 2
A4 1  C5 .5 E5 .5  F5 1  E5 1
D5 2  B4 2
C5 1  D5 .5 E5 .5  G5 2
F5 .5 E5 .5 D5 1  A4 2
B4 1  C5 .5 D5 .5  E5 1  G#4 1
A4 4""", b="""E5 1  A5 1  G5 .5 E5 .5 D5 1
E5 3  C5 1
D5 1  G5 1  F5 .5 D5 .5 C5 1
B4 2  D5 2
E5 1  A5 1  C6 .5 B5 .5 A5 1
G5 1  F5 .5 E5 .5  D5 2
C5 1  B4 .5 C5 .5  D5 1  B4 1
A4 4""",
            chords_a="Am | G | F . . Am | Dm . G . | C | Dm | E | Am",
            chords_b="Am . G . | C | G . Dm . | G | Am . F . | C . Dm . | Am . E . | Am")
