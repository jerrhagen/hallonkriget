using System;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim;

/// <summary>
/// Marken under husen. Ett hus kräver nästan jämn mark: är den ojämn jämnar hantlangarna den innan bygget börjar,
/// i några omgångar som syns, och är någon ruta under huset för brant går det inte att bygga där. Gärdsgårdar,
/// staket och åkerns odlingsrutor följer marken som den är.
///
/// Höjden ändrar aldrig var man kan gå: det avgör terrängen, och en brant (Terrain.Cliff) är en brant hur det än
/// grävs omkring den. Därför kan ett bygge varken stänga in någon eller öppna ett pass.
/// </summary>
public sealed partial class GameState
{
    /// <summary>Marken jämnas i så här många omgångar. Efter varje ligger den närmare husets nivå.</summary>
    public const int GroundStages = 4;

    /// <summary>Så många tick arbete kostar det att flytta ett hörn ett steg.</summary>
    public const int GroundTicksPerStep = 6;

    /// <summary>Längre än så här tar inget markarbete, hur ojämnt det än är.</summary>
    public const int MaxGroundTicks = 30 * TicksPerSecond;

    /// <summary>Så många ringar av hörn runt huset följer med, allt mindre ju längre ut: slänten blir mjuk i stället för en kant.</summary>
    public const int GroundReach = 2;

    /// <summary>
    /// Lutar någon ruta under huset för mycket? Det är marken som den låg innan någon grävde som räknas: slänten runt
    /// ett hus som har jämnats in i en backe är brantare än backen var, men där går det att bygga vidare på avsatsen.
    /// Murar och åkerns odlingsrutor står var som helst.
    /// </summary>
    public bool IsTooSteep(BuildingDef def, TilePoint origin)
    {
        if (def.IsWall) return false;
        for (int y = origin.Y; y < origin.Y + def.Height; y++)
        for (int x = origin.X; x < origin.X + def.Width; x++)
        {
            var p = new TilePoint(x, y);
            if (Map.Inside(p) && Map.NaturalSlopeAt(p) > TerrainRules.MaxBuildSlope) return true;
        }
        return false;
    }

    /// <summary>Hur mycket som skiljer mellan det högsta och det lägsta hörnet under huset.</summary>
    public int Unevenness(BuildingDef def, TilePoint origin)
    {
        int low = int.MaxValue, high = int.MinValue;
        for (int y = origin.Y; y <= origin.Y + def.Height; y++)
        for (int x = origin.X; x <= origin.X + def.Width; x++)
        {
            if (x < 0 || y < 0 || x > MapWidth || y > MapHeight) continue;
            int h = Map.HeightAt(x, y);
            low = IntMath.Min(low, h);
            high = IntMath.Max(high, h);
        }
        return high < low ? 0 : high - low;
    }

    /// <summary>
    /// Bestämmer nivån för ett nytt bygge, hur långt varje hörn ska flyttas och hur mycket arbete det är. Hörnen under
    /// huset ska till husets nivå, och hörnen i ringarna runt om följer det närmaste hörnet under huset, två tredjedelar
    /// och en tredjedel så långt. Hörn som hör till vatten, myr, branter och andra hus rörs inte.
    /// </summary>
    private void PlanGroundWork(Building b)
    {
        if (b.Def.IsWall || Unevenness(b.Def, b.Origin) <= TerrainRules.EvenEnough) return;
        int x0 = b.Origin.X, y0 = b.Origin.Y, x1 = x0 + b.Def.Width, y1 = y0 + b.Def.Height;
        // Står huset intill ett annat tar det grannens nivå, så att gården blir en avsats och inte en trappa.
        int beside = 0, besideCount = 0, all = 0, count = 0;
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
        {
            all += Map.HeightAt(x, y);
            count++;
            if (!IsUnderOtherHouse(x, y, b)) continue;
            beside += Map.HeightAt(x, y);
            besideCount++;
        }
        int level = besideCount > 0 ? (beside + besideCount / 2) / besideCount : (all + count / 2) / count;

        int w = x1 - x0 + 1 + 2 * GroundReach, h = y1 - y0 + 1 + 2 * GroundReach;
        var plan = new int[w * h];
        int earth = 0;
        for (int y = y0 - GroundReach; y <= y1 + GroundReach; y++)
        for (int x = x0 - GroundReach; x <= x1 + GroundReach; x++)
        {
            if (x < 0 || y < 0 || x > MapWidth || y > MapHeight || IsFixedCorner(x, y, b)) continue;
            int nx = IntMath.Clamp(x, x0, x1), ny = IntMath.Clamp(y, y0, y1);
            int ring = IntMath.Max(IntMath.Abs(x - nx), IntMath.Abs(y - ny));
            int under = IsFixedCorner(nx, ny, b) ? 0 : level - Map.HeightAt(nx, ny);
            int move = RoundedShare(under * (GroundReach + 1 - ring), GroundReach + 1);
            plan[(y - y0 + GroundReach) * w + x - x0 + GroundReach] = move;
            if (ring == 0) earth += IntMath.Abs(move);
        }
        if (earth == 0) return;
        int ticks = IntMath.Min(earth * GroundTicksPerStep, MaxGroundTicks);
        b.BeginGroundWork(level, plan, IntMath.Max(1, ticks / GroundStages), GroundStages);
    }

