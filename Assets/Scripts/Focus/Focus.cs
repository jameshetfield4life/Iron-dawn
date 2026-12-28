using System;
using System.Collections.Generic;
using UnityEngine;

namespace IronDawn
{
    public class Eff
    {
        public string text;
        public Action<Country> apply;
        public Eff(string t, Action<Country> a) { text = t; apply = a; }
    }

    public static class E
    {
        static readonly Dictionary<string, string> ModNames = new Dictionary<string, string>
        {
            {"mil_output","Askeri fabrika verimi"},{"construction_speed","İnşaat hızı"},{"army_attack","Ordu saldırı gücü"},
            {"army_defense","Ordu savunma gücü"},{"army_org","Ordu morali"},{"army_speed","Ordu hareket hızı"},
            {"pp_gain","Günlük siyasi güç"},{"manpower_gain","İnsan gücü artışı"},{"focus_speed","Odak hızı"},
            {"research_speed","Araştırma hızı"},{"arm_attack","Zırhlı saldırı"},{"air_attack","Hava gücü"},{"nav_attack","Deniz gücü"},{"stab_gain","Aylık istikrar artışı"},{"ws_gain","Aylık savaş desteği artışı"}
        };

        public static Eff PP(float n) { return new Eff(U.Sign(n, "0") + " Siyasi Güç", c => c.pp += n); }
        public static Eff Mp(float n) { return new Eff(U.Sign(n, "0") + "K İnsan Gücü", c => c.manpower += n); }
        public static Eff Stab(float f) { return new Eff("İstikrar " + U.Sign(f * 100f, "0") + "%", c => c.stability = Mathf.Clamp01(c.stability + f)); }
        public static Eff War(float f) { return new Eff("Savaş desteği " + U.Sign(f * 100f, "0") + "%", c => c.warSupport = Mathf.Clamp01(c.warSupport + f)); }
        public static Eff Flag(string f) { return new Eff(null, c => c.flags.Add(f)); }
        public static Eff Note(string t) { return new Eff(t, c => { }); }
        public static Eff Ideo(Ideology i) { return new Eff("İdeoloji: " + U.IdeoName(i), c => c.ideology = i); }
        public static Eff Fire(string id) { return new Eff(null, c => Events.Fire(id, c)); }

        public static Eff Mod(string key, float v)
        {
            string name; if (!ModNames.TryGetValue(key, out name)) name = key;
            string val = key == "pp_gain" ? U.Sign(v, "0.##") : U.Sign(v * 100f, "0") + "%";
            return new Eff(name + " " + val, c => c.AddMod(key, v));
        }

        public static Eff Civ(int n) { return new Eff("+" + n + " Sivil Fabrika", c => AddFactories(c, false, n)); }
        public static Eff Mil(int n) { return new Eff("+" + n + " Askeri Fabrika", c => AddFactories(c, true, n)); }

        // kind: 2 kale, 3 altyapi, 4 hava ussu, 5 liman; en onemli n eyalete birer seviye
        public static Eff Works(int kind, int n)
        {
            return new Eff(n + " eyalette +1 " + Construction.Names[kind], c =>
            {
                var own = Game.OwnedBy(c.tag);
                own.RemoveAll(p => p.controller != c.tag || (kind == 5 && !p.coastal) || (kind == 2 ? p.fort : kind == 3 ? p.infra : kind == 4 ? p.airbase : p.port) >= 5);
                Func<Province, float> score = p =>
                {
                    float v = p.vp + p.ind;
                    if (kind == 2) foreach (int m in p.nb) { var q = Game.provs[m]; if (!q.IsSea && q.owner != c.tag && !Game.Allied(c.tag, q.owner)) { v += 100f; break; } }
                    return v;
                };
                own.Sort((a, b) => score(b).CompareTo(score(a)));
                for (int i = 0; i < n && i < own.Count; i++) { var p = own[i]; if (kind == 2) p.fort++; else if (kind == 3) p.infra++; else if (kind == 4) p.airbase++; else p.port++; }
            });
        }

        public static Eff Divs(UnitType t, int n)
        {
            return new Eff("+" + n + " hazır " + U.UnitName(t), c => c.pool[(int)t] += n);
        }

        public static Eff DeclareWar(string tag)
        {
            var d = CountryDefs.Get(tag);
            return new Eff((d != null ? d.name : tag) + " devletine savaş ilan edilir", c =>
            {
                var t = Game.C(tag);
                if (t != null && t.alive) { string e = Sim.DeclareWar(c, t); if (e != null) Game.NotifyFor(c, e, 2); }
            });
        }

        public static Eff Annex(string tag)
        {
            var d = CountryDefs.Get(tag);
            return new Eff((d != null ? d.name : tag) + " ilhak edilir", c =>
            {
                var t = Game.C(tag);
                if (t != null && t.alive) Sim.Annex(c, t);
            });
        }

        public static Eff Ally(string tag)
        {
            var d = CountryDefs.Get(tag);
            return new Eff((d != null ? d.name : tag) + " ittifaka katılır", c =>
            {
                var t = Game.C(tag);
                if (t == null || !t.alive || t.faction == c.faction && c.faction != null) return;
                if (t.faction != null) Sim.LeaveFaction(t);
                Sim.JoinFaction(t, c);
            });
        }

        public static Eff JoinLeader(string leaderTag)
        {
            var d = CountryDefs.Get(leaderTag);
            return new Eff((d != null ? d.name : leaderTag) + " öncülüğündeki ittifaka katılırsınız", c =>
            {
                var l = Game.C(leaderTag);
                if (l == null || !l.alive) return;
                if (c.faction != null) Sim.LeaveFaction(c);
                Sim.JoinFaction(c, l);
            });
        }

