using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OneWingedHuman
{
    /// <summary>
    /// Membuat tampilan game SAMA di semua ukuran layar (mengikuti tampilan 1920x1080 / 16:9 di Unity).
    ///
    /// Masalah sebelumnya: Canvas memakai "Match 0.5" dan banyak objek (background, karakter, dialog) menempel ke tepi layar,
    /// jadi di HP yang lebih lebar (20:9) atau tablet (4:3) gambar melar dan posisi karakter bergeser.
    ///
    /// Cara kerjanya (otomatis di setiap scene, tidak perlu mengubah scene):
    ///  1. CanvasScaler: layar lebih lebar dari 16:9 -> cocokkan tinggi; lebih sempit -> cocokkan lebar.
    ///     Hasilnya area desain 1920x1080 selalu utuh terlihat.
    ///  2. Semua isi Canvas dipindah ke "ScreenFitFrame": kotak 16:9 di tengah layar. Di dalamnya tata letak persis seperti di Unity.
    ///  3. Sisa layar di kiri-kanan / atas-bawah diisi salinan latar yang digelapkan (di Game: background cerita, di Main Menu: video/gambar menu).
    ///  4. ScreenFader (hitam penuh layar untuk FADEOUT) tetap menutupi seluruh layar.
    /// </summary>
    [DefaultExecutionOrder(-10000)]
    public class ScreenFit : MonoBehaviour
    {
        public enum MarginStyle { Blur, Black }

        /// <summary>Ubah ke false untuk mematikan fitur ini sepenuhnya (kembali ke perilaku lama).</summary>
        public static bool AutoInstall = true;

        /// <summary>
        /// Isi sisa layar di luar bingkai 16:9.
        /// Blur  = salinan latar yang diburamkan dan digelapkan (halus, seperti cahaya di sekeliling gambar).
        /// Black = hitam polos.
        /// </summary>
        public static MarginStyle Margin = MarginStyle.Blur;

        public static readonly Vector2 DesignSize = new Vector2(1920f, 1080f);
        const float BackdropBrightness = 0.5f;
        static readonly string[] KeepFullScreen = { "ScreenFader" };

        CanvasScaler scaler;
        GameObject backdropRoot;
        int lastW, lastH;

        // ------------------------------------------------------------ pemasangan otomatis

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            if (!AutoInstall) return;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                Canvas[] canvases = roots[i].GetComponentsInChildren<Canvas>(true);
                for (int c = 0; c < canvases.Length; c++)
                {
                    Canvas cv = canvases[c];
                    if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                    if (cv.GetComponent<CanvasScaler>() == null) continue;
                    if (cv.GetComponent<ScreenFit>() != null) continue;
                    cv.gameObject.AddComponent<ScreenFit>();
                }
            }
        }

        // ------------------------------------------------------------ inisialisasi

        void Awake()
        {
            scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = DesignSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            UpdateScreen();
            BuildFrame();
        }

        void Update()
        {
            if (Screen.width != lastW || Screen.height != lastH) UpdateScreen();
        }

        void UpdateScreen()
        {
            lastW = Screen.width;
            lastH = Screen.height;
            float aspect = (float)lastW / Mathf.Max(1, lastH);
            float design = DesignSize.x / DesignSize.y;
            scaler.matchWidthOrHeight = aspect >= design ? 1f : 0f;
            // Di layar 16:9 persis tidak ada sisa layar, jadi lapisan pengisi tidak perlu digambar
            if (backdropRoot != null) backdropRoot.SetActive(Mathf.Abs(aspect - design) > 0.01f);
        }

        void BuildFrame()
        {
            Transform canvas = transform;

            // Kumpulkan anak Canvas sebelum menambah objek baru
            Transform[] kids = new Transform[canvas.childCount];
            for (int i = 0; i < kids.Length; i++) kids[i] = canvas.GetChild(i);

            // 1) Lapisan pengisi sisa layar
            backdropRoot = new GameObject("ScreenFitBackdrop", typeof(RectTransform));
            backdropRoot.transform.SetParent(canvas, false);
            Stretch((RectTransform)backdropRoot.transform);

            // 2) Bingkai 16:9
            GameObject frame = new GameObject("ScreenFitFrame", typeof(RectTransform));
            frame.transform.SetParent(canvas, false);
            AspectRatioFitter fit = frame.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = DesignSize.x / DesignSize.y;

            // 3) Pindahkan isi Canvas ke dalam bingkai (urutan tetap), kecuali yang harus penuh layar
            for (int i = 0; i < kids.Length; i++)
            {
                if (IsFullScreen(kids[i].name)) continue;
                kids[i].SetParent(frame.transform, false);
            }

            // 4) Urutan: pengisi, bingkai, lalu lapisan penuh layar (ScreenFader)
            backdropRoot.transform.SetAsFirstSibling();
            frame.transform.SetSiblingIndex(1);
            for (int i = 0; i < kids.Length; i++)
                if (IsFullScreen(kids[i].name)) kids[i].SetAsLastSibling();

            BuildBackdrop(backdropRoot.transform);
            UpdateScreen();
        }

        static bool IsFullScreen(string objectName)
        {
            for (int i = 0; i < KeepFullScreen.Length; i++)
                if (objectName == KeepFullScreen[i]) return true;
            return false;
        }

        static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
        }

        // ------------------------------------------------------------ pengisi sisa layar

        void BuildBackdrop(Transform parent)
        {
            // Gambar sumber: background cerita (Game) atau gambar menu (Main Menu)
            Image source = FindImage("BgImage");
            if (source == null) source = FindImage("MenuArt");
            MenuVideoBackground video = GetComponentInChildren<MenuVideoBackground>(true);

            if (Margin == MarginStyle.Black || (source == null && video == null))
            {
                GameObject black = new GameObject("BackdropBlack", typeof(RectTransform));
                black.transform.SetParent(parent, false);
                Stretch((RectTransform)black.transform);
                Image img = black.AddComponent<Image>();
                img.color = Color.black;
                img.raycastTarget = false;
                return;
            }

            GameObject rawGo = new GameObject("BackdropBlur", typeof(RectTransform));
            rawGo.transform.SetParent(parent, false);
            Stretch((RectTransform)rawGo.transform);
            RawImage raw = rawGo.AddComponent<RawImage>();
            raw.raycastTarget = false;
            raw.color = Color.black;
            AspectRatioFitter f = rawGo.AddComponent<AspectRatioFitter>();
            f.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            f.aspectRatio = DesignSize.x / DesignSize.y;

            ScreenFitBackdrop b = parent.gameObject.AddComponent<ScreenFitBackdrop>();
            b.brightness = BackdropBrightness;
            b.source = source;
            b.video = video;
            b.raw = raw;
        }

        Image FindImage(string objectName)
        {
            Image[] all = GetComponentsInChildren<Image>(true);
            for (int i = 0; i < all.Length; i++)
                if (all[i].gameObject.name == objectName) return all[i];
            return null;
        }
    }

    /// <summary>
    /// Mengisi sisa layar di luar bingkai 16:9 dengan salinan latar yang SANGAT diburamkan (diperkecil bertahap lalu diperbesar)
    /// dan digelapkan, sehingga tepinya halus seperti cahaya di sekeliling gambar, bukan duplikat gambar yang terpotong.
    /// </summary>
    public class ScreenFitBackdrop : MonoBehaviour
    {
        public float brightness = 0.5f;
        public Image source;
        public MenuVideoBackground video;
        public RawImage raw;

        RenderTexture rtA, rtB, rtC;
        Sprite lastSprite;
        bool lastWasVideo;

        void Awake()
        {
            rtA = NewRT(480, 270);
            rtB = NewRT(120, 68);
            rtC = NewRT(48, 27);
        }

        static RenderTexture NewRT(int w, int h)
        {
            RenderTexture rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32);
            rt.filterMode = FilterMode.Bilinear;
            rt.wrapMode = TextureWrapMode.Clamp;
            rt.Create();
            return rt;
        }

        void Blur(Texture src, Vector2 scale, Vector2 offset)
        {
            Graphics.Blit(src, rtA, scale, offset);
            Graphics.Blit(rtA, rtB);
            Graphics.Blit(rtB, rtC);
        }

        void LateUpdate()
        {
            if (raw == null || rtC == null) return;
            Color gray = new Color(brightness, brightness, brightness, 1f);

            // 1) Video menu yang sedang tampil: diperbarui tiap frame (murah, hanya tekstur kecil)
            if (video != null && video.IsShowing && video.Texture != null)
            {
                Blur(video.Texture, Vector2.one, Vector2.zero);
                lastSprite = null;
                lastWasVideo = true;
                raw.texture = rtC;
                raw.color = gray;
                return;
            }

            // 2) Gambar latar: diperbarui hanya saat gambarnya berganti
            if (source != null && source.sprite != null)
            {
                Sprite sp = source.sprite;
                if (lastWasVideo || sp != lastSprite)
                {
                    lastWasVideo = false;
                    lastSprite = sp;
                    Texture t = sp.texture;
                    Rect r = sp.textureRect;
                    Blur(t, new Vector2(r.width / t.width, r.height / t.height), new Vector2(r.x / t.width, r.y / t.height));
                }
                raw.texture = rtC;
                raw.color = gray;
                return;
            }

            // 3) Tanpa gambar (latar placeholder berwarna): warna polos yang digelapkan
            lastSprite = null;
            lastWasVideo = false;
            raw.texture = null;
            raw.color = source != null
                ? new Color(source.color.r * brightness, source.color.g * brightness, source.color.b * brightness, 1f)
                : Color.black;
        }

        void OnDestroy()
        {
            ReleaseRT(rtA);
            ReleaseRT(rtB);
            ReleaseRT(rtC);
        }

        static void ReleaseRT(RenderTexture rt)
        {
            if (rt == null) return;
            rt.Release();
            Destroy(rt);
        }
    }
}
