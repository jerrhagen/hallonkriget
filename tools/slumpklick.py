"""Klickar på måfå i spelet, tiotusentals gånger, och letar efter krascher, fel i loggen och lägen man inte kommer ur.

    python tools/slumpklick.py match --klick 20000            en match mot datorn
    python tools/slumpklick.py uppdrag --klick 20000 --fro 2  uppdragen i kampanjen, ett nytt för varje omstart
    python tools/slumpklick.py meny                           huvudmenyn, och det man hamnar i därifrån
    python tools/slumpklick.py slut                           slutscenerna och sidorna efter uppdragen
    python tools/slumpklick.py sidor                          ingen slump: varje sida i menyn, flikarna och boken en gång, med repriser
                                                              och sparade spel på plats (tre minuter)
    python tools/slumpklick.py pynt                           ingen slump: allt som bara är pynt går sönder med flit, och gården ska gå ändå
                                                              (Ornaments.cs, tio sekunder)
    python tools/slumpklick.py grepp                          tar plattan varje grepp? Sexhundra tryck och drag med ett och två fingrar, i allt
                                                              från 60 bilder i sekunden till en på sex sekunder (två minuter; --telefon)
    python tools/slumpklick.py vag                            ingen slump: hur många ting ritar motorn när vägar, gärdsgårdar och staket på 160
                                                              rutor dras och rivs, många hus väntar eller rivs, hela armén är vald eller
                                                              slåss vid snåret? Faller vid
                                                              en fjärdedel av det den tål (tre minuter; på Linux med xvfb)
    python tools/slumpklick.py match --surfplatta             som på en surfplatta, med fingrar i hälften av stegen
    python tools/slumpklick.py match --telefon                likadant i en telefons storlek, med kameran i ena kanten i vartannat spel
    python tools/slumpklick.py match --sikt                   med regeln Bara det man ser (sim/Sight/README.md)
    python tools/slumpklick.py match --platser                med platserna: Algot och Holger skickas till dem och får trycka på det de kan
    python tools/slumpklick.py match --upplosning halv       kartan i färre punkter än skärmen (game/View/WorldSurface.cs; går i alla lägen)
    python tools/slumpklick.py match --slagfalt               på slagfälten, som inte har några gårdar (sim/Battlefield; går med de andra valen)

Spelet körs utan fönster och går så fort datorn hinner (--fonster visar det). Klicken går genom Regi (tools/spela.py),
så riktiga sparfiler rörs inte. Efter varje omgång provas att spelet går att få igång igen med Escape. Svarar med 0 om
allt gick bra. Flera kan köras samtidigt: varje körning har sin egen mapp, som ligger kvar bara om något gick fel (--mapp väljer
en). Kräver $GODOT.
"""
import argparse
import json
import os
import random
import re
import shutil
import subprocess
import sys
import threading
import time
from collections import Counter
from http.server import BaseHTTPRequestHandler, HTTPServer
from pathlib import Path

import processer

MISSIONS = ["midsommar", "stenbacken", "prasten", "skrothogen", "gassen", "kalla_natter", "hallonsnaret", "flaskkavalleriet", "kaffebrist", "mobilisering"]
MAPS = ["grannarna", "slatten", "skogstjarnen", "myrbacken", "hallonbacken"]
FIELDS = ["slagfaltet", "stora_slaget"]  # arméer och inga gårdar
WRONG = re.compile(r"SCRIPT ERROR|Unhandled|Exception|^\s*ERROR:|USER ERROR|Parameter \"|Condition \"", re.M)
KEYS = ["Escape", "Escape", "Space", "1", "2", "H", "Q", "G", "B", "F1", "F2", "F3", "F4", "F6", "F6", "F5", "F9", "Plus", "Minus", "Up", "Down", "W", "A", "Enter", "Tab",
        "Ctrl+1", "Ctrl+2", "Shift+1", "3", "Shift+Tab", "R", "F", "T", "U", "J", "K", "Y", "N", "O", "P", "L", "I", "M", "Backspace"]


class Stuck(Exception):
    pass


class Game:
    """Ett spel igång, och samtalet med det genom filerna i mappen."""

    def __init__(self, room, args, window):
        self.room = room
        self.window = window
        room.mkdir(parents=True, exist_ok=True)
        for name in ("in.txt", "ut.txt", "lever.txt"):
            (room / name).unlink(missing_ok=True)
        home = room / "anvandare"
        home.mkdir(exist_ok=True)
        # På svenska, som hos dem som spelar: där är minustecknet ett annat, och det har stoppat hela gården en gång. På Linux räcker variabeln.
        env = os.environ | {"LC_ALL": "sv_SE.UTF-8", "APPDATA": str(home), "XDG_DATA_HOME": str(home), "XDG_CONFIG_HOME": str(home)}
        project = Path(__file__).resolve().parent.parent / "game"
        command = [os.environ["GODOT"], "--path", str(project), "--resolution", "1616x720" if "--telefon" in args else "1280x720", "--audio-driver", "Dummy", "--disable-vsync"]
        # Fingrarna räknar tiden de ligger stilla, så där ska en bildruta vara lika lång hur fort det än går.
        command += ([] if window else ["--headless"]) + (["--fixed-fps", "60"] if {"--surfplatta", "--telefon"} & set(args) else []) + ["--", f"--spela={room}"] + ([] if window else ["--tatt"]) + args
        self.log = room / "logg.txt"
        self.out = open(self.log, "w", encoding="utf-8")
        self.process = processer.start(command, env=env, stdout=self.out, stderr=self.out, stdin=subprocess.DEVNULL)

    def play(self, steps, seconds=300):
        """Spelar stegen. Svarar det spelet säger, eller None om det avslutades."""
        order, answer = self.room / "in.txt", self.room / "ut.txt"
        answer.unlink(missing_ok=True)
        draft = self.room / "utkast.txt"
        draft.write_text(";".join(steps), encoding="utf-8")
        draft.replace(order)
        end = time.monotonic() + seconds
        while time.monotonic() < end:
            if self.process.poll() is not None:
                return None
            if not order.exists() and (said := processer.answer(answer)):
                return said
            time.sleep(0.01)
        raise Stuck(f"spelet svarar inte på {seconds} s")

    def leave(self, step="slut", seconds=60):
        """
        Stänger spelet som en spelare gör, och säger vad som gick fel på vägen ut. Allt annat kan ha gått bra och spelet ändå dö när det
        stängs (docs/granskning/stabilitet.md). skrapslut är det svåraste avslutet, med tiotusentals saker kvar att städa.
        """
        try:
            self.play([step], seconds)
        except Stuck:
            return f"spelet var klart men stängdes inte på {seconds} s"
        code = self.process.wait()
        return f"spelet var klart men slutade med kod {code}" if code else None

    def close(self):
        processer.stop(self.process)
        self.out.close()

    def errors(self):
        return faults(self.log.read_text(encoding="utf-8", errors="replace"), self.window)


