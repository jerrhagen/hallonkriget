# Spelet dog när det stängdes (31 december 2026, rättat)

Efter att hela Gårdsboken hade bläddrats igenom på telefonen dog spelet i vart tredje till vartannat avslut, med kod 134. Allt var sparat då, men på en telefon syns det som att appen "har slutat fungera".

## Vad det var

När alla noder är borta stänger motorn av C# (`CSharpLanguage::finalize`). Den går igenom allt som C# har haft hand om, släpper det på huvudtråden och tömmer sin lista över kopplingarna. **Skräpsamlarens städare** gör samma sak på sin egen tråd, och motorn varken säger till den eller väntar på den. Har den mycket framför sig släpper de två samma saker samtidigt, och listan försvinner under städaren.

Efter Gårdsbokens 158 sidor väntar 17 000 till 60 000 saker på städaren. En vanlig match lämnar så lite efter sig att den hinner klart, och därför syntes felet nästan bara här.

Ett spår med gdb visar det: tråden som dör heter `.NET Finalizer`, och huvudtråden är samtidigt inne i motorns avstängning av C#. Samma kapplöpning ger tre olika slut, beroende på vem som hinner först: `!rc_owner`, `!csharp_lang->script_bindings.is_empty()` och `signal 11` i `pthread_mutex_lock`. Hundratals rader `Leaked unsafe reference to object: <ArrayMesh…>` hör till samma sak: det är det som städaren inte hade hunnit med.

Det är alltså släkt med kraschen 26 december (nedan), men inte samma fel. Där avslutade spelet själv en bild för tidigt. Här är det motorn som stänger av för tidigt.

## Rättningen

`game/Scenes/Farewell.cs`, ett eget autoload så att det gäller varje scen och varje väg ut. När roten har lämnat trädet, i den här ordningen:

1. Det som spelet gör på andra trådar får bli klart (`Background.Finish`, högst en sekund).
2. Bilder som är beställda hämtas, så att ingen läses längre.
3. Skräpsamlaren får stå still (`GC.TryStartNoGCRegion`). Där det inte går samlas allt en sista gång i stället; så lär det bli på Android, som har en annan skräpsamlare.
4. Städaren får bli klar, högst tre sekunder. Huvudtråden tömmer ritarens kö under tiden, eftersom städaren kan behöva den.

Punkt 3 behövs. När motorn släpper noderna blir nästan allt skräp på en gång, och samlas det mitt i avstängningen är städaren igång igen:

| Bokprovet på telefonen, utan fönster | Dog |
| --- | --- |
| Utan något av det | 6 av 12 |
| Bara vänta in städaren | 7 av 16 |
| Samla allt en sista gång och vänta in städaren | 0 av 16 |
| Stoppa skräpsamlingen och vänta in städaren | 0 av 16 |

Efter hela Gårdsboken tar avskedet knappt två tiondelar när datorn inte gör något annat.

## Räkningen

| 30 avslut av varje | Före | Efter |
| --- | --- | --- |
| Bokprovet på telefonen, utan fönster | 14 dog (en tidigare omgång: 6) | 0 |
| Bokprovet på telefonen, med fönster (xvfb) | 14 dog | 0 |
| Bokprovet på plattan | 0 | 0 |
| Bokprovet på datorn | 0 | 0 |
| Bokprovet på telefonen, bara de tio första sidorna | 0 | inte kört |

Gränsen går alltså vid hur mycket som ligger och väntar, inte vid telefonen som sådan: ett slagfält på telefonen, avslutat med knappen Avsluta, har också dött så här på main, och med `skrapslut` (nedan) dör datorns gård.

`$GODOT --headless --path game --fixed-fps 10 --resolution 2424x1080 -- --karta=grannarna --telefon --bok=stugan --klicka="v5;bokprov;slut"; echo $?`

En större omgång senare samma dag, med samma argument: 41 av 100 dog på main och 0 av 100 med rättningen. Med Kartans upplösning på Halv, som ritar världen på en egen `SubViewport`, dog 0 av 30 utan fönster och 0 av 30 med.

Fyra spel gick samtidigt. Ett enda avslut som går bra säger inget: låt minst tolv gå.

**Kvittona.** `Pictures` och `HousePictures` hämtar nu allt de har beställt. Raden om ObjectDB kommer ändå kvar ibland, med ett enda litet kvitto. Det är motorns: blir lästråden den sista som släpper kvittot tar den inte bort det (`resource_loader.cpp:489` i 4.4.1). Därför tål slumpklicken raden fortfarande.

## Vakten

