using System;

namespace IronDawn
{
    // İngiliz Odak Ağacı
    public static class FocusTreeENG
    {
        static bool Alive(string t) { var c = Game.C(t); return c != null && c.alive; }

        public static FocusTree Build()
        {
            var T = new FocusTree { id = "ENG", title = "İngiliz Odak Ağacı" };
            var I = FocusCat.Industry; var A = FocusCat.Army; var P = FocusCat.Politics; var D = FocusCat.Diplomacy;

            T.Add("e_rearm", "Yeniden Silahlanma", I, -4f, 0f, 35).Desc("Yatıştırma sona eriyor.").Fx(E.Mil(3), E.War(0.05f));
            T.Add("e_shadow", "Gölge Fabrikalar", I, -4.5f, 1f, 35).Needs("e_rearm").Desc("Uçak ve motor üretimi katlanır.").Fx(E.Mil(4), E.Mod("mil_output", 0.10f));
            T.Add("e_colony", "İmparatorluk Kaynakları", I, -3f, 1f, 35).Needs("e_rearm").Desc("Dört kıtadan malzeme ve asker.").Fx(E.Civ(3), E.Mp(400));
            T.Add("e_radar", "Radar Zinciri", I, -4.5f, 2f, 35).Needs("e_shadow").Desc("Adaları saran görünmez kalkan.").Fx(E.Mod("army_defense", 0.08f), E.Divs(UnitType.Air, 3));
            T.Add("e_bletch", "Bletchley Park", I, -4.5f, 3f, 45).Needs("e_radar").Desc("Enigma çözülüyor.").Fx(E.Mod("army_attack", 0.06f), E.PP(75));
            T.Add("e_bef", "Seferi Kuvvet", A, -1.5f, 0f, 30).Desc("Kıtaya gönderilecek ordu.").Fx(E.Divs(UnitType.Infantry, 4));
            T.Add("e_home", "Anavatan Muhafızları", A, -0.5f, 1f, 30).Needs("e_bef").Desc("Her İngiliz sahilini savunur.").Fx(E.Divs(UnitType.Infantry, 4), E.Mod("army_defense", 0.05f));
            T.Add("e_navy", "Kraliyet Donanması", A, -2f, 1f, 35).Needs("e_bef").Desc("Denizlere hükmet.").Fx(E.Divs(UnitType.Navy, 5));
            T.Add("e_raf", "Kraliyet Hava Kuvvetleri", A, -0.5f, 2f, 35).Needs("e_home").Desc("Spitfire filoları.").Fx(E.Divs(UnitType.Air, 4));
            T.Add("e_desert", "Çöl Fareleri", A, -2f, 2f, 35).Needs("e_navy").Desc("7. Zırhlı Tümen.").Fx(E.Divs(UnitType.Armor, 3), E.Mod("army_org", 0.08f));
            T.Add("e_land", "Çıkarma Harekâtı", A, -1.5f, 3f, 40).From(1943, 6, 1).Any("e_desert", "e_raf").Desc("Avrupa'ya dönüş.").Fx(E.Mod("army_attack", 0.10f), E.Divs(UnitType.Infantry, 4), E.Divs(UnitType.Armor, 2));
            T.Add("e_gov", "Westminster Krizi", P, 2f, 0f, 30).Desc("Ülke yönünü seçiyor.").Fx(E.PP(60));
            T.Add("e_church", "Churchill Hükümeti", P, 1f, 1f, 35).From(1940, 5, 10).Needs("e_gov").Excl("e_appease", "e_mosley").Desc("Kan, emek, ter ve gözyaşı.").Fx(E.War(0.25f), E.Stab(0.05f), E.Flag("total_war"));
            T.Add("e_usa", "Özel İlişki", D, 1f, 2f, 35).From(1940, 9, 1).Needs("e_church").When(c => Alive("USA"), "Hedef artık yok.").Desc("Washington ile köprü.").Fx(E.Mil(2), E.PP(50));
            T.Add("e_grand", "Büyük İttifak", D, 1f, 3f, 35).From(1941, 6, 23).Needs("e_usa").When(c => Alive("SOV"), "Hedef artık yok.").Desc("Moskova ile ortak cephe.").Fx(E.War(0.10f), E.Mod("pp_gain", 0.15f), E.Guarantee("SOV"));
            T.Add("e_balk", "Akdeniz Stratejisi", D, 0f, 4f, 35).From(1943, 1, 1).Needs("e_grand").Desc("Balkanlar ve Türkiye üzerinden baskı.").Fx(E.Guarantee("GRE"), E.Guarantee("TUR"), E.Divs(UnitType.Infantry, 3));
            T.Add("e_appease", "Zamanımızda Barış", P, 3f, 1f, 35).Needs("e_gov").Excl("e_church", "e_mosley").Desc("Ne pahasına olursa olsun barış.").Fx(E.Stab(0.10f), E.Civ(3), E.War(-0.10f));
            T.Add("e_league", "Commonwealth Birliği", D, 3f, 2f, 35).Needs("e_appease").Desc("Dominyonlarla tek blok.").Fx(E.Ally("AST"), E.Ally("NZL"), E.Ally("SAF"), E.Mod("manpower_gain", 0.15f));
            T.Add("e_mosley", "İngiliz Faşistler Birliği", P, 5f, 1f, 45).Needs("e_gov").Excl("e_church", "e_appease").Desc("Mosley iktidara yürür.").Fx(E.Ideo(Ideology.Fascism), E.Stab(-0.10f), E.War(0.20f));
            T.Add("e_empire", "İmparatorluk Önce", P, 5f, 2f, 40).Needs("e_mosley").When(c => Alive("FRA"), "Hedef artık yok.").Desc("Eski rakiple hesaplaşma.").Fx(E.Flag("total_war"), E.DeclareWar("FRA"), E.Divs(UnitType.Armor, 3));
            T.aiOrder.AddRange(new[] { "e_rearm", "e_bef", "e_gov", "e_church", "e_shadow", "e_navy", "e_home", "e_radar", "e_raf", "e_colony", "e_desert", "e_usa", "e_bletch", "e_land", "e_grand", "e_balk" });
            return T;
        }
    }
}
