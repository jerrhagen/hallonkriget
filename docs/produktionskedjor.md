# Produktionskedjor

42 varor, 36 byggnader och kedjor i upp till fem led. Knights and Merchants har 28 varor och 30 byggnader. Allt bärs av bärare mellan byggnaderna. Tabellerna stämmer med `data/` sedan trädet krymptes (omtaget, 22 december 2026, se `beslut.md`); siffrorna ställs in i speltest och balanskörningar.

## Alla varor

| Vara | Kommer från | Av | Används till |
| --- | --- | --- | --- |
| Timmer | Skogshuggarkojan | Granskog | Brädor, ved |
| Brädor | Sågboden | Timmer | Byggnader, staket, snickarboden, högaffel, vedkatapult, traktor |
| Ved | Vedboden | Timmer | Allt som eldas, smedjan, vedtraven, katapultens ammunition, betalning i lanthandeln |
| Sten | Stenröjarboden | Stenig mark | Byggnader, gärdsgård, grusväg |
| Vatten | Brunnen | Brunn | Bagarstugan, ladugården, bryggstugan |
| Skrot | Skrotboden | Skrothög (tar slut) | Smedjan |
| Järn | Smedjan | Skrot + ved | Verktyg, högaffel, kastrullock, syfingerborgar, vedkatapult, traktor |
| Säd | Åkern | Odling | Mjöl, hönshuset, gåshagen, svagdricka, surrogatkaffe |
| Potatis | Åkern | Odling | Grisstian |
| Hö | Ängen | Slåtter | Ladugården, fårhagen, grisstian |
| Hallon | Bärplockarstugan | Hallonsnår på gränsen | Sylt, saft |
| Kart | Bärplockarstugan | Plommonträd | Slangbellornas ammunition |
| Ägg | Hönshuset | Säd | Pannkakor, hönsens ammunition, betalning i lanthandeln |
| Höna | Hönshuset | Säd ×2 (ger 2) | Logen: höns-chocktruppen |
| Gås | Gåshagen | Säd ×2 | Logen: gåsskvadronen |
| Gris | Grisstian | Potatis + hö | Slakteriet |
| Sugga | Grisstian | Potatis ×2 + hö ×2 | Logen: fläskkavalleriet |
| Mjölk | Ladugården | Hö + vatten | Pannkakor, mjölkpallen, betalning i lanthandeln |
| Ull | Fårhagen | Hö | Stickad mössa |
| Skinn | Slakteriet | Gris + ved | Läder |
| Abborre | Fiskeboden | Sjö | Kafferepet (+30) |
| Mjöl | Kvarnen | Säd | Knäckebröd, pannkakor |
| Knäckebröd | Bagarstugan | Mjöl + vatten + ved | Kafferepet (+30) |
| Pannkakor | Köket | Mjöl + ägg + mjölk + ved | Kafferepet (+60), kaffedrängens bricka |
| Korv | Slakteriet | Gris + ved | Kafferepet (+45), hundkojan, betalning i lanthandeln |
| Sylt | Köket | Hallon ×2 + ved (ger 2) | Kafferepet, på pannkakor och på knäckebröd (+15, anfallsbonus). Tio burkar behövs för att vinna vid hallonsnåret |
| Saft | Bryggstugan | Hallon + vatten + ved (ger 3) | Kafferepet (+15, går 10 procent fortare) |
| Svagdricka | Bryggstugan | Säd + vatten + ved | Kafferepet (+10, arbetsbonus) |
| Surrogatkaffe | Rosteriet (Torpet) | Säd + ved | Lillstugan (2 per utbildning), kaffedrängens bricka när kaffet är slut |
| Kaffe | Lanthandeln, mjölkpallen (Storgården) | Köps för 3 ägg, 2 ved, 1 korv eller 2 mjölk. På mjölkpallen räcker 1 mjölk | Lillstugan, kafferasten, kafferepet (+20) |
| Verktyg | Snickarboden, lanthandeln | Brädor + järn, eller köps för 2 ved | Lillstugan (alla yrken utom bärare, hantlangare och rekryt) |
| Räfsa | Snickarboden | Brädor | Logen: räfsbrigaden |
| Högaffel | Smedjan | Järn + brädor | Logen: högaffelgardet |
| Trälans | Snickarboden | Brädor ×2 | Logen: fläskkavalleriet |
| Slangbella | Snickarboden | Brädor + läder (ger 2) | Logen: slangbellepojkarna |
| Kastrullock | Smedjan | Järn | Logen: högaffelgardet (sköld) |
| Syfingerborgar | Smedjan | Järn (ger 10) | Logen: höns-chocktruppen (hjälmar) |
| Stickad mössa | Stickstugan | Ull | Logen: högaffelgardet, fläskkavalleriet |
| Läder | Garveriet | Skinn + ved | Slangbella, logen: fläskkavalleriet (sadel) |
| Bensin | Lanthandeln (Storgården) | Köps för 4 ägg eller 2 korv | Traktorn, en dunk per 3 minuter |
| Vedkatapult | Uppfinnarverkstan (Torpet) | Brädor ×3 + järn ×2 | Logen: vedkatapulten |
| Traktor | Maskinhallen (Storgården) | Järn ×4 + brädor ×2 | Logen: traktorn |

