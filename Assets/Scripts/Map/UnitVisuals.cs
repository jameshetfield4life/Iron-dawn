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
            public MeshFilter[] filters; public Transform flag; public bool atSea;
        }

        Dictionary<int, View> views = new Dictionary<int, View>();
        Dictionary<string, Material> mats = new Dictionary<string, Material>();
        List<ParticleSystem> fx = new List<ParticleSystem>();
        int fxIdx;
        Material puffMat;
        bool resync = true;
        Transform holder;
        LineRenderer pathLine;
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
            var lgo = new GameObject("PathLine"); lgo.transform.SetParent(transform, false);
            pathLine = lgo.AddComponent<LineRenderer>();
            pathLine.material = new Material(Shader.Find("IronDawn/Line"));
            pathLine.widthMultiplier = 0.25f; pathLine.positionCount = 0; pathLine.numCapVertices = 4;
            pathLine.startColor = pathLine.endColor = new Color(1f, 0.85f, 0.3f, 0.9f);
            Selection.Changed += () => resync = true;
        }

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

        View Create(Division d)
        {
            var v = new View { d = d, phase = UnityEngine.Random.value * 6.28f };
            v.root = new GameObject("Div" + d.id); v.root.transform.SetParent(holder, false);
            Mesh mesh; int n = 1; // eyalet basina tek model: ust uste binme olmaz
            
            switch (d.type) { case UnitType.Infantry: mesh = ModelFactory.Soldier(d.owner); break; case UnitType.Armor: mesh = ModelFactory.Tank(); break; case UnitType.Navy: mesh = ModelFactory.Warship(); break; default: mesh = ModelFactory.Plane(); break; }
            v.bodies = new Transform[n]; v.flashes = new GameObject[n]; v.filters = new MeshFilter[n];
            var mat = MatFor(d.owner);
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("m"); go.transform.SetParent(v.root.transform, false);
                v.filters[i] = go.AddComponent<MeshFilter>(); v.filters[i].sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                v.bodies[i] = go.transform;
                var fl = new GameObject("flash"); fl.transform.SetParent(go.transform, false);
                fl.transform.localPosition = d.type == UnitType.Infantry ? new Vector3(-0.17f, 0.91f, 1.0f) : (d.type == UnitType.Armor ? new Vector3(0, 0.91f, 1.9f) : new Vector3(0, 0.5f, 1.6f));
                fl.transform.localScale = Vector3.one * 0.25f;
                fl.AddComponent<MeshFilter>().sharedMesh = ModelFactory.CubeMesh();
                var fr2 = fl.AddComponent<MeshRenderer>(); fr2.sharedMaterial = FlashMat(); fr2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                fl.SetActive(false);
                v.flashes[i] = fl;
            }
            // bayrak direği + ulke bayragi
            var fg = new GameObject("flag"); fg.transform.SetParent(v.root.transform, false);
            AddPart(fg.transform, ModelFactory.FlagPole(), MatFor(d.owner));
            AddPart(fg.transform, ModelFactory.FlagQuad(), FlagMat(d.owner));
            v.flag = fg.transform;
            return v;
        }

        // her eyalette (hava ayri) yalnizca bir temsilci birlik modeli gosterilir
        static float RepScore(Division d)
        {
            return (d.selected ? 1000f : 0f) + (d.fighting ? 500f : 0f) + (d.path.Count > 0 ? 250f : 0f) + (d.owner == Game.playerTag ? 100f : 0f)
                + (d.type == UnitType.Armor ? 20f : 0f) - d.id * 0.0001f;
        }

        void Sync()
        {
            resync = false;
            var best = new Dictionary<int, Division>();
            foreach (var d in Game.divisions)
            {
                int key = d.prov * 2 + (d.type == UnitType.Air ? 1 : 0);
                Division o; if (!best.TryGetValue(key, out o) || RepScore(d) > RepScore(o)) best[key] = d;
            }
            var reps = new HashSet<int>(); foreach (var d in best.Values) reps.Add(d.id);
            var alive = new HashSet<int>();
            foreach (var d in Game.divisions) alive.Add(d.id);
            foreach (var d in best.Values)
                if (!views.ContainsKey(d.id)) { var nv = Create(d); views[d.id] = nv; nv.pos = Game.provs[d.prov].pos; }
            var rem = new List<int>();
            foreach (var kv in views)
            {
                kv.Value.rep = reps.Contains(kv.Key);
                if (!alive.Contains(kv.Key)) rem.Add(kv.Key);
                else if (!kv.Value.rep) kv.Value.root.SetActive(false);
            }
            foreach (var id in rem) { Destroy(views[id].root); views.Remove(id); }
        }

        void LateUpdate()
        {
            if (!Game.inGame || MapCamera.I == null) return;
            if (resync) Sync();
            float dist = MapCamera.I.dist;
            scale = 0.6f; // sabit dunya boyutu: uzaklastikca kuculur
            bool show = dist < 46f; // uzakta sadece sayaclar
            float t = Time.time;
            foreach (var v in views.Values)
            {
                var d = v.d; var p = Game.provs[d.prov];
                bool vis = show && v.rep;
                bool was = v.root.activeSelf;
                v.root.SetActive(vis);
                if (!vis) continue;
                Vector3 basePos = p.pos; Vector3 dir = Vector3.zero;
                if (d.path.Count > 0)
                {
                    var q = Game.provs[d.path[0]];
                    float pr = d.fighting ? 0.85f : d.prog;
                    dir = q.pos - p.pos;
                    // dunya kenarindan gecislerde haritayi boydan boya katetme
                    if (Mathf.Abs(dir.x) < MapData.W * MapData.Scale * 0.5f) basePos = Vector3.Lerp(p.pos, q.pos, Mathf.Clamp01(pr));
                    else dir.x = -dir.x;
                }
                Vector3 target = basePos;
                if (!p.IsSea && d.type != UnitType.Air) target = ModelFactory.ClearOfCity(target, 0.4f);
                target.y = MapData.SurfaceY(target);
                if (!was || (v.pos - target).sqrMagnitude > 100f) v.pos = target;
                v.pos = Vector3.Lerp(v.pos, target, 1f - Mathf.Exp(-6f * Time.deltaTime));
                bool atSea = p.IsSea && d.type != UnitType.Navy && d.type != UnitType.Air;
                if (atSea != v.atSea)
                {
                    // denizdeki kara birligi nakliye gemisine biner
                    v.atSea = atSea;
                    var land = d.type == UnitType.Armor ? ModelFactory.Tank() : ModelFactory.Soldier(d.owner);
                    for (int i = 0; i < v.filters.Length; i++) { v.filters[i].sharedMesh = atSea ? ModelFactory.Transport() : land; v.bodies[i].gameObject.SetActive(!atSea || i == 0); }
                }
                if (p.IsSea) v.pos.y = 0f;
                v.root.transform.position = v.pos;
                v.root.transform.localScale = Vector3.one * scale * (d.type == UnitType.Infantry ? 0.85f : 0.65f);
                bool moving = d.path.Count > 0 && !d.fighting;
                if (dir.sqrMagnitude > 0.01f) v.yawAngle = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                else if (d.fighting) v.yawAngle = 0f;
                for (int i = 0; i < v.bodies.Length; i++)
                {
                    var b = v.bodies[i];
                    if (atSea || d.type == UnitType.Navy)
                    {
                        float bobS = Mathf.Sin(t * 1.6f + v.phase + i * 2f);
                        b.localPosition = new Vector3(0f, bobS * 0.04f, 0f);
                        b.localRotation = Quaternion.Euler(bobS * 1.5f, v.yawAngle, 0);
                    }
                    else if (d.type == UnitType.Infantry)
                    {
                        float bob = moving ? Mathf.Abs(Mathf.Sin(t * 9f + v.phase + i)) * 0.12f : 0f;
                        b.localPosition = new Vector3(0f, bob, 0f); b.localRotation = Quaternion.Euler(0, v.yawAngle, 0);
                    }
                    else if (d.type == UnitType.Armor)
                    {
                        b.localPosition = Vector3.zero; b.localRotation = Quaternion.Euler(0, v.yawAngle, 0);
                    }
                    else
                    {
                        float a = t * 0.9f + v.phase + i * 3.14f;
                        float r = moving ? 0f : 1.4f;
                        b.localPosition = new Vector3(Mathf.Cos(a) * r, 3.2f + Mathf.Sin(t * 2f + i) * 0.2f, Mathf.Sin(a) * r);
                        b.localRotation = moving ? Quaternion.Euler(0, v.yawAngle, 0) : Quaternion.Euler(0, -a * Mathf.Rad2Deg, 12f);
                    }
                    bool shoot = !atSea && d.fighting && d.type != UnitType.Air && ((int)(t * 8f + v.phase * 3f + i * 2) % 3 == 0);
                    if (v.flashes[i].activeSelf != shoot) v.flashes[i].SetActive(shoot);
                }
                if (v.flag != null) v.flag.localPosition = new Vector3(-0.8f, d.type == UnitType.Air ? 2.4f : 0f, 0.3f);
            }
            UpdatePathLine();
        }

        void UpdatePathLine()
        {
            var sel = Selection.units;
            if (sel.Count == 0) { pathLine.positionCount = 0; return; }
            var d = sel[0];
            if (d.path.Count == 0) { pathLine.positionCount = 0; return; }
            var pts = new List<Vector3>();
            Vector3 s = Game.provs[d.prov].pos; s = Vector3.Lerp(s, Game.provs[d.path[0]].pos, d.prog);
            pts.Add(s + Vector3.up * 0.4f);
            foreach (int id in d.path) pts.Add(Game.provs[id].pos + Vector3.up * 0.4f);
            pathLine.positionCount = pts.Count; pathLine.SetPositions(pts.ToArray());
            pathLine.widthMultiplier = Mathf.Clamp(MapCamera.I.dist * 0.012f, 0.15f, 0.9f);
        }

        // ekran konumundan o eyaletteki bir birlik yigini bayrak noktasi icin
        public Vector3 StackAnchor(int provId) { return Game.provs[provId].pos + Vector3.up * 1.6f * scale; }
    }
}
