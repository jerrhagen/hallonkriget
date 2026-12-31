using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Hallonkriget.Sim.Battlefield;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Replay;

/// <summary>
/// En reprisfil: allt som behövs för att spela upp en match igen. Matchens uppsättning (frö,
/// karta, spelare), alla kommandon i den ordning de gavs, och kontrollsummor längs vägen.
/// Sparfiler är reprisfiler: att ladda är att spela upp kommandona till sista ticket.
///
/// Formatet: "HKREPRIS", formatversion, regelversion, spelets version, datans kontrollsumma, fröet, uppdragets id, hur matchen börjar och går att vinna, vad man ser, platserna,
/// uppsättningen (kartan med sina höjder och arméer, spelarna), kommandona med CommandCodec, kontrollsummorna och sista ticket. Heltal som zigzag-varint. De fyra första ändras
/// aldrig, så att varje version av spelet kan säga vilken version en fil kommer från (ReplayHeader).
/// </summary>
public sealed class Replay
{
    private static readonly byte[] Magic = Encoding.ASCII.GetBytes("HKREPRIS");

    /// <summary>
    /// Filformatets version. Höjs när filens uppbyggnad ändras. 3: uppdragets id efter fröet. 4: hur matchen börjar efter det. 5: spelets
    /// version efter regelversionen. 6: hur matchen går att vinna efter hur den börjar, och snåret efter tomterna. 7: lag, namn och färger.
    /// 8: kartans höjder efter snåret. 9: vad spelarna ser efter hur matchen går att vinna. 10: valet av platser efter det, och kartans platser
    /// efter höjderna. 11: arméerna på ett slagfält efter platserna. Filer från format 2 går att läsa.
    /// </summary>
    public const int FormatVersion = 11;
    private const int WithoutMission = 2, WithoutStart = 3, WithoutVersion = 4, WithoutVictory = 5, WithoutTeams = 6, WithoutHeights = 7, WithoutSight = 8, WithoutPlaces = 9, WithoutArmies = 10;

    /// <summary>
    /// Reglernas version. Höjs med flit när en ändring i simuleringen gör att gamla repriser spelas
    /// upp annorlunda. Reprisregressionen kräver att sparade repriser med samma version stämmer.
    /// </summary>
    public const int RulesVersion = 39;

    /// <summary>Så här ofta sparas en kontrollsumma, i tick, om inget annat sägs.</summary>
    public const int ChecksumInterval = 100;

    /// <summary>Hur ofta den här inspelningen sparar en kontrollsumma. Multiplayer sparar tätare.</summary>
    public int Interval { get; init; } = ChecksumInterval;

    public int Rules { get; }

    /// <summary>Versionen av spelet som skrev filen, eller tomt i en fil från före 0.9.0. En fil som skrivs får alltid den här versionen.</summary>
    public string Version { get; private init; } = GameVersion.Current;

    public ulong DataFingerprint { get; }
    public ulong Seed { get; }
    public MapDef Map { get; }
    public IReadOnlyList<PlayerSetup> Players { get; }

    /// <summary>Uppdraget i kampanjen, eller tomt för en vanlig match. DataFingerprint är då GameData.FingerprintFor uppdraget.</summary>
    public string MissionId { get; init; } = "";

    /// <summary>Vanlig start eller snabbstart.</summary>
    public MatchStart Start { get; init; }

    /// <summary>Hur matchen går att vinna.</summary>
    public VictoryRule Victory { get; init; }

    /// <summary>Vad spelarna ser. Då är DataFingerprint också GameData.FingerprintFor det valet.</summary>
    public SightRule Sight { get; init; }

    /// <summary>Slåss gårdarna om platserna på kartan? Då är DataFingerprint också GameData.FingerprintFor det valet.</summary>
    public PlaceRule Places { get; init; }

    /// <summary>Vad spelarna heter, eller tomt när bara en människa var med. Till den som tittar; reglerna läser dem aldrig.</summary>
    public IReadOnlyList<string> Names { get; init; } = Array.Empty<string>();

    /// <summary>Står mellan namnen när flera delade gården. Det kan inte finnas i ett namn.</summary>
    public const char NameBreak = '\n';

