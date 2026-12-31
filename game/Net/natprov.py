#!/usr/bin/env python3
"""Provar multiplayer med riktig ENet: flera Godot-processer utan fönster på den här datorn.

    python game/Net/natprov.py                         vanlig match, 3 minuter i normal fart
    python game/Net/natprov.py --fall alla --takt 4    alla fallen, med klockan fyra gånger så fort
    python game/Net/natprov.py --mot ../aldre          två versioner av spelet: den här mot en annan, byggd, kopia av repot

Fallen:
  normal    värd och gäst spelar hela tiden; alla kontrollsummor ska vara lika
  avvik     ett fel planteras hos gästen; båda ska stanna och säga samma tick
  ater      gästens process dödas och startas om; den ska räkna ikapp och spela klart. Går alltid
            i normal fart
  frys      gästen står still i 12 sekunder så att förbindelsen bryts; den ska ansluta igen och
            räkna ikapp. Går alltid i normal fart
  overtag   gästens process dödas för gott; datorn ska ta över efter 30 sekunder
  vardgar   tre spelare, och värden lämnar matchen; en gäst ska bli värd och de två spela klart
  hackig    gästens dator står still upp till en sekund om och om igen
  fyra      fyra spelare på kartan för fyra, och en av dem har en hackig dator
  varddod   likadant som vardgar, men värdens process dödas, så att gästerna först väntar i 30 sekunder
  storning  fyra spelare där var gäst har en egen dålig ledning (storning.py): 100–300 ms åt vart håll, i oordning,
            och 3 procent av paketen borta. En av dem har dessutom en hackig dator. Alltid i normal fart
  delad     två på samma gård mot en dator: båda ger order hela tiden, och ska se varandras
  deladdod  två mot två på två gårdar, och värdens process dödas: den andra på gården blir värd och sköter den, och
            datorn ska inte ta över någon
  avbrott   likadana ledningar, och en av dem är död i tio sekunder mitt i matchen. Alltid i normal fart

Kräver Godot 4.4 .NET (--godot eller miljövariabeln GODOT) och dotnet. Svarar med 0 om allt gick bra.
"""
import argparse
import json
import os
import pathlib
import re
import subprocess
import sys
import tempfile
import time

from storning import BadLine

REPO = pathlib.Path(__file__).resolve().parents[2]
GUESS = pathlib.Path(os.environ.get("LOCALAPPDATA", "")) / "Programs/Godot/Godot_v4.4.1-stable_mono_win64/Godot_v4.4.1-stable_mono_win64.exe"


CASES = ["normal", "avvik", "ater", "frys", "overtag", "hackig", "fyra", "vardgar", "varddod", "delad", "deladdod", "storning", "avbrott"]


class Failure(Exception):
    pass


class Peer:
    """En Godot-process och det den har skrivit i sin logg."""

    def __init__(self, opts, folder, label, role, repo=REPO, **extra):
        self.label = label
        self.log = folder / f"{label}.log"
        self.replay = folder / f"{label}.hkr"
        # tools/surfplatta_prov.py gör sina egna opts, och körs bara när spelet exporteras. Ett val som fattas där är av.
        rules = {**({"sikt": "ser"} if getattr(opts, "sikt", False) else {}), **({"platser": "ja"} if getattr(opts, "platser", False) else {})}
        args = {**dict(roll=role, namn=role, port=opts.port, minuter=opts.minuter, takt=opts.takt,
                       karta=opts.karta, logg=self.log, repris=self.replay), **rules, **extra}
        command = [str(opts.godot), "--headless", "--path", str(repo / "game"), "res://Net/Natprov.tscn", "--"]
        self.output = open(folder / f"{label}.godot.txt", "w", encoding="utf-8")
        self.process = subprocess.Popen(command + [f"--{k}={v}" for k, v in args.items()],
                                        stdout=self.output, stderr=subprocess.STDOUT)

    def lines(self, word):
        if not self.log.exists():
            return []
        text = self.log.read_text(encoding="utf-8", errors="replace")
        # Den sista raden kan vara halvskriven.
        return [l.split() for l in text.split("\n")[:-1] if l.startswith(word + " ")]

    def sums(self):
        found = {}
        for l in self.lines("SUMMA"):
            # Den som har börjat om räknar samma tick igen, och ska få samma svar.
            if found.setdefault(int(l[1]), l[2]) != l[2]:
                raise Failure(f"{self.label} räknade två olika svar för tick {l[1]}")
        return found

    def measured(self):
        """Det spelet mätte: försprång och väntan (se MATT i Natprov.cs)."""
        return json.loads(" ".join(self.lines("MATT")[-1][1:])) if self.lines("MATT") else {}

    def tick(self):
        return max(self.sums(), default=0)

    def kill(self):
        self.process.kill()
        self.process.wait()

    def close(self):
        if self.process.poll() is None:
            self.kill()
        self.output.close()


