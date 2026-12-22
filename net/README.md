# net

Multiplayer i låsteg, rent C# utan Godot. Alla kör samma simulering och skickar bara sina kommandon. Specen står i `docs/implementationsplan.md` (Multiplayer: låstegsmodellen). Vägen från spelet, ENet och provet med riktiga processer finns i `game/Net/README.md`.

| Fil | Vad |
|---|---|
| `Lockstep.cs` | En spelares simulering: allas listor per steg, när nästa tick får köras, vem som saknas, kontrollsummorna. Vet inget om nätet |
| `NetSession.cs` | Klockan, faserna (lobby, spelar, isär, slut) och det gemensamma. Allt sker i `Update(nowMs)` |
| `HostSession.cs` | Värden: lobbyn, skickar vidare, återanslutning, när datorn tar över |
| `ClientSession.cs` | Gästen: handskakning, återansluter i 30 sekunder |
| `Messages.cs` | Meddelandena och deras byte |
| `ITransport.cs`, `MemoryNetwork.cs` | Det sessionen behöver av nätet, och ett nät i minnet för testerna |
| `RandomPlayer.cs` | En spelare som klickar på måfå, för proven |

## Reglerna

- Ett steg är 2 tick. Det som ges medan steg N pågår körs i steg N+2. När steg N är kört skickas spelarens lista för N+2, även tom. Den har då 300 ms på sig att komma fram.
- Ett steg körs när alla människors listor finns. Annars står allt still, och `WaitingFor` säger vem som saknas.
- Den första listan för en spelare och ett steg gäller. Ordningen meddelanden kommer i spelar ingen roll.
- Var 10:e tick skickar alla sin kontrollsumma. Skiljer den sig stannar alla (`Phase == Desynced`), och `DesyncTick` är första ticket som skiljer sig.
- Värden väntar 30 sekunder på den som saknas, vare sig förbindelsen är bruten eller bara tyst. Sedan lägger den kommandot `ComputerTakeover` i spelarens namn i det första steget där hens lista saknas. Ingen kan ha kört det steget, så alla kör det på samma tick. Den som lämnar med flit tas över genast.
- Den som återansluter visar sitt nummer från starten, eller sitt namn om spelet har startats om, och får alla listor den saknar. Den räknar ikapp så fort den hinner.
- Försvinner värden är matchen slut för alla. Reprisen finns kvar.

## Meddelandena

Första byten är slaget. `Hello` har protokollversion (`NetCodec.ProtocolVersion`), regelversion (`Replay.RulesVersion`) och speldatans kontrollsumma, och värden svarar `Goodbye` med orsaken om något inte är lika. Höj `ProtocolVersion` när ett meddelande eller en regel ovan ändras. `Hello` ska alltid börja med "HKNET" och versionen, och `Goodbye` ska aldrig ändras.

Ett tomt steg är 4–6 byte, och ett kommando 5–10.
