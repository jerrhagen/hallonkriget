"""Det som är gemensamt för byggnadsmodulerna: filnamnen, bråten vid ett bygge och byggplatsen."""
from __future__ import annotations

from svglib import Point

from kit import bitar, liv, props
from kit.house import ribbon
from kit.sheet import TILE, Sheet


# Husen man har ett av per gård behöver bara ett utseende, och de man har flest av får tre.
ENSTAKA = ("stugan", "mangardsbyggnaden")
MANGA = ("skogshuggarkojan", "vedboden", "sagboden", "stenrojarboden", "akern", "brunnen")


def looks(name: str) -> list[str]:
    """Ändelserna på husets utseenden: "" är huset som modulen ritar det, "_b" och "_c" varianter av det."""
    return [""] if name in ENSTAKA else ["", "_b", "_c"] if name in MANGA else ["", "_b"]


def dressed(draw, faction: str, look: int, frame: bool = False) -> Sheet:
    """Huset i ett av sina utseenden: 0, 1, 2. Stommen är densamma i alla."""
    Sheet.VARIANT = look
    try:
        c = draw(faction, frame)
        if not frame:
            props.krafs(c)
        return c
    finally:
        Sheet.VARIANT = 0


def variants(name: str, draw, factions: tuple[str, ...] = ("torpet", "storgarden")) -> dict:
    """
    {filnamn: bild} för varje läger. draw(faction, frame) ger ett Sheet. Ett hus blir fem bilder: det färdiga
    huset, stommen, arket med de delar som rör sig (_delar) och tidkartan över bygget (_tid), och så marken på tomten
    (_mark). Huset och stommen är delade i bitar (kit/bitar.py). Se också kit/liv.py.
    Varianterna (looks) har samma mått och samma stomme, men andra fläckar, lappar och saker runt knuten.
    """
    out: dict = {}
    for f in factions:
        for i, look in enumerate(looks(name)):
            c = finished(dressed(draw, f, i))
            if not i:
                out[f"{name}_{f}_mark"] = bitar.marken(c)[0]
            out[f"{name}_{f}{look}"] = bitar.atlas(c)[0]
            if sheet := liv.ark(c):
                out[f"{name}_{f}{look}_delar"] = sheet
            out[f"{name}_{f}{look}_tid"] = timemap(c, draw, f, i)[0]
        out[f"{name}_{f}_stomme"] = bitar.atlas(draw(f, True))[0]
    return out


def finished(c: Sheet) -> Sheet:
    """Bara dörren vid dörrutan går att öppna. De andra blir en del av huset igen."""
    doors = [p for p in c.parts if p.motion == "dorr"]
    # Närmast dörrutan, och av flera i samma läge den nedersta och främsta
    used = min((p for p in doors if p.when == "dorr"), key=lambda p: (abs(p.extra["mitt"] - c.door_x), -p.at[1], -p.slot), default=None)
    for p in reversed(doors):
        if p is not used and not (p.name.startswith("port") and p.when == "dorr" and used.name.startswith("port") and p.extra["mitt"] == used.extra["mitt"]):
            c.fast(p)
    return c


def timemap(c: Sheet, draw, faction: str, look: int = 0):
    """Ritar huset c och stommen en gång till som tidkarta. Svarar bilden och var varje hus karta ligger (bitar.tidkarta)."""
    stomme = draw(faction, True)
    bitar.ordna(stomme)
    Sheet.KARTA = True
    try:
        klar, bak = dressed(draw, faction, look), draw(faction, True)
    finally:
        Sheet.KARTA = False
    bitar.ordna(klar, c)
    bitar.ordna(bak, stomme)
    return bitar.tidkarta(c, klar, bak)


def site_clutter(c: Sheet) -> None:
    """Virke, sågbock, stege och hink framför en stomme. Håller sig borta från dörrens mitt."""
    w, h = c.width, c.height
    n = c.tiles[0]
    if n == 1:
        props.lumber(c, 34, h - 8, s=0.62, w=62, n=3)
        props.bucket(c, 108, h - 10, s=0.8)
        return
    left = c.door_x > w / 2
    a, b = (0.27, 0.83) if left else (0.20, 0.80)
    props.lumber(c, w * a, h - 16, w=64 + 10 * n, n=4)
    props.sawhorse(c, w * b if n > 2 else w * 0.86, h - 14, s=0.9 if n > 2 else 0.72)
    props.shavings(c, w * b, h - 9, n=8, spread=16)
    props.bucket(c, c.door_x - 34, h - 24, s=0.9)


