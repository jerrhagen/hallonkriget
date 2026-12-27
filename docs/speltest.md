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

# Femte omgången, 24 december 2026

Hela spelet som det blev när balansen, måltiderna, klockan, kullarna, ljuset, det klickbara folket och bygget landade på en gång. Spelat klick för klick med `tools/spela.py` av någon som bara ser skärmen: följer rådgivaren, slår i Gårdsboken, bestämmer själv, och tittar i koden först när hen har skrivit upp att hen har fastnat. Dagboken, med allt i den ordning det hände, är `docs/granskning/speltest-5.md`, och bilderna är `docs/granskning/bilder/s5-*.jpg`.

| Vad | Som | Slut | Tid | Regler | Commit |
|---|---|---|---|---|---|
| Uppdrag 1, 2 och 3 i följd | Torpet | vunna | 8:52, 13:30, 7:36 | 25 | `ee42cfe` och de första rättningarna |
| Uppdrag 7 Hallonsnåret | Torpet | vunnet | 19:12 | 25 | samma |
| Uppdrag 9 Kaffebrist | Torpet | vunnet | 25:50 | 25 | `94233d0` |
| Uppdrag 10 Total mobilisering | Torpet | vunnet | 36:01 | 25 | `94233d0` |
| Grannarna, normal, med hallonsnåret | Torpet | förlorad vid snåret | 48:50 | 25 | `61be484`, från 20:47 med `8e6ba15` |
| Myrbäcken, normal, med hallonsnåret | Storgården | förlorad vid snåret | 47:17 | 25 | omkring `ac39a8b` |
| Grannarna, snabbstart, svår | Torpet | vunnen vid snåret | 24:42 | 25 | `d755f27` |
| Slätten, snabbstart, normal | Storgården | förlorad vid snåret | 19:27 | 26 | `c88e178` |
| Slätten, snabbstart, normal, från 24:15 i natt och regn | Torpet | vunnen vid snåret | 40:10 | 26 | `c88e178` och egna rättningar i vyn |
| Hallonbacken, fyra datorer (tittat på) | – | avbruten | 2 h 17 min | 26 | `c88e178` |

Rättningarna gjordes efter hand, så uppdragen är spelade före de flesta av dem och snabbstarterna efter nästan alla. Rosa, Ångpiskan, Höskrindan och Cykelkåren kom med version 26, så dem har bara matcherna på Slätten.

## Det viktigaste, efter hur mycket det stör

1. **Den som följer alla råd är tio minuter sen till snåret och förlorar.** På normal står grannens åtta man i hallonen strax efter 31:20 på båda kartorna. Min första räfsa kom vid 28:00, och vid 31 minuter hade jag högst fem man. Sedan går grannens klocka, fast han inte har en enda burk sylt. *Rättat i regelversion 28 (`docs/beslut.md`).*
2. **Folket lämnar snåret av sig självt.** Mätta grupper jagar en ensam fiende ända hem till hans gård, hungriga går hem och äter, och klockan stannar. På Myrbäcken vann jag matchens största slag på 45:40, tio man gick hem till bordet, och jag förlorade på 47:17. *Rättat i regelversion 28 (`docs/beslut.md`).*
3. **Ordern hamnade på fel ställe.** Ett klick på gruppens rad flyttade kameran till gruppen, så högerklicket "i snåret" blev en mosse. Och rådet sade "högerklicka mitt i ringen", men ringen finns bara på minikartan, där högerklick inte gjorde något. *Rättat.*
4. **Rådgivaren sade emot det man såg:** fyra man mot åtta, anfall mot grannens bod med två man kvar, "de står nästan på trappan" om ett slag på andra sidan kartan, "om fyra minuter är det avgjort" när grannen hade noll burkar. *Rättat.*
5. **Varningen för ett anfall syntes i tre sekunder** innan något om utrustning skrevs över den, och den räknade en grupp och inte anfallet: fem man blev över tjugo. *Rättat.*
6. **Lanthandeln köper kaffe tills all ved är slut**, och bara en sak i taget. 23 koppar i förrådet och ett kök utan ved, eller verktyg som fattas för att man glömde byta tillbaka. Tre gånger på Myrbäcken. *Rättat i regelversion 28 (`docs/beslut.md`).*
7. **Låset på en vara gäller bara husen som redan står.** I uppdrag 7 åt det nya kafferepet upp tio burkar spärrad sylt medan jag tittade på muren. *Rättat i regelversion 28 (`docs/beslut.md`).*
8. **Brädorna är noll i fem minuter och ingen säger varför.** På Grannarna minut 20 låg tio stockar färdiga hos skogshuggarna i tre minuter medan sågen stod tom: alla åtta bärarna gick med var sin fisk eller sitt vedträ. Detsamma på Myrbäcken minut 14:30 till 17:00. Husen säger sitt när man klickar på dem, men ingen sade vilket man skulle klicka på. *Rättat.* (Här stod först att allt timmer blev ved. Det var en gissning, och den var fel: jag spelade upp reprisen och tittade.)
9. **Kaffepysslingen hamnar sist i logens kö**, bakom räfsorna man redan har beställt, och går inte att flytta fram. Kafferasten kommer ändå. *Rättat i regelversion 28 (`docs/beslut.md`).*
10. **Pratbubblan ligger över det den talar om** när huset som är inringat står nere till höger (`s5-bubblan_over_logen.jpg`). *Rättat.*

## Frågorna

- **Förstår en ny spelare vad hen ska göra de första tio minuterna?** Ja. Ett råd i taget, i rätt ordning, och det de talar om är inringat. Det enda stoppet var i uppdrag 7, där sylten som skulle spärras inte gick att klicka på (rättat). I de vanliga matcherna är problemet i stället 5:00 till 9:00: allt är beställt och det finns inget att göra än att vänta på brädor.
- **Märks det att maten tar tid och att folk köar?** Ja. De sitter vid bordet och väntar på sin tur, och soldater som "en del äter" syns i arméfliken. Det märks mest när det kostar: åtta man vid bordet med 38 sekunder kvar i snåret.
- **Går det att bygga i en backe utan att undra?** Ja, när raden "Marken är ojämn" slutade vara röd. Jag byggde på tre lutningar på Myrbäcken utan att tänka på det. Stup och berg märkte jag nästan inte, för de ligger längs kanterna. På långt håll ser en solbelyst backe ut som en gul fläck, och ängen är svår att hitta i skuggan av ett moln: fel plats för kafferepet tre gånger.
- **Hjälper det att klicka på folk?** Mycket. På Grannarna väntade rosteriet på säd som låg fyra rutor bort. Tre klick på bärare visade att alla var upptagna med annat. Då är det för få bärare och inte ett fel i spelet. Namnen gör dem till personer på köpet.
- **Ser man anfallet komma?** Ja i uppdrag 9, som är förebilden: "Fyra man går mot Rosteriet. De är där om en minut", med huset inringat. I de andra först efter rättningen av punkt 5.
- **Känns slutet rätt?** Ja. Kameran går till platsen, en rad på skrivmaskin, sedan muren med kopparna. Dagboken minns rätt slag. Förlusten på Grannarna kändes rättvis, för jag hade sett den komma i fem minuter. Den på Myrbäcken gjorde det inte (punkt 2).

