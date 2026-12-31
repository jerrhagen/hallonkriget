# Var tiden och minnet går

Mätt den 31 december 2026 mot main `8aaf00a`. Frågan var vad som kostar, och vad som går att vinna utan risk.

## Kort

1. **På plattan är det troligen marken.** Arons Lenovo Tab P11 Plus (Mali-G76, 2000×1200) gav 8 bilder i sekunden i menyn, 6–7 i en match och 9–10 inzoomad på en tom gräsmatta. Markens skuggare läser bilder omkring 45 gånger i varje skärmpunkt, i varje bildruta. Ritat på processorn i samma upplösning är den 71 procent av menyns bild och 67 av gårdens.
2. **Simuleringen är inget problem.** Ett tick kostar i medel 0,6 ms efter två timmar med fyra gårdar, och får ta 100. Ingenting är ändrat i `sim/`.
3. **Vyns egen kod kostar 3–8 ms per bildruta** på mätdatorn. Mycket av det var frågor till motorn om sådant som inte syns. En del av dem är borta nu.
4. **Bildminnet växer till omkring 550 MB** på en timme och stannar där. Målet är 600.

## Vad som är mätt och vad som är slutsats

Mätdatorn är en molndator med fyra kärnor och **inget grafikkort**: processorn ritar (llvmpipe).

- **Mätt:** allt i mikrosekunder om simuleringen och vyns kod, minnet, antalet ting och anrop. Samma kod varierar 10–30 procent mellan två körningar, för datorn delas med andra.
- **Mätt, men bara som förhållande:** ritningens tid. Den säger vilken skuggare som är tyngst per punkt, inte hur många bilder i sekunden ett grafikkort ger. En Mali är byggd på ett annat sätt.
- **Slutsats:** allt som sägs om vad plattan vinner. Det avgörs av Arons mätning med proven nedan.

## Plattan

Mätaren under Inställningar säger nu hur en bildruta delas mellan spelets kod, ritningen på processorn och väntan. Knappen **Prova vad som tynger** (på telefonen fliken Prova) ändrar en sak i taget. Proven finns bara på platta och telefon och sparas aldrig (`game/Ui/WeightTrials.cs`).

Ritningen i ms per bildruta, 2000×1200, på processorn, det mittersta av tre varv:

| Prov | Huvudmenyn | Gården efter 40 minuter |
| --- | --- | --- |
| Allt som vanligt | 484 | 535 |
| **Marken i halv upplösning, allt annat skarpt** | **237** | **280** |
| Marken i enkla färger | 141 | 176 |
| Allt i gränssnittets mått, 1113×668 | 188 | 207 |
| Utan skuggor och ljuskarta | – | 481 |
| Ljuskartan med halva sidan (inte ett av proven) | – | 496 |

Raden "Allt i gränssnittets mått" var ett prov som är borttaget: inställningen Kartans upplösning (`game/View/WorldSurface.cs`) gör samma sak bättre, med gränssnittet skarpt. Proven går att köra i varje steg av den.

Pappret provades i menyn i tre varv för sig: 485 med, 473–490 utan. Det går inte att mäta här. Växterna och folket mättes bara en gång, och skillnaden är mindre än bruset.

**Slutsats för plattan:** beter sig Mali-kretsen likadant ger marken i halv upplösning ungefär dubbelt så många bilder i sekunden, alltså omkring 16 i menyn. Målas marken en gång till en bild kan det bli omkring tre gånger så många. Först därefter är ljuskartan värd något: den är en tiondel av gårdens bild nu, men en tredjedel av det som är kvar när marken är billig.

### Vad markens skuggare gör

Räknat i `game/Shaders/mark.gdshader`, för en punkt torrt gräs mitt på dagen:

| Del | Läsningar | Ändras mellan två bildrutor? |
| --- | --- | --- |
| Markslagen, fyra prov ur varje fält (`falt`, `cubic`) | 20 | Nej, bara när kartan ändras |
| Stigarna | 1 | Nej, bara när kartan ändras |
| Brus som flyttar kanterna och ger fläckarna | 6 | Aldrig |
| Gräsets mönster | 1–2 | Aldrig |
| Höjden och lutningen (`hojd_i`) | 4 | Aldrig |
| Bruset i skuggans kant och i dygnets två toner | 2 | Aldrig |
| Ljuskartan (`kast_i`) | 9 | Ja |
| Byn i gräset | 0–1 | Ja, när det blåser |
| **Ihop** | **43–45** | **omkring 34 ändras aldrig eller sällan** |

