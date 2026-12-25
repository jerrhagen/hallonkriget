"""
Djuren och ekipagen från de tre hållen, i några bildrutor av varje rörelse, för den som ritar dem.

    python3 art/animals/vyark.py sixten                 # art/out/vyark.png: gångarterna och vilan
    python3 art/animals/vyark.py rosa --ror=ga,stanga --zoom=2 --bilder=8
"""
from __future__ import annotations

import sys
from pathlib import Path

ART = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(ART))

from PIL import Image, ImageDraw, ImageFont  # noqa: E402

GRAS = "#a5b46a"


def main() -> None:
    from animals import djur
    from people import folk
    from people.docka import satt_ihop
    from vilt import vilt
    arg = dict(a[2:].split("=", 1) for a in sys.argv[1:] if a.startswith("--"))
    zoom, n = float(arg.get("zoom", 2)), int(arg.get("bilder", 8))
    rader = []
    for figur in [a for a in sys.argv[1:] if not a.startswith("--")]:
        rigg = vilt.RIGG if figur in vilt.RIGG.figurer else djur.RIGG
        f = rigg.figurer[figur]
        ror = rigg.rorelser[f.skelett]
        for namn in arg["ror"].split(",") if "ror" in arg else [r for r in ror if len(ror[r].vyer) > 1]:
            r = ror[namn]
            for vy in arg.get("vyer", "sida,fram,bak").split(","):
                if vy in f.delar and vy in r.vyer:
                    bred = f.skugga + 40 if vy == "sida" or not f.skugga_rakt else f.skugga_rakt[0] + 50
                    rader.append((rigg, figur, namn, vy, r, (bred, f.hojd + float(arg.get("luft", 40)) + 24)))
    im = Image.new("RGBA", (round(max(w for *_a, (w, _h) in rader) * zoom * n + 90), round(sum(h for *_a, (_w, h) in rader) * zoom)), GRAS)
    d, y = ImageDraw.Draw(im), 0
    for rigg, figur, namn, vy, r, (w, h) in rader:
        for i in range(n):
            satt_ihop(rigg, figur, vy, namn, i * r.bilder // n, zoom=zoom, fot=((90 / zoom) + w * (i + 0.5), y / zoom + h - 24), bakgrund=im, riggar=[folk.RIGG, djur.RIGG])
        d.text((6, y + h * zoom / 2), f"{figur}\n{namn}\n{vy}", font=ImageFont.load_default(14), fill="#3b342b")
        y += h * zoom
    ut = ART / "out" / "vyark.png"
    ut.parent.mkdir(exist_ok=True)
    im.convert("RGB").save(ut)
    print(ut, im.size)


if __name__ == "__main__":
    main()
