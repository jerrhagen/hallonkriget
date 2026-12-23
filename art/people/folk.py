"""
Folket på gårdarna: Torpets pysslingar och Storgårdens drängar och pigor i alla yrken, gubbarna Algot
och Holger, och soldaterna. Ett yrke är en dräkt, en hatt, något i handen och ett sätt att arbeta.

Figurernas namn: t_<yrke> på Torpet och s_<yrke> på Storgården, t_<enhet> och s_<enhet> för soldaterna.
Att lägga till ett yrke är en rad i YRKEN.
"""
from __future__ import annotations

from dataclasses import dataclass, replace

from people import attribut as A
from people import hattar as H
from people import kroppsdelar as K
from people.docka import VYER, Figur, Rigg
from people.dockstil import prickigt, randigt, rutigt, stickat, tvarrandigt
from people.kroppsdelar import ALGOT, HOLGER, MANNISKA, PIGA, PYSSLING, Ansikte, Drakt
from people.rorelser import rorelser, skelett

# --- ansikten -----------------------------------------------------------------

VIT, GRA, BRUN, ROD, SVART, GUL = "#ece7dc", "#a9a397", "#7a5638", "#b5683a", "#4a3c32", "#d3ab58"

ANSIKTEN = {
    "vit": Ansikte(),
    "rod": Ansikte(ROD, "spetsig", ROD),
    "brun": Ansikte(BRUN, "kort", BRUN),
    "gra": Ansikte(GRA, "stort", GRA),
    "svart": Ansikte(SVART, "stort", SVART, rod=0.35),
    "must": Ansikte(BRUN, "mustasch", BRUN),
    "mustgra": Ansikte(GRA, "mustasch", GRA),
    "rakad": Ansikte(None, har=BRUN),
    "rakadgul": Ansikte(None, har=GUL),
    "ung": Ansikte(None, har=ROD, ung=True, frakn=True),
    "unggul": Ansikte(None, har=GUL, ung=True),
    "flicka": Ansikte(None, har=GUL, kvinna=True, flator=True, rod=0.7),
    "flickarod": Ansikte(None, har=ROD, kvinna=True, flator=True, frakn=True, rod=0.7),
    "gumma": Ansikte(None, har=GRA, kvinna=True, glasogon=True, rod=0.7),
    "fru": Ansikte(None, har=BRUN, kvinna=True, rod=0.85),
    "algot": Ansikte("#f3efe6", "stort", "#f3efe6", nasa=1.05, rod=0.6),
    "holger": Ansikte("#6e6258", "mustasch", "#6e6258", nasa=1.15, rod=0.95, hud="#e3ab84"),
}

# --- hattar -------------------------------------------------------------------

HATTAR = {
    "luva": H.luva(),
    "luva_brun": H.luva("#8f4a34", "#c08a4a"),
    "luva_ros": H.luva("#c25b46", "#6d7b4a"),
    "luva_rand": H.luva("#a83f34", None, monster=tvarrandigt("#e9dcc0", 11, 3.4)),
    "luva_bla": H.luva("#5f7c96", "#b4473a"),
    "luva_gra": H.luva("#8c8478", "#b4473a"),
    "keps_brun": H.keps("#86664a"),
    "keps_gra": H.keps("#77756f"),
    "keps_rutig": H.keps("#8b8474", monster=rutigt("#4f4a40", 6, 1.4)),
    "keps_bak": H.keps("#6f8250", bakvand=True),
    "keps_bla": H.keps("#46699a", "#2f4a70"),
    "keps_maskin": H.keps("#3f5f86", "#26303c", knapp=False, blank=True),
    "keps_hantlangare": H.keps("#b98a3e"),
    "skinnmossa": H.skinnmossa(),
    "halmhatt": H.bratte(flata=True),
    "filthatt_gra": H.bratte("#7d7a70", 15, 27, "#4a463e", hang=5),
    "filthatt_brun": H.bratte("#7d5b3e", 16, 23, "#4a3424", hang=6),
    "sloka": H.bratte("#5d5a50", 14, 25, "#8a3326", hang=8),
    "battethatt": H.bratte(platt=True, flata=True, kulle=12, bredd=22, hang=0),
    "plommonstop": H.bratte("#4b4642", 17, 20, "#2b2522", hang=0, uppvik=2.5),
    "holgerhatt": H.bratte("#6b5a45", 16, 25, "#3b2f26", hang=1),
    "fjallhatt": H.fjallhatt(),
    "bryggarhatt": H.bratte("#4f6b50", 18, 19, "#c9a24a", platt=False, hang=2),
    "sydvast": H.sydvast(),
    "bagare": H.bagarmossa(),
    "mjolnare": H.bagarmossa("#ece6d6", hog=False),
    "slaktare": H.keps("#f1ebdc", "#2f2b2a", knapp=False, blank=True),
    "duk_rod": H.prick_rod,
    "duk_bla": H.rand_bla,
    "duk_gron": H.huvudduk("#7c8c4c", prickigt("#f3e6c4", 6.5, 1.2)),
    "duk_vit": H.huvudduk("#f1ebdc"),
    "hatta": H.hatta(),
    "papper": H.pappershatt(),
    "knutduk": H.knutduk(),
    "basker": H.basker(),
    "kalott": H.skinnkalott(),
    "uppfinnare": H.uppfinnarhar(),
    "stickad": H.stickad("#a9483a", "#f0e4ca", tofs="#f0e4ca", hojd=1.18),
    "stickad_garde": H.stickad("#a9483a", "#f0e4ca"),
    "stickad_garde_s": H.stickad("#48688f", "#f0ead8"),
    "stickad_rekryt": H.stickad("#8a8478", None, tofs="#b4473a"),
}

