# Ai

Datorspelaren: byggordning från data/ai plus fem reflexer (mat, försvar, anfall, hallonsnåret, beredskap). Den gör samma saker som en spelare kan göra, men anropar kärnans metoder direkt i stället för att skicka kommandon. Fas 3.

Det som finns nu: `BuildOrder` läser en byggordning från data/ai, och `BuildOrderPlayer` spelar upp den för en spelare som kommandon, ett tick i taget. Ett steg ges tidigast vid sin `minute`, efter `when_done` (en byggnad är färdig) och `when_produced` (så många av en vara är gjorda eller köpta), och ett steg som väntar håller kvar dem efter. Byggnader får namn i byggordningen så att senare steg kan välja recept, byten och utbildningar i dem, spärra varor (`block`, `unblock`) och sätta prioriteten (`priority` med `level`: `low`, `normal`, `high`). Används av sim.cli och fas 1:s kontrollfråga.

Datorspelaren (`GameState.Computer.cs`, `GameState.Production.cs`) tänker en gång i sekunden efter planen i `data/ai/dator.json` (`ComputerPlan`):

- **Bygget** följer `steps`. Ett steg kan ha `recipe`, `count` (gärdsgård och staket) och `from` (den lättaste svårighetsgraden som gör det) och `for` (bara det lägret).
- **Platsen** (`FindSpot`) är den närmaste med en ruta fritt runt om, räknat till mitten av huset och åkerns rutor. En gård i kartans östra halva letar från öster till väster, så att husen står spegelvänt. Varje datorspelare har en egen smak (`Taste`), ett slumptal som väljer mellan platser där den ena är högst en ruta sämre än den andra: gården ser inte likadan ut i varje match, och kartan avgör inte ensam vilket läger som vinner.
- **Båda sidor lika.** Dörren sitter inte mitt på huset, så datorn tar bara en plats där också den spegelvända dörren hade gått att nå.
- **Lägrens egna enheter** kommer ungefär samtidigt: hönsen på Torpet (ett järn ger syfingerborgar åt tio, så de går först i `stock`), gässen, grisarna och traktorn på Storgården (`for` i `steps`).
- **Maskinerna** (Rosa, ångpiskan, katapulten, traktorn och höskrindan) görs en åt gången. Huset som samlar till en får hög prioritet hos bärarna, och rekryter sparas till besättningen (`GameState.Production.cs`).
- **Handlaren** byter bara mot det gården har råd med. Den första bensindunken köps medan traktorn görs, så att söndagen inte kommer emellan.
- **Recepten**: varje hus gör det som gården har minst av, i andel av `stock`, bland det som går att göra, och spärrar sina råvaror när målet är nått. En vara som ingen i lägret använder har inget mål.
- **Armén** görs i ordningen i `army`, med högst `max` figurer per enhet, och ingen av enheten förrän gården har `after` soldater.
- **Bärarna** är högst `carriers`, och `carriers_torpet` på Torpet: pysslingen bär en vara åt gången och drängen två. En bärare mer eller mindre på normal flyttar vinsten ungefär sex procentenheter. På en gård med fler än `big_farm.houses` hus får Torpet en till per hus, högst tolv: utan dem vinner Storgården nästan alla långa krig (Hallonbacken).
- **Anfallet** gäller en granne i taget (`Against`): den närmaste, tills hen är ute. Loge först, sedan förråden, sedan de soldater som är kvar. Då går armén hem, äter och samlar sig innan nästa granne. Är två grannar lika nära har slumpen valt vid matchens början (`Grudges`).
- **Armén håller ihop.** Under ett anfall går ingen ny vakt till snåret, och de som väntar på sin tur att gå (`Departures`) är inte vakter. Ett nytt anfall börjar när minst hälften av dem som behövs väntar hemma. När fienden är en fjärdedel så stark tar grupperna var sitt hus (`OwnBuildingToTake`).
- **Vågen** samlas utom synhåll för fienden (`RallyPoint`), i en rad tvärs över vägen med de tunga i mitten. De långsamma går först och de snabba när de hinner ikapp (`Departures`), och alla äter innan de går. Ingen våg går om den inte hinner fram och slåss före nästa kafferast (`ArrivesBeforeBreak`), om inte fienden är hälften så stark.
- **Hallonsnåret** (`GameState.ComputerThicket.cs`): en vakt på `guard` räfsor står där och byts av när den är hungrig. Den hör inte till armén. Den går bara när den är starkare än dem som står där, räknat i vad de slår och tål (`Worth`), och skickar högst `most_percent` av vakten tills grannen har hållit snåret i 30 procent av tiden. Efter 60 procent går alla som finns. Åtta rutor från fienden går vakten över i anfall: den som kommer gående får de första slagen på sig.
- **Beredskapen** (`GameState.ComputerAlarm.cs`): har en granne en färdig loge bygger den sin egen före allt annat och beställer `squad` räfsor i logens kö. Är de svagare än fienden, gubben oräknad, samlas de vid logen med honom i stället för att gå emot en och en. Är det minst tre steg kvar till den egna logen i byggordningen är gården överrumplad (`Behind`): då är truppen `squad_behind`, rekryterna lärs upp redan medan logen byggs, och ingen går till hallonsnåret förrän truppen är fulltalig. Två datorer överrumplar i praktiken aldrig varandra. Lätt märker det först när grannen har soldater.
- **Grusvägen** (`GameState.ComputerGravel.cs`): med stenar över (`gravel` i planen) grusas vägen från stugan till den stigruta där flest går, en gata i taget.
- **Stormningen** (`StormWhenItPays`, `sim/Military/GameState.Storm.cs`): gruppen stormar när fienden är tre till fem rutor bort och minst halva gruppen är med, men inte mot ett garde som står och väntar. En lätt dator stormar inte.
- **En lätt dator** anfaller inte först, förrän efter `attacks_after_minute`. Annars tog lätt mot lätt aldrig slut.

Efter en ändring av siffrorna: kör `sim.cli -- dator 1000 normal` (också med `--bara-bodarna` och `--snabb`), `dator 400 svar normal`, `startplatser hallonbacken 400 --minuter=180 --forlopp` och `uppdrag`. Titta också på vad som händer sent: med fyra gårdar avgörs matchen efter minut 60, och ett läger som är jämnt vid minut 50 behöver inte vara det då.

Kommandot `ComputerTakeover` lämnar över en människas gård till datorn mitt i matchen (multiplayer, när någon tappat kontakten). Husen som redan står räknas av mot byggordningen. Så görs det också i en snabbstartad match (`sim/GameState.QuickStart.cs`).

Se docs/designdokument.md (Datorspelaren).
