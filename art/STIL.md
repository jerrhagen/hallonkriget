# Stilguide för husen och figurerna

Figurerna har ett eget avsnitt sist. Så här ritas Hallonkrigets byggnader. Läs den här filen och titta på `art/kontaktark.jpg` (husen) och `art/kit/provkarta.jpg` (alla väggar, tak och småsaker). Förebilden i kod är `art/buildings/stugan.py`, `logen.py`, `snickarboden.py`, `vedboden.py` och `honshuset.py`.

Känslan: en svensk bilderboksgård 1958. Bläck och akvarell, allt lite snett, och någon har just gått ifrån det de höll på med. Egna motiv: kopiera inte figurer, kompositioner eller kännetecken från någon annans bilderböcker.

## Lägg till en byggnad

1. Skriv `art/buildings/<id>.py`. `<id>` är samma som i `data/buildings.json`. `render.py` hittar filen själv; det finns ingen lista att uppdatera.

   ```python
   """Smedjan, 2×2: vad man ska se på huset, i en mening."""
   from kit import *

   ONLY_2X = True


   def draw(faction: str, frame: bool):
       c = Sheet(2, 2, over=70, seed=512, faction=faction, frame=frame)   # rutor, pixlar ovanför, eget frö
       b = c.height
       y = b - 60                                   # framväggens fot
       c.ground(128, y + 12, 122, 38)               # gårdsplanen först
       house = House(x=54, y=y, w=128, d=84, wall=72, rise=56, form="gavel",
                     walls={"torpet": "sten", "storgarden": "puts"}, roof={"torpet": "torv", "storgarden": "plat"},
                     openings=[Gate(86, 54, 54, leaves=2), Window(26, 28, 20, 22)],
                     chimneys=[Chimney(0.6, w=20, h=30, kind="sten", lean={"torpet": -4, "storgarden": 0})])
       house.render(c)                              # färdig eller stomme, efter vad arket säger
       if frame:
           site_clutter(c)                          # virke, sågbock och hink
           return c
       props.grindstone(c, 214, b - 18)             # sakerna som säger vad huset är till för
       return c


   def build() -> dict[str, str]:
       return variants("smedjan", draw)             # factions=("torpet",) om bara ett läger har huset
   ```

2. `python art/render.py buildings.smedjan` skriver `game/art/buildings/smedjan_<lager>.png` (huset och sakerna som ett ark av bitar), `…_mark.png` (det som ligger på marken), `…_stomme.png`, `…_tid.png` (tidkartan över bygget) och `…_delar.png` (det som rör sig).
3. `python art/kontaktark.py smedjan` skriver `art/out/kontaktark.jpg` (incheckas inte). Läs bilden. Rita om. De flesta hus behöver tre–fem varv.
4. Kör Godots import så att `.import`-filerna skapas (kommandot står i `CLAUDE.md`), och `python art/render.py buildings.smedjan` en gång till: den slår på mipmaps i dem. Bilderna får inte ändras av den andra körningen på samma dator.
5. Checka in modulen, 2×-bilderna och deras `.import`-filer. Checka inte in andras bilder: olika datorer ger olika byte. `art/kontaktark.jpg` uppdateras bara av den som slår ihop, annars krockar den i varje gren.

Behöver du en sak som inte finns, skriv den i din egen modul med `props.Pen` och `@props.prop`. Flytta den till `art/kit/props.py` först när två hus vill ha den. Ändra inte utseendet på befintliga funktioner i kitet i en byggnadsgren: då ändras alla andras hus.

## Bilden

- **Skala:** 128 px per ruta i koden (1×), renderat i 2× (256 px per ruta), visat som 64 px per ruta vid normal zoom. Allt i koden är i 1×.
- **Storlek:** bredden är exakt fotavtryckets bredd, `rutor × 128`. Höjden är fotavtryckets höjd plus `over`. Fotavtrycket är de nedersta pixlarna; taket får sticka upp ovanför. Ingenting får klippas mot en kant utom gårdsplanen nertill.
- **Dörren:** dörrutan är rutan under byggnaden, kolumn `bredd // 2` räknat från 0 (`Building.EntranceFor`). Mitten står i `c.door_x`: x = 64 för 1×1, **192 för 2×2 (alltså högra halvan)** och 192 för 3×3. Lägg dörren eller porten så nära den som huset tillåter, minst inom samma kolumn, och håll vägen från dörren till bildens nederkant fri. `c.ground` trampar upp gången.
- **Framväggens fot** (`y`) ligger ungefär 42 px över nederkanten för 1×1, 60 för 2×2 och 85–98 för 3×3. Där framför ligger gårdsplanen med bråten.

