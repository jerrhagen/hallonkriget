using System;
using System.Collections.Generic;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Den målade marken. Det mesta mark.gdshader räknar ut beror bara på kartan och på hur nära man är, och blir detsamma i varje
/// bildruta. Här målas det en gång, i skärmens egna punkter, och i bildrutorna efter läses det och får ljuset, skuggorna, byn och
/// vädret lagda på sig. Bilden blir densamma; det som skiljer är vad den kostar.
///
/// Det målade ligger i tre ytor (MALAR i skuggaren, med orden i Words), delade i rutor om 128 punkter som går runt: när kartan flyttas målas
/// bara de rutor som kommer in i bild, och de skrivs där de som gick ut låg. En ruta som inte är målad ritas med den gamla vägen
/// (RUTAD), så det finns aldrig något gammalt eller suddigt att se. Rutor målas om när
///   - de kommer in i bild,
///   - marken i dem har ändrats (MarkField.Changed: stigar, grus, hus, det som trampats upp, och vatten),
///   - zoomen eller fönstret har ändrats: då gäller hela bilden. Medan zoomen rör sig räknas allt som förut.
/// Den tredje ytan behövs bara när det är blött eller disigt, och tar inget minne annars.
///
/// En punkt i ytan är exakt en punkt på skärmen. Därför rastar kartan på hela punkter medan den flyttas, vilket är högst en halv
/// punkt från där kameran står.
///
/// --malad-mark=ja|nej väljer, --malad-mark=logg skriver också vad som målas, och --malad-mark=syna jämför hela bilden med den gamla vägen
/// om och om igen medan matchen går. Går något sönder tar den gamla vägen över, och --malad-mark=fel låtsas att det gör det.
/// </summary>
public sealed partial class PaintedGround : Node
{
    private const int Cell = 128, Layers = 3, Most = 48 * 32, Fine = 8;

    /// <summary>Vad var och en av ytorna har, som orden i mark.gdshader: färgen, maskerna och det som är för regn och dis.</summary>
    private static readonly string[] Words = { "FARG", "MASK", "VADER" };

    /// <summary>Det alla dagar behöver (färgen och maskerna), och det som är för regn och dis.</summary>
    private const byte Always = 3, Wet = 4;

    /// <summary>Så många bildrutor ska zoomen ha stått still innan något målas, och så många sekunder ligger ytan för blött väder kvar.</summary>
    private const int Rests = 2;
    private const float KeepsWet = 30;

    private static readonly string? Wanted = Arguments.Parse().GetValueOrDefault("malad-mark");

    /// <summary>På för plattan och telefonen. På en dator räknas marken som förut tills någon har mätt på ett riktigt grafikkort.</summary>
    public static bool IsOn => !_fails && (Wanted is null ? Tablet.IsOn : Wanted != "nej");

    /// <summary>
    /// Grafikkretsen är densamma i menyn och i varje match. Har det målade blivit fel en gång räknas marken som förut så länge spelet är
    /// igång, och ingen gård efter den gör några ytor. Och det målade visas aldrig förrän det har klarat provet en gång.
    /// </summary>
    private static bool _fails, _passed;

    /// <summary>Låter den gamla vägen rita så länge det är sant, för den som vill jämföra medan spelet går (en mätare på en platta).</summary>
    public static bool Off { get; set; }

    private readonly GroundView _ground;
    private readonly MarkField _field;
    private readonly Relief _relief;
    private readonly int _margin, _width, _height;

    // Den gamla vägen: ytan, dess material, och samma som bara ritar det som inte är målat
    private readonly MeshInstance2D _full;
    private readonly ShaderMaterial _plain, _rest;

    // Den nya: ljuset över det målade, där det är torrt land och där det finns vatten. Som noder är de alltid synliga, annars spelar
    // motorn aldrig in vad de ritar. Vilka som ritas säger Choose till motorn.
    private readonly MeshInstance2D _land = new() { Name = "Malad" }, _water = new() { Name = "Malat_vatten" };
    private readonly ShaderMaterial _onLand, _onWater;

