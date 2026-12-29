# Arbetet vid husen (F43), 26 december 2026

Aron undrade om något ser konstigt eller ologiskt ut när folk arbetar. Det gjorde det. Här står allt arbete som syns i spelet, vad som var fel, hur illa det var och vad som är gjort åt det. De viktigaste rättningarna på ett ark: [före och efter](arbetet/ark.jpg).

**Så är det granskat.** Varje hus i båda lägren och i alla utseenden är fotat i bildserier medan simuleringen kör, på nära håll (`tools/arbetsark.py`, scenen `Arbetsprov`), och jag har tittat på bilderna själv. Dessutom:

- när huset väntar på råvara, när det står tomt och när grannen har tagit det
- om natten, och i en backe som lutar i sidled och framåt
- arbetet ute på kartan (`Putsprov`), bygget och rivningen (`Vyprov`), och folk i dörrarna (`tools/husark.py`)
- i en vanlig match på det avstånd man spelar

Ljuden är kontrollerade hus för hus mot en lista över vad som spelas och när, och på nivå och spektrum. Aron har sett filmerna med ljud. Själv kan jag inte lyssna. I tre av klippen är ljudet jämfört med bilden: slaget hörs i samma bildruta som smedens hammare, vedhuggarens yxa och slaktarens yxa tar.

## Det stora felet

Bara vedkastaren hade en plats att arbeta på. Alla andra stod på samma fläck vid dörren, vända åt höger, och gjorde sin rörelse i luften. Husets egna redskap gick av sig själva en bit bort: bälgen pumpade, sleven rörde och hinken hissades medan arbetaren stod med ryggen till.

Nu har varje hus ett eller flera arbetsställen (`game/View/WorkPlaces.cs`), och figuren går dit (`Workman.cs`). Handen håller i skaftet, och redskapet rör sig bara när någon rör det. Slaget träffar det som ska träffas, i den bildruta där det hörs.

## Fynden

*Stör* är sådant man ser direkt och undrar över. *Skaver* ser man om man tittar en stund. *Finare* är inte fel, men kunde vara bättre.

