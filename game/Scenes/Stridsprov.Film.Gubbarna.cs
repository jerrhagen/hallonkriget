using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;
using Hallonkriget.Sim.Places;

namespace Hallonkriget.Game;

/// <summary>
/// Filmens scener med platserna och det Algot och Holger kan (docs/trailer/). Egenskaperna används genom samma kommandon som när en
/// spelare trycker på knappen, så det som syns är spelets eget.
/// </summary>
public partial class Stridsprov
{
    /// <summary>Egenskaperna som gubbarna ska använda, och vid vilket tick.</summary>
    private readonly List<(byte Owner, string Trick, int At)> _tricks = new();

    /// <summary>
    /// Platserna måste ligga på kartan redan när matchen börjar. Utan dem visar vyn inte det gubbarna kan, så de andra scenerna har kartans
    /// egna, utanför bilden.
    /// </summary>
    private static bool StageFilmPlace(string scene)
    {
        if (scene is not ("film_dansbanan" or "film_mangeln" or "film_slaget_mangeln" or "film_slaget_pipan")) return false;
        Middle = new(33, 25);
        _staged = scene == "film_dansbanan" ? new[] { new MapPlace("dansbanan", At(0, 0)) } : GameFiles.LoadMap("grannarna").Places.ToArray();
        return true;
    }

    private void Uses(byte owner, string trick, int after)
    {
        // Egenskapen betalas ur förrådet, som står utanför bilden
        var cost = Data.Heroes.Abilities.First(t => t.Id == trick).Cost;
        if (cost.Length > 0) Call(House(owner, "boden", new TilePoint(owner == 0 ? 12 : 84, 10)), "CompleteAtOnce", (object)cost);
        _tricks.Add((owner, trick, State.TickCount + after));
    }

    private void OrderTricks()
    {
        for (int i = _tricks.Count - 1; i >= 0; i--)
        {
            var (owner, trick, at) = _tricks[i];
            int index = Data.Heroes.Abilities.First(t => t.Id == trick).Index;
            if (State.TickCount < at || State.CanUseAbility(owner, index) != TrickAnswer.Ready) continue;
            ((List<Command>)typeof(LocalMatch).GetField("_pending", Any)!.GetValue(_match)!).Add(new Command(0, owner, CommandType.UseAbility, index));
            _tricks.RemoveAt(i);
        }
    }

    /// <summary>Gårdens enda gubbe, där scenen vill ha honom. Den som matchen började med går härifrån: annars är det han som gör allt.</summary>
    private Group Hero(byte owner, TilePoint at, int facing)
    {
        foreach (var other in State.People.Where(p => p.Owner == owner && p.Unit >= 0 && Data.Units[p.Unit].Hero).ToList()) Call(State, "RemovePerson", other);
        Call(State, "RemoveLeavers");
        return Squad(owner, "gubben", 1, at, facing, 1);
    }

    /// <summary>
    /// Algot ställer upp vedmangeln på smedjans plan, intill öppningen: står han längre ner ryms inte skorstenen ovanför skylten. Mangeln syns bara när matchen har platser, och
    /// de ligger långt utanför bilden.
    /// </summary>
    private void Smithy()
    {
        Stage(27, 26, 9, 6);
        Grove((-6, -5), (-5, -5), (3, -5), (5, -5), (6, -4), (-7, -2), (7, 1));
        House(0, "smedjan", At(-2, -2), staffed: true);
        Trail((-9, 2), (9, 2));
        Hero(0, At(0, -1), East);
        Uses(0, "vedslungan", 9);
    }

    /// <summary>
    /// Kvällen före slaget. Några räfsor från var sin gård drabbar samman nedanför dansbanan medan spelmannen spelar, Storgårdens ger upp
    /// och går hem, och Algot byter vimpeln. I en match tar det tjugo sekunder. Här går det på tre.
    /// </summary>
    private void Dance()
    {
        Clear(12, 7);
        Grove((-7, -1), (-6, -2), (-5, -1), (-4, -2), (-3, -3), (-2, -2), (-6, -4), (-4, -4), (0, -4), (2, -3), (3, -2), (4, -3), (4, -1), (5, -2), (6, -1), (-7, 1));
        Trail((-12, 3), (0, 3), (12, 3));
        Trail((0, 2), (0, 3));
        Set(State.Places[0], nameof(Sim.Places.Place.Flag), (byte)1);
        Set(Data.Places!, "TakeTicks", 30);
        Set(State, nameof(GameState.TickCount), State.TickCount + State.TicksToPayment(State.Places[0]) - 32);
        // Han har sin sak vid stången, och låter räfsorna sköta sitt
        Set(Hero(0, At(2, 1), West), nameof(Group.StillUntil), State.TickCount + 600);
        var ours = Squad(0, "rafsbrigaden", 4, At(-5, 0), East, 2);
        var theirs = Squad(1, "rafsbrigaden", 3, At(-3, 0), West, 2);
        foreach (int id in theirs.Members) Set(State.People.First(p => p.Id == id), nameof(Person.Mood), 1 + id % 3 * 4);
        Attack(ours, theirs);
        Attack(theirs, ours);
    }

    /// <summary>Holger står still mitt i det stora slaget och blåser i visselpipan.</summary>
    private void WhistleInBattle()
    {
        Set(Hero(1, At(-5, -2), South), nameof(Group.StillUntil), State.TickCount + 600);
        Uses(1, "visselpipan", 145);
    }

    /// <summary>
    /// Mangeln i slaget. Leden möts från vänster och höger, som när hönsen och Ångpiskan kommer, så att både
    /// rännan och var vedträna landar syns: bland grannens folk i högra halvan av bilden.
    /// </summary>
    private void MangleInBattle()
    {
        Middle = new(35, 26);
        Ground(Terrain.Clearing, -15, -9, 12, 9);
        Set(Hero(0, At(-4, 1), East), nameof(Group.StillUntil), State.TickCount + 600);
        Uses(0, "vedslungan", 6);
        var pairs = new List<(Group, Group)>
        {
            (Squad(0, "rafsbrigaden", 20, At(-2, -4), East, 5), Squad(1, "rafsbrigaden", 20, At(1, -4), West, 5)),
            (Squad(0, "hogaffelgardet", 20, At(-1, 1), East, 5), Squad(1, "rafsbrigaden", 20, At(2, 1), West, 5)),
            (Squad(0, "rafsbrigaden", 20, At(-2, 6), East, 5), Squad(1, "hogaffelgardet", 20, At(1, 6), West, 5)),
            (Squad(0, "honschocktruppen", 10, At(-7, -3), East, 5), Squad(1, "flaskkavalleriet", 15, At(7, 1), West, 5)),
        };
        Squad(0, "slangbellepojkarna", 6, At(-5, -2), East, 3);
        Squad(0, "slangbellepojkarna", 6, At(-5, 4), East, 3);
        foreach (var (ours, theirs) in pairs)
        {
            Attack(ours, theirs);
            Attack(theirs, ours);
            _storms.Add(ours);
            _storms.Add(theirs);
        }
    }
}
