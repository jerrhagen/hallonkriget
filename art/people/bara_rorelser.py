"""Skriver om folkets (eller djurens och ekipagens) rörelser i folk_rig.json ur källorna och låter bilderna vara.

    python3 art/people/bara_rorelser.py          # skriver filen (tio sekunder)
    python3 art/people/bara_rorelser.py djur     # djur_rig.json: djuren, maskinerna och cyklarna
    python3 art/people/bara_rorelser.py ganget   # ganget_rig.json: gubbens kamrater, som följer med när folkets skrivs om
    python3 art/people/bara_rorelser.py --prov   # säger bara om den är gammal

För den som har ändrat en rörelse, eller vem som håller vad, men inte har ritat om någon del. render.py folk (eller djur)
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


def main():
    if "djur" in sys.argv or "ganget" in sys.argv:
        skriv("djur" if "djur" in sys.argv else "ganget")
        return
    # Kamraterna har samma kroppar som folket, så de två filerna hör ihop.
    skriv("folk")
    skriv("ganget")


def skriv(vilka: str):
    if vilka == "djur":
        from animals import djur
        rigg, fil = djur.RIGG, ROT / "game/art/animals/djur_rig.json"
    elif vilka == "ganget":
        rigg, fil = folk.GANGET, ROT / "game/art/people/ganget_rig.json"
    else:
        rigg, fil = folk.RIGG, ROT / "game/art/people/folk_rig.json"
    fore = fil.read_text(encoding="utf-8")
    data = json.loads(fore)
    if set(rigg.delar) != set(data["delar"]):
        sys.exit(f"Delarna är inte desamma som i arket. Kör python3 art/render.py {vilka} i stället.")
    ny = rigg.data(dict(data["delar"]))
    data["skelett"], data["figurer"] = ny["skelett"], ny["figurer"]
    efter = _json(data)
    if efter == fore:
        print(f"{fil.name} stämmer med källorna")
        return
    if "--prov" in sys.argv:
        sys.exit(f"{fil.name} är gammal. Kör python3 art/people/bara_rorelser.py {vilka}")
    fil.write_text(efter, encoding="utf-8")
    print(f"{fil.name} är omskriven")


if __name__ == "__main__":
    main()
