"""
Muspekarna: handen, spaden, räfsan och kofoten. Alla pekar upp åt vänster, och spetsen är punkten som gäller; den står i
game/Ui/Pointer.cs i samma mått som här (128 rutor). Samma bläck och akvarell som symbolerna, med grövre kontur, för de visas
i 32 punkter ovanpå vad som helst.
"""
from __future__ import annotations

from goods import varor
from goods.pensel import Ikon, ljus, stav

TRA = varor.TRA
JARN = varor.JARN
HUD = "#f0c9a4"


def hand(c: Ikon) -> None:
    # En hand med pekfingret framme och en randig ärm.
    c.form("M84,92 L108,78 L120,104 L95,119 Z", "falurott", 6, skugga=(-5, -5))
    c.streck([(96, 87), (107, 110)], 5, "#f3e6cf", spets=False)
    c.form("M8,8 C14,2 24,4 29,12 L54,50 C60,44 68,45 72,51 C78,46 86,48 89,55 C95,52 103,56 104,64 L108,82 "
           "C108,96 94,106 80,102 C66,100 52,92 42,82 C32,74 28,68 32,62 C36,56 44,58 50,64 L8,22 C4,18 4,12 8,8 Z", HUD, 6, skugga=(-5, -5))
    for a, b in (((55, 52), (62, 64)), ((73, 53), (78, 64)), ((90, 57), (93, 67))):
        c.streck([a, b], 3.6, spets=False)


def spade(c: Ikon) -> None:
    c.form(stav((50, 50), (112, 112), 12), TRA, 5.5, skugga=(-3, -4))
    c.form(stav((100, 122), (122, 100), 13), TRA, 5.5, skugga=(-3, -4))
    c.form("M6,6 C22,2 44,8 62,26 L64,40 L40,64 L26,62 C8,44 2,22 6,6 Z", ljus(JARN, .35), 6, skugga=(-6, -6))
    c.streck([(18, 18), (44, 44)], 3.6, "#5e6166", spets=False)


def rafsa(c: Ikon) -> None:
    c.form(stav((52, 52), (118, 118), 11), TRA, 5.5, skugga=(-3, -4))
    for t in (0, .25, .5, .75, 1):
        x, y = 76 - 52 * t, 24 + 52 * t
        c.form(stav((x, y), (x - 13, y - 13), 10, 6), ljus(TRA, .35), 4.4, skugga=None)
    c.form(stav((84, 18), (18, 84), 16), "#d9b076", 5.5, skugga=(-3, -4))


def kofot(c: Ikon) -> None:
    c.form("M8,30 C2,12 22,0 40,8 C54,14 60,26 66,40 L118,104 L104,120 L50,54 C42,46 36,34 30,32 C26,31 24,36 26,44 L14,46 Z", "falurott", 6, skugga=(-5, -5))
    c.streck([(58, 46), (104, 102)], 4, "#d98a72", spets=False)


PEKARE = {"pekare_hand": hand, "pekare_spade": spade, "pekare_rafsa": rafsa, "pekare_kofot": kofot}

# Spelet räknar om bilden till skärmens punkter.
ZOOMS = (1,)


def build() -> dict[str, str]:
    return {namn: varor.rita(f, 8200 + 13 * i) for i, (namn, f) in enumerate(PEKARE.items())}
