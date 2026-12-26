# Trailern

En journalfilm från 1958 om ett krig om tre kvadratmeter hallon. Filmen är ett skript: den spelas in om med ett kommando när spelet har blivit snyggare. Den som ligger här är tagen den 26 december 2026.

| Fil | Vad |
| --- | --- |
| [utkast.mp4](utkast.mp4) | Huvudfilmen, 2 minuter och 8 sekunder |
| [utkast-kort.mp4](utkast-kort.mp4) | Den korta, 43 sekunder |
| [utkast-kort-staende.mp4](utkast-kort-staende.mp4) | Den korta på höjden, för mobilen |
| [manus-1-reportage.md](manus-1-reportage.md) | Allvarligt reportage rakt igenom. Blev inte huvudfilm |
| [manus-2-idyllen.md](manus-2-idyllen.md) | **Huvudfilmen:** idyllen, tidningen och två gårdar som rustar för krig |
| [manus-3-kort.md](manus-3-kort.md) | 43 sekunder, nedklippningen |
| `bild-1` till `bild-6` | Sex stillbilder ur huvudfilmen |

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

På en dator utan grafikkort tar huvudfilmen omkring en kvart i 1280×720 med fyra tagningar åt gången. Spelet får en egen användarmapp, så inga sparfiler rörs.

## Ändra något

| Jag vill | Gör så |
| --- | --- |
| Ändra en text, ett klipps längd eller ordningen | Ändra i `tools/film/huvudfilm.json` och kör med `--behall`. Bara det som har ändrats spelas in igen |
| Flytta kameran | Ändra `bana` i `tools/film/tagningar/<namn>.json` och titta med `python tools/trailer.py --prov <namn>`: tolv bilder på ett ark, `bygge/film/prov_<namn>.jpg` |
| Ställa in kameran fort | `python tools/trailer.py --prov <namn> --glest`: samma ark på en femtedel av tiden, med sex bildrutor i sekunden. Med `--staende` för mobilen |
| Titta igenom en färdig film | Lägg till `--granska`: en bild var halv sekund, med tiden på, i `bygge/film/granskning/` |
| Se tagningarna, och vad någon av dem väntar på | `python tools/trailer.py --lista` |
| Byta en låt | Ändra fil och takt i `tools/film/musik.json` |

**Se upp:** `--behall` ser när en tagning har ändrats, men inte när *spelet* har ändrats. Kör utan `--behall` efter en ny version av spelet, eller när en scen i `Stridsprov.Film.cs` har ändrats.

Verktyget skriver ut hur starkt gården låter i varje klipp och varnar när ett klipp är nästan tyst, och det jämnar ut hela filmen till −15 LUFS med ingen topp över −1,5 dB, mätt på det packade ljudet. Allt spelas in med `--utan-gomt`: det gömda i spelet ska ingen få se här.

## En film (`tools/film/*.json`)

Allt räknas i **taktslag**, så att varje klipp sitter på ett slag. Klipp helst på taktens etta (slag 0, 4, 8 i en låt i fyrtakt): där finns nästan alltid ett anslag att klippa på, mitt i takten kan låten vara tyst. Klippen måste vara lika många slag som musiken, annars säger verktyget ifrån.

- `musik`: styckena i ordning. `lat` är ett namn i `musik.json`, `fran_takt` och `takter` säger var i låten. `"slut": "tvart"` klipper av tvärt. `{ "tyst": 2.2, "slag": 2 }` är tystnad i 2,2 sekunder, räknad som två slag.
- `klipp`: `tagning` och `slag`. `in` är sekunder av mjuk övertoning från klippet före (utan den är klippet hårt). `ur` hoppar över sekunder i början av tagningen. `svartvit: [4, 6]` är svartvitt med korn till slag 4 och färg från slag 6. `hus_varje: 1` låter matchen hoppa fram till nästa färdiga hus på varje slag, och `hus_per_gang: 2` två hus i taget. `stillbild` sparar en bild ur klippet, `stillbild_vid` är hur långt in (0–1).
- `texter`: `fran` och `till` i slag från klippets början. De får börja före klippet och sluta efter. `"uppe": true` lägger skylten uppe i himlen, när motivet är längst ner. `blek` är den mindre raden under, och `{adress}` byts mot adressen. Verktyget varnar när en text syns för kort för att hinna läsas (17 tecken i sekunden).
- `ljud`: extra ljud ur `game/Audio/`, på ett slag.

