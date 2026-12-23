# Granskning av koden, 23 december 2026

Buggar, fel och stabilitet efter byggdygnet. Utgångspunkten är main vid `3ea3322`. `sim/Ai/`, `sim/Military/`, `sim.cli/`, `data/ai/dator.json` och `data/maps/hallonbacken.json` ändrades av en annan session samtidigt och är inte rörda här; det som hittades där står under Inte rättat.

## Så prövades det

| Vad | Hur | Hur mycket |
|---|---|---|
| Långa matcher | `HALLON_LANGKORNING=14 dotnet test sim.tests -c Release --filter NothingGetsStuck`: dator mot dator på de fem kartorna och alla svårigheter, till en vinnare eller i fyra timmar speltid (lätt: två), med en vakthund (`sim.tests/Stability/Watchdog.cs`) som varje sekund letar efter folk, varor, hus och grupper som har fastnat | 210 matcher efter rättningarna. Alla 140 på normal och svår fick en vinnare, efter 45–146 minuter |
| Slumpade kommandon | `... --filter RandomCommandTests`: alla kommandon, rimliga och orimliga, ovanpå matcher och ovanpå kampanjens uppdrag. Lager, reservationer, platser och humör räknas efter var sjunde tick, och matchen sparas och laddas vid slumpade tick | 20 matcher och 40 uppdrag, en timme var |
| Klick | `python tools/slumpklick.py match\|uppdrag\|meny\|slut` | 72 600 steg i 106 spel |
| Minne | `python tools/langkorning.py`, med fönster i 109 minuter speltid på Hallonbacken, och match och meny fram och tillbaka | se nedan |
| Nätet i minnet | `HALLON_LANGKORNING=12 dotnet test net.tests -c Release --filter Chaos`: hack, avbrott, stillastående datorer, spelare som går, värdar som dör, och en gäst som skickar skräp | 144 matcher, 800 främlingar |
| Nätet på riktigt | `python game/Net/natprov.py --fall alla`, nu med `hackig` och `fyra` | nio fall |

I en vanlig testkörning går en kort variant av de långa matcherna, de slumpade kommandona och nätet i minnet.

## Rättat

### Bärare gick fram och tillbaka med samma vara till ett förråd som fienden hade tagit

*Allvarligast av allt: det hände i fem av tio matcher på svår, och aldrig på lätt eller normal i den körningen.* Ett taget förråd är tomt och såg ut som det bästa stället att bära överskott till. Där tog ingen emot varan, bäraren skickades till nästa förråd, och nästa bärare gick samma väg. Med två tagna förråd gick de mellan dem. Det drabbar den som just har blivit anfallen, när bärarna behövs som mest.

Syns med: `HALLON_LANGKORNING=2` på den gamla koden, 25 leveranser som bytte mål minst tre gånger i 30 matcher. `FindStorageWithSpace` (`sim/Economy/GameState.Deliveries.cs`) frågar nu om förrådet är taget. Test: `NothingIsCarriedToAStoreTheEnemyHasTaken`.

### Det närmaste målet valdes också när ingen kom dit, om och om igen

Ett hus, en vara, en stigruta, ett bord eller en gran på andra sidan vatten, en mur eller en rad hus var "närmast", och så länge den fanns valdes inget annat. En planerad stig på en ö gjorde att inga stigar trampades. En bärare som hade byggts in vid ett hus var alltid den lediga som stod närmast, och då fick det huset inget. En vara som låg i ett avskuret hus dolde samma vara i boden.

Kartan håller nu reda på vilka rutor som hänger ihop (`GameMap.RegionAt`, räknas om när en ruta stängs eller öppnas), och `Pathfinder.CanReach` svarar på en gång om det finns en väg. Bärare, hantlangare, arbetare, hungriga och samlare väljer bara bland det de kommer till. Det gör också att en sökning som inte kan lyckas inte längre letar igenom hela kartan i varje tick. `CanReach` jämförs med en uttömmande sökning på 300 slumpade kartor (`CanReachAnswersLikeALongSearch`). Tester: sju stycken i `sim.tests/Stability/StuckTests.cs`.

### En grupp som skickades ut i sjön stod kvar med sin order för alltid

Ett högerklick i vattnet, på en ö eller med leden så att en rad hamnade på andra sidan bäcken: gruppen blev stående på marsch. En grupp på marsch slåss inte mot den den ser och går inte och äter, så den gick under där den stod. Nu går ordern till närmaste ruta som gruppen når, och en marsch är slut när ingen som är kvar på vägen har någon väg till sin plats (`sim/People/GameState.Reach.cs`). Tester: `AGroupSentWhereNobodyCanStandStopsAtTheShore`, `AGroupWithARowAcrossTheBrookStillArrives`.

### En hantlangare gick till en stig som inte fanns

