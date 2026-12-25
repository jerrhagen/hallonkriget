"""
En liten modell av ett ekipage, för alla vyer utom den från sidan. Allt har en plats i tre led, och ritas i samma
tusch som annars fast vridet: x framåt, z åt den sida vi ser från sidan, y uppåt. Måtten är sidovyns och framifrånvyns.

En vy heter efter vart nosen pekar i bild: f45 är 45 grader nedåt (mot oss), b22 är 22 grader uppåt, och fram och bak är rakt. Speglad blir den åt
vänster. Ekipaget står med fötternas punkt mitt på den närmaste hjulsidan från sidan och mitt under sig framifrån.
Från sidan är det bara halva vägen dit: då flyttar sig varken hjulen eller den som kör när bilden byts mot sidovyn.
"""
from __future__ import annotations

import math

from people.docka import Pose
from people.dockstil import Duk, ljusare, mjuk, morkare

TAU = math.tau
LUTNING = 0.42                 # så mycket av djupet på marken som syns. Måste vara detsamma som Wagon.Depth
VINKLAR = {"f10": 10, "f22": 22, "f45": 45, "f68": 68, "fram": 90, "b10": -10, "b22": -22, "b45": -45, "b68": -68, "bak": -90}


class Vinkel:
    """Hur modellen är vriden i en vy. halv är halva spårvidden. grader: vridningen på marken i stället för i bild (djuren, djursnett.py)."""

    def __init__(self, vy: str, halv: float, grader: float | None = None, lut: float = LUTNING):
        self.vy, self.halv, self.lut = vy, halv, lut
        v = math.atan2(math.sin(math.radians(VINKLAR[vy])), math.cos(math.radians(VINKLAR[vy])) * lut) if grader is None else math.radians(grader)
        self.cos, self.sin = math.cos(v), math.sin(v)
        self.mot = self.sin > 0          # kommer emot oss: nosen syns

    def p(self, x: float, z: float, y: float, *horn) -> tuple:
        return (x * self.cos - z * self.sin, self.lut * (x * self.sin + (z - self.halv / 2) * self.cos) - y, *horn)

    def djup(self, x: float, z: float) -> float:
        """Hur nära oss en punkt är: det som är närmast ritas sist."""
        return x * self.sin + z * self.cos

    def ordna(self, var: dict) -> list:
        """Platserna i ritordning, det som är längst bort först. var: plats eller lista av platser med komma emellan -> (x, z)."""
        return [q for k in sorted(var, key=lambda k: self.djup(*var[k])) for q in k.split(",")]

    def fram(self, a: float) -> tuple[float, float]:
        """a steg framåt, i bild."""
        return a * self.cos, self.lut * a * self.sin

    def riktning(self, grader: float) -> tuple[float, float]:
        """
        Något som från sidan är vridet så många grader från lodrätt (medsols, som i en pose): vridningen i bild och hur långt det ser ut.
        """
        a = math.radians(grader)
        x, y = math.sin(a) * self.cos, self.lut * math.sin(a) * self.sin - math.cos(a)
        return math.degrees(math.atan2(x, -y)), math.hypot(x, y)

    def skiva(self) -> tuple[float, float, float, float]:
        """
        En rund skiva längs ekipaget (ett hjul) blir en oval i bild: vrid, skala x, skala y och vrid igen. Den sista vridningen är hjulets
        egen, så att ekrarna går runt i ovalen.
        """
        a, b, d = self.cos, self.lut * self.sin, 1.0
        # Matrisen [[a, 0], [b, d]] = R(t1) · diag(s1, s2) · R(t2)
        e, f, g, h = (a + d) / 2, (a - d) / 2, b / 2, b / 2
        q, r = math.hypot(e, h), math.hypot(f, g)
        a1, a2 = math.atan2(g, f), math.atan2(h, e)
        return math.degrees((a2 + a1) / 2), q + r, q - r, math.degrees((a2 - a1) / 2)


def hall_ihop(pts) -> list:
    """Det minsta skal som rymmer alla punkterna, medsols i bild."""
    q = sorted({(round(p[0], 3), round(p[1], 3)) for p in pts})

    def halva(rad):
        ut = []
        for p in rad:
            while len(ut) > 1 and (ut[-1][0] - ut[-2][0]) * (p[1] - ut[-2][1]) - (ut[-1][1] - ut[-2][1]) * (p[0] - ut[-2][0]) <= 0:
                ut.pop()
            ut.append(p)
        return ut[:-1]
    return halva(q) + halva(q[::-1])


