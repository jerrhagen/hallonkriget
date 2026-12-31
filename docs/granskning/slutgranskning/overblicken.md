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

Tecken som skulle hamna på varandra skjuts isär åt det håll grupperna står, och ett streck går till platsen. De växer fram ur gruppen på en femtedels sekund när kameran passerar 0,3 (0,36 på telefonen) och krymper tillbaka vid 0,315 (0,38). De går undan medan man bygger eller lägger stig.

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
| 0,1 | 9 783 | 7 373 | 2 887 | 1 948 | 5,2 ms | 5,1 ms |
| 0,044 (hela kartan) | 29 685 | 15 313 | 10 120 | 4 676 | 9,1 ms | 8,5 ms |

De tre första raderna är den bästa av tre varv, de andra ett varv. På de gamla avstånden är skillnaden högst 0,2 ms åt endera hållet, och två mätningar av samma bygge skilde sig mer än så (4,7 och 4,2 ms på 1,0).

Motorn kraschar vid 32 768 ting i en bildruta, så utan gallringen hade hela Hallonbacken legat farligt nära. Nu är det mindre än hälften. Bildernas minne är detsamma.

Bortom den gamla gränsen gallras det som ändå bara är några punkter högt: vass, högt gräs och buskar, den mörka konturen runt figurerna, och på de största kartorna rader i åkern och vartannat träd i skogen. Hallonen, plommonen, stenen och skrotet står kvar. Kritstrecket runt snåret var ensamt över tiotusen ting på Grannarna och är enklare där ute.

## Datorn är som förut

Skärmbilder före och efter på 0,8, 0,4 och 0,32 (Slagfältet i strid) och 0,4 (Grannarna efter en timme) är lika på varje punkt, liksom marken på 0,2 utan gränssnitt. Det första som skiljer är tecknen, från 0,3 och utåt.

## Så är det provat

Hela listan kördes på slutkoden, 611f344, med #279, #281, #283 och #284 inne:

- `dotnet test -c Release`: 1 760 i `sim.tests` och 149 i `net.tests`, alla gröna. Bygget: 0 varningar.
- `slumpklick.py match`: 4 000 klick med platser på datorn och på telefonen, 4 000 på slagfälten på båda, 3 000 på plattan och 2 500 med Bara det man ser. 0 fel.
- `sidor` 57 och `sidor --telefon` 84 sidor, `grepp --telefon` 600 grepp, `pynt`: 0 fel.
- `overblick` på plattan (Slagfältet), före #281: 0 fel av 41 prov.

Ett nytt prov, steget `overblick` i `--klicka` (`game/Scenes/TokenTrial.cs`), zoomar längst ut och klickar på varje tecken, ringar in alla, ger order på mark och på fiendens tecken, och mäter om något är för litet, ligger på ett annat eller visar en grupp som ingen ser. Sist kommer femton högerklick på minikartan, som ska ge samma order som utan tecken (`overblick:minikartan` är bara de). Det ingår i `slumpklick.py sidor`, och slumpklicken rullar nu ibland hela vägen ut. `siktprov` letar också efter tecken för grupper som ingen ser.

## Kvar

- I en trång närstrid med många grupper blir tecknen en stapel där platsen bara stämmer ungefär. Strecken visar vart de hör, men den som vill se vem som står intill vem får gå närmare.
- Figurerna finns kvar under tecknen. Längst ut är de prickar.
- Husen har inga tecken. Vilka som är tagna eller hotade läser man fortfarande på minikartan, i larmen och på den röda ramen.
- Mätningen är gjord utan grafikkort. Antalet ting och ritanrop är säkra, men ritningens tid säger bara något om förhållandet. Ingen har provat på en riktig telefon.
