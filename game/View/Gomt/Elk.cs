using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>
/// Älgen. I drygt hälften av matcherna kommer den ut ur skogen, går lugnt tvärs över kartan och in i skogen på andra sidan.
/// Pågår det en strid går den genom den: alla stannar och tittar tills den har gått förbi. Den som klickar på den blir sedd.
/// </summary>
public sealed class ElkSecret : Secret
{
    /// <summary>Figuren är ritad i 0,82 av djurens skala, för att hornen ska få plats i arket.</summary>
    private const float Size = PersonView.FigureScale / 0.82f, Speed = 74;

    /// <summary>Så många ska slåss för att det ska vara värt att gå dit, och så länge väntar den på att de ska börja.</summary>
    private const int Fight = 6, Waits = 9 * Minute;

    /// <summary>Hur nära den ska vara för att den som står stilla ska titta, och för att den som slåss ska sluta med det.</summary>
    private const float Seen = 3.4f * T, Stops = 1.9f * T;

    private readonly int _from;
    private bool _done, _inFight, _told;
    private SecretDoll? _elk;
    private Trail? _way;
    private float _at, _stands, _looks, _middle, _watched, _age;

    public ElkSecret(Secrets all) : base(all)
    {
        var random = all.Dice(15);
        _from = (int)(random.Range(10, 34) * Minute);
        _done = !random.Chance(0.6f) || Now > _from + Waits;
    }

    public override string Name => "algen";

    public override void Tick()
    {
        if (_elk is { } elk)
        {
            if (All.View.HasPoint(elk.Position)) _watched += 1f / Second;
            if (_watched > 3 && All.Match.Memory.ElkAt is null) All.Match.Memory.ElkAt = Now;
            return;
        }
        if (_done || Now < _from || Now % Second != 0) return;
        var fight = FightNow();
        if (fight is null && Now < _from + Waits) return;
        _done = Walk(fight ?? WorldView.TileAt(All.View.GetCenter()), fight is not null);
    }

    /// <summary>Där det slåss som mest, eller null.</summary>
    private TilePoint? FightNow()
    {
        var fighters = State.People.Where(p => p.CombatTicks > 0 && p.Unit >= 0 && !p.Inside).Select(p => p.Tile).ToList();
        if (fighters.Count < Fight) return null;
        fighters.Sort((a, b) => a.X != b.X ? a.X - b.X : a.Y - b.Y);
        return fighters[fighters.Count / 2];
    }

    /// <summary>Ut ur skogen på ena sidan, förbi via och in i skogen på den andra.</summary>
    private bool Walk(TilePoint via, bool fight, int nearest = 13)
    {
        var random = All.Dice(16 + Now);
        if (Mascots.NearestFree(Map, via, 6) is not { } middle) return false;
        List<(TilePoint Tile, float Angle, int Far)> edges = new();
        foreach (var p in Map.AllTiles())
        {
            int far = Math.Max(Math.Abs(p.X - middle.X), Math.Abs(p.Y - middle.Y));
            if (far < nearest || !Map.IsWalkable(p, MoveClass.Foot)) continue;
            bool border = p.X == 0 || p.Y == 0 || p.X == Map.Width - 1 || p.Y == Map.Height - 1;
            if (Map.TerrainAt(p) == Terrain.Forest || border) edges.Add((p, Mathf.Atan2(p.Y - middle.Y, p.X - middle.X), far));
        }
        // In kommer den från det som är någorlunda nära, och ut går den så långt det är.
        var starts = edges.Where(e => e.Far <= edges.Min(n => n.Far) + 12).ToList();
        for (int i = 0; i < 24 && edges.Count > 1; i++)
        {
            var start = starts[(int)(random.Next() * starts.Count)];
            // Mitt emot, ungefär
            var end = edges.OrderBy(e => Mathf.Abs(Mathf.AngleDifference(e.Angle, start.Angle + Mathf.Pi)) * 10 + e.Far * 0.06f + random.Next() * 4).First();
            // Mest åt sidan: den är ritad från sidan.
            if (Mathf.Abs(start.Tile.X - end.Tile.X) < 1.3f * Mathf.Abs(start.Tile.Y - end.Tile.Y) || All.Way(start.Tile, middle, end.Tile) is not { } line) continue;
            _way = new Trail(line);
            _middle = _way.Nearest(WorldView.TileCenter(middle));
            (_at, _stands, _looks, _inFight, _told, _watched, _age) = (0, 0, 0, fight, false, 0, 0);
            _elk = new SecretDoll("alg", Size) { Position = line[0] };
            World.Objects.AddChild(_elk);
            return true;
        }
        return false;
    }

    public override void Show(float seconds)
    {
        if (_elk is not { } elk || _way is not { } way || seconds <= 0) return;
        _age += seconds;
        elk.Visible = All.View.Grow(2 * T).HasPoint(elk.Position);
        elk.Doll.OnScreen = elk.Visible;
        // Mitt på vägen stannar den och ser efter vad det är för folk
        if (!_told && _at >= _middle)
        {
            _told = true;
            (_stands, _looks) = (6.5f, 3.6f);
            if (_inFight) All.Report(All.Texts.Say("alg_i_strid").Replace("{tid}", All.ClockNow).Replace("{plats}", Ui.NarratorLines.PlaceOf(State, WorldView.TileAt(elk.Position), All.Match.LocalPlayer)), WorldView.TileAt(elk.Position), aloud: true);
            else All.Report(All.Texts.Say("loggen.alg"), WorldView.TileAt(elk.Position));
        }
        _looks -= seconds;
        elk.Doll.SetFigure(_looks > 0 ? "alg_tittar" : "alg");
        if (_stands > 0)
        {
            _stands -= seconds;
            elk.MoveTo(way.At(_at), seconds, null, _looks <= 0 && _stands > 1 ? "ata" : "vila");
        }
        else
        {
            _at += Speed * seconds;
            elk.Doll.Face(new Vector2(way.Heading(_at).X, 0));
            elk.MoveTo(way.At(_at), seconds, "ga");
        }
        // Ur skogen och in i den
        elk.Modulate = new Color(1, 1, 1, Mathf.Clamp(Mathf.Min(_age, (way.Length - _at) / Speed) / 1.5f, 0, 1));
        if (_at < way.Length) return;
        elk.QueueFree();
        _elk = null;
    }

    private bool IsUnder(Vector2 at) => _elk is { Visible: true } elk && new Rect2(elk.Position + new Vector2(-46, -98), new Vector2(92, 100)).HasPoint(at);

    public override void Click(Vector2 at)
    {
        if (!IsUnder(at)) return;
        (_stands, _looks) = (Mathf.Max(_stands, 2.6f), 2.6f);
    }

    public override string? HintAt(Vector2 at) => IsUnder(at) ? _looks > 0 ? "alg_tittar" : "alg" : null;

    public override Sight? SightFrom(Vector2 from, bool fights) => _elk is { } elk && elk.Position.DistanceTo(from) < (fights ? Stops : Seen) ? new Sight(elk.Position, false) : null;

    public override void Force()
    {
        _elk?.QueueFree();
        _elk = null;
        var fight = FightNow();
        int reach = (int)(All.View.Size.X / 2 / T) + 2;
        for (int near = Mathf.Min(8, reach); near > 2; near -= 2)
            if (Walk(fight ?? WorldView.TileAt(All.View.GetCenter()), fight is not null, near))
            {
                // Redan vid bildens kant
                (_at, _age) = (Mathf.Max(0, _middle - All.View.Size.X * 0.42f), 2);
                return;
            }
    }
}
