"""
Gränssnittets material: panel, knappar, flik, ramar, pratbubbla, avdelare, rullist och mätare.

Allt är niodelade bilder. Mitten och kanterna upprepar sig med perioden P, och både bruset och de
skeva linjerna har samma period, så att de går att lägga kant i kant utan skarv. Måtten står i
MATERIAL.md och i meta(), som render.py skriver till game/art/ui/material.json.

Materialen ska vara lugna: ett par toner, låg kontrast, inga skuggor utanför formen.
"""
from __future__ import annotations

import base64
import io
import math
import random

from PIL import Image

from svglib import col

# Ytorna, ljusast först. Panelen är mörkare än knapparna, så att det man kan trycka på syns.
PAPPER_LJUS = "#fbf5e6"
PAPPER = "#f4ecd9"
PANEL = "#e6d9ba"
PANEL_MORK = "#d3c197"
NEDTRYCKT = "#d9c08c"
TRA = "#a58d6c"
TRA_LJUS = "#c0a985"
BLACK = "blck"

# Bilderna renderas i fyrdubbel storlek, och bruset räknas ut i de bildpunkterna.
TAT = 4


def _brus(w: int, h: int, fx: float, fy: float, kontrast: float, fro: int) -> str:
    """
    Brunt brus med perioden w gånger h enheter, som en bild i SVG:n. resvg bryr sig inte om stitchTiles i
    feTurbulence, så det bruset har en skarv där materialet upprepas.
    """
    rng = random.Random(fro)
    lager = []
    for oktav in (1, 2):
        nx, ny = max(1, round(fx * w * oktav)), max(1, round(fy * h * oktav))
        vinklar = [[rng.uniform(0, 2 * math.pi) for _ in range(nx)] for _ in range(ny)]
        lager.append((nx, ny, [[(math.cos(v), math.sin(v)) for v in rad] for rad in vinklar], 1 / oktav))
    W, H = w * TAT, h * TAT
    mjuk = lambda t: t * t * t * (t * (6 * t - 15) + 10)
    ut = bytearray()
    for y in range(H):
        for x in range(W):
            summa = 0.0
            for nx, ny, g, styrka in lager:
                u, v = (x + .5) / W * nx, (y + .5) / H * ny
                i, j = int(u), int(v)
                u, v = u - i, v - j
                i2, j2 = (i + 1) % nx, (j + 1) % ny
                a, b, c, d = g[j][i], g[j][i2], g[j2][i], g[j2][i2]
                su, sv = mjuk(u), mjuk(v)
                upp = (a[0] * u + a[1] * v) * (1 - su) + (b[0] * (u - 1) + b[1] * v) * su
                ner = (c[0] * u + c[1] * (v - 1)) * (1 - su) + (d[0] * (u - 1) + d[1] * (v - 1)) * su
                summa += (upp * (1 - sv) + ner * sv) * styrka * 1.4
            alfa = kontrast * ((summa + 1) / 2 - .42)
            ut += bytes((66, 43, 23, max(0, min(255, round(alfa * 255)))))
    fil = io.BytesIO()
    Image.frombytes("RGBA", (W, H), bytes(ut)).save(fil, "PNG")
    return "data:image/png;base64," + base64.b64encode(fil.getvalue()).decode()


