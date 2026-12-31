using System.Collections.Generic;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Military;

public enum GroupOrder : byte
{
    /// <summary>Står i formation på sin plats. Fiender inom synhåll anfalls, men jagas inte längre bort än CombatRules.HoldRadius.</summary>
    Idle,

    /// <summary>Marscherar till Anchor och struntar i fiender som inte står intill. Reträtten är också en marsch, men då springer de förbi också dem (GameState.Retreat.cs).</summary>
    Move,

    /// <summary>Anfaller gruppen Target, tills den är slagen eller har flytt mer än CombatRules.ChaseRadius.</summary>
    AttackGroup,

    /// <summary>Går till byggnaden Target och tar den.</summary>
    AttackBuilding,
}

/// <summary>
/// En grupp soldater av samma slag, som i KaM: en formation med rader och kolumner, en riktning
/// och en främsta ruta (Anchor) som formationen ställer upp bakom. Members[0] är ledaren.
/// Id är platsen i GameState.Groups; en tom grupp ligger kvar så att numren inte ändras.
/// </summary>
public sealed class Group
{
    public int Id { get; }
    public byte Owner { get; }
    public int Unit { get; }
    public List<int> Members { get; } = new();

    /// <summary>Hur många som står i bredd.</summary>
    public int Columns { get; internal set; }

    /// <summary>Riktningen, 0 är norr och sedan medurs i åttondelar: 2 öster, 4 söder, 6 väster.</summary>
    public int Facing { get; internal set; }

    /// <summary>Mitten av främsta raden.</summary>
    public TilePoint Anchor { get; internal set; }

    public GroupOrder Order { get; internal set; }

    /// <summary>Gruppen eller byggnaden som anfalls, eller -1.</summary>
    public int Target { get; internal set; } = -1;

    /// <summary>
    /// Var gruppen stod när den fick order att anfalla en annan, och var den andra stod då. Den som har kommit för långt bort räknat
    /// därifrån får gå, och gruppen ställer sig där fienden stod (GameState.HasFled).
    /// </summary>
    public TilePoint OrderedFrom { get; internal set; }
    public TilePoint OrderedTo { get; internal set; }

    /// <summary>Gruppen står still till det här ticket (kafferasten).</summary>
    public int StillUntil { get; internal set; }

    /// <summary>
    /// Marschen gruppen är med i sedan den senaste ordern, och ticket då den gavs. Grupper som fick samma order på en gång
    /// har samma nummer (GameState.JoinMarch).
    /// </summary>
    public int March { get; internal set; }
    public int OrderedAt { get; internal set; } = -1;

    /// <summary>Högst så fort går soldaterna medan marschen pågår, eller noll. Räknas ut i varje tick, så det står inte i kontrollsumman.</summary>
    internal int Pace { get; set; }

    /// <summary>
    /// Kom ordern att gå från en spelare? Då går den som skjuter på en gång, också med en fiende inom skotthåll (GameState.GoesAtOnce).
    /// Datorn flyttar sina grupper utan kommandon, och de skjuter först, som förut.
    /// </summary>
    public bool AtOnce { get; internal set; }

    /// <summary>Tidigast då kan gruppen storma igen.</summary>
    public int StormReadyAt { get; internal set; }

    /// <summary>Tidigast då kan gruppen göra reträtt igen.</summary>
    public int RetreatReadyAt { get; internal set; }

    /// <summary>Är någon i gruppen i strid? Räknas ut i varje tick, så det står inte i kontrollsumman.</summary>
    internal bool InBattle { get; set; }

    /// <summary>Ordern är ny, och marschen har inte ställts upp och fått sin väg än (GameState.FormMarches).</summary>
    internal bool IsNewOrder { get; set; }

    /// <summary>
    /// Vägen som alla grupper i marschen följer, glest utsatta rutor, och den gruppen är på väg till. Tom för den som går
    /// ensam och när gruppen är nästan framme: då går var och en till sin plats.
    /// </summary>
    public IReadOnlyList<TilePoint> Route { get; internal set; } = System.Array.Empty<TilePoint>();
    public int RouteAt { get; internal set; }

    /// <summary>
    /// Gruppens plats i en marsch som går till anfall: så många rutor åt sidan från vägen och bakom de främsta. Och ticket
    /// då gruppen började gå mot rutan på vägen, så att de andra inte väntar för evigt på den som har fastnat.
    /// </summary>
    public int RouteSide { get; internal set; }
    public int RouteBack { get; internal set; }
    internal int RouteSince { get; set; }
    public TilePoint? NextOnRoute => Order != GroupOrder.Idle && RouteAt < Route.Count ? Route[RouteAt] : null;

