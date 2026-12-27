using System;
using System.Collections.Generic;

namespace IronDawn
{
    // oyuncunun ordu gruplari ve cephe emirleri
    [Serializable]
    public class ArmyGroup
    {
        public string name;
        public List<int> divs = new List<int>();
        public string front = "";   // hedef ulke etiketi, bos = cephe emri yok
        public bool attack;
    }

    public static class Command
    {
        public const int MaxGroups = 5;

        public static List<Division> Members(ArmyGroup g)
        {
            var set = new HashSet<int>(g.divs);
            var l = new List<Division>();
            foreach (var d in Game.divisions) if (set.Contains(d.id) && d.owner == Game.playerTag) l.Add(d);
            return l;
        }

        // secim tam olarak bir gruba aitse o grup
        public static ArmyGroup GroupOf(List<Division> sel)
        {
            if (sel.Count == 0) return null;
            foreach (var g in Game.groups)
            {
                bool all = true;
                foreach (var d in sel) if (!g.divs.Contains(d.id)) { all = false; break; }
                if (all) return g;
            }
            return null;
        }

        public static ArmyGroup Create(List<Division> sel)
        {
            if (sel.Count == 0) return null;
            Prune();
            if (Game.groups.Count >= MaxGroups) return null;
            foreach (var d in sel) foreach (var o in Game.groups) o.divs.Remove(d.id);
            Game.groups.RemoveAll(o => o.divs.Count == 0);
            int n = 1; while (Game.groups.Exists(o => o.name == n + ". Ordu")) n++;
            var g = new ArmyGroup { name = n + ". Ordu" };
            foreach (var d in sel) g.divs.Add(d.id);
            Game.groups.Add(g);
            return g;
        }

        public static void Prune()
        {
            var alive = new HashSet<int>();
            foreach (var d in Game.divisions) if (d.owner == Game.playerTag) alive.Add(d.id);
            foreach (var g in Game.groups) g.divs.RemoveAll(id => !alive.Contains(id));
            Game.groups.RemoveAll(g => g.divs.Count == 0);
        }

        static bool Friendly(string tag) { return tag == Game.playerTag || Game.Allied(Game.playerTag, tag); }

        // cephe emri verilebilecek ulkeler: bizimle ya da muttefiklerimizle kara siniri olanlar
        public static List<Country> Neighbors()
        {
            var set = new HashSet<string>();
            for (int i = 1; i < Game.provs.Length; i++)
            {
                var p = Game.provs[i];
                if (p.IsSea || !Friendly(p.controller)) continue;
                foreach (int n in p.nb) { var q = Game.provs[n]; if (!q.IsSea && !Friendly(q.controller)) set.Add(q.controller); }
            }
            var l = new List<Country>();
            foreach (var t in set) { var c = Game.C(t); if (c != null && c.alive) l.Add(c); }
            var me = Game.Player;
            l.Sort((a, b) => me.atWar.Contains(a.tag) != me.atWar.Contains(b.tag) ? (me.atWar.Contains(a.tag) ? -1 : 1) : string.CompareOrdinal(a.name, b.name));
            return l;
        }

        public static List<Province> FrontProvinces(string enemy)
        {
            var l = new List<Province>();
            for (int i = 1; i < Game.provs.Length; i++)
            {
                var p = Game.provs[i];
                if (p.IsSea || !Friendly(p.controller)) continue;
                foreach (int n in p.nb) { var q = Game.provs[n]; if (!q.IsSea && q.controller == enemy) { l.Add(p); break; } }
            }
            return l;
        }

        // her gun: bostaki birlikleri cepheye yay, taarruz emri varsa uygun yere saldir
        public static void Daily()
        {
            var me = Game.Player;
            if (me == null || !me.alive || me.ai || Game.groups.Count == 0) return;
            Prune();
            foreach (var g in Game.groups) if (!string.IsNullOrEmpty(g.front)) Run(g);
        }

        public static void Run(ArmyGroup g)
        {
            var enemy = Game.C(g.front);
            if (enemy == null || !enemy.alive) { g.front = ""; g.attack = false; return; }
            var front = FrontProvinces(g.front);
            if (front.Count == 0) return;
            var mine = Members(g);
            mine.RemoveAll(d => d.type == UnitType.Navy || d.type == UnitType.Air);
            var load = new Dictionary<int, int>();
            foreach (var p in front) load[p.id] = 0;
            var loose = new List<Division>();
            foreach (var d in mine)
            {
                int dest = d.path.Count > 0 ? d.path[d.path.Count - 1] : d.prov;
                if (load.ContainsKey(dest)) load[dest]++;
                else if (d.path.Count == 0 && !d.fighting && d.cooldown <= 0) loose.Add(d);
            }
            // cephe disindakiler en az korunan yere gider
            foreach (var d in loose)
            {
                Province best = null; float bs = float.MaxValue;
                foreach (var p in front)
                {
                    float s = load[p.id] * 1000f + Pathfinder.Dist(Game.provs[d.prov], p);
                    if (s < bs) { bs = s; best = p; }
                }
                if (Sim.OrderMove(new List<Division> { d }, best.id) == null) load[best.id]++;
            }
            // yigilan yerden bos yere kaydir
            int share = Math.Max(1, mine.Count / front.Count);
            foreach (var d in mine)
            {
                if (d.path.Count > 0 || d.fighting || d.cooldown > 0 || !load.ContainsKey(d.prov) || load[d.prov] <= share) continue;
                Province empty = null; float bd = float.MaxValue;
                foreach (var p in front) if (load[p.id] == 0) { float s = Pathfinder.Dist(Game.provs[d.prov], p); if (s < bd) { bd = s; empty = p; } }
                if (empty == null) break;
                if (Sim.OrderMove(new List<Division> { d }, empty.id) == null) { load[d.prov]--; load[empty.id]++; }
            }
            if (!g.attack || !Game.Player.atWar.Contains(g.front)) return;
            foreach (var p in front)
            {
                var ready = mine.FindAll(d => d.prov == p.id && d.path.Count == 0 && !d.fighting && d.cooldown <= 0 && d.org > d.MaxOrg * 0.7f && d.strength > 40f);
                if (ready.Count == 0) continue;
                int target = 0, least = int.MaxValue;
                foreach (int n in p.nb)
                {
                    var q = Game.provs[n];
                    if (q.IsSea || q.controller != g.front) continue;
                    int def = 0; foreach (var o in Game.divisions) if (o.prov == n && o.type != UnitType.Air && Game.AtWar(Game.playerTag, o.owner)) def++;
                    if (def < least) { least = def; target = n; }
                }
                // zayif kaldigimiz yere saldirma
                if (target > 0 && ready.Count >= least) Sim.OrderMove(ready, target);
            }
        }
    }
}
