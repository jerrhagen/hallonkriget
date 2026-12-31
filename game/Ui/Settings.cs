using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Game.Audio;
using Hallonkriget.Game.View;

namespace Hallonkriget.Game.Ui;

/// <summary>När journalfilmen spelas av sig själv: en enda gång, varje gång spelet startas eller inte alls.</summary>
public enum FilmAtStart { Once, Always, Never }

/// <summary>
/// Spelarens inställningar, i user://installningar.cfg. Allt som läser en inställning lyssnar på Changed.
///
/// Volymerna, 0–100, är ljudnodens egna (GameAudio), som sparar dem i user://ljud.cfg.
/// </summary>
public static class Settings
{
    public const string Path = "user://installningar.cfg";

    /// <summary>Gränssnittets storlekar i procent: liten, vanlig och stor. På en telefon är den vanliga 400 enheter hög, och en enhet ungefär en sjättedels millimeter.</summary>
    public static readonly int[] Scales = Phone.IsOn ? new[] { 160, 180, 200 } : new[] { 85, 100, 115 };

    public static int Sound => Mathf.RoundToInt((GameAudio.Instance?.SoundVolume ?? 0) * 100);
    public static int Music => Mathf.RoundToInt((GameAudio.Instance?.MusicVolume ?? 0) * 100);

    /// <summary>Folkets röster när man klickar på dem. Också de är ljudnodens.</summary>
    public static int Voices => Mathf.RoundToInt((GameAudio.Instance?.VoiceVolume ?? 0) * 100);

    /// <summary>[spel] prat: rådgivarens prat. Varningarna går inte att slå av.</summary>
    public static bool Chatter { get; private set; } = true;

    /// <summary>[spel] nya_versioner: fråga GitHub om det finns en nyare version när spelet startar.</summary>
    public static bool NewVersions { get; private set; } = true;

    /// <summary>[spel] filmen och filmen_sedd: journalfilmen när spelet startar (JournalFilm.cs), och om den har visats. Finns inte på en platta.</summary>
    public static FilmAtStart Film { get; private set; } = FilmAtStart.Once;
    public static bool FilmSeen { get; private set; }

    /// <summary>[karta] fart i procent och rulla: hur fort kartan flyttas, och om musen mot fönstrets kant flyttar den.</summary>
    public static readonly int[] MapSpeeds = { 60, 100, 160 };
    public static int MapSpeed { get; private set; } = 100;
    public static bool EdgeScroll { get; private set; } = true;

    /// <summary>[skarm] stor_text: det som berättas och förklaras skrivs större. Panelernas tal följer storleken.</summary>
    public static bool LargeText { get; private set; }

    /// <summary>[skarm] dygn: ljuset och vädret följer spelets klocka. Annars är det samma klara dag hela tiden.</summary>
    public static bool DayAndNight { get; private set; } = true;

    /// <summary>
    /// [skarm] levande_trad: när det blåser rör sig löven och grenarna var för sig. Annars gungar trädet bara i ett stycke. Det kostar
    /// grafikkortet lite för varje träd, men är på från början överallt. På en surfplatta heter valet [platta] traden, och bara den som
    /// har valt Enkelt har det i filen: förut var det av där, och då skrevs nej i levande_trad utan att någon hade valt det.
    /// </summary>
    public static bool LivelyTrees { get; private set; } = true;
    private static bool HasOwnTrees => Tablet.IsOn && !Phone.IsOn;

    /// <summary>
    /// [skarm] kartans_upplosning: så stor del av skärmens punkter, i procent åt vart håll, som kartan ritas i (WorldSurface). Gränssnittet
    /// är alltid skarpt. Bara den som har valt något annat än förvalet (Tablet.WorldPoints) har det i filen, så att ett nytt förval når alla
    /// andra. --upplosning=halv går före.
    /// </summary>
    public static readonly int[] WorldShares = { 100, 75, 67, 50 };
    public static int WorldPoints { get; private set; } = AskedPoints ?? Tablet.WorldPoints;

