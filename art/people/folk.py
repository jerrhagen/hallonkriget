"""
Folket på gårdarna: Torpets pysslingar och Storgårdens drängar och pigor i alla yrken, gubbarna Algot
och Holger, och soldaterna. Ett yrke är en kropp, ett ansikte, en dräkt, en hatt, något i handen och ett
sätt att arbeta, var för sig i de två lägren.

Figurernas namn: t_<yrke> på Torpet och s_<yrke> på Storgården, t_<enhet> och s_<enhet> för soldaterna.
Att lägga till ett yrke är en rad i YRKEN och ett ansikte per läger i ANSIKTEN.
"""
from __future__ import annotations

from dataclasses import dataclass, replace

from people import armedelar as D
from people import attribut as A
from people import hattar as H
from people import halvkropp, halvprofil
from people import kroppsdelar as K
from people import pysslinghattar as P
from people.docka import Figur, Rigg
from people.dockstil import prickigt, randigt, rutigt, stickat, tvarrandigt
from people.kroppsdelar import (ALGOT, BRED, GUMMA, HOLGER, LANG, MANNISKA, P_LANG, P_LITEN, P_RUND, POJKE, PYSSLING, RUND, SMAL, STADIG, Ansikte, Drakt)
from people.rorelser import rorelser, skelett
from people.vinklar import SNETT, C, bakifran

KROPPAR = (PYSSLING, P_RUND, P_LANG, P_LITEN, MANNISKA, LANG, BRED, RUND, POJKE, STADIG, SMAL, GUMMA, ALGOT, HOLGER)

# --- ansikten -----------------------------------------------------------------

VIT, GRA, BRUN, ROD, SVART, GUL = "#ece7dc", "#a9a397", "#7a5638", "#b5683a", "#4a3c32", "#d3ab58"
HO, RAG, DAMM, SOT = "#c9ab68", "#b8743e", "#a89c88", "#6a5038"      # pysslingarnas hår: hö, råg, damm och sot


def _p(har=HO, nasa=0.95, **kw) -> Ansikte:
    """En pyssling: runda kinder, runda ögon och hud som en solbränd unge."""
    return Ansikte(**({"pyssling": True, "hud": "#ecc49a", "rynkor": 0, "bryn": 0.9, "har": har, "naslangd": nasa} | kw))


