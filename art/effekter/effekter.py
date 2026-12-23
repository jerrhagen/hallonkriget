"""
Stridens effekter: det som flyger genom luften, det som blir kvar i gräset, tecknen kring folk och djur
(väsandet, skallet, det sura molnet) och flaggorna. Ritas med samma duk och packning som klippdockorna.

    python art/render.py effekter      # game/art/effekter/effekter@2x.png och effekter.json
    python art/effekter/effekter.py    # art/out/effekter.jpg, alla bilder på gräs

Varje bild har origo där den fästs: mitten för det som flyger, foten för det som står. effekter.json är
namn -> [x, y, bredd, höjd, origo x, origo y, skala] i atlasens pixlar; skalan är från bildens mått till världens.
Flera varianter heter namn_0, namn_1 ... Vitt färgas i spelet med spelarens färg.
"""
from __future__ import annotations

import json
import math
import sys
from pathlib import Path

if __name__ == "__main__":
    sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from people.docka import ZOOM, packa, rendera_delar
from people.dockstil import Duk, oval, randigt

TAU = math.tau
NAMN = "effekter"
BILDER: dict[str, tuple] = {}      # namn -> (ritfunktion, skala i världen)


def bild(namn: str, skala: float = 0.5, antal: int = 0):
    """Lägger till en bild, eller flera varianter där funktionen också får variantens nummer."""
    def lagg_till(f):
        if antal == 0:
            BILDER[namn] = (f, skala)
        for i in range(antal):
            BILDER[f"{namn}_{i}"] = (lambda c, i=i: f(c, i), skala)
        return f
    return lagg_till


# ---------------------------------------------------------------------------
# Det som flyger


@bild("ved")
def ved(c: Duk):
    c.form([(-24, -7, 1), (20, -8, 1), (21, 7, 1), (-24, 7, 1)], "#8a6844", 1.7, monster=randigt("#5a4028", 6, 0.9, 0.5))
    c.form([(-22, -1, 1), (19, -2, 1), (20, 6, 1), (-22, 6, 1)], "kluven_ved", 0.8, skugga=0.1)
    c.form(oval(20, 0, 4.4, 7.4), "kluven_ved", 1.4, skugga=0)
    c.strek([(18.6, 0), (21.6, 0.6)], 0.9, "#8a6844")


@bild("kart")
def kart(c: Duk):
    c.form(oval(0, 0, 7.4, 7), "#dfe07a", 1.7, skugga=0.2)
    c.strek([(-1, -5.5), (1, -10)], 1.4)
    c.dot(-2.2, -2, 1.3, "#dfe6a8", 0.9)


@bild("agg")
def agg(c: Duk):
    c.form(oval(0, 0, 6.6, 8.6), "agg", 1.5, skugga=0.2)
    c.strek([(-2.6, -4), (-3.4, -0.5)], 1.6, "#ffffff", 0.9)


@bild("flis", antal=4)
def flis(c: Duk, i: int):
    lang, bred = (15, 11, 18, 9)[i], (4, 5, 3, 4)[i]
    c.form([(-lang, -bred * 0.4, 1), (lang * 0.4, -bred, 1), (lang, 0, 1), (lang * 0.3, bred * 0.7, 1), (-lang * 0.8, bred * 0.6, 1)], ("kluven_ved", "#b08a5c")[i % 2], 1.2, skugga=0.1)


# ---------------------------------------------------------------------------
# Puffar


def _puff(c: Duk, r: float, farg: str, morkt: str, brett: float = 1.0, toppar: int = 6):
    rng = c.rng
    vrid = rng.uniform(0, TAU)
    klot = [(0.0, 0.0, r * 0.66)]
    for i in range(toppar):
        a = vrid + i * TAU / toppar + rng.uniform(-0.25, 0.25)
        klot.append((r * 0.56 * math.cos(a) * brett, r * 0.5 * math.sin(a), r * rng.uniform(0.34, 0.5)))
    kant = []
    for i in range(48):
        a = i * TAU / 48
        dx, dy, langst = math.cos(a), math.sin(a), 0.0
        for x, y, q in klot:
            langs = x * dx + y * dy
            av = q * q - (x * x + y * y - langs * langs)
            if av > 0:
                langst = max(langst, langs + math.sqrt(av))
        kant.append((dx * langst, dy * langst))
    c.yta(kant, farg, 0.6)
    c.glaze([(x * 0.62 + r * 0.14, y * 0.5 + r * 0.24) for x, y in kant], morkt, opacity=0.5, blur=r * 0.09)
    # Bläcket syns bara i några bågar, så att puffen inte blir en ballong
    for start, n in ((2, 12), (19, 9), (34, 8)):
        k = start + rng.randrange(4)
        c.ink([kant[(k + j) % 48] for j in range(n)], width=1.7, opacity=0.6, amp=0.5)


