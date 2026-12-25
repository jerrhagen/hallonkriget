# Helheten: håller spelet ihop?

Granskning i slutrundan (F7), 24 december 2026, på grenen `claude/f7-helheten` från main `2c5a0786`. Jag har tittat på spelet som någon som inte har byggt det: alla menyer och flikar, en gård på alla fem kartorna vid start och efter 40 minuter, slagsmål, dygnet runt och i regn. Frågan var inte om varje del är bra, utan vad som skaver där de möts.

## Kort svar

Ja, det är en och samma bilderbok hela vägen, från menyn till dagboken. Typsnitt, ramar och färger är desamma överallt, och figurerna, husen och ikonerna hör ihop. Det som skar sig låg nästan bara i det som kom in samma vecka och ritades var för sig: backarna, ljuset och naturen. Allt på listan nedan utom en rad från rådgivaren gick att rätta i vyn och texterna, och är rättat.

**Bäst nu:** gården efter 40 minuter, när allt arbetar samtidigt på stigarna. Natten med tända fönster. Bilderboken, tidningen och kartbordet, och texterna: de låter som en och samma berättare.

**Svagast nu:** marken närmast stugan är likadan på alla fem kartorna, eftersom starten ska vara rättvis. Kameran visar numera kartans eget först (punkt 3), men man börjar bygga på samma gräs.

## Listan, efter hur mycket det stör

| | Vad | Läge |
|---|---|---|
| 1 | Stödmurar och slänter kring husen var avklippta rakt av och låg tvärs över stigen | rättat, och sedan F32 finns de inte alls |
| 2 | Vägar, stenar och vita blommor lyste klarblå om natten | rättat |
| 3 | Alla fem kartorna börjar med samma bild | rättat, utom mot andra |
| 4 | Träden döljer huset som står bakom dem | rättat för dörren, och för hela det hus man har valt |
| 5 | Stenarnas och djurens skuggor stod på högkant | rättat |
| 6 | Texten om Torpet rann ut ur sin ruta i Nytt spel | rättat |
| 7 | Jorden framför varje dörr slutade i ett rakt streck | rättat |
| 8 | Några texter beskrev ett äldre spel | rättat |
| 9 | Handbokens bilder var äldre än ljuset och skogen | rättat |
| 10 | Strecken i backarna hade taggiga kanter | rättat |
| 11 | Raden vid musen kunde hamna bakom poängrutan | rättat |
| 12 | Fältet för värdens rad i Flera spelare förklarade fel sak | rättat |
| 13 | Folkfliken är ett rutnät utan rubriker | rättat |
| 14 | Tjärnens blå är starkare än allt annat på kartan | rättat |
| 15 | Det regnade på midsommarförmiddagen, och några rader i kampanjen sade emot klockan och vädret | rättat |
| 16 | Efter ett vunnet slag råder Sixten en att ta något av grannen, också i uppdrag där grannen inte har någon gård | kvar |

## Rättat

### 1. Murarna och slänterna

Muren var en remsa som klipptes av i vardera änden, även där backen bara var några punkter hög, och hörnet var en grå kil. Vid dörren låg den tvärs över stigen. Nu står det en mur bara där fallet är minst ett stenskift högt. Annars ligger där några lösa stenar, stigen går fri, muren slutar i en hög stenar och slänten har en mjuk kant (`game/View/Terrace.cs`).

![Snickarboden och bärplockarstugan, före och efter](helheten/02-muren.jpg)

### 2. Natten

Nattens blå lades lika på allt. Det gröna klarade det, men ljust grus blev klarblått och vägen såg ut som en å genom gården. Stengärdsgårdar och prästkragar lyste också. Nu håller det som är grått, vitt eller bar jord sin färg (`mark.gdshader`, `dygn.gdshaderinc`). Folket syns lika bra som förut: `tools/lasbarhet.py` ger 98 till 118 procent av dagens kontrast klockan 20.30, 23 och 23 i regn.

![Myrbäcken klockan 23.30, före och efter](helheten/01-natten.jpg)

### 3. Matchens första bild

Matchen öppnade nära stugan, och där är marken likadan på alla kartor. Nu börjar en match från menyn vid hallonsnåret, som ligger olika på varje karta och är det man ska slåss om. Kameran står stilla där i två sekunder och glider sedan hem på drygt två (`game/Ui/OpeningView.cs`, samma som uppdragen har). Tiden står stilla så länge, och ett klick eller en tangent går hem direkt.

Så här började alla fem förut:

![Den gamla starten på de fem kartorna](helheten/03-kartorna.jpg)

Så här börjar de nu:

![Den nya starten på de fem kartorna](helheten/03-oppningen.jpg)

Mot andra spelare finns ingen öppning. Jag provade en kortare med två fönster mot varandra. Tiden går där, och den som hade den långsammare starten såg den aldrig, medan den andre tappade sina första sekunder. Lobbyns karta visar redan var snåret ligger. En laddad match och en repris börjar också som förut.

### 4. Träden framför husen


På Skogstjärnen kan ett träd stå så att man inte ser dörren. Folk bakom träd syns redan, för då blir trädet bara tusch. Nu gör träden likadant framför dörren till varje hus, och framför hela det hus man har valt (`game/View/Undergrowth.cs`). Taket och väggarna på ett hus som inte är valt kan fortfarande skymmas. Inga träd fälls, och man får bygga där man fick förut.

![Dörrarna i skogen, före och efter](helheten/04-dorren.jpg)

![Åkern på Skogstjärnen när den är vald, före och efter](helheten/04-skogen.jpg)

### 5. Skuggorna

Skuggan av en sten eller ett djur var lika hög som tinget självt och såg ut som ett hål i marken. Nu ligger den ner och börjar vid foten (`skuggbild.gdshader`). Husens, trädens och folkets skuggor är orörda.

![Stenarna klockan 07](helheten/05-skuggor-stenar.jpg)

![Major klockan 07](helheten/05-skuggor-major.jpg)

### 6 och 12. Menyerna

Rutan om Torpet i Nytt spel har fått en kortare text som ryms, också med stort gränssnitt. I Flera spelare står det nu "Raden från värden, eller en adress" i stället för "HALLON-… eller en adress".

![Nytt spel, före och efter](helheten/06-nytt-spel.jpg)

### 7. Jorden framför dörrarna

Varje hus har en bit trampad jord i sin bild, och den tog slut där bilden tog slut. Det blev ett rakt streck över stigen vid varje hus på gården. Nu tonar den ut ojämnt (`hus.gdshader`, `husbygge.gdshader`). Bilderna är inte omritade.

![Stugan på Skogstjärnen, före och efter](helheten/07-tomten.jpg)

### 8. Texterna

Jag har läst rådgivarens rader, Gårdsboken, häftet, tidningen, `CHANGELOG.md` och `docs/installera.md` mot spelet. Det som var fel:

- Mejeribilen kommer klockan åtta. En rad om grannens mjölkpall och `docs/gomt.md` hade kvar den gamla tiden.
- Skogshuggaren fäller träd, inte bara granar, sedan björk, asp, rönn och tall kom till.
- Cykelkåren kan storma, och det stod inte i handboken.
- Handboken säger nu att mörker och regn inte ändrar något i ett slagsmål. Den frågan ställer sig alla när ljuset växlar.

### 9. Handboken

Alla fjorton bilder ur spelet är tagna om med `python tools/handbok.py --bilder`, och häftet är byggt om (32 sidor). `--kontrollera` säger att det stämmer med datan.

### 10. Strecken i backarna

![Före och efter](helheten/10-strecken.jpg)

### 11. Raden vid musen

Raden som säger varför ett hus inte går att ställa på en plats låg under poängrutan i övre högra hörnet. Den ritas nu sist, alltså överst (`game/Ui/Hud.cs`).

### 13. Folkfliken

Fliken var ett enda rutnät av små bilder som liknar varandra. Nu har den samma rubriker som byggfliken (Grunden, Mat och foder, Djur, Hantverk, Armé, Försvar), så att man letar på samma ställe i båda. Bäraren, hantlangaren och rekryten står kvar först. Allt ryms utan att rulla i 100 procent. I 115 procent får man rulla lite.

![Folkfliken, före och efter](helheten/13-folkfliken.jpg)

### 14. Tjärnens blå

Vattnet var kallare och starkare än allt annat på kartan. Nu är det gråare och grönare, och om natten är det mörkt i stället för klarblått (`mark.gdshader`). Provat klockan 07, 12, 20.30 och 23.30 och i regn.

![Tjärnen, före och efter](helheten/14-vattnet.jpg)

### 15. Kampanjen mot spelet som det är nu

Jag har läst alla tio uppdragens texter, berättaren, tidningen och dagboken rad för rad. Berättelsen och datumen håller. Det som var fel kom av att klockan, vädret och balansen har ändrats sedan texterna skrevs:

