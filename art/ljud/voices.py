"""
Folkets röster: hummanden, grymtningar, harklingar och visslingar, aldrig ord. Det är riktiga människor, inspelade var för sig
(MoTT, se KALLOR.md).

Rösten hör till slaget och inte till personen: alla bärare låter som bärare, så att man hör vad man klickade på. Ett slag känns
igen på två saker. Det ena är sättet (WAYS): bäraren svarar i två toner, hantlangaren trallar, slangbellepojken fnissar. Det är
detsamma på båda gårdarna. Det andra är vem som gör det (WHO): på Torpet en pyssling med liten kropp och ljus röst, på Storgården
en vuxen. Den som är stor och tung låter mörkare och långsammare. Algot och Holger är skrivna för sig (HEADS).

Varje röst har tre sorters svar: "val" när någon klickar, "svar" vid en order (bara de som kan få en), och "mutter" när något
fattas. Dessutom ett "oj", som är inspelat av andra (The Montreal Affective Voices): vart och ett är en enda vokal, från någon som
skulle låta förvånad eller som om det gjorde ont.
"""
import numpy as np
from scipy import ndimage
from scipy.signal import butter, resample_poly, sosfiltfilt

from dsp import fade, highpass, loudness, mix_in, room
from recordings import cleaned, envelope, load, resampled, unit
from tone import reshaped

# Rösterna är många och har ingenting över elva kilohertz, så filerna skrivs i halva takten.
SR, OUT = 44100, 22050
TAIL = .09


