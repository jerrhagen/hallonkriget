using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// En person, i samma ruta som ett valt hus: vem det är, vad hen gör och är på väg, vad hen bär, humöret och hungern, och
/// var hen arbetar och bor. Kikaren följer personen med kameran, och ett klick på ett hus öppnar det. Det går inte att ge
/// order här: folket sköter sig självt. Namnen kommer ur PersonNames och orden ur PersonTexts.
/// </summary>
public partial class PersonPage : Page
{
    /// <summary>Så bred är spalten med vad raden handlar om.</summary>
    private const float Words = 58;

    public PersonPage(Hud hud) : base(hud)
    {
    }

    private GameState State => Hud.State;

    protected override string Shape() => Hud.SelectedPerson is not { } p ? "" :
        $"{p.Id}/{p.Role}/{p.Unit}/{PersonTexts.Workplace(State, p)?.Id}/{PersonTexts.Home(State, p)?.Id}";

    protected override void Build()
    {
        if (Hud.SelectedPerson is not { } p) return;
        bool ours = p.Owner == Hud.Me;
        AddHeader(p);
        AddChild(Style.Divider());

        // Raden om vad hen gör är olika lång. Höjden är alltid för tre rader, så att det under inte hoppar.
        var doing = Style.Wrapped(Style.Text(""), Hud.InnerWidth - 54);
        doing.CustomMinimumSize = new Vector2(Hud.InnerWidth - 54, 64);
        doing.VerticalAlignment = VerticalAlignment.Center;
        AddChild(Row(8).With(doing, FollowButton(Hud, p)));
        Live(() => doing.Text = ours ? Now(p) : Theirs(p));
        if (!ours) return;

        var rows = new VBoxContainer();
        rows.AddThemeConstantOverride("separation", 6);
        AddChild(rows);

        var carried = Row(6);
        var good = new IconView(Icons.Symbol("mata"), 28);
        var what = Style.Text("");
        rows.AddChild(Line("Bär", carried.With(good, what)));
        Live(() =>
        {
            bool any = p.Carrying >= 0 && p.CarryingCount > 0;
            good.Visible = any;
            if (any) good.Path = Icons.Good(Hud.Data, p.Carrying);
            what.Text = any ? NarratorLines.Capital(PersonTexts.Goods(Hud.Data, p.Carrying, p.CarryingCount)) : "Ingenting";
            what.AddThemeColorOverride("font_color", any ? Style.Ink : Style.Faded);
        });

        var mood = new Meter("gron");
        var percent = Style.Text("");
        percent.CustomMinimumSize = new Vector2(30, 0);
        percent.HorizontalAlignment = HorizontalAlignment.Right;
        var moodLine = Line("Humör", Row(6).Fill().With(mood, percent));
        Hud.Card.Explain(moodLine, c => c.Title("Humör").Line("Sjunker hela tiden. Mat höjer det. " + PersonTexts.AtZero(p.Unit < 0 ? null : Hud.Data.Units[p.Unit])));
        rows.AddChild(moodLine);
        Live(() =>
        {
            int now = Hud.MoodPercent(new[] { p });
            mood.SetMood(now);
            percent.Text = now.ToString();
        });

        if (p.Unit < 0)
        {
            var hunger = Style.Text("");
            rows.AddChild(Line("Hunger", hunger));
            Live(() =>
            {
                int? left = PersonTexts.MinutesToHunger(State, p);
                hunger.Text = left switch { null => "Sover", 0 => "Hungrig nu", 1 => "Om en minut", _ => $"Om {NarratorLines.Word(left.Value)} minuter" };
                hunger.AddThemeColorOverride("font_color", left == 0 ? Style.Red : Style.Ink);
            });
        }

        // Det gott att äta och dricka ger. Raden finns bara medan det verkar.
        var bonus = Style.Wrapped(Style.Text("", Style.SmallSize, Style.Green), Hud.InnerWidth - 8);
        rows.AddChild(bonus);
        Live(() =>
        {
            bonus.Text = Bonuses(p);
            bonus.Visible = bonus.Text != "";
        });

        if (p.Group >= 0) rows.AddChild(Line("Grupp", ToGroup(p)));
        if (p.Role == PersonRole.Worker) rows.AddChild(Line("Arbetar", ToHouse(PersonTexts.Workplace(State, p), "Inget hus än")));
        if (PersonTexts.SleepsInBed(State, p) || p.Unit >= 0 && Hud.Data.Units[p.Unit].Hero)
            rows.AddChild(Line("Bor", ToHouse(PersonTexts.Home(State, p), "Ingen egen säng")));
    }

