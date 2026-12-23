using System;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>
/// Arbetet ute på kartan. Skogshuggaren, stenröjaren, slåtterkarlen, fiskaren, bärplockaren och
/// skrotsamlaren går från sitt hus till en ruta inom räckhåll, arbetar där, bär hem varan och lägger
/// den i husets utlager. Bonden sår och skördar åkerns rutor, en i taget.
///
/// En tur: AtWork (inne) → ToField → Gathering → FromField → AtWork. Receptets tid är hela turen:
/// arbetet på rutan kortas med gångtiden fram och tillbaka, ner till ett kortaste arbete.
/// Huset har receptet som pågående (CurrentRecipe) så länge arbetaren är ute.
/// </summary>
public sealed partial class GameState
{
    /// <summary>Arbetaren är inne i sitt hus. Är det ett hus med arbete ute går hen ut när det finns något att göra.</summary>
    private void WorkOutdoors(Person p)
    {
        var home = _buildings[p.Target];
        if (!home.Def.WorksOutside || home.WorkerId != p.Id || home.IsTaken || home.Stage != BuildingStage.Done) return;
        if (p.Timer > 0)
        {
            p.Timer--;
            return;
        }
        if (!TryStartTrip(p, home)) p.Timer = Data.Outdoor.RetryTicks;
    }

    private bool TryStartTrip(Person p, Building home)
    {
        int recipe;
        TilePoint? target = null;
        if (home.Def.FieldWidth > 0) recipe = NextFieldJob(home, p.Id, out target);
        else
        {
            var tiles = new TilePoint?[home.Def.Recipes.Length];
            recipe = home.NextOutdoorRecipe(r =>
                (r.Gather ?? home.Def.Gather) is { } g && (tiles[Array.IndexOf(home.Def.Recipes, r)] = FindGatherTile(home, g, p.Id, IsInTheEast(p.Owner))) is not null, _needFor ??= NeedFor);
            if (recipe >= 0) target = tiles[recipe];
        }
        if (recipe < 0 || target is not { } tile || !WalkTo(p, tile)) return false;

        home.BeginOutdoor(recipe);
        p.Inside = false;
        PeopleOnTile[Map.Index(p.Tile)]++;
        p.Job = PersonJob.ToField;
        p.TargetTile = tile;
        p.TripTicks = 0;
        return true;
    }

    /// <summary>
    /// Närmaste ruta med något att hämta som ingen annan är på väg till. Vatten går man inte ut i:
    /// fiskaren ställer sig på närmaste strandkant.
    /// </summary>
    private TilePoint? FindGatherTile(Building home, GatherDef g, int person, bool mirrored = false)
    {
        // Grannens soldater står i snåret: då plockar ingen annan där.
        bool closed = g.Terrain == Terrain.RaspberryThicket && !MayPickInThicket(home.Owner);
        var from = home.Entrance;
        bool shore = !TerrainRules.IsPassable(g.Terrain, MoveClass.Foot);
        return NearestTile(from, g.Radius, t =>
            (shore ? Map.IsWalkable(t, MoveClass.Foot) && NextTo(t, g.Terrain) : HasResource(t, g))
            && !(closed && IsAtThicket(t)) && !TileWorked(t, person) && Connected(from, t), mirrored);
    }

    /// <summary>Finns det något att ta på rutan? I skogen ska en gran vara fullvuxen.</summary>
    private bool HasResource(TilePoint t, GatherDef g)
    {
        if (Map.TerrainAt(t) != g.Terrain || Map.OccupantAt(t) != 0) return false;
        return g.Terrain != Terrain.Forest || Map.TreeCount(t, TreeStage.Grown) > 0;
    }

    private bool NextTo(TilePoint t, Terrain terrain)
    {
        foreach (var (dx, dy) in Neighbours4)
        {
            var q = new TilePoint(t.X + dx, t.Y + dy);
            if (Map.Inside(q) && Map.TerrainAt(q) == terrain) return true;
        }
        return false;
    }

    private static readonly (int, int)[] Neighbours4 = { (0, -1), (1, 0), (0, 1), (-1, 0) };

    /// <summary>Är någon annan på väg till rutan eller arbetar där?</summary>
    private bool TileWorked(TilePoint t, int except)
    {
        foreach (var q in _people)
            if (q.Id != except && q.Job is PersonJob.ToField or PersonJob.Gathering && q.TargetTile == t) return true;
        return false;
    }

