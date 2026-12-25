using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>
/// Avsatsen kring ett hus som har jämnats in i en backe. På en småländsk gård löses en sluttning med sten: där
/// marken föll undan står en stödmur av kallmurad gråsten, hög på nedsidan och låg där backen tar vid, och där
/// marken reste sig är slänten skuren med spaden och gräset hänger över kanten. Mitt för dörren går en liten trappa.
///
/// Allt räknas ur höjdskillnaden på tomten före jämningen (GameMap.NaturalHeightAt mot husets nivå), så det är
/// samma kod för alla hus och ingen bild per hus. Muren växer fram i takt med att hantlangarna jämnar marken.
/// Slänten är en enda mjuk form med runda hörn (Bank), och muren slutar i en kort stenhög vid hörnen (Corner):
/// raka kanter och kilar längs sidorna såg ut som ett lock över tomten. Där skillnaden är lägre än ett skift sten är det
/// ingen mur utan en rad lösa stenar (Row): ett snitt genom muren syntes bara som en svart remsa med avhuggna ändar.
/// Där tomten gränsar till ett annat hus, till vatten eller till berg ritas ingenting: där finns ingen slänt.
/// En mur bakom huset, där marken faller bort från den som tittar, syns inte heller: den står vänd åt andra hållet.
///
/// Noden ligger i lagret för tomter, under allt som står, med läget i fotavtryckets nedre vänstra hörn som husets
/// egen nod. Relief lyfter den med det hörnet, som ligger på husets nivå, och formerna är räknade därifrån.
/// Bilderna ritas av art/terrain/terrass.py.
/// </summary>
public partial class Terrace : Node2D
{
    private const float T = WorldView.Tile;

    /// <summary>Remsorna är två rutor breda, och muren och slänten lika höga.</summary>
    private const float Strip = 2 * T;

    /// <summary>Gräskantens remsa: så hög är den, och så långt ner i den går kanten som gräset står på.</summary>
    private const float EdgeHeight = 48, EdgeLine = 30;

    /// <summary>
    /// Lägre än så här (drygt två steg) är det ingen mur och ingen slänt: en så liten skillnad tar gräset hand om, och
    /// på håll blev de låga kanterna tunna mörka ramar runt varje tomt. Det som följer tomtens sidor kräver lite mer.
    /// </summary>
    private const float Least = 13, LeastWedge = 19;

    /// <summary>Så högt är ett skift sten i murens bild. Under det ligger stenarna för sig på marken.</summary>
    private const float Course = 27;

    /// <summary>Så många världspixlar tonar släntens kant ut på, så att den inte blir en trappa av bildpunkter.</summary>
    private const float Feather = 2.5f;

    /// <summary>Där slänten slutar utan att gå runt ett hörn rundas krönet av över så här många världspixlar.</summary>
    private const float Rounding = 26;

    /// <summary>Trappans steg är ungefär så här höga, och så här långt in från rutans kanter börjar den.</summary>
    private const float Tread = 15, Inset = 26;

    private static readonly Color Ink = new(0.17f, 0.13f, 0.10f, 0.78f);
    private static readonly Color Shadow = new(0.12f, 0.09f, 0.05f), Root = new(0.25f, 0.18f, 0.12f, 0.8f);
    private static readonly Color Lit = new(1, 1, 1), Shaded = new(0.88f, 0.88f, 0.92f), Top = new(1.12f, 1.10f, 1.04f), Riser = new(0.70f, 0.70f, 0.74f);
    private static Texture2D? _wall, _bank, _edge;

    private readonly Building _building;
    private readonly GameState _state;
    private readonly float _shift;
    private float _share = -1;
    private long _around = -1;

    public Terrace(Building building, GameState state)
    {
        _building = building;
        _state = state;
        _shift = building.Id * 37 % 256;
        TextureRepeat = TextureRepeatEnum.Enabled;
        _wall ??= GD.Load<Texture2D>("res://art/terrain/terrass_mur@2x.png");
        _bank ??= GD.Load<Texture2D>("res://art/terrain/terrass_slant@2x.png");
        _edge ??= GD.Load<Texture2D>("res://art/terrain/terrass_kant@2x.png");
    }