ANSIKTEN = {
    "algot": Ansikte("potatis", 0.95, har="#f3efe6", skagg="#f3efe6", skaggform="stort", bryn=1.6, rynkor=2, penna=True, kind=0.3),
    "holger": Ansikte("krok", 1.15, har="#6e6258", skagg="#6e6258", skaggform="valross", hud="#e2a983", rod=0.8, kind=1.0, haka=0.6, bryn=1.7),
    # Storgårdens folk
    "s_barare": Ansikte("lang", 1.12, har=BRUN, skaggform="stubb", haka=0.7, lang=2.5, kind=-0.5, bryn=1.2),
    "s_barare_2": Ansikte("upp", 1.1, har=GUL, harform="rufs", rynkor=0, bryn=0.8, haka=-0.5, kind=0.6),
    "s_barare_3": Ansikte("trubb", har=BRUN, skagg=BRUN, skaggform="kort", bryn=1.4),
    "s_barare_4": Ansikte("krok", 1.1, har=ROD, skagg=ROD, skaggform="valross", haka=-0.8, bryn=1.1),
    "s_hantlangare": Ansikte("potatis", har=BRUN, skaggform="stubb", haka=0.4, kind=0.5, bryn=1.3, penna=True),
    "s_skogshuggare": Ansikte("trubb", har=ROD, skagg=ROD, skaggform="stort", bryn=1.6, kind=0.4),
    "s_sagare": Ansikte("krok", har=BRUN, skagg=BRUN, skaggform="vax", haka=0.3, bryn=0.9, lang=1),
    "s_vedhuggare": Ansikte("potatis", 1.1, har=SVART, skagg=SVART, skaggform="stort", bryn=1.7, kind=0.5),
    "s_stenrojare": Ansikte("lang", 1.1, har=GRA, skagg=GRA, skaggform="borst", rynkor=2, kind=-0.7, bryn=1.5),
    "s_vattenbarare": Ansikte("spets", har=GUL, skaggform="stubb", haka=-0.7, lang=1.5, bryn=0.9),
    "s_bonde": Ansikte("trubb", 1.15, har=GRA, skagg=GRA, skaggform="krans", rynkor=2, bryn=1.2),
    "s_slatterkarl": Ansikte("lang", 1.2, har=GUL, skagg=GUL, skaggform="get", haka=0.6, lang=2, kind=-0.8),
    "s_mjolnare": Ansikte("potatis", har=VIT, skagg=VIT, skaggform="borst", rynkor=2, kind=1.6, lang=-1, rod=0.7),
    "s_bagare": Ansikte("upp", 1.3, har=BRUN, skagg=BRUN, skaggform="vax", kind=1.5, lang=-1, rod=0.8),
    "s_bryggare": Ansikte("potatis", 1.15, har=ROD, skagg=ROD, skaggform="polis", kind=1.3, rod=0.95),
    "s_kokerska": Ansikte("potatis", har=BRUN, kvinna=True, harform="knut", rod=0.75, kind=1.7, lang=-1, bryn=0.9),
    "s_honsvakterska": Ansikte("upp", har=GUL, kvinna=True, harform="flator", rod=0.65, rynkor=0, bryn=0.7),
    "s_gasvaktare": Ansikte("spets", 0.95, har=ROD, harform="rufs", frakn=True, rynkor=0, bryn=0.7, haka=-0.4, lang=1),
    "s_grisskotare": Ansikte("upp", 1.25, har=BRUN, skaggform="stubb", kind=1.5, lang=-1.5, rod=0.75, bryn=1.2),
    "s_ladugardspiga": Ansikte("spets", 0.95, har=ROD, kvinna=True, harform="flator", frakn=True, rod=0.7, rynkor=0, bryn=0.7, kind=0.8),
    "s_faraherde": Ansikte("krok", 1.1, har=GRA, skagg=GRA, skaggform="stort", bryn=1.7, rynkor=2, kind=-0.6),
    "s_fiskare": Ansikte("trubb", har=VIT, skagg=VIT, skaggform="krans", bryn=1.4, rynkor=2, hud="#dfa57c"),
    "s_barplockare": Ansikte("lang", 0.9, har=BRUN, kvinna=True, harform="knut", rynkor=1, bryn=0.8, lang=1, kind=-0.4),
    "s_slaktare": Ansikte("trubb", 1.2, har=None, skagg=GRA, skaggform="valross", kind=1.4, rod=0.8, bryn=1.3, haka=0.5),
    "s_skrotsamlare": Ansikte("spets", 1.1, har=SVART, skagg=SVART, skaggform="kort", harform="rufs", bryn=1.4, haka=0.8, kind=-0.8),
    "s_smed": Ansikte("krok", 1.05, har=SVART, skagg=SVART, skaggform="polis", hud="#d79c74", bryn=1.8, haka=1.0, kind=0.4),
    "s_snickare": Ansikte("lang", 1.05, har=GRA, skagg=GRA, skaggform="borst", glasogon=True, penna=True, rynkor=2, haka=-0.4),
    "s_stickerska": Ansikte("krok", 1.1, har=GRA, kvinna=True, harform="knut", glasogon=True, rynkor=2, haka=0.8, lang=-1),
    "s_garvare": Ansikte("lang", 1.2, har=None, skaggform="stubb", haka=0.9, lang=2, kind=-0.7, bryn=1.4, rynkor=2),
    "s_handlare": Ansikte("spets", 0.9, har=BRUN, skagg=BRUN, skaggform="vax", harform="kort", kind=0.9, rod=0.6, bryn=0.8, glasogon=True),
    "s_maskinist": Ansikte("trubb", har=BRUN, skaggform="stubb", haka=0.6, bryn=1.4, plaster=True),
    "s_vedkastare": Ansikte("potatis", 1.05, har=BRUN, skagg=BRUN, skaggform="kort", bryn=1.7, haka=1.0),
    "s_rekryt": Ansikte("upp", 1.15, har=GUL, harform="rufs", frakn=True, rynkor=0, lang=-1, bryn=0.7, haka=-0.6),
    # Uppbådet kommer från fem gårdar: olika näsor under samma mössa
    "s_rafsbrigaden": Ansikte("lang", 0.95, har=ROD, skagg=ROD, skaggform="borst", haka=-0.8, lang=1, plaster=True, bryn=1.0),
    "s_rafsbrigaden_2": Ansikte("potatis", 1.0, har=GRA, skagg=GRA, skaggform="valross", rynkor=2, kind=0.7, bryn=1.5),
    "s_rafsbrigaden_3": Ansikte("krok", 1.05, har=SVART, skaggform="stubb", haka=0.8, lang=2, kind=-0.6, bryn=1.3),
    "s_hogaffelgardet": Ansikte("trubb", 1.15, har=GRA, skagg=GRA, skaggform="stort", bryn=1.8, kind=0.5),
    "s_hogaffelgardet_2": Ansikte("krok", 1.1, har=SVART, skagg=SVART, skaggform="polis", haka=0.9, kind=0.3, bryn=1.8, hud="#dfa57c"),
    "s_slangbellepojkarna": Ansikte("upp", har=ROD, harform="rufs", frakn=True, rynkor=0, lang=-1.5, bryn=0.7),
    "s_slangbellepojkarna_2": Ansikte("spets", 0.85, har=GUL, harform="rufs", rynkor=0, lang=-0.5, bryn=0.6, haka=-0.6, plaster=True),
    "s_kaffedrangen": Ansikte("upp", 0.9, har=GUL, kvinna=True, harform="flator", rynkor=0, rod=0.75, bryn=0.6, kind=0.7, frakn=True),
    "s_ryttare": Ansikte("krok", 1.1, har=BRUN, skagg=BRUN, skaggform="vax", haka=0.7, bryn=1.4),
    "s_forare": Ansikte("potatis", har=GRA, skagg=GRA, skaggform="borst", rynkor=2, kind=0.7, bryn=1.2),
    # Pysslingarna
    "t_barare": _p(HO, frakn=True),
    "t_barare_2": _p(RAG, 0.85, harform="rufs", bryn=1.2),
    "t_barare_3": _p(DAMM, 1.02, bryn=1.3),
    "t_barare_4": _p("#e0c584", 0.9, frakn=True, harform="flator"),
    "t_hantlangare": _p(SOT, 0.98, bryn=1.3),
    "t_skogshuggare": _p(RAG, 1.02, bryn=1.4),
    "t_sagare": _p("#e0c584", 0.95, frakn=True),
    "t_vedhuggare": _p(SOT, 1.05, bryn=1.5),
    "t_stenrojare": _p(DAMM, 1.0, bryn=1.4),
    "t_vattenbarare": _p(HO, 0.88, frakn=True),
    "t_bonde": _p(RAG, 1.0, bryn=1.1, frakn=True),
    "t_slatterkarl": _p("#e0c584", 1.06),
    "t_mjolnare": _p("#efe7d6", 0.98, bryn=1.4),
    "t_bagare": _p(SOT, 0.9),
    "t_bryggare": _p(RAG, 1.06, bryn=1.3),
    "t_kokerska": _p(RAG, 0.88, harform="flator"),
    "t_honsvakterska": _p("#e0c584", 0.82, harform="flator", frakn=True),
    "t_gasvaktare": _p(HO, 0.96, frakn=True),
    "t_grisskotare": _p(SOT, 0.86, bryn=1.1, frakn=True),
    "t_ladugardspiga": _p(RAG, 0.86, harform="flator", frakn=True),
    "t_faraherde": _p("#efe7d6", 1.04, bryn=1.4),
    "t_fiskare": _p(DAMM, 1.05, bryn=1.4),
    "t_barplockare": _p(SOT, 0.84, harform="flator", frakn=True),
    "t_slaktare": _p(SOT, 1.0, bryn=1.4),
    "t_skrotsamlare": _p(DAMM, 1.02, bryn=1.2, frakn=True),
    "t_smed": _p(SOT, 0.96, bryn=1.6),
    "t_snickare": _p(HO, 1.0, glasogon=True),
    "t_stickerska": _p("#efe7d6", 0.9, harform="flator", glasogon=True),
    "t_garvare": _p(RAG, 1.04, bryn=1.3),
    "t_handlare": _p(SOT, 0.92, bryn=1.0),
    "t_uppfinnare": _p(DAMM, 1.05, bryn=1.4),
    "t_rostare": _p(SOT, 1.0, bryn=1.1),
    "t_vedkastare": _p(RAG, 1.0, bryn=1.6),
    "t_rekryt": _p("#e0c584", 0.84, frakn=True, bryn=0.7),
    "t_rafsbrigaden": _p(RAG, 0.95, bryn=1.4),
    "t_rafsbrigaden_2": _p(HO, 1.04, bryn=1.1, frakn=True),
    "t_rafsbrigaden_3": _p(SOT, 0.86, bryn=1.0, harform="flator"),
    "t_hogaffelgardet": _p(SOT, 1.02, bryn=1.6),
    "t_hogaffelgardet_2": _p("#efe7d6", 0.94, bryn=1.5),
    "t_slangbellepojkarna": _p(RAG, 0.8, frakn=True, bryn=0.8),
    "t_slangbellepojkarna_2": _p(RAG, 0.98, frakn=True, bryn=1.0),
    "t_kaffedrangen": _p(HO, 0.98, bryn=0.9),
    "t_ganget": _p("#efe7d6", 1.06, bryn=1.5, glasogon=True),
    "t_ganget_2": _p(DAMM, 1.02, bryn=1.6),
    "t_ganget_3": _p(SOT, 1.05, bryn=1.4),
    "t_ganget_4": _p("#efe7d6", 0.9, harform="flator", bryn=1.0),
    "s_ganget": Ansikte("potatis", 1.15, har=GRA, skagg=GRA, skaggform="valross", rynkor=2, kind=1.3, rod=0.8, bryn=1.5),
    "s_ganget_2": Ansikte("lang", 1.15, har=GRA, skaggform="stubb", rynkor=2, haka=0.6, lang=2, kind=-0.7, bryn=1.3),
    "s_ganget_3": Ansikte("trubb", 1.1, har=VIT, skagg=VIT, skaggform="stort", rynkor=2, kind=0.5, bryn=1.7),
    "s_ganget_4": Ansikte("krok", 1.1, har=BRUN, skagg=BRUN, skaggform="polis", glasogon=True, rynkor=1, haka=0.4, bryn=1.2),
    "s_kusk": Ansikte("potatis", 1.1, har=VIT, skagg=VIT, skaggform="polis", kind=1.2, rynkor=2, rod=0.85, bryn=1.5),
    "s_cyklist": Ansikte("spets", 1.1, har=GUL, rynkor=0, lang=1, haka=-0.7, bryn=0.7, frakn=True, glasogon=True),
    "s_cyklist_2": Ansikte("trubb", 1.0, har=ROD, skagg=ROD, skaggform="borst", haka=0.5, kind=0.4, bryn=1.2),
    "t_kodrivare": _p("#e0c584", 0.86, frakn=True, harform="flator", bryn=0.8),
    "t_eldare": _p(SOT, 1.0, bryn=1.4),
    "t_skytt": _p(RAG, 1.0, bryn=1.3),
    "t_skytt_2": _p(DAMM, 0.95, bryn=1.4),
}

