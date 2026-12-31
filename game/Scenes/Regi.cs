using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Godot;
using Hallonkriget.Game.Ui;
using Hallonkriget.Game.View;

namespace Hallonkriget.Game;

/// <summary>
/// Spelar musen och tar skärmbilder, för granskning och prov. Argumenten:
///
/// --skarmbild=fil.png tar en bild och avslutar, efter --vanta=30 bildrutor. --filma=bilder tar i stället en
/// bild var tredje bildruta till fil_000.png och framåt.
/// --klicka=x,y;x,y klickar och --peka=x,y håller musen där (i enheter, fönstret är 720 högt). I listan
/// betyder h före punkten högerklick (h400,300), x,y-x,y ett drag, v90 en väntan på
/// 90 bildrutor och ett ord en tangent (Escape, Space, Ctrl+1, Shift+Tab). x,y-x,y_ drar och håller kvar knappen. @24,12 i stället för x,y är en ruta på kartan, p före
/// punkten flyttar musen utan att klicka, fart:2 är dubbel fart (0 är paus), t60 låter 60 sekunder speltid gå (fort, och högst tills matchen avgörs), titta@24,12 flyttar kameran,
/// skriv:Aron skriver i det fält man har klickat i och bild:fil.png tar en bild mitt i följden. s före punkten håller
/// skift nere, och hjul:-4 rullar hjulet fyra steg utåt mitt på kartan. ner:h300,200 och
/// upp:h300,200 håller och släpper högerknappen medan annat händer (utan h den vänstra). Med --tatt går det ett steg i varje bildruta.
/// Fingrar, med --surfplatta (Fingers.cs): f300,400 är ett tryck, f300,400-500,400 ett drag, och ~40 efter den första punkten
/// håller fingret stilla i 40 bildrutor först (f300,400~40 är alltså ett högerklick). nyp:640,360*2 är två fingrar som går isär
/// till dubbla avståndet, och nyp:640,360-500,300*1 två som flyttar kartan.
/// folk:kokerska för musen till någon i bild med det yrket eller den enheten och klickar (grannens med ! före, som --valj). Finns
/// ingen i bild flyttar sig kameran först.
/// gomt:algen får något gömt att hända (View/Gomt/Secrets.cs).
/// bokprov bläddrar igenom hela Gårdsboken, när den är uppslagen, och skriver vilka sidor som är för breda.
/// knapp:Svår trycker på knappen med den texten på menyns blad.
/// valprov trycker på alla val på menyns blad, när det är framme, och skriver vilka som gör att något flyttar sig (Valprov.cs).
/// siktprov skriver hur många av grannens hus man inte ser, och om något av dem visar det man inte borde veta (Siktprov.cs).
/// menyprov mäter huvudmenyn i alla storlekar och skriver om något hamnar utanför fönstret (Menyprov.cs).
/// grepp:400*1 gör så många tryck och drag på kartan och avslutar (GripTrial.cs). Siffran efter stjärnan är slumpens frö.
/// smatt mäter det som syns och går att trycka på, i millimeter på en telefon, och skriver vad som är mindre än ett finger (TooSmall.cs).
/// overblick zoomar så långt ut det går och provar varje grupps tecken där, med riktiga klick eller fingrar (TokenTrial.cs), och overblick:minikartan bara orderna på minikartan.
/// stigprov lägger ut stig, grus och gärdsgård, trycker bort en ruta och drar över den igen, i gång och i paus (TakeBackTrial.cs).
/// gubben:tom tar skotten från Algot eller Holger, gubben:hem trycker på Hem, gubben:slut låter honom ge upp, och gubben skriver vad
/// knappen och raden om honom säger (HomeTrial.cs).
/// trupp:rafsbrigaden,8,30,20 ställer upp så många på rutan, med ett femte tal åt en annan gård, och valda skriver vad som är valt och var kameran är (ArmyTrial.cs).
/// rutprov trycker på varje hus i byggfliken och skriver var rutan om huset skymmer platsen eller knapparna (HouseCardTrial.cs).
/// skrapslut avslutar som slut, med tiotusentals saker kvar åt skräpsamlarens städare: det svåraste avslutet som finns (Farewell.cs).
/// dra:@13,33-@32,33-@32,35*240 drar långsamt genom punkterna, en bit i varje steg (240 steg), och släpper. Med _ sist hålls knappen kvar.
/// tider:namn börjar en mätning av vad varje bildruta kostar och skriver den förra, tider:slut skriver den sista (FrameTimes.cs).
/// valj:lillstugan öppnar ett hus som --valj. matt skriver hur mycket minne spelet använder och hur många saker som finns i det.
///
/// --spela=mapp låter någon annan spela medan spelet är igång, ett steg i taget: skriv en följd som ovan till
/// mapp/in.txt. När den är spelad försvinner filen, och mapp/ut.txt säger var i matchen vi är, hur det är med den egna
/// armén (det som arméfliken visar) och vad rådgivaren och berättaren har sagt under tiden. Spelet avslutas med steget slut. tools/spela.py gör det bekvämt.
///
/// Medan någon spelar så ritas bara de bilder som tas: utan grafikkort tar en bildruta en kvarts sekund, och ett klick är tio.
/// --rita ritar allt. --stilla låter spelet stå stilla mellan följderna, så att den som tänker länge inte förlorar på det.
///
/// --skrap=40 låter skräpsamlaren gå hela tiden och städa långsamt (så många millisekunder i taget), så att det som annars
/// händer en gång på tusen starter händer genast: en fil som släpps och läses igen medan den gamla städas bort. Se Files.cs.
///
/// --pekare ritar musen, för en film där någon klickar (Pekare.cs).
///
/// --film är en tagning till trailern, med kamerans väg och motivet i Filmning.cs. tools/trailer.py sköter den.
/// </summary>
public partial class Regi : Node
{
    private readonly string? _picture;
    private readonly int _film;
    private readonly Queue<string> _script = new();
    private readonly Queue<Action> _steps = new();
    private readonly Vector2? _point;
    private readonly string? _live;
    private readonly List<string> _heard = new();
    private bool _playing;
    private Gard? _listening;
    private readonly Pekare? _pointer;
    private readonly bool _filming;
    private readonly int _every = 5;
    private int _wait = 30, _pause, _filmed, _frame, _filmFrame, _until;
    private readonly bool _rests, _sparing;
    private bool _drawing;

