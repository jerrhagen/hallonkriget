"""En dålig ledning: tar emot UDP på en port och skickar vidare till en annan, sent, i oordning, och ibland inte alls.

Används av natprov.py. Går också att köra för sig, för två fönster på samma dator:

    python game/Net/storning.py 7999 7958 --fran 100 --till 300 --tappar 3

och låt gästen ansluta till 127.0.0.1:7999. Fördröjningen gäller i varje riktning.
"""
import argparse
import heapq
import random
import selectors
import socket
import threading
import time


class BadLine(threading.Thread):
    def __init__(self, port, target, low=0, high=0, loss=0, seed=1958):
        super().__init__(daemon=True)
        self.target, self.low, self.high, self.loss = ("127.0.0.1", target), low, high, loss
        self.random = random.Random(seed)
        self.front = self.open(("127.0.0.1", port))
        self.selector = selectors.DefaultSelector()
        self.selector.register(self.front, selectors.EVENT_READ, None)
        self.backs, self.waiting, self.count = {}, [], 0
        self.sent = self.lost = self.swapped = 0
        self.newest = {}
        self.cut_until = 0
        self.running = True

    @staticmethod
    def open(address):
        s = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
        s.bind(address)
        s.setblocking(False)
        return s

    def cut(self, seconds):
        """Inget kommer fram på så länge, åt något håll."""
        self.cut_until = time.monotonic() + seconds

    def stop(self):
        self.running = False

    def carry(self, data, sock, to, way):
        now = time.monotonic()
        self.sent += 1
        if now < self.cut_until or self.random.random() * 100 < self.loss:
            self.lost += 1
            return
        due = now + self.random.uniform(self.low, self.high) / 1000
        if due < self.newest.get(way, 0):
            self.swapped += 1
        self.newest[way] = max(due, self.newest.get(way, 0))
        self.count += 1
        heapq.heappush(self.waiting, (due, self.count, data, sock, to))

    def run(self):
        while self.running:
            left = self.waiting[0][0] - time.monotonic() if self.waiting else 0.05
            for key, _ in self.selector.select(max(0, min(left, 0.05))):
                while True:
                    try:
                        data, sender = key.fileobj.recvfrom(65536)
                    except OSError:
                        break
                    if key.data is None:
                        back = self.backs.get(sender)
                        if back is None:
                            back = self.backs[sender] = self.open(("127.0.0.1", 0))
                            self.selector.register(back, selectors.EVENT_READ, sender)
                        self.carry(data, back, self.target, (sender, 0))
                    else:
                        self.carry(data, self.front, key.data, (key.data, 1))
            now = time.monotonic()
            while self.waiting and self.waiting[0][0] <= now:
                _, _, data, sock, to = heapq.heappop(self.waiting)
                try:
                    sock.sendto(data, to)
                except OSError:
                    pass
        for s in [self.front, *self.backs.values()]:
            s.close()

    def __str__(self):
        return f"{self.sent} paket, {self.lost} borta, {self.swapped} omkastade"


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("port", type=int)
    parser.add_argument("till_port", type=int)
    parser.add_argument("--fran", type=float, default=100, help="kortaste fördröjning i ms")
    parser.add_argument("--till", type=float, default=300, help="längsta fördröjning i ms")
    parser.add_argument("--tappar", type=float, default=3, help="procent av paketen som försvinner")
    opts = parser.parse_args()
    line = BadLine(opts.port, opts.till_port, opts.fran, opts.till, opts.tappar)
    line.start()
    try:
        while True:
            time.sleep(5)
            print(line, flush=True)
    except KeyboardInterrupt:
        line.stop()
