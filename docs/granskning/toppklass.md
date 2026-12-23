# Håller det toppklass?

Granskat den 23 december 2026, med skärmbilder och bildserier ur spelet. Spelet i bilderna är main vid `4879d1a`; Logens, Lanthandelns och grannens paneler är från `7cc90a7`, som bara skiljer i ljudet. Ingen kod är ändrad. Det som `dagbocker.md` och `kod.md` redan tar upp upprepas inte, och det som F9 och F12–F24 redan ska göra nämns bara där deras uppdrag ser ut att missa något.

## Kort svar

**Husen, figurerna, föremålen och texterna håller. Det som drar ner är hur de är uppställda.** En stuga i närbild (`43-stugan-nara.jpg`) platsar i en tryckt bok. Zooma ut ett steg och samma stuga står på en nästan tom gräsmatta, med fjorton personer i en trave framför dörren, i en ram med hackiga kanter och med spelmotorns eget typsnitt.

Flera av de tio går fort: slumpen i nummer 2, inställningen i 5, typsnitten i 6 och raderna i 10. Börja med 5. Den är en siffra i en inställningsfil och gör varje bild i spelet jämnare.

De tio i en bild för mobilen: `toppklass/topp-tio.jpg`. Bildnamnen nedan ligger i `docs/granskning/toppklass/`.

## De tio som drar ner mest

### 1. Folk står i travar

![](toppklass/01-hogen.jpg)

- **Fel:** Varje match börjar med fjorton personer på en yta stor som en dörrmatta. Huvudena sticker upp ur varandra som en totempåle, och alla tittar åt samma håll. De står likadant en minut senare om man inte har byggt något. Samma sak händer med armén på kafferasten: traktor, suggor och ryttare ligger i samma hög, med skyltarna ovanpå. Det första man ser av ett spel om folk är alltså en klump.
- **Borde vara:** En morgon på gården. Någon sitter på trappan, två pratar vid brunnen, en bär ved. De lediga sprids över gårdsplanen, på bänken, vid muren, i gräset, högst en på varje fläck.
- **Hur:** Det går att göra bara i vyn: den som är ledig får en egen plats nära den ruta där reglerna har ställt hen. F9 gäller striden och vilorörelser och ser inte ut att täcka detta. Skicka med det dit.
- **Storlek:** medel.

### 2. Kartorna är samma tomma gräsmatta

![](toppklass/02-kartorna.jpg)

- **Fel:** De fem kartorna har olika sjöar och skogar men exakt samma mark. Den övergivna vagnen i ringen ligger på samma ruta på alla fem. Det gör gräsets fläckar, stenarna och blommorna också, för slumpen i `TerrainProps` räknas bara ur rutans koordinat. Sjön på Grannarna är nästan fyrkantig, och mellan sakerna finns ingenting. Hallonsnåret, som spelet är uppkallat efter, är några buskar i gräset (`19-hallonsnaret.jpg`).
- **Borde vara:** Fem platser man minns. Myrbäcken är blöt, Slätten har gamla åkerlappar och en allé, Skogstjärnen är mörk. Varje karta har tre–fyra egna ting som inte finns på någon annan: en milsten, en ödestuga, en badbrygga, en midsommaräng. Snåret är det man ser först.
- **Hur:** Kartans namn in i slumpen är en rad och bör göras genast. Sedan ritas kartorna om för hand, en i taget. F15 och F16 ger björkar, diken och kullar men inte det här: med samma slump hamnar björkarna också på samma ställe överallt.
- **Storlek:** litet för slumpen, stort för platserna.

### 3. Kampanjens gård står på hyllor

![](toppklass/03-hyllorna.jpg)

