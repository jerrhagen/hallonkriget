"""
Ateljén för kampanjens helsidesbilder: en duk på 1280 × 720 enheter, lager för lager, där landskapet ritas med
bläck och akvarell (natur.py), folket är spelets klippdockor i storformat och husen spelets egna bilder.

    with Scen("gassen_fore", 714) as s:
        with s.duk() as c:                     # ett lager SVG
            natur.himmel(c, ...)
        s.hus("stugan_torpet", 200, 430, 260)  # mitten, foten, bredden
        s.folk("t_gubben", 500, 560, 2.2, pose(kropp=8, F=(.7, .3)))
        s.djur("sixten", 700, 580, 2.0, "vila")
        s.spara(mapp, "kvall")                 # ljuset över allt, papprets korn, och en WebP på 1920 × 1080

De nedersta 150 enheterna täcks till största delen av textlappen i spelet: lägg inget viktigt där.
"""
from __future__ import annotations

import json
import math
import os
from contextlib import contextmanager
from pathlib import Path

import numpy as np
from PIL import Image, ImageChops, ImageFilter

from goods.pensel import Ikon

W, H = 1280, 720
ZOOM = float(os.environ.get("SCENZOOM", "1.5"))      # 0.75 för snabba prov
STOR = 4              # klippdockorna ritas i 4× och minskas till sin storlek
ROT = Path(__file__).resolve().parents[2] / "game" / "art"


class Duk(Ikon):
    """
    Ikon-duken med filter som räknar i scenens enheter. Annars klipps suddiga och blöta kanter av på former som är
    mycket bredare än de är höga, som moln och skuggor på marken.
    """

    def _ruta(self, pts, marg) -> str:
        xs, ys = [p[0] for p in pts], [p[1] for p in pts]
        return (f'filterUnits="userSpaceOnUse" x="{min(xs) - marg:.0f}" y="{min(ys) - marg:.0f}" '
                f'width="{max(xs) - min(xs) + 2 * marg:.0f}" height="{max(ys) - min(ys) + 2 * marg:.0f}"')

    def wash(self, points, color, opacity=1.0, wet=1.0, grain=1.0, offset=1.3, wobble_amp=1.5, solid=True) -> None:
        n = len(self.defs)
        super().wash(points, color, opacity, wet, grain, offset, wobble_amp, solid)
        self.defs[n] = self.defs[n].replace('x="-25%" y="-25%" width="150%" height="150%"', self._ruta(points, 6 + 5 * wet * self.fx), 1)

    def glaze(self, points, color, opacity=0.35, blur=3.0) -> None:
        n = len(self.defs)
        super().glaze(points, color, opacity, blur)
        self.defs[n] = self.defs[n].replace('x="-30%" y="-30%" width="160%" height="160%"', self._ruta(points, 6 + 3 * blur), 1)


def _rit(svg: str, zoom: float = ZOOM) -> Image.Image:
    from render import render
    return render(svg, zoom)


# ---------------------------------------------------------------------------
# Poser


def pose(kropp=0.0, huvud=0.0, F=None, B=None, verktyg=None, andra=None, brett=7.0, kna=2.0, sitter=False, hatt=0.0, gar=None, rot=0.0,
         lyft=0.0, Fb=1, Bb=1, ben=None, extra=None, stol=False):
    """
    En pose i ett svep. F och B är händernas lägen i armlängder från axeln (F är den närmaste), verktyg och andra
    vinkeln på det de håller. gar: hur långt i steget (0-1). ben: fyra vinklar, lår och vad för B och F. sitter: på
    marken med benen fram. stol: på något med fötterna i golvet; sitsen ska vara sitshojd(...) hög.
    """
    def rita(p, t):
        from people.rorelser import _ben, _sitt, marken, na_rel, rikta, sta
        if stol:
            for b, lar in (("F", -82), ("B", -76)):
                p.vrid(f"ben{b}_o", lar)
                p.vrid(f"ben{b}_u", -lar + 2)
            p.v["kjol"][0] = -58
            p.skala("kjol", .92, .86)
        elif sitter:
            _sitt(p)
        elif gar is not None:
            _ben(p, math.tau * gar, 26, 40)
        else:
            sta(p, brett, kna)
        if ben:
            for k, v in zip(("benB_o", "benB_u", "benF_o", "benF_u"), ben):
                p.vrid(k, v)
        p.vrid("kropp", kropp)
        p.vrid("huvud", huvud)
        if hatt:
            p.vrid("hatt", hatt)
        if stol or gar is not None or ben and not sitter:
            marken(p)
        if F:
            na_rel(p, "F", *F, Fb)
        if B:
            na_rel(p, "B", *B, Bb)
        if verktyg is not None:
            rikta(p, verktyg)
        if andra is not None:
            rikta(p, andra, "andra")
        if rot:
            p.lagg("rot", rot)
        if lyft:
            p.v["rot"][2] -= lyft
        if extra:
            extra(p)
    return rita


