using System;
using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Game.View;
using Hallonkriget.Game.Net;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Places;

namespace Hallonkriget.Game;

/// <summary>
/// Platserna som Algot och Holger slåss om (game/View/Landmark.cs), alla fyra bredvid varandra eller en i taget:
///
///     --visa=platser                 alla fyra (--zoom=0.8). --vimpel=0,1,-,0 säger vems vimpel som hänger på var och en
///     --visa=platser_hissar          Algot hissar vid dansbanan (--plats=hallplatsen för en annan, --byter: Storgårdens vimpel hänger där)
///     --visa=platser_tornet          Algot står uppe i jakttornet
///     --visa=platser_egenskap        Algot (--lager=storgarden: Holger) använder --egenskap=skolklockan (eller en annan ur data/gubbarna.json, också det i
///                                    fickan) efter en sekund, med några av de egna omkring sig
///     --visa=platser_regler          detsamma i den riktiga simuleringen, med grannens folk intill: --egenskap=vedslungan, som är vedmangeln (--strid=8: en strid bredvid honom i så många sekunder först; --fran=-9: eller 3,-2: rutan de börjar på, åt sidan och nedåt; --vantar=120: tick innan de
///                                    anfaller), skolklockan, visselpipan med --lager=storgarden, eller en sak ur fickan
///     --visa=platser_tappat          sakerna ur fickan, på marken
///     --visa=platser_kappen          skotten är slut, och Holger slår sig fram med käppen
///     --visa=platser_betalar         kartans egen plats (--plats=hallplatsen eller dansbanan) betalar om --om=12 sekunder: bussen, spelmannen
///
/// --timme, --regn och --vind låser ljuset och vädret som vanligt.
/// </summary>
public partial class Stridsprov
{
    private static readonly string[] AllPlaces = { "kvarndammen", "hallplatsen", "dansbanan", "jakttornet" };

    /// <summary>Platserna som scenen lägger på kartan i stället för kartans egna, eller null.</summary>
    private static MapPlace[]? _staged;

    private static void StagePlaces(string scene)
    {
        _staged = null;
        if (StageFilmPlace(scene) || !scene.StartsWith("platser")) return;
        if (scene == "platser_betalar")
        {
            string pays = Argument("plats") ?? "hallplatsen";
            _staged = GameFiles.LoadMap("grannarna").Places.Where(p => p.Kind == pays).ToArray();
            Middle = _staged[0].At;
            return;
        }
        Middle = new(33, 25);
        string one = Argument("plats") ?? (scene == "platser_tornet" ? "jakttornet" : "dansbanan");
        _staged = scene == "platser" ? AllPlaces.Select((p, i) => new MapPlace(p, At(-5 + i * 3 + i / 2, 0))).ToArray() : new[] { new MapPlace(one, At(0, 0)) };
    }

    private static string? Argument(string name) => Godot.OS.GetCmdlineUserArgs().Select(a => a.TrimStart('-').Split('=')).FirstOrDefault(a => a[0] == name)?[1];

    private HeroTrick? _trick;
    private int _usesAt;
    private bool _byRules;

    /// <summary>Gubben gör det han ska visa. Vyn får det direkt, så att en egenskap går att titta på innan regeln är byggd.</summary>
    private void PlayPlaces()
    {
        if (_trick is not { } trick || State.TickCount < _usesAt || State.People.FirstOrDefault(p => p.Unit >= 0 && Data.Units[p.Unit].Hero && p.Owner == (Argument("lager") == "storgarden" ? 1 : 0) && Middle.X - 10 < p.Tile.X && p.Tile.X < Middle.X + 10) is not { } hero) return;
        // Reglerna frågar den första gubben i listan, och den som kom ut ur stugan när provet började ska inte svara
        foreach (var home in State.People.Where(p => p != hero && p.Owner == hero.Owner && p.Unit >= 0 && Data.Units[p.Unit].Hero)) Set(home, nameof(Sim.People.Person.Job), Sim.People.PersonJob.Resting);
        // Mangeln står kvar och kastar, ledet står på led: det gör bara reglerna.
        if (_byRules)
        {
            // Han väntar tills den gör nytta
            bool pocket = trick.Kind is TrickKind.Hurry or TrickKind.Scare or TrickKind.Eat;
            if (pocket) Set(State.Players[hero.Owner], "Pocket", trick.Index);
            if ((pocket ? State.CanUsePocket(hero.Owner) : State.CanUseAbility(hero.Owner, trick.Index)) != TrickAnswer.Ready) return;
            // Submit ger bara den egna gårdens kommandon
            ((List<Command>)typeof(LocalMatch).GetField("_pending", Any)!.GetValue(_match)!).Add(new Command(0, hero.Owner, pocket ? CommandType.UsePocket : CommandType.UseAbility, trick.Index));
        }
        else _world!.ViewOf(hero.Id)!.Use(trick);
        _trick = null;
    }

