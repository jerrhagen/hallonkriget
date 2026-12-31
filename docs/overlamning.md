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

## Till nästa utgåva (Arons önskemål)

- **Slagfältet** finns sedan 0.9.2 (`sim/Battlefield/README.md`, beslutet den 30 december). Att bygga vidare på: datorn går alltid rakt på (svår stannar en gång på vägen och ordnar leden) och går aldrig runt, arméerna på Stora slaget är jämna med två men lutar åt Storgården med fyra (55 av 100, på svår 60), rådgivaren säger inget där, och man kan inte välja själv vilka förband som ska vara med.
- **Hus som slås sönder** som ett eget läge (stycket i beslutet från F55 i `docs/beslut.md`). Aron: "att bara ta dom duger gott", "kanske lägga till det senare som ett eget läge".
- **Filmens klipp "bordet"** (18,8 till 22,3 sekunder i `docs/trailer/utkast.mp4`, som också är webbsidans film) visar kafferepets träd med de gamla skarvarna i stammen. Det är det enda klippet där det syns. Ta om det när filmen ändå spelas om (`tools/trailer.py`).
- **Rösterna:** Aron tycker att bärarna och de andra låter låga och enformiga. Varje slag ska ha sin egen röst, småfolket ljusare, och man och kvinna tydligt olika. En session arbetade med det den 29 december; finns det inte i `main` ligger det på sin gren med en film att lyssna på.

Inkommet den 29 december, före den första utgåvan: att ångra Mata (regelversion 38), kafferepets och landskapets trädstammar utan skarvar, statistiksidan Hela gården, och Sixtens och Majors egen rad i arméfliken med knappen Skicka. Struket av Aron: att gubbarnas egenskaper låses upp med hus.

## Känt och inte rättat

- **Gården startade inte, en gång av ungefär 140 starter i proven utan fönster:** bilden med stigarnas brus var tom när matchen startade (`MarkField.cs`). Nu ritas stigarna utan brus i det fallet och spelet skriver en rad i loggen, men orsaken är inte hittad. Står raden "Markens brus gick inte att läsa" i en logg från en riktig dator eller telefon är det värt att leta vidare.
- **En krasch i motorns ljudtråd,** en gång i slumpklicken på telefonen utan fönster, inte upprepad på 92 försök med samma frö (`docs/granskning/stabilitet.md`).
- **Ljudet på telefonen när appen lämnas under starten:** Aron har flera gånger lämnat appen medan den första startbilden visades, och då har fågelkvittret fortsatt i en annan app och skärmen varit svart när han kom tillbaka. En session letade efter orsaken den 29 december. Står rättningen inte i `CHANGELOG.md` är felet kvar: stäng appen helt och starta om.
- **En loge går att hålla** om den ställer ut en ny försvarare minst var 55:e sekund, eftersom det tar 60 sekunder att ta ett hus. Det händer inte i datorns matcher (hälften av belägringarna är över på en minut, ingen låser sig).
- **Vedtraven står tom** ungefär en gång i halvtimmen, i snitt en och en halv minut, när vedkastaren äter. Då ser den som ett vanligt hus. Två travar med var sin vedkastare täcker luckan.
- **Den som har laddat om går ensam tillbaka** till ett snår som fienden håller.
- **Orden i listan Hus som står still** för brist på varor och saknad arbetare är provade i test, men bara "har fullt med" är sedd i spelet.
- **Bildminnets tabell** i `docs/surfplatta.md` är mätt före platsernas bilder.
- **Ingen människa har spelat mot datorns gubbe** eller en hel match med platserna på en dator.

## Kända skevheter i balansen

Mätta dator mot dator med regelversion 36 och platsernas slutliga lägen; vedtravens ändring (37) rör inte datorn. Normal mot normal är jämnt på alla fyra kartorna för två (väster 47,6 till 52,4 av 100, Torpet 47,7 till 53,2, med platser). Det som sticker ut:

- **Svår mot svår:** Skogstjärnen (väster 60 utan platser, Storgården 62, Torpet 35,5 utan och 42 med), Grannarna med platser (öster 58 till 60), Slätten (väster 56,5).
- **Hallonbacken med två gårdar:** startplats 1 vinner 40 av 100 i svår mot normal.
- **Hallonbacken mellan fyra datorer:** var fjärde match är oavgjord vid två timmar (7,5 av 100 vid två och en halv), och Storgården vinner 41 mot Torpets 32.
- **Nybörjaren** (som gör som rådgivaren säger) vinner bara vid snåret, och på Grannarna är normal nästan lika lätt som lätt (94 mot 97 av 100).
- **Svår** vinner mindre över normal på Hallonbacken med platser (74 mot 83).

Mät om med kommandona i `CLAUDE.md` (`dator`, `startplatser`, `nyborjare`, `--med-platser`) när reglerna eller datorn ändras.

## Idéer som har legat sedan förr

Landsfiskalen den 1 augusti som en klocka för matchen, väder som påverkar och veckans vara (`docs/beslut.md`), och varslet på Myrbäcken, som kommer senare än på de andra kartorna.

## Grenarna

Allt som skulle in är inne. Grenarna `claude/...` på GitHub är sessionernas arbetsgrenar och innehåller inget som saknas i `main`, utom filmer och hörprov som med flit inte ligger i `main` (`claude/f8-filmen`, `claude/f34-hjulspar`). De kan ligga kvar eller tas bort.
