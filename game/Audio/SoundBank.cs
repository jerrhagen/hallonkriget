using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;

namespace Hallonkriget.Game.Audio;

/// <summary>
/// Ljudfilerna. Ett ljud heter som i art/ljud/catalog.py och ligger som effects/namn_1.wav,
/// namn_2.wav och så vidare. Musiken och bakgrunden är långa och ligger som OGG. Saknas en fil är ljudet
/// tyst; spelet går ändå.
/// </summary>
public sealed class SoundBank
{
    public static readonly string[] EffectNames =
    {
        "yxa", "sag", "hammare", "sten", "lie", "plask", "kvarn", "stad", "stickor", "spade", "bryta", "brak", "trad_faller",
        "hammarslag", "sagdrag", "hacka", "kratta", "hyvel", "klinga", "slip", "balg", "klipp", "mjolk",
        "slev", "paddel", "grissla", "skinn", "skruva", "trampa", "eldraka",
        "dorr", "steg", "koppar", "prassel", "port",
        "hona", "gas", "gris", "ko", "far", "hund", "tupp", "gok", "uggla", "kraka", "groda", "jama", "kattilska", "frusta",
        "klick", "placera", "klart", "varning", "trasko", "skaft",
        "traff", "parad", "lock", "tung", "piska", "agg", "fallan", "vedtra", "slangbella", "katapult", "salthagel", "vas", "suck", "cykelklocka", "cykelstod", "rafsa_ur",
        "spott", "mossa_ner", "mossa_damm", "mossa_svep", "rafsa_faller", "nasan", "riv", "tjuga_ur", "baktandning", "ventil", "hurra", "hurra_ensam",
        "traktor", "angmaskin", "skrinda", "bil",
        "kyrkklocka", "kaffepanna", "vallingklocka", "snarklocka", "snarklocka_granne", "tick",
        "aska", "blad", "papper",
        "skolklocka", "visselpipa", "lina", "vimpel", "termos", "tugga", "stubin", "smallare", "mangel_vev", "mangel_knarr", "mangel_slag", "mangel_sten", "buss", "bussdorr",
    };

    private readonly Dictionary<string, AudioStream[]> _effects = new();
    private readonly Dictionary<string, int> _last = new();
    private readonly Dictionary<string, List<int>> _unheard = new();
    private readonly Random _random;

    public int FileCount { get; private set; }

    /// <summary>Det som skulle ha funnits men inte gick att ladda.</summary>
    public List<string> Missing { get; } = new();

    public SoundBank(Random random)
    {
        _random = random;
        foreach (var name in EffectNames.Concat(Voices.EffectNames))
        {
            var variants = new List<AudioStream>();
            for (int i = 1; Load($"effects/{name}_{i}.wav") is { } stream; i++) variants.Add(stream);
            if (variants.Count == 0) Missing.Add(name);
            else _effects[name] = variants.ToArray();
        }
    }

    /// <summary>En av varianterna, inte samma som sist, eller null.</summary>
    public AudioStream? Pick(string name)
    {
        if (!_effects.TryGetValue(name, out var variants)) return null;
        if (variants.Length == 1) return variants[0];
        int last = _last.GetValueOrDefault(name, -1);
        int i = _random.Next(last < 0 ? variants.Length : variants.Length - 1);
        if (last >= 0 && i >= last) i++;
        _last[name] = i;
        return variants[i];
    }

    /// <summary>En bestämd variant, eller den sista som finns. Null om ljudet saknas.</summary>
    public AudioStream? Variant(string name, int i) => _effects.TryGetValue(name, out var variants) ? variants[Math.Min(i, variants.Length - 1)] : null;

    /// <summary>En röst säger allt den kan, i slumpad ordning, innan den säger något igen, och aldrig samma sak två gånger i rad.</summary>
    public AudioStream? PickFresh(string name)
    {
        if (!_effects.TryGetValue(name, out var variants)) return null;
        if (!_unheard.TryGetValue(name, out var left)) _unheard[name] = left = new List<int>();
        int last = _last.GetValueOrDefault(name, -1);
        if (left.Count == 0) left.AddRange(Enumerable.Range(0, variants.Length));
        var open = left.Count > 1 ? left.Where(i => i != last).ToList() : left;
        int pick = open[_random.Next(open.Count)];
        left.Remove(pick);
        _last[name] = pick;
        return variants[pick];
    }

    /// <summary>Musiken och bakgrunden: en fil var.</summary>
    public AudioStream? Track(string path, bool loop)
    {
        var stream = Load($"{path}.ogg");
        if (stream is AudioStreamOggVorbis ogg) ogg.Loop = loop;
        if (stream is null) Missing.Add(path);
        return stream;
    }

    private AudioStream? Load(string path)
    {
        path = $"res://Audio/{path}";
        if (!ResourceLoader.Exists(path)) return null;
        if (Pictures.Keep<AudioStream>(path) is not { } stream) return null;
        FileCount++;
        return stream;
    }
}
