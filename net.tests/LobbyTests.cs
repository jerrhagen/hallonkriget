using Hallonkriget.Sim;
using Hallonkriget.Sim.Replay;

namespace Hallonkriget.Net.Tests;

/// <summary>Handskakningen och lobbyn.</summary>
public class LobbyTests
{
    private static GoodbyeReason AnswerTo(Hello hello)
    {
        var table = new Table(1, TestData.FourFarms);
        var client = table.Network.CreateClient();
        client.Connect();
        for (int i = 0; i < 50; i++)
        {
            table.Run(16);
            while (client.TryReceive(out var e))
            {
                if (e.Kind == TransportEventKind.Connected) client.Send(0, NetCodec.Encode(hello));
                if (e.Kind != TransportEventKind.Message) continue;
                Assert.Equal(hello.Protocol == NetCodec.ProtocolVersion && hello.Version == GameVersion.Current && hello.Rules == Replay.RulesVersion
                    && hello.DataFingerprint == Good.DataFingerprint ? 2 : 1, table.Host.Lobby.Slots.Count);
                var answer = NetCodec.Decode(e.Data);
                if (answer is HostVersion v)
                {
                    Assert.Equal(GameVersion.Current, v.Version);
                    continue;
                }
                return answer is Goodbye g ? g.Reason : GoodbyeReason.None;
            }
        }
        throw new InvalidOperationException("Inget svar");
    }

    private static readonly Hello Good = new(NetCodec.ProtocolVersion, Replay.RulesVersion, TestData.Game.FingerprintFor(null, SightRule.Seen, PlaceRule.Places, battlefield: true), "Kalle", 0, 0);

    [Fact]
    public void OtherVersionsAndOtherDataAreRefused()
    {
        Assert.Equal(GoodbyeReason.None, AnswerTo(Good));
        Assert.Equal(GoodbyeReason.OtherProtocol, AnswerTo(Good with { Protocol = NetCodec.ProtocolVersion + 1 }));
        Assert.Equal(GoodbyeReason.OtherVersion, AnswerTo(Good with { Version = "0.0.1" }));
        Assert.Equal(GoodbyeReason.OtherVersion, AnswerTo(Good with { Version = "" }));
        Assert.Equal(GoodbyeReason.OtherRules, AnswerTo(Good with { Rules = Replay.RulesVersion + 1 }));
        Assert.Equal(GoodbyeReason.OtherData, AnswerTo(Good with { DataFingerprint = Good.DataFingerprint + 1 }));
    }

    /// <summary>Båda får veta vilken version den andra har, så att de vet vem som ska uppdatera.</summary>
    [Fact]
    public void BothHearWhichVersionTheOtherHas()
    {
        var table = new Table(5, TestData.FourFarms);
        var client = table.Network.CreateClient();
        client.Connect();
        var heard = new List<NetMessage>();
        for (int i = 0; i < 50; i++)
        {
            table.Run(16);
            while (client.TryReceive(out var e))
            {
                if (e.Kind == TransportEventKind.Connected) client.Send(0, NetCodec.Encode(Good with { Version = "0.0.1" }));
                if (e.Kind == TransportEventKind.Message) heard.Add(NetCodec.Decode(e.Data));
            }
        }
        Assert.Equal(new NetMessage[] { new HostVersion(GameVersion.Current), new Goodbye(GoodbyeReason.OtherVersion) }, heard);
        Assert.Equal("0.0.1", table.Host.RefusedVersion);
        table.Join("Kalle");
        table.Run(500);
        Assert.Null(table.Host.RefusedVersion);
    }

    [Fact]
    public void AGuestRemembersTheVersionOfTheHostThatSaidNo()
    {
        var network = new MemoryNetwork(6);
        var host = network.HostTransport;
        var guest = new ClientSession(network.CreateClient(), TestData.Game, "Kalle");
        for (int i = 0; i < 50 && guest.Phase != SessionPhase.Ended; i++)
        {
            network.Now += 16;
            guest.Update(network.Now);
            while (host.TryReceive(out var e))
            {
                if (e.Kind != TransportEventKind.Message) continue;
                Assert.Equal(GameVersion.Current, Assert.IsType<Hello>(NetCodec.Decode(e.Data)).Version);
                host.Send(e.Peer, NetCodec.Encode(new HostVersion("9.0.0")));
                host.Send(e.Peer, NetCodec.Encode(new Goodbye(GoodbyeReason.OtherProtocol)));
            }
        }
        Assert.Equal(GoodbyeReason.OtherProtocol, guest.EndReason);
        Assert.Equal("9.0.0", guest.HostVersion);
    }

