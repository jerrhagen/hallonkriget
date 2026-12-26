# Arbetet vid husen (F43), 26 december 2026

Aron undrade om något ser konstigt eller ologiskt ut när folk arbetar. Det gjorde det. Här står allt arbete som syns i spelet, vad som var fel, hur illa det var och vad som är gjort åt det. De viktigaste rättningarna på ett ark: [före och efter](arbetet/ark.jpg).

**Så är det granskat.** Varje hus i båda lägren och i alla utseenden är fotat i bildserier medan simuleringen kör, på nära håll (`tools/arbetsark.py`, scenen `Arbetsprov`), och jag har tittat på bilderna själv. Dessutom:

- när huset väntar på råvara, när det står tomt och när grannen har tagit det
- om natten, och i en backe som lutar i sidled och framåt
- arbetet ute på kartan (`Putsprov`), bygget och rivningen (`Vyprov`), och folk i dörrarna (`tools/husark.py`)
- i en vanlig match på det avstånd man spelar

Ljuden är kontrollerade hus för hus mot en lista över vad som spelas och när, och på nivå och spektrum. **Ingen har lyssnat på dem.** Det får Aron göra i filmerna. I tre av klippen är ljudet jämfört med bilden: slaget hörs i samma bildruta som smedens hammare, vedhuggarens yxa och slaktarens yxa tar.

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

De sju nya ljuden är gjorda av inspelningar som redan fanns i repot. **Ingen har lyssnat på dem än.** Jag har kontrollerat hur ofta de kommer (sleven 15 gånger på 14 sekunder, paddeln 8, brödspaden 3), hur starka de är och hur de ser ut i spektrum.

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
| Kvarnen | mjölnare | häller i säd, trycker ihop säcken | vingarna | 12 s | kvarnen |
| Bagarstugan | bagare | spaden in i ugnen till vänster | elden, röken | 18 s | brödspaden |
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
| Slakteriet | slaktare | hackar på blocket i porten, rakar i röktunnan | röken | 30 s | en lättare yxa, rakan |
| Bryggstugan | bryggare | rör i karet med paddeln | paddeln | 35, 30 s | paddeln |
| Skrotboden | skrotsamlare | plockar i skrothögen på kartan | högen minskar | 25 s | hacka, sten |
| Smedjan | smed | slår på städet, drar bälgen, slipar | järnet, bälgen, slipstenen, elden, gnistorna | 25, 20 s | städet, bälgen, slipstenen |
| Snickarboden | snickare | hyvlar vid bänken, sågar vid bocken | hyveln, sågen | 30, 20 s | hyveln, sågen |
| Stickstugan | stickerska | stickar | stickorna | 30 s | stickorna |
| Garveriet | garvare | rör i karet, vänder skinnet | paddeln | 25 s | paddeln, skinnet |
| Uppfinnarverkstan (Torpet) | uppfinnare | skruvar, trampar hjulet | tramphjulet | 60, 75 s | skiftnyckeln, tramporna |
| Maskinhallen (Storgården) | maskinist | hamrar plåt, skruvar | gnistorna | 90, 60 s | hammaren, skiftnyckeln |
| Lanthandeln | handlare | står vid varorna och byter | – | – | – |
| Vedtraven | vedkastare | kastar ved på den som kommer | – | – | kastet |
| Kafferepet | de som äter | sitter på bänken med kopp | ångan ur pannan | – | koppar, pannan |
| Lillstugan, Logen | – | de går in och kommer ut som något annat | dörren | – | dörren |
| Bygget, rivningen, stigen | hantlangare | hamrar, sågar, gräver, bär och trampar | huset, stegvis | – | slagen, i takt |
