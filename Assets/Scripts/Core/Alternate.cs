using System;
using System.Collections.Generic;
using UnityEngine;

namespace IronDawn
{
    // alternatif senaryo: tarihsel olaylar kapali, dunya rastgele sekillenir
    public static class Alternate
    {
        class Twist { public string text; public Action apply; public string[] tags; }
        static readonly List<string> story = new List<string>();

        static bool Free(string t) { var c = Game.C(t); return c != null && c.alive && t != Game.playerTag; }

        static void Change(string tag, Ideology id, string leader)
        {
            var c = Game.C(tag); c.ideology = id; c.leader = leader;
            if (c.faction != null) Sim.LeaveFaction(c);
        }

        static void Bloc(string leader, params string[] others)
        {
            var l = Game.C(leader); if (l == null || !l.alive) return;
            foreach (var t in others) if (Free(t)) { var c = Game.C(t); if (c.faction != null) Sim.LeaveFaction(c); Sim.JoinFaction(c, l); }
        }

        public static void Setup()
        {
            var all = new List<Twist>
            {
                new Twist { tags = new[] { "GER" }, text = "Almanya'da bir darbe Hitler'i devirdi; Kayzer'in tahtı geri döndü.", apply = () => Change("GER", Ideology.Neutral, "Kayzer III. Wilhelm") },
                new Twist { tags = new[] { "SOV" }, text = "Stalin devrildi; Troçki dünya devrimi için Moskova'ya döndü.", apply = () => { Game.C("SOV").leader = "Lev Troçki"; Game.C("SOV").warSupport = 0.8f; } },
                new Twist { tags = new[] { "FRA" }, text = "Fransa'da Halk Cephesi devrimle komünist bir cumhuriyet kurdu.", apply = () => { Change("FRA", Ideology.Communism, "Maurice Thorez"); if (Free("SOV")) Bloc("SOV", "FRA"); } },
                new Twist { tags = new[] { "ENG" }, text = "Britanya'da Oswald Mosley iktidarı ele geçirdi.", apply = () => { Change("ENG", Ideology.Fascism, "Oswald Mosley"); Game.C("ENG").warSupport = 0.55f; } },
                new Twist { tags = new[] { "USA" }, text = "Amerika yalnızcılığı erken bıraktı ve dev bir silahlanma başlattı.", apply = () => { var u = Game.C("USA"); u.warSupport = 0.7f; E.AddFactories(u, true, 10); } },
                new Twist { tags = new[] { "ITA" }, text = "Roma'da Mussolini düştü; kral Müttefiklere yanaştı.", apply = () => { Change("ITA", Ideology.Neutral, "Kral III. Vittorio Emanuele"); Bloc("ENG", "ITA"); } },
                new Twist { tags = new[] { "YUG", "GRE", "ROM" }, text = "Balkan ülkeleri ortak savunma bloğu kurdu.", apply = () => Bloc("YUG", "GRE", "ROM", "BUL") },
                new Twist { tags = new[] { "POL", "LIT" }, text = "Varşova, Baltık'tan Balkanlara uzanan bir ittifak (Intermarium) kurdu.", apply = () => Bloc("POL", "LIT", "LAT", "EST", "HUN") },
                new Twist { tags = new[] { "JAP", "CHI" }, text = "Tokyo ve Çungking beklenmedik bir ateşkes imzaladı.", apply = () => { Sim.MakePeace(Game.C("JAP"), Game.C("CHI"), false); } },
                new Twist { tags = new[] { "BRA", "ARG" }, text = "Güney Amerika'da Brezilya önderliğinde yeni bir güç bloğu doğdu.", apply = () => Bloc("BRA", "ARG", "URU", "PAR", "BOL") },
                new Twist { tags = new[] { "SPA" }, text = "İspanya, Mihver'e resmen katıldı.", apply = () => Bloc("GER", "SPA") },
            };
            story.Clear();
            int want = 4;
            while (want > 0 && all.Count > 0)
            {
                var t = all[Game.rng.Next(all.Count)]; all.Remove(t);
                bool ok = true; foreach (var tag in t.tags) if (tag == Game.playerTag || Game.C(tag) == null || !Game.C(tag).alive) ok = false;
                if (!ok) continue;
                t.apply(); story.Add(t.text); want--;
            }
        }

        public static void ShowIntro()
        {
            if (story.Count == 0 || Game.Player == null) return;
            var ge = new GameEvent { id = "alt", title = "Alternatif Tarih", desc = "Bu dünyada işler başka yürüdü:\n\n• " + string.Join("\n• ", story.ToArray()) };
            ge.Opt("Tarihi yeniden yaz");
            Game.RaisePopup(ge, Game.Player);
        }

        // zaman icinde ayni ideolojideki yalniz ulkeler bloklara katilir
        public static void Daily()
        {
            if (Game.date.Day != 15 || Game.rng.NextDouble() > 0.35) return;
            var loose = Game.countries.FindAll(c => c.alive && c.ai && c.faction == null && !c.AtWarAny);
            if (loose.Count == 0 || Game.factions.Count == 0) return;
            var pick = loose[Game.rng.Next(loose.Count)];
            var options = new List<Country>();
            foreach (var f in Game.factions.Values)
            {
                var l = Game.C(f.leader);
                if (l != null && l.alive && l.tag != Game.playerTag && l.ideology == pick.ideology && !l.AtWarAny) options.Add(l);
            }
            if (options.Count > 0) Sim.JoinFaction(pick, options[Game.rng.Next(options.Count)]);
        }
    }
}
