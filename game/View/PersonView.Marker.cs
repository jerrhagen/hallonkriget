using Godot;
using Hallonkriget.Game.Audio;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.View;

/// <summary>
/// Hur folket visar att de märker det som händer (Notices). En gest ur art/people/gester.py läggs ovanpå väntan eller gången:
/// handen på mössan när regnet kommer, ryggen rak när huset är färdigt, en blick mot den som slåss, huvudet i backen på vägen hem.
/// Alla gör det inte, och de som gör det gör det var för sig. Slumpen räknas ur personens nummer och ticket då det hände.
/// </summary>
public partial class PersonView
{
    /// <summary>Så länge efter att regnet började eller slutade kan någon göra något åt det: den som hade händerna fulla låter bli sedan.</summary>
    private const int StillNews = 140;

    private int _rainSeen = -1, _drySeen = -1, _takenSeen = -1, _admiresFrom = -1, _greeted = -10000, _watchedAt = -10000, _beatenAt = -1;

    /// <summary>Striden hen står och ser på, eller null.</summary>
    private Vector2? _watches;

    /// <summary>Den som inte har något för sig tittar på striden i närheten.</summary>
    private Vector2? FightToWatch() =>
        Person.Unit < 0 && Person.Job == PersonJob.Idle && _world.Life.Waiting(Person.Id) is null && !_world.Life.Admires(Person.Id) ? _world.Notices.FightNear(_to) : null;

    /// <summary>Handen som är fri, som i gesternas namn: "_f", "_b" eller null.</summary>
    private string? FreeHand => _doll.HandFree('F') ? "_f" : _doll.HandFree('B') ? "_b" : null;

    /// <summary>Gör något av det som just har hänt, om hen står still eller går. Den som arbetar, äter eller slåss har annat att tänka på.</summary>
    private void React(GameState state, bool walking)
    {
        int tick = state.TickCount;
        if (Person.Job != PersonJob.ToHome) _beatenAt = -1;
        bool admires = _world.Life.Admires(Person.Id);
        if (!admires) _admiresFrom = -1;
        if (_watches is not null) _watchedAt = tick;
        if (_doll.Gesturing is not null || Person.Foe >= 0 && Person.CombatTicks > 0 || Person.StormTicks > 0) return;
        bool stands = !walking && _doll.Idle;
        if (!stands && !(walking && _doll.Steps)) return;
        if (Person.Job == PersonJob.ToHome)
        {
            if (walking) GoHomeBeaten(tick);
            return;
        }
        if (admires && stands)
        {
            PleasedWith(tick);
            return;
        }
        if (Person.Unit < 0 && Greet(tick, stands)) return;
        if (Rainy(tick, stands)) return;
        if (Person.Unit >= 0) return;
        if (stands) Bystander(state, tick);
        else Glance(tick);
    }

    /// <summary>Regnet kom, eller tog slut.</summary>
    private bool Rainy(int tick, bool stands)
    {
        var news = _world.Notices;
        if (news.RainAt >= 0 && news.RainAt != _rainSeen && news.RainAt > news.DryAt)
        {
            var r = new TileRandom(Person.Id, news.RainAt, 90);
            // Några känner den första droppen, och de andra kommer efter
            if (tick < news.RainAt + (int)(r.Next() * 80)) return false;
            _rainSeen = news.RainAt;
            if (tick - news.RainAt > StillNews) return false;
            float what = r.Next();
            if (!stands) return Do(what < 0.65f && FreeHand is { } holds ? "regn_hatt" + holds : "regn_duck");
            if (FreeHand is { } hand)
            {
                string[] kinds = { "regn_kolla", "regn_hatt", "regn_krage" };
                int first = what < 0.25f ? 0 : what < 0.65f ? 1 : 2;
                for (int i = 0; i < kinds.Length; i++)
                {
                    // Handen vid kragen är innanför den egna kroppen, så det kan två göra bredvid varandra
                    string kind = kinds[(first + i) % kinds.Length];
                    if (_world.Crowd.Take(kind, kind != "regn_krage", _to, tick) && Do(kind + hand)) return true;
                }
            }
            return Do("regn_duck");
        }
        if (news.DryAt >= 0 && news.DryAt != _drySeen && news.DryAt > news.RainAt)
        {
            var r = new TileRandom(Person.Id, news.DryAt, 91);
            if (tick < news.DryAt + (int)(r.Next() * 100)) return false;
            _drySeen = news.DryAt;
            if (!stands || tick - news.DryAt > StillNews || r.Chance(0.3f)) return false;
            float what = r.Next();
            if (what > 0.5f && FreeHand is { } hand && _world.Crowd.Take(what > 0.75f ? "mossa" : "regn_kolla", true, _to, tick)) return Do((what > 0.75f ? "mossa" : "regn_kolla") + hand);
            return _world.Crowd.Take("regn_skaka", false, _to, tick) && Do("regn_skaka");
        }
        return false;
    }