# --- hattar -------------------------------------------------------------------

HATTAR = {
    "vante": H.vante("#b4473a", tvarrandigt("#efe2c4", 7, 2.2)),
    "vante_gul": H.vante("#d9a83e", tvarrandigt("#a83f34", 13, 3.4)),
    "vante_gron": H.vante("#6d7b4a", tvarrandigt("#e6d9a8", 15, 2.8)),
    "vante_gra": H.vante("#cfc5b0", tvarrandigt("#a5553f", 9, 2.8)),
    "keps_brun": H.keps("#86664a"),
    "keps_gra": H.keps("#77756f"),
    "keps_rutig": H.keps("#8b8474", monster=rutigt("#4f4a40", 6, 1.4)),
    "keps_bak": H.keps("#6f8250", bakvand=True),
    "keps_bla": H.keps("#46699a", "#2f4a70"),
    "keps_maskin": H.keps("#3f5f86", "#26303c", knapp=False, blank=True),
    "keps_forare": H.keps("#4a4640", "#26241f", knapp=False, glasogon=True),
    "keps_hantlangare": H.keps("#b98a3e"),
    "skinnmossa": H.skinnmossa(),
    "halmhatt": H.bratte(flata=True, ax=True),
    "halmhatt_s": H.bratte(flata=True),
    "filthatt_gra": H.bratte("#7d7a70", 15, 25, "#4a463e", hang=5),
    "filthatt_brun": H.bratte("#7d5b3e", 14, 22, "#4a3424", hang=5),
    "sloka": H.bratte("#5d5a50", 13, 24, "#8a3326", hang=7),
    "battethatt": H.bratte(platt=True, flata=True, kulle=12, bredd=22, hang=0),
    "plommonstop": H.bratte("#4b4642", 17, 20, "#2b2522", hang=0, uppvik=2.5),
    "holgerhatt": H.bratte("#6b5a45", 16, 25, "#3b2f26", hang=1),
    "fjallhatt": H.fjallhatt(),
    "bryggarhatt": H.bratte("#4f6b50", 15, 19, "#c9a24a", platt=False, hang=2),
    "sydvast": H.sydvast(),
    "bagare": H.bagarmossa(),
    "mjolnare": H.bagarmossa("#ece6d6", hog=False),
    "slaktare": H.keps("#f1ebdc", "#2f2b2a", knapp=False, blank=True),
    "duk_rod": H.prick_rod,
    "duk_bla": H.rand_bla,
    "duk_gron": H.huvudduk("#7c8c4c", prickigt("#f3e6c4", 6.5, 1.2)),
    "duk_lila": H.huvudduk("#8f7a98"),
    "hatta": H.hatta(),
    "papper": H.pappershatt(),
    "knutduk": H.knutduk(),
    "kalott": H.skinnkalott(),
    "uppfinnare": H.uppfinnarhar(),
    "stickad_garde": H.stickad("#a9483a", "#f0e4ca", hojd=0.86),
    "stickad_garde_s": H.stickad("#48688f", "#f0ead8"),
    "stickad_rekryt": H.stickad("#8a8478", None, tofs="#4f77a5"),
    "durkslag": H.durkslag(),
    "kastrull": H.kastrullhjalm(),
    "kopp": H.kopphjalm(),
    "batmossa": D.batmossa(),
    "brandhjalm": D.brandhjalm(),
    "stickad_garde_gron": H.stickad("#6d7b4a", "#f0e4ca", tofs="#d8ab4e", hojd=0.86),
    "duk_gul": H.huvudduk("#d9a83e", prickigt("#a5553f", 6.5, 1.2)),
    "skolmossa": H.keps("#3d5478", "#26303c", bakvand=True),
} | {f.__name__: f for f in (D.sockerlock, D.tesil, D.klypor, D.snoddhatt)} | {f.__name__: f for f in (P.ask, P.kotte, P.hyvelspan, P.naver, P.notskal, P.nackrosblad, P.mjolpase, P.kakform, P.kapsyl, P.tehuva, P.aggkopp, P.artskida, P.potatis,
                             P.ulltuss, P.hallon, P.korvskiva, P.konservburk, P.mutter, P.garnnystan, P.laderlapp, P.tradrulle, P.kaffematt, P.vedskiva, P.strumpa,
                             P.ekollon, P.servett, P.kork)}

# --- dräkter ------------------------------------------------------------------

SKINN = "#8a5f3d"
STALL = "#54759c"       # Storgårdens blå arbetskläder
SKJORTA = "#eee8d8"
RAND = randigt("#7f9cc0", 5, 1.3, 0.8)


def _k(d: Drakt, **kw) -> Drakt:
    return replace(d, **kw)


# Drängens grunddräkt: randig skjorta med uppkavlade ärmar, blå byxor med hängslen. Pigans: blå klänning, vitt förkläde.
DRANG = Drakt(SKJORTA, RAND, byxor=STALL, byxliv=True, hangslen="#6b4a30", sko="#4a3a30", bar_arm=True, knalapp="#8a9bb0", krage="#e6e0d0")
STALLDRAKT = _k(DRANG, haklapp=True, hangslen=STALL)
PIGKLADD = Drakt("#7895b8", byxor="#4a5a70", kjol="#7895b8", forklade="#f6f1e4", forkladebrost=True, skor="trasko", strumpa="#d9d2c4", bar_arm=True)

# Pysslingens: en tröja av något som var en strumpa eller en vante, säckiga byxor, ett snöre och bara fötter.
STICKAT = stickat()
TROJA = Drakt("#a5553f", STICKAT, byxor="#6d6047", snore=True, skor="bar", rand="ja")
KLANNING = Drakt("#a5553f", byxor="#6d6047", kjol="#a5553f", forklade="#eee4cc", skor="bar")
RUTIG_GRON, RUTIG_ROD = rutigt("#3f5230", 7, 2.4), rutigt("#6e2a20", 7, 2.4)


def _t(farg: str, monster=None, **kw) -> Drakt:
    return replace(TROJA, farg=farg, monster=monster or STICKAT, **kw)


def _kl(farg: str, monster=None, **kw) -> Drakt:
    return replace(KLANNING, farg=farg, kjol=farg, kjolmonster=monster, **kw)


# --- yrken --------------------------------------------------------------------