## Alla byggnader

Storlek är i rutor. Cykel är sekunder för en produktionsomgång när allt finns på plats. Byggkostnad är brädor + sten; en 1×1 kostar 3 + 1, en 2×2 kostar 6 + 3, en 3×3 kostar 10 + 6.

| Byggnad | Storlek | Läger | Arbetare | In | Ut | Cykel |
| --- | --- | --- | --- | --- | --- | --- |
| Stugan / Mangårdsbyggnaden | 3×3 | Torpet / Storgården | Ingen | Allt | Förråd för 50 varor, startförrådet inräknat. Sovplatser: 14 och 16. Alla som ger upp går hit |  |
| Boden | 2×2 | Båda | Ingen | Allt | Förråd för 200 varor |  |
| Skogshuggarkojan | 1×1 | Båda | Skogshuggare | Granskog inom 8 rutor | Timmer. Planterar en gran per fälld | 20 |
| Sågboden | 2×2 | Båda | Sågare | Timmer | Brädor ×2 | 20 |
| Vedboden | 1×1 | Båda | Vedhuggare | Timmer | Ved ×4 | 20 |
| Stenröjarboden | 1×1 | Båda | Stenröjare | Stenig mark inom 8 rutor | Sten, 12 per ruta. Sedan blir marken glänta | 25 |
| Brunnen | 1×1 | Båda | Vattenbärare | Inget | Vatten | 10 |
| Åkern | 2×2 plus 6 odlingsrutor | Båda | Bonde | Val av gröda, säd från början | Säd eller potatis | 25 |
| Kvarnen | 2×2 | Båda | Mjölnare | Säd | Mjöl | 12 |
| Bagarstugan | 2×2 | Båda | Bagare | Mjöl + vatten + ved | Knäckebröd ×3 | 18 |
| Kafferepet | 2×2 | Båda | Ingen | All mat och dryck | Humör. Lagrar 40 portioner, högst 10 av varje sort |  |
| Lillstugan | 2×2 | Båda | Ingen (läraren ingår) | Kaffe eller surrogat ×2, plus verktyg för de flesta yrken | En ny person | 30 |
| Lanthandeln | 2×2, vid landsväg | Båda | Handlare | Varor att sälja | Kaffe, verktyg, bensin (Storgården). Stängd söndagar | 12 |
| Rosteriet | 1×1 | Torpet | Rostare | Säd + ved | Surrogatkaffe ×4 | 18 |
| Ängen | 1×1 | Båda | Slåtterkarl | Äng inom 6 rutor | Hö | 25 |
| Hönshuset | 2×2 | Båda | Hönsvakterska | Säd, eller säd ×2 | Ägg ×2, eller två hönor | 30 (hönor 20) |
| Gåshagen | 2×2 | Båda | Gåsvaktare | Säd ×2 | Gås | 45 |
| Grisstian | 2×2 | Båda | Grisskötare | Potatis + hö, eller dubbelt | Gris, eller sugga för dubbelt | 30 |
| Ladugården | 3×3 | Båda | Ladugårdspiga | Hö + vatten | Mjölk ×2 | 30 |
| Fårhagen | 2×2 | Båda | Fåraherde | Hö | Ull | 40 |
| Fiskeboden | 1×1, vid sjö | Båda | Fiskare | Sjö intill | Abborre | 20 |
| Bärplockarstugan | 1×1 | Båda | Bärplockare | Hallonsnår eller plommonträd inom 10 rutor | Hallon eller kart | 25 |
| Köket | 2×2 | Båda | Kokerska | Mjöl + ägg + mjölk + ved, eller hallon ×2 + ved | Pannkakor ×3, eller sylt ×2 | 30 |
| Slakteriet | 2×2 | Båda | Slaktare | Gris + ved | Korv ×3 + skinn ×2 | 30 |
| Bryggstugan | 2×2 | Båda | Bryggare | Säd + vatten + ved, eller hallon + vatten + ved | Svagdricka ×3, eller saft ×3 | 35 (saft 30) |
| Skrotboden | 1×1 | Båda | Skrotsamlare | Skrothög inom 8 rutor | Skrot, 20 per ruta | 25 |
| Smedjan | 2×2 | Båda | Smed | Skrot + ved, eller järn + brädor, eller järn | Järn, eller högaffel, eller kastrullock, eller syfingerborgar ×10 | 25 (lock och syfingerborgar 20) |
| Snickarboden | 2×2 | Båda | Snickare | Brädor, plus järn eller läder enligt varan | Verktyg, räfsa, trälans, slangbellor ×2 | 20 (verktyg 30) |
| Stickstugan | 1×1 | Båda | Stickerska | Ull | Stickad mössa | 30 |
| Garveriet | 2×2 | Båda | Garvare | Skinn + ved | Läder | 25 |
| Logen | 3×3 | Båda | Ingen | Rekryt eller djur + utrustning | En soldat. 20 sovplatser |  |
| Vedtraven | 1×1 | Båda | Vedkastare | Ved | Försvarstorn |  |
| Hundkojan | 1×1. Torpet får bygga en, Storgården tre | Båda | Ingen (hunden) | Korv ibland | Vakthund i kedja |  |
| Uppfinnarverkstan | 2×2 | Torpet | Uppfinnare | Brädor ×3 + järn ×2 | Vedkatapult | 60 |
| Maskinhallen | 3×3 | Storgården | Maskinist | Järn ×4 + brädor ×2 | Traktor | 90 |
| Mjölkpallen | 1×1, vid landsväg | Storgården | Ingen | Mjölk | Kaffe. Klockan åtta varje morgon utom söndag, all mjölk som står där, högst 10 |  |

