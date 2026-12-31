using System;
using System.Collections.Generic;
using System.Text.Json;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;
using Hallonkriget.Sim.Places;

namespace Hallonkriget.Sim.Advice;

/// <summary>
/// Ett råd i ett uppdrag, från "uppdrag" i data/radgivare.json. Rådgivaren går igenom listan uppifrån och ger det
/// första rådet som är aktuellt: After gäller och Until gäller inte än. Ett råd utan Until sägs en gång.
/// PathTo är ett hus som ska få en stig: rådet är följt när dess dörr hänger ihop med ett förråd, och det tiger när ingen stig kan gå dit. Recruits är så många
/// som ska ha kallats in: soldaterna räknas, rekryterna och de som står i kö i Lillstugan. Choose är en vara som ett hus
/// ska ställas på: rådet är följt redan när den är vald, inte först när den är gjord. Men är så många soldater som ska ha
/// rustats innan rådet är aktuellt, vilket slag de än är av. Turns är ett hus som ska turas om mellan recepten i stället för
/// att göra ett: rådet är följt när ett av husen gör det, inte först när det som kommer ur det är klart. NeighbourInThicket är
/// om en granne har folk i hallonsnåret när rådet är aktuellt, eller inte har det. Utan det spelar det ingen roll.
/// UnderArms är så många soldater som ska finnas just nu, till skillnad från Men som räknar alla som någonsin har rustats.
/// OurClock är om klockan vid snåret går för oss när rådet är aktuellt, eller inte gör det.
/// Watch är rådet om vakten från start: det gäller när den har ätit, och är följt när den har gått till snåret.
/// TakePlace är ett slag av plats (PlaceDef.Index) som gubben ska ta: rådet gäller när den närmaste som ger något är av det slaget, och är
/// följt när han är på väg till en plats eller en vimpel är vår. BeAtPlace är ett slag av plats där han ska stå när den ger något.
/// </summary>
public sealed record Lesson(MissionCondition[] After, MissionCondition[] Until, string Text, int PathTo = -1, int Recruits = 0, int Choose = -1, int Men = 0, int Turns = -1, bool? NeighbourInThicket = null, int UnderArms = 0, bool? OurClock = null, int TakePlace = -1, int BeAtPlace = -1, bool Watch = false, bool NextPlace = false)
{
    /// <summary>Så långt innan platsen ger något sägs det att gubben ska dit. Han hinner över halva kartan, och spelaren hinner läsa.</summary>
    public const int BeThereTicks = 90 * GameState.TicksPerSecond;

    /// <summary>Så lång tid tar det att läsa rådet och skicka honom.</summary>
    private const int HandTicks = 15 * GameState.TicksPerSecond;

    /// <summary>Sägs rådet bara en gång, i stället för tills det är följt?</summary>
    public bool Once => Until.Length == 0 && PathTo < 0 && Recruits == 0 && Choose < 0 && Turns < 0 && !IsAboutAPlace && !Watch;

    private bool IsAboutAPlace => TakePlace >= 0 || BeAtPlace >= 0 || NextPlace;

    /// <summary>Är det dags för rådet?</summary>
    public bool IsDue(GameState s, byte player) => s.MeetsAll(player, After) && Equipped(s, player) >= Men && CanBeTaught(s, player) && (UnderArms == 0 || Soldiers(s, player) >= UnderArms) &&
        (NeighbourInThicket is not { } taken || taken == IsNeighbourInThicket(s, player)) && (OurClock is not { } ours || ours == IsOurClockRunning(s, player)) &&
        (!IsAboutAPlace || PlaceOf(s, player) is not null) && (!NextPlace || Flags(s, player) > 0) && (!Watch || IsWatchFed(s, player));

    public bool IsFollowed(GameState s, byte player) => !Once && (IsChosen(s, player) || (Until.Length > 0 || Choose < 0) && s.MeetsAll(player, Until)) &&
        (PathTo < 0 || Roads.Reaches(s, player, PathTo) || Roads.IsOutOfReach(s, player, PathTo)) && CalledUp(s, player) >= Recruits && (Turns < 0 || TakesTurns(s, player)) &&
        (!IsAboutAPlace || HasGone(s, player)) && (!Watch || IsWatchOut(s, player));

    /// <summary>Är tillfället förbi? Klockan har slagit på platsen där gubben skulle stå, och då ska rådet inte stå kvar.</summary>
    public bool IsPast(GameState s, byte player) => BeAtPlace >= 0 && !IsDue(s, player);

