using Godot;

namespace Hallonkriget.Game.Audio;

/// <summary>Journalfilmen i menyn (Ui/JournalFilm.cs). Den har sin egen musik och sina egna ljud, så allt annat tiger medan den går.</summary>
public partial class GameAudio
{
    private const string FilmBus = "Film";

    /// <summary>Filmen är mixad för webben, 14 dB starkare än menyn. Halvvägs låter den som en film utan att någon hoppar till.</summary>
    private const float FilmCut = -6;

    private bool _filming;

    public void PlayFilm(VideoStreamPlayer film)
    {
        film.Bus = FilmBus;
        _filming = true;
        ApplyVolumes();
    }

    /// <summary>Filmen är slut eller överhoppad: menyns musik börjar om från tystnad.</summary>
    public void EndFilm()
    {
        if (!_filming) return;
        // Filmen har lämnat trädet men finns kvar: tråden som blandar ljudet kan vara mitt i att fråga den.
        LetTheMixerPass();
        _filming = false;
        ApplyVolumes();
        _music.Reset();
    }

    /// <summary>Filmen följer det högsta av de två reglagen. Den som har stängt av både ljud och musik ser den tyst.</summary>
    private float FilmVolume => Mathf.Max(_soundOn ? _soundVolume : 0, _musicOn ? _musicVolume : 0);
}
