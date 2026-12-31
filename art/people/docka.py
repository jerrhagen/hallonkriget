"""
Klippdockan: delar, skelett och rörelser, och hur de blir en atlas och en rigg som Godot läser.

    Del       en ritfunktion med en vridpunkt i origo. Renderas i 2×, beskärs och packas i en atlas.
    Skelett   ben med förälder och viloläge, per vy (sida, fram, bak).
    Pose      hur benen är vridna i en bildruta. Räknas här, med händer som når dit de ska
              (invers kinematik), och skrivs färdig till riggen. Godot spelar bara upp.
    Figur     vilken del som sitter på vilket ben, och hur figuren håller och arbetar.

Riggen beskrivs i art/people/README.md.
"""
from __future__ import annotations

import copy
import hashlib
import io
import json
import math
import os
from concurrent.futures import ThreadPoolExecutor
from dataclasses import dataclass, field
from pathlib import Path

from PIL import Image, ImageFilter

from people.dockstil import Duk

ZOOM = 2
CACHE = Path(__file__).resolve().parent.parent / "out" / "delar"
VYER = ("sida", "fram", "bak")


# ---------------------------------------------------------------------------
# Skelett och pose


@dataclass
class Skelett:
    namn: str
    ben: dict[str, dict[str, tuple[str | None, float, float]]]  # vy -> ben -> (förälder, x, y)
    ordning: dict[str, list[str]]                               # vy -> platser i ritordning
    plats: dict[str, str] = field(default_factory=dict)         # plats -> ben, när namnen skiljer sig
    matt: object = None                                         # figurens mått, för rörelserna
    speglat: dict[str, dict] = field(default_factory=dict)      # vy -> {"ben": {ben: (x, y)}, "ordning": [...]}: det som är annorlunda när bilden är spegelvänd


def _mul(a, b):
    return (a[0] * b[0] + a[2] * b[1], a[1] * b[0] + a[3] * b[1], a[0] * b[2] + a[2] * b[3], a[1] * b[2] + a[3] * b[3],
            a[0] * b[4] + a[2] * b[5] + a[4], a[1] * b[4] + a[3] * b[5] + a[5])


def lokal(x, y, rot, sx, sy):
    """Som Godots DrawSetTransform: skala, vrid, flytta. (a, b, c, d, tx, ty)"""
    c, s = math.cos(math.radians(rot)), math.sin(math.radians(rot))
    return (c * sx, s * sx, -s * sy, c * sy, x, y)


class Pose:
    """Benens lägen i en bildruta: [vridning, dx, dy, skala x, skala y] räknat från viloläget."""

    def __init__(self, sk: Skelett, vy: str):
        self.sk, self.vy = sk, vy
        self.b = sk.ben[vy]
        self.v = {k: [0.0, 0.0, 0.0, 1.0, 1.0] for k in self.b}

    def vrid(self, ben, rot):
        self.v[ben][0] = rot

    def lagg(self, ben, rot=0.0, dx=0.0, dy=0.0):
        v = self.v[ben]
        v[0] += rot
        v[1] += dx
        v[2] += dy

    def skala(self, ben, sx, sy):
        self.v[ben][3], self.v[ben][4] = sx, sy

    def matris(self, ben):
        kedja = []
        while ben is not None:
            kedja.append(ben)
            ben = self.b[ben][0]
        m = (1, 0, 0, 1, 0, 0)
        for k in reversed(kedja):
            _, x, y = self.b[k]
            r, dx, dy, sx, sy = self.v[k]
            m = _mul(m, lokal(x + dx, y + dy, r, sx, sy))
        return m

    def punkt(self, ben, x=0.0, y=0.0):
        m = self.matris(ben)
        return m[0] * x + m[2] * y + m[4], m[1] * x + m[3] * y + m[5]

    def global_vridning(self, ben):
        m = self.matris(ben)
        return math.degrees(math.atan2(m[1], m[0]))


# ---------------------------------------------------------------------------
# Figurer


