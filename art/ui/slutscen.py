"""
Slutscenen: gärdsgården mellan gårdarna, hallonsnåret bakom den, och en av gubbarna som serverar den andre.

    python art/render.py ui.slutscen
    python art/ui/slutscen.py prov.png      # sätter ihop de fem bilderna som spelet gör, för granskning

Skriver till game/art/ui/, allt i 2× (en enhet i gränssnittet är två bildpunkter). Spelet lägger lagren i den här
ordningen (EndPicture i game/Ui/EndScene.cs):

    slutscen_dag.png, slutscen_kvall.png    himlen, gårdarna och snåret, 800 × 400 enheter. Kvällen är förlustens
    slutscen_folk_t.png, _s.png             vinnarens folk på ängen: en ruta per slag, i ordningen "folk" i slutscen.json
    slutscen_<gubbe>_haller.png             den som serverar, stående bakom muren: häller, lyfter termosen, tittar upp
    slutscen_mur.png                        muren, stenarna de sitter på och gräset
    slutscen_kopp.png, slutscen_strale.png  en kopp för varje man som vinnaren har kvar, och kaffet på väg ner i den första
    slutscen_<gubbe>.png                    den som sitter: sex bilder där han dricker, sedan fem med tom kopp
    slutscen_termos.png                     termosen för sig, när ingen serverar
    slutscen_djur.png                       Sixten och Major (sitter, ligger) och fåglarna vid sina fat
    slutscen.json                           måtten och platserna

Gubbarna och folket är klippdockorna ur art/people/ och djuren de ur art/animals/, ritade större än i spelets ark.
"""
from __future__ import annotations

import json
import math
import sys
from contextlib import contextmanager
from pathlib import Path

if __name__ == "__main__":
    sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from PIL import Image

from goods.pensel import Ikon, blanda, ljus, oval
from svglib import Canvas, densify, ellipse_points, smooth_path

W, H = 800, 400
ZOOM = 2
HUS = Path(__file__).resolve().parents[2] / "game" / "art" / "buildings"

MUR = 292            # murens ovansida, där kopparna står
FOT = 352            # där muren möter gräset
SKALA = 1.62         # gubbarna, mot klippdockans egna mått
ALGOT = (182, 262)   # där de sitter
HOLGER = (622, 262)
RUTA = (200, 240)    # en bild i gubbarnas ark, i enheter, med sätet i SATE
SATE = (70, 200)
BILDER = (0, 10, 11, 12, 14, 18)

STARUTA = (260, 320)  # den som serverar, med fötterna i STAFOT
STAFOT = (76, 312)
STAR = {"algot": (238, 338), "holger": (566, 352)}  # var han står, bakom muren

FOLKRUTA = (130, 176)
FOLKFOT = (56, 168)
FOLK = {
    "t": ("rafsbrigaden", "hogaffelgardet", "slangbellepojkarna", "kaffedrangen", "vedkatapulten"),
    "s": ("rafsbrigaden", "hogaffelgardet", "slangbellepojkarna", "kaffedrangen", "flaskkavalleriet", "traktorn"),
}
EGNA = {"vedkatapulten": "t_skytt", "flaskkavalleriet": "s_ryttare", "traktorn": "s_forare"}

DJURRUTA = (170, 130)
DJURFOT = (85, 118)
DJUR = ("sixten_sitter", "sixten_ligger", "major_sitter", "major_ligger", "gas_t", "gas_t_ater", "hona", "hona_ater", "gas_s", "gas_s_ater")


def _bilden(svg: str, zoom: float = ZOOM) -> Image.Image:
    from render import render
    return render(svg, zoom)


def _yta(c: Canvas, pts: list, farg: str, wet: float = .8, grain: float = .8, botten: float = .25) -> None:
    """Akvarell på en botten i samma färg, så att papperet inte lyser i kanterna på stora ytor."""
    c.raw(f'<path d="{smooth_path(densify(pts, True, 9), True)}" fill="{ljus(farg, botten)}"/>')
    c.wash(pts, farg, wet=wet, grain=grain, solid=False, offset=.4)


def _kulle(c: Canvas, y: float, buk: float, farg: str, fas: float, ner: float = H, kontur: float = 0.8) -> None:
    topp = [(x, y - buk * math.sin(x / W * 3.0 + fas) - 3 * math.sin(x / 41 + fas * 3)) for x in range(-20, W + 21, 20)]
    _yta(c, topp + [(W + 20, ner), (-20, ner)], farg)
    if kontur:
        c.ink(topp, width=kontur, opacity=0.55)


