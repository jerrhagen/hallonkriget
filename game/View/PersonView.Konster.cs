using System;
using Godot;
using Hallonkriget.Game.Audio;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.View;

/// <summary>
/// Stridens egna rörelser: ett annat slag, en snurr med räfsan, en fint, en parering som nästan går fel, och någon gång något som är
/// roligt på riktigt (Flourishes säger vilka som finns och hur ofta de kommer). Bara utseende: simuleringen bestämmer när ett slag tar.
///
/// En konst som är längre än det vanliga slaget börjar tidigare eller håller på längre efteråt. Träffen kommer i samma bildruta som
/// den skulle ha gjort ändå, och får konsten inte plats blir det ett vanligt slag. Valet räknas ur ticket då slaget ska ta, personens
/// nummer och matchens frö, och aldrig ur bildrutor eller kameran.
/// </summary>
public partial class PersonView
{
    /// <summary>Så många tick före träffen bestäms slaget: lite mer än den längsta ansatsen.</summary>
    private const int PlansAhead = 13;

    /// <summary>Så stor del av slagen är av ett annat slag, och så stor del är konster. De roliga följer Flourishes.ComicChance.</summary>
    private const float OtherStrikes = 0.18f, Tricks = 0.065f;

    /// <summary>Så stor del av pareringarna är något annat än den vanliga.</summary>
    private const float OddParries = 0.3f;

    /// <summary>Under så mycket av humöret (procent) håller man på att förlora och gör inga konster: det ska synas vem det är.</summary>
    private const int Losing = 40;

    private (Flourish What, DollMotion Motion)? _plan;
    private int _plannedFor = -1, _busyUntil, _doneFrom, _guardsUntil, _reservedFor = -1;

    /// <summary>Den egna rörelsen som spelas, eller den senaste.</summary>
    private string? _art;

    private int _foughtAt = -1000, _celebrateAt = -1;

    /// <summary>Resten av en konst efter träffen får vika för nästa slag, och för den som ska gå.</summary>
    private bool MayCut => _art is not null && _doll.Motion == _art && !_doll.WindingUp;

    private static int Ticks(int frames) => Mathf.CeilToInt(frames * GameState.TicksPerSecond / Klippdocka.Fps);

    /// <summary>
    /// Räknar i tick hur länge rörelsen håller på, och när träffen är gjord. Figurens egen klocka går i bildrutor och är inte likadan hos
    /// två spelare, så om nästa slag blir en konst får aldrig bero på den.
    /// </summary>
    private void Busy(string motion, int from = 0)
    {
        if (_doll.Find(motion) is not { } m) return;
        _doneFrom = State.TickCount + Ticks(Math.Max(0, m.Hit - from));
        _busyUntil = State.TickCount + Ticks(m.Frames - from);
    }

    /// <summary>
    /// Det vanliga slaget är på väg. Figuren kan vara upptagen av en parering och börja någon bildruta senare, så tiden räknas från när
    /// simuleringen slår.
    /// </summary>
    private void Reserve(int lands)
    {
        if (_reservedFor == lands || _doll.Find(_doll.Figure.Strike) is not { } m) return;
        (_reservedFor, _doneFrom, _busyUntil) = (lands, lands, lands + Ticks(m.Frames - m.Hit));
    }

    /// <summary>
    /// Slaget som är på väg: null för det vanliga. Bestäms en gång per slag, när det är så långt kvar som den längsta ansatsen tar.
    /// </summary>
    private (Flourish What, DollMotion Motion)? Plan(UnitDef u)
    {
        int tick = State.TickCount, lands = tick + Person.StrikeTimer;
        if (Person.StrikeTimer > PlansAhead) return null;
        if (_plannedFor == lands) return _plan;
        (_plannedFor, _plan) = (lands, null);
        if (Flourishes.Staged?.Invoke(this) is { } staged) return _plan = _doll.Find(staged) is { Hit: >= 0 } shown ? (new Flourish(staged, Flair.Other), shown) : null;
        // Hönan som har slut på ägg nyps
        var kinds = Flourishes.For(Hen && Person.Shots == 0 ? "nyps" : Canes ? "kappslag" : _doll.Figure.Strike);
        if (kinds.Count == 0) return null;
        var r = new TileRandom(Person.Id + _world.Flourishes.Seed * 31, lands, 78);
        float draw = r.Next(), which = r.Next();
        bool loses = Person.Mood * 100 < State.MaxMood(Person) * Losing;
        float comic = loses ? 0 : _world.Flourishes.ComicChance(_to), trick = loses ? 0 : Tricks;
        var flair = draw < comic ? Flair.Comic : draw < comic + trick ? Flair.Trick : draw < comic + trick + OtherStrikes ? Flair.Other : (Flair?)null;
        if (flair is not { } wanted) return null;
        if (Flourishes.Pick(kinds, wanted, which, f => CanDo(f) && HasTime(f)) is not { } what) return null;
        return _plan = (what, _doll.Find(what.Name)!);
    }

