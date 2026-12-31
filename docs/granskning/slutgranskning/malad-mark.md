# Den målade marken

31 december 2026. Marken i bild målas en gång och läses sedan, i stället för att räknas ut på nytt i varje punkt i varje bildruta. Det är för barnens platta (Lenovo Tab P11 Plus, 2000 × 1200), där menyn går i åtta bilder i sekunden, en match i sex till sju och tom äng i nio till tio.

**Bilden är densamma, och marken kostar mindre än hälften här.** Det är på för platta och telefon och av på datorn, tills någon har mätt på en riktig dator. **Hur mycket det ger på plattan är inte mätt.** Det går bara att göra på den.

## Vad en punkt kostar

Läsningar ur bilder för en punkt gräs i torrt väder, räknade ur skuggaren (`mark.gdshader`):

| Vad | Förut | Nu | Ändras det av sig självt? |
|---|---|---|---|
| Markens fält: äng, skog, myr, väg, stig, gårdsplan | 22 | 0 | Bara när marken ändras |
| Brus som river upp kanter och ger stora skiftningar | 5 | 0 | Aldrig. Läses i byn och i väta, där det behövs |
| Pigmenten: gräs, jord, grus, berg | 1–2 | 0 | Aldrig |
| Kullarnas form | 4 | 1 | Aldrig. Ligger färdigutjämnad i en egen bild |
| Klockans ton | 1 | 1 | Klockan |
| Slagskuggor, moln, dis och lampsken | 10 | 6, i en skugga 10 | Hela tiden |
| Byn som går genom gräset | 1 | 1 | Vinden |
| Det målade | 0 | 2 | |
| **Tillsammans** | **ungefär 45** | **ungefär 11, i en skugga 15** | |

Antalet punkter är detsamma. Det är vad var och en kostar som har ändrats.

## Vägen

`game/View/PaintedGround.cs` målar det som bara beror på kartan och zoomen i två ytor (`SubViewport`): färgen, och maskerna som ljuset behöver. En tredje yta, för pölar och dis, finns bara när det är blött eller disigt. Sedan läser skuggaren ytorna och lägger på ljus, skuggor, by och väder som förut.

- **Skärmens egna punkter.** En punkt i ytan är en punkt på skärmen, så inget förstoras och inget blir suddigt.
- **Rutor om 128 punkter som går runt.** När kartan flyttas målas bara remsan som kommer in.
- **Den gamla vägen är reserven.** En ruta som inte är målad ritas med dagens skuggare i samma bildruta. Det finns aldrig en tom eller gammal ruta att se.
- **Medan zoomen rör sig** räknas allt som förut. När den har stått still i två bildrutor målas en fjärdedel av bilden åt gången, mitten först.
- **Vattnet räknas i varje bildruta**, men bara i de fyrkanter av nätet där det finns vatten i närheten.
- **En enda skuggare.** Alla utföranden är `mark.gdshader` med olika ord påslagna, så en ändring av marken gäller i alla.

För att punkterna ska stämma rastar kartan på hela skärmpunkter medan den flyttas. Den kan också bli stående så när den har stannat: allt på kartan ligger då upp till en halv skärmpunkt från där kameran egentligen står, tills zoomen ändras. En kamera som inte har rört sig sedan målningen flyttas inte alls.

### När den inte går

Det målade visas inte förrän det har klarat ett prov. När allt är målat ritas sex bitar om 64 × 64 punkter på båda sätten och jämförs: mitten, en i varje fjärdedel, och en i det som målades sist. När något har målats om görs provet en gång till. Loggen säger `Den målade marken provad: skiljer 0,17 av 255 i snitt på 6 ställen …`.

Skiljer någon av bitarna mer än 3 i snitt, eller går något sönder, tar den gamla vägen över och loggen säger `Den målade marken fungerar inte här (…)`. Det gäller tills spelet startas om, också i nästa match. `--malad-mark=fel` låtsas att det händer.

