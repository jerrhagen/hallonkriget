# CLAUDE.md – Hallonkriget

Ett RTS i Knights and Merchants anda, på en liten småländsk bondgård 1958. Torpet (Algot och katten Sixten) mot Storgården (Holger och hunden Major). Hobbyprojekt, gratis, för Aron och några kompisar.

Den här filen är projektets grundlag. Uppdatera den när ett beslut tas.

## Var saker står

- `docs/designdokument.md`, `docs/produktionskedjor.md`, `docs/implementationsplan.md`: hela specen, exporterad från designdokumentet. Läs det avsnitt som gäller innan du bygger något. Ändra inte det specen fastslår utan att fråga Aron.
- `docs/beslut.md`: beslut som tagits efter designdokumentet.
- `docs/utgavor.md`: versionen och hur en utgåva görs. `docs/installera.md` är för kompisen som ska spela.
- `docs/styrning.md`: hur den styrande sessionen arbetar (uppdraget, pulsen, nya sessioner, granskningen före en sammanslagning). `docs/arbetssatt.md` är underlaget för varje session som får ett eget steg.
- **Omtaget (22 december 2026)** står överst i `docs/beslut.md` och går före designdokumentet och Produktionskedjor där de säger olika. Stegen står i `docs/implementationsplan.md` under Omtaget.

## Målet

1. Spelmekaniken ska vara så lik Knights and Merchants att den som har spelat det känner igen sig direkt, utan att vara en kopia.
2. Gränssnittet ska vara bra och enkelt. Ingenting som bara är pynt.
3. Gården ska kännas som en svensk bilderboksgård som byggs ut med uthus och småhus. Egna figurer: inget lånas från någon annans.

## Git

Repot är Arons privata projekt och ligger under `jerrhagen` (publikt på GitHub). `git config user.email` ska svara `svensson.aron@gmail.com`. Kör gh med `GH_TOKEN=$(gh auth token --user jerrhagen) gh ...` på Arons dator; i en molnsession är gh redan inloggad, och där går bara `gh api`. Testerna körs där sessionen arbetar innan något slås ihop: `dotnet test -c Release`, och `dotnet build` i `game/`. Sedan den 24 december 2026 arbetar alla sessioner i molnet, på Linux. GitHub Actions används bara för det som inte går att göra där: testerna på Windows, macOS och Linux när `sim/`, `net/` eller `data/` har ändrats (kontrollsummorna ska stämma mellan plattformarna), och exporten av programmen för Windows, Mac och Linux (`gh workflow run export.yml`, körs för hand). Flödet Utgåva (`utgava.yml`) gör samma sak och lägger upp ett utkast under Releases; bara Aron publicerar. Lägg bara till körningar där som ger något de lokala testerna inte ger. Ett steg är en gren och en pull request. Den styrande sessionen slår ihop; andra sessioner slår inte ihop själva. Hur den arbetar står i `docs/styrning.md`.

## Mappar

```
data/        speldata i JSON (varor, byggnader, enheter, mat, kartor, kampanj)
sim/         simuleringskärnan, rent C#, inga Godot-beroenden
sim.tests/   xUnit: determinism, beroenden, enhetstester per modul
sim.cli/     kör matcher utan grafik
net/         multiplayer i låsteg, rent C# utan Godot (net/README.md)
net.tests/   xUnit: hela matcher över ett nät i minnet
game/        Godot 4.4-projektet (C#), läser GameState och ritar
art/         SVG-källor, palette.json, svg-biblioteket och render.py; ljudens inspelningar och låtarna i art/ljud/
docs/        designdokumentet och beslut
```

Speldatan läses av `sim/Data` till `GameData`. Varje mapp under `sim/` är en modul med ett tydligt gränssnitt och egna tester. En arbetssession tar en modul i taget.

## Kommandon

