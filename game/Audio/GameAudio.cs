using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Hallonkriget.Game.Net;

namespace Hallonkriget.Game.Audio;

/// <summary>
/// Allt ljud i spelet: gårdens ljud, bakgrunden och musiken. Ligger som autoload (GameAudio i
/// project.godot) och hittar själv matchen (Gard.Open). Ingen annan behöver anropa den.
///
/// Volymen ställs med SoundVolume, SoundOn, MusicVolume, MusicOn och VoiceVolume och sparas i user://ljud.cfg.
/// Ett eget ljud från gränssnittet: GameAudio.Instance?.Play("klick"). Knappar klickar av sig själva.
///
/// Från kommandoraden, efter "--": --ljudprov=fil.wav spelar in det som hörs i --ljudsekunder=60,
/// skriver vad som spelades och avslutar. --ljudlista skriver varje ljud när det kommer, --utan-roster stänger av folkets
/// röster för den gången, och --musikprov=14 spelar bara så många sekunder av varje låt, utan pauserna. Spelet är tyst när det tar skärmbilder.
/// --stammar sparar också musiken, rösterna och resten var för sig bredvid ljudprovet (fil_musik.wav), så att de går att mäta mot varandra,
/// och --ljudfro=7 ger samma slump varje gång: då skiljer sig två inspelningar bara i det som har ändrats.
/// </summary>
public partial class GameAudio : Node
{
    private const string SettingsPath = "user://ljud.cfg";
    private const string SoundBus = "Ljud", BackgroundBus = "Bakgrund", MusicBus = "Musik";

    /// <summary>Så många ljud från kartan får höras samtidigt, och så många av dem får vara arbete och djur.</summary>
    private const int MaxVoices = 9, MaxQuiet = 4;

    /// <summary>Filerna är inspelade med god marginal upp till taket; med fullt reglage höjs de så här mycket.</summary>
    private const float Boost = 5;

    /// <summary>
    /// Musiken höjs mindre: den är bakgrund, och ett vanligt svar från någon man klickar på ska ligga i jämnhöjd med den eller strax
    /// över. Den rör sig aldrig för något annat ljuds skull.
    /// </summary>
    private const float MusicBoost = 1;

    /// <summary>Ett reglage så här långt ner är av.</summary>
    private const float Mute = 0.001f;

    /// <summary>Svagare än så här spelas inte alls.</summary>
    private const float Inaudible = -26;

    /// <summary>Ett eget bygge eller någon egen som ger upp hörs svagt även utanför bilden.</summary>
    private const float OwnFloor = -14;

    /// <summary>Kortaste och längsta tid mellan två ljud av samma slag, i sekunder, hur många som än arbetar.</summary>
    private static readonly Dictionary<string, (double Min, double Max)> Rhythm = new()
    {
        ["yxa"] = (1.4, 3.0), ["sag"] = (2.8, 5.6), ["hammare"] = (1.7, 3.4), ["sten"] = (3.0, 5.5), ["lie"] = (1.5, 2.6),
        ["plask"] = (4, 8), ["kvarn"] = (4, 7), ["stad"] = (1.6, 3.4), ["stickor"] = (5, 10), ["kaffepanna"] = (12, 22),
        ["hona"] = (7, 16), ["gas"] = (14, 30), ["gris"] = (10, 22), ["ko"] = (22, 50), ["far"] = (16, 36), ["hund"] = (35, 80),
        ["vas"] = (1.4, 3.0), ["steg"] = (2.6, 5.5),
        ["frusta"] = (14, 34), ["cykelklocka"] = (9, 22),
    };

    /// <summary>Kortaste tid mellan två likadana ljud av något som händer: tjugo slag i samma tick blir ett.</summary>
    private const double EventGap = 0.14;

    /// <summary>Det som händer så ofta att det blir tjatigt får längre mellanrum: folk går ut och in hela dagarna.</summary>
    private static readonly Dictionary<string, double> LongerGap = new()
    {
        ["dorr"] = 5, ["suck"] = 2.2, ["hona"] = 0.7, ["gas"] = 0.9, ["hund"] = 3, ["jama"] = 2, ["kattilska"] = 3, ["kraka"] = 12, ["groda"] = 4, ["prassel"] = 1.3,
        ["sten"] = 0.35, ["brak"] = 1.2, ["trad_faller"] = 14, ["skaft"] = 0.4, ["trasko"] = 0.4, ["port"] = 1,
        // Stridens egna rörelser. Mössan slås två gånger mot låret, så den får komma tätare än annat.
        ["spott"] = 4, ["mossa_damm"] = 0.06, ["mossa_svep"] = 0.4, ["rafsa_faller"] = 1, ["riv"] = 2, ["tjuga_ur"] = 1, ["baktandning"] = 3, ["ventil"] = 3,
        // En smällare för varje som går av i bild
        ["smallare"] = 0.04, ["tugga"] = 0.4, ["vimpel"] = 1,
    };

