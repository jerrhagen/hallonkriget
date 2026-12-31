using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Xunit.Abstractions;

namespace Hallonkriget.Sim.Tests.Stability;

/// <summary>
/// Determinismregel 7: Hash() täcker hela tillståndet. Ett fält som läggs till och glöms märks inte förrän två datorer
/// spelar olika utan att kontrollsumman säger något. Här letas alla fält i tillståndet upp med reflektion, från GameState
/// och ut i allt det håller i. Varje fält ändras ett i taget i en match som pågår, och då ska Hash() ge ett annat tal.
///
/// Det som inte ska stå i summan står i NotState med skälet. Ett nytt fält som varken ändrar summan eller står där fäller
/// testet med fältets namn. Det gör också ett fält som matcherna här aldrig fyller, så att testet inte tyst slutar pröva något.
/// </summary>
[Collection(HeavyTests.Name)]
public class HashCoverageTests(ITestOutputHelper output)
{
    /// <summary>Fält som inte hör till tillståndet, och varför. Nyckeln är klassen och fältet som de står i koden.</summary>
    private static readonly Dictionary<string, string> NotState = new()
    {
        ["GameState.Data"] = "speldatan ändras inte under matchen, och dess Fingerprint står i summan",
        ["GameState.Start"] = "hur matchen började: gäller bara när gårdarna ställs ut, och står i reprisfilen",
        ["GameState._events"] = "händelserna till vyn och ljudet, determinismregel 6",
        ["GameState._pathfinder"] = "sökningens arbetsminne: samma fråga ger samma väg",
        ["GameState._peopleOnTile"] = "följer av personernas rutor (Watchdog.CheckBooks räknar efter)",
        ["GameState._smoke"] = "följer av vilka som röker och var de står (Inspector räknar efter)",
        ["GameState._doors"] = "följer av husen (Inspector räknar efter)",
        ["GameState._targets"] = "följer av husen (Inspector räknar efter)",
        ["GameState.Thicket"] = "platsen runt snåret: följer av kartan, ändras inte under matchen, och står i reprisfilen",
        ["BattleState.StartsClose"] = "hur nära arméerna börjar varandra på ett slagfält: följer av kartan, ändras inte under matchen, och kartan står i reprisfilen",
        ["GameState._jam"] = "syltens nummer i speldatan, uppslaget en gång",
        ["GameState._gear"] = "räknas om i början av varje tick (ScratchTests fyller det med skräp mellan tickarna)",
        ["GameState._soldierAt"] = "soldaten på rutan: räknas om i början av varje tick (NoteSoldiers, ScratchTests)",
        ["GameState._soldiersOn"] = "soldaterna på rutan: räknas om i början av varje tick (NoteSoldiers, ScratchTests)",
        ["GameState._soldierOwner"] = "vems soldaten på rutan är: räknas om i början av varje tick (NoteSoldiers, ScratchTests)",
        ["GameState._claimed"] = "rutan en soldat är på väg till i närstriden: räknas om i början av varje tick (NoteSoldiers, ScratchTests)",
        ["GameState._cost"] = "arbetsminne när en plats i närstriden letas (FindPlace, ScratchTests)",
        ["GameState._cameFrom"] = "arbetsminne när en plats i närstriden letas (FindPlace och FindDetour, ScratchTests)",
        ["GameState._done"] = "arbetsminne när en plats i närstriden letas (FindPlace, ScratchTests)",
        ["GameState._byCost"] = "arbetsminne när en plats i närstriden letas (FindPlace, ScratchTests)",
        ["GameState._hasEnough"] = "en metod som är sparad för att slippa skapas om i varje tick",
        ["GameState._needFor"] = "en metod som är sparad för att slippa skapas om i varje tick",
        ["GameState._usefulRecipes"] = "följer av lägret, uppdraget och husen",
        ["GameState._standing"] = "vem som står på varje ruta: räknas om i början av varje tick (NoteStandingSoldiers, ScratchTests)",
        ["GameState._leaving"] = "de som tas bort i slutet av ticket; tom mellan två tick (Inspector kontrollerar det)",
        ["GameState._meter"] = "den som mäter tiden åt prestandaproven: tittar bara på, och sparas inte ([NotSaved])",
        ["GameState.Sight"] = "valet Sikt: ändras inte under matchen, och står i reprisfilen. Det valet ger, ögonen, står i summan",
        ["Eyes.WordsPerRow"] = "följer av kartans bredd",
        ["GameState._lit"] = "arbetsminne när ett lags sikt räknas ut: nollställs före varje användning, och sparas inte ([NotSaved])",
        ["GameState._ownBuildings"] = "husen per ägare: följer av husen, som aldrig byter ägare och aldrig försvinner",
        ["GameState._limited"] = "varorna som har en gräns: följer av speldatan",
        ["GameState._sending"] = "arbetsminne när överskottet bärs undan: töms före varje användning (MoveSurplusToStorage)",
        ["GameState._marching"] = "arbetsminne när marschens takt räknas ut: töms före varje användning (SetPace)",
        ["GameState._inTheField"] = "arbetsminne när husen som tas räknas: töms före och efter varje användning (Captures)",
        ["GameState._noted"] = "rutorna som stridens kartor har något på, så att bara de nollställs (NoteSoldiers, ScratchTests)",
        ["GameState._stoodOn"] = "rutorna där någon står, så att bara de nollställs (NoteStandingSoldiers, ScratchTests)",
        ["GameState._guests"] = "hur många som sitter vid eller är på väg till varje bord: räknas om i varje tick ur folket (CountGuests, ScratchTests)",
        ["GameState._atTable"] = "hur många som sitter vid varje bords dörr: räknas om i varje tick ur folket (CountGuests, ScratchTests)",
        ["GameState._risky"] = "arbetsminne när spejaren väljer väg: nollställs före varje användning, och sparas inte ([NotSaved])",
        ["GameState._fromHere"] = "spejarens arbetsyta för vägsökning: sparas inte ([NotSaved])",
        ["GameState._toThere"] = "spejarens arbetsyta för vägsökning: sparas inte ([NotSaved])",
        ["GameMap._steps"] = "stegkostnaden per ruta: följer av terrängen, stigarna och det som står på rutorna",
        ["GameMap.Version"] = "räknar ändringar av terrängen och stigarna, som själva står i summan",
        ["GameMap._regions"] = "följer av terrängen och det som står på rutorna",
        ["GameMap._toVisit"] = "arbetsminne när områdena räknas ut",
        ["Building.Entrance"] = "följer av husets slag och plats",
        ["Building.Accepts"] = "följer av husets slag och lägret",
        ["Building.Useful"] = "följer av lägret, uppdraget och husen",
        ["Player.StartedAsHuman"] = "ändras aldrig efter att matchen har börjat: det är IsComputer vid tick 0, som står i summan då",
        ["Group.Pace"] = "räknas ut i varje tick (SetPace, ScratchTests)",
        ["Group.InBattle"] = "räknas ut i varje tick (UpdateGroups, ScratchTests)",
        ["Person.Pursuers"] = "räknas ut i varje tick (NoteSoldiers, ScratchTests)",
        ["MissionState.Mission"] = "uppdraget ändras inte under matchen, och dess Fingerprint står i summan",
        ["GameMap.HeightVersion"] = "räknar hur ofta ett hörn har fått en ny höjd, så att vyn vet när marken ska ritas om: simuleringen läser den aldrig",
    };

