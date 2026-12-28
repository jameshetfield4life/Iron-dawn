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

        enum Kind { Soldier, Cannon, Tank, Truck, Ship, Transport, Plane }

        // bir figur: askerlerde eklemli iskelet, araclarda tek parca
        class Fig
        {
            public Kind kind; public Transform root, hips, torso, head, arms, thighL, thighR, shinL, shinR;
            public GameObject flash; public float died, ph; public bool wasShooting;
        }

        class View
        {
            public Division d; public GameObject root; public Fig[] figs; public Fig boat; public float phase;
            public float yawAngle; public int alive, sig; public bool atSea; public GameObject wake;
        }

        Dictionary<int, View> views = new Dictionary<int, View>();
        Dictionary<string, Material> mats = new Dictionary<string, Material>();
        bool resync = true;
        Transform holder;
        Mesh arrowMesh;
        List<Vector3> preview;
        // manga dizilisi (figur boyu birimi): x saga, z ileri
        static readonly Vector2[] InfForm = { new Vector2(0f, 0.95f), new Vector2(-0.68f, 0.55f), new Vector2(0.68f, 0.55f), new Vector2(-0.45f, -0.05f), new Vector2(0.55f, -0.05f) };
        static readonly Vector2[] TankForm = { new Vector2(0f, 1.6f), new Vector2(-1.25f, 0.35f), new Vector2(1.25f, 0.35f) };
        static readonly Vector2[] MotorForm = { new Vector2(0f, 0f), new Vector2(-0.8f, 0.85f), new Vector2(0.8f, 0.85f), new Vector2(0f, 1.25f) };
        static readonly Vector2[] ShipForm = { new Vector2(0f, 0.9f), new Vector2(1.1f, -1.1f) };
        static readonly Vector2[] AirForm = { new Vector2(0f, 0.9f), new Vector2(-1.1f, -0.2f), new Vector2(1.1f, -0.2f) };
        float scale = 1f;

        static bool Motorized(Division d) { return d.type == UnitType.Infantry && d.tmpl != null && d.tmpl.bat[3] >= 3; }
        static int Signature(Division d) { if (d.tmpl == null) return (int)d.type; int h = (int)d.type; foreach (var n in d.tmpl.bat) h = h * 31 + n; return h * 4 + Quality.Level; }

        static Vector2[] Form(Division d)
        {
            if (d.type == UnitType.Navy) return ShipForm;
            if (d.type == UnitType.Air) return AirForm;
            if (d.type == UnitType.Armor) return TankForm;
            return Motorized(d) ? MotorForm : InfForm;
        }

        static Kind KindOf(Division d, int i)
        {
            if (d.type == UnitType.Navy) return Kind.Ship;
            if (d.type == UnitType.Air) return Kind.Plane;
            if (d.type == UnitType.Armor) return i == 2 && d.tmpl != null && d.tmpl.bat[3] > 0 ? Kind.Truck : Kind.Tank;
            if (Motorized(d)) return i == 0 ? Kind.Truck : Kind.Soldier;
            return i == 4 && d.tmpl != null && d.tmpl.bat[1] > 0 ? Kind.Cannon : Kind.Soldier;
        }

        void Awake() { I = this; }

        public void Init()
        {
            holder = new GameObject("Units").transform; holder.SetParent(transform, false);
            gameObject.AddComponent<Effects>().Init();
            Game.OnDivisionsChanged += () => resync = true;
            Game.OnDay += () => resync = true;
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

        // ulkeye ozgu uniforma ve arac boyasi
        static Color Uniform(string tag)
        {
            switch (tag)
            {
                case "GER": return new Color(0.40f, 0.44f, 0.39f);
                case "SOV": return new Color(0.55f, 0.50f, 0.29f);
                case "USA": return new Color(0.46f, 0.44f, 0.27f);
                case "ENG": case "CAN": case "AST": case "NZL": case "SAF": return new Color(0.58f, 0.48f, 0.30f);
                case "FRA": case "BEL": return new Color(0.50f, 0.49f, 0.34f);
                case "ITA": return new Color(0.47f, 0.52f, 0.42f);
                case "JAP": case "MAN": return new Color(0.64f, 0.55f, 0.32f);
                case "TUR": return new Color(0.54f, 0.47f, 0.33f);
                case "POL": return new Color(0.48f, 0.50f, 0.34f);
            }
            var c = Game.C(tag);
            return Color.Lerp(new Color(0.52f, 0.47f, 0.32f), c != null ? c.color : Color.gray, 0.22f);
        }

        static string HelmetOf(string tag)
        {
            switch (tag)
            {
                case "GER": return "s_head_ger";
                case "ENG": case "CAN": case "AST": case "NZL": case "SAF": return "s_head_brit";
                case "SOV": case "MON": return "s_head_sov";
                case "USA": return "s_head_usa";
                case "FRA": case "BEL": case "ROM": return "s_head_fra";
                case "ITA": return "s_head_ita";
                case "JAP": case "MAN": return "s_head_jap";
                case "TUR": return "s_head_tur";
                default: return "s_head_gen";
            }
        }

        Material MatFor(string key, Color tint)
        {
            Material m;
            if (!mats.TryGetValue(key, out m))
            {
                m = new Material(Shader.Find("IronDawn/Unit")); m.enableInstancing = true;
                m.SetColor("_Tint", tint);
                mats[key] = m;
            }
            return m;
        }

        Material SoldierMat(string tag) { return MatFor("s" + tag, Uniform(tag)); }
        Material VehicleMat(string tag) { return MatFor("v" + tag, Color.Lerp(Uniform(tag), new Color(0.36f, 0.38f, 0.34f), 0.4f)); }

        Material flashMat;
        Material FlashMat()
        {
            if (flashMat == null) { flashMat = new Material(Shader.Find("IronDawn/Unit")); flashMat.SetColor("_Tint", new Color(1f, 0.85f, 0.25f)); }
            return flashMat;
        }

        public void ResetMats() { mats.Clear(); }

        static Transform Node(Transform parent, Vector3 at, string mesh, Material mat)
        {
            var go = new GameObject("n"); go.transform.SetParent(parent, false); go.transform.localPosition = at;
            if (mesh != null)
            {
                go.AddComponent<MeshFilter>().sharedMesh = ModelFactory.Load(mesh);
                var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            }
            return go.transform;
        }

        GameObject MakeFlash(Transform parent, Vector3 at, Vector3 size)
        {
            var fl = new GameObject("flash"); fl.transform.SetParent(parent, false);
            fl.transform.localPosition = at; fl.transform.localScale = size; fl.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            fl.AddComponent<MeshFilter>().sharedMesh = ModelFactory.CubeMesh();
            var r = fl.AddComponent<MeshRenderer>(); r.sharedMaterial = FlashMat(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            fl.SetActive(false);
            return fl;
        }

        Fig MakeFig(Transform parent, Kind k, string tag)
        {
            var f = new Fig { kind = k, ph = UnityEngine.Random.value * 6.28f };
            f.root = Node(parent, Vector3.zero, null, null);
            if (k == Kind.Soldier)
            {
                var mat = SoldierMat(tag);
                f.hips = Node(f.root, new Vector3(0f, 0.55f, 0f), null, null);
                f.thighL = Node(f.hips, new Vector3(-0.1f, 0f, 0f), "s_thigh", mat);
                f.thighR = Node(f.hips, new Vector3(0.1f, 0f, 0f), "s_thigh", mat);
                f.shinL = Node(f.thighL, new Vector3(0f, -0.26f, 0f), "s_shin", mat);
                f.shinR = Node(f.thighR, new Vector3(0f, -0.26f, 0f), "s_shin", mat);
                f.torso = Node(f.hips, Vector3.zero, "s_torso", mat);
                f.head = Node(f.torso, new Vector3(0f, 0.44f, 0f), HelmetOf(tag), mat);
                f.arms = Node(f.torso, new Vector3(0f, 0.37f, 0f), "s_arms", mat);
                f.flash = MakeFlash(f.arms, new Vector3(-0.19f, -0.02f, 1.0f), new Vector3(0.09f, 0.09f, 0.22f));
                return f;
            }
            string mesh = k == Kind.Cannon ? "cannon" : k == Kind.Tank ? "tank" : k == Kind.Truck ? "truck" : k == Kind.Ship ? "warship" : k == Kind.Transport ? "transport" : "plane";
            f.torso = Node(f.root, Vector3.zero, mesh, VehicleMat(tag));
            if (k == Kind.Cannon) f.flash = MakeFlash(f.torso, new Vector3(0f, 0.59f, 0.86f), Vector3.one * 0.22f);
            else if (k == Kind.Tank) f.flash = MakeFlash(f.torso, new Vector3(0f, 0.91f, 1.92f), Vector3.one * 0.24f);
            else if (k == Kind.Ship) f.flash = MakeFlash(f.torso, new Vector3(0f, 0.5f, 1.6f), Vector3.one * 0.22f);
            return f;
        }

        // gucu azalan tumen figur kaybeder
        static int Alive(Division d, int max) { return Mathf.Clamp(Mathf.CeilToInt(d.strength / 100f * max), 1, max); }

        View Create(Division d)
        {
            var v = new View { d = d, phase = UnityEngine.Random.value * 6.28f, sig = Signature(d) };
            v.root = new GameObject("Div" + d.id); v.root.transform.SetParent(holder, false);
            var form = Form(d);
            int n = form.Length;
            if (Quality.Level == 0 && d.type == UnitType.Infantry) n = Mathf.Min(n, 3);
            v.figs = new Fig[n];
            v.alive = Alive(d, n);
            for (int i = 0; i < n; i++)
            {
                v.figs[i] = MakeFig(v.root.transform, KindOf(d, i), d.owner);
                v.figs[i].root.gameObject.SetActive(i < v.alive);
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

        static Quaternion X(float a) { return Quaternion.Euler(a, 0f, 0f); }

        static void Legs(Fig f, float tl, float sl, float tr, float sr)
        {
            f.thighL.localRotation = X(tl); f.shinL.localRotation = X(sl);
            f.thighR.localRotation = X(tr); f.shinR.localRotation = X(sr);
        }

        // asker: yuruyus, nobet, nisan, ates, siper. Donus: ates ediyor mu
        bool Pose(Fig f, int i, float t, bool moving, bool fighting)
        {
            float ph = t + f.ph;
            float hip = 0.55f, lean = 2f, armX = 4f, armY = 0f, recoil = 0f, headX = 0f, headY = 0f, armLift = 0f;
            bool shoot = false;
            if (moving)
            {
                float w = t * 7.5f + f.ph;
                float s = Mathf.Sin(w), c = Mathf.Cos(w);
                Legs(f, -s * 34f, Mathf.Max(0f, c) * 55f + 4f, s * 34f, Mathf.Max(0f, -c) * 55f + 4f);
                hip = 0.53f + Mathf.Abs(c) * 0.035f; lean = 9f; armX = 12f + s * 3f; armY = -6f + s * 4f; headY = Mathf.Sin(t * 0.9f + f.ph) * 8f;
            }
            else if (fighting)
            {
                int role = i % 3;                       // 0 ayakta, 1 diz ustu, 2 siperden cikip ates
                float cycle = Mathf.Repeat(t * 0.33f + f.ph * 0.16f, 1f);
                bool up = role != 2 || cycle > 0.42f;
                float beat = Mathf.Repeat(t * 0.85f + f.ph * 0.37f, 1f);
                shoot = up && beat < 0.1f;
                if (up) { armX = 12f; armY = 17f; armLift = 0.06f; headX = 8f; headY = 4f; }
                else { armX = 26f; armY = -12f; armLift = -0.05f; headX = 16f; }
                if (up && beat < 0.3f) recoil = (0.3f - beat) / 0.3f;
                if (role == 0) { Legs(f, -20f, 24f, 18f, 8f); hip = 0.52f; lean = 9f - recoil * 7f; }
                else if (role == 1) { Legs(f, -84f, 90f, 6f, 80f); hip = 0.33f; lean = 8f - recoil * 6f; }
                else if (up) { Legs(f, -84f, 90f, 6f, 80f); hip = 0.34f; lean = 10f - recoil * 6f; }
                else { Legs(f, -105f, 128f, -30f, 112f); hip = 0.24f; lean = 34f; }
            }
            else
            {
                float breathe = Mathf.Sin(ph * 2.1f);
                Legs(f, -3f, 4f, 4f, 2f);
                hip = 0.548f + breathe * 0.006f; lean = 2f + breathe * 0.8f;
                armX = i % 2 == 0 ? 10f : 26f;          // yarisi tufegi indirmis dinleniyor
                armY = i % 2 == 0 ? 0f : -16f;
                headY = Mathf.Sin(ph * 0.43f) * 38f;     // nobetci etrafi gozler
                headX = Mathf.Sin(ph * 0.71f) * 4f;
            }
            f.hips.localPosition = new Vector3(0f, hip, 0f);
            f.torso.localRotation = X(lean);
            f.head.localRotation = Quaternion.Euler(headX - lean * 0.5f, headY, 0f);
            f.arms.localPosition = new Vector3(0f, 0.37f + armLift, -recoil * 0.05f);
            f.arms.localRotation = Quaternion.Euler(armX - recoil * 8f, armY, 0f);
            return shoot;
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
            {
                if (!models.ContainsKey(d.id)) continue;
                View old;
                if (views.TryGetValue(d.id, out old)) { if (old.sig == Signature(d)) continue; Destroy(old.root); }
                views[d.id] = Create(d);
            }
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
                ground.y = p.IsSea ? 0.1f : Mathf.Lerp(MapData.SurfaceY(ground), 0.1f, flat) + 0.03f;
                bool land = d.type != UnitType.Navy && d.type != UnitType.Air;
                bool atSea = p.IsSea && land;
                if (atSea && v.boat == null) v.boat = MakeFig(v.root.transform, Kind.Transport, d.owner);
                if (atSea != v.atSea)
                {
                    // denizdeki kara birligi nakliye gemisine biner
                    v.atSea = atSea;
                    if (v.boat != null) v.boat.root.gameObject.SetActive(atSea);
                    if (atSea) foreach (var f in v.figs) f.root.gameObject.SetActive(false);
                }
                var form = Form(d);
                float size = atSea || d.type == UnitType.Navy ? 0.52f : d.type == UnitType.Infantry ? (Motorized(d) ? 0.55f : 0.64f) : d.type == UnitType.Armor ? 0.36f : 0.32f;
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
                var yaw = Quaternion.Euler(0, v.yawAngle, 0);
                bool sailing = atSea || d.type == UnitType.Navy;
                if (sailing && v.wake == null) v.wake = MakeWake(v.root.transform);
                if (v.wake != null)
                {
                    bool w = sailing && moving;
                    if (v.wake.activeSelf != w) v.wake.SetActive(w);
                    if (w) v.wake.transform.localRotation = yaw;
                }
                if (atSea)
                {
                    v.boat.root.localPosition = yaw * new Vector3(0f, 0f, 0.3f) + Vector3.up * (0.05f + Mathf.Sin(t * 1.6f + v.phase) * 0.05f);
                    v.boat.root.localRotation = lean * yaw * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.2f + v.phase) * 3f);
                    continue;
                }
                int want = Alive(d, v.figs.Length);
                if (want < v.alive) for (int i = want; i < v.alive; i++) v.figs[i].died = t;
                else if (want > v.alive) for (int i = v.alive; i < want; i++) v.figs[i].died = 0f;
                v.alive = want;
                bool near = dist < 30f;
                for (int i = 0; i < v.figs.Length; i++)
                {
                    var f = v.figs[i];
                    bool living = i < v.alive;
                    float fall = living || f.died <= 0f ? -1f : t - f.died;
                    bool show = living || (fall >= 0f && fall < 2.2f);
                    if (f.root.gameObject.activeSelf != show) f.root.gameObject.SetActive(show);
                    if (!show) continue;
                    var at = new Vector3(form[i].x, 0.04f, form[i].y);
                    var rot = lean * yaw;
                    bool shoot = false;
                    if (f.kind == Kind.Soldier)
                    {
                        if (fall < 0f) shoot = Pose(f, i, t, moving, d.fighting);
                        else
                        {
                            // vurulma: dizler cozulur, sirtustu duser, topraga gomulur
                            float k = Mathf.Clamp01(fall / 0.55f);
                            Legs(f, -40f * k, 70f * k, -10f * k, 30f * k);
                            f.arms.localRotation = Quaternion.Euler(-50f * k, 30f * k, 0f);
                            f.head.localRotation = X(-25f * k);
                            rot = lean * yaw * Quaternion.Euler(-86f * k * k, 0f, 0f);
                            at.y = 0.04f + 0.12f * k - Mathf.Max(0f, fall - 1.5f) * 0.5f;
                        }
                    }
                    else if (f.kind == Kind.Plane)
                    {
                        // ucak kolu: us uzerinde daire cizer
                        float a = t * 0.55f + v.phase;
                        var centre = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 2.4f;
                        var head = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
                        at = centre + head * new Vector3(form[i].x, 2.3f + Mathf.Sin(t * 1.7f + f.ph) * 0.12f, form[i].y);
                        rot = head * Quaternion.Euler(0f, 0f, 24f + Mathf.Sin(t * 1.3f + f.ph) * 5f);
                    }
                    else
                    {
                        float bob = 0f, roll = 0f, pitch = 0f;
                        if (f.kind == Kind.Ship) { bob = Mathf.Sin(t * 1.5f + f.ph) * 0.05f; roll = Mathf.Sin(t * 1.1f + f.ph) * 2.5f; pitch = Mathf.Sin(t * 0.9f + f.ph) * 1.2f; }
                        else if (moving) { bob = Mathf.Abs(Mathf.Sin(t * 13f + f.ph)) * 0.025f; pitch = Mathf.Sin(t * 6f + f.ph) * 1.2f; }
                        float beat = Mathf.Repeat(t * (f.kind == Kind.Cannon ? 0.55f : 0.4f) + f.ph * 0.37f, 1f);
                        shoot = fall < 0f && d.fighting && f.flash != null && beat < 0.07f;
                        if (d.fighting && f.flash != null && beat < 0.3f) { float r = (0.3f - beat) / 0.3f; at -= yaw * Vector3.forward * (r * 0.14f); pitch -= r * 3f; }
                        if (fall >= 0f) { roll = 24f * Mathf.Clamp01(fall / 0.6f); at.y -= Mathf.Max(0f, fall - 1.2f) * 0.5f; }
                        at.y += bob;
                        rot = lean * yaw * Quaternion.Euler(pitch, 0f, roll);
                    }
                    f.root.localPosition = at;
                    f.root.localRotation = rot;
                    if (f.flash != null && f.flash.activeSelf != shoot) f.flash.SetActive(shoot);
                    if (shoot && !f.wasShooting && near)
                    {
                        if (f.kind == Kind.Soldier) Sfx.Play("rifle", 0.22f, 0.7f);
                        else
                        {
                            Sfx.Play("cannon", 0.35f, 0.9f);
                            if (Effects.I != null && f.flash != null) Effects.I.Smoke(f.flash.transform.position, u * 0.5f);
                        }
                    }
                    f.wasShooting = shoot;
                }
                if (moving && near && d.selected) Sfx.Play("march", 0.3f, 1.15f);
            }
            UpdateArrows();
        }

        // gemi arkasinda kopuklu iz
        Material fadeMat; Mesh wakeMesh;
        GameObject MakeWake(Transform parent)
        {
            if (fadeMat == null) fadeMat = new Material(Shader.Find("IronDawn/Fade"));
            if (wakeMesh == null)
            {
                var white = new Color(0.9f, 0.96f, 1f, 0.55f); var clear = new Color(0.9f, 0.96f, 1f, 0f);
                wakeMesh = new Mesh { name = "Wake" };
                wakeMesh.vertices = new[] { new Vector3(-0.2f, 0.03f, -0.6f), new Vector3(0.2f, 0.03f, -0.6f), new Vector3(-1.1f, 0.03f, -4.2f), new Vector3(-0.55f, 0.03f, -4.2f), new Vector3(0.55f, 0.03f, -4.2f), new Vector3(1.1f, 0.03f, -4.2f) };
                wakeMesh.colors = new[] { white, white, clear, clear, clear, clear };
                wakeMesh.triangles = new[] { 0, 2, 3, 1, 4, 5 };
                wakeMesh.RecalculateBounds();
            }
            var go = new GameObject("wake"); go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = wakeMesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = fadeMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return go;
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
