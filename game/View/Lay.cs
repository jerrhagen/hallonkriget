using Godot;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>
/// Var en punkt på marken hamnar i bild, och det enda stället som vet att marken har höjd. Kartan har en höjd per hörn
/// i rutnätet (GameMap.NaturalHeightAt), och marken ritas lyft uppåt på skärmen efter den (Relief håller talen).
///
/// All annan kod i vyn räknar på marken, där kartan är platt: en person står på (x, y) och går till (x, y), rutans mitt
/// är WorldView.TileCenter och husets hörn CornerOf, och avstånd och rutor räknas som förut. Tre saker korsar gränsen
/// till bilden, och alla går hit:
///
/// - Noderna i världens lager (folk, hus, djur, träd, högar) har sitt Position på marken och lyfts strax innan bilden
///   ritas. Den som lägger en nod i WorldViews lager behöver inte göra något; barnen följer sin förälder. Det som står
///   still och ligger i lagret Fast ställs en gång med Stand.
/// - Den som ritar själv i en nod som täcker hela kartan (effekterna, ringarna under fötterna, markeringarna,
///   stigarbetet, det som ligger på marken) frågar Point för varje punkt den ritar.
/// - Musen, och allt annat som kommer från skärmen, går tillbaka genom Ground.
///
/// Kameran står i bilden: den som ska titta på en plats ställer den på Point(platsen).
/// </summary>
public static class Lay
{
    /// <summary>
    /// En nod som ligger kvar där den är, också i ett lager där allt annat följer marken: den lyfter det den ritar själv.
    /// Husen gör det (HouseStand), för deras bitar står olika högt.
    /// </summary>
    public interface ILiftsItself
    {
    }

    /// <summary>En nod som täcker hela kartan och lyfter varje punkt den ritar med Point.</summary>
    public interface IDrawsWholeMap : ILiftsItself
    {
    }

    /// <summary>Punkten på marken, i världspixlar, som den ritas.</summary>
    public static Vector2 Point(Vector2 ground) => new(ground.X, ground.Y - Height(ground));

    /// <summary>Var något som svävar up världspixlar över en punkt på marken ritas.</summary>
    public static Vector2 Point(Vector2 ground, float up) => new(ground.X, ground.Y - Height(ground) - up);

    /// <summary>Punkten på marken som syns just här. Där en kulle skymmer det som ligger bakom gäller det som ligger närmast.</summary>
    public static Vector2 Ground(Vector2 seen) => Relief.Current is { } r ? r.GroundAt(seen) : seen;

    /// <summary>Hur många världspixlar marken är lyft i en punkt på marken. Noll när ingen karta visas (menyns bild).</summary>
    public static float Height(Vector2 ground) => Relief.Current is { } r ? r.LiftAt(ground) : 0;

    /// <summary>
    /// Hur marken lutar i sidled kring en punkt, över bredden width: lyftets ändring per världspixel åt höger.
    /// Det som är brett och står på marken (en rad säd, en gärdsgård) skjuvas så mycket för att följa den.
    /// </summary>
    public static float Lean(Vector2 ground, float width) =>
        width > 0 ? (Height(ground + new Vector2(width / 2, 0)) - Height(ground - new Vector2(width / 2, 0))) / width : 0;

    /// <summary>
    /// Rektangeln på marken som kan synas i en rektangel i bilden: det som står på en kulle nedanför bildens kant lyfts
    /// in i den.
    /// </summary>
    public static Rect2 Reach(Rect2 seen) => Relief.Current is { } r ? seen.GrowSide(Side.Bottom, r.Highest) : seen;

    /// <summary>
    /// Ställer en nod som står still på marken: lyft efter marken under dess Position, och med lean skjuvad efter
    /// markens lutning i sidled över den bredden. Ska göras om när noden flyttas eller vrids, eller marken ändras.
    /// Noder som rör sig läggs i stället i ett lager som följer marken (Relief.FollowChildrenOf).
    /// </summary>
    public static void Stand(Node2D node, float lean = 0) => Relief.Current?.Place(node, lean);

    /// <summary>
    /// Låter ett barn till en nod som lyfter sig själv (ILiftsItself) följa marken under sitt eget läge, tills det tas bort.
    /// För det som rör sig: djuren på gården och den som arbetar vid huset.
    /// </summary>
    public static void Follow(Node2D child, Vector2 parent) => Relief.Current?.Follow(child, parent);

    /// <summary>Nedre vänstra hörnet av ett hus som är height rutor högt, på marken.</summary>
    public static Vector2 CornerOf(this TilePoint origin, int height) => new(origin.X * WorldView.Tile, (origin.Y + height) * WorldView.Tile);
}
