# Map

Rutnät, terräng, ägare per ruta, stigar och sökvägar. Se docs/designdokument.md (Kartan, Stigar) och docs/implementationsplan.md (Sökvägar).

- `GameMap`: ett lager per egenskap (terräng, stig, ägare, vad som står där), en plats per ruta i radordning, och en höjd per hörn i rutnätet (`HeightAt`, ett hörn mer än rutor åt varje håll). `Version` ökar när något ändras som påverkar gåendet, så att sparade vägar vet när de är gamla. Ingår i `GameState.Hash()`.
- `TerrainRules`: vad som går att bygga på, var man kan gå och hur mycket ett steg kostar. Stig 4, grusväg och landsväg 3, gräs 8, stenig mark 12, skog och myr 16, vatten stängt. Myr är stängd för fordon (`MoveClass.Vehicle`). En brant (`Cliff`) är stängd för alla. Höjden ändrar varken var man går eller hur fort.
- `PathState`: en stig planeras av spelaren och trampas upp av en hantlangare. Bara upptrampad stig är snabb. En upptrampad stig kan grusas (`Gravel`, se sim/Economy).
- `Pathfinder`: A* i åtta riktningar, inga diagonaler över stängda hörn. Byggnader stänger sin ruta men kan vara mål. Samma fråga ger alltid samma väg, och med `mirrored` blir den en spegelbild. Inte en del av tillståndet.
- `Pathfinder.CanReach`: finns det en väg? Samma svar som `FindPath` men utan att leta, för kartan håller reda på vilka rutor som hänger ihop (`RegionAt`, räknas om när en ruta stängs eller öppnas). Den som väljer det närmaste av flera mål frågar här först.
- Den som står där ett hus ställs ut går ut genom huset.

## Kartorna

`MapDef` läser en karta från `data/maps`. `MatchSetup.OnMap` startar en match på den. Fälten i filen:

| Fält | Vad det är |
| --- | --- |
| `id`, `name`, `about` | id utan å, ä och ö; namnet och en mening eller två som menyn visar |
| `size` | bredd och höjd, 8 till 128 rutor |
| `symmetry` | utelämnat, `mirror` (två gårdar, speglade i sidled), `mirror_both` (fyra, speglade i sidled och i höjdled), `half_turn` (två, vridna) eller `quarter_turn` (fyra, kvadratisk karta) |
| `starts` | övre vänstra rutan för stugan, en per gård |
| `territories` | tomterna som `[x0, y0, x1, y1]`, i samma ordning |
| `thicket` | platsen runt hallonsnåret som går att vinna matchen på, `[x0, y0, x1, y1]`, sin egen spegelbild så att den är lika långt bort för alla. Alla hallon på en skirmishkarta ska stå i den |
| `places` | platserna som Algot och Holger slåss om när valet Platser är på: `[{ "place": "jakttornet", "at": [22, 43] }]`, med slaget ur `data/platser.json` och rutan. De speglas aldrig, så varje plats står i filen. Högst sexton. Se Platserna nedan |
| `armies` | arméerna på ett slagfält, en per läger, se Arméerna nedan. En karta med det här fältet har inga gårdar (`sim/Battlefield`) |
| `heights` | kartans höjder, se Höjderna nedan. Utan fältet är kartan platt |
| `terrain` | formerna, i ordning: en senare täcker en tidigare. Allt annat är glänta |

Med `symmetry` beskriver filen bara den första gården. Starter, tomter och former speglas i sidled eller vrids medurs runt kartans mitt till de andra, så att alla får exakt lika mycket.

En form kan ha en egen `symmetry`, som gäller i stället för kartans. Med `"symmetry": "none"` ritas den en enda gång, där den står, och får ligga var som helst på kartan. Skirmishkartorna är gjorda så: marken närmast stugan är speglad och resten är fri. Skriv de fria formerna först och de speglade sist, så att inget fritt kan täcka gårdens mark.