def faults(text, window=False):
    """Felen i det spelet skrev, och texten utan det som alltid står där."""
    # Godots låtsasritare utan fönster klagar ibland på en bild som redan är borta. Det händer inte med fönster.
    real = re.sub(r"ERROR: Parameter \"t\" is null\.\s+at: texture_\w+ \(servers/rendering/dummy[^\n]*\n", "", text)
    # Samma sak när två trådar läser var sin fil: låtsasritarens register har inget lås, och båda får samma plats. Den riktiga
    # ritarens register har det (docs/granskning/stabilitet.md).
    if not window:
        real = re.sub(r"ERROR: (Initializing already initialized RID|Attempting to initialize the wrong RID|Parameter \"mem\" is null\.)\n\s+at: \w+ \(\./core/templates/rid_owner\.h:\d+\)\n", "", real)
        # Utan fönster finns inget urklipp, och på plattan och telefonen är Klistra in en knapp.
        real = re.sub(r"ERROR: Clipboard is not supported by this display server\.\n\s+at: .*\n", "", real)
    # Det som alltid ligger kvar när spelet stängs: teckensnitt, stilar och bilder som hålls i minnet hela tiden.
    real = re.sub(r"(WARNING: ObjectDB instances leaked|ERROR: \d+ resources still in use) at exit.*\n\s+at: .*\n", "", real)
    real = re.sub(r"ERROR: \d+ RID allocations of type .* were leaked at exit\.\n", "", real)
    return [m.start() for m in WRONG.finditer(real)], real


def strays(game):
    """Noderna som inte är med i trädet just nu: nummer och vad det är."""
    read = game.log.stat().st_size
    if game.play(["losa", "v1"]) is None:
        return {}
    with open(game.log, "rb") as log:
        log.seek(read)
        new = log.read().decode("utf-8", errors="replace")
    # I en repris väntar rådgivaren utanför trädet tills gården stängs (Gard._ExitTree).
    return {id: f"{kind} {name}".strip() for id, name, kind in re.findall(r"^(\d+) - Stray Node: (.*) \(Type: (\w+)\)", new, re.M) if name != "Radgivare"}


def orphans(game):
    """
    Det som är skapat men aldrig utlagt, som "Panel" eller "Label Rubrik". Det städas aldrig bort med det det hör till. En sida som
    ritas om lyfter ut det gamla och frigör det när bildrutan är slut, så bara samma nod två gånger i rad är glömd.
    """
    first = strays(game)
    return sorted(what for id, what in (strays(game) if first else {}).items() if id in first)


def tells(line):
    """Säger raden från siktprov att något hus visar det man inte har sett?"""
    return not re.search(r"\b0 visar det man inte vet$", line.strip())


def forgotten(left):
    return f"{len(left)} noder ligger kvar i minnet utan att vara med i trädet: " + ", ".join(f"{n} {what}" for what, n in Counter(left).items())


def step(rng, mode):
    """Ett slumpat steg: mest klick där det finns något att klicka på."""
    def panel():
        return f"{rng.randint(4, 284)},{rng.randint(4, 716)}"

    def ground():
        return f"{rng.randint(290, 1276)},{rng.randint(4, 716)}"

    def middle():
        return f"{rng.randint(480, 1080)},{rng.randint(90, 640)}"

    kind = rng.random()
    if mode in ("meny", "slut"):
        # Knapparna: panelen till vänster, sidorna i mitten, och kartbordets papper till höger.
        if kind < 0.40: return panel()
        if kind < 0.70: return middle()
        if kind < 0.85: return f"{rng.randint(870, 1255)},{rng.randint(560, 690)}"
        if kind < 0.93: return ground()
        return rng.choice(["Escape", "skriv:Aron 7", "Tab", "Enter", "Space", "v3"])
    if kind < 0.32: return panel()
    if kind < 0.55: return ground()
    if kind < 0.63: return middle()
    if kind < 0.73: return "h" + ground()
    if kind < 0.77: return "s" + ground()
    if kind < 0.83: return f"{rng.choice(['', 'h'])}{ground()}-{ground()}"
    if kind < 0.86: return "p" + rng.choice([panel, ground])()
    if kind < 0.88: return f"hjul:{rng.choice([-12, -4, -2, 2, 4, 8])}"  # tolv är hela vägen ut, där grupperna är tecken
    if kind < 0.90: return "F;t" + str(rng.randint(1, 8))
    return rng.choice(KEYS)


def hero(rng, args, phone, plain):
    """Med platserna: gubben väljs, går till en plats, eller använder det han kan. Kartan flyttar sig dit ibland. Ett uppdrag har ingen karta i argumenten, och då blir det steget plain."""
    where = next((a.split("=")[1] for a in args if a.startswith("--karta=")), None)
    if where is None:
        return plain
    spots = json.loads((Path(__file__).resolve().parent.parent / f"data/maps/{where}.json").read_text(encoding="utf-8")).get("places", [])
    x, y = rng.choice(spots)["at"] if spots else (rng.randint(4, 60), rng.randint(4, 40))
    x, y = x + rng.randint(-2, 2), y + rng.randint(-2, 2)
    return rng.choice([f"folk:gubben;v3;h@{x},{y};t{rng.randint(3, 25)}", f"titta@{x},{y};v2;p@{x},{y};v3", "folk:gubben;v3", "Z", "X", "C"] + (["f735,360", "f640,360", "f590,360"] if phone else ["58,562", "143,562"]))


