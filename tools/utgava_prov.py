"""
Provar utgava.py, exe.py, licenserna i paketen, nyckeln till plattans apk och att plattans nätprov ger natprov.py det den läser, med
påhittade paket och nycklar. Tar några sekunder och kräver bara Python (och Java för nyckeln).

    python tools/utgava_prov.py
"""
import base64
import json
import os
import re
import shutil
import struct
import subprocess
import sys
import tempfile
import unittest
import unittest.mock
import zipfile
from pathlib import Path

import exe
import exportera
import utgava


class Release(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name) / "repo"
        self.packages, self.proofs, self.out = (Path(self.temp.name) / n for n in ("paket", "prov", "ut"))
        for folder in (self.root / "game", self.packages, self.proofs):
            folder.mkdir(parents=True)
        (self.root / "game/project.godot").write_text('[application]\nconfig/name="Hallonkriget"\nconfig/version="1.2.0"\n', encoding="utf-8")
        (self.root / "CHANGELOG.md").write_text("# Ändringar\n\n## 1.2.0\n\n- Grisen är större\n\n## 1.1.0\n\n- Gammalt\n", encoding="utf-8")
        for ending, _ in utgava.PACKAGES:
            (self.packages / f"Hallonkriget-1.2.0-{ending}").write_bytes(ending.encode())
        for name, ending, _, _ in utgava.PROOFS:
            self.prove(name, ending)

    def prove(self, name: str, ending: str, problem: str = "", content: bytes | None = None):
        package = Path(self.temp.name) / "provat"
        package.write_bytes(ending.encode() if content is None else content)
        (self.proofs / f"prov-{name}.json").write_text(
            json.dumps({"godkant": not problem, "problem": problem, "sha256": utgava.checksum(package), "system": "prov"}), encoding="utf-8")

    def gather(self, android: bool = False) -> str:
        """De flesta proven gäller datorerna, så här är Android bara med när provet säger det."""
        return (utgava.gather(self.packages, self.proofs, self.out, self.root, android) / "text.md").read_text(encoding="utf-8")

    def refused(self, about: str):
        with self.assertRaises(utgava.Refused) as why:
            self.gather()
        self.assertIn(about, str(why.exception))
        self.assertFalse(self.out.exists(), "inget ska ligga framme när utgåvan inte går att göra")

    def test_everything_is_gathered(self):
        text = self.gather()
        names = sorted(p.name for p in (self.out / "filer").iterdir())
        self.assertEqual(names, ["Hallonkriget-1.2.0-linux.tar.gz", "Hallonkriget-1.2.0-mac.zip", "Hallonkriget-1.2.0-windows.zip", "kontrollsummor.txt"])
        for name in names[:3]:
            self.assertIn(f"/releases/download/v1.2.0/{name}", text)
            self.assertIn(f"{utgava.checksum(self.packages / name)}  {name}\n", (self.out / "filer/kontrollsummor.txt").read_text(encoding="utf-8"))
        self.assertIn("Grisen är större", text)
        self.assertNotIn("Gammalt", text)
        self.assertNotIn("Handboken", text)
        self.assertNotIn("ingen sådan maskin", text)

    def tablet(self, problem: str = "", content: bytes = b"apk", key: str = utgava.APK_KEY, proved: bytes = b"apk"):
        """En apk bland paketen, och beviset från provet i emulatorn."""
        (self.packages / "Hallonkriget-1.2.0-android.apk").write_bytes(content)
        self.prove("android", utgava.APK, problem, proved)
        file = self.proofs / "prov-android.json"
        file.write_text(json.dumps(json.loads(file.read_text(encoding="utf-8")) | {"nyckel": key}), encoding="utf-8")

    def test_the_tablet_comes_along_when_it_is_proved_and_has_the_fixed_key(self):
        self.tablet()
        text = self.gather(android=True)
        self.assertIn("/releases/download/v1.2.0/Hallonkriget-1.2.0-android.apk", text)
        self.assertIn("låtsad platta", text)
        self.assertIn("Hallonkriget-1.2.0-android.apk", (self.out / "filer/kontrollsummor.txt").read_text(encoding="utf-8"))

    def test_the_tablet_is_neither_there_nor_mentioned_when_someone_said_no(self):
        without = self.gather()
        self.tablet()
        self.assertEqual(without, self.gather())
        self.assertNotIn("Android", without)
        self.assertEqual([], list((self.out / "filer").glob("*.apk")))

    def test_a_tablet_that_is_not_good_enough_is_left_out_and_the_draft_says_so_first(self):
        for why, given in [("två fingrar flyttade inte kartan", {"problem": "två fingrar flyttade inte kartan"}), ("fasta nyckeln", {"key": "AA:BB"}),
                           ("fasta nyckeln", {"key": ""}), ("inte samma fil", {"proved": b"en annan"})]:
            with self.subTest(why):
                self.tablet(**given)
                self.assertIn(why, utgava.tablet(self.packages, self.proofs, "1.2.0"))
                text = self.gather(android=True)
                self.assertTrue(text.startswith("**Ge inte ut det här utkastet: Android fattas.**"))
                self.assertIn(why, text)
                self.assertNotIn("android.apk", text)
                self.assertNotIn("Android", text.split("\n", 1)[1])
                self.assertEqual(["linux", "mac", "windows"], sorted(p.name.split("-")[2].split(".")[0] for p in (self.out / "filer").glob("Hallonkriget-*")))

    def test_a_tablet_that_was_never_proved_or_built_is_left_out(self):
        self.assertIn("ingen apk", utgava.tablet(self.packages, self.proofs, "1.2.0"))
        self.tablet()
        (self.proofs / "prov-android.json").unlink()
        self.assertIn("inte provad", utgava.tablet(self.packages, self.proofs, "1.2.0"))
        self.assertIn("inte provad", self.gather(android=True).split("\n", 1)[0])

    def test_the_key_is_the_one_in_the_documents(self):
        self.assertIn(utgava.APK_KEY, (utgava.ROOT / "docs/utgavor.md").read_text(encoding="utf-8"))

    def test_only_apple_may_be_missing(self):
        (self.proofs / "prov-mac-apple.json").unlink()
        self.assertIn("Inte på Mac med Apple-processor: ingen sådan maskin var ledig", self.gather())
        self.assertEqual(utgava.judge(self.proofs, "1.2.0")[1], ["Mac med Apple-processor"])

    def test_every_other_system_must_be_proved(self):
        for name in ("windows", "linux", "mac-intel"):
            with self.subTest(name):
                self.setUp()
                (self.proofs / f"prov-{name}.json").unlink()
                self.refused("är inte startat på")

    def test_a_program_that_did_not_start_is_refused(self):
        self.prove("mac-apple", "mac.zip", "macOS stoppade programmet")
        self.refused("duger inte på Mac med Apple-processor: macOS stoppade programmet")

    def test_the_file_must_be_the_one_that_was_started(self):
        self.prove("windows", "windows.zip", content=b"en annan")
        self.refused("är inte samma fil")

    def test_a_missing_package_is_refused(self):
        (self.packages / "Hallonkriget-1.2.0-linux.tar.gz").unlink()
        self.refused("Hallonkriget-1.2.0-linux.tar.gz")

    def test_a_version_without_a_changelog_is_refused(self):
        (self.root / "CHANGELOG.md").write_text("# Ändringar\n\n## 1.2.0\n\n## 1.1.0\n\n- Gammalt\n", encoding="utf-8")
        self.refused("CHANGELOG.md säger ingenting om 1.2.0")

    def test_the_tag_is_the_version(self):
        self.assertEqual(utgava.verify("v1.2.0", self.root), "1.2.0")
        self.assertEqual(utgava.verify("", self.root), "1.2.0")
        for tag in ("v1.2.1", "1.2.0", "v1.2"):
            with self.assertRaises(utgava.Refused):
                utgava.verify(tag, self.root)

    def test_the_handbook_comes_along(self):
        folder = self.root / "docs/handbok"
        (folder / "bilder").mkdir(parents=True)
        (folder / "index.md").write_text("Hej", encoding="utf-8")
        (folder / "bilder/hus.png").write_bytes(b"bild")
        self.assertIn("Hallonkriget-1.2.0-handbok.zip", self.gather())
        with zipfile.ZipFile(self.out / "filer/Hallonkriget-1.2.0-handbok.zip") as z:
            self.assertEqual(sorted(z.namelist()), ["Handbok/bilder/hus.png", "Handbok/index.md"])
        self.assertIn("handbok.zip", (self.out / "filer/kontrollsummor.txt").read_text(encoding="utf-8"))
        (folder / "handbok.pdf").write_bytes(b"pdf")
        self.assertIn("Hallonkriget-1.2.0-handbok.pdf", self.gather())


