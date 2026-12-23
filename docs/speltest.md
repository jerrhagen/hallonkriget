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

## Rättat efteråt (O7)

| Vad som skavde | Vad som gäller nu |
|---|---|
| Uppdrag 7, 9 och 10 var vunna innan motståndet kom | Vågorna kommer medan man bygger, vakten är starkare, och gärdsgården, hönsen, katapulten och gässen står bland målen. Spelplanerna tar 18, 22–32 och 29–33 minuter i stället för 12, 18 och 16 |
| Uppfinnarverkstan och Maskinhallen tog allt järn, och Snickarboden brädorna | Husen slutar när gården har nog: två katapulter, en traktor, sex räfsor och en till för varje rekryt som väntar. Panelen säger att huset väntar tills fler behövs |
| Veden var spärrad i logen, och katapulten hade inget att kasta | Logen släpper in veden när den första katapulten bärs dit |
| Uppdrag 9: första rasten var alltid utan kaffe | Finns inget kaffe bär kaffedrängen surrogat. De muttrar, men står kvar |
| En hungrig kaffedräng åt inte av sin egen bricka | Han äter när han har 60 procent kvar, som de andra |
| Grupper som skickades tillsammans gick i var sin takt | De går i den långsammastes takt tills någon ser en fiende |
| Hönorna fastnade vid logens dörr med hälften av skotten kvar, och gav upp av hunger | De tar ett nytt ägg och går tillbaka |

Skälen och siffrorna står i `docs/beslut.md` (Efter tredje speltestet, O7).

## Kvar

- **Traktorn som har kört slut på bensin i fält** är inte sedd. Raden finns ("Slut på bensin."), men min hann aldrig köra så långt.
- **Två datorer mot varandra** är inte provat, bara fönster och processer på samma. Det gäller också värdbytet: Windows brandvägg kan fråga den nya värden mitt i matchen.
- **Hallonbacken** med fyra datorer: Torpet vinner bara en tredjedel av matcherna. Med två gårdar är lägren jämna.

# Fjärde omgången, 23 december 2026

Uppdrag 7, 9 och 10 spelade med `tools/spela.py` sedan de gjordes om, av någon som följer Sixtens råd och inte vet vad som kommer. En gång som de var, sedan omställda och spelade igen, 7 och 9 en gång till med de slutliga siffrorna.

| Uppdrag | Försök | Tid | Kvar | Förlorade | |
|---|---|---|---|---|---|
| 7 Hallonsnåret | 1, före | 19 av 40 min | minst 11 | omkring 11 | vunnet |
| 7 | 2, omställt | 20 | 10 | 13 | vunnet; fjärde vågen kom medan den tredje pågick |
| 7 | 3, slutligt | 17 | 18 | 12 | vunnet |
| 9 Kaffebrist | 1, före | 33 av 50 min | 44 | 43 | vunnet efter en katastrof: hela armén slagen vid pallen minut 12, och flera hus tagna av grannen |
| 9 | 2, omställt | 22 | 23 | 9 | vunnet |
| 9 | 3, slutligt | 22 | 20 | 18 | vunnet, fast tio räfsor blev kvar hemma utan surrogat |
| 10 Total mobilisering | 1, före | 34 min | 24 | 70 | boden togs i första anfallet, togs tillbaka och togs igen; svält på slutet |
| 10 | 2, omställt | 33 | 45 | 33 | vunnet; 28 av de förlorade var gäss och höns |

Antalet i 7, första gången, är uppskattat ur arméfliken; de andra är det som `spela.py` nu skriver efter varje steg. Djuren räknas i båda kolumnerna.

Nybörjarplanen (`_ny`), i snitt, före (8 frön) och nu (32 frön). Planen är också ändrad, så att den följer de nya råden:

