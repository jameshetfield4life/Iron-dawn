using System.Collections.Generic;
using UnityEngine;

namespace IronDawn
{
    public class Sfx : MonoBehaviour
    {
        static Sfx I;
        AudioSource fx, music;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, float> last = new Dictionary<string, float>();

        public static bool SoundOn { get { return PlayerPrefs.GetInt("sfx", 1) == 1; } }
        public static bool MusicOn { get { return PlayerPrefs.GetInt("music", 1) == 1; } }
        public static float SoundVolume { get { return PlayerPrefs.GetInt("sfxvol", 100) / 100f; } }
        public static float MusicVolume { get { return PlayerPrefs.GetInt("musvol", 100) / 100f; } }
        static int NextVol(float v) { int i = Mathf.RoundToInt(v * 100f) - 25; return i <= 0 ? 100 : i; }
        public static void CycleSound() { PlayerPrefs.SetInt("sfxvol", NextVol(SoundVolume)); PlayerPrefs.Save(); Play("click"); }
        public static void CycleMusic() { PlayerPrefs.SetInt("musvol", NextVol(MusicVolume)); PlayerPrefs.Save(); if (I != null) I.music.volume = 0.35f * MusicVolume; }

        // kodla uretilen sesler: top atisi, tufek catirtisi, ucak motoru, uygun adim
        static AudioClip Make(string name)
        {
            const int hz = 22050;
            float len = name == "plane" ? 1.6f : name == "march" ? 1.2f : name == "rifle" ? 0.7f : name == "cannon" ? 1.1f : 0f;
            if (len <= 0f) return null;
            var data = new float[(int)(hz * len)];
            var r = new System.Random(name.Length * 977);
            float low = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)hz, n = (float)r.NextDouble() * 2f - 1f, v;
                if (name == "cannon") { low += (n - low) * 0.06f; v = low * 3.5f * Mathf.Exp(-t * 4f) + Mathf.Sin(t * 380f * Mathf.Exp(-t * 2f)) * Mathf.Exp(-t * 6f) * 0.6f; }
                else if (name == "rifle") { float u = Mathf.Repeat(t * 7.3f, 1f); v = n * Mathf.Exp(-u * 18f) * (1f - t / len) * 0.6f; }
                else if (name == "plane") { low += (n - low) * 0.1f; float env = Mathf.Sin(Mathf.PI * t / len); v = (Mathf.Sin(t * 2f * Mathf.PI * (92f + 8f * t)) * 0.35f + Mathf.Sin(t * 2f * Mathf.PI * 187f) * 0.15f + low * 0.6f) * env; }
                else { float u = Mathf.Repeat(t * 3.4f, 1f); low += (n - low) * 0.25f; v = low * Mathf.Exp(-u * 20f) * 1.6f * (1f - t / len); }
                data[i] = Mathf.Clamp(v, -1f, 1f);
            }
            var c = AudioClip.Create(name, data.Length, 1, hz, false);
            c.SetData(data, 0);
            return c;
        }

        public static void Init()
        {
            if (I != null) return;
            var go = new GameObject("Audio"); DontDestroyOnLoad(go);
            if (Object.FindFirstObjectByType<AudioListener>() == null) go.AddComponent<AudioListener>();
            I = go.AddComponent<Sfx>();
            I.fx = go.AddComponent<AudioSource>(); I.fx.playOnAwake = false;
            I.music = go.AddComponent<AudioSource>(); I.music.loop = true; I.music.volume = 0.35f * MusicVolume;
            I.music.clip = I.Clip("music");
            if (MusicOn) I.music.Play();
        }

        AudioClip Clip(string n)
        {
            AudioClip c;
            if (!clips.TryGetValue(n, out c)) { c = Resources.Load<AudioClip>("Audio/" + n); if (c == null) c = Make(n); clips[n] = c; }
            return c;
        }

        // ayni ses minGap saniyeden sik calmaz
        public static void Play(string name, float volume = 1f, float minGap = 0.05f)
        {
            if (I == null || !SoundOn) return;
            float t; if (I.last.TryGetValue(name, out t) && Time.unscaledTime - t < minGap) return;
            I.last[name] = Time.unscaledTime;
            var c = I.Clip(name); if (c != null) I.fx.PlayOneShot(c, volume * SoundVolume);
        }

        public static void ToggleSound() { PlayerPrefs.SetInt("sfx", SoundOn ? 0 : 1); PlayerPrefs.Save(); }

        public static void ToggleMusic()
        {
            PlayerPrefs.SetInt("music", MusicOn ? 0 : 1); PlayerPrefs.Save();
            if (I == null) return;
            if (MusicOn) I.music.Play(); else I.music.Stop();
        }
    }
}
