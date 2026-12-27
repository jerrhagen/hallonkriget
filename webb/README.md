# Webbsidan

En sida där vem som helst kan se filmen om spelet och hämta det: [jerrhagen.github.io/hallonkriget](https://jerrhagen.github.io/hallonkriget/). Vanlig html och css, inget ramverk, och inget hämtas från andra servrar. Den ligger inte i `game/` och följer inte med i spelets paket.

| Fil | Vad |
| --- | --- |
| `index.html` | All text. En bit mellan `<!--om utgåva-->` och `<!--slut-->` är med när det stämmer, och `{version}` och de andra orden fylls i av `bygg.py` |
| `stil.css` | Utseendet: spelets papper, knappar och typsnitt |
| `sida.js` | Lägger filen för besökarens apparat först och fäller ut hur man startar den. Utan JavaScript syns allt |
| `bygg.py` | Bygger sidan till en mapp, med den senaste utgåvans länkar |
| `bilder.py`, `bilder/` | Bilderna, och skriptet som gör dem ur spelet |
| `prov.js` | Går igenom sidan i Chromium som en besökare |

```
python3 webb/bygg.py /tmp/sida --visa     # bygger och visar den på http://localhost:8000
node webb/prov.js                         # alla kontroller, omkring tjugo sekunder (--bilder mapp: sidan i bild)
```

## Så läggs den ut

Flödet `.github/workflows/webbsidan.yml` bygger och lägger ut sidan när något den byggs av ändras i main, och när en utgåva publiceras, ändras eller tas bort. I repots inställningar, under Pages, ska källan vara GitHub Actions.

### Gick det?

Titta på den senaste körningen under [Actions, Webbsidan](https://github.com/jerrhagen/hallonkriget/actions/workflows/webbsidan.yml), eller `gh api "repos/jerrhagen/hallonkriget/actions/workflows/webbsidan.yml/runs?per_page=1"`. Den har tre jobb i följd:

| Jobb | Grönt betyder | Rött betyder |
| --- | --- | --- |
| `bygg` | Sidan är byggd. På körningens sida står vilken utgåva den fick, och om filmen är med | Skälet står i rött överst. Den förra sidan ligger kvar |
| `lagg-ut` | GitHub har tagit emot den | Pages är avslaget, eller så krånglar GitHub. Den förra sidan ligger kvar. Tryck på Re-run failed jobs |
| `kontroll` | Varje fil är hämtad från den riktiga adressen och är densamma som den byggda | Något annat ligger ute än det som byggdes. Loggen säger vilka filer |

När en utgåva publiceras kommer två körningar: en som bara startar den andra (jobbet `utgava`), och en på main med de tre jobben. En webbläsare kan visa den gamla sidan i upp till tio minuter. Ladda om om den gör det.

## Byta filmen

Sidan har en enda film. Vilken det är står i `FILM` överst i `bygg.py`: filen i repot, och hur lång den är. Så länge där står `None` visar sidan en bild ur spelet i stället. När filmen är klar:

```
FILM = (ROOT / "docs/trailer/utkast.mp4", "2 minuter och 50 sekunder")
```

Filmen ligger alltså kvar i `docs/trailer/` och kopieras vid bygget. Spelas den in igen följer sidan med av sig själv; bara längden skrivs om. Den ska vara mp4 med H.264 och AAC, så att den går på alla telefoner, och ha registret först i filen (`-movflags +faststart`), så att den börjar innan allt är hämtat.
