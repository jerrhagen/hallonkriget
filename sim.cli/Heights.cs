using Hallonkriget.Sim;
using Hallonkriget.Sim.Map;

/// <summary>
/// Kartornas höjder i siffror och som bild, för den som ritar en karta:
///
///   dotnet run --project sim.cli -- hojder                      alla kartor i data/maps och data/campaign/maps
///   dotnet run --project sim.cli -- hojder myrbacken --bild=/tmp/myrbacken.ppm
///
/// Per karta: lägsta och högsta höjd, hur stor del av gläntan som är jämn, måste jämnas eller är för brant att
/// bygga på, hur många rutor som är branter, och om stugorna når varandra. Bilden är en skuggad karta (ljus från
/// nordväst) med terrängen i färg, en ruta är åtta bildpunkter; PPM öppnas av de flesta bildprogram.
/// </summary>
public static class Heights
{
    public static int Run(string[] args, string dataDir)
    {
        string? picture = args.FirstOrDefault(a => a.StartsWith("--bild="))?["--bild=".Length..];
        string which = args.FirstOrDefault(a => !a.StartsWith("--")) ?? "alla";
        var files = Directory.GetFiles(Path.Combine(dataDir, "maps"), "*.json")
            .Concat(Directory.GetFiles(Path.Combine(dataDir, "campaign", "maps"), "*.json"))
            .Where(f => which == "alla" || Path.GetFileNameWithoutExtension(f) == which).OrderBy(f => f).ToList();
        if (files.Count == 0)
        {
            Console.WriteLine($"Ingen karta heter {which}.");
            return 1;
        }
        Console.WriteLine($"{"karta",-18} {"lägst",5} {"högst",5}  {"jämn",5} {"jämnas",6} {"för brant",9} {"branter",7}  stugorna");
        foreach (var file in files)
        {
            var def = MapDef.Parse(File.ReadAllText(file));
            var map = new GameMap(def.Width, def.Height);
            Apply(def, map);
            int low = 255, high = 0, even = 0, level = 0, steep = 0, clearing = 0, cliffs = 0;
            for (int y = 0; y <= def.Height; y++)
            for (int x = 0; x <= def.Width; x++)
                (low, high) = (Math.Min(low, map.HeightAt(x, y)), Math.Max(high, map.HeightAt(x, y)));
            foreach (var p in map.AllTiles())
            {
                if (map.TerrainAt(p) == Terrain.Cliff) cliffs++;
                if (map.TerrainAt(p) != Terrain.Clearing) continue;
                clearing++;
                int slope = map.SlopeAt(p);
                if (slope > TerrainRules.MaxBuildSlope) steep++;
                else if (slope > TerrainRules.EvenEnough) level++;
                else even++;
            }
            var paths = new Pathfinder(map);
            bool reach = true;
            for (int i = 1; i < def.Starts.Length; i++)
                reach &= paths.CanReach(Door(def.Starts[0]), Door(def.Starts[i]), MoveClass.Foot) && paths.CanReach(Door(def.Starts[0]), Door(def.Starts[i]), MoveClass.Vehicle);
            string Share(int n) => clearing == 0 ? "-" : $"{100 * n / clearing} %";
            Console.WriteLine($"{def.Id,-18} {low,5} {high,5}  {Share(even),5} {Share(level),6} {Share(steep),9} {cliffs,7}  {(def.Starts.Length < 2 ? "-" : reach ? "når varandra" : "NÅR INTE VARANDRA")}");
            if (picture is not null && files.Count == 1) Draw(def, map, picture);
        }
        return 0;
    }

    private static TilePoint Door(TilePoint start) => new(start.X + 1, start.Y + 3);

    private static void Apply(MapDef def, GameMap map)
    {
        foreach (var a in def.Areas)
        for (int y = a.Y0; y <= a.Y1; y++)
        for (int x = a.X0; x <= a.X1; x++)
            map.SetTerrain(new TilePoint(x, y), a.Terrain);
        if (def.Heights.Length > 0) map.SetHeights(def.Heights);
    }

    private static void Draw(MapDef def, GameMap map, string path)
    {
        const int px = 8;
        int w = def.Width * px, h = def.Height * px;
        var bytes = new byte[w * h * 3];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            var tile = new TilePoint(x / px, y / px);
            // Höjden mellan hörnen, i 1/64 steg, och lutningen mot ljuset uppifrån vänster.
            int fx = x % px, fy = y % px;
            int a = map.HeightAt(tile.X, tile.Y), b = map.HeightAt(tile.X + 1, tile.Y), c = map.HeightAt(tile.X, tile.Y + 1), d = map.HeightAt(tile.X + 1, tile.Y + 1);
            int dx = ((b - a) * (px - fy) + (d - c) * fy) / px, dy = ((c - a) * (px - fx) + (d - b) * fx) / px;
            int light = Math.Clamp(128 + (dx + dy) * 9, 40, 235);
            var (r, g, bl) = map.TerrainAt(tile) switch
            {
                Terrain.Water => (90, 140, 190), Terrain.Bog => (130, 125, 80), Terrain.Forest => (60, 110, 70), Terrain.Meadow => (170, 190, 90),
                Terrain.Stony => (150, 150, 140), Terrain.Road => (200, 180, 140), Terrain.Cliff => (120, 100, 90), Terrain.RaspberryThicket => (190, 80, 110),
                Terrain.ScrapHeap => (140, 110, 80), Terrain.PlumTree => (130, 90, 150), _ => (130, 175, 95),
            };
            if (def.Starts.Any(s => tile.X >= s.X && tile.X < s.X + 3 && tile.Y >= s.Y && tile.Y < s.Y + 3)) (r, g, bl) = (230, 60, 50);
            int i = (y * w + x) * 3;
            bytes[i] = (byte)Math.Clamp(r * light / 128, 0, 255);
            bytes[i + 1] = (byte)Math.Clamp(g * light / 128, 0, 255);
            bytes[i + 2] = (byte)Math.Clamp(bl * light / 128, 0, 255);
        }
        using var file = File.Create(path);
        file.Write(System.Text.Encoding.ASCII.GetBytes($"P6\n{w} {h}\n255\n"));
        file.Write(bytes);
        Console.WriteLine($"Bilden: {path}");
    }
}