    private readonly SubViewport[] _surfaces = new SubViewport[Layers];
    private readonly ShaderMaterial[] _brushes = new ShaderMaterial[Layers];
    private readonly List<(Rid Clip, Rid Item)>[] _strokes = new List<(Rid, Rid)>[Layers];

    /// <summary>Marken i bitar, för den som bara målar några rutor, och var i bild var och en är.</summary>
    private readonly List<(ArrayMesh Mesh, Rect2 Seen)> _parts = new();

    private Vector2I _grid;
    private (int X, int Y)[] _where = Array.Empty<(int, int)>();
    private byte[] _have = Array.Empty<byte>();
    private readonly List<int> _missing = new();
    private readonly List<Rect2I> _runs = new();
    private readonly int[] _bits = new int[48];

    /// <summary>Skärmpunkter per världspixel. Fönstrets mått avrundas var för sig, så talen kan skilja på en tiotusendel mellan sidled och höjdled.</summary>
    private Vector2 _scale;
    private Vector2 _phase;
    private int _still, _waterSeen = -1;
    private float _dry;
    private bool _wetNow, _nudged, _moved;
    private SubViewport? _eye;

    /// <summary>Alla material som målar marken, för den som ger dem ljuset (Sun.Apply).</summary>
    public IEnumerable<ShaderMaterial> Lit => new[] { _rest, _onLand, _onWater };

    /// <summary>full är ytan som den gamla vägen ritar, och fill ger ett nytt material allt det gamla har.</summary>
    public PaintedGround(GroundView ground, MarkField field, Relief relief, MeshInstance2D full, int margin, Vector2I map, Image heights, Action<ShaderMaterial> fill)
    {
        Name = "Malad_mark";
        _nearest = Comparer<int>.Create((a, b) => FromMiddle(a) is var one && FromMiddle(b) is var other && one != other ? one.CompareTo(other) : a.CompareTo(b));
        _inOrder = Comparer<int>.Create((a, b) => (_where[a].Y, _where[a].X).CompareTo((_where[b].Y, _where[b].X)));
        (_ground, _field, _relief, _full, _margin) = (ground, field, relief, full, margin);
        (_width, _height) = ((map.X + 2 * margin) * Relief.Split, (map.Y + 2 * margin) * Relief.Split);
        _plain = (ShaderMaterial)full.Material;
        ShaderMaterial With(params string[] words)
        {
            var material = GroundPatterns.Material(words);
            fill(material);
            return material;
        }
        (_rest, _onLand, _onWater) = (With("RUTAD"), With("LAGRAD"), With("LAGRAD", "VATTEN"));
        const int around = 3;
        var fine = ImageTexture.CreateFromImage(relief.FineHeightImage(heights, Fine, around));
        foreach (var lit in new[] { _onLand, _onWater })
        {
            lit.SetShaderParameter("hojd_fin", fine);
            lit.SetShaderParameter("fin_plats", new Vector4(around, around, 1f / (map.X + 2 * around), 1f / (map.Y + 2 * around)));
        }
        (_land.Material, _water.Material) = (_onLand, _onWater);
        for (int i = 0; i < Layers; i++)
        {
            _brushes[i] = With("MALAR", Words[i]);
            _strokes[i] = new List<(Rid, Rid)>();
            _surfaces[i] = new SubViewport
            {
                Name = $"Yta_{i}", Size = new Vector2I(2, 2), TransparentBg = true, Disable3D = true, HandleInputLocally = false, GuiDisableInput = true,
                RenderTargetClearMode = SubViewport.ClearMode.Never, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled,
            };
            AddChild(_surfaces[i]);
            foreach (var lit in new[] { _onLand, _onWater }) lit.SetShaderParameter($"malad{i}", _surfaces[i].GetTexture());
        }
        const int size = 12 * Relief.Split;
        for (int y = 0; y < _height; y += size)
        for (int x = 0; x < _width; x += size)
        {
            var part = new Rect2I(x, y, Math.Min(size, _width - x), Math.Min(size, _height - y));
            var tiles = new Rect2((Vector2)part.Position / Relief.Split - Vector2.One * margin, (Vector2)part.Size / Relief.Split);
            _parts.Add((relief.SurfaceOf(margin, part)!, Seen(tiles)));
        }
        field.Changed += Spoil;
    }