| Hus | Vad som var fel | Hur illa | Nu | Bild |
|---|---|---|---|---|
| Smedjan | Smeden slog i luften med ryggen mot städet. Bälgen och slipstenen gick själva, och gnistorna kom utan slag | stör | Han slår på ett glödande järn på städet och håller det med tången. Emellanåt drar han bälgen eller vevar slipstenen | [bild](arbetet/smedjan.jpg) |
| Sågboden | Sågaren sågade i luften bredvid klingan, och stocken kom aldrig fram | stör | Han skjuter stocken mot klingan. Den går in under hela omgången och är slut när brädorna är klara | [bild](arbetet/sagboden.jpg) |
| Vedboden | Yxan gick ner i den färdiga veden, och huggkubben låg gömd bakom en hög | stör | Kubben står fritt. En klabb ställs upp, klyvs och faller isär i två halvor | [bild](arbetet/vedboden.jpg) |
| Snickarboden | Snickaren sågade i luften med en tumstock | stör | Han hyvlar vid bänken i porten och sågar vid bocken på gården, och går mellan dem | [bild](arbetet/snickarboden.jpg) |
| Bagarstugan | Bagaren stack spaden åt höger i tomma luften. Ugnen sitter till vänster | stör | Spaden går in i ugnen, med bröd på | [bild](arbetet/bagarstugan.jpg) |
| Brunnen | Hinken gick upp och ner av sig själv och nådde aldrig vattnet | stör | Vattenbäraren står bakom brunnskaret och drar i stången. Hinken går ner i vattnet, och det plaskar när den gör det | [bild](arbetet/brunnen.jpg) |
| Slakteriet | Slaktaren hackade i luften framför dörren | stör | Han står i porten, och yxan tar i huggblocket | [bild](arbetet/slakteriet.jpg) |
| Köket | Kokerskan rörde i luften medan sleven gick runt av sig själv i grytan | stör | Hon håller i sleven | [bild](arbetet/koket.jpg) |
| Bryggstugan | Bryggaren bjöd på en sejdel i stället för att brygga | stör | Han rör i karet med paddeln, med båda händerna | [bild](arbetet/bryggstugan.jpg) |
| Garveriet | Garvaren vred ett skinn i luften mellan karen | stör | Han rör i det ena karet och vänder skinnet i det andra | [bild](arbetet/garveriet.jpg) |
| Ladugården | Pigan stod och plockade med något, ofta gömd bakom en ko | stör | Hon mjölkar en ko som har ställt sig till rätta, med hinken under. Korna går inte in där hon arbetar | [bild](arbetet/ladugarden.jpg) |
| Fårhagen | Faraherden var vänd bort från fåren | stör | Ett får ställer sig på plats, och hen klipper det | [bild](arbetet/farhagen.jpg) |
| Grisstian och gåshagen | Den som skötte djuren var vänd bort från dem, och gåsaherden viftade med en kvist | skaver | Hinken töms mot grisarna, och säden strös mot gässen | [bild](arbetet/hagarna.jpg) |
| Kvarnen | Det gick inte att se vad mjölnaren gjorde | skaver | Hen häller säd vid porten och trycker ihop säcken | [bild](arbetet/kvarnen.jpg) |
| Rosteriet | Veven gick själv | skaver | Rostaren vevar | [bild](arbetet/rosteriet.jpg) |
| Uppfinnarverkstan | Uppfinnaren skruvade i luften, och tramphjulet gick själv | skaver | Hen skruvar på maskinen i porten och trampar hjulet | [bild](arbetet/uppfinnarverkstan.jpg) |
| Maskinhallen | Maskinisten hällde något i luften | skaver | Hen hamrar på plåten så att det sprutar, och skruvar på motorn | [bild](arbetet/maskinhallen.jpg) |
| Stenröjaren, på kartan | Stenarna tog slut efter hälften av arbetet, och hen bände resten av tiden i tomt gräs | stör | Stenarna räcker lika länge som i reglerna | – |
| Skrothögen, på kartan | Den krympte för fort och var borta när det fanns åtta skrot kvar | skaver | Den krymper efter det som är kvar | – |
| Alla hus | Mellan två omgångar tappade arbetaren verktyget och ryckte till | stör | Hen fortsätter där hen var | – |
| Alla hus | Den som gick från arbetet kom ut genom dörren, fast hen nyss stod på gården | skaver | Hen går från sin plats | – |
| Alla hus | Varuhögarna låg ofta framför det arbetet handlade om | skaver | Högarna i elva hus har flyttats åt sidan | – |
| Ljudet | Städ, yxa, hammare och plask spelades i sin egen takt, också när ingen slog. Stocken, hyveln, bälgen, saxen och mjölken var tysta | stör | Det hörs när det syns. Sex ljud är nya | – |

I en backe är huset lyft på en stenfot. Den som arbetar vid ugnen, ässjan eller bänken står därför på trappan eller på staplade lådor ([bild](arbetet/backe.jpg)). Pysslingarna är små, så de står på en låda också på plan mark där redskapet sitter högt.

## Det som var bra och är orört

Så här såg det ut efter den första genomgången. Den andra, längre ner, hittade mer vid träden, buskarna, hönshuset och kafferepet.

- **Ute på kartan:** skogshuggaren, slåtterkarlen, bonden, fiskaren och bärplockaren i båda lägren. Verktyget tar där det ska och varan kommer när arbetet är klart.
- **Bygget, rivningen och stigarna.** Hantlangarna hamrar, sågar, bär och står på ställningen utan att vara i vägen för varandra. Städet framför en halvbyggd smedja ser först ut att ha kommit för tidigt, men det hör till det som ligger på tomten under bygget.
- **Dörrarna.** Den som går in försvinner bakom dörrposten, och jag har inte sett någon bärare gå genom den som arbetar.
- **Kafferepet, Lillstugan, Lanthandeln, vedtraven och hundkojan.** I Lillstugan och Logen syns ingen undervisning utanför huset. Det är som det ska: de går in och kommer ut.
- **Stickstugan.** Stickerskan sitter och stickar, och stickorna hörs.
- **De som väntar.** Utan råvara står arbetaren kvar vid sitt redskap och ser sig om. Elden är ute och ingenting rör sig. I ett taget eller tomt hus står allt still.
- **Variationen.** Tio likadana hus går inte i takt: var och en börjar på olika ställe i rörelsen och har sin egen fart.

## Del två, samma dag

