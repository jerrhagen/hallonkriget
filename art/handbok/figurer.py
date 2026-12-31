"""
Figurerna till handboken, urklippta ur samma rigg som spelet använder men ritade fyra gånger så stora, så att de är skarpa
i tryck. Skuggan på marken är borta: på ett papper finns ingen mark.

    klipp("t_smed", "hugga", 4)     -> bild med genomskinlig bakgrund, beskuren till figuren

Bilderna sparas i art/out/handbok/ och ritas om när riggens källor har ändrats.
"""
from __future__ import annotations

import hashlib
import sys
from pathlib import Path

ART = Path(__file__).resolve().parent.parent
if str(ART) not in sys.path:
    sys.path.insert(0, str(ART))

from PIL import Image  # noqa: E402

UT = ART / "out" / "handbok"
KALLOR = [*sorted((ART / "people").glob("*.py")), *sorted((ART / "animals").glob("*.py")), ART / "effects" / "rok.py", Path(__file__)]
RAM, FOT = (420, 340), (210, 290)
ROK = {"traktorn": (0.48, 0.34), "angpiskan": (0.66, 0)}      # hur stor röken är och hur sotig: Fire.On i game/View/Smoke.cs
SKARPA = 4      # delarna i fyra gånger så stort som i spelet vid zoom 1

_stampel = None


def _kallans_stampel() -> str:
    global _stampel
    if _stampel is None:
        _stampel = hashlib.sha1(b"".join(k.read_bytes() for k in KALLOR)).hexdigest()[:10]
    return _stampel


def klipp(figur: str, rorelse: str | None = None, bild: int = 0, vy: str = "sida", spegel: bool = False, vara: str | None = None) -> Image.Image:
    fil = UT / f"{figur}-{rorelse or 'arbete'}-{bild}-{vy}{'-spegel' if spegel else ''}{'-' + vara if vara else ''}-{_kallans_stampel()}.png"
    if fil.exists():
        return Image.open(fil).convert("RGBA")
    from animals import djur
    from people import docka, folk
    riggar = [folk.RIGG, folk.GANGET, djur.RIGG]
    rigg = next(r for r in riggar if figur in r.figurer)
    f = rigg.figurer[figur]
    sparat = docka.ZOOM, [r._enstaka for r in riggar], [r.bilder for r in riggar]
    docka.ZOOM = SKARPA
    for r in riggar:
        r._enstaka, r.bilder = {"skugga": (Image.new("RGBA", (1, 1)), 0, 0)}, None
        # En vara på ryggen är lika stor och sitter likadant som i game/View/Klippdocka.cs.
        if vara and not any(vara in q.delar for q in riggar):
            sida = 54 * SKARPA
            r._enstaka[vara] = (Image.open(ART.parent / "game" / "art" / "goods" / f"{vara}.png").convert("RGBA").resize((sida, sida), Image.LANCZOS), sida / 2, sida * 122 / 128)
    try:
        botten = Image.new("RGBA", (RAM[0] * SKARPA, RAM[1] * SKARPA))
        if figur in ROK and not spegel:
            from effects import rok
            poser = rigg.poser(f.skelett, rorelse or f.arbete, vy)
            x, y = poser[bild % len(poser)].punkt("rok")
            rok.pelare(botten, (FOT[0] + x, FOT[1] + y), *ROK[figur], SKARPA)
        im = docka.satt_ihop(rigg, figur, vy, rorelse or f.arbete, bild, zoom=SKARPA, ram=RAM, fot=FOT, spegel=spegel, bakgrund=botten, vara=vara, riggar=riggar)
    finally:
        docka.ZOOM = sparat[0]
        for r, e, b in zip(riggar, sparat[1], sparat[2]):
            r._enstaka, r.bilder = e, b
    ruta = im.getchannel("A").point(lambda a: 255 if a > 8 else 0).getbbox()
    im = im.crop(ruta)
    UT.mkdir(parents=True, exist_ok=True)
    im.save(fil)
    return im