@dataclass(frozen=True)
class Sida:
    """Yrket i ett av lägren."""
    drakt: Drakt
    hatt: str
    kropp: K.Matt


@dataclass(frozen=True)
class Yrke:
    t: Sida | None
    s: Sida | None
    verktyg: str | None = None
    hall: str = "axel"
    arbete: str = "bjud"
    andra: str | None = None
    rygg: str | None = None            # hallonkorg, vedknippe, skrotsack
    over: str | None = None            # ok
    hals: str | None = None            # korvband
    vara: str | None = None            # bär alltid något


def _vastkarl(farg, vast, **kw):
    return Drakt(farg, byxliv=True, vast=vast, sko="#3a302a", **kw)


YRKEN: dict[str, Yrke] = {
    "barare": Yrke(Sida(_t("#b0593f", lapp="#6d7b4a"), "vante_gul", PYSSLING), Sida(DRANG, "keps_gra", MANNISKA), hall="fri", arbete="plocka"),
    "hantlangare": Yrke(Sida(_t("#c9a25e", byxor="#6d5a45", haklapp=True, hangslen="#6d5a45", ett_hangsle=True, snore=False), "ask", P_RUND),
                        Sida(_k(STALLDRAKT, monster=None, farg="#d8b064", ficka="tumstock"), "keps_hantlangare", MANNISKA), "spade", "axel", "hamra"),
    "skogshuggare": Yrke(Sida(_t("#7d9058", RUTIG_GRON, byxor="#6b5a44"), "kotte", PYSSLING),
                         Sida(Drakt("#7d9058", RUTIG_GRON, byxor="#5b5f58", byxliv=True, hangslen="#5a4030", skor="stovel", sko="#4a3a2c"), "skinnmossa", BRED), "yxa", "axel", "hugga"),
    "sagare": Yrke(Sida(_t("#d2b678", byxor="#7a5a40", lapp="#a5553f"), "hyvelspan", P_LANG), Sida(_k(DRANG, forklade=SKINN, hangslen=None, balte="#4a3424"), "keps_brun", MANNISKA), "bagsag", "axel", "saga"),
    "vedhuggare": Yrke(Sida(_t("#c65a45", RUTIG_ROD, byxor="#5b5146"), "naver", P_RUND),
                       Sida(Drakt("#c65a45", RUTIG_ROD, byxor="#4f4a45", byxliv=True, hangslen="#3f3a35", skor="stovel", sko="#3a302a", bar_arm=True), "sloka", BRED), "klyvyxa", "axel", "hugga", rygg="vedknippe"),
    "stenrojare": Yrke(Sida(_t("#a5a096", flott=True, flottfarg="#d8d3c8", byxor="#6a655c"), "notskal", PYSSLING),
                       Sida(Drakt("#a5a096", flott=True, flottfarg="#d8d3c8", byxor="#6a655c", byxliv=True, forklade="#6f5842", forkladebrost=True, sko="#4a3a30", snore=True), "filthatt_gra", MANNISKA),
                       "hacka", "axel", "hugga"),
    "vattenbarare": Yrke(Sida(_t("#6d9484", byxor="#575f66"), "nackrosblad", PYSSLING), Sida(_k(DRANG, monster=None, farg="#c9d3d6", skor="stovel", sko="#4a5058"), "keps_brun", LANG), None, "ok", "mata", over="ok"),
    "bonde": Yrke(Sida(_t("#e6d9b8", scarf="#b8402f", byxor="#7a6a4a"), "halmhatt", PYSSLING),
                  Sida(_k(DRANG, scarf="#b8402f", krage=None, monster=None, farg="#e9dfc4", ficka="nasduk"), "halmhatt_s", MANNISKA), "jordhacka", "axel", "kratta"),
    "slatterkarl": Yrke(Sida(_t("#f3ecd8", byxor="#8a7a58", bar_arm=True, rand=None), "knutduk", P_LANG),
                        Sida(_k(DRANG, farg="#f3ecd8", monster=None, byxor="#8a7a58", knalapp="#6d7b4a", snore=True, ett_hangsle=True), "knutduk", LANG), "lie", "axel", "meja"),
    "mjolnare": Yrke(Sida(_t("#e3dccb", byxor="#b9b0a0", flott=True, forklade="#f4efe2"), "mjolpase", P_RUND),
                     Sida(Drakt("#e3dccb", byxor="#b9b0a0", byxliv=True, flott=True, forklade="#f4efe2", sko="#8a7a64", bar_arm=True), "mjolnare", RUND), None, "bar", "mata", vara="sack"),
    "bagare": Yrke(Sida(_t("#f1e9d8", rutigt("#d9cdb4", 7, 1.2), byxor="#8a8a92", bar_arm=True, forklade="#fbf7ec", forkladebrost=True, snore=False, rand=None, scarf="#b8402f"), "kakform", P_RUND),
                   Sida(Drakt("#f1e9d8", byxor="#8a8a92", byxmonster=rutigt("#6a6a72", 5, 1.0), byxliv=True, bar_arm=True, forklade="#fbf7ec", scarf="#b8402f", knappar="#8a8a92", skor="trasko"), "bagare", RUND),
                   "brodspade", "axel", "saga"),
    "bryggare": Yrke(Sida(_t("#cbb27c", byxor="#5c4a38", bar_arm=True, forklade="#6b4a30", forkladebrost=True, snore=False), "kapsyl", P_RUND),
                     Sida(Drakt("#cbb27c", byxor="#5c4a38", byxliv=True, bar_arm=True, forklade="#6b4a30", forkladebrost=True, skor="trasko", krage="#efe7d3"), "bryggarhatt", RUND), "bagge", "hand", "bjud"),
    "kokerska": Yrke(Sida(_kl("#c97f5a", bar_arm=True, forkladebrost=True, forklade="#f6f1e4"), "tehuva", P_RUND), Sida(PIGKLADD, "hatta", STADIG), "slev", "hand", "rora"),
    "honsvakterska": Yrke(Sida(_kl("#d8ab4e", prickigt("#fbf3e2", 7, 1.2), forklade="#f3ead6"), "aggkopp", P_LITEN), Sida(_k(PIGKLADD, scarf="#b8402f"), "duk_rod", SMAL), "korg_hona", "hang", "mata"),
    "gasvaktare": Yrke(Sida(_t("#b9b08c", byxor="#7a6a4a", vast="#66774a", snore=False), "artskida", P_LANG),
                       Sida(_k(DRANG, vast="#66774a", hangslen=None, byxor="#7a6a4a", strumpa="#e6dcc4", knalapp=None), "fjallhatt", POJKE), "vidja", "stav", "mata"),
    "grisskotare": Yrke(Sida(_t("#b98d7c", byxor="#5d6a4a", skor="stovel", sko="#4a5440"), "potatis", P_RUND),
                        Sida(_k(DRANG, skor="stovel", sko="#3f4a3a", farg="#d8b7a6", monster=None, lapp="#6d7b4a"), "filthatt_brun", RUND), "hink_skulor", "hang", "mata"),
    "ladugardspiga": Yrke(Sida(_kl("#c9bda6", randigt("#b8402f", 7, 1.8), bar_arm=True), "duk_bla", PYSSLING),
                          Sida(_k(PIGKLADD, kjolmonster=randigt("#eef0ea", 6, 1.4), skor="stovel", sko="#5a5048", farg="#8fa5bd"), "duk_bla", STADIG), "mjolkkanna", "hang", "plocka"),
    "faraherde": Yrke(Sida(_t("#8f7a5c", byxor="#6b5a44", vast="#ece2c8"), "ulltuss", P_LANG),
                      Sida(_vastkarl("#cfc6b0", "#ece2c8", byxor="#6b5a44", strumpa="#b8ab92"), "filthatt_gra", LANG), "herdestav", "stav", "mata"),
    "fiskare": Yrke(Sida(_t("#e3b62f", prickigt("#c99a1e", 30, 0.5), byxor="#5d6d78", skor="stovel", sko="#3f4a52", knappar="blck", snore=False, rand=None), "sydvast", PYSSLING),
                    Sida(Drakt("#e3b62f", byxor="#5d6d78", skor="stovel", sko="#3f4a52", knappar="blck", ficka="nasduk"), "sydvast", MANNISKA), "metspo", "axel", "fiska"),
    "barplockare": Yrke(Sida(_kl("#8b9a58", prickigt("#f3ead6", 7, 1.2), forklade="#d9a0a0"), "hallon", P_LITEN),
                        Sida(_k(PIGKLADD, kjol="#8fa66a", farg="#8fa66a", kjolmonster=prickigt("#f3ead6", 7, 1.2)), "duk_gron", SMAL), "baerhink", "hang", "plocka", rygg="hallonkorg"),
    "slaktare": Yrke(Sida(_t("#efe7d8", byxor="#4f4a48", bar_arm=True, forklade="#f4efe2", forklademonster=randigt("#b8402f", 5, 1.6), forkladebrost=True, snore=False, rand=None), "korvskiva", P_RUND),
                     Sida(Drakt("#efe7d8", byxor="#4f4a48", byxliv=True, bar_arm=True, forklade="#f4efe2", forklademonster=randigt("#b8402f", 5, 1.6), forkladebrost=True, sko="#3a302a"), "slaktare", BRED),
                     "kniv", "hand", "hacka", hals="korvband"),
    "skrotsamlare": Yrke(Sida(_t("#7b7f78", byxor="#5a4a3c", lapp="#b5683a", scarf="#5f7c96"), "konservburk", PYSSLING),
                         Sida(Drakt("#7b7f78", byxor="#5a4a3c", lapp="#b5683a", scarf="#5f7c96", knappar="#c9a24a", snore=True, sko="#3a302a", knalapp="#8a9bb0"), "plommonstop", MANNISKA),
                         "magnet", "axel", "kratta", rygg="skrotsack"),
    "smed": Yrke(Sida(_t("#5d5a58", byxor="#3f3b39", bar_arm=True, forklade="#7a4f32", forkladebrost=True, flott=True, flottfarg="#2b2826", snore=False), "mutter", P_RUND),
                 Sida(Drakt("#8d8578", byxor="#3f3b39", byxliv=True, bar_arm=True, forklade="#7a4f32", forkladebrost=True, flott=True, flottfarg="#2b2826", sko="#2f2824"), "kalott", BRED), "slagga", "axel", "hugga"),
    "snickare": Yrke(Sida(_t("#7f98ae", rutigt("#e9e2cf", 7, 1.8), byxor="#8a7350", haklapp=True, hangslen="#8a7350", snore=False), "papper", P_LANG),
                     Sida(_k(STALLDRAKT, ficka="tumstock"), "papper", LANG), "tumstock", "hand", "saga"),
    "stickerska": Yrke(Sida(_kl("#8f6d8a", tvarrandigt("#e9dcc0", 9, 2.2), scarf="#d8ab4e"), "garnnystan", PYSSLING),
                       Sida(_k(PIGKLADD, scarf="#b8402f", kjolmonster=tvarrandigt("#e9e4d4", 10, 1.8)), "duk_lila", GUMMA), "stickning", "hand", "sticka"),
    "garvare": Yrke(Sida(_t("#c4b493", byxor="#5b4a3a", bar_arm=True, forklade="#5e4230", forkladebrost=True, snore=False), "laderlapp", P_LANG),
                    Sida(Drakt("#c4b493", byxor="#5b4a3a", byxliv=True, bar_arm=True, forklade="#5e4230", forkladebrost=True, sko="#3a302a"), "kalott", LANG), "skinn", "hand", "rora"),
    "handlare": Yrke(Sida(_t("#f3ecda", randigt("#c9b48a", 6, 1.2), byxor="#5a5650", vast="#7a3b34", knappar="#e0b84a", snore=False, rand=None), "tradrulle", P_RUND),
                     Sida(_vastkarl("#f3ecda", "#3f5a7a", byxor="#5a5650", knappar="#e0b84a", ficka="klocka", krage="#fbf7ec"), "battethatt", RUND), "vag", "hand", "bjud"),
    "uppfinnare": Yrke(Sida(_t("#cdbf9e", rutigt("#a5936a", 7, 1.6), byxor="#6b5a44", knappar="#8a3326", lapp="#5f7c96", scarf="#6c7d3a", snore=False), "uppfinnare", PYSSLING), None, "skiftnyckel", "hang", "rora"),
    "maskinist": Yrke(None, Sida(_k(STALLDRAKT, farg="#5b7da6", monster=None, krage=None, bar_arm=False, flott=True, flottfarg="#2f3a48"), "keps_maskin", MANNISKA), "oljekanna", "hang", "rora"),
    "rostare": Yrke(Sida(_t("#a87b52", byxor="#4f4238", forklade="#e6d7b5", scarf="#4a3a30"), "kaffematt", PYSSLING), None, "rostpanna", "axel", "saga"),
    "vedkastare": Yrke(Sida(_t("#8c7a5c", RUTIG_ROD, byxor="#5b5146", scarf="#d8ab4e", bar_arm=True), "vedskiva", P_RUND),
                       Sida(Drakt("#8f8a7a", rutigt("#3f5f86", 8, 2.6), byxor="#5b5146", byxliv=True, scarf="#3f66a0", hangslen="#4a3424", skor="stovel", sko="#3a302a", bar_arm=True), "kastrull", BRED),
                       "vedtra", "axel", "kasta", rygg="vedknippe"),
    "rekryt": Yrke(Sida(_t("#a39a86", byxor="#5b5146", lapp="#b5683a"), "strumpa", P_LITEN),
                   Sida(_k(DRANG, monster=None, farg="#c9c6bc", bar_arm=False, knalapp="#b98a4a", snore=True, hangslen=None), "stickad_rekryt", POJKE), "bylte", "axel", "bjud"),
}