**Lika mycket mark är inte samma sak som rättvist.** Husens dörrar vetter alltid åt söder. På en vriden karta har den ena gården dörrarna mot grannen och den andra bort från den, och då vinner den ena oftare. Använd `mirror` för två gårdar och `mirror_both` för fyra, med kortare väg till grannen i sidled än i höjdled: då har alla en närmaste granne som står likadant.

Datorns gård, folkets vägar och soldaternas uppställning räknas spegelvänt i kartans östra halva (`GameState.IsInTheEast`), så att en flyttad skog eller äng inte längre gör den ena platsen bättre. Lägrens andel ändras däremot med kartan. Det som har visat sig betyda mest är skog och äng nära stugan, inom tio rutor: ligger de långt bort vinner Torpet oftare. På Myrbäcken började skogen fyra rutor från dörren och Torpet vann 38 procent; med den på sex rutor blev det 49. Skrothögen betyder också något, för hönsen behöver järn. Därför börjar skogen sex rutor bort på alla kartor för två, och närmaste skrothög ligger 15–21 rutor bort.

Så här ser en karta ut som ett landskap och är ändå rättvis:

- Speglat: allt inom tolv rutor från stugan, och helst också den skog, sten, äng och tjärn som gården börjar med.
- Fritt: mitten, kanterna och hörnen. Lägg inte två fria former på samma höjd på var sin sida, och låt bäcken, sjön eller vägen svänga över mittlinjen.
- Lika i storlek men inte i form: glänta, skog, sten och skrot på vardera tomten, vägen till gränsen och avståndet till hallonen. Testen säger till.

En form har `terrain` och en av:

- `"rect": [x0, y0, x1, y1]`, hörnen inräknade
- `"ellipse": [x, y, rx, ry]`, mitten och halva bredden och höjden
- `"band": [[x, y], ...]` med `"width"` i rutor (1 om inget sägs): en mjuk kurva genom punkterna, för vägar och bäckar. Punkterna får ligga utanför kartan, så att vägen går ut ur den

och, om man vill, `"rough"`: hur många rutor kanten högst flyttas in eller ut, och `"seed"` för en annan kant med samma form. En ojämnhet på ungefär halva radien ser naturlig ut; mer än så river sönder formen i småbitar. `clearing` är också en terräng: hugg en glänta ur skogen eller ett vad över bäcken med den.

Formerna räknas i heltal av `MapPainter` när filen läses, och resultatet är rektanglar (`MapDef.Areas`). Därför är reprisfilerna, nätmatcherna och menyns kartbild oförändrade: de känner bara till rektanglar. En karta med bara rektanglar går igenom som den står i filen.

Vad en ny skirmishkarta ska klara står i `sim.tests/Map/SkirmishMapTests.cs`: lägg till den i listan `Maps`. Mät den sedan med `dotnet run --project sim.cli -c Release -- startplatser <karta> 400`: 45–55 procent per startplats och 40–60 för Torpet.

## Platserna

Varje karta för en vanlig match har platser: en i varje fjärdedel, två som betalar snett emot varandra och två jakttorn. Hallonbacken, som är för fyra gårdar, har fyra av varje, två i varje fjärdedel. De ligger så att gubbarna möts på fler ställen än i hallonsnåret. En ny karta gör likadant:

