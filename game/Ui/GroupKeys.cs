using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Trupperna från tangentbordet. Ctrl och en siffra sparar de valda grupperna under siffran, siffran väljer dem, siffran en gång till
/// flyttar kameran till dem och skift och siffran lägger till dem. Tab går till nästa grupp i arméflikens ordning och skift och Tab
/// till den förra. R går dit det brinner (Alarms), och varje tryck till nästa ställe. Gruppens order har var sin tangent som står på
/// knappen i arméfliken (ArmyPage). F är farten: siffrorna, som var den förut, är gruppernas.
///
/// Bara vy: det som sparas är gruppernas nummer. En grupp som inte finns längre faller bort, och ingen annan får veta något.
/// </summary>
public sealed class GroupKeys
{
    /// <summary>Dit det brinner.</summary>
    public const Key Alarm = Key.R;

    /// <summary>Vanlig fart och dubbel, och från paus går det igång med dubbel.</summary>
    public const Key Speed = Key.F;

    /// <summary>Så nära ett ställe man redan har sett är det samma ställe: striden har flyttat sig lite.</summary>
    private const int SamePlace = 9;

    private readonly Hud _hud;
    private readonly List<int>[] _saved = Enumerable.Range(0, 10).Select(_ => new List<int>()).ToArray();

    /// <summary>Grupper som just ska delas, den som står sist i var och en och ticket då det sades.</summary>
    private readonly List<(int Group, int Last, int At)> _splits = new();

    /// <summary>Så många tick får en delning dröja. I en match mot andra är ordern på väg en stund.</summary>
    private const int SplitWaits = 10 * GameState.TicksPerSecond;

    /// <summary>Ställena R har visat, det senaste sist.</summary>
    private readonly List<TilePoint> _shown = new();

    public GroupKeys(Hud hud) => _hud = hud;

    /// <summary>Siffrorna gruppen är sparad under, en per rad och högst de tre som får plats. Tomt när den inte är sparad.</summary>
    public string NumbersOf(int group) => string.Join("\n", Enumerable.Range(1, 9).Where(n => _saved[n].Contains(group)).Take(3));

    public void Press(InputEventKey key)
    {
        if (key.AltPressed) return;
        bool ctrl = key.CtrlPressed || key.MetaPressed;
        if (!ctrl && key.Keycode == Alarm) ShowAlarm();
        // Från paus går det igång, också i en repris.
        if (!ctrl && key.Keycode == Speed) _hud.Match.Speed = _hud.Match.Speed == 2 ? 1 : 2;
        // I en repris finns inga grupper att välja, och siffrorna är farten.
        if (_hud.IsReplay) return;
        if (DigitOf(key) is { } digit)
        {
            if (ctrl) Save(digit);
            else Pick(digit, key.ShiftPressed);
        }
        else if (ctrl) return;
        else if (key.Keycode is Key.Tab or Key.Backtab) Step(key.ShiftPressed || key.Keycode == Key.Backtab ? -1 : 1);
        else if (_hud.SelectedGroups.Count > 0) _hud.PressOrder(key.Keycode);
    }

    /// <summary>Siffran på tangenten. På ett franskt tangentbord är den översta raden tecken, och då är det platsen som räknas.</summary>
    private static int? DigitOf(InputEventKey key) =>
        key.Keycode is >= Key.Key1 and <= Key.Key9 ? (int)(key.Keycode - Key.Key0)
        : key.PhysicalKeycode is >= Key.Key1 and <= Key.Key9 ? (int)(key.PhysicalKeycode - Key.Key0) : null;

    // ---- Siffrorna ----

    private void Save(int digit)
    {
        if (_hud.SelectedGroups.Count == 0) return;
        _saved[digit].Clear();
        _saved[digit].AddRange(_hud.SelectedGroups);
        Audio.GameAudio.Instance?.Play("klick");
        _hud.RefreshSoon();
    }

    /// <summary>
    /// Gruppen ska delas. Ordern går fram först i ett senare tick, och då är den nya halvan en grupp för sig: den som stod sist i den
    /// gamla är med där.
    /// </summary>
    public void Splits(Group g)
    {
        if (_saved.Any(s => s.Contains(g.Id))) _splits.Add((g.Id, g.Members[^1], _hud.State.TickCount));
    }

    /// <summary>Den nya halvan får samma siffror som den gamla.</summary>
    public void Refresh()
    {
        if (_splits.Count == 0) return;
        _splits.RemoveAll(split =>
        {
            int now = _hud.State.People.FirstOrDefault(p => p.Id == split.Last)?.Group ?? -1;
            if (now == split.Group) return _hud.State.TickCount - split.At > SplitWaits;
            if (now >= 0)
                foreach (var saved in _saved)
                    if (saved.Contains(split.Group) && !saved.Contains(now)) saved.Add(now);
            return true;
        });
    }

    private void Pick(int digit, bool add)
    {
        _saved[digit].RemoveAll(id => id >= _hud.State.Groups.Count || _hud.State.Groups[id].IsEmpty || _hud.State.Groups[id].Owner != _hud.Me);
        var saved = _saved[digit];
        if (saved.Count == 0) return;
        var now = _hud.SelectedGroups;
        if (add) _hud.SelectGroups(now.Union(saved).ToList());
        else if (now.Count == saved.Count && now.All(saved.Contains)) LookAt(saved);
        else _hud.SelectGroups(saved.ToList());
    }

    /// <summary>Mitt emellan dem. Står de så långt isär att någon hamnar utanför bilden är det den första man får se.</summary>
    private void LookAt(IReadOnlyList<int> groups)
    {
        var at = groups.Select(PlaceOf).ToList();
        _hud.LookAt(at.Aggregate((a, b) => a + b) / at.Count);
        if (at.Any(p => !_hud.Shows(p))) _hud.LookAt(at[0]);
    }

    private Vector2 PlaceOf(int group) => WorldView.TileCenter(_hud.State.GroupCenter(_hud.State.Groups[group]));

    // ---- Tab ----

    private void Step(int by)
    {
        var mine = _hud.MyGroups.Select(g => g.Id).ToList();
        if (mine.Count == 0) return;
        var chosen = _hud.SelectedGroups.Select(id => mine.IndexOf(id)).Where(i => i >= 0).ToList();
        // Från den sista av de valda framåt, och från den första bakåt.
        int from = chosen.Count == 0 ? (by > 0 ? -1 : 0) : by > 0 ? chosen.Max() : chosen.Min();
        int next = mine[(from + by + mine.Count) % mine.Count];
        _hud.SelectGroup(next);
        _hud.LookAt(PlaceOf(next));
    }

    // ---- Dit det brinner ----

    /// <summary>Till larmet som syns överst, det viktigaste först. Annars: det ställe som R inte har visat än, annars det som det var längst sedan man såg. Det man har valt är valt ändå.</summary>
    private void ShowAlarm()
    {
        if (_hud.FollowAlarm()) return;
        var places = Alarms.Places(_hud);
        if (places.Count == 0) return;
        _shown.RemoveAll(s => places.All(p => Alarms.Apart(p, s) > SamePlace));
        var next = places.MinBy(p => _shown.FindLastIndex(s => Alarms.Apart(p, s) <= SamePlace));
        _shown.RemoveAll(s => Alarms.Apart(next, s) <= SamePlace);
        _shown.Add(next);
        _hud.LookAt(WorldView.TileCenter(next));
    }
}
