# Scouts

Sixten och Major i reglerna (`GameState.Scouts.cs`), en `Scout` per gård. De är inte personer: ingen slår dem, de räknas inte i armén och ingen loop över `People` ser dem. Siffrorna står i `data/humor.json` under `scouts`.

- **Order.** `SendScout` (ruta, och hus eller -1). Den som är skickad går dit, gör sitt och går hem av sig själv: `Going`, `Busy`, `Returning`, `Home`. När den är hemma bestämmer vyn vad den gör (`game/View/Mascots.cs`), och i reglerna ligger den vid dörren.
- **Vägen** väljs så att den inte går förbi grannens dörr, en hund i kedja eller en soldat som står där när ordern ges (`LeadAround`).
- **Katten** tar en vara ur ett utlager, högst en i minuten, sitter på kafferepets bord så att ingen äter, eller hämtar det som ligger på marken. Förråden är låsta.
- **Hunden** skrämmer pysslingar och höns, biter andra som arbetar, och hämtar hundarna ur de egna kojorna när han skickas till en koja. Kojan är tom tills han är hemma igen (`AwayUntil` är då `int.MaxValue`).
- **Bortjagad** (`Fleeing`, `Hiding`) av en fientlig soldat eller en hund i kedja, eller av den andra spejaren. Den som är på sin egen mark jagar; på ingens mark jagar hunden katten. Den som jagar glömmer sitt ärende.

Datorns katt och hund styrs i `sim/Ai/GameState.ComputerScout.cs`.

När Holger blåser i visselpipan (`CallToCharge`, F53) springer Major till fienden som är närmast Holger, med hundarna ur gårdens kojor, och de biter soldater en stund (`ScoutState.Charging`). Då jagar ingen bort honom. Talen står i `data/gubbarna.json` under `visselpipan`. Major och Sixten tar också upp det en gubbe har tappat, om de kommer intill och deras egen gubbe har tom ficka.
