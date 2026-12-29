"""
Gårdens, gränssnittets och stridens ljud, klippta ur inspelningarna. En funktion per ljud; v är
varianten (0, 1, 2). Tiderna är sekunder i originalet. hit och gap letar upp anslaget och
tystnaden närmast, så att klippet börjar och slutar rätt.
"""
import numpy as np

from dsp import bandpass, fade, hz, lowpass, mix_in, mix_wrapped, room
from instruments import Accordion
from recordings import clip, envelope, gap, hit, unit

SR = 44100


def silence(secs):
    return np.zeros(int(secs * SR))


def dry(x, rng, amount=0.15, secs=0.25):
    """Lite gårdsplan runt det som är inspelat inomhus och tätt inpå: en kort, mörk studs."""
    return room(x, SR, secs, amount, rng, bright=2600, stereo=False)


def decay(x, tau):
    """Dör ut fortare än originalet."""
    return x * np.exp(-np.arange(len(x)) / SR / tau)


def lifted(x, lo, hi, amount):
    """Höjer ett band. Det mesta av en duns är bas, som en mobil eller en liten högtalare inte kan spela."""
    return x + amount * bandpass(x, lo, hi, SR, 1)


# ---- Arbetet ----

def yxa(rng, v):
    """Yxan i huggkubben, och vedträet som faller isär."""
    s = hit("yxa", (3.0, 8.9, 14.93)[v], SR)
    return dry(clip("yxa", s, s + .95, SR, fade_in=.001, fade_out=.35), rng)


def sag(rng, v):
    """Två drag fram och tillbaka med en handsåg."""
    name, a, b, speed = (("sag_1", 5.0, 6.9, .92), ("sag_2", 2.25, 4.25, 1.05), ("sag_1", 19.0, 20.9, .86))[v]
    a, b = gap(name, a, SR), gap(name, b, SR)
    return dry(clip(name, a, b, SR, hp=120, fade_in=.05, fade_out=.12, speed=speed), rng, .1)


def hammare(rng, v):
    """Spik i bräda, två till fyra slag."""
    name, hits = (("spik_1", (.32, .8, 1.3)), ("spik_2", (1.32, 2.08)), ("spik_1", (23.3, 24.2)))[v]
    a = hit(name, hits[0], SR)
    b = hit(name, hits[-1], SR) + .3
    return dry(clip(name, a, b, SR, hp=90, clean=9, fade_in=.001, fade_out=.18), rng)


def hammarslag(rng, v):
    """Ett enda slag med hammaren. Spelet spelar det i bildrutan där hammaren tar, så takten är figurens."""
    name, near = (("spik_1", .32), ("spik_1", .8), ("spik_1", 1.3), ("spik_2", 1.32), ("spik_2", 2.08))[v]
    a = hit(name, near, SR)
    return dry(clip(name, a, a + .4, SR, hp=90, clean=9, fade_in=.001, fade_out=.18), rng)


def sagdrag(rng, v):
    """Sågen ut och tillbaka en gång, lika långt som figurens drag (0,67 sekunder)."""
    a, b = ((19.55, 20.08), (20.08, 20.6), (20.6, 21.1), (5.2, 5.75))[v]
    a, b = gap("sag_1", a, SR, .07), gap("sag_1", b, SR, .07)
    return dry(clip("sag_1", a, b, SR, hp=120, fade_in=.03, fade_out=.06, speed=(b - a) / .64), rng, .1)


def smooth(x, attack=.004, body=.12):
    """Tar bort tändernas raspande ur ett sågdrag, så att bara fräset är kvar: som en hyvel, eller en klinga som går fort."""
    fast, slow = envelope(x, SR, attack), envelope(x, SR, body)
    return x / (fast + .04 * fast.max()) * slow


def hyvel(rng, v):
    """Ett drag med hyveln: ett jämnt fräs som börjar hårt och släpper när spånet går av."""
    a = gap("sag_1", (19.55, 20.6, 5.2)[v], SR, .07)
    x = smooth(clip("sag_1", a, a + .5, SR, hp=350, lp=6500, fade_in=.02, fade_out=.1, speed=(.8, .76, .84)[v]))
    return dry(fade(x * np.linspace(1, .55, len(x)), SR, .03, .1), rng, .1)


def klinga(rng, v):
    """Stocken trycks mot sågklingan: den tar i, river och går fri igen."""
    a = (2.3, 3.2, 10.9)[v]
    x = smooth(clip("sag_2", a, a + .95, SR, hp=500, lp=7500, speed=1.12), .003, .3)
    t = np.linspace(0, 1, len(x))
    # Klingan slår lite, ett tjugotal varv i sekunden
    x = x * (1 + .3 * np.sin(2 * np.pi * (21, 23, 20)[v] * np.arange(len(x)) / SR))
    return dry(fade(x * np.sin(np.pi * t ** .8) ** .7, SR, .05, .15), rng, .12)


def slip(rng, v):
    """Eggen mot slipstenen, ett varv."""
    a = (2.6, 11.0)[v]
    x = smooth(clip("sag_2", a, a + .7, SR, hp=2600, lp=9000, speed=1), .003, .2)
    return dry(fade(x * (1 + .35 * np.sin(np.linspace(0, 2 * np.pi, len(x)))), SR, .1, .2), rng, .1)


def balg(rng, v):
    """Bälgen trycks ihop: luften som går ner i glöden."""
    x = clip("anga", (4.2, 7.4)[v], (4.2, 7.4)[v] + .5, SR, hp=140, lp=(1500, 1300)[v], speed=.75)
    return dry(fade(unit(x) * np.sin(np.pi * np.linspace(0, 1, len(x)) ** .7), SR, .04, .15), rng, .1)


def klipp(rng, v):
    """Fårsaxen längs ryggen: åtta klipp på en och en tredjedels sekund, som figuren gör dem (klippa i art/people/arbete.py)."""
    out = silence(1.5)
    for k in range(8):
        name = f"bestick_{1 + (k + v) % 3}"
        s = hit(name, .07, SR, .06)
        snip = decay(clip(name, s, s + .16, SR, hp=2200, lp=9000, fade_in=.004, fade_out=.06, speed=1.1 + .06 * rng.uniform(-1, 1)), .025)
        mix_in(out, unit(snip), .083 + k * .1667, SR, .5 + .3 * rng.uniform(-1, 1))
        # Bladen glider mot varandra innan de möts
        slide = clip("salt", 1.3 + .4 * k, 1.38 + .4 * k, SR, hp=3000, fade_in=.03, fade_out=.02)
        mix_in(out, unit(slide), .03 + k * .1667, SR, .16)
    return dry(out, rng, .08)


def mjolk(rng, v):
    """Två strålar mjölk i hinken, en från var hand."""
    out = silence(.62)
    for k in range(2):
        jet = clip("skvatt", .06 + .03 * v, .24 + .03 * v, SR, hp=900, lp=7000, fade_in=.03, fade_out=.09, speed=(1.25, 1.12)[k] + .05 * v)
        mix_in(out, unit(jet), .03 + k * .27, SR, (.8, .65)[k])
    return fade(out, SR, .01, .1)


def _swirl(name, a, b, speed, lo, hi):
    """Vått och tjockt som rörs runt: ett plask i långsam fart, utan sina droppar."""
    x = clip(name, a, b, SR, hp=lo, lp=hi, speed=speed)
    return unit(x / (envelope(x, SR, .03) + .12 * np.abs(x).max()) * envelope(x, SR, .25))


def slev(rng, v):
    """Ett varv med sleven i grytan: den knackar i kanten, och soppan följer med runt."""
    out = silence(1.0)
    k = (1, 3, 4)[v]
    s = hit(f"trabit_{k}", .06, SR, .06)
    knock = decay(clip(f"trabit_{k}", s, s + .2, SR, hp=220, lp=3200, fade_in=.001, fade_out=.1, speed=(1.25, 1.15, 1.35)[v]), .03)
    mix_in(out, unit(knock), .02, SR, (.55, .3, .42)[v])
    # Järnet svarar lite
    s = hit("gryta_1", .1, SR)
    mix_in(out, unit(decay(clip("gryta_1", s, s + .3, SR, hp=300, lp=2200, fade_in=.002, fade_out=.2, speed=.7), .05)), .02, SR, (.2, .1, .15)[v])
    x = _swirl("kaffe", (1.0, 3.2, 5.1)[v], (1.0, 3.2, 5.1)[v] + .75, .9, 160, 1500)
    mix_in(out, x * np.sin(np.pi * np.linspace(0, 1, len(x))) ** .8, .1, SR, .75)
    return dry(fade(out, SR, .002, .1), rng, .1)


def paddel(rng, v):
    """Ett varv med paddeln i karet, 1,83 sekunder: den dras mot en, och skjuts ifrån en med ett plask."""
    out = silence(1.85)
    for at, level, speed in ((.05, 1, .62), (.95, .75, .7)):
        a = (1.0, .92, 1.1)[v]
        x = _swirl("plask_1", a, a + .6, speed * (1, .94, 1.07)[v], 130, 2600)
        x = x[:int(.85 * SR)]
        mix_in(out, x * np.sin(np.pi * np.linspace(0, 1, len(x)) ** .85) ** 1.2, at, SR, level)
    s = hit(f"trabit_{(2, 5, 1)[v]}", .06, SR, .06)
    wood = decay(clip(f"trabit_{(2, 5, 1)[v]}", s, s + .25, SR, hp=130, lp=1800, fade_in=.001, fade_out=.12, speed=.8), .04)
    mix_in(out, unit(wood), .9, SR, .4)
    return dry(fade(out, SR, .02, .12), rng, .12)


