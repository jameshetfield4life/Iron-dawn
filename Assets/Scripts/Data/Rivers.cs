using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace IronDawn
{
    // Tools/generate_rivers.py ciktisi: nehir cizgileri (harita pikseli) ve nehir gecisi sorgusu
    public static class Rivers
    {
        public class Line { public int cls; public Vector2[] pts; }
        static List<Line> lines;
        static readonly Dictionary<long, bool> crossing = new Dictionary<long, bool>();

        public static List<Line> All
        {
            get
            {
                if (lines != null) return lines;
                lines = new List<Line>();
                var ta = Resources.Load<TextAsset>("Data/rivers");
                if (ta == null) return lines;
                using (var br = new BinaryReader(new MemoryStream(ta.bytes)))
                {
                    int n = br.ReadInt32();
                    for (int i = 0; i < n; i++)
                    {
                        var l = new Line { cls = br.ReadByte(), pts = new Vector2[br.ReadUInt16()] };
                        for (int k = 0; k < l.pts.Length; k++) { float x = br.ReadUInt16(), y = br.ReadUInt16(); l.pts[k] = new Vector2(x, y); }
                        lines.Add(l);
                    }
                }
                return lines;
            }
        }

        static float Orient(float ax, float ay, float bx, float by, float cx, float cy) { return (bx - ax) * (cy - ay) - (by - ay) * (cx - ax); }

        // iki komsu eyalet merkezi arasinda buyuk/orta bir nehir var mi
        public static bool Crosses(Province a, Province b)
        {
            long key = a.id < b.id ? a.id * 100000L + b.id : b.id * 100000L + a.id;
            bool r;
            if (crossing.TryGetValue(key, out r)) return r;
            float x0 = Mathf.Min(a.cx, b.cx), x1 = Mathf.Max(a.cx, b.cx), y0 = Mathf.Min(a.cy, b.cy), y1 = Mathf.Max(a.cy, b.cy);
            if (x1 - x0 < 1500f)
                foreach (var l in All)
                {
                    if (l.cls > 1) continue; // yalnizca buyuk ve orta nehirler savasi etkiler
                    for (int k = 1; k < l.pts.Length && !r; k++)
                    {
                        Vector2 p = l.pts[k - 1], q = l.pts[k];
                        if (Mathf.Max(p.x, q.x) < x0 || Mathf.Min(p.x, q.x) > x1 || Mathf.Max(p.y, q.y) < y0 || Mathf.Min(p.y, q.y) > y1) continue;
                        r = Orient(a.cx, a.cy, b.cx, b.cy, p.x, p.y) * Orient(a.cx, a.cy, b.cx, b.cy, q.x, q.y) < 0f
                            && Orient(p.x, p.y, q.x, q.y, a.cx, a.cy) * Orient(p.x, p.y, q.x, q.y, b.cx, b.cy) < 0f;
                    }
                    if (r) break;
                }
            crossing[key] = r;
            return r;
        }
    }
}