    /// <summary>Behöver huset en avsats? Bara det som har fått marken jämnad.</summary>
    public static bool Wanted(Building building) => !building.Def.IsWall && building.GroundWorkTotal > 0;

    /// <summary>
    /// Kamerans zoom, satt av WorldView. På långt håll är en mur några få bildpunkter hög, och varje avsats kostar ett
    /// tiotal ritanrop: med hela kartan i bild blev det hälften fler ritanrop än utan avsatser. Under HideBelow ritas de inte.
    /// </summary>
    public static float Zoom { get; set; } = 1;

    private const float HideBelow = 0.3f;

    /// <summary>Följer jämningen och grannarna. Ritar om bara när något av dem har ändrats.</summary>
    public void Sync()
    {
        Visible = Zoom >= HideBelow;
        float share = _building.GroundWorkTotal == 0 ? 0 : 1 - _building.GroundWork / (float)_building.GroundWorkTotal;
        long around = Around();
        if (share == _share && around == _around) return;
        (_share, _around) = (share, around);
        QueueRedraw();
    }

    /// <summary>Ett tal som ändras när det som står runt tomten ändras.</summary>
    private long Around()
    {
        var def = _building.Def;
        long sum = 0;
        for (int x = -1; x <= def.Width; x++)
        {
            sum = sum * 31 + Kind(x, -1);
            sum = sum * 31 + Kind(x, def.Height);
        }
        for (int y = 0; y < def.Height; y++)
        {
            sum = sum * 31 + Kind(-1, y);
            sum = sum * 31 + Kind(def.Width, y);
        }
        return sum;
    }

    /// <summary>Vad som finns på rutan (dx, dy) räknat från tomtens övre vänstra: 0 öppen mark, annars något som tar slänten.</summary>
    private int Kind(int dx, int dy)
    {
        var p = new TilePoint(_building.Origin.X + dx, _building.Origin.Y + dy);
        var map = _state.Map;
        if (!map.Inside(p)) return 1;
        if (map.TerrainAt(p) is Terrain.Water or Terrain.Bog or Terrain.Cliff) return 2;
        int id = map.OccupantAt(p);
        return id > 0 && id != _building.Id + 1 && !_state.Buildings[id - 1].Def.IsWall ? 3 + id : 0;
    }

    /// <summary>
    /// Avsatsen ritas i sex lager, vart och ett ett enda nät och ett enda ritanrop: skuggan på gårdsplanen, slänten,
    /// muren, tusch och skuggor ovanpå, gräskanten och småsakerna. Förut var varje liten yta ett eget ritanrop, och
    /// en gård i en backe fördubblade antalet ritanrop i bilden.
    /// </summary>
    private readonly Layer _under = new(), _earth = new(), _stone = new(), _over = new(), _fringe = new(), _small = new();

    /// <summary>Trianglar som väntar på att bli ett nät.</summary>
    private sealed class Layer
    {
        private readonly List<Vector2> _points = new(), _uvs = new();
        private readonly List<Color> _colors = new();
        private readonly List<int> _corners = new();
        private ArrayMesh? _mesh;

        public Texture2D? Texture { get; set; }

        public void Clear()
        {
            _points.Clear();
            _uvs.Clear();
            _colors.Clear();
            _corners.Clear();
        }

        /// <summary>En konvex yta, som en solfjäder från första hörnet. Utan uvs är den bara färg.</summary>
        public void Fan(Vector2[] points, Color[] colors, Vector2[]? uvs = null)
        {
            int first = _points.Count;
            for (int i = 0; i < points.Length; i++)
            {
                _points.Add(points[i]);
                _colors.Add(colors[i]);
                _uvs.Add(uvs is null ? Vector2.Zero : uvs[i]);
            }
            for (int i = 1; i + 1 < points.Length; i++)
            {
                _corners.Add(first);
                _corners.Add(first + i);
                _corners.Add(first + i + 1);
            }
        }

