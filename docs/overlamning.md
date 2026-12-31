# Överlämningen

Skriven den 28 till 31 december 2026 av den styrande sessionen, inför att Arons abonnemang slutar den 1 januari 2027. Därefter går inga sessioner av sig själva. Det här är vad som finns, vad som är provat, vad som inte är det, och hur arbetet tas upp igen: av Aron själv, eller av en ny session som börjar här.

## Läget

- **Version 0.9.2, regelversion 39, protokoll 10.** 0.9.1 gavs ut den 29 december och är den första utgåvan. Aron har spelat den på en dator, och hans bror också.
- **Ett utkast till 0.9.2 ligger under Releases** med Windows, Mac, Linux, Android, handboken och kontrollsummorna. Bara Aron publicerar (`docs/utgavor.md`, Gången). Webbsidan visar bara publicerade utgåvor och byggs om av sig själv när en publiceras, på ungefär tio minuter.
- **Testerna är gröna på Windows, macOS, Linux och Linux på ARM**, och alla paketen är byggda och provstartade på sitt system av GitHubs maskiner.
- Pulsen (den schemalagda uppgiften Hallonkriget: styrpuls) är avstängd sedan den 31 december. Inga sessioner går.

## Det bara en människa kan prova

1. **Slagfältet** (nytt i 0.9.2) har bara gått i proven: inte på en riktig telefon eller platta, och inte över ett riktigt nät. Bildfarten på Stora slaget, med fyra arméer i bild, är inte mätt på en platta.
2. **Tangenterna för trupperna** (nya i 0.9.2) är provade med låtsade tangenttryck, inte av en människa vid ett tangentbord.
3. **Telefon mot dator** i samma match, över internet (`docs/installera.md`).
4. **En riktig platta.** Spelet har bara gått i emulator och på Arons telefon. Minnesprovet säger att 4 GB räcker med hela bilder; om det hackar finns Lätta bilder och Träden i vinden i inställningarna. Mätaren i inställningarna visar bilder per sekund.
5. **Två på samma gård:** `docs/granskning/samma-gard/provlista.md`.
6. **Ljudet på telefonen när appen lämnas under starten** är rättat i 0.9.1 men bara provat i emulator.
7. **Ett beslut:** Googles krav på registrerade utvecklare för appar utanför Play (`docs/utgavor.md`, Surfplattan).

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
- **Att dra sig ur en strid.** Designdokumentet säger att en grupp som har låst sig inte går att dra tillbaka ("Allt detta är KaM"). Mätt: av tio krattor som får order att gå två sekunder in kommer tre undan, senare en. Den som har en fiende intill sig går inte, den står kvar och slåss. Ett försök med en regel som låter dem gå gjordes den 31 december; står det inget om det i `CHANGELOG.md` ligger det på grenen `claude/dra-sig-ur` med sina mätningar. Det är Arons val, eftersom det ändrar det designdokumentet slår fast.
- **Slagfältet** (`sim/Battlefield/README.md`): datorn ordnar inte om sina led innan den anfaller, rådgivaren säger inget där, och man kan inte välja själv vilka förband som ska vara med.
- **Hus som slås sönder** som ett eget läge (stycket i beslutet från F55 i `docs/beslut.md`). Aron: "att bara ta dom duger gott", "kanske lägga till det senare som ett eget läge".
- **Listan Hus som står still** visar de fem som har stått mest. Aron undrade om fem är rätt tal; Hela gården visar alla.

Inkommet i 0.9.1: rösterna (varje slag av folk och soldater har sin egen) och ljudet som tystnar när spelet lämnas på telefon och platta. I 0.9.2: Slagfältet, tangenterna för trupperna och kryssen där grupperna ska stå, arméflikens puts, det rena avslutet av ljudet, kaffets kurva och filmens omtagna klipp. Struket av Aron: att gubbarnas egenskaper låses upp med hus.

## Känt och inte rättat

- **Gården startade inte, en gång av ungefär 140 starter i proven utan fönster:** bilden med stigarnas brus var tom när matchen startade (`MarkField.cs`). Nu ritas stigarna utan brus i det fallet och spelet skriver en rad i loggen, men orsaken är inte hittad. Står raden "Markens brus gick inte att läsa" i en logg från en riktig dator eller telefon är det värt att leta vidare.
- **En krasch i motorns ljudtråd,** en gång i slumpklicken på telefonen utan fönster, inte upprepad på 92 försök med samma frö (`docs/granskning/stabilitet.md`).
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

**Slagfälten**, mätta dator mot dator den 31 december efter att de vägdes om (#275, 200 matcher per tal): Stora slaget är jämnt på normal (Torpet 50 av 100, och 51 två mot två). På Slagfältet vinner Torpet 53,5. Svår vinner över normal i 65,5 av 100 på Slagfältet och 60 på Stora slaget, normal över lätt i 56,5 och 55. Med fyra arméer var för sig på Stora slaget vinner Torpet 45 på normal och 40 på svår. Ingen människa har spelat mot den nya svåra datorn där.

Mät om med kommandona i `CLAUDE.md` (`dator`, `startplatser`, `nyborjare`, `--med-platser`) när reglerna eller datorn ändras.

## Idéer som har legat sedan förr

Landsfiskalen den 1 augusti som en klocka för matchen, väder som påverkar och veckans vara (`docs/beslut.md`), och varslet på Myrbäcken, som kommer senare än på de andra kartorna.

## Grenarna

Allt som skulle in är inne. Grenarna `claude/...` på GitHub är sessionernas arbetsgrenar och innehåller inget som saknas i `main`, utom filmer och hörprov som med flit inte ligger i `main` (`claude/f8-filmen`, `claude/f34-hjulspar`) och försöket `claude/dra-sig-ur`. De kan ligga kvar eller tas bort. Under Releases ligger också ett gammalt utkast för 0.9.0, som aldrig gavs ut och kan tas bort.