@bild("damm", antal=3)
def damm(c: Duk, i: int):
    """Jord och torrt gräs som yr när något slår ner."""
    _puff(c, 27, "#d8c69c", "#9a8358", 1.25)


@bild("krut", antal=3)
def krut(c: Duk, i: int):
    _puff(c, 36, "#efe9db", "#9d978f", 1.1, 7)


@bild("anga", antal=2)
def anga(c: Duk, i: int):
    """Ångan ur en kaffekopp."""
    s = 1 if i == 0 else -1
    for x, h in ((-6, 19), (4, 26)):
        c.strek([(x, 0), (x + 5 * s, -h * 0.35), (x - 3 * s, -h * 0.7), (x + 2 * s, -h)], 5.2, "#fbf6ea", 0.8)
        c.strek([(x, 0), (x + 5 * s, -h * 0.35), (x - 3 * s, -h * 0.7), (x + 2 * s, -h)], 1.3, opacity=0.55)


# ---------------------------------------------------------------------------
# Arbetet på kartan


def _stran(c: Duk, i: int, farger):
    for k in range(3):
        y, v = (k - 1) * 3.5, (-0.35, 0.1, 0.4)[(k + i) % 3]
        lang = (17, 13, 15)[(k + 2 * i) % 3]
        dx, dy = lang * math.cos(v), lang * math.sin(v)
        c.strek([(-dx, y - dy), (0, y + 1.5), (dx, y + dy)], 2.6, "#5d5a36", 0.7)
        c.strek([(-dx, y - dy), (0, y + 1.5), (dx, y + dy)], 1.9, farger[k % len(farger)], 1.0)


@bild("stra", skala=0.36, antal=3)
def stra(c: Duk, i: int):
    """Gräs som lien har tagit."""
    _stran(c, i, ("#8fa257", "#b3b45f", "#74883f"))


@bild("halm", skala=0.36, antal=3)
def halm(c: Duk, i: int):
    _stran(c, i, ("#dcb75a", "#c79a3c", "#e8cd7c"))


@bild("korn", antal=2)
def korn(c: Duk, i: int):
    c.form(oval(0, 0, 3.4, 2.4, 0.5 * i), "#e3bd5c", 1.0, skugga=0)


@bild("ring")
def ring(c: Duk):
    """En ring på vattnet, sedd snett uppifrån."""
    c.strek([*oval(0, 0, 25, 9.5, n=28), (25, 0)], 2.2, "#f2f6f0", 0.85, spets=False)
    c.strek(oval(0, 0, 13, 4.6, n=24)[3:20], 1.6, "#f2f6f0", 0.7)


# ---------------------------------------------------------------------------
# Tecken: bara bläckstreck på papperston, som när man ritar ljud i en bilderbok


def _tecken(c: Duk, linjer, bredd=2.6):
    for q in linjer:
        c.strek(q, bredd + 3.2, "papper", 0.85)
    for q in linjer:
        c.strek(q, bredd, opacity=0.9)


@bild("vas", antal=2)
def vas(c: Duk, i: int):
    """Gåsens väsande: krusiga streck framåt från näbben."""
    linjer = []
    for v, lang in ((-24, 26), (2, 34), (27, 25)):
        a, s = math.radians(v), 1 if i == 0 else -1
        pts = []
        for k in range(6):
            t, ut = 6 + lang * k / 5, 3.2 * s * (1 if k % 2 else -1) * (0.4 + k / 6)
            pts.append((t * math.cos(a) - ut * math.sin(a), t * math.sin(a) + ut * math.cos(a)))
        linjer.append(pts)
    _tecken(c, linjer, 2.1)


