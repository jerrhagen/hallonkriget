# Prestandan på datorn: en lång väg, och många runt torpet

31 december 2026. Arons bror spelade 0.9.1 på en stationär dator som inte är ny och skrev: "Det lagga lite när jag drog för mycket väg och det sprang för många pysslingar runtomkring torpet." Det här är de två sakerna, mätta och till en del rättade. Surfplattan och prestandan i stort granskas för sig.

## Kort

- **Vägen var ett riktigt fel.** Snörena över alla planerade rutor ritades om i varje bildruta så länge de låg kvar, också långt efter att man hade släppt. Med 80 rutor blev varje bildruta ungefär dubbelt så dyr (1,9 till 3,7 ms), och det höll i sig tills vägen var trampad. Nu ritas de bara när något ändras, och en utlagd väg kostar inget som går att mäta.
- **En lång grusväg i paus låg 398 ting från en krasch.** 80 rutor gav 32 370 ritade ting i en bildruta, och motorn kraschar när det blir precis 32 768. Nu är det 2 285.
- **Trängseln kostar en fjärdedel mindre i de tunga bildrutorna**, de där simuleringen tar ett steg och alla räknas om (tio i sekunden). De andra är ungefär som förut. Resten av kostnaden är att dockorna ritas, bit för bit, och den är kvar.
- **Hantlangarna letar inte dyrt.** 80 planerade rutor gör inte simuleringen långsammare. Inget i `sim/` är ändrat.

## Vad som är mätt och vad som är en slutsats

Allt är mätt i en molndator med fyra kärnor och utan grafikkort. Talen är tiden för C#-koden och det motorn gör på processorn i en bildruta, med ritningen avstängd medan det mäts. **Hur lång tid ett grafikkort tar har jag inte mätt**, och inte heller brorsans dator. Det som går att lita på är förhållandet mellan före och efter i samma körning.

Slutsatser, alltså inte mätta:

- En äldre dator är kanske två till tre gånger långsammare på en tråd. Då tog en bildruta med 80 rutor väg 7 till 11 ms av de 16,7 som finns vid 60 bilder i sekunden, före grafikkortet, och nu 4 till 5.
- I trängseln tog de tunga bildrutorna då 25 till 38 ms, tio gånger i sekunden. Det är så det ser ut när något "laggar lite". Nu är det 19 till 28 ms: **bättre, men fortfarande över gränsen på en sådan dator**, i en match så stor som den i mätfallet. En vanlig match har färre: en snabbstart på `grannarna` hade 181 efter 40 minuter.
- Ritanropen kostar mest på ett gammalt grafikkort med gammal drivrutin. Vägen gick från 911 till 453 av dem i paus. Det bör märkas mer där än i talen här.

## Mätfallen

Mätningen är steg i `--klicka` (`game/Scenes/FrameTimes.cs`): `tider:namn` börjar en ny del och `tider:slut` skriver ut. `tider:rita:namn` ritar också bilden på riktigt och räknar ting och ritanrop. `dra:@x,y-@x,y*steg` drar med musen över kartans rutor, och ett `_` sist håller kvar knappen. Bygg först med `dotnet build game --no-incremental -p:Optimize=true` och kör inget annat samtidigt.

Vägdraget, 80 rutor (för 20 och 40: ta bort svängar, och ta fem steg per ruta):

```
xvfb-run -a -s "-screen 0 1280x720x24" $GODOT --path game --audio-driver Dummy --rendering-driver opengl3 --fixed-fps 60 --resolution 1280x720 -- \
  --utan-gomt --karta=grannarna --fro=1958 --spola=30 --dator --zoom=0.35 --kamera=31,34 --timme=12 --regn=0 --tatt \
  --klicka="tider:varm;v150;Q;tider:innan;v120;tider:drag;dra:@24,31-@43,31-@43,33-@24,33-@24,35-@43,35-@43,37-@24,37*400_;tider:hall;v60;tider:slapp;upp:@24,33;v30;tider:efter;v300;tider:slut;v1;slut"
```

Lägg till `Space;` före `Q` för paus och byt `Q` mot `G` för grus.

Trängseln vid torpet: 430 på kartan, 111 av dem torpets, i en match som har gått i 100 minuter. `--zoom=0.35` är långt håll och `--zoom=1.2` nära:

```
xvfb-run -a -s "-screen 0 1280x720x24" $GODOT --path game --audio-driver Dummy --rendering-driver opengl3 --fixed-fps 60 --resolution 1280x720 -- \
  --utan-gomt --karta=hallonbacken --fro=71 --spola=100 --bara-bodarna --dator --lager=torpet --zoom=0.35 --timme=12 --regn=0 --tatt \
  --klicka="tider:varm;v120;tider:folket;v240;tider:slut;v1;slut"
```

Hantlangarna och vägen i simuleringen: `dotnet run --project sim.cli -c Release -- prestanda vag grannarna 80 --fro=1958`

Med `--spola=30` behövs `--dator`, annars är gården tom.

## Före och efter

Före är `main` med bara mätstegen tillagda, efter är den här grenen. Båda är körda direkt efter varandra. Talen är millisekunder per bildruta.

### Vägdraget

