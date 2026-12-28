# Implementationsplan

Godot 4 med C#, en fristående deterministisk simuleringskärna och låstegsmodell för multiplayer. Planen är skriven för att köras med Claude Code, en modul i taget.

## Arkitektur

*[Diagram i originaldokumentet: arkitektur · kommandon in, tillstånd ut]*

Gränssnittet ändrar aldrig spelet direkt. Ett klick blir ett kommando, kommandot går till nätverket (även i enspelarläge, där nätverket bara är en kö), och simuleringskärnan kör kommandona i samma ordning på alla datorer. Vyn läser bara. Datorspelaren bor inne i kärnan och ger sina kommandon samma väg. Det är en enda regel, och den gör multiplayer, repriser, sparfiler och automatiska tester till samma sak.

## Teknikval

| Del | Val | Varför |
| --- | --- | --- |
| Spelmotor | Godot 4.4 med C# (.NET 8) | Gratis, öppen källkod, bra 2D, exporterar till Windows och Mac med ett klick. C# ger en riktig typkontroll som Claude Code drar nytta av |
| Simuleringskärna | Ett eget C#-bibliotek utan Godot-beroenden | Kan testas och köras utan grafik, tusen matcher på några minuter. Determinism är lättare att garantera när motorn inte är inblandad |
| Tester | xUnit | Standard i .NET, körs med ett kommando |
| Speldata | JSON-filer i en datamapp | Varor, byggnader, enheter, byggordningar och kampanjuppdrag ändras utan att kompilera |
| Nätverk | Godots ENetMultiplayerPeer, med egen låstegslogik ovanpå | ENet sköter anslutning och pålitliga paket. Låstegslogiken är vår egen, cirka 500 rader |
| Grafik | SVG-källor renderade till PNG med resvg, klippdockor i Godots Skeleton2D | Vektorgrafik är det jag kan rita; motorn animerar |
| Kartor | Godots TileMapLayer plus en egen kartfil i JSON | Kartan är speldata, inte en scen |
| Versionshantering | Git och GitHub, privat repo | Claude Code arbetar direkt i repot |
| Bygg och CI | GitHub Actions kör testerna vid varje push | Determinismtestet måste köras på både Windows och Linux för att fastna tidigt |

Två saker väljs bort med flit. **GDScript** är bekvämt men saknar typsäkerhet och gör simuleringen långsam. **Godots inbyggda MultiplayerSynchronizer** passar inte, eftersom den synkar tillstånd i stället för kommandon.

## Kodens struktur

Ett repo, fyra projekt. Simuleringen får aldrig referera till Godot, och det kontrolleras av ett test.

```
hallonkriget/
  CLAUDE.md               regler för Claude Code, se avsnittet längre ner
  data/                   speldata i JSON
    goods.json            54 varor
    buildings.json        45 byggnader med recept och cykeltider
    units.json            12 enheter med utrustning och värden
    food.json             matnivåer och humörvärden
    trade.json            lanthandelns priser
    ai/                   byggordningar per läger och svårighetsgrad
    maps/                 kartor (terräng, startpositioner, resurser)
    campaign/             tio uppdrag: karta, mål, berättelse
  sim/                    simuleringskärnan, rent C#, inga Godot-beroenden
    Map/                  rutnät, terräng, sökvägar (A*), stigar
    Economy/              varor, lager, begäran och erbjudande, leveranser
    Buildings/            byggnadstyper, byggande, produktion
    People/               personer, yrken, humör, mat, utbildning
    Military/             grupper, formationer, strid, skräms, belägring
    Ai/                   datorspelaren
    Commands/             alla kommandon spelaren kan ge, och deras serialisering
    Determinism/          fast punkt, slump, kontrollsumma
    GameState.cs          hela tillståndet, Tick(), Hash()
  sim.tests/              xUnit: enhetstester, determinismtest, ekonomitest
  sim.cli/                kör matcher utan grafik, skriver statistik
  game/                   Godot-projektet
    Scenes/               karta, byggnader, personer, gränssnitt, menyer
    View/                 läser GameState och ritar
    Net/                  lobby, låstegsloop, ENet
    Audio/
  art/                    SVG-källor och renderingsskript
    buildings/ people/ animals/ goods/ terrain/ ui/
    palette.json
    render.py             SVG till PNG i två storlekar
  docs/                   det här dokumentet exporterat, plus beslut
```

Regeln för Claude Code är att varje mapp under `sim/` är en modul med ett tydligt gränssnitt och egna tester, så att en arbetssession kan hantera en modul i taget utan att läsa allt.

## Simuleringskärnan

Kärnan är en funktion: `GameState.Tick(kommandon)`. Samma tillstånd och samma kommandon ger alltid exakt samma nya tillstånd, på alla datorer. Allt annat i spelet bygger på det.

**Regler för determinism**, som står i CLAUDE.md och kontrolleras av tester:

1. Inga flyttal (`float`, `double`) i `sim/`. Positioner är heltal i 1/256 ruta, hastigheter och procent är heltal. Ett test letar efter förbjudna typer i källkoden.
2. En enda slumpgenerator (xorshift64) som ingår i tillståndet och seedas vid matchstart. `System.Random` är förbjuden.
3. Ingen iteration över `Dictionary` eller `HashSet` där ordningen påverkar resultatet. Listor och arrayer med fasta id-nummer.
4. Ingen klocka, ingen `DateTime`, inga trådar. Tiden är tickräknaren.
5. Ingen referens till Godot. Ett test kontrollerar projektets beroenden.
6. `Hash()` räknar en kontrollsumma över hela tillståndet på under en millisekund och körs var 10:e tick i multiplayer.

**Tick.** 10 per sekund. Varje tick gör, i fast ordning: tillämpa kommandon, flytta personer ett steg längs sina vägar, uppdatera produktion, para ihop leveranser, uppdatera humör, avgör strider, kör datorspelare, öka tickräknaren.

**De viktigaste datastrukturerna:**

| Struktur | Innehåll |
| --- | --- |
| `Map` | Bredd, höjd, terräng per ruta, stig per ruta, ägare per ruta, vad som står på rutan |
| `Building` | Typ, position, ägare, byggfas, arbetare, inlager, utlager, recept som pågår, prioritet |
| `Person` | Yrke, position, mål, väg, humör, vad hen bär, nuvarande uppgift, utrustning |
| `Delivery` | Vara, från, till, bärare, status. Skapas av leveranssystemet |
| `Group` | Lista av soldater, formation, riktning, ledare, order, låst i strid eller inte |
| `Command` | Spelare, tick, typ, parametrar. Serialiseras till några byte. Lagras i repris |
| `Player` | Läger, människa eller dator, varuspärrar, statistik |

