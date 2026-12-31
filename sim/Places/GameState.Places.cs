using System;
using System.Collections.Generic;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;
using Hallonkriget.Sim.Places;

namespace Hallonkriget.Sim;

/// <summary>
/// Platserna på kartan, i en match där valet Platser är på (PlaceRule.Places, sim/Places/README.md). Bara Algot och Holger tar
/// dem. Vimpeln hänger kvar när gubben går, tills en annan gårds gubbe byter den. En gång om dagen betalar platsen gården vars
/// vimpel hänger där.
///
/// Utan valet finns inga platser: då räknas ingenting, och ingenting läggs i kontrollsumman.
/// </summary>
public sealed partial class GameState
{
    /// <summary>Slåss gårdarna om platserna i den här matchen?</summary>
    public PlaceRule PlaceRule { get; private init; }

    private readonly List<Place> _places = new();

    /// <summary>Platserna på kartan, i kartfilens ordning. Tomt när valet är av.</summary>
    public IReadOnlyList<Place> Places => _places;

    private void SetUpPlaces(MapDef? map)
    {
        if (PlaceRule == PlaceRule.None || map is null) return;
        var rules = Data.Places ?? throw new ArgumentException("Speldatan har inga regler för platserna");
        foreach (var p in map.Places)
            _places.Add(new Place(_places.Count, rules.Find(p.Kind) ?? throw new ArgumentException($"Okänt slags plats på kartan: {p.Kind}"), p.At));
    }

    // ---- Gänget ----

    /// <summary>
    /// Har gubbarna sina kompisar med sig? Bara när två gårdar möts med valet Platser på. Med fyra gårdar blev för många matcher mellan
    /// datorer oavgjorda (docs/granskning/slutgranskning/tidigt-krig.md). Antalet är matchens gårdar och inte kartans: två på en karta
    /// för fyra har sina gäng. Utan gäng är matchen och kontrollsumman som om det inte fanns.
    /// </summary>
    public bool HasGang => _places.Count > 0 && GangFor(PlaceRule, _players.Count);

    /// <summary>Regeln om när gänget är med, också för den som frågar innan matchen finns (råden).</summary>
    public static bool GangFor(PlaceRule places, int farms) => places == PlaceRule.Places && farms == 2;

    /// <summary>Gänget kommer ut genom dörren och ställer sig bredvid gubben. Det kostar ingenting och äter inget.</summary>
    private void SpawnGang(byte player, Building home)
    {
        if (!HasGang) return;
        foreach (var u in Data.Units)
            for (int i = 0; u.Gang && i < Data.Places!.Gang; i++) MakeSoldier(SpawnPerson(player, PersonRole.Soldier, home.Entrance), u, null);
    }

    // ---- Frågorna ----

    /// <summary>Hör rutan till en plats? Där går det att gå men inte att bygga.</summary>
    public bool BelongsToPlace(TilePoint t)
    {
        foreach (var p in _places)
            if (Chebyshev(p.Tile, t) <= Data.Places!.Room) return true;
        return false;
    }

    /// <summary>Gårdens gubbe när han är ute i fält, eller null när han är hemma och vilar, på väg hem eller inte finns.</summary>
    public Person? HeroOf(int player)
    {
        foreach (var p in _people)
            if (p.Owner == player && p.Job == PersonJob.Soldiering && IsHero(p)) return p;
        return null;
    }

    /// <summary>Jakttornet som gubben står uppe i, eller null. Han är uppe när han står på tornets ruta och den egna vimpeln hänger där.</summary>
    public Place? TowerOf(Person hero)
    {
        if (_places.Count == 0 || hero.Job != PersonJob.Soldiering || !IsHero(hero)) return null;
        foreach (var p in _places)
            if (p.Def.IsTower && p.Flag == hero.Owner && p.Tile == hero.Tile) return p;
        return null;
    }

    /// <summary>Är rutan ett jakttorn, och personen inte någons gubbe? Bara gubben får plats där uppe.</summary>
    private bool IsClosedTower(TilePoint t, Person p)
    {
        if (_places.Count == 0 || IsHero(p)) return false;
        foreach (var place in _places)
            if (place.Def.IsTower && place.Tile == t) return true;
        return false;
    }

    /// <summary>Står personen så nära en plats att det går att ta den, och att få det den ger i fickan?</summary>
    private bool IsAtPlace(Person p)
    {
        foreach (var place in _places)
            if (Chebyshev(p.Tile, place.Tile) <= Data.Places!.TakeRadius) return true;
        return false;
    }