class Yta:
    """En SVG-bild i 1x med ytor som upprepas och linjer med samma period."""

    def __init__(self, w: int, h: int, seed: int, px: int, py: int | None = None, mx: int = 0, my: int | None = None):
        self.w, self.h = w, h
        self.px, self.py = px, px if py is None else py
        self.mx, self.my = mx, mx if my is None else my
        self.rng = random.Random(seed)
        self.defs: list[str] = []
        self.body: list[str] = []
        self.n = 0

    def _id(self) -> str:
        self.n += 1
        return f"i{self.n}"

    # --- linjer ---------------------------------------------------------------

    def _vag(self, period: float, start: float, amp: float):
        a, b = self.rng.uniform(0, 6.28), self.rng.uniform(0, 6.28)
        k = 2 * math.pi / period
        return lambda t: amp * (.7 * math.sin(k * (t - start) + a) + .4 * math.sin(2 * k * (t - start) + b))

    def ruta(self, x0: float, y0: float, x1: float, y1: float, amp: float = .7, horn: float = 2.0) -> dict:
        """En skev rektangel. Den och dess kontur delar samma vågor."""
        return dict(x0=x0, y0=y0, x1=x1, y1=y1, horn=horn,
                    s=[self._vag(self.px, self.mx, amp), self._vag(self.py, self.my, amp),
                       self._vag(self.px, self.mx, amp), self._vag(self.py, self.my, amp)],
                    t=[self._vag(self.px, self.mx, .3), self._vag(self.py, self.my, .3),
                       self._vag(self.px, self.mx, .3), self._vag(self.py, self.my, .3)])

    @staticmethod
    def _varv(r: dict, inat: float = 0, bredd: float = 0) -> str:
        """Banan runt rutan, flyttad inåt. bredd != 0 lägger till linjens ojämna halva tjocklek."""
        x0, y0, x1, y1 = r["x0"], r["y0"], r["x1"], r["y1"]
        h = max(.6, r["horn"] - inat)
        s, t = r["s"], r["t"]

        def d(i, q):
            return s[i](q) + (inat + bredd * (1 + t[i](q)) / 2)

        def led(a, b):
            n = max(2, int(abs(b - a) / 2))
            return [a + (b - a) * i / n for i in range(n + 1)]
        i = inat
        p = [(x, y0 + d(0, x)) for x in led(x0 + i + h, x1 - i - h)]
        p += [(x1 - d(1, y), y) for y in led(y0 + i + h, y1 - i - h)]
        p += [(x, y1 - d(2, x)) for x in led(x1 - i - h, x0 + i + h)]
        p += [(x0 + d(3, y), y) for y in led(y1 - i - h, y0 + i + h)]
        return "M" + " L".join(f"{x:.2f},{y:.2f}" for x, y in p) + " Z"

    def kontur(self, r: dict, bredd: float = 1.6, farg: str = BLACK, opacity: float = .9, inat: float = 0) -> None:
        self.body.append(f'<path d="{self._varv(r, inat, -bredd)} {self._varv(r, inat, bredd)}" fill="{col(farg)}" '
                         f'fill-rule="evenodd" opacity="{opacity}"/>')

    # --- ytor -----------------------------------------------------------------

    def fyll(self, bana: str, farg: str, sort: str = "papper", styrka: float = 1.0, utom: str = "") -> None:
        """Fyller en bana med papper eller trä. Bruset upprepas med perioden, räknat från marginalen."""
        gid, cid = self._id(), self._id()
        px, py = self.px, self.py
        fx, fy = {"papper": (.36, .28), "tra_v": (2 / px, .42), "tra_l": (.42, 2 / py)}[sort]
        kontrast = {"papper": .2, "tra_v": 1.1, "tra_l": 1.1}[sort] * styrka
        self.defs.append(
            f'<image id="{gid}" width="{px}" height="{py}" href="{_brus(px, py, fx, fy, kontrast, self.rng.randint(1, 999))}"/>'
            f'<clipPath id="{cid}"><path d="{bana} {utom}" clip-rule="evenodd"/></clipPath>')
        self.body.append(f'<path d="{bana} {utom}" fill="{col(farg)}" fill-rule="evenodd"/><g clip-path="url(#{cid})">')
        x = self.mx - math.ceil(self.mx / px) * px
        while x < self.w:
            y = self.my - math.ceil(self.my / py) * py
            while y < self.h:
                self.body.append(f'<use href="#{gid}" transform="translate({x},{y})"/>')
                y += py
            x += px
        self.body.append("</g>")

    def raw(self, svg: str) -> None:
        self.body.append(svg)

    def svg(self) -> str:
        return (f'<svg xmlns="http://www.w3.org/2000/svg" width="{self.w}" height="{self.h}" '
                f'viewBox="0 0 {self.w} {self.h}"><defs>{"".join(self.defs)}</defs>{"".join(self.body)}</svg>\n')


