# Tillägget till filmerna (väntar)

Algots vedmangel, dansbanan i skymningen och Holgers visselpipa. Arket är `docs/granskning/filmens-utsnitt/5-tillagget.jpg`. Scenerna bygger på platserna och gubbarnas egenskaper, som ännu inte ligger i main, så de ligger här som en lapp. När de har kommit dit:

1. Slå ihop main i grenen.
2. `git apply -3 docs/trailer/tillagget/scener.patch` lägger in scenerna (`Stridsprov.Film.Gubbarna.cs`) och de tre tagningarna.
3. `python3 docs/trailer/tillagget/klippning.py` klipper in dem i `huvudfilm.json` och `kort.json`. Med `--utan-dansbanan` utgår dansbanan, och resten är detsamma.
4. Ta bort den här mappen.

Provat mot `claude/f54-bild-och-ljud` 29933fd3, `claude/f54-panelen` f4c33002 och `claude/f54-kartorna` f9b1cebf ihop. Egenskapens id är `vedslungan` också sedan namnet har bytts till Vedmangeln.