- **Slumpklicken stänger spelet som en spelare gör** och faller om det slutar med en annan kod än noll eller inte stängs på en minut. Förut dödade den spelet själv, så ingen såg hur det gick. `sidor` bläddrar också igenom hela Gårdsboken, med och utan `--telefon`.
- **Steget `skrapslut`** i `--klicka` avslutar med 600 000 saker kvar åt städaren. Utan rättningen dog 8 av 8, med den inget av 12. Slumpklicken i match, uppdrag, meny och slut stänger så.
- `tools/processer_prov.py` provar att ett spel som säger sig vara klart och sedan slutar med 134 räknas som ett fel.

## Uteslutet, och kvar att veta

- **Ljudets mixer, ritaren och en `SubViewport`** är inte med i spåret, och inget av det ändrades. Bilder på väg in är inte heller orsaken: motorn väntar själv in alla läsningar innan den stänger av C# (`ResourceLoader::clear_thread_load_tasks`).
- **Fyra spel hängde sig samtidigt på main** (kod 124, efter 200 sekunder) när loggen redan var färdig, och ett av dem hade kraschat som ovan. De var alla i samma omgång om fyra, medan ett bygge gick bredvid. Det kom inte igen i 42 nya försök på main med gdb redo, och inte i de 120 avsluten på main efter det, så det är inte förklarat. Med rättningen har det inte hänt.
- **Ett spel dog mitt i boken**, inte i avslutet: `malloc(): corrupted top size` tio sekunder in, en gång när rättningen granskades, utan fönster och utan minnesdump. Det kom inte igen: 0 av 200 på grenen med samma argument (100 här och 100 hos granskaren, med minnesdump påslagen), och på main 0 av 230. En enda gång räcker inte för att säga om det hör till grenen. Den troliga orsaken, inte visad, är låtsasritaren igen: dess bildregister växer med `memrealloc` utan lås, medan flera trådar läser bilder. Det gör main också. Det enda i rättningen som rör en pågående match är kvittona: medan huvudtråden väntar på en beställd bild vid starten tömmer `LoadThreadedGet` ritarens kö, vilket `GD.Load` inte gör. `HousePictures` har alltid hämtat så. Med fönster har registret ett lås. Kommer det igen: slå på minnesdump (`ulimit -c unlimited`) och se efter om det är en lästråd.
- **Den tomma brusbilden** (`MarkField`) hör inte hit, för den kommer när matchen startar. Den troliga orsaken, som inte är visad: utan fönster har motorns låtsasritare inget lås på sitt bildregister (`RID_PtrOwner` utan `THREAD_SAFE` i `servers/rendering/dummy`), så en fråga medan andra bilder läses kan få ett tomt svar. Den riktiga ritaren har låset. Det är samma sak som i `HouseArt.AddParts` längre ner.
- **Kraschen i ljudtråden** hände mitt i ett spel och hör inte hit. Den är förklarad och rättad senare samma dag (sök på "ljudtråden är förklarad").
- **På en riktig telefon är rättningen inte provad.** Android har en annan .NET, och vägen utan `TryStartNoGCRegion` är bara provad på Linux.

---

# Kraschen "rc_owner is true" (26 december 2026)

Slumpklicket hittade en krasch i själva motorn, en gång av två körningar med samma frö. Den är förklarad, går att få fram när man vill och är rättad.

```
ERROR: FATAL: Condition "!rc_owner" is true.
   at: _instance_binding_reference_callback (modules/mono/csharp_script.cpp:1246)
ERROR: Caller thread can't call this function in this node (/root).
handle_crash: Program crashed with signal 4
```

## Vad det var

Husens bilder släpps av `HousePictures.Sweep` på huvudtråden, i varje bildruta, när räknaren säger att ingen annan har dem. Den som sist hade en bild är oftast ett material: bygget, dörren eller delen som satt framför huset. Materialet är C#-kodens, och det tas bort av **skräpsamlarens städare, på en egen tråd**. Också det lilla omslaget kring bilden i `SetShaderParameter(namn, bild)` släpps där.

När städaren lämnar en bild ifrån sig räknar Godot först ner räknaren till ett, och går sedan till bildens koppling till C# för att göra den svag. Däremellan ser bilden ledig ut. Frågade huvudtråden just då avslutade den bilden, kopplingen försvann, och städaren hittade ingen ägare. Då stänger motorn av sig själv. Meddelandet om `/root` är bara kraschens egen följd: den hände inte på huvudtråden.

Det hade inget med sparningen att göra, inte med klicken och inte med en gård som byts ut. Luckan är kortare än en tusendels millisekund och öppnas några gånger per match, så det gick bra i de allra flesta matcher. I det färdiga spelet saknas motorns kontroll, och där hade städaren i stället läst ur minne som inte längre var bildens.

## Hur det är visat