# --- panelen och ramarna ------------------------------------------------------------------------

RAM = 10      # träribbans bredd


def _ram(y: Yta, mitt: str | None, farg: str = TRA) -> None:
    """Fyra träribbor, och papper i mitten om det finns någon färg."""
    w, h = y.w, y.h
    ytter = y.ruta(1.5, 1.5, w - 1.5, h - 1.5, .6)
    inner = y.ruta(1.5 + RAM, 1.5 + RAM, w - 1.5 - RAM, h - 1.5 - RAM, .5, horn=1)
    if mitt:
        y.fyll(y._varv(inner, -.5), mitt)
    hal = y._varv(inner)
    y.fyll(y._varv(ytter), farg, "tra_v", .8, utom=hal)
    # De stående ribborna ligger över de liggande.
    for x0, x1 in ((0, 1.5 + RAM), (w - 1.5 - RAM, w)):
        cid = y._id()
        y.defs.append(f'<clipPath id="{cid}"><rect x="{x0}" y="0" width="{x1 - x0}" height="{h}"/></clipPath>')
        y.raw(f'<g clip-path="url(#{cid})">')
        y.fyll(y._varv(ytter), farg, "tra_l", .8)
        y.raw("</g>")
    y.kontur(ytter, 1.8)
    y.kontur(inner, 1.4)
    for yy in (1.5 + RAM, h - 1.5 - RAM):
        for x0, x1 in ((2, 1.5 + RAM), (w - 1.5 - RAM, w - 2)):
            kort = (1.5 + RAM, x0) if x0 < w / 2 else (w - 1.5 - RAM, x1)
            y.raw(f'<path d="M{kort[0]},{2 if yy < h / 2 else h - 2} V{yy}" stroke="{col(BLACK)}" stroke-width="1.1" opacity=".75"/>')


def panel() -> Yta:
    y = Yta(112, 112, 11, 64, mx=24)
    _ram(y, PANEL)
    return y


def ram_karta() -> Yta:
    y = Yta(112, 112, 12, 64, mx=24)
    _ram(y, None)
    return y


def ram_radgivare() -> Yta:
    y = Yta(112, 112, 13, 64, mx=24)
    _ram(y, PAPPER)
    return y


# --- knappar och flikar -------------------------------------------------------------------------


def _knapp(w: int, m: int, seed: int, lage: str, linje: float, tjock: float) -> Yta:
    """En träbricka med papper på. Tjockleken syns nertill tills man trycker."""
    y = Yta(w, w, seed, w - 2 * m, mx=m)
    e = 1.2 + linje / 2
    if lage == "avstangd":
        r = y.ruta(e, e + 1, w - e, w - e - 1, .5)
        y.fyll(y._varv(r), "#dfd1b0", styrka=.6)
        y.kontur(r, linje * .75, "#8c7b5f", .6)
        return y
    if lage == "nedtryckt":
        r = y.ruta(e, e + tjock * .7, w - e, w - e, .5)
        y.fyll(y._varv(r), NEDTRYCKT, styrka=.8)
        # Kanten ovanför kastar en smal skugga, ritad som ett streck.
        y.kontur(r, 2.2, "#8a6a3c", .45, inat=linje)
        y.kontur(r, linje * 1.15)
        return y
    r = y.ruta(e, e, w - e, w - e, .5)
    y.fyll(y._varv(r), TRA_LJUS if lage == "vanlig" else "halmgult", "tra_v", .5)
    topp = dict(r, y1=w - e - tjock)
    y.fyll(y._varv(topp), PAPPER if lage == "vanlig" else PAPPER_LJUS, styrka=.6)
    y.kontur(topp, linje * .7, opacity=.75)
    y.kontur(r, linje if lage == "vanlig" else linje * 1.5)
    return y


