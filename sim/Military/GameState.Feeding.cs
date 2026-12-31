using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>
/// Att mata en grupp. Finns det en kaffedräng med något att bjuda på går han till dem med brickan, en
/// portion till var och en. Annars går de själva till närmaste kafferep, äter och kommer tillbaka till sin
/// plats i gruppen. Gubben äter hemma och matas inte.
///
/// Det går att ångra, tills de har satt sig och äter: den som blev skickad vänder tillbaka till sin plats, och drängen, som
/// i varje steg väljer den närmaste som väntar på mat, går till någon annan som har bett om det eller hem till sig. Den som
/// gick för att den själv var hungrig går vidare. Vem som är skickad står i Person.MealTrip.
/// </summary>
public sealed partial class GameState
{
    /// <summary>Går det att mata gruppen just nu: är någon inte mätt, och finns det mat hos drängen eller på ett kafferep?</summary>
    public bool CanFeed(byte player, int group)
    {
        if (OwnGroup(player, group) is not { } g) return false;
        foreach (int id in g.Members)
            if (FindPerson(id) is { } p && WantsMeal(p) && (ServerCanFeed(p) || FindTable(p) is not null)) return true;
        return false;
    }

    private void FeedGroup(byte player, int group)
    {
        if (OwnGroup(player, group) is not { } g) return;
        foreach (int id in g.Members)
            if (FindPerson(id) is { } p && WantsMeal(p) && (ServerCanFeed(p) || FindTable(p) is not null)) p.MealDue = true;
    }

    /// <summary>Pågår en matning som går att ångra: väntar någon på maten, eller är på väg till kafferepet för att spelaren sa det?</summary>
    public bool IsBeingFed(byte player, int group)
    {
        if (OwnGroup(player, group) is not { } g) return false;
        foreach (int id in g.Members)
            if (FindPerson(id) is { } p && (p.MealDue || IsSentToEat(p))) return true;
        return false;
    }

    private static bool IsSentToEat(Person p) => p.Job == PersonJob.ToEat && p.MealTrip == MealTrip.Sent;

    private void CancelFeeding(byte player, int group)
    {
        if (OwnGroup(player, group) is not { } g) return;
        foreach (int id in g.Members)
        {
            if (FindPerson(id) is not { } p) continue;
            p.MealDue = false;
            if (!IsSentToEat(p)) continue;
            if (p.Pause is PauseKind.FullTable or PauseKind.CatOnTable) EndPause(p);
            MakeIdle(p);
            // Drängen äter bara själv när han är riktigt hungrig, och då ska han få gå.
            p.MealTrip = Data.Units[p.Unit].Server ? MealTrip.None : MealTrip.CalledBack;
        }
    }

    /// <summary>Går till kafferepet för att spelaren sa det.</summary>
    private bool SendToEat(Person p)
    {
        if (!TryGoEat(p)) return false;
        p.MealTrip = MealTrip.Sent;
        return true;
    }

    private bool WantsMeal(Person p) => p.Unit >= 0 && !Data.Units[p.Unit].Household && p.Mood < MaxMood(p);

    /// <summary>En dräng i fält med mat på brickan, eller med mat att hämta. Djuren äter inte ur handen.</summary>
    public bool ServerCanFeed(Person guest)
    {
        if (guest.Unit < 0 || Data.Units[guest.Unit] is { Recruits: 0 } or { Server: true }) return false;
        foreach (var p in _people)
        {
            if (p.Owner != guest.Owner || p.Role != PersonRole.Soldier || p.Job != PersonJob.Soldiering || !Data.Units[p.Unit].Server) continue;
            if (p.TrayFood > 0) return true;
            foreach (var b in _buildings)
                if (b.Owner == p.Owner && b.Def.IsStorage && !b.IsTaken && TrayFoodIn(b, p) >= 0) return true;
        }
        return false;
    }

    /// <summary>
    /// Den som ska matas går till kafferepet om ingen dräng kommer. Svarar false när hen ska stå kvar: då
    /// väntar hen på brickan, eller så finns det ingen mat och då glöms det.
    /// </summary>
    private bool GoForMeal(Person p)
    {
        if (p.Mood < MaxMood(p) && ServerCanFeed(p)) return false;
        p.MealDue = false;
        return p.Mood < MaxMood(p) && SendToEat(p);
    }
}
