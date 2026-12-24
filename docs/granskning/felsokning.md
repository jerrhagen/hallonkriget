# Felsökning med nya ögon, 23–24 december 2026

En genomgång som bara letar fel, efter stabilitetsgranskningen i `kod.md`. Den är gjord i två omgångar. Den första utgick från main vid `2c7f99a`. Den andra började om efter att main hade fått hallonsnåret som segerväg, stormningen och närstriden, lägrens olika start, Sixten och Major som figurer i reglerna, handboken och lägrens arméer (main vid `8604479`, regelversion 22), och lät alla vakterna gå över det nya. Sedan slogs prestandaarbetet och ögonblicksbilden i sparfilen ihop (main vid `8b5dd98`), och vakterna gick över det också. Sist kom balansen efter snåret (main vid `be7242d`): måltiden som tar tid och bordet med sex platser, klockan som börjar en måndag klockan sex och uppdragens veckodagar, bärarna som håller sig på stigen och datorns larm. Vakterna gick över det med, och den långa varuräkningen hittade då ett fel till, som hade funnits hela tiden. Allra sist kom flerspelarläget (main vid `62ad80d`): lag, lass mellan lagkamrater, den som får tillbaka sin gård av datorn, och ett nytt nätprotokoll. Vakterna gick över lagen och lassen, och två fel till kom fram. Regelversionen är 24.

Delarna som gicks igenom: `sim/Economy`, `sim/Buildings`, `sim/Map`, `sim/People`, `sim/Advice`, `sim/Data`, `sim/Scouts`, `sim/Humor`, kommandona, repriserna och sparfilerna, `net/`, `sim.cli/` och på vysidan `game/Ui` och `game/Scenes`. `sim/Military` och `sim/Ai` är lästa men inte rörda: det som syntes där står under ett eget avsnitt. Hur mycket av varje del som verkligen lästes i den andra omgången står under "Det jag inte hann".

Det mesta hittades inte genom läsning utan av vakter, som nu går i varje testkörning i en kort variant och i en lång med `HALLON_LANGKORNING`.

## De nya vakterna

| Vakt | Vad den gör | Hur mycket den har gått |
|---|---|---|
| `HashCoverageTests` | Letar upp varje fält i tillståndet med reflektion, från `GameState` och ut i allt det håller i. Ändrar ett fält i taget i matcher som pågår och kräver att `Hash()` blir en annan. Det som inte hör till tillståndet står i en lista med skälet. Ett nytt fält som glöms fäller testet med fältets namn | 273 fält, 40 000 ändringar, i två matcher och två uppdrag |
| `GoodsLedger` | Räknar alla varor i världen efter varje tick: i husen, i händerna, i kattens mun, på marken, på brickorna och på stigar som väntar på grus, och på lassen mellan lagkamrater. Skillnaden mot förra ticket ska vara det som tillverkats minus det som ätits, gått in i recept, byggen, utrustning och grus. En förlust godtas bara när något som får kosta varor hände i samma tick, och en vara ur intet godtas aldrig | 20 matcher på de fem kartorna, två timmar var eller till en vinnare, hälften med slumpade kommandon, alla tio uppdragen, och fyra matcher med två lag som skickar lass till varandra |
| `Inspector` | Efter varje tick: det som inte står i kontrollsumman för att det "följer av" annat ska göra det (rök, dörrar, mål för soldater, listan över dem som ska bort), kartan och husen ska säga samma sak, och inget ska peka på något som inte finns. En gång i sekunden: sådant som har hängt sig för gott, som ett hus som väntar på en arbetare som inte är ute, en vara som blivit kvar i händerna, en hund som aldrig kommer hem. Sedan måltiden fick ta tid också: den som äter sitter vid ett bord som finns, på dörrens ruta, och vid bordet sitter aldrig fler än det har platser. Ett lass går mellan lagkamrater och är framme i tid. Rådgivaren ser samma matcher för alla spelare | 35 matcher på två timmar eller till en vinnare och 40 uppdrag, med slumpade kommandon i två av tre matcher |
| `LookingTests` | Samma match två gånger. I den ena anropas allt som är publikt på `GameState` med slumpade argument mellan tickarna, också med rutor utanför kartan. Kontrollsummorna ska vara lika i varje tick, och ingen fråga får kasta | En halv miljon frågor, 60 metoder, 35 minuter på två kartor |
| `ForeignCommandTests` | Samma match två gånger. I den ena skickar spelarna hela tiden order om varandras hus, grupper och mark. Kontrollsummorna ska vara lika i varje tick | 36 000 kommandon av minst 23 slag, sedan flerspelarläget också lass till den som inte är lagkamrat och `HumanReturns` för en gård som alltid har varit datorns |
| `BrokenSaveTests` | Förstör en till tre byte i en sparfil. Det som går att läsa får inte begära en större karta eller en längre match än en riktig, och uppspelningen får bara ge de tre fel som den som laddar väntar sig | 6 000 filer lästa, 1 500 spelade |
| `ScratchTests` (ny i andra omgången) | Det som står utanför `Hash()` för att det "räknas om i varje tick" ska verkligen räknas om innan någon läser det. Samma match två gånger, och i den ena fylls femton sådana fält med skräp efter varje tick: stridens kartor över vem som står var, platssökningens arbetsminne, gruppernas takt, räkningen av utrustning, och räkningen av dem som sitter vid och är på väg till varje bord. Kontrollsummorna ska vara lika i varje tick. Skiljer de sig prövas fälten ett i taget, så att felet har ett namn | Två matcher på 40 minuter med strid, stormning och ett hållet snår (provet letar upp dem själv: nu Grannarna 13 och Myrbacken 9), och i den långa varianten tre på 90 minuter. Sedan prestandaarbetet nollställs stridens kartor bara på rutorna där något står, så skräpet läggs där, och provet kräver att kartorna är tomma i övrigt |
| `FingerprintCoverageTests` (ny) | Varje tal, ja eller nej, text och lista i speldatans elva filer ändras, ett i taget. Datan ska då vägras eller få en annan `Fingerprint`. Samma sak för varje uppdrag och dess karta | 1 311 ställen i speldatan och 5 594 i de tio uppdragen |
| `SaveMidBattleTests` (ny) | Sparar i samma tick som snåret hålls, någon springer i en stormning och folk slåss, laddar, och spelar båda hundra tick till med samma kommandon. Kontrollsumman ska vara lika i varje tick, och den laddade ska gå att spara och ladda igen | Två matcher (Slätten och Grannarna, snabbstart, svår dator). Vilka matcher som hamnar i det läget ändras med balansen, så provet letar i en lista |

Den långa varianten:

```
HALLON_LANGKORNING=4 dotnet test sim.tests -c Release --filter "GoodsLedgerTests|InspectionTests|LookingTests|BrokenSaveTests|ScratchTests|SaveMidBattleTests"
```

## Funnet och rättat

Varje rad har ett test som föll före rättningen.

### Kärnan