```
dotnet test -c Release              # alla tester, ska alltid vara gröna (Release går flera gånger fortare)
HALLON_LANGKORNING=14 dotnet test sim.tests -c Release --filter NothingGetsStuck   # långa datormatcher med en vakthund som letar efter det som fastnar
HALLON_LANGKORNING=4 dotnet test sim.tests -c Release --filter "GoodsLedgerTests|InspectionTests|LookingTests|BrokenSaveTests|ScratchTests|SaveMidBattleTests"   # varuräkning, inspektion, frågor, trasiga sparfiler, arbetsminnet och ögonblicksbilden över långa matcher (docs/granskning/felsokning.md)
python tools/slumpklick.py match    # tusentals slumpade klick i spelet, utan fönster (även uppdrag, meny, slut; --lag spelar två mot två, --skrap 40 städar minnet långsamt med flit)
python tools/langkorning.py         # lång körning som mäter minne (--fonster ritar också; --fro 13 --minuter 150 --med --svarighet=normal --bara-bodarna är en match som räcker i tre timmar)
python3 tools/lasbarhet.py          # syns folket lika bra i varje ljus? En strid på dagen, kvällen, natten och i regn (kräver: pip install numpy pillow)
python game/Net/natprov.py --fall alla   # flera spelare på riktigt, elva fall, mellan processer på samma dator (--mot mapp: mot en annan version av spelet)
sudo python3 tools/internetprov.py  # anslutningen över ett låtsat internet: två hem med var sin router (Linux, root, nftables, miniupnpd)
HALLON_LANGKORNING=40 dotnet test net.tests -c Release --filter ChaosTests   # flera spelare med slumpade avbrott och värdbyten, fyrtio gånger fler matcher än vanligt
dotnet run --project sim.cli        # kör byggordningen brodgarden i 90 min och svarar på fas 1:s kontrollfråga
dotnet run --project sim.cli -- brodgarden 120 1958 --byggnader   # byggordning, minuter, frö, byggnadernas läge
dotnet run --project sim.cli -c Release -- dator 1000 normal   # dator mot dator, vinstandel per läger, hur ofta det avgörs vid hallonsnåret, arméer och vad som används (--visa för en match, --karta=slatten, --snabb för snabbstart, --bara-bodarna utan snåret)
dotnet run --project sim.cli -c Release -- dator 400 svar normal   # svår mot normal
dotnet run --project sim.cli -- hojder myrbacken --bild=/tmp/myrbacken.ppm   # kartans höjder i siffror och som skuggad bild (utan namn: alla kartor)
dotnet run --project sim.cli -c Release -- startplatser alla 200   # är kartorna rättvisa? Vinstandel per startplats och per läger (slatten 400 för en karta, --snabb för snabbstart; mät om när reglerna eller datorn ändras; --karta skriver bara ut kartan som text)
dotnet run --project sim.cli -c Release -- prestanda tick   # vad ett tick kostar, del för del, i en lång match (strid: 60 mot 60, ladda: spara och ladda, start; summor: kontrollsummor ur 20 matcher, lika före och efter betyder att reglerna är desamma)
python tools/matspelet.py --mot ../main/game   # bildrutor och minne i menyn, en ny match och på långt håll, före och efter (se docs/beslut.md, Prestanda; --natt mäter klockan elva på kvällen i regn)
dotnet run --project sim.cli -- jamfor a.hkr b.hkr   # första tick där två repriser av samma match skiljer sig
python game/Net/natprov.py          # två Godot-processer spelar mot varandra över localhost (game/Net/README.md)
python3 art/byggprov.py smedjan_torpet   # bygget av ett hus i tolv bilder, i art/out/byggprov.jpg
python3 art/ordning.py              # ligger allt på husen i rätt ordning? Dörrar bakom taket, portblad framför fönstren, inget i luften (sex sekunder; --ark ut.png visar delarna)
python3 tools/husark.py             # arket över alla hus i spelet: dörren stängd och öppen, någon går in, natt, taget, bygge och rivning (stugan ladugarden, --mark plan, --mot ../main/game; kräver $GODOT, pillow och numpy)
python3 art/bitprov.py kvarnen      # visar ett hus bitar i var sin färg: vad som är hus, saker och mark (art/STIL.md, Bitarna)
python3 art/husmatt.py              # mäter husen åt vyn: väggens fot, skorstenar, hagar (render.py gör det efter varje hus)
dotnet run --project sim.cli -c Release -- uppdrag gassen     # ett uppdrag i kampanjen med sin spelplan (--karta, --passiv; utan namn: alla)
python3 art/render.py               # SVG -> PNG (kräver: pip install resvg-py pillow numpy)
python3 art/people/vantark.py       # mäter småsakerna hos den som väntar: ingen får se ut som ett slag (--ark ut.png ritar dem)
python3 art/people/bara_rorelser.py # folkets rörelser i folk_rig.json ur källorna, utan att arken ritas om (med djur: djurens och ekipagens i djur_rig.json)
python tools/trailer.py             # spelar in filmen om spelet: tagningar, skyltar, klipp, musik -> bygge/film/ (docs/trailer/README.md)
python tools/exportera.py           # exporterar till Windows, Mac och Linux i bygge/ (kräver Godots exportmallar)
python tools/provstart.py bygge/Hallonkriget-0.9.0-windows.zip --namn=windows   # startar ett färdigt paket som en kompis gör
python tools/utgava.py kontrollera  # går det att göra en utgåva? (python tools/utgava_prov.py provar verktygen)
python tools/handbok.py             # bygger handboken i docs/handbok (html och pdf) ur data/, texterna i data/handboken.json och bilderna; --kontrollera säger om den är gammal, --bilder tar om bilderna ur spelet, --sidor mapp ger sidorna som png (kräver Chrome och: pip install pillow resvg-py)
python3 art/ljud/render.py [namn]   # inspelningarna och låtarna i art/ljud -> game/Audio (kräver: pip install numpy scipy soundfile)
python3 art/ljud/check.py           # kontrollerar nivåer, toppar, skarvar och licenser, ritar spektrogram i art/out/ljud (kräver också pillow; --mot mapp jämför med äldre ljud)
python3 art/ljud/sources.py         # skriver art/ljud/KALLOR.md ur inspelningar/kallor.json; en ny inspelning ska ha en post där
```

