# Map

Rutnät, terräng, ägare per ruta, stigar och sökvägar. Se docs/designdokument.md (Kartan, Stigar) och docs/implementationsplan.md (Sökvägar).

- `GameMap`: ett lager per egenskap (terräng, stig, ägare, vad som står där), en plats per ruta i radordning. `Version` ökar när något ändras som påverkar gåendet, så att sparade vägar vet när de är gamla. Ingår i `GameState.Hash()`.
- `TerrainRules`: vad som går att bygga på, var man kan gå och hur mycket ett steg kostar. Stig 4, landsväg 3, gräs 8, stenig mark 12, skog och myr 16, vatten stängt. Myr är stängd för fordon (`MoveClass.Vehicle`).
- `PathState`: en stig planeras av spelaren och trampas upp av en hantlangare. Bara upptrampad stig är snabb.
- `Pathfinder`: A* i åtta riktningar, inga diagonaler över stängda hörn. Byggnader stänger sin ruta men kan vara mål. Samma fråga ger alltid samma väg. Inte en del av tillståndet.

Inte här än: att två bärare får mötas på en stigruta men inte tre (People), cachning av vägar mellan byggnader (Economy).

## Kartorna

`MapDef` läser en karta från `data/maps`. `MatchSetup.OnMap` startar en match på den. Fälten i filen:

| Fält | Vad det är |
| --- | --- |
| `id`, `name`, `about` | id utan å, ä och ö; namnet och en mening eller två som menyn visar |
| `size` | bredd och höjd, 8 till 128 rutor |
| `symmetry` | utelämnat, `mirror` (två gårdar i väster och öster), `half_turn` (två gårdar) eller `quarter_turn` (fyra, kvadratisk karta) |
| `starts` | övre vänstra rutan för stugan, en per gård |
| `territories` | tomterna som `[x0, y0, x1, y1]`, i samma ordning |
| `terrain` | formerna, i ordning: en senare täcker en tidigare. Allt annat är glänta |

Med `symmetry` beskriver filen bara den första gården. Starter, tomter och former speglas i sidled eller vrids medurs runt kartans mitt till de andra, så att alla får exakt lika mycket.

**Lika mycket mark är inte samma sak som rättvist.** Husens dörrar vetter alltid åt söder. På en vriden karta har den ena gården dörrarna mot grannen och den andra bort från den, och då vinner den ena oftare (70 mot 30 på den vridna Slätten). Använd `mirror` för två gårdar. För att spegelbilden inte ska synas: låt formerna som ligger mitt på växa ihop över linjen, håll dem olika breda uppifrån och ner, och låt vägar och bäckar svänga in mot mitten i stället för att korsa den rakt. En väg som ska över avslutas med två punkter på samma höjd vid mitten, annars blir det en spets.

En form har `terrain` och en av:

- `"rect": [x0, y0, x1, y1]`, hörnen inräknade
- `"ellipse": [x, y, rx, ry]`, mitten och halva bredden och höjden
- `"band": [[x, y], ...]` med `"width"` i rutor (1 om inget sägs): en mjuk kurva genom punkterna, för vägar och bäckar. Punkterna får ligga utanför kartan, så att vägen går ut ur den

och, om man vill, `"rough"`: hur många rutor kanten högst flyttas in eller ut, och `"seed"` för en annan kant med samma form. En ojämnhet på ungefär halva radien ser naturlig ut; mer än så river sönder formen i småbitar. `clearing` är också en terräng: hugg en glänta ur skogen eller ett vad över bäcken med den.

Formerna räknas i heltal av `MapPainter` när filen läses, och resultatet är rektanglar (`MapDef.Areas`). Därför är reprisfilerna, nätmatcherna och menyns kartbild oförändrade: de känner bara till rektanglar. En karta med bara rektanglar går igenom som den står i filen.

Vad en ny skirmishkarta ska klara står i `sim.tests/Map/SkirmishMapTests.cs`: lägg till den i listan `Maps`. Mät den sedan med `dotnet run --project sim.cli -c Release -- startplatser <karta> 400`: 45–55 procent per startplats och 40–60 för Torpet.
