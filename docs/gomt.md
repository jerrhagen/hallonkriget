# Det gömda

Varning: här står allt som är gömt i spelet. Den som hellre hittar det själv slutar läsa nu.

Sakerna finns bara i vyn (`game/View/Gomt/`). De ändrar inte reglerna, kontrollsumman, reprisen eller nätspelet, och ett klick på dem gör också det som klicket annars skulle ha gjort. Var i matchen de händer bestäms av matchens frö, så samma match har samma saker gömda. Mot andra spelare får var och en sina egna.

**Prova:** `-- --gomt=<namn>` får en sak att hända en sekund efter start, mitt i bilden (flera med komma mellan; början av namnet räcker). `--datum=1224`, `--datum=midsommar` och `--datum=pask` låtsas att det är en annan dag, och `--timme=23` att det är natt. I en följd för `Regi.cs` heter det `gomt:<namn>`. Utan `--datum` är det en vanlig måndag i allt som startas från kommandoraden, så att skärmbilderna och trailern inte beror på när de togs. Bara den som spelar får årets dagar av sig själv.

## Att inte vara i vägen

Det gömda ska hittas av den som letar, och aldrig tränga sig på. Aron spelade på sin telefon och hade radions rader framför stugan hela tiden: en ny spelare fick trettio stycken på en kvart, fler än råden. Därför gäller det här på datorn, plattan och telefonen (`Manners.cs`, provas i `sim.tests/Gomt`):

- **De första tjugo minuterna** lägger det gömda ingen text på kartan om man inte har klickat, och skriver inga annonser i loggen. Den som är ny har nog att läsa.
- **Finns det något annat att läsa** väntar det gömda: ett råd, en rad från berättaren, loggen, en ruta, Gårdsboken eller menyn. Kommer det något medan radion talar är raden borta med en gång.
- **Det berättaren säger högt är på riktigt.** Det gömda skriver bara i loggen (`Secrets.Report`), också när älgen har gått genom en strid.
- **Det man klickar på svarar genast,** för då har man bett om det.
- **Med fingrarna är det första trycket spelets.** Ett tryck på ett hus eller en person öppnar sidan, och inget annat händer. Nästa tryck på samma sak har spelet inget för, och då svarar det gömda: tuppen, brunnen, tvätten, kvarnen, skrämman och djuren på tomten (`Manners.Reaches`). På tom mark svarar det genast. Den egna Sixten eller Major väljs bara: annars kom det en rad varje gång man skickade honom.
- **Brunnens rop syns bara när de får plats** på plattan och telefonen. Ligger husets sida eller rådgivarens bubbla där hörs de ändå.

Texten är liten och ligger på en plats där inget annat ligger (`Secrets.IsFree`). Finns det ingen sådan plats sägs den inte. `--textmatt=15` räknar hur mycket text som kommer av sig själv (`game/Scenes/TextPressure.cs`). Var radions rad hamnar på telefonen, före och efter, syns i `docs/stilprov/gomt-radion.jpg`.

## Det man klickar på

| Vad | `--gomt=` | Hur det hittas |
| --- | --- | --- |
| **Sixten tröttnar** | `sixten` | Klicka på honom. En rad per klick, vid musen, och efter åtta går han under stugan i en dryg minut. Nästa gång har han kortare stubin och andra rader, i tre omgångar. Den som klickar medan han är borta får veta det |
| **Major för protokoll** | `sixten` | Likadant på Storgården, men han antecknar, och till sist går han rond och sitter med ryggen hitåt. Den som är på ett ärende går inte ifrån det. Grannens djur svarar också, inte vänligt |
| **Hönan värper** | `honan` | Tio klick på samma höna. Ligger ägget kvar i åttio sekunder kläcks det, och kycklingen går efter en höna resten av matchen. Klicka på den med |
| **Gåsen jagar musen** | `honan` | Tre klick på samma gås i Gåshagen. Hon följer muspekaren i åtta sekunder, två rutor utanför hagen, och hugger efter den. De andra djuren hoppar till och låter |
| **Fågelskrämman vänder sig** | `skramman` | Klicka på den och ta bort musen. Den vänder sig först när ingen är där. Ibland har den gjort det av sig själv medan Åkern var utanför bilden |
| **Tuppen på taket** | `tuppen` | Klicka på flöjeln på Hönshuset. Den snurrar och gal, och hönsen tittar upp |
| **Brunnen ekar** | `brunnen` | Klicka på brunnen. *Hallå! allå, llå, å.* Den fjärde gången är det någon som svarar, och de tre följande också |
| **Tvätten blåser bort** | `tvatten` | Klicka på linan vid Stugan. Kalsongerna fastnar i närmaste grantopp eller skorsten och hänger där resten av matchen. Resten hänger någon upp igen |
| **Kvarnen går att knuffa** | `kvarnen` | Varje klick ger fart. Vid femte dammar det mjöl ur dörren |

## Sommaren 1958

