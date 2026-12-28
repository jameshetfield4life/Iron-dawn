using System.Collections.Generic;
using UnityEngine;

namespace IronDawn
{
    public enum MapMode { Political, Terrain, Alliance, Supply, Forts }

    public class MapRenderer : MonoBehaviour
    {
        public static MapRenderer I;
        public MapMode mode = MapMode.Political;
        Texture2D idTex, palTex;
        Material mat;
        Color32[] pal = new Color32[1024 * 4];
        bool dirty; float nextPal;
        GameObject cityGo;
        int sel;
        float snowNow;

        void Awake() { I = this; }

        public void Build()
        {
            MapData.Load();
            int W = MapData.W, H = MapData.H;
            // id dokusu (16 bit: dusuk bayt R, yuksek bayt G)
            idTex = new Texture2D(W, H, TextureFormat.RG16, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var raw = new byte[W * H * 2];
            for (int y = 0; y < H; y++)
            {
                int dst = (H - 1 - y) * W * 2; int src = y * W;
                for (int x = 0; x < W; x++) { ushort id = MapData.ids[src + x]; raw[dst + x * 2] = (byte)(id & 255); raw[dst + x * 2 + 1] = (byte)(id >> 8); }
            }
            idTex.LoadRawTextureData(raw); idTex.Apply(false, true);
            palTex = new Texture2D(1024, 4, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };

            mat = new Material(Shader.Find("IronDawn/Map"));
            mat.SetTexture("_IdTex", idTex); mat.SetTexture("_Pal", palTex);
            mat.SetVector("_TexSize", new Vector4(W, H, 0, 0));

            mat.SetTexture("_Terr", LoadTex("Data/terrain.jpg", true, TextureFormat.RGB24));
            mat.SetTexture("_Coast", LoadTex("Data/coast.png", false, TextureFormat.R8));
            mat.SetTexture("_Noise", NoiseTex());
            BuildChunks(W, H);
            BuildRivers();
            var lbl = new GameObject("CountryNames").AddComponent<CountryLabels>(); lbl.transform.SetParent(transform, false); lbl.Init();

            RebuildCities();
            RefreshAll();
            Game.OnProvinceChanged += id => dirty = true;
        }

        readonly GameObject[] riverGo = new GameObject[3];

        // akan nehirler: buyukluk sinifina gore uc katman
        void BuildRivers()
        {
            var rm = new Material(Shader.Find("IronDawn/River")); rm.SetTexture("_Noise", NoiseTex());
            float[] width = { 0.17f, 0.11f, 0.07f };
            for (int cls = 0; cls < 3; cls++)
            {
                riverGo[cls] = new GameObject("Rivers" + cls); riverGo[cls].transform.SetParent(transform, false);
                var b = new Ribbon.Builder();
                foreach (var l in Rivers.All)
                {
                    if (l.cls != cls) continue;
                    var run = new List<Vector3>();
                    for (int i = 0; i <= l.pts.Length; i++)
                    {
                        bool land = i < l.pts.Length && MapData.IsLand(MapData.ProvinceAtPixel((int)l.pts[i].x, (int)l.pts[i].y));
                        if (land) { run.Add(MapData.PixelToWorld(l.pts[i].x, l.pts[i].y)); continue; }
                        if (run.Count > 1)
                        {
                            // denize dokulen uc kiyiya kadar uzasin
                            if (i < l.pts.Length) run.Add(MapData.PixelToWorld(l.pts[i].x, l.pts[i].y));
                            var sm = Ribbon.Smooth(run, 3);
                            for (int k = 0; k < sm.Count; k++) { var v = sm[k]; v.y = Mathf.Max(0.1f, MapData.SurfaceY(v)) + 0.07f; sm[k] = v; }
                            b.Strip(sm, width[cls], Color.white, true);
                        }
                        run.Clear();
                    }
                    if (b.Count > 50000) { AddRiverMesh(b, riverGo[cls], rm); b = new Ribbon.Builder(); }
                }
                if (b.Count > 0) AddRiverMesh(b, riverGo[cls], rm);
            }
        }

        static void AddRiverMesh(Ribbon.Builder b, GameObject parent, Material mat)
        {
            var go = new GameObject("river"); go.transform.SetParent(parent.transform, false);
            var m = new Mesh { name = "River" }; b.Apply(m);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }

        public void RebuildCities()
        {
            if (cityGo != null) Destroy(cityGo);
            cityGo = new GameObject("Cities");
            cityGo.transform.SetParent(transform, false);
            var m = new Material(Shader.Find("IronDawn/Unit")); m.SetColor("_Tint", Color.white);
            foreach (var mesh in ModelFactory.Cities())
            {
                var go = new GameObject("chunk"); go.transform.SetParent(cityGo.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            }
            RebuildDecor();
        }

        GameObject decorGo;

        // koyler, agaclar, yollar ve demiryollari
        public void RebuildDecor()
        {
            if (decorGo != null) Destroy(decorGo);
            decorGo = new GameObject("Decor"); decorGo.transform.SetParent(transform, false);
            var m = new Material(Shader.Find("IronDawn/Unit")); m.SetColor("_Tint", Color.white);
            foreach (var mesh in ModelFactory.Decor(Quality.Level)) Child(decorGo.transform, mesh, m);
            if (Quality.Level > 0) BuildRoads(decorGo.transform);
        }

        static void Child(Transform parent, Mesh mesh, Material m)
        {
            var go = new GameObject("chunk"); go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }

        void BuildRoads(Transform parent)
        {
            var mat = new Material(Shader.Find("IronDawn/Road"));
            var chunks = new Dictionary<int, Ribbon.Builder>();
            var road = new Color(0.66f, 0.57f, 0.40f, 0.75f);
            var rail = new Color(0.17f, 0.15f, 0.14f, 0.85f);
            var rnd = new System.Random(23);
            for (int i = 1; i < Game.provs.Length; i++)
            {
                var a = Game.provs[i];
                if (a.IsSea) continue;
                foreach (int j in a.nb)
                {
                    if (j <= i || j >= Game.provs.Length) continue;
                    var b = Game.provs[j];
                    if (b.IsSea || Mathf.Abs(a.pos.x - b.pos.x) > 40f) continue;
                    bool big = (a.vp >= 5 && b.vp >= 1) || (b.vp >= 5 && a.vp >= 1) || (a.infra >= 3 && b.infra >= 3);
                    if (!big && a.vp <= 0 && b.vp <= 0 && (a.infra < 2 || b.infra < 2)) continue;
                    var d = b.pos - a.pos;
                    var mid = (a.pos + b.pos) * 0.5f + new Vector3(-d.z, 0f, d.x) * ((float)rnd.NextDouble() * 0.24f - 0.12f);
                    var pts = Ribbon.Smooth(new List<Vector3> { a.pos, mid, b.pos }, 8);
                    bool wet = false;
                    for (int k = 0; k < pts.Count; k++)
                    {
                        var v = pts[k];
                        if (!MapData.IsLand(MapData.ProvinceAtWorld(v))) { wet = true; break; }
                        v.y = MapData.SurfaceY(v) + 0.025f; pts[k] = v;
                    }
                    if (wet) continue;
                    int key = (a.cx / 500) * 100 + a.cy / 500;
                    Ribbon.Builder bl; if (!chunks.TryGetValue(key, out bl)) { bl = new Ribbon.Builder(); chunks[key] = bl; }
                    bl.Strip(pts, big ? 0.06f : 0.035f, big ? rail : road);
                }
            }
            foreach (var bl in chunks.Values)
            {
                var m = new Mesh { name = "Roads" }; bl.Apply(m);
                Child(parent, m, mat);
            }
        }

        static Texture2D LoadTex(string path, bool mips, TextureFormat fmt)
        {
            var ta = Resources.Load<TextAsset>(path);
            var t = new Texture2D(2, 2, fmt, mips, true);
            t.LoadImage(ta.bytes, true);
            t.wrapMode = TextureWrapMode.Clamp; t.filterMode = mips ? FilterMode.Trilinear : FilterMode.Bilinear; t.anisoLevel = 4;
            Resources.UnloadAsset(ta);
            return t;
        }

        // doseme gurultu dokusu: RG = egim (dalga normali), B = deger
        static Texture2D NoiseTex()
        {
            const int N = 256;
            var rnd = new System.Random(11);
            var h = new float[N * N];
            float amp = 0.5f, total = 0f;
            for (int cells = 8; cells <= 64; cells *= 2)
            {
                var g = new float[cells * cells];
                for (int i = 0; i < g.Length; i++) g[i] = (float)rnd.NextDouble();
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float fx = x * cells / (float)N, fy = y * cells / (float)N;
                        int x0 = (int)fx, y0 = (int)fy; float tx = fx - x0, ty = fy - y0;
                        tx = tx * tx * (3f - 2f * tx); ty = ty * ty * (3f - 2f * ty);
                        int x1 = (x0 + 1) % cells, y1 = (y0 + 1) % cells;
                        h[y * N + x] += amp * Mathf.Lerp(Mathf.Lerp(g[y0 * cells + x0], g[y0 * cells + x1], tx), Mathf.Lerp(g[y1 * cells + x0], g[y1 * cells + x1], tx), ty);
                    }
                total += amp; amp *= 0.55f;
            }
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float v = h[y * N + x] / total;
                    float dx = (h[y * N + (x + 1) % N] - h[y * N + (x + N - 1) % N]) / total;
                    float dy = (h[((y + 1) % N) * N + x] - h[((y + N - 1) % N) * N + x]) / total;
                    px[y * N + x] = new Color32((byte)Mathf.Clamp(128f + dx * 900f, 0, 255), (byte)Mathf.Clamp(128f + dy * 900f, 0, 255), (byte)Mathf.Clamp(v * 255f, 0, 255), 255);
                }
            var t = new Texture2D(N, N, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear };
            t.SetPixels32(px); t.Apply(true, true);
            return t;
        }