def grissla(rng, v):
    """Spaden in över ugnens tegel, stöten mot bakväggen, två ryck så att limpan släpper, och ut igen. Tiderna är rörelsens (gradda)."""
    out = silence(2.75)

    def drag(at, secs, level, near, speed):
        a = gap("sag_1", near, SR, .07)
        x = smooth(clip("sag_1", a, a + secs * speed, SR, hp=240, lp=2600, speed=speed), .004, .2)
        mix_in(out, unit(x * np.sin(np.pi * np.linspace(0, 1, len(x)) ** .8) ** .6), at, SR, level)

    drag(.0, .95, .8, (5.2, 19.55)[v], .62)
    s = hit("trabit_3", .06, SR, .06)
    knock = unit(decay(clip("trabit_3", s, s + .35, SR, hp=110, lp=2600, fade_in=.001, fade_out=.2, speed=(.75, .7)[v]), .05))
    mix_in(out, knock, .95, SR, .75)
    drag(1.05, .28, .4, 20.6, .7)
    drag(1.36, .26, .45, 20.08, .7)
    mix_in(out, knock, 1.6, SR, .35)
    drag(1.68, .85, .65, (19.55, 5.2)[v], .7)
    return dry(fade(out, SR, .03, .15), rng, .2)


def skinn(rng, v):
    """Handflatan över skinnet, ett varv."""
    a = (.55, 1.6, 2.9)[v]
    x = clip("handflator", a, a + .62, SR, hp=260, lp=4200, clean=9, speed=.75)
    x = x / (envelope(x, SR, .02) + .1 * np.abs(x).max()) * envelope(x, SR, .15)
    return dry(fade(x * np.sin(np.pi * np.linspace(0, 1, len(x)) ** .8) ** .8, SR, .04, .15), rng, .08)


def skruva(rng, v):
    """Skiftnyckeln tar nytt tag om muttern, och gängan gnisslar ett varv."""
    out = silence(.95)
    name = f"bestick_{1 + v}"
    s = hit(name, .07, SR, .06)
    mix_in(out, unit(decay(clip(name, s, s + .2, SR, hp=900, lp=7000, fade_in=.001, fade_out=.1, speed=.72), .03)), .02, SR, .6)
    a = (.6, 1.9, 3.1)[v]
    x = clip("kugghjul", a, a + .62, SR, hp=700, lp=5200, speed=1.05)
    mix_in(out, unit(x) * np.sin(np.pi * np.linspace(0, 1, len(x)) ** .7) ** .8, .16, SR, .6)
    return dry(fade(out, SR, .001, .1), rng, .12)


def trampa(rng, v):
    """Ett tramp på cykeln utan hjul: kedjan över kuggarna, två tag på ett varv, och slipstenen som surrar med."""
    n = int(1.3 * SR)
    t = np.arange(n) / SR
    a = (.5, 2.3)[v]
    x = unit(clip("kugghjul", a, a + 1.95, SR, hp=350, lp=4800, speed=1.45)[:n])
    x = np.pad(x, (0, n - len(x)))
    push = .35 + .65 * np.abs(np.sin(2 * np.pi * t / 1.25))
    return dry(fade(x * push, SR, .05, .12), rng, .1)

def eldraka(rng, v):
    """Rakan i glöden under röktunnan: tre tag på en dryg sekund och en halv, med krok mot plåt (elda i art/people/arbete.py)."""
    out = silence(2.2)
    for k in range(3):
        a = (.02, .16)[v] + .05 * k
        x = clip("skyffel", a, a + .36, SR, hp=420, lp=6500, fade_in=.05, fade_out=.14, speed=(.95, 1.02, .9)[k])
        mix_in(out, unit(x), .04 + k * .75, SR, (.8, 1, .7)[k])
    s = hit("platslag", .1, SR, .1)
    mix_in(out, unit(decay(clip("platslag", s, s + .3, SR, hp=350, lp=3000, fade_in=.001, fade_out=.2), .04)), .79, SR, .3)
    return dry(fade(out, SR, .004, .15), rng, .12)


def hacka(rng, v):
    """Hackan i stenen: ett hårt slag, och skärvor som ramlar."""
    near = (4.85, 8.1, 12.7)[v]
    s = hit("stenfall", near, SR)
    thud = unit(clip("stenfall", s, s + .6, SR, hp=95, fade_in=.001, fade_out=.25, speed=(1.15, 1.05, 1.25)[v]))
    out = silence(.8)
    mix_in(out, unit(lifted(thud, 900, 5000, 2)), 0, SR)
    mix_in(out, unit(decay(clip(f"stad_{v + 1}", 0, .2, SR, hp=1200, lp=6500, fade_in=.0005, speed=.8), .03)), 0, SR, .25)
    return dry(fade(out, SR, .001, .15), rng, .1)


def kratta(rng, v):
    """Ett drag med krattan genom gruset."""
    a = (.55, 1.55, 2.6)[v]
    x = clip("stenar", a, a + .42, SR, hp=350, lp=8000, clean=9, fade_in=.07, fade_out=.16, speed=.95)
    b = gap("grussteg", (1.45, 3.75, 6.05)[v], SR, .15)
    out = silence(.6)
    mix_in(out, unit(x), 0, SR, .6)
    mix_in(out, unit(clip("grussteg", b + .05, b + .45, SR, hp=400, fade_in=.1, fade_out=.2, speed=.9)), .03, SR, .6)
    return fade(out, SR, .01, .08)


def sten(rng, v):
    """Stenar som skrapar mot varandra, och en som faller på högen."""
    a, drop, length = ((1.35, 4.85, .55), (2.45, 8.1, .5), (.45, 12.7, .6))[v]
    out = silence(length + .75)
    scrape = clip("stenar", a, a + length * .75, SR, hp=150, clean=9, fade_in=.08, fade_out=.12, speed=.75)
    mix_in(out, unit(scrape), 0, SR, .3)
    s = hit("stenfall", drop, SR)
    thud = unit(clip("stenfall", s, s + .6, SR, hp=95, fade_in=.001, fade_out=.25))
    mix_in(out, unit(lifted(thud, 400, 4000, 2)), length, SR)
    return dry(out, rng, .1)


def lie(rng, v):
    """Ett tag med lien: en kvist genom luften i halva farten, och gräs som ruskas."""
    swing, grass = ((3.86, 5.45), (4.86, 6.95), (6.72, 4.2))[v]
    out = silence(.8)
    whizz = clip("kvist", swing - .09, swing + .2, SR, hp=250, fade_in=.05, fade_out=.2, speed=.55)
    mix_in(out, unit(whizz), .06, SR, .55)
    rustle = clip("gras", grass, grass + .62, SR, hp=1800, fade_in=.1, fade_out=.3)
    mix_in(out, unit(rustle) * np.sin(np.pi * np.linspace(0, 1, len(rustle)) ** .8) ** 1.5, .1, SR, .75)
    return fade(out, SR, .02, .1)


def plask(rng, v):
    if v == 0:
        return clip("plask_1", .87, 2.05, SR, fade_out=.4)
    if v == 1:
        return clip("plask_2", .02, .86, SR, fade_in=.002, fade_out=.4)
    return clip("plask_3", 0, .56, SR, fade_in=.002, fade_out=.25, speed=.85)


def kvarn(rng, v):
    """Drevets kuggar, och stenen som går runt: en handvevad kaffekvarn i mindre än halva farten."""
    cogs = clip("kugghjul", .42, 3.55, SR, hp=70, fade_in=.4, fade_out=.8, speed=.9)
    stone = clip("kaffekvarn", 18.0, 19.65, SR, hp=80, lp=2200, fade_in=.4, fade_out=.8, speed=.48)
    out = np.zeros(max(len(cogs), len(stone)))
    mix_in(out, cogs / np.std(cogs), 0, SR, .8)
    mix_in(out, stone / np.std(stone), 0, SR, .7)
    return out


def stad(rng, v):
    """Hammaren på städet."""
    x = clip(f"stad_{v + 1}", 0, 1.3, SR, hp=130, fade_in=.0005, fade_out=.7)
    return dry(decay(x, .55), rng, .15)


def spade(rng, v):
    """Ett tag med spaden: bladet i jorden, och jorden som landar bredvid."""
    out = silence(1.25)
    a = (.0, .22, .1)[v]
    mix_in(out, unit(clip("skyffel", a, a + .42, SR, hp=160, lp=7000, fade_in=.02, fade_out=.14, speed=(.85, .78, .92)[v])), 0, SR, .8)
    b = gap("grussteg", (1.45, 3.75, 6.05)[v], SR, .15)
    lands = clip("grussteg", b + .1, b + .55, SR, hp=150, lp=5500, fade_in=.01, fade_out=.25, speed=.8)
    mix_in(out, unit(lands), .62, SR, .55)
    d = hit("duns_2", .47, SR)
    mix_in(out, unit(clip("duns_2", d, d + .3, SR, hp=80, fade_in=.001, fade_out=.18, speed=.8)), .63, SR, .3)
    return dry(fade(out, SR, .004, .1), rng, .12)


