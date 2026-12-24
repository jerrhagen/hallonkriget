# Håller spelet i längden? (F7, 24 december 2026)

Långa och hårda körningar av allt på en gång, innan Aron och hans kompisar sätter sig. Frågan var om spelet kraschar, hänger sig eller tappar en sparad match. Utgångspunkten var main vid `2c5a078`.

Svaret: på den här maskinen gör det inget av det. Körningarna hittade fem fel på vägen, och de är rättade. Det som inte gick att köra står sist, och det är inte lite: inget här har gått på ett riktigt grafikkort.

## Det som var fel

| Fel | Hur det syntes | Rättning | Prov |
|---|---|---|---|
| **Sixten och Major fastnade för alltid i ett hus som ställdes ut där de satt.** Vägen ut går genom huset, men spejaren släpptes bara fram till öppna rutor. Han räknade ut samma väg igen i varje tick och satt kvar resten av matchen, och ingen kunde skicka honom någonstans. Folket hade redan undantaget | Inspektionen, lång variant: "spejaren hos 3 har varit ute i en kvart med Fleeing", Hallonbacken | `UpdateScout` släpper ut honom genom huset han står i | `AHouseBuiltOnTheScoutDoesNotKeepHim` |
| **En kaffedräng som hade fått ett slag spärrade vägen för alla.** Hon slår aldrig tillbaka, men mindes den som slog så länge fienden levde, också på andra sidan kartan. Då räknades hon som i strid: ingen av de egna fick gå in på hennes ruta, och hon inte på någon annans | Vakthunden, lång variant: fem grupper stod fast kring en bod på Hallonbacken medan deras humör sjönk | `Hurt` ger henne ingen fiende att minnas | `TheCoffeeHandForgetsTheOneWhoHitHer` |
| **Höns utan skott gick fram och tillbaka mellan två rutor i evighet.** De går till logen när den är inom 25 rutor fågelvägen. Leder vägen dit först bort från logen är den utom räckhåll efter ett steg, och då vände de, och så om igen. Gruppen kom aldrig fram | Vakthunden, lång variant, Hallonbacken | Den som är på väg till en loge går klart, och byter inte till en annan på vägen | `AHenOnHerWayToTheEggsDoesNotTurnBack` |
| **Gick snabbsparet inte att ladda sade F9 bara "Det gick inte att ladda."** Listan i menyn sade varför, men inte F9 | Provet med gamla och trasiga sparfiler | Samma besked på båda ställena: "Sparad med andra regler. Går inte att öppna.", "Filen är trasig" | För hand, i spelet |
| **Flera på samma gård hette likadant.** Namnet räknas ur personens nummer, och namnen tog slut för fort: med fyra gårdar delade 9 till 32 personer namn med någon annan på gården | Ett befintligt prov föll när de rättade reglerna gav en lite annan match. Sedan mätt i 18 matcher | Fler förled i `data/namn.json`: ingen i samma 18 matcher | `NobodySharesANameOnTheirFarmInAMatchWithFourFarms` |

De tre första ändrar reglerna. `Replay.RulesVersion` är 27 (28 är den sista balansen, som kommer ovanpå), och reprisen i `sim.tests/Replays` är inspelad igen.

## De två oförklarade felen

**"Handle is not initialized"** (sett en gång, på en Mac med Intel). Orsaken är bevisad i ett eget litet Godotprojekt: när bara C# håller i en bild, en skuggare eller ett ljud är omslaget svagt. Städar skräpsamlaren bort det samtidigt som samma fil läses in igen på en annan tråd tappar Godot 4.4 bort handtaget, och nästa som rör filen får felet. Med en städare som med flit var långsam gav provet 315 sådana fel. I själva spelet har jag däremot inte lyckats framkalla det, varken i den nuvarande versionen eller i den före prestandasessionens rättning (26 matchbyten med samma långsamma städare). Prestandasessionen tog bort det farligaste stället, husens bilder. Kvar fanns ett fyrtiotal ställen som läste in filer själva med `GD.Load`, och vart och ett kunde i princip göra om det. Nu går alla genom `Pictures` och `HousePictures`, som håller i det de har läst tills ingen behöver det. `LoadingTests` faller om någon läser in en fil på egen hand igen.

**Undantaget i `HouseArt.AddParts`** (sett en gång, under slumpklick). Slumpklicken kör spelet utan fönster, och då har Godot en låtsasritare vars bildregister inte har något skydd mellan trådar. Läses en bild på en tråd medan en annan frågar efter sin kan svaret bli tomt. I det lilla provet hände det 6 gånger utan fönster och ingen gång med: den riktiga ritaren har ett lås. Det kan alltså inte hända den som spelar. Ikonerna tål nu ett tomt svar, så att proven inte faller på det.

## Vad som kördes

Allt på en Linuxdator i molnet med fyra kärnor och utan grafikkort. Grenen är mains `2c5a078` med rättningarna, om inget annat sägs. Sammanslagningen med main efteråt (femte speltestet) ändrade inte reglerna: `prestanda summor` ger samma kontrollsummor ur 20 matcher före och efter.

| Körning | Hur länge | Vad den gav |
|---|---|---|
| `HALLON_LANGKORNING=14`, NothingGetsStuck: 210 datormatcher på alla kartor, i alla svårigheter | 15 min | **Föll på main** i 2 matcher av 210 (kaffedrängen och hönsen). Grön efter rättningarna. Sex matcher har ingen vinnare efter 240 minuter. Alla är mot en lätt dator, och ingen i dem står fast |
| `HALLON_LANGKORNING=4`, de sex vakterna (varuräkning, inspektion, frågor, trasiga sparfiler, arbetsminnet, ögonblicksbild mitt i striden) | 20 min | **Föll på main** (spejaren; där hann ScratchTests och SaveMidBattleTests inte köras). Alla 20 prov gröna efter rättningen |
| `HALLON_LANGKORNING=40`, ChaosTests: avbrott och värdbyten | 3,5 min | 9 av 9 gröna |
| `tools/slumpklick.py`: match, uppdrag (alla tio), meny och slut, från dygnets alla timmar, i sol och regn, med snabbstart och två mot två | 63 000 steg i 69 spel | Inga fel. 8 000 av stegen gick med en skräpsamlare som med flit var långsam (`--skrap 30`) |
