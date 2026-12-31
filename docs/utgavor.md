# Utgåvor

Hur en ny version blir till och når kompisarna. Kortversionen för den som bara ska trycka på knappen står sist i [installera.md](installera.md).

## Versionen

Numret står på ett ställe: `config/version` i `game/project.godot`. Därifrån tar programmet (`GameVersion.Current`), filens egenskaper i Windows, Info.plist på Mac, filnamnen och utgåvan sitt nummer. Menyn, lobbyn, sparfilerna och repriserna visar det.

Tre tal. Det tredje höjs när något är rättat. Det andra höjs när det finns något nytt, och alltid när `Replay.RulesVersion` har höjts sedan förra utgåvan, för då går de gamla sparfilerna inte att öppna. 1.0.0 är när Aron tycker att spelet är färdigt.

`CHANGELOG.md` har en rubrik per version, nyast överst, skriven för den som spelar. Den som gör något som märks i spelet lägger till en rad under den översta. `VersionTests` faller om den översta rubriken inte är versionen i `project.godot`.

Android jämför inte namnet utan ett heltal, `version/code`. Det räknas ut ur numret när apk:n byggs (`tablet_preset` i `tools/exportera.py`): 0.9.1 blir 901 och 1.0.0 blir 10000. Därför går en äldre utgåva inte att lägga över en nyare. Två byggen av samma version får samma tal, och de går att byta fram och tillbaka.

Vad numret avgör:

| | Vad som krävs |
| --- | --- |
| Spela tillsammans | Exakt samma version. Spelet säger vem som har den äldre |
| Öppna en sparfil eller en repris | Samma regler (`RulesVersion`) och samma speldata. Versionen står i filen, så att listan kan säga vilken som behövs |
| Kampanjen och inställningarna | Ingenting. De följer med |

## Gången

1. Höj versionen, skriv i `CHANGELOG.md`, slå ihop till main.
2. Actions, **Utgåva**, Run workflow (`gh workflow run utgava.yml`). Låt Android stå på ja (se Surfplattan). Att pusha taggen `v0.9.0` gör samma sak.
3. Läs utkastet under Releases och tryck på **Publish release**. Först då finns versionen för någon annan.

Flödet (`.github/workflows/utgava.yml`) gör det här:

- **kontroll:** är versionen tre tal, är taggen samma, står det något i `CHANGELOG.md`, och är versionen inte redan utgiven?
- **program** (`export.yml`, som också går att köra ensam): bygger de tre paketen på Linux, signerar Mac-programmet på en Mac, och startar varje paket två gånger på sitt system med `tools/provstart.py`, på en maskin där .NET är undanflyttad.
- **utkast:** `tools/utgava.py samla` lägger ihop paketen, handboken om `docs/handbok/` finns, `kontrollsummor.txt` och texten. Den vägrar om något inte har startat, eller om en fil inte är just den som startades. Sedan läggs allt upp som ett utkast. Finns det redan ett utkast för versionen byts filerna i det. Något som är publicerat rörs aldrig.

De tre paketen ligger också längst ner på körningens sida, under Artifacts. De är just de filer som läggs upp i en utgåva, inte packade en gång till. Det kräver att man är inloggad på GitHub, så till en kompis duger bara utgåvan.

Inget av detta körs när någon pushar till en gren eller öppnar en pull request. Repot är publikt, så maskinerna kostar inget.

När utkastet publiceras skapar GitHub taggen, och den startar flödet en gång till. Körningen ser att versionen är utgiven och slutar efter några sekunder.

På en annan gren än main görs allt utom att lägga upp utkastet. Så går flödet att prova.

## Webbsidan