- **Fel:** Torpet i uppdragen är två till fyra raka vågräta rader med hus, som varor på en hylla, med stigar i räta vinklar. Det är den gård en ny spelare ser först och längst. I en vanlig match ställer datorn ut husen mycket bättre (`21-overblick-torpet.jpg`).
- **Borde vara:** En gård som har vuxit fram kring en gårdsplan: stugan snett mot vägen, hönshuset bakom, åkrarna utåt, stigar som svänger. Att det är samma gård som växer från uppdrag till uppdrag är bra och ska vara kvar.
- **Hur:** Flytta husen i `data/campaign/maps/`. Spelplanerna som prövar uppdragen måste följa med. F18 handlar om text och bild kring uppdragen och ser inte ut att röra kartorna.
- **Storlek:** medel.

### 4. Kafferepet är tomt

![](toppklass/04-tomma-bordet.jpg)

- **Fel:** Bordet under äppelträdet är gårdens hjärta och spelets bästa idé, och det sitter aldrig någon där. Åtta bilder under 200 sekunder, från minut 30, med omkring femtio personer på gården: ingen vid bordet. I reglerna tar måltiden ingen tid, och vyn låter den som åt sitta kvar i 2,2 sekunder. En mätt person kommer tillbaka efter fjorton minuter, så med sextio personer sitter det i snitt någon där en sjättedel av tiden.
- **Borde vara:** Alltid några runt bordet. I Knights and Merchants såg man folk sitta och äta på värdshuset. Här borde man se dem hälla upp, skåla, somna och jaga bort Sixten.
- **Hur:** Låt måltiden ta 20–30 sekunder i reglerna och ge bordet platser. Det påverkar balansen och hör därför ihop med F7. Billigare: låt vyn sätta lediga vid bordet.
- **Storlek:** litet i vyn, medel i reglerna.

### 5. Hela spelet ritas grynigt

![](toppklass/05-grynigt.jpg)

- **Fel:** Ramar och knappar har trappsteg i kanterna, och tunna tuschlinjer blir hackiga när bilden förminskas. Inställningen `default_texture_filter=3` i `project.godot` betyder närmaste pixel, som passar pixelgrafik. Ramarna finns dessutom bara i enkel storlek, så på en vanlig skärm i full HD förstoras de en och en halv gång.
- **Borde vara:** Mjuka linjer. Till höger i bilden är samma spel med värdet 2. Jag provade det och ställde tillbaka det.
- **Hur:** Byt 3 mot 2, se efter att inget blir för suddigt, och rendera ramar och knappar i dubbel storlek. Mät bildtakten före och efter.
- **Storlek:** litet.

### 6. Bokstäverna är spelmotorns egna

![](toppklass/06-typsnittet.jpg)

- **Fel:** Det finns inget typsnitt i projektet. Allt skrivs med det som följer med Godot: knapparna, tidningen, systerns brev och Sixtens handskrivna dagbok. Skylten är målad för hand, och allt under den ser ut som en webbsida. Det avslöjar mest av allt att ingen har bestämt.
- **Borde vara:** Två eller tre typsnitt med uppgift: en läsbar bokstil från tiden för gränssnittet, en handstil för dagboken och breven, och en tidningsstil för bygdens tidning och berättaren.
- **Hur:** Fria typsnitt med öppen licens. Kontrollera å, ä, ö, siffrornas bredd och att den längsta raden får plats i varje panel. F18 och F21 skriver mycket ny text, så välj innan de är klara.
- **Storlek:** litet till medel.

### 7. Samma hus är samma stämpel

![](toppklass/07-stamplarna.jpg)

- **Fel:** Varje hus finns i en bild per läger. En gård har tre–fyra skogshuggarkojor, vedbodar och sågbodar, och de är lika in i minsta fläck: samma lagning i taket, samma lutning, samma blomma i torvtaket. Hos folket är alla bärare också samma kropp, rock och mössa; bara mössans färg växlar.
- **Borde vara:** Två eller tre varianter av de hus man bygger flera av, och några fler ansikten och jackor på bärarna.
- **Hur:** Husen ritas av kod, så en variant kan vara andra värden: spegelvänt, annan lagning, annan sak vid väggen. Bildminnet växer; stäm av med F19.
- **Storlek:** medel.