def sitshojd(matt, skala) -> float:
    """Hur högt en stol eller bänk ska vara för den som sitter på den med pose(stol=True)."""
    return (matt.ben[1] + matt.ben[0] * math.cos(math.radians(79)) - matt.bentjock * .45) * skala


def _na_fot(p, sida, x, y) -> None:
    """Sulan till (x, y) i figurens rum, med knäet framåt."""
    a, b = p.sk.matt.ben
    o, u = f"ben{sida}_o", f"ben{sida}_u"
    p.vrid(o, 0)
    p.vrid(u, 0)
    sx, sy = p.punkt(o)
    tx, ty = x - sx, y - sy
    d = max(abs(a - b) + .5, min(a + b - .05, math.hypot(tx, ty)))
    phi = math.degrees(math.atan2(-tx, ty))
    al = math.degrees(math.acos(max(-1, min(1, (a * a + d * d - b * b) / (2 * a * d)))))
    be = math.degrees(math.acos(max(-1, min(1, (b * b + d * d - a * a) / (2 * b * d)))))
    p.vrid(o, phi - al - p.global_vridning("rot"))
    p.vrid(u, al + be)


# ---------------------------------------------------------------------------


@contextmanager
def _ateljen():
    """Riggarna i storformat och utan sin markskugga; det som scenerna lägger till försvinner igen efteråt."""
    from animals import djur
    from berattelse import figurer
    from people import docka, folk
    tom = {"skugga": (Image.new("RGBA", (1, 1)), 0, 0)}
    riggar = (folk.RIGG, djur.RIGG)
    fore = [(r.delar, r.figurer, r._enstaka, r.bilder, {k: dict(v) for k, v in r.rorelser.items()}) for r in riggar]
    zoom = docka.ZOOM
    docka.ZOOM = STOR
    for r in riggar:
        r.delar, r.figurer, r._enstaka, r.bilder = dict(r.delar), dict(r.figurer), dict(tom), None
    ansikten, hattar = dict(folk.ANSIKTEN), dict(folk.HATTAR)
    figurer.samla()
    try:
        yield
    finally:
        docka.ZOOM = zoom
        folk.ANSIKTEN.clear()
        folk.ANSIKTEN.update(ansikten)
        folk.HATTAR.clear()
        folk.HATTAR.update(hattar)
        for r, (delar, figs, enstaka, bilder, ror) in zip(riggar, fore):
            r.delar, r.figurer, r._enstaka, r.bilder = delar, figs, enstaka, bilder
            r.rorelser.clear()
            r.rorelser.update(ror)
            r._poser.clear()


_ARK: dict[str, tuple[Image.Image, dict]] = {}


def _sprite(namn: str) -> tuple[Image.Image, tuple[float, float]]:
    """En bild ur terrängens ark, med foten."""
    if not _ARK:
        for ark, d in json.loads((ROT / "terrain" / "terrang.json").read_text(encoding="utf-8")).items():
            _ARK[ark] = (Image.open(ROT / "terrain" / f"{ark}@2x.png").convert("RGBA"), d["sprites"])
    for bild, sprites in _ARK.values():
        if namn in sprites:
            x, y, w, h = sprites[namn]["rect"]
            fx, fy = sprites[namn]["foot"]
            return bild.crop((x * 2, y * 2, (x + w) * 2, (y + h) * 2)), (fx * 2, fy * 2)
    raise KeyError(namn)


