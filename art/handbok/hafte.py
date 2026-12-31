"""
Sätter handboken: ett häfte i A5 som en enda HTML-sida, av innehållet från `sim.cli -- handbok`.

Sidorna ligger i ordning i SIDOR. Ett avsnitt är en funktion som svarar med sidans innehåll, så den som ska ändra ett avsnitt
letar upp det där. Texterna står i data/handboken.json och formen i stil.css. Alla tal från datan märks med data-tal och
vägen till talet, och varje pil i kedjorna med data-kedja, så att sim.tests/Handbook/BookletTests.cs kan jämföra dem med data/.
"""
from __future__ import annotations

import base64
import html
import io
import re
import sys
from pathlib import Path

ART = Path(__file__).resolve().parent.parent
if str(ART) not in sys.path:
    sys.path.insert(0, str(ART))

from PIL import Image  # noqa: E402

from handbok import kartor, omslag  # noqa: E402
from handbok.figurer import klipp  # noqa: E402

HAR = Path(__file__).resolve().parent
SPEL = ART.parent / "game" / "art"
PAPPER = (0xf2, 0xea, 0xd3)   # en färg som JPEG ger tillbaka exakt, så att ingen ruta syns runt bilderna
PUNKTER = 300 / 25.4

# Gårdens märke vid det som bara den ena gården har
MARKE = {"torpet": '<span class="lager">Torpet</span> ', "storgarden": '<span class="lager s">Storgården</span> '}

# Bilden i figurens arbete som visar det bäst
ARBETE = {"barare": ("ga_bar", 2, "sack"), "hantlangare": ("hamra", 7, None), "skogshuggare": ("hugga", 5, None), "sagare": ("saga", 3, None), "vedhuggare": ("hugga", 5, None),
          "stenrojare": ("hugga", 2, None), "vattenbarare": ("vila_ok", 0, None), "bonde": ("kratta", 4, None), "slatterkarl": ("meja", 8, None), "mjolnare": ("mata", 3, None),
          "bagare": ("saga", 0, None), "bryggare": ("bjud", 6, None), "kokerska": ("rora", 2, None), "honsvakterska": ("mata", 0, None), "gasvaktare": ("vila_stav", 0, None),
          "grisskotare": ("mata", 3, None), "ladugardspiga": ("plocka", 3, None), "faraherde": ("vila_stav", 0, None), "fiskare": ("vila_axel", 0, None), "barplockare": ("plocka", 3, None),
          "slaktare": ("hacka", 0, None), "skrotsamlare": ("kratta", 2, None), "smed": ("hugga", 2, None), "snickare": ("saga", 1, None), "stickerska": ("sticka", 4, None),
          "garvare": ("rora", 0, None), "handlare": ("bjud", 0, None), "rekryt": ("bjud", 3, None), "uppfinnare": ("rora", 2, None), "rostare": ("saga", 0, None),
          "vedkastare": ("kasta", 4, None), "maskinist": ("rora", 2, None)}

# En enhets figurer i en rad, (figur, rörelse, bild, spegel, avstånd till nästa i procent av figurens bredd)
UPPSTALLNING = {
    "rafsbrigaden": [("t_rafsbrigaden", "vila_vapen", 0, False), ("t_rafsbrigaden_3", "rafsslag", 0, False), ("s_rafsbrigaden_2", "rafsslag", 6, False), ("s_rafsbrigaden", "vila_vapen", 0, False)],
    "hogaffelgardet": [("t_hogaffelgardet", "stota", 0, False), ("t_hogaffelgardet_2", "stota", 6, False), ("s_hogaffelgardet", "stota", 6, False)],
    "slangbellepojkarna": [("t_slangbellepojkarna", "skjut_slang", 2, False), ("t_slangbellepojkarna_2", "skjut_slang", 8, False), ("s_slangbellepojkarna", "skjut_slang", 2, False), ("s_slangbellepojkarna_2", "skjut_slang", 8, False)],
    "gasskvadronen": [("gas_marten", "ga", 0, False), ("gas_marten_2", "sla", 4, False), ("gas_marten_3", "vila", 0, False), ("gas_parad", "ga", 0, False), ("gas_parad", "vila", 0, False)],
    "kaffedrangen": [("t_kaffedrangen", "bjud", 6, False), ("t_rafsbrigaden", "fika", 5, True), ("s_kaffedrangen", "bjud", 6, False), ("s_hogaffelgardet", "fika", 5, True)],
    "honschocktruppen": [("honschocktruppen", "ga", 0, False), ("honschocktruppen_2", "sla", 5, False), ("honschocktruppen", "vila", 0, False), ("honschocktruppen_2", "ga", 3, False), ("honschocktruppen", "sla", 6, False)],
    "vedkatapulten": [("vedkatapulten", "sla", 5, False)],
    "flaskkavalleriet": [("flaskkavalleriet", "ga", 2, False), ("flaskkavalleriet", "sla", 5, False)],
    "traktorn": [("traktorn", "ga", 0, False)],
    "gubben": [("t_gubben", "skjut_bossa", 6, False), ("s_gubben", "skjut_bossa", 6, False)],
    "ganget": [("t_ganget", "vila_vapen", 0, False), ("t_ganget_4", "rafsslag", 0, False), ("t_ganget_2", "vila_vapen", 0, False), ("s_ganget_3", "vila_vapen", 0, False), ("s_ganget", "rafsslag", 6, False), ("s_ganget_2", "vila_vapen", 0, False)],
    "rosa": [("rosa", "ga", 2, False)],
    "angpiskan": [("angpiskan", "sla", 5, False)],
    "hoskrindan": [("hoskrindan", "sla", 9, False)],
    "cykelkaren": [("cykelkaren", "ga", 3, False), ("cykelkaren_2", "storma", 10, False)],
}

PIL = '<svg viewBox="0 0 34 22"><path d="M1 11H28M19 3l10 8-10 8" fill="none" stroke="#a3341f" stroke-width="4"/></svg>'


class Bilder:
    """Bilderna i häftet. Var och en ligger en gång i sidans stilmall, plattad mot pappret och i den storlek den trycks."""

    def __init__(self) -> None:
        self.klasser: dict[str, tuple[float, str]] = {}
        self._namn: dict[str, str] = {}

    def lagg(self, namn: str, hamta, bredd: float, hojd: float, kvalitet: int = 88) -> str:
        """Namnet på klassen för en bild som får plats i bredd × hojd millimeter. hamta ger bilden, och frågas bara om den behövs."""
        klass = "b-" + re.sub(r"[^a-z0-9_-]", "-", namn.lower())
        if klass not in self.klasser or self.klasser[klass][0] < max(bredd, hojd):
            im = hamta()
            skala = min(bredd * PUNKTER / im.width, hojd * PUNKTER / im.height, 1)
            im = im.resize((max(1, round(im.width * skala)), max(1, round(im.height * skala))), Image.LANCZOS)
            self.klasser[klass] = (max(bredd, hojd), jpeg(im, kvalitet))
        return klass

    def css(self) -> str:
        return "\n".join(f".{k}{{background-image:url({u})}}" for k, (_, u) in self.klasser.items())


def jpeg(im: Image.Image, kvalitet: int = 88) -> str:
    if im.mode == "RGBA":
        botten = Image.new("RGB", im.size, PAPPER)
        botten.paste(im, (0, 0), im)
        im = botten
    ut = io.BytesIO()
    im.convert("RGB").save(ut, "JPEG", quality=kvalitet, subsampling=0, optimize=True)
    return "data:image/jpeg;base64," + base64.b64encode(ut.getvalue()).decode()


