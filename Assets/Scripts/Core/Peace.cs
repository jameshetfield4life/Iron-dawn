using System;
using System.Collections.Generic;
using UnityEngine;

namespace IronDawn
{
    public class PeaceOffer
    {
        public HashSet<int> demand = new HashSet<int>();
        public bool puppet, reparations, disarm;
        public bool Empty { get { return demand.Count == 0 && !puppet && !reparations && !disarm; } }
    }

    // baris muzakereleri ve baris konferansi
    public static class Peace
    {
        public const int TruceDays = 360;

        // bir tarafin baristaki uyeleri: ittifak lideriyse tum ittifak
        public static List<Country> Side(Country c, Country enemy)
        {
            var l = new List<Country> { c };
            Faction f;
            if (c.faction != null && Game.factions.TryGetValue(c.faction, out f) && f.leader == c.tag)
                foreach (var m in f.members) { var mc = Game.C(m); if (mc != null && mc != c && mc.alive && m != enemy.tag) l.Add(mc); }
            return l;
        }

        static bool InSide(List<Country> s, string tag) { foreach (var c in s) if (c.tag == tag) return true; return false; }

        // muzakerede istenebilecek dusman eyaletleri
        public static List<Province> Claimable(Country me, Country them)
        {
            var mine = Side(me, them);
            var l = new List<Province>();
            for (int i = 1; i < Game.provs.Length; i++)
            {
                var p = Game.provs[i];
                if (p.IsSea || p.owner != them.tag) continue;
                bool occ = InSide(mine, p.controller);
                bool border = false;
                if (!occ) foreach (int n in p.nb) { var q = Game.provs[n]; if (!q.IsSea && q.owner == me.tag) { border = true; break; } }
                if (occ || border) l.Add(p);
            }
            l.Sort((a, b) =>
            {
                bool ao = a.controller != them.tag, bo = b.controller != them.tag;
                return ao != bo ? (ao ? -1 : 1) : b.vp.CompareTo(a.vp);
            });
            return l;
        }

        public static float Cost(Country me, Country them, PeaceOffer o)
        {
            float cost = 0f;
            var mine = Side(me, them);
            foreach (int id in o.demand)
            {
                var p = Game.provs[id];
                cost += InSide(mine, p.controller) ? 0.5f + p.vp * 0.6f : 4f + p.vp * 2f;
            }
            if (o.reparations) cost += 12f;
            if (o.disarm) cost += 16f;
            if (o.puppet)
            {
                float total = 0f; foreach (var p in Game.OwnedBy(them.tag)) total += p.vp;
                cost += 20f + total * 0.5f;
            }
            return cost;
        }

        // karsi tarafin vermeye razi oldugu miktar
        public static float Leverage(Country me, Country them)
        {
            var mine = Side(me, them); var theirs = Side(them, me);
            float s = 0f, theirVp = 0f, theirLost = 0f;
            for (int i = 1; i < Game.provs.Length; i++)
            {
                var p = Game.provs[i];
                if (p.IsSea) continue;
                if (p.owner == them.tag) theirVp += Mathf.Max(1, p.vp);
                if (InSide(theirs, p.owner) && InSide(mine, p.controller)) { s += p.vp + 1f; if (p.owner == them.tag) theirLost += Mathf.Max(1, p.vp); }
                if (InSide(mine, p.owner) && InSide(theirs, p.controller)) s -= p.vp + 1f;
            }
            float frac = theirVp > 0 ? theirLost / theirVp : 0f;
            s += frac * 40f;
            float pm = 0f, pt = 0f; foreach (var c in mine) pm += Game.Power(c); foreach (var c in theirs) pt += Game.Power(c);
            s += Mathf.Clamp((pm / Mathf.Max(1f, pt) - 1f) * 8f, -12f, 16f);
            s -= (them.warSupport - 0.5f) * 14f;
            return s;
        }

        public static bool Acceptable(Country me, Country them, PeaceOffer o)
        {
            float lev = Leverage(me, them);
            return o.Empty ? lev >= -6f : Cost(me, them, o) <= lev;
        }

        public static bool Propose(Country me, Country them, PeaceOffer o, out string msg)
        {
            if (!me.atWar.Contains(them.tag)) { msg = "Savaş halinde değilsiniz."; return false; }
            if (!Acceptable(me, them, o)) { msg = them.name + " şartları reddetti. Daha fazla toprak işgal edin ya da taleplerinizi azaltın."; return false; }
            Apply(me, them, o);
            msg = them.name + " barış şartlarını kabul etti."; return true;
        }

        public static void Apply(Country me, Country them, PeaceOffer o)
        {
            var mine = Side(me, them); var theirs = Side(them, me);
            var gain = new List<Province>(); foreach (int id in o.demand) if (Game.provs[id].owner == them.tag) gain.Add(Game.provs[id]);
            End(mine, theirs);
            foreach (var p in gain) Sim.TransferProvince(p, me.tag);
            if (o.reparations) { TakeFactories(them, me, true, 3); TakeFactories(them, me, false, 3); }
            if (o.disarm)
            {
                bool odd = false;
                for (int i = Game.divisions.Count - 1; i >= 0; i--)
                    if (Game.divisions[i].owner == them.tag) { odd = !odd; if (odd) Game.divisions.RemoveAt(i); }
                them.lines.Clear();
            }
            Sim.Fixups();
            if (o.puppet && them.alive) MakePuppet(me, them);
            Sim.RecalcFactories();
            Game.RaiseDivisions();
            Game.Notify("Barış antlaşması imzalandı: " + me.name + " – " + them.name, me.tag == Game.playerTag ? 1 : 0);
        }

