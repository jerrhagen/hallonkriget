# Felsökning med nya ögon, 23 december 2026

En genomgång som bara letar fel, efter stabilitetsgranskningen i `kod.md`. Utgångspunkten är main vid `2c7f99a`. Delarna som gicks igenom: `sim/Economy`, `sim/Buildings`, `sim/Map`, `sim/People`, `sim/Advice`, `sim/Data`, `sim/Scouts`, `sim/Humor`, kommandona, repriserna och sparfilerna, `net/`, `sim.cli/` och på vysidan `game/Ui` och `game/Scenes`. `sim/Military` och `sim/Ai` är lästa men inte rörda: det som syntes där står under ett eget avsnitt.

Det mesta hittades inte genom läsning utan av fem nya vakter, som nu går i varje testkörning i en kort variant och i en lång med `HALLON_LANGKORNING`.

## De nya vakterna

| Vakt | Vad den gör | Hur mycket den har gått |
|---|---|---|
| `HashCoverageTests` | Letar upp varje fält i tillståndet med reflektion, från `GameState` och ut i allt det håller i. Ändrar ett fält i taget i matcher som pågår och kräver att `Hash()` blir en annan. Det som inte hör till tillståndet står i en lista med skälet. Ett nytt fält som glöms fäller testet med fältets namn | 228 fält, 36 000 ändringar, i två matcher och två uppdrag |
| `GoodsLedger` | Räknar alla varor i världen efter varje tick: i husen, i händerna, i kattens mun, på marken, på brickorna och på stigar som väntar på grus. Skillnaden mot förra ticket ska vara det som tillverkats minus det som ätits, gått in i recept, byggen, utrustning och grus. En förlust godtas bara när något som får kosta varor hände i samma tick, och en vara ur intet godtas aldrig | 20 matcher på de fem kartorna, två timmar var eller till en vinnare, hälften med slumpade kommandon, och alla tio uppdragen |
| `Inspector` | Efter varje tick: det som inte står i kontrollsumman för att det "följer av" annat ska göra det (rök, dörrar, mål för soldater, listan över dem som ska bort), kartan och husen ska säga samma sak, och inget ska peka på något som inte finns. En gång i sekunden: sådant som har hängt sig för gott, som ett hus som väntar på en arbetare som inte är ute, en vara som blivit kvar i händerna, en hund som aldrig kommer hem. Rådgivaren ser samma matcher för alla spelare | 35 matcher på två timmar eller till en vinnare och 40 uppdrag, med slumpade kommandon i två av tre matcher |
| `LookingTests` | Samma match två gånger. I den ena anropas allt som är publikt på `GameState` med slumpade argument mellan tickarna, också med rutor utanför kartan. Kontrollsummorna ska vara lika i varje tick, och ingen fråga får kasta | En halv miljon frågor, 60 metoder, 35 minuter på två kartor |
| `ForeignCommandTests` | Samma match två gånger. I den ena skickar spelarna hela tiden order om varandras hus, grupper och mark. Kontrollsummorna ska vara lika i varje tick | 36 000 kommandon av minst 20 slag |
| `BrokenSaveTests` | Förstör en till tre byte i en sparfil. Det som går att läsa får inte begära en större karta eller en längre match än en riktig, och uppspelningen får bara ge de tre fel som den som laddar väntar sig | 6 000 filer lästa, 1 500 spelade |

Den långa varianten:

```
HALLON_LANGKORNING=4 dotnet test sim.tests -c Release --filter "GoodsLedgerTests|InspectionTests|LookingTests|BrokenSaveTests"
```

## Funnet och rättat

Varje rad har ett test som föll före rättningen.

### Kärnan

