using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Economy;

public class DeliveryTests
{
    [Fact]
    public void CarriersBringMaterialAndLaborersBuild()
    {
        // Allt från start: stugan med brädor och sten, tre bärare och två hantlangare.
        var farm = new Farm(start: new TilePoint(5, 5));
        var site = farm.Place("vedboden", 12, 6);
        int ticks = farm.RunUntil(() => site.Stage == BuildingStage.Done, 3000, "vedboden byggd");

        Assert.Equal(16 - 3, farm.Home.OutputCount(farm.G("brador")));
        Assert.Equal(12 - 1, farm.Home.OutputCount(farm.G("sten")));
        Assert.Empty(farm.State.Deliveries);
        // 60 sekunders arbete, delat på två hantlangare, plus att bära dit materialet.
        Assert.InRange(ticks, 300, 1200);
    }

    [Fact]
    public void InputsComeFromStorageAndOutputsGoBack()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var vedboden = farm.Place("vedboden", 12, 6);
        farm.RunUntil(() => vedboden.Stage == BuildingStage.Done, 3000, "vedboden byggd");

        farm.Home.PutInput(farm.G("timmer"));
        farm.Home.PutInput(farm.G("timmer"));
        farm.State.SpawnPerson(0, PersonRole.Worker, farm.Home.Entrance, "vedhuggare");