## Tre frågor till

**Går det att spela på natten och i regn?** Ja. På Slätten låste jag klockan till midnatt och regnet till det värsta (`--timme=0 --regn=1`) efter 24 minuter och spelade sexton minuter till vinst så. Folket är det ljusaste i bilden, dörrarna har lyktor, ringarna under grupperna syns, och jag räknade till elva av grannens i snåret innan jag anföll. Elva var det. Ingenting jag missade berodde på mörkret. `tools/lasbarhet.py` kördes inte, det här är bara ett par ögon.

**Går det att förstå de nya enheterna?** Ja, utan att fråga någon. Kortet i Logen säger vad de är till för och i rött vad som fattas, och B på raden slår upp vägen dit: Höskrindan, hästen, Ladugården, tre klick. Första cykeln stod klar vid 11:40, Rosa vid 10:00 och Ångpiskan vid 12:50. Tre saker störde:

- **De som tar två rekryter kommer aldrig ut om det finns räfsor i samma kö.** Rekryterna kommer en i taget, och räfsan bakom tar var och en. Brunte väntade i tio minuter med häst, skrinda och elva man på gården. Tog jag bort räfsorna ur kön kom han ut så fort två var inne. Kortet i Logen säger det nu. *Logen sparar dem sedan regelversion 28.*
- **Höskrindan kommer ut utan ett enda skott** om gården inte plockar kart. Raden säger varför, men först när den redan står där.
- **"Alla på en gång" är inte samtidigt framme.** Cyklarna tog landsvägen och var två mot ett dussin långt före räfsorna.

Och Rosa stannar vid höet, vems det än är. Det är hela hon, och det stod på kortet.

**Klarar det fyra gårdar i två timmar?** Ja. Hallonbacken med fyra datorer gick i 2 timmar och 17 minuter utan krasch, och minnet stod still på omkring 1 575 MB från minut 80. Hacken mätte jag med `tools/matspelet.py`, i millisekunder per bildruta (hela bilden ihop, det 99 av 100 klarar, den värsta):

| | Vanlig bild | 99 av 100 under | Den värsta |
|---|---|---|---|
| Ny match, zoom 0,7 | 3,6 | 10,1 | 12,1 |
| Efter två timmar, nära (1,7) | 5,9 | 14,1 | 85,0 |
| Efter två timmar, långt håll (0,2) | 6,8 | 16,6 | 19,5 |

Den enda långa bildrutan är skräpsamlaren, var trettioandra sekund. Den kommer av datorn det mättes på och inte av spelet: .NET låter skräpet växa efter hur stort processorns cacheminne är, och servern har 260 MB. Med samma gräns som en bärbar dator har (8 MB, `DOTNET_GCgen0size=0x800000`) är den värsta 21,2. Inget är ändrat för det.

## Det roligaste

- **Snabbstarten mot svår**, från 46 sekunder kvar till vinst. En lång rad räfsor kommer söderifrån, nio nya krattor står hemma och vägrar gå ("Inget kaffe kom. Står still en stund."), och snåret byter händer två gånger. Det är den match man ska visa en kompis först (`s5-fyrtiosex_sekunder.jpg`, `s5-inget_kaffe_kom.jpg`, `s5-vinst_svar.jpg`).
- **Mjölkpallen i uppdrag 9.** 33 man, hönsen springer hem åt alla håll, och en höna har somnat på vägen (`s5-mjolkpallen_tagen.jpg`).
- **Katten på bordet**: "Kurt Jonsson, slåtterkarl. Väntar. Det sitter en katt på bordet." Major: "Detta är ett nytt lågvattenmärke." (`s5-katt_pa_bordet.jpg`)
- **"Det är så ägande uppstår."** Sixtens dagbok om hallonen (`s5-dagboken_vinst.jpg`).
- Älgen som gick genom slaget, planet med FEL HATT, mejeribilen som inte saktar in (`s5-mjolkbilen_i_slaget.jpg`), kyrktiden, och epilogen.
- **Klockan på Slätten** gick fram och tillbaka fem gånger på en kvart: 4:14, 5:31, 2:47, 3:18, 0:22. Rosa och Ångpiskan stod ensamma kvar när alla andra hade gått hem.
- Bruntes hatt, cyklarna som ligger kvar i buskarna när de som åkte dem har gått hem, och Majors "Allt enligt plan, fast ingen har visat mig planen."

## Rättat

