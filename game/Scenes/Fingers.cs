using System.Collections.Generic;
using Godot;
using Hallonkriget.Game.Ui;

namespace Hallonkriget.Game;

/// <summary>
/// Fingrarna på en surfplatta, översatta till musen som resten av spelet känner till:
///
/// Ett tryck är vänsterklick, och det man tryckte på förklarar sig en stund efteråt. Håll kvar fingret på kartan eller
/// minikartan är högerklick: en ring fylls medan man håller, och när den är hel har det tagit. Drar man sedan väljer man åt
/// vilket håll gruppen ska stå. Håll kvar på en knapp visar bara vad den är. Ett finger som dras drar som med vänster knapp:
/// en ruta runt grupperna eller en stig, och listor rullar. Två fingrar flyttar kartan, och nyper man zoomar den. Ett hus som
/// ska byggas följer fingret, och ställs där man släpper.
///
/// Det här är det minsta som går att spela med. Vad en riktig pekstyrning skulle kräva står i docs/surfplatta.md. En riktig mus
/// går inte hit: den har egna händelser (se samma sida).
/// </summary>
public sealed partial class Fingers : CanvasLayer
{
    /// <summary>Så länge ska fingret ligga still för ett högerklick, och efter så lång tid börjar ringen synas.</summary>
    private const double HoldTime = 0.45, RingShows = 0.12;

    /// <summary>Så långt får fingret glida och ändå vara ett tryck, i gränssnittets enheter. Ett finger är inte så stilla som en mus.</summary>
    private const float Slip = 12;

    /// <summary>Så länge står rutan med förklaringen kvar efter ett tryck.</summary>
    private const double Lingers = 4;

    private enum Doing { Nothing, Waiting, Dragging, Scrolling, Carrying, Ordering, Looking, Panning, Finished }

    private readonly Dictionary<int, Vector2> _down = new();
    private readonly Queue<InputEvent> _events = new();
    private readonly Ring _ring = new();
    private Doing _doing;
    private int _finger;
    private Vector2 _from, _at;
    private double _age, _leaves;
    private ScrollContainer? _list;

    // Mitten mellan två fingrar, och hur långt det är mellan dem.
    private Vector2 _middle;
    private float _apart;

    public override void _Ready()
    {
        Name = "Fingrar";
        Layer = 100;
        // Annars gör Godot egna musklick av fingrarna, utan högerklick och utan två fingrar.
        Input.EmulateMouseFromTouch = false;
        AddChild(_ring);
    }

    public override void _Input(InputEvent e)
    {
        if (e is InputEventMouse && e.Device != Made) Tablet.HasMouse = true;
        if (e is not (InputEventScreenTouch or InputEventScreenDrag)) return;
        Tablet.HasMouse = false;
        _events.Enqueue(e);
        GetViewport().SetInputAsHandled();
    }

    public override void _Process(double delta)
    {
        _age += delta;
        while (_events.TryDequeue(out var e))
        {
            if (e is InputEventScreenDrag drag) Moved(drag.Index, drag.Position);
            else if (e is InputEventScreenTouch { Pressed: true } touch)
            {
                Pressed(touch.Index, touch.Position);
                // Vad som ligger under fingret vet gränssnittet först i nästa bildruta.
                break;
            }
            else if (e is InputEventScreenTouch lift) Lifted(lift.Index, lift.Position, lift.Canceled);
        }
        if (_doing == Doing.Waiting && _events.Count == 0 && _age >= HoldTime) Held();
        if (_leaves > 0 && (_leaves -= delta) <= 0 && _doing == Doing.Nothing && !Tablet.HasMouse && GetViewport().GuiGetHoveredControl() is not null) Point(Away);
        _ring.Show(_at, _doing switch
        {
            Doing.Waiting when _age > RingShows && CanOrder => (float)((_age - RingShows) / (HoldTime - RingShows)),
            Doing.Ordering => 1,
            _ => 0,
        });
    }

    private void Pressed(int finger, Vector2 at)
    {
        _down[finger] = at;
        if (_down.Count == 2)
        {
            Cancel();
            (_doing, _list) = (Doing.Panning, null);
            (_middle, _apart) = Between();
            Gard.Open?.HoldMap(true);
        }
        if (_down.Count != 1) return;
        (_doing, _finger, _from, _at, _age, _leaves) = (Doing.Waiting, finger, at, at, 0, 0);
        Point(at);
    }

    private void Moved(int finger, Vector2 at)
    {
        if (!_down.ContainsKey(finger)) return;
        _down[finger] = at;
        if (_doing == Doing.Panning && _down.Count >= 2)
        {
            var (middle, apart) = Between();
            Gard.Open?.PinchMap(middle, middle - _middle, _apart > 1 ? apart / _apart : 1);
            (_middle, _apart) = (middle, apart);
        }
        if (finger != _finger) return;
        var by = at - _at;
        _at = at;
        if (_doing == Doing.Waiting && _from.DistanceTo(at) > Slip) StartDrag();
        else if (_doing == Doing.Scrolling) _list!.ScrollVertical -= Mathf.RoundToInt(by.Y);
        else if (_doing == Doing.Carrying) Point(at);
        else if (_doing == Doing.Dragging) Point(at, MouseButtonMask.Left);
        else if (_doing == Doing.Ordering) Point(at, MouseButtonMask.Right);
    }

