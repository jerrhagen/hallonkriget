"""
Jorden som stigarna trampas i, en sömlös textur på fyra rutor (mark_jord).

Stigarna var sexton rutor, en per kombination av grannar, och blev raka rör med fyrkantiga skarvar.
Nu ritar game/Shaders/mark.gdshader dem som ett sammanhängande band genom alla rutor som är stig,
oavsett hur de ligger: en mörkare ytterkant som är trasig mot gräset och en ljusare, upptrampad
mitt, som i docs/stilprov/inzoomat.jpg. Alla sexton kombinationer följer av sig själva, liksom
snedden när stigen går i trappsteg. Samma jord ligger på gårdsplanen, i åkern och vid skrothögen.
"""
from __future__ import annotations

import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from terrain.mark import SIZE, dash, strokes  # noqa: E402
from terrain.rit import Blot, pigment, seamless  # noqa: E402


def jord() -> str:
    """Bar jord: upptrampade stigar, skrothögens mark och åkern."""
    return seamless(SIZE, pigment("#a98458", [
        Blot(0.007, 151, "#86633f", 0.55, cut=0.47, soft=2.8),
        Blot(0.010, 157, "#c6a572", 0.5, cut=0.50, soft=3.2),
        Blot(0.018, 163, "#8a6743", 0.25, cut=0.54, soft=7, rim=True, octaves=4),
    ], grain=0.2), strokes(108, 170, dash(["#75563a", "#c9a877", "#6b4e35"], (3, 9), 1.0, 0.5, tilt=0.3)))


def build() -> dict[str, str]:
    """Texturen skrivs av rendera.py tillsammans med de andra."""
    return {}