| Vad som skavde | Vad som gäller nu |
|---|---|
| Ett klick på gruppens rad i arméfliken flyttade kameran, och nästa högerklick skickade gruppen till fel plats | Första klicket väljer och kartan står kvar. Den valda gruppen har en ring på minikartan. Ett klick till visar den, och rutan säger det |
| Högerklick på minikartan gjorde ingenting | Samma order som på kartan. Handboken säger det också |
| Med stigverktyget i handen ritade ett klick på minikartan en stig tvärs över gården. Kofoten hade rivit | Ett klick på minikartan flyttar bara kartan |
| "Nu ställer vi fyra man i hallonsnåret" när åtta redan stod där | Ett eget råd när grannen håller snåret: räkna dem, fyra räcker inte (`snaret_hos_grannen` i råden) |
| "Den som inte har något förråd kvar har förlorat. Anfallsmål: grannens bod" med två man kvar | Rådet väntar tills tolv står under vapen på en gång (`under_vapen`), inte tills tolv har rustats någon gång |
| "Om fyra minuter är det avgjort", när grannen inte hade kokat något | En egen varning som räknar burkarna som fattas |
| "Vi står i hallonen och de gör det inte", när alla hade gått hem och klockan stod | Raden följer vems klocka som går. Står den säger han det, och vad man ska göra |
| "De står nästan på trappan" och "Det var deras gård och de var hemma" om slag vid snåret | Slag mellan gårdarna har egna rader, och ingen rad påstår att fienden står kvar när han inte gör det |
| Varningen för ett anfall skrevs över efter tre sekunder, och räknade en grupp av flera | Den får stå, och räknar alla som går åt samma håll |
| "På väg hit" om fiender på väg till snåret | "På väg till snåret" |
| Tolv valda grupper ställde sig i en rad som var trettio rutor lång | Flera led när raden blir för bred, skyttar och kaffe bakom (`Lineup`) |
| "Utbilda tre bärare" och "ingen handlare finns" innan Lillstugan står | Sägs först när skolan är byggd |
| Uppdrag 7: "klicka två gånger på sylten så är den spärrad", men sylten gick inte att klicka på | Den går att spärra innan den finns |
| Logen: "0 rekryter väntar" med femton som vilade hemma | "0 inne, 14 vilar hemma" |
| "Slut på skott. Hämtar i logen" i tjugo minuter, när logen inte hade något | "Saknas i logen: kart" |
| "Marken är ojämn" i rött, som ett nej | I vanlig färg: "Det går bra. Hantlangarna jämnar marken först." |
| Skift gav fem i Logen men en i Lillstugan | Fem i båda |
| Gårdsboken kallade Torpets soldater Räfsbrigaden, och B över en vara slog upp huset | Gårdens egna namn, och varan man pekar på |
| Ett långt gruppnamn gick in under matskålen | Det krymper |
| "Bärplockaren har gått ut" innan någon var utbildad, "Folket har gått till kafferepet" när ingen satt där, "arton återstår" av tjugo pannkakor när tre var klara, "när kvällen kommer" i ett uppdrag som tar slut nästa morgon | Raderna säger det som är sant |
| Rådet om brunn, kvarn och bagarstuga stod framme i åtta sekunder | Tolv, minst |
| I gryningen såg sjön ut som ett betonggolv (`s5-dimma_som_betong.jpg`) | Dimman är tunnare över öppet vatten |
| Brädorna är noll och ingen säger varför | Har ett bygge väntat länge på en vara följer rådgivaren kedjan bakåt, högst två led, säger vilket hus det hänger på och varför, och ringar in det: spärrat, slut i marken, delas med ett annat hus, hinner inte, eller ligger färdigt och ingen hämtar (`sim/Advice/Shortage.cs`, `s5-varningen_i_kedjan.jpg`) |
| Pratbubblan låg över det den talar om | Den ställer sig ovanför, bredvid, högre upp eller längre åt vänster, där det inringade är fritt. Ringarna från rådet och varningen räknas båda |
| Två rutor på en gång när man pekade på en knapp i Lillstugan och byggfliken, den ena över ikonerna | En ruta. Namnet och kostnaden står i den |
| Ett hus gick att ställa på en utstakad stig utan ett ord. I uppdrag 1 skar bagarstugan av vägen till kvarnen | "Det går bra, men stigen som ska trampas här bryts." Och: "stigen under huset försvinner", när den redan är trampad |
| Ängen nekade ett hus fyra matcher i rad, för kanten syns bara när man håller i Ängen | Kanten ritas också när man håller i ett annat hus |
| Uppdrag 3: "0 av 3" i fem minuter medan stenbackarna röjs | Målet räknar turerna: "36 turer kvar". Rutan säger hur många rutor som är röjda |
| Uppdrag 10: kaffet tog slut på söndagen, och ingen hade sagt något på lördagen. Varningen kommer vid två koppar, och uppdraget börjar med 38 | Ett råd på lördagen: i morgon är lanthandeln stängd |
| Samma annons om kyrkklockan i två tidningar i rad | Annonserna om hur det gick turas om från nummer till nummer |
| Efter en förlust i snåret stod det "Spela igen", men inget om vad som avgjorde | Sixten eller Major säger en sak på slutets bild, ur det som hände: ingen soldat när de kom, färre, aldrig där, ingen sylt, eller att vi vann det sista slaget och gick därifrån |
| "Vill du ta något av grannen är det nu" i uppdrag 5 och 7, där han inte har ett enda hus | Raderna sägs bara när han har hus på kartan. Annars: ät, och tillbaka till platsen |
| F9 gjorde ingenting på slutets bild, där man helst vill tillbaka till snabbsparet | Den laddar |
| Logen sade inte varför höskrindan aldrig kom | "Den tar två rekryter på en gång. Krattkompaniet i samma kö tar dem en och en." |
| Mata skickade hem tolv man ur snåret | Kortet säger om kaffepysslingen kommer till dem eller om de går hem |
| "16 vilar hemma" utan att säga hur länge | "Den första är tillbaka om 39 s." |
| "Posta fyra man i hallonsnåret" medan tjugo av grannens stod där | Rådet är tyst när någon annan är i snåret |

## Kvar

- **Råttfällan ser ut som ett knäckebröd** längst ner i arméfliken. Jag klickade på den och trodde att det var mat.
- **Höskrindan utan kart:** rådgivaren kunde säga det när den beställs, inte när den står still i snåret.
- **Cyklarna kommer fram före alla andra** när man skickar allt på en gång. Rutan på cyklisterna kunde säga det.

## Det som kräver en regeländring

Allt det här är ändrat i regelversion 28, ungefär som förslagen säger. Det som skiljer: vägen till bordet är fortfarande trettio rutor, men högst hälften går åt gången, och logens kö går runt i stället för strikt i ordning. Mätningarna och skälen står i `docs/beslut.md`, Den sista balansen.

| Vad jag såg | Förslag |
|---|---|
| Grannens klocka går från 31:20 med noll burkar sylt, och den nya spelaren kan inte göra något åt det på tio minuter (Grannarna och Myrbäcken, normal) | Klockan börjar för en gård när den har kokat sin första burk. Alternativt: på normal kommer den första truppen till snåret med fyra man, eller efter minut 36. Mät med `dator 1000 normal` och nybörjarplanen |
| En grupp som står still i snåret går upp till trettio rutor hem för att äta (`SoldierTableReach` gånger två när den är ledig) | En grupp vid snåret räknas som i fält: femton rutor, och högst hälften av gruppen åt gången |
| Två man jagade en räfsa från snåret till grannens lillstuga | En grupp som står still släpper den som är mer än ungefär åtta rutor från platsen den fick, och går tillbaka |
| Låset på en vara är per hus. Nya hus är olåsta | Ett nytt hus ärver låset när alla andra hus på gården som tar varan har det |
| Lanthandeln köper kaffe för all ved | Den stannar när förrådet har tillräckligt, som smedjan gör med `gear_enough`, eller lämnar några vedträn. Och "turas om", som i smedjan, mellan kaffe och verktyg |
| Logens kö går strikt i ordning, så kaffepysslingen väntar bakom sex räfsor som saknar rekryter | Klick på en plats i kön flyttar den först, eller så går den som redan har allt förbi |
| En enhet som tar två rekryter får aldrig två, för räfsorna bakom i kön tar dem en och en (Slätten, höskrindan i tio minuter) | Logen sparar rekryterna åt den som står först och bara saknar folk, som datorns loge redan gör (`FillOrders` i `sim/Military/GameState.Orders.cs`, `Arm` i `GameState.Computer.cs`). Då kan raden om det i kortet tas bort |
| "Turas om" i smedjan gjorde tio syfingerborgar till av det sista järnet (uppdrag 9) | Hoppa över det som ingen i logens kö väntar på |

## Inte spelat

- Uppdrag 4, 5, 6 och 8, och uppdragen med rättningarna på plats. De är provade av testerna, inte av mig.
- Flera spelare, lag, lobby och repriser.
- Skogstjärnen, svårighet lätt, och svår utan snabbstart. Hallonbacken har jag bara tittat på.
- En hel vanlig match till vinst, eller en match som avgörs vid grannens bod.
- Slätten från början: båda matcherna där var snabbstarter.
- Rättningarna i slutet av listan med regler nyare än version 26. Varningen om kedjan och rutorna är provade på skärmen, resten av testerna.
- Ljudet: spelet är tyst när det körs så här.
- Ingen människa har spelat. Jag läser fortare än en ny spelare och är aldrig otålig, men jag ser sämre och klickar i mörkret mellan bilderna.

# Sjätte omgången, 25 december 2026

