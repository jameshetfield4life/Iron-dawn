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
            cam.Init(); cam.autoOrbit = true; cam.FocusOn(Game.provs[Game.C("GER").capital].pos, 70f);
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
            if (c.tag == Game.playerTag) { speed = 0; ui.hud.ShowGameOver("YENİLGİ", c.name + " teslim oldu.\nTarih başka bir yöne akıyor...\n\nKazanılan muharebe: " + Game.statBattlesWon + "  ·  kayıp: " + U.Num(c.losses * 1000f)); }
        }

        // ---------- oyun baslat ----------
        public void StartNewGame(string tag, bool historical = true)
        {
            Game.NewGame(tag, historical);
            AfterLoad();
            if (!historical) Alternate.ShowIntro();
            HUD.I.Toast("Oyun duraklatıldı. Hazır olunca hız tuşuna bas.", 0);
        }

        public void LoadAndStart(int slot = 0)
        {
            if (!SaveSystem.Load(slot)) { HUD.I.Toast("Kayıt yüklenemedi.", 2); ui.main.Show(); return; }
            AfterLoad();
        }

        void AfterLoad()
        {
            Selection.Clear();
            units.Clear(); units.ResetMats();
            map.RefreshAll(); map.RebuildCities(); map.SetSelected(0);
            ui.HideAll();
            Game.inGame = true;
            speed = 0; modal = false;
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
            cam.autoOrbit = true; cam.FocusOn(Game.provs[Game.C("GER").capital].pos, 70f);
            ui.main.Show();
        }

        public void SetSpeed(int s) { speed = Mathf.Clamp(s, 0, 4); }
        public void SetModal(bool m) { modal = m; }

        // ---------- girdi ----------
        void HandleTap(Vector2 pos)
        {
            if (!Game.inGame || modal) return;
            if (HUD.I != null && HUD.I.TryTapCounter(pos)) return;
            Vector3 hit;
            if (!MapRenderer.Raycast(cam.cam, pos, out hit)) return;
            int id = MapData.ProvinceAtWorld(hit);
            if (HUD.I != null && HUD.I.PickingFront) { HUD.I.FrontTap(id); return; }
            if (Selection.units.Count > 0)
            {
                if (id == 0 || id == Selection.province) Selection.SelectProvince(id);
                else IssueMove(id);
            }
            else Selection.SelectProvince(id);
        }

        public void IssueMove(int prov)
        {
            // elle verilen emir cephe emrinden ustundur
            var g = Command.GroupOf(Selection.units);
            if (g != null && !string.IsNullOrEmpty(g.front))
            {
                if (Command.Members(g).Count == Selection.units.Count) { g.front = ""; g.attack = false; g.target = 0; }
                else foreach (var d in Selection.units) g.divs.Remove(d.id);
            }
            string err = Sim.OrderMove(Selection.units, prov);
            if (err != null) HUD.I.Toast(err, 2);
            else { Sfx.Play("move", 0.8f); Selection.Fire(); }
        }

        bool autosave;
        void CheckVictory()
        {
            var me = Game.Player;
            if (me == null || !me.alive || me.Has("victory")) return;
            foreach (var c in Game.countries) if (c.alive && c.major && c != me && !Game.Allied(me.tag, c.tag)) return;
            me.flags.Add("victory"); speed = 0;
            ui.hud.ShowGameOver("ZAFER", "Rakip büyük güç kalmadı. " + me.name + " yeni dünya düzenini kuruyor.\n\nKazanılan muharebe: " + Game.statBattlesWon + "  ·  ele geçirilen eyalet: " + Game.statProvTaken + "  ·  kayıp: " + U.Num(me.losses * 1000f));
        }
        // uygulama arka plana atilinca otomatik kayit
        void OnApplicationPause(bool paused) { if (paused && Game.inGame && !Game.gameOver) SaveSystem.Save(); }

        // ---------- dongu ----------
        void Update()
        {
            if (!Game.inGame || Game.gameOver || modal || speed <= 0) return;
            acc += Time.unscaledDeltaTime;
            float iv = Interval[speed]; int n = 0;
            while (acc >= iv && n < 4) { acc -= iv; Sim.Tick(); n++; if (Game.date.Day == 1) autosave = true; }
            if (autosave && !Game.gameOver) { autosave = false; SaveSystem.Save(); }
            if (n > 0) CheckVictory();
            if (acc > iv * 4) acc = 0;
        }
    }
}
