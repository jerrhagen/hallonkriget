# Texterna, slutgranskningen 31 december 2026

Allt spelaren läser är läst mot reglerna (`sim/`), talen (`data/`) och stilbeslutet från den 26 december (`docs/beslut.md`). Radnumren är de som gällde före rättningarna (8aaf00a).

**Kort:** elva sakfel, alla rättade. Husens och platsernas namn skrivs lika överallt. Fem torra kvickheter om folket är bytta mot raka rader. Raderna om vad Sixten och Major gör är kvar som de var, efter Arons svar. Tolv rader i det gömda (`data/gomt.json`) väntar på Aron. Inget hus, ingen vara, inget yrke och ingen enhet saknar text i boken.

## Sakfel

| Var | Stod | Vad som är fel | Nu |
| --- | --- | --- | --- |
| `data/handboken.json:43`, Så vinner man | Djuren kan inte hålla snåret | Bara gäss och höns kan inte det. Fläskkavalleriet, Rosa och höskrindan har folk på ryggen och håller både snår och hus (`UnitDef.TakesHouses`) | Gäss och höns kan inte hålla snåret |
| `game/Ui/ThicketNote.cs:70`, rutan om snåret | Djur kan stå i vägen, men inte hålla det. | Samma sak | Gäss och höns kan stå i vägen, men inte hålla det. |
| `data/handboken.json:60`, `data/radgivare.json:26` och `:320`, `data/berattaren.json:266`, kyrktiden | Djuren slåss som vanligt. / Djuren omfattas inte. | Rosa och suggorna står också stilla i kyrktid | Boken: Gäss, höns och hundar slåss som vanligt. Sixten: gäss och höns. Major: gässen. Berättaren: Gäss och höns omfattas inte. |
| `data/handboken.json:56`, Krigets regler | Djur som ger upp går hem till sitt hus och kommer inte ut igen. | Den som red eller körde blir rekryt igen. Det gäller bara gäss och höns | Gäss och höns som ger upp … |
| `game/Ui/HeroTricks.cs:147`, Skolklockan | Djuren bryr sig inte. | Suggorna och Rosa ställer upp på led med de andra | Gäss och höns bryr sig inte. |
| `data/radgivare.json:787`, Kaffebrist | … och stå där i tjugo sekunder. | Det tar en minut att ta mjölkpallen (`capture_seconds`). Tjugo sekunder är tiden för en plats | … och stå där i en minut. |
| `docs/installera.md:152` | Den är på 36 sidor … på sidorna 32 till 35. | Häftet har 44 sidor, och fingrarna står på 40 till 43 | Rättat |
| `game/Ui/GroupStatus.cs:63`, `game/Ui/ArmyPage.cs:486` | Slut på bensin. / Bensin kvar | Ångpiskan eldas med ved | Varans eget namn: Slut på ved. / Ved kvar. "Tankar vid" blev "Fylls på vid" |
| `data/handboken.json:242`, Två gårdar | … stannar var och en på stigen och röker pipa | Bara bärarna röker | … stannar varje bärare på stigen … |
| `data/handboken.json:529`, gubben | Ha honom hemma vid stugan, där han laddar om. | Holger bor i mangårdsbyggnaden | Ha honom nära hemmet, där han laddar om. |
| `game/Ui/Catalog.cs` (Snabbstart), `game/Ui/LobbyTable.cs:67` | en dryg halvtimme | Boken säger fyrtio minuter om samma sak | ungefär fyrtio minuter |

## Samma sak med olika namn

| Var | Stod | Nu |
| --- | --- | --- |
| `game/Ui/NarratorLines.cs:103` (`Small`), och de rader som gjorde om husnamnen själva | "vid lanthandeln", "Riv lillstugan?" i allt som koden sätter ihop: loggen, dagboken, tidningen, personens sida | Lanthandeln och Lillstugan behåller sin stora bokstav överallt, som beslutet säger. Övriga hus är små mitt i en mening |
| `data/campaign/prasten.json:14`, `skrothogen.json:10` och `:80`, `data/tidningen.json:62` | lanthandeln | Lanthandeln |
| `game/Ui/PersonTexts.cs:142`, `:145` | rustas i Logen | rustas i logen, som i raderna bredvid |
| `game/Ui/SchoolView.cs:213` | Arbetar i Åkern, Arbetar i Ängen | Arbetar på åkern, Arbetar på ängen |
| `game/View/Mascots.cs:271` | På väg till Boden. | På väg till boden. |
| `game/Ui/Catalog.cs`, slagfälten | hönschocktrupper | chockhöns |
| `data/handboken.json:209`, `:210` | jakttornet | Jakttornet, som de andra platserna |
| `data/handboken.json`, Tangenter | G: Grus | G: Grusväg, som rutan vid knappen |
| `game/Ui/FingerWords.cs` | Rådet i Stenbacken säger "Ta Grusväg bredvid Stig", men på plattan står det Grus på knappen | Med fingrar säger rådet Grus |