## Perspektivet

Snett framifrån och ovanifrån, utan perspektivförkortning. Ett steg bakåt går 0,34 åt höger och 0,94 uppåt; höjder går rakt upp. Alla hus visar framväggen, högra sidan i skugga och hela taket. `House` räknar ut det; ge måtten i `w` (bredd), `d` (djup), `wall` (vägghöjd) och `rise` (takets resning).

| `form` | Passar till |
| --- | --- |
| `gavel` | Bodar, lador, verkstäder. Båda takfallen syns |
| `langsida` | Bostäder och långa längor. Håll `rise` minst 0,55 × `d`, annars blir taket platt |
| `pulpet` | Öppna skjul. Taket lutar mot betraktaren |
| `halvtak_v`, `halvtak_h` | Tillbyggen till vänster eller höger om ett större hus |

Riktmärken: dörr 26 × 52, port 58–82 bred, fönster 22–30 × 24–35. Folket är runt 60 px högt med mössan. Vägghöjd 50 (1×1), 72 (2×2), 86–104 (3×3).

Bygg ihop flera `House` till ett hus: rita det som ligger bakom eller till vänster först. Ett tillbygge på 2×2 och 3×3 ger mer gård än ett större huvudhus. `Porch(house, u)` är farstukvisten; rita den efter huset.

## Linje, färg och ljus

- **Bläck:** varmt svartbrunt (`blck`), aldrig rent svart. Konturer 1,3–1,6 px, delar 0,9–1,2, ådring och skrafferingar 0,4–0,7. Linjen darrar och ändrar tjocklek; `ink` och `fill` gör det.
- **Akvarell:** färgen är genomskinlig på papper, flammar och glider någon pixel utanför linjen. Stora ytor målas med `patch_color` eller `wash`, små med `fill`. Lägg flera närliggande pigment, inte en jämn färg.
- **Skugga:** `shade` mörknar det som ligger under. Ljuset kommer uppifrån vänster: högra sidan och högra takfallet är mörkare, takfoten kastar skugga på väggen, huset kastar skugga åt höger.
- **Skevhet:** hela huset vrids av samma mjuka brus (`c.warp`), så fönster och bräder följer med. Rita därför på huset genom `house.front()`, `house.side()` och `house.slopes()` och deras `.at(u, v)`, inte med egna koordinater. Nocken hänger, skorstenen lutar.
- **Palett:** färger tas ur `art/palette.json` med namn. Falurött, knutvitt, mossgrönt, halmgult, grått trä, granit, tegel. Klara färger bara som små prickar: pelargoner, tvätt, en emaljhink.
- **Det som växer ihop har en enda kontur.** En stam och dess grenar ritas var för sig med `limb` (svglib), men först läggs bläcket runt alla delarna, ungefär dubbelt så brett, och sedan all färg ovanpå. Då syns linjen bara runt hela trädet. Dras varje gren med sin egen kontur (`ribbon`, `fill`) blir det skarvar tvärs över stammen, och på telefonen går det att zooma in så nära att de syns. Färgen underst ska vara täckande och ha barkens ton, inte papperets, annars lyser det i kanten. Se `_trunk` i `buildings/kafferepet.py` och `_ek` i `terrain/lovtrad.py`.

## Lägren

Samma beskrivning ger båda. Skillnaden sitter i `art/kit/factions.py`; skriv `{"torpet": …, "storgarden": …}` där huset ska skilja sig, och `if c.torpet:` runt bråte som bara hör hemma på ena stället.

| | Torpet | Storgården |
| --- | --- | --- |
| Väggar | Falurött, flagnat nertill, någon omålad bräda | Vitt, helt |
| Tak | Lertegel, spån, bräder, halm, torv | Skiffergrått tegel, plåt |
| Knutar och foder | Vita | Grå knutar, vita foder |
| Dörrar | Grönt, blått eller grått, slitet | Gråblått |
| Form | Lutar, nocken hänger, lappat | Rakt, men fortfarande handritat |
| Runt huset | Bråte, ogräs, lagningar, blommor | Få saker, hela och uppställda |

