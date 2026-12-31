using System.Collections.Generic;
using Godot;
using Hallonkriget.Game.Ui;

namespace Hallonkriget.Game;

/// <summary>
/// Fingrarna på en surfplatta. Här avgörs vilket grepp det är.
///
/// På kartan: ett tryck väljer eller ger en order. Ett finger som dras flyttar kartan, två fingrar flyttar och zoomar den. Håller
/// man fingret stilla tills ringen är hel är det något annat: med en vald grupp drar man sedan ut åt vilket håll den ska stå, och
/// utan någon vald drar man en ruta runt flera grupper, eller ser vad det är man pekar på. Med stigen, gruset, gärdsgården eller
/// kofoten i handen drar ett finger dem, och ett hus som ska ställas ut flyttar man genom att ta tag i det. Vad greppen gör står
/// i Ui/MapTools.Fingers.cs.
///
/// I gränssnittet blir fingret en mus: ett tryck är vänsterklick, och det man tryckte på förklarar sig en stund efteråt. Håll kvar
/// på en knapp visar vad den är och vad mer som går att göra med den (Ui/Card.cs), och på minikartan är det en order. En lista rullar när man drar i den.
///
/// En riktig mus går inte hit: den har egna händelser. Vad som återstår står i docs/surfplatta.md.
/// </summary>
public sealed partial class Fingers : CanvasLayer
{
    /// <summary>Så länge ska fingret ligga still för att det ska vara ett långt tryck, och efter så lång tid börjar ringen synas.</summary>
    private const double HoldTime = 0.4, RingShows = 0.12;

    /// <summary>Så långt får fingret glida och ändå vara ett tryck, i gränssnittets enheter. Ett finger är inte så stilla som en mus.</summary>
    private static readonly float Slip = Phone.IsOn ? 16 : 12;

    /// <summary>Så långt ska musen flyttas innan den tar över efter fingrarna.</summary>
    private const float MouseWakes = 20;

    /// <summary>Så länge står rutan med förklaringen kvar efter ett tryck, och raden vid det man pekade på på kartan.</summary>
    private const double Lingers = 4, LingersOnMap = 2.5;

    /// <summary>Så nära kanten rullar kartan medan man drar något över den, och så lång tid tar det att lyfta ett hus.</summary>
    private const float Border = 46, LiftTime = 0.15f;

    private enum Doing
    {
        Nothing, Waiting, Finished,
        // Två fingrar, var som helst
        Pinching,
        // På kartan
        Panning, Drawing, Carrying, Aiming, Looking, Boxing,
        // I gränssnittet
        Dragging, Scrolling, Reading, Ordering,
    }

    private readonly Dictionary<int, Vector2> _down = new();
    private readonly Queue<InputEvent> _events = new();
    private readonly Ring _ring = new();
    private readonly TouchNote _note = new();
    private Doing _doing;
    private int _finger;
    private Vector2 _from, _at;
    private double _age, _leaves;
    private ScrollContainer? _list;

    // Där musen låg när den började röra sig, efter det senaste fingret.
    private Vector2? _mouseFrom;

    // Musens knappar som trycktes medan ett finger låg nere, och därför inte har nått spelet.
    private MouseButtonMask _ignored;

