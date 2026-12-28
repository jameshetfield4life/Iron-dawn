using System.Collections.Generic;
using UnityEngine;

namespace IronDawn
{
    // savas izleri ve hava: patlama, duman, krater, yanan sehir, bombardiman ucagi, yagmur/kar
    public class Effects : MonoBehaviour
    {
        public static Effects I;

        class Raid { public Transform t; public Vector3 from, to; public float time; public bool dropped; public int prov; }
        class Crater { public Transform t; public float born, size; }

        class Convoy { public Transform t; public int from, to; public float k; }
        readonly Convoy[] convoys = new Convoy[5];

        ParticleSystem[] blasts, puffs, columns;
        ParticleSystem rain, snow;
        int bi, pi, ci;
        Material puffMat, craterMat;
        Mesh craterMesh;
        readonly List<Crater> craters = new List<Crater>();
        readonly List<Raid> raids = new List<Raid>();
        float nextScan, nextRaid;
        readonly System.Random rnd = new System.Random(3);

        static Gradient Grad(Color a, Color b, Color c, float alpha)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(a, 0f), new GradientColorKey(b, 0.3f), new GradientColorKey(c, 1f) },
                      new[] { new GradientAlphaKey(alpha, 0f), new GradientAlphaKey(alpha * 0.65f, 0.5f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        ParticleSystem Make(string name, bool loop, float life, float speed, float size, Gradient col, short burst, float rate, float radius, float gravity)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.duration = 1f; main.loop = loop; main.playOnAwake = false;
            main.startLifetime = life; main.startSpeed = speed; main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.3f);
            main.maxParticles = loop ? 300 : 40; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = gravity;
            var em = ps.emission; em.rateOverTime = rate;
            if (burst > 0) em.SetBursts(new[] { new ParticleSystem.Burst(0f, burst) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = radius;
            var c = ps.colorOverLifetime; c.enabled = true; c.color = col;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 1.6f));
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = puffMat;
            return ps;
        }

