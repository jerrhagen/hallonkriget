using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Places;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Platserna på kartan. Vems de är säger vimpeln på platsens stång (View). Skylten ovanför kommer bara fram när det är något att veta:
/// någon håller på att ta platsen, den betalar inom en minut, eller gubben är vald och kan skickas dit. Då är också rutorna där
/// gubben ska stå inringade. Lika stor på skärmen hur man än har zoomat.
/// </summary>
public sealed partial class MapOverlay
{
    private const float SignTall = 27;

    /// <summary>Så högt över rutans mitt står skylten, i rutor: över platsens tak och vimpel.</summary>
    private static float SignFoot(Place place) => place.Def.IsTower ? 2.6f : 1.75f;

    private void DrawPlaceSigns()
    {
        var watch = _hud.PlaceWatch;
        bool sends = _hud.State.Places.Count > 0 && _hud.HeroSelected;
        foreach (var place in _hud.State.Places)
        {
            bool taken = watch.IsBeingTaken(place);
            int? pays = watch.PaysIn(place);
            bool wanted = sends && !_hud.IsOurSide(place.Flag);
            if (wanted) RingPlace(place);
            if (taken || pays is not null || wanted) DrawPlaceSign(place, taken, pays);
        }
        DrawTrickReach();
        foreach (var sign in watch.Signs) DrawRising(sign);
    }

    /// <summary>Rödpennans ring runt platsen som rådet handlar om, i bild. Tornet är högre än de andra.</summary>
    public static (Vector2 Middle, Vector2 Reach) RingAround(Place place) =>
        (Lay.Point(WorldView.TileCenter(place.Tile)) - new Vector2(0, (place.Def.IsTower ? 0.9f : 0.4f) * T), new Vector2(1.9f, place.Def.IsTower ? 2.1f : 1.6f) * T);

    /// <summary>Var gubben ska stå för att ta platsen.</summary>
    private void RingPlace(Place place)
    {
        int near = _hud.Data.Places!.TakeRadius;
        Chalk.Around(_beneath, Around(place.Tile, near), new Color(Chalk.White, 0.6f), Mathf.Max(4, Pen(2)), dashed: true);
    }

    private HashSet<TilePoint> Around(TilePoint middle, int radius)
    {
        var tiles = new HashSet<TilePoint>();
        for (int y = -radius; y <= radius; y++)
        for (int x = -radius; x <= radius; x++)
            if (new TilePoint(middle.X + x, middle.Y + y) is var p && _hud.State.Map.Inside(p)) tiles.Add(p);
        return tiles;
    }

    private void DrawPlaceSign(Place place, bool taken, int? pays)
    {
        var font = Style.FontOf("");
        const int size = Style.SmallSize;
        string text = !taken && pays is { } left ? $"{(left + 9) / 10} s" : "";
        // Talet byter bredd varje sekund, men inte skylten.
        float more = taken ? 46 : text != "" ? font.GetStringSize("60 s", HorizontalAlignment.Left, -1, size).X + 7 : 0;
        float wide = SignTall + more;
        var ground = Lay.Point(WorldView.TileCenter(place.Tile));
        var foot = ground - new Vector2(0, SignFoot(place) * T);
        // Ligger platsen vid kartans överkant hade skylten hamnat bakom raden överst. Då står den strax under den.
        var view = GetViewport().GetCanvasTransform();
        var (screen, front) = (view * foot, view * (ground + new Vector2(0, 1.5f * T)));
        float least = _hud.BarBottom(screen.X) + SignTall + 6;
        if (screen.Y < least && front.Y > least) foot.Y += Pen(least - screen.Y);
        _beneath.DrawSetTransform(foot, 0, Vector2.One * Pen(1));
        var box = new Rect2(-wide / 2, -SignTall, wide, SignTall);
        bool danger = taken && _hud.IsOurSide(place.Flag);
        Paper(box, danger ? Bad : Style.Ink);
        _beneath.DrawTextureRect(Pictures.Get(PlaceArt.Icon(_hud.Data, place.Def)), new Rect2(box.Position + Vector2.One * 3, Vector2.One * (SignTall - 6)), false);
        if (taken)
        {
            // Strecket fylls medan gubben står där, i hans gårds färg.
            var bar = new Rect2(box.Position.X + SignTall, box.Position.Y + 9, 40, SignTall - 18);
            _beneath.DrawRect(bar, new Color(Style.Ink, 0.18f));
            _beneath.DrawRect(new Rect2(bar.Position, bar.Size.X * _hud.PlaceWatch.ShareTaken(place), bar.Size.Y), PersonView.PlayerColors[place.Taker % PersonView.PlayerColors.Length]);
            _beneath.DrawRect(bar, Style.Ink, false, 1.2f);
        }
        else if (text != "") _beneath.DrawString(font, new Vector2(box.Position.X + SignTall + 1, box.Position.Y + SignTall / 2 + size * 0.36f), text, HorizontalAlignment.Left, -1, size, Style.Ink);
        _beneath.DrawSetTransform(Vector2.Zero);
    }

