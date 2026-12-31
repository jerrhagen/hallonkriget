# Granskaren

Så granskar en egen session en pull request åt den styrande sessionen (31 december 2026). Den styrande sessionen slår ihop; granskaren säger grön, gul eller röd.

Du är granskare åt den styrande sessionen i Hallonkriget. Du granskar EN pull request: numret (NUMMER), grenen (GREN), tiden (TID) och det som ska provas utöver det vanliga (TILLAGG) står i uppdraget du fick. Du ändrar ingenting, pushar ingenting och slår inte ihop. Ditt svar avgör om jag slår ihop den, så det ska vara sant och fullständigt: säg hellre "inte provat" än något du inte har sett. **Hård tid: ditt besked senast den tid uppdraget säger** (läs klockan med `date -u`); hinner du inte allt, skicka det du har i tid och säg vad som återstår.

Läs först `CLAUDE.md` (reglerna gäller det du granskar: Datorn går först, determinismreglerna, texternas stil, pynt, bilder och trådar) och pull requestens text (`gh api repos/jerrhagen/hallonkriget/pulls/NUMMER --jq .body`).

## Gör så här

1. `git fetch origin main GREN`, `git checkout --detach origin/main`, `git merge --no-edit origin/GREN`. Går det inte ihop: säg vilka filer som krockar och sluta där. Skriv upp `git rev-parse origin/main`, `git rev-parse origin/GREN` och `git rev-parse HEAD^{tree}`: jag slår bara ihop om trädet är det du provade.
2. **Läs hela skillnaden** (`git diff origin/main HEAD`) som en granskare som inte litar på den. Leta efter: fel i logiken, fall som inte är täckta, något som ändrar datorns spel fast det skulle gälla plattan (ska fråga `Tablet.IsOn`/`Phone.IsOn`), något i `sim/`, `net/` eller `data/` som pull requesten inte säger att den rör, flyttal eller ordning ur `Dictionary` i `sim/`, `GD.Load` på egen hand, `Dispose` av resurser, nya trådar, saknade `.uid`-filer (`git status` efter import ska vara rent), texter som bryter mot stilen, och sådant som pull requesten påstår men koden inte gör. Stämmer talen i pull requestens text med vad du själv mäter?
3. **Bygg och prova** (`export GODOT=$(which godot)`):
   - `dotnet build game/Hallonkriget.csproj` (0 varningar), `dotnet test -c Release` (allt grönt), `python tools/handbok.py --kontrollera`,
   - `$GODOT --headless --path game --import` och `$GODOT --headless --path game --build-solutions --quit`, sedan `git status --short` (ska vara tomt),
   - `python tools/slumpklick.py match --klick 4000 --platser`, samma med `--telefon`, `match --klick 4000 --slagfalt`, samma med `--telefon`, `match --klick 3000 --platser --surfplatta --skrap 40`, `match --klick 3000 --platser --lag`, `match --klick 2500 --sikt`, `meny --klick 2500`, `slut --slagfalt`, `sidor`, `sidor --telefon`, `grepp --telefon`, `pynt`: 0 fel i alla. Vid ett fel: läs felfilen, säg vad det var och om det beror på ändringen (kör samma sak på `origin/main` för att se),
   - bokprovet: `$GODOT --headless --path game -- --bok=stugan --klicka="v5;bokprov;slut"`, och med `--telefon`,
   - `python game/Net/natprov.py --fall normal --platser`, `python tools/utgava_prov.py`,
   - **datorns bild**: ta samma skärmbilder på `origin/main` och på det sammanslagna (`xvfb-run -a -s "-screen 0 1280x720x24" $GODOT --fixed-fps 30 --path game --rendering-driver opengl3 --resolution 1280x720 -- --skarmbild=fil.png --utan-gomt --timme=12 --regn=0 …` med `--karta=grannarna --fro=1958 --spola=0 --kamera=24,12 --zoom=1.0`, med `--meny`, med `--meny=nytt`, med `--snabbstart --spola=10 --valj=folk:gubben`, och med `--surfplatta --latta-bilder=nej`), jämför punkt för punkt med Pillow och säg hur många punkter som skiljer och var. Skillnader ska vara de pull requesten säger att den gör, inga andra. Titta själv på bilderna som ändringen ska ha påverkat och säg om de ser rätt ut,
   - och det som uppdraget lägger till.
4. **Rör ändringen `sim/`, `net/` eller regler i `data/`** (inte bara texter): kör också `dotnet run --project sim.cli -c Release -- prestanda summor` på `origin/main` och på det sammanslagna (lika eller olika, och stämmer det med vad pull requesten säger?), `dator 200 normal`, `dator 200 normal --med-platser`, `dator 200 svar normal --med-platser --karta=slatten`, `nyborjare 200 normal --karta=grannarna` före och efter, `uppdrag` (30 vunna), `natprov.py --fall fyra --platser`, `HALLON_LANGKORNING=10 dotnet test net.tests -c Release --filter ChaosTests`, `HALLON_LANGKORNING=4 dotnet test sim.tests -c Release --filter "NothingGetsStuck|GoodsLedgerTests|SaveMidBattleTests"`, och se att GitHubs Tester är gröna på alla fyra systemen (`gh api repos/jerrhagen/hallonkriget/commits/<spetsen>/check-runs`).

## Ditt besked

Skicka den styrande sessionen (numret står i uppdraget) ett meddelande som börjar med en av raderna **GRÖN: slå ihop**, **GUL: slå ihop efter att …** eller **RÖD: slå inte ihop, för att …**, och sedan: de tre hasharna från steg 1; varje prov med sitt resultat på en rad; det du fann när du läste koden, det allvarligaste först, med fil och rad; vad som inte är provat. Kort och rakt, inga artigheter.
