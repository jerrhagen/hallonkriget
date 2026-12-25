using System.Threading.Tasks;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Det som varje gård behöver, läst på andra trådar från det att programmet startar: figurernas ark och rigg, marken och
/// det som växer. Annars läses det i tur och ordning när den första gården byggs, och det tog två av de fem sekunderna
/// till första bilden.
///
/// Ingen behöver fråga om det är klart. GD.Load av en bild som är på väg in väntar på den, och DollLibrary väntar på riggen.
/// </summary>
public static class WarmStart
{
    /// <summary>I den ordning de behövs. De små ligger först, så att gården inte får vänta på dem bakom de stora.</summary>
    private static readonly string[] Pictures =
    {
        "effekter/effekter@2x", "liv/liv@2x", "effects/rok@2x", "buildings/byggplats_1x1", "buildings/byggplats_2x2", "buildings/byggplats_3x3",
        "terrain/mark_gras@2x", "terrain/mark_ang@2x", "terrain/mark_skog@2x", "terrain/mark_myr@2x",
        "terrain/mark_vatten@2x", "terrain/mark_grus@2x", "terrain/mark_sten@2x", "terrain/mark_jord@2x", "terrain/mark_brus",
        "terrain/ark_trad@2x", "terrain/ark_smasaker@2x", "terrain/ark_murar@2x", "terrain/husfot@2x", "gomt/gomt@2x",
    };

    private static bool _begun;

    /// <summary>Anropas en gång, så tidigt som möjligt. Därefter kommer resten av starten på huvudtråden.</summary>
    public static void Begin()
    {
        if (_begun) return;
        _begun = true;
        for (int i = 0; i < Pictures.Length; i++)
        {
            // Figurernas ark är det största av alla, och ska börja läsas medan det finns en ledig kärna.
            if (i == 6)
            {
                DollLibrary.Begin();
                GroundPatterns.Begin();
            }
            string path = $"res://art/{Pictures[i]}.png";
            if (!GroundPatterns.Holds(path)) View.Pictures.Begin(path);
        }
    }
}