def small_program() -> bytes:
    """Ett Windowsprogram så litet det går: huvudet, och en sektion med ett manifest som resurs."""
    d = bytearray(0x400)
    d[:2] = b"MZ"
    struct.pack_into("<I", d, 60, 0x80)
    struct.pack_into("<4sHHIIIHH", d, 0x80, b"PE\0\0", 0x8664, 1, 0, 0, 0, 240, 0x22)
    struct.pack_into("<H", d, 0x98, 0x20B)
    struct.pack_into("<II", d, 0x98 + 32, 0x1000, 0x200)
    struct.pack_into("<II", d, 0x98 + 56, 0x2000, 0x400)
    struct.pack_into("<I", d, 0x98 + 108, 16)
    body = exe._pack({24: {1: {0x409: b"<assembly/>"}}, "EGET": {"namn": {0: b"abc"}}}, 0x1000)
    struct.pack_into("<II", d, 0x98 + 112 + 16, 0x1000, len(body))
    struct.pack_into("<8sIIII", d, 0x98 + 240, b".rsrc\0\0\0", len(body), 0x1000, 0x200, 0x400)
    return bytes(d) + body + bytes(0x200 - len(body))


class Program(unittest.TestCase):
    def test_the_icon_and_the_version_are_there_and_the_rest_is_kept(self):
        with tempfile.TemporaryDirectory() as folder:
            path, ico = Path(folder) / "Spelet.exe", utgava.ROOT / "game/art/ui/ikon.ico"
            path.write_bytes(small_program())
            exe.dress(path, ico, "Spelet", "1.2.3")
            tree = exe.Exe(path.read_bytes()).resources()
            with self.assertRaises(ValueError):
                exe.dress(path, ico, "Spelet", "1.2.3")
        self.assertEqual(tree[24][1][0x409], b"<assembly/>")
        self.assertEqual(tree["EGET"]["namn"][0], b"abc")
        self.assertEqual(len(tree[exe.RT_ICON]), struct.unpack_from("<H", ico.read_bytes(), 4)[0])
        info = tree[exe.RT_VERSION][1][exe.SWEDISH]
        self.assertIn("1.2.3".encode("utf-16-le"), info)
        self.assertEqual(struct.unpack_from("<II", info, info.index(struct.pack("<I", 0xFEEF04BD)) + 8), (1 << 16 | 2, 3 << 16))

    def test_a_program_with_something_after_it_is_left_alone(self):
        with self.assertRaises(ValueError):
            exe.Exe(small_program() + b"pck").write_resources({})