## Arbete ute på kartan

Skogshuggaren, stenröjaren, slåtterkarlen, fiskaren, bärplockaren, skrotsamlaren och bonden arbetar inte inne i huset. De går ut till en ruta inom räckhåll, arbetar där och bär hem varan. Cykeln i tabellen är hela turen när rutan ligger nära; ligger den längre bort tar turen längre tid.

| Regel | Värde |
| --- | --- |
| Kortaste arbete på en ruta | 3 sekunder |
| En gran växer ett steg (planta, ungträd, fullvuxen) | 150 sekunder |
| En gröda växer ett steg (sådd, växande, mogen) | 30 sekunder |
| Granar per skogsruta | 4 |
| Fiskaren står på en strandkant inom | 3 rutor |
| En samlare utan något att hämta letar igen efter | 2 sekunder |

## Bärarna

| Läger | Fart på stig | Last |
| --- | --- | --- |
| Torpet, pysslingar | 1,5 rutor per sekund | En vara |
| Storgården, drängar | 1,18 rutor per sekund | Två av samma vara |

- Kaffet och verktyget till nästa elev i Lillstugan bärs dit först av allt, och sedan får byggplatserna sitt material. Därefter går varorna till husen med hög prioritet: kafferepet, Lillstugan, lanthandeln, logen, uppfinnarverkstan och maskinhallen. Sist de andra.
- Överskott bärs till ett förråd när tre av samma vara ligger färdiga vid huset, eller när nästa omgång inte får plats. Ett förråd tar högst 25 av varje sort som överskott, stugan 12.
- Väntar en byggplats på brädor eller sten som gården varken har eller gör, gör hantlangarna dem för hand vid förrådet, en minut styck. Det räcker för att komma i gång men ersätter inte sågboden.
- Är kaffet eller verktygen slut och gården saknar handlare kommer den första handlaren till Lillstugan utan betalning.

## Stig och grusväg

| | Stig | Grusväg |
| --- | --- | --- |
| Läggs på | Glänta | En stig som finns |
| Kostar per ruta | Inget | 1 sten |
| Arbete per ruta | En hantlangare trampar i 4 sekunder | Bärare bär dit stenen, en hantlangare lägger den på 6 sekunder |
| Fart | Dubbelt så fort som på gräs | En tredjedel fortare än på stig, som på landsvägen |
| Ryms på en ruta innan nästa får vänta | 2 | 3 |
| Ett hus ovanpå | Går, stigen försvinner | Går inte, vägen får rivas först |

Högst tre bärare åt gången bär sten till vägarna, och byggplatserna får sin sten först. Riv på en stig som väntar på grus tar tillbaka beställningen; på en färdig grusväg tar det bort vägen. Stenen kommer inte tillbaka.

## Snabbstart

Alla i matchen börjar med 17 färdiga hus, arbetare i dem, upptrampade stigar, fjorton bärare och fyra hantlangare. Vad som ingår står i `data/snabbstart.json`, per läger.

## Från början

I en vanlig match mot någon står två hus till på gården (`data/start.json`). Uppdragen och kartorna för en ensam gård börjar med det som står i deras egna filer.

