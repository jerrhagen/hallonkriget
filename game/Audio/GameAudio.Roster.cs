using System;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Audio;

/// <summary>
/// Folkets svar när man klickar på dem eller ger en order, och muttrandet när något har tagit slut. Vem som låter hur står i
/// Voices, och vad de säger i art/ljud/voices.py.
///
/// Det finns bara en mun: medan någon svarar, och en liten stund till, svarar ingen annan. Då hörs i stället träskorna eller
/// skaften, som när rösterna är avstängda i inställningarna.
/// </summary>
public partial class GameAudio
{
    private const string VoiceBus = "Röster";

    /// <summary>Så här länge är det tyst efter ett svar, i sekunder.</summary>
    private const double Breath = 0.35;

    /// <summary>Kortaste tid mellan två som muttrar av sig själva, och så långt från mitten av bilden som det hörs (1 är kanten).</summary>
    private const double MutterGap = 40;
    private const float MutterWithin = 1;

    /// <summary>Den som muttrar för sig själv är så här mycket svagare än den som svarar.</summary>
    private const float MutterQuieter = 7;

    /// <summary>
    /// Den som svarar spelaren är aldrig svagare än så här: nästan som mitt i bilden på det avstånd spelet börjar med. Världen runt
    /// omkring blir svagare när man zoomar ut, men en order ger man ofta därifrån, eller till en grupp utanför bilden.
    /// </summary>
    private const float AnswerFloor = -1;

    private AudioStreamPlayer2D _mouth = null!;
    private double _silentUntil, _lastMutter = -MutterGap, _lastClick;
    private int _clicked = -1, _clicks;

    /// <summary>Så står reglaget från början. Då har rösterna sina egna nivåer (art/ljud/catalog.py), och ovanför det blir de starkare.</summary>
    private const float UsualVoices = 0.8f;
    private static readonly float VoiceBoost = -Mathf.LinearToDb(UsualVoices * UsualVoices);
    private float _voiceVolume = UsualVoices;

    /// <summary>Folkets röster, 0–1, mot de andra ljuden på gården: de följer också ljudets volym. Noll är av, och då hörs träskorna i stället.</summary>
    public float VoiceVolume
    {
        get => _voiceVolume;
        set => Change(ref _voiceVolume, Mathf.Clamp(value, 0, 1));
    }

    private bool VoicesOn => _voiceVolume > Mute;

    private void AddVoices() => AddChild(_mouth = new AudioStreamPlayer2D { Bus = VoiceBus, Attenuation = 0.0001f, MaxDistance = 100000, AreaMask = 0 });

    /// <summary>Någon har klickat på p, eller gett hen en order. Djuren, hästen och cykeln svarar på sitt sätt, och folket med sin röst.</summary>
    public static void Answer(Person p, Vector2 at, VoiceMood mood)
    {
        if (Instance is not { } audio || World is not { } world) return;
        var state = world.Match.State;
        string body = BodyOf(state.Data, p);
        if (Speaks(body, mood) && audio.Say(p, at, audio.MoodOf(p, mood), AnswerFloor)) return;
        // En grupp som bara väljs är tyst när rösterna är avstängda.
        if (audio.VoicesOn || p.Group < 0 || mood == VoiceMood.Ordered) Hear(body, at, own: true);
    }

    /// <summary>Den som har något att klaga på gör det, och det gör den som blir petad på för femte gången också.</summary>
    private VoiceMood MoodOf(Person p, VoiceMood mood)
    {
        if (mood != VoiceMood.Picked) return mood;
        _clicks = p.Id == _clicked && _clock - _lastClick < Voices.Forgets ? _clicks + 1 : 1;
        (_clicked, _lastClick) = (p.Id, _clock);
        return _clicks > Voices.Patience || Voices.IsCross(World!.Match.State, p) ? VoiceMood.Grumbling : mood;
    }

    /// <summary>Någon har just fått slut på det hen arbetar med. Hörs bara för den som har hen i bild, och inte ofta.</summary>
    private void Mutter(Person p, Vector2 at)
    {
        if (_clock - _lastMutter < MutterGap || MusicMode == MusicMode.Battle || GainAt(at) < -4 * MutterWithin - 3) return;
        if (Say(p, at, VoiceMood.Grumbling, OwnFloor, MutterQuieter)) _lastMutter = _clock;
    }

