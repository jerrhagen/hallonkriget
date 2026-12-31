# Slutgranskning av reglerna och nätet, 31 december 2026

En genomläsning av `sim/` och `net/` som bara letar fel, sista dagen för sessionerna. Den utgick från main vid `8aaf00a` (regelversion 39). Tidigare genomgångar står i `docs/granskning/felsokning.md`, `kod.md` och `stabilitet.md`, och det som står där är inte upprepat här.

Fjorton fel är rättade, vart och ett med ett test som föll före och går igenom efter. 1–10 kom in med #283. Den som granskade den hittade 11 och 12, och det slumpade testet till 11 hittade 13 och 14. De fyra är rättade för sig. Raderna gäller filerna som de är efter alla rättningarna. Testerna körs med `dotnet test sim.tests -c Release --filter <namn>` (eller `net.tests`).

Graderna: **kraschar eller hänger**, **fel resultat** (reglerna gör något annat än de ska) och **skönhetsfel**.

## Rättat

| # | Fel | Var | Grad | Test |
|---|---|---|---|---|
| 1 | **Smällarna stannade matchen för gott.** Gubben använder smällarna, och en gås eller höna intill har så lite humör kvar att hon ger upp. Hon lämnade sin grupp men stod kvar i listan över folket, och senare i samma tick frågade koden efter hennes grupp: `ArgumentOutOfRangeException` i `UpdateSoldier`. Ticket blev aldrig klart, och varje nytt försök kastade samma fel (provat 500 gånger). Över nätet utförs kommandot hos alla, så där borde den ha stannat för alla samtidigt (det följer av låsteget och är inte provat). Datorn drabbades inte, för den använder egenskaperna sist i ticket | `sim/GameState.cs:126` | Kraschar och hänger | `TheCrackersSendATiredAnimalHome` |
| 2 | **En gäst kunde stoppa matchen för alla, för gott.** Bara värden får lämna över en gård till datorn. En gäst som skickade kommandot `ComputerTakeover` för ett steg längre fram gjorde ett hål i sina egna steg som ingen fyllde. Matchen stod kvar på samma tick också efter att gästen hade kopplats från. Det riktiga spelet skickar det aldrig, så det krävs ett trasigt eller ändrat spel. Hittat av det slumpade testet med trasiga gäster | `net/HostSession.cs:544` | Hänger | `AGuestCannotHandOverItsFarmFurtherOnAndStopTheMatch` |
| 3 | **En trasig värd fick gästens spel att hänga och fylla minnet.** Värden säger hur långt försprång alla ska ha, och gästen gör sina listor färdiga för hela försprånget på en gång. Sa värden elva dygn blev det miljontals listor. Värden går aldrig över en sekund, så det krävs ett trasigt eller ändrat spel hos den. Nu vägrar gästen och lämnar matchen. Hittat av det slumpade provet med trasiga värdar, som fastnade i tre fall av 1 600 | `net/ClientSession.cs:366` | Hänger | `AGuestDoesNotBelieveInAnUnreasonableLead` |
| 4 | **Den som hette som någon annan kom inte tillbaka till sin gård.** Den andra Kalle får heta "Kalle 2" i matchen, men spelet säger fortfarande "Kalle" när det har startats om. Värden jämförde hela namnet och svarade att matchen redan är igång. Samma sak för en gäst som heter som värden. Gården gick till datorn efter trettio sekunder | `net/HostSession.cs:601` | Fel resultat | `TheSecondWithTheSameNameAlsoGetsTheFarmBack` |
| 5 | **Den som startade om spelet mitt i en match kunde inte välja i nästa lobby.** Valen numreras, och värden hör bara på ett högre nummer än det senaste. Det omstartade spelet började om från ett, så läger, färg och Klar tog inte förrän efter lika många tryck som förra gången | `net/ClientSession.cs:435` | Fel resultat | `TheOneWhoRestartedTheGameCanChooseInTheNextLobby` |
| 6 | **Halt flyttade grupperna för gården i öster.** Den gården ställer upp spegelvänt, med ledaren på andra flanken, men Halt räknade som om ledaren stod på samma flank som i väster. Fem man i bredd klev fyra rutor åt sidan när de skulle stå stilla | `sim/Military/GameState.Military.cs:351` | Fel resultat | `AHaltedGroupStaysOnBothSidesOfTheMap` |
| 7 | **En ny stormning av att dela gruppen.** Vilan efter en stormning och kaffepausen stod bara på den gamla gruppen. Den halva som delades av kunde storma igen direkt och slapp stå still på rasten, och en sammanslagning tappade den andra gruppens vila. Datorn delar och slår också ihop | `sim/Military/GameState.Military.cs:369` och `:388` | Fel resultat | `SplittingAGroupDoesNotGiveItANewStorm`, `MergingAGroupDoesNotGiveItANewStorm` |
| 8 | **En hundkoja i den enda vägen gick inte att slå sig igenom.** Den som är instängd slår sönder det som står i vägen. Mot en koja gick bara hunden hem, och kojan stod kvar: efter tio minuter var gruppen fortfarande inte igenom | `sim/Military/GameState.Defence.cs:113` | Hänger (för gruppen) | `AKennelInTheOnlyWayIsBrokenDown` |
| 9 | **Lagkamratens gäss skrämde ens eget folk.** Gässen, traktorn och hunden tar humör av fiender i närheten. Koden frågade om ägaren var en annan, inte om det var en fiende | `sim/Military/GameState.Combat.cs:193` | Fel resultat | `TheGeeseOfATeammateScareNobody` |
| 10 | **En lagkamrat som fick kaffe hölls kvar.** Fiender som blir bjudna på rasten står kvar en halv minut och tackar. Det gällde också lagkamrater. De får fortfarande kaffet, men kan gå när rasten är slut | `sim/Humor/GameState.Humor.cs:221` | Fel resultat | `ATeammateWhoIsGivenCoffeeIsNotHeldThere` |
| 11 | **Samma stopp som 2, fast hos en ny värd.** När värden har försvunnit berättar gästerna för den nya vad de har hört. Den tog emot allt, också ett `ComputerTakeover` längre fram, i gästens eget namn eller i den gamla värdens, och matchen stod för gott. Det kräver ett ändrat spel och ett värdbyte. Ett riktigt övertagande kan också komma den vägen, om den gamla värden hann göra det innan den försvann, men det ligger alltid i det första steget som saknas. Nu tas bara det emot | `net/HostSession.cs:774` | Hänger | `AGuestCannotStopTheMatchAtANewHost`, `ABrokenHistoryDoesNotStopTheOthers`, och `WhatTheOldHostHandedOverStandsAtTheNewHost` för det riktiga |
| 12 | **Kalle 2 kunde få Kalles gård.** Är båda borta och Kalle 2 kommer tillbaka först säger spelet bara "Kalle", och den fick den förstas gård. Värden minns nu adressen de kom från och ger var och en sin. Det gäller bara den som har startat om spelet: den som är mitt i matchen säger hela sitt namn och kommer bara till sin egen gård, också hos en ny värd | `net/HostSession.cs:601` | Fel resultat | `BothWithTheSameNameGetTheirOwnFarmBack`, `TwoWithTheSameNameAndAddressKeepTheirFarmsAtANewHost` |
| 13 | **En hel gäst blev stående hos en ny värd.** Säger en annan gästs historia att datorn har tagit över gården, väntar den som sitter på den på att få börja om från början. När värden själv lämnar över en gård skickar den det beskedet, men inte när övertagandet kom med historien. De andra spelade vidare och den gästen stod still. Det kräver nästan alltid ett ändrat spel. Med hela spel måste värden försvinna just när den har lämnat över gården, så att bara en av gästerna hann få veta det | `net/HostSession.cs:786` | Hänger (för en spelare) | `TheGuestWhoseFarmWasHandedOverStartsAgainAtTheNewHost` |
| 14 | **En hel gäst fick hej då för en lista som värden själv hade skickat.** Alla skickar sina senaste listor flera gånger. Stod `HumanReturns` i en av dem kastade värden ut gästen, också när listan redan fanns hos värden. Det kräver att någon annan med ett ändrat spel har hittat på listan. Nu frågar värden först om den redan har listan, som för `ComputerTakeover` | `net/HostSession.cs:540` | Fel resultat | `OnlyANewListCanBeAgainstTheRules` |
| 15 | **Två med samma långa namn kunde bli utkastade efter ett värdbyte.** Ett namn får vara 20 tecken. Den andra får " 2" efter sitt, och på 19 eller 20 tecken blev det längre än så. En ny värd klippte bort tvåan när den kom, och då hette båda lika: den ena fick den andras plats och hej då. Nu kortas namnet så att siffran får plats | `net/HostSession.cs:423` | Fel resultat | `TwoWithTheSameNameAndAddressKeepTheirFarmsAtANewHost`, med 5, 18, 19 och 20 tecken i tre ordningar |
| 16 | **Beskedet sa att matchen går vidare när datorn skulle ta gården.** Värden delar gård med någon och dör, och den andra kommer inte heller. Räckte värdens listor längre än den andras väntade matchen bara på den andra, och den döda värden räknades som kvar på gården. Beskedet och knappen ("Spela vidare" i stället för "Låt datorn ta över") var fel hos alla som var kvar. Matchen räknades rätt | `net/NetSession.cs:126` | Fel besked | `SharedFarmTests.ADeadHostDoesNotKeepTheFarmGoing`, och `natprov.py --fall deladdod` |
| 17 | **Datorn tog gården en halv minut senare än spelet sa.** Försvinner två från samma gård och värden är kvar togs den ena över efter trettio sekunder. Den andras listor räckte oftast några steg längre, och då väntade matchen trettio sekunder till på den. Beskedet och nedräkningen gällde den första, och knappen "Låt datorn ta över" fick tryckas två gånger. Nu går de på en gång, när den som försvann sist har fått sin halva minut. Med riktiga spel lovade beskedet gården vid 30 sekunder, och datorn tog den vid 60,1 förut och vid 30,2 nu | `net/HostSession.Pace.cs:118` | Fel besked | `TheComputerTakesTheFarmWhenTheGameSaysSo`, `OnePressGivesTheFarmToTheComputer`, `WhoComesBackInTimeKeepsTheFarm` |
| 18 | **Den nya värden och gästerna sa olika saker.** Medan den nya värden väntade in de andra nämnde den dem som kunde komma, och gästerna dem vars listor saknades i just deras steg, ofta den döda värden. De kunde säga olika både om vem matchen väntade på och om datorn skulle ta gården. Ett slumptest som jämför vad alla säger hittade det i 923 av 2 446 jämförelser, och nu i ingen | `net/NetSession.cs:117`, `net/ClientSession.cs:60` | Fel besked | `EveryoneHearsTheSameWhileTheNewHostWaits` |
| 19 | **Spelen gick isär när värden dog strax efter en överlämning.** Någon har varit tyst, och värden lämnar gården till datorn. Några tiondelar senare dör värden, så att bara en del av gästerna hann få veta det. Vaknade den tysta just då och kom först till den nya värden gällde dess egna listor där, medan någon annan redan hade räknat med datorn. Matchen stannade för alla med besked. Nu väntar den nya värden med det någon säger om sin egen plats tills någon annan har sagt detsamma eller alla är framme, och en överlämning går före. Matchen stod ändå stilla så länge, så väntan är inte längre än förut (mätt i 160 värdbyten: 11,6 sekunder i snitt både före och efter, för det mesta tiden innan en tyst värd räknas som borta). Av 600 slumpade matcher gick 10 isär före och ingen efter. Den som lämnar under tiden tas över först när alla är framme, och den som startar om spelet får tillbaka sina listor: annars hade någon annan kunnat räkna med dem redan (det första hittat av granskaren av rättningen). Står den tystnade själv först på tur att bli värd finns felet kvar: se 10 längre ner | `net/HostSession.cs:545` | Matchen tar slut | `WhoWakesUpAfterTheHandoverStartsOver`, `TheHostDiesJustAfterAHandover`, `AGuestLeavesWhileTheNewHostWaits`, `AGuestCanTellOfItsOwnHandover` |

