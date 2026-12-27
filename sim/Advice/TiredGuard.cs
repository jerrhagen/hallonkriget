using System.Collections.Generic;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Advice;

/// <summary>
/// Vakten i hallonsnåret när den börjar bli trött. Datorn byter av sin vakt av sig själv, men ingen sade något till spelaren: i nionde
/// speltestet stod sjutton man kvar tills grannen kom med tjugotvå utvilade, och då förlorades tio man mot en. Tired är grupperna som
/// behöver äta, och Relief de som står någon annanstans och är utvilade, Rested man sammanlagt.
/// </summary>
public sealed record TiredGuard(IReadOnlyList<int> Tired, IReadOnlyList<int> Relief, int Rested)
{
    /// <summary>
    /// Så lite humör i snitt är trött. Datorn byter av vid hälften (relief_percent), men spelaren ska hinna läsa, välja och gå dit också.
    /// Vid 60 kom rådet en dryg halv minut före anfallet i speltestet, och vid 70 två minuter före. Den låtsade nybörjaren vinner lika
    /// ofta med det ena som med det andra (docs/beslut.md, Den trötta vakten).
    /// </summary>
    public const int TiredPercent = 70;

    /// <summary>Så mycket humör ska de ha som tar över.</summary>
    public const int RestedPercent = 80;

    /// <summary>Så långt går den som står vakt för att äta utan att bli tillsagd (GameState.SoldierWantsFood).</summary>
    public const int TableReach = 30;

    /// <summary>
    /// Null när det inte finns något att säga: vakten är pigg, den äter redan eller klarar det själv för att det finns ett kafferep intill,
    /// eller så finns det varken någon att byta med eller något att äta.
    /// </summary>
    public static TiredGuard? Of(GameState s, byte player)
    {
        if (!s.HasThicketVictory) return null;
        var tired = new List<int>();
        var relief = new List<int>();
        int guards = 0, worn = 0, rested = 0;
        bool feeds = false;
        foreach (var g in s.Groups)
        {
            if (g.Owner != player || g.IsEmpty || g.Order != GroupOrder.Idle || s.Data.Units[g.Unit] is { Hero: true } or { Server: true } or { Recruits: 0 }) continue;
            var (men, mood, eats) = Strength(s, g);
            if (s.IsAtThicket(g.Anchor))
            {
                guards += men;
                if (mood > TiredPercent) continue;
                if (HasTableNear(s, g)) return null;
                if (eats) continue;
                tired.Add(g.Id);
                worn += men;
                feeds |= s.CanFeed(player, g.Id);
            }
            else if (mood >= RestedPercent && !s.IsNearThicket(g.Anchor))
            {
                relief.Add(g.Id);
                rested += men;
            }
        }
        // Är de flesta pigga klarar vakten sig, och en ensam, eller färre än hälften så många, är ingen avlösning.
        if (worn == 0 || worn * 2 < guards) return null;
        if (rested < 2 || rested * 2 < worn) (relief, rested) = (new List<int>(), 0);
        return rested == 0 && !feeds ? null : new TiredGuard(tired, relief, rested);
    }

    private static (int Men, int Mood, bool Eats) Strength(GameState s, Group g)
    {
        int men = 0, mood = 0, most = 0;
        bool eats = false;
        foreach (var p in s.People)
        {
            if (p.Group != g.Id) continue;
            men++;
            mood += p.Mood;
            most += s.MaxMood(p);
            eats |= p.MealDue || p.Job is PersonJob.ToEat or PersonJob.Eating;
        }
        return (men, most == 0 ? 0 : mood * 100 / most, eats);
    }

    private static bool HasTableNear(GameState s, Group g)
    {
        foreach (var b in s.Buildings)
            if (b.Owner == g.Owner && b.Def.Table > 0 && b.Stage == BuildingStage.Done && !b.IsTaken
                && IntMath.Max(IntMath.Abs(b.Entrance.X - g.Anchor.X), IntMath.Abs(b.Entrance.Y - g.Anchor.Y)) <= TableReach) return true;
        return false;
    }
}
