using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Kartan med fingrar, på en surfplatta. Fingers.cs avgör vilket grepp det är, och här står vad det betyder:
///
/// Ett tryck väljer den närmaste inom en cirkel, för ett finger prickar inte. Är en grupp eller Sixten vald är trycket i stället
/// en order, utom på en egen grupp eller ett eget hus. Ett dubbeltryck på en egen grupp drar ut arméfliken på telefonen. Sixten tar en order och släpps sedan. En grupp är vald tills man släpper den.
/// Ett hus som ska byggas ligger kvar på kartan medan man tittar sig omkring: det flyttas med ett tryck eller genom att man tar tag
/// i det, och ställs ut med bocken (HandBar). Det man har dragit med stigen, gruset, gärdsgården eller kofoten går att ångra, ett
/// drag i taget.
///
/// Med en mus används inget av det här, inte heller på plattan.
/// </summary>
public sealed partial class MapTools
{
    /// <summary>Så långt från fingret, i skärmens enheter, får det man menade ligga. Drygt fem millimeter på en platta och på en telefon.</summary>
    private static readonly float Finger = Phone.IsOn ? 33 : 26;

    /// <summary>Så långt ovanför fingret ligger underkanten av det man bär, så att det syns.</summary>
    private const float Clear = 34;

    /// <summary>Det dragna, för den som ångrar sig: ett drag i taget, det senaste sist.</summary>
    private readonly List<List<(CommandType Type, TilePoint Tile)>> _strokes = new();

    /// <summary>Gärdsgård som ångrades innan den fanns: i paus blir den till först när spelet går igen.</summary>
    private readonly List<TilePoint> _regretted = new();

    /// <summary>Gärdsgården som ska bort så fort kommandot som ställde ut den har körts.</summary>
    public IReadOnlyList<TilePoint> Regretted => _regretted;

    // Från fingret till mitten av huset som bärs
    private Vector2 _grip;

    /// <summary>Fingret pekar på kartan just nu, eller gjorde det nyss: då visas vad det är, som under en mus.</summary>
    public bool IsPointing { get; set; }

    /// <summary>Ska rutan eller huset under pekaren ritas? En mus pekar alltid på något, ett finger bara när det är nere.</summary>
    public bool Shows => !Tablet.Fingers || IsPointing || HasHouse;

    /// <summary>Ett hus att ställa ut, och inte en gärdsgård att dra.</summary>
    public bool HasHouse => Placing is { IsWall: false };

    /// <summary>Verktygen man drar med. Då är ett finger verktyget, och kartan flyttas med två.</summary>
    public bool Draws => Current is Tool.Path or Tool.Gravel or Tool.Demolish || Placing is { IsWall: true };

    /// <summary>Är någon vald som tar emot order?</summary>
    public bool HasSomeoneToOrder => !_hud.IsReplay && (_hud.ScoutSelected || _hud.SelectedGroups.Count > 0);

    /// <summary>Finns det något att dra en ruta runt?</summary>
    public bool HasGroups => _hud.MyGroups.Any();

    /// <summary>Så många gånger har grupper fått order på kartan i matchen: med ett tryck, genom att hålla kvar eller på minikartan.</summary>
    public int OrdersGiven { get; private set; }

    /// <summary>Går det att ångra ett drag?</summary>
    public bool CanUndo => _strokes.Count > 0;

    /// <summary>Hur långt på kartan fingret når, åtminstone så långt som en mus.</summary>
    private float Near => Mathf.Max(WorldView.Tile * 0.45f, Finger / _hud.Camera.Zoom.X);

    /// <summary>Så tätt, i sekunder, och så nära varandra i skärmens enheter, är två tryck ett dubbeltryck.</summary>
    private const double Twice = 0.4;
    private const float Beside = 26;

    // Det senaste trycket som valde en grupp: var, vilken grupp och hur länge sedan.
    private (Vector2 At, int Group, double Ago) _picked = (Vector2.Zero, -1, 0);

    private void Picked(Person p, Vector2 at)
    {
        _picked = (at, p.Group, 0);
        _hud.SelectPerson(p.Id);
    }

