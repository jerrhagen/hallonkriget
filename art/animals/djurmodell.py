"""
Det som djuren snett framifrån och snett bakifrån (f45 och b45) delar på. Djuren själva står i djursnett.py.

Djuret är en liten modell i tre led, som ekipagen i snett.py: x framåt och y uppåt som i sidovyn, z åt den sida vi ser från sidan.
Samma ritkod ger båda vyerna. Rörelserna räknas ut ur sidovyns av ur_sidan: varje del sitter där den sitter från sidan, och har en
plats i sidled (Sort.z). Ben, svansar och halsar är pinnar som vrids och kortas (Sort.pinnar), resten vrids i bild.
"""
from __future__ import annotations

import math
from dataclasses import dataclass, field

from animals.modell import Rit, Vinkel, hall_ihop
from people.docka import Pose
from people.dockstil import Duk

TAU = math.tau
SNETT = {"f45": 45, "b45": -45}
LUT = 0.30          # så mycket av djupet på marken som syns. Mindre än för det som har hjul: djuren är ritade nästan rakt från sidan och framifrån.


@dataclass
class Sort:
    """
    Ett slags djur snett. z: del -> plats i sidled. delar(vy, *färger): del -> ritfunktion f(r, c), eller benet() för sidovyns egen del.
    ordning: vy -> platserna i ritordning. pinnar: del -> vart den pekar från sidan, i grader medsols från rakt upp.
    """
    z: dict
    delar: object
    ordning: dict
    pinnar: dict = field(default_factory=dict)
    pekar: dict = field(default_factory=dict)       # som pinnar, för det som inte ska kortas (ett huvud på sin hals). Annars framåt, 90
    bredd: float = 20           # skuggans bredd framifrån
    skala: float = 1.0          # så mycket större än det är ritat (suggan)


def vinkel(vy: str) -> Vinkel:
    return Vinkel(vy, 0, SNETT[vy], LUT)


class Djur(Rit):
    """Det som ritar ett djur på en duk, i djurets eget rum."""

    def __init__(self, vy: str, c: Duk):
        super().__init__(vy, 0, c, (0, 0), SNETT[vy], LUT)

    def syns(self, x: float, z: float, y: float = 0.0) -> float:
        """Hur mycket en yta som är vänd åt (x, z, y) är vänd mot oss: 1 rakt mot, under noll bort."""
        return x * self.sin + z * self.cos + 0.35 * y


def stjarna(skal: list, n: int = 56) -> list:
    """Konturen runt flera skal som sitter ihop, sedd inifrån mitten: den får svanka och smalna av, som ett skal runt alla inte får."""
    alla = [p for q in skal for p in q]
    mx, my = sum(p[0] for p in alla) / len(alla), sum(p[1] for p in alla) / len(alla)
    ut = []
    for i in range(n):
        dx, dy = math.cos(TAU * i / n), math.sin(TAU * i / n)
        langst = 0.0
        for q in skal:
            for (ax, ay), (bx, by) in zip(q, q[1:] + q[:1]):
                a, b = (ax - mx) * dy - (ay - my) * dx, (bx - mx) * dy - (by - my) * dx
                if (a > 0) != (b > 0):
                    k = a / (a - b)
                    langst = max(langst, (ax + (bx - ax) * k - mx) * dx + (ay + (by - ay) * k - my) * dy)
        ut.append((mx + langst * dx, my + langst * dy))
    return ut


def runt(r: Djur, *klot) -> list:
    """Konturen runt klot (x, z, y, rx, rz, ry) som sitter ihop i tur och ordning."""
    if len(klot) == 1:
        return r.klot(*klot)
    return stjarna([r.klot(a, b) for a, b in zip(klot, klot[1:])])


def slang(r: Djur, punkter: list, bredder: list) -> list:
    """En svans, ett horn eller en hals: en slang med den bredden i bild, längs (x, z, y)."""
    q = [r.p(*p)[:2] for p in punkter]
    va, ho = [], []
    for i, (x, y) in enumerate(q):
        (ax, ay), (bx, by) = q[max(0, i - 1)], q[min(len(q) - 1, i + 1)]
        n = math.hypot(bx - ax, by - ay) or 1
        b = bredder[i] / 2
        va.append((x - (by - ay) / n * b, y + (bx - ax) / n * b))
        ho.append((x + (by - ay) / n * b, y - (bx - ax) / n * b))
    return va + ho[::-1]