        static float HeightY(float px, float py)
        {
            int W = MapData.W, H = MapData.H;
            int x = Mathf.Clamp((int)px, 0, W - 1), y = Mathf.Clamp((int)py, 0, H - 1);
            if (!MapData.IsLand(MapData.ProvinceAtPixel(x, y))) return 0f;
            float h = MapData.LandBase + MapData.HeightAtPixel(px, py) * MapData.HeightScale;
            const int d = 6;
            if (!MapData.IsLand(MapData.ProvinceAtPixel(x + d, y)) || !MapData.IsLand(MapData.ProvinceAtPixel(x - d, y)) ||
                !MapData.IsLand(MapData.ProvinceAtPixel(x, y + d)) || !MapData.IsLand(MapData.ProvinceAtPixel(x, y - d))) h *= 0.6f;
            return h;
        }

        // harita parcalari: ekranda gorunmeyenler cizilmez
        void BuildChunks(int W, int H)
        {
            const int step = 7, cells = 64;
            int nx = (W + step - 1) / step + 1, nz = (H + step - 1) / step + 1;
            var hs = new float[nx * nz];
            for (int iz = 0; iz < nz; iz++)
                for (int ix = 0; ix < nx; ix++) hs[iz * nx + ix] = HeightY(Mathf.Min(ix * step, W), Mathf.Min(iz * step, H));
            for (int cz = 0; cz < nz - 1; cz += cells)
                for (int cx = 0; cx < nx - 1; cx += cells)
                {
                    int w = Mathf.Min(cells, nx - 1 - cx), h = Mathf.Min(cells, nz - 1 - cz);
                    bool flat = true;
                    for (int iz = cz; iz <= cz + h && flat; iz++)
                        for (int ix = cx; ix <= cx + w; ix++) if (hs[iz * nx + ix] > 0f) { flat = false; break; }
                    int gw = flat ? 1 : w, gh = flat ? 1 : h;
                    var verts = new Vector3[(gw + 1) * (gh + 1)]; var uvs = new Vector2[verts.Length]; var nrm = new Vector3[verts.Length];
                    for (int j = 0; j <= gh; j++)
                        for (int i = 0; i <= gw; i++)
                        {
                            int ix = cx + (flat ? i * w : i), iz = cz + (flat ? j * h : j);
                            float pxx = Mathf.Min(ix * step, W), pyy = Mathf.Min(iz * step, H);
                            int v = j * (gw + 1) + i;
                            verts[v] = new Vector3((pxx - W * 0.5f) * MapData.Scale, hs[iz * nx + ix], (H * 0.5f - pyy) * MapData.Scale);
                            uvs[v] = new Vector2(pxx / W, 1f - pyy / H);
                            float hl = hs[iz * nx + Mathf.Max(0, ix - 1)], hr = hs[iz * nx + Mathf.Min(nx - 1, ix + 1)];
                            float hn = hs[Mathf.Max(0, iz - 1) * nx + ix], hsouth = hs[Mathf.Min(nz - 1, iz + 1) * nx + ix];
                            nrm[v] = new Vector3(hl - hr, 2f * step * MapData.Scale, hsouth - hn).normalized;
                        }
                    var tris = new int[gw * gh * 6]; int t = 0;
                    for (int j = 0; j < gh; j++)
                        for (int i = 0; i < gw; i++)
                        {
                            int a = j * (gw + 1) + i, b = a + 1, c = a + gw + 1, d = c + 1;
                            tris[t++] = a; tris[t++] = b; tris[t++] = c; tris[t++] = b; tris[t++] = d; tris[t++] = c;
                        }
                    var m = new Mesh { name = "MapChunk" };
                    m.vertices = verts; m.uv = uvs; m.normals = nrm; m.triangles = tris; m.RecalculateBounds();
                    var go = new GameObject("MapChunk");
                    go.transform.SetParent(transform, false);
                    go.AddComponent<MeshFilter>().sharedMesh = m;
                    var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
                }
        }