Godot-projektet öppnas från `game/project.godot` med Godot 4.4 .NET.

Utan fönster (Linux, `$GODOT` är Godot-binären):

```
$GODOT --headless --path game --import                     # importera nya bilder
$GODOT --headless --path game --build-solutions --quit     # bygg C#
xvfb-run -a -s "-screen 0 1280x720x24" $GODOT --path game --rendering-driver opengl3 \
    --resolution 1280x720 -- --skarmbild=/tmp/bild.png --zoom=1.0   # skärmbild av spelet
```

Spelet börjar i huvudmenyn (`game/Scenes/Spel.cs`), och `Gard.cs` är en match. Med argument efter `--` startar det i stället direkt i en gård, så skärmbilder och prov behöver aldrig gå genom menyn. `--meny` visar menyn ändå, `--meny=nytt|ladda|flera|installningar` öppnar en sida i den, `--utgavor=http://127.0.0.1:8000/svar.json` frågar en annan adress än GitHub om det finns en ny version (utan det frågar spelet bara när det startas utan argument), och `--storlek=115` provar gränssnittets storlek. Två fönster mot varandra: `--lobby=vard --namn=Aron` och `--lobby=127.0.0.1 --namn=Kalle` (`--port=7977` hos värden och `127.0.0.1:7977` hos gästen om porten är upptagen; `--takt=8` i alla fönstren låter matchen gå åtta gånger så fort, och `--router=tyst|nej|delad` visar lobbyn när routern inte öppnar porten). `--titta=fil.hkr` visar en repris (`--spola=20` börjar där), och `--meny=repriser` listan.