    /// <summary>Ett tryck till på gruppen som det förra valde. Den hinner gå en bit, så det är platsen som räknas och inte vem som står där.</summary>
    private bool IsSecond(Vector2 at) =>
        Phone.IsOn && _picked is { Group: >= 0, Ago: < Twice } && _hud.SelectedGroups.Contains(_picked.Group) && at.DistanceTo(_picked.At) * _hud.Camera.Zoom.X < Beside;

    /// <summary>Den närmaste av dem som räknas. På långt håll är det gruppernas tecken som gäller, och figurerna bara när inget tecken är närmare.</summary>
    private (Person Person, float Away)? PersonNear(Vector2 at, float reach, Func<Person, bool> counts)
    {
        var sign = _hud.Tokens.PersonNear(at, reach, counts);
        var figure = _hud.World.PersonNear(at, reach, counts);
        return sign is { } s && (figure is not { } f || s.Away <= f.Away) ? sign : figure;
    }

    private Person? EnemyNear(Vector2 at) => PersonNear(at, Near, IsEnemy)?.Person;

    private bool IsEnemy(Person p) => p is { Role: PersonRole.Soldier, Group: >= 0 } && State.AreEnemies(p.Owner, _hud.Me);

    /// <summary>Fingret pekar här, utan att göra något.</summary>
    public void PointAt(Vector2 at)
    {
        (Mouse, Hover) = (at, WorldView.TileAt(at));
        IsPointing = true;
    }

    /// <summary>Det påbörjade draget blir ingenting: ett finger till kom ner, eller så tog systemet över.</summary>
    public void LetGo()
    {
        (_leftFrom, _rightFrom, _working) = (null, null, false);
        _trail.Clear();
    }

    // ---- Ett tryck ----

    /// <summary>Svarar false när trycket inte gjorde något. Då får det visa vad som finns där.</summary>
    public bool Tap(Vector2 at)
    {
        _hud.TouchMap();
        if (HasHouse)
        {
            // Ett tryck på huset själv flyttar det inte: då hoppade det en ruta när man bara ville ta i det.
            if (!IsOnHouse(at)) SetMiddle(at);
            return true;
        }
        PointAt(at);
        if (Current == Tool.None && IsSecond(at))
        {
            _picked.Group = -1;
            _hud.ShowChosen();
            IsPointing = false;
            return true;
        }
        if (Current != Tool.None)
        {
            if (Draws) BeginStroke();
            Left(true, at, false);
            Left(false, at, false);
            if (Draws) EndStroke();
            return true;
        }
        if (!State.Map.Inside(Hover) && _hud.Tokens.PersonNear(at, Near, _ => true) is null && !IsOnOwnPet(at))
        {
            // Dit går ingen. Då var det inte en order, och Sixten släpps.
            _hud.DropScout();
            return false;
        }
        if (HasSomeoneToOrder) Order(at);
        else return Pick(at);
        return true;
    }

    /// <summary>Den eller det närmaste. Egna soldater går före allt, och ett hus före den som går förbi framför det.</summary>
    private bool Pick(Vector2 at)
    {
        if (IsOnOwnPet(at))
        {
            _hud.SelectScout();
            return true;
        }
        if (OwnSoldierNear(at) is { } own)
        {
            Picked(own.Person, at);
            return true;
        }
        if (OwnScoutNear(at))
        {
            _hud.SelectScout();
            return true;
        }
        var house = BuildingAt(Hover);
        if (PersonNear(at, house is null ? Near : Near * 0.45f, _ => true) is { } someone) _hud.SelectPerson(someone.Person.Id);
        else if ((house ?? HouseNear(at)) is { } found) _hud.SelectBuilding(found.Id);
        else
        {
            _hud.CloseBuilding();
            return false;
        }
        return true;
    }

    private (Person Person, float Away)? OwnSoldierNear(Vector2 at) => PersonNear(at, Near, p => p.Group >= 0 && p.Owner == _hud.Me);

    /// <summary>Mitt på Sixtens eller Majors tecken. Det är litet, så en grupp intill får inte ta trycket.</summary>
    private bool IsOnOwnPet(Vector2 at) => _hud.Tokens.PetAt(at) is { } pet && pet.Player == _hud.Me;

