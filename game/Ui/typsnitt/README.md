# Typsnitten

Fyra familjer ur Google Fonts arkiv (`github.com/google/fonts`, mappen `ofl/`), oförändrade. Alla har SIL Open Font License 1.1; licensen ligger bredvid och följer med i paketens `Licenser.txt` (`tools/exportera.py`). De nämns längst ner i Inställningar (`Style.FontCredits`).

| Fil | Familj | Används till |
| --- | --- | --- |
| `AlegreyaSans-Medium.ttf`, `AlegreyaSans-Bold.ttf` | Alegreya Sans | Allt i gränssnittet: knappar, tal, förklaringar. Siffrorna är lika breda och lika höga (`tnum`, `lnum`) |
| `Alegreya.ttf` (400–900) | Alegreya | Rubriker, berättaren, rådgivaren, uppdragens texter, slutscenen, tidningen |
| `Alegreya-Italic.ttf` (400–900) | Alegreya, kursiv | Datum, bildtexter och underskrifter i kampanjens bok och tidningen |
| `CourierPrime-Regular.ttf` | Courier Prime | Rapporter från fronten: loggen och raderna om en strid |
| `Caveat.ttf` (400–700) | Caveat | Det som är skrivet för hand: dagboken, brevet, lappar |

De införs på ett enda ställe, `Style.Build()`. Annan kod säger vilket slag av text det är (`Style.Story`, `Style.Report`, `Style.Hand`; kampanjens bok går genom `Typeface`, som hämtar sina härifrån) och aldrig vilket typsnitt.
