# De stora bilderna (F46), 26 december 2026

Aron tyckte att benen på första bilden såg konstiga ut, särskilt kattens, och att det tog en stund att förstå att det var en majstång pysslingarna bar. Husen på midsommarbilden svävade. Här står varje stor bild i spelet, vad som var fel i den och vad som är gjort. Länken till höger i tabellen är ett ark med före och efter.

**Så är det granskat.** Varje bild är sedd i full storlek (1920 × 1080), och alla sidor i bilderboken är dessutom fotade inne i spelet, eftersom sidan bara visar en del av bilden. För varje bild har jag frågat: förstår man på två sekunder vad som händer, håller händerna i det de håller, står fötter, tassar och hus på marken, sitter lemmarna fast, pekar redskapen åt rätt håll, stämmer storlekarna, och är något avskuret eller i luften?

## Felen som fanns överallt

- **Husen långt bort svävade.** De ritades med sin gårdsplan tonad mot ingenting, så att det låg ett ljust band under dem. Nu står de i gräset, med strån mot väggen och en skugga (`hus_bort` i `art/berattelse/scen.py`).
- **Sixten och Major var ritade för spelets lilla skala.** Fyra ben fästa på en kropp i profil duger när katten är trettio punkter hög, men inte när han är tvåhundra. Nu finns de ritade för stora bilder, sittande, liggande och nosande (`art/animals/sittande.py`): låret är en del av kroppen, frambenen kommer ur bröstet och tassarna står i samma linje.
- **Saker hölls av ingen.** Handen var knuten bredvid skaftet. Nu ligger fingrarna runt det (`grepp`).
- **De som satt, satt i luften.** Nu räknas stolens höjd ut efter den som sitter (`sitshojd`).
- **Mat och koppar stod på bordsdukens framsida** i stället för på bordet.
- **Taken och skorstenarna klipptes av i spelet**, för sidan visar inte bildens översta kant. Nu ligger allt som betyder något innanför det som syns.

## Bilderna

*Stör* är sådant man ser direkt. *Skaver* ser man om man tittar en stund. *Finare* är inte fel, men kunde vara bättre.