| Fel | Hur det syntes | Rättning | Test |
|---|---|---|---|
| **En samlare som gav upp på väg hem lade varan i stugan utan att den räknades som tillverkad.** Stocken, höet, fisken eller skrotet fanns i förrådet men inte i `Produced`. Ett uppdrag som räknar det som görs (`GoalKind.Make`), datorns byggordning (`WhenProducedGood`) och dagbokens "hallon plockade" räknade för lite | Varuräkningen: "1 timmer ur intet", nio gånger i 15 långa matcher | `LieDown` räknar varan när stugan tar emot den (`sim/People/GameState.Mood.cs`) | `TheLogOfAWoodcutterWhoGivesUpOnTheWayHomeCountsAsMade` |
| **Det som låg på marken där ett hus ställdes ut blev liggande under huset.** Mitt under en ladugård, en loge eller en maskinhall är alla rutor runt om stängda, så ingen bärare och ingen katt kom åt det, och det låg kvar i listan för alltid | Inspektionen, i ett uppdrag med gäss och slumpade byggen | `AddBuilding` flyttar det till dörren (`MoveDroppedFromUnder`) | `WhatLiesWhereAHouseIsPlacedIsMovedToTheDoor` |
| **Sylten åts bara när pannkakorna var det sista man åt.** Beslutet säger att sylt räknas ihop med pannkakor. En kopp kaffe eller en abborre emellan gjorde att sylten blev stående, och anfallsbonusen med den | Läsning av `ArriveAtTable` | Det som har ätits vid bordet räknas, inte bara det senaste. Main rättade samma sak under tiden (`With` är en lista), och det är mains kod som står kvar | `JamGoesWithThePancakesAlsoAfterACupOfCoffee` |
| **Listan över personer som ska tas bort kunde ligga kvar till nästa tick.** Datorn rustar efter att listan har tömts, så den som gick upp i en katapult fanns kvar i ett tick till. Listan står inte i `Hash()`, så tillståndet mellan två tick var inte hela tillståndet | Inspektionen, minut 26 i en match på Hallonbacken | `Tick` tömmer listan sist (`sim/GameState.cs`) | `InspectionTests` |
| **En trasig sparfil kunde begära vad som helst när den laddades.** `Replay.Read` kontrollerade antalen men inte innehållet. Att ladda är att spela upp, så en fil med en karta på 6 944 rutor i bredd, en negativ höjd eller en match på 57 000 tick i stället för 450 lästes som hel. Uppspelningen kastade `IndexOutOfRangeException` och `ArgumentException` i stället för det som den som laddar väntar sig. Ett kommando med fel tick stoppade tyst alla kommandon efter det | 5 av 6 000 förstörda filer lästes som hela, och 29 av 1 500 gav oväntade fel | `Read` vägrar en karta utanför 1–128 rutor, platser utanför kartan, okänd terräng, okänt läger och okänd svårighet, kommandon och kontrollsummor i fel ordning och ett slut som inte stämmer med dem. `Play` gör om en uppsättning som inte går att starta till `ReplayMismatchException` | `BrokenSaveTests` |
| **Avvikelsesökningen spelade aldrig upp två repriser av ett uppdrag**, och sade att speldatan var en annan: den jämförde med speldatans kontrollsumma, och ett uppdrags repris har uppdragets. En vanlig start och en snabbstart räknades som samma match | Läsning av `ReplayComparison` | `Fits` i stället, och uppdraget och starten jämförs | `ReplayComparisonEdgeTests` |
| **`WouldShutIn`, `CrowdingAt` och `TrafficAt` kastade för en ruta utanför kartan**, eller svarade för en annan ruta. Gränssnittet frågar bara `WouldShutIn` där huset får stå, så det har inte hänt | `LookingTests` | Frågorna svarar för rutor utanför kartan | `LookingTests` |
| **Grus som ingen kunde bära stoppade de andra leveranserna.** Fanns det ingen ledig bärare som nådde stenen svarade `MatchGravel` att bärarna var slut, fast en stod ledig på andra sidan vattnet. Då fick inget hus med vanlig tur något den omgången, så länge gruset väntade. Det är samma fel som `kod.md` rättade på de andra ställena | Läsning av `MatchGravel` | Frågar `HasIdleCarrier`, som de andra | `GravelNobodyCanCarryDoesNotStopTheOtherDeliveries` |
| **Två tal i speldatan som kärnan inte tålde.** En arbetsbonus över hundra procent gav en division med noll i varje hus med en arbetare som druckit svagdricka. Ett hus med byggtiden noll blev aldrig klart | Läsning av `Building.UpdateProduction` och `AddWork` | `GameData` vägrar dem | `GameDataEdgeTests` |

Efter den första omgången var `Replay.RulesVersion` 21.

**Andra omgången**, efter sammanslagningen med regelversion 22:

| Fel | Hur det syntes | Rättning | Test |
|---|---|---|---|
| **Räkningen av gårdens utrustning lästes innan den räknades om.** `_gear` står inte i `Hash()`, med skälet att det räknas om i början av produktionen i varje tick. Men bärare som fyller på vid hämtningen (`ArriveAtPickup`) och arbetare som väljer vad de ska ut och göra (`WorkOutdoors`) frågar före produktionen, och fick då förra tickets räkning. Tillståndet mellan två tick var alltså mer än det som står i kontrollsumman. Med repriser som spelas från början märks det inte, och ögonblicksbilden som kom senare sparar räkningen med resten, men den som räknar fram tillståndet på nytt hade gått isär | `ScratchTests`: skilde sig vid tick 17 317 på Grannarna, och ensamt för `_gear` vid tick 16 662. Stridens tolv nya fält höll | `Tick` räknar utrustningen först, före folket (`sim/GameState.cs`). Produktionen räknar som förut | `ScratchTests` |
| **Noll sekunder för att ta ett hus gav en division med noll.** Höns som står vid en dörr räknas i jämna tider av `CaptureTicks` (`sim/Military/GameState.Defence.cs` 389) | Läsning av var speldatans tal används som nämnare | `GameData` vägrar `capture_seconds` under 1 | `AHouseThatIsTakenInNoTimeIsRefused` |
| **Ett pris på noll eller mindre gav varor ur intet.** Priset i lanthandeln och betalningen i Lillstugan dras från inlagret utan att ha kontrollerats, till skillnad från recepten. Noll var gratis, och ett negativt pris lade dit varor | Läsning av `GameData.Parse` | `GameData` vägrar priser under 1, och ett byte som inte tar tid | `APriceOfNothingIsRefused` |
| **En bärare med farten 1 eller 2, och en soldat utan fart, kom aldrig ur fläcken.** Farten räknas om i heltal och blev noll, och den som har farten noll tar aldrig ett steg | Läsning | `GameData` vägrar en fart som blir noll, utom för det som sitter i ett hus | `SomeoneWhoWouldNeverMoveIsRefused` |
| **Ammunition som ger noll skott tömde logen.** `TopUpShots` tar varor tills skotten räcker, och med noll skott per vara tog den alla | Läsning av `TopUpShots` | `GameData` vägrar det | `AmmunitionWithoutShotsIsRefused` |
| **En soldat gick ut i sjön och blev stående där.** `SplitGroup` lägger den nya halvans samlingsplats bredvid och frågar bara om rutan ligger på kartan. Den vars plats i ledet ligger mer än två rutor ut i vattnet får samlingsplatsen i stället (`SlotFor`), och vägsökningen tog emot vilket mål som helst som låg intill en öppen ruta, för att husens rutor ska gå att gå till. Samma sak gällde ett fordon och en myr | Inspektionen, lång variant: "gasskvadronen 143 står på Water", minut 59 på Myrbacken | `Pathfinder` vägrar ett mål som terrängen stänger. Ett hus eller en mur är ett mål som förut. Roten i `SplitGroup` står under `sim/Military` nedan | `NobodyWalksIntoTheLake`, `AWayNeverEndsWhereNobodyCanStand` |
| **En bärare blev inmurad för gott.** Datorn stängde gluggen mellan boden och logen med en gärdsgård, och en av rutorna var den där bäraren stod. De fyra raka grannrutorna var stängda, och snett går ingen mellan två stängda hörn, så han stod i muren med en gås i famnen resten av matchen | Vakthunden, lång variant: "Carrier 77 har stått still i fem minuter med ToDropoff", minut 42 på Grannarna | Den som står på en ruta där ett hus eller en mur har ställts ut får gå ut snett till öppen mark (`Pathfinder`). Är alla åtta rutorna stängda står hen kvar | `SomeoneAWallIsBuiltOnGetsOut`, `TheWayOutOfAClosedTileMayBeDiagonal` |
| **Rådgivaren: "om inget minuter är det avgjort".** När grannen har hållit snåret tiden ut men saknar sylten finns inga minuter kvar att räkna, och inget är avgjort | Läsning av `Advisor.cs` | Varningen gäller bara medan det finns tid kvar. Att sylten saknas säger `ThicketWatch` | `TheAdvisorDoesNotCountMinutesThatAreGone` |
| **Två grannar som slogs med varandra tystade varningen om att vårt folk svälter**, och att någon gav upp, så länge de höll på och en minut till. Rådgivaren frågade om någon fiende slogs, inte om någon slogs med oss. Syns bara med tre eller fyra gårdar | Läsning | Bara strider där vi är med räknas | `OtherPeoplesFightsDoNotHideOurHunger` |
| **Den som gav upp räknades två gånger bland de inkallade**: som den soldat hen rustades till (`Equipped` minskar aldrig) och som den rekryt hen blev igen. Rådet "Fem räfsor till" var följt efter första anfallet och sades aldrig | Läsning av `Lesson.CalledUp` | De som är soldater och rekryter nu räknas, utom dem som stod där när uppdraget började | `ASoldierWhoGaveUpIsNotCountedTwice` |
| **Gubben räknades som svältande.** Han äter aldrig, men efter en strid kan han ha nästan inget humör, och det står kvar. Gränsen var dessutom samma tal för en gås med 40 i fullt humör som för en dräng med 100 | Läsning | Gubben och djuren räknas inte, och gränserna är andelar av fullt humör som i kärnan | `TheOldManIsNotHungry` |
| **"Vi har inget kaffe kvar och det är lördag" i uppdrag utan lanthandel**, till exempel Midsommar i minut 43 | Läsning | Sägs inte där lanthandeln är låst eller stängd av uppdraget | `NoSaturdayCoffeeWhereThereIsNoShop` |
| **En sparfil med en förstörd bild kunde inte laddas alls.** Ögonblicksbildens längd står i filen, och läsaren bad om så mycket minne som den sade. Med en längd nära två miljarder kom felet "minnet räcker inte", som är det enda `SaveFile.Read` inte fångar, i stället för att matchen spelades upp ur reprisen | Ett prov som skriver en för stor längd i bildens huvud (`game/Net/SaveFile.cs`) | En längd som inte ryms i filen är en trasig bild, och då gäller reprisen | `ASnapshotLongerThanTheFileIsNotAskedFor` |
| **En gäst i ett nätspel litade på värdens stegnummer.** En lista eller en historia för steg en halv miljard fick `Lockstep` att fylla på listan över steg ända dit, och minnet tog slut. Värden hade en gräns för det gästerna skickar, men inte tvärtom | Läsning av `Lockstep.Slot` och `ClientSession` | Inget steg efter två dygn i ett sträck tas emot (`Lockstep.LastStep`), varken i `AddBatch` eller när meddelandet läses | `LockstepEdgeTests` |
| **Rådgivaren räknade delad utrustning två gånger.** Högaffelgardet och fläskkavalleriet delar på den stickade mössan. Med en mössa och resten till båda sade han "utrustning till två" | Läsning av `Advisor.cs` | Det som har räknats till en enhet finns inte kvar till nästa | `GearThatTwoUnitsShareIsCountedOnce` |
| **Avvikelsesökningen såg inte snåret.** Två repriser där bara den ena räknar hallonsnåret, eller där det ligger på olika platser, sågs som samma match, och sökningen pekade då på första ticket där en soldat gick dit | Läsning av `ReplayComparison` efter sammanslagningen | Snåret hör till kartan, och segervägen jämförs | `AMatchWithoutTheThicketIsAnotherMatch` |
| **En sparfil kunde lägga snåret utanför kartan.** Mains nya fält i filen lästes utan de kontroller som resten av kartan har. Inget kastade av det, men filen lästes som hel | Sammanslagningen av `Replay.Read` | Snåret läses som de andra platserna | `ASaveWithTheThicketOutsideTheMapIsRefused` |

### Efter sammanslagningen med balansen

Main vid `be7242d`. Vakterna gick över måltiden, klockan och bärarnas stig, och det här kom fram:

| Fel | Hur det hittades | Rättning | Test |
|---|---|---|---|
| **Sixten tog en sak till och den första var borta.** Den som skickade katten vidare till grannens hus medan han bar hem något fick honom att stjäla igen, och det han redan bar skrevs över: en potatis, en pannkaka. Från marken tog han bara något när han inte bar, men husen frågade inte. Felet är lika gammalt som katten, men syntes först nu, i två av tjugo långa matcher med slumpade kommandon | Varuräkningen, lång variant: "grannarna 5: tick 11959: 1 potatis försvann", "hallonbacken 9: tick 34798: 1 pannkakor försvann" | Han bär en sak i taget: med något i munnen sitter han av tiden och går hem (`sim/Scouts/GameState.Scouts.cs`, `Work`) | `TheCatCarriesOneThingAtATime` |
| **Rådgivaren varnade den som var ute.** Hörnet frågade själv om spelaren var utslagen, men ljudets egen rådgivare (`game/Audio/MatchListener.cs`) gjorde det inte och plingade för varningar som ingen sade. Stod som funnet och inte rättat | Läsning i den andra omgången | `Advisor.Update` svarar inget för en gård som är ute, så alla som lyssnar får samma svar | `TheAdvisorSaysNothingToSomeoneWhoIsOut` |

Tre vakter fick läras om, utan att något var fel i spelet:

- **Varuräkningen** såg två abborrar försvinna på Skogstjärnen. En bärare ställde in dem i ett hus i samma tick som huset togs: bärarna går före striden i ticket, och det som står i huset tas med resten. Räkningen godtog bara det som stod i huset före ticket. Nu godtas också det som bars in i samma tick.
- **`ScratchTests` och provet som laddar ögonblicksbilden gång på gång** spelade Myrbacken 11, som efter den nya balansen slåss i precis 1 000 tick på 40 minuter. De spelade sedan Skogstjärnen 9 (7 500 tick med strid), tills flerspelarläget ändrade de slumpade kommandona: nu letar proven själva, se nedan.
- **Sylttestet från den första omgången** väntade två tick på tre portioner. En portion tar nu 15 sekunder, så det väntar ut dem. Regeln det prövar, att sylten hör till pannkakorna hela måltiden, finns kvar i mains nya måltid (`Person.Plate`).

### Efter sammanslagningen med flerspelarläget

Main vid `62ad80d`: lag (`sim/GameState.Teams.cs`), lass mellan lagkamrater, kommandona `SendGoods` och `HumanReturns`, format 7 av reprisfilen och ett nytt nätprotokoll där ett steg är ett tick.

| Fel | Hur det hittades | Rättning | Test |
|---|---|---|---|
| **`HumanReturns` stängde av en dator som alltid hade varit dator.** Kommandot ger en människa gården tillbaka av datorn som tog över den. Kärnan frågade inte om gården någonsin hade varit en människas, så vem som helst som fick in kommandot i ett tick gjorde en datorspelare till en gård som ingen skötte. Nätet vägrar kommandot från en gäst (`HostSession`), och `Lockstep` frågar `StartedAsHuman`, men kärnan gjorde det inte | De slumpade kommandona i vakterna: datorerna slutade spela mitt i matcherna, och proven som kräver strid föll | Spelaren minns om den var människa när matchen började (`Player.StartedAsHuman`), och bara då tas gården tillbaka (`TakeBackFromComputer`) | `TheComputerThatAlwaysPlayedKeepsItsFarm`, och `ForeignCommandTests` skickar nu kommandot |
| **Snårets bevakare sade att lagkamraten höll snåret när vi själva gjorde det.** `ThicketWatch` räknar ett lag som en, "vi själva om det är vårt". Men det gällde bara när hållaren var en annan i laget: höll vi det själva, och hade en lagkamrat med lägre nummer, blev rapporten "gård 0 håller snåret", och inte vårt | Läsning av det flerspelarläget ändrade i `sim/Advice` | Vårt eget och en lagkamrats är båda vårt | `TheThicketWeHoldOurselvesIsOursAlsoInATeam` |
| **`AreEnemies` och `AreTeammates` kastade för en spelare som inte finns** när det fanns lag, och svarade olika utan lag beroende på vilken av de två som inte fanns | `LookingTests` | Den som inte finns är ingens lagkamrat. `JarsMade` slutade kasta på köpet | `NobodyIsOnTheSideOfSomeoneWhoIsNotThere` |

Det som sammanslagningen krävde, och det som fick läras om:

- **Nätets gräns för stegnummer.** Flerspelarläget läser stegnummer med en egen gräns, en halv miljard, alltså just talet som i den andra omgången fick listan över steg att växa tills minnet tog slut. `Lockstep.LastStep` (två dygn i ett sträck) gäller nu i `AddBatch` och i alla meddelanden som bär ett stegnummer. Ett steg är ett tick i det nya protokollet, så gränsen räknas i tick.
- **Nätreprisens filnamn.** Min rättning gav filen spelarens nummer, för två fönster på samma dator. Flerspelarläget skriver i stället en fil per match i `user://repriser`, så rättningen och dess prov är borttagna. Det som är kvar av felet står under "Funnet och inte rättat".
- **Varuräkningen** räknar lassen som är på väg (`GameState.Parcels`): de är borta ur förrådet på en gång och framme efter en halv minut. Ett lass som kommer fram när varken mottagaren eller avsändaren har ett förråd kvar har ingenstans att ta vägen, och det godtas.
- **Inspektören** ser efter att ett lass går mellan lagkamrater, har rimligt innehåll och är framme i tid.
- **Lagmatcher i vakterna.** `NothingAppearsOrVanishesBetweenTeammates` och `TheStateHoldsTogetherWithTeams` spelar två lag på Hallonbacken och Grannarna, där varje gård skickar ett lass i minuten och en spelare trycker på allt. De slumpade kommandona ger `SendGoods` och `HumanReturns` riktiga argument.
- **`ScratchTests` och provet som laddar ögonblicksbilden** letar själva upp två matcher med strid (`LongMatchTests.MatchesWithFighting`) i stället för att ha dem inskrivna. De byttes två gånger samma dag, när balansen och kommandona ändrades.

`Replay.RulesVersion` är 24, ett steg över main. Brödgårdens repris är inspelad igen. De två `GoldenHash` är oförändrade: rättningarna rör inget i de matcherna. Balansen är inte ändrad, se Kontrollerna.

### Gränssnittet

Funnet vid genomläsning av hela `game/Ui` och `game/Scenes` i den första omgången. I den andra omgången installerades Godot 4.4.1, och de fyra första är provspelade med `tools/spela.py` efter sammanslagningen: med Major vald och sedan en grupp gick högerklicket till gruppen ("Går dit den blev skickad"); sågen visade "Riva? Klicka igen", och efter Escape visade den "Utlagret är fullt" och stod kvar efter två klick till; med grusverktyget valt och sedan förrådsfliken gav ett klick på stigen inget grus, och likadant med fällan. Fällan är grön i skogen, och det är rätt: kärnan tar emot den där. De tre sista är inte provspelade.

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

**Andra omgången**, efter Gårdsboken, autosparandet och snåret:

| Fel | Rättning | Prövat |
|---|---|---|
| **Under avgörandet stod panelen och minikartan kvar.** Berättaren flyttades till lagret över kartan när Gårdsboken kom, och `Decide` gömde bara det som låg bredvid honom där. Var Gårdsboken uppe när matchen avgjordes syntes avgörandets rad inte alls | `Decide` gömmer båda leden och tar fram lagret (`Hud.cs`). Main rättade det första under tiden, på samma sätt, och det är mains rad som står kvar; min del är att lagret tas fram när Gårdsboken är uppe | Bilderna `bilder/avgorandet_fore.jpg` och `bilder/avgorandet_efter.jpg`, och slutscenen kommer fram som förut |
| **Matchens minne slutade lyssna mitt i ett uppdrag.** Det slutar när kärnan har en vinnare, och det får den när grannens förråd är tagna, fast uppdraget går vidare till sina mål. Striderna och husen som togs efteråt kom aldrig med i tidningen | I ett uppdrag slutar minnet när uppdraget gör det (`MatchMemory.cs`) | `TheMemoryKeepsListeningInAMissionAfterTheNeighbourHasFallen` |
| **"Spelet stängdes oväntat" efter en match som lämnades som den ska.** Menyn läser märket `pagar.txt` när den skapas, och det var före gårdens `_ExitTree`, där märket togs bort. Låg det kvar från en krasch, och man sedan spelade mindre än fem minuter och gick till huvudmenyn, stod den röda raden där en gång till | Märket tas bort innan menyn visas (`Gard.LeaveNoMark`) | Provspelat med ett gammalt märke i sparmappen: `bilder/market_fore.jpg` och `bilder/market_efter.jpg` |
| **Två fönster på samma dator skrev samma nätrepris.** Filen hette bara efter klockan, så båda skrev `repris_{tid}.hkr` i samma sekund, och var och en städade bort den andras | Spelarens nummer står i filnamnet (`AutoSaves`, `Gard.StartAutoSaves`) | `Two_windows_on_the_same_computer_keep_their_own_replays` |
| **Fällverktyget avslöjade grannens dolda fällor.** Den första omgångens rättning gjorde rutan röd där en fälla redan låg, också grannens | Bara egna fällor räknas (`MapTools.CanTrap`) | Byggt, inte provspelat |
| **"Vilar i en sekund till"** på stormknappen när en annan vald grupp aldrig hade stormat | Bara de grupper som vilar räknas (`ArmyPage.cs`) | Byggt, inte provspelat |

