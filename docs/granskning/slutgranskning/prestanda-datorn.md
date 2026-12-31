# Prestandan på datorn: en lång väg, och många runt torpet

31 december 2026. Arons bror spelade 0.9.1 på en stationär dator som inte är ny och skrev: "Det lagga lite när jag drog för mycket väg och det sprang för många pysslingar runtomkring torpet." Det här är de två sakerna, mätta och till en del rättade. Surfplattan och prestandan i stort granskas för sig.

## Kort

- **Vägen var ett riktigt fel, och det är rättat.** Snörena över alla planerade rutor ritades om i varje bildruta så länge de låg kvar, också långt efter att man hade släppt. Med 80 rutor blev varje bildruta nästan dubbelt så dyr (1,9 till 3,4 ms), och det höll i sig tills vägen var trampad. Nu ritas de bara när något ändras, och en utlagd väg kostar nästan inget.
- **En lång väg kunde krascha spelet.** Motorn kraschar när en bildruta ritar precis 32 768 ting. 80 rutor grus i paus gav 32 370, och att riva 160 rutor i paus 73 979. Den som drog en så lång väg passerade alltså gränsen, och det var slumpen som avgjorde om någon bildruta hamnade precis på den. Nu är det omkring 2 200 och 700. Ett nytt prov, `python tools/slumpklick.py vag`, faller om det går över en fjärdedel av gränsen.
- **Trängseln är i stort sett som förut.** Tre onödiga saker är borta, och nära torpet är de tunga bildrutorna omkring en åttondel lättare. På långt håll går det inte att mäta någon säker skillnad. Det finns ingen enskild bov kvar i spelets kod: 431 personer kostar 1,2 ms i ett steg. **Jag kan inte lova att brorsan märker något där.**
- **Hantlangarna letar inte dyrt.** 80 planerade rutor gör inte simuleringen långsammare. Inget i `sim/` är ändrat.

## Vad som är mätt och vad som är en slutsats

Allt är mätt i en molndator med fyra kärnor och utan grafikkort. Talen är tiden för C#-koden och det motorn gör på processorn i en bildruta, med ritningen avstängd medan det mäts. **Hur lång tid ett grafikkort tar har jag inte mätt**, och inte heller brorsans dator. Det som går att lita på är förhållandet mellan före och efter i samma körning.

Slutsatser, alltså inte mätta:

- En äldre dator är kanske två till tre gånger långsammare på en tråd. Då tog en bildruta med 80 rutor väg 7 till 10 ms av de 16,7 som finns vid 60 bilder i sekunden, före grafikkortet, och bildrutorna där simuleringen tar ett steg 11 till 16. Det stämmer med att det "laggade lite". Nu är det 4 till 6 och 7 till 11.
- I trängseln tar de tunga bildrutorna då 12 till 19 ms, tio gånger i sekunden, både före och efter. Det är på gränsen. Matchen i mätfallet är stor, 431 på kartan; en snabbstart på `grannarna` hade 181 efter 40 minuter.
- Brorsan nämnde vägen och pysslingarna i samma mening. En lång väg som låg utlagd gjorde varje bildruta dyrare tills den var trampad, också när man tittade på något annat, så en del av det som kändes som trängsel kan ha varit vägen. Är det fortfarande trögt med mycket folk kan det vara grafikkortet, som jag inte kan mäta här.
- Ritanropen kostar mest på ett gammalt grafikkort med gammal drivrutin. Vägen gick från 896 till 438 av dem i paus. Det bör märkas mer där än i talen här.

## Mätfallen

Mätningen är steg i `--klicka` (`game/Scenes/FrameTimes.cs`): `tider:namn` börjar en ny del och `tider:slut` skriver ut. `tider:rita:namn` ritar också bilden på riktigt och räknar ting och ritanrop. `dra:@x,y-@x,y*steg` drar med musen över kartans rutor, och ett `_` sist håller kvar knappen. Bygg först med `dotnet build game --no-incremental -p:Optimize=true` och kör inget annat samtidigt.

