using System.Collections.Generic;
using UnityEngine;

namespace IronDawn
{
    // HoI4 gibi ulke adlari: en buyuk toprak parcasi boyunca kivrilan, sinirlarin icinde kalan yazi
    public class CountryLabels : MonoBehaviour
    {
        class Label { public GameObject go; public Material mat; public float height; public Vector3 centre; }

        const int FontSize = 72;
        Font font;
        readonly List<Label> labels = new List<Label>();
        Shader shader;
        int signature, frameCheck;
        bool stale = true;

        public void Init()
        {
            font = Resources.Load<Font>("Fonts/CinzelBold");
            if (font == null) font = UIKit.font;
            shader = Shader.Find("IronDawn/Label");
            Font.textureRebuilt += f => { if (f == font) stale = true; };
        }

        int Signature()
        {
            int h = Game.provs.Length;
            for (int i = 1; i < Game.provs.Length; i++) { var o = Game.provs[i].owner; h = h * 31 + (o == null ? 0 : o.GetHashCode()); }
            return h;
        }

        void Update()
        {
            if (!Game.inGame || MapCamera.I == null || font == null || Game.provs == null)
            {
                foreach (var l in labels) l.go.SetActive(false);
                return;
            }
            if (--frameCheck <= 0)
            {
                frameCheck = 90;
                int s = Signature();
                if (s != signature) { signature = s; stale = true; }
            }
            if (stale) { stale = false; Rebuild(); }
            float dist = MapCamera.I.dist;
            float fade = Mathf.InverseLerp(26f, 40f, dist);
            foreach (var l in labels)
            {
                // ekranda cok kucuk kalacak yazi gosterilmez
                float a = fade * Mathf.InverseLerp(0.008f, 0.014f, l.height / dist) * 0.92f;
                bool on = a > 0.02f;
                if (l.go.activeSelf != on) l.go.SetActive(on);
                if (on) l.mat.SetFloat("_Alpha", a);
            }
        }

        static string Upper(string s) { return s.Replace("i", "İ").Replace("ı", "I").ToUpperInvariant(); }

        void Rebuild()
        {
            foreach (var l in labels) { Destroy(l.go); Destroy(l.mat); }
            labels.Clear();
            int n = Game.provs.Length;
            // her ulkenin en buyuk baglantili parcasi
            var comp = new int[n];
            var best = new Dictionary<string, KeyValuePair<int, float>>();
            var stack = new Stack<int>();
            int next = 0;
            for (int i = 1; i < n; i++)
            {
                var p = Game.provs[i];
                if (comp[i] != 0 || p.IsSea || string.IsNullOrEmpty(p.owner)) continue;
                int id = ++next; float area = 0f;
                comp[i] = id; stack.Push(i);
                while (stack.Count > 0)
                {
                    var q = Game.provs[stack.Pop()];
                    area += q.area;
                    foreach (int j in q.nb)
                        if (j > 0 && j < n && comp[j] == 0 && !Game.provs[j].IsSea && Game.provs[j].owner == p.owner) { comp[j] = id; stack.Push(j); }
                }
                KeyValuePair<int, float> b;
                if (!best.TryGetValue(p.owner, out b) || area > b.Value) best[p.owner] = new KeyValuePair<int, float>(id, area);
            }
            // somurgesi anavatandan buyuk olanlarda (Fransa, Ingiltere) ad hem baskentte hem somurgede
            var areaOf = new float[next + 1];
            for (int i = 1; i < n; i++) if (comp[i] > 0) areaOf[comp[i]] += Game.provs[i].area;
            var chosen = new List<KeyValuePair<string, int>>();
            foreach (var kv in best)
            {
                var c = Game.C(kv.Key);
                int home = c != null && c.capital > 0 && c.capital < n && Game.provs[c.capital].owner == kv.Key ? comp[c.capital] : 0;
                if (home == 0 || areaOf[home] < kv.Value.Value * 0.04f) chosen.Add(new KeyValuePair<string, int>(kv.Key, kv.Value.Key));
                else
                {
                    chosen.Add(new KeyValuePair<string, int>(kv.Key, home));
                    if (home != kv.Value.Key && kv.Value.Value > areaOf[home] * 3f) chosen.Add(new KeyValuePair<string, int>(kv.Key, kv.Value.Key));
                }
            }
            var samples = new Dictionary<int, List<Vector2>>();
            foreach (var kv in chosen) samples[kv.Value] = new List<Vector2>();
            const int step = 10;
            for (int y = step / 2; y < MapData.H; y += step)
                for (int x = step / 2; x < MapData.W; x += step)
                {
                    int id = MapData.ids[y * MapData.W + x];
                    if (id <= 0 || id >= n) continue;
                    List<Vector2> l;
                    if (comp[id] != 0 && samples.TryGetValue(comp[id], out l)) { var w = MapData.PixelToWorld(x, y); l.Add(new Vector2(w.x, w.z)); }
                }
            var texts = new Dictionary<string, string>();
            foreach (var kv in best) { var c = Game.C(kv.Key); if (c != null && c.alive) { texts[kv.Key] = Upper(c.name); font.RequestCharactersInTexture(texts[kv.Key], FontSize); } }
            stale = false;
            foreach (var kv in chosen)
            {
                string s;
                if (texts.TryGetValue(kv.Key, out s)) Make(s, kv.Value, samples[kv.Value], comp);
            }
        }

