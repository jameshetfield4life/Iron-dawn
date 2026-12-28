using System;
using System.Collections.Generic;

namespace IronDawn
{
    public class EventOption { public string text; public List<Eff> effects = new List<Eff>(); }
    public class GameEvent
    {
        public string id, title, desc;
        public List<EventOption> options = new List<EventOption>();
        public GameEvent Opt(string text, params Eff[] fx)
        {
            var o = new EventOption { text = text }; o.effects.AddRange(fx); options.Add(o); return this;
        }
    }

    public static class Events
    {
        static Dictionary<string, GameEvent> all;

        static void Init()
        {
            if (all != null) return;
            all = new Dictionary<string, GameEvent>();
            Add(new GameEvent { id = "ger_danzig", title = "Danzig Meselesi", desc = "Berlin, Danzig'in Reich'a katılmasını ve Doğu Prusya ile kesintisiz bağlantı kurulmasını talep etti. Varşova, talebi kesin biçimde reddetti. Londra ve Paris Polonya'ya güvence verdi." }
                .Opt("Diplomasi tükendi.", E.PP(25), E.War(0.05f)));
            Add(new GameEvent { id = "ww2_start", title = "Dünya Karanlığa Giriyor", desc = "1 Eylül 1939. Avrupa'da topçu ateşi gökyüzünü kızıla boyuyor. Büyük savaş başladı." }
                .Opt("Tarih yazılıyor.", E.War(0.05f)));
            Add(new GameEvent { id = "tur_pact", title = "Üçlü İttifak Teklifi", desc = "Ekim 1939. İngiltere ve Fransa, Türkiye ile karşılıklı yardım antlaşması imzalamayı teklif ediyor. Alman Büyükelçisi von Papen ise tarafsızlığın korunmasını öneriyor." }
                .Opt("Müttefiklerle anlaşma imzala.", E.JoinLeader("ENG"), E.PP(75), E.Flag("tr_allied"))
                .Opt("Tarafsız kal, pazarlık yap.", E.Stab(0.05f), E.Mod("pp_gain", 0.10f), E.Flag("tr_neutral")));
            Add(new GameEvent { id = "hatay", title = "Hatay Anavatana Katıldı", desc = "Hatay Meclisi Türkiye'ye katılma kararı aldı. Fransa ile imzalanan antlaşma gereği Hatay, resmen Türk toprağıdır." }
                .Opt("Hayırlı olsun!", E.War(0.05f), E.PP(40)));
            Add(new GameEvent { id = "fall_france", title = "Fransa'nın Çöküşü", desc = "Fransa teslim oldu. Avrupa'nın dengesi sarsıldı." }
                .Opt("Yeni bir çağ.", E.War(0.03f)));
            AddMore();
        }

