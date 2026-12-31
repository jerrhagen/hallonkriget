# net

Multiplayer i låsteg, rent C# utan Godot. Alla kör samma simulering och skickar bara sina kommandon. Specen står i `docs/implementationsplan.md` (Multiplayer: låstegsmodellen). Vägen från spelet, ENet och provet med riktiga processer finns i `game/Net/README.md`.

| Fil | Vad |
|---|---|
| `Lockstep.cs` | En spelares simulering: allas listor per steg, när nästa tick får köras, vem som saknas, kontrollsummorna. Vet inget om nätet |
| `NetSession.cs` | Klockan, faserna (lobby, spelar, isär, slut) och det gemensamma: takten, prat, pekningar och önskemål. Allt sker i `Update(nowMs)` |
| `HostSession.cs` | Värden: lobbyn, skickar vidare, den som kommer tillbaka, när datorn tar över, och lobbyn igen efter matchen |
| `HostSession.Pace.cs` | Försprånget, pausen, tålamodet och det alla får veta om varandra (`Status`) |
| `ClientSession.cs` | Gästen: handskakning, ansluter igen, och hittar eller blir en ny värd när den gamla är borta |
| `Messages.cs` | Meddelandena och deras byte |
| `Invite.cs` | Inbjudan: adresser och port som en kort rad, och vad för slags adress något är |
| `ITransport.cs`, `MemoryNetwork.cs` | Det sessionen behöver av nätet, och ett nät i minnet för testerna: fördröjning, jitter, oordning, förluster och avbrott |
| `RandomPlayer.cs` | En spelare som klickar på måfå, för proven |

## Platser och gårdar

En **plats** är en människa vid bordet (eller en datorspelare), och en **gård** är en spelare i simuleringen. Flera kan dela en gård, och simuleringen vet inget om det. I `net/` är ett spelarnummer alltid en plats: i meddelandena, `Names`, `Status.Players`, `WaitingFor`, `HostSeat` och `You`. Bara `Lockstep.LocalPlayer` och det som går till `GameState` är gårdar, och `Lockstep.FarmOf(plats)` går emellan. Plats i har gård i, och de som delar kommer efter dem.

- Lobbyn: `Sit("Aron")` sätter en på Arons gård och `Sit("")` ger en egen. `LobbySlot.Shares` säger vems gård platsen delar. Den som delar har samma läger, lag och färg, och trycker själv på Klar. Går den som hade gården är den nästas. Är alla gårdar tagna och ingen karta har fler (`HostSession.RoomFor`) får den som kommer dela med värden. Byttes kartan för att ge plats åt en gård till, och den gården sedan delas, är det den valda kartan igen. Lobbyn är full vid `Lockstep.MaxSeats` (8), datorspelarna inräknade.
- Låsteget: var och en har sin egen lista. När ett steg körs får simuleringen platsernas order i nummerordning, i gårdens namn. Säger två olika sak om samma hus gäller därför den högre platsen, hos alla.
- `ComputerTakeover` och `HumanReturns` gäller platsen. Simuleringen får dem bara när den sista på gården går eller den första kommer tillbaka.
- `Picked` är vad någon har valt på kartan, och går bara till dem på samma gård. `MateOrdered` säger när en order från någon av dem har utförts. Ingetdera är tillstånd.
- Reprisen har gårdar. Namnen på dem som delade en står i samma `Names`, med `Replay.NameBreak` emellan.

## Reglerna

