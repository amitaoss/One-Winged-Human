using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace OneWingedHuman
{
    /// <summary>
    /// Satu set tampilan kotak dialog + kotak nama (skin).
    /// Sprite kosong = memakai tampilan yang sekarang ada di scene (warna / gambar bawaan).
    /// </summary>
    [Serializable]
    public class DialogSkin
    {
        [Tooltip("Gambar kotak dialog. Kosong = tampilan kotak dialog yang sekarang di scene.")]
        public Sprite boxSprite;
        [Tooltip("Warna pewarnaan gambar kotak dialog (putih = warna asli gambar).")]
        public Color boxTint = Color.white;
        [Tooltip("Gambar kotak nama. Kosong = tampilan kotak nama yang sekarang di scene.")]
        public Sprite nameTabSprite;
        public Color nameTabTint = Color.white;
        [Tooltip("Centang untuk mengganti warna tulisan dialog & nama pada skin ini.")]
        public bool overrideTextColors;
        public Color bodyTextColor = Color.white;
        public Color nameTextColor = Color.white;
    }

    /// <summary>Kotak dialog + nama pembicara + teks tengah layar. Teks muncul bertahap (typewriter).</summary>
    public class DialogBoxUI : MonoBehaviour
    {
        public GameObject boxRoot;       // kotak dialog (bawah layar)
        public GameObject nameTab;       // label nama pembicara
        public Text nameText;
        public Text bodyText;
        public GameObject centerRoot;    // teks di tengah layar (layar hitam)
        public Text centerText;
        [Tooltip("Karakter per detik. 0 = langsung tampil semua.")]
        public float charsPerSecond = 60f;

        [Header("Skin kotak dialog (diganti lewat perintah naskah: SKIN: human / SKIN: fairy)")]
        [Tooltip("Dipakai selama karakter masih peri (Prolog sampai sebelum Dunia Realita).")]
        public DialogSkin fairySkin = new DialogSkin();
        [Tooltip("Dipakai setelah semua karakter menjadi manusia.")]
        public DialogSkin humanSkin = new DialogSkin();
        [Tooltip("Otomatis dicari kalau kosong (anak 'BoxBackground' dari Box).")]
        public Image boxImage;
        [Tooltip("Otomatis diambil dari objek Name Tab kalau kosong.")]
        public Image nameTabImage;

        [Header("Kotak nama")]
        [Tooltip("Dialog miring tanpa tanda kutip dari Lili (batin / narasi) tidak menampilkan kotak nama.")]
        public bool hideNameForInnerThoughts = true;
        public string innerThoughtSpeaker = "LILI";

        public bool IsTyping { get; private set; }
        public string CurrentSkin { get; private set; }

        Sprite baseBoxSprite;
        Color baseBoxColor = Color.white;
        Sprite baseTabSprite;
        Color baseTabColor = Color.white;
        Color baseBodyColor = Color.white;
        Color baseNameColor = Color.white;
        TextAnchor baseBodyAlignment = TextAnchor.UpperLeft;
        bool baselineCaptured;

        Coroutine typing;
        string fullText = "";
        Text targetText;

        void Awake()
        {
            CaptureBaseline();
            if (CurrentSkin == null) CurrentSkin = "";
        }

        // Mengingat tampilan kotak dialog yang sekarang di scene sebagai tampilan dasar
        void CaptureBaseline()
        {
            if (baselineCaptured) return;
            baselineCaptured = true;

            if (boxImage == null && boxRoot != null)
            {
                Transform bb = boxRoot.transform.Find("BoxBackground");
                if (bb != null) boxImage = bb.GetComponent<Image>();
                if (boxImage == null) boxImage = boxRoot.GetComponentInChildren<Image>(true);
            }
            if (nameTabImage == null && nameTab != null) nameTabImage = nameTab.GetComponent<Image>();

            if (boxImage != null) { baseBoxSprite = boxImage.sprite; baseBoxColor = boxImage.color; }
            if (nameTabImage != null) { baseTabSprite = nameTabImage.sprite; baseTabColor = nameTabImage.color; }
            if (bodyText != null) baseBodyColor = bodyText.color;
            if (nameText != null) baseNameColor = nameText.color;
            if (bodyText != null) baseBodyAlignment = bodyText.alignment;
        }

        /// <summary>Ganti tampilan kotak dialog: "human" = skin manusia, selain itu (kosong / "fairy") = skin peri.</summary>
        public void SetSkin(string skinName)
        {
            CaptureBaseline();
            string key = (skinName ?? "").Trim().ToLowerInvariant();
            CurrentSkin = key;
            DialogSkin s = key == "human" ? humanSkin : fairySkin;
            if (s == null) s = new DialogSkin();

            if (boxImage != null)
            {
                if (s.boxSprite != null) { boxImage.sprite = s.boxSprite; boxImage.color = s.boxTint; }
                else { boxImage.sprite = baseBoxSprite; boxImage.color = baseBoxColor; }
            }
            if (nameTabImage != null)
            {
                if (s.nameTabSprite != null) { nameTabImage.sprite = s.nameTabSprite; nameTabImage.color = s.nameTabTint; }
                else { nameTabImage.sprite = baseTabSprite; nameTabImage.color = baseTabColor; }
            }
            if (bodyText != null) bodyText.color = s.overrideTextColors ? s.bodyTextColor : baseBodyColor;
            if (nameText != null) nameText.color = s.overrideTextColors ? s.nameTextColor : baseNameColor;
        }

        public void ShowDialog(string speaker, string text, bool spoken)
        {
            centerRoot.SetActive(false);
            boxRoot.SetActive(true);
            bool hasName = !string.IsNullOrEmpty(speaker);
            // Batin Lili (miring, tanpa tanda kutip) tidak menampilkan nama
            if (hasName && hideNameForInnerThoughts && !spoken && UIHelpers.SameName(speaker, innerThoughtSpeaker)) hasName = false;
            nameTab.SetActive(hasName);
            if (hasName) nameText.text = speaker;
            bodyText.alignment = baseBodyAlignment;
            bodyText.fontStyle = spoken ? FontStyle.Normal : FontStyle.Italic;
            Begin(bodyText, text);
        }

        /// <summary>Pemberitahuan sistem, mis. "Item 'Gigi' diperoleh ke inventory".</summary>
        public void ShowNotice(string text)
        {
            centerRoot.SetActive(false);
            boxRoot.SetActive(true);
            nameTab.SetActive(false);
            bodyText.alignment = baseBodyAlignment;
            bodyText.fontStyle = FontStyle.Italic;
            Begin(bodyText, text);
        }

        /// <summary>Teks di TENGAH kotak dialog (tanpa kotak nama), mis. judul ending "GOOD ENDING".</summary>
        public void ShowBoxCenter(string text)
        {
            CaptureBaseline();
            centerRoot.SetActive(false);
            boxRoot.SetActive(true);
            nameTab.SetActive(false);
            bodyText.alignment = TextAnchor.MiddleCenter;
            bodyText.fontStyle = FontStyle.Bold;
            Begin(bodyText, text);
        }

        public void ShowCenter(string text)
        {
            boxRoot.SetActive(false);
            centerRoot.SetActive(true);
            centerText.fontStyle = FontStyle.Italic;
            Begin(centerText, text);
        }

        public void Hide()
        {
            StopTyping();
            boxRoot.SetActive(false);
            centerRoot.SetActive(false);
        }

        public void Complete()
        {
            StopTyping();
            if (targetText != null) targetText.text = fullText;
        }

        void Begin(Text target, string full)
        {
            StopTyping();
            targetText = target;
            fullText = full ?? "";
            if (charsPerSecond <= 0f)
            {
                target.text = fullText;
                return;
            }
            typing = StartCoroutine(TypeRoutine());
        }

        void StopTyping()
        {
            if (typing != null)
            {
                StopCoroutine(typing);
                typing = null;
            }
            IsTyping = false;
        }

        IEnumerator TypeRoutine()
        {
            IsTyping = true;
            targetText.text = "";
            float shown = 0f;
            while (shown < fullText.Length)
            {
                shown += charsPerSecond * Time.deltaTime;
                int n = Mathf.Min(fullText.Length, Mathf.FloorToInt(shown));
                targetText.text = fullText.Substring(0, n);
                yield return null;
            }
            targetText.text = fullText;
            IsTyping = false;
            typing = null;
        }
    }
}
