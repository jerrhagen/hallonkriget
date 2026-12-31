# Kriget börjar tidigare: gubbens kamrater

31 december 2026, grenen `claude/tidigt-krig`. Ett försök: det går in bara om Aron säger ja.

## Kort svar

**Det håller för två gårdar. Med fyra datorer finns en nackdel att ta ställning till.** Algot och Holger har fyra kamrater var från start: **Kortlaget** på Torpet och **Jaktlaget** på Storgården. Den som skickar dem till en plats med gubben får på normal sitt första slagsmål efter några minuter i stället för nästan en halvtimme. Den låtsade nybörjaren vinner ungefär lika ofta som förut och förlorar aldrig ett hus före minut 20.

Nackdelen: på **Hallonbacken**, med fyra datorer mot varandra, är fler matcher oavgjorda efter två timmar än förut, 39 av hundra mot 25. Mer om det längre ner.

Gänget följer valet **Platser**. Utan platser är spelet exakt som förut.

![Överst Kortlaget, underst Jaktlaget](bilder/kortlaget_och_jaktlaget.jpg)

## Att säga ja eller nej till

1. **Ska det in?** Jag föreslår ja.
2. **Namnen.** Kortlaget och Jaktlaget är förslag. De står i `data/units.json` och nämns i råden, berättarens rader och handboken.
3. **Följa valet Platser?** Så är det byggt. Ett eget val, eller att de alltid är med, är en liten ändring på ett ställe (`GameState.HasGang`).
4. **Hallonbacken.** Tre vägar: ta det som det är, låta gänget bara finnas på kartorna för två (en rad i `GameState.HasGang`, och så ska två råd och en mening i boken ändras), eller låta grenen vänta. Jag föreslår att ta det som det är, för det är mätt med fyra datorer mot varandra. En människa mot tre datorer, eller fyra kompisar, är inte mätt.

## Vad de gör

- Fyra stycken i en grupp, alla med eget utseende och redskap.
- De går, slåss och stormar som andra soldater, men är svagare.
- De räknas inte vid husen: de tar inga, försvarar inga och tar inga tillbaka. De räknas inte i hallonsnåret heller.
- De äter inte, dricker inget kaffe och tar inga sängar. Gårdens resurser från start är oförändrade.
- Den som ger upp vilar hemma, som gubben, och går sedan ut igen. Medan det står fiendesoldater på gården stannar den inne.
- Datorn tar med dem när gubben går till en plats, tills gården har fått sina första soldater. Sedan är de hemma. De skickas aldrig mot en gård.

![Ett möte efter fem minuter på Slätten](bilder/kamraterna_mots.jpg)

## Nybörjaren mot datorn

En låtsad nybörjare som gör som rådgivaren säger. 200 matcher per rad, med platser.

**Vinner, av hundra**

| | Före | Efter |
|---|---|---|
| Grannarna, normal | 91,5 | 90,5 |
| Grannarna, lätt | 97 | 97,5 |
| Slätten, normal | 74 | 79,5 |
| Slätten, lätt | 96 | 97 |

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
| Grannarna, normal | 26 | 25 |
| Grannarna, lätt | 3,5 | 3,5 |
| Slätten, normal | 26 | 18 |
| Slätten, lätt | 0 | 0 |

Aldrig före minut 20, varken före eller efter. Matcherna är lika långa som förut, på två minuter när.

**De små mötena på normal**

| | Grannarna | Slätten |
|---|---|---|
| Möten vid platserna före minut 20 | 2,3 | 3,5 |
| Ett möte varar | 39 s | 35 s |
| Så många är med | 8 | 6 |
| Så många går hem | 4 | 3 |
| Vimplar hissade före minut 20 | 5,5 | 5,3 |
| Av dem i stället för grannens | 1,5 | 1,4 |

Före ändringen på grannarna (40 matcher): 1,5 möten, två gubbar i varje, och 0,1 vimplar som bytte ägare.

## Dator mot dator

Normal mot normal, 200 matcher per karta, med platser. Kravet: 45–55, eller inte sämre än förut.

**Torpet vinner, av hundra**

| | Före | Efter |
|---|---|---|
| Grannarna | 51,5 | 48,5 |
| Slätten | 59,5 | 51 |
| Skogstjärnen | 44,5 | 51,5 |
| Myrbacken | 49 | 52,5 |

**Startplats 1 vinner, av hundra**

| | Före | Efter |
|---|---|---|
| Grannarna | 56 | 61,5 |
| Slätten | 41 | 48 |
| Skogstjärnen | 53,5 | 48,5 |
| Myrbacken | 51 | 48,5 |

Startplatsen på Grannarna såg sned ut, så jag körde 400 matcher till med nya frön: där vann startplats 1 52,3 av hundra. Alla 600 tillsammans ger 55,4. Före var det 53,3 på 800 matcher. Skillnaden är inte större än slumpen.

