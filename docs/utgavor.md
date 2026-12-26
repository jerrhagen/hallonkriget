# Utgåvor

Hur en ny version blir till och når kompisarna. Kortversionen för den som bara ska trycka på knappen står sist i [installera.md](installera.md).

## Versionen

Numret står på ett ställe: `config/version` i `game/project.godot`. Därifrån tar programmet (`GameVersion.Current`), filens egenskaper i Windows, Info.plist på Mac, filnamnen och utgåvan sitt nummer. Menyn, lobbyn, sparfilerna och repriserna visar det.

Tre tal. Det tredje höjs när något är rättat. Det andra höjs när det finns något nytt, och alltid när `Replay.RulesVersion` har höjts sedan förra utgåvan, för då går de gamla sparfilerna inte att öppna. 1.0.0 är när Aron tycker att spelet är färdigt.

`CHANGELOG.md` har en rubrik per version, nyast överst, skriven för den som spelar. Den som gör något som märks i spelet lägger till en rad under den översta. `VersionTests` faller om den översta rubriken inte är versionen i `project.godot`.

Vad numret avgör:

| | Vad som krävs |
| --- | --- |
| Spela tillsammans | Exakt samma version. Spelet säger vem som har den äldre |
| Öppna en sparfil eller en repris | Samma regler (`RulesVersion`) och samma speldata. Versionen står i filen, så att listan kan säga vilken som behövs |
| Kampanjen och inställningarna | Ingenting. De följer med |

## Gången

1. Höj versionen, skriv i `CHANGELOG.md`, slå ihop till main.
2. Actions, **Utgåva**, Run workflow (`gh workflow run utgava.yml`). Att pusha taggen `v0.9.0` gör samma sak.
3. Läs utkastet under Releases och tryck på **Publish release**. Först då finns versionen för någon annan.

Flödet (`.github/workflows/utgava.yml`) gör det här:

- **kontroll:** är versionen tre tal, är taggen samma, står det något i `CHANGELOG.md`, och är versionen inte redan utgiven?
- **program** (`export.yml`, som också går att köra ensam): bygger de tre paketen på Linux, signerar Mac-programmet på en Mac, och startar varje paket två gånger på sitt system med `tools/provstart.py`, på en maskin där .NET är undanflyttad.
- **utkast:** `tools/utgava.py samla` lägger ihop paketen, handboken om `docs/handbok/` finns, `kontrollsummor.txt` och texten. Den vägrar om något inte har startat, eller om en fil inte är just den som startades. Sedan läggs allt upp som ett utkast. Finns det redan ett utkast för versionen byts filerna i det. Något som är publicerat rörs aldrig.

De tre paketen ligger också längst ner på körningens sida, under Artifacts. De är just de filer som läggs upp i en utgåva, inte packade en gång till. Det kräver att man är inloggad på GitHub, så till en kompis duger bara utgåvan.

Inget av detta körs när någon pushar till en gren eller öppnar en pull request. Repot är publikt, så maskinerna kostar inget.

När utkastet publiceras skapar GitHub taggen, och den startar flödet en gång till. Körningen ser att versionen är utgiven och slutar efter några sekunder.

På en annan gren än main görs allt utom att lägga upp utkastet. Så går flödet att prova.

## Surfplattan

Apk:n till Android är ett prov och **hör inte till utgåvan**. Utgåva bygger den inte och frågar inte efter den.

**Export** (Actions, Run workflow) gör den när någon ber om det. Under `vad` väljer man allt, bara datorerna eller bara plattan. Jobbet `surfplatta` bygger `Hallonkriget-0.9.0-android.apk`, och samma spel för en vanlig datorprocessor som det startar i en Android-emulator: menyn, en gård, fingrar, mus, hemknappen och en match mot en dator (`tools/surfplatta_prov.py`). Provet föll om jobbet är rött, men apk:n ligger ändå under Artifacts.

Plattan och datorerna måste ha samma version, regler och speldata för att spela mot varandra. Ta alla filerna ur samma körning.

Nyckeln görs vid varje bygge och kastas, så en ny apk går inte att lägga över en gammal på plattan. En fast nyckel ordnar det: `tools/exportera.py` använder den som `GODOT_ANDROID_KEYSTORE_RELEASE_PATH`, `_USER` och `_PASSWORD` pekar ut. I GitHub Actions skulle den ligga som en hemlighet i repots inställningar och läggas i en fil i steget Exportera. Den får aldrig checkas in, och den som tappar bort den är tillbaka där vi är nu.

## När körningen blir röd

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

Publicera en rättad med högre nummer: spelen säger till om den. Ta inte tillbaka ett nummer, och byt inte filerna i en utgåva som är publicerad, för då finns det två olika spel med samma version, och de går isär när de spelar mot varandra. Är den farlig att ha kvar: ta bort utgåvan under Releases, så föreslår menyn den förra igen.

## Varningarna

Windows och Mac varnar för att programmen inte är signerade av någon som de känner till. Det går att köpa sig fri, men för fem kompisar är det inte värt det, och inget konto är skapat:

- **Mac:** Apple Developer Program, 99 dollar om året. Då kan programmet signeras och notariseras, och startar med ett dubbelklick. Det är `tools/signera_mac.sh` som skulle ändras.
- **Windows:** en signatur från till exempel Azure Trusted Signing, mot en månadsavgift. SignPath signerar gratis åt projekt med öppen källkod, efter ansökan. Varningen försvinner först när tillräckligt många har kört programmet.

Det finns ingen installerare. Den hade gett samma varning, och bara lagt till en genväg och en avinstallation.