    /// <summary>Ett tick med spaden. När en omgång är klar flyttar sig marken.</summary>
    private void WorkTheGround(Building site)
    {
        if (site.AddGroundWork() is > 0 and var left) LevelGround(site, GroundStages - left, GroundStages - left + 1);
    }

    /// <summary>Jämnar marken färdigt på en gång under ett hus som står färdigt när matchen börjar.</summary>
    private void LevelAtOnce(Building b)
    {
        if (b.GroundWork == 0) return;
        LevelGround(b, 0, GroundStages);
        b.GroundDone();
    }

    /// <summary>
    /// Flyttar marken från omgång from till omgång to av GroundStages: varje hörn går så stor del av sin planerade väg.
    /// Efter den sista ligger hörnen under huset precis på husets nivå, vad som än har hänt med dem under tiden.
    /// </summary>
    private void LevelGround(Building b, int from, int to)
    {
        if (b.GroundPlan is not { } plan) return;
        int x0 = b.Origin.X, y0 = b.Origin.Y, x1 = x0 + b.Def.Width, y1 = y0 + b.Def.Height;
        int w = x1 - x0 + 1 + 2 * GroundReach;
        for (int y = y0 - GroundReach; y <= y1 + GroundReach; y++)
        for (int x = x0 - GroundReach; x <= x1 + GroundReach; x++)
        {
            int move = plan[(y - y0 + GroundReach) * w + x - x0 + GroundReach];
            if (move == 0 || IsFixedCorner(x, y, b)) continue;
            bool under = x >= x0 && x <= x1 && y >= y0 && y <= y1;
            if (under && to == GroundStages) Map.Dig(x, y, b.GroundLevel);
            else Map.Dig(x, y, Map.HeightAt(x, y) + RoundedShare(move * to, GroundStages) - RoundedShare(move * from, GroundStages));
        }
    }

    /// <summary>a delat med b, avrundat till närmaste, och halvor bort från noll.</summary>
    private static int RoundedShare(int a, int b) => a >= 0 ? (a + b / 2) / b : -((-a + b / 2) / b);

    /// <summary>Ett hörn som inte går att flytta: vid vatten, myr eller en brant, eller under ett annat hus.</summary>
    private bool IsFixedCorner(int x, int y, Building b)
    {
        for (int dy = -1; dy <= 0; dy++)
        for (int dx = -1; dx <= 0; dx++)
        {
            var p = new TilePoint(x + dx, y + dy);
            if (!Map.Inside(p)) continue;
            if (Map.TerrainAt(p) is Terrain.Water or Terrain.Bog or Terrain.Cliff) return true;
            if (IsOtherHouse(p, b)) return true;
        }
        return false;
    }

    /// <summary>Ligger hörnet under ett annat hus?</summary>
    private bool IsUnderOtherHouse(int x, int y, Building b)
    {
        for (int dy = -1; dy <= 0; dy++)
        for (int dx = -1; dx <= 0; dx++)
        {
            var p = new TilePoint(x + dx, y + dy);
            if (Map.Inside(p) && IsOtherHouse(p, b)) return true;
        }
        return false;
    }

    private bool IsOtherHouse(TilePoint p, Building b) =>
        Map.OccupantAt(p) is > 0 and var id && id != b.Id + 1 && !_buildings[id - 1].Def.IsWall;
}
