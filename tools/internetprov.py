#!/usr/bin/env python3
"""Provar anslutningen över ett låtsat internet: två hem med var sin router, på en enda Linuxdator.

    sudo python3 tools/internetprov.py                 alla fallen
    sudo python3 tools/internetprov.py --fall upnp     ett av dem

Varje dator och router är ett eget nätverksnamnrum i Linux (ip netns), och routrarna översätter adresser (nftables,
masquerade) som en hemrouter gör: det som kommer utifrån släpps bara in som svar på något som har gått ut. Bägge hemmen har
nätet 192.168.1, som de flesta har. Spelet är det riktiga, två Godot-processer utan fönster (game/Net/Natprov.tscn), och
gästen får bara den rad som värden skulle ha klistrat in i chatten.

Fallen:
  upnp       värdens router har UPnP: porten öppnas av sig själv, och de spelar en match
  stangd     routern svarar inte på UPnP: värden får veta det, och gästen får veta varför det inte går
  handen     porten är öppnad för hand och värden har skrivit in sin adress utifrån: de spelar
  delad      leverantören har en router till som delas av flera kunder: värden får veta att det inte går utifrån
  privat     samma stängda router, men bägge är med i ett privat nät (som Tailscale): de spelar
  hemma      gästen sitter i samma hem: samma inbjudan fungerar där
  arvinge    tre spelare, två av dem i värdens hem; värden stänger, och gästen utifrån hittar till den nya värden

  halslag    inget spel, bara paket: går det att slå hål genom bägge routrarna utan en server? Provas mot routrar som
             behåller portnumret och mot sådana som byter det

Det här är inget riktigt internet. Kräver Linux, root, iproute2, nftables, miniupnpd och Godot (GODOT).
"""
import argparse
import os
import pathlib
import shutil
import socket
import subprocess
import sys
import tempfile
import time

REPO = pathlib.Path(__file__).resolve().parents[1]
CASES = ["upnp", "stangd", "handen", "delad", "privat", "hemma", "arvinge", "halslag"]
PORT = 7958
HOST_OUTSIDE, GUEST_OUTSIDE, SHARED_OUTSIDE = "81.224.13.7", "81.224.13.99", "81.224.13.50"


class Failure(Exception):
    pass


def sh(*args, check=True, text=None):
    result = subprocess.run([str(a) for a in args], capture_output=True, text=True, input=text)
    if check and result.returncode != 0:
        raise RuntimeError(f"{' '.join(map(str, args))}: {result.stderr.strip()}")
    return result.stdout


