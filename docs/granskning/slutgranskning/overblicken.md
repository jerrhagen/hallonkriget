# Överblicken: att läsa läget och ge order på långt håll

31 december 2026. Arons bror tyckte att det var svårt att få en överblick av allt som händer överallt, och att trupperna var lite svåra att styra. Det här steget gäller hur det ser ut och går att styra med kameran långt ut.

## Så var det

Slagfältet och Grannarna på tre avstånd (inzoomning 0,8, 0,4 och 0,2, som var så långt ut det gick), i en strid och med en armé på marsch:

| | nära (0,8) | mitt emellan (0,4) | längst ut (0,2) |
| --- | --- | --- | --- |
| vilka som är mina | ja | ja, på dutten och vimpeln | ja, på dutten |
| vilket förband | ja | knappt, figuren är 25 punkter hög | nej, 12 till 16 punkter |
| hur många | om man räknar | om man räknar | nej |
| åt vilket håll de står | ja | knappt | nej |
| vem som vinner, och vilka som är trötta | bara de egna, i arméfliken | bara de egna, i arméfliken | bara de egna, i arméfliken |
| ryms armén i bilden | nej | nej | inte ens den egna, på Slagfältet |

I en närstrid låg vimplarna dessutom på varandra.

## Så är det nu

![Slaget på Slagfältet](bilder/overblicken_slaget.jpg)

![Grannarna](bilder/overblicken_grannarna.jpg)

**Varje grupp är ett tecken** när figurerna inte går att läsa, både de egna och grannens (`game/Ui/GroupTokens.cs`). Tecknet är lika stort på skärmen hur man än zoomar, sitter där gruppen är, och säger:

- vems den är: ramen har gårdens färg, och en fiendes tecken har avskurna hörn, så att det inte hänger på färgen
- vilket förband det är och hur många, som i arméfliken
- humöret, med samma stapel och färger som i arméfliken. Hela tecknet blir rött när de snart ger upp
- åt vilket håll de står: spetsen utanför ramen
- vad de gör: rundeln uppe till höger. De egna visar samma ikon som i arméfliken (kaffe, mat, skott, på väg, i strid), grannens bara det som syns på figurerna. Ringen är röd när någon av dem är låst i närstrid, efter samma regel som raden i arméfliken (`game/Ui/Locks.cs`)
- vilken siffra som väljer den, om den är sparad

Tecken som skulle hamna på varandra skjuts isär åt det håll grupperna står, och ett streck går till platsen. De växer fram ur gruppen på en femtedels sekund när kameran passerar 0,3 (0,36 på telefonen) och krymper tillbaka vid 0,315 (0,38). (Ändrat samma kväll på Arons ord: på datorn och plattan är gränsen 0,20 och 0,21, där kameran stannade förut. Se `docs/beslut.md`. Bilderna och talen här är från gränsen 0,30.) De går undan medan man bygger eller lägger stig.

**Kameran går så långt ut att hela kartan ryms.** Gränsen räknas ur kartan och fönstret (`game/View/Overview.cs`) och är aldrig närmare än förut: 0,087 på Slagfältet, 0,08 på Grannarna, 0,053 på Stora slaget och 0,044 på Hallonbacken i ett fönster på 1280 × 720.

![En order längst ut](bilder/overblicken_order.jpg)

**Orderna går som vanligt på tecknen:** klick, ruta, högerklick på mark och på fiender, kryssen där grupperna ska stå, siffrorna, Tab och R. Den fiende man pekar på med en grupp vald får en röd ram. R och ett andra tryck på siffran flyttar kameran, och det syns inte när hela kartan redan är i bild, så då får platsen en röd ring. Längst ut räknar rutan bara tecknen: den som ringar in tre tecken får de tre.

**På minikartan** gäller ordern platsen, aldrig ett tecken som råkar täcka den på den stora kartan. Där räknas bara de som står på punkten, som förut.

**Vad grannen har** står i rutan vid musen när man pekar på en av grannens grupper, på tecknet eller på en figur: "Räfsbrigaden, 18. Grannens. På gott humör." Orden följer stapelns färger: *På gott humör*, *Humöret har sjunkit* och *Ger snart upp*.