- **Regnet:** den första förmiddagen ska vara solig, men det räknades från måndag, och uppdragen börjar på andra veckodagar. På midsommarafton regnade det efter en och en halv minut. Nu är de sex första timmarna torra i varje match och uppdrag (`game/View/Weather.cs`).
- **Gässen:** berättaren sade "Fred råder, tills vidare" när den första soldaten ryckte in, två dagar efter krigsutbrottet.
- **Kaffebrist:** mejeribilen skulle komma "om femtio minuter", men den kör förbi varje morgon klockan åtta. På gården återstod "en böna", men i boden ligger sex koppar. Sixten räknade till femton man vid pallen, och de är elva.
- **Stenbacken:** backen skulle vara röjd "när veckan är slut", men uppdraget börjar en lördag och tar slut på tisdagen.
- **Tidningen:** en annons sade att det inte hade regnat. Ibland har det det.

![Midsommarafton klockan 10.11, före och efter](helheten/15-midsommar.jpg)

Uppdrag 1 har jag spelat för hand efter Sixtens råd: klart på tolv minuter, och varje råd kom i rätt ordning. Uppdrag 5, 7 och 10 har jag följt från början till slut, med uppdragets egen spelplan vid spakarna och en bild var tredje minut. De tog 15, 17 och 32 minuter enligt skylten på slutet. Varslen, berättaren, målens ruta och skylten på slutet sade samma sak som det som hände på kartan. Från uppdrag 10 klickade jag mig vidare genom rapporten, tidningen, epilogen och eftertexterna och tillbaka till kartbordet.

![Uppdragen 5, 7 och 10 och epilogen](helheten/16-uppdragen.jpg)

## Kvar

### 16. Rådet efter ett vunnet slag

- **Fel:** "Vill du ta något av grannen är det nu" och "Det är oftast då man går dit" sägs också i uppdrag 5 och 7, där Holgers folk kommer utifrån och det inte finns någon gård att gå till.
- **Borde vara:** de två raderna sägs bara när grannen har hus på kartan.
- **Storlek:** liten, men det är ett villkor i rådgivaren och hör till speltestets session.

### Berättelsens dagar och klockans

Sidorna efter ett uppdrag har fasta dagar ("Sixtens dagbok, söndag"), men klockan i spelet kan ha hunnit till måndag eller tisdag när uppdraget är klart. Jag har låtit det vara: berättelsen följer 1958 års almanacka, och tidningen och nästa uppdrag hänger på samma dagar. Texter som visas medan man spelar ska däremot stämma med klockan.

## Vad jag har tittat på

- **Skärmar:** huvudmenyn, Nytt spel, Flera spelare och lobbyn, Repriser, Inställningar, kartbordet, alla fyra flikarna, sidorna för hus, person, grupp och grannens hus, menyn i spelet, Gårdsboken, bilderboken, tidningen, epilogen, dagboken och de tre slutscenerna. Menyerna mest i 1280 × 720, gårdarna mest i 1920 × 1080.
- **Gårdar:** alla fem kartorna vid start och efter 40 minuter. Myrbäcken klockan 04, 07, 12, 15 i regn, 20.30 och 23.30, efter sista ändringen. Slagsmål klockan 07, 12, 20.30 och 23.30, och ett i regn på Slätten.
- **Storleken 130 procent:** spelet erbjuder bara 85, 100 och 115. Jag provade 130 med `--storlek=130`. Allt gick att läsa, men fem av Gårdsbokens 151 sidor blev 4 till 11 enheter för breda. I 100 och 115 procent är ingen för bred.
- **Det som inte var fel:** flaggor och markeringar syns om natten, skuggor över vatten ser rätt ut, och inget djur stod på fel plats i fem minuter på Slätten och Myrbäcken (`Viltprov --kontroll=5`).
- **En repris** med en riktig fil (`sim.tests/Replays/brodgarden.hkr`), på slutet av matchen.
- **Prestandan:** Myrbäcken efter 40 minuter, två vyer klockan 12 och 23.30, två varv var före och efter. Ritningen tog i snitt 87,0 ms före och 86,5 ms efter, alltså ingen skillnad utöver bruset. Datorn saknar grafikkort, så talen säger inget om hur fort spelet går på riktigt.
- **Inte granskat:** uppdrag 2, 4, 6, 8 och 9 i spel, bara deras texter. Slagsmål har jag inte sett på alla fem kartorna.

Reglerna i `sim/` och `net/` är orörda.
