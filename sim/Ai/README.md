# Ai

Datorspelaren: byggordning från data/ai plus tre reflexer (mat, försvar, anfall). Ger sina kommandon samma väg som människor. Fas 3.

Det som finns nu: `BuildOrder` läser en byggordning från data/ai, och `BuildOrderPlayer` spelar upp den för en spelare som kommandon, ett tick i taget. Ett steg ges tidigast vid sin `minute`, efter `when_done` (en byggnad är färdig) och `when_produced` (så många av en vara är gjorda eller köpta), och ett steg som väntar håller kvar dem efter. Byggnader får namn i byggordningen så att senare steg kan välja recept, byten och utbildningar i dem, spärra varor (`block`, `unblock`) och sätta prioriteten (`priority` med `level`: `low`, `normal`, `high`). Används av sim.cli och fas 1:s kontrollfråga.

Datorspelaren (`GameState.Computer.cs`, `GameState.Production.cs`) tänker en gång i sekunden efter planen i `data/ai/dator.json` (`ComputerPlan`):

- **Bygget** följer `steps`. Ett steg kan ha `recipe`, `count` (gärdsgård och staket) och `from` (den lättaste svårighetsgraden som gör det).
- **Platsen** (`FindSpot`) är den närmaste med en ruta fritt runt om, räknat till mitten av huset och åkerns rutor. En gård i kartans östra halva letar från öster till väster, så att husen står spegelvänt. Varje datorspelare har en egen smak (`Taste`), ett slumptal som väljer mellan platser där den ena är högst en ruta sämre än den andra: gården ser inte likadan ut i varje match, och kartan avgör inte ensam vilket läger som vinner.
- **Recepten**: varje hus gör det som gården har minst av, i andel av `stock`, bland det som går att göra, och spärrar sina råvaror när målet är nått. En vara som ingen i lägret använder har inget mål.
- **Armén** görs i ordningen i `army`, med högst `max` figurer per enhet.
- **Grusvägen** (`GameState.ComputerGravel.cs`): med stenar över (`gravel` i planen) grusas vägen från stugan till den stigruta där flest går, en gata i taget.
- **En lätt dator** anfaller inte först, förrän efter `attacks_after_minute`. Annars tog lätt mot lätt aldrig slut.
- **Anfallet** går i vågor över en samlingsplats, mot den närmaste grannens loge och sedan förråden. Är två grannar lika nära har slumpen valt vid matchens början (`Grudges`).

Efter en ändring av siffrorna: kör `sim.cli -- dator 1000 normal`, `dator 400 svar normal` och `uppdrag`.

Kommandot `ComputerTakeover` lämnar över en människas gård till datorn mitt i matchen (multiplayer, när någon tappat kontakten). Husen som redan står räknas av mot byggordningen. Så görs det också i en snabbstartad match (`sim/GameState.QuickStart.cs`).

Se docs/designdokument.md (Datorspelaren).
