# Sikten

Vad var och en ser, i en match där valet Sikt är *Bara det man ser* (`MatchSetup.Sight`, `SightRule.Seen`). Talen står i `data/sikt.json` och läses till `GameData.Sight`. Med *Allt syns*, som är förvalt och alltid gäller i kampanjen, finns inget av det här: då räknas ingenting, inget läggs i kontrollsumman och varje fråga svarar ja.

## Vem som ser

Folk, soldater och djur som är utomhus, färdiga hus som ingen har tagit (räknat från väggen), och Sixten och Major när de inte ligger under huset. Gärdsgårdar och staket ser inget. Skog och höjder skymmer inte. Lagkamrater har samma ögon (`Eyes`).

En hustyp kan ha en egen synvidd i `per_house`. Den som ser längre än de andra husen är en utkik (`IsLookout`), och vedtraven är den enda. Den ser längst av alla, men bara medan vedkastaren är på plats (`HasWorker`): den som är på väg dit, äter eller vilar ser inget därifrån, och då ser traven som alla andra hus. Veden spelar ingen roll. `SightOf(hus)` säger hur långt ett hus ser just nu. Vyn ritar en ring runt den när man ställer ut den, och när man väljer den medan vedkastaren är där (`Hud.LookoutRing`).

Varje lag tittar efter två gånger i sekunden, och lagen turas om (`UpdateSight`).

## Vad man vet

| Fråga | Svar |
|---|---|
| `Sees(spelare, ruta)` | någon av de egna ser rutan nu |
| `Sees(spelare, person)`, och `Scout` och `Group` | sedd nu eller för högst `linger_seconds` sedan. De egna och lagkamraternas syns alltid, och den som slåss med någon av dem |
| `Sees(spelare, hus)`, `Knows`, `MemoryOf` | syns huset nu, har någon sett det, och hur det såg ut sist (`HouseMemory`, med ticket; `Gone` när någon har sett att det är borta) |
| `GroundAsSeen(spelare, ruta)` | rutan som spelaren känner den, för `GameMap.SetLook`: stigar, åkrar, träd och vad som står där. Den egna marken känner man alltid. `CopyGroundAsSeen` ger hela kartan på en gång, till vyn |
| `SeesEverything(spelare)` | allt syns: valet är Allt syns, matchen är avgjord, hela laget är ute, eller så är det någon som bara tittar (-1) |

Kartan och husen som de såg ut när matchen började känner alla till. En ruta minns man som den var när den gick ur sikte.

## Order

En människa kan inte anfalla en grupp som inte syns eller ett hus som ingen har sett. Den grupp som tappar bort dem den följer efter går dit de sågs sist, och den som ska ta ett hus som är borta går dit och ser det. Datorn frågar aldrig: den ser allt, och spelar likadant med båda valen (`SightTests.TheComputerPlaysTheSameMatch`).

En lucka är kvar med flit: går det inte att bygga på ett ställe där ingen har sett något står det ett hus där.

## Kontrollsumman

Ögonen och `SeenUntil` på folket står i `Hash()` när valet är gjort. Talen i `sikt.json` står inte i `GameData.Fingerprint`, för då hade alla gamla summor ändrats, utan i `FingerprintFor(uppdrag, sikt)`. `shade_percent`, hur mörk skuggan är, står inte i någon summa: den syns bara i bild.

Hur tidigt varslet om ett anfall kommer mäts med `sim.cli -- nyborjare 200 normal --sikt=ser` och `dator`. Den låtsade nybörjaren bygger vedtraven vid landsvägen när rådet säger det, halvvägs till grannen eller så många rutor hemifrån som `--utkik=25` säger (0: ingen). Den räknar också ut när varslet hade kommit i samma matcher om vedtraven inte hade stått där. Jämför de två, för mellan två omgångar matcher skiljer slumpen mer än utkiken. Andra tal provas med `--sikt=folk,hus,spejare`, till exempel `--sikt=6,8,12,vedtraven:20`. Grannen kommer till gården i ungefär var tredje match, så fyrtio matcher räcker inte: medianen hoppade mellan 12 och 48 sekunder. Titta hellre på hur ofta man får minst en kvarts minut. Vad det kostar mäts med `prestanda tick hallonbacken 60 --sikt=ser`.
