using System;
using System.Collections.Generic;
using UnityEngine;

namespace IronDawn
{
    public class Tech
    {
        public string id, name, desc, mod;
        public int branch, level, year;
        public float val;
        public float Days { get { return 90f + level * 15f; } }
    }

    // ---------------- arastirma ----------------
    public static class Research
    {
        public static readonly string[] Branches = { "Piyade", "Topçu ve İstihkâm", "Zırhlı", "Hava", "Deniz", "Sanayi" };
        static readonly int[] Years = { 1939, 1940, 1941, 1942, 1944 };
        public static List<Tech> All;
        static Dictionary<string, Tech> map;

        static void Branch(int b, string mod, float val, string effect, params string[] names)
        {
            for (int i = 0; i < names.Length; i++)
            {
                var t = new Tech { id = "t" + b + "_" + i, branch = b, level = i, year = Years[i], name = names[i], mod = mod, val = val, desc = effect };
                All.Add(t); map[t.id] = t;
            }
        }

        public static void Init()
        {
            if (All != null) return;
            All = new List<Tech>(); map = new Dictionary<string, Tech>();
            Branch(0, "inf_both", 0.04f, "Piyade saldırı ve savunma +4%", "Yarı Otomatik Tüfek", "Hafif Makineli Tüfek", "Tanksavar Silahı", "Taarruz Tüfeği", "Gelişmiş Teçhizat");
            Branch(1, "army_attack", 0.03f, "Ordu saldırı gücü +3%", "Sahra Topu", "İstihkâm Köprüleri", "Kundağı Motorlu Top", "Roket Bataryası", "Atış Kontrol Telsizi");
            Branch(2, "arm_both", 0.06f, "Zırhlı saldırı ve savunma +6%", "Hafif Tank", "Orta Tank", "Uzun Namlulu Top", "Eğimli Zırh", "Ağır Tank");
            Branch(3, "air_attack", 0.08f, "Hava gücü +8%", "Tek Kanatlı Avcı", "Pike Bombardıman", "Radar", "Dört Motorlu Bombardıman", "Jet Motoru");
            Branch(4, "nav_attack", 0.08f, "Deniz gücü +8%", "Sonar", "Denizaltı Sürüleri", "Uçak Gemisi", "Gemi Radarı", "Güdümlü Torpido");
            Branch(5, "industry", 0.05f, "Fabrika verimi ve inşaat +5%", "Seri Üretim", "Makine Parkı", "Sentetik Yakıt", "Montaj Hattı", "Hesap Makineleri");
        }

        public static Tech Get(string id) { Init(); Tech t; return id != null && map.TryGetValue(id, out t) ? t : null; }
        public static int Slots(Country c) { return c.major ? 3 : 2; }

        public static string Why(Country c, Tech t)
        {
            if (c.techs.Contains(t.id)) return "Araştırıldı.";
            if (c.researching.Contains(t.id)) return "Araştırılıyor.";
            if (t.level > 0 && !c.techs.Contains("t" + t.branch + "_" + (t.level - 1))) return "Önce alttaki teknoloji gerekli.";
            return null;
        }

        public static float Cost(Tech t)
        {
            int ahead = t.year - Game.date.Year;
            return t.Days * (ahead > 0 ? 1f + ahead * 0.7f : 1f);
        }

        public static string Start(Country c, Tech t)
        {
            string why = Why(c, t); if (why != null) return why;
            if (c.researching.Count >= Slots(c)) return "Tüm araştırma yuvaları dolu.";
            c.researching.Add(t.id); c.researchProg.Add(0f);
            return null;
        }

        public static void Cancel(Country c, string id)
        {
            int i = c.researching.IndexOf(id);
            if (i >= 0) { c.researching.RemoveAt(i); c.researchProg.RemoveAt(i); }
        }

        static void Apply(Country c, Tech t)
        {
            if (t.mod == "inf_both") { c.AddMod("inf_attack", t.val); c.AddMod("inf_defense", t.val); }
            else if (t.mod == "arm_both") { c.AddMod("arm_attack", t.val); c.AddMod("arm_defense", t.val); }
            else if (t.mod == "industry") { c.AddMod("mil_output", t.val); c.AddMod("construction_speed", t.val); }
            else c.AddMod(t.mod, t.val);
        }

