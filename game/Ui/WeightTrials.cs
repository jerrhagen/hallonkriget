using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Prov på en riktig surfplatta: vad är det som tynger? Varje prov tar bort eller förenklar en enda sak, och mätaren (FrameMeter)
/// säger vad det gav. De finns under Inställningar på en platta och en telefon, gäller direkt och sparas aldrig: nästa gång spelet
/// startar är allt som vanligt. På en dator finns de inte, och ingenting här gör något där.
///
/// Det som bara ska försvinna ur bilden göms med ritytans mask (CanvasCullMask): noderna och simuleringen vet inte om det, så
/// skillnaden i mätaren är bara vad det kostar att rita. --prova=halv,mark,halvmark,ljus,vaxt,folk,papper slår på dem från början.
/// </summary>
public static class WeightTrials
{
    public enum Trial { Coarse, PlainGround, NoLight, NoPlants, NoPeople, NoPaper, HalfGround }

    /// <summary>Namnet på kommandoraden, och vad proven heter i mätaren.</summary>
    private static readonly (string Key, string Name)[] Names =
    {
        ("halv", "halv upplösning"), ("mark", "enkel mark"), ("ljus", "utan skuggor"), ("vaxt", "utan växter"), ("folk", "utan folk"), ("papper", "utan papper"), ("halvmark", "marken i halv upplösning"),
    };

    /// <summary>Lagren som masken kan ta bort. Allt annat ligger i det första.</summary>
    private const uint Plants = 1 << 17, People = 1 << 18, Paper = 1 << 19;

    private static readonly bool[] On = new bool[Names.Length];

    /// <summary>Något av proven har slagits på eller av.</summary>
    public static event Action? Changed;

    public static bool Is(Trial t) => On[(int)t];

    /// <summary>Något prov är på. Då syns mätaren, också när den är av i inställningarna.</summary>
    public static bool Any { get; private set; }

    /// <summary>Proven som är på, för mätaren. Tomt när allt är som vanligt.</summary>
    public static string Named => string.Join(", ", Names.Where((_, i) => On[i]).Select(n => n.Name));

    public static void Read(Dictionary<string, string> args)
    {
        if (!Tablet.IsOn || !args.TryGetValue("prova", out var wanted)) return;
        foreach (string key in wanted.Split(',')) On[Array.FindIndex(Names, n => n.Key == key)] = true;
        Apply();
    }

    public static void Set(Trial t, bool on)
    {
        if (!Tablet.IsOn || On[(int)t] == on) return;
        On[(int)t] = on;
        Apply();
    }

    /// <summary>
    /// Så många punkter som ritas, bredd och höjd: fönstrets, eller gränssnittets mått med provet Halv upplösning. Gränssnittets mått
    /// gånger skalan duger inte, för det är avrundat till hela enheter.
    /// </summary>
    public static Vector2I Points(Window window) => Is(Trial.Coarse) ? (Vector2I)window.GetVisibleRect().Size : window.Size;

    private static void Apply()
    {
        Any = On.Contains(true);
        var window = ((SceneTree)Engine.GetMainLoop()).Root;
        // Så ritas allt i gränssnittets egna mått, 626 rader på en platta i stället för 1200, och förstoras sedan till skärmen.
        // Ingenting flyttar sig, och fingrarna räknas om av fönstret.
        window.ContentScaleMode = Is(Trial.Coarse) ? Window.ContentScaleModeEnum.Viewport : Window.ContentScaleModeEnum.CanvasItems;
        window.CanvasCullMask = uint.MaxValue & ~((Is(Trial.NoPlants) ? Plants : 0) | (Is(Trial.NoPeople) ? People : 0) | (Is(Trial.NoPaper) ? Paper : 0));
        Changed?.Invoke();
    }

    /// <summary>Säger vad noden är, så att den går att ta bort ur bilden. En nod som sorterar sina barn på djupet göms inte så: då får barnen säga det själva.</summary>
    public static T AsPlant<T>(T node) where T : CanvasItem => In(node, Plants);
    public static T AsPerson<T>(T node) where T : CanvasItem => In(node, People);
    public static void AsUsual(CanvasItem node) => In(node, 1);
    public static T AsPaper<T>(T node) where T : CanvasItem => In(node, Paper);

    private static T In<T>(T node, uint layer) where T : CanvasItem
    {
        if (Tablet.IsOn) node.VisibilityLayer = layer;
        return node;
    }

    /// <summary>Gör något nu och varje gång ett prov ändras, så länge noden finns. Gör ingenting på en dator.</summary>
    public static void Follow(Node node, Action apply)
    {
        if (!Tablet.IsOn) return;
        Changed += apply;
        node.TreeExiting += () => Changed -= apply;
        apply();
    }
}

/// <summary>Proven som ett eget blad, som läggs över inställningarna: på en platta med en knapp, på en telefon i en flik.</summary>
public partial class WeightTrialRows : VBoxContainer
{
    public WeightTrialRows()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        // Sex rader och en mening ska få plats på en telefon utan att bladet krymps.
        AddThemeConstantOverride("separation", Phone.IsOn ? 2 : 6);
        void Row(string name, WeightTrials.Trial t, string usual, string tried) =>
            AddChild(MenuParts.Line(name, new Choice<bool>(WeightTrials.Is(t), on => WeightTrials.Set(t, on), (false, usual), (true, tried))));
        AddChild(Style.Small(Phone.IsOn ? "Läs mätaren längst ner. Allt är som vanligt när spelet startas om." : "För att mäta med: läs mätaren längst ner. Allt är som vanligt igen när spelet startas om."));
        Row("Upplösning", WeightTrials.Trial.Coarse, "Hel", "Halv");
        AddChild(MenuParts.Line("Marken", new Choice<int>(WeightTrials.Is(WeightTrials.Trial.PlainGround) ? 2 : WeightTrials.Is(WeightTrials.Trial.HalfGround) ? 1 : 0, how =>
        {
            WeightTrials.Set(WeightTrials.Trial.HalfGround, how == 1);
            WeightTrials.Set(WeightTrials.Trial.PlainGround, how == 2);
        }, (0, "Hel"), (1, "Halv"), (2, "Enkel"))));
        Row("Skuggor och ljus", WeightTrials.Trial.NoLight, "Med", "Utan");
        Row("Växter", WeightTrials.Trial.NoPlants, "Med", "Utan");
        Row("Folk och djur", WeightTrials.Trial.NoPeople, "Med", "Utan");
        Row("Pappret över bilden", WeightTrials.Trial.NoPaper, "Med", "Utan");
    }
}
