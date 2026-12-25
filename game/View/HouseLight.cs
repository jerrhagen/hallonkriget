using System;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Ljuset i ett hus när det skymmer: fönstren som tänds ett och ett, lyktan som hängs ut vid dörren, och skenet från dem på
/// marken framför. Alla går inte och lägger sig samtidigt, och i några fönster lyser det hela natten. Ett taget hus är släckt.
/// </summary>
public sealed class HouseLight
{
    private const int Most = 10;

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
        foreach (var shape in art.Shapes) windows.AddRange(shape.Windows);
        if (windows.Count > Most) windows.RemoveRange(Most, windows.Count - Most);
        _windows = windows.ToArray();
        _lit = new float[_windows.Length];
        _habits = Array.ConvertAll(_windows, _ => (random.Range(0.20f, 0.62f), random.Chance(0.35f) ? 99 : random.Range(22.4f, 25.2f)));
        _lampAt = random.Range(0.28f, 0.60f);
        Material.SetShaderParameter("antal", _windows.Length);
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

    /// <summary>Var lyktan hänger, från husets hörn: vid dörren på den sida där den inte slår, annars under takfoten i högra hörnet.</summary>
    private static HouseArt.OnBit? HookOf(HouseArt art)
    {
        foreach (var p in art.Parts)
            if (p.Name == "lykta") return new HouseArt.OnBit(p.Pivot, p.Bit);
        foreach (var p in art.Parts)
            if (p.IsDoor) return new HouseArt.OnBit(art.Hook ?? p.Pivot + new Vector2(p.Width + Mathf.Sign(p.Width) * 11, -58), p.Bit);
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
            bool on = dark > _habits[i].Dusk && hour < _habits[i].Bed;
            float now = Mathf.MoveToward(_lit[i], on ? 1 : 0, seconds * 1.6f);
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

    /// <summary>Skenet på marken, i ljuskartans gröna kanal.</summary>
    public void AddPools(Stamps pools)
    {
        if (_dark) return;
        for (int i = 0; i < _lit.Length; i++)
            if (_lit[i] > 0)
            {
                var w = _windows[i];
                pools.Add(_corner + new Vector2(w.GetCenter().X, -_foot + 34), new Vector2(118, 104), new Color(0.62f * _lit[i], 0, 0));
            }
        if (_hung > 0 && _hook is { } hook) pools.Add(_corner + new Vector2(hook.X, Mathf.Max(-_foot, hook.Y) + 14), new Vector2(300, 250), new Color(0.95f * _hung, 0, 0));
    }
}