- Ett steg är ett tick. Ett klick körs när **försprånget** har gått, hos alla samtidigt (`Status.LeadMs`, 30–1000 ms, ett för hela matchen). Värden mäter hur sent listorna brukar komma och håller det så kort som de tål. Det växer genast när någon får det sämre, och krymper långsamt när det har varit lugnt i 8 sekunder.
- När ett tick är kört skickas spelarens lista för det tick som ligger ett försprång bort, även tom. Den skickas en gång på den pålitliga kanalen, och de sex senaste om igen var 50:e ms på den opålitliga (`Recent`). Därför stannar ingen av att ett paket försvinner.
- Ett steg körs när alla människors listor finns. Annars står allt still, och `WaitingFor` säger vem som saknas.
- Den första listan för en spelare och ett steg gäller. Ordningen meddelanden kommer i spelar ingen roll.
- Ingen lista tas emot för ett steg efter `Lockstep.LastStep` (två dygn i ett sträck), varken av värden eller av en gäst. Ett stegnummer som inte kan stämma får alltså aldrig listan över steg att växa dit.
- Var 10:e tick skickar alla sin kontrollsumma. Skiljer den sig stannar alla (`Phase == Desynced`), och `DesyncTick` är första ticket som skiljer sig.
- Värden väntar 30 sekunder på den som saknas, och en minut på den som är tillbaka och räknar ikapp. Vem som helst kan be om en minut till (`Wish.WaitLonger`) eller att datorn tar över genast (`Wish.LetComputer`). Sedan lägger värden kommandot `ComputerTakeover` i spelarens namn i det första steget där hens lista saknas. Sitter någon annan kvar på gården får simuleringen inte veta det, och gården går vidare som förut. Är alla på gården borta tas de över på en gång, när den som försvann sist har fått sin tid: annars väntade matchen en gång till på den vars listor råkade räcka några steg längre. Ingen kan ha kört det steget, så alla kör det på samma tick. Den som lämnar med flit tas över genast.
- Den som ansluter igen visar sitt nummer från starten, eller sitt namn om spelet har startats om, och får alla listor den saknar. Den räknar ikapp så fort den hinner.
- Har datorn redan tagit över får hen börja om från början: hela matchen räknas ikapp, medan de andra spelar vidare, och sedan ger `HumanReturns` tillbaka gården på samma tick hos alla. Bara värden får skicka det.
- Pausen är ett tick där värden slutar ge listor, så alla stannar på samma ställe. Vem som helst kan pausa och sätta igång (`Wish.Pause`, `Wish.Resume`); då räknas tre sekunder ner.
- Prat och pekningar (`Say`, `Mark`) går vid sidan av stegen och är inte tillstånd. Värden skickar det som är till laget bara till laget.

## När värden försvinner

Värden har ingen makt över spelet, så vem som helst kan ta över anslutningarna (`SuccessionTests`):

1. Värden skickar `Heirs` till alla: spelarnas adresser, som värden ser dem, och den yttre adressen för den som sitter i värdens hem.
2. Säger värden `Goodbye(HostLeft)`, eller är den tyst i 30 sekunder, går var och en igenom spelarna i nummerordning. Den provar att ansluta till var och en, och blir själv värd när turen kommer till den (en ny `HostSession` på samma `Lockstep`, `MovedTo`).
3. Den nya värden väntar in de andra i högst 30 sekunder. Var och en får `StartMatch` med den nya värdens nummer och svarar med `History`: alla listor den har, från alla. Den gamla värden kan ha hunnit skicka en lista till en av dem, som redan har kört steget, och då måste alla köra det. Det gäller också en överlämning till datorn. Därför väntar den nya värden med det som någon säger om sin egen plats, tills någon annan har sagt detsamma eller alla är framme (`_held`): den som vaknar till just då kan ha listor för ett steg där datorn redan har gården.
4. Först när alla är samlade släpps de listorna, också de från någon som har hunnit lämna under tiden, och sedan tar datorn över gårdarna för den gamla värden och för dem som inte kom. Den som kommer senare får sin gård åter.
5. Under tiden säger alla samma sak. `WaitingFor` är de vars listor saknas i det steg man själv står på, och det skiljer sig mellan spelen. Det som ska visas är `Awaited`: de som den nya värden väntar på.

Når ingen någon annan spelar datorn inte de andras gårdar utan att någon har sagt ja: `HostSession.Alone` är sann, och matchen står still tills spelaren svarar (`Wish.LetComputer`) eller en av de andra hör av sig. Annars skulle en kväll med dåligt nät ge fyra olika fortsättningar.

## Meddelandena

Första byten är slaget. `Hello` har protokollversion (`NetCodec.ProtocolVersion`), spelets version (`GameVersion.Current`), regelversion (`Replay.RulesVersion`) och speldatans kontrollsumma, och värden svarar `Goodbye` med orsaken om något inte är lika. Är det versionen skickar värden först sin egen i `HostVersion`, så att gästen får veta vem som ska uppdatera, och värden kan läsa gästens i `HostSession.RefusedVersion`. `LobbyUpdate` har lägen, lag, färger, hur matchen börjar och hur den går att vinna, vad man ser och om det finns platser att slåss om. Höj `ProtocolVersion` när ett meddelande eller en regel ovan ändras. `Hello` ska alltid börja med "HKNET", protokollversionen och spelets version, och `HostVersion` och `Goodbye` ska aldrig ändras (`WhatEveryVersionCanReadNeverChanges`).

Ett tomt steg är 4–6 byte, och ett kommando 5–10.

## Proven

`EveningTests` är kvällen med fyra kompisar: 100–300 ms åt vart håll i oordning med förluster, en hackig dator, tio sekunders avbrott, den som stänger spelet, värden som försvinner, två som ansluter samtidigt och en lång match. `ChaosTests` blandar allt på måfå, efter frö: fröna som har hittat fel ligger kvar som fasta fall. `HALLON_LANGKORNING=250` ger 3000 matcher i stället för 12, och två timmars match i stället för tio minuter.
