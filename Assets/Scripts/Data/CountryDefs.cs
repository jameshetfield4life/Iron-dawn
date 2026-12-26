using System.Collections.Generic;
using UnityEngine;

namespace IronDawn
{
    public class CountryDef
    {
        public string tag, name, adj, leader, color;
        public Ideology ideology;
        public bool major;
        public int civ, mil;
        public float manpower, mpGain, pp, stab, ws;
        public int inf, arm, air, nav;
        public string tree = "GEN";
        public string[] rivals = new string[0];
        public bool aggressive;
    }

    public static class CountryDefs
    {
        public static List<CountryDef> All = new List<CountryDef>();

        static void Add(string tag, string name, string adj, string leader, string color, Ideology id, bool major,
            int civ, int mil, float mp, float mpg, int inf, int arm, int air, float stab, float ws, string[] rivals, bool aggr = false, string tree = "GEN")
        {
            All.Add(new CountryDef
            {
                tag = tag, name = name, adj = adj, leader = leader, color = color, ideology = id, major = major,
                civ = civ, mil = mil, manpower = mp, mpGain = mpg, inf = inf, arm = arm, air = air, pp = 80, stab = stab, ws = ws,
                rivals = rivals, aggressive = aggr, tree = tree
            });
        }

        static string[] R(params string[] s) { return s; }