Det som stod som kvar efter första omgången är gjort ([före och efter](arbetet/kvar.jpg)):

| Hus | Vad som var kvar | Nu |
|---|---|---|
| Bagarstugan | Tyst | Brödspaden skrapar in över teglet, stöter i bakväggen och dras ut igen, i takt med bagaren |
| Köket | Tyst | Sleven knackar i grytan och soppan följer med runt |
| Bryggstugan och garveriet | Tysta | Paddeln plaskar i karet, ett tag fram och ett tillbaka. När garvaren vänder skinnet hörs handen mot det |
| Uppfinnarverkstan och maskinhallen | Uppfinnaren var tyst, och maskinisten när han skruvade | Skiftnyckeln tar tag och gängan gnisslar. Tramphjulet surrar medan hen trampar |
| Slakteriet | Slaktaren hackade utan paus i en halv minut | Emellanåt hugger han bilan i kubben, går till röktunnan och rakar i glöden. Rakan hörs |
| Slakteriet | Röken ur tunnan drev in framför huggkubben när det blåste från höger | Den stiger brantare och löses upp vid tunnan |
| Slakteriet | Grisarna kunde gå rakt igenom den som stod vid tunnan | De håller sig undan därifrån |
| Maskinhallen | Taljan gungade av sig själv | Den hänger still. Ingen drar i den |
| Uppfinnarverkstan | Järnhögen låg framför tramphjulet | Den ligger till höger om bräderna |
| Stickstugan | Mössorna låg framför korgen med garnnystan | De ligger bredvid korgen |

De sju nya ljuden är gjorda av inspelningar som redan fanns i repot. **Ingen har lyssnat på dem än**, men de hörs i den nya filmen. Jag har kontrollerat hur ofta de kommer (sleven 15 gånger på 14 sekunder, paddeln 8, brödspaden 3), hur starka de är och hur de ser ut i spektrum.

## Andra genomgången, efter Arons ord

Aron såg de tre filmerna och skrev: "Hinken går utanför brunnen när den sänks ner. Bagaren stod på väggen, och håller brödet 90 grader så att det ser ut som att det borde ramla av. Gässen gick på staketen och pickade utanför. Fanns lite andra liknande tendenser med, men annars bra!"

Allt tre hade jag haft framför ögonen och inte sett, för att jag tittade på enstaka bilder. Därför är varje arbete genomgånget en gång till, med bara tre frågor: lämnar något det det hör till, står någon på eller i något som inte går att stå på, och hålls något i en vinkel där det skulle ramla? Bilder före och efter: [det han såg, och två till](arbetet/del2.jpg).

### Det Aron såg

| Var | Vad som var fel | Hur illa | Nu |
|---|---|---|---|
| Brunnen | Hinken ritades ovanpå karmen, så den gick ner framför brunnen i stället för i den. Stången gled ur vipparmens ände | stör | Karmens främre halva skymmer hinken. Stången hänger i vipparmen i varje bildruta |
| Bagarstugan | Bagarens låda svävade framför väggen, och spaden var ritad uppifrån så att brödet stod på högkant | stör | Lådan står på marken. Spaden är ritad från sidan: degen ligger plant på den, går in, och brödet kommer ut och läggs på en pall |
| Gåshagen och de andra hagarna | Djuren räknade inte med att gärdsgården lutar i bild, och inte med hur långt de själva når | stör | De håller sig innanför, och går runt det som står på gården. Siffrorna står nedan |

### Liknande fel som jag hittade

