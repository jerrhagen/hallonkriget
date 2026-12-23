using System;
using System.Collections.Generic;
using Hallonkriget.Sim.Data;

namespace Hallonkriget.Sim.Handbook;

/// <summary>
/// Ett hus i en uppritad kedja, med receptet det kör där. Good är varan som går vidare, eller -1 i logen. Layer är steget räknat
/// från slutet (0 är sist, längst till höger) och Row är höjden i halva hus, uppifrån. Samma hus kan stå två gånger med var sitt
/// recept: smedjan smälter järnet och smider högaffeln.
/// </summary>
public sealed record ChainNode(int Id, BuildingDef House, Recipe Recipe, int Good, int Layer, int Row);

/// <summary>
/// En vara på väg från ett hus till nästa. Rows är höjden i vart och ett av stegen som den passerar på vägen, från From till To,
/// när husen inte står bredvid varandra.
/// </summary>
public sealed record ChainEdge(int From, int To, int Good, int Count, int[] Rows);

/// <summary>En hel kedja, från gran och åker till en vara eller en rustad soldat, med platsen för varje hus uträknad.</summary>
public sealed record Chain(Faction Faction, int Good, UnitDef? Unit, ChainNode[] Nodes, ChainEdge[] Edges, int Layers, int Rows)
{
    public string Id { get; init; } = "";
    public string Title { get; init; } = "";
    public string Text { get; init; } = "";
}

/// <summary>
/// Följer recepten bakåt från det som ska göras och ställer upp husen i steg. Går en vara att både göra och köpa räknas det med
/// att den görs, om inte pay säger vad den ska köpas för.
/// </summary>
public static class ChainBuilder
{
    public static Chain? ForGood(GameData data, int good, Faction faction, int[]? pay = null) =>
        new Work(data, faction, pay).Build(good, null);

    public static Chain? ForUnit(GameData data, UnitDef unit, Faction faction, int[]? pay = null) =>
        new Work(data, faction, pay).Build(-1, unit);

    private sealed class Work
    {
        private readonly GameData _data;
        private readonly Faction _faction;
        private readonly int[]? _pay;
        private readonly List<(BuildingDef House, Recipe Recipe, int Good)> _nodes = new();
        private readonly List<(int From, int To, int Good, int Count)> _edges = new();

        public Work(GameData data, Faction faction, int[]? pay) => (_data, _faction, _pay) = (data, faction, pay);

        public Chain? Build(int good, UnitDef? unit)
        {
            if (unit is null)
            {
                if (Visit(good) < 0) return null;
            }
            else
            {
                var needs = new List<GoodAmount>(unit.Gear);
                if (unit.Ammo is { } a) needs.Add(new GoodAmount(a.Good, 1));
                if (unit.Fuel is { } f && Links.Amount(unit.Gear, f.Good) == 0) needs.Add(new GoodAmount(f.Good, 1));
                if (needs.Count == 0) return null;
                BuildingDef? at = null;
                foreach (var b in _data.Buildings) if (unit.Fixed is { } id ? b.Id == id : b.Barracks) at = b;
                if (at is null) return null;
                var gear = new Recipe(needs.ToArray(), Array.Empty<GoodAmount>(), 0);
                _nodes.Add((at, gear, -1));
                foreach (var n in needs) Supply(n, 0);
            }
            return Place(good, unit);
        }

        /// <summary>Huset som gör varan, med allt det behöver. -1 när varan inte går att få.</summary>
        private int Visit(int good)
        {
            if (Choose(good) is not { } source) return -1;
            for (int i = 0; i < _nodes.Count; i++)
                if (_nodes[i].House == source.House && ReferenceEquals(_nodes[i].Recipe, source.Recipe)) return i;
            int id = _nodes.Count;
            _nodes.Add((source.House, source.Recipe, good));
            foreach (var a in source.Recipe.In) Supply(a, id);
            return id;
        }

        private void Supply(GoodAmount a, int to)
        {
            int from = Visit(a.Good);
            if (from >= 0) _edges.Add((from, to, a.Good, a.Count));
        }

        private Source? Choose(int good)
        {
            Source? made = null, bought = null;
            foreach (var s in Links.Sources(_data, good, _faction))
            {
                if (!s.House.IsTrade) { made ??= s; continue; }
                if (_pay is not null && _pay[good] >= 0 && Links.Amount(s.Recipe.In, _pay[good]) > 0) return s;
                bought ??= s;
            }
            return made ?? bought;
        }