Provat i 1280 × 720 på grannarna: sju gårdar i följd med `fel` ger ett prov och en rad i loggen, inte sju. Sju gårdar som lämnas mitt i provet lämnar inget kvar i motorn (utan städningen 210 `CanvasItem`). Slås den av medan spelet går lämnar ytorna tillbaka sitt minne, 445 till 426 MB, och bilden blir den gamla vägens till sista punkten.

Den som öppnar gård efter gård har mer i bildminnet tills skräpsamlaren går, som förut: över 24 gårdar som mest 552 MB, och 490 med den gamla vägen. Det växer inte vidare.

## Är bilden densamma?

Ja, så nära att det inte syns i de här bilderna. Talen är steg av 255. Granskaren jämförde fler bilder och hittade enstaka punkter som skiljer 23 till 33, så tabellens största tal är inte ett tak. Med `--malad-mark=nej` är bilden lika med `main` punkt för punkt (provat i en vy av gården och i menyn).

| Prov | Bilder | Störst skillnad | I snitt |
|---|---|---|---|
| Gården på tre avstånd, klockan 2, 6, 12, 21.30 och i regn | 15 | 2 | 0,24–0,46 |
| Vatten och kartans hörn (`skogstjarnen`), samma ljus | 15 | 2 | 0,01–0,09 |
| Tio hus i en backe (`myrbacken`), samma ljus | 10 | 2 | 0,07–0,40 |
| Bara det man ser, i hård vind | 5 | 3 | 0,32–0,42 |
| Molnskugga över allt, i hård vind (`slatten`) | 10 | 7 | 0,32–0,43 |
| Plattans storlek: meny, gård, ny stig, nytt grus, regn, lätta bilder, större gränssnitt | 7 | 6 | 0,18–0,29 |
| Plattan i 2000 × 1128 | 1 | 11, i fem punkter på en rad | 0,25 |
| Telefonen, 2424 × 1080: meny och gård | 2 | 3 | 0,26–0,34 |
| OpenGL ES 3.2, 2000 × 1200: meny, gård, regn, vatten | 4 | 6 | 0,04–0,29 |
| Ihop med Kartans upplösning i Halv, 2/3 och 3/4 | 6 | 8 | 0,18–0,30 |

I ingen av bilderna skiljer så mycket som 0,001 procent av punkterna mer än 2 steg. Resten är avrundning: det målade sparas i 256 steg och räknades förut med decimaler.

![Förut, nu och skillnaden gånger sextio](malad-mark/fore-efter-skillnad.jpg)

Bilderna jämförs med `python3 tools/bildskillnad.py före efter`.

### Medan det rör sig

`--malad-mark=syna` ritar hela bilden på båda sätten, om och om igen medan matchen går, och säger till om något tal skiljer mer än 12:

| Prov | Jämförelser | Marken ändrades | Störst skillnad |
|---|---|---|---|
| Dator mot dator, åtta gånger så fort | 40 | 107 gånger | 9 |
| Ett hus byggs i en backe | 20 | 2 | 3 |
| Ett hus rivs | 40 | 6 | 2 |
| Kameran åker, dygnet går trettio gånger så fort | 40 | 38 | 11 |
| Kameran åker i regn, i udda storlek | 20 | 7 | 6 |

Provet hittar fel: med signalen om ändrad mark bortkopplad larmade det direkt, med 35 000 tal över 12.

### Syns folket och sikten lika bra?

`tools/lasbarhet.py` ger samma tal med och utan. `tools/siktkant.py` ger samma tal, utom tre som skiljer 0,1.

## Vad som får marken att målas om

| Vad som händer | Vem säger till | Vad som målas om |
|---|---|---|
| Stig eller grus läggs eller tas bort, en dörr flyttar stigen | `PathNet.Changed` genom `MarkField.Changed` | Rutorna runt ändringen |
| Hus byggs eller rivs, gårdsplan, åker, upptrampad stigruta, vatten | `MarkField.Changed`, som jämför fälten före och efter | Rutorna runt ändringen |
| Kartan flyttas | `PaintedGround` | Remsan som kommer in |
| Zoomen, fönstret eller ytan byter storlek | `PaintedGround` | Allt i bild |
| Det börjar regna eller blir disigt | `Daylight` | Allt i bild, i den tredje ytan |
| Man kommer tillbaka från ett annat program | Godot | Allt i bild |

