# Överblicken: att läsa läget och ge order på långt håll

31 december 2026. Arons bror tyckte att det var svårt att få en överblick av allt som händer överallt, och att trupperna var lite svåra att styra. Det här steget gäller hur det ser ut och går att styra med kameran långt ut.

Samma kväll flyttade Aron gränsen: på datorn och plattan tar tecknen över först på 0,20, där kameran stannade förut, så att slaget går att se utzoomat som det alltid har gjort. Telefonen har kvar 0,36. Bilderna och talen här gäller den gränsen, om inget annat står.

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

**Varje grupp är ett tecken** när kameran är längre ut än 0,20, både de egna och grannens (`game/Ui/GroupTokens.cs`). Tecknet är lika stort på skärmen hur man än zoomar, sitter där gruppen är, och säger:

- vems den är: ramen har gårdens färg, och en fiendes tecken har avskurna hörn, så att det inte hänger på färgen
- vilket förband det är och hur många, som i arméfliken
- humöret, med samma stapel och färger som i arméfliken. Hela tecknet blir rött när de snart ger upp
- åt vilket håll de står: spetsen utanför ramen
- vad de gör: rundeln uppe till höger. De egna visar samma ikon som i arméfliken (kaffe, mat, skott, på väg, i strid), grannens bara det som syns på figurerna. Ringen är röd när någon av dem är låst i närstrid, efter samma regel som raden i arméfliken (`game/Ui/Locks.cs`)
- vilken siffra som väljer den, om den är sparad

Tecken som skulle hamna på varandra skjuts isär åt det håll grupperna står, och ett streck går till platsen. De växer fram ur gruppen på en femtedels sekund när kameran går längre ut än 0,20 (0,36 på telefonen) och krymper tillbaka vid 0,21 (0,38). Emellan står det kvar som det var, så att inget blinkar: med hjulet ett hack ut och ett in, fem gånger över gränsen, tändes tecknen en enda gång. På alla kartor i ett fönster på 1280 × 720 går kameran längre ut än 0,20, så tecknen finns överallt. De går undan medan man bygger eller lägger stig.

### De som är ensamma

![De ensamma, förut och nu](bilder/overblicken_ensamma.jpg)

Först såg alla som inte är en grupp likadana ut: en liten ruta med en liten figur. Sixten och Major hade inget tecken alls. Nu är formen olika, och den syns innan man hinner läsa bilden:

- **Algot och Holger** är en rund medaljong med ansiktet i en guldring, lite större än de andra ensamma. Inget annat med ett humör är runt.
- **Katapulten, Ångpiskan, Grållen och höskrindan** har en större bild och två hjul under lappen.
- **Rosa** har samma stora bild och inga hjul.
- **Sixten och Major** är ett litet runt porträtt utan stapel och spets. Ett tryck väljer den egna, som på porträttet i hörnet. De får sin plats sist: den lediga som ligger närmast där de står, också i sidled. På ett slagfält går de inte att skicka, och där har de inget tecken.

Fiendens har avskurna hörn också när de är runda: de blir åttkanter.

### Under larmen

![Larmen, förut och nu](bilder/overblicken_larmen.jpg)

Larmraderna låg över tecknen högst upp på kartan. Nu skjuts tecknen ner under dem, som de gör för varandra, och ett streck går till platsen. Raden behåller sin bredd, för den som läser ett larm behöver hela meningen. Samma sak gäller lapparna om snåret och platsen uppe till höger. Vid sidorna går tecknen däremot in under panelen, som kartan gör. När larmet är borta går tecknen tillbaka.

**Kameran går så långt ut att hela kartan ryms.** Gränsen räknas ur kartan och fönstret (`game/View/Overview.cs`) och är aldrig närmare än förut: 0,087 på Slagfältet, 0,08 på Grannarna, 0,053 på Stora slaget och 0,044 på Hallonbacken i ett fönster på 1280 × 720.

![En order längst ut](bilder/overblicken_order.jpg)

**Orderna går som vanligt på tecknen:** klick, ruta, högerklick på mark och på fiender, kryssen där grupperna ska stå, siffrorna, Tab och R. Den fiende man pekar på med en grupp vald får en röd ram. R och ett andra tryck på siffran flyttar kameran, och det syns inte när hela kartan redan är i bild, så då får platsen en röd ring. Längst ut räknar rutan bara tecknen: den som ringar in tre tecken får de tre.

**På minikartan** gäller ordern platsen, aldrig ett tecken som råkar täcka den på den stora kartan. Där räknas bara de som står på punkten, som förut.

