using System;
using System.Collections.Generic;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Advice;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// När samma råd får komma tillbaka: tidigast tre minuter efter att det kom fram, utom när något tog dess plats innan det gick att läsa. Så
/// länge det står kvar i bubblan är det samma råd. Utan Godot, så att den provas av sim.tests (Advice).
/// </summary>
public sealed class AdviceBook
{
    /// <summary>Så många sekunder är det minst mellan två gånger.</summary>
    public const double Apart = 180;

    private readonly Dictionary<string, (double At, double Seen)> _said = new();
    private string? _standing;
    private double _clock;

    /// <summary>Det här står i bubblan nu, eller null.</summary>
    public void Update(double seconds, string? standing)
    {
        _clock += seconds;
        if (standing is not null)
        {
            var (at, seen) = standing != _standing && MayReturn(standing) && IsRead(standing) || !_said.ContainsKey(standing) ? (_clock, 0) : _said[standing];
            _said[standing] = (at, seen + seconds);
        }
        _standing = standing;
    }

    /// <summary>Får rådet stå i bubblan nu?</summary>
    public bool May(string text) => IsStanding(text) || MayReturn(text);

    public bool IsStanding(string text) => text == _standing;

    public void Clear()
    {
        _said.Clear();
        _standing = null;
    }

    private bool MayReturn(string text) => !IsRead(text) || _clock - _said[text].At >= Apart;

    /// <summary>Har det stått så länge att de flesta har läst det?</summary>
    public bool IsRead(string text) => _said.TryGetValue(text, out var said) && said.Seen >= Advisor.ReadingTicks(text) * 0.75 / GameState.TicksPerSecond;
}