| Bild | Vad som var fel | Hur illa | Nu | Före och efter |
|---|---|---|---|---|
| Startbilden | Benen var lösa stolpar och klossar, djuren satt bredvid sina ben, svansen låg som en slang | stör | Båda sitter på var sin flat sten på muren. Tassarna står på stenen, och Sixtens svans hänger ner över kanten | [bild](bilderna/startbilden.jpg) |
| Midsommar, före | Stången syntes i bitar, katten svävade, en höll bara upp armen, Storgården stod i dimma | stör | En hel stång från ände till ände på fyra axlar, med två händer runt den. Sixten ligger över den med benen hängande. Kors och kransar i framänden | [bild](bilderna/midsommar_fore.jpg) |
| Midsommar, efter | Dansarna höll i luften, Storgården svävade, vägen tog slut med en rak kant | stör | De dansar hand i hand runt stången. Sixten sitter på en pall vid bordet, och det finns en grind där Holger står | [bild](bilderna/midsommar_efter.jpg) |
| Prosten, före | Pysslingen med kikaren stod på den andras ansikte. Doften kom från kyrkan. Prosten satt inte på sadeln | stör | Hon står på hatten. Doften går från kökets skorsten till prostens näsa. Han sitter på sadeln, med foten på pedalen och händerna på styret | [bild](bilderna/prasten_fore.jpg) |
| Prosten, efter | Kudden stod bredvid huvudet. Algot hade en stor kaffepanna för magen som ingen höll i. Kokerskan satt i luften | skaver | Prosten sover med huvudet på kudden, magen i vädret, ett knä uppe med hatten på och det andra benet över soffkanten. Algot lyfter handen mot kokerskan, som står på marken | [bild](bilderna/prasten_efter.jpg) |
| Stenbacken, före | Högen var av hundra småstenar, katten låg över kanten på den översta, spettet stod för sig själv, och ingen höll i skottkärran | stör | Stora stenar ligger på varandra, med en häll överst där Sixten sover. Pysslingen hänger i spettet, och kärran har någon som skjuter | [bild](bilderna/stenbacken_fore.jpg) |
| Stenbacken, efter | Högen såg ut som en annan hög än i bilden före, Storgården svävade, och Major nosade på ingenting | skaver | Samma hög, tall och häll som förut. Major nosar i gropen där stenarna låg | [bild](bilderna/stenbacken_efter.jpg) |
| Skrothögen, före | Redskapen stack ut ur Holgers rygg, och sågen svävade framför magen | stör | Han har dem över axeln i näven och sågen i den andra handen. Brevet sticker upp ur västfickan | [bild](bilderna/skrothogen_fore.jpg) |
| Skrothögen, efter | Algot höll en tom hand över järnet, smeden pumpade i luften, och redskapen hängde över Sixten | stör | Algot håller järnet med tången, smeden drar en bälg, och ställningen med redskapen står för sig | [bild](bilderna/skrothogen_efter.jpg) |
| Gässen, före | Brevet svävade bakom Holger, och hans hand var en knytnäve i luften | skaver | Han håller brevet bakom ryggen och pekar med den andra handen. Algot håller i hallonet | [bild](bilderna/gassen_fore.jpg) |
| Gässen, efter | Kaffepannan, räfsorna och en gås låg på varandra, så att man inte såg vem som höll vad | skaver | Var och en står fritt. Pannan bärs på ryggen, och räfsan ligger vid den som vilar | [bild](bilderna/gassen_efter.jpg) |
| Kalla nätter, före | Garnet gick från Algots hand till ingenting. Ljuset låg bredvid Holgers fönster. Taket och månen var avskurna i spelet | skaver | Garnet går från nystanet i handen till fåret. Holger syns i sitt fönster | [bild](bilderna/kalla_natter_fore.jpg) |
| Kalla nätter, efter | Den värsta bilden: Elsa satt i luften med fötterna genom bordsbenet, och garnet kom ur munnen | stör | Hon sitter på sin stol med stickningen i knät. Garnet går till korgen på mattan | [bild](bilderna/kalla_natter_efter.jpg) |
| Hallonsnåret, före | Gubbarna höll nävarna för pannan. Hallonet låg löst, och burkarna stod gömda i gräset | stör | De kryper med knän och tår i marken och sträcker sig efter samma hallon, som hänger på en kvist. Pysslingarna har var sin burk | [bild](bilderna/hallonsnaret_fore.jpg) |
| Hallonsnåret, efter | Sleven var utanför grytan, och Holger rörde inte vid burkarna | stör | Kokerskan står på en låda och har sleven i sylten. Holger har handen på den sista burken | [bild](bilderna/hallonsnaret_efter.jpg) |
| Fläskkavalleriet, före | Ryttarna stod bredvid suggorna med benen på marken. Brevet hölls av ingen. Publiken stod i grishagen | stör | De sitter grensle, den sista bakvänd. Holger har handen vid brättet och brevet i den andra handen, bakom ryggen. Publiken står bakom staketet | [bild](bilderna/flaskkavalleriet_fore.jpg) |
| Fläskkavalleriet, efter | Holger höll prostens hatt. Det sista hallonet satt inte fast | skaver | Han håller sin egen, och hallonet hänger på grenen | [bild](bilderna/flaskkavalleriet_efter.jpg) |
| Kaffebristen, före | Kopparna och bönan stod på dukens framsida, mössan svävade på väggen | stör | Allt står på bordet, och mössan hänger på en krok | [bild](bilderna/kaffebrist_fore.jpg) |
| Kaffebristen, efter | Fingerborgarna satt i ansiktet på hönsen, säcken låg mot kinden på den som bar den, och chaufförens kopp svävade | skaver | De sitter på huvudet. Säcken hänger på ryggen bakom den som bär, med halsen över axeln, och bönorna rinner ur den. Han håller i koppen | [bild](bilderna/kaffebrist_efter.jpg) |
| Mobiliseringen, före | Termosen stod i luften vid bordskanten, och brevet låg mot Algots mage | skaver | Termosen och korgen står på bordet, och Algot läser brevet han håller i | [bild](bilderna/mobilisering_fore.jpg) |
| Mobiliseringen, efter | Algot höll näven för munnen och hade termosen mot höften. Fotografen stod mitt i raden han skulle ta kort på | stör | Han knackar med näven och har mössan i andra handen. Termosen står på trappan. Fotografen står vid sidan om | [bild](bilderna/mobilisering_efter.jpg) |
| Epilogen, sidan 1 | Gärdsgården såg ut som en trappa, bordet saknade ben, hallonet låg löst, och texten täckte Sixten och Major | stör | De sitter på kubbar vid en hel gärdsgård, med en planka på två stolpar emellan. Filten syns | [bild](bilderna/epilog_kaffet.jpg) |
| Epilogen, sidan 2 | Maten stod på dukens framsida, månen satt på skorstenen, och grisen var avskuren | stör | Maten står på bordet, som har ett hål för snåret. Hela grisen syns | [bild](bilderna/epilog_festen.jpg) |
| Epilogen, sidan 3 | Sixten och Major hade lösa ben. Gubbarna satt med benen rakt ut på en bänk utan ben | stör | Sixten och Major sitter vid den nya plantan, och bänken bakom dem har ben | [bild](bilderna/epilog_varen.jpg) |
| Epilogen, sidan 4 | Inga fel utom pjäserna, se nedan | – | – | – |
| Slutscenen efter en match | Sixtens och Majors ben var lösa, den liggande katten låg på tå och hade en avklippt svans, husen svävade och molnen var kapade | stör | Samma djur som i bilderboken, husen i gräset, hela moln | [bild](bilderna/slutscenen.jpg) |
| Tidningens tio foton | De är utsnitt ur bilderna ovan, och flera klippte av huvuden och tassar | skaver | Nya utsnitt | [bild](bilderna/tidningen.jpg) |
| Kartbordets pjäser | Tryne, svans och skugga avklippta i kanten. Vimpeln på suggan saknade stång | skaver | Allt ryms, och ryttaren har en stång | [bild](bilderna/pjaserna.jpg) |
| Kartbordet | Pennans skugga var kapad | finare | Hel | samma ark, längst ner |
| Menyns bakgrund | Den är spelets egen gård med spelets egna bilder. Inga fel | – | – | – |
| Dagboken | Ett uppslag utan figurer. Inga fel | – | – | – |