    private bool Say(Person p, Vector2 at, VoiceMood mood, float floor, float quieter = 0)
    {
        // Medan filmen hoppar i matchen finns ingen gård att höra något från (Filmning.cs).
        if (World is not { } world || !VoicesOn || _mouth.Playing || _clock < _silentUntil) return false;
        string name = Voices.Sound(world.Match.State, p, mood);
        if (_bank.PickFresh(name) is not { } stream) return false;
        _mouth.Stream = stream;
        _mouth.VolumeDb = Mathf.Max(GainAt(at), floor) - quieter + (float)_random.NextDouble() - 0.5f;
        // Aldrig precis lika två gånger, men så lite att slaget går att känna igen.
        _mouth.PitchScale = 1 + (float)(_random.NextDouble() - 0.5) * 0.04f;
        _mouth.GlobalPosition = PanPosition(at);
        _mouth.Play();
        _silentUntil = _clock + stream.GetLength() / _mouth.PitchScale + Breath;
        Count(name, at);
        return true;
    }

    // ---- Mitt i striden ----

    /// <summary>
    /// Ett "oj" i taget och sedan en paus, så att en stor strid inte jämrar sig. Den första som jublar hörs, en till får fylla i,
    /// och sedan är det klart: resten av gruppen gör gesten utan ljud.
    /// </summary>
    private const double CryGap = 5, CheerApart = 0.9, CheersFor = 20;
    private const int MostCheers = 2, Several = 3, Beside = 2;
    private const float SecondCheer = 4;

    private double _lastCry = -CryGap, _lastCheer = -CheersFor, _cheersFrom = -CheersFor;
    private int _cheers;

    /// <summary>Någon gjorde illa sig, eller hajade till. Går vid sidan av munnen, så att den som svarar på en order inte tystas.</summary>
    public static void Cry(Person p, Vector2 at)
    {
        if (Instance is not { VoicesOn: true } audio || World is not { } world || audio._clock - audio._lastCry < CryGap) return;
        if (audio.Shout(Voices.Sound(world.Match.State, p, VoiceMood.Startled), at, 0, 1)) audio._lastCry = audio._clock;
    }

    /// <summary>Någon har vunnit och jublar: några stycken om det står flera av de egna just där, och annars en ensam.</summary>
    public static void Cheer(Person p, Vector2 at)
    {
        if (Instance is not { VoicesOn: true } audio || World is not { } world) return;
        if (audio._clock - audio._cheersFrom >= CheersFor) audio._cheers = 0;
        if (audio._cheers >= MostCheers || audio._clock - audio._lastCheer < CheerApart) return;
        int with = 0;
        foreach (var o in world.Match.State.People)
            if (o.Owner == p.Owner && o.Unit >= 0 && Math.Max(Math.Abs(o.Tile.X - p.Tile.X), Math.Abs(o.Tile.Y - p.Tile.Y)) <= Beside) with++;
        if (!audio.Shout(with >= Several && audio._cheers == 0 ? "hurra" : "hurra_ensam", at, audio._cheers * SecondCheer, 1 + (float)(audio._random.NextDouble() - 0.5) * 0.06f)) return;
        if (audio._cheers++ == 0) audio._cheersFrom = audio._clock;
        audio._lastCheer = audio._clock;
    }

    private bool Shout(string name, Vector2 at, float quieter, float pitch)
    {
        if (!IsInSight(at)) return false;
        // Ropen delar spelare med gårdens ljud, så reglaget för rösterna räknas in här.
        float gain = GainAt(at) - quieter + VoiceBoost + Mathf.LinearToDb(_voiceVolume * _voiceVolume);
        return gain > Inaudible && PlayAt(new SoundSource(name, at, SoundKind.Combat), gain, pitch);
    }

    /// <summary>Hönsen, gässen, suggorna, Rosa och Brunte har redan läten, och på en order plingar cyklisten.</summary>
    private static bool Speaks(string body, VoiceMood mood) => body is "trasko" or "skaft" || body == "cykelklocka" && mood != VoiceMood.Ordered;
}