**Låt matchen gå 1 500 bildrutor innan mätningen börjar** (`v1500`). Jag började med 120 och fick då en trängsel som kostade dubbelt så mycket och en vinst på en fjärdedel. Det mesta var .NET som inte hade översatt koden färdigt, och gården som fylldes i utanför bilden. `DOTNET_GCgen0size=0x800000` ger skräpsamlaren en vanlig dators gräns i stället för serverns (`docs/beslut.md`, Prestanda).

Vägdraget, 80 rutor:

```
xvfb-run -a -s "-screen 0 1280x720x24" $GODOT --path game --audio-driver Dummy --rendering-driver opengl3 --fixed-fps 60 --resolution 1280x720 -- \
  --utan-gomt --karta=grannarna --fro=1958 --spola=30 --dator --zoom=0.35 --kamera=31,34 --timme=12 --regn=0 --tatt \
  --klicka="tider:varm;v1500;Q;tider:innan;v120;tider:drag;dra:@24,31-@43,31-@43,33-@24,33-@24,35-@43,35-@43,37-@24,37*400_;tider:hall;v60;tider:slapp;upp:@24,33;v30;tider:efter;v300;tider:slut;v1;slut"
```

Lägg till `Space;` före `Q` för paus och byt `Q` mot `G` för grus.

Trängseln vid torpet: 431 på kartan, 111 av dem torpets, i en match som har gått i 100 minuter. `--zoom=0.35` är långt håll och `--zoom=1.2` nära:

```
xvfb-run -a -s "-screen 0 1280x720x24" $GODOT --path game --audio-driver Dummy --rendering-driver opengl3 --fixed-fps 60 --resolution 1280x720 -- \
  --utan-gomt --karta=hallonbacken --fro=71 --spola=100 --bara-bodarna --dator --lager=torpet --zoom=0.35 --timme=12 --regn=0 --tatt \
  --klicka="tider:varm;v1500;tider:folket;v600;tider:slut;v1;slut"
```

Hantlangarna och vägen i simuleringen: `dotnet run --project sim.cli -c Release -- prestanda vag grannarna 80 --fro=1958`

Med `--spola=30` behövs `--dator`, annars är gården tom.

## Före och efter

Före är `main` med bara mätstegen tillagda, efter är den här grenen. Båda är körda turvis, två gånger var, och talen är medeltal av de två. Millisekunder per bildruta.

### Vägdraget, 80 rutor

| Del | Före | Efter |
|---|---|---|
| innan man börjar | 1,88 | 1,81 |
| medan man drar | 3,52 | 2,85 |
| knappen nere, stilla | 3,44 | 2,04 |
| i ögonblicket man släpper | 3,82 | 2,09 |
| efter att man har släppt | 3,42 | 2,03 |
| efter, bildrutor med ett steg i simuleringen | 5,26 | 3,72 |

Den värsta enskilda bildrutan medan man drar är som förut (11 till 12 ms före, 9 till 12 efter).

### I paus

Där väntar allt på att få bli till. En körning med 160 rutor och två med 80:

| | Före, 80 | Efter, 80 | Före, 160 | Efter, 160 |
|---|---|---|---|---|
| innan | 1,04 | 1,06 | 0,86 | 0,88 |
| stig, medan man drar | 2,49 | 1,96 | 4,59 | 2,46 |
| stig, stilla | 2,80 | 1,13 | 4,94 | 1,31 |
| grus, medan man drar | 3,04 | 2,32 | 5,85 | 2,80 |
| grus, stilla | 2,92 | 1,02 | 5,30 | 0,91 |
| river, medan man drar | | | 4,67 | 2,95 |
| river, stilla | | | 2,40 | 1,20 |

Ritade ting i en bildruta. Gränsen är 32 768, och i provet en fjärdedel av den, 8 192:

| | Före | Efter |
|---|---|---|
| utan väg | 713 | 713 |
| 80 rutor grus, i slingor med mellanrum | **32 370** | 2 285 |
| 160 rutor stig, tätt | 3 624 | 2 201 |
| 160 rutor grus, tätt | **17 088** | 2 202 |
| 160 rutor rivs | **73 979** | 714 |

Av de 2 200 är 1 500 stigverktygets egna märken och beror inte på hur lång vägen är.

### Trängseln