Testerna till 1 och 6–10 ligger i `sim.tests/Stability/LastReviewTests.cs`, de till 2–5 och 11–19 i `net.tests/BrokenPeerTests.cs`, `MatchTests.cs`, `EveningTests.cs`, `SuccessionTests.cs` och `SharedFarmTests.cs`. 11–19 rör bara `net/` och beskedet i spelet: ingen kontrollsumma, inget meddelande och inte protokollet är ändrat.

### Vad det ändrar i en match

Rättningarna av 1 och 6–10 ändrar vad som kan hända, så en match med samma frö går annorlunda från första gången en grupp delas, slås ihop eller något av det andra händer. `Replay.RulesVersion` är 39 och har inte varit i någon utgåva, så den är inte höjd. De sparade kontrollsummorna i testerna och byggordningen `brodgarden` är oförändrade.

`sim.cli prestanda summor` före och efter: alla tio uppdragen har samma summor. Alla femton vanliga matcher skiljer sig, efter en stund.

`sim.cli dator 200 normal` på Grannarna, före och efter. Med 200 matcher är felmarginalen ungefär sju procentenheter, så inget av det här är en ändrad balans:

| | Utan platser, före | efter | Med platser, före | efter |
|---|---|---|---|---|
| Torpet / Storgården vann | 47 / 53 % | 47 / 53 % | 51,5 / 48 % | 51 / 49 % |
| Startplats 1 / 2 vann | 52 / 48 % | 56 / 44 % | 56 / 43,5 % | 52 / 48 % |
| Matchens längd i snitt | 62 min | 61 min | 61 min | 63 min |
| Avgjorda vid snåret | 50 % | 46 % | 40,5 % | 42 % |
| Matchens första anfall | minut 47 | minut 47 | minut 47 | minut 46 |