        public void Draw(CanvasItem on)
        {
            if (_corners.Count == 0) return;
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = _points.ToArray();
            arrays[(int)Mesh.ArrayType.Color] = _colors.ToArray();
            arrays[(int)Mesh.ArrayType.TexUV] = _uvs.ToArray();
            arrays[(int)Mesh.ArrayType.Index] = _corners.ToArray();
            // Nätet hålls kvar här: ritanropet pekar på det tills nästa omritning.
            _mesh = new ArrayMesh();
            _mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            on.DrawMesh(_mesh, Texture);
        }
    }

    public override void _Draw()
    {
        if (_share <= 0 || _wall is null || _bank is null || _edge is null) return;
        foreach (var layer in new[] { _under, _earth, _stone, _over, _fringe, _small }) layer.Clear();
        (_earth.Texture, _stone.Texture, _fringe.Texture) = (_bank, _wall, _edge);
        Compose();
        foreach (var layer in new[] { _under, _earth, _stone, _over, _fringe, _small }) layer.Draw(this);
    }

    /// <summary>Lägger avsatsens alla ytor i sina lager.</summary>
    private void Compose()
    {
        var map = _state.Map;
        var def = _building.Def;
        int x0 = _building.Origin.X, y0 = _building.Origin.Y, w = def.Width, h = def.Height, level = _building.GroundLevel;
        float k = Relief.StepPixels * _share;

        // Hur långt under husets nivå marken låg i hörnet (stödmur), och hur långt över (slänt), i världspixlar.
        float Fill(int cx, int cy) => Mathf.Max(0, level - map.NaturalHeightAt(cx, cy)) * k;
        float Cut(int cx, int cy) => Mathf.Max(0, map.NaturalHeightAt(cx, cy) - level) * k;

        // Uppsidan först: slänten bakom tomten och längs sidorna, sedan stödmuren framför, som ligger närmast den som tittar.
        // Varje sammanhängande sträcka av bakkanten där marken reste sig får sin slänt.
        for (int i = 0; i < w;)
        {
            bool Rises(int at) => Kind(at, -1) == 0 && Mathf.Max(Cut(x0 + at, y0), Cut(x0 + at + 1, y0)) >= Least;
            if (!Rises(i)) { i++; continue; }
            int from = i;
            while (i < w && Rises(i)) i++;
            Bank(from, i, w, h, at => Cut(x0 + at, y0), j => Cut(x0, y0 + j), j => Cut(x0 + w, y0 + j));
        }

        int door = w / 2;
        for (int i = 0; i < w; i++)
        {
            if (Kind(i, h) != 0) continue;
            float a = Fill(x0 + i, y0 + h), b = Fill(x0 + i + 1, y0 + h);
            // Reser sig marken framför huset är slänten skuren där, vänd från den som tittar: gräset hänger över kanten.
            if (i != door && Mathf.Min(Cut(x0 + i, y0 + h), Cut(x0 + i + 1, y0 + h)) >= Least)
                Grass(new Vector2(i * T, 6), new Vector2((i + 1) * T, 6));
            if (Mathf.Max(a, b) < Least) continue;
            if (i == door && Mathf.Min(a, b) >= Course)
            {
                // Mitt för dörren: murens kinder på var sida, och trappan emellan.
                float l = i * T, r = (i + 1) * T;
                Face(_wall!, l, l + Inset, 0, a, Mathf.Lerp(a, b, Inset / T), Lit);
                Face(_wall!, r - Inset, r, 0, Mathf.Lerp(a, b, 1 - Inset / T), b, Lit);
                Steps(l + Inset, r - Inset, Mathf.Lerp(a, b, Inset / T), Mathf.Lerp(a, b, 1 - Inset / T));
                Grass(new Vector2(l, a), new Vector2(l + Inset, Mathf.Lerp(a, b, Inset / T)));
                Grass(new Vector2(r - Inset, Mathf.Lerp(a, b, 1 - Inset / T)), new Vector2(r, b));
                continue;
            }
            if (i == door)
            {
                // Är det för lågt för en trappa går stigen rakt igenom, i en lucka mellan stenarna.
                Row(i * T, i * T + Inset, a, Mathf.Lerp(a, b, Inset / T));
                Row((i + 1) * T - Inset, (i + 1) * T, Mathf.Lerp(a, b, 1 - Inset / T), b);
                continue;
            }
            Front(i * T, (i + 1) * T, a, b);
        }
        Corner(0, -1, Fill(x0, y0 + h), Kind(-1, h - 1) == 0);
        Corner(w * T, 1, Fill(x0 + w, y0 + h), Kind(w, h - 1) == 0);
    }