    /// <summary>Platsen på kartan som rådet handlar om just nu, eller null: den inringade.</summary>
    public Place? PlaceOf(GameState s, byte player)
    {
        if (!IsAboutAPlace || s.Places.Count == 0 || s.HeroOf(player) is not { } hero) return null;
        Place? best = null;
        int least = int.MaxValue;
        foreach (var p in s.Places)
        {
            int n;
            if (TakePlace >= 0 || NextPlace)
            {
                // Den närmaste som ger något och inte redan är vår eller en lagkamrats, räknat hemifrån.
                if (p.Def.Hour < 0 || (p.Flag != GameMap.NoOwner && !s.AreEnemies(p.Flag, player)) || s.HomeOf(player) is not { } home) continue;
                n = GameState.Chebyshev(home.Entrance, p.Tile);
            }
            else
            {
                if (p.Def.Index != BeAtPlace || p.Flag != player || p.Def.Pocket < 0 || s.Players[player].Pocket >= 0) continue;
                n = s.TicksToPayment(p);
                if (n < 0 || n > BeThereTicks || n < HandTicks + TicksToWalk(s, hero, p.Tile)) continue;
            }
            if (n < least) (best, least) = (p, n);
        }
        return best is not null && (TakePlace < 0 || best.Def.Index == TakePlace) ? best : null;
    }

    /// <summary>Vägen fågelvägen, över gräs.</summary>
    private static int TicksToWalk(GameState s, Person p, TilePoint to) =>
        GameState.Chebyshev(p.Tile, to) * TerrainRules.StepCost(Terrain.Clearing, MoveClass.Foot) * Pathfinder.Straight * 10 / s.Data.Units[p.Unit].Speed;

    /// <summary>Så många vimplar har gården uppe.</summary>
    private static int Flags(GameState s, byte player)
    {
        int n = 0;
        foreach (var p in s.Places) if (p.Flag == player) n++;
        return n;
    }

    /// <summary>Är gubben på platsen eller på väg dit? Den som ska ta en får ta vilken som helst, och den som ska ta nästa en till.</summary>
    private bool HasGone(GameState s, byte player)
    {
        if (TakePlace >= 0 && Flags(s, player) > 0 || NextPlace && Flags(s, player) > 1) return true;
        if (s.HeroOf(player) is not { Group: >= 0 } hero) return false;
        var g = s.Groups[hero.Group];
        foreach (var p in s.Places)
        {
            if (BeAtPlace >= 0 && (p.Def.Index != BeAtPlace || p.Flag != player) || NextPlace && p.Flag == player) continue;
            if (g.Order is GroupOrder.Idle or GroupOrder.Move && GameState.Chebyshev(g.Anchor, p.Tile) <= s.Data.Places!.TakeRadius) return true;
        }
        return false;
    }

    /// <summary>
    /// Är soldaterna som rådet ber om beställda i logen, fast räfsorna eller rekryterna dröjer? Då är det inget att säga om, men inte heller
    /// dags för nästa råd. I sjunde speltestet sade både Sixten och Major "beställ, ett klick för varje man" när fem redan stod i kön.
    /// </summary>
    public bool IsOnItsWay(GameState s, byte player) => Array.Exists(Until, c => c.Kind == ConditionKind.Equipped) && !IsFollowed(s, player) && Array.TrueForAll(Until, c => IsOrdered(s, player, c));

    private static bool IsOrdered(GameState s, byte player, MissionCondition c)
    {
        if (s.Meets(player, c)) return true;
        if (c.Kind != ConditionKind.Equipped) return false;
        int n = s.Players[player].Equipped[c.Index];
        foreach (var b in s.Buildings)
        {
            if (b.Owner != player || b.IsTaken) continue;
            foreach (var order in b.Orders) if (order.Unit == c.Index) n += order.Count;
        }
        return n >= c.Count;
    }

    /// <summary>
    /// Ett råd om att utbilda någon väntar på Lillstugan. I femte speltestet sade Major "utbilda tre bärare till" två gånger
    /// innan den var byggd, och sedan inte mer.
    /// </summary>
    private bool CanBeTaught(GameState s, byte player)
    {
        if (!Array.Exists(Until, c => c.Kind == ConditionKind.Profession)) return true;
        foreach (var b in s.Buildings) if (b.Owner == player && b.Def.School is not null && b.Stage == BuildingStage.Done && !b.IsTaken) return true;
        return false;
    }

    private bool TakesTurns(GameState s, byte player)
    {
        foreach (var b in s.Buildings) if (b.Owner == player && b.Def.Index == Turns && b.SelectedRecipe < 0) return true;
        return false;
    }

    private bool IsChosen(GameState s, byte player)
    {
        if (Choose < 0) return false;
        foreach (var b in s.Buildings)
        {
            if (b.Owner != player) continue;
            // Handlaren som turas om köper det rådet bad om, fast det är något annat hen håller på med just nu.
            if (b.TradesInTurn && Array.IndexOf(s.Data.Trade.Turns, Choose) >= 0) return true;
            if (b.SelectedRecipe < 0) continue;
            foreach (var a in b.Def.Recipes[b.SelectedRecipe].Out) if (a.Good == Choose) return true;
        }
        return false;
    }