Argument för gården (se `Gard.cs` och `Regi.cs`): `--karta=hemmanet` (mot datorn: `grannarna`, `slatten`, `skogstjarnen`, `myrbacken` och för fyra `hallonbacken`, med `--svarighet=latt|normal|svar` och `--grannar=1` för färre än kartan rymmer och `--lag=1,2,1,2` för lag, en siffra per gård), `--uppdrag=gassen` spelar ett uppdrag i kampanjen, `--lager=storgarden`, `--fro=1958`, `--byggordning=brodgarden` spelar en byggordning åt spelaren (i ett uppdrag spelas dess spelplan), `--meny=kampanj --klarade=4` visar kartbordet, `--berattelse=gassen --sida=fore|efter|tidning` en sida ur bilderboken (utan `--sida` alla i följd; `--berattelse=epilog --sida=1`–`4` är slutet, och `--resultat=35,2,8,mjölkpallen,boden` det tidningen vet: minuter, egna och grannens hemgångna, ett taget och ett förlorat hus), `--snabbstart` ger alla en färdig gård, `--bara-bodarna` stänger av hallonsnåret som ett sätt att vinna, `--dator` låter datorn spela alla gårdarna (bra för en armé att titta på), `--spola=70` spolar fram minuter, `--kamera=24,12` (rutor), `--zoom=0.5`, `--flik=bygg|forrad|folk|arme` öppnar en flik, `--valj=lillstugan` öppnar en byggnad (`!boden` grannens, `folk:kokerska` eller `person:12` en person, `folk:!barare` en av grannens), `--oppning` låter kameran visa uppdragets mål eller kartans hallonsnår först som när man startar från menyn, `--folj=sixten|major` låter kameran följa den och skriver ut vad den gör (`--gor=ved` väljer sysslan, se `Mascots.Wish`), `--grupp=0` väljer en grupp och tittar på den, `--bok=bagarstugan` slår upp Gårdsboken på ett hus, en vara, ett yrke, en enhet eller ett avsnitt (`steg`, `rad`, `tangenter` och id:na i `data/handboken.json`; också med `--meny=boken`), `--slut=vinst|forlust|ute` visar slutscenen och `--dagbok` dagboken (en match som `--spola` har avgjort visar själv ögonblicket före och sedan slutet), `--bygga=vedboden --mus=26,16` visar en byggnad som ska placeras, `--verktyg=stig|grus|riv` väljer ett verktyg, `--klicka=300,28;40,270` klickar (`h400,300` är högerklick, `x,y-x,y` ett drag, `v90` en väntan på 90 bildrutor och `Escape` en tangent), `--vanta=30` är bildrutor före bilden och `--peka=x,y` håller musen där (enheter, fönstret är 720 högt), `--provspara` sparar, laddar och jämför (skriver över snabbsparet), `--autospar=10` sparar av sig självt var tionde sekund (det gör spelet annars var femte minut, men inte när det tar skärmbilder; `game/Ui/AutoSaves.cs`), `--gomt=algen` får något gömt att hända, `--datum=1224` låtsas att det är en annan dag (listan i `docs/gomt.md`, som avslöjar allt), `--timme=21.5` låser ljuset vid ett klockslag, `--timme=dag` ger samma dagsljus jämt och `--regn=1` (0 till 1) bestämmer vädret, `--vind=0.8` låser vindens styrka och `--vind=0.8,180` också hållet i grader (0 åt höger, 90 nedåt), `--rok=a|b|c|d` byter utförande på all rök (`b` är förvalet) och `--elda` tänder i varje hus, `--dygnsfart=5` låter ljuset, vädret och bakgrundsljudet gå så många gånger fortare än matchen (med `--timme=2` börjar det då), `--filma=100 --hastighet=1` sparar 100 bilder (en var tredje bildruta; kör Godot med `--fixed-fps 30`), `--utan-papper`. `--film` filmar utan gränssnitt med en kamera som söker upp sitt motiv och åker längs en bana (`--motiv=arbete:smedjan --bana="0:0,0,1;4:1,0,1.5"`, se `game/Scenes/Filmning.cs`). Spelet är tyst när det tar skärmbilder. `--ljudprov=fil.wav --ljudsekunder=60` spelar in det som hörs, skriver vilka ljud som spelades och avslutar; det går med `--headless` (se `game/Audio/GameAudio.cs`). Utan fönster står musen i hörnet och skjuter kameran från gården: lägg till `--peka=800,400`. `--utan-musik` spelar in utan musiken. En film med ljud: Godot med `--write-movie fil.avi --fixed-fps 30`, och efter `--` gärna `--ljudlista` (varje ljud med bildruta och plats) och `--pekare` (ritar musen). Arbetets ljud följer figurens rörelse, slag för slag (`GameAudio.Strokes.cs`): en ny arbetsrörelse som ska höras behöver en rad där. Det som hörs när det syns (ett slag som tar, en planka som landar) sägs till av vyn med `GameAudio.Hear` (`GameAudio.Vyn.cs`), och det som bara simuleringen vet hör `MatchListener`. `Stridsprov.tscn -- --visa=inbrott` låter grannen ta två hus och `--visa=klockan` spelar snårets sista minut.

Allt som rör sig vänder sig efter vart det går. Folket, soldaterna och djuren har fem vyer (sidan, snett framifrån, framifrån, snett bakifrån och bakifrån) och vrids ett åttondels varv i taget, också i strid; arbetet vid ett hus är ritat från sidan, och då vänder de sig dit. Bara haren, kråkan, svalan och grodan syns alltid från sidan. `res://Scenes/Figurprov.tscn -- --visa=hall` ställer upp alla från alla håll, `--visa=varv:sixten,major --gang=spring` låter några gå ett varv, och `Stridsprov.tscn -- --visa=nya_runt` (eller `nya_ring`, `nya_lodrat`) gör det med förbanden i den riktiga simuleringen. `--folj=traktorn` låter kameran sitta på den första av den enheten, och `--visa=hund_runt` låter vakthunden rusa åt fyra håll. I en match går Sixten och Major runt huset med `--folj=sixten --gor=varv`. `Stridsprov.tscn -- --visa=riktningar_slinga --figurer=t_barare,s_rafsbrigaden` låter vilka figurer som helst gå diagonaler och cirklar, `riktningar_kolonn` går i led och `riktningar_marsch` är en armé som svänger. Hur en figur får vyerna står i `art/people/README.md`.