    /// <summary>Framkanten mellan xa och xb, ya och yb hög: mur där den är minst ett skift, och lösa stenar där den är lägre.</summary>
    private void Front(float xa, float xb, float ya, float yb)
    {
        if (Mathf.Max(ya, yb) < Course)
        {
            Row(xa, xb, ya, yb);
            return;
        }
        if (Mathf.Min(ya, yb) < Course)
        {
            float t = (Course - ya) / (yb - ya), x = Mathf.Lerp(xa, xb, t);
            if (ya < yb) { Row(xa, x, ya, Course); (xa, ya) = (x, Course); }
            else { Row(x, xb, Course, yb); (xb, yb) = (x, Course); }
        }
        Face(_wall!, xa, xb, 0, ya, yb, Lit);
        Grass(new Vector2(xa, ya), new Vector2(xb, yb));
        // Och längs murens krön, där gården slutar: annars syns snittet genom muren som ett svart streck.
        Grass(new Vector2(xa, 5), new Vector2(xb, 5));
        End(xa, ya, 1);
        End(xb, yb, -1);
    }

    /// <summary>Ett par stenar över murens ände, så att den inte slutar i ett snitt. Mitt i en mur läggs de inte.</summary>
    private void End(float x, float high, int inward)
    {
        int tile = Mathf.RoundToInt(x / T), door = _building.Def.Width / 2;
        if (Mathf.Abs(x - tile * T) < 1 && tile != door && tile != door + 1) return;
        var r = new TileRandom(_building.Id, (int)x, 5079);
        Stone(new Vector2(x + inward * 5, high * 0.55f + 4), high * 0.6f, ref r);
        Stone(new Vector2(x - inward * 1, high + 3), high * 0.68f, ref r);
    }

    /// <summary>En rad lösa stenar längs en låg kant, mindre ju lägre den är och borta där marken är nästan jämn, med tuvor emellan.</summary>
    private void Row(float xa, float xb, float ya, float yb)
    {
        var r = new TileRandom(_building.Id, (int)xa, 5077);
        for (float x = xa + r.Range(2, 9); x < xb + 4;)
        {
            float high = Mathf.Lerp(ya, yb, Mathf.Clamp((x - xa) / Mathf.Max(1, xb - xa), 0, 1));
            if (high >= 7 && !r.Chance(0.12f)) Stone(new Vector2(x, high * r.Range(0.75f, 0.95f)), high * r.Range(0.85f, 1.1f), ref r);
            if (r.Chance(0.4f)) Put(TerrainArt.Pick("tuva", r.Next()), new Vector2(x + r.Range(6, 14), high + r.Range(0, 4)), r.Range(0.6f, 0.9f));
            x += r.Range(0.95f, 1.35f) * Mathf.Max(13, high * 1.25f);
        }
    }

    /// <summary>En sten ur terrängens ark med foten i punkten, ungefär så hög som sagt.</summary>
    private void Stone(Vector2 foot, float high, ref TileRandom r)
    {
        var stone = TerrainArt.Pick("sten", r.Next());
        Put(stone, foot, Mathf.Clamp(high / (stone.Foot.Y * 0.85f), 0.45f, 1.25f));
    }

    // ---- Slänten ----