| Rutor | Del | Före | Efter |
|---|---|---|---|
| 20 | medan man drar | 3,06 | 2,75 |
| 20 | efter att man har släppt | 2,26 | 1,78 |
| 40 | medan man drar | 2,93 | 2,48 |
| 40 | efter att man har släppt | 2,59 | 1,79 |
| 80 | innan man börjar | 1,90 | 1,71 |
| 80 | medan man drar | 3,34 | 2,58 |
| 80 | knappen nere, stilla | 3,20 | 1,74 |
| 80 | i ögonblicket man släpper | 3,24 | 1,64 |
| 80 | efter att man har släppt | 3,70 | 1,78 |

Före växte kostnaden med vägens längd. Efter är den densamma för 20, 40 och 80 rutor när man har släppt. Den värsta enskilda bildrutan medan man drar är oförändrad inom slumpen (10,0 före, 12,2 efter; i en tidigare körning 10,1 och 7,0).

I paus, där allt väntar på att få bli till:

| | Före | Efter |
|---|---|---|
| 80 rutor stig, medan man drar | 2,47 | 2,01 |
| 80 rutor stig, stilla | 2,61 | 1,12 |
| 80 rutor grus, medan man drar | 2,98 | 2,05 |
| 80 rutor grus, stilla | 2,98 | 0,94 |
| ritade ting, stig | 2 742 | 2 284 |
| ritade ting, grus | **32 370** | 2 285 |
| ritanrop | 911 | 453 |

### Trängseln

Två körningar av varje, medeltal.

| | Före | Efter |
|---|---|---|
| långt håll, alla bildrutor | 7,28 | 6,40 |
| långt håll, bildrutor med ett steg i simuleringen | 12,7 | 9,4 |
| långt håll, 99 % är under | 16,3 | 12,9 |
| nära, alla bildrutor | 5,93 | 5,37 |
| nära, bildrutor med ett steg i simuleringen | 10,9 | 8,1 |
| nära, 99 % är under | 14,8 | 12,0 |

Bildrutorna mellan stegen är 6,2 före och 5,8 efter på långt håll, och 4,9 och 4,8 nära: där är vinsten liten eller ingen.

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
- **Folk som går i led frågade alla på kartan** (`InCompany` i `game/View/PersonView.cs:436`, och samma sak för den som hamrar): varje person gick igenom varje person. Nu vet `WorldView.PeopleOn` vilka som står på en ruta.
- **Växterna som viker undan frågade motorn om sitt material** för varje växt nära varje person (`game/View/Undergrowth.cs`). Nu jämförs platsen först, som är billig. Det gick från 1,70 till 0,35 ms i ett steg.
- **Folket långt utanför bilden fick relief och nya bilder** (`game/View/Relief.cs:140`, `PersonView`). Nu hoppas de över tills de närmar sig.
- **En docka kunde begära att få ritas om flera gånger i samma bildruta** (`game/View/Klippdocka.cs`). Nu en gång.
- **Småsaker som frågade motorn i onödan i varje bildruta:** husens synlighet, lamporna, varuhögarna, redskapet i handen och minikartans prickar.

## Är bilden densamma?

Tolv bilder före och efter, med samma klockslag, väder och frö: mitt i ett drag, efter, grus, båda i paus på närmare håll, folket tre gånger, ett hus och en väg som väntar, och platserna med ring och skylt.

- **Tre är lika punkt för punkt**: huset som väntar i paus, och platserna med och utan ring.
- **De nio andra skiljer sig i 2 till 84 punkter av 921 600, och aldrig mer än 1 steg av 255.** Alla ligger på snören och kritstreck. Strecken är desamma, men ritade i ett svep avrundar rastreringen en och annan kantpunkt annorlunda. Det går inte att se, men det är inte bokstavligt noll, som uppdraget bad om.
- Folket är lika punkt för punkt.

Bilderna är tagna med en programvara som ritar i stället för ett grafikkort.

## Det som är kvar

Ur en profil av trängseln på långt håll. Uppskattningarna är mina.

| Vad | Andel av tiden | Vad det skulle ge | Risk |
|---|---|---|---|
| Dockorna ritas med två anrop till motorn per bit (`DrawPiece` i `game/View/Klippdocka.cs`), ett tiotal bitar per person | 23 % | 10 till 15 % om bitarna läggs i ett svep per docka | Kanterna kan bli annorlunda på allt folk. Behöver en egen genomgång av figurerna |
| Slagskuggorna frågar motorn om läge och storlek för varje sak (`game/View/Shadows.cs`) | 10 % | 5 % | Liten, men många ställen |
| Minikartan frågar var musen är i varje bildruta (`MapHint`) | 4 % | Troligen inget på Windows, där frågan är billig | Liten |
| Skyltarna över grupperna räknas om i varje bildruta | 2 % | 1 % | Liten |

Medan man drar kostar det fortfarande omkring en halv millisekund när vägen växer, eftersom lagret då ritas om. Det är inte värt mer kod.

Ett hack på ungefär 50 ms syns i molndatorn i samma bildruta efter varje start, lika före och efter. Det är kod som översätts första gången den körs: med .NET:s stegvisa översättning avstängd blir det dubbelt så långt. Det färdiga spelet är förkompilerat och bör inte ha det, men det har jag inte provat i ett exporterat paket.

## Prov

PROVLISTAN