Storgården ska inte bli tråkig. Den har färre saker, men de som finns är lika omsorgsfullt ritade.

## Vad huset är till för

Man ska se det utan skylt, i normal zoom. Välj **en** stor sak som syns i siluetten eller i en öppen port (veden i vedboden, hyvelbänken, höet i logen, hönsen), och tre–fem små runt om som berättar samma sak. Öppna portar är bäst: `Gate(..., leaves=2, inside=fn)` ritar mörkret och låter `fn(c, s, u0, u1, v0, v1)` ställa saker där inne.

Hus med samma form skiljs åt av takets färg och material, tillbygget och den stora saken. Kontrollera mot grannarna på kontaktarket.

**Bråte:** 1×1 har två–fyra saker, 2×2 fem–åtta, 3×3 åtta–fjorton på Torpet och ungefär två tredjedelar på Storgården. Ställ dem i grupper mot väggar och hörn, inte utspridda med jämna mellanrum. Sakerna står på marken: de längre ner i bilden ritas sist.

## Stomme och byggplats

`draw(faction, True)` ger stommen. `House.draw_frame` ritar grund, stolpar, takstolar och läkt i husets egen form. Byggnader som inte är hus (brunnen, hundkojan, en hage) ritar sin egen stomme med `ribbon(c, [a, b], 5, "nytt_tra")` och `site_clutter(c)`. Rita gärna in en sak från det färdiga huset i stommen, på samma plats, så att man ser vad det ska bli. Innan stommen finns ligger `byggplats_<n>x<n>.png` på tomten.

Hagar ritas med `props.fence_line(c, a, b)`: de bakre sidorna före djuren, de främre efter.

## Bitarna

Marken i spelet är kuperad, och tomten planas inte i bild. Huset står vågrätt på en egen stenfot (`game/View/HouseStand.cs`, stenen i `art/terrain/husfot.py`), och allt annat på tomten står på marken just där det står. Därför delas varje bild i bitar av fyra slag (`art/kit/bitar.py`):

- **hus**: ett hus med allt som sitter på det. Har tomten två hus får vart och ett sin egen grund på sin egen höjd.
- **sak**: en tunna, en vedstapel, ett staket. En smal sak står på en punkt, en bred (över 34 px) följer marken i sidled.
- **mark**: gårdsplanen, skuggorna, mattan i en hage. En mjuk bild för sig i 1×, som husets alla utseenden och stommen delar på.
- **mot** (`c.bit("sak", (x0, y), (x1, y), mot=True)`): en sak som leder upp till ett hus, som hönsens trappa. Foten står på marken och överänden följer huset, så att den lutar mer eller mindre i en backe i stället för att släppa.

Kitets hus, `props` och stängslen vet själva vad de är. Det som en modul ritar för hand hör till huset när det hamnar på det, och är annars en sak för sig. Ska det vara något annat säger man det:

```python
with c.bit("mark"): ...                       # en ramp, spill, en fläck
with c.bit("sak", (x0, y), (x1, y)): ...      # något brett som står från x0 till x1
with c.hus("kvarn", fot=[(a, b)]): ...        # allt i blocket är ett hus, med väggens fot från a till b
with c.hus("bord", fot=ben, lutar=True): ...  # byggs som ett hus men har ingen grund: långbordet
```

- `python art/bitprov.py kvarnen` visar bitarna i var sin färg. Titta på den när du har ritat ett hus: det som hör till väggen (en stege, en hylla, en skylt) ska ha husets färg, annars blir det kvar på marken när huset står högre.
- Rita inte en trappa som slutar i luften, och ingen egen hög sockel: foten och trappstenarna vid dörren läggs dit av spelet där de behövs. Ett öppet skjul (`Gate(leaves=0)`) får ingen trappa: det står med öppningen i marknivå. En port man kör in genom gör detsamma med `infart=True`.
- I spelet, i den brantaste backen: `Vyprov --backe=kvarnen` (`CLAUDE.md`).

### Varor

Det som ser ut som en vara ska vara en: bröden på stången är de bröd som finns, och är det slut är stången tom. Den som ritar säger vilken vara det är, i vilket av husets lager och för hur många den syns:

```python
for i in range(4):
    with c.vara("knackebrod", "ut", i + 1): ...    # det tredje brödet syns när det finns minst tre
with c.vara("brador", "arbete"): ...               # stocken i sågen, medan någon sågar bräder
```

Lagren är `in` och `ut`, `forrad` för stugan och boden, och `arbete` för det som är halvfärdigt. Rita ett drag i taget från ett och uppåt, högst fem, och rita det som finns bakom också: den tomma hyllan, stången, korgens botten. Varan får en egen bild i arket (`varor` i `husmatt.json`), och spelet lägger det som inte ryms i högen vid dörren (`BuildingView`, `HouseArt.Room`). Ligger varan löst på marken ska den inte ritas alls, för där visar högarna vad som finns. Hinkar är tomma. `props.basket` tar varan som argument, och `logs` och `leaning_boards` lagret.

`python3 art/varuprov.py` listar varorna i alla hus och säger till om någon ligger framför en dörr eller hör till fel hus, och `python3 art/varuprov.py ut.png smedjan` ritar huset tomt och fullt. I spelet: `python3 tools/husark.py --lagen stangd,tva,fullt`.

### Skuggan

Slagskuggan målas aldrig i bilden: spelet räknar den ur solen (`game/View/Shadows.cs`). En sak mäts ur sin egen bild av `art/kit/kast.py` när huset renderas, och blir några skivor (`kast` i `husmatt.json`). Rita det som är runt med foten i mitten av bottnen, som `Pen` gör, så läggs skivan runt den. Husens väggar och tak känner spelet redan, men ett hus som står på stenar, på en bock eller på ett annat tak måste säga hur högt: `House(..., shadow=False, upp=lift)`. Det som sticker upp ur ett hus eller står utanför dess väggar, som bakugnen och silon, säger ritkoden själv med `c.kast(x0, x1, y, hog)` eller `c.kast_pa_taket`. Den lilla mjuka fläcken under en sak (`Pen.shadow`) är där den möter marken och ska vara kvar.

### Vad som ligger framför vad

Ordningen du ritar i är ordningen i spelet. Varje drag får ett nummer när det läggs på (`Drag` i `art/kit/bitar.py`), och bitarna och de rörliga delarna behåller den ordningen. Det som ritas efter en dörr ligger framför dörren, också när den svänger ut.

- **En öppen dörr** ligger framför väggen och fönstren bredvid, men bakom takfoten, farstutaket och markisen. Rita taket efter väggen, så blir det så av sig självt.
- **Portblad som står öppna** (`Gate` med `leaves`) läggs på sist på väggen (`c.sist()`), efter alla fönster.
- **Lappen.** Det som är målat framför en rörlig del, i samma bit, räknas ut av `art/kit/framfor.py`: delen förs genom hela sin rörelse, och det som då skymmer den blir en liten bild bredvid delen i `_delar.png` (`lapp` i `husmatt.json`). Är det en annan bit står dess nummer i `bakom`. Spelet gömmer delen där (`game/Shaders/bakom.gdshaderinc`). Golvet i en farstu räknas aldrig som framför.
- **`python3 art/ordning.py`** säger till när något ligger fel: drag i fel ordning, ett fönster på ett portblad, en sak i luften eller ett ark som inte är omritat. Kör den när ett hus har ändrats. `--ark ut.png` visar varje del som har något framför sig.
- **`python3 tools/husark.py`** fotar alla hus i spelet, med dörren stängd, på glänt och öppen, medan någon går in, om natten, taget, med tomma och fulla lager och under bygget. `--skugga` visar skuggorna klockan 9, 12, 16 och 20.

## Det som rör sig

Ett hus i spelet står inte still. Det som ska röra sig ritas i husets modul, på sin plats, men i ett block:

```python
with c.part("klinga", (bx, by), "snurr", "arbete", varv=0.5):    # namn, fäste, rörelse, när
    blade(c, bx, by, r=27)
c.kalla("span", (bx + 6, by))                                    # här sprutar det spån när någon arbetar
```

I en sak med `Pen` heter det `p.part(...)` och fästet står i sakens egna mått. Blocket hamnar i `<hus>_delar.png` i stället för i husets bild, och `husmatt.json` säger var det sitter. `HousePart.cs` rör det. Rita det som finns bakom delen också: bakom dörren är det mörkt.

