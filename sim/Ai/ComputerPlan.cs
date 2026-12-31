using System.Collections.Generic;
using System.Text.Json;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;

namespace Hallonkriget.Sim.Ai;

/// <summary>
/// Det som skiljer svårighetsgraderna åt. Tider i tick.
/// StepTicks: tid mellan två byggen. Sites och WarSites: högst så många byggen samtidigt, före och efter
/// att logen står. Carriers: högst så många bärare på Storgården, och CarriersTorpet på Torpet, där var och en bär mindre. Steps: så många av byggordningens steg som graden gör.
/// Attacks: anfaller utan att ha blivit anfallen. AttacksAfter: den som inte gör det gör det ändå efter det ticket, så att en
/// match alltid tar slut; noll är aldrig. NotBefore: inget eget anfall före det ticket.
/// AttackAt och AgainAt: soldater innan armén anfaller första gången, och när striden har börjat.
/// EdgePercent: så stor ska armén vara, i procent av fiendens. Wave: så många nya soldater samlas hemma
/// innan de går efter ett anfall som pågår.
/// Guard: så många räfsor vill den ha vid hallonsnåret; noll är inga.
/// Squad: högst så många räfsor beställer den när en granne har rustat, och SquadBehind om den hade långt kvar till sin egen loge då.
/// SquadLeast är det minsta: däremellan rustar den en mer än grannen har soldater och rekryter.
/// WorriedPercent och DesperatePercent: så stor del av tiden får en granne ha hållit snåret innan den skickar fler än vakten, och
/// innan alla går, också de som är för få. Noll är att alla aldrig går: då är snåret inte värt hela gården.
/// GuardWait: så länge efter den tionde burken sylt ställer den ut vakten, om den inte anfaller först och ingen annan har rört snåret.
/// Disturb: när en granne har hållit snåret DisturbPercent av tiden går så många räfsor dit och stör, en gång, fast de är för få för
/// att ta det. Noll: ingen gör det.
/// Reserve: grupper som stannar hemma. Columns: gruppernas bredd.
/// Watch: så många av vakten från start går till hallonsnåret åt gången, innan gården har en loge; noll är inga. WatchFrom: från
/// det ticket. WatchEvery: så länge dröjer det minst till nästa gång (GameState.ComputerWatch.cs).
/// </summary>
public sealed record DifficultyPlan(int StepTicks, int AttackAt, bool Attacks, int Reserve, int Columns,
    int NotBefore, int Wave, int Sites, int Carriers, int Steps, int AgainAt, int EdgePercent, int WarSites, int CarriersTorpet, int AttacksAfter, int Guard, int SquadLeast, int Squad, int SquadBehind, int WorriedPercent, int DesperatePercent, int GuardWait, int Disturb, int DisturbPercent, int Watch, int WatchFrom, int WatchEvery)
{
    /// <summary>Den första truppen mot en granne som har så många soldater och rekryter.</summary>
    public int SquadFor(bool behind, int arms) => IntMath.Max(SquadLeast, IntMath.Min(arms + 1, behind ? SquadBehind : Squad));

    public int CarriersFor(Faction faction) => faction == Faction.Torpet ? CarriersTorpet : Carriers;
}

/// <summary>
/// Ett steg i datorns byggordning: byggnaden, receptet den ska börja med (-1: datans val) och hur många
/// rutor det är (gärdsgård och staket ställs på rad med luckor). From: den lättaste svårighetsgraden som gör steget. For: lägret som gör det.
/// </summary>
public sealed record ComputerStep(int Building, int Recipe, int Count, Difficulty From, FactionRule For)
{
    public bool IsFor(Faction faction) => For == FactionRule.Both || (For == FactionRule.Torpet) == (faction == Faction.Torpet);
}

/// <summary>
/// Datorn vid hallonsnåret. ReliefPercent: vakten går hem och äter när humöret är lägre än så, i procent av fullt.
/// AgainstPercent: så många skickas mot dem som står där, i procent av hur många de är. MostPercent: högst så många, i procent av
/// vakten, så länge grannen inte har hållit snåret i en god stund. DisturbOneIn: de som bara går dit och stör är högst en för var så
/// många som står där.
/// </summary>
public sealed record ComputerThicket(int ReliefPercent, int AgainstPercent, int MostPercent, int DisturbOneIn);

