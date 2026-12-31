using System.Collections.Generic;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// En hög av en vara på marken. Varje sak är en varuikon, högst fem: två och tre i botten och resten
/// ovanpå, så att en full hög syns på håll. Nodens läge är högens fot. Slagskuggan läggs på ljuskartan som folkets (Shadows), och
/// fläcken som ritas här är bara där högen möter marken.
/// </summary>
public partial class GoodsPile : Node2D
{
    public const int Most = 5;

    private static readonly Dictionary<string, Texture2D?> Textures = new();

    /// <summary>Var sakerna ligger för ett, två, ... fem, i sakens egen bredd. Bottenraden först.</summary>
    private static readonly Vector2[][] Stacks =
    {
        new Vector2[] { new(0, 0) },
        new Vector2[] { new(-0.30f, 0), new(0.32f, 0.03f) },
        new Vector2[] { new(-0.30f, 0), new(0.32f, 0.03f), new(0.02f, -0.42f) },
        new Vector2[] { new(-0.56f, 0), new(0.58f, 0.01f), new(0, 0.05f), new(-0.27f, -0.40f) },
        new Vector2[] { new(-0.56f, 0), new(0.58f, 0.01f), new(0, 0.05f), new(-0.28f, -0.40f), new(0.31f, -0.38f) },
    };

    /// <summary>Maskinerna står på rad i stället, högst tre.</summary>
    private static readonly Vector2[][] Parked =
    {
        new Vector2[] { new(0, 0) },
        new Vector2[] { new(0.34f, -0.16f), new(-0.10f, 0) },
        new Vector2[] { new(0.62f, -0.32f), new(0.26f, -0.16f), new(-0.10f, 0) },
    };

    private static readonly List<GoodsPile> Everyone = new();

    /// <summary>Alla högar som ligger framme just nu.</summary>
    public static List<GoodsPile> OnMap => Everyone;

    private readonly bool _machine;
    private readonly Texture2D? _texture;
    private readonly float _size;
    private int _count;
    private Vector2 _ground;

    /// <summary>Hur långt noden är lyft ur marken av den som lade dit den (Lay). Noll i ett lager som lyfter allt själv.</summary>
    public float Lifted { private get; init; }

    public GoodsPile(string good, Vector2 foot)
    {
        _texture = Texture(good);
        _size = SizeOf(good);
        _machine = good is "vedkatapult" or "traktor" or "angpiska" or "skrinda";
        Position = foot;
    }

    /// <summary>Småsaker är mindre än knippen och säckar, men inte skalenliga: man ska se vad det är.</summary>
    private static float SizeOf(string good) => good switch
    {
        "vedkatapult" or "traktor" or "angpiska" or "skrinda" => 74,
        "ko" or "hast" => 46,
        "cykel" => 40,
        "ho" or "timmer" or "brador" => 32,
        "agg" or "korv" or "syfingerborgar" or "kaffe" or "hallon" or "kart" or "sylt" or "surrogatkaffe" or "svagdricka" or "saft" or "stickad_mossa" => 24,
        _ => 28,
    };

    /// <summary>Läser varornas bilder i förväg, som Klippdocka.Prepare.</summary>
    public static void Prepare(IEnumerable<string> goods)
    {
        foreach (var id in goods) Texture(id);
    }

    private static Texture2D? Texture(string good)
    {
        if (Textures.TryGetValue(good, out var known)) return known;
        // Kons och hästens ikon är bara huvudet. På marken sitter de i sin kont, som när de bärs.
        string path = $"res://art/goods/{(good is "ko" or "hast" ? good + "_bars" : good)}.png";
        return Textures[good] = ResourceLoader.Exists(path) ? Pictures.Get(path) : null;
    }

    public override void _EnterTree()
    {
        _ground = GlobalPosition + new Vector2(0, Lifted);
        Everyone.Add(this);
    }

    public override void _ExitTree() => Everyone.Remove(this);

    /// <summary>Hur bred högen är från mitten, i världspixlar.</summary>
    private float Half => _size * (_machine ? 0.55f : _count >= 4 ? 1.05f : _count >= 2 ? 0.8f : 0.5f);

    /// <summary>Lägger högens slagskugga på ljuskartan. near är det av marken som kan synas.</summary>
    public void AddCast(Stamps to, Rect2 near)
    {
        // Det som inte kräver ett anrop till motorn först: det frågas för varje hög på kartan i varje bildruta
        if (_count == 0 || !near.HasPoint(_ground) || !IsVisibleInTree()) return;
        // Högen bleknar bort med ett bygge som ångras (BuildingView.Collapse), och skuggan ska inte ligga kvar efter den
        if (Modulate.A < 0.6f) return;
        float up = _size * (_machine ? 0.62f : _count >= 3 ? 1.0f : 0.72f);
        to.Add(_ground, Vector2.One, new Color(2 * Half * Scale.X, up * Scale.Y, 3, 0));
    }

    /// <summary>Så många som ligger framme.</summary>
    public int Count => _count;

    public void SetCount(int count)
    {
        count = Mathf.Min(count, _machine ? Parked.Length : Most);
        if (count == _count) return;
        _count = count;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_count == 0 || _texture is null) return;
        var stack = (_machine ? Parked : Stacks)[_count - 1];
        DrawSetTransform(new Vector2(3, -1), 0, new Vector2(1, 0.24f));
        DrawCircle(Vector2.Zero, Half, new Color(0.17f, 0.13f, 0.10f, 0.26f));
        DrawSetTransform(Vector2.Zero);
        // Ikonen är 128 px med sakens underkant på 122.
        foreach (var at in stack)
            DrawTextureRect(_texture, new Rect2(at.X * _size - _size / 2, at.Y * _size - _size * 122 / 128, _size, _size), false);
    }
}
