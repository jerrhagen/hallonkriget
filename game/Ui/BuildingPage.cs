using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Ett valt hus: namnet, arbetaren och vad som görs just nu överst, sedan det som är eget för huset
/// (recept, byten, utbildning, utrustning) och sist lagren med spärrar. Vid mätaren sitter prioriteten och
/// rivknappen, som frågar en gång innan den river.
/// </summary>
public partial class BuildingPage : Page
{
    private static float LineHeight => Phone.Tall(34);

    /// <summary>Ikonerna i logens tabell, där en rad kan ha fem.</summary>
    private const float UnitIcon = 26;

    /// <summary>Fler varor än så här visas som ett rutnät utan namn.</summary>
    private static readonly int MostLines = Phone.IsOn ? 1 : 4;

    /// <summary>Huset som rivs vid nästa klick på rivknappen, eller -1.</summary>
    private int _asked = -1;

    /// <summary>Klicken i ett förråd gäller det som lämnas ut, inte det som tas emot.</summary>
    private bool _locksOut;

    public BuildingPage(Hud hud) : base(hud)
    {
    }

    public void AskToDemolish() => _asked = Hud.SelectedBuilding;

    /// <summary>Frågan gäller så länge panelen är öppen. Annars rev ett enda klick huset nästa gång det valdes.</summary>
    public void ForgetQuestion() => _asked = -1;

    private Building Selected => Hud.State.Buildings[Hud.SelectedBuilding];
    private GameData Data => Hud.Data;

    protected override string Shape()
    {
        var b = Selected;
        string stock = b.Stage == BuildingStage.Demolishing ? string.Join(",", Stored(b)) : b.Def.IsStorage && b.Owner == Hud.Me
            ? string.Join(",", Enumerable.Range(0, Data.Goods.Count).Where(g => Hud.IsAround(g) || b.OutputCount(g) > 0 || Hud.Waiting.IsBlocked(b, g) || Hud.Waiting.IsHeld(b, g))) : "";
        return $"{b.Id}/{b.Stage}/{b.IsTaken}/{b.WorkerId >= 0}/{Awaited(b)?.Id}/{stock}/{Tablet.Fingers}";
    }

    private IEnumerable<int> Stored(Building b)
    {
        for (int g = 0; g < Data.Goods.Count; g++)
            if (b.OutputCount(g) > 0) yield return g;
    }

    protected override void Build()
    {
        var b = Selected;
        AddHeader(b);
        bool ours = Hud.State.AreTeammates(b.Owner, Hud.Me);
        if (ours && b.Def.IsStorage && b.Stage == BuildingStage.Done && !b.IsTaken) AddContents(b);
        else if (b.Owner != Hud.Me) AddNeighbours(b);
        if (b.Owner != Hud.Me || b.IsTaken || b.Stage == BuildingStage.Ruined) return;
        if (b.Stage == BuildingStage.Construction)
        {
            AddMaterials(b);
        }
        else if (b.Stage == BuildingStage.Demolishing)
        {
            AddLeft(b);
        }
        else if (b.Def.IsStorage)
        {
            AddStorage(b);
        }
        else if (b.Def.School is not null)
        {
            var school = new SchoolView(Hud, b);
            AddChild(school);
            Live(school.Refresh);
        }
        else if (b.Def.Barracks)
        {
            AddUnits(b);
        }
        else
        {
            if (b.Def.IsTrade) AddTrades(b);
            else
            {
                AddRecipe(b);
                if (Products(b).Count() > 1) AddRecipes(b);
            }
            AddStock(b);
        }
    }

    // ---- Överst ----