    [Fact]
    public void EveryoneSeesTheSameLobby()
    {
        var table = new Table(2, TestData.FourFarms) { Network = { Reorder = true, MaxDelayMs = 100 } };
        table.Join("Kalle");
        table.Run(500);
        table.Join("Kalle");
        table.Run(1000);
        var kalle = (ClientSession)table.Seats[1].Session;
        Assert.Equal(new[] { "Värden", "Kalle", "Kalle 2" }, table.Host.Lobby.Slots.Select(s => s.Name));
        Assert.False(table.Host.CanStart);

        // Flera ändringar i rad: den sista gäller, även om de kommer i fel ordning.
        for (int i = 0; i < 9; i++) kalle.Choose(i % 2 == 0 ? Faction.Storgarden : Faction.Torpet, i % 2 == 0);
        ((ClientSession)table.Seats[2].Session).Choose(Faction.Torpet, true);
        table.Run(1000);
        Assert.Equal(Faction.Storgarden, table.Host.Lobby.Slots[1].Faction);
        Assert.True(table.Host.CanStart);
        foreach (var seat in table.Seats)
        {
            Assert.Equal(table.Host.Lobby.Slots, seat.Session.Lobby.Slots);
            Assert.Equal("fyra", seat.Session.Lobby.MapId);
            Assert.Equal(table.Seats.IndexOf(seat), seat.Session.Lobby.You);
        }
    }

    /// <summary>Den som klickar två gånger på Lag innan värden har svarat ska komma till det andra laget, och se det hela tiden.</summary>
    [Fact]
    public void YourOwnChoiceShowsAtOnceAndNeverJumpsBack()
    {
        var table = new Table(2, TestData.FourFarms) { Network = { MinDelayMs = 250, MaxDelayMs = 300 } };
        table.Join("Kalle");
        table.Run(2000);
        var kalle = (ClientSession)table.Seats[1].Session;
        LobbySlot Mine() => kalle.Lobby.Slots[kalle.Lobby.You];
        byte taken = table.Host.Lobby.Slots[0].Color, own = Mine().Color;

        for (byte team = 1; team <= 2; team++)
        {
            kalle.Choose(Mine().Faction, Mine().Ready, (byte)(Mine().Team + 1), own);
            Assert.Equal(team, Mine().Team);
            table.Run(100);
        }
        for (int i = 0; i < 40; i++)
        {
            table.Run(50);
            Assert.Equal(2, Mine().Team);
        }
        Assert.Equal(2, table.Host.Lobby.Slots[1].Team);

        // Det värden säger nej till går tillbaka när svaret har kommit.
        kalle.Choose(Mine().Faction, true, 2, taken);
        table.Run(2000);
        Assert.Equal(own, Mine().Color);
        Assert.Equal(table.Host.Lobby.Slots, kalle.Lobby.Slots);
    }

    [Fact]
    public void TheMapDecidesHowManyFit()
    {
        var table = new Table(3, TestData.Neighbours);
        table.Join("Kalle");
        table.Run(500);
        Assert.False(table.Host.AddComputer(Faction.Torpet));
        // Den tredje får dela gård med värden tills det finns en ledig.
        table.Join("Lisa");
        table.Run(500);
        Assert.Equal(new[] { -1, -1, 0 }, table.Host.Lobby.Slots.Select(s => s.Shares));
        Assert.True(table.Host.SetMap(TestData.FourFarms));
        table.Seats[2].Session.Sit("");
        table.Run(500);
        Assert.Equal(new[] { -1, -1, -1 }, table.Host.Lobby.Slots.Select(s => s.Shares));
        Assert.True(table.Host.AddComputer(Faction.Torpet));
        Assert.False(table.Host.SetMap(TestData.Neighbours));
    }

