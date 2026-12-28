namespace IronDawn
{
    // v0.5: her agaca ulkeye ozgu yeni dallar (sanayi/teknoloji, kara, hava-deniz)
    public static class FocusExtra
    {
        public static void Extend(FocusTree T)
        {
            float x = 0f; foreach (var f in T.list) if (f.x > x) x = f.x;
            x += 2f;
            string[] n;
            switch (T.id)
            {
                case "GER": n = new[] { "Kimya Tröstü", "Sentetik Yakıt Tesisleri", "Speer'in Akılcı Üretimi", "Panzer Okulu", "Tiger Programı", "Atlantik Duvarı", "Enigma Şifreleri", "Jet Programı", "Denizaltı Sürüleri" }; break;
                case "TUR": n = new[] { "Karabük Demir Çelik", "Kırıkkale Silah Sanayi", "Köy Enstitüleri", "Harp Akademisi Reformu", "Çakmak Hattı", "Toros Dağ Tugayları", "Türk Hava Kurumu", "Nuri Demirağ Uçakları", "Boğazlar Tahkimatı" }; break;
                case "SOV": n = new[] { "Magnitogorsk Atılımı", "Ural Tank Şehri", "Bilim Şaraşkaları", "Katyuşa Bataryaları", "IS Ağır Tankları", "Moskova Savunma Kuşağı", "Şturmovik Üretimi", "Muhafız Hava Ordusu", "Kuzey Filosu" }; break;
                case "USA": n = new[] { "Demokrasinin Cephaneliği", "Liberty Gemileri", "Manhattan Laboratuvarları", "Sherman Seri Üretimi", "Hava İndirme Tümenleri", "Kıyı Savunması", "Uçan Kaleler", "Essex Uçak Gemileri", "Pasifik Üsleri" }; break;
                case "ENG": n = new[] { "Gölge Fabrikalar", "Bletchley Park", "İmparatorluk Kaynakları", "Komando Birlikleri", "Churchill Tankı", "Kıyı Tahkimatı", "Chain Home Radarı", "Spitfire Seri Üretimi", "Konvoy Refakati" }; break;
                case "FRA": n = new[] { "Silah Sanayini Millileştir", "Sömürge Kaynakları", "Araştırma Kurumu", "Char B1 Alayları", "Maginot'yu Uzat", "Alp Avcıları", "Dewoitine Avcıları", "Kıyı Bataryaları", "Akdeniz Filosu" }; break;
                case "ITA": n = new[] { "Otarşi", "Ansaldo Tersaneleri", "Marconi Enstitüsü", "Ariete Zırhlıları", "Alpini Tümenleri", "Alp Seddi", "Macchi Avcıları", "Paraşütçü Folgore", "Mare Nostrum" }; break;
                case "POL": n = new[] { "Merkez Sanayi Bölgesi", "Radom Silah Fabrikası", "Şifre Bürosu", "Tanksavar Tüfekleri", "Süvari Motorizasyonu", "Narew Hattı", "PZL Fabrikaları", "Yeraltı Direnişi", "Gdynia Limanı" }; break;
                default: n = new[] { "Maden İşletmeleri", "Mühendislik Okulları", "Ulusal Araştırma", "Subay Okulu", "Modern Topçu", "Sınır Tahkimatı", "Hava Akademisi", "Uçak Atölyeleri", "Kıyı Filosu" }; break;
            }
            var I = FocusCat.Industry; var A = FocusCat.Army; var P = FocusCat.Politics;
            string k = T.id.ToLowerInvariant() + "_x";
            T.Add(k + "0", n[0], I, x, 0, 35).Desc("Ağır sanayiye yatırım: yeni fabrikalar ve daha iyi yollar.").Fx(E.Civ(1), E.Mil(1), E.Works(3, 3));
            T.Add(k + "1", n[1], I, x, 1, 35).Needs(k + "0").Desc("Silah hatları genişler.").Fx(E.Mil(2), E.Mod("mil_output", 0.06f));
            T.Add(k + "2", n[2], P, x, 2, 35).Needs(k + "1").Desc("Bilim ve örgütlenme savaşın kaderini belirler.").Fx(E.Mod("research_speed", 0.15f), E.PP(40));
            T.Add(k + "3", n[3], A, x + 1.5f, 0, 35).Desc("Komuta kademesi ve kara birlikleri yenilenir.").Fx(E.Mod("army_attack", 0.04f), E.Divs(UnitType.Infantry, 2));
            T.Add(k + "4", n[4], A, x + 1.5f, 1, 35).Needs(k + "3").Desc("Ağır silahlarla donatılmış yeni birlikler.").Fx(E.Mod("arm_attack", 0.08f), E.Divs(UnitType.Armor, 2));
            T.Add(k + "5", n[5], A, x + 1.5f, 2, 35).Needs(k + "4").Desc("Sınırlar ve kilit noktalar tahkim edilir.").Fx(E.Works(2, 4), E.Mod("army_defense", 0.04f));
            T.Add(k + "6", n[6], A, x + 3f, 0, 35).Desc("Gökyüzü için hazırlık.").Fx(E.Works(4, 3), E.Divs(UnitType.Air, 2));
            T.Add(k + "7", n[7], A, x + 3f, 1, 35).Needs(k + "6").Desc("Daha iyi uçaklar, daha iyi pilotlar.").Fx(E.Mod("air_attack", 0.10f), E.Divs(UnitType.Air, 1));
            T.Add(k + "8", n[8], A, x + 3f, 2, 35).Needs(k + "7").Desc("Denizler ve limanlar güvenceye alınır.").Fx(E.Mod("nav_attack", 0.10f), E.Works(5, 2));
            T.Add(k + "9", "Zafere Giden Yol", P, x + 1.5f, 3, 40).Any(k + "2", k + "5", k + "8").Desc("Ülkenin tüm gücü tek hedefe yönelir.").Fx(E.War(0.08f), E.Stab(0.05f), E.Mod("army_org", 0.05f));
            T.aiOrder.AddRange(new[] { k + "0", k + "1", k + "3", k + "4", k + "6", k + "2", k + "7", k + "5", k + "8", k + "9" });
        }
    }
}