Femte omgången slutade med att den som följer rådgivaren förlorar på normal. Sedan dess har balansen gjorts om (regelversion 28), och en dag av ändringar i bild och ljud har kommit in. Den här gången är frågan: vinner man nu, och är det roligt på vägen dit? Spelat som förut, klick för klick med `tools/spela.py` och med bilder jag själv tittar på. Dagboken är `docs/granskning/speltest-6.md` och bilderna `docs/granskning/bilder/s6-*.jpg`.

| Vad | Som | Slut | Tid |
|---|---|---|---|
| Grannarna, normal | Torpet | **vunnen** vid snåret | 48:20 |
| Myrbäcken, normal | Torpet | **vunnen** vid snåret | 46:45 |
| Skogstjärnen, normal | Torpet | förlorad vid snåret | 56:29 |
| Skogstjärnen, lätt | Storgården | förlorad vid snåret | 69:28 |
| Skogstjärnen, lätt, samma gård en gång till med rättningarna | Storgården | **vunnen** vid snåret | 44:01 |
| Uppdrag 4, 5, 6 och 8 | Torpet | vunna på första försöket | 6:38, 15:00, 14:12, 26:42 |
| Uppdrag 7 och 10, spelplanen spelade och jag läste | Torpet | vunna | 17 och 34 min |
| Hallonbacken, två mot två mot datorn, normal, snabbstart | Torpet | förlorad, ute 28:27 | omkring 40 min |
| Grannarna, lätt, snabbstart: Rosa och Ångpiskan | Torpet | avbruten | 18 min |
| Slätten, lätt, snabbstart: Höskrindan och Cykelkåren | Storgården | avbruten | 29 min |
| Nio matcher förlorade med flit, för skälen på slutets bild | båda | förlorade | 22 till 79 min |

Allt är spelat på regelversion 28. Rättningarna gjordes efter hand: de tre första matcherna är spelade före de flesta av dem, uppdragen, två mot två och den sista matchen efter.

## Vinner nybörjaren?

**Ja, två av tre på normal.** Den första räfsan kommer mellan 23:30 och 27:50 (28:00 förra gången), snåret är tomt när man kommer dit eller hålls av åtta som ännu inte har kokat något, och klockan går bara för den som har sylt. Alla fem matcherna avgjordes mellan minut 44 och 69, och i de tre jag vann stod min klocka på under två minuter när det sista slaget började. På Grannarna hade jag två sekunder kvar, förlorade snåret och tog tillbaka det (`s6-tva_sekunder.jpg`).

**Jag förstod varje gång varför.** Berättaren säger när klockan börjar gå, för vem, och räknar ner. Båda förlusterna på Skogstjärnen var mina egna fel, men det ena hade spelet hjälpt till med:

- **Högerklick på en granne som står i ringen blev ett anfall**, och min grupp sprang efter honom hela vägen hem till hans gård. Två gånger i samma match, på lätt. Rådet säger "högerklicka mitt i ringen", och mitt i ringen står grannen. *Rättat:* i snåret betyder högerklicket att gå dit och stanna, och knappen Anfall jagar.
- **En kaffepyssling räcker till tio man**, och det fick jag veta när tjugofyra redan hade blivit utan. Humöret går från 82 till 37 procent på två minuter, och då räcker det inte att vara lika många. Samma sak i match 1, 6 och 7. *Rättat:* rådgivaren ber om en till när man är fler än tio.

Med de två rättningarna vann jag Skogstjärnen på lätt med samma gård, 25 minuter fortare.

Det var fem matcher. En låtsad nybörjare som gör som rådgivaren säger har spelat 1 400 med de nya råden, på normal: 52,5 procent vunna på Grannarna (400 matcher) och 35,6 på Skogstjärnen (1 000). Före rättningarna var det 46,8 och 35,8, så råden har inte ändrat hur ofta den låtsade nybörjaren vinner mer än att det kan vara tur. Skogstjärnen ligger alltså just över målet en tredjedel, men **olika för lägren: Torpet vinner 45,8 procent där och Storgården 25,4**.

## Är det roligt vid minut 20?

Nästan. **Minut 5 till 12 och minut 19 till 22 väntar man på brädor.** Fem till sju hus är utstakade, förrådet står på noll och det finns ingenting att göra utom att titta. Det är det finaste på hela dagen att titta på (första natten kommer 6:25), men det är inte att spela. Från första räfsan, omkring minut 24, finns det alltid något att göra, och från minut 32 är det spännande på riktigt. Den som själv kommer på att bygga en sågbod till vid minut 17 slipper den andra väntan: det gjorde jag i match 1 och 3, och ingen sade det. Nu säger rådgivaren det (se Rättat). I match 1 hade rådet kommit 16:19, knappt en minut innan jag kom på det själv. De första sju minuternas väntan är kvar: då finns ingen Lillstuga som kan utbilda en sågare till.

## Femte omgången, punkt för punkt

| Femte omgången | Nu |
|---|---|
| 1. Den som följer råden är tio minuter sen och förlorar | **Löst.** Två av tre på normal |
| 2. Folket lämnar snåret av sig självt | **Löst.** Grupperna står kvar, och högst hälften går och äter. Mitt eget högerklick kunde fortfarande skicka iväg dem; rättat nu |
| 3. Ordern hamnar på fel ställe | **Löst** |
| 4. Rådgivaren säger emot det man ser | **Nästan.** Ett nytt i uppdrag 6: "beställ" när rekryterna redan var tingade. Rättat |
| 5. Varningen för ett anfall syns i tre sekunder och räknar fel | **Löst.** "Nitton man och tio höns är på väg hit. De är framme strax." Det var nitton och tio |
| 6. Lanthandeln köper kaffe tills all ved är slut | **Löst.** "Sparar ved åt de andra" står under namnet |
| 7. Låset gäller bara husen som redan står | Inte provat av mig den här gången |
| 8. Brädorna är noll och ingen säger varför | **Löst.** Man får veta vilket hus det hänger på, och efter speltestet också att det behövs en sågbod till |
| 9. Kaffepysslingen hamnar sist i kön | **Löst.** Kom ut före räfsorna varje gång |
| 10. Bubblan ligger över det den talar om | **Löst** |
| Kvar: råttfällan ser ut som ett knäckebröd | Kvar |
| Kvar: skrindan kommer ut utan kart | Rättat: det står i rött i Logen innan man beställer |
| Kvar: cyklarna kommer fram före alla andra | Kvar |

## De nya enheterna

Alla fyra går att beställa utan att fråga någon, och kortet säger vad som fattas. Rosa och Ångpiskan är värda sitt: de stod kvar i en halv minut mot fyra man var när krattorna hade gått hem. Cyklisterna hoppar av, ställer cyklarna i gräset och slåss till fots, och det förstår man direkt. Höskrindan såg jag knappt slåss: den är långsammast och kom fram när resten gick hem.

**Vad händer när de ger upp?** Logen säger det tydligt: "1 inne, 8 vilar hemma", maskinen står kvar (1/1) och kon är borta (0/1 i rött). På kartan ser en Ångpiskan som gått hem ut som vilken som helst. Jag tycker att det räcker.

## Det nya i bild och ljud, i en vanlig match

Jag ser bilder och läser listan över det som spelades (`--ljudlista`). **Jag hör ingenting**, så det som står om ljud är vad som spelades och när.