    private bool CanDo(Flourish f) => _doll.Can(f.Name) && (f.Name switch
    {
        // Byxklämman sitter bara på den som cyklar
        "rafsslag_klamma" => _ride == Ride.Foot,
        _ => !f.Name.EndsWith("_lock") || _doll.HasShield,
    });

    /// <summary>
    /// Får konsten plats? Ansatsen ska rymmas efter det hen gör nu, och ingen ska slå på hen medan hen snurrar räfsan eller plockar upp
    /// mössan. I det vanliga slagets egna tick är alla lika öppna som alltid.
    /// </summary>
    private bool HasTime(Flourish f)
    {
        var m = _doll.Find(f.Name)!;
        int left = Person.StrikeTimer, windUp = Ticks(m.Hit), plain = Ticks(_doll.WindUp), after = Ticks(m.Frames - m.Hit);
        // Traktorn och katapulten börjar först när simuleringen räknar slaget (PerformNow)
        if (_wagon is { IsBike: false } && (m.Hit <= 1 || _doll.Can("ladda"))) return true;
        if (windUp > left + 1 || State.TickCount + left - windUp < _busyUntil) return false;
        // En ko, en sugga och det som har hjul bryr sig knappt om ett slag
        if (Heavy || _wagon is { IsBike: false }) return true;
        if (windUp > plain && _world.Flourishes.ExpectsBlow(Person.Id, left - windUp, left - plain)) return false;
        return after <= 7 || !_world.Flourishes.ExpectsBlow(Person.Id, left + 1, left + after - 3);
    }

    /// <summary>Börjar konsten, om ingen i närheten nyss gjorde något liknande. Så långt in i den att träffen kommer när simuleringen räknar slaget.</summary>
    private bool Perform(Flourish what, DollMotion motion)
    {
        if (State.TickCount < Math.Max(_busyUntil, _guardsUntil) || _doll.WindingUp || !_world.Flourishes.Take(what, _to)) return false;
        int from = Mathf.Max(0, motion.Hit - Mathf.RoundToInt(Person.StrikeTimer * Klippdocka.Fps / GameState.TicksPerSecond));
        // Så långt in ser det ut som ett ryck
        if (from > 2) return false;
        Show(what.Name, from);
        return true;
    }

    /// <summary>
    /// Traktorn stöter direkt när simuleringen räknar slaget, och katapulten skjuter först då. De har ingen ansats att börja i förväg, så
    /// deras egna rörelser tar vid här.
    /// </summary>
    private bool PerformNow()
    {
        if (_plan is not { } own || State.TickCount - _plannedFor > 2 || own.Motion.Hit > _doll.WindUp) return false;
        _plan = null;
        if (!_world.Flourishes.Take(own.What, _to)) return false;
        Show(own.What.Name);
        return true;
    }

    /// <summary>Hur katapulten laddas den här gången. Den som hänger i armen har sin plats på vagnens ena sida, och den byts när bilden är spegelvänd.</summary>
    private string Reload()
    {
        const string plain = "ladda";
        var hangs = Flourishes.Hangs;
        if (!_doll.Can(hangs.Name) || _doll.Mirrored && _doll.View != DollView.Side) return plain;
        if (Flourishes.Staged?.Invoke(this) is { } staged && staged != hangs.Name) return plain;
        var r = new TileRandom(Person.Id + _world.Flourishes.Seed * 31, State.TickCount + Person.StrikeTimer, 81);
        if (Flourishes.Staged is null && (!r.Chance(_world.Flourishes.ComicChance(_to)) || !_world.Flourishes.Take(hangs, _to))) return plain;
        Flourishes.Watch?.Invoke(this, hangs.Name, _to);
        return hangs.Name;
    }

    private void Show(string motion, int from = 0)
    {
        _art = motion;
        _doll.PlayOnce(motion, from);
        Busy(motion, from);
        Flourishes.Watch?.Invoke(this, motion, _to);
    }

    /// <summary>Den som ska gå vidare låter bli resten: ingen glider fram medan hen torkar sig om pannan.</summary>
    private void CutShort(bool leaves)
    {
        if (!leaves || _art is null) return;
        _busyUntil = Math.Min(_busyUntil, Math.Max(State.TickCount, _doneFrom));
        if (_doll.Striking && MayCut) _doll.EndOnce();
    }

