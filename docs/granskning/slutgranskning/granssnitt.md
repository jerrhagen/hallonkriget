# Slutgranskningen: gränssnittet (31 december 2026)

Allt i `game/Ui/` som spelaren ser och trycker på, på datorn först (1280×720, 1920×1080 och `--storlek=115`), sedan telefonen och plattan. Ungefär 200 skärmbilder, tagna medan spelet spelades klick för klick med `tools/spela.py`.

**Inget av det som hittades går att fastna i eller hindrar någon från att spela.** Fem saker är rättade. Resten står här, med det värsta först, så att det går att ta upp senare.

Så här läses kommandona: `spel` är `$GODOT --path game --resolution 1280x720 --`, och stegen efter `→` skrivs till spelet med `python tools/spela.py "steg" bild.png`.

## Rättat

### 1. Dagboken gick inte att stänga med Escape (stör)

Efter en match, på sidan Dagboken, hände ingenting när man tryckte Escape, och inte på telefonen heller, där bakåtsvepet är Escape. Statistiken bredvid gick att stänga så. Knappen Tillbaka fungerade hela tiden, så ingen satt fast. Escape går nu till slutscenen från båda (`EndScene.PutAwayPage`).

`spel --karta=grannarna --spola=80 --dator --slut=vinst` → `v30;knapp:Dagboken;v10;Escape;v5`

![Före och efter Escape](bilder/dagboken_escape.jpg)

### 2. På plattan syntes en halv rad av armélistan när en grupp var vald (stör)

Orderknapparna är högre med fingrar. Listan fick det som blev över, och det var mindre än en rad. Nu rullar Välj alla och Fälla med listan när en grupp är vald, som de redan gjorde på telefonen (`ArmyPage`, `endsList`). Datorn är som förut.

`$GODOT --path game --resolution 1920x1200 -- --karta=grannarna --spola=45 --dator --surfplatta` → `F4;v5;f150,560;v10`

![Plattan före och efter](bilder/armelistan_platta.jpg)

### 3. Rutan "Vad som har hänt" låg över listan (skönhetsfel)

Den som tryckte på knappen med tidningen fick knappens egen förklaring ovanpå listan som fälldes ut. Den läggs nu undan.

`spel --karta=grannarna --spola=40 --dator` → `p700,30;v20;700,30;v5`

![Före och efter](bilder/vad_som_har_hant.jpg)

### 4. B på ett slagfält slog upp Stugan (skönhetsfel)

Där finns inga hus. Den som inte har läst något i boken än börjar nu under Armé. Den som har det kommer som förut till sidan där boken stängdes.

`spel --karta=slagfaltet` → `v5;B;v5`

### 5. "Bara det man ser" gick ut i knappens ram i Nytt spel (skönhetsfel)

Knappen är fjorton enheter bredare, och den bredvid lika mycket smalare. Platserna rakt ovanför delas likadant, så att de står i linje. Telefonen är som förut.

`spel --meny=nytt`

![Före och efter](bilder/knappen_sikt.jpg)

## Inte rättat

### 6. Spelet kan krascha när det stängs strax efter att man har bläddrat igenom hela Gårdsboken (stör, fanns redan)

Hittades av bokprovet på telefonen: provet blir klart med 0 för breda sidor, och sedan dör spelet när det avslutas (kod 134 eller 139, ibland med `!rc_owner`). Inget sparat är med i det, för allt spelaren gör är över då.

| Avslut | Kraschade |
| --- | --- |
| Bokprovet på telefonen, utan fönster, på **main** | 5 av 12 |
| Samma på den här grenen | 7 av 12 |
| Samma på grenen, en omgång till | 5 av 8 |
| Samma, men en väntan på 60 bildrutor före avslutet | 1 av 8 |
| Samma, med fönster | 1 av 8 |
| Telefonen med boken framme men utan att bläddra | 0 av 8 |
| Telefonen, en match utan boken | 0 av 10 |
| Bokprovet på datorn | 0 av 10 |
| En match på datorn | 0 av 10 |

Fanns på main före grenen, och med så få körningar går 5 av 12 och 7 av 12 inte att skilja åt. I loggen står hundratals `Leaked unsafe reference to object: <ArrayMesh…>` när det händer, och aldrig annars. **Det troliga, inte visat:** boken har just kastat 158 sidor, och .NET städar fortfarande undan dem på sin egen tråd när motorn stänger ner. En vanlig spelare hinner knappast dit. Rättningen hör hemma i avslutet (`Spel.cs`) och ska provas som i `docs/granskning/stabilitet.md`, minst tolv körningar åt gången, så den gjordes inte sista dagen.

`$GODOT --headless --path game --fixed-fps 10 --resolution 2424x1080 -- --karta=grannarna --telefon --bok=stugan --klicka="v5;bokprov;slut"; echo $?`

### 7. Listan över grupperna är kort också på datorn när en grupp är vald (stör)