- **Husen på stenfot** (Myrbäcken): jag tänkte på det först när jag letade. Bästa betyget.
- **Åtta håll, dörrar och fönster, vattnet, natten:** inget stör och inget skymmer. Natten är spelets finaste stund, och folket syns som lyktor (`s6-natt_vid_snaret.jpg`).
- **Regnbågen** kom i tre av de fem vanliga matcherna, och den ligger bakom allt man behöver se (`s6-regnbagen.jpg`). Behåll den. En gång stod den över snåret mitt i nederlaget, och det var roligt.
- **Regnet** med pölar på stigarna är tydligt utan att dölja någon (`s6-regnet.jpg`). Åskan hördes tre gånger i den sista matchen, och ingenting annat försvann för den. Lagom.
- **Röken** är fin i stiltje. När det blåser blir den på långt håll en rad vita bollar efter skorstenen. Den skulle må bra av att vara tunnare och glesare där.
- **Rösterna** är få: arton på 44 minuter, tolv när jag valde någon och sex muttranden.
- **Musiken** spelar rätt sak vid rätt tillfälle i alla fem listorna: marschen när de första soldaterna rycker in, stridslåten när ett slag börjar och gårdens låtar när det är över, nattens dräkter bara på natten. Ingen av gårdens låtar kom i samma dräkt två gånger på en match, utom nattvalsen.
- **Gräset** hade neongula fläckar med skarp kant i morgon- och kvällssolen, som en utritad åker. *Dämpat.* Det är fortfarande lite gulgrönt i solfläckarna.
- **Bladen som vänds** i menyn tar en halv sekund. Det är lagom: man ser det och hinner inte vänta på det.
- **Hjulspåren** är fina på vägen, men i gräset svänger de i räta vinklar när ett ekipage går runt något (`s6-hjulspar_med_horn.jpg`). Det ser ut som en utstakad tomt.
- **Stridens egna rörelser** (F39) kom in medan jag spelade och finns i match 6 och framåt. De syns på nära håll och stör inte på långt.

## Det roligaste

- **Två sekunder.** Klockan på Grannarna, och Algot som skickas ensam, skjuter sitt enda salt och går hem för att ladda.
- Kaffepigan som blir ensam kvar bland grannens folk efter ett förlorat slag och bjuder på kaffe. Berättaren skriver det som en stridsrapport.
- Kyrktid mitt i kriget: nio man med böjt huvud i hallonbuskarna medan klockan går. "Djuren har inte fått ordern."
- Major och Sixten som sitter i varsin ände av snåret på natten och tittar på varandra.
- "Vi har en kaffe kvar och det är lördag. Jag säger inget mer."
- "Grannens folk har ställt sig i hallonsnåret. De säger att de väntar på bussen."
- "Hallon tagna i förvar: 51. Bevismaterial."

## Rättat

| Vad som skavde | Vad som gäller nu |
|---|---|
| Stigen slutade en ruta från dörren, tredje omgången i rad, och inget sade det | Verktyget går de sista rutorna fram till dörren själv |
| Högerklick på en granne i snåret jagade honom hem | Gruppen går till platsen och håller den. Anfall jagar |
| Ingen sade att klockan vid snåret började gå | Berättaren säger det, för den det gäller |
| "Med lite sylt till" med tio burkar av tio | Raden vet om sylten är klar |
| Strider mitt i snåret hette "på grannens gård" om grannen hade en bärplockarstuga där | "Vid hallonsnåret" |
| Slutets kamera visade en tom äng | Den visar dem som står kvar i snåret |
| "Välj verktyg mot ved" till den som valt Turas om | Turas om räknas |
| "Inget kvar i närheten" om kart, som växer på plommonträd | "Behöver plommonträd inom 10 rutor" |
| "Skift ger fem" på Rosa, som man bara får ha en av | Borta |
| Kaffet räcker inte, och man får veta det efteråt | Rådgivaren ber om en kaffepyssling till när man är fler än tio, och säger att de ska med när folket går långt |
| "Klicka på Logen och beställ", med rekryter som redan är tingade | Tyst om dem som väntar på sin utrustning |
| En order under rasten såg ut att inte gå fram | "Rast. Väntar på kaffe. Går sedan." |
| Skrindan och slangbellan gick ut utan skott, och det stod först när de var i snåret | "Går ut utan ett enda skott. Saknas i logen: kart", i Logen, innan man beställer |
| "Vi vann. De gick hem till sitt …" tre strider i rad | Raderna går i tur och ordning |
| Sågboden gick för fullt med timret på hög, sju byggen väntade på brädor, och ingen sade vad som hjälper | "Bygg en till och utbilda en sågare", när det har varit så i drygt en minut och Lillstugan står |
| Efter en förlust stod det inte att folket kommer tillbaka | "Den som har sovit ut är rekryt igen och vill ha nya redskap" |
| "Du har pausat" låg över berättarens rad i en match mot andra | Den ligger under |
| Det gömda visades i matcher från menyn också med `--utan-gomt` (bara för filmer) | Gäller överallt |

## Kvar

- **Ett andra hus av samma slag kan stå tomt hela matchen** utan att rådgivaren säger det, när den enda med yrket står i det första. Det syns som ett rött tal under Folk. Jag provade att låta honom säga det, och nybörjaren vann mer sällan (se `docs/beslut.md`).
- **Lag** finns bara i Flera spelare, och Nytt spel säger inget om det. Den som vill spela två mot två mot datorn hittar det inte.
- Alla datorer heter **"Datorn"**, också lagkamraten.
- **Hjulspårens räta vinklar** och **röken på långt håll**, se ovan.
- Uppdrag 8: inget att göra mellan minut 19 och 26.
- "Grannen väntar bara på sylten. Det kokar." är inte alltid sant: hans kök kan laga pannkakor.
- Råttfällans bild, och cyklarna som kommer fram först, sedan förra gången.

## Det som kräver en regeländring

Allt det här är ändrat i regelversion 29. Vad det blev och vad mätningarna gav står i `docs/beslut.md`, Fem fel ur sjätte speltestet.

| Vad jag såg | Var |
|---|---|
| Hantlangaren tar det bygge som ligger närmast, inte det äldsta. Första skogshuggarkojan stod med alla brädor framme i över tre minuter medan vedboden och kafferepet byggdes, och hela gården väntade på timmer | `FindLaborerJob`. Skogstjärnen, frö 19580714 (Storgården) och frö 611 (Torpet), omkring 4:50 i båda |
| En grupp som har order att anfalla följer den som flyr hela vägen hem. Den låtsade nybörjaren på normal, 200 matcher: marsch till ringen 32 % på Skogstjärnen och 47,5 % på Grannarna, anfall på grannen i ringen 6,5 % och 13,5 % | `AttackGroup`. Gränssnittet undviker det nu i snåret, men inte på andra platser |
| Köket fylls med mjöl till pannkakor innan man har valt sylt, och bagaren blir utan | Skogstjärnen, frö 19580714, Storgården |
| På lätt kan grannen låta bli att gå till snåret hela matchen, fast han har tio burkar från minut 28, och sedan komma med hela armén minut 78 | Grannarna, lätt, snabbstart, frö 903 |

## Inte spelat