# --- yrken --------------------------------------------------------------------


@dataclass(frozen=True)
class Yrke:
    drakt: Drakt
    ansikte: str
    hatt: str
    verktyg: str | None = None
    hall: str = "axel"
    arbete: str = "bjud"
    andra: str | None = None
    rygg: str | None = None            # hallonkorg, vedknippe, skrotsack
    over: str | None = None            # ok
    hals: str | None = None            # korvband
    kvinna: bool = False
    # Storgårdens människor har egna färger; det som inte anges är som på Torpet
    s_drakt: Drakt | None = None
    s_ansikte: str | None = None
    s_hatt: str | None = None
    vara: str | None = None            # bär alltid något


ULL = "ull_gra"
SKINN = "#8a5f3d"
LINNE = "#efe7d3"
STALL = "#54759c"       # Storgårdens blå arbetskläder
SKJORTA = "#eee8d8"

RUTIG_GRON = Drakt("#7d9058", rutigt("#3f5230", 7, 2.4), byxor="#6b5a44", hangslen="#5a4030")
RUTIG_ROD = Drakt("#c65a45", rutigt("#6e2a20", 7, 2.4), byxor="#5b5146", hangslen="#3f3a35")


def _k(d: Drakt, **kw) -> Drakt:
    return replace(d, **kw)


# Drängens grunddräkt: randig skjorta, blå byxor med hängslen. Pigans: blå klänning, vitt förkläde.
DRANG = Drakt(SKJORTA, randigt("#7f9cc0", 5, 1.5, 0.8), byxor=STALL, byxliv=True, hangslen="#6b4a30", sko="#4a3a30")
DRANG_STALL = Drakt(SKJORTA, randigt("#7f9cc0", 5, 1.5, 0.8), byxor=STALL, byxliv=True, haklapp=True, hangslen=STALL, sko="#4a3a30")
PIGKLADD = Drakt("#7895b8", byxor="#4a5a70", kjol="#7895b8", forklade="#f6f1e4", forkladebrost=True, sko="#4a3a30", strumpa="#d9d2c4", arm="#7895b8")
TORPKLADD = Drakt("#a5553f", byxor="#5b5146", kjol="#a5553f", forklade="#eee4cc", sko="#77573a", strumpa="#c9bda6")

