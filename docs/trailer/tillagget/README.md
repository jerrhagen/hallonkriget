# Tillägget till filmerna (väntar)

Algots vedmangel, dansbanan i skymningen och Holgers visselpipa. Arket är `docs/granskning/filmens-utsnitt/5-tillagget.jpg`. Scenerna bygger på gubbarnas egenskaper, som inte ligger i main än (grenen `claude/f54-bild-och-ljud`), så de ligger här som en lapp. När den är sammanslagen:

1. Slå ihop main i grenen.
2. `git apply -3 docs/trailer/tillagget/scener.patch` lägger in scenerna (`Stridsprov.Film.Gubbarna.cs`) och de fyra tagningarna.
3. `python3 docs/trailer/tillagget/klippning.py` klipper in dem i `huvudfilm.json` och `kort.json`. Med `--utan-dansbanan` utgår dansbanan, och resten är detsamma.
4. Ta bort den här mappen.

Mangeln har två håll, åt vänster och åt höger. Därför möts leden från sidan i `film_slaget_mangeln`, som när hönsen och Ångpiskan kommer.

Provat mot `claude/f54-bild-och-ljud` 87b5a472, med mangeln som har en ränna. Lappen går att lägga på main 0ed3c3e2 ihop med den grenen. Egenskapens id är `vedslungan` också sedan namnet har bytts till Vedmangeln.