- De nio rutorna runt platsen är glänta, och marken är någorlunda jämn: högst 10 stegs lutning, och högst 5 under dansbanan.
- Den ligger där en sådan sak hör hemma: hållplatsen högst två rutor från landsvägen, kvarndammen lika nära vatten, jakttornet i ett skogsbryn, vid en strand eller på en höjd.
- Inga träd och inget hallonsnår växer framför den eller vid vimpeln: inte på de två raderna söder om mitten, och inte i kolumnen till höger om de nio rutorna. Annars syns det inte vems platsen är. På jakttornet sitter vimpeln på taket, så där räcker det att foten är fri.
- Den ligger minst fyra rutor in på någons sida av gränsen, minst tolv rutor från en stuga, minst fjorton från nästa plats och minst åtta från hallonsnåret. Jakttornet ligger längre bort än så, för annars når den som står i tornet in i snåret.
- **Lika långt för alla.** Vägen till alla platser tillsammans skiljer högst tio procent mellan gårdarna, och vägen till de två närmaste högst en fjärdedel. Prova med lägren på båda hållen: Torpets och Storgårdens hus står olika runt gårdsplanen, så vägen ut är några procent kortare för den ena. Det räcker för att fälla en karta som är jämn när båda har samma läger.
- **Inte genom snåret.** Ligger två platser rakt norr och söder om varandra på var sin sida av snåret går gubbarna genom det hela tiden. På Slätten möttes de där var femte gång. När platserna flyttades ut mot sidorna blev det var hundrade.
- **Lika lång väg räcker inte.** Platserna är olika mycket värda, och det märks på vem som vinner. På Grannarna vann den gård som hade Dansbanan nära sig och Hållplatsen långt bort 57 matcher av 100, fast vägen var lika lång. På Slätten avgjorde det vilka hörn jakttornen stod i. Mät därför alltid med datorn: `startplatser <karta> 400 --med-platser`, och en gång till med andra frön (`--fro=300000`) när läget är valt.

`sim.tests/Places/PlaceMapTests.cs` och `SkirmishMapTests.TheWayToThePlacesIsEquallyLong` kräver det mesta av det här, och `TheComputerBuildsAWorkingFarmAroundThePlaces` att datorn får plats med sin gård ändå. `dotnet run --project sim.cli -c Release -- platserna vagar` skriver hur långt det är, `platserna leta --karta=slatten` föreslår lägen och `platserna prov 200 --karta=slatten` låter gubbarna slåss om dem och säger var de möts (bara för två gårdar). Så här ligger de: `docs/granskning/platserna/`.

## Arméerna

På ett slagfält står arméerna i filen: grupperna i Torpets armé och grupperna i Storgårdens, båda så som de står vid den första startplatsen. De speglas eller vrids till de andra startplatserna med kartans `symmetry`, också åt vilket håll de är vända, och den som sitter där får sitt eget lägers grupper.

```json
"armies": {
  "torpet": [ { "unit": "rafsbrigaden", "count": 18, "at": [20, 18], "facing": 2, "columns": 9 }, … ],
  "storgarden": [ … ]
}
```

`unit` är ett id ur `data/units.json` och `count` hur många de är. `at` är mitten av den främsta raden, `facing` hållet (0 är uppåt, 2 åt höger, 4 nedåt och 6 åt vänster) och `columns` hur många som står i bredd. `starts` är rutan vid kartans kant där armén kom in, och dit går den som har gett upp. Ett slagfält har varken `thicket`, `places` eller tomter.

## Höjderna

Kartan har ett heltal i höjd per hörn i rutnätet, från 0 till 255 steg. Höjderna ingår i `Hash()`, följer med i reprisfilerna som de är (format 8) och ändras under matchen bara när hantlangarna jämnar marken under ett bygge (`sim/Buildings/GameState.Ground.cs`).

**Vad höjden gör i reglerna.** En rutas lutning är skillnaden mellan dess högsta och lägsta hörn (`SlopeAt`).

| Lutning | Följd |
| --- | --- |
| hörnen under ett hus skiljer högst 2 steg (`EvenEnough`) | jämnt nog: bygget börjar direkt |
| mer än så | hantlangarna jämnar marken först, i fyra omgångar som syns. Sex tick arbete per steg och hörn, högst 30 sekunder, och arbetet räknas av från husets eget: bygget går dubbelt så fort tills det är avräknat |
| någon ruta under huset lutade mer än 12 (`MaxBuildSlope`) innan någon grävde (`NaturalSlopeAt`) | för brant: där går det inte att bygga. Slänten runt ett hus som har jämnats in i en backe räknas inte, så tomten bredvid går att bygga på som förut. Murar och åkerns odlingsrutor följer marken som den är |
| 20 eller mer (`CliffSlope`) när kartan läses | rutan blir terrängen `Cliff`: berg i dagen som ingen går över och inget byggs på |

