using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OneWingedHuman
{
    /// <summary>Logika Main Menu: New Game, Continue, Gallery, Sound Settings, About, Quit.</summary>
    public class MainMenuUI : MonoBehaviour
    {
        [Header("Tombol menu")]
        public Button newGameButton;
        public Button continueButton;
        public Button galleryButton;
        public Button settingsButton;
        public Button aboutButton;
        public Button quitButton;
        [Tooltip("Tombol yang dulu 'Chapter Select'. Sekarang dipakai sebagai tombol 'Save & Load'. Kosong = fitur tidak tampil.")]
        public Button chapterSelectButton;

        [Header("Panel")]
        public GameObject settingsPanel;
        public Button settingsBackButton;
        public GameObject aboutPanel;
        public Button aboutBackButton;
        public GalleryUI gallery;
        public ConfirmDialogUI confirm;
        [Tooltip("Panel Chapter Select lama. Tidak lagi ditampilkan; hanya dipakai sebagai sumber gambar tile chapter untuk menu Save & Load.")]
        public ChapterSelectUI chapterSelect;
        [Tooltip("Diisi otomatis oleh menu Editor 'Bangun Save & Load + Sound Settings'.")]
        public SaveLoadUI saveLoad;
        [Tooltip("Diisi otomatis oleh menu Editor. Menggantikan panel Sound Settings lama (settingsPanel).")]
        public SoundPanelUI soundPanel;

        [Header("Opsi")]
        [Tooltip("Kalau sudah ada save, New Game minta konfirmasi dulu (supaya progres tidak terhapus tidak sengaja).")]
        public bool confirmNewGameIfSaveExists = true;
        public string menuBgmName = "bgm_menu";

        void Awake()
        {
            newGameButton.onClick.AddListener(OnNewGame);
            continueButton.onClick.AddListener(OnContinue);
            galleryButton.onClick.AddListener(OpenGallery);
            settingsButton.onClick.AddListener(OpenSettings);
            aboutButton.onClick.AddListener(OpenAbout);
            quitButton.onClick.AddListener(OnQuit);
            if (chapterSelectButton != null) chapterSelectButton.onClick.AddListener(OpenSaveLoad);
            if (settingsBackButton != null) settingsBackButton.onClick.AddListener(CloseSettings);
            aboutBackButton.onClick.AddListener(CloseAbout);
        }

        void Start()
        {
            Time.timeScale = 1f;
            if (settingsPanel != null) settingsPanel.SetActive(false);
            aboutPanel.SetActive(false);
            confirm.Close();
            continueButton.interactable = SaveSystem.Data.hasSave;
            SetupSaveLoad();
            SetupSoundPanel();
            AudioManager.Instance.PlayBgm(menuBgmName);
        }

        // Font yang sama dengan label tombol menu (sama dengan yang dipakai di Pause Menu).
        Font MenuFont()
        {
            Text t = continueButton.GetComponentInChildren<Text>(true);
            if (t != null && t.font != null) return t.font;
            return (confirm != null && confirm.messageText != null) ? confirm.messageText.font : null;
        }

        // Kalau scene belum dibangun lewat menu Editor, panelnya dibuat saat runtime sebagai cadangan.
        void SetupSoundPanel()
        {
            if (soundPanel == null)
            {
                Font font = MenuFont();
                Sprite btnSprite = continueButton.image != null ? continueButton.image.sprite : null;
                Transform canvas = continueButton.GetComponentInParent<Canvas>().rootCanvas.transform;
                soundPanel = SoundPanelUI.Create(canvas, font, btnSprite);
            }
            soundPanel.Prepare();
        }

        void SetupSaveLoad()
        {
            if (chapterSelectButton == null) return;

            if (saveLoad == null)
            {
                Text btnLabel = chapterSelectButton.GetComponentInChildren<Text>(true);
                if (btnLabel != null) btnLabel.text = "Save & Load";

                Font font = MenuFont();
                Sprite btnSprite = continueButton.image != null ? continueButton.image.sprite : null;

                Sprite[] chapterSprites = null;
                bool unlockAll = false;
                if (chapterSelect != null)
                {
                    unlockAll = chapterSelect.unlockAllForTesting;
                    if (chapterSelect.chapterButtons != null)
                    {
                        chapterSprites = new Sprite[chapterSelect.chapterButtons.Length];
                        for (int i = 0; i < chapterSprites.Length; i++)
                        {
                            Button b = chapterSelect.chapterButtons[i];
                            if (b != null && b.image != null) chapterSprites[i] = b.image.sprite;
                        }
                    }
                }

                Transform canvas = continueButton.GetComponentInParent<Canvas>().rootCanvas.transform;
                saveLoad = SaveLoadUI.Create(canvas, false, font, btnSprite, chapterSprites, unlockAll);
            }
            saveLoad.Prepare();
        }

        void Update()
        {
            // Tombol Back Android = Escape
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (soundPanel != null && soundPanel.HandleBack()) { }
                else if (saveLoad != null && saveLoad.HandleBack()) { }
                else if (confirm.IsOpen) confirm.Close();
                else if (gallery.IsViewerOpen) gallery.CloseViewer();
                else if (gallery.IsOpen) gallery.Close();
                else if (settingsPanel != null && settingsPanel.activeSelf) CloseSettings();
                else if (aboutPanel.activeSelf) CloseAbout();
                else OnQuit();
            }
        }

        void OnNewGame()
        {
            if (confirmNewGameIfSaveExists && SaveSystem.Data.hasSave)
            {
                confirm.Show("Mulai permainan baru?\nProgres cerita sebelumnya akan dihapus\n(gambar Gallery tetap tersimpan).", "Ya, mulai baru", "Batal", StartNewGame);
            }
            else
            {
                StartNewGame();
            }
        }

        void StartNewGame()
        {
            GameSession.StartNewGame();
            SceneManager.LoadScene(GameConfig.GameScene);
        }

        void OnContinue()
        {
            if (!SaveSystem.Data.hasSave) return;
            confirm.Show("Lanjutkan dari titik terakhir\nkamu berhenti?", "Ayo!", "Batal", StartContinue);
        }

        void StartContinue()
        {
            GameSession.StartContinue();
            SceneManager.LoadScene(GameConfig.GameScene);
        }

        void OpenSaveLoad()
        {
            if (saveLoad != null) saveLoad.Open(SaveLoadUI.Tab.Load);
        }

        void OpenGallery()
        {
            gallery.Open();
        }

        void OpenSettings()
        {
            if (soundPanel != null) soundPanel.Open();
            else if (settingsPanel != null) settingsPanel.SetActive(true);
        }

        void CloseSettings()
        {
            settingsPanel.SetActive(false);
        }

        void OpenAbout()
        {
            aboutPanel.SetActive(true);
        }

        void CloseAbout()
        {
            aboutPanel.SetActive(false);
        }

        void OnQuit()
        {
            confirm.Show("Fragmen ini belum selesai.\nKamu ingin menyerah?", "Ya, keluar", "Belum dulu...", QuitGame);
        }

        void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
