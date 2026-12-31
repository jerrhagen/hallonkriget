using System.Collections.Generic;
using Hallonkriget.Sim.Ai;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>
/// Datorspelaren vid hallonsnåret, reflex 4. En liten vakt går dit så snart det finns soldater, står kvar där och byts av
/// när den är hungrig. Vakten hör inte till anfallen: de andra soldaterna gör som förut.
///
/// Står en granne vid snåret skickas så många som behövs, om de finns. Annars väntar vakten hemma tills de är fler, utom när
/// grannens klocka har gått långt: då går alla som finns, och till sist gubben själv. På normal går en handfull dit redan när halva
/// klockan har gått, fast de är för få, så att det inte är tyst i nio minuter och sedan allt på en gång (sjunde speltestet). Blir gården anfallen går vakten hem och
/// hjälper till, om den inte själv har kommit långt. En dator som inte har någon loge när
/// grannen har hållit snåret en stund bygger den genast, i stället för när byggordningen säger det.
/// </summary>
public sealed partial class GameState
{
    /// <summary>Den som har hållit snåret så stor del av tiden, i procent, biter sig fast.</summary>
    private const int NearlyPercent = 60;

    /// <summary>Så nära den som står vid snåret går vakten över från marsch till anfall.</summary>
    private const int ReadyTiles = 8;

    /// <summary>Färre än så här går inte dit för att störa.</summary>
    private const int LeastDisturb = 3;

    private void HoldThicket(Player player, ComputerState ai, ComputerPlan plan, DifficultyPlan level, Building home)
    {
        int guard = level.Guard;
        if (guard == 0 || !HasThicketVictory) return;
        ai.Guard.RemoveAll(id => _groups[id].IsEmpty);
        if (ai.OnWatch) EndWatch(player.Id, ai, level, home);
        int rival = RivalClock(player.Id), need = Data.Thicket!.HoldTicks;
        bool halfway = level.Disturb > 0 && rival * 100 >= need * level.DisturbPercent;
        if (!halfway) ai.HasDisturbed = false;
        if (ai.JamAt < 0 && JarsMade(player.Id) >= Data.Thicket.Jars) ai.JamAt = TickCount;
        // Den som inte anfaller först ställer sig inte där först heller, förrän den har haft sin sylt en stund. Utan det stod en lätt
        // dator hemma med tio burkar i femtio minuter och kom sedan med hela armén.
        bool hasWaited = ai.JamAt >= 0 && TickCount >= ai.JamAt + level.GuardWait;
        if (!level.Attacks && !hasWaited && rival == 0 && !ai.WasAttacked && ai.Guard.Count == 0 && (level.AttacksAfter == 0 || TickCount < level.AttacksAfter)) return;
        bool worried = rival * 100 >= need * level.WorriedPercent, desperate = level.DesperatePercent > 0 && rival * 100 >= need * level.DesperatePercent;
        if (worried && (ThicketHolder == GameMap.NoOwner || AreEnemies(ThicketHolder, player.Id))) CallToArms(player, ai, level, home);

        var middle = ThicketMiddle(home);
        var (foes, enemy) = FoesInThicket(player.Id, middle);

        // Avlösning: den som är halvhungrig går hem och äter, och hör till armén igen.
        int guards = 0;
        for (int i = ai.Guard.Count - 1; i >= 0; i--)
        {
            var g = _groups[ai.Guard[i]];
            if (Data.Units[g.Unit].Server) continue;
            if (foes == 0 && AverageMood(g) < plan.Thicket.ReliefPercent && !desperate)
            {
                ai.Guard.RemoveAt(i);
                MoveGroup(player.Id, g.Id, Gathering(home));
                continue;
            }
            guards += Worth(g);
        }

        bool ending = IsNearlyOurs(player.Id);
        int wanted = IntMath.Max((ending ? 2 : 1) * guard * Rake, foes * plan.Thicket.AgainstPercent / 100);
        int atHome = 0;
        foreach (var g in _groups) if (CanGuard(g, player.Id, home)) atHome += Worth(g);
        // Hellre ingen vakt än en som blir hemskickad, och inte fler än att gården har folk kvar, förrän det är bråttom. Den som är
        // där och har blivit för få går hem och kommer tillbaka när de är fler, i stället för att gå åt en och en.
        bool enough = guards + atHome >= wanted && (worried || ending || wanted <= guard * Rake * plan.Thicket.MostPercent / 100);
        // Under ett anfall håller armén ihop. Delad i två räcker den varken till grannens loge eller till snåret.
        // Den som är överrumplad behåller sin första trupp hemma tills den är fulltalig: annars stod sex av de nio första räfsorna vid
        // snåret när grannens tio kom till logen, och de var hemma igen först när gården var slagen.
        bool atHomeFirst = ai.Behind && !ai.StoodReady && !worried;
        bool goes = (enough && !ai.Attacking && !atHomeFirst && TickCount - ai.AttackedAt >= CalmTicks) || desperate;
        if (goes && guards < wanted) SendGuards(player.Id, ai, home, wanted - guards, middle);
        else if (!goes && halfway && !ai.HasDisturbed && foes > 0 && guards == 0 && !ai.Attacking && !atHomeFirst && TickCount - ai.AttackedAt >= CalmTicks)
        {
            // De är för få för att ta snåret, men grannen ska få hålla det och inte bara vänta där. Högst hälften går, så gården står
            // aldrig tom för snårets skull, och resten finns kvar till slutet. Står bara en liten vakt där får den vara: en störning
            // räcker då till att ta ringen, och två datorer kom aldrig fram till sina tio minuter.
            int few = IntMath.Min(IntMath.Min(level.Disturb * Rake, foes / plan.Thicket.DisturbOneIn), atHome / 2);
            if (few >= LeastDisturb * Rake)
            {
                ai.HasDisturbed = true;
                SendGuards(player.Id, ai, home, few, middle);
            }
        }
        else if (!goes && foes > guards && guards > 0 && !worried && !ending)
        {
            foreach (int id in ai.Guard) MoveGroup(player.Id, id, Gathering(home));
            ai.Guard.Clear();
            return;
        }
        // Där det finns platser har gubben sitt eget att göra (PlayHero).
        if (desperate && atHome == 0 && guards < wanted && ai.Hero is null) SendHero(player.Id, ai, middle);
        LeadGuards(player.Id, ai, enemy, middle);
    }

