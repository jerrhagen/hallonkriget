using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;

namespace Hallonkriget.Game;

/// <summary>
/// Letar efter det man inte borde veta, med regeln Bara det man ser: ett hus som ingen av mina ser får inte visa vad som finns i det.
/// Har det inte synts sedan det ställdes dit ska det vara tomt på varor, både i bilden och på gården. Har det synts ska det se ut
/// som då, hur mycket som än har hänt. Det andra jämförs med förra gången provet gjordes. På vattnet får det inte finnas ringar där
/// ingen ser vattnet eller den som fiskar, och på långt håll inget tecken för en grupp som ingen ser eller som ingen är kvar i. Steget heter siktprov (Regi.cs), och tools/slumpklick.py sidor gör det i en ny match, efter
/// en stund, när Sixten har varit där, när matchen har laddats medan han är där, och när den har laddats efteråt.
///
/// Husen långt bort ställs dit ett i varje bildruta när en match öppnas. Den som väntar på sin tur har inget i bild och får inte räknas
/// som sedd: hinner huset gå ur sikte innan dess ser det annars ut som att det ändrade sig medan ingen såg det.
/// </summary>
public static class Siktprov
{
    private static readonly Dictionary<int, (int SeenAt, ulong Wares, int Heaps, Sim.Buildings.BuildingStage? Stage, int TakenBy)> Before = new();
    private static WorldView? _world;

    /// <summary>När var och en av grannens Sixten och Major sågs senast, i tick. Vyn räknar själv, så här räknas det en gång till ur Eyesight.</summary>
    private static readonly Dictionary<int, int> LastSeen = new();
    private static WorldView? _followed;

    /// <summary>Tecknen som har varit framme utan att stå för någon sedan förra gången provet gjordes, och i hur många bildrutor.</summary>
    private static readonly SortedDictionary<string, int> Empty = new();

    /// <summary>
    /// Ser efter var bildruta (Regi.cs), för den som nyss gick ur sikte får synas en liten stund till. Ett tecken får däremot inte ligga
    /// kvar en enda bildruta när ingen i gruppen syns, eller när den sista har gått hem. Det är för kort för att synas när steget görs.
    /// </summary>
    public static void Follow(WorldView world, Ui.GroupTokens tokens)
    {
        if (_followed != world)
        {
            LastSeen.Clear();
            Empty.Clear();
        }
        _followed = world;
        foreach (var (group, _) in tokens.All)
        {
            var people = world.Match.State.People;
            if (people.Any(p => p.Group == group && world.Eyes.Sees(p))) continue;
            string what = $"tecknet för grupp {group}, där ingen {(people.Any(p => p.Group == group) ? "syns" : "är kvar")}";
            Empty[what] = Empty.GetValueOrDefault(what) + 1;
        }
        if (!world.Eyes.IsOn) return;
        var state = world.Match.State;
        foreach (var pet in world.Mascots.All)
            if (!LastSeen.ContainsKey(pet.Player) || world.Eyes.Sees(pet.At) || state.ScoutOf(pet.Player) is { IsOut: true } s && world.Eyes.Sees(s)) LastSeen[pet.Player] = state.TickCount;
    }

    /// <summary>Visas en främmande Sixten eller Major som ingen av oss har sett på en stund?</summary>
    public static bool IsTelling(WorldView world, Mascot pet) => world.Eyes.IsOn && _followed == world && world.Match.State.AreEnemies(pet.Player, world.Match.LocalPlayer)
        && LastSeen.TryGetValue(pet.Player, out int seen) && world.Match.State.TickCount - seen > world.Match.Data.Sight!.LingerTicks + 2;

    public static void Print(WorldView world, Ui.GroupTokens tokens)
    {
        if (_world != world) Before.Clear();
        _world = world;
        int hidden = 0, stocked = 0, known = 0, queued = 0;
        var telling = new List<string>();
        foreach (var house in world.Houses)
        {
            var b = house.Building;
            var now = house.Shown;
            if (world.Eyes.IsOn && !world.Eyes.Sees(b))
            {
                hidden++;
                if (b.InputTotal + world.Match.Data.Goods.Sum(g => b.OutputCount(g.Index)) > 0) stocked++;
                if (now.SeenAt >= 0) known++;
                if (now.SeenAt < 0 ? now.Wares != 0 || now.Heaps != 0 : Before.TryGetValue(b.Id, out var then) && then.SeenAt == now.SeenAt && then != now) telling.Add(b.Def.Name);
            }
            else if (world.Eyes.IsOn && house.Waits && world.Match.State.AreEnemies(world.Match.Viewer, b.Owner)) queued++;
            if (house.Waits && now.SeenAt >= 0) telling.Add($"{b.Def.Name} (väntar på att ställas dit, men räknas som sedd)");
            Before[b.Id] = now;
        }
        // Fiskaren vid grannens tjärn: ringarna runt flötet får inte ligga kvar när ingen ser den som fiskar
        if (world.Afloat.Telling is > 0 and var rings) telling.Add($"{rings} ringar på vattnet");
        // På långt håll: en grupp som ingen ser ska inte ha något tecken
        telling.AddRange(Empty.Select(e => $"{e.Key} ({e.Value} bildrutor)"));
        Empty.Clear();
        foreach (var (pet, _) in tokens.Pets)
            if (IsTelling(world, pet)) telling.Add($"tecknet för {pet.Called}");
        GD.Print($"Siktprov: {hidden} hus man inte ser, varor i {stocked} av dem, {known} har synts förut, {queued} av grannens syns men väntar på att ställas dit, {telling.Count} visar det man inte vet{(telling.Count > 0 ? ": " + string.Join(", ", telling) : "")}");
    }
}
