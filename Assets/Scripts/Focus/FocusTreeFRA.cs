using System;

namespace IronDawn
{
    // Fransız Odak Ağacı
    public static class FocusTreeFRA
    {
        static bool Alive(string t) { var c = Game.C(t); return c != null && c.alive; }

        public static FocusTree Build()
        {
            var T = new FocusTree { id = "FRA", title = "Fransız Odak Ağacı" };
            var I = FocusCat.Industry; var A = FocusCat.Army; var P = FocusCat.Politics; var D = FocusCat.Diplomacy;

            T.Add("f_front", "Ulusal Savunma Hükümeti", P, 0f, 0f, 35).Desc("Bölünmüş cumhuriyet toparlanmalı.").Fx(E.Stab(0.08f), E.PP(40));
            T.Add("f_mat", "Silahlanma Programı", I, -4f, 1f, 35).Needs("f_front").Desc("Gecikmiş yatırımlar.").Fx(E.Mil(3), E.Mod("mil_output", 0.08f));
            T.Add("f_hour", "40 Saatlik Haftayı Askıya Al", I, -4f, 2f, 35).Needs("f_mat").Desc("Fabrikalar gece gündüz çalışır.").Fx(E.Civ(2), E.Mil(3), E.Stab(-0.03f));
            T.Add("f_colony", "İmparatorluktan Takviye", I, -3f, 2f, 35).Needs("f_mat").Desc("Afrika ve Hindiçini'den askerler.").Fx(E.Mp(350), E.Divs(UnitType.Infantry, 4));
            T.Add("f_magi", "Maginot Hattı", A, -1.5f, 1f, 30).Needs("f_front").Desc("Doğu sınırı aşılmaz olmalı.").Fx(E.Mod("army_defense", 0.10f));
            T.Add("f_belg", "Hattı Denize Uzat", A, -2f, 2f, 35).Needs("f_magi").Desc("Ardenler ve Belçika sınırı kapatılır.").Fx(E.Mod("army_defense", 0.10f), E.Divs(UnitType.Infantry, 3));
            T.Add("f_gaul", "De Gaulle'ün Zırhlıları", A, -0.5f, 2f, 35).Needs("f_magi").Desc("Toplu tank kullanımı doktrini.").Fx(E.Divs(UnitType.Armor, 3), E.Mod("army_attack", 0.06f));
            T.Add("f_air", "Hava Ordusu", A, -0.5f, 3f, 35).Needs("f_gaul").Desc("Modern avcı filoları.").Fx(E.Divs(UnitType.Air, 3));
            T.Add("f_resist", "Sonuna Kadar Direniş", A, -2f, 3f, 30).Needs("f_belg").Desc("Paris teslim olmayacak.").Fx(E.Mod("army_org", 0.15f), E.War(0.20f), E.Divs(UnitType.Infantry, 4));
            T.Add("f_ent", "Londra ile Antant", D, 2f, 1f, 30).Needs("f_front").Excl("f_left", "f_right").When(c => Alive("ENG"), "Hedef artık yok.").Desc("Ortak komuta ve ortak savaş.").Fx(E.War(0.15f), E.PP(50), E.Flag("total_war"));
            T.Add("f_east", "Doğu İttifakları", D, 1.5f, 2f, 35).Needs("f_ent").Desc("Polonya, Romanya ve Yugoslavya.").Fx(E.Guarantee("POL"), E.Guarantee("ROM"), E.Guarantee("YUG"));
            T.Add("f_libre", "Hür Fransa", D, 1.5f, 3f, 35).From(1940, 6, 18).Needs("f_east").Desc("Mücadele imparatorlukta sürer.").Fx(E.Divs(UnitType.Infantry, 4), E.Divs(UnitType.Armor, 2), E.War(0.10f));
            T.Add("f_left", "Halk Cephesi Devrimi", P, 3.5f, 1f, 45).Needs("f_front").Excl("f_ent", "f_right").Desc("Kızıl bayrak Paris'te.").Fx(E.Ideo(Ideology.Communism), E.War(0.15f), E.Mp(200));
            T.Add("f_comm", "Moskova Paktı", D, 3.5f, 2f, 35).Needs("f_left").When(c => Alive("SOV"), "Hedef artık yok.").Desc("Sovyetlerle ittifak.").Fx(E.JoinLeader("SOV"), E.Divs(UnitType.Armor, 2));
            T.Add("f_right", "Ulusal Devrim", P, 5f, 1f, 45).Needs("f_front").Excl("f_ent", "f_left").Desc("Otoriter bir Fransa.").Fx(E.Ideo(Ideology.Fascism), E.Stab(0.05f), E.War(0.15f));
            T.Add("f_rhine", "Ren Sınırı", D, 5f, 2f, 40).Needs("f_right").When(c => Alive("GER"), "Hedef artık yok.").Desc("Tarihi hesabı kapat.").Fx(E.Flag("total_war"), E.DeclareWar("GER"), E.Divs(UnitType.Infantry, 4), E.Divs(UnitType.Armor, 2));
            T.aiOrder.AddRange(new[] { "f_front", "f_ent", "f_magi", "f_mat", "f_east", "f_belg", "f_gaul", "f_hour", "f_colony", "f_resist", "f_air", "f_libre" });
            return T;
        }
    }
}