    private const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    [Fact]
    public void EveryFieldInTheStateChangesTheHash()
    {
        var tried = new Dictionary<string, int>();
        var missed = new Dictionary<string, string>();
        foreach (var state in Matches())
        {
            var probe = new Probe(state, tried, missed);
            probe.Visit(state);
        }

        var all = tried.Keys.ToHashSet();
        var forgotten = missed.Where(m => !NotState.ContainsKey(m.Key)).OrderBy(m => m.Key).Select(m => $"{m.Key}: {m.Value}").ToList();
        var untried = tried.Where(t => t.Value == 0 && !NotState.ContainsKey(t.Key)).Select(t => t.Key).Order().ToList();
        var stale = NotState.Keys.Where(k => !all.Contains(k)).Order().ToList();
        var needless = NotState.Keys.Where(k => tried.GetValueOrDefault(k) > 0 && !missed.ContainsKey(k)).Order().ToList();
        foreach (var f in forgotten) output.WriteLine("Inte i Hash(): " + f);
        foreach (var f in untried) output.WriteLine("Kunde inte prövas: " + f);
        output.WriteLine($"{all.Count} fält, {tried.Values.Sum()} ändringar prövade");

        Assert.True(forgotten.Count == 0, "Fält i tillståndet som inte ändrar Hash(). Lägg dem i Hash(), eller i NotState med skälet:\n" + string.Join("\n", forgotten));
        Assert.True(untried.Count == 0, "Fält som matcherna i testet aldrig fyller, så att de inte gick att pröva:\n" + string.Join("\n", untried));
        Assert.True(stale.Count == 0, "NotState nämner fält som inte finns längre:\n" + string.Join("\n", stale));
        Assert.True(needless.Count == 0, "NotState nämner fält som står i Hash():\n" + string.Join("\n", needless));
    }