- Uppdrag 7 och 10 med egna händer. Raderna är lästa, men spelplanen spelade.
- Storgården på normal från början, svår från början, och en match som jag vinner vid grannens bod.
- Uppdrag 1, 2, 3 och 9 sedan femte omgången.
- Surfplattan (F42).
- Ljudet med öron.
- Ingen människa har spelat. Jag läser varje rad och är aldrig otålig.

# Sjunde omgången, 26 december 2026

Regelversion 29 ändrade fem saker som sjätte omgången bad om, och lätt blev omställd. Den här gången är det en karta, Skogstjärnen, med båda lägren på normal och lätt, och samma frön som förut. Dagboken är `docs/granskning/speltest-7.md` och bilderna `docs/granskning/bilder/s7-*.jpg`.

| Som | Mot | Slut | Tid | Hemgångna av våra | Sjätte omgången |
|---|---|---|---|---|---|
| Torpet | normal | **vunnen** vid snåret | 49:02 | 38 | förlorad 56:29 |
| Storgården | normal | förlorad, sista förrådet | 55:47 | 74 | inte spelad |
| Torpet | lätt | **vunnen** vid snåret | 40:36 | 17 | inte spelad |
| Storgården | lätt | **vunnen** vid snåret | 49:59 | 51 | förlorad 69:28, sedan vunnen 44:01 |

Torpet på lätt och Storgården på normal är inte spelade från början: de fortsätter från minut 8 och minut 20 i de två andra, med grannen omräknad.

## Frågorna

**Den första skogshuggarkojan är löst.** Den stod 1:16 i båda matcherna, mot 5:30 och omkring 5:00. En del av det är att jag ställde ut den först. Med exakt samma klick som i sjätte omgången blir den klar 4:10 i stället för 5:26, och 4:11 i stället för 5:36. Lillstugan kommer en knapp till en och en halv minut tidigare.

**Man väntar fortfarande på brädor minut 5 till 12 och 19 till 22.** Förrådet stod på noll varje gång jag tittade. Men det finns inte längre något enskilt hus som håller tillbaka gården. Sågen går 72 procent av tiden, och resten väntar den på timmer som ligger kvar vid kojan för att bärarna har annat. Jag räknade om samma matcher med en sågbod till, eller en koja till, från minut 4 eller 9: då blev Logen och Snickarboden en halv till fyra minuter *senare*, för huset kostar mer brädor än det hinner ge. Rådgivaren gör alltså rätt som är tyst om det. Två bärare till hjälper lite. Vill vi ha bort väntan är det något att *göra* under tiden som fattas, inte ett hus till.

**Normal är inte för lätt på Skogstjärnen.** Jag vann en och förlorade en, och den jag vann avgjordes med en minut kvar. Den låtsade nybörjaren vinner där 40 procent (600 matcher), mot omkring 70 på de andra kartorna. De har jag inte spelat om.

**Lätt är spännande nu, och det är på gränsen.** Grannen kommer till snåret. Som Storgården kom han med fem man minut 27, och sedan med hela styrkan fyra gånger de sista fjorton minuterna. Som Torpet kom han en enda gång, med 0:40 kvar och tjugo man, och jag hade två krattor kvar av tjugoen när klockan gick ut (`s7-latt_hela_armen.jpg`). Roligt för mig. Den som väljer lätt för att det ska vara lugnt blir förvånad.

**Mönstret är detsamma på normal och lätt: ingenting i nio till elva minuter, och sedan allt på en gång den sista halvminuten.** Det är det bästa ögonblicket i matchen, men tiden innan står arton man och äter gröt. På normal kom inte en enda granne på nio minuter, medan lätt skickade fem man efter tre. Se Det som kräver en regeländring.

## Det nya i bild och ljud

- **Arbetet vid husen** stör inte, och man märker det när man zoomar in. Ingenting ser fel ut på långt håll.
- **Bolmarna** stör inte. När det blåser hårt är de fortfarande små vita bollar på rad på långt håll, som jag klagade på förra gången, men raden är kort nu.
- **Rösterna och stridens ljud**: jag hör ingenting, så det här är mätt och inte lyssnat på. På en vanlig minut på gården kommer en röst eller två. I ett slag med sexton man kommer två träffar eller pareringar i sekunden, i över en minut. Stridslåten ligger för det mesta 13 decibel över dem, och bara de hårdaste slagen är lika starka. Det som kan störa är alltså att slagen drunknar i musiken, inte att de är för många. Aron får avgöra med öronen.
- Kökets mjöl, anfallet som släpper den som flyr, och Majors råd om kaffet fungerar som de ska i spelet.

## Rättat

| Vad som skavde | Vad som gäller nu |
|---|---|
| **I en repris satt raden om huset under musen fast uppe i vänstra hörnet, över minikartan**, och spelet skrev ett fel i varje bildruta | Raden följer musen (`s7-repris_fore_och_efter.jpg`). Slumpklickets rundtur låter musen vila över gården i en repris, och hittar felet i den gamla versionen |
| "Klicka på Logen och beställ" en gång till, med fem redan i kön, i tre matcher av fyra | Rådgivaren tiger om det som är beställt |
| "Anfallsmål: grannens bod. Samtliga på en gång", medan klockan gick för oss | Rådet väntar så länge klockan går för oss |
| "Grannen kommer med över tjugo man" lät som ett varsel. Jag skickade allt, och ingen kom | "Räkna med över tjugo man den dag grannen kommer" |
| "Klockan står" när grannen hade snåret utan sylt, medan min gick bakåt | "Hans klocka står. Vår går bakåt, i halv fart" |
| "Skicka in några och låt dem stanna", med åtta av våra i ringen och en av deras kvar | "Någon av dem är kvar innanför ringen" |
| "Det har tystnat vid hallonsnåret. Ingen gick hem" och "Oavgjort", två gånger om, medan grannen gick från hus till hus på min gård | Bärare som blir jagade efter ett slag är ingen ny strid |
| Slaget om Logen hette "vid bärplockarstugan" | Berättaren säger var det blossade upp igen |
| Efter en laddning stod det två gånger att spelet är pausat, den ena lappen på den andra | En gång |

## Kvar

- **Veden tog slut och ingen sade det** (Storgården, normal, minut 46). Bagaren och köket stod, folket hade inget bröd, och i förrådet låg 29 brädor. Rådgivaren följer en vara bakåt när ett bygge väntar, men inte när ett kök gör det. I två matcher stod rådet om en Grisstia kvar från minut 28 till slutet.
- Snickarboden är för liten när tjugo man har vilat ut på en gång och vill ha nya räfsor. Ingen säger det, sedan förra gången.
- Ett klick till på receptet som redan är valt släpper det, och då väntar huset på järn till något man inte bad om.
- Tar man bärare innan boden står äter de upp sängarna, och kvarnen står tom.

## Det som kräver en regeländring

| Vad jag såg | Förslag |
|---|---|
| Grannen rör inte snåret på nio till elva minuter medan min klocka går, och kommer sedan med hela armén när en halv minut är kvar | Låt honom känna på det en gång på halva vägen, med en handfull man, också på normal. `HoldThicket` i `sim/Ai/GameState.ComputerThicket.cs` |