Ställdes ett hus ut på en planerad stig försvann stigen från kartan men inte ur listan. En hantlangare gick dit, såg att det inte fanns något att trampa, och gick dit igen, resten av matchen. Bara en trampar i taget när det finns byggen, så inga andra stigar blev gjorda heller. Samma sak med en planerad råttfälla under ett hus, som dessutom räknades som en av de tio. `AddBuilding` tar bort båda (`ClearPath` i `sim/GameState.cs`).

### Den som stod där ett stort hus ställdes ut kom aldrig ut

Mitt i en loge, en ladugård eller en maskinhall är alla åtta rutorna runt om stängda. Personen stod kvar där tills hen svalt, vilade och svalt igen. Den som står i ett hus får nu gå ut genom det (`Pathfinder`, `Step`). Test: `ThePersonUnderANewHouseWalksOut`.

### Bäraren vid den spärrade dörren

Spärrades en vara medan den bars dit, eller hade huset fått nog, och förråden var fulla, stod bäraren kvar vid dörren med den i händerna. Datorn spärrar och öppnar hela tiden, och tre av dess bärare i 60 matcher stod så i mer än fem minuter. Nu ställs varan ovanpå i närmaste förråd, som det hantlangarna gör för hand (`Building.PutOnTop`). Förrådet kan alltså visa 52 av 50.

### Uppdrag 5 och 8 gick att fastna i

Den som själv rev Hönshuset (uppdrag 5) eller Boden (uppdrag 8), "får inte falla", hade ett mål som varken var nått eller missat. Uppdraget gick inte att vinna, och utan tidsgräns inte att förlora. Nu är det förlorat om inget nytt är på väg. Test: `DemolishingTheHouseToKeepLosesTheMission`.

### Mindre

- En rekryt som var på väg till en loge som blev tagen gick in i den och stannade där, fast en annan loge stod öppen. I en tagen loge gick det att rusta en kaffedräng, eftersom han inte kostar någon utrustning.
- En arbetare vars hus hade skurits av behöll platsen och tog ingen annan.
- En trasig sparfil kunde begära hur mycket minne som helst när listan med sparade spel lästes. `Replay.Read` kontrollerar antalen mot filens längd, och 4000 slumpade trasiga filer ger `InvalidDataException` eller `EndOfStreamException` och inget annat.
- En text per match låg kvar i minnet (klockan på lappen med målen, som aldrig sattes dit i en vanlig match).
- `Regi` kastade ett undantag om någon annan höll i `in.txt` just då, läste tangenterna 1 och 2 som punkter, och alla klick utan fönster hamnade i hörnet. Med `--headless` fungerar de nu.

Regelversionen är 16. Sparade spel från version 15 går inte att öppna.

## Inget fel hittades

- **Slumpade kommandon:** inga undantag, inga negativa lager, inga reservationer som inte stämmer, ingen utan plats på kartan, och varje sparfil gav samma tillstånd.
- **Klick:** inga undantag och inga `SCRIPT ERROR`. Från varje läge i en match går det att få spelet att gå igen med Escape.
- **Minnet:** 149 MB vid start och 166 MB efter 109 minuter på Hallonbacken med fyra gårdar, i takt med antalet hus och folk; C#-delen ligger på 14–33 MB hela tiden. Bilderna i grafikkortet går från 178 till 384 MB när fler sorters hus syns, och stannar där. Åtta matcher i rad från menyn: samma minne efter den andra som efter den åttonde.
- **Varningen om läckta resurser vid avslut** gäller ett teckensnitt, en stil och tre bilder (`--verbose` räknar upp dem). Troligen är det sådant som hålls i `static`-fält, som i `Icons` och `Style`, och som Godot räknar innan C# har släppt det. Antalet växer inte med tiden eller med antalet matcher. Lämnat som det är.
- **Bildtakten är inte mätt.** Andra körningar tog all processorkraft medan jag provade, så talen (10–18 bilder i sekunden på Hallonbacken efter en timme, i dubbel hastighet) säger inget om en ledig dator. Mät om med `--matt=5` i `Vyprov`, eller steget `matt` i `tools/spela.py`.
- **Nätet:** alla som är kvar har samma kontrollsummor hela vägen, ingen match blev stående, och inget en gäst skickar stoppar de andra. Fyra processer på Hallonbacken, varav en hackig: 180 kontrollsummor lika. Varje spelare kan däremot pausa alla andra i upp till 30 sekunder i taget genom att stå still; det är så låsteget är gjort.
- **Determinismreglerna:** inga flyttal, klockor, trådar, `Dictionary` eller `HashSet` i `sim/`. Alla fält i tillståndet som jag kunde följa ingår i `Hash()`, utom de som räknas om i varje tick.

## Inte rättat

### I de upptagna mapparna

