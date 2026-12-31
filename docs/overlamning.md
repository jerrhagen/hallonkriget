# Överlämningen

Skriven den 28 till 31 december 2026 av den styrande sessionen, inför att Arons abonnemang slutar den 1 januari 2027. Därefter går inga sessioner av sig själva. Det här är vad som finns, vad som är provat, vad som inte är det, och hur arbetet tas upp igen: av Aron själv, eller av en ny session som börjar här.

## Läget

- **Version 0.9.2, regelversion 39, protokoll 10.** 0.9.1 gavs ut den 29 december och är den första utgåvan. Aron har spelat den på en dator, och hans bror också.
- **Ett utkast till 0.9.2 ligger under Releases** med Windows, Mac, Linux, Android, handboken och kontrollsummorna. Bara Aron publicerar (`docs/utgavor.md`, Gången). Webbsidan visar bara publicerade utgåvor och byggs om av sig själv när en publiceras, på ungefär tio minuter.
- **Utkastet av 0.9.2 är byggt av `9331a12d`** (1 januari 2027, 23.15 UTC den 31 december), med allt som gick in den sista dagen och natten. Det som ligger i `main` efter den commiten rör bara `docs/`, om inget annat står här. Hela provlistan gick på det trädet.
- **Utkastet ska vara byggt av den sista commiten i `main` som rör spelet.** Under den 31 december gick många ändringar in som ändrar reglerna utan att regelversionen höjdes (39 är inte utgiven). Två byggen av 0.9.2 från olika commits släpper in varandra i en match och räknar sedan olika. Jämför därför commiten som står i utkastet med den översta i `main` innan något publiceras, och är de olika: kör flödet **Utgåva** en gång till (Actions, Utgåva, Run workflow, android: ja), vänta en timme och publicera det nya utkastet.
- **Testerna är gröna på Windows, macOS, Linux och Linux på ARM**, och alla paketen är byggda och provstartade på sitt system av GitHubs maskiner.
- **Den 31 december** gick sju sessioner igenom hela spelet, och varje ändring fick en egen granskare (`docs/granskning/granskare.md`). Rapporterna ligger i `docs/granskning/slutgranskning/`, och en session som spelade som ny skrev `docs/granskning/spelupplevelsen.md`: läs den först av dem, den säger vad som skaver för den som börjar. Arons beslut från dagen står överst i `docs/beslut.md`.
- Pulsen (den schemalagda uppgiften Hallonkriget: styrpuls) stängs av när sessionerna slutar. Efter det går ingenting av sig självt.

## Det bara en människa kan prova

