# Replay

Reprisfiler, som också är sparfiler. En `Replay` har matchens uppsättning (frö, kartan, spelarna, vanlig start eller snabbstart, och om snåret räknas), alla kommandon och en kontrollsumma var 100:e tick. Att ladda ett sparat spel är att spela upp kommandona till sista ticket med `Play`, som kastar `ReplayMismatchException` med första avvikande tick om något inte stämmer.

`Read` litar inte på filen: kartan ska vara 1–128 rutor, platserna ligga på den, kommandona och kontrollsummorna stå i ordning och slutet följa av dem. Annars `InvalidDataException`. En trasig fil kan alltså inte begära en jättekarta eller en match på miljarder tick när den laddas.

Spela in: `Record(tick, kommandon)` före `GameState.Tick`, `AfterTick(state)` efter. Skriv med `Write`/`ToBytes`, läs med `Read`/`FromBytes`.

`ReplayComparison` jämför två repriser av samma match och hittar första tick där de skiljer sig: `dotnet run --project sim.cli -- jamfor a.hkr b.hkr`. En repris från multiplayer har en kontrollsumma var 10:e tick (`Interval`).

Filen börjar med `HKREPRIS`, filformatet, regelversionen och spelets version. De fyra läses alltid likadant (`ReadHeader`), så att spelet kan säga vilken version en fil hör till fast det inte kan öppna den. Spelets version (`GameVersion.Current`, ur `config/version` i `game/project.godot`) avgör ingenting i sig: en fil från en annan version går att öppna om reglerna och speldatan är desamma.

`RulesVersion` höjs med flit när simuleringen ändras så att gamla repriser spelas annorlunda. Reprisregressionen i `sim.tests` kräver att sparade repriser i `sim.tests/Replays/` med samma version och samma speldata stämmer. Spela in en ny med `dotnet run --project sim.cli -- brodgarden 10 --spela-in=sim.tests/Replays/brodgarden.hkr`.
