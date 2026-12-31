# Slagfältet

En karta med arméer i filen (`armies`, se `sim/Map/README.md`) är ett slagfält: `MapDef.IsBattlefield`, och i matchen `GameState.IsBattlefield`. Där finns inga gårdar. Alla soldater står uppställda från början, det kommer inga fler, och den sista som har någon kvar har vunnit. Det finns inget eget val för det i lobbyn eller i `MatchSetup`: kartan säger det.

På alla andra kartor är `GameState.Battle` null. Då räknas ingenting av det här, och inget läggs i kontrollsumman.

## Början

`SetUpBattlefield` ställer ut varje startplats armé ur kartan, det läger som spelaren har valt. Grupperna ställs ut en i taget från var och en av arméerna, och soldaterna likaså. Annars får den första spelaren i listan alla de låga numren och slår först i varje tick: då vann den sex slag av tio.

Varje led står som en spegelbild av fiendens. En armé i öster är vänd öst och väst, och på en karta med arméer i både norr och söder är de södra också vända norr och söder (`IsInTheSouth`, `Group.Mirrored`). Utan det stod de södra leden vridna, och söder vann 56 slag av 100 på Stora slaget. Av två rutor som är lika bra väljer alla fortfarande den norra först; det märks inte i mätningen.

Startplatsen (`starts`) är där armén kom in på planen. Dit går den som har gett upp (`BattleState.Exits`).

## Det som gäller

| Vad | Hur |
|---|---|
| Vem som är kvar | `FightersLeft(spelare)`: soldater, djur, maskiner och gubben som inte har gett upp |
| Vem som vinner | `CheckLastStanding`: en armé utan någon kvar är ute, och när bara ett lag är kvar har det vunnit. Tar de sista slut i samma tick lottas det med matchens slump |
| Den som ger upp | går mot sin kant och tas bort där. Den kan ingen slå, och den räknas som hemgången (`Player.SoldiersLost`) |
| Orken | alla har tre gånger så mycket humör som hemma på gården (`mood_percent` i `data/slagfalt.json`, `GameState.OnField`), så att en strid tar minuter och inte sekunder. Datorns folk har 63 procent av det från början på lätt (`easy_mood_percent`) |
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

Det som händer en gång eller sällan räknas upp lika mycket som humöret (`OnField`), annars vore det värt en tredjedel: slaget som någon stormar in med, det en gaffel ger tillbaka, knuffen och gärdsgården, termosen, vedmangelns träffar, gubbens skott mot den andra gubben och det alla förlorar när en gubbe går hem. Gubbens salthagel skickar hem den som träffas hur mycket humör den än har, så skotten är lika många som annars. Vilan mellan två stormningar är densamma som på gården. Skolklockan, visselpipan och det som skrämmer är orört: det hinner användas fler gånger.

Talen står inte i `GameData.Fingerprint` utan i `FingerprintFor(…, battlefield: true)`, så alla andra matcher har samma kontrollsummor som före, och bara slagfältens gamla repriser och sparfiler slutar gälla när de ändras.

## Datorn

`GameState.ComputerBattle.cs`. Datorn står uppställd i ungefär fyra minuter på lätt, tre på normal och två på svår (`BattleWaitTicks`, en tiondel mer eller mindre), så att den andra hinner ordna sina led. Kommer en fiende inom fjorton rutor går normal och svår till anfall då, med hela armén. Sedan slutar den inte: den grupp som inte har någon att slåss med får den närmaste fienden, tills ingen är kvar. Långt ifrån går alla i samma marsch, och gubben använder det han kan.

| Nivå | Så slåss den |
|---|---|
| Lätt | ger nya order en gång i minuten, så en grupp som har slagit sin fiende blir stående. Stormar inte. Kommer någon innan den har brutit upp går bara de grupper fram som har fienden inom tio rutor (`MeetThoseNear`), och resten väntar tills tiden är inne |
| Normal | ger nya order varje sekund, och stormar när det är nära (`StormWhenItPays`, som i andra matcher) |
| Svår | ger nya order varje sekund, och stormar bara en fiende som redan slåss eller själv kommer i språng. Är det mer än fyrtio rutor till fienden stannar den arton rutor ifrån, ordnar leden och går sedan till anfall med alla på en gång |

