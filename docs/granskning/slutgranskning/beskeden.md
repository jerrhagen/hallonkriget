# Beskedens ordning

Spelaren får veta saker från fyra håll: berättaren överst, Sixten eller Major i hörnet, lapparna uppe till höger och ringarna på minikartan. Alla talade när de ville. Mitt i ett krig stod hunden, kaffet och en stulen fisk i samma ruta som det som höll på att gå förlorat, och lika länge. Nu finns en ordning, och den står på ett ställe: `game/Ui/Attention.cs`.

## Mätningen före

`--textmatt` lät en låtsad nybörjare spela. Kameran tittar på det egna huset, på gården och på det som byggs, tjugo sekunder var, och ingen klickar bort något. Krig är när någon av våra slåss, någon står vid en av våra dörrar eller en armé är på väg, och femton sekunder efter det. Varje rad fick det slag som den har i ordningen nedan.

| Match | Lugn, rader i minuten | Krig, rader i minuten | Rader som krävde något nu | Annat som kom medan de syntes | Två texter på en gång | Samma sak från två håll inom tio sekunder |
|---|---|---|---|---|---|---|
| Vanlig start, 15 min på grannarna | 1,3 | inget krig | 0 av 20 | 0 | 4 s | 0 |
| Snabbstart, normal, 29 min | 1,9 | 4,5 | 9 av 72 | 1 | 116 s | 9 |
| Minut 28 till 44, normal | 2,0 | 5,7 | 0 av 41 | 0 | 60 s | 5 |
| Slätten, svår, 25 min | 1,8 | 5,3 | 0 av 56 | 0 | 96 s | 5 |
| Bara bodarna, 30 min, gården tas | 0,9 | 8,3 | 27 av 60 | 3 | 133 s | 9 |
| Slätten, svår, på telefonen | 1,5 | 9,5 | 22 av 70 | 2 | 123 s | 13 |

- I krig kommer raderna ungefär två och en halv till nio gånger så tätt som i lugn.
- Tätast i snabbstarten: tolv rader på 75 sekunder om snåret och bärplockarstugan. Tre av dem sade att striden var över och att grannen stod kvar.
- "Tre minuter kvar" vid grannens klocka syntes i åtta sekunder, precis som raden om hunden.
- Att en grupp eller Algot snart ger upp sade ingen rad alls.
- Sixten och berättaren sade samma sak tätt efter varandra 41 gånger. Sessionen som spelade som ny räknade elva på fyrtio rader (`docs/granskning/spelupplevelsen.md`).

## Ordningen

| Steg | Vad som hör dit | När det syns |
|---|---|---|
| **Larm** | Någon står vid dörren till ett förråd eller ett annat hus. Grannen har alla burkarna och högst fyra minuter kvar vid snåret. Fåglar på trappan. En armé på väg. Algot eller Holger ger snart upp eller har gjort det. En grupp i strid ger snart upp. | Genast, i en egen röd rad överst på kartan. Ligger kvar tills läget är över eller spelaren har varit där, minst sex sekunder. |
| **Besked** | Husen, striderna, snåret, rasten, platserna, uppdragets rader, råden och rådgivarens övriga varningar. | En rad åt gången, vem som än talar. Aldrig medan ett larm syns. Efter 40 sekunder i kö står raden bara i loggen. Hur en strid gick, ett taget eller förlorat hus, uppdragets rader och ett råd som bara sägs en gång väntar i stället tills larmet är över. |
| **Småprat** | Katten, hunden, potatisen, höet, gästerna och det Sixten eller Major har sett. | När det har varit lugnt i 30 sekunder, och högst en gång på 90. Berättarens rad väntar aldrig: är det inte lugnt står den bara i loggen. |

| Det här kommer | medan ett larm syns | medan ett besked läses | under en strid | i lugn |
|---|---|---|---|---|
| Larm | visas, på sin egen rad | visas, och berättarens rad går undan | visas | visas |
| Besked | väntar | väntar tills det är läst | visas | visas |
| Småprat | visas inte | visas inte | visas inte | visas |

