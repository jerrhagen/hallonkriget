using System.Collections.Generic;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Events;

namespace Hallonkriget.Sim;

/// <summary>Varor på väg till en lagkamrat.</summary>
public readonly record struct Parcel(byte From, byte To, int Good, int Count, int ArrivesAt);

/// <summary>
/// Lag: vilka som är fiender, delad seger, och varor till en lagkamrat. Utan lag är alla fiender med alla, och då läggs
/// ingenting till i kontrollsumman, så en match utan lag spelas precis som före lagen fanns.
///
/// Här ligger också återkomsten: en människa som tappade kontakten får tillbaka sin gård av datorn.
/// </summary>
public sealed partial class GameState
{
    /// <summary>Så länge är ett lass på väg, och så mycket får plats på det.</summary>
    public const int ParcelTicks = 30 * TicksPerSecond, ParcelMax = 25;

    private readonly List<Parcel> _parcels = new();

    /// <summary>Lassen som är på väg mellan lagkamrater.</summary>
    public IReadOnlyList<Parcel> Parcels => _parcels;

    /// <summary>Slåss de två mot varandra? Ingen är sin egen fiende, och inte sin lagkamrats. Den som inte finns är ingens lagkamrat.</summary>
    public bool AreEnemies(int a, int b) => a != b && (!Exists(a) || !Exists(b) || _players[a].Team == 0 || _players[a].Team != _players[b].Team);

    private bool Exists(int player) => (uint)player < (uint)_players.Count;

    /// <summary>Två olika spelare i samma lag.</summary>
    public bool AreTeammates(int a, int b) => a != b && !AreEnemies(a, b);

    /// <summary>Har spelaren vunnit? Laget delar segern, också med den vars gård föll på vägen.</summary>
    public bool HasWon(int player) => Winner >= 0 && !AreEnemies(player, Winner);

    // ---- Lasset ----

    /// <summary>
    /// Skickar varor ur förråden till en lagkamrat: det som finns, högst ett lass. De är borta på en gång och framme efter en
    /// halv minut.
    /// </summary>
    private void SendGoods(byte player, int to, int good, int count)
    {
        if (to < 0 || to >= _players.Count || !AreTeammates(player, to) || _players[to].Defeated || StoreFor((byte)to) is null) return;
        if (good < 0 || good >= Data.Goods.Count) return;
        int left = IntMath.Min(count, ParcelMax), sent = 0;
        foreach (var b in _buildings)
        {
            if (b.Owner != player || !b.Def.IsStorage || b.Stage != BuildingStage.Done || b.IsTaken) continue;
            while (sent < left && Available(b, good) > 0 && b.TakeOutput(good)) sent++;
        }
        if (sent == 0) return;
        _parcels.Add(new Parcel(player, (byte)to, good, sent, TickCount + ParcelTicks));
        Emit(new GameEvent(GameEventKind.ParcelSent, player, Target: to, Good: good, Count: sent));
    }

    /// <summary>Lassen som är framme. Har mottagaren inget förråd kvar vänder det hem igen.</summary>
    private void UpdateParcels()
    {
        for (int i = 0; i < _parcels.Count; i++)
        {
            var p = _parcels[i];
            if (p.ArrivesAt > TickCount) continue;
            _parcels.RemoveAt(i--);
            var store = StoreFor(p.To);
            byte owner = store is null ? p.From : p.To;
            if ((store ?? StoreFor(p.From)) is not { } door) continue;
            for (int n = 0; n < p.Count; n++) door.PutOnTop(p.Good);
            Emit(new GameEvent(GameEventKind.ParcelArrived, owner, Target: p.From, Building: door.Id, At: door.Entrance, Good: p.Good, Count: p.Count));
        }
    }

    /// <summary>Stugan, eller något annat förråd som står kvar.</summary>
    private Building? StoreFor(byte player)
    {
        foreach (var b in _buildings)
            if (b.Owner == player && b.Def.IsStorage && b.Stage == BuildingStage.Done && !b.IsTaken) return b;
        return null;
    }

    // ---- Den som kommer tillbaka ----

    /// <summary>
    /// En människa sköter gården igen. Datorns planer glöms, men soldaterna fortsätter dit de var på väg tills de får andra order.
    /// Bara den som var människa när matchen började: en gård som datorn alltid har skött har ingen att lämnas tillbaka till.
    /// </summary>
    private void TakeBackFromComputer(int player)
    {
        if (player < 0 || player >= _players.Count || !_players[player].IsComputer || !_players[player].StartedAsHuman) return;
        _players[player].IsComputer = false;
        _computers[player] = null;
    }

    /// <summary>Lagen står i spelarna. Lassen räknas bara när det finns några.</summary>
    private void AddParcelsToHash(ref StateHasher h)
    {
        if (_parcels.Count == 0) return;
        h.Add(_parcels.Count);
        foreach (var p in _parcels)
        {
            h.Add(p.From);
            h.Add(p.To);
            h.Add(p.Good);
            h.Add(p.Count);
            h.Add(p.ArrivesAt);
        }
    }
}