## Språket

| Var | Stod | Nu |
| --- | --- | --- |
| `data/handboken.json:408`, ladugården | Här får också Torpet kon Rosa | Här får Torpet också kon Rosa |
| `data/handboken.json:410`, fiskeboden | Det går fortare att få fram fisk än någon annan mat. | Fisk är den mat som går fortast att komma igång med. |

## Fattades

- Tangenterna 1 till 4 i en repris stod ingenstans i boken. De har en rad under Tiden. För att häftets baksida ska räcka är F5 och F9 kortade till "Snabbsparar och laddar".
- Slagfältet, platserna, Hela gården, Hus som står still, knappen Hem och att ångra Mata står alla i boken, och stämmer.

## Tonen: rättat

Raden om folket på personens sida, och rutan om gäss och höns. De nya är lika korta eller kortare.

| Var | Stod | Nu |
| --- | --- | --- |
| `game/Ui/PersonTexts.cs:77` | Röker en pipa. … Han står i vägen. | Röker en pipa på stigen. … |
| `game/Ui/PersonTexts.cs:78` | Rosa äter hö. Hötappen på metspöet är inte lika intressant längre. | Rosa äter hö. Hon går vidare när hon är klar. |
| `game/Ui/PersonTexts.cs:79` | Suggan äter potatis. Det går inte att resonera med henne. | Suggan äter potatis. Hon går vidare när hon är klar. |
| `game/Ui/PersonTexts.cs:80` | Sover på stående fot. På för dåligt humör för att vara vaken. | Sover på stående fot. Humöret är dåligt. |
| `game/Ui/Catalog.cs:238` | Skrämmer ut folk, men för att ta ett hus krävs det händer. | Skrämmer ut folk, men kan inte ta hus. |

## Tonen: förslag, inte ändrade

**Sixten och Major.** Raderna om vad de gör, som syns när man pekar på dem. De står som förut. Många slutar med en torr andra mening, men det är också rösten som Aron valde för de två den 26 december, och raderna har visats i bild sedan dess. **Arons svar den 31 december 2026, genom den styrande sessionen: "De kan vara kvar så."** Tabellen står kvar bara för att visa vad som föreslogs.

| Var | Före | Efter |
| --- | --- | --- |
| `game/View/MascotErrands.cs:50` | Drar sig tillbaka. Det är taktik. / Omgrupperar. Fort. | Springer hem för att gömma sig. / Springer hem för att vila. |
| `game/View/MascotErrands.cs:51` | Jagar {namn}. Allt annat får vänta. | Jagar {namn}. |
| `game/View/Mascots.cs:193` | På väg över till andra sidan. Obeväpnad. | På väg över till andra sidan. |
| `:219`, `:220` | Leder försvaret från under stugan. / Drar sig tillbaka. Det är taktik. | Ligger under stugan och tittar ut. / Springer hem för att gömma sig. |
| `:223` | Hade ett ärende hemma. / Kom på att han hade ett ärende hemma. | Har sprungit hem, där det är lugnt. / Springer hem, där det är lugnt. |
| `:233` | Skäller. Det är en varning. | Skäller på dem som kommer. |
| `:273` | Sitter vid {hus}. Har sagt vad som behövs. | Sitter vid {hus} och väntar på hjälp. |
| `:298` | Har rast med de andra. Från vad är oklart. / Har rast. Det står i reglementet. | Har rast med de andra. / Har rast med soldaterna. |
| `:326` | På väg till gränsen. Bara för att titta. | På väg till gränsen för att titta. |
| `:428` | Har inte suttit på bordet. | Har hoppat ner från bordet. |
| `:448` | Sitter på trappan. Det är hans trappa. | Sitter på trappan och tittar. |
| `:450`, `:451` | Sover på veden. Den ska ändå torka. / Sover. Väck honom inte för något mindre än fisk. | Sover på veden. / Ligger och sover. |
| `:453` | Sitter på bordet. Ingen har sett det. | Sitter på bordet och letar efter mat. |
| `:467`, `:483` | Har gått gränsen. Allt lugnt, tills vidare. | Har gått gränsen. Allt är lugnt. |
| `:491`, `:492` | Följer efter en bärare. Rutinkontroll. | Följer efter en bärare. |
| `game/View/Mascot.cs:175` | På väg. Inget brådskande. | På väg. |