    /// <summary>Alla som har fått utrustning, frånsett kaffedrängarna och djuren.</summary>
    private static int Equipped(GameState s, byte player)
    {
        int n = 0;
        for (int u = 0; u < s.Data.Units.Count; u++)
            if (!s.Data.Units[u].Server && s.Data.Units[u].Recruits > 0) n += s.Players[player].Equipped[u];
        return n;
    }

    /// <summary>
    /// De som kan slåss just nu. I femte speltestet sade Major "anfallsmål: grannens bod, samtliga på en gång" när tolv hade
    /// rustats och två var kvar: slaget var nyss förlorat.
    /// </summary>
    private static int Soldiers(GameState s, byte player)
    {
        int n = 0;
        foreach (var p in s.People)
            if (p.Owner == player && p.Role == PersonRole.Soldier && p.Unit >= 0 && s.Data.Units[p.Unit] is { Server: false, Household: false, Recruits: > 0 }) n++;
        return n;
    }

    /// <summary>
    /// Håller en granne snåret, eller står grannens folk kvar i det medan någon annan också är där? I femte speltestet kom två
    /// cyklister dit, ingen höll snåret så länge, och Major sade "posta fyra man" fast tjugo av grannens stod i ringen.
    /// </summary>
    private static bool IsNeighbourInThicket(GameState s, byte player)
    {
        if (s.ThicketHolder != GameMap.NoOwner) return s.AreEnemies(s.ThicketHolder, player);
        if (!s.HasThicketVictory) return false;
        foreach (var p in s.People)
            if (IsInThicket(s, p) && s.AreEnemies(p.Owner, player)) return true;
        return false;
    }

    /// <summary>
    /// Håller vi snåret, eller en lagkamrat, med en första burk kokad? Då är det där det avgörs. I sjunde speltestet sade Major "anfallsmål:
    /// grannens bod, samtliga på en gång" medan klockan gick för oss. I åttonde sade han det i samma sekund som grannen klev in i ringen: då
    /// håller ingen snåret, och klockan står, men det är just då alla behövs där.
    /// </summary>
    private static bool IsOurClockRunning(GameState s, byte player)
    {
        if (s.ThicketHolder != GameMap.NoOwner) return !s.AreEnemies(s.ThicketHolder, player) && s.HasStartedJam(s.ThicketHolder);
        if (!s.HasThicketVictory) return false;
        foreach (var p in s.People)
            if (IsInThicket(s, p) && !s.AreEnemies(p.Owner, player) && s.HasStartedJam(p.Owner)) return true;
        return false;
    }

    /// <summary>Står där och kan hålla snåret: ingen kaffedräng, inga djur och inte gubben själv.</summary>
    private static bool IsInThicket(GameState s, Person p) =>
        p.Role == PersonRole.Soldier && p.Job == PersonJob.Soldiering && p.Unit >= 0 && s.Data.Units[p.Unit] is { TakesHouses: true, Household: false } && s.IsAtThicket(p.Tile);

    /// <summary>Så mycket humör i snitt ska vakten från start ha när rådet skickar den till snåret, i procent.</summary>
    private const int FedPercent = 75;

    private static bool IsWatchFed(GameState s, byte player)
    {
        if (s.Players[player].Watch == 0) return false;
        int mood = 0, most = 0;
        foreach (var p in s.People)
        {
            if (p.Owner != player || p.Role != PersonRole.Soldier || p.Unit < 0 || s.Data.Units[p.Unit] is { Household: true } or { Server: true }) continue;
            mood += p.Mood;
            most += s.MaxMood(p);
        }
        return mood * 100 >= most * FedPercent;
    }

    /// <summary>Har vakten från start gått till snåret, eller är den slagen? Då finns det inget mer att säga om den.</summary>
    private static bool IsWatchOut(GameState s, byte player)
    {
        if (s.Players[player].Watch == 0) return true;
        foreach (var g in s.Groups)
            if (g.Owner == player && !g.IsEmpty && s.Data.Units[g.Unit] is { Household: false, Server: false } && s.IsNearThicket(g.Anchor)) return true;
        return false;
    }

    private static int CalledUp(GameState s, byte player)
    {
        // De som är soldater nu och de som är rekryter nu. Den som har gett upp är rekryt igen, och räknades två gånger när
        // det var de rustade som räknades: Equipped minskar aldrig.
        int n = 0;
        foreach (var p in s.People)
        {
            if (p.Owner != player) continue;
            if (p.Role == PersonRole.Recruit) n++;
            else if (p.Role == PersonRole.Soldier && p.Unit >= 0 && !s.Data.Units[p.Unit].Hero) n += s.Data.Units[p.Unit].Recruits;
        }
        // Vakten från start är inte inkallad, och inte de som stod där när uppdraget började.
        n -= s.Players[player].Watch;
        if (s.Mission is { } mission && player == 0)
            foreach (var there in mission.Mission.Player.Soldiers) n -= there.Count * s.Data.Units[there.Unit].Recruits;
        foreach (var b in s.Buildings)
        {
            if (b.Owner != player) continue;
            foreach (var q in b.TrainingQueue) if (q.Role == PersonRole.Recruit) n++;
        }
        return n;
    }