    /// <summary>Trycket lade undan rutan som stod kvar, och ska inte också ge en order på kartan under den.</summary>
    private bool _putAway;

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
        AddChild(_note);
    }

    public override void _Input(InputEvent e)
    {
        if (e is InputEventMouse mouse && e.Device != Made)
        {
            if (MouseIsFinger)
            {
                // Hjulet zoomar som vanligt: två fingrar går inte att låtsas med en mus.
                if (mouse is InputEventMouseButton { ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown }) return;
                if (AsFinger(mouse) is { } touch) _events.Enqueue(touch);
                GetViewport().SetInputAsHandled();
                return;
            }
            if (Ignores(mouse))
            {
                GetViewport().SetInputAsHandled();
                return;
            }
            TakeMouse(mouse);
        }
        if (e is not (InputEventScreenTouch or InputEventScreenDrag)) return;
        (Tablet.HasMouse, _mouseFrom) = (false, null);
        _events.Enqueue(e);
        GetViewport().SetInputAsHandled();
    }

    /// <summary>--mus-som-finger: på en dator, med --telefon eller --surfplatta, är musens vänsterknapp ett finger (docs/surfplatta.md).</summary>
    private static readonly bool MouseIsFinger = Arguments.Parse().ContainsKey("mus-som-finger");

    private static InputEvent? AsFinger(InputEventMouse mouse) => mouse switch
    {
        InputEventMouseButton { ButtonIndex: MouseButton.Left } button => new InputEventScreenTouch { Position = button.Position, Pressed = button.Pressed },
        InputEventMouseMotion motion when (motion.ButtonMask & MouseButtonMask.Left) != 0 => new InputEventScreenDrag { Position = motion.Position, Relative = motion.Relative },
        _ => null,
    };

    /// <summary>
    /// Musen tas i bruk när den klickar, rullar eller flyttas en bit. En mus som ligger på bordet och darrar när någon trycker på plattan
    /// får inte byta styrning mitt i en strid.
    /// </summary>
    private void TakeMouse(InputEventMouse mouse)
    {
        if (Tablet.HasMouse) return;
        _mouseFrom ??= mouse.Position;
        if (mouse is not InputEventMouseButton && _mouseFrom.Value.DistanceTo(mouse.Position) < MouseWakes) return;
        Tablet.HasMouse = true;
        _note.Hide();
    }

    /// <summary>
    /// Så länge ett finger ligger nere är det fingret som gäller. Fingret och musen har samma knappar för gränssnittet, och trycker båda
    /// på höger samtidigt tappar motorn bort vad som hölls: nästa klick på kartan får spelet att krascha.
    /// </summary>
    private bool Ignores(InputEventMouse mouse)
    {
        if (mouse is not InputEventMouseButton button) return _down.Count > 0;
        var key = (MouseButtonMask)(1L << ((int)button.ButtonIndex - 1));
        // Släppet hör till sitt tryck, också när fingret hinner lyftas emellan.
        bool ignores = button.Pressed ? _down.Count > 0 : (_ignored & key) != 0;
        _ignored = button.Pressed && ignores ? _ignored | key : _ignored & ~key;
        return ignores;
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
        KeepDragging();
        if (_leaves > 0 && (_leaves -= delta) <= 0 && _doing == Doing.Nothing && !Tablet.HasMouse)
        {
            if (Gard.Open is { } farm) farm.Tools.IsPointing = false;
            if (Hovered is not null) Point(Away);
        }
        _ring.Show(_at, _doing switch
        {
            Doing.Waiting when _age > RingShows && CanHold => (float)((_age - RingShows) / (HoldTime - RingShows)),
            Doing.Ordering or Doing.Aiming or Doing.Looking => 1,
            _ => 0,
        }, _doing is Doing.Ordering or Doing.Aiming);
    }

    private Control? Hovered => GetViewport().GuiGetHoveredControl();

    /// <summary>Gården, när fingret ligger på kartan och inte på något i gränssnittet.</summary>
    private Gard? Farm => Hovered is null && Gard.Open is { TakesFingers: true } farm ? farm : null;

    private void Pressed(int finger, Vector2 at)
    {
        // Kommer samma finger ner igen har släppet tappats bort. Utan det tror gränssnittet att knappen hålls nere, och varje tryck efter
        // det går till det som hölls.
        if (_down.ContainsKey(finger)) Lifted(finger, at, true);
        _down[finger] = at;
        if (_down.Count == 2)
        {
            Cancel();
            (_doing, _list) = (Doing.Pinching, null);
            (_middle, _apart) = Between();
            Gard.Open?.HoldMap(true);
            Gard.Open?.TouchMap();
        }
        // En handlov som tar i är ett finger till, och då är mitten en annan.
        else if (_doing == Doing.Pinching) (_middle, _apart) = Between();
        if (_down.Count != 1) return;
        (_doing, _finger, _from, _at, _age, _leaves) = (Doing.Waiting, finger, at, at, 0, 0);
        _putAway = false;
        _note.Hide();
        if (Gard.Open is { } farm)
        {
            farm.StopMap();
            farm.Tools.IsPointing = false;
            // Rutan om huset man har valt i byggfliken går undan först när fingret visar sig ligga på kartan.
            if (farm.Card.IsHeld && !farm.Card.IsKept && !farm.Card.GetGlobalRect().HasPoint(at))
            {
                farm.Card.PutAway();
                _putAway = true;
            }
        }
        Point(at);
    }

    private void Moved(int finger, Vector2 at)
    {
        if (!_down.ContainsKey(finger)) return;
        _down[finger] = at;
        if (_doing == Doing.Pinching && _down.Count >= 2)
        {
            var (middle, apart) = Between();
            Gard.Open?.PinchMap(middle, middle - _middle, _apart > 1 ? apart / _apart : 1);
            (_middle, _apart) = (middle, apart);
        }
        if (finger != _finger) return;
        var by = at - _at;
        _at = at;
        if (_doing is Doing.Waiting or Doing.Looking && _from.DistanceTo(at) > Slip) StartDrag();
        else if (_doing == Doing.Panning) Gard.Open?.PinchMap(at, by, 1);
        else if (_doing == Doing.Scrolling) _list!.ScrollVertical -= Mathf.RoundToInt(by.Y);
        else if (_doing == Doing.Dragging) Point(at, MouseButtonMask.Left);
        else if (_doing == Doing.Ordering) Point(at, MouseButtonMask.Right);
        else if (_doing == Doing.Aiming && Gard.Open is { } farm) farm.Tools.MouseMoved(farm.GroundAt(at), MouseButtonMask.Right);
    }

    private void Lifted(int finger, Vector2 at, bool canceled)
    {
        if (!_down.Remove(finger)) return;
        if (_doing == Doing.Pinching && _down.Count < 2)
        {
            // Fingret som ligger kvar fortsätter att flytta kartan, som på andra kartor.
            foreach (var (left, there) in _down) (_doing, _finger, _at) = (Doing.Panning, left, there);
            return;
        }
        if (_doing == Doing.Pinching) (_middle, _apart) = Between();
        if (finger == _finger && _doing is not Doing.Finished and not Doing.Pinching)
        {
            if (canceled) Cancel();
            else Release(at);
            _doing = Doing.Finished;
        }
        if (_down.Count == 0) (_doing, _list) = (Doing.Nothing, null);
    }

    /// <summary>Fingret släpper det som det höll på med.</summary>
    private void Release(Vector2 at)
    {
        _leaves = Lingers;
        if (_doing == Doing.Waiting && Farm is { } map)
        {
            // Där fingret kom ner: det rullar lite när man lyfter det.
            if (!_putAway) map.Tap(_from);
            _leaves = LingersOnMap;
            return;
        }
        if (_doing == Doing.Waiting)
        {
            // Ett tryck på en rad utan knapp gör ingenting, så det får förklara vad raden är.
            if (Hovered is not (BaseButton or Range or LineEdit or TextEdit)) _note.Show(TouchNote.TextFor(Hovered), _at);
            Click(MouseButton.Left, true, _at);
            Click(MouseButton.Left, false, _at);
        }
        else if (_doing == Doing.Dragging) Click(MouseButton.Left, false, at);
        else if (_doing == Doing.Ordering) Click(MouseButton.Right, false, at);
        if (Gard.Open is not { } farm) return;
        var tools = farm.Tools;
        // Ordern blir kvar på kartan en stund, men det fingret pekade på gör det bara när man ville se det.
        if (_doing is Doing.Drawing or Doing.Boxing or Doing.Aiming or Doing.Carrying) tools.IsPointing = false;
        if (_doing == Doing.Looking) _leaves = LingersOnMap;
        if (_doing == Doing.Panning) farm.HoldMap(false);
        if (_doing == Doing.Drawing)
        {
            tools.Left(false, farm.GroundAt(at), false);
            tools.EndStroke();
        }
        if (_doing == Doing.Boxing) tools.Left(false, farm.GroundAt(at), false);
        if (_doing == Doing.Aiming) tools.Right(false, farm.GroundAt(at), false);
        Rest(farm);
    }

    /// <summary>Fingret har glidit iväg.</summary>
    private void StartDrag()
    {
        if (Farm is { } farm)
        {
            StartOnMap(farm);
            return;
        }
        // Lapparna och rådgivaren över kartan har inget att dra i: ett tryck är deras, men ett drag är kartans.
        if (Gard.Open is { TakesFingers: true } open && IsOnNote(Hovered))
        {
            Point(Away);
            StartOnMap(open);
            return;
        }
        // En lista rullar. Ett reglage och rullisten själv drar man i.
        if (Hovered is not Range)
            for (Node? n = Hovered; n is not null; n = n.GetParent())
                if (n is ScrollContainer list && list.GetVScrollBar().Visible)
                {
                    (_doing, _list) = (Doing.Scrolling, list);
                    // Det som rullar in under fingret är inget man pekar på, så rutan om det ska inte upp.
                    Point(Away);
                    return;
                }
        _doing = Doing.Dragging;
        Click(MouseButton.Left, true, _from);
        Point(_at, MouseButtonMask.Left);
    }

    private static bool IsOnNote(Node? at)
    {
        for (; at is not null; at = at.GetParent())
            if (at is ThicketNote or GoalNote or PlayersNote or Narrator or AlarmBar or AdvisorCorner) return true;
        return false;
    }

    private void StartOnMap(Gard farm)
    {
        var tools = farm.Tools;
        var from = farm.GroundAt(_from);
        farm.TouchMap();
        if (_doing == Doing.Looking && CanBox(farm))
        {
            _doing = Doing.Boxing;
            tools.Left(true, from, false);
        }
        else if (tools.Draws)
        {
            _doing = Doing.Drawing;
            tools.PointAt(from);
            tools.BeginStroke();
            tools.Left(true, from, false);
        }
        else if (tools.HasHouse && tools.IsOnHouse(from))
        {
            (_doing, _age) = (Doing.Carrying, 0);
            tools.TakeHouse(from);
            if (farm.Hand is { } hand) hand.IsCarrying = true;
        }
        else
        {
            _doing = Doing.Panning;
            tools.IsPointing = false;
            farm.HoldMap(true);
            farm.PinchMap(_at, _at - _from, 1);
        }
    }

    /// <summary>
    /// Det som dras över kartan följer fingret också när det är kartan som rör sig. Vid kanten rullar den, för ett finger som drar
    /// en stig kan inte flytta kartan samtidigt.
    /// </summary>
    private void KeepDragging()
    {
        if (Gard.Open is not { } farm) return;
        farm.FingerPush = Vector2.Zero;
        if (_doing is not (Doing.Drawing or Doing.Boxing or Doing.Carrying)) return;
        var at = farm.GroundAt(_at);
        if (_doing == Doing.Carrying) farm.Tools.CarryHouse(at, Mathf.Min(1, (float)_age / LiftTime));
        else farm.Tools.MouseMoved(at, MouseButtonMask.Left);
        var screen = GetViewport().GetVisibleRect().Size;
        float Push(float place, float least, float most) => place < least + Border ? -Mathf.Min(1, (least + Border - place) / Border) : place > most - Border ? Mathf.Min(1, (place - most + Border) / Border) : 0;
        farm.FingerPush = new Vector2(Push(_at.X, Hud.MapLeft, screen.X), Push(_at.Y, 0, screen.Y)) * 0.6f;
    }

    /// <summary>Fingret har legat still så länge att det är ett långt tryck.</summary>
    private void Held()
    {
        if (Farm is { } farm)
        {
            // Med ett verktyg i handen får man sikta hur länge man vill.
            if (!CanHold) return;
            var at = farm.GroundAt(_from);
            _doing = farm.Tools.HasSomeoneToOrder ? Doing.Aiming : Doing.Looking;
            if (_doing == Doing.Aiming) farm.Tools.Right(true, at, false);
            else farm.Tools.PointAt(at);
            return;
        }
        if (Hovered is Minimap && CanHold)
        {
            _doing = Doing.Ordering;
            Click(MouseButton.Right, true, _at);
        }
        else if (Hovered is { } what)
        {
            _doing = Doing.Reading;
            _note.Show(TouchNote.TextFor(what), _at);
            // Rutan stannar när man lyfter fingret. Det som ligger inne i en knapp, som en bild, talar för knappen.
            for (Control? c = what; Gard.Open is { } open && c is not null; c = c.GetParent() as Control)
                if (open.Card.Hold(c))
                {
                    open.Card.TimesHeld++;
                    break;
                }
        }
    }

    /// <summary>Betyder det något att hålla kvar fingret här? På kartan och minikartan, när inget verktyg är valt.</summary>
    private bool CanHold => Gard.Open is { TakesFingers: true, Tools.Current: MapTools.Tool.None } && Hovered is null or Minimap;

    private static bool CanBox(Gard farm) => farm.Tools.HasGroups;

    /// <summary>Det påbörjade blir ingenting: ett finger till kom ner, eller så tog systemet över.</summary>
    private void Cancel()
    {
        // Musen utan knapp först: då glömmer minikartan och reglagen vad de höll i.
        Point(_at);
        if (_doing == Doing.Dragging) Click(MouseButton.Left, false, _at);
        if (_doing == Doing.Ordering) Click(MouseButton.Right, false, _at);
        if (Gard.Open is not { } farm) return;
        farm.Tools.IsPointing = false;
        if (_doing == Doing.Panning) farm.HoldMap(false);
        farm.Tools.LetGo();
        if (_doing == Doing.Drawing)
        {
            farm.Tools.EndStroke();
            // Två fingrar som skulle flytta kartan kommer aldrig ner precis samtidigt.
            if (_age < 0.35) farm.Tools.Undo();
        }
        Rest(farm);
    }

    private static void Rest(Gard farm)
    {
        farm.FingerPush = Vector2.Zero;
        if (farm.Hand is { } hand) hand.IsCarrying = false;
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
    public const int Made = -1;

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

    /// <summary>Ringen runt fingret, så stor att den syns utanför det. Den fylls medan man håller, och är röd när det blir en order.</summary>
    private sealed partial class Ring : Control
    {
        private const float Radius = 46;
        private float _full;
        private bool _order;

        public Ring() => MouseFilter = MouseFilterEnum.Ignore;

        public void Show(Vector2 at, float full, bool order)
        {
            Position = at;
            if (Mathf.IsEqualApprox(full, _full) && order == _order) return;
            (_full, _order) = (full, order);
            QueueRedraw();
        }

        public override void _Draw()
        {
            if (_full <= 0) return;
            DrawArc(Vector2.Zero, Radius, 0, Mathf.Tau, 48, new Color(Style.PaperLight, 0.75f), 9, true);
            DrawArc(Vector2.Zero, Radius, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * Mathf.Min(_full, 1), 48, _order ? Style.Red : Style.Ink, _full >= 1 ? 6 : 4, true);
        }
    }
}