| | Före | Efter |
|---|---|---|
| långt håll, alla bildrutor | 3,83 | 3,99 |
| långt håll, bildrutor med ett steg i simuleringen | 6,54 | 6,19 |
| nära, alla bildrutor | 3,02 | 2,88 |
| nära, bildrutor med ett steg i simuleringen | 5,64 | 4,91 |

Två körningar av samma sak skiljer sig med upp till 0,6 ms. Bara den sista raden är säkert bättre.

### Matchens början

De första sekunderna efter att en match har öppnats, mätt efter 120 bildrutor, är dyrare: 7,3 ms i medel på långt håll före och 6,4 efter, och 12,7 och 9,4 i de tunga bildrutorna. Där gör rättningarna alltså nytta. Men det färdiga spelet är förkompilerat (`PublishReadyToRun`), så hos en spelare är början troligen lindrigare än här. Jag har inte mätt ett exporterat paket.

Skräpsamlaren gick sex gånger på tio sekunder i trängseln och stod i vägen omkring 3 ms varje gång, lika före och efter. Det är inget som märks.

### Hela spelet

`python tools/matspelet.py --mot` en kopia av `main`, bästa varvet av varje. `ihop` är hela kostnaden utom ritningen, i millisekunder:

Den här mätningen har 120 bildrutors uppvärmning, som verktyget alltid har haft.

| Vy | ihop, före | ihop, efter | 99 %, före | 99 %, efter |
|---|---|---|---|---|
| menyn | 0,2 | 0,1 | 0,3 | 0,3 |
| ny match | 2,4 | 2,3 | 7,0 | 6,6 |
| efter en timme, nära | 4,1 | 3,8 | 11,6 | 9,5 |
| efter en timme, mellan | 3,0 | 2,8 | 8,6 | 8,5 |
| efter en timme, långt håll | 3,5 | 3,4 | 8,8 | 8,7 |
| efter två timmar, nära | 4,5 | 4,2 | 10,4 | 9,0 |
| efter två timmar, långt håll | 4,1 | 3,9 | 11,0 | 9,9 |

Ingen vy är sämre i medel. Den värsta enskilda bildrutan är som förut (109,8 och 113,3 ms efter två timmar, nära). Det stämmer med det som redan står i `docs/beslut.md` om skräpsamlaren på en server med stort cacheminne: i en egen körning kom ett lika långt hack i en bildruta där ingen fil lästes, i den enda skräpsamlingen. Med en vanlig dators gräns var den värsta bildrutan i trängseln 8 till 13 ms. Minnet varierar några procent åt båda hållen.

### Simuleringen

En minut från minut 30, bästa av tre varv, mikrosekunder per tick:

| | Medel | 99 % | Värst |
|---|---|---|---|
| utan väg | 25 | 111 | 330 |
| med 80 planerade rutor | 24 | 105 | 329 |

Skillnaden är slump. Efter minuten var 75 av de 80 rutorna kvar, så hantlangarna hade vägen att leta i hela tiden. Mätningen säger inget om en gård med många fler lediga hantlangare än datorns.

## Vad som var dyrt, och vad som är rättat

Raderna gäller `main` vid `330280f`, utan den här grenen.

- **Snörena ritades om i varje bildruta** (`game/Ui/MapOverlay.cs:172` letade igenom kartan efter planerade rutor, `:186` och `:216` ritade varje pinne och snöre som ett eget ritanrop). Nu ligger de på ett eget lager, `game/Ui/StakedOut.cs`, som ritas om bara när en ruta kommer till eller försvinner, och i ett svep. Kritstrecken runt gruset likadant.
- **Det som väntar i paus räknades kvadratiskt** (`PathsLeft` i `game/Ui/Waiting.cs:65`): för varje ruta söktes alla de andra igenom, flera gånger per bildruta. Nu räknas det en gång per ändring.
- **Kryssen över det som rivs i paus** var hundra ting per ruta (`Mark` i `game/Ui/MapOverlay.cs`). De ligger nu på samma yta som vägen. Spåret efter pekaren ritas i ett svep.
- **Folk som går i led frågade alla på kartan** (`InCompany` i `game/View/PersonView.cs:436`, och samma sak för den som hamrar): varje person gick igenom varje person. Nu vet `WorldView.PeopleOn` vilka som står på en ruta. I en varm match var det billigt också förut, men det växte med kvadraten på folket.
- **Växterna som viker undan frågade motorn om sitt material** för varje växt nära varje person (`game/View/Undergrowth.cs`). Nu jämförs platsen först.
- **Folket långt utanför bilden ställdes på marken** i varje bildruta (`game/View/Relief.cs:140`). Nu hoppas de över tills de närmar sig.
- **En docka kunde begära att få ritas om flera gånger i samma bildruta** (`game/View/Klippdocka.cs`). Nu en gång.
- **Småsaker som frågade motorn i onödan i varje bildruta:** husens synlighet, lamporna, varuhögarna, redskapet i handen och minikartans prickar.

