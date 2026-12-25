using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>Hur sällsynt en egen rörelse är: bara ett annat slag, en konst man lägger märke till, eller något som är roligt på riktigt.</summary>
public enum Flair { Other, Trick, Comic }

/// <summary>En egen rörelse i striden, och hur ofta den kommer jämfört med de andra av samma slag.</summary>
public sealed record Flourish(string Name, Flair Flair, int Weight = 1);

/// <summary>
/// Stridens egna rörelser: vilka som finns, och minnet av vilka man nyss har sett. Rörelserna är ritade i art/people/konster.py,
/// djurens i art/animals/egna.py, och de spelas av PersonView.Konster.cs.
///
/// Allt här räknas i tick och ur simuleringen, aldrig ur bildrutor, kameran eller klockan. Därför ser två som spelar mot varandra samma
/// konster, och en repris visar samma strid en gång till. Minnet räcker i fyrtio sekunder: den som hoppar i en repris ser dem precis som
/// de var när det har gått.
/// </summary>
public sealed class Flourishes
{
    /// <summary>Slagen per vapen. Det vanliga slaget står inte här: det är det vanliga.</summary>
    private static readonly Dictionary<string, Flourish[]> Strikes = new()
    {
        ["rafsslag"] = new Flourish[]
        {
            new("rafsslag_bak", Flair.Other, 3), new("rafsslag_skaft", Flair.Other, 2), new("rafsslag_stot", Flair.Other, 2),
            new("rafsslag_snurr", Flair.Trick, 3), new("rafsslag_finta", Flair.Trick, 3), new("rafsslag_piruett", Flair.Trick, 2),
            new("rafsslag_spott", Flair.Comic, 2), new("rafsslag_volt", Flair.Comic, 2), new("rafsslag_majstang", Flair.Comic, 2),
            new("rafsslag_yr", Flair.Comic, 3), new("rafsslag_mossa", Flair.Comic, 4), new("rafsslag_trampa", Flair.Comic, 3),
            new("rafsslag_klamma", Flair.Comic, 5),
        },
        ["stota"] = new Flourish[]
        {
            new("stota_locket", Flair.Other, 3), new("stota_finta", Flair.Trick, 2), new("stota_trumma", Flair.Trick, 3), new("stota_kura", Flair.Trick, 2),
            new("stota_fast", Flair.Comic, 3), new("stota_hjalm", Flair.Comic, 2),
        },
        ["skjut_slang"] = new Flourish[] { new("skjut_slang_kna", Flair.Other), new("skjut_slang_titt", Flair.Trick), new("skjut_slang_aj", Flair.Comic) },
        ["skjut_klyka"] = new Flourish[] { new("skjut_klyka_kna", Flair.Other), new("skjut_klyka_titt", Flair.Trick), new("skjut_klyka_andan", Flair.Comic) },
        ["skjut_bossa"] = new Flourish[] { new("skjut_bossa_blas", Flair.Trick), new("skjut_bossa_hatt", Flair.Comic) },
        // Djuren och ekipagen (art/animals/egna.py)
        ["stanga"] = new Flourish[] { new("stanga_svans", Flair.Trick), new("stanga_slick", Flair.Comic) },
        ["nyps"] = new Flourish[] { new("nyps_tre", Flair.Other) },
        ["sla"] = new Flourish[]
        {
            // Suggan, hönan och gåsen
            new("sla_slangar", Flair.Other), new("sla_tryne", Flair.Trick), new("sla_sitter", Flair.Comic),
            new("sla_hopp", Flair.Other), new("sla_snurr", Flair.Trick), new("sla_varper", Flair.Comic),
            new("sla_dubbel", Flair.Other), new("sla_vingar", Flair.Trick), new("sla_drar", Flair.Comic),
            // Traktorn, höskrindan, ångpiskan och vedkatapulten
            new("sla_knyter", Flair.Trick), new("sla_smaller", Flair.Comic),
            new("sla_titt", Flair.Other), new("sla_jubel", Flair.Trick), new("sla_ruskar", Flair.Comic),
            new("sla_panna", Flair.Other), new("sla_pyser", Flair.Comic),
            new("sla_duckar", Flair.Trick), new("sla_duckar_tva", Flair.Comic),
        },
    };

    /// <summary>Pareringarna, utan och med grytlock.</summary>
    private static readonly Flourish[] Parries =
    {
        new("parera_nastan", Flair.Trick, 3), new("parera_duckar", Flair.Trick, 3), new("parera_nastan_lock", Flair.Trick, 2), new("parera_duckar_lock", Flair.Trick, 2),
        new("parera_darrar_lock", Flair.Trick, 3), new("parera_snurrar_lock", Flair.Comic, 2),
    };

    /// <summary>Det den som har vunnit gör.</summary>
    private static readonly Flourish[] Wins =
    {
        new("seger_lyft", Flair.Other, 4), new("seger_lyft_lock", Flair.Other, 4), new("seger_snurr", Flair.Trick, 2), new("seger_trumma_lock", Flair.Trick, 2),
        new("seger_mossa_vapen", Flair.Trick, 2), new("seger_mossa_hand", Flair.Trick, 2), new("seger_mossa_gevar", Flair.Trick, 2), new("seger_tappar", Flair.Comic, 1),
    };

    /// <summary>En av dem som laddar katapulten följer med armen upp.</summary>
    public static readonly Flourish Hangs = new("ladda_hanger", Flair.Comic);

    /// <summary>Så långt bort märks en konst, och så länge är samma ett minne. I tick och världspixlar.</summary>
    private const int Remembered = 400, ComicsApart = 80;
    private const float SameScene = WorldView.Tile * 8, Beside = WorldView.Tile * 1.4f;