**Vad grannen har** står i rutan vid musen när man pekar på en av grannens grupper, på tecknet eller på en figur: "Räfsbrigaden, 18. Grannens. På gott humör." Orden följer stapelns färger: *På gott humör*, *Humöret har sjunkit* och *Ger snart upp*.

**Med Bara det man ser** har en främmande grupp ett tecken bara medan någon av oss ser den, och antalet och humöret räknas på dem som syns. Rutan vid musen och personens sida räknade förut alla i gruppen, också dem som ingen såg. Det är rättat.

![Telefonen](bilder/overblicken_telefonen.jpg)

**På telefonen** är tecknen minst 7 mm höga, och två fingrar går lika långt ut. Plattan har datorns storlek.

### Telefonens gräns: ett förslag

![Ett slag på telefonen, utan och med tecken](bilder/overblicken_telefonens_grans.jpg)

Samma bildruta av samma slag på 2424 × 1080 med tecknen avslagna och påslagna. Gränsen är inte ändrad, det är Arons val.

- På 0,40 går det att se vem som är vem utan tecken, och de skymmer mer än de ger.
- På 0,36, där de kommer i dag, gäller nästan samma sak. Figurerna är ungefär lika stora i handen som på 0,40.
- På 0,30 är figurerna små men slaget går fortfarande att läsa: färgen, linjen och vem som står var. Förbandens namn och antal gör det inte.

Förslaget är **0,30 ut och 0,315 in**. Då får slaget synas ett steg till, som på datorn. Hela vägen till 0,20 är för långt på en telefon: figurerna är då en dryg millimeter höga. Det är två tal i `game/View/Overview.cs`.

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

Tabellen är från gränsen 0,30, då tecknen också ritades på 0,2. De tre första raderna är den bästa av tre varv, de andra ett varv. De två sista är mätta på slutkoden (744e4cc) mot `main` (c33f637), och de fyra första på en tidigare version. I tabellens varv är skillnaden på de gamla avstånden högst 0,2 ms åt endera hållet. 0,2 mättes om på slutkoden i ett enda varv: 4 525 ting på `main` och 4 540 här, 6,8 och 7,2 ms. Det är 0,4 ms, men två mätningar av samma bygge har skilt sig lika mycket (4,7 och 4,2 ms på 1,0), så det säger inget säkert.

### Så mycket som mest

Motorn kraschar när en bildruta ritar precis 32 768 ting. Den första versionen mättes bara i en match, frö 71 efter en timme (15 313), och det räckte inte: granskaren fick 22 700 i en svår match på natten i regn, 69 procent. Nu är det mätt i elva matcher, från den gamla gränsen och hela vägen ut, på dagen och på natten i regn. Alla utom den sista är på Hallonbacken, och datorn spelar alla gårdar:

| match | 0,3 | 0,25 | 0,2 | 0,15 | 0,1 | 0,076 | 0,053 | 0,044 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| frö 71, 60 min, dag | 3 192 | 3 815 | 4 519 | 5 658 | 5 517 | 6 261 | 6 889 | 6 362 |
| frö 71, 70 min, dag | 3 559 | 4 197 | 5 332 | 6 563 | 5 595 | 6 184 | 7 265 | 6 780 |
| frö 71, 120 min, dag | 3 589 | 4 432 | 5 706 | 7 166 | 5 693 | 6 262 | 7 199 | 6 604 |
| frö 71, 120 min, natt | 3 634 | 4 509 | 5 794 | 7 261 | 5 822 | 6 473 | 7 553 | 7 098 |
| frö 71, 170 min, natt | 3 565 | 4 486 | 6 080 | 7 628 | 6 018 | 6 594 | 7 300 | 6 878 |
| snabbstart och platser, 60 min, dag | 3 779 | 4 259 | 5 558 | 6 926 | 5 993 | 6 501 | 7 785 | 7 455 |
| svår, frö 1, 80 min, natt | 4 242 | 5 027 | 6 122 | 7 661 | 6 684 | 7 190 | 7 917 | 7 390 |
| svår, frö 2, snabbstart, 60 min, natt | 3 765 | 4 560 | 5 790 | 7 332 | 6 797 | 7 977 | 8 017 | 7 719 |
| lag, 60 min, natt | 3 128 | 3 867 | 4 769 | 6 239 | 6 557 | 6 833 | 7 702 | 6 827 |
| sikt, svår, frö 2, 70 min, natt | 4 034 | 4 802 | 5 632 | 7 046 | 5 772 | 6 168 | 6 466 | 5 845 |
| stora slaget, 1 min, natt | 2 140 | 2 221 | 2 508 | 3 013 | 3 756 | 4 206 | 2 085 | 1 721 |