| | Torpet | Storgården |
| --- | --- | --- |
| Hus | Hönshuset och Rosteriet, med arbetare | Ladugården med ladugårdspiga, och Mjölkpallen |
| Första kaffet | Säd och ved i Rosteriet blir surrogat genast. Sedan behövs en åker | Mjölken på pallen blir tre koppar klockan åtta första morgonen, efter knappt en minut. Sedan behövs hö och vatten till kon |
| I förrådet | 2 kaffe, 6 ved, 2 säd | 4 kaffe, 4 ved |
| Söndagen | Rosteriet går som vanligt | Varken mejeribil eller handlare |

## Matkedjan

- Säd → kvarnen → mjöl → bagarstugan → knäckebröd. Bagarstugan tar också vatten och ved.
- Mjöl, ägg (hönshuset) och mjölk (ladugården) → köket → pannkakor. Det är den längsta matkedjan: tre råvaror från tre byggnader, varav en redan gått genom kvarnen.
- Potatis och hö → grisstian → slakteriet → korv, och skinn på köpet.
- Hallon → köket → sylt. Köket gör pannkakor från början; den som vill ha sylt också väljer det eller bygger ett kök till. Sylten äts på pannkakor och på knäckebröd, och den som inte vill vinna på snåret har alltså nytta av den ändå.
- Hallon → bryggstugan → saft, ett hallon till tre glas.
- Abborren går direkt från fiskeboden. Svagdricka görs av säd i bryggstugan. Kaffe kommer från lanthandeln.

## Skrot, metall och verktyg

Husen som gör utrustning slutar när gården har nog: sex räfsor, högafflar, kastrullock, mössor, trälansar och slangbellor och en till för varje rekryt som väntar, tjugo syfingerborgar, två vedkatapulter och en traktor. Sedan räcker järnet och brädorna till annat.

Smedjan är spelets flaskhals: den gör järn av skrot och ved, men också högafflar, kastrullock och syfingerborgar, och den kan bara göra en sak i taget. Verktygen går till Lillstugan, järnet till snickarboden och till uppfinnarverkstan eller maskinhallen, allt annat till logen. Skrothögarna tar slut, så den som slarvar med järnet tidigt får en armé med räfsor sent.

## Ull, läder och utrustning

- Hö → fårhagen → ull → stickstugan → stickad mössa.
- Gris → slakteriet → skinn → garveriet → läder → snickarboden → slangbella. Lädret går också direkt till logen, som sadel åt fläskkavalleriet.
- Suggan går direkt från grisstian till logen.

Räfsbrigaden klarar sig utan mössa, så den första armén behöver bara trä. Det tunga infanteriet och kavalleriet behöver får.

## Vad varje enhet kräver

Allt levereras till logen av bärare. *Led* är hur många byggnader den längsta kedjan passerar innan logen, räknat från råvaran.

| Enhet | I logen | Led | Kedjor som måste fungera |
| --- | --- | --- | --- |
| Räfsbrigaden | Rekryt + räfsa | 3 | Trä |
| Högaffelgardet | Rekryt + högaffel + kastrullock + mössa | 3 | Trä, skrot, ull |
| Slangbellepojkarna | Rekryt + slangbella. Ammunition kart | 5 | Trä, gris och läder, bär |
| Gåsskvadronen | Gås ×5 | 2 | Säd |
| Kaffedrängen | Rekryt. Hämtar kaffe och mat ×4 i förråden, kaffet upp till ×10 när armén är så stor, surrogat när det inte finns kaffe | 0 | Kaffe, mat |
| Vedtraven | Byggnad + vedkastare + ved | 2 | Trä |
| Hundkojan | Byggnad, hunden ingår. Korv ibland | 3 | Gris |
| Höns-chocktruppen | Höna ×10 + syfingerborgar ×10. Ammunition ägg, ett ägg räcker till tio kast | 3 | Säd, skrot, trä |
| Vedkatapulten | Vedkatapult + rekryt ×2. Ammunition ved | 4 | Trä, skrot |
| Fläskkavalleriet | Rekryt + sugga + trälans + läder + mössa | 4 | Potatis och hö, gris och läder, trä, ull |
| Traktorn | Traktor + rekryt + bensin, sedan bensin löpande | 4 | Trä, skrot, lanthandeln |
| Gubben | Finns från start. Laddar om hemma i stugan, utan patroner | 0 | Inga |

Räknat i bärarturer kostar ett högaffelgarde ungefär 13 leveranser, ett fläskkavalleri ungefär 20 och en höns-chocktrupp på tio hönor ungefär 35. Det är avsiktligt: det dyraste i spelet ska vara det fjantigaste.
