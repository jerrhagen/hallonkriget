# Handbook

Handbokens innehåll. Gårdsboken i spelet (`game/Ui/`, tangenten B) och det tryckta häftet (`tools/handbok.py`, `docs/handbok/`) läser båda härifrån, så att de alltid säger samma sak som speldatan.

- `Book.cs`: läser `data/handboken.json` till `Book`: avsnitten, texten om varje hus, vara, yrke och enhet, de första minuterna, råden, tangenterna, greppen och kedjorna.
- `Numbers.cs`: talen i texterna. De skrivs aldrig för hand utan som vägen till talet i datan, och fylls i när boken läses.
- `Links.cs`: var varje vara kommer ifrån och vart den går, räknat ur recepten, maten, Lillstugan, logen och byggkostnaderna. Här räknas också hur många slag som krävs för att en enhet ska ge upp.
- `Chain.cs`: hela kedjan bakom en vara eller en enhet, med husen uppställda i steg så att så få streck som möjligt korsar varandra. Den som ritar behöver bara måtten på ett hus.

- `BookJson.cs`: allt i boken som JSON, med talen till tabellerna, för häftet (`dotnet run --project sim.cli -- handbok`).

Inget av det här används i en match. Modulen ligger i `sim/` för att spelet, `sim.cli` och testerna alla ska kunna läsa den, och följer därför samma regler som resten av mappen.

## data/handboken.json

| Del | Vad det är |
| --- | --- |
| `haftet` | titeln och det finstilta |
| `avsnitt` | ett avsnitt i taget: `id`, `titel`, `ingress` och `text`, en rad per stycke. En rad som börjar med `# ` är en rubrik och en som börjar med `- ` en punkt |
| `personer`, `skarmen`, `steg`, `rad`, `tangenter`, `grepp` | de fyra huvudpersonerna, skärmens delar, de första minuterna, Sixtens råd, tangenter och klick, och detsamma för fingrar |
| `hus`, `varor`, `folk`, `enheter` | en text per id i speldatan. `rad` på ett hus är det som är bra att veta när det byggs, `bra` och `akta` på en enhet är vad den kan och vad den ska akta sig för |
| `kartor` | kartorna i ordning. Namn och beskrivning står i kartfilen |
| `kedjor` | de som ritas i häftet: en `vara` eller en `enhet`, `lager` om det spelar roll, och `byt` när en vara köps i stället för att göras |
| `byt` | detsamma för alla andra kedjor |

**Tonen** är rak och varm (stil A, Arons beslut 26 december 2026, `docs/beslut.md`). Säg vad saken är och vad den gör, i hela meningar, som till någon som ska sköta gården i morgon. Inga skämt, ingen torr mening på slutet och ingen förklaring till varför spelet är som det är.

- Så: "Bär varorna mellan husen och ut till byggena. Ligger det högar utanför husen räcker bärarna inte till, och då behövs det fler."
- Inte så: "Bär allt som ska någonstans. De blir aldrig för många."

Husen har två texter: `text` säger vad huset är, `rad` vad som är bra att veta när det byggs. Säg inte samma sak i båda, och inte i `text` och `story` på en enhet. Undantaget är Sixtens råd (`rad` överst i filen), där det är han som talar: de skrivs som `data/radgivare.json`, i stil C.

Häftets sidor är fulla. En vara får plats på två rader, och blir ett avsnitt längre måste sidan granskas i bild (`python tools/handbok.py --sidor mapp`).

**Talen.** Ett tal ur spelet skrivs som vägen till det:

| I texten | Blir |
| --- | --- |
| `{units.rafsbrigaden.attack}` | talet i `data/units.json`, med siffror. I en lista letar den efter id:t (eller `good`, eller `buy`), och ett tal är platsen i listan: `{buildings.sagboden.recipes.0.out.brador}` |
| `{ord:...}`, `{Ord:...}`, `{en:...}` | med bokstäver, med stor bokstav, eller med en i stället för ett |
| `{ordning:...}` | tredje, tionde |
| `{minuter:...}` | sekunder som minuter. Går att sätta ihop: `{ord:minuter:...}` |
| `{halvminuter:...}` | sekunder som minuter med bokstäver, på en halv när: två och en halv |
| `{regel.stig_folk}`, `{antal.kartor}` | tal som står i koden (`Numbers.Rule`) |
| `{=1889}` | ett tal som inte finns i spelet |

**Det som inte är byggt än.** En rad i ett avsnitt som börjar med `{finns:gubbarna.smallare}` är borta så länge den saken har `"off": true` i sin fil, och kommer fram av sig själv när regeln är byggd. Med komma mellan flera räcker det att en av dem finns, som för en rubrik.

`sim.tests/Handbook` kräver att allt i speldatan har en text, att varje väg leder till ett tal och att ingen siffra och inget räkneord är skrivet för hand. `BookletTests` läser det byggda häftet i `docs/handbok` och jämför varje tal och varje pil i kedjorna med `data/`; är häftet byggt av en äldre data säger provet det i stället. Nya hus, varor och enheter kommer med i boken av sig själva; det enda som ska skrivas är texten.
