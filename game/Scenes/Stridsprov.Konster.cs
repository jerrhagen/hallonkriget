using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game;

/// <summary>
/// Stridens egna rörelser (Flourishes): en och en med skylt, och räknade i en vanlig strid.
///
///     --visa=konster                 alla efter varandra, från sidan till vänster och snett framifrån till höger (ekipagen ensamma i mitten)
///     --visa=konster:rafsslag        bara dem som börjar så, eller flera med komma emellan
///     --visa=konster --ett           ett par i taget med kameran på den som visar upp sig, varannan från sidan och varannan på snedden (--zoom=3.4)
///     --visa=konster_strid           sexton mot sexton, åtta mot åtta med högafflar, skyttar och båda gubbarna (spelets egen fart och urval)
///     --visa=konster_liten           fjorton mot fjorton, för en film (--zoom=1.7 --folj=striden). --fro=7 ger en annan strid
///
/// --konster skriver ut varje konst i vilken strid som helst, med ticket och platsen i fönstret. --konster=60 spelar så många sekunder
/// och räknar sedan ihop hur ofta de kom, och hur många bildrutor från simuleringens slag träffarna syntes: vanliga och egna
/// slag ska ligga lika. Kör Godot med --headless --fixed-fps 30. --varje=4 är sekunder per konst i den första scenen.
/// </summary>
public partial class Stridsprov
{
    /// <summary>En konst på scen: vem som gör den, mot vem, och vad det står på skylten.</summary>
    private sealed record Act(string Motion, string Sign, string Unit, int Look, byte Owner = 0, string Against = "rafsbrigaden");

    private static readonly Act[] Program =
    {
        new("rafsslag_bak", "Bakhand", "rafsbrigaden", 0), new("rafsslag_skaft", "Med skaftet", "rafsbrigaden", 1),
        new("rafsslag_stot", "Biljardstöten", "rafsbrigaden", 2, 1), new("rafsslag_snurr", "Snurrar räfsan", "rafsbrigaden", 0),
        new("rafsslag_finta", "Finten", "rafsbrigaden", 1, 1), new("rafsslag_piruett", "Piruetten", "rafsbrigaden", 2),
        new("rafsslag_spott", "Spottar i nävarna", "rafsbrigaden", 0, 1), new("rafsslag_volt", "Volten", "rafsbrigaden", 0),
        new("rafsslag_majstang", "Runt majstången", "rafsbrigaden", 2, 1), new("rafsslag_yr", "Ett varv för mycket", "rafsbrigaden", 1),
        new("rafsslag_mossa", "Tappar mössan", "rafsbrigaden", 2), new("rafsslag_trampa", "Trampar på räfsan", "rafsbrigaden", 1, 1),
        new("rafsslag_klamma", "Byxklämman", "cykelkaren", 0, 1),
        new("stota_locket", "Med locket", "hogaffelgardet", 0), new("stota_trumma", "Trummar på locket", "hogaffelgardet", 1),
        new("stota_finta", "Högaffelns fint", "hogaffelgardet", 0, 1), new("stota_kura", "Tittut bakom locket", "hogaffelgardet", 1, 1),
        new("stota_fast", "Fastnar i marken", "hogaffelgardet", 0), new("stota_hjalm", "Hjälmen över ögonen", "hogaffelgardet", 0, 1),
        new("skjut_klyka_kna", "På knä", "slangbellepojkarna", 0), new("skjut_slang_titt", "Tog den?", "slangbellepojkarna", 0, 1),
        new("skjut_slang_aj", "Snodden på tummen", "slangbellepojkarna", 1, 1), new("skjut_klyka_andan", "Rekylen", "slangbellepojkarna", 1),
        new("skjut_bossa_blas", "Blåser i pipan", "gubben", 0), new("skjut_bossa_hatt", "Hatten i ögonen", "gubben", 0, 1),
        new("stanga_svans", "Rosas svans", "rosa", 0), new("stanga_slick", "Rosa blir hungrig", "rosa", 0),
        new("sla_slangar", "Suggan kastar med trynet", "flaskkavalleriet", 0, 1), new("sla_tryne", "Något gott i gräset", "flaskkavalleriet", 0, 1),
        new("sla_sitter", "Suggan sätter sig", "flaskkavalleriet", 0, 1),
        new("sla_hopp", "Kastar i språnget", "honschocktruppen", 0), new("sla_snurr", "Hönan snurrar", "honschocktruppen", 1),
        new("sla_varper", "Ett nytt ägg", "honschocktruppen", 0), new("sla_dubbel", "Två hugg", "gasskvadronen", 0),
        new("sla_vingar", "Vingarna", "gasskvadronen", 0), new("sla_drar", "Får tag i byxbenet", "gasskvadronen", 0),
        new("sla_knyter", "Hytter med näven", "traktorn", 0, 1), new("sla_smaller", "Traktorn baktänder", "traktorn", 0, 1),
        new("sla_titt", "Pojkarna tittar efter", "hoskrindan", 0, 1), new("sla_jubel", "Där satt den", "hoskrindan", 0, 1),
        new("sla_ruskar", "Brunte har fått nog", "hoskrindan", 0, 1), new("sla_panna", "Eldaren torkar sig", "angpiskan", 0),
        new("sla_pyser", "Ventilen pyser", "angpiskan", 0), new("sla_duckar", "Håller för öronen", "vedkatapulten", 0),
        new("ladda_hanger", "Följer med upp", "vedkatapulten", 0),
        new("parera_nastan", "Pareringen som nästan gick fel", "rafsbrigaden", 2), new("parera_duckar", "Duckar", "rafsbrigaden", 0),
        new("parera_darrar_lock", "Locket darrar", "hogaffelgardet", 0), new("parera_snurrar_lock", "Locket snurrar", "hogaffelgardet", 1, 1),
        new("seger_lyft", "Hurra", "rafsbrigaden", 0), new("seger_snurr", "Snurrar en gång till", "rafsbrigaden", 1, 1),
        new("seger_tappar", "Kastar upp räfsan", "rafsbrigaden", 2), new("seger_trumma_lock", "Trumvirvel", "hogaffelgardet", 0),
        new("seger_mossa_vapen", "Mössan i vädret", "rafsbrigaden", 0, 1), new("seger_mossa_gevar", "Lyfter på hatten", "gubben", 0),
    };

