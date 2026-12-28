using System;
using System.Collections.Generic;
using UnityEngine;

namespace IronDawn
{
    public static class Sim
    {
        static System.Random R { get { return Game.rng; } }
        static float Rnd(float a, float b) { return a + (float)R.NextDouble() * (b - a); }

        // ====================== GUNLUK TIK ======================
        public static void Tick()
        {
            Game.date = Game.date.AddDays(1);
            RecalcFactories();
            for (int i = 0; i < Game.countries.Count; i++)
            {
                var c = Game.countries[i];
                if (!c.alive) continue;
                Economy(c);
                FocusTick(c);
                Research.Tick(c);
            }
            UpdateSupply();
            Command.Daily();
            MoveDivisions();
            Combat();
            AirOps();
            Warfare.Daily();
            Recover();
            int day = (int)(Game.date - new DateTime(1939, 1, 1)).TotalDays;
            if (day % 3 == 0) for (int i = 0; i < Game.countries.Count; i++) if (Game.countries[i].alive) CheckCapitulation(Game.countries[i]);
            Liberate();
            if (Game.historical) Historical.Run(); else Alternate.Daily();
            Events.CheckTriggers();
            for (int i = 0; i < Game.countries.Count; i++)
            {
                var c = Game.countries[i];
                if (c.alive && c.ai && (day + i) % 3 == 0) AI.Think(c);
            }
            if (Game.date.Day == 1)
            {
                Monthly(); Peace.AiOffers();
                foreach (var c in Game.countries) if (c.alive) Politics.AiMonthly(c);
            }
            Game.RaiseDay();
        }

        static void Monthly()
        {
            foreach (var c in Game.countries)
            {
                if (!c.alive) continue;
                c.stability = Mathf.Clamp01(c.stability + (0.65f - c.stability) * 0.04f + c.Mod("stab_gain") * 0.01f);
                float wsTarget = c.AtWarAny ? 0.45f : 0.25f;
                c.warSupport = Mathf.Clamp01(c.warSupport + (wsTarget - c.warSupport) * 0.03f + c.Mod("ws_gain") * 0.01f);
                if (c.economy >= 2) c.stability = Mathf.Clamp01(c.stability - 0.008f * (c.economy - 1));
                foreach (var p in Game.provs) if (p != null && p.owner == c.tag && p.damage > 0f) p.damage = Mathf.Max(0f, p.damage - 0.12f);
                var keys = new List<string>(c.cooldowns.Keys);
                foreach (var k in keys) { c.cooldowns[k] -= 30; if (c.cooldowns[k] <= 0) c.cooldowns.Remove(k); }
            }
        }

        // ====================== EKONOMI ======================
        public static void RecalcFactories()
        {
            foreach (var c in Game.countries) { c.civ = 0; c.mil = 0; }
            for (int i = 1; i < Game.provs.Length; i++)
            {
                var p = Game.provs[i];
                if (p.controller != p.owner) continue;
                var c = Game.C(p.owner);
                if (c == null) continue;
                c.civ += Mathf.RoundToInt(p.civ * (1f - p.damage)); c.mil += Mathf.RoundToInt(p.mil * (1f - p.damage));
            }
            foreach (var c in Game.countries)
            {
                int over = c.UsedFactories() - c.mil;
                for (int k = c.lines.Count - 1; k >= 0 && over > 0; k--)
                {
                    int cut = Mathf.Min(over, c.lines[k].factories);
                    c.lines[k].factories -= cut; over -= cut;
                }
            }
        }

        static void Economy(Country c)
        {
            c.pp = Mathf.Min(2000f, c.pp + (2f + c.Mod("pp_gain")) * (0.75f + 0.5f * c.stability) * 0.5f);
            c.manpower += c.mpGain * (1f + c.Mod("manpower_gain") + Politics.Manpower(c));
            Resources3.Balance(c);
            float eff = (1f + c.Mod("mil_output") + Politics.MilEff(c)) * (0.85f + 0.3f * c.stability) * c.resEff;
            foreach (var l in c.lines)
            {
                if (l.factories <= 0) continue;
                l.progress += l.factories * eff;
                float cost = ProductionLine.Cost(l.type);
                while (l.progress >= cost) { l.progress -= cost; c.pool[(int)l.type]++; Game.NotifyFor(c, U.UnitName(l.type) + " üretimi tamamlandı.", 1); }
            }
            if (c.build.Count > 0)
            {
                float pts = Mathf.Max(1, c.civ - c.importCost) * (1f + c.Mod("construction_speed") + Politics.CivEff(c)) * (0.85f + 0.3f * c.stability);
                float each = pts / c.build.Count;
                for (int i = c.build.Count - 1; i >= 0; i--)
                {
                    var b = c.build[i];
                    var p = Game.provs[b.prov];
                    if (p.owner != c.tag || p.controller != c.tag) continue;
                    b.progress += each;
                    if (b.progress >= b.Needed)
                    {
                        switch (b.Kind) { case 0: p.civ++; break; case 1: p.mil++; break; case 2: p.fort++; break; case 3: p.infra++; break; case 4: p.airbase++; break; default: p.port++; break; }
                        c.build.RemoveAt(i);
                        Game.NotifyFor(c, p.name + " bölgesinde " + Construction.Names[b.Kind] + " tamamlandı.", 1);
                    }
                }
            }
        }

        public static bool StartConstruction(Country c, int prov, bool military, out string err)
        {
            err = null;
            var p = Game.provs[prov];
            if (p.owner != c.tag || p.controller != c.tag) { err = "Bu eyalet size ait değil veya işgal altında."; return false; }
            int here = 0; foreach (var b in c.build) if (b.prov == prov) here++;
            if (p.civ + p.mil + here >= 12) { err = "Eyalette fabrika yuvası kalmadı (en fazla 12)."; return false; }
            if (c.build.Count >= 12) { err = "En fazla 12 inşaat aynı anda yürütülebilir."; return false; }
            if (c.civ <= 0) { err = "İnşaat için sivil fabrika gerekli."; return false; }
            c.build.Add(new Construction { prov = prov, military = military });
            return true;
        }

