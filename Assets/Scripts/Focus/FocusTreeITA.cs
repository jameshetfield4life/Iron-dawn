using System;

namespace IronDawn
{
    // İtalyan Odak Ağacı
    public static class FocusTreeITA
    {
        static bool Alive(string t) { var c = Game.C(t); return c != null && c.alive; }

        public static FocusTree Build()
        {
            var T = new FocusTree { id = "ITA", title = "İtalyan Odak Ağacı" };
            var I = FocusCat.Industry; var A = FocusCat.Army; var P = FocusCat.Politics; var D = FocusCat.Diplomacy;

            T.Add("i_impero", "İmparatorluk Rüyası", P, 0f, 0f, 30).Desc("Yeni bir Roma doğuyor.").Fx(E.War(0.08f), E.PP(40));
            T.Add("i_iri", "Sanayi Yeniden İnşa Kurumu", I, -4f, 1f, 35).Needs("i_impero").Desc("Devlet eliyle sanayileşme.").Fx(E.Civ(3), E.Mod("construction_speed", 0.10f));
            T.Add("i_autar", "Otarşi", I, -4f, 2f, 35).Needs("i_iri").Desc("Dışa bağımlılığı azalt.").Fx(E.Mil(3), E.Mod("mil_output", 0.10f));
            T.Add("i_libia", "Libya Petrolü", I, -4f, 3f, 45).Needs("i_autar").Desc("Çölün altındaki zenginlik.").Fx(E.Mil(3), E.Civ(2));
            T.Add("i_regio", "Regia Marina", A, -2f, 1f, 35).Needs("i_impero").Desc("Mare Nostrum için donanma.").Fx(E.Divs(UnitType.Navy, 4));
            T.Add("i_alpin", "Alpini Tümenleri", A, -0.5f, 1f, 30).Needs("i_impero").Desc("Dağ savaşının ustaları.").Fx(E.Divs(UnitType.Infantry, 4), E.Mod("army_defense", 0.05f));
            T.Add("i_folg", "Folgore Paraşütçüleri", A, -0.5f, 2f, 35).Needs("i_alpin").Desc("Seçkin birlikler.").Fx(E.Mod("army_attack", 0.06f), E.Mod("army_org", 0.08f));
            T.Add("i_ariete", "Ariete Zırhlı Tümeni", A, -2f, 2f, 35).Any("i_regio", "i_alpin").Desc("Koç başı.").Fx(E.Divs(UnitType.Armor, 3));
            T.Add("i_aero", "Regia Aeronautica", A, -1.5f, 3f, 35).Needs("i_ariete").Desc("Akdeniz göklerinde üstünlük.").Fx(E.Divs(UnitType.Air, 3));
            T.Add("i_alban", "Arnavutluk", D, 1.5f, 1f, 30).From(1939, 4, 1).Needs("i_impero").When(c => Alive("ALB"), "Hedef artık yok.").Desc("Adriyatik'in karşı kıyısı.").Fx(E.Annex("ALB"), E.War(0.05f));
            T.Add("i_steel", "Çelik Pakt", D, 1.5f, 2f, 30).From(1939, 5, 22).Needs("i_alban").Excl("i_west").When(c => Alive("GER"), "Hedef artık yok.").Desc("Berlin ile kader birliği.").Fx(E.JoinLeader("GER"), E.PP(50));
            T.Add("i_war", "Savaşa Giriş", D, 1f, 3f, 35).From(1940, 6, 10).Needs("i_steel").When(c => Alive("FRA"), "Hedef artık yok.").Desc("Venedik Sarayı balkonundan ilan.").Fx(E.DeclareWar("FRA"), E.Divs(UnitType.Infantry, 4));
            T.Add("i_greece", "Yunanistan Seferi", D, 1f, 4f, 35).From(1940, 10, 28).Needs("i_war").When(c => Alive("GRE"), "Hedef artık yok.").Desc("Sıra Atina'da.").Fx(E.DeclareWar("GRE"), E.Divs(UnitType.Infantry, 3));
            T.Add("i_egypt", "Mısır Hücumu", D, 2.5f, 4f, 35).From(1940, 9, 13).Needs("i_war").When(c => Alive("EGY"), "Hedef artık yok.").Desc("Süveyş'e giden yol.").Fx(E.DeclareWar("EGY"), E.Divs(UnitType.Armor, 2));
            T.Add("i_balk", "Balkan Hâkimiyeti", D, 3.5f, 3f, 35).From(1941, 4, 6).Needs("i_alban").When(c => Alive("YUG"), "Hedef artık yok.").Desc("Dalmaçya geri alınmalı.").Fx(E.DeclareWar("YUG"), E.Divs(UnitType.Infantry, 3));
            T.Add("i_west", "Stresa Cephesine Dönüş", P, 5f, 2f, 40).Needs("i_alban").Excl("i_steel").When(c => Alive("ENG"), "Hedef artık yok.").Desc("Londra ve Paris ile uzlaşı.").Fx(E.JoinLeader("ENG"), E.Stab(0.08f), E.Civ(3));
            T.Add("i_brenner", "Brenner Savunması", P, 5f, 3f, 35).Needs("i_west").When(c => Alive("GER"), "Hedef artık yok.").Desc("Alpler'den öteye geçit yok.").Fx(E.Mod("army_defense", 0.15f), E.Divs(UnitType.Infantry, 5));
            T.aiOrder.AddRange(new[] { "i_impero", "i_iri", "i_alban", "i_alpin", "i_regio", "i_steel", "i_autar", "i_ariete", "i_war", "i_folg", "i_aero", "i_libia", "i_egypt", "i_greece" });
            return T;
        }
    }
}
