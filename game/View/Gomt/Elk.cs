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

    /// <summary>Så många rutor från platsen den ska till kommer den in, som närmast.</summary>
    private const int Near = 8;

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
        _done = Walk(fight ?? Clear, fight is not null);
    }

    /// <summary>En bit nedanför bildens mitt: där skymmer varken topplisten eller stugan man tittar på.</summary>
    private TilePoint Clear => WorldView.TileAt(All.View.GetCenter() + new Vector2(0, All.View.Size.Y * 0.14f));

    /// <summary>Där det slåss som mest, helst mitt i bild, eller null.</summary>
    private TilePoint? FightNow()
    {
        var fighters = State.People.Where(p => p.CombatTicks > 0 && p.Unit >= 0 && !p.Inside).Select(p => p.Tile).ToList();
        if (fighters.Count < Fight) return null;
        var middle = All.View;
        return fighters.OrderByDescending(p => fighters.Count(q => Math.Abs(q.X - p.X) <= 3 && Math.Abs(q.Y - p.Y) <= 2) - Mathf.Min(30, WorldView.TileCenter(p).DistanceTo(middle.GetCenter()) / T * 2)).ThenBy(p => p.X).ThenBy(p => p.Y).First();
    }

    /// <summary>
    /// In från sidan, strax utanför bilden och helst ut ur skogen, förbi via och sedan ända bort till skogen på andra sidan.
    /// </summary>
    private bool Walk(TilePoint via, bool fight)
    {
        var random = All.Dice(16 + Now);
        // Genom en strid går den rakt igenom, också i hallonsnåret. Annars håller den sig på gräset.
        if ((fight ? via : Mascots.NearestFree(Map, via, 6)) is not { } middle) return false;
        var hidden = All.View.Grow(0.7f * T);
        List<(TilePoint Tile, int Side, int Far, bool Forest)> starts = new(), ends = new();
        foreach (var p in Map.AllTiles())
        {
            // Mest åt sidan: den är ritad från sidan.
            int dx = p.X - middle.X, dy = Math.Abs(p.Y - middle.Y), far = Math.Abs(dx);
            if (far < Near || dy * 5 > far * 4 || !Map.IsWalkable(p, MoveClass.Foot) || hidden.HasPoint(WorldView.TileCenter(p))) continue;
            bool forest = Map.TerrainAt(p) == Terrain.Forest;
            if (far < Near + 9) starts.Add((p, Math.Sign(dx), far, forest));
            if (forest || p.X == 0 || p.X == Map.Width - 1) ends.Add((p, Math.Sign(dx), far, forest));
        }
        if (starts.Exists(s => s.Forest)) starts.RemoveAll(s => !s.Forest);
        for (int i = 0; i < 20 && starts.Count > 0; i++)
        {
            var start = starts[(int)(random.Next() * starts.Count)];
            var beyond = ends.Where(e => e.Side != start.Side).ToList();
            if (beyond.Count == 0) continue;
            var end = beyond[(int)(random.Next() * beyond.Count)];
            if (All.Way(start.Tile, middle, end.Tile) is not { } line) continue;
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
        if (!Walk(fight ?? Clear, fight is not null)) GD.PrintErr("--gomt=algen: det finns ingen väg för den här.");
        // Redan vid bildens kant
        else (_at, _age) = (Mathf.Max(0, _middle - All.View.Size.X * 0.5f), 2);
    }
}