    /// <summary>
    /// Uppställd spegelvänt, med ledaren på den andra flanken: grupperna från gården i kartans östra halva. På ett slagfält med arméer i
    /// både norr och söder speglas de södra en gång till (GameState.IsInTheSouth).
    /// </summary>
    public bool Mirrored { get; internal init; }

    /// <summary>Kommer gruppen från kartans östra halva? Av två rutor som är lika bra tar den då den östra.</summary>
    internal bool FromTheEast { get; init; }

    public bool IsEmpty => Members.Count == 0;

    internal Group(int id, byte owner, int unit, TilePoint anchor, int facing, int columns)
    {
        Id = id;
        Owner = owner;
        Unit = unit;
        Anchor = anchor;
        Facing = facing;
        Columns = columns;
    }

    public static readonly (int X, int Y)[] Directions =
    {
        (0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1),
    };

    /// <summary>Riktningen från a mot b, närmast av de åtta. Samma ruta: oförändrad.</summary>
    public static int DirectionTo(TilePoint a, TilePoint b, int fallback)
    {
        int dx = b.X - a.X, dy = b.Y - a.Y;
        if (dx == 0 && dy == 0) return fallback;
        // Diagonalt om den kortare sidan är minst hälften av den längre.
        int sx = IntMath.Abs(dx) * 2 >= IntMath.Abs(dy) ? IntMath.Sign(dx) : 0;
        int sy = IntMath.Abs(dy) * 2 >= IntMath.Abs(dx) ? IntMath.Sign(dy) : 0;
        for (int i = 0; i < Directions.Length; i++)
            if (Directions[i] == (sx, sy)) return i;
        return fallback;
    }

    /// <summary>Platsen i formationen för medlem nummer slot: rad för rad bakåt, mitten först i bredd.</summary>
    public TilePoint SlotTile(int slot) => SlotTile(slot, Anchor);

    /// <summary>Platsen när gruppen är på väg mot en ruta på marschens väg.</summary>
    internal TilePoint SlotOnRoute(int slot, TilePoint next)
    {
        if (RouteSide == 0 && RouteBack == 0) return SlotTile(slot, next);
        var (fx, fy) = Directions[Facing];
        return SlotTile(slot, new TilePoint(next.X - RouteSide * fy - RouteBack * fx, next.Y + RouteSide * fx - RouteBack * fy));
    }

    private TilePoint SlotTile(int slot, TilePoint anchor)
    {
        int cols = IntMath.Max(1, IntMath.Min(Columns, Members.Count));
        int row = slot / cols, col = slot % cols;
        int offset = col - (cols - 1) / 2;
        if (Mirrored) offset = -offset;
        var (fx, fy) = Directions[Facing];
        int rx = -fy, ry = fx;
        return new TilePoint(anchor.X + offset * rx - row * fx, anchor.Y + offset * ry - row * fy);
    }

    internal void AddToHash(ref StateHasher h)
    {
        h.Add(Id);
        h.Add(Owner);
        h.Add(Unit);
        h.Add(Members.Count);
        foreach (int m in Members) h.Add(m);
        h.Add(Columns);
        h.Add(Facing);
        h.Add(Anchor.X);
        h.Add(Anchor.Y);
        h.Add((byte)Order);
        h.Add(AtOnce);
        h.Add(Target);
        h.Add(StillUntil);
        h.Add(StormReadyAt);
        h.Add(RetreatReadyAt);
        h.Add(March);
        h.Add(OrderedAt);
        h.Add(OrderedFrom.X);
        h.Add(OrderedFrom.Y);
        h.Add(OrderedTo.X);
        h.Add(OrderedTo.Y);
        h.Add(IsNewOrder);
        h.Add(Route.Count);
        foreach (var t in Route)
        {
            h.Add(t.X);
            h.Add(t.Y);
        }
        h.Add(RouteAt);
        h.Add(RouteSide);
        h.Add(RouteBack);
        h.Add(RouteSince);
        h.Add(Mirrored);
        // Utom på ett slagfält är de alltid lika, och då är summan densamma som när bara den ena fanns.
        if (FromTheEast != Mirrored) h.Add(FromTheEast);
    }
}
