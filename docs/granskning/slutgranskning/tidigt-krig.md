# Kriget börjar tidigare: gubbens kamrater

31 december 2026, grenen `claude/tidigt-krig`. Aron har sagt ja till namnen och till att gänget följer valet Platser, och vill ha det med också när fler än två gårdar möts.

## Kort svar

**Det håller när två gårdar möts, och med fyra är det bättre än i mitt första försök.** Algot och Holger har fyra kamrater var från start: **Kortlaget** på Torpet och **Jaktlaget** på Storgården. Den som skickar dem till en plats med gubben får på normal sitt första slagsmål efter några minuter i stället för nästan en halvtimme. Den låtsade nybörjaren vinner ungefär lika ofta som förut och förlorar aldrig ett hus före minut 20.

**De är med också när tre eller fyra gårdar möts.** Mellan fyra datorer blev för många matcher oavgjorda när gänget kom tillbaka hela matchen. Nu går det ut igen bara fram till minut 30. Då blev 30 av hundra oavgjorda i stället för 39. Utan gäng var det 24,5.

Gänget följer valet **Platser**. Utan platser är spelet exakt som förut.

![Överst Kortlaget, underst Jaktlaget](bilder/kortlaget_och_jaktlaget.jpg)

## Det som är bestämt

- **Namnen** är Kortlaget och Jaktlaget. De står i `data/units.json` och nämns i råden, berättarens rader och handboken.
- **Valet Platser** avgör om de är med, oavsett hur många gårdar som möts. På slagfälten och i uppdragen finns de inte.

## Vad de gör

- Fyra stycken i en grupp, alla med eget utseende och redskap.
- De går, slåss och stormar som andra soldater, men är svagare.
- De räknas inte vid husen: de tar inga, försvarar inga och tar inga tillbaka. De räknas inte i hallonsnåret heller.
- De äter inte, dricker inget kaffe och tar inga sängar. Gårdens resurser från start är oförändrade.
- Den som ger upp vilar hemma, som gubben, och går sedan ut igen. Från minut 30 stannar den hemma i stället. Spelet säger det på personens sida, och Sixten och Major säger det efter slaget. Talet står i `data/platser.json` (`gang_returns_minutes`).
- Datorn tar med dem när gubben går till en plats, tills gården har fått sina första soldater. Sedan är de hemma. De skickas aldrig mot en gård.

![Ett möte efter fem minuter på Slätten](bilder/kamraterna_mots.jpg)

## Nybörjaren mot datorn

En låtsad nybörjare som gör som rådgivaren säger. 200 matcher per rad, med platser.

**Vinner, av hundra**

| | Före | Efter |
|---|---|---|
| Grannarna, normal | 91,5 | 89 |
| Grannarna, lätt | 97 | 98 |
| Slätten, normal | 74 | 79,5 |
| Slätten, lätt | 96 | 96 |

Kravet var högst fem sämre. Skillnaderna är så små att de kan vara slumpen.

**Första slaget, hälften av matcherna**

| | Före | Efter |
|---|---|---|
| Grannarna, normal | 27:08 | 3:10 |
| Grannarna, lätt | 42:00 | 11:15 |
| Slätten, normal | 26:48 | 2:11 |
| Slätten, lätt | 40:57 | 10:59 |

Efter kommer det före minut 15 i alla matcher. Nybörjaren i mätningen lyder rådet direkt. En människa läser och bygger först, så för den kommer det senare.

**Förlorar något hus, av hundra matcher**

| | Före | Efter |
|---|---|---|
| Grannarna, normal | 26 | 25,5 |
| Grannarna, lätt | 3,5 | 2,5 |
| Slätten, normal | 26 | 21,5 |
| Slätten, lätt | 0 | 0 |

Aldrig före minut 20, varken före eller efter. Matcherna är lika långa som förut, på två minuter när.

**De små mötena på normal**

| | Grannarna | Slätten |
|---|---|---|
| Möten vid platserna före minut 20 | 2,3 | 3,2 |
| Ett möte varar | 39 s | 31 s |
| Så många är med | 8 | 6 |
| Så många går hem | 4 | 3 |
| Vimplar hissade före minut 20 | 5,5 | 5,4 |
| Av dem i stället för grannens | 1,5 | 1,4 |

