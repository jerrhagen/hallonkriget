# Ljudet före och efter F31

Varje sak i spelet som har kommit till sedan ljudsteget (F11), vad som hördes då och vad som hörs nu. Hörprovet ligger bredvid: [`horprov.mp3`](horprov.mp3), med listan över vad som hörs när i [`horprov.md`](horprov.md).

Allt är inspelat ur spelet med `--ljudprov=fil.wav` i tio till sextio sekunder och utan fönster, först på koden före steget och sedan på koden efter, med samma scen och samma frö. Siffran är hur många gånger ljudet spelades. Namnen (kvarn, sag och så vidare) är de i `art/ljud/catalog.py`.

Ingen människa har lyssnat. Vad ljuden liknar är prövat med ett nät som känner igen 527 slags ljud (Cnn10, tränat på AudioSet). Det säger om en kråka låter som en kråka, men inte om den är fin att höra på.

**Efter förteckningen (25 december 2026): ljudet i takt med rörelsen.** Arbetets ljud (hammaren, sågen, yxan, spaden, hackan, lien, krattan, stenarna och kopparna) spelas slag för slag, i den bildruta där figuren slår, i stället för i en egen takt. Bygget har fått `hammarslag` och `sagdrag`, ett slag och ett drag i taget, och `hammare` och `sag` hörs bara från den som arbetar inne i ett hus. Skotten hörs när handen släpper. Antalen i tabellerna är från före den ändringen. `--ljudlista` skriver varje ljud med bildruta, plats och tick.

## Det viktigaste: striden och larmen

| Sak | Prov | Före | Efter |
| --- | --- | --- | --- |
| Slagen med ansats och träff (F9) | `Stridsprov --visa=rafsor` | traff 149. Lät när simuleringen räknade slaget, en stund innan det syntes ta | traff 80, parad 58. Hörs i den bildruta där slaget tar, och det som pareras låter skaft mot skaft |
| Stormningen, suggorna, kon | `--visa=storma` | traff 120, samma knack som en räfsa | tung 47, traff 71, lock 2: en duns när något stort springer in i ett led, ett dovt plåtljud i kastrullocket |
| Trettio mot trettio och mer | `--visa=matt --regn=1` | traff 181, slangbella 87 på 45 s | Slagen delar ett utrymme: ju fler som slåss, desto färre och svagare hörs |
| Vedkatapulten | `--visa=katapult` | vedtra 10, i samma ögonblick som skottet gick | katapult 10 när armen slår, vedtra 12 och sten 8 när lasset landar |
| Hönsens ägg | `MissileLanded` | samma knack som en räfsa | agg, där ägget landar |
| Råttfällan | `--visa=fallor` | tyst | fallan 2, när foten är framme |
| Hunden i kojan | `--visa=hund` | tyst, fast "skall" ritades | hund 13, när skallet syns |
| Major som varnar vid gården | vanlig match | tyst | Skäller. Det första skallet hörs över hela kartan för den som äger honom |
| Någon håller på att ta ditt hus | `--visa=inbrott` | tyst | vallingklocka: gårdens klocka ringer ivrigt, högst var trettionde sekund |
| Ett hus byter ägare | `--visa=hus` | tyst | port 1 |
| Snårets klocka börjar gå | `--visa=klockan` | tyst | Ett ljust slag när det är din, två mörka när det är grannens |
| Snårets klocka tar slut | `--visa=klockan` | tyst | tick 20: tickar en gång i sekunden den sista minuten |

## Lägrens egna enheter

| Enhet | Före | Efter |
| --- | --- | --- |
| Rosa | ko 2 | ko 1, och en duns när hon går in i någon. Ingen skälla: skällan är rådgivarens varning |
| Ångpiskan | kvarn 10, samma kuggar som i kvarnen | angmaskin, en slinga med små pustar så länge det är eld i pannan, och piska 9 när den slår |
| Höskrindan | bara slangbellorna | skrinda, hovar och hjul så länge den rullar, och frusta 2 |
| Cykelkåren | tyst | cykelklocka 2 |
| Fläskkavalleriet | tyst mellan slagen | gris |
| Vid en order | ett klick | Klicket, och gruppen svarar: skaften i marken, cykelklockan, suggan, kon, hästen, hönsen eller gässen |

## Bygget, rivningen och det som faller

| Sak | Prov | Före | Efter |
| --- | --- | --- | --- |
| Bygget i många steg (F14) | `Vyprov --scen=bygge` | hammare 6, vad de än gjorde | hammare 5, sag 2, spade 1: det de syns göra. Den som lägger grunden eller en mur låter sten |
| Rivningen | `--scen=rivning --sekunder=40` | hammare 1, vedtra 2 | bryta 8, vedtra 14, sten 8: huset knakar för varje stycke som ger sig, och bitarna hörs när de landar |
| Raset (F29) | `--scen=ras --sekunder=40` | tyst | brak 1, vedtra 13, sten 2 |
| Ett träd som fälls | vanlig match | bara yxan | trad_faller, högst var fjortonde sekund. Det knakar när trädet ger sig, och dunsen kommer när kronan slår i, också när spelet går fortare |

## Det som växer, vädret, dygnet och djuren

