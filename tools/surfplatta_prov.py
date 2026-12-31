"""
Provar apk:n i en Android-emulator: startar spelet, går det att spela med finger och mus, och räknar det likadant som en dator?

    python3 tools/exportera.py emulator                                        # apk:n till emulatorns processor
    python3 tools/surfplatta_prov.py emulator                                  # skapar och startar emulatorn (första gången hämtas den)
    python3 tools/surfplatta_prov.py prova bygge/Hallonkriget-0.9.0-emulator.apk prov/
    python3 tools/surfplatta_prov.py prova ...-emulator.apk prov/ --bevis ...-android.apk   # skriver också vad det betyder för plattans apk
    python3 tools/surfplatta_prov.py natet prov/                               # bara matchen mot en värd på den här datorn
    python3 tools/surfplatta_prov.py starten bygge/Hallonkriget-0.9.0-emulator.apk prov/  # bara den som lämnar spelet medan det startar
    python3 tools/surfplatta_prov.py minnet bygge/Hallonkriget-0.9.0-emulator.apk prov/   # räcker 4 GB till den längsta matchen?
    python3 tools/surfplatta_prov.py riktig bygge/Hallonkriget-0.9.0-android.apk prov/      # plattans egen apk, i en egen emulator

Emulatorn står på svenska, som plattan hos den som ska spela. Först spelas det som en kompis gör: spelet startas utan argument, och
fingrarna är kärnans egna händelser (Fingers), som darrar och kommer ner ett i taget. Resten börjar rakt i en gård där allt är likadant
varje gång. Där är fingret Androids eget (input tap), och musen en Bluetooth-mus som Android tror är riktig (hid), så det går samma väg som
på en platta. Bilderna i mappen är till för att tittas på. Provet säger ifrån när spelet dör, när en skuggare inte går att bygga, när
ett tryck inte gör något och när matchen mot datorn går isär.

Matchen mot datorn är Natprov (game/Net/README.md): värden körs här med .NET, gästen i emulatorn med Mono, över riktig UDP. Mitt i
läggs spelet i bakgrunden en stund, som när någon trycker på hemknappen. Kräver att game/ är byggt och importerat, och GODOT.

Emulatorn har en vanlig datorprocessor och ritar utan grafikkort: hur fort spelet går på en platta säger den inget om. Utan
/dev/kvm är den ungefär trettio gånger långsammare än annars. --tid=6 ger allt sex gånger så lång tid på sig då.

Emulatorns apk är samma spel som plattans, ur samma bygge men för en annan processor. Med --bevis skrivs prov/prov-android.json: hur
det gick, plattans apk och nyckeln den är signerad med. Det är det tools/utgava.py går på när apk:n ska följa med i en utgåva.

riktig tar just den fil som en kompis får, installerar den i Android 16 och startar den till menyn. Googles bilder av Android översätter
kod för plattans processor till datorns, långsamt, så där spelas ingenting. Den startar sin egen emulator och stänger den: kör den före
den andra. Provet finns för att en telefon sade att det var fel på filen, och ingen hade någonsin installerat den.

Kräver Android SDK i ANDROID_HOME, och: pip install pillow
"""
from __future__ import annotations

import argparse
import contextlib
import http.server
import io
import json
import os
import random
import re
import socket
import socketserver
import struct
import subprocess
import sys
import threading
import time
from pathlib import Path

from PIL import Image, ImageChops, ImageStat

ROOT = Path(__file__).resolve().parent.parent
sys.path[:0] = [str(ROOT / "game" / "Net"), str(ROOT / "tools")]
SDK = Path(os.environ.get("ANDROID_HOME", ""))
APP = "se.jerrhagen.hallonkriget"
FILES = f"/data/data/{APP}/files"
# Android 12, som Arons platta kan ha. Skärmen är plattans: 2000 gånger 1200 på elva tum, och 4 GB minne.
IMAGE = "system-images;android-31;default;x86_64"
# Android 16, som en ny telefon har. Bilden utan google_apis kan inte köra kod för arm64.
NEWEST = "system-images;android-36;google_apis;x86_64"
# Till minnet: samma Android som plattan, med Googles tjänster, för de tar plats. En apparat med 4 GB har omkring 3,7 till Android.
CROWDED, SMALL = "system-images;android-31;google_apis;x86_64", 3800
LONGEST = ["--karta=hallonbacken", "--dator", "--fro=71", "--bara-bodarna", "--spola=120"]  # samma match som i matspelet.py
NAME, WIDTH, HEIGHT, DPI, MEMORY = "hallonkriget", 2000, 1200, 240, 4096
SCALE = 1.15  # gränssnittets storlek på en platta (Settings.cs)
BAD = re.compile(r"SCRIPT ERROR|SHADER ERROR|shader failed|linking failed|Unhandled|FATAL EXCEPTION|Fatal signal|System\.[\w.]*Exception", re.I)

patience = 1.0


class Failure(Exception):
    pass


def adb(*words: str, data: bytes | None = None, seconds: float = 60) -> str:
    result = subprocess.run([str(SDK / "platform-tools" / "adb"), *words], input=data, capture_output=True, timeout=seconds * patience)
    return (result.stdout + result.stderr).decode("utf-8", errors="replace")


def shell(line: str, **more) -> str:
    return adb("shell", line, **more)


def root() -> None:
    """Emulatorn låter en läsa spelets egen mapp. En riktig platta gör det inte."""
    adb("root")
    adb("wait-for-device")
    end = time.monotonic() + 30 * patience
    while "uid=0" not in (said := shell("id")):
        if time.monotonic() > end:
            raise Failure("adb root gick inte: " + said)
        time.sleep(1)


def swedish() -> None:
    """
    Android på svenska. Där är minustecknet ett annat, och det stoppade hela gården medan provet på engelska var grönt
    (docs/beslut.md, 26 december 2026). Kräver root, och Android startar om.
    """
    if shell("getprop persist.sys.locale").strip() == "sv-SE":
        return
    shell("setprop persist.sys.locale sv-SE; setprop sys.boot_completed 0; stop; sleep 2; start")
    end = time.monotonic() + 300 * patience
    while shell("getprop sys.boot_completed").strip() != "1":
        if time.monotonic() > end:
            raise Failure("Android kom inte igång igen på svenska")
        time.sleep(2)
    time.sleep(5 * patience)


# ---- Emulatorn ----

def emulator(image: str = IMAGE, name: str = NAME, memory: int = MEMORY) -> None:
    tools = next(p for p in sorted((SDK / "cmdline-tools").glob("*/bin"), reverse=True))
    if not (SDK / "emulator").is_dir() or not (SDK / image.replace(";", "/")).is_dir():
        subprocess.run([str(tools / "sdkmanager"), "--install", "emulator", "platform-tools", image], input=b"y\n" * 20, check=True, stdout=subprocess.DEVNULL)
    # Sagt rakt ut var den ska ligga: annars väljer verktygen olika ställen på olika maskiner.
    home = ROOT / "bygge" / "emulator"
    home.mkdir(parents=True, exist_ok=True)
    env = os.environ | {"ANDROID_AVD_HOME": str(home)}
    subprocess.run([str(tools / "avdmanager"), "create", "avd", "--force", "--name", name, "--package", image], input=b"no\n", check=True, env=env)
    config = home / f"{name}.avd" / "config.ini"
    wanted = {"hw.lcd.width": WIDTH, "hw.lcd.height": HEIGHT, "hw.lcd.density": DPI, "hw.ramSize": memory, "hw.initialOrientation": "landscape",
              "hw.keyboard": "no", "disk.dataPartition.size": "6G"}
    kept = [line for line in config.read_text(encoding="utf-8").splitlines() if line.split("=")[0].strip() not in wanted]
    config.write_text("\n".join(kept + [f"{k}={v}" for k, v in wanted.items()]) + "\n", encoding="utf-8")
    fast = os.access("/dev/kvm", os.W_OK)
    print("Emulatorn startar" + ("." if fast else " utan /dev/kvm, så det här tar lång tid."), flush=True)
    log = open(home / f"{name}.log", "wb")
    subprocess.Popen([str(SDK / "emulator" / "emulator"), "-avd", name, "-no-window", "-no-audio", "-no-boot-anim", "-no-snapshot", "-gpu", "swangle",
                      "-memory", str(memory), "-accel", "on" if fast else "off"], stdout=log, stderr=log, stdin=subprocess.DEVNULL, start_new_session=True,
                     env=env | ({} if fast else {"ANDROID_I_WANT_MY_TCG": "yes"}))
    end = time.monotonic() + 600 * patience
    while "1" not in adb("shell", "getprop sys.boot_completed"):
        if time.monotonic() > end:
            raise Failure("emulatorn startade aldrig:\n" + Path(log.name).read_text(errors="replace")[-3000:])
        time.sleep(3)
    print(shell("getprop ro.build.version.release; wm size").strip())