def wait(what, done, seconds, peers):
    end = time.monotonic() + seconds
    while time.monotonic() < end:
        if done():
            return
        for p in peers:
            if p.process.poll() not in (None, 0):
                raise Failure(f"{p.label} avslutades med {p.process.returncode}")
        time.sleep(0.2)
    raise Failure(f"väntade {seconds:.0f} s på {what}. " + ", ".join(f"{p.label}: tick {p.tick()}" for p in peers))


def compare(peers, last):
    """Alla ska ha samma regler, och ha räknat fram samma kontrollsumma var tionde tick, hela vägen."""
    if len(rules := {" ".join(l[3:]) for p in peers for l in p.lines("START")}) != 1:
        raise Failure(f"alla har inte samma regler: {rules}")
    for tick in range(10, last + 1, 10):
        values = {p.label: p.sums_cache.get(tick) for p in peers}
        if len(set(values.values())) != 1 or None in values.values():
            raise Failure(f"kontrollsummorna skiljer sig vid tick {tick}: {values}")
    return last // 10


def compare_replays(a, b):
    result = subprocess.run(["dotnet", "run", "--project", str(REPO / "sim.cli"), "-c", "Release", "--", "jamfor", str(a.replay), str(b.replay)],
                            capture_output=True, text=True, encoding="utf-8", errors="replace")
    return result.returncode, result.stdout.strip()


