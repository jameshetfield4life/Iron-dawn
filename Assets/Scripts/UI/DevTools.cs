using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace IronDawn
{
    // Gizli gelistirici menusu (ses tusuna 5 kez) ve oyun ici hata bildirme paneli.
    // Bildirimler GitHub "New issue" sayfasi onceden doldurularak gonderilir; APK icinde sifre/anahtar yoktur.
    public class DevTools : MonoBehaviour
    {
        const string IssueUrl = "https://github.com/jameshetfield4life/Iron-dawn/issues/new";
        static DevTools I;
        int taps; float lastTap;
        Canvas canvas;
        GameObject devMenu, panel;
        Button fbButton, devToggle, sendBtn;
        InputField input; Text list;
        readonly List<string> errors = new List<string>();

        static bool Enabled { get { return PlayerPrefs.GetInt("feedback", 0) == 1; } }

        public static void Init()
        {
            if (I != null) return;
            var go = new GameObject("DevTools"); DontDestroyOnLoad(go);
            I = go.AddComponent<DevTools>();
            I.Build();
            Application.logMessageReceived += I.OnLog;
        }

        // ses dugmesine her basista cagrilir; 3 sn arayla 5 basis menuyu acar
        public static bool SoundTap()
        {
            if (I == null) return false;
            if (Time.unscaledTime - I.lastTap > 3f) I.taps = 0;
            I.lastTap = Time.unscaledTime;
            if (++I.taps < 5) return false;
            I.taps = 0; I.RefreshDev(); I.devMenu.SetActive(true);
            return true;
        }

        void OnLog(string msg, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception) return;
            string first = stack ?? ""; int nl = first.IndexOf('\n'); if (nl > 0) first = first.Substring(0, nl);
            string e = msg + " @ " + first;
            if (e.Length > 220) e = e.Substring(0, 220);
            if (errors.Count > 0 && errors[errors.Count - 1] == e) return;
            errors.Add(e); if (errors.Count > 4) errors.RemoveAt(0);
        }

        static List<string> Notes()
        {
            var s = PlayerPrefs.GetString("fbnotes", "");
            return new List<string>(s.Split(new[] { '\u0001' }, StringSplitOptions.RemoveEmptyEntries));
        }
        static void SaveNotes(List<string> n) { PlayerPrefs.SetString("fbnotes", string.Join("\u0001", n.ToArray())); PlayerPrefs.Save(); }

        void Build()
        {
            canvas = UIKit.NewCanvas("DevCanvas", 60); DontDestroyOnLoad(canvas.gameObject);
            var safe = UIKit.R(canvas.transform, "Safe"); UIKit.ApplySafeArea(safe);

            fbButton = UIKit.Btn(safe, "HATA\nBİLDİR", Theme.BtnDanger, TogglePanel, 16);
            UIKit.Place((RectTransform)fbButton.transform, 0, 1, 0, 1, 10, -162, 90, 58);
            fbButton.gameObject.SetActive(Enabled);

            var p = UIKit.Panel(safe, Theme.Bg, true, "Feedback"); panel = p.gameObject;
            UIKit.Place(p.rectTransform, 0, 1, 0, 1, 108, -92, 620, 520);
            var title = UIKit.Label(p.transform, "Hata / öneri yaz", 26, Theme.Accent, TextAnchor.MiddleLeft, FontStyle.Bold); UIKit.Place(title.rectTransform, 0, 1, 0, 1, 16, -8, 480, 48);
            var close = UIKit.IconBtn(p.transform, "close", null, Theme.BtnDanger, TogglePanel, 26); UIKit.Place((RectTransform)close.transform, 1, 1, 1, 1, -8, -8, 64, 52);

            var box = UIKit.Panel(p.transform, new Color(0.92f, 0.9f, 0.84f, 1f), true, "Input");
            UIKit.Place(box.rectTransform, 0, 1, 0, 1, 16, -68, 588, 130);
            var text = UIKit.Label(box.transform, "", 22, Color.black, TextAnchor.UpperLeft); UIKit.Stretch(text.rectTransform, 10, 8, 10, 8);
            text.supportRichText = false;
            var hint = UIKit.Label(box.transform, "Buraya dokun ve yaz...", 22, new Color(0.35f, 0.35f, 0.35f), TextAnchor.UpperLeft); UIKit.Stretch(hint.rectTransform, 10, 8, 10, 8);
            input = box.gameObject.AddComponent<InputField>();
            input.textComponent = text; input.placeholder = hint; input.targetGraphic = box;
            input.lineType = InputField.LineType.MultiLineNewline; input.characterLimit = 600;

            var add = UIKit.Btn(p.transform, "Listeye Ekle", Theme.BtnAccent, AddNote, 22);
            UIKit.Place((RectTransform)add.transform, 0, 1, 0, 1, 16, -208, 588, 58);
            list = UIKit.Label(p.transform, "", 18, Theme.Text, TextAnchor.UpperLeft); UIKit.Place(list.rectTransform, 0, 1, 0, 1, 16, -276, 588, 160);
            sendBtn = UIKit.Btn(p.transform, "GitHub'a Gönder", Theme.BtnAccent, Send, 22);
            UIKit.Place((RectTransform)sendBtn.transform, 0, 0, 0, 0, 16, 14, 390, 62);
            var clear = UIKit.Btn(p.transform, "Listeyi Sil", Theme.Btn, () => { SaveNotes(new List<string>()); RefreshList(); }, 22);
            UIKit.Place((RectTransform)clear.transform, 1, 0, 1, 0, -16, 14, 186, 62);
            panel.SetActive(false);

            var dim = UIKit.Panel(canvas.transform, Theme.Dim, false, "DevMenu"); UIKit.Stretch(dim.rectTransform); devMenu = dim.gameObject;
            var f = UIKit.Panel(dim.transform, Theme.Panel, true, "Frame"); UIKit.Place(f.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, 0, 0, 640, 320);
            var h = UIKit.Label(f.transform, "Geliştirici Menüsü", 34, Theme.Accent, TextAnchor.MiddleCenter, FontStyle.Bold); UIKit.Place(h.rectTransform, 0.5f, 1, 0.5f, 1, 0, -14, 600, 56);
            devToggle = UIKit.Btn(f.transform, "-", Theme.Btn, () => { PlayerPrefs.SetInt("feedback", Enabled ? 0 : 1); PlayerPrefs.Save(); fbButton.gameObject.SetActive(Enabled); if (!Enabled) panel.SetActive(false); RefreshDev(); }, 26);
            UIKit.Place((RectTransform)devToggle.transform, 0.5f, 1, 0.5f, 1, 0, -92, 580, 90);
            var ok = UIKit.Btn(f.transform, "Kapat", Theme.BtnAccent, () => devMenu.SetActive(false), 26);
            UIKit.Place((RectTransform)ok.transform, 0.5f, 0, 0.5f, 0, 0, 18, 580, 80);
            devMenu.SetActive(false);
        }

        void RefreshDev() { UIKit.SetText(devToggle, "Oyun içi hata bildirme: " + (Enabled ? "AÇIK" : "KAPALI")); }

        void TogglePanel()
        {
            bool open = !panel.activeSelf;
            panel.SetActive(open);
            if (open)
            {
                if (Game.inGame && GameManager.I != null) GameManager.I.SetSpeed(0);
                RefreshList();
            }
        }

        void AddNote()
        {
            var t = input.text.Trim(); if (t.Length == 0) return;
            string when = Game.inGame ? "[" + U.DateStr(Game.date) + ", " + Game.playerTag + "] " : "[menü] ";
            var n = Notes(); n.Add(when + t); SaveNotes(n);
            input.text = ""; RefreshList();
        }

        void RefreshList()
        {
            var n = Notes();
            var sb = new System.Text.StringBuilder();
            for (int i = Mathf.Max(0, n.Count - 4); i < n.Count; i++) sb.Append(i + 1).Append(". ").Append(n[i].Length > 90 ? n[i].Substring(0, 90) + "..." : n[i]).Append('\n');
            list.text = n.Count == 0 ? "Henüz not yok. Yazıp listeye ekle, sonra hepsini tek seferde gönder." : sb.ToString();
            UIKit.SetText(sendBtn, "GitHub'a Gönder (" + n.Count + ")");
        }

        void Send()
        {
            AddNote();
            var n = Notes(); if (n.Count == 0) return;
            var sb = new System.Text.StringBuilder();
            foreach (var x in n) sb.Append("- ").Append(x).Append('\n');
            sb.Append("\nSürüm: ").Append(Application.version).Append("\nCihaz: ").Append(SystemInfo.deviceModel)
              .Append(", ").Append(Screen.width).Append('x').Append(Screen.height).Append('\n');
            if (errors.Count > 0) { sb.Append("\nSon hatalar:\n"); foreach (var e in errors) sb.Append(e).Append('\n'); }
            string body = sb.ToString();
            GUIUtility.systemCopyBuffer = body; // sayfa giris isterse yapistirilabilsin
            string cut = body;
            while (Uri.EscapeDataString(cut).Length > 6500) cut = cut.Substring(0, cut.Length * 4 / 5);
            Application.OpenURL(IssueUrl + "?title=" + Uri.EscapeDataString("Oyun içi geri bildirim v" + Application.version) + "&body=" + Uri.EscapeDataString(cut));
        }
    }
}