YRKEN: dict[str, Yrke] = {
    "barare": Yrke(Drakt(ULL, lapp="ull_brun", balte="halmgult"), "vit", "luva", hall="fri", arbete="plocka", s_drakt=DRANG, s_ansikte="rakad", s_hatt="keps_gra"),
    "hantlangare": Yrke(Drakt("#c9a25e", byxor="#6d5a45", haklapp=True, hangslen="#6d5a45", balte="#5a4030"), "brun", "keps_hantlangare", "spade", "axel", "hamra",
                        s_drakt=_k(DRANG_STALL, monster=None, farg="#d8b064", arm="#d8b064"), s_hatt="keps_hantlangare"),
    "skogshuggare": Yrke(RUTIG_GRON, "rod", "skinnmossa", "yxa", "axel", "hugga", s_drakt=_k(RUTIG_GRON, byxliv=True, byxor="#5b5f58")),
    "sagare": Yrke(Drakt("#d2b678", byxor="#6d5a45", forklade=SKINN), "must", "keps_brun", "bagsag", "axel", "saga", s_drakt=_k(DRANG, forklade=SKINN)),
    "vedhuggare": Yrke(RUTIG_ROD, "svart", "sloka", "klyvyxa", "axel", "hugga", rygg="vedknippe", s_drakt=_k(RUTIG_ROD, byxliv=True, byxor="#4f4a45")),
    "stenrojare": Yrke(Drakt("#a5a096", flott=True, flottfarg="#d8d3c8", byxor="#6a655c", forklade="#6f5842", forkladebrost=True), "gra", "filthatt_gra", "hacka", "axel", "hugga",
                       s_ansikte="mustgra"),
    "vattenbarare": Yrke(Drakt("#6f8ca5", byxor="#575f66", balte="halmgult"), "vit", "luva_bla", None, "ok", "mata", over="ok", s_drakt=DRANG, s_ansikte="rakadgul", s_hatt="keps_brun"),
    "bonde": Yrke(Drakt("#e6d9b8", byxor="#7a6a4a", hangslen="#8a3326", scarf="#b8402f"), "brun", "halmhatt", "jordhacka", "axel", "kratta", s_drakt=_k(DRANG, scarf="#b8402f")),
    "slatterkarl": Yrke(Drakt("#f3ecd8", byxor="#8a7a58", balte="#8a3326"), "rod", "knutduk", "lie", "axel", "meja", s_drakt=_k(DRANG, farg="#f3ecd8", monster=None)),
    "mjolnare": Yrke(Drakt("#e3dccb", byxor="#b9b0a0", flott=True, forklade="#f4efe2"), "vit", "mjolnare", None, "bar", "mata", vara="sack", s_ansikte="mustgra"),
    "bagare": Yrke(Drakt("#f1e9d8", byxor="#8a8a92", bar_arm=True, forklade="#fbf7ec", forkladebrost=True, scarf="#b8402f"), "must", "bagare", "brodspade", "axel", "saga"),
    "bryggare": Yrke(Drakt("#cbb27c", byxor="#5c4a38", bar_arm=True, forklade="#6b4a30", forkladebrost=True), "rod", "bryggarhatt", "bagge", "hand", "bjud"),
    "kokerska": Yrke(_k(TORPKLADD, farg="#8198b4", kjol="#8198b4", bar_arm=True, forkladebrost=True, forklade="#f6f1e4"), "fru", "hatta", "slev", "hand", "rora", kvinna=True),
    "honsvakterska": Yrke(_k(TORPKLADD, farg="#d8ab4e", kjol="#d8ab4e", forklade="#f3ead6"), "flicka", "duk_rod", "korg_hona", "hang", "mata", kvinna=True,
                          s_drakt=PIGKLADD),
    "gasvaktare": Yrke(Drakt("#b9b08c", byxor="#7a6a4a", vast="#66774a", strumpa="#e6dcc4"), "unggul", "fjallhatt", "vidja", "stav", "mata", s_drakt=_k(DRANG, vast="#66774a")),
    "grisskotare": Yrke(Drakt("#b98d7c", byxor="#5d6a4a", sko="#3f4a3a", hangslen="#4a3424"), "brun", "filthatt_brun", "hink_skulor", "hang", "mata", s_drakt=_k(DRANG, sko="#3f4a3a")),
    "ladugardspiga": Yrke(_k(TORPKLADD, farg="#7d94a8", kjol="#c9bda6", kjolmonster=randigt("#b8402f", 7, 1.8)), "flickarod", "duk_bla", "mjolkkanna", "hang", "plocka", kvinna=True,
                          s_drakt=_k(PIGKLADD, kjolmonster=randigt("#eef0ea", 6, 1.4))),
    "faraherde": Yrke(Drakt("#8f7a5c", byxor="#6b5a44", vast="#ece2c8", strumpa="#b8ab92"), "gra", "filthatt_gra", "herdestav", "stav", "mata", s_drakt=_k(DRANG, vast="#ece2c8"), s_ansikte="gra"),
    "fiskare": Yrke(Drakt("#e3b62f", byxor="#5d6d78", sko="#3f4a52", knappar="blck"), "vit", "sydvast", "metspo", "axel", "fiska"),
    "barplockare": Yrke(_k(TORPKLADD, farg="#8b9a58", kjol="#8b9a58", kjolmonster=prickigt("#f3ead6", 7, 1.2), forklade="#d9a0a0"), "flicka", "duk_gron", "baerhink", "hang", "plocka",
                        rygg="hallonkorg", kvinna=True, s_drakt=_k(PIGKLADD, kjol="#8fa66a", farg="#8fa66a", arm="#8fa66a"), s_ansikte="flickarod"),
    "slaktare": Yrke(Drakt("#efe7d8", byxor="#4f4a48", bar_arm=True, forklade="#f4efe2", forklademonster=randigt("#b8402f", 5, 1.6), forkladebrost=True), "mustgra", "slaktare", "kniv", "hand",
                     "hacka", hals="korvband"),
    "skrotsamlare": Yrke(Drakt("#7b7f78", byxor="#5a4a3c", lapp="#b5683a", scarf="#5f7c96"), "svart", "plommonstop", "magnet", "axel", "kratta", rygg="skrotsack"),
    "smed": Yrke(Drakt("#5d5a58", byxor="#3f3b39", bar_arm=True, forklade="#7a4f32", forkladebrost=True, flott=True, flottfarg="#2b2826"), "svart", "kalott", "slagga", "axel", "hugga"),
    "snickare": Yrke(Drakt("#7f98ae", rutigt("#e9e2cf", 7, 1.8), byxor="#8a7350", haklapp=True, hangslen="#8a7350"), "vit", "papper", "tumstock", "hand", "saga",
                     s_drakt=DRANG_STALL, s_ansikte="must"),
    "stickerska": Yrke(_k(TORPKLADD, farg="#8f6d8a", kjol="#8f6d8a", kjolmonster=tvarrandigt("#e9dcc0", 9, 2.2), scarf="#b8402f"), "gumma", "stickad", "stickning", "hand", "sticka", kvinna=True,
                       s_drakt=_k(PIGKLADD, scarf="#b8402f")),
    "garvare": Yrke(Drakt("#c4b493", byxor="#5b4a3a", bar_arm=True, forklade="#5e4230", forkladebrost=True), "rakad", "kalott", "skinn", "hand", "rora"),
    "handlare": Yrke(Drakt("#f3ecda", byxor="#5a5650", vast="#7a3b34", knappar="#e0b84a", scarf=None, strumpa=None), "must", "battethatt", "vag", "hand", "bjud",
                     s_drakt=Drakt("#f3ecda", byxor="#5a5650", byxliv=True, vast="#3f5a7a", knappar="#e0b84a", sko="#3a302a")),
    "uppfinnare": Yrke(Drakt("#cdbf9e", byxor="#6b5a44", knappar="#8a3326", lapp="#5f7c96", scarf="#6c7d3a"), "mustgra", "uppfinnare", "skiftnyckel", "hand", "rora"),
    "maskinist": Yrke(DRANG_STALL, "must", "keps_maskin", "oljekanna", "hang", "rora", s_drakt=_k(DRANG_STALL, farg="#5b7da6", monster=None, arm="#5b7da6", flott=True, flottfarg="#2f3a48"),
                      s_ansikte="must"),
    "rostare": Yrke(Drakt("#a87b52", byxor="#4f4238", forklade="#e6d7b5", scarf="#4a3a30"), "brun", "basker", "rostpanna", "axel", "saga"),
    "vedkastare": Yrke(Drakt("#8c7a5c", byxor="#5b5146", scarf="#b8402f", balte="#4a3424"), "rod", "luva_rand", "vedtra", "axel", "kasta", rygg="vedknippe", s_hatt="stickad_garde_s"),
    "rekryt": Yrke(Drakt("#a39a86", byxor="#5b5146", balte="#6b4a30"), "ung", "stickad_rekryt", "bylte", "axel", "bjud", s_drakt=_k(DRANG, monster=None, farg="#c9c6bc")),
}

