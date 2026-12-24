"""Skriver om folkets rörelser i folk_rig.json ur källorna och låter bilderna vara.

    python3 art/people/bara_rorelser.py          # skriver filen (tio sekunder)
    python3 art/people/bara_rorelser.py --prov   # säger bara om den är gammal

För den som har ändrat i gester.py, rorelser.py eller stridsrorelser.py men inte har ritat om någon del. render.py folk
gör detsamma och ritar dessutom om arken, och på en annan dator kan delarna då packas på andra platser: femton megabyte
bilder ändras fast ingenting syns. Här behålls delarnas platser, så arken som är incheckade stämmer fortfarande.
"""
import json
import sys
from pathlib import Path

ROT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROT / "art"))

from people import folk  # noqa: E402
from people.docka import _json  # noqa: E402

FIL = ROT / "game/art/people/folk_rig.json"


def main():
    fore = FIL.read_text(encoding="utf-8")
    rigg = json.loads(fore)
    if set(folk.RIGG.delar) != set(rigg["delar"]):
        sys.exit("Delarna är inte desamma som i arket. Kör python3 art/render.py folk i stället.")
    ny = folk.RIGG.data(dict(rigg["delar"]))
    if ny["figurer"] != rigg["figurer"]:
        sys.exit("Figurerna är ändrade, inte bara rörelserna. Kör python3 art/render.py folk i stället.")
    rigg["skelett"] = ny["skelett"]
    efter = _json(rigg)
    if efter == fore:
        print("folk_rig.json stämmer med källorna")
        return
    if "--prov" in sys.argv:
        sys.exit("folk_rig.json är gammal. Kör python3 art/people/bara_rorelser.py")
    FIL.write_text(efter, encoding="utf-8")
    print("folk_rig.json är omskriven")


if __name__ == "__main__":
    main()
