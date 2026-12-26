# Surfplattan

Samma spel på en surfplatta med Android, tänkt för en Lenovo Tab P11 Plus och för en familj med fler spelare än datorer. Det började som ett prov med mus (F42), och nu görs styrningen om för fingrar del för del (F44). Plattan hör inte till utgåvan. Hur man installerar det står i [installera.md](installera.md), och varför det är gjort så här i [beslut.md](beslut.md) under F42.

**Ingen har kört det på en riktig platta än.** Det som står som provat är provat i en Android-emulator, som har en vanlig datorprocessor och ritar utan grafikkort, och på en dator med `--surfplatta`.

## Vad som skiljer sig

Allt frågar `Tablet.IsOn` (`game/Scenes/Tablet.cs`), som är sant på Android och med `--surfplatta` på en dator. Annars är det falskt, och då är spelet precis som förut.

| | På plattan | Var |
| --- | --- | --- |
| Kartans bilder | Halva upplösningen. Fulla går att välja under Inställningar, Kartans bilder | `View/LightPictures.cs` |
| Markens mönster | Nio lager i en bild i stället för nio bilder: en skuggare får bara läsa sexton | `View/GroundPatterns.cs`, `STAPEL` i `mark.gdshader` |
| Gränssnittet | Storleken Stor från början | `Ui/Settings.cs` |
| Fingrar | Egna grepp på kartan. I gränssnittet blir de en mus | `Scenes/Fingers.cs`, `Ui/MapTools.Fingers.cs` |
| Det man har i handen | En rad vid högra tummen: ordrarna till det man har valt, vad ett tryck gör, och kryss, bock och ångra. Bock och kryss under ett hus som ska ställas ut. Syns inte medan man spelar med en mus | `Ui/HandBar.cs` |
| Skärmtangentbordet | Bilden flyttar sig så att fältet syns | `Scenes/ScreenKeyboard.cs` |
| Raden överst | Knapparna är 9,5 mm i stället för 7, med mer luft. Lappen om paus är en knapp | `Ui/TopBar.cs`, `Ui/PauseSign.cs` |
| Arméfliken | Med fingrar: en ruta att kryssa i framför varje grupp, namn under ordrarna och Välj alla. Anfall, Storma och Halt ligger vid tummen i stället | `Ui/ArmyPage.cs`, `Ui/GroupOrders.cs` |
| Bakåtknappen | Är Escape | `Scenes/Spel.cs` |
| Hemknappen, eller skärmen släcks | En match mot datorn sparas och står i paus när man kommer tillbaka | `Gard.PutAside` |
| Frågan om ny version | Ställs inte: plattans fil ligger inte bland utgåvorna | `Ui/Settings.cs` |
| Mätaren | Bilder i sekunden och minne på en rad längst ner. Slås på under Inställningar | `Ui/FrameMeter.cs` |

## Med mus

En mus med Bluetooth eller USB går samma väg som på en dator. Android ger spelet vänster, höger och mittenknappen, hjulet och var pilen är, och Godot gör det till samma händelser som på Windows. Pilen är Androids egen och inte spelets. Två knappar på en gång går inte: den andra hörs inte förrän den första är släppt. Spelet använder det inte.

Ingenting kräver ett tangentbord. Det tangenterna gör går att klicka på:

| Tangent | Utan tangentbord |
| --- | --- |
| Mellanslag, 1 och 2 | Knapparna i raden överst |
| 3 och 4 i en repris | Knapparna i reprisens rad |
| F1–F4 | Flikarna |
| Q, G och kofoten | Knapparna överst i byggfliken |
| B | Boken i raden överst. Ett hus står under Husen i boken |
| Escape | Menyn i raden överst, eller plattans bakåtknapp |
| F5 och F9 | Spara och Ladda i menyn |
| Enter och E mot andra | Knapparna Skriv och Peka |
| Pilar och WASD | Mittenknappen, musen mot kanten, eller minikartan |
| H | Klicka på gården i minikartan |
| Skift: fem på en gång | Klicka fem gånger |
| Skift: lägg till en grupp | Dra en ruta runt grupperna, eller kryssa i dem i arméfliken |