| Sak | Prov | Före | Efter |
| --- | --- | --- | --- |
| Snåret och säden viker undan (F30) | `--visa=vaxt_snaret`, `vaxt_saden` | tyst | prassel 13 och 18, svagt. Gräset är tyst, annars prasslade det jämt |
| Regnet (F15) | `--regn=1` | tyst, och fåglarna sjöng | En slinga som följer hur mycket det regnar. Fåglarna och syrsorna tystnar, vinden tar i, göken håller tyst |
| Natt, gryning och kväll (F15) | `--timme=23.5`, `4.8` | Gick efter spelets klocka och slog om på en gång klockan fyra och tjugoett | Följer ljuset i bilden, med mjuka övergångar. Starkast fågelsång mellan fem och sju |
| Dygnet och vädret (Arons fråga 25 december) | `--dygnsfart=8 --timme=2` | samma fåglar från gryning till kväll, bara olika starka | Fem stunder med var sin slinga: gryning, faglar (förmiddagen), eftermiddag, skymning och kvall (natten). Fåglarna tystnar och vinden tar i innan regnet kommer |
| Ugglan | `--timme=23.5` | fanns inte | uggla, ungefär lika sällan som göken, mitt i natten |
| Kråkorna som lyfter | `Viltprov --visa=kraka` | tyst | kraka 1 per flock som lyfter |
| Grodan vid tjärnen | `Viltprov --visa=groda --karta=skogstjarnen` | tyst | groda 1 när den plumsar |
| Mejeribilen | `--gomt=bilen` | bara tutan | bil, motorn och kannorna på flaket, så länge den syns |
| Hare och rådjur | | tyst | Fortfarande tyst, med flit |

## Folket och stunderna

| Sak | Prov | Före | Efter |
| --- | --- | --- | --- |
| Måltiden (F26) | `Vyprov --bord=5` | tyst | koppar 5: en kopp mot fatet |
| Kafferasten i fält | `--visa=kaffe` | kaffepanna 1 | kaffepanna 1, koppar 6 |
| Klockan och kyrktiden (F28) | söndag klockan tio | kyrkklocka | Håller, oförändrad |
| Sixten | vald, skickad, hemkommen | tyst | jama. Blir han bortjagad: kattilska |
| Major | vald, skickad | tyst | hund |
| En person man klickar på | `--valj=folk:barare` | tyst | trasko: ett par steg i träskor. Sedan F40 en röst utan ord (`rost_*`), och träskorna när någon annan just har svarat |
| Den som blir skrämd | vanlig match | suck, som om hen gav upp | Ingenting, eller det hen tappade |
| Öppningen från snåret | `--oppning` | Tyst tills tolv sekunder in i matchen | Gånglåten börjar när kameran glider hem |

## Nivåerna

Mätt som K-vägd nivå (BS.1770) på det som hördes i spelet, i dB. "Topp 3 s" är den starkaste treskundersstunden.

| Scen | Före, medel | Före, topp 3 s | Efter, medel | Efter, topp 3 s |
| --- | --- | --- | --- | --- |
| Stor strid: 80 man, regn och musik (`--visa=matt --regn=1 --timme=14`) | −22,9 | −21,7 | −23,2 | −20,8 |
| Räfsor mot räfsor (`rafsor`) | −23,8 | −21,8 | −23,3 | −20,2 |
| Stormningen (`storma`) | −23,6 | −21,8 | −22,6 | −20,8 |
| De fyra egna enheterna (`nya`) | −22,9 | −21,2 | −23,1 | −21,4 |
| Gården en halvtimme in (`--spola=30 --dator --fro=5 --zoom=0.6`) | −28,3 | −25,9 | −28,1 | −25,4 |
| Samma tid i regn (`--regn=1 --timme=14`) | −28,2 | −25,9 | −26,9 | −24,5 |

Den stora striden är alltså inte starkare än förut, fast regnet har kommit till. De starkaste topparna sjönk från −7,0 till −10,0 dB. Räfsorna är 1,6 dB starkare i sin värsta stund, för att pareringarna hörs. Regnet lägger 1,3 dB på gården.

Alla filer som fanns före steget, ljuden, bakgrunderna och låtarna, är desamma byte för byte.

## Storleken

| | Före | Efter |
| --- | --- | --- |
| Ljudet i paketet, efter Godots import | 18,4 MB | 21,2 MB |
| `game/Audio` i repot | 26,2 MB | 34,5 MB |
| Inspelningarna i `art/ljud/inspelningar` | 42 MB | 49,4 MB |

Regnet är 1,3 av de 2,8 megabyten som paketet växer med.

## Det som ingen har kunnat avgöra än

Det här måste någon med öron säga. Sekunderna är i hörprovet.

- **Låter det som det ska?** Maskinörat är säkert på regnet, kråkorna, katten, hunden, vällingklockan, hovarna, bilmotorn och kopparna. Det är osäkert på trädet (0.13), raset (0.21), ugglan (0.44), ångmaskinen (1.18), vedkatapulten (1.26), prasslet i säden (1.30) och spaden (0.08).
- **Hör man skillnad på snårets två klockslag** (0.58 och 1.00) utan att ha fått det förklarat? Det mörka slaget är dessutom ett av de starkaste ljuden i spelet.
- **Blir larmet tjatigt?** Vällingklockan ringer högst var trettionde sekund, men i en lång belägring blir det många gånger.
- **En timme.** Mätningen säger att striden inte är starkare än förut, men inte om den tröttar.
- **Svaren vid klick och order.** Ett par steg i träskor för varje person man klickar på, och skaften för varje order, kan vara lagom eller för mycket.
- **Ljudet mot bilden.** Tiderna är räknade ur koden och loggen. Ingen har sett och hört samtidigt.
