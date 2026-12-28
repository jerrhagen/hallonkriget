"""
Tecknen för platserna och för det Algot och Holger kan göra (F54): plats_<id> ur data/platser.json och knep_<id> ur
data/gubbarna.json. I samma bläck och akvarell som gränssnittets andra symboler. 128 px, visade i 21-38 px.
"""
from __future__ import annotations

import math

from goods import varor
from goods.pensel import STRECK, Ikon, oval, stav


def skolklocka(c: Ikon) -> None:
    # Handklockan från småskolan: mässing och svarvat skaft, mitt i ett slag.
    with c.group("rotate(28 64 64)"):
        c.form("M56,6 C52,18 54,28 57,40 L71,40 C74,28 76,18 72,6 Z", "#8a5230", skugga=(-6, 0))
        c.form(oval(64, 104, 9, 9), "#6b5330", 3.0, skugga=None)
        c.form("M50,40 L78,40 C82,62 88,80 102,96 C78,106 50,106 26,96 C40,80 46,62 50,40 Z", "#d8a83e", skugga=(-10, -5))
        c.streck("M32,92 Q64,102 96,92", STRECK)
    for d in ("M10,52 Q4,68 12,84", "M110,22 Q122,30 124,46"):
        c.streck(d, 5)


def vedmangel(c: Ikon) -> None:
    # Algots tvättmangel: två ljusa valsar i en mörk ställning, handtaget överst och det röda hjulet, och ett vedträ på väg ut.
    c.form("M38,2 L70,2 L70,10 L38,10 Z", "#b9432f", 3.0, skugga=None)
    c.form("M12,14 L98,14 L98,92 L12,92 Z", "#5b544d", skugga=(0, -5))
    for a, b in (((18, 86), (6, 124)), ((90, 86), (100, 124))):
        c.form(stav(a, b, 13), "#5b544d", skugga=(-4, 0))
    for y in (20, 56):
        c.form(f"M10,{y} L98,{y} Q106,{y + 15} 98,{y + 30} L10,{y + 30} Q2,{y + 15} 10,{y} Z", "#f3e4bd", skugga=(0, -9))
    c.form("M20,42 L50,46 L46,68 L16,64 Z", "#8a5230", 3.4, skugga=(0, -6))
    c.form(oval(17, 53, 7, 12), "nytt_tra", 3.2, skugga=None)
    c.form(oval(94, 90, 30, 30), "#b9432f", skugga=(-7, -6))
    c.form(oval(94, 90, 18, 18), "prastkrage", 3.0, skugga=None)
    c.streck([(94, 72), (94, 108)], 6, "#b9432f", spets=False)
    c.streck([(76, 90), (112, 90)], 6, "#b9432f", spets=False)
    c.form(oval(94, 90, 6, 6), "#5b544d", 2.4, skugga=None)


def visselpipa(c: Ikon) -> None:
    # En pipa av plåt i en rem, och ljudet ur den.
    c.streck("M30,60 C6,30 40,4 70,14 C92,20 88,40 74,44", 5, "#7d2b1e")
    c.form("M46,48 L116,48 L116,68 L84,70 C84,96 70,112 48,112 C26,112 14,98 14,80 C14,62 28,48 46,48 Z", "plat", skugga=(-9, -8))
    c.form(oval(48, 80, 13, 13), "#5a5f60", 3.0, skugga=None)
    c.form("M80,48 L94,48 L90,58 L80,58 Z", "morker", 2.4, skugga=None)
    for a, b in (((92, 36), (98, 22)), ((108, 38), (120, 26))):
        c.streck([a, b], 5)