    /// <summary>Göken ropar någon gång då och då på morgonen och framåt kvällen, och aldrig i strid. Ugglan har samma mellanrum.</summary>
    private const double ShortestCuckoo = 80, LongestCuckoo = 240;

    /// <summary>
    /// De som ska nämnas enligt sina licenser (CC BY 3.0 och 4.0). Alla inspelningar, även de som är fria att använda
    /// utan att nämna någon, står i art/ljud/KALLOR.md, och art/ljud/check.py ser till att ingen fattas här.
    /// </summary>
    public const string Credits =
        "Fåglarna, gräshopporna, humlan, stenen, kråkorna, hästen, träskorna, klockan, ångan, virket och hurraropen är inspelade av Benboncan, CGEffex, cmusounddesign, dobroide, ERH, "
        + "inchadney, Jagadamba, Jonn Leffmann, jorickhoofd, klankbeeld, martats, Mattix145, reinsamba, Sirderf, soundbytez, speedygonzo "
        + "och Σ64 (CC BY 3.0, klippta och blandade). Rösterna är ur MoTT av Giulio Salada, Davide Fantini, Federico Avanzini och Giorgio Presti "
        + "och ur The Montreal Affective Voices av Pascal Belin, Sarah Fillion-Bilodeau och Frédéric Gosselin (CC BY 4.0, klippta och omstämda). Alla källor: art/ljud/KALLOR.md på github.com/jerrhagen/hallonkriget.";

    /// <summary>Det som faller vid en rivning hör till arbetet och får inte ta platserna från den som river.</summary>
    private const double WorkGap = 0.9;

    /// <summary>
    /// Kortaste tid mellan två likadana ljud utan plats. Rådgivarens varning klämtar högst så här ofta: i en svält eller en strid kommer
    /// de tätt. Snårets klocka byter hand fram och tillbaka när två arméer möts där.
    /// </summary>
    private static readonly Dictionary<string, double> PlainGap = new() { ["varning"] = 20, ["vallingklocka"] = 30, ["snarklocka"] = 20, ["snarklocka_granne"] = 20 };

    /// <summary>Vällingklockan säger redan att något är på tok: då väntar koskällan så här länge.</summary>
    private const double WarnedAlready = 6;

    private sealed class Voice
    {
        public required AudioStreamPlayer2D Player;
        public SoundKind Kind;
    }

    public static GameAudio? Instance { get; private set; }

    /// <summary>Matchen i en provscen (Vyprov, Stridsprov, Viltprov), så att den hörs där också. I spelet är det gården som är öppen.</summary>
    public static IMatch? Staged { get; set; }

    private readonly Random _random = SeedOf(OS.GetCmdlineUserArgs()) is { } seed ? new(seed) : new();
    private readonly List<Voice> _voices = new();
    private readonly List<AudioStreamPlayer> _plain = new();
    private readonly Dictionary<string, double> _next = new();
    private readonly Dictionary<string, double> _lastEvent = new();
    private readonly List<SoundSource> _sources = new();
    private readonly HashSet<string> _audible = new();
    private readonly SortedDictionary<string, List<double>> _played = new(StringComparer.Ordinal);
    private SoundBank _bank = null!;
    private MusicPlayer _music = null!;
    private MatchListener? _listener;
    private double _clock, _untilWork, _untilSave, _untilCuckoo = ShortestCuckoo;
    private bool _dirty;

    private float _soundVolume = 0.8f, _musicVolume = 0.6f;
    private bool _soundOn = true, _musicOn = true;

    private string? _recordPath;
    private double _recordLeft;
    private ulong _recordFrom;

    /// <summary>--ljudlista skriver varje ljud med bildrutan, platsen i bild och matchens tick, för att jämföra en film med det som hörs.</summary>
    private bool _lists;

