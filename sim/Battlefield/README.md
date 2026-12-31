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
| Orken | alla har tre gånger så mycket humör som hemma på gården (`mood_percent` i `data/slagfalt.json`, `GameState.OnField`), så att en strid tar minuter och inte sekunder. Datorns folk har 70 procent av det från början på lätt (`easy_mood_percent`) |
| Hunger och raster | finns inte. Humöret sjunker bara av slag och skott |
| Skotten | tre gånger så många, men de går inte att fylla på. Den som har slut slår för hand, och en vedkatapult utan ved ger upp |
| Bensinen | räcker hela slaget |
| Algot och Holger | är med, med sina skott. De vilar och laddar inte. Det som kostar varor (vedmangeln och termosen) går att göra en gång, skolklockan och visselpipan som vanligt |
| Ljuset | det är dag hela slaget (`Daylight.StaysDay` i `game/View`), och vädret går som vanligt. Klockan går också, och kyrktiden följer den |
| Sixten och Major, snåret, platserna | finns inte |
| Bygga, stigar, fällor | svarar inte på kommandon |

Kyrktiden på söndagen, sikten, lagen och att lämna och komma tillbaka fungerar som i andra matcher.

## Hur länge en strid varar

Från det första slaget till sista man ska det ta tre, fyra minuter med två arméer, så att det går att se vad som händer, flytta en reserv och falla någon i flanken. Med gårdens humör var det en och en halv. Mer humör är valt framför svagare slag och längre mellan slagen, för då slår och rör sig alla som de gör på gården, och varje förband är värt lika mycket mot de andra.

Det som bara går att göra en gång räknas upp lika mycket som humöret (`OnField`), annars vore det värt en tredjedel: termosen, vedmangelns träffar, gubbens skott mot den andra gubben och det alla förlorar när en gubbe går hem. Gubbens salthagel skickar hem den som träffas hur mycket humör den än har, så skotten är lika många som annars. Det som får vila och kommer igen (att storma, skolklockan, visselpipan, det som skrämmer) är orört: det hinner användas fler gånger.

Talen står inte i `GameData.Fingerprint` utan i `FingerprintFor(…, battlefield: true)`, så alla andra matcher har samma kontrollsummor som före, och bara slagfältens gamla repriser och sparfiler slutar gälla när de ändras.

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
dotnet run --project sim.cli -c Release -- dator 200 svar normal --karta=slagfaltet   # nivåerna mot varandra och hur länge striden varar, alltid två arméer, också på stora_slaget (--fil=: en annan fil)
dotnet run --project sim.cli -c Release -- slaget slagfaltet 200 latt --nyborjare=alla --hand=20   # vinner den som bara klickar på närmaste fiende, en grupp var tjugonde sekund?
```

Mätt den 31 december 2026, 200 slag per ruta med två arméer (±7), men 600 till 1 000 för normal mot normal:

| | Slagfältet | Stora slaget |
|---|---|---|
| Torpet vinner på lätt, normal och svår | 56, 53, 64 | 40, 43, 47 |
| Svår mot normal | 64 | 64 |
| Normal mot lätt | 100 | 100 |
| Svår mot lätt | 100 | 100 |
| Striden på normal, från första slaget till sista man | 3,4 minuter | 3,3 minuter |
| Hela slaget på normal | 7,2 minuter | 6,9 minuter |

Fyra arméer på Stora slaget slåss i 5,5 minuter, två mot två i 4,6. Samma arméer väger olika beroende på hur många de är: på Stora slaget vinner Torpet 43 av 100 när två möts (1 000 slag, ±3) och 55 när fyra slåss och lägren turas om runt kartan, som i en match mot datorn (`--varannan`, 400 slag, ±5). Uppställningen är vald mitt emellan, så mät båda när den ändras.

En låtsad nybörjare som väntar in datorn på lätt och sedan flyttar en grupp var tjugonde sekund vinner 99 av 100 på Slagfältet och 78 på Stora slaget. Skickar den i stället fram en grupp i taget från början vinner den 46 och 10.

Små ändringar gör stor skillnad: en enda gris till åt Storgården på Stora slaget tog Torpet från 67 segrar av 100 till 41. Mät om när en armé, striden eller datorn ändras. `sim.tests/Battlefield` spelar ett hundratal slag med vida gränser och kräver att inget blir oavgjort.