### 8. Folket går inte att klicka på

![](toppklass/08-klick-pa-folk.jpg)

- **Fel:** Bäraren i ringen är klickad på. Ingenting händer. Man får veta något om en person bara när hen gör något konstigt, som att röka eller springa. I Knights and Merchants klickar man på vem som helst och ser vem det är, vad hen gör och hur hungrig hen är.
- **Borde vara:** Ett klick ger en liten sida: ansikte, namn, yrke, humör och en rad om vad hen gör. *Bärare. Edvin. Går till Kvarnen med en kärve. Tänker på pannkakor.* Spelets röst är det bästa det har, och här kan den synas var som helst och när som helst.
- **Hur:** Uppgifterna finns redan i `GameState`. Namnen kan räknas ur personens nummer i vyn. Samtidigt: Algot heter "Gubben" när man klickar på honom, i båda lägren. Han och Holger ska ha sina namn.
- **Storlek:** medel.

### 9. Hjälpen på marken ser ut som felsökning

![](toppklass/09-rutorna.jpg)

- **Fel:** Planerade stigar är genomskinliga fyrkanter. Platsen som når skogen är ljusblå rutor med trappkant. Huset som ska ställas ut ligger under ett rött och grönt rutnät, och räckvidden är en hårtunn cirkel. I en akvarell är det här det enda som är ritat av en dator. De planerade stigarna ligger dessutom kvar på kartan i många minuter.
- **Borde vara:** Samma hand som allt annat. Kritstreck och pinnar finns redan: ringen runt ett valt hus och de små vimplarna är fina. Ta bort fyrkanterna och låt vimplar med snöre visa stigen. Kritstreck runt skogen, och ett rött kryss på den ruta som är upptagen.
- **Hur:** `MapOverlay.cs`. Kryssen hjälper också den som inte ser skillnad på rött och grönt (`29-rodgron.jpg`).
- **Storlek:** litet till medel.

### 10. Slaget slutar utan besked

![](toppklass/10-slaget.jpg)

- **Fel:** Berättaren skriver *Gåsskvadronen mötte traktorn. Utgången oviss.* Sedan sägs aldrig hur det gick. I matchen ovan gick nitton av våra 24 hem på ungefär en minut, och nästa rad från berättaren handlar om grannens hund. Siffrorna finns först i dagboken när matchen är slut. Medan det pågår syns inte heller hur många som är kvar på någon sida.
- **Borde vara:** En rad när det har varit tyst en stund: *04.57, vid Rosteriet. Av våra gick nitton hem. Av deras tolv. Gåsen Berta håller ställningen.* Och två små tal på lappen medan det pågår.
- **Hur:** `MatchMemory` räknar redan det dagboken skriver. Raderna läggs i `berattaren.json`.
- **Storlek:** litet.

## Nästan med på listan

- **Klockan stämmer inte med något.** Uppdrag 1 utspelar sig på midsommarafton, och i spelet står det *Måndag 00:23* (`12-klockan.jpg`). Varje match och uppdrag börjar måndag vid midnatt, i fullt solsken, och söndagens rad om att kyrkan är välbesökt kommer klockan noll. **Det måste avgöras före F15**, som ska följa klockan: annars blir den första bilden i varje match natt. Förslag: börja klockan sex på morgonen, och på uppdragets riktiga veckodag. Litet, men lanthandelns söndag och mejeribilen räknar med klockan.
- **Byggfliken är 33 små hus utan namn** (`11-byggfliken.jpg`). Raderna har en ordning men inga rubriker, så ordningen syns inte. Pris och namn kommer först när man pekar. På Storgården är nästan alla gråvita och går inte att skilja åt. Förslag: en kort rubrik per rad (*Skog, Åker, Djur, Kök, Verkstad, Krig*), pris under ikonen för det man pekar på, och blekt när varorna fattas. Medel.
- **Ett hus som står stilla ser ut som ett som arbetar** (`17-star-stilla.jpg`). Skogshuggarkojans utlager är fullt, och det syns bara när man klickar. Grupperna har redan skyltar för kaffe och mat; ge husen samma skylt med varan som saknas. Litet.