    private bool OwnScoutNear(Vector2 at) => _hud.MascotAt(at) is { } mascot && mascot.Player == _hud.Me;

    /// <summary>Huset som fingret nästan träffade.</summary>
    private Building? HouseNear(Vector2 at)
    {
        Building? best = null;
        float reach = Near * 0.7f;
        foreach (var b in State.Buildings)
        {
            if (_hud.Eyes.Of(b) is not { Stands: true, Stage: not BuildingStage.Ruined } || b.Def.IsWall) continue;
            var ground = new Rect2(b.Origin.X, b.Origin.Y, b.Def.Width, b.Def.Height);
            ground = new Rect2(ground.Position * WorldView.Tile, ground.Size * WorldView.Tile);
            float away = at.DistanceTo(at.Clamp(ground.Position, ground.End));
            if (away < reach) (reach, best) = (away, b);
        }
        return best;
    }

    /// <summary>
    /// De valda går dit eller anfaller. En egen grupp väljs i stället, om den är närmare än fienden, och ett eget hus öppnas.
    /// Dörrens ruta och åkern räknas som mark: annars släppte man gruppen när man ville ställa den hemma på gården.
    /// </summary>
    private void Order(Vector2 at)
    {
        if (IsOnOwnPet(at))
        {
            if (_hud.ScoutSelected) _hud.DropScout();
            else _hud.SelectScout();
            return;
        }
        var enemy = PersonNear(at, Near, IsEnemy);
        // En av de valda blir ensam vald, men är en fiende inom räckhåll var det den man menade: de står tätt i en strid.
        if (PersonNear(at, enemy?.Away ?? Near, p => p.Group >= 0 && p.Owner == _hud.Me && (enemy is null || !_hud.SelectedGroups.Contains(p.Group))) is { } other)
        {
            Picked(other.Person, at);
            return;
        }
        if (enemy is null && OwnScoutNear(at))
        {
            if (_hud.ScoutSelected) _hud.DropScout();
            else _hud.SelectScout();
            return;
        }
        // Ett eget hus kan Sixten ha något att göra vid, men en grupp har det inte.
        bool house = State.Map.Inside(Hover) && State.Map.OccupantAt(Hover) is > 0 and var id && State.Buildings[id - 1] is { Def.IsWall: false } b && b.Owner == _hud.Me && !b.IsTaken;
        if (enemy is null && house && !_hud.ScoutSelected) _hud.SelectBuilding(BuildingAt(Hover)!.Id);
        else
        {
            // Ordern ritas på kartan. En ruta om den som råkade stå där vore bara i vägen.
            OrderTo(at);
            IsPointing = false;
        }
    }

    // ---- Drag, och att ångra dem ----

    public void BeginStroke() => _strokes.Add(new());

    public void EndStroke()
    {
        if (_strokes.Count > 0 && _strokes[^1].Count == 0) _strokes.RemoveAt(_strokes.Count - 1);
    }

    private void Remember(CommandType type, TilePoint tile)
    {
        if (_strokes.Count > 0) _strokes[^1].Add((type, tile));
    }

    /// <summary>Tar tillbaka det senaste draget. En stig som revs läggs ut på nytt och måste trampas upp igen.</summary>
    public void Undo()
    {
        if (_strokes.Count == 0) return;
        _trail.Clear();
        var stroke = _strokes[^1];
        _strokes.RemoveAt(_strokes.Count - 1);
        for (int i = stroke.Count - 1; i >= 0; i--)
        {
            var (type, p) = stroke[i];
            switch (type)
            {
                case CommandType.PlanPath when CanRemovePath(p):
                // Är gruset redan lagt är det för sent: då hade vägen försvunnit.
                case CommandType.PlanGravel when State.GravelSiteAt(p) is not null || _hud.Waiting.Gravel.Contains(p):
                    _hud.Submit(CommandType.RemovePath, p.X, p.Y);
                    break;
                case CommandType.RemovePath when Current == Tool.Gravel:
                    if (CanLayGravel(p) || _hud.Waiting.RemovedPaths.Contains(p)) _hud.Submit(CommandType.PlanGravel, p.X, p.Y);
                    break;
                case CommandType.RemovePath when CanLayPath(p) || _hud.Waiting.RemovedPaths.Contains(p):
                    _hud.Submit(CommandType.PlanPath, p.X, p.Y);
                    break;
                case CommandType.PlaceBuilding:
                    _regretted.Add(p);
                    break;
                // Ett tryck tog bort gärdsgården (MapTools.TakeBack). Väntar den på att rivas ställs den ut på nytt efteråt.
                case CommandType.Demolish when !_regretted.Remove(p) && Placing is { IsWall: true } wall:
                    _hud.Submit(CommandType.PlaceBuilding, wall.Index, p.X, p.Y);
                    break;
            }
        }
        TakeBack();
    }

