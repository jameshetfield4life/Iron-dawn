using System;
using System.Collections.Generic;
using UnityEngine;

namespace IronDawn
{
    public static class Selection
    {
        public static int province;
        public static List<Division> units = new List<Division>();
        public static event Action Changed;
        public static void SelectProvince(int id) { province = id; foreach (var u in units) u.selected = false; units.Clear(); Fire(); }
        public static void SelectUnits(List<Division> l, int prov)
        {
            foreach (var u in units) u.selected = false;
            units = l; province = prov; foreach (var u in units) u.selected = true; Fire();
        }
        public static void Clear() { foreach (var u in units) u.selected = false; units.Clear(); province = 0; Fire(); }
        public static void Toggle(Division d) { d.selected = !d.selected; if (d.selected) units.Add(d); else units.Remove(d); Fire(); }
        public static void Fire() { if (Changed != null) Changed(); }
    }

    public class UnitVisuals : MonoBehaviour
    {
        public static UnitVisuals I;

        class View
        {
            public Division d; public GameObject root; public Transform[] bodies; public GameObject[] flashes; public float phase;
            public Vector3 pos; public float yawAngle; public bool rep;
            public MeshFilter[] filters; public bool atSea; public int alive; public float[] died;
        }

        Dictionary<int, View> views = new Dictionary<int, View>();
        Dictionary<string, Material> mats = new Dictionary<string, Material>();
        List<ParticleSystem> fx = new List<ParticleSystem>();
        int fxIdx;
        Material puffMat;
        bool resync = true;
        Transform holder;
        Mesh arrowMesh;
        List<Vector3> preview;
        // manga dizilisi (figur boyu birimi): x saga, z ileri
        static readonly Vector2[] InfForm = { new Vector2(0f, 0.95f), new Vector2(-0.68f, 0.55f), new Vector2(0.68f, 0.55f), new Vector2(-0.45f, -0.05f), new Vector2(0.55f, -0.05f) };
        static readonly Vector2[] TankForm = { new Vector2(0f, 1.6f), new Vector2(-1.25f, 0.35f), new Vector2(1.25f, 0.35f) };
        static readonly Vector2[] OneForm = { new Vector2(0f, 0.6f) };
        static Vector2[] Form(UnitType t) { return t == UnitType.Infantry ? InfForm : t == UnitType.Navy ? OneForm : TankForm; }
        float scale = 1f;

        void Awake() { I = this; }

        public void Init()
        {
            holder = new GameObject("Units").transform; holder.SetParent(transform, false);
            puffMat = new Material(Shader.Find("IronDawn/Puff"));
            for (int i = 0; i < 8; i++) fx.Add(MakeFx());
            Game.OnDivisionsChanged += () => resync = true;
            Game.OnDay += () => resync = true;
            Game.OnBattle += OnBattle;
            var lgo = new GameObject("Arrows"); lgo.transform.SetParent(transform, false);
            arrowMesh = new Mesh { name = "Arrows" };
            lgo.AddComponent<MeshFilter>().sharedMesh = arrowMesh;
            var ar = lgo.AddComponent<MeshRenderer>(); ar.sharedMaterial = new Material(Shader.Find("IronDawn/Arrow"));
            ar.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; ar.receiveShadows = false;
            Selection.Changed += () => resync = true;
        }

        public void Preview(List<Vector3> pts) { preview = pts; }

        public void Clear()
        {
            foreach (var v in views.Values) if (v.root != null) Destroy(v.root);
            views.Clear(); resync = true;
        }