| Var | Vad som var fel | Slag | Hur illa | Nu |
|---|---|---|---|---|
| Skogen, i en backe | Skogshuggaren stod bakom trädet hen högg i, och trädet blev bara streck | står i | stör | Hen står framför det |
| Hallonsnåret, plommonträden, stenarna och skrothögen | Den som plockade gick in mitt i busken, var borta och kom ut på andra sidan | står i | stör | Hen går direkt till sin plats vid kanten. För hallonsnåret räckte det inte, se nedan |
| Smedjans slipsten | Veven snurrade utan handen, och den andra handen höll i luften | lämnar handen | stör | Handen följer veven hela varvet, och den andra håller en yxa mot stenen |
| Uppfinnarverkstan | Uppfinnaren stod och trampade bredvid cykeln | står i | stör | Hen sitter på sadeln med fötterna på tramporna |
| Garveriet | Huden stod rakt upp i ansiktet på garvaren | vinkel | stör | Hen skakar vattnet ur den framför sig |
| Maskinhallen och uppfinnarverkstan | Maskinisten höll oljekannan mot munnen, och uppfinnaren rörde nyckeln i en ring i luften | lämnar handen | stör | Båda drar åt en mutter med skiftnyckeln |
| Kvarnen | Mjölnarens hink var full med hallon och tömdes i luften | vinkel | stör | Säd ur hinken, ner i ett kar |
| Hönshuset, i en backe | Hönsens trappa slutade i luften under luckan | lämnar | stör | Den når från marken till luckan hur brant det än är |
| Smedjan och slakteriet | Hammaren och yxan gick genom ansiktet när de lyftes | går genom | skaver | De lyfts framför näsan |
| Köket och bryggstugan | Skaftet på sleven och paddeln gick över ansiktet | går genom | skaver | Skaften är kortare |
| Rosteriet | Handen höll bredvid veven | lämnar handen | skaver | Veven har en knopp som handen håller i |
| Snickarboden | Hyveln gick i luften ovanför bänken | lämnar | skaver | Den går på en bräda |
| Slakteriet | Yxan högg i en tom kubbe | – | skaver | Det ligger en köttbit där |
| Kafferepet | Vattenbäraren satt och drack kaffe med oket och de fulla hinkarna på axlarna, och ångan kom ur pannans lock | vinkel | skaver | Oket är avställt, och det ryker ur pipen |
| Fårhagen | Den som klippte stod i gärdsgården | står i | skaver | Hen står i hagen |
| Hönshuset | Tre målade höns stod still för alltid, större än de levande, och en av dem på taket | står på | skaver | De är borta. De levande räcker |
| Hönshuset och ladugården, i en backe | Höns och kor stod på stentrappan, och den som sådde stod i den | står i | skaver | Djuren går runt den, och hen står på stenen |
| Dörrarna | Den som gick ut syntes två gånger under en halv sekund, och yxan bytte axel | lämnar handen | skaver | Hen syns en gång |
| Kvarnen, Storgården | Mjölnaren tryckte med händerna i luften, en halv meter ovanför säcken | lämnar handen | stör | Han böjer sig ner och knyter till säcken |
| Grisstian | Hinken som grisskötaren tömde låg bakom en målad hink, på Torpet så att varken händerna eller hinken syntes | – | stör | Den målade hinken står bakom hen, vid grinden |
| Garveriet, Torpet | Paddelns skaft gick bakom och genom huvudet i hälften av bildrutorna | går genom | skaver | Garvaren står på en låda och håller om skaftets topp |
| Sågboden, Storgården | Sågaren hade den ena handen uppe vid munnen medan den andra sköt | lämnar | skaver | Båda händerna trycker på stockens ände |
| Fårhagen, Torpet | Saxen och händerna låg bakom fåret | – | skaver | Hen klipper på den sida som syns |
| Uppfinnarverkstan | Den som väntade på varor höll skiftnyckeln framför munnen | vinkel | skaver | Nyckeln hänger i handen |
| Skrothögen | Skrotsamlaren stod nästan still med magneten över gräset framför högen | lämnar | skaver | Hen letar i högen, något klonkar fast, och det åker ner i säcken på ryggen. Det hörs |
| Bonden, slåttern och skogshuggaren på väg | Hackans, liens och yxans blad låg över kinden som en grå bindel när de gick med dem på axeln | vinkel | skaver | Redskapet är vänt i greppet, så att bladet hänger bakom ryggen |
| Fisket | Fisken försvann från kroken en bildruta innan fiskaren gick | lämnar | skaver | Den hänger kvar tills hen vänder sig om |

### Det jag fortfarande hade missat

Det här syntes först när filmen till Aron spelades in. Raden om hallonsnåret ovan var fel: plockaren gick visserligen direkt till sin plats, men platsen låg ofta bakom nästa buske.