        public void Init()
        {
            I = this;
            puffMat = new Material(Shader.Find("IronDawn/Puff"));
            craterMat = new Material(Shader.Find("IronDawn/Fade"));
            var fire = Grad(new Color(1f, 0.82f, 0.35f), new Color(0.75f, 0.35f, 0.15f), new Color(0.25f, 0.24f, 0.23f), 0.95f);
            var dust = Grad(new Color(0.8f, 0.76f, 0.68f), new Color(0.6f, 0.58f, 0.54f), new Color(0.45f, 0.45f, 0.45f), 0.6f);
            var black = Grad(new Color(1f, 0.5f, 0.15f), new Color(0.22f, 0.2f, 0.19f), new Color(0.4f, 0.4f, 0.41f), 0.7f);
            blasts = new ParticleSystem[10]; puffs = new ParticleSystem[10]; columns = new ParticleSystem[8];
            for (int i = 0; i < blasts.Length; i++) blasts[i] = Make("blast", false, 0.9f, 1.3f, 0.7f, fire, 12, 0f, 0.15f, -0.02f);
            for (int i = 0; i < puffs.Length; i++) puffs[i] = Make("puff", false, 1.2f, 0.45f, 0.6f, dust, 5, 0f, 0.1f, -0.03f);
            for (int i = 0; i < columns.Length; i++) columns[i] = Make("column", true, 3.2f, 0.15f, 0.45f, black, 0, 4f, 0.15f, -0.04f);
            var drop = Grad(new Color(0.65f, 0.75f, 0.9f), new Color(0.6f, 0.7f, 0.85f), new Color(0.6f, 0.7f, 0.85f), 0.55f);
            var flake = Grad(Color.white, Color.white, Color.white, 0.85f);
            rain = Make("rain", true, 0.7f, 0f, 0.08f, drop, 0, 190f, 8f, 2.2f);
            snow = Make("snow", true, 2.5f, 0.15f, 0.14f, flake, 0, 70f, 8f, 0.07f);
            var rr = rain.GetComponent<ParticleSystemRenderer>(); rr.renderMode = ParticleSystemRenderMode.Stretch; rr.lengthScale = 5f;

            craterMesh = new Mesh { name = "Crater" };
            var v = new Vector3[9]; var col = new Color[9]; var tri = new int[24];
            col[0] = new Color(0.08f, 0.06f, 0.05f, 0.75f);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f, r = i % 2 == 0 ? 1f : 0.7f;
                v[i + 1] = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r); col[i + 1] = new Color(0.2f, 0.16f, 0.11f, 0f);
                tri[i * 3] = 0; tri[i * 3 + 1] = 1 + (i + 1) % 8; tri[i * 3 + 2] = 1 + i;
            }
            craterMesh.vertices = v; craterMesh.colors = col; craterMesh.triangles = tri; craterMesh.RecalculateBounds();

            Game.OnBattle += OnBattle;
            Game.OnStrike += OnStrike;
        }

        static bool Near(Vector3 p, float max)
        {
            var cam = MapCamera.I;
            return cam != null && cam.dist < max && (p - cam.target).magnitude < cam.dist * 1.1f;
        }

        static float Scale { get { return Mathf.Clamp(MapCamera.I.dist * 0.048f, 0.4f, 2.6f); } }

        static Vector3 Ground(Vector3 p) { float flat = Mathf.InverseLerp(28f, 55f, MapCamera.I.dist); p.y = Mathf.Lerp(MapData.SurfaceY(p), 0.1f, flat); return p; }

        Vector3 Jitter(Vector3 p, float r) { return p + new Vector3((float)rnd.NextDouble() * 2f - 1f, 0f, (float)rnd.NextDouble() * 2f - 1f) * r; }

        public void Smoke(Vector3 at, float size)
        {
            var ps = puffs[pi++ % puffs.Length];
            ps.transform.position = at; ps.transform.localScale = Vector3.one * Mathf.Max(0.3f, size);
            ps.Play();
        }

        void Explode(Vector3 at, float size)
        {
            var ps = blasts[bi++ % blasts.Length];
            ps.transform.position = at + Vector3.up * 0.2f * size; ps.transform.localScale = Vector3.one * size;
            ps.Play();
            AddCrater(at, 0.3f * size);
        }

        void AddCrater(Vector3 at, float size)
        {
            if (Quality.Level == 0 || !MapData.IsLand(MapData.ProvinceAtWorld(at))) return;
            Crater c;
            if (craters.Count < 40)
            {
                var go = new GameObject("crater"); go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = craterMesh;
                var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = craterMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                c = new Crater { t = go.transform }; craters.Add(c);
            }
            else { c = craters[ci++ % craters.Count]; }
            c.born = Time.time; c.size = size;
            c.t.position = Ground(at) + Vector3.up * 0.04f; c.t.localScale = Vector3.one * size;
            c.t.rotation = Quaternion.Euler(0f, (float)rnd.NextDouble() * 360f, 0f);
            c.t.gameObject.SetActive(true);
        }

        void OnBattle(int provId)
        {
            if (!Game.inGame || MapCamera.I == null) return;
            var p = Game.provs[provId];
            if (!Near(p.pos, 70f)) return;
            float s = Scale;
            var at = Ground(Jitter(p.pos, 1.6f * s));
            Explode(at, s * 0.8f);
            if (MapCamera.I.dist < 35f) Sfx.Play("cannon", 0.25f, 1.6f);
        }

        void OnStrike(int provId)
        {
            if (!Game.inGame || MapCamera.I == null || Time.time < nextRaid) return;
            var p = Game.provs[provId];
            if (!Near(p.pos, 70f)) return;
            nextRaid = Time.time + 0.7f;
            Raid r = null;
            foreach (var x in raids) if (!x.t.gameObject.activeSelf) { r = x; break; }
            if (r == null)
            {
                if (raids.Count >= 3) return;
                var go = new GameObject("raid"); go.transform.SetParent(transform, false);
                var mat = new Material(Shader.Find("IronDawn/Unit")); mat.SetColor("_Tint", new Color(0.4f, 0.43f, 0.36f));
                for (int k = 0; k < 3; k++)
                {
                    var pl = new GameObject("plane"); pl.transform.SetParent(go.transform, false);
                    pl.transform.localPosition = new Vector3(k == 0 ? 0f : (k == 1 ? -1.4f : 1.4f), 0f, k == 0 ? 0f : -1.2f);
                    pl.AddComponent<MeshFilter>().sharedMesh = ModelFactory.Load("plane");
                    var mr = pl.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                r = new Raid { t = go.transform }; raids.Add(r);
            }
            float s = Scale;
            float a = (float)rnd.NextDouble() * 6.28f;
            var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            r.from = p.pos - dir * 14f * s; r.to = p.pos + dir * 14f * s; r.time = 0f; r.dropped = false; r.prov = provId;
            r.t.localScale = Vector3.one * s * 0.36f;
            r.t.rotation = Quaternion.Euler(0f, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, 0f);
            r.t.position = r.from;
            r.t.gameObject.SetActive(true);
            Sfx.Play("plane", 0.4f, 2.5f);
        }

        void Scan()
        {
            var cam = MapCamera.I;
            int used = 0;
            if (cam.dist < 60f)
            {
                var burning = new HashSet<int>();
                for (int i = 1; i < Game.provs.Length; i++) if (Game.provs[i].damage > 0.15f && !Game.provs[i].IsSea) burning.Add(i);
                foreach (var d in Game.divisions) if (d.fighting && d.fightTarget > 0 && Game.provs[d.fightTarget].vp > 0 && !Game.provs[d.fightTarget].IsSea) burning.Add(d.fightTarget);
                foreach (int id in burning)
                {
                    var p = Game.provs[id];
                    if (used >= columns.Length || !Near(p.pos, 60f)) continue;
                    var ps = columns[used++];
                    var at = Ground(p.pos) + Vector3.up * 0.25f;
                    if ((ps.transform.position - at).magnitude > 0.1f) { ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); ps.transform.position = at; }
                    ps.transform.localScale = Vector3.one * Mathf.Clamp(Scale, 0.5f, 1.6f);
                    ps.Play();
                }
            }
            for (int i = used; i < columns.Length; i++) columns[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            // kamera altindaki eyaletin havasi
            int w = 0;
            int prov = MapData.ProvinceAtWorld(cam.target);
            if (cam.dist < 40f && prov > 0 && prov < Game.provs.Length && Quality.Level > 0) w = Sim.Weather(Game.provs[prov]);
            Sky(snow, w == 1); Sky(rain, w == 2);
        }

        void Sky(ParticleSystem ps, bool on)
        {
            if (!on) { ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); return; }
            var cam = MapCamera.I;
            ps.transform.position = cam.target + Vector3.up * cam.dist * 0.22f;
            ps.transform.localScale = Vector3.one * cam.dist / 16f;
            ps.Play();
        }

        // ambient ticaret konvoylari: kameraya yakin denizlerde bolgeden bolgeye seyreder
        void Convoys()
        {
            var cam = MapCamera.I;
            bool show = cam.dist < 55f && Quality.Level > 0;
            float s = Scale * 0.22f;
            for (int i = 0; i < convoys.Length; i++)
            {
                var c = convoys[i];
                if (c == null)
                {
                    var go = new GameObject("convoy"); go.transform.SetParent(transform, false);
                    var mat = new Material(Shader.Find("IronDawn/Unit")); mat.SetColor("_Tint", new Color(0.5f, 0.52f, 0.55f));
                    go.AddComponent<MeshFilter>().sharedMesh = ModelFactory.Load("transport");
                    var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    c = convoys[i] = new Convoy { t = go.transform };
                }
                bool ok = c.from > 0 && c.to > 0 && c.from < Game.provs.Length && c.to < Game.provs.Length;
                if (ok && !Near(c.t.position, 70f)) ok = false;
                if (!ok || c.k >= 1f)
                {
                    int start = ok ? c.to : SeaNear(cam.target, cam.dist * 0.7f);
                    int next = start > 0 ? NextSea(start) : 0;
                    c.from = start; c.to = next; c.k = 0f;
                    ok = next > 0;
                }
                if (c.t.gameObject.activeSelf != (show && ok)) c.t.gameObject.SetActive(show && ok);
                if (!ok) continue;
                Vector3 a = Game.provs[c.from].pos, b = Game.provs[c.to].pos;
                float len = Mathf.Max(0.5f, (b - a).magnitude);
                c.k += Time.deltaTime * 0.35f / len;
                var pos = Vector3.Lerp(a, b, c.k); pos.y = 0.1f;
                c.t.position = pos; c.t.localScale = Vector3.one * s;
                c.t.rotation = Quaternion.Euler(0f, Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg, Mathf.Sin(Time.time * 1.3f + i) * 3f);
            }
        }

        int SeaNear(Vector3 at, float r)
        {
            for (int tries = 0; tries < 8; tries++)
            {
                int id = MapData.ProvinceAtWorld(Jitter(at, r));
                if (id > 0 && id < Game.provs.Length && Game.provs[id].IsSea) return id;
            }
            return 0;
        }

        int NextSea(int from)
        {
            var nb = Game.provs[from].nb;
            if (nb.Length == 0) return 0;
            int start = rnd.Next(nb.Length);
            for (int i = 0; i < nb.Length; i++)
            {
                int j = nb[(start + i) % nb.Length];
                if (j <= 0 || j >= Game.provs.Length || !Game.provs[j].IsSea || Mathf.Abs(Game.provs[j].pos.x - Game.provs[from].pos.x) >= 60f) continue;
                // gemi karadan gecmesin
                bool dry = false;
                for (int k = 1; k < 8 && !dry; k++) dry = MapData.IsLand(MapData.ProvinceAtWorld(Vector3.Lerp(Game.provs[from].pos, Game.provs[j].pos, k / 8f)));
                if (!dry) return j;
            }
            return 0;
        }

        void Update()
        {
            if (!Game.inGame || MapCamera.I == null)
            {
                return;
            }
            float t = Time.time;
            Convoys();
            if (t >= nextScan) { nextScan = t + 1f; Scan(); }
            foreach (var c in craters)
            {
                if (!c.t.gameObject.activeSelf) continue;
                float age = t - c.born;
                if (age > 40f) c.t.gameObject.SetActive(false);
                else if (age > 30f) c.t.localScale = Vector3.one * (c.size * (40f - age) / 10f);
            }
            foreach (var r in raids)
            {
                if (!r.t.gameObject.activeSelf) continue;
                r.time += Time.deltaTime;
                float k = r.time / 3f, s = Scale;
                var p = Vector3.Lerp(r.from, r.to, k);
                p.y = (2.6f - Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI) * 1.1f) * s;
                r.t.position = p;
                if (!r.dropped && k > 0.5f)
                {
                    r.dropped = true;
                    var mid = Game.provs[r.prov].pos;
                    for (int i = 0; i < 3; i++) Explode(Ground(Jitter(mid, 1.1f * s)), s * 0.7f);
                    Sfx.Play("cannon", 0.4f, 0.8f);
                }
                if (k >= 1f) r.t.gameObject.SetActive(false);
            }
        }
    }
}
