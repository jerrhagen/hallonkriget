# People

Personerna: bärare, hantlangare och arbetare, och hur de går. Se docs/designdokument.md (Bärare och logistik).

- `Person`: roll, ruta, steg på väg, jobb och vad den bär. Går längs en väg från `Pathfinder` med 1,2 rutor per sekund på upptrampad stig, hälften så fort på gräs. Det som blir över av ett steg följer med till nästa, så att farten stämmer.
- Två personer får stå på samma stigruta, den tredje väntar. På en grusväg ryms tre. Efter en sekunds väntan tränger den sig förbi, så att ingen fastnar för alltid.
- Hantlangare (`GameState.People.cs`): en av dem trampar så länge det finns en planerad stig, en ruta på fyra sekunder. De andra tar närmaste bygge som kan byggas vidare på (högst två per bygge), där det som har stått med allt virke framme räknas som en ruta närmare för var tjugonde sekund (`Waited`), sedan lagning och råttfällor, och sist stigarna de också. Den som inte har något alls att göra arbetar för hand (sim/Economy).
- Arbetare: går till närmaste byggnad med deras yrke som saknar arbetare och stannar inne.
- Bärarnas jobb sköts av leveranssystemet i sim/Economy.

- Humör och mat (`GameState.Mood.cs`): humöret sjunker en enhet var 6:e sekund. Vid 30 går personen till närmaste kafferep med mat när hen gjort klart det hen håller på med, och äter det bästa först, en portion av varje sort. Varje portion tar femton sekunder (`portion_seconds` i `data/food.json`), bordet har sex platser (`seats` i `data/buildings.json`), och de andra väntar på sin tur eller går till ett annat bord. Den som sitter är inte i vägen för bärarna. En soldat som blir slagen reser sig genast, och den vars grupp får en order efter portionen. Vid 0 ger hen upp, tar med sig det hen bär hem till stugan och vilar där i tre minuter.
- Lillstugan: spelaren ställer yrken i kön (`Train`). Första i kön börjar när kaffet (eller två surrogat) och verktyget finns och det finns en sovplats ledig, och efter 30 sekunder kommer en ny person ut genom dörren. Saknar gården handlare och något att betala med kommer den första handlaren ändå (`TraderWithoutPay`), annars går det inte att få mer kaffe.
- Arbetet ute (`GameState.Outdoor.cs`): samlarna och bonden går till en ruta inom räckhåll, arbetar och bär hem varan. Matens bonusar och drängens fart och två varor i taget finns, kafferasten ligger i sim/Military.
- Grupper som inte kan komma fram (`GameState.Reach.cs`): en order ut i sjön går till närmaste ruta som går att nå, och marschen är slut när ingen som är kvar på vägen har någon väg till sin plats.

Inte här: att bärare som möts går runt varandra.
