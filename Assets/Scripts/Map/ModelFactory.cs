using System.Collections.Generic;
using UnityEngine;

namespace IronDawn
{
    public static class ModelFactory
    {
        static Mesh cube, cyl, sph, cap;
        static Mesh soldier, tank, plane, flag, cityBlocks;

        class Builder
        {
            public List<Vector3> v = new List<Vector3>(); public List<Vector3> n = new List<Vector3>();
            public List<Color32> c = new List<Color32>(); public List<int> t = new List<int>();
            public void Add(Mesh m, Vector3 pos, Vector3 euler, Vector3 scale, Color32 col)
            {
                var mat = Matrix4x4.TRS(pos, Quaternion.Euler(euler), scale);
                var mv = m.vertices; var mn = m.normals; var mt = m.triangles;
                int off = v.Count;
                for (int i = 0; i < mv.Length; i++) { v.Add(mat.MultiplyPoint3x4(mv[i])); n.Add(mat.MultiplyVector(mn[i]).normalized); c.Add(col); }
                for (int i = 0; i < mt.Length; i++) t.Add(mt[i] + off);
            }
            public Mesh Build(string name)
            {
                var m = new Mesh { name = name };
                if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetTriangles(t, 0);
                m.RecalculateBounds(); return m;
            }
        }

        static Mesh Prim(PrimitiveType t)
        {
            var go = GameObject.CreatePrimitive(t);
            var m = go.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(go);
            return m;
        }

        static void Init()
        {
            if (cube != null) return;
            cube = Prim(PrimitiveType.Cube); cyl = Prim(PrimitiveType.Cylinder); sph = Prim(PrimitiveType.Sphere); cap = Prim(PrimitiveType.Capsule);
        }

        static Color32 T() { return new Color32(255, 255, 255, 255); }           // ulke rengi
        static Color32 F(float r, float g, float b) { return new Color32((byte)(r * 255), (byte)(g * 255), (byte)(b * 255), 0); }

        public static Mesh Soldier()
        {
            if (soldier != null) return soldier; Init();
            var b = new Builder();
            b.Add(cyl, new Vector3(-0.1f, 0.26f, 0), Vector3.zero, new Vector3(0.15f, 0.26f, 0.15f), F(0.22f, 0.24f, 0.18f));
            b.Add(cyl, new Vector3(0.1f, 0.26f, 0), Vector3.zero, new Vector3(0.15f, 0.26f, 0.15f), F(0.22f, 0.24f, 0.18f));
            b.Add(cube, new Vector3(0, 0.78f, 0), Vector3.zero, new Vector3(0.42f, 0.52f, 0.24f), T());
            b.Add(sph, new Vector3(0, 1.15f, 0), Vector3.zero, new Vector3(0.22f, 0.22f, 0.22f), F(0.85f, 0.68f, 0.52f));
            b.Add(sph, new Vector3(0, 1.22f, 0), Vector3.zero, new Vector3(0.28f, 0.17f, 0.28f), F(0.32f, 0.35f, 0.33f));
            b.Add(cube, new Vector3(-0.28f, 0.8f, 0.05f), new Vector3(30, 0, 0), new Vector3(0.1f, 0.42f, 0.1f), T());
            b.Add(cube, new Vector3(0.28f, 0.8f, 0.1f), new Vector3(60, 0, 0), new Vector3(0.1f, 0.42f, 0.1f), T());
            b.Add(cube, new Vector3(0.22f, 0.82f, 0.38f), Vector3.zero, new Vector3(0.06f, 0.07f, 0.8f), F(0.2f, 0.13f, 0.08f));
            return soldier = b.Build("Soldier");
        }

        public static Mesh Tank()
        {
            if (tank != null) return tank; Init();
            var b = new Builder();
            b.Add(cube, new Vector3(0, 0.36f, 0), Vector3.zero, new Vector3(1.2f, 0.34f, 2.0f), T());
            b.Add(cube, new Vector3(-0.72f, 0.3f, 0), Vector3.zero, new Vector3(0.3f, 0.42f, 2.3f), F(0.15f, 0.15f, 0.15f));
            b.Add(cube, new Vector3(0.72f, 0.3f, 0), Vector3.zero, new Vector3(0.3f, 0.42f, 2.3f), F(0.15f, 0.15f, 0.15f));
            b.Add(cyl, new Vector3(0, 0.68f, -0.1f), Vector3.zero, new Vector3(0.9f, 0.14f, 0.9f), T());
            b.Add(cube, new Vector3(0, 0.78f, -0.1f), Vector3.zero, new Vector3(0.3f, 0.1f, 0.3f), F(0.2f, 0.2f, 0.2f));
            b.Add(cyl, new Vector3(0, 0.7f, 1.0f), new Vector3(90, 0, 0), new Vector3(0.12f, 0.75f, 0.12f), F(0.18f, 0.18f, 0.18f));
            return tank = b.Build("Tank");
        }