**Med Bara det man ser** har en främmande grupp ett tecken bara medan någon av oss ser den, och antalet och humöret räknas på dem som syns. Rutan vid musen och personens sida räknade förut alla i gruppen, också dem som ingen såg. Det är rättat.

![Telefonen](bilder/overblicken_telefonen.jpg)

**På telefonen** är tecknen 7 mm höga, och två fingrar går lika långt ut. Plattan har datorns storlek.

## Vad det kostar

`python tools/matspelet.py timme hela --mot <main>`, Hallonbacken (den största kartan, fyra gårdar, efter en timme), ingenting annat igång. "Före" bortom 0,2 är det gamla spelet med kameran ställd dit, för dit gick det inte att komma:

| inzoomning | ritade ting före | efter | ritanrop före | efter | spelets egen tid per bildruta före | efter |
| --- | --- | --- | --- | --- | --- | --- |
| 1,7 | 1 154 | 1 154 | 225 | 225 | 6,1 ms | 5,9 ms |
| 1,0 | 1 365 | 1 365 | 260 | 260 | 4,2 ms | 4,4 ms |
| 0,2 (gamla gränsen) | 5 303 | 5 324 | 1 734 | 1 730 | 5,0 ms | 5,2 ms |
| 0,15 | 6 277 | 6 297 | 1 961 | 1 956 | 5,3 ms | 5,4 ms |
| 0,1 | 9 461 | 5 982 | 3 084 | 1 937 | 6,7 ms | 5,3 ms |
| 0,044 (hela kartan) | 30 077 | 6 606 | 10 601 | 3 524 | 9,2 ms | 8,3 ms |

De tre första raderna är den bästa av tre varv, de andra ett varv. De två sista är mätta på slutkoden (744e4cc) mot `main` (c33f637), och de fyra första på en tidigare version. I tabellens varv är skillnaden på de gamla avstånden högst 0,2 ms åt endera hållet. 0,2 mättes om på slutkoden i ett enda varv: 4 525 ting på `main` och 4 540 här, 6,8 och 7,2 ms. Det är 0,4 ms, men två mätningar av samma bygge har skilt sig lika mycket (4,7 och 4,2 ms på 1,0), så det säger inget säkert.

### Så mycket som mest

Motorn kraschar när en bildruta ritar precis 32 768 ting. Den första versionen mättes bara i en match, frö 71 efter en timme (15 313), och det räckte inte: granskaren fick 22 700 i en svår match på natten i regn, 69 procent. Nu är det mätt i elva matcher, från den gamla gränsen och hela vägen ut, på dagen och på natten i regn. Alla utom den sista är på Hallonbacken, och datorn spelar alla gårdar:

| match | 0,2 | 0,15 | 0,1 | 0,076 | 0,053 | 0,044 |
| --- | --- | --- | --- | --- | --- | --- |
| frö 71, 60 min, dag | 4 544 | 5 689 | 5 492 | 6 267 | 7 301 | 6 655 |
| frö 71, 70 min, dag | 5 328 | 6 569 | 5 505 | 6 148 | 7 169 | 6 609 |
| frö 71, 120 min, dag | 5 729 | 7 223 | 5 719 | 6 261 | 7 173 | 6 606 |
| frö 71, 120 min, natt | 5 806 | 7 318 | 5 854 | 6 472 | 7 527 | 7 100 |
| frö 71, 170 min, natt | 6 091 | 7 615 | 5 970 | 6 582 | 7 319 | 6 862 |
| snabbstart och platser, 60 min, dag | 5 735 | 7 220 | 5 935 | 7 264 | 8 013 | 7 181 |
| svår, frö 1, 80 min, natt | 6 005 | 7 430 | 6 267 | 7 080 | 8 153 | 7 701 |
| svår, frö 2, snabbstart, 60 min, natt | 5 803 | 7 432 | 6 872 | 7 728 | 8 332 | 8 169 |
| lag, 60 min, natt | 4 580 | 6 101 | 6 621 | 7 542 | 8 049 | 7 042 |
| sikt, svår, frö 2, 70 min, natt | 5 592 | 7 003 | 5 737 | 6 254 | 6 533 | 5 772 |
| stora slaget, 1 min, natt | 2 614 | 3 015 | 3 784 | 4 223 | 2 080 | 1 715 |

