"""
Exporterar spelet till Windows, Mac och Linux med Godot.

    python tools/exportera.py                # alla tre
    python tools/exportera.py windows        # bara Windows
    python tools/exportera.py android        # till en surfplatta (docs/installera.md); görs bara när man ber om den
    python tools/exportera.py emulator       # samma, till en Android-emulator på en vanlig dator

Paketen hamnar i bygge/ med versionen i namnet: Hallonkriget-0.9.0-windows.zip, -mac.zip och -linux.tar.gz. Mac-programmet
måste signeras på en Mac innan det går att starta på alla, så på en annan dator heter det -mac-osignerad.zip.

Speldatan (data/) ligger utanför Godot-projektet. Den kopieras in som game/data före exporten, så att
Godot packar in den i programmet (och, på Mac, signerar paketet med den i), och tas bort efteråt.
Spelet packar upp den till användarmappen vid start, se game/View/GameFiles.cs.

Handboken (docs/handbok) läggs bredvid programmet i paketen för Windows och Linux. Till Mac kommer den med utgåvan
(tools/utgava.py). Är den äldre än speldatan säger exporten till: bygg om den med tools/handbok.py och checka in den.

Till Android blir det en apk, Hallonkriget-0.9.0-android.apk. Den ska vara signerad med en nyckel. Android byter bara ut ett
program mot ett med samma nyckel, så den fasta används när den finns: ANDROID_KEYSTORE_BASE64 är nyckelfilen som text och
ANDROID_KEYSTORE_PASSWORD lösenordet (docs/utgavor.md, Nyckeln till apk:n). Finns de inte görs en ny nyckel för varje bygge och
kastas sedan, och då måste den som har en äldre apk ta bort den först. Kräver Java och Androids byggverktyg: ANDROID_HOME är
mappen med platform-tools och build-tools.

Kräver Godot 4.4.1 .NET och dess exportmallar (Editor > Hantera exportmallar). GODOT pekar ut Godot
om den inte ligger på standardplatsen. I GitHub Actions görs allt detta av .github/workflows/export.yml.
"""
import base64
import io
import json
import os
import re
import secrets
import shutil
import subprocess
import sys
import tarfile
import tempfile
import zipfile
from pathlib import Path

import bildformat
import exe
import handbok
from utgava import ROOT, version

GODOT = os.environ.get("GODOT") or str(
    Path.home() / "AppData/Local/Programs/Godot/Godot_v4.4.1-stable_mono_win64/Godot_v4.4.1-stable_mono_win64_console.exe")
OUT = ROOT / "bygge"
PACKED_DATA = ROOT / "game" / "data"
TEXTS = ROOT / "tools" / "paket"
TARGETS = {
    "windows": ("Windows Desktop", OUT / "windows" / "Hallonkriget.exe"),
    "mac": ("macOS", OUT / "mac" / "Hallonkriget.zip"),
    "linux": ("Linux", OUT / "linux" / "Hallonkriget.x86_64"),
}
# Apk:n kräver Java och Androids byggverktyg, så den görs bara när någon ber om den.
PRESETS = ROOT / "game" / "export_presets.cfg"
TABLETS = {"android": "arm64-v8a", "emulator": "x86_64"}
KEY_FILE, KEY_WORD, KEY_ALIAS = "ANDROID_KEYSTORE_BASE64", "ANDROID_KEYSTORE_PASSWORD", "hallonkriget"
# Så stora paketen får bli, i MB. De var 160-207 den 24 december 2026; det som gör dem större än så här ska vara menat.
LARGEST = {"windows": 200, "mac": 250, "linux": 200, "android": 220, "emulator": 220}
START = {
    "windows": "Dubbelklicka på Hallonkriget.exe. Alla filer i mappen behövs, så packa upp allt först.\n"
               "Säger Windows att det skyddade datorn: välj Mer information och sedan Kör ändå.",
    "linux": "Starta Hallonkriget.x86_64. Alla filer i mappen behövs.",
}