Det som växer och viker undan provas med `res://Scenes/Stridsprov.tscn -- --visa=vaxt_snaret` (eller `vaxt_ga`, `vaxt_saden`, `vaxt_graset`, `vaxt_ovrigt`), `--matt=5` mäter bilder per sekund. Ritas hallonbuskarna om i `art/terrain/trad.py` ska `python3 art/render.py terrang revor` köras, så att revorna följer med.

De vilda djuren (`game/View/Vilt/`) och spåren i marken (`game/View/Traces.cs`) provas med `res://Scenes/Viltprov.tscn`: `--kontroll=10 --karta=slatten --spola=8` med `--headless` spelar tio minuter, säger om något djur har stått fel och ger en summa som ska bli lika varje gång. `--visa=hare_spring --fore=4 --folj=1.6 --sekunder=11` letar upp en hare som sätter av och filmar den (`--visa=kraka --nar=lyfter --aker`, `radjur`, `svala`, `groda`, `trampat`, `hjulspar`; `--skarmbild=` tar bilder). Det som har hjul (`game/View/Wagon.cs`, och mejeribilen i `Gomt/DairyTruck.cs`) provas med `res://Scenes/Stridsprov.tscn -- --visa=hjul_cyklar` (eller `hjul_traktor`, `hjul_skrinda`, `hjul_piska`, `hjul_backe`, `hjul_vander`, `hjul_lodrat`, `hjul_marsch`): `--jamnhet=16` med `--headless --fixed-fps 30` säger hur jämnt det går och skriver spårens summa, som ska bli lika var kameran än står. Hjulspårens band målas av `art/terrain/hjulspar.py` och mejeribilen av `art/gomt/mejeribil.py`. De räknas en gång per tick ur simuleringen, aldrig ur kameran eller klockan. Hur var och en slåss provas med `--visa=strid_cyklar` (eller `strid_cyklar_lodrat`, `strid_cyklar_forlust`, `strid_traktor`, `strid_skrinda`, `strid_piska`, `strid_katapult`, `strid_rosa`, `strid_suggor`, `strid_hons`, `strid_gass`): `--studs=20` med `--headless --fixed-fps 30` räknar hur ofta de byter håll på stället, och ger spårens och simuleringens summor. Det som växer och ligger i landskapet strös av `game/View/Countryside.cs`, trädslagen väljs av `Woods.cs`, skogen utanför kartan är `ForestWall.cs`, och bilderna ritas av `art/terrain/lovtrad.py`, `art/terrain/natur.py` och `art/vilt/vilt.py`. En ny slump behöver ett eget salt (listan står i `Countryside.cs`), annars flyttar sig det som fanns.

Granska gården utan gränssnitt med `res://Scenes/Vyprov.tscn`: dator mot dator på `grannarna`, `--spola=40 --vyer=14,26,0.5;84,26,1 --skarmbild=gard.png`, `--spola=0 --alla=klara|byggen|tagna` ställer upp alla hus, `--strid=16` spelar vidare tills så många slåss och ställer kameran där (`--vyer=0,0,1`), `--bord=6` likadant tills så många äter vid samma kafferep, `--dygn=06,12,15r,23` tar varje vy vid de klockslagen (r är regn), `--matt=5` mäter bilder per sekund. `--backe=stugan,vedboden` ställer husen där kartan är som brantast, i sidled, framåt och bakåt, med en vy av vart och ett (`--agare=1`, `--visa=klara|byggen|tagna`, `--zoom=1.4`), och `--backe=gard` tio hus i kartans brantaste sluttning (ta `--karta=myrbacken --spola=0`). `--scen=bygge` (eller `bygge:smedjan`) och `--scen=rivning` och `--scen=ras` spelar upp ett bygge, en rivning och ett hus som någon bryter sig igenom, `--sekunder=20 --hastighet=2` säger hur länge och hur fort, `--stigmatt` hur många som går på den målade stigen. För bygget finns `--agare=1` (Storgården), `--hantlangare=6`, `--virke=framme|bars|slut` (bärs i omgångar, eller tar slut halvvägs), `--titta=stugan`, `--lutar=sidled|framat|bakat` (i en backe, också för rivning och ras), `--steg=12` med `--skarmbild=` (så många bilder medan det går; kör Godot med `--fixed-fps 10` och `--vanta=3`) och `--hoppa=60` (sekunder som går innan scenen visas). `--hammare` räknar hur ofta någon står i vägen för den som hamrar, gräver eller sågar, också i en vanlig match och med `--headless`: det ska vara så gott som noll. En film: `$GODOT --path game --resolution 1280x720 --write-movie fil.avi --fixed-fps 30 res://Scenes/Vyprov.tscn -- --scen=bygge --spola=0 --vyer=0,0,1.7 --sekunder=36`, och sedan ffmpeg ur Python-paketet `imageio_ffmpeg`.

