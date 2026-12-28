using System;
using System.Collections.Generic;
using UnityEngine;

namespace IronDawn
{
    // ---------------- generaller ----------------
    public class General
    {
        public string id, tag, name, trait;
        public float atk, def, spd, log;   // saldiri, savunma, hiz, ikmal/organizasyon bonuslari
        public int baseLevel = 1;
    }

    public static class Generals
    {
        static List<General> all;
        static void G(string tag, string name, int lvl, string trait)
        {
            var g = new General { id = tag + ":" + name, tag = tag, name = name, trait = trait, baseLevel = lvl };
            switch (trait)
            {
                case "Zırh Ustası": g.atk = 0.10f; g.spd = 0.15f; break;
                case "Savunma Dehası": g.def = 0.18f; break;
                case "Taarruz Uzmanı": g.atk = 0.15f; break;
                case "Lojistik Uzmanı": g.log = 0.25f; g.def = 0.04f; break;
                case "Hızlı Manevra": g.spd = 0.22f; g.atk = 0.04f; break;
                default: g.atk = 0.07f; g.def = 0.07f; break;
            }
            all.Add(g);
        }

        static void Init()
        {
            if (all != null) return;
            all = new List<General>();
            G("GER", "Erwin Rommel", 4, "Zırh Ustası"); G("GER", "Heinz Guderian", 4, "Hızlı Manevra"); G("GER", "Erich von Manstein", 5, "Taarruz Uzmanı"); G("GER", "Walter Model", 3, "Savunma Dehası"); G("GER", "Gerd von Rundstedt", 3, "Lojistik Uzmanı");
            G("TUR", "Fevzi Çakmak", 4, "Savunma Dehası"); G("TUR", "Kazım Orbay", 3, "Lojistik Uzmanı"); G("TUR", "Fahrettin Altay", 3, "Hızlı Manevra"); G("TUR", "Asım Gündüz", 2, "Kurmay"); G("TUR", "Salih Omurtak", 2, "Taarruz Uzmanı");
            G("SOV", "Georgi Jukov", 5, "Taarruz Uzmanı"); G("SOV", "Konstantin Rokossovski", 4, "Hızlı Manevra"); G("SOV", "İvan Konev", 3, "Zırh Ustası"); G("SOV", "Aleksandr Vasilevski", 3, "Lojistik Uzmanı");
            G("USA", "George Patton", 4, "Zırh Ustası"); G("USA", "Dwight Eisenhower", 4, "Lojistik Uzmanı"); G("USA", "Omar Bradley", 3, "Kurmay"); G("USA", "Douglas MacArthur", 3, "Taarruz Uzmanı");
            G("ENG", "Bernard Montgomery", 4, "Savunma Dehası"); G("ENG", "Harold Alexander", 3, "Kurmay"); G("ENG", "William Slim", 3, "Lojistik Uzmanı"); G("ENG", "Archibald Wavell", 2, "Hızlı Manevra");
            G("FRA", "Charles de Gaulle", 3, "Zırh Ustası"); G("FRA", "Maurice Gamelin", 2, "Savunma Dehası"); G("FRA", "Philippe Leclerc", 3, "Hızlı Manevra");
            G("ITA", "Giovanni Messe", 3, "Kurmay"); G("ITA", "Italo Balbo", 2, "Hızlı Manevra"); G("ITA", "Rodolfo Graziani", 1, "Lojistik Uzmanı");
            G("JAP", "Tomoyuki Yamashita", 4, "Taarruz Uzmanı"); G("JAP", "Tadamichi Kuribayashi", 3, "Savunma Dehası"); G("JAP", "Hitoshi Imamura", 2, "Kurmay");
            G("POL", "Władysław Anders", 3, "Hızlı Manevra"); G("POL", "Stanisław Maczek", 3, "Zırh Ustası"); G("POL", "Tadeusz Kutrzeba", 2, "Savunma Dehası");
            G("CHI", "Li Zongren", 2, "Savunma Dehası"); G("CHI", "Bai Chongxi", 3, "Kurmay");
            G("FIN", "Carl G. Mannerheim", 5, "Savunma Dehası"); G("ROM", "Petre Dumitrescu", 2, "Kurmay"); G("HUN", "Géza Lakatos", 2, "Savunma Dehası"); G("SPR", "Juan Yagüe", 2, "Taarruz Uzmanı"); G("YUG", "Dušan Simović", 2, "Kurmay"); G("GRE", "Alexandros Papagos", 3, "Savunma Dehası");
        }

