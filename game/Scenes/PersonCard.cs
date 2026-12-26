using System.Linq;
using Godot;
using Hallonkriget.Game.Ui;
using Hallonkriget.Game.View;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game;

/// <summary>
/// Bara personens sida ur gränssnittet, för tagningen där någon klickar på en pyssling och får veta vad hen heter (Filmning, --film=person).
/// Musen glider till hen och klickar, hen svarar, och sidan läggs fram som ett kort bredvid. Det är spelets egen sida (Ui/PersonPage.cs)
/// i sin egen panel, bara flyttad och förstorad så att den går att läsa på en telefon. Allt annat i gränssnittet är släckt.
/// Fler klick (--klick=1.1;3.4) är på andra som syns just då, helst någon med ett annat yrke.
/// </summary>
public sealed class PersonCard
{
    /// <summary>Sekunder: musen är på väg så länge, och kortet läggs fram på så kort tid.</summary>
    private const double Glides = 1.0, Lays = 0.22;

    private readonly double[] _at;
    private Pekare? _pointer;
    private int _clicks;
    private Person? _next, _shown;

    public PersonCard(double[] at) => _at = at;

    public void Show(Node stage, Gard farm, Person person, double clock, double delta)
    {
        if (farm.GetChildren().OfType<Hud>().FirstOrDefault() is not { } hud || hud.GetNodeOrNull<Control>("Rot") is not { } root) return;
        var screen = root.GetViewportRect().Size;
        bool upright = screen.Y > screen.X;
        float big = upright ? 3.1f : 1.6f;
        if (_pointer is null)
        {
            stage.AddChild(_pointer = new Pekare { Name = "Pekare", Scale = Vector2.One * big * 0.85f });
            _pointer.Start(new Vector2(screen.X * 0.80f, screen.Y * 0.86f) / _pointer.Scale);
        }
        Vector2 Seen(Person p) => farm.World.PersonPoint(p) is { } point ? (point - farm.Camera.Position) * farm.Camera.Zoom + screen / 2 : screen / 2;
        if (_clicks < _at.Length && clock >= _at[_clicks] - Glides)
        {
            // Den första är motivet. De andra väljs när musen ska dit, bland dem som inte är bakom kortet eller skylten.
            _next ??= _clicks == 0 ? person : farm.Match.State.People
                .Where(p => p != person && p.Owner == person.Owner && p.Unit < 0 && farm.World.PersonPoint(p) is not null && Free(Seen(p) / screen, upright))
                .MinBy(p => Seen(p).DistanceTo(Seen(person)) / screen.X + (p.Role == person.Role ? 1 : 0)) ?? person;
            _pointer.Goto(Seen(_next) / _pointer.Scale);
            if (clock >= _at[_clicks])
            {
                _pointer.Click(Seen(_next) / _pointer.Scale);
                hud.SelectPerson(_next.Id);
                (_shown, _next) = (_next, null);
                _clicks++;
            }
        }
        // Undan igen, så att hen syns.
        else if (_shown is not null && clock > _at[_clicks - 1] + 0.7) _pointer.Goto((Seen(_shown) + new Vector2(70, 80) * big) / _pointer.Scale);

        bool clicked = _clicks > 0;
        hud.Visible = clicked;
        foreach (var part in root.GetChildren().OfType<Control>()) part.Visible = part.Name == "Panel";
        var panel = root.GetNode<PanelContainer>("Panel");
        if (!clicked || Page(panel) is not { } page) return;
        // Flikarna överst hör till resten av gränssnittet.
        panel.GetChild(0).GetChild<Control>(0).Visible = false;
        var frame = panel.GetThemeStylebox("panel");
        float high = page.GetCombinedMinimumSize().Y + frame.GetMargin(Side.Top) + frame.GetMargin(Side.Bottom);
        float laid = Mathf.SmoothStep(0, 1, (float)Mathf.Clamp((clock - _at[_clicks - 1]) / Lays, 0, 1));
        panel.AnchorBottom = 0;
        panel.Size = new Vector2(Hud.PanelWidth, high);
        panel.PivotOffset = panel.Size / 2;
        panel.Scale = Vector2.One * big * Mathf.Lerp(0.9f, 1, laid);
        panel.Modulate = new Color(1, 1, 1, _clicks > 1 ? 1 : laid);
        // Till vänster om hen, och på höjden ovanför.
        var middle = upright ? new Vector2(screen.X / 2, screen.Y * 0.25f) : new Vector2(screen.X * 0.245f, screen.Y * 0.42f);
        panel.Position = middle - panel.PivotOffset;
    }

    /// <summary>Syns den som står här, i delar av bilden, bredvid kortet och ovanför skylten?</summary>
    private static bool Free(Vector2 at, bool upright) =>
        upright ? at.X is > 0.15f and < 0.85f && at.Y is > 0.48f and < 0.72f : at.X is > 0.5f and < 0.88f && at.Y is > 0.15f and < 0.76f;

    private static PersonPage? Page(Node under) =>
        under.GetChildren().Select(child => child as PersonPage ?? Page(child)).FirstOrDefault(found => found is not null);
}
