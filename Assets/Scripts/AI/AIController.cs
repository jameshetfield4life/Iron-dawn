using System;
using System.Collections.Generic;
using UnityEngine;

namespace IronDawn
{
    public static class AI
    {
        static System.Random R { get { return Game.rng; } }

        public static void Think(Country c)
        {
            if (c.curFocus == null) { var f = FocusTrees.AiPick(c); if (f != null) Sim.StartFocus(c, f); }
            Production(c);
            Deploy(c);
            Construction(c);
            ConsiderWar(c);
            Armies(c);
        }

        static void Production(Country c)
        {
            if (c.mil <= 0) return;
            if (c.lines.Count == 0)
            {
                Sim.AddLine(c, UnitType.Infantry);
                if (c.mil >= 6) { Sim.AddLine(c, UnitType.Armor); }
                if (c.mil >= 9) { Sim.AddLine(c, UnitType.Air); }
                if (c.mil >= 14 && CountryDefs.Get(c.tag).nav > 0) Sim.AddLine(c, UnitType.Navy);
            }
            float[] share = c.lines.Count == 1 ? new[] { 1f } : (c.lines.Count == 2 ? new[] { 0.65f, 0.35f } : (c.lines.Count == 3 ? new[] { 0.5f, 0.3f, 0.2f } : new[] { 0.45f, 0.25f, 0.18f, 0.12f }));
            for (int i = 0; i < c.lines.Count; i++) c.lines[i].factories = 0;
            int left = c.mil;
            for (int i = 0; i < c.lines.Count; i++)
            {
                int n = i == c.lines.Count - 1 ? left : Mathf.Min(left, Mathf.RoundToInt(c.mil * share[Mathf.Min(i, share.Length - 1)]));
                c.lines[i].factories = n; left -= n;
            }
        }

        static void Deploy(Country c)
        {
            var cap = Game.provs[c.capital];
            int target = c.capital;
            if (cap.controller != c.tag)
            {
                target = 0;
                foreach (var p in Game.OwnedBy(c.tag)) if (p.controller == c.tag) { target = p.id; break; }
                if (target == 0) return;
            }
            int ships = 0; foreach (var d in Game.divisions) if (d.owner == c.tag && d.type == UnitType.Navy) ships++;
            if (c.pool[3] > 0 && ships < CountryDefs.Get(c.tag).nav + 4)
            {
                foreach (var p in Game.OwnedBy(c.tag))
                    if (p.controller == c.tag && Sim.SeaNext(p.id) != 0) { string e3; Sim.Deploy(c, UnitType.Navy, p.id, out e3); break; }
            }
            // tumen tavani: telefonu yormamak ve sonsuz orduyu onlemek icin
            var def = CountryDefs.Get(c.tag);
            int cap2 = Mathf.Min(34, Mathf.Max(Game.StartDivisions(def), 4 + (int)(c.mil * 0.8f)));
            for (int t = 0; t < 3; t++)
            {
                int guard = 0;
                while (c.pool[t] > 0 && c.manpower >= Sim.DivisionManpower && guard++ < 6 && Game.DivisionCount(c.tag) < cap2) { string e; Sim.Deploy(c, (UnitType)t, target, out e); }
            }
        }

        static void Construction(Country c)
        {
            if (c.build.Count >= 3 || c.civ <= 0) return;
            if (R.NextDouble() > 0.5) return;
            var cand = new List<Province>();
            foreach (var p in Game.OwnedBy(c.tag)) if (p.controller == c.tag && p.civ + p.mil < 12 && p.ind > 2f) cand.Add(p);
            if (cand.Count == 0) return;
            var pick = cand[R.Next(cand.Count)];
            string err; Sim.StartConstruction(c, pick.id, R.NextDouble() < 0.6, out err);
        }

        static bool Adjacent(Country c, string t)
        {
            foreach (var p in Game.provs)
            {
                if (p == null || p.owner != c.tag) continue;
                foreach (int n in p.nb) if (Game.provs[n].owner == t) return true;
                foreach (int n in p.sea) if (Game.provs[n].owner == t) return true;
                foreach (int n in p.nb) if (Game.provs[n].IsSea) foreach (int m in Game.provs[n].nb) if (Game.provs[m].owner == t) return true;
            }
            return false;
        }

        static float FactionPower(Country t)
        {
            float s = Game.Power(t);
            if (t.faction != null) foreach (var m in Game.factions[t.faction].members) { var mc = Game.C(m); if (mc != null && mc != t && mc.alive) s += Game.Power(mc) * 0.8f; }
            return s;
        }

        static void ConsiderWar(Country c)
        {
            if (Game.date < new DateTime(1939, Game.historical ? 9 : 5, 1)) return;
            var def = CountryDefs.Get(c.tag);
            bool aggr = def.aggressive || (c.major && c.ideology != Ideology.Democracy);
            if (!aggr || c.atWar.Count >= 2) return;
            // buyuk guclerin ilk yil savaslari tarihsel senaryodan gelir
            if (c.major && Game.historical && Game.date.Year < 1943) return;
            if (R.NextDouble() > (Game.historical ? 0.012 : (c.major ? 0.03 : 0.012))) return;
            foreach (var rt in def.rivals)
            {
                var t = Game.C(rt);
                if (t == null || !t.alive || Game.Allied(c.tag, rt) || c.atWar.Contains(rt)) continue;
                if (c.Has("ger_sov_pact") && t.Has("ger_sov_pact")) continue;
                if (Game.Power(c) < FactionPower(t) * (Game.historical ? 1.4f : 1.1f)) continue;
                if (!Adjacent(c, rt)) continue;
                if (Sim.CanDeclare(c, t) != null) continue;
                Sim.DeclareWar(c, t);
                return;
            }
        }