        public static bool StartWorks(Country c, int prov, int kind, out string err)
        {
            err = null;
            var p = Game.provs[prov];
            if (p.owner != c.tag || p.controller != c.tag) { err = "Bu eyalet size ait değil veya işgal altında."; return false; }
            if (kind == 5 && !p.coastal) { err = "Liman yalnızca kıyı eyaletine yapılır."; return false; }
            int have = kind == 2 ? p.fort : kind == 3 ? p.infra : kind == 4 ? p.airbase : p.port;
            foreach (var b in c.build) if (b.prov == prov && b.kind == kind) have++;
            if (have >= 5) { err = "Bu yapı en yüksek seviyede (5)."; return false; }
            if (c.build.Count >= 12) { err = "En fazla 12 inşaat aynı anda yürütülebilir."; return false; }
            c.build.Add(new Construction { prov = prov, kind = kind });
            return true;
        }

        public static void AddLine(Country c, UnitType t)
        {
            c.lines.Add(new ProductionLine { type = t, factories = 0 });
        }

        public static void SetFactories(Country c, ProductionLine l, int delta)
        {
            int free = c.mil - c.UsedFactories();
            if (delta > 0) l.factories += Mathf.Min(delta, free);
            else l.factories = Mathf.Max(0, l.factories + delta);
        }

        // ====================== ODAK ======================
        static void FocusTick(Country c)
        {
            if (c.curFocus == null) return;
            var f = FocusTrees.Get(c.focusTree, c.curFocus);
            if (f == null) { c.curFocus = null; return; }
            c.focusProg += 1f + c.Mod("focus_speed");
            if (c.focusProg >= f.days) CompleteFocus(c, f);
        }

        public static void CompleteFocus(Country c, Focus f)
        {
            c.curFocus = null; c.focusProg = 0;
            c.doneFocus.Add(f.id);
            foreach (var e in f.effects) e.apply(c);
            Game.NotifyFor(c, "Odak tamamlandı: " + f.name, 1);
        }

        public static string StartFocus(Country c, Focus f)
        {
            string why = FocusTrees.WhyLocked(c, f);
            if (why != null) return why;
            c.curFocus = f.id; c.focusProg = 0;
            return null;
        }

        // ====================== BIRLIKLER ======================
        public const float DivisionManpower = 25f;   // bin kisi
        public static Division NewDivision(string tag, UnitType t, int prov)
        {
            string key = tag + t;
            int n; Game.unitCounter.TryGetValue(key, out n); n++; Game.unitCounter[key] = n;
            var d = new Division { id = Game.nextDivId++, owner = tag, type = t, prov = prov };
            var co = Game.C(tag);
            if (co != null && (t == UnitType.Infantry || t == UnitType.Armor)) d.tmpl = co.templates[t == UnitType.Armor ? 1 : 0];
            d.org = d.MaxOrg;
            d.name = n + ". " + U.UnitName(t);
            Game.divisions.Add(d);
            return d;
        }

        // sablonla konuslandirma
        public static bool DeployTemplate(Country c, Template tm, int prov, out string err)
        {
            err = null;
            var p = Game.provs[prov];
            var t = tm.Base;
            if (tm.Total < 3) { err = "Tümende en az 3 tabur olmalı."; return false; }
            if (p.owner != c.tag || p.controller != c.tag) { err = "Birlikler yalnızca kendi kontrol ettiğiniz eyalete konuşlandırılabilir."; return false; }
            if (c.pool[(int)t] <= 0) { err = "Depoda " + U.UnitName(t) + " teçhizatı yok. Üretim ekranından hat aç."; return false; }
            if (c.manpower < tm.Manpower) { err = "Yetersiz insan gücü (" + (int)tm.Manpower + "K gerekli)."; return false; }
            c.pool[(int)t]--; c.manpower -= tm.Manpower;
            var d = NewDivision(c.tag, t, prov);
            d.tmpl = tm; d.org = d.MaxOrg;
            d.name = d.name.Substring(0, d.name.IndexOf(' ') + 1) + tm.name;
            Game.RaiseDivisions();
            return true;
        }

        public static int SeaNext(int prov)
        {
            foreach (int n in Game.provs[prov].nb) if (Game.provs[n].IsSea) return n;
            return 0;
        }

        public static bool Deploy(Country c, UnitType t, int prov, out string err)
        {
            err = null;
            var p = Game.provs[prov];
            if (p.owner != c.tag || p.controller != c.tag) { err = "Birlikler yalnızca kendi kontrol ettiğiniz eyalete konuşlandırılabilir."; return false; }
            if (c.pool[(int)t] <= 0) { err = "Hazır " + U.UnitName(t) + " yok."; return false; }
            if (c.manpower < DivisionManpower) { err = "Yetersiz insan gücü (" + (int)DivisionManpower + "K gerekli)."; return false; }
            if (t == UnitType.Navy)
            {
                int sea = SeaNext(prov);
                if (sea == 0) { err = "Filo yalnızca kıyı eyaletinden denize indirilebilir."; return false; }
                prov = sea;
            }
            c.pool[(int)t]--; c.manpower -= DivisionManpower;
            NewDivision(c.tag, t, prov);
            Game.RaiseDivisions();
            return true;
        }

        public static string OrderMove(List<Division> divs, int target)
        {
            int ok = 0; string err = null;
            foreach (var d in divs)
            {
                if (d.type == UnitType.Navy && !Game.provs[target].IsSea) { err = "Donanma yalnızca deniz bölgelerine gidebilir."; continue; }
                if (d.type == UnitType.Air && Game.provs[target].IsSea) { err = "Hava filoları denizde üslenemez."; continue; }
                if (d.fighting) { err = "Savaştaki birliklere emir verilemez."; continue; }
                if (d.prov == target) { d.path.Clear(); d.prog = 0; ok++; continue; }
                var path = Pathfinder.Find(d.owner, d.prov, target, d.type);
                if (path == null || path.Count == 0) { err = "Oraya ulaşım yolu yok (erişim izni veya deniz)."; continue; }
                if (d.path.Count == 0 || d.path[0] != path[0]) d.prog = 0;
                d.path = path; ok++;
            }
            return ok == 0 ? (err ?? "Emir verilemedi.") : null;
        }