    /// <summary>De som är där, vems de än är, räknat i räfsor, och den av grupperna som står närmast mitten.</summary>
    private (int Foes, Group? Enemy) FoesInThicket(byte player, TilePoint middle)
    {
        int foes = 0;
        Group? enemy = null;
        foreach (var g in _groups)
        {
            if (!AreEnemies(g.Owner, player) || g.IsEmpty || Data.Units[g.Unit].Server || !IsAtThicket(GroupCenter(g))) continue;
            foes += Worth(g);
            if (enemy is null || Distance(GroupCenter(g), middle) < Distance(GroupCenter(enemy), middle)) enemy = g;
        }
        return (foes, enemy);
    }

    /// <summary>Vakten går till mitten av snåret och slåss med den som är där.</summary>
    private void LeadGuards(byte player, ComputerState ai, Group? enemy, TilePoint middle)
    {
        foreach (int id in ai.Guard)
        {
            var g = _groups[id];
            if (Data.Units[g.Unit].Server)
            {
                if (g.Order == GroupOrder.Idle && Chebyshev(g.Anchor, middle) > 3) MoveGroup(player, id, middle);
                continue;
            }
            if (g.Order == GroupOrder.AttackGroup && !IsAtThicket(GroupCenter(_groups[g.Target]))) MoveGroup(player, id, middle);
            // Framme möter de fienden i led och med vapnet redo. Den som bara går dit får alla de första slagen på sig.
            if (g.Order == GroupOrder.Move && enemy is not null && Chebyshev(GroupCenter(g), GroupCenter(enemy)) <= ReadyTiles) AttackGroup(player, id, enemy.Id);
            if (g.Order != GroupOrder.Idle) continue;
            if (enemy is not null && IsAtThicket(GroupCenter(g))) AttackGroup(player, id, enemy.Id);
            else if (Chebyshev(g.Anchor, middle) > 4) MoveGroup(player, id, middle);
        }
    }

