using System;
using System.Collections.Generic;
using UnityEngine;

namespace IronDawn
{
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Run()
        {
            if (UnityEngine.Object.FindFirstObjectByType<GameManager>() != null) return;
            var go = new GameObject("GameManager");
            go.AddComponent<GameManager>();
            UnityEngine.Object.DontDestroyOnLoad(go);
        }
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager I;
        public int speed = 0;
        bool modal;
        float acc;
        MapRenderer map; MapCamera cam; UnitVisuals units; UIManager ui;
        bool endShown;
        static readonly float[] Interval = { 9999f, 1.1f, 0.5f, 0.2f, 0.07f };

        void Awake() { I = this; }

        void Start()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.orientation = ScreenOrientation.AutoRotation;
            Screen.autorotateToLandscapeLeft = true; Screen.autorotateToLandscapeRight = true;
            Screen.autorotateToPortrait = false; Screen.autorotateToPortraitUpsideDown = false;

            Sfx.Init();
            UIKit.Init();
            DevTools.Init();
            Game.NewGame("GER");
            Game.inGame = false;

            map = new GameObject("Map").AddComponent<MapRenderer>();
            map.Build();
            cam = new GameObject("CamRig").AddComponent<MapCamera>();
            cam.Init(); cam.autoOrbit = true; cam.FocusOn(MapData.PixelToWorld(MapData.W * 0.5f, MapData.H * 0.5f), 70f);
            cam.OnTap = HandleTap;
            units = new GameObject("UnitVisuals").AddComponent<UnitVisuals>();
            units.Init();
            ui = new GameObject("UI").AddComponent<UIManager>();
            ui.Build();

            Selection.Changed += () => map.SetSelected(Selection.province);
            Game.OnPopupEvent += (e, c) => ui.eventPopup.Enqueue(e, c);
            Game.OnCountryDied += OnDied;
            Game.OnBattle += id => { if (Game.inGame && cam.dist < 55f && (Game.provs[id].pos - cam.cam.transform.position).magnitude < cam.dist * 1.4f) Sfx.Play("battle", 0.35f, 1.4f); };
            ui.main.Show();
        }

        void OnDied(Country c)
        {
            if (c.tag == Game.playerTag) { speed = 0; ui.hud.ShowGameOver("YENİLGİ", c.name + " teslim oldu.\nTarih başka bir yöne akıyor..."); }
        }

        // ---------- oyun baslat ----------
        public void StartNewGame(string tag)
        {
            Game.NewGame(tag);
            AfterLoad();
            HUD.I.Toast("Oyun duraklatıldı. Hazır olunca hız tuşuna bas.", 0);
        }

        public void LoadAndStart()
        {
            if (!SaveSystem.Load()) { HUD.I.Toast("Kayıt yüklenemedi.", 2); ui.main.Show(); return; }
            AfterLoad();
        }

        void AfterLoad()
        {
            Selection.Clear();
            units.Clear(); units.ResetMats();
            map.RefreshAll(); map.RebuildCities(); map.SetSelected(0);
            ui.HideAll();
            Game.inGame = true;
            endShown = false; speed = 0; modal = false;
            cam.autoOrbit = false;
            var cap = Game.provs[Game.Player.capital];
            cam.FocusOn(cap.pos, 38f);
            ui.hud.SetVisible(true);
        }

        public void ToMainMenu()
        {
            speed = 0; Game.inGame = false;
            ui.hud.SetVisible(false); ui.HideAll();
            Game.NewGame("GER"); Game.inGame = false;
            Selection.Clear(); units.Clear(); units.ResetMats(); map.RefreshAll(); map.SetSelected(0);
            cam.autoOrbit = true; cam.FocusOn(MapData.PixelToWorld(MapData.W * 0.5f, MapData.H * 0.5f), 70f);
            ui.main.Show();
        }

        public void SetSpeed(int s) { speed = Mathf.Clamp(s, 0, 4); }
        public void SetModal(bool m) { modal = m; }

        // ---------- girdi ----------
        void HandleTap(Vector2 pos)
        {
            if (!Game.inGame || modal) return;
            Vector3 hit;
            if (!MapRenderer.Raycast(cam.cam, pos, out hit)) return;
            int id = MapData.ProvinceAtWorld(hit);
            if (Selection.units.Count > 0)
            {
                if (id == 0 || id == Selection.province) Selection.SelectProvince(id);
                else IssueMove(id);
            }
            else Selection.SelectProvince(id);
        }

        public void IssueMove(int prov)
        {
            string err = Sim.OrderMove(Selection.units, prov);
            if (err != null) HUD.I.Toast(err, 2);
            else { Sfx.Play("move", 0.8f); Selection.Fire(); }
        }

        // ---------- dongu ----------
        void Update()
        {
            if (!Game.inGame || Game.gameOver || modal || speed <= 0) return;
            acc += Time.unscaledDeltaTime;
            float iv = Interval[speed]; int n = 0;
            while (acc >= iv && n < 4) { acc -= iv; Sim.Tick(); n++; }
            if (acc > iv * 4) acc = 0;
            if (!endShown && Game.date >= new DateTime(1946, 1, 1)) { endShown = true; speed = 0; ShowEnd(); }
        }

        void ShowEnd()
        {
            var me = Game.Player; int vp = 0; foreach (var p in Game.provs) if (p != null && p.controller == me.tag) vp += p.vp;
            var ge = new GameEvent { id = "end", title = "1946 - Savaş Sona Erdi", desc = me.name + " olarak 1 Ocak 1946'ya ulaştınız.\nKontrolünüzdeki zafer puanı: " + vp + "\nTümen sayısı: " + Game.DivisionCount(me.tag) + "\n\nİsterseniz oyunu sürdürebilirsiniz." };
            ge.Opt("Devam et");
            Game.RaisePopup(ge, me);
        }
    }
}
