using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.Net;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Raden överst: veckodag och klocka, paus och hastighet, folket och sängarna, loggen, Gårdsboken och menyn. På en telefon har pausen och
/// den dubbla farten var sin knapp som man trycker av och på, och loggen och Gårdsboken ligger i menyn.
/// </summary>
public partial class TopBar : PanelContainer
{
    private readonly Hud _hud;
    private readonly GameMenu _menu;
    private readonly NewsPanel _news;
    // På en surfplatta är knapparna en dryg centimeter ihop med luften: paus är det man trycker på i brådska.
    private static readonly float Key = Tablet.IsOn ? 43 : 32, Picture = Tablet.IsOn ? 31 : 24, Sign = Tablet.IsOn ? 26 : 20;
    private static readonly int Between = Tablet.IsOn ? 7 : 2;
    private readonly IconButton _log = new(Icons.Symbol("tidning"), Key) { IconSize = Picture };
    private readonly Dictionary<int, IconButton> _speeds = new();
    private readonly HBoxContainer _speedRow = new(), _folk = new() { MouseFilter = MouseFilterEnum.Stop };

    /// <summary>Så bred är raden på en telefon med folket och sängarna i. Får den inte plats bredvid lådan går de undan.</summary>
    private const float WideOnPhone = 460;
    private readonly Label _clock = Style.Text("");
    private readonly IconCount _people = new(Icons.Symbol("folk_torpet"), 28), _beds = new(Icons.Symbol("sang"), 28);

    public TopBar(Hud hud, GameMenu menu, NewsPanel news)
    {
        _hud = hud;
        _menu = menu;
        _news = news;
    }

    public override void _Ready()
    {
        // Raden är smal, så ramen får mindre luft innanför än panelen.
        var box = Style.Nine("panel");
        box.ContentMarginTop = box.ContentMarginBottom = 12;
        box.ContentMarginLeft = box.ContentMarginRight = Tablet.IsOn ? 16 : 20;
        AddThemeStyleboxOverride("panel", box);

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", Tablet.IsOn ? 14 : 20);
        AddChild(row);

        _clock.CustomMinimumSize = new Vector2(108, 0);
        row.AddChild(_clock);

        var speeds = _speedRow;
        speeds.AddThemeConstantOverride("separation", Between);
        foreach (var (speed, symbol, name) in new[] { (0, "paus", Tablet.Say("Paus (mellanslag)", "Paus")), (1, "hastighet_1", Tablet.Say("Vanlig fart (F)", "Vanlig fart")), (2, "hastighet_2", Tablet.Say("Dubbel fart (F)", "Dubbel fart")) })
        {
            if (Phone.IsOn && speed == 1) continue;
            var b = new IconButton(Icons.Symbol(symbol), Key) { IconSize = Sign, KeyName = speed == 2 ? nameof(Godot.Key.F) : "" };
            // Mot andra gäller pausen alla, och det finns bara en fart.
            b.OnPress(() =>
            {
                if (_hud.Match.IsNetwork) _hud.TogglePause();
                // Knappen är nere så länge den gäller, och ett tryck till är vanlig fart.
                else _hud.Match.Speed = Phone.IsOn && _hud.Match.Speed == speed ? 1 : speed;
            });
            // Efter ett finger står rutan kvar en stund, och här låg den över lappen som säger hur man fortsätter.
            if (!Tablet.IsOn || _hud.Match.IsNetwork) _hud.Card.Explain(b, c => { c.Title(name); if (_hud.Match.IsNetwork) c.Line("Gäller alla. Vem som helst kan pausa, och sätta igång spelet igen."); });
            _speeds[speed] = b;
            speeds.AddChild(b);
        }
        row.AddChild(speeds);

        var folk = _folk;
        folk.AddThemeConstantOverride("separation", 12);
        folk.With(_people, _beds);
        _people.Icon.Path = Icons.Symbol("folk", _hud.Faction);
        // På ett slagfält är det de som är kvar på fältet: våra, och bredvid dem fiendens, om de syns.
        if (_hud.IsField) _beds.Icon.Path = Icons.Symbol("folk", _hud.State.Players.First(p => _hud.State.AreEnemies(p.Id, _hud.Me)).Faction);
        row.AddChild(folk);
        _hud.Card.Explain(folk, c =>
        {
            if (_hud.IsField)
            {
                c.Title("Kvar på fältet").Line($"Vi är {Field.Left(_hud.State, _hud.Me, true)}.");
                if (_beds.Visible) c.Line($"Fienden är {Field.Left(_hud.State, _hud.Me, false)}.");
                return;
            }
            int people = _hud.State.Population(_hud.Me), beds = _hud.State.Beds(_hud.Me);
            c.Title("Folk och sängar").Line(people >= beds
                ? $"{people} i folket och {beds} sängar. Alla får bo kvar, men ingen ny kan utbildas förrän det finns en ledig säng. En bod har tio."
                : $"{people} i folket och {beds} sängar. {beds - people} till kan utbildas.");
        });

        var menu = new IconButton(Icons.Symbol("meny"), Key) { IconSize = Sign };
        menu.OnPress(_menu.Open);
        _hud.Card.Explain(menu, c => c.Title("Meny (Esc)"));
        var book = new IconButton(Icons.Symbol("bok"), Key) { IconSize = Picture };
        book.OnPress(() => _menu.OpenBook(null));
        _hud.Card.Explain(book, c => c.Title("Gårdsboken (B)").Line("Peka på ett hus, en vara eller en soldat och tryck B, så slås sidan upp."));
        _log.OnPress(() =>
        {
            _news.Toggle();
            // Knappens ruta låg annars över listan som just kom fram.
            if (_news.Visible) _hud.Card.PutAway();
        });
        _hud.Card.Explain(_log, c => c.Title("Vad som har hänt"));
        var right = new HBoxContainer();
        right.AddThemeConstantOverride("separation", Between);
        row.AddChild(right.With(_log, book, menu));
        if (Phone.IsOn) _log.Visible = book.Visible = false;
    }

