"""
Lägren. Samma husbeskrivning ritas i två utföranden: Torpets är falurött, lappat och lite snett,
Storgårdens är vitt och grått, nytt och ordentligt. Skillnaden sitter här, inte i byggnaderna.
"""
from __future__ import annotations

from dataclasses import dataclass


@dataclass(frozen=True)
class Faction:
    id: str
    warp: float          # hur många pixlar huset är skevt
    lean: float          # hur mycket väggarna lutar i sidled per pixel höjd
    sag: float           # hur mycket taknocken hänger, andel av nockens längd
    wear: float          # 0 nymålat, 1 slitet: flagnad färg, trasiga bräder, mossa
    paint: str           # målad vägg i ljuset
    paint_dark: str      # samma vägg i skugga
    paint_light: str     # där solen tar
    blots: tuple[str, ...]   # pigment som flammar i väggfärgen
    raw: str             # omålat trä
    raw_dark: str
    trim: str            # knutar, foder, vindskivor
    door: str            # dörrfärg om byggnaden inte säger annat
    board: float         # bredd på väggbräderna


FACTIONS: dict[str, Faction] = {
    "torpet": Faction(
        id="torpet", warp=3.4, lean=0.030, sag=0.055, wear=1.0,
        paint="falurott", paint_dark="falurott_mork", paint_light="#cf6a4c",
        blots=("#c65a3c", "#8e3423", "#b9583f"),
        raw="gratt_tra", raw_dark="gratt_tra_mork", trim="knutvirke", door="gron_farg", board=9.5),
    "storgarden": Faction(
        id="storgarden", warp=1.1, lean=0.0, sag=0.008, wear=0.12,
        paint="vitt_tra", paint_dark="vitt_tra_skugga", paint_light="#fbf8f0",
        blots=("#d6dad8", "#e8e0cc", "#cfd4d6"),
        raw="#b3ada0", raw_dark="#8b867b", trim="skiffer_ljus", door="gra_farg", board=8.0),
}
