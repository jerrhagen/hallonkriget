using Godot;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>
/// Var en punkt på marken hamnar i bild. Husen (CornerOf), rutornas mitt (WorldView.TileCenter), den som går på stigen
/// (PathWalk), det som står i terrängen (TerrainArt.Stand) och det som ligger på den (GroundView) går alla hit. I dag är
/// marken platt och punkten är sin egen; blir marken kuperad är det här den lyfts.
/// </summary>
public static class Lay
{
    /// <summary>Punkten på marken, i världspixlar, som den ritas.</summary>
    public static Vector2 Point(Vector2 ground) => ground;

    /// <summary>Nedre vänstra hörnet av ett hus som är height rutor högt.</summary>
    public static Vector2 CornerOf(this TilePoint origin, int height) => Point(new Vector2(origin.X * WorldView.Tile, (origin.Y + height) * WorldView.Tile));
}