[jerrhagen.github.io/hallonkriget](https://jerrhagen.github.io/hallonkriget/) har en knapp per system, och knapparna leder till filerna i den senaste publicerade utgåvan. När en utgåva publiceras, ändras eller tas bort bygger flödet Webbsidan om sidan. Det tar ett par minuter, och inget behöver göras för hand. Det nya i versionen och de äldre versionerna går att fälla ut på sidan, ur `CHANGELOG.md` i main. Blir det rött ligger den förra sidan kvar: tryck på Re-run jobs, eller kör `gh workflow run webbsidan.yml`.

Android får en knapp när utgåvan har en fil som slutar på `-android.apk`, och bara då. Mer om sidan står i [webb/README.md](../webb/README.md).

## Surfplattan

Apk:n till Android, för plattan och telefonen, följer med i utgåvan. Aron bestämde det den 27 december 2026 ([beslut.md](beslut.md)). Utgåva har ett val, Android, som står på ja. Med nej byggs apk:n inte och nämns inte.

Tre villkor ska vara uppfyllda för att apk:n ska läggas upp:

- provet i emulatorn gick igenom
- filen är byggd i samma körning som den som provades
- den är signerad med den fasta nyckeln (fingeravtrycket nedan).

Annars blir körningen röd. **Utkastet läggs upp ändå, men överst står "Ge inte ut det här utkastet: Android fattas", och varför.** Gör då så här:

- **Provet föll:** se efter i loggen för `surfplatta` om det var spelet eller provet. Tryck på Re-run failed jobs. Går det igenom då får utkastet apk:n och en ny text. Faller det igen: rätta felet och kör hela flödet igen.
- **Fel nyckel:** se Nyckeln till apk:n nedan, och kör sedan hela flödet igen.

Flödet tar ungefär tre kvart, för provet i emulatorn tar 35 till 45 minuter. En tagg gör som valet ja.

**Export** (Actions, Run workflow) gör apk:n utan en utgåva, när någon ber om det. Under `vad` väljer man allt, bara datorerna eller bara plattan. Jobbet `surfplatta` bygger `Hallonkriget-0.9.0-android.apk`, och samma spel för en vanlig datorprocessor som det startar i en Android-emulator: menyn, en gård, fingrar, mus, hemknappen och en match mot en dator (`tools/surfplatta_prov.py`). Hur det gick skrivs i `prov-android.json`, som utgåvan går på. Provet föll om jobbet är rött, men apk:n ligger ändå under Artifacts.

Plattan och datorerna måste ha samma version, regler och speldata för att spela mot varandra. Ta alla filerna ur samma körning.

### Nyckeln till apk:n

Android byter bara ut ett program mot ett som är signerat med samma nyckel. Därför finns en fast nyckel, som ligger som två hemligheter i repots inställningar (Settings, Secrets and variables, Actions, New repository secret):

| Namn | Vad som ska stå där |
|---|---|
| `ANDROID_KEYSTORE_BASE64` | Nyckelfilen (PKCS12) som text i base64, på en rad |
| `ANDROID_KEYSTORE_PASSWORD` | Lösenordet. Det är samma för filen och för nyckeln i den |

Nyckeln heter `hallonkriget` inne i filen (alias). Det är ingen hemlighet och står i `tools/exportera.py`.

- **Hemligheterna finns:** Export signerar med den fasta nyckeln, och en ny apk går att lägga in ovanpå den förra. Sparade spel och inställningar är kvar. Provat i emulatorn den 27 december: 0.9.1 ovanpå 0.9.0, signerade med samma provnyckel, lät alla 65 filer ligga orörda, och menyn visade Fortsätt. En apk med en annan nyckel avvisades, och då är också allt kvar. Bägge var byggda ur samma kod, så provet säger inget om sparfiler från en äldre utgåva.
- **De finns inte:** allt fungerar ändå. En nyckel görs vid bygget och kastas, och då måste den gamla appen tas bort först, med sina sparade spel.
- **Bara den ena finns, eller nyckeln går inte att öppna:** jobbet `surfplatta` blir rött och säger vilket. Ingen apk görs.

Steget Exportera skriver vilken nyckel det blev och certifikatets fingeravtryck: `Signerad med den fasta nyckeln. Certifikatets SHA-256: ...`. Arons nyckel, gjord den 26 december 2026, ska ge

```
EC:0B:82:BC:FA:B1:DF:72:5F:93:C8:1C:40:88:16:65:21:45:D4:E5:FE:55:AA:1A:62:EA:BE:A5:EA:C9:A5:22
```

Så görs en nyckel (Linux eller Mac, kräver Java). Lösenordet slumpas och ska aldrig vara ett man hittar på:

```
openssl rand -base64 24 | tr -d '\n' > losenord.txt
keytool -genkeypair -storetype PKCS12 -keystore hallonkriget.p12 -alias hallonkriget -keyalg RSA -keysize 4096 \
    -validity 10000 -dname "CN=Hallonkriget" -storepass:file losenord.txt
base64 < hallonkriget.p12 | tr -d '\n' > hallonkriget.txt         # det här är ANDROID_KEYSTORE_BASE64
keytool -list -v -keystore hallonkriget.p12 -storepass:file losenord.txt | grep SHA256:      # fingeravtrycket
```

Filerna får aldrig checkas in: repot är publikt, och den som har nyckeln kan göra en apk som plattan tar för vår. Spara dem på ett ställe till än i GitHub, för en hemlighet där går att byta men inte att läsa. Den som tappar bort nyckeln gör en ny, och då måste appen tas bort från plattorna en gång till.

## När körningen blir röd

- **`surfplatta` eller steget "Är Android med?" är rött, och utkastet finns.** Ge inte ut det: apk:n dög inte och är inte med. Se Surfplattan ovan.
- **Bara `apple-1`, `apple-2` eller `apple-3` är röda eller avbrutna, och utkastet finns.** GitHub hade ingen Mac med Apple-processor ledig. Ett sådant jobb avbryts efter en kvart, och då räknar GitHub hela körningen som misslyckad. Tre försök görs, på två olika etiketter. Allt annat är klart, och texten i utkastet säger att Apple-processor inte är provad. Tryck på Re-run failed jobs för att försöka igen: utkastet får den nya texten. Eller kör hela flödet en gång till, eller prova filen på en egen Mac.
- **`apple-1` startade men provet föll.** Då duger programmet inte, och inget utkast läggs upp. Skälet står i loggen, med systemets egen felrapport.
- **Något annat är rött.** Felet står i rött överst på körningens sida.

## På egen dator

```
python tools/exportera.py                       # alla tre paketen i bygge/ (kräver Godots exportmallar)
python tools/provstart.py bygge/Hallonkriget-0.9.0-windows.zip --namn=windows   # startar det som en kompis gör
python tools/utgava.py kontrollera              # går det att göra en utgåva?
python tools/utgava_prov.py                     # verktygens egna prov
python art/guide.py                             # bilderna i installera.md
```

Mac-programmet heter `-mac-osignerad.zip` när det är byggt på något annat än en Mac, och startar inte på Apple-processor förrän `tools/signera_mac.sh` har körts på en Mac.

## Om en version är dålig

Publicera en rättad med högre nummer: spelen säger till om den. Ta inte tillbaka ett nummer, och byt inte filerna i en utgåva som är publicerad, för då finns det två olika spel med samma version, och de går isär när de spelar mot varandra. Är den farlig att ha kvar: ta bort utgåvan under Releases, så föreslår menyn den förra igen. På Android måste den nyare appen avinstalleras innan den förra går att lägga in, och då försvinner det sparade.

## Varningarna

Windows och Mac varnar för att programmen inte är signerade av någon som de känner till. Det går att köpa sig fri, men för fem kompisar är det inte värt det, och inget konto är skapat:

- **Mac:** Apple Developer Program, 99 dollar om året. Då kan programmet signeras och notariseras, och startar med ett dubbelklick. Det är `tools/signera_mac.sh` som skulle ändras.
- **Windows:** en signatur från till exempel Azure Trusted Signing, mot en månadsavgift. SignPath signerar gratis åt projekt med öppen källkod, efter ansökan. Varningen försvinner först när tillräckligt många har kört programmet.

- **Android:** telefonen frågar om man får installera okända appar, och Play Protect kan varna. **Under 2027 räcker det inte längre att svara ja.** Google kräver sedan den 30 september 2026 att den som gör en app är registrerad, i Brasilien, Indonesien, Singapore och Thailand. Än så länge gäller det bara vissa appbutiker, inte appar som hämtas direkt, men under 2027 ska det gälla alla appar i hela världen. Datumet är inte sagt. Läst den 27 december 2026 på [developer.android.com](https://developer.android.com/developer-verification/guides/faq). Det finns tre vägar, och Aron väljer:
  - ett konto för begränsad spridning. Det är gratis, kräver ingen legitimation och räcker till 50 telefoner, som godkänns var för sig med en länk eller en QR-kod
  - ett fullt konto för 25 dollar, utan gräns för antalet
  - inget konto. Då får var och en slå på utvecklarläget och Googles väg för oregistrerade appar, med ett dygns väntan, eller installera från en dator med `adb install`

Det finns ingen installerare. Den hade gett samma varning, och bara lagt till en genväg och en avinstallation.
