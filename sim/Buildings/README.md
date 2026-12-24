# Buildings

Byggnader på kartan: byggplats, byggande, in- och utlager och recept. Se docs/produktionskedjor.md (Alla byggnader).

- `Building`: en byggnad. Dörren är rutan mitt under huset. En byggplats tar emot material (`MaterialNeeded`, `DeliverMaterial`) och byggarbete (`AddWork`, ett tick åt gången); hantlangarna kan bara bygga så långt materialet räcker. En färdig byggnad har inlager och utlager med högst 5 av varje vara (`InputSpace`, `PutInput`, `OutputCount`, `TakeOutput`). Förråd har ett gemensamt lager för allt.
- Produktion: när arbetaren är på plats (`HasWorker`), inlagret räcker och utlagret har plats startar en omgång. Byggnader med flera recept turas om, om spelaren inte valt ett (`SelectRecipe`) eller datan valt ett från början (`default_recipe`). De turas bara om mellan recepten som gården har nytta av i det lägret och det uppdraget (`TakesTurn`, uträknat i `GameState.Turns.cs`), och det som behövs går först (`NeedFor`). Samlare behöver sin terräng inom radien från dörren, och ett recept kan ha en egen (bärplockaren: hallon eller kårt). Mjölkpallen (`morning_trades`) byter klockan åtta varje morgon utom på söndagen allt som står där på en gång, högst tio.
- Nog av utrustningen (`GameState.Enough.cs`): `gear_enough` i `units.json` säger hur många av varje sak som får ligga färdiga på gården, i alla hus och hos bärarna. Sedan gör husen inga fler (`HasEnough`) och begär inte heller det som ska i dem (`GearRoom`). Det en ensam rekryt bär får vara ett till för varje rekryt som väntar. Det ett uppdrags mål räknar har ingen gräns.
- Det som tar slut: en ruta sten ger 6, en ruta skog 4 träd, en skrothög 12, sedan blir rutan glänta (`GameState.TryGather`, `GameMap.TakenAt`). Skogshuggaren planterar en gran per två fällda.
- Åkern har sex odlingsrutor till höger om huset (`field`). De går att gå över men inte att bygga eller lägga stig på.
- Placering och kommandon (`PlaceBuilding`, `SelectRecipe`) ligger i `GameState`. Reglerna för var man får bygga står i `GameState.CanPlace`.

- Rivning (`GameState.Demolish.cs`): byggplatser och murar är borta genast (`Vanish`). Ett färdigt hus får steget `Demolishing` i 30 sekunder, där `WorkDone` räknas ner och bärarna tömmer det. Ett rivet hus ligger kvar i listan som `Ruined` med `Demolished` satt, så att numren inte ändras.
- Instängt (`GameState.ShutIn.cs`): `WouldShutIn` svarar vad som skulle bli instängt om ett hus ställdes på en plats, och `ShutIn` vad som är det nu. Det är inte förbjudet, men gränssnittet och rådgivaren säger till.
- Lillstugans kö: den första som inget saknar lärs upp. Den som väntar på ett verktyg som inte finns på gården släpper förbi de andra och står kvar (`GameState.NextInLine`).
- Prioritet: `Priority` är det spelaren ser, och `Turn` turordningen hos bärarna.
