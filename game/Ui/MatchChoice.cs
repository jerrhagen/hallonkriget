using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using SimReplay = Hallonkriget.Sim.Replay.Replay;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Det man väljer på sidan Nytt spel: karta, läger, svårighetsgrad, frö och hur många grannar datorn spelar.
/// Fler grannar än kartan rymmer betyder alla.
/// </summary>
public sealed record MatchChoice(string Map, Faction Faction, Difficulty Difficulty, ulong Seed, int Neighbours = MatchChoice.Everyone)
{
    public const int Everyone = 99;

    /// <summary>Vanlig start eller snabbstart, för alla i matchen.</summary>
    public MatchStart Start { get; init; }

    /// <summary>Räknas hallonsnåret, eller bara förråden?</summary>
    public VictoryRule Victory { get; init; }

    /// <summary>Syns allt på kartan, eller bara det som någon av de egna ser?</summary>
    public SightRule Sight { get; init; }

    /// <summary>Finns platserna på kartan, som Algot och Holger slåss om?</summary>
    public PlaceRule Places { get; init; }

    /// <summary>Uppdraget i kampanjen. Då kommer resten ur uppdragets fil.</summary>
    public string? Mission { get; init; }

    public static MatchChoice ForMission(string id) => new("", Faction.Torpet, Difficulty.Normal, 1) { Mission = id };

    public LocalMatch Begin(GameData data) => Mission is not null
        ? new(data, data.Campaign.Find(Mission) ?? throw new KeyNotFoundException($"Inget uppdrag heter {Mission}"))
        : new(data, GameFiles.LoadMap(Map), Seed, Faction, Difficulty, Neighbours, Start, Victory, Sight, Places);

    /// <summary>
    /// Datorn spelar alla gårdarna, för skärmbilder och för att titta på. En sparfil utan ett enda tick är en
    /// match som just ska börja, så uppsättningen går samma väg som en laddad match. Med lag (från 1) för varje gård går också
    /// en lagmatch att prova utan lobbyn.
    /// </summary>
    public LocalMatch StartPosed(GameData data, bool computer, IReadOnlyList<byte> teams)
    {
        var map = GameFiles.LoadMap(Map);
        var players = LocalMatch.Players(map, Faction, Difficulty, Neighbours, computer);
        for (int i = 0; i < players.Length && i < teams.Count; i++) players[i] = players[i] with { Team = teams[i] };
        var setup = MatchSetup.OnMap(Seed, map, data, players) with { Start = Start, Victory = Victory, Sight = Sight, Places = Places };
        return LocalMatch.Read(SimReplay.For(setup).ToBytes(), data);
    }

    /// <summary>Samma karta, läger, grannar och svårighetsgrad som i en match, med ett nytt frö.</summary>
    public static MatchChoice Again(SimReplay replay) => replay.MissionId.Length > 0 ? ForMission(replay.MissionId) : new(replay.Map.Id, replay.Players[0].Faction,
        replay.Players.Count > 1 ? replay.Players[1].Difficulty : Difficulty.Normal, RandomSeed(), replay.Players.Count - 1) { Start = replay.Start, Victory = replay.Victory, Sight = replay.Sight, Places = replay.Places };

    public static ulong RandomSeed() => (ulong)Random.Shared.Next(1, 10000);
}

/// <summary>En karta i data/maps med det namn den visas med.</summary>
public sealed record MapInfo(string Name, MapDef Map)
{
    private static List<MapInfo>? _all;

    /// <summary>
    /// Kartorna med minst två startplatser: de för två först, sedan i bokstavsordning, och slagfälten sist. En karta som inte går att
    /// läsa hoppas över. Filerna läses en gång.
    /// </summary>
    public static IReadOnlyList<MapInfo> ForMatch() => _all ??= Read();

    private static List<MapInfo> Read()
    {
        var list = new List<MapInfo>();
        foreach (var path in Directory.GetFiles(Path.Combine(GameFiles.DataDir, "maps"), "*.json"))
        {
            try
            {
                var map = MapDef.Parse(File.ReadAllText(path));
                if (map.Starts.Length >= 2) list.Add(new MapInfo(map.Name.Length > 0 ? map.Name : Pretty(map.Id), map));
            }
            catch (Exception ex) when (ex is GameDataException or JsonException or KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException)
            {
                Godot.GD.PrintErr($"Kartan {path} går inte att läsa: {ex.Message}");
            }
        }
        return list.OrderBy(m => m.Map.IsBattlefield).ThenBy(m => m.Map.Starts.Length).ThenBy(m => m.Name, StringComparer.Ordinal).ToList();
    }

    /// <summary>Är kartan ett slagfält, med arméer och inga gårdar?</summary>
    public static bool IsField(string? id) => ForMatch().Any(m => m.Map.Id == id && m.Map.IsBattlefield);

    /// <summary>Namnet på en karta som kommer från en sparfil eller en lobby, där bara id:t finns.</summary>
    public static string NameOf(string id) => ForMatch().FirstOrDefault(m => m.Map.Id == id)?.Name ?? Pretty(id);

    private static string Pretty(string id) => id.Length == 0 ? "" : char.ToUpperInvariant(id[0]) + id[1..].Replace('_', ' ');
}
