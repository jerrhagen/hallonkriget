# Campaign

Kampanjens uppdrag. Ett uppdrag är en vanlig match med en egen början, låsta hus, mål och händelser. Allt räknas i simuleringen, så att det följer med i repriser och sparfiler.

- `Mission`, `GoalDef`, `EventDef`, `MissionCondition`: uppdraget som det står i filen. `MissionReader` läser det och säger ifrån när något inte går ihop.
- `MissionState` (`GameState.Mission`, null i en vanlig match): vad som har hänt, hur länge en plats har hållits och hur det gick. Ingår i `Hash()`.
- `GameState.Campaign.cs`: början, det som är låst, målen (`Progress`), händelserna, vågorna och villkoren (`Meets`). Körs sist i ticket, en gång i sekunden.
- `MissionPlan`: en nedskriven spelplan ur `data/ai/uppdrag`, som testerna vinner uppdragen med. Fälten står överst i filen: bland dem `muster` (så många samlas innan någon går) och `attack` med `with` och `minute`. Anfallet går strax efter kafferasten, de som rustas under tiden väntar till nästa, och är hälften borta går resten hem.

`Replay.For(setup)` spelar in ett uppdrag. Reprisfilen har uppdragets id, och dess kontrollsumma är `GameData.FingerprintFor(uppdraget)`: speldatan och uppdragets egen summa. En ändring i ett uppdrag gör därför bara det uppdragets sparfiler ogiltiga, inte de andra och inte vanliga matcher. Texterna räknas inte.

Tidningen som följer efter bildsidan står i `data/tidningen.json` och skrivs av `game/Ui/NewspaperWriter.cs`.

**Tonen** (stil B i `docs/beslut.md`, 26 december 2026): `before`, `task`, `say` och tidningen låter som en lantbrukskalender eller en journalfilm från 1958. Allt berättas som om det vore viktigt, och ingen låtsas om att det är höns. Sluta när saken är sagd: ingen torr mening på slutet, och ingen förklaring till varför något är som det är. I `after` talar den som skriver, i korta meningar om det den har sett.

## Filerna

`data/campaign/kampanj.json` har uppdragen i ordning, epilogens sidor (`kind` är bildens namn), eftertexterna och `table`: var träpjäserna står på kartbordet inför varje uppdrag, och sist när allt är över. Varje steg säger bara vad som har flyttats; `null` tar bort en pjäs. Varje uppdrag är en fil, `data/campaign/<id>.json`, och kartorna ligger i `data/campaign/maps/` i samma format som skirmishkartorna (`sim/Map/README.md`).

| Fält | Vad det är |
| --- | --- |
| `id`, `name`, `date`, `map`, `seed` | kartan är filens namn i `maps/`. Fröet är alltid detsamma |
| `weekday`, `hour` | veckodagen (`mandag`–`sondag`, samma som i `date`) och timmen då uppdraget börjar. Utelämnat: måndag klockan sex. En speltimme är en vecka, så lanthandeln är stängd ungefär 8,5 minuter på söndagen. En minut i uppdraget är 2,8 timmar på klockan |
| `pin` | var nålen sitter på kartbordets karta, i tusendelar |
| `before` | berättelsen på bildsidan före uppdraget, en lista med stycken. Bilden är `game/art/berattelse/<id>_fore.webp` |
| `before_date` | dagen den handlar om, om den inte är uppdragets |
| `task` | uppgiften, på bladet på kartbordet |
| `after` | bildsidan efteråt: `kind` (`dagbok`, `brev`, `rapport`, `almanacka`), `title`, `text`. Bilden är `<id>_efter.webp` |
| `start` | vad spelaren börjar med, se nedan |
| `neighbour` | samma fält som `start`, och `kind`: `raiders` (ingen gård, bara vågor), `farm` (en gård som sköter sig själv) eller `computer` (datorspelaren, med `difficulty`). Utelämnat: ingen granne |
| `buildings`, `units` | det som är upplåst. Resten syns inte i panelen |
| `new`, `new_units` | det av det som är nytt, för texten före |
| `sold_out`, `trade_closed` | varor lanthandeln har slut på, och om den är stängd |
| `minutes` | tidsgränsen, om det finns någon |
| `goals`, `events` | se nedan |