# Bärarna är många: de får olika luva, skägg och tröja så att en rad inte ser stämplad ut.
BARARVARIANTER = [
    (Drakt("#9a8564", lapp="#6d7b4a", balte="#8a3326", byxor="#5f5a50"), "rod", "luva_brun", _k(DRANG, monster=None, farg="#dcd6c6", byxor="#5f6872"), "unggul", "keps_rutig"),
    (Drakt("#7e8a72", lapp="#b5683a", balte="halmgult", byxor="#6b5a44"), "brun", "luva_ros", _k(DRANG, monster=rutigt("#7f9cc0", 7, 1.8)), "brun", "keps_brun"),
    (Drakt("#8d7f86", lapp="ull_brun", balte="#cdb27a"), "gra", "luva_rand", _k(DRANG, hangslen="#b8402f"), "must", "keps_gra"),
]

SOLDATER = {
    # enhet: (dräkt på Torpet, ansikte, hatt, verktyg, håll, slag, andra handen, dräkt på Storgården, ansikte, hatt)
    "rafsbrigaden": (Drakt("#8c8478", balte="#4a3424", scarf="#b8402f", lapp="#6d7b4a"), "rod", "luva", "rafsa", "vapen", "rafsslag", None,
                     _k(DRANG, scarf="#48688f"), "must", "keps_gra"),
    "hogaffelgardet": (Drakt("#a9483a", stickat(), byxor="#4f4a45", balte="#4a3424", arm="#a9483a"), "svart", "stickad_garde", "hogaffel", "vapen", "stota", "kastrullock",
                       Drakt("#48688f", stickat(), byxor="#5a544c", balte="#4a3424", sko="#4a3a30"), "gra", "stickad_garde_s"),
    "slangbellepojkarna": (Drakt("#c9a95e", tvarrandigt("#8a5a34", 8, 3), byxor="#7a6a4a", strumpa="#e6b991"), "ung", "keps_bak", "slangbella", "hand", "skjut_slang", None,
                           Drakt("#e6e0d0", tvarrandigt("#48688f", 8, 3), byxor="#6b5a44", strumpa="#e6b991", byxliv=True, hangslen="#6b4a30"), "unggul", "keps_bak"),
    "kaffedrangen": (Drakt("#dcd2ba", byxor="#5b5146", forklade="#fbf6ea", forkladebrost=True, vast=None), "must", "luva_bla", "kaffepanna", "hang", "bjud", "korg_kaffe",
                     _k(DRANG, monster=None, farg="#efe8d6", forklade="#fbf6ea", forkladebrost=True), "rakadgul", "keps_rutig"),
}

