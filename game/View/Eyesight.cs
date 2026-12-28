using System;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;
using Hallonkriget.Sim.Scouts;
using Hallonkriget.Sim.Sight;

namespace Hallonkriget.Game.View;

/// <summary>
/// Det som syns för den som tittar på matchen (sim/Sight). Den som ritar, låter eller berättar något om någon annans gård frågar
/// här, aldrig simuleringen direkt.
///
/// Med Allt syns är IsOn falskt: då är Map simuleringens egen karta, varje fråga svarar ja, och ingenting räknas eller läggs till i
/// bilden. Med Bara det man ser är Map en egen karta, där var ruta ligger som den såg ut när någon av de egna såg den sist, och husen
/// är som de såg ut då (Of).
/// </summary>
public sealed class Eyesight
{
    private readonly IMatch _match;
    private readonly bool[] _lit = Array.Empty<bool>();

    /// <summary>Ticket då rutan kom i sikte, eller -1 när ingen ser den.</summary>
    private readonly int[] _since = Array.Empty<int>();

    /// <summary>Är det något man inte ser? Falskt med Allt syns, och för den som ser på en repris utan att välja någons ögon.</summary>
    public bool IsOn { get; }

    /// <summary>Kartan som den ska ritas.</summary>
    public GameMap Map { get; }

    public Eyesight(IMatch match)
    {
        _match = match;
        Map = match.State.Map;
        IsOn = match.State.Sight == SightRule.Seen && match.Viewer >= 0;
        if (!IsOn) return;
        Map = new GameMap(Map.Width, Map.Height);
        if (match.Replay.Map.Heights.Length > 0) Map.SetHeights(match.Replay.Map.Heights);
        (_lit, _since) = (new bool[Map.TileCount], new int[Map.TileCount]);
        Array.Fill(_since, -1);
        Tick();
        // Det som syns när matchen öppnas är inget som just har kommit i sikte.
        for (int i = 0; i < _since.Length; i++)
            if (_lit[i]) _since[i] = int.MinValue;
    }

    private GameState State => _match.State;

    /// <summary>Efter varje tick, innan något ritas om.</summary>
    public void Tick()
    {
        if (!IsOn) return;
        State.CopyGroundAsSeen(_match.Viewer, Map, _lit);
        for (int i = 0; i < _lit.Length; i++)
            if (!_lit[i]) _since[i] = -1;
            else if (_since[i] == -1) _since[i] = State.TickCount;
    }

    /// <summary>Hur mörk skuggan är över det man inte ser, 0 till 1 (shade_percent i data/sikt.json).</summary>
    public float Shade => _match.Data.Sight!.ShadePercent / 100f;

    /// <summary>
    /// Så många rutor ser en utkik som är bemannad, alltså ett hus som då ser längre än de andra (per_house i data/sikt.json). Noll för alla
    /// andra hus, och för alla när allt syns. Hur långt ett hus ser just nu svarar IsLookingOut på.
    /// </summary>
    public int Lookout(BuildingDef def) => IsOn && State.IsLookout(def) ? _match.Data.Sight!.Of(def) : 0;

    /// <summary>Är huset en utkik som ser långt just nu? Då är vedkastaren på plats.</summary>
    public bool IsLookingOut(Building b) => b.Stage == BuildingStage.Done && Lookout(b.Def) is > 0 and var far && State.SightOf(b) == far;

    /// <summary>Rutorna som någon ser just nu, rad för rad.</summary>
    public ReadOnlySpan<bool> Lit => _lit;

    /// <summary>Syns rutan just nu?</summary>
    public bool Sees(TilePoint p) => !IsOn || (Map.Inside(p) && _lit[Map.Index(p)]);

    /// <summary>Syns en punkt på marken just nu? Utanför kartan svarar den som kartans kant.</summary>
    public bool Sees(Vector2 at)
    {
        if (!IsOn) return true;
        var p = WorldView.TileAt(at);
        return Sees(new TilePoint(Math.Clamp(p.X, 0, Map.Width - 1), Math.Clamp(p.Y, 0, Map.Height - 1)));
    }

    /// <summary>Kom rutan i sikte alldeles nyss? Då har det som är nytt där hänt för länge sedan, och ska inte spelas upp.</summary>
    public bool IsNews(TilePoint p) => IsOn && _since[Map.Index(p)] >= State.TickCount - 1;

    /// <summary>Syns personen, eller gjorde det för en liten stund sedan?</summary>
    public bool Sees(Person p) => !IsOn || State.Sees(_match.Viewer, p);

    /// <summary>Syns Sixten eller Major som är ute på ett ärende?</summary>
    public bool Sees(Scout s) => !IsOn || State.Sees(_match.Viewer, s);

    /// <summary>Syns någon i gruppen?</summary>
    public bool Sees(Group g) => !IsOn || State.Sees(_match.Viewer, g);

    /// <summary>Syns huset just nu?</summary>
    public bool Sees(Building b) => !IsOn || State.Sees(_match.Viewer, b);

    /// <summary>Huset som det är känt: som det är för den som ser det, och annars som det såg ut sist. Stands säger om det finns något att visa.</summary>
    public HouseMemory Of(Building b) => State.MemoryOf(IsOn ? _match.Viewer : -1, b);
}