`start` och `neighbour`: `stock` (stugans förråd), `people` (yrke och antal), `buildings` (`id`, `at`, och vid behov `stock` för utlagret, `in` för inlagret och `recipe`), `paths` (två eller fler punkter i följd, snett så långt det går och sedan rakt), `soldiers` (`unit`, `count`, `at`, `facing`), `hero` (gubben är med) och `fed` (folket blir inte hungrigt). Arbetaren till varje hus kommer med av sig själv.

**Målen.** Alla ska gälla på samma gång. `count` är 1 om inget sägs, och varje mål har en `text`.

| Mål | Gäller när |
| --- | --- |
| `make` | så många av varan är gjorda eller köpta |
| `have` | så många ligger i förråden |
| `build` | så många färdiga hus av slaget står på gården |
| `clear` med `rect` | så många rutor av terrängen i rektangeln är röjda |
| `equip` | logen har rustat så många |
| `take` | så många av grannens hus av slaget är tagna |
| `repel` | så många vågor har kommit och är borta |
| `endure_minutes` | så lång tid har gått |
| `hold` med `radius`, `minutes` | egna soldater har stått där utan fiender så länge sammanlagt |
| `keep` | minst ett hus av slaget är kvar. Är alla tagna är uppdraget förlorat genast. Med `animals_seconds` räknas huset också som förlorat när djur har stått vid dörren så länge utan att någon försvarat det: de tar inga hus, men folket har gått hem |

Uppdraget är också förlorat när tiden är ute eller när alla förråd är tagna och inga soldater finns kvar.

**Händelserna** inträffar en gång, tidigast vid `minute` och `second` och när villkoren i `when` gäller. De har `say` (berättarens rad), `trade` (`opens` eller `closes`) och `wave`: en lista med grupper, var och en med `unit`, `count`, `at` (där de kommer in) och `targets` (husen de tar, i ordning, sedan det närmaste) eller `go_to` (en plats de ställer sig på). Den som ger upp går ut där gruppen kom in.

**Kafferasten** gäller spelaren först när kaffedrängen är upplåst, eftersom ingen annan kan komma med kaffet. En granne med `fed` blir inte hungrig, men har rast som alla andra.

**Villkoren** används i `when` och i Sixtens råd (`uppdrag` i `data/radgivare.json`). Med ett namn menas minst en: `{ "built": "logen" }`. Med ett objekt anges antalet: `{ "made": { "agg": 12 } }`. De som finns: `built`, `placed` (byggplatser räknas), `staffed`, `made`, `have`, `trades` (varan lanthandeln är ställd på), `blocked`, `profession` (kön räknas), `equipped`, och med bara ett tal `paths` (stigrutor), `traps`, `gone` (vågor som är borta), `goal` (målets nummer), `minute`, `gravel` (rutor grusväg, lagda eller beställda) och `crowded` (trängseln på spelarens värsta stigruta, `GameState.CrowdingAt`).

## Att göra eller ändra ett uppdrag

```
dotnet run --project sim.cli -c Release -- uppdrag gassen --karta      # kartan som text
dotnet run --project sim.cli -c Release -- uppdrag gassen              # spelplanen minut för minut
dotnet run --project sim.cli -c Release -- uppdrag gassen --passiv     # vad som händer om man inte gör något
dotnet run --project sim.cli -c Release -- uppdrag                     # alla, med tre frön
```

`sim.tests/Campaign/CampaignTests.cs` kräver att spelplanen vinner med en fjärdedel av tiden kvar och fler soldater kvar än förlorade, och att den som inte gör något förlorar.

Uppdrag 5, 7, 8, 9 och 10 har också en spelplan för en ny spelare (`gassen_ny` och så vidare): den följer Sixtens råd men sent, och tittar till armén var tjugonde eller trettionde sekund (`look_seconds`). Den ska också vinna. Spela den med `--plan=gassen_ny`.
