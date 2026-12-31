# Data

Läser data/goods.json, buildings.json, food.json (humör och mat), professions.json (yrken och verktyg) och trade.json (lanthandelns priser), snabbstart.json och start.json (gården som en snabbstartad och en vanlig match börjar med, `QuickStart.cs`), snaret.json (vad som krävs vid hallonsnåret, `ThicketRules.cs`) sikt.json (hur långt man ser, `SightRules.cs`), platser.json (platserna på kartan, `PlaceRules.cs`), slagfalt.json (det som är annorlunda på ett slagfält, `BattlefieldRules.cs`) och gubbarna.json (det Algot och Holger kan göra, `HeroRules.cs`) till `GameData`, med `GameData.FromFiles`. Varornas och byggnadernas nummer är deras plats i filerna. Fel i filerna ger ett `GameDataException` med en förklaring.

En enhet heter olika och ser olika ut på de två gårdarna: `camps` i units.json, läst till `UnitLook` (`unit.NameIn(faction)`, `unit.LookOf(faction)`). Det är inga regler och ingår inte i kontrollsumman.

Det som har `"off": true` (enheter, varor, recept, byten) är avstängt och finns inte i `GameData`. `FromFiles(…, everything: true)` tar med det, för tester och provscener.

`GameData.Fingerprint` är en kontrollsumma över allt som påverkar matchen (inte namnen) och ingår i `GameState.Hash()`, så två datorer med olika data märker det direkt. Siktens, platsernas och slagfältets tal står inte där utan i `FingerprintFor`, eftersom de bara gäller i en match där valet är på eller på ett slagfält.
