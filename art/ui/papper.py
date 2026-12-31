"""
Papperstexturen som pappersshadern multiplicerar över hela skärmen.
Nästan vit, med fibrer och ojämn ton. Går att lägga kant i kant: bruset ritas en bit för stort, och remsan som blir över tonas in i
kanten mitt emot. (stitchTiles ska göra det, men bilden fick ändå en skarv var 512:e bildpunkt, tvärs över hela spelet.)
"""
from __future__ import annotations

SIZE = 512
REMSA = 64  # så bred är övergången


def build() -> dict[str, str]:
    stor = SIZE + REMSA
    svg = f"""<svg xmlns="http://www.w3.org/2000/svg" width="{SIZE}" height="{SIZE}" viewBox="0 0 {SIZE} {SIZE}">
<defs>
  <filter id="fiber" filterUnits="userSpaceOnUse" x="0" y="0" width="{stor}" height="{stor}" color-interpolation-filters="sRGB">
    <feTurbulence type="fractalNoise" baseFrequency="0.5 0.35" numOctaves="4" seed="3" result="fine"/>
    <feColorMatrix in="fine" type="matrix" values="0 0 0 0 0.88  0 0 0 0 0.84  0 0 0 0 0.76  0 0 0 -2.2 1.2" result="fineTone"/>
    <feTurbulence type="fractalNoise" baseFrequency="0.0078125" numOctaves="3" seed="8" result="blot"/>
    <feColorMatrix in="blot" type="matrix" values="0 0 0 0 0.86  0 0 0 0 0.80  0 0 0 0 0.70  0 0 0 -1.4 0.7" result="blotTone"/>
    <feFlood flood-color="#fbf7ee" result="paper"/>
    <feMerge><feMergeNode in="paper"/><feMergeNode in="blotTone"/><feMergeNode in="fineTone"/></feMerge>
  </filter>
  <linearGradient id="v" gradientUnits="userSpaceOnUse" x1="0" y1="0" x2="{REMSA}" y2="0"><stop offset="0" stop-color="#fff"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></linearGradient>
  <linearGradient id="o" gradientUnits="userSpaceOnUse" x1="0" y1="0" x2="0" y2="{REMSA}"><stop offset="0" stop-color="#fff"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></linearGradient>
  <mask id="vanster" maskUnits="userSpaceOnUse" x="0" y="0" width="{SIZE}" height="{stor}"><rect width="{REMSA}" height="{stor}" fill="url(#v)"/></mask>
  <mask id="over" maskUnits="userSpaceOnUse" x="0" y="0" width="{SIZE}" height="{SIZE}"><rect width="{SIZE}" height="{REMSA}" fill="url(#o)"/></mask>
  <rect id="brus" width="{stor}" height="{stor}" filter="url(#fiber)"/>
  <g id="rad"><use href="#brus"/><g mask="url(#vanster)"><use href="#brus" transform="translate(-{SIZE} 0)"/></g></g>
</defs>
<use href="#rad"/>
<g mask="url(#over)"><use href="#rad" transform="translate(0 -{SIZE})"/></g>
</svg>
"""
    return {"papper": svg}