## Är bilden densamma?

Sexton bilder före och efter, med samma klockslag, väder och frö: mitt i ett drag, efter, grus, båda i paus på närmare håll, en väg som rivs och en ny som dras bredvid, folket tre gånger, ett hus och en väg som väntar, platserna med ring och skylt, en kväll med lamporna tända och en gård med regeln Bara det man ser.

- **Fem är lika punkt för punkt**: huset som väntar i paus, platserna med och utan ring, kvällen och Bara det man ser.
- **De elva andra skiljer sig i 2 till 84 punkter av 921 600, och aldrig mer än 1 steg av 255.** Alla ligger på snören, kritstreck och kryss. Strecken är desamma, men ritade i ett svep avrundar rastreringen en och annan kantpunkt annorlunda. Det går inte att se, men det är inte bokstavligt noll, som uppdraget bad om.
- Folket är lika punkt för punkt.

Bilderna är tagna med en programvara som ritar i stället för ett grafikkort.

## Andra steget: gärdsgården, och allt annat som ritas sak för sak

Granskningen av vägen hittade samma fel i gärdsgården: 80 rutor i paus gav 99 836 ting, tre gånger det motorn tål. Orsaken satt i `Chalk`, som all krita på kartan går genom: varje mjukt streck blir ett par dussin ting. Därför är den rättad där, och inte bara för gärdsgården. Före är som det var när vägen var rättad. Gränsen för motorn är 32 768, och provet faller vid 8 192.

| Vad spelaren gör | Ting före | Ting efter |
|---|---|---|
| Gärdsgård, 80 rutor i paus | 99 836 | 917 |
| Gärdsgård, 160 rutor i paus | 186 750 | 1 035 |
| Gärdsgård, 80 rutor när spelet går | 6 930 | 813 |
| Gärdsgård, 160 rutor som ska rivas, i paus | 183 146 | 879 |
| 18 bodar som väntar i paus | 44 390 | 890 |
| Husen i en färdig gård ska rivas, i paus | 19 837 | 793 |
| Alla 24 grupperna valda, 216 personer | 17 442 | 5 157 |
| En grupp vald och hallonsnåret i bild (grannarna) | 11 978 | 882 |
| Detsamma på hallonbacken, där snåret är större | 17 486 | 1 494 |
| 192 soldater slåss i snåret, de egna valda | 16 487 | 5 196 |
| Algot vald, med valet Platser | 18 051 | 722 |
| Skogshuggarkojan i handen, med cirkel och kryss | 10 138 | 892 |

Staketet ger samma tal som gärdsgården, på en enhet när. Av de 5 157 är 5 075 figurerna själva. Tomt på kartan är omkring 730.

- **Kritan** (`Chalk`) ritar alltid i ett svep. Det gäller också det som skrivs i framtiden.
- **Gärdsgårdar och staket som väntar**, och ramen runt det som ska rivas, ligger på vägarnas yta (`StakedOut`) och ritas om bara när något ändras.
- **Strecket runt hallonsnåret** är framme så fort en grupp är vald eller någon håller snåret, alltså i vanligt spel. Det ligger också på en egen yta (`KeptInk`) och ritas om när det byter färg eller tjocklek.
- **Ringarna under valda soldater** (`Underfoot`) är en form som ställs ut under var och en. Ett svep räckte inte: då fick motorn alla hörn på nytt i varje bildruta, och det blev 1,3 ms dyrare än förut.