def bryta(rng, v):
    """Kofoten: en bräda som ger sig, spikarna som släpper."""
    a, b = ((1.12, 1.75), (2.2, 2.95), (.02, .62))[v]
    x = unit(clip("splitter", a, b, SR, hp=130, fade_in=.004, fade_out=.2, speed=(.85, .8, .9)[v]))
    out = silence(1.1)
    mix_in(out, x, 0, SR)
    s = hit(f"vedtra_{1 + v}", (.3, .36, .49)[v], SR)
    mix_in(out, unit(clip(f"vedtra_{1 + v}", s, s + .5, SR, hp=80, fade_in=.001, fade_out=.25, speed=.85)), .55, SR, .45)
    return dry(fade(out, SR, .002, .1), rng, .15)


def brak(rng, v):
    """Ett hus som rasar: stommen knäcks, virket faller i högar och de sista plankorna lägger sig."""
    out = silence(3.2)
    mix_in(out, unit(clip("stam", (.55, .85)[v], 2.2, SR, hp=70, fade_in=.01, fade_out=.8, speed=(.92, .84)[v])), 0, SR, .5)
    mix_in(out, unit(clip("stock", 0, 2.4, SR, hp=60, fade_in=.02, fade_out=.8, speed=(.85, .78)[v])), .25, SR, 1)
    for at, level, speed in ((.05, .75, .8), (.5, .7, .85), (.85, .8, .75), (1.2, .6, .9), (1.6, .45, .8), (2.05, .28, 1)):
        k = int(rng.integers(1, 4))
        s = hit(f"vedtra_{k}", (.3, .36, .49)[k - 1], SR)
        mix_in(out, unit(clip(f"vedtra_{k}", s, s + .8, SR, hp=60, fade_in=.001, fade_out=.3, speed=speed * rng.uniform(.95, 1.05))),
               at + rng.uniform(-.05, .05), SR, level)
    return dry(fade(out, SR, .004, .5), rng, .22, .5)


def trad_faller(rng, v):
    """Trädet knakar och lutar sig, och efter 1,15 sekunder (FallingTree.Fall) slår det i marken med kronan före."""
    out = silence(2.6)
    crack = unit(clip("stam", .3, 1.6, SR, hp=90, fade_in=.02, fade_out=.5))
    mix_in(out, crack, 0, SR, .7)
    crown = unit(clip("gras", 6.1, 7.5, SR, hp=350, fade_in=.35, fade_out=.6, speed=.75))
    mix_in(out, crown, .55, SR, .55)
    a = hit("duns_1", .62, SR)
    mix_in(out, unit(lifted(clip("duns_1", a, a + .5, SR, hp=45, fade_in=.001, fade_out=.25, speed=.55), 150, 900, 2)), 1.12, SR, 1)
    b = hit("vedtra_2", .36, SR)
    mix_in(out, unit(clip("vedtra_2", b, b + .7, SR, hp=80, fade_in=.001, fade_out=.3, speed=.7)), 1.14, SR, .5)
    return dry(fade(out, SR, .01, .4), rng, .2, .5)


def stickor(rng, v):
    """Stålstickor mot varandra."""
    out = silence(1.5)
    s, k = .02, 0
    while s < 1.3:
        name = f"bestick_{1 + k % 3}"
        a = hit(name, .05, SR, .05)
        tick = decay(clip(name, a, a + .12, SR, hp=1200, fade_in=.0005, speed=rng.uniform(.92, 1.08)), .018)
        mix_in(out, unit(tick), s, SR, rng.uniform(.45, 1))
        s += rng.choice([.12, .15, .27]) + rng.uniform(0, .02)
        k += 1
    return out


# ---- Djuren ----

def hona(rng, v):
    name, a, b = (("hona_1", 2.75, 4.75), ("hona_2", .27, 1.32), ("hona_3", 5.13, 6.78))[v]
    return clip(name, gap(name, a, SR, .08), gap(name, b, SR, .08), SR, hp=180, clean=12, fade_in=.02, fade_out=.08)


def gas(rng, v):
    name, a, b = (("gas_1", 3.78, 4.6), ("gas_2", .315, .99), ("gas_1", 5.5, 6.35))[v]
    return clip(name, a, b, SR, hp=200, clean=14, fade_in=.03, fade_out=.25)


def gris(rng, v):
    name, a, b = (("gris_1", .23, 1.04), ("gris_2", .7, 1.55), ("gris_3", .11, 1.0))[v]
    return clip(name, a, b, SR, hp=70, clean=12, fade_in=.015, fade_out=.12)


def ko(rng, v):
    name, a, b = (("ko_1", .1, 2.45), ("ko_2", 2.78, 5.2))[v]
    return dry(clip(name, a, b, SR, hp=70, clean=10, fade_in=.05, fade_out=.18), rng, .2, .5)


def far(rng, v):
    a, b = ((.82, 2.6), (3.95, 5.2))[v]
    return dry(clip("far", a, b, SR, hp=150, clean=12, fade_in=.03, fade_out=.12), rng, .1)


def hund(rng, v):
    """En stor hund som skäller långsamt."""
    a, b = ((4.8, 5.45), (2.38, 2.8), (10.25, 11.35))[v]
    return dry(lifted(clip("hund", a, b, SR, hp=90, fade_in=.01, fade_out=.1), 900, 4500, 1.5), rng, .2, .4)


def tupp(rng, v):
    return dry(clip("tupp", 5.98, 8.35, SR, hp=250, clean=12, fade_in=.02, fade_out=.12), rng, .35, .9)


def kraka(rng, v):
    """En kråka som lyfter och säger ifrån."""
    a, b = ((.2, 1.85), (5.65, 6.85), (6.75, 7.75))[v]
    a, b = gap("krakor", a, SR, .12), gap("krakor", b, SR, .12)
    return room(clip("krakor", a, b, SR, hp=350, fade_in=.02, fade_out=.1), SR, 1.2, .35, rng, bright=2600, stereo=False)


def groda(rng, v):
    """En groda som hoppar i tjärnen: ett plums, inte ett plask."""
    x = clip("plums", (.0, .37)[v], (.36, .62)[v], SR, hp=90, lp=3800, fade_in=.002, fade_out=.15, speed=.8)
    return dry(x, rng, .15)


def jama(rng, v):
    """Sixten svarar: ett kort jamande eller ett kurr."""
    x = clip("katt_1", .2, 1.3, SR, hp=250, clean=9, fade_in=.02, fade_out=.25) if v == 0 else \
        clip("katt_2", .03, .8, SR, hp=150, clean=12, fade_in=.03, fade_out=.15)
    return dry(x, rng, .12)


def kattilska(rng, v):
    """Sixten är jagad och tycker inte om det."""
    return dry(clip("katt_3", .35, 1.45, SR, hp=300, clean=6, fade_in=.12, fade_out=.3), rng, .12)


def uggla(rng, v):
    """Kattugglan i skogsbrynet: ett långt rop, tyst, och så det darrande svaret."""
    x = clip("uggla", 0, 5.6, SR, hp=350, lp=5000, clean=9, fade_in=.1, fade_out=.3)
    return fade(room(x, SR, 1.8, .4, rng, bright=2600, stereo=False), SR, .05, .8)


def gok(rng, v):
    """Göken en bit bort: fyra rop."""
    a = gap("gok", (19.0, 24.5)[v], SR, .5)
    b = gap("gok", a + 5.6, SR, .5)
    x = bandpass(clip("gok", a, b, SR, hp=350, clean=20, fade_in=.05, fade_out=.1), 420, 1500, SR)
    return room(x, SR, 1.8, .5, rng, bright=2200, stereo=False)


# ---- Gränssnittet ----

def klick(rng, v):
    """En träknapp under en tumme."""
    a = hit("trabit_1", .004, SR, .004)
    return lowpass(decay(clip("trabit_1", a, a + .09, SR, hp=200, fade_in=.0005), .014), 3000, SR)


def placera(rng, v):
    """En trämodell som ställs på bordet och rättas till."""
    out = silence(.55)
    a = hit("trabit_2", .01, SR, .01)
    for at, speed, level in ((0, .55, 1), (.13, .75, .3)):
        mix_in(out, unit(decay(clip("trabit_2", a, a + .22, SR, hp=70, fade_in=.0005, speed=speed), .07)), at, SR, level)
    return dry(lowpass(out, 3800, SR), rng, .12)


def klart(rng, v):
    """Två sista hammarslag och ett kort ackord på dragspelet."""
    out = silence(1.9)
    for at, near in ((0, .8), (.19, 1.3)):
        a = hit("spik_1", near, SR)
        mix_in(out, unit(clip("spik_1", a, a + .2, SR, hp=90, fade_in=.001)), at, SR, .75)
    squeeze = Accordion(SR)
    for at, secs, chord in ((.42, .17, (62, 69, 74)), (.62, .5, (62, 69, 74, 78))):
        for m in chord:
            mix_in(out, squeeze.note(hz(m), secs, rng), at, SR, .07)
    return dry(out, rng, .2, .4)


def trasko(rng, v):
    """Två steg i träskor: någon vänder sig om."""
    near = (.3, 1.6)[v]
    out, at = silence(.6), 0
    for k in range(2):
        a = hit("traskor", near + .62 * k, SR, .3)
        mix_in(out, unit(decay(clip("traskor", a, a + .2, SR, hp=130, lp=4500, fade_in=.001, fade_out=.08, speed=.9), .05)), at, SR, (1, .7)[k])
        at += .21 + rng.uniform(0, .02)
    return dry(out, rng, .1)


