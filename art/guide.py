"""
Bilderna i docs/installera.md: vad man klickar på första gången, i Windows och på en Mac.

    python art/guide.py          # -> docs/bilder/windows.png och docs/bilder/mac.png

Rutorna är skisser. Bara det man ska leta efter står i klartext, och övrig text är grå streck: den skiljer sig mellan
versionerna av Windows och macOS. Det man ska klicka på är inringat med rödpenna, som i spelet.
"""
from __future__ import annotations

import base64
import io
import math
import random
from pathlib import Path

import resvg_py
from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "docs" / "bilder"
FONT = "Segoe UI, Helvetica Neue, Inter, Liberation Sans, sans-serif"
INK, GREY, RED, ON_BLUE, PAPER = "#2b2119", "#c9c6c0", "#c0392b", "#ff7a5c", "#f4ecd9"
WIDTH, HEIGHT, GAP = 460, 400, 26


def text(x: float, y: float, words: str, size: float = 15, colour: str = INK, weight: int = 400, anchor: str = "start") -> str:
    return (f'<text x="{x}" y="{y}" font-family="{FONT}" font-size="{size}" font-weight="{weight}" fill="{colour}" '
            f'text-anchor="{anchor}">{words}</text>')


def box(x: float, y: float, w: float, h: float, fill: str, r: float = 8, line: str = "none") -> str:
    return f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{r}" fill="{fill}" stroke="{line}"/>'


def bars(x: float, y: float, widths: tuple[int, ...], colour: str = GREY) -> str:
    """Text som inte spelar någon roll."""
    return "".join(box(x, y + 17 * i, w, 7, colour, 3.5) for i, w in enumerate(widths))


def button(x: float, y: float, w: float, words: str, fill: str = "#e7e5e1", colour: str = INK, r: float = 5) -> str:
    return box(x, y, w, 30, fill, r) + text(x + w / 2, y + 20, words, 14, colour, 500, "middle")


def ring(x: float, y: float, w: float, h: float, seed: int, colour: str = RED) -> str:
    """Ett varv med rödpenna, som inte riktigt möts."""
    rng = random.Random(seed)
    cx, cy, rx, ry = x + w / 2, y + h / 2, w / 2 + 15, h / 2 + 13
    points = []
    for i in range(27):
        a = -2.2 + i * (2 * math.pi + 0.45) / 26
        grow = 1 + 0.035 * i / 26 + rng.uniform(-0.012, 0.012)
        points.append((cx + rx * grow * math.cos(a), cy + ry * grow * math.sin(a)))
    path = f"M{points[0][0]:.1f} {points[0][1]:.1f}" + "".join(
        f"Q{a[0]:.1f} {a[1]:.1f} {(a[0] + b[0]) / 2:.1f} {(a[1] + b[1]) / 2:.1f}" for a, b in zip(points[1:], points[2:]))
    return f'<path d="{path}" fill="none" stroke="{colour}" stroke-width="3.4" stroke-linecap="round" opacity="0.92"/>'


def icon(x: float, y: float, size: float) -> str:
    small = Image.open(ROOT / "game/art/ui/ikon.png").resize((256, 256), Image.LANCZOS)
    data = io.BytesIO()
    small.save(data, "PNG")
    return f'<image x="{x}" y="{y}" width="{size}" height="{size}" href="data:image/png;base64,{base64.b64encode(data.getvalue()).decode()}"/>'


