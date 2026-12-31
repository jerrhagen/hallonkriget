using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.Audio;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.View;
using Hallonkriget.Net;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Det på kartan som bara finns när flera spelar: namnet vid var och ens arméer, och platserna någon har pekat på. Den som
/// pekar behöver inte välja vad hen menar, för det säger platsen: hos en fiende är det anfall, på den egna marken hjälp, och
/// annars titta. Vad det blir står vid musen innan man klickar. De andra får en ring på kartan och på minikartan, ett ljud
/// och en rad i pratet som går att klicka på. Det man ser av den som delar gård med en står i MapMarks.Mates.cs.
/// </summary>
public sealed partial class MapMarks : Node2D, IStaysSharp
{
    private const double Seconds = 8;

    /// <summary>Grupper närmare varandra än så här, i enheter på skärmen, är en armé med ett namn.</summary>
    private const float Together = 260;

    private sealed class Shown
    {
        public required Mark Mark { get; init; }
        public double Age;
    }

    private readonly Hud _hud;
    private readonly NetMatch? _match;
    private readonly List<Shown> _marks = new();

    public MapMarks(Hud hud)
    {
        _hud = hud;
        _match = hud.Match as NetMatch;
        Name = "Marken";
        ZIndex = 51;
        Material = Daylight.Untouched;
        if (_match is not null) _match.Marked += Add;
        ListenToMates(true);
    }

    public override void _ExitTree()
    {
        if (_match is not null) _match.Marked -= Add;
        ListenToMates(false);
    }

    /// <summary>Platserna som någon pekar på just nu, i spelarens färg, för minikartan.</summary>
    public IEnumerable<(TilePoint Tile, Color Color, float Age)> Places => _marks.Select(m => (new TilePoint(m.Mark.X, m.Mark.Y), ColorOf(m.Mark), (float)m.Age));

    private Color ColorOf(int player) => Minimap.ColorOf(player, _hud.Me, _hud.State.Players.Count);

    /// <summary>Den som pekar är en plats vid bordet, och färgen är gårdens.</summary>
    private Color ColorOf(Mark mark) => ColorOf(_match!.FarmOf(mark.Player));

    // ---- Att peka ----

    public static string TextOf(MarkKind kind) => kind switch { MarkKind.Attack => "Anfall här", MarkKind.Help => "Hjälp här", _ => "Titta här" };

    /// <summary>Vad det betyder att peka där.</summary>
    public MarkKind KindAt(TilePoint tile, Vector2 world, bool onMinimap = false)
    {
        var s = _hud.State;
        int owner = ((onMinimap ? null : _hud.Tokens.PersonAt(world)) ?? _hud.World.PersonAt(world))?.Owner ?? (_hud.Tools.BuildingAt(tile)?.Owner ?? _hud.Eyes.Map.OwnerAt(tile));
        if (owner == GameMap.NoOwner) return MarkKind.Look;
        // Den som bara har någon på samma gård att peka för står redan där, så det finns ingen att kalla på.
        if (owner == _hud.Me) return SharesFarm && !s.Players.Any(p => s.AreTeammates(p.Id, _hud.Me)) ? MarkKind.Look : MarkKind.Help;
        return s.AreEnemies(owner, _hud.Me) ? MarkKind.Attack : MarkKind.Look;
    }

    public void Point(TilePoint tile, Vector2 world, bool onMinimap = false)
    {
        if (_hud.State.Map.Inside(tile)) _match?.Session.Point(KindAt(tile, world, onMinimap), tile.X, tile.Y);
    }

    private void Add(Mark mark)
    {
        var tile = new TilePoint(mark.X, mark.Y);
        if (!_hud.State.Map.Inside(tile)) return;
        // Den som pekar igen har ändrat sig.
        _marks.RemoveAll(m => m.Mark.Player == mark.Player);
        _marks.Add(new Shown { Mark = mark });
        int farm = _match!.FarmOf(mark.Player);
        NetGame.Talk.Point(_match.NameOf(mark.Player), _match.Replay.Colors.Count > farm ? _match.Replay.Colors[farm] : farm, $"{TextOf(mark.Kind)}.", tile);
        GameAudio.Instance?.Play(mark.Player == _match.LocalSeat ? "klick" : mark.Kind == MarkKind.Look ? "klart" : "varning");
    }