def skaft(rng, v):
    """Gruppen har hört: ett skaft som stöts i marken."""
    out = silence(.4)
    a = hit("trabit_4", .01, SR, .01)
    mix_in(out, unit(decay(clip("trabit_4", a, a + .2, SR, hp=90, lp=2600, fade_in=.0005, speed=(.5, .56)[v]), .05)), 0, SR, .6)
    b = hit("duns_5", .28, SR)
    mix_in(out, unit(clip("duns_5", b, b + .25, SR, hp=80, lp=1800, fade_in=.001, fade_out=.12)), .003, SR, .8)
    return dry(fade(out, SR), rng, .1)


def varning(rng, v):
    """En koskälla, två klämtningar."""
    out = silence(1.5)
    for name, at, level in (("koskalla_1", 0, 1), ("koskalla_2", .3, .7)):
        a = hit(name, .13, SR)
        mix_in(out, unit(decay(clip(name, a, a + 1.2, SR, hp=200, fade_in=.001, fade_out=.4), .3)), at, SR, level)
    return dry(out, rng, .15, .4)


# ---- Striden ----

# I de här två kommer ett svagt anslag först. I spelet ska det stora höras i samma bildruta som slaget tar, så där börjar klippet.
MAIN = {"duns_5": .355, "vedtra_1": .335}


def traff(rng, v):
    """En räfsa mot en rock: en duns i något mjukt, med lite trä."""
    name, near, speed = (("duns_1", .62, 1), ("duns_2", .47, 1.05), ("duns_3", .36, .85), ("duns_4", .15, 1), ("duns_5", .28, .95))[v]
    a = MAIN.get(name) or hit(name, near, SR)
    out = silence(.45)
    thud = unit(clip(name, a, a + .4, SR, hp=110, fade_in=.001, fade_out=.2, speed=speed))
    mix_in(out, unit(lifted(thud, 250, 1600, 4)), 0, SR)
    wood = f"trabit_{1 + v % 2}"
    b = hit(wood, .006, SR, .006)
    mix_in(out, unit(decay(clip(wood, b, b + .15, SR, hp=150, fade_in=.0005, speed=(.8, .9, .7, .85, .75)[v]), .03)), .004, SR, .3)
    return dry(fade(out, SR), rng, .1)


def katapult(rng, v):
    """Vedkatapultens arm slår i stoppet, veden susar iväg och repet knarrar efter. Smällen är först: då släpper armen."""
    out = silence(.95)
    mix_in(out, unit(clip("stam", .3, .75, SR, hp=150, fade_in=.03, fade_out=.12, speed=(1.1, 1)[v])), .3, SR, .16)
    a = hit("trabit_5", .01, SR, .01)
    mix_in(out, unit(lifted(clip("trabit_5", a, a + .25, SR, hp=80, fade_in=.0005, fade_out=.1, speed=(.42, .38)[v]), 250, 1800, 2)), 0, SR, 1)
    d = hit("duns_1", .62, SR)
    mix_in(out, unit(clip("duns_1", d, d + .35, SR, hp=60, fade_in=.001, fade_out=.2, speed=.7)), 0, SR, .6)
    mix_in(out, unit(clip("kvist", (3.77, 4.77)[v], (4.06, 5.06)[v], SR, hp=180, fade_in=.05, fade_out=.2, speed=.45)), .02, SR, .5)
    return dry(fade(out, SR, .004, .1), rng, .12)


def parad(rng, v):
    """Slaget som togs emot: skaft mot skaft, hårt och torrt, och ett litet skrap när de glider isär."""
    name, speed = (("trabit_3", .72), ("trabit_4", .8), ("trabit_5", .62))[v]
    out = silence(.4)
    a = hit(name, .01, SR, .01)
    knock = unit(decay(clip(name, a, a + .25, SR, hp=160, fade_in=.0005, speed=speed), .05))
    mix_in(out, unit(lifted(knock, 700, 3500, 1.2)), 0, SR)
    mix_in(out, knock, .045 + .01 * v, SR, .28)
    return dry(fade(out, SR), rng, .12)


def lock(rng, v):
    """Ett slag i ett grytlock som någon håller i: handen dämpar det genast."""
    name = f"gryta_{v + 1}"
    a = hit(name, .02, SR, .02)
    ring = unit(decay(clip(name, a, a + .7, SR, hp=180, fade_in=.0005, speed=(.82, .7)[v]), .09))
    out = silence(.6)
    mix_in(out, ring, 0, SR, .8)
    b = hit("duns_2", .47, SR)
    mix_in(out, unit(clip("duns_2", b, b + .3, SR, hp=110, fade_in=.001, fade_out=.15)), 0, SR, .7)
    return dry(fade(out, SR), rng, .1)


def piska(rng, v):
    """Ångpiskans mattpiskor: smällen när de tar, som när mattorna piskas till jul. Vinandet är bara det sista av svepet."""
    out = silence(.5)
    mix_in(out, unit(clip("kapp", .12, .3, SR, hp=250, fade_in=.02, fade_out=.1, speed=(.8, .72, .88)[v])), 0, SR, .2)
    mix_in(out, unit(lifted(clip("madrass", .025, .5, SR, hp=90, fade_in=.001, fade_out=.25, speed=(1, .9, 1.12)[v]), 400, 4000, 2.5)), 0, SR, 1)
    return dry(fade(out, SR, .004, .1), rng, .15)


def tung(rng, v):
    """Något stort som springer rakt in i något: en so, en ko eller en karl i full fart."""
    out = silence(.75)
    for name, near, speed, at, level in ((("duns_1", .62, .62, 0, 1), ("duns_4", .15, .7, .05, .7), ("duns_2", .47, .8, .17, .3)),
                                         (("duns_5", .28, .58, 0, 1), ("duns_1", .62, .75, .06, .6), ("duns_4", .32, .85, .2, .3)))[v]:
        a = MAIN.get(name) or hit(name, near, SR)
        x = unit(clip(name, a, a + .4, SR, hp=70, fade_in=.001, fade_out=.2, speed=speed))
        mix_in(out, unit(lifted(x, 200, 1400, 3)), at, SR, level)
    return dry(fade(out, SR), rng, .12)


def fallan(rng, v):
    """Råttfällan slår igen: fjädern och bygeln mot brädan."""
    out = silence(.6)
    a = hit("fjader", .1, SR, .1)
    mix_in(out, unit(clip("fjader", a, a + .4, SR, hp=300, fade_in=.0005, fade_out=.2, speed=1.25)), 0, SR, .55)
    for at, level, speed in ((.018, 1, 1.15), (.085, .3, 1.3)):
        b = hit("trabit_3", .01, SR, .01)
        mix_in(out, unit(decay(clip("trabit_3", b, b + .16, SR, hp=250, fade_in=.0005, speed=speed), .02)), at, SR, level)
    return dry(out, rng, .1)


def agg(rng, v):
    """Ett ägg som landar: skalet, och det som var i det."""
    out = silence(.5)
    a = hit("smull", (.03, .24, .4)[v], SR, .06)
    mix_in(out, unit(decay(clip("smull", a, a + .14, SR, hp=500, fade_in=.0005, fade_out=.05), .04)), 0, SR, .7)
    mix_in(out, unit(decay(clip("skvatt", .02, .4, SR, hp=200, lp=6500, fade_in=.002, fade_out=.15, speed=(1.05, .95, 1.15)[v]), .09)), .01, SR, .6)
    return dry(fade(out, SR), rng, .1)


def frusta(rng, v):
    """Hästen frustar."""
    a, b = ((.38, 1.0), (1.95, 2.55))[v]
    return dry(clip("frustning", a, b, SR, hp=90, fade_in=.02, fade_out=.15), rng, .15)


def cykelklocka(rng, v):
    """Prästens ringklocka: ett par tag med tummen."""
    if v == 0:
        a = hit("ringklocka_1", 1.0, SR, .1)
        x = clip("ringklocka_1", a, a + 1.1, SR, hp=700, fade_in=.001, fade_out=.7)
    else:
        x = clip("ringklocka_2", 0, 1.1, SR, hp=700, fade_in=.001, fade_out=.6)
    return dry(lowpass(x, 9000, SR, 1), rng, .15, .4)


def cykelstod(rng, v):
    """Cykeln ställs på stödet: fjädern, järnet som slår i ramen, och klockan som skallrar till av stöten."""
    out = silence(.6)
    a = hit("fjader", .1, SR, .1)
    mix_in(out, unit(decay(clip("fjader", a, a + .3, SR, hp=400, fade_in=.0005, fade_out=.15, speed=(1.1, 1.25)[v]), .06)), 0, SR, .5)
    b = hit("platslag", .3, SR, .3)
    mix_in(out, unit(decay(clip("platslag", b, b + .3, SR, hp=350, lp=5200, fade_in=.0005, fade_out=.15, speed=(1.5, 1.7)[v]), .035)), .05, SR, .6)
    c = hit("ringklocka_1", 1.0, SR, .1)
    mix_in(out, unit(decay(clip("ringklocka_1", c, c + .5, SR, hp=900, fade_in=.001, fade_out=.3), .09)), .06, SR, .2)
    return dry(fade(out, SR), rng, .12)