def _riggar(forst) -> list:
    """Djuren kan ha folk på sig: katapulten har två skyttar."""
    from animals import djur
    from people import folk
    return [forst, folk.RIGG, djur.RIGG]


class Lage:
    """Var en figurs delar hamnade i scenen."""

    def __init__(self, pose, x, y, skala, spegel, vrid):
        self.pose, self.x, self.y, self.skala, self.k, self.vrid = pose, x, y, skala, -1 if spegel else 1, math.radians(vrid)

    def __call__(self, ben: str, dx: float = 0, dy: float = 0) -> tuple[float, float]:
        """En punkt på en del, som (0, 0) i handen: "verktyg" är den närmaste handen och "andra" den bortre."""
        px, py = self.pose.punkt(ben, dx, dy)
        px, py = px * self.k * self.skala, py * self.skala
        ca, sa = math.cos(self.vrid), math.sin(self.vrid)
        return self.x + px * ca - py * sa, self.y + px * sa + py * ca


class Scen:
    def __init__(self, namn: str, fro: int, skugga=(.55, .16, .30)):
        """skugga: hur långt åt höger och uppåt skuggan faller per höjdenhet, och hur mörk den är."""
        self.namn, self.fro = namn, fro
        self.skuggan = skugga
        self.bild = Image.new("RGBA", (round(W * ZOOM), round(H * ZOOM)), "#f3ead6")
        self._n = 0
        self.fore_ljuset: list = []

    def __enter__(self):
        self._atelje = _ateljen()
        self._atelje.__enter__()
        return self

    def __exit__(self, *fel):
        self._atelje.__exit__(*fel)

    # --- lager ---

    @contextmanager
    def duk(self, fx: float = 1.3, ton: float = 1.0):
        """Ett lager SVG som läggs ovanpå det som redan finns."""
        self._n += 1
        c = Duk(self.fro * 31 + self._n, W, H, fx=fx)
        yield c
        self.klistra(_rit(c.to_svg()), 0, 0, ton=ton)

    def klistra(self, bild: Image.Image, px: float, py: float, ton: float = 1.0) -> None:
        """Bilden i skärmpunkter, med sitt övre vänstra hörn i (px, py)."""
        px, py = round(px), round(py)
        if ton < 1:
            bild = bild.copy()
            bild.putalpha(bild.getchannel("A").point(lambda a: int(a * ton)))
        x0, y0 = max(0, -px), max(0, -py)
        x1, y1 = min(bild.width, self.bild.width - px), min(bild.height, self.bild.height - py)
        if x1 > x0 and y1 > y0:
            self.bild.alpha_composite(bild.crop((x0, y0, x1, y1)), (px + x0, py + y0))

    # --- saker som redan är bilder ---

    def _stall(self, bild: Image.Image, fot, x, y, skala, spegel=False, dis=0.0, disfarg="#dfe2cf", mork=0.0, skugga=None, vrid=0.0, ton=1.0, kontakt=0.0) -> None:
        """bild i sina egna punkter, fot är dess fotpunkt, skala skärmpunkter per bildpunkt."""
        if spegel:
            bild = bild.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
            fot = (bild.width - fot[0], fot[1])
        if vrid:
            stor = max(bild.size) * 2
            r = Image.new("RGBA", (stor, stor))
            r.alpha_composite(bild, (round(stor / 2 - fot[0]), round(stor / 2 - fot[1])))
            bild, fot = r.rotate(-vrid, Image.Resampling.BICUBIC), (stor / 2, stor / 2)
        ruta = bild.getbbox()
        if not ruta:
            return
        bild = bild.crop(ruta)
        fx, fy = (fot[0] - ruta[0]) * skala, (fot[1] - ruta[1]) * skala
        b = bild.convert("RGBa").resize((max(1, round(bild.width * skala)), max(1, round(bild.height * skala))), Image.Resampling.LANCZOS).convert("RGBA")
        for styrka, farg in ((dis, disfarg), (mork, "#2c2a33")):
            if styrka:
                lager = Image.new("RGBA", b.size, farg)
                lager.putalpha(b.getchannel("A").point(lambda a, s=styrka: int(a * s)))
                b.alpha_composite(lager)
        X, Y = x * ZOOM, y * ZOOM
        if skugga is None:
            skugga = self.skuggan
        if skugga and skugga[2] > 0:
            self._skugga(b.getchannel("A"), fx, fy, X, Y, *skugga)
        if kontakt:
            k = Duk(3, W, H, fx=.8)
            from svglib import ellipse_points
            k.glaze(ellipse_points(x + kontakt * .12, y - 1, kontakt, max(2.5, kontakt * .16)), "#2f3020", .42, max(1.5, kontakt * .06))
            self.klistra(_rit(k.to_svg()), 0, 0)
        self.klistra(b, X - fx, Y - fy, ton)

    def _skugga(self, alfa: Image.Image, fx, fy, X, Y, sx, sy, styrka) -> None:
        """Skuggan som kastas på marken: silhuetten nerfälld åt höger."""
        w, h = alfa.size
        bredd, hojd = round(w + abs(sx) * h) + 8, round(abs(sy) * h) + 24
        # Punkten (x, y) i skuggans ruta kommer från höjden v över foten: v = (bas - y) / sy
        bas = hojd - 12 if sy > 0 else 12
        ax = 0 if sx > 0 else abs(sx) * h
        # x_kalla = x - ax - sx * v; y_kalla = fy - v
        k = 1 / sy
        data = (1, sx * k, -ax - sx * bas * k, 0, k, fy - bas * k)
        m = alfa.transform((bredd, hojd), Image.Transform.AFFINE, data, Image.Resampling.BILINEAR)
        m = m.filter(ImageFilter.GaussianBlur(2.2)).point(lambda a: int(a * styrka))
        s = Image.new("RGBA", m.size, "#33351f")
        s.putalpha(m)
        self.klistra(s, X - fx - ax, Y - bas)

    def hus(self, namn: str, x: float, y: float, bredd: float, rok: float = 0, gras=None, delar: bool = True, **kw):
        """
        Ett av spelets hus med det som står på tomten. x är mitten och y där det slutar. rok: så stor är röken ur
        skorstenarna. Ger en funktion från husets egna mått (enheter från bildens nedre vänstra hörn) till scenens.
        """
        return self._huset(namn, x, y, bredd, rok, gras, delar, True, **kw)

    def hus_bort(self, namn: str, x: float, y: float, bredd: float, rok: float = 0, gras=None, delar: bool = True, **kw):
        """
        Ett hus på håll: bara huset, med dörren stängd, och marken som möter det. y är där väggen står i gräset, bredd
        husets egen. Staket, bänkar och den trampade tomten är borta: på håll ser de ut som dimma som huset svävar på.
        """
        return self._huset(namn, x, y, bredd, rok, gras, delar, False, **kw)

    def _huset(self, namn, x, y, bredd, rok, gras, delar, tomt, **kw):
        import husmatt
        from berattelse import natur as N
        from terrain.rit import tuft
        m = json.loads(husmatt.OUT.read_text(encoding="utf-8"))[namn]
        bild = husmatt.hel(namn, delar=delar, mark=tomt, slag=("hus", "sak") if tomt else ("hus",))
        ruta = bild.getbbox()
        k = bredd / (ruta[2] - ruta[0])                 # scenenheter per bildpunkt
        fot = [f for q in m["bitar"] if q["slag"] == "hus" for f in q.get("fot", []) if len(f) == 5]
        framme = [f for f in fot if not f[4]]
        if tomt or not framme:
            nere = ruta[3]
        else:
            nere = bild.height - 2 * (framme[0][1] + framme[0][3]) / 2
        x0 = x - (ruta[0] + ruta[2]) / 2 * k

        def P(hx, hy):
            """(hx, hy) i husets enheter, med y uppåt från bildens nederkant."""
            return x0 + 2 * hx * k, y + (bild.height - 2 * hy - nere) * k

        s = 2 * k                                       # scenenheter per enhet i spelet
        if not tomt and fot:
            # Skuggan på marken, åt det håll ljuset faller
            sx = self.skuggan[0]
            langd = 74 * s * min(1.2, abs(sx) + .5)
            sidor = [f for f in fot if f[4]]
            if sx >= 0:
                a, b = P(*(sidor[0][:2] if sidor else framme[0][2:4])), P(*(sidor[0][2:4] if sidor else framme[0][2:4]))
                skugga = [a, b, (b[0] + langd, b[1] + 3 * s), (a[0] + langd * .8, a[1] + 5 * s)]
            else:
                a = P(*framme[0][:2])
                skugga = [(a[0] + 4 * s, a[1] - 34 * s), a, (a[0] - langd * .8, a[1] + 4 * s), (a[0] - langd, a[1] - 26 * s)]
            with self.duk(.7) as c:
                c.glaze(skugga, "#33351f", .42, max(1.2, 5 * s))
                for f in fot:
                    (ax, ay), (bx, by) = P(*f[:2]), P(*f[2:4])
                    c.glaze([(ax - 3 * s, ay - 3 * s), (bx + 3 * s, by - 3 * s), (bx + 5 * s, by + 8 * s), (ax - 4 * s, ay + 8 * s)], "#33351f", .5, max(1, 3 * s))
        kw.setdefault("skugga", (0, 0, 0))
        fx = (bild.width / 2 if tomt else (ruta[0] + ruta[2]) / 2)
        if tomt:
            klippt = bild.crop(ruta)
            self._stall(klippt, (klippt.width / 2, klippt.height), x, y, k * ZOOM, **kw)
        else:
            self._stall(bild, (fx, nere), x, y, k * ZOOM, **kw)
        if not tomt and fot:
            # Gräset möter väggen
            steg = [q["steg"] for q in m["bitar"] if "steg" in q]
            with self.duk(.7) as c:
                for f in fot:
                    (ax, ay), (bx, by) = P(*f[:2]), P(*f[2:4])
                    n = max(4, round(math.dist((ax, ay), (bx, by)) / max(2.2, 4.4 * s)))
                    for i in range(n + 1):
                        t = (i + c.rng.uniform(-.3, .3)) / n
                        px, py = ax + (bx - ax) * t, ay + (by - ay) * t
                        if not f[4] and any(abs((px - x0) / (2 * k) - q[0]) < q[2] * .8 for q in steg):
                            continue
                        tuft(c, px, py + 2.4 * s, max(2.4, c.rng.uniform(8, 15) * s), gras or N.GRON, n=4, width=max(.8, 2.4 * s))
        if rok:
            with self.duk() as c:
                for hx, hy, *_ in m.get("rok", []):
                    N.rok(c, *P(hx, hy), rok, vind=1.0 if self.skuggan[0] >= 0 else -1.0)
        return P

    def sprite(self, namn: str, x: float, y: float, skala: float = 1.0, **kw) -> None:
        """Något ur terrängens ark. Skala 1 är dess egen storlek, och de tål ungefär 1,4."""
        bild, fot = _sprite(namn)
        kw.setdefault("skugga", (0, 0, 0))
        self._stall(bild, fot, x, y, skala * ZOOM / 2, **kw)

    def vara(self, namn: str, x: float, y: float, bredd: float, **kw) -> None:
        """En vara ur spelet, med underkanten i y."""
        bild = Image.open(ROT / "goods" / f"{namn}.png").convert("RGBA")
        bild = bild.crop(bild.getbbox())
        kw.setdefault("skugga", (0, 0, 0))
        self._stall(bild, (bild.width / 2, bild.height), x, y, bredd * ZOOM / bild.width, **kw)

    # --- klippdockorna ---

    def _docka(self, rigg, figur, x, y, skala, rorelse, bild, vy, humor, verktyg, andra, ram, byt=None, bara=None, F_vid=None, B_vid=None, Fb=1, Bb=1,
               F_fot=None, B_fot=None, knutna="", **kw):
        from people.docka import Rorelse, satt_ihop
        from dataclasses import replace
        f = rigg.figurer[figur]
        self._n += 1
        delar = f.delar.get(vy, f.delar["sida"])
        byt = dict(byt or {})
        for sida in knutna:
            namn, *mer = delar[f"arm{sida}_u"]
            rita = rigg.delar[namn][0]
            rigg.delar[f"{namn}_knuten"] = (lambda c, rita=rita: rita(c, oppen=False), rigg.delar[namn][1])
            byt[f"arm{sida}_u"] = (f"{namn}_knuten", *mer)
        if humor == "lycklig" and "huvud:lycklig" not in delar:
            # Den som blundar och ler: bara bärarna har det ansiktet i spelet
            namn, *mer = delar["huvud"]
            rita = rigg.delar[namn][0]
            rigg.delar[f"{namn}_lycklig"] = (lambda c, rita=rita: rita(c, hu="lycklig"), rigg.delar[namn][1])
            byt["huvud:lycklig"] = (f"{namn}_lycklig", *mer)
        if F_vid or B_vid or F_fot or B_fot:
            # Händerna och fötterna når fram till punkter i scenen
            k = -1 if kw.get("spegel") else 1
            under = rorelse if callable(rorelse) else rigg.rorelser[f.skelett][rorelse].rita

            def nar(p, t, under=under):
                from people.rorelser import na
                under(p, t)
                for sida, q, boj in (("F", F_vid, Fb), ("B", B_vid, Bb)):
                    if q:
                        na(p, sida, k * (q[0] - x) / skala, (q[1] - y) / skala, boj)
                for sida, q in (("F", F_fot), ("B", B_fot)):
                    if q:
                        _na_fot(p, sida, k * (q[0] - x) / skala, (q[1] - y) / skala)
            if callable(rorelse):
                rorelse = nar
            else:
                n = f"nar_{self._n}"
                rigg.rorelser[f.skelett][n] = replace(rigg.rorelser[f.skelett][rorelse], rita=nar)
                rorelse = n
        if bara:
            byt = {k: None for s in f.delar.values() for k in s if k.split(":")[0] not in bara} | {k: v for k, v in byt.items() if k.split(":")[0] in bara}
        for i, v in enumerate((verktyg, andra)):
            if callable(v):
                n = f"egen_{v.__name__}"
                rigg.delar[n] = (v, 200)
                if i:
                    andra = n
                else:
                    verktyg = n
            elif v:
                from people import attribut as A
                rigg.del_(v, A.VERKTYG[v], 100)
        if callable(rorelse) or humor is not None or verktyg is not None or andra is not None:
            if callable(rorelse):
                r = Rorelse(rorelse, 1, vyer=(vy,))
            else:
                r = replace(rigg.rorelser[f.skelett][rorelse])
            if humor is not None:
                r.humor = humor
            if verktyg is not None:
                r.verktyg, r.verktyg_till = verktyg, -1
            if andra is not None:
                r.andra = andra
            rorelse = f"scen_{self._n}"
            rigg.rorelser[f.skelett][rorelse] = r
        if byt:
            # Byter eller tar bort delar på figuren: {"hatt": None}, {"hatt": ("delnamn", skala, x, y)}
            for d in byt.values():
                if d and d[0] not in rigg.delar:
                    from berattelse import figurer
                    rigg.delar[d[0]] = (getattr(figurer, d[0]), 60)
            delar = {v: {k: d for k, d in s.items() if byt.get(k.split(":")[0], 1) is not None} | {k: d for k, d in byt.items() if d} for v, s in f.delar.items()}
            f2 = replace(f, delar=delar)
            rigg.figurer[figur + "*"] = f2
            figur = figur + "*"
        w, h, fx, fy = ram
        ut = Image.new("RGBA", (w * STOR, h * STOR))
        satt_ihop(rigg, figur, vy, rorelse, bild, zoom=STOR, fot=(fx, fy), bakgrund=ut, riggar=_riggar(rigg))
        self._stall(ut, (fx * STOR, fy * STOR), x, y, skala * ZOOM / STOR, **kw)
        r = rigg.rorelser[f.skelett][rorelse]
        return Lage(rigg.poser(f.skelett, rorelse, vy if vy in r.vyer else "sida")[bild % r.bilder], x, y, skala, kw.get("spegel", False), kw.get("vrid", 0))

    def folk(self, figur, x, y, skala=1.0, rorelse="", bild=0, vy="sida", humor=None, verktyg=None, andra=None, ram=(380, 330, 180, 250), **kw):
        """
        En figur ur art/people/folk.py eller figurer.py med fötterna i (x, y). rorelse är ett namn eller en pose().
        verktyg och andra: namn ur attribut.py, en ritfunktion, eller "" för tom hand. F_vid och B_vid: punkter i
        scenen som den närmaste och den bortre handen når fram till, F_fot och B_fot detsamma för sulorna. knutna:
        "F", "B" eller "FB", händer som är slutna om något. bara: rita bara de delarna, som armen framför det
        den håller. Ger ett Lage, som säger var händerna hamnade.
        """
        from people import folk
        rorelse = rorelse or "vila_" + folk.RIGG.figurer[figur].hall
        kw.setdefault("kontakt", (15 if folk.RIGG.figurer[figur].skelett.startswith("p") and folk.RIGG.figurer[figur].skelett != "pojke" else 22) * skala)
        return self._docka(folk.RIGG, figur, x, y, skala, rorelse, bild, vy, humor, verktyg, andra, ram, **kw)

    def grepp(self, x, y, skala=1.0, vrid=0.0, bort=False, hud="hud", **kw) -> None:
        """
        En knuten hand om något: läggs ovanpå handen i (x, y) när det den håller är ritat efter figuren. vrid 0 är en
        hand underifrån om något vågrätt. bort: handen på andra sidan, där bara fingrarna syns över kanten.
        """
        from berattelse import figurer
        self.sak(figurer.fingrar(hud) if bort else figurer.nave(hud), x, y, skala, vrid=vrid, **kw)

    def sak(self, rita, x, y, skala=1.0, **kw) -> None:
        """En lös sak, ritad som klippdockornas delar: rita(duk) med origo i (x, y)."""
        from people.dockstil import RAM, Duk as Dockduk
        c = Dockduk(self.fro * 7 + self._n, ner=RAM)
        self._n += 1
        rita(c)
        c._ruta = [1e9, 1e9, -1e9, -1e9]          # hela duken, så att origo är känt
        bild = _rit(c.to_svg(), 3)
        kw.setdefault("skugga", (0, 0, 0))
        self._stall(bild, (RAM * 3, RAM * 3), x, y, skala * ZOOM / 3, **kw)

    def djur(self, figur, x, y, skala=1.0, rorelse="vila", bild=0, ram=(360, 260, 180, 200), **kw):
        from animals import djur
        kw.setdefault("kontakt", djur.RIGG.figurer[figur].skugga * .5 * skala)
        return self._docka(djur.RIGG, figur, x, y, skala, rorelse, bild, "sida", None, None, None, ram, **kw)

    # --- ljuset ---

    def spara(self, mapp: Path, ljus: str | dict = "dag", lampor=()) -> None:
        """
        Ljuset över hela bilden och papprets korn. lampor: (x, y, radie, styrka, färg) lyser upp mörkret.
        """
        L = dict(LJUS[ljus] if isinstance(ljus, str) else ljus)
        a = np.asarray(self.bild.convert("RGB"), dtype=np.float32) / 255
        h, w, _ = a.shape
        yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
        t = np.clip((yy / h - L.get("fran", 0.0)) / max(.01, L.get("till", 1.0) - L.get("fran", 0.0)), 0, 1)[..., None]
        ovan, under = np.array(L["ovan"], np.float32), np.array(L["under"], np.float32)
        mult = ovan * (1 - t) + under * t
        glod = np.zeros_like(a)
        for x, y, r, styrka, farg in lampor:
            d = np.sqrt((xx - x * ZOOM) ** 2 + ((yy - y * ZOOM) * 1.15) ** 2) / (r * ZOOM)
            k = np.clip(1 - d, 0, 1)
            k = (k * k * (3 - 2 * k))[..., None] * styrka
            f = np.array([int(farg.lstrip("#")[i:i + 2], 16) / 255 for i in (0, 2, 4)], np.float32)
            # I ljuset syns färgerna som de är, varmare, och lite ljus sprids i luften.
            mult = mult * (1 - k) + np.maximum(mult, f * 1.06) * k
            glod += f * k * L.get("sken", .10)
        ut = a * mult
        ut = 1 - (1 - np.clip(ut, 0, 1)) * (1 - np.clip(glod, 0, 1))
        for x, y, r, styrka, farg in L.get("sol", ()):
            d = np.sqrt((xx - x * ZOOM) ** 2 + (yy - y * ZOOM) ** 2) / (r * ZOOM)
            k = np.clip(1 - d, 0, 1)[..., None] ** 2 * styrka
            f = np.array([int(farg.lstrip("#")[i:i + 2], 16) / 255 for i in (0, 2, 4)], np.float32)
            ut = 1 - (1 - ut) * (1 - f * k)
        # Mättnaden: om kvällen flyter färgerna ihop.
        gra = ut.mean(axis=2, keepdims=True)
        ut = gra + (ut - gra) * L.get("mattnad", 1.0)
        # Kanterna är en aning mörkare, som en bok man håller uppslagen.
        d = np.sqrt(((xx - w / 2) / (w * .62)) ** 2 + ((yy - h / 2) / (h * .66)) ** 2)[..., None]
        ut *= 1 - L.get("vinjett", .16) * np.clip(d - .55, 0, 1) ** 1.6 * 1.6
        ut *= _korn(h, w)[..., None]
        bild = Image.fromarray((np.clip(ut, 0, 1) * 255 + .5).astype(np.uint8), "RGB")
        for f in self.fore_ljuset:
            f(bild)
        mapp.mkdir(parents=True, exist_ok=True)
        bild.save(mapp / f"{self.namn}.webp", quality=88, method=6)
        self.fardig = bild
        print(f"  {mapp.name}/{self.namn}.webp", flush=True)