`sim.cli uppdrag`: 30 vunna av 30.

## Hittat men inte rättat

Det som är mest värt att titta på står först. Inget av det stör en vanlig match mellan vänner.

1. **En gäst med ett ändrat spel kan fortfarande störa.** Grad: hänger, men bara med ont uppsåt.
   - `net/HostSession.cs:504`: en gäst som säger att kontrollsummorna skiljer sig (`DesyncFound`) stoppar matchen för alla. Värden tar gästens ord för det. Det är meningen så länge alla är ärliga: någon måste kunna säga till.
   - `net/Messages.cs:245`: en lista får ha 20 000 kommandon, och en gäst får ligga 64 steg före. Det blir tungt för alla, men ingen krasch hittades. Meningar i chatten har ingen gräns i antal.
   - `net/HostSession.cs:761`: en ny värd tror på det gästerna säger att de andra har skickat. Det måste den göra, för den gamla värden kan ha hunnit skicka till dem och inte hit. Hittar en gäst på något åt någon som är kvar skiljer sig kontrollsummorna, och matchen stannar med besked.
2. **En orimlig siffra ger det kortaste försprånget i stället för det längsta.** `net/HostSession.Pace.cs:76`: `need + LeadMarginMs` slår runt om en gäst säger att den behöver `int.MaxValue`. `Rtt` på samma ställe begränsas (`HostSession.cs:485`), men inte `Need`. Kräver också ett ändrat spel. Rättas med `Math.Clamp(m.Need, 0, 10_000)`. Grad: skönhetsfel.
3. **Nedräkningen efter en paus nollställs inte i lobbyn.** `net/HostSession.Pace.cs:31`: trycker någon Fortsätt, värden går till lobbyn och en ny match börjar, allt inom tre sekunder, lever `_resumeAt` kvar. Läst, inte provat, och det hinner knappast någon. Grad: skönhetsfel.
4. **`jamfor` säger inte alltid varför två repriser är olika.** `sim/Replay/ReplayComparison.cs:98`: skiljer sig valen Bara det man ser eller Platser, eller kartans platser, nämns inte det. Grad: skönhetsfel, bara i verktyget.
5. **Villkoret `paths` i ett uppdrag räknar alla stigar på kartan, också grannens.** `sim/Campaign/GameState.Campaign.cs:426`. Inget uppdrag och inget råd använder villkoret i dag. Den som skriver ett nytt uppdrag med det behöver rätta det först. Grad: fel resultat, men ingen kan råka ut för det nu.
6. **Datorn kan byta vara i en lanthandel som är tagen.** `sim/Ai/GameState.Production.cs:138` frågar inte om huset är taget. Det får ingen följd, för ett taget hus handlar inte. Grad: skönhetsfel.
7. **`CommandCodec.Decode` litar på längden i datan.** `sim/Commands/CommandCodec.cs:46`. Bara testerna anropar den. Sparfilerna och nätet läser på ett annat sätt, som har gränser. Grad: skönhetsfel.

