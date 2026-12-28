"""
Vimpeln som gubben hissar vid en plats: stången, och duken i vitt. Spelet färgar duken i gårdens färg och låter den gå i vågor
(game/View/Pennant.cs). Torpets är en lång trekant, Storgårdens en fana med två tungor, som förbandens flaggor.

Bilden är i 2×. vimpel.json har rutan, och var i den fästet sitter: stångens fot, och dukens övre hörn vid stången.
"""
from __future__ import annotations

import json
from pathlib import Path

from svglib import Canvas, densify, ellipse_points

from kit.bitar import _rit

W, H = 208, 176
STANG, TOPP = 150, 58                      # stången på marken, och den korta på tornets tak
MATT = {"stang": [4, 4, 24, 168, 12, 160], "topp": [32, 4, 16, 72, 8, 66], "torpet": [56, 8, 104, 44, 4, 4], "storgarden": [56, 64, 96, 48, 4, 4]}
BREDD = {"torpet": (92, 34), "storgarden": (82, 38)}


def _stang(c, x, y, h, sten):
    if sten:
        for dx, dy, r in ((-6, 0, 5.2), (5.5, 0.5, 5.6), (0, 2.6, 5.4)):
            c.shape(ellipse_points(x + dx, y + dy, r, r * 0.66, n=11), "granit", ink_width=0.9, wet=0.3)
    q = [(x - 2.4, y), (x - 1.7, y - h), (x + 1.7, y - h), (x + 2.4, y)]
    c.shape(densify(q, True, 10), "vitt_tra", ink_width=1.1, wet=0.3)
    c.glaze([(x + 0.6, y), (x + 0.5, y - h), (x + 1.7, y - h), (x + 2.4, y)], "#6d5d6b", opacity=0.35, blur=0.4)
    c.shape(ellipse_points(x, y - h - 2.6, 3.7, 3.7, n=14), "halmgult", ink_width=1.0, wet=0.3)
    if sten:                                # knapen som linan görs fast i
        c.ink([(x + 2, y - 25), (x + 5, y - 27)], width=1.8)
        c.ink([(x + 2, y - 31), (x + 5, y - 29)], width=1.8)


def _duk(c, slag, x, y):
    w, h = BREDD[slag]
    kant = [(x, y), (x + w, y + h / 2), (x, y + h)] if slag == "torpet" else [(x, y), (x + w, y + 2), (x + w * 0.74, y + h / 2), (x + w, y + h - 2), (x, y + h)]
    q = densify(kant, True, 5)
    c.body.append('<path d="M' + " L".join(f"{a:.1f},{b:.1f}" for a, b in q) + 'Z" fill="#fffdf8"/>')
    # En ljus rand och en liten sol nära stången, så att den går att skilja från ett tygstycke på tork
    rand = [(x + w * 0.26, y + (h * 0.13 if slag == "torpet" else 0)), (x + w * 0.33, y + (h * 0.165 if slag == "torpet" else 0)), (x + w * 0.33, y + h * (0.835 if slag == "torpet" else 1)), (x + w * 0.26, y + h * (0.87 if slag == "torpet" else 1))]
    c.body.append('<path d="M' + " L".join(f"{a:.1f},{b:.1f}" for a, b in rand) + 'Z" fill="#7a6a5c" opacity="0.30"/>')
    c.ink(q, closed=True, width=1.5, amp=0.25)
    c.ink([(x + 0.8, y), (x + 0.8, y + h)], width=2.6, amp=0.1)


def bygg(mapp: Path) -> None:
    c = Canvas(W, H, 1958, fx=0.6)
    for namn, h in (("stang", STANG), ("topp", TOPP)):
        x, y, _, _, fx, fy = MATT[namn]
        _stang(c, x + fx, y + fy, h, namn == "stang")
    for slag in BREDD:
        x, y, _, _, fx, fy = MATT[slag]
        _duk(c, slag, x + fx, y + fy)
    _rit(c.to_svg(), 2).save(mapp / "vimpel.png", optimize=True)
    (mapp / "vimpel.json").write_text("{\n" + ",\n".join(f'  "{k}": {json.dumps(v)}' for k, v in MATT.items()) + "\n}\n", encoding="utf-8", newline="\n")
    print(f"  {mapp.name}/vimpel.png")