**Larmen** (`AlarmBar.cs`, reglerna i `AlarmBook.cs`)
- En rad per slag, det viktigaste överst: förråd, snåret, hus, fåglar, armé, gubben, grupp. Datorn visar tre rader, telefonen en och hur många det finns till.
- Hus och snåret räknar ner sin tid i raden.
- Den som bara går förbi en dörr larmar inte: någon ska ha stått där i sex sekunder. Har det redan larmats om en armé på väg mot just det huset kommer dörrens larm i stället genast, i samma stund som klockan ringer, och tar marschens plats.
- Ett klick på raden går dit. Det gör R också, som annars fungerar som förut.
- "Har varit där" är att platsen har varit i bild i tre sekunder. Ett förråd larmar en gång till när en tredjedel av tiden är kvar, och snåret när det är en minut.
- En rad byter inte text förrän dess larm är över. Grupp efter grupp i samma slag är ett larm, högst ett på 90 sekunder. Fåglar som går från trappa till trappa likadant.
- En grupp larmar vid samma gräns som skylten över den (35 procent).
- Ljudet är varningen. Vällingklockan hör till dörren och ringer i samma stund som någon börjar ta ett hus, som förut. Den hörs högst var trettionde sekund, så ringde den för annat också vore den tyst just då. Strax efter klockan hörs inte varningen.
- Den som spelar genom `tools/spela.py` får varje larm en gång i listan, när det får en rad. Förut skrevs alla raderna som syntes ut igen varje gång ett nytt larm kom, så samma larm stod två gånger med några sekunders mellanrum. På skärmen var det en enda rad.
- En repris har inga larm. Där säger berättaren sina rader som förut.

**En händelse sägs en gång.** Berättaren eller larmet säger vad som händer. Sixten eller Major säger vad man kan göra åt det femton sekunder senare, och bara om ingen grupp har fått en order sedan dess.
- Slåss någon av våra, i bild eller inte, kommer bara det som handlar om striden (`Attention.IsAboutFight`). Råden, pratet och varningarna om gården, som utrustningen i logen, väntar tills den är över. Blir de för gamla står de i loggen, utom råden som bara sägs en gång: de väntar.
- Varje slags larm förklaras en gång per match. Vart en armé går säger bara larmet, för där har hörnet inget eget att säga.
- Vad en strid betyder sägs högst var tredje minut, så länge samma gård står i snåret. Att de står i snåret räknas ihop, vare sig det är rådet eller striden som säger det.
- Det som både berättaren och Sixten talar om första gången (hunden, stölden, klockorna) sägs av den som hinner först. Den andras rad står i loggen.

**Samma råd kommer högst var tredje minut** (`AdviceBook.cs`). Det som avbröts innan det gick att läsa får komma tillbaka tidigare. Ringen runt det som rådet pekar på är kvar hela tiden, och den som klickar på Sixten eller Major får alltid svar.

**Lapparna** uppe till höger visar läget och kommer inte och går. De är som förut, och larmen ligger bredvid dem.

**Texterna.** Ingen befintlig rad är ändrad. Larmen har tio nya korta texter, under `larm` i `data/berattaren.json`.

## Det som får vänta

Köerna är två klasser utan Godot, så att de går att prova: `WaitingLine.cs` (berättaren) och `AdvisorTurns.cs` (Sixten och Major). I paus blir ingenting gammalt.

