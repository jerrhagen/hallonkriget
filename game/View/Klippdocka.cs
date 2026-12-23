using System.Collections.Generic;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Klippdockan: ritar vilken figur som helst ur riggarna (folk, djur, maskiner) i 12 bilder per sekund.
/// Nodens position är fötterna. Allt ritas i ett enda _Draw ur en atlas, så att hundratals figurer
/// går att rita på en gång.
///
///     var d = new Klippdocka("t_skogshuggare");
///     d.Walk();            // går, med det sätt figuren håller sitt verktyg
///     d.Rest();            // står still
///     d.Work();            // arbetar enligt sitt yrke
///     d.Play("ge_upp");    // en rörelse vid namn
///     d.Strike();          // ett slag, sedan tillbaka till det den gjorde
///     d.Advance(tid, sträcka);   // varje bildruta
///
/// Gångarter räknas på sträckan, så att foten som är nere står still mot marken, och byts efter farten: gå,
/// lunka och springa. De är det enda som ritas oftare än tolv gånger i sekunden: en fot som stod still i
/// bilden medan kroppen rörde sig skulle glida. Rörelser som bara finns i sidovy
/// (arbete och strid) visas alltid från sidan.
/// </summary>
public partial class Klippdocka : Node2D
{
    /// <summary>Tecknad film: posen byts högst så här många gånger per sekund speltid.</summary>
    public const float Fps = 12;

    /// <summary>Så många varv i sekunden går benen högst innan figuren lägger i en längre gångart.</summary>
    private const float Brisk = 2.5f;

    /// <summary>Fler varv än så ser man inte. Den som springer ännu fortare får glida lite (hönsen).</summary>
    private const float Fastest = 4.6f;

    /// <summary>Under den här inzoomningen får figurerna en mörk ytterkontur, så att de syns mot grus och gräs.</summary>
    private const float EdgeBelow = 0.85f;

    private static readonly string[] Gaits = { "ga_", "lunka_", "spring_" };

    private static readonly Color FarTone = new(0.8f, 0.79f, 0.8f);
    private static readonly Dictionary<string, Texture2D?> GoodTextures = new();

    private DollFigure _figure = null!;
    private DollMotion _motion = null!;
    private DollMotion? _once;
    private DollView _view = DollView.Side;
    private bool _mirrored;
    private float _clock, _phase;
    private int _onceFrame;
    private int _drawnFrame = -1;
    private DollMotion? _drawnMotion;
    private string? _good;
    private int _goodCount = 1;
    private Texture2D? _goodTexture;
    private DollPart? _goodPart;
    private Color? _flag;
    private bool _medal, _emptyHanded, _crewless;
    private float _slump, _grip = 1;
    private int _gait;
    private Color _team = Colors.White;
    private bool _drawnEdge, _edgePass;

    public Klippdocka(string figure)
    {
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        SetFigure(figure);
    }

    public DollFigure Figure => _figure;

    /// <summary>Kartans inzoomning i skärmens punkter. Sätts av WorldView varje bildruta.</summary>
    public static float WorldZoom { get; set; } = 1;

    /// <summary>Står utanför kartan, som en ikon: ingen ytterkontur hur långt ut kartan än är zoomad.</summary>
    public bool Plain { get; init; }

    private bool Edged => !Plain && WorldZoom < EdgeBelow;

    /// <summary>Rörelsen som visas just nu.</summary>
    public string Motion => (_once ?? _motion).Name;
    public bool Striking => _once is not null;
    public bool Mirrored => _mirrored;
    public DollView View => _view;

    /// <summary>Ett slag eller skott har nått fram (rörelsens "slag"). Här kan vyn släppa iväg en pil eller ett ljud.</summary>
    [Signal] public delegate void HitEventHandler();

    /// <summary>Samma bildruta i en rörelse som går runt: yxan tar i stammen, lien går genom gräset.</summary>
    public event System.Action? Worked;

    public void SetFigure(string figure)
    {
        if (_figure is not null && _figure.Name == figure) return;
        _figure = DollLibrary.Get(figure);
        _once = null;
        _motion = _figure.Skeleton.Motions[RestName()];
        _drawnFrame = -1;
        QueueRedraw();
    }

    /// <summary>Var i varvet figuren börjar, så att en rad figurer inte går i takt.</summary>
    public void SetPhase(float phase) => _phase = phase - Mathf.Floor(phase);