        static Color TerrainColor(Terrain t)
        {
            switch (t)
            {
                case Terrain.Forest: return U.Hex("#4f7a3e");
                case Terrain.Hills: return U.Hex("#98935a");
                case Terrain.Mountain: return U.Hex("#8a8478");
                case Terrain.Desert: return U.Hex("#d6bd7a");
                case Terrain.Marsh: return U.Hex("#5f8a78");
                case Terrain.Urban: return U.Hex("#9a8b8b");
                default: return U.Hex("#8fb55a");
            }
        }

        Color AllianceColor(Country owner)
        {
            var me = Game.Player;
            if (owner == null) return Color.gray;
            if (me == null) return owner.color;
            if (owner == me) return U.Hex("#3fb45a");
            if (Game.Allied(me.tag, owner.tag)) return U.Hex("#7fd18a");
            if (me.atWar.Contains(owner.tag)) return U.Hex("#d9453a");
            if (owner.faction != null) { int h = owner.faction.GetHashCode(); var cols = new[] { "#e0a23a", "#4a8fd9", "#b06fd0", "#d9d34a" }; return U.Hex(cols[(h & 0x7fffffff) % cols.Length]); }
            return U.Hex("#8a8f96");
        }

        public void RefreshAll()
        {
            for (int i = 0; i < pal.Length; i++) pal[i] = new Color32(0, 0, 0, 0);
            for (int i = 1; i < Game.provs.Length; i++) SetPal(Game.provs[i]);
            palTex.SetPixels32(pal); palTex.Apply(false);
            dirty = false;
        }

