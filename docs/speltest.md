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

## Rättat efteråt

| Vad som skavde | Vad som gäller nu |
|---|---|
| Stengärdsgårdar runt varje planerad stig på kartor utan tomtgräns | Muren ritas bara mellan två ägares mark |
| En stig som var trampad kunde bli osynlig | Varje trampad ruta ritas |
| Utebliven kaffe räknades som strid: snabbare hunger, och medalj efter tre raster | Det kostar humör och inget annat |
| Stigar trampades sist. Den första låg orörd efter åtta minuter | En av hantlangarna tar stigarna medan de andra bygger |
| Lillstugan fick vänta i över tre minuter på kaffe och verktyg som fanns | Betalningen för nästa elev bärs dit före byggmaterialet |
| Det gick inte att se om en hög prioritet var husets egen eller vald | Staplarna är bleka tills man själv har valt |
| Uppdrag 5 gick att vinna först på fjärde försöket | Tio gäss i första vågen i stället för tjugo, och ingen kafferast innan kaffedrängen finns. Tio räfsor vid hönshuset räcker |
| Den som började med Logen satt fast utan brädor och sten | Hantlangarna gör för hand det en byggplats saknar, långsamt, och Sixten säger vilket hus som behövs |
| Samma sak med kaffet: två koppar till bärare, och ingen kunde bli handlare | Den första handlaren kommer utan betalning när kaffet är slut |

Skälen och siffrorna står i `docs/beslut.md` (Efter speltestet).

## Kvar

- **Uppdrag 5, 8 och 10 är inte spelade av en människa sedan de ändrades.** En spelplan som är sen och ouppmärksam vinner dem, men den klickar aldrig fel.
- **De första bröden** kom efter 24 minuter i matchen, med flera misstag på vägen. Byggordningen brodgarden får dem i minut 26, på sin egen karta.
