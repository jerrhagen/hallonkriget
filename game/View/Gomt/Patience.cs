using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;

namespace Hallonkriget.Game.View;

/// <summary>
/// Sixten och Major svarar den som klickar på dem, en rad per klick, och blir tröttare. Efter sista raden går de därifrån en stund:
/// Sixten under stugan, Major på rond. När de har varit i fred ett tag börjar de om, i nästa omgång, som är kortare.
/// Grannens djur svarar också, men inte vänligt.
/// </summary>
public sealed class PetSecret : Secret
{
    /// <summary>Så länge ska de ha fått vara i fred för att räkna från början igen, och så länge är de borta. I sekunder.</summary>
    private const float Forgives = 25, Away = 75;

    /// <summary>Så länge sitter hen kvar, så att den sista raden hinner läsas. I tick.</summary>
    private const int Lingers = 14;

    private sealed class Patience
    {
        public int Clicks, Round, Strangers;
        public ulong Last;
        public int BackAt;
    }

    private readonly Dictionary<Mascot, Patience> _patience = new();

    public PetSecret(Secrets all) : base(all)
    {
        if (!all.Today.IsAprilFools) return;
        // Den första april heter de varandra. Ingen av dem säger något om det.
        foreach (var m in World.Mascots.All)
            m.Called = m.Called.Contains("Sixten") ? m.Called.Replace("Sixten", "Major") : m.Called.Replace("Major", "Sixten");
    }

    public override string Name => "sixten";

    private bool IsOwn(Mascot m) => m.Player == All.Match.LocalPlayer;

    public override void Click(Vector2 at)
    {
        if (World.Mascots.At(at, Mathf.Max(24, 13 / All.Zoom)) is { } pet) Poke(pet);
    }

    private void Poke(Mascot pet)
    {
        if (!_patience.TryGetValue(pet, out var p)) _patience[pet] = p = new Patience();
        ulong now = Time.GetTicksMsec();
        var texts = All.Texts;
        string who = pet.IsCat ? "sixten" : "major";
        if (!pet.IsCat && p.Clicks == 0) Secrets.Sound("hund", pet.Position, 7);
        if (!IsOwn(pet))
        {
            pet.Say(texts.Say(pet.IsCat ? "gran_katt" : "gran_hund", p.Strangers++), 4);
            return;
        }
        All.Match.Memory.Pokes++;
        if (Now < p.BackAt)
        {
            pet.Say(texts.Say(who + "_borta", p.Clicks++), 4);
            return;
        }
        if (now - p.Last > Forgives * 1000) p.Clicks = 0;
        p.Last = now;
        var rounds = pet.IsCat ? texts.Cat : texts.Dog;
        var lines = rounds[Mathf.Min(p.Round, rounds.Length - 1)];
        // På ett ärende går han inte ifrån: det är tjänst. Då kommer han aldrig till den raden heller.
        int last = lines.Length - (pet.IsLed ? 2 : 1);
        pet.Say(lines[Mathf.Min(p.Clicks, last)], 4);
        if (pet.IsLed) p.Clicks = Mathf.Min(p.Clicks + 1, last);
        else p.Clicks++;
        if (p.Clicks < lines.Length) return;
        (p.Clicks, p.Round) = (0, p.Round + 1);
        p.BackAt = Now + (int)(Away * Second);
        World.Mascots.Offend(pet, Now + Lingers, p.BackAt, texts.Say(who + "_gor", 0), texts.Say(who + "_gor", 1));
    }

    public override void Tick()
    {
        // Den fjortonde juli fyller Sixten år. Han säger det till den som frågar, och till trappan.
        if (!All.Today.IsDayOfWar || Now % 5 != 0) return;
        foreach (var m in World.Mascots.All)
            if (m is { IsCat: true, IsThere: true, Says: null } && m.Post?.Key.StartsWith("trapp") == true) m.Say(All.Texts.Say("sixten_fyller"), 0.8f);
    }

    public override void Force()
    {
        // Så många klick att han går.
        foreach (var m in World.Mascots.All)
            if (IsOwn(m))
                for (int i = 0; i < (m.IsCat ? All.Texts.Cat : All.Texts.Dog)[0].Length; i++) Poke(m);
    }
}

public sealed partial class Mascots
{
    private readonly Dictionary<Mascot, (int From, int Until, string Doing, string Going)> _offended = new();

    /// <summary>Hen har tröttnat på att bli klickad och håller sig borta mellan de två ticken.</summary>
    public void Offend(Mascot pet, int from, int until, string doing, string going) => _offended[pet] = (from, until, doing, going);

    private MascotPost? Offended(Keeper k)
    {
        if (!_offended.TryGetValue(k.Pet, out var how) || Now < how.From || Now >= how.Until || Home(k.Pet.Player) is not { } home) return null;
        if (k.Pet.IsCat && home.Def.StartPeople.Length > 0)
            return new MascotPost($"trott{home.Id}", HidingPlace(home), home.Entrance, MascotPose.Peek, how.Doing) { Pace = MascotPace.Trot, Going = how.Going };
        // Major går till tomtens bortre hörn och sätter sig med ryggen mot gården. Katten utan stuga gör likadant.
        var yard = YardOf(home);
        var middle = yard.GetCenter();
        bool west = k.Pet.At.X / T > middle.X;
        if (NearestFree(_map, Clamp(new Vector2(west ? yard.Position.X : yard.End.X, yard.Position.Y)), 5) is not { } corner) return null;
        return new MascotPost($"trott{home.Id}", WorldView.TileCenter(corner), corner, k.Pet.IsCat ? MascotPose.Lie : MascotPose.Sit, how.Doing, west ? -1 : 1) { Pace = MascotPace.Trot, Going = how.Going };
    }
}
