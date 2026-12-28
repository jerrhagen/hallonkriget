using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.Ui;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game;

/// <summary>
/// Lägger ut fem rutor stig, grus och gärdsgård, trycker bort den i mitten, drar över den igen och rör en färdig: tar trycket bort det
/// som är utlagt och ingenting annat? Med musen, eller med ett finger på en platta, i gång och i paus. Steget heter stigprov (Regi.cs):
/// --karta=grannarna --snabbstart --klicka="v20;stigprov;slut".
/// </summary>
public static class TakeBackTrial
{
    private const int Long = 5;

    public static void Queue(Queue<Action> steps)
    {
        int asked = 0, wrong = 0;
        void Then(Action what) => steps.Enqueue(what);
        void Wait() { for (int i = 0; i < 40; i++) steps.Enqueue(() => { }); }
        void Check(string what, bool holds)
        {
            asked++;
            if (holds) return;
            wrong++;
            GD.Print($"Stigprov: {what}");
        }
        Then(() =>
        {
            if (Gard.Open is not { } farm) return;
            var (tools, match) = (farm.Tools, farm.Match);
            GameState State() => match.State;
            byte me = (byte)match.LocalPlayer;
            var wall = State().Data.Buildings.First(b => b.Id == "gardsgard");
            void Tap(TilePoint p)
            {
                var at = WorldView.TileCenter(p);
                if (Tablet.Fingers) tools.Tap(at);
                else foreach (bool down in new[] { true, false }) tools.Left(down, at, false);
            }
            void Drag(TilePoint from, int far)
            {
                if (Tablet.Fingers) tools.BeginStroke();
                tools.Left(true, WorldView.TileCenter(from), false);
                tools.MouseMoved(WorldView.TileCenter(new TilePoint(from.X + far, from.Y)), MouseButtonMask.Left);
                tools.Left(false, WorldView.TileCenter(new TilePoint(from.X + far, from.Y)), false);
                if (Tablet.Fingers) tools.EndStroke();
            }
            foreach (var kind in new[] { "stig", "grus", "gärde" })
            foreach (bool paused in new[] { false, true })
            {
                var row = new List<TilePoint>();
                string name = kind + (paused ? " i paus" : "");
                bool Laid(TilePoint p) => kind switch
                {
                    "stig" => State().Map.PathAt(p) == PathState.Planned,
                    "grus" => State().GravelSiteAt(p) is not null,
                    _ => State().Map.OccupantAt(p) is > 0 and var id && State().Buildings[id - 1] is { Def.IsWall: true },
                };
                int Count() => row.Count(Laid);
                // I paus händer allt på en gång när tiden går igen, så där ses det bara efter det sista.
                void Now(Action what, int left, string after)
                {
                    Then(what);
                    if (paused) return;
                    Wait();
                    Then(() => Check($"{name}: {Count()} av {left} rutor {after}", Count() == left));
                }
                Then(() =>
                {
                    row.AddRange(Free(tools, State(), me));
                    tools.Use(MapTools.Tool.Path);
                    if (kind != "stig") return;
                    match.Speed = paused ? 0 : 1;
                });
                if (kind == "grus")
                {
                    // Det ska finnas en stig att grusa.
                    Then(() => Drag(row[0], Long - 1));
                    Wait();
                }
                Then(() =>
                {
                    match.Speed = paused ? 0 : 1;
                    if (kind == "grus") tools.Use(MapTools.Tool.Gravel);
                    if (kind == "gärde") tools.Place(wall);
                });
                Now(() => Drag(row[0], Long - 1), Long, "utlagda");
                Now(() => Tap(row[2]), Long - 1, "kvar efter ett tryck på den mellersta");
                Then(() => Check($"{name}: rutan går inte att lägga ut igen", paused && kind != "stig" || !tools.CanTakeBack(row[2])));
                if (!paused || kind == "stig")
                {
                    Now(() => Drag(row[0], Long - 1), Long, "utlagda efter ett nytt drag från en utlagd ruta");
                    Now(() => Tap(row[2]), Long - 1, "kvar efter ett tryck till");
                }
                Then(() => match.Speed = 1);
                Wait();
                Then(() =>
                {
                    Check($"{name}: {Count()} av {Long - 1} rutor kvar till slut", Count() == Long - 1 && !Laid(row[2]));
                    if (kind == "grus") Check($"{name}: stigen följde med gruset", row.All(p => State().Map.PathAt(p) != PathState.None));
                });
                if (Tablet.Fingers) Then(tools.Undo);
                if (Tablet.Fingers) Wait();
                if (Tablet.Fingers) Then(() => Check($"{name}: Ångra lade inte ut rutan igen", Laid(row[2])));
            }
            Then(() =>
            {
                // Ett tryck på det som är färdigt gör ingenting.
                tools.Use(MapTools.Tool.Path);
                var map = State().Map;
                var trodden = Enumerable.Range(0, map.TileCount).Select(i => new TilePoint(i % map.Width, i / map.Width))
                    .Where(p => map.PathAt(p) is PathState.Trodden or PathState.Gravel && map.OwnerAt(p) == me).Take(5).ToList();
                int before = trodden.Count;
                foreach (var p in trodden) Tap(p);
                Check("det finns ingen upptrampad stig att trycka på", before > 0);
                Wait();
                Then(() => Check("ett tryck tog bort en upptrampad stig", trodden.All(p => map.PathAt(p) is PathState.Trodden or PathState.Gravel)));
                Then(() => tools.Use(MapTools.Tool.None));
                Then(() => GD.Print($"Stigprov: {asked} frågor, {wrong} fel"));
            });
        });
    }

    /// <summary>Fem lediga rutor i rad, med luft runt om, så nära gården som det går.</summary>
    private static IEnumerable<TilePoint> Free(MapTools tools, GameState state, byte me)
    {
        tools.Use(MapTools.Tool.Path);
        var home = state.Buildings.First(b => b.Owner == me).Entrance;
        var map = state.Map;
        bool Empty(TilePoint p) => map.Inside(p) && tools.CanLayPath(p) && map.OccupantAt(p) == 0 && state.Buildings.All(b => b.Entrance != p);
        var start = Enumerable.Range(0, map.TileCount).Select(i => new TilePoint(i % map.Width, i / map.Width))
            .Where(p => Enumerable.Range(-1, Long + 2).All(x => Enumerable.Range(-1, 3).All(y => Empty(new TilePoint(p.X + x, p.Y + y)))))
            .MinBy(p => Math.Abs(p.X - home.X) + Math.Abs(p.Y - home.Y));
        return Enumerable.Range(0, Long).Select(x => new TilePoint(start.X + x, start.Y));
    }
}
