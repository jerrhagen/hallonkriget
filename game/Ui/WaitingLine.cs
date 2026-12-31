using System;
using System.Collections.Generic;
using System.Linq;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// En rad som väntar på sin tur sedan At. Now: den ska fram genast, också under ett larm. Så är det med svaret på något som spelaren gjorde.
/// Keeps: den blir aldrig för gammal, som det ett uppdrag berättar och hur ett slag gick. First: den går före de andra, men efter dem av
/// samma slag som redan väntar.
/// </summary>
public sealed record Queued<T>(T Item, double At, bool Now = false, bool Keeps = false, bool First = false);

/// <summary>
/// Berättarens kö. Högst Most rader väntar, och ett vanligt besked får vänta Attention.Stale sekunder: sedan står det bara i loggen. Tiden
/// går bara när någon hade kunnat läsa det, alltså inte i paus. Utan Godot, så att den provas av sim.tests (Advice).
/// </summary>
public sealed class WaitingLine<T>
{
    /// <summary>Så många får vänta på en gång. Blir de fler är den äldsta gammal. De som aldrig blir för gamla räknas inte.</summary>
    public const int Most = 2;

    private readonly List<Queued<T>> _line = new();
    private double _clock;

    public IReadOnlyList<Queued<T>> Line => _line;

    /// <summary>running: matchen går, och raden har en plats att synas på.</summary>
    public void Update(double seconds, bool running)
    {
        if (running) _clock += seconds;
    }

    public void Add(T item, bool first = false, bool now = false, bool keeps = false)
    {
        var w = new Queued<T>(item, _clock, now, keeps, first);
        _line.Insert(first ? _line.TakeWhile(o => o.First).Count() : _line.Count, w);
        while (_line.Count(o => !o.Keeps && !o.Now) > Most) _line.Remove(_line.Where(o => !o.Keeps && !o.Now).MinBy(o => o.At)!);
    }

    /// <summary>Raden blev undanskjuten innan den gick att läsa: den står först igen.</summary>
    public void PutBack(Queued<T> w) => _line.Insert(0, w);

    /// <summary>Nästa rad som får synas, eller null. Den står inte längre i kön.</summary>
    public Queued<T>? Take(Func<Queued<T>, bool> may)
    {
        _line.RemoveAll(w => !w.Now && !w.Keeps && _clock - w.At > Attention.Stale);
        var next = _line.Find(w => w.Now || may(w));
        if (next is not null) _line.Remove(next);
        return next;
    }

    public void Clear() => _line.Clear();
}