        static bool HasEnemyGround(string tag, int prov)
        {
            for (int i = 0; i < Game.divisions.Count; i++)
            {
                var o = Game.divisions[i];
                if (o.prov == prov && o.type != UnitType.Air && Game.AtWar(tag, o.owner)) return true;
            }
            return false;
        }

        static void MoveDivisions()
        {
            for (int i = 0; i < Game.divisions.Count; i++)
            {
                var d = Game.divisions[i];
                if (d.cooldown > 0) d.cooldown -= 1;
                if (d.fighting || d.path.Count == 0) continue;
                var cur = Game.provs[d.prov]; var nxt = Game.provs[d.path[0]];
                bool air = d.type == UnitType.Air;
                if (!Pathfinder.CanEnter(d.owner, nxt, air) || (air && Game.AtWar(d.owner, nxt.controller))) { d.path.Clear(); d.prog = 0; continue; }
                bool sea = Pathfinder.IsSeaStep(d.prov, d.path[0]);
                float dist = Mathf.Max(8f, Pathfinder.EdgeCost(cur, nxt, sea));
                if (air || d.type == UnitType.Navy) dist = Mathf.Max(8f, Pathfinder.Dist(cur, nxt));
                float baseSpd = d.SpeedPx;
                if (!air && d.type != UnitType.Navy && (nxt.IsSea || cur.IsSea)) baseSpd = 34f;
                float spd = baseSpd * (1f + Game.C(d.owner).Mod("army_speed")) * (0.5f + 0.5f * d.org / d.MaxOrg);
                float gk; var gen = Generals.Of(d, out gk); if (gen != null) spd *= 1f + gen.spd * gk;
                if (!air && d.type != UnitType.Navy && !nxt.IsSea) spd *= 0.92f + 0.04f * nxt.infra;
                if (!air && d.type != UnitType.Navy && !nxt.IsSea) { int w = Weather(nxt); spd *= w == 1 ? 0.8f : w == 2 ? 0.7f : 1f; if (!d.supplied) spd *= 0.75f; }
                d.prog += spd / dist;
                if (d.prog >= 1f)
                {
                    if (!air && HasEnemyGround(d.owner, nxt.id)) { d.fighting = true; d.fightTarget = nxt.id; d.prog = 0.97f; d.seaMove = sea; }
                    else Enter(d, nxt);
                }
            }
        }

        static void Enter(Division d, Province nxt)
        {
            d.prov = nxt.id; if (d.path.Count > 0 && d.path[0] == nxt.id) d.path.RemoveAt(0);
            if (nxt.IsSea) { d.prog = 0; d.fighting = false; return; }
            d.prog = 0; d.fighting = false;
            if (d.type != UnitType.Air)
            {
                // dusman havacilarini yok et
                for (int i = Game.divisions.Count - 1; i >= 0; i--)
                {
                    var o = Game.divisions[i];
                    if (o.prov == nxt.id && o.type == UnitType.Air && Game.AtWar(d.owner, o.owner)) Game.divisions.RemoveAt(i);
                }
                if (Game.AtWar(d.owner, nxt.controller)) Capture(nxt, d.owner);
            }
        }

        public static void Capture(Province p, string tag)
        {
            if (tag == Game.playerTag && p.controller != tag) Game.statProvTaken++;
            if (p.vp >= 10 && p.controller != tag && !Game.Allied(tag, p.owner)) Game.AddNews(Game.C(tag).adj + " birlikleri " + p.name + " şehrine girdi.");
            string newCtrl = Game.Allied(tag, p.owner) ? p.owner : tag;
            if (p.controller == newCtrl) return;
            p.controller = newCtrl;
            Game.RaiseProvince(p.id);
            var oc = Game.C(p.owner);
            if (p.vp > 0 && oc != null && newCtrl != p.owner)
                Game.NotifyFor(Game.Player, p.name + " " + Game.C(newCtrl).adj + " kuvvetlerce ele geçirildi!", oc.tag == Game.playerTag ? 2 : (newCtrl == Game.playerTag ? 1 : 0));
        }

        // ====================== SAVAS ======================
        static float TerrainAtk(Terrain t, UnitType u)
        {
            float v;
            switch (t) { case Terrain.Forest: v = 0.9f; break; case Terrain.Hills: v = 0.85f; break; case Terrain.Mountain: v = 0.65f; break; case Terrain.Desert: v = 0.95f; break; case Terrain.Marsh: v = 0.8f; break; case Terrain.Urban: v = 0.8f; break; default: v = 1f; break; }
            if (u == UnitType.Armor && (t == Terrain.Forest || t == Terrain.Mountain || t == Terrain.Marsh || t == Terrain.Urban)) v *= 0.7f;
            return v;
        }

        static float TerrainDef(Terrain t)
        {
            switch (t) { case Terrain.Forest: return 1.15f; case Terrain.Hills: return 1.25f; case Terrain.Mountain: return 1.5f; case Terrain.Desert: return 0.95f; case Terrain.Marsh: return 1.1f; case Terrain.Urban: return 1.3f; default: return 1f; }
        }

        static float Engineers(List<Division> l) { int n = 0; foreach (var d in l) if (d.tmpl != null) n += d.tmpl.Engineers; return (float)n / Mathf.Max(1, l.Count); }
        static float AntiAir(List<Division> l) { int n = 0; foreach (var d in l) if (d.tmpl != null) n += d.tmpl.AntiAir; return (float)n / Mathf.Max(1, l.Count); }

        // arastirma, general, tecrube ve savas plani carpani
        static float Bonus(Division d, bool attack, Province target)
        {
            var c = Game.C(d.owner);
            float v = 1f + d.xp * 0.002f;
            if (d.type == UnitType.Infantry) v += c.Mod(attack ? "inf_attack" : "inf_defense");
            else if (d.type == UnitType.Armor) v += c.Mod(attack ? "arm_attack" : "arm_defense");
            else if (d.type == UnitType.Navy) v += c.Mod("nav_attack");
            float k; var g = Generals.Of(d, out k);
            if (g != null) v += (attack ? g.atk : g.def) * k;
            if (attack)
            {
                var grp = Game.groups.Find(x => x.divs.Contains(d.id));
                if (grp != null) v += grp.plan * 0.25f;
                if (d.seaMove && d.tmpl != null && d.tmpl.Engineers > 0) v += 0.15f;
            }
            return v;
        }

