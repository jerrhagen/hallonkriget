"""
Handbokens omslag och baksida: ett affischtryck i några få platta färger, med figurerna och husen ur spelet ovanpå.
Måtten är millimeter på en sida i A5.

    fram() -> bilden till framsidan utan text under kanten; orden på omslaget sätts av häftet
"""
from __future__ import annotations

import json
import io
import sys
from pathlib import Path

ART = Path(__file__).resolve().parent.parent
if str(ART) not in sys.path:
    sys.path.insert(0, str(ART))

from PIL import Image  # noqa: E402

from handbok.figurer import klipp  # noqa: E402

BREDD, HOJD = 148, 210
PUNKTER = 300 / 25.4

KRAM, ROTT = "#f2ead3", "#a3341f"
HIMMEL, BORT, NARA, MARK = "#efd9a0", "#b9b873", "#8f9c55", "#6f8142"


def _px(mm: float) -> int:
    return round(mm * PUNKTER)


def _svg(svg: str) -> Image.Image:
    import resvg_py
    return Image.open(io.BytesIO(bytes(resvg_py.svg_to_bytes(svg_string=svg, width=_px(BREDD))))).convert("RGBA")


def namnet(hojd: float, farg: str, tjock: float = .15) -> Image.Image:
    """Spelets namn på två rader, med bokstäverna från skylten i huvudmenyn. Där är de små och målade på en bräda; i den här
    storleken dras de med ett jämnt streck och mjuka bågar."""
    import resvg_py
    from svglib import smooth_path
    from ui.skylt import BOKSTAVER
    h, mellan, rad, smal = 100, 21, 134, .74
    bredd = [sum(BOKSTAVER[t][0] * h * smal for t in o) + mellan * (len(o) - 1) for o in ("HALLON", "KRIGET")]
    streck = []
    for i, ord_ in enumerate(("HALLON", "KRIGET")):
        x = 20 + (max(bredd) - bredd[i]) / 2
        for t in ord_:
            w, drag = BOKSTAVER[t]
            w *= h * smal
            for d in drag:
                pts = [(x + a * w + (1 - b) * h * .05, 20 + i * rad + b * h) for a, b in d]
                bage = len(pts) > 3
                streck.append(f'<path d="{smooth_path(pts[:-1] if bage and d[0] == d[-1] else pts, bage and d[0] == d[-1])}"/>' if bage else
                              f'<path d="M{" L".join(f"{a:.1f} {b:.1f}" for a, b in pts)}"/>')
            x += w + mellan
    vb = f"0 0 {max(bredd) + 40:.0f} {rad + h + 40}"
    svg = (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{vb}" width="{max(bredd) + 40:.0f}" height="{rad + h + 40}"><g fill="none" stroke="{farg}" '
           f'stroke-width="{h * tjock}" stroke-linecap="round" stroke-linejoin="round">{"".join(streck)}</g></svg>')
    im = Image.open(io.BytesIO(bytes(resvg_py.svg_to_bytes(svg_string=svg, zoom=4)))).convert("RGBA")
    im = im.crop(im.getchannel("A").getbbox())
    return im.resize((round(im.width * _px(hojd) / im.height), _px(hojd)), Image.LANCZOS)


def snar(bredd: int, hojd: int, bar: int, fro: int) -> Image.Image:
    """Ett hallonsnår ur spelets terräng, ritat så stort att det är skarpt i tryck."""
    import resvg_py
    from svglib import Canvas
    from terrain.trad import _hallon
    c = Canvas(bredd + 64, hojd + 34, seed=fro, fx=.6)
    _hallon(c, (bredd + 64) / 2, hojd + 24, bredd, hojd, bar)
    return Image.open(io.BytesIO(bytes(resvg_py.svg_to_bytes(svg_string=c.to_svg(), zoom=5)))).convert("RGBA")


def hus(namn: str) -> Image.Image:
    """Husets bild med sina rörliga delar på plats: kronan, hinken och flaggan ligger i en egen bild (art/kit/liv.py)."""
    mapp = ART.parent / "game" / "art" / "buildings"
    im = Image.open(mapp / f"{namn}.png").convert("RGBA")
    delar = json.loads((mapp / "husmatt.json").read_text(encoding="utf-8")).get(namn, {}).get("delar", [])
    if delar:
        ark = Image.open(mapp / f"{namn}_delar.png").convert("RGBA")
        for d in delar:
            # Måtten är i spelets enheter och bilderna i dubbel storlek.
            x, y, b, h = (2 * v for v in d["ark"])
            im.alpha_composite(ark.crop((x, y, x + b, y + h)), (2 * d["vid"][0], im.height - 2 * d["vid"][1]))
    return im.crop(im.getchannel("A").point(lambda a: 255 if a > 40 else 0).getbbox())


def _pa(bild: Image.Image, im: Image.Image, x: float, fot: float, hojd: float) -> None:
    """Ställer en bild med mitten i x och foten i fot, så här hög."""
    im = im.resize((round(im.width * _px(hojd) / im.height), _px(hojd)), Image.LANCZOS)
    bild.alpha_composite(im, (_px(x) - im.width // 2, _px(fot) - im.height))


def fram() -> Image.Image:
    bild = _svg(f'''<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {BREDD} {HOJD}" width="{BREDD}" height="{HOJD}">
      <rect width="148" height="210" fill="{KRAM}"/>
      <clipPath id="r"><rect x="7" y="7" width="134" height="170"/></clipPath>
      <g clip-path="url(#r)">
        <rect x="7" y="7" width="134" height="90" fill="{ROTT}"/>
        <rect x="7" y="76" width="134" height="60" fill="{HIMMEL}"/>
        <path d="M7 108 C 28 98 48 99 74 106 C 98 98 122 97 141 105 L141 180 L7 180 Z" fill="{BORT}"/>
        <path d="M7 120 C 30 112 52 113 74 119 C 100 112 120 111 141 117 L141 180 L7 180 Z" fill="{NARA}"/>
        <path d="M7 146 C 40 138 108 138 141 146 L141 180 L7 180 Z" fill="{MARK}"/>
        <path d="M74 106 C 73 118 75 130 74 180" fill="none" stroke="{KRAM}" stroke-width=".9" stroke-dasharray="3.2 2.2"/>
      </g>
    </svg>''')
    titel = namnet(54, KRAM)
    bild.alpha_composite(titel, (_px(74) - titel.width // 2, _px(15)))
    _pa(bild, hus("stugan_torpet"), 31, 121, 34)
    _pa(bild, hus("mangardsbyggnaden_storgarden"), 117, 120, 37)
    for x, fot, h, b in ((74, 124, 11, 1), (66, 131, 14, 2), (84, 134, 15, 3), (72, 143, 19, 4)):
        _pa(bild, snar(70 + b * 6, 46 + b * 4, 26 + b * 8, 8600 + b), x, fot, h)
    _pa(bild, klipp("t_gubben", "vila_axel", 0), 37, 165, 55)
    _pa(bild, klipp("s_gubben", "vila_axel", 0, spegel=True), 111, 165, 66)
    _pa(bild, snar(116, 74, 70, 8611), 74, 170, 38)
    _pa(bild, klipp("sixten_sitter", "vila", 0), 21, 173, 20)
    _pa(bild, klipp("major", "sitta", 0, spegel=True), 125.5, 173, 25)
    return bild.convert("RGB")


if __name__ == "__main__":
    fram().save(sys.argv[1])
