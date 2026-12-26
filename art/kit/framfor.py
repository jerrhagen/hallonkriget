"""
Det som ligger framför en rörlig del.

En del (c.part) ligger i ett eget ark och ritas av spelet ovanpå husets bild. Det som modulen målade efter delen, som taket över
en farstukvist eller bänken framför sågklingan, ska ändå skymma den. Här räknas det ut ur ritordningen, så att ingen modul
behöver säga det:

    lappen   det som är målat efter delen (Drag.nr) på samma bit av huset, där delen rör sig. Den ligger i arket med delarna (_delar), och
             spelet låter delen vara osynlig där lappen täcker den (bakom.gdshaderinc).
    bitarna  de andra bitarna av bilden (kit/bitar.py) som ritas senare och täcker delen: en korvställning, eller hela huset när
             det är en buske bakom det som rör sig. De har redan sin form i husets ark, så här räcker numren.

Skuggor och laseringar räknas inte: de skymmer inget.
"""
from __future__ import annotations

import math
import re
from dataclasses import dataclass

import numpy as np
from PIL import Image

from kit import bitar

Z = 2                  # lappen är i 2×, som arket
RAND = 2               # så många bildpunkter utanför det som delen sveper över
MINST = 60             # en lapp som täcker färre bildpunkter än så här av delen syns inte
TACKT = 0.55           # en rad eller kolumn av ett fönster är skymd när så stor del av den är täckt
GLAPP = 8              # så mycket kan en sak på gården flytta sig mot huset i en backe, i 1×

_KLAR = re.compile(r' opacity="([\d.]+)"')


@dataclass
class Lapp:
    bild: Image.Image
    at: tuple[int, int]                 # övre vänstra hörnet i arket, i 1×


def tacker(item: str) -> bool:
    """Är det färg som täcker, och inte en skugga eller en lasering?"""
    tagg = item[:item.find(">")]
    o = _KLAR.search(tagg) if tagg.startswith("<path") else None
    return "mix-blend-mode" not in tagg and 'filter="url(#gl' not in tagg and not (o and float(o[1]) < 0.5)


def _efter(body: list, nr: int) -> list[str]:
    """Det som målades efter drag nummer nr och täcker det som ligger under. Klippytorna är med vare sig de öppnades före eller efter."""
    klipp = lambda d: d.startswith("</g") or d.startswith("<g") and "</g>" not in d  # noqa: E731
    return [d for d in body if klipp(d) or d.nr > nr and tacker(d)]


def lagen(d) -> list[tuple[float, float, float, float, float, float]]:
    """De lägen som delen rör sig mellan (HousePart.Advance), var och ett som x-axeln, y-axeln och flytten kring fästet."""
    e, still = d.extra, (1, 0, 0, 1, 0, 0)
    vrid = lambda g: (math.cos(math.radians(g)), math.sin(math.radians(g)), -math.sin(math.radians(g)), math.cos(math.radians(g)), 0, 0)  # noqa: E731
    if d.motion == "dorr":
        sida = 1 if e["bredd"] > 0 else -1
        return [(1 - 0.72 * o, 0.24 * o * sida, 0, 1, 0, 0) for o in (0, 0.25, 0.5, 0.75, 1)]
    if d.motion in ("pendel", "gung", "kast"):
        g = e.get("grader", 0)
        return [still, *(vrid(g * k) for k in ((0.5, 1) if d.motion == "gung" else (-1, -0.5, 0.25) if d.motion == "kast" else (-1, -0.5, 0.5, 1)))]
    if d.motion in ("snurr", "vev", "vindsnurr"):
        return [vrid(k * 30) for k in range(12)]
    if d.motion in ("folj", "skjut", "gradda"):
        return [(*vrid(e.get("grader", 0) * k)[:4], e.get("dx", 0) * k, (-7 if d.motion == "gradda" else e.get("dy", 0)) * k) for k in (0, 0.33, 0.67, 1)]
    return [still]


def _vaxt(mask: np.ndarray, n: int) -> np.ndarray:
    """Masken n bildpunkter bredare åt alla håll."""
    ut = mask.copy()
    for _ in range(n):
        v = ut.copy()
        v[1:] |= ut[:-1]
        v[:-1] |= ut[1:]
        v[:, 1:] |= ut[:, :-1]
        v[:, :-1] |= ut[:, 1:]
        ut = v
    return ut


def _golv(mask: np.ndarray, troskel: int) -> int:
    """
    Raden där golvet i farstun börjar, eller tröskeln när det inte finns något golv. Golvet och trappan ligger under dörren när
    den svänger ut, men stolpar som står på golvet gör det inte: därför räknas hur högt det mesta av bredden är täckt.
    """
    hojd = np.cumprod(mask[:troskel][::-1], axis=0).sum(0)
    return troskel - int(np.median(hojd)) - Z


