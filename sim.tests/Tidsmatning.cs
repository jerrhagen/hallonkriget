namespace Hallonkriget.Sim.Tests;

/// <summary>
/// Tester som mäter tid körs för sig, utan andra tester bredvid i samma körning. Annars mäter de hur
/// upptagen datorn är av de tunga matcherna i stabilitetstesterna, inte koden.
/// </summary>
[CollectionDefinition("Tidsmatning", DisableParallelization = true)]
public class Tidsmatning
{
}