    /// <summary>Spelarnas färger, som nummer i vyns färgkarta, eller tomt för de vanliga.</summary>
    public IReadOnlyList<byte> Colors { get; init; } = Array.Empty<byte>();

    /// <summary>Alla kommandon, sorterade på tick, i den ordning de gavs inom samma tick.</summary>
    public IReadOnlyList<Command> Commands => _commands;

    /// <summary>Kontrollsumman efter varje Interval:e tick: (tick, summa).</summary>
    public IReadOnlyList<(int Tick, ulong Hash)> Checksums => _checksums;

    /// <summary>Hur många tick matchen kom fram till.</summary>
    public int EndTick { get; private set; }

    private readonly List<Command> _commands = new();
    private readonly List<(int, ulong)> _checksums = new();

    public Replay(ulong seed, MapDef map, IReadOnlyList<PlayerSetup> players, ulong dataFingerprint, int rules = RulesVersion)
    {
        Seed = seed;
        Map = map;
        Players = players;
        DataFingerprint = dataFingerprint;
        Rules = rules;
    }

    /// <summary>Uppsättningen för att starta matchen med den här datan.</summary>
    public MatchSetup Setup(GameData data) => new(Seed, Map.Width, Map.Height, Players, data, Map, Mission(data)) { Start = Start, Victory = Victory, Sight = Sight, Places = Places };

    private Sim.Campaign.Mission? Mission(GameData data) => MissionId.Length == 0 ? null : data.Campaign.Find(MissionId);

    /// <summary>En ny inspelning av matchen.</summary>
    public static Replay For(MatchSetup setup) =>
        new(setup.Seed, setup.Map!, setup.Players, setup.Data!.FingerprintFor(setup.Mission, setup.Sight, setup.Places, setup.Map!.IsBattlefield)) { MissionId = setup.Mission?.Id ?? "", Start = setup.Start, Victory = setup.Victory, Sight = setup.Sight, Places = setup.Places };

    /// <summary>Går reprisen att spela upp med den här datan och de här reglerna?</summary>
    public bool Fits(GameData data) => Rules == RulesVersion && FitsData(data);

    private bool FitsData(GameData data)
    {
        var mission = Mission(data);
        return (MissionId.Length == 0 || mission is not null) && DataFingerprint == data.FingerprintFor(mission, Sight, Places, Map.IsBattlefield);
    }

    /// <summary>Lägger till ett ticks kommandon. Anropas före GameState.Tick, med samma lista.</summary>
    public void Record(int tick, IReadOnlyList<Command> commands)
    {
        if (tick < EndTick) throw new ArgumentException($"Tick {tick} är redan inspelat");
        foreach (var c in commands)
        {
            if (c.Tick != tick) throw new ArgumentException($"Kommando för tick {c.Tick} spelades in vid tick {tick}");
            _commands.Add(c);
        }
    }

    /// <summary>Anropas efter GameState.Tick. Sparar kontrollsumman när det är dags.</summary>
    public void AfterTick(GameState state)
    {
        EndTick = state.TickCount;
        if (state.TickCount % Interval == 0) _checksums.Add((state.TickCount, state.Hash()));
    }

    /// <summary>
    /// Spelar upp matchen från början till sista ticket (eller till untilTick) och kontrollerar
    /// kontrollsummorna. Kastar ReplayMismatchException med första avvikande tick. afterTick är för den som ska ha
    /// sett hela matchen, som rådgivaren.
    /// </summary>
    public GameState Play(GameData data, int untilTick = int.MaxValue, Action<GameState>? afterTick = null)
    {
        if (!FitsData(data))
            throw new ReplayMismatchException(0, "Reprisen spelades in med annan speldata");
        GameState state;
        try
        {
            state = GameState.NewMatch(Setup(data));
        }
        catch (ArgumentException e)
        {
            // En startplats där stugan inte får stå: filen är trasig, eller kartan hör till en annan version.
            throw new ReplayMismatchException(0, "Reprisens uppsättning går inte att starta: " + e.Message);
        }
        int next = 0, check = 0;
        var tickCommands = new List<Command>();
        int end = IntMath.Min(EndTick, untilTick);
        while (state.TickCount < end)
        {
            tickCommands.Clear();
            while (next < _commands.Count && _commands[next].Tick == state.TickCount) tickCommands.Add(_commands[next++]);
            state.Tick(tickCommands);
            while (check < _checksums.Count && _checksums[check].Item1 < state.TickCount) check++;
            if (check < _checksums.Count && _checksums[check].Item1 == state.TickCount && _checksums[check].Item2 != state.Hash())
                throw new ReplayMismatchException(state.TickCount, $"Kontrollsumman skiljer sig vid tick {state.TickCount}");
            afterTick?.Invoke(state);
        }
        return state;
    }

