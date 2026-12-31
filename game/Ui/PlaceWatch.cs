using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Places;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Det spelaren vill veta om platserna just nu (sim/Places): vilka som snart betalar, vilka som någon håller på att ta, och det som just
/// hände där. Skyltarna på kartan (MapOverlay.Places), lappen i hörnet (PlaceNote), minikartan och larmen läser samma sak här.
///
/// Vems vimpel som hänger var vet alla, också med Bara det man ser. Vem som står där och hissar syns bara när någon av oss ser det.
/// </summary>
public sealed class PlaceWatch
{
    /// <summary>Så länge innan en plats betalar säger vi till: gubben ska hinna dit.</summary>
    public const int SoonTicks = 60 * GameState.TicksPerSecond;

    /// <summary>Så länge är en förlorad plats inringad på minikartan.</summary>
    private const int LostTicks = 12 * GameState.TicksPerSecond;

    /// <summary>Så länge syns ett tecken på kartan, i sekunder.</summary>
    public const double SignSeconds = 2.2;

    /// <summary>Ett tecken som stiger från marken eller från gubben: en vimpel som bytte ägare, eller saken i fickan.</summary>
    public sealed record Sign(int Person, TilePoint At, string Icon, Color Color)
    {
        public double Age { get; set; }

        /// <summary>Ett kort ord bredvid, eller tomt.</summary>
        public string Text { get; init; } = "";

        /// <summary>Ordet ensamt, så högt att gruppens skylt syns under det.</summary>
        public bool Above { get; init; }
    }

    private readonly Hud _hud;
    private readonly List<Sign> _signs = new();
    private readonly List<(Place Place, int Tick)> _lost = new();
    private int[] _pays = Array.Empty<int>();
    private int _counted = -1;
    private IMatch? _match;

    public PlaceWatch(Hud hud) => _hud = hud;

    private GameState State => _match!.State;

    public void Attach(IMatch match)
    {
        if (_match is not null) _match.Ticked -= OnTick;
        _match = match;
        _signs.Clear();
        _lost.Clear();
        _counted = -1;
        match.Ticked += OnTick;
    }

    public IReadOnlyList<Sign> Signs => _signs;

    /// <summary>Ett tecken till. Det som redan stiger från samma person försvinner.</summary>
    public void Show(Sign sign)
    {
        if (sign.Person >= 0) _signs.RemoveAll(s => s.Person == sign.Person);
        _signs.Add(sign);
    }

    public void Age(double delta)
    {
        foreach (var s in _signs) s.Age += delta;
        _signs.RemoveAll(s => s.Age > SignSeconds);
    }

    /// <summary>Tick tills platsen betalar, när det är mindre än en minut kvar och en vimpel hänger där. Annars null.</summary>
    public int? PaysIn(Place place)
    {
        if (place.Flag == GameMap.NoOwner) return null;
        if (_counted != State.TickCount || _pays.Length != State.Places.Count)
        {
            _counted = State.TickCount;
            _pays = State.Places.Select(State.TicksToPayment).ToArray();
        }
        return _pays[place.Id] is >= 0 and <= SoonTicks and var left ? left : null;
    }

    /// <summary>Håller någon på att ta platsen, så att vi ser det?</summary>
    public bool IsBeingTaken(Place place) => place.Taker != GameMap.NoOwner && _hud.Eyes.Sees(place.Tile);

    /// <summary>Hur långt den som tar platsen har kommit, 0 till 1.</summary>
    public float ShareTaken(Place place) => Mathf.Clamp(place.TakeTicks / (float)_hud.Data.Places!.TakeTicks, 0, 1);

    /// <summary>Platserna med vår vimpel som någon annan håller på att ta, och de som just är förlorade.</summary>
    public IEnumerable<TilePoint> InDanger =>
        State.Places.Where(p => _hud.IsOurSide(p.Flag) && IsBeingTaken(p)).Select(p => p.Tile)
            .Concat(_lost.Where(l => State.TickCount - l.Tick < LostTicks && !_hud.IsOurSide(l.Place.Flag)).Select(l => l.Place.Tile));

    private void OnTick()
    {
        foreach (var e in State.Events)
            switch (e.Kind)
            {
                case GameEventKind.PlaceTaken:
                    var place = State.Places[e.Place];
                    _signs.Add(new Sign(-1, place.Tile, PlaceArt.Icon(_hud.Data, place.Def), PersonView.PlayerColors[e.Player % PersonView.PlayerColors.Length]));
                    if (e.Target >= 0 && _hud.IsOurSide((byte)e.Target)) _lost.Add((place, State.TickCount));
                    break;
                // Vad grannens gubbe har i fickan är hans hemlighet.
                case GameEventKind.PocketFilled when e.Player == _hud.Me:
                    Show(new Sign(e.Person, e.At, PlaceArt.Icon(_hud.Data, _hud.Data.Heroes.Pocket[e.Trick]), Style.PaperLight));
                    break;
                // Där det ligger, och hos den som tog upp det. Sixten och Major lägger det i gubbens ficka utan att han är med.
                case GameEventKind.PocketDropped when e.Player == _hud.Me:
                    _signs.Add(new Sign(-1, e.At, PlaceArt.Icon(_hud.Data, _hud.Data.Heroes.Pocket[e.Trick]), Style.PaperLight));
                    break;
                case GameEventKind.PocketFound when e.Player == _hud.Me:
                    Show(new Sign(e.Person, e.At, PlaceArt.Icon(_hud.Data, _hud.Data.Heroes.Pocket[e.Trick]), Style.PaperLight));
                    break;
                case GameEventKind.AbilityFilled when e.Player == _hud.Me:
                    Show(new Sign(e.Person, e.At, PlaceArt.Icon(_hud.Data, _hud.Data.Heroes.Abilities[e.Trick]), Style.PaperLight));
                    break;
            }
    }
}

/// <summary>Bilderna och orden för platserna och för det Algot och Holger kan göra.</summary>
public static class PlaceArt
{
    /// <summary>Platsens tecken: art/ui/plats_id, och tills den bilden finns något som liknar det den ger.</summary>
    public static string Icon(GameData data, PlaceDef place) =>
        Own("plats_" + place.Id) ?? (place.Gift.Length > 0 ? Icons.Good(data, place.Gift[0].Good) : place.IsTower ? Icons.Symbol("patron") : Icons.Symbol("klocka"));

    /// <summary>Egenskapens eller sakens tecken: art/ui/knep_id, och tills den bilden finns varan den kostar eller är gjord av.</summary>
    public static string Icon(GameData data, HeroTrick trick) =>
        Own("knep_" + trick.Id) ?? (trick.Id == "rokt_abborre" ? Icons.Good(data, data.GoodIndex("abborre"))
            : trick.Cost.Length > 0 ? Icons.Good(data, trick.Cost[0].Good) : trick.Kind == TrickKind.Charge ? Icons.Symbol("storma") : Icons.Symbol("klocka"));

    private static string? Own(string name) => Icons.Symbol(name) is var path && ResourceLoader.Exists(path) ? path : null;
}
