# Styrningen

Så arbetar den styrande sessionen. Den som tar över styrningen läser det här först, sedan `CLAUDE.md`, `docs/arbetssatt.md`, de översta avsnitten i `docs/beslut.md` och Förädlingen i `docs/implementationsplan.md`.

**Sessionerna slutade vid nyår 2026.** Läget då, och hur arbetet tas upp igen, står i `docs/overlamning.md`.

Sedan den 24 december 2026 styr en molnsession. Arons dator kraschade medan han var bortrest, och med den försvann sessionen som styrde och de agenter som gick på datorn. Det här dokumentet finns för att reglerna inte ska ligga i en enda session igen.

## Uppdraget

Aron bad den 22 december 2026 Claude att bygga klart spelet självständigt. Han svarar inte på frågor: ta beslutet, skriv det kort i `docs/beslut.md` och gå vidare. Han har sagt att varje steg ska vara "top notch". Arbetet ska starta om av sig självt när det har stannat, och varje femtimmarsfönster ska användas.

Målet står i `CLAUDE.md` (tre punkter) och mandatet i `docs/arbetssatt.md`. Det som ska göras står under Förädlingen i `docs/implementationsplan.md`; ett steg är klart när det är sammanslaget och ikryssat där.

## En session styr

- En session styr och startar andra sessioner för avgränsade steg. Högst en session skriver i en mapp åt gången. Regeländringar i `sim/` samlas hos balanssessionen (F7a), så att balansen mäts mot en enda uppsättning regler.
- Ett steg är en gren och en pull request. Bara den styrande sessionen slår ihop till `main`.
- Halvfärdigt arbete på en gren fortsätter man på. Man börjar inte om.
- Tvinga aldrig en push till `main`. Commit-meddelanden på svenska, utan modellnamn.

## Innan något slås ihop

1. Slå ihop `origin/main` i grenen och kör `dotnet test -c Release`: grönt.
2. Spelet bygger (`dotnet build` i `game/`, eller `$GODOT --headless --path game --build-solutions --quit`).
3. Flödet Tester är grönt på GitHub när pull requesten rör `sim/`, `net/`, `data/` eller testerna. Det är där Windows och macOS räknar samma kontrollsummor som Linux.
   GitHub får ibland ingen Mac-maskin på en kvart eller mer. Är Windows och Linux gröna och `git diff origin/main -- sim net` tom, går det att slå ihop utan att vänta: kontrollsummorna kan inte ha ändrats, och körningen på main efter sammanslagningen går på alla tre. Rör pull requesten `sim/` eller `net/` väntar man på Mac. Undantaget är när GitHub inte har några Mac-maskiner alls (jobbet avbryts två gånger med "not acquired by Runner", som den 24 december): då slås den ihop på Windows och Linux, Mac-jobbet på main körs om tills det har gått grönt, och ett prov som faller där går före allt annat. Ingen utgåva görs innan main har gått grönt på Mac.
4. En egen bild ur det sammanslagna spelet, varje gång vyn är rörd. Git slår ihop en shader utan konflikt fast den inte går att kompilera, och varken bygget eller testerna märker det. Bilderna och filmerna som rapporten pekar på är granskade och håller måttet. Datormatcherna ser rimliga ut när reglerna har ändrats.
5. Efter sammanslagningen: kryssa i steget i planen, säg till de sessioner som berörs att `main` har rört sig, och skicka bilder och filmer till Aron som filer. Han läser på mobilen och ser bara det som skickas dit.

Kontrollera efter varje sammanslagning att pull requesten står som merged: en vakt i ett skript kan hoppa över den utan att det syns (det hände med felsökningen den 24 december, när ett commit-nummer jämfördes med fel antal tecken).

## Nya sessioner

Startas i molnet med `create_session`: modellen `opus` (Opus 5.6), extra hög effort (`xhigh`), läget auto, taggen `hallonkriget`, repot `jerrhagen/hallonkriget` och en egen gren `claude/<steg>`. Titeln börjar med "Hallonkriget:".