    private void Lifted(int finger, Vector2 at, bool canceled)
    {
        if (!_down.Remove(finger)) return;
        if (_doing == Doing.Panning && _down.Count < 2)
        {
            Gard.Open?.HoldMap(false);
            _doing = Doing.Finished;
        }
        if (finger == _finger && _doing is not Doing.Finished and not Doing.Panning)
        {
            if (canceled) Cancel();
            else if (_doing is Doing.Waiting or Doing.Carrying)
            {
                Click(MouseButton.Left, true, _at);
                Click(MouseButton.Left, false, _at);
            }
            else if (_doing == Doing.Dragging) Click(MouseButton.Left, false, at);
            else if (_doing == Doing.Ordering) Click(MouseButton.Right, false, at);
            _doing = Doing.Finished;
            _leaves = Lingers;
        }
        if (_down.Count == 0) (_doing, _list) = (Doing.Nothing, null);
    }

    /// <summary>Fingret har glidit iväg innan det hann bli ett högerklick.</summary>
    private void StartDrag()
    {
        var under = GetViewport().GuiGetHoveredControl();
        if (under is null && Gard.Open is { Carries: true })
        {
            _doing = Doing.Carrying;
            Point(_at);
            return;
        }
        // En lista rullar. Ett reglage och rullisten själv drar man i.
        if (under is not Range)
            for (Node? n = under; n is not null; n = n.GetParent())
                if (n is ScrollContainer list && list.GetVScrollBar().Visible)
                {
                    (_doing, _list) = (Doing.Scrolling, list);
                    return;
                }
        _doing = Doing.Dragging;
        Click(MouseButton.Left, true, _from);
        Point(_at, MouseButtonMask.Left);
    }

    /// <summary>Fingret har legat still så länge att det är ett högerklick, eller på en knapp: ingenting mer än förklaringen.</summary>
    private void Held()
    {
        if (!CanOrder)
        {
            // Med ett verktyg i handen får man sikta hur länge man vill: ett högerklick hade lagt undan det.
            if (GetViewport().GuiGetHoveredControl() is not null) _doing = Doing.Looking;
            return;
        }
        _doing = Doing.Ordering;
        Click(MouseButton.Right, true, _at);
    }

    /// <summary>Kartan och minikartan tar emot order, när inget verktyg är valt.</summary>
    private bool CanOrder => Gard.Open is { HasTool: false } && GetViewport().GuiGetHoveredControl() is null or Minimap;

    /// <summary>Det påbörjade blir ingenting: ett finger till kom ner, eller så tog systemet över.</summary>
    private void Cancel()
    {
        // Musen utan knapp först: då glömmer kartan rutan och hållet, och att knappen släpps sedan betyder ingenting.
        Point(_at);
        if (_doing == Doing.Dragging) Click(MouseButton.Left, false, _at);
        if (_doing == Doing.Ordering) Click(MouseButton.Right, false, _at);
    }

    private (Vector2 Middle, float Apart) Between()
    {
        Vector2? first = null;
        foreach (var at in _down.Values)
        {
            if (first is not { } other) first = at;
            else return ((other + at) / 2, other.DistanceTo(at));
        }
        return (_middle, _apart);
    }

    // ---- Musen ----

    /// <summary>Märket på händelser som är gjorda av andra händelser. Musen själv har ett annat.</summary>
    private const int Made = -1;

    /// <summary>Utanför skärmen: ingen pekar.</summary>
    private static readonly Vector2 Away = new(-60, -60);

    private void Point(Vector2 at, MouseButtonMask held = 0)
    {
        at = GetViewport().GetFinalTransform() * at;
        Input.ParseInputEvent(new InputEventMouseMotion { Device = Made, Position = at, GlobalPosition = at, ButtonMask = held });
    }

    private void Click(MouseButton button, bool down, Vector2 at)
    {
        at = GetViewport().GetFinalTransform() * at;
        var mask = !down ? 0 : button == MouseButton.Left ? MouseButtonMask.Left : MouseButtonMask.Right;
        Input.ParseInputEvent(new InputEventMouseButton { Device = Made, ButtonIndex = button, Pressed = down, ButtonMask = mask, Position = at, GlobalPosition = at });
    }

    /// <summary>Ringen runt fingret, så stor att den syns utanför det. Den fylls medan man håller, och hel har ordern tagit.</summary>
    private sealed partial class Ring : Control
    {
        private const float Radius = 46;
        private float _full;

        public Ring() => MouseFilter = MouseFilterEnum.Ignore;

        public void Show(Vector2 at, float full)
        {
            Position = at;
            if (Mathf.IsEqualApprox(full, _full)) return;
            _full = full;
            QueueRedraw();
        }

        public override void _Draw()
        {
            if (_full <= 0) return;
            DrawArc(Vector2.Zero, Radius, 0, Mathf.Tau, 48, new Color(Style.PaperLight, 0.75f), 9, true);
            DrawArc(Vector2.Zero, Radius, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * Mathf.Min(_full, 1), 48, _full >= 1 ? Style.Red : Style.Ink, _full >= 1 ? 6 : 4, true);
        }
    }
}