        void SetPal(Province p)
        {
            int id = p.id; if (id >= 1024) return;
            if (p.IsSea) { pal[id] = new Color32(0, 0, 0, 255); pal[3072 + id] = new Color32(255, 0, 0, 255); return; }
            var owner = Game.C(p.owner);
            Color fill;
            switch (mode)
            {
                case MapMode.Terrain: fill = TerrainColor(p.terrain); fill.a = 0f; break;
                case MapMode.Alliance: fill = AllianceColor(owner); break;
                case MapMode.Supply:
                {
                    var me = Game.Player;
                    bool mine = me != null && (Game.Allied(me.tag, p.controller) || me.atWar.Contains(p.controller));
                    int depth = mine ? Sim.SupplyDepth(p.id) : -1;
                    fill = depth < 0 || depth >= 999 ? (mine ? U.Hex("#8a3a32") : U.Hex("#5b6066")) : Color.Lerp(U.Hex("#3fb45a"), U.Hex("#d8a533"), depth / 7f);
                    break;
                }
                case MapMode.Forts: fill = p.fort > 0 ? Color.Lerp(U.Hex("#8796a8"), U.Hex("#2d4f8f"), p.fort / 5f) : p.airbase + p.port > 0 ? U.Hex("#b9a86a") : U.Hex("#70767c"); break;
                default: fill = owner != null ? owner.color : Color.gray; break;
            }
            pal[id] = fill;
            int idx = owner != null ? Game.countries.IndexOf(owner) + 1 : 0;
            var ctl = Game.C(p.controller);
            var me2 = Game.Player;
            int side = 0;
            if (me2 != null && ctl != null) side = ctl == me2 || Game.Allied(me2.tag, ctl.tag) ? 1 : me2.atWar.Contains(ctl.tag) ? 2 : 0;
            pal[1024 + id] = new Color32((byte)idx, (byte)(side * 100), 0, 255);
            if (p.controller != p.owner)
            {
                var cc = Game.C(p.controller);
                Color occ = cc != null ? cc.color : Color.black;
                pal[2048 + id] = occ;
            }
            else pal[2048 + id] = new Color32(0, 0, 0, 0);
        }