Till det kommer räkningen: 66 rader ändrar färgen, i tur och ordning. En del av dem hoppas över där markslaget inte finns. En stig, en strand eller en brant läser fler bilder än gräset.

### Finns det en dold förbättring, och kan processorn hjälpa till?

Ja till det första. Tre fjärdedelar av läsningarna ger samma svar i varje bildruta. Målas den delen en gång till en bild av marken, blir ungefär tio läsningar kvar i varje punkt: bilden, ljuskartan och vinden. Det är den stora vinsten som ligger och väntar. Grenen `claude/malad-mark` bygger den. "Marken i enkla färger" är ungefär gränsen för vad den kan ge: 141 mot 484 här.

Processorn kan inte måla marken i varje bildruta: 2,4 miljoner punkter är för många. Den har däremot tid över, så den kan bestämma *när* en bit ska målas om och lägga ut arbetet, en bit i taget. Själva målningen görs bäst av grafikkretsen, en gång per bit.

Det som går fortast att bygga är att måla marken i färre punkter. `game/View/GroundCopy.cs` gör det redan i provet: samma nät och samma skuggare i en bild med halva sidan, och resten av världen skarp. Det är en fjärdedel så många punkter mark.

### Annat som räknas i varje punkt på skärmen

| Vad | Var | Vad som går att göra |
| --- | --- | --- |
| Ljuskartan, upp till 1408×1088 punkter, fyra brus i varje | `game/View/LightMap.cs`, `ljuskarta.gdshader` | Mindre på en platta. På Arons skärm är den 1408×960, mer än hälften så många punkter som skärmen. Skuggornas kanter blir mjukare |
| Pappret, två brus med `sin` i varje punkt | `papper.gdshader` | Målas en gång till en bild. Den blir 10 MB i plattans upplösning |
| Skuggan över det ingen ser, bara med den regeln | `game/View/Unseen.cs` | Inget. Den finns inte i en vanlig match |

## Simuleringen

Dator mot dator på Hallonbacken, fyra gårdar, frö 71, mikrosekunder per tick. Ett tick får ta 100 000, och en bildruta är 16 700.

| Minut | Vanlig match, medel / 99 % / värst | Med platserna | Med Bara det man ser |
| --- | --- | --- | --- |
| 0–30 | 64 / 347 / 7 808 | 76 / 686 / 7 039 | 73 / 382 / 7 852 |
| 30–60 | 327 / 1 169 / 6 993 | 326 / 1 250 / 6 831 | 357 / 1 272 / 7 191 |
| 60–90 | 461 / 1 573 / 7 577 | 457 / 1 587 / 7 615 | 510 / 1 659 / 7 528 |
| 90–120 | 613 / 2 176 / 8 291 | 565 / 1 816 / 2 778 | 613 / 2 102 / 8 044 |

Stora slaget med fyra arméer (203 personer): 239 i medel de första fem minuterna, värst 1 360. En strid 60 mot 60: 126, värst 1 989.

De dyraste delarna, medel under minut 90–120:

| | Del | µs | Var | Vad som går att vinna | Ingrepp och risk |
| --- | --- | --- | --- | --- | --- |
| 1 | Folket flyttar sig och väljer syssla | 271 | `sim/People/GameState.People.cs` | Lite | Mitt i reglerna. Rör inte |
| 2 | Leveranserna, `MatchDeliveries` | 115 (14 i början) | `sim/Economy/GameState.Deliveries.cs:42` | Inte utrett: delarna inom leveranserna är inte mätta var för sig. Den växer åtta gånger när husen blir fler | Medel. Ordningen avgör vem som bär vad, och repriserna bygger på den |
| 3 | Striden | 81 | `sim/Military/GameState.Military.cs:401` och framåt | Av 469 grupper lever 14 efter två timmar, men flera slingor går igenom alla. Hur mycket det är av de 81 är inte mätt | Litet, men ordningen måste vara densamma |
| 4 | Produktionen | 60 | `sim/Buildings` | Inget värt besväret | |
| 5 | Datorspelarna | 59, toppar på 6–8 ms | `sim/Ai` | Topparna: dela beslutet på flera tick | Stort: ändrar vad datorn gör, alltså regelversionen |
| 6 | Sökvägarna | 21 (ingår i de andra) | `sim/Map` | Inget | |
| 7 | Sikten, bara med den regeln | 6–19 | `sim/Sight` | Inget | |
| 8 | Humöret | 6 | `sim/Humor` | Inget | |
| 9 | Katten och hunden | 5, toppar på 6–7 ms | `sim/Scouts/GameState.Scouts.cs:172` | Topparna är troligen de två sökningarna över hela kartan när en av dem skickas i väg (rad 86). Inte mätt för sig | Medel: vägen måste bli densamma |
| 10 | Kontrollsumman | 821 per gång (1 527 med sikt) | `sim/GameState.cs:172` | Inget: den räknas var hundrade tick | |

