# Kriget börjar tidigare: gubbens kamrater

31 december 2026, grenen `claude/tidigt-krig`. Ett försök: det går in bara om Aron säger ja. **Utkast: några mätningar går ännu.**

## Kort svar

**Det håller.** Algot och Holger har fyra kamrater var från start: **Kortlaget** på Torpet och **Jaktlaget** på Storgården. Den som skickar dem till en plats med gubben får sitt första slagsmål efter några minuter i stället för nästan en halvtimme. Den låtsade nybörjaren vinner ungefär lika ofta som förut och förlorar aldrig ett hus före minut 20.

Gänget följer valet **Platser**. Utan platser är spelet exakt som förut.

![Överst Kortlaget, underst Jaktlaget](bilder/kortlaget_och_jaktlaget.jpg)

## Att säga ja eller nej till

1. **Ska det in?** Jag föreslår ja.
2. **Namnen.** Kortlaget och Jaktlaget är förslag. De står i `data/units.json` och nämns i råden, berättarens rader och handboken.
3. **Följa valet Platser?** Så är det byggt. Ett eget val, eller att de alltid är med, är en liten ändring på ett ställe (`GameState.HasGang`).

## Vad de gör

- Fyra stycken i en grupp, alla med eget utseende och redskap.
- De går, slåss och stormar som andra soldater, men är svagare.
- De tar inga av grannens hus och räknas inte i hallonsnåret.
- De äter inte, dricker inget kaffe och tar inga sängar. Gårdens resurser från start är oförändrade.
- Den som ger upp vilar hemma, som gubben, och går sedan ut igen.
- Datorn tar med dem när gubben går till en plats. Annars är de hemma. De skickas aldrig mot en gård.

![Ett möte efter fem minuter på Slätten](bilder/kamraterna_mots.jpg)

## Nybörjaren mot datorn

En låtsad nybörjare som gör som rådgivaren säger. 200 matcher per rad, med platser.

**Vinner, av hundra**

| | Före | Efter |
|---|---|---|
| Grannarna, normal | 91,5 | 89,5 |
| Grannarna, lätt | 97 | 97 |
| Slätten, normal | 74 | 76,5 |
| Slätten, lätt | 96 | 94,5 |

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
| Grannarna, normal | 26 | 29 |
| Grannarna, lätt | 3,5 | 4 |
| Slätten, normal | 26 | 25 |
| Slätten, lätt | 0 | 0 |

Aldrig före minut 20, varken före eller efter. Matcherna är lika långa som förut, på en minut när.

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

Normal mot normal, 200 matcher per karta, med platser. Kravet: 45–55, eller inte sämre än förut.

**Torpet vinner, av hundra**

| | Före | Efter |
|---|---|---|
| Grannarna | 51,5 | 56 |
| Slätten | 59,5 | 58,5 |
| Skogstjärnen | 44,5 | 54,5 |
| Myrbacken | 49 | 50 |

<!-- STORT --> *Mäts ännu, talen kommer här.*

**Startplats 1 vinner, av hundra**

| | Före | Efter |
|---|---|---|
| Grannarna | 56 | 46,5 |
| Slätten | 41 | 50,5 |
| Skogstjärnen | 53,5 | 50,5 |
| Myrbacken | 51 | 51,5 |

**Matchens längd, och första slaget i hälften av matcherna**

| | Längd | Före | Efter |
|---|---|---|---|
| Grannarna | 61 → 67 min | 39:16 | 8:47 |
| Slätten | 61 → 63 min | 41:14 | 5:16 |
| Skogstjärnen | 66 → 69 min | 39:13 | 5:11 |
| Myrbacken | 62 → 66 min | 43:12 | 4:12 |

Första slaget kommer före minut 15 i alla matcher, utom på grannarna där det är 59,5 av hundra.

<!-- SVAR --> *Mäts ännu, talen kommer här.*

<!-- HALLON --> *Mäts ännu, talen kommer här.*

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

<!-- TREFEM --> *Mäts ännu, talen kommer här.*

## Det jag provade och tog bort

- **Fyra räfsor från start**, en vanlig vakt. Nybörjaren vann då 84 av hundra på normal (80 matcher utan platser, före 79,5). Hus gick förlorade lika ofta och lika sent. Men den som gick rakt mot grannen direkt kunde vinna på det. Aron valde platserna i stället, och de som är med nu kan inte ta några hus.
- **Gänget med gubben överallt.** När datorns gäng följde honom hela tiden vann nybörjaren bara 76 av hundra på grannarna. Nu går de med bara till platserna och de små mötena.

## Humöret i snåret

Vakten i hallonsnåret blir trött av hunger och av kafferaster den missar. Det är så det är tänkt, och rådgivaren säger redan till. Kamraterna räknas inte i snåret, så jag har inte ändrat något där.

## Prov

<!-- PROV --> *Mäts ännu, talen kommer här.*

## Det som återstår

- Ingen människa har spelat med dem än. Mätningarna säger att balansen håller, inte att det är roligt.
- På Slätten kan de första mötas efter två minuter på normal, om båda går raka vägen. Det går bara att förlora mötet, inte något hus.
- Bilden med allt folk har vuxit med 1,6 MB, eftersom det är åtta nya figurer.