RIGG = Rigg("folk", "folk@2x.png")


def _drakt_id(d: Drakt, vad: str, _cache={}) -> str:
    """Kort och beständigt namn för en dräktdel: samma dräkt ger samma del."""
    nyckel = (vad, d.arm or d.farg, d.bar_arm, id(d.armmonster or (d.monster if not d.arm else None))) if vad in ("overarm", "underarm") else (
        vad, d.byxor, d.sko if vad == "vad" else "", d.strumpa if vad == "vad" else "")
    return _cache.setdefault(nyckel, f"{vad}_{len(_cache)}")


def _bygg(namn: str, m, d: Drakt, ansikte: str, hatt: str, verktyg=None, andra=None, rygg=None, over=None, hals=None) -> dict:
    """Delarna i alla vyer för en figur. Lika delar delas mellan figurerna."""
    delar = {}
    mn = m.namn + ("_piga" if m is PIGA else "")
    rs = m.r / 17
    liten = m.namn == "pyssling"
    storlek = 1.0 if liten else 1.28
    hangande = {"kaffepanna": 0.72, "korg_kaffe": 0.78, "korg_hona": 0.8, "mjolkkanna": 0.8, "hink_skulor": 0.86, "baerhink": 0.86} if liten else {"kaffepanna": 0.85}
    a = ANSIKTEN[ansikte]
    # Armar och ben är lika i alla vyer (utom skorna)
    oa = RIGG.del_(f"{mn}_{_drakt_id(d, 'overarm')}", lambda c: K.overarm(c, m, d))
    ua = RIGG.del_(f"{mn}_{_drakt_id(d, 'underarm')}", lambda c: K.underarm(c, m, d))
    lar = RIGG.del_(f"{mn}_{_drakt_id(d, 'lar')}", lambda c: K.lar(c, m, d))
    for vy in VYER:
        s = {}
        vad = RIGG.del_(f"{mn}_{_drakt_id(d, 'vad')}_{'sida' if vy == 'sida' else vy}", lambda c, vy=vy: K.vad(c, m, d, vy))
        for b in "FB":
            s[f"arm{b}_o"], s[f"arm{b}_u"] = (oa, 1, 0, 0), (ua, 1, 0, 0)
            s[f"ben{b}_o"], s[f"ben{b}_u"] = (lar, 1, 0, 0), (vad, 1, 0, 0)
        s["kropp"] = (RIGG.del_(f"{namn}_kropp_{vy}", lambda c, vy=vy: K.kropp(c, m, d, vy)), 1, 0, -m.hoft_y)
        if d.kjol:
            langd = -9 if m.namn == "pyssling" else -19
            s["kjol"] = (RIGG.del_(f"{namn}_kjol_{vy}", lambda c, vy=vy: K.kjol(c, m, d, vy, langd)), 1, 0, -m.hoft_y)
        hx = m.huvud[0] - m.hals[0] if vy == "sida" else 0
        # Bara bärarna får någonsin bära pannkakor.
        humor_i_vyn = ("glad", "ledsen", "arg") + (("lycklig",) if "_barare" in namn else ())
        for humor in humor_i_vyn if vy != "bak" else ("glad",):
            del_ = RIGG.del_(f"huvud_{ansikte}_{vy}" + ("" if humor == "glad" else f"_{humor}"), lambda c, vy=vy, hu=humor: K.huvud(c, a, vy, hu))
            s["huvud" if humor == "glad" else f"huvud:{humor}"] = (del_, rs, hx, m.huvud[1] - m.hals[1])
        s["hatt"] = (RIGG.del_(f"hatt_{hatt}_{vy}", lambda c, vy=vy: HATTAR[hatt](c, vy)), rs, 0, 0)
        if vy == "sida" and hatt.startswith("luva"):
            s["hatt:ledsen"] = (RIGG.del_(f"hatt_{hatt}_sida_slokar", lambda c: HATTAR[hatt](c, "sida", slokar=True)), rs, 0, 0)
        if verktyg:
            s["verktyg"] = (RIGG.del_(verktyg, A.VERKTYG[verktyg], 100), storlek * hangande.get(verktyg, 1), 0, 0)
        if andra:
            s["andra"] = (RIGG.del_(andra, A.VERKTYG[andra], 100), storlek * hangande.get(andra, 1), 0, 0)
        if rygg:
            v = "sida" if vy == "sida" else "bak"
            s["rygg"] = (RIGG.del_(f"{rygg}_{v}", getattr(A, rygg)(v), 100), storlek, 0, 0)
        if over:
            v = "sida" if vy == "sida" else "fram"
            s["over"] = (RIGG.del_(f"{over}_{v}", getattr(A, over)(v), 100), storlek * 0.95, 0, 0)
        if hals:
            s["hals"] = (RIGG.del_(f"{mn}_{hals}_{vy}", getattr(A, hals)(vy, m)), 1, 0, -m.hoft_y)
        if m.namn == "pyssling" and not rygg and not over:
            v = "sida" if vy == "sida" else vy
            s["mes"] = (RIGG.del_(f"mes_{v}", A.mes(v), 100), 1, 0, 0)
            s["rem"] = (RIGG.del_(f"rem_{v}", A.rem(v, m)), 1, 0, -m.hoft_y)
        delar[vy] = s
    return delar


