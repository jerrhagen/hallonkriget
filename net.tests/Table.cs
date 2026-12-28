using Hallonkriget.Sim;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Replay;

namespace Hallonkriget.Net.Tests;

/// <summary>Speldatan, och en karta för fyra: gården i mitten av varje hörn, med skog, sten och vatten inom räckhåll.</summary>
public static class TestData
{
    private static readonly Lazy<GameData> Real = new(() => GameData.FromFiles(Read));

    public static GameData Game => Real.Value;

    public static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Hallonkriget.sln"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Hittar inte repots rot");
    }

    private static string Read(string name) => File.ReadAllText(Path.Combine(RepoRoot(), "data", name));

    public static MapDef Neighbours => MapDef.Parse(Read(Path.Combine("maps", "grannarna.json")));

    public static MapDef FourFarms
    {
        get
        {
            var starts = new List<TilePoint>();
            var areas = new List<TerrainArea>();
            var farms = new List<TerrainArea>();
            foreach (var (x, y) in new[] { (0, 0), (48, 0), (0, 48), (48, 48) })
            {
                starts.Add(new TilePoint(x + 20, y + 22));
                farms.Add(new TerrainArea(Terrain.Clearing, x, y, x + 47, y + 47));
                areas.Add(new TerrainArea(Terrain.Forest, x + 8, y + 12, x + 13, y + 26));
                areas.Add(new TerrainArea(Terrain.Stony, x + 28, y + 12, x + 32, y + 15));
                areas.Add(new TerrainArea(Terrain.Meadow, x + 28, y + 30, x + 34, y + 35));
                areas.Add(new TerrainArea(Terrain.Water, x + 18, y + 8, x + 22, y + 12));
            }
            return new MapDef("fyra", 96, 96, starts.ToArray(), areas.ToArray()) { Territories = farms.ToArray() };
        }
    }
}

/// <summary>
/// En dator i testet: en session, dess egen klocka och en spelare som klickar på måfå. Kontrollsumman
/// efter varje tionde tick sparas, uträknad av testet och inte av låstegslogiken.
/// </summary>
public sealed class Seat
{
    /// <summary>Byts när spelaren blir värd efter någon annan.</summary>
    public NetSession Session { get; private set; }
    public ITransport Transport { get; }

    /// <summary>Klockans fart i promille av testets. 1002 går två sekunder före på en kvart.</summary>
    public int ClockRate { get; init; } = 1000;

    /// <summary>Står datorn still? Då anropas Update inte.</summary>
    public bool Frozen { get; set; }
    public RandomPlayer? Player { get; set; }
    public Dictionary<int, ulong> Hashes { get; } = new();
    public Dictionary<int, int> TakenOverAt { get; } = new();
    public Dictionary<int, int> ReturnedAt { get; } = new();

    /// <summary>Hur många gånger spelaren har fått börja om från början av matchen.</summary>
    public int Restarts { get; private set; }
    public List<Say> Heard { get; } = new();
    public List<Mark> Marks { get; } = new();

    /// <summary>Hur länge matchen har stått och väntat här, i millisekunder, och hur många gånger.</summary>
    public int WaitedMs { get; private set; }
    public int Waits { get; private set; }
    private bool _waiting;
    public List<int> Desyncs { get; } = new();

    /// <summary>Körs efter varje tick, till exempel för att plantera ett fel.</summary>
    public Action<GameState>? AfterTick { get; set; }

    public GameState State => Session.Game!.State;
    public int Ticks => Session.Game?.State.TickCount ?? 0;

    public Seat(NetSession session, ITransport transport)
    {
        Session = session;
        Transport = transport;
        Listen(session);
    }

    public void Update(long now, int ms)
    {
        Session.Update(now * ClockRate / 1000);
        bool waits = Session.StalledMs > 0;
        if (waits) WaitedMs += ms;
        if (waits && !_waiting) Waits++;
        _waiting = waits;
    }

    /// <summary>Börjar räkna väntan från nu.</summary>
    public void ForgetWaits() => (WaitedMs, Waits) = (0, 0);