class Kropp:
    """En kropp av tvärsnitt längs ryggen: (x, mitten i höjdled, halva höjden, halva bredden), bakifrån och framåt."""

    def __init__(self, *snitt):
        self.snitt = snitt

    def pa(self, x: float) -> tuple[float, float, float]:
        s = self.snitt
        if x <= s[0][0]:
            return s[0][1:]
        for a, b in zip(s, s[1:]):
            if x <= b[0]:
                k = (x - a[0]) / (b[0] - a[0])
                k = k * k * (3 - 2 * k) * 0.4 + k * 0.6
                return tuple(p + (q - p) * k for p, q in zip(a[1:], b[1:]))
        return s[-1][1:]

    def punkt(self, r: Djur, x: float, grader: float) -> tuple[float, float]:
        """En punkt på ytan. 0 är rakt ut åt den sida vi ser från sidan, 90 ryggen, 180 andra sidan, -90 buken."""
        y, h, b = self.pa(x)
        a = math.radians(grader)
        return r.p(x, b * math.cos(a), y + h * math.sin(a))[:2]

    def skal(self, r: Djur) -> list:
        """Konturen runt tvärsnitten."""
        ringar = [[r.p(x, b * math.cos(TAU * i / 24), y + h * math.sin(TAU * i / 24))[:2] for i in range(24)] for x, y, h, b in self.snitt]
        return stjarna([hall_ihop(a + b) for a, b in zip(ringar, ringar[1:])])

    def yta(self, r: Djur, punkter, ut: float = 0.0, s: int = 1) -> list:
        """
        En fläck eller en vinge från sidovyn, (x, y) med y uppåt, lagd på kroppens yta. Det som sticker upp över ryggen går över till andra
        sidan. ut: så långt utanför ytan. s: -1 för andra sidan.
        """
        svar, tat = [], []
        for a, b in zip(punkter, [*punkter[1:], punkter[0]]):       # tätt mellan hörnen, så att kanten följer rundningen
            n = max(1, round(math.dist(a[:2], b[:2]) / 7))
            tat += [a, *((a[0] + (b[0] - a[0]) * i / n, a[1] + (b[1] - a[1]) * i / n) for i in range(1, n))]
        for x, y, *horn in tat if len(punkter) > 5 else punkter:
            m, h, b = self.pa(x)
            a = (y - m) / h
            v = math.asin(max(-1.0, min(1.0, a))) + max(0.0, a - 1) * 1.2 - max(0.0, -1 - a) * 1.2
            svar.append((*r.p(x, s * (b + ut) * math.cos(v), m + (h + ut) * math.sin(v))[:2], *horn))
        return svar

    def ring(self, r: Djur, x: float, fran: float = -90, till: float = 90, steg: int = 9, lut: float = 0.0) -> list:
        """Den del av ett band runt kroppen som syns mellan två vinklar. lut: så mycket längre bak bandet är nertill."""
        ut = []
        for i in range(steg + 1):
            g = fran + (till - fran) * i / steg
            y, h, b = self.pa(x)
            a = math.radians(g)
            if math.cos(a) / b * r.cos + 0.35 * math.sin(a) / h > -0.004:
                ut.append(r.p(x - lut * (1 - math.sin(a)) / 2, b * math.cos(a), y + h * math.sin(a))[:2])
        return ut


def benet(fot: float = 0.88, ner: float = 0.2):
    """Sidovyns egen del, skevad så att det som pekar framåt (en tass, en klöv) pekar lite neråt i bild, eller uppåt bakifrån."""
    def ny(r: Djur, c: Duk, sidans, x: float):
        s = 1 if r.mot else -1
        with c.group(f"translate({x} 0) matrix({fot} {s * ner} 0 1 0 0) translate({-x} 0)"):
            sidans(c)
    ny.sidans = True
    return ny


def ur_sidan(rita, sort: Sort):
    """Rörelsen snett, ur den från sidan."""
    def snett(p: Pose, t: float) -> None:
        q, m = Pose(p.sk, "sida"), vinkel(p.vy)
        rita(q, t)
        for ben in p.b:
            if ben not in q.b:
                continue
            x, y = q.punkt(ben)
            a, b, c, d, *_ = q.matris(ben)
            rot, sx, sy = math.degrees(math.atan2(b, a)), math.hypot(a, b), math.hypot(c, d)
            if ben in sort.pinnar:
                vila = sort.pinnar[ben]
                v0, l0 = m.riktning(vila)
                v1, l1 = m.riktning(vila + rot)
                vrid, langd = (v1 - v0 + 180) % 360 - 180, l1 / l0
            else:
                fram = sort.pekar.get(ben, 90)
                (v0, _), (v1, _), langd = m.riktning(fram), m.riktning(fram + rot), 1.0
                vrid = (v1 - v0 + 180) % 360 - 180
            px, py = m.p(x, sort.z.get(ben, 0), -y)[:2]
            stall(p, ben, px, py, vrid, sx, sy * langd)
    return snett


