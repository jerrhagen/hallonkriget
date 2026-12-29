# Economy

Leveranssystemet (`GameState.Deliveries.cs`), som i designdokumentet: begäran, erbjudande och bärare. Var 5:e tick:

0. Det som ligger i hus som rivs bärs undan först. Sedan går punkt 1–3 ett varv för varje steg i turordningen (`Building.Turn`): det spelaren satt högt, betalningen för nästa elev i Lillstugan (`FeeSpace`), byggplatser, hus som är höga från början, andra hus, och sist det som är satt lågt och det hus som ingen har valt recept för än, om det är märkt `last_until_chosen` (Köket).
1. Byggplatser i den ordning de placerades får sitt material, hela vägen för den första innan nästa.
2. Färdiga byggnader begär det inlagret har plats för. De tas i omgångar, en vara per byggnad och omgång, och den som börjar flyttas ett steg varje gång, så att en knapp vara delas.
3. Varje begäran får närmaste erbjudande (producenter före förråd) och den lediga bärare som står närmast varan.
4. Det ingen begär bärs till närmaste förråd, men bara tills förrådet har en fjärdedel av sin plats av den varan.

En `Delivery` reserverar varan i avsändaren (`Outgoing`) och platsen hos mottagaren (`Incoming`). Tar mottagaren inte emot varan när bäraren kommer fram, bärs den till närmaste förråd.

Kafferepet och Lillstugan tar emot varor som en vanlig byggnad. Bordet rymmer 40 portioner av all mat tillsammans. Lanthandeln är en byggnad vars recept är byten från `trade.json`; den gör ingenting förrän spelaren valt ett, och är stängd på söndagar (`GameClock`). Handlaren slutar köpa när gården har nog, lämnar lite ved åt husen som eldar och kan turas om mellan kaffe och verktyg (`GameState.Trade.cs`, siffrorna `enough`, `per_soldier`, `leave` och `turns` i `trade.json`). Gränsen för kaffet är satt så att den inte märks i en match mellan datorer: med tjugo koppar i stället för fyrtio vann Torpet tio procentenheter oftare.

Husen turas om att bli av med sitt överskott.

**Arbete för hand** (`GameState.HandWork.cs`): väntar en byggplats på material som gården varken har eller gör (`MissingMaterial`) sågar eller hugger en ledig hantlangare det vid närmaste förråd, `hand_seconds` styck. Ett hus räknas som att det gör varan när det har arbetare och råvaran finns i huset, på väg, inom räckhåll på kartan eller från ett annat sådant hus.

En byggnad kan spärra en vara (`BlockGood`), så att den inte begärs. I ett förråd betyder det att den inte tas emot, och `HoldGood` att den inte lämnas ut. Kaffet är spärrat på kafferepet från början.

Bara det som går att nå räknas (`Pathfinder.CanReach`): varan, mottagaren och bäraren ska hänga ihop. Förråd som fienden har tagit tar inte emot något. Den som inte blir av med sin vara ställer den ovanpå i närmaste förråd, också när det är fullt.

Vägar cachas inte mellan byggnader: det har inte behövts.

**Det som ligger på marken** (`GameState.Dropped.cs`): en skrämd pyssling eller en jagad katt har tappat det. Innan leveranserna paras ihop får närmaste lediga bärare inom `fetch_radius` gå dit, vems hen än är, och bära det till sitt eget förråd. Leveransen därifrån har `From` = -1.

**Grusvägen** (`GameState.Gravel.cs`): en stigruta som ska grusas är en `GravelSite`, ett litet bygge utan hus. Stenen till den är en leverans med `Delivery.Tile` satt och `To` = -1, efter byggplatserna och högst `gravel.carriers` åt gången (buildings.json). Drängen, som bär två, lämnar den andra stenen på nästa ruta. Här räknas också trafiken (`TrafficAt`) och trängseln (`CrowdingAt`) per stigruta, halverade varje minut: datorn grusar där flest går, och rådgivaren säger till där folk får vänta.
