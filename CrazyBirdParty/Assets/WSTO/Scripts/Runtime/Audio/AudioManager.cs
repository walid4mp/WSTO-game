using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace WSTO
{
    /// <summary>Plays synthesized sound effects (pooled sources) and crossfaded procedural music.</summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
        readonly Dictionary<MusicTrack, AudioClip> music = new Dictionary<MusicTrack, AudioClip>();
        readonly Dictionary<MusicTrack, Task<float[]>> pendingMusic = new Dictionary<MusicTrack, Task<float[]>>();
        readonly List<AudioSource> pool = new List<AudioSource>();
        AudioSource musicA, musicB;
        MusicTrack current = MusicTrack.None;
        float musicVolume = 0.7f, sfxVolume = 0.9f;
        int next;
        Coroutine fade;
        Transform listener;

        public static void Create()
        {
            if (Instance != null) return;
            var go = new GameObject("[Audio]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<AudioManager>();
            Instance.Init();
        }

        void Init()
        {
            musicA = MakeSource("MusicA", false); musicA.loop = true;
            musicB = MakeSource("MusicB", false); musicB.loop = true;
            for (int i = 0; i < 18; i++) pool.Add(MakeSource("Sfx" + i, true));
            // Synthesize the short effects up front (fast) and start the music loops on worker threads.
            foreach (Sfx s in System.Enum.GetValues(typeof(Sfx))) clips[s] = ToClip(s.ToString(), Synth.Make(s));
            foreach (MusicTrack t in System.Enum.GetValues(typeof(MusicTrack)))
                if (t != MusicTrack.None) { var tt = t; pendingMusic[t] = Task.Run(() => Synth.MakeMusic(tt)); }
        }

        AudioSource MakeSource(string n, bool spatial)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = spatial ? 0.75f : 0f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 4f;
            s.maxDistance = 45f;
            s.dopplerLevel = 0f;
            return s;
        }

        static AudioClip ToClip(string name, float[] data)
        {
            var c = AudioClip.Create(name, Mathf.Max(1, data.Length), 1, Synth.Rate, false);
            c.SetData(data, 0);
            return c;
        }

        public void SetVolumes(float musicVol, float sfxVol)
        {
            musicVolume = musicVol; sfxVolume = sfxVol;
            if (fade == null)
            {
                if (musicA.isPlaying) musicA.volume = musicVolume;
                if (musicB.isPlaying) musicB.volume = musicVolume;
            }
        }

        public static void SetListener(Transform t) { if (Instance) Instance.listener = t; }

        public static void Play(Sfx s, float vol = 1f, float pitch = 1f)
        {
            if (Instance == null) return;
            Instance.PlayInternal(s, vol, pitch, null);
        }

        public static void Play3D(Sfx s, Vector3 pos, float vol = 1f, float pitch = 1f)
        {
            if (Instance == null) return;
            Instance.PlayInternal(s, vol, pitch, pos);
        }

        void PlayInternal(Sfx s, float vol, float pitch, Vector3? pos)
        {
            if (!clips.TryGetValue(s, out var clip)) return;
            if (pos.HasValue && listener != null && (pos.Value - listener.position).sqrMagnitude > 50f * 50f) return;
            var src = pool[next];
            next = (next + 1) % pool.Count;
            src.transform.position = pos ?? (listener != null ? listener.position : Vector3.zero);
            src.spatialBlend = pos.HasValue ? 0.7f : 0f;
            src.pitch = pitch;
            src.volume = Mathf.Clamp01(vol) * sfxVolume;
            src.clip = clip;
            src.Play();
        }

        public static void PlayMusic(MusicTrack t)
        {
            if (Instance == null || Instance.current == t) return;
            Instance.current = t;
            Instance.StartCoroutine(Instance.SwitchMusic(t));
        }

        IEnumerator SwitchMusic(MusicTrack t)
        {
            AudioClip clip = null;
            if (t != MusicTrack.None)
            {
                if (!music.TryGetValue(t, out clip))
                {
                    var task = pendingMusic[t];
                    while (!task.IsCompleted) yield return null;
                    if (task.IsFaulted) { Debug.LogWarning("[WSTO] music synth failed: " + task.Exception); yield break; }
                    clip = ToClip("Music_" + t, task.Result);
                    music[t] = clip;
                }
            }
            if (current != t) yield break; // switched again meanwhile
            if (fade != null) StopCoroutine(fade);
            fade = StartCoroutine(Crossfade(clip));
        }

        IEnumerator Crossfade(AudioClip clip)
        {
            var from = musicA.isPlaying ? musicA : musicB;
            var to = from == musicA ? musicB : musicA;
            if (clip != null) { to.clip = clip; to.volume = 0f; to.Play(); }
            float startFrom = from.volume;
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 0.8f)
            {
                from.volume = Mathf.Lerp(startFrom, 0f, t);
                if (clip != null) to.volume = Mathf.Lerp(0f, musicVolume, t);
                yield return null;
            }
            from.Stop();
            if (clip != null) to.volume = musicVolume;
            fade = null;
        }

        void LateUpdate()
        {
            if (listener != null) transform.position = listener.position;
        }
    }
}
