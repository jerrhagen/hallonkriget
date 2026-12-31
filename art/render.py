"""
Renderar all grafik: kör ritskripten, skriver SVG till art/out/svg/ och PNG i 1× och 2×
till game/art/, där Godot läser dem.

    pip install resvg-py pillow numpy
    python3 art/render.py              # allt
    python3 art/render.py honshus      # bara moduler vars namn innehåller "honshus"

Alla moduler i art/buildings/ kommer med av sig själva. En modul med ONLY_2X = True (allt som ritas
med byggkitet) ger bara 2×-bilden, utan ändelse: game/art/buildings/<id>_<lager>.png. Husen är delade i bitar
(kit/bitar.py), och måtten till spelet skrivs av husmatt.py när ett hus har ritats om.

1× är 128 px per ruta, alltså dubbla skärmstorleken vid normal zoom; 2× är för inzoomning.
Samma skript ger exakt samma bilder varje gång, eftersom all slump styrs av frön.
"""
from __future__ import annotations

import importlib
import io
import json
import os
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

import numpy as np
import resvg_py
from PIL import Image

ART = Path(__file__).resolve().parent
ROOT = ART.parent
OUT_SVG = ART / "out" / "svg"
GAME_ART = ROOT / "game" / "art"

sys.path.insert(0, str(ART))

from kit import bitar, liv  # noqa: E402

# (kategori, modul). Varje modul har build() -> {namn: svg}. Klippdockorna, effekterna och det gömda har i stället bygg(mapp), som
# skriver en atlas och en rigg (se art/people/README.md).
# ZOOMS i modulen säger vilka storlekar som behövs, om det inte är både 1× och 2×.
ASSETS = [
    *(("buildings", f"buildings.{p.stem}") for p in sorted((ART / "buildings").glob("*.py")) if p.stem != "__init__"),
    ("people", "people.folk"),
    ("people", "people.ganget"),
    ("animals", "animals.djur"),
    ("terrain", "terrain.ang"),
    ("terrain", "terrain.ang_ton"),
    ("terrain", "terrain.stig_prov"),
    ("terrain", "terrain.terrang"),
    ("terrain", "terrain.revor"),
    ("terrain", "terrain.hjulspar"),
    ("terrain", "terrain.stigar"),
    ("ui", "ui.papper"),
    ("ui", "ui.radgivare"),
    ("goods", "goods.varor"),
    ("goods", "goods.bars"),
    ("goods", "goods.kommande"),
    ("effects", "effects.rok"),
    ("effekter", "effekter.effekter"),
    ("liv", "liv.bilder"),
    ("liv", "liv.ogonblick"),
    ("vilt", "vilt.vilt"),
    ("gomt", "gomt.figurer"),
    ("gomt", "gomt.bilder"),
    ("gomt", "gomt.mejeribil"),
    ("platser", "platser.platserna"),
    ("ui", "ui.symboler"),
    ("ui", "ui.platstecken"),
    ("ui", "ui.pekare"),
    ("ui", "ui.material"),
    ("ui", "ui.slutscen"),
    ("ui", "ui.skylt"),
    ("ui", "ui.ikon"),
    ("ui", "ui.startbild"),
    ("ui", "ui.kartbord"),
    ("berattelse", "berattelse.bilder"),
    ("berattelse", "berattelse.tidning"),
    ("berattelse", "berattelse.pjaser"),
]

# Rutor läggs dessutom ihop till en atlas per terräng, för Godots TileSet.
ATLASES = {
    "ang": ("terrain", [f"ang_{i}" for i in range(4)]),
    # Kartans terräng: en kolumn per terräng och variant, i ordningen i Terrain.cs.
    "terrang": ("terrain", [f"terr_{t}_{v}" for t in
                            ["glanta", "stenig", "skog", "ang", "myr", "vatten", "skrot", "hallonsnar", "plommon",
                             "landsvag", "aker"] for v in range(2)]),
    # Stigarna: en kolumn per kombination av grannar (1 norr, 2 öster, 4 söder, 8 väster).
    "stigar": ("terrain", [f"stig_{m:02d}" for m in range(16)]),
}

# Rutor som bara behövs i sin atlas, inte som egna bilder.
ATLAS_ONLY = set(ATLASES["terrang"][1]) | set(ATLASES["stigar"][1])

