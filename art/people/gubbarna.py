"""
Det bara Algot och Holger gör (data/platser.json och data/gubbarna.json): hissar vimpeln, ringer i skolklockan, blåser i
visselpipan, bjuder ur termosen, äter en rökt abborre, kastar smällare, spelar dragspel, vevar upp stenen på vedmangeln (bara Algot)
och slåss med käppen när skotten är slut. Allt utom käppen är ritat från sidan, som arbetet vid husen. Rörelserna finns bara i deras
två skelett.

Tecknen (Rorelse.tecken) säger när något hörs eller syns: "klang", "blas", "hall", "tugga" och "kast". Vyn lyssnar i
game/View/PersonView.Gubben.cs. Hissandet och dragspelet går runt, och hörs som arbetet (game/Audio/GameAudio.Strokes.cs). Sakerna i handen ligger inte i folkets ark, utan i platsernas eget (art/platser/saker.py): spelet
läser det bara i en match med platser.
"""
from __future__ import annotations

import math

from people.docka import Pose, Rorelse
from people.dockstil import Duk, morkare, oval, randigt, tvarrandigt

TAU = math.tau
SIDA = ("sida",)
VEM = ("algot", "holger")
SPELMAN = "rund"         # kroppen på den som spelar på dansbanan

MASSING = "#d9a93a"


# --- sakerna de har i handen ----------------------------------------------------

def skolklocka(c: Duk):
    """Handklockan av mässing. Greppet är i skaftet, och klockan pekar uppåt längs det."""
    c.skaft((0, 9), (0, -10), 4.2, "#6b4a30")
    c.form(oval(0, 9.5, 3.4, 2.8), "#6b4a30", 1.1, skugga=0)
    c.strek([(0, -20), (1, -33)], 2.0, "#5c4a2a", spets=False)
    c.form(oval(1, -34, 3.0, 2.8), "#5c4a2a", 1.0, skugga=0)
    c.form([(-4, -11), (4, -11), (8, -19), (10, -27), (15, -32, 1), (-15, -32, 1), (-10, -27), (-8, -19)], MASSING, 1.7, skugga=0.28)
    c.strek([(-5, -15), (-7.5, -26)], 2.0, "#fff3c4", 0.9)
    c.band([(-14.5, -31.4), (0, -30), (14.5, -31.4)], 2.6, "#b98a2a", 0.9)


def visselpipa(c: Duk):
    """Överdomarens visselpipa, i ett rött snöre."""
    c.band([(-5, 2), (-12, 12), (-9, 24), (-1, 27)], 1.7, "#b4473a", 0.7)
    c.form([(-3, -5, 1), (13, -6, 1), (13, -1, 1), (5, 0), (4, 6), (-2, 9), (-8, 6), (-9, 0), (-7, -4)], "#a9b0b4", 1.4, skugga=0.2)
    c.form([(1, -5.4, 1), (6, -5.6, 1), (5, -2.2, 1), (2, -2, 1)], "#3a3d42", 0.7, skugga=0)
    c.form(oval(-2.4, 2.4, 2.6, 2.6), "#d9743c", 0.9, skugga=0)


def termos(c: Duk):
    """Den rutiga termosen. Greppet är på mitten, och halsen pekar uppåt."""
    c.form([(-7, -18, 1), (7, -18, 1), (7.4, 18, 1), (-7.4, 18, 1)], "#c4513f", 1.6, monster=tvarrandigt("#f3e4c4", 9, 1.6, 0.9), skugga=0.22)
    for x in (-3, 3):
        c.strek([(x, -17), (x, 17)], 1.3, "#f3e4c4", 0.85, spets=False)
    c.form([(-7.8, 14, 1), (7.8, 14, 1), (7.8, 19, 1), (-7.8, 19, 1)], "#8d9096", 1.1, skugga=0)
    c.form([(-6, -18, 1), (6, -18, 1), (4.4, -25, 1), (-4.4, -25, 1)], "#a9b0b4", 1.3)
    c.form([(-3.6, -25, 1), (3.6, -25, 1), (3.4, -28.5, 1), (-3.4, -28.5, 1)], "#d9c49a", 1.0, skugga=0)