def rafsa_ur(rng, v):
    """Räfsans skaft mot cykelns ram, när den tas därifrån eller läggs tillbaka: trä mot järn, och ett litet skrap."""
    name, speed = (("trabit_4", .95), ("trabit_3", .9))[v]
    out = silence(.4)
    a = hit(name, .01, SR, .01)
    knock = unit(decay(clip(name, a, a + .2, SR, hp=180, fade_in=.0005, speed=speed), .04))
    mix_in(out, knock, 0, SR, .8)
    mix_in(out, knock, .075 + .02 * v, SR, .4)
    b = hit("platslag", .3, SR, .3)
    mix_in(out, unit(decay(clip("platslag", b, b + .2, SR, hp=500, lp=4500, fade_in=.0005, fade_out=.1, speed=1.9), .02)), .002, SR, .25)
    return dry(fade(out, SR), rng, .1)


def vedtra(rng, v):
    """Vedträn som dunsar i marken och rullar."""
    name, near, length = (("vedtra_1", .3, .85), ("vedtra_2", .36, .75), ("vedtra_3", .49, .85))[v]
    a = MAIN.get(name) or hit(name, near, SR)
    return dry(clip(name, a, a + length, SR, hp=60, fade_in=.001, fade_out=.3, speed=.92), rng, .1)


def slangbella(rng, v):
    """Gummit som slår och karten som visslar iväg."""
    out = silence(.5)
    a = hit("gummiband", .17, SR)
    snap = decay(clip("gummiband", a, a + .25, SR, hp=150, fade_in=.0005, speed=(1.35, 1.5, 1.25)[v]), .028)
    mix_in(out, unit(snap), 0, SR, .8)
    whizz = clip("vinande", .02, .3, SR, hp=600, fade_in=.02, fade_out=.18, speed=(1.2, 1.35, 1.08)[v])
    mix_in(out, unit(whizz), .02, SR, .55)
    return fade(out, SR, .0005, .08)


def salthagel(rng, v):
    """Skottet, plåthinken och saltet som regnar."""
    out = silence(1.9)
    a = hit("hagelbossa", .22, SR)
    mix_in(out, unit(clip("hagelbossa", a, a + 1.4, SR, hp=75, clean=9, fade_in=.0005, fade_out=.8)), 0, SR)
    b = hit("platslag", 3.95, SR)
    mix_in(out, unit(clip("platslag", b, b + 1.2, SR, hp=180, fade_in=.001, fade_out=.8)), .012, SR, .75)
    salt = clip("salt", 1.5, 2.6, SR, hp=2000, clean=9, fade_in=.02, fade_out=.6)
    mix_in(out, decay(unit(salt), .35), .09, SR, .3)
    return dry(out, rng, .25, .8)


def vas(rng, v):
    """Gåsen väser. Inspelningen är en människa som väser; en gås gör det på samma sätt."""
    a, b = ((2.85, 4.25), (1.15, 2.1), (17.1, 17.95))[v]
    return bandpass(clip("vasning", a, b, SR, hp=500, fade_in=.05, fade_out=.25), 900, 9000, SR, 1)


def running(x, shortest, longest):
    """En slinga av något som går jämnt: ett helt antal slag, funnet genom att jämföra ljudet med sig självt."""
    w = int(.5 * SR)
    e = envelope(x, SR, .015)
    start = int(.4 * SR)
    length = max(range(int(shortest * SR), int(longest * SR), 40),
                 key=lambda n: np.corrcoef(e[start:start + 4 * w:20], e[start + n:start + n + 4 * w:20])[0, 1])
    fine = max(range(length - 400, length + 400, 2),
               key=lambda n: np.corrcoef(x[start:start + w], x[start + n:start + n + w])[0, 1])
    # Det som kommer före början tonas in över slutet.
    m = int(.12 * SR)
    loop = x[start:start + fine].copy()
    ramp = np.linspace(0, 1, m)
    loop[-m:] = loop[-m:] * np.sqrt(1 - ramp) + x[start - m:start] * np.sqrt(ramp)
    return loop


def traktor(rng, v):
    """En motor på tomgång i lägre varv."""
    return running(lifted(clip("tomgang", .5, 13.5, SR, hp=50, speed=.82, fade_out=.01), 250, 2800, 2), 3.6, 6.5)


def angmaskin(rng, v):
    """
    Brygghuspannan på hjul: små snabba pustar, varannan starkare, ett sus av ånga och kuggarna som går med. Pustarna är ett
    ånglok i sakta mak, var och en kortad till en liten maskins.
    """
    beat, count = .39, 10
    out = silence(beat * count)
    puffs = [hit("anglok", near, SR, .25) for near in (.32, 1.95, 3.27, 4.92, 6.27, 7.95)]
    for i in range(count):
        a = puffs[i % len(puffs)]
        puff = decay(clip("anglok", a, a + .7, SR, hp=170, lp=6000, fade_in=.045, fade_out=.2, speed=1.12), .15)
        mix_wrapped(out, unit(lifted(puff, 250, 1200, 1)), i * beat + rng.uniform(-.008, .008), SR, (1, .62)[i % 2] * rng.uniform(.9, 1.08))
    n = len(out)
    for i in range(3):
        a = 1 + 2.2 * i
        hiss = clip("anglok", a, a + 2 * n / SR / 3, SR, hp=1200, lp=6500, fade_in=.6, fade_out=.6)
        mix_wrapped(out, unit(hiss), i * n / SR / 3, SR, .3)
        cogs = clip("kugghjul", .42 + .2 * i, .42 + .2 * i + 2 * n / SR / 3 * .9, SR, hp=200, lp=3500, fade_in=.6, fade_out=.6, speed=.9)
        mix_wrapped(out, unit(cogs), i * n / SR / 3 + .3, SR, .07)
    return out


def skrinda(rng, v):
    """Hästen i trav och skrindan efter: hovar, hjul och trä som knakar."""
    return running(lifted(clip("hastskjuts", 0, 6.4, SR, hp=90, lp=8000, fade_out=.01), 300, 2500, .8), 2.2, 4)


def bil(rng, v):
    """Mejeribilen: motorn på väg, och kannorna som skallrar på flaket."""
    loop = unit(running(lifted(clip("lastbil", 0, 8.7, SR, hp=60, lp=4500, fade_out=.01, speed=1.18), 200, 1800, 1.5), 2.5, 4.5))
    for _ in range(int(len(loop) / SR * 3)):
        name = f"gryta_{1 + int(rng.integers(0, 2))}"
        a = hit(name, .02, SR, .02)
        can = unit(decay(clip(name, a, a + .3, SR, hp=350, fade_in=.0005, speed=rng.uniform(.8, 1)), .035))
        mix_wrapped(loop, can, rng.uniform(0, len(loop) / SR), SR, rng.uniform(.2, .55))
    return loop


def suck(rng, v):
    name, a, b, speed = (("suck_1", 2.12, 3.35, 1), ("suck_2", .08, 1.35, 1.08), ("suck_3", 1.4, 2.35, 1))[v]
    return clip(name, a, b, SR, hp=80, clean=12, fade_in=.03, fade_out=.45, speed=speed)


# ---- Stunderna ----

def kyrkklocka(rng, v):
    """Sex slag från en klocka på andra sidan sjön."""
    x = clip("klocka", 0, 11.1, SR, hp=120, fade_in=.003, fade_out=1.4)
    x = lowpass(lowpass(x, 1900, SR), 3500, SR)
    return fade(room(x, SR, 2.6, .6, rng, bright=1700, stereo=False), SR, .003, 1.5)


def vallingklocka(rng, v):
    """Gårdens klocka ringer hastigt: någon håller på att ta ett hus. Liten, nära och ivrig, inte som kyrkans."""
    x = clip("gardsklocka", 0, 3.0, SR, hp=250, fade_in=.02, fade_out=1.3)
    return dry(lowpass(x, 6500, SR, 1), rng, .2, .5)


def snarklocka(rng, v):
    """Ett slag ur en väggklocka: snårets klocka har börjat gå, och den går för oss."""
    a = hit("vaggur_1", 1.12, SR, .15)
    return clip("vaggur_1", a, a + 2.4, SR, hp=120, clean=6, fade_in=.001, fade_out=1.3, speed=1.12)


def snarklocka_granne(rng, v):
    """Två slag ur en större och mörkare klocka: den går för grannen."""
    a = hit("vaggur_2", .02, SR, .02)
    return clip("vaggur_2", a, a + 2.9, SR, hp=90, clean=6, fade_in=.001, fade_out=1.2, speed=.8)


def tick(rng, v):
    """Ett tick eller ett tack ur ett bordsur."""
    a = hit("bordsur", (.27, .69)[v], SR, .08)
    return dry(clip("bordsur", a, a + .22, SR, hp=350, fade_in=.0005, fade_out=.1), rng, .1)


def koppar(rng, v):
    """En kopp på ett fat, och en sked som går runt."""
    name = f"kopp_{v + 1}"
    out = silence(1.7)
    a = hit(name, (.03, .02, .28)[v], SR, .06)
    mix_in(out, unit(decay(clip(name, a, a + .55, SR, hp=500, fade_in=.0005, fade_out=.25), .12)), 0, SR, .7)
    s = (.35, .75, .5)[v]
    stir = clip("sked", s, s + 1.1, SR, hp=900, fade_in=.05, fade_out=.3)
    mix_in(out, unit(stir), .45, SR, .4)
    return dry(fade(out, SR, .001, .2), rng, .12)