    /// <summary>
    /// Bondens nästa ruta: en mogen ruta skördas först, om skörden får plats i utlagret; annars sås en
    /// tom ruta med den valda grödan. Svarar receptets nummer, eller -1 när inget finns att göra.
    /// </summary>
    private int NextFieldJob(Building farm, int person, out TilePoint? target)
    {
        target = null;
        if (farm.CurrentRecipe >= 0) return -1;
        TilePoint? sow = null;
        foreach (var t in Building.FieldTiles(farm.Def, farm.Origin))
        {
            if (Map.TerrainAt(t) != Terrain.Field || TileWorked(t, person)) continue;
            var stage = Map.CropAt(t);
            if (stage == CropStage.Ripe && farm.HasRoomFor(Map.CropKindAt(t)))
            {
                target = t;
                return Map.CropKindAt(t);
            }
            if (sow is null && stage is CropStage.Plowed or CropStage.Stubble) sow = t;
        }
        if (sow is null) return -1;
        target = sow;
        return farm.NextCrop(_needFor ??= NeedFor);
    }

    /// <summary>Framme vid rutan: arbetet börjar. Gångtiden dit och hem dras från receptets tid.</summary>
    private void ArriveOutdoors(Person p)
    {
        var home = _buildings[p.Target];
        if (!WorksAt(p, home) || home.CurrentRecipe < 0)
        {
            AbandonTrip(p);
            return;
        }
        if (p.Tile != p.TargetTile)
        {
            GoHome(p, home);
            return;
        }
        int ticks = home.Def.Recipes[home.CurrentRecipe].Ticks;
        // Bonden gör två turer per skörd: en för att så och en för att skörda.
        if (home.Def.FieldWidth > 0) ticks /= 2;
        ticks -= 2 * p.TripTicks;
        if (p.WorkBonusTicks > 0) ticks = ticks * 100 / (100 + Data.BonusPercent(FoodBonus.Work));
        p.Job = PersonJob.Gathering;
        p.Timer = IntMath.Max(Data.Outdoor.MinWorkTicks, ticks);
    }

    /// <summary>Arbetar på rutan. När tiden är ute tas varan och arbetaren går hem.</summary>
    private void WorkOnTile(Person p)
    {
        var home = _buildings[p.Target];
        if (!WorksAt(p, home) || home.CurrentRecipe < 0)
        {
            AbandonTrip(p);
            return;
        }
        if (--p.Timer > 0) return;

        var recipe = home.Def.Recipes[home.CurrentRecipe];
        bool got = home.Def.FieldWidth > 0
            ? TendField(p.TargetTile, home)
            : (recipe.Gather ?? home.Def.Gather) is { } g && Take(p.TargetTile, g, home);
        p.Carrying = got && recipe.Out.Length > 0 ? recipe.Out[0].Good : -1;
        GoHome(p, home);
    }

    /// <summary>Skördar en mogen ruta (true) eller sår en tom (false).</summary>
    private bool TendField(TilePoint t, Building farm)
    {
        if (Map.TerrainAt(t) != Terrain.Field) return false;
        var stage = Map.CropAt(t);
        if (stage == CropStage.Ripe && Map.CropKindAt(t) == farm.CurrentRecipe)
        {
            Map.SetCrop(t, CropStage.Stubble, farm.CurrentRecipe);
            return true;
        }
        if (stage is CropStage.Plowed or CropStage.Stubble)
        {
            Map.SetCrop(t, CropStage.Sown, farm.CurrentRecipe);
            farm.Gathered++;
        }
        return false;
    }

    /// <summary>
    /// Tar varan från rutan. Det som tar slut (sten, skrot) räknas av, och en tom ruta blir glänta.
    /// I skogen fälls en fullvuxen gran, och skogshuggaren planterar en ny per PlantEvery fällda.
    /// </summary>
    private bool Take(TilePoint t, GatherDef g, Building home)
    {
        if (!TerrainRules.IsPassable(g.Terrain, MoveClass.Foot)) return NextTo(t, g.Terrain);
        if (!HasResource(t, g)) return false;

        if (g.Terrain == Terrain.Forest)
        {
            for (int slot = 0; slot < GameMap.TreesPerTile; slot++)
            {
                if (Map.TreeAt(t, slot) != TreeStage.Grown) continue;
                Map.SetTree(t, slot, TreeStage.Stump);
                break;
            }
            if (Map.StandingTrees(t) == 0) Map.SetTerrain(t, Terrain.Clearing);
        }
        else if (g.PerTile > 0)
        {
            if (Map.TakenAt(t) + 1 >= g.PerTile) Map.SetTerrain(t, Terrain.Clearing);
            else Map.SetTaken(t, Map.TakenAt(t) + 1);
        }
        else return true;

        home.Gathered++;
        if (g.PlantEvery > 0 && home.Gathered % g.PlantEvery == 0) Plant(home, g);
        return true;
    }