def _flik(lage: str) -> Yta:
    """En flik som står på panelens papper. Den valda har ingen linje nertill."""
    w, m = 56, 12
    y = Yta(w, w, 31, w - 2 * m, mx=m)
    vald = lage == "vald"
    r = y.ruta(1.8, 2 if vald else 6, w - 1.8, w + 8, .5, horn=3)
    y.fyll(y._varv(r), {"vanlig": PANEL_MORK, "pekad": "#e2d2a8", "vald": PANEL}[lage], styrka=.7)
    y.kontur(r, 1.7 if vald else 1.4, opacity=.9 if vald else .7)
    if not vald:
        bas = y.ruta(-9, -9, w + 9, w - 1.2, .4)
        y.kontur(bas, 1.7)
    return y


# --- pratbubblan --------------------------------------------------------------------------------


def pratbubbla() -> Yta:
    y = Yta(96, 96, 41, 64, mx=16)
    r = y.ruta(2, 2, 94, 94, .7, horn=6)
    y.fyll(y._varv(r), PAPPER_LJUS, styrka=.6)
    y.kontur(r, 1.8)
    return y


def pratbubbla_pil(hall: str) -> Yta:
    """Bubblans tapp. Läggs med de fyra första pixlarna över bubblans kant, så att linjen försvinner."""
    y = Yta(28, 28, 42, 28)
    form = "M3,0 L4,4 Q9,14 23,25 Q19,14 21,4 L22,0 Z"
    kant = "M3.4,2 L4,4 Q9,14 23,25 Q19,14 21,4 L21.6,2"
    if hall == "hoger":
        y.raw('<g transform="matrix(0,1,1,0,0,0)">')
    y.raw(f'<path d="{form}" fill="{PAPPER_LJUS}"/>'
          f'<path d="{kant}" fill="none" stroke="{col(BLACK)}" stroke-width="1.8" stroke-linejoin="round" opacity=".9"/>')
    if hall == "hoger":
        y.raw("</g>")
    return y


def falt() -> Yta:
    """Skrivfältet: ljust papper nedsänkt i panelen, med ett streck att skriva på."""
    y = Yta(48, 48, 44, 32, mx=8)
    r = y.ruta(1.6, 1.6, 46.4, 46.4, .4, horn=2)
    y.fyll(y._varv(r), PAPPER_LJUS, styrka=.5)
    y.kontur(r, 1.1, "blck_ljus", .7)
    return y


# --- avdelare, rullist, mätare ------------------------------------------------------------------


def avdelare() -> Yta:
    y = Yta(80, 6, 51, 64, 6, mx=8, my=0)
    v, t = y._vag(64, 8, .6), y._vag(64, 8, .3)
    xs = [2 + i for i in range(77)]
    bredd = [1.3 * (1 + t(x)) * min(1, (x - 1) / 7, (79 - x) / 7) for x in xs]
    upp = [(x, 3 + v(x) - b / 2) for x, b in zip(xs, bredd)]
    ner = [(x, 3 + v(x) + b / 2) for x, b in zip(xs, bredd)][::-1]
    y.raw('<path d="M' + " L".join(f"{a:.2f},{b:.2f}" for a, b in upp + ner) + f' Z" fill="{col("blck_ljus")}" opacity=".75"/>')
    return y


def rullist_spar() -> Yta:
    y = Yta(14, 48, 52, 14, 32, mx=0, my=8)
    r = y.ruta(3, 1.5, 11, 46.5, .3, horn=2)
    y.fyll(y._varv(r), PANEL_MORK, styrka=.7)
    y.kontur(r, 1.0, "blck_ljus", .7)
    return y