### Nätet

Ett fel hittades, det om stegnumren. `Lockstep.cs`, `NetSession.cs`, `HostSession.cs`, `ClientSession.cs` och `Messages.cs` är lästa i sin helhet i den andra omgången (den första omgångens anteckningar om nätet gick förlorade). Det som kontrollerades:

- **Kommandon i en annans namn kommer inte in.** `NetCodec.ReadCommands` vägrar ett kommando vars spelare eller tick inte är stegets, och värden vägrar en lista eller en kontrollsumma som sägs komma från en annan plats än avsändarens (`HostSession.OnMessage`).
- **Steg långt fram:** värden tar inte emot en lista mer än 64 steg fram. En gäst litade däremot på värden: det är rättat, se andra omgångens tabell.
- **Uppsättningen** skickas som en tom reprisfil, så snåret och segervägen följer med till alla, och till den som blir ny värd (`HostSession` skapar den ur `Replay.Setup`).
- **Ordningen** i ett tick är spelarnas nummer, inte den ordning listorna kom i.

## Inget fel hittades

- **Kontrollsumman täcker hela tillståndet.** Av 273 fält ändrar alla `Hash()` utom 49 som räknas ut ur resten, är arbetsminne eller aldrig ändras, och de står i `HashCoverageTests.NotState` med skälet. Tre av dem (`_smoke`, `_doors`, `_targets`) räknar `Inspector` efter i varje tick, och femton fylls med skräp av `ScratchTests`. Prestandaarbetets mellanlager (husen per ägare, stegkostnaden per ruta, listorna över rutor att nollställa) står också i listan med sina skäl. Det som kom med snåret, stormningen, närstriden och spejarna står i summan: riktning, motståndare, språng och andfåddhet på soldaten, gruppens vila, snårets klocka och burkarna, kattens byte. `GameState.Thicket` (platsen runt snåret) står inte där: den följer av kartan, ändras inte under matchen och står i reprisfilen.
- **Stridens arbetsminne bär inget mellan två tick.** `_soldierAt`, `_soldiersOn`, `_soldierOwner`, `_claimed`, `_standing`, `_cost`, `_cameFrom`, `_done`, `_byCost`, `Person.Pursuers`, `Group.InBattle` och `Group.Pace` räknas alla om innan de läses (`ScratchTests`). Detsamma gäller bordets räkning (`_guests`, `_atTable`), som kom med måltiden: den nollställs bara vid bordens dörrar, och provet kräver att den är tom i övrigt.
- **Spara och ladda mitt i en strid ger samma match**, också när snåret hålls och en grupp stormar (`SaveMidBattleTests`), både när reprisen spelas upp och när ögonblicksbilden läses. Bilden skriver av alla fält utom dem som är märkta `[NotSaved]`, så arbetsminnet följer med, och det som inte sparas räknas fram igen: matchen ur bilden gick likadant i hundra tick. En match som byts mot sin egen bild var femtonde sekund, 160 gånger på var och en av två kartor med strid i tusentals tick (och 279, 178 och 360 gånger i den långa varianten), är samma match i varje tick.
- **Måltiden som tar tid.** Den som äter vid ett bord som tas eller rivs reser sig: rivningen släpper både den som är på väg och den som sitter, och ett taget bord är tomt, så nästa portion finns inte. Fler än bordets sex platser sitter aldrig (inspektören räknar i varje tick), den som väntar på en plats blir hungrigare och kan ge upp, som det är tänkt, och humöret står still medan man äter. Det hen har ätit (`Person.Plate`) står i kontrollsumman och i ögonblicksbilden. Tallriken är en bit per sorts mat i ett heltal och rymmer 32 sorter; i dag finns åtta.
- **Klockan.** `ClockStart` står i kontrollsumman, följer av uppsättningen när en repris spelas upp och står i ögonblicksbilden. Ingen i `sim/`, `game/` eller `sim.cli/` frågar längre klockan med tickräknaren där veckodagen eller timmen avgör. Uppdragens `weekday` och `hour` ändrar uppdragets kontrollsumma (`FingerprintCoverageTests`), och en veckodag som inte finns vägras.
- **Bärarnas stig i vägsökningen.** Kostnaden för att gena räknas bara i letandet och gör aldrig en ruta billigare än den billigaste, så sökningen hittar fortfarande den bästa vägen. Den som tränger sig ut snett ur en mur gör det med samma kostnader.
- **Speldatans kontrollsumma täcker hela speldatan.** Inget tal i de elva filerna går att ändra utan att `Fingerprint` ändras eller datan vägras. Uppdragens summa räknas ur filen själv, utom texterna, och ingen vara, enhet eller byggnad heter som ett av de undantagna orden. Det som är avstängt i datan (`"off": true`) och enheternas utseende per läger (`camps`) läses aldrig av reglerna.
- **Att titta ändrar ingenting.** Ingen av de 71 publika frågorna på `GameState` lämnar spår efter sig, inte heller de nya om snåret, stormningen och spejarna. Två datorer i ett nätspel kan alltså ha olika paneler öppna. Två frågor kastar för en spelare som inte finns, se `sim/Military` nedan.
- **Order om grannens saker gör ingenting.** Varje kommando kontrollerar ägaren, också `StormGroup` och `OrderUnits`. `SendScout` får peka på grannens hus, och ska det. Kommandon med orimliga tal (`int.MinValue`, rutor utanför kartan) ges av `RandomCommands` i de långa matcherna, för alla slag av kommandon.
- **Inget kommer ur intet.** Varuräkningen stämmer i varje tick av de långa matcherna och uppdragen, också efter sammanslagningen: sylten och saften, det Sixten tar ur ett hus och bär hem eller tappar, det en skrämd bärare tappar och en annan plockar upp. Det som försvinner har en av orsakerna i tabellen nedan.
- **Inget hängde sig** i de 35 långa matcherna och 40 uppdragen: inget hus väntade på en arbetare som inte var ute, ingen stod med en vara i händerna utan att vara på väg med den, ingen hund blev borta, ingen planerad stig glömdes, och ingen stod instängd i ett hus.
- **Ordning som beror på `Dictionary` eller `HashSet`:** inga sådana i `sim/`. `net/` har en enda `Dictionary` (`ClientSession._addresses`), som bara slås upp med nyckel.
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

