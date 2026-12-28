"""
Platserna som Algot och Holger slåss om, som bilder och mått till spelet: game/art/platser/, som game/View/Landmark.cs läser.

    python3 art/render.py platser

En modul per plats, med samma id som i data/platser.json. Var och en har en draw() som svarar ett ark ur byggkitet, med några
tillägg som bara platserna har:

    c.fram         var varje husdel sorteras bland folket: bildens y vid dess fot. Golvet på dansbanan ligger bakom alla som står på det.
    c.ihop         True när platsens husdelar är en enda sak och står på samma höjd: banan med sina räcken, tornets ben
    c.stang        där vimpelstången står, i bilden
    c.stang_mark   där den som hissar håller i linan, när stången sitter högt upp
    c.stang_upp    så högt över marken stångens fot är, när den sitter på taket: därifrån faller vimpelns skugga
    c.dack         husdelar som är ett golv i det fria, och hur högt över marken: de tar emot skuggor som marken gör
    c.golv         så högt över marken golvet är där gubben står i tornet

Måtten är i husmatt.py:s format, så att HouseArt läser dem som ett hus.
"""
from __future__ import annotations

import importlib
import json
from pathlib import Path

from PIL import Image

PLATSER = ("kvarndammen", "hallplatsen", "dansbanan", "jakttornet")


def _matt(c, atlas: Image.Image, delar: Image.Image | None, bilden: list[dict]) -> dict:
    from kit import bitar, kast, liv
    upp = lambda p: [round(p[0], 1), round(c.height - p[1], 1)]  # noqa: E731
    m: dict = {"ark": [c.width, c.height], "mark": bitar.marken(c)[1], "bitar": bilden, "fot": round(c.height - max(c.fram.values()))}
    for q in bilden:
        if q["slag"] == "hus":
            q["fram"] = round(c.height - c.fram[q["namn"]], 1)
            if upp_ := getattr(c, "dack", {}).get(q["namn"]):
                q["dack"] = upp_
    if c.ihop:
        m["ihop"] = 1
    if c.parts:
        m["delar"] = [d | {"bit": c.bitar.index(p.bit)} for p, d in zip(c.parts, liv.delmatt(c))]
    if c.kallor:
        m["kallor"] = [[slag, *upp(at), nar, c.bitar.index(b) if b in c.bitar else bitar.vems(c, at)] for slag, at, nar, b, _ in c.kallor]
    if c.houses:
        nr = lambda h: next((k for k, b in enumerate(c.bitar) if any(q is h for q in b.hus)), -1)  # noqa: E731
        m["bygge"] = [d | {"bit": nr(h)} for h, d in zip(c.houses, liv.bygghus(c))]
    m["kast"] = kast.kropparna(c, bilden, atlas, m.get("delar", []), delar)
    m["stang"] = upp(c.stang)
    m["lina"] = upp(getattr(c, "stang_mark", c.stang))
    if stang_upp := getattr(c, "stang_upp", 0):
        m["stang_upp"] = round(stang_upp, 1)
    if golv := getattr(c, "golv", 0):
        m["golv"] = golv
    return m


def bygg(mapp: Path) -> None:
    """Anropas av art/render.py."""
    from kit import bitar, liv
    mapp.mkdir(parents=True, exist_ok=True)
    rader = []
    for namn in PLATSER:
        c = importlib.import_module(f"platser.{namn}").draw()
        ark, bilden, _ = bitar.atlas(c)
        atlas = ark.rita(2)
        atlas.save(mapp / f"{namn}.png", optimize=True)
        delar = d.rita(2) if (d := liv.ark(c)) else None
        if delar:
            delar.save(mapp / f"{namn}_delar.png", optimize=True)
        # Marken i 2× här: vattnet och stenarna i den har bläckstreck, som en gårdsplan inte har
        bitar._rit(bitar.marken(c)[0], 2).save(mapp / f"{namn}_mark.png", optimize=True)
        rader.append(f"  {json.dumps(namn)}: {json.dumps(_matt(c, atlas, delar, bilden))}")
        print(f"  {mapp.name}/{namn}: {atlas.width}×{atlas.height}")
    (mapp / "platser.json").write_text("{\n" + ",\n".join(rader) + "\n}\n", encoding="utf-8", newline="\n")
    from platser import saker, vimpel
    vimpel.bygg(mapp)
    saker.bygg(mapp)
