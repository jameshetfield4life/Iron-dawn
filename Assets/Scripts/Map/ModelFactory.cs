using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace IronDawn
{
    public static class ModelFactory
    {
        static Mesh cube;
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();
        static Mesh flagQuad;

        // Tools/generate_models.py ciktisi: Resources/Models/<ad>.bytes
        public static Mesh Load(string name)
        {
            Mesh m;
            if (cache.TryGetValue(name, out m) && m != null) return m;
            var ta = Resources.Load<TextAsset>("Models/" + name);
            using (var br = new BinaryReader(new MemoryStream(ta.bytes)))
            {
                br.ReadBytes(4);
                int vc = br.ReadInt32(), ic = br.ReadInt32();
                var v = new Vector3[vc]; var n = new Vector3[vc]; var c = new Color32[vc]; var t = new int[ic];
                for (int i = 0; i < vc; i++) v[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                for (int i = 0; i < vc; i++) n[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                for (int i = 0; i < vc; i++) c[i] = new Color32(br.ReadByte(), br.ReadByte(), br.ReadByte(), br.ReadByte());
                for (int i = 0; i < ic; i++) t[i] = br.ReadInt32();
                m = new Mesh { name = name };
                m.vertices = v; m.normals = n; m.colors32 = c; m.triangles = t;
                m.RecalculateBounds();
            }
            cache[name] = m;
            return m;
        }

        public static Mesh Soldier(string tag)
        {
            if (tag == "GER") return Load("soldier_ger");
            if (tag == "ENG" || tag == "CAN" || tag == "USA" || tag == "AST" || tag == "NZL" || tag == "SAF") return Load("soldier_brit");
            return Load("soldier_gen");
        }
        public static Mesh Tank() { return Load("tank"); }
        public static Mesh Plane() { return Load("plane"); }
        public static Mesh Warship() { return Load("warship"); }
        public static Mesh Transport() { return Load("transport"); }
        public static Mesh FlagPole() { return Load("flagpole"); }

        // dalgalanan bayrak bezi (UV'li, bolumlu)
        public static Mesh FlagQuad()
        {
            if (flagQuad != null) return flagQuad;
            const int seg = 8;
            var v = new Vector3[(seg + 1) * 2]; var uv = new Vector2[v.Length]; var t = new int[seg * 6];
            for (int i = 0; i <= seg; i++)
            {
                float u = i / (float)seg;
                v[i * 2] = new Vector3(u * 0.9f, 0.92f, 0); v[i * 2 + 1] = new Vector3(u * 0.9f, 1.52f, 0);
                uv[i * 2] = new Vector2(u, 0); uv[i * 2 + 1] = new Vector2(u, 1);
            }
            for (int i = 0, k = 0; i < seg; i++)
            {
                int a = i * 2;
                t[k++] = a; t[k++] = a + 1; t[k++] = a + 2; t[k++] = a + 2; t[k++] = a + 1; t[k++] = a + 3;
            }
            flagQuad = new Mesh { name = "FlagQuad" };
            flagQuad.vertices = v; flagQuad.uv = uv; flagQuad.triangles = t; flagQuad.RecalculateBounds();
            return flagQuad;
        }

        static string Landmark(string owner)
        {
            switch (owner)
            {
                case "TUR": case "EGY": case "IRQ": case "IRN": case "SAU": case "AFG": case "ALB": case "YEM": return "c_mosque";
                case "JAP": case "CHI": case "MAN": case "MON": return "c_pagoda";
                case "USA": return "c_tower";
                default: return "c_church";
            }
        }

        struct Part { public Vector3[] v; public Vector3[] n; public Color32[] c; public int[] t; }
        static readonly Dictionary<string, Part> parts = new Dictionary<string, Part>();
        static Part GetPart(string name)
        {
            Part p;
            if (parts.TryGetValue(name, out p)) return p;
            var m = Load(name);
            p = new Part { v = m.vertices, n = m.normals, c = m.colors32, t = m.triangles };
            parts[name] = p;
            return p;
        }

        class Chunk
        {
            public List<Vector3> v = new List<Vector3>(); public List<Vector3> n = new List<Vector3>();
            public List<Color32> c = new List<Color32>(); public List<int> t = new List<int>();
            public void Add(Part m, Vector3 pos, float yaw, float scale)
            {
                var q = Quaternion.Euler(0, yaw, 0);
                int off = v.Count;
                for (int i = 0; i < m.v.Length; i++) { v.Add(pos + q * m.v[i] * scale); n.Add(q * m.n[i]); c.Add(m.c[i]); }
                for (int i = 0; i < m.t.Length; i++) t.Add(m.t[i] + off);
            }
        }

        // bina taban yaricapi (ic ice gecmeyi onlemek icin)
        static float Radius(string name)
        {
            var b = Load(name).bounds;
            float x = Mathf.Max(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x)), z = Mathf.Max(Mathf.Abs(b.min.z), Mathf.Abs(b.max.z));
            return Mathf.Max(x, z) * 1.12f;
        }

        static readonly List<Vector3> occupied = new List<Vector3>(); // x, z = merkez; y = yaricap

        static bool Fits(float x, float z, float r)
        {
            foreach (var o in occupied)
            {
                float dx = o.x - x, dz = o.z - z, m = o.y + r;
                if (dx * dx + dz * dz < m * m) return false;
            }
            return true;
        }

        // birlik modeli sehrin uzerine denk gelirse guneye kaydirilir
        public static Vector3 ClearOfCity(Vector3 p, float r)
        {
            for (int tries = 0; tries < 12 && !Fits(p.x, p.z, r); tries++) p.z -= 0.25f;
            return p;
        }

        // sehirler: harita parcalarina bolunmus mesh listesi (kamera disi parcalar cizilmez)
        public static List<Mesh> Cities()
        {
            var chunks = new Dictionary<int, Chunk>();
            var rnd = new System.Random(5);
            occupied.Clear();
            var all = new List<KeyValuePair<CityInfo, Province>>();
            for (int i = 1; i < Game.provs.Length; i++)
                foreach (var c in Game.provs[i].cities) if (c.vp >= 5) all.Add(new KeyValuePair<CityInfo, Province>(c, Game.provs[i]));
            all.Sort((a, b) => b.Key.vp != a.Key.vp ? b.Key.vp.CompareTo(a.Key.vp) : string.CompareOrdinal(a.Key.name, b.Key.name));
            foreach (var kv in all)
            {
                var c = kv.Key; var p = kv.Value;
                var wp = MapData.PixelToWorld(c.x, c.y);
                int key = ((int)c.x / 400) * 100 + (int)c.y / 400;
                Chunk ch; if (!chunks.TryGetValue(key, out ch)) { ch = new Chunk(); chunks[key] = ch; }
                int count = Mathf.Clamp(c.vp / 3 + 3, 4, 10);
                int placed = 0;
                for (int k = 0; k < count; k++)
                {
                    string name;
                    if (k == 0) name = Landmark(p.owner);
                    else if (k == 1 && p.ind > 0) name = "c_factory";
                    else
                    {
                        int r = rnd.Next(10);
                        name = c.vp >= 15 && r < 3 ? (p.owner == "USA" ? "c_tower" : "c_block") : (r < 6 ? "c_house" : "c_house2");
                    }
                    float scale = k == 0 ? 0.62f + c.vp * 0.006f : 0.5f + (float)rnd.NextDouble() * 0.14f;
                    float rad = Radius(name) * scale;
                    float yaw = rnd.Next(4) * 90f;
                    // merkezden disa dogru ilk bos yer
                    for (int s = 0; s < 60; s++)
                    {
                        float ang = s * 2.399f + k, d = 0.11f * s;
                        var pos = new Vector3(wp.x + Mathf.Cos(ang) * d, 0, wp.z + Mathf.Sin(ang) * d);
                        if (!Fits(pos.x, pos.z, rad) || !MapData.IsLand(MapData.ProvinceAtWorld(pos))) continue;
                        pos.y = MapData.SurfaceY(pos) - 0.02f;
                        ch.Add(GetPart(name), pos, yaw, scale);
                        occupied.Add(new Vector3(pos.x, rad, pos.z)); placed++;
                        break;
                    }
                }
            }
            var list = new List<Mesh>();
            foreach (var ch in chunks.Values)
            {
                if (ch.v.Count == 0) continue;
                var m = new Mesh { name = "Cities", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                m.SetVertices(ch.v); m.SetNormals(ch.n); m.SetColors(ch.c); m.SetTriangles(ch.t, 0);
                m.RecalculateBounds(); list.Add(m);
            }
            return list;
        }

        public static Mesh CubeMesh()
        {
            if (cube == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube = go.GetComponent<MeshFilter>().sharedMesh;
                Object.Destroy(go);
            }
            return cube;
        }
    }

    public static class Flags
    {
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();
        public static Texture2D Get(string tag)
        {
            if (string.IsNullOrEmpty(tag)) return null;
            Texture2D t;
            if (cache.TryGetValue(tag, out t)) return t;
            var ta = Resources.Load<TextAsset>("Flags/" + tag);
            if (ta != null)
            {
                t = new Texture2D(2, 2, TextureFormat.RGBA32, true);
                t.LoadImage(ta.bytes);
                t.wrapMode = TextureWrapMode.Clamp;
            }
            cache[tag] = t;
            return t;
        }
    }
}
