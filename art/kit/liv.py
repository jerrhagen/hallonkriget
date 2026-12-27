"""
Livet i husen: delarna som rör sig och tidkartan som säger i vilken ordning huset byggs.

**Delar.** Det som ska röra sig i spelet ritas i samma modul som huset, på sin plats, men i ett block:

    with c.part("flagga", at=(x, y), motion="vaj", when="alltid"):
        ...

Blocket hamnar i en egen bild i stället för i husets. `at` är fästet: axeln, gångjärnet eller stången.
Spelet (game/View/HousePart.cs) ritar delen på samma ställe och rör den. `motion` och `when` står i STIL.md.
Det som ritas efter blocket ligger framför delen, precis som för allt annat: kit/framfor.py räknar ut vad det är.

**Tidkartan.** När huset har ritats ritas det en gång till, i samma penseldrag men med platta färger som säger
när varje bildpunkt blir klar. Skedena:

    stommen   GRUND, STOMME, TAKSTOL        (bilden <hus>_stomme)
    huset     VAGG, TAK, SKORSTEN, DORR, FARG

Kitets hus vet själva sin ordning. Det som en modul ritar för hand räknas som det sista skedet, en sak i taget.
Vill en modul säga något annat: `with c.skede(TAK, 0.5): ...`.
"""
from __future__ import annotations

import json
import math
import re
from dataclasses import dataclass, field

from kit.packa import packa

GRUND, STOMME, TAKSTOL = 0, 1, 2
VAGG, TAK, SKORSTEN, DORR, FARG = 0, 1, 2, 3, 4

# Det råa huset, i kartans gröna kanal: virke som inte är målat, hål där dörrar och fönster saknas, och slät vägg
# bakom en sak som ställs dit först när huset är färdigt.
TRA, HAL, SLAT = "tra", "hal", "slat"
RA = {TRA: 1, HAL: 85, SLAT: 169}

_FILL = re.compile(r' d="([^"]*)"')
_NUM = re.compile(r"-?\d+(?:\.\d+)?")


def _clamp(t: float) -> float:
    return min(1.0, max(0.0, t))


def stomtal(stage: int, t: float) -> int:
    """Stommens tal i röda kanalen: tre skeden om 80 steg."""
    return 1 + stage * 80 + round(_clamp(t) * 79)


def hustal(stage: int, t: float) -> int:
    """Husets tal i blå kanalen: fem skeden om 50 steg."""
    return 1 + stage * 50 + round(_clamp(t) * 49)


def ratal(kind: str | None, t: float) -> int:
    """Det råa husets tal i gröna kanalen: 1–80 virke, 85–164 hål, 169–248 slät vägg, 0 inget."""
    return 0 if kind is None else RA[kind] + round(_clamp(t) * 79)


@dataclass
class Del:
    """En rörlig del: vad som ritas och hur det rör sig."""
    name: str
    at: tuple[float, float]
    motion: str
    when: str
    extra: dict
    body: list = field(default_factory=list)
    nr: int = 0                   # när den målades (bitar.Drag): det som har högre nummer ligger framför
    bit: object = None            # biten den hör till (kit/bitar.py)
    lapp: object = None           # det av samma bit som ligger framför den (kit/framfor.py)
    bitar: list = field(default_factory=list)   # numren på de andra bitarna som ligger framför den

    def ram(self) -> tuple[float, float, float, float] | None:
        x0, y0, x1, y1 = self.bounds(10**6, 10**6)
        return (x0 + 5, y0 + 5, x1 - 5, y1 - 5)

    def bounds(self, width: int, height: int) -> tuple[int, int, int, int]:
        """Delens ram i husets bild, i hela pixlar vid 1×."""
        xs, ys = [], []
        for item in self.body:
            for d in _FILL.findall(item):
                n = [float(v) for v in _NUM.findall(d)]
                xs += n[0::2]
                ys += n[1::2]
        if not xs:
            return 0, 0, 1, 1
        m = 5
        return max(0, math.floor(min(xs)) - m), max(0, math.floor(min(ys)) - m), min(width, math.ceil(max(xs)) + m), min(height, math.ceil(max(ys)) + m)