För att provspela klick för klick medan spelet är igång: `python tools/spela.py start --uppdrag=midsommar`, sedan `python tools/spela.py "42,387;@7,13;t30" bild.png` så många gånger man vill, och `slut`. Stegen står i `game/Scenes/Regi.cs` (`@x,y` är en ruta på kartan, `t30` låter 30 sekunder gå, `skriv:Aron` skriver i ett fält). Kräver `$GODOT`. Spelet får en egen användarmapp, så riktiga sparfiler rörs inte.

I spelet: vänsterklick väljer och bygger, och ett drag väljer alla grupper i rutan (skift lägger till). Högerklick ger de valda grupperna order: gå dit, anfall gruppen eller ta huset; dra för att välja åt vilket håll de ska stå. Ett klick på en person visar vem det är, och en knapp låter kameran följa med. Ett klick på Sixten eller Major, eller på porträttet, väljer honom, och då skickar högerklick honom till rutan eller huset. Utan något valt avbryter högerklick. Escape avbryter och öppnar menyn när inget är valt. Pilar, WASD, musen mot kanten eller mittenknappen flyttar kartan, hjulet zoomar mot pekaren, H visar gården. Q är stigen, F1–F4 flikarna. B slår upp Gårdsboken, på sidan om det man pekar på; skift och klick på ett hus i byggfliken gör samma sak. Kofoten i byggfliken river: dra över stigar och murar, eller klicka på ett hus och svara i panelen. Mellanslag pausar, 1 och 2 väljer hastighet, F5 sparar och F9 laddar snabbsparet i `user://spara/`. Mot andra: Enter skriver, E pekar på kartan, och mellanslag pausar för alla. Repriserna ligger i `user://repriser/`; där är 3 och 4 fyra och åtta gånger så fort. Den som lämnar en match fortsätter den med Fortsätt i huvudmenyn. Inställningarna ligger i `user://installningar.cfg` och volymen i `user://ljud.cfg`.

Handbokens innehåll ligger i `sim/Handbook` och delas av häftet (`tools/handbok.py`, sidorna i `art/handbok/hafte.py`) och Gårdsboken (`game/Ui/BookPage.cs`). Texterna står i `data/handboken.json`, där tal ur spelet skrivs som vägen till dem, aldrig för hand (`sim/Handbook/README.md`). Ändras speldatan: kör `python tools/handbok.py` och checka in. Ett nytt hus, en ny vara eller en ny enhet behöver en text där. `--klicka="v5;bokprov;slut"` med `--bok=stugan` bläddrar igenom alla Gårdsbokens sidor och säger vilka som är för breda (går med `--headless`; prova också `--storlek=115`).

Marken har höjd, men vyn räknar på marken som om kartan vore platt: en nods `Position`, `WorldView.TileCenter` och musens punkt är alla på marken. `game/View/Lay.cs` är det enda stället där en punkt på marken blir en punkt i bild (`Lay.Point`) och tillbaka (`Lay.Ground`); läs kommentaren där innan du ritar något nytt på kartan. Ljusets riktning och färg sätts i `game/View/Sun.cs`. Tuschstrecken som ger en backe form ritas av `game/View/SlopeMarks.cs` och berget av `berg()` i `art/terrain/mark.py`.