**Sökvägar.** A\* på rutnätet med kostnad per terräng och stig. Vägar cachas per par av byggnader och ogiltigförklaras när något byggs. Personer som möts på en stig löser det lokalt: den som kom sist väntar ett tick, sedan försöker den gå runt. Det är KaM:s lösning och den ger propparna.

**Leveranser.** En lista av begäran (byggnad, vara, prioritet) och en lista av erbjudanden (byggnad, vara). Var 5:e tick paras de ihop: för varje begäran i prioritetsordning, hitta närmaste erbjudande (avstånd längs stigar, uppskattat) och närmaste lediga bärare. Det är O(n²) men n är hundratals, inte miljoner, och det körs två gånger per sekund.

**Storlek.** Kärnan blir uppskattningsvis 8 000–12 000 rader C#. KaM Remake är betydligt större, men har femton år av funktioner.

## Datadriven design

Allt som står i tabellerna i fliken Produktionskedjor ligger i JSON-filer, och koden läser dem vid start. En ny vara eller en ändrad cykeltid är en textrad, inte en kodrad. Det är också så Claude Code arbetar bäst: en tydlig datamodell och generell kod, i stället för en klass per byggnad.

En byggnad i `buildings.json` ser ut ungefär så här:

```json
{
  "id": "koket",
  "name": "Köket",
  "size": [2, 2],
  "faction": "both",
  "worker": "kokerska",
  "cost": { "brador": 6, "sten": 3 },
  "recipes": [
    { "in": { "mjol": 1, "agg": 1, "mjolk": 1, "ved": 1 }, "out": { "pannkakor": 2 }, "ticks": 300 },
    { "in": { "agg": 2, "vatten": 1, "ved": 1 }, "out": { "hardkokta_agg": 10 }, "ticks": 300 }
  ],
  "sleeps": 1
}
```

Samma princip för enheter (utrustning, värden, förmågor som `skrams`, `trampar_gardsgard`), för mat (humör och bonus), för datorspelarens byggordningar och för kampanjens uppdrag (karta, mål, berättartext, vilka byggnader som är upplåsta).

Filerna valideras vid start mot ett schema, och ett test kontrollerar att varje vara som används någonstans också produceras någonstans, och att ingen kedja är cirkulär utan källa. Det fångar den sortens fel som den andra AI:n gjorde med kaffet.

## Multiplayer: låstegsmodellen

Låsteg (lockstep) betyder att alla spelare kör samma simulering och bara skickar sina kommandon till varandra. Det är så KaM, KaM Remake, Age of Empires och Starcraft fungerar. Det kräver determinism, som kärnan garanterar, och det ger nästan ingen nätverkstrafik.

**Så går en omgång:**

1. Tiden delas i *steg* om 2 tick (200 ms).
2. Ett kommando spelaren ger i steg N schemaläggs för steg N+2. Det ger 400 ms för kommandot att nå alla, vilket räcker för hembredband i Sverige. Spelaren märker det inte, eftersom spelet är långsamt.
3. Varje spelare skickar sina kommandon för steg N+2 till alla andra, även när listan är tom.
4. När alla spelares kommandon för steg N finns körs steget. Saknas någon väntar alla, och vyn visar "Väntar på Kalle".
5. Var 10:e tick skickar alla sin kontrollsumma. Skiljer de sig har spelet gått isär: matchen pausar, alla sparar sin reprisfil, och spelet skriver vilket tick det hände. Det är allt man behöver för att hitta felet i efterhand.

**Topologi.** En spelare är värd. De andra ansluter till värden, som vidarebefordrar allas kommandon. Värden kör samma simulering som alla andra och har ingen auktoritet över spelet, bara över anslutningarna. Fyra spelare ger alltså tre anslutningar.

**Anslutning utan Steam.** Värden öppnar en port (standard 7958) i sin router, eller så använder alla ett virtuellt nätverk (ZeroTier eller Tailscale, båda gratis för en handfull personer) och ansluter till värdens adress där. Lobbyn är en enkel skärm: värdens adress, spelarnamn, val av läger, val av karta, en startknapp.

**Vad som händer när någon tappar kontakten.** Spelet pausar i 30 sekunder och väntar. Kommer spelaren tillbaka skickar värden de steg som saknas, och eftersom allt är kommandon kan spelaren räkna ikapp på några sekunder. Kommer spelaren inte tillbaka tas gården över av datorspelaren.

**Trafik.** Ett kommando är 8–16 byte. En spelare ger kanske 30 kommandon i minuten. Hela matchen är några hundra kilobyte, vilket också är reprisfilens storlek.

## Grafikpipeline

All grafik börjar som SVG-filer som jag skriver, renderas till PNG av ett skript och läses in av Godot. Ingen bild ritas för hand i ett ritprogram, så allt går att ändra och rendera om på en minut.

1. **Stilguide i kod.** `palette.json` med spelets färger, och ett litet SVG-bibliotek med de knep som ger bilderbokskänslan: skeva kurvor (varje rak linje får små slumpmässiga avvikelser), konturer med varierande tjocklek, akvarellfyllning (flera halvgenomskinliga lager med mjuka kanter) och en papperstextur.
2. **Byggnader** ritas i 128 px per ruta och renderas i 1× och 2×. Varje byggnad har tre byggfaser och en arbetsanimation som är 2–4 bildrutor (rök ur skorstenen, kvarnvingar, en hammare).
3. **Personer och djur** ritas i delar: huvud, kropp, två armar, två ben, föremål. Delarna sätts ihop i Godot med `Skeleton2D` och animeras med `AnimationPlayer`: gå, bära, arbeta, slå, sitta sur, gå hem. Ett yrke är en hatt och ett föremål ovanpå samma kropp. Fyra riktningar ritas, spegling ger sex.
4. **Mark** är 10 terrängtyper i 4 varianter var, plus att Godots TileMap ritar övergångarna. Småsaker strös ut av kärnan (deterministiskt, så alla ser samma burk på samma ställe).
5. **Pappret** är en fullskärmsshader: en papperstextur i multiply-läge och ett svagt pigmentbrus. Det är 30 rader shaderkod och gör mer för stilen än något annat.
6. **Animation i 12 bilder per sekund.** Godot kör 60, men animationerna stegas i tolftedelar så att rörelsen ser handgjord ut. Bärarnas positioner interpoleras mellan simuleringens 10 tick per sekund.

**Ordning.** Fas 0 ritar ett hönshus, en pyssling och äng för att pröva stilen. Fas 2 använder platshållare (färgade lådor med namn) för allt annat. Riktig grafik fylls på byggnad för byggnad under fas 3–5, de som syns mest först.

## Faserna

Sex faser, var och en med en kontrollfråga som måste besvaras ja innan nästa börjar. Uppgifterna är skrivna så att var och en är en arbetssession med Claude Code.

