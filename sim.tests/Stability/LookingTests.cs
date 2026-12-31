using System.Reflection;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;
using Xunit.Abstractions;

namespace Hallonkriget.Sim.Tests.Stability;

/// <summary>
/// Att titta ändrar ingenting. Gränssnittet frågar tillståndet om allt möjligt mellan två tick: går huset att ställa här,
/// vad saknas, vem är instängd. I ett nätspel frågar varje dator olika saker, så ett svar som lämnar spår efter sig (ett
/// mellanlager som fylls, en lista som sorteras) ger olika spel utan att något kommando skiljer. Här spelas samma match två
/// gånger, och i den ena anropas allt som är publikt på GameState med slumpade argument efter varje tick. Kontrollsummorna
/// ska vara lika hela vägen, och inget svar på en rimlig fråga får kasta.
/// </summary>
[Collection(HeavyTests.Name)]
public class LookingTests(ITestOutputHelper output)
{
    /// <summary>
    /// Frågor i sim/Military som kastar för en spelare som inte finns. Där skriver en annan session, så de står i
    /// docs/granskning/felsokning.md i stället för att rättas här. Gränssnittet frågar bara för spelare som finns.
    /// JarsMade stod här tills lagen kom: den frågar nu AreEnemies, som svarar för den som inte finns.
    /// </summary>
    private static readonly string[] LeftToOthers = { "ThicketTicksLeft(player): ArgumentOutOfRangeException" };

    [Theory]
    [InlineData("grannarna", 3)]
    [InlineData("hallonbacken", 4)]
    [InlineData("slagfaltet", 2)]
    public void AskingTheStateChangesNothing(string mapId, int index)
    {
        // I den vanliga körningen en kvart på den lilla kartan. Med HALLON_LANGKORNING båda kartorna i 35 minuter.
        int minutes = LongMatchTests.Rounds > 0 ? 35 : 15;
        if (LongMatchTests.Rounds == 0 && mapId == "hallonbacken") return;
        var map = TestData.Map(mapId);
        var watched = LongMatchTests.Match(map, index, Difficulty.Hard);
        var alone = LongMatchTests.Match(map, index, Difficulty.Hard);
        var random = new RandomCommands((ulong)(40 + index), percent: 6);
        var asker = new Asker(watched, new Rng((ulong)(9 + index)));
        for (int t = 0; t < minutes * 600 && watched.Winner < 0; t++)
        {
            var commands = random.Next(watched, _ => true);
            watched.Tick(commands);
            alone.Tick(commands);
            ulong before = watched.Hash();
            Assert.True(before == alone.Hash(), $"Olika tillstånd vid tick {t}, efter frågorna i förra ticket: {string.Join(", ", asker.Asked)}");
            asker.Ask(25);
            Assert.True(watched.Hash() == before, $"En fråga ändrade tillståndet vid tick {t}: en av {string.Join(", ", asker.Asked)}");
        }
        foreach (string thrown in asker.Thrown.Order()) output.WriteLine(thrown);
        output.WriteLine($"{asker.Count} frågor, {asker.Methods} olika");
        var unknown = asker.Thrown.Where(t => !LeftToOthers.Any(t.StartsWith)).Order().ToList();
        Assert.True(unknown.Count == 0, "Frågor som kastade:\n" + string.Join("\n", unknown));
    }

    /// <summary>Anropar publika metoder och egenskaper på GameState med argument som finns i matchen.</summary>
    private sealed class Asker
    {
        private readonly GameState _s;
        private readonly Rng _rng;
        private readonly List<MethodInfo> _methods;
        private readonly HashSet<string> _called = new();

        public List<string> Asked { get; } = new();
        /// <summary>Frågorna som kastade, en rad per metod och sorts undantag, med det första exemplet.</summary>
        public IEnumerable<string> Thrown => _thrown.Select(t => $"{t.Key}, till exempel {t.Value}");
        private readonly Dictionary<string, string> _thrown = new();
        public int Count { get; private set; }
        public int Methods => _called.Count;

        public Asker(GameState state, Rng rng)
        {
            _s = state;
            _rng = rng;
            _methods = typeof(GameState).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
                .Where(m => m.Name is not (nameof(GameState.Tick) or nameof(GameState.Hash)) && !m.IsGenericMethod && m.GetParameters().All(p => CanMake(p.ParameterType)))
                .OrderBy(m => m.ToString(), StringComparer.Ordinal).ToList();
        }