def _granar(c: Canvas, y0: float) -> None:
    """Skogsbrynet långt bort: toppar i två toner, tätt."""
    r = c.rng
    for ton, dy, farg in ((0, -7, "#8fa08a"), (1, 0, "#728a6a")):
        x = -14.0
        while x < W + 14:
            h = r.uniform(20, 40)
            b = h * r.uniform(.24, .32)
            y = y0 + dy - 9 * math.sin(x / W * 3.0 + .4)
            pts = [(x - b, y + 8), (x - b * .55, y - h * .35), (x - b * .62, y - h * .33), (x, y - h),
                   (x + b * .6, y - h * .35), (x + b * .5, y - h * .36), (x + b, y + 8)]
            _yta(c, pts, farg, .5, .6, .1)
            if ton:
                c.ink(pts, width=.7, opacity=.5)
            x += b * r.uniform(1.0, 1.7)


def _sten(c: Canvas, cx: float, cy: float, rx: float, ry: float, farg: str, ink: float = 1.5, kant: float = .18) -> None:
    """En fältsten: kantig rundning, ljus ovansida, skugga nertill och ibland mossa."""
    r = c.rng
    n = r.randint(8, 10)
    pts = []
    for i in range(n):
        a = 2 * math.pi * (i + r.uniform(-.25, .25)) / n
        k = 1 + r.uniform(-kant, kant * .5)
        # Fyrkantigare än en oval, så att stenarna går att stapla.
        ca, sa = math.cos(a), math.sin(a)
        p = (abs(ca) ** 3 + abs(sa) ** 3) ** (-1 / 3)
        pts.append((cx + rx * ca * p * k * .94, cy + ry * sa * p * k * .94))
    _yta(c, pts, farg, .6, 1.0)
    under = [(x, y) for x, y in pts if y > cy - ry * .1]
    if len(under) > 2:
        c.glaze([(cx - rx * .8, cy + ry * .25), (cx + rx * .85, cy + ry * .1), (cx + rx * .8, cy + ry * .85), (cx - rx * .7, cy + ry * .9)],
                "skugga", .34, 2.2)
    if r.random() < .3:
        c.wash(ellipse_points(cx - rx * .2, cy - ry * .55, rx * .5, ry * .3), "mossgront", opacity=.6, wet=.8, solid=False)
    c.ink(pts, closed=True, width=ink)
    for _ in range(r.randint(1, 3)):
        x, y = cx + r.uniform(-.5, .4) * rx, cy + r.uniform(-.3, .5) * ry
        c.line((x, y), (x + r.uniform(4, 9), y + r.uniform(-2, 3)), width=.7, opacity=.5)


def _hallon(c: Canvas, x0: float, x1: float, y: float) -> None:
    """Snåret: bågar med blad, och bären som det hela handlar om."""
    r = c.rng
    for _ in range(30):
        x = r.uniform(x0, x1)
        mitt = 1 - abs((x - (x0 + x1) / 2) / ((x1 - x0) / 2)) ** 2
        h = (30 + 52 * mitt) * r.uniform(.7, 1.05)
        lut = r.uniform(-24, 24)
        c.ink([(x, y), (x + lut * .3, y - h * .6), (x + lut, y - h)], width=1.3, color="#7a5a3a", opacity=.9)
    lov = sorted(((r.uniform(x0 - 6, x1 + 6), r.random()) for _ in range(190)), key=lambda p: p[1])
    for x, t in lov:
        mitt = max(0.0, 1 - abs((x - (x0 + x1) / 2) / ((x1 - x0) / 2 + 8)) ** 2)
        by = y - 6 - (18 + 66 * mitt) * r.random()
        s = r.uniform(5, 8.5)
        rot = r.uniform(-.9, .9)
        blad = [(x + dx * math.cos(rot) - dy * math.sin(rot), by + dx * math.sin(rot) + dy * math.cos(rot))
                for dx, dy in ((-s, 0), (-s * .3, -s * .62), (s, -s * .1), (s * .1, s * .62))]
        _yta(c, blad, blanda("mossgront_mork", "#93a356", t), .3, .4, .12)
        c.ink(blad, closed=True, width=.75, opacity=.7)
    for _ in range(46):
        x = r.uniform(x0 + 4, x1 - 4)
        mitt = max(0.0, 1 - abs((x - (x0 + x1) / 2) / ((x1 - x0) / 2)) ** 2)
        by = y - 8 - (14 + 62 * mitt) * r.random()
        # Ett hallon är en liten kägla av kulor.
        c.dot(x, by + .6, 4.0, "#6d1c2b", 1)
        for dx, dy in ((-1.9, -1.5), (.2, -2.2), (2.1, -1.3), (-1.3, .7), (1.2, .8), (0, 2.8)):
            c.dot(x + dx, by + dy, 1.55, "hallon", 1)
        c.dot(x - 1.2, by - 1.9, .7, "#eebcc0", .9)


