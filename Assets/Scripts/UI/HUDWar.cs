using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace IronDawn
{
    // ordu gruplari, uyarilar, savas paneli ve muharebe ekrani
    public partial class HUD
    {
        RectTransform groupBar, alertBar, warBar;
        GameObject infoPanel; RectTransform infoBody; Text infoTitle;
        int battleProv; string warTag;
        float nextSlow;
        string groupSig = "", alertSig = "", warSig = "";
        bool pickingFront;
        Button bStop, bHalf, bGather, bGroup, bFront, bMode;

        void BuildWarUI()
        {
            groupBar = UIKit.R(safe, "Groups"); UIKit.Place(groupBar, 0, 1, 0, 1, 10, -228, 200, 300);
            alertBar = UIKit.R(safe, "Alerts"); UIKit.Place(alertBar, 0, 1, 0, 1, 460, -92, 1000, 58);
            warBar = UIKit.R(safe, "Wars"); UIKit.Place(warBar, 1, 0, 1, 0, -10, 130, 600, 66);
            var p = UIKit.Panel(safe, Theme.Panel, true, "InfoPanel");
            infoPanel = p.gameObject; UIKit.Place(p.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, 0, 0, 920, 540);
            var top = UIKit.Panel(p.transform, Theme.Accent, false, "Top"); UIKit.Place(top.rectTransform, 0, 1, 0, 1, 0, 0, 920, 4);
            infoTitle = UIKit.Label(p.transform, "", 29, Theme.Text, TextAnchor.MiddleCenter, FontStyle.Bold); UIKit.Place(infoTitle.rectTransform, 0.5f, 1, 0.5f, 1, 0, -10, 760, 58);
            var close = UIKit.IconBtn(p.transform, "close", null, Theme.BtnDanger, CloseInfo, 28); UIKit.Place((RectTransform)close.transform, 1, 1, 1, 1, -10, -10, 68, 58);
            infoBody = UIKit.R(p.transform, "Body"); UIKit.Place(infoBody, 0.5f, 0, 0.5f, 0, 0, 14, 880, 450);
            infoPanel.SetActive(false);
        }

        void CloseInfo() { battleProv = 0; warTag = null; infoPanel.SetActive(false); }

        void UpdateWarUI()
        {
            if (Time.unscaledTime < nextSlow) return;
            nextSlow = Time.unscaledTime + 0.4f;
            RefreshGroups(); RefreshAlerts(); RefreshWars();
            if (infoPanel.activeSelf) { if (battleProv > 0) DrawBattle(); else if (warTag != null) DrawWar(); }
        }

        public void ResetWarUI() { groupSig = alertSig = warSig = ""; nextSlow = 0; pickingFront = false; if (infoPanel != null) CloseInfo(); }

        // ------------------ ordu gruplari (sol) ------------------
        void RefreshGroups()
        {
            var sig = new System.Text.StringBuilder();
            foreach (var g in Game.groups) sig.Append(g.name).Append(Command.Members(g).Count).Append(g.front).Append(g.attack).Append(Command.GroupOf(Selection.units) == g).Append(';');
            if (sig.ToString() == groupSig) return;
            groupSig = sig.ToString();
            UIKit.ClearChildren(groupBar);
            for (int i = 0; i < Game.groups.Count; i++)
            {
                var g = Game.groups[i];
                var mem = Command.Members(g);
                bool sel = Command.GroupOf(Selection.units) == g;
                string order = string.IsNullOrEmpty(g.front) ? "" : (g.attack ? "  ▲ " : "  ■ ") + g.front;
                var b = UIKit.Btn(groupBar, g.name + " (" + mem.Count + ")" + order, sel ? Theme.BtnAccent : Theme.Bg, () =>
                {
                    var m = Command.Members(g);
                    if (m.Count == 0) return;
                    pickingFront = false;
                    Selection.SelectUnits(m, m[0].prov);
                    MapCamera.I.FocusOn(Game.provs[m[0].prov].pos);
                }, 19);
                UIKit.Place((RectTransform)b.transform, 0, 1, 0, 1, 0, -i * 58, 200, 52);
            }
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
                Line("Güç", 176, 18, Theme.TextDim, x, 300); Meter(206, x, 300, str / l.Count, Theme.Good);
                Line("Moral", 230, 18, Theme.TextDim, x, 300); Meter(260, x, 300, org / l.Count, new Color(0.4f, 0.6f, 0.95f));
            }
            var col = (chance >= 0.5f) == weAttack ? Theme.Good : Theme.Bad;
            Line("%" + Mathf.RoundToInt(chance * 100f), 60, 54, col, 0, 200);
            Line("saldıran üstünlüğü", 124, 17, Theme.TextDim, 0, 200);
            Meter(154, 0, 180, chance, col);
            Line("Arazi: " + U.TerrainName(p.terrain) + "   ·   saldırı x" + Sim.AttackTerrain(p.terrain).ToString("0.00") + "   ·   savunma x" + Sim.DefenceTerrain(p.terrain).ToString("0.00"), 302, 21, Theme.Text);
            if (weAttack)
            {
                var back = UIKit.Btn(infoBody, "SALDIRIYI DURDUR", Theme.BtnDanger, () =>
                {
                    foreach (var d in Game.divisions)
                        if (d.owner == Game.playerTag && d.fighting && d.fightTarget == battleProv) { d.fighting = false; d.path.Clear(); d.prog = 0; }
                    foreach (var g in Game.groups) g.attack = false;
                    Game.RaiseDivisions(); CloseInfo();
                }, 26);
                UIKit.Place((RectTransform)back.transform, 0.5f, 0, 0.5f, 0, 0, 6, 420, 80);
            }
        }

        // ------------------ birlik paneli dugmeleri ------------------
        void BuildUnitButtons(Transform p)
        {
            bStop = Cmd(p, "Dur", 0, 1, () => { foreach (var d in Selection.units) { d.path.Clear(); d.prog = 0; } var g = Command.GroupOf(Selection.units); if (g != null) { g.front = ""; g.attack = false; } RefreshPanels(); });
            bHalf = Cmd(p, "Yarısını Seç", 1, 1, () =>
            {
                if (Selection.units.Count < 2) return;
                var half = Selection.units.GetRange(0, (Selection.units.Count + 1) / 2);
                Selection.SelectUnits(new List<Division>(half), Selection.province);
            });
            bGather = Cmd(p, "Birleştir", 2, 1, () =>
            {
                var l = new List<Division>(Selection.units);
                if (l.Count == 0) return;
                string err = Sim.OrderMove(l, l[0].prov);
                Toast(err ?? "Birlikler " + Game.provs[l[0].prov].name + " bölgesinde toplanıyor.", err == null ? 1 : 2);
            });
            bGroup = Cmd(p, "Grup Yap", 0, 0, () =>
            {
                var g = Command.GroupOf(Selection.units);
                if (g != null && Command.Members(g).Count == Selection.units.Count) Game.groups.Remove(g);
                else if (Command.Create(Selection.units) == null) Toast("En fazla " + Command.MaxGroups + " ordu grubu olabilir.", 2);
                groupSig = ""; RefreshPanels();
            });
            bFront = Cmd(p, "Cephe", 1, 0, () => { pickingFront = !pickingFront; RefreshPanels(); });
            bMode = Cmd(p, "Savun", 2, 0, () =>
            {
                var g = Command.GroupOf(Selection.units);
                if (g == null || string.IsNullOrEmpty(g.front)) { Toast("Önce 'Cephe' ile bir ülke seç.", 0); return; }
                if (!g.attack && !Game.Player.atWar.Contains(g.front)) { Toast("Taarruz için savaşta olman gerekiyor.", 2); return; }
                g.attack = !g.attack; if (g.attack) Command.Run(g);
                groupSig = ""; RefreshPanels();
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
            UIKit.SetText(bFront, pickingFront ? "Vazgeç" : "Cephe");
            UIKit.SetText(bMode, g != null && g.attack ? "Taarruz ▲" : "Savun ■");
        }

        void DrawFrontPicker()
        {
            unitTitle.text = "Cephe: hangi ülke?";
            var list = Command.Neighbors();
            if (list.Count == 0) { var none = UIKit.Panel(unitList, Theme.PanelLight, true, "None"); UIKit.Item(none.rectTransform, 68); var t = UIKit.Label(none.transform, "Kara sınırı olan ülke yok.", 20, Theme.TextDim, TextAnchor.MiddleCenter); UIKit.Stretch(t.rectTransform); }
            foreach (var c in list)
            {
                var tag = c.tag;
                var b = UIKit.Btn(unitList, c.name + (Game.Player.atWar.Contains(tag) ? "  (savaşta)" : ""), Game.Player.atWar.Contains(tag) ? Theme.BtnDanger : Theme.PanelLight, () =>
                {
                    var g = Command.GroupOf(Selection.units) ?? Command.Create(Selection.units);
                    pickingFront = false;
                    if (g == null) Toast("En fazla " + Command.MaxGroups + " ordu grubu olabilir.", 2);
                    else { g.front = tag; g.attack = false; Command.Run(g); Toast(g.name + " " + Game.C(tag).name + " sınırına yayılıyor.", 1); }
                    groupSig = ""; RefreshPanels();
                }, 21);
                UIKit.Item((RectTransform)b.transform, 68);
            }
        }
    }
}