def termos(c: Ikon) -> None:
    # Den rutiga termosen, med muggen bredvid.
    c.form("M22,30 L64,30 L66,114 L20,114 Z", "falurott", skugga=(-10, 0))
    for y in (48, 72, 96):
        c.streck([(22, y), (64, y)], 3.4, "halmgult_ljus", spets=False)
    for x in (34, 50):
        c.streck([(x, 32), (x, 113)], 3.0, "#5b2018", spets=False)
    c.form("M28,10 L58,10 L61,30 L25,30 Z", "prastkrage", skugga=(-7, 0))
    c.form("M78,78 L116,78 L112,114 L82,114 Z", "prastkrage", skugga=(-7, -3))
    c.form(oval(97, 78, 19, 6), "#5b3524", 3.0, skugga=None)
    for x in (90, 104):
        c.streck(f"M{x},66 Q{x - 7},58 {x},50 Q{x + 6},42 {x},34", 3.4, "gratt_tra")


def hallplats(c: Ikon) -> None:
    # Stolpen vid vägen, med mjölkpallens krukor under.
    c.form(stav((34, 122), (34, 14), 9), "gratt_tra", skugga=(-3, 0))
    c.form("M34,10 L112,10 L112,50 L34,50 Z", "halmgult", skugga=(-6, -6))
    c.form("M50,24 L94,24 L100,32 L100,42 L50,42 Z", "bla_farg", 2.8, skugga=None)
    for x in (62, 88):
        c.form(oval(x, 42, 5.5), "morker", 2.0, skugga=None)
    for x in (70, 98):
        c.form(f"M{x - 12},122 L{x - 12},92 L{x - 6},80 L{x + 6},80 L{x + 12},92 L{x + 12},122 Z", "plat", 3.2, skugga=(-6, 0))


def dragspel(c: Ikon) -> None:
    # Bälgen halvt utdragen, och knapparna på båda sidorna.
    c.form("M8,34 L38,26 L38,110 L8,102 Z", "falurott", skugga=(-6, -4))
    c.form("M90,26 L120,34 L120,102 L90,110 Z", "falurott", skugga=(-8, -4))
    for i, x in enumerate(range(38, 90, 13)):
        c.form([(x, 28 if i % 2 else 34), (x + 13, 34 if i % 2 else 28), (x + 13, 102 if i % 2 else 108), (x, 108 if i % 2 else 102)],
               "knutvirke" if i % 2 else "bjorkvitt", 2.8, skugga=(-4, 0))
    for y in (48, 64, 80):
        c.prick(22, y, 5)
        c.prick(106, y, 5)


def kvarndamm(c: Ikon) -> None:
    # Vattenhjulet, med dammen under.
    c.form(oval(64, 54, 46), "#8a5230", skugga=(-8, -7))
    c.form(oval(64, 54, 31), "papper", 3.0, skugga=None)
    for i in range(4):
        v = math.pi * i / 4
        x, y = 44 * math.cos(v), 44 * math.sin(v)
        c.form(stav((64 - x, 54 - y), (64 + x, 54 + y), 8), "nytt_tra", 2.8, skugga=None)
    c.form(oval(64, 54, 9), "gratt_tra", 3.0, skugga=None)
    c.form("M4,88 Q18,78 34,88 Q50,98 64,88 Q80,78 94,88 Q110,98 124,88 L122,122 L6,122 Z", "bla_farg", skugga=(0, -8))
    c.streck("M18,106 Q32,98 46,106", 4, "bjorkvitt")
    c.streck("M74,108 Q88,100 102,108", 4, "bjorkvitt")


def jakttorn(c: Ikon) -> None:
    # Fyra ben, en låda med glugg och papp på taket.
    for a, b in (((36, 60), (20, 122)), ((92, 60), (108, 122))):
        c.form(stav(a, b, 9), "#8a5230", skugga=(-3, 0))
    c.streck([(30, 86), (102, 112)], 5)
    c.streck([(98, 86), (26, 112)], 5)
    c.form("M28,38 L100,38 L98,68 L30,68 Z", "gratt_tra", skugga=(-6, -4))
    c.form("M46,44 L82,44 L82,56 L46,56 Z", "morker", 2.6, skugga=None)
    c.form("M16,40 L64,8 L112,40 Z", "takpapp", skugga=(-6, -5))