Höjden ger ingen fördel i strid och ändrar inte gångfarten. Att jämna marken ändrar aldrig var man kan gå: det avgör terrängen, och en brant är en brant hur det än grävs omkring den.

**Beskrivningen i kartfilen.** `MapHeights` räknar ut höjderna i heltal när filen läses, så att samma fil ger samma höjder på alla datorer.

```json
"heights": {
  "base": 26, "rolling": 9, "seed": 58,
  "knolls": { "spacing": 11, "share": 60, "radius": [4, 7], "height": [10, 20] },
  "features": [
    { "hill": [15, 7, 10, 7], "height": 44 },
    { "ridge": [[47, -6], [48, 12], [47, 54]], "width": 16, "height": 36, "symmetry": "none" },
    { "hollow": [47, 28, 5, 4], "depth": 14, "symmetry": "none" }
  ]
}
```

| Fält | Vad det är |
| --- | --- |
| `base` | markens höjd där inget annat sägs (24) |
| `rolling`, `seed` | ett böljande brus, så många steg upp och ner, i vågor på tolv och fem rutor |
| `knolls` | småkullar strödda över kartan: i varje ruta av ett nät med `spacing` rutors sida står en kulle med `share` procents chans, med en radie och en höjd ur `radius` och `height`. Stora kullar är också höga. Det är de som gör att en gård ligger i en backe |
| `features` | former ovanpå: `hill` och `hollow` som `[x, y, rx, ry]` med `height` eller `depth`, `ridge` och `valley` som en kurva genom punkter med `width`, `slope` som `[x0, y0, x1, y1]` (marken stiger `height` steg från den första punkten till den andra) och `flat` som `[x, y, rx, ry]` (ett plan på markens höjd där) |
| `symmetry` | i `heights` eller på en form: gäller i stället för kartans, som för terrängens former |

Efter formerna, i den här ordningen: gårdsplanen läggs plan (helt inom fyra rutor från stugan, tillbaka i landskapet vid tio), sjöar och myrar sjunker ner i sina sänkor med flacka stränder, bygglandet mjukas upp, och det som blev för brant blir `Cliff`. Bygglandet är gläntan inom tjugo rutor från en stuga: där går allt att jämna och bygga på, så en kulle som ritas för brant nära en gård blir flackare på sin brantaste sida. Rita det som ska vara för brant eller berg längre bort än så. En platå som bara gränsar till branter och vatten blir berg den också. Landsvägen blir aldrig en brant.

**Rättvist.** Som terrängen: nära stugan är höjderna en spegelbild av den första gårdens, och längre bort är landskapet sitt eget.

- Bruset och småkullarna är speglade inom tjugo rutor från stugan och fria därefter.
- En sjö eller myr som bara finns hos en gård drar ner marken lika mycket hos de andra, inom tolv rutor från stugan.
- Former i `features` speglas som kartan säger. Lägg det som ska vara fritt (åsen i mitten, kullar i hörnen) med `"symmetry": "none"`, minst tolv rutor från stugorna.

`sim.tests/Map/SkirmishMapTests.cs` kräver att höjderna nära stugan är speglade, att lika stor del av gläntan går att bygga på hos alla, att kartan har kullar som syns och att ingen brant stänger vägen mellan gårdarna.

**Se dem.** `dotnet run --project sim.cli -- hojder` skriver för varje karta lägst och högst, hur stor del av gläntan som är jämn, måste jämnas eller är för brant, antalet branter och om stugorna når varandra. `hojder myrbacken --bild=/tmp/myrbacken.ppm` ritar en skuggad karta.