def prassel(rng, v):
    """Någon går genom snåret eller säden: grenar som viker undan och slår tillbaka."""
    a, b = ((1.3, 2.35), (2.65, 3.75), (6.1, 7.4))[v]
    x = clip("gras", a, b, SR, hp=500, lp=8500, fade_in=.15, fade_out=.4, speed=.85)
    return x * np.sin(np.pi * np.linspace(0, 1, len(x)) ** .8)


def port(rng, v):
    """En tung dörr som slår igen: huset har bytt ägare."""
    a = hit("port", .22, SR, .2)
    return dry(clip("port", a, a + 1.1, SR, hp=60, fade_in=.001, fade_out=.5), rng, .2, .4)


def kaffepanna(rng, v):
    """Pannan puttrar och locket skallrar."""
    out = clip("kaffe", .1, 3.3, SR, hp=120, clean=9, fade_in=.25, fade_out=.8)
    out = out / np.std(out)
    for at, near, level in ((.9, 9.35, 2.2), (2.0, 10.35, 1.6)):
        a = hit("lock", near, SR, .2)
        mix_in(out, unit(clip("lock", a, a + .35, SR, hp=500, fade_in=.001, fade_out=.2)), at, SR, level)
    return out


def dorr(rng, v):
    """En trädörr som öppnas och går igen, eller bara går igen."""
    shut = hit("dorr", 5.28, SR)
    closing = unit(clip("dorr", shut, shut + .85, SR, hp=70, fade_in=.002, fade_out=.3))
    if v:
        return dry(closing, rng)
    out = silence(1.95)
    mix_in(out, unit(clip("dorr", 2.85, 3.75, SR, hp=70, fade_in=.02, fade_out=.1)), 0, SR, .5)
    mix_in(out, closing, 1.0, SR)
    return dry(out, rng)


def steg(rng, v):
    """Två steg i grus."""
    a = gap("grussteg", (1.45, 3.75, 6.05)[v], SR, .15)
    b = gap("grussteg", a + 1.15, SR, .15)
    return clip("grussteg", a, b, SR, hp=260, clean=9, fade_in=.03, fade_out=.1)


# ---- Stridens egna rörelser ----
# De som hörs någon gång per strid (game/View/Flourishes.cs). Var och en börjar i bildrutan där den syns, och spelet visar tolv i sekunden.

FRAME = 1 / 12


def spott(rng, v):
    """Spottar i nävarna, och gnuggar dem fyra tag mot varandra. Handflatorna tar vid en och en halv bildruta senare."""
    out = silence(.62)
    a = (1.165, 1.515, 1.17)[v]
    mix_in(out, unit(clip(f"spott_{v + 1}", a, a + .2, SR, hp=250, lp=9000, fade_in=.001, fade_out=.12)), 0, SR, .8)
    b = (.63, 1.7, 3.05)[v]
    mix_in(out, unit(clip("handflator", b, b + .45, SR, hp=300, lp=8000, clean=9, fade_in=.03, fade_out=.1)), 1.6 * FRAME, SR, .55)
    return dry(fade(out, SR, .001, .05), rng, .08)


def mossa_ner(rng, v):
    """Mössan landar i gräset: nästan bara gräset."""
    out = silence(.4)
    a = (1.9, 3.1)[v]
    mix_in(out, unit(clip("gras", a, a + .3, SR, hp=500, lp=6500, clean=9, fade_in=.008, fade_out=.22)), 0, SR, .6)
    d = hit("duns_5", .355, SR, .03)
    mix_in(out, unit(clip("duns_5", d, d + .16, SR, hp=170, lp=1700, fade_in=.002, fade_out=.1, speed=(1.5, 1.35)[v])), 0, SR, .7)
    return dry(fade(out, SR), rng, .08)


def mossa_damm(rng, v):
    """Mössan mot låret, så att dammet ryker, eller på plats på huvudet."""
    name, near, speed = (("duns_2", .47, 1.6), ("duns_4", .15, 1.5), ("duns_1", .62, 1.7))[v]
    a = hit(name, near, SR)
    x = decay(clip(name, a, a + .24, SR, hp=220, lp=4200, fade_in=.002, fade_out=.1, speed=speed), .05)
    return dry(fade(unit(lifted(x, 500, 2500, 2)), SR), rng, .1)


def mossa_svep(rng, v):
    """Mössan genom luften, ett tag."""
    x = clip("kapp", 0, .36, SR, hp=260, lp=2300, fade_in=.05, fade_out=.16, speed=(.95, .85, 1.05)[v])
    return dry(unit(x), rng, .05)


def rafsa_faller(rng, v):
    """Räfsan faller omkull: skaftet i gräset, en liten studs, och så ligger den."""
    out = silence(.75)
    for at, level, speed in ((0, 1, (.62, .7, .56)[v]), (1.6 * FRAME, .42, (.74, .82, .66)[v])):
        name = ("trabit_4", "trabit_3", "trabit_4")[v]
        a = hit(name, .01, SR, .01)
        mix_in(out, unit(decay(clip(name, a, a + .3, SR, hp=110, lp=3600, fade_in=.0005, fade_out=.1, speed=speed), .055)), at, SR, .7 * level)
        d = hit("duns_5", .28, SR)
        mix_in(out, unit(clip("duns_5", d, d + .25, SR, hp=80, lp=1500, fade_in=.001, fade_out=.12)), at, SR, .5 * level)
        g = (1.95, 3.2, 6.3)[v] + at
        mix_in(out, unit(clip("gras", g, g + .3, SR, hp=600, lp=6500, clean=9, fade_in=.01, fade_out=.22)), at, SR, .35 * level)
    return dry(fade(out, SR), rng, .1)


def nasan(rng, v):
    """Räfsans skaft mot näsan: ihåligt trä, och något mjukt bakom."""
    out = silence(.4)
    name = ("trabit_1", "trabit_2")[v]
    b = hit(name, .006, SR, .006)
    mix_in(out, unit(decay(clip(name, b, b + .3, SR, hp=170, lp=5000, fade_in=.0005, speed=(.62, .56)[v]), .06)), 0, SR)
    a = hit("duns_2", .47, SR)
    mix_in(out, unit(lifted(clip("duns_2", a, a + .25, SR, hp=130, lp=2400, fade_in=.001, fade_out=.14, speed=1.15), 250, 1400, 2)), 0, SR, .5)
    return dry(fade(out, SR), rng, .14)


def riv(rng, v):
    """Byxbenet ger sig i gåsens näbb."""
    name, a, b = (("tyg_1", .485, .9), ("tyg_2", .07, .6), ("tyg_3", .4, .92))[v]
    return dry(clip(name, a, b, SR, hp=250, lp=9000, clean=6, fade_in=.004, fade_out=.09, speed=(.9, 1.15, 1)[v]), rng, .1)


def tjuga_ur(rng, v):
    """Tänderna släpper ur grästorven: rötterna som slits av, och jorden som ramlar tillbaka."""
    out = silence(1.0)
    name, a, b = (("tyg_2", .07, .4), ("tyg_3", .45, .85))[v]
    mix_in(out, unit(clip(name, a, b, SR, hp=130, lp=2600, fade_in=.006, fade_out=.12, speed=(.75, .8)[v])), 0, SR, .7)
    s = (.1, .22)[v]
    mix_in(out, unit(clip("skyffel", s, s + .3, SR, hp=160, lp=5000, fade_in=.01, fade_out=.16, speed=.95)), .02, SR, .5)
    d = hit("duns_2", .47, SR)
    mix_in(out, unit(clip("duns_2", d, d + .25, SR, hp=80, lp=1400, fade_in=.001, fade_out=.14, speed=.95)), .05, SR, .8)
    g = gap("grussteg", (1.45, 3.75)[v], SR, .15)
    mix_in(out, unit(clip("grussteg", g + .1, g + .5, SR, hp=200, lp=4500, fade_in=.02, fade_out=.25, speed=.85)), .3, SR, .4)
    return dry(fade(out, SR, .002, .1), rng, .1)


def baktandning(rng, v):
    """Traktorn hostar och smäller till i avgasröret. Ladugårdsväggen svarar."""
    a = .208
    bang = unit(clip("baktandning", a, a + .27, SR, hp=70, fade_in=.0005, fade_out=.16, speed=(.8, .92)[v]))
    out = silence(1.1)
    mix_in(out, unit(lifted(bang, 200, 1500, 1.5)), 0, SR)
    mix_in(out, lowpass(bang, 1300, SR), (.21, .18)[v], SR, .16)
    if v:
        mix_in(out, bang, 2 * FRAME, SR, .35)
    return room(fade(out, SR), SR, .7, .22, rng, bright=2200, stereo=False)


def ventil(rng, v):
    """Ventilen på Ångpiskan lättar: ångan går ut med ett ryck och sinar."""
    a = hit("anga", (.27, 3.77)[v], SR)
    x = clip("anga", a, a + 1.35, SR, hp=400, lp=9500, fade_in=.004, fade_out=.75, speed=(1, 1.08)[v])
    n = np.arange(len(x)) / SR
    # Först med fullt tryck, sedan i små pustar, som pannan gör
    x = x * (.35 + .65 * np.exp(-n / .3)) * (1 - .22 * (.5 + .5 * np.cos(2 * np.pi * n / .19)) * np.clip(n / .4, 0, 1))
    return dry(x, rng, .12)