    /// <summary>Noderna som ritar det målade. De läggs direkt ovanpå den gamla ytan.</summary>
    public IEnumerable<MeshInstance2D> Nodes => new[] { _land, _water };

    public override void _EnterTree() => RenderingServer.FramePreDraw += Prepare;

    public override void _ExitTree()
    {
        RenderingServer.FramePreDraw -= Prepare;
        _field.Changed -= Spoil;
        EndTrial();
        foreach (var strokes in _strokes)
        {
            foreach (var (clip, item) in strokes)
            {
                RenderingServer.FreeRid(item);
                RenderingServer.FreeRid(clip);
            }
            strokes.Clear();
        }
    }

    // ---- Det som har ändrats ----

    /// <summary>Var en rektangel av rutor på marken syns, i världspixlar i bilden: högst så högt som den är lyft.</summary>
    private Rect2 Seen(Rect2 tiles)
    {
        var (least, most) = _relief.LiftIn(tiles);
        const float tile = WorldView.Tile;
        return new Rect2(tiles.Position.X * tile, tiles.Position.Y * tile - most, tiles.Size.X * tile, tiles.Size.Y * tile + most - least);
    }

    /// <summary>Marken i de här rutorna är ny: det som är målat där gäller inte längre.</summary>
    private void Spoil(Rect2 tiles)
    {
        // Vid kartans kant fortsätter marken utanför den som i den yttersta rutan.
        var map = new Vector2(_width, _height) / Relief.Split - Vector2.One * 2 * _margin;
        var (from, to) = (tiles.Position, tiles.End);
        if (from.X <= 0) from.X = -_margin;
        if (from.Y <= 0) from.Y = -_margin;
        if (to.X >= map.X) to.X = map.X + _margin;
        if (to.Y >= map.Y) to.Y = map.Y + _margin;
        var seen = Seen(new Rect2(from, to - from));
        var points = new Rect2(seen.Position * _scale + _phase, seen.Size * _scale).Grow(2);
        int count = 0;
        for (int i = 0; i < _have.Length; i++)
        {
            if (_have[i] == 0 || !points.Intersects(new Rect2(_where[i].X * Cell, _where[i].Y * Cell, Cell, Cell))) continue;
            _have[i] = 0;
            count++;
        }
        _spoiled++;
        if (Wanted == "logg") GD.Print($"Malad mark: marken ändrad i {tiles}, {count} rutor gäller inte längre");
    }

    /// <summary>Den som har varit i ett annat program får allt målat på nytt: ingen lovar att grafikkretsen har kvar det.</summary>
    public override void _Notification(int what)
    {
        if (what == NotificationApplicationResumed) Array.Clear(_have);
    }

    public override void _Process(double delta)
    {
        if (_fails) return;
        if (_waterSeen != _field.WaterVersion)
        {
            _waterSeen = _field.WaterVersion;
            FindWater();
        }
        bool wet = Daylight.Sky.Wet > 0 || Daylight.Mist > 0;
        _dry = wet ? 0 : _dry + (float)delta;
        _wetNow = wet;
    }

    /// <summary>
    /// Delar ytan: där vatten kan synas eller spegla sig räknas det, och på allt annat land slipper skuggaren veta att det finns. Fältet tas i
    /// hörnen och mitten på varje fyrkant, och grannarna räknas med.
    /// </summary>
    private void FindWater()
    {
        const float little = 0.02f; // skuggaren börjar med stranden vid ungefär 0,2 och med diset vid 0,1
        var wet = new bool[(_width + 1) * (_height + 1)];
        for (int y = 0; y <= _height; y++)
        for (int x = 0; x <= _width; x++)
        for (int half = 0; half < 2; half++)
            wet[y * (_width + 1) + x] |= _field.Sample(new Vector2(x + 0.5f * half, y + 0.5f * half) / Relief.Split - Vector2.One * _margin, Ground.Water) > little;
        bool Near(int x, int y)
        {
            for (int j = Math.Max(0, y - 1); j <= Math.Min(_height, y + 2); j++)
            for (int i = Math.Max(0, x - 1); i <= Math.Min(_width, x + 2); i++)
                if (wet[j * (_width + 1) + i]) return true;
            return false;
        }
        var all = new Rect2I(0, 0, _width, _height);
        _water.Mesh = _relief.SurfaceOf(_margin, all, Near);
        _land.Mesh = _relief.SurfaceOf(_margin, all, (x, y) => !Near(x, y));
    }