    /// <summary>Gärdsgården som ångrades. Den rivs när den finns, och det är den först när kommandot som ställde ut den har körts.</summary>
    public void TakeBack()
    {
        for (int i = _regretted.Count - 1; i >= 0; i--)
        {
            var p = _regretted[i];
            if (DemolishAt(p) is { Def.IsWall: true } wall) _hud.Submit(CommandType.Demolish, wall.Id);
            else if (_hud.Waiting.IsUnderHouse(p)) continue;
            _regretted.RemoveAt(i);
        }
    }

    // ---- Huset som ska ställas ut ----

    private static Vector2 SizeOf(BuildingDef def) => new Vector2(def.Width, def.Height) * WorldView.Tile;

    /// <summary>Mitten av husets tomt, på marken.</summary>
    public Vector2 Middle => Placing is { } def && OriginFor(def, Hover) is var o ? new Vector2(o.X, o.Y) * WorldView.Tile + SizeOf(def) / 2 : Mouse;

    /// <summary>Ställer huset så att dess mitt ligger så nära punkten som rutorna medger.</summary>
    private void SetMiddle(Vector2 at)
    {
        if (Placing is not { } def) return;
        var corner = (at - SizeOf(def) / 2) / WorldView.Tile;
        var hover = new TilePoint(Mathf.RoundToInt(corner.X) + (def.Width - 1) / 2, Mathf.RoundToInt(corner.Y) + (def.Height - 1) / 2);
        Hover = new TilePoint(Mathf.Clamp(hover.X, 0, State.Map.Width - 1), Mathf.Clamp(hover.Y, 0, State.Map.Height - 1));
        Mouse = WorldView.TileCenter(Hover);
    }

    /// <summary>Tomten, åkern och dörrens ruta, med lite till runt om: där tar fingret tag i huset.</summary>
    public bool IsOnHouse(Vector2 at)
    {
        if (!HasHouse || Placing is not { } def) return false;
        var o = OriginFor(def, Hover);
        var ground = new Rect2(o.X, o.Y, def.Width + def.FieldWidth, def.Height + 1);
        return new Rect2(ground.Position * WorldView.Tile, ground.Size * WorldView.Tile).Grow(14 / _hud.Camera.Zoom.X).HasPoint(at);
    }

    public void TakeHouse(Vector2 at) => _grip = Middle - at;

    /// <summary>
    /// Huset följer fingret. lifted går från 0 till 1 medan det lyfts: då ligger det ovanför fingret med dörren synlig, var man än
    /// tog tag i det.
    /// </summary>
    public void CarryHouse(Vector2 at, float lifted)
    {
        if (!HasHouse) return;
        float above = -(SizeOf(Placing!).Y / 2 + WorldView.Tile * 0.6f + Clear / _hud.Camera.Zoom.X);
        SetMiddle(at + new Vector2(_grip.X, Mathf.Lerp(_grip.Y, Mathf.Min(_grip.Y, above), lifted)));
    }

    /// <summary>Bocken: huset ställs där det ligger. Går det inte säger berättaren varför, som när man klickar med musen.</summary>
    public void SetDown()
    {
        if (HasHouse) UseTool(Hover, WorldView.TileCenter(Hover), false);
    }

    /// <summary>Så nära är kartan i vanliga fall. Längre bort än så går den bara när ett hus är bredare än det som är fritt.</summary>
    private const float UsualZoom = 0.5f;