class World:
    """Namnrummen, kablarna och routrarna. Allt heter något på hk- och tas bort efteråt."""

    def __init__(self, folder):
        self.folder, self.spaces, self.processes, self.cables = folder, [], [], 0

    def space(self, name):
        sh("ip", "netns", "add", f"hk-{name}")
        self.spaces.append(name)
        self.run(name, "ip", "link", "set", "lo", "up")
        return name

    def run(self, name, *args, **kw):
        return sh("ip", "netns", "exec", f"hk-{name}", *args, **kw)

    def switch(self, name):
        """En switch: internet, eller nätet i ett hem."""
        self.space(name)
        self.run(name, "ip", "link", "add", "br0", "type", "bridge")
        self.run(name, "ip", "link", "set", "br0", "up")
        return name

    def cable(self, space, card, switch, address):
        self.cables += 1
        a, b = f"hka{self.cables}", f"hkb{self.cables}"
        sh("ip", "link", "add", a, "type", "veth", "peer", "name", b)
        sh("ip", "link", "set", a, "netns", f"hk-{space}")
        sh("ip", "link", "set", b, "netns", f"hk-{switch}")
        self.run(space, "ip", "link", "set", a, "name", card)
        self.run(space, "ip", "addr", "add", address, "dev", card)
        self.run(space, "ip", "link", "set", card, "up")
        self.run(switch, "ip", "link", "set", b, "master", "br0")
        self.run(switch, "ip", "link", "set", b, "up")

    def router(self, name, wan, lan, outside, gateway=None, inside="192.168.1.1/24", upnp=False, forward=None, scramble=False):
        self.space(name)
        self.cable(name, "wan", wan, outside)
        self.cable(name, "lan", lan, inside)
        if gateway:
            self.run(name, "ip", "route", "add", "default", "via", gateway)
        self.run(name, "sysctl", "-qw", "net.ipv4.ip_forward=1")
        # Som i en vanlig router: ut får man, in kommer bara svar och det som har släppts in på en port.
        opened = f"iifname wan udp dport {forward[0]} dnat ip to {forward[1]};" if forward else ""
        self.run(name, "nft", "-f", "-", text=f"""
            table inet hem {{
                chain in {{ type filter hook input priority 0; policy accept; iifname wan ct state new drop; }}
                chain upnp {{ }}
                chain genom {{ type filter hook forward priority 0; policy drop;
                    ct state established,related accept; iifname lan accept; ct status dnat accept; jump upnp; }}
                chain upnp_in {{ }}
                chain upnp_ut {{ }}
                chain fore {{ type nat hook prerouting priority -100; jump upnp_in; {opened} }}
                chain efter {{ type nat hook postrouting priority 100; jump upnp_ut; oifname wan masquerade {"fully-random" if scramble else ""}; }}
            }}""")
        if upnp:
            config = self.folder / f"{name}.conf"
            config.write_text("\n".join([
                "ext_ifname=wan", "listening_ip=lan", "enable_upnp=yes", "enable_natpmp=no", "secure_mode=yes", "system_uptime=yes",
                "upnp_table_name=hem", "upnp_nat_table_name=hem", "upnp_forward_chain=upnp",
                "upnp_nat_chain=upnp_in", "upnp_nat_postrouting_chain=upnp_ut", "lease_file=", "uuid=00000000-0000-0000-0000-000000001958",
                "allow 1024-65535 0.0.0.0/0 1024-65535", ""]), encoding="utf-8")
            self.start(name, ["miniupnpd", "-d", "-f", config, "-P", self.folder / f"{name}.pid"], f"{name}.upnp.txt")
        return name

    def computer(self, name, home, address, gateway="192.168.1.1"):
        self.space(name)
        self.cable(name, "eth0", home, f"{address}/24")
        self.run(name, "ip", "route", "add", "default", "via", gateway)
        return name

    def start(self, space, command, log, env=None):
        out = open(self.folder / log, "w", encoding="utf-8")
        process = subprocess.Popen(["ip", "netns", "exec", f"hk-{space}", *map(str, command)], stdout=out, stderr=subprocess.STDOUT, env=env)
        self.processes.append((process, out))
        return process

    def close(self):
        for process, out in reversed(self.processes):
            if process.poll() is None:
                process.terminate()
                try:
                    process.wait(5)
                except subprocess.TimeoutExpired:
                    process.kill()
                    process.wait()
            out.close()
        for name in self.spaces:
            sh("ip", "netns", "del", f"hk-{name}", check=False)


class Player:
    def __init__(self, world, opts, computer, label, role, **extra):
        self.label, self.log, self.world, self.computer = label, world.folder / f"{label}.log", world, computer
        args = dict(roll=role, namn=label, port=PORT, minuter=opts.minuter, takt=opts.takt, logg=self.log, repris=world.folder / f"{label}.hkr", **extra)
        home = world.folder / f"{label}_hem"
        home.mkdir()
        self.process = world.start(computer, [opts.godot, "--headless", "--path", REPO / "game", "res://Net/Natprov.tscn", "--", *(f"--{k}={v}" for k, v in args.items())],
                                   f"{label}.godot.txt", env={**os.environ, "XDG_DATA_HOME": str(home)})

    def lines(self, word):
        if not self.log.exists():
            return []
        text = self.log.read_text(encoding="utf-8", errors="replace")
        return [l[len(word) + 1:] for l in text.split("\n")[:-1] if l.startswith(word + " ")]

    def sums(self):
        return dict(l.split() for l in self.lines("SUMMA"))

    def wait(self, word, seconds):
        end = time.monotonic() + seconds
        while time.monotonic() < end:
            if self.lines(word):
                return self.lines(word)[-1]
            if self.process.poll() not in (None, 0):
                raise Failure(f"{self.label} avslutades med {self.process.returncode}")
            time.sleep(0.2)
        raise Failure(f"{self.label} skrev aldrig {word}. Sist: {self.log.read_text(encoding='utf-8').splitlines()[-3:] if self.log.exists() else 'ingenting'}")


def same(players, last):
    sums = [p.sums() for p in players]
    for tick in range(10, last + 1, 10):
        values = {s.get(str(tick)) for s in sums}
        if len(values) != 1 or None in values:
            raise Failure(f"kontrollsummorna skiljer sig vid tick {tick}: {values}")
    return last // 10