        ParticleSystem MakeFx()
        {
            var go = new GameObject("fx"); go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.duration = 1f; main.loop = false; main.playOnAwake = false;
            main.startLifetime = 1.4f; main.startSpeed = 1.6f; main.startSize = new ParticleSystem.MinMaxCurve(0.9f, 1.8f);
            main.startColor = new Color(0.55f, 0.5f, 0.45f, 0.85f); main.maxParticles = 40; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.05f;
            var em = ps.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 7) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.5f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.8f, 0.4f), 0f), new GradientColorKey(new Color(0.5f, 0.48f, 0.45f), 0.35f), new GradientColorKey(new Color(0.35f, 0.35f, 0.35f), 1f) },
                      new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.6f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.4f, 1f, 1.7f));
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = puffMat;
            return ps;
        }

        void OnBattle(int provId)
        {
            if (MapCamera.I == null || MapCamera.I.dist > 70f) return;
            var p = Game.provs[provId];
            var ps = fx[fxIdx++ % fx.Count];
            Vector3 pos = p.pos + new Vector3(UnityEngine.Random.Range(-1.2f, 1.2f), 0.6f, UnityEngine.Random.Range(-1.2f, 1.2f)) * scale;
            ps.transform.position = pos; ps.transform.localScale = Vector3.one * Mathf.Max(0.8f, scale);
            ps.Play();
        }

        Material MatFor(string tag)
        {
            Material m;
            if (!mats.TryGetValue(tag, out m))
            {
                m = new Material(Shader.Find("IronDawn/Unit")); m.enableInstancing = true;
                var c = Game.C(tag); m.SetColor("_Tint", c != null ? Color.Lerp(c.color, new Color(0.35f, 0.38f, 0.32f), 0.35f) : Color.gray);
                mats[tag] = m;
            }
            return m;
        }

        Material flashMat;
        Material FlashMat()
        {
            if (flashMat == null) { flashMat = new Material(Shader.Find("IronDawn/Unit")); flashMat.SetColor("_Tint", new Color(1f, 0.85f, 0.25f)); }
            return flashMat;
        }

        public void ResetMats() { mats.Clear(); }

        Dictionary<string, Material> flagMats = new Dictionary<string, Material>();
        Material FlagMat(string tag)
        {
            Material m;
            if (!flagMats.TryGetValue(tag, out m))
            {
                m = new Material(Shader.Find("IronDawn/Flag")); m.mainTexture = Flags.Get(tag);
                flagMats[tag] = m;
            }
            return m;
        }

        static void AddPart(Transform parent, Mesh mesh, Material mat)
        {
            var go = new GameObject("p"); go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }

        static Mesh FigureMesh(Division d, int i)
        {
            switch (d.type)
            {
                case UnitType.Infantry: return i == 4 ? ModelFactory.Load("cannon") : ModelFactory.Soldier(d.owner);
                case UnitType.Armor: return ModelFactory.Tank();
                case UnitType.Navy: return ModelFactory.Warship();
                default: return ModelFactory.Plane();
            }
        }

        // gucu azalan tumen figur kaybeder
        static int Alive(Division d, int max) { return Mathf.Clamp(Mathf.CeilToInt(d.strength / 100f * max), 1, max); }

        View Create(Division d)
        {
            var v = new View { d = d, phase = UnityEngine.Random.value * 6.28f };
            v.root = new GameObject("Div" + d.id); v.root.transform.SetParent(holder, false);
            int n = Form(d.type).Length;
            v.bodies = new Transform[n]; v.flashes = new GameObject[n]; v.filters = new MeshFilter[n]; v.died = new float[n];
            v.alive = Alive(d, n);
            var mat = MatFor(d.owner);
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("m"); go.transform.SetParent(v.root.transform, false);
                v.filters[i] = go.AddComponent<MeshFilter>(); v.filters[i].sharedMesh = FigureMesh(d, i);
                var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                v.bodies[i] = go.transform;
                go.SetActive(i < v.alive);
                var fl = new GameObject("flash"); fl.transform.SetParent(go.transform, false);
                fl.transform.localPosition = d.type == UnitType.Infantry ? (i == 4 ? new Vector3(0f, 0.57f, 0.85f) : new Vector3(-0.17f, 0.91f, 1.0f)) : (d.type == UnitType.Armor ? new Vector3(0, 0.91f, 1.9f) : new Vector3(0, 0.5f, 1.6f));
                fl.transform.localScale = Vector3.one * 0.25f;
                fl.AddComponent<MeshFilter>().sharedMesh = ModelFactory.CubeMesh();
                var fr2 = fl.AddComponent<MeshRenderer>(); fr2.sharedMaterial = FlashMat(); fr2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                fl.SetActive(false);
                v.flashes[i] = fl;
            }
            return v;
        }

        public static float RepScore(Division d)
        {
            return (d.selected ? 1000f : 0f) + (d.fighting ? 500f : 0f) + (d.path.Count > 0 ? 250f : 0f) + (d.type == UnitType.Armor ? 20f : 0f);
        }

        // birligin haritadaki konumu (yoldaysa iki bolge arasinda)
        public static Vector3 WorldPos(Division d)
        {
            var p = Game.provs[d.prov];
            Vector3 pos = p.pos;
            if (d.path.Count > 0)
            {
                var q = Game.provs[d.path[0]];
                // dunya kenarindan gecislerde haritayi boydan boya katetme
                if (Mathf.Abs(q.pos.x - p.pos.x) < MapData.W * MapData.Scale * 0.5f) pos = Vector3.Lerp(p.pos, q.pos, Mathf.Clamp01(d.fighting ? 0.4f : d.prog));
            }
            float flat = Mathf.InverseLerp(28f, 55f, MapCamera.I.dist);
            pos.y = Mathf.Lerp(pos.y, Mathf.Min(pos.y, 0.1f), flat);
            return pos;
        }

        void Sync()
        {
            resync = false;
            var alive = new HashSet<int>();
            foreach (var d in Game.divisions) alive.Add(d.id);
            var rem = new List<int>();
            foreach (var kv in views) if (!alive.Contains(kv.Key)) rem.Add(kv.Key);
            foreach (var id in rem) { Destroy(views[id].root); views.Remove(id); }
        }

        void LateUpdate()
        {
            if (!Game.inGame || MapCamera.I == null || HUD.I == null) return;
            if (resync) Sync();
            float dist = MapCamera.I.dist;
            // HoI4 gibi: asker ekranda hep ayni boyda, sayaci ayaklarinin altinda
            scale = Mathf.Clamp(dist * 0.048f, 0.4f, 3.6f);
            float t = Time.time;
            var models = HUD.I.models;
            foreach (var d in Game.divisions)
                if (models.ContainsKey(d.id) && !views.ContainsKey(d.id)) views[d.id] = Create(d);
            float camPitch = MapCamera.I.cam.transform.eulerAngles.x;
            var lean = Quaternion.Euler(Mathf.Max(0f, camPitch - 38f), 0f, 0f); // tepeden bakista figur kameraya yatar
            foreach (var v in views.Values)
            {
                var d = v.d; var p = Game.provs[d.prov];
                Vector3 ground;
                bool vis = models.TryGetValue(d.id, out ground);
                if (v.root.activeSelf != vis) v.root.SetActive(vis);
                if (!vis) continue;
                float flat = Mathf.InverseLerp(28f, 55f, dist);
                ground.y = p.IsSea ? 0.1f : Mathf.Lerp(MapData.SurfaceY(ground), 0.1f, flat) + 0.05f;
                bool atSea = p.IsSea && d.type != UnitType.Navy && d.type != UnitType.Air;
                if (atSea != v.atSea)
                {
                    // denizdeki kara birligi nakliye gemisine biner
                    v.atSea = atSea;
                    v.filters[0].sharedMesh = atSea ? ModelFactory.Transport() : FigureMesh(d, 0);
                }
                var form = atSea ? OneForm : Form(d.type);
                float size = atSea || d.type == UnitType.Navy ? 0.55f : d.type == UnitType.Infantry ? 0.62f : d.type == UnitType.Armor ? 0.36f : 0.34f;
                float u = scale * size;
                v.root.transform.position = ground;
                v.root.transform.localScale = Vector3.one * u;
                bool moving = d.path.Count > 0 && !d.fighting;
                v.yawAngle = d.type == UnitType.Infantry ? 160f : 125f;
                if (d.path.Count > 0)
                {
                    Vector3 dir = Game.provs[d.path[0]].pos - p.pos;
                    v.yawAngle = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                }
                int want = atSea ? 1 : Alive(d, form.Length);
                if (want < v.alive) for (int i = want; i < v.alive; i++) v.died[i] = t;
                else if (want > v.alive) for (int i = v.alive; i < want; i++) v.died[i] = 0f;
                v.alive = want;
                for (int i = 0; i < v.bodies.Length; i++)
                {
                    var b = v.bodies[i];
                    bool living = i < v.alive;
                    float fall = living || v.died[i] <= 0f || atSea ? -1f : t - v.died[i];
                    bool show = i < form.Length && (living || (fall >= 0f && fall < 1.6f));
                    if (b.gameObject.activeSelf != show) b.gameObject.SetActive(show);
                    if (!show) continue;
                    float ph = v.phase + i * 1.7f;
                    float bob = 0f, roll = 0f, pitch = 0f;
                    if (atSea || d.type == UnitType.Navy) { bob = Mathf.Sin(t * 1.6f + ph) * 0.07f; roll = Mathf.Sin(t * 1.2f + ph) * 3f; }
                    else if (d.type == UnitType.Air) { bob = 1f + Mathf.Sin(t * 2f + ph) * 0.2f; roll = Mathf.Sin(t * 1.4f + ph) * 10f; }
                    else if (moving && d.type == UnitType.Infantry && i != 4) { bob = Mathf.Abs(Mathf.Sin(t * 8f + ph)) * 0.16f; roll = Mathf.Sin(t * 8f + ph) * 7f; pitch = 8f; }
                    else if (moving) bob = Mathf.Abs(Mathf.Sin(t * 14f + ph)) * 0.04f;
                    else if (d.type == UnitType.Infantry && i != 4) bob = Mathf.Sin(t * 2.2f + ph) * 0.02f;
                    bool shoot = living && !atSea && d.fighting && d.type != UnitType.Air && Mathf.Repeat(t * (i == 4 ? 0.9f : 2.4f) + ph * 0.37f, 1f) < 0.14f;
                    var yaw = Quaternion.Euler(0, v.yawAngle, 0);
                    Vector3 pos = new Vector3(form[i].x, bob + 0.35f, form[i].y);
                    if (shoot) pos -= yaw * Vector3.forward * 0.1f; // geri tepme
                    if (fall >= 0f) { pitch = -88f * Mathf.Clamp01(fall / 0.5f); pos.y = 0.35f - Mathf.Max(0f, fall - 1f) * 0.6f; }
                    b.localPosition = pos;
                    b.localRotation = lean * yaw * Quaternion.Euler(pitch, 0f, roll);
                    if (v.flashes[i].activeSelf != shoot) v.flashes[i].SetActive(shoot);
                }
            }
            UpdateArrows();
        }

        readonly HashSet<long> drawn = new HashSet<long>();

        // secili birliklerin yolu, taarruz oklari ve cizim onizlemesi
        void UpdateArrows()
        {
            var b = new Ribbon.Builder();
            float dist = MapCamera.I.dist;
            float w = Mathf.Clamp(dist * 0.014f, 0.16f, 1.5f);
            drawn.Clear();
            foreach (var d in Selection.units)
            {
                if (d.path.Count == 0 || drawn.Count >= 14 || !drawn.Add(d.prov * 100000L + d.path[d.path.Count - 1])) continue;
                var pts = new List<Vector3> { Lift(WorldPos(d)) };
                foreach (int id in d.path) pts.Add(Lift(Game.provs[id].pos));
                bool attack = Game.AtWar(d.owner, Game.provs[d.path[d.path.Count - 1]].controller);
                b.Arrow(Ribbon.Smooth(pts, 6), w, attack ? new Color(0.9f, 0.24f, 0.18f, 0.88f) : new Color(0.24f, 0.62f, 0.95f, 0.85f));
            }
            foreach (var g in Game.groups)
            {
                if (g.target <= 0) continue;
                var mem = Command.Members(g);
                if (mem.Count == 0) continue;
                Vector3 c = Vector3.zero; foreach (var d in mem) c += Game.provs[d.prov].pos; c *= 1f / mem.Count;
                Vector3 to = Game.provs[g.target].pos, mid = (c + to) * 0.5f, side = new Vector3(to.z - c.z, 0f, c.x - to.x);
                b.Arrow(Ribbon.Smooth(new List<Vector3> { Lift(c), Lift(mid + side * 0.12f), Lift(to) }, 12), w * 2.2f, g.attack ? new Color(0.85f, 0.2f, 0.15f, 0.62f) : new Color(0.95f, 0.65f, 0.2f, 0.55f));
            }
            if (preview != null) b.Arrow(new List<Vector3> { Lift(preview[0]), Lift(Vector3.Lerp(preview[0], preview[1], 0.5f)), Lift(preview[1]) }, w * 2f, new Color(1f, 0.55f, 0.2f, 0.8f));
            b.Apply(arrowMesh);
        }

        static Vector3 Lift(Vector3 p) { p.y = Mathf.Max(p.y, 0.1f) + 0.3f; return p; }

        // ekran konumundan o eyaletteki bir birlik yigini bayrak noktasi icin
        public Vector3 StackAnchor(int provId) { return Game.provs[provId].pos + Vector3.up * 1.6f * scale; }
    }
}