## Allt jag fann

*Stör*: man retar sig på det. *Märks*: man ser det. *Petitess*: bara den som letar.

### Första minuten

| Vad | Bild | Allvar | Förslag |
|---|---|---|---|
| Från menyn till gården, kartbordet och tillbaka klipper det rakt av | ingen, prövat bildruta för bildruta | Märks | En sida som vänds, en halv sekund |
| Uppdrag 7 handlar om snåret men börjar vid stugan, med snåret utanför bilden | `18-uppdrag-7-start.jpg` | Stör | Låt kameran visa målet först och sedan gå hem |
| Fortsätt är grå och överst bland de första knapparna för den som aldrig har spelat | `45-huvudmenyn.jpg` | Petitess | Göm den tills det finns något att fortsätta |
| Kartan i Nytt spel har prickar och fläckar utan förklaring | `24-nytt-spel.jpg` | Märks | Rita små hus i stället för den röda och den svarta pricken |
| Frö står bland valen som alla ska göra | `24-nytt-spel.jpg` | Petitess | Göm det bakom *Mer* |

### Gränssnittet

| Vad | Bild | Allvar | Förslag |
|---|---|---|---|
| Rådgivarens bubbla täcker ofta det han pratar om. Här säger han *Klicka på Snickarboden* och ligger ovanpå den | `16-bubblan-tacker.jpg` | Stör | Bubblan flyttar sig när målet ligger under den |
| Muspekaren är datorns vanliga pil hela tiden, också när ett högerklick skulle anfalla | syns inte på skärmbild, prövat i koden | Märks | Egna pekare: hand, spade, räfsa, kofot |
| Lillstugans och Logens sidor krymper så att rubrik, kryss och knappar får andra mått än på andra hus | `13-husens-paneler.jpg` | Märks | Rulla i stället för att krympa |
| Ett klick på grannens hus ger en tom sida med ordet *Grannens* | `14-logen-handeln-grannens.jpg` | Märks | En bild och en rad i Sixtens ton |
| Husens sidor säger vad som ligger inne men inte vad som blir av vad, eller hur fort | `13-husens-paneler.jpg` | Märks | En rad med recept: tre ikoner, en pil, en ikon |
| Logen visar tal på tre sätt: *3*, *3/5* och *12/10*, i rött och svart | `14-logen-handeln-grannens.jpg` | Märks | Alltid *har/behöver* |
| Lanthandelns byten går inte att läsa: vad ger man och vad får man? | `14-logen-handeln-grannens.jpg` | Märks | *2 ved → 1 kaffe* på knappen |
| Förrådet är 33 ikoner där de flesta visar noll | `15-forrad-folk-arme.jpg` | Märks | Visa det som finns först, resten mindre |
| 31 profiler i mössa ska skiljas åt på knappar stora som en tumnagel | `15-forrad-folk-arme.jpg` | Märks | Större huset, mindre huvudet |
| Paus syns bara på att klockan blir röd | `27-pausmenyn.jpg` | Märks | Texten *Paus* eller ett blekare papper |
| Två sparade spel ser likadana ut i listan | `26-ladda.jpg` | Märks | En liten bild av gården och *snabbsparat* eller *när du gick* |
| Spelet sparar själv bara när man lämnar det. En krasch kostar hela matchen | prövat i koden | Stör | Spara var tionde minut och behåll de tre senaste |
| Inställningarna saknar fart på kartan, av och på för rullning vid kanten och textstorlek för sig | `25-installningar.jpg` | Märks | Lägg till de tre |
| Tangentbordet går att använda i menyerna men det syns inte vilken knapp man står på | prövat i koden | Petitess | Rödpennans ring runt den |

