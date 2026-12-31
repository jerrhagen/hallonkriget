# Husen och landskapet, 31 december 2026

En sista genomgång av hur gården ser ut, bild för bild, efter sådant som Aron brukar hitta: en skugga på fel ställe, en sak som hänger i luften, en dörr som ligger fel. Jag har sett alla hus i alla utseenden på båda gårdarna, i alla lägen, på plan mark och i backe, och sedan kartorna, platserna, vädret och ljuset.

Tolv fel är rättade. Det som är kvar står längre ner, och inget av det märks utan att man letar.

*Ofta* betyder att det syns i en vanlig match. *Ibland* att det syns på vissa hus, i vissa backar eller på natten. *Letar* att man måste zooma in och veta var man ska titta.

## Rättat, det som syns mest först

| Vad som var fel | Hur ofta | Nu | Så ser man det | Bild |
|---|---|---|---|---|
| **Pappret över hela spelet hade skarvar.** Papperstexturen läggs i rutor om 512 bildpunkter över skärmen, och kanterna passade inte ihop. Det blev raka streck tvärs över kartan, tydligast på det tomma pappret utanför skogen: upp till 8 steg av 255 i ljushet, mot högst 3 på andra ställen | ofta, svagt | Skarven är 1,8 steg och syns inte | `Vyprov.tscn -- --karta=grannarna --vyer=2,62,0.6` | [bild](bilder/papper.jpg) (kontrasten är uppskruvad) |
| **Lösa skuggor vid husknuten.** Hinkar, lådor, stövlar och ogräs som bara finns i husens andra utseenden kunde få sin skugga en bit bort, som om de svävade. I en backe hängde de också i luften. Det gällde 27 utseenden, bland annat boden, fiskeboden, åkern, bagarstugan, bryggstugan, slakteriet och smedjan | ofta | Var sak har sin egen fot, sin egen skugga och sin egen höjd i backen | `husark.py boden --mark plan,sidled --lagen stangd` | [bild](bilder/losa_skuggor.jpg) |
| **Fågelskrämman på åkern och halmgubben vid logen hade ingen skugga** | ofta | De har en | `husark.py akern logen --skugga` | [bild](bilder/fagelskramman.jpg) |
| **Lyktan på kvarnen hängde mitt i vingarna** | ofta, om natten | Den hänger vid mjölbodens dörr | `husark.py kvarnen --mark plan --lagen natt` | [bild](bilder/kvarnens_lykta.jpg) |
| **Maskinhallen var mörk om natten**, fast det arbetades i den | ibland | Två fönster lyser och en lykta hänger vid porten | `husark.py maskinhallen --mark plan --lagen natt` | [bild](bilder/maskinhallen_natt.jpg) |
| **Kvarnen byggdes med en ensam vinge** som stack ut i luften innan det fanns något att fästa den i. Sågboden visade sin klinga under bygget, tappade den och fick den sedan igen | ibland | Vingarna och klingan kommer när huset är klart | `husark.py kvarnen sagboden --mark plan --lagen bygge80` | [bild](bilder/kvarnen_byggs.jpg) |
| **Lådan hängde mitt på väggen** bredvid porten till ett öppet hus när backen gick uppåt åt sidan (logen) | ibland | Den står vid väggens fot | `husark.py logen --mark sidled --lagen stangd` | [bild](bilder/saker_i_backe.jpg) |
| **Låga saker kastade en skugga som en hög låda:** stensläden, plogen, hundens skål och skon | ibland | Skuggan är så låg som saken är | `husark.py stenrojarboden akern hundkojan --skugga` | [bild](bilder/platta_saker.jpg) |
| **Skuggorna på dammens vatten hade en kant som en trappa** på håll, likaså på den nötta marken framför husen | ibland | Kanten är mjuk | `Stridsprov.tscn -- --visa=platser --zoom=0.8 --vimpel=0,1,-,0` | [bild](bilder/dammen.jpg) |
| **Kvastarna vid lanthandeln stod rakt upp i luften:** tunnan de står i saknades i ett av utseendena | ibland | Tunnan är tillbaka | `husark.py lanthandeln --mark plan --lagen stangd` | [bild](bilder/kvastarna.jpg) |
| **Hyvelspånen vid snickarboden låg på trappan i en backe**, tvärs över stenarna | ibland | De ligger under sågbocken, bredvid trappan | `husark.py snickarboden --mark sidled --lagen stangd` | [bild](bilder/hyvelspan.jpg) |
| **Den borttappade stöveln i gräset var halvt så hög som en dörr** | letar | Den är ungefär 60 % så stor | `husark.py --mark plan` (bakom stenröjarboden och skogshuggarkojan) | [bild](bilder/stoveln.jpg) |

