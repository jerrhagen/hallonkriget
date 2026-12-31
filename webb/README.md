# Webbsidan

En sida där vem som helst kan se filmen om spelet och hämta det: [jerrhagen.github.io/hallonkriget](https://jerrhagen.github.io/hallonkriget/). Vanlig html och css, inget ramverk, och inget hämtas från andra servrar. Den ligger inte i `game/` och följer inte med i spelets paket.

| Fil | Vad |
| --- | --- |
| `index.html` | All text. En bit mellan `<!--om utgåva-->` och `<!--slut-->` är med när det stämmer, och `{version}` och de andra orden fylls i av `bygg.py` |
| `stil.css` | Utseendet: spelets papper, knappar och typsnitt |
| `sida.js` | Lägger filen för besökarens apparat först och fäller ut hur man startar den. Utan JavaScript syns allt |
| `bygg.py` | Bygger sidan till en mapp, med den senaste utgåvans länkar och det nya i den ur `CHANGELOG.md` |
| `bilder.py`, `bilder/` | Bilderna, och skriptet som gör dem ur spelet och filmen |
| `prov.js` | Går igenom sidan i Chromium som en besökare |

```
python3 webb/bygg.py /tmp/sida --visa     # bygger och visar den på http://localhost:8000
node webb/prov.js                         # alla kontroller, omkring en minut (--bilder mapp: sidan i bild)
```

## Så läggs den ut

Flödet `.github/workflows/webbsidan.yml` bygger och lägger ut sidan när något den byggs av ändras i main, och när en utgåva publiceras, ändras eller tas bort. I repots inställningar, under Pages, ska källan vara GitHub Actions.

### Gick det?

Titta på den senaste körningen under [Actions, Webbsidan](https://github.com/jerrhagen/hallonkriget/actions/workflows/webbsidan.yml), eller `gh api "repos/jerrhagen/hallonkriget/actions/workflows/webbsidan.yml/runs?per_page=1"`. Den har tre jobb i följd:

| Jobb | Grönt betyder | Rött betyder |
| --- | --- | --- |
| `bygg` | Sidan är byggd. På körningens sida står vilken utgåva den fick | Skälet står i rött överst. Den förra sidan ligger kvar |
| `lagg-ut` | GitHub har tagit emot den | Pages är avslaget, eller så krånglar GitHub. Den förra sidan ligger kvar. Tryck på Re-run failed jobs |
| `kontroll` | Varje fil är hämtad från den riktiga adressen och är densamma som den byggda | Något annat ligger ute än det som byggdes. Loggen säger vilka filer |

När en utgåva publiceras kommer två körningar: en som bara startar den andra (jobbet `utgava`), och en på main med de tre jobben. En webbläsare kan visa den gamla sidan i upp till tio minuter. Ladda om om den gör det.

## Vad som är nytt

Under filerna att hämta ligger **Vad som är nytt i version …**, hopfällt från början. Där står avsnittet om den utgivna versionen ur `CHANGELOG.md`, som det är skrivet, och under det de äldre versionerna, var och en hopfälld. Det är vanliga `<details>` och går att läsa utan JavaScript. Ingenting där leder till GitHub: en länk dit, eller till en fil i repot, blir bara sin text.

- **Bara det utgivna syns.** Versionen är taggen på den senaste publicerade utgåvan. En nyare rubrik i `CHANGELOG.md` är inte med i sidan alls. Har filen ingen rubrik för den utgivna blir det ingen lista.
- **Texten är den i main**, inte den vid taggen, för flödet bygger alltid av main. En ändring i bara `CHANGELOG.md` bygger inte om sidan: nästan alltid gäller den en version som inte är utgiven, och listan kommer med när utgåvan publiceras. Har texten om en utgiven version rättats: `gh workflow run webbsidan.yml`.
- **Flödet hämtar bara delar av repot.** Något nytt som `bygg.py` läser ska in i `sparse-checkout` i `webbsidan.yml`. Fattas `CHANGELOG.md` stoppar bygget, och på körningens sida står vilka versioner som kom med.

`python3 webb/bygg.py /tmp/sida --svar svar.json` visar sidan som den blir med en annan utgåva. Filen är det GitHub svarar: `gh api repos/jerrhagen/hallonkriget/releases/latest`, med versionen utbytt.

## Byta filmen

Sidan har en enda film. Vilken det är står i `FILM` överst i `bygg.py`. Den ligger kvar i `docs/trailer/` och kopieras vid bygget, så sidan följer med av sig själv när filmen har gjorts om. Gör då också om bilden som ligger över filmen tills någon startar den: `python3 webb/bilder.py filmen`. Vilken ruta det är står i `FILMRUTAN` i `bilder.py`. Titta på den: ingen skylt mitt i, och inget av det som står i `docs/gomt.md`.

Filmen ska vara mp4 med H.264 och AAC, så att den går på alla telefoner, och ha registret först i filen (`-movflags +faststart`), så att den börjar innan allt är hämtat. `node webb/prov.js` säger till om den inte har det.