Gjort samma dag i regelversion 30: se `docs/beslut.md`. På normal går nu en handfull dit när halva klockan har gått.

## Inte spelat

De andra kartorna på regelversion 29, svår, uppdragen, och surfplattan.

# Åttonde omgången, 26 december 2026

Regelversion 30 lät grannen störa klockan på halva vägen på normal. Den här gången är det tre matcher på normal, för att se om mitten blev en strid och om fem man är lagom. Dagboken är `docs/granskning/speltest-8.md` och bilderna `docs/granskning/bilder/s8-*.jpg`.

| Som | Karta | Slut | Tid | Hemgångna av våra |
|---|---|---|---|---|
| Torpet | Grannarna | **vunnen** vid snåret | 45:55 | 15 |
| Storgården | Slätten | **vunnen** vid snåret | 44:28 | 16 |
| Storgården | Skogstjärnen | avbruten 54:41, på väg att förloras | | 59 |

Den tredje bröts av att maskinen jag spelade på startades om. Jag hade tre räfsor kvar, 24 man som vilade hemma och fienden på gården.

## Frågorna

**Mitten är en händelse nu, i alla tre.** I sjunde omgången var det nio tysta minuter. Nu kommer berättaren med "Fem minuter till vid snåret. Grannen har hörts harkla sig", och strax därefter står klockan.

| | Klockan stannade på | Stod still | Hem av våra | Hem av deras |
|---|---|---|---|---|
| Grannarna | 4:36 | 25 s | 0 | 9 |
| Slätten | 4:40 | 20 s | 0 | 6 |
| Skogstjärnen | 4:46 | 65 s | 5 | 8 |

**Fem är lagom, och man måste inte svara om ringen är full.** Med sjutton man på plats är det över på tjugo sekunder, och grupperna går tillbaka till sina platser av sig själva. Det som gör det spännande är att folket äter: står tolv av sjutton hemma vid bordet är det en annan sak. På Slätten kom nio krattor just då, två minuter före halva vägen. Det är grannens vanliga regel, och den passar bra ihop med den nya.

**På Skogstjärnen blev det en riktig strid, och den vände matchen.** En del av mina var på väg att äta. Fem gick hem, tolv var kvar i ringen, och fyrtio sekunder senare kom hela styrkan och tog den. Så ska det nog vara: störningen är ofarlig i sig, men den som inte fyller på efteråt förlorar ringen. Jag hade tre man i reserv och inget bröd i förrådet.

**Normal är lagom svår på Grannarna och Slätten.** I båda tog grannen snåret från min första lilla styrka (minut 24 och 27), och slutanfallet kom med 0:48 och 0:35 kvar. Jag vann, men var inte säker på det förrän på slutet.

**Skogstjärnen är svår som Storgården.** Sjunde omgången slutade också med en förlust där. Stenen ligger tolv rutor bort och var slut i elva minuter, ängen tar platsen där man vill bygga, och Logen stod först 20:40, mot 17 på de andra. Den låtsade nybörjaren vinner 39 procent där som Storgården och 52 som Torpet. Hens matcher ser ut som min: jämnt minut 40, och sju mot tjugotre minut 55. Jag skulle inte ändra reglerna för det. Kartan är den svåra, och det kan den få vara.

**Arbetet vid husen, del två till fyra**, ser rätt ut överallt där jag har tittat. Ingenting stör.

## Rättat

| Vad som skavde | Vad som gäller nu |
|---|---|
| **"Anfallsmål: grannens bod. Samtliga på en gång", i samma sekund som grannen klev in i ringen.** Rådet väntade medan klockan gick för oss, och den stannar när någon kommer. Med störningen på halva vägen hände det alltså just när alla behövdes där | Rådet väntar också medan vi slåss om snåret |
| Ett hus på ängskanten fick dörren på ängen. Dit går ingen stig att dra, ingen sade det, och Major bad om stigen om och om igen | Raden vid musen säger "Det går bra, men dörren hamnar på ängen, och dit går ingen stig", och rådgivaren ber inte om en stig som inte går att lägga (`s8-raden_vid_musen.jpg`) |
| En åker lades på gårdens enda stig till landsvägen. Ingen sade något, varken före eller efter | "Det går bra, men stigen under åkern försvinner." För hus fanns raden redan |
| "Klicka på Logen och beställ", med fem redan beställda. Sjunde omgångens rättning tystade repliken, men bubblan stod kvar | Bubblan och ringen tiger också. Ett klick på porträttet visar rådet ändå |
| Snickarboden stod utan brädor medan Sågboden hade fullt, i alla tre. Staplarna i husets ruta (Hög prioritet) löste det på fyrtiofem sekunder, men jag kom på det först i den tredje | När bärarna inte hinner säger rådgivaren också: klicka på staplarna i det hus som ska gå först |

## Kvar

- **Veden tog slut och ingen sade det**, igen (Storgården på Slätten, minut 27). Kaffe, bröd och verktyg stod på noll av samma skäl. Rådgivaren följer en vara bakåt när ett bygge väntar, men inte när ett kök eller Lanthandeln gör det. Det är nu två omgångar i rad, och det är värt ett eget steg. *Rättat samma dag, för alla varor: se "Hus som står stilla" i `docs/beslut.md` och `s8-huset_som_star.jpg`.*
- Kommer kaffepigan precis när man ger order dricker hela styrkan i en minut innan den går. Listan säger "Rast. Går sedan", men det ser man bara om man tittar där.

## Det som kräver en regeländring

| Vad jag såg | Förslag |
|---|---|
| Holger hade sin plats i snåret, gick hem för att ladda, och gick ensam tillbaka fast grannen hade tagit det. Två gånger, tills han var borta | Den som har laddat om stannar hemma när fienden håller platsen han ska till. Annars borde Major säga det |

## Inte spelat

Svår och lätt, Myrbäcken och Hallonbacken, uppdragen och surfplattan. Skogstjärnen till slut.

# Nionde omgången, 27 december 2026

Det sista före en utgåva: en genomgång av main efter nattens tolv sammanslagningar (texterna, vinden, bilderna, språket, pyntet, trådarna och telefonen). Två uppdrag och en match på normal är spelade klick för klick, och de långa proven är körda. Dagboken är `docs/granskning/speltest-9.md` och bilderna `docs/granskning/bilder/s9-*.jpg`.

**Inget stoppar en utgåva.**

| Som | Karta | Slut | Tid |
|---|---|---|---|
| Torpet | Uppdrag 1, Midsommar | **vunnet** | 7:16 |
| Torpet | Uppdrag 8, Fläskkavalleriet | **vunnet** | 26:40 |
| Storgården | Myrbäcken, normal | förlorad, sista förrådet taget | 47:52 |

**De nya texterna håller.** Råden, varningarna, berättaren, slutscenen, dagboken och tidningen stämmer med det som händer, utom på de ställen som står i tabellen nedan. Siffrorna i dagboken är kontrollerade mot reprisen.

**Förlusten var min.** Jag skickade fyra räfsor för tidigt, lät tio stå för länge i snåret utan avbyte, och gick hem med nitton trötta mot 26. Major varnade både för de fyra och för de 26 innan det hände.