| Prov | Gamla koden | Nya koden |
|---|---|---|
| Ett eget Godotprogram på trettio rader, samma motor: en bild i ett material som ingen behåller, avslutad så fort räknaren säger ett | Samma krasch, samma rader, i 12 körningar av 12, efter några tusen bilder som mest | Ingen på 91 000 bilder när huvudtråden först låter städaren bli klar |
| Godot 4.4.1 byggd ur källkoden med en mätpunkt som säger till när något avslutas medan en annan tråd är mitt i att släppa det, och som håller luckan öppen i tre tusendelar | Vanligt slumpklick: 4 träffar på 3 000 steg. Med `--skrap 40`: 4 000 på tjugo sekunder, alla husbilder, alla på huvudtråden | Inga, på knappt 9 000 steg i match, uppdrag, meny, slut och med `--skrap 40` |
| Vanliga motorn, `slumpklick.py match --skrap 40`, två till fyra samtidigt | 9 spel av 48 dog | Inget av 51 |
| Vanliga motorn, dator mot dator i fyrtio sekunder med `--skrap=40`, fyra samtidigt, med `DOTNET_GCgen0size=0x800000` | 13 av 26 dog | Inget av 36 |
| Samma, utan den inställningen | 2 av 10 dog | Inget av 12 |

Inställningen låter skräpsamlaren gå oftare. Den stod i miljön i proven med vanliga motorn, också när slumpklicken gick. Den behövs inte. När den styrande sessionen gjorde om provet före sammanslagningen, på en annan dator, dog 7 av 12 med inställningen och 10 av 12 utan, och inget av 12 med rättningen. Hur ofta det händer beror alltså mer på datorn än på inställningen. Tio av de 26 gick på main med bara den gamla `HousePictures.cs` (och `Holds`, som slitaget frågar), och åtta med en tidigare version av slitaget. Så här gick en körning, med ett nytt frö varje gång. Den som dör slutar med 134 och skriver `rc_owner` eller `signal 11`:

```
env -u DISPLAY DOTNET_GCgen0size=0x800000 $GODOT --headless --path game -- --karta=grannarna --fro=2 --snabbstart \
    --spola=5 --skrap=40 --dator --ljudprov=/tmp/prov.wav --ljudsekunder=40
```

## Rättningen

`HousePictures.Sweep` släpper i två steg. En bild som bara finns kvar där får vänta tills städaren har arbetat undan allt den har framför sig (`GC.WaitForPendingFinalizers`, på en annan tråd så att ingen bildruta väntar), och avslutas sedan om den fortfarande är ledig. Den som ber om bilden under tiden får behålla den. När bara `HousePictures` har bilden kan ingen annan ta tag i den, så det som var på väg är klart när städaren är klar: luckan är borta och inte bara mindre.

Plattans markbilder (`GroundPatterns`) hade samma sak på ett ställe: en lista med bilder lämnades åt städaren medan bilderna avslutades. Listan släpps nu direkt.

## Allt som går på en annan tråd

Alla ställen är genomlästa. Ingen av dem rör en nod, och ingen läser med `GD.Load`.

| Var | Vad det gör där | Svaret |
|---|---|---|
| `Spel.Prepare` | spelar upp en sparad match eller en repris, i ren C#. Ett hopp i en repris räknas alltid på en kopia (`ReplayMatch.At`), för den som visas läses varje bildruta | hämtas av huvudtråden, som själv gör gården. Gården står still så länge, och ljudet är tyst (`Spel.Loading`) |
| `TerrainProps.Survey` | eken, dikena och skogen utanför kartan: tal i egna listor, ur ark som redan är lästa | `Finish` väntar in det innan något ställs ut |
| `GroundView.BuildNow`, `Icons.Prepare` | räknar hörn och ikoner på alla kärnor medan huvudtråden väntar | noder och texturer görs efteråt på huvudtråden |
| `DollLibrary.Begin` | läser riggen (JSON) | arken hämtas på huvudtråden |
| `LightPictures` (plattan, telefonen) | läser en bildfil till en egen `Image` | texturen görs på huvudtråden |
| `AutoSaves` | packar ihop matchen, skriver filen och bilden bredvid, ur en egen kopia | bara ett felmeddelande, som läses av huvudtråden |
| `EnetTransport.LookUp`, `RouterPort` | slår upp en adress, frågar routern (en egen `Upnp`) | text och tal |
| `Pictures.Begin`, `HousePictures.Ask` | Godots egna lästrådar | när `LoadThreadedGet` ger ifrån sig bilden är lästråden klar med den, eller så håller motorn själv kvar den, och då avslutas den inte (läst i motorns källkod) |
| Skräpsamlarens städare | släpper det som C# inte längre når | **det här var felet** |