    /// <summary>Soldaterna i vakten vid snåret och vid platserna, av en enhet eller alla. De hör inte till armén så länge de står där.</summary>
    private int Guards(byte player, int unit = -1)
    {
        int n = 0;
        if (_computers[player] is not { } ai) return n;
        foreach (int id in ai.Guard)
            if (_groups[id].Unit is var u && (unit < 0 ? IsFightingGroup(_groups[id]) : u == unit)) n += _groups[id].Members.Count;
        if (ai.Hero is { } hero)
            foreach (int id in hero.Post)
                if (unit < 0 || _groups[id].Unit == unit) n += _groups[id].Members.Count;
        return n;
    }

    /// <summary>Så länge efter ett anfall mot gården stannar soldaterna hemma.</summary>
    private const int CalmTicks = 30 * TicksPerSecond;

    /// <summary>Har gården hållit snåret så länge att det lönar sig att bita sig fast?</summary>
    private bool IsNearlyOurs(byte player) => HasThicketVictory && _players[player].ThicketTicks * 100 >= Data.Thicket!.HoldTicks * NearlyPercent;

    /// <summary>Gården är anfallen: vakten går hem, och slåss sedan som de andra. Den som snart har vunnit står kvar.</summary>
    private void CallGuardsHome(byte player, ComputerState ai)
    {
        ai.AttackedAt = TickCount;
        if (ai.Hero is { Post.Count: > 0 } hero && HomeOf(player) is { } farm) CallPostHome(player, hero, farm);
        if (ai.Guard.Count == 0 || IsNearlyOurs(player) || HomeOf(player) is not { } home) return;
        foreach (int id in ai.Guard) if (!_groups[id].IsEmpty) MoveGroup(player, id, Gathering(home));
        ai.Guard.Clear();
    }

    /// <summary>Den längsta tid som någon annan har hållit snåret.</summary>
    private int RivalClock(byte player)
    {
        int most = 0;
        foreach (var p in _players) if (AreEnemies(p.Id, player) && !p.Defeated) most = IntMath.Max(most, p.ThicketTicks);
        return most;
    }

    /// <summary>Mitt i snåret, eller en ruta intill på gårdens egen sida när mitten ligger mellan två rutor.</summary>
    private TilePoint ThicketMiddle(Building home)
    {
        var a = Thicket!.Value;
        bool east = IsInTheEast(home), south = 2 * home.Entrance.Y >= MapHeight;
        var middle = new TilePoint((a.X0 + a.X1 + (east ? 1 : 0)) / 2, (a.Y0 + a.Y1 + (south ? 1 : 0)) / 2);
        return NearestTile(middle, 6, t => Map.IsWalkable(t, MoveClass.Foot) && Map.TerrainAt(t) != Terrain.Bog, east) ?? middle;
    }

    /// <summary>
    /// Hemma, till fots och med något att hålla i: räfsor och högafflar, inte maskinerna och kavalleriet, och inte den som väntar på
    /// sin tur att gå i ett anfall. Förut plockade vakten folk ur armén medan den gav sig av, anfallet blåstes av, och allt började om.
    /// </summary>
    private bool CanGuard(Group g, byte player, Building home) =>
        g.Owner == player && WaitsAtHome(g, home) && !_computers[player]!.Departures.Exists(d => d.Group == g.Id) && IsFightingGroup(g) && Data.Units[g.Unit] is { Recruits: 1, GroupMax: > 1, Vehicle: false } && !_computers[player]!.Guard.Contains(g.Id)
        && AverageMood(g) >= FedPercent - 15;

    /// <summary>En mätt räfsa i Worth.</summary>
    private const int Rake = 100;