def hurra(rng, v):
    """Några som har vunnit ropar till. Klippet börjar inne i vokalen, så att det inte är något ord."""
    name, a, b, speed = (("hurra_1", .17, 1.15, 1), ("hurra_2", .01, .5, .94), ("hurra_3", .74, 1.6, 1.05))[v]
    return dry(clip(name, a, b, SR, hp=110, lp=8000, fade_in=.025, fade_out=(.5, .2, .45)[v], speed=speed), rng, .12, .4)


def hurra_ensam(rng, v):
    """En som jublar för sig själv."""
    return dry(clip("hurra_ensam", .02, .59, SR, hp=130, lp=7000, fade_in=.02, fade_out=.25, speed=(.92, .84)[v]), rng, .15, .4)


# ---- Platserna, och det Algot och Holger gör ----
# Var och en hörs i bildrutan där den syns (game/View/PersonView.Gubben.cs och Payday.cs).

def skolklocka(rng, v):
    """Handklockan från småskolan, ett slag av kläppen. Kyrkklockan i mer än dubbla farten: liten, ljus och ivrig."""
    a = hit("klocka", 9.3, SR, .15)
    x = clip("klocka", a, 11.1, SR, hp=150, lp=5200, fade_in=.0008, fade_out=.9, speed=(2.4, 2.35, 2.44)[v])
    out = silence(1.0)
    mix_in(out, unit(decay(x, .38)), 0, SR)
    # Kläppen mot mässingen
    b = hit("ringklocka_1", 1.0, SR, .1)
    mix_in(out, unit(decay(clip("ringklocka_1", b, b + .3, SR, hp=1500, lp=8000, fade_in=.0005, fade_out=.15, speed=.8), .05)), 0, SR, .3)
    return dry(fade(out, SR, .0008, .3), rng, .12, .4)


def visselpipa(rng, v):
    """Pipan med ärtan i: en blockflöjts höga ton, dubbelt så hög till, som ärtan hackar i bitar, och blåset runt den."""
    secs = (.85, .7)[v]
    n = int(secs * SR)
    t = np.arange(n) / SR
    tone = clip("instrument/flojt_D6", .25, .25 + secs * 2.32 + .05, SR, hp=600, fade_in=.001, fade_out=.001, speed=2.3)[:n]
    # Tonen är kortare än blåset: den spelas fram och tillbaka
    tone = unit(np.pad(tone, (0, n - len(tone)), mode="reflect"))
    # Ärtan går runt fyrtio varv i sekunden, lite fortare när det blåses som hårdast
    rate = 36 + 7 * np.sin(np.pi * np.clip(t / secs, 0, 1))
    turn = 2 * np.pi * np.cumsum(rate) / SR + .4 * np.sin(2 * np.pi * 5.3 * t)
    read = np.clip(np.arange(n) + .00022 * SR * np.sin(turn), 0, n - 1)
    tone = np.interp(read, np.arange(n), tone) * (.55 + .45 * np.cos(turn + .8))
    breath = bandpass(rng.normal(0, 1, n), 2300, 7000, SR) * (.7 + .3 * np.cos(turn))
    x = unit(tone) + .16 * unit(breath)
    push = np.minimum(1, t / .03) * np.clip((secs - t) / .07, 0, 1)
    return room(fade(x * push, SR, .004, .03), SR, .6, .2, rng, bright=4200, stereo=False)


def mangel_vev(rng, v):
    """Tre varv med veven när stenen ska upp: spärrhaken som knäpper över kuggarna och repet som knakar. Lika långt som han vevar (vevar_mangel)."""
    out = silence(1.9)
    creak = clip("kugghjul", .5, 2.3, SR, hp=180, lp=3600, fade_in=.05, fade_out=.2, speed=1.05)
    mix_in(out, unit(creak), 0, SR, .3)
    at, k = .04, 0
    while at < 1.62:
        name = ("trabit_4", "trabit_3")[k % 2]
        a = hit(name, .01, SR, .01)
        tick = unit(decay(clip(name, a, a + .1, SR, hp=700, fade_in=.0005, speed=1.7 * rng.uniform(.95, 1.05)), .018))
        # Tyngst överst i varje varv
        mix_in(out, tick, at, SR, .6 + .4 * np.sin(2 * np.pi * at / .56) ** 2)
        at += .082 + .012 * rng.uniform(-1, 1)
        k += 1
    return dry(fade(out, SR, .004, .15), rng, .12)


def mangel_knarr(rng, v):
    """Valsarna rullar ett halvt varv: torrt trä som knarrar i lagren, och kuggarna under."""
    out = silence(1.35)
    a = (.35, .9, 1.35)[v]
    x = clip("stam", a, a + .75, SR, hp=170, lp=3200, fade_in=.12, fade_out=.3, speed=(.62, .56, .68)[v])
    mix_in(out, unit(x), 0, SR, .7)
    y = clip("kugghjul", (.6, 1.4, 2.2)[v], (1.5, 2.3, 3.1)[v], SR, hp=90, lp=1500, fade_in=.15, fade_out=.3, speed=.7)
    mix_in(out, unit(y), .02, SR, .5)
    return dry(fade(out, SR, .08, .3), rng, .12)


def mangel_slag(rng, v):
    """Valsarna får tag i vedträet och smäller iväg det: smällen när övervalsen hoppar, vinandet, och valsen som studsar till."""
    out = silence(1.0)
    a = hit("trabit_5", .01, SR, .01)
    mix_in(out, unit(lifted(clip("trabit_5", a, a + .28, SR, hp=90, fade_in=.0005, fade_out=.12, speed=(.5, .46, .55)[v]), 300, 2200, 2.4)), 0, SR, 1)
    d = hit("duns_1", .62, SR)
    mix_in(out, unit(clip("duns_1", d, d + .3, SR, hp=60, fade_in=.001, fade_out=.18, speed=.8)), 0, SR, .55)
    whizz = clip("vinande", .02, .3, SR, hp=450, fade_in=.02, fade_out=.2, speed=(.8, .72, .88)[v])
    mix_in(out, unit(whizz), .03, SR, .45)
    b = hit("trabit_3", .01, SR, .01)
    for at, level in ((.17, .34), (.27, .2), (.35, .1)):
        mix_in(out, unit(decay(clip("trabit_3", b, b + .2, SR, hp=140, fade_in=.0005, speed=.6), .05)), at + .012 * v, SR, level)
    return dry(fade(out, SR, .0005, .15), rng, .14)


def mangel_sten(rng, v):
    """Stenen når marken: en dov duns, repet som slaknar, och valsarna som stannar med ett sista knak."""
    out = silence(1.5)
    a = hit("duns_1", .62, SR)
    mix_in(out, unit(lifted(clip("duns_1", a, a + .5, SR, hp=42, fade_in=.001, fade_out=.25, speed=.5), 120, 900, 3)), 0, SR, 1)
    b = MAIN["duns_5"]
    mix_in(out, unit(clip("duns_5", b, b + .4, SR, hp=60, fade_in=.001, fade_out=.2, speed=.6)), .01, SR, .6)
    mix_in(out, unit(clip("stam", .4, .95, SR, hp=170, lp=3200, fade_in=.05, fade_out=.3, speed=.55)), .3, SR, .22)
    c = hit("trabit_3", .01, SR, .01)
    mix_in(out, unit(decay(clip("trabit_3", c, c + .2, SR, hp=140, fade_in=.0005, speed=.55), .06)), .98, SR, .25)
    return dry(fade(out, SR, .001, .25), rng, .16)


def lina(rng, v):
    """
    Två tag i flagglinan, ett med var hand: repet genom händerna, och trissan uppe i stången som gnisslar till. Lika långt som varvet
    i figurens rörelse (hissa_vimpel i art/people/gubbarna.py).
    """
    out = silence(1.33)
    for k in range(2):
        mix_in(out, _tag((v + k) % 3), k * .667, SR, (1, .85)[k])
    return dry(fade(out, SR, .01, .1), rng, .1)


def _tag(v):
    out = silence(.6)
    a = (1.72, 3.05, .62)[v]
    x = clip("handflator", a, a + .5, SR, hp=350, lp=5200, clean=9, speed=1.0)
    x = x / (envelope(x, SR, .02) + .1 * np.abs(x).max()) * envelope(x, SR, .12)
    mix_in(out, unit(x) * np.sin(np.pi * np.linspace(0, 1, len(x)) ** .7), 0, SR, .7)
    b = (.6, 1.9, 3.1)[v]
    y = clip("kugghjul", b, b + .4, SR, hp=1100, lp=4800, speed=1.3)
    mix_in(out, unit(y) * np.sin(np.pi * np.linspace(0, 1, len(y))), .1, SR, .4)
    return out


def vimpel(rng, v):
    """Vimpeln är uppe: knuten dras åt mot stången, och duken fångar vinden och smäller till två gånger."""
    out = silence(1.0)
    a = hit("trabit_3", .01, SR, .01)
    mix_in(out, unit(decay(clip("trabit_3", a, a + .25, SR, hp=250, lp=5000, fade_in=.0005, fade_out=.1, speed=.8), .04)), 0, SR, .45)
    for at, level, speed in ((.12, 1, .8), (.36, .75, .95), (.6, .4, 1.1)):
        at += (0, .03)[v]
        mix_in(out, unit(clip("kapp", .02, .3, SR, hp=220, lp=2600, fade_in=.04, fade_out=.12, speed=speed)), at, SR, .5 * level)
        b = hit("madrass", .05, SR, .05)
        mix_in(out, unit(decay(clip("madrass", b, b + .2, SR, hp=350, lp=5000, fade_in=.001, fade_out=.1, speed=1.5 * speed), .03)), at + .11, SR, .6 * level)
    return dry(fade(out, SR, .001, .2), rng, .15)


