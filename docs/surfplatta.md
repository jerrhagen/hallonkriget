# Surfplattan

Ett prov (F42): samma spel på en surfplatta med Android, tänkt för en Lenovo Tab P11 Plus och för en familj med fler spelare än datorer. Plattan hör inte till utgåvan. Hur man installerar det står i [installera.md](installera.md), och varför det är gjort så här i [beslut.md](beslut.md) under F42.

**Ingen har kört det på en riktig platta än.** Det som står som provat är provat i en Android-emulator, som har en vanlig datorprocessor och ritar utan grafikkort, och på en dator med `--surfplatta`.

## Vad som skiljer sig

Allt frågar `Tablet.IsOn` (`game/Scenes/Tablet.cs`), som är sant på Android och med `--surfplatta` på en dator. Annars är det falskt, och då är spelet precis som förut.

| | På plattan | Var |
| --- | --- | --- |
| Kartans bilder | Halva upplösningen. Fulla går att välja under Inställningar, Kartans bilder | `View/LightPictures.cs` |
| Markens mönster | Nio lager i en bild i stället för nio bilder: en skuggare får bara läsa sexton | `View/GroundPatterns.cs`, `STAPEL` i `mark.gdshader` |
| Gränssnittet | Storleken Stor från början | `Ui/Settings.cs` |
| Fingrar | Blir en mus | `Scenes/Fingers.cs` |
| Skärmtangentbordet | Bilden flyttar sig så att fältet syns | `Scenes/ScreenKeyboard.cs` |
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
| Skift: lägg till en grupp | Dra en ruta runt grupperna |

## Med fingrar

Det här finns, och räcker för att klara sig utan mus en stund:

- **Ett tryck** är vänsterklick, och rutan som förklarar det man tryckte på står kvar i fyra sekunder.
- **Håll kvar** på kartan eller minikartan är högerklick. En ring fylls runt fingret och blir röd när det har tagit. Drar man sedan väljer man åt vilket håll gruppen ska stå.
- **Håll kvar på en knapp** visar vad den är utan att trycka på den.
- **Dra** väljer grupperna i rutan, eller drar en stig. I en lista rullar det listan.
- **Ett hus som ska byggas** följer fingret och ställs där man släpper.
- **Två fingrar** flyttar kartan, och nyper man zoomar det mot fingrarna.

## Vad en riktig pekstyrning skulle kräva

Del för del, så att det går att bestämma sig för om plattan ska bli mer än ett prov. Det viktigaste först i varje del.

**Kartan**

- *Ett finger flyttar kartan.* Så gör alla kartor på en platta, och här drar det en ruta i stället. Då behöver rutan runt grupper en egen knapp eller ett eget grepp, till exempel tryck, håll och dra.
- *Order med ett tryck.* Har man en grupp vald är ett tryck på marken nästan alltid en order. Håll kvar i en halv sekund är för långsamt i en strid. Då måste det gå att avmarkera på ett annat sätt, med ett kryss i panelen.
- *Fingret skymmer.* Den som bygger ser inte rutan under fingret. Huset ska ligga en bit ovanför, med en bock och ett kryss bredvid, så att man ställer, justerar och sedan bekräftar.
- *Stigar* ritas i ett drag, och ett fel går inte att ta tillbaka med mer än kofoten. Ångra behövs mer här än med mus.
- *Små mål.* Folk och grupper är 5–8 mm höga på vanligt avstånd. Trycket ska ta den närmaste i en cirkel och inte den som ligger precis under punkten.

**Minikartan**

- Den är 5 cm bred, och ett tryck träffar på några rutor när. Order därifrån (håll kvar) blir ungefärliga. Den borde gå att förstora med ett tryck i hörnet.

**Raden överst**

- Knapparna är 7 mm och sitter tätt, och allt på en platta under 7,5 mm missar man ibland. Paus och fart är det man trycker på i brådska, och borde vara 10 mm med luft emellan.
- Talen för folk och sängar förklarar sig bara när man pekar. Ett tryck visar det nu; det borde synas att de går att trycka på.

**Byggfliken**

- Rutorna är 10 gånger 9 mm, vilket duger, men då ryms alla hus bara om man rullar. En grupp i taget är bättre.
- Skift och klick slår upp huset i Gårdsboken. Det behöver ett eget ställe i rutan med förklaringen: "Mer i boken".

**Förrådet, folket och ett valt hus**

- Varornas rutor är 7 till 8 mm höga och ligger kant i kant. Spärren (två klick på samma vara) är lätt att råka göra med fingret, och borde vara en knapp i rutan.
- Kön i logen och skolan: skift ger fem. Ett plus och ett minus med antal i stället.
- Prioritet, "ta inte emot" och "lämna inte ut" är ikoner som man måste peka på för att förstå. På en platta behöver de text.

**Arméfliken**

- Ordrarna är nio små ikoner i två rader. De borde ligga längs skärmens kant, där tummen är, när en grupp är vald.
- Skift och klick lägger till en grupp. En ruta att kryssa i framför varje grupp i listan.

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

I GitHub Actions gör **Export** (Run workflow) allt det på en maskin där emulatorn går i full fart. Skärmbilderna ligger i `surfplatta-prov` på körningens sida.

Vad spelet skriver på en riktig platta syns från en dator med `adb logcat -s godot`, när USB-felsökning är påslagen på plattan. Mätaren skriver en rad i minuten där.
