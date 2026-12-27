using Godot;
using Hallonkriget.Game.Audio;
using Hallonkriget.Sim;

namespace Hallonkriget.Game.View;

/// <summary>
/// Sputnik 3, som gick över Småland den sommaren. En gång per match, sent en kväll, kommer den in i bilden från väster och går
/// rakt fram. Den säger pip. De som står still tittar upp, och loggen noterar ett föremål.
/// </summary>
public sealed partial class SatelliteSecret : Secret
{
    private const float Speed = 120;

    private readonly Flyer _node;
    private readonly int _at;
    private bool _done, _flying;
    private Vector2 _from, _heading;
    private float _gone;

    public SatelliteSecret(Secrets all) : base(all)
    {
        // Klockan tio på kvällen, någon av de första dagarna.
        int day = 1 + (int)(all.Dice(13).Next() * 4);
        _at = GameClock.WeekTicks / 7 * day - GameClock.WeekTicks / 7 / 12;
        _done = Now > _at;
        all.Sky.AddChild(_node = new Flyer { Visible = false });
        // På natten är det en prick som solen fortfarande lyser på.
        _node.AddChild(new Glow(Vector2.Zero, 46, Glow.Sun, 0.9f, 0.35f));
    }

    public override string Name => "sputnik";

    public override void Tick()
    {
        if (_done || Now < _at) return;
        Start();
        All.Report(All.Texts.Say("loggen.satellit"));
    }

    private void Start()
    {
        (_done, _flying, _gone) = (true, true, 0);
        _heading = new Vector2(1, -0.24f).Normalized();
        _from = new Vector2(All.View.Position.X - 80, All.View.Position.Y + All.View.Size.Y * 0.62f);
    }

    private Vector2 At => _from + _heading * _gone;

    public override void Show(float seconds)
    {
        if (!_flying) return;
        _gone += Speed * seconds;
        _node.Visible = true;
        _node.Position = At;
        // På håll är den en prick. Den ritas inte mindre än att pricken syns.
        _node.Scale = Vector2.One * Mathf.Clamp(0.55f / All.Zoom, 0.8f, 1.7f);
        _node.Rotation = _heading.Angle();
        _node.Age += seconds;
        _node.QueueRedraw();
        if (At.X < Map.Width * T + 300 && At.Y > -300 && _gone < 90 * Speed) return;
        _node.Visible = _flying = false;
    }

    public override Sight? SightFrom(Vector2 from, bool fights) => _flying && !fights && Mathf.Abs(At.X - from.X) < 3.5f * T && Mathf.Abs(At.Y - from.Y) < 6 * T ? new Sight(At, true) : null;

    public override void Force() => Start();

    private sealed partial class Flyer : Node2D
    {
        public float Age;

        public override void _Draw()
        {
            // Skuggan är långt under, och därför nästan ingen alls.
            SecretArt.Draw(this, "satellit");
            // Pip, pip, pip, paus
            float t = Age % 3.2f;
            for (int i = 0; i < 3; i++)
            {
                float a = t - i * 0.55f;
                if (a is < 0 or > 0.5f) continue;
                DrawSetTransform(new Vector2(26 + a * 20, 0), 0, Vector2.One * (0.7f + a));
                SecretArt.Draw(this, "pip", new Color(1, 1, 1, 1 - a * 2));
            }
        }
    }
}

/// <summary>
/// Flygplanet med släp. Gubbarna har upptäckt att det går att hyra. Först kommer den ena, några minuter senare svaret, och sedan
/// svaret på svaret. Vilket samtal det blir bestäms av matchens frö. Det kommer aldrig medan det finns något annat att läsa.
/// </summary>
public sealed partial class AeroplaneSecret : Secret
{
    private const float Speed = 235, Height = 250;
    private const int Lines = 3, Talks = 4;

    private readonly Plane _node;
    private readonly int _first, _talk;
    private int _next, _at;
    private Vector2 _from;
    private float _gone;
    private bool _flying;

