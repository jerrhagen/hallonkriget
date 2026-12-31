# Slutgranskning: allt som rör sig, 31 december 2026

Folket, soldaterna, djuren, ekipagen och arbetet vid husen, granskat bild för bild. Bilderna är tagna ur spelet medan simuleringen kör, och jag har tittat på dem själv. Fyra fel är rättade. Det som står kvar syns bara om man letar.

Hur ofta det syns i en vanlig match: **ofta**, **ibland** eller **bara om man letar**.

## Fynden

| Nr | Vad | Syns | Nu |
|---|---|---|---|
| 1 | Den sjätte vid ett fullt kafferep satt i luften | ofta | rättat |
| 2 | Ett ekipage som skulle rakt om uppåt eller neråt körde vidare åt fel håll | ibland | rättat |
| 3 | Mjölnaren knöt till en säck som inte fanns | ibland | rättat |
| 4 | Uppfinnaren gick rakt igenom slipstenen | bara om man letar | rättat |
| 5 | Rosteriets vev ser ut som en lös knopp | bara om man letar | kvar |
| 6 | Järnhögen vid smedjan skymmer fötterna vid slipstenen | bara om man letar | kvar |
| 7 | Den som hämtar virke på ett bygge skyms av högen | bara om man letar | kvar |
| 8 | Uppfinnaren är uppe på sadeln från en bild till nästa | bara om man letar | kvar |

### 1. Kafferepet: den sjätte satt i luften

Bordet har sex platser, men bilden av det har bara sittplatser för fem på framsidan. Den som kom sist till ett fullt bord satt i luften, på båda gårdarna och i alla utseenden. Nu står en trebent pall där, samma som den vid mjölkningen (`BuildingView.Stool`, platsen i `Places.StoolSeat`). Den kastar skugga och blir grå som bordet när grannen har tagit huset. Husets bild är orörd.

```
$GODOT --path game --fixed-fps 10 res://Scenes/Vyprov.tscn -- --spola=40 --fro=5 --bord=6 --vyer=0,0,2.2 --timme=13 --skarmbild=/tmp/bord.png
```

Den femte från vänster. ![Kafferepet före och efter](bilder/kafferepet_pallen.jpg)

När grannen har tagit huset (`tools/arbetsark.py kafferepet --lage taget`): ![Pallen fri och tagen](bilder/kafferepet_taget.jpg)

### 2. Ekipagen som skulle rakt om

Traktorn, höskrindan, Ångpiskan, vedkatapulten och cyklarna väljer vilket håll de ska svänga åt. Låg målet nästan precis bakom dem, rakt uppåt eller rakt neråt i bild, ändrades valet från tick till tick. De vinglade och rullade vidare åt fel håll, medan simuleringen redan var mer än 240 punkter bort. Nu håller de fast vid hållet de har valt tills de har kommit runt (`Wagon.Turned`).

```
$GODOT --headless --path game --fixed-fps 30 res://Scenes/Stridsprov.tscn -- --visa=hjul_lodrat --jamnhet=16
```

Bilden är bildruta 420 i `hjul_lodrat`. ![Ekipagen före och efter](bilder/ekipagen_rakt_om.jpg)

Hur mycket riktningen ändras från en bildruta till nästa, i grader i medeltal:

| Ekipage | Före | Efter |
|---|---|---|
| traktorn | 11,48 | 1,29 |
| höskrindan | 25,10 | 1,78 |
| Ångpiskan | 16,40 | 1,57 |
| vedkatapulten | 13,37 | 1,47 |
| cykelkåren | 17,87 | 1,41 |

Spårens summor i `hjul_backe`, `hjul_traktor` och `hjul_vander` är desamma före och efter: där var det rätt, och där är inget ändrat. Summan i `hjul_lodrat` är nu 7d132d9e86806dfa.

### 3. Kvarnen: säcken som inte fanns

Vid det andra arbetsstället knöt mjölnaren till luften. Nu står det en säck där (`mjolsack` i `art/liv/bilder.py`), och arbetsstället är flyttat in i porten, så att det stämmer också i en backe. Sett på plan mark och i alla tre backarna.

```
python3 tools/arbetsark.py kvarnen --plats 1
```

![Kvarnen före och efter](bilder/kvarnen_sacken.jpg)

### 4. Uppfinnaren och slipstenen