| Vad | `--gomt=` | Hur det hittas |
| --- | --- | --- |
| **Radion i köksfönstret** | `radion` | Radion står alltid i det egna husets fönster längst till vänster. Den som är nära huset när det är lugnt hör gårdens vals genom en liten högtalare när musiken har paus. Zooma in nästan så långt det går, ha fönstret mitt i bilden, släpp allt annat och vänta i tolv sekunder, så hörs talet också: tjugo rader ur sändningen, efterdyningar av finalen den 29 juni. Två rader om dagen, med tjugo sekunder emellan, och aldrig de första tjugo minuterna |
| **Sputnik 3** | `sputnik` | En gång per match, klockan tio på kvällen någon av dag ett till fyra. Den säger pip. De som står still tittar upp, och loggen noterar ett föremål |
| **Mejeribilen** | `bilen` | Går längs landsvägen varje morgon utom söndag och är halvvägs klockan åtta. Väntar på den som står i vägen och tutar, också på den som klickar |
| **Annonserna** | `annonsen` | I loggen, varannan dag, efter de första tjugo minuterna. Ingen läser upp dem |
| **Flygplanet med släp** | `planet` | Kommer mellan minut 21 och 32, och svaret några minuter senare, och svaret på svaret. Det väntar tills det är lugnt och det inte finns något annat att läsa. Fyra olika samtal, ett per match |

## Det sällsynta

| Vad | `--gomt=` | Hur ofta |
| --- | --- | --- |
| **Älgen** | `algen` | I sex matcher av tio, efter minut 10–34. Den väntar i nio minuter på att det ska bli strid och går då rakt genom den: alla inom två rutor slutar slåss och tittar, och loggen skriver upp det. Annars går den tvärs över det man tittar på. Stannar halvvägs och ser på den som spelar. Klicka på den, så gör den det igen |
| **Det i tjärnen** | `tjarnen` | I var tionde match, en gång, när vattnet har varit i bild i nio sekunder och det är lugnt |
| **Skvadern** | `skvader` | I var tredje match, när någon har zoomat in mot skogsbrynet och väntat i sex sekunder. Den sitter i gräset nedanför eller vid sidan av skogen, aldrig bakom en skylt. Den flyger när musen kommer nära |
| **Hatten** | `hatten` | I två matcher av tre, två gånger. En man springer efter |

## För den som har spelat Knights and Merchants

| Vad | `--gomt=` | Hur det hittas |
| --- | --- | --- |
| **Hantlangaren som hamrar** | `hantlangaren` | Låt kameran stå still i en och en halv minut med en ledig hantlangare nära ett färdigt hus. Han går dit och hamrar på samma ställe tills man flyttar kameran |
| **Krabban** | `krabban` | I varannan match, när man har zoomat in på stranden och väntat. Det fanns krabbor på stränderna förr. Den gräver ner sig när man klickar |

## Årets dagar, efter datorns klocka

| När | `--datum=` och `--gomt=` | Vad |
| --- | --- | --- |
| Skärtorsdag till annandag påsk | `pask`, `honan` | Äggen som hönan värper är målade |
| 1 april | `0401` | Sixten heter Major och Major heter Sixten. Ingen av dem säger något om det |
| Torsdag till söndag vid midsommar | `midsommar`, `midsommar` | Majstången står på gården, och de lediga dansar runt den |
| 14 juli | `0714`, `flaggan` | Flaggan hissas på båda gårdarna. Storgården har redan en stång och tar ner vimpeln för dagen. På Torpet står det en pannkakstårta vid trappan: Sixten fyller år |
| 7–31 augusti | `0815`, `kraftskiva` | Kräftskiva med lyktor och måne. De lediga sätter sig |
| 13 december | `1213`, `lucia` | Hönsen går Lucia, från hönshuset och runt gården, en gång per speldag när det är mörkt |
| 24–26 december | `1224`, `jul` | De gamla figurerna, med röd bollnäsa och toppluva, kommer fram under stugan när det är mörkt, med lykta, gröt och sked. Fatet är tomt nästa gång man tittar |

## På natten

När det skymmer, efter klockan åtta på kvällen, tänds skenet kring Sputnik, tomtens lykta, luciakronan, kräftskivans lyktor och måne, och skalan på radion (`Glow.cs`, som läser `Daylight.Darkness`). Tomtarna och Lucia väntar tills det är mörkt, den första kvällen runt fem minuter in i matchen. Den som har valt alltid dag under Inställningar får se dem ändå, strax efter start, men utan sken.

## I dagboken

Fyra rader som bara skrivs när det har hänt: hundra klick på den egna Sixten eller Major, tio hönshus, ingen loge på fyrtiofem minuter, och en älg som gick förbi medan man tittade.

## Lägga till något

En ny klass som ärver `Secret`, en rad i listan i `Secrets.cs`, en rad i `vid` i `data/gomt.json` om det går att peka på, och en rad här. Bilder ritas i `art/gomt/bilder.py`, figurer i `art/gomt/figurer.py` (`python art/render.py gomt`). Frågorna att ställa: är det roligt andra gången, syns det utan att skymma något, får den som inte letar vara i fred för det, och har spelet hållit masken?
