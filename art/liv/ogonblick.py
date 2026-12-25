"""
Vädrets, nattens och vattnets småsaker: nattfjärilarna kring lyktorna, fisken som hoppar i tjärnen och dropparna från takfoten.

    python art/render.py ogonblick      # game/art/liv/ogonblick@2x.png och ogonblick.json
    python art/liv/ogonblick.py         # art/out/ogonblick.jpg, alla bilder på gräs

Samma duk, packning och mått som art/liv/bilder.py, men ett eget ark.
"""
from __future__ import annotations

import json
import sys
from pathlib import Path

if __name__ == "__main__":
    sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from people.docka import packa, rendera_delar
from people.dockstil import Duk, oval

NAMN = "ogonblick"
BILDER: dict[str, tuple] = {}      # namn -> (ritfunktion, skala i världen)


def bild(namn: str, skala: float = 1.0, antal: int = 0):
    def lagg_till(f):
        if antal == 0:
            BILDER[namn] = (f, skala)
        for i in range(antal):
            BILDER[f"{namn}_{i}"] = (lambda c, i=i: f(c, i), skala)
        return f
    return lagg_till


@bild("nattfjaril", 1.0, antal=4)
def nattfjaril(c: Duk, i: int):
    """Två nattfjärilar, en halmgul och en brun, med vingarna utslagna och uppslagna. Trubbiga vingar och luden kropp."""
    f, fl, kropp = (("#ead9ad", "#c9a86a", "#b89a6a"), ("#b99c78", "#7d6248", "#8a6d50"))[i // 2]
    if i % 2 == 0:
        for k in (-1, 1):
            c.form([(0, -1.4), (4.0 * k, -4.2), (6.4 * k, -2.0), (4.6 * k, 0.8), (3.0 * k, 2.8), (0.8 * k, 2.2)], f, 0.55, skugga=0)
            c.strek([(1.6 * k, -0.6), (4.8 * k, -0.9)], 0.7, fl, 0.8)
    else:
        for k in (-1, 1):
            c.form([(0, -0.8), (1.4 * k, -5.4), (3.4 * k, -5.6), (3.0 * k, -1.8), (1.4 * k, 1.8)], f, 0.55, skugga=0)
            c.strek([(1.6 * k, -3.4), (2.6 * k, -3.0)], 0.6, fl, 0.8)
    c.form(oval(0, 0.2, 1.1, 2.5), kropp, 0.45, skugga=0)
    for k in (-1, 1):
        c.strek([(0.3 * k, -2.0), (1.5 * k, -4.0)], 0.35)


@bild("fisk", 1.0, antal=2)
def fisk(c: Duk, i: int):
    """En abborre i luften, på väg upp och på väg ner. Tittar åt höger; spelet vrider den längs bågen."""
    b = (-1.6, 1.6)[i]             # kroppen är böjd åt andra hållet på vägen ner
    c.form([(-9, b), (-14.5, b - 4.4), (-13.2, b + 0.2), (-14.8, b + 4.2)], "#c8553a", 0.7, skugga=0)
    c.form([(-2, -3.4), (1.6, -7.2), (4.8, -3.8)], "#8d9a5a", 0.6, skugga=0)
    c.form([(-0.6, 3.2), (-2.8, 6.2), (2.4, 3.8)], "#c8553a", 0.5, skugga=0)
    c.form([(-10, b), (-4, -3.4 - b * 0.3), (4, -4.2), (10.6, -0.6 + b * 0.4), (11.2, 0.8 + b * 0.4), (4, 3.8), (-4, 3.2 - b * 0.3)], "#7f9660", 0.85, skugga=0.1)
    c.form([(-7, 1.2 + b * 0.4), (0, 2.0), (9.4, 1.4 + b * 0.3), (3.6, 3.4), (-3.6, 3.0)], "#e8dcae", 0, skugga=0)
    for x in (-5.2, -1.6, 2.0):
        c.strek([(x, -3.0), (x - 0.4, 0.8)], 1.0, "#4f6242", 0.75)
    c.dot(7.6, -1.0 + b * 0.3, 0.75)


@bild("droppe", 1.0, antal=2)
def droppe(c: Duk, i: int):
    """En droppe på väg ner, och stänket när den har slagit i."""
    if i == 0:
        c.form([(0, -4.6, 1), (1.3, -0.8), (0, 0.9), (-1.3, -0.8)], "#dfeef0", 0.35, skugga=0)
        return
    for x, y in ((-4.2, -2.6), (-1.6, -4.6), (1.8, -4.4), (4.4, -2.4)):
        c.strek([(x * 0.45, -0.6), (x, y)], 0.9, "#e9f3f2", 0.9)
    c.strek([(-3.4, 0.2), (3.4, 0.2)], 0.8, "#e9f3f2", 0.7)


def _rendera():
    return rendera_delar({f"{NAMN}_{n}": (f, 40) for n, (f, _) in BILDER.items()})


def bygg(mapp: Path) -> None:
    """Anropas av art/render.py."""
    atlas, plats = packa(_rendera(), 256)
    mapp.mkdir(parents=True, exist_ok=True)
    atlas.save(mapp / f"{NAMN}@2x.png", optimize=True)
    rader = [f' "{n}": {json.dumps([round(x) for x in plats[f"{NAMN}_{n}"]] + [s])}' for n, (_, s) in BILDER.items()]
    (mapp / f"{NAMN}.json").write_text("{\n" + ",\n".join(rader) + "\n}\n", encoding="utf-8", newline="\n")
    print(f"  {mapp.name}/{NAMN}@2x.png: {len(BILDER)} bilder, {atlas.width}×{atlas.height}")


def ark(ut: Path) -> None:
    from PIL import Image
    alla = _rendera()
    im = Image.new("RGBA", (len(alla) * 200, 200), "#a9b56f")
    for k, (img, _, _) in enumerate(alla.values()):
        s = 170 / max(img.size)
        img = img.resize((max(1, round(img.width * s)), max(1, round(img.height * s))))
        im.alpha_composite(img, (k * 200 + 100 - img.width // 2, 100 - img.height // 2))
    ut.parent.mkdir(exist_ok=True)
    im.convert("RGB").save(ut)


if __name__ == "__main__":
    ark(Path(__file__).resolve().parent.parent / "out" / "ogonblick.jpg")
