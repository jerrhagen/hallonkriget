using Godot;

namespace Hallonkriget.Game;

/// <summary>
/// Kameran när spelaren flyttar den: kartan tar fart och bromsar in i stället för att hugga, zoomen glider till sitt mål med
/// samma punkt kvar under pekaren, och kartan som man släpper med musen rullar ut en liten bit.
///
/// Allt börjar i samma bildruta som tangenten trycks ner, och efter en tiondel är nästan hela farten där: det ska märkas
/// som mjukt och aldrig som segt. Den som sätter kameran själv (minikartan, hemknappen, öppningen) gör det rakt av.
/// </summary>
public sealed class CameraGlide
{
    /// <summary>Sekunder till ungefär två tredjedelar av vägen: ta fart, bromsa, zooma och rulla ut.</summary>
    private const float Starts = 0.045f, Stops = 0.085f, Zooms = 0.06f, Rolls = 0.13f;

    /// <summary>Samma för den som kastar iväg kartan med ett finger: den rullar längre, som listor och kartor gör på en platta.</summary>
    public const float Flick = 0.3f;

    /// <summary>
    /// Är bildrutan längre än så går det inte att veta hur fort fingret gick när det släppte: det kan ha legat still sist i den. Då
    /// stannar kartan där fingret släppte den. Annars kastades den iväg, upp till en halv skärm, när spelet hackade till.
    /// </summary>
    private const float TooLongToThrow = 0.05f;

    /// <summary>0,5 är normal zoom (64 px per ruta på skärmen), 2 är närmast.</summary>
    public const float Nearest = 2.0f;

    /// <summary>Så långt ut det går. Kartans storlek och skärmen avgör (View/Overview.cs), så Gard säger till när de ändras.</summary>
    public float Farthest { get; set; } = View.Overview.Usual;

    private readonly Camera2D _camera;

    // I skärmens enheter per sekund, så att farten är lika på alla avstånd.
    private Vector2 _speed, _dragged;
    private float? _zoomTo;
    private Vector2 _around, _shift;
    private float _zoomed;
    private bool _held, _rolls;
    private float _rollFor = Rolls;
    private Vector2 _left;

    /// <summary>Utan mjukhet, för den som spelar genom Regi.cs: allt är framme med en gång.</summary>
    public bool AtOnce { get; init; }

    public CameraGlide(Camera2D camera) => (_camera, _left) = (camera, camera.Position);

    /// <summary>En bildruta. pan är åt vilket håll spelaren vill, högst ett långt, och full hur fort det går då.</summary>
    public void Advance(float seconds, Vector2 pan, float full)
    {
        // En lång bildruta, när något laddas, ska inte kasta iväg kameran.
        bool blind = seconds > TooLongToThrow && _rollFor == Flick;
        seconds = Mathf.Min(seconds, 0.1f);
        // Minikartan eller hemknappen har ställt kameran någon annanstans: där ska den stå.
        if (_camera.Position != _left) _speed = Vector2.Zero;
        var want = pan.LimitLength(1) * full;
        if (_held)
        {
            // Farten i handen just nu, för den som släpper mitt i ett drag
            if (blind) _speed = Vector2.Zero;
            else if (seconds > 0) _speed = _speed.Lerp(_dragged / seconds, 1 - Mathf.Exp(-seconds / 0.04f));
            (_dragged, _rolls) = (Vector2.Zero, true);
        }
        else
        {
            if (want != Vector2.Zero) _rolls = false;
            float pace = want != Vector2.Zero ? Starts : _rolls ? _rollFor : Stops;
            float keep = AtOnce ? 0 : Mathf.Exp(-seconds / pace);
            // Vägen under bildrutan är exakt, så att kartan går lika långt i 30 som i 144 bilder i sekunden.
            var way = want * seconds + (_speed - want) * (AtOnce ? 0 : pace * (1 - keep));
            _speed = want + (_speed - want) * keep;
            if (want == Vector2.Zero && _speed.LengthSquared() < 9) _speed = Vector2.Zero;
            _camera.Position += way / _camera.Zoom.X;
        }
        if (_held || want != Vector2.Zero) _shift = Vector2.Zero;
        if (_shift != Vector2.Zero)
        {
            var step = _shift.Length() < 1 ? _shift : _shift * (1 - Mathf.Exp(-seconds / Zooms));
            _camera.Position += step;
            _shift -= step;
        }
        if (_zoomTo is not { } to) return;
        // Någon annan har ställt om zoomen under tiden: då gäller den.
        if (!Mathf.IsEqualApprox(_camera.Zoom.X, _zoomed))
        {
            _zoomTo = null;
            return;
        }
        float now = _camera.Zoom.X, next = now * Mathf.Pow(to / now, 1 - Mathf.Exp(-seconds / Zooms));
        if (Mathf.Abs(next / to - 1) < 0.002f) (next, _zoomTo) = (to, null);
        SetZoom(next);
    }

