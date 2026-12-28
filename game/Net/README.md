# game/Net

Spelets sida av multiplayer. Logiken ligger i `net/`; här finns ENet, matchen som spelscenen kör och ett prov med riktiga processer.

| Fil | Vad |
|---|---|
| `IMatch.cs` | Det spelscenen, vyn och gränssnittet använder av en match |
| `LocalMatch.cs` | En match på den här datorn |
| `NetMatch.cs` | En match mot andra. `Situation` säger vad som är fel just nu, och `Marked` att någon har pekat på kartan. `LocalPlayer` är gården och `LocalSeat` platsen (`net/README.md`, Platser och gårdar); det den som delar gård med en gör kommer i `Picked` och `MateOrdered` och ritas av `game/Ui/MapMarks.Mates.cs` |
| `ReplayMatch.cs` | En sparad match att titta på |
| `NetGame.cs` | Vägen in: `Host`, `Join`, `Update`, tillbaka till en match eller lobbyn, och texter när det tar slut |
| `Talk.cs` | Pratet från lobbyn till lobbyn igen, med det spelet själv säger om de andra |
| `EnetTransport.cs` | Transporten med `ENetConnection`, port 7958 (UDP): en pålitlig kanal och en snabb. Den som blir värd mitt i matchen öppnar 7958 plus sitt spelarnummer (`EnetHeirs`) |
| `RouterPort.cs`, `OwnAddresses.cs` | Porten i routern med UPnP, och datorns egna adresser |
| `HomeSearch.cs`, `EnetCall.cs` | En platta letar efter värdar i samma hem. Värden märker ingenting och behöver inget nytt |
| `Natprov.tscn`, `natprov.py`, `storning.py` | Provet mellan processer, och en dålig ledning att lägga emellan |

## Så används det

```csharp
// Lobbyn
HostSession host = NetGame.Host(data, "Aron", map, Faction.Torpet);   // InvalidOperationException om porten är upptagen
ClientSession guest = NetGame.Join(data, "Kalle", Invite.Read(rad).Places);   // eller Invite.ReadAddress("adress:port")

session.LobbyChanged += ...;   // session.Lobby.Slots: namn, läger, människa eller dator, klar
guest.Choose(Faction.Storgarden, ready: true);
session.Sit("Aron");           // dela gård med Aron; Sit("") tar en egen igen
host.SetMap(map); host.SetFaction(f); host.AddComputer(f, svårighet); host.Remove(plats);
if (host.CanStart) host.Start(seed);

session.MatchStarted += () => { NetGame.SetNext(new NetMatch(session)); /* byt till Gard.tscn */ };
session.Ended += orsak => NetGame.Explain(session);   // vad som hände, och vad man gör åt det

// Varje bildruta i lobbyn. I matchen gör NetMatch.Update det.
NetGame.Update(session);
```

Skapa `NetMatch` i `MatchStarted`, inte senare: den sparar reprisen om spelen går isär. `Dispose` lämnar matchen och ska anropas när spelaren går därifrån eller stänger fönstret, annars väntar de andra i 30 sekunder.

`NetMatch.Situation` är det spelaren ska se (vem vi väntar på, pausen, att vi är ensamma kvar), och `NetSign` visar den. `Speed` går inte att ändra och är 0 medan matchen står still.

Efter matchen öppnar värden lobbyn igen med `GoToLobby`, och de andra följer med när de trycker på Till lobbyn. `Gard.LobbyRequested` visar menyn, där `LobbyPage` hämtar sessionen med `TakeLobby`.

Tar matchen slut för att förbindelsen gör det sparas reprisen som `avbruten_<tid>_spelare<n>.hkr` i samma mapp. Går spelen isär sparar varje spelare `user://spara/avvikelse_<tid>_tick<n>_spelare<n>.hkr`. Samla in filerna och kör

```
dotnet run --project sim.cli -- jamfor a.hkr b.hkr
```

som säger första tick där de skiljer sig, om det var kommandona eller räkningen, och vilken av filerna som inte stämmer med en uppspelning här.

Lobbyn är `game/Ui/LobbyPage.cs`. Den äger sessionen tills matchen börjar; `Gard` hämtar matchen med `TakeNext` och lämnar den när scenen stängs. Två fönster på samma dator:

```
godot --path game -- --lobby=vard --namn=Aron
godot --path game -- --lobby=127.0.0.1 --namn=Kalle
```

`--takt=8` låter matchen gå åtta gånger så fort; alla fönstren ska ha samma. Den som startar om spelet och ansluter med samma namn kommer in i matchen igen, också efter att datorn har tagit över.

## Provet

Två Godot-processer utan fönster spelar mot varandra över localhost och klickar på måfå (i `delad` och `deladdod` delar några av dem gård):

```
python game/Net/natprov.py                        # 3 minuter i normal fart
python game/Net/natprov.py --fall alla --takt 4   # alla fallen, klockan fyra gånger så fort
python game/Net/natprov.py --fall fyra --sikt     # värden väljer Bara det man ser, och alla ska få det
python game/Net/natprov.py --platser              # värden väljer platserna på kartan, och alla ska få det
```

Fallen står överst i `natprov.py`. Med `--mot mapp` möts två versioner av spelet i stället: mappen är en byggd kopia av repot från en annan tid. `storning` och `avbrott` är de som liknar en riktig kväll: fyra spelare där var gäst har sin egen dåliga ledning genom `storning.py`, 100–300 ms åt vart håll, i oordning och med 3 procent förluster. Skriptet jämför kontrollsumman var tionde tick och sedan repriserna med `jamfor`, och svarar med 0 om allt gick bra. Projektet ska vara importerat och byggt (se `CLAUDE.md`), och `--godot` eller `GODOT` pekar ut Godot om det inte ligger på standardplatsen. Testerna i `net.tests/` prövar samma saker i minnet, med fyra spelare, fördröjning och omkastning.

## Över internet

Värden ber routern öppna porten med UPnP (`RouterPort`, i en egen tråd med Godots klass), och får samtidigt veta hemmets adress utifrån. Porten är lånad i en timme och förnyas; den stängs när värden slutar. Inbjudan (`net/Invite.cs`) har alla adresser som kan fungera: den yttre, ett privat näts och hemmets. Gästen provar alla på en gång och tar den som svarar först, så samma rad fungerar i samma hem och utifrån.

`tools/internetprov.py` ställer upp två hem med var sin router på en Linuxdator (nätverksnamnrum, nftables och miniupnpd) och spelar riktiga matcher mellan dem: med UPnP, med stängd router, med porten öppnad för hand, bakom leverantörens router, i ett privat nät och i samma hem.

**Hålslagning utan server** provades där också (`--fall halslag`) och är inte med i spelet. Den går bara om bägge routrarna behåller portnumret när de översätter, och bägge måste veta den andras adress och börja samtidigt. Byter värdens router port, eller sitter värden bakom leverantörens router, kommer inget fram. Att få veta porten utifrån kräver en server att fråga, och en sådan vill vi inte ha. Då är ett privat nät enklare för den som spelar, och det fungerar i fler fall.

Inget av det här är prövat mellan två riktiga hem än.