    /// <summary>
    /// Hur hen värjer sig om hen hinner få upp sin gard mot slaget som simuleringen just räknade: null för det vanliga. De egna
    /// pareringarna är längre och görs bara när det är gott om tid till hens eget slag.
    /// </summary>
    private string? ChooseParry(int tick, int by)
    {
        _guardsUntil = tick + 4;
        if (Person.Unit < 0 || _doll.Figure.Hold != "vapen" || Person.Mood * 100 < State.MaxMood(Person) * Losing) return null;
        if (Flourishes.Staged?.Invoke(this) is { } staged && staged.StartsWith("parera")) return staged;
        var r = new TileRandom(Person.Id + _world.Flourishes.Seed * 31, tick, 79);
        if (!r.Chance(OddParries)) return null;
        var flair = r.Chance(0.12f) ? Flair.Comic : Flair.Trick;
        var what = Flourishes.Pick(Flourishes.ParryKinds, flair, r.Next(), f => _doll.Can(f.Name) && f.Name.EndsWith("_lock") == _doll.HasShield);
        if (what is null || (Person.StrikeTimer - 5) * Klippdocka.Fps < _doll.Find(what.Name)!.Frames * GameState.TicksPerSecond) return null;
        return _world.Flourishes.Take(what, _to) ? what.Name : null;
    }

    /// <summary>Har kastrullen på huvudet: ett slag som tar i den låter därefter.</summary>
    private bool WearsPan => _doll.Figure.Name.StartsWith("t_rafsbrigaden");

    // ---- När det är över ----

    /// <summary>
    /// De har vunnit: ingen kvar att slåss med, och någon av de andra gav upp alldeles nyss. Några av dem lyfter räfsan eller mössan, var
    /// och en när det faller sig, och de andra pustar ut. Den som är slut som artist jublar inte.
    /// </summary>
    private void Celebrate(GameState state, Group? group, bool walking)
    {
        if (Person.Unit < 0 || Person.Role != PersonRole.Soldier) return;
        CheerForHouse(state.TickCount);
        if (Person.Foe >= 0 || Person.FoeBuilding >= 0)
        {
            (_foughtAt, _celebrateAt) = (state.TickCount, -1);
            return;
        }
        int since = state.TickCount - _foughtAt;
        if (since > 90) return;
        var r = new TileRandom(Person.Id + _world.Flourishes.Seed * 31, _foughtAt, 80);
        float when = r.Next(), draw = r.Next(), which = r.Next();
        if (since == 12)
        {
            // En ensam jublar alltid, och av en hel grupp ungefär varannan
            bool alone = group is null || group.Members.Count < 4;
            _celebrateAt = draw < (alone ? 0.95f : 0.5f) && Won(state, group) && Person.Mood * 100 >= state.MaxMood(Person) * 25 ? _foughtAt + 13 + (int)(when * 32) : -1;
        }
        if (_celebrateAt < 0 || state.TickCount < _celebrateAt) return;
        _celebrateAt = -1;
        if (walking || _doll.Striking || Person.PauseTicks > 0 || Quitting || Afoot && _ride != Ride.Foot && Cycles(_data.Units[Person.Unit])) return;
        if (Flourishes.Staged?.Invoke(this) is { } staged && _doll.Can(staged))
        {
            Show(staged);
            return;
        }
        var flair = draw < 0.05f ? Flair.Comic : draw < 0.28f ? Flair.Trick : Flair.Other;
        var what = Flourishes.Pick(Flourishes.WinKinds, flair, which, CanWin) ?? Flourishes.Pick(Flourishes.WinKinds, Flair.Trick, which, CanWin);
        if (what is null) return;
        if (_world.Flourishes.Take(what, _to)) Show(what.Name);
        else if (Flourishes.Pick(Flourishes.WinKinds, Flair.Other, which, CanWin) is { } plain) Show(plain.Name);
    }

    /// <summary>Ingen i gruppen slåss längre, och någon av de andra har gett upp i närheten.</summary>
    private bool Won(GameState state, Group? group)
    {
        if (!_world.Flourishes.Beat(state, Person.Tile, Person.Owner)) return false;
        if (group is not null)
            foreach (int m in group.Members)
                if (_world.PersonById(m) is { Foe: >= 0 }) return false;
        return true;
    }

    /// <summary>Segergesten ska passa det hen har i händerna: räfsan, locket, bössan eller ingenting.</summary>
    private bool CanWin(Flourish f)
    {
        if (!_doll.Can(f.Name)) return false;
        string hold = _doll.Figure.Hold;
        return f.Name switch
        {
            "seger_mossa_gevar" => hold == "axel",
            "seger_mossa_hand" => hold is not ("vapen" or "axel") && _doll.HandFree('B'),
            "seger_mossa_vapen" => hold == "vapen" && !_doll.HasShield,
            _ => hold == "vapen" && f.Name.EndsWith("_lock") == _doll.HasShield,
        };
    }

