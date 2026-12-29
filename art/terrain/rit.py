"""
Ritknep som bara terrängen behöver: sömlösa akvarelltexturer, penseldrag, strån och ett
sprite-ark. Bygger på art/svglib.py utan att ändra den.

Koordinater i pixlar vid 1x (128 px per ruta). Allt slumpas från fasta frön.
"""
from __future__ import annotations

import math
import sys
from dataclasses import dataclass
from pathlib import Path

from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from svglib import Canvas, Point, col, densify, ellipse_points, limb, smooth_path, wobble  # noqa: E402,F401

TILE = 128

# Terrängens egna färger, utöver paletten.
GRAN_LJUS = "#73875a"
GRAN_MELLAN = "#54704a"
GRAN = "#3f5a3c"
GRAN_MORK = "#2c4030"
GRAN_DJUP = "#22332a"
BARK = "#6f5440"
BARK_MORK = "#4b382b"
BARK_LJUS = "#94765a"
SNITT = "#d8b983"
MOSSA = "#7d8a45"
MOSSA_MORK = "#566430"
LAV = "#c2bd9c"
STRA = "#d9c173"


# ---------------------------------------------------------------------------
# Sömlösa texturer


@dataclass
class Blot:
    """Ett lager pigment: brus som klipps till flammiga fläckar i en färg. kant ger en mörkare torkrand."""
    freq: float
    seed: int
    color: str
    strength: float      # täckning där fläcken är som tätast
    cut: float = 0.5     # hur stor del av bruset som blir färg: lägre ger mer
    soft: float = 4.0    # högre ger skarpare kanter
    rim: bool = False
    stretch: float = 1.0  # över 1 drar ut fläckarna på bredden
    octaves: int = 3


def _hex(c: str) -> tuple[float, float, float]:
    h = col(c).lstrip("#")
    return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))


def seamless(size: int, filter_body: str, extra: str = "", fid: str = "tex") -> str:
    """
    En kvadratisk textur som går kant i kant. Filtret målas i ett dubbelt så stort fält, och de
    sista tjugofem procenten tonas över i det som ligger en period bort.
    """
    s = size
    return f"""<svg xmlns="http://www.w3.org/2000/svg" width="{s}" height="{s}" viewBox="0 0 {s} {s}">
<defs>
<filter id="{fid}" filterUnits="userSpaceOnUse" x="{-s}" y="{-s}" width="{2 * s}" height="{2 * s}" color-interpolation-filters="sRGB">
{filter_body}
</filter>
<linearGradient id="gx" gradientUnits="userSpaceOnUse" x1="{s * 0.72:.0f}" y1="0" x2="{s}" y2="0"><stop offset="0" stop-color="#000"/><stop offset="1" stop-color="#fff"/></linearGradient>
<linearGradient id="gy" gradientUnits="userSpaceOnUse" x1="0" y1="{s * 0.72:.0f}" x2="0" y2="{s}"><stop offset="0" stop-color="#000"/><stop offset="1" stop-color="#fff"/></linearGradient>
<mask id="mx" maskUnits="userSpaceOnUse" x="0" y="{-s}" width="{s}" height="{2 * s}"><rect x="0" y="{-s}" width="{s}" height="{2 * s}" fill="url(#gx)"/></mask>
<mask id="my" maskUnits="userSpaceOnUse" x="0" y="0" width="{s}" height="{s}"><rect width="{s}" height="{s}" fill="url(#gy)"/></mask>
<rect id="falt" x="{-s}" y="{-s}" width="{2 * s}" height="{2 * s}" filter="url(#{fid})"/>
<g id="rad"><use href="#falt"/><g mask="url(#mx)"><use href="#falt" transform="translate({s},0)"/></g></g>
</defs>
<use href="#rad"/><g mask="url(#my)"><use href="#rad" transform="translate(0,{s})"/></g>
{extra}
</svg>
"""


