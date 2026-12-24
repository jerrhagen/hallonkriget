"""
Kartans terräng. Tre delar som vyn sätter ihop (game/View/GroundView.cs och TerrainProps.cs):

- mark_*: sömlösa akvarelltexturer, en per slags mark, och bruset som formar gränserna (mark.py).
  Jorden ligger i stigar.py.
- ark_trad, ark_smasaker, ark_murar: ark med små bilder på genomskinlig botten (trad.py och lovtrad.py, smasaker.py,
  natur.py och aker.py, murar.py). Var varje bild ligger och var dess fot är står i terrang.json, i 1×-pixlar.

Provark medan man ritar: python art/terrain/prov.py trad ut.png 2 gran
"""
from __future__ import annotations

import sys
from functools import cache
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from terrain import aker, lovtrad, murar, natur, smasaker, trad  # noqa: E402
from terrain.rit import Sheet  # noqa: E402


@cache
def sheets() -> dict[str, Sheet]:
    small = smasaker.sheet()
    small.sprites += aker.sheet().sprites + natur.sheet().sprites
    trees = trad.sheet()
    trees.sprites += lovtrad.sheet().sprites
    return {"ark_trad": trees, "ark_smasaker": small, "ark_murar": murar.sheet()}


def build() -> dict[str, str]:
    """Anropas av art/render.py. Bilderna skrivs av rendera.py, som gör det parallellt."""
    from terrain import rendera
    rendera.main()
    return {}


def meta() -> dict:
    """Skrivs till terrang.json: varje bilds plats i arket och dess fotpunkt."""
    return {name: sheet.meta() for name, sheet in sheets().items()}
