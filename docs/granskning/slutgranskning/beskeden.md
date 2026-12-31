# Beskedens ordning

Spelaren får veta saker från fyra håll: berättaren överst, Sixten eller Major i hörnet, lapparna uppe till höger och ringarna på minikartan. Alla talade när de ville. Mitt i ett krig stod hunden, kaffet och en stulen fisk i samma ruta som det som höll på att gå förlorat, och lika länge. Nu finns en ordning, och den står på ett ställe: `game/Ui/Attention.cs`.

## Mätningen före

`--textmatt` lät en låtsad nybörjare spela. Kameran tittar på det egna huset, på gården och på det som byggs, tjugo sekunder var, och ingen klickar bort något. Krig är när någon av våra slåss, någon står vid en av våra dörrar eller en armé är på väg, och femton sekunder efter det. Varje rad fick det slag som den har i ordningen nedan.

| Match | Lugn, rader i minuten | Krig, rader i minuten | Rader som krävde något nu | Annat som kom medan de syntes | Två texter på en gång |
|---|---|---|---|---|---|
| Vanlig start, 15 min på grannarna | 1,3 | inget krig | 0 av 19 | 0 | 4 s |
| Snabbstart, normal, 29 min | 1,7 | 4,5 | 9 av 69 | 5 | 116 s |
| Minut 28 till 44, normal | 1,8 | 5,7 | 0 av 38 | 0 | 60 s |
| Slätten, svår, 25 min | 1,8 | 5,3 | 0 av 56 | 0 | 96 s |
| Bara bodarna, 30 min, gården tas | 0,9 | 8,3 | 27 av 60 | 5 | 133 s |
| Slätten, svår, på telefonen | 1,5 | 9,5 | 22 av 70 | 6 | 123 s |

- I krig kommer raderna två och en halv till nio gånger så tätt som i lugn.
- Tätast i snabbstarten: tolv rader på 75 sekunder om snåret och bärplockarstugan. Tre av dem sade att striden var över och att grannen stod kvar.
- "Tre minuter kvar" vid grannens klocka syntes i åtta sekunder, precis som raden om hunden.
- Att en grupp eller Algot snart ger upp sade ingen rad alls.

## Ordningen

| Steg | Vad som hör dit | När det syns |
|---|---|---|
| **Larm** | Någon står vid dörren till ett förråd eller ett annat hus. Grannen har alla burkarna och högst fyra minuter kvar vid snåret. Fåglar på trappan. En armé på väg. Algot eller Holger ger snart upp eller har gjort det. En grupp i strid ger snart upp. | Genast, i en egen röd rad överst på kartan. Ligger kvar tills läget är över eller spelaren har varit där, minst sex sekunder. |
| **Besked** | Husen, striderna, snåret, rasten, platserna, uppdragets rader, råden och rådgivarens övriga varningar. | En rad åt gången, vem som än talar. Aldrig medan ett larm syns. Efter 40 sekunder i kö står raden bara i loggen. |
| **Småprat** | Katten, hunden, potatisen, höet, gästerna och det Sixten eller Major har sett. | När det har varit lugnt i 30 sekunder, och högst en gång på 90. Berättarens rad väntar aldrig: är det inte lugnt står den bara i loggen. |

| Det här kommer | medan ett larm syns | medan ett besked läses | under en strid | i lugn |
|---|---|---|---|---|
| Larm | visas, på sin egen rad | visas, och berättarens rad går undan | visas | visas |
| Besked | väntar | väntar tills det är läst | visas | visas |
| Småprat | visas inte | visas inte | visas inte | visas |

**Larmen** (`AlarmBar.cs`, reglerna i `AlarmBook.cs`)
- En rad per slag, det viktigaste överst: förråd, snåret, hus, fåglar, armé, gubben, grupp. Datorn visar tre rader, telefonen en och hur många det finns till.
- Hus och snåret räknar ner sin tid i raden.
- Ett klick på raden går dit. Det gör R också, som annars fungerar som förut.
- "Har varit där" är att platsen har varit i bild i tre sekunder. Ett förråd larmar en gång till när en tredjedel av tiden är kvar, och snåret när det är en minut.
- En rad byter inte text förrän dess larm är över. Grupp efter grupp i samma slag är ett larm, högst ett på 90 sekunder. Fåglar som går från trappa till trappa likadant.
- En grupp larmar vid samma gräns som skylten över den (35 procent).
- Ljudet är vällingklockan, som redan var det enda ljudet som betyder skynda dig.
- En repris har inga larm. Där säger berättaren sina rader som förut.