def pigment(base: str, blots: list[Blot], grain: float = 0.10, grain_seed: int = 5) -> str:
    """Filterkroppen till en akvarellyta: bottenfärg, flammiga lager och ett fint korn."""
    r, g, b = _hex(base)
    parts = [f'<feFlood flood-color="{col(base)}" result="botten"/>']
    merge = ['<feMergeNode in="botten"/>']
    for i, bl in enumerate(blots):
        r, g, b = _hex(bl.color)
        fx, fy = bl.freq / bl.stretch, bl.freq
        parts.append(f'<feTurbulence type="fractalNoise" baseFrequency="{fx:.4f} {fy:.4f}" numOctaves="{bl.octaves}" seed="{bl.seed}" result="n{i}"/>')
        # Bruset ligger kring 0,5. soft och cut gör om det till täckning 0..1.
        parts.append(f'<feColorMatrix in="n{i}" type="matrix" values="0 0 0 0 {r:.3f}  0 0 0 0 {g:.3f}  0 0 0 0 {b:.3f}  {bl.soft:.2f} 0 0 0 {-bl.soft * bl.cut:.3f}" result="f{i}"/>')
        s = bl.strength
        table = f"0 {s * 1.0:.2f} {s * 0.75:.2f} {s * 0.62:.2f} {s * 0.7:.2f} {s * 0.6:.2f}" if bl.rim else f"0 {s * 0.5:.2f} {s:.2f}"
        parts.append(f'<feComponentTransfer in="f{i}" result="g{i}"><feFuncA type="table" tableValues="{table}"/></feComponentTransfer>')
        merge.append(f'<feMergeNode in="g{i}"/>')
    parts.append(f'<feTurbulence type="fractalNoise" baseFrequency="0.55" numOctaves="2" seed="{grain_seed}" result="korn"/>')
    parts.append(f'<feColorMatrix in="korn" type="matrix" values="0 0 0 0 0.20  0 0 0 0 0.16  0 0 0 0 0.10  {grain * 5:.2f} 0 0 0 {-grain * 2.4:.3f}" result="kornfarg"/>')
    merge.append('<feMergeNode in="kornfarg"/>')
    return "\n".join(parts) + "\n<feMerge>" + "".join(merge) + "</feMerge>"


# ---------------------------------------------------------------------------
# Penseldrag


def group_wash(c: Canvas, items: list[tuple[list[Point], str, float]], wet: float = 0.6, grain: float = 0.9,
               amp: float = 1.0) -> None:
    """Flera ytor målade med samma pensel: ett enda akvarellfilter över alla, så att de flyter ihop."""
    fid = c._wash_filter(wet, grain)
    wash_group(c, fid, wash_paths(c, items, amp))


def wash_paths(c: Canvas, items: list[tuple[list[Point], str, float]], amp: float = 1.0) -> list[str]:
    """Penseldragen till en group_wash, för den som drar dem ett i taget och lägger ihop dem sedan."""
    return [f'<path d="{smooth_path(wobble(pts, c.rng, closed=True, amp=amp * c.fx, step=7 * c.fx), True)}" fill="{col(color)}" opacity="{opacity:.2f}"/>' for pts, color, opacity in items]


def wash_group(c: Canvas, fid: str, paths: list[str]) -> None:
    c.raw(f'<g filter="url(#{fid})">')
    for p in paths:
        c.raw(p)
    c.raw("</g>")


def flat(c: Canvas, pts: list[Point], color: str, opacity: float = 1.0) -> None:
    """En ren yta utan filter: botten under akvarellen, så att det bakom inte lyser igenom."""
    c.raw(f'<path d="{smooth_path(pts, True)}" fill="{col(color)}" opacity="{opacity:.2f}"/>')


def stroke(c: Canvas, pts: list[Point], width: float, color: str, opacity: float = 0.9, amp: float = 0.5,
           jitter: float = 0.35) -> None:
    c.ink(pts, width=width, color=color, opacity=opacity, amp=amp, jitter=jitter)


def leaf(a: Point, b: Point, width: float, belly: float = 0.45) -> list[Point]:
    """Ett penseldrag från a till b, bredast vid belly."""
    dx, dy = b[0] - a[0], b[1] - a[1]
    ln = math.hypot(dx, dy) or 1
    nx, ny = -dy / ln, dx / ln
    left, right = [], []
    for t in (0.0, 0.18, belly, 0.75, 1.0):
        w = width / 2 * (math.sin(math.pi * min(1.0, t / (2 * belly) if t < belly else 0.5 + (t - belly) / (2 * (1 - belly)))) if 0 < t < 1 else 0.05)
        x, y = a[0] + dx * t, a[1] + dy * t
        left.append((x + nx * w, y + ny * w))
        right.append((x - nx * w, y - ny * w))
    return left + right[::-1]


def blade(c: Canvas, x: float, y: float, ln: float, lean: float, width: float, color: str, opacity: float = 0.85) -> None:
    """Ett grässtrå som smalnar av och böjer sig."""
    tip = (x + lean, y - ln)
    mid = (x + lean * 0.3, y - ln * 0.6)
    w = width / 2
    c.raw(f'<path d="M{x - w:.2f},{y:.2f} Q{mid[0] - w:.2f},{mid[1]:.2f} {tip[0]:.2f},{tip[1]:.2f} '
          f'Q{mid[0] + w:.2f},{mid[1]:.2f} {x + w:.2f},{y:.2f} Z" fill="{col(color)}" opacity="{opacity:.2f}"/>')