        static CountryDefs()
        {
            // tag, isim, sifat, lider, renk, ideoloji, buyuk, sivil, askeri, insan gucu(bin), gunluk artis, p/z/h, istikrar, savas destegi
            Add("GER", "Almanya", "Alman", "Adolf Hitler", "#6b7a8f", Ideology.Fascism, true, 28, 24, 1400, 4.0f, 34, 6, 5, 0.75f, 0.60f, R("POL", "CZE", "FRA", "ENG", "SOV", "BEL", "NED", "DEN"), true, "GER");
            Add("SOV", "Sovyetler Birliği", "Sovyet", "Josef Stalin", "#b8312f", Ideology.Communism, true, 40, 30, 2400, 6.0f, 44, 10, 6, 0.70f, 0.50f, R("POL", "FIN", "ROM", "GER", "EST", "LAT"), true, "SOV");
            Add("ENG", "Birleşik Krallık", "İngiliz", "Neville Chamberlain", "#d98ba5", Ideology.Democracy, true, 30, 14, 900, 2.5f, 12, 2, 4, 0.75f, 0.20f, R("GER", "ITA"), false, "ENG");
            Add("FRA", "Fransa", "Fransız", "Édouard Daladier", "#4a78c9", Ideology.Democracy, true, 24, 14, 1100, 3.0f, 34, 4, 3, 0.55f, 0.20f, R("GER", "ITA"), false, "FRA");
            Add("ITA", "İtalya", "İtalyan", "Benito Mussolini", "#4fa35f", Ideology.Fascism, true, 14, 9, 900, 2.5f, 24, 2, 3, 0.65f, 0.50f, R("YUG", "GRE", "FRA", "ENG", "ALB"), true, "ITA");
            Add("TUR", "Türkiye", "Türk", "İsmet İnönü", "#e0b83d", Ideology.Neutral, false, 9, 4, 700, 2.2f, 16, 1, 1, 0.70f, 0.30f, R("BUL", "GRE", "SOV", "IRQ"), false, "TUR");
            Add("POL", "Polonya", "Polonyalı", "Ignacy Mościcki", "#e6e0c8", Ideology.Neutral, false, 10, 6, 800, 2.4f, 26, 1, 1, 0.65f, 0.55f, R("GER", "SOV", "LIT"), false, "POL");
            Add("SPA", "İspanya", "İspanyol", "Francisco Franco", "#d98a3d", Ideology.Fascism, false, 6, 3, 500, 1.6f, 14, 0, 1, 0.55f, 0.55f, R("FRA", "POR"));
            Add("POR", "Portekiz", "Portekizli", "António Salazar", "#7aa86c", Ideology.Neutral, false, 3, 1, 150, 0.7f, 5, 0, 0, 0.7f, 0.2f, R("SPA"));
            Add("IRE", "İrlanda", "İrlandalı", "Éamon de Valera", "#3fb08a", Ideology.Democracy, false, 3, 1, 120, 0.6f, 4, 0, 0, 0.7f, 0.2f, R("ENG"));
            Add("SWE", "İsveç", "İsveçli", "Per Albin Hansson", "#2e8bc0", Ideology.Democracy, false, 6, 3, 200, 0.9f, 7, 0, 1, 0.8f, 0.2f, R("SOV", "GER"));
            Add("NOR", "Norveç", "Norveçli", "Johan Nygaardsvold", "#a33c3c", Ideology.Democracy, false, 3, 1, 100, 0.6f, 4, 0, 0, 0.75f, 0.2f, R("GER"));
            Add("DEN", "Danimarka", "Danimarkalı", "Thorvald Stauning", "#d65a5a", Ideology.Democracy, false, 3, 1, 80, 0.5f, 3, 0, 0, 0.75f, 0.15f, R("GER"));
            Add("NED", "Hollanda", "Hollandalı", "Hendrikus Colijn", "#e58a2e", Ideology.Democracy, false, 6, 2, 220, 0.9f, 8, 0, 1, 0.75f, 0.15f, R("GER"));
            Add("BEL", "Belçika", "Belçikalı", "Hubert Pierlot", "#c7b13a", Ideology.Democracy, false, 6, 3, 220, 0.9f, 10, 0, 1, 0.7f, 0.2f, R("GER"));
            Add("SWI", "İsviçre", "İsviçreli", "Federal Konsey", "#cfa0a0", Ideology.Democracy, false, 4, 2, 120, 0.5f, 7, 0, 0, 0.85f, 0.2f, R("GER"));
            Add("FIN", "Finlandiya", "Fin", "Kyösti Kallio", "#7fb5d6", Ideology.Democracy, false, 4, 2, 200, 0.9f, 10, 0, 0, 0.75f, 0.35f, R("SOV"));
            Add("EST", "Estonya", "Estonyalı", "Konstantin Päts", "#6aa8a0", Ideology.Neutral, false, 1, 1, 40, 0.3f, 3, 0, 0, 0.6f, 0.2f, R("SOV"));
            Add("LAT", "Letonya", "Letonyalı", "Kārlis Ulmanis", "#a05a8c", Ideology.Neutral, false, 1, 1, 50, 0.3f, 3, 0, 0, 0.6f, 0.2f, R("SOV"));
            Add("LIT", "Litvanya", "Litvanyalı", "Antanas Smetona", "#6b8f4e", Ideology.Neutral, false, 1, 1, 60, 0.3f, 4, 0, 0, 0.6f, 0.2f, R("POL", "GER"));
            Add("CZE", "Çekoslovakya (Kalıntı)", "Çek", "Emil Hácha", "#9b6fc0", Ideology.Democracy, false, 8, 5, 300, 1.2f, 12, 1, 1, 0.5f, 0.3f, R("GER"));
            Add("SLO", "Slovakya", "Slovak", "Jozef Tiso", "#5f8fa0", Ideology.Fascism, false, 2, 1, 80, 0.4f, 4, 0, 0, 0.6f, 0.3f, R("HUN"));
            Add("HUN", "Macaristan", "Macar", "Miklós Horthy", "#7a5d3a", Ideology.Neutral, false, 5, 2, 300, 1.2f, 10, 0, 1, 0.65f, 0.45f, R("ROM", "SLO", "YUG"), true);
            Add("ROM", "Romanya", "Romen", "Kral II. Carol", "#c9c04a", Ideology.Neutral, false, 5, 3, 450, 1.5f, 18, 0, 1, 0.55f, 0.3f, R("HUN", "SOV", "BUL"));
            Add("YUG", "Yugoslavya", "Yugoslav", "Prens Paul", "#6c5fb0", Ideology.Neutral, false, 5, 3, 400, 1.4f, 16, 0, 1, 0.5f, 0.3f, R("ITA", "HUN", "BUL"));
            Add("BUL", "Bulgaristan", "Bulgar", "Kral III. Boris", "#5fb36a", Ideology.Neutral, false, 3, 2, 250, 1.0f, 10, 0, 0, 0.6f, 0.4f, R("GRE", "ROM", "TUR", "YUG"), true);
            Add("GRE", "Yunanistan", "Yunan", "Ioannis Metaksas", "#4d94d6", Ideology.Neutral, false, 4, 2, 300, 1.1f, 12, 0, 1, 0.6f, 0.35f, R("ITA", "BUL", "TUR"));
            Add("ALB", "Arnavutluk", "Arnavut", "Kral Zog", "#b03a7a", Ideology.Neutral, false, 1, 0, 40, 0.3f, 2, 0, 0, 0.5f, 0.2f, R("ITA", "YUG"));
            Add("EGY", "Mısır", "Mısırlı", "Kral Faruk", "#c4a070", Ideology.Neutral, false, 4, 1, 250, 1.1f, 6, 0, 0, 0.55f, 0.2f, R("ITA"));
            Add("IRQ", "Irak", "Iraklı", "Kral Gazi", "#3f4fb0", Ideology.Neutral, false, 3, 1, 200, 0.9f, 7, 0, 0, 0.5f, 0.3f, R("ENG", "TUR", "IRN"));
            Add("IRN", "İran", "İranlı", "Rıza Şah Pehlevi", "#4b9a5a", Ideology.Neutral, false, 4, 2, 400, 1.3f, 12, 0, 0, 0.6f, 0.3f, R("SOV", "ENG", "IRQ"));
            Add("SAU", "Suudi Arabistan", "Suudi", "Kral Abdülaziz", "#8f7a3a", Ideology.Neutral, false, 1, 0, 100, 0.6f, 5, 0, 0, 0.6f, 0.2f, R("IRQ"));
            Add("USA", "Amerika Birleşik Devletleri", "Amerikan", "Franklin D. Roosevelt", "#3d5fa8", Ideology.Democracy, true, 50, 18, 2000, 6.0f, 12, 2, 4, 0.75f, 0.15f, R("JAP", "GER"), false, "USA");
            Add("JAP", "Japonya", "Japon", "İmparator Hirohito", "#d8d0c0", Ideology.Fascism, true, 18, 16, 1300, 3.5f, 30, 2, 6, 0.70f, 0.60f, R("CHI", "USA", "ENG", "SOV"), true);
            Add("CHI", "Çin", "Çinli", "Çan Kay-şek", "#c9a227", Ideology.Neutral, false, 8, 5, 3000, 6.0f, 32, 0, 0, 0.50f, 0.60f, R("JAP", "MAN"));
            Add("MAN", "Mançukuo", "Mançurya", "Puyi", "#8a5a9a", Ideology.Fascism, false, 3, 2, 300, 1.0f, 6, 0, 0, 0.45f, 0.20f, R("CHI", "SOV", "MON"));
            Add("MON", "Moğolistan", "Moğol", "Horloogiyn Çoybalsan", "#a0523d", Ideology.Communism, false, 1, 1, 80, 0.4f, 4, 0, 0, 0.60f, 0.30f, R("MAN"));
            Add("CAN", "Kanada", "Kanadalı", "Mackenzie King", "#c4707a", Ideology.Democracy, false, 10, 4, 350, 1.4f, 5, 0, 1, 0.80f, 0.20f, R("GER"));
            Add("MEX", "Meksika", "Meksikalı", "Lázaro Cárdenas", "#2f7d4f", Ideology.Neutral, false, 4, 1, 400, 1.4f, 6, 0, 0, 0.60f, 0.15f, R());
            Add("AFG", "Afganistan", "Afgan", "Muhammed Zahir Şah", "#6d8a8a", Ideology.Neutral, false, 1, 1, 150, 0.7f, 5, 0, 0, 0.55f, 0.30f, R());
            Add("BRA", "Brezilya", "Brezilyalı", "Getúlio Vargas", "#3f8f4a", Ideology.Neutral, false, 8, 3, 900, 2.2f, 12, 0, 1, 0.65f, 0.15f, R("ARG"));
            Add("ARG", "Arjantin", "Arjantinli", "Roberto Ortiz", "#8fc1e3", Ideology.Neutral, false, 8, 3, 350, 1.0f, 8, 0, 1, 0.65f, 0.15f, R("BRA", "CHL"));
            Add("CHL", "Şili", "Şilili", "Pedro Aguirre Cerda", "#b0504a", Ideology.Democracy, false, 4, 1, 150, 0.5f, 4, 0, 0, 0.65f, 0.15f, R("PER", "BOL"));
            Add("PER", "Peru", "Perulu", "Óscar Benavides", "#d07a7a", Ideology.Neutral, false, 3, 1, 180, 0.6f, 4, 0, 0, 0.6f, 0.2f, R("ECU", "CHL"));
            Add("COL", "Kolombiya", "Kolombiyalı", "Eduardo Santos", "#c9b23f", Ideology.Democracy, false, 3, 1, 200, 0.7f, 4, 0, 0, 0.65f, 0.15f, R("VEN"));
            Add("VEN", "Venezuela", "Venezuelalı", "Eleazar López Contreras", "#c98a3a", Ideology.Neutral, false, 3, 1, 120, 0.4f, 3, 0, 0, 0.6f, 0.15f, R("COL"));
            Add("BOL", "Bolivya", "Bolivyalı", "Germán Busch", "#7a9a4a", Ideology.Neutral, false, 2, 1, 100, 0.4f, 3, 0, 0, 0.5f, 0.2f, R("PAR", "CHL"));
            Add("PAR", "Paraguay", "Paraguaylı", "José Félix Estigarribia", "#4a8a8a", Ideology.Neutral, false, 1, 1, 60, 0.3f, 3, 0, 0, 0.55f, 0.25f, R("BOL"));
            Add("URU", "Uruguay", "Uruguaylı", "Alfredo Baldomir", "#6aa0c0", Ideology.Democracy, false, 2, 1, 60, 0.3f, 2, 0, 0, 0.7f, 0.1f, R());
            Add("ECU", "Ekvador", "Ekvadorlu", "Aurelio Mosquera", "#b89a2a", Ideology.Neutral, false, 1, 1, 80, 0.3f, 3, 0, 0, 0.5f, 0.2f, R("PER"));
            Add("CUB", "Küba", "Kübalı", "Federico Laredo Brú", "#4a5fae", Ideology.Neutral, false, 2, 1, 120, 0.4f, 3, 0, 0, 0.55f, 0.15f, R());
            Add("HAI", "Hispaniola", "Karayipli", "Sténio Vincent", "#7a4aa0", Ideology.Neutral, false, 1, 0, 60, 0.3f, 2, 0, 0, 0.5f, 0.1f, R());
            Add("CEN", "Orta Amerika", "Orta Amerikalı", "Jorge Ubico", "#5a9a8a", Ideology.Neutral, false, 2, 1, 120, 0.5f, 3, 0, 0, 0.55f, 0.15f, R());
            Add("LIB", "Liberya", "Liberyalı", "Edwin Barclay", "#a04a5a", Ideology.Democracy, false, 1, 0, 30, 0.2f, 2, 0, 0, 0.55f, 0.1f, R());
            Add("SAF", "Güney Afrika", "Güney Afrikalı", "J. B. M. Hertzog", "#c96ac9", Ideology.Democracy, false, 6, 2, 200, 0.7f, 4, 0, 0, 0.6f, 0.2f, R("ITA"));
            Add("AST", "Avustralya", "Avustralyalı", "Robert Menzies", "#b78fd0", Ideology.Democracy, false, 8, 3, 220, 0.8f, 5, 0, 0, 0.75f, 0.2f, R("JAP"));
            Add("NZL", "Yeni Zelanda", "Yeni Zelandalı", "Michael Savage", "#8aa83a", Ideology.Democracy, false, 3, 1, 80, 0.3f, 3, 0, 0, 0.8f, 0.2f, R("JAP"));
            Add("SIA", "Siyam", "Siyamlı", "Phibun Songkhram", "#8a5a7a", Ideology.Fascism, false, 3, 2, 300, 1.0f, 8, 0, 0, 0.6f, 0.35f, R("FRA"));
            Add("YEM", "Yemen", "Yemenli", "İmam Yahya", "#5a6a7a", Ideology.Neutral, false, 1, 0, 80, 0.4f, 3, 0, 0, 0.55f, 0.2f, R("ENG", "SAU"));
            Navy("BRA", 3); Navy("ARG", 3); Navy("CHL", 2); Navy("PER", 1); Navy("AST", 3); Navy("NZL", 1); Navy("SAF", 1); Navy("SIA", 1);
            Navy("GER", 6); Navy("ENG", 16); Navy("USA", 14); Navy("JAP", 14); Navy("ITA", 7); Navy("FRA", 8); Navy("SOV", 4); Navy("TUR", 2);
            Navy("SPA", 2); Navy("GRE", 2); Navy("NED", 2); Navy("SWE", 2); Navy("NOR", 1); Navy("DEN", 1); Navy("POL", 1); Navy("CAN", 2); Navy("POR", 1); Navy("ROM", 1); Navy("YUG", 1); Navy("CHI", 1);
        }

        static void Navy(string tag, int n) { Get(tag).nav = n; }

        public static CountryDef Get(string tag) { return All.Find(d => d.tag == tag); }
    }
}