def run_without_host(case, opts, folder):
    """Värden försvinner efter en tredjedel. Gästerna ska mötas hos den första av dem och spela klart, lika."""
    opts = argparse.Namespace(**{**vars(opts), "karta": for_four(opts.karta)})
    last = opts.minuter * 600
    playtime = opts.minuter * 60 / opts.takt
    slack = 60
    host = Peer(opts, folder, "vard", "vard", spelare=3, **({"lamna": last // 3} if case == "vardgar" else {}))
    peers = [host]
    try:
        wait("att värden öppnar porten", lambda: host.lines("REDO"), slack, peers)
        for label in ("gast", "gast2"):
            peers.append(Peer(opts, folder, label, "gast", namn=label))
            wait("att gästen är med i lobbyn", lambda: any(label + ":" in " ".join(l) for l in host.lines("LOBBY")), slack, peers)
        wait("att matchen börjar", lambda: all(p.lines("START") for p in peers), slack, peers)
        wait("en tredjedel av matchen", lambda: peers[1].tick() >= last // 3 - 20, playtime + slack, peers)
        guests = peers[1:]
        if case == "varddod":
            host.kill()
        gone = time.monotonic()
        wait("att en gäst blir värd", lambda: any(p.lines("VARD") for p in guests), 2 * slack, guests)
        waited = time.monotonic() - gone
        wait("att matchen är slut", lambda: all(p.lines("KLART") for p in guests), playtime + 2 * slack, guests)
        for p in guests:
            p.sums_cache = p.sums()
        wait("att processerna avslutas", lambda: all(p.process.poll() == 0 for p in guests), slack, guests)
        if [len(p.lines("VARD")) for p in guests] != [1, 0]:
            raise Failure("den första gästen och ingen annan ska bli värd")
        # Den gäst som är klar först går, och då tar datorn över också den. Det första övertagandet är värdens.
        taken = [p.lines("OVERTAG")[0][1:] for p in guests]
        if taken[0] != taken[1] or taken[0][0] != "0":
            raise Failure(f"datorn tog inte över värdens gård på samma tick: {taken}")
        count = compare(guests, last)
        code, text = compare_replays(*guests)
        if code != 0:
            raise Failure(f"repriserna skiljer sig:\n{text}")
        return f"en gäst blev värd efter {waited:.0f} s, datorn tog över värdens gård vid tick {taken[0][1]}, {count} kontrollsummor lika hos båda gästerna och repriserna lika"
    finally:
        for p in peers:
            p.close()


def for_four(karta):
    """Kartan för fyra: hallonbacken, eller Stora slaget när provet går på ett slagfält."""
    return "stora_slaget" if karta in ("slagfaltet", "stora_slaget") else "hallonbacken"


def run_four(opts, folder, line=None, cut=0):
    """Fyra processer på kartan för fyra, alla klickar på måfå hela tiden. line: (kortast, längst, procent borta) för gästernas ledningar."""
    opts = argparse.Namespace(**{**vars(opts), "karta": for_four(opts.karta)})
    last = opts.minuter * 600
    slack = 60
    host = Peer(opts, folder, "vard", "vard", spelare=4)
    peers, lines = [host], []
    try:
        wait("att värden öppnar porten", lambda: host.lines("REDO"), slack, peers)
        # Alla ansluter på en gång.
        for i, label in enumerate(("gast", "gast2", "gast3")):
            port = {}
            if line:
                lines.append(BadLine(opts.port + 41 + i, opts.port, *line, seed=1958 + i))
                lines[-1].start()
                port = {"port": opts.port + 41 + i}
            peers.append(Peer(opts, folder, label, "gast", namn=label, **port, **({"hack": 1} if label == "gast3" else {})))
        wait("att matchen börjar", lambda: all(p.lines("START") for p in peers), 2 * slack, peers)
        started = time.monotonic()
        if cut:
            wait("en tredjedel av matchen", lambda: host.tick() >= last // 3, opts.minuter * 60 / opts.takt + slack, peers)
            lines[1].cut(cut)
        wait("att matchen är slut", lambda: all(p.lines("KLART") for p in peers), 2 * opts.minuter * 60 / opts.takt + 2 * slack, peers)
        seconds = time.monotonic() - started
        for p in peers:
            p.sums_cache = p.sums()
        wait("att processerna avslutas", lambda: all(p.process.poll() == 0 for p in peers), slack, peers)
        count = compare(peers, last)
        for guest in peers[1:]:
            code, text = compare_replays(host, guest)
            if code != 0:
                raise Failure(f"repriserna skiljer sig:\n{text}")
        told = f"{count} kontrollsummor lika hos alla fyra på {seconds:.0f} s, repriserna lika. Slut vid tick {' '.join(host.lines('KLART')[0][1:])}"
        if cut and not any("tappat" in " ".join(l) or "Väntar på gast2" in " ".join(l) for p in peers for l in p.lines("BESKED")):
            raise Failure("avbrottet märktes aldrig, så provet prövade ingenting")
        for p in peers:
            told += f"\n    {p.label}: {p.measured()}"
        for l in lines:
            told += f"\n    ledning: {l}"
        return told
    finally:
        for l in lines:
            l.stop()
        for p in peers:
            p.close()


def wrong_about_farms(texts):
    """
    Det första av en spelares besked i deladdod som säger fel om vad som händer när tiden är ute, eller None. Datorn tar över bara när
    alla på en gård är borta, och annars går matchen vidare. Har spelaren märkt att den gamla värden är död räknas den som borta, också
    när beskedet inte nämner den: matchen kan ha dess listor och bara vänta på de andra.
    """
    dead = set()
    for text in texts:
        if any(sign in text for sign in ("vard är borta", "Du är värd nu")):
            dead = {"vard"}
        if not (said := re.search(r"Väntar på (.*?)\. (Datorn tar över|Matchen går vidare)", text)):
            continue
        away = set(said[1].split(" och ")) | dead
        empty = any(farm <= away for farm in ({"vard", "gast2"}, {"gast", "gast3"}))
        if empty != (said[2] == "Datorn tar över"):
            return text
    return None


def run_shared(case, opts, folder):
    """Två på samma gård, mot en dator eller mot två andra. I deladdod försvinner värden, och den andra på gården ska sköta den."""
    last = opts.minuter * 600
    playtime = opts.minuter * 60 / opts.takt
    slack = 60
    dies = case == "deladdod"
    host = Peer(opts, folder, "vard", "vard", **(dict(spelare=4) if dies else dict(spelare=3, datorer=1)))
    peers = [host]
    try:
        wait("att värden öppnar porten", lambda: host.lines("REDO"), slack, peers)
        for label, mate in (("gast", None), ("gast2", "vard"), ("gast3", "gast")) if dies else (("gast", "vard"),):
            peers.append(Peer(opts, folder, label, "gast", namn=label, **({"dela": mate} if mate else {})))
            wait("att gästen är med i lobbyn", lambda: any(label + ":" in " ".join(l) for l in host.lines("LOBBY")), slack, peers)
        wait("att matchen börjar", lambda: all(p.lines("START") for p in peers), slack, peers)
        farms = [int(p.lines("START")[0][2]) for p in peers]
        if farms != ([0, 1, 0, 1] if dies else [0, 0]):
            raise Failure(f"de sitter på fel gårdar: {farms}")
        if dies:
            wait("en tredjedel av matchen", lambda: peers[2].tick() >= last // 3, playtime + slack, peers)
            host.kill()
            peers = peers[1:]
        wait("att matchen är slut", lambda: all(p.lines("KLART") for p in peers), playtime + 3 * slack, peers)
        for p in peers:
            p.sums_cache = p.sums()
        wait("att processerna avslutas", lambda: all(p.process.poll() == 0 for p in peers), slack, peers)
        count = compare(peers, last)
        for other in peers[1:]:
            code, text = compare_replays(peers[0], other)
            if code != 0:
                raise Failure(f"repriserna skiljer sig:\n{text}")
        told = f"{count} kontrollsummor lika hos alla {len(peers)}, repriserna lika"
        if dies:
            if [len(p.lines("VARD")) for p in peers].count(1) != 1:
                raise Failure("en gäst och ingen annan ska bli värd")
            for p in peers:
                if (fault := wrong_about_farms([" ".join(l) for l in p.lines("BESKED")])):
                    raise Failure(f"spelet sa fel om vad som händer med gården: {fault}")
            keeper = next(p for p in peers if p.label == "gast2")
            told += f". Värden försvann vid tick {keeper.lines('OVERTAG')[0][2]} och gast2 skötte gården"
            told += "\n    " + "\n    ".join(" ".join(l) for l in keeper.lines("BESKED"))
        for p in peers:
            if p.lines("DELAT"):
                picks, orders = map(int, p.lines("DELAT")[0][1:])
                told += f"\n    {p.label} såg {picks} val och {orders} order av den andra"
                if not picks or not orders:
                    raise Failure(f"{p.label} såg inte vad den andra gjorde")
        return told
    finally:
        for p in [host] + peers:
            p.close()


def run(case, opts, folder):
    folder.mkdir(parents=True)
    if case in ("delad", "deladdod"):
        return run_shared(case, opts, folder)
    if case == "fyra":
        return run_four(opts, folder)
    if case in ("storning", "avbrott"):
        return run_four(argparse.Namespace(**{**vars(opts), "takt": 1}), folder, line=(100, 300, 3), cut=10 if case == "avbrott" else 0)
    if case in ("vardgar", "varddod"):
        return run_without_host(case, opts, folder)
    # Datorn tar över efter 30 sekunder på klockan. Går den fyra gånger så fort hinner Godot inte starta om på den tiden.
    if case in ("frys", "ater"):
        opts = argparse.Namespace(**{**vars(opts), "takt": 1})
    last = opts.minuter * 600
    playtime = opts.minuter * 60 / opts.takt
    slack = 60
    host = Peer(opts, folder, "vard", "vard")
    peers = [host]
    try:
        wait("att värden öppnar porten", lambda: host.lines("REDO"), slack, peers)
        guest = Peer(opts, folder, "gast", "gast", **{"avvik": {"avvik": last // 2 + 4}, "hackig": {"hack": 2}, "frys": {"frys": f"{last // 3},12"}}.get(case, {}))
        peers.append(guest)
        wait("att matchen börjar", lambda: all(p.lines("START") for p in peers), slack, peers)
        started = time.monotonic()

        if case == "avvik":
            wait("att spelen går isär", lambda: all(p.lines("AVVIKELSE") for p in peers), playtime + slack, peers)
            wait("att båda sparar", lambda: all(p.process.poll() == 0 for p in peers), slack, peers)
            expected = last // 2 + 10
            found = [int(p.lines("AVVIKELSE")[0][1]) for p in peers]
            if found != [expected, expected]:
                raise Failure(f"felet planterades före tick {expected} men spelarna sa {found}")
            code, text = compare_replays(host, guest)
            if code != 1 or f"tick {expected}." not in text or "B stämmer inte" not in text:
                raise Failure(f"jamfor hittade inte felet:\n{text}")
            return f"planterat vid tick {expected - 6}, upptäckt av båda vid {expected}, och jamfor pekar ut gästen"

        if case in ("ater", "overtag"):
            wait("en tredjedel av matchen", lambda: guest.tick() >= last // 3, playtime + slack, peers)
            guest.kill()
            peers.remove(guest)
            guest.output.close()
        if case == "ater":
            time.sleep(3)
            guest = Peer(opts, folder, "gast_igen", "gast")
            peers.append(guest)

        wait("att matchen är slut", lambda: all(p.lines("KLART") for p in peers), 2 * playtime + 2 * slack, peers)
        seconds = time.monotonic() - started
        for p in peers:
            p.sums_cache = p.sums()
        wait("att processerna avslutas", lambda: all(p.process.poll() == 0 for p in peers), slack, peers)

        if case == "overtag":
            taken = host.lines("OVERTAG")
            if len(taken) != 1 or taken[0][1] != "1":
                raise Failure(f"datorn tog inte över: {taken}")
            code, text = compare_replays(host, host)
            if code != 0:
                raise Failure(f"värdens repris går inte att spela upp:\n{text}")
            return f"datorn tog över gästens gård vid tick {taken[0][2]} och matchen fortsatte till {last}"

        count = compare(peers, last)
        code, text = compare_replays(host, guest)
        if code != 0:
            raise Failure(f"repriserna skiljer sig:\n{text}")
        if case == "frys" and not any("Tappade kontakten" in " ".join(l) for l in guest.lines("BESKED")):
            raise Failure("gästens förbindelse bröts aldrig, så provet prövade ingenting")
        end = " ".join(host.lines("KLART")[0][1:])
        return f"{count} kontrollsummor lika hos båda på {seconds:.0f} s, repriserna lika, regler {' '.join(host.lines('START')[0][3:])}. Slut vid tick {end}"
    finally:
        for p in peers:
            p.close()


def run_versions(opts, folder, other):
    """Åt bägge hållen: den som ansluter ska få nej direkt, och få veta varför på det sätt som dess egen version kan säga det."""
    said = []
    for name, host_repo, guest_repo in (("vi-ar-vard", REPO, other), ("vi-ansluter", other, REPO)):
        (folder / name).mkdir(parents=True)
        host = Peer(opts, folder / name, "vard", "vard", repo=host_repo)
        peers = [host]
        try:
            wait("att värden är redo", lambda: host.lines("REDO"), 60, peers)
            guest = Peer(opts, folder / name, "gast", "gast", repo=guest_repo)
            peers.append(guest)
            wait("att gästen får svar", lambda: guest.lines("SLUT"), 60, [guest])
            answer = guest.lines("SLUT")[0]
            if answer[1] not in ("OtherProtocol", "OtherVersion"):
                raise Failure(f"{name}: gästen fick svaret {' '.join(answer)}")
            if host.process.poll() is not None or host.lines("START"):
                raise Failure(f"{name}: värdens lobby klarade inte en gäst med en annan version")
            said.append(f"{name}: {' '.join(answer[1:])}")
        finally:
            for p in peers:
                p.close()
    return "gästen fick nej åt bägge hållen, och lobbyn stod kvar\n    " + "\n    ".join(said)


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--fall", default="normal", choices=CASES + ["alla"])
    parser.add_argument("--mot", type=pathlib.Path, help="mappen med en annan version av spelet, byggd")
    parser.add_argument("--minuter", type=int, default=3, help="speltid")
    parser.add_argument("--takt", type=int, default=1, help="klockans fart; 1 är som i spelet")
    parser.add_argument("--port", type=int, default=7958)
    parser.add_argument("--karta", default="grannarna")
    parser.add_argument("--sikt", action="store_true", help="värden väljer Bara det man ser, och alla ska få det")
    parser.add_argument("--platser", action="store_true", help="värden väljer platserna på kartan, och alla ska få det")
    parser.add_argument("--godot", default=os.environ.get("GODOT", str(GUESS)))
    opts = parser.parse_args()
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")

    # Jämförelsen körs med dotnet run, och ska inte behöva bygga mitt i ett prov.
    subprocess.run(["dotnet", "build", str(REPO / "sim.cli"), "-c", "Release", "-v", "q", "--nologo"], check=True, stdout=subprocess.DEVNULL)
    root = pathlib.Path(tempfile.mkdtemp(prefix="hallonkriget_natprov_"))
    cases = ["versioner"] if opts.mot else CASES if opts.fall == "alla" else [opts.fall]
    failed = 0
    for case in cases:
        try:
            print(f"{case}: {run_versions(opts, root / case, opts.mot.resolve()) if opts.mot else run(case, opts, root / case)}", flush=True)
        except Failure as e:
            failed += 1
            print(f"{case}: FEL, {e}", flush=True)
    print(f"Loggar och repriser: {root}")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
