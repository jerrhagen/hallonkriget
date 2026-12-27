"""
Kampanjens helsidesbilder: en före och en efter varje uppdrag och tre till epilogen.

    python art/render.py berattelse                         # alla, i flera processer
    python art/berattelse/bilder.py gassen_fore             # en eller flera
    SCENZOOM=0.75 python art/berattelse/bilder.py gassen_fore --till /tmp/prov   # litet och fort, någon annanstans

Skriver till game/art/berattelse/<namn>.webp i 1920 × 1080. Scenerna står i scener_*.py, en funktion var, och vad
varje bild berättar står i deras docsträngar.
"""
from __future__ import annotations

import os
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

if __name__ == "__main__":
    sys.path.insert(0, str(Path(__file__).resolve().parents[1]))


def scener() -> dict:
    from berattelse import scener_epilog, scener_host, scener_juli, scener_juni
    return scener_juni.SCENER | scener_juli.SCENER | scener_host.SCENER | scener_epilog.SCENER


def rita(namn: str, mapp: str, **val) -> str:
    """En av scenerna. `val` går till dess funktion: tidningens foto ritas utan den som inte ska vara med."""
    from berattelse.scen import Scen
    s = scener()[namn]
    with Scen(namn, s["fro"], s.get("skugga", (.55, .16, .30))) as sc:
        ljus = s["rita"](sc, **val) or {}
        sc.spara(Path(mapp), **({"ljus": s.get("ljus", "dag")} | ljus))
    return namn


def bygg(mapp: Path, bara: list[str] | None = None) -> None:
    namn = [n for n in scener() if not bara or n in bara]
    with ProcessPoolExecutor(max(1, min(4, os.cpu_count() or 1, len(namn)))) as pool:
        list(pool.map(rita, namn, [str(mapp)] * len(namn)))


if __name__ == "__main__":
    argument = sys.argv[1:]
    till = Path(__file__).resolve().parents[2] / "game" / "art" / "berattelse"
    if "--till" in argument:
        i = argument.index("--till")
        till = Path(argument[i + 1])
        del argument[i:i + 2]
    okanda = [a for a in argument if a not in scener()]
    if okanda:
        raise SystemExit(f"Finns inte: {', '.join(okanda)}. Välj bland {', '.join(scener())}")
    bygg(till, argument)