# Bärarna är många: de får olika vante, hår och tröja, eller keps och ansikte, så att en rad inte ser stämplad ut.
BARARVARIANTER = [
    (Sida(_t("#8f8464", byxor="#6b4a3a", lapp="#b5683a"), "vante", P_RUND), Sida(_k(DRANG, monster=None, farg="#dcd6c6", byxor="#5f6872", knalapp="#b98a4a"), "keps_rutig", POJKE)),
    (Sida(_t("#c08a4a", tvarrandigt("#8a4a34", 9, 3), byxor="#5f5a50"), "vante_gron", P_LANG), Sida(_k(DRANG, monster=rutigt("#7f9cc0", 7, 1.8), knalapp=None, bar_arm=False), "keps_brun", BRED)),
    (Sida(_t("#8a8f52", byxor="#7a6a4a", lapp="#d8ab4e"), "vante_gra", P_LITEN), Sida(_k(DRANG, hangslen="#b8402f", monster=None, farg="#cfd6d8", knalapp=None, skor="stovel"), "keps_gra", LANG)),
]


@dataclass(frozen=True)
class Soldat:
    """Ett utseende i en enhet: kläderna, det hen håller i och hur hen slår."""
    sida: Sida
    verktyg: str | None
    hall: str
    slag: str
    andra: str | None = None
    rygg: str | None = None