def dansbana(c: Ikon) -> None:
    # Kulörta lyktor på en lina, och en not. Själva banan är bara brädor när den är så här liten.
    c.streck("M4,20 Q64,46 124,14", 5)
    for x, y, r, farg in ((34, 66, 25, "falurott"), (92, 58, 22, "halmgult")):
        c.form(oval(x, y, r, r * 1.12), farg, skugga=(-7, -5))
        for d in (-.45, .45):
            c.streck(f"M{x + d * r},{y - r} Q{x + d * r * 1.7},{y} {x + d * r},{y + r}", 2.8, spets=False)
        c.form([(x - 9, y - r * 1.12 - 6), (x + 9, y - r * 1.12 - 6), (x + 9, y - r * 1.12 + 3), (x - 9, y - r * 1.12 + 3)], "#5b3c36", 2.6, skugga=None)
    c.streck([(78, 114), (78, 90), (112, 84), (112, 107)], 6)
    c.form(oval(70, 115, 10, 7), "morker", 2.4, skugga=None)
    c.form(oval(104, 108, 10, 7), "morker", 2.4, skugga=None)


def abborre(c: Ikon) -> None:
    # Rökt och gyllenbrun, med ränderna kvar och ett snöre om stjärten.
    with c.group("rotate(-24 64 64)"):
        c.form("M92,64 L122,42 L116,64 L122,88 Z", "#9a4a22", skugga=(-4, -3))
        c.form("M34,48 L46,24 L58,36 L68,28 L78,46 Z", "#9a4a22", 3.2, skugga=(-3, -3))
        c.form("M4,66 C18,38 62,34 100,60 L100,70 C64,94 20,92 4,66 Z", "#cf8a36", skugga=(-3, -11))
        for x in (44, 60, 76):
            c.streck(f"M{x},47 Q{x + 5},58 {x},68", 5, "#7a3f1c")
        c.streck("M30,48 Q38,64 30,82", STRECK)
        c.form(oval(19, 62, 5.4), "prastkrage", 2.6, skugga=None)
        c.prick(19, 62, 2.4)
        c.streck([(97, 55), (97, 75)], 6, "prastkrage", spets=False)
    for x in (92, 108):
        c.streck(f"M{x},34 Q{x - 7},25 {x},16 Q{x + 6},9 {x},2", 3.4, "gratt_tra")


def smallare(c: Ikon) -> None:
    # Den randiga påsen från kiosken, med smällarna uppstickande.
    for x, topp, lut in ((38, 20, -8), (62, 10, 2), (86, 22, 10)):
        with c.group(f"rotate({lut} {x} 60)"):
            c.streck(f"M{x},{topp + 6} Q{x + 7},{topp - 4} {x + 3},{topp - 12}", 4)
            c.form([(x - 11, topp + 6), (x + 11, topp + 6), (x + 11, 70), (x - 11, 70)], "falurott", 3.4, skugga=(-5, 0))
    c.form("M18,50 L30,56 L42,49 L54,56 L66,49 L78,56 L90,49 L104,54 L98,120 L26,120 Z", "prastkrage", skugga=(-9, 0))
    for x in (40, 61, 82):
        c.streck([(x, 59), (x + (61 - x) * .08, 117)], 8, "bla_farg", spets=False)


# Platsen i listan är fröet: nya läggs sist.
TECKEN = [
    ("plats_kvarndammen", kvarndamm), ("plats_hallplatsen", hallplats), ("plats_dansbanan", dansbana), ("plats_jakttornet", jakttorn),
    ("knep_skolklockan", skolklocka), ("knep_vedslungan", vedmangel), ("knep_visselpipan", visselpipa), ("knep_termosen", termos),
    ("knep_rokt_abborre", abborre), ("knep_smallare", smallare), ("knep_dragspelet", dragspel)]

ZOOMS = (1,)


def build() -> dict[str, str]:
    return {namn: varor.rita(f, 7900 + 13 * i) for i, (namn, f) in enumerate(TECKEN)}
