using Hallonkriget.Game.Audio;
using Hallonkriget.Game.Ui;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Audio;

/// <summary>Vem som låter hur (game/Audio/Voices.cs): lägrets röster, samma röst hela matchen, och muttrandet när något är slut.</summary>
public class VoicesTests
{
    private static GameState Match() => GameState.NewMatch(MatchSetup.OnMap(1958, TestData.Map("grannarna"), TestData.Game,
        new PlayerSetup(Faction.Torpet, true), new PlayerSetup(Faction.Storgarden, true)));

    [Fact]
    public void EveryoneKeepsAVoiceOfTheirFarmThroughTheMatch()
    {
        var s = Match();
        var none = Array.Empty<Command>();
        var voices = new Dictionary<(int, bool), string>();
        var known = Voices.EffectNames.ToHashSet();
        var heard = new HashSet<string>();
        while (s.TickCount < 45 * 600 && s.Winner < 0)
        {
            s.Tick(none);
            if (s.TickCount % 97 != 0) continue;
            foreach (var p in s.People)
            {
                string voice = Voices.Of(s, p);
                Assert.StartsWith(s.Players[p.Owner].Faction == Faction.Torpet ? "torp_" : "stor_", voice);
                Assert.Equal(PersonNames.IsWoman(s, p), voice is "stor_3" or "stor_4");
                foreach (var mood in Enum.GetValues<VoiceMood>()) Assert.Contains(Voices.Sound(s, p, mood), known);
                Assert.InRange(Voices.PitchOf(p), 0.95f, 1.05f);
                heard.Add(voice);
                // Den som byter till en syssla med ett annat namn och en annan bild byter röst med den, annars aldrig.
                var who = (p.Id, PersonNames.IsWoman(s, p));
                Assert.Equal(voices.GetValueOrDefault(who, voice), voice);
                voices[who] = voice;
            }
        }
        Assert.Equal(7, heard.Count);
    }

    /// <summary>Varje röst har ett eget läte för varje humör, och inget läte är listat två gånger.</summary>
    [Fact]
    public void EveryVoiceHasASoundForEveryMood()
    {
        var names = Voices.EffectNames.ToList();
        Assert.Equal(names.Count, names.Distinct().Count());
        Assert.Equal(7 * Enum.GetValues<VoiceMood>().Length, names.Count);
        Assert.Equal(7, names.Count(n => n.EndsWith("_oj")));
    }

    [Fact]
    public void TheHeadsOfTheFarmsHaveTheirOwnVoices()
    {
        var s = Match();
        string Head(int owner) => Voices.Of(s, s.People.First(p => p.Owner == owner && p.Unit >= 0 && s.Data.Units[p.Unit].Hero));
        Assert.Equal("torp_1", Head(0));
        Assert.Equal("stor_2", Head(1));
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