130 av 72 000 tick kostar mer än 4 ms. Det dyraste, 8,3 ms, är en halv bildruta och kan ge ett hack som knappt syns.

**Slutsats:** ingenting här är värt en risk för determinismen. Därför är ingenting ändrat.

## Starten och att ladda

| Vad | Tid |
| --- | --- |
| Läsa speldatan | 99 ms |
| En ny match på Hallonbacken, i simuleringen | 309 ms |
| De första tio ticken | 79 ms |
| Ladda ett sparat spel efter 30 / 60 / 120 minuter | 9 / 15 / 30 ms, första gången 110–132 |
| Spara, efter 30 / 60 / 120 minuter | 13 / 18 / 23 ms (fil på 67 / 96 / 119 kB) |
| Spela upp hela matchen från början, 30 / 60 / 120 minuter | 1,6 / 7,5 / 27 s |

Den sista raden gäller bara när ögonblicksbilden i sparfilen inte går att läsa, till exempel efter ett byte av version.

## Vyn

Spelets egen kod i en bildruta, mikrosekunder i medel, main `8aaf00a`. Mätt med stoppur i en kopia av koden, med `tools/matspelet.py`:s match (Hallonbacken, fyra datorer, frö 71). Räkna talen som ungefärliga: samma kod varierar 10–20 procent mellan två körningar.

| | Vad | Ny match, 0,7 | Två timmar, 1,0 | Två timmar, 0,2 | Stora slaget, 0,35 |
| --- | --- | --- | --- | --- | --- |
| | **Hela bildrutan** | **2 880** | **4 890** | **7 770** | **3 460** |
| 1 | Folket ritas, `Klippdocka._Draw` (`Klippdocka.cs:705`) | 156 | 200 | 1 277 | 466 |
| 2 | Allt som lyfts efter markens höjd, `Relief.PlaceAll` (`Relief.cs:138`) | – | 657 | 792 | 212 |
| 3 | Skuggorna, `Shadows.Draw` (`Shadows.cs:56`) | 39 | 317 | 484 | 123 |
| 4 | Raden vid musen, `MapHint._Process` (`MapHint.cs`) | 219 | 267 | 347 | 268 |
| 5 | Soldaterna på minikartan, `Minimap.DrawSoldiers` (`Minimap.cs:271`) | – | 181 | 194 | 376 |
| 6 | Husen rör sig, `BuildingView.Animate` (`BuildingView.cs:1093`) | – | 222 | 230 | – |
| 7 | Musen mot kanten, `Gard.EdgePan` (`Gard.cs`) | 196 | 180 | 222 | 204 |
| 8 | Folket mellan två tick, `PersonView.Interpolate` och `Sync` (`PersonView.cs:1349`, `:581`) | – | 338 | 436 | 292 |
| 9 | Skyltarna, `MapOverlay.DrawSigns` (`MapOverlay.cs:327`) | – | 183 | 206 | – |
| 10 | Kartan läses om, `WorldView.SyncMap` (`WorldView.cs:759`), och vägarbeten och snören | 579 | – | – | – |

Ett streck är för lite för att vara med bland de dyraste i den vyn.

Vad som går att göra åt dem:

