# Världens upplösning

31 december 2026. Ett försök: världen ritas i färre punkter än skärmen har och förstoras, medan gränssnittet är skarpt. Det är för barnens platta (Lenovo Tab P11 Plus, 2000 × 1200), där menyn går i åtta bilder i sekunden och en match i sex till sju.

**Det håller.** Inställningen heter Kartans upplösning och har stegen Full, 3/4, 2/3 och Halv. Full är förvalet överallt, och med Full är bilden lika punkt för punkt med main. Hur mycket det ger på plattan är inte mätt. Det går bara att göra på den.

## Vägen

`game/View/WorldSurface.cs` är en extra yta (`SubViewport`) som ritar samma duk som skärmen, i färre punkter och med kamerans läge. Bilden av den ligger förstorad under allt annat. Ingen nod flyttas.

Synlighetslager bestämmer vad som ritas var: världens barn ligger i ett lager som skärmen inte tittar på, och det spelaren läser i ett som ytan inte tittar på (`IStaysSharp`). Allt ritas alltså en gång.

Det vanliga sättet, att flytta världen in i en `SubViewportContainer`, valdes bort. Då hade kameran, musen och varje `GetCanvasTransform` och `GetViewportRect` hört till en annan yta än skärmen, och alla ställen i tabellen hade fått räkna om. Med Full hade noderna dessutom antingen legat annorlunda än i dag eller flyttats när man byter.

Med Full skapas ingenting: ingen yta, inget lager, inget byte. Det går att byta mitt i en match.

## Det som räknar med att världen är skärmen

| Vad | Hur det löstes |
|---|---|
| Musen och fingrarna till marken och tillbaka (`GroundAt`, `OnScreen`, `ToWorld`, `Lay`, `Fingers`, `MapTools`), zoom mot pekaren, dra, rulla vid kanten | Orört. Kameran hör fortfarande till skärmen |
| Det utlagda huset, stigrutan, rutan som väljer, order, siffror, skyltar och namn (`MapOverlay`, `MapMarks`) | Ritas skarpt i skärmens alla punkter |
| Kritringarna under fötterna (`Underfoot`), flaggorna och molnen över den som är sur | Ligger mellan eller på figurerna och följer med världen. De blir mjukare |
| Regnet och regnbågen (egna `CanvasLayer`) | Ritas på ytan |
| Pappret över kartan | Läggs på i samma drag som förstoringen, i skärmens alla punkter. Annars fylls skärmen en gång till |
| Ljuskartan (`LightMap`) | Följer ytans storlek och ritas före den |
| Kanten på det osedda (`Unseen`) och konturen på små figurer (`Klippdocka.WorldZoom`) | Får veta hur många punkter det verkligen är. Konturen kommer därför in på närmare håll i de lägre stegen |
| Globala uniformer till skuggarna (dygnet, vinden) | Orört, de gäller alla ytor |
| Menyns bild | Samma klass |
| Skärmbilder, film, `Vyprov`, `Stridsprov` | Tar skärmens färdiga bild. En skärmbild från kommandoraden är Full, vad spelaren än har valt, om man inte skriver `--upplosning=` |

Markeringarna i `MapOverlay` får inget papper i de lägre stegen och är därför en aning ljusare där.

Förstoringen (`yta.gdshader`) är bikubisk med fem läsningar per punkt. Vanlig utjämning provades: i Halv blev taket och konturerna tydligt suddigare. Närmsta granne provades inte.

## Bilderna

Full, 2/3 och Halv från vänster. Överst hela skärmen, under den ett utsnitt punkt för punkt.

- [Plattan, 2000 × 1200](varldens-upplosning/platta.jpg)
- [Telefonen, 2424 × 1080](varldens-upplosning/telefon.jpg)
- [Folk på ett slagfält, plattan](varldens-upplosning/strid.jpg)
- [Ett utlagt hus och kritringar, plattan](varldens-upplosning/utlagt-hus-och-ringar.jpg)

Det som går förlorat i Halv är de tunna strecken: takpannornas, stegens och ansiktenas. Folket går fortfarande att skilja åt. I bilderna är 2/3 svår att skilja från Full.

## Vad det ger

Miljoner punkter som skuggas i en bildruta, räknade av den programvara som ritar här (llvmpipe, `ps-invocations`):

| | Full | 3/4 | 2/3 | Halv |
|---|---|---|---|---|
| Världens yta, plattan | 2000 × 1200 | 1500 × 900 | 1333 × 800 | 1000 × 600 |
| Menyn, plattan | 11,4 | 8,8 | 8,2 | 7,1 |
| Match, plattan | 13,9 | 10,6 | 9,9 | 8,4 |
| Match, telefonen | 12,9 | 10,2 | 9,3 | 7,9 |

Antalet minskar inte mer för att skärmen ändå ska fyllas av förstoringen, gränssnittet och kopian till fönstret. Men det som försvinner är det dyra, markens skuggare. Tiden att rita, på samma dator utan grafikkort (`matspelet.py meny ny --platta`):

| | Full | 3/4 | 2/3 | Halv |
|---|---|---|---|---|
| Menyn | 227 ms | 158 | 136 | 99 |
| Match | 240 ms | 176 | 154 | 125 |

**En beräkning, ingen mätning:** är förhållandet detsamma på plattan, och är det fyllningen som är för långsam, blir det så här många bilder i sekunden:

| | Full (Arons tal) | 3/4 | 2/3 | Halv |
|---|---|---|---|---|
| Menyn | 8 | 11 | 13 | 18 |
| Match | 6,5 | 9 | 10 | 12–13 |

Fyra gånger så fort är taket i Halv, om världen vore allt som kostar. Plattans krets kan väga markens skuggare tyngre eller lättare än den här datorn. Troligen räcker inte upplösningen ensam till trettio bilder i sekunden i en match: då behöver markens skuggare också bli lättare.