I den andra omgången, efter snåret och spejarna (20 matcher till en vinnare, hälften med slumpade kommandon): 4 016 varor i hus som togs, 3 720 ammunition, bensin och hundmat, 3 789 i betalning och 1 728 verktyg i Lillstugan, 360 i hus som revs, 279 hos den som gav upp med stugan full eller tagen, 45 som suggan åt, 31 på gamla brickor och 4 stenar. Matcherna är kortare nu, eftersom de flesta avgörs vid snåret efter en dryg timme. Inget kom ur intet, och inget försvann utan en av orsakerna.

## Funnet och inte rättat

| Var | Vad | Varför inte |
|---|---|---|
| `game/Ui/ReplayFiles.cs` 20 (`Fresh`), `game/Scenes/Gard.cs` 89 | Nätreprisens fil heter efter klockan på sekunden. Två fönster på samma dator som börjar samma match samma sekund skriver till samma fil. Innehållet är samma match, så inget går förlorat, men den ena kan få "Kunde inte spara av sig självt" när båda skriver samtidigt | Flerspelarlägets nya filer, och det drabbar bara den som provar med två fönster. Lägg processens nummer i namnet |
| `sim/Replay/Replay.cs` (`Read`) | En reprisfil med färre namn än spelare, men fler än noll, läses som hel. Listan över repriser slår då i `Names[i]` och visar filen som trasig, så inget kraschar | Vägra ett annat antal namn än noll eller alla |
| `sim/People/GameState.Mood.cs` (`LieDown`) | Den som ger upp bär varan hem, men är stugan full eller tagen är varan borta: 453 varor i 20 långa matcher. En bärare som inte blir av med sin vara ställer den annars ovanpå (`PutOnTop`) | Det står så i koden med flit ("utan plats i stugan är varan borta"). Arons beslut |
| `sim/Buildings/GameState.Demolish.cs` (`RemovePath`) | Sten som redan ligger framme försvinner när grusbeställningen tas tillbaka | Samma regel som för ett bygge som rivs: inget material kommer tillbaka |
| `sim/People/GameState.People.cs` (`PlanPath`) | En planerad stig gör rutan till spelarens för gott, också när stigen tas bort, och det finns ingen gräns för hur många som planeras. Den som planerar stigar över all mark som ingen äger hindrar grannen från att bygga där, gratis. Tusentals planerade rutor kostar också tid i varje tick för varje ledig hantlangare | En regel, inte ett fel i koden. Förebilden har ingen ägd mark |
| `sim/Buildings/Building.cs` (`SelectRecipe`) | Det som ligger i inlagret när spelaren byter recept blir kvar där tills huset rivs | Som i förebilden |
| `sim/People` | Den som står ledig där ett hus ställs ut står kvar mitt i huset tills hen får något att göra. Hen kommer ut, men det ser fel ut | Utseende. En ledig kunde gå till dörren |
| `sim/Buildings/Building.cs`, `sim/Map/GameMap.cs` | `PutInput`, `TakeOutput`, `SetTerrain`, `SetOwner` och ett tjugotal till är publika. "Bara `GameState.Tick` ändrar spelet" hålls av att ingen i `game/` anropar dem (utom `Uppvisning`, med flit) | Att göra dem interna rör hundratals rader i testerna |
| `sim.cli/` | Fel argument ger en stackutskrift: `dator abc`, `dator -3`, `uppdrag finnsinte`, en karta som inte finns. `startplatser grannarna 0` skriver "±Infinity procentenheter" | Ett verktyg för oss själva, och en annan session ändrar i filerna |
| `game/Ui/StockPage.cs` 23 | I ett uppdrag byggs förrådsfliken inte om när en vara som uppdraget inte gör kommer in ändå, till exempel det Sixten bär hem. Den syns i stugans egen sida men inte i fliken | Misstänkt, inte prövat |
| `game/Scenes/Gard.cs` 131, `Regi.cs` 60 och 177, `game/Ui/EndScene.cs` 98 | Kastar med provargument: `--grupp=0` utan grupper, `--klicka=` med ett semikolon sist, `--slut` med en ensam gård | Går inte att nå i vanligt spel |
| `sim/Campaign/MissionPlan.cs` 179 (`AfterBreak`) | Delar med tiden mellan kafferasterna innan den frågar om det finns någon rast. Med `coffee_break_minutes` noll, som betyder ingen rast, kastar spelplanen | Bara spelplanerna, och bara med speldata som ingen har. `sim/Campaign` hörde inte till uppdraget |
| `game/Net/LocalMatch.cs` 150–156 (`Load`), `game/Ui/AdvisorCorner.cs` 98–101 | En laddad match spelar upp rådgivaren utan stridsrapporternas avbrott (`Interrupt`), så han kan ha "sagt" en varning sin andra och sista gång under uppspelningen, utan att spelaren hörde den. Pratet följer också inställningen vid laddningen, inte den som gällde då | Kräver att avbrotten spelas in eller räknas fram vid uppspelningen. Inte prövat |
| `game/Audio/MatchListener.cs` 66–67 och 91 | Ljudet har en egen rådgivare utan råd. Efter en laddning plingar den för lägen som hörnets rådgivare redan har sagt. Att den plingade för en utslagen spelare är rättat i `Advisor`, se ovan | Ljudet hörde inte till uppdraget. Inte prövat |
| `game/Scenes/Gard.cs` (`SaveOnLeaving`), `game/Ui/AutoSaves.cs` (`WasInterrupted`) | Misslyckas sparandet vid Till huvudmenyn lämnas märket kvar med flit, men det bär det egna programmets nummer, så menyn tror att någon spelar i ett annat fönster. Fortsätt visar då ett äldre spar tills spelet startas om | Kräver att gården säger till menyn. Läst, inte prövat |
| `game/Ui/AutoSaves.cs` 117–128 | Har den döda processens nummer gått till en process som inte går att öppna kan `HasExited` kasta på Windows, och då uteblir erbjudandet att fortsätta. Misstänkt, inte prövat | Går inte att pröva här |
| `game/Scenes/Spel.cs` 55–59 | `Regi.Active` sätts efter att den första scenen har kört `_Ready`, så `tools/spela.py` sparar av sig självt och lämnar ett märke i sin användarmapp | Drabbar bara verktygen |
| `sim/GameState.cs` 85 | Folket som finns från start börjar två humör lägre än den före. Med fler än femtio från start hamnar de sista på noll eller under och ger upp genast | Ingen gård börjar med fler än 26 |
| `sim/Economy/GameState.Gravel.cs` (`GravelRoom`, `MatchGravel`) | Sten som är på väg till en grusväg räknas hos den som äger huset stenen hämtades i. Tas huset medan bäraren går räknas stenen hos fel gård tills den är framme, och den som bär får bära en sten för mycket | Misstänkt, inte prövat. Det som blir över bärs till ett förråd |

## Det som syntes i `sim/Military` och `sim/Ai`

Inte rört. Fil och rad gäller main vid `2c7f99a`.

