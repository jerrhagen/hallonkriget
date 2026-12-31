# Överlämningen

Skriven den 28 till 31 december 2026 av den styrande sessionen, inför att Arons abonnemang slutar den 1 januari 2027. Därefter går inga sessioner av sig själva. Det här är vad som finns, vad som är provat, vad som inte är det, och hur arbetet tas upp igen: av Aron själv, eller av en ny session som börjar här.

## Läget

- **Version 0.9.2, regelversion 39, protokoll 10.** 0.9.1 gavs ut den 29 december och är den första utgåvan. Aron har spelat den på en dator, och hans bror också.
- **Ett utkast till 0.9.2 ligger under Releases** med Windows, Mac, Linux, Android, handboken och kontrollsummorna. Bara Aron publicerar (`docs/utgavor.md`, Gången). Webbsidan visar bara publicerade utgåvor och byggs om av sig själv när en publiceras, på ungefär tio minuter.
- **Utkastet ska vara byggt av den sista commiten i `main`.** Under den 31 december gick många ändringar in som ändrar reglerna utan att regelversionen höjdes (39 är inte utgiven). Två byggen av 0.9.2 från olika commits släpper in varandra i en match och räknar sedan olika. Jämför därför commiten som står i utkastet med den översta i `main` innan något publiceras, och är de olika: kör flödet **Utgåva** en gång till (Actions, Utgåva, Run workflow, android: ja), vänta en timme och publicera det nya utkastet.
- **Testerna är gröna på Windows, macOS, Linux och Linux på ARM**, och alla paketen är byggda och provstartade på sitt system av GitHubs maskiner.
- **Den 31 december** gick sju sessioner igenom hela spelet, och varje ändring fick en egen granskare (`docs/granskning/granskare.md`). Rapporterna ligger i `docs/granskning/slutgranskning/`, och en session som spelade som ny skrev `docs/granskning/spelupplevelsen.md`: läs den först av dem, den säger vad som skaver för den som börjar. Arons beslut från dagen står överst i `docs/beslut.md`.
- Pulsen (den schemalagda uppgiften Hallonkriget: styrpuls) stängs av när sessionerna slutar. Efter det går ingenting av sig självt.

## Det bara en människa kan prova

1. **Slagfältet** (nytt i 0.9.2) har bara gått i proven: inte på en riktig telefon eller platta, och inte över ett riktigt nät. Bildfarten på Stora slaget, med fyra arméer i bild, är inte mätt på en platta.
2. **Tangenterna för trupperna, Reträtt och logens knapp** (nya i 0.9.2) är provade med låtsade tangenttryck och klick, inte av en människa vid ett tangentbord. Reträtt (Backsteg) är den regel som mest ändrar hur en strid känns: spela en strid och säg om den hjälper.
3. **Hacket hos Arons bror.** En lång planerad väg ritades om varje bildruta och var nära att krascha spelet; det är rättat och mätt utan grafikkort (3,4 till 1,9 ms per bildruta med 80 rutor väg, och trängsel 5,3 till 4,3). Om det fortfarande är trögt med mycket folk och ingen planerad väg på hans dator är det ritandet på grafikkortet, och då är nästa sak att pröva den målade marken på datorn (`--malad-mark=ja`, om den är inne) och Kartans upplösning.
4. **Plattans fart.** Barnens platta (Lenovo Tab P11 Plus) gav 8 bilder i sekunden i menyn och 6 till 7 i en match med 0.9.1. I 0.9.2 finns Kartans upplösning och Mätaren med Prova vad som tynger under Inställningar. Ingen har mätt på plattan efter det. Mät Full, 2/3 och Halv på en tom gräsmatta och i en match, och sätt sedan plattans förval i `Tablet.WorldPoints` (`game/Scenes/Tablet.cs`). Kritringar, flaggor och humörmoln blir mjukare i de lägre stegen.
5. **Telefon mot dator** i samma match, över internet (`docs/installera.md`).
6. **En riktig platta.** Spelet har bara gått i emulator och på Arons telefon. Minnesprovet säger att 4 GB räcker med hela bilder; om det hackar finns Lätta bilder och Träden i vinden i inställningarna. Mätaren i inställningarna visar bilder per sekund.
7. **Två på samma gård:** `docs/granskning/samma-gard/provlista.md`.
8. **Ljudet på telefonen när appen lämnas under starten** är rättat i 0.9.1 men bara provat i emulator.
9. **Ett beslut:** Googles krav på registrerade utvecklare för appar utanför Play (`docs/utgavor.md`, Surfplattan).

Står det "Ge inte ut det här utkastet" överst i utkastet: publicera inte, läs varför i `docs/utgavor.md`. Oftast är det Android-provet som inte fick tag i emulatorns systembild, och då räcker Re-run failed jobs.