| Det här kan komma för sent | Vad som händer med det |
|---|---|
| Råd som bara sägs en gång | Väntar tills larmet och kriget är över, och kommer tillbaka om något tog platsen innan det gick att läsa |
| Andra råd | Kommer igen av sig själva så länge de gäller. Ett som inte har synts och inte är följt står i loggen |
| Hur en strid gick, förlorat och taget hus eller förråd | Väntar tills larmet är över, i den ordning det hände |
| Uppdragets rader | Väntar hur länge som helst |
| Svar på något spelaren gjorde, sparandet och beskeden från nätet | Visas genast, också under ett larm |
| Berättarens övriga besked | Står i loggen från början, och blir bara inte lästa upp efter 40 sekunder |
| Rådgivarens övriga varningar och prat | Skrivs i loggen när de kastas |
| Rådgivarens ord om ett larm | Kastas utan rad i loggen när en order har getts eller faran är över. Larmet har redan sagt vad som hände |
| Det gömda | Går aldrig genom berättaren. Det som ska minnas skrivs direkt i loggen |

När matchen är slut töms kön, och raderna står i loggen. Det som väntar följer inte med i en sparfil.

**Varningens ljud** kommer när raden syns, och inte alls för det hörnet håller inne. Förut hade ljudet en egen rådgivare och hördes också då. Femton minuter av uppdraget Mobilisering utan en enda order, med `--ljudprov --ljudlista`:

| | Vällingklockan, tick | Varningen, tick |
|---|---|---|
| `main` (3b50716) | 7471, 7861, 8531, 8831, 9441 | 4940, 6740, 7210, 8110, 9340, 9540 |
| Grenen före rättningen (3e4ee35) | 7201, 7521, 7861, 8301, 8601 | 4940, 6740, 7360, 8110, 8560 |
| #295, som den slogs ihop | 7471, 7861, 8531, 8831, 9441 | 4931, 7201, 7582, 7819, 8060, 8301, 8511, 8793, 9221, 9431 |
| Nu, med tystare rådgivare | 7471, 7861, 8531, 8831, 9441 | 4931, 7201, 7819, 8301, 8511, 8793, 9221, 9431 |

Klockan ringer i samma tick som på `main`. Varningen hörs oftare när gården tas, åtta gånger mot sex, för nu har också larmen om en armé och om en grupp som snart ger upp ett ljud. Den betyder titta på den röda raden. Därför är rådgivaren tyst när han förklarar ett larm som redan har ljudit, och när han varnar för något annat inom en halv minut från ett larm (`Attention.IsHeard`). Raderna syns som förut.

## Mätningen efter

Samma matcher, med samma frö.

| Match | Krig, rader i minuten | Larm syntes | Besked eller småprat som kom medan ett larm syntes | Småprat inom en halv minut från ett larm | Två texter på en gång | Samma sak från två håll inom tio sekunder | Inom trettio |
|---|---|---|---|---|---|---|---|
| Vanlig start, 15 min | inget krig | 0 s | 0 | 0 | 0 s (4) | 0 | 0 |
| Snabbstart, normal | 3,0 (4,5) | 8 rader, 321 s (9, 73 s) | 0 (1) | 0 (1) | 32 s (116) | 0 (9) | 4 (12) |
| Minut 28 till 44 | 4,9 (5,7) | 2 rader, 12 s (0) | 0 | 0 | 15 s (60) | 0 (5) | 1 (6) |
| Slätten, svår | 4,0 (5,3) | 2 rader, 12 s (0) | 0 | 0 | 20 s (96) | 0 (5) | 2 (5) |
| Bara bodarna | 5,8 (8,3) | 19 rader, 193 s (27, 163 s) | 0 (3) | 0 (2) | 29 s (133) | 0 (9) | 3 (12) |
| Slätten, svår, telefonen | 7,5 (9,5) | 15 rader, 140 s (22, 116 s) | 0 (2) | 0 (1) | 2 s (123) | 0 (13) | 2 (17) |

Före står inom parentes.