def _gras(c: Canvas, x: float, y: float, h: float) -> None:
    r = c.rng
    for _ in range(r.randint(4, 7)):
        dx = r.uniform(-6, 6)
        c.ink([(x + dx * .4, y), (x + dx, y - h * .6), (x + dx * 1.8, y - h * r.uniform(.8, 1.1))], width=1.5,
              color=r.choice(["mossgront", "mossgront_mork", "ang_mork"]), opacity=.9)


def _termos(c: Ikon, x: float, y: float) -> None:
    """Rutig plåttermos med mugglocket avskruvat bredvid."""
    c.form([(x - 11, y), (x - 11, y - 50), (x - 7, y - 57), (x + 7, y - 57), (x + 11, y - 50), (x + 11, y)], "#b8402f", 1.7, skugga=(-6, 0))
    for yy in (12, 26, 40):
        c.streck([(x - 10, y - yy), (x + 10, y - yy)], 1.5, "#f1e2bd", spets=False)
    for xx in (-4, 4):
        c.streck([(x + xx, y - 2), (x + xx, y - 49)], 1.1, "#5f2018", spets=False)
    c.form([(x - 6, y - 56), (x - 5, y - 66), (x + 5, y - 66), (x + 6, y - 56)], "#c9a87a", 1.5, skugga=None)
    c.form([(x - 12, y + 1), (x - 12, y - 5), (x + 12, y - 5), (x + 12, y + 1)], "plat", 1.4, skugga=None)


KVALL = {"himmel": ("#a9b9bd", "#e4cfa6", "#f0bd7c"), "moln": "#f7dfb4", "kulle": "#aeae6c", "ang": "#98a758", "dis": "#efcf98"}
DAG = {"himmel": ("#c9d8d3", "#dfe2cf", "#f0dfae"), "moln": "#fbf5e6", "kulle": "#b7bf80", "ang": "ang", "dis": "#efe3c2"}


def bakgrund(ljus_: dict) -> Image.Image:
    """Himlen och gårdarna på håll, ängen och snåret. Husen är spelets egna bilder, förminskade."""
    c = Canvas(W, H, seed=1958, fx=1.5)
    a, b, d = ljus_["himmel"]
    c.raw(f'<defs><linearGradient id="himmel" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{a}"/><stop offset=".55" stop-color="{b}"/>'
          f'<stop offset="1" stop-color="{d}"/></linearGradient></defs><rect width="{W}" height="190" fill="url(#himmel)"/>')
    for x, y, s in ((110, 60, 1.0), (366, 34, 1.3), (560, 74, .9), (724, 40, 1.1)):
        for dx, dy, rx, ry in ((-26, 3, 22, 7), (4, -4, 30, 11), (34, 4, 20, 6)):
            c.wash(ellipse_points(x + dx * s, y + dy * s, rx * s, ry * s), ljus_["moln"], opacity=.8, wet=.9, solid=False)
    _granar(c, 168)
    _kulle(c, 176, 10, ljus_["kulle"], .4)
    bild = _bilden(c.to_svg())

    for namn, x, y, bredd in (("stugan_torpet", 60, 226, 104), ("honshuset_torpet", 2, 236, 52), ("mangardsbyggnaden_storgarden", 664, 226, 128),
                              ("kvarnen_storgarden", 588, 218, 54)):
        hus = Image.open(HUS / f"{namn}.png").convert("RGBA")
        hus = hus.crop(hus.getbbox())
        hus = hus.resize((bredd * ZOOM, round(hus.height * bredd * ZOOM / hus.width)), Image.Resampling.LANCZOS)
        # Luften emellan bleker dem lite.
        dis = Image.new("RGBA", hus.size, ljus_["dis"])
        dis.putalpha(hus.getchannel("A").point(lambda a: int(a * .22)))
        hus.alpha_composite(dis)
        bild.alpha_composite(hus, (x * ZOOM, y * ZOOM - hus.height))

    c = Ikon(77, W, H, fx=.9)
    _kulle(c, 246, 6, ljus_["ang"], 2.4)
    for _ in range(70):
        x, y = c.rng.uniform(0, W), c.rng.uniform(248, 290)
        c.line((x, y), (x + c.rng.uniform(-2, 3), y - c.rng.uniform(4, 9)), width=1, color="ang_mork", opacity=.7)
    _hallon(c, 262, 540, 290)
    bild.alpha_composite(_bilden(c.to_svg()))
    return bild