        bool Inside(Vector2 p, int id, int[] comp)
        {
            int prov = MapData.ProvinceAtWorld(new Vector3(p.x, 0f, p.y));
            return prov > 0 && prov < comp.Length && comp[prov] == id;
        }

        void Make(string text, int id, List<Vector2> pts, int[] comp)
        {
            if (pts.Count < 6) return;
            var mean = Vector2.zero; foreach (var p in pts) mean += p; mean *= 1f / pts.Count;
            float xx = 0f, yy = 0f, xy = 0f;
            foreach (var p in pts) { float dx = p.x - mean.x, dy = p.y - mean.y; xx += dx * dx; yy += dy * dy; xy += dx * dy; }
            // ana eksen; okunabilir kalsin diye en fazla 50 derece egik
            float ang = Mathf.Clamp(0.5f * Mathf.Atan2(2f * xy, xx - yy), -0.87f, 0.87f);
            // yuvarlak ulkelerde eksen belirsizdir: yazi duz durur
            float spread = Mathf.Sqrt((xx - yy) * (xx - yy) + 4f * xy * xy), major = (xx + yy + spread) * 0.5f, minor = (xx + yy - spread) * 0.5f;
            if (major < minor * 1.8f) ang = 0f;
            var ax = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)); var up = new Vector2(-ax.y, ax.x);
            var us = new List<float>(pts.Count);
            foreach (var p in pts) us.Add(Vector2.Dot(p - mean, ax));
            us.Sort();
            float u0 = us[(int)(us.Count * 0.06f)], u1 = us[(int)(us.Count * 0.94f)];
            float half = Mathf.Max(0.3f, (u1 - u0) * 0.5f), um = (u0 + u1) * 0.5f;
            // v = a*t^2 + b*t + c egrisi (t: -1..1), en kucuk kareler
            double s0 = 0, s1 = 0, s2 = 0, s3 = 0, s4 = 0, r0 = 0, r1 = 0, r2 = 0;
            foreach (var p in pts)
            {
                double t = (Vector2.Dot(p - mean, ax) - um) / half, v = Vector2.Dot(p - mean, up), t2 = t * t;
                s0 += 1; s1 += t; s2 += t2; s3 += t2 * t; s4 += t2 * t2; r0 += v; r1 += v * t; r2 += v * t2;
            }
            double det = s4 * (s2 * s0 - s1 * s1) - s3 * (s3 * s0 - s1 * s2) + s2 * (s3 * s1 - s2 * s2);
            float a = 0f, b = 0f, c = 0f;
            if (System.Math.Abs(det) > 1e-6)
            {
                a = (float)((r2 * (s2 * s0 - s1 * s1) - s3 * (r1 * s0 - s1 * r0) + s2 * (r1 * s1 - s2 * r0)) / det);
                b = (float)((s4 * (r1 * s0 - r0 * s1) - r2 * (s3 * s0 - s1 * s2) + s2 * (s3 * r0 - r1 * s2)) / det);
                c = (float)((s4 * (s2 * r0 - s1 * r1) - s3 * (s3 * r0 - r1 * s2) + r2 * (s3 * s1 - s2 * s2)) / det);
            }
            a = Mathf.Clamp(a, -half * 0.22f, half * 0.22f); b = Mathf.Clamp(b, -half * 0.25f, half * 0.25f);
            System.Func<float, Vector2> curve = t => mean + ax * (um + t * half) + up * (a * t * t + b * t + c);
            // uclar sinir disina tasiyorsa kisalt
            float t0 = -1f, t1 = 1f;
            for (int k = 0; k < 14 && !Inside(curve(t0), id, comp); k++) t0 += 0.06f;
            for (int k = 0; k < 14 && !Inside(curve(t1), id, comp); k++) t1 -= 0.06f;
            float resid = 0f;
            foreach (var p in pts) { float t = (Vector2.Dot(p - mean, ax) - um) / half; float d = Vector2.Dot(p - mean, up) - (a * t * t + b * t + c); resid += d * d; }
            float thick = Mathf.Sqrt(resid / pts.Count) * 3f;
            float len = (t1 - t0) * half;
            float h = Mathf.Min(len / (text.Length * 0.9f), thick * 0.42f);
            h = Mathf.Clamp(h, 0.25f, 14f);
            float spacing = Mathf.Min(len / Mathf.Max(1, text.Length), h * 1.7f);
            float scale = h / (FontSize * 0.7f);
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            float mid = (t0 + t1) * 0.5f;
            for (int i = 0; i < text.Length; i++)
            {
                CharacterInfo ci;
                if (text[i] == ' ' || !font.GetCharacterInfo(text[i], out ci, FontSize)) continue;
                float t = mid + (i - (text.Length - 1) * 0.5f) * spacing / half;
                var at = curve(t);
                var dir = (curve(t + 0.02f) - curve(t - 0.02f)).normalized;
                var side = new Vector2(-dir.y, dir.x);
                float w = (ci.maxX - ci.minX) * scale, y0 = ci.minY * scale - h * 0.5f, y1 = ci.maxY * scale - h * 0.5f;
                int o = verts.Count;
                Vector2 bl = at - dir * (w * 0.5f) + side * y0, br = at + dir * (w * 0.5f) + side * y0;
                Vector2 tl = at - dir * (w * 0.5f) + side * y1, tr = at + dir * (w * 0.5f) + side * y1;
                foreach (var q in new[] { bl, br, tl, tr }) verts.Add(new Vector3(q.x, 0.35f, q.y));
                uvs.Add(ci.uvBottomLeft); uvs.Add(ci.uvBottomRight); uvs.Add(ci.uvTopLeft); uvs.Add(ci.uvTopRight);
                tris.Add(o); tris.Add(o + 2); tris.Add(o + 1); tris.Add(o + 1); tris.Add(o + 2); tris.Add(o + 3);
            }
            if (verts.Count == 0) return;
            var m = new Mesh { name = "Label" };
            m.vertices = verts.ToArray(); m.uv = uvs.ToArray(); m.triangles = tris.ToArray(); m.RecalculateBounds();
            var go = new GameObject("name"); go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mat = new Material(shader); mat.mainTexture = font.material.mainTexture;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            labels.Add(new Label { go = go, mat = mat, height = h });
        }
    }
}