class TabletPreset(unittest.TestCase):
    """Mallen i game/export_presets.cfg, som den skrivs om för varje apk."""

    BEFORE = exportera.PRESETS.read_text(encoding="utf-8")

    def code(self, version: str) -> int:
        return int(re.search(r"^version/code=(\d+)$", exportera.tablet_preset(self.BEFORE, "arm64-v8a", version), re.M)[1])

    def test_a_newer_version_always_has_a_higher_number(self):
        """Annars går en äldre utgåva att lägga över en nyare, och matcherna sparade i den nya."""
        codes = [self.code(v) for v in ("0.9.0", "0.9.1", "0.9.12", "0.10.0", "1.0.0", "1.2.3", "2.0.0")]
        self.assertEqual(sorted(set(codes)), codes)
        self.assertEqual(901, self.code("0.9.1"))

    def test_only_one_processor_is_chosen(self):
        for cpu in exportera.TABLETS.values():
            made = exportera.tablet_preset(self.BEFORE, cpu, "0.9.0")
            self.assertEqual([cpu], re.findall(r"^architectures/(\S+)=true$", made, re.M))


@unittest.skipUnless(shutil.which("keytool"), "kräver Java")
class TabletKey(unittest.TestCase):
    """Apk:ns nyckel. Den fasta görs här och nu och är inte den riktiga."""

    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.room = Path(folder.name)

    def key(self, file: str = "", word: str = "") -> tuple[str, dict[str, str]]:
        outside = {k: v for k, v in os.environ.items() if not k.startswith("GODOT_ANDROID_KEYSTORE")}
        with unittest.mock.patch.dict(os.environ, outside | {exportera.KEY_FILE: file, exportera.KEY_WORD: word}, clear=True):
            return exportera.signing_key(self.room)

    def fixed(self, word: str, alias: str = "hallonkriget") -> str:
        made = self.room / "egen.p12"
        subprocess.run(["keytool", "-genkeypair", "-keystore", str(made), "-storetype", "PKCS12", "-alias", alias, "-keyalg", "RSA", "-keysize", "2048",
                        "-validity", "10000", "-storepass", word, "-dname", "CN=Prov"], check=True, capture_output=True)
        return base64.b64encode(made.read_bytes()).decode()

    def test_without_secrets_the_key_is_made_and_thrown_away(self):
        called, key = self.key()
        self.assertEqual("en tillfällig nyckel", called)
        self.assertEqual(self.room, Path(key["GODOT_ANDROID_KEYSTORE_RELEASE_PATH"]).parent)
        self.assertNotEqual(key["GODOT_ANDROID_KEYSTORE_RELEASE_PASSWORD"], self.key_again()["GODOT_ANDROID_KEYSTORE_RELEASE_PASSWORD"])

    def key_again(self) -> dict[str, str]:
        (self.room / "nyckel.keystore").unlink()
        return self.key()[1]

    def test_the_fixed_key_is_used_also_when_the_pasting_broke_the_line(self):
        file = self.fixed("hemligt123")
        called, key = self.key(file[:76] + "\n" + file[76:] + "\n", "hemligt123\n")
        self.assertEqual("den fasta nyckeln", called)
        self.assertEqual(base64.b64decode(file), Path(key["GODOT_ANDROID_KEYSTORE_RELEASE_PATH"]).read_bytes())
        self.assertEqual(("hallonkriget", "hemligt123"), (key["GODOT_ANDROID_KEYSTORE_RELEASE_USER"], key["GODOT_ANDROID_KEYSTORE_RELEASE_PASSWORD"]))

    def test_a_key_that_does_not_work_stops_the_build_and_says_why_without_the_password(self):
        file = self.fixed("hemligt123")
        for given, why in [((file, ""), "PASSWORD saknas"), (("", "hemligt123"), "BASE64 saknas"), (("inte en nyckel!", "hemligt123"), "inte hel base64"),
                           ((file[:400], "hemligt123"), "går inte att öppna"), ((file, "felord123"), "går inte att öppna")]:
            with self.subTest(why), self.assertRaisesRegex(exportera.BadKey, why) as wrong:
                self.key(*given)
            self.assertNotRegex(str(wrong.exception), "hemligt123|felord123")
        (self.room / "egen.p12").unlink()
        with self.assertRaisesRegex(exportera.BadKey, "inget som heter hallonkriget"):
            self.key(self.fixed("hemligt123", alias="annan"), "hemligt123")