    private const int SouthEast = 3;

    private List<Act>? _acts;
    private int _act = -1, _actAt, _actTicks = 45;
    private bool _onePair, _aimed;
    private Label? _sign;
    private readonly List<(Group Star, Group Foil)> _pairs = new();

    private bool FlourishScene(string name, Dictionary<string, string> args)
    {
        if (name == "konster_strid")
        {
            Ground(Terrain.Meadow, -14, -9, 14, 9);
            Meet(new() { Squad(0, "rafsbrigaden", 12, At(-3, -2), East, 6), Squad(0, "hogaffelgardet", 6, At(-3, 3), East, 6), Squad(0, "slangbellepojkarna", 5, At(-6, 0), East, 5), Squad(0, "gubben", 1, At(-7, 2), East, 1) },
                new() { Squad(1, "rafsbrigaden", 12, At(3, -2), West, 6), Squad(1, "hogaffelgardet", 6, At(3, 3), West, 6), Squad(1, "slangbellepojkarna", 5, At(6, 0), West, 5), Squad(1, "gubben", 1, At(7, 2), West, 1) });
            return true;
        }
        if (name == "konster_liten")
        {
            Ground(Terrain.Meadow, -14, -9, 14, 9);
            Group[] Side(byte owner, int x, int facing) => new[]
            {
                Squad(owner, "rafsbrigaden", 8, At(x, -1), facing, 3), Squad(owner, "hogaffelgardet", 3, At(x, 1), facing, 1),
                Squad(owner, "slangbellepojkarna", 2, At(2 * x, 0), facing, 2), Squad(owner, "gubben", 1, At(2 * x, 1), facing, 1),
            };
            Meet(Side(0, -2, East).ToList(), Side(1, 2, West).ToList());
            return true;
        }
        if (name != "konster" && !name.StartsWith("konster:")) return false;
        Ground(Terrain.Meadow, -14, -9, 14, 9);
        var wanted = name.Contains(':') ? name[(name.IndexOf(':') + 1)..].Split(',') : new[] { "" };
        _acts = Program.Where(a => wanted.Any(w => a.Motion.StartsWith(w))).ToList();
        _onePair = args.ContainsKey("ett");
        if (args.TryGetValue("varje", out var each)) _actTicks = (int)(Number(each) * GameState.TicksPerSecond);
        Flourishes.Staged = v => _act >= 0 && _act < _acts.Count && _pairs.Any(p => p.Star.Members.Contains(v.Person.Id)) ? _acts[_act].Motion : null;
        return true;
    }

    /// <summary>Skylten under dem som visar upp sig.</summary>
    private void AddSign()
    {
        if (_acts is null) return;
        var layer = new CanvasLayer { Layer = 12 };
        AddChild(layer);
        var plate = new PanelContainer { Theme = Ui.Style.Build() };
        plate.SetAnchorsPreset(Control.LayoutPreset.CenterBottom);
        plate.GrowHorizontal = Control.GrowDirection.Both;
        plate.GrowVertical = Control.GrowDirection.Begin;
        plate.OffsetTop = plate.OffsetBottom = -24;
        plate.AddChild(_sign = Ui.Style.Text("", 40, kind: Ui.Style.Head));
        layer.AddChild(plate);
    }