@bild("skall", antal=2)
def skall(c: Duk, i: int):
    """Hundens skall: korta kilar framåt från nosen."""
    _tecken(c, [[(r0 * math.cos(a), r0 * math.sin(a)), (r1 * math.cos(a), r1 * math.sin(a))]
                for a, r0, r1 in ((-0.72, 8, 24 + 5 * i), (-0.1, 10, 31 - 5 * i), (0.52, 8, 23 + 4 * i))], 3.4)


@bild("smack", antal=3)
def smack(c: Duk, i: int):
    """Där räfsan träffar: ett knippe streck."""
    n, linjer = 6 + i % 2, []
    for k in range(n):
        a = k * TAU / n + 0.35 * i + c.rng.uniform(-0.2, 0.2)
        r0, r1 = 7 + c.rng.uniform(-1, 1), (19 if k % 2 else 25) + c.rng.uniform(-3, 3)
        linjer.append([(r0 * math.cos(a), r0 * 0.9 * math.sin(a)), (r1 * math.cos(a), r1 * 0.9 * math.sin(a))])
    _tecken(c, linjer, 3.0)


@bild("moln", antal=2)
def moln(c: Duk, i: int):
    """Det lilla sura molnet över den som snart ger upp. Origo är mitt under det."""
    d = 1.2 * i
    c.form([(-23, -15), (-25, -24 - d), (-15, -30), (-9, -38 + d), (4, -39), (11, -32 - d), (21, -31), (26, -21 + d), (19, -13), (0, -11)], "#878b94", 1.8, skugga=0.4)
    c.strek([(-13, -27), (-6, -31), (0, -27)], 1.2, opacity=0.55)
    c.strek([(5, -23), (11, -26), (17, -22)], 1.2, opacity=0.55)
    for x, y in ((-13, -6), (-1, -4), (11, -6)):
        c.strek([(x, y - 2 + d), (x - 3, y + 5 + d)], 2.0, "#5d6470", 0.9)


@bild("not", antal=2)
def not_(c: Duk, i: int):
    """Den som bär pannkakor gnolar."""
    linjer = [[(4, 0), (4, -20)], [(4, -20), (11, -16), (12, -10)]] if i == 0 else [[(-5, 1), (-5, -18)], [(8, -2), (8, -21)], [(-5, -18), (8, -21)]]
    _tecken(c, linjer, 2.2)
    for x, y in ((0, 0),) if i == 0 else ((-9, 1), (4, -2)):
        c.form(oval(x, y, 4.6, 3.5), "blck", 0.8, skugga=0)


@bild("sover", antal=2)
def sover(c: Duk, i: int):
    s = 7 - 2 * i
    _tecken(c, [[(-s, -s), (s, -s), (-s, s), (s, s)]], 2.2)


@bild("skrack", antal=2)
def skrack(c: Duk, i: int):
    """Den som blir rädd: streck rakt upp från hjässan."""
    _tecken(c, [[(8 * math.sin(a), -8 * math.cos(a)), (r * math.sin(a), -r * math.cos(a))] for a, r in ((-0.75, 21 - 3 * i), (-0.25, 26 + 3 * i), (0.25, 27 - 3 * i), (0.75, 20 + 3 * i))], 2.8)


# ---------------------------------------------------------------------------
# Det som blir kvar i gräset


@bild("skvatt", antal=2)
def skvatt(c: Duk, i: int):
    """Ett ägg som gått i backen."""
    s = 1 - 2 * i
    c.form([(-17 * s, 1), (-9 * s, -6), (2 * s, -5), (12 * s, -8), (19 * s, -1), (12 * s, 5), (1 * s, 4), (-8 * s, 7)], "#f6efdc", 1.1, skugga=0.08)
    c.form(oval(2 * s, -1, 6.4, 4.2), "#e5a92f", 1.2, skugga=0.15)
    c.form([(-15 * s, -9, 1), (-9 * s, -12), (-4 * s, -8, 1), (-7 * s, -6, 1), (-10 * s, -8, 1), (-12 * s, -5, 1)], "agg", 1.1, skugga=0.1)


