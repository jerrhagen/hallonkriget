"""
Skriver KALLOR.md ur inspelningar/kallor.json. Kör: python art/ljud/sources.py

En ny inspelning: lägg filen i inspelningar/, skriv en post i kallor.json och kör det här. check.py klagar
på en fil utan post, på en licens som inte får användas och på en upphovsperson som ska nämnas i spelet
men inte gör det.
"""
import json
from pathlib import Path

HERE = Path(__file__).resolve().parent
ORIGINALS = HERE / "inspelningar"
ALLOWED = ("CC0 1.0", "Public domain", "CC BY 3.0", "CC BY 4.0")

INTRO = """# Källor till ljuden

Alla inspelningar som spelets ljud och musik är gjorda av. Filen skrivs av
`python art/ljud/sources.py` ur `inspelningar/kallor.json`.

- **Licenserna** är CC0 och public domain, som får användas fritt, och CC BY 3.0 och 4.0, som får användas fritt om
  upphovspersonen nämns. De som ska nämnas står i spelet under Inställningar (`GameAudio.Credits`).
- **Ändringar:** allt är klippt, tvättat från brus, omstämt eller blandat med annat. Hur står i `effects.py`,
  `background.py`, `voices.py` och `instruments.py`.
- **FSD50K** är ett öppet forskningsarkiv på Zenodo med klipp från Freesound, utgivet av dem som driver
  Freesound (Fonseca m.fl., CC BY 4.0 för samlingen). Varje klipp har sin egen licens, angiven i arkivets
  metadata, och det är den som står här. Klippen är hämtade från Zenodo, utan inloggning. Sidan i tabellen är
  originalets.
- **Storleken** är filens storlek när den hämtades. Här ligger WAV-filerna packade som FLAC, utan förlust. Står det
  sekunder efter originalet ligger bara det stycket här.
"""

VOICES = """Folkets hummanden är ur MoTT (Modular Turn-Taking), där åtta personer spelade in det man säger medan någon annan pratar,
för att det skulle kunna sättas ihop till nya samtal: G. Salada, D. Fantini, F. Avanzini och G. Presti, *MoTT: A speech dataset
for modular composition of turn-taking conversations*, I3DA 2025. Visslingarna är ur ett försök där folk härmade melodier.
"""


def load():
    return json.loads((ORIGINALS / "kallor.json").read_text(encoding="utf8"))


def table(entries, link):
    rows = ["| Fil | Används till | Original | Upphov | Licens | Storlek |", "| --- | --- | --- | --- | --- | --- |"]
    for e in entries:
        title = e["titel"].replace("|", "/")
        cut = f", {e['utsnitt']}" if e.get("utsnitt") else ""
        licence = f"[{e['licens']}]({e['licensadress']})" if e["licensadress"] else e["licens"]
        rows.append(f"| `{e['fil']}` | {e['till']} | {f'[{title}]({e['sida']})' if link else title}{cut} | {e['upphov']} | {licence} | {round(e['byte'] / 1000)} kB |")
    return "\n".join(rows)


def main():
    entries = load()
    out = [INTRO]
    clips = [e for e in entries if not e["fil"].startswith(("instrument/", "rost/"))]
    out.append("## Ljud ur FSD50K\n\nHämtade från <https://zenodo.org/records/4060432>. Klippets nummer är det sista i adressen.\n\n"
               + table([e for e in clips if "zenodo" in e["hamtad"]], True) + "\n")
    out.append("## Ljud ur Wikimedia Commons\n\n" + table([e for e in clips if "zenodo" not in e["hamtad"]], True) + "\n")
    out.append("## Rösterna\n\n" + VOICES + "\n" + table([e for e in entries if e["fil"].startswith("rost/")], True) + "\n")
    out.append("## Instrumenten\n")
    pages = {}
    for e in entries:
        if e["fil"].startswith("instrument/"):
            pages.setdefault(e["sida"], []).append(e)
    for page, group in pages.items():
        out.append(f"Från <{page}> ({group[0]['hamtad']}):\n\n" + table(group, False) + "\n")
    (HERE / "KALLOR.md").write_text("\n".join(out), encoding="utf8", newline="\n")
    print(f"KALLOR.md: {len(entries)} filer, {sum((ORIGINALS / e['fil']).stat().st_size for e in entries) / 1e6:.1f} MB i repot")


if __name__ == "__main__":
    main()
