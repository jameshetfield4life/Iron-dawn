using System;
using System.Collections.Generic;
using UnityEngine;

namespace IronDawn
{
    public class CityInfo { public string name; public int vp; public float x, y; }

    public class Province
    {
        public int id;
        public string name;
        public string baseTag;
        public string owner;
        public string controller;
        public Terrain terrain;
        public int area;
        public bool coastal;
        public int vp;
        public float ind;
        public int cx, cy;
        public int[] nb = new int[0];
        public int[] sea = new int[0];
        public Vector3 pos;
        public int civ, mil;
        public List<CityInfo> cities = new List<CityInfo>();
        public bool Occupied { get { return controller != owner; } }
        public bool IsSea { get { return terrain == Terrain.Sea; } }
    }

    public class ProductionLine
    {
        public UnitType type;
        public int factories;
        public float progress;
        public static float Cost(UnitType t)
        {
            switch (t) { case UnitType.Infantry: return 1700f; case UnitType.Armor: return 3600f; case UnitType.Navy: return 4200f; default: return 2600f; }
        }
    }

    public class Construction
    {
        public int prov;
        public bool military;
        public float progress;
        public const float Cost = 1000f;
    }

    public class Faction
    {
        public string id;
        public string name;
        public string leader;
        public List<string> members = new List<string>();
    }

    public class Division
    {
        public int id;
        public string owner;
        public UnitType type;
        public string name;
        public float strength = 100f;
        public float org = 60f;
        public int prov;
        public List<int> path = new List<int>();
        public float prog;
        public bool fighting;
        public int fightTarget;
        public bool seaMove;
        public float cooldown;
        public bool selected;
        public bool supplied = true;

        public float MaxOrg { get { return type == UnitType.Infantry ? 60f : (type == UnitType.Armor ? 45f : (type == UnitType.Navy ? 70f : 50f)); } }
        public float Atk { get { return type == UnitType.Infantry ? 11f : (type == UnitType.Armor ? 28f : (type == UnitType.Navy ? 26f : 16f)); } }
        public float Def { get { return type == UnitType.Infantry ? 17f : (type == UnitType.Armor ? 13f : (type == UnitType.Navy ? 24f : 7f)); } }
        public float SpeedPx { get { return type == UnitType.Infantry ? 11f : (type == UnitType.Armor ? 22f : (type == UnitType.Navy ? 55f : 70f)); } }
    }

    public class Country
    {
        public string tag, name, adj, leader;
        public Color color;
        public Ideology ideology;
        public bool major;
        public bool ai = true;
        public bool alive = true;
        public int capital;
        public string focusTree = "GEN";

        public float pp = 50f;
        public float stability = 0.6f;
        public float warSupport = 0.3f;
        public float manpower = 300f;     // bin kisi
        public float losses;              // savasta toplam kayip, bin kisi
        public float mpGain = 1.5f;       // gunluk
        public int civ, mil;

        public string faction;
        public HashSet<string> atWar = new HashSet<string>();
        public HashSet<string> guarantees = new HashSet<string>();
        public HashSet<string> flags = new HashSet<string>();
        public Dictionary<string, float> mods = new Dictionary<string, float>();
        public Dictionary<string, int> cooldowns = new Dictionary<string, int>();

        public List<string> doneFocus = new List<string>();
        public string curFocus;
        public float focusProg;

        public List<ProductionLine> lines = new List<ProductionLine>();
        public int[] pool = new int[4];
        public List<Construction> build = new List<Construction>();

        public bool Has(string flag) { return flags.Contains(flag); }
        public float Mod(string key) { float v; return mods.TryGetValue(key, out v) ? v : 0f; }
        public void AddMod(string key, float v) { mods[key] = Mod(key) + v; }
        public int UsedFactories() { int n = 0; foreach (var l in lines) n += l.factories; return n; }
        public bool AtWarAny { get { return atWar.Count > 0; } }
    }

    // --------- harita verisi (JSON) ---------
    [Serializable] public class CityDTO { public string name; public int vp; public float x; public float y; }
    [Serializable]
    public class ProvDTO
    {
        public int id; public string name; public string tag; public int cx; public int cy; public int area; public int terrain;
        public bool coastal; public int vp; public float ind; public int[] nb; public int[] sea; public CityDTO[] cities;
    }
    [Serializable]
    public class MapMeta
    {
        public int width; public int height; public float west; public float east; public float south; public float north;
        public float kx; public float ky; public ProvDTO[] provinces; public string[] capTags; public int[] capIds;
    }
}