| Fel | Hur det syntes | Rättning | Test |
|---|---|---|---|
| **En samlare som gav upp på väg hem lade varan i stugan utan att den räknades som tillverkad.** Stocken, höet, fisken eller skrotet fanns i förrådet men inte i `Produced`. Ett uppdrag som räknar det som görs (`GoalKind.Make`), datorns byggordning (`WhenProducedGood`) och dagbokens "hallon plockade" räknade för lite | Varuräkningen: "1 timmer ur intet", nio gånger i 15 långa matcher | `LieDown` räknar varan när stugan tar emot den (`sim/People/GameState.Mood.cs`) | `TheLogOfAWoodcutterWhoGivesUpOnTheWayHomeCountsAsMade` |
| **Det som låg på marken där ett hus ställdes ut blev liggande under huset.** Mitt under en ladugård, en loge eller en maskinhall är alla rutor runt om stängda, så ingen bärare och ingen katt kom åt det, och det låg kvar i listan för alltid | Inspektionen, i ett uppdrag med gäss och slumpade byggen | `AddBuilding` flyttar det till dörren (`MoveDroppedFromUnder`) | `WhatLiesWhereAHouseIsPlacedIsMovedToTheDoor` |
| **Sylten åts bara när pannkakorna var det sista man åt.** Beslutet säger att sylt räknas ihop med pannkakor. En kopp kaffe eller en abborre emellan gjorde att sylten blev stående, och anfallsbonusen med den | Läsning av `ArriveAtTable` | Det som har ätits vid bordet räknas, inte bara det senaste | `JamGoesWithThePancakesAlsoAfterACupOfCoffee` |
| **Listan över personer som ska tas bort kunde ligga kvar till nästa tick.** Datorn rustar efter att listan har tömts, så den som gick upp i en katapult fanns kvar i ett tick till. Listan står inte i `Hash()`, så tillståndet mellan två tick var inte hela tillståndet | Inspektionen, minut 26 i en match på Hallonbacken | `Tick` tömmer listan sist (`sim/GameState.cs`) | `InspectionTests` |
| **En trasig sparfil kunde begära vad som helst när den laddades.** `Replay.Read` kontrollerade antalen men inte innehållet. Att ladda är att spela upp, så en fil med en karta på 6 944 rutor i bredd, en negativ höjd eller en match på 57 000 tick i stället för 450 lästes som hel. Uppspelningen kastade `IndexOutOfRangeException` och `ArgumentException` i stället för det som den som laddar väntar sig. Ett kommando med fel tick stoppade tyst alla kommandon efter det | 5 av 6 000 förstörda filer lästes som hela, och 29 av 1 500 gav oväntade fel | `Read` vägrar en karta utanför 1–128 rutor, platser utanför kartan, okänd terräng, okänt läger och okänd svårighet, kommandon och kontrollsummor i fel ordning och ett slut som inte stämmer med dem. `Play` gör om en uppsättning som inte går att starta till `ReplayMismatchException` | `BrokenSaveTests` |
| **Avvikelsesökningen spelade aldrig upp två repriser av ett uppdrag**, och sade att speldatan var en annan: den jämförde med speldatans kontrollsumma, och ett uppdrags repris har uppdragets. En vanlig start och en snabbstart räknades som samma match | Läsning av `ReplayComparison` | `Fits` i stället, och uppdraget och starten jämförs | `ReplayComparisonEdgeTests` |
| **`WouldShutIn`, `CrowdingAt` och `TrafficAt` kastade för en ruta utanför kartan**, eller svarade för en annan ruta. Gränssnittet frågar bara `WouldShutIn` där huset får stå, så det har inte hänt | `LookingTests` | Frågorna svarar för rutor utanför kartan | `LookingTests` |
| **Grus som ingen kunde bära stoppade de andra leveranserna.** Fanns det ingen ledig bärare som nådde stenen svarade `MatchGravel` att bärarna var slut, fast en stod ledig på andra sidan vattnet. Då fick inget hus med vanlig tur något den omgången, så länge gruset väntade. Det är samma fel som `kod.md` rättade på de andra ställena | Läsning av `MatchGravel` | Frågar `HasIdleCarrier`, som de andra | `GravelNobodyCanCarryDoesNotStopTheOtherDeliveries` |
| **Två tal i speldatan som kärnan inte tålde.** En arbetsbonus över hundra procent gav en division med noll i varje hus med en arbetare som druckit svagdricka. Ett hus med byggtiden noll blev aldrig klart | Läsning av `Building.UpdateProduction` och `AddWork` | `GameData` vägrar dem | `GameDataEdgeTests` |

`Replay.RulesVersion` är 21. Brödgårdens repris är inspelad igen. De två `GoldenHash` är oförändrade: rättningarna rör inget i de matcherna. Balansen är inte ändrad.

### Gränssnittet

Funnet vid genomläsning av hela `game/Ui` och `game/Scenes`. Rättningarna är byggda (`dotnet build` i `game/`) men inte provspelade: Godot finns inte i den här behållaren.