    /// <summary>Nästa på programmet: de förra går av scenen och två nya par kliver in, ett från sidan och ett på snedden. Sant när det är slut.</summary>
    private bool Perform()
    {
        if (_acts is null) return false;
        if (_act < 0 || State.TickCount - _actAt >= _actTicks)
        {
            if (++_act >= _acts.Count) return true;
            _actAt = State.TickCount;
            foreach (var p in State.People.ToList()) Call(State, "RemovePerson", p);
            Call(State, "RemoveLeavers");
            _pairs.Clear();
            var act = _acts[_act];
            if (_sign is not null) _sign.Text = act.Sign;
            bool wins = act.Motion.StartsWith("seger"), far = Data.Units.First(u => u.Id == act.Unit) is { IsRanged: true } && act.Unit != "honschocktruppen";
            if (act.Unit is "vedkatapulten" or "hoskrindan" or "traktorn" or "angpiskan")
            {
                // De är stora och får stå ensamma i mitten
                bool shoots = act.Unit is "vedkatapulten" or "hoskrindan";
                Pair(act, At(shoots ? -2 : -1, 0), At(shoots ? 2 : 0, 0), East, wins, answers: !shoots);
            }
            else if (_onePair)
            {
                int wide = far ? 3 : 1;
                bool side = _act % 2 == 0;
                Pair(act, At(0, 0), At(wide, side ? 0 : wide), side ? East : SouthEast, wins, answers: !far && act.Unit != "honschocktruppen");
                _aimed = false;
            }
            else
            {
                int wide = far ? 3 : 1;
                Pair(act, At(far ? -3 : -2, 0), At((far ? -3 : -2) + wide, 0), East, wins);
                Pair(act, At(1, far ? -1 : 0), At(1 + Math.Max(1, wide - 1), (far ? -1 : 0) + Math.Max(1, wide - 1)), SouthEast, wins);
            }
        }
        if (_onePair && _pairs.Count == 1) AimAtStar();
        // Motståndarna står där och tar emot, utom när det är de som ska slå
        foreach (var (star, foil) in _pairs)
        {
            bool parries = _acts[_act].Motion.StartsWith("parera"), wins = _acts[_act].Motion.StartsWith("seger");
            foreach (var p in State.People)
            {
                bool shows = star.Members.Contains(p.Id);
                if (!shows && !foil.Members.Contains(p.Id) || p.StrikeTimer <= 0) continue;
                if (shows == parries) Set(p, nameof(Person.StrikeTimer), 40);
                if (p.Unit >= 0 && Data.Units[p.Unit].IsRanged && p.Shots == 0) Set(p, nameof(Person.Shots), 1);
                if (!wins) Set(p, nameof(Person.Mood), State.MaxMood(p));
            }
        }
        return false;
    }

    /// <summary>--ett: kameran sitter på den som visar upp sig, med plats för den som tar emot.</summary>
    private void AimAtStar()
    {
        var (star, foil) = _pairs[0];
        if (State.People.FirstOrDefault(p => star.Members.Contains(p.Id)) is not { } who || _world!.ViewOf(who.Id) is not { } view) return;
        var other = State.People.FirstOrDefault(p => foil.Members.Contains(p.Id));
        var beside = other is null ? Vector2.Zero : (WorldView.TileCenter(other.Tile) - view.Position).LimitLength(WorldView.Tile * 0.9f) * 0.45f;
        var wanted = Lay.Point(view.Position + beside) - new Vector2(0, WorldView.Tile * 0.2f);
        _camera.Position = _aimed ? _camera.Position.Lerp(wanted, 0.08f) : wanted;
        _aimed = true;
    }

    private void Pair(Act act, TilePoint at, TilePoint foe, int facing, bool wins, bool answers = true)
    {
        var star = Squad(act.Owner, act.Unit, 1, at, facing, 1);
        var foil = Squad((byte)(1 - act.Owner), act.Against, 1, foe, (facing + 4) % 8, 1);
        // Rätt figur ur enhetens två eller tre: den väljs av personens nummer
        if (wins) foreach (var p in State.People.Where(p => foil.Members.Contains(p.Id))) Set(p, nameof(Person.Mood), 1);
        Attack(star, foil);
        if (answers) Attack(foil, star);
        _pairs.Add((star, foil));
    }

    // ---- Räkningen ----

    private readonly SortedDictionary<string, int> _seen = new(StringComparer.Ordinal);
    private readonly List<int> _late = new(), _lateArt = new();
    private int _countTo;

    private void CountFlourishes(Dictionary<string, string> args, float zoom)
    {
        if (!args.TryGetValue("konster", out var seconds)) return;
        if (seconds != "") _countTo = (int)(Number(seconds) * GameState.TicksPerSecond);
        Flourishes.Watch = (view, motion, at) =>
        {
            _seen[motion] = _seen.GetValueOrDefault(motion) + 1;
            var seen = (Lay.Point(at) - _camera.Position) * zoom + new Vector2(640, 360);
            GD.Print($"konst {State.TickCount} {view.Person.Id} {view.Figure} {motion} {seen.X:F0},{seen.Y:F0}");
        };
        Flourishes.Timed = (_, art, late) => (art is null ? _late : _lateArt).Add(late);
    }

    private bool Counted()
    {
        if (_countTo == 0 || State.TickCount < _countTo) return false;
        _countTo = 0;
        foreach (var (name, times) in _seen) GD.Print($"{times,5}  {name}");
        GD.Print($"vanliga träffar {_late.Count}: {Spread(_late)}");
        GD.Print($"egna träffar {_lateArt.Count}: {Spread(_lateArt)}");
        return true;

        static string Spread(List<int> all) => string.Join(", ", all.GroupBy(x => x).OrderBy(g => g.Key).Select(g => $"{g.Key}: {g.Count()}"));
    }
}
