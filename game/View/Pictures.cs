using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Allt spelet läser ur res:// en gång och sedan behåller: varor, symboler, ark, marken, skuggare, typsnitt och ljud.
///
/// Läses en fil med GD.Load, släpps och läses igen, kan skräpsamlaren vara mitt i att ta den gamla. Då tappar Godot 4.4 bort sig
/// ("Handle is not initialized") och kan krascha. Därför finns GD.Load bara här och i HousePictures, som har de stora bilderna och
/// släpper dem på huvudtråden när ingen visar dem. sim.tests/Release/LoadingTests.cs vaktar det, och
/// tools/slumpklick.py --skrap 30 provar det.
/// </summary>
public static class Pictures
{
    private static readonly Dictionary<string, Resource> Kept = new();

    /// <summary>De lätta bilderna som är på väg in (LightPictures).</summary>
    private static readonly Dictionary<string, Task<LightPictures.Half?>> Reading = new();

    public static Texture2D Get(string path) => LightPictures.Covers(path) ? Light(path) : Keep<Texture2D>(path);

    /// <summary>Börjar läsa bilden på en annan tråd. Den som frågar efter den innan den är klar väntar på den.</summary>
    public static void Begin(string path)
    {
        if (!LightPictures.Covers(path)) ResourceLoader.LoadThreadedRequest(path);
        else if (!Kept.ContainsKey(path) && !Reading.ContainsKey(path)) Reading[path] = LightPictures.Begin(path);
    }

    private static Texture2D Light(string path)
    {
        if (Kept.TryGetValue(path, out var known)) return (Texture2D)known;
        Begin(path);
        if (LightPictures.Finish(Reading[path]) is not { } light) return Keep<Texture2D>(path);
        Kept[path] = light;
        Reading.Remove(path);
        return light;
    }

    /// <summary>En skuggare ur Shaders/, utan ändelse. Materialet är ens eget, skuggaren delas.</summary>
    public static Shader Shader(string name) => Keep<Shader>($"res://Shaders/{name}.gdshader");

    public static T Keep<T>(string path) where T : Resource => (T)(Kept.TryGetValue(path, out var known) ? known : Kept[path] = GD.Load<T>(path));
}