        static void AddMore()
        {
            Add(new GameEvent { id = "winter_war", title = "Kuzeyde Kış Savaşı", desc = "Kızıl Ordu Finlandiya sınırını geçti. Fin kayak birlikleri kar altındaki ormanlarda direniyor." }
                .Opt("Gelişmeleri izliyoruz.", E.PP(20)));
            Add(new GameEvent { id = "barbarossa", title = "Doğu Cephesi Açıldı", desc = "Alman orduları binlerce kilometrelik cephede Sovyet topraklarına girdi. Savaşın en büyük çarpışması başladı." }
                .Opt("Silah üretimini hızlandır.", E.Mod("mil_output", 0.04f))
                .Opt("Halkı sakinleştir.", E.Stab(0.05f)));
            Add(new GameEvent { id = "pacific", title = "Pasifik Alevler İçinde", desc = "Japonya ile Amerika Birleşik Devletleri artık savaşta. Okyanus, uçak gemilerinin sahnesi." }
                .Opt("Deniz gücüne önem ver.", E.Mod("nav_attack", 0.05f))
                .Opt("Kara ordusuna odaklan.", E.Mod("army_org", 0.03f)));
            Add(new GameEvent { id = "uboat", title = "Konvoylar Tehlikede", desc = "Denizaltılar ticaret yollarını tehdit ediyor. İthalatın güvenliği donanma hakimiyetine bağlı." }
                .Opt("Refakat gemileri yap.", E.Mod("nav_attack", 0.05f))
                .Opt("Karne uygulamasına geç.", E.Stab(-0.02f), E.Mod("mil_output", 0.04f)));
            Add(new GameEvent { id = "ev_strike", title = "Fabrikalarda Grev", desc = "Ağır çalışma koşulları yüzünden silah fabrikalarında işçiler iş bıraktı." }
                .Opt("Ücretleri artır.", E.PP(-30), E.Stab(0.04f))
                .Opt("Grevi yasakla.", E.Stab(-0.04f), E.Mod("mil_output", 0.02f)));
            Add(new GameEvent { id = "ev_harvest", title = "Bereketli Hasat", desc = "Bu yılın hasadı beklentilerin çok üzerinde." }
                .Opt("Halka dağıt.", E.Stab(0.05f))
                .Opt("Stokla ve ihraç et.", E.PP(60)));
            Add(new GameEvent { id = "ev_spy", title = "Casus Yakalandı", desc = "Karşı istihbarat, yabancı bir casus ağını ortaya çıkardı." }
                .Opt("Açık yargılama yap.", E.War(0.05f))
                .Opt("Gizlice geri kullan.", E.PP(45)));
            Add(new GameEvent { id = "ev_volunteer", title = "Gönüllü Akını", desc = "Gençler askerlik şubelerinin önünde kuyruk oluşturuyor." }
                .Opt("Hepsini silah altına al.", E.Mp(60))
                .Opt("Uzmanları fabrikalara ayır.", E.Mp(20), E.Mod("construction_speed", 0.03f)));
            Add(new GameEvent { id = "ev_inventor", title = "Genç Mühendisin Tasarımı", desc = "Genç bir mühendis ordunun dikkatini çeken bir tasarım sundu." }
                .Opt("Projeyi destekle.", E.PP(-25), E.Mod("research_speed", 0.04f))
                .Opt("Teşekkür et ve geç.", E.PP(10)));
            Add(new GameEvent { id = "ev_winterkit", title = "Kış Hazırlığı", desc = "Ordu komutanları kış teçhizatı için ek kaynak istiyor." }
                .Opt("Kaynak ayır.", E.PP(-30), E.Mod("army_defense", 0.02f))
                .Opt("Mevcutla idare edin.", E.War(-0.02f)));
        }

        static bool War2(string a, string b) { return Game.AtWar(a, b); }

        static void News(Country p, string id, bool when, string headline)
        {
            if (!when || !Game.firedEvents.Add(id)) return;
            Game.AddNews(headline, true);
            if (all.ContainsKey(id)) Fire(id, p);
        }

        static void Add(GameEvent e) { all[e.id] = e; }

        public static void Fire(string id, Country c)
        {
            Init();
            GameEvent e; if (!all.TryGetValue(id, out e)) return;
            if (c.tag == Game.playerTag) { Game.RaisePopup(e, c); return; }
            if (e.options.Count > 0) foreach (var fx in e.options[0].effects) fx.apply(c);
        }

        public static void Choose(GameEvent e, int opt, Country c)
        {
            if (opt < 0 || opt >= e.options.Count) return;
            foreach (var fx in e.options[opt].effects) fx.apply(c);
        }

        public static void CheckTriggers()
        {
            Init();
            var p = Game.Player; if (p == null || !p.alive) return;
            if (Game.historical && Game.date >= new DateTime(1939, 9, 1) && Game.firedEvents.Add("ww2_start")) Fire("ww2_start", p);
            var fin = Game.C("FIN"); var jap = Game.C("JAP"); var fra = Game.C("FRA");
            News(p, "winter_war", War2("SOV", "FIN"), "Sovyetler Finlandiya'ya saldırdı.");
            News(p, "barbarossa", War2("GER", "SOV"), "Almanya ile Sovyetler savaşta.");
            News(p, "pacific", War2("JAP", "USA"), "Pasifik'te savaş başladı.");
            News(p, "uboat", p.AtWarAny && Warfare.SeaControl(p) < 0.4f, "Ticaret gemileri batırılıyor.");
            News(p, "n_tension40", Game.tension >= 40f, "Dünya gerginliği tırmanıyor.");
            News(p, "n_tension75", Game.tension >= 75f, "Dünya topyekûn savaşın eşiğinde.");
            News(p, "n_norway", War2("GER", "NOR"), "Norveç fiyortlarında çarpışmalar başladı.");
            News(p, "n_benelux", War2("GER", "HOL") || War2("GER", "BEL"), "Alçak Ülkeler'de cephe açıldı.");
            News(p, "n_balkan", War2("GER", "YUG") || War2("GER", "GRE") || War2("ITA", "GRE"), "Balkanlar ateş altında.");
            News(p, "n_africa", War2("ITA", "ENG"), "Kuzey Afrika çölünde tanklar karşı karşıya.");
            // ara sira ic politika olayi
            if (Game.date.Day == 15 && Game.date.Month % 3 == 0)
            {
                string[] ids = { "ev_strike", "ev_harvest", "ev_spy", "ev_volunteer", "ev_inventor", "ev_winterkit" };
                Fire(ids[Game.rng.Next(ids.Length)], p);
            }
        }
    }