def _korn(h: int, w: int, _spar={}) -> np.ndarray:
    """Akvarellpapprets korn och de stora svaga skiftningarna i färgen."""
    if (h, w) not in _spar:
        r = np.random.default_rng(1958)

        # GaussianBlur klarar inte flyttal i alla versioner av Pillow, så bruset jämnas i åtta bitar.
        def jamnt(sigma, skala=1):
            b = r.integers(0, 256, (h // skala + 2, w // skala + 2), dtype=np.uint8)
            im = Image.fromarray(b, "L").filter(ImageFilter.GaussianBlur(sigma))
            b = np.asarray(im, dtype=np.float32)
            b = (b - b.mean()) / b.std()
            return np.asarray(Image.fromarray(b, "F").resize((w, h), Image.Resampling.BICUBIC))
        _spar[h, w] = 1 + .011 * jamnt(.8) + .006 * jamnt(2.2) + .012 * jamnt(5, 16) - .006
    return _spar[h, w]


# ovan och under är vad färgerna gångras med högst upp och längst ner
LJUS = {
    "dag": {"ovan": (1.0, 1.0, .985), "under": (1.0, .99, .965)},
    "morgon": {"ovan": (1.02, .99, .95), "under": (.99, .97, .93), "sol": [(1180, 120, 900, .16, "#ffdf9a")]},
    "eftermiddag": {"ovan": (1.03, .985, .90), "under": (1.0, .95, .85), "sol": [(120, 120, 900, .16, "#ffd27a")]},
    "kvall": {"ovan": (1.02, .93, .84), "under": (.90, .82, .76), "vinjett": .26, "sken": .12},
    "skymning": {"ovan": (.90, .87, .92), "under": (.76, .74, .82), "vinjett": .3, "sken": .12, "mattnad": .92},
    "natt": {"ovan": (.48, .57, .80), "under": (.40, .48, .68), "vinjett": .34, "sken": .10, "mattnad": .85},
    "inne": {"ovan": (1.0, .96, .88), "under": (.98, .93, .84), "vinjett": .3},
}