def sheet(steps: list[tuple[str, str]]) -> str:
    """Rutorna bredvid varandra på ett papper, med nummer och en rad om vad man gör."""
    w = GAP + len(steps) * (WIDTH + GAP)
    out = [f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{HEIGHT}" viewBox="0 0 {w} {HEIGHT}">', box(0, 0, w, HEIGHT, PAPER, 0)]
    for i, (what, drawing) in enumerate(steps):
        x = GAP + i * (WIDTH + GAP)
        out += [f'<circle cx="{x + 17}" cy="38" r="17" fill="{RED}"/>', text(x + 17, 44, str(i + 1), 18, "#ffffff", 700, "middle"),
                text(x + 46, 44, what, 17, INK, 600), f'<g transform="translate({x} 74)">{drawing}</g>']
    return "\n".join(out + ["</svg>"])


def windows() -> str:
    file = (box(0, 0, WIDTH, 300, "#ffffff", 8, "#d8d4cb")
            + box(34, 34, 62, 50, "#f0c75e", 5) + box(34, 28, 28, 14, "#f0c75e", 4)
            + "".join(box(62, 36 + 8 * i, 6, 4, "#6b6558", 1) for i in range(6))
            + text(65, 106, "Hallonkriget-…", 13, INK, 400, "middle") + text(65, 123, "windows.zip", 13, INK, 400, "middle")
            + box(130, 52, 262, 218, "#f7f6f4", 8, "#cfcbc2") + bars(158, 78, (92,)) + bars(158, 110, (128,))
            + box(138, 134, 246, 36, "#e4e9ee", 5) + text(158, 158, "Extrahera alla...", 15)
            + bars(158, 190, (110,)) + bars(158, 218, (84,)) + bars(158, 246, (120,)) + ring(150, 136, 128, 32, 3))

    def blue(inside: str) -> str:
        return box(0, 0, WIDTH, 300, "#1f5fa8", 3) + text(30, 52, "Windows skyddade datorn", 23, "#ffffff", 600) + inside

    first = blue(bars(30, 80, (372, 340, 190), "#6f9ccb") + text(30, 158, "Mer information", 15, "#ffffff", 500)
                 + '<path d="M30 163h114" stroke="#ffffff"/>' + button(316, 246, 116, "Kör inte", "#c9d8ea", "#123c6d", 0) + ring(28, 146, 116, 20, 5, ON_BLUE))
    second = blue(bars(30, 80, (372, 340, 190), "#6f9ccb") + text(30, 160, "Hallonkriget.exe", 15, "#ffffff", 500) + bars(30, 174, (150,), "#6f9ccb")
                  + button(184, 246, 116, "Kör ändå", "#c9d8ea", "#123c6d", 0) + button(316, 246, 116, "Kör inte", "#c9d8ea", "#123c6d", 0) + ring(184, 246, 116, 30, 8, ON_BLUE))
    return sheet([("Högerklicka på filen och packa upp", file), ("Klicka på Mer information", first), ("Klicka på Kör ändå", second)])


def mac() -> str:
    alert = (box(80, 0, 300, 300, "#f2f1ef", 22, "#d3d0ca") + icon(204, 22, 52) + text(230, 104, "”Hallonkriget” har inte", 16, INK, 600, "middle")
             + text(230, 125, "öppnats", 16, INK, 600, "middle") + bars(115, 146, (230, 214)) + bars(150, 180, (160,))
             + button(102, 208, 256, "Klar", "#3b82f6", "#ffffff", 9) + button(102, 250, 256, "Flytta till papperskorgen", "#dcdad6", INK, 9) + ring(196, 212, 68, 22, 11))
    settings = (box(0, 0, WIDTH, 300, "#ffffff", 14, "#d3d0ca") + '<path d="M14 0h146v300h-146a14 14 0 0 1 -14 -14v-272a14 14 0 0 1 14 -14z" fill="#eceae6"/>'
                + "".join(f'<circle cx="{18 + 18 * i}" cy="18" r="5.5" fill="{c}"/>' for i, c in enumerate(("#ec6a5e", "#f4bf4f", "#61c554")))
                + bars(20, 52, (90,)) + bars(20, 80, (74,)) + bars(20, 108, (100,)) + box(8, 128, 146, 42, "#3b82f6", 7)
                + text(20, 146, "Integritet och", 13, "#ffffff", 500) + text(20, 162, "säkerhet", 13, "#ffffff", 500) + bars(20, 188, (84,)) + bars(20, 216, (104,))
                + text(184, 40, "Säkerhet", 16, INK, 600) + bars(184, 58, (200,)) + bars(184, 84, (150,))
                + box(176, 118, 268, 130, "#f6f5f3", 10, "#e2dfd9") + text(192, 146, "”Hallonkriget” ...", 14, INK, 500) + bars(192, 160, (226, 180))
                + button(314, 204, 116, "Öppna ändå", "#e1dfda", INK, 7) + ring(314, 204, 116, 30, 14))
    again = (box(80, 0, 300, 300, "#f2f1ef", 22, "#d3d0ca") + icon(204, 22, 52) + text(230, 104, "Öppna ”Hallonkriget”?", 16, INK, 600, "middle")
             + bars(115, 126, (230, 214)) + bars(150, 160, (160,)) + button(102, 194, 256, "Öppna ändå", "#dcdad6", INK, 9)
             + button(102, 236, 256, "Klar", "#3b82f6", "#ffffff", 9) + ring(180, 197, 100, 24, 17))
    return sheet([("Klicka på Klar", alert), ("Systeminställningar: Öppna ändå", settings), ("Öppna ändå, och lösenordet", again)])


def main() -> None:
    OUT.mkdir(parents=True, exist_ok=True)
    for name, svg in (("windows", windows()), ("mac", mac())):
        picture = Image.open(io.BytesIO(bytes(resvg_py.svg_to_bytes(svg_string=svg, zoom=1)))).convert("RGB")
        # Få färger, så filen blir liten.
        picture.quantize(192, dither=Image.Dither.NONE).save(OUT / f"{name}.png", optimize=True)
        print(OUT / f"{name}.png", picture.size, (OUT / f"{name}.png").stat().st_size // 1024, "kB")


if __name__ == "__main__":
    main()