def export(target: str) -> bool:
    preset, out = TARGETS[target]
    if out.parent.exists():
        shutil.rmtree(out.parent)
    out.parent.mkdir(parents=True)
    print(f"Exporterar {preset} ...", flush=True)
    result = subprocess.run([GODOT, "--headless", "--path", str(ROOT / "game"), "--export-release", preset, str(out)],
                            capture_output=True, text=True, encoding="utf-8", errors="replace")
    if not out.exists():
        tail = "\n".join((result.stdout + result.stderr).splitlines()[-15:])
        print(f"  {preset} blev inte exporterat. Godot sade:\n{tail}")
        return False
    # Utan .NET eller med fel version startar spelet bara hos den som har byggt det.
    if missing := check(target, out):
        print(f"  {preset} är inte helt: {missing}")
        return False

    name = f"Hallonkriget-{version()}-{target}"
    if target == "mac":
        packed = with_licences(out, OUT / (name + "-osignerad.zip"))
        if sys.platform == "darwin":
            signed = OUT / (name + ".zip")
            subprocess.run(["bash", str(ROOT / "tools" / "signera_mac.sh"), str(packed), str(signed)], check=True)
            packed.unlink()
            packed = signed
    else:
        if target == "windows":
            exe.dress(out, ROOT / "game" / "art" / "ui" / "ikon.ico", "Hallonkriget", version())
        texts(target, out.parent)
        packed = pack(out.parent, OUT / (name + (".zip" if target == "windows" else ".tar.gz")))
    size = packed.stat().st_size // (1024 * 1024)
    print(f"  {packed} ({size} MB)")
    if size > LARGEST[target]:
        print(f"::warning::{packed.name} är {size} MB och ska vara högst {LARGEST[target]} (docs/beslut.md, Prestanda). Är nya bilder packade och ligger inget extra i paketet?", flush=True)
    return True


def tablet_preset(before: str, cpu: str, version: str) -> str:
    """
    Mallen (export_presets.cfg) för en processor och en version. Android går efter version/code och inte efter namnet: 0.9.1 blir 901 och
    1.0.0 blir 10000, så att en äldre utgåva inte går att lägga över en nyare. Två byggen av samma version kan byta plats som man vill.
    """
    big, middle, small = (int(n) for n in version.split("."))
    assert middle < 100 and small < 100
    made, codes = re.subn(r"^version/code=\d+$", f"version/code={big * 10000 + middle * 100 + small}", before, flags=re.M)
    assert codes == 1 and all(f"architectures/{known}=" in before for known in TABLETS.values())
    return re.sub(r"architectures/(\S+?)=\w+", lambda m: f"architectures/{m[1]}={'true' if m[1] == cpu else 'false'}", made)