## En tagning (`tools/film/tagningar/*.json`)

- `match`: vanliga argument till spelet (karta, frö, `spola`). `"scen": "strid"` använder i stället de uppställda scenerna i `game/Scenes/Stridsprov.Film.cs` (listan står överst i filen). `timme`, `regn`, `skur` och `dygnsfart` bestämmer ljuset och vädret, och `tick` hoppar över de första tickarna, när leden springer till sina platser.
- `motiv`: det kameran söker upp, och som banan räknas från. Matchen spolas tills det finns: `arbete:smedjan`, `bygge:logen`, `strid::10`, `enhet:honschocktruppen`, `bord:kafferepet:5` (minst fem runt samma bord), `bar`, `sixten`, `snaret`, `rutan:40,24` med flera. Därför överlever tagningarna att reglerna ändras och husen hamnar på andra ställen. Hela listan står överst i `game/Scenes/Filmning.cs`.
- `kamera.bana`: `[sekund, x, y, zoom]` i rutor från motivet. Vid zoom 1 är bilden tio rutor bred. Rörelsen börjar och slutar mjukt; `"jamn": true` håller farten, vilket är bäst när klippet är kort.
- `folja`: kameran går med figuren.
- `granssnitt: "person"` och `klick`: någon klickar på den som motivet är, så många sekunder in, och personens sida kommer fram. `"1.1;3.3"` klickar på en till som syns just då. Det är det enda av gränssnittet som får synas (`game/Scenes/PersonCard.cs`).
- `ljud`: hur starkt just den tagningens ljud ska vara mot de andras (1 är som i spelet, 0 är tyst).
- `match.hastighet`: så många gånger fortare än i spelet. Sätt då `"ljud": 0`.
- `bild` i stället för `match`: kameran åker över en stillbild, antingen en fil i repot eller en sida ur spelet (`{ "berattelse": "gassen", "sida": "tidning" }` är spelets egna argument). Platsen i banan är då hundradelar av bilden från mitten, och vid zoom 1 fyller bilden rutan.
- Skylten täcker den nedersta fjärdedelen av bilden. Lägg motivet ovanför den: ett större `y` i banan flyttar kameran nedåt och motivet uppåt.
- `staende`: egen `zoom` eller `kamera` för den stående filmen, när det automatiska (1,5 gånger närmare) inte räcker.

Motivet måste finnas. Annars stannar verktyget och säger vilken tagning det gäller.

## Läget

Alla tre filmerna togs om den 26 december 2026, när allt som syns och hörs var inne. Ingen tagning väntar på något. Filmen går i den här ordningen, och vändningen är tidningen: idyllen, överträdelsen, tidningen, båda gårdarna rustar, uppmarschen, slaget, kaffet, slutet.

| Det som visas | Tagningarna |
| --- | --- |
| Kedjorna, led för led | `skogen`, `sagen`, `snickaren`, `logen` på Torpet. `ullen`, `stickstugan`, `smedjan_grannen`, `logen_grannen` på Storgården |
| Upprustningen | `uppbadet`, `uppbadet_grannen`, `honorna`, `grannen`, `traktorn` |
| Striden | `uppmarsch`, `uppmarsch_grannen`, `uppstallda`, och `storslaget` med en egen kamera för varje klipp |
| Ljuset och vädret | `snaret` och hela slaget är i gryningen, `skuren` är en skur med regnbåge, `smedjan_grannen` är i skymningen, `slutet` är kvällen när lamporna tänds |

**Slaget är uppställt.** Där står fler än en vanlig match hinner få ihop: över trehundra tillsammans. Förbanden är spelets egna, och simuleringen slåss.

## Nästa gång

1. **Filmen är tittad på i bilder och mätt, men ingen har hört den.** Lyssna på en telefon, helst med hörlurar: hörs städet, kopparna och räfsorna lagom under musiken? Nivån är `gardsniva` i filmens fil, och `ljud` i en tagning.
2. **Efter en regeländring:** kör `python tools/trailer.py --utkast --granska` och titta på `storslaget`, `logen` och `vaxer`. Det är de tre som reglerna påverkar mest.
3. Filmerna är stora, omkring 40 MB tillsammans. Checka in nya först när bilden har ändrats så att det syns.
