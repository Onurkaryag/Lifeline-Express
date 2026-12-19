using System;
using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    /* =========================================================================
       6. AŞAMA (SPRINT 6) - ROTA PLANLAYICI (BFS + DIJKSTRA — ROUTE PLANNER)
       -------------------------------------------------------------------------
       SLAYT REFERANSI: Slayt 6 (RoutePlanner) ve Slayt 18 (Priority Queue & Dijkstra).
       HEDEF: 200 istasyonlu, 600 hatlı haritada < 1 ms içinde en hızlı rotayı bulmak!
       KULLANILAN VERİ YAPILARI:
         - BFS      : Kendi RingQueue<int> kuyruğumuz (en az aktarmalı rota)
         - Dijkstra : Kendi MinHeap<int, float> yığınımız + TryUpdatePriority
                      (Tuz fırtınalı hatların etrafından dolaşan en hızlı rota!)
       ========================================================================= */

    public struct RailEdge
    {
        public int To;
        public float Length;
        public bool HasStorm; // Tuz fırtınası varsa bu hat 3x yavaşlar!

        public RailEdge(int to, float length, bool hasStorm = false)
        {
            To = to;
            Length = length;
            HasStorm = hasStorm;
        }
    }

    public sealed class RailGraph
    {
        public string[] StationNames { get; }
        public int Count => StationNames.Length;

        // Her istasyonun komşu hatları (basit sabit diziler - Zero-LINQ, çok hızlı)
        private readonly RailEdge[][] _edges;
        private readonly int[] _edgeCounts;

        public RailGraph(int stationCount, int maxEdgesPerStation = 12)
        {
            StationNames = new string[stationCount];
            _edges = new RailEdge[stationCount][];
            _edgeCounts = new int[stationCount];

            for (int i = 0; i < stationCount; i++)
            {
                StationNames[i] = $"İstasyon {i}";
                _edges[i] = new RailEdge[maxEdgesPerStation];
            }
        }

        public void SetStationName(int id, string name) => StationNames[id] = name;

        public void AddBidirectionalLine(int a, int b, float length, bool hasStorm = false)
        {
            AddDirectedEdge(a, b, length, hasStorm);
            AddDirectedEdge(b, a, length, hasStorm);
        }

        public void AddDirectedEdge(int from, int to, float length, bool hasStorm = false)
        {
            int count = _edgeCounts[from];
            if (count == _edges[from].Length)
            {
                var bigger = new RailEdge[count * 2];
                Array.Copy(_edges[from], bigger, count);
                _edges[from] = bigger;
            }
            _edges[from][_edgeCounts[from]++] = new RailEdge(to, length, hasStorm);
        }

        public void SetStormOnLine(int a, int b, bool hasStorm)
        {
            SetDirectedStorm(a, b, hasStorm);
            SetDirectedStorm(b, a, hasStorm);
        }

        private void SetDirectedStorm(int from, int to, bool hasStorm)
        {
            for (int i = 0; i < _edgeCounts[from]; i++)
            {
                if (_edges[from][i].To == to)
                {
                    _edges[from][i].HasStorm = hasStorm;
                }
            }
        }

        public int GetEdgeCount(int stationId) => _edgeCounts[stationId];
        public RailEdge GetEdge(int stationId, int edgeIndex) => _edges[stationId][edgeIndex];
    }

    public sealed class RouteResult
    {
        public bool Found;
        public float TotalCost;
        public int[] Path;
    }

    public static class RoutePlanner
    {
        // [HOCA DEĞİŞTİR DERSE]: Tuz fırtınası hattı kaç kat yavaşlatır (varsayılan 3 kat)
        public const float DefaultStormFactor = 3f;

        /* ---------------------------------------------------------------------
           1. BFS (En Az Aktarmalı Yol) - Kendi RingQueue<int> kuyruğumuzla!
           --------------------------------------------------------------------- */
        public static RouteResult FindFewestHopsBFS(RailGraph graph, int start, int goal)
        {
            int n = graph.Count;
            bool[] visited = new bool[n];
            int[] prev = new int[n];
            for (int i = 0; i < n; i++) prev[i] = -1;

            var queue = new RingQueue<int>(n);
            visited[start] = true;
            queue.Enqueue(start);

            bool found = false;
            while (queue.TryDequeue(out int u))
            {
                if (u == goal) { found = true; break; }

                int deg = graph.GetEdgeCount(u);
                for (int i = 0; i < deg; i++)
                {
                    int v = graph.GetEdge(u, i).To;
                    if (!visited[v])
                    {
                        visited[v] = true;
                        prev[v] = u;
                        queue.Enqueue(v);
                    }
                }
            }

            if (!found) return new RouteResult { Found = false, TotalCost = float.PositiveInfinity, Path = Array.Empty<int>() };

            int[] path = ReconstructPath(prev, start, goal);
            return new RouteResult { Found = true, TotalCost = path.Length - 1, Path = path };
        }

        /* ---------------------------------------------------------------------
           2. DIJKSTRA (Slayt 18'in Birebir Algoritması!)
           Fırtınalı hatların etrafından dolaşan EN HIZLI rotayı MinHeap ile bulur.
           --------------------------------------------------------------------- */
        public static RouteResult FindFastestRouteDijkstra(RailGraph graph, int start, int goal, float stormFactor = DefaultStormFactor)
        {
            int n = graph.Count;
            float[] dist = new float[n];
            int[] prev = new int[n];
            for (int i = 0; i < n; i++)
            {
                dist[i] = float.PositiveInfinity;
                prev[i] = -1;
            }

            var open = new MinHeap<int, float>(n);
            dist[start] = 0f;
            open.Push(start, 0f);

            while (open.Count > 0)
            {
                int u = open.Pop();
                if (u == goal) break;

                int deg = graph.GetEdgeCount(u);
                for (int i = 0; i < deg; i++)
                {
                    RailEdge e = graph.GetEdge(u, i);
                    float factor = e.HasStorm ? stormFactor : 1f;
                    float alt = dist[u] + e.Length * factor;

                    if (alt >= dist[e.To]) continue;

                    dist[e.To] = alt;
                    prev[e.To] = u;
                    if (!open.TryUpdatePriority(e.To, alt))
                        open.Push(e.To, alt);
                }
            }

            if (float.IsPositiveInfinity(dist[goal]))
                return new RouteResult { Found = false, TotalCost = float.PositiveInfinity, Path = Array.Empty<int>() };

            return new RouteResult
            {
                Found = true,
                TotalCost = dist[goal],
                Path = ReconstructPath(prev, start, goal)
            };
        }

        // Oyun içi 5 şehirli Bozkır Demiryolu Haritası (Harita ekranında kullanılır!)
        public static RailGraph CreateSteppeDemoMap()
        {
            var g = new RailGraph(5);
            g.SetStationName(0, "Değirmenköy");
            g.SetStationName(1, "Demirkaya");
            g.SetStationName(2, "Tuzovası");
            g.SetStationName(3, "İpekhan");
            g.SetStationName(4, "Kömürtepe");

            // Doğrudan hat (Tuz Fırtınası gelince 3x yavaşlar -> Dijkstra alternatif rotayı seçer!)
            g.AddBidirectionalLine(0, 1, 90f, hasStorm: false);  // Değirmenköy <-> Demirkaya (90m)
            g.AddBidirectionalLine(0, 2, 50f, hasStorm: false);  // Değirmenköy <-> Tuzovası (50m)
            g.AddBidirectionalLine(2, 1, 60f, hasStorm: false);  // Tuzovası <-> Demirkaya (60m)
            g.AddBidirectionalLine(2, 3, 70f, hasStorm: false);  // Tuzovası <-> İpekhan (70m)
            g.AddBidirectionalLine(1, 4, 80f, hasStorm: false);  // Demirkaya <-> Kömürtepe (80m)
            g.AddBidirectionalLine(3, 4, 40f, hasStorm: false);  // İpekhan <-> Kömürtepe (40m)

            return g;
        }

        private static int[] ReconstructPath(int[] prev, int start, int goal)
        {
            int len = 0;
            for (int c = goal; c != -1; c = prev[c]) len++;

            int[] path = new int[len];
            int idx = len - 1;
            for (int c = goal; c != -1; c = prev[c])
                path[idx--] = c;

            return path;
        }
    }
}
