"""
Arket över stridens egna rörelser (konster.py) och reaktionerna: var och en bild för bild, från vilka håll man vill, i spelets
storlek gånger två. Träffen har en röd punkt, och det som hörs en blå.

    python3 art/people/konstark.py ut.png                                         # alla nya rörelser, från sidan
    python3 art/people/konstark.py ut.png --ror=rafsslag_volt --vyer=alla          # en rörelse från alla fem hållen
    python3 art/people/konstark.py ut.png --figur=t_rafsbrigaden --ror=rafsslag    # en annan figur
    python3 art/people/konstark.py ut.jpg --karta=strid                            # allihop på en sida med skyltar, sju bilder var (docs/stilprov/f39-rorelser.jpg)
    python3 art/people/konstark.py ut.jpg --karta=marker                           # det folket gör när de märker något (f39-marker.jpg)
"""
from __future__ import annotations

import re
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

ART = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(ART))

from PIL import Image, ImageDraw, ImageFont  # noqa: E402

from people import folk  # noqa: E402
from people.docka import satt_ihop  # noqa: E402
from people.vinklar import vrid_varv  # noqa: E402

SKALA = 0.84
VYER = ("sida", "f45", "fram", "b45", "bak")
GRON = "#96a45f"


def _rigg(figur: str):
    if figur in (egen := folk.riggen(figur)).figurer:
        return egen, [egen, folk.RIGG]
    from animals import djur
    return djur.RIGG, [djur.RIGG, folk.RIGG]


def rad(figur: str, ror: str, vy: str, skala: float = SKALA, bredd: int = 0, hojd: int = 0, namn: bool = True, bilder=None):
    """Rörelsen bild för bild i en remsa."""
    rigg, riggar = _rigg(figur)
    f = rigg.figurer[figur]
    r = rigg.rorelser[f.skelett][ror.partition("+")[2] or ror]
    bredd = bredd or round(max(f.hojd * 1.15, f.skugga * 1.5) * skala)
    hojd = hojd or round(f.hojd * 1.75 * skala)
    val = list(bilder or range(r.bilder))
    im = Image.new("RGBA", (bredd * len(val), hojd), GRON)
    d = ImageDraw.Draw(im)
    for i, b in enumerate(val):
        v, spegel = vrid_varv(vy, r.varv[min(b, len(r.varv) - 1)] if r.varv else 0)
        satt_ihop(rigg, figur, v, ror, b, zoom=skala, fot=((i + 0.45) * bredd / skala, (hojd - 14) / skala), bakgrund=im, spegel=spegel, riggar=riggar)
        d.text((i * bredd + 3, hojd - 12), str(b), fill="#5b6434")
        if b == r.slag:
            d.ellipse((i * bredd + 16, hojd - 10, i * bredd + 23, hojd - 3), fill="#c8452f")
        if any(b == t for t, _ in r.tecken):
            d.ellipse((i * bredd + 26, hojd - 10, i * bredd + 33, hojd - 3), fill="#4f77a5")
    if namn:
        d.text((4, 2), f"{figur} {ror} {vy}", fill="#2b2119")
    return im.convert("RGB")


def _jobb(a):
    return rad(*a)


# Det folket gör när de märker något: skylten, vem och vad, ovanpå vilan
MARKER = (
    ("Droppar det?", "s_hantlangare", "vila_fri+regn_kolla_f"), ("Drar upp kragen", "t_hantlangare", "vila_fri+regn_krage_f"),
    ("Håller i mössan", "s_barare", "vila_fri+regn_hatt_f"), ("Kurar i regnet", "t_barare", "vila_fri+regn_duck"),
    ("Skakar av sig", "s_barare_2", "vila_fri+regn_skaka"), ("Rätar på ryggen", "s_hantlangare", "vila_fri+rata_f"),
    ("Nickar åt huset", "t_hantlangare", "vila_fri+nicka"), ("Oj!", "t_kokerska", "vila_fri+oj_f"),
    ("Hajar till", "s_kokerska", "vila_fri+haja"), ("Skakar på huvudet", "t_smed", "vila_fri+skaka_pa_huvudet"),
    ("Mössan i vädret", "s_barare", "seger_mossa_fri"), ("Sneglar åt sidan", "t_barare_2", "vila_fri+snegla_h"),
    ("Slagen: ser sig om", "s_rekryt", "vila_fri+slagen_kolla"), ("Slagen: suckar", "t_rekryt", "vila_fri+slagen_skaka"),
)