| Var | Vad som var fel | Slag | Hur illa | Nu |
|---|---|---|---|---|
| Hallonsnåret | Platsen räknades ut utan de andra buskarna, så plockaren stod med ansiktet i löven eller försvann helt | står i | stör | Hen väljer en sida och ett avstånd där ingen buske står framför |
| Skogen | Yxan täckte ansiktet i en bildruta av varje hugg | går genom | skaver | Den lyfts framför näsan och ligger på axeln i nästa bildruta |
| Vedboden och stenarna | Klyvyxan och hackan täckte ansiktet i ungefär hälften av bildrutorna när de lyftes | går genom | stör | Som yxan |
| Stenarna, Storgården | Spettet gick genom ansiktet innan han hängde på | går genom | skaver | Han håller lägre på det |
| Bonden, Torpet | Axet i halmhatten svävade ovanför den, för strået var för tunt för att synas | lämnar | skaver | Strået är tjockare och axet sitter närmare |
| Potatislandet | Jordhackans skaft gick över ansiktet när den var som högst | går genom | skaver | Den lyfts framför hatten |
| Skrothögen | Magneten gick över ansiktet på väg till och från säcken | går genom | skaver | Den är bakom axeln i en bildruta och framför näsan i nästa |

![Bildrutan där det var som värst, förut och nu](arbetet/del3.jpg)

Andelen plockställen med en annan buske framför mer än en åttondel av kroppen, räknat på varje hallonruta på de sex kartorna:

| Karta | Före 161, Torpet | Storgården | Efter 161, Torpet | Storgården | Nu, Torpet | Storgården |
|---|---|---|---|---|---|---|
| Grannarna | 68 % | 67 % | 71 % | 68 % | 9 % | 5 % |
| Slätten | 77 % | 74 % | 76 % | 74 % | 20 % | 18 % |
| Skogstjärnen | 75 % | 73 % | 70 % | 68 % | 28 % | 27 % |
| Myrbacken | 69 % | 64 % | 71 % | 67 % | 10 % | 3 % |
| Hallonbacken | 74 % | 72 % | 74 % | 72 % | 17 % | 12 % |
| Hemmanet | 71 % | 68 % | 71 % | 68 % | 7 % | 7 % |
| **Alla** | **74 %** | **71 %** | **74 %** | **71 %** | **17 %** | **13 %** |

Pull request 161 ändrade alltså ingenting här, fast den här granskningen sade det. Den ändrade bara vägen dit.

De som är kvar ligger på rutor där snåret är så tätt att inget ställe är fritt. Där böjer sig revorna undan som förut.

### Arons tre anmärkningar till, och eggarna

Aron såg film ett igen och skrev: "Det jag såg, om man ska vara petig, ska inte pojken vid brunnens arm gå in i brunnen och inte bakom? Och brödskivorna, ska dom hängs på pinnen? Ser inte ut så. Och bonden, svingar han inte lien med skären åt fel håll?" Med armen menade Aron pojkens egen arm. Alla tre var rätt sedda. Sedan såg jag efter åt vilket håll alla andra redskap med en egg eller tänder är vända, och hittade ett fel till.

| Var | Vad som var fel | Hur illa | Nu |
|---|---|---|---|
| Brunnen | Den som hissade höll fast i stången hela vägen ner, så armen försvann bakom stenen | stör | Hen tar om på stången, tag för tag, med båda händerna ovanför kanten i hela varvet. Hinken går ner i vattnet och fylls |
| Bagarstugan | Stången låg framför brödkakorna, ovanför hålen, både på tomten och inne i dörren | stör | Kakorna är trädda på den: den går in i hålet och kommer ut bakom |
| Åkern och ängen | Lien svingades åt vänster med bladet åt höger, så att ryggen gick först och spetsen pekade in i hens egna ben | stör | Bladet ligger åt vänster, med spetsen först och eggen inåt, och går i en båge längs marken. Tillbaka lyfts det över stubben |
| Bygget | Hantlangaren sågade med bågsågen upp och ner: tänderna pekade mot himlen, en bit ovanför plankan | stör | Tänderna går i plankan på sågbocken, och den andra handen håller i den |

![Brunnen, lien, brödet och bågsågen, förut och nu](arbetet/del4.jpg)

Sett i spelet i båda lägren: brunnen i varje bildruta av varvet, också i en backe, lien på åkern och på ängen, bågsågen vid ett bygge, fogsvansen vid snickarboden och klingan i sågboden. Bara sett på ark, bildruta för bildruta i båda lägren: yxan, klyvyxan, köttyxan, spaden, hackorna, hammaren, spettet, räfsan och högaffeln. De var rätt vända. Lien och sågen finns bara ritade från sidan när någon arbetar med dem, och någon skära finns inte i spelet. När brödet ritades om fick bagarstugans tak ett annat slumpat mönster av tegel och mossa. Annars är huset sig likt.

