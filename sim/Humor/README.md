# Humor

De komiska detaljerna som också är regler (designdokumentet, Balansprinciper punkt 7). Siffrorna står i `data/humor.json` och läses till `GameData.Humor`; utan filen finns ingen av reglerna.

Den som stannar mitt i något har en `Pause` (pipan, potatisen, sömnen, katten på bordet). Jobbet och vägen är kvar, så hen fortsätter där hen var. `StartPause` och `EndPause` är de enda som rör den. Ett slag avbryter den, och då får suggan och hönan inget för besväret.

| Regel | Var den hakar i |
|---|---|
| Pipan | `LightsPipe` mellan två steg (`Step`), `CrowdAt` och `PatienceAt` för dem bakom |
| Pannkakorna | `HumorSpeed`, `IsHappy` |
| Skräcken | `Frighten`, från `Scare` (gäss, traktor, hund i kedja) och från Major. Det som tappas ligger i `Dropped` (`sim/Economy/GameState.Dropped.cs`) |
| Potatisen, sömnen | `StopsToEat` och `FallsAsleep` i soldatens tick |
| Kyrktiden | `ChurchTime`, `IsInChurch`: ingen slår och inga hus tas |
| Gästen | `TreatsNeighbour` i kaffedrängens tick |
