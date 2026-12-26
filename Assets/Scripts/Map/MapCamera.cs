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
        public float dist = 60f, yaw = 0f;
        Vector3 goalTarget; float goalDist = 60f;
        public bool inputEnabled = true;
        public bool autoOrbit;
        public Action<Vector2> OnTap;
        public const float MinDist = 6f, MaxDist = 190f;

        // dokunma durumu
        bool tracking, overUI; Vector2 startPos, lastPos; float startTime; bool moved;
        float prevPinch, prevAngle, twist; bool twisting;
        Vector2 prevMid; Vector3 velocity;

        public float Zoom01 { get { return Mathf.InverseLerp(MinDist, MaxDist, dist); } }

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
            if (d > 0) goalDist = Mathf.Clamp(d, MinDist, MaxDist);
        }

        void LateUpdate()
        {
            if (cam == null) return;
            if (autoOrbit) { yaw += Time.unscaledDeltaTime * 2.5f; }
            else if (inputEnabled) HandleInput();
            // kaydirma sonrasi yumusak atalet
            if (!tracking && Input.touchCount == 0 && velocity.sqrMagnitude > 0.01f)
            {
                float dt = Time.unscaledDeltaTime;
                goalTarget += velocity * dt; target += velocity * dt;
                velocity *= Mathf.Exp(-5f * dt);
            }
            Apply(false);
        }

        void Apply(bool snap)
        {
            float hw = MapData.W * MapData.Scale * 0.5f, hh = MapData.H * MapData.Scale * 0.5f;
            goalTarget.x = Mathf.Clamp(goalTarget.x, -hw, hw); goalTarget.z = Mathf.Clamp(goalTarget.z, -hh, hh);
            goalDist = Mathf.Clamp(goalDist, MinDist, MaxDist);
            float k = snap ? 1f : 1f - Mathf.Exp(-9f * Time.unscaledDeltaTime);
            target = Vector3.Lerp(target, goalTarget, k); dist = Mathf.Lerp(dist, goalDist, k);
            Place();
            if (MapRenderer.I != null) MapRenderer.I.SetBorderWidth(Mathf.Clamp(dist * 0.03f, 0.8f, 2.6f));
        }

        void Place()
        {
            float pitch = Mathf.Lerp(44f, 72f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(MinDist, 120f, dist)));
            var rot = Quaternion.Euler(pitch, yaw, 0);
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
            var d = a - b;
            target += d; goalTarget = target;
            Place();
            return d;
        }

        // yakinlastirma parmaklarin ortasindaki noktaya dogru
        void ZoomAt(float factor, Vector2 screen)
        {
            Vector3 before, after;
            bool ok = MapRenderer.Raycast(cam, screen, out before);
            dist = goalDist = Mathf.Clamp(dist * factor, MinDist, MaxDist);
            Place();
            if (ok && MapRenderer.Raycast(cam, screen, out after)) { target += before - after; Place(); }
            goalTarget = target;
        }

        void HandleInput()
        {
            if (Input.touchCount >= 2)
            {
                var t0 = Input.GetTouch(0); var t1 = Input.GetTouch(1);
                float pinch = Vector2.Distance(t0.position, t1.position);
                Vector2 mid = (t0.position + t1.position) * 0.5f;
                Vector2 dv = t1.position - t0.position; float ang = Mathf.Atan2(dv.y, dv.x) * Mathf.Rad2Deg;
                velocity = Vector3.zero;
                if (t1.phase == TouchPhase.Began || t0.phase == TouchPhase.Began) { twist = 0f; twisting = false; }
                else if (prevPinch > 1f && pinch > 1f)
                {
                    Pan(prevMid, mid);
                    ZoomAt(prevPinch / pinch, mid);
                    // istem disi donmeyi onlemek icin belirgin bir cevirme gerekir
                    float da = Mathf.DeltaAngle(prevAngle, ang);
                    twist += da; if (Mathf.Abs(twist) > 14f) twisting = true;
                    if (twisting) yaw -= da;
                }
                prevPinch = pinch; prevAngle = ang; prevMid = mid;
                tracking = false; return;
            }
            prevPinch = 0f;
            if (Input.touchCount == 1)
            {
                var t = Input.GetTouch(0);
                if (t.phase == TouchPhase.Began) Begin(t.position, OverUI(t.fingerId));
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
            if (Input.GetMouseButton(1)) yaw += Input.GetAxis("Mouse X") * 3f;
        }

        void Begin(Vector2 p, bool ui) { tracking = !ui; overUI = ui; startPos = lastPos = p; startTime = Time.unscaledTime; moved = false; velocity = Vector3.zero; if (!ui) { goalTarget = target; goalDist = dist; } }

        void Drag(Vector2 p)
        {
            if (!moved && (p - startPos).magnitude > 18f) { moved = true; lastPos = p; }
            if (moved)
            {
                var d = Pan(lastPos, p);
                float dt = Mathf.Max(0.001f, Time.unscaledDeltaTime);
                velocity = Vector3.Lerp(velocity, d / dt, 0.4f);
                velocity = Vector3.ClampMagnitude(velocity, dist * 3f);
            }
            lastPos = p;
        }

        void End(Vector2 p, bool ok)
        {
            if (tracking && ok && !moved && Time.unscaledTime - startTime < 0.45f && OnTap != null) OnTap(p);
            tracking = false;
        }
    }
}
