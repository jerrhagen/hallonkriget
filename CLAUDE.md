# CLAUDE.md – Hallonkriget

Ett RTS i Knights and Merchants anda, på en liten småländsk bondgård 1958. Torpet (Algot och katten Sixten) mot Storgården (Holger och hunden Major). Hobbyprojekt, gratis, för Aron och några kompisar.

Den här filen är projektets grundlag. Uppdatera den när ett beslut tas.

## Var saker står

- `docs/designdokument.md`, `docs/produktionskedjor.md`, `docs/implementationsplan.md`: hela specen, exporterad från designdokumentet. Läs det avsnitt som gäller innan du bygger något. Ändra inte det specen fastslår utan att fråga Aron.
- `docs/beslut.md`: beslut som tagits efter designdokumentet.
- **Omtaget (22 december 2026)** står överst i `docs/beslut.md` och går före designdokumentet och Produktionskedjor där de säger olika. Stegen står i `docs/implementationsplan.md` under Omtaget.

## Målet

1. Spelmekaniken ska vara så lik Knights and Merchants att den som har spelat det känner igen sig direkt, utan att vara en kopia.
2. Gränssnittet ska vara bra och enkelt. Ingenting som bara är pynt.
3. Gården ska kännas som en svensk bilderboksgård som byggs ut med uthus och småhus. Egna figurer: inget lånas från någon annans.

## Git

Repot är privat och ligger under `jerrhagen`. `git config user.email` ska svara `svensson.aron@gmail.com`. Kör gh med `GH_TOKEN=$(gh auth token --user jerrhagen) gh ...`. Ett steg är en gren och en pull request. Den styrande sessionen slår ihop; andra sessioner slår inte ihop själva.

## Mappar

```
data/        speldata i JSON (varor, byggnader, enheter, mat, kartor, kampanj)
sim/         simuleringskärnan, rent C#, inga Godot-beroenden
sim.tests/   xUnit: determinism, beroenden, enhetstester per modul
sim.cli/     kör matcher utan grafik
net/         multiplayer i låsteg, rent C# utan Godot (net/README.md)
net.tests/   xUnit: hela matcher över ett nät i minnet
game/        Godot 4.4-projektet (C#), läser GameState och ritar
art/         SVG-källor, palette.json, svg-biblioteket och render.py; ljudens syntes i art/ljud/
docs/        designdokumentet och beslut
```

Speldatan läses av `sim/Data` till `GameData`. Varje mapp under `sim/` är en modul med ett tydligt gränssnitt och egna tester. En arbetssession tar en modul i taget.

## Kommandon

```
dotnet test                         # alla tester, ska alltid vara gröna
dotnet run --project sim.cli        # kör byggordningen brodgarden i 90 min och svarar på fas 1:s kontrollfråga
dotnet run --project sim.cli -- brodgarden 120 1958 --byggnader   # byggordning, minuter, frö, byggnadernas läge
dotnet run --project sim.cli -c Release -- dator 1000 normal --minuter=120   # dator mot dator, vinstandel per läger (--visa för en match)
dotnet run --project sim.cli -- jamfor a.hkr b.hkr   # första tick där två repriser av samma match skiljer sig
python game/Net/natprov.py          # två Godot-processer spelar mot varandra över localhost (game/Net/README.md)
python3 art/husmatt.py              # mäter husen åt vyn: väggens fot, skorstenar, hagar (render.py gör det efter varje hus)
python3 art/render.py               # SVG -> PNG (kräver: pip install resvg-py)
python3 art/ljud/render.py [namn]   # ljud och musik -> WAV i game/Audio (kräver: pip install numpy scipy)
python3 art/ljud/check.py           # kontrollerar nivåer, toppar och skarvar, ritar spektrogram i art/out/ljud (kräver också pillow)
```

Godot-projektet öppnas från `game/project.godot` med Godot 4.4 .NET.

Utan fönster (Linux, `$GODOT` är Godot-binären):

```
$GODOT --headless --path game --import                     # importera nya bilder
$GODOT --headless --path game --build-solutions --quit     # bygg C#
xvfb-run -a -s "-screen 0 1280x720x24" $GODOT --path game --rendering-driver opengl3 \
    --resolution 1280x720 -- --skarmbild=/tmp/bild.png --zoom=1.0   # skärmbild av spelet
```

