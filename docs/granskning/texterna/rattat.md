# Rättat i texterna (F47, del två)

Genomgång av alla texter i spelet den 26 december 2026: `data/`, texterna i `game/Ui`, `game/Net` och `game/Scenes`, häftet och `CHANGELOG.md`. Här är det som var fel oavsett stil. Tonen är orörd och väntar på Arons val i `stilprov.pdf`.

## Språkfel och syftningsfel

| Var | Förut | Nu |
| --- | --- | --- |
| Gårdsboken, bärare | Det blir aldrig för många. | De blir aldrig för många. |
| Gårdsboken, säd | Mjöl, höns, gäss, svagdricka och surrogat. Det blir aldrig för mycket. | Till mjöl, höns, gäss, svagdricka och surrogat. Det går alltid åt mer. |
| Gårdsboken, brunnen | Ställ den där vattnet behövs. Den hämtas överallt lika bra. | Den går att gräva var som helst. Ställ den nära husen som ska ha vatten. |
| Gårdsboken, ängen | Ängen växer igen och tar aldrig slut. (Att en äng växer igen betyder att den blir skog.) | Gräset växer upp igen och tar aldrig slut. |
| Gårdsboken, kaffepigan | Finns det kaffe över får fienden också. De stannar då och tackar. | Finns det kaffe över bjuds fienden också. Den som har blivit bjuden stannar och tackar. |
| Gårdsboken, försvaret | När en fientlig armé bryter upp … räknar dem. | … räknar hur många de är. |
| Major pratar | Grisar som rids fortare än man tror. | Grisar som rids är snabbare än man tror. |
| Major pratar | Jag vaktade grinden i hela natt. | Jag vaktade grinden hela natten. |
| Sixten, uppdraget Kaffebrist, två rader | tio syfingerborg | tio syfingerborgar |
| Berättaren, stulen sylt | Burken räknas nu där. | Burken räknas nu hos grannen. |
| Berättaren, det katten tar | en kart | stod rätt: Aron har valt *kart*, och resten av spelet säger det nu också |
| Rutan om traktorn | Tål mycket, kör sönder gärdsgårdar, och hus som stänger enda vägen, och skrämmer höns. | Tål mycket och skrämmer höns. Kör sönder gärdsgårdar, och hus som stänger enda vägen. |
| Inställningar, röster | De följer också ljudets volym. (Lät som folket.) | Rösterna följer också ljudets volym. |

## Stämde inte med hur spelet fungerar

| Var | Förut | Nu |
| --- | --- | --- |
| Gårdsboken, Kartorna | Vinsterna per karta från en äldre version av reglerna | Mätningen av regelversion 30 i `docs/beslut.md`: Grannarna 50 och 48, Slätten 52 och 51, Skogstjärnen 52 och 51, Myrbäcken 51 och 49, Hallonbacken 52 och 43 |
| Samma sida | Två matcher av fem på normal och fyra av fem på lätt | Två av tre på normal och nio av tio på lätt. Svårast är Skogstjärnen. |
| Samma sida, och `CHANGELOG.md` | En match tar en dryg timme. | Ungefär en timme, som i menyn. Mätningen säger 60 till 61 minuter. |
| Gårdsboken, smedjan | Syfingerborgar stod som något båda gårdarna gör | Torpet smider också syfingerborgar. |
| Gårdsboken, uppfinnaren | Bygger katapulter | Bygger vedkatapulter och ångpiskor |
| Gårdsboken, vattenbäraren | Vevar upp vatten. Brunnen har ingen vev. | Hissar upp vatten. |
| Gårdsboken, lanthandeln | Lämnar fyra vedträn åt köket | Åt de andra husen |
| Grannens bryggstuga, Sixten | Får folk att gå fortare | Arbeta fortare. Det är svagdrickan som bryggs där om ingen har valt saft. |
| Sixtens och Majors sista råd, och rutan vid grannens bod | Den som inte har något förråd kvar har förlorat. | Den som inte har något förråd kvar, och inga soldater, har förlorat. |
| Sixten, uppdraget Fläskkavalleriet | En dörrvakt som har fikat håller dubbelt så länge. | Den som blir utan på rasten tappar humöret. |
| Kartan Slätten i menyn | Den som hugger måste plantera. Det går inte att välja, skogshuggaren gör det själv. | Skogshuggarna planterar nytt, men en gran tar tid på sig. |

## Kvar efter en ändring, och sade inget

| Var | Borttaget eller kortat |
| --- | --- |
| `CHANGELOG.md`, Kullar | Marken ligger kvar som den låg. Vedtravar, hagar och tvättlinor står på backen där de står. |
| Gårdsboken, Marken | Åkrar, gärdsgårdar och stigar följer marken som den är. |
| Gårdsboken, De första tio minuterna | Lutar marken lägger hantlangarna grunden först. Det står under Marken. |
| Gårdsboken, Kartorna | Kullarna står likadant vid alla gårdar. |
| Gårdsboken, Uppställningen | Tre meningar om att kullar, mörker och regn inte gör något blev en: Kullar, mörker och regn gör ingen skillnad i ett slagsmål, men över berg i dagen kommer ingen. |

## Arons svar samma dag

- **Det heter kart**, inte kårt. Rättat i spelet, handboken, designdokumentet och Produktionskedjor. Varans id var redan `kart`, så sparfiler och repriser är som förut.
- **Undvik hen.** De fyra raderna är omskrivna så att ordet inte behövs, och likaså raden i `CHANGELOG.md` och två i `docs/`.

## Lämnat till del tre

- **Lanthandeln och lanthandeln, Logen och logen.** Husens namn skrivs med stor bokstav ibland. Det görs lika när texterna skrivs om.