/// <summary>
/// En enhet datorn gör i logen, och högst så många figurer av den på en gång. After: så många soldater ska gården ha
/// innan den gör någon. Det är för dem som är snabba men inte orkar försvara en gård, som cykelkåren.
/// </summary>
public sealed record ComputerUnit(int Unit, int Max, int After);

/// <summary>
/// När datorn grusar: med minst From stenar i förråden och en stigruta där trafiken (GameState.TrafficAt) är minst
/// Traffic. Keep stenar blir kvar till husen.
/// </summary>
public sealed record ComputerGravel(int From, int Keep, int Traffic);

/// <summary>
/// En gård med fler än Houses hus har långa vägar: där får den en bärare till per hus, högst så många som står för lägret. Pysslingen bär
/// en vara och drängen två, så det är Torpet som behöver dem. I matcher med fyra gårdar vann Torpet elva procent av finalerna utan dem (F7a).
/// </summary>
public sealed record ComputerBigFarm(int Houses, int Torpet, int Storgarden)
{
    public int MoreCarriers(Faction faction, int houses) => IntMath.Max(0, IntMath.Min(houses - Houses, faction == Faction.Torpet ? Torpet : Storgarden));
}

/// <summary>
/// Datorspelarens plan från data/ai/dator.json: byggordningen, armén, vad som ska finnas i lager och
/// svårighetsgraderna. Den ingår i speldatan, så att alla datorer i en match har samma datorspelare.
/// </summary>
public sealed class ComputerPlan
{
    public DifficultyPlan Easy { get; init; } = null!;
    public DifficultyPlan Normal { get; init; } = null!;
    public DifficultyPlan Hard { get; init; } = null!;
    public int Laborers { get; init; }
    public ComputerUnit[] Army { get; init; } = System.Array.Empty<ComputerUnit>();
    public int Servers { get; init; }
    /// <summary>Byggnaden som byggs när sängarna tar slut.</summary>
    public int House { get; init; }
    /// <summary>Yrken som utbildas före bärarna och de andra arbetarna: maten.</summary>
    public string[] First { get; init; } = System.Array.Empty<string>();
    public ComputerStep[] Steps { get; init; } = System.Array.Empty<ComputerStep>();

    /// <summary>Null: datorn grusar inte.</summary>
    public ComputerGravel? Gravel { get; init; }

    public ComputerBigFarm BigFarm { get; init; } = new(0, 0, 0);

    public ComputerThicket Thicket { get; init; } = new(50, 130, 160, 3);

    /// <summary>
    /// Så många av varje vara vill gården ha färdiga, per läger. Hus med flera recept gör det som det är
    /// ont om, räknat i andel av målet. Noll: varan styr inget, eller så har lägret ingen nytta av den.
    /// </summary>
    private int[] _stockTorpet = System.Array.Empty<int>(), _stockStorgarden = System.Array.Empty<int>();

    /// <summary>Platsen i planens lista per vara: när det är lika ont om två går den som står först före.</summary>
    public int[] StockOrder { get; init; } = System.Array.Empty<int>();

    public int[] StockFor(Faction faction) => faction == Faction.Torpet ? _stockTorpet : _stockStorgarden;

    public DifficultyPlan For(Difficulty d) => d switch
    {
        Difficulty.Easy => Easy,
        Difficulty.Hard => Hard,
        _ => Normal,
    };