Tid för en bildruta i en varm match, medel i ms, utan ritandet som i resten av rapporten:

| | Före | Efter |
|---|---|---|
| Gärdsgård 80 rutor, ligger kvar i paus | 3,1 | 1,5 |
| Gärdsgård 160 rutor, ligger kvar i paus | 5,7 | 1,0 |
| Medan man drar 160 rutor | 3,6 | 3,4 |
| 24 grupper valda | 6,2–7,3 | 2,2–2,5 |
| Huset i handen | 1,4 | 1,7 |
| Algots räckvidd | 1,6 | 2,2 |
| 18 bodar väntar | 2,3 | 3,0 |

De tre sista ser dyrare ut, men här är ritandet avstängt, och det är där tusentals ting kostar. Med ritandet på, i ett litet fönster så att bildpunkterna inte väger, är de billigare: huset i handen 21,0 mot 18,0 ms, räckvidden 20,9 mot 16,3 och bodarna 33,8 mot 23,1. Varje tal är en enda körning, i en dator utan grafikkort.

**Det som märks i vanligt spel** är en vald grupp med snåret i bild. Medel av fem varv, växelvis, i en varm match medan spelet går:

| | Före | Efter |
|---|---|---|
| Koden, utan ritandet | 1,84 ms | 1,32 ms |
| Detsamma i de bildrutor där simuleringen går ett steg | 3,07 ms | 2,46 ms |
| Med ritandet på, i ett litet fönster | 24,3 ms | 20,4 ms |

Utan någon vald grupp är det lika före och efter: 1,17 ms. Strecket kostade alltså 0,7 ms i koden och ungefär 4 ms när det också ritades, och nu omkring 0,2 i koden. Det kan vara en del av det Arons bror kände, men bara när han hade soldater valda nära snåret.

**Bilden:** kritan skiljer sig med högst 1 steg av 255, som förut. Snårets streck är jämfört på dagen, natten, i regn, med Bara det man ser, i telefonens storlek och i alla tre färgerna. Ringarna under soldaterna skiljer sig med högst 4, utom två punkter i en bild på långt håll (8 till 47). Fötternas bredd avrundas till en åttondels enhet, och en form sparar sina färger med åtta bitar. En skillnad till: en gärdsgård som väntar ligger nu alltid ovanpå ett hus som väntar, också om huset gavs sist.

Provet `slumpklick.py vag` gör allt i den första tabellen och tar tre minuter. Det räknar ting och ser inte om något saknas i bild. Ett första försök med ringarna gav bra tal medan alla ringar försvann på nära håll, och det syntes bara när bilderna jämfördes.

Det som ligger närmast gränsen nu är figurerna själva, omkring tjugo ting var. 432 stycken gav drygt 10 000, så det skulle krävas omkring 1 400 i bild på en gång.

## Tredje steget: muren medan man drar, och torpet fullt av folk

Mätt den 31 december på kvällen, mot `main` vid `5df343ff`.

### Muren

Granskningen av andra steget hittade en skevhet: en lång mur i paus var billig när den låg där, men tyngre medan man drog. Allt som väntade ritades om för varje ny ruta. Nu har varje slag sin egen yta (`game/Ui/StakedOut.cs`), och murarna, kryssen och det som ska rivas läggs till ett och ett. Allt ritas om först när något försvinner eller byter plats.

160 rutor gärdsgård i paus, medan man drar, i ms. Medel av fem varv, växelvis:

| | Före andra steget | Efter andra steget | Nu |
|---|---|---|---|
| medel | 4,9 | 4,1 | 2,6 |
| 99 av 100 bildrutor under | 9,0 | 11,0 | 6,6 |
| den värsta | 11,4 | 12,3 | 10,2 |

Att dra 160 rutor väg, och sedan grus på den, är ungefär som på `main` (tre varv): 99 av 100 under 5,4 ms för vägen mot 6,0, och 6,4 för gruset mot 6,7.

### Torpet fullt av folk

En sen match på `grannarna` (frö 8, 95 minuter, 115 egna och 107 hos grannen) med 72 räfsare till runt husen: 187 egna, 294 på kartan. Matchen går i vanlig fart. Räfsarna står still och de andra arbetar och går. Medel av fem varv, växelvis, utan ritandet:

| | Före | Nu |
|---|---|---|
| `--zoom=0.25`, hela torpet i bild | 3,89 | 3,29 |
| samma, bildrutor med ett steg i simuleringen | 5,93 | 5,01 |
| samma, 99 av 100 under | 8,7 | 7,8 |
| `--zoom=0.35` | 3,58 | 3,30 |
| samma, bildrutor med ett steg i simuleringen | 5,43 | 4,94 |
| samma, 99 av 100 under | 7,9 | 8,0 |
| `--zoom=1`, nära (fyra varv efter) | 2,80 | 2,86 |

Med hela torpet i bild är alltså en bildruta 15 procent lättare. Nära, där bara några få syns, går det inte att mäta någon skillnad, och de tyngsta bildrutorna på 0,35 är som förut. Det som är rättat:

- **Figurens leder räknades två gånger** på långt håll, en gång för ytterkonturen och en för figuren (`game/View/Klippdocka.cs`). Nu en gång. Vad just det ger har jag inte kunnat mäta för sig.
- **Figurens bitar gick en omväg till motorn.** De går nu rakt till den, med samma anrop som motorn själv gjorde. Omkring 45 figurer ritas om i varje bildruta i den här vyn, och tiden för dem gick från 1,36 till 1,06 ms (två varv).
- **Minikartans soldater** ritades om tio gånger i sekunden också när ingen hade gått. Nu bara när någon har bytt ruta eller en annan grupp är vald. Det kostade 0,5 ms i ett steg. I den här matchen går det nästan alltid någon, och då är det 0,4; står alla still är det 0.

```
xvfb-run -a -s "-screen 0 1280x720x24" $GODOT --path game --audio-driver Dummy --rendering-driver opengl3 --fixed-fps 60 --resolution 1280x720 -- \
  --utan-gomt --karta=grannarna --fro=8 --spola=95 --bara-bodarna --dator --lager=torpet --kamera=20,27 --zoom=0.25 --timme=12 --regn=0 --tatt \
  --klicka="tider:varm;trupp:rafsbrigaden,9,10,22;trupp:rafsbrigaden,9,16,22;…;v1200;tider:folk;v900;tider:slut;v1;slut"
```

Räfsarna ställs på kolumnerna 10, 16, 22 och 28, på raderna 22 och 34.

**Bilden är lika punkt för punkt** i fjorton bilder mot `main`: torpet på fyra avstånd, natt i regn, strid, Bara det man ser, murar, staket, väg och grus i paus, en mur som ligger kvar medan en ny dras, en mur och en väg som rivs, och torpet på telefonen. En telefonbild ska tas utan `tider:`: mätstegen stänger av ritandet, och då hinner den målade marken aldrig målas.

### Det som är kvar per person

Tiderna är ur samma match med hela torpet i bild. Vad det skulle ge är min uppskattning.

| Vad | Kostar | Vad det skulle ge | Varför det inte är gjort |
|---|---|---|---|
| Ritanropen: 1 386 i en bildruta, varav de 72 räfsarna 248 (3,4 var). Figurens ytterkontur ligger i en egen bild, och därför börjar ett nytt anrop två gånger för var och en | Går inte att mäta här, grafikkortet betalar | Troligen mest av allt på en gammal dator | Ytterkonturen måste in i samma ark som figuren: nya bilder, och hur de läses in |
| Ting: 5 829 i bild, varav räfsarna 26 var | Långt under motorns 32 768 | Lite | Bitarna i ett svep per figur blir ett eget anrop var, och kan bli sämre |
| Figurerna som ritas om (`Klippdocka._Draw`), omkring 45 i varje bildruta | 1,06 ms | Lite till | Resten är motorns egna anrop, två per bit |
| Folket räknas om (`PersonView.Sync`), 294 personer | 0,95 ms per steg | Lite: 3 µs var | Hela figurernas logik |
| Växterna som viker undan (`Undergrowth.Tick`) | 0,86 ms per steg | Hälften | Den som står still kan få sitt förra svar, men då måste växterna säga till när de byts |
| Slagskuggorna (`Shadows.Draw`) | 0,3 ms och 9 kB skräp i varje bildruta | Hälften | Utspritt på många små frågor |
| Skräpsamlaren: 46 kB skräp i varje bildruta | 4 till 6 ms, var tredje sekund | Färre stopp, inte kortare | Ingen enskild syndare: folket 5 kB, skuggorna 9, husen 5, gränssnittet 6 |
| Husen, ljudet och stigens slitage | 0,23, 0,12 och 0,10 ms | Inget | Behövs inte |

