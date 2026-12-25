"""
Sommar på landet, i fyra slingor med olika längd: luften (vind och gräshoppor), fåglarna, kvällen
(syrsor och en näktergal) och regnet. Luften går jämt; fåglarna tystnar om kvällen och syrsorna tar vid. Slingorna
går i otakt med varandra, så blandningen upprepar sig sällan. Allt läggs runt slutet, så att skarven
inte hörs.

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


def luft():
    rng = seeded_rng("luft")
    secs = 47
    n = int(secs * SR)
    gust = swell(rng, n, (1, 2, 3, 5))
    out = endless("vind_1", .3, 11.5, secs, rng, 150) * (.3 + .7 * gust)
    out += .3 * endless("vind_2", .2, 7, secs, rng, 90, piece=3.5) * (.5 + .5 * np.roll(gust, n // 7, axis=0))
    # Gräshoppor i ängen: tre stycken, var och en från sitt håll.
    songs = [clip("grashoppa", a, b, SR, hp=5500, clean=15, fade_in=.05, fade_out=.1) for a, b in ((.6, 5.0), (8.6, 12.4), (15.0, 19.6))]
    scatter(out, [(songs, (4, 19, 33), -.6, .35, 1.1), (songs[1:], (11.5, 27, 41), .7, .6, .9)], rng)
    return out


def faglar():
    """Bofink, koltrast, talgoxe, gransångare, taltrast och en lärka högt uppe."""
    rng = seeded_rng("faglar")
    out = np.zeros((int(83 * SR), 2))

    def song(name, a, b, hp, clean=14):
        return clip(name, a, b, SR, hp=hp, clean=clean, fade_in=.05, fade_out=.12)

    chaffinch = [song("bofink", a, b, 1900) for a, b in ((.15, 2.6), (4.8, 7.4), (10.0, 12.7))]
    blackbird = [song("koltrast_1", 0, 4.4, 1100), song("koltrast_2", 0, 3.2, 1100), song("koltrast_3", 0, 2.75, 1100),
                 song("koltrast_4", 0, 3.7, 1100), song("koltrast_5", 13.7, 16.0, 1100)]
    tit = [song("talgoxe", a, b, 2500) for a, b in ((2.35, 4.75), (8.5, 10.3), (13.4, 15.2))]
    chiffchaff = [song("gransangare", 1.6, 12.6, 2800, 20)]
    thrush = [lowpass(song("taltrast", a, b, 2100, 20), 5200, SR) for a, b in ((.5, 6.2), (6.75, 11.2))]
    lark = [song("larka", 1, 14, 1800, 9)]
    scatter(out, [
        (chaffinch, (3, 12.5, 23, 47, 57.5, 69), -.55, .35, .8),
        (chaffinch[::-1], (7.8, 18, 52.5, 63), .75, .85, .35),
        (blackbird, (15.5, 28, 35.5, 43, 75.5), .3, .3, .75),
        (tit, (31.5, 40, 66), .8, .45, .4),
        (chiffchaff, (72,), -.8, .6, .4),
        (thrush, (20.5, 60), -.15, .75, .45),
        (lark, (32, 1), .1, .9, .3),
    ], rng)
    return out


def kvall():
    """Syrsor nära och långt bort. Näktergalen sjunger nere vid tjärnen."""
    rng = seeded_rng("kvall")
    secs = 61
    # Det mesta av inspelningen ligger över tio kilohertz och skulle bli ett väsande.
    out = endless("natt_1", .8, 11.4, secs, rng, 2000, 6500, piece=9.5) * .5
    cricket = clip("syrsa", .1, 10.4, SR, hp=3300, clean=12, fade_in=.6, fade_out=.8)
    nightingale = [clip(f"naktergal_{k}", 0, b, SR, hp=900, fade_in=.02, fade_out=.1) for k, b in ((1, 4.6), (2, 3.4), (3, 4.7))]
    scatter(out, [(cricket, (2, 21, 44), -.7, .3, .5), (cricket, (12, 33, 53), .6, .7, .3),
                  (nightingale, (6, 13.5, 20, 36, 42.5, 50), .25, .6, 2.6)], rng)
    return out


def regn():
    """Regn i löven nära och på gårdsplanen längre bort. Skurarna drar fram och tillbaka, och det mesta av bruset i diskanten är borta."""
    rng = seeded_rng("regn")
    secs = 53
    n = int(secs * SR)
    shower = swell(rng, n, (1, 2, 3))
    out = endless("regn_2", .3, 28, secs, rng, 220, 7500, piece=7) * (.65 + .35 * shower)
    return out + endless("regn_1", .4, 17, secs, rng, 160, 3800, piece=6) * (.45 - .2 * shower)