    /// <summary>Tick till platsen betalar nästa gång, eller -1 för den som aldrig gör det. Räknar inte om vimpeln hänger där.</summary>
    public int TicksToPayment(Place place)
    {
        if (place.Def.Hour < 0) return -1;
        // En timme i taget: högst två dygn, för den som är stängd på söndagen.
        int hour = GameClock.WeekTicks / (7 * 24);
        for (int ticks = 0; ticks <= 49 * (hour + 1); ticks += hour)
        {
            if (GameClock.Hour(Clock + ticks) != place.Def.Hour) continue;
            // Rätt timme. Den började strax innan, eller så är det den som pågår nu.
            int first = Clock + ticks;
            while (GameClock.Hour(first - 1) == place.Def.Hour) first--;
            if (first >= Clock && place.Def.PaysAt(first)) return first - Clock;
        }
        return -1;
    }

    // ---- Ticket ----

    private void UpdatePlaces()
    {
        if (_places.Count == 0 || Winner >= 0) return;
        foreach (var place in _places)
        {
            if (TickCount % TicksPerSecond == 0) Take(place);
            if (place.Flag != GameMap.NoOwner && place.Def.PaysAt(Clock)) Pay(place);
        }
    }

    /// <summary>
    /// En gång i sekunden: gubben som står vid platsen hissar vimpeln när han har stått där länge nog. Är en fiende för nära väntar
    /// han, och går han därifrån får han börja om.
    /// </summary>
    private void Take(Place place)
    {
        var rules = Data.Places!;
        Person? hero = null;
        foreach (var p in _people)
            if (p.Job == PersonJob.Soldiering && IsHero(p) && Chebyshev(p.Tile, place.Tile) <= rules.TakeRadius && (hero is null || p.Owner == place.Taker)) hero = p;
        // En lagkamrats vimpel får hänga.
        if (hero is null || (place.Flag != GameMap.NoOwner && !AreEnemies(place.Flag, hero.Owner)))
        {
            (place.Taker, place.TakeTicks) = (GameMap.NoOwner, 0);
            return;
        }
        foreach (var p in _people)
            if (p.Role == PersonRole.Soldier && p.Job == PersonJob.Soldiering && p.Unit >= 0 && !Data.Units[p.Unit].Server && AreEnemies(p.Owner, hero.Owner) && Chebyshev(p.Tile, place.Tile) <= rules.ClearRadius) return;
        if (place.Taker != hero.Owner)
        {
            (place.Taker, place.TakeTicks) = (hero.Owner, 0);
            Emit(new GameEvent(GameEventKind.PlaceTaking, hero.Owner, Person: hero.Id, At: place.Tile, Place: place.Id));
        }
        place.TakeTicks += TicksPerSecond;
        if (place.TakeTicks < rules.TakeTicks) return;
        int before = place.Flag == GameMap.NoOwner ? -1 : place.Flag;
        (place.Flag, place.Taker, place.TakeTicks) = (hero.Owner, GameMap.NoOwner, 0);
        Emit(new GameEvent(GameEventKind.PlaceTaken, hero.Owner, Person: hero.Id, Target: before, At: place.Tile, Place: place.Id));
    }

    /// <summary>Gåvan till gården, och saken i fickan till gubben om han står där. En gård utan förråd får inga varor.</summary>
    private void Pay(Place place)
    {
        byte owner = place.Flag;
        if (_players[owner].Defeated) return;
        if (StoreFor(owner) is { } store)
            foreach (var gift in place.Def.Gift)
            {
                for (int n = 0; n < gift.Count; n++) store.PutOnTop(gift.Good);
                Emit(new GameEvent(GameEventKind.PlacePaid, owner, Building: store.Id, At: place.Tile, Good: gift.Good, Count: gift.Count, Place: place.Id));
            }
        if (place.Def.Mood > 0)
        {
            foreach (var p in _people)
                if (p.Owner == owner) Cheer(p, place.Def.Mood);
            Emit(new GameEvent(GameEventKind.PlacePaid, owner, At: place.Tile, Count: place.Def.Mood, Place: place.Id));
        }
        // En sak i taget: den nya byts mot den gamla.
        if (place.Def.Pocket < 0 || HeroOf(owner) is not { } hero || Chebyshev(hero.Tile, place.Tile) > Data.Places!.TakeRadius) return;
        _players[owner].Pocket = place.Def.Pocket;
        Emit(new GameEvent(GameEventKind.PocketFilled, owner, Person: hero.Id, At: hero.Tile, Place: place.Id, Trick: place.Def.Pocket));
    }

    /// <summary>Ger humör, högst till fullt. Den som har gett upp och går hem eller vilar får inget. Svarar om det gick.</summary>
    private bool Cheer(Person p, int mood)
    {
        if (!CanCheer(p)) return false;
        p.Mood = IntMath.Min(MaxMood(p), p.Mood + mood);
        return true;
    }

    private bool CanCheer(Person p) => p.Mood > 0 && p.Job is not (PersonJob.ToHome or PersonJob.Resting) && p.Mood < MaxMood(p);

    private void AddPlacesToHash(ref StateHasher h)
    {
        if (PlaceRule == PlaceRule.None) return;
        Data.AddPlacesToHash(ref h, HasGang);
        h.Add(_places.Count);
        foreach (var p in _places) p.AddToHash(ref h);
    }
}