def finger(rng, plain, phone=False):
    """
    Samma steg på en surfplatta: gränssnittet är 15 procent större, och hälften av stegen görs med fingrarna. En telefon är 898 gånger
    400 enheter (en Pixel 9), och där är alla steg fingrar.
    """
    if phone:
        plain = re.sub(r"(\d+),(\d+)", lambda m: f"{round(int(m[1]) * 898 / 1280)},{round(int(m[2]) * 400 / 720)}", plain) if re.match(r"[hsp]?\d+,", plain) else plain
        # Flikarna till vänster, raden överst, orderna vid tummen och bocken har var sin plats, som slumpen sällan träffar.
        if rng.random() < 0.2:
            return f"f{rng.choice([36, 74])},{rng.choice([60, 130, 200, 270, 340])}"
        if rng.random() < 0.08:
            return rng.choice(["f735,360", "f640,360", "f590,360", "f504,33", "f250,33", "f300,33"])
    smaller = re.sub(r"\d+(?=[,-]|$)", lambda m: str(round(int(m[0]) / 1.15)), plain) if not phone and re.match(r"[hsp]?\d+,", plain) else plain
    wide, high = (780, 360) if phone else (1100, 660)
    if not phone and rng.random() < 0.5:
        return smaller
    if rng.random() < 0.06:
        x, y = rng.randint(260, wide), rng.randint(40, high - 60)
        return f"nyp:{x},{y}-{max(0, x + rng.randint(-200, 200))},{max(0, y + rng.randint(-150, 150))}*{rng.choice([0.4, 0.8, 1, 1.5, 2.5])}"
    if not phone and rng.random() < 0.12:
        # Knapparna till det man har i handen (HandBar.cs): krysset eller bocken i raden, och ångra.
        return rng.choice(["f944,620", "f944,620", "f879,621"])
    if not (found := re.match(r"([hs]?)(\d+,\d+)(-\d+,\d+)?$", smaller)):
        return smaller
    if rng.random() < 0.05:
        # Något händer medan fingret ligger kvar: tiden går, en tangent, eller två fingrar till.
        meanwhile = rng.choice(["v20", "t2", "Escape", "Space", f"nyp:{rng.randint(300, wide - 200)},{rng.randint(60, high - 160)}*1.4"])
        return f"f{found[2]}~{rng.choice([2, 28])}-{rng.randint(290, wide)},{rng.randint(10, high)}_;{meanwhile};slapp"
    # Ett finger som ligger kvar siktar en order eller drar en ruta. Ibland är det så kort att det blir ett tryck i stället.
    held = f"~{rng.choice([10, 26, 28, 40])}" if found[1] == "h" else ""
    return "f" + found[2] + held + (found[3] or "")


def place(answer):
    if answer is None:
        return "avslutat"
    first = (answer.splitlines() or [""])[0]
    return "huvudmenyn eller kartbordet" if "hastighet" not in first else (re.search(r", (laddar|slutet|menyn)", first) or ["", "matchen"])[1]


def number(answer):
    m = re.search(r"(\d+) s, hastighet (\d)", answer)
    return int(m[1]) if m else None


def can_go_on(game, answer):
    """Går det att få spelet att gå igen härifrån? I menyn och på slutsidan är det klicken som tar en vidare."""
    for _ in range(8):
        while answer is not None and ", laddar" in answer.splitlines()[0]:
            time.sleep(0.2)
            answer = game.play(["v3"])
        if answer is None or number(answer) is None or ", slutet" in answer.splitlines()[0]:
            return answer
        before = number(answer)
        answer = game.play(["fart:1", "t2"])
        if answer is None or number(answer) is None or number(answer) > before or ", slutet" in answer.splitlines()[0]:
            return answer
        answer = game.play(["Escape", "v3"])
    raise Stuck("spelet går inte att få igång med Escape: " + answer.splitlines()[0])


def start_args(mode, rng, turn, field=False):
    if mode == "meny":
        return ["--meny", "--klarade=10"]
    if mode == "slut":
        # Vartannat en slutscen, vartannat ett uppdrag som spelas till slut av sin spelplan (eller förloras utan).
        if turn % 2 == 0:
            return [f"--karta={rng.choice(FIELDS if field else MAPS)}", f"--spola={rng.choice([2, 20])}", f"--slut={rng.choice(['vinst', 'forlust', 'ute'])}"]
        return [f"--uppdrag={MISSIONS[turn // 2 % len(MISSIONS)]}", "--spola=90"] + rng.choice([["--byggordning"], []])
    if mode == "uppdrag":
        return [f"--uppdrag={MISSIONS[turn % len(MISSIONS)]}"]
    if field:
        # Efter noll minuter ställer man upp, efter tre och fyra börjar striden.
        return [f"--karta={FIELDS[turn % len(FIELDS)]}", f"--lager={rng.choice(['torpet', 'storgarden'])}", f"--fro={rng.randint(1, 9999)}",
                f"--svarighet={rng.choice(['latt', 'normal', 'svar'])}", f"--spola={rng.choice([0, 0, 3, 4])}"]
    return [f"--karta={MAPS[turn % len(MAPS)]}", f"--lager={rng.choice(['torpet', 'storgarden'])}", f"--fro={rng.randint(1, 9999)}",
            f"--svarighet={rng.choice(['latt', 'normal', 'svar'])}", f"--spola={rng.choice([0, 5, 25, 45])}", "--byggordning=brodgarden"] + rng.choice([["--snabbstart"], []])


def weather(rng, turn):
    """Var tredje gång spelets eget dygn, och annars en låst timme, för det mesta mörk, med eller utan regn."""
    return [] if turn % 3 == 0 else [f"--timme={rng.choice([5, 13, 21.5, 23, 2])}", f"--regn={rng.choice([0, 0.5, 1])}"]


def pretend(opts, turn=0):
    """Plattan eller telefonen, som spelet låtsas vara."""
    return ([f"--upplosning={opts.upplosning}"] if opts.upplosning else []) + (["--surfplatta"] if opts.surfplatta else []) + (["--telefon"] + ([["--kanter=115,0"], [], ["--kanter=0,115"], []][turn % 4]) if opts.telefon else [])


class NewRelease(BaseHTTPRequestHandler):
    """Svarar som GitHub när det finns en nyare version, så att raden om den syns i menyn."""

    def do_GET(self):
        answer = b'{"tag_name": "v99.0.0", "assets": [{"name": "Hallonkriget-99.0.0-android.apk"}]}'  # plattan kräver att apk:n finns
        self.send_response(200)
        self.send_header("Content-Length", str(len(answer)))  # utan den räknar Godot svaret som avbrutet
        self.end_headers()
        self.wfile.write(answer)

    def log_message(self, *_):
        pass


