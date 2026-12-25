"""
Sommar på landet, i slingor med olika längd. Vinden går jämt och regnet när det regnar. Resten har var sin tid på
dygnet: gryningens kör, den glesa förmiddagen, den stilla eftermiddagen med flugor och gräshoppor, kvällens koltrast och
natten med syrsor. Spelet tonar mellan dem efter klockan och vädret (GameAudio.Vyn.cs). Slingorna går i otakt med
varandra, så blandningen upprepar sig sällan. Allt läggs runt slutet, så att skarven inte hörs.

Varje fågel är en egen inspelning. Det som inte är fågel filtreras bort, och fågeln får en plats åt
sidan och ett avstånd: ju längre bort, desto mer skog och desto mindre diskant.
"""
import numpy as np

from dsp import highpass, lowpass, mix_wrapped, room, seeded_rng
from recordings import clip, load, unit

SR = 44100


def placed(x, side, distance, rng):
    """side -1 till 1, distance 0 (nära) till 1 (andra sidan sjön). Ger stereo."""
    x = lowpass(x, 11000 - 6500 * distance, SR, 1)
    wet = room(x, SR, 1.0 + 1.4 * distance, .15 + .75 * distance, rng, bright=5200 - 2000 * distance)
    v = (side + 1) * np.pi / 4
    return wet * np.array([np.cos(v), np.sin(v)]) * np.sqrt(2)


def scatter(out, sounds, rng):
    """sounds: (klipp, sekunder där det börjar, sida, avstånd, styrka)."""
    for x, starts, side, distance, level in sounds:
        for i, s in enumerate(starts):
            one = x[i % len(x)] if isinstance(x, list) else x
            mix_wrapped(out, placed(unit(one), side + rng.uniform(-.1, .1), distance, rng), s + rng.uniform(-.4, .4), SR,
                        level * rng.uniform(.8, 1.1))


def endless(name, start, end, secs, rng, hp, lp=None, piece=5.0):
    """
    En jämn slinga av ett kort stycke vind: bitar från slumpade ställen läggs omlott, tills varvet är
    fullt. Kanalerna får olika bitar och blir breda.
    """
    x = highpass(load(name, SR), hp, SR)
    if lp:
        x = lowpass(x, lp, SR)
    x = x[int(start * SR):int(end * SR)]
    n, m = int(secs * SR), int(piece * SR)
    count = int(np.ceil(2 * secs / piece))
    window = np.sin(np.pi * np.arange(m) / m)
    out = np.zeros((n, 2))
    for channel in range(2):
        for i in range(count):
            a = rng.integers(0, len(x) - m)
            mix_wrapped(out[:, channel], x[a:a + m] * window, (i + .5 * channel) * secs / count, SR)
    return out / np.std(out)


def swell(rng, n, periods):
    """Långsam rörelse 0–1 som går jämnt ut på n sampel."""
    t = np.arange(n) / n
    x = sum(rng.uniform(.5, 1) * np.sin(2 * np.pi * (k * t + rng.uniform())) for k in periods)
    return ((x - x.min()) / (x.max() - x.min()))[:, None]


def passing(x, start_side, end_side, near=.5, closest=.5):
    """Något litet som surrar förbi: starkast och ljusast mitt på vägen, och från den ena sidan till den andra."""
    n = len(x)
    t = np.arange(n) / n
    d = np.hypot((t - closest) / near, .45)           # avståndet, minst mitt på vägen
    gain = (.45 / d) ** 1.6 * np.minimum(1, np.minimum(t, 1 - t) / .12)
    share = np.clip((.62 / d - .3), 0, 1)
    y = (share * x + (1 - share) * lowpass(x, 1100, SR)) * gain
    v = (start_side + (end_side - start_side) * t + 1) * np.pi / 4
    return np.stack([y * np.cos(v), y * np.sin(v)], axis=1) * np.sqrt(2)


def song(name, a, b, hp, clean=14, lp=None):
    return clip(name, a, b, SR, hp=hp, lp=lp, clean=clean, fade_in=.05, fade_out=.12)


def chaffinches():
    return [song("bofink", a, b, 1900) for a, b in ((.15, 2.6), (4.8, 7.4), (10.0, 12.7))]


def blackbirds():
    """En och samma koltrast: nio strofer, ingen den andra lik."""
    return [song(f"koltrast_{k}", 0, b, 1100) for k, b in ((1, 4.4), (6, 2.5), (3, 2.75), (7, 1.7), (2, 3.2), (9, 2.0), (4, 3.7), (8, 1.9))] + [song("koltrast_5", 13.7, 16.0, 1100)]


def robins():
    return [song("rodhake", a, b, 2300, 18) for a, b in ((0, 2.1), (9.0, 12.0), (15.4, 20.3))]


