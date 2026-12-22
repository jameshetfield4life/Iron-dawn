using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace IronDawn
{
    public class HUD : MonoBehaviour
    {
        public static HUD I;
        Canvas canvas, flagCanvas, labelCanvas;
        RectTransform safe;
        GameObject hudRoot;
        Text tCountry, tIdeo, tDate, tPP, tStab, tWS, tFac, tMan, tDiv;
        Image flagImg;
        Button[] speedBtns = new Button[5];
        Button focusBarBtn; Text focusBarText; Image focusFill; Image focusBarBg;
        // il paneli
        RectTransform provPanel; Text provTitle, provInfo, provCities; Image provFlag; RectTransform provActions;
        Button bCiv, bMil; Button[] bDeploy = new Button[3]; Button bDiplo;
        // birlik paneli
        RectTransform unitPanel; RectTransform unitList; Text unitTitle;
        // toast
        RectTransform toastRoot; List<KeyValuePair<RectTransform, float>> toasts = new List<KeyValuePair<RectTransform, float>>();
        // bayraklar & etiketler
        RectTransform flagRoot, labelRoot;
        List<FlagWidget> flags = new List<FlagWidget>(); List<Text> labels = new List<Text>();
        Dictionary<string, Vector3> centroids = new Dictionary<string, Vector3>(); int centroidDay = -1;
        float nextRefresh;
        Button[] modeBtns = new Button[3];
        GameObject sideAlert;

        class FlagWidget { public Button btn; public Image bg; public Text txt; public Image bar; public Image barFill; public int prov; public string owner; public RectTransform rt; }

        void Awake() { I = this; }

        public void Build()
        {
            canvas = UIKit.NewCanvas("HUDCanvas", 20);
            flagCanvas = UIKit.NewCanvas("FlagCanvas", 5);
            labelCanvas = UIKit.NewCanvas("LabelCanvas", 3);
            labelRoot = UIKit.R(labelCanvas.transform, "Labels"); UIKit.Stretch(labelRoot);
            flagRoot = UIKit.R(flagCanvas.transform, "Flags"); UIKit.Stretch(flagRoot);
            safe = UIKit.R(canvas.transform, "Safe"); UIKit.ApplySafeArea(safe);
            hudRoot = safe.gameObject;
            BuildTopBar(); BuildSideMenu(); BuildFocusBar(); BuildProvincePanel(); BuildUnitPanel();
            toastRoot = UIKit.R(safe, "Toasts"); UIKit.Place(toastRoot, 1, 1, 1, 1, -16, -170, 560, 400);
            Game.OnNotify += Toast;
            Selection.Changed += RefreshPanels;
            Game.OnDay += () => { RefreshTop(); RefreshPanels(); };
            SetVisible(false);
        }

        public void SetVisible(bool v)
        {
            hudRoot.SetActive(v); flagRoot.gameObject.SetActive(v); labelRoot.gameObject.SetActive(v);
            if (v) { RefreshTop(); RefreshPanels(); }
        }

        // ------------------ ust cubuk ------------------
        void Chip(Transform parent, string label, Color col, out Text value, float w = 150)
        {
            var p = UIKit.Panel(parent, new Color(0.05f, 0.06f, 0.07f, 0.8f), true, "Chip");
            UIKit.Item(p.rectTransform, 64, w).minWidth = w;
            var l = UIKit.Label(p.transform, label, 19, col, TextAnchor.UpperCenter); UIKit.Stretch(l.rectTransform, 4, 0, 4, 6);
            value = UIKit.Label(p.transform, "-", 30, Theme.Text, TextAnchor.LowerCenter, FontStyle.Bold); UIKit.Stretch(value.rectTransform, 4, 4, 4, 0);
        }

        void BuildTopBar()
        {
            var bar = UIKit.Panel(safe, Theme.Bg, false, "TopBar");
            UIKit.Place(bar.rectTransform, 0, 1, 0, 1, 0, 0, 0, 86); bar.rectTransform.anchorMax = new Vector2(1, 1); bar.rectTransform.sizeDelta = new Vector2(0, 86);
            var line = UIKit.Panel(bar.transform, Theme.Accent, false, "Line"); UIKit.Place(line.rectTransform, 0, 0, 0, 0, 0, 0, 0, 4); line.rectTransform.anchorMax = new Vector2(1, 0); line.rectTransform.sizeDelta = new Vector2(0, 4);

            flagImg = UIKit.FlagBox(bar.transform, Color.gray, 92, 58);
            var fb = flagImg.transform.parent as RectTransform; UIKit.Place(fb, 0, 0.5f, 0, 0.5f, 14, 2, 92, 58);
            tCountry = UIKit.Label(bar.transform, "", 30, Theme.Text, TextAnchor.UpperLeft, FontStyle.Bold); UIKit.Place(tCountry.rectTransform, 0, 0.5f, 0, 0.5f, 116, 14, 330, 36);
            tIdeo = UIKit.Label(bar.transform, "", 20, Theme.TextDim, TextAnchor.UpperLeft); UIKit.Place(tIdeo.rectTransform, 0, 0.5f, 0, 0.5f, 116, -14, 330, 28);

            var chips = UIKit.R(bar.transform, "Chips");
            UIKit.Place(chips, 0, 0.5f, 0, 0.5f, 380, 2, 1000, 66);
            var hl = chips.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 8; hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;
            Chip(chips, "SİYASİ GÜÇ", Theme.Accent, out tPP, 150);
            Chip(chips, "İSTİKRAR", new Color(0.5f, 0.8f, 0.9f), out tStab, 120);
            Chip(chips, "SAVAŞ DESTEĞİ", new Color(0.95f, 0.55f, 0.45f), out tWS, 150);
            Chip(chips, "FABRİKA S/A", new Color(0.7f, 0.85f, 0.6f), out tFac, 150);
            Chip(chips, "İNSAN GÜCÜ", new Color(0.85f, 0.8f, 0.6f), out tMan, 130);
            Chip(chips, "TÜMEN", new Color(0.8f, 0.75f, 0.95f), out tDiv, 100);

            tDate = UIKit.Label(bar.transform, "", 30, Theme.Text, TextAnchor.MiddleRight, FontStyle.Bold);
            UIKit.Place(tDate.rectTransform, 1, 0.5f, 1, 0.5f, -14, 22, 330, 36);
            string[] names = { "||", "x1", "x2", "x3", "x4" };
            for (int i = 0; i < 5; i++)
            {
                int sp = i;
                var b = UIKit.Btn(bar.transform, names[i], Theme.Btn, () => GameManager.I.SetSpeed(sp), 22);
                UIKit.Place((RectTransform)b.transform, 1, 0.5f, 1, 0.5f, -14 - (4 - i) * 60, -16, 56, 40);
                speedBtns[i] = b;
            }
            // harita modlari
            string[] mn = { "Siyasi", "Arazi", "İttifak" };
            for (int i = 0; i < 3; i++)
            {
                int mi = i;
                var b = UIKit.Btn(safe, mn[i], Theme.Btn, () => { MapRenderer.I.SetMode((MapMode)mi); RefreshModeBtns(); }, 22);
                UIKit.Place((RectTransform)b.transform, 1, 1, 1, 1, -16 - (2 - i) * 138, -98, 130, 46);
                modeBtns[i] = b;
            }
            RefreshModeBtns();
            toastAnchorOffset = 0;
        }
        float toastAnchorOffset;

        void RefreshModeBtns()
        {
            for (int i = 0; i < 3; i++) modeBtns[i].GetComponent<Image>().color = (int)MapRenderer.I.mode == i ? Theme.BtnAccent : Theme.Btn;
        }

        // ------------------ yan menu ------------------
        void BuildSideMenu()
        {
            string[] names = { "Odak Ağacı", "Üretim", "Diplomasi", "Kararlar", "Menü" };
            Action[] acts = {
                () => UIManager.I.focus.Show(), () => UIManager.I.production.Show(), () => UIManager.I.diplomacy.Show(),
                () => UIManager.I.decisions.Show(), () => UIManager.I.pause.Show() };
            Color[] cols = { new Color(0.55f, 0.4f, 0.15f), new Color(0.3f, 0.4f, 0.3f), new Color(0.25f, 0.35f, 0.55f), new Color(0.45f, 0.3f, 0.45f), new Color(0.3f, 0.3f, 0.33f) };
            for (int i = 0; i < names.Length; i++)
            {
                var b = UIKit.Btn(safe, names[i], cols[i], acts[i], 26);
                UIKit.Place((RectTransform)b.transform, 0, 1, 0, 1, 16, -104 - i * 86, 190, 76);
                var edge = UIKit.Panel(b.transform, Theme.Accent, false, "Edge"); UIKit.Place(edge.rectTransform, 0, 0.5f, 0, 0.5f, 0, 0, 6, 76);
                edge.raycastTarget = false;
                if (i == 0)
                {
                    var al = UIKit.Panel(b.transform, Theme.Bad, true, "Alert"); UIKit.Place(al.rectTransform, 1, 1, 0.5f, 0.5f, -6, -6, 22, 22); al.raycastTarget = false;
                    sideAlert = al.gameObject;
                }
            }
        }

        // ------------------ odak cubugu ------------------
        void BuildFocusBar()
        {
            var bg = UIKit.Panel(safe, Theme.Bg, true, "FocusBar");
            UIKit.Place(bg.rectTransform, 0, 0, 0, 0, 16, 16, 560, 84);
            focusBarBg = bg;
            focusBarBtn = bg.gameObject.AddComponent<Button>(); focusBarBtn.targetGraphic = bg;
            focusBarBtn.onClick.AddListener(() => UIManager.I.focus.Show());
            focusBarText = UIKit.Label(bg.transform, "", 25, Theme.Text, TextAnchor.UpperLeft, FontStyle.Bold); UIKit.Place(focusBarText.rectTransform, 0, 1, 0, 1, 16, -8, 530, 34);
            var bar = UIKit.Bar(bg.transform, new Color(0, 0, 0, 0.5f), Theme.Accent, out focusFill);
            UIKit.Place(bar.rectTransform, 0, 0, 0, 0, 16, 12, 528, 22);
        }

        // ------------------ il paneli ------------------
        void BuildProvincePanel()
        {
            var p = UIKit.Panel(safe, Theme.Panel, true, "ProvincePanel");
            provPanel = p.rectTransform; UIKit.Place(provPanel, 0.5f, 0, 0.5f, 0, 0, 16, 800, 250);
            var top = UIKit.Panel(p.transform, Theme.Accent, false, "Top"); UIKit.Place(top.rectTransform, 0, 1, 0, 1, 0, 0, 0, 5); top.rectTransform.anchorMax = new Vector2(1, 1); top.rectTransform.sizeDelta = new Vector2(0, 5);
            provFlag = UIKit.FlagBox(p.transform, Color.gray, 70, 46); UIKit.Place((RectTransform)provFlag.transform.parent, 0, 1, 0, 1, 16, -18, 70, 46);
            provTitle = UIKit.Label(p.transform, "", 34, Theme.Text, TextAnchor.MiddleLeft, FontStyle.Bold); UIKit.Place(provTitle.rectTransform, 0, 1, 0, 1, 100, -14, 600, 44);
            provInfo = UIKit.Label(p.transform, "", 24, Theme.TextDim, TextAnchor.UpperLeft); UIKit.Place(provInfo.rectTransform, 0, 1, 0, 1, 18, -70, 760, 70);
            provCities = UIKit.Label(p.transform, "", 22, Theme.Accent, TextAnchor.UpperLeft); UIKit.Place(provCities.rectTransform, 0, 1, 0, 1, 18, -122, 760, 34);
            var close = UIKit.Btn(p.transform, "X", Theme.BtnDanger, () => Selection.Clear(), 26); UIKit.Place((RectTransform)close.transform, 1, 1, 1, 1, -10, -14, 56, 48);
            provActions = UIKit.R(p.transform, "Actions"); UIKit.Place(provActions, 0, 0, 0, 0, 14, 12, 772, 70);
            var hl = provActions.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 8; hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;
            bCiv = UIKit.Btn(provActions, "Sivil Fabrika İnşa Et", Theme.Btn, () => Build(false), 21);
            bMil = UIKit.Btn(provActions, "Askeri Fabrika İnşa Et", Theme.Btn, () => Build(true), 21);
            for (int i = 0; i < 3; i++) { int t = i; bDeploy[i] = UIKit.Btn(provActions, "", Theme.BtnAccent, () => Deploy((UnitType)t), 21); }
            bDiplo = UIKit.Btn(provActions, "Diplomasi", Theme.Btn, () => { var pr = Game.provs[Selection.province]; UIManager.I.diplomacy.ShowFor(pr.owner); }, 21);
            provPanel.gameObject.SetActive(false);
        }

        void Build(bool mil)
        {
            string err; if (!Sim.StartConstruction(Game.Player, Selection.province, mil, out err)) Toast(err, 2); else Toast("İnşaat başlatıldı.", 1);
            RefreshPanels();
        }

        void Deploy(UnitType t)
        {
            string err; if (!Sim.Deploy(Game.Player, t, Selection.province, out err)) Toast(err, 2); else Toast(U.UnitName(t) + " konuşlandırıldı.", 1);
            RefreshPanels();
        }

        // ------------------ birlik paneli ------------------
        void BuildUnitPanel()
        {
            var p = UIKit.Panel(safe, Theme.Panel, true, "UnitPanel");
            unitPanel = p.rectTransform; UIKit.Place(unitPanel, 1, 0, 1, 0, -16, 16, 560, 360);
            var top = UIKit.Panel(p.transform, Theme.Accent, false, "Top"); UIKit.Place(top.rectTransform, 0, 1, 0, 1, 0, 0, 0, 5); top.rectTransform.anchorMax = new Vector2(1, 1); top.rectTransform.sizeDelta = new Vector2(0, 5);
            unitTitle = UIKit.Label(p.transform, "", 28, Theme.Text, TextAnchor.MiddleLeft, FontStyle.Bold); UIKit.Place(unitTitle.rectTransform, 0, 1, 0, 1, 16, -12, 400, 40);
            var close = UIKit.Btn(p.transform, "X", Theme.BtnDanger, () => Selection.Clear(), 26); UIKit.Place((RectTransform)close.transform, 1, 1, 1, 1, -10, -10, 56, 44);
            ScrollRect sr; unitList = UIKit.Scroll(p.transform, true, false, out sr);
            var srt = (RectTransform)sr.transform; srt.anchorMin = Vector2.zero; srt.anchorMax = Vector2.one; srt.offsetMin = new Vector2(8, 80); srt.offsetMax = new Vector2(-8, -58);
            var stop = UIKit.Btn(p.transform, "Dur", Theme.Btn, () => { foreach (var d in Selection.units) { d.path.Clear(); d.prog = 0; } RefreshPanels(); }, 22);
            UIKit.Place((RectTransform)stop.transform, 0, 0, 0, 0, 12, 12, 170, 56);
            var all = UIKit.Btn(p.transform, "Tümünü Seç", Theme.Btn, () => { var l = new List<Division>(); foreach (var d in Game.divisions) if (d.prov == Selection.province && d.owner == Game.playerTag) l.Add(d); Selection.SelectUnits(l, Selection.province); }, 22);
            UIKit.Place((RectTransform)all.transform, 0, 0, 0, 0, 190, 12, 200, 56);
            var hint = UIKit.Label(p.transform, "Hedef için haritada eyalete dokun", 19, Theme.TextDim, TextAnchor.MiddleLeft); UIKit.Place(hint.rectTransform, 0, 0, 0, 0, 398, 12, 150, 56);
            unitPanel.gameObject.SetActive(false);
        }

        // ------------------ yenileme ------------------
        void Update()
        {
            if (!Game.inGame || !hudRoot.activeSelf) return;
            if (Time.unscaledTime > nextRefresh) { nextRefresh = Time.unscaledTime + 0.3f; RefreshTop(); }
            // toast omru
            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                if (Time.unscaledTime > toasts[i].Value) { Destroy(toasts[i].Key.gameObject); toasts.RemoveAt(i); LayoutToasts(); }
            }
        }

        public void RefreshTop()
        {
            var c = Game.Player; if (c == null) return;
            flagImg.color = c.color; tCountry.text = c.name; tIdeo.text = U.IdeoName(c.ideology) + "  ·  " + c.leader;
            tDate.text = U.DateStr(Game.date);
            tPP.text = c.pp.ToString("0.0"); tStab.text = U.Pct(c.stability); tWS.text = U.Pct(c.warSupport);
            tFac.text = c.civ + "/" + c.mil; tMan.text = U.Num(c.manpower * 1000f); tDiv.text = Game.DivisionCount(c.tag).ToString();
            for (int i = 0; i < 5; i++) speedBtns[i].GetComponent<Image>().color = (i == GameManager.I.speed) ? Theme.BtnAccent : Theme.Btn;
            // odak
            if (c.curFocus != null)
            {
                var f = FocusTrees.Get(c.focusTree, c.curFocus);
                focusBarText.text = "Odak: " + f.name + "  (" + Mathf.FloorToInt(c.focusProg) + "/" + f.days + " gün)";
                UIKit.SetBar(focusFill, c.focusProg / f.days); focusBarBg.color = Theme.Bg;
            }
            else { focusBarText.text = "Odak seçilmedi - dokun"; UIKit.SetBar(focusFill, 0f); }
            sideAlert.SetActive(c.curFocus == null);
            RefreshModeBtns();
        }

        public void RefreshPanels()
        {
            if (!Game.inGame || provPanel == null) return;
            var me = Game.Player; if (me == null) return;
            // birlik paneli
            bool hasUnits = Selection.units.Count > 0;
            unitPanel.gameObject.SetActive(hasUnits);
            if (hasUnits)
            {
                unitTitle.text = "Seçili Birlikler (" + Selection.units.Count + ")";
                UIKit.ClearChildren(unitList);
                foreach (var d in Selection.units)
                {
                    var row = UIKit.Panel(unitList, Theme.PanelLight, true, "Row"); UIKit.Item(row.rectTransform, 62);
                    var n = UIKit.Label(row.transform, d.name, 22, Theme.Text, TextAnchor.UpperLeft, FontStyle.Bold); UIKit.Place(n.rectTransform, 0, 1, 0, 1, 12, -4, 300, 28);
                    string st = d.fighting ? "SAVAŞTA" : (d.path.Count > 0 ? "Yolda" : "Bekliyor");
                    var s = UIKit.Label(row.transform, st, 19, d.fighting ? Theme.Bad : Theme.TextDim, TextAnchor.UpperRight); UIKit.Place(s.rectTransform, 1, 1, 1, 1, -12, -6, 200, 26);
                    Image f1, f2;
                    var b1 = UIKit.Bar(row.transform, new Color(0, 0, 0, 0.5f), Theme.Good, out f1); UIKit.Place(b1.rectTransform, 0, 0, 0, 0, 12, 10, 240, 14); UIKit.SetBar(f1, d.strength / 100f);
                    var b2 = UIKit.Bar(row.transform, new Color(0, 0, 0, 0.5f), new Color(0.4f, 0.6f, 0.95f), out f2); UIKit.Place(b2.rectTransform, 0, 0, 0, 0, 266, 10, 240, 14); UIKit.SetBar(f2, d.org / d.MaxOrg);
                }
            }
            // il paneli
            int pid = Selection.province;
            bool show = pid > 0 && !hasUnits;
            provPanel.gameObject.SetActive(show);
            if (!show) return;
            var p = Game.provs[pid]; var owner = Game.C(p.owner);
            provFlag.color = owner != null ? owner.color : Color.gray;
            provTitle.text = p.name + "  ·  " + (owner != null ? owner.name : "?");
            string occ = p.controller != p.owner ? "   |   İşgal: " + Game.C(p.controller).name : "";
            provInfo.text = "Arazi: " + U.TerrainName(p.terrain) + "   |   Zafer Puanı: " + p.vp + "   |   Fabrika (S/A): " + p.civ + "/" + p.mil + occ + "\nBirlik sayısı: " + CountAt(pid) + "   |   Yüzölçümü: " + U.Num(p.area) + " km²";
            var sb = new System.Text.StringBuilder(); foreach (var c in p.cities) { if (sb.Length > 0) sb.Append(", "); sb.Append(c.name); }
            provCities.text = sb.Length > 0 ? "Şehirler: " + sb : "";
            bool own = p.owner == me.tag && p.controller == me.tag;
            bCiv.gameObject.SetActive(own); bMil.gameObject.SetActive(own);
            for (int i = 0; i < 3; i++)
            {
                bDeploy[i].gameObject.SetActive(own && me.pool[i] > 0);
                UIKit.SetText(bDeploy[i], "+" + U.UnitShort((UnitType)i) + " (" + me.pool[i] + ")");
            }
            bDiplo.gameObject.SetActive(p.owner != me.tag && owner != null && owner.alive);
        }

        int CountAt(int pid) { int n = 0; foreach (var d in Game.divisions) if (d.prov == pid) n++; return n; }

        // ------------------ bildirim ------------------
        public void Toast(string msg, int level)
        {
            if (toastRoot == null) return;
            var p = UIKit.Panel(toastRoot, new Color(0.08f, 0.1f, 0.12f, 0.92f), true, "Toast");
            p.rectTransform.sizeDelta = new Vector2(560, 56); p.rectTransform.anchorMin = p.rectTransform.anchorMax = new Vector2(1, 1); p.rectTransform.pivot = new Vector2(1, 1);
            var bar = UIKit.Panel(p.transform, level == 2 ? Theme.Bad : (level == 1 ? Theme.Good : Theme.Accent), false, "Bar"); UIKit.Place(bar.rectTransform, 0, 0.5f, 0, 0.5f, 0, 0, 6, 56);
            var t = UIKit.Label(p.transform, msg, 21, Theme.Text, TextAnchor.MiddleLeft); UIKit.Stretch(t.rectTransform, 16, 2, 8, 2);
            p.raycastTarget = false;
            toasts.Insert(0, new KeyValuePair<RectTransform, float>(p.rectTransform, Time.unscaledTime + 7f));
            if (toasts.Count > 6) { var last = toasts[toasts.Count - 1]; Destroy(last.Key.gameObject); toasts.RemoveAt(toasts.Count - 1); }
            LayoutToasts();
        }

        void LayoutToasts() { for (int i = 0; i < toasts.Count; i++) toasts[i].Key.anchoredPosition = new Vector2(0, -i * 62); }

        // ------------------ bayraklar ve etiketler ------------------
        void LateUpdate()
        {
            if (!Game.inGame || MapCamera.I == null || !hudRoot.activeSelf) return;
            var cam = MapCamera.I.cam;
            float sf = flagCanvas.scaleFactor;
            // bayraklar
            var groups = new Dictionary<long, List<Division>>();
            foreach (var d in Game.divisions)
            {
                long k = d.prov * 1000L + Game.countries.FindIndex(c => c.tag == d.owner);
                List<Division> l; if (!groups.TryGetValue(k, out l)) { l = new List<Division>(); groups[k] = l; }
                l.Add(d);
            }
            int used = 0;
            foreach (var kv in groups)
            {
                var l = kv.Value; var d0 = l[0];
                Vector3 sp = cam.WorldToScreenPoint(UnitVisuals.I != null ? UnitVisuals.I.StackAnchor(d0.prov) : Game.provs[d0.prov].pos);
                if (sp.z < 0 || sp.x < -80 || sp.y < -80 || sp.x > Screen.width + 80 || sp.y > Screen.height + 80) continue;
                var w = GetFlag(used++);
                w.prov = d0.prov; w.owner = d0.owner;
                w.btn.gameObject.SetActive(true);
                var c = Game.C(d0.owner);
                bool sel = l.Exists(x => x.selected);
                w.bg.color = c.color;
                var border = w.btn.transform.Find("Border").GetComponent<Image>(); border.color = sel ? Color.white : (d0.owner == Game.playerTag ? Theme.Accent : new Color(0, 0, 0, 0.9f));
                int ni = 0, na = 0, nr = 0; float str = 0; bool fight = false;
                foreach (var x in l) { if (x.type == UnitType.Infantry) ni++; else if (x.type == UnitType.Armor) na++; else nr++; str += x.strength; if (x.fighting) fight = true; }
                w.txt.text = l.Count + (na > 0 ? "" : "") + (fight ? " !" : "");
                float lum = c.color.r * 0.3f + c.color.g * 0.6f + c.color.b * 0.1f;
                w.txt.color = lum > 0.55f ? Color.black : Color.white;
                UIKit.SetBar(w.barFill, str / (100f * l.Count));
                w.rt.anchoredPosition = new Vector2(sp.x / sf, sp.y / sf);
                float s = Mathf.Clamp(1.25f - MapCamera.I.Zoom01 * 0.55f, 0.7f, 1.25f);
                w.rt.localScale = Vector3.one * s;
            }
            for (int i = used; i < flags.Count; i++) flags[i].btn.gameObject.SetActive(false);
            UpdateLabels(cam, sf);
        }

        FlagWidget GetFlag(int i)
        {
            while (flags.Count <= i)
            {
                var w = new FlagWidget();
                var border = UIKit.Panel(flagRoot, Color.black, true, "Flag");
                w.rt = border.rectTransform; w.rt.anchorMin = w.rt.anchorMax = Vector2.zero; w.rt.sizeDelta = new Vector2(80, 46); w.rt.pivot = new Vector2(0.5f, 0f);
                var b = border.gameObject.AddComponent<Button>(); b.targetGraphic = border; w.btn = b;
                var borderImg = UIKit.Panel(border.transform, Color.black, true, "Border"); UIKit.Stretch(borderImg.rectTransform); borderImg.raycastTarget = false;
                var inner = UIKit.Panel(border.transform, Color.gray, true, "Inner"); UIKit.Stretch(inner.rectTransform, 3, 8, 3, 3); w.bg = inner; inner.raycastTarget = false;
                w.txt = UIKit.Label(inner.transform, "", 26, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold); UIKit.Stretch(w.txt.rectTransform); 
                Image fill; var bar = UIKit.Bar(border.transform, new Color(0, 0, 0, 0.7f), Theme.Good, out fill); UIKit.Place(bar.rectTransform, 0.5f, 0, 0.5f, 0, 0, 2, 70, 6); bar.raycastTarget = false; fill.raycastTarget = false;
                w.bar = bar; w.barFill = fill;
                var self = w; b.onClick.AddListener(() => OnFlagClick(self));
                flags.Add(w);
            }
            return flags[i];
        }

        void OnFlagClick(FlagWidget w)
        {
            if (w.owner == Game.playerTag)
            {
                var l = new List<Division>(); foreach (var d in Game.divisions) if (d.prov == w.prov && d.owner == w.owner) l.Add(d);
                Selection.SelectUnits(l, w.prov);
            }
            else if (Selection.units.Count > 0) GameManager.I.IssueMove(w.prov);
            else Selection.SelectProvince(w.prov);
        }

        void UpdateLabels(Camera cam, float sf)
        {
            int day = (int)(Game.date - new DateTime(1939, 1, 1)).TotalDays;
            if (day != centroidDay) { centroidDay = day; RecalcCentroids(); }
            float dist = MapCamera.I.dist;
            int used = 0;
            if (dist > 34f)
            {
                foreach (var kv in centroids)
                {
                    var c = Game.C(kv.Key); if (c == null || !c.alive) continue;
                    Vector3 sp = cam.WorldToScreenPoint(kv.Value);
                    if (sp.z < 0 || sp.x < -100 || sp.y < -100 || sp.x > Screen.width + 100 || sp.y > Screen.height + 100) continue;
                    var t = GetLabel(used++); t.text = c.name.ToUpper(); t.fontSize = Mathf.RoundToInt(Mathf.Lerp(34, 22, Mathf.InverseLerp(34, 95, dist)));
                    t.color = new Color(1, 1, 1, 0.92f);
                    t.rectTransform.anchoredPosition = new Vector2(sp.x / sf, sp.y / sf);
                }
            }
            else
            {
                for (int i = 1; i < Game.provs.Length; i++)
                {
                    var p = Game.provs[i];
                    if (dist > 20f && p.vp <= 0 && p.area < 40000) continue;
                    Vector3 sp = cam.WorldToScreenPoint(p.pos);
                    if (sp.z < 0 || sp.x < 0 || sp.y < 0 || sp.x > Screen.width || sp.y > Screen.height) continue;
                    if (used > 70) break;
                    var t = GetLabel(used++); t.text = p.name; t.fontSize = 22; t.color = new Color(1, 1, 1, 0.9f);
                    t.rectTransform.anchoredPosition = new Vector2(sp.x / sf, sp.y / sf - 6);
                }
            }
            for (int i = used; i < labels.Count; i++) labels[i].gameObject.SetActive(false);
        }

        Text GetLabel(int i)
        {
            while (labels.Count <= i)
            {
                var t = UIKit.Label(labelRoot, "", 28, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                t.rectTransform.anchorMin = t.rectTransform.anchorMax = Vector2.zero; t.rectTransform.sizeDelta = new Vector2(420, 50); t.horizontalOverflow = HorizontalWrapMode.Overflow;
                UIKit.Outlined(t); labels.Add(t);
            }
            labels[i].gameObject.SetActive(true); return labels[i];
        }

        void RecalcCentroids()
        {
            centroids.Clear();
            var sum = new Dictionary<string, Vector3>(); var cnt = new Dictionary<string, float>(); var best = new Dictionary<string, Province>();
            for (int i = 1; i < Game.provs.Length; i++)
            {
                var p = Game.provs[i];
                Vector3 s; float n; sum.TryGetValue(p.owner, out s); cnt.TryGetValue(p.owner, out n);
                float w = Mathf.Sqrt(p.area);
                sum[p.owner] = s + p.pos * w; cnt[p.owner] = n + w;
            }
            foreach (var kv in sum) { var c = kv.Value / cnt[kv.Key]; c.y = 0.5f; centroids[kv.Key] = c; }
        }

        public void ShowGameOver(string title, string text)
        {
            var dim = UIKit.Panel(canvas.transform, Theme.Dim, false, "GameOver"); UIKit.Stretch(dim.rectTransform);
            var p = UIKit.Panel(dim.transform, Theme.Panel, true); UIKit.Place(p.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, 0, 0, 900, 400);
            var t = UIKit.Label(p.transform, title, 54, Theme.Bad, TextAnchor.MiddleCenter, FontStyle.Bold); UIKit.Place(t.rectTransform, 0.5f, 1, 0.5f, 1, 0, -30, 860, 80);
            var d = UIKit.Label(p.transform, text, 30, Theme.Text, TextAnchor.MiddleCenter); UIKit.Place(d.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, 0, 10, 820, 140);
            var b = UIKit.Btn(p.transform, "Ana Menü", Theme.BtnAccent, () => { Destroy(dim.gameObject); GameManager.I.ToMainMenu(); }, 32);
            UIKit.Place((RectTransform)b.transform, 0.5f, 0, 0.5f, 0, 0, 30, 360, 80);
        }
    }
}