Hela den lätta armén gick förut mot den första som kom nära. Då mötte den som skickar en grupp i taget alla på en gång, och vann 40 slag av 100 som Torpet och nästan alla som Storgården på Slagfältet, och 41 och 27 på Stora slaget.

Där arméerna börjar nära varandra (`StartsClose`, som på Stora slaget) tar en grupp i en lätt armé dessutom den fiende den möter på vägen. Annars gick alla mot samma grupp tills minuten var slut. På Slagfältet gör samma sak Torpet starkare (59 till 65 av 100), så där finns det inte. Räkna med fyra arméer också: på lätt är det de som slåss med varandra i en vanlig match.

På Stora slaget är det 37 rutor mellan arméerna. Där går svår rakt på, för där förlorade den på att stanna, men står en halv minut till först (`StandTicks`): annars vann den 42 av 100 mot normal. På Slagfältet gjorde samma halva minut att den vann 43 av 100 som Torpet och 83 som Storgården. Läs därför raden per läger när svår mäts, inte bara medeltalet. Menyn och boken säger väntetiden för kartan (`BattleWaitTicks(nivå, karta)`).

## Lika starka

Arméerna har olika förband och är vägda mot varandra genom att spela många slag:

```
dotnet run --project sim.cli -c Release -- slaget slagfaltet 400           # vem vinner, per startplats och läger, och hur länge varar det?
dotnet run --project sim.cli -c Release -- slaget stora_slaget 300 --lag   # två mot två (--byt, --visa och --fil=: se sim.cli/Battle.cs)
dotnet run --project sim.cli -c Release -- dator 200 svar normal --karta=slagfaltet   # nivåerna mot varandra och hur länge striden varar, alltid två arméer, också på stora_slaget (--fil=: en annan fil)
dotnet run --project sim.cli -c Release -- slaget slagfaltet 200 latt --nyborjare=alla --hand=20   # vinner den som bara klickar på närmaste fiende, en grupp var tjugonde sekund?
```

Mätt den 31 december 2026 med två arméer: 800 slag för normal mot normal (±3,5) och 200 till 300 för resten (±7):

| | Slagfältet | Stora slaget |
|---|---|---|
| Torpet vinner på lätt (1 000 slag), normal och svår | 59, 51, 46 | 52, 55, 56 |
| Svår mot normal, som Torpet och som Storgården (1 000 slag) | 54 och 64 | 54 och 57 |
| Normal mot lätt | 100 | 100 |
| Svår mot lätt | 100 | 100 |
| Striden på normal, från första slaget till sista man | 3,4 minuter | 3,2 minuter |
| Hela slaget på normal | 7,1 minuter | 6,8 minuter |

Samma arméer väger olika beroende på hur många de är, så mät alla fyra lägena på Stora slaget när något ändras. Torpet vinner 55 av 100 när två möts, 54 när fyra slåss och lägren turas om runt kartan som i en match mot datorn (`--varannan`), 46 när fyra slåss och alla sätt att dela platserna räknas, och 49 två mot två (`--lag`). De norra platserna vinner 48 och de södra 52. Fyra arméer slåss i 5,3 minuter, två mot två i 4,4. På lätt vinner Torpet 54 av 100 när fyra slåss med lägren varannan och 45 två mot två (400 slag var).

En låtsad nybörjare på lätt som skickar alla på en gång, eller en grupp i taget från början, och sedan flyttar en grupp var tjugonde sekund vinner 100 av 100 med båda lägren på båda kartorna (400 slag). Väntar den in datorn vinner den också nästan alltid, utom som Storgården på Stora slaget: 79 av 100. Orken på lätt (`easy_mood_percent`) valdes när hela den lätta armén ännu gick mot den första som kom.

Små ändringar gör stor skillnad: en enda gris till åt Storgården på Stora slaget tog Torpet från 67 segrar av 100 till 41. Mät om när en armé, striden eller datorn ändras. `sim.tests/Battlefield` spelar ett hundratal slag med vida gränser och kräver att inget blir oavgjort.