        static void End(List<Country> a, List<Country> b)
        {
            foreach (var x in a)
                foreach (var y in b)
                {
                    x.cooldowns["truce_" + y.tag] = TruceDays; y.cooldowns["truce_" + x.tag] = TruceDays;
                    if (x.atWar.Contains(y.tag)) Sim.MakePeace(x, y, false);
                }
        }

        static void TakeFactories(Country from, Country to, bool military, int n)
        {
            int taken = 0;
            foreach (var p in Game.OwnedBy(from.tag))
            {
                while (taken < n && (military ? p.mil : p.civ) > 0) { if (military) p.mil--; else p.civ--; taken++; }
                if (taken >= n) break;
            }
            E.AddFactories(to, military, taken);
        }

        static void MakePuppet(Country me, Country them)
        {
            if (them.faction != null) Sim.LeaveFaction(them);
            them.ideology = me.ideology;
            them.flags.Add("puppet_" + me.tag);
            them.leader = "Geçici Hükümet";
            Sim.JoinFaction(them, me);
        }

        // ---------- teslimiyet sonrasi baris konferansi (oyuncu galipse) ----------
        public static bool Conference(Country loser)
        {
            var me = Game.Player;
            if (me == null || !me.alive || me.ai || !Game.HasPopup || !me.atWar.Contains(loser.tag)) return false;
            bool ours = false;
            foreach (var p in Game.OwnedBy(loser.tag)) if (p.controller == me.tag) { ours = true; break; }
            if (!ours) return false;
            if (loser.Has("conference")) return true;
            loser.flags.Add("conference");
            var winners = new List<Country> { me };
            foreach (var c in Game.countries) if (c.alive && c != me && Game.Allied(me.tag, c.tag) && c.atWar.Contains(loser.tag)) winners.Add(c);

            var ge = new GameEvent { id = "conf", title = "Barış Konferansı", desc = loser.name + " direnişin sonuna geldi ve ateşkes istiyor. Yenilen ülkenin kaderine sen karar vereceksin." };
            ge.Opt("Ülkeyi tamamen ilhak et", new Eff("Tüm topraklar galiplere geçer", c => { loser.flags.Remove("conference"); if (loser.alive) Sim.Capitulate(loser); }));
            ge.Opt("Kukla hükümet kur", new Eff("Ülke yaşar, ittifakına katılır, ordusu yarıya iner", c =>
            {
                loser.flags.Remove("conference"); if (!loser.alive) return;
                End(winners, new List<Country> { loser });
                Apply(me, loser, new PeaceOffer { disarm = true, puppet = true });
            }));
            ge.Opt("İşgal edilen toprakları al", new Eff("İşgal altındaki eyaletler senin olur, kalanı yaşar", c =>
            {
                loser.flags.Remove("conference"); if (!loser.alive) return;
                var keep = new List<KeyValuePair<Province, string>>();
                foreach (var p in Game.OwnedBy(loser.tag)) if (p.controller != loser.tag) keep.Add(new KeyValuePair<Province, string>(p, p.controller));
                if (keep.Count >= Game.OwnedBy(loser.tag).Count) { Sim.Capitulate(loser); return; }
                End(winners, new List<Country> { loser });
                foreach (var kv in keep) Sim.TransferProvince(kv.Key, kv.Value);
                Sim.Fixups(); Sim.RecalcFactories(); Game.RaiseDivisions();
            }));
            ge.Opt("Onurlu barış yap", new Eff("Sınırlar savaş öncesine döner, istikrar +10%", c =>
            {
                loser.flags.Remove("conference");
                me.stability = Mathf.Clamp01(me.stability + 0.1f);
                if (loser.alive) End(winners, new List<Country> { loser });
            }));
            Game.RaisePopup(ge, loser);
            return true;
        }

        // yapay zeka, kotu durumdaysa oyuncuya baris teklif eder
        public static void AiOffers()
        {
            var me = Game.Player;
            if (me == null || !me.alive || me.ai || !Game.HasPopup) return;
            foreach (var tag in new List<string>(me.atWar))
            {
                var them = Game.C(tag);
                if (them == null || !them.alive || them.cooldowns.ContainsKey("offer") || them.Has("conference")) continue;
                if (Leverage(me, them) < 28f) continue;
                them.cooldowns["offer"] = 180;
                var offer = new PeaceOffer();
                float lev = Leverage(me, them);
                foreach (var p in Claimable(me, them))
                {
                    if (p.controller == them.tag) continue;
                    offer.demand.Add(p.id);
                    if (Cost(me, them, offer) > lev * 0.8f) offer.demand.Remove(p.id);
                }
                var foe = them;
                var ge = new GameEvent { id = "offer", title = "Barış Teklifi", desc = them.name + " barış masasına oturmak istiyor. İşgal ettiğin " + offer.demand.Count + " eyaleti bırakmayı öneriyor." };
                ge.Opt("Teklifi kabul et", new Eff(offer.demand.Count + " eyalet senin olur", c => { if (foe.alive && me.atWar.Contains(foe.tag)) Apply(me, foe, offer); }));
                ge.Opt("Reddet, savaşa devam", new Eff("Savaş desteği +3%", c => me.warSupport = Mathf.Clamp01(me.warSupport + 0.03f)));
                Game.RaisePopup(ge, them);
                return;
            }
        }
    }
}