    /// <summary>
    /// Huset man just har valt i byggfliken läggs mitt i det som syns, eller på det närmaste stället där det går att bygga, helst
    /// utan att en stig försvinner och där det finns något att hämta. Byter man till ett annat hus tar det samma plats.
    ///
    /// Bredvid rutan som säger vad det är för ett hus är det smalt på en telefon. Har man tittat nära backar kartan så mycket att
    /// huset och knapparna får plats där, och ligger huset ändå under rutan glider kartan åt sidan.
    /// </summary>
    private void SetDownInView(BuildingDef def, bool held)
    {
        var screen = _hud.ScreenSize;
        bool beside = _hud.Card.IsKept;
        // Kartan kan vara på väg åt sidan för det man nyss tryckte på. Nu är det huset som gäller.
        if (beside) _hud.LetMapBe();
        float left = beside ? _hud.Card.GetRect().End.X : Hud.MapLeft;
        // På en telefon ligger lappen om snåret eller spelarna ofta precis där krysset och bocken hamnar när huset inte ryms under den.
        float top = beside && Phone.IsOn && _hud.CornerNote is { } note ? Mathf.Max(60, note.End.Y) : 60;
        var room = new Rect2(left, top, screen.X - Phone.Right - left, screen.Y - top - (beside && Phone.IsOn ? HandBar.Edge : 0));
        // Är det så smalt att knapparna inte ryms bredvid rådgivarens porträtt ska de stå ovanför det. Annars hamnade de under rutan.
        bool narrow = beside && room.Size.X < HandBar.KeysWide + AdvisorCorner.PortraitSize + HandBar.Edge * 2;
        if (narrow) room.Size -= new Vector2(0, AdvisorCorner.PortraitSize + 4);
        var center = room.GetCenter();
        float least = Mathf.Min(UsualZoom, room.Size.X / (def.Width * WorldView.Tile));
        float zoom = _hud.Camera.Zoom.X, closer = beside ? Mathf.Min(1, Mathf.Max(least, HandBar.FitsIn(def, room.Size)) / zoom) : 1;
        // Var en punkt på marken ligger på skärmen när kartan har backat färdigt.
        Vector2 Seen(Vector2 ground) => center + (_hud.OnScreen(ground) - center) * closer;

        if (!held || !room.Grow(-20).HasPoint(Seen(Mouse)))
        {
            SetMiddle(_hud.GroundAt(center));
            var middle = Hover;
            // En telefon är så låg att det annars nästan inte finns några rutor att välja bland.
            float edge = Phone.IsOn ? 40 : 80;
            bool Suits(TilePoint origin) => Enumerable.Range(0, def.Width * def.Height).All(i => _hud.Eyes.Map.PathAt(new TilePoint(origin.X + i % def.Width, origin.Y + i / def.Width)) == PathState.None)
                && (!Gathers(def).Any() || Harvest(def, origin).Any());
            var free = from dy in Enumerable.Range(-7, 15)
                from dx in Enumerable.Range(-9, 19)
                let p = new TilePoint(middle.X + dx, middle.Y + dy)
                orderby dx * dx + dy * dy
                where State.Map.Inside(p) && room.Grow(-edge).HasPoint(Seen(WorldView.TileCenter(p))) && CanPlace(def, OriginFor(def, p))
                select p;
            var places = free.ToList();
            Hover = places.Where(p => Suits(OriginFor(def, p))).Concat(places).Append(middle).First();
            Mouse = WorldView.TileCenter(Hover);
        }
        if (!beside) return;
        float half = Mathf.Min(Mathf.Max(SizeOf(def).X * zoom * closer, HandBar.KeysWide) / 2 + 4, room.Size.X / 2);
        var at = Seen(Middle);
        var aside = new Vector2(at.X - Mathf.Max(room.Position.X + half, Mathf.Min(at.X, room.End.X - half)), 0);
        // Knapparna ska få plats under huset, men hellre lite av dem på huset än taket under raden överst.
        if (Phone.IsOn) aside.Y = Mathf.Min(Mathf.Max(0, at.Y + HandBar.Below(def, zoom * closer) - room.End.Y), at.Y - SizeOf(def).Y / 2 * zoom * closer - room.Position.Y);
        if (closer < 1 || aside != Vector2.Zero) _hud.ViewRequested?.Invoke(closer, center, aside / (zoom * closer));
    }
}