    /// <summary>Vänder figuren efter en riktning. Snett räknas som åt sidan.</summary>
    public void Face(Vector2 direction)
    {
        if (direction.LengthSquared() < 0.0001f) return;
        bool vertical = Mathf.Abs(direction.Y) > Mathf.Abs(direction.X) * 1.2f;
        var view = !vertical ? DollView.Side : direction.Y > 0 ? DollView.Front : DollView.Back;
        bool mirrored = Mathf.Abs(direction.X) > 0.01f ? direction.X < 0 : _mirrored;
        if (view == _view && mirrored == _mirrored) return;
        _view = view;
        _mirrored = mirrored;
        QueueRedraw();
    }

    public void Walk() => Play(WalkName());

    /// <summary>
    /// Går, lunkar eller springer efter farten, i figurens egna pixlar per sekund. En liten marginal innan
    /// hen saktar ner, så att gångarten inte växlar fram och tillbaka.
    /// </summary>
    public void Walk(float speed)
    {
        while (_gait > 0 && Turns(_gait - 1) < Brisk * 0.85f) _gait--;
        while (_gait < Gaits.Length - 1 && Turns(_gait) > Brisk) _gait++;
        Walk();

        float Turns(int gait) => _figure.Skeleton.Motions.TryGetValue(Gaits[gait] + Holding(), out var m) && m.Length > 0 ? speed / m.Length : 0;
    }

    /// <summary>Säger hur fort figuren går, i egna pixlar per sekund, så att benen inte snurrar fortare än man ser.</summary>
    public void KeepPace(float speed) => _grip = _motion.Length > 0 && speed > 0 ? Mathf.Min(1, Fastest * _motion.Length / speed) : 1;

    /// <summary>Syns figuren på skärmen? Den som inte gör det räknas fram men ritas inte om.</summary>
    public bool OnScreen { get; set; } = true;
    public void Rest() => Play(RestName());
    public void Work() => Play(_figure.Skeleton.Motions.ContainsKey(_figure.Work) ? _figure.Work : RestName());

    /// <summary>Byter rörelse. Samma rörelse igen gör ingenting, så det går att anropa varje bildruta. Kan figuren den inte står den still.</summary>
    public void Play(string motion)
    {
        if (_motion.Name == motion) return;
        if (!_figure.Skeleton.Motions.TryGetValue(motion, out var m)) m = _figure.Skeleton.Motions[RestName()];
        if (m == _motion) return;
        // Mellan två gångarter behålls steget
        if (m.Length <= 0 || _motion.Length <= 0) _phase = m.Length > 0 ? _phase : 0;
        _motion = m;
    }

    /// <summary>Har figurens skelett den rörelsen?</summary>
    public bool Can(string motion) => _figure.Skeleton.Motions.ContainsKey(motion);

    /// <summary>Spelar en rörelse en gång och går sedan tillbaka till den förra.</summary>
    public void PlayOnce(string motion)
    {
        if (!_figure.Skeleton.Motions.TryGetValue(motion, out var m)) return;
        _once = m;
        _onceFrame = 0;
        QueueRedraw();
    }

    public void Strike() => PlayOnce(_figure.Strike);

    /// <summary>
    /// Varan figuren bär, eller null, och hur många: drängen orkar två och har den andra ovanpå. Bilden är art/goods/&lt;id&gt;_bars.png eller &lt;id&gt;.png; saknas den blir det en säck.
    /// </summary>
    public void SetGood(string? id, int count = 1)
    {
        if (_good == id && _goodCount == count) return;
        _good = id;
        _goodCount = count;
        _goodTexture = id is null ? null : GoodTexture(id);
        _goodPart = id is null || _goodTexture is not null ? null : DollLibrary.Part($"vara_{id}") ?? DollLibrary.Part("sack");
        QueueRedraw();
    }

    /// <summary>Gruppledarens vimpel i spelarens färg, eller null.</summary>
    public void SetFlag(Color? color)
    {
        if (_flag == color) return;
        _flag = color;
        QueueRedraw();
    }

    public void SetMedal(bool medal)
    {
        if (_medal == medal) return;
        _medal = medal;
        QueueRedraw();
    }