    // ---- Varje bildruta ----

    /// <summary>Strax innan bilden ritas, när kameran står där den ska.</summary>
    private void Prepare()
    {
        if (_fails && _grid != Vector2I.Zero) LetGo(); // en annan gård gav upp medan den här fanns
        if (_fails || !IsInsideTree() || !_ground.IsVisibleInTree()) return;
        try
        {
            if (_trial is not null) Judge();
            if (!_fails) Work();
        }
        catch (Exception e)
        {
            GiveUp(e.Message);
        }
    }

    private void GiveUp(string why)
    {
        _fails = true;
        GD.Print($"Den målade marken fungerar inte här ({why}). Marken räknas som förut.");
        LetGo();
    }

    /// <summary>Den gamla vägen ritar, och ytorna lämnar tillbaka sitt minne. Nästa gång de behövs målas allt på nytt.</summary>
    private void LetGo()
    {
        ShowFull();
        if (_grid == Vector2I.Zero) return;
        EndTrial();
        foreach (var surface in _surfaces) surface.Size = new Vector2I(2, 2);
        _grid = Vector2I.Zero;
        (_where, _have) = (Array.Empty<(int, int)>(), Array.Empty<byte>());
    }

    private void Work()
    {
        // Den som ger marken ett annat material (ett prov på en platta) ska få se det, och den gamla vägen går att jämföra med medan spelet går.
        if (Off || _full.Material != _plain)
        {
            LetGo();
            return;
        }
        var window = _ground.GetViewport();
        var toScreen = window.GetFinalTransform();
        var points = window.GetVisibleRect().Size * toScreen.Scale;
        if (Eye() is { } surface)
        {
            // Världen ritas på en egen yta (Kartans upplösning): det är dess punkter som gäller.
            points = surface.Size;
            toScreen = new Transform2D(0, points / window.GetVisibleRect().Size, 0, Vector2.Zero);
        }
        var canvas = _ground.GetCanvasTransform();
        var whole = toScreen * canvas * _ground.GetGlobalTransform();
        var scale = new Vector2(whole.X.X, whole.Y.Y);
        var screen = new Vector2I(Mathf.CeilToInt(points.X - 0.01f), Mathf.CeilToInt(points.Y - 0.01f));
        // En vriden karta finns inte i spelet, men då är en punkt i ytan ingen punkt på skärmen.
        if (Mathf.Abs(whole.X.Y) > 1e-5f || Mathf.Abs(whole.Y.X) > 1e-5f || _moved || _waterSeen != _field.WaterVersion)
        {
            ShowFull();
            return;
        }
        if ((scale - _scale).Abs() is var off && Math.Max(off.X, off.Y) > scale.X * 1e-6f)
        {
            (_scale, _still) = (scale, 0);
            Array.Clear(_have);
        }
        else _still++;
        var grid = new Vector2I(screen.X / Cell + 2, screen.Y / Cell + 2);
        if (_still < Rests || grid.X * grid.Y > Most)
        {
            ShowFull();
            return;
        }
        if (grid != _grid) Resize(grid);
        FitWet();

        // Var skärmens övre vänstra hörn är i det målade. Så länge inget är målat får det ligga precis där kameran står.
        var at = whole.Origin;
        if (Array.TrueForAll(_have, h => h == 0)) _phase = new Vector2(Mathf.PosMod(at.X, 1), Mathf.PosMod(at.Y, 1));
        var corner = -new Vector2I(Mathf.RoundToInt(at.X - _phase.X), Mathf.RoundToInt(at.Y - _phase.Y));
        Nudge(canvas, toScreen.Scale, _phase - (Vector2)corner - at);

        // Rutorna i bild, och vilka av dem som inte är målade
        var (first, last) = (Floor(corner), Floor(corner + screen - Vector2I.One));
        byte need = _wetNow ? (byte)(Always | Wet) : Always;
        _missing.Clear();
        int count = 0;
        for (int y = first.Y; y <= last.Y; y++)
        for (int x = first.X; x <= last.X; x++, count++)
        {
            int i = Slot(x, y);
            if (_where[i] != (x, y)) (_where[i], _have[i]) = ((x, y), 0);
            if ((_have[i] & need) != need) _missing.Add(i);
        }
        // En fjärdedel av bilden åt gången, mitten först, så att ingen bildruta blir mycket tyngre än de var förut. Den gamla vägen ritar resten.
        int now = Math.Min(_missing.Count, Math.Max(12, count / 4));
        if (now < _missing.Count)
        {
            _middle = (first.X + last.X, first.Y + last.Y);
            _missing.Sort(_nearest);
            _missing.Sort(0, now, _inOrder);
        }
        if (now > 0)
        {
            _fresh = _where[_missing[0]];
            _repainted |= _tried == 1 && now < count;
            Paint(now, need);
        }
        Show(count, _missing.Count - now, need, first);
        if (_trial is null && _missing.Count == now && (Looks || _tried == 0 || _tried == 1 && _repainted)) BeginTrial(corner, screen);
    }

