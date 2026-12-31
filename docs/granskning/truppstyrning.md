# Hur trupperna känns att styra

31 december 2026. Arons bror sade inget bestämt om 0.9.1, mer att det kändes svårt att styra och kontrollera trupperna. Det här är en halvtimmes match mot datorn på lätt (`--karta=grannarna --snabbstart`, dubbel fart) med mus och tangenter, och mätningar i simuleringen. Matchen började alltså med en färdig gård och inte från en tom.

## Svaren

| Fråga | Svar |
| --- | --- |
| Hur länge dröjer det innan en grupp rör sig? | En tiondels sekund. Alla går samtidigt, också tre grupper med tjugo i varje och när de ska vända. |
| Syns det var man klickade? | För dåligt. **Rättat:** krysset var 13 punkter brett på slagfältens avstånd och borta efter en dryg sekund. |
| Syns det vart de är på väg? | Nej. **Rättat:** ett kryss för varje vald grupp tills den är framme, och ett rött hos den som anfalls (`truppstyrning/vart_de_gar.jpg`, före till vänster och efter till höger). |
| Gör de det man väntar sig när de kommer fram? | Oftast. De slåss med den som står inom sex rutor och låter den som står längre bort vara. Flera grupper hamnade i en hög där det var trångt. **Rättat** (`truppstyrning/bredvid_varandra.jpg`). |
| Syns det vad som är valt? | Ja: ringar under folket, rutan i listan och en ring på minikartan. |
| Ser man egna och grannens på minikartan? | Ja, röda prickar och svarta kryss, och flaggor för grupperna. |
| Vet man när något händer utanför bild? | Ja: berättaren säger till, stället ringas in på minikartan och R går dit. |
| Syns det att en grupp är för hungrig för att slåss? | För sent. I snåret gick tretton man hem utan att grannen förlorade någon. De två största grupperna som var kvar mitt i striden hade 32 och 20 procents humör, och skylten sade bara att kaffet hade uteblivit. **Rättat:** röd ram i listan, skylt också i strid och svar på en anfallsorder (`truppstyrning/hungern.jpg`). |
| Syns det vilka tangenter som finns? | Bara när man pekade på en knapp. **Rättat:** bokstaven står på knappen (`truppstyrning/bokstaver.jpg`). |
| Går det att beställa soldater mitt i en strid? | Bara om man lämnade den, för logen gick bara att öppna på kartan. **Rättat:** en knapp i arméfliken (`truppstyrning/logen.jpg`, och i `truppstyrning/logen_115.jpg` 1280×720 till vänster och 115 % till höger, med lappen Paus under berättarens rad). |
| Syns det att en grupp är låst i strid? | Nej. Den sade bara I strid, och ett klick gav ett kryss som ingen gick till. **Rättat** (`truppstyrning/last_i_narstrid.jpg`: före, efter, och när ingen kan gå). |

## Kvar i vyn

- Med en grupp vald och fönstret 720 högt syns bara ungefär två rader av listan över grupper.
- Grupper som skickas dit där egna redan står blandas med dem. Platserna räknas bara mellan dem som får samma order.
- R visar stället men säger inte vilken grupp som är där.
- Står två grupper tätt kan den enas skylt täcka den andras siffra.
- Siffrorna följer inte med i sparfilen.

## Det som kräver en regeländring

Ett förslag per rad. Det första är löst på ett annat sätt, med en egen order (Reträtt), och det andra är gjort som det står (båda i `docs/beslut.md`, 31 december 2026). De andra är inte gjorda.

- **Det går knappt att dra sig ur en strid.** Tio krattor mot tio krattor som får order att gå därifrån två, sex eller tolv sekunder in: tre av tio kommer undan. Mot högafflar en eller ingen efter sex sekunder. Förslag: den som har fått order att gå får inga slag i ryggen de första två sekunderna.
- **Den som skjuter går inte sin väg** så länge en fiende är inom skotthåll. Av 400 slangbellor som fick order att gå gick ingen. Förslag: en order att gå gäller på en gång för den som inte har någon intill sig.
- **En grupp står still bredvid en annan grupps strid.** Förslag: en grupp utan order hjälper en egen grupp som slåss inom sex rutor.
- **Slangbellorna går hem över hela kartan när de har skjutit slut** och skiljs från dem de är sparade med. Förslag: de ställer sig bakom gruppen de kom med och går hem först när spelaren säger till.