I ett vanligt fönster syns två rader, och med Algot vald en och en halv, för Sixtens rad, orderna, egenskaperna och fällan tar resten. Tab, siffrorna och klick på kartan går runt det. Samma ändring som på plattan ger en rad till: `endsList = chosen.Count > 0` i `ArmyPage.Build` (räknat på fällans höjd, inte provat). Att fällan ligger längst ner på datorn är ett beslut i `docs/beslut.md`, så det är Arons sak.

`spel --karta=grannarna --spola=60 --dator --platser` → `F4;v5;Tab`

![En grupp och Algot valda](bilder/armelistan.jpg)

### 8. Ordmellanrummen blir smala i vissa storlekar (skönhetsfel)

"Allt syns" ser nästan ut som ett ord, och "Sitter på trappan. Det är" likadant. Syns mest i den lilla texten och med `--storlek=115`. Troligen avrundas teckenbredderna till hela punkter. Det sitter i typsnittens inställningar i `Style.cs` och rör all text i spelet, så varje sida måste ses om efteråt.

`$GODOT --path game --resolution 1920x1080 -- --meny=nytt --storlek=115`

![Nytt spel vid 115](bilder/ordmellanrum.jpg)

### 9. Sixtens rad klipps på platta och telefon (skönhetsfel)

"Sitter vid Bärplockarstugan. Har…" i arméfliken. Raden är smalare där, för den står i linje med grupperna bakom deras kryssrutor. På datorn får samma text plats.

`$GODOT --path game --resolution 2424x1080 -- --karta=grannarna --spola=45 --dator --telefon` → `F4;v5`

### 10. Småsaker

- **I ett textfält tar det två Escape** att stänga Flera spelare: det första släpper fältet. Likadant på dator och telefon.
- **F12 slår av och på papperets struktur** (`Gard.cs`). En provtangent som finns kvar och inte står i listan över tangenter.
- **Procenten i en stapel på Hela gården kan bli 101** av avrundning (47, 42 och 12).
- **Stilregeln:** Nytt spel säger "Grannen anfaller när han har folk nog." Texterna ägs av en annan session, så den är inte ändrad.

## Ser ut som fel men är det inte

- **"Räkningen har just börjat" och 100 % på alla rader** i Hela gården efter `--spola`: räkningen börjar när gränssnittet kopplas på, och spolningen går utan det.
- **Dagboken säger 65 minuter och slutscenen en vecka och två dagar** i kommandot under punkt 1: `--spola=80` spolar femton minuter förbi vinsten. I en vanlig match står allt still när den är avgjord.
- **Escape stänger inte lobbyn.** Det är med flit, för där sitter fler och väntar. Man går med Lämna.
- **Q med en grupp vald** tar fram stigen utan att något syns i arméfliken. Muspekaren blir en spade.
- **Hus som står still visar högst fem** (`Bottlenecks.Most`).

## Genomgånget utan anmärkning

- **Menyn:** huvudmenyn, Nytt spel med alla kartor (också `valprov`), Ladda och Repriser (tomma och med innehåll), Flera spelare, lobbyn som värd och gäst (välja, Klar), kartbordet, journalfilmen, inställningarna, också med Stor och Större.
- **Matchen:** flikarna Bygg, Förråd, Folk och Armé för båda lägren, verktygen och ett hus som inte går att ställa ut, spelmenyn, loggen, Hela gården (tre flikar), Hus som står still, fyra gårdar, två lag, platserna och Bara det man ser.
- **Husen:** Stugan, Mangårdsbyggnaden, Smedjan, Snickarboden, Vedboden, Bagarstugan, Kvarnen, Rosteriet, Ladugården, Boden, Logen, Lillstugan, Lanthandeln, grannens stuga och bod.
- **Personerna:** en bärare, en kokerska, Algot.
- **Trupperna:** ett drag över sex grupper, Ctrl och siffra, siffran två gånger, Tab, skift och Tab, R och T. Tangenterna i förklaringarna jämfördes med koden och stämmer.
- **Slagfältet och Stora slaget:** arméfliken, boken, loggen och slutet.
- **Böckerna:** Gårdsbokens alla sidor (`bokprov` på datorn i 100 och 115 och på telefonen, 0 för breda), bilderboken, tidningen och epilogens första sida.
- **Slutet:** vinst, förlust, ute medan de andra spelar vidare, dagboken, statistiken, sidan efter ett uppdrag, en repris.
- **Telefonen:** huvudmenyn, Nytt spel, inställningarna, flikarna, Lanthandeln, Logen, Stugan, boken, Hela gården, Hus som står still, slutscenen, dagboken, Slagfältet.
- **Plattan:** flikarna, Lanthandeln, Logen, Hela gården.

**Inte sett i bild:** en pågående match mot andra (chatten, pausen, Lämna matchen), epilogens sidor 2 till 4, och varje hus och yrke för sig. Slumpklicken och `sidor` går igenom en del av det, men de letar efter fel och kraschar, inte efter fula sidor.