def rundad(w: float, y0: float, y1: float, r: float, r0: float | None = None) -> list:
    """Ett tvärsnitt (z, y): w halva bredden, r rundningen upptill och r0 nertill."""
    r0 = 1.0 if r0 is None else r0
    ut = []
    for zz, yy, rr, a0 in ((w, y1, r, 0), (-w, y1, r, 90), (-w, y0, r0, 180), (w, y0, r0, 270)):
        for i in range(6):
            a = math.radians(a0 + 18 * i)
            ut.append((zz - math.copysign(rr, zz) + rr * math.cos(a), yy + (-rr if yy == y1 else rr) + rr * math.sin(a)))
    return ut


class Rit(Vinkel):
    """Modellen på en duk. flytt är den punkt i bild som dukens mitt står på, för det som är för stort för en duk (skrindan)."""

    def __init__(self, vy: str, halv: float, c: Duk, flytt: tuple = (0, 0), grader: float | None = None, lut: float = LUTNING):
        super().__init__(vy, halv, grader, lut)
        self.c, self.flytt = c, flytt

    def p(self, x: float, z: float, y: float, *horn) -> tuple:
        q = super().p(x, z, y, *horn)
        return (q[0] - self.flytt[0], q[1] - self.flytt[1], *q[2:])

    def sida(self, z: float, pts) -> list:
        """(x, y) på en yta längs ekipaget."""
        return [self.p(q[0], z, q[1], *q[2:]) for q in pts]

    def tvars(self, x: float, pts) -> list:
        """(z, y) på en yta tvärs över det."""
        return [self.p(x, q[0], q[1], *q[2:]) for q in pts]

    def ovan(self, y: float, pts) -> list:
        """(x, z) på en vågrät yta."""
        return [self.p(q[0], q[1], y, *q[2:]) for q in pts]

    def stang(self, a, b, bredd: float, farg: str, ink: float = 1.1) -> None:
        self.c.band([self.p(*a), self.p(*b)], bredd, farg, ink)

    def skaft(self, a, b, bredd: float, farg: str) -> None:
        self.c.skaft(self.p(*a), self.p(*b), bredd, farg)

    def lada(self, x0, x1, z0, z1, y0, y1, farg: str, ink: float = 1.6, monster=None, tak: float = 0.2) -> None:
        """En låda: ovansidan ljusast, gaveln som syns i halvskugga, och långsidan mot oss."""
        c, gavel = self.c, x1 if self.mot else x0
        c.form(self.ovan(y1, [(x0, z0, 1), (x1, z0, 1), (x1, z1, 1), (x0, z1, 1)]), ljusare(farg, tak), ink * 0.8, skugga=0)
        for yta, ton in ((self.tvars(gavel, [(z0, y0, 1), (z0, y1, 1), (z1, y1, 1), (z1, y0, 1)]), morkare(farg, 0.1) if self.cos > abs(self.sin) else farg),
                         (self.sida(z1, [(x0, y0, 1), (x0, y1, 1), (x1, y1, 1), (x1, y0, 1)]), farg if self.cos > abs(self.sin) else morkare(farg, 0.12))):
            c.form(yta, ton, ink, monster=monster, skugga=0.12)

    def kropp(self, snitt: list, farg: str, ink: float = 1.8, skugga: float = 0.2, kant: bool = True) -> list:
        """
        En rundad kropp längs ekipaget. snitt: (x, [(z, y), ...]) bakifrån och framåt. Skalet runt alla snitten, och änden mot oss
        som en egen yta. Svaret är skalet.
        """
        c = self.c
        skal = hall_ihop([self.p(x, z, y) for x, s in snitt for z, y in s])
        c.form(skal, farg, ink, skugga=skugga)
        if kant:
            x, s = snitt[-1] if self.mot else snitt[0]
            ande = self.tvars(x, s)
            c.yta(ande, ljusare(farg, 0.12))
            c.kontur(ande, ink * 0.55)
        return skal

    def klot(self, *delar) -> list:
        """
        Skalet runt några ellipsoider (x, z, y, rx, rz, ry): en hästkropp, ett höfång. Svaret är en form att måla.
        """
        ut = []
        for x, z, y, rx, rz, ry in delar:
            cx, cy = self.p(x, z, y)[:2]
            ax, ay = (rx * self.cos, -rz * self.sin, 0.0), (self.lut * rx * self.sin, self.lut * rz * self.cos, -ry)
            xx, yy, xy = sum(a * a for a in ax), sum(a * a for a in ay), sum(a * b for a, b in zip(ax, ay))
            for i in range(28):
                a = TAU * i / 28
                dx, dy = math.cos(a), math.sin(a)
                n = math.sqrt(xx * dx * dx + 2 * xy * dx * dy + yy * dy * dy)
                ut.append((cx + (xx * dx + xy * dy) / n, cy + (xy * dx + yy * dy) / n))
        return hall_ihop(ut)

    def rund(self, x: float, z: float, y: float, r: float, n: int = 26) -> list:
        """En skiva längs ekipaget."""
        return [self.p(x + r * math.cos(TAU * i / n), z, y + r * math.sin(TAU * i / n)) for i in range(n)]

    def rund_tvars(self, x: float, z: float, y: float, r: float, ry: float | None = None, n: int = 20) -> list:
        """En skiva tvärs över det: lyktan, änden på en stock."""
        ry = r if ry is None else ry
        return [self.p(x, z + r * math.cos(TAU * i / n), y + ry * math.sin(TAU * i / n)) for i in range(n)]

    def bage(self, rad: list, z0: float, z1: float, farg: str, inuti: str, ink: float = 1.5) -> None:
        """En böjd plåt: raden (x, y) dragen från z0 till z1. Undersidan, där den syns, målas i sin egen färg."""
        a, b = [self.p(x, z0, y)[:2] for x, y in rad], [self.p(x, z1, y)[:2] for x, y in rad]
        ytor: list[tuple[bool, list]] = []
        for i in range(len(rad) - 1):
            ut = (a[i + 1][0] - a[i][0]) * (b[i][1] - a[i][1]) - (a[i + 1][1] - a[i][1]) * (b[i][0] - a[i][0]) > 0
            if not ytor or ytor[-1][0] != ut:
                ytor.append((ut, [i]))
            ytor[-1][1].append(i + 1)
        for ut, k in sorted(ytor, key=lambda q: q[0]):
            q = mjuk([a[i] for i in k], closed=False) + mjuk([b[i] for i in k], closed=False)[::-1]
            self.c.yta(q, farg if ut else inuti)
            self.c.kontur(q, ink)

    def dack(self, x: float, z: float, r: float, w: float, farg: str, ran: str | None = None, klackar: int = 18, ink: float = 1.6) -> None:
        """Slitbanan på ett hjul, w bred. Sidan mot oss läggs på av hjulet som snurrar."""
        c, z0, z1 = self.c, z - w / 2, z + w / 2
        kant = r - min(1.6, w * 0.2)
        c.form(hall_ihop(self.rund(x, z0, r, kant) + self.rund(x, z0 + w * 0.2, r, r) + self.rund(x, z1 - w * 0.2, r, r) + self.rund(x, z1, r, kant)), farg, ink, skugga=0)
        if ran:
            for i in range(klackar):
                a = TAU * (i + 0.5) / klackar
                # Bara de klackar som är på den sida av hjulet som vi ser: framåt eller bakåt, och lite uppåt
                if math.cos(a) * self.sin + self.lut * math.sin(a) <= 0.12:
                    continue
                pp = [self.p(x + r * math.cos(a + d), zz, r + r * math.sin(a + d)) for zz, d in ((z0 + 0.6, 0.10), (z, -0.06), (z1 - 0.6, 0.10))]
                c.strek(pp, 1.5, ran, spets=False)


