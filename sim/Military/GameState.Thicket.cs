using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>
/// Hallonsnåret, det andra sättet att vinna en vanlig match (data/snaret.json). Den som har kokat sylten och hållit
/// snåret länge nog har vunnit, också om grannen har alla sina förråd kvar.
///
/// En gård håller snåret medan den har en människa under vapen där och ingen annan har någon soldat där. Djuren kan stå i
/// vägen men inte hålla det, som med husen. Gubben räknas inte alls: han finns från första sekunden och blir aldrig hungrig, så
/// annars vore det bara att ställa honom där. Han kan slåss där, men klockan går ändå. Då går gårdens klocka framåt, sedan den har kokat sin första
/// burk, och alla andras bakåt. Är flera där, eller ingen, står klockorna still. Den som håller snåret bestämmer också vem som plockar: de andras bärplockare får vänta.
///
/// Ett lag håller det tillsammans: lagkamrater stör inte varandra där, deras klockor går lika, och allas burkar räknas ihop.
///
/// Räknas en gång i sekunden, efter striden. Uppdragen har sina egna mål och rörs inte.
/// </summary>
public sealed partial class GameState
{
    /// <summary>Platsen runt snåret, eller null när kartan inte har något.</summary>
    public TerrainArea? Thicket { get; private init; }

    /// <summary>Gården som håller snåret just nu, eller NoOwner när ingen gör det eller flera är där. Är det flera i ett lag är det den första av dem.</summary>
    public byte ThicketHolder { get; private set; } = GameMap.NoOwner;

    /// <summary>Matchen avgjordes vid snåret, och inte genom att förråden togs.</summary>
    public bool WonAtThicket { get; private set; }

    /// <summary>Går det att vinna vid snåret i den här matchen?</summary>
    public bool HasThicketVictory => Victory == VictoryRule.ThicketOrStores && Thicket is not null && Data.Thicket is not null && Mission is null && _players.Count > 1;

    public bool IsAtThicket(TilePoint t) => Thicket is { } a && t.X >= a.X0 && t.X <= a.X1 && t.Y >= a.Y0 && t.Y <= a.Y1;

    /// <summary>Så nära snåret, i rutor från platsens kant, står husen som plockar där.</summary>
    private const int ThicketEdge = 8;

    /// <summary>
    /// Vid snåret eller strax intill. Där slåss gårdarna om hallonen och går förbi varandras bärplockarstugor, och det är inget
    /// anfall mot gården: varken datorn, utkiken eller mätningarna i sim.cli räknar det.
    /// </summary>
    public bool IsNearThicket(TilePoint t) => Thicket is { } a && t.X >= a.X0 - ThicketEdge && t.X <= a.X1 + ThicketEdge && t.Y >= a.Y0 - ThicketEdge && t.Y <= a.Y1 + ThicketEdge;

    /// <summary>
    /// Burkarna sylt som gården har kokat under matchen. De som är uppätna räknas också. En burk som Sixten har stulit räknas
    /// hos den som fick hem den, och inte hos den som kokade den. I ett lag är det alla lagkamraters burkar.
    /// </summary>
    public int JarsMade(int player)
    {
        int n = 0;
        foreach (var p in _players) if (!AreEnemies(p.Id, player)) n += p.Produced[Jam] + p.JarsStolen;
        return IntMath.Max(0, n);
    }

    /// <summary>Har gården kokat så mycket att klockan går för den? Snåret hålls för syltens skull: utan en enda burk får den som står där ingen tid.</summary>
    public bool HasStartedJam(int player) => Data.Thicket is { } rules && JarsMade(player) >= rules.JarsToStart;

    private int Jam => _jam ??= Data.GoodIndex("sylt");
    private int? _jam;

    /// <summary>Katten är hemma med något i munnen. Tappar han burken på vägen har ingen vunnit eller förlorat något på det.</summary>
    private void CountStolenJar(Scouts.Scout cat, int good)
    {
        if (good == Jam && cat.TakenFrom != GameMap.NoOwner)
        {
            _players[cat.TakenFrom].JarsStolen--;
            _players[cat.Owner].JarsStolen++;
        }
        cat.TakenFrom = GameMap.NoOwner;
    }

    /// <summary>Tick kvar för gården att hålla snåret, eller för laget.</summary>
    public int ThicketTicksLeft(int player) => Data.Thicket is { } rules ? IntMath.Max(0, rules.HoldTicks - _players[player].ThicketTicks) : 0;

    /// <summary>Soldater ute i fält vid snåret. Kaffedrängen räknas inte: han är där för att servera. Inte gubben heller.</summary>
    private bool GuardsThicket(Person p) =>
        p.Role == PersonRole.Soldier && p.Job == PersonJob.Soldiering && p.Unit >= 0 && Data.Units[p.Unit] is { Server: false, Household: false } && IsAtThicket(p.Tile);

    /// <summary>Får gårdens bärplockare plocka i snåret, eller står någon annans soldater där?</summary>
    public bool MayPickInThicket(byte player) => !HasThicketVictory || ThicketHolder == GameMap.NoOwner || !AreEnemies(ThicketHolder, player);

    private void UpdateThicket()
    {
        if (TickCount % TicksPerSecond != 0 || Winner >= 0 || !HasThicketVictory) return;
        byte holder = GameMap.NoOwner, there = GameMap.NoOwner;
        bool several = false;
        foreach (var p in _people)
        {
            if (!GuardsThicket(p)) continue;
            several |= there != GameMap.NoOwner && AreEnemies(there, p.Owner);
            there = p.Owner;
            if (Data.Units[p.Unit].TakesHouses && (holder == GameMap.NoOwner || p.Owner < holder)) holder = p.Owner;
        }
        ThicketHolder = several ? GameMap.NoOwner : holder;
        if (ThicketHolder == GameMap.NoOwner) return;

        var rules = Data.Thicket!;
        foreach (var player in _players)
        {
            if (AreEnemies(player.Id, ThicketHolder)) player.ThicketTicks = IntMath.Max(0, player.ThicketTicks - TicksPerSecond * rules.UnwindPercent / 100);
            else if (HasStartedJam(player.Id)) player.ThicketTicks = IntMath.Min(rules.HoldTicks, player.ThicketTicks + TicksPerSecond);
        }
        if (ThicketTicksLeft(ThicketHolder) > 0 || JarsMade(ThicketHolder) < rules.Jars) return;
        Winner = ThicketHolder;
        WonAtThicket = true;
    }

    private void AddThicketToHash(ref StateHasher h)
    {
        h.Add((byte)Victory);
        h.Add(ThicketHolder);
        h.Add(WonAtThicket);
    }
}