| Var | Vad | Förslag |
|---|---|---|
| `sim/Military/GameState.Combat.cs` 179 (`SoldierGivesUp`), `GameState.Military.cs` 104 (`MakeSoldier`) | **En kaffedräng som ger upp behåller brickan som rekryt.** Rustas han om till något annat står kaffet och maten kvar hos en soldat som aldrig serverar, och går han upp i en katapult som andra man är de borta. Rustas han till kaffedräng igen har han den gamla brickan. I 20 långa matcher blev 855 koppar och portioner stående så. Datorn räknar dem som sitt kaffe (`sim/Ai/GameState.Computer.cs` 833 räknar brickan hos alla, inte bara hos kaffedrängar) | Töm brickan i `SoldierGivesUp`: lägg den på marken med `Drop`, så hämtar en bärare den |
| `sim/Military/GameState.Military.cs` 65 och 147, 683, `GameState.Defence.cs` 162 och 173 | Ammunition, bensin och hundens mat tas ur lagret utan att räknas någonstans. Allt annat som går åt står i `Player.Eaten` eller följer av `Equipped` och recepten. Varuräkningen kan därför bara kontrollera att de varorna inte kommer till, inte att de går åt rätt | Räkna dem, till exempel i `Eaten` |
| `sim/Military/GameState.Defence.cs` 272 (`ArmTrap`) | Fällan gillras fast hantlangaren inte står på rutan. Blir vägen stängd medan hen går stannar hen där hen är, och fällan är gillrad ändå | `if (p.Tile != p.TargetTile)` gå dit igen eller ge upp, som `LayGravel` |
| `sim/Ai/GameState.Computer.cs` 35 (`Computer`) | Kastar för ett negativt spelarnummer. Alla andra frågor med ett nummer svarar null | `player >= 0 &&` |
| `sim/Military/GameState.Combat.cs` 77 och `sim/GameState.cs` (`Tick`) | Ordningen i ett tick är strid, sedan datorn. Det datorn tar bort blev därför liggande till nästa tick. Rättat i `Tick`, se ovan, men den som flyttar om i `ResolveCombat` bör veta om det | |

Sett i den andra omgången. Raderna gäller main vid `be7242d`:

| Var | Vad | Förslag |
|---|---|---|
| `sim/Military/GameState.Military.cs` 300–301 (`SplitGroup`), 475 (`SlotFor`) | **Roten till soldaten i sjön.** Den nya halvans samlingsplats läggs `Columns + 1` rutor åt sidan och kontrolleras bara mot kartans kant, så den kan hamna i vatten, i en myr för den som kör, eller mitt i ett hus. `SlotFor` lämnar till sist tillbaka samlingsplatsen utan att fråga om någon kan stå där. `AimAtTarget` (400) sätter den på samma sätt till mitten av en fiendegrupp, som kan vara en sjö | Välj närmaste ruta där gruppen kan stå, som `PlaceToStop` gör för `MoveGroup`. Vägsökningen vägrar numera målet, så ingen går dit, men halvan blir stående där den är |
| `sim/Ai` (var gärdsgårdar ställs ut) | **Roten till den inmurade bäraren.** Datorn stänger en glugg mellan två hus med gärdsgård utan att se efter om någon står där. Den som stod där kommer numera ut snett, men bara om någon av de fyra sneda rutorna är öppen | Fråga `WouldShutIn` före muren, som gränssnittet gör |
| `sim/Military/GameState.Thicket.cs` 48 och 64 (`JarsMade`, `ThicketTicksLeft`) | Kastar för ett spelarnummer som inte finns. Alla andra publika frågor svarar noll eller null. Gränssnittet frågar bara för spelare som finns, så det har inte hänt. `LookingTests` har dem i en lista över det som är lämnat vidare | `player >= 0 && player < _players.Count` |
| `sim/Military/GameState.Thicket.cs` 73 (`UpdateThicket`) | Frågar inte om gården som håller snåret är ute (`Defeated`). En gård vars förråd är tagna lever vidare, och logen rustar det som är beställt. Står en sådan soldat vid snåret går klockan, och har gården kokat sina burkar vinner den som redan har förlorat. Misstänkt, inte prövat | Hoppa över soldater vars gård är `Defeated` |
| `sim/Military/GameState.Melee.cs` 69–75 och 86 (`Enter`, `NoteStep`) | `_soldierOwner` sätts bara av den första på rutan. Står två från olika gårdar på samma ruta (en ny soldat kommer ut genom logens dörr där en fiende står) och den första går, står den andras ruta kvar som den förstas till nästa tick. Misstänkt, inte prövat | Sätt ägaren också när den som stod först går |

Efter sammanslagningen med flerspelarläget är lagens regler i `sim/Military` (delad seger i `CheckVictory`, snårets klocka för ett lag, vem som slåss med vem) inte lästa. De går genom vakterna i två lagmatcher. `ThicketTicksLeft` (`GameState.Thicket.cs` 64) kastar fortfarande för en spelare som inte finns.

Efter sammanslagningen med balansen lästes av `sim/Military` bara det som rör måltiden: den som blir slagen reser sig från bordet (`GameState.Combat.cs` 161), och ett hus som tas töms (`TakeBuilding`, `Defence.cs` 395). Inget att anmärka där. Datorns larm (`sim/Ai/GameState.ComputerAlarm.cs`) och de andra ändringarna i `sim/Ai` är inte lästa.

Det som stod under "I de upptagna mapparna" i `kod.md` är inte prövat igen här. Raderna i den första tabellen är inte heller prövade mot dagens main.

## Det jag inte hann

Vad som verkligen lästes i den andra omgången, så att nästa som letar vet var det är tunt:

- **Lästa i sin helhet:** `sim/GameState.cs`, `sim/Economy` (leveranserna, gruset, det som ligger på marken, handarbetet), `sim/Buildings/Building.cs`, rivningen, räkningen av utrustning och instängningen, `sim/People` (folket, humöret och arbetet ute), `sim/Scouts`, `sim/Humor`, `sim/Data/GameData.cs`, `sim/Map/MapDef.cs` och det i `Pathfinder.cs` som rör målet och vägen ut, `sim/Commands`, `sim/Replay/Replay.cs`, `net/` utom `MemoryNetwork.cs`, `sim.cli/Program.cs`, och av `sim/Military` snåret, stormningen och närstriden för att kunna avgöra vad som är arbetsminne.
- **`sim/Advice` och `game/Ui`** lästes av två hjälpsessioner med var sin lista över vad de skulle leta efter. Rådgivaren är läst i sin helhet. Av gränssnittet är `Hud`, `Gard`, `ThicketNote`, `EndScene`, `DiaryWriter`, `MatchMemory`, `Narrator`, `MapTools`, `MapOverlay`, `ArmyPage`, `AutoSaves`, `SaveFiles`, `Spel` och ett tjugotal till lästa, men inte `BookText`, `ChainView`, `Chalk`, `CampaignTable`, `NewspaperPage`, `MapSheet`, `Widgets`, `GoalNote`, `Alarms`, `MapHint`, `PeoplePage` och provscenerna. Varje fynd därifrån som står som rättat har jag själv prövat med ett test eller en bild; de andra står under "Funnet och inte rättat".
- **Inte lästa i den andra omgången:** `sim/Map/GameMap.cs` och `MapShapes.cs` rad för rad, `sim/People/Person.cs`, `sim/Buildings/GameState.Turns.cs` efter rad 60, `sim.cli` utom `Program.cs`, `sim/Campaign` (hörde inte till uppdraget, men uppdragen är med i alla vakterna och de tio spelplanerna vinner).
- **Ögonblicksbilden** (`sim/Replay/Snapshot.cs`, 600 rader) kom med den sista sammanslagningen och är inte läst rad för rad. `SaveFile.cs` är läst. Bilden är prövad genom `SaveMidBattleTests` (en bild mitt i striden, och en match som byts mot sin egen bild var femtonde sekund i 40 minuter) och `BrokenSaveTests` (1 500 förstörda sparfiler med bild).
- **Efter sammanslagningen med balansen** är måltiden (`sim/People/GameState.Mood.cs`), klockan (`sim/GameClock.cs` och alla som frågar den), det nya i `Pathfinder.cs` och `GameData.cs`, och rivningen lästa. Inte lästa: `sim/Ai` (datorns larm och det andra som balansen ändrade där), `sim.cli/Tournament.cs`, och det balansen ändrade i `game/` utöver de rader där klockan frågas.
- **Efter sammanslagningen med flerspelarläget** är `sim/GameState.Teams.cs`, kommandona, reprisens format 7 och det flerspelarläget ändrade i `sim/Economy`, `sim/Scouts` och `sim/Advice` lästa. Av det nya nätet (`net/`, 3 700 rader, och `game/Net`) är bara `Lockstep.AddBatch`, `AddHistory` och stegnumren i `Messages.cs` lästa, för gränsens skull. Avkodaren har flerspelarlägets eget prov med 50 000 trasiga meddelanden. Inbjudningarna, sökningen på nätverket, takten, lobbyn och reprisvisningen är inte lästa.
- **Prestandaarbetets mellanlager** är inte granskade vart för sig. Stridens kartor kontrolleras av `ScratchTests`, de andra står i `HashCoverageTests.NotState` på det skäl som står i koden.
- **Att provspela** de tre sista rättningarna i gränssnittet från den första omgången, och fällan och stormknappen från den andra.
- **Repriser mellan plattformar.** Allt här är kört på Linux. Kontrollsummorna på macOS kontrolleras av GitHub Actions på pull requesten.
- **`tools/slumpklick.py` och `tools/langkorning.py`** är inte körda, fast Godot nu finns i behållaren.
- **De långa vakterna hittar mer ju längre de går.** Gåsen i sjön och den inmurade bäraren syntes först i den långa varianten (`HALLON_LANGKORNING`), i matcher som den korta inte spelar. Någon bör köra `HALLON_LANGKORNING=14 --filter NothingGetsStuck` och den långa inspektionen med fler frön.

## Kontrollerna

Allt är kört i en molnbehållare med Linux, .NET 8 och Godot 4.4.1. Talen här är från den sista sammanslagningen, med main vid `62ad80d` (flerspelarläget), om inget annat sägs. De tidigare mätningarna gav samma bild varje gång: mot main vid `8604479` och efter prestandaarbetet skilde en match av 200, och mot main vid `be7242d` (balansen) två.

| Kommando | Resultat |
|---|---|
| `dotnet test -c Release` | Grönt på `8dd9e60`, och igen på `b2d5b7a` efter sammanslagningen med main vid `7abf5e1` (två rader i chatten, inget i `sim/`, `net/` eller `data/`): 1 033 av 1 033 i `sim.tests` och 106 av 106 i `net.tests` |
| `dotnet build` i `game/` | Utan fel och varningar |
| `HALLON_LANGKORNING=4 dotnet test sim.tests -c Release --filter "GoodsLedgerTests\|InspectionTests\|LookingTests\|BrokenSaveTests\|ScratchTests\|SaveMidBattleTests"` | 21 av 21 på `b28bf7d`. Varuräkning i 20 matcher, tio uppdrag och fyra lagmatcher med 872 lass. Inspektion i 20 matcher, 20 uppdrag och fyra lagmatcher. 517 000 frågor på var och en av två kartor, 82 olika. 6 000 trasiga filer lästa (4 252 vägrade) och 760 spelade, 6 000 trasiga filer med bild (746 vägrade, 155 lästa ur bilden, resten ur reprisen). Tre matcher på 90 minuter med skräp i arbetsminnet (strid i 12 000, 22 000 och 36 000 tick), och samma tre bytta mot sin egen ögonblicksbild 210, 294 och 360 gånger. Efter sammanslagningen med balansen, en omgång tidigare, föll varuräkningen på katten som tog en sak till (se ovan) |
| `HALLON_LANGKORNING=1 dotnet test sim.tests -c Release --filter NothingGetsStuck` | Femton matcher på upp till fyra timmar, inget fastnade (`b28bf7d`). Hallonbacken med lätt dator hade ingen vinnare efter fyra timmar. I den andra omgången, före rättningen i vägsökningen: en bärare inmurad på Grannarna i minut 42 |
| `dotnet run --project sim.cli -c Release -- dator 200 normal` | Grenen (`b28bf7d`): Torpet 47 procent, Storgården 53, oavgjort 0; 64 minuter i snitt (47–117), en fjärdedel under 56 och en fjärdedel över 71; 30 procent avgjorda vid snåret; 82 procent inom 45–75 minuter. Main vid `62ad80d`: Torpet 48, Storgården 52, oavgjort 0; 64 minuter (47–108), 56 och 71; 31,5 procent vid snåret; 83 procent inom 45–75 minuter. Skillnaden är två matcher av 200, mot en osäkerhet på ungefär ±3,5 procentenheter. Samma tal som före flerspelarläget, på båda sidor |
| `dotnet run --project sim.cli -c Release -- prestanda summor` | Samma kontrollsummor ur 15 datormatcher och tio uppdrag före och efter rättningarna för katten och rådgivaren (kört efter sammanslagningen med balansen) |
| `dotnet run --project sim.cli -c Release -- brodgarden 10 --spela-in=sim.tests/Replays/brodgarden.hkr` | Reprisen inspelad med regelversion 24 |
| `tools/spela.py` och skärmbilder med `--skarmbild` | Rättningarna i gränssnittet, se ovan. Inte gjort om efter de tre sista sammanslagningarna |

Rättningen i snårets bevakare (`8dd9e60`) kom efter de långa körningarna. Den ligger i `sim/Advice`, som bara läser tillståndet, så matcherna är desamma.

En sak om rättningen för den inmurade: i en första version fick alla som stod på en mur gå snett ut, också de som hade en rak väg. Då spelades matcherna om, och `MostMatchesEndInTime` föll med 9 av 16 matcher inom 45–75 minuter. Nu prövas den sneda vägen bara när den vanliga sökningen inte hittar någon, och alla vägar som fanns förut är desamma.

GitHub Actions kör testerna på Linux, Windows och macOS på pull requesten, eftersom `sim/` har ändrats: där ska reprisens kontrollsummor och de två `GoldenHash` stämma. Linux och Windows är gröna för den sista incheckningen med kod; macOS stod i kö när det här skrevs.