    /// <summary>
    /// Tillstånd att pröva i: matcher mitt i spelet, med datorer, slumpade kommandon och ett uppdrag, så att varje lista
    /// har något i sig någon gång.
    /// </summary>
    private static IEnumerable<GameState> Matches()
    {
        var map = TestData.Map("grannarna");
        for (int i = 0; i < 2; i++)
        {
            var players = new[] { new PlayerSetup(i == 0 ? Faction.Torpet : Faction.Storgarden, true), new PlayerSetup(i == 0 ? Faction.Storgarden : Faction.Torpet, true, null, Difficulty.Hard) };
            var state = GameState.NewMatch(MatchSetup.OnMap((ulong)(41 + i), map, TestData.Game, players) with { Start = i == 0 ? MatchStart.Quick : MatchStart.Normal, Sight = i == 0 ? SightRule.Seen : SightRule.All, Places = PlaceRule.Places });
            var random = new RandomCommands((ulong)(77 + i), percent: 8);
            for (int t = 0; t < 50 * 600 && state.Winner < 0; t++)
            {
                state.Tick(random.Next(state, _ => true));
                if (t % (4 * 600) == 4 * 600 - 1) yield return state;
            }
        }

        // Algot bygger en vedslunga och går sedan hem sur med något i fickan. Det händer sällan just när de andra matcherna stannar.
        var field = GameState.NewMatch(new MatchSetup(5, 80, 40, new[] { new PlayerSetup(Faction.Torpet, false, new TilePoint(5, 12)), new PlayerSetup(Faction.Storgarden, false, new TilePoint(65, 12)) }, TestData.Game));
        field.Tick(Array.Empty<Command>());
        field.Players[0].Pocket = 0;
        field.Tick(new[] { new Command(field.TickCount, 0, CommandType.UseAbility, TestData.Game.Heroes.Abilities.Single(a => a.Kind == TrickKind.Sling).Index) });
        field.HurtForTest(field.HeroOf(0)!, 1000);
        yield return field;

        // Ett slagfält, medan datorerna står uppställda och medan de slåss.
        var battle = LongMatchTests.Match(TestData.Map("slagfaltet"), 1, Difficulty.Normal);
        for (int t = 0; t < 2400; t++)
        {
            battle.Tick(Array.Empty<Command>());
            if (t is 100 or 2399) yield return battle;
        }

        var missions = TestData.Game.Campaign.Missions;
        foreach (var mission in missions.Where(m => m.Events.Length > 0).TakeLast(2))
        {
            var state = GameState.NewMatch(MatchSetup.ForMission(mission, TestData.Game));
            var pilot = new MissionPlanPlayer(MissionPlan.Parse(TestData.Read(Path.Combine("ai", "uppdrag", mission.Id + ".json")), TestData.Game));
            for (int t = 0; t < 40 * 600 && state.Mission!.Outcome == MissionOutcome.Ongoing; t++)
            {
                state.Tick(pilot.Next(state));
                if (t % (5 * 600) == 5 * 600 - 1) yield return state;
            }
            yield return state;
        }
    }

    /// <summary>Går igenom allt ett tillstånd håller i och ändrar ett fält i taget.</summary>
    private sealed class Probe(GameState state, Dictionary<string, int> tried, Dictionary<string, string> missed)
    {
        /// <summary>Så många av varje slag prövas i ett tillstånd. Alla personer och alla rutor vore samma prov tusen gånger.</summary>
        private const int Samples = 5;

        private readonly HashSet<object> _seen = new(ReferenceEqualityComparer.Instance);
        private readonly ulong _hash = state.Hash();

        public void Visit(object o)
        {
            if (!_seen.Add(o)) return;
            for (var type = o.GetType(); type is not null && type != typeof(object); type = type.BaseType)
                foreach (var field in type.GetFields(Declared))
                {
                    string name = $"{type.Name}.{NameOf(field)}";
                    tried.TryAdd(name, 0);
                    // Det som står i NotState prövas bara när det är ett enkelt värde: då syns det om det ändå har kommit in i summan.
                    if (NotState.ContainsKey(name) && !IsLeaf(field.FieldType)) continue;
                    Examine(name, field.GetValue(o), field.FieldType, v => field.SetValue(o, v));
                }
        }

        private static string NameOf(FieldInfo field) => field.Name.StartsWith('<') ? field.Name[1..field.Name.IndexOf('>')] : field.Name;

