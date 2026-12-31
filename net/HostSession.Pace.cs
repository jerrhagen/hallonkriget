using Hallonkriget.Sim.Commands;

namespace Hallonkriget.Net;

/// <summary>
/// Det värden bestämmer om matchens gång: försprånget, pausen, hur länge man väntar på den som saknas, när den som har räknat
/// ikapp får sin gård, och vem som får höra vad.
/// </summary>
public sealed partial class HostSession
{
    /// <summary>Så länge får en gäst vara tyst innan den räknas som borta. Den hörs av fyra gånger i sekunden.</summary>
    private const int QuietMs = 3_000;

    private const int StatusEveryMs = 500;

    /// <summary>Marginalen över det uppmätta behovet, och hur mycket försprånget får växa på en gång.</summary>
    private const int LeadMarginMs = 15, LeadStepMs = 120;

    /// <summary>Så länge ska ett kortare försprång ha räckt innan det kortas, och så mycket kortas det varje gång.</summary>
    private const int LeadCalmMs = 8_000, LeadShrinkMs = 20;

    /// <summary>Nedräkningen efter en paus.</summary>
    public const int ResumeMs = 3_000;

    /// <summary>Så mycket längre väntar matchen när någon ber om det.</summary>
    public const int WaitLongerMs = 60_000;

    /// <summary>Hur nära värden den ska ha räknat som får tillbaka sin gård.</summary>
    private const int CaughtUpMs = 600;

    private long _lastStatus, _calmSince, _resumeAt = -1;
    private int _statusRevision, _extraPatience;
    private bool _statusDue;

    protected override void OnUpdate()
    {
        if (Phase == SessionPhase.Playing)
        {
            if (_gathering) FinishGathering();
            if (Phase != SessionPhase.Playing) return;
            if (!_gathering) TakeOverTheMissing();
            GiveBack();
            if (_resumeAt >= 0 && Now >= _resumeAt)
            {
                _resumeAt = -1;
                SetStatus(Status with { PausedBy = -1, ResumeInMs = -1 });
                _statusDue = true;
            }
        }
        if (Phase is not (SessionPhase.Playing or SessionPhase.Lobby) || (!_statusDue && Now - _lastStatus < StatusEveryMs)) return;
        if (Phase == SessionPhase.Playing && Now - _lastStatus >= StatusEveryMs) SetLead();
        PublishStatus();
    }

    // ---- Försprånget ----

    /// <summary>
    /// Försprånget när matchen börjar: från den ena gästen till värden och ut till den andra, för de två som har längst väg.
    /// Sedan mäts det.
    /// </summary>
    private int FirstLead()
    {
        var ways = _seats.Where(s => s.Peer >= 0).Select(s => (s.Rtt == 0 ? 150 : s.Rtt) / 2).OrderByDescending(ms => ms).Take(2).ToList();
        return Math.Clamp(ways.Sum() + 60, MinLeadMs, MaxLeadMs);
    }

    /// <summary>
    /// Räcker försprånget inte för någon växer det genast. Kortare blir det först när ett kortare har räckt för alla en stund, och
    /// lite i taget, så att ingen märker det.
    /// </summary>
    private void SetLead()
    {
        int need = Need;
        foreach (var seat in _seats)
            if (seat.Peer >= 0 && Now - seat.LastHeard < QuietMs) need = Math.Max(need, seat.Need);
        int wanted = Math.Clamp(need + LeadMarginMs, MinLeadMs, MaxLeadMs), lead = Status.LeadMs;
        if (wanted >= lead - LeadShrinkMs)
        {
            _calmSince = Now;
            if (wanted > lead) SetStatus(Status with { LeadMs = Math.Min(wanted, lead + LeadStepMs) });
        }
        else if (Now - _calmSince >= LeadCalmMs) SetStatus(Status with { LeadMs = Math.Max(wanted, lead - LeadShrinkMs) });
    }

    private void PublishStatus()
    {
        (_lastStatus, _statusDue) = (Now, false);
        var status = Status with
        {
            Revision = ++_statusRevision,
            ResumeInMs = _resumeAt < 0 ? -1 : (int)(_resumeAt - Now),
            PatienceMs = PatienceLeft(),
            Players = Enumerable.Range(0, _seats.Count).Select(LinkOf).ToArray(),
            Round = Round,
        };
        SetStatus(status);
        SendToOthers(status);
    }