8. **En hundkoja som matas går fortfarande inte att bryta igenom.** `sim/Military/GameState.Defence.cs:170`. Hunden äter en korv när kojan har tagit 45 i skada, och korven lagar lika mycket. Skadan från den som bryter sig igenom räknas på samma ställe och behöver nå 150. En traktor som slår ensam är igenom på 57 sekunder utan korv, på drygt två minuter med en korv var tjugonde sekund och på en kvart med en var tolfte. Med en var elfte kommer den aldrig igenom (provat i en kvart). Det kräver att korven bärs dit hela tiden: kojan rymmer fem. Rättningen av 8 ovan gäller alltså kojan som inte matas så ofta. En rättning vore att räkna skadan från genombrottet för sig. Grad: hänger (för gruppen), men sällsynt.
9. **Två med samma namn hemma hos samma familj går inte att skilja åt.** `net/HostSession.cs:601`. Sitter Kalle och Kalle 2 bakom samma router och värden någon annanstans har de samma adress. Är båda borta samtidigt får den som kommer först den förstas gård, som förut. Det går att undvika genom att heta olika. Grad: fel resultat, sällsynt.

10. **Spelen kan fortfarande gå isär om den som tystnade själv är först på tur att bli värd.** `net/ClientSession.cs:261`. Samma läge som 19 i tabellen: värden lämnar en gård till datorn och dör inom några tiondelar. Hör gården till den med lägst nummer av de andra blir den själv värd när den vaknar, för den vet inget om överlämningen. Den som vet det hittar dit och har redan räknat med datorn. Matchen stannar för alla med besked, och reprisen sparas (provat: 36 av 160 matcher där värden dör inom 250 ms, lika många före och efter rättningen av 19). Den nya värden kan inte bara ta emot överlämningen: de som har kommit dit kan redan ha räknat med dess listor, och en värd kan inte börja om. En rättning vore att den som värden senast sa var borta står sist på tur, både när en ny värd väljs (`FindNewHost`) och när två värdar letar efter varandra (`Search`). Det ändrar vem som blir värd också i vanliga värdbyten och behöver provas för sig. Grad: matchen tar slut, men mycket sällsynt.
11. **En gäst med ett ändrat spel kan ge den nya värdens egen gård till datorn.** `net/HostSession.cs:774`. Säger dess historia att den gamla värden lämnade den nya värdens gård till datorn, i just det steg som saknas, gäller det. `GiveBack` (`net/HostSession.Pace.cs:171`) lämnar aldrig tillbaka värdens egen gård, så datorn har den resten av matchen (provat). De andra spelar vidare och räknar lika. Det går inte att bara neka: den gamla värden kan ha gjort det på riktigt. En rättning vore att den nya värden tar tillbaka sin gård själv, med `HumanReturns`. Grad: fel resultat, men bara med ont uppsåt.