        static void Armies(Country c)
        {
            var mine = new List<Division>();
            foreach (var d in Game.divisions) if (d.owner == c.tag && !d.fighting && d.path.Count == 0 && d.cooldown <= 0 && d.org > 25f) mine.Add(d);
            if (mine.Count == 0) return;
            int budget = c.major ? 24 : 12;
            bool war = c.atWar.Count > 0;
            // tuhaf savas: Fransa ve Ingiltere 10 Mayis 1940'tan once Almanya'ya saldirmaz
            bool phony = Game.historical && Game.date < new DateTime(1940, 5, 10);
            foreach (var d in mine)
            {
                if (budget-- <= 0) break;
                if (war)
                {
                    if (d.type == UnitType.Air)
                    {
                        var ap = Pathfinder.Nearest(c.tag, d.prov, p => p.controller == c.tag && FrontNear(c, p), 600f, UnitType.Air);
                        if (ap != null && ap.Count > 0 && !FrontNear(c, Game.provs[d.prov])) Sim.OrderMove(new List<Division> { d }, ap[ap.Count - 1]);
                        continue;
                    }
                    if (d.type == UnitType.Navy)
                    {
                        if (R.NextDouble() < 0.25)
                        {
                            var np = Pathfinder.Nearest(c.tag, d.prov, p => p.IsSea && EnemyNear(c, p), 1500f, UnitType.Navy);
                            if (np != null && np.Count > 0) Sim.OrderMove(new List<Division> { d }, np[np.Count - 1]);
                        }
                        continue;
                    }
                    var path = Pathfinder.Nearest(c.tag, d.prov, p => Game.AtWar(c.tag, p.controller) && !(phony && Phony(c.tag, p.controller)) && !Cautious(c, p), 900f, d.type);
                    // deniz asiri cikarma: yakinda cephe yoksa bazen uzaga bak
                    if (path == null && R.NextDouble() < 0.06) path = Pathfinder.Nearest(c.tag, d.prov, p => Game.AtWar(c.tag, p.controller) && !(phony && Phony(c.tag, p.controller)) && !Cautious(c, p), 4000f, d.type);
                    // Cin cephesi yipratma savasi: Japonya yavas ilerler
                    if (path != null && path.Count > 0 && ChinaFront(c.tag, Game.provs[path[path.Count - 1]].controller) && R.NextDouble() > 0.06) path = null;
                    // denizde ustunluk yoksa cikarma yapma
                    if (path != null && path.Count > 0 && CrossesSea(path) && Fleet(Game.provs[path[path.Count - 1]].controller) > Fleet(c.tag)) path = null;
                    if (path != null && path.Count > 0) Sim.OrderMove(new List<Division> { d }, path[path.Count - 1]);
                }
                else if (R.NextDouble() < 0.05 && d.type != UnitType.Air)
                {
                    var def = CountryDefs.Get(c.tag);
                    var path = Pathfinder.Nearest(c.tag, d.prov, p => p.owner == c.tag && p.controller == c.tag && BorderRival(p, def), 500f, d.type);
                    if (path != null && path.Count > 0 && !BorderRival(Game.provs[d.prov], def)) Sim.OrderMove(new List<Division> { d }, path[path.Count - 1]);
                }
            }
        }

        static bool Phony(string a, string b)
        {
            bool axisA = a == "GER" || a == "ITA", axisB = b == "GER" || b == "ITA";
            bool westA = a == "FRA" || a == "ENG", westB = b == "FRA" || b == "ENG";
            return (axisA && westB) || (westA && axisB);
        }

        // Bati demokrasileri 1942'den once Alman anavatanina yurumez (sadece savunur / geri alir)
        static bool Cautious(Country c, Province p)
        {
            return Game.historical && (c.tag == "FRA" || c.tag == "ENG") && Game.date.Year < 1943 && (p.owner == "GER" || p.owner == "ITA");
        }

        static bool ChinaFront(string a, string b)
        {
            return ((a == "JAP" || a == "MAN") && b == "CHI") || (a == "CHI" && (b == "JAP" || b == "MAN"));
        }

        static bool CrossesSea(List<int> path) { foreach (int id in path) if (Game.provs[id].IsSea) return true; return false; }

        // ulkenin ve muttefiklerinin filo sayisi
        static int Fleet(string tag)
        {
            int n = 0;
            foreach (var d in Game.divisions) if (d.type == UnitType.Navy && (d.owner == tag || Game.Allied(tag, d.owner))) n++;
            return n;
        }

        static bool EnemyNear(Country c, Province p)
        {
            foreach (int n in p.nb) if (Game.AtWar(c.tag, Game.provs[n].controller)) return true;
            foreach (var d in Game.divisions) if (d.prov == p.id && Game.AtWar(c.tag, d.owner)) return true;
            return false;
        }

        static bool FrontNear(Country c, Province p)
        {
            foreach (int n in p.nb) if (Game.AtWar(c.tag, Game.provs[n].controller)) return true;
            return false;
        }

        static bool BorderRival(Province p, CountryDef def)
        {
            foreach (int n in p.nb) { var q = Game.provs[n]; if (q.owner != p.owner && Array.IndexOf(def.rivals, q.owner) >= 0) return true; }
            return false;
        }
    }
}
