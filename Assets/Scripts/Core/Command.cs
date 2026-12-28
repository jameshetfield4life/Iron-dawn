using System;
using System.Collections.Generic;

namespace IronDawn
{
    // oyuncunun ordu gruplari ve cephe emirleri
    [Serializable]
    public class ArmyGroup
    {
        public string general = "";
        public float plan;
        public string name;
        public List<int> divs = new List<int>();
        public string front = "";   // hedef ulke etiketi, bos = cephe emri yok
        public bool attack;
        public int target;          // taarruz okunun ucu (eyalet), 0 = yok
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

        // bir eyalete dokunarak / ok cizerek cephe kur; sonuc mesaji dondurur, basarisizsa null
        public static string SetFront(ArmyGroup g, int provId)
        {
            var p = Game.provs[provId];
            string tag = p.IsSea ? null : p.controller;
            if (tag == null || Friendly(tag)) return null;
            if (!Neighbors().Exists(c => c.tag == tag)) return null;
            g.front = tag; g.attack = false; g.target = 0;
            Run(g);
            return g.name + " " + Game.C(tag).name + " sınırına yayılıyor.";
        }

        public static string SetArrow(ArmyGroup g, int provId)
        {
            var p = Game.provs[provId];
            if (p.IsSea || Friendly(p.controller)) return null;
            var near = Neighbors();
            string tag = p.controller;
            if (!near.Exists(c => c.tag == tag)) return null;
            g.front = tag; g.target = provId; g.attack = Game.Player.atWar.Contains(tag);
            Run(g);
            return g.name + (g.attack ? " " + p.name + " yönüne taarruza geçiyor." : " " + p.name + " yönünde hazırlanıyor (savaşta değilsiniz).");
        }

        // her gun: birlikleri cepheye esit dagit, taarruz emri varsa uygun yere saldir
        public static void Daily()
        {
            var me = Game.Player;
            if (me == null || !me.alive || me.ai || Game.groups.Count == 0) return;
            Prune();
            foreach (var g in Game.groups) if (!string.IsNullOrEmpty(g.front)) Run(g);
        }

        // sinir eyaletlerini komsuluk sirasina dizer
        static List<Province> Chain(List<Province> front)
        {
            var left = new List<Province>(front);
            Province cur = left[0];
            foreach (var p in left) if (p.cy - p.cx < cur.cy - cur.cx) cur = p;
            var o = new List<Province>();
            while (true)
            {
                o.Add(cur); left.Remove(cur);
                if (left.Count == 0) return o;
                Province best = left[0]; float bd = float.MaxValue;
                foreach (var p in left) { float d = Pathfinder.Dist(cur, p); if (d < bd) { bd = d; best = p; } }
                cur = best;
            }
        }

        public static void Run(ArmyGroup g)
        {
            var enemy = Game.C(g.front);
            if (enemy == null || !enemy.alive) { g.front = ""; g.attack = false; g.target = 0; return; }
            if (g.target > 0 && Friendly(Game.provs[g.target].controller)) g.target = 0;
            var front = FrontProvinces(g.front);
            if (front.Count == 0) return;
            front = Chain(front);
            var mine = Members(g);
            mine.RemoveAll(d => d.type == UnitType.Navy || d.type == UnitType.Air);
            int n = mine.Count, m = front.Count;
            if (n == 0) return;

            // kota: ok varsa birliklerin yarisi oka en yakin iki eyalete yigilir
            var quota = new Dictionary<int, int>();
            foreach (var p in front) quota[p.id] = 0;
            int spread = n;
            if (g.target > 0 && n > 1)
            {
                var near = new List<Province>(front);
                var t = Game.provs[g.target];
                near.Sort((a, b) => Pathfinder.Dist(a, t).CompareTo(Pathfinder.Dist(b, t)));
                int push = n / 2; spread = n - push;
                for (int i = 0; i < push; i++) quota[near[i % Math.Min(2, near.Count)].id]++;
            }
            for (int i = 0; i < m; i++) quota[front[i].id] += spread / m;
            int rem = spread % m;
            for (int i = 0; i < rem; i++) quota[front[(int)((i + 0.5f) * m / rem)].id]++;

            // yerinde ya da yolda olanlar kotayi doldurur, kalanlar en yakin bosluga gider
            var loose = new List<Division>();
            foreach (var d in mine)
            {
                int dest = d.fighting || d.path.Count == 0 ? d.prov : d.path[d.path.Count - 1];
                int q;
                if (quota.TryGetValue(dest, out q) && q > 0) quota[dest] = q - 1;
                else if (!d.fighting && d.cooldown <= 0) loose.Add(d);
            }
            while (loose.Count > 0)
            {
                Division bd = null; int bp = 0; float best = float.MaxValue;
                foreach (var p in front)
                {
                    if (quota[p.id] <= 0) continue;
                    foreach (var d in loose) { float dist = Pathfinder.Dist(Game.provs[d.prov], p); if (dist < best) { best = dist; bd = d; bp = p.id; } }
                }
                if (bd == null) break;
                loose.Remove(bd);
                if (Sim.OrderMove(new List<Division> { bd }, bp) == null) quota[bp]--;
            }

            if (!g.attack || !Game.Player.atWar.Contains(g.front)) return;
            foreach (var p in front)
            {
                var ready = mine.FindAll(d => d.prov == p.id && d.path.Count == 0 && !d.fighting && d.cooldown <= 0 && d.org > d.MaxOrg * 0.7f && d.strength > 40f);
                if (ready.Count == 0) continue;
                int target = 0, defAt = 0; float best = float.MaxValue;
                foreach (int nb in p.nb)
                {
                    var q = Game.provs[nb];
                    if (q.IsSea || q.controller != g.front) continue;
                    int def = 0; foreach (var o in Game.divisions) if (o.prov == nb && o.type != UnitType.Air && Game.AtWar(Game.playerTag, o.owner)) def++;
                    float score = g.target > 0 ? Pathfinder.Dist(q, Game.provs[g.target]) + def * 5f : def * 1000f - q.vp;
                    if (score < best) { best = score; target = nb; defAt = def; }
                }
                // cok zayif kaldigimiz yere saldirma
                if (target > 0 && ready.Count * 3 >= defAt * 2) Sim.OrderMove(ready, target);
            }
        }
    }
}