        private void Examine(string name, object? value, Type type, Action<object?> set)
        {
            if (IsLeaf(type))
            {
                foreach (var changed in Changes(value, type)) Try(name, () => set(changed), () => set(value), $"{Show(value)} blev {Show(changed)}");
                return;
            }
            if (value is null || value is Delegate) return;
            if (IsDef(value.GetType()))
            {
                if (OtherDef(value) is { } other) Try(name, () => set(other), () => set(value), "ett annat av samma slag");
                return;
            }
            if (value is Array array)
            {
                var of = array.GetType().GetElementType()!;
                foreach (int i in Spread(array.Length))
                    Examine(name, array.GetValue(i), of, v => array.SetValue(v, i));
                return;
            }
            if (value is IList list && value.GetType().IsGenericType)
            {
                var of = value.GetType().GetGenericArguments()[0];
                if (list.Count > 0)
                {
                    object? last = list[^1];
                    Try(name, () => list.RemoveAt(list.Count - 1), () => list.Add(last), "en färre i listan");
                }
                else if (IsLeaf(of)) Try(name, () => list.Add(Activator.CreateInstance(of)), () => list.RemoveAt(list.Count - 1), "en till i listan");
                foreach (int i in Spread(list.Count))
                    Examine(name, list[i], of, v => list[i] = v);
                return;
            }
            if (IsState(value.GetType()))
            {
                // Det som står i ett annat föremål prövas där, fält för fält.
                tried[name] = tried.GetValueOrDefault(name) + 1;
                Visit(value);
            }
            else throw new InvalidOperationException($"{name} är en {value.GetType().Name}: testet vet inte hur en sådan ändras");
        }

        private void Try(string name, Action change, Action restore, string what)
        {
            change();
            ulong hash;
            try
            {
                hash = state.Hash();
            }
            finally
            {
                restore();
            }
            tried[name] = tried.GetValueOrDefault(name) + 1;
            if (hash == _hash) missed.TryAdd(name, what);
            if (state.Hash() != _hash) throw new InvalidOperationException($"{name} gick inte att ställa tillbaka");
        }

        private static IEnumerable<int> Spread(int count)
        {
            if (count <= Samples)
            {
                for (int i = 0; i < count; i++) yield return i;
                yield break;
            }
            for (int k = 0; k < Samples; k++) yield return (int)((long)k * (count - 1) / (Samples - 1));
        }

        private static string Show(object? value) => value?.ToString() ?? "null";

        // ---- Vad är vad ----

        private static bool IsLeaf(Type type)
        {
            if (type.IsPrimitive || type.IsEnum || type == typeof(string)) return true;
            if (Nullable.GetUnderlyingType(type) is { } inner) return IsLeaf(inner);
            return type.IsValueType && type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).All(f => IsLeaf(f.FieldType));
        }

        /// <summary>Speldata: läses in en gång och ändras aldrig.</summary>
        private static bool IsDef(Type type) =>
            type.Namespace == typeof(GameData).Namespace || type == typeof(MapDef) || type == typeof(Mission);

        private static bool IsState(Type type) => type.IsClass && type.Assembly == typeof(GameState).Assembly && !IsDef(type) && !typeof(Delegate).IsAssignableFrom(type);

        private object? OtherDef(object def)
        {
            if (def is PlaceDef) return state.Data.Places!.Kinds.First(k => !ReferenceEquals(k, def));
            foreach (var property in typeof(GameData).GetProperties())
                if (property.GetValue(state.Data) is IEnumerable items && property.PropertyType != typeof(string))
                    foreach (object? item in items)
                        if (item is not null && item.GetType() == def.GetType() && !ReferenceEquals(item, def)) return item;
            return null;
        }

        /// <summary>Värdet ändrat på varje sätt som räknas: ett tal ett steg, en ruta i x och i y var för sig.</summary>
        private static IEnumerable<object?> Changes(object? value, Type type)
        {
            if (Nullable.GetUnderlyingType(type) is { } inner)
            {
                if (value is null) yield return Activator.CreateInstance(inner);
                else
                {
                    yield return null;
                    foreach (var c in Changes(value, inner)) yield return c;
                }
                yield break;
            }
            if (type == typeof(string)) yield return value + "x";
            else if (type.IsEnum) yield return Enum.ToObject(type, Convert.ToInt64(value) ^ 1);
            else if (type.IsPrimitive)
                yield return value switch
                {
                    bool b => !b,
                    byte n => (byte)(n ^ 1),
                    sbyte n => (sbyte)(n ^ 1),
                    short n => (short)(n ^ 1),
                    ushort n => (ushort)(n ^ 1),
                    char n => (char)(n ^ 1),
                    int n => n ^ 1,
                    uint n => n ^ 1u,
                    long n => n ^ 1L,
                    ulong n => n ^ 1UL,
                    _ => throw new InvalidOperationException($"Testet vet inte hur {type.Name} ändras"),
                };
            else
                foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                foreach (var c in Changes(field.GetValue(value), field.FieldType))
                {
                    object copy = RuntimeHelpers.GetObjectValue(value)!;
                    field.SetValue(copy, c);
                    yield return copy;
                }
        }
    }
}