# Uppbådet: egna kläder, men samma mössa och samma armbindel.
BLUS = Drakt("#7288a0", byxor="#5b5f66", byxliv=True, balte="#4a3424", skor="stovel", sko="#3a3230", knappar="#d6c9a4", krage="#e6e0d0", bindel=True)
GARDE = Drakt("#48688f", STICKAT, byxor="#5a544c", skor="stovel", sko="#3a3230", rand="ja", extra=(D.troskplat,), bindel=True)
POJKDRAKT = Drakt("#e6e0d0", tvarrandigt("#48688f", 8, 3), arm="#4f6f98", byxor="#6b5a44", strumpa="#e6b991", byxliv=True, hangslen="#6b4a30", ett_hangsle=True, ficka="nasduk", bindel=True, stor_bindel=True)

# Varje enhet har sin egen silhuett i varje läger, och flera utseenden: t_rafsbrigaden, t_rafsbrigaden_2 och så vidare.
# På Torpet är inga två likadana. På Storgården är det folket som skiljer, inte utrustningen. Namnen på enheterna står i
# data/units.json (camps).
SOLDATER: dict[str, tuple[Soldat, ...]] = {
    # Krattkompaniet
    "t_rafsbrigaden": (
        Soldat(Sida(_t("#a5553f", byxor="#5b5146", snore=False, balte="#4a3424", scarf="#d8ab4e"), "kopp", PYSSLING), "kratta", "vapen", "rafsslag"),
        Soldat(Sida(_t("#8d8a4e", tvarrandigt("#d9c58c", 9, 2.6), byxor="#6b4a3a", lapp="#b5683a"), "tesil", P_LANG), "kratta", "vapen", "rafsslag"),
        Soldat(Sida(_t("#c08a4a", byxor="#5f5a50", scarf="#a5553f", lapp="#6d7b4a"), "sockerlock", P_RUND), "kratta", "vapen", "rafsslag")),
    # Dörrvakten
    "t_hogaffelgardet": (
        Soldat(Sida(_t("#a9483a", byxor="#4f4a45", snore=False, extra=(A.grytlapp,)), "stickad_garde", P_RUND), "hogaffel", "vapen", "stota", "dorr_dass"),
        Soldat(Sida(_t("#8a6a4a", byxor="#5b5146", snore=False, extra=(A.grytlapp,)), "stickad_garde_gron", P_RUND), "hogaffel", "vapen", "stota", "dorr_skafferi")),
    # Gummibandet
    "t_slangbellepojkarna": (
        Soldat(Sida(_t("#c9a95e", tvarrandigt("#a5553f", 8, 3), byxor="#7a6a4a", snore=False), "snoddhatt", P_LITEN), "armborst", "gevar", "skjut_klyka"),
        Soldat(Sida(_t("#9aa05c", byxor="#6b4a3a", lapp="#d8ab4e", scarf="#a5553f"), "klypor", P_LANG), "armborst", "gevar", "skjut_klyka")),
    # Kaffepysslingen
    "t_kaffedrangen": (Soldat(Sida(_t("#dcd2ba", byxor="#5b5146", forklade="#fbf6ea", forkladebrost=True, snore=False), "servett", P_LITEN), None, "bar", "bjud_panna", rygg="storpanna"),),
    # Räfsbrigaden
    "s_rafsbrigaden": (
        Soldat(Sida(BLUS, "batmossa", MANNISKA), "rafsa", "vapen", "rafsslag"),
        Soldat(Sida(_k(BLUS, farg="#8794a0", byxor="#4f5d70", vast="#4a5a70", ficka="nasduk"), "batmossa", BRED), "rafsa", "vapen", "rafsslag"),
        Soldat(Sida(_k(BLUS, farg="#66809c", byxor="#6a655c", hangslen="#4a3424", balte=None), "batmossa", LANG), "rafsa", "vapen", "rafsslag")),
    # Högaffelgardet
    "s_hogaffelgardet": (
        Soldat(Sida(GARDE, "brandhjalm", BRED), "hogaffel", "vapen", "stota", "kastrullock"),
        Soldat(Sida(_k(GARDE, farg="#566f8c", byxor="#4f5258"), "brandhjalm", BRED), "hogaffel", "vapen", "stota", "kastrullock")),
    # Slangbellepojkarna
    "s_slangbellepojkarna": (
        Soldat(Sida(POJKDRAKT, "keps_bak", POJKE), "slangbella", "hand", "skjut_slang"),
        Soldat(Sida(_k(POJKDRAKT, farg="#8fa5bd", monster=None, byxor="#4f5d70", ficka=None, knappar="#e9e2cf"), "skolmossa", POJKE), "slangbella", "hand", "skjut_slang")),
    # Kaffepigan
    "s_kaffedrangen": (Soldat(Sida(_k(PIGKLADD, farg="#4a5f80", kjol="#4a5f80", bindel=True), "hatta", SMAL), "bricka", "bricka", "bjud_bricka"),),
}

# Gubbens kamrater, som bara är med i matcher med platser
KAMRATER: dict[str, tuple[Soldat, ...]] = {
    # Kortlaget: Algots kamrater, var och en i sina egna kläder och med det som stod närmast dörren
    "t_ganget": (
        Soldat(Sida(_t("#e6d9b8", rutigt("#8a4a34", 7, 1.8), byxor="#4f5a66", vast="#6b4a3a", knappar="#e0b84a", snore=False, rand=None), "kapsyl", P_RUND), "kratta", "vapen", "rafsslag"),
        Soldat(Sida(_t("#6d9484", byxor="#5d6d78", skor="stovel", sko="#3f4a52", scarf="#d8ab4e", snore=False), "ulltuss", P_LANG), "herdestav", "vapen", "rafsslag"),
        Soldat(Sida(_t("#b98d7c", tvarrandigt("#f3ead6", 9, 2.6), byxor="#6d5a45", haklapp=True, hangslen="#6d5a45", snore=False), "notskal", PYSSLING), "spade", "vapen", "rafsslag"),
        Soldat(Sida(_kl("#8f6d8a", prickigt("#f3ead6", 7, 1.2), forklade="#eee4cc", scarf="#a5553f"), "duk_gul", P_LITEN), "jordhacka", "vapen", "rafsslag")),
    # Jaktlaget: Holgers kamrater, i det de har på sig när de jagar
    "s_ganget": (
        Soldat(Sida(Drakt("#7d8a5a", byxor="#5b5f58", vast="#5a4a34", knappar="#c9a24a", balte="#4a3424", skor="stovel", sko="#3a302a"), "fjallhatt", RUND), "rafsa", "vapen", "rafsslag"),
        Soldat(Sida(Drakt("#a5553f", rutigt("#5b2a20", 8, 2.4), byxor="#6b5a44", byxliv=True, hangslen="#3f3a35", skor="stovel", sko="#4a3a2c"), "skinnmossa", LANG), "spade", "vapen", "rafsslag"),
        Soldat(Sida(Drakt("#b8ab92", STICKAT, byxor="#5b4a3a", scarf="#66774a", skor="stovel", sko="#3a3230", rand="ja"), "sloka", BRED), "rafsa", "vapen", "rafsslag"),
        Soldat(Sida(Drakt("#cfc6b0", byxor="#4f5a48", vast="#66774a", knappar="#d6c9a4", ficka="klocka", strumpa="#b8ab92", skor="kanga", sko="#4a3a2c"), "filthatt_gra", MANNISKA), "herdestav", "vapen", "rafsslag")),
}

