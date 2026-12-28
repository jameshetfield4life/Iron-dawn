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
        public PeaceScreen peace;
        public EventPopup eventPopup;
        public ManageScreen manage;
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
            peace = new PeaceScreen(canvas.transform);
            pause = new PauseScreen(canvas.transform);
            manage = new ManageScreen(canvas.transform);
            eventPopup = new EventPopup(canvas.transform);
            foreach (var s in new ScreenBase[] { main, select, focus, production, diplomacy, decisions, peace, pause, manage, eventPopup }) s.root.SetActive(false);
        }

        public void HideAll()
        {
            foreach (var s in new ScreenBase[] { main, select, focus, production, diplomacy, decisions, peace, pause, manage }) s.root.SetActive(false);
        }

        // ortak modal cerceve
        public static RectTransform Modal(Transform parent, string title, float w, float h, Action onClose, out GameObject rootGo, bool full = false)
        {
            var dim = UIKit.Panel(parent, Theme.Dim, false, "Modal"); UIKit.Stretch(dim.rectTransform);
            rootGo = dim.gameObject;
            var safe = UIKit.R(dim.transform, "Safe"); UIKit.ApplySafeArea(safe);
            var p = UIKit.Panel(safe, Theme.Panel, true, "Frame");
            if (full) { UIKit.Stretch(p.rectTransform, 12, 12, 12, 12); }
            else UIKit.Place(p.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, 0, 0, w, h);
            var top = UIKit.Panel(p.transform, Theme.Accent, false, "Top"); UIKit.Place(top.rectTransform, 0, 1, 0, 1, 0, 0, 0, 6); top.rectTransform.anchorMax = new Vector2(1, 1); top.rectTransform.sizeDelta = new Vector2(0, 6);
            var t = UIKit.Label(p.transform, title, 40, Theme.Accent, TextAnchor.MiddleLeft, FontStyle.Bold); UIKit.Place(t.rectTransform, 0, 1, 0, 1, 28, -14, 1200, 60); t.name = "Title";
            if (onClose != null)
            {
                var c = UIKit.IconBtn(p.transform, "close", null, Theme.BtnDanger, onClose, 34); UIKit.Place((RectTransform)c.transform, 1, 1, 1, 1, -12, -12, 96, 68);
            }
            var body = UIKit.R(p.transform, "Body"); UIKit.Stretch(body, 20, 20, 20, 90);
            return body;
        }
    }

    // ===================== ANA MENU =====================
    public class MainMenuScreen : ScreenBase
    {
        Button bCont, bSfx, bMus;
        public MainMenuScreen(Transform parent)
        {
            var dim = UIKit.Panel(parent, new Color(0.02f, 0.03f, 0.05f, 0.5f), false, "MainMenu"); UIKit.Stretch(dim.rectTransform); root = dim.gameObject;
            var safe = UIKit.R(dim.transform, "Safe"); UIKit.ApplySafeArea(safe);
            var col = UIKit.Panel(safe, new Color(0.05f, 0.06f, 0.08f, 0.9f), true, "Column"); UIKit.Place(col.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, 0, 0, 760, 830);
            var top = UIKit.Panel(col.transform, Theme.Accent, false, "Edge"); UIKit.Place(top.rectTransform, 0.5f, 1, 0.5f, 1, 0, 0, 740, 5);
            var logoTex = UIKit.Picture("Icons/logo");
            var lrt = UIKit.R(col.transform, "Logo"); UIKit.Place(lrt, 0.5f, 1, 0.5f, 1, -284, -12, 176, 176);
            var logo = lrt.gameObject.AddComponent<RawImage>(); logo.texture = logoTex; logo.raycastTarget = false;
            var t1 = UIKit.Label(col.transform, "IRON DAWN", 82, Theme.Accent, TextAnchor.MiddleCenter, FontStyle.Bold); UIKit.Place(t1.rectTransform, 0.5f, 1, 0.5f, 1, 88, -30, 540, 100); t1.horizontalOverflow = HorizontalWrapMode.Overflow; UIKit.Outlined(t1);
            var t2 = UIKit.Label(col.transform, "DEMİR ŞAFAK  ·  1939", 30, Theme.Text, TextAnchor.MiddleCenter); UIKit.Place(t2.rectTransform, 0.5f, 1, 0.5f, 1, 88, -134, 540, 40);
            string[] tags = { "GER", "TUR", "ENG", "FRA", "SOV", "USA", "JAP", "ITA" };
            for (int i = 0; i < tags.Length; i++)
            {
                var f = UIKit.Flag(col.transform, tags[i], 76, 52);
                UIKit.PlaceFlag(f, 0.5f, 1, 0.5f, 1, (i - 3.5f) * 86f, -198, 76, 52);
            }
            var b1 = UIKit.Btn(col.transform, "YENİ OYUN", Theme.BtnAccent, () => { Hide(); UIManager.I.select.Show(); }, 42); UIKit.Place((RectTransform)b1.transform, 0.5f, 1, 0.5f, 1, 0, -278, 620, 124);
            bCont = UIKit.Btn(col.transform, "DEVAM ET", Theme.Btn, () => { if (SaveSystem.HasSave()) { Hide(); GameManager.I.LoadAndStart(SaveSystem.Newest()); } }, 40); UIKit.Place((RectTransform)bCont.transform, 0.5f, 1, 0.5f, 1, 0, -418, 620, 124);
            bSfx = UIKit.IconBtn(col.transform, "sound", "Ses: Açık", Theme.Btn, () => { Sfx.ToggleSound(); if (DevTools.SoundTap()) Sfx.ToggleSound(); Refresh(); }, 46); UIKit.Place((RectTransform)bSfx.transform, 0.5f, 1, 0.5f, 1, -158, -558, 304, 112);
            bMus = UIKit.IconBtn(col.transform, "music", "Müzik: Açık", Theme.Btn, () => { Sfx.ToggleMusic(); Refresh(); }, 46); UIKit.Place((RectTransform)bMus.transform, 0.5f, 1, 0.5f, 1, 158, -558, 304, 112);
            var b3 = UIKit.Btn(col.transform, "Çıkış", Theme.BtnDanger, () => Application.Quit(), 30); UIKit.Place((RectTransform)b3.transform, 0.5f, 1, 0.5f, 1, 0, -686, 620, 80);
            var v = UIKit.Label(col.transform, "v0.5.0  ·  Tüm dünya  ·  8 özel odak ağacı", 19, Theme.TextDim, TextAnchor.MiddleCenter); UIKit.Place(v.rectTransform, 0.5f, 0, 0.5f, 0, 0, 14, 740, 30);
        }

        public override void Refresh()
        {
            bCont.interactable = SaveSystem.HasSave();
            UIKit.SetText(bSfx, "Ses: " + (Sfx.SoundOn ? "Açık" : "Kapalı"));
            UIKit.SetText(bMus, "Müzik: " + (Sfx.MusicOn ? "Açık" : "Kapalı"));
        }
    }

    // ===================== ULKE SECIMI =====================
    public class CountrySelectScreen : ScreenBase
    {
        string chosen = "GER"; bool historical = true; Button bHist, bAlt;
        RectTransform list; Text detail; Text title; RawImage flag; Button start;
        public CountrySelectScreen(Transform parent)
        {
            GameObject go; var body = UIManager.Modal(parent, "Ülkeni Seç  ·  1 Ocak 1939", 0, 0, () => { Hide(); UIManager.I.main.Show(); }, out go, true); root = go;
            ScrollRect sr; list = UIKit.Scroll(body, true, false, out sr, false);
            var srt = (RectTransform)sr.transform; srt.anchorMin = Vector2.zero; srt.anchorMax = new Vector2(0.58f, 1); srt.offsetMin = Vector2.zero; srt.offsetMax = Vector2.zero;
            var grid = list.gameObject.AddComponent<GridLayoutGroup>(); grid.cellSize = new Vector2(232, 196); grid.spacing = new Vector2(10, 10); grid.padding = new RectOffset(4, 4, 4, 4);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 4; grid.childAlignment = TextAnchor.UpperCenter;
            var fit = list.gameObject.AddComponent<ContentSizeFitter>(); fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var right = UIKit.Panel(body, Theme.PanelLight, true, "Detail"); right.rectTransform.anchorMin = new Vector2(0.59f, 0); right.rectTransform.anchorMax = Vector2.one; right.rectTransform.offsetMin = right.rectTransform.offsetMax = Vector2.zero;
            flag = UIKit.Flag(right.transform, chosen, 204, 136); UIKit.PlaceFlag(flag, 0.5f, 1, 0.5f, 1, 0, -16, 204, 136);
            title = UIKit.Label(right.transform, "", 38, Theme.Text, TextAnchor.MiddleCenter, FontStyle.Bold); UIKit.Place(title.rectTransform, 0.5f, 1, 0.5f, 1, 0, -158, 640, 50);
            title.resizeTextForBestFit = true; title.resizeTextMinSize = 22; title.resizeTextMaxSize = 38;
            detail = UIKit.Label(right.transform, "", 23, Theme.Text, TextAnchor.UpperLeft); UIKit.Stretch(detail.rectTransform, 24, 232, 24, 214);
            bHist = UIKit.Btn(right.transform, "Gerçek Senaryo", Theme.Btn, () => { historical = true; Build(); }, 26); UIKit.Place((RectTransform)bHist.transform, 0.5f, 0, 0.5f, 0, -142, 138, 276, 84);
            bAlt = UIKit.Btn(right.transform, "Alternatif Senaryo", Theme.Btn, () => { historical = false; Build(); }, 26); UIKit.Place((RectTransform)bAlt.transform, 0.5f, 0, 0.5f, 0, 142, 138, 276, 84);
            detail.resizeTextForBestFit = true; detail.resizeTextMinSize = 16; detail.resizeTextMaxSize = 23;
            start = UIKit.Btn(right.transform, "OYUNA BAŞLA", Theme.BtnAccent, () => { Hide(); GameManager.I.StartNewGame(chosen, historical); }, 38); UIKit.Place((RectTransform)start.transform, 0.5f, 0, 0.5f, 0, 0, 16, 560, 112);
        }

        public override void Show() { base.Show(); Build(); }

        void Build()
        {
            UIKit.ClearChildren(list);
            var defs = new List<CountryDef>(CountryDefs.All);
            var order = new List<string> { "GER", "TUR", "ENG", "FRA", "SOV", "USA", "JAP", "ITA" };
            defs.Sort((a, b) =>
            {
                int sa = order.IndexOf(a.tag), sb = order.IndexOf(b.tag);
                if (sa < 0) sa = 100; if (sb < 0) sb = 100;
                return sa != sb ? sa.CompareTo(sb) : string.Compare(a.name, b.name, StringComparison.Ordinal);
            });
            foreach (var d in defs)
            {
                var def = d;
                var card = UIKit.Btn(list, "", def.tag == chosen ? Theme.BtnAccent : Theme.Btn, () => { chosen = def.tag; Build(); }, 24);
                var f = UIKit.Flag(card.transform, def.tag, 186, 124); UIKit.PlaceFlag(f, 0.5f, 1, 0.5f, 1, 0, -10, 186, 124);
                var n = UIKit.Label(card.transform, def.name, 22, Theme.Text, TextAnchor.MiddleCenter, FontStyle.Bold); UIKit.Place(n.rectTransform, 0.5f, 0, 0.5f, 0, 0, 24, 222, 34);
                n.resizeTextForBestFit = true; n.resizeTextMinSize = 13; n.resizeTextMaxSize = 22;
                if (def.tree != "GEN") { var s = UIKit.Label(card.transform, "TAM ODAK AĞACI", 15, def.tag == chosen ? Theme.Text : Theme.Accent, TextAnchor.MiddleCenter, FontStyle.Bold); UIKit.Place(s.rectTransform, 0.5f, 0, 0.5f, 0, 0, 4, 222, 20); }
            }
            bHist.GetComponent<Image>().color = historical ? Theme.BtnAccent : Theme.Btn;
            bAlt.GetComponent<Image>().color = historical ? Theme.Btn : Theme.BtnAccent;
            var cd = CountryDefs.Get(chosen);
            UIKit.SetFlag(flag, cd.tag); title.text = cd.name;
            string tree = cd.tree != "GEN" ? "Ülkeye özel Odak Ağacı (" + FocusTrees.Tree(cd.tree).list.Count + " odak)" : "Genel Odak Ağacı (" + FocusTrees.Tree("GEN").list.Count + " odak)";
            detail.text = "Lider: " + cd.leader + "\nİdeoloji: " + U.IdeoName(cd.ideology) + "\nFabrika: " + cd.civ + " sivil, " + cd.mil + " askeri" +
                "\nOrdu: " + cd.inf + " piyade, " + cd.arm + " zırhlı, " + cd.air + " hava, " + cd.nav + " filo\nİnsan gücü: " + U.Num(cd.manpower * 1000f) +
                "\n" + tree + "\n\n" + (historical ? Blurb(cd.tag) : "Tarihsel olaylar kapalı. Her oyunda dünya farklı şekillenir: darbeler, yeni ittifaklar ve öngörülemez yapay zeka.");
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
                case "USA": return "Okyanusların ötesinde uyuyan sanayi devi. Ne zaman uyanacağına sen karar ver.";
                case "JAP": return "Çin'de süren savaş, Pasifik'te büyüyen gerilim. Donanman güçlü, kaynakların kısıtlı.";
                case "ITA": return "Akdeniz'i 'Mare Nostrum' yapma hayali.";
                default: return "Zor bir dünya düzeninde ayakta kalmaya çalışan bir ulus.";
            }
        }
    }

    // ===================== DURAKLATMA MENUSU =====================
    public class PauseScreen : ScreenBase
    {
        Button bSfx, bMus;
        public PauseScreen(Transform parent)
        {
            GameObject go; var body = UIManager.Modal(parent, "Menü", 760, 780, () => Hide(), out go); root = go;
            string[] names = { "Devam Et", "Kaydet / Yükle", "Ayarlar", "Ana Menü" };
            Action[] acts = { () => Hide(), () => { Hide(); UIManager.I.manage.Open(ManageScreen.TabSave); }, () => { Hide(); UIManager.I.manage.Open(ManageScreen.TabSettings); }, () => { Hide(); GameManager.I.ToMainMenu(); } };
            for (int i = 0; i < 4; i++)
            {
                var b = UIKit.Btn(body, names[i], i == 3 ? Theme.BtnDanger : (i == 0 ? Theme.BtnAccent : Theme.Btn), acts[i], 32);
                UIKit.Place((RectTransform)b.transform, 0.5f, 1, 0.5f, 1, 0, -4 - i * 112, 600, 100);
            }
            bSfx = UIKit.IconBtn(body, "sound", "Ses: Açık", Theme.Btn, () => { Sfx.ToggleSound(); if (DevTools.SoundTap()) Sfx.ToggleSound(); Refresh(); }, 46); UIKit.Place((RectTransform)bSfx.transform, 0.5f, 1, 0.5f, 1, -152, -460, 296, 120);
            bMus = UIKit.IconBtn(body, "music", "Müzik: Açık", Theme.Btn, () => { Sfx.ToggleMusic(); Refresh(); }, 46); UIKit.Place((RectTransform)bMus.transform, 0.5f, 1, 0.5f, 1, 152, -460, 296, 120);
        }
        public override void Refresh()
        {
            UIKit.SetText(bSfx, "Ses: " + (Sfx.SoundOn ? "Açık" : "Kapalı"));
            UIKit.SetText(bMus, "Müzik: " + (Sfx.MusicOn ? "Açık" : "Kapalı"));
        }
        public override void Show() { base.Show(); GameManager.I.SetModal(true); }
        public override void Hide() { base.Hide(); GameManager.I.SetModal(false); }
    }

    // ===================== OLAY PENCERESI =====================
    public class EventPopup : ScreenBase
    {
        Text title, desc; RectTransform opts; RawImage evFlag; GameEvent cur; Country cc;
        Queue<KeyValuePair<GameEvent, Country>> queue = new Queue<KeyValuePair<GameEvent, Country>>();
        public EventPopup(Transform parent)
        {
            GameObject go; var body = UIManager.Modal(parent, "", 640, 660, null, out go); root = go;
            var frame = body.parent;
            root.GetComponent<Image>().color = new Color(0, 0, 0, 0.15f);
            UIKit.Place((RectTransform)frame, 1, 0.5f, 1, 0.5f, -10, 0, 640, 660);
            title = UIKit.Label(frame, "", 30, Theme.Accent, TextAnchor.MiddleLeft, FontStyle.Bold); UIKit.Place(title.rectTransform, 0, 1, 0, 1, 130, -16, 490, 76);
            title.resizeTextForBestFit = true; title.resizeTextMinSize = 18; title.resizeTextMaxSize = 30;
            evFlag = UIKit.Flag(frame, null, 108, 72); UIKit.PlaceFlag(evFlag, 0, 1, 0, 1, 18, -20, 96, 64);
            var band = UIKit.Panel(frame, new Color(0.3f, 0.12f, 0.1f, 1f), false, "Band"); UIKit.Place(band.rectTransform, 0.5f, 1, 0.5f, 1, 0, -98, 610, 5);
            desc = UIKit.Label(frame, "", 22, Theme.Text, TextAnchor.UpperLeft); UIKit.Place(desc.rectTransform, 0.5f, 1, 0.5f, 1, 0, -118, 600, 200);
            desc.resizeTextForBestFit = true; desc.resizeTextMinSize = 15; desc.resizeTextMaxSize = 22;
            opts = UIKit.R(frame, "Opts"); UIKit.Place(opts, 0.5f, 0, 0.5f, 0, 0, 14, 610, 320);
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
            UIKit.SetFlag(evFlag, cc != null ? cc.tag : Game.playerTag);
            Sfx.Play("notify");
            UIKit.ClearChildren(opts);
            for (int i = 0; i < cur.options.Count; i++)
            {
                int oi = i; var o = cur.options[i];
                var sb = new System.Text.StringBuilder(o.text);
                var b = UIKit.Btn(opts, "", Theme.Btn, () => { Events.Choose(cur, oi, cc); Next(); }, 28); UIKit.Item((RectTransform)b.transform, 100);
                var t = UIKit.Label(b.transform, o.text, 22, Theme.Text, TextAnchor.UpperLeft, FontStyle.Bold); UIKit.Stretch(t.rectTransform, 20, 8, 20, 6); 
                var fx = new System.Text.StringBuilder(); foreach (var e in o.effects) if (e.text != null) { if (fx.Length > 0) fx.Append("  ·  "); fx.Append(e.text); }
                var s = UIKit.Label(b.transform, fx.ToString(), 17, Theme.TextDim, TextAnchor.LowerLeft); UIKit.Stretch(s.rectTransform, 20, 6, 20, 40);
                t.rectTransform.offsetMin = new Vector2(20, 40);
            }
        }
        public override void Hide() { base.Hide(); GameManager.I.SetModal(false); }
    }
}