Spelets argument efter `--` (se `game/Scenes/Gard.cs`): `--karta=hemmanet` (`grannarna` mot datorn, med `--svarighet=latt|normal|svar`), `--lager=storgarden`, `--byggordning=brodgarden` spelar en byggordning åt spelaren, `--spola=70` spolar fram minuter, `--kamera=24,12` (rutor), `--zoom=0.5`, `--flik=bygg|forrad|folk|arme` öppnar en flik, `--valj=lillstugan` öppnar en byggnad, `--grupp=0` väljer en grupp, `--bygga=vedboden --mus=26,16` visar en byggnad som ska placeras, `--klicka=300,28;40,270` klickar i gränssnittet och `--peka=x,y` håller musen där (enheter, fönstret är 720 högt), `--provspara` sparar, laddar och jämför, `--filma=100 --hastighet=1` sparar 100 bilder (en var tredje bildruta; kör Godot med `--fixed-fps 30`), `--utan-papper`. Spelet är tyst när det tar skärmbilder. `--ljudprov=fil.wav --ljudsekunder=60` spelar in det som hörs, skriver vilka ljud som spelades och avslutar; det går med `--headless` (se `game/Audio/GameAudio.cs`).

Granska gården utan gränssnitt med `res://Scenes/Vyprov.tscn`: dator mot dator på `grannarna`, `--spola=40 --vyer=14,26,0.5;84,26,1 --skarmbild=gard.png`, `--spola=0 --alla=klara|byggen|tagna` ställer upp alla hus, `--matt=5` mäter bilder per sekund.

I spelet: vänsterklick väljer och bygger, högerklick eller Escape avbryter (Escape öppnar menyn när inget är valt). Pilar, WASD, musen mot kanten eller mittenknappen flyttar kartan, hjulet zoomar mot pekaren, H visar gården. Q är stigen, F1–F4 flikarna. Mellanslag pausar, 1 och 2 väljer hastighet, F5 sparar och F9 laddar snabbsparet i `user://spara/`.

Gränssnittet ligger i `game/Ui/`; vad varje fil gör står överst i `Hud.cs`. Det mäts i enheter där fönstret är 720 högt, och ikonerna räknas om till skärmens punkter av `Icons`.

Efter `art/render.py`: nya 2×-bilder ska ha `mipmaps/generate=true` i sin `.import`-fil.

## Determinismregler för sim/

Kärnan är `GameState.Tick(kommandon)`. Samma tillstånd och samma kommandon ger exakt samma nya tillstånd, på alla datorer. Reglerna kontrolleras av `sim.tests`:

1. Inga flyttal (`float`, `double`, `decimal`) i `sim/`. Positioner är heltal i 1/256 ruta (`Fixed`), hastigheter och procent är heltal.
2. En enda slumpgenerator, `Rng` (xorshift64), som ingår i tillståndet och seedas vid matchstart. `System.Random` är förbjuden.
3. Ingen iteration över `Dictionary` eller `HashSet` där ordningen påverkar resultatet. Använd listor och arrayer med fasta id-nummer.
4. Ingen klocka, ingen `DateTime`, `Stopwatch`, `Environment.TickCount`, inga trådar eller `Task`. Tiden är tickräknaren.
5. Ingen referens till Godot.
6. `Hash()` täcker hela tillståndet. Lägger du till ett fält i tillståndet ska det in i `Hash()`.

Tick: 10 per sekund. Ordning inom ett tick: tillämpa kommandon, flytta personer, produktion, leveranser, humör, strid, datorspelare, öka tickräknaren.

## Konventioner

- Namn i koden på engelska (`GameState`, `Building`). Kommentarer, docs och commit-meddelanden på svenska.
- Speldata-id är svenska utan å, ä, ö: `mjol`, `agg`, `stickad_mossa`, `koket`.
- Allt som står i tabellerna i Produktionskedjor ligger i JSON under `data/`, inte i kod. Generell kod, inte en klass per byggnad.
- Tester före funktion. En session börjar med testet för det som ska byggas.
- Små commits, en per avslutad uppgift i faslistan.
- Grafik: SVG som skrivs (eller genereras) av kod under `art/`, renderas till PNG med `art/render.py`. Ingen handritad grafik i binärformat utan SVG-källa.
