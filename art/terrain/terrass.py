"""
Avsatsen kring ett hus i en backe. På en småländsk gård löses en sluttning med sten: nedanför huset en stödmur
av kallmurad gråsten, ovanför det en skuren slänt med gräset hängande över kanten.

Tre remsor som alla går kant i kant i sidled, så att vyn (game/View/Terrace.cs) kan lägga dem längs en tomt hur
bred den än är och klippa dem till den höjd som backen ger:

  terrass_mur    stödmuren, sedd framifrån. Översta skiftet är täckstenarna.
  terrass_slant  den skurna slänten: jord, småsten och rötter.
  terrass_kant   gräset längs en kant, på genomskinlig botten.

Muren och slänten går kant i kant på höjden också, om backen är högre än bilden.
"""
from __future__ import annotations

from terrain.rit import LAV, MOSSA, Blot, Canvas, blade, pigment, seamless, stroke, tuft  # noqa: F401
from terrain.smasaker import GRAS, GRAS_GUL, sten

W = 256            # två rutor
KANT_H = 48
TONES = ["#a29c93", "#b0a99d", "#938d85", "#a8a090", "#9b958c", "#b5ae9f"]


def mur() -> str:
    """Kallmurad gråsten i skift: stora stenar, små kilar emellan, mörka fogar utan bruk."""
    c = Canvas(W, W, seed=881, fx=0.6)
    r = c.rng
    courses = 9
    pitch = W / courses
    with c.tiled(W, W):
        for k in range(courses - 1, -1, -1):            # nerifrån och upp, så att övre stenar vilar på de undre
            y = k * pitch + pitch * 0.56
            widths = [r.uniform(0.75, 1.6) for _ in range(r.randint(6, 8))]
            scale = W / sum(widths)
            x = r.uniform(0, W)
            for w in widths:
                w *= scale
                top = k == 0
                sten(c, x + w / 2, y + r.uniform(-1.5, 1.5), w * 0.52, pitch * (0.60 if not top else 0.56),
                     r.choice([0, 0, 0, 0, 0.5]) if not top else r.choice([0, 0.4, 0.8]), r.choice(TONES), ink=1.15)
                if r.random() < 0.35:                   # en kil i fogen
                    s = r.uniform(4, 7)
                    sten(c, x + w + r.uniform(-2, 2), y + pitch * 0.38, s, s * 0.7, 0, r.choice(TONES), ink=0.9)
                x += w
    return seamless(W, pigment("#4f4a42", [
        Blot(0.012, 163, "#38342e", 0.6, cut=0.48, soft=3.0),
        Blot(0.020, 167, "#5d6236", 0.4, cut=0.56, soft=4.0),
    ], grain=0.2), f'<defs>{"".join(c.defs)}</defs>' + "\n".join(c.body))


def slant() -> str:
    """Skuren jord: spadtagen syns som korta streck nedåt, med småsten och rottrådar."""
    c = Canvas(W, W, seed=883, fx=0.6)
    r = c.rng
    with c.tiled(W, W):
        for _ in range(230):                            # spadtag
            x, y = r.uniform(0, W), r.uniform(0, W)
            ln = r.uniform(9, 22)
            lean = r.uniform(-2.5, 2.5)
            stroke(c, [(x, y), (x + lean * 0.5, y + ln * 0.5), (x + lean, y + ln)], r.uniform(0.7, 1.3),
                   r.choice(["#5a4630", "#4c3b29", "#6b5338"]), r.uniform(0.5, 0.8))
        for _ in range(26):                             # ljusare jord där spaden har skurit rent
            x, y = r.uniform(0, W), r.uniform(0, W)
            ln = r.uniform(10, 20)
            stroke(c, [(x, y), (x + r.uniform(-2, 2), y + ln)], r.uniform(1.6, 2.6), "#b89a6c", r.uniform(0.25, 0.4))
        for _ in range(18):                             # rottrådar
            x, y = r.uniform(0, W), r.uniform(0, W)
            stroke(c, [(x, y), (x + r.uniform(-6, 6), y + r.uniform(6, 12)), (x + r.uniform(-9, 9), y + r.uniform(14, 24))],
                   0.6, "#3f3122", 0.55)
        for _ in range(16):                             # småsten i skärningen
            s = r.uniform(3.5, 7.5)
            sten(c, r.uniform(0, W), r.uniform(0, W), s, s * 0.72, 0, r.choice(TONES), ink=0.9)
    return seamless(W, pigment("#94764f", [
        Blot(0.010, 173, "#735839", 0.6, cut=0.46, soft=2.8),
        Blot(0.014, 179, "#b0905f", 0.5, cut=0.50, soft=3.2),
        Blot(0.022, 181, "#6a5236", 0.3, cut=0.54, soft=6, rim=True, octaves=4),
    ], grain=0.22), f'<defs>{"".join(c.defs)}</defs>' + "\n".join(c.body))


def kant() -> str:
    """Gräs längs en kant: tuvor som står upp och några strån som hänger ner över den. Kanten går vid y = 30."""
    c = Canvas(W, KANT_H, seed=887, fx=0.6)
    r = c.rng
    line = 30
    with c.tiled(W, KANT_H * 8):                        # bara i sidled: inget får gå runt uppåt eller neråt
        x = 0.0
        while x < W:
            size = r.uniform(11, 22)
            tuft(c, x, line + r.uniform(-1, 3), size, GRAS if r.random() < 0.75 else GRAS_GUL, n=r.randint(5, 8),
                 spread=r.uniform(0.35, 0.7), width=r.uniform(1.5, 2.0))
            if r.random() < 0.5:                        # ett strå som hänger ner över kanten
                lean = r.choice((-1, 1)) * r.uniform(3, 7)
                bx, by = x + r.uniform(-3, 3), line + r.uniform(-2, 1)
                c.raw(f'<path d="M{bx - 0.9:.2f},{by:.2f} Q{bx + lean * 0.4:.2f},{by - 5:.2f} {bx + lean:.2f},{by + r.uniform(6, 13):.2f} '
                      f'Q{bx + lean * 0.5:.2f},{by - 2:.2f} {bx + 0.9:.2f},{by:.2f} Z" fill="{r.choice(GRAS)}" opacity="0.85"/>')
            x += r.uniform(5, 9)
    return f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{KANT_H}" viewBox="0 0 {W} {KANT_H}">' \
           f'<defs>{"".join(c.defs)}</defs>' + "\n".join(c.body) + "</svg>"


STRIPS = {"terrass_mur": mur, "terrass_slant": slant, "terrass_kant": kant}


def build() -> dict[str, str]:
    return {name: draw() for name, draw in STRIPS.items()}