def export_tablet(target: str) -> bool:
    """En apk för processorn i TABLETS. Den ligger färdig i bygge/, en enda fil."""
    cpu = TABLETS[target]
    sdk = os.environ.get("ANDROID_HOME", "")
    if not (Path(sdk) / "build-tools").is_dir():
        print("  Android: ANDROID_HOME ska vara mappen med Androids byggverktyg (platform-tools och build-tools).")
        return False
    out = OUT / f"Hallonkriget-{version()}-{target}.apk"
    out.parent.mkdir(exist_ok=True)
    out.unlink(missing_ok=True)
    print(f"Exporterar Android ({cpu}) ...", flush=True)
    before = PRESETS.read_text(encoding="utf-8")
    presets = tablet_preset(before, cpu, version())
    with tempfile.TemporaryDirectory() as room:
        try:
            called, key = signing_key(Path(room))
        except BadKey as wrong:
            print(f"::error::Android: {wrong} Ingen apk är gjord.", flush=True)
            return False
        env = {k: v for k, v in os.environ.items() if k not in (KEY_FILE, KEY_WORD)} | key
        if sys.platform == "linux":
            # Godot läser var Java och byggverktygen ligger ur redigerarens inställningar, och en ny inställningsfil får dem härifrån.
            java = os.environ.get("JAVA_HOME") or str(Path(os.path.realpath(shutil.which("java") or "")).parent.parent)
            env |= {"XDG_CONFIG_HOME": room, "ANDROID_HOME": sdk, "JAVA_HOME": java}
        try:
            PRESETS.write_text(presets, encoding="utf-8")
            (PACKED_DATA / "licenser.json").write_text(json.dumps({"licenser": licences()}, ensure_ascii=False), encoding="utf-8")
            result = subprocess.run([GODOT, "--headless", "--path", str(ROOT / "game"), "--export-release", "Android", str(out)],
                                    env=env, capture_output=True, text=True, encoding="utf-8", errors="replace")
        finally:
            PRESETS.write_text(before, encoding="utf-8")
            (PACKED_DATA / "licenser.json").unlink(missing_ok=True)
    said = result.stdout + result.stderr
    # Går inte C#-koden att bygga säger Godot det, och skriver ändå en apk som ser hel ut.
    missing = "ingen fil skrevs" if not out.exists() else check_tablet(out, cpu, Path(sdk))
    if missing:
        tail = "\n".join(said.splitlines()[-15:])
        print(f"  Android är inte helt: {missing}. Godot sade:\n{tail}")
        out.unlink(missing_ok=True)
        return False
    for useless in out.parent.glob(out.name + ".idsig"):
        useless.unlink()
    size = out.stat().st_size // (1024 * 1024)
    print(f"  {out} ({size} MB)")
    print(f"  Signerad med {called}. Certifikatets SHA-256: {certificate(out, Path(sdk))}", flush=True)
    if size > LARGEST[target]:
        print(f"::warning::{out.name} är {size} MB och ska vara högst {LARGEST[target]} (docs/beslut.md, Prestanda).", flush=True)
    return True


class BadKey(Exception):
    """Den fasta nyckeln är given men duger inte. Då ska bygget falla: en tillfällig i stället skulle ingen märka förrän plattan säger nej."""


def signing_key(room: Path) -> tuple[str, dict[str, str]]:
    """Nyckeln som apk:n signeras med, vad den heter i loggen och var Godot hittar den. Filen ligger i room och försvinner med den."""
    name = "GODOT_ANDROID_KEYSTORE_RELEASE_"
    if os.environ.get(name + "PATH"):
        return "nyckeln i " + name + "PATH", {}
    # Det som är inklistrat för hand kan ha fått en radbrytning med sig.
    fixed, word = "".join(os.environ.get(KEY_FILE, "").split()), os.environ.get(KEY_WORD, "").strip()
    key = room / "nyckel.keystore"
    if not fixed and not word:
        word = secrets.token_urlsafe(16)
        subprocess.run(["keytool", "-genkeypair", "-keystore", str(key), "-alias", KEY_ALIAS, "-keyalg", "RSA", "-keysize", "2048", "-validity", "10000",
                        "-storepass", word, "-keypass", word, "-dname", "CN=Hallonkriget"], check=True, capture_output=True)
        called = "en tillfällig nyckel"
    else:
        if not fixed or not word:
            raise BadKey(f"{KEY_WORD if fixed else KEY_FILE} saknas, men {KEY_FILE if fixed else KEY_WORD} finns. Bägge behövs.")
        try:
            key.write_bytes(base64.b64decode(fixed, validate=True))
        except ValueError:
            raise BadKey(f"{KEY_FILE} går inte att packa upp: det är inte hel base64. Klistra in hela filen igen, på en rad.") from None
        key.chmod(0o600)
        # Lösenordet går genom miljön, så att det varken syns i en lista över program eller i ett fel.
        looked = subprocess.run(["keytool", "-list", "-keystore", str(key), "-storetype", "PKCS12", "-alias", KEY_ALIAS, "-storepass:env", KEY_WORD],
                                env=os.environ | {KEY_WORD: word}, capture_output=True)
        if looked.returncode != 0:
            raise BadKey(f"{KEY_FILE} går inte att öppna med {KEY_WORD}, eller så finns inget som heter {KEY_ALIAS} i den. Det ska vara en PKCS12-fil.")
        called = "den fasta nyckeln"
    return called, {name + "PATH": str(key), name + "USER": KEY_ALIAS, name + "PASSWORD": word}