def muren() -> Image.Image:
    """Muren med stenarna de sitter på, och gräset framför. Det som är ovanför är genomskinligt."""
    c = Ikon(77, W, H, fx=.9)
    c.glaze([(-10, FOT - 6), (W + 10, FOT - 6), (W + 10, FOT + 16), (-10, FOT + 16)], "skugga", .5, 5)
    farger = ["granit", "#b0a89c", "#98938c", "#aaa08f", "#8f9290"]
    r = c.rng
    # Tre skift: det bakre krönet, sedan framsidan uppifrån och ner. Hällarna överst är platta.
    for y, ry, lo, hi in ((MUR - 6, 9, 26, 40), (FOT - 42, 15, 17, 27), (FOT - 15, 17, 19, 31)):
        x = -12.0
        while x < W + 12:
            rx = r.uniform(lo, hi)
            _sten(c, x + rx, y + r.uniform(-1.5, 1.5), rx * 1.05, ry, r.choice(farger))
            x += rx * 1.95
    _yta(c, [(-10, MUR - 7), (W + 10, MUR - 8), (W + 10, MUR + 8), (-10, MUR + 9)], "#c2b9aa", .6)
    topp = [(x, MUR + 9 + 1.6 * math.sin(x / 19)) for x in range(-10, W + 11, 12)]
    c.ink(topp, width=1.5)
    c.ink([(x, MUR - 7 + 1.2 * math.sin(x / 23 + 1)) for x in range(-10, W + 11, 12)], width=1.1, opacity=.7)
    x = 24.0
    while x < W:
        c.ink([(x, MUR - 7), (x + r.uniform(-7, 7), MUR + 9)], width=1.0, opacity=.65)
        x += r.uniform(44, 78)
    # Stenarna de sitter på.
    for (sx, sy), rx in ((ALGOT, 52), (HOLGER, 54)):
        c.glaze(ellipse_points(sx, MUR + 6, rx + 6, 7), "skugga", .4, 3)
        _sten(c, sx, (sy + MUR + 8) / 2 + 2, rx, (MUR + 10 - sy) / 2 + 3, "#a39c91", 1.8, kant=.1)
    # Gräset närmast.
    kant = [(x, FOT + 4 + 4 * math.sin(x / 33)) for x in range(-20, W + 21, 14)]
    _yta(c, kant + [(W + 20, H + 20), (-20, H + 20)], "ang")
    c.wash([(-20, H - 22), (W * .5, H - 14), (W + 20, H - 24), (W + 20, H + 20), (-20, H + 20)], "ang_mork", opacity=.4, wet=1.0, solid=False)
    for i in range(96):
        x = i * W / 96 + r.uniform(-5, 5)
        _gras(c, x, FOT + r.uniform(4, 12), r.uniform(11, 24))
    for i in range(34):
        _gras(c, r.uniform(0, W), r.uniform(372, 398), r.uniform(9, 17))
    for _ in range(26):
        x, y = r.uniform(8, W - 8), r.uniform(366, 394)
        farg, mitt = r.choice([("prastkrage", "smorblomma"), ("prastkrage", "smorblomma"), ("blaklocka", "#5c64a4"), ("klover", "#a9516e")])
        for k in range(5):
            a = k * 1.257 + r.random()
            c.dot(x + 2.7 * math.cos(a), y + 2.3 * math.sin(a), 1.9, farg, 1)
        c.dot(x, y, 1.5, mitt, 1)
    return _bilden(c.to_svg())


# ---- Gubbarna, folket och djuren ----


def _tom_kopp(c) -> None:
    """Koppen utan ånga. Han håller den i foten, så att den syns när den är vänd."""
    c.band([(6, -11), (12, -10), (11, -3), (5, -2)], 1.8, "#f7f1e2", 0.9)
    c.form([(-7, -15, 1), (7, -15, 1), (5.6, 0), (-5.6, 0)], "#f7f1e2", 1.4)
    c.form(oval(0, -15, 7, 2.2), "#8d8678", 1.1, skugga=0)
    c.strek([(-6, -10.4), (6, -10.4)], 1.8, "emalj_bla", spets=False)


