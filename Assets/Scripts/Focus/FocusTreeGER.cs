using System;

namespace IronDawn
{
    public static class FocusTreeGER
    {
        static bool Alive(string t) { var c = Game.C(t); return c != null && c.alive; }

        public static FocusTree Build()
        {
            var T = new FocusTree { id = "GER", title = "Almanya Odak Ağacı" };
            var I = FocusCat.Industry; var A = FocusCat.Army; var P = FocusCat.Politics; var D = FocusCat.Diplomacy;

            T.Add("g_rearm", "Yeniden Silahlanma", I, 0, 0, 30).Desc("Versay'ın kısıtlamaları geride kaldı. Alman sanayisi açıkça silahlanmaya yönlendirilir.").Fx(E.Mil(2), E.Mod("mil_output", 0.05f));

            // --- Sanayi ---
            T.Add("g_fouryear", "Dört Yıllık Plan", I, -5, 1).Needs("g_rearm").Desc("Ekonomi savaşa hazırlanacak şekilde yeniden düzenlenir.").Fx(E.Mod("construction_speed", 0.20f), E.PP(50));
            T.Add("g_synfuel", "Sentetik Yakıt Programı", I, -6, 2).Needs("g_fouryear").Desc("Kömürden benzin üretimi, petrol bağımlılığını azaltır.").Fx(E.Civ(2), E.Mod("mil_output", 0.05f));
            T.Add("g_autobahn", "Otobahn Ağı", I, -4, 2).Needs("g_fouryear").Desc("Askeri nakliyeyi hızlandıran otoyol ağı.").Fx(E.Mod("army_speed", 0.08f), E.Mod("construction_speed", 0.10f));
            T.Add("g_ruhr", "Ruhr'un Çelik Üretimi", I, -5, 3).Any("g_synfuel", "g_autobahn").Desc("Ruhr havzası tam kapasiteyle çalışır.").Fx(E.Mil(3));
            T.Add("g_mg", "Seri Üretim Silahları", I, -6.5f, 4).Needs("g_ruhr").Desc("Standartlaştırılmış, ucuz ve seri üretilen hafif silahlar.").Fx(E.Mod("mil_output", 0.10f));
            T.Add("g_totalwar", "Toplam Savaş Ekonomisi", I, -4.5f, 4).Needs("g_ruhr").When(c => c.AtWarAny, "Savaşta olmalısınız.").Desc("Tüm sivil üretim savaş hizmetine alınır.").Fx(E.Mil(4), E.Mod("mil_output", 0.15f), E.Flag("total_war"), E.Stab(-0.08f));
            T.Add("g_speer", "Silahlanma Bakanlığı Reformu", I, -5.5f, 5).Any("g_totalwar", "g_mg").Needs("g_ruhr").Desc("Üretim sürecinin merkezileştirilmesi verimi artırır.").Fx(E.Mod("mil_output", 0.20f));
            T.Add("g_wunder", "Yeni Nesil Silahlar", I, -5.5f, 6).Needs("g_speer").When(c => c.AtWarAny, "Savaşta olmalısınız.").Desc("Ağır tanklar ve jet uçakları için araştırma seferberliği.").Fx(E.Mod("army_attack", 0.10f), E.Divs(UnitType.Armor, 3), E.Divs(UnitType.Air, 2));

            // --- Ordu ---
            T.Add("g_wehr", "Wehrmacht'ın Genişlemesi", A, -2, 1).Needs("g_rearm").Desc("Genel askerlik hizmeti yeniden başlar, tümen sayısı katlanır.").Fx(E.Divs(UnitType.Infantry, 4), E.Mp(150));
            T.Add("g_panzer", "Panzerwaffe", A, -2, 2).Needs("g_wehr").Desc("Bağımsız zırhlı tümenler kurulur.").Fx(E.Divs(UnitType.Armor, 2), E.Mod("army_attack", 0.05f));
            T.Add("g_blitz", "Yıldırım Savaşı Doktrini", A, -2, 3).Needs("g_panzer").Desc("Hareketli savaş, hava desteği ve telsizle koordinasyon.").Fx(E.Mod("army_speed", 0.12f), E.Mod("army_org", 0.10f), E.Mod("army_attack", 0.05f));
            T.Add("g_combined", "Birleşik Silahlar Eğitimi", A, -3, 4).Needs("g_blitz").Desc("Piyade, tank ve topçu tek komuta altında çalışır.").Fx(E.Mod("army_attack", 0.08f), E.Divs(UnitType.Armor, 1));
            T.Add("g_motor", "Motorlu Piyade", A, -1, 4).Needs("g_blitz").Desc("Kamyonlarla taşınan piyade tümenleri.").Fx(E.Mod("army_speed", 0.08f), E.Divs(UnitType.Infantry, 3));
            T.Add("g_reserve", "Yedek Ordu", A, -3, 2).Needs("g_wehr").Desc("Yedek subay ve asker kadroları.").Fx(E.Mp(200), E.Mod("manpower_gain", 0.10f));
            T.Add("g_atlantic", "Atlantik Duvarı", A, -2.5f, 6).Needs("g_combined").When(c => c.AtWarAny, "Savaşta olmalısınız.").Desc("Kıyı şeridine devasa tahkimatlar.").Fx(E.Mod("army_defense", 0.15f));
            T.Add("g_volks", "Volkssturm", A, -0.5f, 6).Needs("g_motor").When(c => c.AtWarAny, "Savaşta olmalısınız.").Desc("Son çare olarak genç ve yaşlı tüm erkekler silah altına alınır.").Fx(E.Mp(400), E.Stab(-0.05f), E.Divs(UnitType.Infantry, 4));

            // --- Luftwaffe ---
            T.Add("g_luft", "Luftwaffe'nin Yükselişi", A, 0, 1).Needs("g_rearm").Desc("Gizlice kurulan hava gücü açıkça ilan edilir.").Fx(E.Divs(UnitType.Air, 2));
            T.Add("g_stuka", "Dalış Bombardıman Uçakları", A, 0, 2).Needs("g_luft").Desc("Hassas yakın hava desteği.").Fx(E.Divs(UnitType.Air, 1), E.Mod("army_attack", 0.04f));
            T.Add("g_airsup", "Taktik Hava Desteği", A, 0.5f, 3).Needs("g_stuka").Desc("Kara birlikleriyle ortak harekât planları.").Fx(E.Mod("army_attack", 0.06f), E.Divs(UnitType.Air, 2));

            // --- Politika / Dış politika ---
            T.Add("g_pride", "Alman Gururu", P, 3, 1).Needs("g_rearm").Desc("Ulusal duygular yeniden canlandırılır.").Fx(E.Stab(0.05f), E.War(0.10f));
            T.Add("g_steel", "Çelik Pakt", D, 2, 2).Needs("g_pride").Desc("İtalya ile tam askeri ittifak.").Fx(E.PP(40), E.Flag("steel_pact"));
            T.Add("g_tripartite", "Üçlü Pakt", D, 2, 3).Needs("g_steel").Desc("Uzak Doğu ile diplomatik ve askeri iş birliği.").Fx(E.PP(60), E.War(0.05f));
            T.Add("g_antikom", "Anti-Komintern Genişlemesi", D, 4, 1).Needs("g_pride").Desc("Macaristan ve İspanya Mihver çizgisine çekilir.").Fx(E.Ally("HUN"), E.Ally("SPA"));
            T.Add("g_czech", "Bohemya ve Moravya", D, 3, 2).Needs("g_pride").When(c => Alive("CZE"), "Çekoslovakya artık yok.").Desc("Kalıntı Çekoslovakya Alman nüfuz alanına alınır.").Fx(E.Annex("CZE"), E.War(0.05f), E.Mil(1));
            T.Add("g_slovak", "Slovakya Himayesi", D, 4, 3).Needs("g_czech").When(c => Alive("SLO"), "Slovakya artık yok.").Desc("Slovakya, Almanya'nın müttefiki bir uydu devlet olur.").Fx(E.Ally("SLO"));
            T.Add("g_danzig", "Danzig ve Koridor", D, 5.5f, 2).Needs("g_pride").Desc("Danzig'in Almanya'ya katılması ve Doğu Prusya bağlantısı talep edilir.").Fx(E.War(0.05f), E.Flag("danzig_demand"), E.Fire("ger_danzig"));
            T.Add("g_pact", "Molotov-Ribbentrop Paktı", D, 7.5f, 2).Needs("g_pride").Excl("g_east").Desc("Sovyetlerle saldırmazlık anlaşması: doğu sınırı geçici olarak güvence altına alınır.").Fx(E.PP(50), E.Flag("ger_sov_pact"), E.Stab(0.03f));
            T.Add("g_poland", "Beyaz Vaka: Polonya Seferi", A, 5.5f, 3).Needs("g_danzig", "g_wehr").When(c => Alive("POL"), "Polonya artık yok.").Desc("Polonya'ya karşı genel saldırı. Garantör devletler harekete geçecek.").Fx(E.DeclareWar("POL"), E.Divs(UnitType.Armor, 1));
            T.Add("g_west", "Batı Önceliği", P, 4, 4).Needs("g_poland").Excl("g_east").Desc("Önce Batı: Fransa ve Alçak Ülkeler.").Fx(E.PP(60));
            T.Add("g_east", "Doğu Önceliği", P, 7, 4).Needs("g_poland").Excl("g_west", "g_pact").Desc("Önce Doğu: Yaşam alanı için Sovyetler'e hamle.").Fx(E.PP(60), E.War(0.10f));
            T.Add("g_norway", "Weserübung: Kuzey", A, 2, 5).Needs("g_west").Desc("Danimarka ve Norveç'in işgali demir cevheri hatlarını korur.").Fx(E.DeclareWar("DEN"), E.DeclareWar("NOR"));
            T.Add("g_gelb", "Fall Gelb: Batı Seferi", A, 4, 5).Needs("g_west", "g_blitz").Desc("Ardenler üzerinden Alçak Ülkeler ve Fransa'ya orak vuruşu.").Fx(E.DeclareWar("NED"), E.DeclareWar("BEL"), E.DeclareWar("FRA"));
            T.Add("g_france", "Fransa'nın Çöküşü", A, 4, 6).Needs("g_gelb").Desc("Compiègne'de teslim.").Fx(E.PP(100), E.War(0.05f), E.Mil(2));
            T.Add("g_sealion", "Deniz Aslanı Harekâtı", A, 2, 7).Needs("g_france").Desc("Manş'ı geçerek İngiltere'ye çıkarma hazırlığı.").Fx(E.DeclareWar("ENG"), E.Divs(UnitType.Infantry, 3), E.Divs(UnitType.Air, 3));
            T.Add("g_balkan", "Balkan Bloku", D, 6, 5).Needs("g_poland").Desc("Romanya, Macaristan ve Bulgaristan Mihver'e bağlanır.").Fx(E.Ally("HUN"), E.Ally("ROM"), E.Ally("BUL"));
            T.Add("g_marita", "Marita Harekâtı", A, 6, 6).Needs("g_balkan").Desc("Yugoslavya ve Yunanistan'a saldırı.").Fx(E.DeclareWar("YUG"), E.DeclareWar("GRE"));
            T.Add("g_barbarossa", "Barbarossa Harekâtı", A, 5, 7).Any("g_france", "g_east").Needs("g_blitz").When(c => Alive("SOV"), "Sovyetler Birliği artık yok.").Desc("Tarihin en büyük kara harekâtı: Sovyetler Birliği'ne saldırı.").Fx(E.DeclareWar("SOV"), E.Ally("FIN"), E.Ally("ROM"), E.Divs(UnitType.Infantry, 5), E.Divs(UnitType.Armor, 2));

            T.aiOrder.AddRange(new[] { "g_rearm", "g_wehr", "g_fouryear", "g_luft", "g_panzer", "g_pride", "g_steel", "g_blitz", "g_czech", "g_ruhr", "g_autobahn", "g_danzig", "g_pact", "g_poland", "g_west",
                "g_gelb", "g_stuka", "g_balkan", "g_norway", "g_france", "g_combined", "g_barbarossa", "g_motor", "g_totalwar", "g_speer", "g_airsup", "g_atlantic", "g_wunder", "g_volks", "g_tripartite", "g_antikom", "g_synfuel", "g_mg", "g_reserve", "g_slovak", "g_marita", "g_sealion" });
            return T;
        }
    }
}