**Hörnet.** Rådgivaren förklarar varje slags larm en gång per match, tillsammans med larmet. Sedan räcker larmet. Vad en strid betyder förklaras högst varannan minut. Den som klickar på Sixten eller Major får alltid svar.

**Lapparna** uppe till höger visar läget och kommer inte och går. De är som förut, och larmen ligger bredvid dem.

**Texterna.** Ingen befintlig rad är ändrad. Larmen har tio nya korta texter, under `larm` i `data/berattaren.json`.

## Mätningen efter

Samma matcher, med samma frö.

| Match | Krig, rader i minuten | Larm syntes | Besked eller småprat som kom medan ett larm syntes | Småprat inom en halv minut från ett larm | Två texter på en gång |
|---|---|---|---|---|---|
| Vanlig start, 15 min | inget krig | 0 s | 0 | 0 | 0 s (4) |
| Snabbstart, normal | 3,3 (4,5) | 8 rader, 325 s (9, 73 s) | 0 (5) | 0 (1) | 35 s (116) |
| Minut 28 till 44 | 4,9 (5,7) | 2 rader, 12 s (0) | 0 | 0 | 21 s (60) |
| Slätten, svår | 4,7 (5,3) | 2 rader, 12 s (0) | 0 | 0 | 33 s (96) |
| Bara bodarna | 6,3 (8,3) | 21 rader, 188 s (27, 163 s) | se nedan (5) | 0 (2) | 50 s (133) |
| Slätten, svår, telefonen | 6,8 (9,5) | 17 rader, 131 s (22, 116 s) | 0 (6) | 0 (1) | 28 s (123) |

Före står inom parentes. LUCKA

- De 325 sekunderna är mest snårets sista fyra minuter, som den låtsade spelaren aldrig gick till. Ett klick hade räckt.
- I lugn är det som förut: 1,2 till 1,8 rader i minuten i alla matcher utom Bara bodarna, som har 0,9 både före och efter.
- De första femton minuterna av en vanlig match har samma rader på samma sekunder. En är borta: att grannens hund jagades av gården tio och en halv minut in, strax efter ett råd. Den står i loggen.
- `sim.cli nyborjare 100 normal --karta=slatten` skriver samma siffror på varje rad, före och efter.

## Bilder

| | Dator | Telefon |
|---|---|---|
| Larm | ![](bilder/beskeden_dator_larm.jpg) | ![](bilder/beskeden_telefon_larm.jpg) |
| Besked | ![](bilder/beskeden_dator_besked.jpg) | ![](bilder/beskeden_telefon_besked.jpg) |
| Småprat | ![](bilder/beskeden_dator_smaprat.jpg) | ![](bilder/beskeden_telefon_smaprat.jpg) |

Tre larm samtidigt på datorn, och en vald grupp på telefonen, där orderna ligger fria nere vid tummen (båda med låtsade larm, `--larm=hus,arme,grupp`):

![](bilder/beskeden_dator_tre.jpg)
![](bilder/beskeden_telefon_grupp.jpg)

Surfplattan:

![](bilder/beskeden_platta_larm.jpg)

## Provat

PROVAT

## Så provas det

```
$GODOT --headless --path game --fixed-fps 10 -- --textmatt=30 --snabbstart --karta=grannarna --svarighet=normal --peka=800,400
xvfb-run -a $GODOT --path game --rendering-driver opengl3 --fixed-fps 10 -- --textmatt=14 --snabbstart --karta=grannarna --textbilder=/tmp/bilder   # en bild av varje ny text
xvfb-run -a $GODOT --path game --rendering-driver opengl3 -- --karta=grannarna --larm=hus,arme,grupp --skarmbild=/tmp/larm.png --vanta=60
dotnet test sim.tests -c Release --filter "AttentionTests|AlarmBookTests"
```