        public static Eff Guarantee(string tag)
        {
            var d = CountryDefs.Get(tag);
            return new Eff((d != null ? d.name : tag) + " bağımsızlığı garanti edilir", c => c.guarantees.Add(tag));
        }

        public static Eff Transfer(string fromTag, string key, string label)
        {
            return new Eff(label, c => Sim.TransferByName(fromTag, key, c));
        }

        public static void AddFactories(Country c, bool military, int n)
        {
            var own = Game.OwnedBy(c.tag);
            own.RemoveAll(p => p.controller != c.tag);
            own.Sort((a, b) => b.ind.CompareTo(a.ind));
            int i = 0, guard = 0;
            while (n > 0 && own.Count > 0 && guard++ < 500)
            {
                var p = own[i % own.Count]; i++;
                if (p.civ + p.mil >= 12) continue;
                if (military) p.mil++; else p.civ++;
                n--;
            }
            Sim.RecalcFactories();
        }
    }

    public class Focus
    {
        public string id, name, desc;
        public float x, y;
        public int days = 35;
        public FocusCat cat;
        public string[] allOf = new string[0];
        public string[] anyOf = new string[0];
        public string[] mutex = new string[0];
        public Func<Country, bool> cond;
        public string condText;
        public DateTime aiFrom; // gercek senaryoda yapay zeka bu tarihten once secmez
        public List<Eff> effects = new List<Eff>();

        public Focus Needs(params string[] ids) { allOf = ids; return this; }
        public Focus Any(params string[] ids) { anyOf = ids; return this; }
        public Focus Excl(params string[] ids) { mutex = ids; return this; }
        public Focus When(Func<Country, bool> c, string text) { cond = c; condText = text; return this; }
        public Focus Fx(params Eff[] e) { effects.AddRange(e); return this; }
        public Focus From(int y, int m, int d) { aiFrom = new DateTime(y, m, d); return this; }
        public Focus Desc(string d) { desc = d; return this; }
    }

    public class FocusTree
    {
        public string id, title;
        public List<Focus> list = new List<Focus>();
        public Dictionary<string, Focus> map = new Dictionary<string, Focus>();
        public List<string> aiOrder = new List<string>();

        public Focus Add(string fid, string name, FocusCat cat, float x, float y, int days = 35)
        {
            var f = new Focus { id = fid, name = name, cat = cat, x = x, y = y, days = days };
            list.Add(f); map[fid] = f; return f;
        }
    }

    public static class FocusTrees
    {
        static Dictionary<string, FocusTree> trees;

        static void Init()
        {
            if (trees != null) return;
            trees = new Dictionary<string, FocusTree>();
            trees["GER"] = FocusTreeGER.Build();
            trees["TUR"] = FocusTreeTUR.Build();
            trees["GEN"] = FocusTreeGEN.Build();
            trees["SOV"] = FocusTreeSOV.Build();
            trees["USA"] = FocusTreeUSA.Build();
            trees["ENG"] = FocusTreeENG.Build();
            trees["FRA"] = FocusTreeFRA.Build();
            trees["ITA"] = FocusTreeITA.Build();
            trees["POL"] = FocusTreePOL.Build();
            foreach (var t in trees.Values) FocusExtra.Extend(t);
        }

        public static FocusTree Tree(string id) { Init(); FocusTree t; return trees.TryGetValue(id, out t) ? t : trees["GEN"]; }

        public static Focus Get(string treeId, string focusId)
        {
            Focus f; return Tree(treeId).map.TryGetValue(focusId, out f) ? f : null;
        }

        public static string WhyLocked(Country c, Focus f)
        {
            if (c.doneFocus.Contains(f.id)) return "Zaten tamamlandı.";
            if (c.curFocus == f.id) return "Şu anda yürütülüyor.";
            foreach (var m in f.mutex) if (c.doneFocus.Contains(m)) return "Karşıt bir odak seçildi.";
            var tree = Tree(c.focusTree);
            foreach (var a in f.allOf) if (!c.doneFocus.Contains(a)) return "Önce gerekli: " + tree.map[a].name;
            if (f.anyOf.Length > 0)
            {
                bool ok = false; foreach (var a in f.anyOf) if (c.doneFocus.Contains(a)) { ok = true; break; }
                if (!ok) return "Gerekli (biri): " + tree.map[f.anyOf[0]].name + (f.anyOf.Length > 1 ? " vb." : "");
            }
            if (f.cond != null && !f.cond(c)) return f.condText ?? "Koşul sağlanmıyor.";
            return null;
        }

        public static bool IsBlockedByMutex(Country c, Focus f)
        {
            foreach (var m in f.mutex) if (c.doneFocus.Contains(m)) return true;
            return false;
        }

        public static Focus AiPick(Country c)
        {
            var tree = Tree(c.focusTree);
            if (Game.historical) foreach (var id in tree.aiOrder)
            {
                Focus f; if (!tree.map.TryGetValue(id, out f)) continue;
                if (Game.date >= f.aiFrom && WhyLocked(c, f) == null) return f;
            }
            if (c.focusTree != "GEN" && Game.historical) return null;
            var avail = new List<Focus>();
            foreach (var f in tree.list) if (WhyLocked(c, f) == null) avail.Add(f);
            return avail.Count > 0 ? avail[Game.rng.Next(avail.Count)] : null;
        }
    }
}