    /// <summary>Hur mycket huvudet hänger, i grader. Den som slokar har också det ledsna ansiktet.</summary>
    public float Slump
    {
        get => _slump;
        set => Change(ref _slump, value);
    }

    /// <summary>Bär pannkakor och har det ansiktet.</summary>
    public bool Happy
    {
        get => _happy;
        set => Change(ref _happy, value);
    }
    private bool _happy;

    /// <summary>Har inget kvar att skjuta: skeden på katapulten är tom.</summary>
    public bool EmptyHanded
    {
        get => _emptyHanded;
        set => Change(ref _emptyHanded, value);
    }

    /// <summary>Utan ryttare, förare och besättning.</summary>
    public bool Crewless
    {
        get => _crewless;
        set => Change(ref _crewless, value);
    }

    /// <summary>Spelarens färg, på halsduken som stridsgässen har.</summary>
    public Color Team
    {
        get => _team;
        set => Change(ref _team, value);
    }

    private void Change<T>(ref T field, T value)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        QueueRedraw();
    }

    /// <summary>Speltid i sekunder och sträckan figuren har flyttat sig sedan sist, i världspixlar.</summary>
    public void Advance(float seconds, float distance)
    {
        _clock += seconds * Fps;
        if (_motion.Length > 0)
        {
            _phase += distance * _grip / _motion.Length;
            _phase -= Mathf.Floor(_phase);
            RedrawIfNew();
        }
        if (_clock < 1) return;
        int steps = Mathf.Min((int)_clock, 4);
        _clock -= (int)_clock;

        if (_motion.Length <= 0)
        {
            float from = _phase * _motion.Frames, to = from + steps * _motion.Fps / Fps;
            if (_once is null && _motion.Hit >= 0 && ((from < _motion.Hit && to >= _motion.Hit) || to >= _motion.Frames + _motion.Hit)) Worked?.Invoke();
            _phase = to / _motion.Frames;
        }
        _phase -= Mathf.Floor(_phase);

        if (_once is not null)
        {
            int before = _onceFrame;
            _onceFrame += steps;
            if (_once.Hit > before && _once.Hit <= _onceFrame) EmitSignal(SignalName.Hit);
            if (_onceFrame >= _once.Frames) _once = null;
        }
        RedrawIfNew();
    }

    private void RedrawIfNew()
    {
        if (OnScreen && (_drawnEdge != Edged || _drawnMotion != (_once ?? _motion) || _drawnFrame != Frame())) QueueRedraw();
    }

    private int Frame() => _once is not null ? Mathf.Min(_onceFrame, _once.Frames - 1) : (int)(_phase * _motion.Frames) % _motion.Frames;

    private string WalkName()
    {
        var motions = _figure.Skeleton.Motions;
        string hold = Holding();
        if (hold != "bar" && _figure.Gait != "") return _figure.Gait;
        return motions.ContainsKey(Gaits[_gait] + hold) ? Gaits[_gait] + hold : motions.ContainsKey("ga_" + hold) ? "ga_" + hold : "ga";
    }

    /// <summary>Hur händerna är upptagna medan figuren går: av bördan, annars av verktyget.</summary>
    private string Holding() => _good is not null && _figure.Skeleton.Motions.ContainsKey("ga_bar") ? "bar" : _figure.Hold;

    private string RestName()
    {
        var motions = _figure.Skeleton.Motions;
        if (_good is not null && motions.ContainsKey("vila_bar")) return "vila_bar";
        return motions.ContainsKey("vila_" + _figure.Hold) ? "vila_" + _figure.Hold : "vila";
    }

    /// <summary>Läser varornas bilder i förväg. Annars läses var och en mitt i en bildruta, första gången någon bär den.</summary>
    public static void Prepare(IEnumerable<string> goods)
    {
        foreach (var id in goods) GoodTexture(id);
    }

    private static Texture2D? GoodTexture(string id)
    {
        if (GoodTextures.TryGetValue(id, out var cached)) return cached;
        Texture2D? texture = null;
        foreach (var name in new[] { $"{id}_bars", id })
        {
            var path = $"res://art/goods/{name}.png";
            if (!ResourceLoader.Exists(path)) continue;
            texture = GD.Load<Texture2D>(path);
            break;
        }
        return GoodTextures[id] = texture;
    }

    public override void _Draw()
    {
        var motion = _once ?? _motion;
        _drawnMotion = motion;
        _drawnFrame = Frame();
        var shadow = new Vector2(_figure.ShadowWidth / 100, _figure.ShadowWidth / 100);
        DrawSetTransform(new Vector2(_mirrored ? -_figure.ShadowX : _figure.ShadowX, -1), 0, shadow);
        DrawPart(_figure.Shadow, Colors.White);
        var root = new Transform2D(0, new Vector2(_mirrored ? -1 : 1, 1), 0, Vector2.Zero);
        _drawnEdge = Edged;
        if (_drawnEdge)
        {
            _edgePass = true;
            DrawFigure(_figure, motion, _drawnFrame, _view, root, _good is not null);
            _edgePass = false;
        }
        DrawFigure(_figure, motion, _drawnFrame, _view, root, _good is not null);

        // Djur och maskiner har ingen plats på ryggen för vimpeln: den sticker upp bakom dem.
        if (_flag is { } color && !_figure.Skeleton.Views[0]!.Index.ContainsKey("vimpel"))
            DrawFlag(root * new Transform2D(-0.12f, new Vector2(-_figure.ShadowWidth * 0.3f, -_figure.Height * 0.45f)), color);
        DrawSetTransformMatrix(Transform2D.Identity);
    }

    private void DrawFigure(DollFigure figure, DollMotion motion, int frame, DollView wanted, Transform2D root, bool carrying)
    {
        int view = (int)wanted;
        if (figure.Skeleton.Views[view] is null || motion.Poses[view] is null || figure.Pieces[view] is null) view = 0;
        var bones = figure.Skeleton.Views[view]!;
        var pose = motion.Poses[view]![frame]!;
        var pieces = figure.Pieces[view]!;

        System.Span<Transform2D> world = stackalloc Transform2D[bones.Rest.Length];
        foreach (int i in bones.Order)
        {
            var b = pose[i];
            float hang = _slump > 0 && figure == _figure && motion.Mood == "" && bones.Names[i] == "huvud" ? Mathf.DegToRad(view == 0 ? _slump : _slump * 0.4f) : 0;
            var local = new Transform2D(b.Rotation + hang, b.Scale, 0, bones.Rest[i] + b.Offset);
            world[i] = (bones.Parents[i] < 0 ? root : world[bones.Parents[i]]) * local;
        }

        string mood = motion.Mood != "" ? motion.Mood : _slump > 0 ? "ledsen" : _happy && figure == _figure ? "lycklig" : "";
        foreach (var slot in bones.Slots)
        {
            if (slot.Name.StartsWith("barn"))
            {
                DrawChildren(figure, slot.Name, motion, frame, bones, world);
                continue;
            }
            if (slot.Bone < 0) continue;
            var at = world[slot.Bone];
            switch (slot.Name)
            {
                case "vimpel":
                    if (_flag is { } color) DrawFlag(at, color);
                    continue;
                case "vimpelstang":
                    continue;
                case "medalj":
                    continue;
                case "vara" when carrying:
                    if (!_edgePass) DrawGood(at);
                    continue;
                case "mes" or "rem":
                    if (!carrying && !figure.AlwaysFrame) continue;
                    break;
                // Den som bär har händerna fulla: verktyget och den egna bördan är undanlagda.
                case "verktyg" or "andra" or "rygg" or "over" when carrying && !(slot.Name == "verktyg" && motion.Tool == "pipa"):
                    continue;
            }

            DollPiece piece;
            if (mood == "" || !pieces.TryGetValue($"{slot.Name}:{mood}", out piece))
                pieces.TryGetValue(slot.Name, out piece);
            if (slot.Name == "verktyg")
            {
                if (frame >= motion.Drops) continue;
                if (motion.Tool == "" && frame < motion.ToolUntil) continue;
                if (_emptyHanded && figure == _figure) continue;
                if (motion.Tool is not (null or "") && frame < motion.ToolUntil && DollLibrary.Part(motion.Tool) is { } tool)
                    piece = new DollPiece(tool, piece.Part is null ? ToolScale(figure) : piece.Scale, Vector2.Zero);
            }
            if (slot.Name == "andra" && motion.Other is { } held)
                piece = DollLibrary.Part(held) is { } other ? new DollPiece(other, piece.Part is null ? ToolScale(figure) : piece.Scale, Vector2.Zero) : default;
            if (piece.Part is null) continue;
            DrawPiece(at, piece, slot.Name == "band" ? _team : slot.Far ? FarTone : Colors.White);
        }

        // Korken på snöret ritas sist och stor, annars försvinner den bakom skägg och skaft. Djuren har den om halsen.
        if (!_medal || figure != _figure || view == (int)DollView.Back || DollLibrary.Part("medalj") is not { } cork) return;
        if (bones.Index.TryGetValue("medalj", out int chest)) DrawPiece(world[chest], new DollPiece(cork, 2.1f, new Vector2(0, 6)), Colors.White);
        else if (bones.Index.TryGetValue("huvud", out int neck)) DrawPiece(world[neck], new DollPiece(cork, 1.6f, new Vector2(3, 4)), Colors.White);
    }

    /// <summary>Verktygen är ritade för pysslingar. Människornas är större, som i folk.py.</summary>
    private static float ToolScale(DollFigure figure) => figure.Height > 110 ? 1.28f : 1;

    private void DrawChildren(DollFigure figure, string slot, DollMotion motion, int frame, DollBones bones, System.Span<Transform2D> world)
    {
        if (_crewless) return;
        foreach (var c in figure.Children)
        {
            if (c.Slot != slot) continue;
            var child = DollLibrary.Get(c.Figure);
            string name = c.Motions.TryGetValue(motion.Name, out var n) ? n : c.Motions["*"];
            var childMotion = child.Skeleton.Motions[name];
            int childFrame = Mathf.Min(frame * childMotion.Frames / motion.Frames, childMotion.Frames - 1);
            DrawFigure(child, childMotion, childFrame, DollView.Side, world[bones.Index[c.Bone]] * new Transform2D(0, c.Offset), false);
        }
    }

    private void DrawPiece(Transform2D at, DollPiece piece, Color tone)
    {
        DrawSetTransformMatrix(at * new Transform2D(0, new Vector2(piece.Scale, piece.Scale), 0, piece.Offset));
        DrawPart(piece.Part, tone);
    }

    private void DrawPart(DollPart part, Color tone)
    {
        if (!_edgePass) DrawTextureRectRegion(part.Texture, part.Target, part.Region, tone);
        else if (part.Edge is { } edge) DrawTextureRectRegion(edge.Texture, edge.Target, edge.Region, Colors.White);
    }

    /// <summary>Varan vilar med underkanten på mesens hylla eller på axeln. G5:s bilder är 128 px med nederkanten på 122.</summary>
    private void DrawGood(Transform2D at)
    {
        // Den bortre först: lite bakåt och uppåt, så att båda syns.
        if (_goodCount > 1) DrawOneGood(at * new Transform2D(0.1f, new Vector2(-8, -19)));
        DrawOneGood(at);
    }

    /// <summary>Sixten bär i munnen: varan själv, utan korg, och den hänger.</summary>
    public string? Mouthful
    {
        get => _mouthful;
        set
        {
            if (_mouthful == value) return;
            _mouthful = value;
            string path = $"res://art/goods/{value}.png";
            _goodTexture = value is not null && ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
            _good = value;
            _goodCount = 1;
            QueueRedraw();
        }
    }
    private string? _mouthful;

    private void DrawOneGood(Transform2D at)
    {
        if (_mouthful is not null && _goodTexture is { } held)
        {
            const float bit = 46;
            DrawSetTransformMatrix(at);
            DrawTextureRect(held, new Rect2(-bit * 0.42f, -bit * 0.34f, bit, bit), false);
            return;
        }
        if (_goodTexture is { } texture)
        {
            const float size = 54;
            DrawSetTransformMatrix(at);
            DrawTextureRect(texture, new Rect2(-size / 2, -size * 122 / 128, size, size), false);
        }
        else if (_goodPart is { } part)
        {
            DrawPiece(at, new DollPiece(part, 1, Vector2.Zero), Colors.White);
        }
    }

    private void DrawFlag(Transform2D at, Color color)
    {
        if (DollLibrary.Part("vimpelstang") is { } pole) DrawPiece(at, new DollPiece(pole, 1, Vector2.Zero), Colors.White);
        if (DollLibrary.Part("vimpel") is { } cloth) DrawPiece(at, new DollPiece(cloth, 1, Vector2.Zero), color);
    }
}