## Med fingrar

`Tablet.Fingers` är sant på en platta så länge det senaste som pekade var ett finger och ingen mus. Vilket grepp det är avgörs i `Scenes/Fingers.cs`, och vad det betyder på kartan står i `Ui/MapTools.Fingers.cs`.

**På kartan**

| Greppet | Gör |
| --- | --- |
| Tryck | Väljer det närmaste inom drygt fem millimeter: egna soldater först, sedan Sixten eller Major, hus och folk. På tom mark släpper det huset eller personen man hade valt |
| Tryck, med en grupp eller Sixten vald | En order: gå dit, anfall eller ta huset. Ett tryck på en egen grupp väljer den i stället, och på ett eget hus öppnas huset |
| Dra | Flyttar kartan, som rullar vidare en bit när man släpper |
| Två fingrar | Flyttar kartan, och nyper man zoomar den mot fingrarna |
| Håll kvar | En ring fylls runt fingret på 0,4 sekunder. Med en grupp vald är den röd, och drar man sedan väljer man åt vilket håll gruppen ska stå. Utan någon vald är den svart, och drar man sedan blir det en ruta runt flera grupper |
| Krysset i raden vid tummen | Släpper det man har valt |

**Bygga**

- **Ett hus** läggs mitt i bilden när man väljer det i byggfliken, på närmaste ställe där det går att bygga. Det ligger kvar på marken medan man flyttar kartan. Ett tryck flyttar det dit, och tar man tag i det lyfts det så att det syns ovanför fingret. **Bocken** under huset ställer ut det och **krysset** lägger undan det. Är bocken blek går det inte, och varför står ovanför huset.
- **Stigen, gruset, gärdsgården och kofoten** drar man med ett finger, och då flyttar två fingrar kartan. Mot skärmens kant rullar den av sig själv. **Ångra** tar tillbaka ett drag i taget, och bocken lägger undan verktyget. Grus som redan är lagt, och hus och gärdsgårdar som är rivna, går inte att få tillbaka så.

**Armén**

- **Vid högra tummen**, när en grupp är vald: **Anfall**, **Storma**, **Halt** och **Släpp**. Anfall och ett tryck på en fiende följer efter den, men släpper den som flyr mer än åtta rutor; ett tryck på en fiende utan Anfall går också, men står den i hallonsnåret går gruppen dit och håller snåret. Raden som säger vad ett tryck gör försvinner efter fem order.
- **I arméfliken** har varje grupp en ruta att kryssa i. Ett tryck på gruppen väljer bara den, och ett tryck på rutan lägger till eller tar bort den. **Välj alla** tar alla som slåss, men inte hjälten och den som går runt med kaffet.
- **Paus** släpps med knappen, eller med ett tryck på lappen som säger att det är paus.

**I gränssnittet**

- **Ett tryck** är vänsterklick, och rutan som förklarar det man tryckte på står kvar i fyra sekunder.
- **Håll kvar på en knapp** visar vad den är utan att trycka på den, och på minikartan är det en order.
- **Dra** i en lista rullar den.

## Vad en riktig pekstyrning skulle kräva

Del för del, det viktigaste först i varje del. Kartan (F44, del ett), raden överst och arméfliken (del två) är gjorda och står ovan. Kvar på kartan:

- *Dubbeltryck på en grupp* för att se den mitt i bilden, som ett andra klick i arméfliken.
- *Ordern skulle kunna ångras* i en sekund, för den som råkar trycka med handloven. Bakåtknappen och krysset släpper bara valet.

**Minikartan**

- Den är 5 cm bred, och ett tryck träffar på några rutor när. Order därifrån (håll kvar) blir ungefärliga. Den borde gå att förstora med ett tryck i hörnet.

**Raden överst**

- Talen för folk och sängar förklarar sig bara när man pekar. Ett tryck visar det nu; det borde synas att de går att trycka på.

**Byggfliken**

- Rutorna är 10 gånger 9 mm, vilket duger, men då ryms alla hus bara om man rullar. En grupp i taget är bättre.
- Skift och klick slår upp huset i Gårdsboken. Det behöver ett eget ställe i rutan med förklaringen: "Mer i boken".

