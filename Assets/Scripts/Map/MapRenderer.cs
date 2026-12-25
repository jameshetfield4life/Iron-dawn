using System.Collections.Generic;
using UnityEngine;

namespace IronDawn
{
    public enum MapMode { Political, Terrain, Alliance }

    public class MapRenderer : MonoBehaviour
    {
        public static MapRenderer I;
        public MapMode mode = MapMode.Political;
        Texture2D idTex, palTex;
        Material mat;
        Color32[] pal = new Color32[1024 * 4];
        bool dirty;
        GameObject cityGo;
        int sel;

        void Awake() { I = this; }

        public void Build()
        {
            MapData.Load();
            int W = MapData.W, H = MapData.H;
            // id dokusu
            idTex = new Texture2D(W, H, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
            {
                int dst = (H - 1 - y) * W; int src = y * W;
                for (int x = 0; x < W; x++) { ushort id = MapData.ids[src + x]; px[dst + x] = new Color32((byte)(id & 255), (byte)(id >> 8), 0, 255); }
            }
            idTex.SetPixels32(px); idTex.Apply(false, true);
            palTex = new Texture2D(1024, 4, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };

            mat = new Material(Shader.Find("IronDawn/Map"));
            mat.SetTexture("_IdTex", idTex); mat.SetTexture("_Pal", palTex);
            mat.SetVector("_TexSize", new Vector4(W, H, 0, 0));

            var go = new GameObject("MapMesh");
            go.transform.SetParent(transform, false);
            var mf = go.AddComponent<MeshFilter>(); var mr = go.AddComponent<MeshRenderer>();
            mf.sharedMesh = BuildMesh(W, H); mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;

            RebuildCities();
            RefreshAll();
            Game.OnProvinceChanged += id => dirty = true;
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
        }

        Mesh BuildMesh(int W, int H)
        {
            const int step = 6;
            int nx = W / step + 1, nz = H / step + 1;
            var verts = new Vector3[nx * nz]; var uvs = new Vector2[nx * nz];
            for (int iz = 0; iz < nz; iz++)
                for (int ix = 0; ix < nx; ix++)
                {
                    float pxx = ix * step, pyy = H - iz * step;
                    float h = 0f;
                    int id = MapData.ProvinceAtPixel((int)pxx, (int)Mathf.Min(pyy, H - 1));
                    if (MapData.IsLand(id))
                    {
                        h = MapData.LandBase + MapData.HeightAtPixel(pxx, pyy) * MapData.HeightScale;
                        int seaN = 0;
                        for (int k = 0; k < 4; k++)
                        {
                            int sx = (int)pxx + (k == 0 ? step : (k == 1 ? -step : 0)), sy = (int)Mathf.Min(pyy, H - 1) + (k == 2 ? step : (k == 3 ? -step : 0));
                            if (!MapData.IsLand(MapData.ProvinceAtPixel(sx, sy))) seaN++;
                        }
                        if (seaN > 0) h *= 0.55f;
                    }
                    verts[iz * nx + ix] = new Vector3((pxx - W * 0.5f) * MapData.Scale, h, (H * 0.5f - pyy) * MapData.Scale);
                    uvs[iz * nx + ix] = new Vector2(pxx / W, 1f - pyy / H);
                }
            var tris = new int[(nx - 1) * (nz - 1) * 6]; int t = 0;
            for (int iz = 0; iz < nz - 1; iz++)
                for (int ix = 0; ix < nx - 1; ix++)
                {
                    int a = iz * nx + ix, b = a + 1, c = a + nx, d = c + 1;
                    tris[t++] = a; tris[t++] = c; tris[t++] = b; tris[t++] = b; tris[t++] = c; tris[t++] = d;
                }
            var m = new Mesh { name = "MapTerrain", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.vertices = verts; m.uv = uvs; m.triangles = tris;
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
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
                case MapMode.Terrain: fill = TerrainColor(p.terrain); break;
                case MapMode.Alliance: fill = AllianceColor(owner); break;
                default: fill = owner != null ? owner.color : Color.gray; break;
            }
            pal[id] = fill;
            int idx = owner != null ? Game.countries.IndexOf(owner) + 1 : 0;
            pal[1024 + id] = new Color32((byte)idx, 0, 0, 255);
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
            if (cityGo != null && MapCamera.I != null) cityGo.SetActive(MapCamera.I.dist < 95f);
            if (dirty) RefreshAll();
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
