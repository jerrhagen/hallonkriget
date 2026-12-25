"""
Livet i husen: delarna som rör sig och tidkartan som säger i vilken ordning huset byggs.

**Delar.** Det som ska röra sig i spelet ritas i samma modul som huset, på sin plats, men i ett block:

    with c.part("flagga", at=(x, y), motion="vaj", when="alltid"):
        ...

Blocket hamnar i en egen bild i stället för i husets. `at` är fästet: axeln, gångjärnet eller stången.
Spelet (game/View/HouseParts.cs) ritar delen på samma ställe och rör den. `motion` och `when` står i STIL.md.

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
    slot: int = 0                 # var i bitens bild delen skulle ha legat
    bit: object = None            # biten den hör till (kit/bitar.py)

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


def packa(delar: list[Del], width: int, height: int) -> tuple[tuple[int, int], list[tuple[int, int, tuple[int, int, int, int]]]]:
    """Var delarna ligger i husets ark: hyllor uppifrån och ner, den högsta först. Lika varje gång."""
    ramar = [(i, d.bounds(width, height)) for i, d in enumerate(delar)]
    order = sorted(ramar, key=lambda q: (-(q[1][3] - q[1][1]), q[0]))
    full = max(128, *(b[2] - b[0] for _, b in ramar))
    x = y = rad = 0
    ut: dict[int, tuple[int, int, tuple]] = {}
    for i, b in order:
        w, h = b[2] - b[0], b[3] - b[1]
        if x + w > full:
            x, y, rad = 0, y + rad, 0
        ut[i] = (x, y, b)
        x, rad = x + w + 2, max(rad, h + 2)
    return (full, y + rad), [ut[i] for i in range(len(delar))]


def _behovda(defs: list[str], body: list[str]) -> str:
    """Bara de filter och klippytor som delen använder."""
    ids = set(re.findall(r"url\(#(\w+)\)", "".join(body)))
    return "".join(d for d in defs if (m := re.search(r'id="(\w+)"', d)) and m.group(1) in ids)


@dataclass
class Ark:
    """Alla delar i ett hus som en bild (SVG) i husets skala."""
    svg: str


def ark(c) -> Ark | None:
    if not c.parts:
        return None
    (w, h), platser = packa(c.parts, c.width, c.height)
    ut = []
    for i, (p, (x, y, b)) in enumerate(zip(c.parts, platser)):
        ut.append(f'<svg x="{x}" y="{y}" width="{b[2] - b[0]}" height="{b[3] - b[1]}" viewBox="{b[0]} {b[1]} {b[2] - b[0]} {b[3] - b[1]}">'
                  f'<defs>{_behovda(c.defs, p.body)}</defs>{"".join(p.body)}</svg>')
    return Ark(f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}">\n' + "\n".join(ut) + "\n</svg>\n")


def delmatt(c) -> list[dict]:
    """Delarnas mått till husmatt.json: läge i arket, i huset och rörelsen. y uppåt från husets nederkant."""
    if not c.parts:
        return []
    _, platser = packa(c.parts, c.width, c.height)
    ut = []
    for p, (x, y, b) in zip(c.parts, platser):
        ut.append({"namn": p.name, "ror": p.motion, "nar": p.when, "ark": [x, y, b[2] - b[0], b[3] - b[1]],
                   "vid": [b[0], c.height - b[1]], "faste": [round(p.at[0], 1), round(c.height - p.at[1], 1)], **p.extra})
    return ut


@dataclass
class Tidkarta:
    """Fyra platta bilder som läggs ihop till en i render.py."""
    hus: str
    saker: str
    stomme: str
    golv: str
    eget: bool = False            # huset är inte byggt av House: det växer nerifrån och upp


def bygghus(houses, height: int) -> list[dict]:
    """Husens mått till ställningen, stegen och hantlangarna: hörnen i bilden, y uppåt från nederkanten."""
    up = lambda p: [round(p[0]), round(height - p[1])]  # noqa: E731
    ut = []
    for h in houses:
        m = {"form": h.form, "fot": [up(h.P(0, 0, 0)), up(h.P(h.w, 0, 0))], "takfot": [up(h.P(0, 0, h.top(0, 0))), up(h.P(h.w, 0, h.top(h.w, 0)))],
             "bak": up(h.P(h.w, h.d, 0))}
        s = h.slopes()[-1][1]
        m["tak"] = [up(s.at(0, 0)), up(s.at(s.w, 0)), up(s.at(s.w, s.h)), up(s.at(0, s.h))]
        m["nock"] = up(s.at(s.w / 2, s.h))
        if getattr(h, "smoke", None):
            m["skorsten"] = up(h.smoke)
        f = h.front()
        fon = [[up(f.at(o.u - o.w / 2, o.v)), up(f.at(o.u + o.w / 2, o.v + o.h))] for o in h.openings
               if type(o).__name__ == "Window" and o.wall == "front"]
        if fon:
            m["fonster"] = fon
        ut.append(m)
    return ut


def dumps(v) -> str:
    return json.dumps(v, ensure_ascii=False)
