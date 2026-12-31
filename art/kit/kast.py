"""
Det som kastar skugga på en tomt, som enkla kroppar: spelet räknar skuggan ur dem och solens läge (game/View/Shadows.cs).

Husens väggar och tak känner spelet redan (liv.bygghus). Här är resten: sakerna på gården, och det som sticker upp ur ett hus
eller står utanför dess väggar. En kropp är en skiva med ett djup bakåt: den står på marken från (x0, y) till (x1, y), har sin
underkant på höjden lag och sin överkant på höjden hog, och är där från t0 till t1. Så blir en tunna en skiva, en lyktstolpe två
och en tvättlina tre, två stolpar och tvätten.

En sak mäts ur sin egen bild: dess rader av målade punkter blir skivor (`skivor`). Det som är runt, ett kar eller en hög, har foten
mitt under sig och är målat också framför den (`framfor`). Då ligger skivan runt foten i stället för bakom den, så djup som bilden
visar. Det som sitter på ett hus går inte att skilja från det i bilden, så där säger ritkoden det själv med `Sheet.kast`, och
`Sheet.kast_lina` för en lina eller en lykta som hänger i luften.
"""
from __future__ import annotations

import numpy as np
from PIL import Image

RUTA = 3          # så stora rutor mäts bilden i, i 1×-pixlar
LAGST = 7         # det som är lägre än så här har ingen skugga som syns
SMALAST = 6       # en smalare stolpe än så går av i skuggan när ljuskartan är som grövst på nära håll
GLIPA = 5         # så många rutor får det vara mellan två skivor som hör ihop
FLEST = 6         # så många skivor får en sak ha


def _strackor(rad: np.ndarray) -> list[tuple[int, int]]:
    """Där raden är målad, som par av första rutan och rutan efter den sista."""
    kant = np.flatnonzero(np.diff(np.concatenate(([0], rad.astype(np.int8), [0]))))
    return [(int(a), int(b)) for a, b in zip(kant[0::2], kant[1::2])]


def _delad(kedja: list[tuple[int, int, int]]) -> list[list[float]]:
    """En kedja av rader på varandra (rad, från, till) som så få skivor med raka sidor som det går: [x0, x1, lag, t0, t1, hog]."""
    r0, a0, b0 = kedja[0]
    r1, a1, b1 = kedja[-1]
    varst, var = 1.7, None
    for i, (r, a, b) in enumerate(kedja[1:-1], 1):
        t = (r - r0) / (r1 - r0)
        fel = max(abs(a - a0 - (a1 - a0) * t), abs(b - b0 - (b1 - b0) * t))
        if fel > varst:
            varst, var = fel, i
    if var is None:
        return [[a0, b0, r0, a1, b1, r1 + 1]]
    return _delad(kedja[:var + 1]) + _delad(kedja[var:])