## Rättat

| Vad som skavde | Vad som gäller nu |
|---|---|
| **Ett hopp framåt i en repris gav fel i loggen.** Den visade matchen räknades vidare på en annan tråd medan ljudet läste den. Slumpklicket hittade det, åtta fel i ett spel | Hoppet räknas på en kopia. Samma frö faller två gånger av två utan rättningen och ingen gång av två med den |
| **Datorn stängde in sin egen traktor** med en gärdsgård mellan Ladugården och Logen, på Grannarna på svår. Den stod där från minut 31 till slutet. Den långa körningen hittade det | Datorn ställer ingen mur där en egen soldat står, och ingen som stänger in den. Regelversion 31 |
| "Utbilda fler rekryter" med alla sängar tagna, och för slangbellor utan kart | Rådet kommer när det finns en säng och utrustningen räcker till någon som kan slåss |
| "Slut på säd. Ladugården står stilla", för en häst som ingen hade nytta av | En vara som gården inte kan använda är inget att sakna |
| "Köket är tom", "Ängen är tomt på folk" | Raderna är omskrivna så att inget ord böjs efter husets namn, och ett test vaktar det |
| "Det ligger vid Boden", om brädor | "Det finns brädor vid Boden, men ingen hinner dit" |
| "En ko och en mjölkpall. Jag har räknat dem." | Tre kor, överallt där gårdens start beskrivs |
| Sixten ville ha tre råttfällor och sade det inte | "Lägg ut tre i gräset österut" |

## Rättat efteråt

| Vad som skavde | Vad som gäller nu |
|---|---|
| **Fortsätt i huvudmenyn erbjöd ett uppdrag som redan var vunnet** (`s9-fortsatt_ett_vunnet.jpg`) | Det som är vunnet sedan det sparades erbjuds inte. Filen står kvar under Ladda |
| **Tre i Lillstugan väntade på verktyg i fyra minuter, och ingen sade varför.** Lanthandeln var ställd på verktyg mot ved, men lämnade den sista veden åt Bagarstugan | Sixten och Major säger vad handlaren saknar, vilket hus som tar det, och att det går att spärra där en stund |
| **Vakten i snåret stod kvar tills den var trött, och ingen sade något.** Grannen kom med utvilat folk | Sixten och Major säger till när vakten har 70 procent av humöret kvar, och Gårdsboken säger vad det är värt i en strid |

## Kvar

Inget av det här hindrar en utgåva.

| Hur det syns | Vad jag tror |
|---|---|
| Kaffet är slut, inget byte är valt i Lanthandeln, och ingen säger något (uppdrag 8, minut 7) | Ingen stod i kö till Lillstugan, och då är det bara på lördagen som rådgivaren tittar på kaffet |
| Vedboden säger "Utlagret är fullt" med två ved, medan gården är utan | Den klyver fyra åt gången och har plats för fem. Plats för åtta skulle hjälpa, men det är en regeländring |
| "Det är slut på järn", med ett eller två järn liggande i Smedjan som gjorde dem (Grannarna, frö 13, minut 42) | Rådgivaren ser förrådet men inte det som ligger kvar i huset självt |
| En ensam planerad stigruta intill en färdig stig syns bara som en pinne | Snöret går bara mellan planerade rutor |
| Råttfällan läggs undan efter varje, fast det behövs tre | Den kunde ligga kvar i handen, som stigen |
| Varslet om ett anfall kommer ibland för sent för den som har sin armé i snåret | Se Två mätningar nedan |
| Den grupp som är rustad sist vinner lite oftare | Se Två mätningar nedan |

## Två mätningar efteråt

Gjorda när förlusten på Myrbäcken räknades igenom. Inget är ändrat för deras skull.

- **Varslet.** 200 matcher dator mot dator på Myrbäcken, normal mot normal (`sim.cli -- dator 200 normal --karta=myrbacken`). Varslet om matchens första anfall kom i snitt 71 sekunder före det första slaget på gården. I en tiondel av matcherna kom det mindre än 32 sekunder före, och i 1,6 procent kom inget. Från snåret till gården tar det 33 sekunder att gå (`startplatser myrbacken --marscher`), så i ungefär en tiondel hinner en armé i snåret inte hem i tid. I min match var det inte så: varslet kom över en minut före, och jag väntade i 70 sekunder.
- **Vem som rustas först.** Räfsor mot räfsor och högafflar mot högafflar, en, två eller tre lika stora grupper på var sida, fullt humör, 60 slumpade uppställningar av varje. Varje uppställning spelades fyra gånger, så att båda sidorna fick vara spelare ett och båda fick vara rustade först: 1 440 slag. Den sida som rustades sist (högst id) vann 57 procent. Spelare ett vann 52 procent, vilket ryms i slumpen, så striden är inte sned mot den som spelar. Med slangbellor vann den som rustades sist 50 procent av 720 slag. Orsaken är inte undersökt. En ledtråd är att den som har lägst id får rutan när två vill stå på samma (`NoteStandingSoldiers`), men om det är den vet jag inte.

## De långa proven

Körda på main som den var, och de som rör rättningarna en gång till efteråt.

| Prov | Hur mycket | Svar |
|---|---|---|
| `NothingGetsStuck`, 14 varv | alla kartor och svårigheter, dator mot dator | Traktorn på main, som första rättningen inte räckte till. Med den färdiga rättningen: ingen fastnar. Två matcher på lätt på Hallonbacken var inte avgjorda efter två timmar |
| Varuräkningen, inspektionen, frågorna, trasiga sparfiler, arbetsminnet, sparning mitt i striden, slumpade kommandon, 4 varv | 29 min | gröna |
| `ChaosTests`, 40 varv, och `EveningTests` | | gröna |
| `natprov.py --fall alla` | elva fall, 36 min | alla gröna, med samma kontrollsummor och repriser hos alla |
| `langkorning.py` | 140 minuter speltid i fönster (frö 59), en match på Hallonbacken till slutet efter 78 minuter, och tjugo matcher från menyn och tillbaka | Inga fel i loggen. I fönstret 193 MB efter tio minuter, 222 efter 90 och 223 efter 140, och med den färdiga koden 225 efter 190. Menyn är tillbaka på 572 MB efter var och en av de tjugo matcherna |
| `slumpklick.py`: match, uppdrag, meny, slut och lag, med och utan `--skrap 40`, och platta och telefon | 48 000 steg i 79 spel, och 14 000 i 19 med den färdiga koden | ett fel, reprisen ovan, och inget efteråt |
| `slumpklick.py sidor` och `pynt` | 34 sidor, två gårdar | inga fel |
| Alla tio uppdragen med sin spelplan, tre frön | 30 matcher | 30 vinster |
| Den låtsade nybörjaren på Slätten | 200 matcher på normal och 200 på lätt | vinner 78 och 95 procent (gränsen är 33 och 67) |
| Dator mot dator på normal, Grannarna | 300 matcher | Torpet 46 procent, Storgården 54, och 33 procent avgörs vid snåret |
| `prestanda summor` | 25 matcher och uppdrag | samma summor före och efter rättningarna |

Långkörningarna mäter speltid. I verklig tid tog de 29 minuter tillsammans.