        static void Combat()
        {
            Dictionary<int, List<Division>> groups = null;
            for (int i = 0; i < Game.divisions.Count; i++)
            {
                var d = Game.divisions[i];
                if (!d.fighting) continue;
                if (groups == null) groups = new Dictionary<int, List<Division>>();
                List<Division> l; if (!groups.TryGetValue(d.fightTarget, out l)) { l = new List<Division>(); groups[d.fightTarget] = l; }
                l.Add(d);
            }
            if (groups == null) return;
            bool changed = false;
            foreach (var kv in groups) { ResolveBattle(kv.Key, kv.Value); changed = true; }
            for (int i = Game.divisions.Count - 1; i >= 0; i--)
                if (Game.divisions[i].strength <= 0f) { Game.divisions.RemoveAt(i); changed = true; }
            if (changed) Game.RaiseDivisions();
        }

        static void ResolveBattle(int t, List<Division> att)
        {
            var prov = Game.provs[t];
            var attOwners = new List<string>();
            foreach (var a in att) if (attOwners.IndexOf(a.owner) < 0) attOwners.Add(a.owner);
            var defs = new List<Division>();
            for (int i = 0; i < Game.divisions.Count; i++)
            {
                var d = Game.divisions[i];
                if (d.prov != t || d.type == UnitType.Air || d.strength <= 0) continue;
                foreach (var ao in attOwners) if (Game.AtWar(ao, d.owner)) { defs.Add(d); break; }
            }
            if (defs.Count == 0)
            {
                foreach (var a in att) { var pr = Game.provs[t]; if (a.path.Count > 0 && a.path[0] == t) Enter(a, pr); else { a.fighting = false; } }
                return;
            }
            int width = Width(t, att);
            var used = FrontLine(att, width);
            var defUsed = FrontLine(defs, width);
            var defOwners = new List<string>(); foreach (var d in defs) if (defOwners.IndexOf(d.owner) < 0) defOwners.Add(d.owner);
            var attProvs = new List<int>(); foreach (var a in used) attProvs.Add(a.prov);

            float pa, pd;
            Power(t, prov, used, defUsed, attOwners, defOwners, attProvs, out pa, out pd);
            float X = pa / (pa + pd + 0.001f);
            float ratioA = Mathf.Min(2f, (float)used.Count / defUsed.Count);
            float ratioD = Mathf.Min(2f, (float)defUsed.Count / used.Count);

            foreach (var d in defUsed)
            {
                float k = Rnd(0.75f, 1.25f) * ratioA * 2f * X;
                float hurt = 2.6f * k * (d.type == UnitType.Armor ? 0.9f : 1f);
                d.strength -= hurt; Game.C(d.owner).losses += hurt * 0.25f;
                d.org -= 5.8f * k * (1f - 0.3f * Game.C(d.owner).Mod("army_org"));
            }
            foreach (var a in used)
            {
                float k = Rnd(0.75f, 1.25f) * ratioD * 2f * (1f - X);
                a.strength -= 2.6f * k; Game.C(a.owner).losses += 0.65f * k;
                a.org -= 5.8f * k * (1f - 0.3f * Game.C(a.owner).Mod("army_org"));
            }
            Game.RaiseBattle(t);
            foreach (var d in defUsed) { d.xp = Mathf.Min(100f, d.xp + 0.6f); if (Game.Allied(Game.playerTag, attOwners[0])) Game.statEnemyLosses += 0.5f; }
            foreach (var a in used) a.xp = Mathf.Min(100f, a.xp + 0.6f);

            foreach (var d in defUsed)
                if (d.strength > 0 && d.org <= 5f) Retreat(d, used[0].prov);
            foreach (var a in used)
            {
                if (a.strength <= 0) continue;
                if (a.org <= 5f) { a.fighting = false; a.path.Clear(); a.prog = 0; a.cooldown = 3; a.org = 8f; }
            }
            // savunan kalmadiysa hemen ilerle
            bool anyDef = false;
            foreach (var d in defs) if (d.strength > 0 && d.prov == t) { anyDef = true; break; }
            if (!anyDef)
            {
                if (attOwners.Contains(Game.playerTag)) Game.statBattlesWon++; else if (defOwners.Contains(Game.playerTag)) Game.statBattlesLost++;
            }
            if (!anyDef)
                foreach (var a in att)
                    if (a.fighting && a.strength > 0)
                    {
                        if (a.type == UnitType.Armor) a.org = Mathf.Min(a.MaxOrg, a.org + 12f); // yarma: zirhli ivme kazanir
                        if (a.path.Count > 0 && a.path[0] == t) Enter(a, prov); else a.fighting = false;
                    }
        }

        static void Power(int t, Province prov, List<Division> used, List<Division> defUsed, List<string> attOwners, List<string> defOwners, List<int> attProvs, out float pa, out float pd)
        {
            pa = 0f; pd = 0f;
            foreach (var a in used)
            {
                var c = Game.C(a.owner);
                pa += a.Atk * (0.5f + 0.5f * a.org / a.MaxOrg) * (a.strength / 100f) * (1f + c.Mod("army_attack")) * TerrainAtk(prov.terrain, a.type) * Bonus(a, true, prov) * (Game.historical && c.ai && a.owner == "GER" && Game.date.Year < 1942 ? 1.4f : 1f) * (Game.historical && c.ai && a.owner == "SOV" && Game.date.Year < 1943 ? 0.65f : 1f) * (a.seaMove && a.type != UnitType.Navy ? (prov.IsSea ? 0.2f : 0.6f) : 1f) * AttackMods(a, prov);
            }
            foreach (var d in defUsed)
            {
                var c = Game.C(d.owner);
                pd += d.Def * (0.5f + 0.5f * d.org / d.MaxOrg) * (d.strength / 100f) * (1f + c.Mod("army_defense")) * (Game.historical && c.ai && d.owner == "GER" && Game.date.Year < 1943 ? 1.6f : 1f) * (Game.historical && c.ai && d.owner == "FRA" && Game.date.Year == 1940 ? 0.75f : 1f) * (Game.historical && c.ai && prov.owner == d.owner && (d.owner == "ENG" || (d.owner == "ITA" && Game.date.Year < 1943)) ? 1.6f : prov.owner == d.owner && d.owner == "CHI" ? 1.9f : (prov.owner == d.owner && d.owner == "SOV" && Game.date.Year >= 1941 ? 1.35f : 1f)) * TerrainDef(prov.terrain) * Bonus(d, false, prov) * (1f + 0.15f * prov.fort * (1f - Mathf.Min(0.6f, Engineers(used) * 0.2f))) * (prov.IsSea && d.type != UnitType.Navy ? 0.3f : 1f) * (d.supplied ? 1f : 0.6f);
            }
            float airA, airD, sup; Warfare.AirModifiers(attOwners, defOwners, t, out airA, out airD, out sup);
            // ucaksavar taburlari dusman hava etkisini kirar
            airA = 1f + (airA - 1f) * (1f - Mathf.Min(0.6f, AntiAir(defUsed) * 0.2f));
            airD = 1f + (airD - 1f) * (1f - Mathf.Min(0.6f, AntiAir(used) * 0.2f));
            pa *= airA; pd *= airD;
            if (prov.id == Game.C(prov.owner)?.capital) pd *= 1.1f;
        }