        private static bool CanMake(Type t) =>
            t == typeof(int) || t == typeof(byte) || t == typeof(bool) || t == typeof(TilePoint) || t == typeof(TilePoint?) || t == typeof(Building) || t == typeof(Person) || t == typeof(Group)
            || t == typeof(BuildingDef) || t == typeof(UnitDef) || t == typeof(ProfessionDef) || t == typeof(MoveClass);

        public void Ask(int count)
        {
            Asked.Clear();
            for (int i = 0; i < count; i++)
            {
                var method = _methods[_rng.Next(_methods.Count)];
                var parameters = method.GetParameters();
                var args = new object?[parameters.Length];
                bool possible = true;
                for (int k = 0; k < args.Length && possible; k++) possible = Make(parameters[k], method, out args[k]);
                if (!possible) continue;
                // Ett recept som huset har, och målen bara i ett uppdrag: annat frågar ingen efter.
                if (Array.FindIndex(parameters, p => p.Name == "recipe") is >= 0 and var at)
                {
                    if (args[0] is not Building { Def.Recipes.Length: > 0 } house) continue;
                    args[at] = _rng.Next(house.Def.Recipes.Length);
                }
                if (method.Name == nameof(GameState.Progress) && _s.Mission is null) continue;
                string call = $"{method.Name}({string.Join(", ", args.Select(Show))})";
                Asked.Add(call);
                Count++;
                _called.Add(method.ToString()!);
                try
                {
                    method.Invoke(_s, args);
                }
                catch (TargetInvocationException e)
                {
                    _thrown.TryAdd($"{method.Name}({string.Join(", ", parameters.Select(p => p.Name))}): {e.InnerException!.GetType().Name}", call);
                }
            }
        }

        private static string Show(object? o) => o switch
        {
            Building b => $"hus {b.Id}",
            Person p => $"person {p.Id}",
            Group g => $"grupp {g.Id}",
            BuildingDef d => d.Id,
            UnitDef u => u.Id,
            ProfessionDef p => p.Id,
            null => "null",
            _ => o.ToString()!,
        };

        /// <summary>Ett argument som gränssnittet kunde ha skickat: något som finns, och rutor också strax utanför kartan, där musen kan vara.</summary>
        private bool Make(ParameterInfo p, MethodInfo method, out object? value)
        {
            var s = _s;
            var t = p.ParameterType;
            string name = p.Name!.ToLowerInvariant();
            value = null;
            if (t == typeof(bool)) value = _rng.Chance(50);
            else if (t == typeof(byte)) value = (byte)_rng.Next(s.Players.Count);
            else if (t == typeof(MoveClass)) value = (MoveClass)_rng.Next(2);
            else if (t == typeof(TilePoint) || t == typeof(TilePoint?)) value = new TilePoint(_rng.Range(-2, s.MapWidth + 1), _rng.Range(-2, s.MapHeight + 1));
            else if (t == typeof(Building)) value = s.Buildings.Count == 0 ? null : s.Buildings[_rng.Next(s.Buildings.Count)];
            else if (t == typeof(Person)) value = s.People.Count == 0 ? null : s.People[_rng.Next(s.People.Count)];
            else if (t == typeof(Group)) value = s.Groups.Count == 0 ? null : s.Groups[_rng.Next(s.Groups.Count)];
            else if (t == typeof(BuildingDef)) value = s.Data.Buildings[_rng.Next(s.Data.Buildings.Count)];
            else if (t == typeof(UnitDef)) value = s.Data.Units[_rng.Next(s.Data.Units.Count)];
            else if (t == typeof(ProfessionDef)) value = s.Data.Professions[_rng.Next(s.Data.Professions.Count)];
            else if (t == typeof(int))
                value = name switch
                {
                    "player" or "owner" => _rng.Range(0, s.Players.Count),
                    "group" or "id" => _rng.Range(-1, s.Groups.Count),
                    "building" => _rng.Range(-1, s.Buildings.Count),
                    "good" => _rng.Next(s.Data.Goods.Count),
                    "tick" => s.TickCount,
                    "recipe" => -1, // väljs efter huset, se Ask
                    _ => _rng.Range(-1, 12),
                };
            if (t != typeof(TilePoint?) && value is null) return false;
            return true;
        }
    }
}