    /// <summary>Så mycket fortare än vanligt går spelet medan ett steg väntar på speltid.</summary>
    private const double Hurry = 20;

    /// <summary>Spelet körs för en bild: musen på riktigt ska inte rulla kartan.</summary>
    public static bool Active { get; private set; }

    /// <summary>En enda bild eller en film ska tas. Då sparas ingenting.</summary>
    public static bool Posed { get; private set; }

    /// <summary>--router=oppen|delad|tyst|nej|fragar: vad värdens router svarar på en skärmbild.</summary>
    public static Net.RouterPort.Reply Router { get; private set; } = Net.RouterPort.Reply.Open;

    public static bool IsWanted(Dictionary<string, string> args) => new[] { "skarmbild", "klicka", "peka", "spela", "film", "skrap" }.Any(args.ContainsKey);

    public Regi(Dictionary<string, string> args)
    {
        _filming = args.ContainsKey("film");
        if (_filming) AddChild(new Filmning(args) { Name = "Filmning" });
        if (args.ContainsKey("pekare")) AddChild(_pointer = new Pekare { Name = "Pekare" });
        // En trailer är ingen match att spara en repris av.
        Posed = args.ContainsKey("skarmbild") || args.ContainsKey("film");
        Active = Posed || args.ContainsKey("spela");
        if (args.TryGetValue("router", out var router))
            Router = router switch { "delad" => Net.RouterPort.Reply.Shared, "tyst" => Net.RouterPort.Reply.Silent, "nej" => Net.RouterPort.Reply.Refused, "fragar" => Net.RouterPort.Reply.Asking, _ => Net.RouterPort.Reply.Open };
        if (args.ContainsKey("tatt")) _every = 1;
        if (args.TryGetValue("skrap", out var hold)) SlowCleaner.Start(int.Parse(hold));
        _live = args.GetValueOrDefault("spela");
        _rests = _live is not null && args.ContainsKey("stilla");
        _sparing = _live is not null && !args.ContainsKey("rita");
        if (_rests) ProcessMode = ProcessModeEnum.Always;
        _picture = args.GetValueOrDefault("skarmbild");
        if (args.TryGetValue("filma", out var film)) _film = int.Parse(film);
        if (args.TryGetValue("vanta", out var wait)) _wait = int.Parse(wait);
        if (args.TryGetValue("klicka", out var clicks))
            foreach (var c in clicks.Split(';')) _script.Enqueue(c);
        if (args.TryGetValue("peka", out var point)) _point = Point(point);
    }

