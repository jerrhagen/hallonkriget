# Gränssnittets material

Bilderna ligger i `game/art/ui/` och `game/art/goods/`. De ritas av `material.py`, `symboler.py` och `art/goods/`. Provarket `art/ui/provark.png` visar allt på plats:

```
python art/render.py goods. ui.symboler ui.material
python art/ui/provark.py            # --typsnitt=sökväg för ett annat typsnitt
```

## Niodelade bilder

Måtten finns också i `game/art/ui/material.json` (`size`, `texture_margins`, `content_margins`, ordningen vänster, uppe, höger, nere). Läs dem därifrån i stället för att skriva in dem i koden.

I Godot: `StyleBoxTexture` med `axis_stretch_horizontal` och `axis_stretch_vertical` satta till `TILE_FIT`. Kanterna och bruset upprepar sig med mittens mått som period, så skarvarna syns inte. Med `STRETCH` blir linjerna utdragna. Prövat i Godot 4.4.1.

| Bild | Storlek | Marginal i bilden | Marginal för innehållet | Används till |
| --- | --- | --- | --- | --- |
| `panel` | 112×112 | 24 | 18 | Panelen: papper i en ram av slitna ribbor |
| `ram_karta` | 112×112 | 24 | 12 | Minikartan. Mitten är genomskinlig: lägg ramen ovanpå kartan, eller sätt `draw_center = false` |
| `ram_radgivare` | 112×112 | 24 | 16 | Rådgivarens ruta, ljusare papper. 128×128 med porträttet i 100 px |
| `knapp_stor_*` | 56×56 | 12 | 7, 5, 7, 9 | Ikonknapp, 48–58 px, ikonen i 36–44 px |
| `knapp_liten_*` | 48×48 | 8 | 5, 3, 5, 6 | Små ikonknappar (32–36 px, ikonen i 22–26 px) och textknappar, minst 32 px höga |
| `flik_*` | 56×56 | 12 | 6, 8, 6, 4 | Flikarna, 52 px höga, ikonen i 38 px |
| `pratbubbla` | 96×96 | 16 | 12, 9, 12, 10 | Rådgivarens bubbla, och rutan med kostnad och beskrivning |
| `falt` | 48×48 | 8 | 9, 4, 9, 5 | Skrivfält, 34 px höga |
| `avdelare` | 80×6 | 8 på sidorna | 0 | Streck mellan två avsnitt, alltid 6 px högt |
| `rullist_spar`, `rullist_grepp_*` | 14×48 | 8 uppe och nere | 0 | Lodrät rullist, alltid 14 px bred |
| `matare_*` | 48×14 | 8 på sidorna | 0 | Mätare, alltid 14 px hög |

**Lägen.** Knapparna har `vanlig`, `pekad`, `nedtryckt` och `avstangd`. `nedtryckt` är också läget för en knapp som är vald (stigverktyget, hastigheten). Innehållets marginal är förskjuten där, så ikonen följer med ner 2–3 px. Fliken har `vanlig`, `pekad` och `vald`. Rullistens grepp har `vanlig`, `pekad` och `nedtryckt`.

**Avstängt.** Bilden bleknar inte ikonen. Rita ikonen med alfa 0,4 när knappen är avstängd, och varor som det finns noll av likadant.

**Flikarna** ligger kant i kant med en pixels överlapp. Den valda har ingen linje nertill och samma färg som panelens papper, så den hör ihop med innehållet under.

**Pratbubblans tapp** är två lösa bilder, `pratbubbla_pil_ner` och `pratbubbla_pil_hoger` (28×28). Lägg den ovanpå bubblan med de fyra första pixlarna över kanten, så försvinner bubblans linje där.

**Mätaren** är en `TextureProgressBar` med `nine_patch_stretch = true`, `stretch_margin_left` och `stretch_margin_right` 8: `matare_bakgrund` under, `matare_gron`, `matare_gul` eller `matare_rod` som fyllning och `matare_ram` över. Humör: grön över 60, gul 30–60, röd under 30 (ett förslag; gränserna hör till spelet). Byggets framsteg: gul.

Materialen finns bara i fyra gånger så många bildpunkter (`panel@4x.png` och så vidare). Måtten i tabellen och i `material.json` är i enheter. `Style.Picture` räknar om dem till så många punkter som en enhet är på skärmen, och gör om det när fönstret eller gränssnittets storlek ändras, så kanterna är skarpa i 1280×720, i 2560×1440 och med 115 %. De har inga mipmaps och behöver inga.

Papperets brus är eget (`_brus` i `material.py`): det går jämnt upp i rutans mått, så att skarven inte syns när rutan upprepas. SVG:ns eget brus med `stitchTiles` gör inte det, eftersom programmet som ritar bilderna hoppar över det.

## Färger

| Färg | Hex | Till | Kontrast mot panelen / knappen |
| --- | --- | --- | --- |
| Bläck | `#2b2119` | All vanlig text och siffror | 11,2 / 13,4 |
| Blekt bläck | `#5a4a3b` | Förklaringar och underrubriker | 6,1 / 7,2 |
| Rött bläck | `#8a2f20` | Brist, varningar, noll i lager | 6,0 / 7,1 |
| Grönt bläck | `#46542a` | Bra besked | 5,9 / 7,0 |

Texten är alltid mörk på ljust, även på en nedtryckt knapp (8,9). På en avstängd knapp: bläck med alfa 0,45.

Ytorna: panelens papper `#e6d9ba`, knappens papper `#f4ecd9`, bubblans papper `#fbf5e6`, nedtryckt `#d9c08c`, trä `#a58d6c`. Konturen är `#2b2119`.

