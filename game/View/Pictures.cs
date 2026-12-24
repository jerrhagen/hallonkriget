using System.Collections.Generic;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Små bilder som flera delar av spelet läser: varor, symboler, pekare och markens brus. De hålls kvar när de har lästs en gång.
///
/// Läses en bild med GD.Load, släpps och läses igen, kan skräpsamlaren vara mitt i att ta den gamla. Då tappar Godot 4.4 bort sig
/// ("Handle is not initialized"). Den som bara vill ha innehållet (GetImage) eller läser samma fil om och om igen läser därför
/// härifrån. Husens stora bilder har sin egen ordning i HousePictures.
/// </summary>
public static class Pictures
{
    private static readonly Dictionary<string, Texture2D> Kept = new();

    public static Texture2D Get(string path) => Kept.TryGetValue(path, out var known) ? known : Kept[path] = GD.Load<Texture2D>(path);
}