### Att bygga och sköta gården

| Vad | Bild | Allvar | Förslag |
|---|---|---|---|
| Grusvägarna är så breda och ljusa att de tar över bilden. En gård ska ha stigar, inte landsvägar | `21-overblick-torpet.jpg` | Märks | Smalare, gräs i mitten, mörkare ton |
| Man ser inte var varorna fastnar utan att klicka hus för hus | `17-star-stilla.jpg` | Stör | Skyltarna ovan |
| Rök är tre–fyra bomullstussar på rad | `32-roken.jpg` | Märks | En sammanhängande slinga som tunnas ut |
| En ljus rund fläck sticker fram bakom skogshuggarkojan, som en rest av stigen under huset | `32-roken.jpg` | Petitess | Låt stigen sluta vid dörren |
| Staketet som går uppifrån och ner ser ut som en stång | `28-staketet.jpg` | Märks | Rita det snett uppifrån, som muren |

### Folket i vardag

De omritade figurerna håller i alla zoomlägen: på nära håll har de ansikten, och på håll räcker ytterkonturen mot både grus och gräs.

| Vad | Bild | Allvar | Förslag |
|---|---|---|---|
| Sjuttio personer på gården, och åtta i bild. Myllret finns inte | `33-vardagen.jpg` | Märks | Lediga som syns: på bänken, vid muren, i gräset. Hänger ihop med 1 och 4 |
| Två bärare intill varandra går i takt | `33-vardagen.jpg` | Petitess | Olika steglängd per person |

### Armén och striden utanför F9

| Vad | Bild | Allvar | Förslag |
|---|---|---|---|
| Rastens skyltar är större än soldaterna och ligger ovanpå dem och varandra | `01-hogen.jpg` | Märks | En skylt per samling |
| Ordern syns som ett litet vitt kryss i ett par ögonblick | `31-ordern.jpg` | Märks | Vimplar där raden ska stå, tills de är framme |
| Högafflar och kastrullock kvar i gräset syns en stund och är sedan borta | `44-efter-slaget.jpg` | Petitess | Låt dem ligga en dag, eller låt någon hämta dem |

### Världen

| Vad | Bild | Allvar | Förslag |
|---|---|---|---|
| Hela gården är full av hus men tom mellan dem. Bara kafferepet har ett träd | `22-storgarden.jpg` | Märks | Små ting som växer fram mellan husen: vinbärsbuskar, vedtrave, cykel, trädgårdsland |
| Storgården är Torpet i vitt: samma tomt, samma stigar, samma platser när datorn bygger | `22-storgarden.jpg` | Märks | Allé, flaggstång och räta gångar hos Holger, slingrigt hos Algot |
| Skogens kant är en lodrät vägg av samma gran | `21-overblick-torpet.jpg` | Märks | F15 tar det; låt den tunnas ut mot ängen |

### Kampanjen som berättelse

Texterna är spelets starkaste del. Att bara ett uppdrag av tio har en bild efteråt tar F18 hand om.

| Vad | Bild | Allvar | Förslag |
|---|---|---|---|
| Epilogen läggs ovanpå kartbordets panel, så att avhuggna rader sticker fram bredvid den | `20-epilogen.jpg` | Stör | Göm panelen. Slutet förtjänar en egen skärm |
| Datumen i texterna och veckodagen i spelet säger emot varandra | `12-klockan.jpg` | Stör | Se ovan |

### Flera spelare

Lobbyn är tydlig, och beskedet när någon går är bra: *Lisa har lämnat. Datorn sköter gården nu.* (`30-flera-spelare.jpg`). Beskedet försvinner efter en stund. Chatt, pingar och anslutning utan adress ligger i F20.

