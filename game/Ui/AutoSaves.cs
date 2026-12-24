using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Det spelet sparar av sig självt medan matchen går, så att en krasch eller ett strömavbrott kostar några minuter och inte
/// hela matchen. Var femte minut, och de tre senaste behålls (auto_*.hkr bland de andra sparfilerna).
///
/// Bredvid ligger ett märke (Mark) så länge matchen pågår. Det tas bort när matchen är slut eller lämnas som den ska. Ligger det
/// kvar när spelet startar, och programmet som skrev det är borta, stängdes spelet oväntat, och då erbjuder menyn att fortsätta
/// därifrån. En match mot andra går inte att fortsätta: där blir det bara en repris (repris_*.hkr), och inget märke.
///
/// Matchen skrivs av mellan två bildrutor. Den packas ihop och filen skrivs vid sidan av, för det kan ta tid.
/// Klarar sig utan Godot och provas i sim.tests/Release.
/// </summary>
public sealed class AutoSaves
{
    public const double Every = 5 * 60;
    public const int Kept = 3;
    public const string SavePrefix = "auto_", ReplayPrefix = "repris_", Mark = "pagar.txt";

    /// <summary>Bilden till sparlistan heter som filen med det här efter.</summary>
    public const string Picture = ".jpg";

    private readonly string _folder;
    private readonly double _every;
    private readonly bool _replayOnly;
    private double _since;
    private Task? _writing;
    private bool _told;

    /// <summary>Det gick inte att skriva, och varför. Sägs en gång per match.</summary>
    public event Action<string>? Failed;

    /// <summary>tag: ett namn sist i filnamnet, för två fönster på samma dator som spelar mot varandra och delar mapp.</summary>
    public AutoSaves(string folder, double every = Every, bool replayOnly = false, string tag = "")
    {
        (_folder, _every, _replayOnly) = (folder, every, replayOnly);
        _tag = tag.Length == 0 ? "" : "_" + tag;
    }

    private readonly string _tag;

    /// <summary>
    /// Varje bildruta: så många sekunder har gått på klockan (noll i paus). match skriver av den när det är dags, och det den
    /// svarar med packar ihop den vid sidan av. photograph tar bilden som läggs bredvid.
    /// </summary>
    public void Update(double seconds, Func<Func<byte[]>> match, Func<Action<string>?>? photograph = null)
    {
        if (_writing is { IsCompleted: true } done)
        {
            _writing = null;
            if (done.Exception?.InnerException is { } problem && !_told)
            {
                _told = true;
                Failed?.Invoke(problem.Message);
            }
        }
        _since += seconds;
        if (_since < _every || _writing is not null) return;
        _since = 0;
        var pack = match();
        var picture = _replayOnly ? null : photograph?.Invoke();
        // En egen tråd: i den gemensamma kön kan det dröja, och matchen kan vara på väg att stängas.
        _writing = Task.Factory.StartNew(() => Write(pack(), DateTime.Now, picture), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
    }

    /// <summary>Matchen är avgjord eller lämnad som den ska. Filerna får ligga kvar, för den som vill gå tillbaka en bit.</summary>
    public void Finish()
    {
        Wait();
        if (_replayOnly) return;
        try
        {
            File.Delete(Path.Combine(_folder, Mark));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Då erbjuder menyn en gång för mycket att fortsätta. Det gör ingen skada.
        }
    }

    /// <summary>Väntar tills det som skrivs är skrivet. Ett fel har redan sagts, eller sägs av nästa Update.</summary>
    public void Wait()
    {
        if (_writing is { } writing) Task.WaitAny(new[] { writing }, TimeSpan.FromSeconds(5));
    }

    /// <summary>Skriver filen, märket, och tar bort dem som är för gamla.</summary>
    public void Write(byte[] bytes, DateTime now, Action<string>? picture = null)
    {
        string prefix = _replayOnly ? ReplayPrefix : SavePrefix;
        string path = Path.Combine(_folder, $"{prefix}{now:yyyyMMdd_HHmmss}{_tag}.hkr");
        WriteSafely(path, bytes);
        if (!_replayOnly) File.WriteAllText(Path.Combine(_folder, Mark), Environment.ProcessId.ToString());
        picture?.Invoke(path);
        // Efter när de skrevs och inte efter namnet: klockan kan ha ställts tillbaka.
        var old = new DirectoryInfo(_folder).GetFiles(prefix + "*" + _tag + ".hkr").Where(f => f.FullName != Path.GetFullPath(path)).OrderByDescending(f => f.LastWriteTimeUtc).ThenByDescending(f => f.Name, StringComparer.Ordinal);
        foreach (var file in old.Skip(Kept - 1))
        {
            file.Delete();
            File.Delete(file.FullName + Picture);
        }
    }

    /// <summary>
    /// Först till en tillfällig fil, som når disken innan den byter namn. Bryts strömmen mitt i finns den gamla filen kvar.
    /// </summary>
    public static void WriteSafely(string path, byte[] bytes)
    {
        string half = path + ".ny";
        using (var file = new FileStream(half, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            file.Write(bytes);
            file.Flush(flushToDisk: true);
        }
        File.Move(half, path, overwrite: true);
    }

    /// <summary>Stängdes spelet mitt i en match förra gången? Nej om programmet fortfarande är igång: då spelar någon i ett annat fönster.</summary>
    public static bool WasInterrupted(string folder)
    {
        string mark = Path.Combine(folder, Mark);
        try
        {
            if (!File.Exists(mark)) return false;
            if (!int.TryParse(File.ReadAllText(mark), out int id) || id <= 0) return true;
            using var self = Process.GetCurrentProcess();
            using var other = Process.GetProcessById(id);
            // Numren återanvänds, så det kan vara ett helt annat program nu.
            return other.HasExited || other.ProcessName != self.ProcessName;
        }
        catch (ArgumentException)
        {
            return true; // Det finns inget sådant program.
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }
}
