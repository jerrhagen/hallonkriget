using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;

namespace Hallonkriget.Game;

/// <summary>
/// Går det att styra trupperna längst ut? Steget overblick (Regi.cs) zoomar så långt ut det går och provar varje tecken på kartan
/// (Ui/GroupTokens.cs) med riktiga klick, eller med fingrar när spelet är en platta: ett tryck på ett eget tecken ska välja gruppen, en
/// ruta runt alla ska välja alla, en order på gräset ska få dem att gå och en order på en fiendes tecken ska få dem att anfalla just den.
/// En order på minikartan gäller platsen och aldrig ett tecken.
/// Det säger också om tecknen är mindre än ett finger, om de ligger på varandra eller under raden överst eller ett larm, och om något visar en grupp som ingen av oss ser.
/// Behöver egna grupper på kartan, och helst någon annans.
/// </summary>
public sealed class TokenTrial
{
    private readonly Queue<Action> _steps;
    private readonly Action<string> _do;
    private readonly Queue<Action> _jobs = new();
    private readonly List<string> _wrong = new();
    private int _tried, _patience = 600;

    private readonly bool _minimapOnly;

    private TokenTrial(Queue<Action> steps, Action<string> todo, bool minimapOnly) => (_steps, _do, _minimapOnly) = (steps, todo, minimapOnly);

    /// <summary>todo lägger ett steg sist i kön, skrivet som i --klicka. minimapOnly är det korta provet, bara orderna på minikartan.</summary>
    public static void Queue(Queue<Action> steps, Action<string> todo, bool minimapOnly = false)
    {
        var trial = new TokenTrial(steps, todo, minimapOnly);
        steps.Enqueue(trial.Begin);
    }

    private static Gard Farm => Gard.Open!;
    private static bool Fingers => Tablet.IsOn;

    private static string At(Vector2 p) => string.Create(CultureInfo.InvariantCulture, $"{p.X:F0},{p.Y:F0}");

    private void Tap(Vector2 at) => _do(Fingers ? $"f{At(at)}" : At(at));
    private void Order(Vector2 at) => _do(Fingers ? $"f{At(at)}" : $"h{At(at)}");
    private void Wait(int frames) => _do($"v{frames}");

    private void Check(bool right, string wrong)
    {
        _tried++;
        if (!right) _wrong.Add(wrong);
    }

    /// <summary>De tecken som går att trycka på: inget papper ligger över dem.</summary>
    private static List<(int Group, Rect2 Box)> Free()
    {
        var map = new Rect2(Ui.Hud.MapLeft, 0, Farm.GetViewportRect().Size.X - Ui.Hud.MapLeft - Phone.Right, Farm.GetViewportRect().Size.Y);
        return Farm.Tokens.All.Where(t => map.HasPoint(t.Box.GetCenter()) && !Farm.Papers.Any(p => p.HasPoint(t.Box.GetCenter()))).ToList();
    }

    private void Begin()
    {
        // Det som ska ligga i vägen när tecknen mäts: larmen som provet har bett om (--larm). De går bort när de har varit i bild en stund.
        bool alarms = Farm.Args.ContainsKey("larm");
        if (Fingers) for (int i = 0; i < 3; i++) _do("nyp:760,360*0.15");
        else _do("hjul:-30");
        Wait(20);
        _jobs.Enqueue(() =>
        {
            if (alarms) Check(Farm.HasAlarms, "larmen syns inte när tecknen mäts");
            Look();
            var state = Farm.Match.State;
            var mine = Free().Where(t => state.Groups[t.Group].Owner == Farm.Match.LocalPlayer).ToList();
            var foes = Free().Where(t => state.AreEnemies(state.Groups[t.Group].Owner, Farm.Match.LocalPlayer)).ToList();
            if (!_minimapOnly)
            {
                foreach (var (group, _) in mine) Pick(group);
                if (!Fingers) Surround(mine);
                foreach (var (group, _) in foes.Take(6)) Attack(group);
                if (mine.Count > 0) Walk(mine[0].Group);
                TapPet();
            }
            if (!Fingers) Minimap(mine);
            _jobs.Enqueue(() => End(mine.Count, foes.Count));
        });
        _steps.Enqueue(Run);
    }

    /// <summary>Ett prov i taget: nästa börjar när alla steg som det förra lade ut är spelade.</summary>
    private void Run()
    {
        if (_steps.Count == 0 && _jobs.TryDequeue(out var job)) job();
        if (_steps.Count > 0 || _jobs.Count > 0) _steps.Enqueue(Run);
    }

