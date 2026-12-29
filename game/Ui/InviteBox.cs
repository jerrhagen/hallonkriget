using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Net;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Bjud in, i värdens lobby: om vägen in genom routern är öppen, knappen som kopierar inbjudan, och adresserna för den som
/// hellre läser upp en. Frågetecknet visar vad man gör när vägen är stängd (InviteHelp).
/// </summary>
public partial class InviteBox : VBoxContainer
{
    private static readonly float Wide = Phone.IsOn ? 560 : 290;

    private readonly int _port;
    private readonly Action _help;
    private Label? _copied;
    private double _shown;

    /// <summary>Adressen utifrån som värden själv har skrivit in, när routern inte svarar.</summary>
    public static string TypedAddress { get; set; } = "";

    public InviteBox(int port, Action help)
    {
        (_port, _help) = (port, help);
        AddThemeConstantOverride("separation", 8);
    }

    public override void _Ready() => Build();

    /// <summary>Adressen utifrån, från routern eller från värden själv. Tom om ingen vet den.</summary>
    public static string Outside => TypedAddress != "" ? TypedAddress : NetGame.Router is { Answer: RouterPort.Reply.Open } router ? router.Address : "";

    /// <summary>Raden att klistra in i chatten: alla adresser som går att nå värden på. Utan någon är den tom.</summary>
    public static string Invitation(int port)
    {
        var own = OwnAddresses.Find();
        var all = new List<string> { Outside };
        all.AddRange(own.Where(o => o.Network is OwnAddresses.Network.Internet or OwnAddresses.Network.Tailscale or OwnAddresses.Network.ZeroTier).Select(o => o.Address).Take(2));
        all.AddRange(own.Where(o => o.Network == OwnAddresses.Network.Home).Select(o => o.Address).Take(2));
        string code = Invite.Write(all.Where(a => a != ""), port);
        return code == "" ? "" : $"Hallonkriget: {code}";
    }

    private void Build()
    {
        this.Clear();
        var own = OwnAddresses.Find();
        bool privately = own.Any(o => o.Network is OwnAddresses.Network.Tailscale or OwnAddresses.Network.ZeroTier);
        var router = NetGame.Router?.Answer ?? RouterPort.Reply.Silent;
        // Datorn sitter direkt på internet: ingen router i vägen.
        bool direct = own.Any(o => o.Network == OwnAddresses.Network.Internet);
        bool open = router == RouterPort.Reply.Open || direct;
        string private_ = own.FirstOrDefault(o => o.Network is OwnAddresses.Network.Tailscale or OwnAddresses.Network.ZeroTier).Label;
        var (text, color) = (router, open, TypedAddress != "", privately) switch
        {
            (_, true, _, _) => ("Vägen in är öppen. Skicka inbjudan till de andra.", Style.Green),
            (RouterPort.Reply.Asking, _, _, _) => ("Ber routern släppa in de andra …", Style.Faded),
            (_, _, true, _) => ("Inbjudan har din adress utifrån. Den fungerar om porten är öppen i routern.", Style.Ink),
            (_, _, _, true) => ($"Inbjudan fungerar för den som är med i samma {private_}.", Style.Green),
            (RouterPort.Reply.Shared, _, _, _) => ("Det sitter en router till utanför din, oftast leverantörens. Inbjudan fungerar bara hemma hos dig.", Style.Red),
            (RouterPort.Reply.Refused, _, _, _) => ("Routern sa nej. Inbjudan fungerar bara hemma hos dig.", Style.Red),
            _ => ("Routern svarade inte. Inbjudan fungerar bara hemma hos dig.", Style.Red),
        };
        var top = new HBoxContainer();
        top.AddChild(Style.Heading("Bjud in").Fill());
        // Går det bra behöver ingen hjälpen, men den ska gå att hitta.
        var help = MenuParts.Button(color == Style.Red ? "Vad gör jag?" : "Hjälp");
        help.CustomMinimumSize = new Vector2(color == Style.Red ? 118 : 74, Phone.Tall(30));
        this.With(top.With(help.OnPress(_help)), Style.Wrapped(Style.Text(text, Style.SmallSize, color), Wide));

        if (Tablet.IsOn) AddChild(Style.Wrapped(Style.Small("En surfplatta eller telefon i samma hem behöver ingen inbjudan: den ser din match under Flera spelare."), Wide));

        string invitation = Invitation(_port);
        var copy = MenuParts.Button("Kopiera inbjudan", Phone.Tall(38));
        copy.Disabled = invitation == "" || router == RouterPort.Reply.Asking;
        AddChild(copy.OnPress(() => Copy(InviteBox.Invitation(_port), "Kopierad. Klistra in den i er chatt.")));

        // Adresserna var för sig, för den som sitter bredvid eller i telefon.
        string outside = Outside;
        if (outside != "") Address("Utifrån", outside);
        foreach (var o in own.Where(o => o.Network != OwnAddresses.Network.Home || outside == "" || own.Count == 1).Take(2)) Address(o.Label, o.Address);
        AddChild(_copied = Style.Small(""));
        _copied.Visible = false;
    }