    public static class Historical
    {
        static bool Ai(string t) { var c = Game.C(t); return c != null && c.alive && c.ai; }
        static bool Alive(string t) { var c = Game.C(t); return c != null && c.alive; }
        static void War(string a, string d) { if (Alive(a) && Alive(d)) Sim.DeclareWar(Game.C(a), Game.C(d)); }
        static void Guar(string a, string d) { if (Alive(a) && Alive(d)) Game.C(a).guarantees.Add(d); }
        static void Join(string t, string leader)
        {
            var c = Game.C(t); var l = Game.C(leader);
            if (c == null || l == null || !c.alive || !l.alive || !c.ai) return;
            if (c.faction != null) Sim.LeaveFaction(c);
            Sim.JoinFaction(c, l);
        }

        class Script { public DateTime d; public string id; public Action a; }
        static List<Script> list;

        static void Init()
        {
            if (list != null) return;
            list = new List<Script>();
            S(1939, 3, 15, "czech", () => { if (Ai("GER") && Alive("CZE") && !Game.C("GER").Has("czech_done")) Sim.Annex(Game.C("GER"), Game.C("CZE")); });
            S(1939, 3, 31, "gua_pol", () => { Guar("ENG", "POL"); Guar("FRA", "POL"); });
            S(1939, 4, 7, "albania", () => { if (Ai("ITA") && Alive("ALB")) Sim.Annex(Game.C("ITA"), Game.C("ALB")); });
            S(1939, 4, 13, "gua_balkan", () => { Guar("ENG", "ROM"); Guar("FRA", "ROM"); Guar("ENG", "GRE"); Guar("FRA", "GRE"); });
            S(1939, 6, 23, "hatay", () =>
            {
                var t = Game.C("TUR"); var f = Game.C("FRA");
                if (t == null || !t.alive || f == null || !f.alive || t.doneFocus.Contains("t_hatay")) return;
                Sim.TransferByName("FRA", "hatay", t); Events.Fire("hatay", t);
            });
            S(1939, 8, 23, "pact", () => { if (Ai("GER") && Alive("SOV")) { Game.C("GER").flags.Add("ger_sov_pact"); Game.C("SOV").flags.Add("ger_sov_pact"); } });
            S(1939, 9, 1, "poland", () => { if (Ai("GER")) War("GER", "POL"); });
            S(1939, 10, 19, "turpact", () => { var t = Game.C("TUR"); if (t != null && t.alive && t.tag == Game.playerTag && !t.Has("tr_allied") && !t.Has("tr_neutral") && !t.Has("tr_axis")) Events.Fire("tur_pact", t); });
            S(1939, 11, 30, "winter", () => { if (Ai("SOV")) War("SOV", "FIN"); });
            S(1940, 4, 9, "norway", () => { if (Ai("GER")) { War("GER", "DEN"); War("GER", "NOR"); } });
            S(1940, 5, 10, "gelb", () => { if (Ai("GER")) { War("GER", "NED"); War("GER", "BEL"); War("GER", "FRA"); } });
            S(1940, 6, 10, "italy", () => { if (Ai("ITA")) { War("ITA", "FRA"); War("ITA", "ENG"); } });
            S(1940, 8, 30, "hu_join", () => { Join("HUN", "GER"); Join("ROM", "GER"); });
            S(1940, 10, 28, "greece", () => { if (Ai("ITA")) War("ITA", "GRE"); });
            S(1941, 3, 1, "bg_join", () => { Join("BUL", "GER"); });
            S(1937, 7, 7, "china", () => { });
            S(1940, 9, 27, "tripartite", () => { var j = Game.C("JAP"); var g = Game.C("GER"); if (j != null && g != null && j.alive && g.alive && j.ai) { Game.Notify("Japonya, Üçlü Pakt'ı imzaladı.", 0); j.flags.Add("tripartite"); } });
            S(1941, 12, 7, "pearl", () => { if (Ai("JAP")) War("JAP", "USA"); });
            S(1941, 12, 11, "us_war", () => { var u = Game.C("USA"); if (u == null || !u.alive || !u.atWar.Contains("JAP")) return; if (Ai("GER")) War("GER", "USA"); if (u.ai) { Join("USA", "ENG"); } });
            S(1941, 4, 6, "balkan", () => { if (Ai("GER")) { War("GER", "YUG"); War("GER", "GRE"); } });
            S(1941, 6, 22, "barbarossa", () => { if (Ai("GER")) { Join("FIN", "GER"); Join("SLO", "GER"); War("GER", "SOV"); } });
        }