    /// <summary>Det som syns: hela kartan, storleken, om de ligger på varandra och om någon syns som inte borde.</summary>
    private void Look()
    {
        var (state, size) = (Farm.Match.State, Farm.GetViewportRect().Size);
        float zoom = Farm.Camera.Zoom.X, wide = state.Map.Width * WorldView.Tile * zoom, tall = state.Map.Height * WorldView.Tile * zoom;
        Check(wide <= size.X && tall <= size.Y || zoom >= Overview.Usual, $"kartan ryms inte: {wide:F0} x {tall:F0} vid zoom {zoom:F3}");
        var all = Farm.Tokens.All.ToList();
        Check(all.Count > 0, "inga tecken");
        float unit = 65 / size.Y;
        var pets = Farm.Tokens.Pets.ToList();
        if (Phone.IsOn) foreach (var (pet, box) in pets) Check(Mathf.Min(box.Size.X, box.Size.Y) * unit >= 6.9f, $"tecknet för {pet.Called} är {box.Size * unit} mm");
        foreach (var (pet, box) in pets)
        {
            foreach (var (group, other) in all) Check(!box.Grow(-3).Intersects(other.Grow(-3)), $"{pet.Called} och grupp {group} ligger på varandra");
            foreach (var (another, other) in pets) if (another.Player > pet.Player) Check(!box.Grow(-3).Intersects(other.Grow(-3)), $"{pet.Called} och {another.Called} ligger på varandra");
            Check(box.End.Y < box.Size.Y || box.Position.Y >= Farm.CoverBottom(box), $"{pet.Called} ligger under raden överst eller ett larm");
            Check(!Siktprov.IsTelling(Farm.World, pet), $"{pet.Called} har ett tecken, och ingen av oss har sett den på en stund");
        }
        if (Phone.IsOn) foreach (var (group, box) in all) Check(Mathf.Min(box.Size.X, box.Size.Y) * unit >= 6.9f, $"tecknet för grupp {group} är {box.Size * unit} mm");
        for (int i = 0; i < all.Count; i++)
        for (int j = i + 1; j < all.Count; j++)
            if (all[i].Box.Grow(-3).Intersects(all[j].Box.Grow(-3))) Check(false, $"grupp {all[i].Group} och {all[j].Group} ligger på varandra");
        // Den som är på väg ut ur bilden uppåt släpper raden.
        foreach (var (group, box) in all) Check(box.End.Y < box.Size.Y || box.Position.Y >= Farm.CoverBottom(box), $"grupp {group} ligger under raden överst eller ett larm");
        foreach (var (group, _) in all) Check(state.People.Any(p => p.Group == group && Farm.World.Eyes.Sees(p)), $"grupp {group} syns inte men har ett tecken");
        GD.Print($"Överblicken: zoom {zoom:F3}, {all.Count} tecken och {pets.Count} för Sixten och Major, de är {all.Select(t => t.Box.Size.Y).DefaultIfEmpty().Min():F0} höga");
    }

    /// <summary>Var tecknet är just nu. Det flyttar sig medan matchen går.</summary>
    private void On(int group, Action<Vector2> then)
    {
        WhenStill();
        _jobs.Enqueue(() =>
        {
            if (Free().FirstOrDefault(t => t.Group == group) is { Box.Size.X: > 0 } found) then(found.Box.GetCenter());
        });
    }

    /// <summary>
    /// Väntar tills larmen är borta och tecknen ligger still, så länge tålamodet räcker. När larmen går bort glider tecknen hem på en gång,
    /// och den som siktade före det tryckte på gräset.
    /// </summary>
    private void WhenStill()
    {
        _jobs.Enqueue(() => Still(new()));

        void Still(Dictionary<int, Vector2> before)
        {
            var now = Farm.Tokens.All.ToDictionary(t => t.Group, t => t.Box.GetCenter());
            bool still = !Farm.HasAlarms && now.All(t => before.TryGetValue(t.Key, out var was) && was.DistanceTo(t.Value) <= 1.5f);
            if (still || _patience-- <= 0) return;
            _steps.Enqueue(() => Still(now));
        }
    }

    private void Pick(int group) => On(group, at =>
    {
        Tap(at);
        Wait(3);
        _steps.Enqueue(() => Check(Farm.SelectedGroups.SequenceEqual(new[] { group }), $"trycket på grupp {group} vid {At(at)} valde {string.Join(",", Farm.SelectedGroups)}"));
    });