- **Dubbletterna** räknas så här: en rad från Sixten eller Major och en från berättaren eller larmen om samma snår, hus, armé, hund eller strid, den ena inom så många sekunder från den andra. Att en strid börjar räknas inte som samma sak som rådet om snåret. De som är kvar inom trettio sekunder är nästan alla det han säger efter femton sekunder när ingen har gett en order.
- **Samma råd inom tre minuter:** två gånger i de sex matcherna, femton gånger förut. Båda gångerna hade en varning tagit rådets plats innan det gick att läsa.
- De 321 sekunderna är mest snårets sista fyra minuter, som den låtsade spelaren aldrig gick till. Ett klick hade räckt.
- I lugn är det ungefär som förut: 0,9 till 1,7 rader i minuten, mot 0,9 till 2,0.
- De första femton minuterna av en vanlig match har samma råd på samma sekunder som förut, på datorn. På telefonen kommer två av dem två sekunder tidigare. Två rader är borta. Den ena är ett råd om brödet som kom tillbaka innan tre minuter hade gått. Den andra är att grannens hund jagades av gården medan ett råd lästes, och den står i loggen.
- `sim.cli nyborjare 100 normal --karta=slatten` skriver samma siffror på varje rad, före och efter.

## Bilder

| | Dator | Telefon |
|---|---|---|
| Larm | ![](bilder/beskeden_dator_larm.jpg) | ![](bilder/beskeden_telefon_larm.jpg) |
| Besked | ![](bilder/beskeden_dator_besked.jpg) | ![](bilder/beskeden_telefon_besked.jpg) |
| Småprat | ![](bilder/beskeden_dator_smaprat.jpg) | ![](bilder/beskeden_telefon_smaprat.jpg) |

Larmet säger vad som händer. Har ingen fått en order på femton sekunder säger Sixten vad man kan göra:

![](bilder/beskeden_dator_larm_sedan.jpg)

Tre larm samtidigt på datorn, och en vald grupp på telefonen, där orderna ligger fria nere vid tummen (båda med låtsade larm, `--larm=hus,arme,grupp`):

![](bilder/beskeden_dator_tre.jpg)
![](bilder/beskeden_telefon_grupp.jpg)

Surfplattan:

![](bilder/beskeden_platta_larm.jpg)

## Provat

31 december. Allt nedan slutade med 0 fel, på a6739985 med `main` till och med #287.

