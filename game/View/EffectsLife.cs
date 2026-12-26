using Godot;

namespace Hallonkriget.Game.View;

/// <summary>Effekterna från husen och byggena, ur samma bilder som striden använder.</summary>
public partial class Effects
{
    /// <summary>Sågspån i en stråle bort från klingan, åt sidan direction.</summary>
    public void Sawdust(Vector2 at, float height, float direction, int count)
    {
        for (int i = 0; i < count; i++)
            Add("korn", at, height, new Vector2(direction * R(16, 62), R(-6, 12)), R(18, 74), 300, 0.75f, 0.9f, R(0.6f, 1.0f), 1);
    }

    /// <summary>Mjöldamm och annat som ligger kvar i luften.</summary>
    public void Dust(Vector2 at, float height, float size) =>
        Add("damm", at + new Vector2(R(-7, 7), 0), height, new Vector2(R(-6, 6) + 40 * Wind.Push(at), 0), R(3, 9), 0, size * 0.5f, size, R(1.4f, 2.2f), 0.55f);

    /// <summary>
    /// Ett svagt rökmoln som driver med vinden. low är röken ur något som står på gården: den stiger brantare och löses upp fortare, så att
    /// den inte lägger sig framför den som arbetar bredvid.
    /// </summary>
    public void Wisp(Vector2 at, float height, float soot, bool low = false) =>
        Add(Smoky, at, height, new Vector2(R(-3, 3) + (low ? 25 : 48) * Wind.Push(at), 0), low ? 27 : 17, 0, low ? 0.3f : 0.35f, low ? 0.75f : 0.95f, low ? 1.6f : 2.2f, 0.8f, soot: soot);
}