## Att rätta ett litet fel efteråt

Utan en session går det så här, också från en telefon:

1. Ändra filen på GitHub i en egen gren och öppna en pull request. Rör ändringen `sim/`, `net/` eller `data/` kör flödet **Tester** av sig självt på alla fyra systemen.
2. Slå ihop när den är grön.
3. **En apk att prova:** Actions, **Export**, Run workflow, välj `surfplattan`. Efter ungefär 40 minuter ligger `Hallonkriget-0.9.2-android.apk` (med den version som gäller då) under Artifacts. Den är signerad med samma nyckel och installeras över den gamla.
4. **En ny utgåva:** höj `config/version` i `game/project.godot`, skriv en rad överst i `CHANGELOG.md`, slå ihop, och kör **Utgåva** (Android: ja). Läs utkastet och tryck på Publish release.

GitHub har ont om Mac-maskiner. Blir bara `mac` eller ett `apple`-jobb avbrutet: Re-run failed jobs. Det har gått på andra eller tredje försöket varje gång. Provet på Android tar ungefär 50 minuter.

Med en ny session (eller på egen dator): läs `docs/styrning.md` och `CLAUDE.md`. Innan något som rör `game/View` eller `game/Ui` slås ihop ska `python tools/slumpklick.py match --platser` ha gått minst 4 000 steg, på datorn och med `--telefon`. Det var så de två läckor som kom in under julen hittades. Ändras nätprovet eller provet på Android: kör `python tools/utgava_prov.py`.

En ändring av reglerna (allt i `sim/` som ändrar vad som händer) höjer `RulesVersion`. Då går äldre sparfiler och repriser inte att öppna, och spelet säger det. Att spela tillsammans kräver alltid exakt samma version.

## Till nästa utgåva

Arons önskemål och det som blev över, det viktigaste först.

- **Hur trupperna känns att styra.** Arons bror spelade 0.9.1 på en dator och tyckte att det var svårt att få överblick och att styra trupperna, utan att kunna säga vad. En session spelade och mätte den 31 december: `docs/granskning/truppstyrning.md` har svaren, det som är kvar i vyn och ett förslag per regel som skulle behöva ändras. Det som gjordes i 0.9.2 står i `CHANGELOG.md`.
- **Slagfältens strider** är tre gånger så långa sedan den 31 december, men stormningens extra slag räknades inte upp, så stormningen är värd ungefär en tredjedel där: tio cyklar mot tio räfsor vinner 0 av 100 (81 i en vanlig match). På Stora slaget med fyra vinner de södra hörnen 59 till 61 av 100, för att en grupps uppställning speglas mellan öst och väst men inte mellan norr och söder. En nybörjare som skickar en grupp i taget på Slagfältet vinner 6 av 100 som Torpet och 85 som Storgården. Ett steg som rättar de tre var på väg in när detta skrevs: se Det som var på väg in.
- **Gänget med fyra gårdar.** Kortlaget och Jaktlaget (Arons kompisgäng, som finns från början när Platser är valt) gör att det första slaget kommer efter tre minuter i stället för tjugosju på kartorna för två. Med fyra datorer mot varandra på Hallonbacken slutade 39 av 100 matcher oavgjorda efter två timmar mot 24,5 utan gänget, och en startplats vann dubbelt så ofta som en annan. Det är mätt dator mot dator, inte med människor, och Aron ville inte att gänget skulle saknas för att man är fler: det är med i alla matcher med gårdar. Ett förslag som inte är färdigmätt: gänget kommer tillbaka från stugan bara i början av matchen (den som ger upp efter minut 20 eller 30 stannar hemma). Talen står i `docs/granskning/slutgranskning/tidigt-krig.md`, i `main` om #298 är inne och annars på grenen `claude/tidigt-krig`.
- **Det som helheten såg** (`docs/granskning/spelupplevelsen.md`): det som inte är gjort av dess förslag är ord under flikarna på datorn (bild i `docs/granskning/truppstyrning/flikarna.jpg`, en rad i `Hud.AddTab`; Aron hade inte svarat), och en genomgång av hur mycket som sägs till en ny spelare de första tio minuterna.
- **Slagfältet** (`sim/Battlefield/README.md`): datorn ordnar inte om sina led innan den anfaller, rådgivaren säger inget där, och man kan inte välja själv vilka förband som ska vara med.
- **Hus som slås sönder** som ett eget läge (stycket i beslutet från F55 i `docs/beslut.md`). Aron: "att bara ta dom duger gott", "kanske lägga till det senare som ett eget läge".
- **Listan Hus som står still** visar de fem som har stått mest. Aron undrade om fem är rätt tal; Hela gården visar alla.