    public override void _Ready()
    {
        // Utan fönster har spelet ingen storlek, och då hamnar alla klick i hörnet.
        if (DisplayServer.GetName() == "headless") GetWindow().Size = new Vector2I(1280, 720);
    }

    public override void _Process(double delta)
    {
        if (_live is not null) Listen();
        PlayMouse();
        if (Gard.Open is { } seen && !Spel.Loading) Siktprov.Follow(seen.World, seen.Tokens);
        // Spel väntar på att den första bilden har ritats efter en laddning.
        if (_sparing)
        {
            RenderingServer.RenderLoopEnabled = _drawing || Spel.Loading;
            Engine.MaxFps = _until > 0 ? 0 : _playing ? 60 : 20;
        }
        if (_rests) GetTree().Paused = !_playing && Gard.Open is not null && !Spel.Loading;
        if (_picture is null || Spel.Loading || --_wait > 0) return;
        if (_film == 0)
        {
            Save(_picture);
            GD.Print($"Skärmbild sparad: {_picture}");
            GetTree().Quit();
        }
        else if (_filmFrame++ % 3 == 0)
        {
            Save(_picture.Replace(".png", $"_{_filmed++:D3}.png"));
            if (_filmed >= _film) GetTree().Quit();
        }
    }

    // ---- Någon annan spelar ----

    private void Listen()
    {
        if (_listening != Gard.Open)
        {
            _listening = Gard.Open;
            if (_listening is { } farm) farm.Spoken += _heard.Add;
        }
        if (Engine.GetProcessFrames() % 60 == 0) File.WriteAllText(Path.Combine(_live!, "lever.txt"), "");
        try
        {
            Talk(Path.Combine(_live!, "in.txt"));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Den andra håller i filen just nu. Nästa bildruta går det.
        }
    }