def skivor(bild: Image.Image, foten: float) -> list[list[float]]:
    """
    Skivorna i en saks bild (2×). foten är hur många 1×-pixlar ovanför bildens underkant den står på marken. Svarar i 1×-pixlar
    från bildens vänstra kant och från foten.
    """
    alfa = np.asarray(bild.convert("RGBA").getchannel("A"), dtype=np.float32) / 255
    k = 2 * RUTA
    nere = alfa.shape[0] - round(2 * foten)
    alfa = alfa[:max(nere, k)]
    alfa = np.pad(alfa, ((-alfa.shape[0] % k, 0), (0, -alfa.shape[1] % k)))
    rutor = alfa.reshape(alfa.shape[0] // k, k, alfa.shape[1] // k, k).mean((1, 3))[::-1] > 0.42       # nerifrån och upp
    # Springorna mellan spjälor och strån är för små för att synas i skuggan
    for rad in rutor:
        for (_, slut), (borjan, _) in zip(q := _strackor(rad), q[1:]):
            if borjan - slut <= 2:
                rad[slut:borjan] = True
    oppna: list[list[tuple[int, int, int]]] = []
    klara: list[list[tuple[int, int, int]]] = []
    for r, rad in enumerate(rutor):
        nya = []
        lediga = _strackor(rad)
        for kedja in oppna:
            _, a, b = kedja[-1]
            traff = [s for s in lediga if s[0] < b and a < s[1]]
            if len(traff) == 1 and sum(1 for q in oppna if q[-1][1] < traff[0][1] and traff[0][0] < q[-1][2]) == 1:
                lediga.remove(traff[0])
                kedja.append((r, *traff[0]))
                nya.append(kedja)
            else:
                klara.append(kedja)
        nya += [[(r, *s)] for s in lediga]
        oppna = nya
    ut = [s for kedja in klara + oppna for s in _delad(kedja)]
    yta = lambda s: (s[1] - s[0] + s[4] - s[3]) / 2 * (s[5] - s[2])  # noqa: E731
    ut = sorted((s for s in ut if yta(s) >= 3), key=yta, reverse=True)[:FLEST]
    # Där en gren går ut ur stammen blir det en liten bit som inte får vara med. Skivan ovanför når ner till den under i stället,
    # annars går skuggan av där
    for s in ut:
        under = [q[5] for q in ut if q is not s and q[5] <= s[2] and q[3] < s[1] and s[0] < q[4]]
        if under and s[2] - max(under) <= GLIPA:
            s[2] = max(under)
    return [[v * RUTA for v in s] for s in ut]


def framfor(bild: Image.Image, foten: float) -> float:
    """
    Hur långt framför foten en rund sak (2×) är målad, i 1×-pixlar: ett kar, en hög, en huggkubbe. Noll för det som inte är runt. Det
    runda är en enda yta mitt för foten hela vägen ner, medan ett staket, en pall och en skottkärra står på ben och hjul.
    """
    malad = np.asarray(bild.convert("RGBA").getchannel("A")) > 128
    rader = np.flatnonzero(malad.any(1))
    vid = malad.shape[0] - 2 * foten                             # raden där foten är
    fram = (rader[-1] + 1 - vid) / 2 if rader.size else 0
    if fram < RUTA:
        return 0
    har, nere = np.flatnonzero(malad[max(0, round(vid) - 1)]), np.flatnonzero(malad[min(malad.shape[0] - 1, round(vid + fram))])
    if not har.size or not nere.size:
        return 0
    bred, smal = har[-1] - har[0] + 1, nere[-1] - nere[0] + 1
    sned = abs(nere[-1] + nere[0] - har[-1] - har[0]) / 2
    return fram if smal > 0.45 * bred and nere.size > 0.85 * smal and sned < 0.1 * bred else 0


def _bred(a: float, b: float) -> tuple[float, float]:
    mer = max(0, SMALAST - (b - a)) / 2
    return round(a - mer), round(b + mer)


def kropparna(c, bilden: list[dict], ark: Image.Image, delar: list[dict], delark: Image.Image | None) -> list[list[float]]:
    """
    Alla kroppar på tomten utom husens egna: [biten, x0, x1, y, lag, t0, t1, hog, djup], och [biten, x0, y0, x1, y1, hog] för ett
    staket som går bakåt, och [biten, x0, y0, h0, x1, y1, h1, tjocklek] för det som hänger i luften. Allt från fotavtryckets nedre vänstra hörn med y uppåt.
    """
    ut = []
    sagda = set()
    for bit, matt in c.kastar:
        k = c.bitar.index(bit)
        sagda.add(k)
        if len(matt) == 7:
            x0, y0, h0, x1, y1, h1, tjock = matt
            ut.append([k, round(x0), round(c.height - y0), round(h0), round(x1), round(c.height - y1), round(h1), round(tjock)])
            continue
        x0, x1, y, lag, t0, t1, hog, djup = matt
        ut.append([k, round(x0), round(x1), round(c.height - y), round(lag), round(t0), round(t1), round(hog), round(djup)])
    for k, q in enumerate(bilden):
        if q["slag"] != "sak" or "ark" not in q or k in sagda or "mot" in q or "vara" in q:          # varorna räknar spelet själv, för de är inte alltid där
            continue
        egna = [d for d in delar if d["bit"] == k and "vara" not in d]
        if any(d["namn"] == "krona" for d in egna):          # trädet har en skugga som träden
            continue
        x, y, w, h = q["ark"]
        bild = ark.crop((2 * x, 2 * y, 2 * (x + w), 2 * (y + h)))
        (fx, fy), (gx, gy) = q["fot"][0], q["fot"][-1]
        vx, vy = q["vid"]
        if abs(gy - fy) > abs(gx - fx):                      # ett staket som går bakåt
            ut.append([k, round(fx), round(fy), round(gx), round(gy), round((vy - gy) * 0.85)])
            continue
        ror = [d for d in egna if d["namn"] not in ("vimpel", "lykta")] if delark is not None else []
        # Delen som rör sig kan räcka långt utanför det som står still: fågelskrämman är en påle och en liten fläck jord utan den
        x0, y0 = min([vx, *(d["vid"][0] for d in ror)]), max([vy, *(d["vid"][1] for d in ror)])
        x1, y1 = max([vx + w, *(d["vid"][0] + d["ark"][2] for d in ror)]), vy - h
        if (x0, y0, x1) != (vx, vy, vx + w):
            stor = Image.new("RGBA", (2 * (x1 - x0), 2 * (y0 - y1)))
            stor.paste(bild, (2 * (vx - x0), 2 * (y0 - vy)))
            bild, vx, vy, h = stor, x0, y0, y0 - y1
        for d in ror:
            a, b, dw, dh = d["ark"]
            hel = Image.new("RGBA", bild.size)
            hel.paste(delark.crop((2 * a, 2 * b, 2 * (a + dw), 2 * (b + dh))), (2 * (d["vid"][0] - vx), 2 * (vy - d["vid"][1])))
            bild = Image.alpha_composite(bild, hel)
        fot = min(fy, gy)
        fram = framfor(bild, fot - (vy - h))
        delat = skivor(bild, fot - (vy - h))
        hogst = max((s[5] for s in delat), default=0)
        for x0, x1, lag, t0, t1, hog in delat:
            if hog < LAGST:
                continue
            # Saker är ungefär hälften så djupa som breda, ett långt bord är inte djupare för att det är långt, och det som ligger
            # platt på marken (en släde, en plog, en matskål) har ingen baksida som sticker upp långt bakom det
            djup = max(SMALAST - 1, min(0.5 * max(x1 - x0, t1 - t0), min(22, hogst) if fram == 0 else 2 * fram))
            x0, x1, t0, t1 = *_bred(x0, x1), *_bred(t0, t1)
            ut.append([k, vx + x0, vx + x1, round(fot - (djup / 2 if fram else 0)), lag, vx + t0, vx + t1, hog, round(djup)])
    return ut