| Var | Vad | Förslag |
|---|---|---|
| `sim/Military/GameState.Defence.cs` 197 och 247, `GameState.Military.cs` 160 | Lagning, råttfällor och logen: det närmaste väljs också när det inte går att nå, och döljer de andra. En fälla på en ö stoppar alla fällor | `&& CanReach(p, ...)` i jämförelsen, som i `FindLaborerJob` |
| `sim/Military/GameState.Military.cs` 610 (`FightingSpot`) | Den närmaste lediga rutan intill fienden kan ligga på andra sidan muren fast en annan går att nå. Då släpper soldaten fienden | Samma sak. Det kostar mer här, för det frågas ofta |
| `sim/Military/GameState.Defence.cs` 364 (`CheckVictory`) | Förlorar de två sista gårdarna i samma sekund blir ingen vinnare och matchen tar aldrig slut. Det kräver att den sista soldaten faller samma sekund som han tar det sista förrådet. Det har inte hänt i någon körning | Den som har tagit flest hus vinner, eller spelaren med lägst nummer |
| `sim/Military/GameState.Defence.cs` 292 (`Captures`) | Med tre gårdar eller fler: byter den som står vid dörren ägare fortsätter tiden att räkna, och den nya tar huset direkt | Nolla `CaptureTicks` när `CaptureBy` byts |
| `sim/Ai/README.md` | "Ger sina kommandon samma väg som människor": datorn anropar kärnans metoder direkt | Rätta meningen |

### Spelets regler, som Aron får avgöra

- **Lätt mot lätt tar aldrig slut.** Ingen av dem anfaller. Det är meningen att den lätta datorn väntar, och en människa är alltid med.
- **Hus går inte att slå sönder**, så den som bygger en rad hus runt sin gård stänger ute alla som inte redan är inne. Vågorna i ett uppdrag blir då stående utanför, och ett uppdrag som ska slå tillbaka dem kräver att man går ut. Går att göra något åt genom att låta murbrytarna ta sig igenom.
- **Den som bygger in sig** (en dörr där alla rutor omkring är upptagna) får ingen varning. Bärare som är inne i vrån när den stängs står där med det de bär tills de ger upp. `CanPlace` kontrollerar bara att dörrutan själv är öppen.
- **Att ladda en lång match** är att spela upp den: tre och en halv sekund för en timme på Grannarna, sexton för en timme på Hallonbacken, och mer på en långsam dator. Skylten Laddar visas. En sparfil med hela tillståndet vore snabbare men är ett eget arbete.
- **Små frön ger små första tal** ur `Rng` (xorshift utan uppvärmning), och menyn slumpar frön mellan 1 och 9999. Det enda som läser de första talen är `Grudges`: vem en dator går mot av två grannar som är lika nära. Det finns inga sådana på kartorna i dag. Att värma upp generatorn ändrar alla matcher.

### Överblivet

Borttaget: fas 0:s vandrare (`Walker` och två kommandon, som en motspelare kunde skicka i en nätmatch), provscenen `Stilprov` och `Pyssling`, och tre metoder som ingen anropade. READMEs i `sim/` som sade "inte här än" om sådant som finns är rättade.

Kvar:

- `sim/Determinism/Fixed.cs` används bara av sina egna tester sedan vandrarna försvann. `CLAUDE.md` (regel 1) säger att positioner är `Fixed`, men de är hela rutor och hur långt in på steget personen är. Regeln bör skrivas om och filen tas bort; `CLAUDE.md` är Arons.
- `CLAUDE.md` nämner inte `tools/slumpklick.py`, `tools/langkorning.py`, `HALLON_LANGKORNING` eller nätprovets två nya fall.
- `NetCodec` har egna kopior av `WriteVarInt` och `ReadVarInt` ur `CommandCodec`. De är lika och prövade. De i `sim` är `internal`.
- `BuildingDef.GathersFrom`, `GatherRadius` och `Building.Covers` används bara av tester.
- Provscenerna `Figurprov`, `Stridsprov`, `Vyprov` och `Putsprov` används i beskrivningarna under `art/` och i `docs/beslut.md` och är kvar. `Uppvisning` ändrar tillståndet med reflektion och är bara till för dem.
- `HouseArt.Site` och `EffectArt` håller sina bilder i `static`-fält. Se läckorna ovan.

## Hur stabilt det är

Kärnan och nätet är stabila: inget jag har gjort har fått dem att kasta, räkna olika eller stanna. Det som var fel var att folk och varor fastnade när något stängdes eller togs, och det märktes mest för den som hade blivit anfallen. De lägen jag kunde hitta är borta. Kvar är det som står ovan, och det som bara syns när en människa spelar på riktigt: klicken här är slumpade, och ingen har tittat på bilden medan de gjordes.

## Kontrollerna

`dotnet test -c Release` är grönt. Brödgården svarar ja. Uppdragens tio spelplaner vinner med alla tre fröna. Dator mot dator, 400 matcher på normal: Torpet 50,5 procent, Storgården 49, oavgjort 0,5 (före: 53,3 och 46,5). Den östra startplatsen på Grannarna vinner 55,8 procent, ungefär som före (54,8).
