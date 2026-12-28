using System;
using System.Collections.Generic;
using UnityEngine;

namespace IronDawn
{
    public static class Game
    {
        public static List<Country> countries = new List<Country>();
        public static Dictionary<string, Country> byTag = new Dictionary<string, Country>();
        public static Province[] provs = new Province[0];
        public static List<Division> divisions = new List<Division>();
        public static Dictionary<string, Faction> factions = new Dictionary<string, Faction>();
        public static DateTime date = new DateTime(1939, 1, 1);
        public static string playerTag = "GER";
        public static System.Random rng = new System.Random(1939);
        public static int nextDivId = 1;
        public static bool inGame;
        public static bool gameOver;
        public static bool historical = true;
        public static bool HasPopup { get { return OnPopupEvent != null; } }
        public static List<ArmyGroup> groups = new List<ArmyGroup>();
        public static Dictionary<string, int> unitCounter = new Dictionary<string, int>();
        public static HashSet<string> firedEvents = new HashSet<string>();
        public static HashSet<string> doneScripts = new HashSet<string>();
        public static Dictionary<string, float> generalXp = new Dictionary<string, float>();
        public static float tension;
        public static int statBattlesWon, statBattlesLost, statProvTaken;
        public static float statEnemyLosses;
        public static List<string> news = new List<string>();
        public static event Action<int> OnStrike;                 // bombardiman / top atisi
        public static void RaiseStrike(int p) { if (OnStrike != null) OnStrike(p); }
        public static event Action<string> OnHeadline;           // gazete karti gosterilecek buyuk haberler
        public static void AddNews(string s, bool big = false) { news.Insert(0, U.DateStr(date) + " — " + s); if (news.Count > 60) news.RemoveAt(news.Count - 1); if (big && OnHeadline != null) OnHeadline(s); }

        public static event Action<string, int> OnNotify;       // mesaj, seviye (0 bilgi, 1 iyi, 2 kotu)
        public static event Action OnDay;
        public static event Action<int> OnProvinceChanged;
        public static event Action<Country> OnCountryDied;
        public static event Action<GameEvent, Country> OnPopupEvent;
        public static event Action OnDivisionsChanged;
        public static event Action<int> OnBattle;                // province id

        public static Country Player { get { Country c; return byTag.TryGetValue(playerTag, out c) ? c : null; } }
        public static Country C(string tag) { Country c; return tag != null && byTag.TryGetValue(tag, out c) ? c : null; }

        public static void Notify(string msg, int level = 0) { if (OnNotify != null) OnNotify(msg, level); }
        public static void NotifyFor(Country c, string msg, int level = 0) { if (c != null && c.tag == playerTag) Notify(msg, level); }
        public static void RaiseDay() { if (OnDay != null) OnDay(); }
        public static void RaiseProvince(int id) { if (OnProvinceChanged != null) OnProvinceChanged(id); }
        public static void RaiseDied(Country c) { if (OnCountryDied != null) OnCountryDied(c); }
        public static void RaisePopup(GameEvent e, Country c) { if (OnPopupEvent != null) OnPopupEvent(e, c); }
        public static void RaiseDivisions() { if (OnDivisionsChanged != null) OnDivisionsChanged(); }
        public static void RaiseBattle(int p) { if (OnBattle != null) OnBattle(p); }

        // ---------- sorgular ----------
        public static bool AtWar(string a, string b)
        {
            if (a == b) return false;
            Country c = C(a); return c != null && c.atWar.Contains(b);
        }

        public static bool Allied(string a, string b)
        {
            if (a == b) return true;
            Country x = C(a), y = C(b);
            return x != null && y != null && x.faction != null && x.faction == y.faction;
        }

        public static IEnumerable<Division> DivisionsAt(int prov)
        {
            for (int i = 0; i < divisions.Count; i++) if (divisions[i].prov == prov) yield return divisions[i];
        }

        public static List<Province> OwnedBy(string tag)
        {
            var l = new List<Province>();
            for (int i = 1; i < provs.Length; i++) if (provs[i].owner == tag) l.Add(provs[i]);
            return l;
        }

        public static int DivisionCount(string tag)
        {
            int n = 0; for (int i = 0; i < divisions.Count; i++) if (divisions[i].owner == tag) n++; return n;
        }

