using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace IronDawn
{
    // Yonetim: arastirma, tumen tasarimi, komutanlar, hukumet, kaynaklar, hava, gazete, istatistik, ayarlar, kayit
    public class ManageScreen : ScreenBase
    {
        public const int TabResearch = 0, TabDesign = 1, TabGenerals = 2, TabGov = 3, TabResources = 4, TabAir = 5, TabNews = 6, TabStats = 7, TabSettings = 8, TabSave = 9;
        static readonly string[] Tabs = { "Araştırma", "Tümen Tasarımı", "Komutanlar", "Hükümet", "Kaynaklar", "Hava ve Deniz", "Gazete", "İstatistik", "Ayarlar", "Kayıt" };
        int tab, branch, tmpl;
        RectTransform list, tabs; ScrollRect sr; Text header;

        public ManageScreen(Transform parent)
        {
            GameObject go; var body = UIManager.Modal(parent, "Yönetim", 0, 0, () => Hide(), out go, true); root = go;
            header = root.transform.Find("Safe/Frame/Title").GetComponent<Text>();
            tabs = UIKit.R(body, "Tabs"); tabs.anchorMin = Vector2.zero; tabs.anchorMax = new Vector2(0, 1); tabs.pivot = new Vector2(0, 0.5f); tabs.offsetMin = Vector2.zero; tabs.offsetMax = new Vector2(270, 0);
            var vl = tabs.gameObject.AddComponent<VerticalLayoutGroup>(); vl.spacing = 6; vl.childControlHeight = true; vl.childControlWidth = true; vl.childForceExpandHeight = true; vl.childForceExpandWidth = true;
            list = UIKit.Scroll(body, true, false, out sr);
            var srt = (RectTransform)sr.transform; srt.anchorMin = Vector2.zero; srt.anchorMax = Vector2.one; srt.offsetMin = new Vector2(284, 0); srt.offsetMax = Vector2.zero;
        }

        public void Open(int t) { tab = t; if (!Visible) Show(); else Refresh(); sr.verticalNormalizedPosition = 1f; }
        public override void Show() { base.Show(); if (GameManager.I != null) GameManager.I.SetModal(true); }
        public override void Hide() { base.Hide(); if (GameManager.I != null) GameManager.I.SetModal(false); }

        public override void Refresh()
        {
            var me = Game.Player; if (me == null) return;
            UIKit.ClearChildren(tabs);
            for (int i = 0; i < Tabs.Length; i++)
            {
                if (!Game.inGame && i != TabSettings && i != TabSave) continue;
                int k = i;
                UIKit.Btn(tabs, Tabs[i], i == tab ? Theme.BtnAccent : Theme.Btn, () => Open(k), 24);
            }
            UIKit.ClearChildren(list);
            header.text = Tabs[tab] + (Game.inGame ? "  ·  Siyasi Güç " + Mathf.FloorToInt(me.pp) : "");
            switch (tab)
            {
                case TabResearch: Researches(me); break;
                case TabDesign: Design(me); break;
                case TabGenerals: Commanders(me); break;
                case TabGov: Government(me); break;
                case TabResources: ResourcesTab(me); break;
                case TabAir: AirNavy(me); break;
                case TabNews: foreach (var n in Game.news) Row(n, null, 56); if (Game.news.Count == 0) Row("Henüz haber yok.", null, 56); break;
                case TabStats: Stats(me); break;
                case TabSettings: Settings(); break;
                case TabSave: Saves(); break;
            }
        }

        // ------------------ satir yardimcilari ------------------
        Image Row(string title, string sub, float h = 84, Color? col = null)
        {
            var p = UIKit.Panel(list, col ?? Theme.PanelLight, true, "Row"); UIKit.Item(p.rectTransform, h);
            var t = UIKit.Label(p.transform, title, 25, Theme.Text, sub == null ? TextAnchor.MiddleLeft : TextAnchor.UpperLeft, FontStyle.Bold); UIKit.Stretch(t.rectTransform, 20, 4, 420, 8);
            if (sub != null) { var s = UIKit.Label(p.transform, sub, 20, Theme.TextDim, TextAnchor.LowerLeft); UIKit.Stretch(s.rectTransform, 20, 8, 300, 40); }
            return p;
        }

        Button Side(Image row, int slot, string label, Action act, Color? c = null, float w = 250)
        {
            var b = UIKit.Btn(row.transform, label, c ?? Theme.Btn, () => { act(); if (Visible) Refresh(); if (Game.inGame) HUD.I.RefreshTop(); }, 22);
            UIKit.Place((RectTransform)b.transform, 1, 0.5f, 1, 0.5f, -8 - slot * (w + 8), 0, w, 68);
            return b;
        }

        static void Say(string err, string ok) { HUD.I.Toast(err ?? ok, err == null ? 1 : 2); }

        void Researches(Country me)
        {
            Research.Init();
            var top = Row("Araştırma yuvaları: " + me.researching.Count + " / " + Research.Slots(me), null, 56, Theme.Bg);
            for (int i = 0; i < me.researching.Count; i++)
            {
                var t = Research.Get(me.researching[i]); if (t == null) continue;
                var r = Row(t.name, Research.Branches[t.branch] + "  ·  " + Mathf.FloorToInt(me.researchProg[i]) + " / " + Mathf.CeilToInt(Research.Cost(t)) + " gün");
                Image fill; var bar = UIKit.Bar(r.transform, new Color(0, 0, 0, 0.5f), Theme.Good, out fill);
                UIKit.Place(bar.rectTransform, 1, 0.5f, 1, 0.5f, -280, 0, 260, 18); UIKit.SetBar(fill, me.researchProg[i] / Research.Cost(t));
                var id = t.id; Side(r, 0, "İptal", () => Research.Cancel(me, id), Theme.BtnDanger);
            }
            var br = Row("", null, 80, Theme.Bg);
            var hl = br.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 6; hl.childControlHeight = true; hl.childControlWidth = true; hl.childForceExpandHeight = true; hl.childForceExpandWidth = true;
            foreach (Transform ch in br.transform) UnityEngine.Object.Destroy(ch.gameObject);
            for (int i = 0; i < Research.Branches.Length; i++) { int k = i; UIKit.Btn(br.transform, Research.Branches[i], i == branch ? Theme.BtnAccent : Theme.Btn, () => { branch = k; Refresh(); }, 20); }
            foreach (var t in Research.All)
            {
                if (t.branch != branch) continue;
                var tech = t;
                bool done = me.techs.Contains(t.id), run = me.researching.Contains(t.id);
                string why = Research.Why(me, t);
                var r = Row(t.year + "  ·  " + t.name, t.desc + "  ·  " + Mathf.CeilToInt(Research.Cost(t)) + " gün" + (t.year > Game.date.Year ? " (erken araştırma cezası)" : ""), 84, done ? new Color(0.16f, 0.3f, 0.2f, 1f) : (Color?)null);
                if (done) Side(r, 0, "✔ Tamam", () => { });
                else if (!run && why == null) Side(r, 0, "Araştır", () => Say(Research.Start(me, tech), tech.name + " araştırılıyor."), Theme.BtnAccent);
                else Side(r, 0, run ? "Sürüyor" : "Kilitli", () => Say(why, null)).interactable = false;
            }
        }

        void Design(Country me)
        {
            tmpl = Mathf.Clamp(tmpl, 0, me.templates.Count - 1);
            var pick = Row("", null, 80, Theme.Bg);
            foreach (Transform ch in pick.transform) UnityEngine.Object.Destroy(ch.gameObject);
            var hl = pick.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 6; hl.childControlHeight = true; hl.childControlWidth = true; hl.childForceExpandHeight = true; hl.childForceExpandWidth = true;
            for (int i = 0; i < me.templates.Count; i++) { int k = i; UIKit.Btn(pick.transform, me.templates[i].name, i == tmpl ? Theme.BtnAccent : Theme.Btn, () => { tmpl = k; Refresh(); }, 20); }
            if (me.templates.Count < 7) UIKit.Btn(pick.transform, "+ Yeni", Theme.Btn, () => { me.templates.Add(new Template { name = "Özel Tümen " + (me.templates.Count - 3), bat = new[] { 5, 1, 0, 0, 0, 0, 0 } }); tmpl = me.templates.Count - 1; Refresh(); }, 22);
            var t = me.templates[tmpl];
            Row("Saldırı " + t.Atk.ToString("0.0") + "   Savunma " + t.Def.ToString("0.0") + "   Organizasyon " + t.Org.ToString("0") + "   Hız " + t.Speed.ToString("0"),
                "İnsan gücü " + t.Manpower.ToString("0") + "K  ·  tür: " + U.UnitName(t.Base) + " (depodan " + U.UnitName(t.Base) + " teçhizatı harcar)", 90, Theme.Bg);
            for (int i = 0; i < Battalion.Count; i++)
            {
                int k = i;
                var r = Row(Battalion.Names[i] + "  × " + t.bat[i], Battalion.Info[i], 80);
                Side(r, 1, "+ (10 güç)", () =>
                {
                    if (t.Total >= 10) Say("Bir tümende en fazla 10 tabur olur.", null);
                    else if (me.pp < 10f) Say("Yetersiz siyasi güç.", null);
                    else { me.pp -= 10f; t.bat[k]++; }
                }, null, 170);
                Side(r, 0, "−", () => { if (t.bat[k] > 0 && t.Total > 3) t.bat[k]--; else Say("En az 3 tabur kalmalı.", null); }, null, 120);
            }
            int prov = Selection.province > 0 && Game.provs[Selection.province].controller == me.tag && Game.provs[Selection.province].owner == me.tag ? Selection.province : me.capital;
            var d = Row("Konuşlandır: " + Game.provs[prov].name, "Depo: " + me.pool[(int)t.Base] + " " + U.UnitName(t.Base) + "  ·  insan gücü " + U.Num(me.manpower * 1000f), 90);
            Side(d, 0, "Konuşlandır", () => { string err; Sim.DeployTemplate(me, t, prov, out err); Say(err, t.name + " konuşlandırıldı."); }, Theme.BtnAccent);
        }

        void Commanders(Country me)
        {
            Command.Prune();
            if (Game.groups.Count == 0) Row("Komutan atamak için önce bir ordu kur (Ordular menüsü).", null, 60, Theme.Bg);
            foreach (var g in Generals.For(me.tag))
            {
                var gen = g;
                var assigned = Game.groups.Find(x => x.general == gen.id);
                float xp; Game.generalXp.TryGetValue(gen.id, out xp);
                float k = Generals.Scale(gen);
                string fx = (gen.atk > 0 ? " saldırı +" + Mathf.RoundToInt(gen.atk * k * 100) + "%" : "") + (gen.def > 0 ? " savunma +" + Mathf.RoundToInt(gen.def * k * 100) + "%" : "") +
                    (gen.spd > 0 ? " hız +" + Mathf.RoundToInt(gen.spd * k * 100) + "%" : "") + (gen.log > 0 ? " ikmal menzili artar" : "");
                var r = Row(gen.name + "  ·  Seviye " + Generals.Level(gen), gen.trait + ":" + fx + (assigned != null ? "  ·  " + assigned.name : ""), 90, assigned != null ? new Color(0.22f, 0.24f, 0.18f, 1f) : (Color?)null);
                Side(r, 0, assigned == null ? "Orduya Ata" : "Sonraki Ordu", () =>
                {
                    if (Game.groups.Count == 0) { Say("Önce ordu kur.", null); return; }
                    int i = assigned == null ? 0 : Game.groups.IndexOf(assigned) + 1;
                    if (assigned != null) assigned.general = "";
                    if (i < Game.groups.Count) Game.groups[i].general = gen.id;
                }, Theme.BtnAccent);
            }
        }

        void Government(Country me)
        {
            Row("Askerlik Yasası", "Değiştirmek " + (int)Politics.LawCost + " siyasi güç", 76, Theme.Bg);
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                var r = Row(Politics.Conscription[i], Politics.ConscriptionInfo[i], 76, me.conscription == i ? new Color(0.16f, 0.3f, 0.2f, 1f) : (Color?)null);
                Side(r, 0, me.conscription == i ? "✔ Yürürlükte" : "Yürürlüğe Koy", () => Say(Politics.SetLaw(me, true, k), "Yasa değişti."));
            }
            Row("Ekonomi Yasası", "Savaş ekonomisi için savaş desteği gerekir", 76, Theme.Bg);
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                var r = Row(Politics.Economy[i], Politics.EconomyInfo[i], 76, me.economy == i ? new Color(0.16f, 0.3f, 0.2f, 1f) : (Color?)null);
                Side(r, 0, me.economy == i ? "✔ Yürürlükte" : "Yürürlüğe Koy", () => Say(Politics.SetLaw(me, false, k), "Yasa değişti."));
            }
            Row("Danışmanlar (" + me.advisors.Count + " / " + Politics.MaxAdvisors + ")", "Atama " + (int)Politics.AdvisorCost + " siyasi güç", 76, Theme.Bg);
            foreach (var a in Politics.Advisors)
            {
                var ad = a; bool on = me.advisors.Contains(a.id);
                var r = Row(a.name, a.role, 76, on ? new Color(0.16f, 0.3f, 0.2f, 1f) : (Color?)null);
                Side(r, 0, on ? "Görevden Al" : "Ata", () => { if (on) Politics.Fire(me, ad); else Say(Politics.Hire(me, ad), ad.name + " göreve başladı."); }, on ? Theme.BtnDanger : Theme.BtnAccent);
            }
        }

        void ResourcesTab(Country me)
        {
            Resources3.Balance(me);
            for (int r = 0; r < 3; r++)
            {
                float have = Resources3.Produced(me, r), need = Resources3.Demand(me, r);
                Row(Resources3.Names[r] + ":  üretim " + have.ToString("0") + "   ihtiyaç " + need.ToString("0"), need > have ? (me.import ? "Açık ithalatla kapatılıyor." : "Açık var: fabrikalar yavaşlıyor.") : "Yeterli.", 84, need > have && !me.import ? new Color(0.35f, 0.15f, 0.13f, 1f) : (Color?)null);
            }
            var i = Row("İthalat: " + (me.import ? "Açık" : "Kapalı"), "Ayrılan sivil fabrika: " + me.importCost + "  ·  üretim verimi " + U.Pct(me.resEff) + "  ·  deniz hakimiyeti " + U.Pct(Warfare.SeaControl(me)), 90);
            Side(i, 0, me.import ? "İthalatı Kes" : "İthalatı Aç", () => me.import = !me.import, Theme.BtnAccent);
            Row("Dünya gerginliği: " + Mathf.RoundToInt(Game.tension) + " / 100", "Savaş ilanları, ilhaklar ve teslim olmalar gerginliği artırır.", 84);
        }

        void AirNavy(Country me)
        {
            var wings = Game.divisions.FindAll(d => d.owner == me.tag && d.type == UnitType.Air);
            Row("Hava filoları: " + wings.Count, "Görev menzili yaklaşık iki eyalet. Üssü haritadan seçip başka eyalete taşıyabilirsin.", 80, Theme.Bg);
            var all = Row("Tüm filolara görev ver", null, 90);
            for (int m = 0; m < 5; m++) { int k = m; Side(all, 4 - m, Warfare.MissionNames[m], () => { foreach (var d in wings) d.mission = k; }, null, 200); }
            foreach (var d in wings)
            {
                var w = d;
                var r = Row(d.name + "  ·  " + Game.provs[d.prov].name, "Güç " + d.strength.ToString("0") + "%  ·  " + Warfare.MissionNames[d.mission], 76);
                Side(r, 0, "Görevi Değiştir", () => w.mission = (w.mission + 1) % 5);
            }
            var fleets = Game.divisions.FindAll(d => d.owner == me.tag && d.type == UnitType.Navy);
            Row("Donanma: " + fleets.Count + " filo  ·  hakimiyet " + U.Pct(Warfare.SeaControl(me)), "Düşman filosunun olduğu denizden geçen nakliyeler hasar alır. Zayıf hakimiyet ithalatı ve ikmali kısar.", 90, Theme.Bg);
            foreach (var d in fleets)
            {
                var f = d;
                var r = Row(d.name + "  ·  " + Game.provs[d.prov].name, "Güç " + d.strength.ToString("0") + "%", 76);
                Side(r, 0, "Haritada Göster", () => { Hide(); Selection.SelectUnits(new List<Division> { f }, f.prov); MapCamera.I.FocusOn(Game.provs[f.prov].pos, 40f); });
            }
        }

        void Stats(Country me)
        {
            Row("Tarih: " + U.DateStr(Game.date), null, 56);
            Row("Kazanılan muharebe: " + Game.statBattlesWon + "    Kaybedilen: " + Game.statBattlesLost, null, 56);
            Row("Ele geçirilen eyalet: " + Game.statProvTaken, null, 56);
            Row("Kendi kayıpların: " + U.Num(me.losses * 1000f), null, 56);
            Row("Fabrika: " + me.civ + " sivil, " + me.mil + " askeri    Tümen: " + Game.DivisionCount(me.tag), null, 56);
            Row("Büyük güçler", null, 56, Theme.Bg);
            var l = Game.countries.FindAll(c => c.alive && c.major);
            l.Sort((a, b) => Game.Power(b).CompareTo(Game.Power(a)));
            foreach (var c in l) Row(c.name + "  ·  güç " + Game.Power(c).ToString("0") + "  ·  kayıp " + U.Num(c.losses * 1000f), null, 56);
        }

        void Settings()
        {
            var q = Row("Grafik kalitesi: " + Quality.Name, "Düşük: ağaç ve köy yok. Yüksek: en yoğun detay.", 90);
            Side(q, 0, "Değiştir", () => { Quality.Cycle(); if (MapRenderer.I != null) MapRenderer.I.RebuildDecor(); }, Theme.BtnAccent);
            var s = Row("Ses efektleri: %" + Mathf.RoundToInt(Sfx.SoundVolume * 100), null, 84);
            Side(s, 0, "Değiştir", () => Sfx.CycleSound());
            var m = Row("Müzik: %" + Mathf.RoundToInt(Sfx.MusicVolume * 100), null, 84);
            Side(m, 0, "Değiştir", () => Sfx.CycleMusic());
        }

        void Saves()
        {
            for (int i = 0; i <= SaveSystem.Slots; i++)
            {
                int k = i;
                var r = Row(i == 0 ? "Otomatik Kayıt" : "Kayıt " + i, SaveSystem.Describe(i), 90);
                if (SaveSystem.HasSave(i)) Side(r, 0, "Yükle", () => { Hide(); GameManager.I.LoadAndStart(k); }, Theme.BtnAccent, 190);
                if (Game.inGame && i > 0) Side(r, 1, "Buraya Kaydet", () => { SaveSystem.Save(k); Say(null, "Oyun kaydedildi."); }, null, 210);
            }
        }
    }

    // grafik kalitesi: 0 dusuk, 1 orta, 2 yuksek
    public static class Quality
    {
        static int level = -1;
        public static int Level { get { if (level < 0) level = PlayerPrefs.GetInt("quality", 1); return level; } }
        public static string Name { get { return Level == 0 ? "Düşük" : Level == 1 ? "Orta" : "Yüksek"; } }
        public static void Cycle() { level = (Level + 1) % 3; PlayerPrefs.SetInt("quality", level); PlayerPrefs.Save(); }
    }
}
