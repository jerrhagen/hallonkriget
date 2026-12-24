using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Hallonkriget.Game.Ui;
using Xunit;

namespace Hallonkriget.Sim.Tests.Release;

/// <summary>Det spelet sparar av sig självt, och hur det märker att det stängdes oväntat (game/Ui/AutoSaves.cs).</summary>
public sealed class AutoSavesTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("hallon_").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string[] Files(string pattern) => Directory.GetFiles(_folder, pattern).Select(p => Path.GetFileName(p)!).Order(StringComparer.Ordinal).ToArray();

    private static byte[] Bytes(string text) => Encoding.ASCII.GetBytes(text);

    [Fact]
    public void It_saves_when_the_match_has_run_for_a_while_and_not_before()
    {
        var saves = new AutoSaves(_folder, every: 10);
        int asked = 0;
        Func<byte[]> Match() { asked++; return () => Bytes("match"); }

        for (int i = 0; i < 9; i++) saves.Update(1, Match);
        Assert.Equal(0, asked);
        saves.Update(1, Match);
        saves.Wait();
        Assert.Equal(1, asked);
        Assert.Single(Files("auto_*.hkr"));
        for (int i = 0; i < 9; i++) saves.Update(1, Match);
        Assert.Equal(1, asked);
    }

    [Fact]
    public void A_pause_does_not_count()
    {
        var saves = new AutoSaves(_folder, every: 10);
        for (int i = 0; i < 1000; i++) saves.Update(0, () => throw new InvalidOperationException("inget har hänt"));
        Assert.Empty(Directory.GetFiles(_folder));
    }

    [Fact]
    public void The_picture_lies_beside_the_save_and_goes_away_with_it()
    {
        File.WriteAllText(Path.Combine(_folder, "snabbspar.hkr.jpg"), "min bild");
        var saves = new AutoSaves(_folder);
        var start = new DateTime(2026, 12, 23, 12, 0, 0, DateTimeKind.Local);
        for (int i = 0; i < 5; i++) saves.Write(Bytes("match"), start.AddMinutes(5 * i), path => File.WriteAllText(path + AutoSaves.Picture, "bild"));

        Assert.Equal(Files("auto_*.hkr").Select(f => f + ".jpg"), Files("auto_*.jpg"));
        Assert.Equal(3, Files("auto_*.jpg").Length);
        Assert.Single(Files("snabbspar.hkr.jpg"));
    }

    [Fact]
    public void Only_the_three_latest_are_kept_and_no_other_file_is_touched()
    {
        File.WriteAllText(Path.Combine(_folder, "snabbspar.hkr"), "mitt");
        File.WriteAllText(Path.Combine(_folder, "20261223_120000.hkr"), "mitt");
        var saves = new AutoSaves(_folder);
        var start = new DateTime(2026, 12, 23, 12, 0, 0, DateTimeKind.Local);
        for (int i = 0; i < 5; i++) saves.Write(Bytes($"nummer {i}"), start.AddMinutes(5 * i));

        Assert.Equal(new[] { "nummer 2", "nummer 3", "nummer 4" }, Files("auto_*.hkr").Select(f => File.ReadAllText(Path.Combine(_folder, f))));
        Assert.Equal(new[] { "20261223_120000.hkr", "snabbspar.hkr" }, Files("*.hkr").Where(f => !f.StartsWith("auto_")));
        Assert.Empty(Files("*.ny"));
    }

    [Fact]
    public void The_newest_is_kept_when_the_clock_is_turned_back()
    {
        var saves = new AutoSaves(_folder);
        var start = new DateTime(2026, 10, 25, 2, 50, 0, DateTimeKind.Local);
        for (int i = 0; i < 3; i++) saves.Write(Bytes($"sommartid {i}"), start.AddMinutes(i));
        saves.Write(Bytes("vintertid"), start.AddMinutes(-50));
        Assert.Contains("vintertid", Files("auto_*.hkr").Select(f => File.ReadAllText(Path.Combine(_folder, f))));
        Assert.Equal(3, Files("auto_*.hkr").Length);
    }

    [Fact]
    public void A_match_that_ends_as_it_should_leaves_no_mark()
    {
        var saves = new AutoSaves(_folder, every: 1);
        saves.Update(1, () => () => Bytes("match"));
        saves.Finish();
        Assert.Single(Files("auto_*.hkr"));
        Assert.False(AutoSaves.WasInterrupted(_folder));
        Assert.Empty(Files("*.txt"));
    }

    [Fact]
    public void A_game_that_is_gone_without_finishing_was_interrupted()
    {
        var saves = new AutoSaves(_folder, every: 1);
        saves.Update(1, () => () => Bytes("match"));
        saves.Wait();
        // Den som spelar just nu är igång: det är ingen krasch, bara ett spel till på samma dator.
        Assert.False(AutoSaves.WasInterrupted(_folder));
        // Ett nummer som inget program har.
        File.WriteAllText(Path.Combine(_folder, AutoSaves.Mark), int.MaxValue.ToString());
        Assert.True(AutoSaves.WasInterrupted(_folder));
        // Nästa match som slutar som den ska tar bort märket.
        new AutoSaves(_folder).Finish();
        Assert.False(AutoSaves.WasInterrupted(_folder));
    }

    [Theory]
    [InlineData("")]
    [InlineData("skräp")]
    [InlineData("-4")]
    public void A_broken_mark_still_means_that_the_game_was_interrupted(string text)
    {
        File.WriteAllText(Path.Combine(_folder, AutoSaves.Mark), text);
        Assert.True(AutoSaves.WasInterrupted(_folder));
    }

    [Fact]
    public void Against_others_only_a_replay_is_written_and_nothing_to_go_on_from()
    {
        var saves = new AutoSaves(_folder, every: 1, replayOnly: true);
        saves.Update(1, () => () => Bytes("match"));
        saves.Wait();
        Assert.Empty(Files("auto_*"));
        string file = Assert.Single(Files("*.hkr"));
        Assert.StartsWith("repris_", file);
        Assert.False(File.Exists(Path.Combine(_folder, AutoSaves.Mark)));
    }

    [Fact]
    public void A_match_against_others_does_not_forget_the_one_that_was_interrupted()
    {
        File.WriteAllText(Path.Combine(_folder, AutoSaves.Mark), int.MaxValue.ToString());
        new AutoSaves(_folder, replayOnly: true).Finish();
        Assert.True(AutoSaves.WasInterrupted(_folder));
    }

    [Fact]
    public void A_full_disk_is_told_once_and_the_match_goes_on()
    {
        string gone = Path.Combine(_folder, "borta");
        var saves = new AutoSaves(gone, every: 1);
        var told = new List<string>();
        saves.Failed += told.Add;
        for (int i = 0; i < 5; i++)
        {
            saves.Update(1, () => () => Bytes("match"));
            saves.Wait();
        }
        saves.Update(0, () => () => Bytes("match"));
        Assert.Single(told);
        saves.Finish();
    }

    /// <summary>
    /// Två fönster på samma dator spelar mot varandra och delar mapp. Reprisen hette bara efter klockan, så båda skrev samma fil
    /// i samma sekund, och var och en städade bort den andras. Nu har filen spelarens namn i sig.
    /// </summary>
    [Fact]
    public void Two_windows_on_the_same_computer_keep_their_own_replays()
    {
        var host = new AutoSaves(_folder, every: 10, replayOnly: true, tag: "spelare0");
        var guest = new AutoSaves(_folder, every: 10, replayOnly: true, tag: "spelare1");
        var now = new DateTime(1958, 7, 14, 12, 0, 0);
        for (int i = 0; i < 5; i++)
        {
            host.Write(Bytes("vardens " + i), now.AddMinutes(5 * i));
            guest.Write(Bytes("gastens " + i), now.AddMinutes(5 * i));
        }
        Assert.Equal(AutoSaves.Kept, Files("repris_*spelare0.hkr").Length);
        Assert.Equal(AutoSaves.Kept, Files("repris_*spelare1.hkr").Length);
        Assert.Equal("vardens 4", File.ReadAllText(Path.Combine(_folder, Files("repris_*spelare0.hkr")[^1])));
        Assert.Equal("gastens 4", File.ReadAllText(Path.Combine(_folder, Files("repris_*spelare1.hkr")[^1])));
        // Utan namn heter filerna som förut.
        new AutoSaves(_folder, every: 10).Write(Bytes("ensam"), now);
        Assert.Equal(new[] { "auto_19580714_120000.hkr" }, Files("auto_*.hkr"));
    }
}