    /// <summary>Bygget är färdigt: hantlangarna rätar på ryggen, lyfter på mössan eller nickar åt det.</summary>
    private void PleasedWith(int tick)
    {
        if (_admiresFrom < 0) _admiresFrom = tick;
        var r = new TileRandom(Person.Id, _admiresFrom, 92);
        if (tick != _admiresFrom + 3 + (int)(r.Next() * 9)) return;
        float what = r.Next();
        // Handen i den egna ryggen kan ingen ta fel på, så dem får det vara flera av
        if (what < 0.5f && FreeHand is { } back && Do("rata" + back)) return;
        string kind = what < 0.8f ? "mossa" : "panna";
        if (what < 0.92f && FreeHand is { } hand && _world.Crowd.Take(kind, true, _to, tick) && Do(kind + hand)) return;
        Do("nicka");
    }

    /// <summary>Vinkar åt den som kör förbi på vägen, eller nickar med händerna fulla.</summary>
    private bool Greet(int tick, bool stands)
    {
        if (tick - _greeted < 600 || _world.Notices.Truck is not { } truck || _to.DistanceTo(truck) > Notices.Greets) return false;
        _greeted = tick;
        if (!new TileRandom(Person.Id, tick, 93).Chance(stands ? 0.8f : 0.4f)) return false;
        if (stands) Face(truck - _to);
        return Do(FreeHand is { } hand ? "vinka" + hand : "nicka");
    }

    /// <summary>Den som har stått och sett på: hajar till när det börjar, och jublar eller skakar på huvudet när det är över.</summary>
    private void Bystander(GameState state, int tick)
    {
        if (_world.Notices.TakenNear(_to) is { } taken && taken.Tick != _takenSeen)
        {
            _takenSeen = taken.Tick;
            if (taken.From == Person.Owner && FreeHand is { } hand && _world.Crowd.Take("oj", true, _to, tick) && Do("oj" + hand))
            {
                GameAudio.Cry(Person, Position);
                return;
            }
        }
        int since = tick - _watchedAt;
        if (_watches is not null || since > 60) return;
        var r = new TileRandom(Person.Id, _watchedAt, 94);
        if (since < 12 + (int)(r.Next() * 12)) return;
        if (_world.Flourishes.Won(state, Person.Tile, Person.Owner) is { } won && r.Chance(0.75f))
        {
            string cheer = "seger_mossa_" + _doll.Figure.Hold;
            if (!won) Do("skaka_pa_huvudet");
            else if (since > 45 || !_doll.HandFree('B') || !_doll.Can(cheer)) Do("nicka");
            // Den bredvid får gärna klia sig samtidigt, men två som jublar tätt ihop gör det var för sig
            else if (_world.Crowd.Take("jubel", false, _to, tick)) Show(cheer);
            else return;
        }
        _watchedAt = -10000;
    }

    /// <summary>Den som går förbi en strid tittar åt det hållet, om den inte är rakt fram.</summary>
    private void Glance(int tick)
    {
        if ((tick + Person.Id * 37) % 70 != 0 || _world.Notices.FightNear(_to) is not { } fight) return;
        var (way, there) = ((_to - _from).Normalized(), (fight - _to).Normalized());
        if (way.Dot(there) > 0.75f || _doll.View == DollView.Side && way.Dot(there) > 0.1f) return;
        bool right = there.X > 0 != _doll.Mirrored;
        Do(right ? "snegla_h" : "snegla_v");
    }

    /// <summary>På väg hem: en blick bakåt mot dem som blev kvar, och sedan skakar hen på huvudet då och då.</summary>
    private void GoHomeBeaten(int tick)
    {
        if (_beatenAt < 0) _beatenAt = tick;
        int since = tick - _beatenAt - 14 - (int)(new TileRandom(Person.Id, _beatenAt, 95).Next() * 25);
        if (since < 0 || since % 85 != 0) return;
        Do(since == 0 && _world.Notices.FightNear(_to, Notices.Sees * 1.5f) is not null ? "slagen_kolla" : "slagen_skaka");
    }

    private bool Do(string motion) => Fidgets.Do(_doll, motion, _to);

    /// <summary>Soldaterna som just tog ett hus: ungefär varannan gör något av det.</summary>
    private void CheerForHouse(int tick)
    {
        if (_world.Notices.TakenNear(_to) is not { } taken || taken.Tick == _takenSeen) return;
        _takenSeen = taken.Tick;
        var r = new TileRandom(Person.Id + _world.Flourishes.Seed * 31, taken.Tick, 96);
        if (taken.By != Person.Owner || !r.Chance(0.6f)) return;
        (_foughtAt, _celebrateAt) = (tick - 13, tick + 3 + (int)(r.Next() * 25));
    }
}
