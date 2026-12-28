using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace IronDawn
{
    // ===================== ODAK AGACI =====================
    public class FocusScreen : ScreenBase
    {
        RectTransform content; ScrollRect sr; Text hdr;
        Focus selected; RectTransform detail; Text dTitle, dDesc, dFx, dReq; Button dStart;
        const float CellW = 210f, CellH = 178f, NodeW = 184f, NodeH = 118f;
        Dictionary<string, Image> nodeImgs = new Dictionary<string, Image>();
        string builtFor;

        public FocusScreen(Transform parent)
        {
            GameObject go; var body = UIManager.Modal(parent, "Odak Ağacı", 0, 0, () => Hide(), out go, true); root = go;
            hdr = root.transform.Find("Safe/Frame/Title").GetComponent<Text>();
            var bg = UIKit.Panel(body, new Color(0.06f, 0.075f, 0.09f, 1f), true, "Area"); UIKit.Stretch(bg.rectTransform);
            content = UIKit.Scroll(bg.transform, true, true, out sr);
            var srt = (RectTransform)sr.transform; UIKit.Stretch(srt);
            // detay paneli
            var d = UIKit.Panel(body, new Color(0.12f, 0.15f, 0.18f, 0.98f), true, "Detail"); detail = d.rectTransform;
            UIKit.Place(detail, 1, 0, 1, 0, -10, 10, 620, 520);
            var top = UIKit.Panel(d.transform, Theme.Accent, false, "Top"); UIKit.Place(top.rectTransform, 0, 1, 0, 1, 0, 0, 0, 5); top.rectTransform.anchorMax = new Vector2(1, 1); top.rectTransform.sizeDelta = new Vector2(0, 5);
            dTitle = UIKit.Label(d.transform, "", 34, Theme.Accent, TextAnchor.UpperLeft, FontStyle.Bold); UIKit.Place(dTitle.rectTransform, 0, 1, 0, 1, 18, -16, 580, 46);
            dDesc = UIKit.Label(d.transform, "", 24, Theme.Text, TextAnchor.UpperLeft); UIKit.Place(dDesc.rectTransform, 0, 1, 0, 1, 18, -66, 584, 130);
            dFx = UIKit.Label(d.transform, "", 23, Theme.Good, TextAnchor.UpperLeft); UIKit.Place(dFx.rectTransform, 0, 1, 0, 1, 18, -200, 584, 200);
            dReq = UIKit.Label(d.transform, "", 22, Theme.Bad, TextAnchor.LowerLeft); UIKit.Place(dReq.rectTransform, 0, 0, 0, 0, 18, 90, 584, 70);
            dStart = UIKit.Btn(d.transform, "Odağı Başlat", Theme.BtnAccent, StartSelected, 32); UIKit.Place((RectTransform)dStart.transform, 0.5f, 0, 0.5f, 0, 0, 16, 560, 64);
            detail.gameObject.SetActive(false);
        }

        public override void Show() { base.Show(); Build(); }
        public override void Refresh() { }

        void Build()
        {
            var me = Game.Player; if (me == null) return;
            var tree = FocusTrees.Tree(me.focusTree);
            hdr.text = tree.title + "  ·  " + me.name;
            UIKit.ClearChildren(content); nodeImgs.Clear();
            float minX = 999, maxX = -999, maxY = 0;
            foreach (var f in tree.list) { minX = Mathf.Min(minX, f.x); maxX = Mathf.Max(maxX, f.x); maxY = Mathf.Max(maxY, f.y); }
            float W = (maxX - minX + 1f) * CellW + 220f, H = (maxY + 1f) * CellH + 200f;
            content.sizeDelta = new Vector2(W, H);
            Func<Focus, Vector2> pos = f => new Vector2(110f + (f.x - minX) * CellW + CellW * 0.5f, -(60f + f.y * CellH + NodeH * 0.5f));
            // baglantilar
            foreach (var f in tree.list)
            {
                var all = new List<string>(f.allOf); all.AddRange(f.anyOf);
                foreach (var pid in all)
                {
                    var par = tree.map[pid];
                    bool done = me.doneFocus.Contains(pid);
                    Connect(pos(par), pos(f), done ? Theme.Accent : new Color(0.4f, 0.42f, 0.45f, 1f), Array.IndexOf(f.anyOf, pid) >= 0 && f.anyOf.Length > 1);
                }
            }
            foreach (var f in tree.list) Node(f, pos(f), me);
            sr.normalizedPosition = new Vector2(0.5f, 1f);
            if (selected != null && tree.map.ContainsKey(selected.id)) Select(selected); else { selected = null; detail.gameObject.SetActive(false); }
        }

        void Connect(Vector2 a, Vector2 b, Color c, bool dashed)
        {
            float y0 = a.y - NodeH * 0.5f, y1 = b.y + NodeH * 0.5f, ym = (y0 + y1) * 0.5f;
            if (Mathf.Abs(a.x - b.x) < 1f) { Seg(a.x, y0, a.x, y1, c); return; }
            Seg(a.x, y0, a.x, ym, c); Seg(a.x, ym, b.x, ym, c); Seg(b.x, ym, b.x, y1, c);
        }

        void Seg(float x0, float y0, float x1, float y1, Color c)
        {
            var img = UIKit.Panel(content, c, false, "Line"); img.raycastTarget = false;
            var rt = img.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f);
            rt.sizeDelta = new Vector2(Mathf.Abs(x1 - x0) + 5f, Mathf.Abs(y1 - y0) + 5f);
        }

        Color CatColor(FocusCat c)
        {
            switch (c) { case FocusCat.Industry: return new Color(0.6f, 0.6f, 0.65f); case FocusCat.Army: return new Color(0.45f, 0.7f, 0.4f); case FocusCat.Politics: return new Color(0.45f, 0.6f, 0.9f); default: return new Color(0.9f, 0.7f, 0.3f); }
        }

        void Node(Focus f, Vector2 p, Country me)
        {
            string why = FocusTrees.WhyLocked(me, f);
            bool done = me.doneFocus.Contains(f.id), cur = me.curFocus == f.id, blocked = FocusTrees.IsBlockedByMutex(me, f);
            Color bg = done ? new Color(0.62f, 0.48f, 0.16f) : (cur ? new Color(0.22f, 0.38f, 0.6f) : (blocked ? new Color(0.3f, 0.12f, 0.12f) : (why == null ? new Color(0.22f, 0.27f, 0.32f) : new Color(0.13f, 0.15f, 0.17f))));
            var b = UIKit.Btn(content, "", bg, () => Select(f), 20, "Node_" + f.id);
            var rt = (RectTransform)b.transform; rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = p; rt.sizeDelta = new Vector2(NodeW, NodeH);
            var strip = UIKit.Panel(b.transform, CatColor(f.cat), false, "Strip"); UIKit.Place(strip.rectTransform, 0, 1, 0, 1, 0, 0, 0, 10); strip.rectTransform.anchorMax = new Vector2(1, 1); strip.rectTransform.sizeDelta = new Vector2(0, 10); strip.raycastTarget = false;
            var t = UIKit.Label(b.transform, f.name, 21, why == null || done || cur ? Theme.Text : Theme.TextDim, TextAnchor.MiddleCenter, FontStyle.Bold); UIKit.Stretch(t.rectTransform, 8, 26, 8, 16);
            string sub = done ? "TAMAMLANDI" : (cur ? "YÜRÜTÜLÜYOR" : (blocked ? "DIŞLANDI" : f.days + " gün"));
            var s = UIKit.Label(b.transform, sub, 17, done ? Theme.Text : (blocked ? Theme.Bad : Theme.TextDim), TextAnchor.LowerCenter); UIKit.Stretch(s.rectTransform, 4, 4, 4, 0);
            if (cur) { Image fill; var bar = UIKit.Bar(b.transform, new Color(0, 0, 0, 0.6f), Theme.Accent, out fill); UIKit.Place(bar.rectTransform, 0.5f, 0, 0.5f, 0, 0, 4, NodeW - 20, 10); UIKit.SetBar(fill, me.focusProg / f.days); bar.raycastTarget = false; fill.raycastTarget = false; }
            nodeImgs[f.id] = b.GetComponent<Image>();
        }

        void Select(Focus f)
        {
            selected = f; var me = Game.Player;
            detail.gameObject.SetActive(true);
            dTitle.text = f.name; dDesc.text = f.desc + "\nSüre: " + f.days + " gün";
            var sb = new System.Text.StringBuilder("Etkiler:\n");
            foreach (var e in f.effects) if (e.text != null) sb.Append("  • ").Append(e.text).Append('\n');
            dFx.text = sb.ToString();
            string why = FocusTrees.WhyLocked(me, f);
            dReq.text = why ?? "";
            dStart.gameObject.SetActive(why == null);
            if (me.curFocus != null && why == null) UIKit.SetText(dStart, "Odağı Değiştir (ilerleme sıfırlanır)"); else UIKit.SetText(dStart, "Odağı Başlat");
        }

        void StartSelected()
        {
            var me = Game.Player; if (selected == null) return;
            string err = Sim.StartFocus(me, selected);
            if (err != null) HUD.I.Toast(err, 2); else HUD.I.Toast("Odak başlatıldı: " + selected.name, 1);
            Build(); HUD.I.RefreshTop();
        }
    }

    // ===================== URETIM =====================
    public class ProductionScreen : ScreenBase
    {
        RectTransform list; Text footer; RectTransform buildList;
        public ProductionScreen(Transform parent)
        {
            GameObject go; var body = UIManager.Modal(parent, "Üretim ve İnşaat", 0, 0, () => Hide(), out go, true); root = go;
            ScrollRect sr; list = UIKit.Scroll(body, true, false, out sr);
            var srt = (RectTransform)sr.transform; srt.anchorMin = new Vector2(0, 0); srt.anchorMax = new Vector2(0.62f, 1); srt.offsetMin = new Vector2(0, 150); srt.offsetMax = Vector2.zero;
            ScrollRect sr2; buildList = UIKit.Scroll(body, true, false, out sr2);
            var srt2 = (RectTransform)sr2.transform; srt2.anchorMin = new Vector2(0.64f, 0); srt2.anchorMax = Vector2.one; srt2.offsetMin = new Vector2(0, 150); srt2.offsetMax = Vector2.zero;
            string[] names = { "+ Piyade", "+ Zırhlı", "+ Hava", "+ Donanma" };
            for (int i = 0; i < 4; i++)
            {
                int t = i;
                var b = UIKit.Btn(body, names[i], Theme.BtnAccent, () => { Sim.AddLine(Game.Player, (UnitType)t); Refresh(); }, 28);
                UIKit.Place((RectTransform)b.transform, 0, 0, 0, 0, i * 232, 56, 222, 88);
            }
            var dep = UIKit.Btn(body, "Hazırları Konuşlandır", Theme.Btn, DeployAll, 26); UIKit.Place((RectTransform)dep.transform, 1, 0, 1, 0, 0, 56, 460, 88);
            footer = UIKit.Label(body, "", 26, Theme.Text, TextAnchor.MiddleLeft); UIKit.Place(footer.rectTransform, 0, 0, 0, 0, 0, 0, 1700, 46); footer.fontSize = 22;
        }

        void DeployAll()
        {
            var me = Game.Player; string err = null; int n = 0;
            for (int t = 0; t < 4; t++)
            {
                int where = me.capital;
                if (t == (int)UnitType.Navy && Sim.SeaNext(where) == 0)
                    foreach (var p in Game.OwnedBy(me.tag)) if (p.controller == me.tag && Sim.SeaNext(p.id) != 0) { where = p.id; break; }
                int guard = 0; while (me.pool[t] > 0 && guard++ < 50) { if (Sim.Deploy(me, (UnitType)t, where, out err)) n++; else break; }
            }
            HUD.I.Toast(n > 0 ? n + " birlik konuşlandırıldı." : (err ?? "Konuşlandırılacak birlik yok."), n > 0 ? 1 : 2);
            Refresh();
        }

        public override void Refresh()
        {
            var me = Game.Player; if (me == null) return;
            UIKit.ClearChildren(list); UIKit.ClearChildren(buildList);
            float eff = (1f + me.Mod("mil_output")) * (0.85f + 0.3f * me.stability);
            for (int i = 0; i < me.lines.Count; i++)
            {
                var l = me.lines[i]; var line = l;
                var row = UIKit.Panel(list, Theme.PanelLight, true, "Line"); UIKit.Item(row.rectTransform, 128);
                var n = UIKit.Label(row.transform, U.UnitName(l.type), 32, Theme.Text, TextAnchor.UpperLeft, FontStyle.Bold); UIKit.Place(n.rectTransform, 0, 1, 0, 1, 16, -10, 420, 40);
                float rate = l.factories * eff; string eta = rate > 0 ? Mathf.CeilToInt((ProductionLine.Cost(l.type) - l.progress) / rate) + " gün" : "-";
                var s = UIKit.Label(row.transform, "Fabrika: " + l.factories + "   |   Sonraki birim: " + eta, 24, Theme.TextDim, TextAnchor.UpperLeft); UIKit.Place(s.rectTransform, 0, 1, 0, 1, 16, -54, 600, 34);
                Image f; var bar = UIKit.Bar(row.transform, new Color(0, 0, 0, 0.5f), Theme.Accent, out f); UIKit.Place(bar.rectTransform, 0, 0, 0, 0, 16, 14, 700, 18); UIKit.SetBar(f, l.progress / ProductionLine.Cost(l.type));
                var bm = UIKit.Btn(row.transform, "-", Theme.Btn, () => { Sim.SetFactories(me, line, -1); Refresh(); }, 40); UIKit.Place((RectTransform)bm.transform, 1, 0.5f, 1, 0.5f, -240, 0, 80, 80);
                var bp = UIKit.Btn(row.transform, "+", Theme.Btn, () => { Sim.SetFactories(me, line, 1); Refresh(); }, 40); UIKit.Place((RectTransform)bp.transform, 1, 0.5f, 1, 0.5f, -150, 0, 80, 80);
                var bx = UIKit.Btn(row.transform, "Sil", Theme.BtnDanger, () => { me.lines.Remove(line); Refresh(); }, 24); UIKit.Place((RectTransform)bx.transform, 1, 0.5f, 1, 0.5f, -14, 0, 120, 80);
            }
            if (me.lines.Count == 0) { var e = UIKit.Label(list, "Üretim hattı yok. Aşağıdan hat ekleyin; askeri fabrikaları hatlara dağıtın.", 26, Theme.TextDim); UIKit.Item(e.rectTransform, 80); }
            var hd = UIKit.Label(buildList, "İNŞAAT KUYRUĞU  (" + me.build.Count + ")", 26, Theme.Accent, TextAnchor.MiddleLeft, FontStyle.Bold); UIKit.Item(hd.rectTransform, 44);
            foreach (var b in me.build)
            {
                var row = UIKit.Panel(buildList, Theme.PanelLight, true, "B"); UIKit.Item(row.rectTransform, 70);
                var t = UIKit.Label(row.transform, Game.provs[b.prov].name + " · " + (b.military ? "Askeri" : "Sivil") + " fabrika", 22, Theme.Text, TextAnchor.UpperLeft); UIKit.Place(t.rectTransform, 0, 1, 0, 1, 12, -6, 420, 30);
                Image f; var bar = UIKit.Bar(row.transform, new Color(0, 0, 0, 0.5f), Theme.Good, out f); UIKit.Place(bar.rectTransform, 0, 0, 0, 0, 12, 10, 400, 14); UIKit.SetBar(f, b.progress / Construction.Cost);
            }
            footer.text = "Boş askeri fabrika: " + (me.mil - me.UsedFactories()) + "   ·   Hazır: Piyade " + me.pool[0] + ", Zırhlı " + me.pool[1] + ", Hava " + me.pool[2] + ", Filo " + me.pool[3] + "   ·   İnsan gücü: " + U.Num(me.manpower * 1000f) + "   ·   Üretim verimi x" + eff.ToString("0.00");
        }
        public override void Show() { base.Show(); GameManager.I.SetModal(false); }
    }

    // ===================== DIPLOMASI =====================
    public class DiplomacyScreen : ScreenBase
    {
        RectTransform list; string chosen; RectTransform right; Text info, msg;
        Button bWar, bAlly, bGuar, bPeace, bLeave; Button[] bExtra = new Button[5];
        public DiplomacyScreen(Transform parent)
        {
            GameObject go; var body = UIManager.Modal(parent, "Diplomasi", 0, 0, () => Hide(), out go, true); root = go;
            ScrollRect sr; list = UIKit.Scroll(body, true, false, out sr);
            var srt = (RectTransform)sr.transform; srt.anchorMin = Vector2.zero; srt.anchorMax = new Vector2(0.36f, 1); srt.offsetMin = srt.offsetMax = Vector2.zero;
            var p = UIKit.Panel(body, Theme.PanelLight, true, "Right"); right = p.rectTransform; right.anchorMin = new Vector2(0.38f, 0); right.anchorMax = Vector2.one; right.offsetMin = right.offsetMax = Vector2.zero;
            dipFlag = UIKit.Flag(right, null, 168, 112); UIKit.PlaceFlag(dipFlag, 1, 1, 1, 1, -20, -20, 168, 112);
            info = UIKit.Label(right, "", 26, Theme.Text, TextAnchor.UpperLeft); UIKit.Stretch(info.rectTransform, 24, 440, 200, 20); info.resizeTextForBestFit = true; info.resizeTextMinSize = 15; info.resizeTextMaxSize = 26;
            msg = UIKit.Label(right, "", 23, Theme.Accent, TextAnchor.LowerLeft); UIKit.Place(msg.rectTransform, 0.5f, 0, 0.5f, 0, 0, 398, 700, 40); msg.verticalOverflow = VerticalWrapMode.Overflow;
            bWar = Cell("Savaş İlan Et", Theme.BtnDanger, 0, 0, 2);
            bAlly = Cell("İttifak Teklif Et", Theme.Btn, 1, 1, 2);
            bGuar = Cell("Bağımsızlık Garantisi", Theme.Btn, 2, 0, 1);
            bPeace = Cell("Barış Müzakeresi", Theme.BtnAccent, 3, 1, 1);
            bLeave = Cell("İttifaktan Ayrıl", Theme.Btn, 4, 0, 0);
            string[] ex = { "İlişki Geliştir", "Saldırmazlık Paktı", "Teçhizat Yardımı", "Askerî Geçiş", "Kukla Yap" };
            for (int i = 0; i < ex.Length; i++)
            {
                int k = i;
                var b = UIKit.Btn(right, ex[i], Theme.Btn, () => Act(5 + k), 19);
                var rt = (RectTransform)b.transform; rt.anchorMin = new Vector2(i * 0.2f, 0); rt.anchorMax = new Vector2(i * 0.2f + 0.2f, 0); rt.pivot = new Vector2(0.5f, 0);
                rt.offsetMin = new Vector2(6, 316); rt.offsetMax = new Vector2(-6, 396);
                bExtra[i] = b;
            }
        }

        RawImage dipFlag;
        Button Cell(string label, Color c, int act, int col, int row)
        {
            var b = UIKit.Btn(right, label, c, () => Act(act), 26);
            var rt = (RectTransform)b.transform;
            rt.anchorMin = new Vector2(col * 0.5f, 0); rt.anchorMax = new Vector2(col * 0.5f + 0.5f, 0); rt.pivot = new Vector2(0.5f, 0);
            rt.offsetMin = new Vector2(12, 16 + row * 100); rt.offsetMax = new Vector2(-12, 104 + row * 100);
            return b;
        }

        public void ShowFor(string tag) { chosen = tag; Show(); }
        public override void Show() { base.Show(); if (chosen == null || Game.C(chosen) == null || !Game.C(chosen).alive || chosen == Game.playerTag) { chosen = null; foreach (var c in Game.countries) if (c.alive && c.tag != Game.playerTag && c.major) { chosen = c.tag; break; } } Refresh(); }

        void Act(int a)
        {
            var me = Game.Player; var t = Game.C(chosen); if (t == null || !t.alive) return;
            string m = null; bool ok;
            switch (a)
            {
                case 0: m = Sim.DeclareWar(me, t); if (m == null) m = t.name + " devletine savaş ilan ettiniz!"; break;
                case 1: Sim.ProposeAlliance(me, t, out m); break;
                case 2: me.guarantees.Add(t.tag); m = t.name + " bağımsızlığını garanti ediyorsunuz."; break;
                case 3: if (me.atWar.Contains(t.tag)) { Hide(); UIManager.I.peace.ShowFor(t.tag); return; } break;
                case 4: Sim.LeaveFaction(me); m = "İttifaktan ayrıldınız."; break;
                case 5: m = Diplomacy2.Improve(me, t) ?? "İlişkiler gelişti."; break;
                case 6:
                    if (me.pacts.Contains(t.tag)) { me.pacts.Remove(t.tag); t.pacts.Remove(me.tag); t.AddOpinion(me.tag, -20); m = "Pakt feshedildi."; }
                    else m = Diplomacy2.Pact(me, t) ?? "Saldırmazlık paktı imzalandı."; break;
                case 7: m = Diplomacy2.Aid(me, t) ?? "Teçhizat gönderildi."; if (m == "Teçhizat gönderildi.") t.AddOpinion(me.tag, 12); break;
                case 8: m = Diplomacy2.Access(me, t) ?? "Askerî geçiş hakkı alındı."; break;
                case 9: m = Diplomacy2.Puppet(me, t) ?? t.name + " artık kukla devletiniz."; break;
            }
            msg.text = m ?? ""; Refresh(); HUD.I.RefreshTop();
        }

        public override void Refresh()
        {
            var me = Game.Player; if (me == null) return;
            UIKit.ClearChildren(list);
            var cs = new List<Country>(); foreach (var c in Game.countries) if (c.alive && c.tag != me.tag) cs.Add(c);
            cs.Sort((a, b) => a.major != b.major ? (a.major ? -1 : 1) : string.Compare(a.name, b.name, StringComparison.Ordinal));
            foreach (var c in cs)
            {
                var cc = c;
                var b = UIKit.Btn(list, "", cc.tag == chosen ? Theme.BtnAccent : Theme.Btn, () => { chosen = cc.tag; msg.text = ""; Refresh(); }, 24); UIKit.Item((RectTransform)b.transform, 80);
                var f = UIKit.Flag(b.transform, c.tag, 72, 48); UIKit.PlaceFlag(f, 0, 0.5f, 0, 0.5f, 10, 0, 72, 48);
                var n = UIKit.Label(b.transform, c.name, 27, Theme.Text, TextAnchor.MiddleLeft, FontStyle.Bold); UIKit.Place(n.rectTransform, 0, 0.5f, 0, 0.5f, 88, 10, 360, 36);
                string st = me.atWar.Contains(c.tag) ? "SAVAŞTA" : (Game.Allied(me.tag, c.tag) ? "Müttefik" : (me.guarantees.Contains(c.tag) ? "Garantili" : ""));
                var s = UIKit.Label(b.transform, st, 19, me.atWar.Contains(c.tag) ? Theme.Bad : Theme.Good, TextAnchor.MiddleLeft); UIKit.Place(s.rectTransform, 0, 0.5f, 0, 0.5f, 88, -18, 360, 26);
            }
            var t = Game.C(chosen);
            bool has = t != null && t.alive;
            foreach (var b in new[] { bWar, bAlly, bGuar, bPeace, bLeave }) b.gameObject.SetActive(has || b == bLeave);
            UIKit.SetFlag(dipFlag, has ? t.tag : null);
            if (!has) { info.text = "Bir ülke seçin."; return; }
            bool war = me.atWar.Contains(t.tag), ally = Game.Allied(me.tag, t.tag);
            bWar.interactable = !war && !ally; bAlly.interactable = !war && !ally; bGuar.interactable = !war && !me.guarantees.Contains(t.tag); bPeace.interactable = war;
            bLeave.gameObject.SetActive(me.faction != null);
            for (int i = 0; i < 5; i++) { bExtra[i].gameObject.SetActive(has); bExtra[i].interactable = !war; }
            UIKit.SetText(bExtra[1], me.pacts.Contains(t.tag) ? "Paktı Feshet" : "Saldırmazlık Paktı");
            string fac = t.faction != null ? Game.factions[t.faction].name : "Yok";
            info.text = t.name + "\nLider: " + t.leader + "\nİdeoloji: " + U.IdeoName(t.ideology) + "\nİttifak: " + fac +
                "\nGüç: " + Game.Power(t).ToString("0") + " (sizin: " + Game.Power(me).ToString("0") + ")   ·   Tümen: " + Game.DivisionCount(t.tag) +
                "\nİlişki: " + t.Opinion(me.tag) + (me.pacts.Contains(t.tag) ? "  ·  Saldırmazlık paktı" : "") + (t.overlord != null ? "  ·  Kukla" : "") + "\nFabrika (S/A): " + t.civ + "/" + t.mil + "\nDurum: " + (war ? "SAVAŞTA" : (ally ? "Müttefik" : "Barış"));
        }
    }

    // ===================== BARIS MUZAKERESI =====================
    public class PeaceScreen : ScreenBase
    {
        RectTransform list; Text info, result; string target; PeaceOffer offer = new PeaceOffer();
        Button bPuppet, bRep, bDis;
        public PeaceScreen(Transform parent)
        {
            GameObject go; var body = UIManager.Modal(parent, "Barış Müzakeresi", 0, 0, () => Hide(), out go, true); root = go;
            ScrollRect sr; list = UIKit.Scroll(body, true, false, out sr);
            var srt = (RectTransform)sr.transform; srt.anchorMin = Vector2.zero; srt.anchorMax = new Vector2(0.46f, 1); srt.offsetMin = srt.offsetMax = Vector2.zero;
            var p = UIKit.Panel(body, Theme.PanelLight, true, "Right"); var right = p.rectTransform; right.anchorMin = new Vector2(0.48f, 0); right.anchorMax = Vector2.one; right.offsetMin = right.offsetMax = Vector2.zero;
            info = UIKit.Label(right, "", 25, Theme.Text, TextAnchor.UpperLeft); UIKit.Stretch(info.rectTransform, 24, 330, 24, 16);
            info.resizeTextForBestFit = true; info.resizeTextMinSize = 15; info.resizeTextMaxSize = 25;
            result = UIKit.Label(right, "", 22, Theme.Accent, TextAnchor.MiddleCenter); UIKit.Place(result.rectTransform, 0.5f, 0, 0.5f, 0, 0, 252, 760, 66);
            bPuppet = Toggle(right, -1, () => offer.puppet = !offer.puppet);
            bRep = Toggle(right, 0, () => offer.reparations = !offer.reparations);
            bDis = Toggle(right, 1, () => offer.disarm = !offer.disarm);
            var send = UIKit.Btn(right, "TEKLİFİ GÖNDER", Theme.BtnAccent, Send, 32); UIKit.Place((RectTransform)send.transform, 0.5f, 0, 0.5f, 0, 0, 16, 560, 110);
        }

        Button Toggle(RectTransform right, int col, System.Action act)
        {
            var b = UIKit.Btn(right, "", Theme.Btn, () => { act(); result.text = ""; Refresh(); }, 24);
            UIKit.Place((RectTransform)b.transform, 0.5f, 0, 0.5f, 0, col * 254, 138, 244, 104);
            return b;
        }

        public void ShowFor(string tag) { target = tag; offer = new PeaceOffer(); result.text = ""; Show(); }
        public override void Show() { base.Show(); GameManager.I.SetModal(true); Refresh(); }
        public override void Hide() { base.Hide(); GameManager.I.SetModal(false); }

        void Send()
        {
            var me = Game.Player; var t = Game.C(target); if (t == null || !t.alive) { Hide(); return; }
            string msg;
            if (Peace.Propose(me, t, offer, out msg)) { Hide(); HUD.I.Toast(msg, 1); HUD.I.RefreshTop(); }
            else result.text = msg;
        }

        static void Mark(Button b, string label, bool on)
        {
            UIKit.SetText(b, (on ? "✔ " : "") + label);
            b.GetComponent<Image>().color = on ? Theme.BtnAccent : Theme.Btn;
        }

        public override void Refresh()
        {
            var me = Game.Player; var t = Game.C(target); if (me == null || t == null) return;
            UIKit.ClearChildren(list);
            foreach (var p in Peace.Claimable(me, t))
            {
                var pp = p; bool on = offer.demand.Contains(p.id); bool occ = p.controller != t.tag;
                var b = UIKit.Btn(list, "", on ? Theme.BtnAccent : Theme.Btn, () => { if (!offer.demand.Remove(pp.id)) offer.demand.Add(pp.id); result.text = ""; Refresh(); }, 24);
                UIKit.Item((RectTransform)b.transform, 70);
                var n = UIKit.Label(b.transform, (on ? "✔ " : "") + p.name + (p.vp > 0 ? "  (ZP " + p.vp + ")" : ""), 25, Theme.Text, TextAnchor.MiddleLeft, FontStyle.Bold); UIKit.Stretch(n.rectTransform, 18, 0, 170, 0);
                var s = UIKit.Label(b.transform, occ ? "İşgal altında" : "Sınır bölgesi", 19, occ ? Theme.Good : Theme.TextDim, TextAnchor.MiddleRight); UIKit.Stretch(s.rectTransform, 0, 0, 16, 0);
            }
            float lev = Peace.Leverage(me, t), cost = Peace.Cost(me, t, offer);
            bool ok = Peace.Acceptable(me, t, offer);
            info.text = "Karşı taraf: " + t.name + "\n\nPazarlık gücün: " + lev.ToString("0") + "\nTalep bedeli: " + cost.ToString("0") +
                "\n\nSeçili eyalet: " + offer.demand.Count + (offer.Empty ? "\nTalep yok: beyaz barış (sınırlar savaş öncesine döner)." : "") +
                "\n\nBeklenen yanıt: " + (ok ? "KABUL" : "RET");
            info.color = ok ? Theme.Good : Theme.Text;
            Mark(bPuppet, "Kukla devlet", offer.puppet);
            Mark(bRep, "Tazminat\n(fabrika)", offer.reparations);
            Mark(bDis, "Silahsızlandır", offer.disarm);
        }
    }

    // ===================== KARARLAR =====================
    public class DecisionsScreen : ScreenBase
    {
        RectTransform list;
        public DecisionsScreen(Transform parent)
        {
            GameObject go; var body = UIManager.Modal(parent, "Kararlar", 0, 0, () => Hide(), out go, true); root = go;
            ScrollRect sr; list = UIKit.Scroll(body, true, false, out sr); UIKit.Stretch((RectTransform)sr.transform);
        }
        public override void Refresh()
        {
            var me = Game.Player; if (me == null) return;
            UIKit.ClearChildren(list);
            var h = UIKit.Label(list, "Siyasi güç: " + me.pp.ToString("0.0"), 30, Theme.Accent, TextAnchor.MiddleLeft, FontStyle.Bold); UIKit.Item(h.rectTransform, 50);
            foreach (var d in Decisions.For(me))
            {
                var dd = d;
                var row = UIKit.Panel(list, Theme.PanelLight, true, "D"); UIKit.Item(row.rectTransform, 110);
                var t = UIKit.Label(row.transform, d.name, 32, Theme.Text, TextAnchor.UpperLeft, FontStyle.Bold); UIKit.Place(t.rectTransform, 0, 1, 0, 1, 18, -10, 900, 42);
                var sb = new System.Text.StringBuilder(d.desc + "  —  "); foreach (var e in d.effects) if (e.text != null) sb.Append(e.text).Append("; ");
                var s = UIKit.Label(row.transform, sb.ToString(), 21, Theme.TextDim, TextAnchor.UpperLeft); UIKit.Place(s.rectTransform, 0, 1, 0, 1, 18, -56, 1300, 50);
                int cd; bool onCd = me.cooldowns.TryGetValue(d.id, out cd);
                var b = UIKit.Btn(row.transform, onCd ? "Bekle: " + cd + " gün" : d.cost + " SG  ·  Uygula", onCd ? Theme.Btn : Theme.BtnAccent, () => { string err = Decisions.Do(me, dd); if (err != null) HUD.I.Toast(err, 2); else HUD.I.Toast(dd.name + " uygulandı.", 1); Refresh(); HUD.I.RefreshTop(); }, 26);
                UIKit.Place((RectTransform)b.transform, 1, 0.5f, 1, 0.5f, -16, 0, 340, 80); b.interactable = !onCd;
            }
        }
    }
}