    // ---- Fil ----

    public void Write(Stream stream) => Write(stream, FormatVersion);

    /// <summary>Skriver filen i ett äldre format, för testerna som ska veta att gamla filer går att läsa.</summary>
    internal void Write(Stream stream, int format)
    {
        stream.Write(Magic);
        CommandCodec.WriteVarInt(stream, format);
        CommandCodec.WriteVarInt(stream, Rules);
        if (format > WithoutVersion) WriteString(stream, GameVersion.Current);
        WriteULong(stream, DataFingerprint);
        WriteULong(stream, Seed);
        if (format > WithoutMission) WriteString(stream, MissionId);
        if (format > WithoutStart) stream.WriteByte((byte)Start);
        if (format > WithoutVictory) stream.WriteByte((byte)Victory);
        if (format > WithoutSight) stream.WriteByte((byte)Sight);
        if (format > WithoutPlaces) stream.WriteByte((byte)Places);

        WriteString(stream, Map.Id);
        CommandCodec.WriteVarInt(stream, Map.Width);
        CommandCodec.WriteVarInt(stream, Map.Height);
        CommandCodec.WriteVarInt(stream, Map.Starts.Length);
        foreach (var s in Map.Starts) WritePoint(stream, s);
        CommandCodec.WriteVarInt(stream, Map.Areas.Length);
        foreach (var a in Map.Areas)
        {
            stream.WriteByte((byte)a.Terrain);
            CommandCodec.WriteVarInt(stream, a.X0);
            CommandCodec.WriteVarInt(stream, a.Y0);
            CommandCodec.WriteVarInt(stream, a.X1);
            CommandCodec.WriteVarInt(stream, a.Y1);
        }
        CommandCodec.WriteVarInt(stream, Map.Territories.Length);
        foreach (var a in Map.Territories)
        {
            CommandCodec.WriteVarInt(stream, a.X0);
            CommandCodec.WriteVarInt(stream, a.Y0);
            CommandCodec.WriteVarInt(stream, a.X1);
            CommandCodec.WriteVarInt(stream, a.Y1);
        }
        if (format > WithoutVictory)
        {
            stream.WriteByte(Map.Thicket.HasValue ? (byte)1 : (byte)0);
            if (Map.Thicket is { } thicket)
            {
                CommandCodec.WriteVarInt(stream, thicket.X0);
                CommandCodec.WriteVarInt(stream, thicket.Y0);
                CommandCodec.WriteVarInt(stream, thicket.X1);
                CommandCodec.WriteVarInt(stream, thicket.Y1);
            }
        }
        // Höjderna som de är: en byte per hörn, eller inga alls för en platt karta.
        if (format > WithoutHeights)
        {
            CommandCodec.WriteVarInt(stream, Map.Heights.Length);
            stream.Write(Map.Heights);
        }
        if (format > WithoutPlaces)
        {
            CommandCodec.WriteVarInt(stream, Map.Places.Length);
            foreach (var p in Map.Places)
            {
                WriteString(stream, p.Kind);
                WritePoint(stream, p.At);
            }
        }
        if (format > WithoutArmies)
        {
            CommandCodec.WriteVarInt(stream, Map.Troops.Length);
            foreach (var t in Map.Troops)
            {
                stream.WriteByte(t.Start);
                stream.WriteByte((byte)t.Faction);
                WriteString(stream, t.Unit);
                CommandCodec.WriteVarInt(stream, t.Count);
                WritePoint(stream, t.At);
                stream.WriteByte((byte)t.Facing);
                CommandCodec.WriteVarInt(stream, t.Columns);
            }
        }

        CommandCodec.WriteVarInt(stream, Players.Count);
        foreach (var p in Players)
        {
            stream.WriteByte((byte)p.Faction);
            stream.WriteByte(p.IsComputer ? (byte)1 : (byte)0);
            stream.WriteByte((byte)p.Difficulty);
            stream.WriteByte(p.Start.HasValue ? (byte)1 : (byte)0);
            if (p.Start is { } start) WritePoint(stream, start);
            if (format > WithoutTeams) stream.WriteByte(p.Team);
        }
        if (format > WithoutTeams)
        {
            CommandCodec.WriteVarInt(stream, Names.Count);
            foreach (var name in Names) WriteString(stream, name);
            CommandCodec.WriteVarInt(stream, Colors.Count);
            foreach (byte color in Colors) stream.WriteByte(color);
        }

        CommandCodec.WriteVarInt(stream, _commands.Count);
        foreach (var c in _commands) CommandCodec.Write(stream, c);
        CommandCodec.WriteVarInt(stream, _checksums.Count);
        foreach (var (tick, hash) in _checksums)
        {
            CommandCodec.WriteVarInt(stream, tick);
            WriteULong(stream, hash);
        }
        CommandCodec.WriteVarInt(stream, EndTick);
    }

