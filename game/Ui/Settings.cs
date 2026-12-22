using System;
using Godot;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Spelarens inställningar, i user://installningar.cfg. Allt som läser en inställning lyssnar på Changed.
///
/// Volymerna är 0–100 och läggs på ljudbussarna "Ljud" och "Musik". Finns inte bussarna händer inget, så
/// ljudnoden behöver bara skapa dem och sedan anropa ApplySound.
/// </summary>
public static class Settings
{
    public const string SoundBus = "Ljud", MusicBus = "Musik";
    public const string Path = "user://installningar.cfg";

    /// <summary>Gränssnittets storlekar i procent: liten, vanlig och stor.</summary>
    public static readonly int[] Scales = { 85, 100, 115 };

    /// <summary>[ljud] ljud och musik.</summary>
    public static int Sound { get; private set; } = 80;
    public static int Music { get; private set; } = 60;

    /// <summary>[spel] prat: rådgivarens prat. Varningarna går inte att slå av.</summary>
    public static bool Chatter { get; private set; } = true;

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
            Sound = Math.Clamp(file.GetValue("ljud", "ljud", Sound).AsInt32(), 0, 100);
            Music = Math.Clamp(file.GetValue("ljud", "musik", Music).AsInt32(), 0, 100);
            Chatter = file.GetValue("spel", "prat", Chatter).AsBool();
            Fullscreen = file.GetValue("skarm", "helskarm", Fullscreen).AsBool();
            Scale = file.GetValue("skarm", "storlek", Scale).AsInt32();
            if (Array.IndexOf(Scales, Scale) < 0) Scale = 100;
            PlayerName = file.GetValue("flera", "namn", "").AsString();
            HostAddress = file.GetValue("flera", "adress", "").AsString();
        }
        ApplySound();
        ApplyWindow();
    }

    public static void SetSound(int percent) => Store(() => Sound = Math.Clamp(percent, 0, 100));
    public static void SetMusic(int percent) => Store(() => Music = Math.Clamp(percent, 0, 100));
    public static void SetChatter(bool on) => Store(() => Chatter = on);
    public static void SetFullscreen(bool on) => Store(() => Fullscreen = on, window: true);
    public static void SetScale(int percent) => Store(() => Scale = percent, window: true);
    public static void SetPlayerName(string name) => Store(() => PlayerName = name);
    public static void SetHostAddress(string address) => Store(() => HostAddress = address);

    private static void Store(Action change, bool window = false)
    {
        change();
        var file = new ConfigFile();
        file.SetValue("ljud", "ljud", Sound);
        file.SetValue("ljud", "musik", Music);
        file.SetValue("spel", "prat", Chatter);
        file.SetValue("skarm", "helskarm", Fullscreen);
        file.SetValue("skarm", "storlek", Scale);
        file.SetValue("flera", "namn", PlayerName);
        file.SetValue("flera", "adress", HostAddress);
        file.Save(Path);
        ApplySound();
        if (window) ApplyWindow();
        Changed?.Invoke();
    }

    /// <summary>Lägger volymerna på bussarna. Anropas av ljudnoden när den har skapat dem.</summary>
    public static void ApplySound()
    {
        Set(SoundBus, Sound);
        Set(MusicBus, Music);

        static void Set(string name, int percent)
        {
            int bus = AudioServer.GetBusIndex(name);
            if (bus < 0) return;
            AudioServer.SetBusMute(bus, percent == 0);
            AudioServer.SetBusVolumeDb(bus, Mathf.LinearToDb(Mathf.Max(0.01f, percent / 100f)));
        }
    }

    private static void ApplyWindow()
    {
        if (_window is null) return;
        bool full = _window.Mode is Window.ModeEnum.Fullscreen or Window.ModeEnum.ExclusiveFullscreen;
        if (full != Fullscreen) _window.Mode = Fullscreen ? Window.ModeEnum.Fullscreen : Window.ModeEnum.Windowed;
        _window.ContentScaleFactor = Scale / 100f;
    }
}