def _figur(namn, m, delar, hall, arbete, slag="hacka", vara=None, **kw):
    if vara:
        for s in delar.values():
            s["vara"] = (vara, 1, 0, 0)
    hojd = -(m.huvud[1] - m.r) + 14
    RIGG.figurer[namn] = Figur(namn, m.namn, delar, hall, arbete, slag, hojd, skugga=54 if m.namn == "pyssling" else 62, **kw)


def _samla() -> None:
    for m in (PYSSLING, MANNISKA, ALGOT, HOLGER):
        RIGG.skelett[m.namn] = skelett(m)
        RIGG.rorelser[m.namn] = rorelser(m)

    for y, d in YRKEN.items():
        delat = dict(verktyg=d.verktyg, andra=d.andra, rygg=d.rygg, over=d.over, hals=d.hals)
        if y != "maskinist":
            _figur(f"t_{y}", PYSSLING, _bygg(f"t_{y}", PYSSLING, d.drakt, d.ansikte, d.hatt, **delat), d.hall, d.arbete, vara=d.vara, mes=y in ("barare", "mjolnare"))
        if y in ("uppfinnare", "rostare"):
            continue
        sd = d.s_drakt or (_k(PIGKLADD, bar_arm=d.drakt.bar_arm) if d.kvinna else _k(d.drakt, byxliv=True, sko="#4a3a30"))
        _figur(f"s_{y}", MANNISKA, _bygg(f"s_{y}", PIGA if d.kvinna else MANNISKA, sd, d.s_ansikte or d.ansikte, d.s_hatt or d.hatt, **delat), d.hall, d.arbete, vara=d.vara)
    for i, (d, a, h, sd, sa, sh) in enumerate(BARARVARIANTER, start=2):
        _figur(f"t_barare_{i}", PYSSLING, _bygg(f"t_barare_{i}", PYSSLING, d, a, h), "fri", "plocka", mes=True)
        _figur(f"s_barare_{i}", MANNISKA, _bygg(f"s_barare_{i}", MANNISKA, sd, sa, sh), "fri", "plocka")

    for e, (d, a, h, v, hall, slag, andra, sd, sa, sh) in SOLDATER.items():
        _figur(f"t_{e}", PYSSLING, _bygg(f"t_{e}", PYSSLING, d, a, h, v, andra), hall, slag, slag)
        _figur(f"s_{e}", MANNISKA, _bygg(f"s_{e}", MANNISKA, sd, sa, sh, v, andra), hall, slag, slag)

    # Gubbarna. Algot: blå keps, vitt skägg, rutig skjorta och blåställ. Holger: hatt, väst och klocka.
    algot = Drakt("#f0e6cc", rutigt("#b8402f", 8, 2.2), byxor="#41618c", byxliv=True, haklapp=True, hangslen="#41618c", sko="#a97b4a")
    _figur("t_gubben", ALGOT, _bygg("t_gubben", ALGOT, algot, "algot", "keps_bla", "bossa"), "axel", "skjut_bossa", "skjut_bossa")
    holger = Drakt("#ece5d4", byxor="#6d6252", byxliv=True, vast="#7a5a3a", knappar="#e0b84a", sko="#33291f", scarf="#48688f")
    _figur("s_gubben", HOLGER, _bygg("s_gubben", HOLGER, holger, "holger", "holgerhatt", "bossa"), "axel", "skjut_bossa", "skjut_bossa")

    # Fläskkavalleristen, traktorföraren och katapultens två karlar, som ritas ihop med djuret eller maskinen
    ryttare = Drakt("#48688f", stickat(), byxor="#7a6a55", balte="#4a3424", sko="#3a2f28", scarf="#f0ead8")
    _figur("s_ryttare", MANNISKA, _bygg("s_ryttare", MANNISKA, ryttare, "must", "stickad_garde_s", "tralans"), "vapen", "rida_sla", "rida_sla")
    _figur("s_forare", MANNISKA, _bygg("s_forare", MANNISKA, YRKEN["maskinist"].s_drakt, "must", "keps_maskin"), "fri", "kora", "kora")
    _figur("t_skytt", PYSSLING, _bygg("t_skytt", PYSSLING, Drakt("#a5894f", lapp="#5f7c96", balte="#4a3424"), "rod", "luva_ros"), "fri", "knuffa", "heja")
    _figur("t_skytt_2", PYSSLING, _bygg("t_skytt_2", PYSSLING, Drakt("#7b8a8c", balte="halmgult"), "gra", "luva_brun"), "fri", "knuffa", "heja")

    # Lösa delar som spelet sätter dit
    RIGG.del_("vara_agg", A.stort_agg, 100)
    for n in ("kopp", "slangbella_spand", "sack", "vimpel", "vimpelstang", "medalj", "hammare", "lie", "skoppa", "spett", "metspo_ute", "metspo_ute_lang", "metspo_fisk", "pipa"):
        RIGG.del_(n, A.VERKTYG[n], 100)


_samla()


def bygg(mapp) -> None:
    """Anropas av art/render.py."""
    RIGG.skriv(mapp)


