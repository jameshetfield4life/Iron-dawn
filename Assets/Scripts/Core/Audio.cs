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

        public static void Init()
        {
            if (I != null) return;
            var go = new GameObject("Audio"); DontDestroyOnLoad(go);
            if (Object.FindFirstObjectByType<AudioListener>() == null) go.AddComponent<AudioListener>();
            I = go.AddComponent<Sfx>();
            I.fx = go.AddComponent<AudioSource>(); I.fx.playOnAwake = false;
            I.music = go.AddComponent<AudioSource>(); I.music.loop = true; I.music.volume = 0.35f;
            I.music.clip = I.Clip("music");
            if (MusicOn) I.music.Play();
        }

        AudioClip Clip(string n)
        {
            AudioClip c;
            if (!clips.TryGetValue(n, out c)) { c = Resources.Load<AudioClip>("Audio/" + n); clips[n] = c; }
            return c;
        }

        // ayni ses minGap saniyeden sik calmaz
        public static void Play(string name, float volume = 1f, float minGap = 0.05f)
        {
            if (I == null || !SoundOn) return;
            float t; if (I.last.TryGetValue(name, out t) && Time.unscaledTime - t < minGap) return;
            I.last[name] = Time.unscaledTime;
            var c = I.Clip(name); if (c != null) I.fx.PlayOneShot(c, volume);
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
