using System.IO;
using UnityEngine;

namespace IronDawn
{
    public static class MapData
    {
        public static MapMeta meta;
        public static int W, H, HW, HH;
        public static ushort[] ids;       // satir-major, y=0 kuzey
        public static byte[] heights;     // HW*HH, 4x dusuk cozunurluk
        public const float Scale = 0.1264f;  // piksel basina dunya birimi
        public const float HeightScale = 1.55f;
        public const float LandBase = 0.12f;

        static bool[] sea;
        public static bool IsSea(int id) { return sea != null && id > 0 && id < sea.Length && sea[id]; }
        public static bool IsLand(int id) { return id > 0 && !IsSea(id); }

        public static bool Loaded { get { return ids != null; } }

        public static void Load()
        {
            if (Loaded) return;
            TextAsset ta = Resources.Load<TextAsset>("Data/map");
            TextAsset js = Resources.Load<TextAsset>("Data/provinces");
            meta = JsonUtility.FromJson<MapMeta>(js.text);
            sea = new bool[1024];
            foreach (var p in meta.provinces) if (p.id > 0 && p.id < 1024 && p.terrain == (int)Terrain.Sea) sea[p.id] = true;
            using (var ms = new MemoryStream(ta.bytes))
            using (var br = new BinaryReader(ms))
            {
                br.ReadBytes(4);
                W = br.ReadInt32(); H = br.ReadInt32(); HW = br.ReadInt32(); HH = br.ReadInt32();
                int runs = br.ReadInt32();
                heights = br.ReadBytes(HW * HH);
                ids = new ushort[W * H];
                int p = 0;
                for (int i = 0; i < runs; i++)
                {
                    ushort v = br.ReadUInt16(); int l = br.ReadUInt16();
                    for (int k = 0; k < l && p < ids.Length; k++) ids[p++] = v;
                }
            }
        }

        public static Vector3 PixelToWorld(float x, float y)
        {
            return new Vector3((x - W * 0.5f) * Scale, 0f, (H * 0.5f - y) * Scale);
        }

        public static void WorldToPixel(Vector3 w, out float x, out float y)
        {
            x = w.x / Scale + W * 0.5f;
            y = H * 0.5f - w.z / Scale;
        }

        public static int ProvinceAtPixel(int x, int y)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return 0;
            return ids[y * W + x];
        }

        public static int ProvinceAtWorld(Vector3 w)
        {
            float x, y; WorldToPixel(w, out x, out y);
            return ProvinceAtPixel((int)x, (int)y);
        }

        public static float HeightAtPixel(float x, float y)
        {
            float fx = Mathf.Clamp(x / 4f - 0.5f, 0, HW - 1.001f);
            float fy = Mathf.Clamp(y / 4f - 0.5f, 0, HH - 1.001f);
            int x0 = (int)fx, y0 = (int)fy; float tx = fx - x0, ty = fy - y0;
            float a = heights[y0 * HW + x0], b = heights[y0 * HW + x0 + 1], c = heights[(y0 + 1) * HW + x0], d = heights[(y0 + 1) * HW + x0 + 1];
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty) / 255f;
        }

        // dunya sarmasi: dogu-bati kenarlari komsudur
        public static float WrapDx(float dx) { if (dx > W * 0.5f) dx -= W; else if (dx < -W * 0.5f) dx += W; return dx; }

        public static float SurfaceY(Vector3 w)
        {
            float x, y; WorldToPixel(w, out x, out y);
            if (!IsLand(ProvinceAtPixel((int)x, (int)y))) return 0f;
            return LandBase + HeightAtPixel(x, y) * HeightScale;
        }
    }
}
