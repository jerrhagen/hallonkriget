# Ai

Datorspelaren: byggordning från data/ai plus sex reflexer (mat, försvar, anfall, hallonsnåret, beredskap och gubben). Den gör samma saker som en spelare kan göra, men anropar kärnans metoder direkt i stället för att skicka kommandon. Fas 3.

Det som finns nu: `BuildOrder` läser en byggordning från data/ai, och `BuildOrderPlayer` spelar upp den för en spelare som kommandon, ett tick i taget. Ett steg ges tidigast vid sin `minute`, efter `when_done` (en byggnad är färdig) och `when_produced` (så många av en vara är gjorda eller köpta), och ett steg som väntar håller kvar dem efter. Byggnader får namn i byggordningen så att senare steg kan välja recept, byten och utbildningar i dem, spärra varor (`block`, `unblock`) och sätta prioriteten (`priority` med `level`: `low`, `normal`, `high`). Används av sim.cli och fas 1:s kontrollfråga.

Datorspelaren (`GameState.Computer.cs`, `GameState.Production.cs`) tänker en gång i sekunden efter planen i `data/ai/dator.json` (`ComputerPlan`). Var och en har sitt eget tick, och vem som får vilket lottas (`TurnOf`): det som görs mer sällan frågar `IsTurnOf`.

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
- **Hallonsnåret** (`GameState.ComputerThicket.cs`): en vakt på `guard` räfsor står där och byts av när den är hungrig. Den som inte anfaller först (lätt) ställer dit den `guard_wait_minutes` efter sin sista burk sylt, om ingen har rört snåret innan dess. Den hör inte till armén. Den går bara när den är starkare än dem som står där, räknat i vad de slår och tål (`Worth`), och skickar högst `most_percent` av vakten tills grannen har hållit snåret så stor del av tiden som `worried_percent` säger (per svårighetsgrad i planen). Efter `desperate_percent` går alla som finns: vid 60 procent på svår, men på lätt och normal först vid 90. På normal går dessutom `disturb` räfsor dit en gång när grannens klocka har gått `disturb_percent`, fast de är för få, men aldrig fler än hälften av dem som är hemma eller en på tre (`disturb_one_in`) mot dem som står där: annars var det tyst i nio minuter och sedan kom allt på en gång. Svår behöver det inte, för där går alla redan när sex minuter har gått, och de fem saknades då: nybörjaren vann 48 procent mot svår på Grannarna i stället för 32,5. Åtta rutor från fienden går vakten över i anfall: den som kommer gående får de första slagen på sig.
- **Beredskapen** (`GameState.ComputerAlarm.cs`): har en granne en färdig loge bygger den sin egen före allt annat och beställer sin första trupp i logens kö. Truppen är en man större än den största av grannarnas arméer (`SquadWanted`), minst `squad_least` och högst `squad`: normal väntar in dig, lätt gör alltid fyra och svår alltid minst tio. Är de svagare än fienden, gubben oräknad, samlas de vid logen med honom i stället för att gå emot en och en. Är det minst tre steg kvar till den egna logen i byggordningen är gården överrumplad (`Behind`): då är truppen `squad_behind`, rekryterna lärs upp redan medan logen byggs, och ingen går till hallonsnåret förrän truppen är fulltalig. Två datorer överrumplar i praktiken aldrig varandra. Lätt märker det först när grannen har soldater.
- **Gubben och platserna** (`GameState.ComputerHero.cs`, `ComputerHeroPlan.cs`), bara i en match där kartan har platser (`sim/Places`). Utan dem finns inget `ComputerState.Hero`, och datorn gör exakt som förut. Han gör det första i listan som gäller:
  1. Går hem när de som är emot honom inom tio rutor är för starka (`DarePercent`), och håller sig undan i tolv sekunder.
  2. Går hem och vilar när humöret är lågt (`HomePercent`) eller skotten är slut, tills han är pigg (`FitPercent`) eller i högst 75 sekunder.
  3. När gården anfalls: upp i det egna jakttornet om det når dit och han hinner, annars till gruppen som försvarar. Tills den har mött fienden går han lite före, för han är långsammare än räfsorna, och sedan står han strax bakom.
  4. När armén anfaller: till samlingsplatsen om han hinner dit innan vågen går, och sedan strax bakom de främsta.
  5. Till platsen som snabbast ger något: vägen dit, tiden att hissa vimpeln och en åttondel av väntan tills den betalar. En egen plats som strax betalar går före. En plats på grannens sida tar han bara när den betalar inom ett kvarts dygn, och grannens torn bara när grannens gubbe inte är ute: annars hissade de två om varandras vimplar en gång i minuten. Är grannens gubbe närmare är den sämre, och är han borta och vilar är hans platser bättre. Två i samma lag går till var sin.
  6. Annars vilar han färdigt på farstukvisten och ställer sig sedan i det egna tornet närmast gården, om det finns ett.

  Två saker gör reglerna inte åt honom, så datorn vakar över dem. Den som står still och slåss följer efter den som går, hur långt som helst: är han mer än fem rutor från sin plats kallas han tillbaka. Och den som går slår inte tillbaka: har han någon alldeles bakom sig som han rår på vänder han sig om (`AtHisHeels`).

  Egenskaperna och det han har i fickan använder han när `IsTheMoment` säger det (`GameState.ComputerTricks.cs`), en regel per `TrickKind`. Han ser efter så ofta som `LookTicks` säger, för rätt ögonblick för mangeln och pipan varar i ungefär två sekunder, och där det slåss tänker han om i samma takt.

  | | När |
  | --- | --- |
  | Skolklockan | många vuxna står nära medan de egna slåss, några stormar, eller de är för många och han ska hem |
  | Vedmangeln | fienden är inom tio rutor men ingen inom fyra, och han tänker stå kvar |
  | Visselpipan | de egna är ett språng från fienden, också när de redan stormar, men inte rakt på ett garde som väntar |
  | Termosen | många slitna står omkring honom, och humöret är högst 60 procent i snitt |
  | Rökt abborre | han är låg och ute, i stället för att gå hem |
  | Smällarna | djur eller stormande är intill |
  | Dragspelet | armén har minst femton rutor kvar och ingen slåss |

  Några räfsor som gården har över vaktar en plats på den egna sidan (`GuardPlaces`), byts av när de är hungriga och går hem när gården anfalls. Står någon annan där går fler än de är dit och röjer. Grannens gubbe ensam vid gården drar inte ut hela armén: några stycken går ut mot honom (`HuntHero`). Graderna skiljer sig bara i `HeroLevel`: hur tidigt han börjar, hur ofta han tänker om, hur många som ska ha nytta av en egenskap, hur nära klockslaget han ställer sig, hur mycket han vågar, och om det finns vakt. Talen står i koden och inte i `dator.json`, för den filens kontrollsumma gäller också matcher utan platser.
