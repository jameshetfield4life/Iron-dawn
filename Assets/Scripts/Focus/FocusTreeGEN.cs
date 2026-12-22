namespace IronDawn
{
    public static class FocusTreeGEN
    {
        public static FocusTree Build()
        {
            var T = new FocusTree { id = "GEN", title = "Ulusal Odak Ağacı" };
            T.Add("gen_root", "Ulusal Birlik", FocusCat.Politics, 0, 0, 30).Desc("Ülkeyi savaş öncesi dönemde tek bir hedef etrafında birleştirin.").Fx(E.Stab(0.05f), E.PP(25));
            T.Add("gen_industry", "Sanayi Kalkınması", FocusCat.Industry, -2, 1).Needs("gen_root").Desc("Devlet yatırımlarıyla yeni sivil fabrikalar kurulur.").Fx(E.Civ(2), E.Mod("construction_speed", 0.10f));
            T.Add("gen_milfac", "Askeri Sanayi", FocusCat.Industry, -2, 2).Needs("gen_industry").Desc("Sanayinin bir kısmı silah üretimine çevrilir.").Fx(E.Mil(2));
            T.Add("gen_arms", "Silah Üretim Hatları", FocusCat.Industry, -2, 3).Needs("gen_milfac").Desc("Seri üretim hatları verimi artırır.").Fx(E.Mod("mil_output", 0.10f));
            T.Add("gen_army", "Ordu Genişlemesi", FocusCat.Army, 0, 1).Needs("gen_root").Desc("Yeni tümenler kurulur.").Fx(E.Divs(UnitType.Infantry, 3), E.Mp(100));
            T.Add("gen_doctrine", "Doktrin Reformu", FocusCat.Army, 0, 2).Needs("gen_army").Desc("Subaylar modern savaş doktrini üzerine eğitilir.").Fx(E.Mod("army_attack", 0.05f), E.Mod("army_defense", 0.05f));
            T.Add("gen_armor", "Zırhlı Birlikler", FocusCat.Army, 0, 3).Needs("gen_doctrine").Desc("Motorlu ve zırhlı birlikler oluşturulur.").Fx(E.Divs(UnitType.Armor, 2));
            T.Add("gen_mobil", "Seferberlik Planları", FocusCat.Army, 2, 1).Needs("gen_root").Desc("Yedek asker havuzu genişletilir.").Fx(E.Mod("manpower_gain", 0.15f));
            T.Add("gen_fort", "Savunma Hatları", FocusCat.Army, 2, 2).Needs("gen_mobil").Desc("Sınır boyunca tahkimat inşa edilir.").Fx(E.Mod("army_defense", 0.10f));
            T.Add("gen_air", "Hava Kuvvetleri", FocusCat.Army, 2, 3).Needs("gen_fort").Desc("Modern bir hava filosu kurulur.").Fx(E.Divs(UnitType.Air, 2));
            T.Add("gen_diplo", "İttifak Arayışı", FocusCat.Diplomacy, -1, 4).Any("gen_arms", "gen_armor").Desc("Dış politikada güvenlik garantisi aranır.").Fx(E.PP(50), E.Stab(0.03f));
            T.Add("gen_total", "Toplam Seferberlik", FocusCat.Politics, 1, 4).Any("gen_armor", "gen_air").Desc("Tüm toplum savaş ekonomisine hazırlanır.").Fx(E.War(0.10f), E.Mod("mil_output", 0.10f), E.Mp(200));
            T.aiOrder.AddRange(new[] { "gen_root", "gen_industry", "gen_army", "gen_milfac", "gen_doctrine", "gen_mobil", "gen_arms", "gen_armor", "gen_fort", "gen_air", "gen_diplo", "gen_total" });
            return T;
        }
    }
}