    /// <summary>
    /// Den skurna slänten bakom tomten, från hörn from till hörn to längs bakkanten. Den är en enda form: krönet följer
    /// markens höjd med en liten buktighet, hörnen är runda, och där slänten når ett av tomtens hörn löper den ut mjukt
    /// längs sidan tills marken är i nivå med huset. Foten mot gårdsplanen är ojämn, som där en spade har gått.
    /// Under gräskanten ligger skugga, och överkanten bryts av tuvor, en rot och en sten.
    /// </summary>
    private void Bank(int from, int to, int w, int h, Func<int, float> crest, Func<int, float> west, Func<int, float> east)
    {
        float back = -h * T;
        var r = new TileRandom(_building.Id, from, 4711);
        float seed = r.Range(0, 100);
        var outer = new List<Vector2>();
        var inner = new List<Vector2>();
        var onCrest = new List<bool>();

        // Hur högt krönet ligger över bakkanten vid x, med lite buktighet: en spade skär aldrig rakt.
        float Height(float x)
        {
            float t = Mathf.Clamp(x / T, from, to);
            int i = Mathf.Min((int)t, to - 1);
            float height = Mathf.Lerp(crest(i), crest(i + 1), t - i);
            return Mathf.Max(0, height + Wave(x * 0.045f + seed) * Mathf.Min(5, height * 0.2f));
        }
        // Så långt in på gårdsplanen slänten rasar, 2 till 10 världspixlar.
        float Foot(float along) => 2 + 8 * (0.5f + 0.5f * Wave(along * 0.06f + seed * 1.7f));

        // Sidan: börjar slänten i ett av tomtens hörn och är hög nog där, följer den sidan framåt och smalnar av.
        bool Wraps(bool left) => (left ? from == 0 : to == w) && (left ? west : east)(0) >= LeastWedge && Kind(left ? -1 : w, 0) == 0;
        void Side(bool left)
        {
            Func<int, float> at = left ? west : east;
            float x = left ? 0 : w * T, sign = left ? -1 : 1, corner = at(0);
            bool wraps = Wraps(left);
            float width = Mathf.Clamp(corner * 0.5f, 10, 30), reach = 0;
            for (int j = 1; wraps && j <= h; j++)
            {
                if (at(j) <= 0) { reach += T * 0.6f; break; }
                reach += T;
            }
            // En kort flik runt hörnet. Hela vägen längs sidan blev den en smal brun spik.
            reach = Mathf.Min(reach, width * 2.6f);
            var side = new List<(Vector2 Out, Vector2 In)>();
            if (wraps)
            {
                // Från där slänten tar slut längs sidan och bakåt mot hörnet: bredden växer mjukt, utan kil.
                for (int k = 0; k <= 7; k++)
                {
                    // Rund i änden, inte spetsig: bredden växer fort de första stegen.
                    float t = 1 - k / 7f, y = back + reach * t, grown = 1 - Mathf.Pow(t, 2.4f);
                    side.Add((new Vector2(x + sign * width * grown, y), new Vector2(x - sign * Foot(y) * grown, y)));
                }
                // Runt hörnet: en kvarts ellips från sidan upp till krönet.
                for (int k = 1; k <= 5; k++)
                {
                    float angle = k / 5f * Mathf.Pi / 2;
                    side.Add((new Vector2(x + sign * width * Mathf.Cos(angle), back - Height(x) * Mathf.Sin(angle)),
                        new Vector2(x - sign * Foot(back) * (1 - k / 5f), back + Foot(x) * (k / 5f))));
                }
            }
            else
            {
                // Slänten slutar mitt på bakkanten, eller är låg i hörnet: krönet rundas av ner till kanten.
                float end = (left ? from : to) * T;
                for (int k = 0; k <= 4; k++)
                {
                    float t = k / 4f, xx = end + (left ? Rounding * t : -Rounding * t);
                    side.Add((new Vector2(xx, back - Height(xx) * Mathf.Sin(t * Mathf.Pi / 2)), new Vector2(xx, back + Foot(xx) * t)));
                }
            }
            if (!left) side.Reverse();
            foreach (var (o, i) in side)
            {
                outer.Add(o);
                inner.Add(i);
                onCrest.Add(false);
            }
        }

        Side(left: true);
        float first = from * T + (Wraps(left: true) ? 14 : Rounding + 14), last = to * T - (Wraps(left: false) ? 14 : Rounding + 14);
        for (float x = first; x <= last + 0.5f; x += 14)
        {
            outer.Add(new Vector2(x, back - Height(x)));
            inner.Add(new Vector2(x, back + Foot(x)));
            onCrest.Add(true);
        }
        int rightStart = outer.Count;
        Side(left: false);
        if (outer.Count < 3) return;

        // Skuggan på gårdsplanen vid släntens fot, så att gränsen inte är en rak linje i en annan färg.
        var centre = new Vector2(w * T / 2, back + h * T / 2);
        for (int i = 0; i + 1 < inner.Count; i++)
        {
            var a = inner[i] + (centre - inner[i]).Normalized() * 13;
            var b = inner[i + 1] + (centre - inner[i + 1]).Normalized() * 13;
            _under.Fan(new[] { inner[i], inner[i + 1], b, a }, new[] { Shadow with { A = 0.22f }, Shadow with { A = 0.22f }, Shadow with { A = 0 }, Shadow with { A = 0 } });
        }
        // Själva slänten.
        for (int i = 0; i + 1 < outer.Count; i++)
        {
            if (outer[i].DistanceSquaredTo(inner[i]) < 1 && outer[i + 1].DistanceSquaredTo(inner[i + 1]) < 1) continue;
            var tint = i >= rightStart ? Shaded : Lit;
            Paint(_bank!, new[] { outer[i], outer[i + 1], inner[i + 1], inner[i] }, tint);
            Soften(outer[i], outer[i + 1], inner[i], inner[i + 1], tint);
            Soften(inner[i], inner[i + 1], outer[i], outer[i + 1], tint);
        }
        // Skuggan under gräskanten.
        for (int i = 0; i + 1 < outer.Count; i++)
        {
            Vector2 a = outer[i] + (inner[i] - outer[i]) * 0.5f, b = outer[i + 1] + (inner[i + 1] - outer[i + 1]) * 0.5f;
            if (a.DistanceTo(outer[i]) > 16) a = outer[i] + (inner[i] - outer[i]).Normalized() * 16;
            if (b.DistanceTo(outer[i + 1]) > 16) b = outer[i + 1] + (inner[i + 1] - outer[i + 1]).Normalized() * 16;
            _over.Fan(new[] { outer[i], outer[i + 1], b, a }, new[] { Shadow with { A = 0.5f }, Shadow with { A = 0.5f }, Shadow with { A = 0 }, Shadow with { A = 0 } });
        }

        // En rot som hänger ner ur kanten och en sten som spaden gick runt, där slänten är hög nog att rymma dem.
        for (int i = 2; i + 2 < outer.Count; i++)
        {
            float tall = outer[i].DistanceTo(inner[i]);
            if (!onCrest[i] || tall < 30) continue;
            if (r.Chance(0.16f))
            {
                var at = outer[i] + new Vector2(0, 5);
                var root = new[] { at, at + new Vector2(r.Range(-5, 5), tall * 0.22f), at + new Vector2(r.Range(-9, 9), tall * 0.42f), at + new Vector2(r.Range(-12, 12), tall * r.Range(0.5f, 0.7f)) };
                Stroke(root, Root, 1.5f);
                Line(root[1], root[1] + new Vector2(r.Range(-9, 9), r.Range(6, 11)), Root with { A = 0.6f }, 1.0f);
            }
            else if (r.Chance(0.11f))
                Put(TerrainArt.Pick("sten", r.Next() * 0.5f), outer[i] + new Vector2(r.Range(-4, 4), tall * r.Range(0.4f, 0.75f)), r.Range(0.55f, 0.85f));
        }
        // Gräset längs krönet: remsan där krönet är flackt, och tuvor som bryter linjen, tätast runt hörnen.
        for (int i = 0; i + 1 < outer.Count; i++)
        {
            Vector2 a = outer[i], b = outer[i + 1];
            if (onCrest[i] && onCrest[i + 1]) Grass(a, b);
            float tall = outer[i].DistanceTo(inner[i]);
            if (tall < 6) continue;
            if (!onCrest[i] || r.Chance(0.3f))
                Put(TerrainArt.Pick("tuva", r.Next()), a + new Vector2(r.Range(-3, 3), 4), r.Range(0.75f, 1.1f));
            if (onCrest[i] && r.Chance(0.09f))
                Put(TerrainArt.Pick("hogt_gras", r.Next()), a + new Vector2(r.Range(-3, 3), 3), r.Range(0.6f, 0.85f));
        }
    }