    internal static ComputerPlan Parse(string json, IReadOnlyList<GoodDef> goods, IReadOnlyList<BuildingDef> buildings, IReadOnlyList<UnitDef> units)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var d = root.GetProperty("difficulties");
        DifficultyPlan Level(string name)
        {
            var e = d.GetProperty(name);
            int Int(string property) => e.GetProperty(property).GetInt32();
            return new DifficultyPlan(Int("step_seconds") * GameState.TicksPerSecond, Int("attack_at"), e.GetProperty("attacks").GetBoolean(),
                Int("reserve"), Int("columns"), Int("not_before_minute") * 60 * GameState.TicksPerSecond, Int("wave"), Int("sites"), Int("carriers"), Int("steps"), Int("again_at"), Int("edge_percent"), Int("war_sites"), Int("carriers_torpet"),
                (e.TryGetProperty("attacks_after_minute", out var after) ? after.GetInt32() : 0) * 60 * GameState.TicksPerSecond, Int("guard"), Int("squad_least"), Int("squad"), Int("squad_behind"), Int("worried_percent"), Int("desperate_percent"),
                (e.TryGetProperty("guard_wait_minutes", out var wait) ? wait.GetInt32() : 0) * 60 * GameState.TicksPerSecond,
                e.TryGetProperty("disturb", out var disturb) ? disturb.GetInt32() : 0, e.TryGetProperty("disturb_percent", out var half) ? half.GetInt32() : 0,
                Int("watch"), Int("watch_from_minute") * 60 * GameState.TicksPerSecond, Int("watch_every_minutes") * 60 * GameState.TicksPerSecond);
        }

        int Building(string id)
        {
            foreach (var b in buildings) if (b.Id == id) return b.Index;
            throw new GameDataException($"ai/dator.json: okänd byggnad {id}");
        }

        var army = new List<ComputerUnit>();
        foreach (var a in root.GetProperty("army").EnumerateArray())
        {
            var id = a.GetProperty("unit").GetString();
            int unit = -1;
            foreach (var u in units) if (u.Id == id) unit = u.Index;
            if (unit < 0) throw new GameDataException($"ai/dator.json: okänd enhet {id}");
            army.Add(new ComputerUnit(unit, a.GetProperty("max").GetInt32(), a.TryGetProperty("after", out var after) ? after.GetInt32() : 0));
        }

        var steps = new List<ComputerStep>();
        foreach (var s in root.GetProperty("steps").EnumerateArray())
        {
            int b = Building(s.GetProperty("build").GetString() ?? "");
            int recipe = s.TryGetProperty("recipe", out var r) ? r.GetInt32() : -1;
            if (recipe >= buildings[b].Recipes.Length) throw new GameDataException($"ai/dator.json: {buildings[b].Id} har inget recept {recipe}");
            steps.Add(new ComputerStep(b, recipe, s.TryGetProperty("count", out var c) ? c.GetInt32() : 1,
                (s.TryGetProperty("from", out var f) ? f.GetString() : "easy") switch
                {
                    "easy" => Difficulty.Easy,
                    "normal" => Difficulty.Normal,
                    "hard" => Difficulty.Hard,
                    var x => throw new GameDataException($"ai/dator.json: okänd svårighetsgrad {x}"),
                }, (s.TryGetProperty("for", out var side) ? side.GetString() : "both") switch
                {
                    "both" => FactionRule.Both,
                    "torpet" => FactionRule.Torpet,
                    "storgarden" => FactionRule.Storgarden,
                    var x => throw new GameDataException($"ai/dator.json: okänt läger {x}"),
                }));
        }

        int[] Stock(Faction faction)
        {
            var stock = new int[goods.Count];
            foreach (var p in root.GetProperty("stock").EnumerateObject())
            {
                int good = -1;
                foreach (var g in goods) if (g.Id == p.Name) good = g.Index;
                if (good < 0) throw new GameDataException($"ai/dator.json: okänd vara {p.Name}");
                if (UsedBy(faction, good, buildings)) stock[good] = p.Value.GetInt32();
            }
            return stock;
        }

        var order = new int[goods.Count];
        int place = 0;
        foreach (var p in root.GetProperty("stock").EnumerateObject())
        {
            place++;
            foreach (var g in goods) if (g.Id == p.Name) order[g.Index] = place;
        }