## Vakten

- **`--skrap=40`** (slumpklicket och spelet) gör nu tre saker: städaren är långsam, som förut; allt som börjar med `Background.Run` kommer upp till fyrtio millisekunder sent; och husens bilder lånas, används och släpps flera hundra gånger i sekunden medan `Sweep` frågar så tätt det går (`PictureWear` i `SlowCleaner.cs`). Med den gamla koden dog då ungefär vart femte spel i slumpklicket, och vartannat till vart femte av dem som bara fick gå i fyrtio sekunder. Ett enda spel som går bra säger alltså inte mycket: låt minst tolv gå, fyra åt gången.
- **`ThreadTests`** faller om något i `game/` börjar arbeta på en annan tråd utan `Background.Run`, eller själv frågar räknaren om en bild är ledig.

Mätpunkten i motorn ligger kvar som `docs/granskning/motorprov.patch`, om något liknande dyker upp: hämta Godots källkod för `4.4.1-stable`, `git apply` patchen, bygg med `scons platform=linuxbsd target=editor module_mono_enabled=yes debug_symbols=yes` (en knapp halvtimme på fyra kärnor) och lägg `GodotSharp` från den vanliga hämtningen bredvid. Spelet går i den som vanligt med `GODOT=…`. `HK_LATE=3000` håller luckan öppen i så många mikrosekunder, `HK_GAP=200` gör detsamma när C# får sitt omslag, och `HK_LOG=fil` får en rad för varje farligt släpp, med tråden och slaget av objekt.

På vägen hängde sig ett spel av femtio i provet. Det var inte spelet: en repris hade nått sitt slut, och provverktyget väntade på att klockan skulle gå. `Regi` vet nu att en repris tar slut, och samma spel, som hängde sig fyra gånger av fyra både med gammal och ny kod, går igenom.

Kvar att veta om: det som är sagt om lästrådarna gäller Godot 4.4.1. Byts motorn ska `slumpklick.py match --skrap 40` gå en halvtimme.

**Utan fönster är det inte alltid spelets fel (27 december).** Ett slumpklick på telefonen med `--skrap 40` dog ett spel av sex med samma rad, `!rc_owner`, men i en av motorns egna lästrådar, mitt i att den lade en bild i minnet (`CompressedTexture2D::load` i stacken). Motorns ritare för `--headless` delar ut nummer till bilder utan lås. I ett litet prov där fyra trådar gjorde bilder dog den 6 gånger av 6, och med fönster 0 av 6, med 1,2 miljoner bilder. Det är troligen samma sak, men det är inte visat för just den kraschen. Med samma frön dog sedan inget av 48 spel på main och inget av 48 på grenen. Kommer den igen: se efter i stacken om det är en lästråd, och kör om med fönster (`xvfb-run`) innan något ändras i spelet.

**En krasch i motorns ljudtråd, inte förklarad (29 december).** Ett slumpklick på telefonen utan fönster (`match --platser --telefon`, frö 9326) dog efter 1 120 steg med `signal 11` och raden om `/root`, men utan `rc_owner`. I stacken finns bara motorn, och adresserna ligger vid `servers/audio_server.cpp`: tråden som blandar ljudet. Med samma frö dog sedan inget av 46 spel på grenen och inget av 46 på main, så det går inte att säga om den är gammal. Grenen ändrade inget i ljudet. Kommer den igen: jämför stacken (`0x38efc6c`, `0x393ef8f`, `0x4c85aa1` i 4.4.1 för Linux) och se vad som slutade spela just då.

**Kraschen i ljudtråden är förklarad och rättad (31 december).** Den kom minst åtta gånger till, hos granskare med överlastade datorer. Det är ett fel i motorn som spelet kan gå runt.

*Vad det var.* Varje ljud som spelas har en liten lista med sina bussar och volymer (`bus_details` i `servers/audio_server.cpp`). När en volym ändras, och varje gång ett ljud på kartan panoreras om, lägger huvudtråden dit en ny lista och ställer den gamla på kö. Den kastas i den andra bildrutan efter bytet (`AudioServer::update`). Tråden som blandar ljudet läser pekaren till listan och kopierar den sedan (`_mix_step`), utan lås, och ingen frågar om den är klar. Är datorn så upptagen att tråden får stå still mitt i kopian medan två bildrutor går, läser den minne som inte längre är listans. Det är alltså volymerna som utlöser det, inte hur bussarna är uppställda, och spelet ändrar volymer i varje bildruta: musiken, bakgrunden, motorerna och allt som låter från en plats på kartan. Utan fönster är bildrutorna korta, och därför kom det i proven.

