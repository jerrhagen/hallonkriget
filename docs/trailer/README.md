# Trailern

En journalfilm från 1958 om ett krig om tre kvadratmeter hallon. Filmen är ett skript: den spelas in om med ett kommando när spelet har blivit snyggare. Den som ligger här är tagen den 28 december 2026.

| Fil | Vad |
| --- | --- |
| [utkast.mp4](utkast.mp4) | Huvudfilmen, 3 minuter och 19 sekunder |
| [utkast-kort.mp4](utkast-kort.mp4) | Den korta, 57 sekunder |
| [utkast-kort-staende.mp4](utkast-kort-staende.mp4) | Den korta på höjden, för mobilen |
| [manus-1-reportage.md](manus-1-reportage.md) | Allvarligt reportage rakt igenom. Blev inte huvudfilm |
| [manus-2-idyllen.md](manus-2-idyllen.md) | **Huvudfilmen:** idyllen, tidningen, två gårdar som ställer om till krig, kaffet och det som pågår samtidigt |
| [manus-3-kort.md](manus-3-kort.md) | 57 sekunder, nedklippningen |
| `bild-1` till `bild-6` | Sex stillbilder ur huvudfilmen |
| `game/film/journalfilmen.ogv` | Den korta som den spelas i spelet, utan adress på slutskylten |

## Spela in om filmen

```
pip install imageio-ffmpeg numpy scipy resvg-py pillow      # en gång. På Linux utan skärm också xvfb
export GODOT=/sökväg/till/Godot_v4.4.1-stable_mono_...

python tools/trailer.py                          # båda filmerna i 1920×1080, till bygge/film/
python tools/trailer.py --staende                # samma, 1080×1920 för mobilen
python tools/trailer.py huvudfilm --utkast --stillbilder     # 1280×720, högst 25 MB, och de sex bilderna
python tools/trailer.py kort --utkast --hogst 10            # den korta, och samma rad med --staende för mobilen
python tools/trailer.py --adress "github.com/..."            # adressen på slutskylten
python tools/trailer.py kort --spelet --storlek 1280x720 --behall   # samma film till spelet, efter raden för den korta
```

På en dator utan grafikkort tar huvudfilmen omkring 25 minuter i 1280×720 med fyra tagningar åt gången. Spelet får en egen användarmapp, så inga sparfiler rörs.

## Ändra något

| Jag vill | Gör så |
| --- | --- |
| Ändra en text, ett klipps längd eller ordningen | Ändra i `tools/film/huvudfilm.json` och kör med `--behall`. Bara det som har ändrats spelas in igen |
| Flytta kameran | Ändra `bana` i `tools/film/tagningar/<namn>.json` och titta med `python tools/trailer.py --prov <namn>`: tolv bilder på ett ark, `bygge/film/prov_<namn>.jpg` |
| Ställa in kameran fort | `python tools/trailer.py --prov <namn> --glest`: samma ark på en femtedel av tiden, med sex bildrutor i sekunden. Med `--staende` för mobilen |
| Titta igenom en färdig film | Lägg till `--granska`: en bild var halv sekund, med tiden på, i `bygge/film/granskning/` |
| Se tagningarna, och vad någon av dem väntar på | `python tools/trailer.py --lista` |
| Byta adressen på slutskylten | `adress` i `tools/film/huvudfilm.json` och `kort.json`, eller `--adress` för en gång. Kör med `--behall`: bara slutskylten ritas om |
| Byta en låt | Ändra fil och takt i `tools/film/musik.json` |

**Se upp:** `--behall` ser när en tagning har ändrats, men inte när *spelet* har ändrats. Kör utan `--behall` efter en ny version av spelet, eller när en scen i `Stridsprov.Film.cs` har ändrats.

Verktyget skriver ut hur starkt gården låter i varje klipp och varnar när ett klipp är nästan tyst eller när ljudet hoppar mer än 3 dB vid en skarv, och det jämnar ut hela filmen till −15 LUFS med ingen topp över −1,5 dB, mätt på det packade ljudet. Allt spelas in med `--utan-gomt`: det gömda i spelet ska ingen få se här.

## En film (`tools/film/*.json`)

Allt räknas i **taktslag**, så att varje klipp sitter på ett slag. Klipp helst på taktens etta (slag 0, 4, 8 i en låt i fyrtakt): där finns nästan alltid ett anslag att klippa på, mitt i takten kan låten vara tyst. Klippen måste vara lika många slag som musiken, annars säger verktyget ifrån.

