using System;
using System.Collections.Generic;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>Hur långt en figur når, för det som måste rymmas någonstans: djuren innanför sin gärdsgård (Yard).</summary>
public partial class Klippdocka
{
    private static readonly Dictionary<(string Figure, string Motion, int Heading, float Lean), Vector2> Spans = new();

    /// <summary>
    /// Så långt når figuren åt vänster och höger om sina fötter under en hel rörelse, vänd åt det av de åtta hållen, i egna pixlar. lean är
    /// hur mycket gärdsgården går åt höger för varje pixel uppåt i bild: måttet tas längs den och inte rakt upp.
    /// </summary>
    public static Vector2 Span(string figure, string motion, int heading, float lean)
    {
        if (Spans.TryGetValue((figure, motion, heading, lean), out var known)) return known;
        var doll = DollLibrary.Get(figure);
        var (seen, mirrored) = Round[heading];
        var span = new Vector2(float.MaxValue, float.MinValue);
        // Rakt mot oss och rakt ifrån oss är den vänd som den var, så då räknas båda sätten
        if (doll.Skeleton.Motions.TryGetValue(motion, out var m))
            for (int frame = 0; frame < m.Frames; frame++)
            for (int way = 0; way < (heading is 2 or 6 ? 2 : 1); way++)
                Corners(doll, m, frame, ViewOf(doll, m, seen), mirrored ^ way == 1, p => span = new Vector2(Mathf.Min(span.X, p.X + lean * p.Y), Mathf.Max(span.Y, p.X + lean * p.Y)));
        if (span.X > span.Y) span = Vector2.Zero;
        return Spans[(figure, motion, heading, lean)] = span;
    }

    /// <summary>Detsamma för precis den bild som visas nu. Till provet som räknar djur på fel sida (Arbetsprov --hagar).</summary>
    public Vector2 SpanNow(float lean)
    {
        var span = new Vector2(float.MaxValue, float.MinValue);
        var motion = _once ?? _motion;
        Corners(_figure, motion, Frame(), ViewOf(_figure, motion, _view), _mirrored, p => span = new Vector2(Mathf.Min(span.X, p.X + lean * p.Y), Mathf.Max(span.Y, p.X + lean * p.Y)));
        return span;
    }

    /// <summary>Hörnen på varje del som ritas i en bildruta, från fötterna.</summary>
    private static void Corners(DollFigure figure, DollMotion motion, int frame, int view, bool mirrored, Action<Vector2> each)
    {
        var bones = figure.Skeleton.Bones(view, mirrored);
        var pose = motion.Poses[view]![frame];
        var world = new Transform2D[bones.Rest.Length];
        foreach (int i in bones.Order)
            world[i] = (bones.Parents[i] < 0 ? new Transform2D(0, new Vector2(mirrored ? -1 : 1, 1), 0, Vector2.Zero) : world[bones.Parents[i]]) * new Transform2D(pose[i].Rotation, pose[i].Scale, 0, bones.Rest[i] + pose[i].Offset);
        foreach (var slot in motion.Slots[view] ?? bones.Slots)
        {
            if (slot.Bone < 0 || !figure.Pieces[view]!.TryGetValue(slot.Name, out var piece) || piece.Part is null) continue;
            var r = piece.Part.Target;
            var at = world[slot.Bone] * new Transform2D(0, new Vector2(piece.Scale, piece.Scale), 0, piece.Offset);
            // Delarna är rundade: hörnen på rutan runt dem är tomma, så måttet tas mitt på varje sida
            var mid = r.GetCenter();
            each(at * new Vector2(r.Position.X, mid.Y));
            each(at * new Vector2(r.End.X, mid.Y));
            each(at * new Vector2(mid.X, r.Position.Y));
            each(at * new Vector2(mid.X, r.End.Y));
        }
    }
}