**Det gömda.**

Det gömda har en egen ton, som någon har valt ("fullt allvar", överst i `data/gomt.json`), men många rader slutar med just den torra kvickhet som beslutet tar bort. Därför är de kvar tills Aron har valt. Säg vilka som ska bytas, så byts bara texten.

| Nr | Var i `data/gomt.json` | Före | Efter |
| --- | --- | --- | --- |
| 1 | `vid.bil` | Kör för mejeriet. Tar inte ställning. | Hämtar mjölk åt mejeriet. |
| 2 | `vid.kalsonger` | Hänger högt. Ingen har frågat efter dem. | Hänger på tork. |
| 3 | `vid.hamrar` | Lagar. Det var inte trasigt. | Slår i en spik. |
| 4 | `vid.kraftbord` | Räcker inte till alla. Det gör de aldrig. | Framdukade under månen. |
| 5 | `vid.flagga` | Hissad på båda gårdarna. Av olika skäl. | Hissad på båda gårdarna. |
| 6 | `vid.grot_tom` | Tomt. Ingen har sett något. | Tomt i morse. |
| 7 | `vid.hattlos` | Äger en hatt. Inte just nu. | Letar efter sin hatt. |
| 8 | `sixten_gor` | Har gått under stugan. Det är principiellt. | Har gått under stugan. |
| 9 | `radio` | Kaffepriset väntas sjunka. Kaffet har inte uttalat sig. | Kaffepriset väntas sjunka före hösten. |
| 10 | `radio` | Den säger pip. Vad den menar är inte känt. | Den säger pip, och går att höra på kortvåg. |
| 11 | `annonser` | Den som lånade stegen 1951 är välkommen med den. Ingen fråga ställs. En fråga ställs. | Den som lånade stegen 1951 ombeds lämna den vid grinden. |
| 12 | `loggen.alg` | En älg har gått över kartan. Den besökte ingen. | En älg har gått över ägorna och vidare mot skogen. |

## Sett, men lämnat

- På plattan står det **Gärde** på knappen för gärdsgården (`game/Ui/BuildPage.cs:169`). Ett gärde är ett fält, inte en mur, men hela ordet är bredare än knappen. Rubriken i rutan säger Gärdsgård.
- Knappen heter **Utbilda** och boken säger **lära upp**. Båda går att förstå.
- Rådgivaren skriver förbandens namn med stor bokstav ("en ur Gummibandet"), och berättaren och dagboken med liten ("en pyssling ur gummibandet", "mellan räfsbrigaden och krattkompaniet"). Berättarens sätt är ett val i koden (`NarratorLines.UnitName`, och ett test vaktar det).
- Raden överst på webbsidan ("Ett värdekedjebaserat grannkrig …") är inte ändrad. Den ser ut att vara vald med flit.

## Läst

- **Hela filen:** alla texter i `data/`: `handboken`, `radgivare`, `berattaren`, `tidningen`, `dagboken`, `grannens_hus`, `gomt`, `namn`, `buildings`, `units`, `goods`, `food`, `humor`, `professions`, `gubbarna`, `platser`, `sikt`, `snaret`, `start`, `snabbstart`, `trade`, de tio uppdragen och `kampanj`, och kartornas namn och beskrivningar. `webb/index.html` och `webb/sida.js`.
- **Alla texter, uttagna ur koden med ett skript:** `game/Ui`, `game/Net`, `game/Scenes`, `game/View`, `game/Audio` och `sim`. En text som sätts ihop av flera delar är läst i delar.
- **Hela filen:** `docs/installera.md`.
- **Till en del:** `CHANGELOG.md`: 0.9.2, 0.9.1 och det mesta av 0.9.0. Bara läst, inget är ändrat.