    public void Refresh()
    {
        _log.SetChosen(_news.Visible);
        _clock.Text = Catalog.Clock(_hud.State.Clock);
        // Klockan är röd när den står still, så att den som har råkat pausa ser det.
        _clock.AddThemeColorOverride("font_color", (_hud.Match is NetMatch waits ? waits.Paused : _hud.Match.Speed == 0) ? Style.Red : Style.Ink);
        foreach (var (speed, b) in _speeds)
        {
            // I en repris finns farterna i raden längst ner.
            b.Visible = !_hud.IsReplay && (!_hud.Match.IsNetwork || speed == 0);
            b.SetChosen(_hud.Match is NetMatch net ? net.Paused : _hud.Match.Speed == speed);
        }
        if (Phone.IsOn)
        {
            // Storleken går att byta mitt i en match, och med Liten behövs det fler enheter till ett finger.
            PhoneSheet.Enlarge(this);
            _folk.Visible = GetViewportRect().Size.X - Phone.Right - Position.X >= WideOnPhone;
            // En rad som har blivit smalare krymper inte av sig själv, och på en telefon ligger lappen om snåret bredvid.
            if (Size.X > GetCombinedMinimumSize().X) Size = Vector2.Zero;
        }
        if (_hud.IsField)
        {
            _people.Set(Field.Left(_hud.State, _hud.Me, true).ToString());
            _beds.Set(Field.Left(_hud.State, _hud.Me, false).ToString());
            _beds.Visible = !_hud.Eyes.IsOn;
            return;
        }
        int people = _hud.State.Population(_hud.Me), beds = _hud.State.Beds(_hud.Me);
        _people.Set(people.ToString());
        // Rött först när det hindrar något: fler än sängarna, eller fullt medan någon väntar i Lillstugans kö.
        _beds.Set(beds.ToString(), people > beds || people == beds && SomeoneWaitsForABed() ? Style.Red : Style.Ink);
    }

    private bool SomeoneWaitsForABed()
    {
        foreach (var b in _hud.State.Buildings)
            if (b.Owner == _hud.Me && b.Def.School is not null && b.TrainingQueue.Count > 0) return true;
        return false;
    }
}
