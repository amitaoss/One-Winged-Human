using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace OneWingedHuman
{
    /// <summary>
    /// Mengelola BGM & SFX. Dibuat otomatis (DontDestroyOnLoad), jadi tidak perlu ditaruh di scene.
    /// Nama audio diambil dari GameDatabase.audio. Kalau clip belum diisi, tidak ada suara (tidak error).
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        static AudioManager instance;

        public static AudioManager Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("AudioManager");
                    go.AddComponent<AudioManager>();   // Awake mengisi 'instance'
                }
                return instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            AudioManager unused = Instance;
        }

        AudioSource bgmSource;
        AudioSource sfxSource;
        AudioSource timedSource;
        float bgmVolume = 0.8f;
        float sfxVolume = 0.8f;
        float duck = 1f;
        float bgmEntryVolume = 1f;
        float timedEntryVolume = 1f;
        string currentBgm = "";
        Coroutine silenceRoutine;
        Coroutine timedRoutine;
        readonly HashSet<string> warned = new HashSet<string>();

        public float BgmVolume
        {
            get { return bgmVolume; }
            set { bgmVolume = Mathf.Clamp01(value); PlayerPrefs.SetFloat("owh_bgm", bgmVolume); }
        }

        public float SfxVolume
        {
            get { return sfxVolume; }
            set { sfxVolume = Mathf.Clamp01(value); PlayerPrefs.SetFloat("owh_sfx", sfxVolume); }
        }

        void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);

            bgmSource = gameObject.AddComponent<AudioSource>();
            bgmSource.loop = true;
            bgmSource.playOnAwake = false;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.playOnAwake = false;

            timedSource = gameObject.AddComponent<AudioSource>();
            timedSource.loop = true;
            timedSource.playOnAwake = false;

            bgmVolume = PlayerPrefs.GetFloat("owh_bgm", 0.8f);
            sfxVolume = PlayerPrefs.GetFloat("owh_sfx", 0.8f);
        }

        void Update()
        {
            bgmSource.volume = bgmVolume * duck * bgmEntryVolume;
            timedSource.volume = sfxVolume * timedEntryVolume;
        }

        void WarnOnce(string name)
        {
            if (warned.Add(name))
                Debug.Log("[Audio] Clip untuk '" + name + "' belum diisi di GameDatabase (placeholder: tanpa suara).");
        }

        public void PlayBgm(string name)
        {
            if (string.IsNullOrEmpty(name)) return;
            if (UIHelpers.SameName(name, currentBgm) && bgmSource.isPlaying) return;
            currentBgm = name;

            AudioEntry entry = GameDatabase.Instance.FindAudio(name);
            if (entry == null || entry.clip == null)
            {
                WarnOnce(name);
                bgmSource.Stop();
                return;
            }
            bgmEntryVolume = entry.volume;
            bgmSource.clip = entry.clip;
            bgmSource.Play();
        }

        public void StopBgm()
        {
            currentBgm = "";
            bgmSource.Stop();
        }

        public void PlaySfx(string name)
        {
            if (string.IsNullOrEmpty(name)) return;
            AudioEntry entry = GameDatabase.Instance.FindAudio(name);
            if (entry == null || entry.clip == null)
            {
                WarnOnce(name);
                return;
            }
            sfxSource.PlayOneShot(entry.clip, sfxVolume * entry.volume);
        }

        public void PlayClick()
        {
            PlaySfx("sfx_click");
        }

        /// <summary>Putar SFX berulang (loop) selama 'seconds' detik, mis. suara langkah kaki.</summary>
        public void PlaySfxTimed(string name, float seconds)
        {
            AudioEntry entry = GameDatabase.Instance.FindAudio(name);
            if (timedRoutine != null) StopCoroutine(timedRoutine);
            if (entry == null || entry.clip == null)
            {
                WarnOnce(name);
                return;
            }
            timedEntryVolume = entry.volume;
            timedSource.clip = entry.clip;
            timedSource.Play();
            timedRoutine = StartCoroutine(StopTimedAfter(seconds));
        }

        IEnumerator StopTimedAfter(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            timedSource.Stop();
            timedRoutine = null;
        }

        /// <summary>BGM dibisukan sementara (untuk momen "sunyi").</summary>
        public void SilenceBgm(float seconds)
        {
            if (silenceRoutine != null) StopCoroutine(silenceRoutine);
            silenceRoutine = StartCoroutine(SilenceRoutine(seconds));
        }

        IEnumerator SilenceRoutine(float seconds)
        {
            duck = 0f;
            yield return new WaitForSecondsRealtime(seconds);
            duck = 1f;
            silenceRoutine = null;
        }
    }
}