        /// <summary>
        /// Stegen är den längsta vägen till slutet. En vara som hoppar över steg får en egen plats i vart och ett av dem, så att
        /// strecket går mellan husen och inte över dem. Ordningen i ett steg är den som korsar minst streck.
        /// </summary>
        private Chain Place(int good, UnitDef? unit)
        {
            var layer = new int[_nodes.Count];
            for (int round = 0; round < _nodes.Count; round++)
                foreach (var e in _edges)
                    if (layer[e.From] < layer[e.To] + 1 && layer[e.To] + 1 < _nodes.Count) layer[e.From] = layer[e.To] + 1;

            // Platserna: först husen med samma nummer som i _nodes, sedan de genomgående strecken.
            var slotLayer = new List<int>(layer);
            var links = new List<(int Left, int Right)>();
            var passing = new int[_edges.Count][];
            for (int i = 0; i < _edges.Count; i++)
            {
                var e = _edges[i];
                passing[i] = new int[layer[e.From] - layer[e.To] - 1];
                int left = e.From;
                for (int k = 0; k < passing[i].Length; k++)
                {
                    passing[i][k] = slotLayer.Count;
                    slotLayer.Add(layer[e.From] - 1 - k);
                    links.Add((left, passing[i][k]));
                    left = passing[i][k];
                }
                links.Add((left, e.To));
            }

            int layers = 0;
            foreach (int l in slotLayer) if (l + 1 > layers) layers = l + 1;
            var order = new List<int>[layers];
            for (int l = 0; l < layers; l++) order[l] = new List<int>();
            for (int s = 0; s < slotLayer.Count; s++) order[slotLayer[s]].Add(s);

            var best = Copy(order);
            int fewest = Crossings(order, links, slotLayer);
            for (int sweep = 0; sweep < 8 && fewest > 0; sweep++)
            {
                if (sweep % 2 == 0) for (int l = 1; l < layers; l++) Sort(order[l], order[l - 1], links, toRight: true);
                else for (int l = layers - 2; l >= 0; l--) Sort(order[l], order[l + 1], links, toRight: false);
                int crossings = Crossings(order, links, slotLayer);
                if (crossings < fewest) (fewest, best) = (crossings, Copy(order));
            }

            int rows = 0;
            foreach (var l in best) if (l.Count > rows) rows = l.Count;
            var row = new int[slotLayer.Count];
            foreach (var l in best)
                for (int i = 0; i < l.Count; i++) row[l[i]] = rows - l.Count + 2 * i;

            var nodes = new ChainNode[_nodes.Count];
            for (int i = 0; i < nodes.Length; i++) nodes[i] = new ChainNode(i, _nodes[i].House, _nodes[i].Recipe, _nodes[i].Good, layer[i], row[i]);
            var edges = new ChainEdge[_edges.Count];
            for (int i = 0; i < edges.Length; i++)
                edges[i] = new ChainEdge(_edges[i].From, _edges[i].To, _edges[i].Good, _edges[i].Count, Array.ConvertAll(passing[i], s => row[s]));
            return new Chain(_faction, good, unit, nodes, edges, layers, rows);
        }

        private static List<int>[] Copy(List<int>[] order) => Array.ConvertAll(order, l => new List<int>(l));

        /// <summary>Ställer platserna i ett steg efter mitten av dem de hör ihop med i steget bredvid.</summary>
        private static void Sort(List<int> slots, List<int> beside, List<(int Left, int Right)> links, bool toRight)
        {
            var keys = new List<(int Key, int Was, int Slot)>();
            for (int i = 0; i < slots.Count; i++)
            {
                int sum = 0, n = 0;
                foreach (var (left, right) in links)
                {
                    if ((toRight ? left : right) != slots[i]) continue;
                    int at = beside.IndexOf(toRight ? right : left);
                    if (at < 0) continue;
                    sum += at;
                    n++;
                }
                keys.Add((n == 0 ? i * 1000 : sum * 1000 / n, i, slots[i]));
            }
            keys.Sort();
            for (int i = 0; i < slots.Count; i++) slots[i] = keys[i].Slot;
        }

        private static int Crossings(List<int>[] order, List<(int Left, int Right)> links, List<int> layer)
        {
            int n = 0;
            for (int i = 0; i < links.Count; i++)
            for (int j = i + 1; j < links.Count; j++)
            {
                if (layer[links[i].Left] != layer[links[j].Left]) continue;
                int l = layer[links[i].Left];
                int a = order[l].IndexOf(links[i].Left) - order[l].IndexOf(links[j].Left);
                int b = order[l - 1].IndexOf(links[i].Right) - order[l - 1].IndexOf(links[j].Right);
                if (a * b < 0) n++;
            }
            return n;
        }
    }
}