def two_homes(world, outer="inet", **router):
    world.switch("inet")
    world.switch("hem1")
    world.switch("hem2")
    world.router("rv", outer, "hem1", f"{HOST_OUTSIDE}/24", **router)
    world.router("rg", "inet", "hem2", f"{GUEST_OUTSIDE}/24")
    world.computer("vard", "hem1", "192.168.1.10")
    world.computer("gast", "hem2", "192.168.1.20")


def play(world, opts, invited=None, guest_at="gast", **host_args):
    """Värden öppnar, gästen klistrar in, och de spelar klart. Svarar med vad som hände."""
    host = Player(world, opts, "vard", "Aron", "vard", router="ja", **host_args)
    router = host.wait("ROUTER", 60)
    invite = host.wait("INBJUDAN", 5)
    guest = Player(world, opts, guest_at, "Kalle", "gast", inbjudan=invite)
    guest.wait("START", 60)
    for p in (host, guest):
        p.wait("KLART", opts.minuter * 60 / opts.takt + 90)
    return router, invite, f"{same([host, guest], opts.minuter * 600)} kontrollsummor lika"


def fail(world, opts):
    """Värden får sitt besked och gästen sitt. Ingen match."""
    host = Player(world, opts, "vard", "Aron", "vard", router="ja")
    router = host.wait("ROUTER", 60)
    guest = Player(world, opts, "gast", "Kalle", "gast", inbjudan=host.wait("INBJUDAN", 5))
    return router, guest.wait("SLUT", 60)


def case_upnp(world, opts):
    two_homes(world, upnp=True)
    router, invite, result = play(world, opts)
    if router != f"Open {HOST_OUTSIDE}":
        raise Failure(f"routern svarade {router}")
    left = [l for l in world.run("rv", "nft", "list", "chain", "inet", "hem", "upnp_in").splitlines() if "dnat" in l]
    end = time.monotonic() + 15
    while left and time.monotonic() < end:
        time.sleep(0.5)
        left = [l for l in world.run("rv", "nft", "list", "chain", "inet", "hem", "upnp_in").splitlines() if "dnat" in l]
    if left:
        raise Failure(f"porten är fortfarande öppen i routern efteråt: {left}")
    return f"routern öppnade porten, \"{invite}\" räckte, {result}, och porten stängdes efteråt"


def case_stangd(world, opts):
    two_homes(world)
    router, end = fail(world, opts)
    if not router.startswith("Silent"):
        raise Failure(f"routern svarade {router}")
    return f"värden får veta att routern inte svarade, och gästen: \"{end}\""


def case_handen(world, opts):
    two_homes(world, forward=(PORT, f"192.168.1.10:{PORT}"))
    _, _, result = play(world, opts, utifran=HOST_OUTSIDE)
    return f"porten öppnad för hand och adressen inskriven: {result}"


def case_delad(world, opts):
    world.switch("inet")
    world.switch("leverantor")
    world.router("rl", "inet", "leverantor", f"{SHARED_OUTSIDE}/24", inside="100.64.0.1/16")
    world.switch("hem1")
    world.switch("hem2")
    world.router("rv", "leverantor", "hem1", "100.64.5.2/16", gateway="100.64.0.1", upnp=True)
    world.router("rg", "inet", "hem2", f"{GUEST_OUTSIDE}/24")
    world.computer("vard", "hem1", "192.168.1.10")
    world.computer("gast", "hem2", "192.168.1.20")
    router, end = fail(world, opts)
    if not router.startswith("Shared"):
        raise Failure(f"routern svarade {router}")
    return f"värden får veta att leverantören delar adressen, och gästen: \"{end}\""


def case_privat(world, opts):
    two_homes(world)
    # Det privata nätet är en kabel till mellan datorerna, med adresser som Tailscales. Tunneln i sig provas inte.
    world.switch("privat")
    world.cable("vard", "tailscale0", "privat", "100.101.7.1/10")
    world.cable("gast", "tailscale0", "privat", "100.101.7.2/10")
    router, invite, result = play(world, opts)
    return f"routern är stängd ({router.strip()}) men inbjudan har adressen i det privata nätet: {result}"


def case_hemma(world, opts):
    two_homes(world, upnp=True)
    world.computer("bror", "hem1", "192.168.1.11")
    _, _, result = play(world, opts, guest_at="bror")
    return f"gästen i samma hem kom in med samma inbjudan: {result}"