        // ---------- cephe genisligi: fazlasi yedekte bekler ----------
        public static int Width(int t, List<Division> att)
        {
            int w;
            switch (Game.provs[t].terrain) { case Terrain.Mountain: case Terrain.Marsh: w = 2; break; case Terrain.Forest: case Terrain.Hills: case Terrain.Urban: w = 3; break; default: w = 4; break; }
            var dirs = new List<int>(); foreach (var a in att) if (!dirs.Contains(a.prov)) dirs.Add(a.prov);
            return w + Mathf.Max(0, dirs.Count - 1) * 2;
        }

        public static List<Division> FrontLine(List<Division> l, int width)
        {
            if (l.Count <= width) return l;
            var s = new List<Division>(l);
            s.Sort((a, b) => { int c = b.org.CompareTo(a.org); return c != 0 ? c : a.id.CompareTo(b.id); });
            return s.GetRange(0, width);
        }

        // ---------- mevsim: 0 normal, 1 kis, 2 camur ----------
        public static int Weather(Province p)
        {
            if (p.IsSea) return 0;
            float lat = MapData.meta.north - p.cy / MapData.meta.ky;
            int m = Game.date.Month;
            if (lat > 46f && (m == 12 || m <= 2)) return 1;
            if ((p.baseTag == "SOV" || p.baseTag == "POL") && (m == 3 || m == 4 || m == 10 || m == 11)) return 2;
            return 0;
        }

        static float AttackMods(Division a, Province target)
        {
            if (a.type == UnitType.Navy) return 1f;
            float v = 1f;
            int w = Weather(target);
            if (w == 1) v *= 0.8f; else if (w == 2) v *= 0.85f;
            if (!a.seaMove && !target.IsSea && Rivers.Crosses(Game.provs[a.prov], target)) v *= a.tmpl != null && a.tmpl.Engineers > 0 ? 0.92f : 0.75f;
            if (!a.supplied) v *= 0.6f;
            return v;
        }

        // ---------- ikmal: baskent ve limanlardan dost topraklar uzerinden ----------
        static readonly Dictionary<string, int[]> supplyDepth = new Dictionary<string, int[]>();
        const int SupplyReach = 7;   // isgal edilmis toprakta en fazla bu kadar eyalet

        public static void UpdateSupply()
        {
            supplyDepth.Clear();
            foreach (var d in Game.divisions)
            {
                var c = Game.C(d.owner);
                if (d.type == UnitType.Navy || d.type == UnitType.Air || c == null || !c.AtWarAny || Game.provs[d.prov].IsSea) { d.supplied = true; continue; }
                int[] depth;
                if (!supplyDepth.TryGetValue(d.owner, out depth)) { depth = Flood(d.owner); supplyDepth[d.owner] = depth; }
                float gk; var gen = Generals.Of(d, out gk);
                int reach = SupplyReach + Game.provs[d.prov].infra / 2 + (gen != null && gen.log * gk > 0.15f ? 2 : 0);
                if (Warfare.SeaControl(c) < 0.25f) reach -= 2;
                d.supplied = depth[d.prov] <= reach;
                if (!d.supplied && d.strength > 25f) { d.strength -= 0.4f; c.losses += 0.1f; }
            }
        }

        static int[] Flood(string tag)
        {
            int n = Game.provs.Length;
            var depth = new int[n]; var friend = new Dictionary<string, bool>();
            Func<string, bool> fr = t => { bool r; if (!friend.TryGetValue(t, out r)) { r = t == tag || Game.Allied(tag, t); friend[t] = r; } return r; };
            var q = new LinkedList<int>();
            for (int i = 0; i < n; i++) depth[i] = 999;
            for (int i = 1; i < n; i++)
            {
                var p = Game.provs[i];
                if (p.IsSea || !fr(p.controller)) continue;
                bool home = fr(p.owner);
                var oc = Game.C(p.owner);
                if (home && (p.coastal || (oc != null && oc.capital == p.id))) { depth[i] = 0; q.AddFirst(i); }
                else if (!home && p.coastal) { depth[i] = 3; q.AddLast(i); }
            }
            while (q.Count > 0)
            {
                int id = q.First.Value; q.RemoveFirst();
                foreach (int m in Game.provs[id].nb)
                {
                    var p = Game.provs[m];
                    if (p.IsSea || !fr(p.controller)) continue;
                    int cost = fr(p.owner) ? 0 : 1, nd = depth[id] + cost;
                    if (nd >= depth[m]) continue;
                    depth[m] = nd;
                    if (cost == 0) q.AddFirst(m); else q.AddLast(m);
                }
            }
            return depth;
        }

        // harita ikmal modu icin: oyuncunun tarafina gore derinlik
        static int[] mapDepth; static DateTime mapDepthDay;
        public static int SupplyDepth(int prov)
        {
            if (mapDepth == null || mapDepthDay != Game.date || mapDepth.Length != Game.provs.Length) { mapDepth = Flood(Game.playerTag); mapDepthDay = Game.date; }
            return mapDepth[prov];
        }