        public void SetMode(MapMode m) { mode = m; RefreshAll(); }

        void LateUpdate()
        {
            if (MapCamera.I != null)
            {
                // uzakta harita duzlesir (2D), sehir modelleri gizlenir
                if (cityGo != null) cityGo.SetActive(MapCamera.I.dist < 45f);
                if (decorGo != null) decorGo.SetActive(MapCamera.I.dist < (Quality.Level == 2 ? 40f : 30f));
                float d = MapCamera.I.dist;
                if (riverGo[0] != null) { riverGo[0].SetActive(d < 230f); riverGo[1].SetActive(d < 130f); riverGo[2].SetActive(d < 60f); }
                Shader.SetGlobalFloat("_Flat", Mathf.InverseLerp(28f, 55f, d));
                if (mat != null) mat.SetFloat("_Flat", Mathf.InverseLerp(28f, 55f, MapCamera.I.dist));
            }
            if (mode == MapMode.Supply || mode == MapMode.Forts) { if (Time.unscaledTime > nextPal) { nextPal = Time.unscaledTime + 1.5f; dirty = true; } }
            if (dirty) RefreshAll();
            if (mat != null && Game.inGame)
            {
                int m = Game.date.Month;
                float snow = m == 1 ? 1f : m == 12 || m == 2 ? 0.8f : m == 3 || m == 11 ? 0.3f : 0f;
                snowNow = Mathf.Lerp(snowNow, snow, Time.deltaTime * 0.7f);
                mat.SetFloat("_Snow", snowNow);
                mat.SetFloat("_Clouds", Quality.Level > 0 ? 1f : 0f);
            }
        }

        public void SetSelected(int id) { sel = id; if (mat != null) mat.SetFloat("_Sel", id); }
        public void SetHover(int id) { if (mat != null) mat.SetFloat("_Hover", id); }
        public void SetBorderWidth(float w) { if (mat != null) mat.SetFloat("_BorderW", w); }

        public static bool Raycast(Camera cam, Vector2 screen, out Vector3 hit)
        {
            var ray = cam.ScreenPointToRay(screen);
            var plane = new Plane(Vector3.up, new Vector3(0, 0.3f, 0));
            float d;
            if (plane.Raycast(ray, out d)) { hit = ray.GetPoint(d); return true; }
            hit = Vector3.zero; return false;
        }
    }
}
