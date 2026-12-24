using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Det berättaren säger om Sixten och Major och om det som händer när folk är som folk är. Samma sak sägs högst en gång i
/// minuten; resten står i loggen.
/// </summary>
public partial class Narrator
{
    private const int PrankTicks = 60 * GameState.TicksPerSecond;
    private readonly Dictionary<string, int> _pranks = new();

    /// <summary>Det katten hittade på marken är inte stulet: där var han skickad till en ruta och inte till ett hus.</summary>
    private bool _stole;

    /// <summary>Sylten räknas vid snåret, så den är värd en egen rad när det går att vinna där.</summary>
    private bool IsJam(int good) => _hud.State.HasThicketVictory && good >= 0 && _hud.Data.Goods[good].Id == "sylt";

    private void TellPrank(GameEvent e)
    {
        var s = _hud.State;
        bool mine = e.Player == _hud.Me;
        (string, string) name = ("namn", _hud.ScoutName), farm = ("garden", "hos grannen");
        (string, string) Good(int good) => ("sak", good >= 0 ? Lines.Say($"vara.{s.Data.Goods[good].Id}", 0) : "ingenting");
        switch (e.Kind)
        {
            case GameEventKind.Stole:
                var house = s.Buildings[e.Building];
                if (mine)
                {
                    _stole = e.Good >= 0;
                    if (e.Good < 0) Prank("katt_tom", e.At, name, FarmOf(house.Owner));
                    else _victim = house.Owner;
                }
                else if (house.Owner == _hud.Me && e.Good >= 0) Prank(IsJam(e.Good) ? "stulen_sylt" : "stulet", e.At, ("hus", NarratorLines.Small(house.Def.Name)), Good(e.Good));
                break;
            case GameEventKind.BroughtHome when mine:
                Prank(_stole ? IsJam(e.Good) ? "katt_hem_sylt" : "katt_hem" : "katt_hittat", e.At, name, _stole ? FarmOf(_victim) : farm, Good(e.Good));
                _stole = false;
                break;
            case GameEventKind.CatOnTable:
                if (mine) Prank("katt_bord", e.At, name);
                else if (s.Buildings[e.Building].Owner == _hud.Me) Prank("vart_bord", e.At);
                break;
            case GameEventKind.Frightened when e.Good >= 0:
                // Bara det en hund gjorde. Gässen och traktorn hör till slaget.
                if (DogNear(e.At, e.Player) is not { } dog) break;
                string clock = Catalog.Clock(s.Clock).Split(' ')[1].Replace(':', '.');
                if (mine) Prank("hund_skramde", e.At, Good(e.Good), ("tid", clock), ("plats", NarratorLines.PlaceOf(s, e.At, _hud.Me)));
                else if (dog == _hud.Me) Prank("hund_verkade", e.At, name, FarmOf(e.Player), Good(e.Good));
                break;
            case GameEventKind.ChasedOff:
                if (mine)
                {
                    _stole = false;
                    Prank("bortjagad", e.At, name, ("vem", ChaserOf(e)));
                }
                else if ((e.Person >= 0 && s.People.Any(p => p.Id == e.Person && p.Owner == _hud.Me)) || e.Target == _hud.Me || (e.Building >= 0 && s.Buildings[e.Building].Owner == _hud.Me))
                    Prank("bortjagad_andra", e.At, ("djur", s.ScoutOf(e.Player)?.IsCat == true ? "katt" : "hund"));
                break;
            case GameEventKind.AteTreat when mine:
                Prank(s.Data.Goods[e.Good].Id == "ho" ? "ho" : "potatis", e.At);
                break;
            case GameEventKind.ChurchBegan when mine:
                Prank("kyrktid", e.At);
                break;
            case GameEventKind.GuestServed:
                if (mine) Prank("gast", e.At, Lines.ServerOf(s, e.Player));
                else if (s.People.Any(p => p.Id == e.Target && p.Owner == _hud.Me)) Prank("gast_hos_oss", e.At, Lines.ServerOf(s, e.Player));
                break;
        }

        // "på Storgården" när det bara finns en, annars "hos grannen".
        (string, string) FarmOf(byte owner) => s.Players.Count == 2 && s.Players[owner].Faction != _hud.Faction
            ? ("garden", s.Players[owner].Faction == Faction.Storgarden ? "på Storgården" : "på Torpet") : farm;
    }

    /// <summary>Den som jagade: grannens katt eller hund, hunden i kojan, eller soldaten.</summary>
    private string ChaserOf(GameEvent e)
    {
        var s = _hud.State;
        if (e.Target >= 0) return s.ScoutOf(e.Target)?.IsCat == true ? "grannens katt" : "grannens hund";
        if (e.Building >= 0) return "en hund i kedja";
        var soldier = s.People.FirstOrDefault(p => p.Id == e.Person);
        return soldier is null ? "någon" : NarratorLines.UnitName(s, soldier.Unit, soldier.Owner);
    }

    private byte _victim;

    /// <summary>Spelaren vars hund skrämde någon på rutan, eller null.</summary>
    private int? DogNear(TilePoint at, byte frightened)
    {
        foreach (var p in _hud.State.Players)
            if (p.Id != frightened && _hud.State.ScoutOf(p.Id) is { IsCat: false, IsOut: true } dog && System.Math.Max(System.Math.Abs(dog.Tile.X - at.X), System.Math.Abs(dog.Tile.Y - at.Y)) <= 4) return p.Id;
        return null;
    }

    private void Prank(string key, TilePoint at, params (string, string)[] fill)
    {
        int tick = _hud.State.TickCount;
        bool quiet = _pranks.TryGetValue(key, out int last) && tick - last < PrankTicks;
        if (!quiet) _pranks[key] = tick;
        Tell(key, at, quiet, fill);
    }
}