        // savas ekrani icin anlik durum
        public static bool Battle(int t, List<Division> att, List<Division> def, out float chance)
        {
            att.Clear(); def.Clear(); chance = 0f;
            var attOwners = new List<string>(); var defOwners = new List<string>(); var attProvs = new List<int>();
            foreach (var d in Game.divisions)
                if (d.fighting && d.fightTarget == t && d.strength > 0) { att.Add(d); attProvs.Add(d.prov); if (!attOwners.Contains(d.owner)) attOwners.Add(d.owner); }
            if (att.Count == 0) return false;
            foreach (var d in Game.divisions)
            {
                if (d.prov != t || d.type == UnitType.Air || d.strength <= 0) continue;
                foreach (var ao in attOwners) if (Game.AtWar(ao, d.owner)) { def.Add(d); if (!defOwners.Contains(d.owner)) defOwners.Add(d.owner); break; }
            }
            if (def.Count == 0) return false;
            float pa, pd;
            int width = Width(t, att);
            Power(t, Game.provs[t], FrontLine(att, width), FrontLine(def, width), attOwners, defOwners, attProvs, out pa, out pd);
            chance = pa / (pa + pd + 0.001f);
            return true;
        }

        public static float AttackTerrain(Terrain t) { return TerrainAtk(t, UnitType.Infantry); }
        public static float DefenceTerrain(Terrain t) { return TerrainDef(t); }

        static void Retreat(Division d, int fromEnemyProv)
        {
            var cur = Game.provs[d.prov];
            int best = -1; float bestD = -1f;
            foreach (int n in cur.nb)
            {
                var q = Game.provs[n];
                if (!Pathfinder.CanEnter(d.owner, q, false)) continue;
                if (d.type == UnitType.Navy && !q.IsSea) continue;
                if (Game.AtWar(d.owner, q.controller)) continue;
                if (HasEnemyGround(d.owner, n)) continue;
                float dd = Pathfinder.Dist(q, Game.provs[fromEnemyProv]);
                if (dd > bestD) { bestD = dd; best = n; }
            }
            if (best < 0)
            {
                // kacacak yeri olmayan kara birligi kusatilmistir ve teslim olur (kiyidaysa tahliye sansi var)
                if (d.type != UnitType.Navy && SeaNext(d.prov) == 0)
                {
                    Game.C(d.owner).losses += d.strength * 0.1f; d.strength = 0f;
                    if (d.owner == Game.playerTag) Game.NotifyFor(Game.Player, d.name + " " + cur.name + " bölgesinde kuşatıldı ve teslim oldu!", 2);
                    return;
                }
                d.strength -= d.type == UnitType.Navy ? 15f : 30f; d.org = 8f; return;
            }
            d.prov = best; d.path.Clear(); d.prog = 0; d.fighting = false; d.org = 10f; d.cooldown = 3; d.strength -= 2f;
        }

        static void AirOps()
        {
            for (int i = 0; i < Game.divisions.Count; i++)
            {
                var d = Game.divisions[i];
                if (d.type != UnitType.Air || d.path.Count > 0 || d.strength < 15f || d.org < 12f) continue;
                var home = Game.provs[d.prov];
                int bestP = -1, bestN = 0;
                CountEnemies(d, home.id, ref bestP, ref bestN);
                foreach (int n in home.nb) CountEnemies(d, n, ref bestP, ref bestN);
                if (bestP < 0) continue;
                int hit = 0;
                for (int k = 0; k < Game.divisions.Count && hit < 3; k++)
                {
                    var e = Game.divisions[k];
                    if (e.prov != bestP || !Game.AtWar(d.owner, e.owner)) continue;
                    if (e.type == UnitType.Air) { e.strength -= 1.5f; d.strength -= 1.2f; }
                    else { e.strength -= d.Atk * d.strength / 100f * 0.05f * Rnd(0.5f, 1.5f); e.org -= 1.6f; }
                    hit++;
                }
                d.org -= 1.6f;
            }
        }

        static void CountEnemies(Division d, int prov, ref int bestP, ref int bestN)
        {
            int n = 0;
            for (int k = 0; k < Game.divisions.Count; k++)
            {
                var e = Game.divisions[k];
                if (e.prov == prov && Game.AtWar(d.owner, e.owner)) n++;
            }
            if (n > bestN) { bestN = n; bestP = prov; }
        }

        static bool NearOwnCoast(Division d)
        {
            foreach (int n in Game.provs[d.prov].nb) if (Game.provs[n].controller == d.owner) return true;
            return false;
        }

        static void Recover()
        {
            for (int i = 0; i < Game.divisions.Count; i++)
            {
                var d = Game.divisions[i];
                if (d.fighting) continue;
                if (d.org < d.MaxOrg) d.org = Mathf.Min(d.MaxOrg, d.org + (d.supplied ? 1.3f : 0.3f));
                var p = Game.provs[d.prov];
                if (d.strength < 100f && d.supplied && (p.controller == d.owner || d.type == UnitType.Navy && NearOwnCoast(d)) && d.path.Count == 0 && !(d.type == UnitType.Air && d.org < 12f))
                    d.strength = Mathf.Min(100f, d.strength + 0.3f);
            }
        }

        // ====================== DIPLOMASI ======================
        public static string CanDeclare(Country a, Country d)
        {
            if (a.pacts.Contains(d.tag) && !a.ai) return "Saldırmazlık paktı var (bozmak için Diplomasi'den feshet).";
            if (a == d || !a.alive || !d.alive) return "Geçersiz hedef.";
            if (a.atWar.Contains(d.tag)) return "Zaten savaştasınız.";
            if (Game.Allied(a.tag, d.tag)) return "Aynı ittifaktasınız.";
            if (a.cooldowns.ContainsKey("truce_" + d.tag)) return "Ateşkes sürüyor (" + a.cooldowns["truce_" + d.tag] + " gün).";
            if (a.ideology == Ideology.Democracy && !a.Has("total_war") && a.warSupport < 0.25f && !d.atWar.Contains(a.tag))
                return "Savaş desteği yetersiz (en az %25 gerekli).";
            return null;
        }