### Fas 0: Stilprov och skelett

- [x] Skapa repot med strukturen ovan, `CLAUDE.md`, och GitHub Actions som kör testerna
- [x] `sim` som tomt bibliotek med `GameState`, `Tick()`, `Hash()`, fast punkt och slumpgenerator
- [x] Determinismtest: kör 10 000 tick med slumpade kommandon två gånger, kontrollsumman ska vara lika
- [x] Beroendetest: `sim` får inte referera Godot, inga flyttal i `sim/`
- [x] Stilguide: `palette.json`, SVG-biblioteket för skeva linjer och akvarell, `render.py`
- [x] Stilprov: ett hönshus, en pyssling med ägg, en bit äng, pappersshadern, visat i Godot

**Kontrollfråga:** ser det ut som en bilderbok?

### Fas 1: Ekonomin utan grafik

- [x] Karta med terräng, ägare och stigar. A\* med stigkostnad
- [x] Byggnader från `buildings.json`: placering, byggande, in- och utlager, recept
- [x] Personer: bärare, hantlangare, arbetare. Leveranssystemet med begäran och erbjudande
- [x] Mat och humör, kafferepet, bygdegården, lanthandeln
- [x] `sim.cli`: kör en match från en byggordning och skriver ut produktion per minut
- [x] De åtta första byggnaderna i data: stuga, bod, skogshuggare, sågbod, vedbod, åker, kvarn, bagarstuga

**Kontrollfråga:** kan en gård i `sim.cli` producera knäckebröd i jämn takt i 30 minuter utan att bärarna fastnar?

### Fas 2: Spelbar gård

- [x] Godot-projektet: kamera, TileMap från kartan, platshållargrafik för allt
- [x] Vyn: ritar byggnader och personer från `GameState`, interpolerat
- [x] Gränssnittet: bygga, lägga stigar, välja byggnad, se lager, utbilda i bygdegården
- [x] Alla 45 byggnader och 54 varor i data, hela matkedjan spelbar
- [x] Sixten i hörnet med varningar
- [x] Spara och ladda genom reprisfilen

**Kontrollfråga:** är det roligt att bygga gården i 30 minuter utan strid?

### Fas 3: Strid

- [x] Logen, rekryter, utrustning från `units.json`
- [x] Grupper, formationer, order, sammanstötning, skräms, avståndsvapen
- [x] Gärdsgård, staket, vedtraven, hundkojan, råttfällor, belägring, att ta byggnader
- [x] Kafferasten och kaffedrängen
- [x] Segervillkor och slutscenen
- [x] Datorspelaren: byggordning plus de tre reflexerna
- [x] `sim.cli` kör dator mot dator tusen gånger och skriver ut vinstandel per läger

**Kontrollfråga:** går det att vinna mot datorn på normal, och förlora på svår? Obesvarad. Den besvaras i steg O3 i omtaget.

## Omtaget (december 2026)

Fas 4 och 5 i den första planen är ersatta av stegen här. Varför står i `docs/beslut.md` under 2026-12-22. Varje steg är en gren och en pull request. Kryssa i steget när det är sammanslaget i `main`.

### O: Mekaniken

- [x] O1 Trädet krymps till 36 byggnader och runt 40 varor: data, kärna, datorspelare, tester och Produktionskedjor
- [x] O2 Synligt arbete: samlare går ut till sin ruta, åkrar och träd växer i steg
- [x] O3 Balans: datorn använder hela trädet och bygger arméer över 20, en match tar 45–75 minuter, vinstandelen ligger på 45–55 procent
- [x] O4 Kommandon och händelser: riv, prioritet, spärrar i förråd, mata en grupp, och händelser till vyn och ljudet

**Kontrollfråga:** går det att vinna mot datorn på normal, och förlora på svår?

### G: Grafiken

- [x] G1 Byggkit och stilguide i `art/`, fyra provbyggnader med byggfaser
- [x] G2 Terrängen: alla terrängtyper, träd i steg, åker i steg, stigar
- [x] G3 Alla byggnader med tre byggfaser
- [x] G4 Personer, djur och enheter som klippdockor
- [x] G5 Varuikoner och gränssnittets material

**Kontrollfråga:** ser en gård med trettio hus ut som ett uppslag i en bilderbok?

### U: Gränssnittet

- [x] U1 Layouten: minikarta, ikonrutnät per kategori, statusrad, vald byggnad med varuikoner
- [x] U2 Armén, meddelanden, huvudmeny, slutscen och statistik

**Kontrollfråga:** kan någon som har spelat förebilden bygga en gård utan att läsa något?

### V: Vyn

- [x] V1 Riktiga bilder för allt, byggfaser, varor som ligger vid husen, arbetsanimationer
- [x] V2 Strid och enheter i vyn: formationer, skott, den som ger upp

### K: Innehållet

- [x] K1 Fyra skirmishkartor
- [x] K1b Rättvisa startplatser: speglade kartor, och ett kommando som mäter dem
- [x] K1c Datorn spelar lika bra från båda sidor, och kartorna är speglade bara nära gårdarna
- [x] K2 Datorspelaren: svårighetsgrader, formationer, reservtrupp
- [x] K3 Kampanjens tio uppdrag med kartor, mål, berättartexter och kartbordet

### M: Multiplayer

- [x] M1 Låstegsloopen i `net/`: steg, fördröjning, väntan på kommandon
- [x] M2 ENet: värd och klienter, lobby, val av läger och karta
- [x] M3 Kontrollsummor var 10:e tick, paus vid avvikelse, reprisfiler, verktyg som hittar första avvikande tick
- [x] M4 Återanslutning och övertagande av datorspelaren
- [x] M5 En annan spelare blir värd när värden försvinner

**Kontrollfråga:** håller en match på en timme mellan två datorer utan avvikelse? (Aron provar med en kompis.)

### L: Ljud och export

- [x] L1 Ljudeffekter och musik
- [x] L2 Export till Windows och Mac, en sida med installations- och anslutningsinstruktioner. Byggs med flödet Export på GitHub. Windows och Mac med Intel-processor är startade på rena maskiner där (ljud, en match, inga fel). Mac med Apple-processor är inte provad: GitHub hade ingen sådan maskin ledig, och programmet signeras om på en Mac för att det ska gå

**Kontrollfråga:** vill kompisarna spela igen?

## Förädlingen (efter granskningen, december 2026)

Allt i omtaget är byggt. Aron bad den 23 december om en egen genomgång: fel och buggar, om spelet kan bli bättre, om det är roligt, och ändringar utanför designdokumentet. Underlaget är `docs/granskning/dagbocker.md` (tre spelare, fem och en halv timme speltid), `docs/granskning/kod.md` och `docs/speltest.md`. Varför varje steg finns står i `docs/beslut.md`.