    /// <summary>Ytan som världen ritas på i stället för skärmen, om den finns (WorldSurface, med namnet Yta).</summary>
    private SubViewport? Eye()
    {
        var eye = _ground.GetParent()?.GetNodeOrNull<SubViewport>("Yta");
        _moved = eye != _eye;
        if (!_moved) return eye;
        _nudged = false;
        _eye = eye;
        // Det målade ska vara färdigt när ögat ritar, och kartan rättas efter att ögat har ställt sig: då måste den här fråga sist.
        foreach (var surface in _surfaces) RenderingServer.ViewportSetParentViewport(surface.GetViewportRid(), (eye ?? _ground.GetViewport()).GetViewportRid());
        RenderingServer.FramePreDraw -= Prepare;
        RenderingServer.FramePreDraw += Prepare;
        return eye;
    }

    /// <summary>Rutorna i ordning från bildens mitt, och rad för rad som Join vill ha dem.</summary>
    private (int X, int Y) _middle;
    private readonly IComparer<int> _nearest, _inOrder;

    private int FromMiddle(int slot)
    {
        var (dx, dy) = (_where[slot].X * 2 - _middle.X, _where[slot].Y * 2 - _middle.Y);
        return dx * dx + dy * dy;
    }

    private static Vector2I Floor(Vector2I p) => new(Mathf.FloorToInt((float)p.X / Cell), Mathf.FloorToInt((float)p.Y / Cell));

    private int Slot(int x, int y) => Mathf.PosMod(y, _grid.Y) * _grid.X + Mathf.PosMod(x, _grid.X);

    private void Resize(Vector2I grid)
    {
        _grid = grid;
        _where = new (int, int)[grid.X * grid.Y];
        _have = new byte[grid.X * grid.Y];
        for (int i = 0; i < 2; i++) _surfaces[i].Size = grid * Cell;
        if (_surfaces[2].Size.X > 2) _surfaces[2].Size = grid * Cell;
        foreach (var m in new[] { _rest, _onLand, _onWater }) m.SetShaderParameter("rutor", grid);
        if (Wanted == "logg") GD.Print($"Malad mark: {grid.X}×{grid.Y} rutor");
    }

    /// <summary>Ytan för blött väder och dis finns bara när den behövs, och en stund till.</summary>
    private void FitWet()
    {
        bool has = _surfaces[2].Size.X > 2;
        if (_wetNow == has || !_wetNow && _dry < KeepsWet) return;
        _surfaces[2].Size = _wetNow ? _grid * Cell : new Vector2I(2, 2);
        for (int i = 0; i < _have.Length; i++) _have[i] &= Always;
    }

    /// <summary>Rättar kartan i bild med så lite, i skärmens punkter, att den ligger på hela punkter i det målade.</summary>
    private void Nudge(Transform2D canvas, Vector2 scale, Vector2 by)
    {
        bool needed = by.LengthSquared() > 1e-6f;
        if (!needed && !_nudged) return;
        _nudged = needed;
        canvas.Origin += needed ? by / scale : Vector2.Zero;
        RenderingServer.ViewportSetCanvasTransform((_eye ?? _ground.GetViewport()).GetViewportRid(), _ground.GetCanvas(), canvas);
    }