    private PlayerLink LinkOf(int player)
    {
        var seat = _seats[player];
        if (seat.IsComputer || seat.Left) return new PlayerLink(LinkState.Computer);
        if (player == (Phase == SessionPhase.Lobby ? 0 : HostSeat)) return new PlayerLink(LinkState.Here);
        bool here = seat.Peer >= 0 && Now - seat.LastHeard < QuietMs;
        int done = Position <= 0 ? 1000 : (int)Math.Clamp(seat.Position * 1000L / Position, 0, 1000);
        if (Game?.IsHuman(player) == false) return here ? new PlayerLink(LinkState.CatchingUp, seat.Rtt, done) : new PlayerLink(LinkState.Computer);
        if (!here) return new PlayerLink(LinkState.Gone);
        return Game is not null && seat.Position < Position - 3_000 ? new PlayerLink(LinkState.CatchingUp, seat.Rtt, done) : new PlayerLink(LinkState.Here, seat.Rtt);
    }

    // ---- Den som saknas ----

    /// <summary>
    /// De som är borta från gården tillsammans med den som saknas, och den själv. Sitter ingen kvar där går de på samma gång, annars
    /// skulle matchen vänta en gång till på den vars listor råkade räcka några steg längre. Sitter någon kvar går bara den som saknas.
    /// </summary>
    private List<int> GoingWith(int player)
    {
        var missing = Game!.Missing();
        var mates = Game.MatesOf(player).Where(Game.IsHuman).ToList();
        return mates.All(p => p != HostSeat && (missing.Contains(p) || LinkOf(p).State == LinkState.Gone)) ? mates.Prepend(player).ToList() : new List<int> { player };
    }

    /// <summary>
    /// Så länge väntar vi till på den som saknas. Är alla på gården borta får den som försvann sist också sin tid. Den som inte saknas än
    /// har vi väntat på sedan den hördes av sist.
    /// </summary>
    private long PatienceLeft(int player)
    {
        var missing = Game!.Missing();
        return GoingWith(player).Max(p => PatienceFor(_seats[p]) - (missing.Contains(p) ? StalledMs : Now - Math.Max(StalledSince, _seats[p].LastHeard)));
    }

    private int PatienceFor(Seat seat) => (seat.Peer >= 0 && Now - seat.LastHeard < QuietMs ? CatchUpPatienceMs : PatienceMs) + _extraPatience;

    /// <summary>Så länge väntar vi till på den som har kortast tid kvar, eller -1 när vi inte väntar.</summary>
    private int PatienceLeft()
    {
        if (Phase != SessionPhase.Playing) return -1;
        if (_gathering) return GatheringFor.Count == 0 || Alone ? -1 : (int)Math.Max(0, PatienceMs + _extraPatience - (Now - _gatheringSince));
        if (StalledSince < 0) return -1;
        var missing = Game!.Missing().Where(p => p != HostSeat).ToList();
        return missing.Count == 0 ? -1 : (int)Math.Max(0, missing.Min(PatienceLeft));
    }

    /// <summary>
    /// Väntar matchen på någon som inte har hörts av på 30 sekunder tar datorn över. Den som är tillbaka och räknar ikapp får
    /// en minut. Hinner den inte får den gården när den är klar.
    /// </summary>
    private void TakeOverTheMissing()
    {
        if (StalledSince < 0)
        {
            _extraPatience = 0;
            return;
        }
        foreach (int player in Game!.Missing())
            if (player != HostSeat && PatienceLeft(player) <= 0) TakeOverWithMates(player);
    }

    private void TakeOverWithMates(int player)
    {
        foreach (int p in GoingWith(player)) TakeOver(p);
    }

    /// <summary>
    /// Den som har räknat ikapp får sin gård av datorn. Kommandot ligger i vår egen lista, så alla kör det på samma tick, och
    /// Lockstep.ReturnLead steg senare gäller spelarens egna listor igen.
    /// </summary>
    private void GiveBack()
    {
        var game = Game!;
        for (int p = 0; p < _seats.Count; p++)
        {
            var seat = _seats[p];
            if (seat.IsComputer || p == HostSeat || seat.Peer < 0 || seat.ReturnGiven || game.IsHuman(p)) continue;
            // Listor från innan datorn tog över får inte råka gälla igen.
            if (!seat.Verified || seat.Position < Position - CaughtUpMs || game.NextStep <= game.LastTakeover(p) + Lockstep.MaxStepsAhead) continue;
            seat.ReturnGiven = true;
            game.Submit(CommandType.HumanReturns, p, 0, 0);
        }
    }

