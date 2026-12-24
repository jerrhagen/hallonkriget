namespace Hallonkriget.Net;

/// <summary>
/// Mäter hur stort försprång listorna behöver för att alltid hinna fram. För varje steg: när kom den sista listan, jämfört
/// med när steget skulle köras? Det som mäts är det som spelar roll, så fördröjning, jitter, tappade paket, låg bildfrekvens
/// och klockor som går olika räknas alla med utan att någon behöver veta vilket det är.
/// </summary>
internal sealed class NeedMeter
{
    private const int Window = 25;
    private readonly List<int> _samples = new();
    private int _next, _from;

    /// <summary>
    /// Försprånget som hade räckt för alla de senaste stegen utom ett, i millisekunder. Det sämsta räknas inte: ett enda hack
    /// ska inte göra spelet segare för alla.
    /// </summary>
    public int Need => _samples.Count < 5 ? 0 : _samples.OrderByDescending(n => n).ElementAt(1);

    public void Clear() => (_next, _from) = (0, 0);

    /// <summary>Försprånget har ändrats. Listorna som redan är på väg gjordes med det gamla och säger inget om det nya.</summary>
    public void LeadChanged(int step) => _from = Math.Max(_from, step);

    /// <summary>Anropas varje bildruta, efter det att meddelandena har kommit och före tickarna.</summary>
    public void Observe(Lockstep game, int position, long stalledMs, int leadMs, bool judge)
    {
        _next = Math.Max(_next, game.NextStep);
        while (_next < game.NextStep + Lockstep.MaxStepsAhead && game.IsComplete(_next))
        {
            if (judge && _next >= _from)
            {
                _samples.Add(leadMs - ((_next + 1) * NetSession.TickMs - position) + (int)stalledMs);
                if (_samples.Count > Window) _samples.RemoveAt(0);
            }
            _next++;
        }
    }
}

/// <summary>
/// Håller en gästs klocka i takt med värdens. Skillnaden arbetas in genom att spelet går lite fortare eller långsammare, så
/// lite att det inte syns.
/// </summary>
internal sealed class ClockFollower
{
    private readonly List<int> _behind = new();

    /// <summary>Värden var på hostPosition när svaret skickades, och det tog en halv rundresa att komma hit.</summary>
    public void Heard(int hostPosition, int rttMs, int position)
    {
        _behind.Add(hostPosition + rttMs / 2 - position);
        if (_behind.Count > 5) _behind.RemoveAt(0);
    }

    public void Clear() => _behind.Clear();

    /// <summary>Spelets fart, i förhållande till klockan.</summary>
    public double Rate
    {
        get
        {
            if (_behind.Count < 3) return 1;
            int behind = _behind.OrderBy(b => b).ElementAt(_behind.Count / 2);
            return behind > 500 ? 1.3 : behind < -500 ? 0.7 : 1 + behind / 3000.0;
        }
    }
}