### Hagarna i siffror

Fem minuter i varje hage: hur stor del av bildrutorna ett djur är utanför gärdsgården, och hur ofta det står på något (ett kar, en hög, en trappa eller en stolpe). `Arbetsprov.tscn -- --hagar=300 --lager=torpet` räknar.

| Hage | Utanför, före | Som längst ut | På något, före | Utanför, nu | På något, nu |
|---|---|---|---|---|---|
| Gåshagen, Torpet | 25,4 % | 33 px | 42,4 % | 0 | 0,3 % |
| Gåshagen, Storgården | 18,1 % | 32 px | 38,1 % | 0 | 0 |
| Grisstian, Torpet | 13,3 % | 27 px | 13,7 % | 0 | 0 |
| Grisstian, Storgården | 12,3 % | 22 px | 12,1 % | 0 | 0 |
| Fårhagen, Torpet | 8,5 % | 18 px | 14,5 % | 0 | 0 |
| Fårhagen, Storgården | 7,9 % | 18 px | 14,5 % | 0 | 0 |
| Hönshuset, båda | 4,0 % | 10 px | 81,8 % | 0 | 0 |
| Slakteriet, Torpet | 2,8 % | 9 px | 46,0 % | 0 | 0 |
| Slakteriet, Storgården | 2,4 % | 9 px | 42,3 % | 0 | 0 |
| Ladugården, Torpet | 0 | – | 59,9 % | 0 | 0 |
| Ladugården, Storgården | 0 | – | 59,4 % | 0 | 0 |

### Vad jag har tittat på, och hur

Figurerna rör sig tolv bilder i sekunden. Första gången jag gick igenom husen den här omgången tittade jag på varannan av dem, och missade de flesta av de sista raderna i tabellen. Därför gjordes allt om.

- **Varje bild, tre sekunder i följd**, i båda lägren, på plan mark i dagsljus: alla tjugoen husen med någon som arbetar synligt, vid vart och ett av deras arbetsställen, och brunnen, fiskaren vid sin bod, handlaren och vedkastaren. Bagarens varv är längre än så och är sett i var fjärde bild.
- **Tio bilder i sekunden, fyra sekunder i följd**, i en vanlig match: skogshuggaren, fiskaren och skrotsamlaren i båda lägren, bygget i båda lägren (grunden, stommen och stegen), Storgårdens måltid, och på Torpet måltiden, stenröjaren, bonden, slåttern, bärplockaren och dörrarna. Den som trampar en stig är sedd i Putsprov.
- **Varje bildruta på ark, utan hus omkring** (`konstark.py`): alla rörelser där någon svingar, sticker eller skjuter ett redskap, i båda lägren. Det var så de sista felen med redskapen syntes: i spelet är en bildruta en tolftedels sekund, och den går lätt förbi.
- **Bara i glesare bildserier** (tre till åtta bilder): husen i backe, när de väntar på råvara och när de är tagna, slipstenen i backe åt alla håll, Lillstugan, logen och hundkojan.
- **Bara i förbifarten:** bärarna, och rivningen, där ingen arbetar: huset tas ner av sig självt.
- **Inte sett igen i den här omgången:** arbetet om natten, och hus som står tomma.

Provscenen lade in högst två av varje vara i husen, och uppfinnaren och maskinisten behöver tre och fyra. De stod alltså och väntade i mina första bildserier. Den lägger in så många som omgången tar nu.

### Det som inte är som jag vill ha det

- I kartans allra brantaste backe tränger korna ihop sig vid silon, och kon som mjölkas står med fötterna på nedersta trappsteget.
- I samma backe står bagaren och sågaren på flera lådor på varandra. Det är med flit, men det är nätt och jämnt.
- I de tätaste hallonsnåren syns plockaren bara delvis (siffrorna står ovan). På en ruta med bara ett fritt ställe står hen kvar där hela tiden.
- Bryggarens paddel når näsan i någon enstaka bildruta, och hammaren går framför mössan på smeden på Torpet och framför kepsskärmen på maskinisten när den är som högst.
- Den som reser sig från bänken vid kaffet går framför knäna på dem som sitter kvar.