def ritare(vy: str, halv: float, mitt: tuple | None = None):
    """Gör en ritfunktion f(r, c) till en del i vyn. mitt: (x, z) som duken står över, annars ekipagets mitt."""
    flytt = Vinkel(vy, halv).p(*mitt, 0)[:2] if mitt else (0, 0)

    def rita(f):
        def pa_duk(c: Duk):
            f(Rit(vy, halv, c, flytt), c)
        pa_duk.flytt = flytt
        return pa_duk
    return rita


def hjulben(delar: dict, m: Vinkel, k: str, x: float, z: float, r: float, bild: str) -> None:
    """Ett hjul som rullar: benet k i navet, och k + "s" som snurrar i ovalen. z är sidan mot oss."""
    delar[k] = (None, m.p(x, z, r)[:2], None)
    delar[k + "s"] = (k, m.p(x, z, r)[:2], bild)


def rulla(p: Pose, m: Vinkel, k: str, grader: float) -> None:
    v1, sx, sy, v2 = m.skiva()
    p.vrid(k, v1)
    p.skala(k, sx, sy)
    p.vrid(k + "s", v2 + grader)


def flytta(p: Pose, m: Vinkel, ben: str, a: float) -> None:
    """Benet a steg framåt, dit ekipaget är vänt."""
    dx, dy = m.fram(a)
    p.v[ben][1] += dx
    p.v[ben][2] += dy


__all__ = ["LUTNING", "Rit", "VINKLAR", "Vinkel", "flytta", "hall_ihop", "hjulben", "ritare", "rulla", "rundad"]
