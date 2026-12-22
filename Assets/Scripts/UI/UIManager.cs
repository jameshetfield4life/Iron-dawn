using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace IronDawn
{
    public class UIManager : MonoBehaviour
    {
        public static UIManager I;
        public HUD hud;
        public MainMenuScreen main;
        public CountrySelectScreen select;
        public PauseScreen pause;
        public FocusScreen focus;
        public ProductionScreen production;
        public DiplomacyScreen diplomacy;
        public DecisionsScreen decisions;
        public EventPopup eventPopup;
        public Canvas canvas;

        void Awake() { I = this; }

        public void Build()
        {
            UIKit.Init();
            hud = gameObject.AddComponent<HUD>(); hud.Build();
            canvas = UIKit.NewCanvas("ScreenCanvas", 30);
            main = new MainMenuScreen(canvas.transform);
            select = new CountrySelectScreen(canvas.transform);
            focus = new FocusScreen(canvas.transform);
            production = new ProductionScreen(canvas.transform);
            diplomacy = new DiplomacyScreen(canvas.transform);
            decisions = new DecisionsScreen(canvas.transform);
            pause = new PauseScreen(canvas.transform);
            eventPopup = new EventPopup(canvas.transform);
            foreach (var s in new ScreenBase[] { main, select, focus, production, diplomacy, decisions, pause, eventPopup }) s.root.SetActive(false);
        }

        public void HideAll()
        {
            foreach (var s in new ScreenBase[] { main, select, focus, production, diplomacy, decisions, pause }) s.root.SetActive(false);
        }

        // ortak modal cerceve
        public static RectTransform Modal(Transform parent, string title, float w, float h, Action onClose, out GameObject rootGo, bool full = false)
        {
            var dim = UIKit.Panel(parent, Theme.Dim, false, "Modal"); UIKit.Stretch(dim.rectTransform);
            rootGo = dim.gameObject;
            var p = UIKit.Panel(dim.transform, Theme.Panel, true, "Frame");
            if (full) { UIKit.Stretch(p.rectTransform, 20, 20, 20, 20); }
            else UIKit.Place(p.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, 0, 0, w, h);
            var top = UIKit.Panel(p.transform, Theme.Accent, false, "Top"); UIKit.Place(top.rectTransform, 0, 1, 0, 1, 0, 0, 0, 6); top.rectTransform.anchorMax = new Vector2(1, 1); top.rectTransform.sizeDelta = new Vector2(0, 6);
            var t = UIKit.Label(p.transform, title, 40, Theme.Accent, TextAnchor.MiddleLeft, FontStyle.Bold); UIKit.Place(t.rectTransform, 0, 1, 0, 1, 28, -14, 1200, 60);
            if (onClose != null)
            {
                var c = UIKit.Btn(p.transform, "Kapat", Theme.BtnDanger, onClose, 28); UIKit.Place((RectTransform)c.transform, 1, 1, 1, 1, -18, -14, 170, 58);
            }
            var body = UIKit.R(p.transform, "Body"); UIKit.Stretch(body, 20, 20, 20, 90);
            return body;
        }
    }

    // ===================== ANA MENU =====================
    public class MainMenuScreen : ScreenBase
    {
        public MainMenuScreen(Transform parent)
        {
            var dim = UIKit.Panel(parent, new Color(0.02f, 0.03f, 0.05f, 0.55f), false, "MainMenu"); UIKit.Stretch(dim.rectTransform); root = dim.gameObject;
            var band = UIKit.Panel(dim.transform, new Color(0.05f, 0.06f, 0.08f, 0.88f), false, "Band"); UIKit.Place(band.rectTransform, 0, 0.5f, 0, 0.5f, 0, 0, 0, 1080); band.rectTransform.anchorMax = new Vector2(0.46f, 0.5f); band.rectTransform.sizeDelta = new Vector2(0, 1100);
            var edge = UIKit.Panel(band.transform, Theme.Accent, false, "Edge"); UIKit.Place(edge.rectTransform, 1, 0.5f, 1, 0.5f, 0, 0, 5, 1100);
            var t1 = UIKit.Label(band.transform, "IRON DAWN", 120, Theme.Accent, TextAnchor.MiddleLeft, FontStyle.Bold); UIKit.Place(t1.rectTransform, 0, 1, 0, 1, 80, -140, 900, 150); t1.horizontalOverflow = HorizontalWrapMode.Overflow;
            var t2 = UIKit.Label(band.transform, "1939  ·  DEMİR ŞAFAK", 40, Theme.Text, TextAnchor.MiddleLeft); UIKit.Place(t2.rectTransform, 0, 1, 0, 1, 84, -280, 900, 60); t2.horizontalOverflow = HorizontalWrapMode.Overflow;
            var t3 = UIKit.Label(band.transform, "İkinci Dünya Savaşı strateji oyunu", 26, Theme.TextDim, TextAnchor.MiddleLeft); UIKit.Place(t3.rectTransform, 0, 1, 0, 1, 86, -335, 900, 40);
            var b1 = UIKit.Btn(band.transform, "Yeni Oyun", Theme.BtnAccent, () => { Hide(); UIManager.I.select.Show(); }, 40); UIKit.Place((RectTransform)b1.transform, 0, 0.5f, 0, 0.5f, 84, 10, 560, 100);
            var b2 = UIKit.Btn(band.transform, "Devam Et", Theme.Btn, () => { if (SaveSystem.HasSave()) { Hide(); GameManager.I.LoadAndStart(); } }, 40); UIKit.Place((RectTransform)b2.transform, 0, 0.5f, 0, 0.5f, 84, -120, 560, 100);
            var b3 = UIKit.Btn(band.transform, "Çıkış", Theme.Btn, () => Application.Quit(), 40); UIKit.Place((RectTransform)b3.transform, 0, 0.5f, 0, 0.5f, 84, -250, 560, 100);
            var v = UIKit.Label(band.transform, "v0.1  ·  Almanya ve Türkiye tam odak ağaçlarıyla", 22, Theme.TextDim, TextAnchor.LowerLeft); UIKit.Place(v.rectTransform, 0, 0, 0, 0, 84, 40, 800, 40);
        }
    }

    // ===================== ULKE SECIMI =====================
    public class CountrySelectScreen : ScreenBase
    {
        string chosen = "GER";
        RectTransform list; Text detail; Text title; Image flag; Button start;
        public CountrySelectScreen(Transform parent)
        {
            GameObject go; var body = UIManager.Modal(parent, "Ülkeni Seç  ·  1 Ocak 1939", 0, 0, () => { Hide(); UIManager.I.main.Show(); }, out go, true); root = go;
            ScrollRect sr; list = UIKit.Scroll(body, true, false, out sr);
            var srt = (RectTransform)sr.transform; srt.anchorMin = Vector2.zero; srt.anchorMax = new Vector2(0.38f, 1); srt.offsetMin = Vector2.zero; srt.offsetMax = Vector2.zero;
            var right = UIKit.Panel(body, Theme.PanelLight, true, "Detail"); right.rectTransform.anchorMin = new Vector2(0.4f, 0); right.rectTransform.anchorMax = Vector2.one; right.rectTransform.offsetMin = right.rectTransform.offsetMax = Vector2.zero;
            flag = UIKit.FlagBox(right.transform, Color.gray, 140, 92); UIKit.Place((RectTransform)flag.transform.parent, 0, 1, 0, 1, 30, -30, 140, 92);
            title = UIKit.Label(right.transform, "", 56, Theme.Text, TextAnchor.MiddleLeft, FontStyle.Bold); UIKit.Place(title.rectTransform, 0, 1, 0, 1, 190, -30, 900, 92);
            detail = UIKit.Label(right.transform, "", 30, Theme.Text, TextAnchor.UpperLeft); UIKit.Place(detail.rectTransform, 0, 1, 0, 1, 34, -150, 1000, 560);
            start = UIKit.Btn(right.transform, "Oyuna Başla", Theme.BtnAccent, () => { Hide(); GameManager.I.StartNewGame(chosen); }, 42); UIKit.Place((RectTransform)start.transform, 1, 0, 1, 0, -30, 30, 520, 100);
        }

        public override void Show() { base.Show(); Build(); }

        void Build()
        {
            UIKit.ClearChildren(list);
            var defs = new List<CountryDef>(CountryDefs.All);
            defs.Sort((a, b) =>
            {
                int sa = a.tree != "GEN" ? 0 : (a.major ? 1 : 2), sb = b.tree != "GEN" ? 0 : (b.major ? 1 : 2);
                return sa != sb ? sa.CompareTo(sb) : string.Compare(a.name, b.name, StringComparison.Ordinal);
            });
            foreach (var d in defs)
            {
                var def = d;
                var row = UIKit.Btn(list, "", def.tag == chosen ? Theme.BtnAccent : Theme.Btn, () => { chosen = def.tag; Build(); }, 24); UIKit.Item((RectTransform)row.transform, 78);
                var f = UIKit.FlagBox(row.transform, U.Hex(def.color), 70, 46); UIKit.Place((RectTransform)f.transform.parent, 0, 0.5f, 0, 0.5f, 14, 0, 70, 46); f.transform.parent.GetComponent<Image>().raycastTarget = false; f.raycastTarget = false;
                var n = UIKit.Label(row.transform, def.name, 30, Theme.Text, TextAnchor.MiddleLeft, FontStyle.Bold); UIKit.Place(n.rectTransform, 0, 0.5f, 0, 0.5f, 100, 12, 380, 40);
                var s = UIKit.Label(row.transform, def.tree != "GEN" ? "TAM ODAK AĞACI" : (def.major ? "Büyük güç" : "Küçük güç"), 19, def.tree != "GEN" ? Theme.Accent : Theme.TextDim, TextAnchor.MiddleLeft); UIKit.Place(s.rectTransform, 0, 0.5f, 0, 0.5f, 100, -16, 380, 28);
            }
            var cd = CountryDefs.Get(chosen);
            flag.color = U.Hex(cd.color); title.text = cd.name;
            string tree = cd.tree != "GEN" ? "Tam, ülkeye özel Odak Ağacı (" + FocusTrees.Tree(cd.tree).list.Count + " odak)" : "Genel Odak Ağacı (12 odak)";
            detail.text = "Lider: " + cd.leader + "\nİdeoloji: " + U.IdeoName(cd.ideology) + "\n\nSivil fabrika: " + cd.civ + "     Askeri fabrika: " + cd.mil +
                "\nBaşlangıç tümenleri: " + cd.inf + " piyade, " + cd.arm + " zırhlı, " + cd.air + " hava\nİnsan gücü: " + U.Num(cd.manpower * 1000f) +
                "\n\n" + tree + "\n\n" + Blurb(cd.tag);
            var ctry = Game.C(chosen);
            if (MapRenderer.I != null && Game.inGame) { }
        }

        static string Blurb(string tag)
        {
            switch (tag)
            {
                case "GER": return "Yeniden silahlanan Reich, Versay düzenini yıkmak üzere. Yıldırım savaşı, Luftwaffe ve Çelik Pakt: tarih senin elinde.";
                case "TUR": return "Genç cumhuriyet, dünya yeniden yanarken tarafsızlık, ittifak ve toprak talepleri arasında bir yol çizmek zorunda. Boğazlar senin kontrolünde.";
                case "SOV": return "Dünyanın en büyük ordusu ve devasa sanayi. Almanya ile paktı kullan ya da onu aşıp doğuya hamle yap.";
                case "ENG": return "Deniz aşırı imparatorluk, Avrupa'nın dengesini korumak zorunda.";
                case "FRA": return "Maginot Hattı'nın arkasında bekleyen büyük bir ordu.";
                case "ITA": return "Akdeniz'i 'Mare Nostrum' yapma hayali.";
                default: return "Zor bir dünya düzeninde ayakta kalmaya çalışan bir ulus.";
            }
        }
    }

    // ===================== DURAKLATMA MENUSU =====================
    public class PauseScreen : ScreenBase
    {
        public PauseScreen(Transform parent)
        {
            GameObject go; var body = UIManager.Modal(parent, "Menü", 700, 700, () => Hide(), out go); root = go;
            string[] names = { "Devam Et", "Oyunu Kaydet", "Kayıtlı Oyunu Yükle", "Ana Menü" };
            Action[] acts = { () => Hide(), () => { SaveSystem.Save(); HUD.I.Toast("Oyun kaydedildi.", 1); Hide(); }, () => { if (SaveSystem.HasSave()) { Hide(); GameManager.I.LoadAndStart(); } else HUD.I.Toast("Kayıt bulunamadı.", 2); }, () => { Hide(); GameManager.I.ToMainMenu(); } };
            for (int i = 0; i < 4; i++)
            {
                var b = UIKit.Btn(body, names[i], i == 3 ? Theme.BtnDanger : Theme.Btn, acts[i], 34);
                UIKit.Place((RectTransform)b.transform, 0.5f, 1, 0.5f, 1, 0, -20 - i * 130, 560, 106);
            }
        }
        public override void Show() { base.Show(); GameManager.I.SetModal(true); }
        public override void Hide() { base.Hide(); GameManager.I.SetModal(false); }
    }

    // ===================== OLAY PENCERESI =====================
    public class EventPopup : ScreenBase
    {
        Text title, desc; RectTransform opts; GameEvent cur; Country cc;
        Queue<KeyValuePair<GameEvent, Country>> queue = new Queue<KeyValuePair<GameEvent, Country>>();
        public EventPopup(Transform parent)
        {
            GameObject go; var body = UIManager.Modal(parent, "", 1100, 760, null, out go); root = go;
            var frame = body.parent;
            title = UIKit.Label(frame, "", 46, Theme.Accent, TextAnchor.MiddleCenter, FontStyle.Bold); UIKit.Place(title.rectTransform, 0.5f, 1, 0.5f, 1, 0, -26, 1000, 80);
            var band = UIKit.Panel(frame, new Color(0.3f, 0.12f, 0.1f, 1f), false, "Band"); UIKit.Place(band.rectTransform, 0.5f, 1, 0.5f, 1, 0, -112, 1040, 10);
            desc = UIKit.Label(frame, "", 30, Theme.Text, TextAnchor.UpperLeft); UIKit.Place(desc.rectTransform, 0.5f, 1, 0.5f, 1, 0, -140, 980, 280);
            opts = UIKit.R(frame, "Opts"); UIKit.Place(opts, 0.5f, 0, 0.5f, 0, 0, 30, 980, 260);
            var vl = opts.gameObject.AddComponent<VerticalLayoutGroup>(); vl.spacing = 10; vl.childControlHeight = true; vl.childControlWidth = true; vl.childForceExpandHeight = false; vl.childAlignment = TextAnchor.LowerCenter;
        }

        public void Enqueue(GameEvent e, Country c)
        {
            queue.Enqueue(new KeyValuePair<GameEvent, Country>(e, c));
            if (!Visible) Next();
        }

        void Next()
        {
            if (queue.Count == 0) { Hide(); return; }
            var kv = queue.Dequeue(); cur = kv.Key; cc = kv.Value;
            root.SetActive(true); root.transform.SetAsLastSibling(); GameManager.I.SetModal(true);
            title.text = cur.title; desc.text = cur.desc;
            UIKit.ClearChildren(opts);
            for (int i = 0; i < cur.options.Count; i++)
            {
                int oi = i; var o = cur.options[i];
                var sb = new System.Text.StringBuilder(o.text);
                var b = UIKit.Btn(opts, "", Theme.Btn, () => { Events.Choose(cur, oi, cc); Next(); }, 28); UIKit.Item((RectTransform)b.transform, 96);
                var t = UIKit.Label(b.transform, o.text, 28, Theme.Text, TextAnchor.UpperLeft, FontStyle.Bold); UIKit.Stretch(t.rectTransform, 20, 8, 20, 6); 
                var fx = new System.Text.StringBuilder(); foreach (var e in o.effects) if (e.text != null) { if (fx.Length > 0) fx.Append("  ·  "); fx.Append(e.text); }
                var s = UIKit.Label(b.transform, fx.ToString(), 20, Theme.TextDim, TextAnchor.LowerLeft); UIKit.Stretch(s.rectTransform, 20, 6, 20, 40);
                t.rectTransform.offsetMin = new Vector2(20, 40);
            }
        }
        public override void Hide() { base.Hide(); GameManager.I.SetModal(false); }
    }
}
