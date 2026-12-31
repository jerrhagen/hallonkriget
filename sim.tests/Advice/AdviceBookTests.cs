using Hallonkriget.Game.Ui;
using Hallonkriget.Sim.Advice;

namespace Hallonkriget.Sim.Tests.Advice;

/// <summary>Samma råd kommer högst var tredje minut (game/Ui/AdviceBook.cs).</summary>
public class AdviceBookTests
{
    private const string Text = "Ställ fyra man i hallonsnåret.", Other = "Bygg ett kök.";
    private readonly AdviceBook _book = new();

    private void Run(double seconds, string? standing)
    {
        for (double t = 0; t < seconds; t += 0.5) _book.Update(0.5, standing);
    }

    [Fact]
    public void ANewAdviceComesAtOnceAndMayStayAsLongAsItStands()
    {
        Assert.True(_book.May(Text));
        Run(100, Text);
        Assert.True(_book.May(Text));
    }

    [Fact]
    public void WhatHasBeenReadComesBackAfterThreeMinutes()
    {
        Run(12, Text);
        Run(AdviceBook.Apart - 13, null);
        Assert.False(_book.May(Text));
        Assert.True(_book.May(Other));
        Run(2, null);
        Assert.True(_book.May(Text));
        // Och sedan börjar det om.
        Run(12, Text);
        Run(1, null);
        Assert.False(_book.May(Text));
    }

    [Fact]
    public void WhatWasCutShortComesBackAsSoonAsItCan()
    {
        Run(2, Text);
        Run(8, Other);
        Assert.True(_book.May(Text));
        Run(Advisor.ReadingTicks(Text) / 10.0, Text);
        Run(1, Other);
        Assert.False(_book.May(Text));
    }
}