    /// <summary>Drar kartan med musen: den följer handen exakt.</summary>
    public void Drag(Vector2 by)
    {
        _camera.Position -= by / _camera.Zoom.X;
        _left = _camera.Position;
        _dragged -= by;
    }

    /// <summary>roll är hur länge kartan rullar när man släpper den.</summary>
    public void Hold(bool held, float roll = Rolls)
    {
        if (held == _held) return;
        (_held, _rollFor) = (held, roll);
        _dragged = Vector2.Zero;
        // Den som håller kartan stilla innan hen släpper vill ha den där.
        if (held || AtOnce || _speed.Length() < 90) _speed = Vector2.Zero;
        else _speed = _speed.LimitLength(2400);
    }

    public void Stop() => _speed = Vector2.Zero;

    /// <summary>Zoomar mot punkten, räknat från skärmens mitt. Flera steg i rad läggs ihop.</summary>
    public void ZoomBy(float factor, Vector2 around)
    {
        float to = Mathf.Clamp((_zoomTo ?? _camera.Zoom.X) * factor, Farthest, Nearest);
        (_zoomed, _around, _zoomTo) = (_camera.Zoom.X, around, to);
        if (!AtOnce) return;
        SetZoom(to);
        _zoomTo = null;
    }

    /// <summary>
    /// Zoomar som ZoomBy och glider samtidigt så här långt på marken. Räknas från där kameran är nu, också om den redan var på väg
    /// någonstans. Den som själv tar i kartan avbryter det.
    /// </summary>
    public void Move(float factor, Vector2 around, Vector2 aside)
    {
        _zoomTo = null;
        ZoomBy(factor, around);
        if (AtOnce) _camera.Position += aside;
        else _shift = aside;
    }

    /// <summary>Nyper kartan med två fingrar: den följer dem exakt, kring punkten mellan dem (räknat från skärmens mitt).</summary>
    public void Pinch(float factor, Vector2 around)
    {
        (_zoomTo, _around, _shift) = (null, around, Vector2.Zero);
        SetZoom(Mathf.Clamp(_camera.Zoom.X * factor, Farthest, Nearest));
        _left = _camera.Position;
    }

    /// <summary>Sist i bildrutan. bumped är hur långt kartans kant sköt tillbaka kameran: åt det hållet är farten slut.</summary>
    public void Settle(Vector2 bumped)
    {
        if (Mathf.Abs(bumped.X) > 0.01f) _speed.X = 0;
        if (Mathf.Abs(bumped.Y) > 0.01f) _speed.Y = 0;
        _left = _camera.Position;
    }

    private void SetZoom(float zoom)
    {
        // Punkten under muspekaren ska ligga kvar under den.
        _camera.Position += _around / _camera.Zoom.X - _around / zoom;
        _camera.Zoom = Vector2.One * zoom;
        _zoomed = zoom;
    }
}