def rokt_abborre(c: Duk):
    """En gyllenrökt abborre, hållen om stjärten."""
    c.form([(-1, 3), (-7, 12, 1), (0, 9), (7, 12, 1), (1, 3)], "#a8562c", 1.1, skugga=0)
    c.form([(0, 5), (6, -4), (8.6, -15), (5.6, -26), (0, -33), (-4.6, -27), (-6.6, -15), (-4.6, -4)], "#c98a3c", 1.5, skugga=0.25)
    c.form([(-5, -22), (-11.5, -16, 1), (-10, -8, 1), (-5.4, -7)], "#a8562c", 1.0, skugga=0)
    for y in (-8, -13, -18):
        c.strek([(-5.6, y), (3.4, y + 1)], 1.6, "#6d4320", 0.8)
    c.dot(0.4, -27, 1.6, "#2b2119", 0)


def smallarpase(c: Duk):
    """En påse smällare, blå- och vitrandig som från handeln, med stubinen upp ur den."""
    c.form([(-8, -9, 1), (-3, -7, 1), (1, -10, 1), (5, -7, 1), (9, -9.5, 1), (8, 12, 1), (-7, 12, 1)], "#f3ead6", 1.5, monster=randigt("#4f77a5", 5, 2, 0.9), skugga=0.18)
    for x, y in ((-3, -13), (2, -15), (6, -12)):
        c.form([(x - 1.9, y, 1), (x + 1.9, y - 0.6, 1), (x + 1.9, y + 7, 1), (x - 1.9, y + 7, 1)], "#c8452f", 0.9, skugga=0)
        c.strek([(x, y), (x + 2, y - 5)], 1.0, "#3a3029", spets=False)


def dragspel_balg(c: Duk):
    """Halvan med basen, i den bortre handen, och bälgen fram till den andra. Den når precis så långt som handen drar."""
    veck = 5
    ov, ne = [], []
    for i in range(veck * 2 + 1):
        x = i / (veck * 2) * 27
        d = 2.2 if i % 2 else 0.0
        ov.append((x, -15 + d, 1))
        ne.append((x, 15 - d, 1))
    c.form(ov + ne[::-1], "#a43b30", 1.4, skugga=0.18)
    for i in range(1, veck * 2, 2):
        x = i / (veck * 2) * 27
        c.strek([(x, -12.5), (x, 12.5)], 1.2, "#5f1f1a", 0.8, spets=False)
    c.form([(-10, -17, 1), (1, -17, 1), (1, 17, 1), (-10, 17, 1)], "#c8452f", 1.6, skugga=0.2)
    c.band([(-10, -9), (-13, 0), (-10, 9)], 2.4, "#6b4a30", 0.8)


def dragspel(c: Duk):
    """Halvan med tangenterna, i den närmaste handen."""
    c.form([(-4, -18, 1), (8, -18, 1), (8, 18, 1), (-4, 18, 1)], "#c8452f", 1.6, skugga=0.2)
    c.form([(3, -15, 1), (11, -15, 1), (11, 15, 1), (3, 15, 1)], "#fbf6e8", 1.2, skugga=0)
    for y in (-11, -7, -1, 3, 9):
        c.strek([(6.5, y), (11, y)], 2.2, "#2b2622", spets=False)
    c.strek([(-1.5, -14), (-1.5, 14)], 1.4, "#e8c86a", 0.9, spets=False)


def kapp(c: Duk):
    """Käppen, med krycka. Hållen i den smala änden när han slåss."""
    c.skaft((0, 14), (0, -44), 3.4, "#8a5a34")
    c.band([(0, -43), (0.5, -51), (6, -55), (12, -52), (13, -45)], 4.0, "#8a5a34", 1.0)


