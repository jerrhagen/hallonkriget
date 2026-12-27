# Hallonkriget

Sommaren 1958 står ett hallonsnår exakt på tomtgränsen mellan Torpet och Storgården. Det blir krig.

Ett realtidsstrategispel i Knights and Merchants anda, på en småländsk bondgård i bilderboksstil. Man lägger stigar, bygger uthus, utbildar folk i Lillstugan och ser bärarna bära varje vara dit den ska. När gården går runt mobiliserar man: räfsbrigader, gäss, höns med syfingerborgar. Ingen skadas. Den som blir för sur går hem och lägger sig.

![Torpet efter en dryg timme](docs/stilprov/puts-torpet.jpg)

## Vad som finns

- **Två läger.** Torpet, där småfolket gör arbetet, börjar med höns och ett rosteri, gör sitt eget kaffe och bygger en vedkatapult. Storgården, med drängar och pigor, börjar med en ko och mjölkpallen, får kaffe av mejeribilen utom på söndagar, och har fläskkavalleri och traktor.
- **36 hus och 42 varor**, med kedjor från säd till pannkakor och från skrot till högaffel. Allt står i `docs/produktionskedjor.md` och ligger som data i `data/`.
- **Kampanjen Grannfejden 1958:** tio uppdrag som Torpet, från midsommar till skördefest, valda från ett kartbord.
- **Match mot datorn** i tre svårighetsgrader på fem kartor, en av dem för fyra gårdar. Från en stuga och sexton brädor tar den ungefär en timme. Med **snabbstart** har alla en gård som redan går runt, och då tar den en dryg halvtimme.
- **Två sätt att vinna.** Ta alla grannens förråd, eller koka tio burkar sylt och håll hallonsnåret mellan gårdarna i tio minuter. Håller grannen det går klockan bakåt. Valet **Bara bodarna** i Nytt spel och i lobbyn stänger av det andra sättet.
- **Grusvägar.** Stigar är gratis. Den som har sten över kan grusa huvudgatan, så går alla fortare och färre står i kö.
- **Flera spelare** över nätet med låstegsmodellen: alla kör samma simulering och skickar bara sina kommandon.
- **En handbok**, [som pdf](docs/handbok/hallonkriget-handbok.pdf): husen, kedjorna, armén och de första tio minuterna. Samma innehåll finns i spelet som Gårdsboken. Tryck B.
- **Ritat av kod.** All grafik är SVG som genereras av Python under `art/`, och ljudet syntetiseras på samma sätt.

## Spela

Sidan om spelet, med filerna att hämta: [jerrhagen.github.io/hallonkriget](https://jerrhagen.github.io/hallonkriget/).

Färdiga program för Windows, Mac och Linux finns under [Releases](https://github.com/jerrhagen/hallonkriget/releases/latest) när en version är utgiven. Hur man kommer igång och hur man spelar tillsammans står i [docs/installera.md](docs/installera.md), och vad som är nytt i [CHANGELOG.md](CHANGELOG.md).

Från källkoden behövs:

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Godot 4.4.1 .NET](https://godotengine.org/download/archive/4.4.1-stable/) (välj .NET-versionen)

Öppna `game/project.godot` i Godot och tryck på spela. Spelet börjar i huvudmenyn.

I spelet: vänsterklick väljer och bygger, högerklick eller Escape avbryter och ger order till en vald grupp, mellanslag pausar, 1 och 2 väljer hastighet, B slår upp Gårdsboken. Håll musen över en ikon eller ett hus för att se vad det är.

## Bygga och prova

```
dotnet test -c Release                                   # alla tester
dotnet run --project sim.cli -c Release -- dator 200 normal --minuter=120   # dator mot dator, vinstandel per läger
dotnet run --project sim.cli -c Release -- uppdrag       # kampanjens uppdrag med sina spelplaner
python art/render.py                                     # SVG till PNG (pip install resvg-py pillow)
python tools/spela.py                                    # spelar spelet steg för steg och tar bilder
```

Fler kommandon och spelets argument står i [CLAUDE.md](CLAUDE.md).

## Så är det byggt

```
data/        speldata i JSON: varor, hus, enheter, kartor, kampanj, rådgivarens repliker
sim/         simuleringskärnan, rent C# utan Godot, deterministisk
net/         låstegslogiken för flera spelare, rent C#
sim.tests/   net.tests/   tester
sim.cli/     kör matcher och uppdrag utan grafik
game/        Godot-projektet: vyn, gränssnittet, ljudet, nätet
art/         källorna till grafiken och ljudet
docs/        designdokument, beslut, steglista, speltest
webb/        sidan om spelet
```

Kärnan är en funktion, `GameState.Tick(kommandon)`. Samma tillstånd och samma kommandon ger samma nya tillstånd på alla datorer. Gränssnittet ändrar aldrig spelet direkt: ett klick blir ett kommando. Det gör multiplayer, repriser, sparfiler och automatiska tester till samma sak.

## Dokument

- [Designdokument](docs/designdokument.md): den ursprungliga specen
- [Beslut](docs/beslut.md): allt som har ändrats sedan dess, nyast överst. Där dokumenten säger olika gäller besluten
- [Produktionskedjor](docs/produktionskedjor.md): varor, hus och recept som de är i datan
- [Implementationsplan](docs/implementationsplan.md): steglistan
- [Speltest](docs/speltest.md): vad som hittades när spelet spelades genom gränssnittet
- [Utgåvor](docs/utgavor.md): versionen, och hur en ny version når den som spelar
- [CLAUDE.md](CLAUDE.md): reglerna för hur koden skrivs

## Det som inte är prövat

Spelet är byggt och provat med tester, spelplaner som körs av kod och ett speltest genom gränssnittet. Det här har ingen kunnat pröva:

- Ljudet. Det är mätt och granskat som spektrogram, men ingen har lyssnat på det.
- Flera spelare över ett riktigt nätverk. Det är provat mellan flera program på samma dator.
- Om det är roligt. Det avgör den som spelar.
