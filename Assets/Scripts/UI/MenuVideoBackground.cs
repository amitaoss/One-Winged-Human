using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace OneWingedHuman
{
    /// <summary>
    /// Background video Main Menu. Dipasang di objek "MenuVideo" (RawImage + VideoPlayer) lewat menu Editor
    /// "One Winged Human > Pasang Video Background Main Menu". Gambar diam MenuArt tetap ada di belakangnya
    /// sebagai cadangan: video baru ditampilkan setelah frame pertamanya siap (tidak ada kedipan hitam),
    /// dan kalau video gagal diputar, MenuArt tetap terlihat.
    /// Video tidak punya suara; BGM tetap dari AudioManager.
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    [RequireComponent(typeof(VideoPlayer))]
    public class MenuVideoBackground : MonoBehaviour
    {
        RawImage screen;
        VideoPlayer player;
        RenderTexture target;

        /// <summary>True kalau video sudah tampil di layar (frame pertama siap).</summary>
        public bool IsShowing { get; private set; }

        /// <summary>Tekstur video (dipakai ScreenFit untuk mengisi sisa layar di HP yang lebih lebar/tinggi dari 16:9).</summary>
        public RenderTexture Texture
        {
            get { return target; }
        }

        void Start()
        {
            screen = GetComponent<RawImage>();
            player = GetComponent<VideoPlayer>();

            SetAlpha(0f);   // MenuArt (gambar diam) terlihat dulu

            if (player.clip == null && string.IsNullOrEmpty(player.url))
            {
                Debug.LogWarning("[MenuVideo] VideoPlayer belum punya clip.");
                return;
            }

            target = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32);
            target.name = "MenuVideoRT";
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = target;
            screen.texture = target;

            player.playOnAwake = false;
            player.isLooping = true;
            player.skipOnDrop = true;
            player.audioOutputMode = VideoAudioOutputMode.None;

            player.errorReceived += OnError;
            player.prepareCompleted += OnPrepared;
            player.Prepare();
        }

        void OnPrepared(VideoPlayer vp)
        {
            vp.Play();
            StartCoroutine(ShowWhenReady());
        }

        IEnumerator ShowWhenReady()
        {
            float waited = 0f;
            while (player != null && player.frame < 1 && waited < 3f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            SetAlpha(1f);
            IsShowing = true;
        }

        void OnError(VideoPlayer vp, string message)
        {
            Debug.LogWarning("[MenuVideo] Video gagal diputar, memakai gambar diam. " + message);
            IsShowing = false;
            SetAlpha(0f);
        }

        void SetAlpha(float a)
        {
            if (screen == null) return;
            Color c = screen.color;
            c.a = a;
            screen.color = c;
        }

        void OnDestroy()
        {
            if (player != null)
            {
                player.errorReceived -= OnError;
                player.prepareCompleted -= OnPrepared;
            }
            if (target != null)
            {
                target.Release();
                Destroy(target);
            }
        }
    }
}