Det mesta är 8 017, 24 procent av det motorn tål, och det är strax innan det sista steget i gallringen. Hela kartan är som mest 7 719. Mätt om efter #316, #318, #319 och #320, som ändrar matcherna lite: högst 8 213, 25 procent.

**Från 0,30 till 0,20 är det som i 0.9.1.** Spelet strax före överblicken (2d5ddac2) och överblicken med den nya gränsen (50e83078 med dagens `Overview.cs`) ritar exakt lika många ting i alla elva matcherna på 0,3, 0,25, 0,21 och 0,2, som mest 6 247. Gallringen börjar först på 0,15 och behövde inte flyttas: mellan 0,20 och 0,15 är allt kvar under tecknen.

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

Med den nya gränsen är skärmbilden med hela gränssnittet lika på varje punkt från 0,36 till och med 0,20. Slagfältet i strid jämfördes i sju steg med hjulet (0,36 till 0,203) och på exakt 0,20, och Grannarna efter fyrtio minuter på 0,20. Jämförelsen är gjord två gånger: spelet strax före överblicken mot överblicken, och `main` (5df343ff) mot det här steget. Det första som skiljer är tecknen, utanför 0,20.

De nya tecknen kostar inget som går att mäta. `matspelet.py hela --varv 3` mot `main` (4dc483f5): lika många ting på 0,2 och högst fem till längst ut, och ritningen tar 1,00 gånger så lång tid på 0,2 och 1,01 längre ut. Spelets egen tid är 1,7 ms på 0,2, som förut, och 4,1 mot 3,7 ms med hela kartan i bild.

## Så är det provat

Andra omgången, med gränsen 0,20, de ensammas tecken och larmen:

- `dotnet test -c Release`: 2 004 i `sim.tests` och 187 i `net.tests`, alla gröna. Bygget: 0 varningar.
- Efter granskningen, på slutkoden med `main` till och med 4dc483f5: `slumpklick.py match` med 10 000 klick med platser på datorn och 6 000 vardera på slagfälten, telefonen, plattan och med Bara det man ser. `sidor` 61 och `sidor --telefon` 88 sidor, som båda innehåller `overblick`, `grepp --telefon` 600 grepp, `pynt` och `vag`. 0 fel.
- Skärmbilden är lika på varje punkt mot `main` från 0,36 till 0,203, på Slagfältet i strid och på Grannarna med platser.
- `overblick` provar nu också att inget tecken ligger under ett larm eller lappen om snåret, och att ett tryck på den egna Sixten eller Major väljer honom. `siktprov` letar efter tecken för Sixten och Major hos en granne som ingen ser.

Det proven hittade:

- Granskaren såg att Sixtens tecken blev liggande på Algots när larmen stängde vägen uppåt. I 24 lägen på Hallonbacken med två larm hände det Sixten eller Major i 14, och nu i inget. Tre lägen med larm ligger i `sidor`, varav ett där den gamla koden faller.
- `siktprov` frågade efter Sixten och Major på samma sätt som tecknet självt och kunde aldrig slå larm. Nu räknar det ur `Eyesight` när de syntes sist. Det är provat med ett fel som lades dit med flit.
- När den sista i en grupp gav upp låg gruppens tecken kvar i högst en femtedels sekund, tills lapparna lästes om. Den som gav upp var på väg hem och syntes hela tiden, så ingenting avslöjades. Det har varit så sedan överblicken kom (#286), och slumpklicken fann det en gång. Nu är tecknet borta i samma bildruta, och `siktprov` ser efter i varje bildruta i stället för bara när steget görs. En grupp som går ur sikte tappade redan sitt tecken i samma tick (25 av 25).
- `overblick` tryckte ibland fel när larmen gick bort mellan siktet och trycket, eller när berättarens remsa kom fram där. Det var provets fel, och det väntar nu tills tecknen ligger still.
- Höskrindans första bild blev kvar i minnet när den fick sin bredare.
- Sixten och Major fick tecken på slagfälten, där de bara sitter vid sidan av.
- En larmrad som bröts på två rader var högre än skärmen de första 13 bildrutorna (1 044 punkter, nu 133). Felet är från #295. På telefonen gick knapparna vid ett husbygge sönder av det, och tecknen hade hoppat ut ur bild.

Första omgången, före #286: hela listan kördes efter gallringen, med allt till och med #294 inne (744e4cc). `dotnet test` och plattans klick gick på 54bea5b, och därefter har varken `sim/`, `net/` eller `data/` ändrats:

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
