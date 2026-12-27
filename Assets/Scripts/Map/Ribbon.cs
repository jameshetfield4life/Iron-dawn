using System.Collections.Generic;
using UnityEngine;

namespace IronDawn
{
    // yumusak egrili serit mesh'leri: nehirler ve hareket/taarruz oklari
    public static class Ribbon
    {
        public static List<Vector3> Smooth(List<Vector3> p, int sub)
        {
            var o = new List<Vector3>();
            if (p.Count < 3) { o.AddRange(p); return o; }
            for (int i = 0; i < p.Count - 1; i++)
            {
                Vector3 a = p[Mathf.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Mathf.Min(p.Count - 1, i + 2)];
                for (int k = 0; k < sub; k++)
                {
                    float t = k / (float)sub, t2 = t * t, t3 = t2 * t;
                    o.Add(0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t2 + (3f * b - a - 3f * c + d) * t3));
                }
            }
            o.Add(p[p.Count - 1]);
            return o;
        }

        static Vector3 Side(List<Vector3> p, int i)
        {
            Vector3 dir = p[Mathf.Min(p.Count - 1, i + 1)] - p[Mathf.Max(0, i - 1)];
            var s = new Vector3(dir.z, 0f, -dir.x);
            float m = Mathf.Sqrt(s.x * s.x + s.z * s.z);
            return m > 1e-5f ? s * (1f / m) : new Vector3(1f, 0f, 0f);
        }

        public class Builder
        {
            readonly List<Vector3> v = new List<Vector3>(); readonly List<Vector2> uv = new List<Vector2>();
            readonly List<Color> col = new List<Color>(); readonly List<int> tri = new List<int>();
            public int Count { get { return v.Count; } }

            void Pair(Vector3 p, Vector3 side, float half, float u, Color c)
            {
                v.Add(p - side * half); uv.Add(new Vector2(u, -1f)); col.Add(c);
                v.Add(p + side * half); uv.Add(new Vector2(u, 1f)); col.Add(c);
            }

            void Quad(int a) { tri.Add(a); tri.Add(a + 2); tri.Add(a + 1); tri.Add(a + 1); tri.Add(a + 2); tri.Add(a + 3); }

            // taper: basta incelen (kaynak) nehirler icin
            public void Strip(List<Vector3> p, float width, Color c, bool taper = false)
            {
                if (p.Count < 2) return;
                float u = 0f; int start = v.Count;
                for (int i = 0; i < p.Count; i++)
                {
                    if (i > 0) u += Vector3.Distance(p[i - 1], p[i]) / Mathf.Max(0.01f, width);
                    float w = width * (taper ? Mathf.Lerp(0.45f, 1f, i / (float)(p.Count - 1)) : 1f);
                    Pair(p[i], Side(p, i), w * 0.5f, u, c);
                }
                for (int i = 0; i < p.Count - 1; i++) Quad(start + i * 2);
            }

            public void Arrow(List<Vector3> pts, float width, Color c)
            {
                if (pts.Count < 2) return;
                // ucta ok basi icin pay birak
                var p = new List<Vector3>(pts);
                float head = width * 2.1f, cut = head;
                Vector3 tip = p[p.Count - 1];
                while (p.Count > 2 && Vector3.Distance(p[p.Count - 1], tip) < cut) p.RemoveAt(p.Count - 1);
                Vector3 last = p[p.Count - 1], dir = tip - (Vector3.Distance(last, tip) > 0.01f ? last : p[p.Count - 2]);
                float len = dir.magnitude; if (len < 0.01f) return;
                dir *= 1f / len;
                head = Mathf.Min(head, len);
                Vector3 neck = tip - dir * head;
                if (p.Count == 2) p[1] = neck; else p.Add(neck);
                Strip(p, width, c);
                var side = new Vector3(dir.z, 0f, -dir.x);
                int s = v.Count;
                v.Add(neck - side * width * 1.15f); uv.Add(new Vector2(-1f, -0.95f)); col.Add(c);
                v.Add(neck + side * width * 1.15f); uv.Add(new Vector2(-1f, 0.95f)); col.Add(c);
                v.Add(tip); uv.Add(new Vector2(-1f, 0f)); col.Add(c);
                tri.Add(s); tri.Add(s + 2); tri.Add(s + 1);
            }

            public void Apply(Mesh m)
            {
                m.Clear();
                if (v.Count == 0) return;
                m.vertices = v.ToArray(); m.uv = uv.ToArray(); m.colors = col.ToArray(); m.triangles = tri.ToArray();
                m.RecalculateBounds();
            }
        }
    }
}