Inkommet i 0.9.1: rösterna (varje slag av folk och soldater har sin egen) och ljudet som tystnar när spelet lämnas på telefon och platta. I 0.9.2: Slagfältet med längre strider, tangenterna för trupperna och kryssen där grupperna ska stå, Reträtt, logens knapp, raden om den som är låst i närstrid, Kartans upplösning och Mätaren, de långa vägarna som inte tynger spelet, slutgranskningens rättningar, arméflikens puts, det rena avslutet av ljudet, kaffets kurva och filmens omtagna klipp. Struket av Aron: att gubbarnas egenskaper låses upp med hus.

## Känt och inte rättat

- **Gården startade inte, en gång av ungefär 140 starter i proven utan fönster:** bilden med stigarnas brus var tom när matchen startade (`MarkField.cs`). Nu ritas stigarna utan brus i det fallet och spelet skriver en rad i loggen, men orsaken är inte hittad. Står raden "Markens brus gick inte att läsa" i en logg från en riktig dator eller telefon är det värt att leta vidare.
- **En krasch i motorns ljudtråd** (signal 11 i `servers/audio_server.cpp`, `docs/granskning/stabilitet.md`). Den 31 december kom den tre gånger till hos granskare vars maskiner var hårt överlastade (last kring 190 på fyra kärnor), två av dem mitt i en nätmatch, och aldrig när samma prov kördes om för sig. Ingen av dagens ändringar syns i felspåret. Det är det troligaste sättet för spelet att dö på en svag dator, och det är inte utrett.
- **"malloc(): corrupted top size"** en enda gång, mitt i ett bokprov på telefonen utan fönster med rättningen av avslutet, inte i avslutet. Inte återskapat på över 300 körningar. Okänd orsak.
- **Ett bygge av 0.9.2 läser inte en sparfil eller repris från ett annat bygge av 0.9.2** om reglerna har ändrats emellan (regelversionen är 39 i båda). Sparfilerna från 0.9.1 berörs inte av det: de har regelversion 38 och får det vanliga beskedet.
- **Längst utzoomat** (hela kartan i bild, nytt i 0.9.2 om överblicken är inne) ritas mer än förut. `python tools/matspelet.py utzoomat` faller om det går över en tredjedel av vad motorn tål.
- **"ObjectDB instances leaked at exit"** står i loggen vid varje avslut. Det är kvittona på 24 bilder som beställs i förväg på ett sätt och hämtas på ett annat; de växer inte under spelet. Rättningen är beskriven i `docs/granskning/stabilitet.md`.
- **Väntan på ljudet vid avslut** (högst 0,4 sekunder, `GameAudio.LetTheMixerFinish`) är bara provad utan ljudkort och i emulator.
- **Vedhuggarstugan och stenboden går att bygga där det inte finns skog eller sten inom räckhåll.** Texten blir röd, men bygget går igenom.
- **På telefonen kan rådets bubbla skymma stugan** i början av en match.
- **I ett lågt fönster på datorn** (720 högt) syns bara ett par rader av gruppernas lista när en grupp är vald, och raden om den vilande gubben rullar med listan.
- **Siffrorna på grupperna** (Ctrl och 1 till 9) följer inte med i sparfilen.
- **En loge går att hålla** om den ställer ut en ny försvarare minst var 55:e sekund, eftersom det tar 60 sekunder att ta ett hus. Det händer inte i datorns matcher (hälften av belägringarna är över på en minut, ingen låser sig).
- **Vedtraven står tom** ungefär en gång i halvtimmen, i snitt en och en halv minut, när vedkastaren äter. Då ser den som ett vanligt hus. Två travar med var sin vedkastare täcker luckan.
- **Den som har laddat om går ensam tillbaka** till ett snår som fienden håller.
- **Orden i listan Hus som står still** för brist på varor och saknad arbetare är provade i test, men bara "har fullt med" är sedd i spelet.
- **Bildminnets tabell** i `docs/surfplatta.md` är mätt före platsernas bilder.
- **Ingen människa har spelat mot datorns gubbe** på en dator, så vitt den styrande sessionen vet.

## Kända skevheter i balansen

Mätta dator mot dator med regelversion 36 och platsernas slutliga lägen; vedtravens ändring (37) rör inte datorn. Normal mot normal är jämnt på alla fyra kartorna för två (väster 47,6 till 52,4 av 100, Torpet 47,7 till 53,2, med platser). Det som sticker ut:

- **Svår mot svår:** Skogstjärnen (väster 60 utan platser, Storgården 62, Torpet 35,5 utan och 42 med), Grannarna med platser (öster 58 till 60), Slätten (väster 56,5).
- **Hallonbacken med två gårdar:** startplats 1 vinner 40 av 100 i svår mot normal.
- **Hallonbacken mellan fyra datorer:** var fjärde match är oavgjord vid två timmar (7,5 av 100 vid två och en halv), och Storgården vinner 41 mot Torpets 32.
- **Nybörjaren** (som gör som rådgivaren säger) vinner bara vid snåret, och på Grannarna är normal nästan lika lätt som lätt (94 mot 97 av 100).
- **Svår** vinner mindre över normal på Hallonbacken med platser (74 mot 83).

**Slagfälten**, mätta dator mot dator den 31 december efter att striderna gjordes längre (#293, 300 till 1 000 slag per tal): på Slagfältet vinner Torpet 54 av 100. På Stora slaget vinner Torpet 44 när två arméer möts, 56,5 med fyra och lägren varannan, och 54 två mot två: det går inte att jämna ut alla tre med samma armé. De södra hörnen vinner 59 till 61 med fyra. Svår vinner över normal i 60,5 av 100 på Slagfältet och 69 på Stora slaget, och normal och svår vinner alla slag mot lätt. En låtsad nybörjare vinner nästan alltid på lätt om alla skickas på en gång, och 16 till 20 av 100 på normal på Slagfältet, så steget dit är stort. Striden varar 3,5 minuter på Slagfältet och 5,5 med fyra på Stora slaget. Ingen människa har spelat ett helt slag efter ändringen.

Mät om med kommandona i `CLAUDE.md` (`dator`, `startplatser`, `nyborjare`, `--med-platser`) när reglerna eller datorn ändras.

## Det som var på väg in när detta skrevs

Skrivet den 31 december klockan 19.40 thailändsk tid. Står en pull request som Merged på GitHub är den inne i `main`; står den som Open är den inte det, och då säger dess text och granskarens sista besked (i sessionen med samma nummer i namnet) vad som återstod. Ingen av dem behövs för att 0.9.2 ska gå att ge ut.

- **#286 Överblicken:** grupperna blir lappar på långt håll, och hela kartan går att få i bild. Minikartans högerklick och antalet ritade ting längst ut var rättade; granskaren provade den sista versionen.
- **#291 Kraschen när spelet stängs:** på telefonen dog spelet i ungefär vart tredje avslut efter Gårdsboken, och ibland när en slagfältsmatch stängdes. Rättningen (`game/Scenes/Farewell.cs`) gav 0 av över 200 avslut. Inte provad på en riktig telefon, Windows eller Mac.
- **#292 Den målade marken:** marken målas en gång och läses sedan, på platta och telefon; av på datorn. Dubbelt så fort i emulatorn, och bilden skiljer högst ett steg av 255 där.
- **#295 Beskedens ordning:** larm går före besked och småprat. Granskaren fann fem ställen där något viktigt kunde tystna (råd som sägs en gång, kön i paus, stridens utgång, klockan vid dörren, varningsljudet); de rättades när detta skrevs.
- **#296 Skytten lyder en order att gå** när ingen fiende står intill (Arons beslut). Datorns matcher är desamma. En marsch förbi fienden kostar mer: den som har fått order att gå skjuter inte på vägen.
- **#297 Nätets uppföljning:** fyra rättningar i hur en ny värd tar över. En gäst med ett ändrat spel kan fortfarande stoppa en match genom att säga att kontrollsummorna skiljer sig; mellan vänner spelar det ingen roll.
- **#298 Gänget** (se ovan).
- **#299 Kritan på kartan ritas i svep:** en gärdsgård på 80 rutor i paus ritade 99 836 ting (motorn kraschar vid 32 768), snårets streck 12 000 när en grupp var vald, och 24 valda grupper tog tre gånger så lång tid per bildruta som efter rättningen.
- **Slagfältens uppföljning** (grenen `claude/slagfaltet`): speglingen, stormningen och nybörjaren som Torpet.

## Idéer som har legat sedan förr

Landsfiskalen den 1 augusti som en klocka för matchen, väder som påverkar och veckans vara (`docs/beslut.md`), och varslet på Myrbäcken, som kommer senare än på de andra kartorna.

## Grenarna

Grenarna `claude/...` på GitHub är sessionernas arbetsgrenar. De innehåller inget som saknas i `main`, utom filmer och hörprov som med flit inte ligger i `main` (`claude/f8-filmen`, `claude/f34-hjulspar`) och det som står under Det som var på väg in. De kan ligga kvar eller tas bort. Under Releases ligger också ett gammalt utkast för 0.9.0, som aldrig gavs ut och kan tas bort.
