"""
Husets bild i bitar, så att huset kan stå vågrätt i en backe medan allt annat på tomten följer marken.

Ett ark (kit/sheet.py) delar själv upp det som ritas:

    mark   det som ligger på marken: gårdsplanen, skuggorna, mattan i en hage. Spelet lägger det efter backen.
    hus    ett hus med allt som sitter på det. Spelet ställer det vågrätt på en egen grund.
    sak    en sak på gården: en tunna, en vedstapel, ett staket. Den står på marken där den står.

Kitets hus, sakerna i props och stängslen vet själva vad de är. Det som en modul ritar för hand hör till huset när det
hamnar på det, och är annars en sak för sig. Vill modulen säga något annat:

    with c.bit("mark"): ...                       # en ramp, en fläck, spill på marken
    with c.bit("sak", (x0, y), (x1, y)): ...      # något brett som står från x0 till x1
    with c.bit("sak", (x0, y), (x1, y), mot=True): ...   # en trappa: foten på marken, överänden vid huset
    with c.hus("kvarn", fot=[(a, b)]): ...        # allt i blocket är ett hus, med väggens fot från a till b

`python3 art/bitprov.py kvarnen` visar bitarna i var sin färg.

Husen och sakerna packas i en bild per hus (`Atlas`) och marken är en egen bild, som husets alla utseenden och stommen
delar på. Måtten till spelet hamnar i husmatt.json (husmatt.py).
"""
from __future__ import annotations

import io
from itertools import count
from dataclasses import dataclass, field

import numpy as np
from PIL import Image, ImageChops

from kit import liv
from kit.packa import packa

MARK, HUS, SAK = "mark", "hus", "sak"

# En sak som är bredare än så här följer lutningen; en smalare står rak på en punkt.
SMAL = 34
# Runda kärl och annat som ska stå vågrätt hur brett det än är
VAGRATA = {"balja", "jattetunna", "kar", "vat", "cooker", "boulder", "bush", "box_ball", "tractor", "crown", "grindstone", "bench_grinder", "roaster",
           "bicycle", "wheelbarrow", "straw_dummy", "skramma", "chopping_block", "stump", "flagpole", "birdhouse", "trad", "lyktor"}
# Det som växer eller ligger på marken står aldrig på en annan sak, också när något högt råkar skymma det
VAXER = {"weeds", "stone"}


_nr = count()


class Drag(str):
    """Ett penseldrag, och när det målades. Bitarna slås ihop i en annan ordning än de ritades i."""
    nr: int = -1


class Foljd(list):
    """En bits penseldrag i ordning, numrerade när de läggs dit."""

    def append(self, item: str) -> None:
        if not isinstance(item, Drag):
            item = Drag(item)
            item.nr = next(_nr)
        super().append(item)

    def byt(self, nr: int, item: str) -> None:
        """Lägger något annat där drag nummer nr ligger."""
        i = next(i for i, d in enumerate(self) if d.nr == nr)
        self[i] = Drag(item)
        self[i].nr = nr

    def __iadd__(self, items):
        for item in items:
            self.append(item)
        return self


@dataclass(eq=False)
class Bit:
    slag: str | None                                  # None: ritat för hand, avgörs av ordna
    fot: list = field(default_factory=list)           # sak: där den står, från vänster till höger
    body: list = field(default_factory=Foljd)
    tid: float = 0.0                                  # när i det sista skedet saken ställs dit
    namn: str = ""
    hus: list = field(default_factory=list)           # husen i biten
    sten: list = field(default_factory=list)          # hus: väggarnas fot, [(a, b, "fram" eller "sida")]
    mot: bool = False                                 # sak: överkanten följer huset och nederkanten marken, som en trappa upp till en lucka
    steg: list = field(default_factory=list)          # hus: dörrarna och portarna i marknivå, [(framkantens mitt, halva bredden, 1 när det saknas trappsteg)]
    oppen: list = field(default_factory=list)         # hus: hörnen på öppningarna i ett öppet skjul, där framväggen möter marken
    lutar: bool = False                               # hus: står utan grund och följer marken
    fast: bool = False                                # foten är angiven och ska inte räknas om
    krafs: bool = False                               # ställd vid väggen av props.krafs, sist av allt
    vara: tuple | None = None                         # sak: den är en vara (Sheet.vara) och finns bara när varan gör det

    def punkter(self) -> tuple[list[float], list[float]]:
        xs, ys = [], []
        for item in self.body:
            for d in liv._FILL.findall(item):
                n = [float(v) for v in liv._NUM.findall(d)]
                xs += n[0::2]
                ys += n[1::2]
        return xs, ys

    def ram(self) -> tuple[float, float, float, float] | None:
        xs, ys = self.punkter()
        return (min(xs), min(ys), max(xs), max(ys)) if xs else None