    private void OnChecksum(int player, Checksum m)
    {
        if (Game is not { } game) return;
        if (game.IsHuman(player))
        {
            game.AddChecksum(m);
            SendToOthers(m, except: _seats[player].Peer);
            return;
        }
        // På väg tillbaka: stämmer matchen med vår? Några fel kan vara kvar på vägen från innan hen började om.
        var seat = _seats[player];
        if (game.Agrees(m) is not { } same) return;
        if (same) seat.Verified |= m.Tick > game.LastTakeover(player);
        else if (++seat.Mismatches > 5 && seat.Peer >= 0) Refuse(seat.Peer, GoodbyeReason.Diverged);
    }

    // ---- Pausen, och det gästerna ber om ----

    public override void Request(Wish wish) => Carry(HostSeat, wish);

    private void Carry(int player, Wish wish)
    {
        if (Phase != SessionPhase.Playing) return;
        switch (wish)
        {
            case Wish.Pause when Status.PausedBy < 0:
                // En bit fram, så att beskedet hinner till alla och alla stannar på samma tick.
                SetStatus(Status with { PausedBy = player, PausedAt = ((Position + Status.LeadMs) / TickMs + 1) * TickMs, ResumeInMs = -1 });
                break;
            case Wish.Pause when _resumeAt >= 0:
                // Någon ångrade sig under nedräkningen.
                _resumeAt = -1;
                SetStatus(Status with { PausedBy = player, ResumeInMs = -1 });
                break;
            case Wish.Resume when Status.PausedBy >= 0 && _resumeAt < 0:
                _resumeAt = Now + ResumeMs;
                break;
            case Wish.WaitLonger when StalledSince >= 0 || _gathering:
                _extraPatience += WaitLongerMs;
                break;
            case Wish.LetComputer when _gathering:
                StopSearch();
                foreach (int p in GatheringFor) _gatheringFor.Remove(p);
                break;
            case Wish.LetComputer when StalledSince >= 0:
                foreach (int p in Game!.Missing())
                    if (p != HostSeat) TakeOverWithMates(p);
                break;
            default:
                return;
        }
        PublishStatus();
    }

    // ---- Det man säger ----

    protected override void SendTalk(NetMessage message)
    {
        if (message is Say say) Relay(HostSeat, say, say.Team);
        else if (message is Picked) RelayToFarm(HostSeat, message with { Round = Round });
        else Relay(HostSeat, message with { Round = Round }, toTeam: HasTeammates(HostSeat));
    }

    private void OnSay(int player, Say m)
    {
        string text = Clean(m.Text, NetCodec.MaxTextLength);
        if (text.Length == 0) return;
        var say = new Say((byte)player, m.Team, _seats[player].Slot.Name, text);
        Relay(player, say, say.Team);
        if (Hears(HostSeat, player, say.Team)) RaiseSaid(say);
    }

    private void OnMark(int player, Mark m)
    {
        if (Phase != SessionPhase.Playing) return;
        var mark = m with { Player = (byte)player, Round = Round };
        bool team = HasTeammates(player);
        Relay(player, mark, team);
        if (Hears(HostSeat, player, team)) RaiseMarked(mark);
    }

    /// <summary>Bara för dem som delar gård med den som valde.</summary>
    private void OnPicked(int player, Picked m)
    {
        if (Phase != SessionPhase.Playing) return;
        var picked = m with { Player = (byte)player, Round = Round };
        RelayToFarm(player, picked);
        if (ShareFarm(HostSeat, player)) RaisePicked(picked);
    }

    private bool ShareFarm(int a, int b) => _seats[a].Farm == _seats[b].Farm;

    /// <summary>Hör de ihop, för att de delar gård eller är i samma lag?</summary>
    private bool OnTheSameSide(int a, int b) => ShareFarm(a, b) || (_seats[a].Slot.Team != 0 && _seats[a].Slot.Team == _seats[b].Slot.Team);

    private bool HasTeammates(int player) => Enumerable.Range(0, _seats.Count).Any(i => i != player && OnTheSameSide(i, player));

    private bool Hears(int listener, int from, bool team) => !team || OnTheSameSide(listener, from);

    private void Relay(int from, NetMessage message, bool toTeam)
    {
        for (int i = 0; i < _seats.Count; i++)
            if (i != from && _seats[i].Peer >= 0 && Hears(i, from, toTeam)) Send(_seats[i].Peer, message);
    }

    private void RelayToFarm(int from, NetMessage message)
    {
        for (int i = 0; i < _seats.Count; i++)
            if (i != from && _seats[i].Peer >= 0 && ShareFarm(i, from)) Send(_seats[i].Peer, message);
    }
}