        public static string DeclareWar(Country a, Country d)
        {
            string why = CanDeclare(a, d);
            if (why != null) return why;
            JoinWar(a, d);
            if (a.faction != null)
                foreach (var m in new List<string>(Game.factions[a.faction].members))
                {
                    var mc = Game.C(m);
                    if (mc == null || !mc.alive || mc == a || mc == d || Game.Allied(m, d.tag) || mc.atWar.Contains(d.tag)) continue;
                    JoinWar(mc, d);
                }
            if (d.faction != null)
                foreach (var m in new List<string>(Game.factions[d.faction].members))
                {
                    var mc = Game.C(m);
                    if (mc == null || !mc.alive || mc == d || mc == a || Game.Allied(m, a.tag) || mc.atWar.Contains(a.tag)) continue;
                    JoinWar(mc, a);
                }
            foreach (var g in Game.countries)
            {
                if (!g.alive || g == a || g == d || !g.guarantees.Contains(d.tag)) continue;
                if (Game.Allied(g.tag, a.tag) || g.atWar.Contains(a.tag)) continue;
                JoinWar(g, a);
            }
            Game.AddNews(a.name + ", " + d.name + " devletine savaş ilan etti.", true); Diplomacy2.AddTension(8f);
            a.warSupport = Mathf.Clamp01(a.warSupport + (a.ideology == Ideology.Democracy ? -0.04f : 0.03f));
            d.warSupport = Mathf.Clamp01(d.warSupport + 0.25f);
            Game.Notify(a.name + ", " + d.name + " devletine savaş ilan etti!", (d.tag == Game.playerTag) ? 2 : (a.tag == Game.playerTag ? 1 : 0));
            return null;
        }

        static void JoinWar(Country a, Country b)
        {
            a.pacts.Remove(b.tag); b.pacts.Remove(a.tag);
            a.atWar.Add(b.tag); b.atWar.Add(a.tag);
        }

        public static void MakePeace(Country a, Country b, bool notify = true)
        {
            a.atWar.Remove(b.tag); b.atWar.Remove(a.tag);
            foreach (var p in Game.provs)
            {
                if (p == null) continue;
                if (p.controller == a.tag && p.owner == b.tag) { p.controller = b.tag; Game.RaiseProvince(p.id); }
                else if (p.controller == b.tag && p.owner == a.tag) { p.controller = a.tag; Game.RaiseProvince(p.id); }
            }
            ExpelTrespassers();
            if (notify) Game.Notify(a.name + " ve " + b.name + " arasında barış yapıldı.", 0);
        }

        public static void ExpelTrespassers()
        {
            for (int i = 0; i < Game.divisions.Count; i++)
            {
                var d = Game.divisions[i];
                var p = Game.provs[d.prov];
                if (p.IsSea || Pathfinder.CanEnter(d.owner, p, false)) continue;
                var path = Pathfinder.Nearest(d.owner, d.prov, q => q.owner == d.owner || Game.Allied(d.owner, q.owner), 99999f, UnitType.Air);
                if (path != null && path.Count > 0) d.prov = path[path.Count - 1];
                d.path.Clear(); d.prog = 0; d.fighting = false;
            }
            for (int i = 0; i < Game.divisions.Count; i++) if (Game.divisions[i].fighting && !HasEnemyGround(Game.divisions[i].owner, Game.divisions[i].fightTarget)) Game.divisions[i].fighting = false;
        }

        // savas bittiginde (baris, teslim olma, yikilma) isgal cizgileri temizlenir
        public static void Liberate()
        {
            for (int i = 1; i < Game.provs.Length; i++)
            {
                var p = Game.provs[i];
                if (p.IsSea || p.controller == p.owner || Game.AtWar(p.owner, p.controller)) continue;
                var o = Game.C(p.owner);
                if (o != null && o.alive) p.controller = p.owner;
                else
                {
                    var c = Game.C(p.controller);
                    if (c == null || !c.alive) continue;
                    p.owner = p.controller;
                }
                Game.RaiseProvince(p.id);
            }
        }

        public static float WarScore(Country a, Country b)
        {
            float s = 0f;
            for (int i = 1; i < Game.provs.Length; i++)
            {
                var p = Game.provs[i];
                float v = Mathf.Max(1f, p.vp);
                if (p.owner == b.tag && p.controller != b.tag && Game.Allied(a.tag, p.controller)) s += v;
                if (p.owner == a.tag && p.controller != a.tag && Game.Allied(b.tag, p.controller)) s -= v;
            }
            return s;
        }

        public static bool ProposeAlliance(Country from, Country to, out string msg)
        {
            if (to.faction != null && to.faction != from.faction) { msg = to.name + " başka bir ittifakta."; return false; }
            if (to.faction != null && to.faction == from.faction) { msg = "Zaten müttefiksiniz."; return false; }
            if (Game.AtWar(from.tag, to.tag)) { msg = "Savaş halindesiniz."; return false; }
            int score = 0;
            if (from.ideology == to.ideology) score += 1; else score -= 1;
            var dFrom = CountryDefs.Get(from.tag); var dTo = CountryDefs.Get(to.tag);
            foreach (var r in dTo.rivals) { if (r == from.tag) score -= 3; if (Array.IndexOf(dFrom.rivals, r) >= 0 || from.atWar.Contains(r)) score += 2; }
            foreach (var e in to.atWar) if (from.atWar.Contains(e)) score += 2;
            if (from.major) score += 1;
            if (from.faction != null && Game.factions[from.faction].members.Count > 0)
                foreach (var m in Game.factions[from.faction].members) foreach (var r in dTo.rivals) if (r == m) score -= 3;
            if (score < 2) { msg = to.name + " teklifi reddetti."; return false; }
            JoinFaction(to, from);
            msg = to.name + " ittifaka katıldı."; return true;
        }

        public static void JoinFaction(Country c, Country leader)
        {
            if (leader.faction == null)
            {
                string id = "f_" + leader.tag;
                var f = new Faction { id = id, name = leader.adj + " Bloğu", leader = leader.tag };
                f.members.Add(leader.tag); leader.faction = id; Game.factions[id] = f;
            }
            var fac = Game.factions[leader.faction];
            if (!fac.members.Contains(c.tag)) fac.members.Add(c.tag);
            c.faction = fac.id;
            // faksiyonun savaslarina katil
            foreach (var m in fac.members)
            {
                var mc = Game.C(m); if (mc == null || mc == c) continue;
                foreach (var e in new List<string>(mc.atWar))
                {
                    var ec = Game.C(e);
                    if (ec != null && ec.alive && !Game.Allied(c.tag, e) && !c.atWar.Contains(e)) JoinWar(c, ec);
                }
            }
            Game.Notify(c.name + ", " + fac.name + " ittifakına katıldı.", 0);
        }

