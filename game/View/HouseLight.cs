using System;
using System.Linq;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Ljuset i ett hus när det skymmer: fönstren som tänds ett och ett, lyktan som hängs ut vid dörren, och skenet från dem på
/// marken framför. Det är fotogen som brinner, så lågan rör sig lite hela tiden, var och en för sig. Alla går inte och lägger sig
/// samtidigt: veken skruvas ner en stund innan det blir mörkt, och i några fönster lyser det hela natten. Ett taget hus är släckt.
/// </summary>
public sealed class HouseLight
{
    private const int Most = 10;

    /// <summary>Så många fönster av hundra lyser hela natten, och så länge är veken nerskruvad innan det släcks: timmar och hur mycket som är kvar.</summary>
    private const int Awake = 24;
    private const float Turned = 0.13f, Low = 0.42f;

    /// <summary>Materialet för husets bild. Eget för varje hus, eftersom olika fönster är tända.</summary>
    public ShaderMaterial Material { get; } = new() { Shader = Pictures.Shader("hus") };

    private static ShaderMaterial? _unlit;

    /// <summary>Samma ljus på det som inte har några fönster: stenfoten, och huset innan någon har flyttat in. Alla delar det.</summary>
    public static ShaderMaterial Unlit => _unlit is not null && GodotObject.IsInstanceValid(_unlit) ? _unlit : _unlit = new ShaderMaterial { Shader = Pictures.Shader("hus") };

    private readonly Rect2[] _windows;
    private readonly float[] _lit;
    private readonly (float Dusk, float Bed)[] _habits;
    private readonly float _lampAt;
    private readonly Vector2 _corner;
    private readonly float _foot;
    private readonly Vector2? _hook;
    private readonly Vector2 _hangs;
    private readonly Vector2[] _panes;
    private readonly float _flame;
    private readonly Sprite2D? _lamp;
    private float _hung;
    private bool _dark = true, _settled;
    private float _hour;

    /// <summary>corner är husets nedre vänstra hörn på marken. Lyktan hängs i holder, som är nodens barn med samma mått.</summary>
    public HouseLight(HouseArt art, HouseStand stand, Node2D holder, Vector2 corner, int seed)
    {
        (_corner, _foot) = (corner, art.Foot);
        var random = new TileRandom(seed, 7, 1958);
        float height = art.Look.Size.Y;
        var windows = new System.Collections.Generic.List<Rect2>();
        var panes = new System.Collections.Generic.List<Vector2>();
        foreach (var (w, bit) in art.Shapes.SelectMany(s => s.Windows.Select(w => (w, s.Bit))).Concat(art.Panes).Take(Most))
        {
            windows.Add(w);
            panes.Add(corner + stand.Seen(bit, w.GetCenter()));
        }
        (_windows, _panes) = (windows.ToArray(), panes.ToArray());
        _lit = new float[_windows.Length];
        _habits = Array.ConvertAll(_windows, _ => (random.Range(0.20f, 0.62f), random.Chance(Awake / 100f) ? 99 : random.Range(22.4f, 25.2f)));
        _lampAt = random.Range(0.28f, 0.60f);
        _flame = random.Range(0, 60);
        Material.SetShaderParameter("antal", _windows.Length);
        Material.SetShaderParameter("laga", _flame);
        var rects = new Vector4[Most];
        for (int i = 0; i < _windows.Length; i++)
        {
            var w = _windows[i];
            rects[i] = new Vector4(w.Position.X, w.Position.Y + height, w.End.X, w.End.Y + height);
        }
        Material.SetShaderParameter("fonster", rects);
        Material.SetShaderParameter("tant", new float[Most]);
        if (HookOf(art) is not { } on) return;
        _hook = on.At;
        var hook = stand.Seen(on.Bit, on.At);
        _hangs = corner + hook + new Vector2(0, 10);
        if (Array.Exists(art.Parts, p => p.Name == "lykta"))
        {
            // Kaffebordets lykta är en del av bilden och lyser där den hänger
            holder.AddChild(new Glow(hook - holder.Position + new Vector2(0, 10), 52, Glow.Flame, 0.6f));
            return;
        }
        _lamp = LifeArt.Node(LifeArt.Get("stallykta"));
        (_lamp.Position, _lamp.Visible, _lamp.Material) = (hook - holder.Position, false, Daylight.Untouched);
        _lamp.AddChild(new Glow(new Vector2(0, 11) / _lamp.Scale, 46 / _lamp.Scale.X, Glow.Flame, 0.55f));
        holder.AddChild(_lamp);
    }