TERMOS_NER, TERMOS_UPP = 14, -24   # från greppet, i dockans mått


def _handtermos(c) -> None:
    """Den rutiga termosen, med greppet mitt på."""
    from people.dockstil import rutigt
    c.form([(-7, -14), (-4.4, -20), (4.4, -20), (7, -14), (7, TERMOS_NER, 1), (-7, TERMOS_NER, 1)], "#b8402f", 1.5, monster=rutigt("#f1e2bd", 8, 1.6))
    c.form([(-3.6, -19, 1), (-3.2, TERMOS_UPP, 1), (3.2, TERMOS_UPP, 1), (3.6, -19, 1)], "plat", 1.2, skugga=.1)


def _tom(p, t: float) -> None:
    """Sitter med tom kopp: tittar ner i den, vänder den, och tittar upp igen."""
    from people.rorelser import _sitt, na_rel, nyckla, rikta
    _sitt(p)
    ner = nyckla(t, (0, 0.0), (.25, 1.0), (.75, 1.0), (1, 0.0))
    vand = nyckla(t, (.25, 0.0), (.5, 1.0), (.75, 1.0), (1, 0.0))
    p.vrid("kropp", 1 + 3 * ner)
    p.vrid("huvud", 2 + 11 * ner)
    na_rel(p, "F", .74 + .16 * vand, .34 - .24 * vand)
    rikta(p, 6 + 144 * vand)
    na_rel(p, "B", .46, .62)


def _haller(p, t: float) -> None:
    """Står och häller, med andra handen under termosen. Sedan lyfter han den och tittar upp."""
    from people.rorelser import langs, na, na_rel, rikta, sta
    sta(p, 8, 2)
    p.vrid("kropp", 9 - 5 * t)
    p.vrid("huvud", 9 - 14 * t)
    na_rel(p, "F", .74, .16 - .06 * t)
    rikta(p, 116 - 62 * t)
    na(p, "B", *langs(p, 9))


def _sitter(p, t: float) -> None:
    """Katten sitter: bakdelen i marken, frambenen raka och svansen runt."""
    p.lagg("kropp", -34, 0, 6)
    for k in ("ben1", "ben2"):
        p.vrid(k, 34)
    for k in ("ben3", "ben4"):
        p.vrid(k, -38)
        p.vrid(k + "u", 72)
        p.skala(k + "u", 1, .6)
    p.vrid("huvud", 32)
    p.vrid("svans", -36)


def _ligger(p, t: float) -> None:
    """Ligger platt med hakan mot tassarna."""
    ner = 13 if p.sk.namn == "sixten" else 17
    p.lagg("kropp", 0, 0, ner)
    for k, v in (("ben1", -70), ("ben2", -64), ("ben3", -58), ("ben4", -52)):
        p.vrid(k, v)
        p.vrid(k + "u", -20 if k in ("ben1", "ben2") else -34)
    p.vrid("huvud", 14)
    p.lagg("huvud", 0, 3, 9 if p.sk.namn == "sixten" else 13)
    p.vrid("svans", -52 if p.sk.namn == "sixten" else -28)
    # Hundens skallstreck hör till skällandet, inte till den som ligger.
    if "skall" in p.v:
        p.skala("skall", 0.01, 0.01)


@contextmanager
def _utklippt(rigg, delar: dict, rorelser: dict):
    """Delarna ritas om i dubbel storlek mot spelets ark, utan skugga, och med slutscenens egna rörelser."""
    from people import docka
    zoom, enstaka, egna, bilder = docka.ZOOM, rigg._enstaka, dict(rigg.delar), rigg.bilder
    docka.ZOOM, rigg._enstaka, rigg.bilder = 4, {"skugga": (Image.new("RGBA", (1, 1)), 0, 0)}, None
    for namn, rita in delar.items():
        rigg.del_(namn, rita, 100)
    for skelett, nya in rorelser.items():
        rigg.rorelser[skelett] |= nya
    try:
        yield
    finally:
        docka.ZOOM, rigg._enstaka, rigg.bilder = zoom, enstaka, bilder
        rigg.delar = egna
        for skelett, nya in rorelser.items():
            for namn in nya:
                del rigg.rorelser[skelett][namn]