    /// <summary>Målar de första som saknas, i varje lager de saknas i.</summary>
    private void Paint(int now, byte need)
    {
        int painted = 0;
        ulong began = Time.GetTicksUsec();
        for (int layer = 0; layer < Layers; layer++)
        {
            var bit = (byte)(1 << layer);
            if ((need & bit) == 0) continue;
            Join(now, bit);
            if (_runs.Count == 0) continue;
            for (int k = 0; k < _runs.Count; k++) Stroke(layer, k, _runs[k]);
            for (int k = _runs.Count; k < _strokes[layer].Count; k++) RenderingServer.CanvasItemSetVisible(_strokes[layer][k].Clip, false);
            RenderingServer.ViewportSetUpdateMode(_surfaces[layer].GetViewportRid(), RenderingServer.ViewportUpdateMode.Once);
            painted++;
        }
        for (int k = 0; k < now; k++) _have[_missing[k]] |= need;
        if (Wanted == "logg") GD.Print($"Malad mark: målar {now} rutor i {painted} lager, {(Time.GetTicksUsec() - began) / 1000f:F2} ms att säga till om, bildminnet {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / 1048576f:F0} MB");
    }

    /// <summary>
    /// Lägger ihop de första som saknar lagret till rektanglar, som ligger ihop både i ytan och på kartan: först rad för rad, och sedan rader
    /// som är lika breda.
    /// </summary>
    private void Join(int now, byte bit)
    {
        _runs.Clear();
        for (int k = 0; k < now; k++)
        {
            int slot = _missing[k];
            if ((_have[slot] & bit) != 0) continue;
            var at = new Vector2I(slot % _grid.X, slot / _grid.X);
            if (_runs.Count > 0 && _runs[^1] is var left && left.End == at + new Vector2I(0, 1) && Follows(slot - 1, slot, 1, 0)) _runs[^1] = left.GrowSide(Side.Right, 1);
            else _runs.Add(new Rect2I(at, Vector2I.One));
        }
        for (int i = 0; i < _runs.Count; i++)
        for (int j = i + 1; j < _runs.Count; j++)
        {
            var (above, below) = (_runs[i], _runs[j]);
            if (above.Position.X != below.Position.X || above.Size.X != below.Size.X || above.End.Y != below.Position.Y) continue;
            int under = below.Position.Y * _grid.X + below.Position.X;
            if (!Follows(under - _grid.X, under, 0, 1)) continue;
            _runs[i] = above.GrowSide(Side.Bottom, below.Size.Y);
            _runs.RemoveAt(j--);
        }
    }

    private bool Follows(int slot, int next, int dx, int dy) => _where[next] == (_where[slot].X + dx, _where[slot].Y + dy);

    /// <summary>Ett penseldrag: markens bitar som syns i rektangeln, klippta efter den.</summary>
    private void Stroke(int layer, int k, Rect2I run)
    {
        var strokes = _strokes[layer];
        if (k == strokes.Count)
        {
            var (made, inside) = (RenderingServer.CanvasItemCreate(), RenderingServer.CanvasItemCreate());
            RenderingServer.CanvasItemSetParent(made, _surfaces[layer].FindWorld2D().Canvas);
            RenderingServer.CanvasItemSetClip(made, true);
            RenderingServer.CanvasItemSetParent(inside, made);
            RenderingServer.CanvasItemSetMaterial(inside, _brushes[layer].GetRid());
            strokes.Add((made, inside));
        }
        var (clip, item) = strokes[k];
        var area = new Rect2(run.Position * Cell, run.Size * Cell);
        RenderingServer.CanvasItemSetVisible(clip, true);
        RenderingServer.CanvasItemSetCustomRect(clip, true, area);
        var (x, y) = _where[run.Position.Y * _grid.X + run.Position.X];
        var origin = _phase + area.Position - new Vector2(x, y) * Cell;
        RenderingServer.CanvasItemSetTransform(item, new Transform2D(_scale.X, 0, 0, _scale.Y, origin.X, origin.Y));
        RenderingServer.CanvasItemClear(item);
        var seen = new Rect2((area.Position - origin) / _scale, area.Size / _scale);
        foreach (var (mesh, where) in _parts)
            if (where.Intersects(seen)) RenderingServer.CanvasItemAddMesh(item, mesh.GetRid());
    }

