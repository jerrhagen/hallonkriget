using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using static Hallonkriget.Game.View.WorldView;

namespace Hallonkriget.Game.View.Vilt;

/// <summary>
/// Ladusvalorna kring ladugården och logen: tre stycken som jagar i vida bågar, upp över taket och ner över gårdsplanen, från gryning
/// till skymning. Banan är en ren funktion av ticket, så de behöver inget minne.
/// </summary>
internal sealed class Swallow : WildAnimal
{
    private readonly Building _barn;
    private readonly Vector2 _middle;
    private readonly float _a, _b, _c, _wide, _phase;

    private Swallow(Wildlife land, Building barn, int number) : base(land, 4000 + barn.Id * 4 + number, "svala", 0.36f)
    {
        _barn = barn;
        _middle = new Vector2(barn.Origin.X + barn.Def.Width / 2f, barn.Origin.Y + barn.Def.Height * 0.8f) * Tile;
        var r = land.Random(Id, 4);
        (_a, _b, _c, _wide, _phase) = (r.Range(0.085f, 0.105f), r.Range(0.061f, 0.079f), r.Range(0.043f, 0.066f), r.Range(0.85f, 1.2f), r.Range(0, 60));
        Seen = 0;
    }

    public static void MoveIn(Wildlife land, Building barn)
    {
        for (int i = 0; i < 3; i++) land.Add(new Swallow(land, barn, i));
    }

    protected override float SeenFrom => 0.34f;

    protected override void Tick(int now)
    {
        float hour = GameClock.MinuteOfDay(Land.Clock) / 60f;
        bool flies = hour > 4 + Id % 3 * 0.2f && hour < 21.4f - Id % 3 * 0.3f && _barn.Stage == BuildingStage.Done && !_barn.IsTaken;
        // Kvällens sista varv går in under takfoten
        Seen = Mathf.Clamp(Seen + (flies ? 0.08f : -0.08f), 0, 1);
        if (Seen <= 0) return;
        var before = At;
        float height = Height;
        (At, Height) = Path(now * 0.1f + _phase);
        var moved = At - before;
        if (Mathf.Abs(moved.X) > 1.5f) Facing = moved;
        float climb = Height - height - moved.Y * 0.5f;
        Pitch = Mathf.Clamp(Mathf.Atan2(climb, Mathf.Max(10, Mathf.Abs(moved.X))), -0.8f, 0.8f) * 0.8f;
        // Slår med vingarna uppför och glider utför, i korta stötar
        Motion = climb > 0 || (now + Id * 5) % 13 < 5 ? "flyga" : "segla";
    }

    /// <summary>Tre bågar med olika takt i varandra: banan upprepar sig aldrig så att det märks.</summary>
    private (Vector2 At, float Height) Path(float t)
    {
        float x = Mathf.Sin(t * _a * Mathf.Tau) + 0.45f * Mathf.Sin(t * _b * 2.6f * Mathf.Tau + 1.3f);
        float y = Mathf.Sin(t * _b * Mathf.Tau * 1.35f + 0.7f) + 0.4f * Mathf.Cos(t * _c * 3.1f * Mathf.Tau);
        float up = 92 + 58 * Mathf.Sin(t * _c * Mathf.Tau * 2 + 2.1f) + 24 * Mathf.Sin(t * _a * Mathf.Tau * 2.2f);
        return (_middle + new Vector2(x * 2.1f, y * 1.15f) * Tile * _wide, Mathf.Max(16, up));
    }
}