        public static void Tick(Country c)
        {
            Init();
            for (int i = c.researching.Count - 1; i >= 0; i--)
            {
                var t = Get(c.researching[i]);
                if (t == null) { c.researching.RemoveAt(i); c.researchProg.RemoveAt(i); continue; }
                c.researchProg[i] += 1f + c.Mod("research_speed");
                if (c.researchProg[i] < Cost(t)) continue;
                c.researching.RemoveAt(i); c.researchProg.RemoveAt(i); c.techs.Add(t.id); Apply(c, t);
                Game.NotifyFor(c, "Araştırma tamamlandı: " + t.name, 1);
            }
            if (c.ai)
                while (c.researching.Count < Slots(c))
                {
                    Tech best = null; float bc = float.MaxValue;
                    foreach (var t in All) if (Why(c, t) == null && Cost(t) + t.branch * 3f < bc) { bc = Cost(t) + t.branch * 3f; best = t; }
                    if (best == null) break;
                    Start(c, best);
                }
        }
    }

    // ---------------- yasalar ve danismanlar ----------------
    public class Advisor { public string id, name, role, mod; public float val; }

    public static class Politics
    {
        public static readonly string[] Conscription = { "Gönüllü Ordu", "Sınırlı Askerlik", "Genel Askerlik", "Topyekûn Seferberlik" };
        public static readonly string[] ConscriptionInfo = { "insan gücü normal", "insan gücü +30%, fabrika -3%", "insan gücü +60%, fabrika -8%", "insan gücü +100%, fabrika -15%" };
        static readonly float[] ConMp = { 0f, 0.3f, 0.6f, 1.0f }, ConEff = { 0f, -0.03f, -0.08f, -0.15f };
        public static readonly string[] Economy = { "Sivil Ekonomi", "Erken Seferberlik", "Savaş Ekonomisi", "Topyekûn Savaş" };
        public static readonly string[] EconomyInfo = { "inşaat +10%", "askeri üretim +8%", "askeri üretim +18%, istikrar düşer", "askeri üretim +30%, istikrar düşer" };
        static readonly float[] EcoMil = { 0f, 0.08f, 0.18f, 0.30f }, EcoCiv = { 0.10f, 0f, -0.05f, -0.15f };
        public const float LawCost = 100f, AdvisorCost = 120f;
        public const int MaxAdvisors = 3;

        public static readonly Advisor[] Advisors =
        {
            new Advisor { id = "ind", name = "Sanayi Bakanı", role = "İnşaat hızı +12%", mod = "construction_speed", val = 0.12f },
            new Advisor { id = "arm", name = "Silah Fabrikatörü", role = "Askeri fabrika verimi +10%", mod = "mil_output", val = 0.10f },
            new Advisor { id = "off", name = "Taarruz Kurmayı", role = "Ordu saldırı gücü +6%", mod = "army_attack", val = 0.06f },
            new Advisor { id = "def", name = "Tahkimat Uzmanı", role = "Ordu savunma gücü +6%", mod = "army_defense", val = 0.06f },
            new Advisor { id = "sci", name = "Bilim Danışmanı", role = "Araştırma hızı +12%", mod = "research_speed", val = 0.12f },
            new Advisor { id = "pro", name = "Propaganda Bakanı", role = "Günlük siyasi güç +0.6", mod = "pp_gain", val = 0.6f },
            new Advisor { id = "air", name = "Hava Komutanı", role = "Hava gücü +12%", mod = "air_attack", val = 0.12f },
            new Advisor { id = "nav", name = "Amiral", role = "Deniz gücü +12%", mod = "nav_attack", val = 0.12f },
            new Advisor { id = "log", name = "Levazım Başkanı", role = "Birlik organizasyonu +8%", mod = "army_org", val = 0.08f },
        };

        public static float Manpower(Country c) { return ConMp[c.conscription]; }
        public static float MilEff(Country c) { return ConEff[c.conscription] + EcoMil[c.economy]; }
        public static float CivEff(Country c) { return EcoCiv[c.economy]; }