Det granskningen fann: en vanlig match har 26–37 minuter utan en enda händelse och avgörs sedan på en halv till två minuter; tio gäss vid minut 29 vinner mot datorn på svår; hallonen spelar ingen roll utanför uppdrag 7; Sixten och Major finns inte på kartan; lägren känns lika de första fyrtio minuterna; rådgivaren upprepar sig.

### F: Förädlingen

- [x] F0 Arons egna tillägg: snabbstart (en färdig grundgård och större förråd) och grusväg (en stig som grusas mot sten, fortare och bredare)
- [x] F1 Det som känns orättvist: varsel om anfall i vanliga matcher, djur kan jaga ut folk men inte ta ett förråd, ett råd sägs högst två gånger och handlar om striden när det är strid, Lillstugans kö stannar inte och logen får en kö, en mildare start, och småsakerna i rapporten
- [x] F2 Grannen hör av sig: gjort genom F4b (datorn skickar Sixten eller Major till grannen från minut 7–16 och sedan var tredje till åttonde minut; längsta tysta sträckan före minut 45 är i snitt 7 minuter mot 26–37 förut) och F1 (varsel om anfall, djur tar inga hus). Kvar, flyttat till F7: datorn har sina första tio soldater först runt minut 40 på normal och försvarar sig inte mot ett tidigt anfall med folk
- [x] F3 Hallonen: snåret som ett andra sätt att vinna en vanlig match (sylt och tid vid snåret, som i uppdrag 7), och hallon i maten
- [x] F4a Sixten och Major på kartan: de har ett liv på gården, sitter där rådet gäller, gömmer sig och skäller, och ser på varandra vid snåret. Bara vy
- [x] F4b Sixten och Major som spejare i reglerna, som i designdokumentet (katten stjäl, hunden skrämmer)
- [x] F5 Humorn i reglerna: det som designdokumentet lovade och som aldrig byggdes (drängen som röker i vägen, pysslingen som tappar varan av skräck, bäraren med pannkakor som går långsammare och ser lycklig ut)
- [x] F6a Slutet: egen bild för vinst och förlust, ögonblicket före, en dagbok som minns matchen, egna rader för Major, midsommarbordet
- [x] F6b Lägren: Storgården börjar med ko och mjölkpall och Torpet med höns och rosteri
- [x] F9 Strid och rörelser (Arons synpunkt på filmerna 23 december): närstriden man mot man, där var och en söker upp en motståndare, står vänd mot den och slår mot den, och ingen går igenom någon; slag med ansats och träff, den träffade reagerar; och liv hos den som står stilla (ett tiotal små rörelser, slumpvis och efter läget)
- [x] F10 Figurerna ritas om (Arons synpunkt 23 december): människorna och pysslingarna flyttar in i samma bilderbok som husen. Kroppar som människor, näsor och ansikten med karaktär, tuschlinje och akvarell, kläder från 1958. Först ett prov med sex figurer, sedan alla, och allt som visar figurer följer med
- [x] F11 Ljudet med riktiga inspelningar (Aron 23 december: "Du får ladda ner filer"): effekter och bakgrund ur fria inspelningar (CC0, public domain) där de är bättre än syntesen, musiken med samplade instrument och fler egna låtar för gården, källor och licenser i `art/ljud/KALLOR.md`
- [x] F12 Påskägg (Arons fråga 23 december), efter F5, F9 och F10 eftersom de rör samma vy: små gömda saker som belönar den som klickar och väntar. Sixten som tröttnar på att bli klickad, hönan som värper, älgen som går över kartan, Sputnik på natthimlen, radion med VM-finalen 1958, något i tjärnen, de gamla tomtarna som kommer tillbaka på julafton, midsommarstången på midsommarafton, och en nick åt Knights and Merchants. *Klart 24 december:* allt i listan finns, och ett tjugotal saker till; listan står i `docs/gomt.md`. Skenet på natten (Sputnik, tomtens lykta, luciakronan) är förberett och tänds av F15
- [x] F13 Lägrens arméer skiljs åt (Arons tanke 23 december): Torpet är enstöringen, så armén där är pysslingar, höns, uppfinningar och en ko; Storgården har samlat folk från granngårdarna, hundar och arbetsdjur. De enheter som i dag är gemensamma (räfsbrigaden, högaffelgardet, slangbellepojkarna, gässen) får egna namn och figurer per läger med samma regler, och varje läger får det som saknas: en uppfinning och kon på Torpet, en arbetshäst eller oxe på Storgården. Efter F9, och före balansen i F7. *Klart:* namnen, figurerna och texterna per läger. *Ritat och avstängt i datan:* Rosa, ångpiskan, höskrindan och cykelkåren; de slås på i F7, och listan över vad det kräver står i `docs/beslut.md`. Del 1 är gjord: de gemensamma enheterna har egna namn och figurer per läger med samma regler. Del 2 (Rosa, Ångpiskan, Höskrindan, Cykelkåren) slogs på av balanssessionen den 24 december
- [x] F14 Liv i husen, bygget och stigarna (Arons synpunkter på filmerna 23 december): en gemensam vind (flaggan, tvätten, träden, säden), varje hus rör sig på sitt sätt när någon arbetar där, bygget i många synliga steg med hantlangare på rätt ställe, rivning och sönderslagna murar som syns, och folk som följer den ritade stigen i stället för att gå spikrakt
- [x] F15 Ljus, väder och natur (Arons fråga 23 december), efter F14 eftersom de rör samma filer: dygnets ljus efter spelets klocka (morgondis, långa kvällsskuggor, ljus i fönstren, en ljus sommarnatt), molnskuggor som driver över marken, ett sommarregn ibland, en rikare natur (björkar och lövträd, stengärdsgårdar, hällar, diken, vass och näckrosor, kartans kant som en skogsvägg), vilda djur (hare, rådjur, kråkor på åkern), spår efter det som hänt (nedtrampat gräs efter en armé, hjulspår), och mjukare kamera. Det gömda (F12) har ett sken som väntar på mörkret: sätt `Glow.Darkness`, se På natten i `docs/gomt.md`. *Delat i två 24 december:* ljuset, vädret och kameran är byggda (`claude/f15-ljus-och-vader`, beslutet överst i `docs/beslut.md`); naturen, de vilda djuren och spåren är den andra delen (`claude/f15-natur-och-djur`), också den överst i `docs/beslut.md`
- [x] F16 Kuperad terräng (Arons fråga 23 december: kullarna i Knights and Merchants): kartan får höjder, marken ritas med lutning och skuggning så att stigar, åkrar och gärdsgårdar böjer sig över kullar, allt som står på marken följer med, och hantlangaren jämnar marken före ett bygge. Före F15, eftersom ljus och skuggor ska falla på kullarna
- [x] F17 Granskning: håller det toppklass? En art directors och en kräsen spelares blick på allt som syns, hörs och känns, utöver det som redan görs om. Rapport med bilder i `docs/granskning/toppklass.md`; det den finner blir egna steg
- [x] F18 Kampanjen som berättelse (molnsession, gren `claude/kampanjen-berattelse`): en båge över de tio uppdragen, en bild före och efter varje, bygdens tidning, kartbordet som minns, epilog
- [x] F19 Prestanda och laddtider (molnsession, `claude/prestanda`): mätverktyg, tick sent i en lång match, laddning av en timslång match, paketets storlek och minnet. Kvar för Aron eller en kompis: prova på en vanlig bärbar dator, för här finns inget grafikkort
- [x] F20 Flerspelarläget på riktigt (molnsession, `claude/flerspelare`): hårdare prov, anslutning över internet utan att krångla med routern, lobby, chatt och pingar, lag, repriser att titta på. Kvar för Aron och en kompis i ett annat hem att prova: om routern öppnar porten av sig själv när man är värd, om inbjudan räcker för att komma in, hur väntan mellan klick och handling känns, och Tailscale enligt `docs/installera.md` om routern säger nej. Det har ingen gjort än
- [x] F21 Handboken och Gårdsboken (molnsession, `claude/handboken`): ett häfte som PDF byggt ur speldatan, och samma innehåll som en bok inne i spelet
- [x] F22 Trailern: manus, ett regiverktyg som spelar in filmen med ett kommando (`python tools/trailer.py`), och ett första utkast i `docs/trailer/`. Spelas in om efter F7a, F15 och F16; vad som ska bytas då står i `docs/trailer/README.md`
- [x] F23 Utgåvor och distribution (molnsession, `claude/utgavor`): versionsnummer, utgåveflöde till GitHub, Windows, Mac och Linux för en kompis som inte är programmerare, besked när en ny version finns, automatiskt sparande under spel och en egen startbild. Exportflödet är kört på GitHub (23 december, körning 51393241137): alla paket startade, också på en Mac med Apple-processor. Flödet Utgåva är inte kört än
- [x] F24 Felsökning med nya ögon (molnsession, `claude/felsokning`): fel som ingen har hittat, med test som faller och rättning, utanför strid och datorspelare. *Klart 24 december:* nio vakter som går i varje testkörning, och ett tjugotal fel funna och rättade med ett test som föll först. Det som är funnet men inte rättat står i `docs/granskning/felsokning.md`
- [x] F25 Gränssnittets finish (granskningen av toppklass, punkterna 5, 6, 8 och 9): egna typsnitt i stället för spelmotorns, ramar och ikoner i dubbel storlek, folk går att klicka på (vem, vad hen gör, humör), Algot och Holger heter Algot och Holger, hjälpen på marken ritas som krita och pinnar i stället för genomskinliga fyrkanter, rådgivarens bubbla täcker inte huset den pekar på, och folkflikens ikon ritas om (startbilden gjordes i F23)
- [x] F26 Måltiden vid kafferepet (punkt 4): att äta tar tid i reglerna och syns, så att det sitter folk vid bordet. Regeln görs av balanssessionen (F7a). 15 sekunder per portion och sex platser
- [x] F27 Husen är inte stämplar (punkt 7): två eller tre varianter per hus, med olika lappar, fläckar och saker runt knuten
- [x] F28 Klockan (granskningens fråga före F15): en match börjar klockan sex på morgonen, och ett uppdrag på sin riktiga veckodag. Görs av balanssessionen (F7a), liksom regeln att bärare håller sig på stigen
- [x] F29 Ingen blir hamrad på vid bygget (Arons synpunkt 24 december på klippet "villa", molnsession, `claude/f29-de-som-vantar`): när ett hus byggs står de hantlangare som väntar på material så att de ser ut att bli slagna av dem som hamrar (`game/View/Crew.cs`, bygget i `BuildingView.cs`). Den som väntar står eller sitter vid sidan av, och den som hamrar står vänd mot det hen slår på. Bara vy. *Klart 24 december:* felet satt där plankor görs för hand när virket är slut, två och två med hammaren mot varandra bland dem som väntade. Var och en har nu sin plats, och den som väntar går åt sidan. Småsakerna hos den som står stilla blev lugnare på köpet
- [x] F30 Det som växer viker undan (Arons synpunkt 24 december, molnsession, `claude/f30-viker-undan`): hallonrevorna böjs undan en för en, och säden läggs i en fåra som sakta reser sig, i stället för att allt plattas ihop och studsar upp (`game/View/Undergrowth.cs`, `Thicket.cs`, `Straw.cs`). Bara vy. Film och bilder: `docs/stilprov/f30-*`
- [x] F31 Ljudet för det nya: det som har byggts sedan F11 och saknar ljud eller har ett som inte passar längre (slagen med ansats och träff i F9, bygget i många steg och rivningen i F14, snåret och revorna som viker undan, Sixten och Major som spejare, den man klickar på, lägrens egna enheter). *Klart 25 december (molnsession, `claude/f31-ljud`):* regnet, slagen och pareringarna när de syns ta, larmet när ett hus håller på att tas, snårets klocka, bygget, rivningen och raset, måltiden, lägrens egna enheter, Sixten och Major, kråkan, grodan, ugglan och mejeribilen. Förteckningen före och efter står i `docs/ljud/forteckning.md`, och hörprovet åt Aron är `docs/ljud/horprov.mp3`. Aron har inte lyssnat än
- [x] F32 Hus i backe står på egen grund (Arons synpunkt 25 december, molnsession, `claude/f32-husgrund`): avsatsen för hela tomten med stödmur, skuren slänt och trappa tas bort. Helst får bara själva huset en egen grund som är olika hög efter hur marken faller, och det som hör till huset (travar, verktyg, hagar, små uthus) står direkt på backen. Blir det krångligt eller rörigt: tillbaka till marken som är grävd plan, utan mur och trappa. Bara vy och bilder, inga regler. Se `docs/beslut.md`, Arons synpunkter 25 december. *Klart 25 december:* det blev det första alternativet, för alla hus i båda lägren, också under bygge, rivning och ras. Mur, slänt och trappa är borta ur spelet. Före och efter: `docs/stilprov/f32-*`
- [x] F33 Djur och fordon från alla håll (Arons synpunkt 25 december, molnsession, `claude/f33-fran-alla-hall`): Sixten och Major har bara en sidovy när de går, och ser konstiga ut på väg uppåt och nedåt. Först en förteckning i bild över allt som rör sig på kartan och vilka vyer det har. Sedan vyer framifrån och bakifrån, de viktigaste först: Sixten och Major, förbanden med djur och hjul, gårdens djur. Bara vy och bilder. *Klart 25 december:* Sixten och Major, gårdens djur, vakthunden, rådjuren och alla förband med djur och hjul har tre vyer. Haren, kråkan, svalan, grodan och det gömda syns bara från sidan, med flit. Före och efter: `docs/stilprov/f33-*`. *Andra delen, samma dag:* ekipagen vrids genom svängen i tio vinklar, flaggan sitter fast baktill, och gårdens djur är sedda i en riktig match. *Tredje delen, samma dag:* ett prov med åtta riktningar för en bärare och en räfsa, bakom `--riktningar=8`. Väntar på Aron: domen och kostnaden står i `docs/beslut.md`
- [x] F34 Mejeribilen och hjulspåren (Arons synpunkt 25 december, molnsession, `claude/f34-hjulspar`): bilen ska rulla mjukt längs vägen och genom kurvorna, och spåren efter hjul (mejeribilen, traktorn, cyklarna, skrindan, ångpiskan) ska växa fram jämnt bakom hjulen och följa vägen de tog, inte komma en ruta i taget. Bara vy
- [x] F35 Dörrar, fönster och tak i rätt ordning (Arons synpunkt 25 december, molnsession, `claude/f35-husens-delar`): på vissa hus ligger ett fönster utanpå en öppen dörr eller en dörr utanpå ett tak. Ett ark över alla hus i båda lägren och alla utföranden, med dörrarna stängda och öppna, under bygget och som tagna, och sedan rättning av varje fel. Bara vy och bilder. *Klart 25 december:* alla 37 hus i 146 utseenden är genomgångna. Dörrar och andra rörliga delar göms där taket, balkongen eller en sak är målad framför dem, portbladen ligger framför fönstren, fönstrens ljus slutar vid takfoten, och den som går in försvinner bakom dörrposten. `python3 art/ordning.py` säger till om något hamnar fel igen. Före och efter: `docs/stilprov/f35-*`
- [x] F36 Allt som går får sneda vyer (Arons beslut 25 december, molnsession, `claude/f33-fran-alla-hall`): allt folk och alla soldater i båda lägren får vyerna snett framifrån och snett bakifrån för gång, bärande och stillastående, soldaterna också i strid, och djuren likaså. Arbetet på fast plats lämnas. Växeln `--riktningar` tas bort. Bara vy och bilder. *Klart 25 december:* folket och soldaterna i första delen, djuren och rådjuren i den andra. Alla vrids ett åttondels varv i taget, också i strid, och det finns bara ett sätt i koden
- [x] F37 Cyklarna och ekipagen i strid (Arons synpunkt 25 december, molnsession, `claude/f34-hjulspar`): Cykelkåren stormar på cykeln men kliver av och slåss till fots med räfsan, hjul som rullar lämnar spår också kring en strid, och de andra ekipagen och djurförbanden ses över så att ingen slåss genom att studsa på stället. Bara vy och bilder. *Klart 25 december:* cyklisten hoppar av, slåss som Räfsbrigaden och sitter upp igen, hjulspåren går ända in i striden och ut, och traktorn, skrindan, ångpiskan, Rosa, suggorna, hönsen och gässen har fått var sitt sätt att slåss. Vad var och en gör står i `docs/beslut.md`
- [x] F38 Vinden och röken (Arons beslut 25 december, molnsession, `claude/f38-vinden`): en vind i byar som gräset, säden, träden, tvätten, flaggorna och röken följer, och röken i flera utföranden som Aron väljer mellan. Bara vy. *Klart 25 december:* en vind med styrka och håll efter matchens frö, klockan och vädret, i byar som driver över kartan, och ljudet följer den. Röken ritades i fyra utföranden. *Klart 26 december:* Aron valde bolmarna, de andra är borta, och traktorn och Ångpiskan ryker på samma sätt
- [x] F39 Stridens egna rörelser, och folk som märker vad som händer (Arons idé och beslut 25 december, molnsession, `claude/f39-liv-i-figurerna`): sällsynta, gärna roliga varianter av slagen, och reaktioner på regn, färdiga hus, strid intill och seger. Bara vy. *Klart 25 december:* omkring femtio egna rörelser för folket, djuren och ekipagen i strid, alla med träffen där simuleringen slår, och folk som märker regnet, striden bredvid, det färdiga och det tagna huset. Riggen läses en rörelse i taget och tar halva minnet. Ljuden till dem kom efteråt (`claude/f40-roster`)
- [x] F40 Röster utan ord, och musikens varianter (Arons beslut 25 december, molnsession i miljön hallonkriget, `claude/f40-roster`): läten när man väljer och ger order, först som prov i film, och fler varianter av den lugna musiken. Bara ljud
- [x] F41 Vädrets ögonblick, natten, vattnet och menyerna (Arons beslut 25 december, molnsession, `claude/f41-ogonblick`): åska, regnbåge och mark som torkar, nattfjärilar och fönsterljus, vass och ringar i vattnet, och sidor som bläddras i menyerna. Bara vy. *Klart:* besluten står i `docs/beslut.md`
- [x] F42 Ett prov på Android (Arons fråga 25 december, molnsession i miljön hallonkriget, `claude/f42-android`): en apk för en Lenovo Tab P11 Plus som startar och går att spela med mus, det minsta av pekstyrning (nyp, två fingrar, tryck och håll), mätt minne och fart så långt det går utan platta, plattan som gäst mot en dator, testerna på ARM, och en sida i `docs/installera.md`. Hör till första utgåvan sedan den 27 december (Arons beslut). *Klart, men inte provat på en riktig platta:* vad som är provat och hur står i `docs/surfplatta.md`, besluten i `docs/beslut.md`. Aron provar när han är hemma
- [x] F43 Arbetet vid husen (Arons fråga 26 december, molnsession, `claude/f43-arbetet`): gå igenom rörelser och animationer för folk och föremål vid varje hus när arbete utförs, hitta det som ser konstigt eller ologiskt ut och rätta det. Bara vy. *Klart 26 december:* alla utom vedkastaren stod vid dörren och arbetade i luften medan husets redskap gick av sig själva. Nu har nitton hus egna arbetsställen, handen håller i redskapet och slaget hörs när det tar. Del två samma dag: de tysta husen har fått ljud, slaktaren rakar i röktunnan mellan omgångarna, och det som var kvar i granskningen är gjort. Aron såg filmerna och pekade ut hinken utanför brunnen, bagaren på väggen och gässen på gärdsgården: de är rättade, och en andra genomgång bildruta för bildruta hittade 27 fel till av samma slag. Tre anmärkningar till från Aron är också rättade: armen vid brunnen, brödkakorna på stången och liens egg. Fynden med bilder före och efter: `docs/granskning/arbetet-vid-husen.md`
- [ ] F44 Pekstyrning fullt ut på plattan (Arons beslut 26 december, molnsession i miljön hallonkriget, `claude/f42-android`): listan i `docs/surfplatta.md` görs, med musen kvar som den är; ges ut som apk i delsteg som Aron provar. Hör till första utgåvan sedan den 27 december (Arons beslut). *Del ett klar:* kartan. *Del två klar:* raden överst och arméfliken. *Del tre klar:* rutan med förklaringar. *Del fyra klar:* texterna. *Del fem klar:* vägen in i en match. *Del sex klar:* mus och finger om vartannat. Kvar: det Aron säger när han har provat
- [ ] F45 Telefonen (Arons beslut 26 december, efter F44): ett eget, mindre gränssnitt för en liten skärm, byggt på greppen från F44. Hör till första utgåvan sedan den 27 december (Arons beslut). Delstegen står i `docs/surfplatta.md`, Telefonen. *Alla sex delarna klara:* kartan får skärmen, det som ligger över den tar mindre plats, sidorna i lådan går att träffa, menyerna går att träffa och läsa, lobbyn och pratet har fått en skärm var, och slutet, dagboken och Gårdsboken går att läsa
- [x] F46 De stora tecknade bilderna (Arons anmärkning 26 december, molnsession, `claude/f46-bilderna`): startbilden, bilderbokens bilder före och efter varje uppdrag, epilogen, tidningens foton, pjäserna på kartbordet och slutscenen. Bara bilder. *Klart:* djuren sitter, händerna håller i det de bär, husen står på marken och inget är avskuret på sidan i spelet. Fynden bild för bild står i `docs/granskning/bilderna.md`. *Andra omgången:* tre bilder till, och bilderboken, tidningen och eftertexterna går att se och läsa på telefonen och plattan
- [x] F47 Texternas ton och Gårdsbokens armésida (Arons frågor 26 december, molnsession, `claude/f47-texterna`): ett ark med stilprov som Aron väljer ur, rena fel i alla texter rättade, och armésidan uppdelad efter gård. Bara text och vy. *Del ett klar:* arket ligger i `docs/granskning/texterna/stilprov.pdf`. *Del två klar:* felen står i `docs/granskning/texterna/rattat.md` och besluten i `docs/beslut.md`. *Del tre klar*, i den blandning Aron valde samma dag: boken, Sixten och Major (råden, dagböckerna, grannens hus), berättaren, tidningen och de rader i kampanjen som slutade med en kvickhet. Urval före och efter: `boken.pdf`, `figurerna.pdf` och `berattaren.pdf` i `docs/granskning/texterna/` *Namnen, 27 december:* Grållen, Vita divisionen, Gåsskvadronen och Chockhönsen (`docs/stilprov/namnen.jpg`)
- [x] F48 Lugnare vind på ängen, skugga över pölarna och träd som rör sig (Arons synpunkter 26 december från telefonen, molnsession, `claude/f38-vinden`): pölarna, det blöta och tjärnen mörknar under samma skugga som marken, byarna i gräset kommer då och då med svagare kontrast, molnskuggorna blir färre och mjukare, och träden gungar så att det syns när en by går igenom dem, också skogen utanför kartan. Bara vy. *Klart 26 december:* en by kommer en eller ett par gånger i minuten en vanlig dag, gräset svänger hälften så mycket i ljus, och inställningen Träden i vinden är av från början bara på en surfplatta, där ingen har mätt det än
- [x] F49 Det gömda tränger sig inte på, och mindre text för en ny spelare på telefonen (Arons ord 27 december, molnsession, `claude/f47-texterna`): radion talar till den som lyssnar, flygplanet väntar tills det är fritt, råden på telefonen kommer när kartan har varit fri en stund, och ett tryck på ett hus når det gömda också med fingrarna. Reglerna är orörda. *Klart:* talen står i `docs/beslut.md` och reglerna för det gömda i `docs/gomt.md`. Med fingrarna visar porträttet bara rådet, och en tass på bubblan väljer Sixten eller Major (`docs/stilprov/f49-portrattet.jpg`). Kvar: Aron väljer om råden ska vara kortare på telefonen (`docs/stilprov/f49-raden-korta.jpg`)
- [x] F52 Flera spelare på samma gård (Arons ord 27 december, molnsession, `claude/f52-samma-gard`): två eller fler styr en gård tillsammans, i lobbyn, matchen och när någon faller ifrån, på dator, platta och telefon. Reglerna och kontrollsummorna är orörda, nätets protokoll är 8. Besluten står i `docs/beslut.md`
- [x] F55 Hur fort och hur ett hus tas (Arons fråga 27 december och svar 28 december, molnsession, `claude/f55-ta-hus`): det tar längre tid att ta ett hus, lika länge på alla kartor, så att man hinner hem och försvara det. Mätningen och frågorna står i `docs/forslag/att-ta-hus.md`, talen i `docs/beslut.md`. *Inte gjort:* Arons idé om en inställning där vanliga hus slås sönder i stället för att tas. Hur den är tänkt står i beslutet
- [x] F7a Balansen efter snåret och närstriden, först av allt i F7: när F3 och F9 slogs ihop (regelversion 22) gav 200 matcher på Grannarna Torpet 59 % mot Storgården 41 %, 73 % av matcherna avgjordes vid snåret, och mätningen säger "inget varsel" i 98,5 % av matcherna. Tre tester är därför avstängda med en hänvisning hit och ska slås på igen: `TheComputerGravelsItsMainStreet`, `MatchesAreWonBothAtTheThicketAndByTakingTheStores` och `NobodyGoesHomeHungryInTheFirstFortyMinutes`. *Klart:* de tre testerna är på. Siffrorna före och efter står i `docs/beslut.md`
- [x] F7 Balans och stabilitet efter allt ovan: mätningarna om, speltest genom gränssnittet, och en ny omgång dagböcker som jämförs med den första. Kvar från O8 att rätta här, efter att närstriden är omgjord (F9): Hallonbacken (Torpet vann 35,5 % av 408 matcher, målet är 40–60), snabbstarten (Torpet 41,5 % av 400 efter O8, förut 52,3), matchernas längd på Grannarna (80,9 % inom 45–75 minuter, förut 92,6), och drängens fart (1,43 rutor per sekund, som är långt från designdokumentets 1,15). *Kvar efter F7a:* tio räfsor vid minut 30 slår en normal dator i drygt hälften av matcherna om logen byggs åtta minuter innan; Torpet vinner 53 procent på kartorna för två och 60 på Myrbäcken med snabbstart; siffrorna står överst i `docs/beslut.md`. *Slutrundan börjar 25 december* (Arons besked: inga nya funktioner efter planen, och det är upp till Claude tills han kan spela): femte speltestet genom gränssnittet (`claude/speltest-5`), en granskning av om helheten håller ihop (`claude/f7-helheten`), långa och hårda körningar (`claude/f7-stabilitet`), och den sista balansen (balanssessionen): Myrbäcken med snabbstart låg runt 60/40, och tio räfsor vid minut 30 slog en normal dator i 56 %. *Den sista balansen är klar* (regelversion 28): båda är rättade, den som följer rådgivaren vinner ungefär två matcher av fem på normal, och det som inte nådde målet står i `docs/beslut.md` (Den sista balansen). *Efter sjätte speltestet* (regelversion 29): fem fel till är rättade, Torpet vinner 49 till 52 procent dator mot dator på alla fyra kartorna för två, och nybörjaren vinner minst 38 procent på normal och 80 på lätt med båda lägren på varje karta. Det som inte nådde målet står i `docs/beslut.md` (Fem fel ur sjätte speltestet)
- [x] F8 Film: korta klipp med ljud ur riktigt spel, från första huset till slutscenen. *Klart 26 december:* huvudfilmen och den korta (också på höjden) i `docs/trailer/`, tagna om efter Arons synpunkter, senast den 28 december: 3 minuter och 19 sekunder och 57 sekunder. Den korta spelas också första gången spelet startas, och ur huvudmenyn. Hur det görs om står i `docs/trailer/README.md`