SAKER = {f.__name__: f for f in (skolklocka, visselpipa, termos, rokt_abborre, smallarpase, dragspel_balg, dragspel, kapp)}


# --- rörelserna -----------------------------------------------------------------

def hissa_vimpel(p: Pose, t: float):
    """Drar i linan hand över hand: den ena handen högst upp när den andra är längst ner."""
    from people.rorelser import na_rel, sta
    a = 0.5 - 0.5 * math.cos(TAU * t)       # 0: F uppe. 1: B uppe
    drag = abs(math.sin(TAU * t))
    sta(p, 14, 5 + 5 * drag)
    p.vrid("kropp", -4 + 7 * drag)
    p.vrid("huvud", -17 - 3 * drag)
    p.vrid("hatt", -2 * drag)
    na_rel(p, "F", 0.56, -0.62 + 1.0 * a)
    na_rel(p, "B", 0.60, 0.38 - 1.0 * a)


def _klocksving(t: float) -> float:
    return math.sin(TAU * t * 3)


def ringa(p: Pose, t: float):
    """Klockan högt upp, och tre rejäla svingar fram och tillbaka."""
    from people.rorelser import na_rel, nyckla, rikta, sta
    a = nyckla(t, (0, 0.0), (0.16, 1.0), (0.86, 1.0), (1.0, 0.0))
    s = _klocksving(max(0.0, min(1.0, (t - 0.14) / 0.74))) * a
    sta(p, 15, 4)
    p.vrid("kropp", -5 * a + 3 * s)
    p.vrid("huvud", -7 * a - 2 * s)
    p.vrid("hatt", 3 * s)
    na_rel(p, "F", 0.34 + 0.44 * a + 0.06 * s, 0.62 - 1.02 * a + 0.16 * s)
    rikta(p, 150 - 88 * a + 58 * s)
    na_rel(p, "B", -0.22, 0.78)


def blasa(p: Pose, t: float):
    """Pipan till munnen, ett djupt andetag, och så blåser han så att hatten lyfter, med armen utsträckt dit de ska."""
    from people.gester import pa_huvudet
    from people.rorelser import na, na_rel, nyckla, rikta, sta
    a = nyckla(t, (0, 0.0), (0.24, 1.0), (0.80, 1.0), (1.0, 0.0))
    blas = nyckla(t, (0, 0.0), (0.24, -0.6), (0.34, 1.0), (0.74, 1.0), (0.82, 0.0), (1.0, 0.0))
    dallr = math.sin(TAU * t * 9) * max(0.0, blas)
    sta(p, 17, 4 + 5 * max(0.0, blas))
    p.vrid("kropp", -7 * a + 17 * max(0.0, blas))
    p.vrid("huvud", -4 * a - 6 * max(0.0, blas) + dallr)
    p.vrid("hatt", -10 * max(0.0, blas) + 2 * dallr)
    x, y = pa_huvudet(p, 1.02, 0.42)
    x0, y0 = p.punkt("armF_o")
    from people.rorelser import armlangd
    L = armlangd(p.sk.matt)
    na(p, "F", x0 + 0.2 * L + (x - 9 - x0 - 0.2 * L) * a, y0 + 0.75 * L + (y - y0 - 0.75 * L) * a)
    rikta(p, 8)
    peka = max(0.0, blas)
    na_rel(p, "B", -0.15 + 1.1 * peka, 0.8 - 0.86 * peka)


