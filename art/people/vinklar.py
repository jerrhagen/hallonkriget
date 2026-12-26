"""
De fem hållen en figur ritas från, och hur en punkt runt den hamnar i bild.

Figurens rum är framåt, åt dess högra sida och i höjdled. Fram pekar åt höger i sidovyn, mot oss i `fram` och ifrån oss i
`bak`; `f45` och `b45` är halvvägs. Åt andra hållet speglas bilden. F är figurens högra hand och B den vänstra.
"""
from __future__ import annotations

import math

SNETT = ("f45", "b45")
VINKEL = {"sida": 0, "f45": 45, "fram": 90, "b45": -45, "bak": -90}
C = math.sqrt(0.5)
# Så mycket lägre i bild är det som är närmare: marken ses snett uppifrån, axlarna nästan rakt framifrån.
MARK, KNA, HOFT, AXEL, SAK = 0.55, 0.36, 0.16, 0.14, 0.24
_COS = {vy: round(math.cos(math.radians(v)), 9) for vy, v in VINKEL.items()}
_SIN = {vy: round(math.sin(math.radians(v)), 9) for vy, v in VINKEL.items()}


def bild(vy: str, fram: float, hoger: float, y: float, lut: float = 0.0) -> tuple[float, float]:
    """En punkt i figurens rum (framåt, åt dess högra sida, i höjdled) till bilden."""
    return fram * _COS[vy] - hoger * _SIN[vy], y + (fram * _SIN[vy] + hoger * _COS[vy]) * lut


def runt(vy: str, grader: float, r: float, y: float = 0.0, lut: float = 0.0) -> tuple[float, float]:
    """En punkt r från mitten. 0 är rakt fram, 90 figurens högra sida, 180 nacken."""
    v = math.radians(grader)
    return bild(vy, r * math.cos(v), r * math.sin(v), y, lut)


def bakifran(vy: str) -> bool:
    return vy in ("bak", "b45")


# Åtta håll runt om, medurs i bild från höger, som Klippdocka räknar dem: (vyn, om den är spegelvänd)
RUNT = (("sida", False), ("f45", False), ("fram", False), ("f45", True), ("sida", True), ("b45", True), ("bak", False), ("b45", False))


def vrid_varv(vy: str, attondelar: int) -> tuple[str, bool]:
    """Vyn så många åttondels varv längre fram, för den som snurrar runt (Rorelse.varv)."""
    if vy not in VINKEL:
        return vy, False
    return RUNT[(RUNT.index((vy, False)) + attondelar) % 8]