- `musik`: styckena i ordning. `lat` är ett namn i `musik.json`, `fran_takt` och `takter` säger var i låten. `fore: 2` är en upptakt: de två slagen före den första takten tonas in medan bilden före ännu syns (en låt som börjar om, `slinga` i `musik.json`, tar dem från sitt slut). `efter: 1` låter det sista slaget klinga ut, och `ton_in` och `ton_ut` är hur många sekunder det tar. `"slut": "tvart"` klipper annars av tvärt. `{ "tyst": 2.2, "slag": 2 }` är tystnad i 2,2 sekunder, räknad som två slag.
- `klipp`: `tagning` och `slag`. `in` är sekunder av mjuk övertoning från klippet före (utan den är klippet hårt). `ur` hoppar över sekunder i början av tagningen. `ljud_fore` och `ljud_efter` är hur länge gården i klippet hörs före och efter sin bild (0,3 och 0,6 sekunder om inget sägs). `svartvit: [4, 6]` är svartvitt med korn till slag 4 och färg från slag 6. `hus_varje: 1` låter matchen hoppa fram till nästa färdiga hus på varje slag, och `hus_per_gang: 2` två hus i taget. `stillbild` sparar en bild ur klippet, `stillbild_vid` är hur långt in (0–1).
- `texter`: `fran` och `till` i slag från klippets början. De får börja före klippet och sluta efter. `"uppe": true` lägger skylten uppe i himlen, när motivet är längst ner. `blek` är den mindre raden under, och `{adress}` byts mot adressen. Verktyget varnar när en text syns för kort för att hinna läsas (17 tecken i sekunden).
- `ljud`: extra ljud ur `game/Audio/`, på ett slag, med `langd`, `ton_in` och `ton_ut` i sekunder.

## En tagning (`tools/film/tagningar/*.json`)

- `match`: vanliga argument till spelet (karta, frö, `spola`). `"scen": "strid"` använder i stället de uppställda scenerna i `game/Scenes/Stridsprov.Film.cs` (listan står överst i filen). `timme`, `regn`, `skur` och `dygnsfart` bestämmer ljuset och vädret, och `tick` hoppar över de första tickarna, när leden springer till sina platser.
- `motiv`: det kameran söker upp, och som banan räknas från. Matchen spolas tills det finns: `arbete:smedjan`, `arbete:farhagen:4:ull` (någon arbetar och det finns minst fyra ull framme), `bygge:logen`, `strid::10`, `enhet:honschocktruppen`, `bord:kafferepet:5` (minst fem runt samma bord), `bar`, `sixten`, `snaret`, `rutan:40,24` med flera. Därför överlever tagningarna att reglerna ändras och husen hamnar på andra ställen. Hela listan står överst i `game/Scenes/Filmning.cs`.
- `kamera.bana`: `[sekund, x, y, zoom]` i rutor från motivet. Vid zoom 1 är bilden tio rutor bred. Rörelsen börjar och slutar mjukt; `"jamn": true` håller farten, vilket är bäst när klippet är kort.
- `folja`: kameran går med figuren.
- `granssnitt: "person"` och `klick`: någon klickar på den som motivet är, så många sekunder in, och personens sida kommer fram. `"1.1;3.3"` klickar på en till som syns just då. Det är det enda av gränssnittet som får synas (`game/Scenes/PersonCard.cs`).
- `ljud`: hur starkt just den tagningens ljud ska vara mot de andras (1 är som i spelet, 0 är tyst).
- `match.hastighet`: så många gånger fortare än i spelet. Sätt då `"ljud": 0`.
- `bild` i stället för `match`: kameran åker över en stillbild, antingen en fil i repot eller en sida ur spelet (`{ "berattelse": "gassen", "sida": "tidning" }` är spelets egna argument). Platsen i banan är då hundradelar av bilden från mitten, och vid zoom 1 fyller bilden rutan.
- Skylten täcker den nedersta fjärdedelen av bilden. Lägg motivet ovanför den: ett större `y` i banan flyttar kameran nedåt och motivet uppåt.
- Är huset motivet ska hela huset synas, med tak och skorsten. Är folket motivet ska inget hus sticka in i kanten. Den som gör något ska vara minst 50 punkter hög i 1280×720 (`docs/granskning/filmens-utsnitt.md`).
- `staende`: egen `zoom` eller `kamera` för den stående filmen, när det automatiska (1,5 gånger närmare) inte räcker.

Motivet måste finnas. Annars stannar verktyget och säger vilken tagning det gäller.

## I spelet

Den korta spelas av sig själv första gången spelet startas, och sedan med knappen Journalfilmen i huvudmenyn. Ett klick eller en tangent går vidare. När det ska hända väljs under Inställningar (Filmen vid start: en gång, varje gång, aldrig). Koden är `game/Ui/JournalFilm.cs`, och `--meny=filmen` visar den direkt.

Filen är Ogg Theora, det enda Godot spelar utan tillägg. Den strömmas ur paketet. **Gör om den när den korta görs om:** `kort --spelet` ovan. Den ingår i paketen för Windows, Mac och Linux men inte i plattans (`exclude_filter` i `game/export_presets.cfg`), och `JournalFilmTests` vaktar båda delarna.

