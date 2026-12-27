"""Spelar in filmen om spelet: tagningarna, skyltarna, klippningen, musiken. Ett kommando gör allt.

    python tools/trailer.py                          huvudfilmen och den korta, 1920×1080, till bygge/film/
    python tools/trailer.py huvudfilm --staende      bara den ena, 1080×1920 för mobilen
    python tools/trailer.py --utkast                 1280×720 och högst 25 MB
    python tools/trailer.py --behall                 tagningar som inte har ändrats spelas inte in igen (bra när bara klippningen ändras)
    python tools/trailer.py --prov slaget rasten     spelar in de tagningarna och lägger tolv bilder ur var och en på ett ark
    python tools/trailer.py --prov slaget --glest    samma ark på en femtedel av tiden, med sex bildrutor i sekunden (för den som ställer in kameran)
    python tools/trailer.py --lista                  tagningarna, och vad var och en väntar på
    python tools/trailer.py --stillbilder            sparar också en bild ur varje klipp som är märkt "stillbild"
    python tools/trailer.py kort --spelet            den korta som den spelas i spelet, till game/film/journalfilmen.ogv
    python tools/trailer.py --granska                lägger också den färdiga filmen på ark, en bild var halv sekund

$GODOT är Godot 4.4 .NET. Kräver: pip install imageio-ffmpeg numpy scipy resvg-py pillow (och xvfb på en Linux utan skärm).

Filmerna står i tools/film/*.json och tagningarna i tools/film/tagningar/*.json; hur de skrivs står i docs/trailer/README.md.
Klippens längd räknas i musikens taktslag, så varje klipp sitter på ett slag. Byts en låt räcker det att ändra dess takt i
tools/film/musik.json.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import math
import os
import re
import shutil
import subprocess
import sys
import wave
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

import imageio_ffmpeg
import numpy as np

ROT = Path(__file__).resolve().parent.parent
GAME, FILM, UT = ROT / "game", ROT / "tools" / "film", ROT / "bygge" / "film"
SPELET = GAME / "film" / "journalfilmen.ogv"
SPELETS_BILD = 4        # Theoras kvalitet, 0 till 10. Under 4 blir gräset rutigt, och 5 kostar fem MB till
sys.path.insert(0, str(ROT / "art"))

FFMPEG = imageio_ffmpeg.get_ffmpeg_exe()
FPS = 30
HZ = 48000
FORSPRANG = 15          # bildrutor innan klockan startar, så att marken hinner ritas. De klipps bort.
STAENDE_ZOOM = 1.5      # så mycket närmare är kameran i den stående filmen, om tagningen inte säger annat
NIVA = -15.0            # LUFS, ungefär vad webben räknar med
TAK = -1.5              # dB. Ingen topp i den färdiga filen är högre, så att det inte sprakar i en telefon
TYST = -50.0            # dB. En tagning som låter svagare än så har troligen blivit tyst av misstag
FORE, EFTER = 0.3, 0.6  # sekunder som en tagnings ljud hörs före och efter ett hårt klipp, så att yxan inte kapas med bilden
STEG = 3.0              # dB. Ändras styrkan mer än så över en skarv hörs det som ett hopp


def las(fil: Path) -> dict:
    return json.loads(fil.read_text(encoding="utf-8"))


def kor(kommando: list, **kw) -> subprocess.CompletedProcess:
    return subprocess.run([str(k) for k in kommando], capture_output=True, text=True, encoding="utf-8", errors="replace", **kw)


def ffmpeg(*args) -> str:
    svar = kor([FFMPEG, "-hide_banner", "-y", *args])
    if svar.returncode:
        sys.exit("ffmpeg misslyckades:\n" + svar.stderr[-3000:])
    return svar.stderr


# ---- Tagningarna ----


def tagning(namn: str, andring: dict | None = None) -> dict:
    t = las(FILM / "tagningar" / f"{namn}.json") | (andring or {})
    t["namn"] = namn
    return t


def forsprang(fps: int) -> int:
    """I ett glest prov är varje bildruta fem gånger så lång, och då räcker det med färre."""
    return max(5, FORSPRANG * fps // FPS)


def argument(t: dict, staende: bool, fps: int = FPS) -> list[str]:
    """Tagningen som argument till spelet. Vad de betyder står i game/Scenes/Filmning.cs och Gard.cs."""
    kamera = t["kamera"]
    egen = t.get("staende", {})
    if staende and "kamera" in egen:
        kamera, zoom = egen["kamera"], 1
    else:
        zoom = egen.get("zoom", STAENDE_ZOOM) if staende else 1
    bana = (["jamn"] if kamera.get("jamn") else []) + [f"{s:g}:{x:g},{y:g},{z * zoom:g}" for s, x, y, z in kamera["bana"]]
    delar = {"film": t.get("granssnitt", ""), "utan-gomt": "", "ljudfro": 58, "ljudlista": "", "forsprang": forsprang(fps), "bana": ";".join(bana), **t.get("match", {})}
    for nyckel in ("motiv", "sida", "drojsmal", "tempo", "klick"):
        if nyckel in t:
            delar[nyckel] = t[nyckel]
    if t.get("folja"):
        delar["folja"] = ""
    if t.get("hopp"):
        delar["hopp"] = ";".join(f"{s:.3f}:{till}" for s, till in t["hopp"])
    return [f"--{k}" + (f"={v}" if v != "" and v is not True else "") for k, v in delar.items()]


def spelet(storlek: tuple[int, int], *args) -> subprocess.CompletedProcess:
    """Kör spelet i ett fönster av den storleken, utan att synas på en dator utan skärm."""
    w, h = storlek
    kommando = [os.environ["GODOT"], "--path", GAME, "--rendering-driver", "opengl3", "--audio-driver", "Dummy", "--resolution", f"{w}x{h}", *args]
    if sys.platform == "linux" and not os.environ.get("DISPLAY"):
        kommando = ["xvfb-run", "-a", "-s", f"-screen 0 {max(w, 1920)}x{max(h, 1920)}x24", *kommando]
    # En egen användarmapp, så att ingens sparfiler och inställningar rörs eller påverkar filmen.
    hem = UT / "anvandare"
    hem.mkdir(exist_ok=True)
    return kor(kommando, env=os.environ | {"APPDATA": str(hem), "XDG_DATA_HOME": str(hem), "XDG_CONFIG_HOME": str(hem)})


def stillbild(t: dict, staende: bool) -> Path:
    """Bilden som kameran åker över: en fil i repot, eller en sida ur spelet i dubbel storlek (argumenten till spelet), på höjden om filmen är det."""
    if isinstance(t["bild"], str):
        return ROT / t["bild"]
    fil = UT / "tagningar" / f"{t['namn']}_sida{'_staende' if staende else ''}.png"
    svar = spelet((2160, 3840) if staende else (2560, 1440), "--", *[f"--{k}={v}" for k, v in t["bild"].items()], "--vanta=60", f"--skarmbild={fil}")
    if svar.returncode or not fil.exists():
        sys.exit(f"Kunde inte ta bilden till {t['namn']}:\n{(svar.stdout + svar.stderr)[-1500:]}")
    return fil


def aka_over(bild: Path, t: dict, storlek: tuple[int, int], rutor: int, ut: Path) -> None:
    """
    En åkning över en stillbild. Banan är sekund, x, y, zoom: platsen är hundradelar av bilden från mitten, och vid zoom 1
    fyller bilden precis rutan. Skalas med bråkdelar av bildpunkter, annars darrar en långsam åkning.
    """
    from PIL import Image
    w, h = storlek
    kamera = t.get("staende", {}).get("kamera", t["kamera"]) if h > w else t["kamera"]
    bana = np.array(kamera["bana"], dtype=float)
    kalla = Image.open(bild).convert("RGB")
    b, hojd = kalla.size
    tack = min(b / w, hojd / h)
    pipa = subprocess.Popen([FFMPEG, "-v", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{w}x{h}", "-r", str(FPS), "-i", "-",
                             "-c:v", "mjpeg", "-q:v", "2", str(ut)], stdin=subprocess.PIPE)
    for n in range(rutor):
        s = max(0, n - FORSPRANG) / FPS
        i = int(np.clip(np.searchsorted(bana[:, 0], s, "right") - 1, 0, max(0, len(bana) - 2)))
        j = min(i + 1, len(bana) - 1)
        d = float(np.clip((s - bana[i, 0]) / max(bana[j, 0] - bana[i, 0], 1e-6), 0, 1))
        if not kamera.get("jamn"):
            d = d * d * (3 - 2 * d)
        x, y = bana[i, 1:3] + (bana[j, 1:3] - bana[i, 1:3]) * d
        zoom = bana[i, 3] * (bana[j, 3] / bana[i, 3]) ** d
        bw, bh = w * tack / zoom, h * tack / zoom
        x0 = float(np.clip(b * (0.5 + x / 100) - bw / 2, 0, b - bw))
        y0 = float(np.clip(hojd * (0.5 + y / 100) - bh / 2, 0, hojd - bh))
        pipa.stdin.write(kalla.resize((w, h), Image.LANCZOS, box=(x0, y0, x0 + bw, y0 + bh)).tobytes())
    pipa.stdin.close()
    if pipa.wait():
        sys.exit(f"Kunde inte skriva {ut}")


def spela_in(t: dict, storlek: tuple[int, int], sekunder: float, behall: bool, fps: int = FPS) -> Path:
    """Godot spelar matchen och skriver varje bildruta, hur lång tid den än tar att rita."""
    w, h = storlek
    rutor = forsprang(fps) + math.ceil(sekunder * fps) + 2
    args = argument(t, h > w, fps)
    scen = ["res://Scenes/Stridsprov.tscn"] if t.get("scen") == "strid" else []
    marke = hashlib.sha256(json.dumps([args, scen, w, h, rutor, t.get("bild"), *([fps] if fps != FPS else [])]).encode()).hexdigest()[:10]
    mapp = UT / "tagningar"
    mapp.mkdir(parents=True, exist_ok=True)
    fil = mapp / f"{t['namn']}_{w}x{h}_{marke}.avi"
    # En stillbild ur spelet tas alltid om: den ändras när boken eller tidningen gör det, och det syns inte på tagningen
    if behall and fil.exists() and "bild" not in t:
        return fil
    for gammal in mapp.glob(f"{t['namn']}_{w}x{h}_*"):
        gammal.unlink()
    halv = fil.with_suffix(".halv.avi")
    if "bild" in t:
        aka_over(stillbild(t, h > w), t, storlek, rutor, halv)
        halv.replace(fil)
        print(f"  {t['namn']}: klar", flush=True)
        return fil
    svar = spelet(storlek, "--fixed-fps", fps, "--write-movie", halv, "--quit-after", rutor, *scen, "--", *args)
    logg = svar.stdout + svar.stderr
    fil.with_suffix(".txt").write_text(logg, encoding="utf-8")
    fel = re.search(r"Filmning: motivet .* finns inte|Unhandled exception.*|ERROR: .*Exception.*", logg)
    if svar.returncode or fel or not halv.exists():
        sys.exit(f"Tagningen {t['namn']} gick inte att spela in: {fel[0] if fel else f'se loggen bredvid, {fil.stem}.txt'}")
    halv.replace(fil)
    print(f"  {t['namn']}: " + "; ".join(re.findall(r"Filmning: (.*)", logg)[:1] or ["klar"]), flush=True)
    return fil


# ---- Tiden ----


class Tid:
    """Filmens taktslag i sekunder, och styckena musik som ger dem."""

    def __init__(self, film: dict):
        latar = las(FILM / "musik.json")
        self.slag, self.stycken = [0.0], []
        for del_ in film["musik"]:
            borjan = self.slag[-1]
            if "tyst" in del_:
                antal, langd = del_["slag"], del_["tyst"] / del_["slag"]
            else:
                lat = latar[del_["lat"]]
                antal, langd = del_["takter"] * lat["slag_per_takt"], 60 / lat["slag_per_minut"]
                # Upptakten: slagen före den första takten, som tonas in medan bilden före ännu syns. En slinga har sitt slut före sin början.
                fore, efter = del_.get("fore", 0) * langd, del_.get("efter", 0) * langd
                fran = del_["fran_takt"] * lat["slag_per_takt"] * langd
                varv = lat.get("slinga", 0) * lat["slag_per_takt"] * langd
                bit = {"fil": ROT / lat["fil"], "vid": borjan - fore, "fran": fran - fore, "langd": fore + antal * langd + efter,
                       "in": del_.get("ton_in", fore), "ut": del_.get("ton_ut", efter), "slut": del_.get("slut", "mjukt"), "niva": del_.get("niva", 1.0)}
                if bit["fran"] < 0:
                    if not varv:
                        sys.exit(f"{del_['lat']} är ingen slinga, så den har ingen upptakt före första takten")
                    self.stycken.append(bit | {"fran": varv - fore, "langd": fore, "ut": 0, "slut": "tvart"})
                    bit |= {"vid": borjan, "fran": 0.0, "langd": antal * langd + efter, "in": 0}
                if varv and efter and fran + antal * langd > varv - 0.01:
                    # Slingan är slut, och det sista anslaget är det första i nästa varv.
                    self.stycken.append(bit | {"vid": borjan + antal * langd, "fran": 0.0, "langd": efter, "in": 0, "slut": "tvart"})
                    bit |= {"langd": bit["langd"] - efter, "ut": 0, "slut": "tvart"}
                self.stycken.append(bit)
            self.slag += [borjan + langd * (i + 1) for i in range(antal)]
        self.slut = self.slag[-1] + film.get("efterklang", 0)

    def __call__(self, slag: float) -> float:
        """Sekunden för ett slag, också mitt emellan två."""
        if slag >= len(self.slag) - 1:
            return self.slut if slag == math.inf else self.slag[-1] + (slag - len(self.slag) + 1) * (self.slag[-1] - self.slag[-2])
        i = int(slag)
        return self.slag[i] + (self.slag[i + 1] - self.slag[i]) * (slag - i)


def klipplista(film: dict, tid: Tid) -> list[dict]:
    """Klippen med sina tider: från vilken bildruta till vilken, och tagningen de tas ur."""
    klipp, slag = [], 0
    for k in film["klipp"]:
        fran, till = tid(slag), tid(slag + k["slag"])
        slag += k["slag"]
        if slag == len(tid.slag) - 1:
            till = tid.slut
        ny = {**k, "fran": round(fran * FPS), "till": round(till * FPS), "forsta_slag": slag - k["slag"]}
        if "tagning" in k:
            andring = dict(k.get("med", {}))
            if "hus_varje" in k:
                # Ett eller flera hus till på varje slag (eller vartannat), räknat från klippets början.
                n = np.arange(k.get("forsta_huset", k["hus_varje"]), k["slag"] - 0.01, k["hus_varje"])
                andring["hopp"] = [[round(tid(ny["forsta_slag"] + float(s)) - fran, 3), f"+{k.get('hus_per_gang', 1)}"] for s in n]
            ny["t"] = tagning(k["tagning"], andring)
        klipp.append(ny)
    if slag != len(tid.slag) - 1:
        sys.exit(f"Klippen är {slag} slag och musiken {len(tid.slag) - 1}. De ska vara lika många.")
    return klipp


# ---- Skyltarna ----


def skylt(slag: str, storlek: tuple[int, int], **ord_) -> tuple[Path, tuple[int, int]]:
    """Ritar skylten, eller tar den som redan är ritad."""
    from film import skyltar
    kalla = Path(skyltar.__file__).read_bytes()
    marke = hashlib.sha256(kalla + json.dumps([slag, storlek, ord_], ensure_ascii=False).encode()).hexdigest()[:12]
    fil = UT / "skyltar" / f"{slag}_{marke}.png"
    fil.parent.mkdir(parents=True, exist_ok=True)
    if not fil.exists():
        if slag == "remsa":
            bild, plats = skyltar.remsa(ord_["text"], storlek, fro=len(ord_["text"]), blek=ord_["blek"], uppe=ord_["uppe"])
        elif slag == "namn":
            bild, plats = skyltar.namn(storlek)
        else:
            bild, plats = skyltar.journal(ord_["rubrik"], ord_["under"], storlek)
        bild.save(fil)
        fil.with_suffix(".json").write_text(json.dumps(plats))
    return fil, tuple(json.loads(fil.with_suffix(".json").read_text()))


def texter(film: dict, klipp: list[dict], tid: Tid, storlek: tuple[int, int]) -> list[dict]:
    """Allt som läggs ovanpå bilden, med tid och plats."""
    ut = []
    for k in klipp:
        for t in k.get("texter", []):
            fran, sist = tid(k["forsta_slag"] + t.get("fran", 0.5)), t.get("till", k["slag"] - 0.25)
            till = tid.slut + 1 if sist == "slut" else tid(k["forsta_slag"] + sist)
            if "namn" in t:
                fil, plats = skylt("namn", storlek)
            else:
                blek = t.get("blek", "").replace("{adress}", film.get("adress", ""))
                # En radbrytning i texten är gjord för den liggande bilden. På höjden bryts raden där den tar slut.
                text = t["text"].replace("\n", " ") if storlek[1] > storlek[0] else t["text"]
                fil, plats = skylt("remsa", storlek, text=text, blek=blek, uppe=t.get("uppe", False))
                tecken = len((t["text"] + blek).replace("\n", ""))
                if till - fran < tecken / 17:
                    print(f"  Obs: \"{t['text']}\" syns i {till - fran:.1f} s, det är kort för {tecken} tecken")
            for namn in (u for u in ut if u["namn"] and "namn" not in t and u["fran"] < till and fran < u["till"]):
                if (over := skymmer(fil, plats, namn["fil"], namn["plats"])) > 0.02 * storlek[1]:
                    print(f"  Obs: \"{t['text']}\" täcker {over} punkter av spelets namn. Korta den till en rad")
            ut.append({"fil": fil, "plats": plats, "fran": fran, "till": till, "namn": "namn" in t})
    return ut


def skymmer(fil: Path, plats: tuple[int, int], under: Path, dar: tuple[int, int]) -> int:
    """Så många punkter på höjden som den ena skylten ligger över den andra."""
    from PIL import Image
    (_, a0, _, a1), (_, b0, _, b1) = Image.open(fil).getbbox(), Image.open(under).getbbox()
    return min(a1 + plats[1], b1 + dar[1]) - max(a0 + plats[1], b0 + dar[1])


# ---- Klippningen ----


def bilden(klipp: list[dict], skyltar_: list[dict], tid: Tid, storlek: tuple[int, int], ut: Path, hogst: float | None) -> list:
    w, h = storlek
    inn, graf = [], []
    for i, k in enumerate(klipp):
        mjukt = klipp[i + 1].get("in", 0) if i + 1 < len(klipp) else 0
        k["svans"] = round(mjukt * FPS)
        langd = k["till"] - k["fran"] + k["svans"]
        if "journal" in k:
            fil, _ = skylt("journal", storlek, **k["journal"])
            inn += ["-loop", 1, "-framerate", FPS, "-t", f"{langd / FPS + 1:.3f}", "-i", fil]
            # En gammal projektor: bilden sitter inte riktigt still.
            kedja = f"[{i}:v]scale={w + 16}:{h + 16},crop={w}:{h}:'8+1.6*sin(n*1.7)':'8+2.4*sin(n*2.3)',trim=end_frame={langd}"
        else:
            start = FORSPRANG + round(k.get("ur", 0) * FPS)
            inn += ["-i", k["fil"]]
            kedja = f"[{i}:v]trim=start_frame={start}:end_frame={start + langd},scale={w}:{h}"
        kedja += ",setpts=PTS-STARTPTS"
        if "svartvit" in k:
            # Journalfilm tills färgen kommer: svartvitt med korn, och sedan toning till färg mellan två slag.
            a, b = (tid(k["forsta_slag"] + s) - k["fran"] / FPS for s in k["svartvit"])
            grad = f"clip((t-{a:.3f})/{max(b - a, .01):.3f},0,1)"
            kedja += f",hue=s='{grad}',noise=alls=16:allf=t:enable='lt(t,{(a + b) / 2:.3f})'"
        graf.append(kedja + f",fps={FPS},settb=1/{FPS},format=yuv420p,setsar=1[k{i}]")
    fore = "k0"
    for i in range(1, len(klipp)):
        d = klipp[i - 1]["svans"]
        if d:
            graf.append(f"[{fore}][k{i}]xfade=transition=fade:duration={d / FPS:.4f}:offset={klipp[i]['fran'] / FPS:.4f},fps={FPS},settb=1/{FPS}[s{i}]")
        else:
            graf.append(f"[{fore}][k{i}]concat=n=2:v=1:a=0,fps={FPS},settb=1/{FPS}[s{i}]")
        fore = f"s{i}"
    for j, s in enumerate(skyltar_):
        n = len(klipp) + j
        langd = s["till"] - s["fran"]
        inn += ["-loop", 1, "-framerate", FPS, "-t", f"{langd:.3f}", "-i", s["fil"]]
        graf.append(f"[{n}:v]format=rgba,fade=in:st=0:d=0.2:alpha=1,fade=out:st={langd - 0.2:.3f}:d=0.2:alpha=1,setpts=PTS-STARTPTS+{s['fran']:.4f}/TB[t{j}]")
        graf.append(f"[{fore}][t{j}]overlay={s['plats'][0]}:{s['plats'][1]}:eof_action=pass[o{j}]")
        fore = f"o{j}"
    graf.append(f"[{fore}]fade=in:st=0:d=0.35,fade=out:st={tid.slut - 0.9:.3f}:d=0.9,format=yuv420p[ut]")
    kvalitet = ["-crf", 18]
    if hogst:
        # Högst så många MB, med lite marginal för ljudet och filens egna uppgifter.
        kbit = int(hogst * 8000 / tid.slut * 0.94 - 192)
        kvalitet = ["-crf", 22, "-maxrate", f"{kbit}k", "-bufsize", f"{kbit * 3}k"]
    return [*inn, "-filter_complex", ";".join(graf), "-map", "[ut]", "-r", FPS, "-c:v", "libx264", "-preset", "slow", "-profile:v", "high", *kvalitet]


def ljudet(film: dict, klipp: list[dict], tid: Tid, ut: Path) -> np.ndarray:
    """Musiken på sina slag, gårdens ljud ur varje tagning, och de ljud som manuset lägger till, lika starkt som annat på nätet."""
    antal = round(tid.slut * HZ)
    musik, gard = np.zeros((antal, 2)), np.zeros((antal, 2))

    def lagg(spar, bit, vid, niva):
        a = round(vid * HZ)
        b = min(antal, a + len(bit))
        if b > a >= 0:
            spar[a:b] += bit[: b - a] * niva

    for s in tid.stycken:
        sista = s["vid"] + s["langd"] > tid.slag[-1] - 0.01
        svans = {"tvart": 0.03, "mjukt": 0.25}[s["slut"]] if not sista else tid.slut - tid.slag[-1]
        bit = las_ljud(s["fil"], s["fran"], s["langd"] + svans)
        lagg(musik, tona(bit, max(s["in"], 0.004), max(s["ut"], svans)), s["vid"], s["niva"])
    for i, k in enumerate(klipp):
        if "journal" in k or "bild" in k["t"]:
            continue
        # Ljudet börjar strax före bilden och slutar strax efter: det är bilden som klipps, inte gården.
        fore, efter = ljudets_kanter(k)
        inn, uttoning = fore + k.get("in", 0) + 0.05, efter + 0.05
        bit = las_ljud(k["fil"], FORSPRANG / FPS + k.get("ur", 0) - fore, fore + (k["till"] - k["fran"]) / FPS + efter)
        k["hors"] = styrka(bit) if k["t"].get("ljud", 1.0) else None
        lagg(gard, tona(bit, inn, uttoning), k["fran"] / FPS - fore, k["t"].get("ljud", 1.0) * k.get("ljud", 1.0))
    for e in film.get("ljud", []):
        bit = las_ljud(ROT / "game" / "Audio" / e["fil"], e.get("ur", 0), e.get("langd", 30))
        lagg(gard, tona(bit, e.get("ton_in", 0.002), e.get("ton_ut", 0.2)), tid(e["slag"]), e.get("niva", 1.0))
    blandat = musik * film.get("musikniva", 0.8) + gard * film.get("gardsniva", 0.9)
    skriv_ljud(ut, blandat)
    # Lika starkt som annat på nätet, utan att pressa ihop det som ska vara tyst.
    matt = ffmpeg("-i", ut, "-af", "ebur128=framelog=quiet", "-f", "null", "-")
    starkt = float(re.findall(r"I:\s+(-?[\d.]+) LUFS", matt)[-1])
    lyft = 10 ** ((NIVA - starkt) / 20)
    print(f"  ljudet: {starkt:.1f} LUFS, justerat till {NIVA:.0f}")
    # Som det blir i filmen: gården och de tillagda ljuden mot musiken under samma klipp.
    print("  gården mot musiken i dB, klipp för klipp: " + ", ".join(
        f"{k.get('tagning', 'journalen')} {styrka(gard[a:b] * film.get('gardsniva', 0.9) * lyft):.0f}/{styrka(musik[a:b] * film.get('musikniva', 0.8) * lyft):.0f}"
        for k in klipp for a, b in [(round(k["fran"] / FPS * HZ), round(k["till"] / FPS * HZ))]))
    for k in klipp:
        if k.get("hors") is not None and k["hors"] < TYST:
            print(f"  Obs: {k['tagning']} är nästan tyst. Låter det som det ska?")
    # Skarvarna: styrkan en och en halv sekund före och efter varje byte av bild.
    for fore, k in zip(klipp, klipp[1:]):
        t = round(k["fran"] / FPS * HZ)
        steg = styrka(blandat[t:t + 3 * HZ // 2]) - styrka(blandat[max(0, t - 3 * HZ // 2):t])
        if abs(steg) > STEG:
            print(f"  Obs: ljudet hoppar {steg:+.1f} dB vid {k['fran'] / FPS:.1f} s, mellan {fore.get('tagning', 'journalen')} och {k['tagning']}")
    return blandat * lyft


def ljudets_kanter(k: dict) -> tuple[float, float]:
    """Så många sekunder som klippets ljud hörs före och efter bilden. En mjuk övergång har redan sitt eget överlapp efter klippet."""
    fore = min(k.get("ljud_fore", FORE), FORSPRANG / FPS + k.get("ur", 0), k["fran"] / FPS)
    return fore, k.get("ljud_efter", EFTER) + k["svans"] / FPS


def begransa(x: np.ndarray, tak: float) -> np.ndarray:
    """Sänker bara de korta topparna som går över taket (dB), mjukt inom fem tusendelar åt vart håll."""
    from scipy.ndimage import minimum_filter1d, uniform_filter1d
    from scipy.signal import resample_poly
    # Toppen ligger ofta mellan två värden, så den räknas i fyra gånger så täta.
    topp = np.abs(resample_poly(x, 4, 1, axis=0)).max(1).reshape(-1, 4).max(1)
    ner = np.minimum(1, 10 ** (tak / 20) / np.maximum(topp, 1e-9))
    bredd = 2 * round(0.005 * HZ) + 1
    return x * uniform_filter1d(minimum_filter1d(ner, bredd), bredd)[:, None]


def packa_ljudet(x: np.ndarray, wav: Path) -> Path:
    """Ljudet som det ligger i filmen. Packningen gör topparna högre, så taket mäts på den packade filen och sänks tills det håller."""
    fil, tak = wav.with_suffix(".m4a"), TAK
    for _ in range(6):
        skriv_ljud(wav, begransa(x, tak))
        ffmpeg("-i", wav, "-c:a", "aac", "-b:a", "192k", fil)
        topp = float(re.findall(r"Peak:\s+(-?[\d.]+) dBFS", ffmpeg("-i", fil, "-af", "ebur128=peak=true:framelog=quiet", "-f", "null", "-"))[-1])
        if topp <= TAK:
            break
        tak -= topp - TAK + 0.2
    print(f"  högsta toppen: {topp:.1f} dB")
    return fil


def styrka(bit: np.ndarray) -> float:
    """Ljudets styrka i dB, medelvärdet över hela biten."""
    return 20 * math.log10(max(float(np.sqrt((bit ** 2).mean())) if len(bit) else 0, 1e-6))


def las_ljud(fil: Path, fran: float, langd: float) -> np.ndarray:
    svar = subprocess.run([FFMPEG, "-v", "error", "-i", str(fil), "-vn", "-af", f"aresample={HZ},atrim=start={fran:.5f}:duration={langd:.5f}",
                           "-ac", "2", "-f", "f32le", "-"], capture_output=True)
    if svar.returncode:
        sys.exit(f"Kunde inte läsa ljudet i {fil}: {svar.stderr.decode()[-500:]}")
    return np.frombuffer(svar.stdout, dtype=np.float32).reshape(-1, 2).astype(np.float64)


def tona(bit: np.ndarray, inn: float, ut: float) -> np.ndarray:
    bit = bit.copy()
    a, b = min(len(bit), round(inn * HZ)), min(len(bit), round(ut * HZ))
    if a:
        bit[:a] *= np.linspace(0, 1, a)[:, None]
    if b:
        bit[-b:] *= (np.cos(np.linspace(0, math.pi, b)) * 0.5 + 0.5)[:, None]
    return bit


def skriv_ljud(fil: Path, x: np.ndarray) -> None:
    with wave.open(str(fil), "wb") as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(HZ)
        w.writeframes((np.clip(x, -1, 1) * 32767).astype("<i2").tobytes())


# ---- Hela filmen ----


def spela_in_alla(klipp: list[dict], storlek: tuple[int, int], behall: bool, samtidigt: int) -> None:
    """Varje tagning en gång, så lång som det längsta klippet ur den. Klipp med olika hopp är olika tagningar."""
    behov: dict[str, dict] = {}
    for i, k in enumerate(klipp):
        if "t" not in k:
            continue
        svans = (klipp[i + 1].get("in", 0) if i + 1 < len(klipp) else 0) + k.get("ljud_efter", EFTER)
        sekunder = k.get("ur", 0) + (k["till"] - k["fran"]) / FPS + svans + 0.2
        b = behov.setdefault(json.dumps(k["t"], sort_keys=True), {"t": k["t"], "sekunder": 0.0, "klipp": []})
        b["sekunder"] = max(b["sekunder"], math.ceil(sekunder * 2) / 2)
        b["klipp"].append(k)
    print(f"Spelar in {len(behov)} tagningar i {storlek[0]}×{storlek[1]}, {samtidigt} åt gången:", flush=True)
    # Två olika versioner av samma tagning får inte städa bort varandra.
    namn: dict[str, int] = {}
    for b in behov.values():
        n = namn[b["t"]["namn"]] = namn.get(b["t"]["namn"], 0) + 1
        if n > 1:
            b["t"] = b["t"] | {"namn": f"{b['t']['namn']}-{n}"}
    with ThreadPoolExecutor(samtidigt) as folk:
        for b, fil in zip(behov.values(), folk.map(lambda b: spela_in(b["t"], storlek, b["sekunder"], behall), behov.values())):
            for k in b["klipp"]:
                k["fil"] = fil


def gor_film(namn: str, storlek: tuple[int, int], a: argparse.Namespace) -> Path:
    film = las(FILM / f"{namn}.json")
    if a.adress:
        film["adress"] = a.adress
    if a.spelet:
        # Den som ser filmen i spelet har redan hämtat det.
        film["adress"] = ""
    tid = Tid(film)
    klipp = klipplista(film, tid)
    print(f"{film['titel']}: {tid.slut:.1f} sekunder, {len(klipp)} klipp", flush=True)
    spela_in_alla(klipp, storlek, a.behall, a.samtidigt)
    skyltar_ = texter(film, klipp, tid, storlek)
    ut = UT / f"{film['fil']}{'_staende' if storlek[1] > storlek[0] else ''}{'_spelet' if a.spelet else ''}.mp4"
    ljud = UT / f"{ut.stem}.wav"
    video = bilden(klipp, skyltar_, tid, storlek, ut, a.hogst)
    ljud = packa_ljudet(ljudet(film, klipp, tid, ljud), ljud)
    n = sum(1 for x in video if x == "-i")
    delar = video.index("-filter_complex")
    ffmpeg(*video[:delar], "-i", ljud, *video[delar:], "-map", f"{n}:a", "-c:a", "copy", "-movflags", "+faststart", ut)
    print(f"Klar: {ut} ({ut.stat().st_size / 1e6:.1f} MB)", flush=True)
    if a.stillbilder:
        for k in klipp:
            if "stillbild" in k:
                bild = UT / f"{ut.stem}_{k['stillbild']}.jpg"
                mitt = (k["fran"] + (k["till"] - k["fran"]) * k.get("stillbild_vid", 0.6)) / FPS
                ffmpeg("-ss", f"{mitt:.3f}", "-i", ut, "-frames:v", 1, "-q:v", 3, bild)
                print(f"  {bild.name}")
    if a.granska:
        granska(ut)
    if a.spelet:
        till_spelet(ut)
    return ut


def till_spelet(fil: Path) -> None:
    """Filmen i det enda format Godot spelar utan tillägg. Den strömmas ur paketet, så storleken är det enda den kostar (game/Ui/JournalFilm.cs)."""
    SPELET.parent.mkdir(exist_ok=True)
    ffmpeg("-i", fil, "-vf", "scale=1280:-2:flags=lanczos", "-map_metadata", -1, "-c:v", "libtheora", "-q:v", SPELETS_BILD, "-g", 120, "-c:a", "libvorbis", "-q:a", 4, SPELET)
    print(f"I spelet: {SPELET} ({SPELET.stat().st_size / 1e6:.1f} MB)", flush=True)


def granska(fil: Path) -> None:
    """Den färdiga filmen på ark, en bild var halv sekund med sekunden i hörnet, för den som ska titta igenom den."""
    from PIL import Image, ImageDraw
    mapp = UT / "granskning"
    mapp.mkdir(exist_ok=True)
    for gammal in mapp.glob(f"{fil.stem}_*.jpg"):
        gammal.unlink()
    ffmpeg("-i", fil, "-vf", "fps=2,scale=480:-2" if "staende" not in fil.stem else "fps=2,scale=270:-2", "-q:v", 3, mapp / f"{fil.stem}_%04d.jpg")
    bilder = sorted(mapp.glob(f"{fil.stem}_*.jpg"))
    b, h = Image.open(bilder[0]).size
    bredd, rader = (4, 6) if b > h else (8, 3)
    for n in range(0, len(bilder), bredd * rader):
        ark_ = Image.new("RGB", (b * bredd, h * rader))
        for i, f in enumerate(bilder[n:n + bredd * rader]):
            ruta = Image.open(f)
            ImageDraw.Draw(ruta).text((5, 3), f"{(n + i) / 2:.1f}", fill="white", stroke_width=2, stroke_fill="black")
            ark_.paste(ruta, (i % bredd * b, i // bredd * h))
        ark_.save(mapp / f"ark_{fil.stem}_{n // (bredd * rader) + 1:02d}.jpg", quality=88)
    for f in bilder:
        f.unlink()
    print(f"  arken ligger i {mapp}")


def ark(namn: str, storlek: tuple[int, int], a: argparse.Namespace) -> None:
    """Tolv bilder ur en tagning, för den som ställer in kameran."""
    t = tagning(namn)
    sekunder = a.sekunder or max(6, t["kamera"]["bana"][-1][0])
    fps = 6 if a.glest and "bild" not in t else FPS
    fil = spela_in(t, storlek, sekunder, a.behall, fps)
    ut = UT / f"prov_{namn}{'_staende' if storlek[1] > storlek[0] else ''}.jpg"
    per = max(1, int(sekunder * fps / 12))
    bred = 640 if storlek[0] > storlek[1] else 320
    ffmpeg("-i", fil, "-vf", f"trim=start_frame={forsprang(fps)},setpts=PTS-STARTPTS,select='not(mod(n,{per}))',scale={bred}:-2,tile={'4x3' if bred > 400 else '6x2'}", "-frames:v", 1, "-q:v", 3, ut)
    print(ut)


def main() -> None:
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("filmer", nargs="*", help="huvudfilm och kort (annars båda), eller med --prov tagningarnas namn")
    p.add_argument("--staende", action="store_true")
    p.add_argument("--utkast", action="store_true")
    p.add_argument("--storlek", help="till exempel 1600x900")
    p.add_argument("--hogst", type=float, help="filens storlek i MB, som mest")
    p.add_argument("--adress", help="var spelet hämtas, på slutskylten (annars det som står i filmens fil)")
    p.add_argument("--spelet", action="store_true", help="filmen utan adress, och en gång till i spelets format")
    p.add_argument("--behall", action="store_true")
    p.add_argument("--utan-bygge", action="store_true", help="spelet är redan byggt och bilderna importerade")
    p.add_argument("--samtidigt", type=int, default=max(1, (os.cpu_count() or 2) // 2))
    p.add_argument("--stillbilder", action="store_true")
    p.add_argument("--granska", action="store_true")
    p.add_argument("--prov", action="store_true")
    p.add_argument("--glest", action="store_true")
    p.add_argument("--sekunder", type=float)
    p.add_argument("--lista", action="store_true")
    a = p.parse_args()
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    if a.lista:
        for fil in sorted((FILM / "tagningar").glob("*.json")):
            t = las(fil)
            print(f"{fil.stem:14} {t['om']}" + (f"\n{'':14} väntar på {t['vantar_pa']}" if "vantar_pa" in t else ""))
        return
    if "GODOT" not in os.environ and not shutil.which("godot"):
        sys.exit("Sätt $GODOT till Godot 4.4 .NET.")
    os.environ.setdefault("GODOT", "godot")
    UT.mkdir(parents=True, exist_ok=True)
    storlek = (1280, 720) if a.utkast or a.prov else (1920, 1080)
    if a.storlek:
        storlek = tuple(int(x) for x in a.storlek.lower().split("x"))
    if a.staende:
        storlek = (min(storlek), max(storlek))
    if a.utkast and not a.hogst:
        a.hogst = 25
    if not a.utan_bygge:
        for steg in (["dotnet", "build", GAME, "-v", "q"], [os.environ["GODOT"], "--headless", "--path", GAME, "--import"]):
            svar = kor(steg)
            if svar.returncode:
                sys.exit("Spelet gick inte att bygga:\n" + (svar.stdout + svar.stderr)[-3000:])
    if a.prov:
        with ThreadPoolExecutor(a.samtidigt) as folk:
            list(folk.map(lambda n: ark(n, storlek, a), a.filmer))
        return
    for namn in a.filmer or ["huvudfilm", "kort"]:
        gor_film(namn, storlek, a)


if __name__ == "__main__":
    main()
