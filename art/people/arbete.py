"""
Arbetet vid husen: rörelserna som hör till ett redskap som sitter på huset eller står på tomten. Kroppen rör sig här, och händerna
flyttar spelet till det de håller i (Klippdocka.Hold och game/View/WorkPlaces.cs): skaftet på paddeln, veven på rosten, stången i
brunnen. Armarna är ändå ställda ungefär rätt, så att rörelsen går att titta på utan spelet.

Redskapet rör sig i samma varv som rörelsen (HousePart.Move), så ett varv här är ett tag där: "skjut" går fram till 0.72 och
tillbaka, "folj" och "gung" är framme mitt i varvet, "pendel" följer sinus, "vev" går runt.

VEM säger vilka kroppar som behöver vad: de som har yrket.
"""
from __future__ import annotations

import math

from people.docka import Pose, Rorelse

TAU = math.tau
SIDA = ("sida",)

VEM = {
    "klyva": ("p_rund", "bred"),
    "hyvla": ("p_lang", "lang"),
    "rora_tungt": ("p_rund", "p_lang", "rund", "lang"),
    "hissa": ("pyssling", "lang"),
    "veva_rost": ("pyssling", "p_rund", "bred"),
    "gradda": ("p_rund", "rund"),
    "mjolka": ("pyssling", "stadig"),
    "klippa": ("p_lang", "lang"),
    "skjuta": ("p_lang", "manniska"),
    "pumpa": ("p_rund", "bred"),
    "knyta": ("p_rund", "rund"),
    "trampa": ("pyssling",),
    "skruva": ("pyssling", "manniska"),
    "skaka": ("p_lang", "lang"),
    "magnet": ("pyssling", "manniska"),
    "elda": ("p_rund", "bred"),
}

STALLA = 0.36        # så stor del av varvet ställer vedhuggaren upp nästa klabb


def klyva(p: Pose, t: float):
    """Ställer upp en klabb på kubben, tar sats och klyver."""
    from people.rorelser import HUGG, armlangd, axel, m_liten, na, na_rel, nyckla, rikta, sta
    if t >= STALLA:
        HUGG(p, (t - STALLA) / (1 - STALLA))
        return
    u = t / STALLA
    # Yxan hänger i den ena handen medan den andra hämtar klabben på marken och ställer den
    ner = nyckla(u, (0, 0.2), (0.30, 1.0), (0.42, 1.0), (0.72, 0.55), (0.88, 0.5), (1.0, 0.3))
    lut = 14 + 24 * ner
    p.vrid("kropp", lut)
    sta(p, 16, 10 + 16 * ner)
    p.vrid("huvud", 6 - 0.5 * lut)
    L = armlangd(p.sk.matt)
    hx = nyckla(u, (0, 0.55), (0.25, 0.10), (0.8, 0.10), (1.0, 0.55))
    na_rel(p, "F", hx, nyckla(u, (0, 0.42), (0.25, 0.72), (0.8, 0.72), (1.0, 0.42)))
    rikta(p, nyckla(u, (0, 58), (0.25, 150), (0.8, 150), (1.0, 58)))
    x, y = axel(p, "B")
    bx = nyckla(u, (0, 0.6), (0.30, 0.42), (0.42, 0.42), (0.72, 0.86), (0.88, 0.86), (1.0, 0.6))
    by = nyckla(u, (0, 0.6), (0.30, 0.88), (0.42, 0.88), (0.72, 0.34 if m_liten(p) else 0.62), (0.88, 0.34 if m_liten(p) else 0.62), (1.0, 0.6))
    na(p, "B", x + bx * L, y + by * L)


def _skjut(t: float) -> float:
    return t / 0.72 if t < 0.72 else (1 - t) / 0.28


def hyvla(p: Pose, t: float):
    """Långa drag med hyveln: hela kroppen följer med fram, och ett kort ryck tillbaka."""
    from people.rorelser import na_rel, sta
    a = _skjut(t)
    p.vrid("kropp", 12 + 19 * a)
    sta(p, 20, 6 + 9 * a)
    p.vrid("huvud", 4 - 6 * a)
    na_rel(p, "F", 0.62 + 0.3 * a, 0.42)
    na_rel(p, "B", 0.72 + 0.25 * a, 0.36)


def rora_tungt(p: Pose, t: float):
    """Paddeln i mäsken och i garvkaret är tung: båda händerna, och ryggen gör arbetet."""
    from people.rorelser import na_rel, sta
    a = math.sin(TAU * t)        # plus är mot den som rör
    p.vrid("kropp", 12 - 9 * a)
    sta(p, 18, 7 + 4 * math.cos(TAU * t))
    p.vrid("huvud", 5 + 4 * a)
    na_rel(p, "F", 0.68 - 0.18 * a, 0.10)
    na_rel(p, "B", 0.72 - 0.18 * a, 0.34)