def _ark(rigg, rutor: list[tuple], ruta: tuple, fot: tuple, skala: float) -> Image.Image:
    """rutor: (figur, rörelse, bild, spegelvänd). Fötterna eller sätet hamnar i fot, speglat i en spegelvänd ruta."""
    from people import docka
    ark = Image.new("RGBA", (ruta[0] * ZOOM * len(rutor), ruta[1] * ZOOM))
    for i, (figur, rorelse, bild, spegel) in enumerate(rutor):
        r = Image.new("RGBA", (ruta[0] * ZOOM, ruta[1] * ZOOM))
        x = ruta[0] - fot[0] if spegel else fot[0]
        docka.satt_ihop(rigg, figur, "sida", rorelse, bild, zoom=skala * ZOOM, fot=(x / skala, fot[1] / skala), spegel=spegel, bakgrund=r)
        ark.paste(r, (i * r.width, 0))
    return ark


def _rorelser():
    from people.docka import Rorelse
    return {"slut_tom": Rorelse(_tom, 5, om=False, verktyg="kopp_tom", vyer=("sida",)), "slut_haller": Rorelse(_haller, 3, om=False, verktyg="handtermos", vyer=("sida",))}


def gubbarna() -> tuple[dict[str, Image.Image], dict[str, list[float]]]:
    """Arken för båda, och var termosens pip är när de häller, räknat från fötterna."""
    from people import folk
    ark, pip = {}, {}
    with _utklippt(folk.RIGG, {"kopp_tom": _tom_kopp, "handtermos": _handtermos}, {"algot": _rorelser(), "holger": _rorelser()}):
        for namn, figur, spegel in (("algot", "t_gubben", False), ("holger", "s_gubben", True)):
            sitter = [(figur, "fika", b, spegel) for b in BILDER] + [(figur, "slut_tom", b, spegel) for b in range(5)]
            ark[namn] = _ark(folk.RIGG, sitter, RUTA, SATE, SKALA)
            ark[namn + "_haller"] = _ark(folk.RIGG, [(figur, "slut_haller", b, spegel) for b in range(3)], STARUTA, STAFOT, SKALA)
            f = folk.RIGG.figurer[figur]
            x, y = folk.RIGG.poser(f.skelett, "slut_haller", "sida")[0].punkt("verktyg", 1, TERMOS_UPP * f.delar["sida"]["verktyg"][1])
            pip[namn] = [round(x * SKALA * (-1 if spegel else 1), 1), round(y * SKALA, 1)]
    return ark, pip


def folket(lager: str) -> Image.Image:
    from people import folk
    rutor = []
    for i, enhet in enumerate(FOLK[lager]):
        figur = EGNA.get(enhet, f"{lager}_{enhet}")
        rutor.append((figur, "vila_" + folk.RIGG.figurer[figur].hall, i * 5 % 24, lager == "s"))
    with _utklippt(folk.RIGG, {}, {}):
        return _ark(folk.RIGG, rutor, FOLKRUTA, FOLKFOT, .95)


def djuren() -> Image.Image:
    from animals import djur
    from people.docka import Rorelse
    egna = {"slut_sitter": Rorelse(_sitter, 1, vyer=("sida",)), "slut_ligger": Rorelse(_ligger, 1, vyer=("sida",))}
    with _utklippt(djur.RIGG, {}, {"sixten": egna, "hund": egna}):
        stora = _ark(djur.RIGG, [("sixten", "slut_sitter", 0, False), ("sixten", "slut_ligger", 0, False), ("major", "sitta", 0, True), ("major", "slut_ligger", 0, True)],
                     DJURRUTA, DJURFOT, 1.15)
        faglar = _ark(djur.RIGG, [("gas_marten", "vila", 0, False), ("gas_marten_3", "ata", 10, False), ("honschocktruppen", "vila", 0, False), ("honschocktruppen", "ata", 8, False),
                                   ("gas_parad", "vila", 0, False), ("gas_parad", "ata", 10, False)],
                      DJURRUTA, DJURFOT, .85)
    ark = Image.new("RGBA", (stora.width + faglar.width, stora.height))
    ark.paste(stora, (0, 0))
    ark.paste(faglar, (stora.width, 0))
    fat = _bilden(_fat())
    for i in range(4, len(DJUR)):
        # Fatet står framför näbben.
        x = DJURFOT[0] + (27 if i in (6, 7) else 34)
        ark.alpha_composite(fat, ((i * DJURRUTA[0] + x - 15) * ZOOM, (DJURFOT[1] - 7) * ZOOM))
    return ark


def _fat() -> str:
    c = Ikon(6, 30, 12, fx=.4)
    c.form(oval(15, 7, 13, 4), "#f7f1e2", 1.3, skugga=None)
    c.form(oval(15, 6.4, 8.5, 2.2), "#d9b277", 1.0, skugga=None)
    return c.to_svg()


