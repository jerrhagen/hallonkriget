using System;
using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.Ui;

/// <summary>Det som är ett larm, viktigast först.</summary>
public enum AlarmKind
{
    /// <summary>Någon står vid dörren till ett förråd. Utan förråd är kriget förlorat.</summary>
    Store,

    /// <summary>Grannen har snart vunnit vid hallonsnåret.</summary>
    Thicket,

    /// <summary>Någon står vid dörren till ett annat av våra hus.</summary>
    House,

    /// <summary>Fåglar på trappan: den som arbetar i huset går snart hem.</summary>
    Birds,

    /// <summary>En armé är på väg hit.</summary>
    Army,

    /// <summary>Algot eller Holger ger snart upp, eller har just gjort det.</summary>
    Hero,

    /// <summary>En grupp i strid ger snart upp.</summary>
    Group,
}

/// <summary>
/// Ett läge där något går förlorat nu. Key säger vilket det är, så att samma läge är samma larm nästa gång det räknas. Left är sekunderna som
/// är kvar, eller -1. Går Stage upp är det så mycket mer bråttom att det ska synas igen, också för den som har varit där. Most är hur länge
/// det syns som mest, i sekunder, när det inte går att göra något åt det. House är huset det gäller, eller -1: står någon vid dörren är det
/// inte längre viktigt att de var på väg dit.
/// </summary>
public sealed record Alarm(AlarmKind Kind, string Key, TilePoint At, string Text, int Left = -1, int Stage = 0, double Most = double.MaxValue, int House = -1);

/// <summary>
/// Vilka larm som syns just nu. Ett larm syns tills läget är över eller spelaren har varit där, och minst så länge att det går att läsa. Den
/// som har varit där får inte samma larm igen förrän det har varit lugnt en stund. Utan Godot, så att den provas av sim.tests (Advice).
/// </summary>
public sealed class AlarmBook
{
    /// <summary>Så länge syns ett larm minst, i sekunder, också om läget går över under tiden.</summary>
    public const double Least = 6;

    /// <summary>Så länge ska platsen ha varit i bild för att spelaren ska ha varit där.</summary>
    public const double Visit = 3;

    /// <summary>Ett läge som har varit borta så länge är nytt nästa gång. Kortare än så är det samma som kommer och går.</summary>
    public const double Fresh = 30;

    /// <summary>I ett stort slag är grupp efter grupp nära att ge upp, och fåglarna går från trappa till trappa. Det sägs en gång på så lång tid.</summary>
    public const double Apart = 90;

    private sealed class Entry
    {
        public required Alarm Alarm;
        public double Shown, Seen, Absent;
        public bool Done, Told;
    }

    private readonly List<Entry> _entries = new();
    private readonly Dictionary<AlarmKind, double> _since = new();
    private readonly Dictionary<AlarmKind, string> _row = new();

    /// <summary>Pågår något av lägena, också om spelaren redan har varit där? Det som det inte går att göra något åt är slut när det har synts.</summary>
    public bool Any => _entries.Any(e => e.Absent == 0 && e.Shown < e.Alarm.Most);

    /// <summary>En rad per slag, viktigast först, och hur många till av samma slag.</summary>
    public IReadOnlyList<(Alarm Alarm, int More)> Rows { get; private set; } = Array.Empty<(Alarm, int)>();

    /// <summary>Det här är läget nu. watches: är platsen i bild? Svarar true när ett nytt larm syns.</summary>
    public bool Update(double seconds, IReadOnlyList<Alarm> now, Func<TilePoint, bool> watches)
    {
        bool raised = false;
        foreach (var kind in _since.Keys.ToList()) _since[kind] += seconds;
        foreach (var e in _entries.Where(e => !e.Done))
        {
            e.Shown += seconds;
            if (watches(e.Alarm.At)) e.Seen += seconds;
        }
        foreach (var e in _entries)
            if (now.All(a => a.Key != e.Alarm.Key)) e.Absent += seconds;
        foreach (var a in now)
        {
            var e = _entries.Find(e => e.Alarm.Key == a.Key);
            if (e is not null && e.Absent < Fresh && a.Stage <= e.Alarm.Stage)
            {
                (e.Alarm, e.Absent) = (a with { Stage = e.Alarm.Stage }, 0);
                continue;
            }
            if (e is not null) _entries.Remove(e);
            bool silent = a.Kind is AlarmKind.Group or AlarmKind.Birds && _since.GetValueOrDefault(a.Kind, Apart) < Apart;
            _entries.Add(new Entry { Alarm = a, Done = silent });
            if (silent) continue;
            _since[a.Kind] = 0;
            raised = true;
        }
        foreach (var e in _entries)
            e.Done |= IsOutrun(e, now) || e.Shown >= Least && (e.Absent > 0 || e.Seen >= Visit) || e.Shown >= e.Alarm.Most;
        _entries.RemoveAll(e => e.Done && e.Absent >= Fresh);
        Sort();
        return raised;
    }

    /// <summary>Ett viktigare larm om samma hus tar platsen genast, också från en rad som nyss kom upp.</summary>
    private static bool IsOutrun(Entry e, IReadOnlyList<Alarm> now) => e.Alarm.House >= 0 && now.Any(a => a.House == e.Alarm.House && a.Kind < e.Alarm.Kind);

    /// <summary>Har det nyss varnats för en armé på väg mot huset? Då är den som ställer sig vid dörren ingen som bara går förbi.</summary>
    public bool IsExpected(int house) => _entries.Any(e => e.Alarm.Kind == AlarmKind.Army && e.Alarm.House == house && e.Absent < Fresh);

    /// <summary>
    /// Larmen på de översta raderna som inte har berättats än. Vart och ett svarar den med en gång, när det först får en rad: kommer det ett
    /// till medan det förra ligger kvar är bara det nya något att säga.
    /// </summary>
    public IReadOnlyList<Alarm> Untold(int rows)
    {
        var fresh = new List<Alarm>();
        foreach (var (alarm, _) in Rows.Take(rows))
        {
            if (_entries.Find(e => e.Alarm.Key == alarm.Key) is not { Told: false } e) continue;
            e.Told = true;
            fresh.Add(alarm);
        }
        return fresh;
    }

    /// <summary>Spelaren har tryckt på larmet och är på väg dit.</summary>
    public void Visited(Alarm alarm)
    {
        foreach (var e in _entries) e.Done |= e.Alarm.Key == alarm.Key;
        Sort();
    }

    public void Clear()
    {
        _entries.Clear();
        _since.Clear();
        _row.Clear();
        Rows = Array.Empty<(Alarm, int)>();
    }

    private void Sort()
    {
        Rows = _entries.Where(e => !e.Done).GroupBy(e => e.Alarm.Kind).OrderBy(g => g.Key).Select(g => (Pick(g), g.Count() - 1)).ToList();
        _row.Clear();
        foreach (var (alarm, _) in Rows) _row[alarm.Kind] = alarm.Key;
    }

    /// <summary>
    /// Det som pågår, helst det som redan stod på raden: annars byter den text medan någon läser. Sedan det som det är mest bråttom med.
    /// </summary>
    private Alarm Pick(IGrouping<AlarmKind, Entry> kind) => kind.OrderBy(e => e.Absent > 0).ThenBy(e => _row.GetValueOrDefault(kind.Key) != e.Alarm.Key)
        .ThenBy(e => e.Alarm.Left < 0 ? int.MaxValue : e.Alarm.Left).First().Alarm;
}
