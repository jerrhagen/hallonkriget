# Så får du igång Hallonkriget

Hallonkriget är gårdsbyggarstrategi i realtid. Spelet är gratis, och det finns för Windows, Mac, Linux och Android. På en dator installeras ingenting: du hämtar en fil, packar upp den och startar.

Har du en surfplatta eller en telefon med Android står det [längre ner](#på-en-surfplatta-eller-en-telefon-med-android).

**[Hämta den senaste versionen här](https://github.com/jerrhagen/hallonkriget/releases/latest)**, och välj filen som slutar på:

| Din dator | Filen |
| --- | --- |
| Windows 10 eller 11 | `-windows.zip` |
| Mac, alla sorter, med macOS 11 eller nyare | `-mac.zip` |
| Linux och Steam Deck | `-linux.tar.gz` |

Filen är på 180–230 MB. `Source code` ska du inte ha: det är spelets källkod.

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

## På en surfplatta eller en telefon med Android

Det är samma spel som på en dator, med samma matcher och samma kampanj, men du styr det med fingrarna. Det är gjort för datorn först, och få har provat det på en platta eller en telefon än. Det kan gå långsamt på en äldre. Säg gärna till hur det gick.

Du behöver:

- en surfplatta med Android, helst elva tum och med minst 4 GB minne. Det går inte på en iPad
- eller en **telefon** med Android. Det är samma fil, och spelet ser själv att skärmen är liten. Då har kartan hela skärmen, och resten ligger bakom flikar ([På telefonen](#på-telefonen))
- filen som heter `Hallonkriget-` och ett nummer och slutar på **`-android.apk`**. Ligger den inte bland de andra filerna får du den av Aron. Den är på drygt 200 MB
- gärna en **mus**, men det går att spela med bara fingrarna. Vilken mus som helst med Bluetooth duger, eller en med sladd eller liten mottagare om plattan har en passande kontakt. Det går fortfarande fortare med mus

### Lägg in spelet

1. **Hämta filen på plattan.** Enklast är att öppna [jerrhagen.github.io/hallonkriget](https://jerrhagen.github.io/hallonkriget/) i plattans webbläsare och trycka på **Android**. Har du filen på en dator: lägg den i Google Drive, öppna appen Drive på plattan, tryck på de tre punkterna vid filen och välj **Ladda ned**. En USB-sladd mellan datorn och plattan går också: dra ner överst på plattans skärm, tryck på raden om USB och välj **Filöverföring**. Då syns plattan på datorn, och filen ska ligga i mappen Download.
2. **Öppna appen Filer** på plattan (den kan också heta Files), gå till **Nedladdningar** och tryck på filen.
3. Plattan säger att du **inte får installera okända appar** därifrån. Det säger den om allt som inte kommer från Play Butik. Tryck på **Inställningar** i rutan, slå på **Tillåt från den här källan** och tryck på bakåtpilen.
4. Tryck på **Installera**. Kommer en varning från Play Protect: tryck på **Mer information** och sedan **Installera ändå**.
5. Klart. Hallonkriget ligger bland apparna, med hallonet. Slå gärna av knappen från steg 3 igen: den behövs bara när något ska läggas in.

### Koppla in musen

1. Slå på musen och håll in knappen för parkoppling, oftast på undersidan, tills lampan blinkar.
2. På plattan: **Inställningar**, **Anslutna enheter**, **Parkoppla en ny enhet**. Tryck på musen när den dyker upp i listan.
3. En pil syns på skärmen när du rör musen. Nu fungerar allt som på en dator: vänster, höger, hjulet och att dra.

### Spela tillsammans i samma hem

En är värd, på en dator eller en platta, och de andra ansluter. Alla ska ha samma version. Numret står längst ner i menyn.

1. Se till att alla är på **samma wifi**.
2. Värden: **Flera spelare**, **Bli värd**.
3. De andra, på sina plattor: **Flera spelare**. Skriv ditt namn i den översta rutan. Efter ett par sekunder står det att det finns en match i samma hem. Tryck på **Gå med**.
4. Välj läger och färg och tryck på **Klar**. Värden trycker på **Starta**.

Vill ni sköta en gård ihop, till exempel en vuxen och ett barn, trycker den ena på **Dela gård** på den andras rad innan ni trycker på Klar. Det går lika bra mellan en dator, en platta och en telefon.

**Syns ingen match?** En del nät låter inte apparaterna se varandra, som gästnät och nät på hotell. Hos värden, under **Bjud in**, står en adress efter **I samma hem**, till exempel `192.168.1.20`. Skriv den i rutan **Inbjudan** och tryck på **Anslut**. Går inte det heller: låt en telefon dela ut sitt nät och anslut alla till det.

Med någon som sitter i ett annat hem gör ni som på en dator: få hela inbjudan i ett meddelande på plattan, kopiera den, och tryck på **Klistra in**. Då ansluter plattan genast.

**Byt inte app mitt i matchen.** Går skärmen ner i vila eller öppnar någon en annan app slutar spelet på plattan att lyssna. De andra väntar i 30 sekunder, och sedan tar datorn över gården så länge, eller den man delar den med. Öppna Hallonkriget igen, så kommer man tillbaka in i matchen och får sin gård åter. Plattans skärm slocknar inte av sig själv medan spelet är igång.

### Med fingrarna

- **Dra** med ett finger flyttar kartan. **Nyp** med två för att komma närmare eller längre bort.
- **Tryck** på ett hus, en person eller en grupp väljer. I panelen till vänster förklarar det också det du tryckte på.
- **Håll kvar** på något i panelen för att få en ruta som stannar, med knappar för det du kan göra: beställa fem på en gång, spärra en vara, eller läsa mer i boken. Tryck bredvid för att lägga undan den.
- **Order:** välj en grupp och tryck dit den ska gå, eller på fienden den ska anfalla. **Anfall**, **Storma**, **Halt** och **Släpp** ligger nere till höger så länge den är vald.
- **Åt vilket håll de ska stå:** håll kvar fingret tills ringen är hel, och dra.
- **Flera grupper på en gång:** ha ingen vald, håll kvar fingret på marken tills ringen är hel, och dra en ruta runt dem. Eller kryssa i dem i arméfliken, där **Välj alla** också finns.
- **Paus:** knappen överst. Tryck på lappen **Paus** för att fortsätta.
- **Ett hus:** välj det i byggfliken, så ligger det på marken. Tryck där du vill ha det eller dra det dit, och tryck på bocken.
- **En stig:** dra den med ett finger. Då flyttar du kartan med två. Blev det fel finns ångra nere till höger.
- **Sixten eller Major:** tryck på Skicka vid porträttet, och sedan på huset eller platsen dit du vill skicka honom. Ett tryck på porträttet tar fram rådet eller lägger undan det.
- **Bakåtknappen** är ett steg tillbaka, och öppnar menyn när inget är valt.

### På telefonen

Greppen är desamma. Det här är annorlunda, för att kartan ska få plats:

- **Flikarna till vänster**, Bygg, Förråd, Folk och Armé, drar ut en låda. Ett tryck till på samma flik skjuter in den. Trycker du på ett hus eller en person kommer den fram av sig själv.
- **Karta** visar minikartan över hela skärmen. Tryck där du vill titta. En ring runt knappen betyder att något bråttom händer utanför bild.
- **Lapparna uppe till höger**, om snåret, uppdragets mål och de andra spelarna, är en rad var. Ett tryck fäller ut lappen en stund.
- **Rådet går undan** när du har hunnit läsa det. En liten bubbla vid örat betyder att det väntar: tryck på porträttet.
- **Menyn uppe till höger** har också Gårdsboken och Vad som har hänt.
- **Flera spelare:** lobbyn har en flik för varje sak. Adressen och inbjudan ligger under Bjud in.
- Är knapparna och texten för stora eller för små: **Storlek** under Inställningar, Bild.

### Om det inte går

| Det händer | Gör så här |
| --- | --- |
| **Det finns ett problem med appfilen** | Filen blev skadad när den hämtades, oftast för att nätet hackade. Ta bort den ur Nedladdningar och hämta den en gång till på ett bra wifi. Blir det likadant: hämta den på en dator och för över den med sladd |
| **Appen installerades inte** | Den som ligger på plattan är då oftast signerad med en annan nyckel, som filerna som gjordes innan den fasta nyckeln fanns. Den måste bort först: håll fingret på hallonet, Avinstallera. Då försvinner också sparade spel, men det behövs bara en gång. Annars: är det minst 1 GB ledigt på plattan? |
| Telefonen säger att appen inte passar för **16 kB**, eller spelet startar inte alls | Några nya telefoner delar in minnet i sidor på 16 kB i stället för 4, och det klarar spelet inte än. Med Android 16 eller senare varnar telefonen och försöker ändå, med Android 15 startar spelet inte. En Pixel 9 använder 4 kB. Har någon ändrat det: stäng av **Boot with 16KB page size** under Inställningar, System, Utvecklaralternativ. Säg gärna till vilken telefon det var |
| Spelet hackar | Stäng andra appar, och starta om plattan. Under Inställningar i spelet: välj **Enkelt** vid **Träden i vinden**, som gäller direkt, och **Lätta** vid **Kartans bilder**, som gäller när spelet har startats om. Från början är allt på, som på en dator |
| Spelet stänger sig självt | Oftast är minnet slut. Välj **Lätta** vid **Kartans bilder** under Inställningar i spelet, starta om plattan och försök igen. Under **Fortsätt** i menyn ligger matchen som den sparades senast |
| Texten är för liten | Inställningar, Textens storlek, Större. Hjälper det inte: Storlek, Stor |
| Ingen svarade hos värden | Är bägge på samma wifi? Gästnätet räknas inte dit. Svarade datorn Tillåt när den frågade om nätverket? |
| Musen rör sig men inget händer | Stäng av och slå på musen, eller parkoppla om den |

Vill du berätta hur det gick: slå på **Mätare** under Inställningar. Då står det längst ner hur många bilder i sekunden spelet ritar och hur mycket minne det tar, och under det om spelet tror att det är på en platta eller en telefon och vilket **bygge** du har. Läs gärna upp den raden om något är galet. Ta en bild av skärmen när ni har spelat en halvtimme och skicka den till Aron.

## Handboken

`Handboken.pdf` ligger i spelets mapp på Windows och Linux, och på [sidan där du hämtade spelet](https://github.com/jerrhagen/hallonkriget/releases/latest) för alla. Den är på 36 sidor och går att skriva ut som ett häfte i A5. Hur man spelar med fingrarna står på sidorna 32 till 35. Läs sidorna om de första tio minuterna innan du börjar. Resten går att slå upp i spelet: tryck **B**.

## När det kommer en ny version

![Menyn säger att en ny version finns](bilder/menyn.jpg)

Spelet frågar GitHub när det startar om det finns en nyare version, och säger det i menyn. **Hämta** öppnar sidan i webbläsaren. Ingenting hämtas av sig självt, och spelet skickar ingenting om dig: GitHub ser det GitHub ser när du öppnar sidan själv. Det går att stänga av under Inställningar, Nya versioner.

Packa upp den nya versionen som första gången och släng den gamla mappen. På en Mac: dra den nya till Program och välj Ersätt. På en platta eller en telefon öppnar **Hämta** [webbsidan](https://jerrhagen.github.io/hallonkriget/): tryck på Android där och lägg in filen som första gången, ovanpå den gamla. Ta inte bort den gamla först, för då försvinner dina sparade spel.

**Dina sparade spel, kampanjen och inställningarna ligger kvar**, för de ligger inte i spelets mapp. Under Ladda finns knappen Visa filerna, som öppnar mappen de ligger i:

| | |
| --- | --- |
| Windows | `%APPDATA%\Godot\app_userdata\Hallonkriget` |
| Mac | `~/Library/Application Support/Godot/app_userdata/Hallonkriget` |
| Linux | `~/.local/share/godot/app_userdata/Hallonkriget` |

Spelet sparar också av sig självt: när du lämnar en match, och var femte minut medan du spelar. Skulle det stängas oväntat står det under Fortsätt i menyn, och du är tillbaka där det sparades senast. Under Ladda ligger de tre senaste. En match mot kompisar går inte att fortsätta.

Har spelets regler ändrats går det inte att fortsätta en match som är sparad i den gamla versionen. Då står det under Ladda, med vilken version den hör till. Spela klart den först om den är viktig. Kampanjen påverkas inte: de uppdrag du har klarat är klarade.

## Spela tillsammans

![Värdens lobby med inbjudan, lag och prat](stilprov/flera-lobbyn.jpg)

Två till fyra gårdar kan spela mot varandra eller i lag, och flera kan dela en gård, så att ni kan vara upp till åtta. En av er är **värd** och de andra ansluter till värden. Datorn kan ta de gårdar som blir över.

**Alla ska ha samma version av spelet.** Numret står längst ner i menyn. Har någon en annan säger spelet det, och vem som behöver hämta den nya.

### Du som är värd

1. Välj **Flera spelare** och **Bli värd**. Frågar datorn om spelet får använda nätverket: svara **Tillåt**. På Windows ska både privata och offentliga nätverk vara ikryssade.
2. Vänta ett par sekunder på raden under **Bjud in**. Spelet ber din router släppa in de andra.
3. Tryck på **Kopiera inbjudan** och klistra in den i er chatt. Det är en rad som börjar med `Hallonkriget:`.
4. Välj karta, läger och lag, och tryck på **Starta** när alla är klara.

### Du som ska ansluta

1. Kopiera hela raden som värden skickade.
2. Välj **Flera spelare** och klistra in den i rutan. Tryck på **Anslut**.
3. Välj läger, lag och färg, och tryck på **Klar**. Vill du sköta en gård tillsammans med någon trycker du först på **Dela gård** på den spelarens rad.

Det är allt när det går som det ska. Samma inbjudan fungerar också för den som sitter i samma hem som värden.

### När de andra inte kommer in

I värdens hem sitter en router. Den stänger ute allt som ingen har bett om, och det är bra i vanliga fall. Spelet ber den om att öppna en väg in, men alla routrar går inte med på det. Då står det i rött under **Bjud in**. Prova i den här ordningen:

**1. Låt någon annan vara värd.** Det räcker att en av er har en router som säger ja. Det tar en minut att prova.

**2. Använd ett privat nät.** Det fungerar nästan alltid. Tailscale och ZeroTier är program som får era datorer att tro att de står i samma hem. Bägge har en gratisversion för privat bruk. Spelet har inget med dem att göra, och ni kan ta bort dem efteråt. Välj ett av dem.

Med Tailscale:

1. Alla hämtar programmet på [tailscale.com/download](https://tailscale.com/download), installerar det och loggar in, till exempel med ett konto hos Google, Microsoft eller Apple. Var och en har sitt eget konto.
2. Värden öppnar [login.tailscale.com/admin/machines](https://login.tailscale.com/admin/machines) i webbläsaren, hittar sin egen dator i listan, och väljer **Share** i menyn med de tre punkterna. Skicka länken som kommer till de andra.
3. De andra öppnar länken och tackar ja. Nu ser de värdens dator, och ingenting annat i ert hem.
4. Se till att Tailscale är igång hos alla. Värden går in i lobbyn på nytt, ser raden om att inbjudan fungerar i Tailscale, och kopierar en ny inbjudan.

På det här sättet når de andra värden, men inte varandra. Försvinner värden mitt i matchen får var och en därför spela vidare mot datorn.

Med ZeroTier:

1. Värden skapar ett konto på [zerotier.com](https://www.zerotier.com). Där finns ett nät från början. Det har ett nummer med 16 tecken.
2. Alla hämtar programmet på [zerotier.com/download](https://www.zerotier.com/download/) och startar det. Klicka på dess ikon vid klockan, välj **Join New Network** och klistra in numret.
3. Värden släpper in var och en på nätets sida på webben. I listan över enheter står det **Not Authorized** tills värden har godkänt dem.
4. Värden går in i lobbyn på nytt och kopierar en ny inbjudan.

Här når alla varandra, så matchen klarar att värden försvinner. Namnen på knapparna i de här programmen kan ha ändrats sedan det här skrevs.

**3. Öppna porten i routern för hand.** Det går att göra en gång för alla, men inte hos alla leverantörer.

1. Öppna routerns sida i webbläsaren. Den ligger oftast på `192.168.1.1` eller `192.168.0.1`, och lösenordet står ofta på en lapp under routern.
2. Leta efter något som heter **UPnP** och slå på det. Bli värd igen i spelet. Säger det att vägen in är öppen är du klar.
3. Annars: leta efter **Port forwarding**, **Portvidarebefordran** eller **Virtual server**. Lägg till port **7958**, typ **UDP**, till din dators adress. Den står i lobbyn efter **I samma hem**.
4. Leta efter routerns adress utifrån. Den kallas ofta WAN eller extern IP. Tryck på **Vad gör jag?** i lobbyn och skriv in den, så kommer den med i inbjudan.

Börjar adressen utifrån på 10, 172.16–172.31, 192.168 eller 100.64–100.127 delar du den med andra kunder hos din leverantör. Då hjälper det inte att öppna porten. Gör 1 eller 2, eller fråga leverantören efter en egen publik IP-adress.

### Det spelet säger, och vad du gör

| Det står | Gör så här |
| --- | --- |
| Ingen svarade hos värden | Är värden kvar i lobbyn? Står det där att vägen in är öppen? Svarade värden Tillåt när datorn frågade? |
| Adressen gäller bara hemma hos värden | Du har fått en adress som börjar på 192.168. Be om hela inbjudan |
| Det är en adress i Tailscale, och det är inte igång på den här datorn | Starta Tailscale, logga in och försök igen |
| Ni har olika versioner | Den med det lägsta numret hämtar den nya |
| Alla gårdar är tagna, så du delar gård med Aron | Det finns fyra gårdar. Vill du hellre vara hos någon annan trycker du på **Dela gård** på den spelarens rad. Tar värden bort en dator kan du få en egen |
| Alla platser är tagna | Fler än åtta går inte, med datorerna. Är någon av dem en dator kan värden ta bort den |
| Port 7958 är upptagen | Du har spelet öppet två gånger. Stäng det ena |

### Under matchen

- **Enter** öppnar fältet att skriva i, och Enter igen skickar. Med lag väljer du om alla ska se det eller bara laget.
- **E**, eller knappen Peka, pekar på kartan. Det blir "anfall här" hos en fiende, "hjälp här" på din egen mark och annars "titta här". Är du i ett lag, eller delar gård med någon, är det bara de som ser det.
- **Uppe till höger** står alla som är med. Klicka på ett namn för att se den gården. Bredvid en lagkamrat finns knappen som skickar varor.
- **Mellanslag** pausar för alla. Det syns vem som gjorde det, och vem som helst kan sätta igång igen.
- **Tappar någon kontakten** väntar spelet i 30 sekunder. Sedan tar datorn över gården, om ingen annan sitter kvar på den. Den som ansluter igen senare, med samma inbjudan och samma namn, får tillbaka sin gård.
- **Försvinner värden** blir en av de andra värd och matchen går vidare. Det förutsätter att de andra kan nå varandra: i samma hem, i samma nät i ZeroTier, eller genom en router som släpper in dem. Kan de inte det får var och en frågan om datorn ska spela de andras gårdar.
- **Efter matchen** öppnar värden lobbyn igen med Spela igen, och alla är kvar.

Matchen sparas av sig själv, och ligger under **Repriser** i menyn. Där går det att titta på den med vems ögon man vill.

Säger spelet att matchen har gått isär har två datorer räknat olika. Det ska inte hända. Om det ändå gör det sparas en fil hos var och en, i mappen `spara` (se tabellen ovan). Skicka filerna till Aron.

## Om något går fel

Skicka det här till Aron: vilken version du har (längst ner i menyn), vad du gjorde, och filen `logs/godot.log` i mappen med dina sparade spel (se tabellen ovan). Den säger vad spelet gjorde sista gången det var igång. På en platta eller en telefon går den inte att komma åt: ta en bild av skärmen med **Mätare** påslagen i stället.

Vill du ta bort spelet: släng mappen, eller programmet i Program. Släng också mappen i tabellen om de sparade spelen ska bort.

---

## För Aron: så gör du en ny utgåva

1. Höj `config/version` i `game/project.godot` (i Godot: Projektinställningar, Application, Config, Version) och skriv under en ny rubrik i `CHANGELOG.md` vad som är nytt. Lägg in det i main.
2. Gå till [Actions, Utgåva](https://github.com/jerrhagen/hallonkriget/actions/workflows/utgava.yml) och tryck på **Run workflow**. Programmen byggs, startas på Windows, Mac och Linux, och läggs som ett utkast som bara du ser. Apk:n provas på en låtsad platta. Det tar runt en halvtimme, eller upp till en timme om GitHub inte har någon Mac med Apple-processor ledig.
3. Gå till [Releases](https://github.com/jerrhagen/hallonkriget/releases), läs utkastet och tryck på **Publish release**. Står det överst att det inte ska ges ut fattas Android, och då ska det göras om först. Då kan kompisarna hämta den, och deras spel säger till i menyn.

Blir körningen röd, vill du ångra något, eller vill du veta hur det hänger ihop: [utgavor.md](utgavor.md).

## För Aron: så får du filen till surfplattan

Den följer med i utgåvan ([utgavor.md](utgavor.md), Surfplattan). Vill du ha en däremellan, för att prova något nytt:

1. Gå till [Actions, Export](https://github.com/jerrhagen/hallonkriget/actions/workflows/export.yml), tryck på **Run workflow** och låt det stå **allt**. Det tar ungefär en halvtimme.
2. Öppna körningen när den är klar. Längst ner under **Artifacts** ligger `Hallonkriget-0.9.0-android.apk`. Tryck på den, så hämtas den. Du måste vara inloggad på GitHub, och filen ligger kvar i 90 dagar.
3. Lägg den i Drive och öppna den på plattan, som ovan. Du kan också logga in på GitHub i plattans webbläsare och hämta den där direkt.

**Plattan och datorerna måste ha samma version, samma regler och samma speldata.** Ta alla filerna ur samma utgåva, eller ur samma körning.

**En ny fil läggs in ovanpå den gamla**, och sparade spel är kvar, om bägge är signerade med den fasta nyckeln. Säger plattan att appen inte går att installera är den som ligger där signerad med en annan nyckel. Det gäller filerna som gjordes innan nyckeln fanns: ta bort appen en gång, och lägg in den nya. Vilken nyckel en fil har står i loggen från körningen, och hur nyckeln läggs in står i [utgavor.md](utgavor.md).