1. **Slagfältet** (nytt i 0.9.2) har bara gått i proven: inte på en riktig telefon eller platta, och inte över ett riktigt nät. Bildfarten på Stora slaget, med fyra arméer i bild, är inte mätt på en platta.
2. **Tangenterna för trupperna, Reträtt, skytten som lyder, logens knapp, larmraden, överblicken och gänget** (nya i 0.9.2) är provade med låtsade tangenttryck och klick och av sessioner som spelade genom gränssnittet, inte av en människa. Reträtt (Backsteg) och gänget är det som mest ändrar hur en match känns: spela en match med Platser och säg om de hjälper. Ingen har lyssnat på larmen: vällingklockan ringer när ett hus börjar tas och varningen för de andra larmen. Blir det för mycket ljud när gården anfalls är det `Attention.IsHeard` och `AlarmBar` som avgör vad som hörs.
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
- **Slagfälten.** Striderna är tre gånger så långa sedan den 31 december, och stormningens slag, speglingen mellan norr och söder, svår och lätt är rättade efteråt. Kvar: Storgården mot tre lätta grannar på Stora slaget är det svåraste på lätt (78 av 100 för den som skickar alla, 42 för den som väntar in). En nybörjare på lätt som väntar en minut mellan orderna vinner nästan aldrig. En vedkatapult vid radens kortände kan skjuta på en lätt grupp utan svar i upp till tjugo sekunder. Gränsen för var arméerna börjar nära varandra är kod (`LongMarchTiles` = 40 i `GameState.ComputerBattle.cs`), och menyn och datorn mäter avståndet på olika sätt (`StartsClose` och `MarchCloser`): låt dem fråga samma funktion innan en tredje slagfältskarta görs. `NothingGetsStuck` har inga slagfält i sin lista. Provet för stridens längd på lätt ligger på sin gräns (2,3 minuter): fälls det av nästa ändring, sänk gränsen på lätt till 2,0.
- **Hallonbacken i vanliga matcher** har samma vridna uppställning i söder som slagfälten hade (en grupps led speglas mellan öst och väst men inte mellan norr och söder), men norr och söder vinner lika ofta: 37 och 39 av 100 på 402 matcher utan platser, och 24 oavgjorda. Det är inte rört, och behöver inte röras för balansens skull.
- **Gänget** (Kortgänget och Jaktlaget, Arons kompisgäng) finns från början när Platser är valt, på alla gårdar. Det första slaget kommer efter tre minuter i stället för tjugosju. Med fyra datorer på Hallonbacken slutar 28 av 100 matcher oavgjorda efter två timmar mot 24,5 utan gäng, och en startplats vinner dubbelt så ofta som de andra där. Det är mätt dator mot dator, inte med människor. Ingen människa har spelat med gänget. Talen står i `docs/granskning/slutgranskning/tidigt-krig.md`.
- **Det som helheten såg** (`docs/granskning/spelupplevelsen.md`, med ett tillägg sist efter att den spelade på allt det nya): överblicken och larmen löser det mesta av det den såg. Kvar enligt den: Reträtt räddar bara en del (två av fem kom undan gässen, och en ny spelare väntar sig nog att få hem folket), vägen till en armé är lång och en förlorad strid dyr (Aron sade nej till att soldater behåller räfsan: "ändrar ganska mycket"; fråga igen när Aron har spelat med gänget), och en gång syntes den egna lappen men inte grannens mitt i en strid i snåret.

Inkommet i 0.9.1: rösterna (varje slag av folk och soldater har sin egen) och ljudet som tystnar när spelet lämnas på telefon och platta. I 0.9.2: Slagfältet med längre strider, tangenterna för trupperna och kryssen där grupperna ska stå, Reträtt, logens knapp, raden om den som är låst i närstrid, Kartans upplösning och Mätaren, de långa vägarna som inte tynger spelet, slutgranskningens rättningar, arméflikens puts, det rena avslutet av ljudet, kaffets kurva och filmens omtagna klipp. Struket av Aron: att gubbarnas egenskaper låses upp med hus.

## Känt och inte rättat

- **Gården startade inte, en gång av ungefär 140 starter i proven utan fönster:** bilden med stigarnas brus var tom när matchen startade (`MarkField.cs`). Nu ritas stigarna utan brus i det fallet och spelet skriver en rad i loggen, men orsaken är inte hittad. Står raden "Markens brus gick inte att läsa" i en logg från en riktig dator eller telefon är det värt att leta vidare.
- **Spelet väntar in ljudtråden en gång per bildruta** (`GameAudio.LetTheMixerPass`), för att kraschen i motorns ljudtråd inte ska ta en match (ett fel i Godot 4.4.1, `docs/granskning/stabilitet.md`). I vanligt spel kostar det ingenting som går att mäta (0,02 ms i snitt). Men hänger sig datorns ljudsystem står spelet still tills det svarar igen: med ljudservern fryst i tio sekunder stod spelet still i 9,5, och gick sedan vidare av sig självt. På Windows håller motorn samma lås medan ljudkortet byts, så ett byte till hörlurar under spelet bör ge ett hack så länge bytet tar. Det är bara läst i Godots källkod: ingen har provat på Windows, Mac eller en riktig telefon. Ställer det till det: ta bort anropet i `GameAudio._Process` (en rad), så är allt som i 0.9.1, med kraschen kvar.
- **"malloc(): corrupted top size"** en enda gång, mitt i ett bokprov på telefonen utan fönster med rättningen av avslutet, inte i avslutet. Inte återskapat på över 300 körningar. Okänd orsak.
- **Ett bygge av 0.9.2 läser inte en sparfil eller repris från ett annat bygge av 0.9.2** om reglerna har ändrats emellan (regelversionen är 39 i båda). Sparfilerna från 0.9.1 berörs inte av det: de har regelversion 38 och får det vanliga beskedet.
- **Längst utzoomat** (hela kartan i bild, nytt i 0.9.2 om överblicken är inne) ritas mer än förut. `python tools/matspelet.py utzoomat` faller om det går över en tredjedel av vad motorn tål.
- **"ObjectDB instances leaked at exit"** stod i loggen vid varje avslut före den 31 december. Kvittona på de 24 bilderna hämtas nu på samma sätt som de beställs (`docs/granskning/stabilitet.md`). Står raden kvar i en logg är det något annat som har blivit kvar.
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