| Vad | Bild | Allvar | Förslag |
|---|---|---|---|
| Ingen paus i en match mot andra, och inget som säger varför | `30-flera-spelare.jpg` | Märks | Be om paus, och de andra ser vem som bad |

### Helheten

| Vad | Bild | Allvar | Förslag |
|---|---|---|---|
| Rött och grönt är enda skillnaden mellan rutor som får och inte får bebyggas | `29-rodgron.jpg` | Märks | Kryss, se 9 |
| Varningsskylten är en modern vägskylt | `16-bubblan-tacker.jpg` | Petitess | En handmålad skylt eller en röd vimpel |
| Bilden medan spelet startar är inte vald, så det blir motorns egen | prövat i `project.godot`, inte sett i bild | Stör | Skylten på papper. Stäm av med F23 |

### Det tekniska som märks

Mätt i 1920 × 1080 på Radeon 780M, medan andra program gick på datorn. F19 mäter på riktigt.

| Var | Bilder per sekund | Värst |
|---|---|---|
| Full gård, 103 hus och 179 personer, zoom 0,5 | 122 | 17,7 ms |
| Samma, zoom 1 | 164 | 13,8 ms |
| **Samma, helt utzoomat** | **51** | 27,3 ms |
| Stort slag, zoom 0,5 | 121 | 29,5 ms |

- Från start till meny tog det 13–17 sekunder i utvecklingsläge. Det är inte mätt i en färdig utgåva.
- 1280 × 720, 2560 × 1440, 1024 × 768 och 2560 × 1080 ser rätt ut, och panelen håller sina mått (`23-bred-skarm.jpg`).

## Det här håller och ska inte röras

- **Husen i närbild** (`43-stugan-nara.jpg`). Stegen på taket, stövlarna vid trappan, kaffepannan som skorsten på Rosteriet.
- **Kartbordet** (`40-kartbordet.jpg`). Trä, veck, rödpenna, kaffeflärn. Den bästa skärmen i spelet.
- **Slutscenen och dagboken** (`41-slutscenen.jpg`, `42-dagboken.jpg`). Muren, termosen, kaffefläcken på högersidan. Byt bara typsnittet.
- **Texterna.** Berättaren, Sixten, Holgers insändare och systerns brev. *Vi har tagit en mjölkpall. Jag vill att det står så.*
- **De omritade figurerna**, i alla zoomlägen.
- **Varorna vid husen.** Brödhögen, fiskarna, veden: man ser vad som finns utan en siffra.
- **Redskapen i gräset efter ett slag** (`44-efter-slaget.jpg`). Ingen dör, och det syns ändå vad som hände.
- **Rödpennans ring och kritstrecket.** Så ska alla markeringar se ut.
- **Panelens trä och papper**, när kanterna är mjuka, och de korta förklaringarna när man pekar.

## Det jag inte kunde granska

- **Ljudet.** Jag hör inte. Jag har inte bedömt de nya inspelningarna, musiken eller om ett klick låter.
- **Rörelsen som helhet.** Jag såg bildserier, inte film. Ryck, flimmer och om det känns mjukt måste en människa avgöra. Den gryniga ritningen (5) borde ge flimmer när kartan rullar, men det är en slutsats och inget jag har sett.
- **Känslan i musen.** Klicken kom från ett skript. Rullning vid kanten, drag och zoom med hjulet är inte prövade för hand.
- **Startbilden.** Den visas innan spelet kan ta en skärmbild.
- **En färdig utgåva**, Mac, en riktig bred skärm i helskärm och en långsam dator.
- **Uppdragen från början till slut.** Jag såg starten på uppdrag 1, 3, 5, 7 och 9 och läste texterna i alla tio. Bilden efter ett uppdrag bedömde jag från äldre bilder och bildfilen.
- **En match mellan människor** över internet. Jag körde två fönster på samma dator.
- **Om det är roligt.** Det står i `dagbocker.md`.
