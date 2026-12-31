using System;
using System.Collections.Generic;
using Hallonkriget.Sim.Battlefield;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>
/// Slagfältet: en karta utan gårdar, där arméerna står uppställda från början och slåss till sista man. Allt som skiljer en sådan match
/// från en vanlig frågar IsBattlefield, och på en karta med gårdar är svaret nej.
///
///     Början       arméerna ur kartans fil, i raka led. Inga hus, inget annat folk, ingen Sixten och ingen Major
///     Orken        alla har flera gånger så mycket humör som på gården, och datorns folk är trötta från början på lätt
///     Hungern      ingen blir hungrig, och det är ingen kafferast
///     Skotten      var och en har dem som räcker från början, och ingenstans att hämta nya. Bränslet tar inte slut
///     Gubben       är med. Det som kostar något ur förrådet kan han göra en gång, och resten som vanligt
///     Den som ger upp   går av planen, åt det håll armén kom ifrån
///     Slutet       den som inte har någon kvar som slåss är ute, och den sista som står kvar har vunnit
/// </summary>
public sealed partial class GameState
{
    /// <summary>Slagfältet, eller null i en match med gårdar.</summary>
    public BattleState? Battle { get; private set; }

    /// <summary>Slåss arméerna till sista man, utan gårdar?</summary>
    public bool IsBattlefield => Battle is not null;

    // ---- Orken ----

    /// <summary>
    /// Så mycket är humöret värt här. På ett slagfält har alla flera gånger så mycket, för att en strid ska ta minuter och inte sekunder.
    /// Det som händer en gång eller sällan räknas upp lika mycket, annars vore det värt mindre än på gården: slaget som någon stormar in med
    /// och det en gaffel ger tillbaka, termosen, vedmangeln, skottet mot den andra gubben och att en gubbe går hem. De vanliga slagen och
    /// det som skrämmer är som annars, för de hinner bli fler.
    /// </summary>
    public int OnField(int mood) => IsBattlefield ? mood * Data.Battlefield.MoodPercent / 100 : mood;

    /// <summary>Så många skott bär soldaten som mest.</summary>
    public int MaxShots(Person p) => p.Unit < 0 ? 0 : MaxShots(Data.Units[p.Unit]);

    /// <summary>Den som träffas av gubbens salthagel ger upp hur mycket humör den än har, så han har inte fler skott än annars.</summary>
    private int MaxShots(UnitDef u) => u.HitOneIn > 0 ? u.MaxShots : OnField(u.MaxShots);

    // ---- Början ----

    /// <summary>Ställer ut arméerna. Startplatsen hör till spelaren, så två på en karta för fyra får var sin.</summary>
    private void SetUpBattlefield(MapDef map, IReadOnlyList<PlayerSetup> players)
    {
        Battle = new BattleState(players.Count, StartsClose(map));
        for (byte i = 0; i < players.Count; i++)
        {
            int start = players[i].Start is { } at ? Array.IndexOf(map.Starts, at) : -1;
            if (start < 0) throw new ArgumentException($"Spelare {i} har ingen plats på {map.Id}");
            Battle.Exits[i] = map.Starts[start];
        }
        // Den som står först i listorna hinner slå först. Därför ställer arméerna ut en grupp och en soldat i taget var, och turas om att
        // börja. När hela den första armén stod först vann den sex slag av tio.
        var groups = new List<(Group Group, int Count)>[players.Count];
        for (int i = 0; i < players.Count; i++) groups[i] = new List<(Group, int)>();
        TakeTurns(players.Count, (player, turn) =>
        {
            int start = Array.IndexOf(map.Starts, Battle.Exits[player]), n = 0;
            foreach (var t in map.Troops)
                if (t.Start == start && t.Faction == players[player].Faction && n++ == turn)
                {
                    groups[player].Add((LineUp((byte)player, t, map.Id), t.Count));
                    return true;
                }
            return false;
        });
        TakeTurns(players.Count, (player, turn) =>
        {
            foreach (var (group, count) in groups[player])
            {
                if (turn < count)
                {
                    PutInLine(group, turn, map.Id);
                    return true;
                }
                turn -= count;
            }
            return false;
        });
    }

    /// <summary>Alla gör sak nummer turn en gång var, i ordning fram och tillbaka, tills ingen har något kvar att göra.</summary>
    private static void TakeTurns(int players, Func<int, int, bool> act)
    {
        bool any = true;
        for (int turn = 0; any; turn++)
        {
            any = false;
            for (int k = 0; k < players; k++) any |= act(turn % 2 == 0 ? k : players - 1 - k, turn);
        }
    }

