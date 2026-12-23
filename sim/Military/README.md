# Military

Logen, rekryterna, grupperna och striden. Designdokumentet: Enheter och Strid. Enheterna och stridens regler står i `data/units.json`.

- `GameState.Military.cs`: logen (`Equip`), rekryter som väntar i logen, grupper och order (`MoveGroup`, `AttackGroup`, `AttackBuilding`, `SetFormation`, `TurnGroup`, `SplitGroup`, `MergeGroups`, `HaltGroup`), och hur en soldat rör sig: till sin plats i formationen, mot fiender inom synhåll, hem efter skott eller till kafferepet när hen är hungrig.
- `GameState.Combat.cs`: slag var 2:a sekund, skada = anfall − försvar (minst 1, dubbelt i flank och rygg), avståndsvapen som träffar slumpvis inom en ruta, salthagelbössan, skräms, medaljer, och vad som händer när en soldat ger upp.
- `GameState.CoffeeBreak.cs`: kafferasten var tionde minut och kaffedrängen. Han bär en kopp till var och en i armén som ingen annan dräng bär till (minst `tray`, högst `tray_coffee`), räcker den till alla inom `serve_radius` rutor, en per tick, och två drängar går åt var sitt håll. Kaffet hämtar han i förråden, Lanthandeln eller mjölkpallen, men inte den sista minuten före rasten om han redan har något att ge.
- `GameState.Feeding.cs`: att mata en grupp (`FeedGroup`): kaffedrängen kommer, eller så går de själva till kafferepet.
- `Group.cs`: en grupp med formation (kolumner), riktning (0–7) och främsta ruta.

Soldaterna är personer (`Person.Role == Soldier`) med en enhet. Djuren (höns, gäss) räknas inte i befolkningen, och inte gubben heller.
