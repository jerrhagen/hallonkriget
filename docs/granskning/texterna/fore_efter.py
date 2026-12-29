"""
Ett urval av de omskrivna texterna, före och efter, som Aron kan läsa på telefonen (F47, del tre). En text per sida.
Texterna ligger i en json-fil bredvid: rubrik, ingress och kort med slag, namn, bild, fore och efter.

    python3 docs/granskning/texterna/fore_efter.py boken            # boken.json -> boken.pdf
    python3 docs/granskning/texterna/fore_efter.py boken --png mapp # dessutom varje sida som bild

Samma form och samma krav som stilprov.py.
"""
from __future__ import annotations

import html
import json
import sys

import stilprov


def sidorna(d: dict) -> list[str]:
    ut = [f'<h1>{html.escape(d["rubrik"])}</h1><p class="ingress">{html.escape(d["ingress"])}</p>' + "".join(f"<p>{html.escape(r)}</p>" for r in d["rader"])]
    for i, k in enumerate(d["kort"]):
        ut.append(f'<div class="huvud"><div><div class="slag">{i + 1}. {html.escape(k["slag"])}</div><h2>{html.escape(k["namn"])}</h2></div>{stilprov.bild(k["bild"])}</div>'
                  f'<div class="ruta nu"><div><div class="slag gra">Före</div>{stilprov.text(k["fore"])}</div></div><div class="ruta"><div><div class="slag">Efter</div>{stilprov.text(k["efter"])}</div></div>')
    return ut


if __name__ == "__main__":
    namn = sys.argv[1]
    d = json.loads((stilprov.HAR / f"{namn}.json").read_text(encoding="utf-8"))
    stilprov.STIL += ".ruta { display: block; } .gra { color: var(--gra); } h3:not(:first-child) { margin-top: 2mm; }\n"
    stilprov.tryck(sidorna(d), stilprov.HAR / f"{namn}.pdf", d["rubrik"])