def bjuder(p: Pose, t: float):
    """Skruvar inte ens på locket: häller kaffe ur termosen i en kopp och räcker fram den."""
    from people.rorelser import na_rel, nyckla, rikta, sta
    fram = nyckla(t, (0, 0.0), (0.18, 1.0), (0.84, 1.0), (1.0, 0.0))
    hall = nyckla(t, (0, 0.0), (0.18, 0.0), (0.30, 1.0), (0.54, 1.0), (0.64, 0.0), (1.0, 0.0))
    rack = nyckla(t, (0, 0.0), (0.62, 0.0), (0.74, 1.0), (0.86, 1.0), (1.0, 0.0))
    sta(p, 12, 3 + 4 * rack)
    p.vrid("kropp", 3 + 5 * hall + 9 * rack)
    p.vrid("huvud", 9 * hall - 3 * rack)
    na_rel(p, "F", 0.36 + 0.12 * fram - 0.12 * rack, 0.55 - 0.55 * hall - 0.05 * fram)
    rikta(p, 6 + 104 * hall)
    na_rel(p, "B", 0.40 + 0.42 * fram + 0.22 * rack, 0.60 - 0.18 * fram - 0.12 * rack)
    rikta(p, 0, "andra")


def ater_abborre(p: Pose, t: float):
    """Håller fisken om stjärten och äter den med tre tuggor och god aptit."""
    from people.gester import pa_huvudet
    from people.rorelser import armlangd, na, na_rel, nyckla, rikta, sta
    a = nyckla(t, (0, 0.0), (0.18, 1.0), (0.84, 1.0), (1.0, 0.0))
    bett = max(0.0, math.sin(TAU * (t * 4 - 0.72))) * a
    sta(p, 10, 3)
    p.vrid("kropp", -5 * a)
    p.vrid("huvud", -9 * a + 9 * bett)
    p.vrid("hatt", 2 * bett)
    x, y = pa_huvudet(p, 1.0, 0.55)
    x0, y0 = p.punkt("armF_o")
    L = armlangd(p.sk.matt)
    fram = 22 - 9 * bett
    na(p, "F", x0 + 0.3 * L + (x + fram - x0 - 0.3 * L) * a, y0 + 0.7 * L + (y + 13 - y0 - 0.7 * L) * a)
    rikta(p, 20 - 78 * a)
    na_rel(p, "B", 0.42, 0.62 - 0.06 * bett)        # handen på magen


def kastar_smallare(p: Pose, t: float):
    from people.rorelser import kasta
    kasta(p, t)


def spelar(p: Pose, t: float):
    """Drar ut och trycker ihop bälgen, gungar i knäna och stampar takten."""
    from people.rorelser import na_rel, rikta, sta
    d = 0.5 - 0.5 * math.cos(TAU * t)               # 0 ihop, 1 ute
    takt = abs(math.sin(TAU * t))
    sta(p, 13, 4 + 6 * takt)
    p.vrid("kropp", -4 + 5 * math.sin(TAU * t))
    p.vrid("huvud", 5 - 9 * d)
    p.vrid("hatt", 3 * math.sin(TAU * t + 1.2))
    na_rel(p, "F", 0.62 + 0.20 * d, 0.40 - 0.08 * d)
    rikta(p, 8 + 10 * d)
    x, y = p.punkt("verktyg")
    from people.rorelser import na
    langd = 1.28 * (17 + 13 * d)            # så långt som bälgen räcker, i verktygens storlek
    v = math.radians(8 + 10 * d)
    na(p, "B", x - langd * math.cos(v), y - langd * math.sin(v) * 0.6)
    rikta(p, 8 + 10 * d, "andra")


def kappslag(p: Pose, t: float):
    """Käppen upp över axeln och ner i skallen, och en liten hötning efteråt."""
    from people.rorelser import na_rel, nyckla, rikta, sta
    hx, hy, v, lut = nyckla(t, (0, (0.35, 0.35, 20, 2)), (0.30, (-0.30, -0.62, -50, -13)), (0.42, (-0.34, -0.66, -58, -15)), (0.58, (0.84, 0.02, 92, 19)),
                            (0.70, (0.78, 0.12, 98, 17)), (0.84, (0.55, -0.25, 25, 0)), (0.92, (0.58, -0.18, 42, 3)), (1.0, (0.35, 0.35, 20, 2)))
    if p.vy == "sida":
        sta(p, 18, 6)
        p.vrid("kropp", lut)
        p.vrid("huvud", -lut * 0.5)
        p.vrid("hatt", lut * 0.4)
        na_rel(p, "F", hx, hy)
        rikta(p, v)
        na_rel(p, "B", -0.25, 0.62)
        return