Det mesta är 8 332, 25 procent av det motorn tål, och det är strax innan det sista steget i gallringen. Hela kartan är som mest 8 169. På den gamla gränsen ritar samma matcher upp till 6 091.

`python tools/matspelet.py utzoomat` gör om tabellen och faller om något går över en tredjedel (10 922). Det tar sex till tjugo minuter.

### Vad som inte ritas

Gallringen börjar på 0,15, utanför den gamla gränsen. Där försvinner det som ändå bara är några punkter högt, en bit i taget:

- **från 0,15:** vass, högt gräs och buskar, länkarna i vakthundens kedja och den mörka konturen runt figurerna.
- **mellan 0,12 och 0,088:** gårdens folk, djuren vid husen, varuhögarna, röken och det som rör sig på husen, med sina skuggor. Var och en försvinner vid sin egen inzoomning, så att det tunnas ut i stället för att slockna.
- **mellan 0,076 och 0,056:** förbandens figurer. Då är de bara sina tecken. På kartorna för två går kameran inte så långt, så där står de kvar.
- **på de största kartorna:** rader i åkern, och skogen i två steg, till vart fjärde träd. Kronorna går ihop ändå.

Husen, dörrarna, marken, vägarna, platserna, hallonen, plommonen, stenen och skrotet står alltid kvar, och den person man har valt.

![Hela Hallonbacken](bilder/overblicken_hela.jpg)

Kritstrecket runt snåret var ensamt över tiotusen ting på Grannarna och är enklare där ute.

## Datorn är som förut

Skärmbilder före och efter på 0,8, 0,4 och 0,32 (Slagfältet i strid) och 0,4 (Grannarna efter en timme) är lika på varje punkt, liksom marken på 0,2 utan gränssnitt. Efter gallringen är det mätt igen mot `main` (226078b), på 0,7 (Hallonbacken) och 0,32 (Grannarna) och på 0,2 utan gränssnitt: 0 punkter skiljer. Det första som skiljer är tecknen, från 0,3 och utåt.

## Så är det provat

Hela listan kördes efter gallringen, med allt till och med #294 inne (744e4cc). `dotnet test` och plattans klick gick på 54bea5b, och därefter har varken `sim/`, `net/` eller `data/` ändrats:

- `dotnet test -c Release`: 1 793 i `sim.tests` och 149 i `net.tests`, alla gröna. Bygget: 0 varningar.
- `slumpklick.py match`: 4 000 klick med platser på datorn och på telefonen, 4 000 på slagfälten på datorn och 2 500 med Bara det man ser. På 54bea5b också 4 000 på slagfälten på telefonen och 3 000 på plattan. 0 fel.
- `sidor` 57 och `sidor --telefon` 84 sidor, `grepp --telefon` 600 grepp, `pynt` och `vag`: 0 fel.
- `matspelet.py utzoomat`: högst 8 332 ting, gränsen är 10 922.
- `overblick` på plattan (Slagfältet), före #281: 0 fel av 41 prov.

Ett nytt prov, steget `overblick` i `--klicka` (`game/Scenes/TokenTrial.cs`), zoomar längst ut och klickar på varje tecken, ringar in alla, ger order på mark och på fiendens tecken, och mäter om något är för litet, ligger på ett annat eller visar en grupp som ingen ser. Sist kommer femton högerklick på minikartan, som ska ge samma order som utan tecken (`overblick:minikartan` är bara de). Det ingår i `slumpklick.py sidor`, och slumpklicken rullar nu ibland hela vägen ut. `siktprov` letar också efter tecken för grupper som ingen ser.

## Kvar

- I en trång närstrid med många grupper blir tecknen en stapel där platsen bara stämmer ungefär. Strecken visar vart de hör, men den som vill se vem som står intill vem får gå närmare.
- På Hallonbacken och Stora slaget syns inga figurer längst ut, bara tecknen. På kartorna för två finns förbanden kvar under dem som prickar.
- Husen har inga tecken. Vilka som är tagna eller hotade läser man fortfarande på minikartan, i larmen och på den röda ramen.
- Mätningen är gjord utan grafikkort. Antalet ting och ritanrop är säkra, men ritningens tid säger bara något om förhållandet. Ingen har provat på en riktig telefon.