def rullist_grepp(lage: str) -> Yta:
    y = Yta(14, 48, 53, 14, 32, mx=0, my=8)
    r = y.ruta(1.4, 1.4, 12.6, 46.6, .3, horn=2)
    y.fyll(y._varv(r), {"vanlig": TRA_LJUS, "pekad": "#d6bf98", "nedtryckt": TRA}[lage], "tra_l", .6)
    y.kontur(r, 1.8 if lage == "pekad" else 1.4)
    return y


def matare(del_: str) -> Yta:
    """Tre lager med samma mått: bakgrund, fyllning och ram, för TextureProgressBar."""
    y = Yta(48, 14, 61, 32, 14, mx=8, my=0)
    r = y.ruta(1.4, 1.4, 46.6, 12.6, .35, horn=1.5)
    if del_ == "ram":
        y.kontur(r, 1.5)
    else:
        farg = {"bakgrund": PANEL_MORK, "gron": "mossgront", "gul": "halmgult", "rod": "falurott"}[del_]
        y.fyll(y._varv(r), farg, styrka=.8)
    return y


LAGEN = ("vanlig", "pekad", "nedtryckt", "avstangd")


def alla() -> dict[str, Yta]:
    ut = {"panel": panel(), "ram_karta": ram_karta(), "ram_radgivare": ram_radgivare()}
    for l in LAGEN:
        ut[f"knapp_stor_{l}"] = _knapp(56, 12, 21, l, 1.8, 4)
        ut[f"knapp_liten_{l}"] = _knapp(48, 8, 22, l, 1.5, 2.6)
    for l in ("vanlig", "pekad", "vald"):
        ut[f"flik_{l}"] = _flik(l)
    ut["pratbubbla"] = pratbubbla()
    ut["pratbubbla_pil_ner"] = pratbubbla_pil("ner")
    ut["pratbubbla_pil_hoger"] = pratbubbla_pil("hoger")
    ut["falt"] = falt()
    ut["avdelare"] = avdelare()
    ut["rullist_spar"] = rullist_spar()
    for l in LAGEN[:3]:
        ut[f"rullist_grepp_{l}"] = rullist_grepp(l)
    for d in ("bakgrund", "gron", "gul", "rod", "ram"):
        ut[f"matare_{d}"] = matare(d)
    return ut


# Bara i fyrdubbel storlek: spelet räknar om bilderna till exakt de punkter de får på skärmen (Style.Fit).
ZOOMS = (TAT,)

# Niodelningens marginaler (vänster, uppe, höger, nere) och innehållets, i pixlar.
_M = {"panel": ((24,) * 4, (18,) * 4), "ram_karta": ((24,) * 4, (12,) * 4), "ram_radgivare": ((24,) * 4, (16,) * 4),
      "knapp_stor": ((12,) * 4, (7, 5, 7, 9)), "knapp_liten": ((8,) * 4, (5, 3, 5, 6)), "flik": ((12,) * 4, (6, 8, 6, 4)), "falt": ((8,) * 4, (9, 4, 9, 5)),
      "pratbubbla": ((16,) * 4, (12, 9, 12, 10)), "avdelare": ((8, 0, 8, 0), (0,) * 4), "rullist": ((0, 8, 0, 8), (0,) * 4),
      "matare": ((8, 0, 8, 0), (0,) * 4)}


def meta() -> dict:
    ut = {}
    for namn, y in alla().items():
        if "_pil_" in namn:
            continue
        nyckel = next(k for k in _M if namn.startswith(k))
        marg, inne = _M[nyckel]
        if namn.startswith("knapp") and namn.endswith("nedtryckt"):
            inne = (inne[0], inne[1] + 3, inne[2], inne[3] - 3) if "stor" in namn else (inne[0], inne[1] + 2, inne[2], inne[3] - 2)
        ut[namn] = {"size": [y.w, y.h], "texture_margins": list(marg), "content_margins": list(inne)}
    return ut


def build() -> dict[str, str]:
    return {n: y.svg() for n, y in alla().items()}