    /// <summary>Var lyktan hänger, från husets hörn: vid dörren på den sida där den inte slår, annars på husets egen krok eller under takfoten i högra hörnet.</summary>
    private static HouseArt.OnBit? HookOf(HouseArt art)
    {
        foreach (var p in art.Parts)
            if (p.Name == "lykta") return new HouseArt.OnBit(p.Pivot, p.Bit);
        foreach (var p in art.Parts)
            if (p.IsDoor) return new HouseArt.OnBit(art.Hook ?? p.Pivot + new Vector2(p.Width + Mathf.Sign(p.Width) * 11, -58), p.Bit);
        if (art.OwnHook is { } own) return own;
        if (art.Shapes.Length == 0) return null;
        var s = art.Shapes[0];
        return new HouseArt.OnBit(new Vector2(s.Right.X - 9, Mathf.Max(s.EaveRight.Y + 12, s.Right.Y - 62)), s.Bit);
    }

    /// <summary>Tänder och släcker. empty: huset är taget och ingen är hemma.</summary>
    public void Advance(float seconds, bool empty)
    {
        // Är det en annan tid än nyss har allt redan hunnit tändas
        if (!_settled || Mathf.Abs(Daylight.Hour - _hour) is > 0.5f and < 23.5f) seconds = 10;
        (_hour, _settled) = (Daylight.Hour, true);
        float dark = empty ? 0 : Daylight.Darkness;
        // Mitt på dagen finns inget att göra
        if (dark <= 0 && _dark) return;
        // Efter midnatt räknas timmarna vidare: klockan ett är 25
        float hour = Daylight.Hour < 12 ? Daylight.Hour + 24 : Daylight.Hour;
        bool changed = false;
        _dark = true;
        for (int i = 0; i < _lit.Length; i++)
        {
            float on = dark <= _habits[i].Dusk || hour >= _habits[i].Bed ? 0 : hour >= _habits[i].Bed - Turned ? Low : 1;
            float now = Mathf.MoveToward(_lit[i], on, seconds * (on == Low ? 0.7f : 1.6f));
            changed |= now != _lit[i];
            _lit[i] = now;
            _dark &= now <= 0;
        }
        if (changed)
        {
            var all = new float[Most];
            Array.Copy(_lit, all, _lit.Length);
            Material.SetShaderParameter("tant", all);
        }
        _hung = Mathf.MoveToward(_hung, dark > _lampAt ? 1 : 0, seconds * 1.4f);
        _dark &= _hung <= 0;
        if (_lamp is null) return;
        _lamp.Visible = _hung > 0;
        _lamp.Modulate = new Color(1, 1, 1, _hung);
        // Den gungar lite i vinden
        _lamp.Rotation = -0.12f * Wind.Push(_corner) + (0.01f + 0.10f * Wind.At(_corner)) * Mathf.Sin(Wind.Time * 2.3f + _corner.X);
    }

    /// <summary>Nästa gång är ljuset som det ska med en gång: huset har inte synts på en stund.</summary>
    public void Settle() => _settled = false;

    // ---- Lågan ----

    /// <summary>
    /// Hur starkt en fotogenlåga brinner just nu, från ungefär 0,75 till 1: den andas långsamt, darrar lite, och då och då drar det i den.
    /// Samma formel som laga_nu i hus.gdshader, så att rutan och skenet på marken följs åt.
    /// </summary>
    private static float Flame(float phase)
    {
        float t = Wind.Time, draught = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 0.43f + phase * 3.1f), 10);
        return 0.955f + 0.03f * Mathf.Sin(t * 1.7f + phase) + (0.012f + 0.075f * draught) * Mathf.Sin(t * 9.1f + 1.5f * Mathf.Sin(t * 2.3f + phase)) - 0.08f * draught;
    }

    /// <summary>Lyktans låga i bilden, och hur långt den har tänts. Lit är 0 när det inte finns någon.</summary>
    public (Vector2 At, float Lit) Lamp => (_hangs, _hook is null ? 0 : _hung);

    /// <summary>Fönstren: mitten av rutan i bilden, och hur tänt det är.</summary>
    public int Panes => _panes.Length;
    public (Vector2 At, float Lit) Pane(int i) => (_panes[i], _lit[i]);

    /// <summary>Skenet på marken, i ljuskartans gröna kanal.</summary>
    public void AddPools(Stamps pools)
    {
        if (_dark) return;
        for (int i = 0; i < _lit.Length; i++)
            if (_lit[i] > 0)
            {
                var w = _windows[i];
                pools.Add(_corner + new Vector2(w.GetCenter().X, -_foot + 34), new Vector2(118, 104), new Color(0.62f * _lit[i] * Flame(_flame + i * 2.4f), 0, 0));
            }
        if (_hung > 0 && _hook is { } hook) pools.Add(_corner + new Vector2(hook.X, Mathf.Max(-_foot, hook.Y) + 14), new Vector2(300, 250), new Color(0.95f * _hung * Flame(_flame - 5), 0, 0));
    }
}