class TabletMatch(unittest.TestCase):
    """Matchen mellan plattan och en dator körs bara i emulatorn, när spelet exporteras. Ett nytt val i natprov.py har fällt den en gång."""

    def test_the_tablet_gives_the_match_every_choice_it_reads(self):
        # Pillow behövs bara till bilderna från emulatorn.
        with unittest.mock.patch.dict(sys.modules, {"PIL": unittest.mock.MagicMock()}), unittest.mock.patch.dict(os.environ, {"GODOT": "godot"}), \
                unittest.mock.patch.object(sys, "path", [*sys.path]), tempfile.TemporaryDirectory() as folder:
            import surfplatta_prov
            import natprov
            read, given = set(), set()

            class Noting:
                def __init__(self, opts):
                    self._opts = opts
                    given.update(vars(opts))

                def __getattr__(self, name):
                    read.add(name)
                    return getattr(self._opts, name)

            class Peer(natprov.Peer):
                def __init__(self, opts, *args, **extra):
                    super().__init__(Noting(opts), *args, **extra)

            # Värden startas på låtsas, och provet slutar när det börjar vänta på den.
            with unittest.mock.patch.object(natprov, "Peer", Peer), unittest.mock.patch.object(natprov.subprocess, "Popen"), \
                    unittest.mock.patch.object(natprov, "wait", side_effect=natprov.Failure("nog")), self.assertRaisesRegex(surfplatta_prov.Failure, "nog"):
                surfplatta_prov.try_net(Path(folder), 1)
        self.assertIn("karta", read)
        self.assertEqual(set(), read - given, "natprov.Peer läser val som try_net i surfplatta_prov.py inte ger")


