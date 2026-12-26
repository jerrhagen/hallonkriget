# Trailern

En journalfilm från 1958 om ett krig om tre kvadratmeter hallon. Filmen är ett skript: den spelas in om med ett kommando när spelet har blivit snyggare.

| Fil | Vad |
| --- | --- |
| [utkast.mp4](utkast.mp4) | Huvudfilmen, första utkastet, 85 sekunder |
| [utkast-kort.mp4](utkast-kort.mp4) | Den korta, 30 sekunder |
| [utkast-kort-staende.mp4](utkast-kort-staende.mp4) | Den korta på höjden, för mobilen |
| [manus-1-reportage.md](manus-1-reportage.md) | Allvarligt reportage rakt igenom. Blev inte huvudfilm |
| [manus-2-idyllen.md](manus-2-idyllen.md) | **Huvudfilmen:** idyllen som glider över i mobilisering |
| [manus-3-kort.md](manus-3-kort.md) | 30 sekunder, nedklippningen |
| `bild-1` till `bild-6` | Sex stillbilder ur utkastet |

## Spela in om filmen

```
pip install imageio-ffmpeg numpy scipy resvg-py pillow      # en gång. På Linux utan skärm också xvfb
export GODOT=/sökväg/till/Godot_v4.4.1-stable_mono_...

python tools/trailer.py                          # båda filmerna i 1920×1080, till bygge/film/
python tools/trailer.py --staende                # samma, 1080×1920 för mobilen
python tools/trailer.py huvudfilm --utkast --stillbilder     # 1280×720, högst 25 MB, och de sex bilderna
python tools/trailer.py kort --utkast --hogst 10            # den korta, och samma rad med --staende för mobilen
python tools/trailer.py --adress "github.com/..."            # adressen på slutskylten
```

På en dator utan grafikkort tar huvudfilmen omkring fem minuter i 1280×720 med fyra tagningar åt gången. Spelet får en egen användarmapp, så inga sparfiler rörs.

## Ändra något

| Jag vill | Gör så |
| --- | --- |
| Ändra en text, ett klipps längd eller ordningen | Ändra i `tools/film/huvudfilm.json` och kör med `--behall`. Bara det som har ändrats spelas in igen |
| Flytta kameran | Ändra `bana` i `tools/film/tagningar/<namn>.json` och titta med `python tools/trailer.py --prov <namn>`: tolv bilder på ett ark, `bygge/film/prov_<namn>.jpg` |
| Se vad varje tagning väntar på | `python tools/trailer.py --lista` |
| Byta en låt | Ändra fil och takt i `tools/film/musik.json` |

**Se upp:** `--behall` ser när en tagning har ändrats, men inte när *spelet* har ändrats. Kör utan `--behall` efter en ny version av spelet.

## En film (`tools/film/*.json`)

Allt räknas i **taktslag**, så att varje klipp sitter på ett slag. Klipp helst på taktens etta (slag 0, 4, 8 i en låt i fyrtakt): där finns nästan alltid ett anslag att klippa på, mitt i takten kan låten vara tyst. Klippen måste vara lika många slag som musiken, annars säger verktyget ifrån.

- `musik`: styckena i ordning. `lat` är ett namn i `musik.json`, `fran_takt` och `takter` säger var i låten. `"slut": "tvart"` klipper av tvärt. `{ "tyst": 2.2, "slag": 2 }` är tystnad i 2,2 sekunder, räknad som två slag.
- `klipp`: `tagning` och `slag`. `in` är sekunder av mjuk övertoning från klippet före (utan den är klippet hårt). `ur` hoppar över sekunder i början av tagningen. `svartvit: [4, 6]` är svartvitt med korn till slag 4 och färg från slag 6. `hus_varje: 1` låter matchen hoppa fram till nästa färdiga hus på varje slag, och `hus_per_gang: 2` två hus i taget. `stillbild` sparar en bild ur klippet, `stillbild_vid` är hur långt in (0–1).
- `texter`: `fran` och `till` i slag från klippets början. De får börja före klippet och sluta efter. `"uppe": true` lägger skylten uppe i himlen, när motivet är längst ner. `blek` är den mindre raden under, och `{adress}` byts mot adressen. Verktyget varnar när en text syns för kort för att hinna läsas (17 tecken i sekunden).
- `ljud`: extra ljud ur `game/Audio/`, på ett slag.

## En tagning (`tools/film/tagningar/*.json`)