**Slagfälten**, mätta dator mot dator den 31 december (400 till 1 000 slag per tal): normal mot normal vinner Torpet 50 av 100 på Slagfältet och 55 till 56 på Stora slaget (två arméer, fyra med lägren varannan, två mot två). Norr mot söder på Stora slaget: 51 mot 49. Svår vinner över normal i 54 till 57 av 100 som Torpet och 64 som Storgården på Slagfältet, och 54 till 57 och 52 till 57 på Stora slaget. Normal och svår vinner alla slag mot lätt. Lätt mot lätt: Torpet 61 på Slagfältet, och 54, 50, 47 och 47 på Stora slaget med två, tre och fyra arméer och två mot två. En låtsad nybörjare på lätt vinner 100 av 100 om alla skickas på en gång eller en grupp i taget med tjugo sekunder emellan, och om den väntar in datorn 99 till 100 på Slagfältet och 99 och 75 (Torpet och Storgården) på Stora slaget; mot normal 12 av 100 om den väntar in datorn. Striden varar drygt tre minuter på Slagfältet och upp till drygt fem på Stora slaget, det längsta slaget på lätt var 16 minuter, och inget slag av 4 800 blev oavgjort. Ingen människa har spelat ett helt slag efter ändringarna.

Mät om med kommandona i `CLAUDE.md` (`dator`, `startplatser`, `nyborjare`, `--med-platser`) när reglerna eller datorn ändras.

## Det som gick in den sista dagen

Allt nedan är inne i `main` och har haft en egen granskare (`docs/granskning/granskare.md`), utom där det står annat. Listan för spelaren står i `CHANGELOG.md`, skälen i `docs/beslut.md`.

Slagfältet med längre strider, tangenterna för trupperna, Reträtt, den fällda gaffeln hos gardet som tar emot en stormning, skytten som lyder en order att gå, logens knapp, raden om den som är låst i närstrid, larmraden och ordningen bland beskeden, överblicken, gänget, Kartans upplösning, Mätaren, den målade marken på platta och telefon, vägarna och kritan som inte tynger spelet, rättningen av kraschen vid avslut, slutgranskningens rättningar (reglerna, nätet, gränssnittet, rörelserna, husen, texterna) och listan över det nya på webbsidan.

Natten efter att utkastet först var byggt gick sju ändringar till in, på Arons ord ("Om vi skulle försöka bygga det resterande också"): de beredda vapnen, flikarnas ord på datorn och logens knapp, rådgivarens tystnad, ritningen av figurerna och det som väntar på kartan, nätets tre rättningar, lätt på slagfälten, och de ensammas tecken i överblicken. De står under Nattens arbete efter utkastet i `docs/beslut.md`.

Öppet på GitHub när sessionerna slutade: **#325**, som tar bort tecknet för en upplöst grupp i samma bildruta (se Överblicken nedan). Den är provad av sin författare men inte granskad, och är inte med i utkastet. Slås den ihop efter att 0.9.2 är publicerad ska versionen höjas först.

## Fynd från granskarna som står kvar

