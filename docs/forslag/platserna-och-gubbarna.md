# Platserna och gubbarna

Ett förslag till Aron den 27 december 2026. **Aron har sagt ja**, och det byggs före den första utgåvan. Svaren på de åtta frågorna står sist, och beslutet står i `docs/beslut.md`. Var platserna ligger, jakttornet och snåret är ändrade efter svaret.

**Kort sagt.** I dag har grannens dator inga soldater före ungefär minut 35. Förslaget är fyra platser på kartan, två som ger gården något litet varje dag och två jakttorn, och att det är Algot och Holger som tar dem. De två finns från första minuten. Då blir den tidiga skärmytslingen och den större rollen för gubbarna samma sak.

Det som är **mätt** kommer ur matcher som simuleringen har spelat. Resten är bedömningar.

## 1. Platserna

![Grannarna med platserna utsatta](grannarna.png)

**Så tas en plats.** Gubben ställer sig där i 20 sekunder, utan någon fiende inom sex rutor. Då hissar han gårdens vimpel, och sedan får han gå. Vimpeln hänger kvar tills grannens gubbe kommer dit och byter den. Soldater kan inte hissa en vimpel, men medan de står vakt kommer grannens gubbe inte åt den.

**Så betalar den.** Kvarndammen, Hållplatsen och Dansbanan betalar en gång om dagen (åtta och en halv minut), på ett bestämt klockslag. Varje karta har två av de tre. Gården vars vimpel hänger där får en gåva. Står gubben där själv just då får han dessutom något i fickan, som han kan använda en gång. Alla vet när det är värt att vara där, och därför möts gubbarna.

- **Kvarndammen**, klockan fem (minut 8, 17, 25). Gården: **4 abborrar**. Fickan: **en rökt abborre**, som ger honom själv 60 humör.
- **Hållplatsen**, klockan nio utom på söndagen (minut 10, 18, 27). Gården: **3 koppar kaffe** med bussen, nog till tre nya bärare eller rekryter. Fickan: **en påse smällare**, som skrämmer djuren och stoppar den som stormar.
- **Dansbanan**, klockan sju på kvällen (minut 13, 22, 30). Gården: **3 humör till alla**. Fickan: **dragspelet**, som får folket omkring honom att gå hälften fortare i 20 sekunder.

**Jakttornet** betalar inget. Det är värt att hålla för det man kan göra där:

- Vimpeln i tornet ser **14 rutor** när matchen spelas med Bara det man ser, lika långt som vedtraven.
- Den gubbe vars vimpel hänger där kan klättra upp. Då skjuter han **8 rutor i stället för 5** och får **ett nytt skott var femte sekund**. Det gäller också när allt syns.
- Bara gubben får plats där uppe. Soldater vaktar vid foten. Slangbellorna når 6 rutor och vedkatapulten 8, så han går att få ner.

Åtta räfsor med gubben bredvid sig håller platsen mot elva i 54 strider av 100. Med honom i tornet gör de det i 88 (mätt). Det är de nya skotten som gör skillnaden, för längre räckvidd ensam gav nästan ingenting.

**Var de ligger.** En i var fjärdedel av kartan. Varje gård har en plats som betalar och ett torn nära sig, och en av varje snett emot, på grannens sida. De egna är lätta att hålla, och grannens är värda en räd. Ingen ligger på mittlinjen, för där ligger redan snåret.

En plats med precis lika lång väg från båda gårdarna provades också. På våra kartor är halvorna speglade, så den hamnar alltid på mittlinjen, också ute vid kanterna. Då låg 29 av 100 möten mellan gubbarna en bit från mittlinjen. Med en plats i var fjärdedel blev det 65 (mätt på Grannarna).

**Så kontrolleras att det är rättvist.** Kartornas prov (`SkirmishMapTests`) får kräva att gubbens väg till alla platser tillsammans är lika lång för alla gårdar, på tio procent när. Sedan mäts segrarna med `startplatser`: 45 till 55 av 100 för varje startplats och 40 till 60 för Torpet, som i dag.

## 2. Gubbarna

![Så kan panelen se ut när gubben är vald](gubbarna.png)

Gubben slåss själv. Allt annat är sådant du trycker på i rätt ögonblick och som verkar en kort stund. Ingenting är ett påslag som bara finns där.

**Fyra lagningar först.** I dag avgör två gubbar som möts saken på 1,2 sekunder, för den som träffas först går hem. Med en fiende inom skotthåll lyder han inte när du säger åt honom att gå. Han får inte tillbaka humör av att vara hemma. Och när de sex skotten är slut är han hjälplös (allt mätt). Därför:

- Ett salthagelskott kostar den andra gubben 30 av hans 120 humör, inte allt.
- Han går alltid när du säger till, som den enda i spelet.
- På farstukvisten får han tillbaka sitt humör på en minut.
- Han har en käpp när skotten är slut. Den slår som en räfsa.

**Algot**, uppfinnaren och småskolläraren, stoppar och håller:

- **Skolklockan.** Alla vuxna fiender inom fyra rutor ställer upp på led i fem sekunder, också Holger, som en gång gick i Algots skola. Djuren bryr sig inte. Gratis, var 90:e sekund.
- **Vedslungan.** Han bygger en slunga där han står. Den kastar i en minut, eller tills någon hinner fram och välter den. 4 ved och 1 bräda, en åt gången.

**Holger**, storbonden och ordföranden, driver på:

- **Visselpipan.** Hans folk inom sex rutor stormar på signalen, och ingen blir andfådd efteråt. Major och hundarna i gårdens kojor springer med. Gratis, var 90:e sekund.
- **Termosen.** Hans folk inom fyra rutor får 20 humör, som av en kopp på kafferepet. 4 koppar kaffe, och den fylls på hemma.

I rätt ögonblick är klockan, visselpipan eller termosen värd ungefär en man av tio. För tidigt ger termosen ingenting och klockan lite (mätt, tio räfsor mot tio och fler). Slungan är inte mätt.

**Han växer med gården**, inte genom poäng: slungan behöver ved, termosen kaffe, och varje hundkoja ger Holger en hund till. I fickan har han en sak i taget.

**Han blir värd ungefär tre räfsor.** Med käppen står han kvar mot två räfsor i 91 strider av 100, mot tre i 66, mot fyra i 35 och mot fem i 13. I dag är det 65, 34, 11 och 2 (mätt). Han är värd att vara rädd om men vinner inte ensam.

**Att jaga hem honom.** Tar humöret slut går han hem och vilar tre minuter, som nu. Med vägen hem är han borta i knappt fyra (mätt), så han missar en betalning men sällan två. Den andra gården vinner fyra saker:

- Platserna är fria så länge, och vimplarna kan bytas.
- Det han hade i fickan ligger kvar på marken, och den andra gubben, Sixten eller Major kan ta det.
- Folket omkring honom tappar 10 humör när han går, och de som jagade honom får 10.
- I det stora slaget saknar hans armé klockan eller visselpipan.

## 3. Vad det för med sig

**Matchen.** Datorn har spelat 200 matcher på Grannarna och 200 på Slätten där gubbarna går till platserna, slåss och går hem i tid, och lika många utan (mätt, utan egenskaper, ficka och torn att skjuta från).

| | Grannarna med | utan | Slätten med | utan |
| --- | --- | --- | --- | --- |
| Gubbarna möts före minut 25 | 5,9 gånger | | 5,6 gånger | |
| Möten en bit från mittlinjen | 65 % | | 54 % | |
| Gården i väster vinner | 51 % | 44 % | 50 % | 52 % |
| Torpet vinner | 52 % | 50 % | 52 % | 55 % |
| Avgörs vid snåret | 38 % | 37 % | 31 % | 36 % |
| Matchens längd | 58 min | 59 min | 58 min | 59 min |

Felmarginalen är ±7. Den som ledde vid minut 25 vann ungefär hälften på Grannarna och 59 av 100 på Slätten, så en dålig början går att ta igen.

På Myrbäcken sprids mötena lika bra (56 %) och snåret avgör 39 av 100, mot 34 utan platser. Men gården i väster vann 57 av 100, mot 49 utan. Det kan vara slump, men platserna där ska mätas om när de har fått sina riktiga lägen. Skogstjärnen och Hallonbacken är inte mätta.

**Snåret.** I det första förslaget avgjordes bara 18 matcher av 100 där, mot 36 utan platser. Det berodde på två saker, provade var för sig på Grannarna:

- *Gubben stoppade klockan.* Han kan inte hålla snåret, men i dag stannar tiden när han står där. När han inte räknades blev det 29.
- *Platserna låg bakom snåret.* 37 av 100 möten mellan gubbarna skedde i det. Med de nya lägena är det 3, och då avgörs 38 matcher där, som utan platser.

Båda ändras: platserna ligger som ovan, och gubben räknas inte alls i snåret. Han kan slåss där, men tiden går ändå. Djuren står i vägen som förut. På Slätten går vägen till grannens plats fortfarande genom snåret ibland (19 av 100 möten), och där avgörs 31 mot 36. Det är inom felmarginalen, men kartornas del ska titta på det.

