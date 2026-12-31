"""
Provar att verktygen som spelar spelet (slumpklick, langkorning, matspelet, spela) tål att flera kör samtidigt och att de avbryts:
varje körning har sin egen mapp, inget spel blir kvar, och ett halvt svar är inget svar. Ett låtsasspel svarar i stället för Godot,
så det tar några sekunder och kräver bara Python. Går inte på Windows, där låtsasspelet inte kan startas.

    python tools/processer_prov.py
"""
import os
import signal
import subprocess
import sys
import tempfile
import time
import unittest
from pathlib import Path

TOOLS = Path(__file__).resolve().parent

# Svarar som Regi.cs, men så dåligt som det går: ordern försvinner innan svaret är skrivet, och svaret kommer i bitar.
GAME = """#!{python}
import os, subprocess, sys, time
from pathlib import Path
open(Path(os.environ["PROV"]) / str(os.getpid()), "w").close()
if os.environ.get("BARN"):
    child = subprocess.Popen(["sleep", "300"])
    open(Path(os.environ["PROV"]) / str(child.pid), "w").close()
room = next((Path(a[8:]) for a in sys.argv if a.startswith("--spela=")), None)
seconds = 0
while True:
    time.sleep(0.005)
    if room is None or os.environ.get("STUM") or not (room / "in.txt").exists():
        continue
    order = (room / "in.txt").read_text()
    if order in ("slut", "skrapslut"):
        if os.environ.get("ENVIS"):
            continue
        sys.exit(int(os.environ.get("KOD", 0)))
    seconds += 2
    said = f"Måndag 10:00, {{seconds}} s, hastighet 1\\nMätning: losa 0\\n".encode()
    (room / "ut.txt").write_bytes(b"")
    (room / "in.txt").unlink()
    for part in (said[:2], said[2:-3], said[-3:]):
        time.sleep(0.03)
        with open(room / "ut.txt", "ab") as out:
            out.write(part)
"""


def lives(pid):
    try:
        return Path(f"/proc/{pid}/stat").read_text().rsplit(")", 1)[1].split()[0] != "Z" if Path("/proc/self").exists() else os.kill(pid, 0) is None
    except (OSError, IndexError):
        return False