def tour(opts, folder):
    """Varje sida en gång. Först en match som sparas och en som tar slut, så att listorna över sparade spel och repriser inte är tomma."""
    farm = ["--karta=grannarna", "--snabbstart", "--spola=5"]
    stops = [(farm, ["F5", "v5"]), (["--karta=grannarna", "--fro=9172", "--snabbstart", "--spola=60"], ["v5"])]
    stops += [([f"--meny={page}"], ["v5"]) for page in ("nytt", "ladda", "repriser", "flera", "installningar", "boken")]
    # Alla val på Nytt spel i alla kombinationer: bladet ska ligga still (game/Scenes/Valprov.cs).
    stops += [(["--meny=nytt"], ["v5", "valprov"])]
    if opts.telefon:
        # Allt man trycker på ska gå att träffa med ett finger, och ingen sida får vara bredare än lådan (docs/surfplatta.md, Telefonen).
        tabs = {"nytt": ("Gårdar", "Regler"), "installningar": ("Bild", "Spelet", "Prova", "Tack till")}
        stops += [([f"--meny={page}", *more], ["v5", "smatt"] + [s for tab in tabs.get(page, ()) for s in (f"knapp:{tab}", "smatt")])
                  for size in ([], ["--storlek=160"], ["--storlek=200"]) for page, more in (("", size), ("nytt", size), ("ladda", size), ("repriser", size), ("installningar", size), ("kampanj", ["--klarade=4", *size]))]
        # Storgårdens loge har enheten som behöver mest. Med storleken Liten är rutorna minst.
        stops += [(["--lobby=vard", "--namn=Aron", "--storlek=160"], ["v5", "smatt"] + [s for tab in ("Karta", "Regler", "Bjud in", "Prata") for s in (f"knapp:{tab}", "smatt")])]
        stops += [(farm + [f"--valj={house}", "--storlek=160"] + more, ["v20", "smatt"]) for house, more in (("lillstugan", []), ("stugan", []), ("lanthandeln", []), ("logen", ["--lager=storgarden"]))]
        stops += [(farm + [f"--flik={tab}", "--storlek=160"], ["v20", "smatt"]) for tab in ("bygg", "forrad", "folk", "arme")]
    # Hela huvudmenyn ska rymmas i alla storlekar (game/Scenes/Menyprov.cs), också med allt framme: en match med ett långt namn att fortsätta,
    # raden om att spelet stängdes oväntat, filmen och en ny version. Matchen sparas av steget före.
    server = HTTPServer(("127.0.0.1", 0), NewRelease)
    threading.Thread(target=server.serve_forever, daemon=True).start()
    long_name = ["--karta=skogstjarnen", "--lager=storgarden", "--snabbstart", "--bara-bodarna"]
    whole = (["--meny", f"--utgavor=http://127.0.0.1:{server.server_port}/"], ["v200", "menyprov"])
    stops += [(long_name, ["F5", "v5"]), whole]
    stops += [(["--meny=kampanj", "--klarade=4"], ["v5"]), (["--lobby=vard", "--namn=Aron"], ["v5"])]
    stops += [(["--berattelse=gassen", f"--sida={page}"], ["v5"]) for page in ("fore", "efter", "tidning")] + [(["--berattelse=epilog"], ["v5"])]
    stops += [(farm + [f"--flik={tab}"], ["v5"] + (["v20", "smatt"] if opts.telefon else [])) for tab in ("bygg", "forrad", "folk", "arme")]
    # Bladet om husen som står still: tomt, med rader i, och sedan huset på den första raden och tillbaka.
    still = ["v5", "knapp:Hus som står still", "v20"] + (["smatt"] if opts.telefon else [])
    stops += [(farm + ["--flik=forrad", "--utan-papper"], still + ["Escape", "t240"] + still + ["f206,95" if opts.telefon else "140,325", "v10", "Escape", "v5"])]
    # Hela gården: de tre flikarna, tomma och efter en stund, valet, och ett klick på det översta huset.
    whole = [s for tab in ("Husen", "Varorna", "Kurvor") for s in (f"knapp:{tab}", "v10", *(["smatt"] if opts.telefon else []))]
    show = ["knapp:Hela gården", "v10"]
    stops += [(farm + ["--flik=forrad", "--utan-papper", *size], ["v5", *show, *whole, "Escape", "v10", "t240", *show, *whole, "valprov", "knapp:Hela matchen", "knapp:Husen", "v5", "f400,110" if opts.telefon else "700,122", "v20", "Escape", "v5"])
              for size in ([], ["--storlek=160"] if opts.telefon else ["--storlek=115"])]
    stops += [(farm + [f"--valj={house}"], ["v5"]) for house in ("lillstugan", "lanthandeln", "logen", "stugan", "!stugan", "folk:barare", "folk:!barare")]
    # Efter hela Gårdsboken finns det mest att städa när spelet stängs.
    stops += [(farm + ["--bok=stugan"], ["v5"]), (farm + ["--bok=stugan", "--utan-papper"], ["v5", "bokprov"]), (farm + ["--dagbok", "--slut=vinst"], ["v30"])] + [(farm + [f"--slut={end}"], ["v30"]) for end in ("vinst", "forlust", "ute")]
    # Med Bara det man ser får grannens hus inte visa vad som finns i dem (game/Scenes/Siktprov.cs): i en ny match, efter en stund, när
    # Sixten har varit där och när matchen har laddats. Den laddas också medan han är där: då väntar husen han ser på att ställas dit, ett i
    # varje bildruta, och får inte räknas som sedda än. På telefonen sitter porträttet någon annanstans, så där går han inte.
    visit = [] if opts.surfplatta or opts.telefon else ["p1220,655", "v5", "1220,655", "v5", "h@74,28", "t40", "siktprov", "F5", "v5", "F9"] + ["siktprov"] * 12 + ["fart:1", "t60", "siktprov"]
    stops += [(farm + ["--sikt=ser"], ["v5", "siktprov", "t60", "siktprov", *visit, "F5", "v5", "F9", "v60", "siktprov"])]
    # Längst ut, när den sista i en grupp ger upp och går hem: tecknet ska vara borta i samma bildruta.
    stops += [(["--karta=grannarna", "--sikt=ser", "--utan-papper", "--utan-gomt"], ["v10", *[f"trupp:rafsbrigaden,1,{40 + 3 * i},{20 + side},{side},{1 + i}" for i in range(4) for side in (0, 1)],
                                                                                  "nyp:640,360*0.1" if opts.telefon or opts.surfplatta else "hjul:-20", "v30", "t60", "siktprov"])]
    # Hela gården på slutscenen: fram och tillbaka, med krysset och med Escape.
    after = ["knapp:Statistik", "v5", *whole, "knapp:Husen", "v5", "f400,110" if opts.telefon else "640,122", "v5"]
    stops += [(farm + ["--utan-papper", f"--slut={end}"], ["v30", *after, "Escape", "v5", *after, "Escape", "v5", "knapp:Dagboken", "v5", "knapp:Tillbaka", "v5"]) for end in ("forlust", "ute")]
    # Ett slagfält: varje tangent och knapp som annars leder till gården, armén, en person, menyn, och de tre sluten med dagboken.
    field = ["--karta=slagfaltet", "--utan-papper"]
    keys = ["F1", "F2", "F3", "F4", "Q", "G", "Escape", "H", "V", "Z", "X", "C", "v5"]
    stops += [(field, ["v5", *keys, "F5", "v5", "B", "v10", "Escape", "Escape", "v5"] + (["smatt"] if opts.telefon else [])),
              (field + ["--spola=5", "--sikt=ser"], ["v5", *keys]), (field + ["--grupp=0"], ["v10"] + (["smatt"] if opts.telefon else [])),
              (["--karta=stora_slaget", "--lag=1,2,1,2", "--spola=5"], ["v20", "F9", "v20"])]
    stops += [(field + [f"--valj={who}"], ["v10", "Escape", "v5"]) for who in ("folk:gubben", "folk:!rafsbrigaden")]
    stops += [(field + ["--spola=6", f"--slut={end}"], ["v30", "knapp:Dagboken", "v5", "knapp:Tillbaka", "v5"]) for end in ("vinst", "forlust", "ute")]
    stops += [(field + ["--fro=3", "--spola=20"], ["v60"])]
    # Längst ut, där varje grupp är ett tecken: går de att välja, ringa in och ge order (game/Scenes/TokenTrial.cs)?
    armies = [f"trupp:rafsbrigaden,{n}" for n in ("8,40,20", "6,42,24", "6,50,20,1", "3,60,30,1")]
    stops += [(["--utan-papper", "--utan-gomt", *place], ["v10", *first, "v10", "overblick"]) for place, first in (
        (["--karta=slagfaltet", "--spola=3"], []), (["--karta=stora_slaget", "--spola=3", "--sikt=ser"], []), (["--karta=grannarna", "--sikt=ser"], armies), (["--karta=hallonbacken"], armies),
        # Larmen skjuter ner tecknen, och de ska ändå inte ligga på varandra.
        (["--karta=hallonbacken", "--larm=hus,arme,grupp"], armies), (["--karta=grannarna", "--larm=hus,arme"], armies),
        # Där står Sixten rakt ovanför Algot, och blev liggande på honom när larmen stängde vägen uppåt.
        (["--karta=hallonbacken", "--larm=hus,arme", "--fro=2", "--spola=2"], ["trupp:rafsbrigaden,6,60,60"]))]
    stops += [(farm, ["Escape", "v5"]), (["--uppdrag=gassen"], ["v5"]), (["--uppdrag=gassen", "--slut=vinst"], ["v30"])]
    room = folder / "sidor"
    # Varje gång från början, så att det blir samma sak som förra gången.
    shutil.rmtree(room, ignore_errors=True)
    kept = room / "anvandare/godot/app_userdata/Hallonkriget"
    bad = 0
    for args, steps in stops:
        # På telefonen får raden om att det stängdes oväntat inte plats med de andra. Då går menyn att rulla.
        if (args, steps) == whole and not opts.telefon:
            (kept / "spara/pagar.txt").write_text("0")  # som när spelet har stängts oväntat (AutoSaves.Mark)
        # Utan fönster blir bladet i Gårdsboken fel mätt med kameran i kanten (det stämmer med fönster), så där är boken utan.
        game, trouble = Game(room, args + pretend(opts, 1 if "bokprov" in steps else 0), opts.fonster), None
        try:
            if game.play(steps) is None:
                trouble = f"spelet dog med {game.process.returncode}"
            elif left := orphans(game):
                trouble = forgotten(left)
            else:
                trouble = game.leave("skrapslut" if args == farm else "slut")
        except Stuck as e:
            trouble = str(e)
        game.close()
        found, text = game.errors()
        if found:
            trouble = (trouble or "fel i loggen") + ":\n" + text[max(0, found[0] - 200):found[0] + 1500]
        if "bokprov" in steps and not re.search(r"^Gårdsboken: [1-9]\d* sidor, 0 för breda", text, re.M):
            trouble = (trouble or "Gårdsboken har sidor som är för breda") + ":\n" + "\n".join(re.findall(r"^Gårdsboken: .*", text, re.M))
        if "menyprov" in steps:
            wanted = ["Fortsätt", "Hämta"] + ([] if opts.surfplatta or opts.telefon else ["Journalfilmen"])  # plattan och telefonen har ingen film
            seen = re.search(r"^Menyprov: \d+ storlekar, (\d+) saker utanför fönstret. Knapparna är (.*)", text, re.M)
            if not seen or seen[1] != "0" or not set(wanted) <= set(seen[2].strip().split(", ")):
                trouble = (trouble or f"huvudmenyn ryms inte, eller {', '.join(wanted)} är inte med") + ":\n" + "\n".join(re.findall(r"^Menyprov: .*", text, re.M))
        if "valprov" in steps and not re.search(r"^Valprov: \d+ sätt att välja, 0 val flyttar något", text, re.M):
            trouble = (trouble or "något flyttar sig när man väljer") + ":\n" + "\n".join(re.findall(r"^Valprov: .*", text, re.M))
        # Det ska finnas något att avslöja varje gång, annars säger provet ingenting.
        looks = re.findall(r"^Siktprov: .*", text, re.M)
        if len(looks) < steps.count("siktprov") or any("varor i 0 av" in line or tells(line) for line in looks):
            trouble = (trouble or "grannens hus visar det man inte har sett, eller hade ingenting att visa") + ":\n" + "\n".join(looks)
        if looks and visit and set(visit) <= set(steps) and not any(re.search(r"[1-9]\d* av grannens syns men väntar", line) for line in looks):
            trouble = (trouble or "siktprovet kom aldrig åt grannens hus medan de väntar på att ställas dit") + ":\n" + "\n".join(looks)
        if "overblick" in steps and not re.search(r"^Överblicken, summa: 0 fel av [1-9]\d+ prov, [1-9]", text, re.M):
            trouble = (trouble or "tecknen längst ut gör inte som de ska") + ":\n" + "\n".join(re.findall(r"^Överblicken.*", text, re.M))
        # Med fingrarna finns ingen minikarta att högerklicka på.
        if "overblick" in steps and "Överblicken, summa" in text and (given := re.search(r"^Överblicken: (\d+) order på minikartan", text, re.M)) and int(given[1]) < 8:
            trouble = trouble or f"bara {given[1]} av femton order på minikartan gick att pröva"
        # En flik som provet inte hittar är en flik som ingen har mätt.
        if absent := re.findall(r"^Knappen .* finns inte på bladet", text, re.M):
            trouble = (trouble or "provet hittade inte det som skulle tryckas på") + ":\n" + "\n".join(absent)
        measured = re.findall(r"^Smått, summa: (\d+)", text, re.M)
        if len(measured) < steps.count("smatt") or any(int(n) for n in measured):
            trouble = (trouble or "något är för litet att trycka på") + ":\n" + "\n".join(re.findall(r"^Smått.*", text, re.M))
        if trouble:
            bad += 1
            processer.keep(folder)
            (folder / f"fel_sidor_{bad}.txt").write_text(f"{args}\n{trouble}\n\nLoggen:\n{text}", encoding="utf-8")
        print(f"{'FEL ' if trouble else 'bra '} {' '.join(args)}" + (f": {trouble}" if trouble else ""), flush=True)
        if (args, steps) == stops[1]:
            replays = list(kept.glob("repriser/*.hkr"))
            # Musen vilar lite varstans över gården. I sjunde speltestet kom det ett fel i varje bildruta när den låg still på ett hus i en repris.
            rest = [step for x in range(340, 1200, 140) for y in range(120, 700, 140) for step in (f"p{x},{y}", "v30")]
            big = ["smatt"] if opts.telefon else []
            stops += [([f"--titta={file}"], ["v5"] + rest + big + ["Escape", "v5"] + big) for file in replays[:1]]
            if not replays or not list(kept.glob("spara/*")):
                bad += 1
                processer.keep(folder)
                print("FEL  ingen match blev sparad eller ingen repris, så listorna är tomma", flush=True)
    print(f"{len(stops)} sidor, {bad} med fel" + (f". Allt i {folder}" if bad else ""))
    return 1 if bad else 0


