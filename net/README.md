# net

Multiplayer i låsteg, rent C# utan Godot. Alla kör samma simulering och skickar bara sina kommandon. Specen står i `docs/implementationsplan.md` (Multiplayer: låstegsmodellen). Vägen från spelet, ENet och provet med riktiga processer finns i `game/Net/README.md`.

| Fil | Vad |
|---|---|
| `Lockstep.cs` | En spelares simulering: allas listor per steg, när nästa tick får köras, vem som saknas, kontrollsummorna. Vet inget om nätet |
| `NetSession.cs` | Klockan, faserna (lobby, spelar, isär, slut) och det gemensamma. Allt sker i `Update(nowMs)` |
| `HostSession.cs` | Värden: lobbyn, skickar vidare, återanslutning, när datorn tar över |
| `ClientSession.cs` | Gästen: handskakning, återansluter i 30 sekunder, och hittar eller blir en ny värd när den gamla är borta |
| `Messages.cs` | Meddelandena och deras byte |
| `ITransport.cs`, `MemoryNetwork.cs` | Det sessionen behöver av nätet, och ett nät i minnet för testerna |
| `RandomPlayer.cs` | En spelare som klickar på måfå, för proven |

## Reglerna

- Ett steg är 2 tick. Det som ges medan steg N pågår körs i steg N+2. När steg N är kört skickas spelarens lista för N+2, även tom. Den har då 300 ms på sig att komma fram.
- Ett steg körs när alla människors listor finns. Annars står allt still, och `WaitingFor` säger vem som saknas.
- Den första listan för en spelare och ett steg gäller. Ordningen meddelanden kommer i spelar ingen roll.
- Ingen lista tas emot för ett steg efter `Lockstep.LastStep` (två dygn i ett sträck), varken av värden eller av en gäst. Ett stegnummer som inte kan stämma får alltså aldrig listan över steg att växa dit.
- Var 10:e tick skickar alla sin kontrollsumma. Skiljer den sig stannar alla (`Phase == Desynced`), och `DesyncTick` är första ticket som skiljer sig.
- Värden väntar 30 sekunder på den som saknas, vare sig förbindelsen är bruten eller bara tyst. Sedan lägger den kommandot `ComputerTakeover` i spelarens namn i det första steget där hens lista saknas. Ingen kan ha kört det steget, så alla kör det på samma tick. Den som lämnar med flit tas över genast.
- Den som återansluter visar sitt nummer från starten, eller sitt namn om spelet har startats om, och får alla listor den saknar. Den räknar ikapp så fort den hinner.

## När värden försvinner

Värden har ingen makt över spelet, så vem som helst kan ta över anslutningarna (`SuccessionTests`):

1. Värden skickar `Heirs` till alla: spelarnas adresser, som värden ser dem.
2. Säger värden `Goodbye(HostLeft)`, eller är den tyst i 30 sekunder, går var och en igenom spelarna i nummerordning. Den provar att ansluta till var och en, och blir själv värd när turen kommer till den (`BecameHost`, med en ny `HostSession` på samma `Lockstep`).
3. Den nya värden väntar in de andra i högst 30 sekunder. Var och en får `StartMatch` med den nya värdens nummer och svarar med `History`: alla listor den har, från alla. Den gamla värden kan ha hunnit skicka en lista till en av dem, som redan har kört steget, och då måste alla köra det.
4. Först när alla är samlade tar datorn över gårdarna för den gamla värden och för dem som inte kom. Den som kommer senare får `TakenOver`.

När ingen når någon annan blir var och en värd för sig själv och spelar vidare mot datorn. Har någon redan vunnit, eller lyssnar ingen på `BecameHost`, är matchen slut som förut.

## Meddelandena

Första byten är slaget. `Hello` har protokollversion (`NetCodec.ProtocolVersion`), spelets version (`GameVersion.Current`), regelversion (`Replay.RulesVersion`) och speldatans kontrollsumma, och värden svarar `Goodbye` med orsaken om något inte är lika. Är det versionen skickar värden först sin egen i `HostVersion`, så att gästen får veta vem som ska uppdatera, och värden kan läsa gästens i `HostSession.RefusedVersion`. `LobbyUpdate` har också hur matchen börjar (vanlig start eller snabbstart, `HostSession.SetStart`) och hur den går att vinna (`SetVictory`). Höj `ProtocolVersion` när ett meddelande eller en regel ovan ändras. `Hello` ska alltid börja med "HKNET", protokollversionen och spelets version, och `HostVersion` och `Goodbye` ska aldrig ändras (`WhatEveryVersionCanReadNeverChanges`).

Ett tomt steg är 4–6 byte, och ett kommando 5–10.