@dataclass
class Figur:
    """delar: vy -> plats -> (delnamn, skala, x, y). Platsen kan ha ett humör: "huvud:ledsen"."""
    namn: str
    skelett: str
    delar: dict[str, dict[str, tuple]]
    hall: str = "fri"
    arbete: str = "arbeta"
    slag: str = "sla"
    hojd: float = 110
    barn: list[dict] = field(default_factory=list)
    gang: str = ""               # egen gångart, annars ga_<hall> eller ga
    skugga: float = 40           # skuggans bredd på marken
    skugga_x: float = 0          # skuggans mitt i sidled
    skugga_rakt: tuple = ()      # skuggan framifrån och bakifrån när den är en annan än från sidan: (bredd, höjd, mitt i höjdled)
    skugga_snett: dict = field(default_factory=dict)  # vy -> (längd, bredd, vridning, x, y) i vyerna däremellan (animals/modell.py)
    mes: bool = False            # har alltid bärmesen på ryggen, inte bara när hen bär


# ---------------------------------------------------------------------------
# Rendering med cache


def _cachefil(svg: str) -> Path:
    return CACHE / f"{hashlib.sha1((f'v2 {ZOOM}' + svg).encode()).hexdigest()}.png"


def _rendera(svg: str) -> tuple[bytes, int, int]:
    """PNG av delen, beskuren, och var origo hamnar i den beskurna bilden (i 2×-pixlar)."""
    import resvg_py

    fil = _cachefil(svg)
    img = None
    try:
        with Image.open(fil) as f:
            img = f.convert("RGBA")
    except OSError:
        pass  # finns inte, eller skrivs just nu av en annan körning: rita den
    if img is None:
        img = Image.open(io.BytesIO(bytes(resvg_py.svg_to_bytes(svg_string=svg, zoom=ZOOM)))).convert("RGBA")
        CACHE.mkdir(parents=True, exist_ok=True)
        tmp = fil.with_suffix(f".{os.getpid()}.{id(img)}.tmp")
        img.save(tmp, format="PNG")
        try:
            os.replace(tmp, fil)
        except OSError:
            tmp.unlink(missing_ok=True)
    # Nästan genomskinliga pixlar från filtren räknas inte med i beskärningen
    box = img.getchannel("A").point(lambda a: 255 if a > 6 else 0).getbbox() or (0, 0, 1, 1)
    return img.crop(box), box[0], box[1]


def _uppgift(jobb):
    namn, svg, _ = jobb
    img, x, y = _rendera(svg)
    x0, y0 = (float(v) for v in svg.split('viewBox="', 1)[1].split()[:2])
    return namn, img, -x0 * ZOOM - x, -y0 * ZOOM - y


def _jobb(namn, rita, ner):
    """Delens SVG. Fröet kommer av namnet, så samma del blir alltid samma bild."""
    c = Duk(int(hashlib.sha1(namn.encode()).hexdigest()[:6], 16), ner=ner)
    rita(c)
    return namn, c.to_svg(), ner