def fri_ruta(c, hus, fonster, a, b) -> tuple | None:
    """
    Den del av ett fönster som syns, när takfoten, en markis eller en balkong ligger framför kanten av det. a är nedre vänstra och b övre
    högra hörnet i bilden. En stege eller en ranka som går framför räknas inte. None när inget är kvar.
    """
    bit = next((q for q in c.bitar if any(h is hus for h in q.hus)), None)
    if bit is None or (nr := c.fonster.get(id(fonster), -1)) < 0:
        return a, b
    x0, y0 = math.floor(a[0]), math.floor(b[1])
    ram = (x0, y0, math.ceil(b[0]) - x0, math.ceil(a[1]) - y0)
    tackt = np.array(bitar._rit(bitar.svg_av(c, _efter(bit.body, nr), ram), Z))[..., 3] > 128
    v, u, h, n = 0, 0, tackt.shape[1], tackt.shape[0]
    while u < n and tackt[u, v:h].mean() > TACKT:
        u += 1
    while n > u and tackt[n - 1, v:h].mean() > TACKT:
        n -= 1
    while v < h and u < n and tackt[u:n, v].mean() > TACKT:
        v += 1
    while h > v and u < n and tackt[u:n, h - 1].mean() > TACKT:
        h -= 1
    if (h - v) < 5 * Z or (n - u) < 5 * Z:
        return None
    if (v, u) == (0, 0) and (h, n) == tackt.shape[::-1]:
        return a, b
    return (x0 + v / Z if v else a[0], y0 + n / Z if n < tackt.shape[0] else a[1]), (x0 + h / Z if h < tackt.shape[1] else b[0], y0 + u / Z if u else b[1])


def svep(c, d) -> tuple[np.ndarray, tuple[int, int, int, int]] | None:
    """Alla bildpunkter som delen någon gång täcker, och rutan i arket som de räknas i (x, y, bredd, höjd i 1×)."""
    x0, y0, x1, y1 = d.bounds(c.width, c.height)
    ax, ay = d.at
    horn = [(ax + a * (x - ax) + p * (y - ay) + tx, ay + b * (x - ax) + q * (y - ay) + ty) for a, b, p, q, tx, ty in lagen(d) for x in (x0, x1) for y in (y0, y1)]
    x0, y0 = max(0, math.floor(min(x0, *(h[0] for h in horn))) - 2), max(0, math.floor(min(y0, *(h[1] for h in horn))) - 2)
    x1, y1 = min(c.width, math.ceil(max(x1, *(h[0] for h in horn))) + 2), min(c.height, math.ceil(max(y1, *(h[1] for h in horn))) + 2)
    ram = (x0, y0, x1 - x0, y1 - y0)
    if ram[2] <= 0 or ram[3] <= 0:
        return None
    bild = bitar._rit(bitar.svg_av(c, d.body, ram), Z)
    fx, fy, ut = (ax - x0) * Z, (ay - y0) * Z, np.zeros((bild.height, bild.width), bool)
    for a, b, p, q, tx, ty in lagen(d):
        # Bildpunkten i läget hämtas ur bilden i vila
        det = a * q - b * p
        ia, ib, ic, id_ = q / det, -p / det, -b / det, a / det
        ox, oy = fx + tx * Z, fy + ty * Z
        lage = bild.transform(bild.size, Image.AFFINE, (ia, ib, fx - ia * ox - ib * oy, ic, id_, fy - ic * ox - id_ * oy), Image.BILINEAR)
        ut |= np.array(lage)[..., 3] > 40
    return ut, ram


def rakna(c) -> None:
    """Ger varje del i arket sin lapp och numren på bitarna framför den. En gång per ark."""
    if getattr(c, "framfor", False):
        return
    c.framfor = True
    alla = bitar.ordna(c)
    ramar = [b.ram() if b.slag != bitar.MARK else None for b in alla]
    for d in c.parts:
        s = svep(c, d)
        if s is None:
            continue
        mask, ram = s
        efter = _efter(d.bit.body, d.nr)
        if any("<path" in i for i in efter):
            bild = np.array(bitar._rit(bitar.svg_av(c, efter, ram), Z))
            if d.motion == "dorr":
                bild[_golv(bild[..., 3] > 128, max(1, round((d.at[1] - ram[1]) * Z))):] = 0
            if (mask & (bild[..., 3] > 128)).sum() >= MINST:
                bild[~_vaxt(mask, RAND)] = 0
                rader, kolumner = np.nonzero(bild[..., 3].any(1))[0], np.nonzero(bild[..., 3].any(0))[0]
                # Hörnen på hela pixlar i 1×
                x0, y0, x1, y1 = kolumner[0] // Z, rader[0] // Z, kolumner[-1] // Z + 1, rader[-1] // Z + 1
                d.lapp = Lapp(Image.fromarray(bild[y0 * Z:y1 * Z, x0 * Z:x1 * Z]), (int(ram[0] + x0), int(ram[1] + y0)))
        for i in range(alla.index(d.bit) + 1, len(alla)):
            r = ramar[i]
            if r is None or r[2] < ram[0] or r[0] > ram[0] + ram[2] or r[3] < ram[1] - GLAPP or r[1] > ram[1] + ram[3] + GLAPP:
                continue
            hog = (ram[0], ram[1] - GLAPP, ram[2], ram[3] + 2 * GLAPP)
            a = np.array(bitar._rit(bitar.svg_av(c, alla[i].body, hog), Z))[..., 3] > 128
            if any((a[dy:dy + mask.shape[0]] & mask).sum() >= MINST for dy in range(0, 2 * GLAPP * Z + 1, 4)):
                d.bitar.append(i)