VERKTYG = A.VERKTYG | D.VERKTYG
RIGG = Rigg("folk", "folk@2x.png")
# Kamraterna har ett eget ark, som bara läses när de är med. Folkets ark är detsamma vare sig de finns eller inte. Rörelserna som
# folkets rigg redan har för en kropp skrivs inte en gång till (Rigg.grund).
GANGET = Rigg("ganget", "ganget@2x.png", grund=RIGG)


def riggen(figur: str) -> Rigg:
    """Riggen som figuren hör till: kamraternas eller folkets."""
    return GANGET if "_ganget" in figur else RIGG


def _drakt_id(d: Drakt, vad: str, *mer, _cache={}) -> str:
    """Kort och beständigt namn för en dräktdel: samma dräkt ger samma del."""
    if vad in ("overarm", "underarm"):
        nyckel = (vad, d.arm or d.farg, d.bar_arm, bool(d.vast), d.armmonster or (d.monster if not d.arm else None), *((d.stor_bindel,) if d.bindel and vad == "overarm" else ()), *mer)
    else:
        nyckel = (vad, d.byxor, d.byxmonster, bool(d.kjol), *((d.sko, d.skor, d.strumpa, d.knalapp, *mer) if vad == "vad" else ()))
    return _cache.setdefault(nyckel, f"{vad}_{len(_cache)}")


UPPTAGNA = ("hang", "bar", "ok", "vapen", "bricka", "gevar")       # båda händerna håller i något


def _bygg(namn: str, m, d: Drakt, ansikte: str, hatt: str, verktyg=None, andra=None, rygg=None, over=None, hals=None, hall="") -> dict:
    """Delarna i alla vyer för en figur. Lika delar delas mellan figurerna."""
    delar = {}
    rigg = riggen(namn)
    mn = m.typ
    rs = m.r / 17
    liten = m.namn == "pyssling"
    storlek = 1.0 if liten else 1.28
    hangande = {"kaffepanna": 0.72, "korg_kaffe": 0.78, "korg_hona": 0.8, "mjolkkanna": 0.8, "hink_skulor": 0.86, "baerhink": 0.86} if liten else {"kaffepanna": 0.85}
    a = ANSIKTEN[ansikte]
    hy = -2.6 if liten else 0              # pysslingens stora ögon ska synas under kanten
    # Armar och ben är lika i alla vyer (utom skorna)
    ua = {}
    for b, oppen in (("F", not verktyg and hall not in UPPTAGNA), ("B", hall not in UPPTAGNA)):
        ua[b] = rigg.del_(f"{mn}_{_drakt_id(d, 'underarm', a.hud, oppen)}", lambda c, oppen=oppen: K.underarm(c, m, d, a.hud, oppen))
    lar = rigg.del_(f"{mn}_{_drakt_id(d, 'lar')}", lambda c: K.lar(c, m, d))
    for vy in ("sida", "fram", "bak", *SNETT):
        s = {}
        R = halvkropp if vy in SNETT else K
        axel = "sida" if vy == "sida" else "fram"
        oa = rigg.del_(f"{mn}_{_drakt_id(d, 'overarm')}_{axel}", lambda c, axel=axel: K.overarm(c, m, d, axel))
        vad = rigg.del_(f"{mn}_{_drakt_id(d, 'vad', a.hud)}_{vy}", lambda c, vy=vy, R=R: R.vad(c, m, d, vy, a.hud))
        for b in "FB":
            s[f"arm{b}_o"], s[f"arm{b}_u"] = (oa, 1, 0, 0), (ua[b], 1, 0, 0)
            s[f"ben{b}_o"], s[f"ben{b}_u"] = (lar, 1, 0, 0), (vad, 1, 0, 0)
        s["kropp"] = (rigg.del_(f"{namn}_kropp_{vy}", lambda c, vy=vy, R=R: R.kropp(c, m, d, vy, a.hud)), 1, 0, -m.hoft_y)
        if d.kjol:
            s["kjol"] = (rigg.del_(f"{namn}_kjol_{vy}", lambda c, vy=vy, R=R: R.kjol(c, m, d, vy)), 1, 0, -m.hoft_y)
        hx = {"sida": 1, "f45": C, "b45": C}.get(vy, 0) * (m.huvud[0] - m.hals[0])
        # Bara bärarna får någonsin bära pannkakor.
        humor_i_vyn = ("glad", "ledsen", "arg") + (("lycklig",) if "_barare" in namn else ())
        for humor in humor_i_vyn if not bakifran(vy) else ("glad",):
            del_ = rigg.del_(f"huvud_{ansikte}_{vy}" + ("" if humor == "glad" else f"_{humor}"), lambda c, vy=vy, hu=humor, R=R: R.huvud(c, a, vy, hu))
            s["huvud" if humor == "glad" else f"huvud:{humor}"] = (del_, rs, hx, m.huvud[1] - m.hals[1])
        s["hatt"] = (rigg.del_(f"hatt_{hatt}_{vy}", lambda c, vy=vy: HATTAR[hatt](c, vy)), rs * m.hatt, 0, hy)
        if vy == "sida" and hatt.startswith("vante"):
            s["hatt:ledsen"] = (rigg.del_(f"hatt_{hatt}_sida_slokar", lambda c: HATTAR[hatt](c, "sida", slokar=True)), rs * m.hatt, 0, hy)
        if verktyg:
            del_, rita = (f"{verktyg}_{vy}", D.bricka(vy)) if verktyg == "bricka" else (verktyg, VERKTYG[verktyg])
            s["verktyg"] = (rigg.del_(del_, rita, 100), storlek * hangande.get(verktyg, 1), 0, 0)
        if andra:
            v = "fram" if vy == "bak" else vy
            del_, rita = (f"{andra}_{v}", D.dorr(*D.DORRAR[andra[5:]], v)) if andra.startswith("dorr_") else (andra, VERKTYG[andra])
            s["andra"] = (rigg.del_(del_, rita, 100), storlek * hangande.get(andra, 1), 0, 0)
        if rygg == "storpanna":
            s["rygg"] = (rigg.del_(f"{rygg}_{vy}", D.storpanna(vy), 100), storlek, 0, 0)
        elif rygg:
            v = "bak" if vy == "fram" else vy
            s["rygg"] = (rigg.del_(f"{rygg}_{v}", getattr(A, rygg)(v), 100), storlek * (0.9 if liten else 1), 0, 0)
        if over:
            v = "fram" if vy == "bak" else vy
            s["over"] = (rigg.del_(f"{over}_{v}", getattr(A, over)(v), 100), storlek * 0.95, 0, 0)
        if hals:
            s["hals"] = (rigg.del_(f"{mn}_{hals}_{vy}", getattr(A, hals)(vy, m)), 1, 0, -m.hoft_y)
        if liten and not rygg and not over:
            s["mes"] = (rigg.del_(f"mes_{vy}", A.mes(vy), 100), 1, 0, 0)
            s["rem"] = (rigg.del_(f"{mn}_rem_{vy}", A.rem(vy, m)), 1, 0, -m.hoft_y)
        delar[vy] = s
    return delar


