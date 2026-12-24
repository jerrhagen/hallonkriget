using Hallonkriget.Sim;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game;

/// <summary>
/// Scenerna för det som växer (game/View/Undergrowth.cs): folk som går, står och slåss i och bakom det.
///
///     --visa=vaxt_snaret   tio mot tio räfsor mitt i hallonsnåret
///     --visa=vaxt_ga       snåret, säden och ängen i var sitt band: några går igenom, några står kvar
///     --visa=vaxt_saden    en grupp på led tvärs över den mogna säden, och två som slåss i den
///     --visa=vaxt_graset   samma sak i ängens höga gräs
///     --visa=vaxt_ovrigt   skog, mogen potatis, grön säd och myr, med två som går igenom varje band och en som står kvar
/// </summary>
public partial class Stridsprov
{
    private bool GrowthScene(string name)
    {
        switch (name)
        {
            case "vaxt_snaret":
                Ground(Terrain.RaspberryThicket, -6, -4, 6, 4);
                Meet(new() { Squad(0, "rafsbrigaden", 10, At(-3, 0), East, 5) }, new() { Squad(1, "rafsbrigaden", 10, At(3, 0), West, 5) });
                return true;
            case "vaxt_ga":
                Ground(Terrain.RaspberryThicket, -7, -4, 7, -2);
                Ripe(-7, 0, 7, 1);
                Ground(Terrain.Meadow, -7, 3, 7, 4);
                foreach (int y in new[] { -3, 0, 3 })
                {
                    // En går åt var sitt håll, en går uppifrån och ner, och en står kvar.
                    Walk(0, At(-5, y), At(6, y));
                    Walk(1, At(5, y + 1), At(-6, y + 1));
                    Squad(0, "hogaffelgardet", 1, At(0, y), South, 1);
                }
                Walk(1, At(3, -5), At(3, 5));
                return true;
            case "vaxt_saden":
                Ripe(-7, -3, 7, 3);
                InGrowth();
                return true;
            case "vaxt_graset":
                Ground(Terrain.Meadow, -7, -3, 7, 3);
                InGrowth();
                return true;
            case "vaxt_ovrigt":
                Ground(Terrain.Forest, -7, -5, 7, -4);
                Crop(-7, -2, 7, -1, CropStage.Ripe, 1);
                Crop(-7, 1, 7, 2, CropStage.Growing, 0);
                Ground(Terrain.Bog, -7, 4, 7, 5);
                foreach (int y in new[] { -5, -2, 1, 4 })
                {
                    Walk(0, At(-5, y), At(6, y));
                    Walk(1, At(5, y + 1), At(-6, y + 1));
                    Squad(0, "hogaffelgardet", 1, At(0, y), South, 1);
                }
                return true;
            default: return false;
        }
    }

    private void InGrowth()
    {
        var march = Squad(0, "rafsbrigaden", 9, At(-6, -1), East, 3);
        Call(State, "MoveGroup", (byte)0, march.Id, At(5, -1));
        Meet(new() { Squad(0, "hogaffelgardet", 4, At(-1, 2), East, 2) }, new() { Squad(1, "rafsbrigaden", 4, At(3, 2), West, 2) });
    }

    private void Walk(byte owner, TilePoint from, TilePoint to) =>
        Call(State, "MoveGroup", owner, Squad(owner, "rafsbrigaden", 1, from, to.Y != from.Y ? South : to.X > from.X ? East : West, 1).Id, to);

    private void Ripe(int x0, int y0, int x1, int y1) => Crop(x0, y0, x1, y1, CropStage.Ripe, 0);

    /// <summary>kind är 0 för säd och 1 för potatis.</summary>
    private void Crop(int x0, int y0, int x1, int y1, CropStage stage, int kind)
    {
        Ground(Terrain.Field, x0, y0, x1, y1);
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++) State.Map.SetCrop(At(x, y), stage, kind);
    }
}
