# Surfplattan

Samma spel på en surfplatta med Android, tänkt för en Lenovo Tab P11 Plus och för en familj med fler spelare än datorer. Det började som ett prov med mus (F42), och nu görs styrningen om för fingrar del för del (F44). Sedan den 27 december hör plattan och telefonen till den första utgåvan (Arons beslut). Hur man installerar det står i [installera.md](installera.md), och varför det är gjort så här i [beslut.md](beslut.md) under F42. Den som vill ändra något själv börjar med [Rätta ett litet fel själv](#rätta-ett-litet-fel-själv).

**På en riktig platta går det, men långsamt.** Aron körde 0.9.1 på sin Lenovo Tab P11 Plus den 31 december 2026: 8 bilder i sekunden i menyn och 6–7 i en match. Grafikkretsen hinner troligen inte med marken (`docs/granskning/slutgranskning/prestanda.md`). På en riktig telefon, en Pixel 9, går det sedan den 27 december 2026. Det som står som provat är provat i en Android-emulator, som har en vanlig datorprocessor och ritar utan grafikkort, och på en dator med `--surfplatta`.

## Vad som skiljer sig

Allt frågar `Tablet.IsOn` (`game/Scenes/Tablet.cs`), som är sant på Android och med `--surfplatta` på en dator. Annars är det falskt, och då är spelet precis som förut.

| | På plattan | Var |
| --- | --- | --- |
| Kartans bilder | Hela från början, som på en dator. Lätta går att välja under Inställningar: då är figurerna och markens mönster i halva upplösningen. Vad det kostar: [Bilderna och minnet](#bilderna-och-minnet) | `View/LightPictures.cs` |
| Kartans upplösning | Full från början, som på en dator. 3/4, 2/3 och Halv går att välja under Inställningar: då ritas kartan i färre punkter och förstoras, och gränssnittet är lika skarpt. Förvalet är en rad, `Tablet.WorldPoints`. Hur det är gjort och vad det ger: [rapporten](granskning/slutgranskning/varldens-upplosning.md) | `View/WorldSurface.cs` |
| Träden i vinden | Löv för löv från början, som på en dator. Enkelt går att välja under Inställningar: då gungar trädet i ett stycke. Det ligger bredvid Kartans bilder, med en rad om att det är dem man ställer ner om spelet hackar | `Shaders/trad.gdshaderinc`, `Ui/Settings.cs` |
| Markens mönster | Nio lager i en bild i stället för nio bilder: en skuggare får bara läsa sexton | `View/GroundPatterns.cs`, `STAPEL` i `mark.gdshader` |
| Gränssnittet | Storleken Stor från början | `Ui/Settings.cs` |
| Fingrar | Egna grepp på kartan. I gränssnittet blir de en mus | `Scenes/Fingers.cs`, `Ui/MapTools.Fingers.cs` |
| Det man har i handen | En rad vid högra tummen: ordrarna till det man har valt, vad ett tryck gör, och kryss, bock och ångra. Bock och kryss under ett hus som ska ställas ut. Syns inte medan man spelar med en mus | `Ui/HandBar.cs` |
| Skärmtangentbordet | Bilden flyttar sig så att fältet syns | `Scenes/ScreenKeyboard.cs` |
| Raden överst | Knapparna är 9,5 mm i stället för 7, med mer luft. Lappen om paus är en knapp | `Ui/TopBar.cs`, `Ui/PauseSign.cs` |
| Arméfliken | Med fingrar: en ruta att kryssa i framför varje grupp, ett porträtt som visar den på kartan, namn under ordrarna och Välj alla. Anfall, Storma (eller Reträtt) och Halt ligger vid tummen i stället | `Ui/ArmyPage.cs`, `Ui/GroupOrders.cs` |
| Bakåtknappen | Är Escape | `Scenes/Spel.cs` |
| Hemknappen, eller skärmen släcks | En match mot datorn sparas och står i paus när man kommer tillbaka | `Gard.PutAside` |
| Ljudet och bilden när spelet lämnas | Tyst när spelet inte är framme, också för den som ångrar sig medan det startar, och aldrig kvar på svart skärm: [Den som lämnar spelet medan det startar](#den-som-lämnar-spelet-medan-det-startar) | `Scenes/Foreground.cs` |
| Frågan om ny version | Bara en utgåva som har en apk räknas, och Hämta öppnar [webbsidan](https://jerrhagen.github.io/hallonkriget/) i stället för GitHub | `Ui/NewVersion.cs` |
| Mätaren | Några rader längst ner: bilder i sekunden och minne, och under dem om spelet är i läget dator, platta eller telefon och varför, vad som styr, språket och bygget. Slås på under Inställningar | `Ui/FrameMeter.cs` |
| Prova vad som tynger | En knapp i Inställningar (på telefonen fliken Prova) för den som ska mäta på en riktig platta: marken i halv upplösning eller i enkla färger, och utan skuggor, växter, folk eller papper. Hela kartan i färre punkter är inget prov utan inställningen Kartans upplösning, och proven gör samma sak i varje steg av den. Var och en ändrar en enda sak, gäller direkt och sparas aldrig. Mätaren syns så länge något är på, och säger hur lång en bildruta är och hur mycket av den som är spelets kod, ritningen på processorn och väntan på grafikkretsen. `--prova=halvmark,mark,ljus,vaxt,folk,papper` slår på dem från början | `Ui/WeightTrials.cs`, `Ui/FrameMeter.cs`, `View/GroundCopy.cs` |

## Den som lämnar spelet medan det startar

Motorn pausar ljudet när spelet lämnas och ritar igen när det tas fram. Två gånger gör den det inte (Godot 4.4.1), och bägge händer den som trycker på hallonet och ångrar sig:

- **Ljudet blev kvar i en annan app.** Säger Android att spelet har lämnats innan motorn har ritat sin första bildruta kastas beskedet (`focusout` i `java_godot_lib_jni.cpp`). Spelet startar ändå, om det får rita så länge bytet av app syns, och sedan sjunger fåglarna.
- **Skärmen blev kvar svart, med ljud.** Spelet läser in sig i en enda lång bildruta. Lämnas det och tas fram igen under den, ritar bildrutan på en yta som är borta. Motorn minns att ytan var dålig (`mSurfaceIsBad` i `GLSurfaceView.java`) och märker inte att den har fått en ny.

`Scenes/Foreground.cs` finns bara på Android. Vid första bildrutan frågar den Android om spelet syns, och säger annars själv till motorn att det är lämnat. En vakt på en egen tråd tystar spelet när det lämnas mitt i en lång inläsning, och hämtar om ytan när spelet är framme igen men inte ritar på två sekunder. Raderna `Ljudet:` och `Skärmen:` i loggen säger när det händer. `--utan-vakt` stänger av den.

Ett hål finns kvar: den som lämnar spelet och tar fram det igen under motorns egen första bildruta, innan spelets kod har börjat, kan få en svart skärm. Den är en bråkdel av en sekund lång. Att lämna spelet en gång till hjälper.

Provet är `starten` i `tools/surfplatta_prov.py`, och det ingår i `prova`. I Actions går det för sig på en kvart med **Export** och valet `starten`, först utan vakten så att felen syns i loggen.

## Bilderna och minnet

Bildminnet i MB med telefonens skärm, 2424 gånger 1080, mätt den 31 december 2026. På en platta är det lika till på några få MB när. Lätta förut är från den 27 december.

| | Lätta förut | Lätta | Fulla |
| --- | --- | --- | --- |
| Huvudmenyn | 109 | 185 | 359 |
| Två gårdar, 40 minuter | 163 | 330 | 505 |
| Fyra gårdar, en timme | 173 | 370 | 544 |
| Fyra gårdar, två timmar | 177 | 394 | 568 |

Förut halverades allt på kartan. Husen och träden är ritade med två punkter per enhet, och med en syntes det redan utan att zooma att de var suddiga. Folket och djuren har nästan fem, så hälften av dem är skarpare än huset de står vid. Därför såg bärarna och vedtravarna skarpa ut bredvid suddiga hus.

Sedan den 31 december 2026 målas marken en gång och läses sedan (`docs/granskning/slutgranskning/malad-mark.md`). Det är 46 MB till i plattans storlek, och ungefär 25 till i regn och dis. Talen i tabellen är utan det.

**Räcker 4 GB?** Ja. Med den längsta matchen (fyra gårdar, två timmar), hela bilder och Googles tjänster igång var 1 092 av 3 624 MB lediga i en emulator med 4 GB. Spelet självt tog 511 MB och bilderna 552. Det gick fortfarande när provet hade tagit 1 800 MB till, som var så långt det prövade. Emulatorn ritar på datorns sida, så provet lägger bildernas vikt i plattans minne som slump. En riktig platta har egna appar igång och kan ha mindre ledigt. Provet körs för hand i Actions (`gh workflow run export.yml -f vad=minnet`) och tar ungefär en kvart. Kör det när bilderna har blivit fler eller större.

## Med mus

En mus med Bluetooth eller USB går samma väg som på en dator. Android ger spelet vänster, höger och mittenknappen, hjulet och var pilen är, och Godot gör det till samma händelser som på Windows. Pilen är Androids egen och inte spelets. Två knappar på en gång går inte: den andra hörs inte förrän den första är släppt. Spelet använder det inte.

Ingenting kräver ett tangentbord. Det tangenterna gör går att klicka på:

| Tangent | Utan tangentbord |
| --- | --- |
| Mellanslag och F | Knapparna i raden överst |
| 3 och 4 i en repris | Knapparna i reprisens rad |
| F1–F4 | Flikarna |
| Q, G och kofoten | Knapparna överst i byggfliken |
| B | Boken i raden överst. Ett hus står under Husen i boken |
| Escape | Menyn i raden överst, eller plattans bakåtknapp |
| F5 och F9 | Spara och Ladda i menyn |
| Enter och E mot andra | Knapparna Skriv och Peka |
| Pilar och WASD | Mittenknappen, musen mot kanten, eller minikartan |
| H | Klicka på gården i minikartan |
| Z, X och C | Knapparna i arméfliken när Algot eller Holger är vald |
| + och − | Hjulet |
| 1–9, Tab och tangenterna för gruppens order | Arméfliken |
| R | Ringarna i minikartan |
| Skift: fem på en gång | Klicka fem gånger |
| Skift: lägg till en grupp | Dra en ruta runt grupperna, eller kryssa i dem i arméfliken |

## Med fingrar

`Tablet.Fingers` är sant på en platta så länge det senaste som pekade var ett finger och ingen mus. Vilket grepp det är avgörs i `Scenes/Fingers.cs`, och vad det betyder på kartan står i `Ui/MapTools.Fingers.cs`.

**På kartan**

| Greppet | Gör |
| --- | --- |
| Tryck | Väljer det närmaste inom drygt fem millimeter: egna soldater först, sedan Sixten eller Major, hus och folk. På tom mark släpper det huset eller personen man hade valt |
| Tryck, med en grupp eller Sixten vald | En order: gå dit, anfall eller ta huset. Ett tryck på en egen grupp väljer den i stället, och på ett eget hus öppnas huset. Sixten eller Major släpps när ordern är given, en grupp är kvar. Algot och Holger tar inga hus, och trycker man på ett säger spelet det |
| Porträttet i hörnet | Visar rådet, och nästa tryck lägger undan det. Tassen med ordet Skicka ligger fast ovanför porträttet. Den väljer honom, flyttar kameran dit och lägger undan rådet, och raden överst under Armé gör samma sak. Är han vald släpper ett tryck på porträttet eller tassen honom (F49) |
| Dra | Flyttar kartan, som rullar vidare en bit när man släpper |
| Två fingrar | Flyttar kartan, och nyper man zoomar den mot fingrarna |
| Håll kvar | En ring fylls runt fingret på 0,4 sekunder. Med en grupp vald är den röd, och drar man sedan väljer man åt vilket håll gruppen ska stå. Utan någon vald är den svart, och drar man sedan blir det en ruta runt flera grupper |
| Krysset i raden vid tummen | Släpper det man har valt |

**Bygga**

- **Rutan om huset** (vad det gör, vad det kostar och Mer i boken) kommer vid ett vanligt tryck på huset i byggfliken. Den ligger kvar tills man trycker på samma hus igen, som då också väljs bort, eller rör vid kartan. Ett annat hus byter den. På telefonen ligger lådan kvar lika länge, så att man kan titta på flera hus i rad (`Card.Keep`, `Hud.TouchMap`). Stig, grus, gärde, staket och riv har namnet på knappen och drar man med direkt: där kommer rutan som förut när man håller kvar.
- **Ett hus** läggs mitt i bilden när man väljer det i byggfliken, bredvid rutan, på närmaste ställe där det går att bygga. Har man tittat så nära att det inte ryms där backar kartan så mycket att huset och knapparna får plats, och glider åt sidan om huset ändå hamnar under rutan (`MapTools.SetDownInView`). Det ligger kvar på marken medan man flyttar kartan. Ett tryck flyttar det dit, och tar man tag i det lyfts det så att det syns ovanför fingret. **Bocken** under huset ställer ut det och **krysset** lägger undan det. Är bocken blek går det inte, och varför står ovanför huset.
- **Stigen, gruset, gärdsgården och kofoten** drar man med ett finger, och då flyttar två fingrar kartan. Ett tryck på en ruta som bara är utlagd tar bort den, med samma verktyg som lade ut den; på datorn gör ett klick likadant. Mot skärmens kant rullar den av sig själv. Strecket får börja på en stig, en gärdsgård eller landsvägen och gå över den: där är det blekare, och bara det som saknas byggs och kostar (`MapTools.Trail`, lika med musen). **Ångra** tar tillbaka ett drag i taget, och bocken lägger undan verktyget. Grus som redan är lagt, och hus och gärdsgårdar som är rivna, går inte att få tillbaka så.

**Armén**

- **Vid högra tummen**, när en grupp är vald: **Anfall**, **Storma**, **Halt** och **Släpp**. Är gruppen låst i strid ligger **Reträtt** på Stormas plats, och hos den som skjuter jämt. Anfall och ett tryck på en fiende följer efter den, men släpper den som flyr mer än åtta rutor; ett tryck på en fiende utan Anfall går också, men står den i hallonsnåret går gruppen dit och håller snåret. Raden som säger vad ett tryck gör försvinner efter fem order.
- **I arméfliken** har varje grupp en ruta att kryssa i. Ett tryck på gruppen väljer bara den, ett tryck på rutan lägger till eller tar bort den, och ett tryck på porträttet visar var den är. Order som den valda aldrig kan ta emot ligger inte där: ingen Storma för slangbellorna, inga rader för traktorn. **Välj alla** tar alla som slåss, men inte hjälten och den som går runt med kaffet.
- **Algot och Holger** har sina egna knappar vid tummen: två egenskaper, det de har i fickan och Hem. På plattan ligger de bredvid de vanliga orderna, och på telefonen i stället för Anfall, Storma och Halt när gubben är vald ensam. Går en inte att använda är den blek och säger vad som fattas. Håller man kvar säger rutan vad den gör, och en ring på kartan hur långt den når (`Ui/HeroTricks.cs`).
- **Paus** släpps med knappen, eller med ett tryck på lappen som säger att det är paus.

**Platserna**

I en match med platser (F54) säger ett tryck på en plats vad den heter, vems vimpel som hänger där och vad den ger. Är Algot eller Holger vald är det en order att gå dit, och då är rutorna där gubben ska stå inringade kring de platser som inte är våra. Skylten ovanför platsen har en stapel som fylls medan någon tar den, och räknar sekunderna den sista minuten innan den ger sin gåva (`Ui/MapOverlay.Places.cs`).

**I gränssnittet**

- **Ett tryck** är vänsterklick, och rutan som förklarar det man tryckte på står kvar i fyra sekunder.
- **Håll kvar** på en knapp, en vara eller en rad visar rutan utan att trycka. Då stannar den, ovanför fingret eller bredvid panelen, och har knappar för det man kan göra: **−5 −1 +1 +5** i logen, skolan och lasset till en lagkamrat, spärra och släppa en vara, prioriteten, visa en grupp på kartan och **Mer i boken**. Den läggs undan med ett tryck bredvid, och det trycket gör inget annat. Bakåtknappen gör samma sak.
- **En vara i ett hus** öppnar rutan också med ett vanligt tryck. Spärren ligger på en knapp i den.
- **Flikarna, verktygen** och knapparna i ett hus har namnet på sig.
- **I menyerna** visar ett tryck på en rad, eller håll kvar på en knapp, det som på en dator står i en liten text vid musen.
- **Håll kvar på minikartan** är en order.
- **Dra** i en lista rullar den.

**Texterna**

Allt i spelet är skrivet för en mus: "klicka", "högerklicka", "håll skift". `game/Ui/FingerWords.cs` skriver om en text när den visas och någon spelar med fingrarna, så `data/` och datorns texter är desamma som förut. Det mesta är ett ord som byts. En mening där greppet är ett annat har en egen rad där. `FingerWordsTests` läser rådgivaren, uppdragen, handboken och gränssnittets kod och säger till om en ny mening skulle bli obegriplig. I Gårdsboken är sidan om tangenterna bytt mot en om greppen.

**Flera spelare**

- **Matcher i samma hem** står överst på sidan Flera spelare, med knappen **Gå med**. Plattan ropar var annan sekund i hemnätet det som ENet säger när det börjar ansluta, på port 7958, och en värd med öppen lobby svarar som på vilken gäst som helst (`game/Net/HomeSearch.cs`, `EnetCall.cs`). Värden behöver ingenting nytt: en dator är orörd, och har ingen port till öppen. Det behövs ingen ny behörighet på Android.
- **Klistra in** ansluter genast när raden är hel och namnet är skrivet.
- **Skriv** i matchen visar först färdiga rader, till laget eller till alla. Ett tryck i fältet tar fram tangentbordet.

**Mus och finger om vartannat**

En mus går att koppla in och ur mitt i en match. Den tar över när den klickar, rullar eller flyttas tjugo punkter, och nästa finger tar tillbaka. Ordrarna vid tummen, rutorna att kryssa i och texterna byts genast; det man har valt eller håller på att bygga är kvar. En mus som bara darrar på bordet gör ingenting, och så länge ett finger ligger nere gäller bara fingret.

## Vad en riktig pekstyrning skulle kräva

Del för del, det viktigaste först i varje del. Kartan (F44, del ett), raden överst och arméfliken (del två), rutan med förklaringar (del tre), texterna (del fyra) och vägen in i en match (del fem) är gjorda och står ovan. Kvar på kartan:

- *Dubbeltryck på en grupp* för att se den mitt i bilden, som ett andra klick i arméfliken.
- *Ordern skulle kunna ångras* i en sekund, för den som råkar trycka med handloven. Bakåtknappen och krysset släpper bara valet.

**Minikartan**

- Den är 5 cm bred, och ett tryck träffar på några rutor när. Order därifrån (håll kvar) blir ungefärliga. Den borde gå att förstora med ett tryck i hörnet.

**Raden överst**

- Talen för folk och sängar förklarar sig bara när man pekar. Ett tryck visar det nu; det borde synas att de går att trycka på.

**Byggfliken**

- Rutorna är 10 gånger 9 mm, vilket duger, men då ryms alla hus bara om man rullar. En grupp i taget är bättre.

**Förrådet, folket och ett valt hus**

- Varornas rutor är 7 till 8 mm höga och ligger kant i kant. Man träffar fel ibland, men eftersom trycket bara öppnar rutan händer inget.

**Texterna**

- Häftet (`docs/handbok`) är skrivet för en dator, och sidorna 36 till 39 handlar om plattan och telefonen. Gårdsboken i spelet säger överallt samma sak för fingrar. Ändras ett grepp eller en knapp på telefonen: ändra avsnitten `platta` och `telefonen` och tabellen `grepp` i `data/handboken.json`, och ta om bilderna med `python tools/handbok.py --bilder plattan plattan_armen telefonen telefonen_ladan`.

**Menyerna, lobbyn och pratet**

- Går att använda som de är: knapparna är 9 mm höga och listorna rullar.
- Skärmtangentbordet täcker halva skärmen när man skriver något eget i matchen. De färdiga raderna räcker för det mesta.
- En lista över matcher i hemmet säger inte vad värden heter förrän man är inne i lobbyn. Det kräver att värden, som kan vara en dator, svarar med mer än ENet gör av sig själv.

**Gårdsboken, kampanjen och slutet**

- Sidorna vänds med knappar. Ett svep borde göra samma sak.
- Berättelsen och slutscenen går att trycka sig igenom som de är.

**Skärmen**

- Telefoner är för små för det här gränssnittet. De har ett eget (Telefonen, nedan).
- Har en platta rundade hörn eller en kamera i bilden hamnar minikartans ram och porträttet delvis under dem. Mätaren säger hur mycket av varje kant som är borta (`DisplayServer.GetDisplaySafeArea`), men plattans gränssnitt räknar inte med det. Telefonens gör det.

## Telefonen

Samma apk. Är skärmens kortsida under 600 dp, Androids egen gräns för en surfplatta, är det en telefon: `Phone.IsOn` (`game/Scenes/Phone.cs`). En telefon är också en platta, så allt ovan gäller den om inget annat står här. På en dator provas den med `--telefon`. Den byggs i delsteg som var för sig går att prova (F45), och datorn och plattan ska vara lika efter vart och ett:

1. **Kartan får skärmen.** *Klart.* Se nedan.
2. **Det som ligger över kartan.** *Klart.* Se nedan.
3. **Sidorna i lådan.** *Klart.* Se nedan.
4. **Menyerna.** *Klart.* Se nedan.
5. **Flera spelare.** *Klart.* Se nedan.
6. **Gårdsboken, kampanjen och slutet.** *Klart.* Se nedan.

Alla sex blev klara den 27 december 2026. Det Aron säger när han har provat går före det som står här.

**Del ett: kartan får skärmen**

| | På telefonen | Var |
| --- | --- | --- |
| Storleken | 180 i stället för 115, så att skärmen är 400 enheter hög och en enhet en sjättedels millimeter. Liten och Stor är 160 och 200 | `Ui/Settings.cs` |
| Kanterna | Allt som går att trycka på håller sig undan för kameran. Vänder man på telefonen vänder spelet, och kanten byter sida. Plattan är låst åt ett håll | `Phone.Measure`, `Phone.TurnWithTheHand` |
| Flikarna | Fem knappar på en centimeter vid vänstra tummen: kartan och de fyra flikarna | `Ui/Hud.Phone.cs` |
| Panelen | En låda bredvid flikarna, i skärmens hela höjd. En flik drar ut den och skjuter in den. Ett hus eller en person man trycker på öppnar den. Tom mark, krysset, bakåtknappen och ett verktyg i handen stänger den | `Ui/Hud.Phone.cs` |
| Minikartan | Stor över allt, bakom knappen Karta. Ett tryck tittar dit, håll kvar är en order, och sedan går den undan. Händer det något bråttom utanför bild är knappen inringad | `Ui/Hud.Phone.cs`, `Ui/Minimap.cs` |
| Raden överst | Klockan, paus, dubbel fart, folket och sängarna, och menyn. Paus och farten trycker man av och på. Folket och sängarna går undan när lådan är ute på en kort skärm | `Ui/TopBar.cs` |
| Menyn i matchen | Två spalter. Gårdsboken och Vad som har hänt ligger där | `Ui/GameMenu.cs` |
| Huvudmenyn | Knapparna står två och två, så att alla syns | `Ui/MainMenu.cs` |
| Bilderboken | Bilden först, nästan i hela skärmen, och texten med ett tryck. Tidningen är så bred som skärmen och rullar, och eftertexterna står i två spalter (F46) | `Ui/Storybook.cs`, `Ui/NewspaperPage.cs`, `Ui/CreditsPage.cs` |
| Fingret | Cirkeln runt det är fem millimeter, som på plattan | `Ui/MapTools.Fingers.cs`, `Scenes/Fingers.cs` |

**Del två: det som ligger över kartan**

| | På telefonen | Var |
| --- | --- | --- |
| Rådgivaren | Porträttet är 70 enheter i stället för 120. Bubblan ligger till vänster om det, längs nederkanten, och aldrig på lådan. Den går undan efter 6 till 14 sekunder, så länge som det tar att läsa, också när rådet inte är följt. Då har han en liten bubbla vid örat, och ett tryck på porträttet tar fram rådet igen. Ett tryck till, eller ett på bubblan, viker undan den. Skicka (58 enheter, drygt nio millimeter) ligger ovanför porträttet och är borta bara medan ett hus ska ställas ut. När han har dragit sig tillbaka är den blek. Ett nytt råd kommer först när kartan har varit fri från text i tio sekunder. Varningarna väntar aldrig (`Advisor.HoldsBack`) | `Ui/AdvisorCorner.cs` |
| Lapparna uppe till höger | Snåret, uppdragets mål och de andra spelarna är en rad var: det som gäller just nu. En liten pil säger att det finns mer. Ett tryck fäller ut lappen i tio sekunder, och först då gör ett tryck det som ett klick gör på en dator | `Ui/Fold.cs`, `Ui/ThicketNote.cs`, `Ui/GoalNote.cs`, `Ui/PlayersNote.cs` |
| Läget vid snåret | Raderna heter Vi, Grannen och Laget i stället för gubbens bild: Algot och Holger var för lika i den storleken. Utfälld säger lappen hur man vinner vid snåret, och tills vår första burk är kokt var sylten kommer ifrån. Når den ner till rådet väntar rådet. På plattan är lappen alltid utfälld och säger samma sak | `Ui/ThicketNote.cs`, `Hud.CornerNoteReaches` |
| Målen | Det första som är kvar att göra. Tiden kommer med när den är knapp | `Ui/GoalNote.cs` |
| Berättaren | Raden räcker över hela kartan, med mindre bokstäver, i stället för att klämmas in mellan lådan och lappen. Dras lådan ut medan den är framme delas den om, och är lappen i hörnet dessutom utfälld väntar raden tills den fälls ihop | `Ui/Narrator.cs`, `Hud.CornerWidth` |
| Det man har valt | Trycker man på ett hus eller någon där lådan hamnar glider kartan åt sidan tills det syns, och går den man har valt åt lådans håll glider den vidare. Tar man i kartan stannar den där man vill ha den | `Hud.Uncover` i `Ui/Hud.Phone.cs` |
| Orderna vid tummen | Raden om vad ett tryck gör försvinner efter den första ordern i stället för den femte, hur ordern än gavs. Råden väntar medan en grupp är vald: porträttet har då sina prickar, och ett tryck tar fram rådet. Varningar och hur striden gick kommer ändå | `Ui/HandBar.cs`, `AdvisorCorner.Commands` |
| Vägen till arméfliken | Den valda gruppens porträtt, med Fler order under, ligger först i raden vid tummen medan lådan är inne, och drar ut den. Ett dubbeltryck på en egen grupp gör samma sak | `HandBar.ShowFace`, `MapTools.IsSecond`, `Hud.ShowChosen` |
| Kryssa i flera | Listan i arméfliken ligger still medan man kryssar. Fler order bredvid fällan visar sidan om de valda | `ArmyPage.Bottom`, `Hud.Ticking` |
| Algot och Holger | Är gubben vald ensam ligger egenskaperna, fickan och Hem vid tummen i stället för Anfall, Storma och Halt. På surfplattan ligger de bredvid. Medan han vilar står han överst i arméfliken | `Ui/HeroTricks.cs`, `Ui/HeroHome.cs`, `Ui/HandBar.cs` |
| Raden om platserna | Finns inte, som den gör på datorn och plattan under lappen om snåret. Skylten på kartan säger samma sak, och Kartknappen ringas in när någon tar en av våra utanför bild | `Ui/PlaceNote.cs` |
| Paus | Skylten ställer sig under berättarens rad när den är framme | `Ui/PauseSign.cs` |
| Rutan med förklaringar | För porträttet och målen kommer den bara när man håller kvar: ett tryck har redan gjort något där. För porträttet och tassen är det så på plattan också. När man använder det Algot och Holger kan går den undan direkt, så att striden syns; går det inte att använda kommer den och säger varför | `Card.Explain`, `HeroTricks.Use` |

**Del tre: sidorna i lådan**

Det man trycker på i lådan är minst 44 enheter högt, drygt 7 mm (`Phone.Finger`, `Phone.Tall`). Med storleken Liten är en enhet mindre, och då är det 49,5 av dem. Byter man storlek mitt i en match byggs lådan om (`Page`). Innan var 31 till 38 vanligt, ungefär 5 till 6 mm. Steget `smatt` i `--klicka` skriver vilka knappar som syns och är mindre än så (`Scenes/TooSmall.cs`): det är noll på alla sidor, också på menyernas och lobbyns och i Gårdsboken.

| | På telefonen | Var |
| --- | --- | --- |
| Raderna i logen, varorna i förrådet och bodarna, yrkena, bytena och krysset | 44 höga. Bredden är densamma, så lika många får plats i en rad. Med storleken Liten är det en färre i raden för det som inte är på gården än och i skolans kö | `Phone.Abreast`, `Ui/BuildingPage.cs`, `Ui/StockPage.cs`, `Ui/SchoolView.cs`, `Ui/TradeButton.cs`, `Ui/PersonPage.cs` |
| Enheterna i logen | Den som behöver mycket får två rader. I en rad blev sidan bredare än lådan, och då syntes inte rullisten | `Ui/BuildingPage.cs` |
| Rullisten | Ett smalt streck som visar var man är. Man rullar med fingret. Förut ritades sidan mindre för att listen skulle få plats | `Ui/Widgets.cs`, `Ui/Style.cs` |
| Lådan | 8 enheter bredare än panelen, för strecket | `Ui/Hud.Phone.cs` |
| Det som bärs in i ett hus | Rutor i en rad i stället för en rad var, när varorna är fler än en. Ett tryck visar namnet och spärren | `Ui/BuildingPage.cs` |

Rättat för både plattan och telefonen: Lillstugans sida var bredare än panelen, så att rullisten hamnade utanför, och när man rullade en lista kom rutan om det som råkade ligga under fingret upp över kartan.

**Del fyra: menyerna**

Före och efter i bild: [granskning/telefonens-menyer/ark.jpg](granskning/telefonens-menyer/ark.jpg).

| | På telefonen | Var |
| --- | --- | --- |
| Sidorna | Nytt spel, Ladda, Repriser och Inställningar tar hela skärmen i stället för att krympas bredvid menyn, också i menyn under en match. De stängs med krysset eller bakåtknappen | `FillsPlace` i `Ui/MenuWidgets.cs`, `PageFillsWindow` i `Ui/MainMenu.cs` |
| Huvudmenyn | Kampanj och Nytt spel står bredvid varandra. Skylten tar det som blir över, så att raden om en ny version ryms utan att rulla | `Fit` i `Ui/MainMenu.cs` |
| Flikarna | Nytt spel är Karta, Gårdar och Regler, och Starta ligger på samma ställe i alla tre. Inställningar är Ljud, Bild, Spelet och Tack till | `PhoneSheet.Divide` i `Ui/PhoneSheet.cs` |
| Knapparna | Allt man trycker på är minst ett finger, drygt 7 mm, i alla tre storlekarna | `Phone.Tall`, `PhoneSheet.Enlarge` |
| Ljudets mätare | Ett finger får ta i den en bit ovanför och under | `Volume` i `Ui/MenuWidgets.cs` |
| Fröet | Finns inte, och varje match får ett slumpat. På datorn och plattan ligger det bakom Mer. Så ser Gårdar ut: [granskning/telefonens-menyer/gardar.jpg](granskning/telefonens-menyer/gardar.jpg) | `Ui/MenuPages.cs` |
| Kartbordet | Bladet håller sig undan för kameran när den är till höger | `Ui/CampaignTable.cs` |
| Reprisen | Raden nere har knappar som går att träffa och ryms bredvid lådan. Den går undan medan menyn är öppen. Knappen Meny finns i raden på datorn också | `Ui/ReplayBar.cs` |

Det som sidorna delar med lobbyn (`Choice`, `MapPicker` och bladets kryss) frågar `Phone.Tall`.

**Del fem: flera spelare**

Lobbyn tar hela skärmen, med en flik för varje sak i stället för tre spalter. Lämna och Starta, eller Klar hos en gäst, ligger alltid kvar längst ner.

| | På telefonen | Var |
| --- | --- | --- |
| Sidan Flera spelare | Namnet, matcherna i samma hem, Bli värd och inbjudan under varandra. Säger spelet nej står varför överst, ovanför tangentbordet | `Ui/LobbyPage.Phone.cs` |
| Värdens lobby | Fem flikar: Spelare, Karta, Regler, Bjud in och Prata. Gästen har Spelare, Karta och Prata | `Ui/LobbyPage.Phone.cs`, `Ui/LobbyTable.cs`, `Ui/InviteBox.cs` |
| Prata | Fliken räknar rader man inte har sett | `Ui/LobbyPage.Phone.cs` |
| Skriv i matchen | Lådan går in, och de färdiga raderna ligger ovanför fältet. Med tangentbordet framme syns fältet och det de andra har skrivit senast. Medan lådan är ute är Skriv och Peka borta | `Ui/ChatBox.cs`, `Scenes/ScreenKeyboard.cs` |
| Varor till en lagkamrat | Lappen med spelarna fälls ihop, och rutan räcker ner till kanten och rullar. Rådgivaren, orderna vid tummen och knapparna under ett hus man håller i går undan så länge. Huset ligger kvar | `Ui/GiftBox.cs`, `Ui/PlayersNote.cs`, `Hud.GiftCoversCorner` |
| Skylten om paus och den som tappade kontakten | Samma skylt, med en knapp för ett finger | `Ui/NetSign.cs` |

Rättat för både plattan och telefonen: raden under Bjud in säger nu att också en telefon hittar matchen i samma hem utan inbjudan.

**Del sex: Gårdsboken, kampanjen och slutet**

| | På telefonen | Var |
| --- | --- | --- |
| Slutscenen | Bilden till vänster med knapparna under, och texten bredvid i samma storlek som på en dator. Är den lång rullar den | `EndScene.LayBeside` |
| Dagboken | Uppslaget är så brett som skärmen är och rullar under fingret | `EndScene.Rolled` |
| Beskedet efter ett uppdrag | Samma blad, med knappar för ett finger, bredvid kameran | `Ui/MissionEnd.cs` |
| Gårdsboken | Bilderna i listan och länkarna på sidorna är ett finger höga. Listan är lika bred som förut, med fem bilder i rad i stället för sex | `Ui/BookPage.cs`, `Ui/BookArticle.cs` |
| Berättelsen och tidningen | Knapparna är ett finger höga och har en egen rad längst ner. Tidningens ark rullar ovanför den | `Ui/Storybook.cs`, `Ui/NewspaperPage.cs` |

Kartbordet blev klart i del fyra.

**Plats för nya knappar på telefonen**

- *Raden vid tummen* (`Ui/HandBar.cs`) är 65 enheter per knapp. Med lådan ute ryms fem knappar bredvid porträttet, med lådan inne nio. Med lådan ute är fyra tagna när en grupp är vald: Anfall, Storma (eller Reträtt, på samma plats), Halt och Släpp. När Algot eller Holger är vald ensam är alla fem det: två egenskaper, fickan, Hem och Släpp. Med lådan inne kommer porträttet till.
- *Lådan* är 252 enheter bred inuti. `Phone.Abreast` säger hur många rutor det blir i en rad, och `Phone.Tall` gör en knapp ett finger hög.
- *Uppe till höger* ligger lapparna och *nere till höger* bubblan och raden vid tummen. Där ska inget mer ligga hela tiden.
- `smatt` sist i `--klicka` säger om något blev mindre än 7 mm. Prova med `--storlek=160` också.

**Det som fortfarande skaver på telefonen**

- En varning som kommer medan en grupp är vald ligger ovanför orderna, och tillsammans tar de ungefär en åttondel av skärmen så länge den står kvar, 6 till 14 sekunder.
- Den man har valt hålls fri från lådan, men kan gå ut ur bilden åt de andra hållen. Knappen Följ håller kvar kameran.

**Måltelefonen är en Pixel 9:** 6,3 tum, 2424 gånger 1080 punkter, alltså 898 gånger 400 enheter, och 12 GB minne. Med Androids vanliga täthet, 420, är kortsidan 411 dp. Kameran sitter i ett hål mitt på ena kortsidan och tar 173 punkter av den, och hörnen är runda med 132 punkters radie (båda talen är andras mätningar, inte våra). Godot berättar om kameran men inte om hörnen. Inritade på skärmbilder av matchen, lådan, kartan och menyn skär de bara av ramarnas spetsar. Spelets bibliotek är byggda för minnessidor på 4 kB. Androids val för att starta en Pixel med sidor på 16 kB (Boot with 16KB page size, bland utvecklarinställningarna) ska därför vara av.

`Hud.MapLeft` är där kartan börjar: panelens bredd på en dator och en platta, och på telefonen flikarna eller lådan. Det som ligger över kartan och kameran frågar den, aldrig `Hud.PanelWidth`.

**Underlaget.** Så här såg det ut innan något var byggt, när spelet på en dator fick en telefons skärm, 2400 gånger 1080 punkter (20:9), på sex tum, alltså ungefär 140 gånger 63 mm.

**Allt måste bli större, och då ryms inte längre allt.** Med plattans storlek (115) är en knapp på 44 enheter 4,5 mm hög, hälften av på plattan, och raderna i logen och förrådet 3 mm. För 7 mm behövs ungefär storleken 180. Då är skärmen 889 gånger 400 enheter, och det här händer:

| Del | Vid storleken 180 | Vad det måste bli |
| --- | --- | --- |
| Panelen till vänster | Tar en tredjedel av bredden, och under minikartan och flikarna ryms bara namnet på det valda och en halv rad knappar | En låda som dras in från vänster och täcker kartan medan den är öppen, i skärmens hela höjd. Stängd syns bara de fyra flikarna |
| Minikartan | Tar 40 procent av panelens höjd | En knapp som öppnar den stor över kartan. Ett tryck tittar dit, håll kvar är en order |
| Raden överst | Täcker hela bredden | Paus och menyn. Tiden, folket och sängarna ryms bredvid; tidningen och Gårdsboken flyttar in i menyn |
| Lappen om snåret | Täcker en fjärdedel av kartan tillsammans med rådgivarens bubbla | En rad, som blir hela lappen med ett tryck |
| Rådgivaren | Porträttet och bubblan täcker högra kanten | Porträttet hälften så stort, och bubblan bara när han har något nytt att säga eller när man trycker på honom |
| Orderna vid tummen | Går att använda som de är | Raden med text borta från början |
| Rutan med förklaringar | Ryms bredvid panelen när lådan är öppen | Mitt på skärmen, med sina knappar |
| Menyn | Sju knappar ryms precis, men Avsluta och versionen hamnar utanför | Två spalter, eller en som rullar |
| Nytt spel, lobbyn, Inställningar | Nytt spel ryms bara för att det redan är som minst: knapparna blir 5 mm. Lobbyn är 1 000 enheter bred och får inte plats | Delas i steg, ett val på varje sida |
| Gårdsboken | Två spalter blir för smala | Listan först, sidan sedan |

- **Greppen på kartan fungerar som de är.** De mäter i skärmens enheter, så cirkeln på 26 enheter runt fingret blir 4 mm vid storleken 180. Den bör bli 5, och kartan börja lite närmare än på plattan.
- **Kanterna.** Nästan varje telefon har en kamera i ena kortsidan när den ligger ner, och runda hörn. Lådan och porträttet måste flyttas in så mycket som `DisplayServer.GetDisplaySafeArea` säger. Mätaren skriver ut talen.
- **Tangentbordet** täcker nästan hela skärmen när en telefon ligger ner. De färdiga raderna i pratet är då det enda rimliga sättet att skriva i en match.
- **Datorn och plattan** ska vara orörda: det behövs ett tredje läge bredvid `Tablet.IsOn`, valt av skärmens storlek i millimeter (`DisplayServer.ScreenGetDpi`), och panelens bredd (`Hud.PanelWidth`), som i dag är ett fast tal på ett trettiotal ställen, måste bli noll när lådan är stängd.

**Startar apk:n på en telefon?** Den är byggd för arm64, vilket nästan varje telefon är, lägger sig ner av sig själv och kräver ingen viss skärmstorlek. **I en emulator med en telefons skärm gör den det:** Android 11, 20:9, en låtsad kamera i kanten. Den låg ner, fyllde hela skärmen också vid kameran, menyn svarade på ett finger, och den hittade en dator i samma nät och gick in i dess lobby med **Gå med**. Det var före del ett, så allt var i halva storleken mot på plattan. Sedan dess har en riktig telefon startat den, måltelefonen. En sak kan stoppa den: Godots och .NETs bibliotek i apk:n är gjorda för minnessidor på 4 kB. En telefon som använder 16 kB startar dem inte med Android 15. [Från Android 16](https://developer.android.com/about/versions/16/behavior-changes-all) varnar den och försöker ändå; det har vi inte provat. Pixel 8 och 9 har 16 kB som ett val bland utvecklarinställningarna, och är annars på 4 kB. Vilka modeller som har 16 kB från början har vi inte hittat någon lista över. `readelf -lW` på apk:ns bibliotek säger vad de är gjorda för (0x1000 är 4 kB). Det är rättat i senare versioner av Godot än 4.4, och ett byte av Godot får vänta till efter den första utgåvan. Det som en spelare behöver veta står i `docs/installera.md`.

## Rätta ett litet fel själv

För den som vill flytta en knapp eller ändra en text i telefonens gränssnitt, utan hjälp av en session.

**1. Hitta stället.** Sök efter texten som syns på skärmen, i `game/Ui` och i `data`. Annars:

| Det som är fel | Filen |
| --- | --- |
| Flikarna till vänster, lådan, den stora kartan, det valda som ska synas bredvid lådan | `game/Ui/Hud.Phone.cs` |
| Raden överst | `game/Ui/TopBar.cs` |
| Knapparna vid högra tummen, och bocken och krysset under ett hus | `game/Ui/HandBar.cs` |
| Algots och Holgers knappar | `game/Ui/HeroTricks.cs`. Hur långt de når och vad de kostar: `data/gubbarna.json` |
| Platsernas skyltar och ringar på kartan | `game/Ui/MapOverlay.Places.cs`. Vad de heter och ger: `data/platser.json` |
| Rådgivarens bubbla, porträttet och Skicka | `game/Ui/AdvisorCorner.cs`. Vad han säger: `data/radgivare.json` |
| Berättarens rad | `game/Ui/Narrator.cs`. Vad den säger: `data/berattaren.json` |
| Lapparna uppe till höger | `game/Ui/ThicketNote.cs`, `GoalNote.cs` och `PlayersNote.cs`. Hur de fälls ihop: `Fold.cs`. Hur många burkar och minuter det är: `data/snaret.json` |
| Sidorna i lådan | `game/Ui/BuildPage.cs`, `StockPage.cs`, `PeoplePage.cs`, `ArmyPage.cs`, `BuildingPage.cs` (ett hus) och `PersonPage.cs` |
| Menyerna och flikarna i dem | `game/Ui/MainMenu.cs`, `MenuPages.cs` och `PhoneSheet.cs` |
| Lobbyn | `game/Ui/LobbyPage.Phone.cs` |
| Slutet, dagboken, tidningen och berättelsen | `game/Ui/EndScene.cs`, `DiaryPage.cs`, `NewspaperPage.cs` och `Storybook.cs` |
| Tryck, håll kvar, dra och nyp | `game/Scenes/Fingers.cs` (`HoldTime`, `Slip`). Vad de gör på kartan: `game/Ui/MapTools.Fingers.cs` |
| Vad som är en telefon, hur stort ett finger är, och kamerans plats | `game/Scenes/Phone.cs` |
| "Klicka" där det ska stå "Tryck" | `game/Ui/FingerWords.cs` |

Måtten är enheter, inte punkter. Måltelefonen är 898 gånger 400 med storleken Vanlig, och ett finger är 44.

**2. Rör inte datorn.** Det som bara ska gälla telefonen frågar `Phone.IsOn`, och det som gäller plattan också frågar `Tablet.IsOn`. Så här ser det ut: `Phone.IsOn ? 70 : 120`. Ändras något i `sim/` eller `data/` måste alla som ska spela ihop ha samma nya bygge, och gamla sparfiler kan sluta gå att öppna.

**3. Prova på en dator.** Det kräver .NET 8 och Godot 4.4.1 .NET ([README](../README.md)). Öppna `game/project.godot` i Godot en gång, så att bilderna läses in. Kör sedan i mappen med repot, med sökvägen till Godots program i stället för `godot`:

```
dotnet build game
godot --path game --resolution 1616x720 -- --telefon --kanter=115,0 --mus-som-finger
```

Då är fönstret en telefon med kameran till vänster, och musens vänsterknapp ett finger: tryck, håll kvar och dra. Hjulet zoomar. Lägg till `--karta=grannarna --snabbstart` för att börja direkt på en gård, och `--storlek=160` för storleken Liten. Titta också utan allt efter `--`: datorns spel ska vara som förut.

Går det bra: kör `dotnet test -c Release`, och om Python finns `python tools/slumpklick.py sidor --telefon` och `python tools/slumpklick.py match --telefon`. De två sista behöver miljövariabeln `GODOT` med sökvägen till Godot, och ska sluta med 0 fel.

**4. Bygg en ny apk.** Det går att göra i webbläsaren, också från telefonen, och ingenting behöver vara installerat:

1. Ändra filen i en egen gren på GitHub: öppna den, tryck på pennan, och välj en ny gren när du sparar.
2. **Actions**, **Export**, **Run workflow**. Välj grenen, och `surfplattan` under vad som ska byggas. Det tar 20 till 25 minuter.
3. Öppna körningen, logga in om det behövs, och rulla ner till **Artifacts**. Hämta `Hallonkriget-0.9.0-android.apk` och öppna den på telefonen. Den läggs ovanpå den gamla, och det sparade är kvar, så länge nyckeln ligger i repots inställningar ([utgavor.md](utgavor.md)).
4. Är den bra: slå ihop grenen till main.

Blir steget Exportera rött gick koden inte att bygga, och raden med `error CS` i loggen säger vilken fil och rad det gäller. Blir ett senare steg rött startade eller spelade något fel i emulatorn: bilderna ligger i `surfplatta-prov` under Artifacts. Apk:n finns ändå.

Till kompisarna går den med en ny utgåva: höj versionen och kör **Utgåva** ([utgavor.md](utgavor.md)).

## Prova utan platta

```
$GODOT --path game --resolution 2000x1200 -- --surfplatta                          # låtsas vara plattan på en dator
... --surfplatta --klicka="f700,320;v20;f600,300~40-700,300;nyp:640,360*2"         # fingrar: tryck, håll och dra, nyp (Regi.cs)
... --surfplatta --meny=flera --skarmtangentbord=0.5                               # som om ett tangentbord täckte halva skärmen
$GODOT --path game --resolution 2424x1080 -- --telefon --kanter=173,0                # en Pixel 9 med kameran till vänster (0,173 när den är vänd)
... --telefon --mus-som-finger                                                     # musens vänsterknapp är ett finger, för den som provar själv
... --telefon --flik=folk --klicka="v20;smatt"                                     # skriver vilka knappar som är för små för ett finger
... --upplosning=halv                                                              # kartan i färre punkter (full, tre-fjardedelar, tva-tredjedelar, halv)
... --latta-bilder                                                                 # de lätta bilderna, men allt annat som på en dator
python3 tools/exportera.py android                                                 # apk:n till plattan (ANDROID_HOME, Java)
python3 tools/exportera.py emulator                                                # samma till en emulator på en vanlig dator
python3 tools/surfplatta_prov.py emulator                                          # skapar och startar emulatorn
python3 tools/surfplatta_prov.py prova bygge/Hallonkriget-0.9.0-emulator.apk prov/ # hela vägen från menyn med fingrar, mus, hemknappen och en match mot datorn
python3 tools/surfplatta_prov.py starten bygge/Hallonkriget-0.9.0-emulator.apk prov/ --bada # den som lämnar spelet medan det startar, utan vakten och med
```

En bild med `--skarmbild` tas efter `--vanta` bildrutor, hur långt följden än har kommit. Ett finger som håller kvar behöver därför ett högre tal, och `--fixed-fps 60` så att 40 bildrutor är längre än de 0,4 sekunderna: `$GODOT --path game --fixed-fps 60 -- --surfplatta --karta=grannarna --spola=42 --dator --valj=logen --klicka="v10;f36,385~40;v5" --vanta=90 --skarmbild=bild.png` visar rutan med knappar i logen.

För att se bilden medan fingret ligger kvar: `f300,400~30-500,400_` drar och stannar, och `slapp` lyfter det. `ner:h300,200` och `upp:h300,200` håller och släpper musens högerknapp medan annat händer (utan `h` den vänstra). Med `python3 tools/spela.py start --godot=--fixed-fps --godot=60 --stilla --surfplatta ...` går det att prova grepp för grepp.

**Menyns blad ska ligga still när man väljer.** `valprov` trycker på alla val på bladet som är framme, i alla kombinationer (på Inställningar ett i taget) och med varje flik framme, och säger vilka som gör att bladet byter storlek eller att något flyttar sig. `knapp:Svår` trycker på en enda knapp. Prova i ett riktigt fönster, som med boken här nedanför:

```
$GODOT --path game --resolution 2424x1080 -- --meny=nytt --telefon --kanter=173,0 --klicka="v5;valprov;slut"
```

**Skymmer rutan något?** `rutprov` trycker på vart och ett av husen i byggfliken och säger om rutan hamnar över platsen där huset ska stå, krysset och bocken eller raden om platsen (`Scenes/HouseCardTrial.cs`). Det ska vara 0, också med `--storlek=160` och `200` (telefonens minsta och största) och `--kanter=173,0`:

```
$GODOT --path game --resolution 2424x1080 --fixed-fps 60 -- --tatt --telefon --karta=brodgarden --byggordning=brodgarden --spola=14 --flik=bygg --klicka="v10;rutprov" --vanta=900 --skarmbild=/tmp/x.png
```

**Går knapparna att träffa?** `smatt` mäter allt man kan trycka på som syns just då och skriver det som är under 7 mm på en Pixel 9 (`Scenes/TooSmall.cs`). Det säger också till när en sida är bredare än lådan, för då syns varken högerkanten eller rullisten. `python tools/slumpklick.py sidor --telefon` gör det på huvudmenyn, sidorna och kartbordet med alla tre storlekarna, och på lobbyn, flikarna och några hus med Liten, och faller om något är för litet:

```
$GODOT --path game --resolution 2424x1080 -- --meny=nytt --telefon --kanter=173,0 --klicka="v5;knapp:Gårdar;smatt;slut"
```

Tar kartan varje grepp? `python tools/slumpklick.py grepp` svarar på det på två minuter utan emulator: tryck och drag med ett och två fingrar i allt från 60 bilder i sekunden till en på sex sekunder (`Scenes/GripTrial.cs`). Kör det när något i `Fingers.cs` eller något som ligger över kartan ändras, också med `--telefon`.

**Huvudmenyn ska rymmas på datorn, plattan och telefonen.** `menyprov` mäter den i alla tre storlekarna och säger om någon knapp eller rad hamnar utanför fönstret. Det går också med `slumpklick.py sidor`, med allt som kan vara framme på en gång. På telefonen är det en match med ett långt namn och en ny version; kommer raden om att spelet stängdes oväntat dessutom, går menyn att rulla.

**Gårdsbokens sidor på telefonen.** `bokprov` bläddrar igenom alla sidor och säger vilka som är för breda, och hur brett bladet var. Det ritar ingenting medan det bläddrar, så det tar tjugo sekunder:

```
$GODOT --path game --resolution 2424x1080 -- --bok=stugan --telefon --kanter=173,0 --storlek=200 --klicka="v5;bokprov;slut"
```

Prova det i ett riktigt fönster (`xvfb-run` på Linux). Med `--headless` räknas skärmen som 16:9 utan kamera, vad `--resolution` och `--kanter` än säger, och texten mäts en aning annorlunda: då syns inte allt. Bladet är smalast med kameran i ena kanten och det största gränssnittet, så det räcker inte att prova det vanliga:

| Fönster och argument | Bladet | Som |
| --- | --- | --- |
| `2424x1080`, `--kanter=173,0` | 753 | En Pixel 9 |
| `2424x1080`, `--kanter=173,0 --storlek=200` | 677 | En Pixel 9 med det största gränssnittet |
| `2160x1080`, `--kanter=100,0 --storlek=200` | 637 | En kortare telefon med kamera och det största gränssnittet |
| `1280x720`, `--storlek=200` | 624 | En telefon i 16:9 med det största gränssnittet |

Provet ställer emulatorn på svenska och spelar först som en kompis: från hallonet, genom Nytt spel och Starta, och sedan kartan. Fingrarna där (`Fingers` i `tools/surfplatta_prov.py`) är händelser som skrivs till pekskärmens egen enhet. De darrar någon punkt, trycker olika hårt, och det andra kommer ner en stund efter det första. `input tap` gör inget av det. En platta på ett annat språk än svenska eller engelska går att låtsas med `LC_ALL=th_TH.UTF-8` framför Godot på Linux, och `sv_SE.UTF-8` är som hos de flesta.

I GitHub Actions gör **Export** (Run workflow) allt det på en maskin där emulatorn går i full fart. Skärmbilderna ligger i `surfplatta-prov` på körningens sida. I loggen står hur långt kartan står från där den började efter fingrarna och före musen: emulatorn ritar en halv bild i sekunden, och då rullar kartan olika långt när fingret släpper, ibland mer än en stugas bredd. Därför ställer provet den på gården med H innan musen klickar.

Vad spelet skriver på en riktig platta syns från en dator med `adb logcat -s godot`, när USB-felsökning är påslagen på plattan. Mätaren skriver en rad i minuten där. Överst står läget, språket och bygget, som i mätaren.