        // Två timmer blir åtta ved. Fyra ved i utlagret lämnar inte plats för nästa omgång, så allt bärs till stugan.
        farm.RunUntil(() => farm.State.Players[0].Produced[farm.G("ved")] == 8 && vedboden.OutputCount(farm.G("ved")) == 0 && farm.State.Deliveries.Count == 0, 3000, "veden gjord och buren");
        Assert.Equal(0, farm.Home.OutputCount(farm.G("timmer")));
        Assert.Equal(4 + 8, farm.Home.OutputCount(farm.G("ved")));
    }

    [Fact]
    public void ProducerIsPreferredOverStorage()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var vedboden = farm.Place("vedboden", 12, 6);
        var bageri = farm.Place("bagarstugan", 16, 6);
        farm.RunUntil(() => vedboden.Stage == BuildingStage.Done && bageri.Stage == BuildingStage.Done, 6000, "båda byggda");
        bageri.WorkerId = 999; // en bagare har tagit platsen, annars begär bagarstugan inget

        farm.RunUntil(() => bageri.InputCount(farm.G("ved")) == 4, 3000, "stugans ved i bagarstugan");

        // Vedboden gör 4 ved. Bagarstugan begär en till; resten är i vägen för nästa omgång och går till stugan.
        vedboden.HasWorker = true;
        vedboden.PutInput(farm.G("timmer"));
        int direct = 0;
        farm.RunUntil(() =>
        {
            direct = Math.Max(direct, farm.State.Deliveries.Count(d => d.From == vedboden.Id && d.To == bageri.Id));
            return bageri.InputCount(farm.G("ved")) == 5 && farm.Home.OutputCount(farm.G("ved")) == 3;
        }, 3000, "veden fördelad");
        Assert.Equal(1, direct);
    }

    /// <summary>Det som snart behövs någon annanstans bärs en gång i stället för två: två brädor får ligga vid sågboden.</summary>
    [Fact]
    public void AFewFinishedGoodsStayAtTheHouse()
    {
        var farm = new Farm(width: 40, height: 20);
        var store = farm.PlaceDone("boden", 5, 5);
        var saw = farm.PlaceDone("sagboden", 12, 5); // timmer -> brädor ×2
        farm.State.StaffAtOnce(saw);
        farm.State.SpawnPerson(0, PersonRole.Carrier, store.Entrance);
        farm.Put(saw, "timmer");
        farm.Run(1000);
        Assert.Equal(GameState.SurplusFrom - 1, saw.OutputCount(farm.G("brador")));
        Assert.Equal(0, store.OutputCount(farm.G("brador")));
        farm.Put(saw, "timmer");
        farm.Run(1000);
        Assert.Equal(GameState.SurplusFrom - 1, saw.OutputCount(farm.G("brador")));
        Assert.Equal(2, store.OutputCount(farm.G("brador")));
    }

    /// <summary>Storgårdens drängar går långsammare och bär två av samma vara, Torpets pysslingar en.</summary>
    [Theory]
    [InlineData(Faction.Torpet, 60, 1)]   // 1,5 rutor per sekund
    [InlineData(Faction.Storgarden, 46, 2)] // 1,15 rutor per sekund, som i designdokumentet
    public void TheTwoFarmsCarryDifferently(Faction faction, int speed, int load)
    {
        var state = GameState.NewMatch(new MatchSetup(3, 40, 30, new[] { new PlayerSetup(faction, false, new TilePoint(5, 5)) }, TestData.Game));
        var carriers = state.People.Where(p => p.Role == PersonRole.Carrier).ToList();
        Assert.NotEmpty(carriers);
        Assert.All(carriers, c => Assert.Equal((speed, load), (c.Speed, c.Load)));

        state.Tick(new[] { new Hallonkriget.Sim.Commands.Command(0, 0, Hallonkriget.Sim.Commands.CommandType.PlaceBuilding, state.Data.Building("vedboden").Index, 14, 6) });
        var site = state.Buildings[^1];
        int most = 0;
        for (int t = 0; t < 3000 && site.Stage != BuildingStage.Done; t++)
        {
            state.Tick(Array.Empty<Hallonkriget.Sim.Commands.Command>());
            foreach (var c in carriers) most = Math.Max(most, c.CarryingCount);
        }
        Assert.Equal(BuildingStage.Done, site.Stage);
        Assert.Equal(load, most);
        // Materialet blev varken fler eller färre på vägen.
        Assert.Equal(16 - 3, state.Buildings[0].OutputCount(state.Data.GoodIndex("brador")));
        Assert.Equal(12 - 1, state.Buildings[0].OutputCount(state.Data.GoodIndex("sten")));
        Assert.All(carriers, c => Assert.Equal((-1, 0), (c.Carrying, c.CarryingCount)));
    }

    /// <summary>Designdokumentet: logen och kafferepet har hög prioritet. Med en bärare och en vara går den dit först.</summary>
    [Fact]
    public void HousesWithHighPriorityGetTheirGoodsFirst()
    {
        for (int offset = 0; offset < 30; offset += 5)
        {
            var farm = new Farm(width: 40, height: 20);
            var store = farm.PlaceDone("boden", 5, 5);
            var bakery = farm.PlaceDone("bagarstugan", 9, 5);
            var shop = farm.PlaceDone("lillstugan", 25, 5);
            bakery.WorkerId = 999;
            farm.PlaceDone("boden", 30, 12);
            farm.Command(Hallonkriget.Sim.Commands.CommandType.Train, shop.Id, farm.Data.ProfessionIndex("barare"));
            farm.Run(offset);
            farm.Put(store, "ved");
            farm.Put(store, "kaffe");
            farm.State.SpawnPerson(0, PersonRole.Carrier, store.Entrance);
            farm.RunUntil(() => farm.State.Deliveries.Count > 0, 50, "en leverans");
            Assert.Equal(shop.Id, farm.State.Deliveries[0].To);
        }
    }

    /// <summary>
    /// Sjätte speltestet: Köket gör pannkakor tills någon väljer något annat, och tog mjölet som bagaren väntade på. Utan ett val
    /// får det sitt sist, men får det ändå när bagaren har så att det räcker.
    /// </summary>
    [Theory]
    [InlineData(false, 4, "bagarstugan")]
    [InlineData(true, 4, "koket")]
    [InlineData(false, 5, "koket")]
    public void TheKitchenWaitsUntilSomeoneHasChosen(bool chosen, int flourInBakery, string gets)
    {
        for (int offset = 0; offset < 30; offset += 5)
        {
            var farm = new Farm(width: 40, height: 20);
            var store = farm.PlaceDone("boden", 5, 5);
            var kitchen = farm.PlaceDone("koket", 9, 5);
            var bakery = farm.PlaceDone("bagarstugan", 25, 5);
            (bakery.WorkerId, kitchen.WorkerId) = (998, 999);
            farm.Put(bakery, "mjol", flourInBakery);
            if (chosen) farm.Command(Hallonkriget.Sim.Commands.CommandType.SelectRecipe, kitchen.Id, 0);
            farm.Run(offset);
            farm.Put(store, "mjol");
            farm.State.SpawnPerson(0, PersonRole.Carrier, store.Entrance);
            farm.RunUntil(() => farm.State.Deliveries.Count > 0, 50, "en leverans");
            Assert.Equal(gets, farm.State.Buildings[farm.State.Deliveries[0].To].Def.Id);
        }
    }

    /// <summary>
    /// Bagarstugan har fyra vedträn och Slakteriet inget. Det femte går till Slakteriet, vem det än är som står på tur: förut
    /// kunde det stå i tjugo minuter med fem grisar och vänta.
    /// </summary>
    [Fact]
    public void TheHouseWithNoneGoesBeforeTheOneThatHasSome()
    {
        for (int offset = 0; offset < 30; offset += 5)
        {
            var farm = new Farm(width: 40, height: 20);
            var store = farm.PlaceDone("boden", 5, 5);
            var bakery = farm.PlaceDone("bagarstugan", 9, 5);
            var butcher = farm.PlaceDone("slakteriet", 25, 5);
            (bakery.WorkerId, butcher.WorkerId) = (998, 999);
            farm.Put(bakery, "ved", 4);
            farm.Run(offset);
            farm.Put(store, "ved");
            farm.State.SpawnPerson(0, PersonRole.Carrier, store.Entrance);
            farm.RunUntil(() => farm.State.Deliveries.Count > 0, 50, "en leverans");
            Assert.Equal(butcher.Id, farm.State.Deliveries[0].To);
        }
    }

    [Fact]
    public void WithoutCarriersNothingMoves()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        foreach (var p in farm.State.People.Where(p => p.Role == PersonRole.Carrier).ToList())
            p.Job = PersonJob.AtWork; // upptagna med annat
        var site = farm.Place("vedboden", 12, 6);
        farm.Run(500);
        Assert.Equal(3, site.MaterialNeeded(farm.G("brador")));
        Assert.Empty(farm.State.Deliveries);
    }

    [Fact]
    public void ReservationsMatchTheDeliveriesUnderWay()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var a = farm.Place("vedboden", 12, 6);
        var b = farm.Place("brunnen", 12, 10);
        var c = farm.Place("stenrojarboden", 16, 6);
        farm.RunUntil(() => new[] { a, b, c }.All(x => x.Stage == BuildingStage.Done), 8000, "alla byggda");
        for (int round = 0; round < 20; round++)
        {
            farm.Run(37);
            var deliveries = farm.State.Deliveries;
            foreach (var building in farm.State.Buildings)
            for (int g = 0; g < farm.Data.Goods.Count; g++)
            {
                Assert.Equal(deliveries.Count(d => d.To == building.Id && d.Good == g), building.Incoming[g]);
                Assert.Equal(deliveries.Count(d => d.From == building.Id && d.Good == g && !d.PickedUp), building.Outgoing[g]);
            }
        }
    }

    [Fact]
    public void StorageIsNotRefilledFromStorage()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var boden = farm.Place("boden", 14, 6);
        farm.RunUntil(() => boden.Stage == BuildingStage.Done, 3000, "boden byggd");
        farm.Run(200);
        Assert.Equal(0, boden.StoredTotal);
    }
}