- **Grusvägen** (`GameState.ComputerGravel.cs`): med stenar över (`gravel` i planen) grusas vägen från stugan till den stigruta där flest går, en gata i taget.
- **Stormningen** (`StormWhenItPays`, `sim/Military/GameState.Storm.cs`): gruppen stormar när fienden är tre till fem rutor bort och minst halva gruppen är med, men inte mot ett garde som står och väntar. En lätt dator stormar inte.
- **En lätt dator** anfaller inte först, förrän efter `attacks_after_minute`. Annars tog lätt mot lätt aldrig slut.

Efter en ändring av gubben: kör `sim.cli -- dator 400 normal --med-platser` och `400 svar normal --med-platser` på alla fem kartorna. Raderna om gubben (`sim.cli/HeroNotes.cs`) säger hur många platser han tar, hur ofta han är där när den betalar, hur ofta han ger upp, vad han gör av tiden, och hur ofta varje egenskap används och på hur många den tar. `prestanda summor` ska vara densamma före och efter.

Efter en ändring av siffrorna: kör `sim.cli -- dator 1000 normal` (också med `--bara-bodarna` och `--snabb`), `dator 400 svar normal`, `startplatser hallonbacken 400 --minuter=180 --forlopp` och `uppdrag`. Titta också på vad som händer sent: med fyra gårdar avgörs matchen efter minut 60, och ett läger som är jämnt vid minut 50 behöver inte vara det då.

**Nybörjaren** (`AdvicePlayer`) är ingen motståndare utan ett mått: den gör det rådgivaren säger, ett råd i taget och i en nybörjares takt, och bara det. `sim.cli -- nyborjare 200 normal --karta=slatten` låter den möta datorn. Den ska vinna minst en match av tre på normal och två av tre på lätt, och folket ska stå i snåret innan grannens klocka har gått mer än ett par minuter. Ändras råden, svårighetsgraderna eller snåret: kör den på alla fyra kartorna.

Kommandot `ComputerTakeover` lämnar över en människas gård till datorn mitt i matchen (multiplayer, när någon tappat kontakten). Husen som redan står räknas av mot byggordningen. Så görs det också i en snabbstartad match (`sim/GameState.QuickStart.cs`).

Se docs/designdokument.md (Datorspelaren).
