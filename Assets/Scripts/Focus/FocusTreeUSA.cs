using System;

namespace IronDawn
{
    // Amerikan Odak Ağacı
    public static class FocusTreeUSA
    {
        static bool Alive(string t) { var c = Game.C(t); return c != null && c.alive; }

        public static FocusTree Build()
        {
            var T = new FocusTree { id = "USA", title = "Amerikan Odak Ağacı" };
            var I = FocusCat.Industry; var A = FocusCat.Army; var P = FocusCat.Politics; var D = FocusCat.Diplomacy;

            T.Add("u_deal", "New Deal", P, -3.5f, 0f, 35).Desc("Buhranın yaraları sarılır.").Fx(E.Stab(0.05f), E.Civ(3));
            T.Add("u_wpa", "Kamu Yatırımları", I, -4.5f, 1f, 35).Needs("u_deal").Desc("Barajlar, yollar, fabrikalar.").Fx(E.Civ(4), E.Mod("construction_speed", 0.15f));
            T.Add("u_cash", "Peşin Öde Taşı", I, -3f, 1f, 35).From(1939, 11, 1).Needs("u_deal").Desc("Savaşan demokrasilere satış başlar.").Fx(E.PP(60), E.Mil(3));
            T.Add("u_arsenal", "Demokrasinin Cephaneliği", I, -4f, 2f, 35).Any("u_wpa", "u_cash").Desc("Sanayi devi uyanıyor.").Fx(E.Mil(8), E.Mod("mil_output", 0.10f));
            T.Add("u_wpb", "Savaş Üretim Kurulu", I, -4f, 3f, 35).Needs("u_arsenal").Desc("Otomobil fabrikaları tank üretir.").Fx(E.Mil(8), E.Mod("mil_output", 0.15f));
            T.Add("u_manh", "Manhattan Projesi", I, -4f, 4f, 70).From(1942, 8, 1).Needs("u_wpb").Desc("Tarihin en gizli bilimsel çabası.").Fx(E.Mod("army_attack", 0.15f), E.War(0.10f));
            T.Add("u_draft", "Zorunlu Askerlik", A, -1.5f, 1f, 35).From(1940, 9, 1).Desc("Barış zamanında ilk celp.").Fx(E.Mp(500), E.Mod("manpower_gain", 0.15f), E.Divs(UnitType.Infantry, 6));
            T.Add("u_navy", "İki Okyanus Donanması", A, -2f, 2f, 35).Needs("u_draft").Desc("Atlantik ve Pasifik'te üstünlük.").Fx(E.Divs(UnitType.Navy, 6));
            T.Add("u_air", "Ordu Hava Kuvvetleri", A, -0.5f, 2f, 35).Needs("u_draft").Desc("Uçan Kaleler.").Fx(E.Divs(UnitType.Air, 5));
            T.Add("u_armor", "Zırhlı Kuvvetler", A, -2f, 3f, 35).Any("u_navy", "u_air").Desc("Sherman tümenleri.").Fx(E.Divs(UnitType.Armor, 5));
            T.Add("u_island", "Ada Atlama", A, -0.5f, 3f, 35).Needs("u_navy").Desc("Deniz piyadesi Pasifik'te ilerler.").Fx(E.Divs(UnitType.Infantry, 5), E.Mod("army_attack", 0.06f));
            T.Add("u_over", "Overlord Planı", A, -1.5f, 4f, 35).From(1943, 6, 1).Needs("u_armor").Desc("Avrupa'ya çıkarma hazırlığı.").Fx(E.Mod("army_attack", 0.10f), E.Mod("army_org", 0.10f), E.Divs(UnitType.Infantry, 4));
            T.Add("u_neut", "Tarafsızlık Tartışması", D, 2f, 0f, 30).Desc("Kongre ikiye bölünmüş.").Fx(E.PP(50));
            T.Add("u_lend", "Ödünç Verme Yasası", D, 1f, 1f, 35).From(1941, 3, 1).Needs("u_neut").Excl("u_iso").When(c => Alive("ENG"), "Hedef artık yok.").Desc("Müttefiklere sınırsız yardım.").Fx(E.War(0.15f), E.Guarantee("ENG"), E.PP(40));
            T.Add("u_allies", "Müttefiklere Katıl", D, 1f, 2f, 35).From(1941, 12, 8).Needs("u_lend").When(c => Alive("ENG"), "Hedef artık yok.").Desc("Atlantik Beyannamesi.").Fx(E.War(0.20f), E.JoinLeader("ENG"));
            T.Add("u_japan", "Japonya'ya Ambargo", D, 1f, 3f, 30).From(1941, 12, 8).Needs("u_allies").When(c => Alive("JAP"), "Hedef artık yok.").Desc("Petrol musluğu kapatılır.").Fx(E.War(0.15f), E.Flag("total_war"));
            T.Add("u_berlin", "Önce Avrupa", D, 1f, 4f, 35).From(1941, 12, 11).Needs("u_japan").When(c => Alive("GER"), "Hedef artık yok.").Desc("Asıl düşman Berlin'de.").Fx(E.Flag("total_war"), E.War(0.10f), E.DeclareWar("GER"));
            T.Add("u_iso", "Önce Amerika", P, 3.5f, 1f, 35).Needs("u_neut").Excl("u_lend").Desc("Avrupa'nın kavgası bizim değil.").Fx(E.Stab(0.10f), E.Mod("pp_gain", 0.20f), E.Civ(3));
            T.Add("u_monroe", "Monroe Doktrini", P, 3.5f, 2f, 35).Needs("u_iso").Desc("Batı yarımküre bizimdir.").Fx(E.Ally("MEX"), E.Ally("BRA"), E.Ally("CUB"), E.Ally("CEN"));
            T.Add("u_canada", "Kuzey Sorunu", P, 3f, 3f, 45).Needs("u_monroe").When(c => Alive("CAN"), "Hedef artık yok.").Desc("Kanada üzerinde hak iddiası.").Fx(E.Flag("total_war"), E.War(0.20f), E.DeclareWar("CAN"), E.Divs(UnitType.Armor, 3));
            T.Add("u_south", "Güney Seferi", P, 4.5f, 3f, 45).Needs("u_monroe").When(c => Alive("ARG"), "Hedef artık yok.").Desc("Güney Amerika'da nüfuz savaşı.").Fx(E.Flag("total_war"), E.War(0.15f), E.DeclareWar("ARG"), E.Divs(UnitType.Infantry, 4));
            T.aiOrder.AddRange(new[] { "u_deal", "u_neut", "u_wpa", "u_cash", "u_draft", "u_navy", "u_arsenal", "u_lend", "u_air", "u_armor", "u_wpb", "u_island", "u_over", "u_allies", "u_manh", "u_japan" });
            return T;
        }
    }
}
