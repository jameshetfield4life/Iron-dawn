using System;

namespace IronDawn
{
    // Sovyet Odak Ağacı
    public static class FocusTreeSOV
    {
        static bool Alive(string t) { var c = Game.C(t); return c != null && c.alive; }

        public static FocusTree Build()
        {
            var T = new FocusTree { id = "SOV", title = "Sovyet Odak Ağacı" };
            var I = FocusCat.Industry; var A = FocusCat.Army; var P = FocusCat.Politics; var D = FocusCat.Diplomacy;

            T.Add("s_plan", "Üçüncü Beş Yıllık Plan", I, -4f, 0f, 30).Desc("Ağır sanayi ve savunma üretimine dev yatırım.").Fx(E.Civ(3), E.PP(30));
            T.Add("s_ural", "Ural Sanayi Kuşağı", I, -5f, 1f, 35).Needs("s_plan").Desc("Fabrikalar cephe menzilinin ötesine kurulur.").Fx(E.Mil(3), E.Mod("construction_speed", 0.10f));
            T.Add("s_tank", "T-34 Üretimi", I, -5f, 2f, 35).Needs("s_ural").Desc("Eğimli zırhlı efsanevi orta tank.").Fx(E.Divs(UnitType.Armor, 4), E.Mod("mil_output", 0.08f));
            T.Add("s_evac", "Sanayiyi Doğuya Taşı", I, -5f, 3f, 35).Needs("s_tank").Desc("Sökülen fabrikalar Urallar'ın ardında yeniden kurulur.").Fx(E.Mil(4), E.Mod("mil_output", 0.08f));
            T.Add("s_kol", "Kolhoz Seferberliği", I, -3.5f, 1f, 35).Needs("s_plan").Desc("Tarım ve insan gücü örgütlenir.").Fx(E.Mp(400), E.Mod("manpower_gain", 0.15f));
            T.Add("s_red", "Kızıl Ordu Reformu", A, -1.5f, 0f, 35).Desc("Tasfiyelerin açtığı yaralar sarılır.").Fx(E.Mod("army_org", 0.08f), E.Divs(UnitType.Infantry, 3));
            T.Add("s_deep", "Derin Harekât Doktrini", A, -2f, 1f, 35).Needs("s_red").Desc("Tuhaçevski'nin fikirleri yeniden gündemde.").Fx(E.Mod("army_attack", 0.08f));
            T.Add("s_line", "Stalin Hattı", A, -0.5f, 1f, 30).Needs("s_red").Desc("Batı sınırı tahkim edilir.").Fx(E.Mod("army_defense", 0.10f));
            T.Add("s_air", "Kızıl Hava Kuvvetleri", A, -2f, 2f, 35).Needs("s_deep").Desc("Şturmovik ve avcı alayları.").Fx(E.Divs(UnitType.Air, 4));
            T.Add("s_227", "Tek Adım Geri Yok", A, -0.5f, 2f, 30).From(1941, 8, 1).Needs("s_line").Desc("227 numaralı emir.").Fx(E.Mod("army_defense", 0.12f), E.War(0.15f), E.Stab(-0.03f));
            T.Add("s_guard", "Muhafız Tümenleri", A, -1.5f, 3f, 35).From(1941, 9, 1).Any("s_air", "s_227").Desc("Cephede kendini kanıtlayan birlikler.").Fx(E.Divs(UnitType.Infantry, 8), E.Divs(UnitType.Armor, 2));
            T.Add("s_bagr", "Bagration Harekâtı", A, -1.5f, 4f, 35).From(1944, 6, 1).Needs("s_guard").Desc("Büyük karşı taarruz.").Fx(E.Mod("army_attack", 0.10f), E.Mod("army_speed", 0.10f));
            T.Add("s_coll", "Kolektif Güvenlik", D, 1.5f, 0f, 30).Desc("Avrupa'nın dengesine dair karar zamanı.").Fx(E.PP(50));
            T.Add("s_pact", "Alman Paktı", D, 1f, 1f, 30).From(1939, 8, 20).Needs("s_coll").Excl("s_anti").When(c => Alive("GER"), "Hedef artık yok.").Desc("Saldırmazlık paktı zaman kazandırır.").Fx(E.Flag("ger_sov_pact"), E.PP(60), E.Stab(0.03f));
            T.Add("s_east", "Doğu Polonya", D, 1f, 2f, 30).From(1939, 9, 17).Needs("s_pact").When(c => Alive("POL"), "Hedef artık yok.").Desc("Kızıl Ordu batıya yürür.").Fx(E.DeclareWar("POL"));
            T.Add("s_winter", "Kış Savaşı", D, 1f, 3f, 30).From(1939, 11, 30).Needs("s_east").When(c => Alive("FIN"), "Hedef artık yok.").Desc("Leningrad'ın güvenliği için Finlandiya.").Fx(E.DeclareWar("FIN"));
            T.Add("s_balt", "Baltık İlhakı", D, 2.5f, 3f, 30).From(1940, 6, 15).Needs("s_pact").Desc("Estonya, Letonya ve Litvanya Sovyetlere katılır.").Fx(E.Annex("EST"), E.Annex("LAT"), E.Annex("LIT"));
            T.Add("s_anti", "Antifaşist Cephe", P, 3.5f, 1f, 35).Needs("s_coll").Excl("s_pact").When(c => Alive("ENG"), "Hedef artık yok.").Desc("Batı demokrasileriyle ittifak arayışı.").Fx(E.JoinLeader("ENG"), E.War(0.10f));
            T.Add("s_first", "Önce Davranmak", P, 3.5f, 2f, 40).Needs("s_anti").When(c => Alive("GER"), "Hedef artık yok.").Desc("Almanya'ya karşı önleyici savaş.").Fx(E.DeclareWar("GER"), E.Divs(UnitType.Armor, 3));
            T.Add("s_patr", "Büyük Vatanseverlik Savaşı", P, 2f, 4f, 30).From(1941, 6, 23).Any("s_winter", "s_balt", "s_first").Desc("Bütün millet ayağa kalkar.").Fx(E.War(0.25f), E.Mp(800), E.Stab(0.05f), E.Divs(UnitType.Infantry, 6));
            T.Add("s_revo", "Dünya Devrimi", P, 4f, 4f, 40).From(1945, 1, 1).Any("s_first", "s_balt").Desc("Komünizm sınırların ötesine taşınır.").Fx(E.Ally("MON"), E.War(0.10f), E.Mod("army_attack", 0.05f));
            T.aiOrder.AddRange(new[] { "s_plan", "s_red", "s_coll", "s_pact", "s_ural", "s_deep", "s_east", "s_tank", "s_line", "s_balt", "s_winter", "s_kol", "s_227", "s_evac", "s_air", "s_patr", "s_guard", "s_bagr", "s_revo" });
            return T;
        }
    }
}