- **Avslutet** är rättat men inte provat för hand på en riktig telefon, Windows eller Mac. Importen av bilder utan fönster (`--headless --import`) dog 2 gånger av 38 med rättningen och 0 av 34 utan, med samma slags minnesfel som brusbilden ovan; rättningen körs inte under importen, och skillnaden är för liten för att säga något. Dör importen i ett bygge hos GitHub: kör om jobbet.
- **Den målade marken** är inte mätt på en riktig platta. Står "Den målade marken fungerar inte här" i loggen har den gamla vägen tagit över, och då är allt som förut men utan vinsten.
- **Figurens ytterkontur ligger i en egen bild** och kostar ritanrop på grafikkortet (1 386 i en bildruta med torpet fullt av folk, 3,4 per räfsare). Det är det största som är kvar av det Arons bror märkte, och det går inte att mäta utan ett riktigt grafikkort: mät på en riktig dator innan arken läggs ihop (`docs/granskning/slutgranskning/prestanda-datorn.md`, Tredje steget). 160 murrutor som väntar med kofoten i handen kostar något mer än förut (1,74 mot 1,56 ms), och kofoten dragen över en mur som väntar i paus gör ingenting: bara ett tryck med murverktyget tar bort rutan.
- **De beredda vapnen:** rakt framifrån och bakifrån är räfsans och spadens beredda hållning nästan lik den i strid på 1×, och cyklistens skillnad mot vila är liten i alla vyer. Logens knapp (F6) är inte provad med flera loger i det färdiga spelet, bara i testerna.
- **Överblicken:** tecknen läser om vilka grupper som finns var femte del av en sekund (`Every` i `game/Ui/GroupTokens.cs`, sedan #286). När den sista i en grupp ger upp ligger gruppens tecken därför kvar ett ögonblick (högst 165 ms mätt) medan den som gav upp går hem och fortfarande syns. Det avslöjar ingenting: en grupp som går ur sikte tappar sitt tecken i samma tick (25 av 25 mätta). Men vakten i `Siktprov.cs` larmar för det, och `slumpklick.py match --sikt` föll därför en gång av tre körningar den sista natten ("1 visar det man inte vet: tecknet för grupp 8"; 4 gånger på 20 000 klick, lika ofta före och efter nattens ändringar). Rättningen ligger i pull request #325. Berättarens rad kan ligga över ett tecken högst upp en kort stund. Klick på tecken medan larmen syns är provade för hand, inte i det fasta provet (`overblick` klickar först när larmen är borta), och fingertryck på Sixten under ett larm är inte provat. Med hela kartan i bild tar spelets egen del av bildrutan 4,1 ms mot 3,7 före de ensammas tecken. Telefonens gräns för tecknen (0,36) väntar på Arons svar: förslaget är 0,30, och arket ligger i `docs/granskning/slutgranskning/bilder/overblicken_telefonens_grans.jpg`.
- **Nätet:** matchen kan räknas isär, med besked, om värden dör strax efter en överlämning och den som tystnade själv står först på tur att bli värd (36 av 160 slumpade matcher; punkt 10 i `docs/granskning/slutgranskning/regler.md`, med förslag: en ny turordning för vem som blir värd). En gäst med ett ändrat spel kan stoppa en match, och något oftare än förut genom att ljuga om någon annan. En lagkamrat med hackande uppkoppling kan hålla matchen i upp till en minut. Beskeden är inte sedda i bild, och inget av det är provat mellan riktiga telefoner.
- **Avslutet efter kampanjens slutsida** (`--berattelse=epilog`) dog en gång av 13 på telefonen utan fönster (signal 11 i libcoreclr), i ett läge som `Farewell` inte täcker. Inte utrett.
- **Mätverktyget på plattan** (Prova vad som tynger): proven är till för att mäta, inte för att spela med.

## Idéer som har legat sedan förr

Landsfiskalen den 1 augusti som en klocka för matchen, väder som påverkar och veckans vara (`docs/beslut.md`), och varslet på Myrbäcken, som kommer senare än på de andra kartorna.

## Grenarna

Grenarna `claude/...` på GitHub är sessionernas arbetsgrenar. De innehåller inget som saknas i `main`, utom filmer och hörprov som med flit inte ligger i `main` (`claude/f8-filmen`, `claude/f34-hjulspar`) och det som står under Det som var på väg in. De kan ligga kvar eller tas bort. Under Releases ligger också ett gammalt utkast för 0.9.0, som aldrig gavs ut och kan tas bort.