    /// <summary>Den tredje kompisen ska inte mötas av att det är fullt bara för att värden inte har bytt karta än.</summary>
    [Fact]
    public void OneMoreFriendGetsAMapWithRoom()
    {
        var table = new Table(3, TestData.Neighbours);
        table.Host.RoomFor = farms => farms <= 4 ? TestData.FourFarms : null;
        var friends = new[] { "Kalle", "Lisa", "Olle" }.Select(name =>
        {
            var seat = table.Join(name);
            table.Run(500);
            return seat;
        }).ToList();
        Assert.All(friends, f => Assert.Equal(SessionPhase.Lobby, f.Session.Phase));
        Assert.Equal("fyra", friends[0].Session.Lobby.MapId);
        Assert.Equal(4, table.Host.Lobby.Slots.Count);
        Assert.All(table.Host.Lobby.Slots, s => Assert.Equal(-1, s.Shares));
        // För den femte finns ingen större karta. Då delar den med värden.
        table.Join("Pelle");
        table.Run(500);
        Assert.Equal(0, table.Host.Lobby.Slots[4].Shares);
    }

    /// <summary>Värden väljer snabbstart, alla ser det i lobbyn, och alla får samma gårdar när matchen börjar.</summary>
    [Fact]
    public void TheHostChoosesHowTheMatchStarts()
    {
        var table = new Table(5, TestData.Neighbours);
        var kalle = table.Join("Kalle");
        table.Run(500);
        Assert.Equal(MatchStart.Normal, kalle.Session.Lobby.Start);
        Assert.Equal(VictoryRule.ThicketOrStores, kalle.Session.Lobby.Victory);
        Assert.Equal(SightRule.All, kalle.Session.Lobby.Sight);
        Assert.Equal(PlaceRule.Places, kalle.Session.Lobby.Places);
        table.Host.SetStart(MatchStart.Quick);
        table.Host.SetVictory(VictoryRule.StoresOnly);
        table.Host.SetSight(SightRule.Seen);
        table.Host.SetPlaces(PlaceRule.None);
        table.Run(500);
        Assert.Equal(MatchStart.Quick, kalle.Session.Lobby.Start);
        Assert.Equal(VictoryRule.StoresOnly, kalle.Session.Lobby.Victory);
        Assert.Equal(SightRule.Seen, kalle.Session.Lobby.Sight);
        Assert.Equal(PlaceRule.None, kalle.Session.Lobby.Places);
        ((ClientSession)kalle.Session).Choose(Faction.Storgarden, true);
        table.Run(500);
        Assert.True(table.Host.Start(7));
        table.Run(3000);
        foreach (var seat in table.Seats)
        {
            var game = seat.Session.Game!;
            Assert.Equal(MatchStart.Quick, game.Replay.Start);
            Assert.Equal(VictoryRule.StoresOnly, game.Replay.Victory);
            Assert.False(game.State.HasThicketVictory);
            Assert.Equal(SightRule.Seen, game.Replay.Sight);
            Assert.Equal(SightRule.Seen, game.State.Sight);
            Assert.Equal(PlaceRule.None, game.Replay.Places);
            Assert.Equal(PlaceRule.None, game.State.PlaceRule);
            Assert.True(game.Replay.Fits(TestData.Game));
            Assert.All(game.State.Players, p => Assert.True(game.State.Buildings.Count(b => b.Owner == p.Id) > 15));
        }
        Assert.True(table.Host.Game!.State.TickCount > 10);
    }

    [Fact]
    public void PlayersCanLeaveAndBeRemoved()
    {
        var table = new Table(4, TestData.FourFarms);
        var kalle = table.Join("Kalle");
        table.Run(500);
        var lisa = table.Join("Lisa");
        table.Run(500);
        kalle.Session.Leave();
        table.Run(500);
        Assert.Equal(new[] { "Värden", "Lisa" }, table.Host.Lobby.Slots.Select(s => s.Name));
        Assert.Equal(1, lisa.Session.Lobby.You);
        table.Host.Remove(1);
        table.Run(500);
        Assert.Equal(GoodbyeReason.Removed, lisa.Session.EndReason);
        Assert.Single(table.Host.Lobby.Slots);
    }

    [Fact]
    public void AStrangerCannotJoinARunningMatch()
    {
        var table = Table.Playing(2, seed: 6);
        table.Run(5000);
        var stranger = table.Join("Någon annan");
        var impostor = table.Join("Spelare 1");
        table.Run(1000);
        Assert.Equal(GoodbyeReason.MatchRunning, stranger.Session.EndReason);
        Assert.Equal(GoodbyeReason.MatchRunning, impostor.Session.EndReason);
        Assert.Equal(SessionPhase.Playing, table.Seats[1].Session.Phase);
    }
}