def _figur(namn, m, delar, hall, arbete, slag="hacka", vara=None, **kw):
    if vara:
        for s in delar.values():
            s["vara"] = (vara, 1, 0, 0)
    hojd = -(m.huvud[1] - m.r) + 14
    riggen(namn).figurer[namn] = Figur(namn, m.typ, delar, hall, arbete, slag, hojd, skugga=50 if m.namn == "pyssling" else 64, **kw)


def _folk(namn: str, sida: Sida, hall: str, arbete: str, slag: str = "hacka", ansikte: str = "", vara=None, mes=False, **delar) -> None:
    _figur(namn, sida.kropp, _bygg(namn, sida.kropp, sida.drakt, ansikte or namn, sida.hatt, hall=hall, **delar), hall, arbete, slag, vara=vara, mes=mes)


def _samla() -> None:
    for m in KROPPAR:
        sk = skelett(m)
        sk.namn = m.typ
        RIGG.skelett[m.typ] = sk
        RIGG.rorelser[m.typ] = rorelser(m)
        halvprofil.koppla(sk, RIGG.rorelser[m.typ], m)

    for y, d in YRKEN.items():
        delat = dict(verktyg=d.verktyg, andra=d.andra, rygg=d.rygg, over=d.over, hals=d.hals, vara=d.vara)
        if d.t:
            _folk(f"t_{y}", d.t, d.hall, d.arbete, mes=y in ("barare", "mjolnare"), **delat)
        if d.s:
            _folk(f"s_{y}", d.s, d.hall, d.arbete, **delat)
    for i, (t, s) in enumerate(BARARVARIANTER, start=2):
        _folk(f"t_barare_{i}", t, "fri", "plocka", mes=True)
        _folk(f"s_barare_{i}", s, "fri", "plocka")
    for e, utseenden in SOLDATER.items():
        for i, d in enumerate(utseenden, start=1):
            _folk(e if i == 1 else f"{e}_{i}", d.sida, d.hall, d.slag, d.slag, verktyg=d.verktyg, andra=d.andra, rygg=d.rygg)

    # Gubbarna. Algot: blå keps, vitt skägg, rutig skjorta och blåställ. Holger: hatt, väst och klocka.
    algot = Drakt("#f0e6cc", rutigt("#b8402f", 8, 2.2), byxor="#41618c", byxliv=True, haklapp=True, hangslen="#41618c", skor="trasko", knalapp="#b98a4a", ficka="tumstock", bar_arm=True)
    _folk("t_gubben", Sida(algot, "keps_bla", ALGOT), "axel", "skjut_bossa", "skjut_bossa", "algot", verktyg="bossa")
    holger = Drakt("#ece5d4", byxor="#6d6252", byxliv=True, vast="#7a5a3a", knappar="#e0b84a", skor="stovel", sko="#33291f", scarf="#48688f", ficka="klocka")
    _folk("s_gubben", Sida(holger, "holgerhatt", HOLGER), "axel", "skjut_bossa", "skjut_bossa", "holger", verktyg="bossa")

    # Fläskkavalleristen, traktorföraren och katapultens två karlar, som ritas ihop med djuret eller maskinen
    ryttare = Drakt("#48688f", STICKAT, byxor="#7a6a55", balte="#4a3424", skor="stovel", sko="#3a2f28", scarf="#f0ead8", rand="ja", bindel=True)
    _folk("s_ryttare", Sida(ryttare, "stickad_garde_s", MANNISKA), "vapen", "rida_sla", "rida_sla", verktyg="tralans")
    _folk("s_forare", Sida(_k(YRKEN["maskinist"].s.drakt, scarf="#e6dcc4", bindel=True), "keps_forare", MANNISKA), "fri", "kora", "kora")
    _folk("t_skytt", Sida(_t("#a5894f", lapp="#5f7c96", balte="#4a3424", snore=False), "kork", PYSSLING), "fri", "knuffa", "heja")
    _folk("t_skytt_2", Sida(_t("#a5553f"), "notskal", PYSSLING), "fri", "knuffa", "heja")

    # De som följer med på kon, mattpiskaren, skrindan och cyklarna (art/animals/armedjur.py). Cyklisterna slåss också till fots.
    _folk("t_kodrivare", Sida(_t("#6d9484", rutigt("#d9e0cc", 7, 1.4), byxor="#6b4a3a", lapp="#d8ab4e"), "duk_gul", P_LITEN), "fri", "rida_locka", "rida_locka", verktyg="hospo")
    _folk("t_eldare", Sida(_t("#7b6a58", byxor="#3f3b39", flott=True, flottfarg="#2b2826", scarf="#a5553f", bar_arm=True), "vedskiva", PYSSLING), "fri", "mata", "heja", verktyg="vedtra")
    _folk("s_kusk", Sida(_k(BLUS, farg="#d9d3c4", byxor="#6a655c", vast="#4a5a70", bindel=True, scarf="#3f66a0"), "filthatt_gra", RUND), "fri", "kora", "kora")
    _folk("s_cyklist", Sida(Drakt("#3a3d46", byxor="#3a3d46", krage="#fbf7ec", knappar="#d6c9a4", sko="#26241f", bindel=True), "batmossa", POJKE), "vapen", "rafsslag", "rafsslag", verktyg="rafsa")
    _folk("s_cyklist_2", Sida(_k(BLUS, farg="#7f93a8", skor="kanga", strumpa="#c9c2b2"), "batmossa", MANNISKA), "vapen", "rafsslag", "rafsslag", verktyg="rafsa")

    # Lösa delar som spelet sätter dit
    RIGG.del_("vara_agg", A.stort_agg, 100)
    for n in ("kopp", "slangbella_spand", "armborst_spand", "sack", "vimpel", "vimpelstang", "medalj", "hammare", "pensel", "lie", "skoppa", "spett", "metspo_ute", "metspo_ute_lang", "metspo_fisk", "pipa", "magnet_tom"):
        RIGG.del_(n, VERKTYG[n], 100)

    # Kamraterna sist: delarnas namn är numrerade i den ordning de kommer (_drakt_id), och folkets ska inte ändras av dem
    for e, utseenden in KAMRATER.items():
        for i, d in enumerate(utseenden, start=1):
            _folk(e if i == 1 else f"{e}_{i}", d.sida, d.hall, d.slag, d.slag, verktyg=d.verktyg, andra=d.andra, rygg=d.rygg)
    for n in sorted({f.skelett for f in GANGET.figurer.values()}):
        GANGET.skelett[n], GANGET.rorelser[n] = RIGG.skelett[n], RIGG.rorelser[n]


_samla()


def bygg(mapp) -> None:
    """Anropas av art/render.py."""
    RIGG.skriv(mapp)
    GANGET.skriv(mapp)