    /// <summary>Ett tryck på den egnas tecken väljer Sixten eller Major.</summary>
    private void TapPet()
    {
        WhenStill();
        _jobs.Enqueue(TapOwn);
    }

    private void TapOwn()
    {
        if (Own() is not { } box) return;
        Farm.DropScout();
        Tap(box.GetCenter());
        Wait(3);
        _steps.Enqueue(() => Check(Farm.ScoutSelected, $"trycket på Sixtens eller Majors tecken vid {At(box.GetCenter())} valde {string.Join(",", Farm.SelectedGroups)}"));
        _steps.Enqueue(Farm.DropScout);

        Rect2? Own() => Farm.Tokens.Pets.Where(p => p.Pet.Player == Farm.Match.LocalPlayer && !Farm.Papers.Any(q => q.HasPoint(p.Box.GetCenter()))).Select(p => (Rect2?)p.Box).FirstOrDefault();
    }

    private void Surround(List<(int Group, Rect2 Box)> mine)
    {
        if (mine.Count < 2) return;
        WhenStill();
        _jobs.Enqueue(() =>
        {
            var boxes = Farm.Tokens.All.Where(t => mine.Any(m => m.Group == t.Group)).ToList();
            var around = boxes.Select(t => t.Box).Aggregate((a, b) => a.Merge(b)).Grow(6);
            var room = new Rect2(Ui.Hud.MapLeft + 4, 60, Farm.GetViewportRect().Size.X - Ui.Hud.MapLeft - 8, Farm.GetViewportRect().Size.Y - 64);
            around = around.Intersection(room);
            // Ett drag som börjar på ett papper tar pappret. Då börjar rutan i ett annat hörn.
            var corners = new[] { (around.Position, around.End), (around.End, around.Position), (new Vector2(around.End.X, around.Position.Y), new Vector2(around.Position.X, around.End.Y)),
                (new Vector2(around.Position.X, around.End.Y), new Vector2(around.End.X, around.Position.Y)) };
            int free = Array.FindIndex(corners, c => !Farm.Papers.Any(p => p.HasPoint(c.Item1)));
            if (free < 0) return;
            _do($"{At(corners[free].Item1)}-{At(corners[free].Item2)}");
            Wait(3);
            var wanted = boxes.Where(t => around.HasPoint(t.Box.GetCenter())).Select(t => t.Group).OrderBy(g => g).ToList();
            _steps.Enqueue(() => Check(wanted.All(Farm.SelectedGroups.Contains), $"rutan runt {string.Join(",", wanted)} valde {string.Join(",", Farm.SelectedGroups)}"));
        });
    }

    private void Attack(int foe) => On(foe, _ =>
    {
        var state = Farm.Match.State;
        if (Free().FirstOrDefault(t => state.Groups[t.Group].Owner == Farm.Match.LocalPlayer && !state.Data.Units[state.Groups[t.Group].Unit].Server) is not { Box.Size.X: > 0 } own) return;
        Farm.SelectGroup(own.Group);
        Wait(3);
        _steps.Enqueue(() =>
        {
            if (Free().FirstOrDefault(t => t.Group == foe) is not { Box.Size.X: > 0 } there) return;
            var at = there.Box.GetCenter();
            Order(at);
            Wait(12);
            _steps.Enqueue(() =>
            {
                Group mine = state.Groups[own.Group], theirs = state.Groups[foe];
                // I snåret ställer de sig i stället för att följa efter (ThicketOrders).
                if (mine.IsEmpty || theirs.IsEmpty || state.IsAtThicket(state.GroupCenter(theirs))) return;
                Check(mine.Order == GroupOrder.AttackGroup && mine.Target == foe, $"ordern på grupp {foe} vid {At(at)} gav grupp {own.Group} {mine.Order} {mine.Target}");
            });
        });
    });

    private void Walk(int group) => On(group, _ =>
    {
        Farm.SelectGroup(group);
        Wait(3);
        _steps.Enqueue(() =>
        {
            // En ledig ruta långt från alla tecken
            var state = Farm.Match.State;
            var taken = Farm.Tokens.All.Select(t => t.Box.Grow(40)).Concat(Farm.Papers).ToList();
            var size = Farm.GetViewportRect().Size;
            // Inte högst upp: där kan berättarens remsa komma fram mellan siktet och trycket.
            for (float y = 200; y < size.Y - 120; y += 23)
            for (float x = Ui.Hud.MapLeft + 60; x < size.X - 120; x += 31)
            {
                var (at, tile) = (new Vector2(x, y), WorldView.TileAt(Farm.GroundAt(new Vector2(x, y))));
                if (!state.Map.Inside(tile) || taken.Any(t => t.HasPoint(at)) || !state.Map.IsWalkable(tile, MoveClass.Foot) || state.Map.OccupantAt(tile) != 0) continue;
                Order(at);
                Wait(12);
                _steps.Enqueue(() => Check(state.Groups[group].IsEmpty || Ui.Alarms.Apart(state.Groups[group].Anchor, tile) <= 4, $"ordern på gräset vid {At(at)}, {tile}, gav {state.Groups[group].Order} till {state.Groups[group].Anchor}"));
                return;
            }
            Check(false, "hittade ingen ledig mark");
        });
    });

