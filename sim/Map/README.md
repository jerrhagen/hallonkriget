# Map

Rutnät, terräng, ägare per ruta, stigar och sökvägar. Se docs/designdokument.md (Kartan, Stigar) och docs/implementationsplan.md (Sökvägar).

- `GameMap`: ett lager per egenskap (terräng, stig, ägare, vad som står där), en plats per ruta i radordning. `Version` ökar när något ändras som påverkar gåendet, så att sparade vägar vet när de är gamla. Ingår i `GameState.Hash()`.
- `TerrainRules`: vad som går att bygga på, var man kan gå och hur mycket ett steg kostar. Stig 4, grusväg och landsväg 3, gräs 8, stenig mark 12, skog och myr 16, vatten stängt. Myr är stängd för fordon (`MoveClass.Vehicle`).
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