def ornaments(opts, folder):
    """Pyntet går sönder med flit. Gården ska öppnas och gå ändå, och varje fel ska stå i loggen så att de andra lägena räknar det."""
    bad = 0
    for what, wanted in (("allt", {"bilen", "djuren", "fisken", "nattfjarilarna", "regnet", "regnbagen", "roken", "vadret", "vinden"}), ("gomt", {"gomt"})):
        room = folder / f"pynt_{what}"
        game, trouble = Game(room, ["--karta=grannarna", "--snabbstart", "--spola=5", f"--trasigt={what}"] + pretend(opts), opts.fonster), []
        try:
            # Utan en öppen gård svarar spelet inte med någon klocka.
            answer = game.play(["v5"])
            if answer is None or number(can_go_on(game, answer) or "") is None:
                trouble.append("gården öppnades inte")
            elif wrong := game.leave():
                trouble.append(wrong)
        except Stuck as e:
            trouble.append(str(e))
        game.close()
        found, text = game.errors()
        said = set(re.findall(r"^Pyntet (\S+) gick sönder", text, re.M))
        if missing := wanted - said:
            trouble.append("det här gick inte sönder, eller sades inte till: " + ", ".join(sorted(missing)))
        if len(found) < len(said):
            trouble.append("alla fel räknades inte")
        rest = re.sub(r"^Pyntet .*\n(\s+at .*\n)*", "", text, flags=re.M)
        if other := WRONG.search(rest):
            trouble.append("något annat gick sönder:\n" + rest[max(0, other.start() - 200):other.start() + 1500])
        if trouble:
            bad += 1
            processer.keep(folder)
        print(f"{'FEL ' if trouble else 'bra '} --trasigt={what}: {len(said)} saker gick sönder" + "".join(f"\n     {t}" for t in trouble), flush=True)
    print(f"{bad} av 2 med fel" + (f". Allt i {folder}" if bad else ""))
    return 1 if bad else 0