    private bool PlaceScene(string name, Dictionary<string, string> args)
    {
        if (!name.StartsWith("platser")) return false;
        if (name != "platser_betalar") Ground(Terrain.Clearing, -14, -9, 14, 9);
        var flags = args.GetValueOrDefault("vimpel", name is "platser_tornet" or "platser_betalar" ? "0" : args.ContainsKey("byter") ? "1" : "").Split(',', StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < flags.Length; i++)
            if (flags[i] != "-") Set(State.Places[i], nameof(Sim.Places.Place.Flag), byte.Parse(flags[i]));
        switch (name)
        {
            case "platser_hissar":
                Squad(0, "gubben", 1, At(1, 1), West, 1);
                break;
            case "platser_egenskap":
                byte who = (byte)(Argument("lager") == "storgarden" ? 1 : 0);
                Squad(who, "gubben", 1, At(1, 6), East, 1);
                Squad(who, "rafsbrigaden", 6, At(-1, 6), East, 2);
                string wanted = Argument("egenskap") ?? "skolklockan";
                (_trick, _usesAt) = (Data.Heroes.Abilities.Concat(Data.Heroes.Pocket).First(t => t.Id == wanted), State.TickCount + 10);
                break;
            case "platser_regler":
                // Egenskapen i den riktiga simuleringen, med grannens folk på väg mot honom: mangeln, ledet, signalen med Major.
                byte uses = (byte)(Argument("lager") == "storgarden" ? 1 : 0), other = (byte)(1 - uses);
                string does = Argument("egenskap") ?? "vedslungan";
                Call(House(uses, "boden", At(-2, -7)), "CompleteAtOnce", (object)(Data.Heroes.Abilities.FirstOrDefault(t => t.Id == does)?.Cost ?? Array.Empty<GoodAmount>()));
                var hero = Squad(uses, "gubben", 1, At(-3, 6), East, 1);
                int fights = int.Parse(Argument("strid") ?? "0");
                if (does == "visselpipan") Set(Squad(uses, "rafsbrigaden", 6, At(fights > 0 ? -2 : -4, 4), East, 2), nameof(Sim.Military.Group.StillUntil), State.TickCount + 9 + fights * GameState.TicksPerSecond);
                var from = (Argument("fran") ?? "3,5").Split(',').Select(int.Parse).ToArray();
                var come = Squad(other, "rafsbrigaden", 6, does == "vedslungan" ? At(from[0], from.Length > 1 ? from[1] : 5) : At(does == "visselpipan" ? 2 : 0, 5), West, 2);
                if (does != "visselpipan") Attack(come, hero);
                // Major bor för långt bort för att höra pipan här, så han är redan ute
                if (does == "visselpipan" && State.ScoutOf(uses) is { } major)
                {
                    Set(major, nameof(Sim.Scouts.Scout.State), Sim.Scouts.ScoutState.Busy);
                    Set(major, "Timer", 600);
                    Set(major, nameof(Sim.Scouts.Scout.Tile), At(-4, 7));
                }
                if (does == "dragspelet") Attack(Squad(uses, "rafsbrigaden", 6, At(-7, 5), East, 2), come);
                if (does == "vedslungan") Set(come, nameof(Sim.Military.Group.StillUntil), int.Parse(Argument("vantar") ?? "120"));
                // --strid=8: tre led på var sida är i full gång bredvid honom i så många sekunder innan han använder den. Hörs den då?
                if (fights > 0)
                    for (int k = 0; k < 3; k++)
                    {
                        var (we, they) = (Squad(uses, k == 1 ? uses == 1 ? "flaskkavalleriet" : "slangbellepojkarna" : "rafsbrigaden", 8, At(1, 2 + 3 * k), East, 2), Squad(other, "rafsbrigaden", 8, At(4, 2 + 3 * k), West, 2));
                        Attack(we, they);
                        Attack(they, we);
                    }
                (_trick, _usesAt, _byRules) = (Data.Heroes.Abilities.Concat(Data.Heroes.Pocket).First(t => t.Id == does), State.TickCount + 10 + fights * GameState.TicksPerSecond, true);
                break;
            case "platser_tappat":
                foreach (var thing in Data.Heroes.Pocket)
                    ((System.Collections.IList)typeof(GameState).GetField("_lostThings", Any)!.GetValue(State)!).Add(Activator.CreateInstance(typeof(Sim.Military.LostThing), Any, null, new object[] { thing.Index, At(-2 + 2 * thing.Index, 5) }, null));
                Squad(0, "gubben", 1, At(-6, 5), East, 1);
                break;
            case "platser_kappen":
                var stick = Squad(1, "gubben", 1, At(2, 2), West, 1);
                Set(State.People.First(p => p.Id == stick.Members[0]), nameof(Sim.People.Person.Shots), 0);
                var rakes = Squad(0, "rafsbrigaden", 2, At(-1, 2), East, 1);
                Attack(rakes, stick);
                Set(stick, nameof(Sim.Military.Group.StillUntil), 600);
                break;
            case "platser_betalar":
                Set(State, nameof(GameState.TickCount), State.TickCount + State.TicksToPayment(State.Places[0]) - (int)(Number(args.GetValueOrDefault("om", "12")) * GameState.TicksPerSecond));
                break;
            case "platser_tornet":
                Squad(0, "gubben", 1, At(0, 0), South, 1);
                break;
        }
        return true;
    }
}
