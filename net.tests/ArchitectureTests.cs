namespace Hallonkriget.Net.Tests;

public class ArchitectureTests
{
    [Fact]
    public void TheNetProjectKnowsTheSimulationButNotGodot()
    {
        var names = typeof(NetSession).Assembly.GetReferencedAssemblies().Select(a => a.Name ?? "").ToList();
        Assert.Contains("Hallonkriget.Sim", names);
        Assert.DoesNotContain(names, n => n.StartsWith("Godot", StringComparison.OrdinalIgnoreCase));
    }
}