Briefen bygger på `docs/arbetssatt.md` och säger dessutom: vilket steg i planen, vilka filer sessionen äger, vad klart betyder, vilka bilder eller mätningar rapporten ska visa, och att sessionen öppnar en pull request men inte slår ihop den.

En session som har ersatts av en ny döps om till "… – ersatt, svara inte" och lämnas. En molnsession som arbetar avbryts aldrig.

## Pulsen

En schemalagd uppgift väcker den styrande sessionen en gång i timmen. Finns inget att göra räcker en rad till svar. Ordningen:

1. **Lever arbetet?** Lista sessionerna. En session som stannade på användningstaket (läget failed, med ett besked om när fönstret nollställs) väcks med ett meddelande när fönstret är nollställt: pusha det du har, slå ihop `origin/main`, fortsätt där du var. En session som har ställt en fråga får ett svar.
2. **Öppna pull requests.** Granska det som är klart enligt listan ovan och slå ihop.
3. **Nästa steg.** Finns utrymme och ett okryssat steg som inte krockar med en session som skriver i samma filer: starta det.
4. **Fastnat?** En session som har stannat utan pull request av annat skäl får ett meddelande, eller så tar en ny session över grenen.

Är alla steg i planen ikryssade stängs pulsen av.

## Användningen

Alla sessioner delar på samma kvot. Den 23 december tog tio sessioner slut på ett femtimmarsfönster på under två timmar, och det fönstret kostade 14 % av veckans kvot. Fler sessioner ger alltså inte mer arbete per vecka, bara fler steg i luften på en gång. Hellre sex eller sju sessioner som blir klara än tio som stannar halvvägs.

Den styrande sessionen är dyrast per steg, eftersom dess sammanhang är störst och läses om vid varje verktygsanrop. Den 24 december drog den 28 procentenheter av veckans Fable-kvot på tre och en halv timme. Håll den snål: få anrop per granskning, bilder bara när de avgör något, och ingen puls som bara tittar. En fråga som Aron ska godkänna i appen (en ny miljö, öppnat nät) stängs så fort en annan händelse kommer in, så be honom i stället göra ändringen i inställningarna.

En molnsession kan inte läsa av hur många procent som är använda. `get_session` på den egna sessionen visar under `rate_limit_info` om fönstret är öppet och när det nollställs. Taket syns annars på att sessionerna stannar, med ett besked om samma klockslag. Pulsen fortsätter att gå och väcker dem efter det. Säg till sessionerna att pusha ofta: en behållare som har stått stilla länge kan försvinna, och det som inte är pushat försvinner med den.

Ordningen när kvoten inte räcker till allt: balansen (F7a) och kullarna (F16) först, eftersom andra steg väntar på dem, sedan de pull requests som redan är öppna, sedan resten.

## Testerna i molnet

Sessionerna arbetar på Linux och kör alla tester där. Windows och macOS körs av flödet Tester på GitHub. Spelet för Windows, Mac och Linux byggs av flödet Export (`gh workflow run export.yml`, eller samma sak genom GitHubs API). Verktygen installerar varje session själv; det står under Miljön i `docs/arbetssatt.md`.

## Om Arons dator kommer tillbaka

- Den schemalagda uppgiften `hallonkriget-reservstyrning` på datorn tar bara över om ingen har checkat in på 75 minuter. Så länge molnet arbetar gör den ingenting. Stäng av den om molnet ska fortsätta styra.
- Sessionen som styrde på datorn ("Hur ligger vi till i detta projekt?") ska inte väckas igen utan att den får veta att styrningen har flyttat.
- I arbetsträden på datorn kan det ligga arbete som aldrig pushades: påskäggen (F12) efter den 23 december 23:18 UTC, ljudet för det nya och det femte speltestet. Pusha det till egna grenar innan något annat görs, så att det går att jämföra med det molnet har gjort sedan dess.