def stretched(x, factor):
    """Samma ton på längre eller kortare tid: korta bitar läggs om lott, och var och en flyttas dit där vågorna passar ihop (WSOLA)."""
    if abs(factor - 1) < .01:
        return x
    n, hop, reach = int(.036 * SR), int(.018 * SR), int(.009 * SR)
    window = np.hanning(n + 1)[:n]
    x = np.pad(x, (reach, n + 2 * reach))
    steps = int((len(x) - n - 3 * reach) * factor / hop) + 1
    out, weight = np.zeros(steps * hop + n), np.zeros(steps * hop + n)
    want = None
    for k in range(steps):
        at = reach + int(k * hop / factor)
        if want is not None:
            around = x[at - reach:at + reach + n]
            if len(around) < n + 2 * reach:
                break
            fits = np.correlate(around, want, "valid")
            # Lika stark som den ska likna, annars vinner alltid den starkaste biten.
            energy = np.sqrt(np.maximum(ndimage.uniform_filter1d(around ** 2, n, origin=0)[n // 2:n // 2 + len(fits)], 1e-12))
            at += int(np.argmax(fits / energy)) - reach
        out[k * hop:k * hop + n] += window * x[at:at + n]
        weight[k * hop:k * hop + n] += window
        want = x[at + hop:at + hop + n]
        if len(want) < n:
            break
    return out / np.maximum(weight, .1)


def bent(x, start, end):
    """Tonen från start till end, i halvtoner. Hela rösten följer med, som när bandet går fortare, så det är bara för små steg."""
    if start == end:
        return resampled(x, 2 ** (start / 12)) if start else x
    speed = 2 ** (np.linspace(start, end, len(x)) / 12)
    at = np.cumsum(speed) - speed[0]
    return ndimage.map_coordinates(x, [at[at < len(x) - 1]], order=3, mode="nearest")


def say(name, a, b, tone=0, end=None, pace=1.0):
    """
    Ett läte ur en inspelning, från a till b sekunder. tone är halvtoner upp eller ned, och end tonen på slutet om den är en annan.
    pace är farten: under 1 är långsammare.
    """
    x = cleaned(f"rost/{name}", SR, 10)
    x = highpass(x - x.mean(), 70, SR)[max(0, int((a - .02) * SR)):int((b + TAIL) * SR)]
    # Tonas före sträckningen också: ett läte som är klippt mitt i får annars ett tvärt slut.
    y = fade(bent(x, tone, tone if end is None else end), SR, .02, TAIL)
    return unit(fade(stretched(y, len(x) / len(y) / pace), SR, .012, .03))


def phrase(*parts):
    """Flera läten efter varandra: (läte, styrka, paus före)."""
    out = np.zeros(int(sum(len(x) / SR + pause for x, _, pause in parts) * SR) + SR // 10)
    at = 0
    for x, level, pause in parts:
        mix_in(out, x, at + pause, SR, level)
        at += pause + len(x) / SR
    return out


def snort(v, tone):
    """Hmf. En man har fnyst tretton gånger, och ingen gång är den andra lik."""
    a, b = ((.58, .86), (1.98, 2.23), (3.25, 3.51), (4.39, 4.59), (5.65, 5.88), (6.83, 7.17), (8.14, 8.39), (9.21, 9.53), (10.36, 10.72),
            (11.69, 11.93), (12.94, 13.21), (14.21, 14.51), (15.31, 15.56))[v]
    x = highpass(load("rost/hmf", SR), 90, SR)[int((a - .02) * SR):int((b + .05) * SR)]
    return unit(fade(resampled(x, 2 ** (tone / 12)), SR, .01, .05))


def throat(v, tone=0):
    name, a, b = (("harkel_1", .97, 1.55), ("harkel_2", .79, 1.6), ("harkel_3", .75, 1.45))[v]
    x = highpass(cleaned(f"rost/{name}", SR, 10), 90, SR)[int((a - .01) * SR):int((b + .1) * SR)]
    return unit(fade(resampled(x, 2 ** (tone / 12)), SR, .006, .15))


def cry(who, v, tone=0):
    """Oj. Den ena gången förvånad och den andra som om det gjorde ont, men bara början: hela lätet är en plåga."""
    x = load(f"rost/oj_{who}_{v}", SR)
    level = envelope(x, SR, .01)
    a = max(0, int(np.argmax(level > .08 * level.max())) - int(.01 * SR))
    x = highpass(x - x.mean(), 80, SR)[a:a + int((.4 if v == 1 else .24) * SR)]
    return unit(fade(resampled(x, 2 ** (tone / 12)), SR, .006, min(.16, len(x) / SR / 2.5)))


def whistle(v, a, b, pace, tone=0):
    """En vissling, i dubbla farten eller mer: de som spelades in skulle härma en melodi och tog god tid på sig."""
    x = highpass(load(f"rost/vissling_{v}", SR), 500, SR)[int(a * SR):int(b * SR)]
    x = fade(bent(x, tone, tone), SR, .03, .08 * pace)
    return .5 * unit(fade(stretched(x, 1 / pace), SR, .02, .03))


# Gubbarna: Algot har den lägsta och långsammaste rösten på Torpet, och Holger är storbonden själv.
HEADS = {
    "algot": {
        "val": [lambda: say("03m_b10", .36, .56, -1, pace=.8), lambda: say("03m_b06", .22, .74, -.5, pace=.92), lambda: say("03m_b07", .18, .5, 0, pace=.8),
                lambda: say("03m_b08", .3, .82, 0, pace=.95), lambda: phrase((snort(0, -2), .7, 0), (say("03m_b10", .36, .56, -2, pace=.75), .9, .05))],
        "svar": [lambda: say("03m_b04", .48, .68, 0, pace=.72), lambda: say("03m_b04", .16, .68, -.5, pace=.95), lambda: say("03m_b09", .32, .88, .5, pace=1.05),
                 lambda: phrase((say("03m_b10", .36, .56, -2, pace=.85), .8, 0), (say("03m_b09", .32, .75, 0), .9, .05)), lambda: say("03m_b06", .5, .74, -1, pace=.7)],
        "mutter": [lambda: phrase((say("03m_b02", .14, .6, -1), .9, 0), (say("03m_b09", .32, .88, -.5), .9, .08)), lambda: phrase((snort(8, -2.5), .8, 0), (say("03m_b09", .32, .88, 0), .8, .12)),
                   lambda: phrase((say("03m_b09", .32, .7, .5), .9, 0), (say("03m_b04", .16, .32, -1, pace=.8), .8, .1), (say("03m_b08", .3, .82, -2), .8, .06)), lambda: snort(7, -2.5)],
    },
    "holger": {
        "val": [lambda: say("hmm", .02, 1.0, -.5, pace=1.35), lambda: phrase((throat(1), .8, 0), (say("02m_b03", .04, .4, -2.5), .9, .05)), lambda: say("02m_b02", .12, .8, -2.5, pace=1.1),
                lambda: say("02m_b05", .1, 1.04, -2.5, pace=1.15), lambda: throat(2)],
        "svar": [lambda: say("02m_b05", .55, 1.04, -2, pace=.95), lambda: say("hmm", .02, .8, -1, -2, pace=1.4), lambda: say("02m_b04", .06, .48, -1, -2.5, pace=1), lambda: say("02m_b07", .14, .74, -1.5, -3, pace=1.15),
                 lambda: phrase((say("02m_b01", .06, .36, -1.5), .9, 0), (say("02m_b00", .08, .48, -2, pace=.95), .9, .05))],
        "mutter": [lambda: say("hmm", .02, 1.08, -2, -3), lambda: phrase((throat(0), .8, 0), (say("02m_b07", .14, .74, -3, -4), .8, .1)), lambda: say("02m_b07", .14, .74, -3, pace=.85)],
    },
}


# ---- Slagen ----

# Var i inspelningen vart och ett av hummandena ligger, de kortaste först.
HUMS = {
    "00m": (("00m_b06", .14, .36), ("00m_b07", .16, .4), ("00m_b04", .1, .36), ("00m_b02", .08, .4)),
    "01f": (("01f_b01", .16, .36), ("01f_b05", .06, .38), ("01f_b02", .18, .59), ("01f_b07", .26, .87)),
    "02m": (("02m_b01", .06, .32), ("02m_b03", .04, .37), ("02m_b00", .08, .47), ("02m_b07", .14, .73)),
    "03m": (("03m_b10", .36, .54), ("03m_b04", .48, .64), ("03m_b07", .18, .49), ("03m_b06", .22, .72)),
    "04f": (("04f_b02", .48, .64), ("04f_b03", .48, .76)),
    "06f": (("06f_b08", .22, .36), ("06f_b00", .27, .48), ("06f_b06", .04, .6), ("06f_b01", .32, 1.12)),
    "07m": (("07m_b00", .32, .54), ("07m_b04", .66, 1.02), ("07m_b01", .4, .74), ("07m_b06", .22, .7)),
}


def hum(i, *curve, pace=1.0, level=1.0, pause=0.0):
    """Hummande nummer i, med tonens väg i halvtoner."""
    return i, curve, pace, level, pause


# Hur slagen låter. Ett läte är en rad hummanden, eller något ur OTHER.
WAYS = {
    # Bäraren: två toner uppåt, m-hm. Hjälpsam och på väg.
    "barare": {
        "val": [[hum(0, -2, pace=1.35, level=.85), hum(1, 2, 4, pace=1.15, pause=.03)], [hum(1, -2, pace=1.5, level=.85), hum(0, 3, 5, pace=1.05, pause=.03)],
                [hum(0, -3, -2, pace=1.35, level=.85), hum(2, 2, 6, pace=1.15, pause=.04)], [hum(2, -2, pace=1.6, level=.8), hum(1, 3, 2, pace=1.1, pause=.02)],
                [hum(0, -2, pace=1.45, level=.8), hum(0, -2, pace=1.45, level=.85, pause=.03), hum(1, 3, 4, pace=1.15, pause=.03)]],
        "mutter": [[hum(0, 3, pace=1.3), hum(1, -1, -3, pace=1.0, pause=.05)], [hum(2, 4, 1, -4, pace=.85)], ["fnyser"]],
    },
    # Hantlangaren: en liten trall medan händerna arbetar, och ibland en vissling.
    "hantlangare": {
        "val": [[hum(0, -3, pace=1.5, level=.9), hum(1, 1, pace=1.5, level=.95, pause=.01), hum(0, 4, 3, pace=1.2, pause=.01)],
                [hum(1, 2, pace=1.55), hum(0, -2, pace=1.55, level=.85, pause=.01), hum(1, 2, 5, pace=1.2, pause=.01)], ["visslar"],
                [hum(0, 4, pace=1.6), hum(0, 2, pace=1.6, level=.85, pause=.01), hum(0, -1, pace=1.6, level=.85, pause=.01), hum(1, 2, 3, pace=1.25, pause=.01)],
                [hum(1, -3, pace=1.45, level=.9), hum(0, 4, pace=1.5, pause=.01), hum(1, 0, -1, pace=1.2, level=.9, pause=.01)]],
        "mutter": [[hum(0, 3, pace=1.5), hum(0, 0, pace=1.5, level=.9, pause=.02), hum(1, -3, -6, pace=1.0, pause=.02)], [hum(3, 4, 0, -4, pace=.9)], ["pustar"]],
    },
    # Rekryten: ung och osäker. En kort fråga i taget.
    "rekryt": {
        "val": [[hum(0, -2, 4, pace=1.15)], [hum(2, -2, -1, 5, pace=1.15)], [hum(0, 0, pace=1.6, level=.7), hum(0, -1, 5, pace=1.15, pause=.09)], [hum(2, 0, -2, 4, pace=1.25)]],
        "mutter": [[hum(2, 3, -2, -5, pace=.95)], [hum(0, 1, pace=1.4, level=.8), hum(0, 0, -3, pace=1.1, pause=.12)]],
    },
    # De grova yrkena: en fnysning och ett kort brummande. Smeden, slaktaren, skogshuggaren.
    "grov": {
        "val": [["fnyser", hum(0, 1, -2, pace=1.0, pause=.03)], [hum(1, 2, 0, -2, pace=.95)], [hum(0, 0, pace=1.2, level=.9), hum(2, -1, -4, pace=1.0, pause=.05)], ["harklar"],
                [hum(3, 0, 2, -3, pace=1.0)]],
        "mutter": [["fnyser till"], [hum(3, 2, -1, -5, pace=.8)], [hum(0, 1, pace=1.1), "fnyser"]],
    },
    # De lätta yrkena: ett jaså, upp och ner. Bagaren, snickaren, handlaren.
    "latt": {
        "val": [[hum(2, -2, 4, -1, pace=1.0)], [hum(1, -3, 3, 0, pace=1.0)], [hum(3, -1, 5, -2, pace=1.05)], [hum(1, 3, -2, 2, pace=1.0)], [hum(0, -1, pace=1.3, level=.8), hum(2, 4, -2, pace=1.05, pause=.04)]],
        "mutter": [[hum(3, 3, 1, -5, pace=.9)], [hum(1, 3, 0, pace=1.2), hum(1, -1, -4, pace=1.0, pause=.06)], ["pustar"]],
    },
    # Pigan, kokerskan och de andra: sjungande, som göken, från den högre tonen till den lägre.
    "kvinna": {
        "val": [[hum(0, 4, pace=1.1), hum(1, -1, 0, pace=1.0, pause=.01)], [hum(1, 5, -1, 3, pace=.95)], [hum(1, 3, pace=1.25), hum(0, -1, pace=1.2, level=.9, pause=.01), hum(1, 3, 4, pace=1.0, pause=.01)],
                [hum(2, 4, 0, -1, pace=1.0)], [hum(0, 0, pace=1.2, level=.9), hum(1, 5, 2, pace=1.0, pause=.01)]],
        "mutter": [[hum(3, 4, 2, -5, pace=.9)], [hum(1, 3, 1, pace=1.1), hum(1, -2, -4, pace=.95, pause=.06)], [hum(0, 2, pace=1.2), hum(0, 0, pace=1.2, level=.9, pause=.05), hum(1, -3, -5, pace=.95, pause=.05)]],
    },
    # Räfsorna: två korta på samma ton, som en givakt.
    "rafs": {
        "val": [[hum(0, 0, pace=1.45, level=.95), hum(0, 0, 1, pace=1.35, pause=.05)], [hum(1, 0, pace=1.6, level=.95), hum(0, 0, 2, pace=1.35, pause=.05)],
                [hum(0, 0, pace=1.45, level=.95), hum(1, 0, 3, pace=1.35, pause=.05)], [hum(0, 0, pace=1.5, level=.85), hum(0, 0, pace=1.5, level=.9, pause=.04), hum(0, 2, pace=1.35, pause=.04)]],
        "svar": [[hum(0, 1, 0, pace=1.35)], [hum(0, 0, pace=1.55, level=.95), hum(0, -2, pace=1.35, pause=.04)], [hum(1, 2, 0, pace=1.45)], [hum(1, 0, pace=1.65), hum(0, 3, 2, pace=1.4, pause=.04)]],
        "mutter": [[hum(0, 0, pace=1.3), hum(1, -2, -4, pace=1.0, pause=.08)], ["fnyser"]],
    },
    # Högaffelgardet: brett, mörkt och långsamt. En enda ton, eller en frustning.
    "gaffel": {
        "val": [[hum(3, 1, 0, -2, pace=1.0)], [hum(1, 0, -1, pace=.8)], ["pustar", hum(0, 0, -1, pace=.8, pause=.04)], [hum(2, -1, 1, pace=.8)]],
        "svar": [[hum(1, 0, -3, pace=.85)], [hum(0, 0, -1, pace=.7)], [hum(0, 0, pace=.95, level=.9), hum(1, -2, -4, pace=.85, pause=.06)], [hum(2, 1, -2, pace=.85)]],
        "mutter": [[hum(3, 0, -1, -4, pace=.8)], ["fnyser till"]],
    },
    # Slangbellepojkarna: ett fniss, snabbt och högt.
    "slang": {
        "val": [[hum(0, 3, pace=1.9), hum(0, 2, pace=1.95, level=.9, pause=.01), hum(0, 0, pace=1.95, level=.8, pause=.01), hum(0, -2, pace=1.85, level=.7, pause=.02)],
                [hum(0, -2, pace=1.95, level=.8), hum(0, 1, pace=1.95, level=.9, pause=.01), hum(0, 4, 5, pace=1.6, pause=.01)],
                [hum(0, 4, pace=1.95), hum(0, 1, pace=1.95, level=.85, pause=.01), hum(0, 3, pace=1.95, level=.85, pause=.01), hum(0, 0, pace=1.95, level=.7, pause=.01), hum(0, 2, pace=1.95, level=.55, pause=.02)],
                [hum(0, 1, 6, pace=1.7, level=.9), hum(0, 2, pace=1.95, level=.8, pause=.04), hum(0, 0, pace=1.95, level=.7, pause=.01)]],
        "svar": [[hum(0, 0, pace=1.9, level=.9), hum(0, 4, pace=1.7, pause=.01)], [hum(0, 0, 6, pace=1.6)], [hum(0, 3, pace=1.95), hum(0, 0, pace=1.95, level=.85, pause=.01), hum(0, 4, pace=1.7, pause=.01)]],
        "mutter": [[hum(0, 3, pace=1.5), hum(0, 0, -5, pace=1.2, pause=.05)], [hum(0, 3, 1, -6, pace=1.0)]],
    },
    # Kaffet: ett långt mmm, som av den första koppen.
    "kaffe": {
        "val": [[hum(2, -2, 4, 2, -1, pace=.7)], [hum(2, -1, 3, 0, pace=.75)], [hum(0, -1, pace=1.0, level=.85), hum(2, 3, 2, -1, pace=.7, pause=.02)], [hum(2, 3, 0, 2, pace=.7)]],
        "svar": [[hum(2, 0, 3, 1, pace=.85)], [hum(0, 0, pace=1.1, level=.9), hum(2, 3, 1, pace=.85, pause=.02)], [hum(2, 4, 1, pace=.85)]],
        "mutter": [[hum(2, 3, 0, -5, pace=.7)], [hum(2, 2, 1, pace=1.0), hum(2, -2, -5, pace=.8, pause=.05)]],
    },
    # De som kastar ved: ett tag i taget, nedifrån och upp.
    "ved": {
        "val": [[hum(1, -5, 3, pace=1.0)], ["fnyser", hum(0, -3, 3, pace=1.0, pause=.02)], [hum(2, -6, 0, 2, pace=1.0)], [hum(0, -3, pace=1.2, level=.8), hum(1, -4, 4, pace=1.0, pause=.05)]],
        "svar": [[hum(1, -4, 3, pace=1.2)], [hum(0, -3, 3, pace=1.05)], [hum(2, -5, 2, pace=1.2)]],
        "mutter": [["fnyser till"], [hum(3, 2, 0, -5, pace=.85)]],
    },
    # De som kör: brummar med maskinen, på en enda darrande ton.
    "maskin": {
        "val": [[hum(3, 0, 1.4, 0, 1.4, 0, 1.4, 0, pace=.8)], [hum(3, -1, .4, -1, .6, 0, 1.6, 1, pace=.85)], [hum(2, 0, 1.3, 0, 1.3, 0, pace=.7)], [hum(1, 1, 0, pace=1.2), hum(3, 0, 1.4, 0, 1.4, 0, pace=.95, pause=.04)]],
        "svar": [[hum(2, 0, 1.4, 0, 2, pace=.85)], [hum(1, 0, 1.4, 0, 1.4, pace=.75)], [hum(3, 0, 1.4, 1, 2.4, 2, pace=1.0)]],
        "mutter": [[hum(3, 1, 1.8, -1, 0, -3, -2, -5, pace=.8)], ["pustar"]],
    },
    # Cyklisterna: visslar i farten.
    "cykel": {
        "val": [["visslar"], ["visslar till"], [hum(0, 0, pace=1.8, level=.9), hum(0, 5, 4, pace=1.5, pause=.01)], ["visslar kort"]],
        "svar": [[hum(0, 0, pace=1.8, level=.9), hum(0, 5, 4, pace=1.5, pause=.01)], ["visslar kort"]],
        "mutter": [["fnyser"], [hum(1, 3, 0, -4, pace=1.1)]],
    },
}

# Vilka det är från början, hur mycket mindre munnen är (i halvtoner), tonen i Hz, farten, hur mycket av inspelningens egen melodi som
# är kvar, och vem som ropar oj åt dem (och hur mycket ljusare). Pysslingarna är små och ljusa, drängarna är vuxna, och kvinnorna är
# inspelade av kvinnor.
WHO = {
    "torp_barare": ("03m", 4, 222, 1.05, .4, (61, 5)),
    "torp_hantlangare": ("02m", 4.5, 252, 1.05, .4, (6, 4)),
    "torp_rekryt": ("06f", 2.5, 290, 1.1, .4, (59, 6)),
    "torp_grov": ("00m", 2.5, 162, .92, .5, (55, 3)),
    "torp_latt": ("07m", 3.5, 200, 1, .4, (42, 5)),
    "torp_kvinna": ("01f", 3, 330, 1, .4, (53, 3)),
    "torp_rafs": ("07m", 1, 142, 1.05, .3, (42, 1)),
    "torp_gaffel": ("02m", -2.5, 92, .82, .4, (59, -2)),
    "torp_slang": ("04f", 4, 350, 1, .3, (58, 5)),
    "torp_kaffe": ("06f", 1.5, 262, 1, .4, (53, 1)),
    "torp_ved": ("00m", -.5, 120, .95, .4, (55, -.5)),
    "torp_maskin": ("02m", .5, 130, 1, .2, (6, 0)),
    "stor_barare": ("02m", 1.5, 168, 1.05, .4, (6, 1)),
    "stor_hantlangare": ("07m", 2, 190, 1.05, .4, (42, 3)),
    "stor_rekryt": ("00m", 3.5, 225, 1.1, .4, (55, 4)),
    "stor_grov": ("03m", .5, 138, .92, .5, (59, 0)),
    "stor_latt": ("00m", 1, 158, 1, .4, (55, 1)),
    "stor_kvinna": ("01f", .5, 248, 1, .5, (53, 0)),
    "stor_rafs": ("07m", -.5, 120, 1.05, .3, (42, -1)),
    "stor_gaffel": ("03m", -2, 86, .82, .4, (59, -3)),
    "stor_slang": ("06f", 2.5, 285, 1, .3, (58, 2)),
    "stor_kaffe": ("04f", .5, 270, 1, .4, (58, 0)),
    "stor_ved": ("00m", -2, 106, .95, .4, (61, -1)),
    "stor_maskin": ("02m", -1, 116, 1, .2, (6, -2)),
    "stor_cykel": ("03m", 2, 178, 1.05, .4, (61, 2)),
}

# Det som inte är ett hummande. body gör den som låter mindre här också.
OTHER = {
    "fnyser": lambda body: snort(2, body),
    "fnyser till": lambda body: phrase((snort(9, body), .8, 0), (snort(12, body + .5), .55, .12)),
    "pustar": lambda body: snort(7, body),
    "harklar": lambda body: throat(1, body),
    "visslar": lambda body: whistle(3, .17, 1.5, 2.6, body),
    "visslar till": lambda body: whistle(4, .15, 1.6, 2.4, body),
    "visslar kort": lambda body: whistle(3, .17, .9, 2.4, body),
}


def spoken(says, who, body, hz, pace, own):
    """Ett läte ur WAYS, med någons röst."""
    # Melodin läggs runt röstens egen ton, så att den som går uppåt inte också ligger högre.
    middle = np.mean([np.mean(part[1]) for part in says if not isinstance(part, str)] or [0])
    parts = []
    for part in says:
        if isinstance(part, str):
            parts.append((OTHER[part](body), .6 if len(says) > 1 else 1, .04 if parts else 0))
            continue
        i, curve, faster, level, pause = part
        name, a, b = HUMS[who][min(i, len(HUMS[who]) - 1)]
        x = cleaned(f"rost/{name}", SR, 10)
        x = fade(highpass(x - x.mean(), 70, SR)[max(0, int((a - .02) * SR)):int((b + .05) * SR)], SR, .02, .05)
        y = reshaped(x, SR, body, hz, tuple(c - middle for c in curve), own, pace * faster)
        parts.append((unit(fade(y, SR, .01, min(.06, len(y) / SR / 3))), level, pause / pace))
    return parts[0][0] if len(parts) == 1 else phrase(*parts)


# Vem som ropar till för gubbarna.
CRIES = {"algot": (61, -1), "holger": (59, -3)}

VOICES = {name: dict(moods) for name, moods in HEADS.items()}
for _voice, (*_how, _cry) in WHO.items():
    VOICES[_voice] = {mood: [lambda s=says, h=_how: spoken(s, *h) for says in lines] for mood, lines in WAYS[_voice.split("_")[1]].items()}
    CRIES[_voice] = _cry
for _voice, (_who, _tone) in CRIES.items():
    VOICES[_voice]["oj"] = [lambda w=_who, t=_tone, v=v: cry(w, v, t) for v in (1, 2)]


def variants():
    """(namnet, varianterna) för varje röst och svar, som i catalog.py och SoundBank: "rost_torp_barare_val"."""
    return {f"rost_{voice}_{mood}": lines for voice, moods in VOICES.items() for mood, lines in moods.items()}


# Så mycket svagare än hela lätet får det ligga som en telefon eller en bärbar dator klarar att spela, och så mycket lyfts det som mest.
SMALL_SPEAKER, MOST_LIFT = 6, 14


def clear(x):
    """Ett hummande med stängd mun ligger nästan helt under 400 Hz, och där är en liten högtalare tyst. Övertonerna lyfts."""
    band = butter(2, (420, 4500), "bandpass", fs=SR, output="sos")
    x = x / np.max(np.abs(x))
    # En aning överstyrning ger övertoner också där det knappt fanns några.
    warm = np.tanh(2.2 * x) / np.tanh(2.2)
    high = sosfiltfilt(band, .6 * x + .4 * warm)
    lift = np.clip(loudness(x, SR, .1) - SMALL_SPEAKER - loudness(high, SR, .1), 0, MOST_LIFT)
    return unit(highpass(x, 90, SR) + (10 ** (lift / 20) - 1) * high)


def make(name, rng, v):
    """Lite gårdsplan runt, som för allt annat som är inspelat inomhus och tätt inpå. Svaret börjar när man klickar, utan tystnad före."""
    x = clear(variants()[name][v]())
    x = x[max(0, int(np.argmax(np.abs(x) > .03 * np.abs(x).max())) - int(.008 * SR)):]
    return resample_poly(room(x, SR, .28, .13, rng, bright=2600, stereo=False), OUT, SR)