    // ---- Att rita ----

    public override void _Process(double delta)
    {
        foreach (var m in _marks) m.Age += delta;
        _marks.RemoveAll(m => m.Age > Seconds);
        if (SharesFarm)
        {
            AgeMates(delta);
            TellMates(delta);
        }
        QueueRedraw();
    }

    private float Pen(float width) => width / _hud.Camera.Zoom.X;

    public override void _Draw()
    {
        DrawNames();
        if (SharesFarm) DrawMates();
        foreach (var m in _marks)
        {
            var at = WorldView.TileCenter(new TilePoint(m.Mark.X, m.Mark.Y));
            float alpha = (float)Math.Min(1, (Seconds - m.Age) * 1.5);
            var color = new Color(ColorOf(m.Mark), alpha);
            DrawSetTransform(at, 0, new Vector2(1, 0.62f));
            // Två ringar som drar ihop sig mot platsen, en gång i sekunden.
            foreach (float phase in new[] { 0f, 0.5f })
            {
                float turn = (float)((m.Age + phase) % 1), radius = Pen(16 + 34 * (1 - turn));
                DrawArc(Vector2.Zero, radius, 0, Mathf.Tau, 40, new Color(Style.PaperLight, alpha * turn), Pen(7), true);
                DrawArc(Vector2.Zero, radius, 0, Mathf.Tau, 40, new Color(color, alpha * turn), Pen(4), true);
            }
            DrawSetTransform(Vector2.Zero);
            Label(at - new Vector2(0, Pen(48)), $"{_match!.NameOf(m.Mark.Player)}: {TextOf(m.Mark.Kind).ToLowerInvariant()}", color, Style.TextSize, alpha);
        }
    }

    /// <summary>
    /// Namnet vid de andras arméer, ovanför den största gruppens flagga. Grupper som står tillsammans har ett namn, och ju längre
    /// ut man har zoomat desto fler är det. Gubbarna och deras gäng räknas inte.
    /// </summary>
    private void DrawNames()
    {
        if (_hud.NameOf(0) is null) return;
        var armies = new List<(byte Owner, Vector2 At, int Group)>();
        foreach (var g in _hud.State.Groups.Where(g => g.Owner != _hud.Me && !g.IsEmpty && !_hud.Data.Units[g.Unit].Household).OrderByDescending(g => g.Members.Count).ThenBy(g => g.Id))
        {
            if (_hud.World.PositionOf(g.Members[0]) is not { } feet || armies.Any(a => a.Owner == g.Owner && a.At.DistanceTo(feet) < Pen(Together))) continue;
            armies.Add((g.Owner, feet, g.Id));
        }
        foreach (var (owner, at, group) in armies)
            Label(_hud.Tokens.TopOf(group) is { } top ? _hud.GroundAt(top - new Vector2(0, 16)) : at - new Vector2(0, 92 + Pen(12)), _hud.Called(owner), ColorOf(owner), Style.SmallSize, 1);
    }

    /// <summary>En papperslapp med ett streck i spelarens färg, lika stor hur man än har zoomat. at är mitten av underkanten.</summary>
    private void Label(Vector2 at, string text, Color color, int size, float alpha)
    {
        var font = Style.FontOf("");
        var room = font.GetStringSize(text, HorizontalAlignment.Left, -1, size);
        DrawSetTransform(at, 0, Vector2.One * Pen(1));
        var box = new Rect2(-room.X / 2 - 8, -size - 10, room.X + 16, size + 10);
        DrawRect(box, new Color(Style.PaperLight, 0.92f * alpha));
        DrawRect(new Rect2(box.Position.X, box.End.Y - 3, box.Size.X, 3), color);
        DrawString(font, new Vector2(-room.X / 2, -8), text, HorizontalAlignment.Left, -1, size, new Color(Style.Ink, alpha));
        DrawSetTransform(Vector2.Zero);
    }
}