        public static float Power(Country c)
        {
            float p = c.mil * 2f + c.civ * 0.6f;
            for (int i = 0; i < divisions.Count; i++)
                if (divisions[i].owner == c.tag) p += divisions[i].type == UnitType.Infantry ? 1f : (divisions[i].type == UnitType.Armor ? 2.2f : 1.6f);
            return p;
        }

        // ---------- yeni oyun ----------
        public static void NewGame(string player, bool isHistorical = true)
        {
            MapData.Load();
            generalXp.Clear(); tension = 12f; news.Clear(); statBattlesWon = statBattlesLost = statProvTaken = 0; statEnemyLosses = 0f;
            date = new DateTime(1939, 1, 1);
            playerTag = player;
            historical = isHistorical;
            rng = new System.Random(isHistorical ? 1939 : Environment.TickCount);
            nextDivId = 1; gameOver = false;
            divisions.Clear(); factions.Clear(); countries.Clear(); byTag.Clear();
            unitCounter.Clear(); firedEvents.Clear(); doneScripts.Clear(); groups.Clear();

            var meta = MapData.meta;
            provs = new Province[meta.provinces.Length + 1];
            foreach (var d in meta.provinces)
            {
                var p = new Province
                {
                    id = d.id, name = d.name, baseTag = d.tag, owner = d.tag, controller = d.tag, terrain = (Terrain)d.terrain,
                    area = d.area, coastal = d.coastal, vp = d.vp, ind = d.ind, cx = d.cx, cy = d.cy, nb = d.nb ?? new int[0], sea = d.sea ?? new int[0]
                };
                p.pos = MapData.PixelToWorld(d.cx, d.cy);
                p.pos.y = p.IsSea ? 0f : MapData.SurfaceY(p.pos);
                if (d.cities != null) foreach (var c in d.cities) p.cities.Add(new CityInfo { name = c.name, vp = c.vp, x = c.x, y = c.y });
                provs[d.id] = p;
            }

            foreach (var def in CountryDefs.All)
            {
                var c = new Country
                {
                    tag = def.tag, name = def.name, adj = def.adj, leader = def.leader, color = U.Hex(def.color), ideology = def.ideology,
                    major = def.major, pp = def.pp, stability = def.stab, warSupport = def.ws, manpower = def.manpower, mpGain = def.mpGain,
                    focusTree = def.tree, ai = def.tag != player
                };
                countries.Add(c); byTag[c.tag] = c;
            }

            // baskentler
            for (int i = 0; i < meta.capTags.Length; i++) { var c = C(meta.capTags[i]); if (c != null) c.capital = meta.capIds[i]; }
            foreach (var c in countries)
            {
                var own = OwnedBy(c.tag);
                if (own.Count == 0) { c.alive = false; continue; }
                if (c.capital == 0 || provs[c.capital].owner != c.tag)
                {
                    Province best = own[0];
                    foreach (var p in own) if (p.ind > best.ind) best = p;
                    c.capital = best.id;
                }
                DistributeFactories(c, own, CountryDefs.Get(c.tag));
            }

            // fraksiyonlar
            MakeFaction("mihver", "Mihver Devletleri", "GER", "ITA");
            MakeFaction("itilaf", "Müttefikler", "ENG", "FRA", "CAN");
            C("CHI").atWar.Add("JAP"); C("JAP").atWar.Add("CHI");
            MakeFaction("asya", "Doğu Asya Bloku", "JAP", "MAN");

            // baslangic birlikleri
            foreach (var def in CountryDefs.All)
            {
                var c = C(def.tag); if (c == null || !c.alive) continue;
                SpawnStart(c, def);
            }
            if (!historical) Alternate.Setup();
            StartForts();
            Sim.RecalcFactories();
            inGame = true;
        }

        // tarihi tahkimatlar ve altyapi
        static void StartForts()
        {
            for (int i = 1; i < provs.Length; i++)
            {
                var p = provs[i];
                if (p.IsSea) continue;
                p.infra = Mathf.Clamp(1 + (int)(p.ind / 2f), 0, 5);
                foreach (int n in p.nb)
                {
                    var q = provs[n];
                    if (p.owner == "FRA" && q.owner == "GER") p.fort = 4;
                    else if (p.owner == "GER" && q.owner == "FRA") p.fort = Mathf.Max(p.fort, 3);
                    else if (p.owner == "SOV" && (q.owner == "POL" || q.owner == "FIN")) p.fort = Mathf.Max(p.fort, 1);
                    else if (p.owner == "FIN" && q.owner == "SOV") p.fort = Mathf.Max(p.fort, 2);
                    else if (p.owner == "TUR" && (q.owner == "BUL" || q.owner == "GRE")) p.fort = Mathf.Max(p.fort, 1);
                }
                if (p.vp >= 10) p.airbase = 1;
                if (p.coastal && p.vp >= 5) p.port = 1;
            }
        }