# Veven på mangelns spel, från Algots fötter: där den sitter när mangeln står bredvid honom (Mangle.BesideHim och mangeln.py), och
# hur länge han vevar av rörelsens tid.
VEV_X, VEV_Y, VEV_R, VEVAR, VEVVARV = 41, -64, 17, 0.64, 3


def vevar_mangel(p: Pose, t: float):
    """Vevar upp stenen tre varv med hela kroppen, släpper taget med händerna i luften och kliver undan för att se på."""
    from people.rorelser import na, na_rel, nyckla, sta
    v = TAU * VEVVARV * min(1.0, t / VEVAR)
    slapp = nyckla(t, (0, 0.0), (VEVAR, 0.0), (VEVAR + 0.07, 1.0), (0.93, 1.0), (1.0, 0.7))
    jubel = nyckla(t, (0, 0.0), (VEVAR, 0.0), (VEVAR + 0.10, 1.0), (0.84, 0.75), (1.0, 0.0))
    x, y = VEV_X + VEV_R * math.sin(v), VEV_Y - VEV_R * math.cos(v)
    sta(p, 17 - 4 * slapp, (7 + 6 * math.cos(v + math.pi)) * (1 - slapp) + 3)
    p.vrid("kropp", (17 + 7 * math.sin(v)) * (1 - slapp) - 13 * slapp)
    p.vrid("huvud", (-9 - 3 * math.sin(v)) * (1 - slapp) - 3 * slapp)
    p.vrid("hatt", 4 * math.sin(v) * (1 - slapp) - 7 * jubel)
    if slapp <= 0:
        na(p, "F", x, y)
        na(p, "B", x + 3, y)
        return
    na_rel(p, "F", 0.62 + 0.14 * jubel, 0.42 - 1.06 * jubel)
    na_rel(p, "B", 0.10 - 0.90 * jubel, 0.62 - 1.14 * jubel)


def rorelser(m) -> dict[str, Rorelse]:
    framst = ("verktyg", "armF_o", "armF_u")
    dragspelet = {"spelar_dragspel": Rorelse(spelar, 20, verktyg="dragspel", andra="dragspel_balg", vyer=SIDA, sist=("andra", *framst))}
    if m.typ not in VEM:
        return dragspelet if m.typ == SPELMAN else {}
    egna = {"vevar_mangel": Rorelse(vevar_mangel, 30, om=False, humor="arg", verktyg="", vyer=SIDA, sist=framst[1:])} if m.typ == "algot" else {}
    return dragspelet | egna | {
        "hissa_vimpel": Rorelse(hissa_vimpel, 16, verktyg="", vyer=SIDA),
        "ringa": Rorelse(ringa, 30, om=False, verktyg="skolklocka", vyer=SIDA, tecken=((7, "klang"), (11, "klang"), (15, "klang"), (18, "klang"), (22, "klang")), sist=framst),
        "blasa": Rorelse(blasa, 26, om=False, humor="arg", verktyg="visselpipa", vyer=SIDA, tecken=((8, "blas"),), sist=framst),
        "bjuder_termos": Rorelse(bjuder, 34, om=False, verktyg="termos", andra="kopp", vyer=SIDA, tecken=((10, "hall"),), sist=("andra", *framst)),
        "ater_abborre": Rorelse(ater_abborre, 36, om=False, verktyg="rokt_abborre", vyer=SIDA, tecken=((9, "tugga"), (18, "tugga"), (27, "tugga")), sist=framst),
        "kastar_smallare": Rorelse(kastar_smallare, 14, om=False, verktyg="smallarpase", vyer=SIDA, tappar=8, tecken=((8, "kast"),)),
        "kappslag": Rorelse(kappslag, 14, om=False, humor="arg", verktyg="kapp", vyer=SIDA, slag=8),
    }
