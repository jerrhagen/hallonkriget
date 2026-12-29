using System;
using System.Threading;
using System.Threading.Tasks;
using Godot;

namespace Hallonkriget.Game;

/// <summary>
/// Är spelet framme på plattans skärm? Finns bara på Android. Motorn sköter det nästan alltid själv: ljudet pausas när spelet lämnas,
/// och bilden kommer tillbaka när det tas fram. Men den som lämnar spelet medan det läser in något hamnar i två hål (Godot 4.4,
/// platform/android), och bägge har hänt på en telefon (docs/beslut.md, 29 december 2026):
///
/// 1. Beskedet att spelet har lämnats kastas om motorn inte har ritat något än (focusout i java_godot_lib_jni.cpp). Sedan startar
///    spelet i bakgrunden, och fågelkvittret går utan att någon säger åt det att sluta. Den första bildrutan frågar därför Android
///    själv, och säger om beskedet när ingen ser spelet.
/// 2. Lämnas spelet och tas fram igen under en och samma långa bildruta ritar den på en yta som är borta. Motorn minns att ytan var
///    dålig (mSurfaceIsBad i GLSurfaceView.java) och märker aldrig att den har fått en ny: skärmen är svart för alltid, med ljud.
///    Vakten säger då till vyn att ytan försvann och kom tillbaka, och den tar den nya. Det gör den bara när spelet nyss har tagits fram.
///
/// Vakten går på en egen tråd, för i bägge fallen står huvudtråden still. Så länge bildrutorna kommer gör den ingenting. Den tystar
/// också spelet när det lämnas mitt i en lång inläsning, där motorns eget besked får vänta tills den är klar.
/// Provas av tools/surfplatta_prov.py starten, och raderna i loggen (Ljudet:, Skärmen:) är dess kvitto. --utan-vakt stänger av den, så
/// att det går att se att provet hittar felen.
/// </summary>
public sealed partial class Foreground : Node
{
    public static bool IsNeeded { get; } = OS.HasFeature("android") && !Arguments.Parse().ContainsKey("utan-vakt");

    // I millisekunder. FramesToTrust: så många bildrutor efter att spelet togs fram är ytan säkert den nya.
    private const int LooksEvery = 250, StandsStill = 600, IsBlack = 2000, WithoutSurface = 200, FramesToTrust = 5;

    private readonly ManualResetEventSlim _over = new();
    private Task? _guard;
    private GodotObject? _activity, _view, _engine;
    private bool _looked, _held;

    // Delas med vakten.
    private long _ticked = System.Environment.TickCount64;
    private readonly object _mute = new();
    private volatile bool _quiet, _muted;
    private volatile int _asked, _untrusted;

    public override void _Ready()
    {
        Name = "Framme";
        ProcessMode = ProcessModeEnum.Always;
        ProcessPriority = -1000; // före allt som börjar låta
        // Allt hämtas här, på motorns egen tråd. Från en annan hittar Java inte spelets klasser, och då dör spelet när vakten frågar.
        _activity = Engine.GetSingleton("AndroidRuntime")?.Call("getActivity").AsGodotObject();
        _engine = Engine.GetSingleton("JavaClassWrapper")?.Call("wrap", "org.godotengine.godot.GodotLib").AsGodotObject();
        _view = _activity?.Call("getGodot").AsGodotObject()?.Call("getRenderView").AsGodotObject();
        // Bägge svaren läser också in klasserna på vägen dit: vakten anropar metoder som deras föräldrar har. Ett ja eller nej från Java
        // kommer hit som ett heltal, så det enda som går att säga om dem är att de finns.
        if (_engine is null || _activity is null || _view is null
            || _activity.Call("hasWindowFocus").VariantType == Variant.Type.Nil || _view.Call("getRenderMode").VariantType == Variant.Type.Nil)
        {
            GD.Print("Skärmen: Android svarar inte, så motorn får sköta det själv.");
            SetProcess(false);
            return;
        }
        _guard = Background.Run(Guard);
    }

    public override void _ExitTree()
    {
        _over.Set();
        _guard?.Wait(1000);
    }

    public override void _Process(double delta)
    {
        long before = Interlocked.Exchange(ref _ticked, System.Environment.TickCount64);
        if (_asked > 0)
        {
            GD.Print($"Skärmen: ingen bildruta på {(System.Environment.TickCount64 - before) / 1000} s. Ytan hämtades om {_asked} gånger.");
            _asked = 0;
        }
        if (_untrusted > 0) _untrusted--;
        if (_looked && !_held && !_muted) return;
        bool seen = IsSeen();
        if (seen && _held) _engine!.Call("focusin");
        if (seen) Unmute();
        else if (!_looked && !_quiet)
        {
            _held = true;
            _engine!.Call("focusout");
        }
        _looked = true;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationApplicationFocusOut && !_quiet)
        {
            _quiet = true;
            GD.Print(_held ? "Ljudet: tyst, för spelet startade utan att vara framme." : "Ljudet: tyst, för spelet är inte framme.");
        }
        else if (what == NotificationApplicationFocusIn)
        {
            // Vakten räknar från nu: det ska komma en bildruta.
            Interlocked.Exchange(ref _ticked, System.Environment.TickCount64);
            _untrusted = FramesToTrust;
            if (!_quiet) return;
            _quiet = _held = false;
            Unmute();
            GD.Print("Ljudet: tillbaka, för spelet är framme.");
        }
    }

    private bool IsSeen() => _activity!.Call("hasWindowFocus").AsBool();

    private void Unmute()
    {
        lock (_mute)
        {
            if (!_muted) return;
            _muted = false;
            AudioServer.SetBusMute(0, false);
        }
        GD.Print("Ljudet: det tystades mitt i en inläsning, och är på igen.");
    }

    private void Guard()
    {
        long seenSince = 0;
        while (!_over.Wait(LooksEvery))
        {
            long now = System.Environment.TickCount64, ticked = Interlocked.Read(ref _ticked);
            if (_quiet || now - ticked < StandsStill)
            {
                seenSince = 0;
                continue;
            }
            if (!IsSeen())
            {
                seenSince = 0;
                lock (_mute)
                {
                    if (!_muted) AudioServer.SetBusMute(0, true);
                    _muted = true;
                }
                continue;
            }
            if (seenSince == 0) seenSince = now;
            if (_untrusted == 0 || now - Math.Max(seenSince, ticked) < IsBlack) continue;
            // Är bildrutan bara lång märks det inte: ytan är tillbaka innan den är klar.
            _view!.Call("surfaceDestroyed", default(Variant));
            _over.Wait(WithoutSurface);
            _view.Call("surfaceCreated", default(Variant));
            _asked++;
            seenSince = now;
        }
    }
}