@bild("vedspill", antal=2)
def vedspill(c: Duk, i: int):
    """Vedträet där det blev liggande, i en grop med flisor."""
    c.glaze(oval(0, 3, 30, 10), "#5d4a30", opacity=0.45, blur=3)
    v = (-0.22, 0.3)[i]

    def p(x, y, *q):
        return (x * math.cos(v) - y * math.sin(v), x * math.sin(v) + y * math.cos(v), *q)
    c.form([p(-22, -7, 1), p(19, -8, 1), p(20, 5, 1), p(-22, 6, 1)], "#8a6844", 1.6, monster=randigt("#5a4028", 6, 0.9, 0.5))
    x, y = p(19, -1)
    c.form(oval(x, y, 4, 6.6, v), "kluven_ved", 1.3, skugga=0)
    for x, y, a in ((-30, 8, 0.5), (28, 9, -0.4), (6, 13, 0.15), (-12, -14, -0.7)):
        dx, dy = 6 * math.cos(a), 6 * math.sin(a)
        c.band([(x - dx, y - dy), (x + dx, y + dy)], 2.4, "kluven_ved", 0.7)


@bild("stenar", antal=2)
def stenar(c: Duk, i: int):
    """Stenar som rasat ur gärdsgården."""
    for x, y, rx, ry in (((-34, 3, 9, 6.4), (-16, 11, 11, 7.5), (22, 9, 8, 5.6), (39, 1, 6, 4.4)), ((-28, 10, 10, 7), (2, 14, 7, 5), (17, 5, 10, 7), (37, 11, 8, 5.6)))[i]:
        c.glaze(oval(x + 3, y + ry * 0.7, rx * 1.15, ry * 0.5), "skugga", opacity=0.4, blur=1.4)
        c.form(oval(x, y, rx, ry, c.rng.uniform(-0.3, 0.3), n=9), ("granit", "#8f8a84")[int(x) % 2], 1.6, skugga=0.35)


@bild("brador", antal=2)
def brador(c: Duk, i: int):
    """Avslagna staketspjälor och stickor."""
    for x, y, lang, a in (((-24, 4, 17, 0.3), (12, 11, 14, -0.45), (32, 2, 8, 0.7)), ((-30, 10, 13, -0.35), (3, 5, 18, 0.12), (30, 12, 10, 0.55)))[i]:
        dx, dy = lang * math.cos(a), lang * math.sin(a) * 0.7
        c.glaze(oval(x + 2, y + 4, lang, 3.4, a * 0.7), "skugga", opacity=0.35, blur=1.4)
        c.band([(x - dx, y - dy), (x + dx, y + dy)], 5.4, ("#a29a8a", "#8f8574")[i], 1.3)
        c.strek([(x - dx * 0.7, y - dy * 0.7), (x + dx * 0.6, y + dy * 0.6)], 0.8, opacity=0.5)
    for x, y in ((-6, 15), (21, -4), (-14, -3)):
        c.band([(x - 4, y), (x + 4, y + 2)], 1.8, "kluven_ved", 0.6)


@bild("falla", 1.0)
def falla(c: Duk):
    """Råttfällan när den har slagit igen, med osten bredvid. Samma mått som den gillrade i terrängens ark."""
    def f(*pts):
        return [(x - 42, y - 34, 1) for x, y in pts]
    c.glaze(oval(3, 5, 30, 7), "skugga", opacity=0.4, blur=2)
    c.form(f((17, 39), (70, 32), (70, 36), (17, 43.5)), "#8a6a44", 1.0, skugga=0)
    c.form(f((10, 24), (62, 18), (70, 32), (17, 39)), "#cfab74", 1.2, skugga=0.1)
    c.strek([(x, y) for x, y, _ in f((16, 30), (64, 24))], 0.6, "#5a4028", 0.5)
    fj = f((32, 29), (33.5, 24.5), (35, 29), (36.5, 24.5), (38, 28.6), (39.5, 24), (41, 28))
    c.strek([(x, y) for x, y, _ in fj], 0.9)
    c.strek([(x, y) for x, y, _ in f((40, 24.5), (62, 20.5), (66, 30), (45, 33.5), (40, 24.5))], 2.6, spets=False)
    c.strek([(x, y) for x, y, _ in f((40, 24.5), (62, 20.5), (66, 30), (45, 33.5), (40, 24.5))], 1.5, "#9aa0a2", 1.0, spets=False)
    c.form([(33, 6, 1), (43, 2, 1), (45, 10, 1), (35, 13, 1)], "#e2b43a", 1.0, skugga=0.15)