        public static string SetLaw(Country c, bool conscription, int v)
        {
            int cur = conscription ? c.conscription : c.economy;
            if (v == cur) return "Bu yasa zaten yürürlükte.";
            if (c.pp < LawCost) return "Yetersiz siyasi güç (" + (int)LawCost + ").";
            if (v >= 2 && c.warSupport < (v == 3 ? 0.55f : 0.3f) && !c.AtWarAny) return "Savaş desteği yetersiz.";
            c.pp -= LawCost; if (conscription) c.conscription = v; else c.economy = v;
            if (v > cur && v >= 2) c.stability = Mathf.Clamp01(c.stability - 0.04f);
            return null;
        }

        public static string Hire(Country c, Advisor a)
        {
            if (c.advisors.Contains(a.id)) return "Zaten görevde.";
            if (c.advisors.Count >= MaxAdvisors) return "En fazla 3 danışman. Önce birini görevden al.";
            if (c.pp < AdvisorCost) return "Yetersiz siyasi güç (" + (int)AdvisorCost + ").";
            c.pp -= AdvisorCost; c.advisors.Add(a.id); c.AddMod(a.mod, a.val);
            return null;
        }

        public static void Fire(Country c, Advisor a) { if (c.advisors.Remove(a.id)) c.AddMod(a.mod, -a.val); }

        public static void AiMonthly(Country c)
        {
            if (!c.ai) return;
            if (c.AtWarAny)
            {
                if (c.economy < 2) SetLaw(c, false, c.economy + 1);
                else if (c.conscription < 2) SetLaw(c, true, c.conscription + 1);
            }
            if (c.pp > AdvisorCost + 150f && c.advisors.Count < 2)
                foreach (var a in Advisors) if (!c.advisors.Contains(a.id) && (a.id == "arm" || a.id == "def" || a.id == "off")) { Hire(c, a); break; }
        }
    }

    // ---------------- kaynaklar ----------------
    public static class Resources3
    {
        public static readonly string[] Names = { "Petrol", "Çelik", "Kauçuk" };
        static readonly Dictionary<string, int[]> own = new Dictionary<string, int[]>
        {
            {"USA", new[]{120,110,4}}, {"SOV", new[]{60,70,0}}, {"GER", new[]{6,70,2}}, {"ENG", new[]{8,40,0}}, {"FRA", new[]{2,30,0}},
            {"ITA", new[]{2,10,0}}, {"JAP", new[]{2,14,0}}, {"ROM", new[]{36,4,0}}, {"TUR", new[]{2,6,0}}, {"SWE", new[]{0,36,0}},
            {"IRN", new[]{28,0,0}}, {"IRQ", new[]{18,0,0}}, {"SAU", new[]{10,0,0}}, {"VEN", new[]{40,4,0}}, {"MEX", new[]{14,4,0}},
            {"HOL", new[]{24,4,40}}, {"MAL", new[]{0,2,70}}, {"SIA", new[]{0,0,24}}, {"RAJ", new[]{4,14,6}}, {"BRA", new[]{0,12,14}},
            {"POL", new[]{4,14,0}}, {"CZE", new[]{0,16,0}}, {"BEL", new[]{0,16,4}}, {"LUX", new[]{0,10,0}}, {"SPR", new[]{0,12,0}},
            {"CAN", new[]{6,18,0}}, {"AST", new[]{0,14,0}}, {"SAF", new[]{0,12,0}}, {"CHI", new[]{0,12,4}}, {"YUG", new[]{0,8,0}}, {"HUN", new[]{2,6,0}},
        };

        public static float Produced(Country c, int r)
        {
            int[] v; float b = own.TryGetValue(c.tag, out v) ? v[r] : (r == 1 ? 2 : 0);
            float total = 0, held = 0;
            for (int i = 1; i < Game.provs.Length; i++)
            {
                var p = Game.provs[i];
                if (p.owner != c.tag) continue;
                float w = 1f + p.ind; total += w; if (p.controller == c.tag) held += w * (1f - p.damage * 0.5f);
            }
            b *= total > 0 ? held / total : 0f;
            if (r == 0 && c.techs.Contains("t5_2")) b += 14;
            return b;
        }

