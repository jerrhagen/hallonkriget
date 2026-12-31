using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.Ui;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;
using Hallonkriget.Sim.Scouts;

namespace Hallonkriget.Game.View;

/// <summary>
/// Sixten och Major på ärende: så länge simuleringen har dem ute (Scout.IsOut) är det den som säger var de är, och vyn
/// springer ikapp och ritar det de gör. När de är hemma igen tar livet på gården vid (Mascots.cs).
/// </summary>
public sealed partial class Mascots
{
    /// <summary>Hundarna som har följt med Major, och var han var nyss: de går i hans spår.</summary>
    private sealed class Followers
    {
        public readonly List<Klippdocka> Dogs = new();
        public readonly List<Vector2> Trail = new(), From = new(), To = new();
    }

    private readonly Dictionary<int, Followers> _packs = new();
    private Node2D _layer = null!;

    private void LeadThem(bool snap = false)
    {
        foreach (var k in _keepers)
        {
            var scout = State.ScoutOf(k.Pet.Player);
            k.Pet.Lead(scout is { IsOut: true } ? scout : null, scout is { IsOut: true } ? Errand(k, scout) : null, snap);
            FollowWithDogs(k.Pet, scout);
        }
    }

    /// <summary>Det den gör på sitt ärende, till raden vid musen, och hur den ser ut när den är framme.</summary>
    private MascotPost Errand(Keeper k, Scout s)
    {
        var house = s.House >= 0 ? State.Buildings[s.House] : null;
        string name = NarratorLines.Small(house?.Def.Name ?? "");
        string loot = s.Carrying >= 0 ? _match.Data.Goods[s.Carrying].Name.ToLowerInvariant() : "";
        string other = s.Quarry >= 0 && ScoutPet(s.Quarry) is { } prey ? prey.Called : "någon";
        var at = WorldView.TileCenter(s.Tile);
        MascotPost Post(MascotPose pose, string doing, Vector2 offset = default, float lift = 0, int look = 0) => new("arende", at + offset, s.Tile, pose, doing, look) { Lift = lift, Going = doing };
        switch (s.State)
        {
            case ScoutState.Fleeing: return Post(MascotPose.Stand, s.IsCat ? "Drar sig tillbaka. Det är taktik." : "Omgrupperar. Fort.");
            case ScoutState.Chasing: return Post(MascotPose.Stand, $"Jagar {other}. Allt annat får vänta.");
            case ScoutState.Charging: return Post(MascotPose.Stand, "Har hört visselpipan och springer med de andra.");
            case ScoutState.Returning: return Post(MascotPose.Stand, loot != "" ? $"På väg hem med något i munnen: {loot}." : "På väg hem.");
            case ScoutState.Going: return Post(MascotPose.Stand, house is not null ? $"På väg till {name}." : "På väg dit han blev skickad.");
        }
        if (!s.IsCat)
        {
            // Skäller åt det håll där någon är.
            var someone = State.People.Where(p => p.Owner != s.Owner && !p.Inside && Apart(p.Tile, s.Tile) <= 4).OrderBy(p => Apart(p.Tile, s.Tile)).ThenBy(p => p.Id).FirstOrDefault();
            int look = someone is null ? 0 : someone.Tile.X < s.Tile.X ? -1 : 1;
            return Post(someone is not null ? MascotPose.Bark : MascotPose.Stand, s.Pack.Count > 0 ? "Håller ställningen. Hundarna lyder honom." : "Håller ställningen. Den som bär något tappar det.", look: look);
        }
        if (house is { Def.Table: > 0 })
        {
            var corner = new Vector2(house.Origin.X * T, (house.Origin.Y + house.Def.Height) * T);
            return Post(MascotPose.SitFront, "Sitter på bordet. Ingen äter så länge.", corner + new Vector2(150, -52) - at, 44);
        }
        if (house is not null) return Post(MascotPose.Crouch, s.Waited > 0 ? $"Väntar vid {name} tills det finns något att ta." : $"Har sett något vid {name}.", new Vector2(-34, 4), 0, 1);
        return Post(MascotPose.Sit, "Sitter och tittar. Går hem när han har sett nog.");
    }

    private Mascot? ScoutPet(int player) => _all.FirstOrDefault(m => m.Player == player);