Det här målas inte om, för det ligger ovanpå marken och ritas som förut: trampat gräs och hjulspår (`Traces`), allt som växer, skuggan över det ingen ser (`Unseen`), slagskuggor, moln, dis och lampsken, byn i gräset, solens riktning och dygnets färger. Markens höjd ändras aldrig i bild.

## Vad det ger här

Mätt utan grafikkort (llvmpipe), 2000 × 1200 med `--surfplatta`. Tiden för en hel bildruta:

| | Förut | Nu |
|---|---|---|
| Menyn | 195 ms | 74 ms |
| Match, från början | 226 ms | 121 ms |

Tiden att rita, i en stillbild av gården utan gränssnitt:

| | Förut | Nu |
|---|---|---|
| Tom äng, närmaste zoom | 91–95 ms, 7–8 bilder/s | 42–44 ms, 15 bilder/s |
| Gården | 140 ms, 8 bilder/s | 65 ms, 10 bilder/s |

Fyra sekunder med kameran i rörelse, 120 bildrutor med starten borträknad. De är mätta innan målningen delades upp i fjärdedelar:

| | Förut | Nu |
|---|---|---|
| Står still | 20,1 s | 11,1 s |
| Åker långsamt | 19,9 s | 10,5 s |
| Åker tvärs över kartan | 20,8 s | 13,1 s |
| Zoomar hela tiden | 21,7 s | 19,3 s |

Att säga till om en målning tar 0,03–0,12 ms på processorn, och 3–7 ms allra första gången. När kartan dras fort målas 20–37 rutor av 170 i en bildruta. Starten blir ungefär 0,15 s längre på en vanlig karta och 0,3 s på den största.

**Minnet:** 46 MB till i plattans storlek (392 mot 438 MB bilder i mätversionens mätare) och ungefär 25 MB till medan det är blött eller disigt och en halv minut efteråt.

### I Androids emulator

Android 12, 2000 × 1200, OpenGL ES utan grafikkort (Export, körning 52932989318). Talen är ur jobbets logg:

| | Förut | Nu |
|---|---|---|
| Bilder i sekunden, en gård | 0,3 | 0,6 |
| Bilder i minnet | 448 MB | 495 MB |

Provet i spelet gav 0,00–0,24 i snitt och 1 som mest. Gården med och utan den målade marken skilde 0,8, där folket har hunnit gå. Efter hemknappen skilde kartan 10,7 mot strax före. Gjort om här, med samma besked som Android skickar, är det lapparna Paus och Sparat som skiljer: 9,1 med dem, lika mycket med den gamla vägen, och 0,0 under dem.

## Vad som är att vänta på plattan

**En beräkning, ingen mätning.** Den antar att plattan vinner lika stor andel som den här datorn:

| | Arons tal | Väntat |
|---|---|---|
| Menyn | 8 | ungefär 20 |
| Match | 6–7 | ungefär 12 |
| Tom äng, närmaste zoom | 9–10 | 17–20 |

En Mali kan väga läsningar och räkning helt annorlunda, åt båda hållen. Kartans upplösning går ihop med det här, och tillsammans blir det mer.

## Kvar

- **Mätningen på plattan.** Titta efter raden i loggen först: står det att den inte fungerar är det den gamla vägen man mäter. Prova också att nypa.
- **På datorn är den av.** `--malad-mark=ja` slår på den. Mät på ett riktigt grafikkort innan den blir förval där: ett sådant hinner redan med, och då är 46 MB kanske inte värda det.
- **Medan man nyper** går det lika långsamt som förut.
- **Emulatorns bilder** har den här sessionen inte sett. Nätet släppte inte fram till dem. Talen ovan är ur jobbets logg.
- **Lägre precision i skuggaren** (`mediump`) är inte prövat. Den här datorn räknar likadant oavsett, så det går inte att visa här att bilden blir densamma.
- Fem punkter på en rad i 2000 × 1128 skiljer 11 steg. De ligger i den skarpa kanten på en stig och syns inte i fem gångers förstoring. Orsaken är inte utredd.