    /// <summary>Råden för uppdraget, eller inga om filen inte har några.</summary>
    public static Lesson[] Parse(string json, string mission, GameData data)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("uppdrag", out var all) || !all.TryGetProperty(mission, out var list)) return Array.Empty<Lesson>();
        return Read(list, data);
    }

    /// <summary>
    /// Råden i en match, från "match": fram till de första bröden och de första soldaterna. Ett råd med "start" sägs bara
    /// i en match som började så: en snabbstartad gård har redan husen som den vanliga ska börja med.
    /// Ett råd med "snaret" sägs bara när det går att vinna vid hallonsnåret, ett med "sikt" bara när man inte ser hela kartan, och ett
    /// med "ta_plats" eller "vid_plats" bara när platserna är med. "nasta_plats" kommer när gården har en vimpel uppe och gäller den närmaste som är kvar, och "foljet"
    /// är en mening till, för den som har ett följe från start.
    /// </summary>
    public static Lesson[] ParseMatch(string json, Faction faction, GameData data, MatchStart start = MatchStart.Normal, bool thicket = true, SightRule sight = SightRule.All, PlaceRule places = PlaceRule.None)
    {
        using var doc = JsonDocument.Parse(json);
        return Read(doc.RootElement.GetProperty("match").GetProperty(faction == Faction.Torpet ? "sixten" : "major"), data, start, thicket, sight == SightRule.Seen, places == PlaceRule.Places,
            (start == MatchStart.Quick ? data.QuickStartFor(faction) : data.StartFor(faction)) is { } farm && System.Array.Exists(farm.Guard, g => data.Units[g.Unit].Retinue));
    }

    private static Lesson[] Read(JsonElement list, GameData data, MatchStart start = MatchStart.Normal, bool thicket = false, bool seen = false, bool places = false, bool retinue = false)
    {
        var lessons = new List<Lesson>();
        foreach (var e in list.EnumerateArray())
        {
            if (e.TryGetProperty("start", out var only) && start != only.GetString() switch
                {
                    "vanlig" => MatchStart.Normal,
                    "snabb" => MatchStart.Quick,
                    var other => throw new GameDataException($"radgivare.json: start ska vara vanlig eller snabb, inte {other}"),
                }) continue;
            if (!thicket && e.TryGetProperty("snaret", out var berries) && berries.GetBoolean()) continue;
            if (!seen && e.TryGetProperty("sikt", out var sight) && sight.GetBoolean()) continue;
            int Place(string name) => !e.TryGetProperty(name, out var kind) ? -1 : data.Places?.Find(kind.GetString()!)?.Index ?? throw new GameDataException($"radgivare.json: {name} är {kind}, som inte finns i platser.json");
            int take = Place("ta_plats"), beAt = Place("vid_plats");
            bool nextPlace = e.TryGetProperty("nasta_plats", out var another) && another.GetBoolean();
            if (!places && (take >= 0 || beAt >= 0 || nextPlace)) continue;
            MissionCondition[] Conditions(string name) =>
                e.TryGetProperty(name, out var c) ? MissionReader.ParseConditions(data, c) : Array.Empty<MissionCondition>();
            int path = e.TryGetProperty("stig_till", out var house) ? data.Building(house.GetString()!).Index : -1;
            int choose = e.TryGetProperty("valt", out var good) ? data.GoodIndex(good.GetString()!) : -1;
            int turns = e.TryGetProperty("turas_om", out var shop) ? data.Building(shop.GetString()!).Index : -1;
            bool? neighbour = !e.TryGetProperty("snaret_hos_grannen", out var holder) ? null : holder.GetBoolean();
            bool? clock = !e.TryGetProperty("var_klocka_gar", out var runs) ? null : runs.GetBoolean();
            // Meningen om följet följer med bara när gården har ett.
            string text = e.GetProperty("text").GetString()! + (retinue && e.TryGetProperty("foljet", out var more) ? " " + more.GetString() : "");
            int Number(string name) => e.TryGetProperty(name, out var n) ? n.GetInt32() : 0;
            lessons.Add(new Lesson(Conditions("efter"), Conditions("tills"), text, path, Number("rekryter"), choose, Number("rustade"), turns, neighbour, Number("under_vapen"), clock, take, beAt, e.TryGetProperty("vakt", out var watch) && watch.GetBoolean(), nextPlace));
        }
        return lessons.ToArray();
    }
}
