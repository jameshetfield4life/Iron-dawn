using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace IronDawn
{
    // ordu gruplari, uyarilar, savas paneli ve muharebe ekrani
    public partial class HUD
    {
        enum Mode { None, PickFront, DrawArrow, BoxSelect, Paradrop }
        Mode mode = Mode.None;
        ArmyGroup modeGroup;
        public bool PickingFront { get { return mode == Mode.PickFront || mode == Mode.Paradrop; } }
        Button bSpecial;

        RectTransform alertBar, warBar;
        GameObject infoPanel; RectTransform infoBody; Text infoTitle;
        GameObject banner; Text bannerText;
        RectTransform boxRect; Button bBox;
        int battleProv, armyTab; string warTag; bool armies;
        float nextSlow;
        string alertSig = "", warSig = "";
        Button bStop, bHalf, bGather, bGroup, bFront, bMode, bArrow, bArmy;

        void BuildWarUI()
        {
            alertBar = UIKit.R(safe, "Alerts"); UIKit.Place(alertBar, 0, 1, 0, 1, 460, -92, 1000, 58);
            warBar = UIKit.R(safe, "Wars"); UIKit.Place(warBar, 1, 0, 1, 0, -10, 130, 600, 66);
            bBox = UIKit.Btn(safe, "Alan Seç", Theme.Bg, () => { if (mode == Mode.BoxSelect) EndMode(); else StartMode(Mode.BoxSelect, null); }, 24);
            UIKit.Place((RectTransform)bBox.transform, 0, 0, 0, 0, 10, 130, 150, 70);
            var box = UIKit.Panel(safe.parent, new Color(1f, 0.85f, 0.35f, 0.22f), false, "SelectBox"); box.raycastTarget = false;
            boxRect = box.rectTransform; boxRect.anchorMin = boxRect.anchorMax = Vector2.zero; boxRect.pivot = Vector2.zero; boxRect.gameObject.SetActive(false);

            var bn = UIKit.Panel(safe, new Color(0.1f, 0.08f, 0.04f, 0.95f), true, "Banner"); banner = bn.gameObject;
            UIKit.Place(bn.rectTransform, 0.5f, 1, 0.5f, 1, 0, -160, 860, 70);
            bannerText = UIKit.Label(bn.transform, "", 24, Theme.Accent, TextAnchor.MiddleLeft, FontStyle.Bold); UIKit.Place(bannerText.rectTransform, 0, 0.5f, 0, 0.5f, 20, 0, 650, 60);
            var cancel = UIKit.Btn(bn.transform, "Vazgeç", Theme.BtnDanger, EndMode, 22); UIKit.Place((RectTransform)cancel.transform, 1, 0.5f, 1, 0.5f, -8, 0, 160, 56);
            banner.SetActive(false);

            var p = UIKit.Panel(safe, Theme.Panel, true, "InfoPanel");
            infoPanel = p.gameObject; UIKit.Place(p.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, 0, 0, 920, 590);
            var top = UIKit.Panel(p.transform, Theme.Accent, false, "Top"); UIKit.Place(top.rectTransform, 0, 1, 0, 1, 0, 0, 920, 4);
            infoTitle = UIKit.Label(p.transform, "", 29, Theme.Text, TextAnchor.MiddleCenter, FontStyle.Bold); UIKit.Place(infoTitle.rectTransform, 0.5f, 1, 0.5f, 1, 0, -10, 760, 58);
            var close = UIKit.IconBtn(p.transform, "close", null, Theme.BtnDanger, CloseInfo, 28); UIKit.Place((RectTransform)close.transform, 1, 1, 1, 1, -10, -10, 68, 58);
            infoBody = UIKit.R(p.transform, "Body"); UIKit.Place(infoBody, 0.5f, 0, 0.5f, 0, 0, 14, 880, 500);
            infoPanel.SetActive(false);
        }

        void CloseInfo() { battleProv = 0; warTag = null; armies = false; infoPanel.SetActive(false); }

        void UpdateWarUI()
        {
            if (Time.unscaledTime < nextSlow) return;
            nextSlow = Time.unscaledTime + 0.4f;
            RefreshAlerts(); RefreshWars();
            if (infoPanel.activeSelf) { if (battleProv > 0) DrawBattle(); else if (warTag != null) DrawWar(); else if (armies) DrawArmies(); }
        }

        public void ResetWarUI() { alertSig = warSig = ""; nextSlow = 0; if (infoPanel != null) { CloseInfo(); EndMode(); } }

        // ------------------ dokunma / cizim modlari ------------------
        void StartMode(Mode m, ArmyGroup g)
        {
            EndMode(); CloseInfo();
            mode = m; modeGroup = g;
            banner.SetActive(true);
            bannerText.text = m == Mode.Paradrop ? "İndirme için düşman eyaletine dokun" : m == Mode.PickFront ? "Cephe: haritada hedef ülkeye dokun"
                : m == Mode.DrawArrow ? "Parmağınla düşman toprağına doğru ok çiz" : "Parmağınla birliklerin etrafına kutu çiz";
            if (m == Mode.DrawArrow || m == Mode.BoxSelect) MapCamera.I.Capture = OnCapture;
            if (m == Mode.BoxSelect) UIKit.SetText(bBox, "Vazgeç");
        }

        void EndMode()
        {
            mode = Mode.None; modeGroup = null;
            if (MapCamera.I != null) MapCamera.I.Capture = null;
            if (banner != null) banner.SetActive(false);
            if (boxRect != null) boxRect.gameObject.SetActive(false);
            if (bBox != null) UIKit.SetText(bBox, "Alan Seç");
            if (UnitVisuals.I != null) UnitVisuals.I.Preview(null);
        }

        public void FrontTap(int prov)
        {
            if (mode == Mode.Paradrop)
            {
                var d = Selection.units.Find(x => x.tmpl != null && x.tmpl.Para);
                if (d == null || prov <= 0) { EndMode(); return; }
                string why = Warfare.Paradrop(d, prov);
                if (why != null) { Toast(why, 2); return; }
                EndMode(); Sfx.Play("plane"); Toast("Paraşütçüler indi!", 1); Selection.Clear(); return;
            }
            var g = modeGroup;
            if (g == null || !Game.groups.Contains(g)) { EndMode(); return; }
            string msg = prov > 0 ? Command.SetFront(g, prov) : null;
            if (msg == null) { Toast("Sınır komşumuz olan bir ülkenin toprağına dokun.", 0); return; }
            EndMode(); Toast(msg, 1); RefreshPanels();
        }

        void OnCapture(Vector2 from, Vector2 to, bool ended)
        {
            var cam = MapCamera.I.cam;
            if (mode == Mode.BoxSelect)
            {
                Vector2 min = Vector2.Min(from, to), max = Vector2.Max(from, to);
                float sf = canvas.scaleFactor;
                boxRect.gameObject.SetActive(!ended);
                boxRect.anchoredPosition = min / sf; boxRect.sizeDelta = (max - min) / sf;
                if (!ended) return;
                var l = new List<Division>();
                foreach (var d in Game.divisions)
                {
                    if (d.owner != Game.playerTag) continue;
                    Vector3 sp = cam.WorldToScreenPoint(UnitVisuals.WorldPos(d));
                    if (sp.z > 0 && sp.x >= min.x - 30 && sp.x <= max.x + 30 && sp.y >= min.y - 30 && sp.y <= max.y + 30) l.Add(d);
                }
                EndMode();
                if (l.Count > 0) Selection.SelectUnits(l, l[0].prov); else Toast("Kutunun içinde birliğin yok.", 0);
                return;
            }
            Vector3 a, b;
            if (!MapRenderer.Raycast(cam, from, out a) || !MapRenderer.Raycast(cam, to, out b)) return;
            if (!ended) { UnitVisuals.I.Preview(new List<Vector3> { a, b }); return; }
            var g = modeGroup;
            if (g == null || !Game.groups.Contains(g) || (to - from).magnitude < 30f) { UnitVisuals.I.Preview(null); return; }
            int id = MapData.ProvinceAtWorld(b);
            string msg = id > 0 ? Command.SetArrow(g, id) : null;
            UnitVisuals.I.Preview(null);
            if (msg == null) { Toast("Okun ucu komşu düşman ülkesinin toprağında olmalı.", 0); return; }
            EndMode(); Toast(msg, 1); RefreshPanels();
        }

        // ------------------ ordu sekmeleri ------------------
        void ToggleArmies()
        {
            if (armies) { CloseInfo(); return; }
            EndMode(); CloseInfo(); armies = true; infoPanel.SetActive(true); DrawArmies();
        }

        ArmyGroup EnsureGroup()
        {
            var g = Command.GroupOf(Selection.units) ?? Command.Create(Selection.units);
            if (g == null) Toast("En fazla " + Command.MaxGroups + " ordu olabilir.", 2);
            return g;
        }

        void DrawArmies()
        {
            Command.Prune();
            infoTitle.text = "Ordular";
            UIKit.ClearChildren(infoBody);
            int count = Game.groups.Count;
            armyTab = Mathf.Clamp(armyTab, 0, Mathf.Max(0, count - 1));
            for (int i = 0; i < count; i++)
            {
                int k = i;
                var b = UIKit.Btn(infoBody, Game.groups[i].name, i == armyTab ? Theme.BtnAccent : Theme.PanelLight, () => { armyTab = k; DrawArmies(); }, 22);
                UIKit.Place((RectTransform)b.transform, 0, 1, 0, 1, i * 148, 0, 142, 66);
            }
            if (count < Command.MaxGroups)
            {
                var b = UIKit.Btn(infoBody, "+ Yeni", Theme.Btn, () =>
                {
                    var loose = Game.divisions.FindAll(d => d.owner == Game.playerTag && (d.type == UnitType.Infantry || d.type == UnitType.Armor) && !Game.groups.Exists(g => g.divs.Contains(d.id)));
                    var sel = Selection.units.Count > 0 ? new List<Division>(Selection.units) : loose;
                    if (sel.Count == 0) { Toast("Boşta birlik yok. Önce birlik seç.", 0); return; }
                    Command.Create(sel); armyTab = Game.groups.Count - 1; DrawArmies();
                }, 22);
                UIKit.Place((RectTransform)b.transform, 0, 1, 0, 1, count * 148, 0, 130, 66);
            }
            if (count == 0) { Line("Henüz ordun yok.", 170, 28, Theme.Text); Line("'+ Yeni' boştaki tüm kara birliklerini tek orduya toplar.", 220, 22, Theme.TextDim); return; }
            var a = Game.groups[armyTab];
            var mem = Command.Members(a);
            float str = 0, org = 0; int inf = 0, arm = 0, dry = 0, fight = 0;
            foreach (var d in mem) { str += d.strength / 100f; org += d.org / d.MaxOrg; if (d.type == UnitType.Infantry) inf++; else if (d.type == UnitType.Armor) arm++; if (!d.supplied) dry++; if (d.fighting) fight++; }
            int n = Mathf.Max(1, mem.Count);
            string order = string.IsNullOrEmpty(a.front) ? "Emir yok" : Game.C(a.front).name + " cephesi  ·  " + (a.attack ? "TAARRUZ" : "SAVUNMA") + (a.target > 0 ? "  →  " + Game.provs[a.target].name : "");
            Line(order, 82, 27, Theme.Accent);
            var gen = Generals.Get(a.general);
            var gb = UIKit.Btn(infoBody, gen != null ? "★ " + gen.name : "Komutan Ata", Theme.Btn, () => { CloseInfo(); UIManager.I.manage.Open(ManageScreen.TabGenerals); }, 20);
            UIKit.Place((RectTransform)gb.transform, 1, 1, 1, 1, 0, 0, 250, 66);
            if (a.target > 0) Line("Plan hazırlığı: %" + Mathf.RoundToInt(a.plan * 25f) + " saldırı bonusu", 458, 20, Theme.Good);
            Line(mem.Count + " tümen  (" + inf + " piyade, " + arm + " zırhlı)   ·   savaşta " + fight + (dry > 0 ? "   ·   ikmalsiz " + dry : ""), 124, 22, dry > 0 ? Theme.Bad : Theme.Text);
            Line("Güç", 170, 18, Theme.TextDim, -220, 380); Meter(200, -220, 380, str / n, Theme.Good);
            Line("Organizasyon", 170, 18, Theme.TextDim, 220, 380); Meter(200, 220, 380, org / n, new Color(0.4f, 0.6f, 0.95f));
            Tile("Cephe Kur", 0, 0, Theme.Btn, () => StartMode(Mode.PickFront, a));
            Tile("Ok Çiz", 1, 0, Theme.Btn, () => StartMode(Mode.DrawArrow, a));
            Tile(a.attack ? "Taarruz ▲" : "Savun ■", 2, 0, a.attack ? Theme.BtnDanger : Theme.BtnAccent, () => { ToggleAttack(a); DrawArmies(); });
            Tile("Birlikleri Seç", 0, 1, Theme.Btn, () => { if (mem.Count == 0) return; CloseInfo(); Selection.SelectUnits(mem, mem[0].prov); MapCamera.I.FocusOn(Game.provs[mem[0].prov].pos); });
            Tile("Emri Kaldır", 1, 1, Theme.Btn, () => { a.front = ""; a.attack = false; a.target = 0; foreach (var d in mem) if (!d.fighting) { d.path.Clear(); d.prog = 0; } DrawArmies(); });
            Tile("Orduyu Dağıt", 2, 1, Theme.BtnDanger, () => { Game.groups.Remove(a); DrawArmies(); });
        }

        void Tile(string text, int col, int row, Color c, Action act)
        {
            var b = UIKit.Btn(infoBody, text, c, () => act(), 25);
            UIKit.Place((RectTransform)b.transform, 0.5f, 1, 0.5f, 1, (col - 1) * 290, -250 - row * 108, 278, 96);
        }

        void ToggleAttack(ArmyGroup g)
        {
            if (g == null || string.IsNullOrEmpty(g.front)) { Toast("Önce cephe kur.", 0); return; }
            if (!g.attack && !Game.Player.atWar.Contains(g.front)) { Toast("Taarruz için savaşta olman gerekiyor.", 2); return; }
            g.attack = !g.attack; if (g.attack) Command.Run(g);
        }

        // ------------------ uyarilar (ust) ------------------
        void RefreshAlerts()
        {
            var me = Game.Player; if (me == null) return;
            var list = new List<KeyValuePair<string, Action>>();
            foreach (var d in Game.divisions)
                if (d.fighting && Game.provs[d.fightTarget].controller == me.tag)
                {
                    int t = d.fightTarget;
                    list.Add(new KeyValuePair<string, Action>("Saldırı: " + Game.provs[t].name, () => { MapCamera.I.FocusOn(Game.provs[t].pos, 30f); OpenBattle(t); }));
                    break;
                }
            if (me.curFocus == null) list.Add(new KeyValuePair<string, Action>("Odak seçilmedi", () => UIManager.I.focus.Show()));
            int idle = me.mil - me.UsedFactories();
            if (idle > 0) list.Add(new KeyValuePair<string, Action>("Boş askeri fabrika: " + idle, () => UIManager.I.production.Show()));
            int ready = 0; foreach (var n in me.pool) ready += n;
            if (ready > 0) list.Add(new KeyValuePair<string, Action>("Hazır birlik: " + ready, () => UIManager.I.production.Show()));
            if (me.civ > 0 && me.build.Count == 0) list.Add(new KeyValuePair<string, Action>("İnşaat boş", () => { Selection.SelectProvince(me.capital); MapCamera.I.FocusOn(Game.provs[me.capital].pos, 30f); }));
            if (list.Count > 4) list.RemoveRange(4, list.Count - 4);
            var sig = new System.Text.StringBuilder(); foreach (var a in list) sig.Append(a.Key).Append(';');
            if (sig.ToString() == alertSig) return;
            alertSig = sig.ToString();
            UIKit.ClearChildren(alertBar);
            for (int i = 0; i < list.Count; i++)
            {
                var act = list[i].Value;
                bool urgent = list[i].Key.StartsWith("Saldırı");
                var b = UIKit.Btn(alertBar, list[i].Key, urgent ? Theme.BtnDanger : Theme.Bg, () => act(), 19);
                UIKit.Place((RectTransform)b.transform, 0, 1, 0, 1, i * 248, 0, 240, 54);
            }
        }

        // ------------------ savaslar (sag alt) ------------------
        void RefreshWars()
        {
            var me = Game.Player; if (me == null) return;
            warBar.gameObject.SetActive(Selection.units.Count == 0 && Selection.province == 0);
            var enemies = new List<string>(me.atWar); enemies.Sort(string.CompareOrdinal);
            if (enemies.Count > 6) enemies.RemoveRange(6, enemies.Count - 6);
            var sig = string.Join(",", enemies.ToArray());
            if (sig == warSig) return;
            warSig = sig;
            UIKit.ClearChildren(warBar);
            for (int i = 0; i < enemies.Count; i++)
            {
                var tag = enemies[i];
                var b = UIKit.Btn(warBar, "", Theme.BtnDanger, () => { warTag = tag; battleProv = 0; infoPanel.SetActive(true); DrawWar(); }, 18);
                UIKit.Place((RectTransform)b.transform, 1, 0, 1, 0, -i * 98, 0, 92, 64);
                var f = UIKit.Flag(b.transform, tag, 72, 48); UIKit.PlaceFlag(f, 0.5f, 0.5f, 0.5f, 0.5f, 0, 0, 72, 48);
            }
        }

        void Line(string text, float y, int size, Color col, float x = 0, float w = 860, TextAnchor a = TextAnchor.MiddleCenter)
        {
            var t = UIKit.Label(infoBody, text, size, col, a, FontStyle.Bold);
            UIKit.Place(t.rectTransform, 0.5f, 1, 0.5f, 1, x, -y, w, size + 16);
        }

        void Meter(float y, float x, float w, float v, Color col)
        {
            Image fill; var b = UIKit.Bar(infoBody, new Color(0, 0, 0, 0.5f), col, out fill);
            UIKit.Place(b.rectTransform, 0.5f, 1, 0.5f, 1, x, -y, w, 18); UIKit.SetBar(fill, Mathf.Clamp01(v));
        }

        static float OccupiedShare(Country owner, Country by)
        {
            float total = 0f, lost = 0f;
            for (int i = 1; i < Game.provs.Length; i++)
            {
                var p = Game.provs[i];
                if (p.IsSea || p.owner != owner.tag) continue;
                float v = Mathf.Max(1f, p.vp); total += v;
                if (p.controller == by.tag || (p.controller != owner.tag && Game.Allied(by.tag, p.controller))) lost += v;
            }
            return total > 0 ? lost / total : 0f;
        }

        void DrawWar()
        {
            var me = Game.Player; var them = Game.C(warTag);
            if (them == null || !them.alive || !me.atWar.Contains(warTag)) { CloseInfo(); return; }
            infoTitle.text = me.name + "  –  " + them.name;
            UIKit.ClearChildren(infoBody);
            var sides = new[] { me, them };
            for (int i = 0; i < 2; i++)
            {
                var c = sides[i]; var other = sides[1 - i];
                float x = i == 0 ? -220 : 220;
                var f = UIKit.Flag(infoBody, c.tag, 150, 100); UIKit.PlaceFlag(f, 0.5f, 1, 0.5f, 1, x, -6, 150, 100);
                Line("Kayıp: " + U.Num(c.losses * 1000f), 122, 24, Theme.Text, x, 400);
                Line("Tümen: " + Game.DivisionCount(c.tag), 162, 24, Theme.Text, x, 400);
                Line("Savaş desteği: " + U.Pct(c.warSupport), 202, 24, Theme.Text, x, 400);
                float occ = OccupiedShare(other, c);
                Line("İşgal ettiği: " + U.Pct(occ), 250, 24, Theme.Accent, x, 400);
                Meter(296, x, 380, occ, i == 0 ? Theme.Good : Theme.Bad);
            }
            var peace = UIKit.Btn(infoBody, "BARIŞ MÜZAKERESİ", Theme.BtnAccent, () => { var t = warTag; CloseInfo(); UIManager.I.peace.ShowFor(t); }, 28);
            UIKit.Place((RectTransform)peace.transform, 0.5f, 0, 0.5f, 0, 0, 6, 460, 84);
        }

        // ------------------ muharebe ------------------
        readonly List<Division> bAtt = new List<Division>(), bDef = new List<Division>();

        public void OpenBattle(int prov) { battleProv = prov; warTag = null; infoPanel.SetActive(true); DrawBattle(); }

        void DrawBattle()
        {
            float chance;
            UIKit.ClearChildren(infoBody);
            if (!Sim.Battle(battleProv, bAtt, bDef, out chance))
            {
                infoTitle.text = "Muharebe sona erdi";
                Line(Game.provs[battleProv].name + " için çatışma bitti.", 180, 26, Theme.Text);
                return;
            }
            var p = Game.provs[battleProv];
            infoTitle.text = p.name + " Muharebesi";
            int width = Sim.Width(battleProv, bAtt);
            bool weAttack = bAtt.Exists(d => d.owner == Game.playerTag);
            var lists = new[] { bAtt, bDef };
            for (int i = 0; i < 2; i++)
            {
                var l = lists[i]; float x = i == 0 ? -270 : 270;
                Line(i == 0 ? "SALDIRAN" : "SAVUNAN", 0, 21, Theme.TextDim, x, 300);
                var f = UIKit.Flag(infoBody, l[0].owner, 132, 88); UIKit.PlaceFlag(f, 0.5f, 1, 0.5f, 1, x, -40, 132, 88);
                float str = 0, org = 0; var n = new int[4];
                foreach (var d in l) { str += d.strength / 100f; org += d.org / d.MaxOrg; n[(int)d.type]++; }
                var kinds = new System.Text.StringBuilder();
                for (int k = 0; k < 4; k++) if (n[k] > 0) kinds.Append(kinds.Length > 0 ? ", " : "").Append(n[k]).Append(' ').Append(U.UnitName((UnitType)k));
                Line(kinds.ToString(), 136, 21, Theme.Text, x, 330);
                int reserve = Mathf.Max(0, l.Count - width);
                Line("Cephede " + (l.Count - reserve) + (reserve > 0 ? "  ·  yedekte " + reserve : ""), 282, 19, Theme.TextDim, x, 330);
                Line("Güç", 176, 18, Theme.TextDim, x, 300); Meter(206, x, 300, str / l.Count, Theme.Good);
                Line("Moral", 230, 18, Theme.TextDim, x, 300); Meter(260, x, 300, org / l.Count, new Color(0.4f, 0.6f, 0.95f));
            }
            var col = (chance >= 0.5f) == weAttack ? Theme.Good : Theme.Bad;
            Line("%" + Mathf.RoundToInt(chance * 100f), 60, 54, col, 0, 200);
            Line("saldıran üstünlüğü", 124, 17, Theme.TextDim, 0, 200);
            Meter(154, 0, 180, chance, col);
            var fx = new List<string>();
            fx.Add(U.TerrainName(p.terrain) + " (saldırı x" + Sim.AttackTerrain(p.terrain).ToString("0.00") + ", savunma x" + Sim.DefenceTerrain(p.terrain).ToString("0.00") + ")");
            fx.Add("cephe genişliği " + width);
            var mods = new List<string>();
            var owners = new List<string>(); foreach (var d in bAtt) if (!owners.Contains(d.owner)) owners.Add(d.owner);
            var downers = new List<string>(); foreach (var d in bDef) if (!downers.Contains(d.owner)) downers.Add(d.owner);
            float airA, airD, sup; Warfare.AirModifiers(owners, downers, battleProv, out airA, out airD, out sup);
            if (airA > 1.01f) mods.Add("saldıran hava desteği +%" + Mathf.RoundToInt((airA - 1f) * 100f));
            if (airD > 1.01f) mods.Add("savunan hava desteği +%" + Mathf.RoundToInt((airD - 1f) * 100f));
            if (p.fort > 0) mods.Add("kale seviye " + p.fort);
            if (bAtt.Exists(d => !d.seaMove && Rivers.Crosses(Game.provs[d.prov], p))) mods.Add("nehir geçişi: saldırı -%25");
            int wx = Sim.Weather(p); if (wx == 1) mods.Add("kış: saldırı -%20"); else if (wx == 2) mods.Add("çamur: saldırı -%15");
            if (bAtt.Exists(d => !d.supplied)) mods.Add("saldıran ikmalsiz");
            if (bDef.Exists(d => !d.supplied)) mods.Add("savunan ikmalsiz");
            Line(string.Join("   ·   ", fx.ToArray()), 324, 20, Theme.Text);
            if (mods.Count > 0) Line(string.Join("   ·   ", mods.ToArray()), 356, 20, Theme.Accent);
            if (weAttack)
            {
                var back = UIKit.Btn(infoBody, "SALDIRIYI DURDUR", Theme.BtnDanger, () =>
                {
                    foreach (var d in Game.divisions)
                        if (d.owner == Game.playerTag && d.fighting && d.fightTarget == battleProv) { d.fighting = false; d.path.Clear(); d.prog = 0; }
                    foreach (var g in Game.groups) { g.attack = false; g.target = 0; }
                    Game.RaiseDivisions(); CloseInfo();
                }, 26);
                UIKit.Place((RectTransform)back.transform, 0.5f, 0, 0.5f, 0, 0, 6, 420, 80);
            }
        }

        // ------------------ birlik paneli dugmeleri ------------------
        void BuildUnitButtons(Transform p)
        {
            bStop = Cmd(p, "Dur", 0, 2, () => { foreach (var d in Selection.units) { d.path.Clear(); d.prog = 0; } var g = Command.GroupOf(Selection.units); if (g != null) { g.front = ""; g.attack = false; g.target = 0; } RefreshPanels(); });
            bHalf = Cmd(p, "Yarısını Seç", 1, 2, () =>
            {
                if (Selection.units.Count < 2) return;
                var half = Selection.units.GetRange(0, (Selection.units.Count + 1) / 2);
                Selection.SelectUnits(new List<Division>(half), Selection.province);
            });
            bGather = Cmd(p, "Birleştir", 2, 2, () =>
            {
                var l = new List<Division>(Selection.units);
                if (l.Count == 0) return;
                string err = Sim.OrderMove(l, l[0].prov);
                Toast(err ?? "Birlikler " + Game.provs[l[0].prov].name + " bölgesinde toplanıyor.", err == null ? 1 : 2);
            });
            bGroup = Cmd(p, "Grup Yap", 0, 1, () =>
            {
                var g = Command.GroupOf(Selection.units);
                if (g != null && Command.Members(g).Count == Selection.units.Count) Game.groups.Remove(g);
                else if (Command.Create(Selection.units) == null) Toast("En fazla " + Command.MaxGroups + " ordu olabilir.", 2);
                RefreshPanels();
            });
            bFront = Cmd(p, "Cephe", 1, 1, () => { var g = EnsureGroup(); if (g != null) StartMode(Mode.PickFront, g); });
            bMode = Cmd(p, "Savun", 2, 1, () => { ToggleAttack(Command.GroupOf(Selection.units)); RefreshPanels(); });
            bArrow = Cmd(p, "Ok Çiz", 0, 0, () => { var g = EnsureGroup(); if (g != null) StartMode(Mode.DrawArrow, g); });
            bArmy = Cmd(p, "Ordular", 1, 0, ToggleArmies);
            bSpecial = Cmd(p, "Tasarla", 2, 0, () =>
            {
                var air = Selection.units.FindAll(d => d.type == UnitType.Air);
                if (air.Count > 0) { int m = (air[0].mission + 1) % 5; foreach (var d in air) d.mission = m; Toast("Hava görevi: " + Warfare.MissionNames[m], 1); RefreshPanels(); }
                else if (Selection.units.Exists(d => d.tmpl != null && d.tmpl.Para)) StartMode(Mode.Paradrop, null);
                else UIManager.I.manage.Open(ManageScreen.TabDesign);
            });
        }

        Button Cmd(Transform p, string text, int col, int row, Action act)
        {
            var b = UIKit.Btn(p, text, Theme.Btn, () => act(), 21);
            UIKit.Place((RectTransform)b.transform, 0, 0, 0, 0, 8 + col * 147, 36 + row * 70, 142, 64);
            return b;
        }

        void RefreshUnitButtons()
        {
            var g = Command.GroupOf(Selection.units);
            UIKit.SetText(bGroup, g != null && Command.Members(g).Count == Selection.units.Count ? "Grubu Dağıt" : "Grup Yap");
            var wing = Selection.units.Find(d => d.type == UnitType.Air);
            UIKit.SetText(bSpecial, wing != null ? "Görev: " + Warfare.MissionNames[wing.mission] : Selection.units.Exists(d => d.tmpl != null && d.tmpl.Para) ? "Paraşütle İndir" : "Tümen Tasarla");
            UIKit.SetText(bMode, g != null && g.attack ? "Taarruz ▲" : "Savun ■");
        }
    }
}