    /// <summary>Filens början, som går att läsa också när resten är skriven av en nyare version av spelet.</summary>
    public static ReplayHeader ReadHeader(Stream stream)
    {
        var magic = new byte[Magic.Length];
        if (stream.Read(magic, 0, magic.Length) != magic.Length || !magic.AsSpan().SequenceEqual(Magic))
            throw new InvalidDataException("Det här är ingen reprisfil");
        int format = CommandCodec.ReadVarInt(stream), rules = CommandCodec.ReadVarInt(stream);
        return new ReplayHeader(format, rules, format > WithoutVersion ? GameVersion.Clean(ReadString(stream)) ?? "" : "");
    }

    /// <summary>Läser filen. En trasig fil ger InvalidDataException eller EndOfStreamException, aldrig något annat.</summary>
    public static Replay Read(Stream stream)
    {
        var (format, rules, version) = ReadHeader(stream);
        if (format is < WithoutMission or > FormatVersion) throw new InvalidDataException($"Reprisfilen har format {format}, spelet läser {FormatVersion}");
        ulong fingerprint = ReadULong(stream);
        ulong seed = ReadULong(stream);
        string mission = format > WithoutMission ? ReadString(stream) : "";
        var start = format > WithoutStart ? (MatchStart)CommandCodec.ReadByte(stream) : MatchStart.Normal;
        if (start > MatchStart.Quick) throw new InvalidDataException("Okänd sorts start i reprisfilen");
        // Förr fanns bara det ena sättet.
        var victory = format > WithoutVictory ? (VictoryRule)CommandCodec.ReadByte(stream) : VictoryRule.StoresOnly;
        if (victory > VictoryRule.StoresOnly) throw new InvalidDataException("Okänt sätt att vinna i reprisfilen");
        var sight = format > WithoutSight ? (SightRule)CommandCodec.ReadByte(stream) : SightRule.All;
        if (sight > SightRule.Seen) throw new InvalidDataException("Okänt val av sikt i reprisfilen");
        var held = format > WithoutPlaces ? (PlaceRule)CommandCodec.ReadByte(stream) : PlaceRule.None;
        if (held > PlaceRule.Places) throw new InvalidDataException("Okänt val av platser i reprisfilen");

        string mapId = ReadString(stream);
        int w = CommandCodec.ReadVarInt(stream), h = CommandCodec.ReadVarInt(stream);
        // Att ladda är att spela upp. Det filen säger om kartan och matchens längd ska därför gå att lita på innan något ställs ut:
        // en trasig fil får inte begära en karta på hundra tusen rutor i bredd eller en match på två miljarder tick.
        if (w < 1 || h < 1 || w > MapDef.MaxSize || h > MapDef.MaxSize) throw new InvalidDataException($"Reprisfilens karta är {w}×{h} rutor");
        TilePoint OnMap(TilePoint p) => p.X >= 0 && p.Y >= 0 && p.X < w && p.Y < h ? p : throw new InvalidDataException($"Reprisfilen har en plats utanför kartan: {p}");
        TerrainArea ReadArea(Terrain terrain)
        {
            var from = OnMap(ReadPoint(stream));
            var to = OnMap(ReadPoint(stream));
            return new TerrainArea(terrain, from.X, from.Y, to.X, to.Y);
        }
        var starts = new TilePoint[ReadCount(stream)];
        for (int i = 0; i < starts.Length; i++) starts[i] = OnMap(ReadPoint(stream));
        var areas = new TerrainArea[ReadCount(stream)];
        for (int i = 0; i < areas.Length; i++)
        {
            byte terrain = CommandCodec.ReadByte(stream);
            if (terrain > (byte)Terrain.Cliff) throw new InvalidDataException($"Okänd terräng {terrain} i reprisfilen");
            areas[i] = ReadArea((Terrain)terrain);
        }
        var territories = new TerrainArea[ReadCount(stream)];
        for (int i = 0; i < territories.Length; i++) territories[i] = ReadArea(Terrain.Clearing);

        TerrainArea? thicket = format > WithoutVictory && CommandCodec.ReadByte(stream) != 0 ? ReadArea(Terrain.RaspberryThicket) : null;
        var heights = new byte[format > WithoutHeights ? ReadCount(stream) : 0];
        if (heights.Length != 0 && (w is < 1 or > MapDef.MaxSize || h is < 1 or > MapDef.MaxSize || heights.Length != (w + 1) * (h + 1)))
            throw new InvalidDataException("Höjderna i reprisfilen passar inte kartan");
        for (int i = 0; i < heights.Length; i++) heights[i] = CommandCodec.ReadByte(stream);
        var places = new MapPlace[format > WithoutPlaces ? ReadCount(stream) : 0];
        if (places.Length > MapDef.MaxPlaces) throw new InvalidDataException($"Reprisfilens karta har {places.Length} platser");
        for (int i = 0; i < places.Length; i++) places[i] = new MapPlace(ReadString(stream), OnMap(ReadPoint(stream)));
        var troops = new Troop[format > WithoutArmies ? ReadCount(stream) : 0];
        if (troops.Length > MapDef.MaxTroops) throw new InvalidDataException($"Reprisfilens karta har {troops.Length} grupper");
        for (int i = 0; i < troops.Length; i++)
        {
            byte at = CommandCodec.ReadByte(stream), camp = CommandCodec.ReadByte(stream);
            var troop = new Troop(at, (Faction)camp, ReadString(stream), CommandCodec.ReadVarInt(stream), OnMap(ReadPoint(stream)), CommandCodec.ReadByte(stream), CommandCodec.ReadVarInt(stream));
            if (at >= starts.Length || camp > (byte)Faction.Storgarden || troop.Facing > 7 || troop.Count is < 1 or > 100 || troop.Columns is < 1 or > 100) throw new InvalidDataException($"Gruppen {i} i reprisfilen går inte att ställa ut");
            troops[i] = troop;
        }

        var players = new List<PlayerSetup>();
        int playerCount = ReadCount(stream);
        if (playerCount is 0 or > 8) throw new InvalidDataException($"Reprisfilen har {playerCount} spelare");
        for (int i = 0; i < playerCount; i++)
        {
            var faction = (Faction)CommandCodec.ReadByte(stream);
            bool computer = CommandCodec.ReadByte(stream) != 0;
            var difficulty = (Difficulty)CommandCodec.ReadByte(stream);
            if (faction > Faction.Storgarden || difficulty > Difficulty.Hard) throw new InvalidDataException("Okänt läger eller okänd svårighetsgrad i reprisfilen");
            TilePoint? home = CommandCodec.ReadByte(stream) != 0 ? OnMap(ReadPoint(stream)) : null;
            byte team = format > WithoutTeams ? CommandCodec.ReadByte(stream) : (byte)0;
            players.Add(new PlayerSetup(faction, computer, home, difficulty, team));
        }
        var names = new string[format > WithoutTeams ? ReadCount(stream) : 0];
        for (int i = 0; i < names.Length; i++) names[i] = ReadString(stream);
        var colors = new byte[format > WithoutTeams ? ReadCount(stream) : 0];
        for (int i = 0; i < colors.Length; i++) colors[i] = CommandCodec.ReadByte(stream);
        if (names.Length > playerCount || colors.Length > playerCount) throw new InvalidDataException("Fler namn än spelare i reprisfilen");

        var replay = new Replay(seed, new MapDef(mapId, w, h, starts, areas) { Territories = territories, Thicket = thicket, Heights = heights, Places = places, Troops = troops }, players, fingerprint, rules)
        {
            MissionId = mission, Start = start, Victory = victory, Sight = sight, Places = held, Version = version, Names = names, Colors = colors,
        };
        // Kommandona står i den ordning de gavs, och kontrollsummorna i den ordning de togs. Ett kommando med ett tidigare tick
        // än det före skulle aldrig köras, och inte heller något av dem som står efter det.
        int count = ReadCount(stream), last = 0;
        for (int i = 0; i < count; i++)
        {
            var command = CommandCodec.Read(stream);
            if (command.Tick < last) throw new InvalidDataException($"Kommandona i reprisfilen står i fel ordning vid tick {command.Tick}");
            last = command.Tick;
            replay._commands.Add(command);
        }
        int checks = ReadCount(stream), summed = 0;
        for (int i = 0; i < checks; i++)
        {
            int tick = CommandCodec.ReadVarInt(stream);
            if (tick <= summed) throw new InvalidDataException($"Kontrollsummorna i reprisfilen står i fel ordning vid tick {tick}");
            summed = tick;
            replay._checksums.Add((tick, ReadULong(stream)));
        }
        // Matchen slutar efter det sista kommandot och mindre än ett mellanrum efter den sista kontrollsumman (AfterTick).
        int end = CommandCodec.ReadVarInt(stream);
        if (end < summed || end - summed >= ChecksumInterval || (count > 0 && end <= last)) throw new InvalidDataException($"Reprisfilen slutar vid tick {end}, som inte stämmer med innehållet");
        replay.EndTick = end;
        return replay;
    }