    public AeroplaneSecret(Secrets all) : base(all)
    {
        var random = all.Dice(11);
        _talk = (int)(random.Next() * Talks);
        _first = Manners.QuietTicks + (int)(random.Range(1, 12) * Minute);
        int apart = (int)(random.Range(3.2f, 4.6f) * Minute);
        _next = Now <= _first ? 0 : Mathf.Min(Lines, (Now - _first) / apart + 1);
        _at = _first + _next * apart;
        _apart = apart;
        all.Sky.AddChild(_node = new Plane { Visible = false });
    }

    private readonly int _apart;

    public override string Name => "planet";

    public override void Tick()
    {
        if (_next >= Lines || Now < _at || _flying) return;
        // I strid flyger ingen, och inte över något som någon läser. Den väntar tills det är fritt.
        if (!All.IsCalm || All.HasWords) return;
        _at = Now + _apart;
        Start();
    }

    private void Start()
    {
        _node.Banner = $"vimpel_{_talk * Lines + _next % Lines}";
        _next++;
        (_flying, _gone) = (true, 0);
        _from = new Vector2(All.View.Position.X - 140, All.View.Position.Y + All.View.Size.Y * 0.36f);
    }

    private Vector2 At => _from + new Vector2(_gone, -_gone * 0.035f + 9 * Mathf.Sin(_gone / 240));

    public override void Show(float seconds)
    {
        if (!_flying) return;
        _gone += Speed * seconds;
        _node.Visible = true;
        _node.Position = At;
        _node.Rotation = -0.035f + 0.035f * Mathf.Cos(_gone / 240);
        _node.Age += seconds;
        _node.QueueRedraw();
        if (GameAudio.Instance is { } audio) audio.Aeroplane = At;
        // Tills vimpeln också är ute ur bilden, eller kartan är slut
        if (At.X < Mathf.Max(All.View.End.X, _from.X) + 1000 && At.X < Map.Width * T + 1000) return;
        _node.Visible = _flying = false;
        if (GameAudio.Instance is { } quiet) quiet.Aeroplane = null;
    }

    public override Sight? SightFrom(Vector2 from, bool fights) =>
        _flying && !fights && Mathf.Abs(At.X - from.X) < 2.6f * T && At.Y < from.Y && from.Y - At.Y < 6 * T ? new Sight(At, true) : null;

    /// <summary>Vimpeln, som släpar efter planet.</summary>
    public override Rect2? Words => _flying && SecretArt.Get(_node.Banner).Target is var cloth ? new Rect2(At + new Vector2(Plane.Tow - cloth.Size.X, cloth.Position.Y), cloth.Size) : null;

    public override void Force() => Start();

    private sealed partial class Plane : Node2D
    {
        /// <summary>Var linan slutar och tyget börjar, räknat från planet.</summary>
        public const float Line = -96, Tow = Line - 62;

        public string Banner = "vimpel_0";
        public float Age;

        public override void _Draw()
        {
            // Skuggan på gräset långt under säger hur högt den flyger
            DrawSetTransform(new Vector2(70, Height).Rotated(-Rotation), -Rotation, new Vector2(1.2f, 1));
            SecretArt.Draw(this, "planskugga", new Color(1, 1, 1, 0.55f));
            var cloth = SecretArt.Get(Banner).Target;
            DrawSetTransformMatrix(Transform2D.Identity);
            var ink = new Color(0.17f, 0.13f, 0.1f, 0.85f);
            DrawLine(new Vector2(Line + 20, 0), new Vector2(Tow, -cloth.Size.Y * 0.42f), ink, 1.6f, true);
            DrawLine(new Vector2(Line + 20, 0), new Vector2(Tow, cloth.Size.Y * 0.42f), ink, 1.6f, true);
            SecretArt.DrawCloth(this, Banner, new Transform2D(0, new Vector2(Tow - cloth.End.X, 0)), Age, 9, home: 1);
            DrawSetTransform(Vector2.Zero, 0, Vector2.One * 1.25f);
            SecretArt.Draw(this, $"plan_{(int)(Age * 14) & 1}");
        }
    }
}