    private void Listen(NetSession session)
    {
        session.Ticked += () =>
        {
            AfterTick?.Invoke(State);
            if (State.TickCount % 10 == 0) Hashes[State.TickCount] = State.Hash();
            Player?.Play(State, Session.Submit);
        };
        session.TakenOver += p => TakenOverAt[p] = State.TickCount;
        session.Returned += p => ReturnedAt[p] = State.TickCount;
        session.Said += Heard.Add;
        session.Marked += Marks.Add;
        session.Restarted += () =>
        {
            Restarts++;
            Hashes.Clear();
        };
        session.Desynced += Desyncs.Add;
        session.MovedTo += next =>
        {
            Session = next;
            Listen(next);
        };
    }
}

/// <summary>En hel match i minnet: värden på plats 0 och klienterna efter.</summary>
public sealed class Table
{
    public MemoryNetwork Network { get; }
    public List<Seat> Seats { get; } = new();
    public HostSession Host => (HostSession)Seats[0].Session;

    public Table(ulong networkSeed, MapDef map)
    {
        Network = new MemoryNetwork(networkSeed);
        Seats.Add(new Seat(new HostSession(Network.HostTransport, TestData.Game, "Värden", map), Network.HostTransport));
    }

    public Seat Join(string name, int clockRate = 1000)
    {
        var transport = Network.CreateClient();
        var seat = new Seat(new ClientSession(transport, TestData.Game, name, Network.HeirsFor(transport)), transport) { ClockRate = clockRate };
        Seats.Add(seat);
        return seat;
    }

    /// <summary>
    /// En startad match där alla klickar på måfå. Med ett udda frö ser var och en bara det den ser, så att hälften av matcherna
    /// här provar det. choose ändrar värdens val i lobbyn.
    /// </summary>
    public static Table Playing(int players, ulong seed, MapDef? map = null, bool reorder = false, int minDelay = 10, int maxDelay = 40, int loss = 0, Action<HostSession>? choose = null)
    {
        var table = new Table(seed, map ?? TestData.FourFarms)
        {
            Network = { Reorder = reorder, MinDelayMs = minDelay, MaxDelayMs = maxDelay, LossPercent = loss },
        };
        // Klockorna går lite olika fort, som på riktiga datorer.
        // En i taget, så att spelarens nummer är platsens nummer.
        for (int i = 1; i < players; i++)
        {
            table.Join($"Spelare {i}", clockRate: 1000 + (i % 2 == 0 ? -i : i));
            table.Run(1000 + 4 * maxDelay);
        }
        foreach (var seat in table.Seats.Skip(1)) ((ClientSession)seat.Session).Choose((Faction)(table.Seats.IndexOf(seat) % 2), ready: true);
        table.Host.SetSight(seed % 2 == 1 ? SightRule.Seen : SightRule.All);
        table.Host.SetPlaces(seed % 3 != 0 ? PlaceRule.Places : PlaceRule.None);
        choose?.Invoke(table.Host);
        table.RunUntil(() => table.Host.CanStart, 20_000, "alla klara");
        Assert.True(table.Host.Start(seed));
        for (int i = 0; i < players; i++) table.Seats[i].Player = new RandomPlayer((byte)i, seed * 31 + (ulong)i);
        return table;
    }

    /// <summary>Låter tiden gå, i bildrutor om 16 ms.</summary>
    public void Run(int ms)
    {
        for (int t = 0; t < ms; t += 16) Frame();
    }

    public void RunUntil(Func<bool> done, int maxMs, string what)
    {
        for (int t = 0; t < maxMs; t += 16)
        {
            if (done()) return;
            Frame();
        }
        Assert.Fail($"Efter {maxMs / 1000} s: fortfarande inte {what}. Tick {string.Join(", ", Seats.Select(s => s.Ticks))}, faser {string.Join(", ", Seats.Select(s => s.Session.Phase))}");
    }

    private void Frame()
    {
        Network.Now += 16;
        foreach (var seat in Seats)
            if (!seat.Frozen) seat.Update(Network.Now, 16);
    }

    /// <summary>Alla har samma kontrollsumma i varje tionde tick de har gemensamt, till och med until.</summary>
    public static void AssertSame(IEnumerable<Seat> seats, int until)
    {
        var list = seats.ToList();
        for (int tick = 10; tick <= until; tick += 10)
            foreach (var seat in list)
                Assert.True(seat.Hashes.TryGetValue(tick, out ulong h) && h == list[0].Hashes[tick],
                    $"Spelare {seat.Session.Game!.LocalPlayer} skiljer sig från spelare {list[0].Session.Game!.LocalPlayer} vid tick {tick}");
    }
}