Namnskyltar över folket finns inte, så de kostar inget.

Tredje steget är provat: `dotnet build` utan varningar, `dotnet test -c Release` (1 979 tester i simuleringen och 173 i nätet), och `slumpklick.py` `vag`, `pynt`, `sidor`, `match --klick 4000 --platser` på datorn och med `--telefon`, `--klick 3000 --platser --surfplatta`, `--klick 3000 --slagfalt`, `--klick 2000 --sikt` och `--klick 2000 --skrap 40`. 0 fel. `sim/`, `net/` och `data/` är orörda.

## Det som är kvar

En varm match, långt håll, i ett steg av simuleringen (6 ms). Uppskattningarna är mina.

| Vad | Kostar | Vad det skulle ge | Risk |
|---|---|---|---|
| Allt folk räknas om, 431 personer (`PersonView.Sync`) | 1,2 ms | Lite: det är 3 µs var | Medel, det är hela figurernas logik |
| (Delvis rättat i tredje steget) Dockorna som syns ritas med två anrop till motorn per bit (`DrawPiece` i `game/View/Klippdocka.cs`), omkring 34 i varje bildruta | 0,85 ms, i varje bildruta | Kanske hälften, om bitarna läggs i ett svep per docka | Kanterna kan bli annorlunda på allt folk |
| Växterna som viker undan (`Undergrowth.Tick`) | 0,55 ms | Hälften | Liten |
| Minikartans prickar (rättat i tredje steget) | 0,33 ms | Lite | Liten |
| Slagskuggorna (`game/View/Shadows.cs`) | 0,3 ms, i varje bildruta | Hälften | Liten |

Vill man veta mer om trängseln är nästa steg inte mer kod, utan en mätning på en riktig dator med ett svagt grafikkort. `--matare` och mätstegen här går att köra där också.

Medan man drar kostar det fortfarande omkring en halv millisekund när vägen växer, eftersom lagret då ritas om. Det är inte värt mer kod.

Ett hack på ungefär 50 ms syns i molndatorn i samma bildruta efter varje start, lika före och efter. Det är kod som översätts första gången den körs: med .NET:s stegvisa översättning avstängd blir det dubbelt så långt. Det färdiga spelet är förkompilerat och bör inte ha det, men det har jag inte provat i ett exporterat paket.

## Prov

Körda på grenen med dagens `main` inslagen:

- `dotnet build` utan varningar, `dotnet test -c Release`: 1 747 tester i simuleringen och 139 i nätet, alla gröna.
- `slumpklick.py`: `match --klick 4000 --platser` på datorn och med `--telefon`, `match --klick 3000 --platser --surfplatta`, `match --klick 3000 --slagfalt`, `sidor` (53 sidor), `pynt` och det nya `vag`. 0 fel.
- `sim/` är orört, så `prestanda summor` har inte körts.

En omgång av `sidor` och `slagfalt` gick sönder på vägen, för att jag byggde om spelet medan de startade det. De är körda om sedan dess, utan fel.

Andra steget är provat för sig:

- `dotnet build` utan varningar.
- `dotnet test -c Release`: 1 793 tester i simuleringen och 149 i nätet, alla gröna, körda innan `main` med #282, #285 och #287–#294 slogs ihop. `sim/`, `net/` och `data/` är orörda här.
- Efter sista sammanslagningen: `vag`, `pynt`, `sidor`, `match --klick 4000 --platser` på datorn och med `--telefon`, `match --klick 3000 --platser --surfplatta` och `match --klick 3000 --slagfalt`. 0 fel.
- Tiderna och bilderna är från strax före den sista sammanslagningen (#287).