    /// <summary>En tom grupp på sin plats. Den vet redan hur många den blir, så att leden blir raka.</summary>
    private Group LineUp(byte player, Troop t, string map)
    {
        UnitDef? unit = null;
        foreach (var d in Data.Units)
            if (d.Id == t.Unit) unit = d;
        if (unit is not { Fixed: null } u || !u.AllowedFor(t.Faction) || t.Count < 1 || t.Count > u.GroupMax)
            throw new ArgumentException($"{map}: {t.Count} {t.Unit} går inte att ställa ut");
        var g = NewGroup(player, u.Index, t.At, t.Facing);
        g.Columns = IntMath.Clamp(t.Columns, 1, u.GroupMax);
        for (int k = 0; k < t.Count; k++) g.Members.Add(-1);
        return g;
    }

    /// <summary>
    /// Kommer armén från den södra halvan av ett slagfält där någon annan kommer från den norra? Då ställer den upp sig som en spegelbild av
    /// den norra. Utan det stod dess led åt fel håll, och de södra arméerna vann 56 slag av 100 på Stora slaget.
    /// </summary>
    private bool IsInTheSouth(byte player)
    {
        if (Battle is not { } field || 2 * field.Exits[player].Y < MapHeight) return false;
        foreach (var e in field.Exits)
            if (2 * e.Y < MapHeight) return true;
        return false;
    }

    /// <summary>Soldaten på plats nummer slot i gruppen.</summary>
    private void PutInLine(Group g, int slot, string map)
    {
        var u = Data.Units[g.Unit];
        var move = u.Vehicle ? MoveClass.Vehicle : MoveClass.Foot;
        var tile = NearestTile(g.SlotTile(slot), 8, p => Map.IsWalkable(p, move) && PeopleOnTile[Map.Index(p)] == 0, g.FromTheEast)
            ?? throw new ArgumentException($"{map}: {u.Id} får inte plats vid {g.Anchor}");
        var p = SpawnPerson(g.Owner, PersonRole.Soldier, tile);
        MakeSoldier(p, u, null);
        // I fält från början: gubben ska finnas redan innan det första ticket.
        p.Job = PersonJob.Soldiering;
        if (_players[g.Owner] is { IsComputer: true, Difficulty: Difficulty.Easy }) p.Mood = p.Mood * Data.Battlefield.EasyMoodPercent / 100;
        p.Target = -1;
        p.Group = g.Id;
        p.Facing = g.Facing;
        g.Members[slot] = p.Id;
    }

    // ---- Varje sekund ----

    /// <summary>
    /// Den som är framme vid kanten är borta, och katapulten som har kastat sin sista ved har inget mer att slåss med: de går hem.
    /// </summary>
    private void UpdateBattlefield()
    {
        if (Battle is null || TickCount % TicksPerSecond != 0) return;
        foreach (var p in _people)
        {
            if (p.Job == PersonJob.Resting) RemovePerson(p);
            else if (p.Role == PersonRole.Soldier && p.Job == PersonJob.Soldiering && p.Mood > 0 && Data.Units[p.Unit] is { IsRanged: true, Melee: 0 } && p.Shots <= 0) GiveUp(p);
        }
    }

    // ---- Slutet ----

    /// <summary>Hur många spelaren har kvar som slåss.</summary>
    public int FightersLeft(int player)
    {
        int n = 0;
        foreach (var p in _people)
            if (p.Owner == player && StillFights(p)) n++;
        return n;
    }

    private bool StillFights(Person p) =>
        p.Role == PersonRole.Soldier && p.Mood > 0 && p.Job is not (PersonJob.ToHome or PersonJob.Resting) && p.Unit >= 0 && Data.Units[p.Unit].Attack > 0 && !_leaving.Contains(p.Id);

    /// <summary>
    /// Sista man: den som inte har någon kvar är ute, och när bara en gård eller ett lag är kvar har den vunnit. Går de sista hem i samma
    /// sekund drar de lott.
    /// </summary>
    private void CheckLastStanding()
    {
        int last = -1, lost = 0;
        bool manySides = false;
        foreach (var player in _players)
        {
            if (!player.Defeated && FightersLeft(player.Id) == 0) (player.Defeated, player.DefeatedAt) = (true, TickCount);
            if (player.Defeated)
            {
                lost++;
                continue;
            }
            manySides |= last >= 0 && AreEnemies(last, player.Id);
            last = player.Id;
        }
        if (lost == 0 || manySides) return;
        if (last < 0)
        {
            var together = new List<int>();
            foreach (var player in _players)
                if (player.DefeatedAt == TickCount) together.Add(player.Id);
            last = together[Rng.Next(together.Count)];
        }
        Winner = last;
    }
}