def tuft(c: Canvas, x: float, y: float, size: float, colors: list[str], n: int = 7, spread: float = 0.6,
         width: float = 1.7) -> None:
    for i in range(n):
        t = (i / max(1, n - 1) - 0.5) * 2
        ln = size * c.rng.uniform(0.6, 1.0) * (1 - 0.25 * abs(t))
        blade(c, x + t * size * 0.16, y + c.rng.uniform(-0.6, 0.6), ln, t * size * spread + c.rng.uniform(-2, 2),
              width * c.rng.uniform(0.8, 1.2), c.rng.choice(colors), c.rng.uniform(0.65, 0.95))


def rect_points_safe(x: float, y: float, w: float, h: float) -> list[Point]:
    """En rektangel med täta hörn: kurvan genom fyra punkter blir annars rund som en korv."""
    e = min(w, h) * 0.12
    return [(x + e, y), (x + w - e, y), (x + w, y + e), (x + w, y + h - e), (x + w - e, y + h), (x + e, y + h), (x, y + h - e), (x, y + e)]


def shadow(c: Canvas, x: float, y: float, rx: float, ry: float, opacity: float = 0.34) -> None:
    """Markskugga: en varm mörk fläck åt höger, ljuset kommer från vänster."""
    c.glaze(ellipse_points(x, y, rx, ry, n=16), "#3b3a22", opacity=opacity, blur=max(1.4, ry * 0.22))


# ---------------------------------------------------------------------------
# Sprite-ark


@dataclass
class Sprite:
    name: str
    canvas: Canvas
    foot: Point   # punkten som står på marken


class Sheet:
    """Samlar små bilder till ett ark och håller reda på var de ligger och var de står."""

    PAD = 6

    def __init__(self, trim: bool = False):
        """trim: skär bort det tomma runt varje bild. Då ligger foten på olika ställen i bilder som ritades på samma yta."""
        self.trim = trim
        self.sprites: list[Sprite] = []

    def new(self, name: str, w: int, h: int, foot: Point, seed: int, fx: float = 0.6) -> Canvas:
        c = Canvas(w, h, seed=seed, fx=fx)
        self.sprites.append(Sprite(name, c, foot))
        return c

    def assemble(self, images: dict) -> tuple[Image.Image, dict]:
        """Klistrar in bilderna (2×) i ett ark, och säger var de ligger (terrang.json, i 1×-pixlar). Arket är hela tiden i
        grafikminnet, också det som är tomt, så bredden är den som ger det minsta arket."""
        cut = {}
        for s in self.sprites:
            box = (0, 0, s.canvas.width, s.canvas.height)
            if self.trim:
                x0, y0, x1, y1 = images[s.name].getchannel("A").getbbox()
                box = (x0 // 2, y0 // 2, (x1 + 1) // 2, (y1 + 1) // 2)
            cut[s.name] = box
        order = sorted(self.sprites, key=lambda s: (cut[s.name][1] - cut[s.name][3], s.name))
        widest = max(b[2] - b[0] for b in cut.values()) + self.PAD
        size, placed = min((self._shelves(order, cut, w) for w in range(widest, 2049, 2)), key=lambda p: (p[0][0] * p[0][1], p[0]))
        sheet = Image.new("RGBA", (size[0] * 2, size[1] * 2))
        for name, (x, y) in placed.items():
            sheet.paste(images[name].crop([v * 2 for v in cut[name]]), (x * 2, y * 2))
        sprites = {s.name: {"rect": [*placed[s.name], cut[s.name][2] - cut[s.name][0], cut[s.name][3] - cut[s.name][1]],
                            "foot": [s.foot[0] - cut[s.name][0], s.foot[1] - cut[s.name][1]]}
                   for s in sorted(self.sprites, key=lambda s: s.name)}
        return sheet, {"size": list(size), "sprites": sprites}

    def _shelves(self, order: list, cut: dict, width: int) -> tuple[tuple[int, int], dict]:
        """Bilderna i rader, de högsta först."""
        placed, x, y, row, right = {}, 0, 0, 0, 0
        for s in order:
            x0, y0, x1, y1 = cut[s.name]
            w, h = x1 - x0 + self.PAD, y1 - y0 + self.PAD
            if x + w > width:
                x, y, row = 0, y + row, 0
            placed[s.name] = (x, y)
            x += w
            row, right = max(row, h), max(right, x)
        return (right, y + row), placed