    /// <summary>Släntens kant från a till b tonas ut bort från andra sidan (c och d).</summary>
    private void Soften(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tint)
    {
        var points = new[] { a, b, b + (b - d).LimitLength(1) * Feather, a + (a - c).LimitLength(1) * Feather };
        var uvs = Array.ConvertAll(points, p => new Vector2((p.X + _shift) / Strip, p.Y / Strip));
        _earth.Fan(points, new[] { tint, tint, tint with { A = 0 }, tint with { A = 0 } }, uvs);
    }

    /// <summary>En mjuk våg mellan -1 och 1: två sinusar som aldrig går i takt.</summary>
    private static float Wave(float t) => 0.6f * Mathf.Sin(t) + 0.4f * Mathf.Sin(t * 2.3f + 1.3f);

    /// <summary>En bild ur terrängens ark med foten i punkten.</summary>
    private void Put(TerrainSprite sprite, Vector2 foot, float scale)
    {
        var at = new Rect2(foot - sprite.Foot * scale, sprite.Size * scale);
        var from = new Rect2(sprite.Region.Position / sprite.Sheet, sprite.Region.Size / sprite.Sheet);
        if (_small.Texture is null) _small.Texture = sprite.Texture;
        // Tuvorna och stenarna ligger i samma ark. Skulle en bild komma ur ett annat ritas den inte, hellre än fel.
        if (_small.Texture != sprite.Texture) return;
        _small.Fan(new[] { at.Position, new Vector2(at.End.X, at.Position.Y), at.End, new Vector2(at.Position.X, at.End.Y) },
            new[] { Lit, Lit, Lit, Lit },
            new[] { from.Position, new Vector2(from.End.X, from.Position.Y), from.End, new Vector2(from.Position.X, from.End.Y) });
    }