- `sim.tests` med `dotnet test -c Release`: 1 860 godkända. Bygget är utan varningar.
- `slumpklick.py match --klick 4000 --platser` på datorn och med `--telefon`, `--klick 3000 --slagfalt`, `--klick 3000 --platser --surfplatta` och `--klick 3000 --platser --sikt`.
- `slumpklick.py uppdrag`, `sidor` (53), `sidor --telefon` (80) och `pynt`.
- Skärmbilder av en händelselös match mot `main`: 6 av 6 lika punkt för punkt, jämfört vid #276 (datorn med gården, förrådet, armén och loggen, surfplattan och telefonen).
- `matspelet.py ny timme --mot` `main` (d9da589, vid #279): gränssnittets och ritningens tid per bildruta är 0,86 till 1,04 av den förut, minnet detsamma.
- Klick på larmet, R och ett finger flyttar kameran dit, och raden går bort. Larmraden på telefonen är minst 7,1 mm hög.
- Paustecknet, larmen och berättarens rad ligger under varandra och skymmer inte varandra: 1280×720, storlek 115 % och telefonen, i paus med låtsade larm. Simuleringen står still i paus, så inget nytt larm kan komma då.

Efteråt kom slagfälten (#293) in. Bygget och testerna är körda om efter det, men inte slumpklicken.

Inte provat: på en riktig telefon eller platta, och med en människa som spelar.

## Tystnaden

Rådgivaren kunde vara tyst i över fyra minuter. 24 matcher på tjugo minuter (Slätten och Grannarna, med och utan platser, på datorn och telefonen) och 16 med en långsam spelare (`--hand=25`), sekund för sekund:

- **Tre minuter är meningen.** Den låtsade nybörjaren har följt allt som går att följa, ofta efter en och en halv minut, och husen byggs. Då finns inget nytt råd som gäller, och nästa prat kommer efter tre minuter (`Advisor.BubbleInterval`).
- **Ett fel gjorde den längre.** Varje gång en strid tog slut började de tre minuterna om, också när raden om striden aldrig kom, för att samma sak nyss var sagd eller spelaren redan hade gett en order. Så var det med 15 av 40. Nu räknas bara den som får en plats, och blir den ändå inte sagd tas det tillbaka (`Advisor.Withdraw`).
- **Pratet får vänta på berättarens.** Har berättaren småpratat kommer Sixtens eller Majors prat tidigast 90 sekunder senare. Då kan det gå fyra minuter mellan två rader från rådgivaren, men berättaren har sagt något däremellan.
- **Ett nytt råd som gäller väntar som längst en och en halv minut**, medan det förra inte är gjort. Ett i taget är meningen, och på datorn ligger det förra oftast i bubblan under tiden.

Längsta tystnaden från rådgivaren, i snitt av tre matcher och som mest:

| | Med platser före | efter | Utan platser före | efter |
| --- | --- | --- | --- | --- |
| Slätten, datorn | 189 s (238) | 160 s (166) | 212 s (253) | lika |
| Slätten, telefonen | 189 s (223) | 172 s (173) | 171 s (171) | lika |
| Grannarna, datorn | 192 s (259) | 161 s (166) | 166 s (166) | lika |
| Grannarna, telefonen | 166 s (171) | lika | 192 s (240) | lika |

De som är kvar över tre minuter är alla småprat som väntar på berättarens. Rad för rad under de första femton minuterna är 35 av de 40 matcherna lika. I tre har det kommit till en rad småprat, mitt i den långa tystnaden, och i två har en rad flyttat sig. Räknas också berättaren och larmen var det aldrig fritt från text i mer än 171 sekunder, varken före eller efter.

## Kvar

- **Ett engångsråd som väntar när man sparar är borta efter laddning.** Rådgivaren räknar det som sagt i samma stund som han kommer på det, och kön följer inte med i sparfilen. Det gäller bara den som sparar medan ett larm eller kriget håller rådet inne.
- **När ingen slåss kommer raderna om gården**, också om en armé är på väg och spelaren har varit vid larmet. Då kan rådet om logen fortfarande vara det som hjälper.
- **Småpratet om regnet kommer i rutan när det är lugnt**, som det andra småpratet: tidigast 30 sekunder efter en strid eller ett larm, och högst en gång på 90 sekunder. Under en strid kommer det inte.
- **Gubbens gäng håller inte inne råden.** Med platserna slåss gänget från början av matchen. Rådgivaren och hörnet frågar samma regel (`Advisor.HoldsAdvice`): bara soldaterna ur logen och gubben gör att råden om gården väntar. En låtsad nybörjare, 24 matcher per karta, de första 20 minuterna: hörnet väntar i snitt 86 sekunder på Slätten (128 förut) och 69 på Grannarna (85), och den längsta stunden i ett är som mest 109 och 117 sekunder (243 och 117). Varför rådgivaren ändå kan vara tyst i tre minuter står under Tystnaden.

## Så provas det

```
$GODOT --headless --path game --fixed-fps 10 -- --textmatt=30 --snabbstart --karta=grannarna --svarighet=normal --peka=800,400
xvfb-run -a $GODOT --path game --rendering-driver opengl3 --fixed-fps 10 -- --textmatt=14 --snabbstart --karta=grannarna --textbilder=/tmp/bilder   # en bild av varje ny text
xvfb-run -a $GODOT --path game --rendering-driver opengl3 -- --karta=grannarna --larm=hus,arme,grupp --skarmbild=/tmp/larm.png --vanta=60
dotnet test sim.tests -c Release --filter "AttentionTests|AlarmBookTests|AdviceBookTests|NothingIsLostTests"
```
