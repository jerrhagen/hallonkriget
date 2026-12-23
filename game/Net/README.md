# game/Net

Spelets sida av multiplayer. Logiken ligger i `net/`; här finns ENet, matchen som spelscenen kör och ett prov med riktiga processer.

| Fil | Vad |
|---|---|
| `IMatch.cs` | Det spelscenen, vyn och gränssnittet använder av en match |
| `LocalMatch.cs` | En match på den här datorn |
| `NetMatch.cs` | En match mot andra |
| `NetGame.cs` | Vägen in: `Host`, `Join`, `Update`, och texter när det tar slut |
| `EnetTransport.cs` | Transporten med `ENetConnection`, port 7958 (UDP). Den som blir värd mitt i matchen öppnar 7958 plus sitt spelarnummer (`EnetHeirs`) |
| `Natprov.tscn`, `natprov.py` | Provet |

## Så används det

```csharp
// Lobbyn
HostSession host = NetGame.Host(data, "Aron", map, Faction.Torpet);   // InvalidOperationException om porten är upptagen
ClientSession guest = NetGame.Join(data, "Kalle", "100.64.0.3");      // eller "adress:port"

session.LobbyChanged += ...;   // session.Lobby.Slots: namn, läger, människa eller dator, klar
guest.Choose(Faction.Storgarden, ready: true);
host.SetMap(map); host.SetFaction(f); host.AddComputer(f, svårighet); host.Remove(plats);
if (host.CanStart) host.Start(seed);

session.MatchStarted += () => { NetGame.SetNext(new NetMatch(session)); /* byt till Gard.tscn */ };
session.Ended += orsak => NetGame.Explain(orsak);

// Varje bildruta i lobbyn. I matchen gör NetMatch.Update det.
NetGame.Update(session);
```

Skapa `NetMatch` i `MatchStarted`, inte senare: den sparar reprisen om spelen går isär. `Dispose` lämnar matchen och ska anropas när spelaren går därifrån eller stänger fönstret, annars väntar de andra i 30 sekunder.

`NetMatch.Notice` är texten spelaren ska se ("Väntar på Kalle, 22 s"), eller null. `Speed` går inte att ändra och är 0 medan matchen står still.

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

Den som startar om spelet och ansluter med samma namn inom 30 sekunder kommer rakt in i matchen igen.

## Provet

Två Godot-processer utan fönster spelar mot varandra över localhost och klickar på måfå:

```
python game/Net/natprov.py                        # 3 minuter i normal fart
python game/Net/natprov.py --fall alla --takt 4   # alla fallen, klockan fyra gånger så fort
```

Fallen är `normal`, `avvik` (ett planterat fel), `ater` (gästens process dödas och startas om), `frys` (gästen står still tills förbindelsen bryts) och `overtag` (gästen kommer aldrig tillbaka), `vardgar` och `varddod` (tre spelare, och värden lämnar eller dödas: en gäst blir värd och de två spelar klart). Skriptet jämför kontrollsumman var tionde tick och sedan repriserna med `jamfor`, och svarar med 0 om allt gick bra. Projektet ska vara importerat och byggt (se `CLAUDE.md`), och `--godot` eller `GODOT` pekar ut Godot om det inte ligger på standardplatsen. Testerna i `net.tests/` prövar samma saker i minnet, med fyra spelare, fördröjning och omkastning.

## Över internet

Värden öppnar UDP-port 7958 i sin router, eller så går alla med i samma virtuella nätverk (Tailscale eller ZeroTier) och ansluter till värdens adress där. Windows brandvägg frågar första gången. Det här är inte provat mellan två datorer än.