| Rörelse | Vad | Mått |
| --- | --- | --- |
| `hang` | hänger i överkanten: tvätt, nät, korv | `styrka` |
| `vaj` | flagga i en stång; `at_hall=-1` om den är ritad åt vänster | `styrka` |
| `topp` | står på sin fot: buskar, trädkronor, klätterväxter, fågelskrämman | `styrka` |
| `pendel` | svänger kring fästet, i vinden eller i takt med arbetet | `grader`, `takt` |
| `snurr`, `vev`, `vindsnurr` | går runt; den sista bara när det blåser | `varv` (sekunder) |
| `gung`, `folj` | går ner och upp igen, vridet, eller rakt med lite lutning (`grader`); samma `takt` går i takt (brunnens vippa och hink) | `grader`, `dy`, `takt` |
| `skjut`, `gradda`, `blas`, `kast` | fram och tillbaka: stocken, brödspaden, bälgen, katapultens arm | `dx`, `grader`, `takt` |
| `glod` | glöd och eld: släckt när ingen eldar | |
| `flojel` | vindflöjel | |

När: `alltid`, `arbete` (någon är där och arbetar), `eld` (det eldas) eller `vila` med rörelsen `ligger` (syns bara när ingen är där: yxan i kubben). En del som någon håller i (`game/View/WorkPlaces.cs`) går i takt med handen och bara då. Källorna är `span`, `flis`, `gnistor`, `svets`, `anga`, `mjol`, `avgas`, `rok`, `bubblor`, `ringar`, `flugor`, `bin` och `fjaril`; `bord` betyder när det finns mat på bordet.

Dörren (`Door`) och stängda portar (`Gate(leaves=1)`) blir delar av sig själva. Bara den vid dörrutan öppnas; resten läggs tillbaka i bilden.

Vinden är en och samma för hela kartan: byarna går från vänster till höger. Formeln står i `game/Shaders/vind.gdshaderinc` och en gång till i `Wind.cs`; ändra båda.

## Bygget

Spelet bygger huset bit för bit ur två bilder, stommen och det färdiga huset, och en tidkarta (`<hus>_tid.png`) som säger när varje bildpunkt blir klar. Kartan ritas av samma kod som huset, en gång till och i platta färger, så ett nytt hus får sitt bygge utan extra arbete. Skedena är marken och grunden, stommen, takstolarna och läkten, väggarna (råa bräder, eller sten varv för varv), taket, skorstenen, dörrar och fönster, och till sist färgen från ena hörnet och sakerna på gården.

- `House` och `Porch` vet sin egen ordning. Takets sort avgör hur det läggs: pannor och spån rad för rad, halm och torv i breda varv, plåt och bräder våd för våd.
- Det som modulen ritar själv kommer sist, en sak i taget. En stor sak som hör till huset ska ha ett eget skede: `with c.skede(liv.TAK, 0.9):`, eller `with c.mura(liv.SKORSTEN, foten, toppen):` för det som växer nerifrån (bakugnen, silon, jättetunnan).
- Ett hus utan `House` (brunnen, mjölkpallen) växer nerifrån och upp.
- Stommen ritas utan bräder, tak och murar: de kommer ur den färdiga bilden.
- `python art/byggprov.py smedjan_torpet` visar bygget i tolv bilder i `art/out/byggprov.jpg`. Titta på det när du har ritat ett hus.

Stegen, ställningen, kransen, luckorna, högarna efter en rivning och fjärilarna finns i `art/liv/bilder.py`.

## Varianter

Ett hus man bygger flera av ska inte vara samma stämpel. `looks` i `kit/building.py` säger hur många utseenden huset har: ett för stugan och mangårdsbyggnaden, tre för dem man har flest av, två för resten. Varianterna heter `<hus>_b` och `<hus>_c` och ritas av samma modul med samma mått och samma stomme. Kitet ändrar takets ton, brädor och pannor, var lapparna sitter, dörrarnas färg och Torpets skorstenar, flyttar och byter kryddorna på gården (`KRYDDOR` i `props.py`) och ställer dit en eller två saker till. Det som säger vad huset är till för står kvar. En sak som är en del av en annan, som kvastarna i sin tunna, flyttas och byts bara tillsammans med den. Det som ställs dit extra (`props.krafs`) står alltid på sin egen fot, aldrig på det som råkar ligga bakom i bilden.