    // ---- För provscenen ----

    private ulong _struckFrame, _earlyFrame;

    /// <summary>Hur många bildrutor efter simuleringens slag träffen syns: noll för den som är i takt, mindre än noll för den som var före.</summary>
    private void TimeTheHit(bool counted)
    {
        if (Flourishes.Timed is null) return;
        ulong now = Engine.GetProcessFrames();
        if (!counted)
        {
            _earlyFrame = now;
            return;
        }
        int late = (int)(now - _struckFrame);
        if (late == 0 && now - _earlyFrame < 30) late = -(int)(now - _earlyFrame);
        _earlyFrame = 0;
        Flourishes.Timed(this, MayCut || _doll.Motion == _art ? _art : null, late);
    }

    // ---- Det som hörs och syns i en konst ----

    /// <summary>Något i rörelsen ska höras eller synas i den här bildrutan (tecken i art/people/konster.py och art/animals/egna.py).</summary>
    private void Cued(string name)
    {
        if (!Visible || HeroCue(name)) return;
        switch (name)
        {
            // Något faller i gräset: räfsan, eller den som gjorde en volt landar
            case "landar":
                _world.Effects.KickUp(Position + Ahead(4), 0.8f);
                GameAudio.Hear("steg", Position, SoundKind.Combat);
                break;
            case "duns":
                _world.Effects.KickUp(Position + Ahead(14), 0.7f);
                GameAudio.Hear("spade", Position, SoundKind.Combat, quieter: 6);
                break;
            // Räfsans skaft mot näsan, och räfsan på tårna. Sedan faller den omkull
            case "nasan" or "tan":
                _world.Effects.Smack(Position + Ahead(5), Tall * (name == "nasan" ? 0.8f : 0.12f));
                GameAudio.Hear("nasan", Position, SoundKind.Combat, quieter: name == "nasan" ? 0 : 3);
                break;
            case "faller":
                GameAudio.Hear("rafsa_faller", Position, SoundKind.Combat);
                break;
            case "oj":
                GameAudio.Cry(Person, Position);
                break;
            case "hurra":
                GameAudio.Cheer(Person, Position);
                break;
            case "spott":
                GameAudio.Hear("spott", Position, SoundKind.Combat);
                break;
            // Mössan far av, dammas mot låret och svingas av den som har vunnit
            case "mossan_ner":
                GameAudio.Hear("mossa_ner", Position, SoundKind.Combat);
                break;
            case "mossan_damm" or "mossan_pa":
                GameAudio.Hear("mossa_damm", Position, SoundKind.Combat, quieter: name == "mossan_pa" ? 4 : 0);
                break;
            case "mossan_svep":
                GameAudio.Hear("mossa_svep", Position, SoundKind.Combat);
                break;
            case "lock":
                GameAudio.Hear("lock", Position, SoundKind.Combat, quieter: 3);
                break;
            // Rekylen satte hen på ändan i gräset
            case "sitter":
                GameAudio.Hear("steg", Position, SoundKind.Combat);
                _world.Effects.KickUp(Position - Ahead(8), 0.9f);
                break;
            // Tänderna släpper till slut, med en tuva
            case "lossnar":
                GameAudio.Hear("tjuga_ur", Position, SoundKind.Combat);
                _world.Effects.KickUp(Position + Ahead(24), 1);
                break;
            // Byxbenet ger sig, och gåsen sätter sig
            case "river":
                GameAudio.Hear("riv", Position, SoundKind.Combat);
                break;
            // Traktorn baktänder, ångpiskans ventil pyser, Brunte frustar, hönan har värpt och gåsen slår med vingarna
            case "smaller":
                GameAudio.Hear("baktandning", Position, SoundKind.Combat);
                break;
            case "pyser":
                GameAudio.Hear("ventil", Position, SoundKind.Combat);
                break;
            case "frustar":
                GameAudio.Hear("frusta", Position, SoundKind.Combat);
                break;
            case "agget":
                GameAudio.Hear("hona", Position, SoundKind.Combat);
                break;
            case "flax":
                GameAudio.Hear("prassel", Position, SoundKind.Combat);
                _world.Effects.KickUp(Position, 0.8f);
                break;
            // Röken ur pipan på bössan
            case "blas":
                _world.Effects.Puff(Position + Ahead(15), Tall * 0.95f, 0.45f, exhaust: true);
                break;
        }
    }
}
