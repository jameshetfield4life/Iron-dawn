using System;
using System.Collections.Generic;
using UnityEngine;

namespace IronDawn
{
    public enum Ideology { Democracy, Fascism, Communism, Neutral }
    public enum Terrain { Plains, Forest, Hills, Mountain, Desert, Marsh, Urban, Sea }
    public enum UnitType { Infantry, Armor, Air, Navy }
    public enum FocusCat { Industry, Army, Politics, Diplomacy }

    public static class U
    {
        static readonly string[] Months = { "Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran", "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık" };
        public static string DateStr(DateTime d) { return d.Day + " " + Months[d.Month - 1] + " " + d.Year; }

        public static Color Hex(string h)
        {
            Color c;
            if (!ColorUtility.TryParseHtmlString(h.StartsWith("#") ? h : "#" + h, out c)) c = Color.magenta;
            return c;
        }

        public static string IdeoName(Ideology i)
        {
            switch (i)
            {
                case Ideology.Democracy: return "Demokrasi";
                case Ideology.Fascism: return "Faşizm";
                case Ideology.Communism: return "Komünizm";
                default: return "Otoriter / Tarafsız";
            }
        }

        public static Color IdeoColor(Ideology i)
        {
            switch (i)
            {
                case Ideology.Democracy: return Hex("#5da0e0");
                case Ideology.Fascism: return Hex("#b5895a");
                case Ideology.Communism: return Hex("#e05a4f");
                default: return Hex("#b0b0b0");
            }
        }

        public static string TerrainName(Terrain t)
        {
            switch (t)
            {
                case Terrain.Plains: return "Ova";
                case Terrain.Forest: return "Orman";
                case Terrain.Hills: return "Tepelik";
                case Terrain.Mountain: return "Dağlık";
                case Terrain.Desert: return "Çöl";
                case Terrain.Marsh: return "Bataklık";
                case Terrain.Sea: return "Deniz";
                default: return "Şehir";
            }
        }

        public static string UnitName(UnitType t)
        {
            switch (t)
            {
                case UnitType.Infantry: return "Piyade Tümeni";
                case UnitType.Armor: return "Zırhlı Tümen";
                case UnitType.Navy: return "Donanma Filosu";
                default: return "Hava Filosu";
            }
        }

        public static string UnitShort(UnitType t)
        {
            switch (t) { case UnitType.Infantry: return "P"; case UnitType.Armor: return "Z"; case UnitType.Navy: return "D"; default: return "H"; }
        }

        public static string Num(float v)
        {
            if (Mathf.Abs(v) >= 1000000f) return (v / 1000000f).ToString("0.0") + "M";
            if (Mathf.Abs(v) >= 10000f) return (v / 1000f).ToString("0") + "K";
            return v.ToString("0");
        }

        public static string Pct(float v) { return Mathf.RoundToInt(v * 100f) + "%"; }

        public static string Sign(float v, string fmt = "0.#") { return (v >= 0 ? "+" : "") + v.ToString(fmt); }

        public static T Pick<T>(IList<T> l, System.Random r) { return l.Count == 0 ? default(T) : l[r.Next(l.Count)]; }
    }
}
