using System;

namespace IronDawn
{
    // Polonya Odak Ağacı
    public static class FocusTreePOL
    {
        static bool Alive(string t) { var c = Game.C(t); return c != null && c.alive; }

        public static FocusTree Build()
        {
            var T = new FocusTree { id = "POL", title = "Polonya Odak Ağacı" };
            var I = FocusCat.Industry; var A = FocusCat.Army; var P = FocusCat.Politics; var D = FocusCat.Diplomacy;

            T.Add("p_nation", "Sanacja Mirası", P, 0f, 0f, 30).Desc("Piłsudski'nin cumhuriyeti sınavda.").Fx(E.Stab(0.05f), E.War(0.05f));
            T.Add("p_cop", "Merkez Sanayi Bölgesi", I, -4f, 1f, 35).Needs("p_nation").Desc("Ülkenin kalbine fabrikalar.").Fx(E.Civ(3), E.Mil(2));
            T.Add("p_gdynia", "Gdynia Limanı", I, -4f, 2f, 35).Needs("p_cop").Desc("Baltık'a açılan kapı.").Fx(E.Civ(2), E.Divs(UnitType.Navy, 2));
            T.Add("p_arms", "Radom Silah Fabrikaları", I, -3f, 2f, 35).Needs("p_cop").Desc("Yerli tüfek ve top üretimi.").Fx(E.Mil(3), E.Mod("mil_output", 0.10f));
            T.Add("p_caval", "Süvari Geleneği", A, -1.5f, 1f, 30).Needs("p_nation").Desc("Hızlı ve cesur birlikler.").Fx(E.Mod("army_speed", 0.10f), E.Divs(UnitType.Infantry, 3));
            T.Add("p_fort", "Wizna Tahkimatı", A, -2f, 2f, 30).Needs("p_caval").Desc("Polonya'nın Termopil'i.").Fx(E.Mod("army_defense", 0.15f));
            T.Add("p_tank", "7TP Zırhlıları", A, -0.5f, 2f, 35).Needs("p_caval").Desc("Yerli hafif tank.").Fx(E.Divs(UnitType.Armor, 3));
            T.Add("p_mob", "Genel Seferberlik", A, -1.5f, 3f, 30).Any("p_fort", "p_tank").Desc("Eli silah tutan herkes.").Fx(E.Mp(400), E.Divs(UnitType.Infantry, 6), E.War(0.15f));
            T.Add("p_home", "Armia Krajowa", A, -1.5f, 4f, 35).Needs("p_mob").Desc("Teslim olmayan ülke.").Fx(E.Mod("army_org", 0.15f), E.Mod("army_attack", 0.08f), E.Divs(UnitType.Infantry, 4));
            T.Add("p_west", "Batı Güvencesi", D, 2f, 1f, 30).Needs("p_nation").Excl("p_sea", "p_axis").When(c => Alive("ENG"), "Hedef artık yok.").Desc("Londra ve Paris sözü.").Fx(E.JoinLeader("ENG"), E.PP(40));
            T.Add("p_rom", "Romanya Köprübaşı", D, 2f, 2f, 30).Needs("p_west").When(c => Alive("ROM"), "Hedef artık yok.").Desc("Güneydoğu kapısı açık tutulur.").Fx(E.Guarantee("ROM"), E.Mod("army_defense", 0.08f));
            T.Add("p_sea", "Intermarium", D, 3.5f, 1f, 45).Needs("p_nation").Excl("p_west", "p_axis").Desc("Denizler arası federasyon.").Fx(E.Ally("LIT"), E.Ally("LAT"), E.Ally("EST"), E.Ally("HUN"), E.Ally("ROM"));
            T.Add("p_lead", "Varşova Liderliği", D, 3.5f, 2f, 40).Needs("p_sea").Desc("Orta Avrupa'nın yeni gücü.").Fx(E.Civ(3), E.Mil(3), E.Divs(UnitType.Armor, 2));
            T.Add("p_axis", "Berlin ile Uzlaşı", D, 5f, 1f, 45).Needs("p_nation").Excl("p_west", "p_sea").When(c => Alive("GER"), "Hedef artık yok.").Desc("Danzig karşılığında ittifak.").Fx(E.JoinLeader("GER"), E.Stab(-0.05f), E.Mil(3));
            T.Add("p_kresy", "Doğu Seferi", D, 5f, 2f, 40).Any("p_axis", "p_lead").When(c => Alive("SOV"), "Hedef artık yok.").Desc("1920'nin hesabı.").Fx(E.DeclareWar("SOV"), E.Divs(UnitType.Infantry, 4), E.Divs(UnitType.Armor, 2));
            T.aiOrder.AddRange(new[] { "p_nation", "p_west", "p_caval", "p_cop", "p_fort", "p_rom", "p_tank", "p_arms", "p_mob", "p_gdynia", "p_home" });
            return T;
        }
    }
}
