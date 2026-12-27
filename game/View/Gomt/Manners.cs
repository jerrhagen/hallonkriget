using Hallonkriget.Sim;

namespace Hallonkriget.Game.View;

/// <summary>
/// Det gömda ska hittas av den som letar, och aldrig tränga sig på. Det som kommer med text utan att någon har klickat följer de här
/// reglerna (docs/gomt.md, Att inte vara i vägen). Utan Godot, så att de provas av sim.tests (Gomt).
/// </summary>
public static class Manners
{
    /// <summary>Så länge har en ny spelare nog att läsa. Ingen gömd text kommer av sig själv innan dess, inte heller i loggen.</summary>
    public const int QuietTicks = 20 * 60 * GameState.TicksPerSecond;

    /// <summary>
    /// Når ett tryck med fingret det gömda? took: trycket valde något. before och after: huset eller personen vars sida låg uppe före och
    /// efter trycket, eller null. Trycket som öppnar en sida är spelets, och den som bara ville läsa om brunnen får inget rop på köpet.
    /// Nästa tryck på samma sak har spelet inget för, och då svarar det gömda.
    /// </summary>
    public static bool Reaches(bool took, object? before, object? after) => !took || before is not null && before.Equals(after);
}

/// <summary>
/// När radion i köksfönstret säger något: till den som har zoomat ända in på fönstret, släppt allt annat och väntat. Den säger ett par
/// rader om dagen, och kommer något annat att läsa tiger den med en gång. Raden som ingen hann läsa sägs om en annan gång.
/// </summary>
public sealed class RadioHours
{
    /// <summary>Sekunder: så länge ska någon ha lyssnat, så länge syns en rad, och så länge är det bara musik till nästa.</summary>
    public const float Listens = 12, Reads = 7.5f, Pauses = 20;

    /// <summary>Så många rader säger den på en speldag.</summary>
    public const int MostADay = 2;

    private float _clock;
    private int _day = -1, _said;

    /// <summary>En rad syns just nu.</summary>
    public bool Speaks { get; private set; }

    /// <summary>Vilken rad i ordningen som sägs eller sades senast. Den första är noll.</summary>
    public int Line { get; private set; } = -1;

    /// <summary>
    /// En bildruta. listens: kameran är vid fönstret och spelaren har inget annat för sig. Svarar true när en ny rad ska fram.
    /// </summary>
    public bool Update(float seconds, int tick, int day, bool listens)
    {
        if (day != _day) (_day, _said) = (day, 0);
        if (!listens || tick < Manners.QuietTicks)
        {
            if (Speaks && _clock < Reads / 2) (Line, _said) = (Line - 1, _said - 1);
            (Speaks, _clock) = (false, 0);
            return false;
        }
        _clock += seconds;
        if (Speaks)
        {
            if (_clock > Reads) (Speaks, _clock) = (false, 0);
            return false;
        }
        if (_said >= MostADay || _clock < (_said == 0 ? Listens : Pauses)) return false;
        (Speaks, _clock, _said, Line) = (true, 0, _said + 1, Line + 1);
        return true;
    }

    /// <summary>Hur länge raden har synts, i sekunder.</summary>
    public float Shown => Speaks ? _clock : 0;
}
