using System;
using System.Collections.Generic;
using UnityEngine;

namespace IronDawn
{
    public static class Pathfinder
    {
        static float[] dist = new float[1];
        static int[] prev = new int[1];
        static bool[] done = new bool[1];

        static float TerrainCost(Terrain t)
        {
            switch (t)
            {
                case Terrain.Forest: return 1.35f;
                case Terrain.Hills: return 1.5f;
                case Terrain.Mountain: return 2.2f;
                case Terrain.Desert: return 1.25f;
                case Terrain.Marsh: return 1.8f;
                case Terrain.Urban: return 1.1f;
                default: return 1f;
            }
        }

        public static float Dist(Province a, Province b)
        {
            float dx = MapData.WrapDx(a.cx - b.cx), dy = a.cy - b.cy; return Mathf.Sqrt(dx * dx + dy * dy);
        }

        public static float EdgeCost(Province a, Province b, bool sea)
        {
            float d = Dist(a, b) * TerrainCost(b.terrain);
            if (b.IsSea) d *= 0.45f;          // gemiyle nakliye karadan hizli
            if (b.IsSea && !a.IsSea) d += 90f; // yukleme
            return sea ? d + 70f : d;
        }

        public static bool CanEnter(string tag, Province p, bool air)
        {
            if (p.IsSea) return true;
            if (p.owner == tag || p.controller == tag) return true;
            if (Game.Allied(tag, p.owner) || Game.Allied(tag, p.controller)) return true;
            if (air) return false;
            var me = Game.C(tag); if (me != null && (me.access.Contains(p.owner) || me.access.Contains(p.controller))) return true;
            return Game.AtWar(tag, p.owner) || Game.AtWar(tag, p.controller);
        }

        static void Prep()
        {
            int n = Game.provs.Length;
            if (dist.Length != n) { dist = new float[n]; prev = new int[n]; done = new bool[n]; }
            for (int i = 0; i < n; i++) { dist[i] = float.MaxValue; prev[i] = -1; done[i] = false; }
        }

        // Hedef saglanirsa en yakin hedefe kadar dijkstra. goal==null ise to kullanilir.
        static List<int> Run(string tag, int from, int to, Func<Province, bool> goal, float maxCost, UnitType type)
        {
            Prep();
            bool air = type == UnitType.Air;
            bool navy = type == UnitType.Navy;
            var heap = new List<KeyValuePair<float, int>>();
            dist[from] = 0; Push(heap, 0f, from);
            int found = -1;
            while (heap.Count > 0)
            {
                var top = Pop(heap); int u = top.Value;
                if (done[u]) continue; done[u] = true;
                if (u != from && ((goal == null && u == to) || (goal != null && goal(Game.provs[u])))) { found = u; break; }
                if (dist[u] > maxCost) break;
                var pu = Game.provs[u];
                for (int k = 0; k < pu.nb.Length; k++) { if (navy && !Game.provs[pu.nb[k]].IsSea) continue; Relax(tag, pu, pu.nb[k], u, false, air, heap); }
                if (pu.coastal && !navy)
                    for (int k = 0; k < pu.sea.Length; k++) Relax(tag, pu, pu.sea[k], u, true, air, heap);
            }
            if (found < 0) return null;
            var path = new List<int>();
            for (int v = found; v != from && v >= 0; v = prev[v]) path.Add(v);
            path.Reverse();
            return path;
        }

        static void Relax(string tag, Province pu, int v, int u, bool sea, bool air, List<KeyValuePair<float, int>> heap)
        {
            if (done[v]) return;
            var pv = Game.provs[v];
                        if (!CanEnter(tag, pv, air)) return;
            float nd = dist[u] + EdgeCost(pu, pv, sea);
            if (nd < dist[v]) { dist[v] = nd; prev[v] = u; Push(heap, nd, v); }
        }

        public static List<int> Find(string tag, int from, int to, UnitType type = UnitType.Infantry)
        {
            if (from == to) return new List<int>();
            return Run(tag, from, to, null, float.MaxValue, type);
        }

        public static List<int> Nearest(string tag, int from, Func<Province, bool> goal, float maxCost, UnitType type = UnitType.Infantry)
        {
            return Run(tag, from, -1, goal, maxCost, type);
        }

        public static bool IsSeaStep(int a, int b)
        {
            var pa = Game.provs[a]; if (pa.IsSea) return true; foreach (int n in pa.nb) if (n == b) return false; return true;
        }

        // basit ikili yigin
        static void Push(List<KeyValuePair<float, int>> h, float k, int v)
        {
            h.Add(new KeyValuePair<float, int>(k, v));
            int i = h.Count - 1;
            while (i > 0)
            {
                int p = (i - 1) / 2;
                if (h[p].Key <= h[i].Key) break;
                var t = h[p]; h[p] = h[i]; h[i] = t; i = p;
            }
        }

        static KeyValuePair<float, int> Pop(List<KeyValuePair<float, int>> h)
        {
            var top = h[0]; int last = h.Count - 1;
            h[0] = h[last]; h.RemoveAt(last);
            int i = 0;
            while (true)
            {
                int l = i * 2 + 1, r = l + 1, m = i;
                if (l < h.Count && h[l].Key < h[m].Key) m = l;
                if (r < h.Count && h[r].Key < h[m].Key) m = r;
                if (m == i) break;
                var t = h[m]; h[m] = h[i]; h[i] = t; i = m;
            }
            return top;
        }
    }
}