        return new ComputerPlan
        {
            StockOrder = order,
            Easy = Level("easy"),
            Normal = Level("normal"),
            Hard = Level("hard"),
            Laborers = root.GetProperty("laborers").GetInt32(),
            Army = army.ToArray(),
            Servers = root.GetProperty("servers").GetInt32(),
            First = ParseFirst(root),
            House = Building(root.GetProperty("house").GetString() ?? ""),
            Steps = steps.ToArray(),
            BigFarm = root.TryGetProperty("big_farm", out var big)
                ? new ComputerBigFarm(big.GetProperty("houses").GetInt32(), big.GetProperty("torpet").GetInt32(), big.GetProperty("storgarden").GetInt32()) : new(0, 0, 0),
            Gravel = root.TryGetProperty("gravel", out var gr)
                ? new ComputerGravel(gr.GetProperty("from").GetInt32(), gr.GetProperty("keep").GetInt32(), gr.GetProperty("traffic").GetInt32()) : null,
            Thicket = new ComputerThicket(root.GetProperty("thicket").GetProperty("relief_percent").GetInt32(), root.GetProperty("thicket").GetProperty("against_percent").GetInt32(), root.GetProperty("thicket").GetProperty("most_percent").GetInt32(), root.GetProperty("thicket").GetProperty("disturb_one_in").GetInt32()),
            _stockTorpet = Stock(Faction.Torpet),
            _stockStorgarden = Stock(Faction.Storgarden),
        };
    }

    /// <summary>Har lägret någon byggnad som tar varan? Suggan går bara till Storgårdens loge.</summary>
    private static bool UsedBy(Faction faction, int good, IReadOnlyList<BuildingDef> buildings)
    {
        foreach (var b in buildings)
        {
            if (!b.AllowedFor(faction)) continue;
            if (System.Array.IndexOf(b.AcceptsFor(faction), good) >= 0) return true;
            foreach (var r in b.Recipes)
            foreach (var a in r.In)
                if (a.Good == good) return true;
        }
        return false;
    }

    private static string[] ParseFirst(JsonElement root)
    {
        var first = new List<string>();
        foreach (var f in root.GetProperty("first").EnumerateArray()) first.Add(f.GetString() ?? "");
        return first.ToArray();
    }

    internal void AddToHash(ref StateHasher h)
    {
        foreach (var d in new[] { Easy, Normal, Hard })
        {
            h.Add(d.StepTicks);
            h.Add(d.AttackAt);
            h.Add(d.Attacks);
            h.Add(d.Reserve);
            h.Add(d.Columns);
            h.Add(d.NotBefore);
            h.Add(d.Wave);
            h.Add(d.Sites);
            h.Add(d.Carriers);
            h.Add(d.Steps);
            h.Add(d.AgainAt);
            h.Add(d.EdgePercent);
            h.Add(d.WarSites);
            h.Add(d.CarriersTorpet);
            h.Add(d.AttacksAfter);
            h.Add(d.Guard);
            h.Add(d.Squad);
            h.Add(d.SquadLeast);
            h.Add(d.SquadBehind);
            h.Add(d.WorriedPercent);
            h.Add(d.DesperatePercent);
            h.Add(d.GuardWait);
            h.Add(d.Disturb);
            h.Add(d.DisturbPercent);
            h.Add(d.Watch);
            h.Add(d.WatchFrom);
            h.Add(d.WatchEvery);
        }
        h.Add(Laborers);
        h.Add(Servers);
        h.Add(House);
        h.Add(First.Length);
        foreach (var f in First)
        {
            h.Add(f.Length);
            foreach (char c in f) h.Add((int)c);
        }
        h.Add(Army.Length);
        foreach (var a in Army)
        {
            h.Add(a.Unit);
            h.Add(a.Max);
            h.Add(a.After);
        }
        h.Add(Steps.Length);
        foreach (var s in Steps)
        {
            h.Add(s.Building);
            h.Add(s.Recipe);
            h.Add(s.Count);
            h.Add((byte)s.From);
            h.Add((byte)s.For);
        }
        h.Add(Thicket.ReliefPercent);
        h.Add(Thicket.AgainstPercent);
        h.Add(Thicket.MostPercent);
        h.Add(Thicket.DisturbOneIn);
        h.Add(BigFarm.Houses);
        h.Add(BigFarm.Torpet);
        h.Add(BigFarm.Storgarden);
        h.Add(Gravel?.From ?? -1);
        h.Add(Gravel?.Keep ?? 0);
        h.Add(Gravel?.Traffic ?? 0);
        foreach (int n in StockOrder) h.Add(n);
        foreach (int n in _stockTorpet) h.Add(n);
        foreach (int n in _stockStorgarden) h.Add(n);
    }
}