    // ---- Vilken väg som ritar ----

    private void ShowFull()
    {
        if (_nudged) Nudge(_ground.GetCanvasTransform(), Vector2.One, Vector2.Zero);
        Choose(full: true, painted: false, (ShaderMaterial)_full.Material);
    }

    /// <summary>Rakt till motorn: en nod som blir synlig här ritas annars först i nästa bildruta.</summary>
    private void Choose(bool full, bool painted, ShaderMaterial material)
    {
        RenderingServer.CanvasItemSetVisible(_full.GetCanvasItem(), full);
        RenderingServer.CanvasItemSetMaterial(_full.GetCanvasItem(), material.GetRid());
        RenderingServer.CanvasItemSetVisible(_land.GetCanvasItem(), painted && _land.Mesh is not null);
        RenderingServer.CanvasItemSetVisible(_water.GetCanvasItem(), painted && _water.Mesh is not null);
    }

    private void Show(int count, int left, byte need, Vector2I first)
    {
        if (left == count)
        {
            ShowFull();
            return;
        }
        // Räknat från den del av kartan där bildens rutor börjar om, så att talen är små och över noll.
        var bildens = _phase - new Vector2(Mathf.FloorToInt((float)first.X / _grid.X) * _grid.X, Mathf.FloorToInt((float)first.Y / _grid.Y) * _grid.Y) * Cell;
        bool split = left > 0;
        if (split)
        {
            Array.Clear(_bits);
            for (int i = 0; i < _have.Length; i++)
                if ((_have[i] & need) == need) _bits[i / 32] |= 1 << i % 32;
        }
        foreach (var m in new[] { _rest, _onLand, _onWater })
        {
            m.SetShaderParameter("skala", _scale);
            m.SetShaderParameter("bildens", bildens);
            m.SetShaderParameter("delad", split);
            if (split) m.SetShaderParameter("malade", _bits);
        }
        if (_passed || Looks) Choose(split, true, _rest);
        else ShowFull();
    }

    // ---- Provet ----

    /// <summary>Så stora är bitarna som provas, i skärmens punkter, och så många: mitten, en i varje fjärdedel, och en i det som målades sist.</summary>
    private const int Patch = 64, Patches = 6;

    private int _tried, _asked, _rested, _looked, _worst, _spoiled;
    private bool _repainted;
    private (int X, int Y) _fresh;
    private Vector2I _size;

    /// <summary>--malad-mark=syna: hela bilden provas om och om igen medan matchen går, och det som skiljer skrivs ut. Går långsamt.</summary>
    private static readonly bool Looks = Wanted == "syna";
    private SubViewport[]? _trial;
    private readonly List<Rid> _trialItems = new();

    /// <summary>
    /// När allt är målat ritas några bitar av bilden på båda sätten och jämförs, och en gång till när något har målats om. En grafikkrets som
    /// inte klarar det målade ger en annan bild, och då räknas marken som förut. Talen står i loggen.
    /// </summary>
    private void BeginTrial(Vector2I corner, Vector2I screen)
    {
        if (Looks && _rested++ < 3) return;
        (_asked, _rested, _size) = (0, 0, Looks ? screen : new Vector2I(Patch * Patches, Patch));
        _trial = new SubViewport[2];
        for (int i = 0; i < 2; i++)
        {
            var view = _trial[i] = new SubViewport { Name = $"Prov_{i}", Size = _size, TransparentBg = true, Disable3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Once };
            AddChild(view);
            if (Looks) Copy(view, i == 1, corner, new Rect2I(Vector2I.Zero, screen));
            else for (int k = 0; k < Patches; k++) Copy(view, i == 1, corner + PlaceOf(k, corner, screen), new Rect2I(k * Patch, 0, Patch, Patch));
        }
    }