    private void Address(string label, string address)
    {
        string whole = new Place(address, _port).ToString();
        var row = new HBoxContainer();
        var name = Style.Small(label);
        name.CustomMinimumSize = new Vector2(92, 0);
        var copy = MenuParts.Button("Kopiera");
        copy.CustomMinimumSize = new Vector2(76, Phone.Tall(28));
        copy.AddThemeFontSizeOverride("font_size", Style.SmallSize);
        AddChild(row.With(name, Style.Text(whole).Fill(), copy.OnPress(() => Copy(whole, "Adressen är kopierad."))));
    }

    private void Copy(string text, string said)
    {
        DisplayServer.ClipboardSet(text);
        _copied!.Text = said;
        _copied.Visible = true;
        _shown = 6;
    }

    public override void _Process(double delta)
    {
        if (_shown > 0 && (_shown -= delta) <= 0 && _copied is not null) _copied.Visible = false;
        if (NetGame.Router is not { Changed: true } router) return;
        router.Changed = false;
        Build();
    }
}

/// <summary>
/// Vad värden gör när vägen in är stängd, i den ordning det är värt att prova. Visas i stället för bordet i lobbyn, så att ingen
/// behöver lämna den.
/// </summary>
public partial class InviteHelp : VBoxContainer
{
    private static readonly float Wide = Phone.IsOn ? 560 : 580;

    public InviteHelp(int port, Action close)
    {
        AddThemeConstantOverride("separation", 10);
        var top = new HBoxContainer();
        var back = MenuParts.Button("Tillbaka");
        back.CustomMinimumSize = new Vector2(100, Phone.Tall(32));
        this.With(top.With(Style.Heading("När de andra inte kommer in").Fill(), back.OnPress(close)));

        void Step(string title, string text) => this.With(Style.Text(title), Style.Wrapped(Style.Small(text), Wide));
        string home = OwnAddresses.Find().FirstOrDefault(o => o.Network == OwnAddresses.Network.Home).Address ?? "datorns adress";
        Step("1. Låt någon annan vara värd", "Det räcker att en av er har en router som släpper in. Prova det först.");
        Step("2. Använd ett privat nät", "Tailscale och ZeroTier är gratis program som får era datorer att tro att de står i samma hem. Alla installerar samma, och ni går med i samma nät. Kopiera sedan en ny inbjudan här. Det fungerar också när bredbandsleverantören är den som stänger.");
        Step("3. Öppna porten själv", $"Logga in på routern, oftast 192.168.1.1 eller 192.168.0.1 i webbläsaren. Leta efter Port forwarding eller Portvidarebefordran och lägg till port {port}, UDP, till {home}. Slå på UPnP om det finns, så sköter spelet det nästa gång.");
        this.With(Style.Wrapped(Style.Text("Skriv sedan din adress utifrån här, så kommer den med i inbjudan. Den står i routern som WAN eller extern IP.", Style.SmallSize, Style.Faded), Wide));
        var field = new LineEdit { Text = InviteBox.TypedAddress, PlaceholderText = "till exempel 81.224.13.7", MaxLength = 40, CustomMinimumSize = new Vector2(240, Phone.Tall(34)) };
        var note = Style.Small("");
        void Check()
        {
            string address = Invite.ReadAddress(field.Text).Address;
            var kind = Addresses.KindOf(address);
            bool number = System.Net.IPAddress.TryParse(address, out var ip) && ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && address.Count(c => c == '.') == 3;
            InviteBox.TypedAddress = number && kind == AddressKind.Public ? address : "";
            note.Text = field.Text.Trim() == "" ? "" : !number ? "Fyra tal med punkter emellan." : kind switch
            {
                AddressKind.Public => "Den är med i inbjudan nu.",
                AddressKind.Shared => "Den delar du med andra kunder hos din leverantör. Då hjälper det inte att öppna porten: gör 1 eller 2.",
                _ => "Den gäller bara hemma hos dig. Det ska vara den utifrån.",
            };
        }
        field.TextChanged += _ => Check();
        Check();
        note.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        this.With(new HBoxContainer().With(field, Style.Wrapped(note, Wide - 260)));
    }
}