        public static float Demand(Country c, int r)
        {
            float s = 0;
            foreach (var l in c.lines)
            {
                if (r == 0) s += l.factories * (l.type == UnitType.Infantry ? 0f : l.type == UnitType.Navy ? 1.2f : 1.5f);
                else if (r == 1) s += l.factories * (l.type == UnitType.Infantry ? 0.8f : l.type == UnitType.Air ? 1f : 2f);
                else s += l.factories * (l.type == UnitType.Air ? 1f : l.type == UnitType.Armor ? 0.5f : 0f);
            }
            return s;
        }

        // ithalat icin harcanan sivil fabrika ve uretim verimi (0.6..1)
        public static void Balance(Country c)
        {
            float cost = 0, worst = 1f;
            float sea = Warfare.SeaControl(c);
            for (int r = 0; r < 3; r++)
            {
                float dem = Demand(c, r), have = Produced(c, r), lack = Mathf.Max(0f, dem - have);
                if (lack > 0f && c.import)
                {
                    float got = lack * (0.35f + 0.65f * sea);
                    cost += got / 8f; have += got;
                }
                if (dem > 0f) worst = Mathf.Min(worst, Mathf.Clamp01(have / dem));
            }
            c.importCost = Mathf.Min(Mathf.CeilToInt(cost), Mathf.Max(0, c.civ - 1));
            c.resEff = 0.65f + 0.35f * worst;
        }
    }

    // ---------------- diplomasi ekleri ----------------
    public static class Diplomacy2
    {
        public static void AddTension(float v) { Game.tension = Mathf.Clamp(Game.tension + v, 0f, 100f); }

        public static string Pact(Country a, Country b)
        {
            if (Game.AtWar(a.tag, b.tag)) return "Savaş halindesiniz.";
            if (a.pacts.Contains(b.tag)) return "Zaten saldırmazlık paktınız var.";
            if (a.pp < 40f) return "Yetersiz siyasi güç (40).";
            var def = CountryDefs.Get(b.tag);
            if (Array.IndexOf(def.rivals, a.tag) >= 0 && b.ideology != a.ideology) return b.name + " teklifi reddetti.";
            a.pp -= 40f; a.pacts.Add(b.tag); b.pacts.Add(a.tag);
            return null;
        }

        public static string Aid(Country a, Country b)
        {
            if (Game.AtWar(a.tag, b.tag)) return "Savaş halindesiniz.";
            if (a.pool[0] <= 0 && a.pool[1] <= 0 && a.pool[2] <= 0) return "Depoda gönderecek teçhizat yok.";
            int i = a.pool[0] > 0 ? 0 : (a.pool[1] > 0 ? 1 : 2);
            a.pool[i]--; b.pool[i]++;
            return null;
        }

        public static string Improve(Country a, Country b)
        {
            if (a.pp < 25f) return "Yetersiz siyasi güç (25).";
            a.pp -= 25f; b.AddOpinion(a.tag, 15);
            return null;
        }

        public static string Access(Country a, Country b)
        {
            if (a.access.Contains(b.tag)) return "Geçiş hakkınız zaten var.";
            if (Game.AtWar(a.tag, b.tag)) return "Savaş halindesiniz.";
            if (b.Opinion(a.tag) < 30 && a.ideology != b.ideology) return b.name + " reddetti. Önce ilişkileri geliştir.";
            a.access.Add(b.tag); return null;
        }

        public static string Puppet(Country a, Country b)
        {
            if (b.major || b.overlord != null) return "Bu ülke kuklalaştırılamaz.";
            if (b.Opinion(a.tag) < 45) return b.name + " reddetti (ilişki 45 gerekli).";
            if (Game.Power(a) < Game.Power(b) * 3f) return "Yeterince güçlü değilsiniz.";
            string msg;
            b.overlord = a.tag; b.ideology = a.ideology;
            if (b.faction != null) Sim.LeaveFaction(b);
            Sim.JoinFaction(b, a); AddTension(4f);
            msg = null; return msg;
        }
    }
}