*Hur det är visat.* Motorn utan symboler går att läsa som maskinkod (`objdump -d`). `0x393ef08` är stället efter anropet som kopierar ett bussnamn, i en slinga om sex namn, och det är just den listan. `0x38efc6c` från den 29 december är uppslaget av en buss med ett namn ur samma kopia, så det var samma krasch. `0x4c85aa1` är blandningen som kallar på den. `docs/granskning/ljudlucka.c` är ett litet bibliotek som låter tråden sova i tjugo tusendelar just där, i den vanliga motorn. Då kommer samma felspår (`47abd78 393ef08 4c85aa1 3bdd497`) när man vill, både i spelet och i ett tomt Godotprojekt som bara ändrar volymer.

*Rättningen.* `GameAudio.LetTheMixerPass` går först i varje bildruta och väntar tills blandaren är klar med det varv den är i. Mellan bytet av en lista och kastandet ligger alltid en sådan väntan, så när listan kastas kan ingen läsa den längre. Det är inte en mindre lucka utan ingen alls. Frågan den ställer (`AudioServer.GetTimeSinceLastMix`) är bara ett sätt att ta och släppa blandarens lås.

*En sak till på vägen.* `AudioServer.AddBus` lägger in bussen utan lås, medan blandaren kan gå igenom dem. Radions och filmens bussar lades till mitt i spelet. Nu läggs alla till vid starten medan blandaren står still, och därefter ändras bara volymer. När filmen är slut väntar spelet också in blandaren innan den tas bort, för den frågas direkt från den tråden. Ingen krasch har setts av något av det. `MixerTests` vaktar både väntan och bussarna.

| Dator mot dator med snabbstart och platser, 20 sekunders spel, utan fönster | Före | Efter |
| --- | --- | --- |
| Vanliga motorn med luckan öppen (`ljudlucka.c`) | 26 av 100 dog | 0 av 100 |
| Vanliga motorn, last 46–47 på fyra kärnor, 4 × 30 spel varvat | 0 av 120 | 0 av 120 |

Den vanliga motorn dog alltså inte heller före rättningen i det här lastprovet, så den raden visar ingenting om rättningen. Granskarna hade en last omkring 190 och fick 5 av drygt 330. Det som visar rättningen är den översta raden och att en väntan alltid ligger mellan bytet och kastandet.

*Priset.* Väntan är mätt i spelet (dator mot dator, 6 000 bildrutor utan fönster): 0,015 millisekunder i snitt och 0,003 i mitten. Ungefär femtio bildrutor av tre tusen väntar längre än 0,05, och den längsta väntade 2,1. `tools/matspelet.py ny timme` före och efter ger lika många ritanrop, ting, noder och megabyte. I vyn en timme in och närmast inzoomat låg tiderna däremot högre med den nya koden, och där är de mätta om, varvat (kod per bildruta i millisekunder, ritat av processorn):

| | Körningar | Snitt | Spridning |
| --- | --- | --- | --- |
| Före | 6 och 8 | 2,00 och 2,00 | 0,13 och 0,16 |
| Före, samma kod i en annan mapp | 8 | 2,02 | 0,12 |
| Efter | 6 och 8 | 2,16 och 2,07 | 0,19 och 0,13 |
| Efter, med väntan borttagen | 8 | 1,90 | 0,18 |

Väntan mätt för sig i samma vy är 0,02 i snitt, och den värsta 2,9. Skillnaden i tabellen är större än så, 0,05 till 0,17, och ligger åt samma håll varje gång, men den är inte större än spridningen mellan två körningar. Räkna med högst två tiondels millisekund av de sexton en bildruta har. På Mac och Android hoppar motorn över ett varv om låset är upptaget just när ljudkortet frågar. Spelet håller det några hundradels mikrosekunder per bildruta, så räknat blir det ett hack på en hundradels sekund ungefär varannan timme. Det är räknat och inte hört: ingen av dem har funnits att prova på.

*Ljudet är lika.* Två inspelningar i filmläget (`--write-movie`, där ljudet blandas i takt med bildrutorna och blir detsamma varje gång) med `--ljudprov --ljudfro=7 --stammar`: en match på tjugo sekunder, och radion i fönstret (`--gomt=radion`). Hela mixen, musiken, rösterna och resten är lika byte för byte före och efter.

*Kvar att veta.* Kopian räknar också upp ett tal i det som namnet pekar på. Pekar det på skräp skriver den i någon annans minne, så kraschen kan ha sett ut som något annat, till exempel `malloc(): corrupted top size` i boken (ovan). Det är en möjlighet och inte visat. Felet finns kvar i Godot 4.5, 4.6 och i motorns huvudgren den 31 december 2026 (läst i källkoden), så väntan ska vara kvar om motorn byts. Den rätta lagningen hör hemma där: `AudioServer::update` ska inte kasta en lista förrän ett helt varv har gått. Adresserna i `ljudlucka.c` gäller bara 4.4.1 för Linux.