class Tidlapp(list):
    """Tar emot penseldragen när tidkartan ritas, och behåller bara formen."""

    def __init__(self, sheet):
        super().__init__()
        self.sheet = sheet
        self.balkar: list[tuple[int, str]] = []
        self.golv: list[str] = []      # stommens golv: jord som syns tills bjälkarna ligger där
        self.saker: list[str] = []     # det som ställs dit när huset är klart
        self.djup = 0

    def append(self, item: str) -> None:
        s = self.sheet
        if item.startswith("<g") and "mix-blend-mode" in item:
            return                                  # skuggor ändrar inte vad som är byggt
        if item.startswith("<g") or item.startswith("</g"):
            self.djup += -1 if item.startswith("</g") else 1
            if not s.frame:
                super().append(item)
                self.saker.append(item)
            return
        if not item.startswith("<path") or 'filter="url(#gl' in item:
            return
        o = re.search(r' opacity="([\d.]+)"', item)
        if o and float(o.group(1)) < 0.5:
            return
        d = _FILL.search(item)
        if not d:
            return
        rule = ' fill-rule="evenodd"' if "evenodd" in item else ""
        if s.frame:
            if self.djup == 0:
                self.balk(s.stomtid(d.group(1)), d.group(1), rule)
            return
        (super().append if s._skede else self.saker.append)(f'<path d="{d.group(1)}" fill="{s.tidfarg(d.group(1))}"{rule}/>')

    def balk(self, tal: int, d: str, rule: str = "") -> None:
        self.balkar.append((tal, f'<path d="{d}" fill="rgb({tal},0,0)"{rule}/>'))


Ram = tuple[int, int, int, int]