def hissa(p: Pose, t: float):
    """
    Vid brunnen: drar ner stången hand över hand, två tag, så att hinken når vattnet, och håller emot när tyngden lyfter den igen. Var
    händerna är räknar spelet ut (Workman.Climbing); här står de ungefär där.
    """
    from people.rorelser import na_rel, sta
    gangna = 1 - math.cos(TAU * t)                      # 0 till 2 tag, och tillbaka
    drag = math.sin(math.pi * (gangna % 1)) * (1 if t < 0.5 else 0.5)
    hog = abs(1 - gangna)
    p.vrid("kropp", 1 + 4.5 * gangna + 5 * drag)        # följer med stången, som lutar bort från hen när den går ner
    sta(p, 14, 3 + 3 * gangna + 6 * drag)
    p.vrid("huvud", 1 + 5 * gangna / 2)                 # ser efter hinken
    na_rel(p, "F", 0.74, 0.30 - 0.34 * hog)
    na_rel(p, "B", 0.74, -0.04 + 0.34 * hog)


def veva_rost(p: Pose, t: float):
    """Vevar rosten: handen går runt och axeln med den."""
    from people.rorelser import na_rel, sta
    a = TAU * t
    p.vrid("kropp", 14 + 5 * math.cos(a))
    sta(p, 14, 7 + 4 * math.sin(a))
    p.vrid("huvud", 0 - 3 * math.cos(a))
    na_rel(p, "F", 0.62 + 0.18 * math.cos(a), 0.5 + 0.18 * math.sin(a))
    na_rel(p, "B", 0.4, 0.7)


def gradda(p: Pose, t: float):
    """Skjuter in grisslan i ugnen, vickar loss kakan och drar ut den igen."""
    from people.rorelser import na_rel, nyckla, rikta, sta
    a = nyckla(t, (0, 0.0), (0.14, 0.0), (0.34, 1.0), (0.42, 0.86), (0.48, 1.0), (0.66, 0.0), (1.0, 0.0))
    p.vrid("kropp", 5 + 17 * a)
    sta(p, 16, 4 + 7 * a)
    p.vrid("huvud", 5 - 5 * a)
    na_rel(p, "F", 0.26 + 0.5 * a, 0.42)
    rikta(p, 85 - 7 * a)      # lite uppåt: ugnen är längre bort än hen
    na_rel(p, "B", 0.70 + 0.25 * a, 0.42)


def mjolka(p: Pose, t: float):
    """Sitter på pallen och mjölkar, en hand i taget."""
    from people.rorelser import na_rel
    m = p.sk.matt
    satet = m.ben[1] * 0.92
    p.v["rot"][2] = -m.hoft_y - satet
    for s, r in (("F", 0), ("B", -8)):
        p.vrid(f"ben{s}_o", -74 + r)
        p.vrid(f"ben{s}_u", 70 - r)
    p.v["kjol"][0] = -34
    p.skala("kjol", 1.0, 0.72)
    a = math.sin(TAU * t)
    p.vrid("kropp", 17 + 1.5 * a)
    p.vrid("huvud", 2 - 1.5 * a)
    na_rel(p, "F", 0.72, 0.52 + 0.13 * a)
    na_rel(p, "B", 0.80, 0.50 - 0.13 * a)


def klippa(p: Pose, t: float):
    """Böjd över fåret: ena handen håller, den andra för saxen längs ryggen, klipp för klipp."""
    from people.rorelser import na_rel, nyckla, rikta, sta
    a = nyckla(t, (0, 0.0), (0.8, 1.0), (1.0, 0.0))
    klipp = abs(math.sin(TAU * t * 5)) if t < 0.8 else 0.0
    p.vrid("kropp", 30 + 7 * a)
    sta(p, 18, 13)
    p.vrid("huvud", -8 - 3 * a)
    na_rel(p, "F", 0.52 + 0.42 * a, 0.62 - 0.05 * klipp)
    rikta(p, 98 + 6 * klipp)
    na_rel(p, "B", 0.86, 0.44)


def skjuta(p: Pose, t: float):
    """Skjuter stocken mot klingan: tar spjärn, skjuter på med ett par korta steg och tar nytt tag."""
    from people.rorelser import _ben, na_rel, nyckla
    a = nyckla(t, (0, 0.0), (0.2, 0.35), (0.35, 1.0), (0.7, 1.0), (0.9, 0.15), (1.0, 0.0))
    p.vrid("kropp", 7 + 15 * a)
    _ben(p, TAU * nyckla(t, (0, 0.0), (0.3, 0.0), (0.72, 1.0), (1.0, 1.0)), 8, 16, golv=6 + 8 * a)
    p.vrid("huvud", 2 - 8 * a)
    na_rel(p, "F", 0.70 + 0.16 * a, 0.20)
    na_rel(p, "B", 0.78 + 0.14 * a, 0.12)