    public byte[] ToBytes() => ToBytes(FormatVersion);

    internal byte[] ToBytes(int format)
    {
        using var ms = new MemoryStream();
        Write(ms, format);
        return ms.ToArray();
    }

    public static Replay FromBytes(byte[] bytes)
    {
        using var ms = new MemoryStream(bytes, writable: false);
        return Read(ms);
    }

    /// <summary>Ett antal som får plats i det som är kvar av filen. En trasig fil ska inte få reservera hela minnet.</summary>
    private static int ReadCount(Stream s)
    {
        int n = CommandCodec.ReadVarInt(s);
        return n >= 0 && n <= s.Length - s.Position ? n : throw new InvalidDataException($"Orimligt antal {n} i reprisfilen");
    }

    private static void WritePoint(Stream s, TilePoint p)
    {
        CommandCodec.WriteVarInt(s, p.X);
        CommandCodec.WriteVarInt(s, p.Y);
    }

    private static TilePoint ReadPoint(Stream s) => new(CommandCodec.ReadVarInt(s), CommandCodec.ReadVarInt(s));

    private static void WriteULong(Stream s, ulong v)
    {
        for (int i = 0; i < 8; i++) s.WriteByte((byte)(v >> (8 * i)));
    }

    private static ulong ReadULong(Stream s)
    {
        ulong v = 0;
        for (int i = 0; i < 8; i++) v |= (ulong)CommandCodec.ReadByte(s) << (8 * i);
        return v;
    }

    private static void WriteString(Stream s, string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        CommandCodec.WriteVarInt(s, bytes.Length);
        s.Write(bytes);
    }

    private static string ReadString(Stream s)
    {
        int n = CommandCodec.ReadVarInt(s);
        if (n is < 0 or > 1000) throw new InvalidDataException("För lång text i reprisfilen");
        var bytes = new byte[n];
        for (int i = 0; i < n; i++) bytes[i] = CommandCodec.ReadByte(s);
        return Encoding.UTF8.GetString(bytes);
    }
}

/// <summary>Början på en reprisfil. Version är spelets, eller tom i en fil från före 0.9.0.</summary>
public sealed record ReplayHeader(int Format, int Rules, string Version);

/// <summary>Reprisen går inte att spela upp likadant: annan data, eller en kontrollsumma som skiljer sig.</summary>
public sealed class ReplayMismatchException : Exception
{
    public int Tick { get; }

    public ReplayMismatchException(int tick, string message) : base(message) => Tick = tick;
}
