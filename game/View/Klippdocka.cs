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
///     d.Gesture("kli_f");  // en småsak ovanpå det den gör: bara några ben rör sig
///     d.Advance(tid, sträcka);   // varje bildruta
///
/// Gångarter räknas på sträckan, så att foten som är nere står still mot marken, och byts efter farten: gå,
/// lunka och springa. De är det enda som ritas oftare än tolv gånger i sekunden: en fot som stod still i
/// bilden medan kroppen rörde sig skulle glida. Rörelser som bara finns i sidovy
/// (arbete och skott) visas alltid från sidan.
///
/// Folket byter sida på en gång. Djur och maskiner är långa från sidan och smala framifrån, så de vänder sig: bilden trycks
/// ihop, byts där den är smalast och går ut igen (Face och Turning). Steget går vidare genom svängen. Ekipagen är ritade i så många
/// vinklar att de vrids runt på riktigt, vinkel för vinkel (Aim).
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
    private DollMotion? _over;
    private int _overFrame, _overLeft;
    private bool _overAtOnce;
    private float _stride = 1, _posture, _tempo = 1;
    private int _drawnFrame = -1, _drawnOver = -1;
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

    /// <summary>Ett vilt djur: ingen ytterkontur på långt håll, så att det inte ser ut som någon att räkna med.</summary>
    public bool Quiet { get; init; }

    /// <summary>Så högt över marken den flyger, i världspixlar. Den som är i luften har ingen skugga vid fötterna: den faller på marken (Shadows).</summary>
    public float Aloft { get; set; }

    private bool Edged => !Plain && !Quiet && WorldZoom < EdgeBelow;

    /// <summary>Alla dockor på kartan, för den som ritar deras slagskuggor (Shadows).</summary>
    public static IReadOnlyList<Klippdocka> OnMap => Everyone;

    private static readonly List<Klippdocka> Everyone = new();

    /// <summary>Var i steget hen är, 0 till 1. Noll för den som står still.</summary>
    public float StepPhase => _motion.Length > 0 ? _phase : 0;

    public override void _EnterTree()
    {
        if (Plain) return;
        Everyone.Add(this);
        // Folket lyses för sig, så att det syns lika bra på natten (folk.gdshader).
        Material = Quiet ? Daylight.WildMaterial : Daylight.PeopleMaterial;
    }

    public override void _ExitTree() => Everyone.Remove(this);

    /// <summary>Rörelsen som visas just nu.</summary>
    public string Motion => (_once ?? _motion).Name;
    public bool Striking => _once is not null;
    public bool Mirrored => _mirrored;
    public DollView View => _view;

    /// <summary>Ett slag eller skott har nått fram (rörelsens "slag"). Här kan vyn släppa iväg en pil eller ett ljud.</summary>
    [Signal] public delegate void HitEventHandler();

    /// <summary>Handen har släppt det den höll (rörelsens "tappar"): räfsan ligger i gräset.</summary>
    public event System.Action? Dropped;

    /// <summary>Samma bildruta i en rörelse som går runt: yxan tar i stammen, lien går genom gräset.</summary>
    public event System.Action? Worked;

    /// <summary>En rörelse som går runt är vid bildrutan där den hörs (DollMotion.Beat).</summary>
    public event System.Action? Beat;

    /// <summary>Hur mycket fortare än de andra just den här rör sig i sina lugna sysslor.</summary>
    public float Tempo => _motion.Hit < 0 ? _tempo : 1;

    public void SetFigure(string figure)
    {
        if (_figure is not null && _figure.Name == figure) return;
        _figure = DollLibrary.Get(figure);
        _once = _over = null;
        _motion = _figure.Skeleton.Motions[RestName()];
        _drawnFrame = -1;
        (_from, _goal, _via, _turn) = (new Facing(_view, _mirrored), new Facing(_view, _mirrored), null, 1);
        QueueRedraw();
    }

    /// <summary>Var i varvet figuren börjar, så att en rad figurer inte går i takt.</summary>
    public void SetPhase(float phase) => _phase = phase - Mathf.Floor(phase);

    /// <summary>
    /// Alla går inte likadant: hur långa steg (1 är rörelsens egna), hur mycket ryggen lutar (grader) och hur fort hen andas och
    /// gungar när hen står still. Små tal, så att fötterna inte glider så att det syns.
    /// </summary>
    public void SetManner(float stride, float posture, float tempo) => (_stride, _posture, _tempo) = (stride, posture, tempo);

    /// <summary>
    /// Vänder figuren efter en riktning. Snett räknas som åt sidan. Den som vänder sig (djur och maskiner) behöver gå tydligt
    /// upp eller ner för att byta, och tydligt åt sidan för att byta tillbaka: snett behåller den vyn den har.
    /// </summary>
    public void Face(Vector2 direction)
    {
        if (direction.LengthSquared() < 0.0001f) return;
        if (_figure.AllRound)
        {
            Aim(direction);
            return;
        }
        if (_figure.EightWays)
        {
            Head(direction);
            return;
        }
        float steep = !Turns ? 1.2f : _view == DollView.Side ? 1.3f : 0.9f;
        bool vertical = Mathf.Abs(direction.Y) > Mathf.Abs(direction.X) * steep;
        var view = !vertical ? DollView.Side : direction.Y > 0 ? DollView.Front : DollView.Back;
        bool mirrored = Mathf.Abs(direction.X) > 0.01f ? direction.X < 0 : _mirrored;
        if (view == _view && mirrored == _mirrored) return;
        _view = view;
        _mirrored = mirrored;
        if (Turns) TurnTo(direction);
        QueueRedraw();
    }

    /// <summary>
    /// Vyn som är närmast riktningen. Rakt mot oss och rakt ifrån oss är den vänd som den var, tills den är tydligt på väg åt andra
    /// hållet: det som sitter på ena sidan byter sida när den speglas.
    /// </summary>
    private void Aim(Vector2 way)
    {
        const float over = 1.8f;
        float angle = Mathf.Atan2(way.Y, _mirrored ? -way.X : way.X);
        bool mirrored = Mathf.Abs(angle) > over ? !_mirrored : _mirrored;
        if (mirrored != _mirrored) angle = Mathf.Sign(angle) * Mathf.Pi - angle;
        var view = DollViews.Nearest(angle, _view);
        if (view == _view && mirrored == _mirrored) return;
        (_view, _mirrored) = (view, mirrored);
        QueueRedraw();
    }

    /// <summary>Hållen i kompassen, medurs från höger: höger, snett ner åt höger, ner, och så vidare. _heading är det som syns och _bound det hen vänder sig till.</summary>
    private int _heading, _bound;
    private float _turned;

    /// <summary>Så lång tid ett åttondels varv tar, i sekunder: en vändning syns som en vändning och inte som ett byte.</summary>
    private const float EighthTurn = 0.055f;

    /// <summary>Det av de åtta hållen som är närmast riktningen. Hen byter först när det är tydligt närmare ett annat.</summary>
    private void Head(Vector2 way)
    {
        float turn = Mathf.Wrap(way.Angle() * 4 / Mathf.Pi - _bound, -4, 4);
        if (Mathf.Abs(turn) > 0.6f) _bound = Mathf.PosMod(_bound + Mathf.RoundToInt(turn), 8);
        if ((Plain || !OnScreen || _drawnFrame < 0) && _heading != _bound) Show(_bound);
    }

    private void TurnABit(float seconds)
    {
        if (!_figure.EightWays) return;
        int goal = SideOnly(_once ?? _motion) ? _bound is 2 or 6 ? _mirrored ? 4 : 0 : _bound is > 2 and < 6 ? 4 : 0 : _bound;
        if (_heading == goal) return;
        _turned += seconds;
        if (_turned < EighthTurn && OnScreen) return;
        _turned = 0;
        int left = Mathf.PosMod(goal - _heading, 8);
        // Rakt om går hen med ansiktet mot oss.
        int step = left < 4 || left == 4 && _heading < 4 ? 1 : -1;
        Show(OnScreen ? Mathf.PosMod(_heading + step, 8) : goal);
    }

    /// <summary>
    /// Arbetet vid huset är ritat från sidan. Den som kommer gående snett eller rakt uppifrån vänder sig dit först, står medan hen gör
    /// det och börjar sedan.
    /// </summary>
    private bool SideOnly(DollMotion motion) => _figure.EightWays && motion.Poses[(int)DollView.F45] is null;

    private void Show(int heading)
    {
        _heading = heading;
        _view = heading switch { 0 or 4 => DollView.Side, 1 or 3 => DollView.F45, 2 => DollView.Front, 6 => DollView.Back, _ => DollView.B45 };
        // Rakt mot oss och rakt ifrån oss är hen vänd som hen var.
        if (heading is not (2 or 6)) _mirrored = heading is > 2 and < 6;
        QueueRedraw();
    }

    /// <summary>Visar samma sida som en annan docka av samma figur.</summary>
    public void FaceLike(Klippdocka other)
    {
        (_heading, _bound) = (other._heading, other._bound);
        (_view, _mirrored) = (other._view, other._mirrored);
        (_from, _goal, _via, _turn) = (new Facing(_view, _mirrored), new Facing(_view, _mirrored), null, 1);
        QueueRedraw();
    }

    /// <summary>Åt vilket håll nosen pekar i bilden som visas, i radianer.</summary>
    public float Shown => _mirrored ? Mathf.Pi - DollViews.Angle(_view) : DollViews.Angle(_view);

    /// <summary>En längdenhet framåt från figuren, i bild. Djupet är kortare än bredden (LUTNING i art/animals/modell.py).</summary>
    public Vector2 Nose => _view != DollView.Side && !Turns && !_figure.AllRound && !_figure.EightWays ? new Vector2(_mirrored ? -1 : 1, 0) : Wagon.Along(Vector2.FromAngle(Shown));

    /// <summary>
    /// Var ett ben är just nu, i dockans egna mått: vimpelns fäste, avgasröret. Null om figuren inte har det.
    /// </summary>
    public Vector2? Joint(string bone)
    {
        var motion = _once ?? _motion;
        int view = ViewOf(_figure, motion, _view);
        var bones = _figure.Skeleton.Bones(view, _mirrored);
        if (!bones.Index.TryGetValue(bone, out int i)) return null;
        var pose = motion.Poses[view]![Frame()]!;
        var at = Vector2.Zero;
        for (; i >= 0; i = bones.Parents[i]) at = new Transform2D(pose[i].Rotation, pose[i].Scale, 0, bones.Rest[i] + pose[i].Offset) * at;
        return new Vector2(_mirrored ? -at.X : at.X, at.Y);
    }

    /// <summary>Syns figuren snett eller rakt bakifrån? Då är det som sitter baktill närmast.</summary>
    public bool FromBehind => DollViews.IsBack((int)_view);

    // ---- Vändningen ----

    /// <summary>Hur figuren visas: från vilket håll, och speglad eller inte.</summary>
    private readonly record struct Facing(DollView View, bool Mirrored);

    private Facing _from, _goal;
    private Facing? _via;
    private float _turn = 1;

    /// <summary>Har figuren egna vyer framifrån och bakifrån och är något annat än folk?</summary>
    public bool Turns => !_figure.IsPerson && !_figure.AllRound && _figure.Skeleton.Views[(int)DollView.Front] is not null;

    private void TurnTo(Vector2 direction)
    {
        // Framifrån är benen som är närmast från sidan kvar på sin sida, vart den än svänger sedan.
        var to = new Facing(_view, _view == DollView.Side ? _mirrored : _goal.Mirrored);
        if (to == _goal) return;
        if (Plain || !OnScreen || _drawnFrame < 0)
        {
            (_from, _goal, _via, _turn) = (to, to, null, 1);
            return;
        }
        if (_turn < 1 && to == _from) (_from, _goal, _turn) = (_goal, _from, 1 - _turn);
        else
        {
            // Mitt i en vändning: vidare från den bredd den har
            (_from, _turn) = _turn < 1 ? (Now(out _), Mathf.Min(_turn, 1 - _turn)) : (_goal, 0);
            _goal = to;
            _via = _from.View == to.View ? new Facing(direction.Y < 0 ? DollView.Back : DollView.Front, _from.Mirrored)
                : _from.View != DollView.Side && to.View != DollView.Side ? new Facing(DollView.Side, _mirrored) : null;
        }
    }

    /// <summary>Så lång tid tar det att vända sig, i sekunder. En höskrinda behöver mer än en katt, och ett helt varv mer än ett kvarts.</summary>
    private float TurnTime => Mathf.Clamp(_figure.ShadowWidth / 420, 0.17f, 0.4f) * (_via is null ? 1 : 1.5f);

    /// <summary>Hur figuren visas i det här ögonblicket. breadth är hur bred bilden är: hoptryckt från sidan, lite bredare framifrån, mitt i vändningen.</summary>
    private Facing Now(out float breadth)
    {
        breadth = 1;
        if (!Turns) return new Facing(_view, _mirrored);
        if (_turn >= 1) return _goal;
        float parts = _via is null ? 2 : 3, at = _turn * parts;
        var (now, turned) = at < 1 ? (_from, at) : at >= parts - 1 ? (_goal, parts - at) : (_via!.Value, Mathf.Abs(at - 1.5f) * 2);
        breadth = now.View == DollView.Side ? 1 - 0.36f * turned : 1 + 0.2f * turned;
        return now;
    }

    /// <summary>Hur bred figuren är som den syns nu, i egna pixlar: en ko är smal framifrån. För slagskuggan, ringen och det som viker undan.</summary>
    public float Breadth
    {
        get
        {
            if (_figure.SlantedShadows[(int)_view] is { } slanted) return slanted.Breadth;
            if (_figure.StraightShadow is not { } straight || !Turns) return _figure.ShadowWidth;
            return Mathf.Lerp(Of(_from), Of(_goal), Mathf.SmoothStep(0, 1, _turn));

            float Of(Facing f) => f.View == DollView.Side ? _figure.ShadowWidth : straight.X;
        }
    }

    /// <summary>Ett djur eller en maskin som syns rakt framifrån eller bakifrån: framför den är nedåt eller uppåt i bilden.</summary>
    public bool Straight => Turns && _view != DollView.Side;

    /// <summary>
    /// Vänder figuren mot det den ska slå eller skjuta på. Den som bara kan slå åt sidan vänder sig åt sidan.
    /// </summary>
    public void FaceTarget(Vector2 way) =>
        Face(_figure.Skeleton.Motions.TryGetValue(_figure.Strike, out var m) && m.Poses[(int)DollView.Front] is not null ? way : new Vector2(way.X, 0));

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
        _over = null;
        QueueRedraw();
    }

    /// <summary>Slår. Vapnet har flera slag: rafsslag, rafsslag_2 och så vidare. variant väljer bland dem som finns.</summary>
    public void Strike(int variant = 0)
    {
        int kinds = 1;
        while (Can($"{_figure.Strike}_{kinds + 1}")) kinds++;
        int kind = variant % kinds;
        PlayOnce(kind == 0 ? _figure.Strike : $"{_figure.Strike}_{kind + 1}");
    }

    /// <summary>Bildrutorna från början av figurens slag till träffen.</summary>
    public int WindUp => _figure.Skeleton.Motions.TryGetValue(_figure.Strike, out var m) ? Mathf.Max(m.Hit, 0) : 0;

    /// <summary>Har slaget som pågår inte nått fram än?</summary>
    public bool WindingUp => _once is { Hit: >= 0 } && _onceFrame < _once.Hit;

    /// <summary>Hur långt fram i slaget kroppen är, 0 till 1: ett utfall fram till träffen och tillbaka igen.</summary>
    public float Swing
    {
        get
        {
            if (_once is not { Hit: > 0 } m) return 0;
            float f = _onceFrame + Mathf.Min(_clock, 1);
            return f < m.Hit ? Mathf.SmoothStep(m.Hit - 2.5f, m.Hit, f) : 1 - Mathf.SmoothStep(m.Hit + 2, m.Frames, f);
        }
    }

    /// <summary>
    /// Lägger en gest ovanpå det figuren gör. Den glider in och ut, utom med atOnce: den som får ett slag rycker till direkt.
    /// </summary>
    public void Gesture(string motion, bool atOnce = false)
    {
        if (!_figure.Skeleton.Motions.TryGetValue(motion, out var m) || m.Moves[0] is null) return;
        (_over, _overFrame, _overLeft, _overAtOnce) = (m, 0, m.Frames, atOnce);
        QueueRedraw();
    }

    /// <summary>Gesten som pågår, eller null.</summary>
    public string? Gesturing => _over?.Name;

    /// <summary>Avbryter gesten: den tonar ut på ett par bildrutor från där den är, så att handen inte faller på en gång.</summary>
    public void StopGesture() => _overLeft = Mathf.Min(_overLeft, Fade + 1);

    /// <summary>Står still utan att göra något annat än att andas.</summary>
    public bool Idle => _once is null && _motion.Name.StartsWith("vila");
    public bool HasShield => _figure.Hold == "vapen" && _figure.Pieces[0]!.ContainsKey("andra");
    public bool HasSkirt => _figure.Pieces[0]!.ContainsKey("kjol");

    /// <summary>Kan den här handen göra något? F håller verktyget och B det andra, och den som bär har händerna fulla.</summary>
    public bool HandFree(char hand)
    {
        if (_good is not null || _figure.Hold is "hang" or "fram" or "ok" or "bar" or "bricka") return false;
        var pieces = _figure.Pieces[0]!;
        return hand == 'B' ? !pieces.ContainsKey("andra") : _figure.Hold == "fri" && !pieces.ContainsKey("verktyg");
    }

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
        TurnABit(seconds);
        if (_turn < 1)
        {
            _turn = OnScreen ? Mathf.Min(1, _turn + seconds / TurnTime) : 1;
            if (OnScreen) QueueRedraw();
        }
        if (_motion.Length > 0)
        {
            _phase += distance * _grip / (_motion.Length * _stride);
            _phase -= Mathf.Floor(_phase);
            RedrawIfNew();
        }
        if (_clock < 1) return;
        int steps = Mathf.Min((int)_clock, 4);
        _clock -= (int)_clock;

        if (_motion.Length <= 0)
        {
            float from = _phase * _motion.Frames, to = from + steps * _motion.Fps / Fps * (_motion.Hit < 0 ? _tempo : 1);
            if (_once is null && _motion.Hit >= 0 && ((from < _motion.Hit && to >= _motion.Hit) || to >= _motion.Frames + _motion.Hit)) Worked?.Invoke();
            if (_once is null && _motion.Beat >= 0 && ((from < _motion.Beat && to >= _motion.Beat) || to >= _motion.Frames + _motion.Beat)) Beat?.Invoke();
            _phase = to / _motion.Frames;
        }
        _phase -= Mathf.Floor(_phase);

        if (_once is not null)
        {
            int before = _onceFrame;
            _onceFrame += steps;
            if (_once.Hit > before && _once.Hit <= _onceFrame) EmitSignal(SignalName.Hit);
            if (_once.Drops > before && _once.Drops <= _onceFrame) Dropped?.Invoke();
            if (_onceFrame >= _once.Frames) _once = null;
        }
        if (_over is not null)
        {
            _overFrame += steps;
            if ((_overLeft -= steps) <= 0) _over = null;
        }
        RedrawIfNew();
    }

    private void RedrawIfNew()
    {
        if (OnScreen && (_drawnEdge != Edged || _drawnMotion != (_once ?? _motion) || _drawnFrame != Frame() || _drawnOver != (_over is null ? -1 : _overFrame))) QueueRedraw();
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
    private string Holding() => _good is not null && _figure.Skeleton.Motions.ContainsKey("ga_bar") ? "bar" : _figure.Hold != "vapen" ? _figure.Hold : Shouldered ? "axel" : HasShield ? "vapen_lock" : "vapen";

    /// <summary>Bär räfsan på axeln, som på marsch. Annars hålls den framför kroppen, beredd.</summary>
    public bool Shouldered { get; set; }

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
            texture = Pictures.Get(path);
            break;
        }
        return GoodTextures[id] = texture;
    }

    public override void _Draw()
    {
        var motion = _once ?? _motion;
        _drawnMotion = motion;
        int frame = _drawnFrame = Frame();
        // På väg att vända sig till ett arbete som bara syns från sidan.
        if (_view != DollView.Side && SideOnly(motion)) (motion, frame) = (_figure.Skeleton.Motions[RestName()], 0);
        _drawnOver = _over is null ? -1 : _overFrame;
        var facing = Now(out float breadth);
        int view = ViewOf(_figure, motion, facing.View);
        bool mirrored = view == 0 && facing.View != DollView.Side ? _mirrored : facing.Mirrored;
        float side = mirrored ? -breadth : breadth;
        // Ovalen ska först få sin form och sedan vridas. DrawSetTransform gör tvärtom.
        if (_figure.SlantedShadows[view] is { } slanted) DrawSetTransformMatrix(new Transform2D(slanted.Turn * side, new Vector2(slanted.Size.X / 100, slanted.Size.Y / 26), 0, new Vector2(slanted.At.X * side, slanted.At.Y)));
        else if (view > 0 && _figure.StraightShadow is { } straight) DrawSetTransform(new Vector2(0, straight.Z), 0, new Vector2(straight.X / 100 * breadth, straight.Y / 26));
        else DrawSetTransform(new Vector2(_figure.ShadowX * side, -1), 0, new Vector2(_figure.ShadowWidth / 100 * breadth, _figure.ShadowWidth / 100));
        if (Aloft <= 0) DrawPart(_figure.Shadow, Colors.White);
        var root = new Transform2D(0, new Vector2(side, 1), 0, Vector2.Zero);
        // Djur och maskiner har ingen plats på ryggen för vimpeln: den sticker upp bakom dem.
        bool flag = _flag is not null && !_figure.Skeleton.Views[0]!.Index.ContainsKey("vimpel");
        if (flag && view == (int)DollView.Front) DrawFlag(root * new Transform2D(-0.12f, new Vector2(-Breadth * 0.3f, -_figure.Height * 0.55f)), _flag!.Value);
        _drawnEdge = Edged;
        if (_drawnEdge)
        {
            _edgePass = true;
            DrawFigure(_figure, motion, frame, view, root, _good is not null);
            _edgePass = false;
        }
        DrawFigure(_figure, motion, frame, view, root, _good is not null);
        if (flag && view != (int)DollView.Front) DrawFlag(root * new Transform2D(-0.12f, new Vector2(-Breadth * 0.3f, -_figure.Height * 0.45f)), _flag!.Value);
        DrawSetTransformMatrix(Transform2D.Identity);
    }

    /// <summary>Vyn som går att visa: saknar figuren eller rörelsen den som önskas visas den från sidan.</summary>
    private static int ViewOf(DollFigure figure, DollMotion motion, DollView wanted) =>
        figure.Skeleton.Views[(int)wanted] is null || motion.Poses[(int)wanted] is null || figure.Pieces[(int)wanted] is null ? 0 : (int)wanted;

    /// <summary>Så många bildrutor tar en gest på sig att börja och sluta.</summary>
    private const int Fade = 3;

    private static DollBone Mix(in DollBone a, in DollBone b, float t) =>
        t >= 1 ? b : new DollBone(Mathf.LerpAngle(a.Rotation, b.Rotation, t), a.Offset.Lerp(b.Offset, t), a.Scale.Lerp(b.Scale, t));

    private void DrawFigure(DollFigure figure, DollMotion motion, int frame, int view, Transform2D root, bool carrying)
    {
        var bones = figure.Skeleton.Bones(view, root.Determinant() < 0);
        var pose = motion.Poses[view]![frame]!;
        var pieces = figure.Pieces[view]!;
        var over = figure == _figure && _over?.Poses[view] is not null ? _over : null;
        var moves = over?.Moves[view];
        var gesture = over?.Poses[view]![Mathf.Min(_overFrame, over.Frames - 1)];
        float weight = over is null ? 0 : Mathf.Min(1, Mathf.Min(_overAtOnce ? 1 : (_overFrame + 1f) / Fade, _overLeft / (float)(_overLeft < over.Frames - _overFrame ? Fade + 2 : Fade)));
        string inFront = over is null || weight < 0.5f ? "" : over.InFront[view];
        // Hållningen syns från sidan och halvt om halvt snett, och inte i arbetet, där verktyget ska träffa.
        float sideways = view == 0 ? 1 : Mathf.Abs(Mathf.Cos(DollViews.Angle((DollView)view)));
        float posture = figure == _figure && sideways > 0.1f && motion.Hit < 0 ? Mathf.DegToRad(_posture) * sideways : 0;

        System.Span<Transform2D> world = stackalloc Transform2D[bones.Rest.Length];
        foreach (int i in bones.Order)
        {
            var b = moves is not null && moves[i] ? Mix(pose[i], gesture![i], weight) : pose[i];
            float hang = _slump > 0 && figure == _figure && motion.Mood == "" && bones.Names[i] == "huvud" ? Mathf.DegToRad(_slump * Mathf.Max(0.4f, sideways)) : 0;
            var joint = bones.Rest[i] + b.Offset;
            if (hang != 0 && view > 0 && !figure.IsPerson) (hang, joint) = (0, joint + new Vector2(0, _slump * 0.25f));
            if (posture != 0) hang += bones.Names[i] switch { "kropp" => posture, "huvud" => -posture * 0.7f, _ => 0 };
            var local = new Transform2D(b.Rotation + hang, b.Scale, 0, joint);
            world[i] = (bones.Parents[i] < 0 ? root : world[bones.Parents[i]]) * local;
        }

        string mood = over is { Mood: not "" } && weight > 0.5f ? over.Mood : motion.Mood != "" ? motion.Mood : _slump > 0 ? "ledsen" : _happy && figure == _figure ? "lycklig" : "";
        foreach (var slot in motion.Slots[view] ?? bones.Slots)
        {
            // Armen i en gest framför ansiktet ritas sist.
            if (inFront != "" && slot.Name.StartsWith("arm") && inFront.Contains(slot.Name[3])) continue;
            if (slot.Name.StartsWith("barn"))
            {
                DrawChildren(figure, slot.Name, motion, frame, view, bones, world);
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
            // Den som ger upp slänger skölden med räfsan, och ställer ifrån sig kaffepannan.
            if (frame >= motion.Drops && (slot.Name == "andra" || slot.Name == "rygg" && figure.Hold == "bar")) continue;
            if (slot.Name == "andra" && motion.Other is { } held)
                piece = DollLibrary.Part(held) is { } other ? new DollPiece(other, piece.Part is null ? ToolScale(figure) : piece.Scale, Vector2.Zero) : default;
            if (piece.Part is null) continue;
            DrawPiece(at, piece, slot.Name == "band" ? _team : slot.Far ? FarTone : Colors.White);
        }

        if (inFront != "")
            foreach (var slot in bones.Slots)
                if (slot.Name.StartsWith("arm") && inFront.Contains(slot.Name[3]) && slot.Bone >= 0 && pieces.TryGetValue(slot.Name, out var arm))
                    DrawPiece(world[slot.Bone], arm, slot.Far ? FarTone : Colors.White);

        // Korken på snöret ritas sist och stor, annars försvinner den bakom skägg och skaft. Djuren har den om halsen.
        if (!_medal || figure != _figure || DollViews.IsBack(view) || DollLibrary.Part("medalj") is not { } cork) return;
        if (bones.Index.TryGetValue("medalj", out int chest)) DrawPiece(world[chest], new DollPiece(cork, 2.1f, new Vector2(0, 6)), Colors.White);
        else if (bones.Index.TryGetValue("huvud", out int neck)) DrawPiece(world[neck], new DollPiece(cork, 1.6f, new Vector2(view == 0 ? 3 : 0, 4)), Colors.White);
    }

    /// <summary>Verktygen är ritade för pysslingar. Människornas är större, som i folk.py.</summary>
    private static float ToolScale(DollFigure figure) => figure.Height > 110 ? 1.28f : 1;

    private void DrawChildren(DollFigure figure, string slot, DollMotion motion, int frame, int view, DollBones bones, System.Span<Transform2D> world)
    {
        if (_crewless) return;
        foreach (var c in figure.Children)
        {
            if (c.Slot != slot) continue;
            var child = DollLibrary.Get(c.Figure);
            string name = c.Motions.TryGetValue(motion.Name, out var n) ? n : c.Motions["*"];
            var childMotion = child.Skeleton.Motions[name];
            int childFrame = Mathf.Min(frame * childMotion.Frames / motion.Frames, childMotion.Frames - 1);
            // Framifrån och bakifrån säger benet precis var den sitter.
            var seat = view == 0 ? world[bones.Index[c.Bone]] * new Transform2D(0, c.Offset) : world[bones.Index[c.Bone]];
            DrawFigure(child, childMotion, childFrame, ViewOf(child, childMotion, c.Views[view]), seat, false);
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
            _goodTexture = value is not null && ResourceLoader.Exists(path) ? Pictures.Get(path) : null;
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