@dataclass(eq=False)
class Vara:
    """En vara som är målad på en bit av huset (Sheet.vara): den ligger för sig i arket, och spelet lägger dit den när den finns."""
    vara: str                     # id i data/goods.json
    lager: str                    # "ut", "in" eller "forrad"
    antal: int                    # syns när det finns minst så många
    body: list
    nr: int                       # när den målades: det som har högre nummer på samma bit ligger framför
    bit: Bit


class Losa(list):
    """Tar emot det som ritas utanför alla bitar och samlar det som kommer i följd i en bit för sig."""

    def __init__(self, sheet):
        super().__init__()
        self.sheet = sheet

    def append(self, item: str) -> None:
        s = self.sheet
        s.los().body.append(item)
        if item.startswith("<g") and "</g>" not in item:
            s.djup += 1
        elif item.startswith("</g"):
            s.djup -= 1

    def balk(self, *a) -> None:              # tidkartan (liv.Tidlapp)
        self.sheet.los().body.balk(*a)

    @property
    def golv(self) -> list:
        return self.sheet.los().body.golv


def inne(p, poly) -> bool:
    x, y = p
    ut = False
    for i in range(len(poly)):
        (x0, y0), (x1, y1) = poly[i - 1], poly[i]
        if (y0 > y) != (y1 > y) and x < x0 + (y - y0) / (y1 - y0) * (x1 - x0):
            ut = not ut
    return ut


def ordna(c, som=None) -> list[Bit]:
    """
    Avgör vad det handritade är, och var de breda sakerna står. Ger bitarna i den ordning de ritas, marken först.
    som är samma ark ritat som bild, när c är ritat som tidkarta: då gäller det som avgjordes där.
    """
    if c.val is not None:
        return c.bitar
    alla = c.bitar
    if som is not None:
        c.val = som.val
        assert len(alla) == len(c.val), "tidkartan har andra bitar än bilden"
    else:
        c.val = [_avgor(c, alla, b) for b in alla]
    ut: list[Bit] = []
    for b, (slag, hemma) in zip(alla, c.val):
        if hemma is None:
            b.slag = slag
            ut.append(b)
            continue
        till = alla[hemma]
        for d in (*c.parts, *c.varor):
            if d.bit is b:
                d.bit = till
        if b.vara:                             # hela biten är en vara som sitter på huset
            if not c.karta and b.body:
                c.varor.append(Vara(*b.vara, [str(d) for d in b.body], b.body[0].nr, till))
            continue
        till.body += b.body                    # dragen behåller sina nummer
        if c.karta:
            for lista in ("balkar", "golv", "saker"):
                getattr(till.body, lista).extend(getattr(b.body, lista))
    if not c.karta:
        # Det handritade läggs in där det målades. En grupp ritas alltid färdigt i en bit, så den hålls ihop
        for b in ut:
            b.body.sort(key=lambda drag: drag.nr)
    for b in ut:
        if b.slag != SAK or b.fast or c.karta:
            continue
        r = b.ram() or next((d.ram() for d in c.parts if d.bit is b), None)
        if r is None:
            continue
        y = b.fot[0][1] if b.fot else r[3] - 2
        if r[2] - r[0] > SMAL and b.namn not in VAGRATA:
            b.fot = [(r[0] + 3, y), (r[2] - 3, y)]
        elif not b.fot:
            b.fot = [((r[0] + r[2]) / 2, y)]
    ut.sort(key=lambda b: b.slag != MARK)
    for b in [b for b in ut if b.krafs and b.slag == SAK and not c.karta]:
        # Det som ställdes vid väggen sist står bakom det som redan stod längre fram
        r, y = b.ram(), max(p[1] for p in b.fot)
        for i, q in enumerate(ut[:ut.index(b)]):
            if q.slag == SAK and q.fot and max(p[1] for p in q.fot) > y + 4 and (k := q.ram()) and k[0] < r[2] and k[2] > r[0] and k[1] < r[3] and k[3] > r[1]:
                ut.remove(b)
                ut.insert(i, b)
                break
    c.bitar = ut
    return ut