    /// <summary>Var i bild den k:e biten ligger.</summary>
    private Vector2I PlaceOf(int k, Vector2I corner, Vector2I screen)
    {
        var room = (screen - new Vector2I(Patch, Patch)).Max(Vector2I.Zero);
        if (k == 0) return room / 2;
        if (k < 5) return new Vector2I(room.X * (k % 2 == 0 ? 3 : 1) / 4, room.Y * (k < 3 ? 1 : 3) / 4);
        return (new Vector2I(_fresh.X, _fresh.Y) * Cell + new Vector2I(Cell - Patch, Cell - Patch) / 2 - corner).Clamp(Vector2I.Zero, room);
    }

    /// <summary>Lägger en bit av marken i en provyta, målad eller som förut. from är bitens hörn i det målade, och area var i provytan den ska ligga.</summary>
    private void Copy(SubViewport view, bool painted, Vector2I from, Rect2I area)
    {
        var clip = RenderingServer.CanvasItemCreate();
        RenderingServer.CanvasItemSetParent(clip, view.FindWorld2D().Canvas);
        RenderingServer.CanvasItemSetClip(clip, true);
        RenderingServer.CanvasItemSetCustomRect(clip, true, area);
        foreach (var node in painted ? new[] { _land, _water } : new[] { _full })
        {
            if (node.Mesh is null) continue;
            var item = RenderingServer.CanvasItemCreate();
            RenderingServer.CanvasItemSetParent(item, clip);
            RenderingServer.CanvasItemSetMaterial(item, (painted ? node.Material : _plain).GetRid());
            var origin = _phase - from + area.Position;
            RenderingServer.CanvasItemSetTransform(item, new Transform2D(_scale.X, 0, 0, _scale.Y, origin.X, origin.Y));
            RenderingServer.CanvasItemAddMesh(item, node.Mesh.GetRid());
            _trialItems.Add(item);
        }
        _trialItems.Add(clip);
    }

    private void Judge()
    {
        if (_asked++ < 1) return;
        using var one = _trial![0].GetTexture().GetImage();
        using var other = _trial[1].GetTexture().GetImage();
        EndTrial();
        _tried++;
        if (one is null || other is null || one.IsEmpty() || other.IsEmpty())
        {
            _passed = true; // utan fönster finns ingen bild att jämföra
            return;
        }
        byte[] a = one.GetData(), b = other.GetData();
        int most = 0, where = 0, clearly = 0;
        long all = 0;
        var sums = new long[Patches];
        for (int i = 0; i < a.Length; i++)
        {
            int d = Math.Abs(a[i] - b[i]);
            if (d > most) (most, where) = (d, i / 4);
            if (d > 12) clearly++;
            all += d;
            if (!Looks) sums[i / 4 % _size.X / Patch] += d;
        }
        double mean = (double)all / a.Length;
        if (Looks)
        {
            _looked++;
            _worst = Math.Max(_worst, most);
            if (clearly > 0 || _looked % 20 == 0)
                GD.Print($"Synad {_looked} gånger: nu {mean:F2} i snitt och {most} som mest vid {where % _size.X},{where / _size.X}, {clearly} tal skiljer mer än 12. Störst hittills {_worst}, och marken har ändrats {_spoiled} gånger");
            return;
        }
        // Var bit för sig: en som är helt fel ska inte försvinna bland fem som är rätt.
        double worst = 0;
        foreach (long sum in sums) worst = Math.Max(worst, sum / (4.0 * Patch * Patch));
        GD.Print($"Den målade marken provad{(_tried > 1 ? " igen efter en ommålning" : "")}: skiljer {mean:F2} av 255 i snitt på {Patches} ställen, {worst:F2} på det sämsta och {most} som mest, {_grid.X}×{_grid.Y} rutor i en bild.");
        if (worst > 3 || Wanted == "fel") GiveUp("bilden blev en annan");
        else _passed = true;
    }

    private void EndTrial()
    {
        // Det som ligger i ett annat har lagts till före det.
        foreach (var item in _trialItems) RenderingServer.FreeRid(item);
        _trialItems.Clear();
        if (_trial is not null) foreach (var view in _trial) view.QueueFree();
        _trial = null;
    }
}