def termos(rng, v):
    """Kaffe ur termosen i muggen: strålen som blir ljusare när muggen fylls, och muggen som får en klang av pipen."""
    secs = 1.05
    out = silence(1.5)
    n = int(secs * SR)
    t = np.linspace(0, 1, n)
    x = np.zeros(n)
    for i in range(9):
        a = .03 + .02 * ((i * 3 + v) % 5)
        jet = clip("skvatt", a, a + .24, SR, hp=350, lp=5200, fade_in=.05, fade_out=.1, speed=.85 + .05 * i + .06 * v)
        mix_in(x, unit(jet), i * .11, SR, rng.uniform(.7, 1))
    bubbles = clip("kaffe", (.6, 1.6)[v], (.6, 1.6)[v] + secs * 1.25, SR, hp=250, lp=3200, clean=9, speed=1.25)[:n]
    x[:len(bubbles)] += .8 * unit(bubbles)
    mix_in(out, x * np.clip(t / .05, 0, 1) * np.clip((1 - t) / .12, 0, 1), 0, SR, .7)
    name = f"kopp_{v + 1}"
    b = hit(name, (.03, .02)[v], SR, .06)
    mix_in(out, unit(decay(clip(name, b, b + .4, SR, hp=600, fade_in=.0005, fade_out=.2), .08)), 1.08, SR, .4)
    return dry(fade(out, SR, .01, .15), rng, .1)


def tugga(rng, v):
    """En tugga av den rökta abborren: skinnet som spricker, och käkarna."""
    out = silence(.5)
    a = hit("smull", (.03, .24, .4)[v], SR, .06)
    mix_in(out, unit(decay(clip("smull", a, a + .2, SR, hp=350, lp=6000, fade_in=.001, fade_out=.08, speed=.75), .05)), 0, SR)
    for k in range(2):
        b = hit("smull", (.24, .4, .03)[(v + k) % 3], SR, .06)
        mix_in(out, unit(decay(clip("smull", b, b + .12, SR, hp=250, lp=2600, fade_in=.004, fade_out=.06, speed=.55), .04)), .17 + .15 * k, SR, .35)
    return dry(fade(out, SR, .001, .1), rng, .08)


def stubin(rng, v):
    """Stubinen fräser medan påsen är i luften."""
    x = clip("anga", 3.9, 4.75, SR, hp=2800, lp=9500, fade_in=.02, fade_out=.25, speed=1.15)
    n = len(x)
    # Krutet brinner i små ryck
    return fade(unit(x) * (.6 + .4 * np.abs(np.interp(np.arange(n), np.arange(0, n + 400, 400), rng.normal(0, 1, len(np.arange(0, n + 400, 400)))))), SR, .01, .2)


def smallare(rng, v):
    """En enda smällare. Spelet spelar en för varje som går av i bild. Kort och torr, långt ifrån gubbarnas bössor."""
    a = hit("hagelbossa", .22, SR)
    x = decay(clip("hagelbossa", a, a + .3, SR, hp=420, fade_in=.0004, fade_out=.12, speed=(1.9, 2.15, 1.75, 2.4)[v]), .03)
    out = silence(.4)
    mix_in(out, unit(x), 0, SR)
    mix_in(out, lowpass(unit(x), 2200, SR), .085, SR, .12)
    return dry(fade(out, SR, .0004, .1), rng, .15, .3)


def buss(rng, v):
    """Bussen på landsvägen: samma slags motor som mejeribilens, större och lugnare, och utan kannor."""
    return running(lifted(clip("lastbil", 0, 8.7, SR, hp=55, lp=3200, fade_out=.01, speed=.98), 180, 1400, 1.5), 3, 5.5)


def bussdorr(rng, v):
    """Bussen har stannat: en pust ur bromsen, och dörren som viks upp."""
    out = silence(1.7)
    a = hit("anga", 3.77, SR)
    n = clip("anga", a, a + .5, SR, hp=700, lp=7500, fade_in=.004, fade_out=.35)
    mix_in(out, unit(decay(n, .16)), 0, SR, .5)
    b = hit("dorr", 5.28, SR)
    mix_in(out, unit(clip("dorr", 2.9, 3.6, SR, hp=150, lp=6000, fade_in=.03, fade_out=.1, speed=1.2)), .35, SR, .45)
    mix_in(out, unit(clip("dorr", b, b + .5, SR, hp=130, fade_in=.002, fade_out=.25, speed=1.25)), .92, SR, .8)
    p = hit("platslag", .1, SR, .1)
    mix_in(out, unit(decay(clip("platslag", p, p + .3, SR, hp=350, lp=3000, fade_in=.001, fade_out=.2), .05)), .93, SR, .35)
    return dry(fade(out, SR, .003, .2), rng, .15, .4)


# ---- Vädret och papperet ----

def aska(rng, v):
    """
    Åskan, från den närmaste till den längst bort. Den nära knäcker till, och sedan rullar det bort över skogen. De andra är bara muller.
    Rullandet är stockar och stenblock som faller, i en tiondel till en tredjedel av farten: då är varje stock ett eget dån.
    """
    secs, dark, first = ((6.5, 900, .0), (7.0, 380, .35), (7.5, 210, .7))[v]
    out = silence(secs)
    a = hit("hagelbossa", .22, SR)
    blow = unit(clip("hagelbossa", a, a + 1.3, SR, hp=30, lp=(1500, 700, 400)[v], fade_in=(.002, .05, .1)[v], fade_out=.7, speed=(.30, .22, .20)[v]))
    mix_in(out, blow, first, SR, (1, .7, .45)[v])
    if v == 0:
        # Sprickan innan dånet: torrt trä som ger sig, i halva farten
        mix_in(out, unit(clip("stam", .55, 1.5, SR, hp=250, lp=3200, fade_in=.002, fade_out=.5, speed=.55)), 0, SR, .30)
    for at, level, speed in ((.25, .85, .30), (1.1, 1.0, .22), (2.3, .75, .26), (3.4, .5, .19)):
        rolling = unit(clip("stock", rng.uniform(0, .5), 2.3, SR, hp=30, lp=dark, fade_in=.25, fade_out=.6, speed=speed * (1, .9, .85)[v]))
        mix_in(out, rolling, first + at + rng.uniform(-.1, .1), SR, level * (.55, .8, .8)[v])
    for at, near in ((.7, 4.85), (1.9, 8.1), (3.1, 12.7)):
        s = hit("stenfall", near, SR)
        mix_in(out, unit(clip("stenfall", s, s + .7, SR, hp=30, lp=dark, fade_in=.04, fade_out=.4, speed=.17)), first + at, SR, (.5, .55, .4)[v])
    out = lowpass(out, (2600, 700, 330)[v], SR, 1)
    t = np.arange(len(out)) / SR
    # En telefon kan inte spela det lägsta. Därför ligger det mesta mellan 80 och 250 Hz.
    out = lifted(out, 80, 260, (1.5, 2.0, 2.2)[v]) * np.minimum(1, np.maximum(0, secs - t) / 2.6) ** 1.5
    return fade(room(out, SR, 2.6, (.35, .55, .75)[v], rng, bright=(1500, 700, 400)[v], stereo=False)[:len(out)], SR, (.002, .15, .3)[v], .5)


def blad(rng, v):
    """En sida i bilderboken: papperet stryker mot nästa sida, lyfter och lägger sig. Torrt gräs i högre fart låter som papper."""
    a, b = ((1.45, 1.97), (2.85, 3.4), (6.45, 7.0))[v]
    out = silence(.46)
    sweep = clip("gras", a, b, SR, hp=900, lp=5000, clean=9, fade_in=.10, fade_out=.16, speed=1.4)
    mix_in(out, unit(sweep), 0, SR, .8)
    whizz = clip("kvist", (3.77, 4.77, 6.63)[v], (4.06, 5.06, 6.92)[v], SR, hp=300, lp=3500, fade_in=.05, fade_out=.12, speed=1.15)
    mix_in(out, unit(whizz), .05, SR, .28)
    s = hit("smull", (.03, .24, .4)[v], SR, .06)
    mix_in(out, unit(decay(clip("smull", s, s + .12, SR, hp=700, lp=7000, fade_in=.001, fade_out=.05, speed=.9), .03)), .29, SR, .22)
    return dry(fade(out, SR, .01, .08), rng, .06)


def papper(rng, v):
    """Ett papper som läggs på bordet: det rasslar till, och luften under det går ut mot träet."""
    out = silence(.40)
    a = (3.05, 6.75)[v]
    mix_in(out, unit(clip("gras", a, a + .42, SR, hp=1000, lp=5000, clean=9, fade_in=.03, fade_out=.12, speed=1.5)), 0, SR, .5)
    d = hit("duns_2", .47, SR)
    mix_in(out, unit(lifted(clip("duns_2", d, d + .22, SR, hp=160, lp=2600, fade_in=.003, fade_out=.14, speed=(1.35, 1.5)[v]), 300, 1600, 1.5)), .15, SR, .6)
    return dry(fade(out, SR, .008, .08), rng, .08)
