using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace IronDawn
{
    public class MapCamera : MonoBehaviour
    {
        public static MapCamera I;
        public Camera cam;
        public Vector3 target = Vector3.zero;
        public float dist = 60f;
        Vector3 goalTarget; float goalDist = 60f;
        public bool inputEnabled = true;
        public bool autoOrbit;
        public Action<Vector2> OnTap;
        // cizim modu (taarruz oku / alan secimi): tek parmak haritayi kaydirmak yerine buraya gider
        public Action<Vector2, Vector2, bool> Capture;
        public const float MinDist = 9f;
        const float HalfFov = 20f, Edge = 2f;
        float lastMoveTime; int lastTouches;

        // dokunma durumu
        bool tracking, overUI; Vector2 startPos, lastPos; float startTime; bool moved;
        float prevPinch;
        Vector2 prevMid; Vector3 velocity;

                void Awake() { I = this; }

        public void Init()
        {
            var go = new GameObject("MapCamera");
            cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.05f, 0.07f, 0.1f);
            cam.nearClipPlane = 0.5f; cam.farClipPlane = 400f; cam.fieldOfView = 40f;
            go.tag = "MainCamera";
            go.transform.SetParent(transform, false);
            goalTarget = target; goalDist = dist;
            Apply(true);
        }

        public void FocusOn(Vector3 p, float d = -1f)
        {
            goalTarget = new Vector3(p.x, 0, p.z);
            if (d > 0) goalDist = d;
        }

        void LateUpdate()
        {
            if (cam == null) return;
            float dt = Time.unscaledDeltaTime;
            if (autoOrbit) goalTarget.x += dt * 1.2f; // ana menude harita yavasca kayar
            else if (inputEnabled) HandleInput();
            // kaydirma sonrasi kisa atalet
            if (!tracking && Input.touchCount == 0 && velocity.sqrMagnitude > 0.05f)
            {
                goalTarget += velocity * dt; target += velocity * dt;
                velocity *= Mathf.Exp(-7f * dt);
            }
            Apply(false);
        }

        void Apply(bool snap)
        {
            float k = snap ? 1f : 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime);
            goalDist = FitDist(goalDist);
            goalTarget = Clamp(goalTarget, goalDist);
            target = Vector3.Lerp(target, goalTarget, k); dist = Mathf.Lerp(dist, goalDist, k);
            Place();
            if (MapRenderer.I != null) MapRenderer.I.SetBorderWidth(Mathf.Clamp(dist * 0.02f, 0.8f, 2.4f));
        }

        // yakinda hafif egik (3D), uzaklasinca tam tepeden (2D harita)
        static float Pitch(float d) { return Mathf.Lerp(62f, 90f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(16f, 55f, d))); }

        // kameranin zeminde gordugu alan (hedefe gore)
        void Footprint(float d, out float south, out float north, out float halfW)
        {
            float p = Pitch(d) * Mathf.Deg2Rad, a = HalfFov * Mathf.Deg2Rad;
            float height = d * Mathf.Sin(p), back = d * Mathf.Cos(p);
            north = height / Mathf.Tan(p - a) - back;
            south = height / Mathf.Tan(p + a) - back;
            halfW = height / Mathf.Sin(p - a) * Mathf.Cos(a) * Mathf.Tan(a) * cam.aspect;
        }

        static float HalfMapW { get { return MapData.W * MapData.Scale * 0.5f - Edge; } }
        static float HalfMapH { get { return MapData.H * MapData.Scale * 0.5f - Edge; } }

        // harita disi hic gorunmeyecek kadar uzaklasilabilir
        float FitDist(float d)
        {
            d = Mathf.Max(MinDist, Mathf.Min(d, 600f));
            for (int i = 0; i < 80 && d > MinDist; i++)
            {
                float s, n, w; Footprint(d, out s, out n, out w);
                if (w <= HalfMapW && n - s <= HalfMapH * 2f) break;
                d *= 0.98f;
            }
            return d;
        }

        Vector3 Clamp(Vector3 t, float d)
        {
            float s, n, w; Footprint(d, out s, out n, out w);
            float mx = Mathf.Max(0f, HalfMapW - w);
            t.x = Mathf.Clamp(t.x, -mx, mx);
            float lo = -HalfMapH - s, hi = HalfMapH - n;
            t.z = lo > hi ? (lo + hi) * 0.5f : Mathf.Clamp(t.z, lo, hi);
            return t;
        }

        void Place()
        {
            var rot = Quaternion.Euler(Pitch(dist), 0f, 0f);
            cam.transform.rotation = rot;
            cam.transform.position = target - rot * Vector3.forward * dist;
        }

        static bool OverUI(int fingerId)
        {
            var es = EventSystem.current; if (es == null) return false;
            return fingerId < -1 ? es.IsPointerOverGameObject() : es.IsPointerOverGameObject(fingerId);
        }

        // parmagin altindaki harita noktasi parmakla birlikte hareket eder (gecikmesiz)
        Vector3 Pan(Vector2 from, Vector2 to)
        {
            Vector3 a, b;
            if (!MapRenderer.Raycast(cam, from, out a) || !MapRenderer.Raycast(cam, to, out b)) return Vector3.zero;
            var before = target;
            target = Clamp(target + (a - b), dist); goalTarget = target;
            Place();
            return target - before;
        }

        // yakinlastirma parmaklarin ortasindaki noktaya dogru
        void ZoomAt(float factor, Vector2 screen)
        {
            Vector3 before, after;
            bool ok = MapRenderer.Raycast(cam, screen, out before);
            dist = goalDist = FitDist(dist * factor);
            Place();
            if (ok && MapRenderer.Raycast(cam, screen, out after)) target += before - after;
            target = goalTarget = Clamp(target, dist);
            Place();
        }

        void HandleInput()
        {
            if (Input.touchCount >= 2)
            {
                var t0 = Input.GetTouch(0); var t1 = Input.GetTouch(1);
                float pinch = Vector2.Distance(t0.position, t1.position);
                Vector2 mid = (t0.position + t1.position) * 0.5f;
                velocity = Vector3.zero;
                if (lastTouches >= 2 && prevPinch > 1f && pinch > 1f && t0.phase != TouchPhase.Ended && t1.phase != TouchPhase.Ended)
                {
                    Pan(prevMid, mid);
                    ZoomAt(prevPinch / pinch, mid);
                }
                prevPinch = pinch; prevMid = mid; lastTouches = Input.touchCount;
                tracking = false; return;
            }
            prevPinch = 0f;
            int previous = lastTouches; lastTouches = Input.touchCount;
            if (Input.touchCount == 1)
            {
                var t = Input.GetTouch(0);
                if (t.phase == TouchPhase.Began) Begin(t.position, OverUI(t.fingerId));
                else if (previous >= 2) { Begin(t.position, false); moved = true; } // yakinlastirmadan sonra kaydirmaya devam
                else if (tracking && (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)) Drag(t.position);
                else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) End(t.position, t.phase == TouchPhase.Ended);
                return;
            }
        // fare (editor / masaustu)
            if (Input.GetMouseButtonDown(0)) Begin(Input.mousePosition, OverUI(-100));
            else if (Input.GetMouseButton(0) && tracking) Drag(Input.mousePosition);
            else if (Input.GetMouseButtonUp(0)) End(Input.mousePosition, true);
            float sc = Input.mouseScrollDelta.y;
            if (Mathf.Abs(sc) > 0.01f && !OverUI(-100)) goalDist *= Mathf.Pow(0.9f, sc);
        }

        void Begin(Vector2 p, bool ui) { tracking = !ui; overUI = ui; startPos = lastPos = p; startTime = Time.unscaledTime; moved = false; velocity = Vector3.zero; if (!ui) { goalTarget = target; goalDist = dist; } }

        void Drag(Vector2 p)
        {
            if (Capture != null) { moved = true; velocity = Vector3.zero; Capture(startPos, p, false); return; }
            float slop = Mathf.Max(24f, Screen.dpi * 0.08f);
            if (!moved && (p - startPos).magnitude > slop) { moved = true; lastPos = p; }
            if (moved)
            {
                var d = Pan(lastPos, p);
                if ((p - lastPos).sqrMagnitude > 4f) lastMoveTime = Time.unscaledTime;
                float dt = Mathf.Max(0.008f, Time.unscaledDeltaTime);
                velocity = Vector3.ClampMagnitude(Vector3.Lerp(velocity, d / dt, 0.35f), dist * 2f);
            }
            lastPos = p;
        }

        void End(Vector2 p, bool ok)
        {
            // parmak durup kalktiysa harita kaymasin
            if (Time.unscaledTime - lastMoveTime > 0.08f) velocity = Vector3.zero;
            if (Capture != null) { if (tracking && ok) Capture(startPos, p, true); tracking = false; return; }
            if (tracking && ok && !moved && Time.unscaledTime - startTime < 0.6f && OnTap != null) OnTap(p);
            tracking = false;
        }
    }
}
