# Speltest, 22 december 2026

Spelet spelat genom gränssnittet, klick för klick, som någon som aldrig har sett det: menyerna, uppdrag 1, 2 och 3 till vinst, uppdrag 5 (första striden) till vinst på fjärde försöket, och en match på Grannarna mot datorn på lätt till bröd, soldater, order, rivning, spärrar och sparande. Verktyget är `tools/spela.py`. Tiderna är speltid.

## Rättat

| Vad som skavde | Vad som gäller nu |
|---|---|
| En vanlig match började med 33 ikoner och en tyst katt. Sexton brädor och nio sten räcker till fel hus, och då är det slut | Rådgivaren har råd också i en vanlig match, från Skogshuggarkojan till de första soldaterna (`"match"` i `data/radgivare.json`) |
| Rådet försvann efter 14 sekunder, och ett klick på Sixten för att höra det igen stängde av honom | Rådet står kvar tills det är följt. Ett klick viker undan det eller tar fram det. Pratet slås av i inställningarna |
| Det gick inte att veta vilken ikon eller vilket hus rådet menade | Det rådet handlar om är inringat med rödpenna: knappen, fliken eller huset på kartan |
| Ett hus blev rött utan förklaring, till exempel när bara dörren var blockerad | Bara rutorna som är i vägen är röda, dörren är märkt, och en rad vid musen säger varför |
| Ängens och stenbackens gränser gick inte att se | Det huset kan hämta ljusnar inom räckhåll medan man placerar det. Räcker det inte till säger raden vad som saknas |
| Husen på kartan hade inga namn | Håll musen stilla över ett hus: namnet och hur det är med det |
| Uppdrag 1: rådet om stigen krävde fler stigrutor än det behövdes, och de andra råden kom aldrig | Rådet är följt när dörren hänger ihop med ett förråd. Ett råd som har sagts två gånger släpper fram nästa |
| Stigar som inte är trampade syntes inte, särskilt inte i paus | De ritas svagt, och tydligare med stigverktyget i handen. Då syns också dörrarna som saknar stig |
| Uppdrag 5: den som följde råden hade fyra räfsor mot tjugo gäss | Råden säger tio rekryter medan Logen byggs, sedan nästan dubbelt så många, och att de nya ska skickas fram |
| Lillstugan stod still utan att säga att kaffet eller verktygen var slut | Rött i huset, och en varning från rådgivaren som namnger varan |
| Rådgivaren bad om fler bärare när ingen kan utbildas, om en bod till när den andra var tom, och samma sak flera gånger på några minuter | Varningarna kommer när de går att göra något åt, och samma varning högst var tredje minut |
| Berättaren rapporterade en strid när soldaterna bara blev utan kaffe | En strid kräver en fiende. Det uteblivna kaffet har en egen rad |
| Sixtens ram blev vit efter en stund | Ramen hålls kvar i minnet |
| Bytte man flik med ett hus i handen ställde nästa klick på kartan ut det | Byggflikens verktyg läggs undan när man byter flik |
| Huset i handen följde inte med när kartan rullade | Det gör det |
| Korv som betalning, sylt som recept och andra varor som inte finns i uppdraget | Bara det som går att få visas |
| Texten under Fortsätt var avhuggen, bubblan låg över menyn, inget sade att ett laddat spel står still | Rättat. Klockan är röd i paus |

Regin (`game/Scenes/Regi.cs`) kan nu spelas steg för steg medan spelet är igång.

## Kvar, utanför gränssnittet

Vyn (`game/View/`)
- **Stengärdsgårdar dyker upp runt varje planerad stig** på kartor utan tomtgräns, alltså i hela kampanjen, och försvinner när stigen är trampad. `TerrainProps.Border` ritar mur mellan alla rutor med olika ägare, och en planerad stig byter ägare från ingen till spelaren. Muren ska bara ritas när båda rutorna har en ägare (`GameMap.NoOwner`).
- **En stig som är trampad kan bli osynlig.** `PathNet.NearMain` ritar inte stigar närmare än tre rutor från nätet om ingen dörr ligger vid dem. Den som har dragit stigen ser pinnar, sedan ingenting.

Simuleringen (`sim/`)
- **Utebliven kaffe räknas som strid.** `CoffeeBreak` anropar `Hurt(p, NoCoffeeMood, null)`, som sätter `CombatTicks`. Då går hungern fortare, och när tiden är ute kommer `SurvivedClash`: tre raster utan kaffe ger medalj.
- **Stigar trampas sist.** Så länge det finns byggplatser gör hantlangarna inget åt stigarna. I matchen låg den första stigen, dragen under första minuten, orörd efter åtta minuter, just när den hade gjort mest nytta.
- **Lillstugan får vänta på kaffe och verktyg som finns.** Med fem bärare och flera byggen tog det över tre minuter innan ett verktyg bars från Stugan. Det följer beslutet att byggplatser går före hus som är höga från början, men den första handlaren är det som allt annat väntar på. Gränssnittet kan inte heller visa skillnaden mellan hög från början och hög av spelaren, för `Building` berättar inte vilket det är; nu står det bara i rutan med förklaringen.

Balansen och uppdragen
- **Uppdrag 5 är för svårt som första strid.** Första vågen är 20 gäss efter sju minuter. Nio räfsor klarade den, åtta som stod kvar förlorade mot nästa våg vid tio minuter, och tio gjorde det också. Uppdraget gick att vinna först med oavbruten utbildning från första minuten och varje ny man skickad fram genast. Spelplanen siktar på 18.
- **Startförrådet går att bygga bort.** Den som börjar med Logen (tio brädor, sex sten) har inget kvar till Sågboden. Inget i spelet tar en därifrån.
- **De första bröden** kom efter 24 minuter i matchen, med flera misstag på vägen. Byggordningen brodgarden får dem i minut 31, på sin egen karta.