**Förrådet, folket och ett valt hus**

- Varornas rutor är 7 till 8 mm höga och ligger kant i kant. Spärren (två klick på samma vara) är lätt att råka göra med fingret, och borde vara en knapp i rutan.
- Kön i logen och skolan, och varorna till en lagkamrat: skift ger fem. Ett plus och ett minus med antal i stället. De hör hemma i rutan med förklaringen när den får knappar, och görs där: raderna i panelen är redan fulla.
- Prioritet, "ta inte emot" och "lämna inte ut" är ikoner som man måste peka på för att förstå. På en platta behöver de text.

**Rutan med förklaringar**

- Hela gränssnittet är byggt på att man kan peka utan att trycka. Nu visas rutan efter trycket, alltså efter att det redan har hänt. En riktig lösning är att håll kvar visar rutan med det som går att göra som knappar i den.
- Rutan ligger ibland under handen. Den ska ligga ovanför fingret, eller på en fast plats.

**Texterna**

- "Klicka", "högerklicka", "skift" och "peka på" står i ett trettiotal rader i gränssnittet, i rådgivarens rader (`data/radgivare.json`) och i Gårdsboken och häftet (`data/handboken.json`). De som säger hur man ger order och hur pausen släpps är omskrivna. Resten kräver ett eget sätt att säga var och en, och handbokens sida om tangenter en syster om fingrar.

**Menyerna, lobbyn och pratet**

- Går att använda som de är: knapparna är 9 mm höga och listorna rullar.
- Skärmtangentbordet täcker halva skärmen. Bilden flyttar sig, men i matchen skriver man då med halva kartan borta. Färdiga rader att trycka på ("Hjälp!", "Anfall nu") är bättre på en platta.
- Inbjudan är en lång rad som ska klistras in. En QR-kod hos värden att läsa med plattans kamera, eller en lista över värdar i samma hem, tar bort det svåraste steget.

**Gårdsboken, kampanjen och slutet**

- Sidorna vänds med knappar. Ett svep borde göra samma sak.
- Berättelsen och slutscenen går att trycka sig igenom som de är.

**Skärmen**

- Telefoner är för små för det här gränssnittet. Det skulle vara ett eget.
- Har en platta rundade hörn eller en kamera i bilden hamnar minikartans ram och porträttet delvis under dem. Då måste kanterna läsas ur `DisplayServer.GetDisplaySafeArea`.

## Prova utan platta

```
$GODOT --path game --resolution 2000x1200 -- --surfplatta                          # låtsas vara plattan på en dator
... --surfplatta --klicka="f700,320;v20;f600,300~40-700,300;nyp:640,360*2"         # fingrar: tryck, håll och dra, nyp (Regi.cs)
... --surfplatta --meny=flera --skarmtangentbord=0.5                               # som om ett tangentbord täckte halva skärmen
... --latta-bilder                                                                 # de lätta bilderna, men allt annat som på en dator
python3 tools/exportera.py android                                                 # apk:n till plattan (ANDROID_HOME, Java)
python3 tools/exportera.py emulator                                                # samma till en emulator på en vanlig dator
python3 tools/surfplatta_prov.py emulator                                          # skapar och startar emulatorn
python3 tools/surfplatta_prov.py prova bygge/Hallonkriget-0.9.0-emulator.apk prov/ # finger, mus, hemknappen och en match mot datorn
```

För att se bilden medan fingret ligger kvar: `f300,400~30-500,400_` drar och stannar, och `slapp` lyfter det. Med `python3 tools/spela.py start --godot=--fixed-fps --godot=60 --stilla --surfplatta ...` går det att prova grepp för grepp.

I GitHub Actions gör **Export** (Run workflow) allt det på en maskin där emulatorn går i full fart. Skärmbilderna ligger i `surfplatta-prov` på körningens sida.

Vad spelet skriver på en riktig platta syns från en dator med `adb logcat -s godot`, när USB-felsökning är påslagen på plattan. Mätaren skriver en rad i minuten där.