        public static Mesh Plane()
        {
            if (plane != null) return plane; Init();
            var b = new Builder();
            b.Add(cap, Vector3.zero, new Vector3(90, 0, 0), new Vector3(0.32f, 0.95f, 0.32f), T());
            b.Add(cube, new Vector3(0, 0, 0.1f), Vector3.zero, new Vector3(2.6f, 0.06f, 0.55f), F(0.3f, 0.32f, 0.3f));
            b.Add(cube, new Vector3(0, 0.02f, -0.85f), Vector3.zero, new Vector3(1.0f, 0.05f, 0.3f), F(0.3f, 0.32f, 0.3f));
            b.Add(cube, new Vector3(0, 0.22f, -0.85f), Vector3.zero, new Vector3(0.05f, 0.42f, 0.32f), T());
            b.Add(sph, new Vector3(0, 0, 0.95f), Vector3.zero, new Vector3(0.3f, 0.3f, 0.3f), F(0.15f, 0.15f, 0.15f));
            b.Add(cube, new Vector3(0, 0.2f, 0.3f), Vector3.zero, new Vector3(0.22f, 0.16f, 0.4f), F(0.6f, 0.75f, 0.85f));
            return plane = b.Build("Plane");
        }

        public static Mesh Flag()
        {
            if (flag != null) return flag; Init();
            var b = new Builder();
            b.Add(cyl, new Vector3(0, 0.6f, 0), Vector3.zero, new Vector3(0.05f, 0.6f, 0.05f), F(0.8f, 0.8f, 0.8f));
            b.Add(cube, new Vector3(0.3f, 1.0f, 0), Vector3.zero, new Vector3(0.6f, 0.38f, 0.03f), T());
            b.Add(sph, new Vector3(0, 1.22f, 0), Vector3.zero, new Vector3(0.1f, 0.1f, 0.1f), F(0.9f, 0.75f, 0.2f));
            return flag = b.Build("Flag");
        }

        // buyuk sehirler icin bina kumeleri (dunya koordinatinda tek mesh)
        public static Mesh CityBlocks()
        {
            if (cityBlocks != null) return cityBlocks; Init();
            var b = new Builder();
            var rnd = new System.Random(5);
            for (int i = 1; i < Game.provs.Length; i++)
            {
                var p = Game.provs[i];
                foreach (var c in p.cities)
                {
                    if (c.vp < 6) continue;
                    var wp = MapData.PixelToWorld(c.x, c.y);
                    float y = MapData.SurfaceY(wp);
                    int count = Mathf.Clamp(c.vp / 3 + 2, 3, 9);
                    float spread = 0.25f + c.vp * 0.012f;
                    for (int k = 0; k < count; k++)
                    {
                        float h = 0.25f + (float)rnd.NextDouble() * (0.25f + c.vp * 0.02f);
                        float w = 0.16f + (float)rnd.NextDouble() * 0.14f;
                        var off = new Vector3(((float)rnd.NextDouble() - 0.5f) * spread * 2f, 0, ((float)rnd.NextDouble() - 0.5f) * spread * 2f);
                        float g = 0.55f + (float)rnd.NextDouble() * 0.25f;
                        b.Add(cube, new Vector3(wp.x, y + h * 0.5f, wp.z) + off, new Vector3(0, (float)rnd.NextDouble() * 90f, 0), new Vector3(w, h, w), F(g, g * 0.97f, g * 0.9f));
                    }
                }
            }
            return cityBlocks = b.Build("Cities");
        }

        public static Mesh CubeMesh() { Init(); return cube; }

        public static void Reset() { soldier = tank = plane = flag = cityBlocks = null; }
    }
}