    private void AddHeader(Building b)
    {
        bool hasFigure = b.Owner == Hud.Me && b.Stage == BuildingStage.Done && Worker(b) is not null;
        var close = new IconButton(Icons.Symbol("stang"), Phone.Tall(32)) { IconSize = 20, SizeFlagsVertical = SizeFlags.ShrinkBegin };
        close.OnPress(Hud.CloseBuilding);
        Hud.Card.Explain(close, c => c.Title("Stäng (Esc)"));
        var name = Style.Title(b.Def.Name).Fill();
        name.ClipText = true;
        FitName(name, b.Def.Name, Hud.InnerWidth - Phone.Tall(32) - 6 - (hasFigure ? 48 : 0));
        var status = Style.Small("");
        // En text får aldrig göra panelen bredare.
        status.ClipText = true;
        var texts = new VBoxContainer().Fill();
        texts.AddThemeConstantOverride("separation", 0);
        var header = Row(6);
        if (hasFigure && Worker(b) is { } profession)
        {
            // Den som arbetar här. Ett klick visar vem det är.
            var figure = new DollIcon(Icons.Figure(profession, Hud.Faction), 42) { MouseFilter = MouseFilterEnum.Stop };
            figure.GuiInput += e =>
            {
                if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } && (Awaited(b)?.Id ?? b.WorkerId) is >= 0 and var id) Hud.SelectPerson(id);
            };
            Hud.Card.Explain(figure, c =>
            {
                if ((Awaited(b) ?? Hud.State.People.FirstOrDefault(p => p.Id == b.WorkerId)) is { } who) c.Title(Hud.NameOf(who)).Line($"{profession.Name}. {PersonTexts.Doing(Hud.State, who)}");
                else c.Title(profession.Name).Line("Ingen arbetar här än.");
            });
            header.AddChild(figure);
            Live(() =>
            {
                figure.Modulate = new Color(1, 1, 1, b.HasWorker ? 1 : Style.Dim);
                figure.MouseDefaultCursorShape = b.WorkerId >= 0 || Awaited(b) is not null ? CursorShape.PointingHand : CursorShape.Arrow;
            });
        }
        header.With(texts.With(name, status));
        // Logen har ingen mätare. Knapparna står då här uppe, så att alla enheterna får plats.
        if (b.Def.Barracks && b.Owner == Hud.Me && !b.IsTaken && b.Stage == BuildingStage.Done)
        {
            var buttons = Row(3).With(PriorityButton(b), DemolishButton(b));
            foreach (var button in buttons.GetChildren().OfType<Control>()) button.SizeFlagsVertical = SizeFlags.ShrinkBegin;
            if (Tablet.IsOn)
            {
                // Knapparna är bredare där, så raden bredvid dem får brytas i två i stället för att klippas.
                status.ClipText = false;
                Style.Wrapped(status, Hud.InnerWidth - Phone.Tall(32) - 2 * 48 - 3 - 2 * 6);
            }
            AddChild(header.With(buttons, close));
            Live(() => status.Text = Status(b).Text);
            Live(() => status.AddThemeColorOverride("font_color", Status(b).Color));
            return;
        }
        AddChild(header.With(close));

        // Hos Lanthandeln ligger raden om varför nedanför prislistan. Den som pekar här får den genast.
        if (b.Owner == Hud.Me && b.Def.IsTrade)
        {
            Hud.Card.Explain(status, c => c.Title(Status(b).Text).Line(Why(b)));
            Live(() => status.MouseFilter = Why(b).Length > 0 ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore);
        }

        // Bara när den visas: en nod som aldrig läggs ut blir kvar i minnet.
        Meter? meter = null;
        if (b.Owner == Hud.Me && !b.IsTaken)
        {
            var row = Row(3);
            // Lillstugans mätare står under kön, och här står kaffet och verktygen i stället, så att alla yrken får plats under.
            bool school = b.Stage == BuildingStage.Done && b.Def.School is not null;
            Control first = school ? InputGrid(b, InputsOf(b)) : meter = new Meter("gul");
            row.With(Row(0).Fill().With(first), new Control { CustomMinimumSize = new Vector2(4, 0) });
            if (b.Stage == BuildingStage.Done && b.WorkerId < 0 && Awaited(b) is null && Worker(b) is { } missing) row.AddChild(TrainButton(b, missing));
            if (b.Stage != BuildingStage.Demolishing)
            {
                // Ett hus som inget bärs till har ingen nytta av prioriteten.
                if (b.Stage == BuildingStage.Construction || (!b.Def.IsStorage && Catalog.Inputs(Data, b, Hud.Faction).Count > 0)) row.AddChild(PriorityButton(b));
                if (b.Def.Buildable) row.AddChild(DemolishButton(b));
            }
            AddChild(row);
        }
        Live(() =>
        {
            var (text, color) = Status(b);
            status.Text = text;
            status.AddThemeColorOverride("font_color", color);
            if (meter is null) return;
            var (percent, kind) = Progress(b);
            meter.Visible = percent >= 0;
            meter.SetColor(kind);
            meter.Value = percent;
        });
    }

    /// <summary>Knapparna under husets namn. På en platta är de större och har namnet på sig, för där går det inte att peka för att få veta.</summary>
    private static IconButton HeadButton(string symbol, string name = "", Faction? faction = null)
    {
        string? icon = faction is { } side ? Icons.Symbol(symbol, side) : Icons.Symbol(symbol);
        return Tablet.IsOn ? new IconButton(icon, 48, Style.BigButton) { IconSize = 27, Caption = name } : new IconButton(icon, 32) { IconSize = 24 };
    }

    /// <summary>
    /// Staplarna: låg, vanlig eller hög. De är bleka så länge huset har sin egen prioritet och fyllda när spelaren
    /// har valt. Det första klicket ger hög, och sedan låg, vanlig och hög igen.
    /// </summary>
    private IconButton PriorityButton(Building b)
    {
        var button = HeadButton("prioritet_2");
        button.OnPress(() => Hud.Submit(CommandType.SetPriority, b.Id,
            Hud.Waiting.IsPriorityChosen(b) ? ((int)Hud.Waiting.PriorityOf(b) + 1) % 3 : (int)Priority.High));
        Live(() =>
        {
            button.Path = Icons.Symbol($"prioritet_{(int)Hud.Waiting.PriorityOf(b) + 1}");
            button.Dim = !Hud.Waiting.IsPriorityChosen(b);
            if (Tablet.IsOn) button.Caption = Hud.Waiting.PriorityOf(b) switch { Priority.Low => "Låg", Priority.High => "Hög", _ => "Vanlig" };
        });
        Hud.Card.Explain(button, c =>
        {
            var (title, line) = Hud.Waiting.PriorityOf(b) switch
            {
                Priority.High when !Hud.Waiting.IsPriorityChosen(b) && b.Def.School is not null =>
                    ("Hög från början", "Kaffet och verktyget till nästa elev bärs hit före byggena, och resten efter dem. Klicka, så går allt hit först."),
                Priority.High when !Hud.Waiting.IsPriorityChosen(b) => ("Hög från början", "Bärarna går hit före andra hus, men efter byggena. Klicka, så går huset före dem också."),
                Priority.High => ("Hög prioritet", "Bärarna går hit först. Klicka för låg."),
                Priority.Low => ("Låg prioritet", "Bärarna går hit när inget annat väntar. Klicka för vanlig."),
                _ => ("Vanlig prioritet", "Bärarna går hit i tur och ordning. Klicka för hög."),
            };
            c.Title(title).Line(c.IsHeld ? line.Split(" Klicka")[0] : line);
            foreach (var (level, name) in new[] { (Priority.Low, "Låg"), (Priority.Normal, "Vanlig"), (Priority.High, "Hög") })
                c.Do(name, () => Hud.Submit(CommandType.SetPriority, b.Id, (int)level), !(Hud.Waiting.IsPriorityChosen(b) && Hud.Waiting.PriorityOf(b) == level));
        });
        return button;
    }

    /// <summary>Första klicket frågar och det andra river. Frågan glöms när musen lämnar knappen.</summary>
    private IconButton DemolishButton(Building b)
    {
        var button = HeadButton("riv", "Riv");
        button.OnPress(() =>
        {
            if (_asked == b.Id) Hud.Submit(CommandType.Demolish, b.Id);
            _asked = _asked == b.Id ? -1 : b.Id;
            Hud.RefreshSoon();
        });
        button.MouseExited += () => _asked = -1;
        Live(() =>
        {
            button.SetChosen(_asked == b.Id);
            button.Disabled = Hud.Waiting.IsDemolishing(b) || !Hud.State.CanDemolish(Hud.Me, b);
        });
        Hud.Card.Explain(button, c =>
        {
            if (_asked == b.Id) c.Title($"Riv {b.Def.Name.ToLowerInvariant()}?").Line("Klicka en gång till.", Style.Red);
            else c.Title("Riv").Line(b.Stage == BuildingStage.Construction || b.Def.IsWall ? "Försvinner genast. Materialet kommer inte tillbaka."
                : "Tar en halv minut. Bärarna hinner hämta en del av det som ligger här. Materialet kommer inte tillbaka.");
        });
        return button;
    }

    /// <summary>De längsta namnen får lite mindre text i stället för att huggas av.</summary>
    public static void FitName(Label label, string name, float room)
    {
        int size = Style.TitleSize;
        while (size > Style.TextSize && Style.FontOf(Style.Head).GetStringSize(name, HorizontalAlignment.Left, -1, size).X > room) size--;
        label.AddThemeFontSizeOverride("font_size", size);
    }

    /// <summary>Saknas arbetaren går det att ställa en i kön direkt härifrån, tills huset har en elev på väg. Står två bagarstugor tomma behövs två.</summary>
    private IconButton TrainButton(Building b, ProfessionDef missing)
    {
        var train = HeadButton("utbilda", "Utbilda", Hud.Faction);
        train.OnPress(() =>
        {
            if (FreeSchool() is { } school) Hud.Submit(CommandType.Train, school.Id, missing.Index);
        });
        Live(() => train.Disabled = FreeSchool() is null || HasPupil(b));
        Hud.Card.Explain(train, c => c.Title($"Utbilda en {missing.Name.ToLowerInvariant()}")
            .Line(HasPupil(b) ? "Eleven är redan på väg."
                : FreeSchool() is null ? "Det finns ingen ledig plats i en Lillstuga."
                // Eleven går till det närmaste huset, och det är inte alltid det man tittar på.
                : Hud.MyBuildings.Any(s => Hud.Waiting.Queue(s).Contains(missing)) ? "Den som redan står i kön går till ett närmare hus. Det här behöver en till."
                : "Ställer yrket i Lillstugans kö."));
        return train;
    }

    private bool HasPupil(Building b) => Hud.Vacant().Any(v => v.House == b && v.IsComing);

    private Building? FreeSchool() => SchoolView.WithRoom(Hud, Hud.MyBuildings.Where(s => s.Def.School is not null && s.Stage == BuildingStage.Done && !s.IsTaken));

    /// <summary>"3 min", och den sista minuten "40 s". Raden under husets namn rymmer inte mer.</summary>
    private static string InShort(int ticks) => RecipeRow.Time(ticks <= 60 * GameState.TicksPerSecond ? ticks : (ticks + 60 * GameState.TicksPerSecond - 1) / (60 * GameState.TicksPerSecond) * 60 * GameState.TicksPerSecond);

    private Person? Awaited(Building b) => PersonTexts.Awaited(Hud.State, b);

    private ProfessionDef? Worker(Building b) => b.Def.Worker is { } id ? Data.Professions[Data.ProfessionIndex(id)] : null;

    /// <summary>Det som avgör en vanlig match, sagt där man pekar på grannens förråd. Annars en tom rad.</summary>
    public string Stakes(Building b) => !Hud.IsOurSide(b.Owner) && Hud.Eyes.Of(b) is { IsTaken: false, Stage: BuildingStage.Done } && b.Def.IsStorage && Hud.Mission is null ? "Den som inte har något förråd kvar, och inga soldater, har förlorat." : "";

    /// <summary>När någon av oss såg huset senast, om ingen ser det nu. Annars en tom rad.</summary>
    public string LastSeen(Building b) =>
        Hud.Eyes.Sees(b) ? "" : Hud.Eyes.Of(b).SeenAt is > 0 and var tick ? $"Vi såg det senast {SeenAt(tick)}." : "Ingen av oss har sett det sedan kriget började.";

    /// <summary>"klockan 14.10", och en annan dag "i tisdags klockan 14.10".</summary>
    private string SeenAt(int tick)
    {
        int then = Hud.State.ClockAt(tick);
        var parts = Catalog.Clock(then).Split(' ');
        string at = $"klockan {parts[1].Replace(':', '.')}";
        return GameClock.Weekday(then) == GameClock.Weekday(Hud.State.Clock) ? at : $"i {parts[0].ToLowerInvariant()}s {at}";
    }

    /// <summary>Hur det är med huset, i några ord. Rött när spelaren behöver göra något.</summary>
    public (string Text, Color Color) Status(Building b)
    {
        if (b.Owner != Hud.Me)
        {
            var seen = Hud.Eyes.Of(b);
            if (seen.IsTaken) return (seen.TakenBy == Hud.Me ? "Taget av oss" : Hud.NameOf(seen.TakenBy) is { } taker ? $"Taget av {taker}" : "Taget av en annan granne", Style.Faded);
            if (Hud.Eyes.Sees(b) && GroupStatus.SecondsLeft(Hud, b) is { } left) return ($"Tas, {GroupStatus.Seconds(left)} kvar", Style.Faded);
            string whose = Hud.Whose(b.Owner);
            if (Hud.State.AreTeammates(b.Owner, Hud.Me) && b.Def.IsStorage && b.Stage == BuildingStage.Done) return ($"{whose} förråd, {b.StoredTotal} av {b.Def.Storage}", Style.Faded);
            return (b.Def.IsStorage ? $"{whose} förråd" : whose, Style.Faded);
        }
        if (b.IsTaken) return (GameState.TicksPerSecond <= b.CaptureTicks ? "Tas tillbaka" : $"Taget av {Taker(b.TakenBy)}", Style.Red);
        if (Alarms.Threatened(Hud).Contains(b)) return ($"Tas av {Taker(b.CaptureTicks > 0 ? b.CaptureBy : b.SiegeBy)}, {GroupStatus.Seconds(GroupStatus.SecondsLeft(Hud, b) ?? 0)} kvar", Style.Red);
        if (Alarms.IsBesieged(b)) return ("Fåglar på trappan. Folket går hem", Style.Red);
        if (b.Stage == BuildingStage.Ruined) return ("Sönderslaget", Style.Red);
        if (_asked == b.Id) return (Tablet.Words("Riva? Klicka igen"), Style.Red);
        if (Hud.Waiting.IsDemolishing(b)) return ("Rivs", Style.Red);
        if (b.Stage == BuildingStage.Construction)
        {
            if (b.WorkDone < b.WorkAllowed) return ("Byggs", Style.Faded);
            var missing = b.Def.Cost.Where(c => b.MaterialNeeded(c.Good) > 0).Select(c => c.Good).ToList();
            if (missing.FirstOrDefault(g => Hud.InStorage(g) == 0, -1) is >= 0 and var gone) return ($"Slut på {Named(gone)}", Style.Red);
            return (missing.Count > 0 ? $"Väntar på {Named(missing[0])}" : "Väntar på en hantlangare", Style.Faded);
        }
        if (b.Def.IsStorage) return ($"{b.StoredTotal} av {b.Def.Storage}", b.StoredTotal >= b.Def.Storage ? Style.Red : Style.Faded);
        if (b.Def.Table > 0 && b.InputTotal > 0 && Hud.State.WaitingForSeat(b) is > 0 and var queue) return ($"Fullt vid bordet. {queue} väntar på en plats", Style.Red);
        if (b.Def.Table > 0) return ($"{b.InputTotal} av {b.Def.Table} portioner på bordet", b.InputTotal == 0 ? Style.Red : Style.Faded);
        if (b.Def.Barracks)
        {
            int recruits = Hud.Waiting.Recruits(b);
            var (away, resting) = Hud.Waiting.RecruitsAway(b);
            if (resting > 0) return ($"{recruits} inne, {resting} vilar hemma", Style.Faded);
            return (away > 0 ? $"{recruits} av {recruits + away} rekryter inne" : recruits == 1 ? "1 rekryt väntar" : $"{recruits} rekryter väntar", Style.Faded);
        }
        if (b.Def.School is not null) return (b.Training >= 0 ? "Lär upp en " + Data.Professions[b.Training].Name.ToLowerInvariant() : SchoolStatus(b), b.Training < 0 && SchoolStatus(b).StartsWith("Slut") ? Style.Red : Style.Faded);
        if (b.Def.IsWall) return (b.Damage > 0 ? "Skadad" : "Hel", Style.Faded);
        if (b.Def.MorningTrades > 0)
        {
            // Allt som står på pallen byts på en gång när bilen kommer.
            int now = Hud.State.Clock;
            bool later = GameClock.Hour(now) >= GameClock.DairyHour;
            string when = GameClock.Weekday(now) == 6 || (later && GameClock.Weekday(now) == 5) ? "på måndag" : later ? "i morgon" : "i dag";
            return ($"Hämtas {when} klockan {GameClock.DairyHour}", Style.Faded);
        }
        if (Worker(b) is not { } worker) return (b.AwayUntil > 0 ? "Hunden har sprungit hem" : b.CurrentRecipe >= 0 ? "Arbetar" : "", Style.Faded);
        string who = Catalog.Definite(worker.Name);
        // Den som har gett upp kommer tillbaka. Huset saknar ingen, och då ska det inte heller stå så.
        if (Awaited(b) is { } tired) return (tired.Job == PersonJob.Resting ? $"{(Phone.IsOn ? "Vilar hemma" : $"{who} vilar")} i {InShort(tired.Timer)}" : $"{who} går hem", Style.Faded);
        // Utkiken gör nytta ändå, så där är det inget fel.
        if (b.WorkerId < 0 && !HasPupil(b) && Hud.Eyes.Lookout(b.Def) > 0) return ($"Utkik, utan {worker.Name.ToLowerInvariant()}", Style.Faded);
        if (b.WorkerId < 0) return HasPupil(b) ? ("Väntar på sin elev", Style.Faded) : ($"Ingen {worker.Name.ToLowerInvariant()}", Style.Red);
        if (!b.HasWorker) return ($"{who} är ute", Style.Faded);
        if (b.CurrentRecipe >= 0)
        {
            return (Outside(b)?.Job switch
            {
                PersonJob.ToField => "På väg ut",
                PersonJob.FromField => "På väg hem",
                _ => $"{who} arbetar",
            }, Style.Faded);
        }
        if (Hud.State.Mission is { TradeClosed: true } && b.Def.IsTrade) return ("Stängt tills vidare", Style.Red);
        if (b.Def.ClosedSundays && GameClock.IsSunday(Hud.State.Clock)) return ("Stängt på söndagar", Style.Faded);
        if (b.Def.IsTrade && b.SelectedRecipe < 0) return Hud.Waiting.TradesInTurn(b) ? ("Inget att betala med", Style.Red) : ("Inget byte valt", Style.Red);
        // Grannens folk står i snåret, och då får ingen annan plocka där.
        if (!Hud.State.MayPickInThicket(Hud.Me) && Turns(b).Any(r => r.Gather?.Terrain == Hallonkriget.Sim.Map.Terrain.RaspberryThicket)) return ($"{Hud.Called(Hud.State.ThicketHolder)} står i snåret", Style.Red);
        // En vara som spelaren själv har spärrat kommer inte hur länge man än väntar.
        var locks = Turns(b).Select(r => r.In.FirstOrDefault(a => b.InputCount(a.Good) < a.Count && Hud.Waiting.IsBlocked(b, a.Good))).ToList();
        if (locks.Count > 0 && locks.All(a => a.Count > 0) && locks[0] is var locked)
            return ($"Spärrat: {Named(locked.Good)}", Style.Red);
        return Idle(b, who);
    }

    /// <summary>Varför varan som huset väntar på inte kommer, eller en tom rad.</summary>
    public string Why(Building b) => b.HasWorker && Standstill.Of(Hud.State, b) is { } why ? StandstillText.Of(Data, why) : "";

    private string Taker(byte player) => Hud.NameOf(player) ?? "grannen";

    private string Named(int good) => Data.Goods[good].Name.ToLowerInvariant();

    private string SchoolStatus(Building b)
    {
        if (b.TrainingQueue.Count == 0) return "Ingen i kön";
        if (Hud.State.Population(Hud.Me) >= Hud.State.Beds(Hud.Me)) return "Ingen ledig säng";
        if (b.TrainingQueue.All(p => !Hud.State.HasToolFor(b, p))) return "Slut på verktyg";
        if (b.TrainingQueue[0].Tool is >= 0 and var tool && b.InputCount(tool) == 0 && Hud.State.HasToolFor(b, b.TrainingQueue[0])) return Hud.InStorage(tool) > 0 ? "Väntar på ett verktyg" : "Slut på verktyg";
        return b.Def.School!.Pay.Any(way => way.All(a => Hud.InStorage(a.Good) >= a.Count)) ? "Väntar på kaffe" : "Slut på kaffe";
    }

    /// <summary>Samlaren eller bonden, när arbetet görs ute på kartan.</summary>
    private Person? Outside(Building b) => b.Def.WorksOutside && b.WorkerId >= 0 ? Hud.State.People.FirstOrDefault(p => p.Id == b.WorkerId) : null;

    /// <summary>
    /// Hur långt turen ut och hem har kommit. Receptets tid är hela turen, och bonden gör två turer per
    /// skörd. Vägen hem är lika lång som vägen ut.
    /// </summary>
    private static double TripTicks(Building b, Person p, out int whole)
    {
        whole = b.Def.Recipes[b.CurrentRecipe].Ticks / (b.Def.FieldWidth > 0 ? 2 : 1);
        return p.Job switch
        {
            PersonJob.ToField => p.TripTicks,
            PersonJob.Gathering => whole - p.TripTicks - p.Timer,
            PersonJob.FromField => whole - p.TripTicks,
            _ => 0,
        };
    }

    /// <summary>Varför arbetaren står still: utlagret är fullt, eller så saknas en vara.</summary>
    private (string Text, Color Color) Idle(Building b, string who)
    {
        var turns = Turns(b).ToList();
        if (turns.Count == 0) return ($"{who} är på plats", Style.Faded);
        // Gården har nog av det huset gör: katapulter, räfsor. Då ska järnet och brädorna räcka till annat.
        var first = turns[0];
        turns.RemoveAll(r => HasEnough(b, r));
        if (turns.Count == 0) return (b.Def.IsTrade ? $"Gården har nog av {Named(first.Out[0].Good)}" : "Väntar tills fler behövs", Style.Faded);
        // Huset som turas om står still först när inget av recepten går. Då sägs det som fattas till det första med plats i utlagret.
        var roomy = turns.Where(r => !r.Out.Any(a => b.OutputCount(a.Good) + a.Count > Math.Max(Building.StockLimit, a.Count))).ToList();
        if (roomy.Count == 0) return ("Utlagret är fullt", Style.Faded);
        var missing = roomy.Select(r => r.In.FirstOrDefault(a => b.InputCount(a.Good) < a.Count)).Where(a => a.Count > 0).ToList();
        if (missing.Count > 0)
        {
            // Det som är slut går före det som ligger framme och ska bäras hit. Bagaren med mjöl på väg och ingen ved väntar på veden.
            int gone = Standstill.Missing(Hud.State, b), good = gone >= 0 ? gone : missing[0].Good;
            if (Hud.State.LeftForOthers(b, good) > 0 && Hud.InStorage(good) > 0) return ($"Sparar {Named(good)} åt de andra", Style.Faded);
            if (gone >= 0 && b.Def.IsTrade && Hud.Waiting.TradesInTurn(b)) return ("Inget att betala med", Style.Red);
            return gone >= 0 && Hud.IsGone(good) ? ($"Slut på {Named(good)}", Style.Red) : ($"Väntar på {Named(good)}", Style.Faded);
        }
        if (b.Def.FieldWidth > 0) return ("Grödan växer", Style.Faded);
        if ((roomy[0].Gather ?? b.Def.Gather) is not { } gather) return ($"{who} är på plats", Style.Faded);
        // Karten växer på plommonträden, inte i hallonsnåret där stugan står: då är ingenting slut, det har aldrig funnits.
        if (!Hud.Tools.TilesToGather(gather, b.Entrance).Any()) return (Catalog.NoneNear(gather), Style.Faded);
        return (gather.Terrain == Terrain.RaspberryThicket && !Hud.State.MayPickInThicket(b.Owner) ? "Grannens folk står i snåret" : "Inget kvar i närheten", Style.Faded);
    }

    private bool HasEnough(Building b, Recipe r) => Hud.State.HasEnough(b, Array.IndexOf(b.Def.Recipes, r));

    /// <summary>Varför ett hus som gör utrustning väntar, för rutan om det den gör.</summary>
    private string EnoughText(Building b, Recipe r)
    {
        if (!HasEnough(b, r)) return "";
        int good = r.Out[0].Good;
        if (b.Def.IsTrade && Hud.State.GearLimit(Hud.Me, good) == 0) return $"Gården har {NarratorLines.Word(Hud.State.TradeLimit(Hud.Me, good))}, och det är nog. Handlaren köper mer när något har gått åt.";
        if (Hud.State.IsPassedOver(b, Array.IndexOf(b.Def.Recipes, r))) return "Ingen i logens kö väntar på den här. Det de väntar på görs först.";
        if (Hud.State.OnlyOneFor(Hud.Me, good) is { } unit) return $"{unit.NameIn(Hud.Faction)} är redan ute. En till görs när den har gått hem.";
        return Hud.State.GearLimit(Hud.Me, good) is > 1 and var limit ? $"{NarratorLines.Capital(NarratorLines.Word(limit))} ligger färdiga eller är på gång. Fler görs när någon har använts."
            : $"{NarratorLines.Capital(PersonTexts.Goods(Data, good, 1))} står färdig eller är på gång. En till görs när den har använts.";
    }

    /// <summary>Receptet som är valt, eller alla som huset turas om mellan.</summary>
    private static IEnumerable<Recipe> Turns(Building b) => b.Def.Recipes.Where((_, i) => b.TakesTurn(i));

    /// <summary>Mätaren under namnet, i procent, eller -1 när huset inte har någon.</summary>
    private (double Percent, string Color) Progress(Building b)
    {
        double Of(double part, double whole) => whole <= 0 ? 0 : Math.Clamp(part * 100 / whole, 0, 100);
        if (b.Stage == BuildingStage.Construction) return (Of(b.WorkDone, b.Def.BuildTicks), "gul");
        if (b.Stage == BuildingStage.Demolishing) return (Of(b.WorkDone, b.Def.BuildTicks), "rod");
        if (b.Stage != BuildingStage.Done) return (-1, "gul");
        if (b.Def.IsStorage) return (Of(b.StoredTotal, b.Def.Storage), "gul");
        if (b.Def.Table > 0) return (Of(b.InputTotal, b.Def.Table), "gul");
        if (b.Def.School is { } school) return (b.Training >= 0 ? 100 - Of(b.CycleTicksLeft, school.Ticks) : 0, "gul");
        if (Hud.State.MaxStrength(b) is > 0 and var strength) return (Of(strength - b.Damage, strength), "gron");
        if (b.CurrentRecipe >= 0 && Outside(b) is { } outside) return (Of(TripTicks(b, outside, out int whole), whole), "gul");
        if (b.CurrentRecipe >= 0) return (100 - Of(b.CycleTicksLeft, b.Def.Recipes[b.CurrentRecipe].Ticks), "gul");
        return (b.Def.Recipes.Length > 0 ? 0 : -1, "gul");
    }

    // ---- Grannens ----

    /// <summary>Raderna om grannens hus, i rådgivarens röst.</summary>
    private NarratorLines Voice => _voice ??= NarratorLines.Parse(GameFiles.ReadText("grannens_hus.json"), Hud.Faction == Faction.Torpet ? "sixten" : "major");
    private NarratorLines? _voice;

    /// <summary>Vi ser inte in, men vi ser huset, och rådgivaren har varit där.</summary>
    private void AddNeighbours(Building b)
    {
        if (Icons.House(b.Def, Hud.State.Players[b.Owner].Faction) is { } picture)
            AddChild(new IconView(picture, 168) { SizeFlagsHorizontal = SizeFlags.ShrinkCenter, SizeFlagsVertical = SizeFlags.ShrinkBegin });
        if (Hud.Eyes.IsOn)
        {
            var seen = Style.Wrapped(Style.Small(LastSeen(b)), Hud.InnerWidth);
            AddChild(seen);
            Live(() => seen.Text = LastSeen(b));
        }
        // Raderna är skrivna om en motståndare. En lagkamrats hus får tala för sig självt.
        if (Hud.IsOurSide(b.Owner)) return;
        AddChild(Style.Divider());
        var said = Style.Wrapped(Style.Tale(Voice.Say(b.Def.Id, 0), Style.TextSize + 1), Hud.InnerWidth);
        said.AddThemeConstantOverride("line_spacing", -3);
        AddChild(said);
        var who = Style.Text(Hud.Faction == Faction.Torpet ? "Sixten" : "Major", kind: Style.Hand, size: 0, color: Style.Faded);
        who.HorizontalAlignment = HorizontalAlignment.Right;
        AddChild(who.Fill());
        if (Stakes(b) is { Length: > 0 } stakes) this.With(Style.Divider(), Style.Wrapped(Style.Small(stakes), Hud.InnerWidth));
    }

    // ---- Lagren ----

    /// <summary>En rad: ikon, namn, antal och låset, som på provarket.</summary>
    private HBoxContainer Line(int good, Func<string> count, Func<bool> missing)
    {
        var number = Style.Text("");
        Live(() =>
        {
            number.Text = count();
            number.AddThemeColorOverride("font_color", missing() ? Style.Red : Style.Ink);
        });
        var row = Row(8);
        row.CustomMinimumSize = new Vector2(0, LineHeight);
        return row.With(new IconView(Icons.Good(Data, good), 30), Style.Text(Data.Goods[good].Name).Fill(), number);
    }

    private void AddMaterials(Building b)
    {
        var list = new VBoxContainer();
        list.AddThemeConstantOverride("separation", 0);
        foreach (var c in b.Def.Cost)
            list.AddChild(Line(c.Good, () => $"{c.Count - b.MaterialNeeded(c.Good)} av {c.Count}",
                () => b.MaterialNeeded(c.Good) > 0 && Hud.InStorage(c.Good) == 0));
        AddChild(list);
    }

    /// <summary>Det som ligger kvar i ett hus som rivs.</summary>
    private void AddLeft(Building b)
    {
        var grid = Grid(4);
        foreach (int good in Stored(b))
        {
            var cell = new GoodCell(Icons.Good(Data, good), pressable: false);
            Hud.Card.Explain(cell, c => c.Title(Data.Goods[good].Name));
            Live(() => cell.Set(b.OutputCount(good)));
            grid.AddChild(cell);
        }
        AddChild(grid);
    }

    /// <summary>
    /// Förrådets varor med två spärrar var: det som inte tas emot och det som inte lämnas ut. De två knapparna
    /// överst väljer vilken av dem ett klick på en vara gäller.
    /// </summary>
    /// <summary>Det som ligger i en lagkamrats förråd. Bara att se på: det är hen som bestämmer där.</summary>
    private void AddContents(Building b)
    {
        var grid = Grid(5);
        grid.AddThemeConstantOverride("h_separation", 0);
        foreach (int good in Catalog.GoodGroups.SelectMany(g => g).Select(Data.GoodIndex).Where(g => b.OutputCount(g) > 0))
        {
            var cell = new GoodCell(Icons.Good(Data, good), pressable: false) { FontSize = 13, CustomMinimumSize = new Vector2(Hud.InnerWidth / 5, GoodCell.Height) };
            Live(() => cell.Set(b.OutputCount(good)));
            Hud.Card.Explain(cell, c => c.Title(Data.Goods[good].Name));
            grid.AddChild(cell);
        }
        AddChild(grid);
    }

    private void AddStorage(Building b)
    {
        // Med ett finger är bägge spärrarna knappar i rutan om varan.
        if (Tablet.Fingers) AddChild(Style.Wrapped(Style.Small("Tryck på en vara för att spärra den här."), Hud.InnerWidth - 20));
        else AddSides();

        // Det som finns på gården först och stort. Resten är små rutor under, för den som vill spärra i förväg.
        var useful = Catalog.GoodGroups.SelectMany(g => g).Select(Data.GoodIndex).Where(g => Hud.IsUseful(g) || b.OutputCount(g) > 0).ToList();
        var shown = useful.Where(g => Hud.IsAround(g) || b.OutputCount(g) > 0 || Hud.Waiting.IsBlocked(b, g) || Hud.Waiting.IsHeld(b, g)).ToList();
        var grid = Grid(5);
        grid.AddThemeConstantOverride("h_separation", 0);
        grid.AddThemeConstantOverride("v_separation", 0);
        AddChild(grid);
        foreach (int good in shown) grid.AddChild(StorageCell(b, good, 28, Hud.InnerWidth / 5));
        var rest = useful.Except(shown).ToList();
        if (rest.Count == 0) return;
        AddChild(new SectionTitle("Inte på gården än"));
        int columns = Phone.Abreast(Hud.InnerWidth, Phone.IsOn ? 6 : 7);
        var small = Grid(columns);
        small.AddThemeConstantOverride("h_separation", 0);
        foreach (int good in rest) small.AddChild(StorageCell(b, good, 26, Hud.InnerWidth / columns, counted: false));
        AddChild(small);
    }

    /// <summary>De två knapparna som väljer vilken spärr ett klick på en vara gäller.</summary>
    private void AddSides()
    {
        var row = Row(3);
        IconButton Side(bool outward, string symbol, string title, string line)
        {
            var side = new IconButton(Icons.Symbol(symbol), 36, Style.BigButton) { IconSize = 28 };
            side.OnPress(() =>
            {
                _locksOut = outward;
                Hud.RefreshSoon();
            });
            Live(() => side.SetChosen(_locksOut == outward));
            Hud.Card.Explain(side, c => c.Title(title).Line(line));
            row.AddChild(side);
            return side;
        }
        Side(false, "ej_in", "Ta inte emot", "Klicka sedan på varorna som inte ska bäras hit.");
        Side(true, "ej_ut", "Lämna inte ut", "Klicka sedan på varorna som ska ligga kvar här.");
        var what = Style.Small("");
        (what.SizeFlagsVertical, what.ClipText) = (SizeFlags.ShrinkCenter, true);
        what.Fill();
        Live(() => what.Text = _locksOut ? "Lämnas inte ut" : "Tas inte emot");
        AddChild(row.With(new Control { CustomMinimumSize = new Vector2(3, 0) }, what));
    }

    private GoodCell StorageCell(Building b, int good, float icon, float width, bool counted = true)
    {
        var cell = new GoodCell(Icons.Good(Data, good), pressable: true) { IconSize = icon, FontSize = Style.SmallSize, CustomMinimumSize = new Vector2(width, Phone.Tall(icon + 8)) };
        void Hold() => Hud.Submit(CommandType.HoldGood, b.Id, good, Hud.Waiting.IsHeld(b, good) ? 0 : 1);
        cell.OnPress(() => Lock(cell, () =>
        {
            if (_locksOut) Hold();
            else ToggleBlock(b, good);
        }));
        Live(() => cell.SetStored(counted ? b.OutputCount(good) : -1, Hud.Waiting.IsBlocked(b, good), Hud.Waiting.IsHeld(b, good)));
        Hud.Card.Explain(cell, c =>
        {
            c.Title(Data.Goods[good].Name);
            if (Hud.Waiting.IsBlocked(b, good)) c.Line("Tas inte emot här.", Style.Red);
            if (Hud.Waiting.IsHeld(b, good)) c.Line("Lämnas inte ut härifrån.", Style.Red);
            if (c.IsHeld)
            {
                // Bägge spärrarna är knappar här, så det spelar ingen roll vilken som är vald ovanför varorna.
                c.About(BookTopic.Of(Data.Goods[good])).Do(Hud.Waiting.IsBlocked(b, good) ? "Ta emot igen" : "Ta inte emot", () => ToggleBlock(b, good))
                    .Do(Hud.Waiting.IsHeld(b, good) ? "Lämna ut igen" : "Lämna inte ut", Hold);
                return;
            }
            bool set = _locksOut ? Hud.Waiting.IsHeld(b, good) : Hud.Waiting.IsBlocked(b, good);
            c.Line(set ? "Klicka för att häva spärren." : _locksOut ? "Klicka: då ligger den kvar här." : "Klicka: då bärs den till ett annat förråd.");
        });
        return cell;
    }

    private void AddStock(Building b)
    {
        var inputs = InputsOf(b);
        if (inputs.Count > 0)
        {
            this.With(Style.Divider(), Style.Small("In"));
            if (b.Def.IsTrade || inputs.Count > MostLines) AddChild(InputGrid(b, inputs));
            else
            {
                var list = new VBoxContainer();
                list.AddThemeConstantOverride("separation", 0);
                foreach (int good in inputs)
                    list.AddChild(Line(good, () => b.InputCount(good).ToString(), () => Lacks(b, good)).With(LockButton(b, good)));
                AddChild(list);
            }
            AddWhy(b);
        }

        var outputs = b.Def.IsTrade
            ? Trades(b).SelectMany(r => r.Out).Select(a => a.Good).Distinct().ToList()
            : Products(b).SelectMany(r => r.Out).Select(a => a.Good).Distinct().ToList();
        if (outputs.Count == 0) return;
        AddChild(Style.Divider());
        AddChild(Style.Small("Ut"));
        if (outputs.Count == 1)
        {
            AddChild(Line(outputs[0], () => b.OutputCount(outputs[0]).ToString(), () => false));
            return;
        }
        var grid = Grid(4);
        foreach (int good in outputs)
        {
            var cell = new GoodCell(Icons.Good(Data, good), pressable: false);
            Hud.Card.Explain(cell, c => c.Title(Data.Goods[good].Name).About(BookTopic.Of(Data.Goods[good])).Line("Färdigt att hämta."));
            Live(() => cell.Set(b.OutputCount(good)));
            grid.AddChild(cell);
        }
        AddChild(grid);
    }

    /// <summary>
    /// Varför det som är slut inte kommer. Raden står under det som bärs hit, så att inget man klickar på flyttar sig när den dyker upp.
    /// </summary>
    private void AddWhy(Building b)
    {
        var why = Style.Wrapped(Style.Small(""), Hud.InnerWidth);
        Live(() =>
        {
            why.Text = Why(b);
            why.Visible = why.Text.Length > 0;
        });
        AddChild(why);
    }

    private List<int> InputsOf(Building b) => Catalog.Inputs(Data, b, Hud.Faction).Where(g => Hud.IsUseful(g) || b.InputCount(g) > 0).ToList();

    private GridContainer InputGrid(Building b, List<int> inputs)
    {
        var grid = Grid(4);
        // I Lillstugan står rutorna bredvid knapparna. Med namn på knapparna är de bredare, och då får rutorna vara smalare.
        bool narrow = b.Def.School is not null && Tablet.IsOn;
        float width = 45;
        if (narrow && Phone.IsOn)
        {
            // Där delar de på allt som är kvar bredvid två knappar och luften mellan dem, kant i kant.
            grid.AddThemeConstantOverride("h_separation", 0);
            width = (Hud.InnerWidth - 2 * 48 - 13) / Mathf.Max(3, inputs.Count);
        }
        foreach (int good in inputs)
        {
            var cell = narrow ? new GoodCell(Icons.Good(Data, good), pressable: true) { IconSize = 26, FontSize = Style.SmallSize } : new GoodCell(Icons.Good(Data, good), pressable: true);
            if (b.Def.School is not null) cell.CustomMinimumSize = new Vector2(narrow ? width : 52, Phone.Tall(32));
            cell.OnPress(() => Lock(cell, () => ToggleBlock(b, good)));
            Live(() => cell.Set(b.InputCount(good), Hud.Waiting.IsBlocked(b, good)));
            Hud.Card.Explain(cell, c => c.Title(Data.Goods[good].Name).About(BookTopic.Of(Data.Goods[good])).Line(BlockText(b, good)).Do(BlockName(b, good), () => ToggleBlock(b, good)));
            grid.AddChild(cell);
        }
        return grid;
    }

    private IconButton LockButton(Building b, int good)
    {
        var button = new IconButton(Icons.Symbol("oppna"), Phone.Tall(32)) { IconSize = 22, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        button.OnPress(() => ToggleBlock(b, good));
        Live(() =>
        {
            button.Path = Icons.Symbol(Hud.Waiting.IsBlocked(b, good) ? "sparra" : "oppna");
            button.SetChosen(Hud.Waiting.IsBlocked(b, good));
        });
        Hud.Card.Explain(button, c => c.Title(Data.Goods[good].Name).Line(BlockText(b, good)).Do(BlockName(b, good), () => ToggleBlock(b, good)));
        return button;
    }

    /// <summary>
    /// En spärr är lätt att råka sätta med ett finger, när varorna ligger kant i kant. Då visar trycket i stället rutan om varan, och
    /// spärren är en knapp i den.
    /// </summary>
    private void Lock(Control cell, Action toggle)
    {
        if (!Tablet.Fingers || !Hud.Card.Hold(cell)) toggle();
    }

    private string BlockName(Building b, int good) => Hud.Waiting.OpensByItself(b, good) ? "Hämta redan nu" : Hud.Waiting.IsBlocked(b, good) ? "Släpp in" : "Spärra";

    private void ToggleBlock(Building b, int good) => Hud.Submit(CommandType.BlockGood, b.Id, good, Hud.Waiting.IsBlocked(b, good) ? 0 : 1);

    private string BlockText(Building b, int good) =>
        Hud.Waiting.IsLockedFromStart(b, good) && b.Def.BlockedWhy is { Length: > 0 } why ? why + (Hud.Card.IsHeld ? "" : " Ett klick öppnar låset.")
        : Hud.Card.IsHeld ? Hud.Waiting.IsBlocked(b, good) ? "Spärrad: bärs inte hit." : "En spärrad vara bärs inte hit."
        : Hud.Waiting.IsBlocked(b, good) ? "Spärrad: bärs inte hit. Klicka för att släppa in den." : "Klicka för att spärra: då bärs den inte hit.";

    /// <summary>Varan behövs för det som ska göras och är slut här.</summary>
    private bool Lacks(Building b, int good) =>
        b.InputCount(good) == 0 && (b.Def.Table == 0 || b.InputTotal == 0) && !Hud.Waiting.IsBlocked(b, good) && b.CurrentRecipe < 0 &&
        (b.Def.Recipes.Length == 0 || Turns(b).Any(r => !HasEnough(b, r) && r.In.Any(a => a.Good == good)));

    // ---- Recepten och bytena ----

    /// <summary>Vad som blir av vad och hur fort: det huset gör nu, eller det som står först på tur.</summary>
    private void AddRecipe(Building b)
    {
        var products = Products(b).ToList();
        if (products.Count == 0) return;
        // Mejeribilen kommer en gång om dagen, och det står redan under namnet.
        bool timed = b.Def.MorningTrades == 0;
        var row = new RecipeRow(Data, timed) { MouseFilter = MouseFilterEnum.Stop };
        Recipe Now() => b.CurrentRecipe >= 0 ? b.Def.Recipes[b.CurrentRecipe] : Hud.Waiting.Recipe(b) is >= 0 and var chosen ? b.Def.Recipes[chosen] : products[0];
        Live(() => row.Set(Now()));
        Hud.Card.Explain(row, c => c.Title(products.Count > 1 ? "Görs nu" : "Så går det till")
            .Line($"{(Now().In.Length > 0 ? "Det till vänster går åt och det till höger blir." : "Det här blir det.")}" + (timed ? $" En gång tar {RecipeRow.Time(Now().Ticks)}{(b.Def.WorksOutside ? ", med vägen ut och hem" : "")}. Den som har druckit svagdricka är snabbare." : "")));
        AddChild(row);
    }

    /// <summary>Recepten lägret har nytta av. Torpet gör till exempel inga trälansar.</summary>
    private IEnumerable<Recipe> Products(Building b) => b.Def.Recipes.Where(r => r.Out.Any(a => Hud.IsUseful(a.Good)) && r.In.All(a => Hud.CanGet(a.Good)));

    /// <summary>Gör något av gårdens hus varan?</summary>
    private bool Makes(int good) => Hud.MyBuildings.Any(b => b.Stage == BuildingStage.Done && !b.Def.IsTrade && b.Def.Recipes.Any(r => r.Out.Any(a => a.Good == good)));

    /// <summary>Bytena som lägret kan göra. Det som inte finns i uppdraget, som korv, går inte att betala med.</summary>
    private IEnumerable<Recipe> Trades(Building b) => b.Def.Recipes.Where(r => Catalog.AllowedFor(r, Hud.Faction) && r.In.All(a => Hud.IsUseful(a.Good)));

    private void AddRecipes(Building b)
    {
        AddChild(Style.Divider());
        var row = Grid(5);
        bool takesTurns = Products(b).Count() > 1;
        foreach (var recipe in Products(b))
        {
            int index = Array.IndexOf(b.Def.Recipes, recipe);
            var button = new IconButton(Icons.Good(Data, recipe.Out[0].Good), 48, Style.BigButton) { IconSize = 36 };
            button.OnPress(() =>
            {
                bool again = Hud.Waiting.Recipe(b) == index;
                if (!again || takesTurns) Hud.Submit(CommandType.SelectRecipe, b.Id, again ? -1 : index);
            });
            Live(() =>
            {
                button.SetChosen(Hud.Waiting.Recipe(b) == index);
                button.Circled = Hud.Waiting.Recipe(b) == index ? takesTurns && Hud.ShouldTakeTurns(b) : Hud.IsAdvised(ConditionKind.Made, recipe.Out[0].Good);
            });
            Hud.Card.Explain(button, c => c.Title(Data.Goods[recipe.Out[0].Good].Name).About(BookTopic.Of(Data.Goods[recipe.Out[0].Good])).Recipe(recipe)
                .Line(Hud.Waiting.Recipe(b) == index ? takesTurns ? "Klicka igen för att turas om. Det som behövs går först." : "" : Hud.Waiting.Recipe(b) < 0 ? "Turas om, det som behövs först. Klicka för att bara göra den här." : "")
                .Line(EnoughText(b, recipe)));
            row.AddChild(button);
        }
        AddChild(row);
    }

    /// <summary>Prislistan: varje byte är en knapp där det står vad man ger och vad man får.</summary>
    private void AddTrades(Building b)
    {
        AddChild(Style.Divider());
        AddTurnTrade(b);
        foreach (var offer in Trades(b).GroupBy(r => r.Out[0].Good))
        {
            if (!Hud.State.IsSold(Hud.Me, offer.First()))
            {
                AddChild(Row(6).With(new IconView(Icons.Good(Data, offer.Key), 30) { Alpha = Style.Dim }, Style.Small("Slut i handeln")));
                continue;
            }
            var grid = Grid(2);
            foreach (var recipe in offer)
            {
                int index = Array.IndexOf(b.Def.Recipes, recipe);
                var pay = recipe.In[0];
                var button = new TradeButton(Data, recipe, (Hud.InnerWidth - 3) / 2);
                bool Chosen() => Hud.Waiting.Recipe(b) == index && !Hud.Waiting.TradesInTurn(b);
                button.OnPress(() => Hud.Submit(CommandType.SelectRecipe, b.Id, Chosen() ? -1 : index));
                Live(() =>
                {
                    button.SetChosen(Chosen());
                    // Rådet säger vad som ska köpas. Betalningen som ringas in är något gården gör.
                    button.Circled = !Chosen() && !(Hud.Waiting.TradesInTurn(b) && Data.Trade.Turns.Contains(offer.Key)) && (Hud.IsAdvised(ConditionKind.Made, offer.Key) || Hud.IsAdvised(ConditionKind.Trades, offer.Key)) && Makes(pay.Good);
                });
                Hud.Card.Explain(button, c => c.Title($"{Data.Goods[offer.Key].Name} för {Data.Goods[pay.Good].Name.ToLowerInvariant()}")
                    .Line($"Du ger {pay.Count} {Named(pay.Good)} och får {recipe.Out[0].Count} {Named(offer.Key)}. Ett byte tar {RecipeRow.Time(recipe.Ticks)}.")
                    .Line($"I förrådet: {Hud.InStorage(pay.Good)} {Named(pay.Good)}.", Hud.InStorage(pay.Good) < pay.Count ? Style.Red : null)
                    .Line(Leaves(b, pay.Good)).Line(EnoughText(b, recipe))
                    .Line(Chosen() ? "Klicka igen för att sluta handla." : "Bärarna bär hit betalningen."));
                grid.AddChild(button);
            }
            AddChild(grid);
        }
    }

    /// <summary>Överst i prislistan: handlaren köper det gården har minst av och betalar med det den har mest av.</summary>
    private void AddTurnTrade(Building b)
    {
        var turns = Data.Trade.Turns.Where(g => Trades(b).Any(r => r.Out[0].Good == g && Hud.State.IsSold(Hud.Me, r))).ToList();
        if (turns.Count < 2) return;
        var button = new TradeButton(Data, turns, Hud.InnerWidth);
        button.OnPress(() => Hud.Submit(CommandType.SelectRecipe, b.Id, Hud.Waiting.TradesInTurn(b) ? -1 : Building.InTurn));
        Live(() => button.SetChosen(Hud.Waiting.TradesInTurn(b)));
        Hud.Card.Explain(button, c => c.Title("Turas om")
            .Line($"Handlaren köper {string.Join(" och ", turns.Select(Named))}, det gården har minst av först, och betalar med det den har mest av.")
            .Line(Hud.Waiting.TradesInTurn(b) ? "Klicka igen för att sluta handla." : ""));
        AddChild(button);
    }

    /// <summary>Det handlaren lämnar kvar av betalningen, när något annat hus använder den.</summary>
    private string Leaves(Building b, int pay) =>
        Hud.State.LeftForOthers(b, pay) is > 0 and var left ? $"Handlaren lämnar {NarratorLines.Word(left)} {Named(pay)} kvar åt de andra husen." : "";

    // ---- Logen ----

    /// <summary>
    /// Enheterna: figuren är knappen, och bredvid står rekryterna och utrustningen den tar, med hur
    /// mycket som finns i logen. Ett klick på en vara spärrar den. Överst står kön: det som är beställt och väntar på
    /// rekryter eller utrustning.
    /// </summary>
    private void AddUnits(Building b)
    {
        AddChild(Style.Divider());
        AddOrders(b);
        var list = new VBoxContainer();
        list.AddThemeConstantOverride("separation", 1);
        var recruit = Data.Professions[Data.ProfessionIndex("rekryt")];
        foreach (var unit in Data.Units.Where(u => u.AllowedFor(Hud.Faction) && !u.Hero && u.Fixed is null && Hud.State.IsUnlocked(Hud.Me, u)))
        {
            // Nio enheter ska få plats utan att rulla.
            var button = IconButton.WithPicture(Icons.Unit(Data, unit, Hud.Faction, 32), Phone.Tall(37));
            button.OnPress(() => Hud.Submit(CommandType.OrderUnits, b.Id, unit.Index, Input.IsKeyPressed(Key.Shift) ? ManyAtOnce : 1));
            Live(() =>
            {
                // Blek när det inte går att göra genast. Beställa går alltid.
                button.Dim = !Hud.Waiting.CanEquip(b, unit);
                button.Disabled = Ordered(b, unit.Index) >= Building.MostOrdered;
                button.Circled = Hud.IsAdvised(ConditionKind.Equipped, unit.Index) && Ordered(b, unit.Index) == 0;
            });
            Hud.Card.Explain(button, c => c.Title(unit.NameIn(Hud.Faction)).About(BookTopic.Of(unit)).Line(Catalog.Describe(unit, Hud.Faction))
                .Line(Catalog.Strength(unit)).Line(unit.Squad > 1 ? $"{unit.Squad} stycken på en gång." : "")
                .Line(Missing(b, unit), Style.Red).Line(Saved(b, unit)).Line(Resting(b, unit))
                .Line(c.IsHeld ? "" : (Missing(b, unit) == "" ? "Klicka för att beställa." : "Klicka för att beställa ändå: den ställer sig i kö.") + (unit.MostPerFarm == 1 ? "" : " Skift ger fem."))
                .Line(GroupStatus.IsAmmoLocked(Hud, unit) ? $"Spärrat: {Named(unit.Ammo!.Good)}. Klicka på låset till höger, annars finns inget att skjuta med." : NoShots(b, unit), Style.Red)
                .Line(Ordered(b, unit.Index) is > 0 and var ordered && c.IsHeld ? $"{ordered} i kö." : "", Style.Ink)
                .Count(by => Hud.Submit(CommandType.OrderUnits, b.Id, unit.Index, Math.Max(by, -Ordered(b, unit.Index))), Ordered(b, unit.Index) > 0, Ordered(b, unit.Index) < Building.MostOrdered, ManyAtOnce));
            // Fläskkavalleriet tar fyra saker utöver rekryten. Då får cellerna stå tätare.
            bool narrow = !Phone.IsOn && unit.Gear.Length + unit.Recruits >= 5;
            var row = Row(0).With(button, new Control { CustomMinimumSize = new Vector2(Phone.IsOn ? 2 : 3, 0) });
            Container cells = row;
            if (Phone.IsOn)
            {
                // Där ska varje cell vara ett finger bred. Det som inte ryms får en rad till.
                button.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                var lines = new HFlowContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter }.Fill();
                foreach (string gap in new[] { "h_separation", "v_separation" }) lines.AddThemeConstantOverride(gap, 0);
                row.AddChild(lines);
                cells = lines;
            }

            if (unit.Recruits > 0)
            {
                var cell = UnitCell(null, false, unit.Recruits, narrow);
                cell.AddChild(new DollIcon(Icons.Figure(recruit, Hud.Faction), UnitIcon) { Position = new Vector2(1, (GoodCell.Height - UnitIcon) / 2 - 1) });
                Hud.Card.Explain(cell, c => c.Title(unit.Recruits > 1 ? $"{unit.Recruits} rekryter" : "Rekryt").Line("Utbildas i Lillstugan och väntar här."));
                Live(() => cell.SetNeed(Hud.Waiting.Recruits(b), unit.Recruits));
                cells.AddChild(cell);
            }
            foreach (var gear in unit.Gear) cells.AddChild(Gear(b, gear.Good, gear.Count * unit.Squad, narrow));
            // Ammunitionen ligger för sig: den behövs inte för att ställa upp men för att kunna skjuta.
            if (unit.Ammo is { } ammo) cells.AddChild(Gear(b, ammo.Good, 0, narrow));
            list.AddChild(row);
        }
        AddChild(list);
    }

    /// <summary>Så många beställningar på en gång, eller bort ur kön, med skift nere.</summary>
    private const int ManyAtOnce = 5;

    private int Ordered(Building b, int unit) => Hud.Waiting.Orders(b).Where(o => o.Unit == unit).Sum(o => o.Count);

    /// <summary>Kön: en ruta per enhet med antalet. Ett klick tar bort en, skift fem. Raden är lika hög när den är tom.</summary>
    private void AddOrders(Building b)
    {
        var row = Row(3);
        row.CustomMinimumSize = new Vector2(0, Phone.Tall(42));
        AddChild(row);
        string shape = "-";
        Live(() =>
        {
            var orders = Hud.Waiting.Orders(b);
            string now = string.Join(",", orders);
            if (now == shape) return;
            shape = now;
            row.Clear();
            if (orders.Count == 0)
            {
                row.AddChild(Style.Small("Inget beställt. Det du beställer väntar här tills rekryterna och utrustningen finns."));
                var text = (Label)row.GetChild(0);
                (text.AutowrapMode, text.SizeFlagsVertical) = (TextServer.AutowrapMode.WordSmart, SizeFlags.ShrinkCenter);
                text.Fill();
                return;
            }
            foreach (var (index, count) in orders)
            {
                var unit = Data.Units[index];
                var button = IconButton.WithPicture(Icons.Unit(Data, unit, Hud.Faction, 34), Phone.Tall(40));
                (button.Mark, button.Bright) = (count.ToString(), true);
                button.OnPress(() => Hud.Submit(CommandType.OrderUnits, b.Id, index, Input.IsKeyPressed(Key.Shift) ? -ManyAtOnce : -1));
                Hud.Card.Explain(button, c => c.Title($"{unit.NameIn(Hud.Faction)}, {count} i kö").Line(Missing(b, unit), Style.Red).Line(NoShots(b, unit), Style.Red).Line(Saved(b, unit)).Line(Resting(b, unit)).Line(c.IsHeld ? "" : "Klicka för att ta bort en ur kön. Skift tar fem.")
                    .Do("Ta bort alla", () => Hud.Submit(CommandType.OrderUnits, b.Id, index, -count)));
                row.AddChild(button);
            }
        });
    }

    /// <summary>Den som skjuter går ut också utan ammunition, och det sades först när skrindan stod i snåret utan en enda kart.</summary>
    private string NoShots(Building b, UnitDef unit) =>
        unit.Ammo is { } ammo && b.InputCount(ammo.Good) == 0 ? $"Går ut utan ett enda skott. Saknas i logen: {Named(ammo.Good)}." : "";

    /// <summary>Vad logen väntar på innan enheten går ut, eller en tom rad.</summary>
    private string Missing(Building b, UnitDef unit)
    {
        if (Hud.State.HasMost(Hud.Me, unit)) return $"{unit.NameIn(Hud.Faction)} är redan ute, och gården får bara ha {NarratorLines.Word(unit.MostPerFarm)}.";
        var lacks = unit.Gear.Where(g => Hud.Waiting.Gear(b, g.Good) < g.Count * unit.Squad).Select(g => Named(g.Good)).ToList();
        if (Hud.Waiting.Recruits(b) < unit.Recruits) lacks.Insert(0, unit.Recruits > 1 ? "rekryter" : "en rekryt");
        if (lacks.Count == 0) return "";
        return "Väntar på " + (lacks.Count == 1 ? lacks[0] : string.Join(", ", lacks.SkipLast(1)) + " och " + lacks[^1]) + ".";
    }

    /// <summary>Rekryterna sparas åt en maskin som bara saknar folk (GameState.SavingFor). Det står hos dem som får vänta så länge.</summary>
    private string Saved(Building b, UnitDef unit)
    {
        if (unit.Recruits == 0 || Hud.State.SavingFor(b) is not (>= 0 and var saving) || saving == unit.Index || Ordered(b, unit.Index) == 0) return "";
        var first = Data.Units[saving];
        return $"{first.NameIn(Hud.Faction)} har allt utom folk. Rekryterna sparas tills de är {NarratorLines.Word(first.Recruits)}.";
    }

    /// <summary>När rekryterna fattas för att de vilar efter en strid: när den första är tillbaka.</summary>
    private string Resting(Building b, UnitDef unit)
    {
        if (Hud.Waiting.Recruits(b) >= unit.Recruits || Hud.Waiting.RecruitsAway(b).Resting is not (> 0 and var resting)) return "";
        return $"{(resting == 1 ? "En" : resting.ToString())} vilar hemma efter striden. {(resting == 1 ? "Tillbaka" : "Den första är tillbaka")} om {RecipeRow.Time(Hud.Waiting.BackIn(Hud.Me))}.";
    }

    private static GoodCell UnitCell(string? path, bool pressable, int need, bool narrow) => new(path, pressable)
    {
        // I den smala raden ska två siffror få plats bredvid ikonen.
        IconSize = narrow ? UnitIcon - 4 : UnitIcon, FontSize = narrow ? 14 : Style.SmallSize, SizeFlagsVertical = SizeFlags.ShrinkCenter,
        CustomMinimumSize = new Vector2(narrow ? 41 : need > 1 ? 64 : 50, GoodCell.Height),
    };

    private GoodCell Gear(Building b, int good, int need, bool narrow)
    {
        var cell = UnitCell(Icons.Good(Data, good), true, need, narrow);
        cell.OnPress(() => Lock(cell, () => ToggleBlock(b, good)));
        Live(() => cell.SetNeed(Hud.Waiting.Gear(b, good), need, Hud.Waiting.IsBlocked(b, good) && !Hud.Waiting.OpensByItself(b, good)));
        Hud.Card.Explain(cell, c => c.Title(Data.Goods[good].Name).About(BookTopic.Of(Data.Goods[good]))
            .Line(need == 0 ? "Ammunition. Hämtas här." : need > 1 ? $"Det går åt {need}." : "")
            .Line(Hud.Waiting.OpensByItself(b, good) ? "Bärs hit när den första som skjuter med den är på plats." + (c.IsHeld ? "" : " Klicka för att hämta redan nu.") : BlockText(b, good))
            .Do(BlockName(b, good), () => ToggleBlock(b, good)));
        return cell;
    }
}