        public static void LeaveFaction(Country c)
        {
            if (c.faction == null) return;
            Faction f; if (Game.factions.TryGetValue(c.faction, out f)) { f.members.Remove(c.tag); if (f.members.Count == 0) Game.factions.Remove(f.id); else if (f.leader == c.tag) f.leader = f.members[0]; }
            c.faction = null;
        }

        // ====================== TOPRAK / KAPITULASYON ======================
        public static void TransferProvince(Province p, string newOwner)
        {
            p.owner = newOwner; p.controller = newOwner;
            Game.RaiseProvince(p.id);
        }

        public static void TransferByName(string fromTag, string key, Country to)
        {
            foreach (var p in Game.provs)
            {
                if (p == null || p.owner != fromTag) continue;
                if (p.name.ToLowerInvariant().Contains(key.ToLowerInvariant())) { TransferProvince(p, to.tag); }
            }
            Fixups();
        }

        public static void Fixups()
        {
            foreach (var c in Game.countries)
            {
                if (!c.alive) continue;
                if (Game.provs[c.capital].owner != c.tag)
                {
                    Province best = null;
                    foreach (var p in Game.OwnedBy(c.tag)) if (best == null || p.vp > best.vp) best = p;
                    if (best != null) c.capital = best.id; else Kill(c, false);
                }
            }
            ExpelTrespassers();
        }

        public static void Annex(Country a, Country t)
        {
            if (!t.alive || a == t) return;
            foreach (var p in Game.OwnedBy(t.tag)) TransferProvince(p, a.tag);
            Kill(t, false);
            Fixups();
            Game.AddNews(a.name + ", " + t.name + " devletini ilhak etti.", true); Diplomacy2.AddTension(5f);
            Game.Notify(a.name + ", " + t.name + " devletini ilhak etti.", a.tag == Game.playerTag ? 1 : 0);
        }

        public static void Kill(Country c, bool capitulated)
        {
            if (!c.alive) return;
            c.alive = false;
            for (int i = Game.divisions.Count - 1; i >= 0; i--) if (Game.divisions[i].owner == c.tag) Game.divisions.RemoveAt(i);
            LeaveFaction(c);
            foreach (var o in Game.countries) { o.atWar.Remove(c.tag); o.guarantees.Remove(c.tag); }
            c.atWar.Clear(); c.lines.Clear(); c.build.Clear();
            Game.RaiseDivisions();
            if (c.tag == Game.playerTag) Game.gameOver = true;
            Game.RaiseDied(c);
        }

        static bool HomeLand(Country c, Province p)
        {
            var cap = Game.provs[c.capital];
            float dx = MapData.WrapDx(p.pos.x - cap.pos.x), dz = p.pos.z - cap.pos.z;
            return p.baseTag == c.tag && (c.tag == "SOV" || c.tag == "USA" || c.tag == "CHI" || dx * dx + dz * dz < 45f * 45f);
        }

        static void CheckCapitulation(Country c)
        {
            if (c.atWar.Count == 0) return;
            float total = 0f, lost = 0f;
            for (int i = 1; i < Game.provs.Length; i++)
            {
                var p = Game.provs[i];
                if (p.owner != c.tag) continue;
                // somurgeler teslim olma hesabina cok az etki eder
                float v = Mathf.Max(1f, p.vp) * (HomeLand(c, p) ? 1f : 0.1f); total += v;
                if (p.controller != c.tag && Game.AtWar(c.tag, p.controller)) lost += v;
            }
            if (total <= 0f) { Kill(c, false); return; }
            var cap = Game.provs[c.capital];
            bool capLost = cap.controller != c.tag && Game.AtWar(c.tag, cap.controller);
            float frac = lost / total;
            // genis ulkeler derinlige cekilerek direnir
            bool deep = c.tag == "CHI" || c.tag == "SOV" || c.tag == "USA";
            if (c.tag == "CHI" && Game.historical && Game.date.Year < 1943) return;
            bool core = c.tag == "GER" || c.tag == "ITA" || c.tag == "ENG"; // sanayi gucleri daha uzun direnir
            if (deep ? frac >= (c.tag == "CHI" ? 0.95f : 0.82f) : core ? ((capLost && frac >= 0.65f) || frac >= 0.85f) : ((capLost && frac >= 0.4f) || frac >= 0.8f)) { if (!Peace.Conference(c)) Capitulate(c); }
        }

        public static void Capitulate(Country c)
        {
            string victor = null; float best = -1f;
            // gercek senaryo: oyuncunun tarafi almadikca buyuk gucler savasmaya devam eder (surgun hukumeti / topyekun savas)
            if (Game.historical && c.ai && (c.tag == "ENG" || c.tag == "USA" || c.tag == "SOV" || (c.tag == "GER" && Game.date.Year < 1944)))
            {
                string holder = Game.provs[c.capital].controller;
                if (holder != Game.playerTag && !Game.Allied(Game.playerTag, holder)) return;
            }
            var score = new Dictionary<string, float>();
            for (int i = 1; i < Game.provs.Length; i++)
            {
                var p = Game.provs[i];
                if (p.owner != c.tag || p.controller == c.tag || !Game.AtWar(c.tag, p.controller)) continue;
                float v; score.TryGetValue(p.controller, out v); score[p.controller] = v + Mathf.Max(1, p.vp);
            }
            foreach (var kv in score) if (kv.Value > best) { best = kv.Value; victor = kv.Key; }
            if (victor == null) foreach (var e in c.atWar) { victor = e; break; }
            foreach (var p in Game.OwnedBy(c.tag))
            {
                string to = (p.controller != c.tag && Game.AtWar(c.tag, p.controller)) ? p.controller : victor;
                if (to != null) TransferProvince(p, to);
            }
            Game.Notify(c.name + " teslim oldu!", c.tag == Game.playerTag ? 2 : 1);
            Game.AddNews(c.name + " teslim oldu.", true); Diplomacy2.AddTension(3f);
            Kill(c, true);
            Fixups();
        }
    }
}