Marken i bild är alltid den som låg där från början (`GameMap.NaturalHeightAt`), också under ett hus: jämningen i simuleringen syns som att grunden läggs. Bara huset är vågrätt. `game/View/HouseStand.cs` räknar ut nivån för vart och ett av tomtens hus och ritar stenfoten under det (`art/terrain/husfot.py`): huset står på den högsta punkten under sig, och ett öppet skjul (`oppen` i `husmatt.json`) med öppningen i marknivå. Allt annat på tomten står på marken just där det står. Därför är ett hus bild delad i bitar, hus, saker och mark (`art/kit/bitar.py`, avsnittet Bitarna i `art/STIL.md`), och måtten står i `husmatt.json`. Läs aldrig ett hus png som en hel bild: `husmatt.hel(namn)` i Python och `HouseArt` i spelet sätter ihop den. Det som ska sitta på huset frågar `HouseStand.Seen`, det som står på marken frågar `Lay`. En nod som lyfter sig själv är `Lay.ILiftsItself`.

Dygnets ljus följer spelets klocka (`game/View/Daylight.cs`, en rad per klockslag) och vädret matchens frö (`Weather.cs`); båda är bara vy. Bakgrundsljudet följer samma klocka och väder: vilka slingor som hörs när står i `game/Audio/GameAudio.Dygnet.cs`. Talen går till skuggarna som globala uniformer genom `game/Shaders/dygn.gdshaderinc`: marken, växterna, husen och folket får var sin ton, och en ny skuggare för något på kartan ska använda den som hör till. Det som ritas utan egen skuggare tonas av en `CanvasModulate`. En markering eller skylt på kartan ska ha `Daylight.Untouched`, så att den ser likadan ut hela dygnet. Slagskuggor, moln, dis och lampsken ritas en gång per bildruta på en karta av marken (`LightMap.cs`, `Shadows.cs`), som markens skuggare målar av. `python3 tools/lasbarhet.py` mäter om folket syns lika bra i varje ljus: kör det när en ton ändras.

Vinden är en enda för hela gården (`game/View/Wind.cs`) och följer matchens frö och klocka som vädret: ett håll och en styrka som ändras långsamt, och byar som driver över kartan. Allt som ska röra sig i den frågar den, och ingen har en egen. I C#: `Wind.At(p)` är hur mycket det blåser i en punkt på marken (0 till drygt 1), `Wind.Push(p)` detsamma åt höger (plus) eller vänster (minus) i bild, `Wind.Side` bara hållet, `Wind.Strength` styrkan över hela kartan (ljudet följer den) och `Wind.Time` klockan för det som fladdrar. I en skuggare: `#include "vind.gdshaderinc"`, och sedan `vind(plats)`, `gung(plats, takt)` för det som svajar, `stra(plats, takt)` för strån som böjer sig i vågor över ett fält och `vind_nu.xy` för hållet, där `plats` är en punkt på kartan (`MODEL_MATRIX`). Gånga aldrig `vind_tid` med vindens styrka: klockan har gått länge, så varje by blir ett ryck. Byarna räknas likadant i C# och i skuggaren, så ändras den ena ska den andra ändras. Det spelaren läser (folk, hus, markeringar) rör sig aldrig i vinden. Röken är `game/View/Smoke.cs`: skorstenarna och det som ryker för sig (`Smoke.Loose`).

Gränssnittet ligger i `game/Ui/`; vad varje fil gör står överst i `Hud.cs`. Typsnitt, färger och ramar sätts bara i `Style.cs` (typsnitten och licenserna i `game/Ui/typsnitt/`): annan kod säger vilket slag av text det är. Folkets namn står i `data/namn.json` och raderna om grannens hus i `data/grannens_hus.json`. Berättarens texter står i `data/berattaren.json`, tidningens i `data/tidningen.json`, kampanjens bildtexter i uppdragens filer och dagbokens i `data/dagboken.json` (Sixtens och Majors röster var för sig). Det som hände under matchen samlas av `MatchMemory` (`IMatch.Memory`) och skrivs av `DiaryWriter`; båda klarar sig utan Godot och provas i `sim.tests/Diary`. Det mäts i enheter där fönstret är 720 högt, och ikonerna räknas om till skärmens punkter av `Icons`.

Kartfilernas format (mjuka former, symmetri, höjder, namn) står i `sim/Map/README.md`. En ny skirmishkarta läggs till i listan i `sim.tests/Map/SkirmishMapTests.cs`, som kontrollerar att den är rättvis och att datorn klarar den.

