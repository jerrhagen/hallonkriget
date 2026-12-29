using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using Godot;
using Hallonkriget.Game.View;

namespace Hallonkriget.Game;

/// <summary>
/// Skräpsamlaren går hela tiden och den som städar efter den är långsam, för prov (--skrap i Regi). Mellan att ett objekt har
/// samlats och att det är bortstädat är Godots koppling till det trasig, och då syns det om något läser samma fil igen.
/// Bredvid det slits bilderna av PictureWear, och det spelet gör på andra trådar kommer sent (Background).
/// Provet slutar när spelet stängs: en städare som är kvar när motorn är borta ropar rakt ut i intet, och då dör programmet.
/// </summary>
internal sealed class SlowCleaner
{
    private static volatile bool _over;
    private readonly int _hold;

    private SlowCleaner(int hold) => _hold = hold;

    ~SlowCleaner()
    {
        if (!_over) Thread.Sleep(_hold);
    }

    public static void Start(int hold)
    {
        ((SceneTree)Engine.GetMainLoop()).Root.TreeExiting += () =>
        {
            _over = true;
            GC.Collect();
            GC.WaitForPendingFinalizers();
        };
        new Thread(() =>
        {
            while (!_over)
            {
                Leave(hold);
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }
        }) { IsBackground = true, Name = "Skräp" }.Start();
        ((SceneTree)Engine.GetMainLoop()).Root.CallDeferred(Node.MethodName.AddChild, new PictureWear { Name = "Slitage" });
    }

    private static void Leave(int hold) => _ = new SlowCleaner(hold);
}

/// <summary>
/// Husens bilder lånas, sätts i ett material som ingen behåller och lämnas tillbaka, om och om igen, och HousePictures.Sweep
/// frågar så tätt det går om någon har dem kvar. I en vanlig match är det några tiotal bilder och en fråga per bildruta. Då är
/// det en på tusentals matcher som träffar ögonblicket när städaren är mitt i att lämna en bild ifrån sig.
/// </summary>
internal partial class PictureWear : Node
{
    private const int AtOnce = 24, SweepMs = 6;
    private readonly Queue<string> _files = new(DirAccess.GetFilesAt("res://art/buildings").Where(f => f.EndsWith("_tid.png.import", StringComparison.Ordinal))
        .Select(f => $"res://art/buildings/{f[..^".import".Length]}"));
    private readonly List<string> _borrowed = new();
    private int _worn;

    public override void _Process(double delta)
    {
        for (int i = _files.Count; i > 0 && _borrowed.Count < AtOnce; i--)
        {
            string path = _files.Dequeue();
            _files.Enqueue(path);
            // Det som någon annan visar, eller som inte är släppt än, får vara.
            if (HousePictures.Holds(path)) continue;
            HousePictures.Borrow(path);
            _borrowed.Add(path);
        }
        foreach (string path in _borrowed.Where(p => !HousePictures.IsReading(p)).ToArray())
        {
            Wear(HousePictures.Get(path));
            HousePictures.Return(path);
            _borrowed.Remove(path);
            _worn++;
        }
        var clock = Stopwatch.StartNew();
        while (clock.ElapsedMilliseconds < SweepMs) HousePictures.Sweep();
    }

    private static void Wear(Texture2D picture) => new ShaderMaterial { Shader = Pictures.Shader("del") }.SetShaderParameter("bakom_tid", picture);

    public override void _ExitTree() => GD.Print($"Slitage: {_worn} bilder lästa, använda och släppta");
}