**Kontrollfråga:** vill någon spela en gång till i morgon? (Ingen dator kan svara på den. Dagböckerna mäter tystnad, val och genvägar; resten avgör Aron och kompisarna.)

## Tester

Testerna är det som gör att projektet går att driva med Claude Code utan att tappa greppet. De körs vid varje push.

| Test | Vad det kontrollerar | När |
| --- | --- | --- |
| Determinism | Två körningar av samma kommandon ger samma kontrollsumma, på Windows och Linux | Fas 0 och framåt, varje push |
| Beroenden | `sim` refererar inte Godot, inga flyttal, ingen `System.Random`, ingen `DateTime` | Fas 0 |
| Datavalidering | Alla JSON-filer följer schemat, varje vara har en källa, inga cirkulära kedjor | Fas 1 |
| Enhetstester per modul | Sökvägar, leveranser, recept, humör, strid, var för sig | Löpande |
| Ekonomitest | En gård från en byggordning producerar inom förväntat intervall per minut och fastnar inte | Fas 1 |
| Balanstest | Tusen matcher dator mot dator: vinstandel per läger 40–60 procent, matchlängd 45–75 minuter | Fas 3 |
| Reprisregression | Sparade reprisfiler från tidigare versioner ger fortfarande samma kontrollsumma, eller så har versionsnumret höjts med flit | Fas 2 |
| Avvikelsesökning | Verktyget som jämför två reprisfiler hittar ett planterat fel | Fas 4 |