    /// <summary>
    /// Högerklick på minikartan är order till platsen, också där ett tecken täcker den på den stora kartan: femton punkter, först marken
    /// under tecknen, sedan några av fienderna och sist ett rutnät. Den som står på punkten ska anfallas, och annars ska de gå.
    /// </summary>
    private void Minimap(List<(int Group, Rect2 Box)> mine)
    {
        var state = Farm.Match.State;
        int group = mine.Select(t => t.Group).Where(g => state.Data.Units[state.Groups[g].Unit] is { Server: false, Hero: false }).DefaultIfEmpty(-1).First();
        if (group < 0) return;
        for (int i = 0; i < 15; i++)
        {
            int n = i;
            // Tecknen flyttar sig med grupperna, så punkten räknas när det är dess tur.
            _jobs.Enqueue(() =>
            {
                var under = Farm.Tokens.All.OrderBy(t => state.Groups[t.Group].Owner == Farm.Match.LocalPlayer).Select(t => Farm.GroundAt(t.Box.GetCenter())).Take(7).ToList();
                // Någon i var och en av fiendens grupper, mitt på kroppen
                var foes = state.People.Where(p => p.Group >= 0 && state.AreEnemies(p.Owner, Farm.Match.LocalPlayer) && Farm.World.Eyes.Sees(p)).GroupBy(p => p.Group).Take(4)
                    .Select(g => Farm.World.PersonPoint(g.First())).OfType<Vector2>().Select(Lay.Ground);
                under.AddRange(foes);
                OnMinimap(group, n < under.Count ? under[n] : new Vector2((n % 3 + 1) * state.Map.Width / 4f, (n / 3 + 1) * state.Map.Height / 6f) * WorldView.Tile);
            });
        }
    }

    private void OnMinimap(int group, Vector2 point)
    {
        var state = Farm.Match.State;
        var at = Farm.Minimap.OnScreen(point).Round();
        var ground = Farm.Minimap.GroundAt(at);
        var tile = WorldView.TileAt(ground);
        if (!state.Map.Inside(tile) || state.Groups[group].IsEmpty || Farm.Tools.EnemyHouseAt(tile) is not null) return;
        Farm.SelectGroup(group);
        Wait(2);
        int before = -1;
        _steps.Enqueue(() => before = Foe());
        Order(at);
        _steps.Enqueue(() =>
        {
            // Har någon hunnit gå in på punkten eller ut ur den säger ordern inget.
            if (Foe() is var foe && foe != before) return;
            Wait(12);
            _steps.Enqueue(() =>
            {
                var mine = state.Groups[group];
                if (mine.IsEmpty || foe >= 0 && (state.Groups[foe].IsEmpty || state.IsAtThicket(state.GroupCenter(state.Groups[foe])))) return;
                _onMinimap++;
                if (foe >= 0) _onFoes++;
                Check(foe >= 0 ? mine.Order == GroupOrder.AttackGroup && mine.Target == foe : mine.Order != GroupOrder.AttackGroup, $"minikartan vid {tile} gav {mine.Order} {mine.Target}, och där står {(foe < 0 ? "ingen fiende" : $"grupp {foe}")}");
            });
        });

        int Foe() => Farm.World.PersonAt(ground) is { Role: Sim.People.PersonRole.Soldier, Group: >= 0 } p && state.AreEnemies(p.Owner, Farm.Match.LocalPlayer) ? p.Group : -1;
    }

    private int _onMinimap, _onFoes;

    private void End(int mine, int foes)
    {
        foreach (string wrong in _wrong) GD.Print($"Överblicken: {wrong}");
        if (!Fingers) GD.Print($"Överblicken: {_onMinimap} order på minikartan, {_onFoes} av dem på en fiende");
        GD.Print($"Överblicken, summa: {_wrong.Count} fel av {_tried} prov, {mine} egna tecken och {foes} av fiendens");
    }
}
