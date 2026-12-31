# Slagfältet

En karta med arméer i filen (`armies`, se `sim/Map/README.md`) är ett slagfält: `MapDef.IsBattlefield`, och i matchen `GameState.IsBattlefield`. Där finns inga gårdar. Alla soldater står uppställda från början, det kommer inga fler, och den sista som har någon kvar har vunnit. Det finns inget eget val för det i lobbyn eller i `MatchSetup`: kartan säger det.

På alla andra kartor är `GameState.Battle` null. Då räknas ingenting av det här, och inget läggs i kontrollsumman.

## Början

`SetUpBattlefield` ställer ut varje startplats armé ur kartan, det läger som spelaren har valt. Grupperna ställs ut en i taget från var och en av arméerna, och soldaterna likaså. Annars får den första spelaren i listan alla de låga numren och slår först i varje tick: då vann den sex slag av tio.

Startplatsen (`starts`) är där armén kom in på planen. Dit går den som har gett upp (`BattleState.Exits`).

## Det som gäller

| Vad | Hur |
|---|---|
| Vem som är kvar | `FightersLeft(spelare)`: soldater, djur, maskiner och gubben som inte har gett upp |
| Vem som vinner | `CheckLastStanding`: en armé utan någon kvar är ute, och när bara ett lag är kvar har det vunnit. Tar de sista slut i samma tick lottas det med matchens slump |
| Den som ger upp | går mot sin kant och tas bort där. Den kan ingen slå, och den räknas som hemgången (`Player.SoldiersLost`) |
| Hunger och raster | finns inte. Humöret sjunker bara av slag och skott |
| Skotten | går inte att fylla på. Den som har slut slår för hand, och en vedkatapult utan ved ger upp |
| Bensinen | räcker hela slaget |
| Algot och Holger | är med, med sina skott. De vilar och laddar inte. Det som kostar varor (vedmangeln och termosen) går att göra en gång, skolklockan och visselpipan som vanligt |
| Sixten och Major, snåret, platserna | finns inte |
| Bygga, stigar, fällor | svarar inte på kommandon |

Kyrktiden på söndagen, sikten, lagen och att lämna och komma tillbaka fungerar som i andra matcher.

## Datorn

`GameState.ComputerBattle.cs`. Datorn står uppställd i ungefär fyra minuter på lätt, tre på normal och två på svår (`BattleWaitTicks`, en tiondel mer eller mindre), så att den andra hinner ordna sina led. Kommer en fiende inom fjorton rutor går den till anfall då. Sedan slutar den inte: den grupp som inte har någon att slåss med får den närmaste fienden, tills ingen är kvar. Långt ifrån går alla i samma marsch, och gubben använder det han kan.

| Nivå | Så slåss den |
|---|---|
| Lätt | ger nya order en gång i minuten, så en grupp som har slagit sin fiende blir stående. Stormar inte |
| Normal | ger nya order varje sekund, och stormar när det är nära (`StormWhenItPays`, som i andra matcher) |
| Svår | ger nya order varje sekund och stormar inte. Är det mer än fyrtio rutor till fienden stannar den arton rutor ifrån, ordnar leden och går sedan till anfall med alla på en gång |

Att storma förlorar på ett slagfält: leden löses upp och alla blir andfådda. När svår stormade vann den bara 38 av 100 mot normal på Slagfältet. På Stora slaget är det 37 rutor mellan arméerna. Där går svår rakt på, för där förlorade den på att stanna.

## Lika starka

Arméerna har olika förband och är vägda mot varandra genom att spela många slag:

```
dotnet run --project sim.cli -c Release -- slaget slagfaltet 400           # vem vinner, per startplats och läger, och hur länge varar det?
dotnet run --project sim.cli -c Release -- slaget stora_slaget 300 --lag   # två mot två (--byt, --visa och --fil=: se sim.cli/Battle.cs)
dotnet run --project sim.cli -c Release -- dator 200 svar normal --karta=slagfaltet   # nivåerna mot varandra, alltid två arméer, också på stora_slaget (--fil=: en annan fil)
```

Mätt den 31 december 2026, 200 slag per ruta med två arméer (±7):

| | Slagfältet | Stora slaget |
|---|---|---|
| Torpet vinner på lätt, normal och svår | 47, 54, 52 | 43, 50, 44 |
| Svår mot normal | 66 | 60 |
| Normal mot lätt | 57 | 55 |
| Svår mot lätt | 77 | 63 |

Små ändringar gör stor skillnad: en enda gris till åt Storgården på Stora slaget tog Torpet från 67 segrar av 100 till 41. Mät om när en armé, striden eller datorn ändras. `sim.tests/Battlefield` spelar ett hundratal slag med vida gränser och kräver att inget blir oavgjort.