    // ---- Muren ----

    /// <summary>
    /// En yta mellan kanten på höjden y och en linje som ligger ya och yb från den i var sin ände (nedåt över noll,
    /// uppåt under). Bilden läggs efter läget, så att stenarna är lika stora hur hög muren än är.
    /// </summary>
    private void Face(Texture2D texture, float xa, float xb, float y, float ya, float yb, Color tint)
    {
        var points = new[] { new Vector2(xa, y), new Vector2(xb, y), new Vector2(xb, y + yb), new Vector2(xa, y + ya) };
        Paint(texture, points, tint);
        // Tusch längs kanten där ytan möter avsatsen, och tunnare längs den andra.
        Line(points[0], points[1], Ink with { A = 0.42f }, 1.2f);
        Line(points[3], points[2], Ink with { A = 0.38f }, 1.1f);
    }

    private void Paint(Texture2D texture, Vector2[] points, Color tint)
    {
        var uvs = new Vector2[points.Length];
        var colors = new Color[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            uvs[i] = new Vector2((points[i].X + _shift) / Strip, points[i].Y / Strip);
            colors[i] = tint;
        }
        (texture == _wall ? _stone : _earth).Fan(points, colors, uvs);
    }

    /// <summary>Ett tuschstreck som en smal fyrkant, i lagret ovanpå muren och slänten.</summary>
    private void Line(Vector2 a, Vector2 b, Color color, float width)
    {
        var across = b - a;
        if (across.LengthSquared() < 0.01f) return;
        across = new Vector2(-across.Y, across.X).Normalized() * (width * 0.5f);
        _over.Fan(new[] { a + across, b + across, b - across, a - across }, new[] { color, color, color, color });
    }