Husen spegelvänds inte: ljuset kommer uppifrån vänster i hela bilden, och på 2×2 sitter dörren i högra halvan.

I egen kod ger `c.annan("nyckel")` slumpen för varianten, eller `None` i grundutförandet. Använd aldrig husets vanliga slump till något som bara finns i en variant: då ändras grundbilden.

## Undvik

- Raka linjer, räta vinklar, spegelsymmetri och jämna mellanrum.
- Jämna färgytor utan ådring, toningar som ser datorgjorda ut, rent svart och rent vitt.
- Skyltar, text och symboler. Undantag: varor som i verkligheten hänger på väggen.
- Saker som svävar: allt ska ha skugga eller stå mot något.
- Ikonkänsla: en ensam sak mitt på en tom vägg.
- Samma bråte vid varje hus. Hink, tunna och ogräs är kryddor, inte svaret.
- Djur och folk som ser ut att arbeta: dem ritar spelet. Djur som hör till huset (hönsen) får finnas.
- Rök. Annat som ska röra sig ritas som en del, se Det som rör sig.

## Granskning

Läs kontaktarket och svara ärligt. Ett nej betyder ett varv till.

1. Normal zoom: ser man vad det är för hus, och går det inte att förväxla med något annat på arket?
2. Dubbel skala: finns det något roligt att hitta?
3. Håller det bredvid stugan och logen? Ser något ut som clipart, en ikon eller en platt låda?
4. Syns lägret direkt, utan att huset blir ett annat?
5. Ligger dörren i dörrutans kolumn, och är vägen dit fri?
6. Är något klippt mot bildkanten? Titta på vindskivor, skorsten, skugga och stolpar.
7. Syns dörrar och fönster under takfoten, eller har kvisten skymt dem?
8. Har stommen samma form och läge som det färdiga huset?
9. Är bitarna rätt (`art/bitprov.py`), och står huset bra i en backe?
10. Är proportionerna rimliga mot folket bredvid?

## Bra att veta om kitet

- `u` i öppningar är **mitten**, i pixlar från väggens vänsterkant; `v` är underkanten. På sidoväggen (`wall="side"`) är `u` djup, som trycks ihop till en tredjedel: ett fönster där behöver `w` 32–44.
- `Gate.leaves`: 0 öppning utan dörr, 1 stängd, 2 öppen, 3 halvöppen.
- Fönster högt på långsidans gavel hamnar bakom taket.
- Alla saker i `props` tar `(c, x, y, s=1, flip=1, rot=0)`, där (x, y) är foten. Slumpen beror på läget: flytta en sak en pixel och den ser lite annorlunda ut, men ingen annan sak ändras. Är du missnöjd med ett tak, byt `seed` på huset (`House(seed="b")`).
- `props.patch`, `boards_nailed`, `climber` och `roof_ladder` ritar på en yta: `house.front()` eller `house.slopes()[i][1]`. För `gavel` är fall 0 det vänstra och 1 det högra; för `langsida` är 1 det främre.
- `house.ridge(t)` ger en punkt på nocken, till flöjlar och fåglar. `house.smoke` är skorstenens mynning efter `draw`; `art/husmatt.py` läser den, så röken kommer av sig själv. Ritar huset sin egen skorsten, en hage eller en annan plats för den som arbetar, skriv måtten i `EGNA` i samma fil. Där står också `rutor` (fönster som huset har ritat för hand och som ska lysa om natten) och `krok` (var lyktan hänger, med bitens nummer sist), för ett hus som inte är ritat med `House` eller vars lykta annars hamnar illa.

# Figurerna

Folk, djur och maskiner hör till samma bok som husen. Koden står i `art/people/` och beskrivs i dess `README.md`; titta på `docs/stilprov/figurer-ritark.jpg` innan du ritar något nytt. Lånat hantverk, egna figurer: ingen ska gå att förväxla med någon annans bilderboksgubbe, och ingen är en trädgårdstomte. Röd bollnäsa och toppluva finns inte i spelet.

## Människorna

