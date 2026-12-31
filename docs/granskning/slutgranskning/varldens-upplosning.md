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


### En tom gräsmatta, så nära det går

Aron fick 9 till 10 bilder i sekunden där på plattan. Nästan ingenting syns utom marken, så den vyn visar vad själva marken kostar. Allt som fyller skärmen och hör till världen (marken, ljuset ur ljuskartan, tonen över gården, skuggan över det osedda, regnet) ritas på den lilla ytan. Det som är kvar i skärmens alla punkter är förstoringen med pappret, gränssnittet och kopian till fönstret.

### Tillsammans med den målade marken

`claude/malad-mark` målar marken en gång och läser den sedan. De två grenarna slogs ihop i en arbetskopia (den versionen är 5553df6). Det gav inga konflikter. Tiden att rita i plattans storlek, på samma dator utan grafikkort, ett varv:

| | Full | 2/3 | Halv |
|---|---|---|---|
| Tom gräsmatta | 248 ms | 134 | 104 |
| ... med målad mark | 103 | 89 | 72 |
| Match | 264 | 169 | 129 |
| ... med målad mark | 130 | 105 | 86 |
| Menyn | 223 | 136 | 101 |
| ... med målad mark | 102 | 77 | 63 |

Den målade marken ger mest i Full, och upplösningen ger en bit till ovanpå. Bilderna är så gott som desamma med och utan den i alla tre stegen: 0,2 av 255 i snitt i dag, natt med regn, gräsmatta och Bara det man ser, och högst 14 i en enskild punkt. Medan kartan rör sig skiljer marken högst 2.

## Vad som är provat

- **Full mot main:** åtta vyer (menyn, dag, natt i regn, Bara det man ser, ett slagfält, plattan, telefonen och kartan för fyra) är lika i varje punkt. Sex av dem är jämförda igen efter den sista sammanslagningen med main (8421184).
- **`matspelet.py meny ny --mot` main, Full:** samma ritanrop, noder och bilder i minnet, och samma tid (0,99 till 1,00).
- **Slumpklick i Full och i Halv, utan fel:** match, telefon, slagfält, platta med `--skrap 40`, menyn, sidorna på dator och telefon, och pynt. Greppen: 600 i vardera, 0 fel. 3/4 och 2/3 är provade med 2 000 klick i en match.
- **Slumpklick med fönster i Halv**, där det verkligen ritas: menyn och en match. Med den målade marken också i 2/3.
- **Byte mitt i en match:** Full till Halv ger samma bild som att börja i Halv, och tillbaka igen samma som Full.
- **`dotnet test -c Release`:** sim 1 747 och net 139, alla gröna.

## Vad som inte är provat

- **En riktig platta, en telefon eller ett riktigt grafikkort.** Alla tider kommer från en dator som ritar utan grafikkort. De säger något om förhållandet mellan stegen, inte hur fort det går på plattan.
- **Androids emulator.** Exporten av fd373c79 gick igenom, men sessionen som gjorde det här fick inte hämta bilderna från GitHubs lagring och har inte sett dem.
- **Flera spelare mellan processer.** Ingenting i `sim/` eller `net/` är ändrat.

## Vad som återstår

- **Mät på plattan** (Inställningar, Kartans upplösning) i Full, 2/3 och Halv, helst på den tomma gräsmattan. Förvalet på plattan och telefonen är Full tills dess, och står på ett ställe: `Tablet.WorldPoints`.
- Räcker 2/3 är det steget att välja: det är svårt att se skillnaden mot Full.
- Kritringarna, flaggorna och molnen över den som är sur blir mjukare i de lägre stegen. De kan bli skarpa om de flyttas till ett eget lager ovanpå, men då syns de framför husen.