def stop() -> None:
    """Stänger emulatorn och väntar tills den är borta, så att nästa får samma plats."""
    adb("emu", "kill")
    end = time.monotonic() + 60 * patience
    while "emulator-" in adb("devices"):
        if time.monotonic() > end:
            raise Failure("emulatorn gick inte att stänga")
        time.sleep(1)


# ---- Spelet i emulatorn ----

class Game:
    """Spelet i emulatorn, och det som hände med det."""

    def __init__(self, folder: Path):
        self.folder = folder
        self.told: list[str] = []
        self.number = 0

    def start(self, *args: str, scene: str = "") -> None:
        """Utan args är det som när någon trycker på hallonet: med öppningen, bladen som vänds och det som sparas av sig självt."""
        shell(f"am force-stop {APP}")
        adb("logcat", "-c")
        words = ",".join([*([scene] if scene else []), "--audio-driver", "Dummy", *(["--", *args] if args else [])])
        shell(f"am start -n {APP}/com.godot.game.GodotApp --esa command_line_params '{words}'")

    def log(self) -> str:
        return "\n".join(line for line in adb("logcat", "-d", "-v", "brief").splitlines() if re.match(r"\w/(godot|DEBUG|AndroidRuntime|libc|DOTNET|mono)", line, re.I))

    def until(self, what: str, done, seconds: float) -> float:
        began = time.monotonic()
        while not (found := done()):
            if time.monotonic() - began > seconds * patience:
                raise Failure(f"väntade {seconds * patience:.0f} sekunder på {what}\n{self.log()[-3000:]}")
            time.sleep(1)
        return found if isinstance(found, float) else time.monotonic() - began

    def shown(self, seconds: float = 120) -> float:
        """Väntar tills spelet har läst in sig och ritar, och svarar med hur lång tid det tog."""
        took = self.until("att spelet ska börja rita", lambda: "OnGodotMainLoopStarted" in self.log(), seconds)
        # Bilden med hallonsnåret ligger kvar medan gården läses in. Ett tryck som görs då försvinner, och bilden som jämförs är fel.
        def gone() -> bool:
            self.sound()  # Faller gården när den byggs ligger bilden kvar för alltid, och det som gick fel står först i loggen.
            return not self.is_splash(self.look())
        took += self.until("att startbilden ska försvinna", gone, seconds)
        time.sleep(4 * patience)
        self.sound()
        return took

    @staticmethod
    def is_splash(image: Image.Image) -> bool:
        """Startbilden har samma ljusa färg i alla fyra hörnen."""
        corners = [image.getpixel((x, y)) for x in (3, image.width - 4) for y in (3, image.height - 4)]
        return all(max(abs(a - b) for a, b in zip(c, corners[0])) < 6 for c in corners) and min(corners[0]) > 200

    def sound(self) -> None:
        """Lever det, och utan fel?"""
        log = self.log()
        if bad := BAD.search(log):
            raise Failure(f"spelet skrev {bad[0]}\n" + log[max(0, bad.start() - 1500):bad.end() + 1500])
        if not shell(f"pidof {APP}").strip():
            raise Failure("spelet dog\n" + log[-3000:])

    def picture(self, name: str) -> Image.Image:
        return self.keep(name, self.look())

    def keep(self, name: str, image: Image.Image) -> Image.Image:
        self.number += 1
        image.save(self.folder / f"{self.number:02}-{name}.jpg", quality=88)
        return image

    @staticmethod
    def look() -> Image.Image:
        raw = subprocess.run([str(SDK / "platform-tools" / "adb"), "exec-out", "screencap", "-p"], capture_output=True, timeout=60 * patience).stdout
        return Image.open(io.BytesIO(raw)).convert("RGB")

    def views(self, seconds: float, frames: int = 15, most: float = 180):
        """
        Skärmen, om och om igen, så länge det är värt att vänta: minst så många sekunder, och tills spelet har hunnit rita så många
        bildrutor. Emulatorn ritar utan grafikkort, och på en långsam maskin tar en bildruta flera sekunder. Då är 25 sekunder nästan
        ingenting: ett tryck tar två bildrutor, och sidan som ska komma några till. En bild som står still går inte att räkna, därav most.
        """
        began, last, self.drawn, self.took = time.monotonic(), None, 0, 0.0
        while True:
            now = self.look()
            self.drawn += last is not None and ImageChops.difference(last, now).getbbox() is not None
            self.took, last = time.monotonic() - began, now
            yield now
            if self.took > most * patience or self.took > seconds * patience and self.drawn >= frames:
                return
            time.sleep(0.5)

    def pause(self, seconds: float) -> None:
        """Så länge, och tills det som just gjordes säkert har kommit in i spelet."""
        for _ in self.views(seconds, frames=5, most=60):
            pass

    def waited(self) -> str:
        return f"efter {self.took:.0f} s och minst {self.drawn} bildrutor"

    def tick(self, name: str, wrong: str) -> tuple[int, int]:
        """Bocken till huset man har i handen, i gränssnittets enheter. Den kan komma några bildrutor efter trycket."""
        for now in self.views(25):
            if at := tick_in(now):
                break
        self.keep(name, now)
        print(f"    {name}: bocken är vid {at}, {self.waited()}", flush=True)
        if at is None:
            raise Failure(f"{wrong}\n{self.log()[-1500:]}")
        return at

    def answers(self, name: str, before: Image.Image, box: tuple[float, float, float, float], least: float, wrong: str) -> Image.Image:
        """Väntar tills det som gjordes syns i rutan."""
        for now in self.views(25):
            if (how := differs(before, now, box)) >= least:
                break
        self.keep(name, now)
        print(f"    {name}: skillnad {how:.1f}, ska vara minst {least}, {self.waited()}", flush=True)
        if how < least:
            raise Failure(f"{wrong}\n{self.log()[-1500:]}")
        return now

    def returns(self, name: str, was: Image.Image, box: tuple[float, float, float, float], most: float, wrong: str) -> Image.Image:
        """Väntar tills rutan ser ut som förut igen. Den första bilden som skiljer sig räcker inte: då kan något vara halvvägs."""
        for now in self.views(40):
            if (how := differs(was, now, box)) <= most:
                break
        self.keep(name, now)
        print(f"    {name}: skillnad {how:.1f} mot förut, får vara högst {most}, {self.waited()}", flush=True)
        if how > most:
            raise Failure(f"{wrong}\n{self.log()[-1500:]}")
        return now

    def next_frame(self, before: Image.Image) -> Image.Image:
        """Nästa bild som spelet har ritat. Det kan ta flera sekunder, och två bilder av samma bildruta säger inget om vad som rör sig."""
        end = time.monotonic() + 20 * patience
        while ImageChops.difference(before, now := self.look()).getbbox() is None and time.monotonic() < end:
            time.sleep(0.5)
        return now

    def still(self) -> Image.Image:
        """Väntar tills kartan har rullat färdigt efter ett finger: tre bildrutor i rad med den på samma plats."""
        frames = [self.look()]
        for _ in range(60):
            frames = [*frames[-2:], self.next_frame(frames[-1])]
            if len(frames) == 3 and all(moved(frames[0], later)[:2] == (0, 0) for later in frames[1:]):
                return frames[-1]
        raise Failure("kartan slutade aldrig rulla")

    def sets_off(self, before: Image.Image) -> None:
        """
        Väntar tills kartan har börjat följa fingrarna. Spelet läser ett finger som kommer ner per bildruta, så med två fingrar går kartan
        först i den tredje. När en bildruta tar flera sekunder hinner still() annars se tre bilder av en karta som inte har rört sig än.
        """
        for now in self.views(40):
            if moved(before, now)[:2] != (0, 0):
                return

    def stands(self, when: str, start: Image.Image, now: Image.Image) -> tuple[int, int]:
        """Säger var kartan står, och skriver det för den som bara har loggen."""
        x, y, how = moved(start, now)
        print(f"    {when}: kartan står {x}, {y} enheter från där den började (bilderna skiljer {how:.1f} när de läggs så; under 12 är samma gård)", flush=True)
        return x, y

    def go_home(self, start: Image.Image) -> None:
        """
        Kartan rullar vidare när ett finger släpper den, och hur långt beror på hur bildrutorna faller. I en halv bild i sekunden stod
        den mer än hundra enheter fel i två varv av fjorton, och då klickar musen bredvid stugan. H ställer den där matchen började.
        """
        self.stands("efter fingrarna", start, self.still())
        shell("input keyevent KEYCODE_H")
        for now in self.views(40):
            if max(map(abs, moved(start, now)[:2])) <= 8:
                break
        if max(map(abs, self.stands("efter H", start, now))) > 8:
            self.keep("inte-hemma", now)
            raise Failure(f"tangenten H ställde inte kartan på gården\n{self.log()[-1500:]}")

    def tell(self, line: str) -> None:
        self.told.append(line)
        print(line, flush=True)

    def news(self) -> str:
        """Vad frågan om en ny version gav (NewVersion.cs)."""
        found = re.findall(r"Nya versioner: (.*)", self.log())
        return found[-1].strip() if found else ""

    def meter(self) -> str:
        found = re.findall(r"Mätare: (.*)", self.log())
        return found[-1] if found else ""

    def ground(self) -> str:
        """Vad spelet säger om den målade marken (game/View/PaintedGround.cs): hur mycket den skiljer, eller att den inte fungerar här."""
        found = re.findall(r"(Den målade marken .*)", self.log())
        return " ".join(line.strip() for line in found) or "Spelet säger inget om den målade marken."