def grips(opts, folder):
    """Kartan ska ha gått lika långt som fingrarna varje gång (GripTrial.cs). Den rullar ut som i en match, så det går inte genom samtalet i Game."""
    env = os.environ | {"LC_ALL": "sv_SE.UTF-8", "APPDATA": str(folder), "XDG_DATA_HOME": str(folder), "XDG_CONFIG_HOME": str(folder)}
    project = Path(__file__).resolve().parent.parent / "game"
    made = bad = 0
    # Efter hundrafemtio grepp har så mycket speltid gått att grannen snart kommer och avgör matchen.
    for seed in range(opts.fro, opts.fro + 4):
        command = [os.environ["GODOT"], "--headless", "--path", str(project), "--resolution", "1616x720" if opts.telefon else "1280x720", "--audio-driver", "Dummy", "--fixed-fps", "60",
                   "--", "--karta=grannarna", "--fro=13", "--utan-gomt", f"--klicka=v10;grepp:150*{seed}"] + pretend(opts) + ([] if opts.telefon else ["--surfplatta", "--storlek=115"])
        result = processer.run(command, 600, env=env)
        found, text = faults(result.stdout + result.stderr)
        count = re.search(r"^Grepp: (\d+) gjorda, (\d+) tappade, (\d+) där", text, re.M)
        for line in re.findall(r"^Greppet .*", text, re.M):
            print("     " + line)
        made += int(count[1]) if count else 0
        bad += int(count[2]) + int(count[3]) if count else 1
        if found:
            bad += 1
            print("     något gick sönder:\n" + text[max(0, found[0] - 200):found[0] + 1500])
        print(f"frö {seed}: " + (f"{count[1]} grepp, {count[2]} tappade och {count[3]} där kartan stod fel" if count else "provet blev aldrig klart:\n" + text[-1500:]), flush=True)
    print(f"{made} grepp, {bad} fel")
    return 1 if bad else 0


