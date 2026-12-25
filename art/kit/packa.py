"""
Lägger rutor så tätt det går i en bild. Husens bitar (bitar.py) och deras rörliga delar (liv.py) ligger så.

Bilderna ligger opackade i grafikminnet, så all luft mellan bitarna kostar lika mycket som det som syns. Varje bredd som kan
löna sig provas, med rutorna i några olika ordningar, och den minsta bilden vinner. Samma rutor ger samma svar varje gång.
"""
from __future__ import annotations

import math

Ruta = tuple[int, int]


def packa(rutor: list[Ruta], luft: int = 4) -> tuple[Ruta, list[Ruta]]:
    """(bildens storlek i jämna fyrtal, var varje ruta har sitt övre vänstra hörn). luft är avståndet mellan två rutor."""
    if not rutor:
        return (4, 4), []
    r = [(w + luft, h + luft) for w, h in rutor]
    yta = sum(w * h for w, h in r)
    nycklar = (lambda i: (-r[i][1], -r[i][0], i), lambda i: (-r[i][0], -r[i][1], i),
               lambda i: (-r[i][0] * r[i][1], i), lambda i: (-max(r[i]), -min(r[i]), i))
    ordningar = sorted({tuple(sorted(range(len(r)), key=k)) for k in nycklar})
    minst = _jamnt(max(w for w, _ in r))
    storst = max(minst, _jamnt(yta / max(h for _, h in r)) + 24)
    bast = None
    for bredd in range(minst, storst + 1, 4):
        for ordning in ordningar:
            for tatt in (False, True):
                svar = _lagg(r, bredd, ordning, tatt, bast[0] if bast else math.inf)
                if svar and bredd * _jamnt(svar[0]) < (bast[0] if bast else math.inf):
                    bast = (bredd * _jamnt(svar[0]), (bredd, _jamnt(svar[0])), svar[1])
    _, matt, lagen = bast
    return matt, [(lagen[i][0] + luft // 2, lagen[i][1] + luft // 2) for i in range(len(r))]


def _jamnt(v: float) -> int:
    return 4 * math.ceil(v / 4)


def _lagg(r: list[Ruta], bredd: int, ordning: tuple[int, ...], tatt: bool, tak: float) -> tuple[int, dict[int, Ruta]] | None:
    """
    Lägger en ruta i taget där bilden växer minst, så högt upp som möjligt eller där rutan passar tätast. fria är alla största
    tomma rutor som finns kvar; de går in i varandra. Ger upp när bilden inte längre kan bli mindre än tak.
    """
    fria = [(0, 0, bredd, 1 << 20)]
    lagen: dict[int, Ruta] = {}
    hog = 0
    for i in ordning:
        w, h = r[i]
        val = [(max(hog, y + h), min(fw - w, fh - h) if tatt else y + h, y, x) for x, y, fw, fh in fria if w <= fw and h <= fh]
        if not val:
            return None
        _, _, y, x = min(val)
        hog = max(hog, y + h)
        if bredd * _jamnt(hog) >= tak:
            return None
        lagen[i] = (x, y)
        kvar = set()
        for fx, fy, fw, fh in fria:
            if x >= fx + fw or x + w <= fx or y >= fy + fh or y + h <= fy:
                kvar.add((fx, fy, fw, fh))
                continue
            if x > fx:
                kvar.add((fx, fy, x - fx, fh))
            if x + w < fx + fw:
                kvar.add((x + w, fy, fx + fw - x - w, fh))
            if y > fy:
                kvar.add((fx, fy, fw, y - fy))
            if y + h < fy + fh:
                kvar.add((fx, y + h, fw, fy + fh - y - h))
        fria = [a for a in sorted(kvar) if not any(b != a and b[0] <= a[0] and b[1] <= a[1] and b[0] + b[2] >= a[0] + a[2] and b[1] + b[3] >= a[1] + a[3] for b in kvar)]
    return hog, lagen
