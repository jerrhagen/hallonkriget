# Tillägget till filmerna (väntar)

Algots vedmangel, dansbanan i skymningen och Holgers visselpipa. Arket är `docs/granskning/filmens-utsnitt/5-tillagget.jpg`. Scenerna (`game/Scenes/Stridsprov.Film.Gubbarna.cs`) och de fyra tagningarna ligger på plats. Kvar är klippningen, som väntar på om platserna är på från början:

1. `python3 docs/trailer/tillagget/klippning.py` klipper in dem i `huvudfilm.json` och `kort.json`. Är platserna av från början körs det med `--utan-dansbanan`, och resten är detsamma.
2. Ta bort den här mappen, och spela in.