| Uppdrag | Kvar, förlorade före | Kvar, förlorade nu | Mer än hälften kvar nu |
|---|---|---|---|
| 7 | 15 och 9 | 18 och 1 | 32 av 32 |
| 9 | 17 och 46 | 20 och 16 | 26 av 32 |
| 10 | 28 och 40 | 32 och 19 | 27 av 32 |

## Rättat

| Vad som skavde | Vad som gäller nu |
|---|---|
| Uppdrag 7: de tre räfsorna stod för sig själva på väg mot snåret, långt från Logen där de andra samlas. Den fjärde vågen kom två minuter efter den tredje | De börjar vid Logen. Vågorna är 5, 5, 5 och 7 man, minut 0, 9, 14 och 17 |
| Uppdrag 9: rådet att gå mot pallen kom minut 11 med elva rustade. Den som lydde mötte nitton man och nästa våg på vägen, och förlorade allt | Vågorna kommer minut 8, 13 och 17, och rådet att anfalla först när den tredje är borta. Vakten är femton man i stället för nitton |
| Uppdrag 9: gardet gick inte att rusta. Smedjan gjorde järn hela tiden, och högafflarna kom en i taget | Utrustning till fyra ur gardet ligger i boden, och Sixten ber om en smedja till |
| Uppdrag 10: rådet att ta boden kom före den tredje vågen, som då kom till en tom gård. Kaffet, veden och brödet tog slut runt minut 21 | Vågorna kommer minut 12, 17 och 25, och rådet kommer efter den tredje. Mer kaffe, ved och bröd från början. Vakten är femton man och en vedtrave |
| Ingen sade att smedjan och snickarboden kan turas om, eller hur | Tre råd om det, med huset och knappen inringade. Rådet är följt vid klicket (`turas_om` i råden) |
| Ingen sade var armén ska stå i uppdrag 9, att det behövs två kaffedrängar, en bod till sängarna eller kaffe mot ved i 10 | Råd om det |
| "Slut på kaffe, och ingen handlare som köper mer. Ställ en handlare i kön", i uppdraget där Lanthandeln är stängd | Sägs inte då |
| "Rast. Alla har fått kaffe", när det var surrogat. Inget sade vad surrogatet kostade | "Alla har druckit", och berättaren säger att humöret sjunker lite |
| "Där gick 2 hem", "1 sekunder kvar" | Små tal skrivs med bokstäver, och en sekund är en |

## Texterna

Alla tio uppdragen och epilogen är lästa i ett svep. Tonen håller, datumen stämmer med 1958 års almanacka. Ändrat: dagboken efter 7 nämner gärdsgården och bron, texten före 9 nämner hönsen, texten före 10 nämner katapulten och gässen och säger hur boden är vaktad (förut "av allt vad Holger har", fast tre anfall väntade), prosten heter prosten också i 10, kuvertet nämns en gång i stället för två, och målet i 2 är fyra koppar kaffe.

## De nya reglerna i spelet

- **Marschen i takt** syns när grupperna börjar på samma ställe. Men varje grupp hittar sin egen väg: på väg mot pallen gick halva armén över gården och halva på landsvägen, och de kom fram var för sig. Se Kvar.
- **Surrogatet** förstår man nu: drängens rad säger hur många koppar surrogat han har, och berättaren vad det kostar.
- **Katapulten** rullar ut laddad, och med två av dem i linjen kostade kavalleriet i andra vågen en enda man. I anfallet är tio vedträn slut på under en minut, och då går den hem hela vägen.
- **"Väntar tills fler behövs"** står i Uppfinnarverkstan när två katapulter är klara, och det räcker.

## Kvar

- **Samma order, olika vägar.** Grupper som skickas tillsammans kan gå på var sin sida om ett hinder. En gemensam väg för marschen hör till `sim/Military`.
- **Samma mål som egna grupper** på samma plats: gässen ställer sig ytterst och ensamma, och slåss först.
- **Två datorer mot varandra**, traktorn utan bensin i fält och Hallonbacken: som efter tredje omgången.
