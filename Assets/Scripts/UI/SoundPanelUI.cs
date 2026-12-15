using System;
using UnityEngine;
using UnityEngine.UI;

namespace OneWingedHuman
{
    /// <summary>
    /// Panel Sound Settings bergaya sama dengan Save &amp; Load (dipakai Main Menu dan Pause Menu).
    /// Objeknya dibangun sekali lewat menu "One Winged Human > Bangun Save &amp; Load + Sound Settings" dan tersimpan di scene,
    /// jadi tampilannya bisa kamu ubah langsung di Unity. Slider memakai AudioManager seperti SoundSettingsUI lama.
    /// </summary>
    public class SoundPanelUI : MonoBehaviour
    {
        [Header("Referensi (diisi otomatis oleh menu Bangun)")]
        public Button backButton;
        public Slider bgmSlider;
        public Slider sfxSlider;
        public Text bgmValue;
        public Text sfxValue;

        // ---- hanya dipakai saat membangun
        Font font;
        Sprite buttonSprite;
        bool inited;

        static readonly Color Cream = new Color(0.95f, 0.91f, 0.76f, 1f);
        static readonly Color Gold = new Color(1f, 0.85f, 0.45f, 1f);
        static readonly Color PanelColor = new Color(0.04f, 0.08f, 0.05f, 0.97f);
        static readonly Color RowColor = new Color(0.14f, 0.26f, 0.15f, 0.97f);
        static readonly Color Border = new Color(0.78f, 0.62f, 0.27f, 0.85f);

        public bool IsOpen
        {
            get { return gameObject.activeSelf; }
        }

        // ============================================================ runtime

        /// <summary>Dipanggil pemilik saat scene mulai: pasang tombol/slider lalu sembunyikan panel.</summary>
        public void Prepare()
        {
            EnsureInit();
            gameObject.SetActive(false);
        }

        void EnsureInit()
        {
            if (inited) return;
            inited = true;
            if (backButton != null) backButton.onClick.AddListener(Close);
            if (bgmSlider != null)
                bgmSlider.onValueChanged.AddListener(delegate (float v)
                {
                    AudioManager.Instance.BgmVolume = v;
                    if (bgmValue != null) bgmValue.text = Mathf.RoundToInt(v * 100f) + "%";
                });
            if (sfxSlider != null)
                sfxSlider.onValueChanged.AddListener(delegate (float v)
                {
                    AudioManager.Instance.SfxVolume = v;
                    if (sfxValue != null) sfxValue.text = Mathf.RoundToInt(v * 100f) + "%";
                });
        }