| | Vad som går att vinna | Ingrepp och risk |
| --- | --- | --- |
| 1 | En figur ritas om bara när rörelsen byter bild. Att rita många i ett svep skulle ge mer, men bryter sorteringen på djupet | Stort |
| 2 | **Gjort:** den som är gömd ställs inte. Kvar: fråga bara om den som har rört sig | Litet, men varje nod som flyttar sig måste säga till |
| 3 | **Gjort:** bara bitarna kring bilden prövas. Kvar: folkets skuggor räknas om varje bildruta | Litet |
| 4, 7 | **Gjort:** musen frågas en gång per bildruta. På Linux går frågan till X-servern och tillbaka. På Windows är den troligen nästan gratis (slutsats) | Litet |
| 5 | Omkring 1,1 ms per tick sent i en match och 2,2 i Stora slaget, i en och samma bildruta. Ritas den om fem gånger i sekunden halveras det | Litet, men prickarna går då ryckigare |
| 6 | Hus utanför bilden kan hoppas över helt | Medel: varuhögar och rök vet inte om det |
| 8 | Görs i grenen `claude/prestanda-datorn` | |
| 9 | Prövat: att hoppa över skyltar utanför bilden gick inte att mäta | |
| 10 | **Gjort** för vägarbetena och snörena. Kartan läses om hel när något ändras: bara de ändrade rutorna räcker | Medel |

**Topparna** är en bildruta där ett tick räknas, minikartan ritas om och vyn läser det nya tillståndet på en gång: 9–18 ms på mätdatorn i den dyraste av hundra. Att ett tick ibland tar 6–8 ms hamnar ovanpå det.

**Skräp:** 31 kB per bildruta i en ny match och omkring 80 efter två timmar. Vad det består av är inte mätt.

### Ritningen

| Vy | Ritanrop | Ting |
| --- | --- | --- |
| Huvudmenyn | 94 | 398 |
| Ny match, 0,7 | 356 och 589, efter 255 och 314 (två omgångar) | 1 040 och 1 263, efter 939 och 988 |
| En timme, 0,2 | 1 623 | 5 222 |
| Två timmar, 0,2 | 1 730 | 5 456 |
| Stora slaget, 0,35 | 316 | 2 015 |

Motorn kraschar vid 32 768 ting i en bildruta. Här är det långt dit, men grenen `claude/prestanda-datorn` har hittat ett läge som når 32 370: en lång väg som planeras i grus.

## Det som är gjort

Bara i vyn. Skärmbilderna är lika punkt för punkt mot main på dator, telefon och platta, i menyn, på gården, i Stora slaget, på natten och i 80 bildrutor i följd medan kameran hoppar. Undantaget är två bildrutor i följden från den tidiga matchen, där högst 79 punkter skiljer: jorden vid ett vägarbete ritas nu om också när kameran hoppar, och är då ett tick färskare än förut.

| Ändring | Var | Före | Efter |
| --- | --- | --- | --- |
| Gömda noder lyfts inte, och nodens nummer frågas en gång | `Relief.PlaceAll` | 657 µs | 410 µs |
| Bara bitarna kring bilden prövas | `Standing.CastVersion` | 71 µs | 8 µs |
| Musen frågas en gång per bildruta | `Pointer.At`, `MapHint._Process`, `Gard.EdgePan` | 219 µs | 33 µs |
| Bara vägarbeten i närheten ritas | `WayWork.Advance` och `_Draw`, `FarmLife.Advance` | 158 µs | 50 µs |
| Bara snören i närheten ritas | `MapOverlay.Strings` | 130 µs | 90 µs |
| Villkoren utan motoranrop först | `GoodsPile.AddCast` | ej mätt för sig | |

Stoppuren ovan mättes innan `PlaceAll` också hoppade över den som är gömd *med* sitt hus.

Hela bildrutan, `tools/matspelet.py --mot`, spelets kod och omritning ihop, medel och den dyraste av hundra:

| Vy | Före, ms | Efter, ms |
| --- | --- | --- |
| Ny match, 0,7 (bästa av fyra varv) | 3,3 / 14,2 | 2,8 / 12,8 |
| En timme, 1,7 | 7,0 / 18,7 | 4,5 / 10,7 |
| En timme, 1,0 | 7,8 / 21,8 | 5,1 / 11,7 |
| En timme, 0,2 | 8,4 / 17,9 | 5,8 / 12,5 |
| Två timmar, 1,7 | 5,5 / 13,3 | 4,6 / 11,6 |
| Två timmar, 0,2 | 8,7 / 18,0 | 7,0 / 15,3 |
| Huvudmenyn | 0,3 / 0,7 | 0,4 / 1,2 |

Läs de här talen försiktigt. Alla utom den första raden är bästa av två varv, och datorn delas med andra. Den nya matchen gav först 3,9 mot 5,2, alltså åt fel håll, och med fyra varv 3,3 mot 2,8. Stoppuren per del är säkrare, och de säger omkring en halv millisekund. Vinsten efter en timme är alltså troligen mindre än tabellen säger. Menyns skillnad är en tiondel och ligger i bruset.