Före ändringen på grannarna (40 matcher): 1,5 möten, två gubbar i varje, och 0,1 vimplar som bytte ägare.

## Dator mot dator

Normal mot normal, 200 matcher per karta, med platser.

**Torpet vinner, av hundra**

| | Före | Efter |
|---|---|---|
| Grannarna | 51,5 | 52,5 |
| Slätten | 59,5 | 59,5 |
| Skogstjärnen | 44,5 | 55,5 |
| Myrbacken | 49 | 53,5 |

**Startplats 1 vinner, av hundra**

| | Före | Efter |
|---|---|---|
| Grannarna | 56 | 57 |
| Slätten | 41 | 51,5 |
| Skogstjärnen | 53,5 | 51,5 |
| Myrbacken | 51 | 48,5 |

Kravet var 45 till 55, eller inte sämre än utan gäng. Med 200 matcher kan en siffra hamna sju från den rätta. Därför körde jag 400 matcher till på de två kartor som såg sneda ut, med samma nya frön med och utan gäng. Så här blir alla 600:

| Av 600 matcher vinner | Före | Efter |
|---|---|---|
| Torpet på Slätten | 56,5 | 57,5 |
| Torpet på Skogstjärnen | 50,4 | 53 |
| Startplats 1 på Slätten | 44,2 | 52,8 |
| Startplats 1 på Skogstjärnen | 53,7 | 50,5 |

Slätten lutar alltså lite åt Torpet, med och utan gäng. Det är inget som gänget har gjort.

**Matchens längd, och första slaget i hälften av matcherna**

| | Längd | Före | Efter |
|---|---|---|---|
| Grannarna | 61 → 63 min | 39:16 | 8:47 |
| Slätten | 61 → 62 min | 41:14 | 5:16 |
| Skogstjärnen | 66 → 68 min | 39:13 | 5:11 |
| Myrbacken | 62 → 66 min | 43:12 | 4:12 |

Första slaget kommer före minut 15 i alla matcher, utom på Grannarna där det är 59,5 av hundra.

**Svår mot normal på Slätten:** svår vinner 80 av hundra, på 57 minuter. Det är lika ofta som före ändringen, mätt utan platser.

## Felet jag hittade på vägen

I min första version var gänget med hela matchen, och mellan datorer märktes det sent. På Grannarna blev matcherna sex minuter längre, och på Hallonbacken, med fyra datorer, slutade 46 av hundra oavgjort i stället för 25. Jag trodde först att det var för att de räknades som försvarare vid husen, men det hjälpte inte att ta bort det. Då stängde jag av en sak i taget (200 matcher på Grannarna per rad):

| | Avgörs med förråden, av hundra | Längd |
|---|---|---|
| Före, utan gäng | 59 | 61 min |
| Första versionen | 41 | 67 min |
| Räknas inte vid husen | 41,5 | 67 min |
| Lockar inte fram gubbarnas egenskaper | 41 | 67 min |
| Försvinner vid minut 30 | 50,5 | 63 min |
| Datorns stannar hemma när armén finns | 44 | 65 min |
| Och går inte ut mitt i ett anfall | 47,5 | 65 min |
| Och går ut igen bara till minut 30 | 52 | 63 min |

De fem sista raderna har också regeln om husen. Den allra sista är den som är byggd, och den ersätter raden ovanför: gänget får gå ut också mitt i ett anfall, men bara fram till minut 30. Det var alltså mest det sena gänget som störde, inte de tidiga mötena. Kvar är att matcherna är en till fyra minuter längre än utan gäng.

## Fyra gårdar

Hallonbacken med fyra datorer och platser, 204 matcher per spalt. "Hela matchen" är två mätningar, 408 matcher.

