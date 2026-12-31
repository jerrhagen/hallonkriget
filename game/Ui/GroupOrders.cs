using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Military;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Orderna som ges med en knapp och inte på kartan, till de valda grupperna. De ligger i arméfliken, och på en surfplatta ligger de
/// som är bråttom vid tummen i stället (HandBar).
/// </summary>
public sealed class GroupOrders
{
    private readonly Hud _hud;
    private readonly List<Group> _chosen;

    public GroupOrders(Hud hud, List<Group> chosen) => (_hud, _chosen) = (hud, chosen);

    public static List<Group> Chosen(Hud hud) => hud.SelectedGroups.Select(id => hud.State.Groups[id]).Where(g => !g.IsEmpty).ToList();

    public void Give(CommandType type, Func<Group, int>? a = null)
    {
        foreach (var g in _chosen) _hud.Submit(type, g.Id, a?.Invoke(g) ?? 0);
    }

    /// <summary>Slåss någon av dem? Kaffedrängen gör det inte.</summary>
    public bool CanFight => _chosen.Any(g => !_hud.Data.Units[g.Unit].Server);

    // ---- Anfall ----

    public string AttackText()
    {
        bool thicket = _hud.State.HasThicketVictory;
        string holds = thicket ? " Står fienden i hallonsnåret går de dit och håller det." : "";
        return Tablet.Point(
            thicket ? $"Högerklicka på en fiende eller ett fiendehus.{holds} Klicka här först om de ska följa efter en bit i stället." : "Högerklicka på en fiende eller ett fiendehus, eller klicka här först.",
            $"Tryck på en fiende eller ett fiendehus på kartan.{holds} Tryck här först om de {(thicket ? "ska följa efter en bit i stället" : "står så tätt att det är svårt att träffa rätt")}.");
    }

    // ---- Storma ----

    public const string StormText = "Springer sista biten och slår mycket hårt en gång. Sedan är de andfådda.";

    public void Storm()
    {
        foreach (var g in _chosen.Where(g => _hud.State.CanStorm(_hud.Me, g.Id))) _hud.Submit(CommandType.StormGroup, g.Id);
    }

    public bool CanStorm => _chosen.Any(g => _hud.State.CanStorm(_hud.Me, g.Id));

    /// <summary>Hör det till någon av dem att storma, om än inte just nu?</summary>
    public bool EverStorms => _chosen.Any(g => _hud.State.StormStatusOf(_hud.Me, g.Id) != StormStatus.NotThisUnit);

    public bool IsStorming => _chosen.Any(g => _hud.Waiting.IsStorming(g) || GroupStatus.Members(_hud, g).Any(p => p.StormTicks > 0));

    /// <summary>Varför ingen av de valda kan storma: det som är närmast att gå över.</summary>
    public string WhyNoStorm()
    {
        var best = _chosen.Select(g => (Group: g, Why: _hud.State.StormStatusOf(_hud.Me, g.Id))).Where(x => x.Why != StormStatus.NotThisUnit).ToList();
        if (best.Count == 0) return "De här stormar inte.";
        return best[0].Why switch
        {
            // Bara de som vilar räknas: en grupp som aldrig har stormat har tiden noll, och då stod det "en sekund".
            StormStatus.Resting => $"Vilar i {GroupStatus.Seconds(Math.Max(1, (best.Where(x => x.Why == StormStatus.Resting).Min(x => x.Group.StormReadyAt) - _hud.State.TickCount) / GameState.TicksPerSecond))} till.",
            StormStatus.OnBreak => "De har rast.",
            StormStatus.InChurch => "Det är kyrktid.",
            StormStatus.Locked => "De är redan framme.",
            _ => $"Ingen fiende inom {_hud.Data.Combat.Storm.Reach} rutor.",
        };
    }

    // ---- Reträtt ----

    public string RetreatText => $"Springer bort från fienden, {NarratorLines.Word(_hud.Data.Combat.Retreat.Distance)} rutor, och ställer upp sig igen. Fienden följer efter, så det ger tid men räddar ingen. Den som träffas i ryggen blir kvar och slåss, och efteråt är de andfådda.";