def _stralen() -> str:
    """Kaffet, 8 × 40 enheter. Spelet drar ut det så långt det behövs."""
    c = Ikon(7, 8, 40, fx=.3)
    c.streck([(4, 0), (3.6, 20), (4, 40)], 4.2, spets=False)
    c.streck([(4, 0), (3.6, 20), (4, 40)], 2.2, "#7a4a2a", spets=False)
    return c.to_svg()


def _termosbild() -> str:
    c = Ikon(8, 40, 80, fx=.9)
    _termos(c, 20, 76)
    return c.to_svg()


def _kopp() -> str:
    """En emaljkopp med blå kant, 22 × 22 enheter med foten i (10, 20)."""
    c = Ikon(5, 22, 22, fx=.5)
    c.streck("M14,10 C21,8 21,17 13,16", 2.6, spets=False)
    c.streck("M14,10 C20,9 20,16 13,16", 1.0, "#f7f1e2", spets=False)
    c.form("M3,8 L16,8 L14.4,20 L5,20 Z", "#f7f1e2", 1.4, skugga=(-3, 0))
    c.form(oval(9.5, 8, 6.5, 2.1), "#6b4429", 1.1, skugga=None)
    c.streck([(4.4, 11.4), (14.8, 11.4)], 1.5, "emalj_bla", spets=False)
    return c.to_svg()


def platser(x0: float) -> list[list[float]]:
    """
    Kopparna när Holger serverar, som står till höger: först den han häller i, sedan raden bort mot den andre och
    raden bakom. Fler än så får stå i gräset framför muren. När Algot serverar speglas platserna.
    """
    ut = [[round(x0 - 21 * i, 1), MUR + 6] for i in range(11)]
    ut += [[round(x0 - 10 - 21 * i, 1), MUR - 3] for i in range(11)]
    return ut + [[round(x0 + 40 - 21 * i, 1), FOT + 20 + (i % 2) * 3] for i in range(26)]


def folkplatser() -> list[list[float]]:
    """Vinnarens folk på ängen när Algot har vunnit, de främsta först. Speglas för Holger."""
    return [[116, 286], [270, 284], [66, 288], [18, 286], [316, 280], [92, 268], [42, 268], [294, 262], [140, 264], [242, 264], [346, 262], [2, 266]]


def fagelplatser() -> list[list[float]]:
    """Fåglarna i gräset, från vinnarens sida och inåt. Speglas för Holger."""
    return [[40 + 62 * i + (18 if rad else 0), 378 + 16 * rad] for rad in (0, 1) for i in range(12)]


def bygg(mapp: Path) -> None:
    mapp.mkdir(parents=True, exist_ok=True)
    bakgrund(DAG).convert("RGB").save(mapp / "slutscen_dag.png", optimize=True)
    bakgrund(KVALL).convert("RGB").save(mapp / "slutscen_kvall.png", optimize=True)
    muren().save(mapp / "slutscen_mur.png", optimize=True)
    ark, pip = gubbarna()
    for namn, bild in ark.items():
        bild.save(mapp / f"slutscen_{namn}.png", optimize=True)
    for lager in FOLK:
        folket(lager).save(mapp / f"slutscen_folk_{lager}.png", optimize=True)
    djuren().save(mapp / "slutscen_djur.png", optimize=True)
    for namn, svg in (("kopp", _kopp()), ("strale", _stralen()), ("termos", _termosbild())):
        _bilden(svg).save(mapp / f"slutscen_{namn}.png", optimize=True)
    data = {"storlek": [W, H], "ruta": list(RUTA), "algot": [ALGOT[0] - SATE[0], ALGOT[1] - SATE[1]], "holger": [HOLGER[0] - (RUTA[0] - SATE[0]), HOLGER[1] - SATE[1]],
            "staruta": list(STARUTA), "algot_haller": [STAR["algot"][0] - STAFOT[0], STAR["algot"][1] - STAFOT[1]],
            "holger_haller": [STAR["holger"][0] - (STARUTA[0] - STAFOT[0]), STAR["holger"][1] - STAFOT[1]],
            "pip": {g: [round(STAR[g][0] + pip[g][0], 1), round(STAR[g][1] + pip[g][1], 1)] for g in pip},
            "folkruta": list(FOLKRUTA), "folkfot": list(FOLKFOT), "folk": {k: list(v) for k, v in FOLK.items()}, "folkplatser": folkplatser(),
            "djurruta": list(DJURRUTA), "djurfot": list(DJURFOT), "djur": list(DJUR), "fagelplatser": fagelplatser(),
            "koppar": platser(round(STAR["holger"][0] + pip["holger"][0], 1))}
    (mapp / "slutscen.json").write_text(json.dumps(data) + "\n", encoding="utf-8", newline="\n")
    print("  ui/slutscen")