**Ljud som blev kvar när spelet stängdes (30 december, rättat).** Ungefär en gång av fyra skrev spelet "resources still in use at exit" i proven utan fönster. Det som var kvar var de uppspelningar som lät när spelet stängdes: bakgrundens slingor, musiken och ibland ett läte. Spelarna stannade och släppte sina ljud i `GameAudio._ExitTree`, men motorn håller en egen lista över det som låter, och den töms bara av tråden som blandar ljudet, nästa gång den går ett varv. Utan fönster går den ett varv ungefär var nittionde millisekund, så det var en kapplöpning med resten av avslutet. Därför hjälpte det inte att tysta ljuden först. Nu väntar `GameAudio.LetTheMixerFinish` in ett helt varv, högst 0,4 sekunder. Det gäller alla plattformar och alla vägar ut, för det är där ljudet lämnar trädet.

| 30 avslut av varje | Före | Efter |
| --- | --- | --- |
| En match (`--klicka="v60;slut"`) | 9 | 0 |
| Bokprovet | 6 | 0 |

Kraschen i ljudtråden ovanför hände mitt i ett spel och inte när det stängdes. Den var något annat.

Vid varje avslut sade motorn också "ObjectDB instances leaked at exit". Det var 24 kvitton på bilder som beställdes med `LoadThreadedRequest` och hämtades med `GD.Load`. De hämtas nu med `LoadThreadedGet` (överst i det här dokumentet).

---

# Håller spelet i längden? (F7, 24 december 2026)

Långa och hårda körningar av allt på en gång, innan Aron och hans kompisar sätter sig. Frågan var om spelet kraschar, hänger sig eller tappar en sparad match. Utgångspunkten var main vid `2c5a078`.

Svaret: på den här maskinen gör det inget av det. Körningarna hittade sex fel på vägen, och de är rättade. Det som inte gick att köra står sist, och det är inte lite: inget här har gått på ett riktigt grafikkort.

## Det som var fel

| Fel | Hur det syntes | Rättning | Prov |
|---|---|---|---|
| **Sixten och Major fastnade för alltid i ett hus som ställdes ut där de satt.** Vägen ut går genom huset, men spejaren släpptes bara fram till öppna rutor. Han räknade ut samma väg igen i varje tick och satt kvar resten av matchen, och ingen kunde skicka honom någonstans. Folket hade redan undantaget | Inspektionen, lång variant: "spejaren hos 3 har varit ute i en kvart med Fleeing", Hallonbacken | `UpdateScout` släpper ut honom genom huset han står i | `AHouseBuiltOnTheScoutDoesNotKeepHim` |
| **En kaffedräng som hade fått ett slag spärrade vägen för alla.** Hon slår aldrig tillbaka, men mindes den som slog så länge fienden levde, också på andra sidan kartan. Då räknades hon som i strid: ingen av de egna fick gå in på hennes ruta, och hon inte på någon annans | Vakthunden, lång variant: tre grupper stod fast vid en bod på Hallonbacken. Fienden kaffedrängen mindes var 57 rutor bort | `Hurt` ger henne ingen fiende att minnas | `TheCoffeeHandForgetsTheOneWhoHitHer` |
| **Höns utan skott gick fram och tillbaka mellan två rutor i evighet.** De går till logen när den är inom 25 rutor fågelvägen. Leder vägen dit först bort från logen är den utom räckhåll efter ett steg, och då vände de, och så om igen. Gruppen kom aldrig fram | Vakthunden, lång variant, Hallonbacken | Den som är på väg till en loge går klart, och byter inte till en annan på vägen | `AHenOnHerWayToTheEggsDoesNotTurnBack` |
| **Gick snabbsparet inte att ladda sade F9 bara "Det gick inte att ladda."** Listan i menyn sade varför, men inte F9 | Provet med gamla och trasiga sparfiler | Samma besked på båda ställena: "Sparad med andra regler. Går inte att öppna.", "Filen är trasig" | För hand, i spelet |
| **Flera på samma gård hette likadant.** Namnet räknas ur personens nummer, och namnen tog slut för fort: med fyra gårdar delade 9 till 32 personer namn med någon annan på gården | Ett befintligt prov föll när de rättade reglerna gav en lite annan match. Sedan mätt i 18 matcher | Fler förled i `data/namn.json`: ingen i samma 18 matcher | `NobodySharesANameOnTheirFarmInAMatchWithFourFarms` |
| **Små bitar av gränssnittet blev kvar i minnet.** Tre noder för varje match (kontrollraden för repriser), en för varje klick på grannens hus, ett taget hus eller Lillstugan (en mätare), två för varje besök på sidan Flera spelare, en för varje hopp i en repris och 17 om man bläddrade igenom hela Gårdsboken. Några kilobyte åt gången, så ingen hade märkt det | Långkörningen med byten mellan meny och match, räknaren "losa" | De skapas bara när de visas, eller släpps med det de hör till | `slumpklick.py` och `langkorning.py --byten` faller eller säger till när en nod blir kvar. Slumpklicken föll före rättningen och går efter |