**Efter att #290 (prestandan på datorn) gick in** är skillnaden mindre, för den tog en del av samma sak. Snörena och högarnas skuggor är nu som i #290. Mätt mot main `c33f637`, bästa av tre varv, på en snabbare mätdator än ovan:

| Vy | Före, ms | Efter, ms |
| --- | --- | --- |
| Ny match, 0,7 | 1,8 / 7,5 | 1,6 / 6,7 |
| En timme, 1,7 | 3,8 / 9,8 | 2,6 / 7,1 |
| En timme, 1,0 | 2,5 / 6,6 | 2,2 / 6,6 |
| En timme, 0,2 | 3,2 / 6,5 | 3,1 / 6,5 |

På långt håll är det alltså ingen skillnad kvar. Den andra raden är troligen till en del brus: main hade en enda bildruta på 152 ms där.

**Prövat och inte taget:** en tabell över vinklar i `InkBatch`, grupperna räknade en gång per tick (20 µs), och skyltar utanför bilden. Ingen av dem gav något som gick att mäta.

## Paketen

Utkastet till 0.9.2, och vad som ligger i det (importerade filer, så som de följer med):

| Paket | MB |
| --- | --- |
| Windows | 262 |
| Mac | 304 |
| Linux | 255 |
| Android | 213 |

| Innehåll | MB |
| --- | --- |
| Ljud: musik 29, bakgrund 11, effekter och röster 8 | 48 |
| Husen, 549 bilder | 35 |
| Folket, två ark (det stora är 30) | 31 |
| Marken och växterna, varav 2 undantas i exporten | 19 |
| Journalfilmen, inte på Android | 17 |
| Djuren | 14 |
| Bilderboken | 13 |
| Gränssnittet | 8 |
| Det gömda, platserna, varorna och resten | 12 |

Resten är Godot och .NET. Det finns inga oanvända bilder att ta bort: proven av stigen och ängen är redan undantagna i `export_presets.cfg`. Folkets ark är den enda filen där det finns något stort att vinna, och det kostar skärpa. Rör det inte.

## Bildminnet

I MB, med platserna och deras bilder i spelet men inte valda i matchen:

| | Datorn, 1280×720 | Telefonen, fulla | Telefonen, lätta |
| --- | --- | --- | --- |
| Huvudmenyn | 344 | 359 | 185 |
| Två gårdar, 40 minuter | – | 505 | 330 |
| Fyra gårdar, en timme | 524 | 544 | 370 |
| Fyra gårdar, två timmar | 542–547 | 568 | 394 |

Det är 12–18 MB mer än den 27 december. Lätta sparar 174 MB jämnt. Målet är 600 efter två timmar (`docs/beslut.md`). Aron läste av 356 MB i menyn på plattan, så talen stämmer där.

Lätta bilder gör inte spelet fortare på plattan. Aron ställde ner allt och såg ingen skillnad, och det är väntat: marken läser lika många punkter hur stora bilderna än är.

## Kvar, i den ordning jag skulle ta det

1. **Marken på plattan**, efter Arons tal: den målade marken eller färre punkter. Det är den enda ändringen som kan flytta 8 bilder i sekunden till något spelbart.
2. **Ljuskartan med halva sidan på en platta**, när marken är löst. Den gav 7 procent här, och skuggornas kanter blir mjukare.
3. **Minikartans soldater fem gånger i sekunden**, om någon märker hack i Stora slaget.
4. **Bara de ändrade rutorna i `SyncMap`**, om det hackar när man bygger mycket tidigt i en match.
5. Leveranserna och de döda grupperna i simuleringen, men först i en version där reglerna ändras ändå.

Pappret som färdig bild är byggt och provat men inte med: bilden skiljer högst ett steg av 256 per färg, och det tar 10 MB. Här gav det ingenting. Ger "Utan papper" något på Arons platta är det värt att lägga in.

## Köra mätningarna igen

```
dotnet run --project sim.cli -c Release -- prestanda tick hallonbacken 120 --fro=71
python tools/matspelet.py ny timme sent --mot ../main/game --varv 4 --uppvarmning=600
$GODOT --path game --resolution 2000x1200 -- --surfplatta --meny --prova=halvmark --matare=1 --uppvarmning=20
```