def road(opts, folder):
    """
    Motorn kraschar när en bildruta ritar precis så många ting som bufferten rymmer (item_buffer_size). Ett mjukt streck är ett par
    dussin, så det som ritas ruta för ruta eller sak för sak kom dit: åttio rutor grus i paus gav 32 370 av 32 768, åttio rutor gärdsgård 99 836
    och arton väntande bodar 44 344. Här görs det spelaren kan göra mest av: väg, grus, gärdsgård och staket dras och rivs, många hus
    väntar eller ska rivas, hela armén är vald, och snåret är i bild med en grupp vald eller en strid i det. Det ska vara högst en fjärdedel. Räknas ur bilder som ritas på riktigt (tider:rita i FrameTimes.cs).
    """
    project = Path(__file__).resolve().parent.parent / "game"
    most = int(re.search(r"item_buffer_size=(\d+)", (project / "project.godot").read_text(encoding="utf-8"))[1]) // 4
    rows = [f"@{x},{y}" for y in range(30, 38) for x in ((24, 43) if y % 2 == 0 else (43, 24))]
    half = rows[:8]
    def drag(points): return "dra:" + "-".join(points) + f"*{len(points) * 20}_"
    def count(name): return f"tider:rita:{name};v2;tider:vidare;"
    # Kofoten har ingen tangent, så klicket är på dess knapp i byggfliken
    crowbar = "240,270;v5;"
    def wall(name): return (f"{count('tomt')}{drag(half)};{count(name + ' 80 i paus')}upp:{half[-1]};v3;Space;v9;{count(name + ' 80 i gång')}Space;v3;"
                            f"{drag(rows[8:])};upp:{rows[-1]};v3;Space;v9;{count(name + ' 160 i gång')}Space;v3;{crowbar}{drag(rows)};{count(name + ' 160 rivs i paus')}upp:{rows[-1]};v3;Space;v9;{count(name + ' 160 rivs i gång')}")
    def whole(name): return f"{count('tomt')}{drag(rows)};{count(name + ' 160 i paus')}"
    houses = "".join(f"s@{x},{y};v3;" for y in (30, 33, 36) for x in (25, 28, 31, 34, 37, 40))
    razed = "".join(f"valj:{h};v3;248,319;v2;248,319;v3;" for h in ("kvarnen", "bagarstugan", "lillstugan", "boden", "sagboden", "akern", "ladugarden", "logen", "smedjan", "snickarboden", "honshuset", "koket"))  # kofoten i husets panel: fråga och svar
    army = ";".join(f"trupp:rafsbrigaden,9,{22 + i % 6 * 3},{24 + i // 6 * 3}" for i in range(24))
    runs = {
        "väg": ([], f"{count('tomt')}Q;{drag(rows)};{count('stig 160 i paus')}upp:{rows[-1]};v5;G;{drag(rows)};{count('grus 160 i paus')}upp:{rows[-1]};v5;{crowbar}{drag(rows)};{count('väg 160 bort i paus')}"),
        "gärdsgård": (["--bygga=gardsgard"], wall("gärdsgård")),
        "lång gärdsgård": (["--bygga=gardsgard"], whole("gärdsgård")),
        "staket": (["--bygga=staket"], wall("staket")),
        "långt staket": (["--bygga=staket"], whole("staket")),
        "hus": (["--bygga=boden", "--mus=31,34"], f"{count('tomt')}{houses}{count('18 hus väntar')}"),
        "huset i handen": (["--snabbstart", "--bygga=skogshuggarkojan", "--mus=31,34"], count("huset i handen")),
        "hus rivs": (["--snabbstart"], f"{count('tomt')}{razed}{count('husen rivs i paus')}"),
        "armén": ([], f"Space;{army};v12;Space;v3;{count('armén')}@20,22-@42,38;v3;{count('armén vald')}"),
        # Strecket runt snåret är framme så fort en grupp är vald, och när någon står i det
        "snåret": (["--kamera=47,21"], f"{count('tomt')}Space;trupp:rafsbrigaden,9,46,28;v12;Space;v3;titta@47,21;v3;@41,27-@51,30;v3;valda;{count('snåret, en grupp vald')}"),
        "snåret för fyra": (["--karta=hallonbacken", "--kamera=66,70"], f"{count('tomt')}Space;trupp:rafsbrigaden,9,66,70;v12;Space;v3;titta@66,70;v3;@60,67-@72,73;v3;valda;{count('snåret för fyra, en grupp vald')}"),
        "striden": (["--kamera=47,21"], "Space;" + ";".join(f"trupp:rafsbrigaden,16,{x},{y},{side}" for side, x in ((0, 44), (1, 51)) for y in (13, 15, 17, 19, 21, 23)) + f";v12;Space;v3;titta@47,21;v3;@41,17-@47,25;v3;valda;Space;v60;titta@47,21;v3;{count('strid vid snåret')}"),
        "räckvidden": (["--platser"], f"{count('tomt')}Tab;v10;titta@28,42;v10;{count('gubben vald')}"),
    }
    bad = False
    for run, (extra, steps) in runs.items():
        room = folder / run.replace(" ", "_")
        env = os.environ | {"LC_ALL": "sv_SE.UTF-8", "APPDATA": str(room), "XDG_DATA_HOME": str(room), "XDG_CONFIG_HOME": str(room)}
        screen = [] if os.name == "nt" or os.environ.get("DISPLAY") else ["xvfb-run", "-a", "-s", "-screen 0 1280x720x24"]
        result = processer.run([*screen, os.environ["GODOT"], "--path", str(project), "--rendering-driver", "opengl3", "--resolution", "1280x720", "--audio-driver", "Dummy", "--fixed-fps", "60",
                                "--", *([] if any(a.startswith("--karta") for a in extra) else ["--karta=grannarna"]), "--fro=1958", "--spola=6", "--dator", "--utan-gomt", "--timme=12", "--regn=0", "--zoom=0.35", *([] if any(a.startswith("--kamera") for a in extra) else ["--kamera=31,34"]), *extra,
                                f"--klicka=tider:varm;v10;Space;v3;{steps}tider:slut;v1;slut"], 300, env=env)
        found, text = faults(result.stdout + result.stderr, window=True)
        things = {name: int(number) for name, number in re.findall(r"^TIDER rita:([^:]+): .*; ting (\d+)", text, re.M)}
        for name, number in things.items():
            bad |= number > most
            print(f"{'FEL ' if number > most else 'bra '} {name}: {number} ting, gränsen är {most}")
        if len(things) != steps.count("tider:rita:") or found or "Valda: ingen" in text:
            bad = True
            print(f"FEL  {run} blev aldrig klart, eller något gick sönder:\n" + (text[max(0, found[0] - 200):found[0] + 1500] if found else text[-1500:]))
        # Kom det aldrig ut säger provet ingenting. De andra är för få ting för att märkas när de ritas som de ska.
        elif run in ("väg", "gärdsgård", "lång gärdsgård", "staket", "långt staket", "hus") and max(things.values()) < things["tomt"] + 60 or things.get("armén", 9999) < 3000 or things.get("strid vid snåret", 9999) < 3000:
            bad = True
            print(f"FEL  {run}: det kom aldrig ut på kartan")
    return 1 if bad else 0