På väg från porten till slipstenen gick uppfinnaren rakt igenom stenen. Nu går vägen längs väggen och fram till sadeln från andra sidan (`Bench.Around` i `WorkPlaces.cs`), också för den som just har kommit ut genom dörren. Ställningen är målad i husets bild och kan inte skymma någon, så fötterna måste hålla sig ovanför den i bild. Bytet av ställe sker var tjugosjätte sekund, så serien måste vara lång. Sett på plan mark och i en backe.

```
python3 tools/arbetsark.py uppfinnarverkstan --lager torpet --bilder 78 --var 10
```

Bytet kommer efter bild 62. ![Uppfinnaren före och efter](bilder/uppfinnaren_slipstenen.jpg)

### 5. Rosteriets vev (kvar)

Armen mellan axeln och knoppen är ungefär en punkt bred i bild, så knoppen ser lös ut. Handen håller rätt. Det rättas i husets bild: en grövre arm i `roaster` i `art/husdelar_g3c.py`, och sedan `python3 art/render.py`. Husens bilder ingick inte i den här granskningen.

```
python3 tools/arbetsark.py rosteriet --bilder 30 --var 2
```

Bild 0 och 4. ![Veven](bilder/rosteriet_veven.jpg)

### 6. Smedjans järnhög (kvar)

När smedjan har mycket järn ligger högen framför lådan som pysslingen står på vid slipstenen. Slipstenen, händerna och redskapet syns. Det rättas genom att flytta järnets plats i `Heaps` i `WorkPlaces.cs`, men då måste alla varor vid smedjan ses över på nytt.

```
python3 tools/arbetsark.py smedjan --lager torpet --plats 2
```

![Järnhögen](bilder/smedjan_jarnhogen.jpg)

### 7. Den som hämtar virke på ett bygge (kvar)

Den som hämtar virke böjer sig bakom högen, och en pyssling syns då bara till hälften. Det varar i ett par sekunder.

```
$GODOT --path game --fixed-fps 10 res://Scenes/Vyprov.tscn -- --scen=bygge:smedjan --spola=0 --agare=0 --vyer=0,0,1.6 --steg=12 --vanta=3 --sekunder=16 --hastighet=3 --timme=13 --skarmbild=/tmp/bygge.png
```

Bild 7. ![Bakom virket](bilder/bygget_bakom_hogen.jpg)

### 8. Uppfinnaren kliver upp (kvar)

Uppfinnaren står bredvid ställningen i en bild och sitter på sadeln i nästa. Det behöver en egen rörelse för att kliva upp. Samma kommando som i nummer 4, strax efter bytet.

### Känt sedan tidigare

Det här står redan i [Arbetet vid husen](../arbetet-vid-husen.md). Jag såg det igen, och det är oförändrat: korna trängs vid silon i den brantaste backen, bagaren och sågaren står på flera lådor där, bärplockaren skyms delvis av täta snår, den som reser sig från bänken vid kafferepet går framför de andras knän, bryggarens paddel når näsan, och smedens hammare går framför mössan högst upp.

## Mätningarna

| Mätning | Resultat |
|---|---|
| Djuren i hagarna, `Arbetsprov.tscn -- --hagar=300`, båda lägren | 0,0 % utanför hagen och 0,0 % på något. Mest i fårhagen: 1,1 punkter på Torpet och 0,4 på Storgården |
| De vilda djuren, `Viltprov.tscn -- --kontroll=10 --spola=8` på slätten, grannarna och myrbacken | 0 på fel plats. Summorna 39c9369e58889d3b, 6f796805cc58575c och e3ac231224a0026f |
| Någon i vägen för den som hamrar, `Vyprov.tscn -- --hammare`, en vanlig match | 0 av 1 750 tick |
| Samma, på ett bygge på Torpet med sex hantlangare | 0 av 143 tick |
| Samma, på Storgården | 0 av 63 tick |
| Småsakerna hos den som väntar, `art/people/vantark.py` | 7 935 mätta, ingen över gränsen |
| Stridens egna slag mot simuleringens, `konster_strid --konster=60` | 129 av 130 inom tre bildrutor. Ett kom 13 bildrutor för tidigt |

Så jämnt rullar hjulen i de andra scenerna (`--jamnhet=16`), i grader per bildruta, det största och medeltalet:

| Scen | Ekipage | Störst | Medel |
|---|---|---|---|
| `hjul_cyklar` | cyklarna | 21,6 | 1,99 |
| `hjul_traktor` | traktorn | 34,4 | 2,65 |
| `hjul_skrinda` | höskrindan | 25,3 | 2,54 |
| `hjul_piska` | Ångpiskan | 19,4 | 1,75 |
| `hjul_piska` | vedkatapulten | 15,9 | 1,98 |
| `hjul_backe` | traktorn | 12,5 | 1,36 |
| `hjul_backe` | höskrindan | 19,7 | 1,80 |
| `hjul_backe` | cykeln | 15,2 | 2,14 |
| `hjul_vander` | traktorn | 12,6 | 1,83 |
| `hjul_vander` | höskrindan | 24,7 | 3,67 |
| `hjul_vander` | cykeln | 25,1 | 3,59 |

I `hjul_marsch` är det största 124 grader. Det är folk till fots som kliver in på sin plats i ledet, och inget fel.

Så ofta byter de håll på stället i strid (`--studs=20`), i gånger per sekund:

| Förband | Gånger per sekund |
|---|---|
| cyklarna | 0,75 |
| cyklarna, lodrätt | 0,76 |
| gässen | 0,47 |
| hönsen | 0,31 |
| traktorn | 0,18 |
| flaskkavalleriet | 0,08 |
| Ångpiskan | 0,06 |
| vedkatapulten | 0,06 |
| höskrindan | 0,05 |
| Rosa | 0,00 |

## Genomgånget utan anmärkning

**Arbetet vid husen**, i båda lägren där huset finns på båda: rätt syssla, rätt redskap, handen på det och fötterna på marken.

- Åkern, ängen, brunnen, bagarstugan, bryggstugan, köket, slakteriet och garveriet.
- Sågboden, vedboden, snickarboden, smedjan (tre ställen), skrotboden, stenröjarboden och skogshuggarkojan.
- Ladugården, grisstian, gåshagen, fårhagen, hönshuset och stickstugan.
- Bärplockarstugan, fiskeboden, lanthandeln, lillstugan, maskinhallen (båda ställena) och vedtraven.
- Kvarnen, uppfinnarverkstan, rosteriet och kafferepet, utom fynden ovan.

| Läge | Vad jag såg |
|---|---|
| Huset väntar på en vara (`--lage vantar`) | alla hus |
| Ingen arbetar där (`--lage tomt`) | alla hus |
| Grannen har tagit det (`--lage taget`) | alla hus, en bild av varje |
| I en backe (`--mark sidled` och `framat`) | alla hus |
| Alla utseenden (`--utseenden`) | alla hus |
| Klockan 22 (`--timme 22`) | alla hus |
| Ett annat recept (`--recept 1`) | bagarstugan, bryggstugan, köket, smedjan, slakteriet och skrotboden |

**Folket.**

- Alla figurer från fem håll, stillastående och gående.
- Bärarna i båda lägren med var och en av de 47 varorna, från fem håll.
- Ute på kartan (`Putsprov.tscn`), i båda lägren: bonden, bärplockaren, fiskaren, skogshuggaren, skrotsamlaren, slåtterkarlen, stenröjaren, bäraren och byggaren.
- Dörrarna på åtta hus: stängda, öppna och med någon på väg in (`tools/husark.py`).

**Striden.**

- Cykelkåren (också lodrätt och när den förlorar), traktorn, höskrindan, Ångpiskan, vedkatapulten, Rosa, flaskkavalleriet, hönsen, gässen och vakthunden.
- `nya_runt`, `nya_ring` och `riktningar_slinga`.
- Räfsbrigadens, högafflarnas och skyttarnas egna rörelser på ark, och djurens och ekipagens i spelet (`konster`).
- Gubbarna: skolklockan, visselpipan, käppen, vedmangeln, älgtornet och när vimpeln hissas.
- Sixten och Major runt huset.
- Grannen som tar bagarstugan och boden: `Stridsprov.tscn -- --visa=inbrott --flytta=-1,-3`. Utan `--flytta` hamnar husen ovanför bilden.

**Bygget.** Smedjan på Torpet, köket på Storgården, köket i en backe, en rivning och ett hus som rasar.

## Det jag inte har sett

- Backen som lutar bakåt (`--mark bakat`), utom vid kvarnen.
- Ett annat recept (`--recept 1`) i de hus som inte står i tabellen.