## Allt arbete som syns

Klockan är hur länge en omgång tar i simuleringen. Arbetet syns hela den tiden.

| Hus | Vem | Vad man ser | Rör sig på huset | Klocka | Hörs |
|---|---|---|---|---|---|
| Skogshuggarkojan | skogshuggare | fäller, kapar och bär hem, i skogen | trädet faller | 20 s | yxa, såg |
| Sågboden | sågare | skjuter stocken åt höger mot klingan | klingan, stocken, sågspånet | 20 s | klingan i trä |
| Vedboden | vedhuggare | klyver på kubben, vänd åt vänster | klabben | 20 s | yxa |
| Stenröjarboden | stenröjare | bänder loss sten på berget | stenarna minskar | 25 s | hacka |
| Brunnen | vattenbärare | drar i stången bakom karet | hinken och stången | 10 s | plask |
| Åkern | bonde | sår, gräver och skördar på åkern | säden växer och tas | 25 s | spade, lie |
| Kvarnen | mjölnare | häller säd i ett kar, knyter till säcken | vingarna | 12 s | kvarnen |
| Bagarstugan | bagare | degen in i ugnen på spaden, brödet ut och på pallen | elden, röken | 18 s | brödspaden |
| Rosteriet (Torpet) | rostare | vevar trumman | veven | 18 s | kaffepannan |
| Ängen | slåtterkarl | slår gräset med lien och krattar | gräset | 25 s | lie, kratta |
| Hönshuset | hönsvakterska | strör säd åt hönsen | hönsen | 30, 20 s | hönsen |
| Gåshagen | gåsvaktare | strör säd åt gässen | gässen | 45 s | gässen |
| Grisstian | grisskötare | tömmer hinken åt grisarna | grisarna | 30 s | grisarna |
| Ladugården | ladugårdspiga | mjölkar | korna | 30, 90 s | mjölkstrålen, korna |
| Fårhagen | faraherde | klipper ett får | fåren | 40 s | saxen, fåren |
| Fiskeboden | fiskare | metar vid vattnet | flötet, ringarna | 20 s | plask |
| Bärplockarstugan | bärplockare | plockar i buskarna | bären minskar | 25 s | – |
| Köket | kokerska | rör i grytan till vänster | sleven, elden | 30 s | sleven |
| Slakteriet | slaktare | hugger köttet på blocket i porten, rakar i röktunnan | röken | 30 s | en lättare yxa, rakan |
| Bryggstugan | bryggare | rör i karet med paddeln | paddeln | 35, 30 s | paddeln |
| Skrotboden | skrotsamlare | letar med magneten i skrothögen på kartan | högen minskar | 25 s | järn mot magneten |
| Smedjan | smed | slår på städet, drar bälgen, slipar en yxa | järnet, bälgen, slipstenen, elden, gnistorna | 25, 20 s | städet, bälgen, slipstenen |
| Snickarboden | snickare | hyvlar vid bänken, sågar vid bocken | hyveln, sågen | 30, 20 s | hyveln, sågen |
| Stickstugan | stickerska | stickar | stickorna | 30 s | stickorna |
| Garveriet | garvare | rör i karet, skakar vattnet ur skinnet | paddeln | 25 s | paddeln, skinnet |
| Uppfinnarverkstan (Torpet) | uppfinnare | skruvar, sitter på trampcykeln och driver slipstenen | trampan, slipstenen | 60, 75 s | skiftnyckeln, tramporna |
| Maskinhallen (Storgården) | maskinist | hamrar plåt, skruvar | gnistorna | 90, 60 s | hammaren, skiftnyckeln |
| Lanthandeln | handlare | står vid varorna och byter | – | – | – |
| Vedtraven | vedkastare | kastar ved på den som kommer | – | – | kastet |
| Kafferepet | de som äter | sitter på bänken med kopp | ångan ur pannan | – | koppar, pannan |
| Lillstugan, Logen | – | de går in och kommer ut som något annat | dörren | – | dörren |
| Bygget och stigen | hantlangare | hamrar, sågar, gräver, bär och trampar | huset, stegvis | – | slagen, i takt |
| Rivningen | – | huset tas ner bit för bit av sig självt | huset, stegvis | – | brak |