| Av hundra | Utan gäng | Kommer tillbaka hela matchen | Till minut 30 (byggt) |
|---|---|---|---|
| Startplats 1 | 13,2 | 14,8 | 15,2 |
| Startplats 2 | 19,6 | 14,2 | 14,2 |
| Startplats 3 | 23,5 | 21,6 | 27 |
| Startplats 4 | 19,1 | 10,6 | 13,2 |
| Torpet | 35,8 | 30,2 | 30,9 |
| Storgården | 39,7 | 30,9 | 38,7 |
| **Oavgjort efter 120 minuter** | **24,5** | **39** | **30,4** |

**Slumpen är stor här.** Först provade jag en enklare version av regeln, med gränsen vid minut 20 och 30. Den gav 28,9 och 21,1 av hundra oavgjorda på 204 matcher var. Den byggda har också minut 30 och gav 30,4. Alla tre tillsammans ger 27 av hundra. Regeln hjälper alltså, men jag kan inte säga att det blev lika få oavgjorda som utan gäng. Jag valde 30, för då har gårdarna fått sina första soldater.

**Det här vet jag inte:** allt är mätt med datorer som spelar mot varandra. Fyra människor har inte provat. Startplats 3 vinner fortfarande ungefär dubbelt så ofta som de andra: 27 av hundra mot 13 till 15. Utan gäng var det nästan lika snett, med plats 1 sämst.

## Hur starka de är

Hundra strider per rad.

| Gänget (fyra) mot | Vinner |
|---|---|
| Fyra räfsor | 0 |
| Tolv räfsor | 0, och ingen räfsa går hem |
| Fyra högafflar | 0 |
| Två räfsor | 100 |
| Grannens gäng, när ingen stormar | 54 |
| Grannens gäng, när bara de stormar | 100 |

Tidigt lönar det sig alltså att storma, och det är det rådet lär ut. Senare spelar de ingen roll mot en armé. Datorns gäng stormar sällan: i 4 av 20 matcher på normal, 2 av 20 på svår och aldrig på lätt.

**Tre eller fem i stället för fyra:** tre förlorar alltid mot fyra räfsor, och fem vinner 28 av hundra. Fyra är alltså det största gänget som säkert är svagare. Hela matcher med tre och fem hann jag inte mäta.

## Det jag provade och tog bort

- **Fyra räfsor från start**, en vanlig vakt. Nybörjaren vann då 84 av hundra på normal (80 matcher utan platser, före 79,5). Hus gick förlorade lika ofta och lika sent. Men den som gick rakt mot grannen direkt kunde vinna på det. Aron valde platserna i stället, och de som är med nu kan inte ta några hus.
- **Gänget med gubben överallt.** När datorns gäng följde honom hela tiden vann nybörjaren bara 76 av hundra på grannarna. Nu går de med bara till platserna och de små mötena.

## Humöret i snåret

Vakten i hallonsnåret blir trött av hunger och av kafferaster den missar. Det är så det är tänkt, och rådgivaren säger redan till. Kamraterna räknas inte i snåret, så jag har inte ändrat något där.

## Prov

Allt blev noll fel.

- **Utan platser är allt exakt som i `main`:** alla 25 kontrollsummor.
- **På slagfältet är allt exakt som i `main`:** 200 slag, rad för rad.
- Hela testsviten på reglerna som de är nu, och ett test som säger att också tre och fyra gårdar har sina gäng.
- En match med fyra gårdar och platser, slumpklicken i en match, Gårdsboken på datorn och telefonen, två spelare över nätet med platser, och sidorna på datorn.
- Uppdragen (30 vunna, rad för rad som förut), långkörningarna (`NothingGetsStuck` med 14, varuräkningen och sparning mitt i strid med 4), fyra spelare över nätet och slumpklicken i uppdragen. De är körda tidigare i dag, innan gränsen vid minut 30 kom in.

Tabellerna är mätta på reglerna som de är nu, utom raderna i "Felet jag hittade på vägen" och "Hur starka de är".

## Det som återstår

- Ingen människa har spelat med dem än. Mätningarna säger att balansen håller, inte att det är roligt. Det gäller mest med fyra gårdar.
- På Slätten kan de första mötas efter två minuter på normal, om båda går raka vägen. Det går bara att förlora mötet, inte något hus.
- Bilden med allt folk har vuxit med 1,6 MB, eftersom det är åtta nya figurer.