def click(opts, folder):
    rng = random.Random(opts.fro)
    room = folder / f"{opts.lage}{opts.fro}"
    done = turn = bad = quits = 0
    seen = Counter()
    while done < opts.klick:
        args = start_args(opts.lage, rng, turn + opts.fro - 1, opts.slagfalt)
        if opts.lag:
            args = [f"--karta={'stora_slaget' if opts.slagfalt else 'hallonbacken'}", f"--lag={rng.choice(['1,1,2,2', '1,2,1,2', '1,2,2,1'])}"] + [a for a in args if not a.startswith("--karta")]
        args += weather(rng, turn) + ([f"--skrap={opts.skrap}"] if opts.skrap else []) + (["--sikt=ser"] if opts.sikt else []) + (["--platser"] if opts.platser else []) + pretend(opts, turn)
        game = Game(room, args, opts.fonster)
        history, trouble, here = [], None, 0
        try:
            game.play(["v5"])
            while here < opts.per_spel and done < opts.klick:
                steps = [step(rng, opts.lage) for _ in range(40)]
                if opts.surfplatta or opts.telefon:
                    steps = [finger(rng, s, opts.telefon) for s in steps]
                if opts.platser or opts.slagfalt:
                    steps = [hero(rng, args, opts.telefon, s) if rng.random() < 0.08 else s for s in steps]
                history = (history + steps)[-400:]
                here += len(steps)
                done += len(steps)
                answer = game.play(steps + (["siktprov"] if opts.sikt else []))
                seen[place(answer)] += 1
                if answer is not None and opts.lage != "meny":
                    answer = can_go_on(game, answer)
                if answer is None:
                    quits += 1
                    if game.process.returncode != 0:
                        trouble = f"spelet dog med {game.process.returncode}"
                    break
                if game.errors()[0]:
                    break
                if left := orphans(game):
                    trouble = forgotten(left)
                    break
                if opts.sikt and (told := [line for line in re.findall(r"^Siktprov: .*", game.log.read_text(encoding="utf-8", errors="replace"), re.M) if tells(line)]):
                    trouble = "grannens hus visar det man inte har sett: " + told[0]
                    break
            else:
                trouble = game.leave("skrapslut")
        except Stuck as e:
            trouble = str(e)
        game.close()
        found, text = game.errors()
        if found:
            trouble = (trouble or "fel i loggen") + ":\n" + text[max(0, found[0] - 200):found[0] + 1500]
        if trouble:
            bad += 1
            processer.keep(folder)
            keep = folder / f"fel_{opts.lage}{opts.fro}_{turn}.txt"
            keep.write_text(f"{args}\n{trouble}\n\nDe sista stegen:\n{';'.join(history)}\n\nLoggen:\n{text}", encoding="utf-8")
            print(f"FEL i spel {turn} ({' '.join(args)}) efter {here} steg: {trouble[:700]}\n  Allt i {keep}", flush=True)
        else:
            print(f"spel {turn} ({' '.join(args)}): {here} steg, inga fel", flush=True)
        turn += 1
    print(f"{done} steg i {turn} spel, {quits} avslutade med knappen, {bad} med fel. Efter omgångarna var spelet i: {dict(seen)}")
    return 1 if bad else 0


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("lage", choices=["match", "uppdrag", "meny", "slut", "sidor", "pynt", "grepp", "vag"])
    parser.add_argument("--klick", type=int, default=10000)
    parser.add_argument("--fro", type=int, default=1)
    parser.add_argument("--per-spel", type=int, default=2500, help="så många steg innan spelet startas om")
    parser.add_argument("--fonster", action="store_true")
    parser.add_argument("--lag", action="store_true", help="två mot två på Hallonbacken, eller med --slagfalt på Stora slaget, i match")
    parser.add_argument("--sikt", action="store_true", help="regeln Bara det man ser, i match")
    parser.add_argument("--platser", action="store_true", help="med platserna på kartan, i match")
    parser.add_argument("--slagfalt", action="store_true", help="på slagfälten, i match och slut")
    parser.add_argument("--skrap", type=int, metavar="MS", help="skräpsamlaren går hela tiden och städar långsamt (se SlowCleaner.cs)")
    parser.add_argument("--surfplatta", action="store_true", help="fingrar, större gränssnitt och lätta bilder")
    parser.add_argument("--telefon", action="store_true", help="fingrar i alla steg, i en telefons storlek")
    parser.add_argument("--upplosning", choices=["full", "tre-fjardedelar", "tva-tredjedelar", "halv"], help="Kartans upplösning, i alla lägen")
    parser.add_argument("--mapp", help="där spelet har sina filer, i stället för en ny mapp som tas bort")
    opts = parser.parse_args()
    sys.stdout.reconfigure(encoding="utf-8")
    with processer.room("slump", opts.mapp) as folder:
        return {"sidor": tour, "pynt": ornaments, "grepp": grips, "vag": road}.get(opts.lage, click)(opts, folder)


if __name__ == "__main__":
    sys.exit(main())