    private static int? AskedPoints => Arguments.Parse().GetValueOrDefault("upplosning") switch
    {
        "full" => 100, "tre-fjardedelar" => 75, "tva-tredjedelar" => 67, "halv" => 50, _ => (int?)null,
    };

    /// <summary>[skarm] helskarm och storlek.</summary>
    public static bool Fullscreen { get; private set; } = Tablet.IsOn;
    public static int Scale { get; private set; } = Phone.IsOn ? 180 : Tablet.IsOn ? 115 : 100;

    /// <summary>
    /// [platta] kartans_bilder och matare finns bara på en surfplatta: figurerna och marken i halva upplösningen (LightPictures)
    /// och raden som säger hur fort det går (FrameMeter). Båda är av från början. Bara den som har valt Lätta har det i filen, så att
    /// ett nytt förval når alla andra.
    /// </summary>
    public static bool LightPictures { get; private set; }
    public static bool Meter { get; private set; }

    /// <summary>[flera] namn och adress, som lobbyn fyller i nästa gång.</summary>
    public static string PlayerName { get; private set; } = "";
    public static string HostAddress { get; private set; } = "";

    /// <summary>Som de står i filen, i samma ordning som FilmAtStart.</summary>
    private static readonly string[] FilmNames = { "en_gang", "alltid", "aldrig" };

    public static event Action? Changed;

    /// <summary>Fönstret inställningarna gäller. Null när spelet tar skärmbilder: då bestämmer kommandoraden storleken.</summary>
    private static Window? _window;

    /// <summary>Plattans val av bilder, läst för sig: det måste vara känt innan den första bilden läses, och då finns inget fönster än.</summary>
    public static bool ReadLightPictures()
    {
        var file = new ConfigFile();
        return Tablet.IsOn && file.Load(Path) == Error.Ok && ChoseLight(file);
    }

    /// <summary>Det gamla namnet, latta_bilder, läses inte: där stod ja på varje platta utan att någon hade valt det.</summary>
    private static bool ChoseLight(ConfigFile file) => file.GetValue("platta", "kartans_bilder", "").AsString() == "latta";