# ---- Förhandsvisningen ----


def satt_ihop(mapp: Path, vinnare: str, vann: bool, man: int, faglar: int, ute: bool = False) -> Image.Image:
    """Samma sak som EndPicture i spelet. vann: det är vinnaren som tittar."""
    d = json.loads((mapp / "slutscen.json").read_text(encoding="utf-8"))

    def las(namn: str) -> Image.Image:
        return Image.open(mapp / f"slutscen_{namn}.png").convert("RGBA")

    forlorare = "holger" if vinnare == "algot" else "algot"
    serverar, sitter = (forlorare, vinnare) if vann else (vinnare, forlorare)
    bild = las("dag" if vann else "kvall")
    spegel = vinnare == "holger"

    def ruta(ark: Image.Image, i: int, matt: list, at: tuple, vand: bool = False) -> None:
        b = ark.crop((round(i * matt[0] * ZOOM), 0, round((i + 1) * matt[0] * ZOOM), ark.height))
        if vand:
            b = b.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        x, y = round(at[0] * ZOOM), round(at[1] * ZOOM)
        yta = Image.new("RGBA", bild.size)
        yta.paste(b, (x, y))
        bild.alpha_composite(yta)

    if vann:
        lag = "t" if vinnare == "algot" else "s"
        folk = las("folk_" + lag)
        platser_ = sorted(d["folkplatser"][:man], key=lambda p: p[1])
        for i, (x, y) in enumerate(platser_):
            fx = d["folkruta"][0] - d["folkfot"][0] if spegel else d["folkfot"][0]
            ruta(folk, i * 2 % len(FOLK[lag]), d["folkruta"], ((W - x if spegel else x) - fx, y - d["folkfot"][1]))
    if not ute:
        ruta(las(serverar + "_haller"), 0, d["staruta"], d[serverar + "_haller"])
    bild.alpha_composite(las("mur"))
    kopp = las("kopp")
    vand = serverar == "algot"
    if not ute:
        for x, y in sorted(d["koppar"][:max(1, man)], key=lambda p: p[1]):
            bild.alpha_composite(kopp, (round(((W - x if vand else x) - 10) * ZOOM), round((y - 20) * ZOOM)))
        px, py = d["pip"][serverar]
        s = las("strale").resize((8 * ZOOM, round((MUR - 7 - py) * ZOOM)))
        bild.alpha_composite(s, (round((px - 4) * ZOOM), round(py * ZOOM)))
    else:
        bild.alpha_composite(las("termos"), ((394 - 20) * ZOOM, (MUR + 2 - 76) * ZOOM))
    ruta(las(sitter), 0 if vann else 8, d["ruta"], d[sitter])
    djur = las("djur")
    fx, fy = d["djurfot"]
    vinner = "sitter" if not ute else "ligger"
    ruta(djur, DJUR.index("sixten_" + (vinner if vinnare == "algot" else "ligger")), d["djurruta"], (72 - fx, MUR + 5 - fy))
    ruta(djur, DJUR.index("major_" + ("ligger" if vinnare == "algot" else vinner)), d["djurruta"], (738 - (d["djurruta"][0] - fx), MUR + 5 - fy))
    for i, (x, y) in enumerate(sorted(d["fagelplatser"][:faglar], key=lambda p: p[1])):
        ruta(djur, 4 + i % 2, d["djurruta"], ((W - x if spegel else x) - (d["djurruta"][0] - fx if spegel else fx), y - fy), spegel)
    return bild


def main() -> None:
    from render import GAME_ART
    bilder = [satt_ihop(GAME_ART / "ui", *a) for a in (("algot", True, 9, 6), ("holger", False, 14, 0), ("holger", True, 5, 0), ("algot", False, 1, 8), ("holger", False, 0, 0, True))]
    ark = Image.new("RGB", (W * 2, H * 3), "white")
    for i, b in enumerate(bilder):
        ark.paste(b.convert("RGB").resize((W, H), Image.Resampling.LANCZOS), (i % 2 * W, i // 2 * H))
    ark.save(sys.argv[1])


if __name__ == "__main__":
    main()