# ---------------------------------------------------------------------------
# Flaggor. Torpets är en trekantig vimpel, Storgårdens en tvåtungad fana.


@bild("stang")
def stang(c: Duk):
    c.skaft((0, 2), (0, -150), 4.6, "#c9a36c")
    c.form(oval(0, -154, 5.4, 5.4), "#d9a93a", 1.5, skugga=0.2)


def _vag(i: int, x: float, lang: float) -> float:
    """Dukens våg: växer utåt från stången."""
    return 5.5 * (x / lang) * math.sin(x / lang * 4.6 - i * TAU / 3)


@bild("vimpel_torpet", antal=3)
def vimpel_torpet(c: Duk, i: int):
    """Origo är dukens övre hörn vid stången."""
    ovre = [(x, 13 * x / 66 + _vag(i, x, 66)) for x in range(0, 67, 11)]
    nedre = [(x, 38 - 21 * x / 66 + _vag(i, x, 66)) for x in range(66, -1, -11)]
    c.form([(*ovre[0], 1), *ovre[1:-1], (*ovre[-1], 1), *nedre[1:-1], (*nedre[-1], 1)], "#ffffff", 2.0, skugga=0.12)


@bild("vimpel_storgarden", antal=3)
def vimpel_storgarden(c: Duk, i: int):
    def y(x, bas):
        return bas + _vag(i, x, 64)
    c.form([(0, 0, 1), *((x, y(x, 0)) for x in range(10, 60, 10)), (64, y(64, 1), 1), (47, y(47, 18), 1), (64, y(64, 36), 1),
            *((x, y(x, 37)) for x in range(50, 5, -10)), (0, 37, 1)], "#ffffff", 2.0, skugga=0.12)


@bild("dutt")
def dutt(c: Duk):
    """Färgdutten under en soldat när kartan ses på långt håll."""
    c.yta(oval(0, 0, 50, 25, n=26), "#ffffff", 0.3)
    c.ink(oval(0, 0, 50, 25, n=26), closed=True, width=4.0, opacity=0.75, amp=1.2, jitter=0.5)


# ---------------------------------------------------------------------------


def _rendera():
    return rendera_delar({f"effekt_{n}": (f, 40 if n == "stang" else 110) for n, (f, _) in BILDER.items()})


def bygg(mapp: Path) -> None:
    """Anropas av art/render.py."""
    atlas, plats = packa(_rendera(), 1024)
    mapp.mkdir(parents=True, exist_ok=True)
    atlas.save(mapp / f"{NAMN}@2x.png", optimize=True)
    rader = [f' "{n}": {json.dumps([round(x) for x in plats[f"effekt_{n}"]] + [s])}' for n, (_, s) in BILDER.items()]
    (mapp / f"{NAMN}.json").write_text("{\n" + ",\n".join(rader) + "\n}\n", encoding="utf-8", newline="\n")
    print(f"  {mapp.name}/{NAMN}@2x.png: {len(BILDER)} bilder, {atlas.width}×{atlas.height}")


def ark(ut: Path) -> None:
    from PIL import Image
    alla = _rendera()
    im = Image.new("RGBA", (8 * 220, (len(alla) + 7) // 8 * 220), "#a9b56f")
    for k, (img, px, py) in enumerate(alla.values()):
        s = min(1.0, 200 / max(img.size))
        img = img.resize((max(1, round(img.width * s)), max(1, round(img.height * s))))
        im.alpha_composite(img, (k % 8 * 220 + 110 - img.width // 2, k // 8 * 220 + 110 - img.height // 2))
    im.convert("RGB").save(ut)


if __name__ == "__main__":
    ark(Path(__file__).resolve().parent.parent / "out" / "effekter.jpg")
