using Hallonkriget.Game.Audio;
using Hallonkriget.Game.Ui;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Audio;

/// <summary>Vem som låter hur (game/Audio/Voices.cs): en röst för varje slag, och muttrandet när något är slut.</summary>
public class VoicesTests
{
    private static GameState Match() => GameState.NewMatch(MatchSetup.OnMap(1958, TestData.Map("grannarna"), TestData.Game,
        new PlayerSetup(Faction.Torpet, true), new PlayerSetup(Faction.Storgarden, true)));

    /// <summary>Alla av samma slag låter lika, och två olika slag aldrig, om det inte är yrken som delar röst.</summary>
    [Fact]
    public void AKindIsKnownByItsVoice()
    {
        var s = Match();
        var none = Array.Empty<Command>();
        var known = Voices.EffectNames.ToHashSet();
        var voices = new Dictionary<(int, string), string>();
        while (s.TickCount < 45 * 600 && s.Winner < 0)
        {
            s.Tick(none);
            if (s.TickCount % 97 != 0) continue;
            foreach (var p in s.People)
            {
                string voice = Voices.Of(s, p);
                if (p.Unit < 0 || !s.Data.Units[p.Unit].Hero) Assert.StartsWith(s.Players[p.Owner].Faction == Faction.Torpet ? "torp_" : "stor_", voice);
                foreach (var mood in Enum.GetValues<VoiceMood>()) Assert.Contains(Voices.Sound(s, p, mood), known);
                string kind = p.Unit >= 0 ? s.Data.Units[p.Unit].Id : p.Role == PersonRole.Worker ? p.Profession : p.Role.ToString();
                Assert.Equal(voices.GetValueOrDefault((p.Owner, kind), voice), voice);
                voices[(p.Owner, kind)] = voice;
            }
        }
        string[] own = { "Carrier", "Laborer", "Recruit", "rafsbrigaden", "hogaffelgardet", "slangbellepojkarna", "kaffedrangen", "gubben" };
        foreach (int owner in new[] { 0, 1 })
        {
            var alone = own.Where(k => voices.ContainsKey((owner, k))).Select(k => voices[(owner, k)]).ToList();
            Assert.True(alone.Count >= 6, $"bara {string.Join(", ", alone)}");
            Assert.Equal(alone.Count, alone.Distinct().Count());
            var trades = voices.Where(v => v.Key.Item1 == owner && !own.Contains(v.Key.Item2) && s.Data.Units.All(u => u.Id != v.Key.Item2)).Select(v => v.Value).ToHashSet();
            Assert.Empty(trades.Intersect(alone));
        }
    }

    /// <summary>Kvinnorna har sin egen röst på båda gårdarna, och ingen man har den.</summary>
    [Theory]
    [InlineData("kokerska", "kvinna")]
    [InlineData("ladugardspiga", "kvinna")]
    [InlineData("honsvakterska", "kvinna")]
    [InlineData("stickerska", "kvinna")]
    [InlineData("barplockare", "kvinna")]
    [InlineData("smed", "grov")]
    [InlineData("skogshuggare", "grov")]
    [InlineData("bagare", "latt")]
    [InlineData("snickare", "latt")]
    [InlineData("vedkastare", "ved")]
    public void ATradeSoundsLikeTheOneInThePicture(string profession, string voice)
    {
        var s = Match();
        Assert.Contains(s.Data.Professions, p => p.Id == profession);
        foreach (int owner in new[] { 0, 1 })
            Assert.Equal((owner == 0 ? "torp_" : "stor_") + voice, Voices.Of(s, new Person(9999, (byte)owner, PersonRole.Worker, profession, new TilePoint(5, 5), 10, 100, 0)));
    }

    /// <summary>Ingen röst är listad två gånger, och varje röst som spelet kan fråga efter finns som fil, med minst två läten.</summary>
    [Fact]
    public void EveryVoiceIsRecorded()
    {
        var names = Voices.EffectNames.ToList();
        Assert.Equal(names.Count, names.Distinct().Count());
        var folder = Path.Combine(ArchitectureTests.RepoRoot(), "game", "Audio", "effects");
        foreach (var name in names) Assert.True(File.Exists(Path.Combine(folder, $"{name}_2.wav")), name);
        var files = Directory.GetFiles(folder, "rost_*_1.wav").Select(f => Path.GetFileNameWithoutExtension(f)[..^2]).ToHashSet();
        Assert.Equal(names.Order(), files.Order());
    }

    [Fact]
    public void TheHeadsOfTheFarmsHaveTheirOwnVoices()
    {
        var s = Match();
        string Head(int owner) => Voices.Of(s, s.People.First(p => p.Owner == owner && p.Unit >= 0 && s.Data.Units[p.Unit].Hero));
        Assert.Equal("algot", Head(0));
        Assert.Equal("holger", Head(1));
    }

    /// <summary>Den som står i ett hus utan råvaror muttrar, och den som arbetar gör det inte.</summary>
    [Fact]
    public void SomebodyWithNothingToWorkWithIsCross()
    {
        var s = Match();
        var none = Array.Empty<Command>();
        int dry = 0, busy = 0;
        while (s.TickCount < 45 * 600 && s.Winner < 0)
        {
            s.Tick(none);
            if (s.TickCount % 97 != 0) continue;
            foreach (var b in s.Buildings)
            {
                if (b.WorkerId < 0 || s.People.FirstOrDefault(p => p.Id == b.WorkerId) is not { Job: PersonJob.AtWork } p) continue;
                if (Voices.HasRunOut(b))
                {
                    dry++;
                    Assert.True(b.CurrentRecipe < 0);
                    Assert.True(Voices.IsCross(s, p));
                }
                else if (b.CurrentRecipe >= 0) busy++;
            }
        }
        Assert.True(dry > 0, "ingen fick slut på något");
        Assert.True(busy > dry / 4, $"{busy} arbetade och {dry} hade slut");
    }

    /// <summary>I början av matchen är alla mätta och på gott humör.</summary>
    [Fact]
    public void NobodyIsCrossWhenTheMatchStarts()
    {
        var s = Match();
        Assert.DoesNotContain(s.People, p => Voices.IsCross(s, p));
    }
}