def case_arvinge(world, opts):
    two_homes(world, upnp=True)
    world.computer("bror", "hem1", "192.168.1.11")
    last = opts.minuter * 600
    host = Player(world, opts, "vard", "Aron", "vard", router="ja", spelare=3, karta="hallonbacken", lamna=last // 3)
    host.wait("ROUTER", 60)
    invite = host.wait("INBJUDAN", 5)
    guests = []
    for computer, name in (("bror", "Lisa"), ("gast", "Kalle")):
        guests.append(Player(world, opts, computer, name, "gast", inbjudan=invite))
        end = time.monotonic() + 60
        while not any(name + ":" in l for l in host.lines("LOBBY")):
            if time.monotonic() > end:
                raise Failure(f"{name} kom aldrig in i lobbyn")
            time.sleep(0.2)
    guests[0].wait("VARD", opts.minuter * 60 / opts.takt + 120)
    for p in guests:
        p.wait("KLART", opts.minuter * 60 / opts.takt + 120)
    return f"Lisa i värdens hem blev värd, hennes port öppnades och Kalle hittade dit utifrån: {same(guests, last)} kontrollsummor lika"


PUNCH = """
import socket, sys, time
port, there = int(sys.argv[1]), (sys.argv[2], int(sys.argv[1]))
s = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
s.bind(("0.0.0.0", port))
s.settimeout(0.1)
end, got = time.time() + 4, 0
while time.time() < end:
    s.sendto(b"hallon", there)
    try:
        s.recvfrom(100)
        got += 1
    except OSError:
        pass
print(got)
"""


def case_halslag(world, opts):
    """Bägge skickar till den andras yttre adress samtidigt, från samma port som de tar emot på."""
    answers = []
    for name, scramble, shared in (("bägge routrarna behåller portnumret", (False, False), False), ("värdens router byter portnummer", (True, False), False),
                                   ("värdens leverantör har en router till", (False, False), True)):
        inner = World(world.folder)
        try:
            if shared:
                inner.switch("inet")
                inner.switch("leverantor")
                inner.router("rl", "inet", "leverantor", f"{SHARED_OUTSIDE}/24", inside="100.64.0.1/16", scramble=True)
                inner.switch("hem1")
                inner.router("rv", "leverantor", "hem1", "100.64.5.2/16", gateway="100.64.0.1")
            else:
                inner.switch("inet")
                inner.switch("hem1")
                inner.router("rv", "inet", "hem1", f"{HOST_OUTSIDE}/24", scramble=scramble[0])
            inner.switch("hem2")
            inner.router("rg", "inet", "hem2", f"{GUEST_OUTSIDE}/24", scramble=scramble[1])
            inner.computer("vard", "hem1", "192.168.1.10")
            inner.computer("gast", "hem2", "192.168.1.20")
            command = ["ip", "netns", "exec"]
            a = subprocess.Popen([*command, "hk-vard", sys.executable, "-c", PUNCH, str(PORT), GUEST_OUTSIDE], stdout=subprocess.PIPE, text=True)
            b = subprocess.Popen([*command, "hk-gast", sys.executable, "-c", PUNCH, str(PORT), SHARED_OUTSIDE if shared else HOST_OUTSIDE], stdout=subprocess.PIPE, text=True)
            got = int(a.communicate(timeout=20)[0]), int(b.communicate(timeout=20)[0])
            answers.append(f"{name}: {'går' if min(got) > 0 else 'går inte'} ({got[0]} och {got[1]} paket fram)")
        finally:
            inner.close()
    return "; ".join(answers)


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--fall", default="alla", choices=CASES + ["alla"])
    parser.add_argument("--minuter", type=int, default=2, help="speltid")
    parser.add_argument("--takt", type=int, default=2, help="klockans fart; 1 är som i spelet")
    parser.add_argument("--godot", default=os.environ.get("GODOT", "godot"))
    opts = parser.parse_args()
    if sys.platform != "linux" or os.geteuid() != 0:
        sys.exit("Provet behöver Linux och root, för nätverksnamnrummen.")
    for tool in ("ip", "nft", "miniupnpd"):
        if shutil.which(tool) is None:
            sys.exit(f"{tool} finns inte. Installera iproute2, nftables och miniupnpd.")
    root = pathlib.Path(tempfile.mkdtemp(prefix="hallonkriget_internetprov_"))
    failed = 0
    for case in CASES if opts.fall == "alla" else [opts.fall]:
        folder = root / case
        folder.mkdir()
        world = World(folder)
        try:
            print(f"{case}: {globals()['case_' + case](world, opts)}", flush=True)
        except (Failure, RuntimeError) as e:
            failed += 1
            print(f"{case}: FEL, {e}", flush=True)
        finally:
            world.close()
    print(f"Loggar: {root}")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
