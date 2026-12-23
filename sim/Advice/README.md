# Advice

Sixten (Torpet) eller Major (Storgården) i hörnet. `Advisor.Update(state)` anropas efter varje tick och ger ibland en `Remark`: en varning när ett läge har hållit i sig i 20 sekunder (en som ger upp sägs direkt), och annars en pratbubbla var tredje minut. Då sägs det viktigaste läget som fortfarande gäller en gång till, eller så kommer pratet om det är påslaget. Pratet kan slås av med `Chatter`, varningarna inte.

Råden (`Lesson`) går steg för steg genom ett uppdrag eller, från `"match"`, början av en vanlig match. `Current` är rådet som är sagt men inte följt; gränssnittet låter det stå kvar och ringar in det som rådet handlar om. Ett råd sägs två gånger, med en och en halv minut emellan, och sedan inte mer (`MostTimes`). Då är det bara inringat (`HasSaidEnough`), och ett klick på rådgivaren säger det igen. Utöver villkoren i uppdragen finns `stig_till` (husets dörr hänger ihop med ett förråd, se `Roads`) `rekryter` (så många som har kallats in sammanlagt), `valt` (ett hus är ställt på varan), `turas_om` (ett hus av slaget turas om mellan sina recept) och `rustade` (rådet kommer först när så många soldater har fått utrustning, av vilket slag som helst). `start` (`vanlig` eller `snabb`) gör att ett råd bara sägs i en match som började så.

Varningarna: inget kafferep, tomt bord, folk nära att ge upp, någon gav upp, lite kaffe på lördagen, en byggnad utan arbetare där ingen med yrket finns, inga bärare, bärare som inte hinner, alla förråd fulla, inga sängar när någon står i kö i Lillstugan, och en Lillstuga som saknar kaffe eller verktyg som ingen köper. En varning som inte går att göra något åt, för att huset är låst i uppdraget, sägs inte. Samma varning kommer högst var tredje minut och högst två gånger, tills läget har varit borta i tre minuter.

**Snåret.** `ThicketWatch` säger när hallonsnåret byter ägare och när någon har halva tiden, tre minuter och en minut kvar. Rådgivaren säger till vid fyra minuter (`ThicketFalls`).

**Striden.** `Lookout` håller utkik: den varslar när en grannes armé lämnar sin gård på väg hit, och när den går mot ett visst hus. Berättaren, ringen på minikartan och rådgivaren använder samma. Den ser bara det som är på väg mot den egna gården, också mot människor. Medan en armé är på väg eller någon slåss (`IsWar`) sägs bara det som hör dit: varslet, huset som håller på att falla, och rekryterna och utrustningen som står i logen. Råden och de andra varningarna väntar tills det är över.

Det sägs också till när ett eget hus, eget folk eller hela gården är instängt (`GameState.ShutIn`).

Replikerna står i `data/radgivare.json`. Rådgivaren läser bara tillståndet och är inte en del av det, så den finns inte i `Hash()` eller i sparfilen. Vad den har sagt minns den ändå efter en laddning: den lyssnar medan reprisen spelas upp (`Replay.Play` med `afterTick`).