Efter `art/render.py`: nya 2×-bilder ska ha `mipmaps/generate=true` i sin `.import`-fil. Kör `python tools/bildformat.py` när en ny bild har importerats: husen, marken och de stora menybilderna packas med hög kvalitet i stället för förlustfritt (`--kontrollera` säger om något är fel, och exporten varnar).

Det som ritas i hundratal (streck, prickar, tecken) läggs i ett svep med `game/Ui/InkBatch.cs`. Motorn kraschar när en bildruta ritar precis så många ting som bufferten rymmer (`item_buffer_size` i `game/project.godot`, 32 768); spelet ligger på ungefär en femtedel, och `tools/matspelet.py` säger till om det blir för många. En resurs som kan läsas in igen får aldrig `Dispose()` (Godot ger tillbaka samma döda objekt), och tvinga aldrig fram en skräpsamling medan bilder läses. Läs aldrig en resurs med `GD.Load` på egen hand: `Pictures.Keep` läser den och behåller den, och de stora bilderna, som ska släppas igen, går genom `HousePictures.For`. Annars kan skräpsamlaren ta omslaget medan samma fil läses på nytt ("Handle is not initialized"). `LoadingTests` vaktar det, och `--skrap=40` provar det. Husens bilder släpps av `game/View/HousePictures.cs`; spara dem inte i ett fält.

Bara det av .NET som spelets kod når följer med i det färdiga spelet (`game/Ramverket.targets`, räknas ut vid varje export). Hämtas något ur ramverket bara med ett namn i en text, så att ingen referens syns, måste det stå där.

## Determinismregler för sim/

Kärnan är `GameState.Tick(kommandon)`. Samma tillstånd och samma kommandon ger exakt samma nya tillstånd, på alla datorer. Reglerna kontrolleras av `sim.tests`:

1. Inga flyttal (`float`, `double`, `decimal`) i `sim/`. Positioner är rutor och steg i heltal, hastigheter och procent är heltal.
2. En enda slumpgenerator, `Rng` (xorshift64), som ingår i tillståndet och seedas vid matchstart. `System.Random` är förbjuden.
3. Ingen iteration över `Dictionary` eller `HashSet` där ordningen påverkar resultatet. Använd listor och arrayer med fasta id-nummer.
4. Ingen klocka, ingen `DateTime`, `Stopwatch`, `Environment.TickCount`, inga trådar eller `Task`. Tiden är tickräknaren.
5. Ingen referens till Godot.
6. Händelserna till vyn och ljudet (`GameState.Events`) är inte tillstånd: simuleringen läser dem aldrig. Vyn läser dem i stället för att gissa.
7. `Hash()` täcker hela tillståndet. Lägger du till ett fält i tillståndet ska det in i `Hash()`. Det som bara är arbetsminne står i `HashCoverageTests.NotState` med skälet, och räknas det om i varje tick ska det också stå i `ScratchTests`, som fyller det med skräp mellan tickarna. Speldatan har samma regel: det som styr spelet ska in i `GameData.Fingerprint` (`FingerprintCoverageTests`).

Tick: 10 per sekund. Ordning inom ett tick: tillämpa kommandon, flytta personer, produktion, leveranser, humör, strid, hallonsnåret, datorspelare, uppdraget, öka tickräknaren.

## Konventioner

- Namn i koden på engelska (`GameState`, `Building`). Kommentarer, docs och commit-meddelanden på svenska.
- Speldata-id är svenska utan å, ä, ö: `mjol`, `agg`, `stickad_mossa`, `koket`.
- Allt som står i tabellerna i Produktionskedjor ligger i JSON under `data/`, inte i kod. Generell kod, inte en klass per byggnad.
- Hallonsnåret som ett andra sätt att vinna (`VictoryRule`, `sim/Military/GameState.Thicket.cs`, siffrorna i `data/snaret.json`, platsen i `thicket` i kartans fil) gäller bara vanliga matcher. Uppdragen har sina egna mål. Husen som står från början står i `data/start.json` och `data/snabbstart.json`.
- Tester före funktion. En session börjar med testet för det som ska byggas.
- Små commits, en per avslutad uppgift i faslistan.
- Versionen står bara i `config/version` i `game/project.godot`. Det som en spelare märker får en rad i `CHANGELOG.md`, under den översta rubriken.
- Grafik: SVG som skrivs (eller genereras) av kod under `art/`, renderas till PNG med `art/render.py`. Ingen handritad grafik i binärformat utan SVG-källa.