## Skarvarna

Så är de klippta, efter Arons synpunkter på den tredje tagningen:

- **Bilden och ljudet byter aldrig samtidigt där filmen byter del.** Nästa låt börjar en till två sekunder före bilden, eller så klingar den förra ut över den nya.
- **Hårda klipp finns bara i slaget och när tidningen landar.** Allt annat tonar: 0,2–0,4 sekunder mellan leden i en kedja, 0,5–1 sekund där filmen byter del.
- **Kameran står nästan stilla vid ett byte.** Den går långsamt, och banan börjar och slutar mjukt.
- **En rörelse får gå klart.** Granen ligger på marken innan sågen kommer, och Ångpiskan har stannat i ledet.
- **Det är lugnt före striden och efter den.** Dansbanan har bara spelmannens dragspel, leden står stilla i sex och en halv sekund utan musik, och kaffet får arton. I den korta tonar striden i stället över i en enda lång bild av hela gården.
- **Samma klocka på båda sidor om ett klipp.** Slaget går från gryning till klockan tre, så att kaffet inte kommer mitt i natten.

Titta på en skarv i taget efter en ändring: verktyget skriver ut varje hopp i ljudet över 3 dB. De som är kvar är med flit: när tidningen landar, när dragspelet slutar för de stilla leden, när slaget börjar och när det läggs ned för kaffe. Skarvarna vid 2:23 och 2:30, mitt under kaffet, ligger precis på gränsen.

## Läget

Alla filmerna togs om den 28 december 2026: huvudfilmen för sjätte gången, med vedmangeln, dansbanan och visselpipan, och med utsnitten i `docs/granskning/filmens-utsnitt.md`. Ingen tagning väntar på något. Ordningen är hallonen, idyllen, gränsen, den 14 juli, tidningen, omställningen, uppmarschen, dansbanan, lugnet, slaget, kaffet, slaget igen, det som pågår samtidigt på gården, slutet.

| Det som visas | Tagningarna |
| --- | --- |
| Hallonen | `snaret`, med Sixten och Major på var sin sida |
| Idyllen | `torpet`, `honshuset`, `bordet`. Alla på samma uppställda torp (`film_torpet`), där inget byggs |
| Tvisten | `gransen`, `tvisten` (bilden ur kampanjens bilderbok) och `tidningen` |
| Omställningen | `omstallningen`: samma torp och samma kamera som `torpet`, och hus på taktslagen (`match.slag` är sekunder mellan dem) |
| Kedjorna, led för led | `skogen`, `sagen`, `snickaren`, `logen` på Torpet. `ullen`, `stickstugan`, `logen_grannen` på Storgården |
| Upprustningen | `uppbadet_grannen`, `honorna`, `grannen`, `mangeln` |
| Kvällen före slaget | `dansbanan`. Den är sitt eget stycke i musiken (`tyst`) och går att lyfta ut |
| Striden | `uppmarsch`, `uppmarsch_grannen`, `uppstallda`, `uppstallda_grannen`, `storslaget` med en egen kamera för varje klipp, samma slag med gubbarna i (`slaget_mangeln`, `slaget_pipan`), och `honsen` och `piskan` för sig, så nära att man ser vad de är |
| Kaffet | `rasten` med en egen kamera för varje led, och `rasten_vid` med båda |
| Det som pågår samtidigt | `mjolkningen`, `klicket`, `regnet`, `vinden`, `natten` |
| Hela gården, bara i den korta | `hela_garden`, ur en match på Slätten efter 58 minuter. Matchen får inte vara avgjord då, för i så fall kommer slutscenen upp i bilden: titta på den efter en regeländring |

**Varorna vid husen är det som finns i husets lager.** Därför väntar `ullen`, `mjolkningen` och `snickaren` på att det finns något framme, och `stickstugan` är uppställd: i en match hämtas varje mössa så fort den är klar.

**Det mesta är uppställt.** I idyllen står husen redan där, och i slaget är de över trehundra tillsammans, fler än en vanlig match hinner få ihop. Folket, förbanden och slagen är spelets egna, och simuleringen går som vanligt.

## Nästa gång

1. **Filmen är tittad på i bilder och mätt, men ingen har hört den.** Lyssna på en telefon, helst med hörlurar: hörs yxan, kopparna och räfsorna lagom under musiken? Nivån är `gardsniva` i filmens fil, och `ljud` i en tagning.
2. **Efter en regeländring:** kör `python tools/trailer.py --utkast --granska` och titta på `storslaget`, `slaget_mangeln`, `slaget_pipan`, `honsen`, `piskan` och `logen`. Det är de som reglerna påverkar mest. I den korta är det `hela_garden`.
3. Filmerna är stora, omkring 60 MB tillsammans med spelets. Checka in nya först när bilden har ändrats så att det syns.
