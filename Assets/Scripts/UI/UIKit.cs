using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace IronDawn
{
    public static class Theme
    {
        public static readonly Color Bg = new Color(0.075f, 0.09f, 0.105f, 0.97f);
        public static readonly Color Panel = new Color(0.115f, 0.14f, 0.16f, 0.97f);
        public static readonly Color PanelLight = new Color(0.17f, 0.20f, 0.23f, 0.98f);
        public static readonly Color Accent = new Color(0.86f, 0.66f, 0.26f, 1f);
        public static readonly Color AccentDim = new Color(0.55f, 0.43f, 0.2f, 1f);
        public static readonly Color Text = new Color(0.94f, 0.91f, 0.82f, 1f);
        public static readonly Color TextDim = new Color(0.66f, 0.66f, 0.62f, 1f);
        public static readonly Color Good = new Color(0.45f, 0.82f, 0.48f, 1f);
        public static readonly Color Bad = new Color(0.92f, 0.38f, 0.32f, 1f);
        public static readonly Color Btn = new Color(0.20f, 0.26f, 0.31f, 1f);
        public static readonly Color BtnAccent = new Color(0.78f, 0.58f, 0.2f, 1f);
        public static readonly Color BtnDanger = new Color(0.62f, 0.2f, 0.18f, 1f);
        public static readonly Color Dim = new Color(0, 0, 0, 0.55f);
    }

    public static class UIKit
    {
        public static Font font;
        public static Sprite round;

        public static void Init()
        {
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 24);
            }
            if (round == null) round = MakeRound(32, 8);
            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>(); es.AddComponent<StandaloneInputModule>();
                UnityEngine.Object.DontDestroyOnLoad(es);
            }
        }

        static Sprite MakeRound(int size, int r)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, r, size - r), cy = Mathf.Clamp(y + 0.5f, r, size - r);
                    float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                    float a = Mathf.Clamp01(r - d + 0.5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
        }

        public static Canvas NewCanvas(string name, int order)
        {
            var go = new GameObject(name);
            var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = order;
            var s = go.AddComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1680, 945); s.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return c;
        }

        public static RectTransform R(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>(); rt.SetParent(parent, false); return rt;
        }

        public static void Stretch(RectTransform rt, float l = 0, float b = 0, float r = 0, float t = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
        }

        public static void Place(RectTransform rt, float ax, float ay, float px, float py, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(ax, ay); rt.pivot = new Vector2(px, py);
            rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h);
        }

        public static Image Panel(Transform parent, Color c, bool rounded = true, string name = "Panel")
        {
            var rt = R(parent, name); var img = rt.gameObject.AddComponent<Image>();
            img.color = c;
            if (rounded) { img.sprite = round; img.type = Image.Type.Sliced; }
            return img;
        }

        public static Text Label(Transform parent, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleLeft, FontStyle fs = FontStyle.Normal)
        {
            var rt = R(parent, "Label"); var t = rt.gameObject.AddComponent<Text>();
            t.font = font; t.text = s; t.fontSize = size; t.color = c; t.alignment = a; t.fontStyle = fs;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate; t.raycastTarget = false;
            t.resizeTextForBestFit = false;
            return t;
        }

        public static Text Outlined(Text t) { var o = t.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0, 0, 0, 0.9f); o.effectDistance = new Vector2(1.5f, -1.5f); return t; }

        public static Button Btn(Transform parent, string label, Color c, Action onClick, int fs = 28, string name = "Btn")
        {
            var img = Panel(parent, c, true, name);
            var b = img.gameObject.AddComponent<Button>(); b.targetGraphic = img;
            var cb = b.colors; cb.normalColor = Color.white; cb.highlightedColor = new Color(1.1f, 1.1f, 1.1f); cb.pressedColor = new Color(0.7f, 0.7f, 0.7f); cb.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f); b.colors = cb;
            if (onClick != null) b.onClick.AddListener(() => { Sfx.Play("click", 0.7f); onClick(); });
            if (!string.IsNullOrEmpty(label))
            {
                var t = Label(img.transform, label, fs, Theme.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
                Stretch(t.rectTransform, 6, 2, 6, 2); t.name = "Text";
            }
            return b;
        }

        static readonly System.Collections.Generic.Dictionary<string, Texture2D> icons = new System.Collections.Generic.Dictionary<string, Texture2D>();
        public static Texture2D IconTex(string name)
        {
            Texture2D t;
            if (icons.TryGetValue(name, out t)) return t;
            var ta = Resources.Load<TextAsset>("Icons/" + name);
            if (ta != null) { t = new Texture2D(2, 2, TextureFormat.RGBA32, true); t.LoadImage(ta.bytes); t.wrapMode = TextureWrapMode.Clamp; }
            icons[name] = t;
            return t;
        }

        public static RawImage Icon(Transform parent, string name, Color c)
        {
            var rt = R(parent, "Icon"); var r = rt.gameObject.AddComponent<RawImage>();
            r.texture = IconTex(name); r.color = c; r.raycastTarget = false;
            return r;
        }

        // altin cerceveli ulke bayragi; SetFlag ile degistirilir
        static readonly Dictionary<string, Texture2D> pictures = new Dictionary<string, Texture2D>();
        public static Texture2D Picture(string path)
        {
            Texture2D t;
            if (pictures.TryGetValue(path, out t) && t != null) return t;
            var ta = Resources.Load<TextAsset>(path);
            t = new Texture2D(2, 2, TextureFormat.RGBA32, true);
            if (ta != null) t.LoadImage(ta.bytes);
            t.wrapMode = TextureWrapMode.Clamp;
            pictures[path] = t;
            return t;
        }

        public static RawImage Flag(Transform parent, string tag, float w, float h)
        {
            var border = Panel(parent, Theme.Accent, false, "Flag"); border.raycastTarget = false;
            var rt = R(border.transform, "Tex"); Stretch(rt, 3, 3, 3, 3);
            var img = rt.gameObject.AddComponent<RawImage>(); img.raycastTarget = false;
            border.rectTransform.sizeDelta = new Vector2(w, h);
            SetFlag(img, tag);
            return img;
        }
        public static void SetFlag(RawImage img, string tag) { var t = Flags.Get(tag); img.texture = t; img.color = t != null ? Color.white : Color.gray; }
        public static void PlaceFlag(RawImage img, float ax, float ay, float px, float py, float x, float y, float w, float h) { Place((RectTransform)img.transform.parent, ax, ay, px, py, x, y, w, h); }

        // ikon ustte, yazi altta (mobil buyuk dugme)
        public static Button IconBtn(Transform parent, string icon, string label, Color c, Action onClick, float iconSize = 52, int fs = 20)
        {
            var b = Btn(parent, "", c, onClick);
            var i = Icon(b.transform, icon, Theme.Text);
            bool hasText = !string.IsNullOrEmpty(label);
            Place(i.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, 0, hasText ? 12 : 0, iconSize, iconSize);
            if (hasText)
            {
                var t = Label(b.transform, label, fs, Theme.Text, TextAnchor.LowerCenter, FontStyle.Bold); Stretch(t.rectTransform, 2, 6, 2, 2); t.name = "Text";
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            return b;
        }

        public static void SetText(Button b, string s)
        {
            var t = b.transform.Find("Text");
            if (t == null)
            {
                // bos etiketle olusturulan dugmeye yazi ekle
                var l = Label(b.transform, s, 21, Theme.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
                Stretch(l.rectTransform, 6, 2, 6, 2); l.name = "Text";
                return;
            }
            t.GetComponent<Text>().text = s;
        }

        public static Image Bar(Transform parent, Color bg, Color fill, out Image fillImg)
        {
            var back = Panel(parent, bg, true, "Bar");
            fillImg = Panel(back.transform, fill, true, "Fill");
            fillImg.rectTransform.anchorMin = Vector2.zero; fillImg.rectTransform.anchorMax = new Vector2(0, 1); fillImg.rectTransform.offsetMin = fillImg.rectTransform.offsetMax = Vector2.zero; fillImg.rectTransform.pivot = new Vector2(0, 0.5f);
            return back;
        }

        public static void SetBar(Image fill, float f)
        {
            f = Mathf.Clamp01(f);
            fill.rectTransform.anchorMax = new Vector2(f, 1);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
        }

        // scroll gorunumu: icerigi dondurur
        public static RectTransform Scroll(Transform parent, bool vertical, bool horizontal, out ScrollRect sr, bool autoSize = true)
        {
            var rt = R(parent, "Scroll"); sr = rt.gameObject.AddComponent<ScrollRect>();
            var bg = rt.gameObject.AddComponent<Image>(); bg.color = new Color(0, 0, 0, 0.001f);
            var vp = R(rt, "Viewport"); Stretch(vp); vp.gameObject.AddComponent<RectMask2D>();
            var content = R(vp, "Content");
            sr.viewport = vp; sr.content = content; sr.vertical = vertical; sr.horizontal = horizontal;
            sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 40f; sr.inertia = true;
            if (vertical && !horizontal)
            {
                content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1);
                content.offsetMin = new Vector2(0, 0); content.offsetMax = new Vector2(0, 0);
                if (autoSize)
                {
                    var vl = content.gameObject.AddComponent<VerticalLayoutGroup>(); vl.spacing = 8; vl.padding = new RectOffset(6, 6, 6, 6);
                    vl.childControlHeight = true; vl.childControlWidth = true; vl.childForceExpandHeight = false; vl.childForceExpandWidth = true;
                    var fit = content.gameObject.AddComponent<ContentSizeFitter>(); fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                }
            }
            else
            {
                content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(0, 1); content.pivot = new Vector2(0, 1);
            }
            return content;
        }

        public static LayoutElement Item(RectTransform rt, float h, float w = -1)
        {
            var le = rt.gameObject.GetComponent<LayoutElement>() ?? rt.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = h; if (w > 0) le.preferredWidth = w; return le;
        }

        public static void ClearChildren(Transform t) { for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject); }

        public static Image FlagBox(Transform parent, Color c, float w, float h)
        {
            var border = Panel(parent, Theme.Accent, false, "Flag");
            var inner = Panel(border.transform, c, false, "Inner"); Stretch(inner.rectTransform, 3, 3, 3, 3);
            border.rectTransform.sizeDelta = new Vector2(w, h);
            return inner;
        }

        public static void ApplySafeArea(RectTransform rt)
        {
            var sa = Screen.safeArea;
            rt.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
            rt.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }

    public abstract class ScreenBase
    {
        public GameObject root;
        public bool Visible { get { return root != null && root.activeSelf; } }
        public virtual void Show() { root.SetActive(true); root.transform.SetAsLastSibling(); Refresh(); }
        public virtual void Hide() { root.SetActive(false); }
        public virtual void Refresh() { }
        public void Toggle() { if (Visible) Hide(); else Show(); }
    }
}