De tre första ändrar reglerna. `Replay.RulesVersion` är 27 (28 är den sista balansen, som kommer ovanpå), och reprisen i `sim.tests/Replays` är inspelad igen.

## De två oförklarade felen

**"Handle is not initialized"** (sett en gång, på en Mac med Intel). Orsaken är bevisad i ett eget litet Godotprojekt: när bara C# håller i en bild, en skuggare eller ett ljud är omslaget svagt. Städar skräpsamlaren bort det samtidigt som samma fil läses in igen på en annan tråd tappar Godot 4.4 bort handtaget, och nästa som rör filen får felet. Med en städare som med flit var långsam gav provet 315 sådana fel. I själva spelet har jag däremot inte lyckats framkalla det, varken i den nuvarande versionen eller i den före prestandasessionens rättning (26 matchbyten med samma långsamma städare). Prestandasessionen tog bort det farligaste stället, husens bilder. Kvar fanns ett fyrtiotal ställen som läste in filer själva med `GD.Load`, och vart och ett kunde i princip göra om det. Nu går alla genom `Pictures` och `HousePictures`, som håller i det de har läst tills ingen behöver det. `LoadingTests` faller om någon läser in en fil på egen hand igen.

**Undantaget i `HouseArt.AddParts`** (sett en gång, under slumpklick). Slumpklicken kör spelet utan fönster, och då har Godot en låtsasritare vars bildregister inte har något skydd mellan trådar. Läses en bild på en tråd medan en annan frågar efter sin kan svaret bli tomt. I det lilla provet hände det i varje körning utan fönster och ingen gång med: den riktiga ritaren har ett lås. Det kan alltså inte hända den som spelar. Ikonerna tål nu ett tomt svar, så att proven inte faller på det. Samma krock dök upp en gång till under slumpklicken, då som "Initializing already initialized RID". Den gick att framkalla i det lilla provet utan fönster (tre krockar på fyra körningar) men inte med (ingen på tre), och de 40 stegen före felet gav inget fel när de spelades upp i fönster. `slumpklick.py` räknar den därför inte som ett fel när det kör utan fönster.

## Vad som kördes

Allt på en Linuxdator i molnet med fyra kärnor och utan grafikkort. Grenen är mains `2c5a078` med rättningarna, om inget annat sägs. Sammanslagningarna med main efteråt (femte speltestet och helheten) ändrade inte reglerna: `prestanda summor` ger samma kontrollsummor ur 20 matcher före och efter det första, och det andra rörde inte `sim/`.

