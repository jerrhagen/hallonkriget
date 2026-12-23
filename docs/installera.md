# Så får du igång Hallonkriget

Spelet är gratis, och det finns för Windows, Mac och Linux. Ingenting installeras: du hämtar en fil, packar upp den och startar.

**[Hämta den senaste versionen här](https://github.com/jerrhagen/hallonkriget/releases/latest)**, och välj filen som slutar på:

| Din dator | Filen |
| --- | --- |
| Windows 10 eller 11 | `-windows.zip` |
| Mac, alla sorter, med macOS 11 eller nyare | `-mac.zip` |
| Linux och Steam Deck | `-linux.tar.gz` |

Filen är på omkring 200 MB. `Source code` ska du inte ha: det är spelets källkod.

Första gången varnar datorn. Det gör den för alla program vars utgivare inte har betalat Microsoft eller Apple för att bli godkänd. Du behöver bara gå förbi varningen en gång för varje version.

## Windows

![Tre steg: extrahera alla, mer information, kör ändå](bilder/windows.png)

*Bilden är en skiss. Det kan se lite annorlunda ut hos dig.*

1. Högerklicka på filen du har hämtat, välj **Extrahera alla...** och sedan **Extrahera**.
2. Öppna mappen `Hallonkriget` som kom fram och dubbelklicka på **Hallonkriget**, den med hallonet.
3. Säger Windows **Windows skyddade datorn**: klicka på **Mer information**, och sedan på knappen **Kör ändå** som dyker upp.

Vill du ha spelet i aktivitetsfältet: högerklicka på hallonet där när spelet är igång och välj att fästa det.

Om det inte går:

- **Spelet startar inte, eller säger att filer saknas.** Då är det oftast startat inifrån zip-filen. Packa upp först (steg 1), och flytta aldrig ut `Hallonkriget.exe` ur sin mapp. Filerna bredvid behövs.
- **Webbläsaren vill inte spara filen.** Öppna listan över hämtade filer, välj de tre punkterna vid filen och sedan Behåll.
- **Det finns ingen knapp som heter Kör ändå.** En del nya datorer med Windows 11 har Smart App Control påslaget, och det släpper inte igenom program som det inte känner till. Det stängs av i Windows-säkerhet, under App- och webbläsarkontroll. Det gäller då alla program, så tänk efter om du vill det.

## Mac

![Tre steg: klar, systeminställningar, öppna ändå](bilder/mac.png)

*Bilden är en skiss. Det kan se lite annorlunda ut hos dig.*

Samma fil gäller för en Mac med Apple-processor (M1 och senare) och en med Intel, och det görs på samma sätt.

1. Dubbelklicka på filen du har hämtat, om den inte redan är uppackad, och dra **Hallonkriget** till mappen Program.
2. Dubbelklicka på Hallonkriget. Din Mac säger att det inte har öppnats. Klicka på **Klar**, inte på Flytta till papperskorgen.
3. Öppna **Systeminställningar** och välj **Integritet och säkerhet**. Rulla ner till Säkerhet. Där står det att Hallonkriget stoppades: klicka på **Öppna ändå**.
4. Klicka på **Öppna ändå** en gång till och skriv lösenordet till din Mac.

Sedan startar det som vilket program som helst.

Om det inte går:

- **Knappen Öppna ändå syns inte.** Den finns bara i ungefär en timme efter att du har försökt öppna spelet. Dubbelklicka på det igen och titta sedan efter knappen.
- **Du har macOS 14 eller äldre.** Då går det också att högerklicka på spelet i Program, välja Öppna, och sedan Öppna i rutan som kommer.
- **Det står att programmet är skadat, eller så händer ingenting.** Öppna programmet Terminal, klistra in raden här under, tryck på retur och försök igen. Raden tar bort märket som säger att filen kommer från internet, och bara för det här spelet.

  ```
  xattr -cr /Applications/Hallonkriget.app
  ```

## Linux och Steam Deck

1. Packa upp filen, och starta `Hallonkriget.x86_64` i mappen som kom fram. I en terminal: `tar xf Hallonkriget-*-linux.tar.gz` och `./Hallonkriget/Hallonkriget.x86_64`.
2. På Steam Deck: gör det i skrivbordsläget. Högerklicka sedan på filen och välj Add to Steam, så finns spelet i spelläget också. Spelet styrs med mus, så använd styrplattan, eller koppla in en mus.

## Handboken

`Handboken.pdf` ligger i spelets mapp på Windows och Linux, och på [sidan där du hämtade spelet](https://github.com/jerrhagen/hallonkriget/releases/latest) för alla. Den är på 32 sidor och går att skriva ut som ett häfte i A5. Läs sidorna om de första tio minuterna innan du börjar. Resten går att slå upp i spelet: tryck **B**.

## När det kommer en ny version

![Menyn säger att en ny version finns](bilder/menyn.jpg)

Spelet frågar GitHub när det startar om det finns en nyare version, och säger det i menyn. **Hämta** öppnar sidan i webbläsaren. Ingenting hämtas av sig självt, och spelet skickar ingenting om dig: GitHub ser det GitHub ser när du öppnar sidan själv. Det går att stänga av under Inställningar, Nya versioner.

Packa upp den nya versionen som första gången och släng den gamla mappen. På en Mac: dra den nya till Program och välj Ersätt.

**Dina sparade spel, kampanjen och inställningarna ligger kvar**, för de ligger inte i spelets mapp. Under Ladda finns knappen Visa filerna, som öppnar mappen de ligger i:

| | |
| --- | --- |
| Windows | `%APPDATA%\Godot\app_userdata\Hallonkriget` |
| Mac | `~/Library/Application Support/Godot/app_userdata/Hallonkriget` |
| Linux | `~/.local/share/godot/app_userdata/Hallonkriget` |

Spelet sparar också av sig självt: när du lämnar en match, och var femte minut medan du spelar. Skulle det stängas oväntat står det under Fortsätt i menyn, och du är tillbaka där det sparades senast. Under Ladda ligger de tre senaste. En match mot kompisar går inte att fortsätta.

Har spelets regler ändrats går det inte att fortsätta en match som är sparad i den gamla versionen. Då står det under Ladda, med vilken version den hör till. Spela klart den först om den är viktig. Kampanjen påverkas inte: de uppdrag du har klarat är klarade.

## Spela tillsammans

En spelare är värd och de andra ansluter till värden. **Alla ska ha samma version av spelet.** Numret står längst ner i menyn. Har någon en annan säger spelet det, och vem som behöver hämta den nya.

1. Värden väljer Flera spelare och Bli värd, och säger sin adress till de andra.
2. De andra väljer Flera spelare, skriver värdens adress och väljer Anslut.
3. Värden väljer karta, alla väljer läger, och värden startar.

Första gången kan Windows fråga om spelet får använda nätverket, och en Mac om det får hitta enheter på det lokala nätverket eller ta emot anslutningar. Svara **Tillåt**, annars når ni inte varandra. I Windows: tillåt både privata och offentliga nätverk om ni använder Tailscale eller ZeroTier.

Sitter ni på samma nätverk hemma räcker adressen som står i lobbyn. Över internet finns två sätt att nå värden:

- **Ett gemensamt virtuellt nätverk (enklast).** Alla installerar Tailscale eller ZeroTier, som är gratis för en handfull personer, och går med i samma nätverk. Värdens adress är då den adress värdens dator har i det nätverket (i Tailscale står den i programmets lista över enheter, och börjar på 100).
- **En öppen port.** Värden öppnar port 7958 (UDP) i sin router och pekar den mot sin dator. Värdens adress är då hemmets adress mot internet.

Om någon tappar kontakten väntar spelet i högst 30 sekunder. Kommer spelaren tillbaka räknar spelet ikapp; annars tar datorn över gården.

Försvinner värden blir en av de andra värd, och matchen går vidare. Går värden med flit tar det någon sekund. Kraschar värdens dator väntar de andra i 30 sekunder först. För att det ska fungera måste de andra kunna nå den nya värden, vars port är 7958 plus platsen i lobbyn (7959, 7960 och så vidare). I ett gemensamt virtuellt nätverk går det av sig självt, om Windows brandvägg får släppa in spelet. Med en öppen port i värdens router går det inte: då spelar var och en vidare mot datorn.

Om spelet säger att matchen har gått isär har de två datorerna räknat olika. Då sparas en reprisfil hos var och en. Skicka båda filerna till Aron.

## Om något går fel

Skicka det här till Aron: vilken version du har (längst ner i menyn), vad du gjorde, och filen `logs/godot.log` i mappen med dina sparade spel (se tabellen ovan). Den säger vad spelet gjorde sista gången det var igång.

Vill du ta bort spelet: släng mappen, eller programmet i Program. Släng också mappen i tabellen om de sparade spelen ska bort.

---

## För Aron: så gör du en ny utgåva

1. Höj `config/version` i `game/project.godot` (i Godot: Projektinställningar, Application, Config, Version) och skriv under en ny rubrik i `CHANGELOG.md` vad som är nytt. Lägg in det i main.
2. Gå till [Actions, Utgåva](https://github.com/jerrhagen/hallonkriget/actions/workflows/utgava.yml) och tryck på **Run workflow**. Programmen byggs, startas på Windows, Mac och Linux, och läggs som ett utkast som bara du ser. Det tar runt tio minuter, eller upp till en timme om GitHub inte har någon Mac med Apple-processor ledig.
3. Gå till [Releases](https://github.com/jerrhagen/hallonkriget/releases), läs utkastet och tryck på **Publish release**. Då kan kompisarna hämta den, och deras spel säger till i menyn.

Blir körningen röd, vill du ångra något, eller vill du veta hur det hänger ihop: [utgavor.md](utgavor.md).