**Hur stor gåvan får vara** (mätt, 400 matcher var, ±5). Den gård som får kaffet varje dag hela matchen vinner 52 av 100 i stället för 50, och lika många med abborrarna. Fem humör om dagen gav 60, vilket är för mycket, och därför står det tre, som gav 54. En gård som fick **alla tre gåvorna hela matchen** vann 61 av 100. Nu finns två på varje karta, så det blir mindre. I provmatcherna delade gårdarna på gåvorna: knappt sex var i snitt, och tre i skillnad.

**Telefonen.** Lika många knappar som nu. När gubben är vald byts Anfall, Storma och Halt mot två egenskaper och fickan, och ett tryck på en fiende är redan anfall. Platserna behöver ett märke på kartan och en kort rad innan de betalar.

**Sikten och två på samma gård.** En plats med vår vimpel ser sex rutor runt sig, och jakttornet 14. Är man två sköter en gården och en går med gubben.

**Balans, strider, filmen, handboken, hus och kartor.** Balansen kostar mest, och striderna näst mest. Handboken får ett uppslag. Filmen visar inte hur gubbarna slåss, så inget i den blir fel. Inga nya hus behövs. Kartorna får platserna och är annars som i dag.

**Spelet som det är, eller ett val?** Ett val för matchen, som Sikt, med platserna **på från början**. Då möter nya spelare spelet som det är tänkt, och den som vill ha det närmare Knights and Merchants får det. Kampanjens kartor har inga platser, så regeln måste ändå gå att stänga av. Lagningarna och egenskaperna gäller alltid.

## 4. Så byggs det

**Först grunden, en session.** Speldatan, platserna i kartfilen, kommandona och händelserna, med tester. Alla andra behöver den. Sedan går det här **parallellt**:

1. **Reglerna** i `sim/`: lagningarna, vimplarna och gåvorna, sedan fickan och egenskaperna.
2. **Kartorna:** platserna på de fem kartorna, och provet att de är rättvisa.
3. **Bild och ljud:** de tre platserna, jakttornet, vimpeln, käppen, och en rörelse och ett ljud för varje egenskap.
4. **Panelen** på dator, platta och telefon, märket på kartan och valet i menyn.
5. **Råden, Gårdsboken och handboken.** Texterna först, talen när reglerna har satt sig.

**Sedan datorspelaren**, när reglerna finns. Den ska välja plats, gå hem i tid, ställa vakt och trycka i rätt ögonblick. De två första är provade i enkel form. **Sist balansen**, på alla kartor och med låtsasnybörjaren. Den går inte fortare av att fler hjälps åt.

**Minsta hela versionen för utgåvan:** de tre platserna, jakttornet, fickan, lagningarna, två egenskaper per gubbe och en dator som klarar allt det. Slungan kan bygga på vedtravens regler och hundarna på Majors. Kampanjens sista uppdrag, det enda där gubben är med, provspelas om.

**Kan vänta:** fler saker till fickan, platser i kampanjen, och en ny tagning i filmen.

**Risken** är datorn och balansen. Blir de inte bra i tid går det att stanna vid platserna och lagningarna, utan egenskaper och ficka, för arbetet är detsamma fram till dess.

## 5. Svaren

Aron svarade på allt den 27 december.

1. **Vägen:** grundförslaget. De andra två var bara platserna, utan egenskaper och ficka, och gubben som en hjälte med fyra egenskaper och saker att köpa.
2. **Vem som tar en plats:** bara gubben.
3. **Vimpeln** hänger kvar när han går.
4. **Platserna ger** litet till gården varje dag och en sak till gubben.
5. **Gubben** är värd ungefär tre räfsor.
6. **Borta** är han som nu: tre minuter och vägen hem.
7. **Platserna** är ett val för matchen, på från början.
8. **Klockan, slungan, visselpipan och termosen** kommer alla till utgåvan.

Till det kom tre saker: jakttornet ska med, platserna ska spridas ut, och snåret ska avgöra lika ofta som förut.

---

**Fler siffror** (mätt). Första soldaten mellan två datorer på normal: minut 36 i hälften av matcherna, tidigast 32, och första slaget minut 39. En människa hade sin första räfsa i minut 22 till 28. Gubbens väg på Grannarna: 52 sekunder från Algot till Dansbanan och 45 till Hållplatsen, 79 och 29 från Holger. Till de fyra platserna tillsammans har Algot 199 sekunder och Holger 187. På de andra kartorna för två skiljer det 1 till 8 procent. På Hallonbacken, för fyra, skiljer det 14, och där behöver rutorna flyttas. Rutorna är ett utkast som kartornas del gör färdigt. Datorn i provet vet inte att den får en gåva, så en människa kan ha större nytta av den. Räkna om: `dotnet run --project sim.cli -c Release -- platserna`.