        static readonly string[] GenericNames = { "Kurmay General", "Cephe Generali", "Tümen Komutanı" };

        public static List<General> For(string tag)
        {
            Init();
            var l = all.FindAll(g => g.tag == tag);
            if (l.Count == 0)
            {
                string[] traits = { "Kurmay", "Savunma Dehası", "Taarruz Uzmanı" };
                for (int i = 0; i < 3; i++) G(tag, GenericNames[i], 1, traits[i]);
                l = all.FindAll(g => g.tag == tag);
            }
            return l;
        }

        public static General Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            int i = id.IndexOf(':'); if (i < 0) return null;
            return For(id.Substring(0, i)).Find(g => g.id == id);
        }

        public static int Level(General g)
        {
            float xp; Game.generalXp.TryGetValue(g.id, out xp);
            return Mathf.Min(9, g.baseLevel + (int)Mathf.Sqrt(xp / 40f));
        }

        public static float Scale(General g) { return 0.75f + Level(g) * 0.1f; }

        // tumene komuta eden general (oyuncu: ordusuna atanan; yapay zeka: en iyi generalin kucuk etkisi)
        public static General Of(Division d, out float k)
        {
            k = 1f;
            var c = Game.C(d.owner);
            if (c == null) return null;
            if (!c.ai)
            {
                var grp = Game.groups.Find(x => x.divs.Contains(d.id));
                var g = grp != null ? Get(grp.general) : null;
                if (g != null) k = Scale(g);
                return g;
            }
            var l = For(c.tag); k = 0.45f;
            return l.Count > 0 ? l[0] : null;
        }

