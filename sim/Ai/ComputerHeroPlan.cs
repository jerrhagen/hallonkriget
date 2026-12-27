using Hallonkriget.Sim.Data;

namespace Hallonkriget.Sim.Ai;

/// <summary>
/// Hur väl datorns gubbe gör det på en svårighetsgrad, i en match med platser (GameState.ComputerHero.cs). Graderna skiljer sig
/// bara i det: ingen av dem ser eller får något som en spelare inte har. Tider i tick, styrka i räfsor.
///
/// From: innan dess stannar han hemma. ThinkTicks: så ofta tänker han om, och så lång tid tar det alltså innan han märker att det är
/// fara å färde. LookTicks: så ofta ser han efter om det är läge för en egenskap, och tänker om när det slåss. Rätt ögonblick för
/// slungan och pipan varar i två sekunder. HomePercent: han går hem när humöret är lägre än så, i procent av fullt, och FitPercent är humöret han går ut med
/// igen. DarePercent: han stannar när de som är emot honom är högst så starka, i procent av honom och det egna folket omkring.
/// EarlyTicks: så långt i förväg ställer han sig vid en plats som ska betala; noll är att han inte tänker på klockan.
/// Guard: så många räfsor vaktar en plats som gården håller, och GuardFrom så många ska vara kvar hemma ändå; noll är ingen vakt.
/// Hunt: så många räfsor går ut mot grannens gubbe när han kommer ensam till gården. WithArmy: han går med när armén anfaller,
/// strax bakom de främsta. Tower: han klättrar upp i det egna jakttornet när det slåss i närheten.
/// Tired: så många slitna soldater ska stå omkring honom innan han bjuder ur termosen. Crowd: så många ska det ta på innan han
/// blåser i pipan, spelar upp till marsch eller bygger slungan. För smällarna, och för klockan mot dem som stormar, räcker hälften.
/// </summary>
public sealed record HeroLevel(int From, int ThinkTicks, int LookTicks, int HomePercent, int FitPercent, int DarePercent, int EarlyTicks, int Guard, int GuardFrom, int Hunt, bool WithArmy, bool Tower, int Tired, int Crowd)
{
    private const int Second = GameState.TicksPerSecond, Minute = 60 * Second;

    // Talen står här och inte i data/ai/dator.json, för den filens kontrollsumma gäller också de matcher som inte har några platser.
    public static readonly HeroLevel
        Easy = new(8 * Minute, 8 * Second, LookTicks: 4 * Second, HomePercent: 25, FitPercent: 60, DarePercent: 170, EarlyTicks: 0, Guard: 0, GuardFrom: 0, Hunt: 0, WithArmy: false, Tower: false, Tired: 10, Crowd: 8),
        Normal = new(2 * Minute, 4 * Second, LookTicks: 2 * Second, HomePercent: 40, FitPercent: 80, DarePercent: 125, EarlyTicks: 15 * Second, Guard: 2, GuardFrom: 8, Hunt: 5, WithArmy: true, Tower: true, Tired: 6, Crowd: 5),
        Hard = new(0, Second, LookTicks: Second, HomePercent: 45, FitPercent: 95, DarePercent: 105, EarlyTicks: 25 * Second, Guard: 3, GuardFrom: 8, Hunt: 6, WithArmy: true, Tower: true, Tired: 4, Crowd: 4);

    public static HeroLevel For(Difficulty d) => d switch
    {
        Difficulty.Easy => Easy,
        Difficulty.Hard => Hard,
        _ => Normal,
    };
}