| Körning | Hur länge | Vad den gav |
|---|---|---|
| `HALLON_LANGKORNING=14`, NothingGetsStuck: 210 datormatcher på alla kartor, i alla svårigheter | 15 min | **Föll på main** i 2 matcher av 210 (kaffedrängen och hönsen). Grön efter rättningarna. Sex matcher har ingen vinnare efter 240 minuter. Alla är mot en lätt dator, och ingen i dem står fast |
| `HALLON_LANGKORNING=4`, de sex vakterna (varuräkning, inspektion, frågor, trasiga sparfiler, arbetsminnet, ögonblicksbild mitt i striden) | 20 min | **Föll på main** (spejaren; där hann ScratchTests och SaveMidBattleTests inte köras). Alla 20 prov gröna efter rättningen |
| `HALLON_LANGKORNING=40`, ChaosTests: avbrott och värdbyten | 3,5 min | 9 av 9 gröna |
| `tools/slumpklick.py`: match, uppdrag (alla tio), meny och slut, från dygnets alla timmar, i sol och regn, med snabbstart och två mot två | 129 000 steg i 159 spel, varav 66 000 efter sammanslagningarna med main | Inget undantag och ingen krasch i spelet. Ett fel i loggen kom från Godots ritare utan fönster (se nedan), och de sista omgångarna hittade noderna som blev kvar. 8 000 av stegen gick med en skräpsamlare som med flit var långsam (`--skrap 30`) |
| Spelet i fönster: fyra gårdar på Hallonbacken i 150 minuter speltid, med dygnets ljus, vädret och naturen (`tools/langkorning.py --fonster --fro 13`) | 44 min | Inga fel i loggen. Från minut 80 står allt still: C# 55–56 MB, bilder 446–448 MB, 23 000 noder |
| Spelet i fönster: 20 byten mellan menyn och en snabbstartad match | 27 min | Inga fel. Menyn efter byte 1 och efter byte 20: bilder 266 och 266 MB, C# 39,6 och 40,0 MB, 792 och 792 noder |
| `tools/matspelet.py sent`: två timmar in, på dagen och klockan elva på kvällen i hällregn | | 7 030 ritade ting utzoomat på dagen, 7 160 på natten. Gränsen är 32 768. Bilderna tar 446 MB |
| `game/Net/natprov.py --fall alla --takt 4`: elva fall på samma dator, också hackig dator, dåliga ledningar och en värd som dör | 21 min | Alla elva gröna, samma kontrollsummor hos alla |
| Samma, `--fall fyra --minuter 120 --takt 8`: fyra spelare i två timmar, varav en på en dator som med flit hackar | 26 min | 7 200 kontrollsummor lika hos alla fyra, repriserna lika, 22 428 kommandon. Ingen gård togs över av datorn. De andra väntar ofta in den som hackar, för i åttadubbel fart står den still två femtedelar av tiden |
| `sudo python3 tools/internetprov.py`: två hem med var sin router, med nätverk som byggs upp i datorn | 7 min | Alla åtta fallen som väntat. När routern inte går att öppna får både värden och gästen veta varför |
| Spara och ladda i proven: strid, hallonsnår, storm, och nytt en lagmatch på natten i backarna, med halvt jämnad tomt, strid och lass på väg mellan lagkamrater | | Gröna |
| Spara och ladda i spelet (`--provspara`): två mot två efter 70 minuter klockan 23 i regn, Myrbäcken efter 46 minuter på natten, snabbstart i regn | | Samma tillstånd efter laddningen i alla tre |
| Stänga fönstret eller döda spelet medan det sparar av sig självt varannan sekund | 12 varv | Stängt: slut på 1–2 sekunder, matchen finns under Fortsätt. Dödat: den senaste automatiska sparningen är hel. Alla 27 filer gick att läsa och gav samma kontrollsumma när de spelades upp från början |
| En sparfil från förra regelversionen (26) | | Listan säger "Sparad med andra regler. Går inte att öppna." En kort match där reglerna inte hann göra skillnad öppnas ändå med F9 |
| Paketen (flödet Export, körning 51682834741, `59971c3`) | | Byggda och startade utan fönster på Windows, Linux, Mac med Intel och Mac med Apple-processor. De är gjorda före sammanslagningen med femte speltestet. Körningen står som misslyckad på GitHub, för att det första försöket på Apple-processorn aldrig fick någon maskin. Det andra gick, och kontrollen "Startade alla?" är grön |
| Linuxpaketet exporterat och startat här med `tools/provstart.py` | 1 min | Startar två gånger av två |

## Det som inte gick att köra här

- **Ett riktigt grafikkort.** Allt i fönster ritades av processorn, i 2–3 bilder i sekunden. Det säger att inget undantag kastas, hur många ting som ritas och hur stora bilderna är. Det säger inget om drivrutiner, om hur det flyter, eller om bildminnet räcker på ett svagt kort.
- **Windows och Mac i fönster.** Paketen startar på alla systemen i GitHub Actions, men utan fönster och bara i några minuter. Ingen har spelat en lång match på någon av dem.
- **Riktiga routrar och ett riktigt internet.** De låtsade routrarna är av de vanligaste slagen. En hemrouter som svarar konstigt på UPnP, eller en brandvägg i Windows som frågar i fel ögonblick, syns först hos en kompis.
- **Dvala, byte av skärm och hörlurar som dras ur** under en match.
- **En människa som spelar.** Slumpade klick hittar krascher, inte det som är obegripligt.

## Kvar att veta om

- "Handle is not initialized" är inte framkallat i själva spelet. Orsaken är bevisad i ett litet prov, och alla ställen där den kunde uppstå är borta, men helt säkert blir det först när det inte har synts på länge. (Den 26 december hittades en släkting, som är beskriven överst.)
- När spelet avslutas skriver motorn några rader om bilder och typsnitt som inte släpptes ("leaked at exit"). De finns på main också, kommer efter att allt är sparat, och felkoden är 0.
- Med den konstgjort långsamma städaren kraschade den gamla versionen när den avslutades. Den nya har inte gjort det i någon körning, men de var få.
- En lätt dator avgör inte alltid en match mot en annan lätt dator på fyra timmar. Så är det i 6 av 210. Det är inget som har fastnat, bara två som inte får tummen ur.
