using System;

namespace IronDawn
{
    public static class FocusTreeTUR
    {
        static bool Alive(string t) { var c = Game.C(t); return c != null && c.alive; }

        public static FocusTree Build()
        {
            var T = new FocusTree { id = "TUR", title = "Türkiye Odak Ağacı" };
            var I = FocusCat.Industry; var A = FocusCat.Army; var P = FocusCat.Politics; var D = FocusCat.Diplomacy;

            T.Add("t_inonu", "Milli Şef Dönemi", P, 0, 0, 30).Desc("Atatürk'ün ardından İnönü, cumhuriyetin devamlılığını sağlar.").Fx(E.Stab(0.05f), E.PP(50));

            // --- Altı Ok ---
            T.Add("t_cumhur", "Cumhuriyetçilik", P, -7, 1, 20).Needs("t_inonu").Desc("Egemenlik kayıtsız şartsız milletindir.").Fx(E.Stab(0.03f), E.PP(25));
            T.Add("t_milliyet", "Milliyetçilik", P, -6, 1, 20).Needs("t_inonu").Desc("Birlik ve beraberlik ruhu.").Fx(E.War(0.05f), E.Mp(50));
            T.Add("t_halk", "Halkçılık", P, -5, 1, 20).Needs("t_inonu").Desc("Sınıf ayrımı gözetmeyen toplum düzeni.").Fx(E.Stab(0.03f), E.Mod("manpower_gain", 0.05f));
            T.Add("t_devlet", "Devletçilik", I, -4, 1, 20).Needs("t_inonu").Desc("Ekonomide devlet yatırımcılığı.").Fx(E.Mod("construction_speed", 0.10f), E.Civ(1));
            T.Add("t_laik", "Laiklik", P, -3, 1, 20).Needs("t_inonu").Desc("Din ve devlet işlerinin ayrılması.").Fx(E.Stab(0.03f), E.Mod("pp_gain", 0.10f));
            T.Add("t_inkilap", "İnkılapçılık", P, -2, 1, 20).Needs("t_inonu").Desc("Yenilikçi reformların sürdürülmesi.").Fx(E.Mod("construction_speed", 0.05f), E.PP(25));
            T.Add("t_altiok", "Altı Ok Tamamlandı", P, -4.5f, 2, 30).Needs("t_cumhur", "t_milliyet", "t_halk", "t_devlet", "t_laik", "t_inkilap").Desc("Kemalist ilkeler tüm kurumlara yerleşir.").Fx(E.Stab(0.10f), E.PP(100), E.Mod("pp_gain", 0.25f));

            // --- Sanayi ---
            T.Add("t_sanayi", "İkinci Beş Yıllık Sanayi Planı", I, 1, 1).Needs("t_inonu").Desc("Sümerbank öncülüğünde yeni fabrikalar.").Fx(E.Civ(3), E.Mod("construction_speed", 0.15f));
            T.Add("t_karabuk", "Karabük Demir-Çelik", I, 0, 2).Needs("t_sanayi").Desc("Türkiye'nin ilk entegre demir-çelik tesisi.").Fx(E.Mil(2), E.Mod("mil_output", 0.05f));
            T.Add("t_etibank", "Etibank ve Madencilik", I, 2, 2).Needs("t_sanayi").Desc("Krom ve bakır madenleri ihracat geliri sağlar.").Fx(E.Civ(2), E.Mod("pp_gain", 0.15f));
            T.Add("t_demiryolu", "Demiryolu Seferberliği", I, 1, 3).Any("t_karabuk", "t_etibank").Desc("Anadolu'yu saran demiryolu ağı.").Fx(E.Mod("army_speed", 0.08f), E.Mod("construction_speed", 0.10f));
            T.Add("t_mke", "Ankara Silah Fabrikaları", I, 0, 4).Needs("t_demiryolu", "t_karabuk").Desc("Makine ve Kimya Endüstrisi silah üretimini yerlileştirir.").Fx(E.Mil(3), E.Mod("mil_output", 0.10f));
            T.Add("t_kayseri", "Kayseri Uçak Fabrikası", I, 2, 4).Needs("t_demiryolu", "t_etibank").Desc("Yerli uçak üretimine ilk adım.").Fx(E.Divs(UnitType.Air, 2), E.Mil(1));
            T.Add("t_korunma", "Milli Korunma Kanunu", I, 1, 5).Any("t_mke", "t_kayseri").Desc("Savaş ekonomisi tedbirleri: üretim ve dağıtım devlet kontrolüne girer.").When(c => Game.date >= new DateTime(1940, 1, 1), "Ocak 1940'tan sonra açılır.").Fx(E.Mod("mil_output", 0.12f), E.Stab(-0.05f), E.Flag("war_economy"));
            T.Add("t_sefer", "Genel Seferberlik", A, 3, 5).Any("t_mke", "t_kayseri").Desc("Yedek askerlik hizmetleri genişletilir.").Fx(E.Mp(300), E.Mod("manpower_gain", 0.15f), E.Stab(-0.03f));

            // --- Ordu ---
            T.Add("t_ordu", "Ordu Modernizasyonu", A, 5, 1).Needs("t_inonu").Desc("Genelkurmay ordunun yapısını yeniler.").Fx(E.Divs(UnitType.Infantry, 2), E.Mod("army_defense", 0.05f));
            T.Add("t_dag", "Dağ Birlikleri Eğitimi", A, 4, 2).Needs("t_ordu").Desc("Anadolu coğrafyasına uygun hafif ve hareketli birlikler.").Fx(E.Mod("army_org", 0.05f), E.Mod("army_attack", 0.03f));
            T.Add("t_zirhli", "Zırhlı Birlik Kurulması", A, 6, 2).Needs("t_ordu").Desc("Tank ve zırhlı araçlardan oluşan ilk birlikler.").Fx(E.Divs(UnitType.Armor, 2));
            T.Add("t_trakya", "Trakya Tahkimatı", A, 7.5f, 2).Needs("t_ordu").Desc("Boğazlar ve Doğu Trakya'yı koruyan Çatalca-Edirne hattı.").Fx(E.Mod("army_defense", 0.10f));
            T.Add("t_hava", "Hava Kuvvetleri Genişlemesi", A, 8.5f, 2).Needs("t_ordu").Desc("Türk Hava Kurumu desteğiyle pilot ve uçak sayısı artırılır.").Fx(E.Divs(UnitType.Air, 2));
            T.Add("t_alman", "Alman Askeri Danışmanlığı", A, 4, 3).Any("t_dag", "t_zirhli").Excl("t_ingiliz").Desc("Alman eğitim ve doktrini ordunun hücum gücünü artırır.").Fx(E.Mod("army_attack", 0.08f), E.Flag("tr_german_ties"));
            T.Add("t_ingiliz", "İngiliz Teçhizat Anlaşması", A, 6, 3).Any("t_dag", "t_zirhli").Excl("t_alman").Desc("İngiliz kredisiyle modern silah ve teçhizat alımı.").Fx(E.Mod("army_defense", 0.08f), E.PP(60), E.Flag("tr_british_ties"));
            T.Add("t_kurmay", "Genelkurmay Reformu", A, 5, 4).Any("t_alman", "t_ingiliz").Desc("Komuta-kontrol sistemi modernleştirilir.").Fx(E.Mod("army_org", 0.10f), E.Mod("army_attack", 0.05f));

            // --- Dış politika ---
            T.Add("t_misak", "Misak-ı Milli Politikası", D, 11, 1).Needs("t_inonu").Desc("Milli sınırların korunması ve haklı taleplerin barışçıl takibi.").Fx(E.War(0.05f), E.PP(25));
            T.Add("t_hatay", "Hatay'ın Anavatana Katılması", D, 9.5f, 2).Needs("t_misak").When(c => Game.C("FRA") != null && Game.C("FRA").alive, "Fransa artık yok.").Desc("Hatay Devleti, referandumla Türkiye'ye katılır.").Fx(E.Transfer("FRA", "hatay", "Hatay Türkiye'ye katılır"), E.War(0.05f), E.PP(50));
            T.Add("t_bogaz", "Boğazlar Hâkimiyeti", D, 11, 2).Needs("t_misak").Desc("Montrö Sözleşmesi ile boğazlarda tam egemenlik.").Fx(E.Mod("army_defense", 0.05f), E.Stab(0.02f));
            T.Add("t_balkan", "Balkan Antantı", D, 12.5f, 2).Needs("t_misak").Desc("Yunanistan, Romanya ve Yugoslavya ile karşılıklı güvenlik.").Fx(E.Guarantee("GRE"), E.Guarantee("ROM"), E.Stab(0.03f));
            T.Add("t_sadabat", "Sadabat Paktı", D, 14, 2).Needs("t_misak").Desc("Irak ve İran ile güney-doğu sınırı güvenliği.").Fx(E.Guarantee("IRQ"), E.Guarantee("IRN"), E.PP(30));
            T.Add("t_ittifak", "İngiltere-Fransa İttifakı", D, 9.5f, 4).Any("t_hatay", "t_balkan").Excl("t_tarafsiz", "t_mihver").Desc("Ekim 1939 üçlü ittifak: Türkiye Müttefik cephesine yaklaşır.").Fx(E.JoinLeader("ENG"), E.PP(100), E.Flag("tr_allied"));
            T.Add("t_tarafsiz", "Aktif Tarafsızlık", D, 11.5f, 4).Any("t_bogaz", "t_balkan").Excl("t_ittifak", "t_mihver").Desc("Her iki bloğa da silah ve krom satarak savaşın dışında kalma politikası.").Fx(E.Stab(0.10f), E.Mod("pp_gain", 0.20f), E.Mod("mil_output", 0.05f), E.Flag("tr_neutral"));
            T.Add("t_mihver", "Türk-Alman Dostluğu", D, 13.5f, 4).Any("t_balkan", "t_sadabat").Excl("t_ittifak", "t_tarafsiz").Desc("Almanya ile yakınlaşma: ticaret ve askeri iş birliği.").Fx(E.JoinLeader("GER"), E.PP(50), E.Flag("tr_axis"));
            T.Add("t_oniki", "Oniki Ada Meselesi", D, 8.5f, 5).Needs("t_ittifak").When(c => Alive("ITA"), "İtalya artık yok.").Desc("İtalya'nın elindeki Oniki Ada ve Ege için harekât.").Fx(E.DeclareWar("ITA"), E.Divs(UnitType.Infantry, 2));
            T.Add("t_musul", "Musul-Kerkük Meselesi", D, 10.5f, 5).Any("t_tarafsiz", "t_mihver").When(c => Alive("IRQ"), "Irak artık yok.").Desc("Musul ve Kerkük için güneye hareket.").Fx(E.DeclareWar("IRQ"), E.War(0.05f));
            T.Add("t_trakyag", "Batı Trakya ve Ege", D, 12.5f, 5).Needs("t_mihver").When(c => Alive("GRE"), "Yunanistan artık yok.").Desc("Yunanistan'a karşı toprak talepleri.").Fx(E.DeclareWar("GRE"));
            T.Add("t_kafkas", "Kafkasya'ya Uzanan El", D, 14.5f, 5).Needs("t_mihver").When(c => Alive("SOV"), "Sovyetler artık yok.").Desc("Doğu'da Türk-Kafkas bölgesine harekât.").Fx(E.DeclareWar("SOV"), E.Divs(UnitType.Infantry, 3));
            T.Add("t_baris", "Savaş Sonrası Düzen", D, 11.5f, 6).Any("t_ittifak", "t_tarafsiz", "t_mihver").Desc("Yeni dünya düzenine hazırlık.").Fx(E.Stab(0.05f), E.PP(75));

            T.aiOrder.AddRange(new[] { "t_inonu", "t_sanayi", "t_ordu", "t_misak", "t_karabuk", "t_hatay", "t_dag", "t_balkan", "t_demiryolu", "t_ingiliz", "t_tarafsiz", "t_cumhur", "t_milliyet", "t_halk", "t_devlet",
                "t_laik", "t_inkilap", "t_altiok", "t_etibank", "t_mke", "t_zirhli", "t_bogaz", "t_kurmay", "t_trakya", "t_hava", "t_kayseri", "t_korunma", "t_sefer", "t_baris" });
            return T;
        }
    }
}