Speltest med människor är en egen sak och sker vid varje kontrollfråga. Reprisfiler från speltesten sparas, eftersom de är det bästa underlaget för balansering.

## Att arbeta med Claude Code på det här projektet

Det som avgör om projektet går i mål är inte hur bra koden blir per session, utan att varje session börjar med rätt kontext och slutar med gröna tester. Därför:

- **`CLAUDE.md` är projektets grundlag.** Den innehåller determinismreglerna, mappstrukturen, kommandot för att köra tester, och regeln att speldata ligger i JSON. Den uppdateras när ett beslut tas.
- **En modul per session.** "Bygg leveranssystemet i `sim/Economy` enligt designdokumentet, med tester" är en bra session. "Bygg ekonomin" är det inte.
- **Designdokumentet ligger i repot** under `docs/`, exporterat som markdown, så att Claude Code kan läsa det avsnitt som gäller.
- **Tester före funktion.** Varje session börjar med att skriva testet för det som ska byggas. Det gör att sessionen vet när den är klar.
- **Determinismtestet körs alltid.** Det är den regel som är lättast att bryta av misstag och dyrast att laga sent.
- **Små commits med tydliga meddelanden**, en per avslutad uppgift i faslistan.
- **När något känns fel i spelet, skriv en reprisfil** och låt nästa session börja från den. Det är bättre än en beskrivning.