    /// <summary>
    /// En ny planta: helst där en gran har fällts i skogen, annars på en glänta intill skogen eller
    /// intill platsen där den sista fälldes.
    /// </summary>
    private void Plant(Building b, GatherDef g)
    {
        var thinned = NearestTile(b.Entrance, g.Radius, p => Map.TerrainAt(p) == g.Terrain && Map.TreeCount(p, TreeStage.Stump) > 0, IsInTheEast(b.Owner));
        if (thinned is not { } t)
        {
            var clearing = NearestTile(b.Entrance, g.Radius, p => CanPlantOn(b.Owner, p) && NextToTerrainOrClearedForest(p, g.Terrain), IsInTheEast(b.Owner));
            if (clearing is not { } c) return;
            Map.SetTerrain(c, g.Terrain);
            for (int slot = 0; slot < GameMap.TreesPerTile; slot++) Map.SetTree(c, slot, TreeStage.Stump);
            t = c;
        }
        for (int slot = 0; slot < GameMap.TreesPerTile; slot++)
        {
            if (Map.TreeAt(t, slot) != TreeStage.Stump) continue;
            Map.SetTree(t, slot, TreeStage.Seedling);
            return;
        }
    }

    private void GoHome(Person p, Building home)
    {
        if (!WalkTo(p, home.Entrance))
        {
            AbandonTrip(p);
            return;
        }
        p.Job = PersonJob.FromField;
    }

    /// <summary>Hemma vid dörren: varan läggs i utlagret och arbetaren går in.</summary>
    private void ComeHome(Person p)
    {
        var home = _buildings[p.Target];
        if (!WorksAt(p, home))
        {
            AbandonTrip(p);
            return;
        }
        if (p.Tile != home.Entrance)
        {
            GoHome(p, home);
            return;
        }
        if (home.FinishOutdoor(p.Carrying >= 0) is { } done)
            foreach (var a in done.Out) _players[home.Owner].Produced[a.Good] += a.Count;
        p.Carrying = -1;
        p.Job = PersonJob.AtWork;
        p.Timer = 0;
        p.Inside = true;
        PeopleOnTile[Map.Index(p.Tile)]--;
        home.HasWorker = true;
    }

    private static bool WorksAt(Person p, Building home) =>
        home.WorkerId == p.Id && !home.IsTaken && home.Stage == BuildingStage.Done;

    /// <summary>Turen avbryts: huset är taget, vägen är stängd eller platsen är någon annans. Det hen bär är borta.</summary>
    private void AbandonTrip(Person p)
    {
        LeaveTrip(p);
        p.Carrying = -1;
        MakeIdle(p);
    }

    /// <summary>Den som är ute på en tur och slutar (ger upp, eller avbryter): huset står utan pågående arbete.</summary>
    private void LeaveTrip(Person p)
    {
        if (p.Job is not (PersonJob.ToField or PersonJob.Gathering or PersonJob.FromField)) return;
        if (p.Target < 0 || p.Target >= _buildings.Count) return;
        var home = _buildings[p.Target];
        if (home.WorkerId != p.Id) return;
        home.FinishOutdoor(false);
        home.HasWorker = false;
    }

    /// <summary>För tester: en arbetare av husets yrke som redan står inne och arbetar.</summary>
    internal Person? StaffAtOnce(Building b)
    {
        if (b.Def.Worker is null) return null;
        var p = SpawnProfession(b.Owner, Data.Professions[Data.ProfessionIndex(b.Def.Worker)], b.Entrance);
        b.WorkerId = p.Id;
        b.HasWorker = true;
        p.Job = PersonJob.AtWork;
        p.Target = b.Id;
        p.Inside = true;
        PeopleOnTile[Map.Index(p.Tile)]--;
        return p;
    }
}