    private void Paper(Rect2 box, Color edge)
    {
        var paper = new[] { box.Position + new Vector2(0, 1), new Vector2(box.End.X, box.Position.Y), box.End - new Vector2(1, 0), new Vector2(box.Position.X + 1, box.End.Y - 1), box.Position + new Vector2(0, 1) };
        _beneath.DrawColoredPolygon(paper[..4], Style.PaperLight);
        _beneath.DrawPolyline(paper, edge, 1.8f, true);
    }

    /// <summary>Så långt når det som gubben gör, medan man pekar på knappen.</summary>
    private void DrawTrickReach()
    {
        if (_hud.Tricks.Pointed is not { } slot || _hud.Tricks.TrickOf(slot) is not { Radius: > 0 and var radius } || _hud.State.HeroOf(_hud.Me) is not { } hero) return;
        Chalk.Around(_beneath, Around(hero.Tile, radius), new Color(Chalk.White, 0.8f), Mathf.Max(4, Pen(2)));
    }

    /// <summary>Ett tecken som stiger och bleknar: en plats bytte vimpel, eller gubben fick något.</summary>
    private void DrawRising(PlaceWatch.Sign sign)
    {
        float t = (float)(sign.Age / PlaceWatch.SignSeconds), alpha = Mathf.Clamp((1 - t) * 3, 0, 1);
        bool place = sign.Person < 0;
        // Platsens tecken syns för alla, för det gör vimpeln också.
        var ground = place ? WorldView.TileCenter(sign.At) : _hud.World.PositionOf(sign.Person) ?? WorldView.TileCenter(sign.At);
        var at = Lay.Point(ground) - new Vector2(0, place ? 1.75f * T : FlagTop);
        // På långt håll ligger gruppens tecken över kartan, och då stiger det ur det.
        if (!place && _hud.State.People.FirstOrDefault(p => p.Id == sign.Person) is { Group: >= 0 } who && _hud.Tokens.TopOf(who.Group) is { } top) at = Lay.Point(_hud.GroundAt(top));
        _beneath.DrawSetTransform(at, 0, Vector2.One * Pen(1));
        var middle = new Vector2(0, -20 - 34 * Mathf.Ease(t, 0.4f));
        float radius = 19 * Mathf.Min(1, t * 8);
        if (sign.Icon != "") DrawDisc();
        float side = radius * 1.35f;
        if (sign.Icon != "") _beneath.DrawTextureRect(Pictures.Get(sign.Icon), new Rect2(middle - Vector2.One * side / 2, Vector2.One * side), false, new Color(1, 1, 1, alpha));
        if (sign.Text != "")
        {
            var font = Style.FontOf("");
            var under = new Vector2(-font.GetStringSize(sign.Text, HorizontalAlignment.Left, -1, Style.SmallSize).X / 2, sign.Above ? middle.Y : middle.Y + radius + 15);
            _beneath.DrawStringOutline(font, under, sign.Text, HorizontalAlignment.Left, -1, Style.SmallSize, 6, new Color(Style.PaperLight, alpha));
            _beneath.DrawString(font, under, sign.Text, HorizontalAlignment.Left, -1, Style.SmallSize, new Color(Style.Ink, alpha));
        }
        _beneath.DrawSetTransform(Vector2.Zero);

        void DrawDisc()
        {
            _beneath.DrawCircle(middle, radius, new Color(place ? sign.Color : Style.PaperLight, alpha), true, -1, true);
            _beneath.DrawCircle(middle, radius, new Color(Style.Ink, alpha), false, 1.8f, true);
            if (place) _beneath.DrawCircle(middle, radius - 4, new Color(Style.PaperLight, alpha), true, -1, true);
        }
    }
}