- `match`: vanliga argument till spelet (karta, frö, `spola`). `"scen": "strid"` använder i stället de uppställda scenerna i `game/Scenes/Stridsprov.Film.cs`.
- `motiv`: det kameran söker upp, och som banan räknas från. Matchen spolas tills det finns: `arbete:smedjan`, `bygge:logen`, `strid::10`, `enhet:honschocktruppen`, `bar`, `sixten`, `snaret`, `rutan:40,24` med flera. Därför överlever tagningarna att reglerna ändras och husen hamnar på andra ställen. Hela listan står överst i `game/Scenes/Filmning.cs`.
- `kamera.bana`: `[sekund, x, y, zoom]` i rutor från motivet. Vid zoom 1 är bilden tio rutor bred. Rörelsen börjar och slutar mjukt; `"jamn": true` håller farten, vilket är bäst när klippet är kort.
- `folja`: kameran går med figuren.
- `match.hastighet`: så många gånger fortare än i spelet, som i `bygget`. Sätt då `"ljud": 0`.
- `bild` i stället för `match`: kameran åker över en stillbild, antingen en fil i repot eller en sida ur spelet (`{ "berattelse": "gassen", "sida": "tidning" }` är spelets egna argument). Platsen i banan är då hundradelar av bilden från mitten, och vid zoom 1 fyller bilden rutan.
- Skylten täcker den nedersta fjärdedelen av bilden. Lägg motivet ovanför den: ett större `y` i banan flyttar kameran nedåt och motivet uppåt.
- `staende`: egen `zoom` eller `kamera` för den stående filmen, när det automatiska (1,5 gånger närmare) inte räcker.

Motivet måste finnas. Annars stannar verktyget och säger vilken tagning det gäller.

## Vad som väntar på vad

Utkastet är inspelat med spelet som det såg ut den 24 december 2026, efter närstriden (F9), lägrens arméer (F13), bygget, vinden och husens varianter (F14 och F27), ljudet (F11) och kampanjens bilderbok (F18). Efter gränssnittets finish (F25) spelades alla tre filmerna in igen och jämfördes: det enda som skiljer är att tidningens rubriker är lite tunnare, så utkastet ligger kvar. Filmerna är stora; checka in nya först när bilden har ändrats så att det syns. När ett steg till i planen är klart:

| Steg | Tagningar | Det som ska göras |
| --- | --- | --- |
| **F7a Balansen** | `slaget`, `narstrid`, `rasten`, `vaxer`, `bygget` | Reglerna ändrar vem som vinner och när husen byggs. Spela in om och titta på alla fem. `narstrid` tittar på en fast ruta, så leta upp var det slåss med `--prov narstrid`. Kontrollera att leden i `rasten` fortfarande sätter sig, och att kvarnen hinner bli klar i `bygget` (annars höj `hastighet`) |
| **F15 Ljuset** | `snaret`, `tvisten`, `rasten`, `slutet` | Lägg `snaret` i gryningen och `slutet` i kvällsljus: välj `spola` efter spelets klocka, eller lås ljuset med `--timme=20.5` och vädret med `--regn=0` (`game/View/Daylight.cs`) |
| **F16 Kullarna** | `snaret`, `vaxer`, `bygget`, `slaget` | Lägg slaget mot en kulle. Kontrollera att kameran inte skär i sluttningar |
| **F26 Måltiden** | ny | När det sitter folk vid kafferepet är det värt ett klipp i idyllen, mellan `bararen` och `vaxer` |
| **F23 Utgåvorna** | slutskylten | Skriv adressen i `adress` i båda filmerna, eller ge den med `--adress` |

## Att göra om i nästa tagning

Från granskningen av utkastet den 24 december 2026. Spelas in först när F15 och F16 är klara.

1. **Arméerna på öppen äng** (`rasten`, 60–70 sekunder in, och i mindre grad `slaget`): figurerna är för små och bilden för tom. Gå närmare, eller lägg leden där det finns hus, gärdsgård eller snår i bild. Soldater med en fiende inom sex rutor sätter sig inte, så båda leden ryms inte i en närbild. På höjden löser kameran det genom att åka från det ena ledet till det andra (`staende` i `rasten.json`); prova samma sak på bredden. Platsen står i `Truce` i `game/Scenes/Stridsprov.Film.cs`.
2. **Slutskylten:** skriv adressen i `adress` i båda filmerna när den är bestämd.
3. **En ny tagning: någon klickar på en pyssling och får veta vad pysslingen heter** (F25). `--film` döljer gränssnittet, så verktyget behöver först ett sätt att visa bara personens sida. Det är ett undantag från beslutet att inte ha gränssnitt i bild, för här är namnet själva poängen.

Efter varje omtagning: titta igenom filmen en gång på en telefon, med ljud.