    private void AddHeader(Person p)
    {
        string called = Hud.NameOf(p);
        var name = Style.Title(called).Fill();
        name.ClipText = true;
        BuildingPage.FitName(name, called, Hud.InnerWidth - 56 - 6 - 32 - 6);
        var trade = Style.Small("").Fill();
        trade.ClipText = true;
        trade.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        Live(() => trade.Text = PersonTexts.Trade(State, p));
        var texts = new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter }.Fill();
        texts.AddThemeConstantOverride("separation", 0);
        AddChild(Row(6).With(Hud.World.Portrait(p, 56), texts.With(name, trade), CloseButton()));
    }

    /// <summary>Kikaren: kameran följer personen tills man flyttar kartan själv.</summary>
    public static IconButton FollowButton(Hud hud, Person p)
    {
        var b = new IconButton(Icons.Symbol("folj"), Phone.Tall(44), Style.BigButton) { IconSize = Tablet.IsOn ? 22 : 32, Caption = Tablet.IsOn ? "Följ" : "", SizeFlagsVertical = SizeFlags.ShrinkCenter };
        b.OnPress(() => hud.Follow(hud.Followed == p ? null : p));
        hud.Card.Explain(b, c => c.Title("Följ med kameran").Line("Tills du flyttar kartan själv."));
        b.TreeEntered += () => b.SetChosen(hud.Followed == p);
        hud.FollowChanged += Show;
        b.TreeExiting += () => hud.FollowChanged -= Show;
        return b;

        void Show() => b.SetChosen(hud.Followed == p);
    }

    private IconButton CloseButton()
    {
        var close = new IconButton(Icons.Symbol("stang"), Phone.Tall(32)) { IconSize = 20, SizeFlagsVertical = SizeFlags.ShrinkBegin };
        close.OnPress(Hud.CloseBuilding);
        Hud.Card.Explain(close, c => c.Title("Stäng (Esc)"));
        return close;
    }

    private static HBoxContainer Line(string about, Control value)
    {
        var word = Style.Small(about);
        word.CustomMinimumSize = new Vector2(Words, 0);
        word.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var row = Row(4);
        row.CustomMinimumSize = new Vector2(0, 30);
        row.MouseFilter = MouseFilterEnum.Stop;
        value.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        return row.With(word, value.Fill());
    }

    /// <summary>Huset som en knapp: ett klick öppnar det, och flyttar kameran dit om det inte syns.</summary>
    private Control ToHouse(Building? house, string none)
    {
        if (house is null) return Style.Text(none, color: Style.Faded);
        return Named(Icons.House(house.Def, Hud.Faction) is { } path ? new IconView(path, 28) : null, house.Def.Name, () =>
        {
            Hud.SelectBuilding(house.Id);
            var middle = new Vector2(house.Origin.X + house.Def.Width / 2f, house.Origin.Y + house.Def.Height / 2f) * WorldView.Tile;
            if (!Hud.Sees(middle)) Hud.LookAt(middle);
        });
    }

    private Control ToGroup(Person p)
    {
        var unit = Hud.Data.Units[p.Unit];
        int count = State.Groups[p.Group].Members.Count;
        return Named(Icons.Unit(Hud.Data, unit, Hud.Faction, 30), count > 1 ? $"{count} man" : "Ensam", () => Hud.SelectPerson(p.Id));
    }

    private static Button Named(Control? picture, string name, Action press)
    {
        var b = new Button { CustomMinimumSize = new Vector2(0, Phone.Tall(38)), FocusMode = FocusModeEnum.None };
        b.OnPress(press);
        var row = Row(6);
        row.MouseFilter = MouseFilterEnum.Ignore;
        row.SetAnchorsPreset(LayoutPreset.FullRect);
        (row.OffsetLeft, row.OffsetRight, row.OffsetBottom) = (6, -4, -3);
        if (picture is not null) row.AddChild(picture);
        var text = Style.Text(name).Fill();
        text.ClipText = true;
        b.AddChild(row.With(text));
        return b;
    }

    /// <summary>En soldat gör det gruppen gör.</summary>
    private string Now(Person p) => PersonTexts.Odd(State, p) ?? (p.Group >= 0 ? GroupStatus.Of(Hud, State.Groups[p.Group]).Text : PersonTexts.Doing(State, p));

    /// <summary>Grannens folk säger inte vad de håller på med. Det syns.</summary>
    private string Theirs(Person p)
    {
        string farm = Hud.NameOf(p.Owner) ?? Catalog.Name(State.Players[p.Owner].Faction);
        if (p.Group < 0) return $"Hör till {farm}. Vad som är på gång där får man titta efter.";
        int count = State.Groups[p.Group].Members.Count;
        return count > 1 ? $"Hör till {farm}. De är {NarratorLines.Word(count)} i gruppen." : $"Hör till {farm}. Ensam i sin grupp.";
    }

    private static string Bonuses(Person p)
    {
        var now = new List<string>();
        if (p.SpeedBonusTicks > 0) now.Add("går fortare");
        if (p.WorkBonusTicks > 0) now.Add("arbetar fortare");
        if (p.AttackBonusTicks > 0 && p.Unit >= 0) now.Add("slår hårdare");
        if (now.Count == 0) return "";
        string all = now.Count == 1 ? now[0] : string.Join(", ", now.SkipLast(1)) + " och " + now[^1];
        return $"Har fått något gott: {all}.";
    }
}
