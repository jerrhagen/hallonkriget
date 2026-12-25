"""
Provet med åtta riktningar (docs/beslut.md, F33): en bärare och en räfsa som också har vyerna snett framifrån och snett
bakifrån, i en egen liten atlas. Spelet läser den bara med --riktningar=8, så provet kostar ingenting för den som spelar.

    python3 art/render.py attariktningar     # game/art/people/prov8@2x.png, prov8_kant.png och prov8_rig.json
"""
from __future__ import annotations

from dataclasses import replace

from people import attribut as A, folk, halvprofil as S, kroppsdelar as K
from people.dockstil import tvarrandigt
from people.docka import Rigg
from people.rorelser import rorelser, skelett

RIGG = Rigg("prov8", "prov8@2x.png")
SLUT = "_8"         # t_barare_8 är t_barare med fem vyer

HATTAR = {"vante_gul": S.vante("#d9a83e", tvarrandigt("#a83f34", 13, 3.4)), "batmossa": S.batmossa()}


def _figur(namn: str, sida, hallen: tuple, verktyg: str | None = None) -> None:
    m, d, a = sida.kropp, sida.drakt, folk.ANSIKTEN[namn]
    f = folk.RIGG.figurer[namn]
    if m.typ not in RIGG.skelett:
        sk = skelett(m)
        sk.namn = m.typ
        RIGG.skelett[m.typ], RIGG.rorelser[m.typ] = sk, rorelser(m)
        S.lagg_till(sk, RIGG.rorelser[m.typ], m, hallen)
    # De tre vyer som finns, del för del ur folk.py
    for delar in f.delar.values():
        for del_, *_ in delar.values():
            RIGG.del_(del_, *folk.RIGG.delar[del_])
    delar = dict(f.delar)
    rs = m.r / 17
    for vy in S.SNETT:
        s = {k: f.delar["fram"][k] for k in ("armF_o", "armF_u", "armB_o", "armB_u", "benF_o", "benB_o", "verktyg") if k in f.delar["fram"]}
        vad = RIGG.del_(f"{namn}_vad_{vy}", lambda c, vy=vy: S.vad(c, m, d, vy, a.hud))
        s["benF_u"] = s["benB_u"] = (vad, 1, 0, 0)
        s["kropp"] = (RIGG.del_(f"{namn}_kropp_{vy}", lambda c, vy=vy: S.kropp(c, m, d, vy, a.hud)), 1, 0, -m.hoft_y)
        humor = [p.partition(":")[2] or "glad" for p in f.delar["fram"] if p.startswith("huvud")] if vy == "f45" else ["glad"]
        for hu in humor:
            del_ = RIGG.del_(f"huvud_{namn}_{vy}" + ("" if hu == "glad" else f"_{hu}"), lambda c, vy=vy, hu=hu: S.huvud(c, a, vy, hu))
            s["huvud" if hu == "glad" else f"huvud:{hu}"] = (del_, rs, S.C * (m.huvud[0] - m.hals[0]), m.huvud[1] - m.hals[1])
        s["hatt"] = (RIGG.del_(f"hatt_{sida.hatt}_{vy}", lambda c, vy=vy: HATTAR[sida.hatt](c, vy)), rs * m.hatt, 0, f.delar["fram"]["hatt"][3])
        if "mes" in f.delar["fram"]:
            s["mes"] = (RIGG.del_(f"mes_{vy}", S.mes(vy), 100), 1, 0, 0)
            s["rem"] = (RIGG.del_(f"{namn}_rem_{vy}", S.rem(vy, m)), 1, 0, -m.hoft_y)
        delar[vy] = s
    RIGG.figurer[namn + SLUT] = replace(f, namn=namn + SLUT, delar=delar)


_figur("t_barare", folk.YRKEN["barare"].t, ("fri", "bar"))
_figur("s_rafsbrigaden", folk.SOLDATER["s_rafsbrigaden"][0].sida, ("vapen", "axel"))
RIGG.del_("sack", A.sack, 100)


def bygg(mapp) -> None:
    """Anropas av art/render.py."""
    RIGG.skriv(mapp)