def _avgor(c, alla: list[Bit], b: Bit) -> tuple[str, int | None]:
    """(slag, vilken bit den går upp i)."""
    if b.slag is not None:
        return b.slag, None
    xs, ys = b.punkter()
    if not xs:
        return SAK, None
    prov = list(zip(xs, ys))[:: max(1, len(xs) // 60)]
    hemma, flest = None, 0.55 * len(prov)
    for i, q in enumerate(alla):
        if q.slag != HUS:
            continue
        n = sum(any(h.omfattar(p, 0, 7) for h in q.hus) for p in prov)
        if n > flest:
            hemma, flest = i, n
    return (SAK, None) if hemma is None else (HUS, hemma)


# --- bilden ----------------------------------------------------------------------


def _rit(svg: str, zoom: float) -> Image.Image:
    import resvg_py
    return Image.open(io.BytesIO(bytes(resvg_py.svg_to_bytes(svg_string=svg, zoom=zoom, skip_system_fonts=True)))).convert("RGBA")


def svg_av(c, body: list[str], ram: tuple[int, int, int, int] | None = None) -> str:
    x, y, w, h = ram or (0, 0, c.width, c.height)
    return (f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="{x} {y} {w} {h}">\n'
            f'<defs>{liv._behovda(c.defs, body)}</defs>\n' + "\n".join(body) + "\n</svg>\n")


def synlig(im: Image.Image, minst: int = 5) -> tuple[int, int, int, int] | None:
    """Den ruta där något syns: (x, y, bredd, höjd)."""
    a = np.array(im)[..., 3] > minst
    rader, kolumner = np.nonzero(a.any(1))[0], np.nonzero(a.any(0))[0]
    if not len(rader):
        return None
    x0, y0 = max(0, kolumner[0] - 1), max(0, rader[0] - 1)
    return int(x0), int(y0), int(min(a.shape[1], kolumner[-1] + 2) - x0), int(min(a.shape[0], rader[-1] + 2) - y0)


@dataclass
class Atlas:
    """Ett hus bitar i en bild: storleken i 1×, och för varje bit SVG:n, var den ligger och vad som står framför den och ska bort (varorna)."""
    storlek: tuple[int, int]
    delar: list[tuple[str, int, int, str | None]]

    def rita(self, zoom: int) -> Image.Image:
        ut = Image.new("RGBA", (self.storlek[0] * zoom, self.storlek[1] * zoom))
        for svg, x, y, framfor in self.delar:
            bild = _rit(svg, zoom)
            if framfor:
                bild.putalpha(ImageChops.multiply(bild.getchannel("A"), ImageChops.invert(_rit(framfor, zoom).getchannel("A"))))
            ut.paste(bild, (x * zoom, y * zoom))
        return ut


@dataclass
class TidAtlas:
    """Tidkartorna för husen i en bild, i 1×: (karta, var den ligger, vilken del av arket den visar)."""
    storlek: tuple[int, int]
    delar: list[tuple[liv.Tidkarta, tuple[int, int], tuple[int, int, int, int]]]


def _uppat(c, p) -> list[float]:
    return [round(p[0], 1), round(c.height - p[1], 1)]


def atlas(c) -> tuple[Atlas, list[dict], list[dict]]:
    """
    Bilden med alla bitar utom marken, måtten på dem, y uppåt från arkets underkant, och varorna som är målade på dem: vilken
    vara, vilken bit den sitter på och var den ligger. Varorna ligger sist i arket, i den ordning de målades.
    """
    from kit import framfor

    bitar = ordna(c)
    varor = sorted((v for v in c.varor if v.bit in bitar), key=lambda v: v.nr)
    ramar = [synlig(_rit(svg_av(c, b.body), 1)) if b.body and b.slag != MARK else None for b in bitar] + [synlig(_rit(svg_av(c, v.body), 1)) for v in varor]
    med = [i for i, r in enumerate(ramar) if r]
    matt, lagen = packa([ramar[i][2:] for i in med])
    plats = dict(zip(med, lagen))
    delar, mått, lappar = [], [], []
    for i, v in enumerate(varor, len(bitar)):
        if i in plats:
            (x, y), r = plats[i], ramar[i]
            efter = framfor._efter(v.bit.body, v.nr)
            delar.append((svg_av(c, v.body, r), x, y, svg_av(c, efter, r) if any("<path" in d for d in efter) else None))
            lappar.append({"bit": bitar.index(v.bit), "vara": [v.vara, v.lager, v.antal], "ark": [x, y, r[2], r[3]], "vid": [r[0], c.height - r[1]]})
    for i, b in enumerate(bitar):
        m: dict = {"slag": b.slag}
        if i in plats:
            (x, y), r = plats[i], ramar[i]
            delar.append((svg_av(c, b.body, r), x, y, None))
            m |= {"ark": [x, y, r[2], r[3]], "vid": [r[0], c.height - r[1]]}
        if b.slag == SAK:
            m["fot"] = [_uppat(c, p) for p in b.fot]
            m["tid"] = round(b.tid, 3)
            if b.mot:
                m["mot"] = 1
            if b.vara:
                m["vara"] = list(b.vara)
        elif b.slag == HUS:
            m["namn"] = b.namn
            m["fot"] = [[*_uppat(c, p), *_uppat(c, q), int(vad == "sida")] for p, q, vad in b.sten]
            if sockel := max((getattr(h, "base", 0) for h in b.hus), default=0):
                m["sockel"] = sockel              # höjden på stenfoten som är målad på huset
            if b.lutar:
                m["lutar"] = 1
            if b.oppen:
                m["oppen"] = [round(f(p[0] for p in b.oppen), 1) for f in (min, max)]   # från vänster till höger
            steg = min(b.steg, key=lambda q: (q[2], abs(q[0][0] - c.door_x)), default=None)
            if steg:
                m["steg"] = [*_uppat(c, steg[0]), round(steg[1], 1)]
        mått.append(m)
    return Atlas(matt, delar), mått, lappar


def marken(c) -> tuple[str, list[int]]:
    """Det som ligger på marken, som en bild för sig, och var den ligger: [x, y uppåt, bredd, höjd]. Alla utseenden delar på den."""
    body = [d for b in ordna(c) if b.slag == MARK for d in b.body]
    r = synlig(_rit(svg_av(c, body), 1))
    return svg_av(c, body, r), [r[0], c.height - r[1], r[2], r[3]]


def vems(c, p, mark: bool = True) -> int:
    """Vilken bit en punkt hör till: huset den sitter på eller saken den står på. -1 är marken."""
    bitar = ordna(c)
    for i in range(len(bitar) - 1, -1, -1):
        b = bitar[i]
        if b.slag == HUS and any(h.omfattar(p, 0, 4) for h in b.hus):
            return i
        if b.slag == SAK and (r := b.ram()) and r[0] - 2 <= p[0] <= r[2] + 2 and r[1] - 6 <= p[1] <= r[3] + 2:
            return i
    if mark:
        return -1
    # Något högt upp: närmaste huset i sidled
    hus = [(min(abs(x - p[0]) for x in (r[0], (r[0] + r[2]) / 2, r[2])), i) for i, b in enumerate(bitar) if b.slag == HUS and (r := b.ram())]
    return min(hus)[1] if hus else -1


def tidkarta(c, klar, stomme) -> tuple[TidAtlas, dict[int, dict]]:
    """
    Tidkartan för vart och ett av husen. c är det färdiga arket, klar och stomme samma ark ritade som tidkartor.
    Svarar bilden och måtten per bit: var kartan ligger och vilken del av arket den visar.
    """
    fram, bak = ([b for b in ark.bitar if b.slag == HUS] for ark in (klar, stomme))
    delar = []
    for b in (b for b in c.bitar if b.slag == HUS):
        k = next((q for q in fram if q.namn == b.namn), None)
        s = next((q for q in bak if q.namn == b.namn), None)
        if k is None:
            continue
        delar.append((c.bitar.index(b), liv.Tidkarta(*klar.tidlager(k), *(stomme.tidlager(s) if s else stomme.tidlager(None)), eget=not klar.houses)))
    ramar = []
    for _, karta in delar:
        bilder = [synlig(_rit(v, 1), 127) for v in (karta.hus, karta.saker, karta.stomme, karta.golv)]
        bilder = [r for r in bilder if r]
        x0, y0 = max(0, min(r[0] for r in bilder) - 2), max(0, min(r[1] for r in bilder) - 2)
        x1, y1 = min(c.width, max(r[0] + r[2] for r in bilder) + 2), min(c.height, max(r[1] + r[3] for r in bilder) + 2)
        ramar.append((x0, y0, x1 - x0, y1 - y0))
    matt, lagen = packa([r[2:] for r in ramar], 2)
    ut = TidAtlas(matt, [(k, p, r) for (_, k), p, r in zip(delar, lagen, ramar)])
    return ut, {i: {"tidark": [*p, r[2], r[3]], "tidvid": [r[0], c.height - r[1]]} for (i, _), p, r in zip(delar, lagen, ramar)}