    public static void Load(Window? window)
    {
        _window = window;
        var file = new ConfigFile();
        if (file.Load(Path) == Error.Ok)
        {
            Chatter = file.GetValue("spel", "prat", Chatter).AsBool();
            NewVersions = file.GetValue("spel", "nya_versioner", NewVersions).AsBool();
            Film = Array.IndexOf(FilmNames, file.GetValue("spel", "filmen", "").AsString()) is var film and >= 0 ? (FilmAtStart)film : FilmAtStart.Once;
            FilmSeen = file.GetValue("spel", "filmen_sedd", FilmSeen).AsBool();
            Fullscreen = file.GetValue("skarm", "helskarm", Fullscreen).AsBool();
            Scale = file.GetValue("skarm", "storlek", Scale).AsInt32();
            if (Array.IndexOf(Scales, Scale) < 0) Scale = Phone.IsOn ? 180 : 100;
            // En skärmbild från kommandoraden har alla punkter, vad spelaren än har valt, om den inte ber om annat.
            if (AskedPoints is null && window is not null) WorldPoints = file.GetValue("skarm", "kartans_upplosning", WorldPoints).AsInt32();
            if (Array.IndexOf(WorldShares, WorldPoints) < 0) WorldPoints = Tablet.WorldPoints;
            LargeText = file.GetValue("skarm", "stor_text", LargeText).AsBool();
            DayAndNight = file.GetValue("skarm", "dygn", DayAndNight).AsBool();
            LivelyTrees = HasOwnTrees ? file.GetValue("platta", "traden", "").AsString() != "enkelt" : file.GetValue("skarm", "levande_trad", LivelyTrees).AsBool();
            MapSpeed = file.GetValue("karta", "fart", MapSpeed).AsInt32();
            if (Array.IndexOf(MapSpeeds, MapSpeed) < 0) MapSpeed = 100;
            EdgeScroll = file.GetValue("karta", "rulla", EdgeScroll).AsBool();
            PlayerName = file.GetValue("flera", "namn", "").AsString();
            HostAddress = file.GetValue("flera", "adress", "").AsString();
            if (Tablet.IsOn)
            {
                LightPictures = ChoseLight(file);
                Meter = file.GetValue("platta", "matare", Meter).AsBool();
                // En platta har inget fönster att gå ur.
                Fullscreen = true;
                // Ett eget namn: innan apk:n låg bland utgåvorna skrevs nej i nya_versioner på varje platta, utan att någon hade valt det.
                NewVersions = file.GetValue("platta", "nya_versioner", true).AsBool();
            }
        }
        Daylight.Still = !DayAndNight;
        Wind.LivelyTrees = LivelyTrees;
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

    public static void SetVoices(int percent)
    {
        if (GameAudio.Instance is { } audio) audio.VoiceVolume = percent / 100f;
    }

    public static void SetChatter(bool on) => Store(() => Chatter = on);
    public static void SetNewVersions(bool on) => Store(() => NewVersions = on);
    public static void SetFilm(FilmAtStart when) => Store(() => Film = when);
    public static void SetFilmSeen() => Store(() => FilmSeen = true);
    public static void SetFullscreen(bool on) => Store(() => Fullscreen = on, window: true);
    public static void SetScale(int percent) => Store(() => Scale = percent, window: true);
    public static void SetWorldPoints(int percent) => Store(() => WorldPoints = percent);
    public static void SetLargeText(bool on) => Store(() => LargeText = on);
    public static void SetDayAndNight(bool on)
    {
        Daylight.Still = !on;
        Store(() => DayAndNight = on);
    }

    public static void SetLivelyTrees(bool on)
    {
        Wind.LivelyTrees = on;
        Store(() => LivelyTrees = on);
    }

    public static void SetMapSpeed(int percent) => Store(() => MapSpeed = percent);
    public static void SetEdgeScroll(bool on) => Store(() => EdgeScroll = on);
    public static void SetPlayerName(string name) => Store(() => PlayerName = name);
    public static void SetHostAddress(string address) => Store(() => HostAddress = address);

    public static void SetLightPictures(bool on) => Store(() => LightPictures = on);
    public static void SetMeter(bool on) => Store(() => Meter = on);

    private static void Store(Action change, bool window = false)
    {
        change();
        var file = new ConfigFile();
        file.SetValue("spel", "prat", Chatter);
        file.SetValue("spel", "nya_versioner", NewVersions);
        if (!Tablet.IsOn)
        {
            file.SetValue("spel", "filmen", FilmNames[(int)Film]);
            file.SetValue("spel", "filmen_sedd", FilmSeen);
        }
        file.SetValue("skarm", "helskarm", Fullscreen);
        file.SetValue("skarm", "storlek", Scale);
        if (WorldPoints != Tablet.WorldPoints) file.SetValue("skarm", "kartans_upplosning", WorldPoints);
        file.SetValue("skarm", "stor_text", LargeText);
        file.SetValue("skarm", "dygn", DayAndNight);
        if (!HasOwnTrees) file.SetValue("skarm", "levande_trad", LivelyTrees);
        else if (!LivelyTrees) file.SetValue("platta", "traden", "enkelt");
        file.SetValue("karta", "fart", MapSpeed);
        file.SetValue("karta", "rulla", EdgeScroll);
        file.SetValue("flera", "namn", PlayerName);
        file.SetValue("flera", "adress", HostAddress);
        if (Tablet.IsOn)
        {
            if (LightPictures) file.SetValue("platta", "kartans_bilder", "latta");
            file.SetValue("platta", "matare", Meter);
            file.SetValue("platta", "nya_versioner", NewVersions);
        }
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