    /// <summary>Får veta varje egen rörelse när den börjar: vem, vilken och var. För provscenen (Stridsprov --konster).</summary>
    public static Action<PersonView, string, Vector2>? Watch { get; set; }

    /// <summary>Får veta varje träff: vem, med vilken egen rörelse och hur många bildrutor efter simuleringen den kom. För samma prov.</summary>
    public static Action<PersonView, string?, int>? Timed { get; set; }

    /// <summary>Bestämmer vilken rörelse någon ska göra varje gång, i provscenen som visar dem en och en (Stridsprov --visa=konster).</summary>
    public static Func<PersonView, string?>? Staged { get; set; }

    private readonly List<(string Name, Flair Flair, Vector2 At, int Tick)> _recent = new();
    private readonly List<(TilePoint At, byte Owner, int Tick)> _beaten = new();
    private readonly Dictionary<int, int> _blows = new();
    private int _tick;

    public Flourishes(ulong seed) => Seed = (int)(seed % 9973);

    /// <summary>Matchens frö, så att samma folk inte gör samma konster i varje match.</summary>
    public int Seed { get; }

    public static IReadOnlyList<Flourish> For(string strike) => Strikes.GetValueOrDefault(strike) ?? Array.Empty<Flourish>();
    public static IReadOnlyList<Flourish> ParryKinds => Parries;
    public static IReadOnlyList<Flourish> WinKinds => Wins;

    /// <summary>Ett nytt tick: vem väntar sig ett slag, och vilka har gett upp?</summary>
    public void NextTick(GameState state)
    {
        _tick = state.TickCount;
        _recent.RemoveAll(r => _tick - r.Tick > Remembered || r.Tick > _tick);
        _beaten.RemoveAll(b => _tick - b.Tick > 120 || b.Tick > _tick);
        foreach (var e in state.Events)
            if (e.Kind == GameEventKind.GaveUp && e.Unit >= 0) _beaten.Add((e.At, e.Player, _tick));
        _blows.Clear();
        foreach (var p in state.People)
        {
            if (p.Unit < 0 || p.Foe < 0 || p.StrikeTimer <= 0) continue;
            // Flera slår på samma: varje slag är en bit i ett streck av tick, så att de går att fråga om allihop
            _blows[p.Foe] = _blows.GetValueOrDefault(p.Foe) | 1 << Math.Min(p.StrikeTimer, 30);
        }
    }

    /// <summary>Väntar sig den här personen ett slag om så många tick, från och till? Den som blir slagen mitt i en konst ser dum ut på fel sätt.</summary>
    public bool ExpectsBlow(int person, int from, int to)
    {
        if (!_blows.TryGetValue(person, out int blows)) return false;
        for (int t = Math.Max(from, 0); t <= Math.Min(to, 30); t++)
            if ((blows >> t & 1) != 0) return true;
        return false;
    }

    /// <summary>
    /// Hur sannolikt det är att nästa slag här blir något roligt: nästan aldrig precis efter ett annat, och mer när det har gått en stund
    /// utan. Så kommer det någon gång i varje strid, också i en liten, och en stor blir ingen cirkus.
    /// </summary>
    public float ComicChance(Vector2 at)
    {
        int since = Remembered;
        foreach (var r in _recent)
            if (r.Flair == Flair.Comic && r.At.DistanceTo(at) < SameScene) since = Math.Min(since, _tick - r.Tick);
        return since < ComicsApart ? 0 : 0.008f + 0.05f * (since - ComicsApart) / (Remembered - ComicsApart);
    }

    /// <summary>Får konsten göras här? Inte om någon i samma strid nyss gjorde den, och inte bredvid någon som håller på med en annan.</summary>
    public bool Take(Flourish what, Vector2 at)
    {
        if (what.Flair == Flair.Other) return true;
        foreach (var r in _recent)
        {
            float d = r.At.DistanceTo(at);
            int since = _tick - r.Tick;
            if (what.Flair == Flair.Comic && r.Flair == Flair.Comic && d < SameScene && (since < ComicsApart || r.Name == what.Name)) return false;
            if (d < Beside && since < 30 || r.Name == what.Name && d < SameScene / 2 && since < 100) return false;
        }
        _recent.Add((what.Name, what.Flair, at, _tick));
        return true;
    }

    /// <summary>Har någon av de andras gett upp nära här på sistone?</summary>
    public bool Beat(GameState state, TilePoint near, byte owner)
    {
        foreach (var b in _beaten)
            if (state.AreEnemies(b.Owner, owner) && Math.Max(Math.Abs(b.At.X - near.X), Math.Abs(b.At.Y - near.Y)) <= 6) return true;
        return false;
    }

    /// <summary>Hur gick striden här? Den vars folk gav upp sist har förlorat: sant om det var de andras, falskt om det var de egna.</summary>
    public bool? Won(GameState state, TilePoint near, byte owner)
    {
        for (int i = _beaten.Count - 1; i >= 0; i--)
            if (Math.Max(Math.Abs(_beaten[i].At.X - near.X), Math.Abs(_beaten[i].At.Y - near.Y)) <= 7)
                return _beaten[i].Owner == owner ? false : state.AreEnemies(_beaten[i].Owner, owner) ? true : null;
        return null;
    }

    /// <summary>Lottar en av dem som går, efter vikt. Null om ingen gör det.</summary>
    public static Flourish? Pick(IReadOnlyList<Flourish> from, Flair flair, float draw, Func<Flourish, bool> fits)
    {
        int total = 0;
        foreach (var f in from) if (f.Flair == flair && fits(f)) total += f.Weight;
        float left = draw * total;
        foreach (var f in from)
            if (f.Flair == flair && fits(f) && (left -= f.Weight) < 0) return f;
        return null;
    }
}
