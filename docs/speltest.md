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

- **Uppdrag 10** spelades i tredje omgången, 5 och 8 i andra, se nedan.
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

## Rättat efteråt (O6)

| Vad som skavde | Vad som gäller nu |
|---|---|
| "Turas om" gjorde sådant som ingen har nytta av: syfingerborgar i uppdrag 6, trälansar på Torpet | Huset gör bara det lägret och uppdraget har användning för, och det som fattas först. "Turas om" går att välja överallt igen |
| Mjölkpallen lönade sig knappt | Mejeribilen köper all mjölk på pallen klockan sex, upp till tio, en kopp för varje. Lanthandeln tar två för koppen |
| En kaffedräng räckte inte till åtta man | En dräng klarar tio man och två klarar tjugo. Han bär fler koppar när armén är stor och räcker dem till alla inom två rutor |
| Lämnade värden var matchen slut för alla | En av de andra blir värd och matchen går vidare. Når ingen någon annan spelar var och en vidare mot datorn |
| Efter en laddning hade rådgivaren glömt vad han hade sagt | Han minns |

Skälen och siffrorna står i `docs/beslut.md` (Efter andra speltestet, O6).

## Kvar

Det som var kvar efter den omgången står, det som fortfarande gäller, sist i den tredje.

# Tredje omgången, 23 december 2026

Spelat med `tools/spela.py`: uppdrag 4, 7, 8, 9 och 10 till vinst på första försöket, 9 och 10 till vinst en gång till och 7 fram till snåret sedan råden ändrats, epilogen, Storgården mot datorn på lätt till seger, kafferasten i fält med en och två drängar, och de första fjorton minuterna på Slätten, Skogstjärnen och Myrbäcken.

| Match | Hur det gick |
|---|---|
| 4 Skrothögen | 8 av 30 minuter |
| 7 Hallonsnåret | 17 av 40 minuter, 7 av 8 soldater kvar |
| 8 Fläskkavalleriet | 26 minuter, 15 kvar |
| 9 Kaffebrist | 17 av 50 minuter, 14 kvar. Andra gången 14 minuter och 11 kvar, utan höns |
| 10 Total mobilisering | 17 minuter, 27 kvar. Andra gången 14 minuter och 19 kvar |
| Storgården på Grannarna, lätt | seger efter 89 minuter. Ett anfall slogs tillbaka på vägen |

## Rättat

| Vad som skavde | Vad som gäller nu |
|---|---|
| Uppdrag 7: "Håll snåret", men inte var gränsen går eller om tiden går. Uppdrag 9 och 10: ingen visade var pallen och boden står | Platsen har ett streck på kartan, grönt medan tiden går. Huset som ska tas är inringat på kartan och minikartan. Målens ruta säger varför tiden står still |
| Rådet att spärra sylten kom när bärarna redan hade ställt fram den, och inget visade var man klickar | Det kommer medan köket byggs, och fliken och varan är inringade |
| Uppdrag 7, 9 och 10: Sixten sade "skicka alla" utan att säga hur många, bad om samma sak om och om igen, och nämnde inte uppfinnaren, rekryterna i 9 eller att Hönshuset ska tillbaka till ägg | Råden är omskrivna. Uppmaningen att anfalla kommer när tillräckligt många är rustade, vilket slag de än är av (`rustade`) |
| Vedkatapulten hade inget att kasta: veden är spärrad i logen från början. Verkstaden gjorde katapulter av allt järn | Sixten säger båda sakerna. Raden i logen och gruppens rad säger att veden är spärrad |
| Den som gjorde något innan Sixten bad om det fick höra det senare ändå. I uppdrag 8 bad han om råttfällor i femton minuter när de första hade slagit igen | Det som är gjort är gjort |
| Pratbubblan låg över striden | Råden viker undan medan en strid syns på skärmen. Varningarna gör det inte |
| "Att bära ut kaffet är en kaffedrängs sak", när det var kaffet som var slut | En egen rad när det inte finns något kaffe på gården |
| En kaffedräng "stod still", vad han än hade med sig | Raden säger hur många koppar han har på brickan |
| Major sade allt om mjölken i ett långt råd som försvann efter åtta sekunder, och inget om fläskkavalleriet | Tre råd som går att följa: ladugården, mjölkpallen och grisstian. Ett råd som bara sägs en gång får stå i tjugo sekunder |
| "Fyra man är ingen styrka", till den som hade tolv. Rådet om brödet kom före Lanthandeln, och då räckte brädorna inte till någotdera | Texten stämmer hur många man än är. Boden och brödet kommer efter Lanthandeln |
| "Bordet är tomt. Det rapporteras härmed." | Varningen säger vad som hjälper |
| Man fick leta efter sten och vatten på de stora kartorna | Medan man håller i ett hus som behöver skog, sten, vatten eller landsväg är det närmaste stället inringat på minikartan |
| Raden vid musen hamnade under pratbubblan, och kom fram för kartan bakom panelen | Den står bredvid bubblan, och bara när musen är på kartan |
| Torpets snickarbod sades göra trälansar, och köket pannkakor i ett uppdrag utan | Raden nämner bara det gården har nytta av |
| Tal med två siffror var avhuggna på fläskkavalleriets rad i logen | De får plats |

På de tre kartorna syns tomtgränsen (en stenmur på marken, streckad på minikartan), och den som håller ett hus på fel sida får veta att det är grannens mark.

## Kvar, och var felet ligger

- **Uppdrag 7, 9 och 10 är vunna innan motståndet kommer** (`data/campaign/`). I 10 kommer första vågen minut 26, i 9 kommer de minut 14 och 28, i 7 minut 18. Den som följer råden är klar minut 14–17, så gärdsgården, gåshagen, katapulterna och höns-chocktruppen behövs aldrig.
- **Uppfinnarverkstan och Maskinhallen tar allt järn** (`sim/`). De har ett enda recept och slutar först när logen är full (`logen_stock`, 12). Efter en kvart hade logen fem katapulter och gården inget järn. På Storgården tog tre traktorer tolv järn. Två i logen borde räcka.
- **Snickarboden lägger brädorna på räfsor** (`sim/`), upp till tolv i logen, medan byggena väntar på brädor.
- **Veden är spärrad i logen** (`blocked` i `data/buildings.json`). Det är rätt tills någon har en vedkatapult. Spärren borde släppa när den första rustas.
- **Uppdrag 9: första kafferasten är alltid utan kaffe** om man utbildar folk. De sex kopparna går till Lillstugan, handeln är stängd och soldaterna dricker inte surrogat. Det kostar alla 20 i humör.
- **En hungrig kaffedräng äter inte av sin egen bricka** (`sim/Military/GameState.CoffeeBreak.cs`). Han var nere på en tredjedel av sitt humör med mat i händerna.
- **Grupper som skickas tillsammans går i var sin takt** (`sim/Military/`). Fläskkavalleriet (14) kom fram långt före räfsorna (10) och traktorn (6) och slogs ensamt: sju blev tre. Major varnar för det, men en gemensam takt vore bättre.
- **Traktorn som har kört slut på bensin i fält** är inte sedd. Raden finns ("Slut på bensin."), men min hann aldrig köra så långt.
- **Två datorer mot varandra** är inte provat, bara fönster och processer på samma. Det gäller också värdbytet: Windows brandvägg kan fråga den nya värden mitt i matchen.
- **Storgårdens dator** bygger mjölkpallen så sent att den sällan hinner använda den.