def rad_av(poser: list[tuple], tathet: float = .86) -> Image.Image:
    """Figurer på rad med fötterna på samma linje."""
    ims = [klipp(f, r, b, "sida", s) for f, r, b, s in poser]
    x, lagen = 0, []
    for im in ims:
        lagen.append(x)
        x += round(im.width * tathet)
    ut = Image.new("RGBA", (max(l + im.width for l, im in zip(lagen, ims)), max(im.height for im in ims)))
    for l, im in zip(lagen, ims):
        ut.alpha_composite(im, (l, ut.height - im.height))
    return ut


class Hafte:
    def __init__(self, d: dict, stampel: str) -> None:
        self.d, self.stampel, self.bilder = d, stampel, Bilder()
        self.kap = {c["id"]: c for c in d["chapters"]}
        self.hus = {h["id"]: h for h in d["houses"]}
        self.vara = {g["id"]: g for g in d["goods"]}
        self.enhet = {u["id"]: u for u in d["units"]}

    # --- text -----------------------------------------------------------------------------------

    def text(self, s: str) -> str:
        """Texten med talen märkta. Hårda mellanslag mellan ett tal och ordet efter, så att de inte skiljs åt av radslutet."""
        s = html.escape(s, quote=False)
        return re.sub("\x01(.*?)\x02(.*?)\x03", lambda m: f'<span data-tal="{html.escape(m[1])}">{m[2]}</span>', s)

    def tal(self, vag: str, varde) -> str:
        return f'<span data-tal="{vag}">{varde}</span>'

    def stycken(self, rader: list[str]) -> str:
        ut, lista = [], False
        for r in rader:
            punkt = r.startswith("- ")
            if punkt != lista:
                ut.append("<ul>" if punkt else "</ul>")
                lista = punkt
            ut.append(f"<h2>{self.text(r[2:])}</h2>" if r.startswith("# ") else f"<li>{self.text(r[2:])}</li>" if punkt else f"<p>{self.text(r)}</p>")
        return "\n".join(ut) + ("</ul>" if lista else "")

    def rubrik(self, titel: str, ingress: str = "") -> str:
        return f"<h1>{self.text(titel)}</h1>" + (f'<p class="ingress">{self.text(ingress)}</p>' if ingress else "")

    def kapitel(self, id_: str) -> str:
        return self.rubrik(self.kap[id_]["title"], self.kap[id_]["lead"])

    # --- bilder ---------------------------------------------------------------------------------

    def bild(self, namn: str, hamta, bredd: float, hojd: float, stil: str = "", etikett: str = "", klass: str = "") -> str:
        k = self.bilder.lagg(namn, hamta, bredd, hojd)
        roll = f' role="img" aria-label="{html.escape(etikett)}"' if etikett else ""
        return f'<span class="bild {k} {klass}"{roll}{f" style={chr(34)}{stil}{chr(34)}" if stil else ""}></span>'

    def ikon(self, vara: str, storlek: float = 7.5, stil: str = "") -> str:
        return self.bild("vara-" + vara, lambda: Image.open(SPEL / "goods" / f"{vara}.png").convert("RGBA"), storlek, storlek, stil, self.vara[vara]["name"])

    def husbild(self, id_: str, bredd: float, hojd: float, stil: str = "", klass: str = "", lager: str = "torpet") -> str:
        lager = {"torpet": "torpet", "storgarden": "storgarden"}.get(self.hus[id_]["faction"], lager)
        if self.hus[id_]["wall"]:
            return self.bild("mur-" + id_, lambda: _mur(id_), bredd, hojd, stil, self.hus[id_]["name"], klass)
        return self.bild(f"hus-{id_}-{lager}", lambda: omslag.hus(f"{id_}_{lager}"), bredd, hojd, stil, self.hus[id_]["name"], klass)

    def foto(self, namn: str, ratio: str, kvalitet: int = 84, bredd: float = 124, ruta: tuple | None = None) -> str:
        """En skärmbild. ruta är delen som visas, i hundradelar av bilden: (x0, y0, x1, y1)."""
        im = Image.open(HAR / "bilder" / f"{namn}.jpg").convert("RGB")
        if ruta:
            im = im.crop([round(v * s / 100) for v, s in zip(ruta, (im.width, im.height) * 2)])
        if im.width > bredd * PUNKTER:
            im = im.resize((round(bredd * PUNKTER), round(im.height * bredd * PUNKTER / im.width)), Image.LANCZOS)
        return f'<img class="foto" alt="" style="{ratio}" src="{jpeg(im, kvalitet)}">'

    def antal(self, lista: list[dict], vag: str) -> str:
        return "".join(f'<span class="antal">{self.ikon(a["good"])}{self.tal(vag + a["good"], a["count"])}</span>' for a in lista)

    # --- sidorna --------------------------------------------------------------------------------

    def omslag(self) -> str:
        k = self.bilder.lagg("omslag", omslag.fram, 148, 210, 90)
        return (f'<span class="bild {k}"></span><div class="rubrik"><span>HANDBOK</span><span>{self.d["year"]}</span></div>'
                f'<div class="under">{self.text(self.d["subtitle"])}</div>')

    def innehall(self) -> str:
        delar: list[tuple[str, list[tuple[str, int]]]] = []
        for i, s in enumerate(SIDOR):
            if s.titel and s.del_ >= 0:
                if not delar or delar[-1][0] != DELAR[s.del_]:
                    delar.append((DELAR[s.del_], []))
                delar[-1][1].append((s.titel(self) if callable(s.titel) else s.titel, i + 1))
        rader = "".join(f'<div class="del"><b>{d}</b><div>' + "".join(f'<a href="#s{n}">{self.text(t)}<i></i>{n}</a>' for t, n in sidor) + "</div></div>" for d, sidor in delar)
        return f'{self.rubrik("Innehåll")}<div class="innehall">{rader}</div><div class="kolofon">' + "".join(f"<p>{self.text(k)}</p>" for k in self.d["colophon"]) + "</div>"

    def bakgrund(self) -> str:
        return (self.kapitel("bakgrund") + f'<figure>{self.foto("snaret", "height:36mm", ruta=(0, 26, 100, 70))}<figcaption>Hallonsnåret, sett från tomtgränsen.</figcaption></figure>'
                f'<div style="margin-top:3mm">{self.stycken(self.kap["bakgrund"]["lines"])}</div>' + self.under("regler"))

    def fyra(self) -> str:
        bild = {"algot": lambda: klipp("t_gubben", "vila_axel", 0), "holger": lambda: klipp("s_gubben", "vila_axel", 0, spegel=True),
                "sixten": lambda: klipp("sixten_sitter", "vila", 0), "major": lambda: klipp("major", "sitta", 0, spegel=True)}
        return self.rubrik("De fyra") + '<div class="fyra">' + "".join(
            f'<div>{self.bild("person-" + p["id"], bild[p["id"]], 36, 34.5)}<div><h2>{self.text(p["title"])}</h2><div class="roll">{self.text(p["role"])}</div><p>{self.text(p["text"])}</p></div></div>'
            for p in self.d["people"]) + "</div>"

    def vinna(self) -> str:
        return (self.kapitel("vinna") + self.stycken(self.kap["vinna"]["lines"]) +
                f'<div class="sylten">{self.husbild("barplockarstugan", 30, 30, "width:30mm;height:30mm;background-position:center bottom")}{self.husbild("koket", 38, 34, "width:38mm;height:34mm;background-position:center bottom")}</div>')

    def skarmen(self) -> str:
        # Var delarna sitter, i hundradelar av bilden
        var = {"minikartan": (22.8, 18.5), "flikarna": (22.8, 30), "husen": (22.8, 62), "klockan": (28, 11), "raden": (47, 11), "boken": (54.8, 11), "snaret": (76, 5), "radgivaren": (88, 93)}
        punkter = "".join(f'<span class="punkt" style="left:{var[e["id"]][0]}%;top:{var[e["id"]][1]}%">{i + 1}</span>' for i, e in enumerate(self.d["screen"]))
        delar = "".join(f'<div><span class="punkt">{i + 1}</span><div><h2>{self.text(e["title"])}</h2><p>{self.text(e["text"])}</p></div></div>' for i, e in enumerate(self.d["screen"]))
        return self.rubrik("Skärmen", "Allt som behövs syns på en gång. Peka på en sak för att få veta vad den är.") + f'<div class="skarm">{self.foto("skarmen", "", 86)}{punkter}</div><div class="delar">{delar}</div>'

    def steg(self, fran: int, till: int, hojd: float) -> str:
        bild = {"skogshuggarkojan": ("skogshuggarkojan", None), "sagboden": ("sagboden", None), "stigen": ("stigen", None), "veden": ("veden", None), "maten": ("maten", (10, 2, 100, 82)),
                "lillstugan": ("lillstugan", (0, 12.5, 100, 52.6)), "handeln": ("lanthandeln", (0, 13.4, 100, 60.3)), "brodet": ("garden", (10, 10, 100, 100))}
        ut = []
        for i in range(fran, till):
            e = self.d["steps"][i]
            namn, ruta = bild[e["id"]]
            panel = {"lillstugan": ";width:50mm;margin-left:auto", "handeln": ";width:41.5mm;margin-left:auto"}.get(e["id"], "")
            ut.append(f'<div class="steg" style="--h:{hojd}mm">{self.foto(namn, "object-position:top" + panel, 86, 62, ruta)}'
                      f'<div><div class="nr">{i + 1}</div><h2>{self.text(e["title"])}</h2><p>{self.text(e["text"])}</p></div></div>')
        return "".join(ut)

    def steg1(self) -> str:
        return self.rubrik("De första tio minuterna", "Åtta steg, från första granen till bröd på bordet.") + self.steg(0, 4, 34.5)

    def steg2(self) -> str:
        return self.fortsatt("De första tio minuterna") + self.steg(4, 8, 36.6)

    def under(self, id_: str, spalter: bool = False) -> str:
        """Ett kort avsnitt längre ner på en sida som börjar med ett annat."""
        k = self.kap[id_]
        return (f'<div class="under"><h1>{self.text(k["title"])}</h1><p class="ingress">{self.text(k["lead"])}</p><div{" class=spalter" if spalter else ""}>{self.stycken(k["lines"])}</div></div>')

    def fortsatt(self, titel: str) -> str:
        return f'<div class="fortsatt">{self.text(titel)}</div>'

    def arbetet(self) -> str:
        return (self.kapitel("arbetet") + f'<div class="spalter">{self.stycken(self.kap["arbetet"]["lines"])}</div>'
                '<div style="position:absolute;left:12mm;right:12mm;bottom:14mm;display:flex;justify-content:space-between;align-items:flex-end">' +
                "".join(self.bild(f"bar-{f}-{v}", lambda f=f, b=b, v=v: klipp(f, "ga_bar", b, vara=v), 22, 26 if f[0] == "t" else 37, f"width:22mm;height:{26 if f[0] == 't' else 37}mm;background-position:center bottom")
                        for f, b, v in (("t_barare", 2, "sack"), ("t_barare_2", 5, "ved"), ("t_barare_3", 8, "brador"), ("s_barare", 2, "sack"), ("s_barare_3", 7, "timmer"))) + "</div>")

    def husen(self, i: int) -> str:
        g = self.d["house_groups"][i]
        hojd = (175 if i else 146) * ((len(g["items"]) + 1) // 2) / 4
        huvud = self.rubrik("Husen", "Kostnaden står under bilden. Raden under texten visar vad som går in, vad som kommer ut och hur lång tid det tar.") if i == 0 else ""
        return huvud + self.fortsatt(g["title"]) + f'<div class="husen" style="height:{hojd:.1f}mm">' + "".join(self.ett_hus(self.hus[h], i % 2) for h in g["items"]) + "</div>"

    def ett_hus(self, h: dict, udda: int) -> str:
        vag = f'buildings.{h["id"]}.'
        lager = MARKE.get(h["faction"], "")
        vem = [h["worker"]] if h["worker"] else []
        if h["beds"] > 1:
            vem.append(self.tal(f'sangar.{h["id"]}', h["beds"]) + " sängar")
        for g in h["gathers"]:
            namn, v = g.split("|")
            vem.append(f'{namn} inom {self.tal(v, self.d["numbers"][v])} rutor')
        vem = [f'<span style="white-space:nowrap">{v}</span>' for v in vem]
        kostar = (f'<div class="kostar">{self.antal(h["cost"], vag + "cost.")}</div>' if h["cost"] else "")
        tid = f'<div class="vem">{self.tal("byggtid." + h["id"], self.d["numbers"]["byggtid." + h["id"]])} sekunder</div>' if h["buildable"] else '<div class="vem">Står från början</div>'
        recept = []
        if not h["trade"]:
            for n, r in enumerate(h["recipes"]):
                v = f"{vag}recipes.{n}."
                recept.append(f'<span>{self.antal(r["in"], v + "in.")}{PIL if r["in"] else ""}{self.antal(r["out"], v + "out.")}{f"<span class=tid>{self.tal(v + 'seconds', r['seconds'])} s</span>" if r["seconds"] > 1 else ""}</span>')
        lager_bild = "storgarden" if (self.hus_nr(h) + udda) % 2 else "torpet"
        return (f'<div class="hus"><div>{self.husbild(h["id"], 21, 22.5, klass="stor", lager=lager_bild)}{kostar}{tid}</div>'
                f'<div><h2>{self.text(h["name"])}</h2><div class="vem">{lager}{", ".join(vem)}</div><p>{self.text(h["text"])}</p><p class="tips">{self.text(h["advice"])}</p></div>'
                f'{f"<div class=recept>{chr(10).join(recept)}</div>" if recept else ""}</div>')

    def hus_nr(self, h: dict) -> int:
        return next(g["items"].index(h["id"]) for g in self.d["house_groups"] if h["id"] in g["items"])

    # Kedjorna -----------------------------------------------------------------------------------

    def kedja(self, id_: str, rad: float = 15.2, bredd: float = 124) -> str:
        """En kedja ritad från vänster till höger. Raderna i sim/Handbook/Chain.cs är halva hus, så två rader är ett helt."""
        c = next(k for k in self.d["chains"] if k["id"] == id_)
        halv, sist, farg = 8.6, 11, "#a3341f"
        steg = min(46, (bredd - sist - halv) / max(1, c["layers"] - 1))
        vanster = (bredd - sist - halv - steg * (c["layers"] - 1)) / 2
        hus = [n["row"] for n in c["nodes"]]
        banor = [r for e in c["edges"] for r in e["rows"]]
        ovan, nedan = min(hus), max(hus)
        topp = 5 + (3.4 if any(r < ovan for r in banor) else 0)

        def x(lager): return vanster + halv + (c["layers"] - 1 - lager) * steg

        def y(r):
            """Ett streck som går ovanför eller under alla hus behöver ingen hel rad."""
            if r < ovan:
                return topp - 5 - 1.6 * (ovan - r)
            if r > nedan:
                return topp + (nedan - ovan) / 2 * rad + 10.6 + 1.6 * (r - nedan)
            return topp + (r - ovan) / 2 * rad

        hojd = max(y(nedan) + 10.4, max((y(r) for r in banor), default=0) + 1)
        noder, pilar = [], []
        for n in c["nodes"]:
            h, slut = self.hus[n["house"]], n["layer"] == 0
            if n["good"]:
                bilder = self.husbild(h["id"], 10, 10, "width:9.6mm;height:9.6mm;background-position:center bottom", lager=c["faction"]) + self.ikon(n["good"], 7.5, "width:6.6mm;height:6.6mm")
                antal = self.tal(f'buildings.{h["id"]}.recipes.{n["recipe"]}.out.{n["good"]}', n["count"]) + " " if n["count"] > 1 and not h["trade"] else ""
                namn = f'{h["name"]}<br><b>{antal}{self.vara[n["good"]]["name"].lower()}</b>'
            else:
                bilder = self.trupp(c["unit"], 21, 11, "width:20mm;height:10.5mm;background-position:center bottom")
                namn = f'<b>{self.enhetens_namn(self.enhet[c["unit"]])}</b>'
            noder.append(f'<div class="nod{" sist" if slut else ""}" style="left:{x(n["layer"]) - 11:.2f}mm;top:{y(n["row"]) - 5:.2f}mm"><div class="bilder">{bilder}</div>{namn}</div>')
        for e in c["edges"]:
            fran, till = c["nodes"][e["from"]], c["nodes"][e["to"]]
            punkter = [(x(fran["layer"]) + halv, y(fran["row"]))]
            for k, r in enumerate(e["rows"]):
                lager = fran["layer"] - k - 1
                punkter += [(x(lager) - halv, y(r)), (x(lager) + halv, y(r))]
            in_ = sorted((k for k in c["edges"] if k["to"] == e["to"]), key=lambda k: y(k["rows"][-1] if k["rows"] else c["nodes"][k["from"]]["row"]))
            dy = (in_.index(e) - (len(in_) - 1) / 2) * min(2.4, 8.4 / len(in_))
            punkter.append((x(till["layer"]) - (sist if till["layer"] == 0 and c["unit"] else halv) - .4, y(till["row"]) + dy))
            v = f"M{punkter[0][0]:.2f} {punkter[0][1]:.2f}"
            for (ax, ay), (bx, by) in zip(punkter, punkter[1:]):
                m = (ax + bx) / 2
                v += f"C{m:.2f} {ay:.2f} {m:.2f} {by:.2f} {bx:.2f} {by:.2f}"
            bx, by = punkter[-1]
            marke = f'data-kedja="{fran["house"]}.{e["good"]}&gt;{self.kedjans_mal(c, till)}:{e["count"]}"'
            siffra = f'<text x="{bx - 2.9:.2f}" y="{by + .9:.2f}">{e["count"]}</text>' if e["count"] > 1 else ""
            pilar.append(f'<g {marke}><path d="{v}"/><path d="M{bx - 1.4:.2f} {by - 1:.2f}L{bx:.2f} {by:.2f}L{bx - 1.4:.2f} {by + 1:.2f}"/>{siffra}</g>')
        return (f'<div class="kedja"><h2>{self.text(c["title"])}</h2><p>{self.text(c["text"])}</p><div class="ritning" style="width:{bredd}mm;height:{hojd:.1f}mm">'
                f'<svg viewBox="0 0 {bredd} {hojd:.1f}" style="width:{bredd}mm;height:{hojd:.1f}mm">{"".join(pilar)}</svg>{"".join(noder)}</div></div>')

    def kedjans_mal(self, c: dict, nod: dict) -> str:
        return f'{nod["house"]}.{nod["good"]}' if nod["good"] else f'enhet.{c["unit"]}'

    def kedjor(self, *namn: str) -> str:
        titel = "Från råvara till färdig vara"
        huvud = self.fortsatt(titel) if namn != KEDJOR[0] else self.rubrik(titel, "En pil är något som blir buret. Står det en siffra vid pilen går det åt så många varje gång.")
        return huvud + '<div class="kedjor">' + "".join(self.kedja(n) for n in namn) + "</div>"

    def varorna(self) -> str:
        def en(g): return f'<div class="vara">{self.ikon(g["id"])}<div><b>{self.text(g["name"])}</b> {MARKE.get(g["faction"], "")}{self.text(g["text"])}</div></div>'
        ut = []
        for g in self.d["good_groups"]:
            forst, *rest = [en(self.vara[v]) for v in g["items"]]
            ut.append(f'<div class="grupp"><div style="break-inside:avoid"><h2>{self.text(g["title"])}</h2>{forst}</div>{"".join(rest)}</div>')
        return self.rubrik("Varorna") + f'<div class="varor" style="margin-top:3.5mm">{"".join(ut)}</div>'

    def folket(self) -> str:
        def bild(p):
            def hamta():
                ror, b, vara = ARBETE.get(p["id"], (None, 0, None))
                from people import folk
                namn = [f"{l}_{p['id']}" for l in "ts" if f"{l}_{p['id']}" in folk.RIGG.figurer]
                ims = [klipp(n, ror, b, vara=vara) for n in namn]
                ut = Image.new("RGBA", (sum(i.width for i in ims) + 12 * (len(ims) - 1), max(i.height for i in ims)))
                x = 0
                for i in ims:
                    ut.alpha_composite(i, (x, ut.height - i.height))
                    x += i.width + 12
                return ut
            return self.bild("yrke-" + p["id"], hamta, 13.4, 12.6)
        def plats(p):
            if not p["house"]: return {"rekryt": "Logen"}.get(p["id"], "Överallt")
            hus = self.hus[p["house"]]
            return hus["name"] + (" " + MARKE.get(hus["faction"], "")).rstrip()
        k = self.kap["folket"]
        return (self.kapitel("folket") + f'<div class="spalter" style="font-size:8.8pt;line-height:11pt">{self.stycken(k["lines"])}</div><div class="yrken">' +
                "".join(f'<div class="yrke">{bild(p)}<div><b lang="sv">{p["name"]}</b><span lang="sv">{plats(p)}</span></div></div>' for p in self.d["folk"]) + "</div>")

    def maten(self) -> str:
        egen = {"fart": "Går fortare", "speed": "Går fortare", "attack": "Slår hårdare", "work": "Arbetar fortare"}
        rader = "".join(f'<tr><td><div class="med-bild">{self.ikon(f["good"])}{self.vara[f["good"]]["name"]}</div></td><td class="tal">{self.tal("food." + f["good"] + ".mood", f["mood"])}</td>'
                        f'<td style="padding-left:6mm">{egen.get(f["bonus"], "")}</td></tr>' for f in self.d["food"])
        return (self.kapitel("maten") + f'<div style="display:grid;grid-template-columns:1fr 1fr;column-gap:7mm"><div>{self.stycken(self.kap["maten"]["lines"])}</div>'
                f'<div><table><tr><th>På bordet</th><th class="tal">Humör</th><th style="padding-left:6mm">Dessutom</th></tr>{rader}</table></div></div>'
                f'<figure style="margin-top:5mm">{self.foto("maten", "height:43mm", ruta=(0, 6, 100, 67))}<figcaption>Kafferepet, dukat.</figcaption></figure>')

    def kaffet(self) -> str:
        rader, nr = [], {}
        h = next(h for h in self.d["houses"] if h["trade"])
        for r in h["recipes"]:
            ut = r["out"][0]["good"]
            n = nr[ut] = nr.get(ut, -1) + 1
            hos = MARKE.get(r["side"], "")
            rader.append(f'<tr><td><div class="med-bild">{self.ikon(ut)}{self.vara[ut]["name"]}</div></td><td><div class="med-bild" style="gap:.6mm">{self.antal(r["in"], f"trade.{ut}.pay.{n}.")}<span style="font-weight:500">{self.vara[r["in"][0]["good"]]["name"].lower()}</span></div></td><td class="tal">{hos}</td></tr>')
        return (self.kapitel("kaffet") + f'<div style="display:grid;grid-template-columns:1fr 1fr;column-gap:7mm"><div>{self.stycken(self.kap["kaffet"]["lines"])}</div><div><table><tr><th>Du får</th><th>Du betalar</th><th></th></tr>{"".join(rader)}</table></div></div>'
                '<div style="position:absolute;left:12mm;right:12mm;bottom:14mm;display:flex;justify-content:space-between;align-items:flex-end">' +
                self.husbild("lanthandeln", 46, 58, "width:46mm;height:56mm;background-position:center bottom") +
                self.bild("handlaren", lambda: klipp("t_handlare", "bjud", 0), 22, 30, "width:22mm;height:28mm;background-position:center bottom", "Handlaren") +
                self.husbild("mjolkpallen", 26, 30, "width:26mm;height:30mm;background-position:center bottom") + self.husbild("rosteriet", 20, 38, "width:20mm;height:36mm;background-position:center bottom") + "</div>")

    def trupp(self, id_: str, bredd: float, hojd: float, stil: str = "") -> str:
        if id_ in UPPSTALLNING:
            return self.bild("trupp-" + id_, lambda: rad_av(UPPSTALLNING[id_]), bredd, hojd, stil, self.enhet[id_]["name"])
        return self.husbild(id_, bredd, hojd, stil)

    def enhetens_namn(self, u: dict) -> str:
        """Namnen på båda gårdarna, på var sin rad: samma enhet är Krattkompaniet på Torpet och Räfsbrigaden på Storgården."""
        return "<br>".join(self.text(n["name"]) for n in u["names"])

    def en_trupp(self, u: dict) -> str:
        v = f'units.{u["id"]}.'
        # Det som bara den ena gården har står under en rubrik som säger det.
        namn = "".join(f'<span>{self.text(x["name"])}{MARKE.get(x["faction"], "").strip() if len(u["names"]) > 1 else ""}</span>' for x in u["names"])
        n = self.d["numbers"]
        def varde(namn, nyckel, om_noll="–"):
            tal = n.get(v + nyckel)
            return f'<div>{namn}<dd>{self.tal(v + nyckel, tal) if tal is not None and (tal or om_noll is None) else om_noll}</dd></div>'
        if u["fixed"]:
            dl = varde("Anfall", "attack") + varde("Når", "range", "2" if False else "nära")
        else:
            dl = varde("Anfall", "attack") + varde("Försvar", "defence", None) + varde("Humör", "mood") + varde("Fart", "speed") + varde("Når", "range", "nära")
            if n.get(v + "storm"):
                dl += f'<div>Storm<dd>+{self.tal(v + "storm", n[v + "storm"])}</dd></div>'
        gear = self.antal(u["gear"], v + "gear.")
        folk = f'{self.tal(v + "recruits", u["recruits"])} {"rekryter" if u["recruits"] > 1 else "rekryt"}' if u["recruits"] else ""
        blir = f'var, {self.tal(v + "squad", u["squad"])} åt gången' if u["squad"] > 1 else ""
        kostar = f'<div class="kostar">{gear}<span>{folk}{blir}</span></div>' if gear or folk else '<div class="kostar">Går inte att beställa</div>' if u["hero"] or u["gang"] else '<div class="kostar">Byggs som ett hus</div>'
        return (f'<div class="trupp">{self.trupp(u["id"], 58, 21)}<h2>{namn}</h2><p>{self.text(u["text"])}</p><dl>{dl}</dl>'
                f'<p>{self.text(u["strong"])} <i>{self.text(u["weak"])}</i></p>{kostar}</div>')

    def armen(self, gard: str) -> list[dict]:
        """Enheterna som bara går ut på den gården, eller med "" de som båda har."""
        return [self.enhet[i] for i in next(g for g in self.d["army"] if g["faction"] == gard)["items"]]

    def ensam(self, gard: str) -> str:
        """Det bara den ena gården har, under en rubrik."""
        titel = next(g for g in self.d["army"] if g["faction"] == gard)["title"]
        return f'<h2 class="ensam {gard[0]}">{titel}</h2><div class="trupper tatt">' + "".join(self.en_trupp(u) for u in self.armen(gard)) + "</div>"

    def armen1(self) -> str:
        return self.kapitel("armen") + f'<div class="spalter" style="font-size:8.7pt;line-height:10.8pt;margin-bottom:3mm">{self.stycken(self.kap["armen"]["lines"])}</div><div class="trupper" style="--h:66mm">' + "".join(self.en_trupp(u) for u in self.armen("")[:4]) + "</div>"

    def armen2(self) -> str:
        return self.fortsatt(self.kap["armen"]["title"]) + '<div class="trupper tatt">' + "".join(self.en_trupp(u) for u in self.armen("")[4:] if not u["gang"]) + "</div>" + self.ensam("torpet")

    def armen3(self) -> str:
        """Storgårdens egna, och under dem Sixten och Major."""
        delar, nu = {"": []}, ""
        for r in self.kap["spejarna"]["lines"]:
            if r.startswith("# "):
                nu = r[2:]
                delar[nu] = []
            else:
                delar[nu].append(r)
        sixten = self.bild("sixten-gar", lambda: klipp("sixten", "ga", 2), 20, 13, "right:23mm;width:18mm;height:13mm", "Sixten")
        major = self.bild("major-springer", lambda: klipp("major", "spring", 2, spegel=True), 22, 13, "right:0;width:21mm;height:13mm", "Major")
        def spejare(namn): return f'<div><h2>{namn}</h2>{self.stycken(delar.pop(namn))}</div>'
        forst, tva = self.stycken(delar.pop("")), spejare("Sixten") + spejare("Major")
        rest = "".join(self.stycken(v) for v in delar.values())
        return (self.fortsatt(self.kap["armen"]["title"]) + self.ensam("storgarden").replace("tatt", "tatt lagre") +
                f'<div class="sist">{sixten}{major}{self.kapitel("spejarna")}{forst}<div class="spejare">{tva}</div>{rest}</div>')

    def slagen(self) -> str:
        # Gänget möter mest det andra gänget, och en rad till får inte plats
        fotfolk = [u for u in self.d["units"] if not u["gang"]]
        kol = [u for u in fotfolk if not u["fixed"]]
        def huvud(u, stil=""):
            if u["id"] not in UPPSTALLNING:
                return self.husbild(u["id"], 6.6, 8.2, stil)
            figur = u["names"][0]["figure"]
            return self.bild("huvud-" + u["id"], lambda: klipp(figur, _hall(figur), 0), 6.6, 8.2, stil, u["name"])
        n = self.d["numbers"]
        def ruta(a, b):
            v = f'slag.{a["id"]}.{b["id"]}'
            klass = "fa" if n[v] <= 6 else "manga" if n[v] >= 25 else ""
            return f'<td class="{klass}">{self.tal(v, n[v])}</td>'
        tabell = ('<table class="slag"><thead><tr><th></th>' + "".join(f"<th>{huvud(u)}</th>" for u in kol) + "</tr></thead><tbody>" +
                  "".join(f'<tr><th><div class="med-bild">{huvud(u, "width:5.6mm;height:5mm")}<span>{self.enhetens_namn(u)}</span></div></th>' + ("".join(ruta(u, b) for b in kol) if u["attack"] else f'<td colspan="{len(kol)}">Slåss inte</td>') + "</tr>" for u in fotfolk) + "</tbody></table>")
        k = self.kap["forsvaret"]
        return (self.rubrik("Vad som slår vad", "Så många slag eller träffar tar det innan den i kolumnen ger upp. Från sidan eller bakifrån räcker hälften.") + tabell +
                f'<h1 style="font-size:17.6pt;line-height:17pt;margin-top:4mm">{self.text(k["title"])}</h1><p class="ingress" style="font-size:10.35pt;margin-bottom:2mm">{self.text(k["lead"])}</p>'
                f'<div class="spalter" style="font-size:8.8pt;line-height:11pt">{self.stycken(k["lines"])}</div>')

    def striden(self) -> str:
        return (self.kapitel("striden") + f'<div class="spalter" style="font-size:9pt;line-height:11.2pt">{self.stycken(self.kap["striden"]["lines"])}</div>'
                f'<figure style="margin-top:3mm">{self.foto("strid", "height:19mm", ruta=(0, 30, 100, 64))}<figcaption>Fläskkavalleriet stormar. Krattkompaniet står kvar.</figcaption></figure>')

    def lagren(self) -> str:
        """En spalt per gård: vad som skiljer den från den andra, en bild, och vilka som går ut i dess armé (berättelserna i units.json)."""
        rader = self.kap["lagren"]["lines"]
        delar = [i for i, r in enumerate(rader) if r.startswith("# ")] + [len(rader)]
        def folk_(lager):
            for u in self.d["units"]:
                for n in u["names"]:
                    if n["faction"] == lager and n["story"]:
                        figur = self.bild("vem-" + n["figure"], lambda f=n["figure"]: klipp(f, _hall(f), 0), 10, 10, "", n["name"])
                        yield f'<div>{figur}<p><b>{self.text(n["name"])}.</b> {self.text(n["story"])}</p></div>'
        def gard(lager, a, b):
            return (f'<div>{self.stycken(rader[a:b])}{self.foto(lager, "height:8mm", ruta=(8, 26, 84, 47))}<div class="uppbad">{"".join(folk_(lager))}</div></div>')
        return self.kapitel("lagren") + f'<div class="gardar">{gard("torpet", *delar[:2])}{gard("storgarden", *delar[1:3])}</div>'

    def platserna1(self) -> str:
        """Hur man tar en plats, och gubbens kamrater, som bara är med när platserna är det. Vad platserna ger står på sidan bredvid."""
        rader = self.kap["platserna"]["lines"]
        rader = rader[:rader.index("# Det platserna ger")]
        kamrater = next(u for u in self.d["units"] if u["gang"])
        om_dem = [r for r in rader if kamrater["names"][0]["name"] in r]
        return (self.kapitel("platserna") + f'<figure>{self.foto("platsen_dansbanan", "height:42mm", 86, ruta=(0, 25, 100, 77))}<figcaption>Algot hissar vimpeln vid Dansbanan.</figcaption></figure>'
                f'<div style="margin:4mm 0">{self.stycken([r for r in rader if r not in om_dem])}</div>'
                f'<div class="trupper tatt">{self.en_trupp(kamrater)}<div class="trupp"><h2>Gubbens kamrater</h2>{self.stycken(om_dem)}</div></div>')

    def platserna2(self) -> str:
        """En rad med bild för varje plats som ger något, och sist jakttornet."""
        rader = self.kap["platserna"]["lines"]
        ger, tornet = rader.index("# Det platserna ger"), rader.index("# Jakttornet")
        ut, bild = [], {"Kvarndammen": "platsen_kvarndammen", "Hållplatsen": "platsen_hallplatsen", "Dansbanan": "platsen_dansbanan"}
        for r in rader[ger + 1:tornet]:
            if not r.startswith("- "):
                ut.append(f"<p>{self.text(r)}</p>")
                continue
            namn, resten = r[2:].split(" ", 1)
            ut.append(f'<div class="plats">{self.foto(bild[namn], "", 86, 52, (4, 0, 100, 100) if namn == "Dansbanan" else None)}<p><b>{namn}</b> {self.text(resten)}</p></div>')
        return (self.fortsatt(self.kap["platserna"]["title"]) + f'<h2>{rader[ger][2:]}</h2>' + "".join(ut) +
                f'<h2 style="margin-top:5mm">{rader[tornet][2:]}</h2><div class="plats tornet">{self.foto("platsen_jakttornet", "", 86, 52)}<div>{self.stycken(rader[tornet + 1:])}</div></div>')

    def gubbarna(self) -> str:
        """Det var och en kan i en spalt under sin bild, och det de har i fickan under båda."""
        delar, nu = {"": []}, ""
        for r in self.kap["gubbarna"]["lines"]:
            if r.startswith("# "):
                nu = r[2:]
                delar[nu] = []
            else:
                delar[nu].append(r)
        def gubbe(namn, figur, spegel):
            bild = self.bild("person-" + namn.lower(), lambda: klipp(figur, "vila_axel", 0, spegel=spegel), 36, 34.5, "", namn)
            rader = delar.pop(f"Det {namn} kan", [])
            return f'<div>{bild}<h2>Det {namn} kan</h2>{self.stycken(rader)}</div>' if rader else f"<div>{bild}<h2>{namn}</h2></div>"
        forst = self.stycken(delar.pop(""))
        gubbar = gubbe("Algot", "t_gubben", False) + gubbe("Holger", "s_gubben", True)
        return self.kapitel("gubbarna") + f'<div class="gubbarna">{forst}<div class="gubbar">{gubbar}</div>' + "".join(f"<h2>{t}</h2>{self.stycken(r)}" for t, r in delar.items()) + "</div>"

    def karta(self, m: dict, bredd: float) -> str:
        """Kartan med sin text bredvid, och en bokstav där varje plats ligger."""
        k = self.bilder.lagg("karta-" + m["id"], lambda: kartor.rita(m["rows"], m["starts"], round(bredd * PUNKTER), m.get("thicket"), m.get("heights")), bredd, 90, 90)
        platser = "".join(f'<span class="punkt" style="left:{100 * (p["x"] + .5) / m["width"]:.1f}%;top:{100 * (p["y"] + .5) / m["height"]:.1f}%">{p["place"][0].upper()}</span>' for p in m.get("places", []))
        return (f'<div class="karta" style="grid-template-columns:{bredd}mm 1fr"><div class="skarm"><span class="bild {k}" role="img" aria-label="{m["name"]}" style="width:{bredd}mm;height:{bredd * m["height"] / m["width"]:.1f}mm"></span>{platser}</div>'
                f'<div><h2>{self.text(m["name"])}</h2><div class="matt">{len(m["starts"])} gårdar, {m["width"]} × {m["height"]} rutor</div><p>{self.text(m["about"])}</p></div></div>')

    def kartor(self) -> tuple[list[dict], list[dict]]:
        """De breda kartorna på den vänstra sidan och de fyrkantiga på den högra. Slagfälten har egna sidor."""
        ordning = sorted((k for k in self.d["maps"] if "armies" not in k), key=lambda k: k["height"] / k["width"])
        return [k for k in ordning if k["height"] < k["width"]], [k for k in ordning if k["height"] >= k["width"]]

    def kartorna1(self) -> str:
        platser = " Bokstäverna är platserna: K är Kvarndammen, H Hållplatsen, D Dansbanan och J Jakttornet." if any(m.get("places") for m in self.d["maps"]) else ""
        return self.kapitel("kartorna") + self.stycken(self.kap["kartorna"]["lines"]) + "".join(self.karta(k, 60) for k in self.kartor()[0]) + f"<figcaption>Husen är gårdarna, och ringen är hallonsnåret.{platser}</figcaption>"

    def kartorna2(self) -> str:
        """De sista kartorna."""
        return self.fortsatt(self.kap["kartorna"]["title"]) + "".join(self.karta(k, 78) for k in self.kartor()[1])

    def slagfaltet1(self) -> str:
        """De två kartorna med arméerna uppställda, och hur det går till att vinna."""
        rader = self.kap["slagfaltet"]["lines"]
        def falt(m, bredd):
            k = self.bilder.lagg("karta-" + m["id"], lambda: kartor.rita(m["rows"], m["starts"], round(bredd * PUNKTER), None, m.get("heights"), m["armies"]), bredd, 90, 90)
            return (f'<div class="karta"><div><span class="bild {k}" role="img" aria-label="{m["name"]}" style="width:{bredd}mm;height:{bredd * m["height"] / m["width"]:.1f}mm"></span></div>'
                    f'<div><h2 style="margin-top:1mm">{self.text(m["name"])}</h2><div class="matt">{len(m["starts"])} arméer, {m["width"]} × {m["height"]} rutor</div><p>{self.text(m["about"])}</p></div></div>')
        tva, fyra = sorted((m for m in self.d["maps"] if "armies" in m), key=lambda m: len(m["starts"]))
        return (self.kapitel("slagfaltet") + f'<div style="display:grid;grid-template-columns:72mm 45mm;column-gap:7mm;align-items:start">{falt(tva, 72)}{falt(fyra, 45)}</div>'
                f'<div style="margin-top:3mm">{self.stycken(rader[:rader.index("# Skotten och maten")])}</div>')

    def slagfaltet2(self) -> str:
        """Det som är annorlunda utan en gård, och vilka som står i arméerna."""
        rader = self.kap["slagfaltet"]["lines"]
        faltet = [m for m in self.d["maps"] if "muster" in m]
        antal = {(m["id"], t["faction"], t["unit"]): t["count"] for m in faltet for t in m["muster"]}
        lager = [(m, g) for m in faltet for g in ("torpet", "storgarden")]
        trupper = [u for u in self.d["units"] if any((m["id"], g, u["id"]) in antal for m, g in lager)]
        huvud = "".join(f'<th colspan="2" style="text-align:right">{self.text(m["name"])}</th>' for m in faltet)
        under = "".join(f'<th style="text-align:right">{"Torpet" if g == "torpet" else "Storgården"}</th>' for _, g in lager)
        def rad(u):
            return "".join(f'<td class="tal">{antal.get((m["id"], g, u["id"]), "–")}</td>' for m, g in lager)
        namn = lambda u: "Algot och Holger" if u["id"] == "gubben" else " och ".join(dict.fromkeys(n["name"] for n in u["names"] if n["name"])) or u["name"]
        rader_ = "".join(f'<tr><td style="font-weight:700">{self.text(namn(u))}</td>{rad(u)}</tr>' for u in trupper)
        return (self.fortsatt(self.kap["slagfaltet"]["title"]) + f'<figure>{self.foto("slagfaltet_strid", "height:50mm")}</figure>'
                f'<div style="margin-top:3mm">{self.stycken(rader[rader.index("# Skotten och maten"):])}</div>'
                f'<h2 style="margin-top:4mm">Arméerna från början</h2><table class="smal tat"><tr><th></th>{huvud}</tr><tr><th></th>{under}</tr>{rader_}</table>')

    def sikten(self) -> str:
        return (self.kapitel("sikten") + f'<figure>{self.foto("sikten", "height:78mm")}<figcaption>Det som ingen av de egna ser ligger i skugga.</figcaption></figure>'
                f'<div class="storre" style="margin-top:5mm">{self.stycken(self.kap["sikten"]["lines"])}</div>')

    def kampanjen(self) -> str:
        rader = "".join(f'<tr><td class="tal" style="color:var(--rott);font-weight:700;padding-right:4mm">{m["number"]}</td><td style="font-weight:700">{self.text(m["name"])}</td><td class="tal">{m["date"].removesuffix(" 1958")}</td></tr>' for m in self.d["missions"])
        return (self.kapitel("kampanjen") + f'<div class="storre">{self.stycken(self.kap["kampanjen"]["lines"])}</div><table class="smal" style="margin-top:3mm">{rader}</table>'
                f'<figure style="margin-top:5mm">{self.foto("kampanjen", "height:66mm")}</figure>')

    def tillsammans(self) -> str:
        return self.kapitel("tillsammans") + self.stycken(self.kap["tillsammans"]["lines"])

    def raden(self) -> str:
        katt = self.bild("person-sixten", lambda: klipp("sixten_sitter", "vila", 0), 36, 34.5, "position:absolute;right:14mm;top:13.1mm;width:27mm;height:26mm;background-position:right bottom", "Sixten")
        return self.rubrik("Tio råd från Sixten") + katt + '<div class="rad">' + "".join(
            f'<div><span class="nr">{i + 1}</span><div><h2>{self.text(r["title"])}</h2><p>{self.text(r["text"])}</p></div></div>' for i, r in enumerate(self.d["advice"])) + "</div>"

    def fingrarna(self) -> tuple[list[str], list[str]]:
        """Avsnittet om plattan i två delar, en för var sida: att titta och bygga, och att ge order."""
        rader = self.kap["platta"]["lines"]
        vid = rader.index("# Ge order")
        return rader[:vid], rader[vid:]

    def platta1(self) -> str:
        return (self.kapitel("platta") + f'<figure>{self.foto("plattan", "height:74mm", 86)}<figcaption>En vedbod ställs ut på en platta.</figcaption></figure>'
                f'<div style="margin-top:4mm">{self.stycken(self.fingrarna()[0])}</div>')

    def platta2(self) -> str:
        return (self.fortsatt(self.kap["platta"]["title"]) + f'<figure>{self.foto("plattan_armen", "height:65mm;object-position:bottom", 86)}<figcaption>Krattkompaniet är valt, och orderna ligger vid högra tummen.</figcaption></figure>'
                f'<div style="margin-top:4mm">{self.stycken(self.fingrarna()[1])}</div>')

    def telefonen(self) -> str:
        # Var delarna sitter, i hundradelar av bilden, i samma ordning som avsnittets rubriker
        var = [(14.6, 9), (14.6, 26), (44, 15.5), (84, 8), (91, 96)]
        delar = []
        for rad in self.kap["telefonen"]["lines"]:
            if rad.startswith("# "):
                delar.append((rad[2:], []))
            else:
                delar[-1][1].append(rad)
        assert len(delar) == len(var), "Telefonens sida har fler eller färre delar än punkterna i bilden"
        punkter = "".join(f'<span class="punkt" style="left:{x}%;top:{y}%">{i + 1}</span>' for i, (x, y) in enumerate(var))
        text = "".join(f'<div><span class="punkt">{i + 1}</span><div><h2>{self.text(t)}</h2>{self.stycken(r)}</div></div>' for i, (t, r) in enumerate(delar))
        return (self.kapitel("telefonen") + f'<div class="skarm">{self.foto("telefonen", "", 86)}{punkter}</div><div class="delar">{text}'
                f'<figure style="display:block">{self.foto("telefonen_ladan", "", 86, 62)}<figcaption>Lådan med byggfliken, utdragen.</figcaption></figure></div>')

    def tabellen(self, grupper: str, bara=lambda titel: True) -> str:
        return "".join(
            f'<h2 style="color:var(--rott);font-size:12.1pt;margin:3.6mm 0 1mm">{g["title"]}</h2>' + "".join(f'<div class="tangent"><b>{html.escape(l["key"])}</b><span>{self.text(l["text"])}</span></div>' for l in g["lines"]) for g in self.d[grupper] if bara(g["title"]))

    def greppen(self) -> str:
        return self.rubrik("Med fingrarna", "Det viktigaste på en sida, för platta och telefon.") + self.i_spalter("greppen", "gestures", GREPP)

    def tangenterna(self) -> str:
        return self.rubrik("Tangenter och klick", "Lägg häftet med den här sidan uppåt bredvid tangentbordet.") + self.i_spalter("tangenterna", "keys", SPALTER)

    def i_spalter(self, klass: str, grupper: str, spalter) -> str:
        """Tabellerna under varandra och de sista i två spalter, annars ryms inte alla på bladet."""
        return (f'<div class="{klass}">{self.tabellen(grupper, lambda t: not any(t in s for s in spalter))}<div class="bredvid">'
                + "".join(f'<div>{self.tabellen(grupper, lambda t, s=s: t in s)}</div>' for s in spalter) + "</div></div>")

    # --- ihopsättningen -------------------------------------------------------------------------

    def html(self) -> str:
        sidor = []
        for i, s in enumerate(SIDOR):
            nr = i + 1
            sida = "hoger" if nr % 2 else "vanster"
            ram = "" if s.klass else f'<div class="nummer">{nr}</div><div class="fot">Hallonkriget {self.d["year"]}</div>' + (f'<div class="flik" style="--del:{s.del_}">{DELAR[s.del_]}</div>' if s.del_ >= 0 else "")
            sidor.append(f'<section class="sida {sida} {s.klass}" id="s{nr}">{s.rita(self)}{ram}</section>')
        typ = "".join(f"@font-face{{font-family:'{n}';font-weight:{v};font-style:{st};src:url(data:font/woff2;base64,{base64.b64encode((HAR / 'typsnitt' / f).read_bytes()).decode()}) format('woff2')}}\n"
                      for n, v, st, f in TYPSNITT)
        return (f'<!DOCTYPE html>\n<html lang="sv">\n<head>\n<meta charset="utf-8">\n<meta name="viewport" content="width=device-width">\n<meta name="stampel" content="{self.stampel}">\n'
                f'<title>{html.escape(self.d["title"])}: handbok</title>\n<style>\n{typ}{(HAR / "stil.css").read_text(encoding="utf-8")}\n{self.bilder.css()}\n</style>\n</head>\n<body>\n' + "\n".join(sidor) + "\n</body>\n</html>\n")


TYPSNITT = [("Alegreya", 400, "normal", "alegreya-latin-400-normal.woff2"), ("Alegreya", 400, "italic", "alegreya-latin-400-italic.woff2"), ("Alegreya", 700, "normal", "alegreya-latin-700-normal.woff2"),
            ("Alegreya", 800, "normal", "alegreya-latin-800-normal.woff2"), ("Alegreya Sans", 500, "normal", "alegreya-sans-latin-500-normal.woff2"), ("Alegreya Sans", 700, "normal", "alegreya-sans-latin-700-normal.woff2"),
            ("Alegreya Sans", 800, "normal", "alegreya-sans-latin-800-normal.woff2"), ("Courier Prime", 400, "normal", "courier-prime-latin-400-normal.woff2"), ("Caveat", 500, "normal", "caveat-latin-500-normal.woff2")]

KEDJOR = [("brodet", "kaffet", "korven"), ("mjolkkaffet", "pannkakorna", "sylten"), ("verktyget", "honsen", "pojkarna"), ("gardet", "kavalleriet")]

DELAR = ["Kriget", "Börja", "Husen", "Kedjorna", "Folket", "Armén", "Gårdarna", "Råden"]


class Sida:
    def __init__(self, rita, titel=None, del_: int = -1, klass: str = "") -> None:
        self.rita, self.titel, self.del_, self.klass = rita, titel, del_, klass


def _kap(id_):
    return lambda h: h.kap[id_]["title"]


def _grupp(i):
    return lambda h: h.d["house_groups"][i]["title"]


# Tangenternas tabeller i två spalter, längst ner på baksidan.
SPALTER = (("Kartan", "Tiden"), ("Arbetet",))
GREPP = (("Panelen",), ("På telefonen",))

SIDOR = [
    Sida(Hafte.omslag, klass="omslag"),
    Sida(Hafte.innehall),
    Sida(Hafte.bakgrund, "Vad som har hänt, och krigets regler", 0),
    Sida(Hafte.fyra, "De fyra", 0),
    Sida(Hafte.vinna, _kap("vinna"), 0),
    Sida(Hafte.arbetet, _kap("arbetet"), 1),
    Sida(Hafte.skarmen, "Skärmen", 1),
    Sida(Hafte.steg1, "De första tio minuterna", 1),
    Sida(Hafte.steg2, None, 1),
    *[Sida(lambda h, i=i: h.husen(i), _grupp(i), 2) for i in range(5)],
    *[Sida(lambda h, k=k: h.kedjor(*k), "Från råvara till färdig vara" if k == KEDJOR[0] else None, 3) for k in KEDJOR],
    Sida(Hafte.varorna, "Varorna", 3),
    Sida(Hafte.folket, _kap("folket"), 4),
    Sida(Hafte.maten, _kap("maten"), 4),
    Sida(Hafte.kaffet, _kap("kaffet"), 4),
    Sida(Hafte.armen1, _kap("armen"), 5),
    Sida(Hafte.armen2, None, 5),
    Sida(Hafte.armen3, _kap("spejarna"), 5),
    Sida(Hafte.slagen, "Vad som slår vad, och försvaret", 5),
    Sida(Hafte.striden, _kap("striden"), 5),
    Sida(Hafte.platserna1, _kap("platserna"), 5),
    Sida(Hafte.platserna2, None, 5),
    Sida(Hafte.gubbarna, _kap("gubbarna"), 5),
    Sida(Hafte.lagren, _kap("lagren"), 6),
    Sida(Hafte.kartorna1, _kap("kartorna"), 6),
    Sida(Hafte.kartorna2, None, 6),
    Sida(Hafte.slagfaltet1, _kap("slagfaltet"), 6),
    Sida(Hafte.slagfaltet2, None, 6),
    Sida(Hafte.sikten, _kap("sikten"), 6),
    Sida(Hafte.kampanjen, "Kampanjen, och att spela tillsammans", 6),
    Sida(Hafte.tillsammans, None, 6),
    Sida(Hafte.raden, "Tio råd från Sixten", 7),
    Sida(Hafte.platta1, _kap("platta"), 7),
    Sida(Hafte.platta2, None, 7),
    # Innehållet har plats för en rad till: de fyra sidorna står som en.
    Sida(Hafte.telefonen, None, 7),
    Sida(Hafte.greppen, None, 7),
    Sida(Hafte.tangenterna, "Tangenter och klick", 7, "baksida"),
]


def _hall(figur: str) -> str:
    from people import folk
    f = folk.riggen(figur).figurer.get(figur)
    return "vila_" + f.hall if f else "vila"


def _mur(id_: str, rutor: int = 3) -> Image.Image:
    """En bit mur ur terrängens ark, för murarna har ingen egen husbild. En ruta är en mitt med en arm åt var granne."""
    import json
    arket = json.loads((SPEL / "terrain" / "terrang.json").read_text(encoding="utf-8"))["ark_murar"]
    im = Image.open(SPEL / "terrain" / "ark_murar@2x.png").convert("RGBA")
    skala = im.width / arket["size"][0]
    slag = {"gardsgard": "mur"}.get(id_, id_)
    ruta = round(128 * skala)
    from terrain import murar
    ut = Image.new("RGBA", (ruta * (rutor - 1) + round(murar.W * skala), round(murar.H * skala)))
    for i in range(rutor):
        for del_ in ("v", "o", "mitt"):
            if (del_ == "v" and i == 0) or (del_ == "o" and i == rutor - 1):
                continue
            bit = arket["sprites"][f"{slag}_{del_}_hel_{i % 2}"]
            (x, y, b, h), fot = bit["rect"], bit["foot"]
            ut.alpha_composite(im.crop([round(v * skala) for v in (x, y, x + b, y + h)]), (i * ruta + round((murar.CX - fot[0]) * skala), round((murar.CY - fot[1]) * skala)))
    return ut.crop(ut.getchannel("A").point(lambda a: 255 if a > 40 else 0).getbbox())