def pumpa(p: Pose, t: float):
    """Trycker ner bälgen med båda händerna och låter den fylla sig."""
    from people.rorelser import na_rel, sta
    a = 0.5 - 0.5 * math.cos(TAU * t)
    p.vrid("kropp", 8 + 17 * a)
    sta(p, 16, 5 + 8 * a)
    p.vrid("huvud", 2 - 6 * a)
    na_rel(p, "F", 0.72, 0.30 + 0.28 * a)
    na_rel(p, "B", 0.80, 0.24 + 0.28 * a)


def knyta(p: Pose, t: float):
    """Knyter till mjölsäcken som står på marken: virar snöret om halsen två varv och drar åt."""
    from people.rorelser import m_liten, na, nyckla, sta
    vira = nyckla(t, (0, 0.0), (0.08, 1.0), (0.52, 1.0), (0.60, 0.0), (1.0, 0.0))
    drag = nyckla(t, (0, 0.0), (0.60, 0.0), (0.70, 1.0), (0.80, 0.55), (0.88, 1.0), (1.0, 0.0))
    a = TAU * t * 4
    liten = m_liten(p)
    p.vrid("kropp", (9 if liten else 38) - (4 if liten else 6) * drag)
    sta(p, 15, 8 if liten else 20)
    p.vrid("huvud", (6 if liten else -12) + 4 * drag)
    # Halsen på säcken, i figurens mått från där hen står (WorkPlaces: X och Shorter)
    x, y = (31, -47) if liten else (43, -47)
    ut = 4.5 if liten else 8
    na(p, "F", x - 3 + 3.5 * vira * math.cos(a) - ut * drag, y + 2.5 * vira * math.sin(a) + drag)
    na(p, "B", x + 4 - 3.5 * vira * math.cos(a) + 0.7 * ut * drag, y - 2.5 * vira * math.sin(a) - 1)


MAGNET_TAG = 22      # bildrutan där något fastnar


def magnet(p: Pose, t: float):
    """Skrotsamlaren letar i högen med magneten tills något klonkar fast, rycker loss det, tittar på det och lägger det i säcken på ryggen."""
    from people.rorelser import armlangd, langs, na, na_rel, nyckla, rikta, sta
    tag = MAGNET_TAG / 44
    ut = nyckla(t, (0, 0.0), (0.06, 0.0), (0.24, 1.0), (tag, 1.0), (tag + 0.08, 0.35), (0.84, 0.35), (1.0, 0.0))
    letar = math.sin(TAU * (t - 0.24) * 7) if 0.24 < t < tag else 0.0
    # Magneten är bakom axeln i en bildruta och framför näsan i nästa, så att den aldrig går över ansiktet
    v = nyckla(t, (0, -58), (0.09, -50), (0.112, 24), (0.24, 99), (tag, 99), (tag + 0.08, 34), (tag + 0.13, 40), (0.84, 40), (0.931, 24), (0.953, -50), (1.0, -58))
    sta(p, 6 + 10 * ut, 3 + 9 * ut)
    p.vrid("kropp", -2 + 22 * ut + letar)
    p.vrid("huvud", 2 - 6 * ut)
    na_rel(p, "F", 0.34 + 0.42 * ut + 0.10 * letar, 0.36 + 0.10 * ut)
    rikta(p, v + 5 * letar)
    if ut > 0.3:
        na(p, "B", *langs(p, 0.45 * armlangd(p.sk.matt)))
    else:
        na_rel(p, "B", 0.2, 0.8)


SADEL = 95           # sadelns höjd över marken, i figurens mått


def trampa(p: Pose, t: float):
    """Sitter på trampcykeln och driver slipstenen: höften på sadeln, händerna på styret och fötterna runt med trampan."""
    from people.rorelser import _pedal, na
    fas = TAU * t
    p.v["rot"][2] = -p.sk.matt.hoft_y - SADEL
    for s, f in (("F", fas), ("B", fas + math.pi)):
        _pedal(p, s, 1.6 + 4.75 * math.sin(f), 21 - 4.75 * math.cos(f) - SADEL)
    p.vrid("kropp", 13 + 1.6 * math.sin(fas * 2))
    p.vrid("huvud", -8 + 2 * math.sin(fas * 2 + 1))
    na(p, "F", 23, -SADEL - 2)
    na(p, "B", 25, -SADEL - 2)