`husark.py` körs med `python3 tools/husark.py …`, och scenerna med `$GODOT --path game res://Scenes/…` som i `CLAUDE.md`.

## Kvar, för den som vill ta upp det

Ingenting här är rättat. Det är sådant som syns bara om man letar, eller som är större än en sista dag räcker till.

- **Varor framför dörren när lagret är fullt.** Cyklarna täcker en del av lanthandelns dörr, och katapulterna en del av uppfinnarverkstans port. `husark.py lanthandeln uppfinnarverkstan --lagen fullt`. Platserna står som `c.vara` i husets fil i `art/buildings`: flytta de två sista ett steg åt sidan.
- **Kaffeträdet kastar ingen skugga förrän kafferepet är nästan klart.** `husark.py kafferepet --lagen bygge80`. Skuggan följer bygget, men trädet står där från början.
- **Gårdsplanen framför mangårdsbyggnaden har en skarp kant i gruset**, och om natten slutar ljuset på väggen lika tvärt. `husark.py mangardsbyggnaden --lagen stangd,natt`.
- **Vattnet i tråget lutar med backen.** Vattentråget vid ladugården följer marken som ett staket gör. Det syns bara i den brantaste backen. `husark.py ladugarden --mark sidled --lagen stangd`.
- **Hundkojans kedja når inte fram till stolpen i en backe.** `husark.py hundkojan --mark sidled --lagen stangd`.
- **Några småstenar och en buskgren vid bärplockarstugan har ingen skugga.** `husark.py barplockarstugan --skugga`.
- **Uppfinnarverkstans skopa står färdig redan när taket bara är reglar**, och har ingenting under sig. Den är ritad så med flit (`frame` i `art/buildings/uppfinnarverkstan.py`). `husark.py uppfinnarverkstan --lagen bygge55`.
- **En cykel som vänder på stället lämnar en liten ring i gruset.** `Viltprov.tscn -- --visa=hjulspar`.
- **Den steniga marken har raka sidor på Grannarna.** Det är kartans rutor som syns. `Vyprov.tscn -- --karta=grannarna --spola=0 --vyer=70,20,0.5`. Det ändras i kartans fil, och då måste kartan mätas om.

## Sett utan anmärkning

**Husen, alla utseenden på båda gårdarna** (146 bilder i varje läge):

- Dörrar, portar och fönster ligger i rätt ordning, stängda, på glänt och öppna, och den som går in kommer in genom dörren.
- Varorna i bilden syns bara när huset har dem. Bagarstugans bröd hänger inte framme när brödet är slut.
- De andra husens fönster och lyktor om natten, röken ur skorstenarna, tagna hus, byggen och rivningar.
- Stenfot, trappor, öppna skjul och hagar i backe åt sidan, framåt och bakåt.
- Skuggornas håll och längd klockan 9, 12, 16 och 20.

**Gårdarna i helhet:** Grannarna, Slätten, Skogstjärnen, Myrbacken och Hallonbacken, på dagen och en del av dem klockan 6, 20 och 23 och i regn. Tio hus i Myrbackens brantaste sluttning, i sol och regn. Stigarna går fram till dörrarna, och varuhögarna står bredvid dem.

**Platserna:** kvarndammen (utom kanten ovan), hållplatsen, dansbanan och jakttornet, med och utan vimpel, medan den hissas och med skuggor klockan 12 och 16.

**Landskapet:** kartans kanter och skogen utanför, vatten, strand, vass och näckrosor, sex fiskare runt en tjärn (ringarna ligger bakom vassen), berg och backar, stigar, grusgångar och landsvägen med diken, stenmurar, hallonsnåret, säden, ängen och åkrarna när folk går igenom dem, hjulspår och trampat gräs, regn och pölar, molnens skuggor och morgondiset. Det finns inga broar på kartorna.

## Mätt

| Mätning | Svar |
|---|---|
| `python3 art/ordning.py` | Allt ligger i rätt ordning på 37 hus |
| `python3 art/varuprov.py` | Varje vara i bilderna hör till ett lager i huset |
| `python3 tools/bildformat.py --kontrollera` | inget att anmärka |
| `python3 tools/lasbarhet.py` | Folket syns mot marken minst 91 % så bra som mitt på dagen i alla sju ljusen, och den som syns sämst minst 90 % |
| `python3 tools/siktkant.py` | Det osedda ändrar marken 14 till 18 steg och ett moln 1 till 9. Skillnaden mellan dem är 11 till 14 steg, där 2 nätt och jämnt syns |