def draw_site(n: int, seed: int = 40) -> Sheet:
    """Byggplatsen: utstakad mark med stolpar och snöre, en brädhög, sten och en spade. n×n rutor."""
    over = 30
    c = Sheet(n, n, over, seed + n, "torpet")
    w, h = c.width, c.height
    m = 15 + 4 * n
    # Rutan sedd uppifrån; tomten är avbanad jord
    tl, tr, bl, br = (m + 6, over + m), (w - m, over + m - 2), (m - 4, h - m), (w - m - 2, h - m + 3)
    mid = ((tl[0] + br[0]) / 2, (tl[1] + br[1]) / 2)
    c.ground(mid[0], mid[1], (w - m) * 0.50, (h - over - m) * 0.47, opacity=0.72, path=False)
    with c.own_rng("spår"):
        for _ in range(6 * n * n):
            x, y = c.rng.uniform(m + 10, w - m - 10), c.rng.uniform(over + m + 8, h - m - 6)
            c.line((x, y), (x + c.rng.uniform(5, 16), y + c.rng.uniform(-2, 2)), width=0.8, color="jord_mork", opacity=0.55)

    def stake(p: Point, tall: float = 20) -> Point:
        with c.own_rng("pinne", *p):
            top = (p[0] + c.rng.uniform(-2, 2), p[1] - tall)
            c.glaze([(p[0] - 1, p[1] - 1), (p[0] + 11, p[1] - 3), (p[0] + 11, p[1]), (p[0], p[1] + 2)], "skugga", opacity=0.4, blur=1)
            ribbon(c, [(p[0], p[1] + 1), top], 4.6, "nytt_tra", ink=1.1)
            c.path([(top[0] - 2.4, top[1]), (top[0] + 2.4, top[1]), (top[0] + 2, top[1] + 4), (top[0] - 2, top[1] + 4)], "falurott", 0.9)
        return (top[0], top[1] + 6)

    def string(a: Point, b: Point) -> None:
        q = [(a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t + 5 * 4 * t * (1 - t)) for t in [i / 10 for i in range(11)]]
        c.ink(q, width=1.5, color="#f4ecd9", amp=0.3, opacity=0.95)
        c.ink([(x, y + 0.9) for x, y in q], width=0.6, amp=0.3, opacity=0.75)

    a, b = stake(tl), stake(tr)
    string(a, b)
    # Grundstenarna är utlagda där väggarna ska stå
    gw, gh = (tr[0] - tl[0]) * 0.80, (bl[1] - tl[1]) * 0.62
    gx, gy = mid[0] - gw / 2, mid[1] - gh * 0.56
    k = {1: 0.62, 2: 0.95, 3: 1.15}[n]
    spots = []
    m_ = 1 + 2 * n
    for i in range(m_ + 1):
        spots += [(gx + gw * i / m_, gy), (gx - 4 + gw * i / m_, gy + gh)]
    for i in range(1, m_):
        spots += [(gx - 4 * i / m_, gy + gh * i / m_), (gx + gw - 4 * i / m_, gy + gh * i / m_)]
    with c.own_rng("grund"):
        spots = [(x + c.rng.uniform(-3, 3), y + c.rng.uniform(-2, 2), c.rng.random()) for x, y in spots]
    items = [(y, lambda x=x, y=y, q=q: props.stone(c, x, y, s=k * (0.75 + 0.4 * q))) for x, y, q in spots if q < 0.86]
    # Virke, stenhög, spade och sågbock
    at = lambda u, v: (tl[0] + (tr[0] - tl[0]) * u, tl[1] + (bl[1] - tl[1]) * v)  # noqa: E731

    def put(fn, u, v, **kw):
        x, y = at(u, v)
        items.append((y, lambda: fn(c, x, y, **kw)))

    put(props.lumber, 0.46, 0.50, s=k * 0.95, w=72, n=5)
    put(props.tool, 0.16 if n > 1 else 0.10, 0.80, s=k * 0.85, kind="spade_ner", h=44, lean=7)
    if n > 1:
        put(props.sawhorse, 0.62, 0.98, s=0.9)
        put(props.bucket, 0.33, 0.95, s=0.9)
        put(props.shavings, 0.66, 1.02, n=8, spread=15)
    if n > 2:
        put(props.lumber, 0.70, 0.30, w=84, n=3)
        put(props.wheelbarrow, 0.25, 0.68, load="jord_mork")
        put(props.logs, 0.80, 0.66, s=0.95, w=58)
        put(props.weeds, 0.05, 1.0)
    for _, fn in sorted(items, key=lambda q: q[0]):
        fn()
    e, g = stake(bl), stake(br)
    string(a, e)
    string(b, g)
    string(e, g)
    return c
