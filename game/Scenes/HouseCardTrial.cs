using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.Ui;

namespace Hallonkriget.Game;

/// <summary>
/// Trycker på vart och ett av husen i byggfliken, som med ett finger, och säger om rutan om huset hamnar över det som ska synas: platsen
/// där huset ska stå, krysset och bocken, eller raden om platsen. Steget heter rutprov (Regi.cs) och behöver --telefon eller --surfplatta,
/// och på en telefon att byggfliken är framme (--flik=bygg).
/// </summary>
public static class HouseCardTrial
{
    /// <summary>Ramarna får nudda varandra.</summary>
    private const float Slack = 2;

    public static void Queue(Queue<Action> steps, Window root)
    {
        var houses = new List<IconButton>();
        int tried = 0, covered = 0;
        steps.Enqueue(() =>
        {
            houses.AddRange(Below(root).OfType<BuildPage>().SelectMany(Below).OfType<IconButton>().Where(b => b is { Caption: "", Disabled: false }));
            steps.Enqueue(Report);
        });
        // Husen räknas först när steget spelas, så varje hus lägger själv sina steg sist i kön.
        void Report()
        {
            if (tried >= houses.Count)
            {
                GD.Print($"Rutprov: {houses.Count} hus, rutan skymmer något vid {covered}");
                return;
            }
            var house = houses[tried++];
            steps.Enqueue(() => house.EmitSignal(BaseButton.SignalName.Pressed));
            // Rutan och raden tar sin plats, och husets bild kan behöva läsas in.
            for (int i = 0; i < 6; i++) steps.Enqueue(() => { });
            steps.Enqueue(() => covered += Covers(root) ? 1 : 0);
            steps.Enqueue(Report);
        }
    }

    private static bool Covers(Window root)
    {
        if (Gard.Open is not { Card: { IsKept: true } card, Tools.Placing: { } def } farm)
        {
            GD.Print("Rutprov: rutan står inte framme");
            return true;
        }
        var read = card.GetGlobalRect().Grow(-Slack);
        var hit = new List<string>();
        if (!root.GetVisibleRect().Encloses(read)) hit.Add("skärmens kant");
        if (farm.Hand is { } hand)
        {
            if (hand.Keys is { } keys && keys.Intersects(read)) hit.Add($"krysset och bocken {keys}");
            if (hand.Taken.Last().Intersects(read)) hit.Add("huset");
            // Ett hus som hänger utanför skärmen skyms inte av rutan, men platsen går inte att se för det.
            var house = hand.Taken.Last();
            if (house.Position.X < card.GetGlobalRect().End.X - Slack || house.End.X > root.GetVisibleRect().End.X + Slack) hit.Add($"huset, som inte får plats bredvid den {house}");
        }
        // Lappen uppe till höger: rutan, raden och knapparna ska alla hålla sig undan den.
        if (farm.CornerNote is { } note)
        {
            if (note.Intersects(read)) hit.Add($"lappen {note}");
            if (farm.Hand?.Keys?.Intersects(note.Grow(-Slack)) == true) hit.Add($"lappen, med krysset och bocken {farm.Hand.Keys} mot {note}");
            if (Below(root).OfType<MapHint>().Any(h => h.Visible && h.GetGlobalRect().Intersects(note.Grow(-Slack)))) hit.Add($"lappen, med raden om platsen mot {note}");
        }
        foreach (var hint in Below(root).OfType<MapHint>())
            if (hint.Visible && (hint.GetGlobalRect().Intersects(read) || farm.Hand?.Keys?.Intersects(hint.GetGlobalRect().Grow(-Slack)) == true)) hit.Add($"raden om platsen {hint.GetGlobalRect()}, knapparna {farm.Hand?.Keys}");
        if (hit.Count > 0) GD.Print($"Rutprov: {def.Name}, rutan {card.GetGlobalRect()}, zoom {farm.Camera.Zoom.X:0.00}, skymmer {string.Join(" och ", hit)}");
        return hit.Count > 0;
    }

    private static IEnumerable<Node> Below(Node node) => node.GetChildren().SelectMany(c => Below(c).Prepend(c));
}
