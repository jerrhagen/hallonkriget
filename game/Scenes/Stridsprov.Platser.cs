using System;
using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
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
        if (!scene.StartsWith("platser")) return;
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

    /// <summary>Gubben gör det han ska visa. Vyn får det direkt, så att en egenskap går att titta på innan regeln är byggd.</summary>
    private void PlayPlaces()
    {
        if (_trick is not { } trick || State.TickCount < _usesAt || State.People.LastOrDefault(p => p.Unit >= 0 && Data.Units[p.Unit].Hero) is not { } hero) return;
        _world!.ViewOf(hero.Id)!.Use(trick);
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