### Osäkert om det är ett fel

- **Gruppen kliver åt sidan efter en strid.** `HaltAfterFight` (`sim/Military/GameState.Military.cs:506`) ställer upp gruppen där ledaren står, fast ledaren står på flanken. Knappen Halt räknar om det till mitten. Det kan vara meningen, för efter en strid står de ändå huller om buller, och datorns matcher är mätta med det.
- **Den delade halvan ställs alltid på samma sida**, också för gården i öster som annars är spegelvänd (`SplitGroup`, `:363`). Det syns knappt.

## Letat efter utan att hitta något

- **Determinism.** Ingen `Dictionary` eller `HashSet` gås igenom där ordningen spelar roll, inga flyttal, ingen klocka. Vakterna för `Hash()`, arbetsminnet och speldatans fingeravtryck går igenom.
- **Lag.** Varje jämförelse av ägare i `sim/` är läst. Bara 9 och 10 ovan frågade fel.
- **Kommandon på någon annans gård**, på hus och grupper som inte finns och med orimliga tal: vägras.
- **Slagfälten och platserna**: uppställning, seger, vimplarna, egenskaperna och betalningen, också i lag.
- **Hus som rivs, tas eller slås sönder medan någon är på väg**, tomma grupper och den sista i en grupp som går hem.
- **Handboken.** Hela `data/handboken.json` är jämförd med `data/` och koden. Ingen motsägelse.
- **Nätet**: gränserna i varje meddelande, återkomsten, bytet av värd, två på samma gård.

Läst: hela `net/` och `sim/`, utom början av `sim/Data/GameData.cs` (beskrivningarna av hus och varor) och `sim/Handbook/BookJson.cs`, som bara skriver ut häftet. I `game/` är bara nätets anslutning och sparfilerna lästa.

## Nya prov