def certificate(out: Path, sdk: Path) -> str:
    """Fingeravtrycket (SHA-256) av det som apk:n är signerad med, skrivet som keytool skriver det. Tomt när signaturen inte gäller."""
    signer = max((sdk / "build-tools").glob("*/apksigner*"), default=None, key=lambda p: [int(n) for n in re.findall(r"\d+", p.parent.name)])
    if not signer:
        return ""
    said = subprocess.run([str(signer), "verify", "--print-certs", str(out)], capture_output=True, text=True)
    found = re.search(r"certificate SHA-256 digest: ([0-9a-f]{64})", said.stdout)
    return ":".join(re.findall("..", found[1])).upper() if said.returncode == 0 and found else ""


def check_tablet(out: Path, cpu: str, sdk: Path) -> str:
    """Vad som saknas i apk:n, eller en tom text: Mono, spelets kod och speldatan ska vara med, för en enda processor."""
    code = {"arm64-v8a": "arm64", "x86_64": "x86_64"}[cpu]
    with zipfile.ZipFile(out) as apk:
        names = set(apk.namelist())
        wanted = [f"lib/{cpu}/{f}" for f in ("libgodot_android.so", "libmonosgen-2.0.so", "libSystem.Native.so")]
        wanted += [f"assets/.godot/mono/publish/{code}/{f}" for f in ("System.Private.CoreLib.dll", "Hallonkriget.dll", "Hallonkriget.Sim.dll", "Hallonkriget.Net.dll", "Hallonkriget.runtimeconfig.json")]
        wanted += [f"assets/data/{f}" for f in ("buildings.json", "maps/hemmanet.json", "licenser.json")]
        for file in wanted:
            if file not in names:
                return f"{file} saknas"
    if others := {n.split("/")[1] for n in names if n.startswith("lib/")} - {cpu}:
        return f"den har också kod för {', '.join(sorted(others))}"
    if not certificate(out, sdk):
        return "signaturen gäller inte"
    return ""


def check(target: str, out: Path) -> str:
    """Vad som saknas i det exporterade programmet, eller en tom text: .NET ska följa med, en gång per processor."""
    wanted = {
        "windows": {"windows_x86_64": ("coreclr.dll", "hostfxr.dll", "clrjit.dll")},
        "linux": {"linuxbsd_x86_64": ("libcoreclr.so", "libhostfxr.so", "libclrjit.so")},
        "mac": {f"macos_{cpu}": ("libcoreclr.dylib", "libhostfxr.dylib", "libclrjit.dylib") for cpu in ("arm64", "x86_64")},
    }[target]
    if target == "mac":
        packed = zipfile.ZipFile(out)
        inside = "Hallonkriget.app/Contents/Resources"
        names, read = set(packed.namelist()), packed.read
    else:
        inside = "."
        names = {f"./{p.relative_to(out.parent).as_posix()}" for p in out.parent.rglob("*") if p.is_file()}
        read = lambda name: (out.parent / name).read_bytes()
    for system, files in wanted.items():
        folder = f"{inside}/data_Hallonkriget_{system}"
        for file in (*files, "System.Private.CoreLib.dll", "Hallonkriget.dll", "Hallonkriget.Sim.dll", "Hallonkriget.runtimeconfig.json"):
            if f"{folder}/{file}" not in names:
                return f"{folder}/{file} saknas"
        if "includedFrameworks" not in json.loads(read(f"{folder}/Hallonkriget.runtimeconfig.json"))["runtimeOptions"]:
            return f"programmet i {folder} vill att .NET är installerat"
    if target == "mac" and f"<string>{version()}</string>" not in read("Hallonkriget.app/Contents/Info.plist").decode():
        return f"Info.plist har inte version {version()}"
    return ""