## På telefonen och plattan

Alla sidor är fotade som på en Pixel 9 (2424 × 1080, med kameran till vänster) och som på en platta (2000 × 1200), och lästa en och en. Arken: [telefonen](bilderna/telefonen.jpg) och [plattan](bilderna/plattan.jpg).

| Sida | Vad som var fel | Hur illa | Nu |
|---|---|---|---|
| Telefonen: alla bilder i boken | Bilden och texten delade på en låg skärm. Med mycket text blev bilden fyra tiondelar av skärmens bredd | stör | Bilden kommer först och får nästan hela skärmen, med bara rubriken under. **Läs**, eller ett tryck var som helst, lägger fram texten i hela bredden. Nästa tryck vänder blad |
| Telefonen: rubriken och texten | Började så långt till vänster att de hamnade under kameran | stör | Allt börjar till höger om kameran, och byter sida när man vänder på telefonen |
| Telefonen: tidningen | Arket krymptes tills det fick plats, och annonserna gick inte att läsa | stör | Arket är så brett som skärmen och rullar under fingret. Längst ner ligger knappen bredvid arket och inte på det |
| Telefonen: eftertexterna | De sista raderna, med tacket och Slut, låg utanför skärmen | stör | De står till höger om rollerna |
| Telefonen: slutscenen, dagboken, kartbordet, menyn | Inget viktigt under kameran eller knapparna. Texten i slutscenen och dagboken är liten men går att läsa | finare | Orörda. De hör till telefonens eget steg (F45) |
| Plattan: alla bilder i boken | Skärmen är högre än bilden, och sidan klippte kanterna. Fotografen, kokerskan och hönsen var halva | stör | Bilden visas från kant till kant. Himlen fyller det som blev över |
| Plattan: resten | Inga fel | – | – |
| Startbilden | Inte fotad: motorn visar den innan spelet är igång. Den är 16:9 och har det viktiga i mitten | – | – |

Samma fel som på plattan fanns på en datorskärm i 16:10, och det är rättat där också. I 16:9 och på bredare skärmar är sidorna lika som förut, punkt för punkt.

## Det som inte blev så bra

- **Epilogen, sidan 2.** Tretton personer och en gris. Den tar längre tid än två sekunder att läsa, men det är en fest.
- **Husen i förgrunden är mindre än förr**, så att skorstenarna syns i spelet. Bilderna har mer himmel än de hade.
- **Telefonen: bilden täcks till hälften medan man läser.** Den som vill se den en gång till får läsa om sidan från kartbordet.
- **Telefonen: knappen ligger över en annons** i tidningen tills man har rullat ner.
