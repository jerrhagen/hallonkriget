using System;
using Godot;
using Hallonkriget.Game.Audio;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Spelarens inställningar, i user://installningar.cfg. Allt som läser en inställning lyssnar på Changed.
///
/// Volymerna, 0–100, är ljudnodens egna (GameAudio), som sparar dem i user://ljud.cfg.
/// </summary>
public static class Settings
{
    public const string Path = "user://installningar.cfg";

    /// <summary>Gränssnittets storlekar i procent: liten, vanlig och stor.</summary>
    public static readonly int[] Scales = { 85, 100, 115 };

    public static int Sound => Mathf.RoundToInt((GameAudio.Instance?.SoundVolume ?? 0) * 100);
    public static int Music => Mathf.RoundToInt((GameAudio.Instance?.MusicVolume ?? 0) * 100);

    /// <summary>[spel] prat: rådgivarens prat. Varningarna går inte att slå av.</summary>
    public static bool Chatter { get; private set; } = true;

    /// <summary>[spel] nya_versioner: fråga GitHub om det finns en nyare version när spelet startar.</summary>
    public static bool NewVersions { get; private set; } = true;

    /// <summary>[skarm] helskarm och storlek.</summary>
    public static bool Fullscreen { get; private set; }
    public static int Scale { get; private set; } = 100;

    /// <summary>[flera] namn och adress, som lobbyn fyller i nästa gång.</summary>
    public static string PlayerName { get; private set; } = "";
    public static string HostAddress { get; private set; } = "";

    public static event Action? Changed;

    /// <summary>Fönstret inställningarna gäller. Null när spelet tar skärmbilder: då bestämmer kommandoraden storleken.</summary>
    private static Window? _window;

    public static void Load(Window? window)
    {
        _window = window;
        var file = new ConfigFile();
        if (file.Load(Path) == Error.Ok)
        {
            Chatter = file.GetValue("spel", "prat", Chatter).AsBool();
            NewVersions = file.GetValue("spel", "nya_versioner", NewVersions).AsBool();
            Fullscreen = file.GetValue("skarm", "helskarm", Fullscreen).AsBool();
            Scale = file.GetValue("skarm", "storlek", Scale).AsInt32();
            if (Array.IndexOf(Scales, Scale) < 0) Scale = 100;
            PlayerName = file.GetValue("flera", "namn", "").AsString();
            HostAddress = file.GetValue("flera", "adress", "").AsString();
        }
        ApplyWindow();
    }

    public static void SetSound(int percent)
    {
        if (GameAudio.Instance is not { } audio) return;
        (audio.SoundVolume, audio.SoundOn) = (percent / 100f, percent > 0);
    }

    public static void SetMusic(int percent)
    {
        if (GameAudio.Instance is not { } audio) return;
        (audio.MusicVolume, audio.MusicOn) = (percent / 100f, percent > 0);
    }

    public static void SetChatter(bool on) => Store(() => Chatter = on);
    public static void SetNewVersions(bool on) => Store(() => NewVersions = on);
    public static void SetFullscreen(bool on) => Store(() => Fullscreen = on, window: true);
    public static void SetScale(int percent) => Store(() => Scale = percent, window: true);
    public static void SetPlayerName(string name) => Store(() => PlayerName = name);
    public static void SetHostAddress(string address) => Store(() => HostAddress = address);

    private static void Store(Action change, bool window = false)
    {
        change();
        var file = new ConfigFile();
        file.SetValue("spel", "prat", Chatter);
        file.SetValue("spel", "nya_versioner", NewVersions);
        file.SetValue("skarm", "helskarm", Fullscreen);
        file.SetValue("skarm", "storlek", Scale);
        file.SetValue("flera", "namn", PlayerName);
        file.SetValue("flera", "adress", HostAddress);
        file.Save(Path);
        if (window) ApplyWindow();
        Changed?.Invoke();
    }

    private static void ApplyWindow()
    {
        if (_window is null) return;
        bool full = _window.Mode is Window.ModeEnum.Fullscreen or Window.ModeEnum.ExclusiveFullscreen;
        if (full != Fullscreen) _window.Mode = Fullscreen ? Window.ModeEnum.Fullscreen : Window.ModeEnum.Windowed;
        _window.ContentScaleFactor = Scale / 100f;
    }
}
