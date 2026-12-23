# Advice

Sixten (Torpet) eller Major (Storgården) i hörnet. `Advisor.Update(state)` anropas efter varje tick och ger ibland en `Remark`: en varning när ett läge har hållit i sig i 20 sekunder (en som ger upp sägs direkt), och annars en pratbubbla var tredje minut. Då upprepas det viktigaste läget som fortfarande gäller, eller så kommer pratet om det är påslaget. Pratet kan slås av med `Chatter`, varningarna inte.

Råden (`Lesson`) går steg för steg genom ett uppdrag eller, från `"match"`, början av en vanlig match. `Current` är rådet som är sagt men inte följt; gränssnittet låter det stå kvar och ringar in det som rådet handlar om. Ett råd som har sagts två gånger släpper fram nästa. Utöver villkoren i uppdragen finns `stig_till` (husets dörr hänger ihop med ett förråd, se `Roads`) `rekryter` (så många som har kallats in sammanlagt), `valt` (ett hus är ställt på varan), `turas_om` (ett hus av slaget turas om mellan sina recept) och `rustade` (rådet kommer först när så många soldater har fått utrustning, av vilket slag som helst).

Varningarna: inget kafferep, tomt bord, folk nära att ge upp, någon gav upp, lite kaffe på lördagen, en byggnad utan arbetare där ingen med yrket finns, inga bärare, bärare som inte hinner, alla förråd fulla, inga sängar när någon står i kö i Lillstugan, och en Lillstuga som saknar kaffe eller verktyg som ingen köper. En varning som inte går att göra något åt, för att huset är låst i uppdraget, sägs inte. Samma varning kommer högst var tredje minut.

Replikerna står i `data/radgivare.json`. Rådgivaren läser bara tillståndet och är inte en del av det, så den finns inte i `Hash()` eller i sparfilen. Vad den har sagt minns den ändå efter en laddning: den lyssnar medan reprisen spelas upp (`Replay.Play` med `afterTick`).