def stall(p: Pose, ben: str, x: float, y: float, rot: float, sx: float = 1, sy: float = 1) -> None:
    """Ställer benet i djurets rum. Föräldern får vara vriden men inte skalad."""
    forr, x0, y0 = p.b[ben]
    if forr is None:
        p.v[ben] = [rot, x - x0, y - y0, sx, sy]
        return
    a, b, c, d, tx, ty = p.matris(forr)
    n = a * d - b * c
    dx, dy = x - tx, y - ty
    p.v[ben] = [rot - p.global_vridning(forr), (d * dx - c * dy) / n - x0, (a * dy - b * dx) / n - y0, sx, sy]


def lagg_till(rigg, skelett: str, sort: Sort, figurer: dict) -> None:
    """
    De två vyerna till ett skelett. figurer: namn -> (färgerna till sort.delar, {del: ritfunktion} med det som bara den har på sig, eller en funktion av vyn som ger det).
    """
    from animals.vyer import _oval_i_bild
    sk = rigg.skelett[skelett]
    sida = {k: (sk.matt[k][0], -sk.matt[k][1]) for k in sk.ben["sida"]}
    for vy in SNETT:
        m = vinkel(vy)
        fast = sk.matt[vy] = {k: m.p(x, sort.z.get(k, 0), y)[:2] for k, (x, y) in sida.items()}
        # Alla delar hänger på kroppen, utom det som sitter på huvudet: då behöver de inte räkna med varandras skala
        rot = next(k for k, b in sk.ben["sida"].items() if b[0] is None)
        far = {k: None if k == rot else b[0] if b[0] == "huvud" else rot for k, b in sk.ben["sida"].items()}
        sk.ben[vy] = {k: (far[k], fast[k][0] - (fast[far[k]][0] if far[k] else 0), fast[k][1] - (fast[far[k]][1] if far[k] else 0)) for k in [rot, *(q for q in sida if q != rot)]}
        sk.ordning[vy] = sort.ordning[vy]
        forst = {}                  # samma färger ger samma bilder: den första figuren har dem
        for fn, (farger, pa_sig) in figurer.items():
            forst.setdefault(farger, fn)
            f = rigg.figurer[fn]
            plagg = pa_sig(vy) if callable(pa_sig) else pa_sig
            delar, d = {**sort.delar(vy, *farger), **plagg}, f.delar.setdefault(vy, {})
            for k, rita in delar.items():
                if rita is None:
                    continue
                if getattr(rita, "sidans", False):
                    dn, skala, x, y = f.delar["sida"][k]

                    def skevad(c: Duk, rita=rita, sidans=rigg.delar[dn][0], x=sida[k][0], vy=vy):
                        rita(Djur(vy, c), c, sidans, x)
                    d[k] = (rigg.del_(f"{dn}_{vy}", skevad, 60), skala, x, y)
                    continue

                def pa_duk(c: Duk, rita=rita, vy=vy):
                    with c.group(f"scale({sort.skala})"):
                        rita(Djur(vy, c), c)
                d[k] = (rigg.del_(f"{fn if k in plagg else forst[farger]}_{vy}_{k}", pa_duk, 60), 1, -fast[k][0], -fast[k][1])
            a, b = f.skugga / 2, sort.bredd / 2
            v, s1, s2 = _oval_i_bild(a * m.cos, -b * m.sin, LUT * a * m.sin, LUT * b * m.cos)
            x, y = m.p(f.skugga_x, 0, 0)[:2]
            f.skugga_snett[vy] = (round(2 * s1), round(2 * s2), round(v, 1), round(x), round(y - 1))
    for r in rigg.rorelser[skelett].values():
        if set(r.vyer) == {"sida"}:
            continue
        gammal, ny = r.rita, ur_sidan(r.rita, sort)

        def rita(p: Pose, t: float, gammal=gammal, ny=ny):
            (ny if p.vy in SNETT else gammal)(p, t)
        rita.rakt = True
        r.rita, r.vyer = rita, (*r.vyer, *SNETT)