Panelen är med flit mörkare än knapparna: det ljusa går att trycka på, det andra inte.

## Typsnitt

Fyra fria typsnitt i `game/Ui/typsnitt/` (vilka filer och varför: `README.md` där). `Style.Build()` är det enda stället som väljer typsnitt. En text har ett slag:

| Slag | Typsnitt | Storlek | Till |
| --- | --- | --- | --- |
| (inget) | Alegreya Sans Medium | 17, förklaringar 15 | Knappar, tal, förklaringar. Siffrorna är lika breda, så de står i kolumn |
| `Style.Head` | Alegreya Bold | 24 för ett namn, 19 för en rubrik | Rubriker |
| `Style.Story` | Alegreya Medium | 19, uppdragens texter 17 | Berättaren, uppdragen, slutscenen, tidningen |
| `Style.Report` | Courier Prime | 15 | Rapporter från fronten: loggen och raderna om en strid |
| `Style.Hand` | Caveat | 23 | Det som är skrivet för hand: dagboken, breven, lapparna på kartbordet |

Inget under 13, och Caveat aldrig under 20.

## Ikoner

Varor: `game/art/goods/<id>.png`, 128×128, för 24–64 px. Symboler: `game/art/ui/<namn>.png`, 128×128, för 20–48 px. Under 28 px blir formationens symboler (`fler_rader`, `farre_rader`, `dela`, `sla_ihop`) grötiga; de ska ha en stor knapp. Bilderna har `mipmaps/generate=true` i sina importfiler och behöver `texture_filter` med mipmaps, vilket projektet har som standard.

| Symboler | |
| --- | --- |
| Flikar | `bygg`, `forrad`, `folk`, `arme` |
| Bygga | `stig`, `gardsgard`, `staket`, `riv` |
| Lager och byggnad | `sparra` (varan är spärrad), `oppna` (varan släpps in), `prioritet_1`–`prioritet_3`, `utbilda`, `sang` (sovplatser) |
| Spelet | `paus`, `hastighet_1`, `hastighet_2`, `spara`, `ladda`, `meny`, `stang`, `varning` |
| Kampanjen | `klart` (målet är nått), `klocka` (tiden som är kvar) |
| Berättaren och gruppen | `tidning` (loggen), `medalj`, `patron` (gubbens skott) |
| Armén | `anfall`, `ga`, `halt`, `vand_vanster`, `vand_hoger`, `fler_rader`, `farre_rader`, `dela`, `sla_ihop`, `mata` |

### På ryggen

`game/art/goods/<id>_bars.png`, 128×128, visas i ungefär 32 px på en figur som är 96 px hög (1×), alltså i skala 0,25. Figuren går åt höger. Nederkanten av det som bärs ligger vid (64, 122) i bilden.

De varor som saknar en egen variant bärs med den vanliga ikonen i samma skala: `vatten`, `sad`, `mjol`, `mjolk`, `lader`, `sugga`, `surrogatkaffe`, `kastrullock`, `slangbella`, `stickad_mossa`, `bensin`, `vedkatapult`, `traktor`.

## Bilder i 2×

Målade bilder som visas i en enda storlek. En enhet i gränssnittet är två bildpunkter, och importfilerna har `mipmaps/generate=true`.

| Bild | Enheter | Källa | Till |
| --- | --- | --- | --- |
| `skylt` | 240×74 | `skylt.py` | Spelets namn i huvudmenyn |
| `dagbok` | 1000×540 | `skylt.py` | Uppslaget efter matchen: det skrivna till vänster, siffrorna till höger. Linjerna och var texten börjar och slutar står i `dagbok.json` |
| `slutscen_dag`, `slutscen_kvall` | 800×400 | `slutscen.py` | Himlen, gårdarna och snåret. Husen är spelets egna bilder, så de ska ritas först. `python art/ui/slutscen.py prov.png` sätter ihop alla bilderna |
| `slutscen_mur` | 800×400 | `slutscen.py` | Muren och gräset, som ligger framför folket |
| `slutscen_algot`, `slutscen_holger` | 11 bilder à 200×240 | `slutscen.py` | Den som sitter: sex bilder där han dricker, fem med tom kopp. Alla platser står i `slutscen.json` |
| `slutscen_algot_haller`, `slutscen_holger_haller` | 3 bilder à 260×320 | `slutscen.py` | Den som serverar, stående bakom muren |
| `slutscen_folk_t`, `slutscen_folk_s` | en ruta à 130×176 per slag | `slutscen.py` | Vinnarens folk |
| `slutscen_djur` | 8 rutor à 170×130 | `slutscen.py` | Sixten och Major, sittande och liggande, och fåglarna vid sina fat |
| `slutscen_strale`, `slutscen_termos` | 8×40, 40×80 | `slutscen.py` | Kaffet på väg ner, och termosen när ingen serverar |
| `efter_midsommar` | 380×330 | `midsommar.py` | Bredvid dagboken efter uppdrag 1. Ett annat uppdrag får sin bild av en fil som heter `efter_<id>` |
| `kartbord_*` | se `kartbord.json` | `kartbord.py` | Kampanjens kartbord. `kartbord_bord` upprepar sig i sidled. Husen på kartan är spelets egna bilder |
| `papper_dagbok`, `papper_brev`, `papper_tidning` | 480×330 | `kartbord.py` | Texten efter ett uppdrag |
| `skordefest` | 800×400 | `skordefest.py` | Epilogen |
| `slutscen_kopp` | 22×22 | `slutscen.py` | En kopp |