def lagg(delar: list[Del], width: int, height: int) -> tuple[tuple[int, int], list[tuple[int, int, Ram]], list[tuple[int, int] | None]]:
    """
    Var delarna ligger i sitt ark: bildens storlek, för varje del läget och ramen i husets bild, och läget för dess lapp.
    Lapparna ligger bredvid delarna, så att delarna ligger likadant vad som än målas framför dem.
    """
    ramar = [d.bounds(width, height) for d in delar]
    (w, h), lagen = packa([(b[2] - b[0], b[3] - b[1]) for b in ramar], 2)
    platser = [(x, y, b) for (x, y), b in zip(lagen, ramar)]
    med = [i for i, d in enumerate(delar) if d.lapp]
    if not med:
        return (w, h), platser, [None] * len(delar)
    (lw, lh), lagen = packa([(delar[i].lapp.bild.width // 2, delar[i].lapp.bild.height // 2) for i in med], 2)
    hoger = (w + 2 + lw) * max(h, lh) <= max(w, lw) * (h + 2 + lh)
    dx, dy = (w + 2, 0) if hoger else (0, h + 2)
    lappar = {i: (x + dx, y + dy) for i, (x, y) in zip(med, lagen)}
    return (max(w, dx + lw), max(h, dy + lh)), platser, [lappar.get(i) for i in range(len(delar))]


def _behovda(defs: list[str], body: list[str]) -> str:
    """Bara de filter och klippytor som delen använder."""
    ids = set(re.findall(r"url\(#(\w+)\)", "".join(body)))
    return "".join(d for d in defs if (m := re.search(r'id="(\w+)"', d)) and m.group(1) in ids)


@dataclass
class Ark:
    """Alla delar i ett hus som en bild (SVG) i husets skala, och lapparna med det som ligger framför dem."""
    svg: str
    lappar: list                  # [(Image i 2×, x, y)]

    def rita(self, zoom: int):
        from kit.bitar import _rit
        ut = _rit(self.svg, zoom)
        for bild, x, y in self.lappar:
            ut.paste(bild if zoom == 2 else bild.resize((bild.width * zoom // 2, bild.height * zoom // 2)), (x * zoom, y * zoom))
        return ut


def ark(c) -> Ark | None:
    if not c.parts:
        return None
    from kit import framfor
    framfor.rakna(c)
    (w, h), platser, lappar = lagg(c.parts, c.width, c.height)
    ut = []
    for i, (p, (x, y, b)) in enumerate(zip(c.parts, platser)):
        ut.append(f'<svg x="{x}" y="{y}" width="{b[2] - b[0]}" height="{b[3] - b[1]}" viewBox="{b[0]} {b[1]} {b[2] - b[0]} {b[3] - b[1]}">'
                  f'<defs>{_behovda(c.defs, p.body)}</defs>{"".join(p.body)}</svg>')
    return Ark(f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}">\n' + "\n".join(ut) + "\n</svg>\n",
               [(p.lapp.bild, *at) for p, at in zip(c.parts, lappar) if at])


def delmatt(c) -> list[dict]:
    """
    Delarnas mått till husmatt.json: läge i arket, i huset och rörelsen. y uppåt från husets nederkant. lapp är det av huset som
    ligger framför delen: rutan i arket och var den sitter. bakom är numren på de bitar av huset som ligger framför den.
    """
    if not c.parts:
        return []
    from kit import framfor
    framfor.rakna(c)
    _, platser, lappar = lagg(c.parts, c.width, c.height)
    ut = []
    for p, (x, y, b), at in zip(c.parts, platser, lappar):
        m = {"namn": p.name, "ror": p.motion, "nar": p.when, "ark": [x, y, b[2] - b[0], b[3] - b[1]],
             "vid": [b[0], c.height - b[1]], "faste": [round(p.at[0], 1), round(c.height - p.at[1], 1)], **p.extra}
        if at:
            m["lapp"] = [*at, p.lapp.bild.width // 2, p.lapp.bild.height // 2, p.lapp.at[0], c.height - p.lapp.at[1]]
        if p.bitar:
            m["bakom"] = p.bitar
        ut.append(m)
    return ut


@dataclass
class Tidkarta:
    """Fyra platta bilder som läggs ihop till en i render.py."""
    hus: str
    saker: str
    stomme: str
    golv: str
    eget: bool = False            # huset är inte byggt av House: det växer nerifrån och upp


def _fritt(a, b, blad) -> tuple | None:
    """Den del av ett fönster (nedre vänstra och övre högra hörnet) som inget öppet portblad står framför. None när inget är kvar."""
    x0, x1 = a[0], b[0]
    for yta in blad:
        # Bladets kanter i höjd med fönstret
        xs = [x for (px, py), (qx, qy) in zip(yta, yta[1:] + yta[:1]) if min(py, qy) <= a[1] and max(py, qy) >= b[1] for x in (px, qx)]
        if not xs or max(xs) <= x0 or min(xs) >= x1:
            continue
        if min(xs) + max(xs) < x0 + x1:
            x0 = max(xs)
        else:
            x1 = min(xs)
    return ((x0, a[1]), (x1, b[1])) if x1 - x0 > 4 else None


def bygghus(c) -> list[dict]:
    """Husens mått till ställningen, stegen och hantlangarna: hörnen i bilden, y uppåt från nederkanten. Fönstren är det som syns av dem."""
    from kit import framfor

    up = lambda p: [round(p[0]), round(c.height - p[1])]  # noqa: E731
    ut = []
    for h in c.houses:
        m = {"form": h.form, "fot": [up(h.P(0, 0, 0)), up(h.P(h.w, 0, 0))], "takfot": [up(h.P(0, 0, h.top(0, 0))), up(h.P(h.w, 0, h.top(h.w, 0)))],
             "bak": up(h.P(h.w, h.d, 0))}
        s = h.slopes()[-1][1]
        m["tak"] = [up(s.at(0, 0)), up(s.at(s.w, 0)), up(s.at(s.w, s.h)), up(s.at(0, s.h))]
        m["nock"] = up(s.at(s.w / 2, s.h))
        if getattr(h, "smoke", None):
            m["skorsten"] = up(h.smoke)
        if not getattr(h, "shadow", True):    # en huv på ett annat tak står inte på marken: dess skugga säger ritkoden (Sheet.kast)
            m["pa_taket"] = 1
        f = h.front()
        fon = [[up(q[0]), up(q[1])] for o in h.openings if type(o).__name__ == "Window" and o.wall == "front"
               and (q := _fritt(f.at(o.u - o.w / 2, o.v), f.at(o.u + o.w / 2, o.v + o.h), c.blad)) and (q := framfor.fri_ruta(c, h, o, *q))]
        if fon:
            m["fonster"] = fon
        ut.append(m)
    return ut


def dumps(v) -> str:
    return json.dumps(v, ensure_ascii=False)
