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
| `symmetry` | utelämnat, `mirror` (två gårdar, speglade i sidled), `mirror_both` (fyra, speglade i sidled och i höjdled), `half_turn` (två, vridna) eller `quarter_turn` (fyra, kvadratisk karta) |
| `starts` | övre vänstra rutan för stugan, en per gård |
| `territories` | tomterna som `[x0, y0, x1, y1]`, i samma ordning |
| `terrain` | formerna, i ordning: en senare täcker en tidigare. Allt annat är glänta |

Med `symmetry` beskriver filen bara den första gården. Starter, tomter och former speglas i sidled eller vrids medurs runt kartans mitt till de andra, så att alla får exakt lika mycket.

**Lika mycket mark är inte samma sak som rättvist.** Husens dörrar vetter alltid åt söder. På en vriden karta har den ena gården dörrarna mot grannen och den andra bort från den, och då vinner den ena oftare. Använd `mirror` för två gårdar och `mirror_both` för fyra, med kortare väg till grannen i sidled än i höjdled: då har alla en närmaste granne som står likadant.

Datorn placerar ändå inte husen spegelvänt: står två platser lika tar den den västra, och åkern ligger alltid till höger om sitt hus. Några rutors flytt av en skog, en äng eller landsvägen kan därför ändra vinstandelen med tio procentenheter eller mer. Mät varje karta och flytta tills den är jämn. Det som har visat sig betyda mest:

- Skog och äng nära stugan (fyra till åtta rutor). Ligger de långt bort vinner Torpet oftare, 66 till 69 procent på Grannarna med skogen eller ängen flyttad.
- Landsvägen en bit från stugan. Flyttad från sexton till ungefär nio rutor söder om stugorna på Grannarna gav den 76 mot 24 mellan platserna.

För att spegelbilden inte ska synas: låt det som ligger mitt på växa ihop över linjen, gör det olika brett uppifrån och ner, och låt vägar svänga på vägen in mot mitten. En väg som ska över avslutas med två punkter på samma höjd vid mitten, annars blir det en spets. Titta också på hela kartan: två tjärnar och ett hallonsnår blir lätt ett ansikte.

En form har `terrain` och en av:

- `"rect": [x0, y0, x1, y1]`, hörnen inräknade
- `"ellipse": [x, y, rx, ry]`, mitten och halva bredden och höjden
- `"band": [[x, y], ...]` med `"width"` i rutor (1 om inget sägs): en mjuk kurva genom punkterna, för vägar och bäckar. Punkterna får ligga utanför kartan, så att vägen går ut ur den

och, om man vill, `"rough"`: hur många rutor kanten högst flyttas in eller ut, och `"seed"` för en annan kant med samma form. En ojämnhet på ungefär halva radien ser naturlig ut; mer än så river sönder formen i småbitar. `clearing` är också en terräng: hugg en glänta ur skogen eller ett vad över bäcken med den.

Formerna räknas i heltal av `MapPainter` när filen läses, och resultatet är rektanglar (`MapDef.Areas`). Därför är reprisfilerna, nätmatcherna och menyns kartbild oförändrade: de känner bara till rektanglar. En karta med bara rektanglar går igenom som den står i filen.

Vad en ny skirmishkarta ska klara står i `sim.tests/Map/SkirmishMapTests.cs`: lägg till den i listan `Maps`. Mät den sedan med `dotnet run --project sim.cli -c Release -- startplatser <karta> 400`: 45–55 procent per startplats och 40–60 för Torpet.