def rendera_delar(delar: dict) -> dict[str, tuple[Image.Image, float, float]]:
    """delar: namn -> (ritfunktion, ner). Ritas parallellt; resvg släpper inte tråden ifrån sig, så processer."""
    jobb = [_jobb(namn, *d) for namn, d in delar.items()]
    kvar = [j for j in jobb if not _cachefil(j[1]).exists()]
    if len(kvar) > 8:
        from concurrent.futures import ProcessPoolExecutor
        # Lämna hälften av kärnorna åt andra
        with ProcessPoolExecutor(max(2, (os.cpu_count() or 4) // 2)) as pool:
            ut = list(pool.map(_uppgift, jobb, chunksize=6))
    else:
        with ThreadPoolExecutor(4) as pool:
            ut = list(pool.map(_uppgift, jobb))
    return {n: (img, px, py) for n, img, px, py in ut}


def packa(bilder: dict, bredd: int = 3072, marg: int = 5) -> tuple[Image.Image, dict]:
    """Hyllpackning, högst först. Ger atlasen och namn -> [x, y, w, h, origo x, origo y] i atlaspixlar."""
    ordning = sorted(bilder, key=lambda n: (-bilder[n][0].height, n))
    x = y = marg
    rad = 0
    plats = {}
    for n in ordning:
        img, px, py = bilder[n]
        if x + img.width + marg > bredd:
            x, y, rad = marg, y + rad + marg, 0
        plats[n] = [x, y, img.width, img.height, px, py]
        x += img.width + marg
        rad = max(rad, img.height)
    hojd = y + rad + marg
    atlas = Image.new("RGBA", (bredd, (hojd + 3) // 4 * 4))
    for n, (ax, ay, *_r) in plats.items():
        atlas.paste(bilder[n][0], (ax, ay))
    return atlas, plats


KANT = 2.6        # ytterkonturens bredd, i 1×-pixlar
KANTZOOM = 0.5


def kanter(bilder: dict) -> dict:
    """
    Varje dels siluett i bläck, KANT bredare än delen och en fjärdedel så stor som i atlasen. Spelet ritar dem bakom
    figuren när kartan är utzoomad, så att den får en mörkare ytterkontur mot grus och gräs utan att streck tätnar inuti.
    """
    fjardedel = round(ZOOM / KANTZOOM)
    ram = math.ceil(KANT * ZOOM) + fjardedel
    ut = {}
    for n, (img, px, py) in bilder.items():
        if n == "skugga":
            continue
        # Vridpunkten på en jämn fjärdedel, annars hamnar siluetten snett bakom delen
        x, y = ram + (-round(px) - ram) % fjardedel, ram + (-round(py) - ram) % fjardedel
        b, h = (-(-(img.width + x + ram) // fjardedel) * fjardedel), (-(-(img.height + y + ram) // fjardedel) * fjardedel)
        a = Image.new("L", (b, h))
        a.paste(img.getchannel("A"), (x, y))
        a = a.point(lambda v: 255 if v > 90 else 0).filter(ImageFilter.GaussianBlur(KANT * ZOOM * 0.55)).point(lambda v: min(255, max(0, (v - 26) * 6)))
        a = a.resize((b // fjardedel, h // fjardedel), Image.Resampling.BOX).point(lambda v: round(v * 0.86))
        kant = Image.new("RGBA", a.size, (43, 33, 25, 0))
        kant.putalpha(a)
        ut[n] = (kant, (px + x) / fjardedel, (py + y) / fjardedel)
    return ut


def _kort(v):
    """[vridning, dx, dy, sx, sy] utan onödiga nollor på slutet."""
    v = [round(v[0], 1), round(v[1], 1), round(v[2], 1), round(v[3], 2), round(v[4], 2)]
    if v[3] == 1 and v[4] == 1:
        v = v[:3]
        if v[1] == 0 and v[2] == 0:
            v = v[:1]
            if v[0] == 0:
                return 0
    return v


@dataclass
class Rorelse:
    """rita(pose, t) ställer in posen för t i [0, 1)."""
    rita: object
    bilder: int = 8
    langd: float = 0          # så många pixlar går figuren på ett varv; 0 = går på klockan
    om: bool = True           # börjar om
    humor: str = ""
    verktyg: str | None = None  # annan del i handen, "" för tom hand
    verktyg_till: int = -1    # till den bildrutan; sedan det egna verktyget igen
    andra: str | None = None  # annan del i den andra handen
    tappar: int = -1          # från den bildrutan är handen tom: det är kastat
    slag: int = -1            # bildrutan där slaget träffar eller skottet går
    vyer: tuple = VYER
    fart: float = 12
    ben: tuple = ()           # bara de här benen: läggs ovanpå den rörelse som pågår (gesterna)
    hallen: tuple = ()        # bara kroppar med någon som håller sitt verktyg så behöver rörelsen
    framfor: dict = field(default_factory=dict)  # vy -> armarna ("F", "B", "FB") som ritas framför allt annat
    ordning: dict = field(default_factory=dict)  # vy -> platserna i ritordning, när rörelsen behöver en annan än skelettets
    varv: tuple = ()          # så många åttondels varv är hen vriden i var bildruta: den som snurrar runt (konster.py)
    tecken: tuple = ()        # (bildruta, namn): något hörs eller syns just då (PersonView.Konster.cs)
    stang: float = 0          # snurrar runt något som står så långt framför hen, i stället för på fläcken
    efter: object = None      # efter(pose, t) när posen är klar, i alla vyer: det som lossnat (mössan i backen) och hela figurens volt
    sist: tuple = ()          # platserna som ritas framför allt annat när man inte ser hen bakifrån: mössan i handen
    slagen: tuple = ()        # bara kroppar med någon som slår så behöver rörelsen

    def i_ordning(self, sk: "Skelett", vy: str) -> list:
        o = self.ordning.get(vy) or sk.ordning[vy]
        return [x for x in o if x not in self.sist] + [x for x in o if x in self.sist] if self.sist and vy not in ("bak", "b45") else o


class Rigg:
    """
    Allt för en atlas: samlar delar, skelett, rörelser och figurer. Med en grund delar riggen kroppar med en annan, och då står bara
    de rörelser som grunden saknar i filen: spelet tar resten därifrån (DollLibrary i game/View/Dockrigg.cs).
    """

    def __init__(self, namn: str, atlas: str, grund: "Rigg | None" = None):
        self.namn, self.atlas, self.grund = namn, atlas, grund
        self.delar: dict[str, tuple] = {"skugga": (_skugga, 40)}
        self.skelett: dict[str, Skelett] = {}
        self.rorelser: dict[str, dict[str, Rorelse]] = {}
        self.figurer: dict[str, Figur] = {}
        self._poser: dict = {}
        self.bilder = None
        self._enstaka: dict = {}

    def del_(self, namn: str, rita, ner: int = 40) -> str:
        self.delar.setdefault(namn, (rita, ner))
        return namn

    def rendera(self):
        if self.bilder is None:
            self.bilder = rendera_delar(self.delar)
        return self.bilder

    def bild(self, namn: str):
        """En enda del, för förhandsvisningen."""
        if self.bilder is not None:
            return self.bilder[namn]
        if namn not in self._enstaka:
            self._enstaka[namn] = _uppgift(_jobb(namn, *self.delar[namn]))[1:]
        return self._enstaka[namn]

    def poser(self, skelett: str, rorelse: str, vy: str) -> list[Pose]:
        nyckel = (skelett, rorelse, vy)
        if nyckel not in self._poser:
            r = self.rorelser[skelett][rorelse]
            ut = []
            for i in range(r.bilder):
                p = Pose(self.skelett[skelett], vy)
                t = i / r.bilder if r.om else i / max(1, r.bilder - 1)
                r.rita(p, t)
                if r.efter:
                    r.efter(p, t)
                ut.append(p)
            self._poser[nyckel] = ut
        return self._poser[nyckel]

    def behover(self, n: str) -> list[str]:
        """Rörelserna som någon med den kroppen kan komma att göra."""
        behovs = {f.hall for f in self.figurer.values() if f.skelett == n} | {"fri", "bar"}
        if "vapen" in behovs:
            behovs.add("axel")      # på marsch bärs räfsan på axeln
            if any("andra" in f.delar["sida"] for f in self.figurer.values() if f.skelett == n and f.hall == "vapen"):
                behovs.add("vapen_lock")
        ut = []
        for rn, r in self.rorelser[n].items():
            if r.hallen and not behovs & set(r.hallen) or r.slagen and not any(f.slag in r.slagen for f in self.figurer.values() if f.skelett == n):
                continue
            takt, _, hall = rn.partition("_")
            if takt in ("ga", "lunka", "spring", "vila") and hall and hall not in behovs:
                continue        # ingen med den kroppen håller något så
            ut.append(rn)
        return ut

    def data(self, plats: dict) -> dict:
        ut = {"atlas": self.atlas, "zoom": ZOOM, "delar": {k: [round(x) for x in plats[k]] for k in sorted(plats)}}
        ut["skelett"] = {}
        for n, sk in self.skelett.items():
            ut["skelett"][n] = {
                "ben": {v: [[k, b[0] or "", round(b[1], 2), round(b[2], 2)] for k, b in sk.ben[v].items()] for v in sk.ben},
                "ordning": sk.ordning,
                "plats": sk.plats,
                "rorelser": {},
            }
            if sk.speglat:
                ut["skelett"][n]["speglat"] = {v: {"ben": {k: [round(x, 2), round(y, 2)] for k, (x, y) in s["ben"].items()}, "ordning": s["ordning"]} for v, s in sk.speglat.items()}
            finns = set(self.grund.behover(n)) if self.grund else ()
            for rn in self.behover(n):
                if rn in finns:
                    continue
                r = self.rorelser[n][rn]
                q = {"bilder": r.bilder}
                if r.langd:
                    q["langd"] = round(r.langd, 1)
                if not r.om:
                    q["om"] = False
                if r.humor:
                    q["humor"] = r.humor
                if r.verktyg is not None:
                    q["verktyg"] = r.verktyg
                if r.verktyg_till >= 0:
                    q["verktyg_till"] = r.verktyg_till
                if r.andra is not None:
                    q["andra"] = r.andra
                if r.tappar >= 0:
                    q["tappar"] = r.tappar
                if r.slag >= 0:
                    q["slag"] = r.slag
                if r.fart != 12:
                    q["fart"] = r.fart
                if r.ben:
                    q["ben"] = [b for b in r.ben if b in sk.ben[r.vyer[0]]]
                if r.framfor:
                    q["framfor"] = r.framfor
                if r.ordning or r.sist:
                    q["ordning"] = {vy: r.i_ordning(sk, vy) for vy in r.vyer if vy in sk.ben and (r.sist or vy in r.ordning)}
                if r.varv:
                    q["varv"] = list(r.varv)
                if r.stang:
                    q["stang"] = round(r.stang, 1)
                if r.tecken:
                    q["tecken"] = [list(t) for t in r.tecken]
                for vy in r.vyer:
                    if vy in sk.ben:
                        q[vy] = [[_kort(p.v[k]) for k in q.get("ben", sk.ben[vy])] for p in self.poser(n, rn, vy)]
                ut["skelett"][n]["rorelser"][rn] = q
        ut["figurer"] = {}
        for n, f in self.figurer.items():
            d = {"skelett": f.skelett, "hojd": round(f.hojd), "hall": f.hall, "arbete": f.arbete, "slag": f.slag, "skugga": round(f.skugga), "skugga_x": round(f.skugga_x),
                 "delar": {v: {p: [s[0], round(s[1], 3), round(s[2], 2), round(s[3], 2)] for p, s in ds.items()} for v, ds in f.delar.items()}}
            if f.gang:
                d["gang"] = f.gang
            if f.mes:
                d["mes"] = True
            if f.skugga_rakt:
                d["skugga_rakt"] = list(f.skugga_rakt)
            if f.skugga_snett:
                d["skugga_snett"] = {k: list(v) for k, v in f.skugga_snett.items()}
            if f.barn:
                d["barn"] = f.barn
            ut["figurer"][n] = d
        return ut

    def skriv(self, mapp: Path) -> None:
        bilder = self.rendera()
        atlas, plats = packa(bilder)
        mapp.mkdir(parents=True, exist_ok=True)
        atlas.save(mapp / self.atlas, optimize=True)
        data = self.data(plats)
        kantatlas, kantplats = packa(kanter(bilder), 1024, 3)
        kantatlas.save(mapp / f"{self.namn}_kant.png", optimize=True)
        data["kant"] = {"atlas": f"{self.namn}_kant.png", "zoom": KANTZOOM, "delar": {k: [round(x, 2) for x in kantplats[k]] for k in sorted(kantplats)}}
        (mapp / f"{self.namn}_rig.json").write_text(_json(data), encoding="utf-8", newline="\n")
        print(f"  {mapp.name}/{self.atlas}: {len(bilder)} delar, {atlas.width}×{atlas.height}, {len(self.figurer)} figurer")


def _skugga(c: Duk) -> None:
    """Skuggan under figuren, 100 bred. Skalas till varje figurs bredd."""
    c._matt([(-50, -13), (50, 13)])
    c.raw('<defs><radialGradient id="g"><stop offset="0" stop-color="#4a4033" stop-opacity="0.55"/><stop offset="0.55" stop-color="#4a4033" stop-opacity="0.38"/>'
          '<stop offset="1" stop-color="#4a4033" stop-opacity="0"/></radialGradient></defs><ellipse cx="0" cy="0" rx="50" ry="13" fill="url(#g)"/>')


def _json(d, djup=0) -> str:
    """JSON där listor står på en rad, så att en ändring går att läsa i git."""
    if isinstance(d, dict) and djup < 6:
        if not d:
            return "{}"
        ind = " " * (djup + 1)
        return "{\n" + ",\n".join(f"{ind}{json.dumps(k, ensure_ascii=False)}: {_json(v, djup + 1)}" for k, v in d.items()) + "\n" + " " * djup + "}" + ("\n" if djup == 0 else "")
    return json.dumps(d, ensure_ascii=False, separators=(",", ":"))


# ---------------------------------------------------------------------------
# Sätta ihop en figur till en bild, för ritarket


def satt_ihop(rigg: Rigg, figur: str, vy: str, rorelse: str, bild: int, zoom: float = 2.0, ram=(220, 220), fot=(110, 185),
              spegel=False, bakgrund: Image.Image | None = None, vara: str | None = None, riggar=None) -> Image.Image:
    """Samma sak som Klippdocka gör i Godot. ram och fot i 1×-pixlar."""
    ut = bakgrund or Image.new("RGBA", (round(ram[0] * zoom), round(ram[1] * zoom)))
    bas = (zoom * (-1 if spegel else 1), 0, 0, zoom, fot[0] * zoom, fot[1] * zoom)
    _rita(ut, rigg, figur, vy, rorelse, bild, bas, vara, riggar or [rigg])
    return ut


def _hitta(riggar, figur):
    for r in riggar:
        if figur in r.figurer:
            return r
    raise KeyError(figur)


def _rita(ut, rigg, figur, vy, rorelse, bild, bas, vara, riggar, skugga=True):
    f = rigg.figurer[figur]
    sk = rigg.skelett[f.skelett]
    if vy not in f.delar:
        vy = "sida"
    # "vila_axel+kli_b": gesten läggs ovanpå viloläget
    under, _, over = rorelse.partition("+")
    r = rigg.rorelser[f.skelett][over or under]
    if vy not in r.vyer:
        vy = "sida"
    p = rigg.poser(f.skelett, over or under, vy)[bild % r.bilder]
    ordning = r.i_ordning(sk, vy)
    if over:
        gest, p = p, copy.deepcopy(rigg.poser(f.skelett, under, vy)[0])
        for b in r.ben:
            p.v[b] = gest.v[b]
        fram = [f"arm{s}_{d}" for s in r.framfor.get(vy, "") for d in "ou"]
        ordning = [o for o in ordning if o not in fram] + fram
    delar = f.delar[vy]
    if skugga:
        img, px, py = rigg.bild("skugga")
        k = f.skugga / 100 / ZOOM
        lage = (k, 0, 0, k, f.skugga_x, -1)
        if vy in f.skugga_snett:
            b, h, v, x, y = f.skugga_snett[vy]
            lage = lokal(x, y, v, b / 100 / ZOOM, h / 26 / ZOOM)
        elif vy != "sida" and f.skugga_rakt:
            b, h, y = f.skugga_rakt
            lage = (b / 100 / ZOOM, 0, 0, h / 26 / ZOOM, 0, y)
        _klistra(ut, img, _mul(_mul(bas, lage), (1, 0, 0, 1, -px, -py)), 1.0)
    for plats in ordning:
        if plats.startswith("barn"):
            for b in f.barn:
                if b["plats"] == plats:
                    ben = _mul(bas, p.matris(b["ben"]))
                    # Framifrån och bakifrån säger benet precis var den sitter
                    m = _mul(ben, lokal(b["x"], b["y"], 0, 1, 1)) if vy == "sida" else ben
                    br = _hitta(riggar, b["figur"])
                    barnror = b["rorelser"].get(rorelse, b["rorelser"]["*"])
                    barnsk = br.rorelser[br.figurer[b["figur"]].skelett][barnror]
                    _rita(ut, br, b["figur"], b.get("vyer", {}).get(vy, vy), barnror, int(bild / r.bilder * barnsk.bilder), m, None, riggar, skugga=False)
            continue
        spec = delar.get(f"{plats}:{r.humor}") if r.humor else None
        spec = spec or delar.get(plats)
        if plats == "verktyg" and r.verktyg is not None and (r.verktyg_till < 0 or bild % r.bilder < r.verktyg_till):
            spec = (r.verktyg, spec[1] if spec else 1, 0, 0) if r.verktyg else None
        if plats == "andra" and r.andra is not None:
            spec = (r.andra, spec[1] if spec else 1 if getattr(sk.matt, "namn", "") == "pyssling" else 1.28, 0, 0) if r.andra else None
        if plats in ("verktyg", "andra", "rygg" if f.hall == "bar" else "") and 0 <= r.tappar <= bild % r.bilder:
            spec = None
        if plats == "vara" and vara:
            spec = (vara, 1.0, 0, 0)
        if spec is None or (plats in ("mes", "rem") and not vara and not f.mes):
            continue
        namn, skala, ox, oy = spec
        img, px, py = rigg.bild(namn)
        m = _mul(_mul(bas, p.matris(sk.plats.get(plats, plats))), lokal(ox, oy, 0, skala / ZOOM, skala / ZOOM))
        m = _mul(m, (1, 0, 0, 1, -px, -py))
        _klistra(ut, img, m, 0.80 if plats.startswith(("armB", "benB")) and vy == "sida" else 1.0)


def _klistra(ut, img, m, ton):
    a, b, c, d, tx, ty = m
    det = a * d - b * c
    if abs(det) < 1e-6:
        return
    horn = [(a * x + c * y + tx, b * x + d * y + ty) for x, y in ((0, 0), (img.width, 0), (0, img.height), (img.width, img.height))]
    x0, y0 = math.floor(min(h[0] for h in horn)), math.floor(min(h[1] for h in horn))
    x1, y1 = math.ceil(max(h[0] for h in horn)), math.ceil(max(h[1] for h in horn))
    if x1 <= x0 or y1 <= y0:
        return
    ia, ib, ic, id_ = d / det, -b / det, -c / det, a / det
    ix = ia * (x0 - tx) + ic * (y0 - ty)
    iy = ib * (x0 - tx) + id_ * (y0 - ty)
    if ton != 1.0:
        r, g, bl, al = img.split()
        img = Image.merge("RGBA", [k.point(lambda v: int(v * ton)) for k in (r, g, bl)] + [al])
    lager = img.convert("RGBa").transform((x1 - x0, y1 - y0), Image.Transform.AFFINE, (ia, ic, ix, ib, id_, iy), Image.Resampling.BICUBIC).convert("RGBA")
    dx, dy = max(0, -x0), max(0, -y0)
    if dx >= lager.width or dy >= lager.height or x0 >= ut.width or y0 >= ut.height:
        return
    ut.alpha_composite(lager.crop((dx, dy, min(lager.width, ut.width - x0), min(lager.height, ut.height - y0))), (max(0, x0), max(0, y0)))