Jag kan själv driva sessionerna härifrån mot ett GitHub-repo, när du skapat det och kopplat det till projektet. Du behöver då bara spela, tycka och svara på kontrollfrågorna.

## Risker och motåtgärder

| Risk | Vad som händer | Motåtgärd |
| --- | --- | --- |
| Spelet går isär i multiplayer | Två spelare ser olika saker, matchen är förstörd | Determinism från fas 0, test på två operativsystem, kontrollsummor var 10:e tick, verktyg som hittar första avvikande tick |
| Grafiken tar för lång tid | Spelet är färdigt men fult i ett år | Platshållare från fas 2, riktig grafik i ordning efter synlighet, klippdockor i stället för bildrutor |
| Stilen håller inte | Vektorgrafik ser ut som vektorgrafik | Fas 0 är ett stilprov med en kontrollfråga. Faller det kan stilen bytas innan något ritats |
| Ekonomin är för svår | Ingen kommer till strid | Kampanjens fyra första uppdrag är utan strid, Sixtens varningar, balanstest i `sim.cli` |
| Bärarna fastnar | Gården stannar utan att spelaren förstår varför | Ekonomitestet i fas 1, synlig markering av proppar i vyn, Sixten säger till |
| Projektet tappar fart | Hobbyprojekt dör i tystnad | Små uppgifter, synliga framsteg, en spelbar version efter varje fas, testkvällar som mål |
| Prestanda | 400 gubbar per spelare går långsamt | Heltal, cachade sökvägar, leveranser var 5:e tick. KaM gjorde det 1998 på en Pentium |
| Godot-versionen ändras | API-brott mitt i projektet | Lås versionen i repot. Kärnan är oberoende av Godot och påverkas inte |

## Första veckan

Det här är vad som behöver hända för att fas 0 ska kunna börja, och vem som gör det.

- [ ] Aron: skapa ett privat repo `hallonkriget` på GitHub och koppla det till det här projektet
- [ ] Aron: installera Godot 4.4 (.NET-versionen) och .NET 8 SDK på din dator, så att du kan öppna och köra det jag bygger
- [ ] Claude: repots struktur, `CLAUDE.md`, `sim` med `GameState`, determinismtestet, GitHub Actions
- [ ] Claude: stilguiden och stilprovet (hönshus, pyssling, äng, pappersshader) som en körbar Godot-scen
- [ ] Aron: öppna scenen, titta, och svara på fas 0:s kontrollfråga

När kontrollfrågan är besvarad börjar fas 1, en modul i taget, i den ordning fasens lista anger.