        public void Open()
        {
            EnsureInit();
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            float b = AudioManager.Instance.BgmVolume;
            float x = AudioManager.Instance.SfxVolume;
            bgmSlider.SetValueWithoutNotify(b);
            sfxSlider.SetValueWithoutNotify(x);
            if (bgmValue != null) bgmValue.text = Mathf.RoundToInt(b * 100f) + "%";
            if (sfxValue != null) sfxValue.text = Mathf.RoundToInt(x * 100f) + "%";
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        /// <summary>Tombol Back / Escape. Return true kalau panel tertutup.</summary>
        public bool HandleBack()
        {
            if (!IsOpen) return false;
            Close();
            return true;
        }

        // ============================================================ membangun hierarchy

        public static SoundPanelUI Create(Transform canvasParent, Font font, Sprite buttonSprite)
        {
            GameObject go = new GameObject("SoundSettingsPanel", typeof(RectTransform));
            go.transform.SetParent(canvasParent, false);
            SoundPanelUI ui = go.AddComponent<SoundPanelUI>();
            ui.Build(font, buttonSprite);
            return ui;
        }

        void Build(Font f, Sprite btnSprite)
        {
            font = f != null ? f : UIHelpers.GetFont();
            buttonSprite = btnSprite;

            RectTransform rt = (RectTransform)transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image overlay = gameObject.AddComponent<Image>();
            overlay.color = PanelColor;

            MakeText("Title", rt, "Sound Settings", 76, TextAnchor.MiddleLeft, Gold, 0.04f, 0.88f, 0.80f, 0.98f);

            // Tombol Back di kolom kiri (posisi sama dengan tab pertama di Save & Load)
            backButton = MakeButton("BackButton", rt, "Back", 0.03f, 0.68f, 0.25f, 0.80f);

            RectTransform content = MakeRect("Content", rt, 0.28f, 0.06f, 0.97f, 0.86f);
            BuildRow(content, "BgmRow", "Music (BGM)", 0.5f, 1f, out bgmSlider, out bgmValue);
            BuildRow(content, "SfxRow", "Sound Effects (SFX)", 0f, 0.5f, out sfxSlider, out sfxValue);

            gameObject.SetActive(false);
        }

        void BuildRow(RectTransform parent, string name, string title, float y0, float y1, out Slider slider, out Text valueText)
        {
            RectTransform row = MakeRect(name, parent, 0f, y0, 1f, y1);
            row.offsetMin = new Vector2(10, 10);
            row.offsetMax = new Vector2(-10, -10);

            MakeText("Title", row, title, 52, TextAnchor.MiddleLeft, Cream, 0.05f, 0.62f, 0.75f, 0.94f);
            valueText = MakeText("Value", row, "", 48, TextAnchor.MiddleRight, Gold, 0.78f, 0.62f, 0.95f, 0.94f);
            slider = BuildSlider(row, 0.05f, 0.10f, 0.95f, 0.58f);
        }

        Slider BuildSlider(Transform parent, float x0, float y0, float x1, float y1)
        {
            RectTransform sr = MakeRect("Slider", parent, x0, y0, x1, y1);
            Image hit = sr.gameObject.AddComponent<Image>();   // area sentuh yang lebar (transparan)
            hit.color = new Color(0f, 0f, 0f, 0f);

            RectTransform bar = MakeRect("Background", sr, 0f, 0.35f, 1f, 0.65f);
            Image barImg = bar.gameObject.AddComponent<Image>();
            barImg.color = new Color(0.03f, 0.06f, 0.04f, 1f);
            Outline barOl = bar.gameObject.AddComponent<Outline>();
            barOl.effectColor = Border;
            barOl.effectDistance = new Vector2(2, -2);

            RectTransform fillArea = MakeRect("Fill Area", sr, 0f, 0.35f, 1f, 0.65f);
            fillArea.offsetMin = new Vector2(4, 4);
            fillArea.offsetMax = new Vector2(-4, -4);
            RectTransform fill = MakeRect("Fill", fillArea, 0f, 0f, 1f, 1f);
            Image fillImg = fill.gameObject.AddComponent<Image>();
            fillImg.color = new Color(0.40f, 0.62f, 0.32f, 1f);

            RectTransform handleArea = MakeRect("Handle Slide Area", sr, 0f, 0f, 1f, 1f);
            handleArea.offsetMin = new Vector2(20, 0);
            handleArea.offsetMax = new Vector2(-20, 0);
            RectTransform handle = MakeRect("Handle", handleArea, 0f, 0.1f, 0f, 0.9f);
            handle.sizeDelta = new Vector2(36f, 0f);
            Image handleImg = handle.gameObject.AddComponent<Image>();
            handleImg.color = Gold;
            Outline hOl = handle.gameObject.AddComponent<Outline>();
            hOl.effectColor = new Color(0.3f, 0.2f, 0.05f, 1f);
            hOl.effectDistance = new Vector2(2, -2);

            Slider s = sr.gameObject.AddComponent<Slider>();
            s.fillRect = fill;
            s.handleRect = handle;
            s.targetGraphic = handleImg;
            s.direction = Slider.Direction.LeftToRight;
            s.minValue = 0f;
            s.maxValue = 1f;
            s.wholeNumbers = false;
            return s;
        }

        // ---- helper pembuat UI

        static RectTransform MakeRect(string name, Transform parent, float x0, float y0, float x1, float y1)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform r = (RectTransform)go.transform;
            r.anchorMin = new Vector2(x0, y0);
            r.anchorMax = new Vector2(x1, y1);
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
            return r;
        }

        Text MakeText(string name, Transform parent, string text, int size, TextAnchor anchor, Color color, float x0, float y0, float x1, float y1)
        {
            RectTransform r = MakeRect(name, parent, x0, y0, x1, y1);
            Text t = r.gameObject.AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = color;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 14;
            t.resizeTextMaxSize = size;
            return t;
        }

        Button MakeButton(string name, Transform parent, string label, float x0, float y0, float x1, float y1)
        {
            RectTransform r = MakeRect(name, parent, x0, y0, x1, y1);
            Image img = r.gameObject.AddComponent<Image>();
            if (buttonSprite != null)
            {
                img.sprite = buttonSprite;
                img.preserveAspect = true;
                img.color = Color.white;
            }
            else
            {
                img.color = new Color(0.16f, 0.30f, 0.17f, 1f);
                Outline ol = r.gameObject.AddComponent<Outline>();
                ol.effectColor = Border;
                ol.effectDistance = new Vector2(2, -2);
            }
            Button b = r.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            MakeText("Label", r, label, 44, TextAnchor.MiddleCenter, Cream, 0.08f, 0.1f, 0.92f, 0.9f);
            return b;
        }
    }
}