        static void MakeFaction(string id, string name, string leader, params string[] others)
        {
            var f = new Faction { id = id, name = name, leader = leader };
            f.members.Add(leader); C(leader).faction = id;
            foreach (var o in others) { f.members.Add(o); C(o).faction = id; }
            factions[id] = f;
        }

        static void DistributeFactories(Country c, List<Province> own, CountryDef def)
        {
            Distribute(own, def.civ, false);
            Distribute(own, def.mil, true);
        }

        static void Distribute(List<Province> own, int total, bool mil)
        {
            if (total <= 0 || own.Count == 0) return;
            float sum = 0; foreach (var p in own) sum += p.ind;
            var rem = new List<KeyValuePair<float, Province>>();
            int given = 0;
            foreach (var p in own)
            {
                float exact = total * p.ind / sum; int whole = Mathf.FloorToInt(exact);
                if (mil) p.mil += whole; else p.civ += whole;
                given += whole; rem.Add(new KeyValuePair<float, Province>(exact - whole, p));
            }
            rem.Sort((a, b) => b.Key.CompareTo(a.Key));
            for (int i = 0; i < total - given && i < rem.Count; i++) { if (mil) rem[i].Value.mil++; else rem[i].Value.civ++; }
        }

        public static int StartCount(int n, float k) { return n <= 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(n * k)); }
        public static int StartDivisions(CountryDef def) { return StartCount(def.inf, 0.32f) + StartCount(def.arm, 0.5f) + StartCount(def.air, 0.6f); }

        static void SpawnStart(Country c, CountryDef def)
        {
            var own = OwnedBy(c.tag);
            if (own.Count == 0) return;
            var weights = new List<float>();
            foreach (var p in own)
            {
                float w = 1f + p.ind * 0.15f;
                foreach (int n in p.nb) { var q = provs[n]; if (q.owner != c.tag && Array.IndexOf(def.rivals, q.owner) >= 0) { w += 5f; break; } }
                foreach (int n in p.sea) { var q = provs[n]; if (q.owner != c.tag && Array.IndexOf(def.rivals, q.owner) >= 0) { w += 2f; break; } }
                if (p.id == c.capital) w += 4f;
                // uzak somurgelerde yalnizca kucuk garnizonlar
                else if (c.capital > 0 && Pathfinder.Dist(p, provs[c.capital]) > 420f) w *= 0.12f;
                weights.Add(w);
            }
            int nInf = StartCount(def.inf, 0.32f), nArm = StartCount(def.arm, 0.5f), nAir = StartCount(def.air, 0.6f);
            if (historical && c.ai && c.tag == "GER") { nInf += 5; nArm += 2; } // gercek senaryo: Alman yapay zekasi savasa hazir baslar
            for (int i = 0; i < nInf; i++) Sim.NewDivision(c.tag, UnitType.Infantry, PickWeighted(own, weights));
            for (int i = 0; i < nArm; i++) Sim.NewDivision(c.tag, UnitType.Armor, PickWeighted(own, weights));
            for (int i = 0; i < nAir; i++) Sim.NewDivision(c.tag, UnitType.Air, PickWeighted(own, weights));
            var ports = own.FindAll(p => Sim.SeaNext(p.id) != 0);
            if (ports.Count > 0)
            {
                var pw = new List<float>(); foreach (var p in ports) pw.Add(1f + p.ind + p.vp);
                for (int i = 0; i < def.nav; i++) Sim.NewDivision(c.tag, UnitType.Navy, Sim.SeaNext(PickWeighted(ports, pw)));
            }
        }

        static int PickWeighted(List<Province> l, List<float> w)
        {
            float sum = 0; foreach (var x in w) sum += x;
            float r = (float)rng.NextDouble() * sum;
            for (int i = 0; i < l.Count; i++) { r -= w[i]; if (r <= 0) return l[i].id; }
            return l[l.Count - 1].id;
        }
    }
}