def licences() -> str:
    """Godots och .NET:s licenser, typsnitten, och de ljud som någon annan har spelat in och vill bli nämnd för (CC BY)."""
    sounds = json.loads((ROOT / "art/ljud/inspelningar/kallor.json").read_text(encoding="utf-8"))
    named = sorted({(s["upphov"], s["titel"], s["licens"], s["licensadress"], s["sida"]) for s in sounds if s["licens"].startswith("CC BY")})
    rows = [f"{who}: {title}\n    {page}\n    {licence}, {where}" for who, title, licence, where, page in named]
    # Alla typsnitten har samma licens. Överst i varje fil står vems det är.
    fonts = [f.read_text(encoding="utf-8").split("\n", 1) for f in sorted((ROOT / "game/Ui/typsnitt").glob("*-OFL.txt"))]
    ofl = "\n".join(whose for whose, _ in fonts) + "\n" + fonts[0][1].strip()
    return (TEXTS / "Licenser.txt").read_text(encoding="utf-8").replace("{ljud}", "\n".join(rows)).replace("{typsnitt}", ofl)


def with_licences(app: Path, packed: Path) -> Path:
    """Mac-programmet, som redan är en zip, med licenserna i. Före signeringen, för den gäller allt som ligger i paketet."""
    # Allt skrivs om. Läggs filen bara till sist klagar unzip på resten, och då stannar tools/signera_mac.sh.
    with zipfile.ZipFile(app) as old, zipfile.ZipFile(packed, "w", zipfile.ZIP_DEFLATED) as new:
        for file in old.infolist():
            copy = zipfile.ZipInfo(file.filename, file.date_time)
            copy.compress_type, copy.create_system, copy.external_attr = file.compress_type, file.create_system, file.external_attr
            new.writestr(copy, old.read(file))
        text = zipfile.ZipInfo("Hallonkriget.app/Contents/Resources/Licenser.txt")
        text.compress_type, text.create_system, text.external_attr = zipfile.ZIP_DEFLATED, 3, 0o100644 << 16
        new.writestr(text, licences())
    return packed


def texts(target: str, folder: Path) -> None:
    """Raderna om hur man startar, licenserna och handboken. Windows radslut, så att alla program kan visa dem."""
    line_end = "\r\n" if target == "windows" else "\n"
    start = (TEXTS / "Hur man startar.txt").read_text(encoding="utf-8").format(version=version(), start=START[target])
    (folder / "Hur man startar.txt").write_text(start, encoding="utf-8", newline=line_end)
    (folder / "Licenser.txt").write_text(licences(), encoding="utf-8", newline=line_end)
    shutil.copyfile(handbok.PDF, folder / "Handboken.pdf")


def pack(folder: Path, packed: Path) -> Path:
    """Allt i mappen, i en mapp som heter Hallonkriget. I tar.gz följer det med att programmet får köras."""
    files = [p for p in sorted(folder.rglob("*")) if p.is_file()]
    if packed.suffix == ".zip":
        with zipfile.ZipFile(packed, "w", zipfile.ZIP_DEFLATED) as z:
            for path in files:
                z.write(path, Path("Hallonkriget") / path.relative_to(folder))
        return packed
    with tarfile.open(packed, "w:gz", compresslevel=6) as t:
        for path in files:
            info = t.gettarinfo(path, f"Hallonkriget/{path.relative_to(folder).as_posix()}")
            info.mode = 0o755 if path.suffix == ".x86_64" else 0o644
            info.uid = info.gid = 0
            info.uname = info.gname = ""
            t.addfile(info, io.BytesIO(path.read_bytes()))
    return packed


def main() -> int:
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    wanted = sys.argv[1:] or list(TARGETS)
    if not handbok.aktuell():
        # Raden blir en gul lapp på körningens sida i Actions.
        print("::warning::Handboken är byggd av en äldre speldata. Kör python tools/handbok.py och checka in den.", flush=True)
    if wrong := bildformat.wrong():
        print(f"::warning::{len(wrong)} bilder är inte packade som de ska ({wrong[0][1]} ...). Kör python tools/bildformat.py, importera och checka in.", flush=True)
    if PACKED_DATA.exists():
        shutil.rmtree(PACKED_DATA)
    shutil.copytree(ROOT / "data", PACKED_DATA, ignore=shutil.ignore_patterns("*.md"))
    try:
        ok = all([export_tablet(t) if t in TABLETS else export(t) for t in wanted])
    finally:
        shutil.rmtree(PACKED_DATA, ignore_errors=True)
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
