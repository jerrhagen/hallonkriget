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
/// Där tomten gränsar till ett annat hus, till vatten eller till berg ritas ingenting: där finns ingen slänt.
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

    /// <summary>Så bred syns muren och slänten där de följer tomtens sida inåt.</summary>
    private const float Side = 20;

    /// <summary>Lägre än så här är det ingen mur, bara en gräskant som redan finns.</summary>
    private const float Least = 5;

    /// <summary>Så mycket syns av krönet på en mur som står vänd från den som tittar.</summary>
    private const float Crown = 9;

    /// <summary>Trappans steg är ungefär så här höga, och så här långt in från rutans kanter börjar den.</summary>
    private const float Tread = 15, Inset = 26;

    private static readonly Color Ink = new(0.17f, 0.13f, 0.10f, 0.78f);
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

    /// <summary>Följer jämningen och grannarna. Ritar om bara när något av dem har ändrats.</summary>
    public void Sync()
    {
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

    public override void _Draw()
    {
        if (_share <= 0 || _wall is null || _bank is null || _edge is null) return;
        var map = _state.Map;
        var def = _building.Def;
        int x0 = _building.Origin.X, y0 = _building.Origin.Y, w = def.Width, h = def.Height, level = _building.GroundLevel;
        float k = Relief.StepPixels * _share;

        // Hur långt under husets nivå marken låg i hörnet (stödmur), och hur långt över (slänt), i världspixlar.
        float Fill(int cx, int cy) => Mathf.Max(0, level - map.NaturalHeightAt(cx, cy)) * k;
        float Cut(int cx, int cy) => Mathf.Max(0, map.NaturalHeightAt(cx, cy) - level) * k;

        // Uppsidan först: slänten bakom tomten och längs sidorna, sedan stödmuren framför, som ligger närmast den som tittar.
        float back = -h * T;
        for (int i = 0; i < w; i++)
        {
            if (Kind(i, -1) != 0) continue;
            float a = Cut(x0 + i, y0), b = Cut(x0 + i + 1, y0);
            // Faller marken undan bakom huset står stödmuren där, vänd från den som tittar: bara krönet syns.
            float fa = Fill(x0 + i, y0), fb = Fill(x0 + i + 1, y0);
            if (Mathf.Min(fa, fb) >= Least) Face(_wall!, i * T, (i + 1) * T, back, -Crown, -Crown, Top);
            if (Mathf.Max(a, b) < Least) continue;
            Face(_bank!, i * T, (i + 1) * T, back, -a, -b, Lit);
            Grass(new Vector2(i * T, back - a), new Vector2((i + 1) * T, back - b));
        }
        Wedge(_bank!, 0, -1, j => Cut(x0, y0 + j), h, Lit, down: false);
        Wedge(_bank!, w * T, 1, j => Cut(x0 + w, y0 + j), h, Shaded, down: false);

        Wedge(_wall!, 0, -1, j => Fill(x0, y0 + j), h, Lit, down: true);
        Wedge(_wall!, w * T, 1, j => Fill(x0 + w, y0 + j), h, Shaded, down: true);
        int door = w / 2;
        for (int i = 0; i < w; i++)
        {
            if (Kind(i, h) != 0) continue;
            float a = Fill(x0 + i, y0 + h), b = Fill(x0 + i + 1, y0 + h);
            // Reser sig marken framför huset är slänten skuren där, vänd från den som tittar: gräset hänger över kanten.
            if (i != door && Mathf.Min(Cut(x0 + i, y0 + h), Cut(x0 + i + 1, y0 + h)) >= Least)
                Grass(new Vector2(i * T, 6), new Vector2((i + 1) * T, 6));
            if (Mathf.Max(a, b) < Least) continue;
            if (i == door && Mathf.Min(a, b) >= Least)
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
            Face(_wall!, i * T, (i + 1) * T, 0, a, b, Lit);
            Grass(new Vector2(i * T, a), new Vector2((i + 1) * T, b));
        }
    }

    /// <summary>
    /// En yta mellan kanten på höjden y och en linje som ligger ya och yb från den i var sin ände (nedåt över noll,
    /// uppåt under). Bilden läggs efter läget, så att stenarna är lika stora hur hög muren än är.
    /// </summary>
    private void Face(Texture2D texture, float xa, float xb, float y, float ya, float yb, Color tint)
    {
        var points = new[] { new Vector2(xa, y), new Vector2(xb, y), new Vector2(xb, y + yb), new Vector2(xa, y + ya) };
        Paint(texture, points, tint);
        // Tusch längs kanten där ytan möter avsatsen, och tunnare längs den andra.
        DrawLine(points[0], points[1], Ink with { A = 0.55f }, 1.3f, true);
        DrawLine(points[3], points[2], Ink with { A = 0.45f }, 1.1f, true);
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
        DrawPolygon(points, colors, uvs, texture);
    }

    /// <summary>
    /// Muren eller slänten där den följer tomtens sida: en kil strax utanför kanten, bredast i det hörn där den är
    /// högst och smalare ju närmare backen tar vid. heightAt ger höjden i hörn j, räknat uppifrån.
    /// </summary>
    private void Wedge(Texture2D texture, float x, int outward, Func<int, float> heightAt, int tiles, Color tint, bool down)
    {
        // Stödmuren är högst där framme och slänten där bak. Kilen går från det hörnet tills höjden är slut.
        int from = down ? tiles : 0, step = down ? -1 : 1;
        float first = heightAt(from);
        if (first < Least) return;
        if (Kind(outward < 0 ? -1 : _building.Def.Width, down ? tiles - 1 : 0) != 0) return;
        float reach = 0;
        for (int j = from + step; j >= 0 && j <= tiles; j += step)
        {
            if (heightAt(j) <= 0) { reach += T * 0.6f; break; }
            reach += T;
        }
        float corner = down ? 0 : -tiles * T;                 // hörnets y
        float far = corner + (down ? -reach : reach);         // där kilen tar slut längs sidan
        float edge = corner + (down ? first : -first);        // murens fot eller släntens krön i hörnet
        var points = new[] { new Vector2(x, far), new Vector2(x, edge), new Vector2(x + outward * Side, edge) };
        Paint(texture, points, tint);
        DrawLine(points[0], points[2], Ink with { A = 0.5f }, 1.2f, true);
        DrawLine(new Vector2(x, far), new Vector2(x, corner), Ink with { A = 0.35f }, 1.1f, true);
        Grass(new Vector2(Mathf.Min(points[1].X, points[2].X), edge), new Vector2(Mathf.Max(points[1].X, points[2].X), edge));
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
        DrawPolygon(points, new[] { Lit, Lit, Lit, Lit }, uvs, _edge);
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
            DrawLine(tread[0], tread[1], Ink with { A = 0.55f }, 1.2f, true);
            DrawLine(riser[0], riser[1], Ink with { A = 0.4f }, 1.0f, true);
            DrawLine(tread[0], riser[3], Ink with { A = 0.6f }, 1.2f, true);
            DrawLine(tread[1], riser[2], Ink with { A = 0.6f }, 1.2f, true);
        }
        DrawLine(new Vector2(xa - (n - 1) * 1.5f, height), new Vector2(xb + (n - 1) * 1.5f, height), Ink with { A = 0.6f }, 1.3f, true);
    }
}