    /// <summary>Den som blev bortjagad håller sig undan en stund.</summary>
    private MascotPost? InHiding(Keeper k)
    {
        if (State.ScoutOf(k.Pet.Player) is not { State: ScoutState.Hiding } s || Home(k.Pet.Player, evenTaken: true) is not { } home) return null;
        int left = s.Timer / Second + 1;
        return k.Pet.IsCat
            ? new MascotPost($"goms{home.Id}", HidingPlace(home), home.Entrance, MascotPose.Peek, $"Under stugan. Kommer fram om {left} sekunder.")
            : Yardside(home, $"skams{home.Id}", 96, 24, MascotPose.Sleep, $"Låtsas sova. Är i tjänst igen om {left} sekunder.", -1);
    }

    /// <summary>Är den ute på ett ärende eller gömd? Då sitter den inte vid snåret och stirrar.</summary>
    private bool IsAway(Keeper k) => State.ScoutOf(k.Pet.Player) is { State: not ScoutState.Home };

    // ---- Hundarna ----

    private void FollowWithDogs(Mascot pet, Scout? scout)
    {
        int wanted = scout?.Pack.Count ?? 0;
        if (wanted == 0 && !_packs.ContainsKey(pet.Player)) return;
        if (!_packs.TryGetValue(pet.Player, out var pack)) _packs[pet.Player] = pack = new Followers();
        while (pack.Dogs.Count > wanted)
        {
            pack.Dogs[^1].QueueFree();
            pack.Dogs.RemoveAt(pack.Dogs.Count - 1);
            pack.From.RemoveAt(pack.Dogs.Count);
            pack.To.RemoveAt(pack.Dogs.Count);
        }
        while (pack.Dogs.Count < wanted)
        {
            var kennel = State.Buildings[scout!.Pack[pack.Dogs.Count]];
            var dog = new Klippdocka("vakthund") { Scale = Vector2.One * PersonView.FigureScale * 1.15f };
            dog.SetPhase(pack.Dogs.Count * 0.37f);
            pack.Dogs.Add(dog);
            pack.From.Add(WorldView.TileCenter(kennel.Entrance));
            pack.To.Add(WorldView.TileCenter(kennel.Entrance));
            _layer.AddChild(dog);
        }
        if (wanted == 0)
        {
            _packs.Remove(pet.Player);
            return;
        }
        pack.Trail.Insert(0, pet.At);
        if (pack.Trail.Count > 60) pack.Trail.RemoveAt(60);
        for (int i = 0; i < pack.Dogs.Count; i++)
        {
            var behind = pack.Trail[Mathf.Min(pack.Trail.Count - 1, 3 + i * 3)] + new Vector2(pet.At == behindOf(i) ? -46 - i * 34 : 0, i % 2 == 0 ? 16 : -14);
            pack.From[i] = pack.To[i];
            pack.To[i] = pack.To[i].MoveToward(behind, 46);
        }

        Vector2 behindOf(int i) => pack.Trail[Mathf.Min(pack.Trail.Count - 1, 3 + i * 3)];
    }

    private void ShowDogs(float alpha, float seconds, Rect2 near)
    {
        foreach (var (player, pack) in _packs)
            for (int i = 0; i < pack.Dogs.Count; i++)
            {
                var dog = pack.Dogs[i];
                var at = pack.From[i].Lerp(pack.To[i], alpha);
                float moved = at.DistanceTo(dog.Position);
                bool walks = pack.From[i].DistanceTo(pack.To[i]) > 0.5f;
                dog.Position = at;
                dog.Visible = dog.OnScreen = near.HasPoint(at) && (!_eyes.IsOn || !State.AreEnemies(player, _match.LocalPlayer) || _eyes.Sees(at));
                if (walks) dog.Face(pack.To[i] - pack.From[i]);
                dog.Play(walks ? "lunka" : ScoutPet(player)?.Post?.Pose == MascotPose.Bark ? "skalla" : "vila");
                dog.Advance(seconds, moved / dog.Scale.X);
            }
    }

    // ---- Händelserna ----

    /// <summary>Det Sixten och Major gjorde i ticket: skallet, bettet och flykten. Det andra syns på dem själva.</summary>
    public void Show(GameEvent e, WorldView world)
    {
        if (ScoutPet(e.Player) is not { } pet) return;
        switch (e.Kind)
        {
            case GameEventKind.Barked or GameEventKind.Bit:
                float side = e.Kind == GameEventKind.Bit ? Mathf.Sign(WorldView.TileCenter(e.At).X - pet.At.X + 0.01f) : pet.Heading;
                world.Effects.Sound("skall", pet.At + new Vector2(side * 42, 0), 40, side);
                break;
            case GameEventKind.ChasedOff:
                world.Effects.Float("skrack", pet.At, 58, 0.7f, 0);
                world.Effects.Puff(pet.At, 3, 0.8f, exhaust: false);
                break;
        }
    }
}