| Fel | Rättning |
|---|---|
| **Med Sixten eller Major vald gick varje högerklick till honom, också sedan en grupp hade valts.** Ett klick på rådgivarens porträtt väljer katten. Valde man sedan soldater var båda valda, anfallsringarna ritades som om gruppen skulle gå, och gruppen fick aldrig sin order | `SelectGroups` släpper katten (`Hud.cs`) |
| **Rivfrågan låg kvar när panelen stängdes.** Rivverktyget öppnar huset med frågan ställd. Stängde man med Escape rev ett enda klick huset nästa gång det valdes, och raden vid musen sade "Riva? Klicka igen" | Frågan glöms när panelen stängs eller ett annat hus väljs (`BuildingPage.ForgetQuestion`) |
| **Grusverktyget och fällan följde med till andra flikar**, så ett vänsterklick på kartan grusade eller lade en fälla i stället för att välja huset | `ShowTab` lägger undan dem |
| **Fällan var grön och skickades där kärnan säger nej**: på grannens mark, i vatten och med tio fällor ute | `MapTools.CanTrap` har kärnans villkor |
| Avgörandet kunde handla om vinnaren när de två sista föll i samma tick | `Hud.End` hoppar över vinnaren |
| Slutögonblicket kunde sätta fart på matchen igen bakom slutscenen efter ett klick (misstänkt: beror på i vilken ordning Godot kör bildrutan) | `EndMoment._Process` gör inget efter `Finish` |
| Dagbokens "det varade i" växte medan man satt kvar efter en nätmatch | `DiaryWriter.Length` räknar till när det avgjordes |

Alla 21 ställen i gränssnittet som skapar kommandon jämfördes med `ApplyCommands`: rätt A, B och C, rätt id och rätt spelare överallt.

### Nätet

NÄTET

## Inget fel hittades

- **Kontrollsumman täcker hela tillståndet.** Av 228 fält ändrar alla `Hash()` utom tjugotvå som räknas ut ur resten, och de står i `HashCoverageTests.NotState` med skälet. Tre av dem (`_smoke`, `_doors`, `_targets`) räknar `Inspector` efter i varje tick.
- **Att titta ändrar ingenting.** Ingen av de 60 publika frågorna på `GameState` lämnar spår efter sig. Två datorer i ett nätspel kan alltså ha olika paneler öppna.
- **Order om grannens saker gör ingenting.** Varje kommando kontrollerar ägaren.
- **Inget kommer ur intet.** Efter rättningen ovan stämmer varuräkningen i varje tick av de 20 långa matcherna och de tio uppdragen. Det som försvinner har en av orsakerna i tabellen nedan.
- **Inget hängde sig** i de 35 långa matcherna och 40 uppdragen: inget hus väntade på en arbetare som inte var ute, ingen stod med en vara i händerna utan att vara på väg med den, ingen hund blev borta, ingen planerad stig glömdes, och ingen stod instängd i ett hus.
- **Ordning som beror på `Dictionary` eller `HashSet`:** inga sådana i `sim/`. `net/` NÄTORDNING
- **Heltal:** inget i de genomgångna delarna kan slå runt inom en match. Kommandon med `int.MaxValue` som koordinat faller på dörrens plats (`CanPlace`), och `CancelTraining` med `int.MinValue` faller på köns längd.
- **Rådgivaren** kastade inte för någon spelare i någon av matcherna.

### Vart varorna tar vägen

Förluster som reglerna tillåter, i 20 matcher à två timmar (dator mot dator, hälften med slumpade kommandon):

| Orsak | Varor |
|---|---|
| Ett hus togs, och det som låg där är borta | 6 315 |
| Ammunition, bensin och hundmat (räknas inte någonstans, se nedan) | 4 337 |
| Lillstugan tog betalt (3 536) och verktyg (1 826) | 5 362 |
| Någon gav upp med händerna fulla, och stugan var full eller tagen | 453 |
| Ett hus revs | 149 |
| Suggan åt | 62 |
| En grusbeställning togs tillbaka med sten framme | 6 |
| En rekryt med en gammal bricka gick upp i en katapult | 4 |

## Funnet och inte rättat

