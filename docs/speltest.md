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

- **Uppdrag 10 är inte spelat genom gränssnittet sedan det ändrades.** 5 och 8 spelades i andra omgången, se nedan.
- **De första bröden** kom efter 24 minuter i matchen, med flera misstag på vägen. Byggordningen brodgarden får dem i minut 26, på sin egen karta.

# Andra omgången, 23 december 2026

Spelat med `tools/spela.py` av samma slags spelare: klick för klick, med en bild efter varje steg. En hel match på Grannarna mot datorn på lätt (vinst efter 68 minuter), en förlust på normal utan att göra något (69 minuter), Storgårdens första 22 minuter, uppdrag 5, 6 och 8 till vinst på första försöket, två fönster mot varandra, inställningarna och sparandet.

| Uppdrag | Hur det gick när man följer Sixten |
|---|---|
| 5 Gässen | 15 minuter, 13 räfsor kvar och ingen förlorad |
| 6 Kalla nätter | 16 av 30 minuter |
| 8 Fläskkavalleriet | 26 minuter, 14 soldater kvar och 2 förlorade |

## Rättat

| Vad som skavde | Vad som gäller nu |
|---|---|
| En grupp som stod still såg likadan ut vad det än berodde på | Ikonen i listan säger varför: strid, kaffe, mat, skott, bensin. En liten skylt ovanför flaggan säger samma sak på kartan, och raden vid musen när man pekar på en grupp (`GroupStatus`) |
| Ett hus blev taget utan förvarning. Berättaren sade det efteråt | Berättaren varnar när någon har stått vid dörren i sex sekunder, huset får en röd ram som blir hel när tiden är ute, och minikartan ringar in platsen. Striderna ringas också in (`Alarms`) |
| Ingenstans stod hur man vinner | Rådgivaren säger det när armén börjar bli färdig, raden vid musen säger det på grannens förråd, och berättaren säger hur många förråd som är kvar |
| Rådgivaren tystnade vid de fyra första räfsorna | Tre råd till: kaffedrängen, fler rekryter och hur man anfaller |
| Kafferasten kom utan förklaring, och den som hade en kaffedräng fick rådet att skaffa en | Berättaren förklarar den första rasten. Har man en dräng säger raden hur mycket han bär |
| "4 grupper" var avhugget, "Gör olika saker" sade ingenting, och knapparna hoppade när raden blev längre | Raden har en egen plats, och med flera grupper sägs det viktigaste och vem det gäller |
| Skyttar och kaffedrängar ställde sig i samma led som gardet | Skickas flera grupper går de i ett led bakom |
| "Räfsbrigaden mötte räfsbrigaden", och samma rad för varje hus som togs | Den andra är "från andra sidan". Tas många hus på en gång sägs det första, resten står i loggen |
| Besked som "Sparat." slängde raden om en strid | Raden kommer tillbaka efteråt |
| Dagboken räknade soldater som blivit slagna till "Gav upp av hunger" | Raden är "Andra som gav upp" och räknar inte soldaterna |
| Slutet sade inte rent ut vem som vann | "Hallonkriget är över, och vi förlorade." |
| Logen visade kaffedrängens anfall 0 och försvar 0 och inget mer | En rad om vad varje enhet är bra på |
| Storgården: inget om mjölken, bensinen eller att drängen bär två. Mjölkpallen hade ingen status, och folket var pysslingar i panelen | Major nämner mjölken och bensinen, pallen säger om mjölken är hämtad, bäraren säger två åt gången och en dräng står på fliken |
| Sixten bad om räfsor fast snickarboden redan stod på räfsor, och om nya råttfällor när de gamla slagit igen | Ett råd är följt när receptet är valt, och ett råd som har följts sägs inte igen |
| "Vi har 0 kaffe" medan fem koppar stod i Lanthandeln, "1 gav upp" | Allt kaffe på gården räknas, och en och inget skrivs med bokstäver |
| Uppdrag 6: inget om rekryter, och rådet att byta recept i en enda smedja stannade den | Två smedjor, fem rekryter, och ett recept i taget |
| Uppdrag 8: inget om rekryter eller var man ska stå | Två råd till |
| Målet att rusta soldater hade en klocka som bild, bredvid klockan för tiden | Enhetens egen bild |
| Sixten sade att kaffet dricks klockan tio | Var tionde minut |
| Stort gränssnitt: rullisten låg över den femte kolumnen och Logen var utanför bild | Sidan krymper tills den får plats i panelen |
| Lobbyn: knappar som inte gick att trycka på utan förklaring, exempeladressen såg ifylld ut, "Ingen kontakt med värden" | En rad säger vad som återstår, vem man väntar på, och vad som ska kontrolleras när ingen svarar |
| Ett klick på Lämna matchen gav bort gården för gott | Knappen frågar en gång, och säger om det är slut för alla |

`tools/spela.py` kan nu skriva i fält (`skriv:Aron`), och spelets inställningar gäller också när det spelas så.

## Kvar

- **"Turas om" gör sådant som ingen har nytta av** (`sim/Buildings/Building.cs`, valet av recept när `SelectedRecipe` är -1). Alla recept är med, också de som lägret eller uppdraget inte använder. I uppdrag 6 gick järnet åt till syfingerborgar, och Torpets snickarbod gör trälansar. Panelen låter en inte välja det längre i de husen, men kärnan borde hoppa över dem.
- **Mjölkpallen lönar sig knappt.** Två mjölk blir en kopp, en gång om dagen, alltså högst sex koppar i timmen. Lanthandeln ger samma pris hur ofta som helst (`daily` i `data/buildings.json`).
- **En kaffedräng räcker inte.** Med åtta man fem till tio rutor bort hann en dräng med tre koppar på rasten, och två drängar hade gett fem av femton sin kopp när en kvarts minut av rasten var kvar. Rasten är en minut och brickan fyra koppar (`coffee_break_seconds` och `tray` i `data/units.json`).
- **Lämnar värden är matchen slut för alla**, också med fyra gårdar (`net/HostSession.cs`). Spelet säger det, men ingen annan kan ta över.
- **Efter laddning har rådgivaren glömt vad han har sagt.** Råden om sådant som går att göra ogjort, som råttfällorna, kommer då tillbaka en gång till.
- **Uppdrag 7, 9 och 10** är inte spelade genom gränssnittet, och uppdrag 8 inte om från början sedan råden ändrades. Två datorer mot varandra är inte provat, bara två fönster på samma.