    private void Talk(string order)
    {
        if (_playing)
        {
            if (_script.Count > 0 || _steps.Count > 0 || _pause > 0 || _until > 0) return;
            if (Gard.Open is { } farm)
            {
                _heard.Insert(0, $"{Catalog.Clock(farm.Match.State.Clock)}, {farm.Match.State.TickCount / 10} s, hastighet {farm.Match.Speed}{farm.Over}");
                if (farm.Army() is { } army) _heard.Insert(1, army);
            }
            else _heard.Insert(0, "I huvudmenyn");
            var said = _heard.ToArray();
            _heard.Clear();
            File.WriteAllLines(Path.Combine(_live!, "ut.txt"), said);
            File.Delete(order);
            _playing = false;
        }
        else if (File.Exists(order))
        {
            foreach (var step in File.ReadAllText(order).Split(new[] { ';', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                _script.Enqueue(step);
            _playing = true;
        }
    }

    /// <summary>Minnet och det som finns i det, för den som letar efter sådant som växer (tools/langkorning.py).</summary>
    private static string Measure()
    {
        // Annars räknas det som bara väntar på att städas bort.
        GC.Collect();
        GC.WaitForPendingFinalizers();
        double Of(Performance.Monitor m) => Performance.GetMonitor(m);
        return string.Create(CultureInfo.InvariantCulture, $"Mätning: tick {Gard.Open?.Match.State.TickCount ?? 0} minne {Of(Performance.Monitor.MemoryStatic) / 1e6:F1} csharp {GC.GetTotalMemory(false) / 1e6:F1} "
            + $"bilder {Of(Performance.Monitor.RenderTextureMemUsed) / 1e6:F1} objekt {Of(Performance.Monitor.ObjectCount)} resurser {Of(Performance.Monitor.ObjectResourceCount)} noder {Of(Performance.Monitor.ObjectNodeCount)} "
            + $"losa {Of(Performance.Monitor.ObjectOrphanNodeCount)} fps {Engine.GetFramesPerSecond():F0} process {Of(Performance.Monitor.TimeProcess) * 1000:F2}");
    }

    /// <summary>Speltiden går fort tills den är framme, eller tills spelet står still.</summary>
    private bool IsHurrying()
    {
        if (_until == 0) return false;
        if (Gard.Open is { IsDeciding: false, Match: var match } && match.Speed > 0 && match.State.TickCount < _until && match is not Net.ReplayMatch { AtEnd: true }) return true;
        _until = 0;
        Engine.TimeScale = 1;
        return false;
    }

    private void Hasten(int seconds)
    {
        if (Gard.Open is not { Match: var match }) return;
        _until = match.State.TickCount + seconds * Sim.GameState.TicksPerSecond;
        Engine.TimeScale = Hurry;
    }

    private void Save(string path) => GetViewport().GetTexture().GetImage().SavePng(path);

    /// <summary>Ett steg var femte bildruta (varje med --tatt), så att spelet hinner svara emellan. Sedan musen dit den ska stå.</summary>
    private void PlayMouse()
    {
        if (IsHurrying()) return;
        if (_pause > 0 && --_pause > 0) return;
        bool now = ++_frame % _every == 0;
        // Bladet som vänds är en bild av skärmen strax innan knappen släpps. Den ritade musen ska inte följa med på det.
        if (_pointer is not null) _pointer.Visible = _steps.Count != 1 || !now && (_frame + 1) % _every != 0;
        if (!now) return;
        if (_steps.Count == 0 && _script.Count > 0) Prepare(_script.Dequeue());
        if (_steps.Count > 0) _steps.Dequeue()();
        else if (_point is { } point) Move(point);
    }

    /// <summary>Slår upp varje sida i Gårdsboken och säger vilka som är bredare än bladet.</summary>
    private void LeafThrough(BookPage book)
    {
        int pages = 0, wide = 0;
        // Bredden är densamma om ingenting ritas, och då tar det tjugo sekunder också i ett stort fönster.
        _steps.Enqueue(() => RenderingServer.RenderLoopEnabled = false);
        foreach (var topic in book.Topics())
        {
            _steps.Enqueue(() => book.Open(topic));
            // En rad som bryts vet sin bredd först när den har ställts upp en gång.
            _steps.Enqueue(() => { });
            _steps.Enqueue(() =>
            {
                pages++;
                if (book.TooWide <= 0) return;
                wide++;
                GD.Print($"Gårdsboken: {topic.Tab} {topic.Index} är {book.TooWide:F0} för bred");
            });
        }
        _steps.Enqueue(() =>
        {
            RenderingServer.RenderLoopEnabled = true;
            GD.Print($"Gårdsboken: {pages} sidor, {wide} för breda. Bladet är {book.CustomMinimumSize.X:F0} brett");
        });
    }

    private void Prepare(string step)
    {
        if (step[0] == 'v' && int.TryParse(step[1..], out int frames))
        {
            _steps.Enqueue(() => _pause = frames);
            return;
        }
        if (step[0] == 't' && int.TryParse(step[1..], out int seconds))
        {
            _steps.Enqueue(() => Hasten(seconds));
            return;
        }
        if (step.StartsWith("bild:"))
        {
            // Kullarna, ljuset och skuggorna ligger en bildruta efter, så några ritas före den som sparas.
            _steps.Enqueue(() => { _drawing = true; _pause = _sparing ? 4 : 0; });
            _steps.Enqueue(() => { Save(step[5..]); _drawing = false; });
            return;
        }
        if (step.StartsWith("fart:"))
        {
            _steps.Enqueue(() => { if (Gard.Open is { } farm) farm.Match.Speed = int.Parse(step[5..]); });
            return;
        }
        if (step.StartsWith("gomt:"))
        {
            _steps.Enqueue(() => Gard.Open?.World.Secrets?.Force(step[5..]));
            return;
        }
        if (step.StartsWith("valj:"))
        {
            _steps.Enqueue(() => Gard.Open?.Choose(step[5..]));
            return;
        }
        if (step.StartsWith("skriv:"))
        {
            _steps.Enqueue(() =>
            {
                foreach (char letter in step[6..]) Input.ParseInputEvent(new InputEventKey { Unicode = letter, Pressed = true });
            });
            return;
        }
        if (step.StartsWith("hjul:"))
        {
            int turns = int.Parse(step[5..], CultureInfo.InvariantCulture);
            for (int i = 0; i < Math.Abs(turns); i++)
                _steps.Enqueue(() =>
                {
                    // Ett hack på hjulet är ett tryck och ett släpp, som från en riktig mus.
                    foreach (bool down in new[] { true, false }) Press(new Vector2(780, 360), turns > 0 ? MouseButton.WheelUp : MouseButton.WheelDown, down);
                });
            return;
        }
        if (step.StartsWith("ner:") || step.StartsWith("upp:"))
        {
            // En musknapp som hålls medan annat händer: ner:h300,200 och upp:h300,200 är höger, utan h vänster.
            var held = step[4] == 'h' ? MouseButton.Right : MouseButton.Left;
            _steps.Enqueue(() =>
            {
                var at = Point(step[4..].TrimStart('h'));
                Move(at);
                Press(at, held, step[0] == 'n');
            });
            return;
        }
        if (step.StartsWith("tider:"))
        {
            _steps.Enqueue(() => FrameTimes.Start(GetTree().Root, step[6..]));
            return;
        }
        if (step.StartsWith("dra:"))
        {
            DragSlowly(step[4..]);
            return;
        }
        if (step.StartsWith("titta@"))
        {
            _steps.Enqueue(() => Gard.Open?.LookAt(Tile(step[6..])));
            return;
        }
        if (step.StartsWith("folk:"))
        {
            // Folk går medan musen är på väg: den följer med tills den är framme.
            Sim.People.Person? who = null;
            var at = Vector2.Zero;
            void Follow()
            {
                if (Gard.Open is not { } farm) return;
                var view = GetViewport().GetCanvasTransform();
                // Panelen täcker vänster kant, och raden med varor överkanten. I en film finns ingen av dem.
                var clear = _filming ? new Rect2(30, 40, 1220, 660) : new Rect2(420, 110, 780, 520);
                who ??= farm.Everyone(step).FirstOrDefault(p => farm.World.PersonPoint(p) is { } spot && clear.HasPoint(view * spot));
                // Är ingen i bild tittar vi dit någon är, och musen hittar fram i nästa steg.
                if (who is null && farm.Everyone(step).Select(farm.World.PositionOf).FirstOrDefault(p => p is not null) is { } away) farm.LookAt(away);
                if (who is not null && farm.World.PersonPoint(who) is { } now) Move(at = view * now);
            }
            for (int i = 0; i < 5; i++) _steps.Enqueue(Follow);
            _steps.Enqueue(() =>
            {
                Follow();
                if (who is null) GD.Print($"Regi: ingen {step} i bild");
                else Press(at, MouseButton.Left, true);
            });
            _steps.Enqueue(() => { if (who is not null) Press(at, MouseButton.Left, false); });
            return;
        }
        if (step == "matt")
        {
            _steps.Enqueue(() => _heard.Add(Measure()));
            return;
        }
        if (step.StartsWith("grepp:"))
        {
            var (times, seed) = (int.Parse(step[6..].Split('*')[0]), int.Parse(step[6..].Split('*')[1]));
            _steps.Enqueue(() => GetTree().Root.AddChild(new GripTrial(times, seed)));
            return;
        }
        if (step == "smatt")
        {
            // En bildruta till: en flik som just har trycks fram har inte ställt upp sig än.
            _steps.Enqueue(() => { });
            _steps.Enqueue(() => TooSmall.Print(GetTree().Root));
            return;
        }
        if (step.StartsWith("gubben"))
        {
            _steps.Enqueue(() => HomeTrial.Do(step));
            return;
        }
        if (step == "valda" || step.StartsWith("trupp:"))
        {
            _steps.Enqueue(() => ArmyTrial.Do(step));
            return;
        }
        if (step == "stigprov")
        {
            TakeBackTrial.Queue(_steps);
            return;
        }
        if (step == "rutprov")
        {
            HouseCardTrial.Queue(_steps, GetTree().Root);
            return;
        }
        if (step == "losa")
        {
            // Motorn skriver själv i loggen vilka de är (tools/slumpklick.py läser dem där).
            _steps.Enqueue(Node.PrintOrphanNodes);
            return;
        }
        if (step == "bokprov")
        {
            _steps.Enqueue(() => { });
            if (BookPage.Current is { } book) LeafThrough(book);
            return;
        }
        if (step == "valprov")
        {
            Valprov.Queue(_steps, GetTree().Root);
            return;
        }
        if (step == "siktprov")
        {
            _steps.Enqueue(() => { if (Gard.Open is { } farm) Siktprov.Print(farm.World, farm.Tokens); });
            return;
        }
        if (step is "overblick" or "overblick:minikartan")
        {
            TokenTrial.Queue(_steps, Prepare, minimapOnly: step != "overblick");
            return;
        }
        if (step == "menyprov")
        {
            Menyprov.Queue(_steps, GetTree().Root);
            return;
        }
        if (step.StartsWith("knapp:"))
        {
            _steps.Enqueue(() => Valprov.Press(GetTree().Root, step[6..]));
            return;
        }
        if (step == "slapp")
        {
            _steps.Enqueue(() => Touch(0, _resting, false));
            return;
        }
        if (step == "slut")
        {
            _steps.Enqueue(() => GetTree().Quit());
            return;
        }
        if (step == "skrapslut")
        {
            _steps.Enqueue(() =>
            {
                SlowCleaner.Litter();
                GetTree().Quit();
            });
            return;
        }
        if (step.StartsWith("nyp:"))
        {
            Pinch(step[4..]);
            return;
        }
        bool isPoint = step.Length > 1 && (char.IsDigit(step[1]) || step[1] == '@');
        if (step[0] == 'p' && isPoint)
        {
            _steps.Enqueue(() => Move(Point(step[1..])));
            return;
        }
        if (step[0] == 'f' && isPoint)
        {
            Finger(step[1..]);
            return;
        }
        // Tangenterna 1 och 2 är inga punkter: de saknar komma.
        if (!step.Contains(',') || (char.IsLetter(step[0]) && !(step[0] is 'h' or 's' && isPoint)))
        {
            var whole = (long)OS.FindKeycodeFromString(step);
            var key = (Key)(whole & (long)KeyModifierMask.CodeMask);
            bool Holds(KeyModifierMask mask) => (whole & (long)mask) != 0;
            _steps.Enqueue(() =>
            {
                foreach (bool down in new[] { true, false }) Input.ParseInputEvent(new InputEventKey
                {
                    Keycode = key, PhysicalKeycode = key, Pressed = down,
                    CtrlPressed = Holds(KeyModifierMask.MaskCtrl), ShiftPressed = Holds(KeyModifierMask.MaskShift), AltPressed = Holds(KeyModifierMask.MaskAlt),
                });
            });
            return;
        }
        var button = step[0] == 'h' ? MouseButton.Right : MouseButton.Left;
        var points = Array.Empty<Vector2>();
        bool shift = step[0] == 's';
        // Med _ efter hålls knappen kvar, som fingret: upp:x,y släpper den.
        bool stays = step.EndsWith('_');
        var texts = step.TrimStart('h', 's').TrimEnd('_').Split('-');
        // Rutorna på kartan räknas om först när steget spelas: kameran kan ha flyttat sig.
        _steps.Enqueue(() => { points = texts.Select(Point).ToArray(); Move(points[0]); Press(points[0], button, true, shift); });
        if (texts.Length > 1)
        {
            _steps.Enqueue(() => Move(points[0].Lerp(points[1], 0.5f), button));
            _steps.Enqueue(() => Move(points[1], button));
        }
        if (!stays) _steps.Enqueue(() => Press(points[^1], button, false, shift));
    }

    /// <summary>
    /// Ett finger: 300,400~40-500,400 trycker ner, håller 40 bildrutor och drar. Med _ sist ligger det kvar tills steget slapp, så
    /// att det går att ta en bild så länge.
    /// </summary>
    private void Finger(string step)
    {
        bool stays = step.EndsWith('_');
        var ends = step.TrimEnd('_').Split('-');
        var start = ends[0].Split('~');
        var from = Vector2.Zero;
        _steps.Enqueue(() => { from = Point(start[0]); Touch(0, from, true); });
        if (start.Length > 1) _steps.Enqueue(() => _pause = int.Parse(start[1]));
        if (ends.Length > 1)
            for (int i = 1; i <= 4; i++)
            {
                float part = i / 4f;
                _steps.Enqueue(() => Slide(0, from.Lerp(Point(ends[1]), part)));
            }
        _steps.Enqueue(() =>
        {
            _resting = ends.Length > 1 ? Point(ends[1]) : from;
            if (!stays) Touch(0, _resting, false);
        });
    }

    /// <summary>Ett drag med musen som går lika fort hela vägen: @13,33-@32,33*240 är 240 små rörelser, som från en hand.</summary>
    private void DragSlowly(string step)
    {
        bool stays = step.EndsWith('_');
        var parts = step.TrimEnd('_').Split('*');
        var texts = parts[0].Split('-');
        int moves = int.Parse(parts[1], CultureInfo.InvariantCulture);
        Vector2 At(float along)
        {
            var points = texts.Select(Point).ToArray();
            float left = along * points.Zip(points.Skip(1), (a, b) => a.DistanceTo(b)).Sum();
            for (int i = 1; i < points.Length; i++)
            {
                float leg = points[i - 1].DistanceTo(points[i]);
                if (left <= leg && leg > 0) return points[i - 1].Lerp(points[i], left / leg);
                left -= leg;
            }
            return points[^1];
        }
        _steps.Enqueue(() => { Move(At(0)); Press(At(0), MouseButton.Left, true); });
        for (int i = 1; i <= moves; i++)
        {
            float along = i / (float)moves;
            _steps.Enqueue(() => Move(At(along), MouseButton.Left));
        }
        if (!stays) _steps.Enqueue(() => Press(At(1), MouseButton.Left, false));
    }

    private Vector2 _resting;

    /// <summary>Två fingrar: 640,360-500,300*2 flyttar mitten dit och gör det dubbelt så långt mellan dem.</summary>
    private void Pinch(string step)
    {
        var parts = step.Split('*');
        var ends = parts[0].Split('-');
        Vector2 from = Numbers(ends[0]), to = Numbers(ends[^1]), apart = new(90, 40);
        float wider = float.Parse(parts[1], CultureInfo.InvariantCulture);
        foreach (int finger in new[] { 0, 1 }) _steps.Enqueue(() => Touch(finger, from + (finger == 0 ? -apart : apart), true));
        for (int i = 1; i <= 6; i++)
        {
            float part = i / 6f;
            foreach (int finger in new[] { 0, 1 }) _steps.Enqueue(() => Slide(finger, from.Lerp(to, part) + (finger == 0 ? -apart : apart) * Mathf.Lerp(1, wider, part)));
        }
        foreach (int finger in new[] { 1, 0 }) _steps.Enqueue(() => Touch(finger, to, false));
    }

    private void Touch(int finger, Vector2 at, bool down) => Input.ParseInputEvent(new InputEventScreenTouch { Index = finger, Position = ToWindow(at), Pressed = down });

    private void Slide(int finger, Vector2 at) => Input.ParseInputEvent(new InputEventScreenDrag { Index = finger, Position = ToWindow(at) });

    private void Press(Vector2 at, MouseButton button, bool down, bool shift = false)
    {
        if (down) _pointer?.Click(at);
        // Panelens knappar frågar efter tangenten och inte efter klicket.
        if (shift && down) Input.ParseInputEvent(new InputEventKey { Keycode = Key.Shift, Pressed = true });
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = button, Pressed = down, ShiftPressed = shift, Position = ToWindow(at), GlobalPosition = ToWindow(at) });
        if (shift && !down) Input.ParseInputEvent(new InputEventKey { Keycode = Key.Shift, Pressed = false });
    }

    private void Move(Vector2 at, MouseButton held = MouseButton.None)
    {
        _pointer?.Goto(at);
        Input.ParseInputEvent(new InputEventMouseMotion
        {
            Position = ToWindow(at), GlobalPosition = ToWindow(at),
            ButtonMask = held switch { MouseButton.Left => MouseButtonMask.Left, MouseButton.Right => MouseButtonMask.Right, _ => 0 },
        });
    }

    private Vector2 ToWindow(Vector2 at) => GetViewport().GetFinalTransform() * at;

    /// <summary>En punkt på skärmen, eller med @ framför mitten av en ruta på kartan.</summary>
    private Vector2 Point(string text) => text[0] == '@' ? GetViewport().GetCanvasTransform() * Lay.Point(Tile(text[1..])) : Numbers(text);

    private static Vector2 Tile(string text) => (Numbers(text) + Vector2.One * 0.5f) * WorldView.Tile;

    private static Vector2 Numbers(string text)
    {
        var xy = text.Split(',');
        return new Vector2(float.Parse(xy[0], CultureInfo.InvariantCulture), float.Parse(xy[1], CultureInfo.InvariantCulture));
    }
}
