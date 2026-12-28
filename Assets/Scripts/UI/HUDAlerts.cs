using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace IronDawn
{
    // uyari seridi, cephe durum cubugu ve gazete kartlari
    public partial class HUD
    {
        const int AlertCount = 5;
        readonly Button[] alerts = new Button[AlertCount];
        RectTransform front, paper;
        Image frontFill; Text frontText, paperHead, paperDate;
        float nextAlerts, paperUntil, paperShown;
        readonly Queue<string> headlines = new Queue<string>();

        void BuildAlerts()
        {
            string[] icons = { "focus", "pp", "prod", "man", "war" };
            System.Action[] acts =
            {
                () => UIManager.I.focus.Show(),
                () => UIManager.I.manage.Open(ManageScreen.TabResearch),
                () => UIManager.I.production.Show(),
                () => UIManager.I.manage.Open(ManageScreen.TabGov),
                () => UIManager.I.manage.Open(ManageScreen.TabStats),
            };
            for (int i = 0; i < AlertCount; i++)
            {
                var b = UIKit.Btn(safe, "", Theme.Panel, acts[i], 17, "Alert");
                var ic = UIKit.Icon(b.transform, icons[i], Theme.Accent);
                UIKit.Place(ic.rectTransform, 0, 0.5f, 0, 0.5f, 7, 0, 26, 26);
                var t = UIKit.Label(b.transform, "", 17, Theme.Text, TextAnchor.MiddleLeft, FontStyle.Bold); UIKit.Stretch(t.rectTransform, 38, 2, 6, 2); t.name = "Text";
                b.gameObject.SetActive(false);
                alerts[i] = b;
            }

            var bar = UIKit.Panel(safe, Theme.Bg, true, "Front"); front = bar.rectTransform;
            UIKit.Place(front, 0.5f, 1, 0.5f, 1, 0, -156, 430, 40);
            Image fill; var back = UIKit.Bar(front, new Color(0.55f, 0.16f, 0.14f), new Color(0.2f, 0.55f, 0.26f), out fill);
            UIKit.Stretch(back.rectTransform, 6, 6, 6, 6); frontFill = fill; bar.raycastTarget = false; back.raycastTarget = false; fill.raycastTarget = false;
            frontText = UIKit.Label(front, "", 18, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold); UIKit.Stretch(frontText.rectTransform); UIKit.Outlined(frontText);
            front.gameObject.SetActive(false);

            var card = UIKit.Btn(safe, "", new Color(0.88f, 0.84f, 0.72f, 0.99f), () => paperUntil = 0f, 17, "Paper"); paper = (RectTransform)card.transform;
            UIKit.Place(paper, 1, 1, 1, 1, -10, -250, 390, 190);
            var ink = new Color(0.11f, 0.09f, 0.07f);
            var mast = UIKit.Label(paper, "DÜNYA POSTASI", 30, ink, TextAnchor.MiddleCenter, FontStyle.Bold); UIKit.Place(mast.rectTransform, 0.5f, 1, 0.5f, 1, 0, -6, 370, 38);
            var rule = UIKit.Panel(paper, ink, false, "Rule"); UIKit.Place(rule.rectTransform, 0.5f, 1, 0.5f, 1, 0, -46, 360, 3); rule.raycastTarget = false;
            paperDate = UIKit.Label(paper, "", 14, ink, TextAnchor.MiddleCenter); UIKit.Place(paperDate.rectTransform, 0.5f, 1, 0.5f, 1, 0, -52, 370, 20);
            var rule2 = UIKit.Panel(paper, ink, false, "Rule"); UIKit.Place(rule2.rectTransform, 0.5f, 1, 0.5f, 1, 0, -74, 360, 1); rule2.raycastTarget = false;
            paperHead = UIKit.Label(paper, "", 25, ink, TextAnchor.MiddleCenter, FontStyle.Bold); UIKit.Stretch(paperHead.rectTransform, 14, 10, 14, 80);
            paperHead.resizeTextForBestFit = true; paperHead.resizeTextMinSize = 16; paperHead.resizeTextMaxSize = 27;
            paper.gameObject.SetActive(false);

            Game.OnHeadline += s => { if (Game.inGame) { headlines.Enqueue(s); while (headlines.Count > 3) headlines.Dequeue(); } };
        }

        void ResetAlerts() { headlines.Clear(); paperUntil = 0f; nextAlerts = 0f; if (paper != null) paper.gameObject.SetActive(false); }

        void Alert(int i, string text, ref int row)
        {
            bool on = text != null;
            alerts[i].gameObject.SetActive(on);
            if (!on) return;
            UIKit.SetText(alerts[i], text);
            UIKit.Place((RectTransform)alerts[i].transform, 0, 1, 0, 1, 10, -90 - row * 44, 196, 40);
            row++;
        }

        void AlertsTick()
        {
            if (!Game.inGame || paper == null || !hudRoot.activeSelf) return;
            float now = Time.unscaledTime;
            if (paperUntil <= now)
            {
                if (headlines.Count > 0)
                {
                    paperHead.text = headlines.Dequeue(); paperDate.text = U.DateStr(Game.date) + "  •  SON DAKİKA";
                    paperUntil = now + 6f; paperShown = now;
                    paper.gameObject.SetActive(true); paper.SetAsLastSibling();
                    Sfx.Play("notify", 0.6f, 1f);
                }
                else if (paper.gameObject.activeSelf) paper.gameObject.SetActive(false);
            }
            if (paper.gameObject.activeSelf) paper.anchoredPosition = new Vector2(Mathf.Lerp(420f, -10f, Mathf.Clamp01((now - paperShown) / 0.35f)), -250f);
            if (now >= nextAlerts) { nextAlerts = now + 0.8f; RefreshStrip(); }
        }

        void RefreshStrip()
        {
            var c = Game.Player;
            if (c == null) return;
            // paneller aciksa uyarilar altinda kalmasin
            bool clear = !provPanel.gameObject.activeSelf;
            int row = 0;
            Research.Init();
            bool idleLab = c.researching.Count < Research.Slots(c) && Research.All.Exists(t => Research.Why(c, t) == null);
            var tree = FocusTrees.Tree(c.focusTree);
            bool idleFocus = c.curFocus == null && tree != null && tree.list.Exists(f => FocusTrees.WhyLocked(c, f) == null);
            int dry = 0;
            float ours = 0f, theirs = 0f;
            foreach (var d in Game.divisions)
            {
                if (d.owner == c.tag) { if (!d.supplied) dry++; }
                if (d.type == UnitType.Navy) continue;
                float power = (d.Atk + d.Def) * d.strength / 100f;
                if (d.owner == c.tag || Game.Allied(c.tag, d.owner)) ours += power;
                else if (c.atWar.Contains(d.owner)) theirs += power;
            }
            Alert(0, clear && idleFocus ? "Odak seç" : null, ref row);
            Alert(1, clear && idleLab ? "Araştırma boş" : null, ref row);
            Alert(2, clear && c.mil - c.UsedFactories() > 0 ? "Boşta fabrika" : null, ref row);
            Alert(3, clear && c.advisors.Count < 3 && c.pp >= 120f ? "Danışman ata" : null, ref row);
            Alert(4, clear && dry > 0 ? "İkmalsiz: " + dry : null, ref row);
            bool war = c.AtWarAny && ours + theirs > 0f;
            front.gameObject.SetActive(war);
            if (war)
            {
                float share = ours / (ours + theirs);
                UIKit.SetBar(frontFill, share);
                int battles = 0; var seen = new HashSet<int>();
                foreach (var d in Game.divisions) if (d.fighting && (d.owner == c.tag || c.atWar.Contains(d.owner)) && seen.Add(d.fightTarget)) battles++;
                frontText.text = "CEPHE  %" + Mathf.RoundToInt(share * 100f) + " güç  •  " + battles + " çarpışma";
            }
        }
    }
}
