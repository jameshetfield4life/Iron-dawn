using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace IronDawn
{
    public partial class HUD : MonoBehaviour
    {
        public static HUD I;
        Canvas canvas, flagCanvas, labelCanvas;
        RectTransform safe;
        GameObject hudRoot, topBg;
        Text tCountry, tIdeo, tDate, tSpeed, tPP, tStab, tWS, tFac, tMan, tDiv;
        RawImage flagImg, playIcon;
        Button playBtn; int lastSpeed = 1;
        Button focusBarBtn; Text focusBarText; Image focusFill; Image focusBarBg;
        // il paneli
        RectTransform provPanel; Text provTitle, provInfo, provCities; RawImage provFlag; RectTransform provActions;
        Button bCiv, bMil, bWorks; RectTransform worksRow; bool worksOpen; Button[] bWork = new Button[4]; Button[] bDeploy = new Button[4]; Button bDiplo;
        // birlik paneli
        RectTransform unitPanel; RectTransform unitList; Text unitTitle;
        // toast
        RectTransform toastRoot; List<KeyValuePair<RectTransform, float>> toasts = new List<KeyValuePair<RectTransform, float>>();
        // bayraklar & etiketler
        RectTransform flagRoot, labelRoot;
        List<FlagWidget> flags = new List<FlagWidget>(); List<Text> labels = new List<Text>();
        float nextRefresh;
        GameObject sideAlert;

        class FlagWidget { public Button btn; public Image border; public RawImage flag; public Text txt; public RawImage kind; public Image barFill; public int prov; public string owner; public RectTransform rt; public List<Division> units; }

        void Awake() { I = this; }

        public void Build()
        {
            canvas = UIKit.NewCanvas("HUDCanvas", 20);
            flagCanvas = UIKit.NewCanvas("FlagCanvas", 5);
            labelCanvas = UIKit.NewCanvas("LabelCanvas", 3);
            labelRoot = UIKit.R(labelCanvas.transform, "Labels"); UIKit.Stretch(labelRoot);
            flagRoot = UIKit.R(flagCanvas.transform, "Flags"); UIKit.Stretch(flagRoot);
            // ust cubuk zemini tum genisligi (centik dahil) kaplar
            var bg = UIKit.Panel(canvas.transform, Theme.Bg, false, "TopBg"); topBg = bg.gameObject;
            var brt = bg.rectTransform; brt.anchorMin = new Vector2(0, 1); brt.anchorMax = new Vector2(1, 1); brt.pivot = new Vector2(0.5f, 1); brt.anchoredPosition = Vector2.zero;
            var sa = Screen.safeArea;
            float topInset = (Screen.height - sa.yMax) / Mathf.Max(0.01f, canvas.scaleFactor);
            brt.sizeDelta = new Vector2(0, 84 + Mathf.Max(0f, topInset));
            var line = UIKit.Panel(bg.transform, Theme.Accent, false, "Line"); var lrt = line.rectTransform; lrt.anchorMin = Vector2.zero; lrt.anchorMax = new Vector2(1, 0); lrt.pivot = new Vector2(0.5f, 0); lrt.anchoredPosition = Vector2.zero; lrt.sizeDelta = new Vector2(0, 3);
            safe = UIKit.R(canvas.transform, "Safe"); UIKit.ApplySafeArea(safe);
            hudRoot = safe.gameObject;
            BuildTopBar(); BuildFocusBar(); BuildBottomMenu(); BuildSpeed(); BuildProvincePanel(); BuildUnitPanel(); BuildWarUI(); BuildAlerts();
            toastRoot = UIKit.R(safe, "Toasts"); UIKit.Place(toastRoot, 1, 1, 1, 1, -10, -92, 390, 300);
            Game.OnNotify += Toast;
            Selection.Changed += RefreshPanels;
            Game.OnDay += () => { RefreshTop(); RefreshPanels(); };
            SetVisible(false);
        }

        public void SetVisible(bool v)
        {
            topBg.SetActive(v); hudRoot.SetActive(v); flagRoot.gameObject.SetActive(v); labelRoot.gameObject.SetActive(v);
            if (v) { ResetWarUI(); ResetAlerts(); RefreshTop(); RefreshPanels(); }
        }

        // ------------------ ust cubuk ------------------
        void Chip(Transform parent, string icon, string label, Color col, out Text value, float w)
        {
            var p = UIKit.Panel(parent, new Color(0.04f, 0.05f, 0.06f, 0.85f), true, "Chip");
            var le = UIKit.Item(p.rectTransform, 66, w); le.minWidth = w;
            var i = UIKit.Icon(p.transform, icon, col); UIKit.Place(i.rectTransform, 0, 0.5f, 0, 0.5f, 8, 0, 36, 36);
            value = UIKit.Label(p.transform, "-", 27, Theme.Text, TextAnchor.UpperLeft, FontStyle.Bold); UIKit.Stretch(value.rectTransform, 50, 22, 2, 5);
            value.horizontalOverflow = HorizontalWrapMode.Overflow;
            var l = UIKit.Label(p.transform, label, 15, col, TextAnchor.LowerLeft); UIKit.Stretch(l.rectTransform, 50, 5, 2, 40);
            l.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        void BuildTopBar()
        {
            var self = UIKit.Btn(safe, "", new Color(0, 0, 0, 0.01f), () => UIManager.I.diplomacy.Show());
            UIKit.Place((RectTransform)self.transform, 0, 1, 0, 1, 6, -4, 340, 76);
            flagImg = UIKit.Flag(self.transform, Game.playerTag, 108, 72); UIKit.PlaceFlag(flagImg, 0, 0.5f, 0, 0.5f, 4, 0, 108, 72);
            tCountry = UIKit.Label(self.transform, "", 27, Theme.Text, TextAnchor.LowerLeft, FontStyle.Bold); UIKit.Place(tCountry.rectTransform, 0, 0.5f, 0, 0, 122, 2, 216, 34);
            tCountry.resizeTextForBestFit = true; tCountry.resizeTextMinSize = 15; tCountry.resizeTextMaxSize = 27;
            tIdeo = UIKit.Label(self.transform, "", 17, Theme.TextDim, TextAnchor.UpperLeft); UIKit.Place(tIdeo.rectTransform, 0, 0.5f, 0, 1, 122, -2, 216, 26);
            tIdeo.resizeTextForBestFit = true; tIdeo.resizeTextMinSize = 12; tIdeo.resizeTextMaxSize = 17;

            var chips = UIKit.R(safe, "Chips");
            UIKit.Place(chips, 0, 1, 0, 1, 354, -9, 900, 66);
            var hl = chips.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 6; hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;
            Chip(chips, "pp", "GÜÇ", Theme.Accent, out tPP, 134);
            Chip(chips, "stab", "İSTİKRAR", new Color(0.5f, 0.8f, 0.9f), out tStab, 134);
            Chip(chips, "war", "SAVAŞ", new Color(0.95f, 0.55f, 0.45f), out tWS, 130);
            Chip(chips, "prod", "FABRİKA", new Color(0.7f, 0.85f, 0.6f), out tFac, 134);
            Chip(chips, "man", "İNSAN", new Color(0.85f, 0.8f, 0.6f), out tMan, 138);
            Chip(chips, "div", "TÜMEN", new Color(0.8f, 0.75f, 0.95f), out tDiv, 118);
        }

        // ------------------ hiz ve tarih (sag alt) ------------------
        void BuildSpeed()
        {
            var p = UIKit.Panel(safe, Theme.Bg, true, "Speed");
            UIKit.Place(p.rectTransform, 1, 0, 1, 0, -10, 10, 452, 112);
            var minus = UIKit.IconBtn(p.transform, "minus", null, Theme.Btn, () => GameManager.I.SetSpeed(Mathf.Max(1, GameManager.I.speed - 1)), 34);
            UIKit.Place((RectTransform)minus.transform, 0, 0.5f, 0, 0.5f, 8, 0, 76, 96);
            tDate = UIKit.Label(p.transform, "", 25, Theme.Text, TextAnchor.LowerCenter, FontStyle.Bold); UIKit.Place(tDate.rectTransform, 0, 0.5f, 0, 0, 88, 2, 164, 40); tDate.horizontalOverflow = HorizontalWrapMode.Overflow;
            tSpeed = UIKit.Label(p.transform, "", 19, Theme.Accent, TextAnchor.UpperCenter, FontStyle.Bold); UIKit.Place(tSpeed.rectTransform, 0, 0.5f, 0, 1, 88, -4, 164, 30);
            var plus = UIKit.IconBtn(p.transform, "plus", null, Theme.Btn, () => GameManager.I.SetSpeed(GameManager.I.speed + 1), 34);
            UIKit.Place((RectTransform)plus.transform, 0, 0.5f, 0, 0.5f, 256, 0, 76, 96);
            playBtn = UIKit.IconBtn(p.transform, "play", null, Theme.BtnAccent, TogglePause, 48);
            UIKit.Place((RectTransform)playBtn.transform, 1, 0.5f, 1, 0.5f, -8, 0, 104, 96);
            playIcon = playBtn.GetComponentInChildren<RawImage>();
        }

        void TogglePause()
        {
            if (GameManager.I.speed > 0) { lastSpeed = GameManager.I.speed; GameManager.I.SetSpeed(0); }
            else GameManager.I.SetSpeed(Mathf.Max(1, lastSpeed));
            RefreshTop();
        }

        // ------------------ alt menu (sol alt) ------------------
        void BuildBottomMenu()
        {
            var p = UIKit.Panel(safe, Theme.Bg, true, "BottomMenu");
            UIKit.Place(p.rectTransform, 0, 0, 0, 0, 10, 10, 872, 112);
            string[] icons = { "focus", "prod", "diplo", "decision", "div", "pp", "map", "menu" };
            string[] names = { "Odak", "Üretim", "Diplomasi", "Kararlar", "Ordular", "Yönetim", "Siyasi", "Menü" };
            Button mapBtn = null;
            Action[] acts = {
                () => UIManager.I.focus.Show(), () => UIManager.I.production.Show(), () => UIManager.I.diplomacy.Show(),
                () => UIManager.I.decisions.Show(),
                () => ToggleArmies(),
                () => UIManager.I.manage.Open(ManageScreen.TabResearch),
                () => {
                    var m = (MapMode)(((int)MapRenderer.I.mode + 1) % 5); MapRenderer.I.SetMode(m);
                    UIKit.SetText(mapBtn, m == MapMode.Political ? "Siyasi" : m == MapMode.Terrain ? "Arazi" : m == MapMode.Alliance ? "İttifak" : m == MapMode.Supply ? "İkmal" : "Tahkimat");
                },
                () => UIManager.I.pause.Show() };
            for (int i = 0; i < names.Length; i++)
            {
                var b = UIKit.IconBtn(p.transform, icons[i], names[i], Theme.Btn, acts[i], 50, 19);
                UIKit.Place((RectTransform)b.transform, 0, 0.5f, 0, 0.5f, 8 + i * 108, 0, 102, 96);
                if (i == 6) mapBtn = b;
                if (i == 0)
                {
                    var al = UIKit.Panel(b.transform, Theme.Bad, true, "Alert"); UIKit.Place(al.rectTransform, 1, 1, 0.5f, 0.5f, -12, -12, 24, 24); al.raycastTarget = false;
                    sideAlert = al.gameObject;
                }
            }
        }

        // ------------------ odak cubugu ------------------
        void BuildFocusBar()
        {
            var bg = UIKit.Panel(safe, Theme.Bg, true, "FocusBar");
            UIKit.Place(bg.rectTransform, 0, 1, 0, 1, 10, -92, 440, 62);
            focusBarBg = bg;
            focusBarBtn = bg.gameObject.AddComponent<Button>(); focusBarBtn.targetGraphic = bg;
            focusBarBtn.onClick.AddListener(() => UIManager.I.focus.Show());
            var ic = UIKit.Icon(bg.transform, "focus", Theme.Accent); UIKit.Place(ic.rectTransform, 0, 0.5f, 0, 0.5f, 10, 0, 40, 40);
            focusBarText = UIKit.Label(bg.transform, "", 20, Theme.Text, TextAnchor.UpperLeft, FontStyle.Bold); UIKit.Place(focusBarText.rectTransform, 0, 1, 0, 1, 60, -7, 370, 28);
            var bar = UIKit.Bar(bg.transform, new Color(0, 0, 0, 0.5f), Theme.Accent, out focusFill);
            UIKit.Place(bar.rectTransform, 0, 0, 0, 0, 60, 9, 368, 14);
        }

        // ------------------ il paneli (alt sayfa) ------------------
        void BuildProvincePanel()
        {
            var p = UIKit.Panel(safe, Theme.Panel, true, "ProvincePanel");
            provPanel = p.rectTransform; UIKit.Place(provPanel, 0.5f, 0, 0.5f, 0, 0, 132, 1000, 236);
            var top = UIKit.Panel(p.transform, Theme.Accent, false, "Top"); UIKit.Place(top.rectTransform, 0, 1, 0, 1, 0, 0, 0, 4); top.rectTransform.anchorMax = new Vector2(1, 1); top.rectTransform.sizeDelta = new Vector2(0, 4);
            provFlag = UIKit.Flag(p.transform, null, 96, 64); UIKit.PlaceFlag(provFlag, 0, 1, 0, 1, 16, -16, 96, 64);
            provTitle = UIKit.Label(p.transform, "", 30, Theme.Text, TextAnchor.UpperLeft, FontStyle.Bold); UIKit.Place(provTitle.rectTransform, 0, 1, 0, 1, 128, -14, 780, 40);
            provInfo = UIKit.Label(p.transform, "", 20, Theme.TextDim, TextAnchor.UpperLeft); UIKit.Place(provInfo.rectTransform, 0, 1, 0, 1, 128, -54, 850, 52);
            provCities = UIKit.Label(p.transform, "", 19, Theme.Accent, TextAnchor.UpperLeft); UIKit.Place(provCities.rectTransform, 0, 1, 0, 1, 128, -106, 850, 26);
            var close = UIKit.IconBtn(p.transform, "close", null, Theme.BtnDanger, () => Selection.Clear(), 30); UIKit.Place((RectTransform)close.transform, 1, 1, 1, 1, -10, -12, 68, 60);
            provActions = UIKit.R(p.transform, "Actions"); UIKit.Place(provActions, 0, 0, 0, 0, 12, 12, 976, 84);
            var hl = provActions.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 8; hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;
            bCiv = UIKit.Btn(provActions, "+ Sivil Fabrika", Theme.Btn, () => Build(false), 21);
            bMil = UIKit.Btn(provActions, "+ Askeri Fabrika", Theme.Btn, () => Build(true), 21);
            for (int i = 0; i < 4; i++) { int t = i; bDeploy[i] = UIKit.Btn(provActions, "Konuşlandır", Theme.BtnAccent, () => Deploy((UnitType)t), 21); }
            bWorks = UIKit.Btn(provActions, "Yapılar", Theme.Btn, () => { worksOpen = !worksOpen; RefreshPanels(); }, 21);
            var wr = UIKit.Panel(safe, Theme.Panel, true, "Works"); worksRow = wr.rectTransform; UIKit.Place(worksRow, 0.5f, 0, 0.5f, 0, 0, 374, 1000, 92);
            var whl = wr.gameObject.AddComponent<HorizontalLayoutGroup>(); whl.spacing = 8; whl.padding = new RectOffset(10, 10, 8, 8); whl.childControlWidth = true; whl.childControlHeight = true; whl.childForceExpandWidth = true; whl.childForceExpandHeight = true;
            for (int i = 0; i < 4; i++) { int kind = i + 2; bWork[i] = UIKit.Btn(wr.transform, "", Theme.Btn, () => { string err; if (!Sim.StartWorks(Game.Player, Selection.province, kind, out err)) Toast(err, 2); else Toast("İnşaat başlatıldı.", 1); RefreshPanels(); }, 20); }
            wr.gameObject.SetActive(false);
            bDiplo = UIKit.Btn(provActions, "Diplomasi", Theme.Btn, () => { var pr = Game.provs[Selection.province]; UIManager.I.diplomacy.ShowFor(pr.owner); }, 23);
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

        // ------------------ birlik paneli (sag) ------------------
        void BuildUnitPanel()
        {
            var p = UIKit.Panel(safe, Theme.Panel, true, "UnitPanel");
            unitPanel = p.rectTransform; unitPanel.anchorMin = new Vector2(1, 0); unitPanel.anchorMax = new Vector2(1, 1); unitPanel.pivot = new Vector2(1, 0.5f);
            unitPanel.offsetMin = new Vector2(-462, 130); unitPanel.offsetMax = new Vector2(-10, -92);
            var top = UIKit.Panel(p.transform, Theme.Accent, false, "Top"); UIKit.Place(top.rectTransform, 0, 1, 0, 1, 0, 0, 0, 4); top.rectTransform.anchorMax = new Vector2(1, 1); top.rectTransform.sizeDelta = new Vector2(0, 4);
            unitTitle = UIKit.Label(p.transform, "", 25, Theme.Text, TextAnchor.MiddleLeft, FontStyle.Bold); UIKit.Place(unitTitle.rectTransform, 0, 1, 0, 1, 16, -12, 340, 56);
            var close = UIKit.IconBtn(p.transform, "close", null, Theme.BtnDanger, () => Selection.Clear(), 28); UIKit.Place((RectTransform)close.transform, 1, 1, 1, 1, -10, -10, 68, 58);
            ScrollRect sr; unitList = UIKit.Scroll(p.transform, true, false, out sr);
            var srt = (RectTransform)sr.transform; srt.anchorMin = Vector2.zero; srt.anchorMax = Vector2.one; srt.offsetMin = new Vector2(8, 248); srt.offsetMax = new Vector2(-8, -76);
            BuildUnitButtons(p.transform);
            var hint = UIKit.Label(p.transform, "Hedef için haritada bir yere dokun", 17, Theme.TextDim, TextAnchor.MiddleCenter); UIKit.Place(hint.rectTransform, 0.5f, 0, 0.5f, 0, 0, 6, 430, 26);
            unitPanel.gameObject.SetActive(false);
        }

        // ------------------ yenileme ------------------
        void Update()
        {
            if (!Game.inGame || !hudRoot.activeSelf) return;
            if (Time.unscaledTime > nextRefresh) { nextRefresh = Time.unscaledTime + 0.25f; RefreshTop(); }
            UpdateWarUI(); AlertsTick();
            // toast omru
            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                if (Time.unscaledTime > toasts[i].Value) { Destroy(toasts[i].Key.gameObject); toasts.RemoveAt(i); LayoutToasts(); }
            }
        }

        public void RefreshTop()
        {
            var c = Game.Player; if (c == null) return;
            UIKit.SetFlag(flagImg, c.tag); tCountry.text = c.name; tIdeo.text = U.IdeoName(c.ideology) + " · " + c.leader;
            tDate.text = U.DateStr(Game.date);
            tPP.text = Mathf.FloorToInt(c.pp).ToString(); tStab.text = U.Pct(c.stability); tWS.text = U.Pct(c.warSupport);
            tFac.text = c.civ + "/" + c.mil; tMan.text = U.Num(c.manpower * 1000f); tDiv.text = Game.DivisionCount(c.tag).ToString();
            int sp = GameManager.I.speed;
            tSpeed.text = sp == 0 ? "DURDURULDU" : "HIZ " + new string('»', sp);
            playIcon.texture = UIKit.IconTex(sp == 0 ? "play" : "pause");
            // odak
            if (c.curFocus != null)
            {
                var f = FocusTrees.Get(c.focusTree, c.curFocus);
                focusBarText.text = f.name + "  (" + Mathf.FloorToInt(c.focusProg) + "/" + f.days + ")";
                UIKit.SetBar(focusFill, c.focusProg / f.days);
            }
            else { focusBarText.text = "Odak seçilmedi - dokun"; UIKit.SetBar(focusFill, 0f); }
            sideAlert.SetActive(c.curFocus == null);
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
                RefreshUnitButtons();
                foreach (var d in Selection.units)
                {
                    var row = UIKit.Panel(unitList, Theme.PanelLight, true, "Row"); UIKit.Item(row.rectTransform, 68);
                    var n = UIKit.Label(row.transform, d.name, 20, Theme.Text, TextAnchor.UpperLeft, FontStyle.Bold); UIKit.Place(n.rectTransform, 0, 1, 0, 1, 12, -6, 300, 28);
                    if (d.tmpl != null) n.text = d.name + (d.xp >= 30f ? " ★" : "") + (d.xp >= 70f ? "★" : "");
                    string st = !d.supplied ? "İKMALSİZ" : d.fighting ? "SAVAŞTA" : (d.path.Count > 0 ? "Yolda" : "Bekliyor");
                    var s = UIKit.Label(row.transform, st, 17, d.fighting || !d.supplied ? Theme.Bad : Theme.TextDim, TextAnchor.UpperRight); UIKit.Place(s.rectTransform, 1, 1, 1, 1, -12, -8, 120, 26);
                    Image f1, f2;
                    var b1 = UIKit.Bar(row.transform, new Color(0, 0, 0, 0.5f), Theme.Good, out f1); UIKit.Place(b1.rectTransform, 0, 0, 0, 0, 12, 10, 195, 14); UIKit.SetBar(f1, d.strength / 100f);
                    var b2 = UIKit.Bar(row.transform, new Color(0, 0, 0, 0.5f), new Color(0.4f, 0.6f, 0.95f), out f2); UIKit.Place(b2.rectTransform, 0, 0, 0, 0, 218, 10, 195, 14); UIKit.SetBar(f2, d.org / d.MaxOrg);
                }
            }
            // il paneli
            int pid = Selection.province;
            bool show = pid > 0 && !hasUnits;
            provPanel.gameObject.SetActive(show);
            worksRow.gameObject.SetActive(false);
            if (!show) return;
            var p = Game.provs[pid];
            if (p.IsSea)
            {
                UIKit.SetFlag(provFlag, null);
                provTitle.text = p.name;
                provInfo.text = "Deniz bölgesi   |   Birlik sayısı: " + CountAt(pid) + "\nFiloları kıyı eyaletinden konuşlandır. Kara birlikleri denizden nakliye gemisiyle geçebilir.";
                provCities.text = "";
                bCiv.gameObject.SetActive(false); bMil.gameObject.SetActive(false); bWorks.gameObject.SetActive(false); bDiplo.gameObject.SetActive(false);
                for (int i = 0; i < 4; i++) bDeploy[i].gameObject.SetActive(false);
                return;
            }
            var owner = Game.C(p.owner);
            UIKit.SetFlag(provFlag, p.owner);
            provTitle.text = p.name + "  ·  " + (owner != null ? owner.name : "?");
            var ctl = Game.C(p.controller);
            string occ = p.controller != p.owner && ctl != null ? "   |   İşgal: " + ctl.name : "";
            int wx = Sim.Weather(p); if (wx > 0) occ += "   |   " + (wx == 1 ? "Kış" : "Çamur");
            provInfo.text = "Arazi: " + U.TerrainName(p.terrain) + "   |   Zafer Puanı: " + p.vp + "   |   Fabrika (S/A): " + p.civ + "/" + p.mil + (p.fort > 0 ? "   |   Kale " + p.fort : "") + (p.damage > 0.05f ? "   |   Hasar " + U.Pct(p.damage) : "") + occ + "\nBirlik sayısı: " + CountAt(pid) + "   |   Yüzölçümü: " + U.Num(p.area) + " km²";
            var sb = new System.Text.StringBuilder(); foreach (var c in p.cities) { if (sb.Length > 0) sb.Append(", "); sb.Append(c.name); }
            provCities.text = sb.Length > 0 ? "Şehirler: " + sb : "";
            bool own = p.owner == me.tag && p.controller == me.tag;
            bCiv.gameObject.SetActive(own); bMil.gameObject.SetActive(own); bWorks.gameObject.SetActive(own);
            worksRow.gameObject.SetActive(own && worksOpen);
            int[] lv = { p.fort, p.infra, p.airbase, p.port };
            for (int i = 0; i < 4; i++) { UIKit.SetText(bWork[i], "+ " + char.ToUpper(Construction.Names[i + 2][0]) + Construction.Names[i + 2].Substring(1) + "  (" + lv[i] + "/5)"); bWork[i].interactable = lv[i] < 5 && (i != 3 || p.coastal); }
            for (int i = 0; i < 4; i++)
            {
                bool can = own && me.pool[i] > 0 && (i != (int)UnitType.Navy || Sim.SeaNext(pid) != 0);
                bDeploy[i].gameObject.SetActive(can);
                string nm = i == 0 ? "Piyade" : (i == 1 ? "Zırhlı" : (i == 2 ? "Hava" : "Filo"));
                UIKit.SetText(bDeploy[i], "+ " + nm + " (" + me.pool[i] + ")");
            }
            bDiplo.gameObject.SetActive(p.owner != me.tag && owner != null && owner.alive);
        }

        int CountAt(int pid) { int n = 0; foreach (var d in Game.divisions) if (d.prov == pid) n++; return n; }

        // ------------------ bildirim ------------------
        public void Toast(string msg, int level)
        {
            if (toastRoot == null) return;
            if (Game.inGame) Sfx.Play(level == 2 && msg.Contains("savaş") ? "war" : "notify", 0.6f, level == 2 ? 0.3f : 1.5f);
            var p = UIKit.Panel(toastRoot, new Color(0.08f, 0.1f, 0.12f, 0.92f), true, "Toast");
            p.rectTransform.sizeDelta = new Vector2(390, 44); p.rectTransform.anchorMin = p.rectTransform.anchorMax = new Vector2(1, 1); p.rectTransform.pivot = new Vector2(1, 1);
            var bar = UIKit.Panel(p.transform, level == 2 ? Theme.Bad : (level == 1 ? Theme.Good : Theme.Accent), false, "Bar"); UIKit.Place(bar.rectTransform, 0, 0.5f, 0, 0.5f, 0, 0, 5, 44);
            var t = UIKit.Label(p.transform, msg, 15, Theme.Text, TextAnchor.MiddleLeft); UIKit.Stretch(t.rectTransform, 16, 2, 8, 2);
            p.raycastTarget = false;
            toasts.Insert(0, new KeyValuePair<RectTransform, float>(p.rectTransform, Time.unscaledTime + 5f));
            if (toasts.Count > 3) { var last = toasts[toasts.Count - 1]; Destroy(last.Key.gameObject); toasts.RemoveAt(toasts.Count - 1); }
            LayoutToasts();
        }

        void LayoutToasts() { for (int i = 0; i < toasts.Count; i++) toasts[i].Key.anchoredPosition = new Vector2(0, -i * 48); }

        // ------------------ bayraklar ve etiketler ------------------
        class Stack { public int key, pri, prov; public string owner; public List<Division> units; public Vector2 at; }
        List<FlagWidget> shown = new List<FlagWidget>();
        Dictionary<string, int> ownerIdx = new Dictionary<string, int>();
        const float CW = 84f, CH = 36f;

        // model gosterilecek temsilci birlikler: kimlik -> ayaklarinin dunya konumu
        public readonly Dictionary<int, Vector3> models = new Dictionary<int, Vector3>();
        class Bubble { public RectTransform rt; public RawImage ring; public Text txt; public int prov; }
        List<Bubble> bubbles = new List<Bubble>(); int bubbleCount;
        const float ModelH = 86f, ModelDist = 75f;

        void LateUpdate()
        {
            models.Clear();
            if (!Game.inGame || MapCamera.I == null || !hudRoot.activeSelf) return;
            var cam = MapCamera.I.cam;
            float sf = flagCanvas.scaleFactor;
            float dist = MapCamera.I.dist;
            bool figures = dist < ModelDist;
            var byProv = new Dictionary<int, Stack>();
            foreach (var d in Game.divisions)
            {
                // tarafsiz ulkelerin birlikleri yalnizca cok yakinda gorunur
                bool mine = d.owner == Game.playerTag;
                if (!mine && !d.selected && dist >= 26f && !Game.Allied(Game.playerTag, d.owner) && !Game.AtWar(Game.playerTag, d.owner)) continue;
                int owner; if (!ownerIdx.TryGetValue(d.owner, out owner)) { owner = Game.countries.FindIndex(c => c.tag == d.owner); ownerIdx[d.owner] = owner; }
                // hareket edenler ayri gosterilir ki yuruyusu gorulsun
                int key = d.prov * 512 + owner * 2 + (d.path.Count > 0 ? 1 : 0);
                Stack st; if (!byProv.TryGetValue(key, out st)) { st = new Stack { key = key, prov = d.prov, owner = d.owner, units = new List<Division>() }; byProv[key] = st; }
                st.units.Add(d);
            }
            var order = new List<Stack>(byProv.Values);
            foreach (var st in order) st.pri = Priority(st.units);
            // sira her karede ayni olmali; aksi halde sayaclar titrer
            order.Sort((x, y) => x.pri != y.pri ? y.pri.CompareTo(x.pri) : x.key.CompareTo(y.key));
            // ekranda yakin duran ayni ulke yiginlari tek sayacta toplanir
            float mx = dist < 14f ? 0f : dist < 120f ? 130f : 210f, my = figures ? 130f : mx * 0.6f;
            float tall = figures ? CH + ModelH : CH;
            var clusters = new List<Stack>();
            foreach (var st in order)
            {
                Vector3 sp = cam.WorldToScreenPoint(UnitVisuals.WorldPos(st.units[0]));
                if (sp.z < 0 || sp.x < -150 || sp.y < -150 || sp.x > Screen.width + 150 || sp.y > Screen.height + 150) continue;
                st.at = new Vector2(sp.x / sf, sp.y / sf);
                Stack into = null;
                if (mx > 0f) foreach (var c in clusters) if (c.owner == st.owner && Mathf.Abs(c.at.x - st.at.x) < mx && Mathf.Abs(c.at.y - st.at.y) < my) { into = c; break; }
                if (into != null) into.units.AddRange(st.units); else clusters.Add(st);
            }
            shown.Clear();
            var placed = new List<Vector2>();
            int used = 0;
            var offsets = new[] { Vector2.zero, new Vector2(CW + 3, 0), new Vector2(-CW - 3, 0), new Vector2(0, -tall - 3), new Vector2(0, tall + 3) };
            foreach (var st in clusters)
            {
                Vector2 at = st.at; bool free = false;
                foreach (var o in offsets)
                {
                    at = st.at + o; free = true;
                    foreach (var q in placed) if (Mathf.Abs(q.x - at.x) < CW + 1 && Mathf.Abs(q.y - at.y) < tall) { free = false; break; }
                    if (free) break;
                }
                if (!free) { if (st.pri < 2) continue; at = st.at; }
                placed.Add(at);
                var l = st.units;
                var w = GetFlag(used++);
                w.prov = st.prov; w.owner = st.owner; w.units = l;
                w.btn.gameObject.SetActive(true);
                shown.Add(w);
                bool sel = l.Exists(x => x.selected);
                UIKit.SetFlag(w.flag, st.owner);
                w.border.color = sel ? Color.white : st.owner == Game.playerTag ? Theme.Accent
                    : Game.AtWar(Game.playerTag, st.owner) ? Theme.Bad : Game.Allied(Game.playerTag, st.owner) ? new Color(0.35f, 0.6f, 0.9f) : new Color(0.05f, 0.05f, 0.06f, 0.95f);
                float str = 0; bool fight = false, dry = false;
                foreach (var x in l) { str += x.strength; if (x.fighting) fight = true; if (!x.supplied) dry = true; }
                w.txt.text = l.Count + (fight ? " !" : "");
                w.txt.color = dry && st.owner == Game.playerTag ? new Color(1f, 0.55f, 0.1f) : fight ? new Color(1f, 0.6f, 0.45f) : Color.white;
                UIKit.SetBar(w.barFill, str / (100f * l.Count));
                // asker modelinde sayac ayaklarin altinda durur
                w.rt.anchoredPosition = figures ? at + new Vector2(0, -2f) : at + new Vector2(0, CH * 0.5f);
                if (figures)
                {
                    Vector3 ground;
                    var rep = l[0]; foreach (var x in l) if (UnitVisuals.RepScore(x) > UnitVisuals.RepScore(rep)) rep = x;
                    if (MapRenderer.Raycast(cam, at * sf, out ground)) models[rep.id] = ground;
                }
            }
            for (int i = used; i < flags.Count; i++) flags[i].btn.gameObject.SetActive(false);
            UpdateBubbles(cam, sf, dist);
            UpdateLabels(cam, sf);
        }

        void UpdateBubbles(Camera cam, float sf, float dist)
        {
            bubbleCount = 0;
            var seen = new HashSet<int>();
            foreach (var d in Game.divisions)
            {
                if (!d.fighting || seen.Contains(d.fightTarget)) continue;
                var t = Game.provs[d.fightTarget];
                bool ours = d.owner == Game.playerTag || t.controller == Game.playerTag || Game.Allied(Game.playerTag, d.owner) || Game.Allied(Game.playerTag, t.controller);
                if (!ours && dist > 30f) continue;
                seen.Add(d.fightTarget);
                Vector3 sp = cam.WorldToScreenPoint(Vector3.Lerp(Game.provs[d.prov].pos, t.pos, 0.6f));
                if (sp.z < 0 || sp.x < 0 || sp.y < 0 || sp.x > Screen.width || sp.y > Screen.height) continue;
                var att = new List<Division>(); var def = new List<Division>(); float chance;
                if (!Sim.Battle(d.fightTarget, att, def, out chance)) continue;
                bool weAttack = att.Exists(x => x.owner == Game.playerTag || Game.Allied(Game.playerTag, x.owner));
                var b = GetBubble(bubbleCount++);
                b.prov = d.fightTarget;
                b.rt.anchoredPosition = new Vector2(sp.x / sf, sp.y / sf);
                b.ring.color = !ours ? new Color(0.55f, 0.56f, 0.6f) : (chance >= 0.5f) == weAttack ? new Color(0.28f, 0.75f, 0.32f) : new Color(0.9f, 0.24f, 0.2f);
                float pulse = 1f + Mathf.Sin(Time.unscaledTime * 4f + b.prov) * 0.04f;
                b.rt.localScale = Vector3.one * pulse;
                b.txt.text = "" + Mathf.RoundToInt((weAttack || !ours ? chance : 1f - chance) * 100f);
                if (bubbleCount >= 30) break;
            }
            for (int i = bubbleCount; i < bubbles.Count; i++) bubbles[i].rt.gameObject.SetActive(false);
        }

        // HoI4 tarzi yuvarlak savas simgesi: capraz tufekler, renkli halka, kazanma yuzdesi
        Bubble GetBubble(int i)
        {
            while (bubbles.Count <= i)
            {
                var core = UIKit.Icon(flagRoot, "b_core", Color.white);
                var rt = core.rectTransform; rt.anchorMin = rt.anchorMax = Vector2.zero; rt.sizeDelta = new Vector2(68, 68); rt.pivot = new Vector2(0.5f, 0.5f);
                var ring = UIKit.Icon(core.transform, "b_ring", Color.white); UIKit.Stretch(ring.rectTransform, 1, 1, 1, 1);
                var cross = UIKit.Icon(core.transform, "b_cross", Color.white); UIKit.Place(cross.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, 0, 7, 46, 46);
                var plate = UIKit.Panel(core.transform, new Color(0.06f, 0.06f, 0.07f, 0.96f), true, "Pct"); plate.raycastTarget = false;
                UIKit.Place(plate.rectTransform, 0.5f, 0, 0.5f, 0.5f, 0, 6, 44, 24);
                var t = UIKit.Label(plate.transform, "", 19, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold); UIKit.Stretch(t.rectTransform);
                t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
                bubbles.Add(new Bubble { rt = rt, ring = ring, txt = t });
            }
            bubbles[i].rt.gameObject.SetActive(true); bubbles[i].rt.SetAsLastSibling();
            return bubbles[i];
        }

        int Priority(List<Division> l)
        {
            if (l.Exists(x => x.selected)) return 3;
            if (l[0].owner == Game.playerTag) return 2;
            return Game.AtWar(Game.playerTag, l[0].owner) ? 1 : 0;
        }

        FlagWidget GetFlag(int i)
        {
            while (flags.Count <= i)
            {
                var w = new FlagWidget();
                var border = UIKit.Panel(flagRoot, Color.black, true, "Flag");
                border.raycastTarget = false;
                w.border = border;
                w.rt = border.rectTransform; w.rt.anchorMin = w.rt.anchorMax = Vector2.zero; w.rt.sizeDelta = new Vector2(CW, CH); w.rt.pivot = new Vector2(0.5f, 1f);
                var b = border.gameObject.AddComponent<Button>(); b.enabled = false; w.btn = b;
                var trt = UIKit.R(border.transform, "Tex"); UIKit.Place(trt, 0, 1, 0, 1, 3, -3, 40, 27);
                w.flag = trt.gameObject.AddComponent<RawImage>(); w.flag.raycastTarget = false;
                var num = UIKit.Panel(border.transform, new Color(0.08f, 0.09f, 0.11f, 1f), false, "Num"); UIKit.Place(num.rectTransform, 1, 1, 1, 1, -3, -3, 38, 27); num.raycastTarget = false;
                w.txt = UIKit.Label(num.transform, "", 20, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold); UIKit.Stretch(w.txt.rectTransform);
                Image fill; var bar = UIKit.Bar(border.transform, new Color(0, 0, 0, 0.7f), Theme.Good, out fill); UIKit.Place(bar.rectTransform, 0.5f, 0, 0.5f, 0, 0, 1, 78, 4); bar.raycastTarget = false; fill.raycastTarget = false;
                w.barFill = fill;
                flags.Add(w);
            }
            return flags[i];
        }

        // sayac dokunmalari haritanin kendi dokunma olayindan gelir: parmagin altinda sayac
        // yer degistirse de dokunma kaybolmaz, sayacin ustunden harita da kaydirilabilir
        public bool TryTapCounter(Vector2 screen)
        {
            if (!hudRoot.activeSelf) return false;
            if (PickingFront) return false;
            Vector2 p = screen / flagCanvas.scaleFactor;
            for (int i = 0; i < bubbleCount && i < bubbles.Count; i++)
            {
                Vector2 c = bubbles[i].rt.anchoredPosition;
                if (Mathf.Abs(p.x - c.x) < 42f && Mathf.Abs(p.y - c.y) < 44f) { Sfx.Play("click", 0.7f); OpenBattle(bubbles[i].prov); return true; }
            }
            FlagWidget best = null; float bd = float.MaxValue;
            foreach (var w in shown)
            {
                // dokunma alani sayaci ve ustundeki askeri kapsar
                float up = MapCamera.I.dist < ModelDist ? ModelH : 16f;
                float top = w.rt.anchoredPosition.y + up, bottom = w.rt.anchoredPosition.y - CH - 14f;
                Vector2 c = new Vector2(w.rt.anchoredPosition.x, (top + bottom) * 0.5f);
                float dx = Mathf.Abs(p.x - c.x), dy = Mathf.Abs(p.y - c.y);
                if (dx > CW * 0.5f + 16f || dy > (top - bottom) * 0.5f) continue;
                float d = dx * dx + dy * dy;
                if (d < bd) { bd = d; best = w; }
            }
            if (best == null) return false;
            Sfx.Play("click", 0.7f); OnFlagClick(best);
            return true;
        }

        void OnFlagClick(FlagWidget w)
        {
            if (w.owner == Game.playerTag)
                Selection.SelectUnits(new List<Division>(w.units), w.prov);
            else if (Selection.units.Count > 0) GameManager.I.IssueMove(w.prov);
            else Selection.SelectProvince(w.prov);
        }

        void UpdateLabels(Camera cam, float sf)
        {
            float dist = MapCamera.I.dist;
            int used = 0;
            if (dist <= 30f)
            {
                for (int i = 1; i < Game.provs.Length; i++)
                {
                    var p = Game.provs[i];
                    if (p.IsSea) continue;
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

        public void ShowGameOver(string title, string text)
        {
            Sfx.Play(title.StartsWith("ZAFER") ? "victory" : "war");
            var dim = UIKit.Panel(canvas.transform, Theme.Dim, false, "GameOver"); UIKit.Stretch(dim.rectTransform);
            var p = UIKit.Panel(dim.transform, Theme.Panel, true); UIKit.Place(p.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, 0, 0, 900, 400);
            var t = UIKit.Label(p.transform, title, 54, title == "ZAFER" ? Theme.Good : Theme.Bad, TextAnchor.MiddleCenter, FontStyle.Bold); UIKit.Place(t.rectTransform, 0.5f, 1, 0.5f, 1, 0, -30, 860, 80);
            var d = UIKit.Label(p.transform, text, 30, Theme.Text, TextAnchor.MiddleCenter); UIKit.Place(d.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, 0, 10, 820, 140);
            var b = UIKit.Btn(p.transform, "Ana Menü", Theme.BtnAccent, () => { Destroy(dim.gameObject); GameManager.I.ToMainMenu(); }, 32);
            UIKit.Place((RectTransform)b.transform, 0.5f, 0, 0.5f, 0, 0, 30, 360, 80);
            if (title == "ZAFER")
            {
                UIKit.Place((RectTransform)b.transform, 0.5f, 0, 0.5f, 0, -200, 30, 360, 80);
                var go = UIKit.Btn(p.transform, "Oynamaya Devam", Theme.Btn, () => Destroy(dim.gameObject), 32);
                UIKit.Place((RectTransform)go.transform, 0.5f, 0, 0.5f, 0, 200, 30, 360, 80);
            }
        }
    }
}
