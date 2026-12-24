using System.Runtime.CompilerServices;

// Testerna får skapa personer och flytta varor direkt, utan att gå via kommandon.
[assembly: InternalsVisibleTo("Hallonkriget.Sim.Tests")]

// Prestandamätningen ställer upp två arméer mot varandra (sim.cli, prestanda strid).
[assembly: InternalsVisibleTo("Hallonkriget.Sim.Cli")]