    private void Stroke(Vector2[] points, Color color, float width)
    {
        for (int i = 0; i + 1 < points.Length; i++) Line(points[i], points[i + 1], color, width);
    }

    /// <summary>
    /// Vid tomtens hörn slutar muren i en kort hög av samma stenar, som trappar ner en bit in längs sidan. Den döljer murens
    /// ände. Förut var högen en form klippt ur murens bild, och den slutade i ett rakt, svart snitt. foot är murens höjd i hörnet.
    /// </summary>
    private void Corner(float x, int outward, float foot, bool open)
    {
        if (foot < Course || !open) return;
        var r = new TileRandom(_building.Id, outward, 5081);
        float back = Mathf.Min(foot * 0.8f, 0.35f * T);
        // Bakifrån och fram, så att den som ligger närmast ligger överst: små längs sidan, två och två framme vid muren.
        int side = -1;
        for (float y = -back; y < foot - 8; y += r.Range(15, 20), side = -side)
        {
            float near = Mathf.Clamp((y + back) / (foot + back), 0, 1);
            Stone(new Vector2(x + outward * (2 + 7 * near + side * r.Range(3, 7)), y + 12), Mathf.Lerp(12, 24, near) * r.Range(0.9f, 1.15f), ref r);
        }
        Stone(new Vector2(x - outward * r.Range(5, 9), foot + 1), r.Range(20, 25), ref r);
        Stone(new Vector2(x + outward * r.Range(12, 17), foot + 3), r.Range(17, 23), ref r);
        Put(TerrainArt.Pick("tuva", r.Next()), new Vector2(x + outward * 16, foot + 5), 0.9f);
        Put(TerrainArt.Pick("tuva", r.Next()), new Vector2(x - outward * 6, foot + 6), 0.8f);
    }

    /// <summary>Gräs längs en linje: remsan skjuvas efter linjen, så att stråna står rakt.</summary>
    private void Grass(Vector2 a, Vector2 b)
    {
        if (b.X - a.X < 2) return;
        var points = new[]
        {
            a + new Vector2(0, -EdgeLine), b + new Vector2(0, -EdgeLine),
            b + new Vector2(0, EdgeHeight - EdgeLine), a + new Vector2(0, EdgeHeight - EdgeLine),
        };
        float ua = (a.X + _shift * 3) / Strip, ub = (b.X + _shift * 3) / Strip;
        var uvs = new[] { new Vector2(ua, 0.02f), new Vector2(ub, 0.02f), new Vector2(ub, 0.98f), new Vector2(ua, 0.98f) };
        _fringe.Fan(points, new[] { Lit, Lit, Lit, Lit }, uvs);
    }

    /// <summary>Trappan genom muren mitt för dörren: stenhällar som steg, ljusa ovanpå och mörka framtill.</summary>
    private void Steps(float xa, float xb, float ha, float hb)
    {
        float height = (ha + hb) / 2;
        int n = Mathf.Clamp(Mathf.RoundToInt(height / Tread), 1, 9);
        float step = height / n;
        for (int s = 0; s < n; s++)
        {
            float top = s * step, wide = s * 1.5f;
            var tread = new[] { new Vector2(xa - wide, top), new Vector2(xb + wide, top), new Vector2(xb + wide, top + step * 0.55f), new Vector2(xa - wide, top + step * 0.55f) };
            var riser = new[] { tread[3], tread[2], new Vector2(xb + wide, top + step), new Vector2(xa - wide, top + step) };
            Paint(_wall!, tread, Top);
            Paint(_wall!, riser, Riser);
            Line(tread[0], tread[1], Ink with { A = 0.55f }, 1.2f);
            Line(riser[0], riser[1], Ink with { A = 0.4f }, 1.0f);
            Line(tread[0], riser[3], Ink with { A = 0.6f }, 1.2f);
            Line(tread[1], riser[2], Ink with { A = 0.6f }, 1.2f);
        }
        Line(new Vector2(xa - (n - 1) * 1.5f, height), new Vector2(xb + (n - 1) * 1.5f, height), Ink with { A = 0.6f }, 1.3f);
    }
}