        public static void Gain(Division d, float amount)
        {
            var grp = Game.groups.Find(x => x.divs.Contains(d.id));
            if (grp == null || string.IsNullOrEmpty(grp.general)) return;
            float xp; Game.generalXp.TryGetValue(grp.general, out xp);
            Game.generalXp[grp.general] = xp + amount;
        }
    }

    // ---------------- tumen tasarimcisi ----------------
    public static class Battalion
    {
        public const int Count = 7;
        public static readonly string[] Names = { "Piyade", "Topçu", "Tank", "Motorize", "İstihkâm", "Uçaksavar", "Paraşütçü" };
        public static readonly string[] Info = { "ucuz, iyi savunur", "yüksek saldırı", "güçlü ve hızlı", "hızlı hareket", "nehir ve kale aşar", "hava hasarını azaltır", "havadan indirme" };
        //                                  piy    top    tank   mot   istih  ucsv  para
        public static readonly float[] Atk = { 1.2f, 3.2f, 5.6f, 1.6f, 0.9f, 0.5f, 1.4f };
        public static readonly float[] Def = { 2.2f, 1.2f, 1.9f, 1.8f, 1.8f, 1.0f, 1.6f };
        public static readonly float[] Org = { 7.5f, 2f, 4.5f, 6f, 4f, 2f, 8f };
        public static readonly float[] Manpower = { 3.2f, 2f, 2f, 3.2f, 2f, 1.6f, 3.2f };
        public static readonly float[] Speed = { 11f, 11f, 22f, 20f, 11f, 11f, 11f };
    }

    [Serializable]
    public class Template
    {
        public string name;
        public int[] bat = new int[Battalion.Count];
        public int Total { get { int n = 0; for (int i = 0; i < bat.Length; i++) n += bat[i]; return n; } }
        public UnitType Base { get { return bat[2] >= 3 ? UnitType.Armor : UnitType.Infantry; } }
        float Sum(float[] a) { float s = 0; for (int i = 0; i < bat.Length; i++) s += a[i] * bat[i]; return s; }
        public float Atk { get { return 2f + Sum(Battalion.Atk); } }
        public float Def { get { return 3f + Sum(Battalion.Def); } }
        public float Org { get { return Mathf.Clamp(Total == 0 ? 30f : Sum(Battalion.Org) / Total * 8f, 25f, 70f); } }
        public float Manpower { get { return Mathf.Max(8f, Sum(Battalion.Manpower)); } }
        public float Speed
        {
            get
            {
                if (bat[0] + bat[6] > 0) return 11f + (bat[3] + bat[2]) * 0.4f;
                return bat[2] == 0 ? 20f : 22f;
            }
        }
        public int Engineers { get { return bat[4]; } }
        public int AntiAir { get { return bat[5]; } }
        public bool Para { get { return bat[6] >= 4; } }

        public static List<Template> Defaults()
        {
            return new List<Template>
            {
                new Template { name = "Piyade Tümeni", bat = new[] { 7, 0, 0, 0, 0, 0, 0 } },
                new Template { name = "Zırhlı Tümen", bat = new[] { 0, 0, 4, 2, 0, 0, 0 } },
                new Template { name = "Motorize Tümen", bat = new[] { 0, 1, 0, 6, 0, 0, 0 } },
                new Template { name = "Paraşütçü Tümeni", bat = new[] { 0, 0, 0, 0, 1, 0, 6 } },
            };
        }
    }

    public static class Warfare
    {
        public const int MissionAuto = 0, MissionSuperiority = 1, MissionSupport = 2, MissionBomb = 3, MissionNaval = 4;
        public static readonly string[] MissionNames = { "Serbest", "Hava Üstünlüğü", "Yakın Destek", "Stratejik Bombardıman", "Deniz Taarruzu" };
        public static int AirRange = 2;

        // hedefe bir-iki eyalet mesafedeki hava gucu
        static bool Near(int from, int target)
        {
            if (from == target) return true;
            var a = Game.provs[from].pos; var b = Game.provs[target].pos;
            float dx = a.x - b.x, dz = a.z - b.z; return dx * dx + dz * dz < 14f * 14f;
        }

        public static float AirPower(List<string> owners, int prov, int mission)
        {
            float s = 0f;
            for (int i = 0; i < Game.divisions.Count; i++)
            {
                var d = Game.divisions[i];
                if (d.type != UnitType.Air || d.strength < 20f || owners.IndexOf(d.owner) < 0) continue;
                if (d.mission != mission && d.mission != MissionAuto) continue;
                if (!Near(d.prov, prov)) continue;
                var c = Game.C(d.owner);
                float v = d.strength / 100f * (1f + c.Mod("air_attack")) * (d.mission == MissionAuto ? 0.7f : 1f);
                v *= 1f + 0.08f * Game.provs[d.prov].airbase;
                s += v;
            }
            return s;
        }

        // muharebede hava carpani: yakin destek * hava ustunlugu
        public static void AirModifiers(List<string> att, List<string> def, int prov, out float a, out float b, out float superiority)
        {
            float supA = AirPower(att, prov, MissionSuperiority), supD = AirPower(def, prov, MissionSuperiority);
            float casA = AirPower(att, prov, MissionSupport), casD = AirPower(def, prov, MissionSupport);
            superiority = (supA + 0.01f) / (supA + supD + 0.02f);
            a = 1f + Mathf.Min(0.45f, 0.1f * casA * (0.4f + 1.2f * superiority));
            b = 1f + Mathf.Min(0.45f, 0.1f * casD * (0.4f + 1.2f * (1f - superiority)));
        }

        // denizde toplam guc (dusman filolari)
        public static float NavalPower(Country c)
        {
            float s = 0f;
            foreach (var d in Game.divisions)
                if (d.type == UnitType.Navy && d.owner == c.tag) s += d.strength / 100f * (1f + c.Mod("nav_attack"));
            return s;
        }

        // 0..1 : dusman donanmalarina karsi deniz hakimiyeti (savas yoksa 1)
        public static float SeaControl(Country c)
        {
            if (!c.AtWarAny) return 1f;
            float mine = 0f, theirs = 0f;
            foreach (var d in Game.divisions)
            {
                if (d.type != UnitType.Navy) continue;
                if (Game.Allied(c.tag, d.owner)) mine += d.strength; else if (c.atWar.Contains(d.owner)) theirs += d.strength;
            }
            if (theirs <= 0f) return 1f;
            return mine / (mine + theirs);
        }

        public static float EnemyFleetAt(string tag, int sea)
        {
            float s = 0f;
            foreach (var d in Game.divisions)
                if (d.type == UnitType.Navy && d.prov == sea && Game.AtWar(tag, d.owner)) s += d.strength / 100f;
            return s;
        }

        // gunluk: nakliye baskini, stratejik bombardiman, plan birikimi, general deneyimi
        public static void Daily()
        {
            for (int i = 0; i < Game.divisions.Count; i++)
            {
                var d = Game.divisions[i];
                if (d.paraCooldown > 0) d.paraCooldown--;
                var p = Game.provs[d.prov];
                if (d.type != UnitType.Navy && d.type != UnitType.Air && p.IsSea)
                {
                    float f = EnemyFleetAt(d.owner, d.prov);
                    if (f > 0f) { float h = Mathf.Min(6f, f * 2.5f); d.strength = Mathf.Max(1f, d.strength - h); Game.C(d.owner).losses += h * 0.2f; }
                }
                if (d.fighting) Generals.Gain(d, 0.6f);
                if (d.type == UnitType.Air && d.path.Count == 0 && d.strength >= 25f && (d.mission == MissionBomb || d.mission == MissionNaval)) AirStrike(d);
            }
            foreach (var g in Game.groups)
            {
                if (g.target > 0 && !g.attack) g.plan = Mathf.Min(1f, g.plan + 0.05f);
                else if (g.attack) g.plan = Mathf.Max(0f, g.plan - 0.02f);
                else g.plan = 0f;
            }
        }

        static void AirStrike(Division d)
        {
            var c = Game.C(d.owner);
            if (!c.AtWarAny) return;
            int best = -1; float bestV = 0f;
            if (d.mission == MissionBomb)
            {
                for (int i = 1; i < Game.provs.Length; i++)
                {
                    var p = Game.provs[i];
                    if (p.IsSea || !c.atWar.Contains(p.controller) || p.civ + p.mil + p.vp <= 0 || !Near(d.prov, i)) continue;
                    float v = p.civ + p.mil * 1.5f + p.vp * 0.3f;
                    if (v > bestV) { bestV = v; best = i; }
                }
                if (best < 0) return;
                var t = Game.provs[best]; var ec = Game.C(t.controller);
                t.damage = Mathf.Min(1f, t.damage + 0.025f * d.strength / 100f * (1f + c.Mod("air_attack")));
                if (ec != null) ec.warSupport = Mathf.Clamp01(ec.warSupport - 0.0006f);
                Game.RaiseStrike(best);
            }
            else
            {
                foreach (var e in Game.divisions)
                {
                    if (e.type != UnitType.Navy || !c.atWar.Contains(e.owner) || !Near(d.prov, e.prov)) continue;
                    e.strength -= 1.4f * d.strength / 100f; Game.RaiseStrike(e.prov); break;
                }
            }
            d.strength -= 0.12f;
        }

        // parasut: paraşütcu tumeni, bos dusman eyaletine indirme
        public static string CanParadrop(Division d, int target)
        {
            var c = Game.C(d.owner);
            if (d.tmpl == null || !d.tmpl.Para) return "Yalnızca paraşütçü tümeni (en az 4 paraşütçü taburu) indirilebilir.";
            if (d.paraCooldown > 0) return "Tümen " + d.paraCooldown + " gün daha hazırlanıyor.";
            if (d.fighting || d.org < d.MaxOrg * 0.6f) return "Tümen dinlenmiş olmalı.";
            bool plane = Game.divisions.Exists(x => x.owner == d.owner && x.type == UnitType.Air && x.strength > 30f);
            if (!plane) return "İndirme için hava filosu gerekli.";
            var p = Game.provs[target];
            if (p.IsSea || !c.atWar.Contains(p.controller)) return "Hedef düşman toprağı olmalı.";
            var a = Game.provs[d.prov].pos;
            if ((p.pos.x - a.x) * (p.pos.x - a.x) + (p.pos.z - a.z) * (p.pos.z - a.z) > 30f * 30f) return "Hedef menzil dışında.";
            foreach (var e in Game.divisions) if (e.prov == target && e.type != UnitType.Air && Game.AtWar(d.owner, e.owner)) return "Hedefte düşman birliği var.";
            return null;
        }

        public static string Paradrop(Division d, int target)
        {
            string why = CanParadrop(d, target);
            if (why != null) return why;
            d.prov = target; d.path.Clear(); d.prog = 0; d.org = d.MaxOrg * 0.35f; d.paraCooldown = 30;
            Sim.Capture(Game.provs[target], d.owner);
            Game.RaiseDivisions();
            return null;
        }
    }
}