def skruva(p: Pose, t: float):
    """Drar åt en mutter med skiftnyckeln: ett långt tag uppåt, lossar, tar om. Käften är kvar på muttern hela tiden."""
    from people.rorelser import armlangd, na, nyckla, rikta, sta
    drag, lyft = nyckla(t, (0, (0.0, 0.0)), (0.55, (1.0, 0.0)), (0.66, (1.0, 1.0)), (0.88, (0.0, 1.0)), (1.0, (0.0, 0.0)))
    sta(p, 14, 9 - 4 * drag)
    p.vrid("kropp", 17 - 9 * drag)
    p.vrid("huvud", 4 + 4 * drag)
    v = math.radians(60 + 54 * drag)
    L = armlangd(p.sk.matt)
    x, y = p.sk.matt.axel
    skaft = 25 + 5 * lyft
    na(p, "F", x + 1.02 * L - skaft * math.sin(v), y + 0.5 * L + skaft * math.cos(v))
    rikta(p, math.degrees(v))
    na(p, "B", x + 0.72 * L, y + 0.66 * L)


def skaka(p: Pose, t: float):
    """Skakar vattnet ur huden: håller den i två hörn framför sig och slår till två gånger."""
    from people.rorelser import na, na_rel, nyckla, rikta, sta
    slag = nyckla(t, (0, 0.0), (0.12, 1.0), (0.24, 0.0), (0.36, 1.0), (0.48, 0.0), (1.0, 0.0))
    efter = nyckla(t, (0, 0.0), (0.18, 1.0), (0.30, -0.6), (0.42, 1.0), (0.56, -0.6), (0.7, 0.3), (0.82, 0.0), (1.0, 0.0))
    sta(p, 12, 5 + 5 * slag)
    p.vrid("kropp", 5 + 6 * slag)
    p.vrid("huvud", 5 - 3 * slag)
    na_rel(p, "F", 0.80, 0.02 + 0.26 * slag)
    rikta(p, 3 - 13 * efter)
    na(p, "B", *p.punkt("verktyg", -7, -4))


def elda(p: Pose, t: float):
    """Böjer sig ner och rakar i glöden under röktunnan, tre tag, och rätar på ryggen och ser efter hur det tog sig."""
    from people.rorelser import na_rel, nyckla, rikta, sta
    ner = nyckla(t, (0, 0.0), (0.14, 1.0), (0.66, 1.0), (0.80, 0.0), (1.0, 0.0))
    raka = math.sin(TAU * 3 * (t - 0.14) / 0.52) if 0.14 < t < 0.66 else 0.0
    p.vrid("kropp", 6 + (27 + 3 * raka) * ner)
    sta(p, 17, 4 + 15 * ner)
    p.vrid("huvud", 2 - 10 * ner - 5 * nyckla(t, (0, 0.0), (0.8, 0.0), (0.88, 1.0), (0.95, 1.0), (1.0, 0.0)))
    na_rel(p, "F", 0.52 + (0.16 + 0.17 * raka) * ner, 0.70 - 0.02 * ner)
    rikta(p, 142 - (24 - 4 * raka) * ner)
    na_rel(p, "B", 0.36 + 0.06 * ner, 0.78 - 0.16 * ner)


def rorelser(m) -> dict[str, Rorelse]:
    alla = {
        "klyva": Rorelse(klyva, 32, slag=round(32 * (STALLA + (1 - STALLA) * 9 / 14)), vyer=SIDA),
        "hyvla": Rorelse(hyvla, 20, vyer=SIDA),
        "rora_tungt": Rorelse(rora_tungt, 22, vyer=SIDA),
        "hissa": Rorelse(hissa, 46, vyer=SIDA),
        "veva_rost": Rorelse(veva_rost, 18, vyer=SIDA),
        "gradda": Rorelse(gradda, 58, slag=21, vyer=SIDA),
        "mjolka": Rorelse(mjolka, 13, vyer=SIDA),
        "klippa": Rorelse(klippa, 40, slag=32, vyer=SIDA),
        "skjuta": Rorelse(skjuta, 26, vyer=SIDA),
        "pumpa": Rorelse(pumpa, 24, vyer=SIDA),
        "knyta": Rorelse(knyta, 44, vyer=SIDA),
        "trampa": Rorelse(trampa, 15, vyer=SIDA),
        "skruva": Rorelse(skruva, 22, vyer=SIDA),
        "skaka": Rorelse(skaka, 34, vyer=SIDA),
        "magnet": Rorelse(magnet, 44, slag=MAGNET_TAG, vyer=SIDA, verktyg="magnet_tom", verktyg_till=MAGNET_TAG),
        "elda": Rorelse(elda, 52, slag=round(52 * (0.14 + 0.52 * 0.25 / 3)), vyer=SIDA),
    }
    return {n: r for n, r in alla.items() if m.typ in VEM[n]}