# Bilder som bara behövs i en storlek
ONLY_1X = {"papper", "ang_ton"}


def render(svg: str, zoom: float) -> Image.Image:
    return Image.open(io.BytesIO(bytes(resvg_py.svg_to_bytes(svg_string=svg, zoom=zoom, skip_system_fonts=True)))).convert("RGBA")


def _vidga(kanaler: np.ndarray, steg: int = 2) -> np.ndarray:
    """Bildpunkter utan tid får grannens: bläcket når någon pixel utanför formen."""
    for _ in range(steg):
        tom = ~kanaler.any(axis=-1)
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            granne = np.roll(kanaler, (dy, dx), (0, 1))
            tag = tom & granne.any(axis=-1)
            kanaler[tag] = granne[tag]
            tom &= ~tag
    return kanaler


def _tidkarta(karta) -> Image.Image:
    """
    Husets och stommens tidkartor i en bild: rött är när stommen reses, grönt när det råa huset syns, blått när
    bildpunkten är färdig, och genomskinligt är golvet i stommen, som är bar jord tills bjälken ligger där.
    Ett hus som inte är byggt av House växer nerifrån och upp, i ojämna bitar.
    """
    hus, saker, stomme, golv = (np.array(render(svg, 1)) for svg in (karta.hus, karta.saker, karta.stomme, karta.golv))
    h, w = hus.shape[:2]
    ut = np.zeros((h, w, 4), np.uint8)
    ut[..., :1] = _vidga(np.where(stomme[..., 3:] > 127, stomme[..., :1], 0).astype(np.uint8))
    tid = np.where(hus[..., 3:] > 127, hus[..., 1:3], 0).astype(np.uint8)
    sak = np.where(saker[..., 3:] > 127, saker[..., 1:3], 0).astype(np.uint8)
    if karta.eget:
        tid = np.maximum(tid, sak)
        rows, cols = np.nonzero(tid[..., 1])
        if len(rows):
            top, low = rows.min(), rows.max()
            ojamn = np.random.default_rng(1958).uniform(-0.05, 0.05, w // 7 + 1)[cols // 7]
            t = np.clip((low - rows) / max(1, low - top) * 0.92 + 0.04 + ojamn, 0, 1)
            # Väggskedet och takskedet: allt utom det sista
            tid[rows, cols, 1] = 1 + np.round(t * 99).astype(np.uint8)
    else:
        # En sak framför väggen: slät vägg tills den ställs dit. På taket hör den till taket.
        pa = sak[..., 1] > 0
        vagg = pa & (tid[..., 0] > 0) & (tid[..., 0] < 85)
        rad = (tid[..., 0].astype(int) - 1) % 84
        tid[vagg, 0] = 169 + np.minimum(rad[vagg], 79)
        nytt = pa & ((tid[..., 0] > 0) | (tid[..., 1] == 0))
        # Det som hänger på väggen (verktygen, lappen, hästskon) kommer upp när den målas, det som står framför sist
        for tal in np.unique(sak[pa, 1]):
            har = pa & (sak[..., 1] == tal)
            if (har & vagg).sum() > 0.8 * har.sum():
                nytt &= ~(har & vagg)
        tid[nytt, 1] = sak[nytt, 1]
    ut[..., 1:3] = _vidga(tid)
    ut[..., 3] = np.where(golv[..., 3] > 127, 200, 255)
    return Image.fromarray(ut)


def _job(job) -> Image.Image:
    svg, zoom, out = job
    if isinstance(svg, bitar.TidAtlas):
        img = Image.new("RGBA", svg.storlek, (0, 0, 0, 255))
        for karta, (x, y), (x0, y0, w, h) in svg.delar:
            img.paste(_tidkarta(karta).crop((x0, y0, x0 + w, y0 + h)), (x, y))
        img.save(out, optimize=True)
        return img
    if isinstance(svg, (bitar.Atlas, liv.Ark)):
        img = svg.rita(zoom)
        img.save(out, optimize=True)
        _mipmaps(out)
        return img
    img = render(svg, zoom)
    if out is not None:
        img.save(out, optimize=True)
        _mipmaps(out)
    return img


def _house(module_name: str) -> list[str]:
    """Ritar och renderar alla bilder av ett hus. Med ONLY_2X i 2×, utom marken på tomten: den är mjuk och räcker i 1×."""
    module = importlib.import_module(module_name)
    only_2x = getattr(module, "ONLY_2X", False)
    mapp = GAME_ART / "buildings"
    mapp.mkdir(parents=True, exist_ok=True)
    (OUT_SVG / "buildings").mkdir(parents=True, exist_ok=True)
    pictures = module.build()
    for name, picture in pictures.items():
        if isinstance(picture, str):
            (OUT_SVG / "buildings" / f"{name}.svg").write_text(picture, encoding="utf-8")
        if not only_2x:
            for z in (1, 2):
                _job((picture, z, mapp / f"{name}{'' if z == 1 else '@2x'}.png"))
        else:
            _job((picture, 1 if name.endswith("_mark") else 2, mapp / f"{name}.png"))
    return list(pictures)


def _mipmaps(png: Path) -> None:
    """Godot skapar .import-filen vid första importen; här slås mipmaps på, som inzoomningen behöver."""
    imp = png.with_name(png.name + ".import")
    if "buildings" in png.parts and imp.exists() and not png.with_name(png.stem + "@2x.png").exists():
        text = imp.read_text(encoding="utf-8")
        if "mipmaps/generate=false" in text:
            imp.write_text(text.replace("mipmaps/generate=false", "mipmaps/generate=true"), encoding="utf-8", newline="\n")


def main() -> None:
    only = sys.argv[1:]
    rendered: dict[str, dict[int, Image.Image]] = {}
    keys: list[tuple[str, str, int]] = []
    jobs: list[tuple[str, int, Path | None]] = []
    houses: list[str] = []
    for category, module_name in ASSETS:
        if only and not any(o in module_name for o in only):
            continue
        if category == "buildings":
            houses.append(module_name)
            continue
        module = importlib.import_module(module_name)
        # Symbolerna har en ikon som heter bygg; den som har build() ritas på det vanliga sättet.
        if hasattr(module, "bygg") and not hasattr(module, "build"):
            module.bygg(GAME_ART / category)
            continue
        svgs = module.build()
        (OUT_SVG / category).mkdir(parents=True, exist_ok=True)
        (GAME_ART / category).mkdir(parents=True, exist_ok=True)
        for name, svg in svgs.items():
            if isinstance(svg, str):
                (OUT_SVG / category / f"{name}.svg").write_text(svg, encoding="utf-8")
            zooms = (1,) if name in ONLY_1X else getattr(module, "ZOOMS", (1, 2))
            for z in zooms:
                suffix = "" if z == 1 else f"@{z}x"
                keys.append((category, name, z))
                jobs.append((svg, z, None if name in ATLAS_ONLY else GAME_ART / category / f"{name}{suffix}.png"))
        if hasattr(module, "meta"):
            meta_name = module_name.split(".")[-1]
            (GAME_ART / category / f"{meta_name}.json").write_text(
                json.dumps(module.meta(), indent=2, ensure_ascii=False) + "\n", encoding="utf-8")

    # Bilderna är oberoende av varandra, så de renderas i flera processer. Ett hus tar längst att rita, så varje hus är ett jobb.
    with ProcessPoolExecutor(max(1, min(8, os.cpu_count() or 2, len(jobs) + len(houses) or 1))) as pool:
        for names in pool.map(_house, houses):
            print("\n".join(f"  buildings/{n}" for n in names), flush=True)
        for (category, name, z), img in zip(keys, pool.map(_job, jobs)):
            rendered.setdefault(name, {})[z] = img
            print(f"  {category}/{name} {z}x", flush=True)

    for atlas, (category, names) in ATLASES.items():
        if not all(n in rendered for n in names):
            continue
        for z in (1, 2):
            tiles = [rendered[n][z] for n in names]
            w, h = tiles[0].size
            sheet = Image.new("RGBA", (w * len(tiles), h))
            for i, t in enumerate(tiles):
                sheet.paste(t, (i * w, 0))
            suffix = "" if z == 1 else f"@{z}x"
            sheet.save(GAME_ART / category / f"{atlas}_atlas{suffix}.png", optimize=True)
        print(f"  {category}/{atlas}_atlas")

    if houses:
        import husmatt
        husmatt.write()


if __name__ == "__main__":
    main()