    /// <summary>Så många sekunder skrivs ut per ljud i slutet av ett ljudprov.</summary>
    private const int TimesShown = 12;
    private AudioEffectRecord? _recorder;

    /// <summary>--stammar: en inspelning per buss, tagen före bussens reglage. Bussens nivå skrivs ut bredvid.</summary>
    private readonly List<(string Bus, string File, AudioEffectRecord Take)> _stems = new();

    // ---- Inställningarna ----

    /// <summary>Volymen för ljud och bakgrund, 0–1.</summary>
    public float SoundVolume
    {
        get => _soundVolume;
        set => Change(ref _soundVolume, Mathf.Clamp(value, 0, 1));
    }

    /// <summary>Ljud och bakgrund på eller av. Volymen ligger kvar.</summary>
    public bool SoundOn
    {
        get => _soundOn;
        set => Change(ref _soundOn, value);
    }

    /// <summary>Musikens volym, 0–1.</summary>
    public float MusicVolume
    {
        get => _musicVolume;
        set => Change(ref _musicVolume, Mathf.Clamp(value, 0, 1));
    }

    public bool MusicOn
    {
        get => _musicOn;
        set => Change(ref _musicOn, value);
    }

    public MusicMode MusicMode => _music.Mode;

    private void Change<T>(ref T field, T value)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        ApplyVolumes();
        // Ett reglage ändras många gånger i sekunden: spara när det har stått still.
        _dirty = true;
        _untilSave = 0.5;
    }

    private void ApplyVolumes()
    {
        SetBus(SoundBus, _soundVolume, _soundOn && !_filming, Boost);
        SetBus(MusicBus, _musicVolume, _musicOn && !_filming, MusicBoost);
        if (_filming) SetBus(FilmBus, FilmVolume, true, FilmCut);
        SetBus(VoiceBus, _voiceVolume, true, VoiceBoost);
    }

    private static void SetBus(string bus, float volume, bool on, float boost)
    {
        int i = AudioServer.GetBusIndex(bus);
        AudioServer.SetBusMute(i, !on || volume <= Mute);
        // Kvadraten gör att halva reglaget låter ungefär hälften så starkt.
        AudioServer.SetBusVolumeDb(i, boost + Mathf.LinearToDb(Mathf.Max(volume * volume, 0.0001f)));
    }

    private void LoadSettings()
    {
        var file = new ConfigFile();
        if (file.Load(SettingsPath) != Error.Ok) return;
        _soundVolume = Mathf.Clamp((float)file.GetValue("ljud", "volym", _soundVolume).AsDouble(), 0, 1);
        _soundOn = file.GetValue("ljud", "pa", _soundOn).AsBool();
        // Rösterna var först bara på eller av.
        float voices = file.GetValue("roster", "pa", true).AsBool() ? _voiceVolume : 0;
        _voiceVolume = Mathf.Clamp((float)file.GetValue("roster", "volym", voices).AsDouble(), 0, 1);
        _musicVolume = Mathf.Clamp((float)file.GetValue("musik", "volym", _musicVolume).AsDouble(), 0, 1);
        _musicOn = file.GetValue("musik", "pa", _musicOn).AsBool();
    }

    private void SaveSettings()
    {
        _dirty = false;
        var file = new ConfigFile();
        file.SetValue("ljud", "volym", _soundVolume);
        file.SetValue("ljud", "pa", _soundOn);
        file.SetValue("roster", "volym", _voiceVolume);
        file.SetValue("musik", "volym", _musicVolume);
        file.SetValue("musik", "pa", _musicOn);
        if (file.Save(SettingsPath) != Error.Ok) GD.PrintErr($"Kunde inte spara {SettingsPath}");
    }

    // ---- Uppstart ----

    public override void _EnterTree()
    {
        Instance = this;
        ProcessMode = ProcessModeEnum.Always;
        SetUpBuses();
        GetTree().NodeAdded += OnNodeAdded;
    }

    public override void _ExitTree()
    {
        GetTree().NodeAdded -= OnNodeAdded;
        _listener?.Detach();
        _listener = null;
        foreach (var child in FindChildren("*", owned: false))
        {
            if (child is AudioStreamPlayer plain) (plain.Playing, plain.Stream) = (false, null);
            if (child is AudioStreamPlayer2D placed) (placed.Playing, placed.Stream) = (false, null);
        }
        LetTheMixerFinish();
        if (_dirty) SaveSettings();
        if (Instance == this) Instance = null;
    }

    // I millisekunder. Står ljudet still, som när en telefon har lagt spelet åt sidan, kommer det aldrig något varv att vänta på.
    private const int LongestGoodbye = 400;

    /// <summary>
    /// En spelare som stannar släpper inte sitt ljud själv. Det gör motorns tråd som blandar ljudet, nästa gång den går ett varv, och
    /// stängs motorn innan dess blir ljudet kvar ("resources still in use at exit"). Därför väntar spelet in ett helt varv när det
    /// stängs: några hundradelar med ljudkort, och högst två tiondelar utan fönster, där varven är långa.
    /// </summary>
    private static void LetTheMixerFinish()
    {
        ulong until = Time.GetTicksMsec() + LongestGoodbye;
        double before = AudioServer.GetTimeSinceLastMix();
        // Det första varvet kan ha börjat innan spelarna stannade. När det andra börjar är ett helt varv klart.
        for (int rounds = 0; rounds < 2 && Time.GetTicksMsec() < until;)
        {
            OS.DelayMsec(1);
            double since = AudioServer.GetTimeSinceLastMix();
            if (since < before) rounds++;
            before = since;
        }
    }

    /// <summary>
    /// Alla bussar läggs till här och aldrig mitt i spelet: motorn lägger in en ny buss utan att vänta på tråden som blandar ljudet, så det
    /// görs medan den står still (docs/granskning/stabilitet.md). Därefter ändras bara volymer. En buss som ingen spelar på kostar inget.
    /// </summary>
    private static void SetUpBuses()
    {
        AudioServer.Lock();
        try
        {
            AddBus(SoundBus, "Master");
            AddBus(BackgroundBus, SoundBus);
            AddBus(VoiceBus, SoundBus);
            AddBus(MusicBus, "Master");
            AddBus(FilmBus, "Master");
            AddRadioBus();
            // Skyddet om mycket händer samtidigt.
            AudioServer.AddBusEffect(0, new AudioEffectHardLimiter { CeilingDb = -1 });
        }
        finally
        {
            AudioServer.Unlock();
        }
    }

    /// <summary>
    /// Väntar tills tråden som blandar ljudet är klar med det varv den är i. Varje ny volym, och varje panorering, byter ut en lista som
    /// den tråden läser utan lås, och motorn kastar den gamla två bildrutor senare (Godot 4.4.1). På en dator som är så upptagen att
    /// tråden står still så länge läste den i minne som inte längre var listans, och spelet dog. En väntan i varje bildruta ligger alltid
    /// mellan bytet och kastandet. Den är nästan jämt ingen alls, och annars resten av ett varv. Men står datorns ljudsystem still, eller
    /// byts ljudkortet på Windows, står spelet still lika länge (docs/overlamning.md, Känt). Frågan själv betyder inget: motorn tar
    /// trådens lås för att svara, och håller det kortare än Lock och Unlock gör. Provet står i docs/granskning/stabilitet.md.
    /// </summary>
    private static void LetTheMixerPass() => _ = AudioServer.GetTimeSinceLastMix();

    private static void AddBus(string name, string send)
    {
        if (AudioServer.GetBusIndex(name) >= 0) return;
        AudioServer.AddBus();
        int i = AudioServer.BusCount - 1;
        AudioServer.SetBusName(i, name);
        AudioServer.SetBusSend(i, send);
    }

    public override void _Ready()
    {
        if (Foreground.IsNeeded) AddChild(new Foreground());
        _bank = new SoundBank(_random);
        LoadSettings();
        ApplyVolumes();

        for (int i = 0; i < MaxVoices; i++)
        {
            var player = new AudioStreamPlayer2D { Bus = SoundBus, Attenuation = 0.0001f, MaxDistance = 100000, AreaMask = 0 };
            AddChild(player);
            _voices.Add(new Voice { Player = player });
        }
        for (int i = 0; i < 3; i++)
        {
            var player = new AudioStreamPlayer { Bus = SoundBus };
            AddChild(player);
            _plain.Add(player);
        }
        AddVoices();
        AddEngines();

        AddBackground();

        _music = new MusicPlayer { Name = "Musik" };
        AddChild(_music);
        _music.Setup(_bank, _random, MusicBus);
        _music.Started += name => Count($"musik/{name}");
        foreach (string arg in OS.GetCmdlineUserArgs())
            if (arg.StartsWith("--musikprov=")) _music.Excerpt = double.Parse(arg["--musikprov=".Length..], CultureInfo.InvariantCulture);

        foreach (var name in _bank.Missing) GD.PushWarning($"Ljudet {name} saknas i res://Audio/");
        ReadArguments();
    }

    private static int? SeedOf(string[] args)
    {
        foreach (var arg in args)
            if (arg.StartsWith("--ljudfro=")) return int.Parse(arg["--ljudfro=".Length..], CultureInfo.InvariantCulture);
        return null;
    }

    private void ReadArguments()
    {
        double seconds = 60;
        bool still = false;
        foreach (var arg in OS.GetCmdlineUserArgs())
        {
            if (arg.StartsWith("--ljudprov=")) _recordPath = arg["--ljudprov=".Length..];
            if (arg.StartsWith("--ljudsekunder=")) seconds = double.Parse(arg["--ljudsekunder=".Length..], CultureInfo.InvariantCulture);
            if (arg.StartsWith("--skarmbild")) still = true;
            if (arg == "--ljudlista") _lists = true;
            if (arg == "--utan-musik") AudioServer.SetBusMute(AudioServer.GetBusIndex(MusicBus), true);
            if (arg == "--utan-roster") SetBus(VoiceBus, _voiceVolume = 0, true, VoiceBoost);
        }
        if (_recordPath is null)
        {
            if (still) AudioServer.SetBusMute(0, true);
            return;
        }
        _recordLeft = seconds;
        _recorder = new AudioEffectRecord();
        AudioServer.AddBusEffect(0, _recorder);
        if (Array.IndexOf(OS.GetCmdlineUserArgs(), "--stammar") >= 0)
            foreach (var (bus, file) in new[] { (MusicBus, "musik"), (VoiceBus, "roster"), (SoundBus, "ljud") })
            {
                var take = new AudioEffectRecord();
                AudioServer.AddBusEffect(AudioServer.GetBusIndex(bus), take);
                take.SetRecordingActive(true);
                _stems.Add((bus, file, take));
            }
        _recorder.SetRecordingActive(true);
        _recordFrom = Time.GetTicksMsec();
        GD.Print($"Ljudprov: {_bank.FileCount} filer laddade, {_bank.Missing.Count} saknas");
    }

    /// <summary>Varje knapp som dyker upp i spelet klickar när den trycks.</summary>
    private void OnNodeAdded(Node node)
    {
        if (node is not BaseButton button) return;
        var click = new Callable(this, MethodName.Click);
        if (!button.IsConnected(BaseButton.SignalName.Pressed, click)) button.Connect(BaseButton.SignalName.Pressed, click);
    }

    private void Click() => Play("klick");

    // ---- Varje bildruta ----

    public override void _Process(double delta)
    {
        LetTheMixerPass();
        _clock += delta;
        _crowd *= Math.Exp(-delta / CrowdFades);
        if (_dirty && (_untilSave -= delta) <= 0) SaveSettings();

        var match = Gard.Open?.Match ?? Staged;
        if (match != _listener?.Match) Follow(match);
        if (_listener is not null)
        {
            _music.SetMode(_listener.Mode);
            // Medan ett hopp i en repris räknas fram på en annan tråd står gården still, och då är den tyst.
            bool running = _listener.Match.Speed > 0 && !Spel.Loading;
            UpdateEngines(running, delta);
            UpdateDance(running, (float)delta);
            UpdateTimeOfDay(running, delta);
            if (running) ForgetRuns();
            if (running && (_untilWork -= delta) <= 0)
            {
                _untilWork = 0.12;
                PlaySomethingNearby();
            }
        }
        if (_recorder is not null && (_recordLeft -= delta) <= 0) FinishRecording();
    }

    private void Follow(IMatch? match)
    {
        _listener?.Detach();
        _listener = null;
        _next.Clear();
        _runs.Clear();
        _music.Reset();
        StopDance();
        // Motorerna hör till gården man lämnade. Utan en match är det ingen som sänker dem.
        StopEngines();
        StopThunder();
        if (_musicIn is { } seconds) _music.StartsIn(seconds);
        _musicIn = null;
        if (match is null)
        {
            ClearSky();
            return;
        }
        _listener = new MatchListener(match);
        _listener.Happened += (source, own) => OnHappened(source, own);
        _listener.Announced += name => Play(name);
        _listener.RanOut += Mutter;
    }

    /// <summary>Det som händer där ingen av de egna ser hörs inte (View/Eyesight). Det gömda har sin egen väg (PlayFrom).</summary>
    private static bool IsInSight(Vector2 at) => World?.Eyes is not { IsOn: true } eyes || eyes.Sees(at);

    private void OnHappened(SoundSource source, bool own, float quieter = 0, float from = 0)
    {
        if (!own && !IsInSight(source.Position)) return;
        double gap = Math.Max(LongerGap.GetValueOrDefault(source.Name, EventGap), source.Kind == SoundKind.Work ? WorkGap : 0);
        if (_lastEvent.TryGetValue(source.Name, out double last) && _clock - last < gap) return;
        if (!MayStrike(source.Name, out float crowded)) return;
        float gain = GainAt(source.Position) - quieter;
        if (own && source.Kind == SoundKind.Event) gain = Mathf.Max(gain, OwnFloor);
        if (gain <= Inaudible) return;
        if (!PlayAt(source, gain - crowded, from: from)) return;
        _lastEvent[source.Name] = _clock;
        CountBlow(source.Name);
    }

    /// <summary>
    /// Ett ljud från gården, om det är dags. Varje slag av ljud har sin egen takt, så tio yxor låter
    /// som två, och vem av dem som hörs är slumpat bland dem som är i bild.
    /// </summary>
    private void PlaySomethingNearby()
    {
        _sources.Clear();
        _listener!.CollectSources(_sources);
        SoundSource? pick = null;
        float pickGain = 0;
        double total = 0;
        _audible.Clear();
        foreach (var source in _sources)
        {
            float gain = GainAt(source.Position);
            if (gain <= Inaudible || !IsInSight(source.Position)) continue;
            _audible.Add(source.Name);
            if (_next.TryGetValue(source.Name, out double next) && next > _clock || source.Person >= 0 && !MayRun(source)) continue;
            double weight = Mathf.DbToLinear(gain);
            total += weight;
            if (_random.NextDouble() * total < weight) (pick, pickGain) = (source, gain);
        }
        if (pick is not { } chosen) return;

        // Det som följer någons rörelse hörs när slaget tar, inte nu.
        if (chosen.Person >= 0)
        {
            StartRun(chosen);
            return;
        }
        var (min, max) = Rhythm[chosen.Name];
        // Första gången något syns i bild: vänta en slumpad stund, så att inte allt låter på en gång.
        bool first = !_next.ContainsKey(chosen.Name);
        if (!first && !PlayAt(chosen, pickGain)) return;
        _next[chosen.Name] = _clock + (first ? _random.NextDouble() * min : (min + _random.NextDouble() * (max - min)) * Calm);
    }

    // ---- Att spela ----

    /// <summary>Ett ljud utan plats på kartan: gränssnittet, klockan, varningen.</summary>
    public void Play(string name)
    {
        if (_lastEvent.TryGetValue(name, out double last) && _clock - last < PlainGap.GetValueOrDefault(name, EventGap)) return;
        if (name == "varning" && _lastEvent.TryGetValue("vallingklocka", out double rung) && _clock - rung < WarnedAlready) return;
        if (_bank.Pick(name) is not { } stream) return;
        // Ett ledigt, annars det som har hållit på längst.
        var player = _plain[0];
        foreach (var p in _plain)
        {
            if (!p.Playing)
            {
                player = p;
                break;
            }
            if (p.GetPlaybackPosition() > player.GetPlaybackPosition()) player = p;
        }
        player.Stream = stream;
        player.Play();
        _lastEvent[name] = _clock;
        Count(name);
    }

    private static readonly HashSet<string> Signals = new() { "visselpipa", "skolklocka", "mangel_vev" };

    private bool PlayAt(SoundSource source, float gain, float pitch = 1, float from = 0)
    {
        bool quiet = source.Kind is SoundKind.Work or SoundKind.Animal;
        Voice? free = null, replace = null;
        int busy = 0;
        foreach (var v in _voices)
        {
            if (!v.Player.Playing) free ??= v;
            else if (v.Kind is SoundKind.Work or SoundKind.Animal)
            {
                busy++;
                replace ??= v;
            }
        }
        if (quiet && busy >= MaxQuiet) return false;
        // Det spelaren själv satte igång nyss hörs alltid: är allt upptaget av slag får den platsen från det som har låtit längst.
        if (free is null && Signals.Contains(source.Name)) replace = _voices.MaxBy(v => v.Player.GetPlaybackPosition());
        // Fullt: striden får ta en plats från arbetet, men inte tvärtom.
        if ((free ?? (quiet ? null : replace)) is not { } voice) return false;
        if (_bank.Pick(source.Name) is not { } stream) return false;
        voice.Kind = source.Kind;
        voice.Player.Stream = stream;
        voice.Player.VolumeDb = gain + (float)(_random.NextDouble() * 3 - 2);
        voice.Player.PitchScale = pitch * (1 + (float)(_random.NextDouble() - 0.5) * 0.12f);
        voice.Player.GlobalPosition = PanPosition(source.Position);
        voice.Player.Play(from);
        Count(source.Name, source.Position);
        return true;
    }

    /// <summary>
    /// Hur starkt något på kartan hörs, i dB. Fullt mitt i bilden, svagare mot kanten, och tyst en
    /// halv skärm utanför. Långt utzoomat är allt lite svagare.
    /// </summary>
    private float GainAt(Vector2 world)
    {
        var (center, half, zoom) = Visible();
        // Det som låter står på marken, och bilden visar marken lyft efter höjden.
        var d = ((View.Lay.Point(world) - center) / half).Abs();
        float edge = Mathf.Max(d.X, d.Y);
        float gain = edge <= 1 ? -4 * edge : -4 - 44 * (edge - 1);
        return gain + Mathf.Clamp(16 * Mathf.Log(zoom / 0.5f) / Mathf.Log(10), -7, 3);
    }

    private (Vector2 Center, Vector2 Half, float Zoom) Visible()
    {
        var viewport = GetViewport();
        var toWorld = viewport.CanvasTransform.AffineInverse();
        var size = viewport.GetVisibleRect().Size;
        return (toWorld * (size / 2), size / 2 * toWorld.Scale, viewport.CanvasTransform.Scale.X);
    }

    /// <summary>Platsen som ger rätt sida i högtalarna. Styrkan räknas i GainAt, så här räknas zoomen bort.</summary>
    private Vector2 PanPosition(Vector2 world)
    {
        var (center, half, _) = Visible();
        float side = Mathf.Clamp((world.X - center.X) / half.X, -1, 1);
        return center + new Vector2(side * GetViewport().GetVisibleRect().Size.X / 2, 0);
    }

    // ---- Ljudprovet ----

    private void Count(string name, Vector2? at = null)
    {
        if (_lists)
        {
            var on = at is { } p ? GetViewport().CanvasTransform * View.Lay.Point(p) : Vector2.Zero;
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"Ljud {Godot.Engine.GetFramesDrawn()} {name} {on.X:F0},{on.Y:F0} tick {_listener?.Match.State.TickCount ?? 0}"));
        }
        if (_recorder is null) return;
        if (!_played.TryGetValue(name, out var times)) _played[name] = times = new List<double>();
        times.Add((Time.GetTicksMsec() - _recordFrom) / 1000.0);
    }

    private void FinishRecording()
    {
        _recorder!.SetRecordingActive(false);
        _recorder.GetRecording()?.SaveToWav(_recordPath);
        _recorder = null;
        foreach (var (bus, file, take) in _stems)
        {
            take.SetRecordingActive(false);
            string path = $"{_recordPath!.TrimSuffix(".wav")}_{file}.wav";
            take.GetRecording()?.SaveToWav(path);
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"Ljudprov stämma: {path} {AudioServer.GetBusVolumeDb(AudioServer.GetBusIndex(bus)):F2} dB på bussen {bus}"));
        }
        foreach (var (name, times) in _played)
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"Ljudprov: {name} {times.Count} vid {string.Join(" ", times.Take(TimesShown).Select(t => t.ToString("F1", CultureInfo.InvariantCulture)))}{(times.Count > TimesShown ? " ..." : "")}"));
        GD.Print($"Ljudprov: musikens läge {_music.Mode}, spelar {_music.Playing?.ToString() ?? "inget"}");
        GD.Print($"Ljudprov sparat: {_recordPath}");
        GetTree().Quit();
    }
}
