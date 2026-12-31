# Platserna

Platserna på kartan som Algot och Holger slåss om, i en match där valet Platser är på (`MatchSetup.Places`, `PlaceRule.Places`). Beslutet står överst i `docs/beslut.md` (F53). Reglernas tal står i `data/platser.json` och läses till `GameData.Places`. Var platserna ligger står i `places` i kartans fil (`sim/Map/README.md`). Utan valet, och alltid i kampanjen, finns inga platser: då räknas ingenting, och inget läggs i kontrollsumman.

## Så går det till

Bara en gårds gubbe tar en plats. Han hissar vimpeln när han har stått inom `take_radius` rutor i `take_seconds`, och den hänger kvar när han går. Står en fiende i fält inom `clear_radius` väntar han, och går han därifrån får han börja om. Soldaterna kan alltså vakta en plats men inte ta den. En lagkamrats vimpel får hänga.

En gång om dagen, vid platsens klockslag, betalar den gården vars vimpel hänger där: varor till förrådet eller humör till alla. Står gubben där just då får han dessutom något i fickan. Vimpeln ser som ett hus gör, så långt platsens `sight` säger. Marken runt en plats går att gå på men inte att bygga på (`BelongsToPlace`).

## Gubbens kamrater

Med platserna följer ett gäng från start: Kortgänget på Torpet och Jaktlaget på Storgården. Hur många de är står i `gang` i `data/platser.json`, och enheten är den sista i `data/units.json` (`"gang": true`). De är gubbens hushåll (`UnitDef.Household`) och lyder samma regler som han: de äter och dricker inget, sover inte i någon säng, räknas inte i snåret, och den som ger upp vilar hemma och går ut igen. Till skillnad från gubben räknas de inte heller vid husen (`Captures`): de tar inga, försvarar inga och tar inga tillbaka. Det går bara ut igen i början av matchen (`GangReturns`, `gang_returns_minutes` i `data/platser.json`): den som har vilat färdigt efter det stannar hemma. Gänget är det tidiga kriget och ska inte avgöra det sena. När det gick ut hela matchen tog anfallen mot en gård aldrig slut, och med fyra datorer på Hallonbacken slutade 38 till 39 matcher av hundra oavgjorda i stället för 25. Tal som bara gäller dem räknas in i kontrollsumman tillsammans med platserna (`GameData.AddPlacesToHash`), så en match utan platser har samma summor som om de inte fanns.

`GameState.HasGang` avgör ensam om de är med. Ska de bli ett eget val, eller alltid finnas, är det den raden som ändras, och `AddPlacesToHash` ska följa med.

## Frågorna

| Fråga | Svar |
|---|---|
| `Places` | platserna i kartfilens ordning: `Def` (slaget och talen), `Tile`, `Flag` (vems vimpel), `Taker` och `TakeTicks` (vem som håller på, och hur länge) |
| `TicksToPayment(plats)` | tick till nästa gång den betalar, eller -1 för tornet |
| `HeroOf(spelare)` | gubben när han är ute i fält, annars null |
| `TowerOf(gubbe)` | jakttornet som han står uppe i, eller null. Han är uppe när han står på tornets ruta och den egna vimpeln hänger där. Då når han `tower.range` rutor och får ett skott var `tower.reload_seconds`. Bara en gubbe får plats på rutan |
| `BelongsToPlace(ruta)` | går det inte att bygga här för en plats skull? |

Händelserna är `PlaceTaking`, `PlaceTaken`, `PlacePaid` och `PocketFilled`, alla med platsens nummer i `Place`. Alla ser vems vimpel som hänger var, också med valet *Bara det man ser*. Vad som ligger i en annan gårds ficka vet ingen.

Gubbarnas egenskaper och det de har i fickan står i `data/gubbarna.json` (`GameData.Heroes`) och gäller i alla matcher: `sim/Military/GameState.Tricks.cs`.