class Licences(unittest.TestCase):
    def test_everyone_who_must_be_named_is_named(self):
        text = exportera.licences()
        self.assertNotIn("{", text)
        sounds = json.loads((utgava.ROOT / "art/ljud/inspelningar/kallor.json").read_text(encoding="utf-8"))
        # CC0 och public domain kräver ingenting. Kommer det en annan licens ska någon läsa den först.
        named = {"CC BY 3.0", "CC BY 4.0"}
        self.assertLessEqual({s["licens"] for s in sounds}, {"CC0 1.0", "Public domain"} | named)
        for sound in sounds:
            if sound["licens"] in named:
                # Vem som gjorde den, vad den heter, var den finns och licensen med sin adress.
                self.assertIn(f"{sound['upphov']}: {sound['titel']}\n    {sound['sida']}\n    {sound['licens']}, {sound['licensadress']}\n", text)
        # Varje typsnitt har sin licensfil bredvid sig, och den är med i texten.
        fonts = utgava.ROOT / "game/Ui/typsnitt"
        for font in fonts.glob("*.ttf"):
            owner = (fonts / f"{font.stem.split('-')[0]}-OFL.txt").read_text(encoding="utf-8").split("\n")[0]
            self.assertIn(owner, text)
        self.assertIn("SIL OPEN FONT LICENSE", text)

    def test_the_mac_program_is_the_same_with_the_licences_in(self):
        with tempfile.TemporaryDirectory() as folder:
            app, packed = Path(folder) / "app.zip", Path(folder) / "packad.zip"
            program = zipfile.ZipInfo("Hallonkriget.app/Contents/MacOS/Hallonkriget")
            program.create_system, program.external_attr = 3, 0o100755 << 16
            with zipfile.ZipFile(app, "w") as z:
                z.writestr(program, b"program")
            with zipfile.ZipFile(exportera.with_licences(app, packed)) as z:
                self.assertEqual(z.read(program.filename), b"program")
                modes = {f.filename.rsplit("/", 1)[1]: f.external_attr >> 16 for f in z.infolist()}
        self.assertEqual(modes, {"Hallonkriget": 0o100755, "Licenser.txt": 0o100644})


class Workflows(unittest.TestCase):
    """Paketen ligger som de är under körningen, inte i en zip till. Då är det lätt att få ett steg att packa upp dem igen."""

    @staticmethod
    def steps(action: str) -> list[str]:
        files = [*(utgava.ROOT / ".github").rglob("*.yml")]
        text = "\n".join(f.read_text(encoding="utf-8") for f in files)
        # Ett steg slutar där nästa börjar, eller där indraget tar slut.
        return [m.group(0) for m in re.finditer(rf"^( *)- uses: actions/{action}@.*\n(?:\1 .*\n?)*", text, re.M)]

    def test_a_package_is_uploaded_as_it_is_and_named_as_the_file(self):
        whole = [s for s in self.steps("upload-artifact") if "archive: false" in s]
        endings = sorted([ending for ending, _ in utgava.PACKAGES] + [utgava.APK])
        self.assertEqual(len(whole), len(endings))
        for ending, step in zip(endings, sorted(whole, key=lambda s: re.search(r"-(\w+)\.[\w.]+$", s, re.M).group(1))):
            name, path = (re.search(rf"^ *{key}: (.+)$", step, re.M).group(1) for key in ("name", "path"))
            self.assertTrue(path.endswith("-" + ending), path)
            # overwrite tar bort den som heter name, men den nya heter som filen. Annars går det inte att köra om ett jobb.
            self.assertEqual(name, path.rsplit("/", 1)[-1])
            self.assertIn("overwrite: true", step)

    def test_the_tablet_is_in_the_release_unless_someone_says_no(self):
        """Det står på ja. En tagg väljer ingenting, så flödet frågar alltid efter nej."""
        release = (utgava.ROOT / ".github/workflows/utgava.yml").read_text(encoding="utf-8")
        self.assertRegex(release, r"(?s)android:\n.*?options: \[ja, nej\]\n +default: ja\n")
        self.assertEqual(["nej"] * 3, re.findall(r"inputs\.android [=!]= '(\w+)'", release))
        self.assertGreater(release.index("name: Är Android med?"), release.index("name: Lägg upp utkastet"))

    def test_the_release_hands_over_the_key_of_the_tablet(self):
        """Ett flöde som startar ett annat ger det inga hemligheter av sig självt. Då hade apk:n fått en tillfällig nyckel."""
        release, export = ((utgava.ROOT / ".github/workflows" / f).read_text(encoding="utf-8") for f in ("utgava.yml", "export.yml"))
        for name in (exportera.KEY_FILE, exportera.KEY_WORD):
            self.assertIn(f"{name}: ${{{{ secrets.{name} }}}}", release)
            self.assertRegex(export, rf"(?m)^ +{name}:\n +required: false$")
        self.assertRegex(export, r"(?m)^ +name: prov-android$")

    def test_a_package_is_never_unpacked_on_the_way(self):
        steps = [s for s in self.steps("download-artifact") if "path: paket" in s]
        self.assertEqual(len(steps), 2)
        for step in steps:
            self.assertIn("skip-decompress: true", step)
            self.assertIn("merge-multiple: true", step)


if __name__ == "__main__":
    unittest.main()