**Matchens längd, och första slaget i hälften av matcherna**

| | Längd | Före | Efter |
|---|---|---|---|
| Grannarna | 61 → 65 min | 39:16 | 8:47 |
| Slätten | 61 → 64 min | 41:14 | 5:16 |
| Skogstjärnen | 66 → 69 min | 39:13 | 5:11 |
| Myrbacken | 62 → 65 min | 43:12 | 4:12 |

Första slaget kommer före minut 15 i alla matcher, utom på Grannarna där det är 59,5 av hundra.

**Svår mot normal på Slätten:** svår vinner 86 av hundra, på 61 minuter. Så ska det vara. (Före, mätt utan platser: 80.)

**Hallonbacken, fyra datorer**

204 matcher före. Efter är det två mätningar på 204 var, den andra på den slutliga koden, och de säger samma sak.

| Av hundra | Före | Efter, första | Efter, andra |
|---|---|---|---|
| Startplats 1 | 13,2 | 17,2 | 12,3 |
| Startplats 2 | 19,6 | 14,7 | 13,7 |
| Startplats 3 | 23,5 | 18,1 | 25 |
| Startplats 4 | 19,1 | 11,8 | 9,3 |
| Torpet | 35,8 | 30,4 | 29,9 |
| Storgården | 39,7 | 31,4 | 30,4 |
| **Oavgjort efter 120 minuter** | **24,5** | **38,2** | **39,7** |

Lägren är jämna. Startplatserna är inte det: plats 3 vinner ungefär dubbelt så ofta som plats 4. Före var det plats 1 som låg sämst, med ungefär lika stort avstånd till plats 3.

Det oavgjorda har ökat mer än slumpen kan förklara. Utan platser var det 28,9 före. Oavgjort betyder att mätningen slutar efter två timmar, inte att spelet gör det. De matcher som avgörs är lika långa som förut, 89 minuter.

## Felet jag hittade på vägen

I min första version var gänget med hela matchen, och mellan datorer märktes det sent. På Grannarna blev matcherna sex minuter längre, och på Hallonbacken slutade 46 av hundra oavgjort i stället för 25. Jag trodde först att det var för att de räknades som försvarare vid husen, men det hjälpte inte att ta bort det. Då stängde jag av en sak i taget (200 matcher på Grannarna per rad):

| | Avgörs med förråden, av hundra | Längd |
|---|---|---|
| Före, utan gäng | 59 | 61 min |
| Första versionen | 41 | 67 min |
| Räknas inte vid husen | 41,5 | 67 min |
| Lockar inte fram gubbarnas egenskaper | 41 | 67 min |
| Försvinner vid minut 30 | 50,5 | 63 min |
| Datorns stannar hemma när armén finns | 44 | 65 min |
| Och går inte ut mitt i ett anfall | 47,5 | 65 min |

De fyra sista raderna har också regeln om husen, och den allra sista är den som är byggd. Det var alltså mest det sena gänget som störde, inte de tidiga mötena. Med de här reglerna sjönk det oavgjorda på Hallonbacken från 46 till 39 av hundra, men inte ända ner till 25.

Matcherna avgörs också oftare vid snåret än förut. På Grannarna avgörs 48 av hundra med förråden (600 matcher), mot 57 före (800 matcher), och de är tre minuter längre. Den sista biten har jag ingen säker förklaring till.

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

Allt blev noll fel. Reglerna är provade hopslagna med `main` från klockan 09.44 (UTC); det som har kommit in sedan dess rör inte `sim/`, `net/` eller `data/`.

- Hela testsviten: 1 821 tester, och 149 för nätet.
- Utan platser: alla 25 kontrollsummor är lika med `main`, och alla 30 uppdrag är vunna på samma sätt rad för rad.
- `main` slogs ihop en gång till sent, och en del prov är från strax före den hopslagningen: långkörningarna (`NothingGetsStuck` med 14, varuräkningen och sparning mitt i strid med 4), fyra spelare över nätet och slumpklicken i uppdragen (10 000 steg).
- Två spelare över nätet med platser, och slumpklicken i en match och på sidorna, på datorn och telefonen, och hela Gårdsboken: gröna före den hopslagningen, och körs om på den slutliga koden just nu.

Mätningarna i tabellerna är gjorda strax före de sista hopslagningarna. De ändringarna (gränsfall i striden och reträtten, som datorn inte använder) bör inte flytta talen, men tabellerna är inte körda om.

## Det som återstår

- Ingen människa har spelat med dem än. Mätningarna säger att balansen mellan två gårdar håller, inte att det är roligt.
- På Slätten kan de första mötas efter två minuter på normal, om båda går raka vägen. Det går bara att förlora mötet, inte något hus.
- Bilden med allt folk har vuxit med 1,6 MB, eftersom det är åtta nya figurer.