def spot(x: float, y: float) -> tuple[int, int]:
    """En punkt i gränssnittets enheter, som i Regi.cs, i skärmens punkter."""
    one = WIDTH / 1280 * SCALE
    return round(x * one), round(y * one)


def tap(x: float, y: float) -> None:
    shell("input tap {} {}".format(*spot(x, y)))


def drag(x: float, y: float, to_x: float, to_y: float, ms: int) -> None:
    shell("input swipe {} {} {} {} {}".format(*spot(x, y), *spot(to_x, to_y), ms))


def differs(a: Image.Image, b: Image.Image, box: tuple[float, float, float, float]) -> float:
    """Hur olika en ruta (i gränssnittets enheter) är i två bilder, i medel, 0 till 255."""
    area = (*spot(*box[:2]), *spot(*box[2:]))
    return sum(ImageStat.Stat(ImageChops.difference(a.crop(area), b.crop(area))).mean) / 3


def moved(start: Image.Image, now: Image.Image) -> tuple[int, int, float]:
    """
    Hur långt kartan står från där den stod i start, åt höger och nedåt, i gränssnittets enheter. Bara ur bilderna, så att det går
    med vilken version av spelet som helst: de läggs på varandra i åttondels storlek och provas fram, på åtta enheter när. Sist hur
    olika de är när de ligger som bäst: 3 till 12 för samma gård, 15 och uppåt när något ligger över den, och då säger platsen ingenting.
    """
    step = 8
    area = (*spot(*MAP[:2]), *spot(*MAP[2:]))
    wide, high = (MAP[2] - MAP[0]) // step, (MAP[3] - MAP[1]) // step
    a, b = (i.crop(area).convert("L").resize((wide, high), Image.Resampling.BOX) for i in (start, now))
    best = (256.0, 0, 0)
    # Högst två tredjedelar bort: så mycket måste de ha gemensamt för att det ska gå att säga något.
    for y in range(-high * 2 // 3, high * 2 // 3 + 1):
        for x in range(-wide * 2 // 3, wide * 2 // 3 + 1):
            shared = (max(0, -x), max(0, -y), min(wide, wide - x), min(high, high - y))
            there = (shared[0] + x, shared[1] + y, shared[2] + x, shared[3] + y)
            how = ImageStat.Stat(ImageChops.difference(a.crop(shared), b.crop(there))).mean[0]
            if how < best[0]:
                best = (how, x, y)
    return best[1] * step, best[2] * step, best[0]


class Fingers:
    """
    Fingrar som kärnan ser dem: händelserna skrivs till pekskärmens enhet, och går sedan hela vägen genom Android som på en riktig
    platta. De darrar en punkt eller två, trycker olika hårt, och det andra fingret kommer ner en stund efter det första. input tap gör
    inget av det, och kan bara ett finger.
    """
    SLOT, MAJOR, X, Y, TRACK, PRESSURE = 0x2F, 0x30, 0x35, 0x36, 0x39, 0x3A
    BEAT = 0.016  # så ofta säger en vanlig pekskärm till

    def __init__(self) -> None:
        def size(what: str, part: str) -> int:
            return int(re.search(what + r".*max (\d+)", part)[1])

        # Emulatorn har en pekskärm för varje bildskärm den kan ha. Den första är den som syns.
        screens = [part for part in shell("getevent -pl").split("add device ") if "ABS_MT_POSITION_X" in part and "ABS_MT_TRACKING_ID" in part]
        if not screens:
            raise Failure("emulatorn har ingen pekskärm")
        part = min(screens, key=lambda p: [int(n) for n in re.findall(r"_(\d+)\"", p)])
        self.width, self.height = size("ABS_MT_POSITION_X", part), size("ABS_MT_POSITION_Y", part)
        self.has = {code for code, name in ((self.PRESSURE, "ABS_MT_PRESSURE"), (self.MAJOR, "ABS_MT_TOUCH_MAJOR")) if name in part}
        self.screen = [int(n) for n in re.search(r"Physical size: (\d+)x(\d+)", shell("wm size")).groups()]
        turned = int(re.search(r"mCurrentRotation=(?:ROTATION_)?(\d+)", shell("dumpsys window displays"))[1])
        self.turned = turned // 90 if turned > 3 else turned
        self.count, self.chance = 0, random.Random(1958)
        node = re.search(r"/dev/input/event\d+", part)[0]
        self.pipe = subprocess.Popen([str(SDK / "platform-tools" / "adb"), "shell", "-T", f"dd of={node} bs=24 conv=notrunc 2>/dev/null"], stdin=subprocess.PIPE)
        time.sleep(1.5 * patience)

    def raw(self, x: float, y: float) -> tuple[int, int]:
        """En punkt på skärmen som den syns, i pekskärmens egna mått. Den vrider sig inte när bilden gör det."""
        wide, high = self.screen
        if self.turned == 1:
            x, y = wide - y, x
        elif self.turned == 3:
            x, y = y, high - x
        return round(x / wide * self.width), round(y / high * self.height)

    def frame(self, fingers: dict[int, tuple[float, float] | None], new: int = -1) -> None:
        """Ett besked från skärmen: var varje finger är, i skärmens punkter, eller None för det som lyfts. new kommer ner just nu."""
        events = []
        for finger, at in fingers.items():
            events.append((3, self.SLOT, finger))
            if at is None:
                events.append((3, self.TRACK, -1))
                continue
            if finger == new:
                self.count += 1
                events.append((3, self.TRACK, self.count))
            x, y = self.raw(at[0] + self.chance.uniform(-1.5, 1.5), at[1] + self.chance.uniform(-1.5, 1.5))
            events += [(3, self.X, x), (3, self.Y, y)]
            events += [(3, code, self.chance.randint(*least)) for code, least in ((self.PRESSURE, (40, 70)), (self.MAJOR, (6, 11))) if code in self.has]
        self.pipe.stdin.write(b"".join(struct.pack("<qqHHi", 0, 0, *event) for event in (*events, (0, 0, 0))))
        self.pipe.stdin.flush()
        time.sleep(self.BEAT)

    def tap(self, x: float, y: float) -> None:
        at = spot(x, y)
        self.frame({0: at}, new=0)
        for _ in range(5):
            self.frame({0: at})
        self.frame({0: None})

    def slide(self, *ways: tuple[tuple[float, float], tuple[float, float]]) -> None:
        """Ett finger för varje väg, från och till. De kommer ner efter varandra, stannar innan de släpper, och släpper efter varandra."""
        paths = [(spot(*a), spot(*b)) for a, b in ways]
        down: dict[int, tuple[float, float]] = {}
        for finger, (start, _) in enumerate(paths):
            down[finger] = start
            self.frame(down, new=finger)
            for _ in range(4):
                self.frame(down)
        for step in range(1, 41):
            part = min(1.0, step / 30)
            self.frame({finger: (a[0] + (b[0] - a[0]) * part, a[1] + (b[1] - a[1]) * part) for finger, (a, b) in enumerate(paths)})
        for finger in reversed(down):
            self.frame({finger: None})

    def close(self) -> None:
        self.pipe.stdin.close()
        self.pipe.wait(30)


class Mouse:
    """En mus med tre knappar och hjul, som Android tror är en riktig med Bluetooth."""

    LEFT, RIGHT = 1, 2
    SPEED = -7             # pekarens fart i Androids inställningar, -7 till 7. Så långsam tar den inga skutt
    GAIN = 2 ** (SPEED / 4)  # så många punkter flyttas pilen för varje steg musen säger (VelocityControl i Android)
    HUNG = "Input Dispatcher State at time of last ANR"
    SHAPE = [0x05, 1, 0x09, 2, 0xA1, 1, 0x09, 1, 0xA1, 0, 0x05, 9, 0x19, 1, 0x29, 3, 0x15, 0, 0x25, 1, 0x95, 3, 0x75, 1, 0x81, 2, 0x95, 1, 0x75, 5, 0x81, 3,
             0x05, 1, 0x09, 0x30, 0x09, 0x31, 0x09, 0x38, 0x15, 0x81, 0x25, 0x7F, 0x75, 8, 0x95, 3, 0x81, 6, 0xC0, 0xC0]

    def __init__(self) -> None:
        self.hid = subprocess.Popen([str(SDK / "platform-tools" / "adb"), "shell", "hid -"], stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
        self.held = 0
        self.say(command="register", name="Provmus", vid=0x046D, pid=0xC077, bus="bluetooth", descriptor=self.SHAPE)
        time.sleep(4 * patience)

    def say(self, **what) -> None:
        self.hid.stdin.write(json.dumps({"id": 1, **what}).encode())
        self.hid.stdin.flush()

    def report(self, x: int = 0, y: int = 0, wheel: int = 0, rest: float = 0.03) -> None:
        self.say(command="report", report=[self.held, x & 255, y & 255, wheel & 255])
        # Väntan räknas inne i Android: stegen kommer i klump dit, och utan den ser det ut som en mus som rörs mycket fort.
        self.say(command="delay", duration=round(rest * 1000))
        time.sleep(rest)

    @staticmethod
    def place() -> tuple[float, float] | None:
        """
        Var pilen är, enligt den senaste händelsen som Android skickade till spelet. Sist i svaret ligger en bild från när ett program inte
        svarade på fem sekunder. Åldrarna där är desamma för alltid, så den som går på dem kan få en plats som pilen lämnade för länge sedan.
        """
        now = shell("dumpsys input").split(Mouse.HUNG)[0]
        seen = [(int(m[1]), n, float(m[2]), float(m[3])) for n, m in
                enumerate(re.finditer(r"eventTime=(\d+),.*xCursorPosition=([\d.]+), yCursorPosition=([\d.]+)", now))]
        return max(seen)[2:] if seen else None

    @staticmethod
    def hung() -> str:
        """Vad Android skrev om ett program svarade för sent, annars tomt."""
        _, there, then = shell("dumpsys input").partition(Mouse.HUNG)
        why = re.search(r"Reason: (?:\w+ )?(\S+).*?Waited (\d+)ms", then) if there else None
        return f"Android fick vänta {int(why[2]) / 1000:.0f} s på {why[1]}" if why else ""

    def rests(self, before: tuple[float, float] | None) -> tuple[float, float] | None:
        """
        Var pilen stannar efter en knuff från before. På en lastad maskin kommer knuffen fram först efter en stund, och den som frågar för
        tidigt får veta var pilen var. Rättar man det en gång till far pilen förbi, och förbi igen på vägen tillbaka.
        """
        end, last = time.monotonic() + 15 * patience, None
        while True:
            time.sleep(0.3 * patience)
            here = self.place()
            late = time.monotonic() > end
            if here and here == last and (here != before or late) or late and here is None:
                return here
            last = here

    def go(self, x: int, y: int) -> None:
        """Flyttar pilen dit. Den som rör en mus fort får pilen att gå längre, så hur långt ett steg räcker vet man först efteråt."""
        end, way, here = time.monotonic() + 60 * patience, [], self.place()
        while True:
            if here and abs(here[0] - x) <= 5 and abs(here[1] - y) <= 5:
                return
            if time.monotonic() > end:
                raise Failure(f"musens pil kom inte fram till {x}, {y}. Den gick " + ", ".join(f"{a:.0f},{b:.0f}" if a else "?" for a, b in way) + f". {self.hung()}")
            self.push(*((x - here[0]) / self.GAIN, (y - here[1]) / self.GAIN) if here else (8, 8))
            here = self.rests(here)
            way.append(here or (None, None))

    def push(self, x: float, y: float) -> None:
        # Kommer stegen i klump lägger Android på fart, och pilen går upp till tre gånger så långt. Halva vägen i taget kommer man ändå
        # alltid närmare. Det sista går i ett enda steg: en mus som har legat still får ingen fart, så då stämmer det på punkten.
        near = max(abs(x), abs(y)) <= 120
        count = 1 if near else round(max(abs(x), abs(y)) / 16)
        if not near:
            x, y = x / 2, y / 2
        for i in range(1, count + 1):
            self.report(round(x * i / count) - round(x * (i - 1) / count), round(y * i / count) - round(y * (i - 1) / count), rest=0.012)

    def press(self, button: int, to: tuple[int, int] | None = None) -> None:
        self.held = button
        self.report(rest=0.2)
        if to:
            self.go(*to)
        self.held = 0
        self.report(rest=0.3)

    def wheel(self, steps: int) -> None:
        for _ in range(abs(steps)):
            self.report(wheel=1 if steps > 0 else -1, rest=0.15)

    def close(self) -> None:
        self.hid.stdin.close()
        self.hid.wait(30)


# ---- Proven ----

def install(apk: Path) -> None:
    said = adb("install", "-r", str(apk), seconds=300)
    if "Success" not in said:
        raise Failure(f"{apk.name} gick inte att installera: " + said.strip()[-400:])


def try_the_real_one(apk: Path, folder: Path) -> list[str]:
    """Plattans egen apk: godtar den nyaste Android filen, och startar spelet? Svarar med raden till rapporten."""
    emulator(NEWEST, "riktig")
    try:
        install(apk)
        game = Game(folder)
        shell("settings put secure immersive_mode_confirmations confirmed")
        game.start("--meny")
        took = game.shown(600)
        game.picture("riktig-meny")
        game.tell(f"Plattans egen apk går att installera i Android {shell('getprop ro.build.version.release').strip()}, och menyn syns efter {took:.0f} s")
        return game.told
    finally:
        stop()


def free() -> tuple[int, int]:
    """Så många MB Android kan ge bort just nu, och så många det finns."""
    said = shell("cat /proc/meminfo")
    return tuple(int(re.search(rf"{what}:\s+(\d+)", said)[1]) // 1024 for what in ("MemAvailable", "MemTotal"))


def try_memory(apk: Path, folder: Path) -> list[str]:
    """
    Räcker minnet på en platta med 4 GB till den längsta matchen, och hur mycket är över? Emulatorn ritar på datorns sida, så bilderna
    ligger inte i plattans minne som de gör på en riktig. I stället läggs lika många MB slump där, som inte går att packa ihop. Sedan läggs
    mer dit tills Android stänger spelet: det är marginalen, till för andra appar och för det som tillverkaren har lagt till.
    """
    emulator(CROWDED, "minnet", SMALL)
    try:
        root()
        install(apk)
        game = Game(folder)
        shell("settings put secure immersive_mode_confirmations confirmed; mkdir -p /mnt/barlast; mount -t tmpfs -o size=4G tmpfs /mnt/barlast")
        game.tell(f"Android {shell('getprop ro.build.version.release').strip()} med Googles tjänster: {free()[0]} av {free()[1]} MB är lediga innan spelet startar")
        for kind, light in ("Lätta", "ja"), ("Fulla", "nej"):
            game.start(*LONGEST, f"--latta-bilder={light}")
            game.shown(1200)
            game.until("att den långa matchen ska ha gått tre minuter", lambda: game.log().count("Mätare:") >= 3, 1200)
            game.sound()
            game.picture(f"minnet-{kind.lower()}")
            print("\n".join("    " + line[:300] for line in game.log().splitlines() if "Mätare:" not in line), flush=True)
            pictures = int(re.search(r"Bilder (\d+) MB", game.meter())[1])
            used = int(re.search(r"TOTAL(?: PSS:)?\s+(\d+)", shell(f"dumpsys meminfo {APP}"))[1]) // 1024
            game.tell(f"{kind}: spelet tar {used} MB och bilderna {pictures} till. {free()[0]} MB är lediga utan bilderna. {game.meter()}")
        if pictures < 450:
            raise Failure(f"bara {pictures} MB bilder: det är inte den längsta matchen som syns")
        runs = shell(f"pidof {APP}").strip()
        spare = -1
        for extra in range(0, SMALL // 2, 100):
            shell(f"dd if=/dev/urandom of=/mnt/barlast/{extra} bs=1048576 count={100 if extra else pictures}", seconds=300)
            time.sleep(10 * patience)
            lives = shell(f"pidof {APP}").strip() == runs
            print(f"    bilderna och {extra} MB till: {free()[0]} MB lediga, spelet {'går' if lives else 'är stängt'}", flush=True)
            if not lives:
                break
            spare = extra
        if spare < 0:
            raise Failure("4 GB räcker inte till den längsta matchen med hela bilder")
        game.tell(f"Med hela bilder klarar spelet {spare} MB till")
        return game.told
    finally:
        stop()


def try_out(apk: Path, folder: Path) -> list[str]:
    """Menyn, en gård, fingret, musen, bakåtknappen och hemknappen. Svarar med raderna till rapporten."""
    folder.mkdir(parents=True, exist_ok=True)
    game = Game(folder)
    root()
    swedish()
    install(apk)
    shell(f"rm -rf {FILES}/spara; settings put system pointer_speed {Mouse.SPEED}; settings put secure immersive_mode_confirmations confirmed")
    game.tell(f"Android {shell('getprop ro.build.version.release').strip()}, {shell('wm size').split()[-1]} punkter, {os.path.getsize(apk) / 1e6:.0f} MB apk")
    try_fingers(game)
    game.tell(f"Som en kompis startar det: {game.ground()}")
    # Matchen den spelade ska inte stå under Fortsätt i menyn här nedanför.
    shell(f"am force-stop {APP}; rm -rf {FILES}/spara")

    # Som när en ny utgåva finns: svaret kommer härifrån i stället för från GitHub, och datorn heter 10.0.2.2 i emulatorn.
    with release("9.9.9") as port:
        game.start("--meny", f"--utgavor=http://10.0.2.2:{port}/")
        game.tell(f"Menyn syns efter {game.shown():.0f} s")
        game.until("att spelet ska säga att en ny version finns", lambda: "9.9.9 finns" in game.news(), 60)
        game.pause(3)
    menu = game.picture("meny")
    game.tell("Menyn säger till när det finns en nyare version med en apk")
    tap(*NEW_GAME)
    page = game.answers("nytt-spel", menu, MAP, 15, "ett tryck på Nytt spel gjorde ingenting")
    shell("input keyevent BACK")
    game.answers("bakat", page, MAP, 15, "bakåtknappen gick inte tillbaka till menyn")
    game.tell("Ett finger öppnar Nytt spel, och bakåtknappen går tillbaka")

    # Skärmtangentbordet täcker nedre halvan, och där är inbjudan: bilden ska flytta sig upp (ScreenKeyboard.cs).
    game.start("--meny=flera")
    game.shown()
    tap(*NAME_FIELD)
    time.sleep(2 * patience)
    shell("input text Platta")
    time.sleep(patience)
    game.picture("tangentbord-namnet")
    shell("input keyevent BACK")
    time.sleep(2 * patience)
    tap(*INVITE_FIELD)
    time.sleep(3 * patience)
    shell("input text 192.168.1.20")
    time.sleep(2 * patience)
    game.picture("tangentbord-inbjudan")
    game.sound()

    game.start("--karta=grannarna", "--snabbstart", "--bara-bodarna", "--fro=13", "--timme=dag")
    game.tell(f"En gård syns efter {game.shown():.0f} s")
    empty = game.picture("gard")
    tap(*COTTAGE)
    chosen = game.answers("finger-stugan", empty, PANEL, 5, "ett tryck på stugan valde den inte")
    tap(*FIELD)
    page = game.answers("finger-marken", chosen, PANEL, 5, "ett tryck på tom mark släppte inte stugan")
    tap(*STOCK_TAB)
    page = game.answers("finger-forradsfliken", page, PANEL, 5, "ett tryck på förrådsfliken öppnade den inte")
    tap(*BUILD_TAB)
    game.answers("finger-byggfliken", page, PANEL, 5, "ett tryck på byggfliken öppnade den inte")
    placed = builds(game, "finger", tap)
    # Står huset där är verktyget borta, och då öppnar bakåtknappen menyn. Annars hade den bara lagt undan verktyget.
    shell("input keyevent BACK")
    game.answers("bakat-oppnar-menyn", placed, GAME_MENU, 15, "bocken ställde inte ut huset")
    shell("input keyevent BACK")
    still = game.returns("bakat-stanger-menyn", empty, GAME_MENU, 30, "bakåtknappen stängde inte menyn")
    drag(*FIELD, FIELD[0] - 200, FIELD[1] + 120, 700)
    away = game.answers("finger-flyttar-kartan", still, MAP, 12, "ett finger som drog flyttade inte kartan")
    drag(FIELD[0] - 200, FIELD[1] + 120, *FIELD, 700)
    game.answers("finger-flyttar-tillbaka", away, MAP, 12, "ett finger som drog åt andra hållet flyttade inte kartan")
    game.sound()
    game.tell("Ett finger väljer stugan, släpper den, byter flik, flyttar ett hus och ställer ut det med bocken, och drar kartan. Bakåtknappen öppnar och stänger menyn")

    game.go_home(empty)
    try_mouse(game, empty)

    before = game.still()
    shell("input keyevent HOME")
    game.until("att matchen ska sparas när spelet läggs i bakgrunden", lambda: "/spara/lamnad.hkr" in game.log(), 60)
    shell(f"am start -n {APP}/com.godot.game.GodotApp")
    time.sleep(6 * patience)
    game.sound()
    back = game.picture("tillbaka-efter-hemknappen")
    # Matchen är pausad nu, och lapparna Paus och Sparat ligger överst på kartan. Under dem ska bara folket ha hunnit gå.
    how = differs(before, back, UNDER_NOTES)
    game.tell(f"Efter hemknappen skiljer kartan {how:.1f} mot strax före, får vara högst 8")
    if how > 8:
        raise Failure("kartan såg inte ut som förut efter hemknappen")
    game.tell("Hemknappen sparar matchen, och spelet finns kvar när man kommer tillbaka")
    try_leaving(game)
    try_ground(game)
    return game.told


def try_ground(game: Game) -> None:
    """
    Samma gård med marken som förut och med den målade marken: ser den likadan ut, och går det fortare? Emulatorn ritar på processorn, så
    talen säger bara åt vilket håll det går. Den som inte fungerar här faller inte provet, för då ritar spelet som förut och säger det.
    """
    seen = {}
    for way, name in ("nej", "som förut"), ("ja", "målad"):
        game.start("--karta=grannarna", "--snabbstart", "--bara-bodarna", "--fro=13", "--timme=dag", f"--malad-mark={way}")
        game.shown()
        # Den första minuten är också starten. Den andra är bara gården.
        game.until("att gården ska ha gått två minuter", lambda: game.log().count("Mätare:") >= 2, 240)
        game.sound()
        seen[way] = game.picture(f"marken-{name.replace(' ', '-')}")
        game.tell(f"Marken {name}: {game.meter().split(' Platta:')[0]}" + (f" {game.ground()}" if way == "ja" else ""))
    x, y, how = moved(seen["nej"], seen["ja"])
    game.tell(f"Gården med den målade marken mot som förut: kartan står {x}, {y} enheter isär, och bilderna skiljer {how:.1f} (under 12 är samma gård; folket har hunnit gå)")


# ---- Den som ångrar sig medan spelet startar ----

DRAWS = "OnGodotMainLoopStarted"
# Var i starten knappen trycks, sagt av loggen, och hur många sekunder senare. Fönstret syns (OnResume) några sekunder innan motorn är
# igång, och det längsta steget är spelets eget: bilder, texter och menyn läses in i en enda bildruta (READS säger att det börjar).
SEEN, READS = "OnResume", "OpenGL API"
LEAVES = [
    # (vad det heter, efter vad i loggen, sekunder efter det, tillbaka efter så många sekunder, eller 0: när spelet har startat i bakgrunden)
    ("hem-nar-fonstret-syns", SEEN, 0, 0),
    ("hem-efter-1-s", "", 1, 0),
    ("hem-efter-3-s", "", 3, 0),
    ("hem-efter-6-s", "", 6, 0),
    ("hem-och-strax-tillbaka", READS, 0.5, 2),
    ("hem-i-menyn", DRAWS, 12, 3),
]


def players() -> list[str]:
    """Spelets ljud, som Android ser det: started medan det spelar, också när spelet bara spelar tystnad, och paused när motorn har pausat det."""
    pid = shell(f"pidof {APP}").strip()
    return re.findall(rf"AudioPlaybackConfiguration .*?u/pid:\d+/{pid}\b.*?state:(\w+)", shell("dumpsys audio")) if pid else []


def black(image: Image.Image) -> bool:
    return max(ImageStat.Stat(image).mean) < 8


# Som ett tryck på hallonet: med ljud, och utan att säga något till spelet. Finns det redan kommer det fram igen.
LAUNCH = f"am start -a android.intent.action.MAIN -c android.intent.category.LAUNCHER -n {APP}/com.godot.game.GodotApp"


def launch() -> None:
    shell(LAUNCH)


def in_front() -> bool:
    return APP in "".join(re.findall(r"ResumedActivity.*", shell("dumpsys activity activities")))


# En ruta som lägger sig över spelet utan att täcka det, så att det står pausat men fortfarande ritar.
OVER = "am start -a android.settings.panel.action.VOLUME"


def try_unwanted(game: Game, args: str = "") -> list[str]:
    """
    Något annat tas fram innan spelet har ritat något: då kastar motorn beskedet att det har lämnats, och startar ändå. På en telefon
    räcker det att byta app direkt efter trycket på hallonet, för den gamla appen får rita så länge bytet syns. Här läggs en ruta över
    i stället, lite senare för varje gång, och sedan trycks hemknappen. Svarar med det som var fel: det ska vara tyst, och höras igen.
    """
    wrong = []
    for wait in (0, 0.2, 0.4, 0.7, 1):
        shell(f"am force-stop {APP}")
        time.sleep(1)
        adb("logcat", "-c")
        shell(f"{LAUNCH}{args} & sleep {wait}; {OVER}; wait")
        end = time.monotonic() + 45 * patience
        while DRAWS not in game.log() and time.monotonic() < end:
            time.sleep(1)
        time.sleep(4 * patience)
        shell("input keyevent HOME")
        time.sleep(4 * patience)
        heard, log = "+".join(players()) or "inget", game.log()
        steps = " ".join(re.findall(r"OnResume|OnPause|OnStop|OpenGL API|OnGodotMainLoopStarted", log))
        away = not in_front()
        launch()
        time.sleep(12 * patience)
        again = "+".join(players()) or "inget"
        alive = "" if shell(f"pidof {APP}").strip() else " SPELET ÄR DÖTT."
        print(f"    en ruta {wait} s efter trycket och sedan hem: ljudet {heard}, och {again} när spelet är framme igen.{alive} ({steps}) {' '.join(re.findall(r'(?:Ljudet|Skärmen): .*', game.log()))}", flush=True)
        if "started" in heard and away:
            wrong.append(f"en ruta {wait} s efter trycket: ljudet spelade fast spelet inte var framme")
        if "started" not in again:
            wrong.append(f"en ruta {wait} s efter trycket: ljudet kom inte tillbaka")
    return wrong


def try_leaving(game: Game) -> None:
    """
    Den som startar spelet och ångrar sig: hemknappen i olika skeden av starten, och bakåtknappen. När spelet inte är framme ska det vara
    tyst, och när det tas fram igen ska det synas och höras. Båda har gått sönder på en telefon (docs/beslut.md, 29 december 2026).
    """
    wrong = try_unwanted(game)
    for name, after, wait, away in LEAVES:
        shell(f"am force-stop {APP}")
        time.sleep(1)
        adb("logcat", "-c")
        launch()
        if after:
            shell(f"for i in $(seq 1 600); do logcat -d | grep -q '{after}' && break; sleep 0.05; done", seconds=180)
        time.sleep(wait)
        shell("input keyevent HOME")
        left, heard, started = time.monotonic(), [], 0.0
        while (gone := time.monotonic() - left) < (away or 45 * patience):
            heard.append((round(gone), "+".join(players()) or "inget"))
            started = started or (gone if DRAWS in game.log() else 0)
            if not away and started and gone > started + 10:
                break
            time.sleep(1)
        ends = heard[-1][1] if heard else "inget"
        changes = [f"{at} s {how}" for i, (at, how) in enumerate(heard) if i == 0 or heard[i - 1][1] != how]
        print(f"    {name}: ljudet efter hemknappen: {', '.join(changes)}. Spelet hade startat efter {started:.0f} s", flush=True)
        if not away and "started" in ends:
            wrong.append(f"{name}: ljudet spelade fast spelet inte var framme")
        launch()
        back, shows, now = time.monotonic(), False, None
        while not shows and time.monotonic() - back < 60 * patience:
            time.sleep(1)
            now = game.look()
            shows = DRAWS in game.log() and in_front() and not black(now) and not game.is_splash(now)
        took = time.monotonic() - back
        time.sleep(8 * patience)  # vakten hämtar om ytan efter två sekunder, och då får inget bli sämre
        now = game.picture(name)
        sounds = "+".join(players()) or "inget"
        print(f"    {name}: tillbaka, {'syns' if shows else 'SYNS INTE'} efter {took:.0f} s, ljusast {max(ImageStat.Stat(now).mean):.0f}, ljudet {sounds}", flush=True)
        for line in re.findall(r"(?:Ljudet|Skärmen): .*", game.log()):
            print(f"        {line}", flush=True)
        if not shows or black(now):
            wrong.append(f"{name}: skärmen var svart när spelet togs fram igen")
        elif "started" not in sounds:
            wrong.append(f"{name}: ljudet kom inte tillbaka")
        try:
            game.sound()
        except Failure as why:
            wrong.append(f"{name}: {str(why).splitlines()[0]}")
            print("\n".join([line for line in game.log().splitlines() if re.match(r"./(DEBUG|AndroidRuntime|libc|DOTNET|mono)", line)][:40]), flush=True)

    shell(f"am force-stop {APP}")
    adb("logcat", "-c")
    launch()
    for _ in range(3):
        time.sleep(2)
        shell("input keyevent BACK")
    game.shown()
    if black(game.picture("bakat-tre-ganger")):
        wrong.append("bakat: skärmen var svart efter bakåtknappen")
    if wrong:
        raise Failure("den som lämnar spelet medan det startar:\n" + "\n".join(wrong))
    shell(f"am force-stop {APP}")
    game.tell("Lämnas spelet medan det startar tystnar det, och det syns och hörs när det tas fram igen")


def try_start(apk: Path, folder: Path, both: bool) -> None:
    """Med both först utan vakten, för att se att provet hittar felen: det är vad som händer i en motor som ingen hjälper."""
    game = Game(folder)
    root()
    swedish()
    install(apk)
    shell("settings put secure immersive_mode_confirmations confirmed")
    if both:
        print("Utan vakten:", flush=True)
        for line in try_unwanted(game, " --esa command_line_params '--,--meny,--utan-vakt'"):
            print(f"    FELET SYNS: {line}", flush=True)
        print("Med vakten:", flush=True)
    try_leaving(game)


GITHUB = ("api.github.com", 443)


@contextlib.contextmanager
def way_to_github():
    """
    På Actions kommer emulatorn inte ut på nätet, varken spelet eller Androids egna verktyg: Connection refused. Men den når den här datorn,
    så det som ska till GitHub får gå den vägen. Bara vägen är en annan: spelet talar krypterat med GitHub själv och prövar GitHubs riktiga
    certifikat, som på en platta. Ger False när den här datorn inte heller når GitHub. Då säger svaret inget om spelet.
    """
    try:
        socket.create_connection(GITHUB, 10).close()
    except OSError as e:
        print(f"    Den här datorn når inte GitHub: {e}", flush=True)
        yield False
        return

    class Passes(socketserver.BaseRequestHandler):
        def handle(self) -> None:
            with socket.create_connection(GITHUB, 10) as out:
                back = threading.Thread(target=self.pump, args=(out, self.request), daemon=True)
                back.start()
                self.pump(self.request, out)
                back.join(30)

        @staticmethod
        def pump(source: socket.socket, target: socket.socket) -> None:
            with contextlib.suppress(OSError):
                while said := source.recv(65536):
                    target.sendall(said)
                target.shutdown(socket.SHUT_WR)

    server = socketserver.ThreadingTCPServer(("127.0.0.1", 0), Passes)
    server.daemon_threads = True
    threading.Thread(target=server.serve_forever, daemon=True).start()
    rule = f"OUTPUT -p tcp --dport 443 -j DNAT --to-destination 10.0.2.2:{server.server_address[1]}"
    try:
        if said := shell(f"iptables -t nat -A {rule}").strip():
            raise Failure("det gick inte att visa vägen till GitHub: " + said)
        yield True
    finally:
        shell(f"iptables -t nat -D {rule}")
        server.shutdown()
        server.server_close()


@contextlib.contextmanager
def release(version: str):
    """Svarar som GitHub om den senaste utgåvan, på en ledig port som bara den här datorn når."""
    said = json.dumps({"tag_name": f"v{version}", "assets": [{"name": f"Hallonkriget-{version}-android.apk"}]}).encode()

    class Answer(http.server.BaseHTTPRequestHandler):
        def do_GET(self) -> None:
            self.send_response(200)
            self.send_header("Content-Length", str(len(said)))
            self.end_headers()
            self.wfile.write(said)

        def log_message(self, *_) -> None:
            pass

    server = http.server.ThreadingHTTPServer(("127.0.0.1", 0), Answer)
    threading.Thread(target=server.serve_forever, daemon=True).start()
    try:
        yield server.server_port
    finally:
        server.shutdown()
        server.server_close()


def try_fingers(game: Game) -> None:
    """Som när någon har fått spelet: hallonet, Nytt spel, Starta, och sedan kartan med fingrarna."""
    with way_to_github() as open_way:
        game.start()
        game.shown()
        print("    " + next(iter(re.findall(r"Hallonkriget \d.*", game.log())), "spelet säger inte vad det är"), flush=True)
        # Spelet ger upp efter tio sekunder. 404 är också ett svar: då finns ingen utgåva än.
        game.until("att spelet ska få svar på om det finns en ny version", lambda: game.news() != "", 60)
        game.tell(f"Den riktiga frågan till GitHub om en ny version gav: {game.news()}")
        if open_way and "Success" not in game.news():
            raise Failure("den här datorn når GitHub, men spelet på Android gör det inte: då säger det aldrig till om en ny version")
    fingers = Fingers()
    try:
        menu = game.picture("kompis-menyn")
        fingers.tap(*NEW_GAME)
        page = game.answers("kompis-nytt-spel", menu, MAP, 15, "ett finger på Nytt spel gjorde ingenting")
        fingers.tap(*START)
        game.until("att gården ska komma efter Starta", lambda: differs(page, game.look(), PANEL) > 15, 180)
        # Kameran visar hallonsnåret i drygt fyra sekunder och går sedan hem. En långsam emulator behöver minst tolv bildrutor till det.
        time.sleep(6)
        farm = game.look()
        for _ in range(16):
            farm = game.next_frame(farm)
        farm = game.keep("kompis-gard", game.still())
        fingers.tap(*COTTAGE)
        chosen = game.answers("kompis-valjer-stugan", farm, PANEL, 5, "ett finger på stugan valde den inte")
        fingers.tap(*BUILD_TAB)
        game.answers("kompis-byggfliken", chosen, PANEL, 5, "ett finger på byggfliken öppnade den inte")
        placed = builds(game, "kompis", fingers.tap)
        # Står huset där är verktyget borta, och då öppnar bakåtknappen menyn. Annars hade den bara lagt undan verktyget.
        shell("input keyevent BACK")
        game.answers("kompis-menyn-i-matchen", placed, GAME_MENU, 15, "bocken ställde inte ut huset")
        shell("input keyevent BACK")
        game.returns("kompis-tillbaka", placed, GAME_MENU, 30, "bakåtknappen stängde inte menyn")
        slides(game, "kompis-ett-finger", (-150, 90), lambda: fingers.slide(((800, 200), (650, 290))))
        slides(game, "kompis-tva-fingrar", (150, -90), lambda: fingers.slide(((420, 420), (570, 330)), ((560, 480), (710, 390))))
        near = game.still()
        fingers.slide(((560, 300), (440, 300)), ((680, 300), (800, 300)))
        game.answers("kompis-nyper", near, MAP, 12, "två fingrar som drogs isär zoomade inte kartan")
        game.sound()
    finally:
        fingers.close()
    game.tell("Som en kompis, på svenska och med riktiga fingrar: menyn, Starta, väljer stugan, ställer ut ett hus, drar kartan med ett och två fingrar och nyper")


def builds(game: Game, name: str, touch) -> Image.Image:
    """
    Väljer det första huset i byggfliken, flyttar det med ett tryck på marken och ställer ut det med bocken. Var spelet lägger huset hör
    till spelet, och bocken följer med det, så den letas upp i bilden i stället för att stå här som en punkt.
    """
    touch(*FIRST_HOUSE)
    game.pause(3)
    first = game.tick(f"{name}-valjer-ett-hus", "ingen bock kom när huset valdes")
    touch(*PLOT)
    game.pause(3)
    then = game.tick(f"{name}-flyttar-huset", "bocken försvann när huset skulle flyttas")
    # Ligger PLOT på huset flyttar trycket ingenting (MapTools.IsOnHouse), och då är det punkten här som är fel.
    if max(abs(a - b) for a, b in zip(first, then)) < 25:
        raise Failure(f"ett tryck på marken flyttade inte huset: bocken är kvar vid {then}\n{game.log()[-1500:]}")
    touch(*then)
    game.pause(3)
    return game.picture(f"{name}-staller-ut-huset")


def tick_in(image: Image.Image) -> tuple[int, int] | None:
    """
    Mitten av knappen Bygg här, i gränssnittets enheter. Den är en ljus ruta av en knapps storlek över kartan med en grön bock i.
    Krysset bredvid är rött, tassen blå, och lapparna och bubblan är större.
    """
    one, small = WIDTH / 1280 * SCALE, 4
    left, top = round(MAP_LEFT * one), round(MAP_TOP * one)
    seen = image.crop((left, top, image.width, image.height)).reduce(small)
    wide, dots = seen.width, seen.tobytes()
    paper = bytearray(min(dots[i], dots[i + 1]) > 205 and dots[i + 2] > 180 for i in range(0, len(dots), 3))
    for start in range(len(paper)):
        if not paper[start]:
            continue
        paper[start], sheet = 0, [start]
        for at in sheet:
            x = at % wide
            for near in (at - 1 if x else -1, at + 1 if x < wide - 1 else -1, at - wide, at + wide):
                if 0 <= near < len(paper) and paper[near]:
                    paper[near] = 0
                    sheet.append(near)
        xs, ys = [at % wide for at in sheet], [at // wide for at in sheet]
        box = min(xs), min(ys), max(xs) + 1, max(ys) + 1
        if not all(KEY * 0.75 < side * small / one < KEY * 1.05 for side in (box[2] - box[0], box[3] - box[1])):
            continue
        inside = [dots[(y * wide + x) * 3:][:3] for y in range(box[1], box[3]) for x in range(box[0], box[2])]
        if sum(g > r + 8 and g > b + 25 for r, g, b in inside) > len(inside) * 0.03:
            return round((left + (box[0] + box[2]) / 2 * small) / one), round((top + (box[1] + box[3]) / 2 * small) / one)
    return None


def slides(game: Game, name: str, way: tuple[int, int], slide) -> None:
    """Följer kartan med fingrarna? Den rullar vidare en bit när de släpper, så den får gå längre men inte kortare än två tredjedelar av vägen."""
    before = game.still()
    slide()
    game.sets_off(before)
    now = game.keep(name, game.still())
    x, y = game.stands(name, before, now)
    if x * way[0] < way[0] ** 2 * 2 / 3 or y * way[1] < way[1] ** 2 * 2 / 3:
        raise Failure(f"{name}: kartan följde inte med. Den gick {x}, {y} och fingrarna {way[0]}, {way[1]}\n{game.log()[-3000:]}")


def try_mouse(game: Game, start: Image.Image) -> None:
    """Vänster, höger, hjul och drag med en mus. start är en bild av gården med kartan där den ska stå."""
    mouse = Mouse()
    try:
        x, y = spot(*COTTAGE)
        mouse.go(x, y)
        before = game.picture("mus-over-stugan")
        game.stands(f"musen är vid {mouse.place()}, stugan vid {(x, y)}", start, before)
        mouse.press(Mouse.LEFT)
        try:
            chosen = game.answers("mus-vanster", before, PANEL, 5, "musens vänsterknapp valde inte stugan")
        except Failure as why:
            # Provet faller ändå, men loggen ska säga om det var klicket som försvann, kartan som stod fel eller musen som inte hörs.
            now, near = game.look(), (COTTAGE[0] - 60, COTTAGE[1] - 50, COTTAGE[0] + 60, COTTAGE[1] + 50)
            game.stands("efter klicket som inte gav något", start, now)
            print(f"    Under pilen skiljer bilden {differs(start, now, near):.1f} från gården från början: under 30 är det stugan, närmare 100 ligger en ruta där", flush=True)
            mouse.press(Mouse.LEFT)
            time.sleep(20 * patience)
            how = differs(before, game.picture("mus-vanster-igen"), PANEL)
            raise Failure(f"{why}\nEtt klick till: panelen skiljer {how:.1f}. Musen är vid {mouse.place()}") from why
        mouse.press(Mouse.RIGHT)
        near = game.answers("mus-hoger", chosen, PANEL, 5, "musens högerknapp släppte inte stugan")
        game.stands("före hjulet", start, near)
        mouse.wheel(-4)
        game.answers("mus-hjulet", near, MAP, 12, "musens hjul zoomade inte")
        mouse.press(Mouse.LEFT, (x + 260, y + 160))
        game.picture("mus-drag")
        game.sound()
        game.tell("En mus väljer med vänster knapp, avbryter med höger, zoomar med hjulet och drar")
        if late := mouse.hung():
            game.tell(late)
    finally:
        mouse.close()


# Var saker är i try_out, i gränssnittets enheter: skärmen är 1113 gånger 668 med en plattas större gränssnitt.
MAP_LEFT, MAP_TOP, KEY = 288, 68, 58  # där kartan börjar, och så bred är knappen Bygg här (HandBar.Key)
PANEL, MAP, GAME_MENU = (11, 184, 267, 652), (334, 67, 824, 390), (590, 200, 775, 470)
UNDER_NOTES = (334, 150, 800, 390)  # kartan under lapparna som kommer när en match pausas och sparas
NEW_GAME, START = (144, 198), (911, 615)
COTTAGE, FIELD, PLOT = (701, 323), (928, 122), (690, 139)  # PLOT är tom mark ovanför stugan, i båda matcherna
BUILD_TAB, STOCK_TAB, FIRST_HOUSE = (48, 217), (111, 217), (40, 331)
NAME_FIELD, INVITE_FIELD = (646, 258), (700, 401)


def try_net(folder: Path, minutes: int) -> list[str]:
    """En match mellan en värd här, i datorns .NET, och en gäst i emulatorn, i Mono. Den som spelar på plattan byter program en stund."""
    import natprov

    class Guest(natprov.Peer):
        """Natprov på plattan. Loggen hämtas därifrån varje gång någon frågar."""

        def __init__(self, folder: Path, **args):
            self.label, self.game, self.process = "platta", Game(folder), self
            self.log, self.replay = folder / "platta.log", folder / "platta.hkr"
            shell(f"rm -f {FILES}/platta.log {FILES}/platta.hkr")
            self.game.start(*[f"--{k}={v}" for k, v in {**args, "logg": f"{FILES}/platta.log", "repris": f"{FILES}/platta.hkr"}.items()], scene="res://Net/Natprov.tscn")

        def lines(self, word):
            adb("pull", f"{FILES}/platta.log", str(self.log))
            return super().lines(word)

        def poll(self):
            return None if shell(f"pidof {APP}").strip() else 0

        def close(self):
            shell(f"am force-stop {APP}")

    folder.mkdir(parents=True, exist_ok=True)
    opts = argparse.Namespace(godot=os.environ["GODOT"], port=7958, minuter=minutes, takt=1, karta="grannarna", sikt=False, platser=False)
    last = minutes * 600
    host = natprov.Peer(opts, folder, "vard", "vard")
    peers = [host]
    try:
        natprov.wait("att värden öppnar porten", lambda: host.lines("REDO"), 60, peers)
        # 10.0.2.2 är datorn som emulatorn går på.
        guest = Guest(folder, roll="gast", namn="platta", port=opts.port, adress="10.0.2.2", minuter=minutes)
        peers.append(guest)
        natprov.wait("att matchen börjar", lambda: all(p.lines("START") for p in peers), 120 * patience, [host])
        natprov.wait("en tredjedel av matchen", lambda: guest.tick() >= last // 3, 60 * minutes * patience, peers)
        shell("input keyevent HOME")
        time.sleep(12)
        stopped = guest.tick()
        shell(f"am start -n {APP}/com.godot.game.GodotApp")
        natprov.wait("att matchen är slut", lambda: all(p.lines("KLART") for p in peers), 60 * (2 * minutes + 2) * patience, [host])
        for p in peers:
            p.sums_cache = p.sums()
        adb("pull", f"{FILES}/platta.hkr", str(guest.replay))
        count = natprov.compare(peers, last)
        code, text = natprov.compare_replays(host, guest)
        if code != 0:
            raise Failure("repriserna skiljer sig:\n" + text)
        came = [" ".join(line[1:]) for line in host.lines("TILLBAKA") + guest.lines("BESKED")]
        return [f"Matchen mot datorn: {count} kontrollsummor lika i .NET här och i Mono på Android, och repriserna lika. Vid tick {stopped} lades spelet i "
                f"bakgrunden i tolv sekunder. Gästen fick veta: {'; '.join(came) or 'ingenting'}. Mätt av gästen: {guest.measured()}"]
    except natprov.Failure as why:
        raise Failure(f"matchen mot datorn: {why}") from why
    finally:
        for p in peers:
            p.close()


def prove(apk: Path, folder: Path, problem: str) -> None:
    import exportera
    import utgava
    (folder / "prov-android.json").write_text(json.dumps({"godkant": not problem, "problem": problem, "sha256": utgava.checksum(apk),
                                                         "nyckel": exportera.certificate(apk, SDK), "system": "Android 12 i emulatorn"}, ensure_ascii=False), encoding="utf-8")


def main() -> int:
    global patience, WIDTH
    args = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    args.add_argument("vad", choices=["emulator", "prova", "starten", "natet", "riktig", "minnet"])
    args.add_argument("rest", nargs="*")
    args.add_argument("--tid", type=float, default=1, help="så många gånger längre tid får allt ta")
    args.add_argument("--bevis", type=Path, help="plattans apk ur samma bygge. Hur det gick skrivs i prov-android.json")
    args.add_argument("--minuter", type=int, default=3, help="hur lång matchen mot datorn är")
    args.add_argument("--bada", action="store_true", help="starten: först utan vakten i Foreground.cs, för att se att provet hittar felen")
    given = args.parse_args()
    patience, proof = given.tid, given.bevis and given.bevis.resolve()
    try:
        if given.vad == "emulator":
            emulator()
            return 0
        # Hela sökvägen: Godot byter mapp till game/ när det startar.
        folder = Path(given.rest[-1]).resolve()
        folder.mkdir(parents=True, exist_ok=True)
        if given.vad in ("riktig", "minnet"):
            (try_the_real_one if given.vad == "riktig" else try_memory)(Path(given.rest[0]), folder)
            return 0
        WIDTH = int(shell("wm size").split()[-1].split("x")[0])
        if given.vad == "starten":
            try:
                try_start(Path(given.rest[0]), folder, given.bada)
            finally:
                (folder / "logg.txt").write_text(adb("logcat", "-d"), encoding="utf-8")
            return 0
        told: list[str] = []
        try:
            if given.vad == "prova":
                told += try_out(Path(given.rest[0]), folder)
            root()
            told += try_net(folder / "natet", given.minuter)
            print(told[-1])
        finally:
            (folder / "svar.txt").write_text("\n".join(told) + "\n", encoding="utf-8")
            (folder / "logg.txt").write_text(adb("logcat", "-d"), encoding="utf-8")
    except Failure as why:
        print(f"::error::{why}")
        if proof:
            prove(proof, folder, str(why).splitlines()[0])
        return 1
    if proof:
        prove(proof, folder, "")
    return 0


if __name__ == "__main__":
    sys.exit(main())