        static void S(int y, int m, int d, string id, Action a) { list.Add(new Script { d = new DateTime(y, m, d), id = id, a = a }); }

        public static void Run()
        {
            Init();
            foreach (var s in list)
                if (Game.date >= s.d && Game.doneScripts.Add(s.id)) { try { s.a(); } catch (Exception e) { UnityEngine.Debug.LogWarning("script " + s.id + ": " + e.Message); } }
        }
        public static void Reset() { list = null; }
    }

    public class Decision
    {
        public string id, name, desc; public int cost, cooldown;
        public string tag; // bos = herkes
        public List<Eff> effects = new List<Eff>();
    }

    public static class Decisions
    {
        public static List<Decision> All = new List<Decision>();
        static Decision D(string id, string name, string desc, int cost, int cd, string tag, params Eff[] fx)
        {
            var d = new Decision { id = id, name = name, desc = desc, cost = cost, cooldown = cd, tag = tag }; d.effects.AddRange(fx); All.Add(d); return d;
        }
        static Decisions()
        {
            D("propaganda", "Propaganda Kampanyası", "Radyo ve basın yoluyla savaş desteği artırılır.", 40, 60, null, E.War(0.08f));
            D("moral", "Moral Kampanyası", "Toplumda huzur ve birlik mesajı verilir.", 50, 60, null, E.Stab(0.06f));
            D("mobilize", "Yedek Çağırma", "Yedek askerler silah altına alınır.", 60, 90, null, E.Mp(150));
            D("conscript", "Hızlı Tümen Kurulumu", "Eldeki yedeklerle iki piyade tümeni hemen hazırlanır.", 80, 90, null, E.Divs(UnitType.Infantry, 2));
            D("emerg", "Acil Fabrika Programı", "Devlet yatırımıyla bir askeri fabrika eklenir.", 120, 120, null, E.Mil(1));
            D("ger_mefo", "Mefo Bonoları", "Gizli finansmanla sanayi silahlanmaya yönlendirilir.", 90, 150, "GER", E.Mil(1), E.Civ(1));
            D("ger_siegfried", "Siegfried Hattı", "Batı sınırı beton tahkimatlarla güçlendirilir.", 70, 200, "GER", E.Mod("army_defense", 0.03f));
            D("ger_ost", "Orduyu Doğuya Kaydır", "Doğu sınırına ek tümenler hazırlanır.", 60, 120, "GER", E.Divs(UnitType.Infantry, 2), E.Divs(UnitType.Armor, 1));
            D("tur_krom", "Krom İhracat Anlaşması", "Madenlerden elde edilen döviz kamu bütçesine aktarılır.", 0, 90, "TUR", E.PP(60));
            D("tur_koy", "Köy Enstitüleri", "Kırsal kalkınma ve eğitim seferberliği.", 60, 120, "TUR", E.Stab(0.05f), E.Mp(80));
            D("tur_dogu", "Doğu Sınırı Tahkimatı", "Kars-Erzurum hattında tahkimat çalışmaları.", 70, 150, "TUR", E.Mod("army_defense", 0.03f));
        }
        public static List<Decision> For(Country c) { return All.FindAll(d => d.tag == null || d.tag == c.tag); }
        public static string Do(Country c, Decision d)
        {
            if (c.cooldowns.ContainsKey(d.id)) return "Bekleme süresinde (" + c.cooldowns[d.id] + " gün).";
            if (c.pp < d.cost) return "Yetersiz siyasi güç.";
            c.pp -= d.cost; c.cooldowns[d.id] = d.cooldown;
            foreach (var e in d.effects) e.apply(c);
            return null;
        }
    }
}