- **Kroppen:** fyra och ett halvt till fem huvuden hög, krum rygg, långa armar, stora händer och skor. Åtta kroppar finns: `MANNISKA`, `LANG`, `BRED`, `RUND`, `POJKE`, `STADIG`, `SMAL` och `GUMMA`, och gubbarna har var sin. Välj kroppen efter yrket: smeden bred, mjölnaren rund, slåtterkarlen lång.
- **Ansiktet:** varje yrke har ett eget i `ANSIKTEN`. Näsans form (`lang`, `krok`, `potatis`, `spets`, `upp`, `trubb`) och haka, kinder, bryn och skägg gör vem det är, inte hatten. Näsan har hudens färg. Ögonen är små prickar som sitter tätt, med lock och påse.
- **Kläderna** är från 1958 och använda: uppkavlade ärmar, lappade knän, snöre i stället för bälte, för stora stövlar, träskor. Byxbenen är för långa och lägger sig i veck. En liten sak berättar något: pennan bakom örat, plåstret, näsduken, tumstocken.

## Pysslingarna

Torpets folk bor under golvtiljorna och klär sig i det som ramlat ner. De är nyfikna och vänliga: som barn i för stora kläder, två och ett halvt huvud höga, med runda kinder, stora mörka ögon, mjuka öron, fräknar och en trubbig liten palsternacka till näsa. Skägg har de inte. De går barfota i tröjor av gamla strumpor, med ett snöre om magen.

- **Huvudbonaden hör till yrket och är något som blivit över:** en kotte på skogshuggaren, ett valnötsskal på stenröjaren, en kapsyl på bryggaren, en mutter på smeden, ett hallon på bärplockaren. Bärarna har en vante med tummen rakt ut. Den ska gå att känna igen på siluetten i zoom 1. De står i `pysslinghattar.py`.
- **Bärmesen** är två tändstickor med en tändsticksask som hylla.
- Algot är den enda människan på Torpet.

## Lägren och soldaterna

- Torpet är små runda figurer i rost, senap, mossa och ull. Storgården är människor i blått, vitt och grått. Blå tröja hör till Storgården; röd, gul och brun till Torpet.
- Varje enhet har en egen siluett, och den är olika i de två lägren. **Torpets armé är det som blev över:** inga två har likadan hjälm, och allt är lagat eller hopsnickrat. Krattkompaniet har krattor av gafflar och hjälmar ur köket, Dörrvakten går bakom var sin dörr, Gummibandet har armborst med klädnypa, Kaffepysslingen en panna större än han själv. **Storgårdens armé är ett uppbåd:** folket är olika, men mössan, armbindeln och redskapet är lika på alla. Räfsbrigaden har båtmössa, Högaffelgardet brandhjälm och såll på bröstet.
- Armbindeln (vit med blå rand, `bindel` i `Drakt`) har alla på Storgården som slåss, också hästen, och ingen på Torpet.
- Vedkastaren har ved på ryggen och vedskiva eller kastrull på huvudet, rekryten ett rött knyte.

## Linje, färg och skugga

- Konturen dras med `kontur` i några penndrag som darrar, inte riktigt möts och är tjockare mot skuggan. 1,2–1,6 enheter för konturer, 0,6–0,8 för veck.
- Skuggan är en tunn lavering med snedstreck ovanpå. Inga mjuka toningar. Barn, kvinnor och pysslingar får ingen streckning i ansiktet: den läses som skäggstubb.
- Färgen glider mot skuggan, så att en ljus kant blir kvar mot ljuset. I lederna går färgen ända ut, annars syns skarvarna.
- Hår, skägg och ull ritas med `lurv`, som gör kanten tofsig.

## Djur och fordon från alla håll

Det som går på kartan syns från sidan, framifrån, bakifrån och snett däremellan, som folket. En vy framifrån är inte sidovyn hoptryckt. Ett ekipage på hjul syns i åtta vinklar däremellan.