- `RandomCommandTests.AnythingCanBePressedAndSavedWithEveryRule`: slumpade kommandon med platserna, Bara det man ser, lag och slagfälten, som slumptestet inte hade med förut. Lång körning med `HALLON_LANGKORNING=1`: tio matcher på en timme var, inget fel. Vakthunden noterade tre byggen som ingen hade byggt på i tio minuter. De är undersökta: det slumpade trycket ställer ut hus fortare än fyra hantlangare hinner med, och alla fyra arbetar hela tiden.
- `BrokenSaveTests.ABrokenSaveWithArmiesPlacesAndTeamsIsPlayedOrRefused`: trasiga sparfiler från Stora slaget och från Hallonbacken med lag och platser. 600 filer, varav 45 gick att spela och resten vägrades som de ska.
- `net.tests/BrokenPeerTests.cs` (ny): en gäst eller en värd skickar meddelanden som går att läsa men inte stämmer, och en del som inte går att läsa, till riktiga sessioner. De andra får inte krascha, de ska räkna lika, och de ska kunna spela vidare när den trasiga har gått. Hittade fel 2 och 3. `ABrokenHistoryDoesNotStopTheOthers` (tillagd efter #283) låter värden försvinna och en gäst berätta något påhittat för den nya. Före rättning 11 stannade 8 av 31 sådana matcher för gott. Efter den hittade testet 13 i 2 matcher av 1 541, och 14 i en av 3 081.

## De långa körningarna

| Körning | Kod | Resultat |
|---|---|---|
| `HALLON_LANGKORNING=14`, `NothingGetsStuck`: 210 datormatcher | grenen | Inget fastnade. Två matcher på Hallonbacken med lätta datorer fick ingen vinnare på fyra timmar. I `stabilitet.md` var det sex av 210 |
| `HALLON_LANGKORNING=40`, `ChaosTests` | före rättningarna | 11 av 11 |
| `HALLON_LANGKORNING=10`, `ChaosTests` | grenen | 11 av 11 |
| `HALLON_LANGKORNING=6`, vakterna (varuräkning, inspektion, frågor, trasiga sparfiler, arbetsminnet, ögonblicksbilden, främmande kommandon) | före rättningarna | 26 av 26 |
| `HALLON_LANGKORNING=2`, samma vakter | grenen | 28 av 28 |
| `BrokenPeerTests`, trasiga gäster: 600 matcher, 10 906 trasiga meddelanden | grenen | Inget fel |
| `BrokenPeerTests`, trasiga värdar: 3 000 matcher som inte hade spelats förut | grenen | Inget fel |
| `natprov.py --fall alla`: riktiga spel mot varandra, tretton fall | grenen | Alla godkända |

Efter rättningarna 11–14, som bara rör `net/`:

| Körning | Resultat |
|---|---|
| `HALLON_LANGKORNING=40`, `ABrokenHistoryDoesNotStopTheOthers`: 3 081 trasiga historier | Ingen hel spelare blev stående eller utkastad. 90 matcher stannade med besked, för historien sa något annat i en hel spelares namn |
| `HALLON_LANGKORNING=40`, `ChaosTests` | 11 av 11 |
| `HALLON_LANGKORNING=20`, resten av `BrokenPeerTests`: 400 matcher med en trasig gäst, 4 000 med en trasig värd | Inget fel |
| `natprov.py --fall alla` | Alla tretton godkända |
| `ChaosTests` i 40 varv med en räknare i `Gather` (före 13 och 14) | Alla övertaganden som kom med en hel gästs historia låg i det första steget som saknades. Den nya kontrollen nekade inget helt spel |

Efter rättningarna 17–19, som bara rör `net/` och beskedet i spelet. Körningarna är gjorda innan fallet där någon lämnar under insamlingen rättades. Vad som kördes om efter det står i pull request #319:

| Körning | Före | Efter |
|---|---|---|
| `dotnet test -c Release` | | 1 979 i `sim.tests` och 185 i `net.tests`, inget fel |
| `natprov.py --fall alla`, utan och med `--platser` | Alla tretton godkända, båda | Alla tretton godkända, båda |
| `HALLON_LANGKORNING=40`, `ChaosTests` | 11 av 11 | 11 av 11 |
| `tools/internetprov.py`, åtta fall | Alla som väntat | Alla som väntat |
| `HALLON_LANGKORNING=40`, `ABrokenHistoryDoesNotStopTheOthers`: 3 081 trasiga historier | 90 matcher stannade med besked | 95 stannade med besked. Ingen hel spelare blev stående eller utkastad. Det en annan säger om en gäst går nu före det gästen säger själv, så en påhittad historia får rätt lite oftare |
| `HALLON_LANGKORNING=20`, resten av `BrokenPeerTests` | Inget fel | Inget fel |