    /// <summary>
    /// Ligger Reträtt där Storma annars ligger? Ja när någon av dem har låst sig, och medan de springer. Den som bara har en fiende i
    /// närheten kan gå, storma eller anfalla, och en vanlig order räcker. Är flera valda, och någon som inte har låst sig kan storma,
    /// ligger Storma kvar. Den som aldrig stormar, som de som skjuter, har Reträtt där jämt, så att knapparna ligger still.
    /// </summary>
    public bool ShowsRetreat => EverRetreats && (!EverStorms || _chosen.Any(IsBusy) && !_chosen.Any(g => !IsBusy(g) && _hud.State.CanStorm(_hud.Me, g.Id)));

    private bool IsBusy(Group g) => Runs(g) || _hud.Locks.Of(g).IsAny;

    /// <summary>Hör det till någon av dem att göra reträtt? Inte Algot, Holger, kaffedrängen och det som står fast.</summary>
    private bool EverRetreats => _chosen.Any(g => _hud.Locks.RetreatOf(g) != RetreatStatus.NotThisUnit);

    public bool CanRetreat => _chosen.Any(g => _hud.Locks.RetreatOf(g) == RetreatStatus.Ready);

    public bool IsRetreating => _chosen.Any(Runs);

    private bool Runs(Group g) => _hud.Waiting.IsRetreating(g) || GroupStatus.Members(_hud, g).Any(p => p.RetreatTicks > 0);

    public void Retreat()
    {
        foreach (var g in _chosen.Where(g => _hud.Locks.RetreatOf(g) == RetreatStatus.Ready)) _hud.Submit(CommandType.RetreatGroup, g.Id);
    }

    /// <summary>Varför ingen av de valda kan göra reträtt.</summary>
    public string WhyNoRetreat()
    {
        var best = _chosen.Select(g => (Group: g, Why: _hud.Locks.RetreatOf(g))).Where(x => x.Why != RetreatStatus.NotThisUnit).ToList();
        if (best.Count == 0) return "De här gör inte reträtt.";
        return best.Min(x => x.Why) switch
        {
            RetreatStatus.Resting => $"Vilar i {GroupStatus.Seconds(Math.Max(1, (best.Where(x => x.Why == RetreatStatus.Resting).Min(x => x.Group.RetreatReadyAt) - _hud.State.TickCount) / GameState.TicksPerSecond))} till.",
            RetreatStatus.OnBreak => "De har rast.",
            RetreatStatus.InChurch => "Det är kyrktid.",
            RetreatStatus.NoFuel => "Slut på bensin.",
            RetreatStatus.NoRoom => "Det finns ingenstans att springa.",
            _ => $"Ingen fiende inom {_chosen.Max(_hud.State.RetreatReach)} rutor.",
        };
    }
}

/// <summary>
/// Storma och Reträtt delar plats, och de byter när fienden kommer intill. Den som just då är på väg att trycka på den ena ska inte få den
/// andra: strax efter bytet är den nya knappen dämpad och tar inte emot något. Tangenterna är olika och kan inte förväxlas.
/// </summary>
public sealed class OrderSwap
{
    private const ulong HoldMs = 500;

    private int _chosen;
    private bool _retreat;
    private ulong _until;

    /// <summary>Har knappen just bytt för de grupper som är valda? Den som väljer en annan grupp får dess knapp direkt.</summary>
    public bool Holds(Hud hud, bool retreat)
    {
        var chosen = new HashCode();
        foreach (int id in hud.SelectedGroups) chosen.Add(id);
        int now = chosen.ToHashCode();
        if (now != _chosen) _until = 0;
        else if (retreat != _retreat) _until = Time.GetTicksMsec() + HoldMs;
        (_chosen, _retreat) = (now, retreat);
        return Time.GetTicksMsec() < _until;
    }

    /// <summary>Släpper spärren. Svaret är om den höll något.</summary>
    public bool Release()
    {
        bool held = Time.GetTicksMsec() < _until;
        _until = 0;
        return held;
    }
}