- **Rita det som syns därifrån:** framifrån huvudet och bringan, bakifrån bakdelen och svansen. Kroppen är smal, ungefär en tredjedel av längden från sidan, och figuren är lika hög i alla vyer.
- **Djupet ligger i höjdled.** Kartan ses snett uppifrån, så det som är längre bort står några enheter högre upp: bakbenen framifrån, frambenen bakifrån. De är också lite mörkare.
- **Ben som kommer mot en** flyttar sig ner och blir längre, inte åt sidan. Ett steg syns som att foten går upp och ner.
- **Personligheten är densamma.** Sixten har svansen rakt upp från alla håll. Majors bakdel går åt sidorna, och det syns bäst bakifrån.
- **Snett är djuret vridet 45 grader** och marken lutar 0,30: hovarna på bortre sidan står lite högre, och kroppen är ungefär tre fjärdedelar så lång som från sidan. Fläckar, sadlar och täcken ligger på kroppens yta och går över ryggen. Det bortre örat och ögat syns bara om de skulle göra det på ett klot.
- **Ett ekipage är en modell** (`art/animals/modell.py`): ge varje del en plats framåt, åt sidan och uppåt, och låt samma kod rita alla vinklarna. Marken lutar 0,42, så ett steg bort från oss är knappt hälften så långt i bild som ett steg åt sidan. Plåt som buktar ritas med `bage`, hjulen med `hjulben`, och ordningen räknas ut av hur nära oss delen är (`ordna`). Bilden från sidan är ritad för hand, och den första vinkeln, tio grader, ska vara så lik den att bytet inte syns. Titta på hela varvet med `python3 art/animals/vyark.py traktorn --varv --ror=ga,sla`.
- **Den som sitter på eller kör** hör till ekipaget och har samma vy. Armar som pekar mot en förkortas; annars ser de ut att stå rakt ut.
- **Bara från sidan** är det som är för litet eller för snabbt för att hinna synas (haren, kråkan, svalan, grodan), och det som har sin form från sidan: sittandet, sömnen, hönans hugg och hundens skall.

## De stora bilderna

Startbilden, bilderboken, tidningens foton och slutscenen visar figurerna fem till tio gånger så stora som på kartan. Det som duger i den lilla skalan duger inte där. Bilderna sätts ihop i `art/berattelse/scen.py`, och listan över vad som har varit fel står i `docs/granskning/bilderna.md`.

- **Ett djur som sitter, ligger eller nosar** tas ur `art/animals/sittande.py` (`sixten_stor`, `sixten_sover`, `major_stor`, `major_ligger`, `major_nosar`), inte ur spelets rigg. Låret är en del av kroppen, och tassarna står i samma linje.
- **En hand som håller i något** får `s.grepp(...)` ovanpå, så att fingrarna ligger runt skaftet. Handen förs till saken med `F_vid` och `B_vid`.
- **Den som sitter** får `pose(stol=True, …)`, och stolen är `sitshojd(kroppens mått, skala)` hög. Fötterna står på golvet.
- **Ett hus långt bort** ritas med `s.hus_bort`, som ställer det i gräset med skugga. Tona aldrig ett hus tomt mot dimma: då svävar det.
- **Allt på marken har en skugga** där det står (`T.markskugga` för saker), och mat står på bordet, inte på duken framför.
- **Sidan i spelet visar inte hela bilden.** Av de 720 raderna syns ungefär 115 till 645, för texten täcker den nedre kanten och en lång text skjuter upp bilden. Skorstenar, flaggor, månen och tassar ska ligga däremellan. Titta på sidan i spelet också: `--berattelse=gassen --sida=fore`, och på telefonen (`--telefon --resolution 2424x1080 --kanter=173,0`) och plattan (`--surfplatta --resolution 2000x1200`). I sidled klipps ingenting.
- **Tidningens foton är utsnitt ur bilden efter uppdraget** (`UTSNITT` i `art/berattelse/tidning.py`). Ändras bilden ska utsnittet ses över och `python3 art/render.py berattelse.tidning` köras. Utsnittet ska gå att förstå utan resten: den vars hus är bortskuret ser ut att höra till det hus som är kvar. Då ritas fotot utan den figuren (`EGNA` i samma fil).
- **En figur i spelets rigg har en ram.** Det som sticker ut långt, som en lans, klipps av den. Rita då bäraren för sig.

## Den lilla skalan

Spelet börjar i zoom 0,5, där en pyssling är ett tjugotal punkter hög. Yrket ska synas på huvudbonaden och verktyget i zoom 1, lägret på storlek och färg i zoom 0,5. Under zoom 0,85 ritar `Klippdocka` figurens siluett i bläck bakom den (`folk_kant.png` och `djur_kant.png`), så att den syns mot grus och gräs. Prova alltid i zoom 0,5, 1 och 2.