def pigeon():
    """Ringduvan sitter i skogen. Det mesta av inspelningen under och över henne är brus, så bara hennes egen ton är kvar."""
    return [clip("ringduva", a, b, SR, hp=370, lp=620, clean=26, fade_in=1.2, fade_out=1.4) for a, b in ((.4, 9.7), (13.2, 22.8))]


def warblers():
    return [song("ringduva", a, b, 2900, 20) for a, b in ((2.2, 5.3), (16.0, 19.4))]


def luft():
    """Vinden över ängen. Den hörs dygnet runt, så här finns inget som hör till en viss timme."""
    rng = seeded_rng("luft")
    secs = 47
    n = int(secs * SR)
    gust = swell(rng, n, (1, 2, 3, 5))
    out = endless("vind_1", .3, 11.5, secs, rng, 150) * (.3 + .7 * gust)
    return out + .3 * endless("vind_2", .2, 7, secs, rng, 90, piece=3.5) * (.5 + .5 * np.roll(gust, n // 7, axis=0))


def gryning():
    """Kören strax efter fyra: alla sjunger på en gång. Koltrasten är närmast, och tranorna ropar borta vid sjön."""
    rng = seeded_rng("gryning")
    out = np.zeros((int(71 * SR), 2))
    blackbird, robin, chaffinch = blackbirds(), robins(), chaffinches()
    thrush = [song("taltrast", a, b, 2100, 20, 5200) for a, b in ((.5, 6.2), (6.75, 11.2))]
    others = [song("morgon", a, b, 1900, 16) for a, b in ((0, 9.2), (9.4, 18.6), (18.8, 27.4))]
    crane = [song("trana", a, b, 750, 20, 3600) for a, b in ((.7, 2.4), (3.0, 5.6))]
    scatter(out, [
        (blackbird, (1, 8, 14.5, 21, 28, 34.5, 41, 48, 55, 62.5), .3, .25, .8),
        (blackbird[4:] + blackbird[:4], (4.5, 12, 19, 25.5, 32, 39, 46, 52.5, 60, 67), -.7, .75, .5),
        (robin, (3, 16, 29.5, 43, 57), -.25, .4, .4),
        (thrush, (10, 24, 38, 53, 65), .75, .65, .5),
        (others, (0, 9, 18.2, 27.5, 36.7, 46, 55, 63), -.5, .9, .3),
        (chaffinch, (22, 36, 50.5, 69), .55, .7, .35),
        (pigeon(), (31,), -.9, .85, .16),
        (crane, (12.5, 15.8, 47.5), .9, 1, .5),
    ], rng)
    return out


def faglar():
    """Förmiddagen: bofinken och lövsångaren var för sig, en lärka högt uppe och en duva i skogen. Ofta är det ingen alls."""
    rng = seeded_rng("faglar")
    out = np.zeros((int(83 * SR), 2))
    tit = [song("talgoxe", a, b, 2500) for a, b in ((2.35, 4.75), (8.5, 10.3), (13.4, 15.2))]
    chaffinch = chaffinches()
    scatter(out, [
        (chaffinch, (3, 13.5, 24, 57.5, 69), -.55, .35, .8),
        (chaffinch[::-1], (19, 63), .75, .85, .35),
        (blackbirds()[2:], (36.5, 76.5), .3, .55, .5),
        (warblers(), (8, 31, 52), .45, .45, .5),
        (tit, (42, 47), .8, .45, .4),
        ([song("gransangare", 1.6, 12.6, 2800, 20)], (72,), -.8, .6, .35),
        (pigeon(), (43.5,), -.35, .8, .16),
        ([song("larka", 1, 14, 1800, 9)], (24,), .1, .9, .3),
    ], rng)
    return out


def eftermiddag():
    """Värmen: löven rör sig, gräshopporna spelar, en humla och en fluga surrar förbi och svalorna kvittrar vid ladan. Fåglarna vilar."""
    rng = seeded_rng("eftermiddag")
    secs = 67
    n = int(secs * SR)
    out = endless("lov", .1, 7.7, secs, rng, 700, 6000, piece=5.5) * (.12 + .55 * swell(rng, n, (1, 2, 4, 5))) * .06
    songs = [clip("grashoppa", a, b, SR, hp=5500, clean=15, fade_in=.05, fade_out=.1) for a, b in ((.6, 5.0), (8.6, 12.4), (15.0, 19.6))]
    swallow = [song("svala", .0, 5.6, 2200, 16)]
    scatter(out, [(songs, (4, 19, 33, 52), -.6, .35, .5), (songs[1:], (11.5, 27, 41, 60), .7, .6, .4),
                  (swallow, (15, 48.5), .5, .45, .6), (warblers(), (37.5,), -.7, .85, .3), (chaffinches(), (2,), .8, .95, .25)], rng)
    buzz = {k: clip(name, a, b, SR, hp=hp, lp=5000, clean=14, fade_in=.3, fade_out=.3) for k, name, a, b, hp in (
        ("humla", "humla_1", 1.5, 6.8, 160), ("humla2", "humla_1", 16.9, 20.9, 160), ("humla3", "humla_2", .2, 4.0, 160), ("fluga", "fluga", .1, 5.0, 380))}
    for name, at, a, b, level in (("humla", 8, -.9, .7, .55), ("fluga", 22.5, .8, -.6, .4), ("humla3", 30, .3, -1, .5), ("humla2", 42, 1, -.4, .5), ("fluga", 57.5, -.9, .9, .35)):
        mix_wrapped(out, passing(unit(buzz[name]), a, b), at, SR, level)
    return out


def skymning():
    """Kvällen: koltrasten på taknocken, strof för strof med tystnad emellan. En annan svarar bortom skogen, och rödhaken tar vid."""
    rng = seeded_rng("skymning")
    out = np.zeros((int(73 * SR), 2))
    blackbird = blackbirds()
    cricket = clip("syrsa", .1, 10.4, SR, hp=3300, clean=12, fade_in=.6, fade_out=.8)
    scatter(out, [
        (blackbird, (1, 9.5, 17, 26, 34, 43.5, 52, 60, 67.5), .25, .35, .8),
        (blackbird[3:] + blackbird[:3], (5.5, 21.5, 39, 56), -.75, .95, .3),
        (robins(), (13, 30, 48), -.35, .5, .25),
        (cricket, (22, 58), .7, .7, .07),
    ], rng)
    return out


def kvall():
    """
    Natten: syrsor nära och långt bort. En gång per varv sjunger näktergalen nere vid tjärnen, och nattskärran surrar i
    tallskogen. Annars är det tyst.
    """
    rng = seeded_rng("kvall")
    secs = 61
    # Det mesta av inspelningen ligger över tio kilohertz och skulle bli ett väsande.
    out = endless("natt_1", .8, 11.4, secs, rng, 2000, 6500, piece=9.5) * .5
    cricket = clip("syrsa", .1, 10.4, SR, hp=3300, clean=12, fade_in=.6, fade_out=.8)
    nightingale = [clip(f"naktergal_{k}", 0, b, SR, hp=900, fade_in=.02, fade_out=.1) for k, b in ((1, 4.6), (2, 3.4), (3, 4.7))]
    nightjar = clip("nattskarra", .1, 6.9, SR, hp=1300, lp=2800, clean=12, fade_in=1.6, fade_out=1.6)
    scatter(out, [(cricket, (2, 21, 44), -.7, .3, .5), (cricket, (12, 33, 53), .6, .7, .3),
                  (nightingale, (7, 13.5, 20), .25, .75, 2.2), (nightjar, (41,), -.6, .9, .7)], rng)
    return out


def regn():
    """Regn i löven nära och på gårdsplanen längre bort. Skurarna drar fram och tillbaka, och det mesta av bruset i diskanten är borta."""
    rng = seeded_rng("regn")
    secs = 53
    n = int(secs * SR)
    shower = swell(rng, n, (1, 2, 3))
    out = endless("regn_2", .3, 28, secs, rng, 220, 7500, piece=7) * (.65 + .35 * shower)
    return out + endless("regn_1", .4, 17, secs, rng, 160, 3800, piece=6) * (.45 - .2 * shower)


def regn_bort():
    """Regnet på andra sidan skogen, innan det når hit och när det har dragit bort: ett dovt brus utan droppar."""
    rng = seeded_rng("regn_bort")
    secs = 41
    n = int(secs * SR)
    shower = swell(rng, n, (1, 2, 5))
    return lowpass(endless("regn_1", .4, 12.5, secs, rng, 180, 1300, piece=6), 1100, SR, 1) * (.7 + .3 * shower)


def takdropp():
    """Det droppar från takfoten i tunnan och i pölarna efter regnet: glest, i olika tonhöjd och på var sin plats i bredd."""
    rng = seeded_rng("takdropp")
    secs = 37
    out = np.zeros((int(secs * SR), 2))
    drops = [clip("plums", a, b, SR, hp=500, lp=lp, fade_in=.001, fade_out=.08, speed=speed)
             for a, b, lp, speed in ((.0, .16, 6500, 1.9), (.37, .52, 7000, 2.2), (.0, .16, 5000, 1.5), (.37, .52, 8000, 2.7))]
    # Fyra ställen vid takfoten som droppar var för sig, i nästan jämn takt
    for k, (side, distance, every) in enumerate(((-.6, .25, 1.9), (-.1, .45, 1.3), (.35, .3, 2.6), (.7, .6, 1.05))):
        at = rng.uniform(0, every)
        while at < secs - .05:
            mix_wrapped(out, placed(unit(drops[k]), side + rng.uniform(-.05, .05), distance, rng), at, SR, rng.uniform(.35, 1.0) * (1 - .4 * distance))
            at += every * rng.uniform(.75, 1.35)
    return out