def _strid() -> list[tuple[str, str, str]]:
    """Skylten, figuren och rörelsen ur programmet i provscenen, så att de bara står på ett ställe."""
    scen = (ART.parent / "game/Scenes/Stridsprov.Konster.cs").read_text(encoding="utf-8")
    ut = []
    for ror, skylt, enhet, nr, agare in re.findall(r'new\("(\w+)", "([^"]+)", "(\w+)", (\d)(?:, (\d))?', scen):
        namn = {"gasskvadronen": "gas_marten", "cykelkaren": "cyklist"}.get(enhet, enhet) + (f"_{int(nr) + 1}" if nr != "0" else "")
        for figur in (f"{'s' if agare == '1' else 't'}_{namn}", namn, f"s_{namn}"):
            rigg, _ = _rigg(figur)
            if figur in rigg.figurer and ror in rigg.rorelser[rigg.figurer[figur].skelett]:
                ut.append((skylt, figur, ror))
                break
        else:
            print("ingen figur för", ror, enhet)
    return ut


BREDD, HOJD, MJUKT = 546, 128, 3


def _ruta(a) -> Image.Image:
    """En rörelse i sju bilder, färre för det som är brett, med träffen som en av dem. Ritas större och förminskas, så att strecken blir mjuka."""
    skylt, figur, ror = a
    rigg, _ = _rigg(figur)
    f = rigg.figurer[figur]
    r = rigg.rorelser[f.skelett][ror.partition("+")[2] or ror]
    antal = 7 if f.skugga < 60 else 5 if f.skugga < 110 else 3
    val = [round((i + 0.5) * (r.bilder - 1) / antal) for i in range(antal)]
    if r.slag >= 0:
        val[min(range(antal), key=lambda i: abs(val[i] - r.slag))] = r.slag
    smal = BREDD // antal
    skala = min(0.95, 95 / (f.hojd * 1.5), smal * 0.92 / max(f.skugga, 1))
    im = rad(figur, ror, "sida", skala * MJUKT, smal * MJUKT, HOJD * MJUKT, False, val)
    ImageDraw.Draw(im).rectangle((0, HOJD * MJUKT - 14, im.width, HOJD * MJUKT), fill=GRON)
    hel = Image.new("RGB", (BREDD, HOJD), GRON)
    hel.paste(im.resize((smal * antal, HOJD), Image.LANCZOS), (0, 0))
    ImageDraw.Draw(hel).text((6, 1), skylt, fill="#2b2119", font=ImageFont.truetype(str(ART.parent / "game/Ui/typsnitt/Alegreya.ttf"), 17))
    return hel


def karta(ut: str, rader: list[tuple[str, str, str]], spalter: int = 3) -> None:
    with ProcessPoolExecutor(4) as pool:
        rutor = list(pool.map(_ruta, rader))
    hoga = -(-len(rutor) // spalter)
    bild = Image.new("RGB", (spalter * (BREDD + 6) - 6, hoga * (HOJD + 3) - 3), "#6d7a45")
    for i, r in enumerate(rutor):
        bild.paste(r, (i % spalter * (BREDD + 6), i // spalter * (HOJD + 3)))
    bild.save(ut, quality=86)
    print(ut, bild.size)


def main() -> None:
    val = dict(a[2:].split("=", 1) for a in sys.argv[2:] if a.startswith("--") and "=" in a)
    if "karta" in val:
        return karta(sys.argv[1], _strid() if val["karta"] == "strid" else list(MARKER), 3 if val["karta"] == "strid" else 2)
    if "ror" in val:
        vyer = VYER if val.get("vyer") == "alla" else tuple(val.get("vyer", "sida").split(","))
        jobb = [(f, r, vy, float(val.get("skala", SKALA))) for r in val["ror"].split(",") for f in val.get("figur", "s_rafsbrigaden").split(",") for vy in vyer]
    else:
        from people.konster import ark
        jobb = [(f, r, "sida") for f, r in ark(folk.RIGG)]
    with ProcessPoolExecutor(4) as pool:
        rader = list(pool.map(_jobb, jobb))
    bild = Image.new("RGB", (max(r.width for r in rader), sum(r.height for r in rader)), GRON)
    y = 0
    for r in rader:
        bild.paste(r, (0, y))
        y += r.height
    bild.save(sys.argv[1], quality=88)
    print(sys.argv[1], bild.size)


if __name__ == "__main__":
    main()
