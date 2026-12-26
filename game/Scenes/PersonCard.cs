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
/// </summary>
public sealed class PersonCard
{
    /// <summary>Sekunder: musen är på väg så länge, och kortet läggs fram på så kort tid.</summary>
    private const double Glides = 1.0, Lays = 0.22;

    private readonly double _at;
    private Pekare? _pointer;
    private bool _clicked;

    public PersonCard(double at) => _at = at;

    public void Show(Node stage, Gard farm, Person person, double clock, double delta)
    {
        if (farm.GetChildren().OfType<Hud>().FirstOrDefault() is not { } hud || hud.GetNodeOrNull<Control>("Rot") is not { } root) return;
        var screen = root.GetViewportRect().Size;
        bool upright = screen.Y > screen.X;
        float big = upright ? 3.1f : 1.75f;
        if (_pointer is null)
        {
            stage.AddChild(_pointer = new Pekare { Name = "Pekare", Scale = Vector2.One * big * 0.85f });
            _pointer.Start(new Vector2(screen.X * 0.80f, screen.Y * 0.86f) / _pointer.Scale);
        }
        var seen = farm.World.PersonPoint(person) is { } point ? (point - farm.Camera.Position) * farm.Camera.Zoom + screen / 2 : screen / 2;
        if (!_clicked && clock >= _at - Glides) _pointer.Goto(seen / _pointer.Scale);
        if (!_clicked && clock >= _at)
        {
            _clicked = true;
            _pointer.Click(seen / _pointer.Scale);
            hud.SelectPerson(person.Id);
        }
        // Undan igen, så att hen syns.
        if (_clicked && clock > _at + 0.7) _pointer.Goto((seen + new Vector2(70, 80) * big) / _pointer.Scale);

        hud.Visible = _clicked;
        foreach (var part in root.GetChildren().OfType<Control>()) part.Visible = part.Name == "Panel";
        var panel = root.GetNode<PanelContainer>("Panel");
        if (!_clicked || Page(panel) is not { } page) return;
        // Flikarna överst hör till resten av gränssnittet.
        panel.GetChild(0).GetChild<Control>(0).Visible = false;
        var frame = panel.GetThemeStylebox("panel");
        float high = page.GetCombinedMinimumSize().Y + frame.GetMargin(Side.Top) + frame.GetMargin(Side.Bottom);
        float laid = Mathf.SmoothStep(0, 1, (float)Mathf.Clamp((clock - _at) / Lays, 0, 1));
        panel.AnchorBottom = 0;
        panel.Size = new Vector2(Hud.PanelWidth, high);
        panel.PivotOffset = panel.Size / 2;
        panel.Scale = Vector2.One * big * Mathf.Lerp(0.9f, 1, laid);
        panel.Modulate = new Color(1, 1, 1, laid);
        // Till vänster om hen, och på höjden ovanför.
        var middle = upright ? new Vector2(screen.X / 2, screen.Y * 0.25f) : new Vector2(screen.X * 0.245f, screen.Y * 0.42f);
        panel.Position = middle - panel.PivotOffset;
    }

    private static PersonPage? Page(Node under) =>
        under.GetChildren().Select(child => child as PersonPage ?? Page(child)).FirstOrDefault(found => found is not null);
}
