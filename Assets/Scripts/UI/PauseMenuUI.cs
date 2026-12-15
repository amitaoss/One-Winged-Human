using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OneWingedHuman
{
    /// <summary>
    /// Menu pause: Resume, Save &amp; Load, Sound Settings, Back to Main Menu. Game dibekukan (timeScale = 0) saat terbuka.
    /// Tombol Save &amp; Load serta panel Save &amp; Load / Sound Settings dibangun sekali lewat menu Editor
    /// "One Winged Human > Bangun Save &amp; Load + Sound Settings" dan tersimpan di scene (bisa diedit bebas).
    /// </summary>
    public class PauseMenuUI : MonoBehaviour
    {
        public GameObject panel;
        public GameObject menuGroup;
        [Tooltip("SoundGroup lama. Sudah tidak dipakai (diganti Sound Settings Panel); boleh dikosongkan / dihapus.")]
        public GameObject soundGroup;
        public Button resumeButton;
        public Button soundButton;
        public Button mainMenuButton;
        [Tooltip("Tombol Back di SoundGroup lama. Boleh dikosongkan.")]
        public Button soundBackButton;
        [Tooltip("Tombol-tombol pause (kanan atas) yang membuka menu ini.")]
        public Button[] openButtons;

        [Header("Save & Load / Sound Settings (diisi otomatis oleh menu Bangun)")]
        public Button saveLoadButton;
        public SaveLoadUI saveLoad;
        public SoundPanelUI soundPanel;

        public static bool IsOpen { get; private set; }

        void Awake()
        {
            SetupSaveLoad();
            SetupSound();

            resumeButton.onClick.AddListener(Close);
            soundButton.onClick.AddListener(OpenSound);
            if (soundBackButton != null) soundBackButton.onClick.AddListener(ShowMenu);
            mainMenuButton.onClick.AddListener(ToMainMenu);
            for (int i = 0; i < openButtons.Length; i++)
                openButtons[i].onClick.AddListener(Open);
            panel.SetActive(false);
        }

        // Kalau scene belum dibangun lewat menu Editor, objeknya dibuat saat runtime sebagai cadangan.
        void SetupSaveLoad()
        {
            bool createdButton = false;
            if (saveLoadButton == null)
            {
                GameObject clone = Instantiate(resumeButton.gameObject, resumeButton.transform.parent, false);
                clone.name = "SaveLoadButton";
                saveLoadButton = clone.GetComponent<Button>();
                saveLoadButton.onClick.RemoveAllListeners();
                Text label = clone.GetComponentInChildren<Text>(true);
                if (label != null) label.text = "Save & Load";
                createdButton = true;
            }
            saveLoadButton.onClick.AddListener(OpenSaveLoad);
            if (createdButton) ApplyButtonLayout();

            if (saveLoad == null)
            {
                Text refText = resumeButton.GetComponentInChildren<Text>(true);
                Font font = refText != null ? refText.font : null;
                Sprite btnSprite = resumeButton.image != null ? resumeButton.image.sprite : null;
                Transform canvas = panel.GetComponentInParent<Canvas>().rootCanvas.transform;
                saveLoad = SaveLoadUI.Create(canvas, true, font, btnSprite, null, false);
            }
            saveLoad.Prepare();
        }

        void SetupSound()
        {
            if (soundPanel == null)
            {
                Text refText = resumeButton.GetComponentInChildren<Text>(true);
                Font font = refText != null ? refText.font : null;
                Sprite btnSprite = resumeButton.image != null ? resumeButton.image.sprite : null;
                Transform canvas = panel.GetComponentInParent<Canvas>().rootCanvas.transform;
                soundPanel = SoundPanelUI.Create(canvas, font, btnSprite);
            }
            soundPanel.Prepare();
        }

        /// <summary>
        /// Urutan: Resume, Save &amp; Load, Sound Settings, Back to Main Menu (empat tombol, jarak sama, rata di tengah).
        /// Dipanggil oleh menu Editor (hasilnya tersimpan di scene) atau saat runtime kalau tombolnya dibuat otomatis.
        /// </summary>
        public void ApplyButtonLayout()
        {
            RectTransform rResume = (RectTransform)resumeButton.transform;
            RectTransform rBack = (RectTransform)mainMenuButton.transform;
            float top = rResume.anchorMin.y;
            float bottom = rBack.anchorMin.y;
            if (top <= bottom) return;   // susunan tidak seperti perkiraan: biarkan apa adanya

            float step = (top - bottom) / 2f;
            float mid = (top + bottom) / 2f;
            Button[] order = { resumeButton, saveLoadButton, soundButton, mainMenuButton };
            for (int i = 0; i < order.Length; i++)
            {
                RectTransform r = (RectTransform)order[i].transform;
                float y = mid + (1.5f - i) * step;
                r.anchorMin = new Vector2(r.anchorMin.x, y);
                r.anchorMax = new Vector2(r.anchorMax.x, y);
                r.anchoredPosition = new Vector2(r.anchoredPosition.x, 0f);
            }
        }

        void OnDestroy()
        {
            if (IsOpen)
            {
                Time.timeScale = 1f;
                IsOpen = false;
            }
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            Time.timeScale = 0f;
            panel.SetActive(true);
            ShowMenu();
        }

        public void Close()
        {
            IsOpen = false;
            Time.timeScale = 1f;
            if (saveLoad != null) saveLoad.Close();
            if (soundPanel != null) soundPanel.Close();
            panel.SetActive(false);
        }

        /// <summary>Tombol Back Android / Escape: tutup Sound Settings / Save &amp; Load dulu kalau terbuka; kalau tidak, tutup Pause Menu.</summary>
        public void HandleBack()
        {
            if (!IsOpen) { Open(); return; }
            if (soundPanel != null && soundPanel.HandleBack()) return;
            if (saveLoad != null && saveLoad.HandleBack()) return;
            Close();
        }

        void OpenSaveLoad()
        {
            if (saveLoad != null) saveLoad.Open(SaveLoadUI.Tab.Save);
        }

        void OpenSound()
        {
            if (soundPanel != null) soundPanel.Open();
            else ShowSound();
        }

        void ShowMenu()
        {
            if (menuGroup != null) menuGroup.SetActive(true);
            if (soundGroup != null) soundGroup.SetActive(false);
        }

        void ShowSound()
        {
            if (menuGroup != null) menuGroup.SetActive(false);
            if (soundGroup != null) soundGroup.SetActive(true);
        }

        void ToMainMenu()
        {
            Time.timeScale = 1f;
            IsOpen = false;
            SceneManager.LoadScene(GameConfig.MainMenuScene);
        }
    }
}