@unittest.skipIf(os.name == "nt", "låtsasspelet är ett skript med #!")
class Tools(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.temp, self.games = Path(temp.name) / "temp", Path(temp.name) / "spel"
        self.temp.mkdir()
        self.games.mkdir()
        fake = Path(temp.name) / "godot"
        fake.write_text(GAME.format(python=sys.executable), encoding="utf-8")
        fake.chmod(0o755)
        self.env = {k: v for k, v in os.environ.items() if k != "SPELA"} | {"GODOT": str(fake), "PROV": str(self.games), "TMPDIR": str(self.temp), "DISPLAY": ":0"}
        self.addCleanup(self.sweep)

    def sweep(self):
        for pid in self.living():
            os.kill(pid, signal.SIGKILL)

    def living(self):
        return [int(f.name) for f in self.games.iterdir() if lives(int(f.name))]

    def tool(self, *args, **env):
        return subprocess.Popen([sys.executable, str(TOOLS / args[0]), *map(str, args[1:])], env=self.env | env, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, encoding="utf-8")

    def wait(self, what, seconds=10):
        end = time.monotonic() + seconds
        while time.monotonic() < end:
            if what():
                return True
            time.sleep(0.02)
        return False

    def test_two_runs_at_once(self):
        # Samma frö, så förut fick de samma mapp och svarade varandra.
        runs = [self.tool("slumpklick.py", "match", "--klick", 160, "--per-spel", 80) for _ in range(2)]
        for run in runs:
            said = run.communicate(timeout=60)[0]
            self.assertEqual(run.returncode, 0, said)
            self.assertIn("160 steg i 2 spel", said)
        self.assertEqual(self.living(), [])
        self.assertEqual(list(self.temp.iterdir()), [], "mappen ska vara borta när allt gick bra")

    def test_an_interrupted_run_leaves_nothing(self):
        for tool in (["slumpklick.py", "match"], ["slumpklick.py", "sidor"], ["langkorning.py"], ["matspelet.py", "meny"]):
            for number in (signal.SIGTERM, signal.SIGINT, signal.SIGHUP):
                with self.subTest(tool=tool, signal=number.name):
                    run = self.tool(*tool, STUM="1", BARN="1")
                    self.assertTrue(self.wait(lambda: len(self.living()) == 2), "spelet startade inte")
                    run.send_signal(number)
                    run.communicate(timeout=10)
                    self.assertNotEqual(run.returncode, 0)
                    self.assertTrue(self.wait(lambda: not self.living(), 2), "spelet lever fortfarande")
                    self.assertEqual(list(self.temp.iterdir()), [])
                    self.sweep()

    @unittest.skipUnless(sys.platform == "linux", "bara Linux säger till ett barn att föräldern är borta")
    def test_a_killed_run_takes_the_game_with_it(self):
        run = self.tool("slumpklick.py", "match", STUM="1")
        self.assertTrue(self.wait(self.living))
        run.kill()
        run.communicate(timeout=10)
        self.assertTrue(self.wait(lambda: not self.living(), 2))

    def test_a_silent_game_is_stopped_and_so_are_its_children(self):
        sys.path.insert(0, str(TOOLS))
        import processer
        os.environ |= {"PROV": str(self.games), "BARN": "1"}
        self.addCleanup(lambda: [os.environ.pop(k) for k in ("PROV", "BARN")])
        with self.assertRaises(subprocess.TimeoutExpired):
            processer.run([self.env["GODOT"]], seconds=1)
        self.assertEqual(len(list(self.games.iterdir())), 2)
        self.assertTrue(self.wait(lambda: not self.living(), 2))

    def test_the_folder_of_a_failed_run_stays(self):
        run = self.tool("slumpklick.py", "match", "--klick", 40, GODOT="/bin/false")
        said = run.communicate(timeout=30)[0]
        self.assertEqual(run.returncode, 1, said)
        self.assertEqual(len(list(self.temp.glob("*/fel_*.txt"))), 1, said)

    def test_a_game_that_dies_on_its_way_out_is_a_failure(self):
        # Allt gick bra, spelet sade sig vara klart, och dog sedan när det stängdes.
        run = self.tool("slumpklick.py", "match", "--klick", 40, KOD="134")
        said = run.communicate(timeout=30)[0]
        self.assertEqual(run.returncode, 1, said)
        self.assertIn("slutade med kod 134", said)

    def test_the_folder_one_asks_for_is_used(self):
        run = self.tool("slumpklick.py", "match", "--klick", 40, "--mapp", self.temp / "min")
        self.assertEqual(run.communicate(timeout=30)[0].count("FEL"), 0)
        self.assertEqual([f.name for f in self.temp.iterdir()], ["min"])

    def test_playing_by_hand(self):
        def say(*args, **env):
            run = self.tool("spela.py", *args, **env)
            return run.communicate(timeout=40)[0], run.returncode

        self.assertIn("inte igång", say("t30")[0])
        self.assertEqual(say("start"), ("", 0))
        self.assertTrue(self.wait(self.living))
        self.assertIn("2 s, hastighet 1", say("t30")[0])
        # Den som startar en gång till får inte två spel som svarar i samma mapp.
        said, code = say("start")
        self.assertIn("redan", said)
        self.assertNotEqual(code, 0)
        self.assertEqual(len(self.living()), 1)
        # I en egen mapp går det.
        other = str(self.temp / "andra")
        self.assertEqual(say("start", SPELA=other)[1], 0)
        self.assertTrue(self.wait(lambda: len(self.living()) == 2))
        self.assertEqual(say("slut")[1], 0)
        self.assertEqual(len(self.living()), 1)
        self.assertIn("inte igång", say("t30")[0])
        self.assertIn("2 s, hastighet 1", say("t30", SPELA=other)[0])
        say("slut", SPELA=other)
        self.assertEqual(self.living(), [])

    def test_a_game_that_does_not_listen_is_ended_anyway(self):
        run = self.tool("spela.py", "start", ENVIS="1")
        run.communicate(timeout=10)
        self.assertTrue(self.wait(self.living))
        end = subprocess.run([sys.executable, "-c", "import spela; spela.end(seconds=0.5)"], cwd=TOOLS, env=self.env, timeout=10)
        self.assertEqual(end.returncode, 0)
        self.assertEqual(self.living(), [])

    def test_a_number_someone_else_has_got_is_left_alone(self):
        other = subprocess.Popen(["sleep", "60"])
        self.addCleanup(other.wait)
        self.addCleanup(other.kill)
        room = self.temp / "hallonkriget-spela"
        room.mkdir()
        (room / "process.txt").write_text(str(other.pid))
        said = self.tool("spela.py", "slut").communicate(timeout=10)[0]
        self.assertEqual(said, "")
        self.assertIsNone(other.poll(), "en främmande process stängdes")
        self.assertIn("inte igång", self.tool("spela.py", "t30").communicate(timeout=10)[0])


if __name__ == "__main__":
    unittest.main()