    /// <summary>
    /// Vad gruppen är värd i strid, där en mätt räfsa är hundra: humöret den har kvar gånger det den slår och tål. Så går inte
    /// fem räfsor mot fem suggor. En gås slår nästan inte, men den skrämmer.
    /// </summary>
    private int Worth(Group g)
    {
        var u = Data.Units[g.Unit];
        int mood = 0, each = IntMath.Max(u.Attack + u.Defence, u.Scare is { TimidOnly: false } ? 5 : 1);
        foreach (int m in g.Members) if (FindPerson(m) is { } p) mood += p.Mood;
        return mood * each * Rake / 300;
    }

    private int AverageMood(Group g)
    {
        int sum = 0, max = 0;
        foreach (int m in g.Members)
        {
            if (FindPerson(m) is not { } p) continue;
            sum += p.Mood;
            max += MaxMood(p);
        }
        return max == 0 ? 0 : sum * 100 / max;
    }

    /// <summary>De största grupperna först, delade när de är dubbelt så många som behövs, och en kaffedräng om det finns två.</summary>
    private void SendGuards(byte player, ComputerState ai, Building home, int missing, TilePoint to)
    {
        while (missing > 0)
        {
            Group? best = null;
            foreach (var g in _groups)
                if (CanGuard(g, player, home) && (best is null || g.Members.Count > best.Members.Count)) best = g;
            if (best is null) break;
            while (Worth(best) >= 2 * missing && best.Members.Count > 1) SplitGroup(player, best.Id);
            ai.Guard.Add(best.Id);
            missing -= Worth(best);
            MoveGroup(player, best.Id, to);
        }
        Group? server = null;
        int servers = 0;
        foreach (var g in _groups)
        {
            if (g.Owner != player || g.IsEmpty || !Data.Units[g.Unit].Server) continue;
            if (ai.Guard.Contains(g.Id)) return;
            servers += g.Members.Count;
            server = g;
        }
        if (server is null || servers < 2 || ai.Guard.Count == 0) return;
        if (server.Members.Count > 1)
        {
            SplitGroup(player, server.Id);
            server = _groups[^1];
        }
        ai.Guard.Add(server.Id);
        MoveGroup(player, server.Id, to);
    }

    /// <summary>Ingen annan finns att skicka: gubben tar bössan och går själv.</summary>
    private void SendHero(byte player, ComputerState ai, TilePoint to)
    {
        foreach (var g in _groups)
        {
            if (g.Owner != player || g.IsEmpty || !Data.Units[g.Unit].Hero || ai.Guard.Contains(g.Id) || g.Order != GroupOrder.Idle) continue;
            ai.Guard.Add(g.Id);
            MoveGroup(player, g.Id, to);
        }
    }

    /// <summary>Grannen håller snåret, och här finns ingen loge: den, snickarboden och Lillstugan går före allt annat i byggordningen.</summary>
    private void CallToArms(Player player, ComputerState ai, DifficultyPlan level, Building home)
    {
        if (TickCount < ai.NextStepTick - level.StepTicks / 2) return;
        foreach (var b in Data.Buildings)
        {
            bool arms = b.Barracks || b.School is not null || System.Array.Exists(b.Recipes, r => MakesWeapon(r));
            if (!arms || !b.AllowedFor(player.Faction) || !b.Buildable || CountOf(player.Id, b) > 0) continue;
            Place(player, b, -1, 1, home);
            ai.NoteAhead(b.Index, Data.Buildings.Count);
            ai.NextStepTick = TickCount + StepDelay(level);
            return;
        }
    }

    /// <summary>Ger receptet något som en rekryt kan ta i handen utan att behöva mer: räfsan.</summary>
    private bool MakesWeapon(Recipe r)
    {
        foreach (var u in Data.Units)
            if (u is { Recruits: 1, GroupMax: > 1, Gear.Length: 1 } && u.Gear[0].Good == r.Out[0].Good && u.Ammo is null) return true;
        return false;
    }
}