| Var | Vad | Varför inte |
|---|---|---|
| `sim/People/GameState.Mood.cs` (`LieDown`) | Den som ger upp bär varan hem, men är stugan full eller tagen är varan borta: 453 varor i 20 långa matcher. En bärare som inte blir av med sin vara ställer den annars ovanpå (`PutOnTop`) | Det står så i koden med flit ("utan plats i stugan är varan borta"). Arons beslut |
| `sim/Buildings/GameState.Demolish.cs` (`RemovePath`) | Sten som redan ligger framme försvinner när grusbeställningen tas tillbaka | Samma regel som för ett bygge som rivs: inget material kommer tillbaka |
| `sim/People/GameState.People.cs` (`PlanPath`) | En planerad stig gör rutan till spelarens för gott, också när stigen tas bort, och det finns ingen gräns för hur många som planeras. Den som planerar stigar över all mark som ingen äger hindrar grannen från att bygga där, gratis. Tusentals planerade rutor kostar också tid i varje tick för varje ledig hantlangare | En regel, inte ett fel i koden. Förebilden har ingen ägd mark |
| `sim/Buildings/Building.cs` (`SelectRecipe`) | Det som ligger i inlagret när spelaren byter recept blir kvar där tills huset rivs | Som i förebilden |
| `sim/People` | Den som står ledig där ett hus ställs ut står kvar mitt i huset tills hen får något att göra. Hen kommer ut, men det ser fel ut | Utseende. En ledig kunde gå till dörren |
| `sim/Buildings/Building.cs`, `sim/Map/GameMap.cs` | `PutInput`, `TakeOutput`, `SetTerrain`, `SetOwner` och ett tjugotal till är publika. "Bara `GameState.Tick` ändrar spelet" hålls av att ingen i `game/` anropar dem (utom `Uppvisning`, med flit) | Att göra dem interna rör hundratals rader i testerna |
| `sim.cli/` | Fel argument ger en stackutskrift: `dator abc`, `dator -3`, `uppdrag finnsinte`, en karta som inte finns. `startplatser grannarna 0` skriver "±Infinity procentenheter" | Ett verktyg för oss själva, och en annan session ändrar i filerna |
| `game/Ui/StockPage.cs` 23 | I ett uppdrag byggs förrådsfliken inte om när en vara som uppdraget inte gör kommer in ändå, till exempel det Sixten bär hem. Den syns i stugans egen sida men inte i fliken | Misstänkt, inte prövat |
| `game/Scenes/Gard.cs` 131, `Regi.cs` 60 och 177, `game/Ui/EndScene.cs` 98 | Kastar med provargument: `--grupp=0` utan grupper, `--klicka=` med ett semikolon sist, `--slut` med en ensam gård | Går inte att nå i vanligt spel |

## Det som syntes i `sim/Military` och `sim/Ai`

Inte rört. Fil och rad gäller main vid `2c7f99a`.

| Var | Vad | Förslag |
|---|---|---|
| `sim/Military/GameState.Combat.cs` 179 (`SoldierGivesUp`), `GameState.Military.cs` 104 (`MakeSoldier`) | **En kaffedräng som ger upp behåller brickan som rekryt.** Rustas han om till något annat står kaffet och maten kvar hos en soldat som aldrig serverar, och går han upp i en katapult som andra man är de borta. Rustas han till kaffedräng igen har han den gamla brickan. I 20 långa matcher blev 855 koppar och portioner stående så. Datorn räknar dem som sitt kaffe (`sim/Ai/GameState.Computer.cs` 833 räknar brickan hos alla, inte bara hos kaffedrängar) | Töm brickan i `SoldierGivesUp`: lägg den på marken med `Drop`, så hämtar en bärare den |
| `sim/Military/GameState.Military.cs` 65 och 147, 683, `GameState.Defence.cs` 162 och 173 | Ammunition, bensin och hundens mat tas ur lagret utan att räknas någonstans. Allt annat som går åt står i `Player.Eaten` eller följer av `Equipped` och recepten. Varuräkningen kan därför bara kontrollera att de varorna inte kommer till, inte att de går åt rätt | Räkna dem, till exempel i `Eaten` |
| `sim/Military/GameState.Defence.cs` 272 (`ArmTrap`) | Fällan gillras fast hantlangaren inte står på rutan. Blir vägen stängd medan hen går stannar hen där hen är, och fällan är gillrad ändå | `if (p.Tile != p.TargetTile)` gå dit igen eller ge upp, som `LayGravel` |
| `sim/Ai/GameState.Computer.cs` 35 (`Computer`) | Kastar för ett negativt spelarnummer. Alla andra frågor med ett nummer svarar null | `player >= 0 &&` |
| `sim/Military/GameState.Combat.cs` 77 och `sim/GameState.cs` (`Tick`) | Ordningen i ett tick är strid, sedan datorn. Det datorn tar bort blev därför liggande till nästa tick. Rättat i `Tick`, se ovan, men den som flyttar om i `ResolveCombat` bör veta om det | |

Det som stod under "I de upptagna mapparna" i `kod.md` är inte prövat igen här.

## Det jag inte hann

- **Att provspela rättningarna i gränssnittet.** De är lästa och byggda. Någon bör välja Sixten, sedan en grupp, och högerklicka.
- **`sim/Advice` rad för rad.** Rådgivaren har sett alla de långa matcherna utan att kasta, men vad han säger och när är inte granskat.
- **`sim/Data/GameData.cs` rad för rad** (1 100 rader). De tal som kärnan delar med eller räknar ner från är kontrollerade, resten inte.
- **`sim/Campaign`** hörde inte till uppdraget. Uppdragen är med i alla vakterna, och de tio spelplanerna vinner med sina tre frön.
- **Repriser mellan plattformar.** Allt här är kört på Linux. Kontrollsummorna på macOS och Windows kontrolleras av GitHub Actions när grenen slås ihop.
- **`tools/langkorning.py` och `tools/slumpklick.py`** kräver Godot och är inte körda.

## Kontrollerna

KONTROLLER
